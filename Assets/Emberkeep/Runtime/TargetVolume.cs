using UnityEngine;

namespace Emberkeep
{
    internal enum HitPart { Miss, Head, Torso, Jaw }

    // An ellipsoid in the local space of a moving target marker. Projecting
    // from the aim point keeps a tilted or foreshortened target accurate.
    [System.Serializable]
    public struct TargetVolume
    {
        public Vector3 offset;
        public Vector3 radii;
        // Allow a grazing shell on each moving part. Keep the species-specific
        // centres and proportions, including the gap outside the wing roots.
        internal Vector3 HitRadii => radii*1.16f;

        internal bool Intersects(Ray local)
        {
            if(radii.x<=0 || radii.y<=0 || radii.z<=0) return false;
            // Map the ellipsoid to a unit sphere. The ray direction changes
            // length in this space, so project with its squared magnitude.
            var size=HitRadii;
            var inverse=new Vector3(1/size.x,1/size.y,1/size.z);
            var origin=Vector3.Scale(local.origin-offset,inverse);
            var direction=Vector3.Scale(local.direction,inverse);
            float t=-Vector3.Dot(origin,direction)/direction.sqrMagnitude;
            return t>=0 && (origin+direction*t).sqrMagnitude<=1;
        }

        internal static Ray ToLocal(Transform marker,Ray world) =>
            new(marker.InverseTransformPoint(world.origin),marker.InverseTransformVector(world.direction));

        internal static bool Contains(Transform marker,TargetVolume[] volumes,Ray world)
        {
            var local=ToLocal(marker,world);
            foreach(var volume in volumes)
                if(volume.Intersects(local)) return true;
            return false;
        }
    }
}
