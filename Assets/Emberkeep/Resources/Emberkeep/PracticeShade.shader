Shader "Emberkeep/Practice Shade"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Aspect ("Viewport aspect", Float) = 1
        _PrimaryFocus ("Primary focus", Vector) = (0,0,0,0)
        _SecondaryFocus ("Secondary focus", Vector) = (0,0,0,0)
    }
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float _Aspect;
            float4 _PrimaryFocus, _SecondaryFocus;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half opacity : COLOR;
            };

            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0, half4 tint : COLOR)
            {
                Varyings output;
                output.position = TransformObjectToHClip(position);
                output.uv = uv;
                output.opacity = tint.a;
                return output;
            }

            half OutsideFocus(float2 uv, float4 focus)
            {
                float2 offset = (uv - focus.xy) * float2(_Aspect, 1);
                float radius = max(focus.z, .0001);
                return smoothstep(radius * .60, radius, length(offset));
            }

            half4 Pixel(Varyings input) : SV_Target
            {
                half outside = min(OutsideFocus(input.uv, _PrimaryFocus), OutsideFocus(input.uv, _SecondaryFocus));
                return half4(0, 0, 0, input.opacity * outside);
            }
            ENDHLSL
        }
    }
}
