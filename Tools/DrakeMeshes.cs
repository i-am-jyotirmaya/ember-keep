// Reads the baked folder written by Rebuild.py in Drakes, Emberkeep or Keep.blend.
// Run through Unity Pipeline. Pass false to validate without writing.
using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

public static class DrakeMeshes
{
    static readonly string[] Parts={
        "Scales","Crown","Eyes","Teeth","Talons Left","Talons Right","Spade","Wing Left","Wing Right"
    };

    static Action Prepare(string folder,string drake,string part)
    {
        string path=Path.Combine(folder,drake+"_"+part+".bin");
        var directory=part=="Tiller" ? "Assets/Emberkeep/Resources/Emberkeep" :
            "Assets/Emberkeep/Meshes/"+drake;
        var asset=directory+"/"+part+".asset";
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(asset);
        if(mesh==null && File.Exists(asset)) throw new InvalidDataException(asset);
        using var reader=new BinaryReader(File.OpenRead(path));
        int count=reader.ReadInt32(), indices=reader.ReadInt32();
        if(count<3 || count>65535 || indices<=0 || indices%3!=0 ||
            reader.BaseStream.Length!=8+28L*count+4L*indices)
            throw new InvalidDataException(path);
        var points=new Vector3[count];
        var normals=new Vector3[count];
        var finish=new Color32[count];
        var faces=new int[indices];
        Vector3 Vector()=>new(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
        for(int i=0;i<count;i++)
        {
            points[i]=Vector();
            normals[i]=Vector();
            if(!float.IsFinite(points[i].sqrMagnitude) || !(Mathf.Abs(normals[i].sqrMagnitude-1)<.01f))
                throw new InvalidDataException($"Invalid vertex {i} in {path}");
        }
        for(int i=0;i<count;i++)
            finish[i]=new Color32(reader.ReadByte(),reader.ReadByte(),reader.ReadByte(),reader.ReadByte());
        for(int i=0;i<indices;i++)
        {
            faces[i]=reader.ReadInt32();
            if(faces[i]<0 || faces[i]>=count) throw new InvalidDataException($"Invalid index in {path}");
        }
        // The head, eyelids, wings and other articulated regions carry
        // local weights or corrective shapes independent of skin colors.
        List<Vector4> pose=null;
        if((drake=="Pip" && part=="Pip") || (drake=="Battlement" && part=="White hen"))
        {
            var sidecar=Path.ChangeExtension(path,".pose");
            using var data=new BinaryReader(File.OpenRead(sidecar));
            if(data.BaseStream.Length!=16L*count) throw new InvalidDataException(sidecar);
            pose=new List<Vector4>(count);
            for(int i=0;i<count;i++)
            {
                var v=new Vector4(data.ReadSingle(),data.ReadSingle(),data.ReadSingle(),data.ReadSingle());
                if(!float.IsFinite(v.sqrMagnitude) || v.x<0 || v.x>13 || v.x!=(int)v.x)
                    throw new InvalidDataException($"Invalid expression vertex {i} in {sidecar}");
                pose.Add(v);
            }
        }
        // Keep every prefab reference and the pivot of every animated part.
        return ()=>
        {
            if(mesh==null)
            {
                if(!AssetDatabase.IsValidFolder(directory))
                    AssetDatabase.CreateFolder("Assets/Emberkeep/Meshes",drake);
                mesh=new Mesh{name=part};
                AssetDatabase.CreateAsset(mesh,asset);
            }
            mesh.Clear(false);
            mesh.vertices=points;
            mesh.normals=normals;
            mesh.colors32=finish;
            if(pose!=null) mesh.SetUVs(0,pose);
            mesh.triangles=faces;
            mesh.RecalculateBounds();
            if(pose!=null || part=="Streamer" || part=="Brush")
                mesh.bounds=new Bounds(mesh.bounds.center,mesh.bounds.size+Vector3.one*.88f);
            EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssetIfDirty(mesh);
        };
    }

    public static int Main(string folder,bool write)
    {
        var prepared=new List<Action>();
        void Group(string name,params string[] parts)
        {
            if(File.Exists(Path.Combine(folder,name+"_"+parts[0]+".bin")))
                foreach(string part in parts) prepared.Add(Prepare(folder,name,part));
        }
        foreach(string drake in new[]{"Cinder","Glacia","Vesper","Bramble","Volta"})
            Group(drake,Parts);
        Group("Pip","Pip","Brush","Streamer","Carriage","Sun mortar","Wheel Left","Wheel Right");
        Group("Pip","Tiller");
        Group("Battlement","White hen","Roast chicken");
        Group("Battlement","Sky wall","Timber Deck","Watchtower");
        if(prepared.Count==0 || prepared.Count!=Directory.GetFiles(folder,"*.bin").Length)
            throw new InvalidDataException("Incomplete or unknown mesh group in "+folder);
        if(write) foreach(var apply in prepared) apply();
        return prepared.Count;
    }
}
