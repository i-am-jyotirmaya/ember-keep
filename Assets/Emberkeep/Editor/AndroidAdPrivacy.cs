#if UNITY_ANDROID
using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.EngineDiagnostics;
using UnityEngine;

namespace Emberkeep.Editor
{
    // Apply in the launcher (highest manifest priority), after the resolver.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class AndroidAdPrivacy : IPostGenerateGradleAndroidProject, IPreprocessBuildWithReport
    {
        public int callbackOrder => int.MaxValue;
        static readonly XNamespace Android="http://schemas.android.com/apk/res/android";
        static readonly XNamespace Tools="http://schemas.android.com/tools";

        // Unity recreates platform profiles under Library on a clean checkout.
        [InitializeOnLoadMethod]
        static void WhenProfilesAreReady() => EditorApplication.delayCall+=DisableDiagnostics;

        internal static void DisableDiagnostics()
        {
            if(EditorUserBuildSettings.activeBuildTarget==BuildTarget.Android && EngineDiagnosticsSettings.enabled)
                EngineDiagnosticsSettings.enabled=false;
        }

        static void Remove(XElement parent,string tag,string name)
        {
            parent.Elements(tag).Where(e=>(string)e.Attribute(Android+"name")==name).Remove();
            parent.Add(new XElement(tag,new XAttribute(Android+"name",name),new XAttribute(Tools+"node","remove")));
        }

        internal static void Protect(XElement manifest)
        {
            manifest.SetAttributeValue(XNamespace.Xmlns+"tools",Tools.NamespaceName);
            foreach(string permission in new[] { "com.google.android.gms.permission.AD_ID",
                "android.permission.ACCESS_ADSERVICES_AD_ID","android.permission.ACCESS_ADSERVICES_ATTRIBUTION",
                "android.permission.ACCESS_ADSERVICES_TOPICS","android.permission.ACCESS_ADSERVICES_CUSTOM_AUDIENCE" })
                Remove(manifest,"uses-permission",permission);
            var app=manifest.Element("application")??throw new BuildFailedException("Missing Android application");
            const string startup="androidx.startup.InitializationProvider";
            var provider=app.Elements("provider").FirstOrDefault(p=>(string)p.Attribute(Android+"name")==startup);
            if(provider==null)
            {
                provider=new XElement("provider",new XAttribute(Android+"name",startup),
                    new XAttribute(Android+"authorities","${applicationId}.androidx-startup"),
                    new XAttribute(Android+"exported","false"),new XAttribute(Tools+"node","merge"));
                app.Add(provider);
            }
            Remove(provider,"meta-data","com.unity3d.services.core.configuration.AdsSdkInitializer");
            // The Unity UI uses bundled fonts. Emoji2 otherwise asks Play services
            // for a downloadable font at startup, even without INTERNET.
            Remove(provider,"meta-data","androidx.emoji2.text.EmojiCompatInitializer");
            Remove(app,"provider","com.ironsource.lifecycle.IronsourceLifecycleProvider");
            Remove(app,"provider","com.ironsource.lifecycle.LevelPlayActivityLifecycleProvider");
        }

        static BuildSettings ReadSettings() => JsonUtility.FromJson<BuildSettings>(
            File.ReadAllText("Assets/Emberkeep/Resources/Emberkeep/Ads.json"));

        public void OnPreprocessBuild(UnityEditor.Build.Reporting.BuildReport report)
        {
            if(report.summary.platform==BuildTarget.Android && EngineDiagnosticsSettings.enabled)
                throw new BuildFailedException("Disable Diagnostic Data Collection in the active Android build profile before building Ember Keep.");
            var settings=ReadSettings();
            if((settings.mode=="LevelPlayTest" || settings.mode=="LevelPlayGameplayTest") && (report.summary.platform!=BuildTarget.Android ||
                (report.summary.options & BuildOptions.Development)==0 ||
                settings.releaseVerified || settings.sdkVerified || settings.privacyVerified ||
                settings.mode=="LevelPlayGameplayTest" && File.ReadAllText("Assets/Emberkeep/Resources/Emberkeep/Ads.json")
                    !=File.ReadAllText("Tools/LevelPlayGameplayTest.json")))
                throw new BuildFailedException("LevelPlay tests require an Android Development Build with all live approvals off.");
        }

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            foreach(var guid in AssetDatabase.FindAssets("t:LevelPlayMediationSettings",new[]{"Assets"}))
            {
                var cfg=AssetDatabase.LoadAssetAtPath<LevelPlayMediationSettings>(AssetDatabase.GUIDToAssetPath(guid));
                if(cfg && (cfg.EnableIronsourceSDKInitAPI || cfg.EnableAdapterDebug || cfg.EnableIntegrationHelper ||
                    cfg.DeclareAD_IDPermission)) throw new BuildFailedException("Turn off LevelPlay auto-init, AD_ID, integration helper and adapter debug.");
            }
            var manifest=Path.Combine(path,"../launcher/src/main/AndroidManifest.xml");
            var doc=XDocument.Load(manifest);
            Protect(doc.Root);
            const string touchscreen="android.hardware.touchscreen";
            var touch=doc.Root.Elements("uses-feature")
                .FirstOrDefault(e=>(string)e.Attribute(Android+"name")==touchscreen);
            if(touch==null)
            {
                touch=new XElement("uses-feature",new XAttribute(Android+"name",touchscreen));
                doc.Root.Add(touch);
            }
            touch.SetAttributeValue(Android+"required","true");
            var settings=ReadSettings();
            // No network access for offline samples. Preserve separate device
            // integration tests and builds configured for purchase verification.
            if(settings.mode=="LocalTest" && !Resources.Load<TextAsset>("Emberkeep/PlayVerifier"))
            {
                Remove(doc.Root,"uses-permission","android.permission.INTERNET");
                Remove(doc.Root,"uses-permission","android.permission.ACCESS_NETWORK_STATE");
            }
            if(PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android).EndsWith(".study",StringComparison.Ordinal))
            {
                if(settings.mode!="LocalTest" || Resources.Load<TextAsset>("Emberkeep/PlayVerifier"))
                    throw new BuildFailedException("Offline study configuration changed during build.");
                Remove(doc.Root,"uses-permission","com.android.vending.BILLING");
                Remove(doc.Root,"uses-permission","android.permission.POST_NOTIFICATIONS");
                var java=Path.Combine(path,"../launcher/src/main/java/org/emberkeep");
                Directory.CreateDirectory(java);
                File.Copy("Assets/Emberkeep/Editor/StudyExport.java.txt",Path.Combine(java,"StudyExport.java"),true);
                doc.Root.Element("application").Add(new XElement("activity",
                    new XAttribute(Android+"name","org.emberkeep.StudyExport"),
                    new XAttribute(Android+"exported","false")));
            }
            doc.Save(manifest);
            bool live=settings.mode=="Live";
            if(live && (!settings.releaseVerified || !settings.privacyVerified || !settings.sdkVerified ||
                settings.reviewUntilUtc<=DateTimeOffset.UtcNow.ToUnixTimeSeconds() ||
                !System.Text.RegularExpressions.Regex.IsMatch(settings.reviewedChain??"", @"\A[a-zA-Z0-9_:.+,\-]+\z")))
                throw new BuildFailedException("Live advertising review is missing or expired.");

