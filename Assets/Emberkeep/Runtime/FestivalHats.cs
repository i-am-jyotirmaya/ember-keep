using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Emberkeep
{
    // Author both styles around the same brow line. Up is +Y, the wearer
    // looks towards -Z. One finished mesh can dress the whole cast.
    internal static class FestivalHats
    {
        sealed class Cloth
        {
            readonly List<Vector3> points=new(2400);
            readonly List<Color32> dyes=new(2400);
            readonly List<int> faces=new(14400);
            internal int Count => points.Count;

            internal void Point(Vector3 p,Color dye,float shade=1)
            {
                points.Add(p);
                dyes.Add(new Color(dye.r*shade,dye.g*shade,dye.b*shade,dye.a));
            }

            internal void Sew(int lower,int upper,int steps)
            {
                for(int i=0;i<steps;i++)
                {
                    int j=(i+1)%steps;
                    faces.Add(lower+i); faces.Add(upper+i); faces.Add(lower+j);
                    faces.Add(lower+j); faces.Add(upper+i); faces.Add(upper+j);
                }
            }

            internal void Close(int row,int n,Vector3 pole,Color dye,bool top)
            {
                int end=Count;
                Point(pole,dye);
                for(int i=0;i<n;i++)
                {
                    faces.Add(row+i); faces.Add(end); faces.Add(row+(i+(top?1:n-1))%n);
                }
            }

            internal Mesh Finish(string name)
            {
                var mesh=new Mesh {name=name};
                mesh.SetVertices(points);
                mesh.SetColors(dyes);
                mesh.SetTriangles(faces,0);
                mesh.RecalculateNormals();
                return mesh;
            }
        }

        internal static Mesh Witch()
        {
            var hat=new Cloth();
            Color wine=Inlay.C(0x361946), violet=Inlay.C(0x6634a6), lilac=Inlay.C(0xb780f6);
            Color leather=Inlay.C(0x782530), pumpkin=Inlay.C(0xff7120), gold=Inlay.C(0xffc24e);
            const int around=48;
            // A continuous surface from the underside of the rim up through
            // the narrow curl. Bend each section across the cone's spine.
            void Course(float radius,float y,Color dye,float x=0,float tilt=0)
            {
                int row=hat.Count;
                float bend=tilt*Deg2Rad;
                Vector3 across=new(Cos(bend),-Sin(bend),0);
                float flare=SmoothStep(0,1,(radius-.62f)/.45f);
                for(int i=0;i<around;i++)
                {
                    float a=2*PI*i/around, c=Cos(a), s=Sin(a);
                    float fold=.55f*Sin(7*a+4*y)+.45f*Cos(4*a-6*y);
                    float lift=flare*(.165f*c*c-.090f*c+.059f*Sin(3*a+.7f));
                    float r=radius*(1+.021f*fold);
                    Vector3 mid=new(x,y+lift-.028f*c*radius,-.15f*x*x);
                    hat.Point(mid+r*(across*c+Vector3.forward*(.81f*s)),dye,
                        1+.15f*fold+.055f*Cos(3*a));
                }
                if(row>0) hat.Sew(row-around,row,around);
            }
            Course(.50f,-.073f,wine);
            Course(.74f,-.063f,wine);
            Course(.97f,-.048f,violet);
            Course(1.05f,-.039f,wine);
            Course(1.08f,-.021f,lilac);
            Course(1.084f,0,lilac);
            Course(1.06f,.018f,violet);
            Course(.98f,.02f,violet);
            Course(.78f,.032f,wine);
            Course(.66f,.047f,wine);
            Course(.67f,.064f,leather);
            Course(.668f,.095f,gold);
            Course(.657f,.117f,pumpkin);
            Course(.592f,.31f,pumpkin);
            Course(.585f,.33f,gold);
            Course(.57f,.35f,leather);
            Course(.53f,.36f,wine);
            Course(.54f,.409f,violet);
            Course(.535f,.434f,violet);
            Course(.474f,.482f,wine,-.024f,-5);
            Course(.466f,.52f,violet,-.035f,-5);
            Course(.36f,.752f,violet,-.085f,-7);
            Course(.306f,.881f,violet,-.104f,-4);
            Course(.255f,.966f,wine,-.115f);
            Course(.268f,.996f,violet,-.11f,6);
            Course(.23f,1.082f,violet,-.077f,17);
            Course(.172f,1.22f,violet,-.01f,32);
            Course(.126f,1.312f,violet,.086f,52);
            Course(.082f,1.355f,violet,.235f,85);
            Course(.049f,1.331f,lilac,.398f,112);
            Course(.025f,1.31f,violet,.49f,94);
            hat.Close(hat.Count-around,around,new Vector3(.633f,1.358f,-.063f),lilac,true);
            hat.Close(0,around,Vector3.down*.08f,wine,false);

            // Rounded brass buckle. Follow the slope of the leather band and
            // bevel the edges to keep a bright rim at a grazing angle.
            const int buckle=32;
            int start=hat.Count;
            void Bevel(float w,float h,float depth,Color dye)
            {
                int row=hat.Count;
                for(int i=0;i<buckle;i++)
                {
                    float a=2*PI*i/buckle;
                    float Rect(float t) => Sign(t)*Pow(Abs(t),.49f);
                    float u=w*Rect(Cos(a)),v=-h*Rect(Sin(a));
                    hat.Point(new Vector3(u,.208f+v,-.524f-depth+.28f*v+.48f*u*u),dye);
                }
                if(row>start) hat.Sew(row-buckle,row,buckle);
            }
            Bevel(.102f,.053f,.002f,wine);
            Bevel(.102f,.053f,.05f,leather);
            Bevel(.119f,.068f,.064f,gold);
            Bevel(.190f,.126f,.064f,Inlay.C(0xffec9c));
            Bevel(.212f,.142f,.046f,gold);
            Bevel(.208f,.14f,-.016f,leather);
            hat.Sew(hat.Count-buckle,start,buckle);

            // Embroidered four-point flashes sit just proud of the felt.
            void Spark(float x,float y,float z,float r)
            {
                int row=hat.Count;
                for(int i=0;i<8;i++)
                {
                    float a=PI*i/4;
                    float span=i%2==0?r:.36f*r;
                    float dx=.73f*span*Cos(a),dy=span*Sin(a);
                    hat.Point(new Vector3(x+dx,y+dy,z+dy*.32f+dx*x*2),gold);
                }
                hat.Close(row,8,new Vector3(x,y,z-.046f),Inlay.C(0xfff6c1),true);
            }
            Spark(-.16f,.72f,-.315f,.127f);
            Spark(.125f,.598f,-.332f,.068f);
            Spark(.005f,.873f,-.245f,.046f);
            return hat.Finish("Velvet witch hat and brass buckle");
        }

        internal static Mesh Wreath()
        {
            var crown=new Cloth();
            Color dark=Inlay.C(0x194934),green=Inlay.C(0x5fbb41),lime=Inlay.C(0xc5e850);
            Color[] buds={Inlay.C(0xff578b),Inlay.C(0xfff1ce),Inlay.C(0xad74ff),Inlay.C(0xff8353)};
            // An overlapping garland of leaves and cupped petals. Each bud
            // faces out and tilts up, so the flowers read from the side too.
            void Bud(Vector3 center,Vector3 axis,Vector3 up,float length,float width,float height,Color dye)
            {
                const int sides=8;
                Vector3 cross=Vector3.Cross(axis,up);
                int baseRow=crown.Count;
                for(int k=0;k<2;k++)
                {
                    for(int i=0;i<sides;i++)
                    {
                        float a=i*(2*PI/sides);
                        float x=Cos(a);
                        var p=center+axis*(length*x)+cross*(width*Sin(a)*(1+.26f*x));
                        p+=up*(height*(k-.5f+.48f*x*x));
                        crown.Point(p,dye,.82f+.15f*k+.13f*x);
                    }
                }
                crown.Sew(baseRow,baseRow+sides,sides);
                crown.Close(baseRow,sides,center-up*height,dye*.69f,false);
                crown.Close(baseRow+sides,sides,center+up*height,dye,true);
            }
            const int flowers=10;
            for(int i=0;i<flowers;i++)
            {
                float a=2*PI*i/flowers;
                var outwards=new Vector3(Sin(a),0,-Cos(a));
                var right=new Vector3(Cos(a),0,Sin(a));
                var center=outwards*.676f+Vector3.up*(.047f+.035f*Sin(3*a));
                var view=(outwards+Vector3.up*(.43f+.2f*Cos(5*a))).normalized;
                var rise=Vector3.Cross(right,view);
                Bud(center-outwards*.05f,right,view,.30f,.134f,.08f,dark);
                for(int k=-1;k<=1;k+=2)
                {
                    var leaf=right*.83f+rise*(.558f*k);
                    Bud(center+leaf*.192f,leaf,view,.187f,.085f,.038f,k==1?lime:green);
                }
                var origin=center+view*.097f;
                float scale=.92f+.12f*Cos(5*a);
                for(int j=0;j<5;j++)
                {
                    float angle=j*2*PI/5+i*1.34f;
                    Vector3 ray=right*Cos(angle)+rise*Sin(angle);
                    Bud(origin+ray*(.102f*scale),ray,view,.104f*scale,.082f*scale,.048f,buds[i%buds.Length]);
                }
                Bud(origin+view*.053f,right,view,.076f,.076f,.065f,Inlay.C(0xffbc25));
            }
            return crown.Finish("Spring garland");
        }
    }
}
