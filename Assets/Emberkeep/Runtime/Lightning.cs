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
        readonly Vector2[] spine=new Vector2[225],secondary=new Vector2[129];
        readonly Vector2[] fork=new Vector2[36];
        const int Columns=10;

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
                int branches=Min(5,FloorToInt(length/118));
                for(int j=0;j<branches;j++)
                {
                    float at=(j+.45f+.12f*Sin(j*6.7f+time*5))/(branches+.35f);
                    Vector2 root=spine[RoundToInt(count*at)];
                    float side=j%2==0?1:-1;
                    float tail=Min(115,length*.23f)*(.76f+.23f*Sin(9*time+j*11));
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
            int count=Clamp(CeilToInt(length/3.6f),4,points.Length-1);
            // Strike along the direct chord. Each leader jumps to a new
            // irregular set of short steps, with a finer continuous tremor.
            float leader=Floor(time*17)+seed;
            float gain=Min(1,length/135);
            points[0]=from;
            points[count]=to;
            for(int i=1;i<count;i++)
            {
                float u=(float)i/count;
                float d=u*length;
                float offset=gain*((PerlinNoise(d*.032f+seed,leader+.43f)-.5f)*20
                    +(PerlinNoise(d*.119f+leader,time*12)-.5f)*9);
                float pin=SmoothStep(0,1,Min(d,length-d)/17);
                points[i]=from+delta*u+normal*(offset*pin);
            }
            return count;
        }

        static void Ribbon(VertexHelper mesh,Vector2[] pts,int count,Stroke stroke,bool branch)
        {
            int outer=stroke.violet?0x9816ff:0xff7805;
            int hot=stroke.violet?0xffdb63:0xffdc36;
            var axis=Vector2.Perpendicular(pts[count]-pts[0]).normalized;
            for(int i=0;i<=count;i++)
            {
                float t=(float)i/count;
                float pulse=.93f+.16f*Sin(23*t-stroke.time*34)+.1f*Sin(77*t+stroke.time*19);
                float size=stroke.width*pulse*(branch?.46f*(1-.89f*t):1);
                float alpha=stroke.alpha*(branch?.85f*(1-t*t):1);
                var across=Vector2.Perpendicular(pts[Min(count,i+1)]-pts[Max(0,i-1)]).normalized;
                int start=mesh.currentVertCount;
                // Blend toward the overall normal on the outer edge to
                // avoid overlapping bright wedges at the sharpest bends.
                for(int col=0;col<Columns;col++)
                {
                    int band=col<5?4-col:col-5;
                    float radius=band switch {0=>.52f,1=>1.24f,2=>2.6f,3=>5.7f,_=>12f};
                    float falloff=band switch {0=>1,1=>.96f,2=>.53f,3=>.2f,_=>0};
                    int tint=band switch {0=>0xfffffc,1=>hot,_=>outer};
                    Vector2 wide=Vector2.Lerp(across,axis,Min(1,radius*.21f));
                    var p=pts[i]+wide*(radius*size*(col<5?-1:1));
                    mesh.AddVert(new Vector3(p.x,-p.y),Inlay.C(tint,alpha*falloff),Vector2.zero);
                    if(i==0 || col==0) continue;
                    int k=start+col;
                    mesh.AddTriangle(k-Columns-1,k-1,k);
                    mesh.AddTriangle(k-Columns-1,k,k-Columns);
                }
            }
        }
    }
}
