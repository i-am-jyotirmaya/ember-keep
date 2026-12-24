using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static Emberkeep.Editor.Grove;

namespace Emberkeep.Editor
{
    // Bramble V2. All details are baked into the three moving parts.
    internal static class Arbor
    {
        static Vector3 Cubic(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
        {
            float u=1-t;
            return u*u*u*a + 3*t*u*(u*b + t*c) + t*t*t*d;
        }

        static void Strand(Grove g, Func<float,Vector3> curve, int steps, int sides,
            float start, float end, int bark, int tip)
        {
            var path=new Vector3[steps+1];
            var radii=new float[steps+1];
            for(int i=0;i<=steps;i++)
            {
                float t=i/(float)steps;
                path[i]=curve(t);
                radii[i]=Lerp(start,end,t);
            }
            g.Tube(path,radii,C(bark),C(tip),sides);
        }

        // Raised, uneven cambium ridges spiral around the woody core. The
        // frame uses the projected tangent to keep the ridges continuous.
        static void Bough(Grove g, Func<float,Vector3> axis, float baseRadius, float endRadius,
            int steps, int ridges, float turns)
        {
            Strand(g,axis,steps,ridges>=4?12:8,baseRadius*.89f,endRadius*.89f,0x402e23,0xa47941);
            for(int j=0;j<ridges;j++)
            {
                float phase=2*PI*j/ridges+.82f;
                Vector3 Ridge(float t)
                {
                    Vector3 tangent=(axis(t+.001f)-axis(t-.001f)).normalized;
                    Vector3 side=Vector3.Cross(tangent,Vector3.forward).normalized;
                    Vector3 depth=Vector3.Cross(tangent,side);
                    float angle=phase+2*PI*turns*t+.26f*Sin(8*t+phase);
                    return axis(t)+(side*Cos(angle)+depth*Sin(angle))*
                        (Lerp(baseRadius,endRadius,t)*(.74f+.08f*Cos(19*t-phase)));
                }
                float thickness=.34f+.07f*Cos(phase);
                bool green=j%3==2;
                Strand(g,Ridge,steps,6,baseRadius*thickness,endRadius*thickness,
                    green?0x254227:0x6b4a2c,green?0x96ac44:0xd9b971);
            }
        }

        static void Spray(Grove g, Vector3 start, Vector3 direction, float length, int count, int seed)
        {
            var axis=direction.normalized;
            var side=Vector3.Cross(axis,Vector3.forward).normalized;
            for(int i=0;i<count;i++)
            {
                float angle=(i-(count-1)*.5f)*.44f+.12f*Sin(seed+i*11);
                float tilt=Cos(i*17+seed);
                var dir=axis*Cos(angle)+side*Sin(angle)+Vector3.back*(.2f+.28f*tilt);
                float size=length*(1-.35f*Abs(angle)+.12f*tilt);
                var normal=(Vector3.back+side*(.75f*tilt)).normalized;
                int highlight=((i+seed)%3) switch {0=>0xb2ca4c,1=>0x75a847,_=>0x558e37};
                g.Leaf(start,start+dir*size,normal,size*(.21f+.04f*Sin(i+seed)),C(0x173e2c),C(highlight));
            }
        }

        public static void Tail(Grove g)
        {
            // A single sweep down from the spine curls out from behind the
            // legs. The three distal forks continue the twist into thin wood.
            var bend=V(-1.47f,-1.27f,.26f);
            Vector3 Spine(float t) => t<.5f
                ? Cubic(V(0,.21f,-.02f),V(.12f,-.55f,.8f),V(-.51f,-1.37f,.75f),bend,t*2)
                : Cubic(bend,V(-2.43f,-1.17f,-.23f),V(-2.57f,-.58f,-.44f),V(-3.19f,-.76f,-.59f),2*t-1);
            Bough(g,Spine,.382f,.113f,66,6,1.82f);

            // The breast scales wrap underneath the hip and become narrower
            // as they converge on the three forks. Stagger the overlap.
            Vector3 Ventral(float t,float angle)
            {
                Vector3 axis=(Spine(t+.001f)-Spine(t-.001f)).normalized;
                Vector3 up=Vector3.Cross(axis,Vector3.forward).normalized;
                return -up*Cos(angle)+Vector3.Cross(axis,up)*Sin(angle);
            }
            for(int row=0;row<18;row++)
            for(int j=-2;j<=2;j++)
            {
                float t=.081f+row*.048f+Abs(j)*.013f;
                float a=.56f*j+.09f*Sin(t*9);
                float r=Lerp(.382f,.113f,t), end=t+.06f+.012f*Cos(t*6);
                var n=Ventral(t,a);
                var p=Spine(t)+n*(.83f*r);
                var q=Spine(end)+Ventral(end,a+.11f*j)*(1.02f*r);
                var tip=Color.Lerp(C(0xe9bc68),C(0x77973f),.34f*Abs(j)+.12f*Sin(7*row));
                g.Plate(p,q,n,r*.43f,r*.31f,C(0x59371e),tip);
            }

            Vector3 Leader(float t) => Cubic(Spine(1),V(-3.82f,-.95f,-.74f),
                V(-4.39f,-.26f,-.66f),V(-4.02f,.45f,-.44f),t);
            Vector3 Low(float t) => Cubic(Spine(.79f),V(-3.28f,-.88f,-.3f),
                V(-3.4f,-1.91f,-.49f),V(-4.48f,-1.22f,-.77f),t);
            Vector3 High(float t) => Cubic(Spine(.89f),V(-3.3f,-.42f,-.65f),
                V(-3.1f,.02f,-.53f),V(-3.62f,.34f,-.7f),t);
            Bough(g,Leader,.116f,.004f,28,4,.95f);
            Bough(g,Low,.086f,.003f,27,3,1.04f);
            Bough(g,High,.077f,.003f,22,3,.87f);

            void Shoot(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float radius, int seed)
            {
                Vector3 Axis(float t) => Cubic(a,b,c,d,t);
                Bough(g,Axis,radius,.003f,17,2,.71f);
                Spray(g,Axis(.72f),d-c,.26f,3,seed);
            }
            Shoot(Leader(.27f),V(-3.95f,-.7f,-.86f),V(-4.57f,-.86f,-.62f),V(-4.57f,-.21f,-.69f),.057f,1);
            Shoot(Leader(.63f),V(-4.17f,.21f,-.71f),V(-3.68f,.28f,-.55f),V(-3.77f,.64f,-.5f),.04f,2);
            Shoot(Low(.53f),V(-3.59f,-1.66f,-.6f),V(-4.01f,-1.78f,-.8f),V(-4.24f,-1.6f,-.89f),.041f,3);
            Shoot(High(.53f),V(-3.17f,.03f,-.69f),V(-2.91f,.08f,-.56f),V(-2.94f,.38f,-.69f),.037f,5);
            Shoot(Spine(.65f),V(-2.57f,-1.13f,-.2f),V(-2.64f,-1.84f,-.29f),V(-3.22f,-1.5f,-.47f),.072f,6);
            Spray(g,High(.76f),V(-.92f,.53f,.18f),.28f,3,4);
            Spray(g,Low(.85f),V(-1,.39f,.48f),.31f,3,7);
            Spray(g,Leader(.49f),V(-1,.59f,-.4f),.315f,3,8);
            Spray(g,Leader(.89f),V(-.53f,1,.13f),.24f,3,9);
            Spray(g,Low(.22f),V(-1,-.03f,.3f),.34f,3,10);
            g.Flower(Leader(.49f)+V(0,0,-.076f),V(.14f,.21f,-1).normalized,.112f,C(0xe98296));

            // Dorsal spines grow between overlapping leaf scales. Use the
            // same tangent as the bark to follow the tight bend at the hip.
            for(int i=0;i<12;i++)
            {
                float t=.13f+.069f*i, r=Lerp(.382f,.113f,t);
                var forward=(Spine(t+.01f)-Spine(t-.01f)).normalized;
                var up=Vector3.Cross(forward,Vector3.forward).normalized;
                var root=Spine(t)+up*(.75f*r);
                float size=.39f-.21f*t+.054f*Sin(i*3.8f);
                var tip=root+size*(forward*1.32f+up);
                Strand(g,u=>Cubic(root,root+up*size*.61f,tip-forward*size*.82f,tip,u),
                    9,7,r*.48f,.003f,0x534023,0xe9ca7d);
                var node=Spine(t)+r*(.39f*up+Vector3.back*.74f);
                Spray(g,node,forward+up*.32f,size*1.38f,i%3==0?4:2,i);
            }
        }

        // One scalloped lobe of living membrane. Sample both the veins and
        // the web from the same bowed surface so they bend together in flight.
        static void Web(Grove g, int s, int lobe, Func<float,Vector3> upper, Func<float,Vector3> lower)
        {
            const int rows=38, cols=32;
            Vector3 Surface(float u,float v)
            {
                float fullness=4*v*(1-v);
                float notch=.126f*fullness+.012f*Sin(8*PI*v)*Sin(PI*v);
                float t=u-notch*u*u*u;
                var p=Vector3.Lerp(upper(t),lower(t),v);
                float crease=1-Abs(2*v-1);
                p.z+=Sin(PI*t)*(.24f*fullness-.13f*crease+.018f*Sin(6*PI*v));
                p.z+=.036f*t*t*Sin(5*PI*v);
                return p;
            }

            int first=0;
            for(int i=0;i<=rows;i++)
            {
                float u=Max(.009f,i/(float)rows);
                for(int j=0;j<=cols;j++)
                {
                    float v=j/(float)cols, fullness=Sin(PI*v);
                    float light=u*(.21f+.68f*fullness)+.084f*Sin(lobe*3.2f);
                    light+=.053f*Sin(v*18+u*5)+.045f*Sin(49*u-8*Abs(2*v-1));
                    var c=Color.Lerp(C(0x103628),C(0x51963f),SmoothStep(0,1,1.62f*light));
                    c=Color.Lerp(c,C(0xbfce52),Clamp01(2*light-1));
                    if(i==rows) c=Color.Lerp(c,C(0xe8d676),.8f);
                    int k=g.Point(Surface(u,v),c);
                    if(i==0 && j==0) first=k;
                    if(i==0 || j==0) continue;
                    int a=first+(i-1)*(cols+1)+j-1;
                    if(s>0) g.Quad(a,k-1,k,a+1);
                    else g.Quad(a,a+1,k,k-1);
                }
            }

            Strand(g,t=>Surface(t,.5f)+Vector3.back*.008f,rows,6,.025f,.007f,0x718a31,0xf7da77);
            for(int i=0;i<8;i++)
            for(int sign=-1;sign<=1;sign+=2)
            {
                float root=.088f+.093f*i+.018f*sign;
                Vector3 Vein(float t)
                {
                    float u=root+.18f*t*(1.6f-.6f*t);
                    return Surface(u,.5f+sign*(.31f*t+.18f*t*t))+Vector3.back*.005f;
                }
                Strand(g,Vein,9,5,.013f,.003f,0xbac74c,0x53793b);
                Vector3 Fork(float t) => Surface(root+.121f+.164f*t,.5f+sign*(.181f+.132f*t))
                    +Vector3.back*.005f;
                Strand(g,Fork,6,4,.007f,.001f,0xa0b54c,0x8dab3e);
            }
        }

        public static void Wing(Grove g,int s)
        {
            Vector3 P(float x,float y,float z) => V(s*x,y,z);
            var wrist=P(1.62f,1.38f,-.08f);
            Vector3 Arm(float t) => Cubic(P(-.17f,-.16f,.03f),P(.61f,.11f,.12f),P(.84f,1.26f,-.22f),wrist,t);
            Bough(g,Arm,.245f,.143f,31,5,.96f);

            // Each digit controls the edges of both adjacent web panels.
            Vector3 Digit(int index,float t) => index switch
            {
                0=>Cubic(wrist,P(2.52f,2.15f,-.1f),P(3.55f,2.09f,.02f),P(4.28f,.85f,.37f),t),
                1=>Cubic(wrist,P(2.33f,1.58f,0),P(3.23f,.93f,.56f),P(3.84f,-.16f,.86f),t),
                2=>Cubic(wrist,P(2.09f,1.29f,.15f),P(2.8f,.36f,.84f),P(3.04f,-.76f,1.14f),t),
                3=>Cubic(wrist,P(1.9f,1,.18f),P(2.15f,-.022f,.86f),P(2.03f,-1.25f,1.26f),t),
                4=>Cubic(wrist,P(1.65f,.87f,.2f),P(1.27f,-.38f,.76f),P(.95f,-1.35f,1),t),
                _=>Cubic(wrist,P(1.25f,1,.1f),P(.49f,.41f,.45f),P(-.06f,-.64f,.5f),t)
            };
            for(int i=0;i<=5;i++)
            {
                Vector3 Finger(float t) => Digit(i,t);
                if(i>0) Web(g,s,i,t=>Digit(i-1,t),Finger);
                Bough(g,Finger,i==0?.141f:.081f,.022f,i==0?42:31,i==0?5:2,1.24f+.13f*i);
                var tip=Finger(1);
                var direction=(tip-Finger(.85f)).normalized;
                Strand(g,t=>Cubic(Finger(.926f),tip,tip+.082f*direction,
                    tip+.21f*direction+P(.039f,-.046f,-.067f),t),10,8,.055f,.002f,0x88703d,0xefd58a);
            }

            // Hooked leading claws and swept sprays break up the smooth
            // silhouette. The smaller leaves shelter the wrist and elbow.
            for(int i=0;i<3;i++)
            {
                var basePoint=Digit(0,i*.13f);
                var tip=basePoint+P(.25f+.082f*i,.85f-i*.14f,-.22f);
                Strand(g,t=>Cubic(basePoint,basePoint+P(-.12f,.36f,-.15f),
                    tip+P(-.26f,-.11f,.04f),tip,t),14,11,.145f-.025f*i,.003f,0x47311e,0xf4d993);
            }
            for(int i=0;i<8;i++)
            {
                float t=.16f+.108f*i;
                Spray(g,Arm(t)+V(0,0,-.137f),P(.74f,.69f-.11f*i,-.07f),.58f-.025f*i,3,i+5);
            }
            for(int i=0;i<10;i++)
            {
                float t=.025f+i*.087f;
                var dir=(Digit(0,t+.08f)-Digit(0,t)).normalized;
                Spray(g,Digit(0,t)+V(0,0,-.1f+.07f*t),dir+P(0,.22f,-.09f),.53f-.25f*t,3,i+2);
            }
            for(int i=1;i<=5;i++)
            {
                var dir=(Digit(i,.46f)-Digit(i,.11f)).normalized;
                Spray(g,Digit(i,.11f)+Vector3.back*.115f,dir,.59f-.032f*i,3,i+7);
            }
        }
    }
}
