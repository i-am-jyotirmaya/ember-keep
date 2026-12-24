using UnityEngine;
using static UnityEngine.Mathf;
using static Emberkeep.Editor.Grove;

namespace Emberkeep.Editor
{
    // All measurements are in bind space. The two arms live in shoulder space
    // so the bark, vines, fingers and hanging sprays move with their joints.
    internal static class Heartwood
    {
        // Horizontal sections from the tail root up through the skull socket.
        // Each triple gives the transverse radius, sagittal radius and spine Z.
        static readonly Vector3[] profile =
        {
            V(.035f,.06f,.50f), V(.35f,.40f,.46f), V(.43f,.49f,.31f),
            V(.49f,.58f,.16f), V(.58f,.66f,.06f), V(.635f,.71f,0),
            V(.604f,.67f,-.053f), V(.51f,.586f,-.13f), V(.426f,.53f,-.24f),
            V(.397f,.496f,-.36f), V(.42f,.486f,-.50f), V(.455f,.47f,-.65f),
            V(.331f,.33f,-.70f), V(.035f,.04f,-.73f)
        };
        static Vector3 Section(float y)
        {
            float q=Clamp(4*y+5,0,profile.Length-1);
            int i=Min(FloorToInt(q),profile.Length-2);
            float t=q-i;
            var a=profile[Max(i-1,0)];
            var b=profile[i];
            var c=profile[i+1];
            var d=profile[Min(i+2,profile.Length-1)];
            return b+.5f*t*(c-a+t*(2*a-5*b+4*c-d+t*(3*(b-c)+d-a)));
        }

        static Vector3 Out(float a) => V(Sin(a),0,-Cos(a));
        static Vector3 Skin(float y,float a,float lift=0)
        {
            var r=Section(y);
            return V((r.x+lift)*Sin(a),y,r.z-(r.y+lift)*Cos(a));
        }

        static void Core(Grove g)
        {
            const int columns=36,rows=52;
            int first=0;
            for(int j=0;j<=rows;j++)
            for(int k=0;k<columns;k++)
            {
                float a=2*PI*k/columns,y=j/16f-1.25f;
                float grain=Sin(13*a+3*y);
                var p=Skin(y,a,.007f*grain);
                var ink=Color.Lerp(C(0x172d21),C(0x503923),.27f+.34f*Cos(a)+.19f*grain);
                int id=g.Point(p,ink);
                if(j==0 && k==0) first=id;
                if(j==0) continue;
                int prev=k==0?id+columns-1:id-1;
                g.Quad(prev-columns,id-columns,id,prev);
            }
            for(int end=0;end<=1;end++)
            {
                int edge=first+end*rows*columns;
                int cap=g.Point(V(0,end==0?-1.25f:2,profile[end*(profile.Length-1)].z),C(0x253521));
                for(int k=0;k<columns;k++)
                    g.Tri(cap,edge+(k+end)%columns,edge+(k+1-end)%columns);
            }
        }

        // Each scute wraps the moving cross section. The deep undercut and
        // bevel at the lower edge cast a fine dark line across the next row.
        static void Scute(Grove g,int row,int file,int s)
        {
            bool keel=file==0;
            float seed=2.73f*row+1.93f*file+.53f*s;
            float y0=-.903f+.198f*row+.059f*(file%2)+.009f*Sin(seed);
            float a0=keel?0:.10f+.505f*file;
            float span=keel?.596f:.392f;
            float rise=keel?.337f:.382f;
            var baseColor=keel?C(0x704328):Color.Lerp(C(0x56341e),C(0x192f22),file*.2f);
            var tipColor=keel?C(0xf4c06b):Color.Lerp(C(0xdeac5b),C(0x648641),file*.19f);
            tipColor=Color.Lerp(tipColor,C(0xc1b372),.22f+.20f*Sin(seed));
            const int rows=8;
            int cols=keel?13:9;
            var rib=new Vector3[5];
            for(int j=0;j<=rows;j++)
            {
                float t=j/(float)rows;
                float lobe=Pow(Max(.0001f,Sin(PI*(.116f+.877f*t))),.61f);
                float a=a0+(keel?0:(t-.48f)*.363f+.038f*Sin(t*PI+seed));
                for(int k=0;k<cols;k++)
                {
                    float u=2*k/(cols-1f)-1;
                    float edge=Abs(u);
                    float y=y0+rise*(.45f-t)+.062f*edge*edge*lobe;
                    float angle=(a+u*span*lobe)*s;
                    float ridge=Pow(1-edge,1.33f);
                    float lip=SmoothStep(0,1,Clamp01(2.7f*t));
                    float cut=Sin(14.7f*u+seed+.7f*t);
                    float h=-.024f+lip*(.044f+.054f*ridge+.014f*lobe+.005f*cut);
                    if(k==0 || k==cols-1 || j==rows) h=-.011f;
                    float light=.24f*cut+.32f*ridge+.45f*lip+.16f*lobe-.16f*edge;
                    var ink=Color.Lerp(baseColor,tipColor,light);
                    if(j==rows-1) ink=Color.Lerp(ink,tipColor,.50f);
                    if(h<0) ink=Color.Lerp(ink,C(0x27251a),.72f);
                    int id=g.Point(Skin(y,angle,h),ink);
                    if(j>0 && k>0) g.Quad(id-cols-1,id-cols,id,id-1);
                    if(k==cols/2 && j>=3 && j<=7) rib[j-3]=Skin(y,angle,h+.001f);
                }
            }
            if(file<4)
                g.Tube(rib,new[]{.001f,.007f,.009f,.006f,.001f},tipColor,
                    keel?C(0xffe9a5):C(0xe2c77a),5);
        }

