using UnityEngine;
using static UnityEngine.Mathf;
using static Emberkeep.Editor.Grove;

namespace Emberkeep.Editor
{
    internal static class BrambleHead
    {
        // Lateral sections, from the nasal plate back to the atlas vertebra.
        // z, half breadth, ventral line and dorsal line.
        static readonly Vector4[] Profile={
            new(-2.32f,.016f,-.23f,-.21f), new(-2.275f,.21f,-.31f,-.057f),
            new(-2.19f,.32f,-.35f,.023f), new(-2.04f,.366f,-.35f,.065f),
            new(-1.87f,.37f,-.34f,.049f), new(-1.69f,.345f,-.32f,.074f),
            new(-1.49f,.367f,-.302f,.158f), new(-1.27f,.433f,-.29f,.28f),
            new(-1.07f,.499f,-.275f,.381f), new(-.86f,.575f,-.26f,.494f),
            new(-.61f,.665f,-.265f,.588f), new(-.31f,.737f,-.32f,.651f),
            new(.01f,.702f,-.44f,.683f), new(.28f,.614f,-.47f,.61f),
            new(.5f,.438f,-.356f,.47f), new(.64f,.03f,-.023f,.115f)
        };
        static Vector4 Section(float z)
        {
            for(int i=1;i<Profile.Length;i++)
                if(z<=Profile[i].x)
                    return Vector4.Lerp(Profile[i-1],Profile[i],InverseLerp(Profile[i-1].x,Profile[i].x,z));
            return Profile[Profile.Length-1];
        }
        static Vector3 Skin(float z,float a,float raised=0)
        {
            var p=Section(z);
            float x=Sin(a), y=Cos(a);
            return V(x*(p.y*(1-.105f*y)+raised), (p.z+p.w)*.5f+y*((p.w-p.z)*.5f+raised),z);
        }
        static Vector3 Eye(int s)=>V(.61f*s,.112f,-.963f);
        static Vector3 Out(int s)=>V(.736f*s,.026f,-.677f).normalized;
        static Vector3 Along(int s)=>V(.677f*s,0,.736f).normalized;
        static Vector3 Window(int s,float x,float y,float depth=0) =>
            Eye(s)+Along(s)*(.33f*x)+Vector3.up*(.099f*x+.146f*y*(1-.345f*x*x))
                +Out(s)*(depth-.051f*x*x-.024f*y*y);

        public static void Eyes(Grove g)
        {
            // The geometry is in the blink pivot's local space. The radial
            // coordinates drive the cornea shader independently for each eye.
            for(int s=-1;s<=1;s+=2)
            {
                var local=V(0,.112f,-.92f);
                const int ring=64;
                int middle=g.Point(Window(s,0,0,.07f)-local,Color.white);
                for(int i=1;i<=12;i++)
                {
                    float r=i/12f;
                    for(int j=0;j<ring;j++)
                    {
                        float a=2*PI*j/ring, x=Cos(a)*r,y=Sin(a)*r;
                        g.Point(Window(s,x,y,.068f*(1-r*r)+.002f)-local,Color.white,new Vector2(x*s,y));
                        int p=middle+1+(i-1)*ring+j,k=j==ring-1?p-ring+1:p+1;
                        if(i==1) g.Tri(middle,p,k);
                        else g.Quad(p-ring,p,k,k-ring);
                    }
                }
            }
        }

