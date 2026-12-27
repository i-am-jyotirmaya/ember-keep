using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;
using static Emberkeep.Inlay;

namespace Emberkeep
{
    // One batched surface for both dragons, including simultaneous impacts.
    // Local coordinates follow the HUD convention of positive Y down.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class BreathFX : Graphic
    {
        // Horizontal UV slots are decoded by Breath.shader and Powder.hlsl.
        internal enum Brush
        {
            Flame, Frost, Rock, Crystal, Shard, Smoke, Light, Vapor, Ignition,
            Ribbon, Spark, Moon, Petal, Flake, Bolt, Ember, Star, Jewel, Ring,
            Feather, Blossom, Prism, Ruby
        }

        struct Cast
        {
            public Vector2 point,back;
            public Element kind;
            public float age,size,wake;
            public bool special;
        }

        struct Gas
        {
            public Vector2 center,up;
            public Brush brush;
            public float width,height,alpha;
            public int tint,style;
        }
        struct Knot
        {
            public Vector2 center,span;
            public Color32 color;
            public bool first;
        }
        readonly List<Knot> knots=new(128);
        readonly List<Gas> gas=new(160);
        readonly List<Cast> casts=new(12);
        internal bool Active => casts.Count+gas.Count+knots.Count>0;
        static readonly Vector2 Sky=new(0,-1);
        static readonly int Clock=Shader.PropertyToID("_Clock");
        Texture2D noise;
        Material paint;
        float time;

        internal void Prepare()
        {
            // A tiny, tileable random field, sampled at multiple scales in
            // the shader. Don't advance the combat or flock RNGs.
            var data=new Color32[64*64];
            var random=new System.Random(317);
            for(int i=0;i<data.Length;i++)
                data[i]=new Color32((byte)random.Next(256),(byte)random.Next(256),(byte)random.Next(256),255);
            noise=new Texture2D(64,64,TextureFormat.RGBA32,false,true)
                {name="Breath turbulence",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Bilinear};
            noise.SetPixels32(data);
            noise.Apply(false,true);
            paint=new Material(Resources.Load<Shader>("Emberkeep/Breath"));
            paint.SetTexture("_Noise",noise);
            paint.SetTexture("_Rock",Resources.Load<Texture>("Emberkeep/Earth cast"));
            paint.SetTexture("_Ice",Resources.Load<Texture>("Emberkeep/Ice cast"));
            paint.SetTexture("_Shard",Resources.Load<Texture>("Emberkeep/Ice shard"));
            paint.SetTexture("_Smoke",Resources.Load<Texture>("Emberkeep/Smoke"));
            material=paint;
        }

        protected override void OnDestroy()
        {
            if(paint) Destroy(paint);
            if(noise) Destroy(noise);
            base.OnDestroy();
        }

        internal void Begin()
        {
            if(!Active) return;
            knots.Clear();
            gas.Clear();
            casts.Clear();
            SetVerticesDirty();
        }

        void SetClock(float seconds)
        {
            if(!Active)
            {
                time=seconds;
                paint.SetFloat(Clock,time);
                SetVerticesDirty();
            }
        }

        void Add(Cast cast,float seconds)
        {
            SetClock(seconds);
            casts.Add(cast);
        }

        internal void Puff(float seconds,Brush brush,Vector2 center,Vector2 up,float width,float height,
            int tint,float opacity,int style=0)
        {
            if(opacity<.005f || width<.2f || height<.2f) return;
            SetClock(seconds);
            gas.Add(new Gas{center=center,up=up,width=width,height=height,alpha=opacity,
                tint=tint,brush=brush,style=style});
        }

        // Supply a continuous pair of edges at each sample. Sharing the
        // seam keeps a curved wake free of overlapping, over-bright joints.
        internal void Thread(float seconds,Vector2 center,Vector2 halfWidth,int tint,float alpha,bool first)
        {
            SetClock(seconds);
            knots.Add(new Knot{center=center,span=halfWidth,color=C(tint,alpha),first=first});
        }

        internal void Kindle(Vector2 lip,float size,float seconds)
        {
            if(size>1)
                Add(new Cast{point=lip,back=Sky,wake=.37f,size=size,age=-1,kind=Element.Fire},seconds);
        }

        internal void Submit(Siege g,Shot shot,float seconds,float size,float age=-1)
        {
            // Ground contacts follow the boards through camera movement.
            // A wave hitting Pip early stops right where it met the cart.
            float lane=shot.technique==Technique.GroundWave ?
                Lerp(shot.start.x,shot.target,shot.progress):shot.target;
            Vector2 center=age>=0 ? new Vector2(lane-g.Scroll,842) : shot.position;
            var tail=age<0 ? shot.At(Max(0,shot.progress-.1f),(shot.caster??g.Lead).Face,g.Scroll)-center : Sky;
            tail.x*=g.Width;
            center.x*=g.Width;
            Add(new Cast{point=center,back=tail.sqrMagnitude>1 ? tail.normalized:Sky,
                wake=SmoothStep(0,1,tail.magnitude/size)*(shot.spell==Spell.Riposte?.18f:1),
                size=size,age=age,kind=shot.element,special=shot.technique is Technique.Fault or Technique.Inferno},seconds);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            foreach(var puff in gas)
                Stamp(mesh,puff.brush,puff.center,puff.width,puff.height,puff.tint,puff.alpha,puff.up,puff.style);
            foreach(var k in knots)
            {
                int i=mesh.currentVertCount;
                Corner(mesh,k.center-k.span,k.color,Brush.Ribbon,0,0);
                Corner(mesh,k.center+k.span,k.color,Brush.Ribbon,1,0);
                if(k.first) continue;
                mesh.AddTriangle(i-2,i-1,i);
                mesh.AddTriangle(i,i-1,i+1);
            }
            foreach(var c in casts)
            {
                if(c.age<0) Flight(mesh,c);
                else if(c.kind==Element.Earth) Shatter(mesh,c);
                else Burst(mesh,c);
            }
        }

        static Vector2 Unit(float a)=>new(Cos(a),Sin(a));

        static void Corner(VertexHelper mesh,Vector2 p,Color32 color,Brush brush,float u,float v)
        {
            mesh.AddVert(new Vector3(p.x,-p.y),color,new Vector2(2*(int)brush+u,v));
        }

        static void Stamp(VertexHelper mesh,Brush brush,Vector2 p,float width,float height,
            int tint,float alpha,Vector2 up,int style=0)
        {
            if(alpha<.005f || width<.2f || height<.2f) return;
            var across=Vector2.Perpendicular(up)*(.5f*width);
            var along=up*(.5f*height);
            int i=mesh.currentVertCount;
            Color32 color=C(tint,alpha);
            // Each vertical UV band carries one outfit in the same material.
            float v=2*style;
            Corner(mesh,p-along-across,color,brush,0,v);
            Corner(mesh,p+along-across,color,brush,0,v+1);
            Corner(mesh,p+along+across,color,brush,1,v+1);
            Corner(mesh,p-along+across,color,brush,1,v);
            mesh.AddTriangle(i,i+1,i+2);
            mesh.AddTriangle(i,i+2,i+3);
        }

        void Flight(VertexHelper mesh,Cast c)
        {
            bool frost=c.kind==Element.Ice;
            float s=c.size;
            int light=frost ? 0x63eaff:0xff5909;
            Vector2 side=Vector2.Perpendicular(c.back);
            // A cool plume leaves ice needles in the wake. Hot gas expands
            // into soot and the sparks curl upward as they lose momentum.
            for(int i=0;i<8;i++)
            {
                float f=Repeat(time*1.93f+i*.381966f,1);
                float r=s*(.66f+f*1.1f);
                Vector2 p=c.point+(c.back*(.34f+2.94f*f*c.wake)+side*(.52f*f*Sin(i*34+2*f))
                    +Sky*(f*f*(frost?-.37f:.82f)))*s;
                Stamp(mesh,Brush.Smoke,p,r,r,frost?0xb2edff:0x582c35,
                    (frost?.37f:.7f)*Sin(PI*f)*c.wake,Unit(i*17+f*2));
            }
            Stamp(mesh,Brush.Light,c.point,2.5f*s,2.5f*s,light,.52f,Sky);
            float length=s*(frost?3.83f:3.38f)*(.53f+.47f*c.wake);
            Stamp(mesh,frost?Brush.Frost:Brush.Flame,c.point+.31f*length*c.back,
                s*(frost?1.32f:2.26f),length,0xffffff,1,c.back);
            if(frost)
                Stamp(mesh,Brush.Crystal,c.point,1.32f*s,1.45f*s,0xffffff,1,-c.back);

            for(int i=0;i<(c.special?25:16);i++)
            {
                float f=Repeat(time*(2+.41f*Sin(i*3))+i*.618034f,1);
                float scatter=Sin(i*7.71f+3*f);
                var p=c.point+s*(c.back*(3.22f*f*c.wake)+side*((.27f+.84f*f)*scatter));
                float shine=Sin(f*PI);
                if(frost)
                {
                    float r=(.08f+.22f*shine)*s;
                    Stamp(mesh,Brush.Shard,p,r*.48f,r,0xffffff,shine,Unit(i*15+f*7));
                    if(i%3==0) Stamp(mesh,Brush.Light,p,r*1.9f,r*1.9f,0xd6ffff,shine*.69f,Sky);
                }
                else
                {
                    p+=Sky*.53f*f*f*s;
                    Stamp(mesh,Brush.Light,p,s*.33f,s*.33f,light,shine*.93f,Sky);
                    Stamp(mesh,Brush.Light,p,s*.094f,s*.27f,0xffed87,shine*1.7f,c.back);
                }
            }
        }

        void Burst(VertexHelper mesh,Cast c)
        {
            float s=c.size;
            float t=c.age/.68f;
            bool frost=c.kind==Element.Ice;
            int glow=frost ? 0x77ebff:0xff7006;
            var center=c.point;
            Stamp(mesh,Brush.Light,center,s*(2.1f+t*2),s*.65f,glow,1-t,Sky);
            for(int i=-2;i<=2;i++)
            {
                float drift=i*(.31f+.46f*t);
                float rise=(.32f+Sin(i*13+time*.7f)*.17f+t)*s;
                var p=center+new Vector2(drift*s,-rise*(frost?.48f:1));
                Stamp(mesh,Brush.Smoke,p,s*(1+t),s*(1+1.2f*t),frost?0xc0faff:0x643831,
                    .57f*(1-t),Unit(2*i+1.2f*t));
                if(frost)
                {
                    float growth=SmoothStep(0,1,t/.15f)*(1-SmoothStep(0,1,(t-.32f)/.66f));
                    float spike=s*(1.17f-.19f*Abs(i))*growth;
                    var angle=Unit(-PI*.5f+.39f*i);
                    Stamp(mesh,Brush.Shard,center+Vector2.right*.28f*s*i+angle*.42f*spike,
                        spike*.44f,spike,0xb3efff,1-t,angle);
                    continue;
                }
                float h=s*Max(0,1-t*1.5f)*(2.64f-Abs(i)*.63f+.36f*Sin(7*i+19*time));
                var wind=Unit(-PI*.5f+.17f*i);
                Stamp(mesh,Brush.Flame,center+Vector2.right*drift*s+wind*.36f*h,h*.68f,h,0xffffff,1-t,wind);
            }
            for(int i=0;i<19;i++)
            {
                float f=Clamp01(t*(1.08f+.49f*(1+Cos(i*15))));
                float fade=1-f*f;
                float height=s*(.36f+1.3f*Abs(Sin(i*7.21f)));
                var p=center+new Vector2(s*2.24f*f*Cos(i*2.4f),-height*f*(frost ? 3.9f*(1-f) : 1.65f));
                if(frost)
                    Stamp(mesh,Brush.Shard,p,.18f*s*fade,.49f*s*fade,0xffffff,fade,Unit(i*9+t*10));
                else
                {
                    Stamp(mesh,Brush.Light,p,s*.35f,s*.35f,glow,fade,Sky);
                    Stamp(mesh,Brush.Light,p,s*.09f,s*.19f,0xffe688,fade,Sky);
                }
            }
        }

        // Split the painted boulder into uneven pieces of the actual shell.
        // The outer edge keeps its old UVs. The fresh underside is dark stone.
        void Shatter(VertexHelper mesh,Cast c)
        {
            float s=c.size;
            float t=c.age;
            float fade=1-SmoothStep(0,1,(t-.37f)/.35f);
            float split=SmoothStep(0,1,t/.085f);
            float pose=-(time-t)*142*Deg2Rad;
            for(int i=0;i<7;i++)
            {
                float r=(.63f+1.51f*t)*s;
                var p=c.point+new Vector2((i-3)*s*(.19f+t*.75f),-s*(.18f+t*.56f));
                Stamp(mesh,Brush.Smoke,p,r*1.43f,r,0xd9aa68,.76f*fade,Unit(5*i+2*t));
            }
            int n=c.special?13:10;
            for(int i=0;i<n;i++)
            {
                float v=.5f+.5f*Cos(i*4.54f);
                float dx=(i%2==0?1:-1)*(.26f+.72f*v);
                float duration=.31f+.187f*Abs(Sin(i*2.71f));
                float flight=t/duration;
                float hop=flight<1?4*flight*(1-flight):Max(0,(flight-1)*(1.38f-flight)*4.5f);
                float h=hop*(.58f+1.06f*(1-v));
                var foot=c.point+new Vector2(dx*s*t*4.28f,.18f*s*Sin(i*32));
                var center=Vector2.Lerp(c.point,foot+Sky*s*(.17f*fade+h),split);
                Stamp(mesh,Brush.Light,foot,s*.71f,s*.19f,0x321520,.73f*fade/(1+h),Sky);

                float a=(i+.13f*Sin(i*37))*2*PI/n;
                float b=i==n-1?2*PI:(i+1+.13f*Sin((i+1)*37))*2*PI/n;
                var u=Unit(a)*.495f;
                var vtx=Unit(b)*.495f;
                var hinge=(u+vtx)*(.34f*split);
                float spin=t*(5+7*v)*Sign(dx);
                var X=Unit(pose+spin)*s*fade*1.31f;
                var Y=-Vector2.Perpendicular(X)*(.72f+.28f*Cos(3*spin));
                Color32 tint=C(0xffffff,fade);
                // Reveal a small fracture face as each chunk rolls.
                int k=mesh.currentVertCount;
                var normal=Vector2.Perpendicular(X)*(.065f*split);
                Color32 cut=C(0x74442d,fade);
                Corner(mesh,center-X*hinge.x-Y*hinge.y+normal,cut,Brush.Rock,.5f,.5f);
                Corner(mesh,center+X*(u.x-hinge.x)+Y*(u.y-hinge.y)+normal,
                    cut,Brush.Rock,.5f+u.x,.5f+u.y);
                mesh.AddTriangle(k,k+1,k+2);
                mesh.AddTriangle(k+1,k+2,k+3);
                k+=2;
                for(int j=0;j<4;j++)
                {
                    Vector2 uv=j switch {0=>Vector2.zero,1=>u,2=>Unit((a+b)/2)*.495f,_=>vtx};
                    var p=center+X*(uv.x-hinge.x)+Y*(uv.y-hinge.y);
                    Corner(mesh,p,tint,Brush.Rock,.5f+uv.x,.5f+uv.y);
                }
                mesh.AddTriangle(k,k+1,k+2);
                mesh.AddTriangle(k,k+2,k+3);
            }
        }
    }
}
