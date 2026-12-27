using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace Emberkeep
{
    // All live bolts share one Canvas mesh. A stroke has a white-hot
    // filament, a colored sheath and a wide, soft falloff on both sides.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class Lightning : Graphic
    {
        struct Stroke
        {
            public Vector2 start,end;
            public Vector2? split;
            public float width,alpha,time;
            public bool violet;
        }

        readonly List<Stroke> strokes=new(8);
        internal bool Active => strokes.Count>0;
        readonly Vector2[] spine=new Vector2[641],secondary=new Vector2[385],fork=new Vector2[81];
        static readonly int ArcCount=Shader.PropertyToID("_KeepArcLightCount"),
            ArcLines=Shader.PropertyToID("_KeepArcLines"),ArcColors=Shader.PropertyToID("_KeepArcColors");
        readonly Vector4[] lines=new Vector4[3], colors=new Vector4[3];
        Material filament;

        protected override void Awake()
        {
            base.Awake();
            filament=new Material(Resources.Load<Shader>("Emberkeep/Filament"));
            material=filament;
        }

        protected override void OnDisable()
        {
            Shader.SetGlobalInteger(ArcCount,0);
            base.OnDisable();
        }

        protected override void OnDestroy()
        {
            if(filament) Destroy(filament);
            base.OnDestroy();
        }

        // All of the opaque stage shaders use bespoke lighting. Send the
        // brightest three channels to them before the Canvas itself renders.
        internal void Illuminate()
        {
            int count=0;
            void Light(Vector2 a,Vector2 b,Stroke arc,float factor)
            {
                float power=arc.alpha*Clamp01(arc.width*.36f)*factor*(.92f+.08f*Sin(arc.time*31));
                int at=count;
                if(count==lines.Length)
                {
                    at=0;
                    for(int i=1;i<count;i++) if(colors[i].w<colors[at].w) at=i;
                    if(power<=colors[at].w) return;
                }
                else count++;
                lines[at]=new Vector4(a.x,a.y,b.x,b.y);
                colors[at]=arc.violet?new Vector4(.58f,.32f,1,power):new Vector4(1,.61f,.19f,power);
            }
            foreach(var arc in strokes)
            {
                Light(arc.start,arc.end,arc,1);
                if(arc.split is Vector2 end) Light(Vector2.Lerp(arc.start,arc.end,.39f),end,arc,.65f);
            }
            Shader.SetGlobalInteger(ArcCount,count);
            if(count==0) return;
            Shader.SetGlobalVectorArray(ArcLines,lines);
            Shader.SetGlobalVectorArray(ArcColors,colors);
        }

        internal void Begin()
        {
            if(strokes.Count==0) return;
            strokes.Clear();
            SetVerticesDirty();
        }

        internal void Trace(Vector2 start,Vector2 end,float width,float alpha,float time,bool violet,Vector2? split)
        {
            if((start-end).sqrMagnitude<4 || width<.08f || alpha<=0) return;
            strokes.Add(new Stroke {start=start,end=end,width=width,alpha=alpha,time=time,violet=violet,split=split});
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            foreach(var stroke in strokes)
            {
                Vector2 delta=stroke.end-stroke.start;
                float length=delta.magnitude;
                Vector2 axis=delta/length;
                var normal=Vector2.Perpendicular(axis);
                float time=stroke.time;
                // Stay within uGUI's 16-bit mesh if many simultaneous bolts overlap.
                if(mesh.currentVertCount+2*(spine.Length+secondary.Length+5*fork.Length)>=65000) break;
                int count=Path(spine,stroke.start,stroke.end,time,0);
                if(stroke.split is Vector2 terminal)
                {
                    var branch=stroke;
                    branch.width*=.59f;
                    branch.alpha*=.94f;
                    var root=spine[RoundToInt(count*.39f)];
                    if((terminal-root).sqrMagnitude>4)
                        Ribbon(mesh,secondary,Path(secondary,root,terminal,time,17),branch,false);
                }
                // Fine forks move with the parent channel instead of popping
                // between unrelated points. Their ends burn away to a hairline.
                int branches=Min(5,CeilToInt(length/113));
                for(int j=0;j<branches;j++)
                {
                    float at=(j+.43f+.12f*Sin(j*6.7f+time*5))*Min(111,length);
                    float u=Min(.91f,at/length)*count;
                    int index=FloorToInt(u);
                    Vector2 root=Vector2.Lerp(spine[index],spine[index+1],u-index);
                    float side=j%2==0?1:-1;
                    float tail=SmoothStep(0,1,(length-j*113)/82)*Min(115,length*.23f)*(.76f+.23f*Sin(9*time+j*11));
                    if(tail<2) continue;
                    var tip=root+tail*(axis*.87f+normal*side*(.58f+.22f*Cos(time*6+5*j)));
                    int n=Path(fork,root,tip,time,8+j*9);
                    Ribbon(mesh,fork,n,stroke,true);
                }
                Ribbon(mesh,spine,count,stroke,false);
            }
        }

        static int Path(Vector2[] points,Vector2 from,Vector2 to,float time,float seed)
        {
            Vector2 delta=to-from;
            float length=delta.magnitude;
            Vector2 normal=Vector2.Perpendicular(delta)/length;
            int count=Clamp(CeilToInt(length/1.65f),4,points.Length-1);
            // Drift the broad bends and finer leaders at different speeds.
            // Both noise coordinates are continuous, including during growth.
            float leader=seed+time*4.2f;
            float gain=Min(1,length/135);
            points[0]=from;
            points[count]=to;
            for(int i=1;i<count;i++)
            {
                float u=(float)i/count;
                float d=u*length;
                float offset=gain*((PerlinNoise(d*.017f+seed-time*.86f,leader+.43f)-.5f)*33
                    +(PerlinNoise(d*.059f+seed+time*1.72f,leader*1.7f)-.5f)*13
                    +(PerlinNoise(d*.151f+seed-time*3.3f,leader*2.56f)-.5f)*5);
                float pin=SmoothStep(0,1,Min(d,length-d)/17);
                points[i]=from+delta*u+normal*(offset*pin);
            }
            return count;
        }

        static void Ribbon(VertexHelper mesh,Vector2[] pts,int count,Stroke stroke,bool branch)
        {
            Vector2 chord=pts[count]-pts[0];
            var normal=Vector2.Perpendicular(chord.normalized);
            float length=chord.magnitude;
            for(int i=0;i<=count;i++)
            {
                float t=(float)i/count;
                float d=t*length;
                float pulse=.96f+.15f*Sin(.054f*d-stroke.time*26)+.085f*Sin(.177f*d+stroke.time*17);
                float size=stroke.width*pulse*(branch?.48f*(1-.87f*t):1);
                float alpha=stroke.alpha*(branch?.91f*(1-t*t):1);
                // Parallel edges avoid overlapping wedges at sharp bends. The
                // shader resolves subpixel filaments and glow across the ribbon.
                Color32 tint=Inlay.C(stroke.violet?0x9033ff:0xff8409,alpha);
                float phase=d*.024f-stroke.time*7;
                int k=mesh.currentVertCount;
                Vector2 left=pts[i]-normal*(size*14),right=pts[i]+normal*(size*14);
                mesh.AddVert(new Vector3(left.x,-left.y),tint,new Vector2(-14,phase));
                mesh.AddVert(new Vector3(right.x,-right.y),tint,new Vector2(14,phase));
                if(i==0) continue;
                mesh.AddTriangle(k-2,k,k+1);
                mesh.AddTriangle(k-2,k+1,k-1);
            }
        }
    }
}
