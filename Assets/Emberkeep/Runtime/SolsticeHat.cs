using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Emberkeep
{
    internal static class SolsticeHat
    {
        internal static Mesh Tailor(int side)
        {
            var vertices=new List<Vector3>(2200);
            var ink=new List<Color32>(2200);
            var faces=new List<int>(13000);
            void Point(Vector3 p,Color dye,float shade)
            {
                p.x*=side;
                vertices.Add(p);
                ink.Add(new Color(dye.r*shade,dye.g*shade,dye.b*shade,dye.a));
            }
            void Strip(int bottom,int top,int count)
            {
                for(int i=0;i<count;i++)
                {
                    int j=(i+side+count)%count;
                    faces.Add(bottom+i); faces.Add(top+i); faces.Add(bottom+j);
                    faces.Add(bottom+j); faces.Add(top+i); faces.Add(top+j);
                }
            }
            void Close(int ring,int count,Vector3 pole,Color color,int normal)
            {
                int tip=vertices.Count;
                Point(pole,color,1);
                for(int i=0;i<count;i++)
                {
                    faces.Add(ring+i); faces.Add(tip); faces.Add(ring+(i+side*normal+count)%count);
                }
            }

            // A stack of increasingly tilted seams folds the cap over one
            // horn. The last few sections fall forward in front of the horn.
            var scarlet=new Color32(241,29,51,235);
            var fleece=new Color32(255,249,235,202);
            var gilt=new Color32(255,181,55,230);
            const int around=48;
            void Seam(float x,float y,float z,float r,float tilt,float shade,bool piping=false)
            {
                int start=vertices.Count;
                var axis=new Vector3(Cos(tilt*Deg2Rad),-Sin(tilt*Deg2Rad),0);
                for(int i=0;i<around;i++)
                {
                    float a=2*PI*i/around;
                    float pleat=.57f*Sin(6*a+3*y)+.43f*Sin(9*a-y);
                    float gather=1+.042f*pleat;
                    var p=new Vector3(x,y+.14f*r*Sin(a),z);
                    p+=(axis*Cos(a)+Vector3.forward*(.83f*Sin(a)))*r*gather;
                    Point(p,piping?gilt:scarlet,shade*(1+.09f*pleat));
                }
                if(start>0) Strip(start-around,start,around);
            }
            Seam(0,    -.09f, 0,    .66f,  0,.44f);
            Seam(0,     .13f, 0,    .76f,  0,.66f);
            // Stitch the braid into the velvet so it follows every pleat.
            Seam(0,    .175f, 0,    .78f,  0,.65f);
            Seam(0,     .18f, 0,    .79f,  0,.82f,true);
            Seam(0,     .19f, 0,    .80f,  0,1,true);
            Seam(0,    .212f, 0,    .80f,  0,1,true);
            Seam(0,    .219f, 0,    .79f,  0,.87f,true);
            Seam(0,     .23f, 0,    .78f,  0,.92f);
            Seam(-.02f, .32f, 0,    .74f,  1,.98f);
            Seam(0,     .38f, 0,    .70f, -2,.80f);
            Seam(.01f,  .42f,-.01f, .71f, -4,.97f);
            Seam(.02f,  .52f,-.02f, .66f, -4,1);
            Seam(.06f,  .68f,-.03f, .57f, -1,1);
            Seam(.13f,  .83f,-.04f, .48f,  7,.98f);
            Seam(.23f,  .94f,-.06f, .40f, 21,.96f);
            Seam(.36f, 1.01f,-.09f, .33f, 43,.94f);
            Seam(.51f, 1.04f,-.13f, .27f, 68,.91f);
            Seam(.66f, 1.02f,-.19f, .21f, 94,.95f);
            Seam(.78f,  .95f,-.27f, .16f,118,.98f);
            Seam(.86f,  .85f,-.34f, .12f,140,.89f);
            Seam(.92f,  .66f,-.47f, .06f,160,.71f);
            Close(0,around,new Vector3(0,-.20f,0),new Color32(113,14,37,235),-1);

            // A rolled, scalloped fleece cuff.
            const int loops=12,steps=64;
            int first=vertices.Count;
            for(int k=0;k<loops;k++)
            {
                float t=2*PI*k/loops;
                for(int i=0;i<steps;i++)
                {
                    float a=2*PI*i/steps;
                    float nap=.60f*Sin(17*a+t)+.4f*Sin(11*a-2*t);
                    float arc=.739f+.148f*(1+.083f*nap)*Cos(t);
                    float y=.11f*Sin(a)+.013f*Sin(3*a)+.171f*(1+.08f*nap)*Sin(t);
                    Point(new Vector3(arc*Cos(a),y,.83f*arc*Sin(a)),fleece,.93f+.07f*nap+.095f*Sin(t));
                }
                Strip(first+k*steps,first+(k+1)%loops*steps,steps);
            }

            // Uneven pinches of fibre break up the silhouette of the pom.
            const int petals=24;
            var center=new Vector3(.94f,.58f,-.51f);
            int poleRing=vertices.Count;
            for(int k=1;k<14;k++)
            {
                int start=vertices.Count;
                float lat=PI*(k/14f-.5f);
                for(int i=0;i<petals;i++)
                {
                    float a=2*PI*i/petals;
                    float tuft=.56f*Sin(7*a+6*lat)+.44f*Cos(5*a-8*lat);
                    var n=new Vector3(Cos(a)*Cos(lat),Sin(lat),Sin(a)*Cos(lat));
                    Point(center+n*(.226f+.023f*tuft),fleece,.94f+.08f*tuft);
                }
                if(k>1) Strip(start-petals,start,petals);
            }
            Close(vertices.Count-petals,petals,center+Vector3.up*.226f,fleece,1);
            Close(poleRing,petals,center-Vector3.up*.226f,fleece,-1);
            var mesh=new Mesh{name="Scarlet velvet and lambswool"};
            mesh.SetVertices(vertices);
            mesh.SetColors(ink);
            mesh.SetTriangles(faces,0);
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