        static Color Green(float seed) =>
            Color.Lerp(C(0x457443),C(0xb6c947),.48f+.47f*Sin(seed));

        // A little alternate phyllotaxis along a bent stem. Facing the lower
        // leaves forward keeps the dark green masses readable in the game.
        static void Spray(Grove g,Vector3 root,Vector3 stem,Vector3 n,float seed)
        {
            var side=Vector3.Cross(n,stem).normalized;
            float size=stem.magnitude;
            Vector3 Node(float t) => root+stem*t+n*(.06f*size*Sin(PI*t));
            g.Tube(new[]{root,Node(.33f),Node(.67f),Node(1)},
                new[]{.024f,.018f,.014f,.004f},C(0x49341b),C(0xb9b84b),6);
            for(int i=0;i<6;i++)
            {
                float t=.125f*i;
                float hand=(i%2==0?1:-1);
                float amp=Sin(seed+i*2.25f);
                var start=Node(t);
                var end=start+stem*(.51f+.12f*t+.08f*amp)
                    +size*(side*hand*(.56f-.38f*t)+n*(.164f+.12f*amp));
                var normal=(n+side*(.29f*amp)).normalized;
                var shade=Color.Lerp(C(0x0e382a),C(0x376027),t);
                g.Leaf(start,end,normal,size*(.201f-.063f*t),shade,Green(seed+i),i>1);
            }
        }

        static float Twist(float t,int s) => .95f+.32f*Sin(7.5f*t+.67f*s)+.12f*Sin(13*t);
        static void Garland(Grove g,int s)
        {
            Vector3 Limb(float t,float turn,float radius)
            {
                float twine=turn+34*t;
                return Skin(-1.04f+t*2.51f,s*(Twist(t,s)+radius*1.74f*Sin(twine)),
                    .068f+radius*Cos(twine));
            }

            // Three woody strands coil around each other behind the foliage.
            for(int strand=0;strand<3;strand++)
            {
                var p=new Vector3[54];
                var r=new float[p.Length];
                for(int i=0;i<p.Length;i++)
                {
                    float t=i/(p.Length-1f);
                    p[i]=Limb(t,strand*2*PI/3,.047f);
                    r[i]=(strand==0?.052f:.031f)*(.85f+.15f*Sin(t*18+strand));
                }
                g.Tube(p,r,strand==0?C(0x402d1b):C(0x754524),
                    strand==1?C(0xbf9b57):C(0x826439),8,.145f);
            }
            for(int i=0;i<8;i++)
            {
                float t=.096f+.119f*i+.011f*s;
                float a=s*Twist(t,s);
                var root=Limb(t,-34*t,.050f);
                var dir=V(s*(.134f+.079f*Sin(i*4.54f)),i%3==0?.205f:-.221f,
                    i%2==0?.19f:-.078f);
                Spray(g,root,dir,Out(a*.57f),s*1.3f+i*1.7f);
                if(i==(s>0?4:6))
                {
                    var n=Out(.55f*a);
                    g.Flower(root+n*.047f,n,.097f,s>0?C(0xf58799):C(0xffcca0));
                }
            }
        }