            // Only device tests and reviewed releases need native ad SDKs.
            bool nativeTest=settings.mode=="LevelPlayTest" || settings.mode=="LevelPlayGameplayTest";
            WriteGuard(Path.Combine(path,"build.gradle"),live || nativeTest?"":@"
if (gradle.startParameter.taskNames != [':launcher:emberkeepReview']) {
    configurations.configureEach {
        exclude group: 'com.unity3d.ads-mediation'
        exclude group: 'com.unity3d.ads', module: 'unity-ads'
        exclude group: 'com.google.android.gms', module: 'play-services-ads-identifier'
    }
    android.sourceSets.main.java.exclude '**/ironsource/unity/androidbridge/**'
}
");

            // Review the app's resolved dependencies, including the launcher.
            string graph=@"
def emberkeepIds = { c ->
    def components = c.incoming.resolutionResult.allComponents
    def unresolved = c.incoming.resolutionResult.allDependencies.findAll {
        it instanceof org.gradle.api.artifacts.result.UnresolvedDependencyResult
    }
    if (unresolved) throw new GradleException('Incomplete dependency review: ' + unresolved)
    components.collect { it.id }
        .findAll { it instanceof org.gradle.api.artifacts.component.ModuleComponentIdentifier }
        .collect { it.group + ':' + it.module + ':' + it.version }.sort().join(',')
}
";
            string guard=live?@"
configurations.configureEach { c ->
    if (c.name.endsWith('RuntimeClasspath')) {
        c.incoming.afterResolve {
            def ids = emberkeepIds(c)
            if (ids != '"+settings.reviewedChain+@"') throw new GradleException('Ad SDK dependency review required: ' + ids)
        }
    }
}
":@"
if (gradle.startParameter.taskNames == [':launcher:emberkeepReview']) {
    gradle.taskGraph.whenReady { graph ->
        if (graph.allTasks*.path != [':launcher:emberkeepReview']) throw new GradleException('Run review separately')
    }
    tasks.register('emberkeepReview') {
        doLast {
            def ids = emberkeepIds(configurations.releaseRuntimeClasspath)
            def report = new File(rootProject.projectDir, 'emberkeep-review.txt')
            report.text = ids
            println 'Inspect SDK versions in ' + report
        }
    }
}
";
            WriteGuard(Path.Combine(path,"../launcher/build.gradle"),graph+guard);
        }

        static void WriteGuard(string gradle,string guard)
        {
            const string marker="// Emberkeep privacy guard";
            string script=File.ReadAllText(gradle);
            int start=script.IndexOf(marker,StringComparison.Ordinal);
            if(start>=0) script=script.Substring(0,start);
            File.WriteAllText(gradle,script.TrimEnd()+"\n"+marker+"\n"+guard);
        }

        [Serializable]
        sealed class BuildSettings
        {
            public string mode="",reviewedChain="";
            public bool releaseVerified=false,privacyVerified=false,sdkVerified=false;
            public long reviewUntilUtc=0;
        }
    }
}
#endif
