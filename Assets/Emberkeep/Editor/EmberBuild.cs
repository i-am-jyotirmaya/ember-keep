using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEditor.Build.Reporting;
#if UNITY_ANDROID
using DebugSymbolFormat = Unity.Android.Types.DebugSymbolFormat;
using DebugSymbolLevel = Unity.Android.Types.DebugSymbolLevel;
using Symbols = UnityEditor.Android.UserBuildSettings.DebugSymbols;
#endif

namespace Emberkeep.Editor
{
    public static class EmberBuild
    {
        const string Icon="Assets/Emberkeep/Icon.png";
        static string[] Scenes => new[] { "Assets/Scenes/Opening.unity", "Assets/Scenes/SampleScene.unity" };

        [MenuItem("Emberkeep/Build for Mac")]
        public static void Mac() => Build(false);

        public static void Playtest() => Build(true);

        [MenuItem("Emberkeep/Build Android Test APK")]
        public static void AndroidTest() => Android(false);

        [MenuItem("Emberkeep/Build Google Play Bundle")]
        public static void AndroidRelease() => Android(true);

        [MenuItem("Emberkeep/Build Offline Study APK")]
        public static void AndroidStudy() => Android(false,true);

        [Serializable] sealed class AdMode { public string mode=""; }

        static void Android(bool release,bool study=false)
        {
            if(study && (release || Resources.Load<TextAsset>("Emberkeep/PlayVerifier") ||
                JsonUtility.FromJson<AdMode>(File.ReadAllText("Assets/Emberkeep/Resources/Emberkeep/Ads.json")).mode!="LocalTest"))
                throw new BuildFailedException("Study builds require LocalTest, no purchase verifier and APK output.");
            string[] symbols=PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Android).Split(';');
            if(Array.IndexOf(symbols,"EMBERKEEP_STUDY")>=0)
                throw new BuildFailedException("Use AndroidStudy instead of setting EMBERKEEP_STUDY globally.");
            string output = release ? "Builds/Android/Emberkeep.aab" : "Builds/Android/Emberkeep-TestShop.apk";
            string[] args = Environment.GetCommandLineArgs();
            // Test and the closed bundle share the Cinder opening. Neither
            // includes the private Study recorder or its alternative menus.
            bool closed=Array.IndexOf(args,"-closedCinder")>=0;
            if(closed && (!release || study || Resources.Load<TextAsset>("Emberkeep/PlayVerifier") ||
                JsonUtility.FromJson<AdMode>(File.ReadAllText("Assets/Emberkeep/Resources/Emberkeep/Ads.json")).mode!="LocalTest"))
                throw new BuildFailedException("Closed Cinder requires the offline release bundle without a purchase verifier.");
            bool control=study && Array.IndexOf(args,"-studyStoryFirst")>=0;
            string suffix=control?".story.study":".study";
            if(study) output=control?"Builds/Android/Emberkeep-StoryStudy.apk":"Builds/Android/Emberkeep-Study.apk";
            int outputArgument = Array.IndexOf(args, "-buildOutput");
            if (outputArgument >= 0 && outputArgument + 1 < args.Length)
                output = args[outputArgument + 1];

