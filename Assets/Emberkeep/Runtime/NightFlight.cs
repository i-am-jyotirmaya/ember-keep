using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Emberkeep
{
    // One small silhouette mesh, in the plane between the sky and the dragons.
    // The two flocks overtake each other. Each wrist leads its wingtip in a beat.
    internal sealed class NightFlight
    {
        const int Count=11, Half=16;
        readonly Vector3[] points=new Vector3[Count*Half*2];
        readonly Mesh mesh;
        readonly GameObject silhouettes;
        float lastTime=-1, lastAspect;

        internal NightFlight(Transform sky,Material surface)
        {
            silhouettes=new GameObject("Bats above the valley",typeof(MeshFilter),typeof(MeshRenderer));
            silhouettes.layer=sky.gameObject.layer;
            silhouettes.transform.SetParent(sky,false);
            silhouettes.transform.localPosition=Vector3.back;
            var colors=new Color32[points.Length];
            var normals=new Vector3[points.Length];
            // Each wing fans out from a shoulder. The three scalloped edges
            // meet at the fingers, with a separate pointed ear by the root.
            int[] half={0,1,2, 0,2,3, 0,3,4, 0,4,5, 0,5,6, 0,6,7, 6,7,8,
                6,8,9, 6,9,10, 0,6,10, 0,10,11, 0,11,12, 0,12,13, 0,13,14, 0,14,15};
            var triangles=new int[half.Length*Count*2];
            for(int k=0;k<Count*2;k++)
            {
                var dye=Inlay.C(k/2<6?0x140e25:0x291638,0);
                for(int i=0;i<Half;i++)
                {
                    colors[k*Half+i]=dye;
                    normals[k*Half+i]=Vector3.back;
                }
                for(int i=0;i<half.Length;i++) triangles[k*half.Length+i]=k*Half+half[i];
            }
            mesh=new Mesh{name="Night flight"};
            mesh.MarkDynamic();
            mesh.vertices=points;
            mesh.normals=normals;
            mesh.colors32=colors;
            mesh.SetTriangles(triangles,0,false);
            mesh.bounds=new Bounds(Vector3.zero,new Vector3(1.4f,1.2f,.1f));
            silhouettes.GetComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=silhouettes.GetComponent<Renderer>();
            renderer.sharedMaterial=surface;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            var paint=new MaterialPropertyBlock();
            paint.SetFloat("_Finish",5);
            renderer.SetPropertyBlock(paint);
        }

        internal void Draw(float time,float aspect)
        {
            if(lastTime==time && lastAspect==aspect) return;
            lastTime=time;
            lastAspect=aspect;
            for(int b=0;b<Count;b++)
            {
                bool near=b<6;
                float phase=b*6.249f+b*b*.614f;
                float lane=Repeat(b*.074f+time*(near?.066f:.049f)+.076f+.019f*Sin(phase),1);
                float x=(lane-.5f)*(near?1.18f:-1.18f);
                float y=.206f+.084f*Sin(phase*1.3f)+.063f*Sin(time*1.53f+phase+x*8)+.023f*Cos(time*2.65f+phase);
                float scale=(near?.023f:.014f)*(1+.28f*Sin(phase+.65f*time));
                float roll=.41f*Cos(time*1.53f+phase+x*8)*(near?1:-1);
                float sin=Sin(roll),cos=Cos(roll);
                float beat=phase*3+time*(12.5f+2.25f*Cos(phase));
                float flex=.44f*Sin(beat),tip=.65f*Sin(beat-.67f);
                y+=.004f*Sin(beat);
                int j=b*2*Half;
                for(int side=-1;side<=1;side+=2)
                {
                    void V(float u,float v)
                    {
                        u*=side;
                        points[j++]=new Vector3(x+scale*(u*cos-v*sin)/aspect,y+scale*(v*cos+u*sin),0);
                    }
                    V(0,0); V(0,.17f); V(.06f,.18f); V(.145f,.31f);
                    V(.12f,.04f); V(.24f,.13f+flex*.48f);
                    V(.51f,.30f+flex); V(.76f,.34f+tip*.73f); V(1,.34f+tip);
                    V(.83f,.14f+tip*.81f); V(.79f,-.10f+tip*.74f);
                    V(.63f,-.032f+flex); V(.51f,-.212f+flex*.84f);
                    V(.33f,-.142f+flex*.48f); V(.166f,-.292f+flex*.21f); V(0,-.41f);
                }
            }
            mesh.SetVertices(points,0,points.Length,MeshUpdateFlags.DontRecalculateBounds);
        }

        internal void Dispose()
        {
            if(silhouettes) silhouettes.SetActive(false);
            Object.Destroy(silhouettes);
            Object.Destroy(mesh);
        }
    }
}