        static void Orbit(Grove g,int s)
        {
            // Concave black lash line, green inner lid, bark and gold brow.
            for(int i=0;i<=6;i++)
            {
                float r=new[]{.06f,.84f,.978f,1.061f,1.16f,1.34f,1.55f}[i];
                float h=new[]{-.06f,-.021f,.002f,.023f,.041f,.014f,-.092f}[i];
                Color c=C(new[]{0x101408,0x0c1510,0x100e0c,0x241d13,0x878444,0x4f542e,0x222518}[i]);
                for(int j=0;j<=56;j++)
                {
                    float a=j*PI/28;
                    int k=g.Point(Window(s,r*Cos(a),r*Sin(a),h),c);
                    if(i>0&&j>0) g.Quad(k-58,k-1,k,k-57);
                }
            }
            for(int i=0;i<10;i++)
            {
                float a=PI+.3f*i;
                float x=Cos(a)*1.25f,y=Sin(a)*1.23f;
                var t=Window(s,x,y,.015f);
                g.Plate(t-Out(s)*.017f,t+Along(s)*.16f+V(.032f*s,-.054f,.039f),Out(s),.057f,.043f,
                    C(0x443d28),C(i%3==0?0xd4ba6b:0xb99f54));
            }
            Vector3 S(float x,float y,float z)=>V(x*s,y,z);
            var wood=C(0x4b371c);
            var ridge=new[]{S(.346f,.048f,-1.53f),S(.455f,.107f,-1.291f),S(.571f,.232f,-1.06f),
                S(.666f,.339f,-.877f),S(.795f,.458f,-.617f),S(.871f,.541f,-.388f),S(.982f,.698f,-.11f)};
            g.Tube(ridge,new[]{.01f,.064f,.093f,.119f,.102f,.067f,.002f},C(0xcfaa5a),wood,13,.15f);
            for(int i=0;i<=4;i++)
            {
                var n=V(s*.84f,.56f,-.55f).normalized;
                g.Plate(ridge[i]+n*.042f,ridge[i+2]+n*.087f,n,.074f,.052f,
                    C(i<2?0x826730:0x46361c),C(i<2?0xffdf91:0xbca766));
            }
            // Swept zygomatic fins under the eye.
            for(int i=0;i<6;i++)
            {
                float k=i/5f;
                var a=S(.418f+.209f*k,-.158f+.188f*k,-1.16f+.53f*k);
                var b=S(.876f+.237f*k,-.153f+.584f*k,-.159f+.47f*k);
                var n=S(1,-.21f+.22f*k,-.45f);
                g.Tube(new[]{a,Vector3.Lerp(a,b,.4f)+S(.073f,-.046f,0),Vector3.Lerp(a,b,.69f),b},
                    new[]{.046f,.13f,.108f,.001f},C(0x433622),C(i%2>0?0xd6ac64:0x988245),9,.14f);
                g.Plate(a+S(.06f,-.01f,0),b+S(.034f,0,0),n,.097f,.118f,C(0x5b4525),C(0xc1b16a));
            }
        }

        static void Nostrils(Grove g,int s)
        {
            var center=V(.247f*s,-.012f,-2.122f);
            var n=V(.66f*s,.64f,-.47f).normalized;
            var d=V(.41f*s,.205f,.85f).normalized;
            var u=Vector3.Cross(n,d).normalized;
            for(int i=0;i<5;i++)
            {
                float r=new[]{.001f,.78f,1,1.35f,1.78f}[i], h=new[]{.048f,.058f,.071f,.082f,-.032f}[i];
                var c=C(new[]{0x100e0d,0x241a09,0x503217,0xc89d54,0x665124}[i]);
                for(int j=0;j<=24;j++)
                {
                    float a=j*PI/12;
                    int k=g.Point(center+n*h+r*(d*.123f*Cos(a)+u*.067f*Sin(a)),c);
                    if(i>0&&j>0) g.Quad(k-26,k-1,k,k-25);
                }
            }
        }

