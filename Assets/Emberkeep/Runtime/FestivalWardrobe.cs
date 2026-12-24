using UnityEngine;
using UnityEngine.Rendering;

namespace Emberkeep
{
    // One hat per rig type. Pip and the flock animate in their vertex shaders,
    // while the dragons have articulated skulls. Bake the two different seats
    // once per event so they use the same head motion as the underlying mesh.
    internal sealed class FestivalWardrobe
    {
        readonly MeshFilter[] crowns;
        readonly MaterialPropertyBlock fabric=new();
        readonly MaterialPropertyBlock birds=new();
        readonly Material cloth;
        Mesh crown,reverse,bonnet,chick;
        MeshFilter pip;
        MeshFilter[] flock;
        Renderer[] chickCloth;
        Occasion theme;
        static readonly int Finish=Shader.PropertyToID("_Finish");

        // Extra room between Pip's hat, basket, and incoming breath warning
        // in the same 900-unit plane as the rest of the battle HUD.
        internal static float Headroom(Occasion theme) => theme switch
        {
            Occasion.Halloween=>46,
            Occasion.Christmas=>30,
            _=>0
        };

        internal FestivalWardrobe(Bastion keeper,int species)
        {
            cloth=keeper.fox.bone.GetComponent<Renderer>().sharedMaterial;
            crowns=new MeshFilter[species];
            fabric.SetFloat(Finish,4);
            birds.SetFloat(Finish,4);
        }

        MeshFilter Attach(Transform joint)
        {
            var hat=new GameObject("Festival hat",typeof(MeshFilter),typeof(MeshRenderer));
            hat.layer=joint.gameObject.layer;
            hat.transform.SetParent(joint,false);
            var surface=hat.GetComponent<Renderer>();
            surface.sharedMaterial=cloth;
            surface.shadowCastingMode=ShadowCastingMode.Off;
            surface.SetPropertyBlock(fabric);
            return hat.GetComponent<MeshFilter>();
        }

        static Mesh Fit(Mesh source,Vector3 seat,float yaw,float size,bool hen)
        {
            var mesh=Object.Instantiate(source);
            var points=mesh.vertices;
            var normals=mesh.normals;
            var rotation=Quaternion.Euler(0,yaw,0);
            for(int i=0;i<points.Length;i++)
            {
                points[i]=seat+rotation*(points[i]*size);
                normals[i]=rotation*normals[i];
            }
            mesh.vertices=points;
            mesh.normals=normals;
            if(hen)
            {
                // HenMotion reads the neck weight from UV0.y.
                var uv=new Vector2[points.Length];
                System.Array.Fill(uv,Vector2.up);
                mesh.uv=uv;
            }
            mesh.RecalculateBounds();
            mesh.bounds=new Bounds(mesh.bounds.center,mesh.bounds.size+Vector3.one);
            mesh.UploadMeshData(true);
            return mesh;
        }

        internal void Set(Occasion next)
        {
            if(theme==next) return;
            Dispose();
            theme=next;
            crown=theme switch
            {
                Occasion.Christmas=>SolsticeHat.Tailor(1),
                Occasion.Spring=>FestivalHats.Wreath(),
                Occasion.Halloween=>FestivalHats.Witch(),
                _=>null
            };
            if(crown)
            {
                bool santa=theme==Occasion.Christmas, flowers=theme==Occasion.Spring;
                bonnet=Fit(crown,new Vector3(0,flowers?.90f:.944f,.026f),180,santa?.42f:.49f,false);
                chick=Fit(crown,new Vector3(.107f,flowers?.542f:.555f,0),-90,santa?.185f:.215f,true);
                crown.UploadMeshData(true);
                if(santa)
                {
                    reverse=SolsticeHat.Tailor(-1);
                    reverse.UploadMeshData(true);
                }
            }
            foreach(var cap in crowns) if(cap) cap.gameObject.SetActive(false);
            if(pip) pip.sharedMesh=bonnet;
            if(flock!=null) foreach(var hat in flock) hat.sharedMesh=chick;
        }

        internal void DressPip(Bastion keeper)
        {
            // Wait until skin setup has captured the original outfit renderers.
            if(!pip && bonnet)
            {
                pip=Attach(keeper.fox.bone);
                pip.sharedMesh=bonnet;
                keeper.eventHat=pip.GetComponent<Renderer>();
            }
            if(pip && pip.gameObject.activeSelf!=(bool)bonnet)
                pip.gameObject.SetActive(bonnet);
        }

        internal void Flock(Transform[] hens,Transform caught)
        {
            if(flock!=null || !chick) return;
            flock=new MeshFilter[hens.Length+1];
            chickCloth=new Renderer[flock.Length];
            for(int i=0;i<flock.Length;i++)
            {
                var hat=Attach(i<hens.Length?hens[i]:caught);
                hat.sharedMesh=chick;
                flock[i]=hat;
                chickCloth[i]=hat.GetComponent<Renderer>();
            }
        }

        internal void Hen(int index,Vector4 pose,Vector4 step)
        {
            if(!chick) return;
            birds.SetVector("_HenPose",pose);
            birds.SetVector("_HenStep",step);
            chickCloth[index].SetPropertyBlock(birds);
        }

        internal void Dragon(Drake drake,bool show)
        {
            if(!crown) return;
            int index=(int)drake.species;
            var hat=crowns[index];
            if(!show) { if(hat && hat.gameObject.activeSelf) hat.gameObject.SetActive(false); return; }
            if(!hat) hat=crowns[index]=Attach(drake.head.bone);
            if(hat.gameObject.activeSelf && hat.sharedMesh) return;
            var (height,depth,size,side)=drake.species switch
            {
                Species.Cinder  => (.68f,-.39f,1.04f, 1),
                Species.Glacia  => (.67f,-.32f,1.03f,-1),
                Species.Vesper  => (.70f,-.48f, .94f, 1),
                Species.Bramble when drake.botanicalV2 => (.90f,-.29f,.77f,-1),
                Species.Bramble => (.68f,-.40f,1.10f,-1),
                _               => (.84f,-.52f,1.12f, 1)
            };
            hat.transform.localPosition=new Vector3(0,height+(theme==Occasion.Spring?-.06f:0),depth);
            hat.transform.localScale=Vector3.one*size;
            hat.transform.localRotation=Quaternion.Euler(0,0,-4*side);
            hat.sharedMesh=reverse && side<0?reverse:crown;
            hat.gameObject.SetActive(true);
        }

        internal void Dispose()
        {
            if(crown) Object.Destroy(crown);
            if(reverse) Object.Destroy(reverse);
            if(bonnet) Object.Destroy(bonnet);
            if(chick) Object.Destroy(chick);
            crown=reverse=bonnet=chick=null;
        }
    }
}