            if (!output.EndsWith(release ? ".aab" : ".apk", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Output extension must match the Android build type.");
            bool bundle=EditorUserBuildSettings.buildAppBundle;
            bool export=EditorUserBuildSettings.exportAsGoogleAndroidProject;
            bool custom=PlayerSettings.Android.useCustomKeystore;
            string identifier=PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            string product=PlayerSettings.productName;
            const string resolver="ProjectSettings/AndroidResolverDependencies.xml";
            string previousDependencies=!release && File.Exists(resolver)?File.ReadAllText(resolver):null;
            if (release && (!custom || string.IsNullOrWhiteSpace(PlayerSettings.Android.keystoreName) ||
                string.IsNullOrWhiteSpace(PlayerSettings.Android.keyaliasName)))
                throw new InvalidOperationException("Configure an upload key and alias in Android Publishing Settings first.");
            if (release && (PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android)!=ScriptingImplementation.IL2CPP ||
                (PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64)==0))
                throw new InvalidOperationException("The Google Play build requires IL2CPP and ARM64.");
            if (EditorUserBuildSettings.activeBuildTarget!=BuildTarget.Android)
                throw new InvalidOperationException("Switch to the Android build profile before building.");
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
#if UNITY_ANDROID
            // A fresh batch import can build before the delayed profile callback.
            if(study || closed) AndroidAdPrivacy.DisableDiagnostics();
            var level=Symbols.level;
            var format=Symbols.format;
#endif
            try
            {
#if UNITY_ANDROID
                // Keep symbol files out of the APK. Send them with the bundle
                // so Play can resolve native crash addresses for this build.
                if (level==DebugSymbolLevel.None) Symbols.level=DebugSymbolLevel.SymbolTable;
                Symbols.format=release ? DebugSymbolFormat.IncludeInBundle | DebugSymbolFormat.Zip : DebugSymbolFormat.Zip;
#endif
                EditorUserBuildSettings.buildAppBundle=release;
                EditorUserBuildSettings.exportAsGoogleAndroidProject=false;
                if (!release)
                {
                    // Keep simulated inventory and saves out of the Play install.
                    PlayerSettings.Android.useCustomKeystore=false;
                    PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,identifier+(study?suffix:".testshop"));
                    PlayerSettings.productName=product+(study?" Study":" Test");
                }
                var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                    scenes=Scenes, locationPathName=output, target=BuildTarget.Android,
                    extraScriptingDefines=closed?new[]{"EMBERKEEP_CINDER_FIRST"}:
                        control?new[]{"EMBERKEEP_STUDY","EMBERKEEP_STORY_FIRST"}:
                        study?new[]{"EMBERKEEP_STUDY","EMBERKEEP_CINDER_FIRST"}:
                        release?Array.Empty<string>():
                        new[]{"EMBERKEEP_CINDER_FIRST","EMBERKEEP_REMINDER_TEST","EMBERKEEP_TEST_SHOP"}
                });
                if (report.summary.result!=BuildResult.Succeeded)
                    throw new Exception("Android build failed. Check the Unity log.");
            }
            finally
            {
#if UNITY_ANDROID
                Symbols.format=format;
                Symbols.level=level;
#endif
                if(!release)
                {
                    PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,identifier);
                    PlayerSettings.productName=product;
                }
                PlayerSettings.Android.useCustomKeystore=custom;
                EditorUserBuildSettings.exportAsGoogleAndroidProject=export;
                EditorUserBuildSettings.buildAppBundle=bundle;
                if(!release)
                {
                    // BuildPlayer saved the temporary app identity to disk.
                    AssetDatabase.SaveAssets();
                    // Only undo the resolver's test package substitution.
                    if(previousDependencies!=null && File.Exists(resolver) &&
                        File.ReadAllText(resolver)==previousDependencies.Replace(
                            $"\"{identifier}\"", study?$"\"{identifier}{suffix}\"":$"\"{identifier}.testshop\""))
                        File.WriteAllText(resolver,previousDependencies);
                }
            }
        }

        [MenuItem("Emberkeep/Build for Web")]
        public static void Web()
        {
            PlayerSettings.WebGL.template="PROJECT:Emberkeep";
            PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback=true;
            PlayerSettings.WebGL.initialMemorySize=128;
            var report=BuildPipeline.BuildPlayer(Scenes,
                "Builds/Web", BuildTarget.WebGL, BuildOptions.None);
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception("Web build failed. Check the Unity log.");
            File.Copy(Icon,"Builds/Web/icon.png",true);
            Credits("Builds/Web");
        }

        static void Credits(string destination)
        {
            foreach(var font in new[]{"Lato","Lilita"})
                File.Copy("Documentation/"+font+"-OFL.txt",destination+"/"+font+"-OFL.txt",true);
        }

        static void Build(bool testing)
        {
            var icon=AssetDatabase.LoadAssetAtPath<Texture2D>(Icon);
            var target=NamedBuildTarget.Standalone;
            var images=new Texture2D[PlayerSettings.GetIconSizes(target,IconKind.Application).Length];
            Array.Fill(images,icon);
            PlayerSettings.SetIcons(target,images,IconKind.Application);
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes=testing ? new[] { "Assets/Scenes/SampleScene.unity" } : Scenes,
                locationPathName=testing ? "Builds/Test/Emberkeep.app" : "Builds/Emberkeep.app",
                target=BuildTarget.StandaloneOSX,
                extraScriptingDefines=testing ? new[] { "EMBERKEEP_CHECK" } : Array.Empty<string>()
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception("Mac build failed. Check the Unity log.");
            if(!testing) Credits("Builds");
        }
    }

    sealed class PaintedSkyImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Emberkeep/Resources/Emberkeep/")) return;
            // Packed normal, decal and lighting channels are data, not
            // transparent illustrations. KeepLighting sets their import flags.
            if(assetPath is "Assets/Emberkeep/Resources/Emberkeep/KeepShadows.png"
                or "Assets/Emberkeep/Resources/Emberkeep/KeepProbes.png"
                or "Assets/Emberkeep/Resources/Emberkeep/KeepRelief.png") return;
            var t=(TextureImporter)assetImporter;
            // The native startup logo needs a Sprite, the menu uses its Texture2D.
            bool crest=assetPath=="Assets/Emberkeep/Resources/Emberkeep/Crest.png";
            t.textureType=crest?TextureImporterType.Sprite:TextureImporterType.Default;
            if(crest) t.spriteImportMode=SpriteImportMode.Single;
            t.npotScale=TextureImporterNPOTScale.None;
            t.alphaIsTransparency=true;
            t.wrapMode=UnityEngine.TextureWrapMode.Clamp;
            // Small illustrated symbols need stable downsampling on phones.
            t.mipmapEnabled=assetPath is "Assets/Emberkeep/Resources/Emberkeep/KeeperIcons.png"
                or "Assets/Emberkeep/Resources/Emberkeep/AtlasSymbols.png";
            if(t.mipmapEnabled) t.filterMode=FilterMode.Trilinear;
            t.textureCompression=TextureImporterCompression.Uncompressed;
            t.maxTextureSize=2048;
        }
    }
}
