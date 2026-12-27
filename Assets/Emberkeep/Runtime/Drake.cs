using UnityEngine;
using static UnityEngine.Mathf;

namespace Emberkeep
{
    // Cache artist edits relative to the original bind pose. Animation is
    // evaluated from that pose, never from the preceding frame.
    [System.Serializable]
    public sealed class Joint
    {
        public Transform bone;
        [SerializeField, HideInInspector] Quaternion rest = Quaternion.identity;
        Quaternion offset;
        bool bound;

        public void Rotate(float x, float y, float z)
        {
            var rotation = Quaternion.Euler(x, y, z);
            if (!Application.isPlaying)
            {
                bone.localRotation = rest = rotation;
                return;
            }
            if (!bound)
            {
                offset = bone.localRotation * Quaternion.Inverse(rest);
                bound = true;
            }
            bone.localRotation = offset * rotation;
        }
    }

    public sealed class Drake : MonoBehaviour
    {
        public Transform mouth, face, belly, eyes;
        [HideInInspector] public bool botanicalV2;
        [HideInInspector] public bool mobileV2;
        public Joint head, jaw, tail;
        public Joint[] wings, hands;
        [Range(1,12)] public float wingSpeed = 5.8f;
        [Range(0,60)] public float wingArc = 29;
        [Tooltip("Hold the glide between downstrokes.")]
        [Range(0,.65f)] public float glide;
        [Range(0,24)] public float tailSweep=8;
        [Header("Egg targets relative to Face, Belly and Jaw")]
        public TargetVolume[] skull;
        public TargetVolume[] torso;
        public TargetVolume chin;
        public Vector3 Chin => jaw.bone.TransformPoint(chin.offset);
        public Vector3 Face => face.position;
        public Vector3 Belly => belly.position;
        Vector3 openEyes, breathRest;
        Renderer[] pieces;
        IslandDrake island;

        internal void SetModel(int region,bool boss=false,bool crowned=true)
        {
            if(region==0 && !boss)
            {
                island?.Clear();
                return;
            }
            // Keep the additional ornaments independent of the mesh bindings.
            if(pieces==null) BindHide();
            island??=new IslandDrake(this);
            island.Apply(region,boss,crowned);
        }

        void OnDestroy() => island?.Clear();
        Matrix4x4[] bind;
        Vector4[] surfaces;
        Vector4 eyeLight;
        MaterialPropertyBlock hit;
        internal Species species;
        internal Element aura;
        internal Conditions condition;
        internal float strength, flinch;
        static readonly int Flash = Shader.PropertyToID("_Flash");
        static readonly int HideSpace = Shader.PropertyToID("_HideSpace");
        static readonly int Anatomy = Shader.PropertyToID("_Anatomy");
        static readonly int Gaze = Shader.PropertyToID("_Gaze");
        static readonly int Iris = Shader.PropertyToID("_Iris");
        static readonly int Flex = Shader.PropertyToID("_Flex");

        internal HitPart TargetAt(Ray aim)
        {
            // The head sits in front of the chest wherever their silhouettes overlap.
            if(TargetVolume.Contains(face,skull,aim)) return HitPart.Head;
            if(chin.Intersects(TargetVolume.ToLocal(jaw.bone,aim))) return HitPart.Jaw;
            return TargetVolume.Contains(belly,torso,aim) ? HitPart.Torso : HitPart.Miss;
        }

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            var matrix=Gizmos.matrix;
            var color=Gizmos.color;
            void DrawVolume(Transform marker,TargetVolume volume,Color tint)
            {
                if(marker==null) return;
                Gizmos.color=tint;
                Gizmos.matrix=marker.localToWorldMatrix *
                    Matrix4x4.TRS(volume.offset,Quaternion.identity,volume.HitRadii);
                Gizmos.DrawWireSphere(Vector3.zero,1);
            }
            if(skull!=null) foreach(var volume in skull) DrawVolume(face,volume,Color.yellow);
            if(torso!=null) foreach(var volume in torso) DrawVolume(belly,volume,Color.cyan);
            DrawVolume(jaw?.bone,chin,Color.yellow);
            Gizmos.matrix=matrix;
            Gizmos.color=color;
        }
#endif

        // Project one continuous hide across the assembled rest pose.
        // Keep its coordinates attached to each joint as the animal moves.
        void BindHide()
        {
            if(mobileV2) breathRest=mouth.localPosition;
            pieces=GetComponentsInChildren<Renderer>(true);
            bind=new Matrix4x4[pieces.Length];
            surfaces=new Vector4[pieces.Length];
            eyeLight=species switch
            {
                Species.Cinder=>new Vector4(.81f,.10f,1,0),
                Species.Glacia=>new Vector4(.03f,.78f,1,0),
                Species.Vesper=>new Vector4(1,.09f,.88f,0),
                Species.Bramble=>new Vector4(.16f,1,.38f,0),
                _=>new Vector4(.12f,.89f,1,0)
            };
            hit=new MaterialPropertyBlock();
            var root=transform.worldToLocalMatrix;
            for(int i=0;i<pieces.Length;i++)
            {
                var part=pieces[i].transform;
                bind[i]=root*part.localToWorldMatrix;
                bool wing=part.IsChildOf(wings[0].bone) || part.IsChildOf(wings[1].bone);
                bool eye=part.IsChildOf(eyes);
                bool crown=!eye && part.IsChildOf(head.bone) && !part.IsChildOf(jaw.bone);
                surfaces[i]=new Vector4(wing?1:0,eye?1:0,crown?1:0,part.IsChildOf(tail.bone)?1:0);
            }
        }

