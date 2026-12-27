Shader "Emberkeep/Breath"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI surface", 2D) = "white" {}
        [HideInInspector] _Clock ("Simulation time", Float) = 0
        _Noise ("Turbulence", 2D) = "gray" {}
        _Rock ("Boulder", 2D) = "white" {}
        _Ice ("Crystal", 2D) = "white" {}
        _Shard ("Frost chip", 2D) = "white" {}
        _Smoke ("Smoke", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Pixel
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            TEXTURE2D(_Rock); SAMPLER(sampler_Rock);
            TEXTURE2D(_Ice); SAMPLER(sampler_Ice);
            TEXTURE2D(_Shard); SAMPLER(sampler_Shard);
            TEXTURE2D(_Smoke); SAMPLER(sampler_Smoke);
            CBUFFER_START(UnityPerMaterial)
                float _Clock;
            CBUFFER_END

            struct V { float4 pos: SV_POSITION; float2 uv: TEXCOORD0; half4 tint: COLOR; };
            V Vert(float3 pos: POSITION, float2 uv: TEXCOORD0, half4 tint: COLOR)
            {
                V o;
                o.pos=TransformObjectToHClip(pos);
                o.uv=uv;
                o.tint=tint;
                return o;
            }

            // The same piece of gas moves away from the head across several
            // frames. Two slower currents bend the smaller turbulent detail.
            half4 Plume(float2 uv, bool frozen)
            {
                float t=_Clock*(frozen ? .47 : 1);
                float2 p=float2(uv.x*2-1,uv.y);
                float2 drift=float2(.035*p.x,.092*p.y-.102*t);
                half2 curl=SAMPLE_TEXTURE2D(_Noise,sampler_Noise,drift+float2(.02*t,0)).rg-.5;
                float2 q=drift+curl*.018;
                half n=SAMPLE_TEXTURE2D(_Noise,sampler_Noise,q*float2(3,1.6)).r*.62
                     + SAMPLE_TEXTURE2D(_Noise,sampler_Noise,q*float2(7,4)).g*.26
                     + SAMPLE_TEXTURE2D(_Noise,sampler_Noise,q*float2(17,10)).b*.12;
                half mask=smoothstep(0,.13,p.y)*(1-smoothstep(.77,1,p.y))
                         *(1-smoothstep(.65,.99,abs(p.x)));
                half wake=saturate((p.y-.14)*1.21);
                half x=abs(p.x+(.08+.45*wake)*curl.r);
                if(frozen)
                {
                    half fog=saturate(1-x*1.36-wake*.76+(n-.45)*1.3);
                    half vein=saturate(1-abs(x-.29*wake-.12*n)*7);
                    half3 cyan=lerp(half3(.015,.23,.84),half3(.34,.94,1),fog);
                    return half4(lerp(cyan,1,vein*.76),mask*saturate(fog*.77+vein*.45));
                }
                // Let the flame tips break away from a round leading edge.
                half core=length(float2(p.x,(p.y-.214)*3.0));
                half halo=saturate(1-core);
                mask=lerp(1,mask*smoothstep(.115,.25,p.y),smoothstep(.44,.65,core));
                half heat=max(1.19-core*1.56,1.02-x*1.68-wake*1.1-max(0,.205-p.y)*6)+(n-.5)*1.26;
                half3 fire=lerp(half3(.33,.008,.002),half3(1,.085,.001),smoothstep(-.08,.38,heat));
                fire=lerp(fire,half3(1,.62,.025),smoothstep(.3,.82,heat));
                fire=lerp(fire,half3(1,.99,.69),smoothstep(.7,1.07,heat));
                half haze=halo*halo;
                return half4(fire+half3(.55,.25,.06)*haze,mask*saturate(smoothstep(-.09,.17,heat)+haze));
            }

            #include "Powder.hlsl"

            // Each quad occupies its own UV interval. Keep all the effects
            // together without changing the Canvas vertex layout on phones.
            half4 Pixel(V i): SV_Target
            {
                float mode=floor(i.uv.x*.5+.25);
                float2 uv=i.uv-float2(2*mode,0);
                half4 c;
                if(mode>8.5) return PowderDetail(uv,(int)mode,i.tint);
                if(mode>6.5)
                {
                    float style=floor(uv.y*.5+.25);
                    uv.y-=2*style;
                    return Powder(uv,(int)style,mode>7.5,i.tint);
                }
                if(mode<1.5) c=Plume(uv,mode>.5);
                else if(mode<2.5) c=SAMPLE_TEXTURE2D(_Rock,sampler_Rock,uv);
                else if(mode<3.5) c=SAMPLE_TEXTURE2D(_Ice,sampler_Ice,uv);
                else if(mode<4.5) c=SAMPLE_TEXTURE2D(_Shard,sampler_Shard,uv);
                else if(mode<5.5) c=SAMPLE_TEXTURE2D(_Smoke,sampler_Smoke,uv);
                else
                {
                    float2 p=2*uv-1;
                    half l=saturate(1-dot(p,p));
                    c=half4(1,1,1,l*l);
                }
                return c*i.tint;
            }
            ENDHLSL
        }
    }
}