        static void Ridge(Grove g)
        {
            for(int i=0;i<12;i++)
            {
                float y=-.826f+.194f*i;
                float h=.33f+.11f*Sin(i*.72f);
                var start=Skin(y,PI,-.087f);
                var end=start+V(0,.225f,h+.11f);
                var bend=Vector3.Lerp(start,end,.43f)+V(0,.07f,0);
                g.Tube(new[]{start,bend,end},new[]{.118f,.071f,.002f},
                    C(0x353221),C(0xd7b966),9,.15f);
                for(int s=-1;s<=1;s+=2)
                {
                    var a=Skin(y,PI+s*.33f,.002f);
                    g.Leaf(a,a+V(-s*.13f,.166f,h),V(-s,.45f,.12f).normalized,
                        .103f,C(0x1f4023),Green(i+s),i%2==0);
                }
            }
        }

        // Both pairs of limbs have a braided tendon over the bark. The radial
        // frame follows the long bone, including the recurved hind hock.
        static void Limb(Grove g,Vector3 from,Vector3 to,float r0,float r1,int rows,int s)
        {
            var axis=(to-from).normalized;
            var u=Vector3.Cross(axis,Vector3.right*s).normalized;
            var v=Vector3.Cross(axis,u);
            Vector3 Normal(float a) => u*Cos(a)+v*Sin(a);
            float Radius(float t) => Lerp(r0,r1,t)*(1+.12f*Sin(2*PI*t));
            Vector3 Center(float t) => Vector3.Lerp(from,to,t);
            Vector3 At(float t,float a,float lift) => Center(t)+(Radius(t)+lift)*Normal(a);
            g.Tube(new[]{from,Center(.25f),Center(.50f),Center(.75f),to},
                new[]{r0,Radius(.25f),Radius(.5f),Radius(.75f),r1},C(0x283d21),C(0x604124),13);
            for(int row=0;row<rows;row++)
            for(int j=0;j<7;j++)
            {
                float t=row/(float)rows;
                float a=j*(2*PI/7)+.51f*t+.16f*(row%2);
                var p=At(t,a,-.029f);
                var q=At(Min(1,t+1.45f/rows),a+.34f,.022f);
                float sheen=.44f+.34f*Sin(j*6.96f+row*2.28f+s);
                g.Plate(p,q,Normal(a+.17f),Radius(t)*.51f,Radius(t)*.31f,
                    C(0x364226),Color.Lerp(C(0x688244),C(0xd59a50),sheen));
            }
            for(int j=0;j<3;j++)
            {
                var p=new Vector3[14];
                var r=new float[p.Length];
                for(int i=0;i<p.Length;i++)
                {
                    float t=i/(p.Length-1f);
                    p[i]=At(t,(j*2*PI/3)+2.26f*t,.03f*Sin(PI*t)-.017f);
                    r[i]=.011f+.013f*Sin(PI*t);
                }
                g.Tube(p,r,C(0x623c20),C(0xc39955),6,.14f);
            }
        }

        static void Paw(Grove g,Vector3 palm,float size,int s)
        {
            Vector3 P(float x,float y,float z) => palm+size*V(x*s,y,z);
            g.Ball(palm,size*V(.202f,.161f,.161f),C(0x4d371c),13);
            for(int digit=-1;digit<=1;digit++)
            {
                float x=digit*.132f;
                float reach=digit==0?1.16f:1-.1f*digit;
                var baseJoint=P(x*.85f,-.022f,-.026f);
                var knuckle=P(x*1.25f,-.115f,-.093f*reach);
                var pad=P(x*1.6f,-.188f*reach,-.202f*reach);
                var nail=P(x*1.62f,-.236f*reach,-.257f*reach);
                g.Tube(new[]{baseJoint,knuckle,pad,nail},
                    new[]{.094f*size,.092f*size,.073f*size,.049f*size},
                    C(0x38261b),C(0x967143),11);
                g.Ball(pad,V(.074f,.073f,.074f)*size,C(0x6f482a),9);
                for(int i=0;i<4;i++)
                {
                    float t=i*.25f;
                    var p=Vector3.Lerp(baseJoint,pad,t)+size*V(0,0,-.099f+.042f*t);
                    g.Plate(p,p+size*V(digit*.035f,-.082f,-.065f),Vector3.back,
                        size*(.079f-.019f*t),size*.032f,C(0x594024),C(0xe1ad61));
                }
                // Strongly hooked talon with an inset dark cuticle and ivory tip.
                var blade=new[]{pad,nail,P(x*1.63f,-.293f*reach,-.285f*reach),
                    P(x*1.57f,-.352f*reach,-.287f*reach),P(x*1.39f,-.409f*reach,-.249f*reach)};
                g.Tube(blade,new[]{.067f*size,.068f*size,.049f*size,.029f*size,.002f*size},
                    C(0x473024),C(0xffdf9b),12,.035f);
                var shine=new[]{.058f,.065f,.048f,.028f,.002f};
                for(int k=0;k<blade.Length;k++) blade[k]+=Vector3.back*(size*shine[k]);
                g.Tube(blade,new[]{.005f,.008f,.007f,.004f,.001f},C(0x976539),C(0xffefbb),5);
            }
        }

