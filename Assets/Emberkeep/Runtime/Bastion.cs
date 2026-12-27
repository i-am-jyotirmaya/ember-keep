using System.Collections.Generic;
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
        Transform tiller,portLever;
        static readonly Vector3 PortGrip=new(-.404f,.166f,.047f);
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
        public bool seated;
        [Range(0,.4f)] public float kickback=.13f;
        Vector3? breech;

        // Repaint the baked pigments on a private copy when a set changes.
        // The status shader, joint animation and shared prefab stay intact.
        MeshFilter[] outfit;
        Mesh[] original, painted;
        int equipped=-1;
        internal int Outfit => Max(0,equipped);
        MeshFilter[] regalia;
        MeshFilter chassis, tube;
        MeshFilter[] rollers;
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
                regalia=new MeshFilter[seated ? 3 : 3+wheels.Length];
                regalia[0]=Mount(fox.bone,seated?"Headwear":"Pip");
                regalia[1]=seated ? Mount(fox.bone,"Suit") : Mount(barrel.bone,"Mortar");
                regalia[2]=Mount(shield,"Ward");
                if(!seated)
                    for(int i=0;i<wheels.Length;i++) regalia[i+3]=Mount(wheels[i].bone,"Wheel");
                // Keep the base costume parts separate from the metalwork.
                var fittings=new List<MeshFilter>(regalia);
                if(seated)
                {
                    fittings.Add(chassis);
                    fittings.Add(tube);
                    fittings.AddRange(rollers);
                }
                metalwork=fittings.ConvertAll(item=>item.GetComponent<Renderer>()).ToArray();
                parts=System.Array.ConvertAll(outfit,item=>item.GetComponent<Renderer>());
            }
            void Fit(int slot,Mesh mesh)
            {
                regalia[slot].sharedMesh=mesh;
                regalia[slot].gameObject.SetActive(mesh!=null);
            }
            string path=$"Emberkeep/Outfits/{id}_";
            Fit(2,id==0?null:Resources.Load<Mesh>(path+"Ward"));
            if(seated)
            {
                // Replace the whole coach. Keep the axle transforms, the barrel
                // joint and the muzzle socket that drive gameplay and recoil.
                path=$"Emberkeep/Outfits/V2/{id}_";
                Fit(0,Resources.Load<Mesh>(path+"Hat"));
                Fit(1,Resources.Load<Mesh>(path+"Suit"));
                chassis.sharedMesh=Resources.Load<Mesh>(path+"Carriage");
                tube.sharedMesh=Resources.Load<Mesh>(path+"Mortar");
                var rim=Resources.Load<Mesh>(path+"Wheel");
                foreach(var roller in rollers) roller.sharedMesh=rim;
                return;
            }
            Fit(0,Resources.Load<Mesh>(path+"Pip"));
            Fit(1,Resources.Load<Mesh>(path+"Mortar"));
            var wheel=id==0?null:Resources.Load<Mesh>(path+"Wheel");
            for(int i=3;i<regalia.Length;i++) Fit(i,wheel);
        }
        internal void SetSkin(int id)
        {
            if(equipped==id) return;
            equipped=id;
            if(outfit==null)
            {
                if(seated) portLever=fox.bone.parent.Find("Port lever");
                tiller=fox.bone.parent.Find("Tiller");
                if(tiller==null)
                {
                    var lever=Mount(fox.bone.parent,"Tiller");
                    lever.sharedMesh=Resources.Load<Mesh>("Emberkeep/Tiller");
                    tiller=lever.transform;
                    tiller.localPosition=new Vector3(-.044f,.371f,-.326f);
                }
                var baseParts=new List<MeshFilter>();
                fox.bone.parent.GetComponentsInChildren(true,baseParts);
                if(seated)
                {
                    chassis=fox.bone.parent.Find("Carriage").GetComponent<MeshFilter>();
                    tube=barrel.bone.GetComponent<MeshFilter>();
                    rollers=System.Array.ConvertAll(wheels,w=>w.bone.GetComponent<MeshFilter>());
                    baseParts.Remove(chassis);
                    baseParts.Remove(tube);
                    foreach(var roller in rollers) baseParts.Remove(roller);
                }
                outfit=baseParts.ToArray();
                original=new Mesh[outfit.Length];
                painted=new Mesh[outfit.Length];
                for(int i=0;i<outfit.Length;i++) original[i]=outfit[i].sharedMesh;
            }
            Dress(id);
            var palette=ProgressBook.Skins[id];
            Color fur=Inlay.C(palette.fur),trim=Inlay.C(palette.trim);
            Color barrelColor=Inlay.C(palette.barrel),ribbon=Inlay.C(palette.scarf);
            Color sleeve=Color.Lerp(barrelColor,ribbon,.22f);
            var masks=seated && id!=0?new List<Vector4>():null;
            for(int i=0;i<outfit.Length;i++)
            {
                var source=original[i];
                var item=outfit[i];
                if(seated && item.transform==scarf.bone)
                {
                    item.sharedMesh=Resources.Load<Mesh>($"Emberkeep/Outfits/V2/{id}_Silk");
                    continue;
                }
                if(id==0) { item.sharedMesh=source; continue; }
                if(!source || !source.isReadable) continue;
                bool animal=item.transform==fox.bone || item.transform==tail.bone;
                bool cloth=item.transform==scarf.bone;
                // V2 keeps dyed areas independent of pigment and baked shadows.
                // Protect the cream patches, eye highlights, lips and gloves.
                bool mapped=seated && animal;
                if(mapped) source.GetUVs(1,masks);
                if(!painted[i])
                {
                    painted[i]=Instantiate(source);
                    if(seated && item.transform==fox.bone) RemoveFlightSuit(painted[i],masks);
                }
                var colors=source.colors32;
                for(int j=0;j<colors.Length;j++)
                {
                    var c=colors[j];
                    Color dye;
                    if(mapped)
                    {
                        float mask=masks[j].z;
                        if(mask>=1 && mask<2) dye=Color.Lerp(fur*(c.r/242f),c,mask-1);
                        else if(mask==3) dye=trim*(c.r/246f);
                        else if(mask==4) dye=ribbon*(Max(c.g,c.b)/204f);
                        else if(mask==5) dye=Color.Lerp(c,barrelColor*(c.r/141f),.74f);
                        else if(mask==6) dye=Color.Lerp(c,sleeve*(c.r/128f),.83f);
                        else continue;
                    }
                    else if((cloth && c.b>c.r) || (c.g>c.r+50 && c.b>c.r+50))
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

        // The export tags whole objects. Keep the vertex order and both
        // animation channels intact on the reusable, privately dyed copy.
        static void RemoveFlightSuit(Mesh mesh,List<Vector4> masks)
        {
            var indices=mesh.triangles;
            int count=0;
            for(int i=0;i<indices.Length;i+=3)
            {
                if(masks[indices[i]].z<0) continue;
                indices[count++]=indices[i];
                indices[count++]=indices[i+1];
                indices[count++]=indices[i+2];
            }
            mesh.SetTriangles(indices,0,count,0,false);
        }

        void OnDestroy()
        {
            if(painted==null) return;
            foreach(var mesh in painted) if(mesh) Destroy(mesh);
        }

        internal void Defend(float guard,float poseAge,Conditions affected,Element loaded)
        {
            standing??=fox.bone.localPosition;
            float lift=guard>0 ? SmoothStep(.32f,1,poseAge/.077f) : 1-SmoothStep(0,1,poseAge/.16f);
            fox.bone.localPosition=standing.Value+bodyShift+new Vector3(-.04f,-.096f,0)*lift+
                new Vector3(.15f*catchLean-.078f*kick,-.14f*crouch-.07f*kick,-.082f*crouch);
            scarf.bone.localPosition=fox.bone.localPosition+fox.bone.localRotation*new Vector3(.258f,.284f,-.018f);
            // The lower pin stays fixed. The grip slides inside the sleeve
            // through recoil and springs forward when Pip releases it.
            void Steer(Transform lever,Vector3 grip,Vector3 rest)
            {
                if(!lever) return;
                var hand=lever.parent.InverseTransformPoint(fox.bone.TransformPoint(grip));
                var shaft=Vector3.Lerp(hand,rest,Max(lift,crouch))-lever.localPosition;
                lever.localRotation=Quaternion.FromToRotation(Vector3.up,shaft);
                lever.localScale=new Vector3(1,shaft.magnitude/.5f,1);
            }
            Steer(tiller,Grip,new Vector3(-.016f,.791f,-.408f));
            Steer(portLever,PortGrip,new Vector3(-.105f,.865f,.298f));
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
                Elements.Tint(item,glow,item==cannon?loaded:Element.Plain,item==cannon?.65f:0);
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