        static void Bough(Grove g,int s)
        {
            Vector3 S(float x,float y,float z)=>V(x*s,y,z);
            var dark=C(0x49331f); var horn=C(0xedd28a);
            // One old corkscrew branch per temple. Each strand spirals up
            // a changing cross section, then forks into smaller bony tines.
            var p=new[]{S(.397f,.411f,-.499f),S(.532f,.596f,-.195f),S(.676f,.727f,.063f),
                S(.862f,.862f,.331f),S(1.084f,.954f,.594f),S(1.312f,1.08f,.843f),
                S(1.495f,1.24f,1.047f),S(1.63f,1.427f,1.244f),S(1.73f,1.7f,1.476f)};
            var r=new[]{.23f,.228f,.213f,.177f,.151f,.117f,.082f,.051f,.002f};
            g.Tube(p,r,dark,horn,14,.16f);
            for(int k=0;k<7;k++)
            {
                var pts=new Vector3[25]; var widths=new float[25];
                for(int j=0;j<25;j++)
                {
                    float f=j/3f,t=f-Floor(f); int l=(int)f,h=Min(8,l+1);
                    float a=k*PI*2/7+f*.61f,rad=Lerp(r[l],r[h],t);
                    pts[j]=Vector3.Lerp(p[l],p[h],t)+rad*.91f*(S(.77f,0,-.64f)*Cos(a)+S(-.3f,.89f,-.36f)*Sin(a));
                    widths[j]=rad*(k%2==0?.236f:.346f);
                }
                g.Tube(pts,widths,C(k%2==0?0x55462b:0x877445),k%2==0?C(0xb48443):horn,6,.11f);
            }
            for(int k=1;k<7;k++)
            {
                float L=k%2==1?.66f:.44f;
                var vec=S(k%2==1?-.035f:.31f,L,.34f);
                var a=p[k];
                g.Tube(new[]{a,a+vec*.3f+S(.039f,0,-.043f),a+vec*.7f,a+vec+S(-.05f,.074f,.11f)},
                    new[]{r[k]*.73f,r[k]*.55f,r[k]*.31f,.001f},dark,horn,10,.16f);
            }
            // Ear, leafy ruff and a curling shoot below the jaw hinge.
            g.Tube(new[]{S(.52f,.21f,-.1f),S(.88f,.294f,.211f),S(1.24f,.466f,.598f),S(1.65f,.81f,.966f)},
                new[]{.186f,.206f,.132f,.002f},C(0x443821),C(0xd9a257),12,.12f);
            g.Tube(new[]{S(.634f,-.119f,-.21f),S(.932f,-.268f,.257f),S(1.185f,-.488f,.388f),
                S(1.339f,-.72f,.246f),S(1.31f,-.907f,.089f),S(1.212f,-.978f,.065f),S(1.135f,-.89f,.105f)},
                new[]{.074f,.079f,.06f,.041f,.027f,.016f,.001f},C(0x49371d),C(0x99ae4d),8);
            for(int i=0;i<34;i++)
            {
                float a=i*2.39f,t=i/33f,z=Sin(i*4.463f);
                var start=S(.594f+.23f*Cos(a),.69f-1.06f*t,-.1f+.245f*Sin(a));
                var n=S(.63f+.34f*z,.55f*Cos(a),-.68f);
                var d=S(.37f+.34f*(1-t)+.213f*z,.44f-t*.96f+Sin(a)*.232f,.48f+.426f*Cos(a));
                var c=C((i%5) switch {0=>0xacc64e,1=>0x638338,2=>0x527430,3=>0x86a349,_=>0x39804a});
                g.Leaf(start,start+d,n,.118f+.047f*Sin(a),C(0x152f23),c);
            }
            for(int i=0;i<15;i++)
            {
                float a=i*2.4f;
                int slot=1+i%5;
                var start=p[slot]+S(.038f*Cos(a),.061f*Sin(a),-.066f);
                var end=start+S(.364f*Cos(a),.21f+.225f*Sin(a),-.222f+.19f*Cos(a));
                g.Leaf(start,end,S(.29f,.42f,-.88f),.089f,C(0x315022),C(i%3==2?0xe1ca43:0x9cbb36));
            }
            var vine=new Vector3[22]; var w=new float[22];
            for(int i=0;i<22;i++)
            {
                float t=i/21f, a=2*PI*t;
                vine[i]=S(.59f+.44f*t+.146f*Sin(a),.331f+.67f*t,-.43f+.625f*t+.125f*Cos(a));
                w[i]=.035f-.021f*t;
                if(i%3==1)
                    g.Leaf(vine[i],vine[i]+S(.244f*Cos(1.6f*a),.168f+.044f*Sin(a),-.246f),S(.7f,.3f,-1),
                        .083f,C(0x274523),C(i%2==0?0xacc841:0x7e9e29));
            }
            g.Tube(vine,w,C(0x54381a),C(0xbc9b49),7);
            g.Flower(p[2]+S(.175f,.089f,-.288f),S(.69f,.35f,-.73f),.176f,C(0xef6986));
            if(s==1)
            {
                g.Flower(p[2]+S(.254f,-.047f,-.216f),S(.846f,.01f,-.5f),.115f,C(0xff93b7));
                g.Flower(S(.955f,-.453f,-.066f),S(.45f,0,-.86f),.105f,C(0xf47c99));
            }
            else g.Flower(p[4]+S(.082f,.073f,-.127f),S(.64f,.438f,-.73f),.081f,C(0xffbc36));
        }

        public static void Crown(Grove g)
        {
            for(int i=0;i<Profile.Length;i++)
            for(int j=0;j<=40;j++)
            {
                float a=j*PI/20;
                int k=g.Point(Skin(Profile[i].x,a),Color.Lerp(C(0x302514),C(0x777333),.62f+.38f*Cos(a)));
                if(i>0&&j>0)g.Quad(k-42,k-1,k,k-41);
            }
            // Overlapping rows on the nasal bridge, brow and upper lip.
            for(int row=0;row<19;row++)
            for(int j=-9;j<=9;j++)
            {
                float z=-2.298f+row*.14f+(j%2==0?.046f:0),a=.255f*j+.034f*Sin(j*6+row*4);
                if(Abs(a)>.69f && z> -1.4f && z<-.55f && Abs(a)<1.94f) continue;
                if(z< -1.95f && Abs(a)>.41f && Abs(a)<1.67f) continue;
                float t=InverseLerp(-2.32f,-.39f,z),l=.181f+.24f*t+.03f*Cos(j+row);
                var start=Skin(z,a,-.017f);
                var end=Skin(Min(.47f,z+l),a*.946f,.046f+.047f*t);
                var n=V(Sin(a),Cos(a),-.28f);
                Color tip=Color.Lerp(C(0xeace79),C(0x767c35),t);
                if(Abs(a)<.52f) tip=Color.Lerp(tip,C(0xf7dd92),.42f);
                tip*=.89f+.16f*Cos(j*1.5f+row*3.82f);
                g.Plate(start,end,n,Section(z+.09f).y*.192f,.036f+.039f*t,C(0x534021),tip);
            }
            for(int i=0;i<7;i++)
            {
                float z=-1.382f+.24f*i;
                var a=Skin(z,0,.021f);
                var b=Skin(z+.29f,0,.14f+i*.044f);
                g.Tube(new[]{a,Vector3.Lerp(a,b,.45f),b},new[]{.102f,.089f,.001f},C(0x65532d),C(0xe7c574),9,.13f);
            }
            for(int s=-1;s<=1;s+=2)
            {
                Orbit(g,s); Nostrils(g,s); Bough(g,s);
                for(int i=0;i<14;i++)
                {
                    float z=-2.23f+i*.106f;
                    var p=Skin(z,2.17f*s,.007f);
                    var q=Skin(z+.136f,2.68f*s,.015f);
                    g.Plate(p,q,V(s,-.57f,0),.097f,.052f,C(0x795026),C(0xe3ba62));
                }
            }
            // The front keel closes the gap between the two nostrils.
            g.Ball(V(0,-.191f,-2.245f),V(.191f,.145f,.121f),C(0xae8b49),18);
            for(int j=-2;j<=2;j++)
            {
                float a=j*.42f;
                var v=V(Sin(a),.15f,-Cos(a));
                var p=V(.184f*Sin(a),-.277f,-2.231f-.105f*Cos(a));
                g.Plate(p,p+V(.014f*j,.199f,.034f),v,.067f,.042f,C(0x685428),C(0xe2bd6d));
            }
            Mouth(g,false);
        }

