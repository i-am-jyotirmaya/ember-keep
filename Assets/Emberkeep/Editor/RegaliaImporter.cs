using System.IO;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace Emberkeep.Editor
{
    // Blender bake in Unity joint coordinates. Convert offline so mobile
    // players can load each fitted mesh directly, without runtime parsing.
    [ScriptedImporter(1,"regalia")]
    public sealed class RegaliaImporter : ScriptedImporter
    {
        public override void OnImportAsset(AssetImportContext context)
        {
            using var r=new BinaryReader(File.OpenRead(context.assetPath));
            int n=r.ReadInt32(),m=r.ReadInt32();
            if(n<3 || n>65535 || m<=0 || m%3!=0 || r.BaseStream.Length!=8L+28L*n+4L*m)
                throw new InvalidDataException(context.assetPath);
            var points=new Vector3[n];
            var normals=new Vector3[n];
            var pigments=new Color32[n];
            var indices=new int[m];
            Vector3 Read()=>new(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
            for(int i=0;i<n;i++)
            {
                points[i]=Read();
                normals[i]=Read();
                if(!float.IsFinite(points[i].sqrMagnitude) || !(Mathf.Abs(normals[i].sqrMagnitude-1)<.01f))
                    throw new InvalidDataException("Invalid vertex in "+context.assetPath);
            }
            for(int i=0;i<n;i++) pigments[i]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
            for(int i=0;i<m;i++)
            {
                indices[i]=r.ReadInt32();
                if(indices[i]<0 || indices[i]>=n) throw new InvalidDataException(context.assetPath);
            }
            var mesh=new Mesh{name=Path.GetFileNameWithoutExtension(context.assetPath),
                vertices=points,normals=normals,colors32=pigments,triangles=indices};
            mesh.UploadMeshData(true);
            context.AddObjectToAsset("Fitting",mesh);
            context.SetMainObject(mesh);
        }
    }
}
