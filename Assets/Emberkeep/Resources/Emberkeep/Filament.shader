Shader "Emberkeep/Filament"
{
    Properties { [PerRendererData] _MainTex ("UI surface", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Pixel
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            V Vert(float3 pos:POSITION, float2 uv:TEXCOORD0, half4 tint:COLOR)
            {
                V o;
                o.pos=TransformObjectToHClip(pos);
                o.uv=uv;
                o.color=tint;
                return o;
            }

            half4 Pixel(V i):SV_Target
            {
                float phase=i.uv.y;
                float offset=.13*sin(phase*3.7)+.095*sin(phase*9.3);
                float x=i.uv.x-offset;
                float footprint=max(.08,fwidth(x));
                float r=abs(x);
                // Integrate the hot line over the pixel width, including tiny forks.
                half core=saturate((.52+.5*footprint-r)/footprint)*saturate(1.25/footprint);
                half sheath=exp2(-.42*r*r);
                half glow=exp2(-.057*r*r)*.48+exp2(-.033*r*r)*.16;
                float filament=x-1.82*sin(phase*1.83+.55*sin(phase*3.3));
                half thread=.27*exp2(-9*filament*filament)*saturate(.95/footprint);
                half pulse=.88+.12*sin(phase*2.4);
                half3 hue=i.color.rgb;
                half3 hot=lerp(hue,half3(1,.95,.68),.54);
                half3 light=hue*glow*pulse+hot*(.78*sheath+thread);
                return half4(lerp(light,half3(1.12,1.12,1.12),core),
                    saturate(core+.79*sheath+.53*glow))*i.color.a;
            }
            ENDHLSL
        }
    }
}
