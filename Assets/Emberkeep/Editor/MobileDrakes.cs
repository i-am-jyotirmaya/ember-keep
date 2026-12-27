using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace Emberkeep.Editor
{
    // Editor-only reader for the fixed, uncompressed Light export in Tools/DragonV2.
    // No glTF decoder, JSON, or source buffers are needed on the phone.
    public static class MobileDrakes
    {
        const string Art="Assets/Emberkeep/";
        const string Rigs=Art+"Resources/Emberkeep/";
        const string Atlas=Art+"Materials/Drake V2.png";

        sealed class Source
        {
            readonly byte[] data;
            readonly int bin;
            readonly JObject doc;
            readonly string prefix;

            public Source(string kind)
            {
                prefix=kind+" V2 - ";
                data=File.ReadAllBytes("Tools/DrakesV2-Mobile/Light/"+kind+"V2.glb");
                int length=BitConverter.ToInt32(data,12);
                bin=28+length;
                if(BitConverter.ToInt32(data,0)!=0x46546c67 || BitConverter.ToInt32(data,4)!=2 ||
                    BitConverter.ToInt32(data,8)!=data.Length || BitConverter.ToInt32(data,bin-4)!=0x004e4942)
                    throw new InvalidDataException(kind+" requires a Blender GLB v2 export");
                doc=JObject.Parse(System.Text.Encoding.UTF8.GetString(data,20,length));
                if(doc["meshes"].Count()!=9 || doc["images"].Count()!=1)
                    throw new InvalidDataException(kind+" requires nine meshes and one embedded atlas");
            }

            JToken Node(string name) => doc["nodes"].Single(n=>(string)n["name"]==prefix+name);

            // Blender exports Y up, with the muzzle pointing to +Z. In Emberkeep
            // it points down -Z. The gallery head yaw is replaced by Drake.Pose.
            public Vector3 Pivot(string name)
            {
                var t=Node(name)["translation"];
                return new Vector3((float)t[0],(float)t[1],-(float)t[2]);
            }

            public byte[] Image()
            {
                var view=doc["bufferViews"][(int)doc["images"][0]["bufferView"]];
                var bytes=new byte[(int)view["byteLength"]];
                Buffer.BlockCopy(data,bin+((int?)view["byteOffset"]??0),bytes,0,bytes.Length);
                return bytes;
            }

            (int start,int count) Read(JToken id,string type,int component,int stride)
            {
                var a=doc["accessors"][(int)id];
                var v=doc["bufferViews"][(int)a["bufferView"]];
                int count=(int)a["count"],offset=(int?)a["byteOffset"]??0;
                if((int)a["componentType"]!=component || (string)a["type"]!=type || a["sparse"]!=null ||
                    ((int?)v["byteStride"]??stride)!=stride || offset+count*stride>(int)v["byteLength"])
                    throw new InvalidDataException("Unexpected Light mesh layout for "+prefix+type);
                return (bin+((int?)v["byteOffset"]??0)+offset,count);
            }

            float Float(int i) => BitConverter.ToSingle(data,i);
            Vector3 Vector(int i) => new(Float(i),Float(i+4),-Float(i+8));
            byte Pigment(int i) => (byte)Mathf.RoundToInt(255*Mathf.LinearToGammaSpace(BitConverter.ToUInt16(data,i)/65535f));

            public Mesh Part(string name)
            {
                var pr=doc["meshes"][(int)Node(name)["mesh"]]["primitives"].Single();
                var attr=pr["attributes"];
                var (p,count)=Read(attr["POSITION"],"VEC3",5126,12);
                var (n,normals)=Read(attr["NORMAL"],"VEC3",5126,12);
                var (u,coords)=Read(attr["TEXCOORD_0"],"VEC2",5126,8);
                var (c,colors)=Read(attr["COLOR_0"],"VEC4",5123,8);
                var (t,size)=Read(pr["indices"],"SCALAR",5123,2);
                if(count>=65535 || count!=normals || count!=coords || count!=colors || size%3!=0 ||
                    (int?)pr["mode"] is not (null or 4) || (bool?)doc["accessors"][(int)attr["COLOR_0"]]["normalized"]!=true)
                    throw new InvalidDataException("Invalid vertex or index data on "+name);
                var points=new Vector3[count];
                var directions=new Vector3[count];
                var uv=new Vector2[count];
                var dye=new Color32[count];
                for(int i=0;i<count;i++,p+=12,n+=12,u+=8,c+=8)
                {
                    points[i]=Vector(p);
                    directions[i]=Vector(n);
                    uv[i]=new Vector2(Float(u),1-Float(u+4));
                    // Corneas and fixed glints share a draw with one another.
                    byte finish=name!="Eyes"?(byte)255:uv[i].x>.5f?(byte)0:(byte)128;
                    dye[i]=new Color32(Pigment(c),Pigment(c+2),Pigment(c+4),finish);
                }
                var triangles=new int[size];
                for(int i=0;i<size;i+=3,t+=6)
                {
                    triangles[i]=BitConverter.ToUInt16(data,t);
                    triangles[i+1]=BitConverter.ToUInt16(data,t+4);
                    triangles[i+2]=BitConverter.ToUInt16(data,t+2);
                }
                if(triangles.Any(index=>index>=count)) throw new InvalidDataException("Bad index on "+name);
                var mesh=new Mesh{name=name,vertices=points,normals=directions,uv=uv,colors32=dye,triangles=triangles};
                var bounds=mesh.bounds;
                if(name.StartsWith("Wing") || name=="Spade") bounds.Expand(1.1f);
                mesh.bounds=bounds;
                return mesh;
            }
        }

        // Keep Unity references stable across art revisions.
        static T Store<T>(T value,string path) where T:UnityEngine.Object
        {
            var saved=AssetDatabase.LoadAssetAtPath<T>(path);
            if(!saved)
            {
                AssetDatabase.CreateAsset(value,path);
                return value;
            }
            if(saved is Mesh old) old.Clear(false);
            EditorUtility.CopySerialized(value,saved);
            if(saved is Mesh mesh) mesh.UploadMeshData(false);
            EditorUtility.SetDirty(saved);
            UnityEngine.Object.DestroyImmediate(value);
            return saved;
        }

        static Material Finish(byte[] bytes)
        {
            var shader=Shader.Find("Emberkeep/Drake V2");
            if(!shader || ShaderUtil.ShaderHasError(shader)) throw new InvalidOperationException("Check the Drake V2 shader.");
            if(!File.Exists(Atlas) || !File.ReadAllBytes(Atlas).SequenceEqual(bytes))
            {
                File.WriteAllBytes(Atlas,bytes);
                AssetDatabase.ImportAsset(Atlas,ImportAssetOptions.ForceSynchronousImport);
            }
            var importer=(TextureImporter)AssetImporter.GetAtPath(Atlas);
            // Match Heartwood's gamma-space paint and convert once after lighting.
            importer.sRGBTexture=false;
            importer.alphaSource=TextureImporterAlphaSource.None;
            importer.wrapMode=TextureWrapMode.Clamp;
            importer.maxTextureSize=512;
            importer.mipmapEnabled=true;
            importer.isReadable=false;
            importer.SaveAndReimport();
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Atlas);
            if(!texture || texture.width!=512 || texture.height!=512) throw new InvalidDataException(Atlas);
            var paint=new Material(shader){name="Drake V2"};
            paint.SetTexture("_Patina",texture);
            return Store(paint,Art+"Materials/Drake V2.mat");
        }

        static void Bind(Drake d,Source source,string kind)
        {
            d.mobileV2=true;
            // Center each chest on its own lane. All other positions are
            // parent-relative, including Eyes, Teeth and Breath under Crown.
            var chest=new Vector3(0,kind switch {"Glacia"=>-.42f,"Vesper"=>-.34f,_=>-.25f},0);
            d.transform.Find("Scales").localPosition=chest;
            d.head.bone.localPosition=chest+source.Pivot("Crown");
            d.head.Rotate(0,0,0);
            d.jaw.bone.localPosition=source.Pivot("Teeth");
            d.jaw.Rotate(0,0,0);
            d.eyes.localPosition=source.Pivot("Eyes");
            d.mouth.localPosition=source.Pivot("Breath");
            d.tail.bone.localPosition=chest+source.Pivot("Spade");
            for(int i=0;i<2;i++)
            {
                d.wings[i].bone.localPosition=chest+source.Pivot(d.wings[i].bone.name);
                d.hands[i].bone.localPosition=chest+source.Pivot(d.hands[i].bone.name);
            }
            // Keep the original grazing-shot classes. Only central anatomy
            // counts, excluding ears, horns, wings, claws and tail ornaments.
            var (headWidth,torsoWidth)=kind switch
            {
                "Cinder"=>(.69f,1.01f), "Glacia"=>(.48f,.59f),
                "Vesper"=>(.50f,.81f), "Volta"=>(.56f,.84f),
                _=>throw new ArgumentException(kind)
            };
            TargetVolume Volume(Vector3 center,Vector3 radii)=>new(){offset=center,radii=radii};
            float reach=-d.mouth.localPosition.z;
            float drop=d.mouth.localPosition.y;
            d.face.localPosition=new Vector3(0,d.eyes.localPosition.y*.52f,-.62f);
            d.skull=new[]{
                Volume(Vector3.zero,new Vector3(headWidth,headWidth*.87f,.99f)),
                Volume(new Vector3(0,drop*.72f+.05f,-reach*.72f)-d.face.localPosition,
                    new Vector3(headWidth*.56f,.217f,reach*.32f))
            };
            d.chin=Volume(new Vector3(0,drop*.59f-.132f,-reach*.48f),new Vector3(headWidth*.69f,.209f,.50f*reach));
            d.belly.localPosition=chest+new Vector3(0,-.17f,-.11f);
            d.torso=new[]{
                Volume(new Vector3(.09f,.60f,.06f),new Vector3(torsoWidth*.78f,1.02f,.72f)),
                Volume(new Vector3(0,-.14f,.16f),new Vector3(torsoWidth,.96f,torsoWidth*.85f))
            };
        }

        [MenuItem("Emberkeep/Models/Rebuild mobile dragons V2")]
        public static void Bake()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Bake in Edit Mode.");
            string[] kinds={"Cinder","Glacia","Vesper","Volta"};
            var sources=kinds.ToDictionary(k=>k,k=>new Source(k));
            var atlas=sources["Cinder"].Image();
            if(sources.Values.Any(s=>!s.Image().SequenceEqual(atlas)))
                throw new InvalidDataException("The four Light exports must share the same atlas.");
            var material=Finish(atlas);
            foreach(string kind in kinds)
            {
                var source=sources[kind];
                string id=kind+"V2",folder=Art+"Meshes/"+id;
                if(!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Art+"Meshes",id);
                string original=kind=="Volta"?Rigs:Art+"Prefabs/World/";
                var root=PrefabUtility.LoadPrefabContents(original+kind+".prefab");
                try
                {
                    root.name=id;
                    Bind(root.GetComponent<Drake>(),source,kind);
                    var filters=root.GetComponentsInChildren<MeshFilter>(true);
                    if(filters.Length!=9) throw new InvalidOperationException("Unexpected rig "+kind);
                    foreach(var filter in filters)
                    {
                        filter.sharedMesh=Store(source.Part(filter.name),folder+"/"+filter.name+".asset");
                        filter.GetComponent<Renderer>().sharedMaterial=material;
                    }
                    PrefabUtility.SaveAsPrefabAsset(root,Rigs+id+".prefab",out bool success);
                    if(!success) throw new InvalidOperationException("Failed to save "+id);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            AssetDatabase.SaveAssetIfDirty(material);
            foreach(string kind in kinds)
                foreach(var guid in AssetDatabase.FindAssets("t:Mesh",new[]{Art+"Meshes/"+kind+"V2"}))
                    AssetDatabase.SaveAssetIfDirty(new GUID(guid));
        }
    }
}
