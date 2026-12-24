using System;
using UnityEditor;
using UnityEngine;
using static Emberkeep.Editor.Grove;

namespace Emberkeep.Editor
{
    public static class BrambleSculpt
    {
        const string Art="Assets/Emberkeep/";
        const string Rigs=Art+"Resources/Emberkeep/";
        const string Meshes=Art+"Meshes/BrambleV2";

        // Preserve GUIDs on a rebuild so other prefabs can reference the art.
        static T Store<T>(T content,string path) where T:UnityEngine.Object
        {
            var existing=AssetDatabase.LoadAssetAtPath<T>(path);
            if(!existing)
            {
                AssetDatabase.CreateAsset(content,path);
                return content;
            }
            // CopySerialized alone can leave the old vertex buffer displayed
            // until a reload. Clear that buffer before swapping in new topology.
            if(existing is Mesh previous) previous.Clear(false);
            EditorUtility.CopySerialized(content,existing);
            if(existing is Mesh updated) updated.UploadMeshData(false);
            EditorUtility.SetDirty(existing);
            UnityEngine.Object.DestroyImmediate(content);
            return existing;
        }

        [MenuItem("Emberkeep/Models/Rebuild Bramble V2")]
        public static void Bake()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Rebuild Bramble in Edit Mode.");
            if(!AssetDatabase.IsValidFolder(Meshes))
                AssetDatabase.CreateFolder(Art+"Meshes","BrambleV2");
            var shader=Shader.Find("Emberkeep/Heartwood");
            var grain=AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"Materials/Patina.asset");
            if(!shader || !grain) throw new InvalidOperationException("Missing heartwood shader or grain.");
            Material CreateSurface(string name,bool eye)
            {
                var m=new Material(shader){name=name};
                m.SetTexture("_Patina",grain);
                m.SetFloat("_Cornea",eye?1:0);
                return Store(m,Art+"Materials/"+name+".mat");
            }
            var skin=CreateSurface("Bramble V2",false);
            var amber=CreateSurface("Bramble amber",true);

            var root=PrefabUtility.LoadPrefabContents(Rigs+"Bramble.prefab");
            try
            {
                var d=root.GetComponent<Drake>();
                root.name="BrambleV2";
                d.botanicalV2=true;
                d.head.bone.localPosition=V(0,1.48f,-.79f);
                d.eyes.localPosition=V(0,.112f,-.92f);
                d.jaw.bone.localPosition=V(0,-.252f,-.365f);
                d.mouth.localPosition=V(0,-.482f,-2.31f);
                d.face.localPosition=V(0,.05f,-.728f);
                d.belly.localPosition=V(0,-.272f,-.09f);
                d.hands[0].bone.localPosition=V(-.575f,.06f,-.26f);
                d.hands[1].bone.localPosition=V(.575f,.06f,-.26f);
                d.tailSweep=12;
                TargetVolume Volume(Vector3 offset,Vector3 size) => new(){offset=offset,radii=size};
                d.skull=new[]{
                    Volume(V(0,.058f,.371f),V(.743f,.617f,1.017f)),
                    Volume(V(0,-.158f,-.845f),V(.399f,.319f,.793f))
                };
                d.chin=Volume(V(0,-.13f,-.916f),V(.417f,.223f,1.021f));
                d.torso=new[]{
                    Volume(V(0,.606f,-.031f),V(.739f,1.133f,.767f)),
                    Volume(V(0,-.177f,.178f),V(.959f,.952f,.79f))
                };
                foreach(var filter in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    var g=new Grove();
                    switch(filter.name)
                    {
                        case "Crown": BrambleHead.Crown(g); break;
                        case "Teeth": BrambleHead.Jaw(g); break;
                        case "Eyes": BrambleHead.Eyes(g); break;
                        case "Spade": Arbor.Tail(g); break;
                        case "Wing Left": Arbor.Wing(g,-1); break;
                        case "Wing Right": Arbor.Wing(g,1); break;
                        case "Scales": Heartwood.Body(g); break;
                        case "Talons Left": Heartwood.Hand(g,-1); break;
                        case "Talons Right": Heartwood.Hand(g,1); break;
                        default: throw new InvalidOperationException("Unknown Bramble part "+filter.name);
                    }
                    filter.sharedMesh=Store(g.Finish(filter.name),Meshes+"/"+filter.name+".asset");
                    filter.GetComponent<Renderer>().sharedMaterial=filter.name=="Eyes"?amber:skin;
                }
                AssetDatabase.SaveAssets();
                PrefabUtility.SaveAsPrefabAsset(root,Rigs+"BrambleV2.prefab",out bool success);
                if(!success) throw new InvalidOperationException("Bramble V2 prefab save failed.");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}
