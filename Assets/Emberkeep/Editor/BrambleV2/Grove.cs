using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Emberkeep.Editor
{
    // Construction tools for Bramble. All tessellation happens in the editor.
    internal sealed class Grove
    {
        readonly List<Vector3> positions=new();
        readonly List<Vector2> surface=new();
        readonly List<Color32> colors=new();
        readonly List<int> triangles=new();

        internal static Vector3 V(float x,float y,float z)=>new(x,y,z);
        internal static Color C(int rgb)=>Inlay.C(rgb);
        public int Point(Vector3 p,Color c,Vector2 uv=default)
        {
            positions.Add(p);
            colors.Add(c);
            surface.Add(uv);
            return positions.Count-1;
        }
        public void Tri(int a,int b,int c)
        {
            triangles.Add(a); triangles.Add(b); triangles.Add(c);
        }
        public void Quad(int a,int b,int c,int d)
        {
            Tri(a,b,c); Tri(a,c,d);
        }

        public Mesh Finish(string name)
        {
            var mesh=new Mesh { name=name };
            if(positions.Count>=65535) mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(positions);
            mesh.SetColors(colors);
            mesh.SetUVs(0,surface);
            mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if(name!="Eyes") CanopyShade.Bake(mesh);
            // Allow the wind animation to travel past the rest silhouette.
            var box=mesh.bounds;
            box.Expand(.86f);
            mesh.bounds=box;
            return mesh;
        }

        // Carry the radial frame around the bend to keep the bark grain continuous.
        public void Tube(Vector3[] path,float[] radii,Color baseColor,Color tipColor,int sides=8,float rough=.08f)
        {
            var x=Vector3.zero;
            int start=positions.Count;
            for(int i=0;i<path.Length;i++)
            {
                float t=i/(path.Length-1f);
                var axis=(path[Min(i+1,path.Length-1)]-path[Max(0,i-1)]).normalized;
                x=Vector3.ProjectOnPlane(x,axis);
                if(x.sqrMagnitude<.001f) x=Vector3.Cross(axis,Abs(axis.y)<.87f?Vector3.up:Vector3.right);
                x.Normalize();
                var y=Vector3.Cross(axis,x);
                var c=Color.Lerp(baseColor,tipColor,t);
                for(int j=0;j<sides;j++)
                {
                    float a=2*PI*j/sides;
                    float ridge=rough*(.69f*Cos(5*a+t*2)+.38f*Sin(3*a-3*t));
                    var v=Cos(a)*x+Sin(a)*y;
                    var col=c*(1+ridge*1.45f); col.a=c.a;
                    Point(path[i]+v*Max(.0002f,radii[i])*(1+ridge),col);
                    if(i>0)
                    {
                        int p=start+i*sides, q=(j+1)%sides;
                        Quad(p+j-sides,p+q-sides,p+q,p+j);
                    }
                }
            }
            int end=positions.Count-sides;
            for(int j=1;j<sides-1;j++)
            {
                Tri(start,start+j+1,start+j);
                Tri(end,end+j,end+j+1);
            }
        }

        public void Ball(Vector3 center,Vector3 radii,Color c,int sides=10)
        {
            int steps=Max(3,sides/2), first=positions.Count;
            for(int i=0;i<=steps;i++)
            {
                float h=PI*(i/(float)steps-.5f);
                for(int j=0;j<sides;j++)
                {
                    float a=2*PI*j/sides;
                    Point(center+Vector3.Scale(radii,V(Cos(h)*Cos(a),Sin(h),Cos(h)*Sin(a))),c);
                    if(i==0) continue;
                    int p=first+i*sides,q=(j+1)%sides;
                    if(i>1) Tri(p+j-sides,p+j,p+q-sides);
                    if(i<steps) Tri(p+q-sides,p+j,p+q);
                }
            }
        }

        public void Plate(Vector3 start,Vector3 end,Vector3 normal,float halfWidth,float height,
            Color baseColor,Color tipColor)
        {
            var dir=(end-start).normalized;
            var x=Vector3.Cross(dir,normal).normalized;
            var n=Vector3.Cross(x,dir);
            int first=positions.Count;
            for(int i=0;i<=5;i++)
            {
                float t=i*.2f, arc=Sin(PI*t);
                float w=halfWidth*(.025f+.975f*Pow(Max(0,arc),.68f))*(1.17f-.36f*t);
                var p=Vector3.Lerp(start,end,t);
                for(int j=0;j<6;j++)
                {
                    float u=j switch {0=>-1,1=>-.74f,2=>-.08f,3=>.14f,4=>.76f,_=>1};
                    float ridge=j switch {0 or 5=>-.19f,1=>.41f,2=>1,3=>.85f,_=>.44f};
                    var c=Color.Lerp(baseColor,tipColor,.17f+.77f*t);
                    c*=j switch {0 or 5=>.58f,1=>1.03f,2=>1.21f,3=>1.06f,_=>.92f};
                    c.a=1;
                    int k=Point(p+x*(w*u)+n*height*(.18f*t+arc*ridge),c);
                    if(i>0&&j>0) Quad(k-7,k-6,k,k-1);
                }
            }
            // Fold the underside into the darker bark at either edge.
            for(int i=first;i<first+30;i+=6) Quad(i,i+6,i+11,i+5);
        }

        public void Leaf(Vector3 start,Vector3 end,Vector3 normal,float halfWidth,Color baseColor,Color tipColor,bool veins=true)
        {
            var dir=(end-start).normalized;
            var x=Vector3.Cross(dir,normal).normalized;
            var n=Vector3.Cross(x,dir);
            int steps=veins?8:6, columns=veins?5:3;
            Vector3 At(float t,float u)
            {
                float arc=Max(0,Sin(PI*t));
                float w=(.01f+Pow(arc,.78f))*(1.22f-.49f*t);
                return Vector3.Lerp(start,end,t)+halfWidth*(x*(u*w+.095f*arc)
                    +n*(.58f*arc-.29f*Abs(u)*w+.22f*u*t-.16f*t*t));
            }
            for(int i=0;i<=steps;i++)
            {
                float t=i/(float)steps;
                for(int j=0;j<columns;j++)
                {
                    float u=j*2f/(columns-1)-1;
                    var c=Color.Lerp(baseColor,tipColor,Clamp01(.05f+.83f*t+.16f*Abs(u)));
                    c*=u<0?.86f:u==0?1.14f:1; c.a=1;
                    int k=Point(At(t,u),c);
                    if(i>0&&j>0) Quad(k-columns-1,k-columns,k,k-1);
                }
            }
            if(!veins) return;
            var vein=Color.Lerp(tipColor,C(0xffdc80),.36f);
            for(int i=0;i<=8;i++)
            {
                float t=i/8f;
                var p=At(t,0)+n*.015f*halfWidth;
                var h=x*halfWidth*(.043f-.039f*t);
                Point(p-h,vein);
                int k=Point(p+h,vein);
                if(i>0) Quad(k-3,k-2,k,k-1);
            }
            foreach(int s in new[]{-1,1})
            for(int i=1;i<=3;i++)
            {
                float t=i*.173f;
                for(int j=0;j<3;j++)
                {
                    float u=j*.407f;
                    var p=At(t+u*.27f,s*u)+.023f*n*halfWidth;
                    var h=dir*halfWidth*(.026f-.028f*u);
                    Point(p-h,vein);
                    int k=Point(p+h,vein);
                    if(j>0) Quad(k-3,k-2,k,k-1);
                }
            }
        }

        public void Flower(Vector3 center,Vector3 normal,float radius,Color petals)
        {
            var n=normal.normalized;
            var x=Vector3.Cross(n,Abs(n.y)<.91f?Vector3.up:Vector3.right).normalized;
            var y=Vector3.Cross(n,x);
            for(int i=0;i<5;i++)
            {
                float a=i*PI*.4f+.3f;
                var d=x*Cos(a)+y*Sin(a);
                var side=Vector3.Cross(n,d);
                for(int j=0;j<=4;j++)
                {
                    float t=j*.25f,w=.49f*Sin(2.5f*t);
                    for(int h=-2;h<=2;h++)
                    {
                        float u=h*.5f;
                        float l=t*(1-.09f*Abs(u)+.055f*Sin(PI*Abs(u)));
                        var p=center+radius*(d*l+side*w*u+n*(.35f*t+.14f*u*u-.14f*Sin(PI*t)));
                        var c=Color.Lerp(C(0x911e4e),petals,Sqrt(t));
                        c=Color.Lerp(c,C(0xffebcf),t*(.21f+.21f*Abs(u)));
                        int k=Point(p,c);
                        if(j>0&&h>-2) Quad(k-6,k-5,k,k-1);
                    }
                }
            }
            Ball(center+n*radius*.13f,Vector3.one*radius*.28f,C(0xffb33d),8);
            for(int i=0;i<6;i++)
                Ball(center+radius*(.32f*n+.18f*(x*Cos(i*PI/3)+y*Sin(i*PI/3))),Vector3.one*radius*.073f,C(0xffeb83),5);
        }
    }
}