        // Hinge at (0,-.252,-.365) in head space.
        static void Mouth(Grove g,bool lower)
        {
            Vector3 shift=lower?V(0,.252f,.365f):Vector3.zero;
            for(int i=0;i<=24;i++)
            {
                float z=-2.292f+1.88f*i/24;
                var p=Section(z);
                float w=p.y*(lower?.864f:.82f);
                for(int j=0;j<=28;j++)
                {
                    float a=2*PI*j/28;
                    float thick=lower?.125f+.069f*Sin(PI*i/24):.079f;
                    var pt=V(w*Sin(a),p.z+(lower?-.099f:.064f)+thick*Cos(a),z);
                    var c=lower&&Cos(a)<.4f?C(0x7a592e):C(lower?0x612834:0x351220);
                    int k=g.Point(shift+pt,c);
                    if(i>0 && j>0)g.Quad(k-30,k-1,k,k-29);
                }
            }
            for(int s=-1;s<=1;s+=2)
            for(int i=0;i<=14;i++)
            {
                float z=-2.169f+i*.101f+(lower?.044f:0); var p=Section(z);
                float dir=lower?1:-1,L=i==2&&!lower?.214f:(lower?.132f:.087f)+.028f*Sin(i*2.2f);
                var t=shift+V(p.y*s*(lower?.662f:.758f),p.z+(lower?-.058f:.033f),z);
                g.Tube(new[]{t,t+V(.008f*s,dir*L*.54f,.015f),t+V(-.023f*s,dir*L,.052f)},
                    new[]{.047f,.031f,.001f},C(0xb78748),C(0xffebb7),7);
            }
        }

        public static void Jaw(Grove g)
        {
            Mouth(g,true);
            g.Ball(V(0,-.164f,-1.882f),V(.224f,.144f,.135f),C(0x91632f),18);
            for(int j=-3;j<=3;j++)
            {
                float a=j*.388f;
                var v=V(Sin(a),0,-Cos(a));
                var p=V(.215f*Sin(a),-.057f,-1.867f-.111f*Cos(a));
                g.Plate(p,p+V(.015f*j,-.226f,.012f),v,.071f,.05f,C(0x664420),C(0xd6a556));
            }
            for(int i=0;i<17;i++)
            {
                float z=-2.28f+i*.106f;
                Vector3 Under(float distance,float a,float raise)
                {
                    var p=Section(distance);
                    return V((p.y*.86f+raise)*Sin(a),p.z+.151f-(.149f+raise)*Cos(a),distance+.365f);
                }
                for(int j=-4;j<=4;j++)
                {
                    float a=j*.398f;
                    var p=Under(z,a,0);
                    var q=Under(z+.209f,a,.047f);
                    g.Plate(p,q,V(Sin(a),-Cos(a),-.1f),.091f+.017f*Sin(i),.051f,C(0x543d22),C(0xd1a55b));
                }
                if(i%2==0)
                {
                    var t=Under(z,0,0);
                    g.Tube(new[]{t,t+V(0,-.065f,.054f),t+V(0,-.097f,.186f)},new[]{.075f,.048f,.002f},
                        C(0x71522a),C(0xc69750),7);
                }
            }
            g.Ball(V(0,.003f,-.842f),V(.219f,.116f,.776f),C(0xa33f4e),28);
        }
    }
}