        static void Haunch(Grove g,int s)
        {
            var hip=V(s*.335f,-.627f,.363f);
            var knee=V(s*.666f,-.954f,-.099f);
            var hock=V(s*.71f,-1.268f,.46f);
            var paw=V(s*.617f,-1.53f,.30f);
            Limb(g,hip,knee,.264f,.195f,3,s);
            Limb(g,knee,hock,.165f,.121f,3,s);
            Limb(g,hock,paw,.116f,.095f,1,s);
            g.Ball(knee,V(.2f,.193f,.188f),C(0x573f23),12);
            g.Ball(hock,V(.122f,.128f,.128f),C(0x44361b),10);
            for(int j=-1;j<=1;j++)
            {
                var p=knee+V(.087f*j,.126f,-.134f);
                g.Plate(p,p+V(.053f*s,-.28f,-.072f),Vector3.back,.084f,.063f,
                    C(0x754b23),C(0xd49e4b));
            }
            Spray(g,V(s*.66f,-.704f,.13f),V(s*.177f,-.217f,.068f),Out(s*.71f),4+s);
            Paw(g,paw,.82f,s);
        }

        public static void Body(Grove g)
        {
            Core(g);
            for(int row=0;row<13;row++)
            {
                Scute(g,row,0,1);
                for(int file=1;file<=6;file++)
                {
                    Scute(g,row,file,-1);
                    Scute(g,row,file,1);
                }
            }
            Ridge(g);
            for(int s=-1;s<=1;s+=2)
            {
                Garland(g,s);
                Haunch(g,s);
            }
        }

        public static void Hand(Grove g,int s)
        {
            var shoulder=V(-s*.073f,.043f,.087f);
            var elbow=V(s*.385f,-.372f,.255f);
            var wrist=V(s*.492f,-.792f,-.234f);
            var palm=V(s*.477f,-.986f,-.418f);
            g.Ball(shoulder,V(.244f,.248f,.266f),C(0x374524),14);
            g.Ball(elbow,V(.182f,.185f,.178f),C(0x594627),12);
            g.Ball(wrist,V(.15f,.151f,.132f),C(0x594327),12);
            Limb(g,shoulder,elbow,.22f,.172f,3,s);
            Limb(g,elbow,wrist,.177f,.122f,4,s);
            Limb(g,wrist,palm,.131f,.154f,2,s);
            for(int i=0;i<3;i++)
            {
                var p=elbow+V(s*(.082f-.032f*i),.061f-.093f*i,.03f);
                g.Tube(new[]{p,p+V(s*.115f,.017f,.103f),p+V(s*.226f,-.047f,.238f)},
                    new[]{.092f,.054f,.002f},C(0x614224),C(0xf2ce74),10);
                var root=shoulder+V(s*(.091f+.086f*i),-.104f*i,-.154f);
                Spray(g,root,V(s*(.21f+.02f*i),.153f-i*.16f,-.031f),Out(.44f*s),i+2*s);
            }
            Spray(g,elbow+V(s*.139f,-.075f,-.071f),V(s*.097f,-.255f,-.152f),Out(s*.66f),s);
            Spray(g,wrist+V(s*.085f,.048f,-.076f),V(s*.143f,.099f,-.083f),Out(s*.65f),1+s);
            Paw(g,palm,1,s);
            var thumb=palm+V(-s*.121f,.064f,-.042f);
            g.Tube(new[]{thumb,thumb+V(-s*.105f,-.031f,-.083f),thumb+V(-s*.175f,-.101f,-.144f),
                      thumb+V(-s*.168f,-.187f,-.178f),thumb+V(-s*.104f,-.237f,-.177f)},
                new[]{.082f,.072f,.049f,.029f,.002f},C(0x342c21),C(0xffda86),11);
        }
    }
}
