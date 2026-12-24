using UnityEngine;
using static UnityEngine.Mathf;

namespace Emberkeep
{
    // Reuse one articulated net for the whole run. Coordinates are on the
    // same perspective plane as the close side of the cannon carriage.
    internal sealed class HarvestRig
    {
        readonly Transform rig, hoop, pole;
        public Vector3 Hand { get; private set; }
        public Vector3 Center { get; private set; }
        public float Size { get; private set; }

        public HarvestRig(Transform parent,Material metal)
        {
            rig=new GameObject("Harvest net").transform;
            rig.SetParent(parent,false);
            Transform Part(string name,Material mat)
            {
                var obj=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
                obj.transform.SetParent(rig,false);
                obj.GetComponent<MeshFilter>().sharedMesh=Resources.Load<Mesh>("Emberkeep/"+name);
                obj.GetComponent<MeshRenderer>().sharedMaterial=mat;
                return obj.transform;
            }
            hoop=Part("Net hoop",metal);
            pole=Part("Net shaft",metal);
            Hide();
        }

        public void Hide() => rig.gameObject.SetActive(false);

        static void Stretch(Transform part,Vector3 from,Vector3 to,float thickness)
        {
            var delta=to-from;
            part.localPosition=from;
            part.localRotation=Quaternion.Euler(0,0,Atan2(-delta.x,delta.y)*Rad2Deg);
            part.localScale=new Vector3(thickness,delta.magnitude,thickness);
        }

        public void Sweep(Siege game,Vector3 shoulder,Vector3 target,float scale)
        {
            rig.gameObject.SetActive(true);
            float t=game.PickupPhase;
            float cast=SmoothStep(0,1,t/.27f);
            float lift=SmoothStep(0,1,(t-.29f)/.32f);
            float fold=SmoothStep(0,1,(t-.60f)/.24f);
            float side=game.ReachSide;
            float open=SmoothStep(0,1,t/.12f)*(1-fold);
            Size=scale*open;
            var stowed=shoulder+new Vector3(.34f*side,.18f,0)*scale;
            var high=shoulder+new Vector3(1.34f*side,.49f,0)*scale;
            var scoop=Vector3.Lerp(stowed,target,cast);
            scoop.y+=Sin(PI*cast)*.36f*scale;
            Center=Vector3.Lerp(Vector3.Lerp(scoop,high,lift),stowed,fold);
            hoop.localPosition=Center;
            hoop.localRotation=Quaternion.Euler(19-32*lift,side*(26-38*cast+22*lift),-side*(23+67*lift));
            hoop.localScale=Vector3.one*Size;
            var reach=(Center-shoulder).normalized;
            Hand=shoulder+reach*Min(.42f*Size,Vector3.Distance(shoulder,Center)*.35f);
            Stretch(pole,Hand-.09f*Size*reach,Center-reach*.385f*Size,Size);
        }
    }
}
