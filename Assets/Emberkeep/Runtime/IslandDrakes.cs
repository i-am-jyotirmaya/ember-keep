using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Emberkeep
{
    // The five underlying skulls, jaws, claws and target volumes remain rigged.
    // Each island grows its own wings, crest and tail on their original joints.
    // Bake once on arrival. No updating vertices or allocating meshes per frame.
    internal sealed class IslandDrake
    {
        readonly Drake rig;
        readonly MeshFilter[] skin;
        readonly Mesh[] original;
        readonly MeshFilter crest, mandala;
        readonly Renderer crestRenderer, sealRenderer;
        readonly MaterialPropertyBlock details=new();
        int breed=-1;
        bool guardian;
        Palette palette;
        static readonly int Scale=Shader.PropertyToID("_IslandScale");
        static readonly int Accent=Shader.PropertyToID("_IslandAccent");
        static readonly int Flash=Shader.PropertyToID("_Flash");
        static readonly int Filigree=Shader.PropertyToID("_Filigree");

        internal IslandDrake(Drake drake)
        {
            rig=drake;
            var port=rig.wings[0].bone;
            skin=new[]{port.GetComponent<MeshFilter>(),rig.wings[1].bone.GetComponent<MeshFilter>(),
                rig.tail.bone.GetComponentInChildren<MeshFilter>(true)};
            original=new[]{skin[0].sharedMesh,skin[1].sharedMesh,skin[2].sharedMesh};
            MeshFilter Attach(Transform parent,string name)
            {
                var part=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
                part.layer=port.gameObject.layer;
                part.transform.SetParent(parent,false);
                var renderer=part.GetComponent<MeshRenderer>();
                renderer.sharedMaterial=port.GetComponent<Renderer>().sharedMaterial;
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                renderer.receiveShadows=false;
                return part.GetComponent<MeshFilter>();
            }
            crest=Attach(rig.head.bone,"Island crest");
            mandala=Attach(rig.transform,"Bell seal");
            crestRenderer=crest.GetComponent<Renderer>();
            sealRenderer=mandala.GetComponent<Renderer>();
        }

        static void Release(MeshFilter part,Mesh preserve=null)
        {
            if(!part) return;
            var current=part.sharedMesh;
            if(current && current!=preserve) Object.Destroy(current);
            part.sharedMesh=preserve;
        }

        internal void Clear()
        {
            if(breed<0) return;
            breed=-1;
            for(int i=0;i<skin.Length;i++) Release(skin[i],original[i]);
            Release(crest);
            Release(mandala);
        }

        internal void Apply(int region,bool boss,bool crowned)
        {
            if(crestRenderer.enabled!=crowned) crestRenderer.enabled=crowned;
            if(sealRenderer.enabled!=crowned) sealRenderer.enabled=crowned;
            if(breed==region && guardian==boss) return;
            Clear();
            breed=region;
            guardian=boss;
            bool opposite=region==0 && rig.species==Species.Glacia;
            palette=new Palette(region,opposite);
            string name=SkyRoute.Islands[region]+(boss?" guardian":" flight");
            var form=new Anatomy(palette,region,boss,rig.species);
            // The V2 rigs keep their authored wings and tails. Island dye,
            // animated crests and guardian seals still follow the encounter.
            if(!rig.botanicalV2 && !rig.mobileV2)
            {
                form.Wing();
                skin[0].sharedMesh=form.Bake(name+" · left wing",true);
                skin[1].sharedMesh=form.Bake(name+" · right wing");
                form.Tail();
                skin[2].sharedMesh=form.Bake(name+" · tail");
            }
            if(!rig.botanicalV2 || region!=3)
            {
                form.Crest();
                crest.sharedMesh=form.Bake(name+" · crest");
            }
            if(boss)
            {
                form.Seal();
                mandala.sharedMesh=form.Bake(name+" · bell seal");
                mandala.transform.localPosition=new Vector3(0,.36f,1.45f);
            }
        }

        internal void Pose(MaterialPropertyBlock hide,float t,float charge,float flash,float bank)
        {
            bool active=breed>=0;
            hide.SetVector(Scale,active?new Vector4(palette.hide.r,palette.hide.g,palette.hide.b,guardian?.88f:.68f):Vector4.zero);
            hide.SetVector(Accent,active?(Vector4)palette.accent:Vector4.zero);
            if(!active) return;
            // The crest fans open on the inhale. The resonating seal floats at
            // a different depth from the shoulder so the silhouette banks in 3D.
            float swell=.023f*Sin(t*3.9f-.7f)+.085f*charge;
            crest.transform.localScale=new Vector3(1+swell,1+swell*.74f,1);
            details.SetFloat(Flash,flash);
            details.SetFloat(Filigree,1);
            Elements.Tint(crestRenderer,details,rig.aura,.12f+.22f*charge);
            if(!guardian) return;
            float twist=(breed is 3 or 5 or 7)?6*Sin(t*.63f):t*(breed%2==0?1:-1)*8;
            mandala.transform.localRotation=Quaternion.Euler(5*Cos(t*1.4f),8*Sin(t*.8f),twist-.45f*bank);
            mandala.transform.localScale=Vector3.one*(.98f+.025f*Sin(t*2)+charge*.09f);
            Elements.Tint(sealRenderer,details,rig.aura,.17f+.36f*charge);
        }

        readonly struct Palette
        {
            internal readonly Color hide,shadow,accent,light,jewel;
            internal Palette(int island,bool opposite)
            {
                var colors=island switch {
                    0 when opposite => (0x739feb,0x191e5b,0xbdbfff,0xfff9ef,0x4bffed),
                    0 => (0x9b49cf,0x231135,0xee72b9,0xffd58a,0xff6cbc),
                    1 => (0x9e3530,0x3a152a,0xfa5b24,0xffbe45,0xfff18c),
                    2 => (0x4789cd,0x1b275f,0x5dd8f6,0xb4f1ff,0xf7ffff),
                    3 => (0x478656,0x1c3743,0xaace36,0xf9ca60,0xff8496),
                    4 => (0x5148aa,0x1e163f,0x8572fa,0x6adaff,0xfff591),
                    5 => (0x238c94,0x10254c,0x4bd7bf,0xf1b05b,0xfff4cc),
                    6 => (0x53417f,0x150f36,0xb954ce,0xfd87a5,0x79fff1),
                    7 => (0x984c44,0x261837,0xd37d33,0xffd367,0x66f7fb),
                    _ => (0x393675,0x131a43,0x7874d8,0xffbb76,0xfff5c2)
                };
                hide=Inlay.C(colors.Item1);
                shadow=Inlay.C(colors.Item2);
                accent=Inlay.C(colors.Item3);
                light=Inlay.C(colors.Item4);
                jewel=Inlay.C(colors.Item5,240f/255);
            }
        }

        // Parametric surfaces use the same vertex color and flex conventions
        // as the hand-modeled dragon pieces in Glaze.
        sealed class Anatomy
        {
            readonly List<Vector3> pos=new(9600);
            readonly List<Vector3> norm=new(9600);
            readonly List<Color32> color=new(9600);
            readonly List<int> indices=new(51000);
            readonly Color hide,shade,accent,light,jewel;
            readonly int region;
            readonly bool boss;
            readonly float stature;
            readonly Species kind;

            internal Anatomy(Palette p,int region,bool boss,Species kind)
            {
                hide=p.hide; shade=p.shadow; accent=p.accent; light=p.light; jewel=p.jewel;
                this.region=region;
                this.boss=boss;
                this.kind=kind;
                stature=boss?1.09f:kind is Species.Cinder or Species.Bramble?1.0f:.94f;
            }

            static Vector3 V(float x,float y,float z=0) => new(x,y,z);
            static Vector3 Polar(float angle,float radius,float z=0) => V(Cos(angle)*radius,Sin(angle)*radius,z);
            static Color Mix(Color a,Color b,float u) => Color.Lerp(a,b,u);
            static Vector3 Arc(Vector3 a,Vector3 b,Vector3 c,float t)
                => a*((1-t)*(1-t))+b*(2*t*(1-t))+c*(t*t);

            internal Mesh Bake(string name,bool mirror=false)
            {
                var mesh=new Mesh{name=name,hideFlags=HideFlags.DontSave};
                // Reflect the shape at bake time so winding and normals agree.
                void Reflect()
                {
                    for(int i=0;i<pos.Count;i++)
                    {
                        var p=pos[i]; p.x=-p.x; pos[i]=p;
                        var n=norm[i]; n.x=-n.x; norm[i]=n;
                    }
                    for(int i=0;i<indices.Count;i+=3)
                    {
                        int first=indices[i];
                        indices[i]=indices[i+2];
                        indices[i+2]=first;
                    }
                }
                if(mirror) Reflect();
                mesh.SetVertices(pos);
                mesh.SetNormals(norm);
                mesh.SetColors(color);
                mesh.SetTriangles(indices,0);
                var bounds=mesh.bounds;
                bounds.Expand(1.25f);
                mesh.bounds=bounds;
                mesh.UploadMeshData(true);
                if(mirror) Reflect();
                else { pos.Clear(); norm.Clear(); color.Clear(); indices.Clear(); }
                return mesh;
            }

            void Point(Vector3 point,Vector3 normal,Color pigment)
            {
                pos.Add(point);
                norm.Add(normal);
                color.Add(pigment);
            }

            void Quad(int a,int b,int c,int d)
            {
                indices.Add(a); indices.Add(b); indices.Add(c);
                indices.Add(a); indices.Add(c); indices.Add(d);
            }

            // A quadratic rib with an elliptical cross section. Feather vanes
            // swell in the middle; pointed horns taper all the way to the tip.
            void Rib(Vector3 a,Vector3 b,Vector3 c,float width,Color root,Color end,
                float thickness=1,float swell=0,float tip=0,int sides=8,int sections=10)
            {
                int start=pos.Count;
                for(int i=0;i<=sections;i++)
                {
                    float u=i/(float)sections;
                    var center=Arc(a,b,c,u);
                    var forward=Vector3.Lerp(b-a,c-b,u).normalized;
                    if(forward.sqrMagnitude<.5f) forward=(c-a).normalized;
                    var right=Vector3.Cross(forward,Vector3.forward).normalized;
                    if(right.sqrMagnitude<.5f) right=Vector3.right;
                    var depth=Vector3.Cross(forward,right);
                    float radius=width*Max(.008f,Lerp(1-swell,tip,u)+swell*Sin(u*PI));
                    Color ink=Mix(root,end,SmoothStep(0,1,u));
                    for(int j=0;j<sides;j++)
                    {
                        float angle=2*PI*j/sides,x=Cos(angle),z=Sin(angle);
                        var n=(right*x+depth*(z/thickness)).normalized;
                        var tone=Mix(ink,shade,.23f*(1-Abs(z))+.14f*(1-u));
                        Point(center+(right*x+depth*(z*thickness))*radius,n,tone);
                        if(i>0)
                        {
                            int l=start+i*sides,k=(j+1)%sides;
                            Quad(l+j-sides,l+k-sides,l+k,l+j);
                        }
                    }
                }
            }

            // Brushed facets around a high central ridge. Also used for the
            // diamond plates running down the breast of the wing.
            void Facet(Vector3 a,Vector3 b,float width,Color from,Color to,float depth=.52f)
            {
                var axis=b-a;
                var middle=a+.39f*axis;
                var side=Vector3.Cross(axis,Vector3.forward).normalized*width;
                var front=Vector3.Cross(axis.normalized,side)*depth;
                var p=middle+side; var q=middle-side;
                var r=middle+front; var s=middle-front;
                void Triangle(Vector3 x,Vector3 y,Vector3 z,Color tip,Color flint)
                {
                    int l=pos.Count;
                    var n=Vector3.Cross(y-x,z-x).normalized;
                    if(Vector3.Dot(n,(y+z)*.5f-middle)<0) n=-n;
                    Point(x,n,tip);
                    Point(y,n,flint);
                    Point(z,n,Mix(from,to,.75f));
                    indices.Add(l); indices.Add(l+1); indices.Add(l+2);
                }
                var dark=Mix(from,shade,.32f);
                Triangle(a,p,r,dark,from); Triangle(a,r,q,from,dark);
                Triangle(a,q,s,dark,from); Triangle(a,s,p,from,dark);
                Triangle(b,r,p,to,to); Triangle(b,q,r,to,from);
                Triangle(b,s,q,to,dark); Triangle(b,p,s,to,from);
            }

            void Leaf(Vector3 a,Vector3 b,Vector3 c,float radius,Color baseColor,Color tip)
            {
                Rib(a,b,c,radius,baseColor,tip,.28f,.99f,0,8,9);
                var d=Vector3.back*(radius*.275f);
                Rib(a,b+2*d,c,.023f,light,tip,.68f,.4f,0,4,8);
            }

            void Gem(Vector3 center,float width,float height)
            {
                var axis=Vector3.up*height;
                Facet(center-axis,center+axis,width,shade,light);
                center+=Vector3.back*(width*.33f);
                Facet(center-axis*.73f,center+axis*.73f,width*.65f,accent,jewel);
            }


            // Individual web panels curve between the elbow and adjacent digits.
            // The trailing edge pulls in between spars like a bat's membrane.
            void Web(Vector3 wrist,Vector3 first,Vector3 last,float bite,float arch)
            {
                const int rows=9,cols=12;
                var average=(first+last)*.5f;
                var inward=(wrist-average).normalized*bite;
                Vector3 At(float u,float v)
                {
                    var draw=4*v*(1-v);
                    var rim=Vector3.LerpUnclamped(first,last,v)+inward*draw;
                    var p=Vector3.LerpUnclamped(wrist,rim,u);
                    p.y+=arch*Sin(PI*u);
                    p.z+=Sin(PI*u)*(.23f*draw+.034f*Sin(PI*v*4));
                    return p;
                }
                for(int i=0;i<=rows;i++)
                    for(int j=0;j<=cols;j++)
                    {
                        float u=Max(.012f,i/(float)rows),v=j/(float)cols;
                        var n=Vector3.Cross((At(u+.008f,v)-At(u-.008f,v))*100,
                            (At(u,v+.008f)-At(u,v-.008f))*100).normalized;
                        if(n.sqrMagnitude<.5f) n=Vector3.back;
                        if(n.z>0) n=-n;
                        var pigment=Mix(shade,accent,u*(.65f+.35f*Sin(v*PI)));
                        pigment=Mix(pigment,light,i==rows?.82f:.23f*u*u*Sin(v*PI));
                        Point(At(u,v),n,pigment);
                        int k=pos.Count-1;
                        if(i>0 && j>0) Quad(k-cols-2,k-1,k,k-cols-1);
                    }
            }

            void Bat(Vector3 elbow,Vector3[] tips,float bite,float curve)
            {
                for(int i=0;i<tips.Length;i++)
                {
                    var end=tips[i];
                    var root=elbow+Vector3.back*.023f;
                    if(i>0) Web(elbow,tips[i-1],end,bite,curve);
                    var bend=(root+end)*.5f+V(0,curve*2,-.083f);
                    Rib(root,bend,end,i==0?.175f:.093f,hide,light,.76f);
                    if(i<tips.Length-1)
                    {
                        var dir=(end-bend).normalized;
                        Facet(end-dir*.36f,end+dir*.17f,.068f,light,jewel);
                    }
                }
                Rib(V(-.21f,-.37f,.04f),V(elbow.x*.5f,elbow.y*.9f,-.07f),elbow,.255f,shade,hide,.9f,.13f,.5f);
                Rib(V(.02f,-.13f,-.1f),V(elbow.x*.6f,elbow.y+.25f,-.16f),elbow,.098f,hide,light,.8f,.4f,.42f);
                Gem(elbow+V(0,.04f,-.18f),.16f,.335f);
            }

            internal void Wing()
            {
                // Each form has its own supporting anatomy and resting contour.
                float s=stature;
                switch(region)
                {
                    case 0: // Two halves of the eclipsed moon.
                        Bat(V(1.42f,1.22f),new[]{V(3.16f,2.02f),V(4.37f,1.25f),V(3.43f,.32f),
                            V(2.67f,-.45f),V(1.48f,-1.2f),V(0,-.49f)},.39f,.25f);
                        for(int i=0;i<4;i++)
                            Rib(V(.4f,.31f),V(2.75f,2.65f-i*.23f,-.3f),V(3.53f-i*.19f,2.48f-i*.28f,-.18f),
                                .11f,shade,i%2==0?light:accent,.44f,.74f);
                        break;
                    case 1: // Erupted basalt plates over a hot membrane.
                        Bat(V(1.58f,1.41f),new[]{V(3.31f*s,2.54f),V(4.12f*s,1.25f),
                            V(3.88f*s,.19f),V(2.64f*s,-.75f),V(1.39f,-1.16f),V(0,-.52f)},.32f,.13f);
                        for(int i=0;i<6;i++)
                        {
                            var a=V(.54f+.31f*i,.46f+i*.24f,-.22f);
                            Facet(a,a+V(.6f,.98f-i*.066f,.15f),.237f,shade,hide);
                            Facet(a+V(.03f,0,-.09f),a+V(.54f,.77f-i*.057f),.069f,accent,light);
                        }
                        if(boss) for(int i=0;i<5;i++)
                            Rib(V(.11f,-.35f),V(1.87f,.45f-i*.42f,.28f),V(3.81f-.45f*i,-.81f-.26f*i,.25f),
                                .245f,shade,i%2==0?light:accent,.38f,.92f);
                        break;
                    case 2: // Faceted, hanging ice blades.
                        Rib(V(-.25f,-.28f),V(1.6f,1.96f),V(4.15f*s,2.04f),.24f,shade,accent,.52f);
                        for(int i=11;i>=0;i--)
                        {
                            float u=i/11f;
                            var a=V(.2f+u*2.03f,.22f+1.26f*u,-u*.29f);
                            var b=V(s*(1.08f+3.05f*u),-1.42f+3.82f*u*u+(i%2)*.17f,.12f-u*.3f);
                            Facet(a,b,.32f+.11f*Sin(PI*u),hide,light);
                            Facet(a+V(0,.05f,-.169f),Vector3.Lerp(a,b,.86f)+V(0,0,-.09f),.138f,shade,jewel,.64f);
                            if(boss) Facet(a+V(-.19f,0,.23f),b+V(.06f,-.49f,.29f),.19f,shade,accent);
                        }
                        for(int i=0;i<7;i++)
                        {
                            var p=V(.06f+i*.4f,.2f+.18f*i,-.27f);
                            Facet(p,p+V(.48f+i*.09f,.95f-i*.05f,-.135f),.23f,shade,i%2==0?light:accent);
                        }
                        break;
                    case 3: // A living branch supporting overlapping leaflets.
                        Rib(V(-.12f,-.15f),V(1.72f,1.89f),V(3.91f*s,1.62f),.216f,shade,light);
                        for(int course=0;course<3;course++)
                        {
                            int count=course==0?10:7;
                            for(int i=count-1;i>=0;i--)
                            {
                                float u=i/(float)(count-1),x=1-course*.22f,z=.39f-course*.39f;
                                var a=V(.31f+.52f*u,.41f*u,z);
                                var b=V(s*x*(1+3.27f*Sin(1.78f*u)),-1.41f+x*(3.92f*u)+course*.22f,z+u*.4f);
                                Leaf(a,(a+b)*.5f+V(.19f,.39f+.21f*Cos(i),-.27f),b,(course==0?.59f:.38f),
                                    shade,course==1?hide:i%3==1?light:accent);
                            }
                        }
                        for(int i=0;i<(boss?6:3);i++)
                            Gem(V(.75f+i*.39f,.5f+i*.18f,-.67f),.087f,.15f);
                        break;
                    case 4: // Jagged storm pinions and double lightning spars.
                        Bat(V(1.23f,1.23f),new[]{V(4.64f*s,1.86f),V(3.63f,.14f),V(2.38f,-.66f),
                            V(1.36f,-1.19f),V(0,-.23f)},.31f,.1f);
                        for(int i=0;i<5;i++)
                        {
                            float y=.39f-i*.29f;
                            var a=V(.55f,y,-.3f); var b=V(2.47f-i*.21f,y+.91f,-.32f);
                            var c=b+V(-.12f,-.52f); var d=V(s*(4.47f-.49f*i),y+1.67f-i*.41f,-.38f);
                            Facet(a,b,.242f,shade,accent);
                            Facet(c,d,.207f,hide,i%2==0?light:accent);
                            Rib(b-Vector3.up*.05f,(b+c)*.5f,c,.062f,light,jewel,.86f,0,.88f,5,2);
                            Rib(a+V(0,0,-.095f),(a+b)*.5f+V(0,0,-.16f),b,.054f,light,jewel);
                        }
                        if(boss) for(int i=0;i<4;i++)
                            Rib(V(.43f,.19f),V(1.31f+i*.45f,2.52f),V(1.95f+i*.57f,2.77f-i*.15f),
                                .22f,shade,i%2==0?jewel:accent,.42f,.94f);
                        break;
                    case 5: // Lionfish fans, crowned with a swept sail.
                        var fin=V(.35f,.07f,.13f);
                        for(int i=0;i<10;i++)
                        {
                            float u=i/9f;
                            var ray=V(1.01f+3.19f*s*Sin(2.53f*u),-1.68f+3.96f*u,.35f*Cos(4*u));
                            var bend=Vector3.Lerp(fin,ray,.56f)+V(.27f,.35f,-.2f);
                            Rib(fin,bend,ray,.49f,shade,i%2==0?accent:hide,.37f,.91f);
                            Rib(fin,bend+V(0,0,-.32f),ray+V(.41f,0),.055f,light,jewel);
                        }
                        for(int i=0;i<(boss?5:2);i++)
                            Rib(V(.26f,-.17f),V(1.2f+.61f*i,-2.6f+.16f*i,.42f),
                                V(2.92f+.38f*i,-1.3f+i*.28f,.47f),.135f,shade,i%2==0?light:accent,.51f,.66f);
                        Gem(V(1.37f,.12f,-.45f),.18f,.49f);
                        break;
                    case 6: // Luna moth markings and long, coiling hindwings.
                        for(int i=0;i<2;i++)
                        {
                            float offset=-1.17f*i,reach=s*(1-i*.22f);
                            for(int j=0;j<6;j++)
                            {
                                float u=j/5f;
                                var b=V((4.38f-u*1.12f)*reach,offset+2.39f-u*2.68f-i*.36f,-.07f*j);
                                Leaf(V(0,.07f),V(2.17f,offset+1.29f-u*.83f,-.12f),b,.61f,shade,j%3==0?light:accent);
                            }
                        }
                        var center=V(2.63f*s,.8f,-.55f);
                        Ring(center,.56f,.071f,light,0,2*PI);
                        Ring(center,.45f,.163f,shade,0,2*PI);
                        Gem(center+V(0,0,-.12f),.27f,.41f);
                        for(int i=0;i<(boss?3:1);i++)
                            Rib(V(.52f,-.23f),V(2.17f,-2.19f,.18f),V(3.3f+i*.36f,-1.94f+.31f*i),
                                .195f,hide,i%2==0?accent:jewel,.53f,.38f);
                        break;
                    case 7: // Gilded, segmented fan armor with missing plates.
                        Bat(V(1.33f,1.37f),new[]{V(3.92f,2.04f),V(3.87f,.57f),V(3.16f,-.35f),
                            V(1.66f,-1.31f),V(0,-.53f)},.18f,.15f);
                        for(int i=0;i<8;i++)
                        {
                            var top=V(.71f+i*.22f,.06f+i*.18f,-.27f);
                            var edge=V(.86f+s*i*.486f,-1.68f+i*.49f,-.28f);
                            Facet(top,edge,.353f,shade,i==4?hide:accent);
                            Facet(top+V(0,0,-.19f),Vector3.Lerp(top,edge,.79f)+V(0,0,-.11f),.16f,
                                i%3==0?accent:hide,light);
                        }
                        for(int i=0;i<5;i++)
                        {
                            var basePoint=V(.55f+i*.53f,.39f+i*.25f,-.53f);
                            Facet(basePoint,basePoint+V(.55f,.92f,.05f),.19f,shade,light);
                            Gem(basePoint,.132f,.23f);
                        }
                        break;
                    default: // Sunrise fans, with a second dark layer below.
                        for(int tier=0;tier<(boss?4:3);tier++)
                        {
                            int count=12-2*tier;
                            float span=s*(1-.153f*tier);
                            for(int i=0;i<count;i++)
                            {
                                float u=i/(float)(count-1),z=.37f-.235f*tier;
                                var a=V(.27f,.24f*u,z);
                                var b=V(span*(1.38f+3.08f*Sin(u*1.74f)),span*(-1.86f+u*4.27f)+tier*.16f,z+.25f*u);
                                var bend=Vector3.Lerp(a,b,.57f)+V(.15f,.98f*(1-u)-.24f*u,-.13f);
                                var tip=tier switch {0=>light,1=>accent,2=>jewel,_=>accent};
                                Rib(a,bend,b,.39f-.044f*tier,shade,tip,.42f,.96f);
                                Rib(a,bend+V(0,0,-.25f),b,.025f,hide,light,.67f,.21f,0,5);
                            }
                        }
                        break;
                }
                // Overlapping scutes keep the wing root tied into the shoulder.
                for(int i=0;i<5;i++)
                {
                    var a=V(.1f+i*.18f,.02f+i*.14f,-.39f);
                    Rib(a,a+V(.24f,.38f,-.23f),a+V(.56f,.29f),.166f,hide,i==2?jewel:accent,.69f,.69f);
                }
            }


            void Ring(Vector3 center,float radius,float width,Color pigment,float from,float to)
            {
                const int sides=8;
                int steps=Max(6,CeilToInt((to-from)*12));
                int first=pos.Count;
                for(int i=0;i<=steps;i++)
                {
                    var radial=Polar(Lerp(from,to,i/(float)steps),1);
                    var p=center+radius*radial;
                    for(int j=0;j<sides;j++)
                    {
                        float angle=j*PI*2/sides;
                        var n=Cos(angle)*radial+Sin(angle)*Vector3.back;
                        Point(p+width*n,n,Mix(shade,pigment,.45f+.55f*Sin(angle)));
                        if(i==0) continue;
                        int l=first+i*sides,k=(j+1)%sides;
                        Quad(l+j-sides,l+k-sides,l+k,l+j);
                    }
                }
            }

            // Anchored at the hips. The terminal ornament follows Glaze's
            // travelling tail wave as a single continuous articulated mesh.
            internal void Tail()
            {
                int sign=kind==Species.Bramble?-1:1;
                float curl=region switch {1=>1.04f,3=>.76f,5=>-.92f,6=>-1.12f,8=>.3f,_=>.14f};
                float reach=(boss?3.46f:3.19f)*sign;
                var root=V(0,.19f,.05f);
                var mid=V(.57f*reach,-1.13f,.09f);
                var tip=V(reach,curl,.18f);
                var elbow=V(0,-1.42f,.64f);
                var bend=V(reach*.94f,-.97f,-.24f);
                Rib(root,elbow,mid,.47f,hide,hide,.95f,0,.62f,13,19);
                Rib(mid,bend,tip,.29f,hide,accent,.91f,0,.32f,13,19);
                for(int i=0;i<16;i++)
                {
                    float u=i/16f,t=u<.5f?u*2:2*u-1;
                    var p=u<.5f?Arc(root,elbow,mid,t):Arc(mid,bend,tip,t);
                    float size=.43f-.31f*u;
                    var top=p+V(size*sign,1.48f*size,-.146f);
                    Facet(p+V(0,-size*.59f,-size*.5f),top,size*.62f,hide,i%3==0?light:accent);
                    p.z-=size*.73f;
                    Rib(p+V(0,size*.63f),p+V(.097f*sign,0,-size*.46f),p+V(.35f*sign,-.73f*size),
                        .075f,accent,shade,.65f,.46f,0,6,5);
                }
                switch(region)
                {
                    case 0: case 6:
                        Ring(tip,.45f,.112f,light,sign>0?1.1f:4.24f,sign>0?5.85f:8.99f);
                        Gem(tip,.167f,.324f);
                        break;
                    case 1:
                        for(int i=0;i<10;i++)
                        {
                            var outward=Polar(i*.2f*PI,1);
                            Facet(tip-.18f*outward,tip+.62f*outward,.185f,shade,accent);
                        }
                        Gem(tip+V(0,0,-.265f),.28f,.43f);
                        break;
                    case 2: case 7:
                        for(int i=-2;i<=2;i++)
                            Facet(tip+V(0,-.24f),tip+V(i*.32f*sign,.98f-.19f*Abs(i)),.19f,
                                shade,i%2==0?light:accent);
                        break;
                    case 3: case 5: case 8:
                        int leaves=region==8?9:6;
                        for(int i=0;i<leaves;i++)
                        {
                            float turn=PI*i/leaves;
                            var dir=Polar(turn,1);
                            Leaf(tip,tip+dir*.75f+V(.24f*sign,.2f,-.16f),tip+dir*1.16f,.2f,
                                hide,i%2==0?light:accent);
                        }
                        Gem(tip+V(0,0,-.22f),.2f,.31f);
                        break;
                    case 4:
                        var bolt=tip+V(-sign*.12f,.81f);
                        Facet(tip+V(0,-.2f),bolt,.222f,shade,light);
                        Facet(bolt+V(0,-.38f),bolt+V(.49f*sign,.5f),.16f,accent,jewel);
                        break;
                }
            }

            internal void Crest()
            {
                for(int sign=-1;sign<=1;sign+=2)
                {
                    Vector3 Side(float x,float y,float z=0) => V(sign*x,y,z);
                    var socket=Side(.58f,.37f,-.44f);
                    var cheek=Side(.66f,-.08f,-.42f);
                    switch(region)
                    {
                        case 0:
                            var moon=Side(.95f,.77f,.06f);
                            Ring(moon,.86f,.122f,light,sign<0?.97f:-1.57f,sign<0?4.71f:2.17f);
                            Gem(moon+Side(.86f,0),.124f,.26f);
                            break;
                        case 1:
                            // A red-hot crown emerges between the ram horns.
                            for(int k=0;k<(boss?4:2);k++)
                            {
                                var a=Side(.13f+k*.19f,.57f,-.67f+.13f*k);
                                var b=a+Side(.14f+.11f*k,1.21f-.2f*k,.54f);
                                Facet(a,b,.171f,shade,accent);
                                Facet(a+V(0,0,-.081f),b+V(0,-.19f,-.16f),.078f,accent,jewel);
                            }
                            if(boss) Rib(cheek,Side(1.72f,-1.15f,-.42f),Side(1.49f,.34f,-.67f),
                                .175f,shade,light,.74f,.23f);
                            break;
                        case 2:
                            for(int k=0;k<5;k++)
                            {
                                float a=k*.69f-.92f;
                                var tip=socket+Side(1.35f*Cos(a),1.34f*Sin(a),.19f*k);
                                Facet(socket,tip,.215f,hide,k%2==1?light:jewel);
                                if(boss) Facet(cheek,cheek+Side(.49f+.21f*k,-1.32f+.16f*k,.29f),
                                    .137f,shade,accent);
                            }
                            break;
                        case 3:
                            Rib(socket,Side(2.39f,.29f),Side(2.53f,1.95f),.135f,shade,light);
                            for(int k=0;k<(boss?7:4);k++)
                            {
                                float a=k*.354f-1.39f;
                                var tip=cheek+Side(1.48f*Cos(a),1.34f*Sin(a),.28f+.14f*k);
                                Leaf(cheek,Side(1.38f,.27f-.13f*k,-.19f),tip,.26f,
                                    hide,k%3==0?jewel:accent);
                            }
                            break;
                        case 4:
                            for(int k=0;k<(boss?5:3);k++)
                            {
                                var point=Side(2.03f-k*.09f,1.45f-k*.43f,.09f);
                                var basePos=socket-Side(0,.14f*k);
                                Facet(basePos,point,.216f,shade,accent);
                                Facet(Vector3.Lerp(basePos,point,.32f)-Vector3.forward*.134f,
                                    point-Side(.17f,0,.07f),.074f,light,jewel);
                            }
                            break;
                        case 5:
                            var start=Side(.42f,-.12f,-.94f);
                            Rib(start,Side(2.17f,-1.18f,-.97f),Side(2.14f,.27f,-.83f),.074f,light,jewel,.84f,.21f);
                            Rib(start,Side(1.38f,-1.16f,-.78f),Side(1.82f,-.67f,-.62f),.049f,hide,light);
                            for(int i=0;i<5;i++)
                                Leaf(cheek,Side(1.31f,.23f-i*.28f,.03f),
                                    Side(1.71f-i*.16f,.35f-i*.45f,.57f),.197f,shade,i%2==0?accent:light);
                            break;
                        case 6:
                            Rib(socket,Side(1.02f,1.89f,.25f),Side(1.93f,1.48f),.089f,shade,light);
                            Gem(Side(1.93f,1.48f),.11f,.19f);
                            for(int i=0;i<(boss?5:3);i++)
                                Rib(cheek,Side(1.71f,.39f-i*.33f,.04f),Side(1.99f-i*.23f,.57f-.47f*i,.29f),
                                    .194f,hide,i%2==0?accent:light,.39f,.93f);
                            break;
                        case 7:
                            for(int i=0;i<(boss?4:2);i++)
                            {
                                var a=Side(.16f+.21f*i,.48f,-.67f);
                                var b=a+Side(.085f+.12f*i,1.53f-.24f*i,.47f);
                                Facet(a,b,.181f,shade,light);
                                Gem(Vector3.Lerp(a,b,.39f)-V(0,0,.12f),.087f,.156f);
                            }
                            Facet(cheek+V(0,-.31f),Side(1.19f,.42f,-.51f),.229f,shade,light);
                            break;
                        default:
                            for(int i=0;i<7;i++)
                            {
                                float angle=i*.39f-.85f;
                                var ray=Side(Cos(angle),Sin(angle));
                                var basePos=Side(.64f,.18f,-.14f);
                                var tip=basePos+ray*(1.36f+.48f*Sin(1.96f*angle))+.26f*Vector3.forward;
                                Rib(basePos,Vector3.Lerp(basePos,tip,.61f)+Side(.29f,.35f,-.1f),tip,
                                    .24f,shade,i%2==0?light:accent,.4f,.87f);
                            }
                            break;
                    }
                }
                // Gem sits above the brow, leaving eyes, teeth and mouth free.
                Gem(V(0,.58f,-.778f),boss?.235f:.136f,boss?.35f:.23f);
            }

            internal void Seal()
            {
                float radius=region switch {0=>2.09f,2=>2.34f,5=>2.08f,7=>2.21f,_=>2.49f};
                int spokes=region switch {0=>8,1=>10,2=>6,3=>7,4=>5,5=>12,6=>4,7=>9,_=>16};
                if(region is 0 or 5 or 6 or 8) Ring(Vector3.zero,radius,.045f,light,0,PI*2);
                if(region is 5 or 7 or 8) Ring(Vector3.zero,radius*.91f,.031f,accent,0,PI*2);
                for(int i=0;i<spokes;i++)
                {
                    float step=PI*2/spokes,angle=PI*.5f+step*i;
                    var dir=Polar(angle,1);
                    var tangent=Polar(angle+PI*.5f,1);
                    var seam=radius*dir;
                    if(region is 0 or 1 or 5 or 6 or 7 or 8)
                        Ring(Vector3.zero,radius+.137f,.052f,region==7?light:accent,angle+.04f,angle+step-.14f);
                    switch(region)
                    {
                        case 2:
                            Facet(dir*1.54f,dir*3.44f,.145f,hide,jewel);
                            for(int h=-1;h<=1;h+=2)
                            {
                                Facet(seam-.15f*dir,seam+.5f*dir+.42f*h*tangent,.077f,accent,light);
                                Facet(seam+.28f*dir,seam+.72f*dir+.35f*h*tangent,.06f,accent,jewel);
                            }
                            break;
                        case 3:
                            var bud=seam+.14f*tangent;
                            Rib(1.16f*dir,seam-.61f*tangent,bud,.136f,shade,light);
                            Leaf(bud-.16f*dir,bud+.19f*tangent+.39f*dir,bud+.76f*dir,.194f,hide,accent);
                            Leaf(bud,bud+.42f*tangent,bud+.74f*tangent+.34f*dir,.153f,hide,jewel);
                            break;
                        case 4:
                            var jolt=seam+.37f*tangent;
                            Facet(dir*1.44f,jolt,.226f,hide,light);
                            Facet(jolt-.38f*tangent-.23f*dir,jolt+.94f*dir,.16f,accent,jewel);
                            break;
                        case 6:
                            Ring(seam,.33f,.069f,accent,0,2*PI);
                            Gem(seam,.124f,.29f);
                            break;
                        case 7:
                            Facet(seam-.28f*dir,seam+dir*(i%3==0?.85f:.51f),.22f,hide,light);
                            Gem(seam-.16f*Vector3.forward,.134f,.18f);
                            break;
                        default:
                            float length=region==8 && i%2==0?.86f:.42f;
                            Facet(seam-.31f*dir,seam+length*dir,.146f,accent,jewel);
                            Facet(seam-.21f*tangent,seam+.21f*tangent,.067f,light,jewel);
                            break;
                    }
                }
            }
        }
    }
}
