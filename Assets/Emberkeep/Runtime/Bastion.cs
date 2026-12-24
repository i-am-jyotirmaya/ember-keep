using UnityEngine;
using static UnityEngine.Mathf;

namespace Emberkeep
{
    public sealed partial class Bastion : MonoBehaviour
    {
        public Transform muzzle, shield;
        MaterialPropertyBlock glow;
        Renderer[] parts,metalwork;
        internal Renderer eventHat;
        Renderer cannon;
        Transform tiller;
        static readonly Vector3 Grip=new(.19f,.178f,.468f);
        Vector3? standing;
        float catchLean, crouch, kick;
        internal void AnimateCatch(float t,float side)
        {
            float reach=SmoothStep(0,1,t/.29f)*(1-SmoothStep(0,1,(t-.32f)/.55f));
            crouch=reach;
            catchLean=side*reach;
        }
        public Joint barrel, fox, scarf, tail;
        public Joint[] wheels;
        [Range(0,.4f)] public float kickback=.13f;
        Vector3? breech;

        // Repaint the baked pigments on a private copy when a set changes.
        // The status shader, joint animation and shared prefab stay intact.
        MeshFilter[] outfit;
        Mesh[] original, painted;
        int equipped=-1;
        internal int Outfit => Max(0,equipped);
        MeshFilter[] regalia;
        static readonly int Filigree=Shader.PropertyToID("_Filigree");

        // The side-on prefab only carries the wheels on the near side.
        // Mirror both across the carriage, including their recessed hubs.
        internal void CompleteCarriage()
        {
            if(wheels.Length!=2) return;
            System.Array.Resize(ref wheels,4);
            for(int i=0;i<2;i++)
            {
                var near=wheels[i].bone;
                var far=Instantiate(near,near.parent,false);
                far.name=near.name+" (far)";
                var mirror=new Vector3(1,1,-1);
                far.localPosition=Vector3.Scale(near.localPosition,mirror);
                far.localScale=Vector3.Scale(near.localScale,mirror);
                far.localRotation=Quaternion.identity;
                wheels[i+2]=new Joint{bone=far};
            }
        }

