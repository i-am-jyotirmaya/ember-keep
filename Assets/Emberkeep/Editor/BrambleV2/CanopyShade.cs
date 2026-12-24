using UnityEngine;
using static UnityEngine.Mathf;

namespace Emberkeep.Editor
{
    // Bake light caught between scales into vertex alpha. Use a local volume
    // per joint so a closing wing can't bake shadows across the face.
    internal static class CanopyShade
    {
        public static void Bake(Mesh mesh)
        {
            var box=mesh.bounds;
            float scale=Clamp(220/box.size.magnitude,37,88);
            var step=box.size*scale;
            int nx=CeilToInt(step.x)+5, ny=CeilToInt(step.y)+5, nz=CeilToInt(step.z)+5;
            int plane=nx*ny;
            var surface=new bool[plane*nz];
            var vertices=mesh.vertices;
            var colors=mesh.colors32;
            var indices=mesh.triangles;
            for(int i=0;i<vertices.Length;i++)
                vertices[i]=(vertices[i]-box.min)*scale+2*Vector3.one;
            // Conservatively mark the surface even across large wing membranes.
            for(int i=0;i<indices.Length;i+=3)
            {
                var a=vertices[indices[i]];
                var ab=vertices[indices[i+1]]-a;
                var ac=vertices[indices[i+2]]-a;
                int rows=1+(int)(1.25f*Max(ab.magnitude,ac.magnitude));
                for(int j=0;j<=rows;j++)
                {
                    var p=a+ab*(j/(float)rows);
                    for(int k=0;k<=rows-j;k++)
                    {
                        var q=p+ac*(k/(float)rows);
                        surface[(int)q.x+nx*(int)q.y+plane*(int)q.z]=true;
                    }
                }
            }
            var directions=new Vector3[34];
            for(int i=0;i<directions.Length;i++)
            {
                float y=(i+.5f)*2/directions.Length-1;
                var h=Sqrt(1-y*y);
                directions[i]=new Vector3(h*Cos(i*2.4f),y,h*Sin(i*2.4f));
            }
            float reach=.39f*scale;
            System.Threading.Tasks.Parallel.For(0,vertices.Length,i=>
            {
                var p=vertices[i];
                float occlusion=0;
                foreach(var d in directions)
                {
                    // Trace over both sides of thin leaves. The blocked half
                    // of a solid trunk supplies a neutral baseline.
                    float weight=1+.56f*d.y-.22f*d.z;
                    for(float t=1.87f;t<reach;t+=1.16f)
                    {
                        int x=(int)(p.x+d.x*t), y=(int)(p.y+d.y*t), z=(int)(p.z+d.z*t);
                        if((uint)x>=nx || (uint)y>=ny || (uint)z>=nz) break;
                        if(!surface[x+nx*y+plane*z]) continue;
                        occlusion+=weight*(1-.67f*t/reach);
                        break;
                    }
                }
                var c=colors[i];
                c.a=(byte)(255*Clamp01(1.11f-occlusion/directions.Length));
                colors[i]=c;
            });
            mesh.colors32=colors;
        }
    }
}
