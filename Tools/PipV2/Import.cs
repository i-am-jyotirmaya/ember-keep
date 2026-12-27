// Run with Unity Pipeline after exporting Tools/PipV2/PipV2.blend.
using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Emberkeep;
using Object=UnityEngine.Object;

public static class PipImporter
{
    const string Input="Temp/PipV2/";
    const string Art="Assets/Emberkeep/";
    const string Folder=Art+"Meshes/PipV2";

    static Mesh Read(string name)
    {
        using var r=new BinaryReader(File.OpenRead(Input+name+".bin"));
        int n=r.ReadInt32(), count=r.ReadInt32();
        if(n<=0 || n>=65535 || count<=0 || count%3!=0 || r.BaseStream.Length!=8+60L*n+4L*count)
            throw new InvalidDataException(name);
        var points=new Vector3[n];
        var normals=new Vector3[n];
        var pose=new List<Vector4>(n);
        var groom=new List<Vector4>(n);
        var colors=new Color32[n];
        var faces=new int[count];
        Vector3 Triple()=>new(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        Vector4 Four()=>new(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        for(int i=0;i<n;i++)
        {
            points[i]=Triple();
            normals[i]=Triple();
            pose.Add(Four());
            groom.Add(Four());
            if(!float.IsFinite(points[i].sqrMagnitude+pose[i].sqrMagnitude+groom[i].sqrMagnitude) ||
                !(Mathf.Abs(normals[i].sqrMagnitude-1)<.01f)) throw new InvalidDataException(name+" vertex "+i);
        }
        for(int i=0;i<n;i++) colors[i]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
        for(int i=0;i<count;i++)
        {
            faces[i]=r.ReadInt32();
            if((uint)faces[i]>=n) throw new InvalidDataException(name+" index "+i);
        }
        var mesh=new Mesh{name=name,vertices=points,normals=normals,colors32=colors,triangles=faces};
        if(name=="Pip") mesh.SetUVs(0,pose);
        if(name is "Pip" or "Brush") mesh.SetUVs(1,groom);
        if(name is "Pip" or "Brush" or "Streamer")
        {
            var bounds=mesh.bounds;
            bounds.Expand(name=="Pip"?1.1f:.6f);
            mesh.bounds=bounds;
        }
        return mesh;
    }

    static T Save<T>(T value,string path) where T:Object
    {
        var existing=AssetDatabase.LoadAssetAtPath<T>(path);
        if(!existing)
        {
            AssetDatabase.CreateAsset(value,path);
            return value;
        }
        // Clear the old GPU buffer before replacing the CPU geometry.
        if(existing is Mesh previous) previous.Clear(false);
        EditorUtility.CopySerialized(value,existing);
        if(existing is Mesh updated) updated.UploadMeshData(false);
        EditorUtility.SetDirty(existing);
        AssetDatabase.SaveAssetIfDirty(existing);
        Object.DestroyImmediate(value);
        return existing;
    }

    // Rebuild only the wardrobe mask and rider after tailoring the outfit.
    public static void Rider() => Save(Read("Pip"),Folder+"/Pip.asset");

    public static void Build()
    {
        var mesh=new Dictionary<string,Mesh>();
        foreach(string name in new[]{"Pip","Brush","Streamer","Wheel","Carriage","Tiller","Sun mortar"})
            mesh[name]=Read(name);
        var fiber=new Texture2D(512,512,TextureFormat.RGB24,true,true){name="Velvet",filterMode=FilterMode.Trilinear};
        fiber.SetPixelData(File.ReadAllBytes(Input+"Velvet.rgb"),0);
        fiber.Apply(true,false);
        if(!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder(Art+"Meshes","PipV2");
        var fur=new Material(AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/Pip.mat")){name="Pip V2"};
        fur.SetTexture("_Fleece",Save(fiber,Art+"Materials/Velvet.asset"));
        fur=Save(fur,Art+"Materials/Pip V2.mat");
        // Clone the original rig so every game socket retains its name and bind rotation.
        var rig=Object.Instantiate(AssetDatabase.LoadAssetAtPath<Bastion>(Art+"Prefabs/World/Pip and Mortar.prefab"));
        try
        {
            rig.name="PipV2";
            rig.seated=true;
            var parent=rig.fox.bone.parent;
            var handle=new GameObject("Tiller",typeof(MeshFilter),typeof(MeshRenderer));
            handle.transform.SetParent(parent,false);
            handle.transform.localPosition=new Vector3(-.044f,.409f,-.326f);
            handle.GetComponent<Renderer>().sharedMaterial=rig.barrel.bone.GetComponent<Renderer>().sharedMaterial;
            foreach(var pair in mesh)
            {
                var saved=Save(pair.Value,Folder+"/"+pair.Key+".asset");
                if(pair.Key=="Wheel")
                {
                    Array.Resize(ref rig.wheels,4);
                    for(int j=0;j<4;j++)
                    {
                        var axle=rig.wheels[j%2].bone;
                        if(j>=2)
                        {
                            axle=Object.Instantiate(axle,parent,false);
                            axle.localRotation=Quaternion.identity;
                            axle.localScale=new Vector3(1,1,-1);
                            rig.wheels[j]=new Emberkeep.Joint{bone=axle};
                        }
                        axle.name=(j%2==0?"Rear":"Front")+" wheel "+(j<2?"near":"far");
                        axle.localPosition=new Vector3(j%2==0?-.47f:.47f,.285f,j<2?-.348f:.348f);
                        axle.GetComponent<MeshFilter>().sharedMesh=saved;
                    }
                    continue;
                }
                var part=parent.Find(pair.Key);
                part.GetComponent<MeshFilter>().sharedMesh=saved;
                if(pair.Key is "Pip" or "Brush") part.GetComponent<Renderer>().sharedMaterial=fur;
            }
            var port=Object.Instantiate(handle,parent,false);
            port.name="Port lever";
            port.transform.localPosition=new Vector3(-.113f,.412f,.321f);
            rig.fox.bone.localPosition=new Vector3(-.38f,.707f,-.036f);
            rig.tail.bone.localPosition=new Vector3(-.487f,.638f,-.088f);
            rig.scarf.bone.localPosition=new Vector3(-.548f,1.01f,-.225f);
            PrefabUtility.SaveAsPrefabAsset(rig.gameObject,Art+"Resources/Emberkeep/PipV2.prefab",out bool ok);
            if(!ok) throw new InvalidDataException("Could not save PipV2");
        }
        finally { Object.DestroyImmediate(rig.gameObject); }
    }
}
