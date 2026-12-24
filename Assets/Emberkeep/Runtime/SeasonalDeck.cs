using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Emberkeep
{
    // Keep the relief in the same coordinate space as the stonework. The
    // battlement stretches with the viewport, while the towers slide with the deck.
    internal sealed class SeasonalDeck
    {
        readonly Transform rampart,west,east;
        Mesh wallMesh,towerMesh;
        GameObject wallDecor,leftDecor,rightDecor;
        Occasion current;

        internal SeasonalDeck(Transform battlement,Transform left,Transform right)
        {
            rampart=battlement;
            west=left;
            east=right;
        }

        internal void Set(Occasion festival)
        {
            if(current==festival) return;
            Dispose();
            if(festival is Occasion.Off or Occasion.Automatic) return;
            current=festival;
            var geometry=new Dressing();
            wallMesh=geometry.Build(festival,false);
            towerMesh=geometry.Build(festival,true);
            var stone=west.GetComponent<Renderer>().sharedMaterial;
            var block=new MaterialPropertyBlock();
            block.SetFloat("_Finish",5);
            block.SetFloat("_Festival",(int)festival);
            GameObject Place(Transform parent,Mesh mesh)
            {
                var obj=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));
                obj.transform.SetParent(parent,false);
                obj.layer=parent.gameObject.layer;
                obj.GetComponent<MeshFilter>().sharedMesh=mesh;
                var surface=obj.GetComponent<MeshRenderer>();
                surface.shadowCastingMode=ShadowCastingMode.Off;
                surface.receiveShadows=false;
                surface.sharedMaterial=stone;
                surface.SetPropertyBlock(block);
                return obj;
            }
            wallDecor=Place(rampart,wallMesh);
            leftDecor=Place(west,towerMesh);
            rightDecor=Place(east,towerMesh);
        }

        internal void Dispose()
        {
            if(current==Occasion.Off) return;
            current=Occasion.Off;
            // Destroy runs at frame end. Hide the old theme immediately so
            // a preview rendered in the switching frame sees only one event.
            if(wallDecor) wallDecor.SetActive(false);
            if(leftDecor) leftDecor.SetActive(false);
            if(rightDecor) rightDecor.SetActive(false);
            Object.Destroy(wallDecor);
            Object.Destroy(leftDecor);
            Object.Destroy(rightDecor);
            Object.Destroy(wallMesh);
            Object.Destroy(towerMesh);
        }

        // One static batch for the entire stretch of wall. All randomness is
        // local to construction and never affects the dragon or flock simulation.
        sealed class Dressing
        {
            readonly System.Random random=new(1681);
            readonly List<Vector3> vertices=new(),normals=new();
            readonly List<Color32> colors=new();
            readonly List<int> indices=new();
            readonly Color shade=Inlay.C(0x688cc7), snow=Inlay.C(0xeaf6ff);
            readonly Color leaf=Inlay.C(0x36744b), sun=Inlay.C(0xc3e254);
            readonly Color[] blooms={Inlay.C(0xff4166),Inlay.C(0xfff6db),Inlay.C(0xab7aff),Inlay.C(0xffb144)};
            float Range(float a,float b) => Lerp(a,b,(float)random.NextDouble());

            int Add(Vector3 point,Vector3 normal,Color color)
            {
                vertices.Add(point);
                normals.Add(normal.normalized);
                colors.Add(color);
                return vertices.Count-1;
            }

            void Triangle(int a,int b,int c)
            {
                indices.Add(a); indices.Add(b); indices.Add(c);
            }

            void Stitch(int row,int steps)
            {
                for(int i=0;i<steps;i++)
                {
                    int a=row+i,b=row+(i+1)%steps;
                    Triangle(a,b,a-steps);
                    Triangle(b,b-steps,a-steps);
                }
            }

            // Rounded-square cushions follow the coping, with lobed overhangs
            // at their base. Shorter ridges follow the line of the floor.
            void Drift(Vector3 center,float width,float depth,float height,float power=.46f)
            {
                const int steps=32;
                float seed=Range(0,2*PI);
                float RoundCorner(float t)=>Sign(t)*Pow(Abs(t),power);
                for(int row=0;row<5;row++)
                {
                    int start=vertices.Count;
                    float radius=row switch {0=>.90f,1=>1,2=>.94f,3=>.74f,_=>.38f};
                    float y=row switch {0=>-.41f,1=>.12f,2=>.59f,3=>.84f,_=>.97f};
                    for(int i=0;i<steps;i++)
                    {
                        float a=i*2*PI/steps;
                        float fold=Sin(5*a+seed)+.61f*Sin(9*a+2*seed);
                        float x=RoundCorner(Cos(a)), z=RoundCorner(Sin(a));
                        float r=radius+.027f*fold;
                        float rise=y+.12f*fold+.10f*Sin(a+seed);
                        var normal=new Vector3(Sign(x)*x*x,row==0?-.7f:row==1?.22f:row==2?1.35f:4,Sign(z)*z*z);
                        Add(center+new Vector3(x*width*r,rise*height,z*depth*r),normal,
                            Color.Lerp(shade,snow,Clamp01(.46f+.57f*rise)));
                    }
                    if(row>0) Stitch(start,steps);
                }
                int peak=Add(center+Vector3.up*height,Vector3.up,snow);
                for(int i=0;i<steps;i++) Triangle(peak,peak-steps+i,peak-steps+(i+1)%steps);
            }

            void Ice(Vector3 p,float length)
            {
                int tip=Add(p-Vector3.up*length,Vector3.back,snow);
                for(int i=0;i<6;i++)
                {
                    float angle=i*PI/3;
                    var n=new Vector3(Cos(angle),0,Sin(angle));
                    Add(p+n*.032f,n,Color.Lerp(shade,snow,i%2==0?.9f:.49f));
                }
                for(int i=0;i<6;i++) Triangle(tip,tip+1+i,tip+1+(i+1)%6);
            }

            void Winter()
            {
                // Measured crown pitch and lip heights in Sky wall local space.
                for(int i=-7;i<=7;i++)
                {
                    float x=i*2.21f;
                    Drift(new Vector3(x,-2.413f,11.95f),.66f,.637f,Range(.10f,.155f));
                    Drift(new Vector3(x+1.105f,-2.99f,11.94f),.65f,.615f,Range(.065f,.11f));
                    float drip=x+Range(-.47f,.24f);
                    if(i%3!=0)
                        for(int k=0;k<3;k++)
                            Ice(new Vector3(drip+k*.082f,-2.39f,11.305f),Range(.07f,.22f));
                    Drift(new Vector3(x,-3.59f,11.34f),Range(1.06f,1.49f),Range(.27f,.76f),Range(.12f,.25f),.84f);
                    Drift(new Vector3(x+.89f,-3.59f,Range(10.93f,11.31f)),Range(.45f,.97f),.51f,Range(.065f,.14f),.88f);
                }
            }

            // A folded blade with a lit midrib, also used for loose petals.
            void Blade(Vector3 basePoint,Vector3 stem,Vector3 across,Color root,Color tip)
            {
                Vector3 n=Vector3.Cross(stem,across).normalized;
                if(n.z>0) n=-n;
                var mid=basePoint+stem*.58f;
                int a=Add(basePoint,n,root);
                Add(mid-across,n-across.normalized*.5f,Color.Lerp(root,tip,.58f));
                Add(mid+n*(.3f*across.magnitude),n,tip);
                Add(mid+across,n+across.normalized*.4f,Color.Lerp(root,tip,.79f));
                Add(basePoint+stem,n,tip);
                Triangle(a,a+1,a+2); Triangle(a,a+2,a+3);
                Triangle(a+4,a+2,a+1); Triangle(a+4,a+3,a+2);
            }

            void Flower(Vector3 center,float r,Color tint)
            {
                float roll=Range(0,PI);
                var up=new Vector3(0,.91f,.42f);
                var n=new Vector3(0,.42f,-.91f);
                var baseColor=Color.Lerp(tint,Inlay.C(0x991e50),.56f);
                for(int i=0;i<5;i++)
                {
                    float a=roll+i*2*PI/5;
                    Vector3 axis=(Vector3.right*Cos(a)+up*Sin(a))*r;
                    Vector3 across=(Vector3.right*Sin(a)-up*Cos(a))*.39f*r;
                    int hub=Add(center,n,baseColor);
                    for(int k=0;k<7;k++)
                    {
                        float u=k*PI/6;
                        float d=Sin(u);
                        Add(center+axis*(.54f+.49f*d)+across*Cos(u)+n*(r*.2f*d),n+axis*(.45f/r),
                            Color.Lerp(tint,snow,d*.29f));
                        if(k>0)Triangle(hub,hub+k,hub+k+1);
                    }
                }
                int disk=Add(center+n*(r*.32f),n,Inlay.C(0xfff898));
                for(int i=0;i<8;i++)
                {
                    float a=i*PI*.25f;
                    Add(center+n*(r*.16f)+(Vector3.right*Cos(a)+up*Sin(a))*(r*.30f),n,Inlay.C(0xff991e));
                }
                for(int i=0;i<8;i++) Triangle(disk,disk+i+1,disk+1+(i+1)%8);
            }

            void Cluster(Vector3 p,float size,int count)
            {
                for(int i=0;i<count*3;i++)
                {
                    float side=i%2==0?1:-1;
                    Vector3 blade=new Vector3(side*Range(.035f,.23f),Range(-.09f,.22f),Range(-.16f,.02f));
                    Blade(p+Vector3.right*(size*Range(-.16f,.16f)),blade*size,
                        Vector3.Cross(blade,Vector3.back).normalized*(size*.055f),leaf,Color.Lerp(leaf,sun,Range(.29f,.99f)));
                }
                int variant=random.Next(0,blooms.Length);
                for(int i=0;i<count;i++)
                {
                    float x=(i-(count-1)*.5f)*.144f;
                    var offset=new Vector3(x,Range(.056f,.174f),-.102f-.018f*i)*size;
                    Flower(p+offset,size*(i==1?.133f:Range(.059f,.10f)),blooms[(variant+(i==1?1:0))%blooms.Length]);
                }
            }

            void Spring()
            {
                for(int i=-7;i<=7;i++)
                {
                    float x=i*2.21f;
                    Cluster(new Vector3(x+Range(-.30f,.30f),-2.417f,11.59f),Range(1.07f,1.35f),4);
                    Cluster(new Vector3(x+Range(.87f,1.27f),-3.00f,11.50f),Range(.83f,1.14f),3);
                    Cluster(new Vector3(x+Range(-.73f,.73f),-3.588f,11.22f),Range(1.05f,1.27f),5);
                    // Petals scattered flat along the boards stay below the hens.
                    for(int k=0;k<11;k++)
                    {
                        var start=new Vector3(x+Range(-1,1),-3.551f,Range(9.05f,11.04f));
                        float a=Range(0,2*PI);
                        Vector3 dir=new(Cos(a),0,Sin(a));
                        Color c=blooms[random.Next(0,blooms.Length)];
                        Blade(start,dir*Range(.049f,.11f),Vector3.Cross(dir,Vector3.up)*.032f,c,Color.Lerp(c,snow,.32f));
                    }
                }
            }

            // Keep each lantern's ribs and cutwork in the same curved surface
            // coordinates so even the faces near the ends of the wall read well.
            void Pumpkin(Vector3 foot,float r,float yaw,bool carved)
            {
                float height=Range(.82f,1.01f);
                Vector3 center=foot+Vector3.up*(r*height*.88f);
                Quaternion turn=Quaternion.Euler(10,yaw,Range(-8,8));
                Vector3 Place(float x,float y,float z) =>
                    center+turn*new Vector3(x,height*y,z)*r;
                var gold=Color.Lerp(Inlay.C(0xff5610),Inlay.C(0xff9519),Range(0,1));
                var dark=Inlay.C(0x7b170e);
                int steps=carved?40:30,rows=carved?12:8;
                for(int j=0;j<=rows;j++)
                {
                    int row=vertices.Count;
                    float phi=PI*(j/(float)rows-.5f);
                    float h=Sin(phi),rad=Cos(phi);
                    for(int k=0;k<steps;k++)
                    {
                        float a=k*(2*PI/steps);
                        float lobe=.5f+.5f*Cos(10*a);
                        float rim=rad*(.922f+.078f*lobe);
                        float y=h*(1-.145f*Pow(h,8)+.054f*rad*lobe);
                        float tilt=a+.35f*Sin(10*a);
                        Vector3 n=new(Sin(tilt)*rad,h,-Cos(tilt)*rad);
                        var color=Color.Lerp(dark,gold,.49f+.5f*lobe+.22f*h);
                        Add(Place(Sin(a)*rim,y,-Cos(a)*rim),turn*n,color);
                    }
                    if(j>0) Stitch(row,steps);
                }
                // Bent cork stem, with an olive blade at the join.
                Color stalk=Inlay.C(0x594024);
                float bend=Range(-.34f,.34f);
                for(int j=0;j<4;j++)
                {
                    int row=vertices.Count;
                    float t=j/3f, w=j==0?.23f:j==3?.107f:.089f;
                    for(int k=0;k<7;k++)
                    {
                        float a=k*(2*PI/7)+t;
                        var n=new Vector3(Cos(a),.4f,Sin(a));
                        Add(Place(bend*t*t+n.x*w,.84f+.53f*t,n.z*w),turn*n,
                            Color.Lerp(stalk,Inlay.C(0xb5ab42),.33f*t+.22f*(k%2)));
                        if(j==3 && k>1) Triangle(row,row+k-1,row+k);
                    }
                    if(j>0) Stitch(row,7);
                }
                Blade(Place(0,1,-.02f),turn*new Vector3(-Sign(bend)*.57f,.115f,-.24f)*r,
                    turn*new Vector3(0,.11f,.18f)*r,leaf,Inlay.C(0xa6ba31));
                if(!carved) return;

                // A dark bevel borders the luminous cuts. Zero vertex alpha
                // selects unlit candlelight in Glaze without transparency.
                var bevel=Inlay.C(0x421220);
                var flame=Inlay.C(0xffdf56,0);
                var amber=Inlay.C(0xff920e,0);
                int Cut(float x,float y,float offset,Color color)
                {
                    float z=Sqrt(Max(0,1-x*x-y*y))+offset;
                    return Add(Place(x,y,-z),turn*new Vector3(x,y,-z),color);
                }
                // Slanted triangular eyes with an arched brow.
                float brow=Range(.36f,.51f);
                for(int side=-1;side<=1;side+=2)
                {
                    for(int pass=0;pass<2;pass++)
                    {
                        bool lit=pass==1;
                        float z=lit?.091f:.047f;
                        float trim=lit?.056f:0;
                        Color edge=lit?amber:bevel;
                        int c=Cut(side*.38f,.19f,z,lit?flame:bevel);
                        Cut(side*(.07f+trim),.065f+trim*.5f,z,edge);
                        Cut(side*.35f,.29f-trim,z,lit?flame:bevel);
                        Cut(side*(.61f-trim),brow-trim,z,edge);
                        Cut(side*(.69f-trim),.09f+trim,z,lit?flame:bevel);
                        Cut(side*.43f,-.027f+trim,z,lit?flame:bevel);
                        for(int i=0;i<5;i++) Triangle(c,c+1+i,c+1+(i+1)%5);
                    }
                }
                // Curved grin with alternating notches along the two edges.
                for(int pass=0;pass<2;pass++)
                {
                    bool lit=pass==1;
                    float z=lit?.081f:.043f;
                    for(int j=-8;j<=8;j++)
                    {
                        float t=j/8f,x=t*(lit?.70f:.786f);
                        float y=-.406f+.286f*t*t;
                        float w=(lit?.15f:.207f)*(1-Pow(t,4));
                        float top=y+w-(Abs(j)==3?.145f:0);
                        float low=y-w+(j==0 || Abs(j)==5?.139f:0);
                        int a=Cut(x,top,z,lit?flame:bevel);
                        Cut(x,low,z,lit?amber:bevel);
                        if(j>-8) { Triangle(a-2,a-1,a); Triangle(a,a-1,a+1); }
                    }
                }
            }

            void Halloween(bool tower)
            {
                if(tower)
                {
                    for(int i=-1;i<=1;i++)
                    {
                        float a=i*.72f;
                        Pumpkin(new Vector3(.625f*Sin(a),1.395f,-.625f*Cos(a)),i==0?.222f:.145f,-a*Rad2Deg,i==0);
                    }
                    return;
                }
                for(int i=-7;i<=7;i++)
                {
                    float x=i*2.21f;
                    int side=i%2==0?1:-1;
                    float yaw=Clamp(x*4+Range(-9,9),-36,36);
                    if(i%3!=0)
                    {
                        Pumpkin(new Vector3(x-.116f*side,-2.42f,11.78f),Range(.338f,.402f),yaw,true);
                        if(i%2==0) Pumpkin(new Vector3(x+.36f*side,-2.42f,11.59f),.167f,yaw,false);
                    }
                    else Pumpkin(new Vector3(x+.98f*side,-3f,11.71f),.295f,yaw,true);

                    // A loose garland spills over the edge of each cap.
                    Vector3 p=new(x+side*.33f,-2.391f,11.33f);
                    float phase=Range(0,2*PI);
                    for(int k=0;k<8;k++)
                    {
                        float s=k%2==0?1:-1;
                        var next=p+new Vector3(.05f*Sin(phase+k*.92f),-.066f,-.005f);
                        Blade(p,next-p,Vector3.right*.024f,leaf,leaf);
                        Blade(p,new Vector3(s*Range(.10f,.18f),Range(-.12f,.05f),-.035f),
                            new Vector3(.016f,.061f,.018f),leaf,k%3==0?Inlay.C(0xe79923):Inlay.C(0x94aa36));
                        p=next;
                    }
                }
            }

            internal Mesh Build(Occasion festival,bool tower)
            {
                vertices.Clear(); normals.Clear(); colors.Clear(); indices.Clear();
                bool winter=festival==Occasion.Christmas;
                if(festival==Occasion.Halloween) Halloween(tower);
                else if(!tower)
                {
                    if(winter) Winter(); else Spring();
                }
                else if(winter)
                {
                    Drift(new Vector3(0,1.995f,0),.70f,.70f,.094f,1);
                    Drift(new Vector3(0,2.405f,0),.245f,.245f,.21f,1);
                    for(int i=-3;i<=3;i++) Ice(new Vector3(i*.154f,2,-Sqrt(.47f-i*i*.023716f)),Range(.08f,.21f));
                }
                else for(int i=-2;i<=2;i++)
                {
                    float a=i*.57f;
                    Cluster(new Vector3(.56f*Sin(a),1.398f,-.56f*Cos(a)),.72f,3);
                }
                var mesh=new Mesh {name=festival==Occasion.Halloween?"Jack-o'-lanterns":winter?"Winter drifts":"Spring blooms"};
                mesh.SetVertices(vertices);
                mesh.SetColors(colors);
                mesh.SetNormals(normals);
                mesh.SetTriangles(indices,0);
                mesh.UploadMeshData(true);
                return mesh;
            }
        }
    }
}
