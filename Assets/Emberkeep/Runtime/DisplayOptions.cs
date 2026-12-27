using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Emberkeep
{
    internal enum Detail { Auto, Low, Balanced, High }

    internal sealed class DisplayOptions
    {
        const string QualityKey="emberkeep.graphics", HardwareKey="emberkeep.hardware.v1", HapticKey="emberkeep.haptics";
        readonly UniversalRenderPipelineAsset pipeline;
        readonly UniversalAdditionalCameraData camera;
        readonly Lookout scene;
        readonly Camera lens;
        readonly VolumeProfile grade;
        readonly int baseSamples;
        readonly float baseScale;
        readonly ColorGradingMode baseGrading;
        float lastPulse=-1;
        Gamepad rumble;
        Texture2D relief,probes;
        internal Detail Recommended { get; }
        internal Detail Selected { get; private set; }
        internal Detail Active => Selected==Detail.Auto?Recommended:Selected;
        internal bool Haptics { get; private set; }

        // Graphics memory is often reported as shared or zero on phones.
        // Don't treat a large shared heap as evidence of a fast GPU.
        internal static Detail Recommend(bool mobile,int memoryMB,int cores,int graphicsMB,int shaderLevel,int pixels)
        {
            if(memoryMB<3500 || cores<4 || shaderLevel<35 || !mobile && graphicsMB is >0 and <1024)
                return Detail.Low;
            if(mobile)
            {
                if(pixels>3200000 && memoryMB<5800) return Detail.Low;
                return memoryMB>=7300 && cores>=6 && shaderLevel>=45 && pixels<=3200000
                    ?Detail.High:Detail.Balanced;
            }
            return memoryMB>=7500 && graphicsMB>=2048 && shaderLevel>=45?Detail.High:Detail.Balanced;
        }

        internal DisplayOptions(Lookout scene)
        {
            this.scene=scene;
            lens=scene.lens;
            Shader.SetGlobalTexture("_KeepShadows",Resources.Load<Texture2D>("Emberkeep/KeepShadows"));
            camera=lens.GetUniversalAdditionalCameraData();
            // The distant painted billboard is at z=80. Leave room for
            // camera shake and the seasonal props in front of it.
            lens.farClipPlane=90;
            pipeline=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if(pipeline)
            {
                baseSamples=pipeline.msaaSampleCount;
                baseScale=pipeline.renderScale;
                baseGrading=pipeline.colorGradingMode;
            }
            // Volume.profile is an instance. Keep the scene asset untouched.
            foreach(var volume in Object.FindObjectsByType<Volume>())
                if(volume.isGlobal && volume.sharedProfile && volume.sharedProfile.name=="Ember Light")
                {
                    grade=volume.profile;
                    break;
                }
            Recommended=(Detail)PlayerPrefs.GetInt(HardwareKey);
            if(Recommended<Detail.Low || Recommended>Detail.High)
            {
                Recommended=Recommend(Application.isMobilePlatform,SystemInfo.systemMemorySize,SystemInfo.processorCount,
                    SystemInfo.graphicsMemorySize,SystemInfo.graphicsShaderLevel,Screen.width*Screen.height);
#if !EMBERKEEP_CHECK
                PlayerPrefs.SetInt(HardwareKey,(int)Recommended);
                PlayerPrefs.Save();
#endif
            }
            Apply((Detail)Mathf.Clamp(PlayerPrefs.GetInt(QualityKey),0,3),PlayerPrefs.GetInt(HapticKey,1)!=0,false);
        }

        internal void Apply(Detail selected,bool vibration,bool save=true)
        {
            Selected=selected;
            Haptics=vibration;
            if(save)
            {
#if !EMBERKEEP_CHECK
                PlayerPrefs.SetInt(QualityKey,(int)selected);
                PlayerPrefs.SetInt(HapticKey,vibration?1:0);
                PlayerPrefs.Save();
#endif
            }
            bool high=Active==Detail.High,low=Active==Detail.Low;
            if(!low && !relief)
            {
                relief=Resources.Load<Texture2D>("Emberkeep/KeepRelief");
                probes=Resources.Load<Texture2D>("Emberkeep/KeepProbes");
                Shader.SetGlobalTexture("_KeepRelief",relief);
                Shader.SetGlobalTexture("_KeepProbes",probes);
            }
            scene.SetDetail(Active);
            Shader.SetGlobalFloat("_KeepQuality",(float)Active);
            if(!pipeline) return;
            // Scale only the world. The native overlay canvas and all sight
            // coordinates stay identical at every quality setting.
            pipeline.renderScale=high?1:low?.72f:.88f;
            pipeline.msaaSampleCount=high?4:low?1:2;
            pipeline.colorGradingMode=low?ColorGradingMode.LowDynamicRange:ColorGradingMode.HighDynamicRange;
            lens.allowHDR=!low;
            camera.renderPostProcessing=!low;
            camera.antialiasing=AntialiasingMode.None;
            if(!grade) return;
            // ACES and the 32³ grade are authored in Ember Light so the
            // player build retains the required post-processing variants.
            if(grade.TryGet<Bloom>(out var bloom))
            {
                bloom.intensity.Override(high?.16f:.085f);
                bloom.maxIterations.Override(high?5:3);
            }
            if(grade.TryGet<ChromaticAberration>(out var fringe)) fringe.intensity.Override(high?.018f:0);
            if(grade.TryGet<ColorLookup>(out var lut)) lut.contribution.Override(high?.48f:0);
        }

        internal void DamagePulse(Gamepad pad)
        {
            if(!Haptics || Time.unscaledTime-lastPulse<.28f) return;
            lastPulse=Time.unscaledTime;
            if(pad!=null && pad.added)
            {
                rumble=pad;
                pad.SetMotorSpeeds(.31f,.48f);
                return;
            }
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR && !EMBERKEEP_CHECK
            if(!SystemInfo.supportsVibration) return;
#if UNITY_ANDROID
            try
            {
                using var vibrator=UnityEngine.Android.AndroidApplication.currentActivity
                    .Call<AndroidJavaObject>("getSystemService","vibrator");
                vibrator?.Call("vibrate",32L);
            }
            catch(AndroidJavaException) { Handheld.Vibrate(); }
#else
            Handheld.Vibrate();
#endif
#endif
        }

        internal void StopPulse(bool force=false)
        {
            if(rumble==null || !force && Time.unscaledTime-lastPulse<.095f) return;
            if(rumble.added) rumble.SetMotorSpeeds(0,0);
            rumble=null;
        }

        internal void Dispose()
        {
            StopPulse(true);
            Shader.SetGlobalFloat("_KeepQuality",0);
            Shader.SetGlobalTexture("_KeepShadows",null);
            Shader.SetGlobalTexture("_KeepRelief",null);
            Shader.SetGlobalTexture("_KeepProbes",null);
            if(!pipeline) return;
            pipeline.msaaSampleCount=baseSamples;
            pipeline.renderScale=baseScale;
            pipeline.colorGradingMode=baseGrading;
        }
    }
}