        public void Pose(float time, float yaw, float bank, float charge, float flash,
            Vector3 bearing=default, float focus=0)
        {
            if(pieces==null) BindHide();
            float beat=time*wingSpeed;
            beat+=glide*Cos(beat);
            // The two hunters reach forward before opening their jaws.
            bool reach=species is Species.Cinder or Species.Vesper;
            float lift=species switch
            {
                Species.Glacia=>4, Species.Bramble=>1, Species.Vesper=>-6, _=>-5
            };
            // The mobile sculpts already have an open bite in the neutral pose.
            float gape=mobileV2?2:species switch
            {
                Species.Glacia=>2, Species.Cinder=>11, Species.Bramble=>botanicalV2?1.6f:6, _=>9
            };
            float attention=SmoothStep(0,1,focus);
            float pitch=lift+Sin(beat-.6f)*3, turn=-yaw*(reach?.28f:.12f);
            var iris=Vector4.zero;
            if(focus>0)
            {
                // Snouts point along local -Z. Solve in the banking body's
                // frame so the neck can countersteer without turning the rig.
                var target=head.bone.parent.InverseTransformDirection(bearing.normalized);
                float down=Asin(Clamp(target.y,-1,1))*Rad2Deg;
                float across=Atan2(-target.x,-target.z)*Rad2Deg;
                pitch=Lerp(pitch,Clamp(down,-29,16),attention);
                turn=Lerp(turn,Clamp(across,-46,46),attention);
                // The eyes find the target first and linger as the head relaxes.
                float lead=SmoothStep(0,1,focus*1.8f);
                iris=new Vector4(Clamp(target.x*1.8f,-1,1)*.05f,Clamp(target.y*1.8f,-1,1)*.025f,0,0)*lead;
            }
            head.Rotate(pitch-flinch*13,turn,-bank*.48f);
            jaw.Rotate(-gape-2*Sin(beat)-charge*30-flinch*11,0,0);
            if(mobileV2)
            {
                // Both pivots live in Neck space. Track the opening between the
                // teeth from the original muzzle each frame, including on release.
                var hinge=jaw.bone.localPosition;
                var lower=hinge+jaw.bone.localRotation*(breathRest-hinge);
                mouth.localPosition=Vector3.Lerp(breathRest,lower,.45f);
            }
            float sweep=time*wingSpeed*.46f;
            tail.Rotate(9*Cos(sweep),tailSweep*Sin(sweep*.8f),.67f*tailSweep*Cos(sweep));
            if (openEyes == Vector3.zero) openEyes=eyes.localScale;
            float blink=Pow(Max(0,Cos(time*1.95f+1.6f)),280)*(1-attention);
            eyes.localScale=Vector3.Scale(openEyes,new Vector3(1,1-.94f*blink,1));
            for(int i=0;i<2;i++)
            {
                int s=2*i-1;
                float stroke=wingArc*Sin(beat);
                // Open the far wing into the turn to keep its outline
                // clear of the cheek and the horns in three-quarter view.
                float fold=species==Species.Glacia?4:7;
                float spread=Min(16,Max(0,-s*yaw)*.66f);
                wings[i].Rotate(-7*Cos(beat),s*(-fold+spread+6*Cos(beat)),
                    s*(3+.84f*stroke-flinch*21));
                float step=Sin(beat-.75f+i*.98f);
                hands[i].Rotate((reach?-8:6)-11*step-charge*(reach?13:20),0,
                    s*((reach?16:9)+7*Sin(time*3+i)+charge*5));
            }
            eyeLight.w=eyes.localScale.y/openEyes.y;
            hit.SetVector(Gaze,eyeLight);
            hit.SetVector(Iris,iris);
            hit.SetFloat(Flash,flash);
            hit.SetVector(Flex,new Vector4(Cos(beat),Sin(beat),charge,time));
            island?.Pose(hit,time,charge,flash,bank);
            Elements.Overlay(hit,condition);
            for(int i=0;i<pieces.Length;i++)
            {
                hit.SetMatrix(HideSpace,bind[i]);
                hit.SetVector(Anatomy,surfaces[i]);
                Elements.Tint(pieces[i],hit,aura,strength);
            }
        }
    }
}
