Shader "Emberkeep/Pending Goal"
{
    Properties { [PerRendererData] _MainTex ("Goal icon", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Pixel
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _ClipRect;
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 tint:COLOR; float2 canvas:TEXCOORD1; };
            V Vert(float3 pos:POSITION,float2 uv:TEXCOORD0,half4 tint:COLOR)
            {
                V o;
                o.pos=TransformObjectToHClip(pos);
                o.canvas=pos.xy;
                o.uv=uv;
                o.tint=tint;
                return o;
            }
            half4 Pixel(V i):SV_Target
            {
                half4 icon=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
                #ifdef UNITY_UI_CLIP_RECT
                    half2 inside=step(_ClipRect.xy,i.canvas)*step(i.canvas,_ClipRect.zw);
                    icon.a*=inside.x*inside.y;
                #endif
                half grey=dot(icon.rgb,half3(.299,.587,.114));
                return half4(grey.xxx,icon.a)*i.tint;
            }
            ENDHLSL
        }
    }
}