        MeshFilter Mount(Transform bone,string label)
        {
            var socket=new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer));
            socket.transform.SetParent(bone,false);
            socket.layer=bone.gameObject.layer;
            socket.GetComponent<MeshRenderer>().sharedMaterial=barrel.bone.GetComponent<Renderer>().sharedMaterial;
            return socket.GetComponent<MeshFilter>();
        }

        void Dress(int id)
        {
            // Separate fittings follow the exact pose of their host joint,
            // including wheel roll, cannon recoil, shield lift and the scoop.
            if(regalia==null)
            {
                regalia=new MeshFilter[3+wheels.Length];
                regalia[0]=Mount(fox.bone,"Pip");
                regalia[1]=Mount(barrel.bone,"Mortar");
                regalia[2]=Mount(shield,"Ward");
                for(int i=0;i<wheels.Length;i++) regalia[i+3]=Mount(wheels[i].bone,"Wheel");
                // Keep the base costume parts separate from the metalwork.
                metalwork=System.Array.ConvertAll(regalia,item=>item.GetComponent<Renderer>());
                parts=new Renderer[outfit.Length];
                for(int i=0;i<outfit.Length;i++) parts[i]=outfit[i].GetComponent<Renderer>();
            }
            void Fit(int slot,Mesh mesh)
            {
                regalia[slot].sharedMesh=mesh;
                regalia[slot].gameObject.SetActive(mesh!=null);
            }
            string path=$"Emberkeep/Outfits/{id}_";
            Fit(0,Resources.Load<Mesh>(path+"Pip"));
            Fit(1,Resources.Load<Mesh>(path+"Mortar"));
            Fit(2,id==0?null:Resources.Load<Mesh>(path+"Ward"));
            var wheel=id==0?null:Resources.Load<Mesh>(path+"Wheel");
            for(int i=3;i<regalia.Length;i++) Fit(i,wheel);
        }
        internal void SetSkin(int id)
        {
            if(equipped==id) return;
            equipped=id;
            if(outfit==null)
            {
                tiller=fox.bone.parent.Find("Tiller");
                if(tiller==null)
                {
                    var lever=Mount(fox.bone.parent,"Tiller");
                    lever.sharedMesh=Resources.Load<Mesh>("Emberkeep/Tiller");
                    tiller=lever.transform;
                    tiller.localPosition=new Vector3(-.044f,.371f,-.326f);
                }
                outfit=fox.bone.parent.GetComponentsInChildren<MeshFilter>(true);
                original=new Mesh[outfit.Length];
                painted=new Mesh[outfit.Length];
                for(int i=0;i<outfit.Length;i++) original[i]=outfit[i].sharedMesh;
            }
            Dress(id);
            var palette=ProgressBook.Skins[id];
            Color fur=Inlay.C(palette.fur),trim=Inlay.C(palette.trim);
            Color barrelColor=Inlay.C(palette.barrel),ribbon=Inlay.C(palette.scarf);
            for(int i=0;i<outfit.Length;i++)
            {
                var source=original[i];
                var item=outfit[i];
                if(id==0) { item.sharedMesh=source; continue; }
                if(!source || !source.isReadable) continue;
                if(!painted[i]) painted[i]=Instantiate(source);
                var colors=source.colors32;
                bool animal=item.transform==fox.bone || item.transform==tail.bone;
                bool cloth=item.transform==scarf.bone;
                for(int j=0;j<colors.Length;j++)
                {
                    var c=colors[j];
                    Color dye;
                    // Preserve the muzzle, eyes, dark outlines and fur shading.
                    if((cloth && c.b>c.r) || (c.g>c.r+50 && c.b>c.r+50))
                        dye=ribbon*(Max(c.g,c.b)/204f);
                    else if(c.r>c.g+22 && c.g>c.b+12 && c.r>78)
                        dye=animal && c.g<c.r*.65f?fur*(c.r/242f):trim*(c.r/246f);
                    else if(c.b>c.r+24 && c.b>85)
                        dye=barrelColor*(c.b/123f);
                    else continue;
                    dye.a=c.a/255f;
                    colors[j]=dye;
                }
                painted[i].colors32=colors;
                item.sharedMesh=painted[i];
            }
        }

        void OnDestroy()
        {
            if(painted==null) return;
            foreach(var mesh in painted) if(mesh) Destroy(mesh);
        }

        internal void Defend(float guard,float since,Conditions affected,Element loaded)
        {
            standing??=fox.bone.localPosition;
            float lift=guard>0 ? SmoothStep(.32f,1,since/.077f) : 1-SmoothStep(0,1,(since-.37f)/.16f);
            fox.bone.localPosition=standing.Value+bodyShift+new Vector3(-.04f,-.096f,0)*lift+
                new Vector3(.15f*catchLean-.078f*kick,-.14f*crouch-.07f*kick,-.082f*crouch);
            scarf.bone.localPosition=fox.bone.localPosition+fox.bone.localRotation*new Vector3(.258f,.284f,-.018f);
            // The lower pin stays fixed. The grip slides inside the sleeve
            // through recoil and springs forward when Pip releases it.
            if(tiller)
            {
                var hand=tiller.parent.InverseTransformPoint(fox.bone.TransformPoint(Grip));
                var rest=new Vector3(-.016f,.791f,-.408f);
                var shaft=Vector3.Lerp(hand,rest,Max(lift,crouch))-tiller.localPosition;
                tiller.localRotation=Quaternion.FromToRotation(Vector3.up,shaft);
                tiller.localScale=new Vector3(1,shaft.magnitude/.5f,1);
            }
            shield.gameObject.SetActive(lift>0);
            if(lift>0)
            {
                shield.localPosition=new Vector3(-.24f+.55f*lift,.38f+1.015f*lift,-.644f);
                shield.localRotation=Quaternion.Euler(33*lift,-47+28*lift,49-56*lift);
                shield.localScale=Vector3.one*(.64f+.36f*lift);
            }
            parts??=fox.bone.parent.GetComponentsInChildren<Renderer>(true);
            cannon??=barrel.bone.GetComponent<Renderer>();
            glow??=new MaterialPropertyBlock();
            Elements.Overlay(glow,affected);
            DressPose();
            glow.SetFloat(Filigree,0);
            foreach(var piece in parts)
            {
                SetPart(piece,false);
                Elements.Tint(piece,glow,piece==cannon?loaded:Element.Plain,.65f);
            }
            if(metalwork==null) return;
            bool dressed=eventHat && eventHat.gameObject.activeSelf;
            if(metalwork[0].enabled==dressed) metalwork[0].enabled=!dressed;
            if(dressed)
            {
                // PipPose uses part 2 for rigid fittings around the head pivot.
                SetPart(metalwork[0],true);
                Elements.Tint(eventHat,glow,Element.Plain,0);
            }
            glow.SetFloat(Filigree,1);
            foreach(var item in metalwork)
            {
                if(!item.gameObject.activeInHierarchy) continue;
                SetPart(item,true);
                Elements.Tint(item,glow,Element.Plain,0);
            }
        }

        internal bool FacingLeft { get; private set; }

        internal void FaceLeft(bool left)
        {
            if(left==FacingLeft) return;
            var scale=transform.localScale;
            scale.x=-scale.x;
            transform.localScale=scale;
            FacingLeft=left;
        }

        internal void Aim(Vector3 direction,float recoil)
        {
            // InverseTransformVector includes the mirrored carriage scale.
            var local=barrel.bone.parent.InverseTransformVector(direction);
            var angles=Quaternion.LookRotation(local).eulerAngles;
            barrel.Rotate(angles.x-4.5f*recoil,angles.y,angles.z);
            barrel.bone.localPosition=breech.Value-barrel.bone.localRotation*Vector3.forward*(recoil*kickback*2.15f);
        }

        public void Pose(float time, float x, float recoil, float turn)
        {
            breech ??= barrel.bone.localPosition;
            kick=recoil;
            barrel.Rotate(-60+6*recoil,turn,0);
            barrel.bone.localPosition=breech.Value-barrel.bone.localRotation*Vector3.forward*(recoil*kickback*2.15f);
            Perform(time,turn);
            foreach(var w in wheels) w.Rotate(0,0,(FacingLeft?x:-x)*1.8f);
        }
    }
}
