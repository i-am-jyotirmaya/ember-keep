Shader "Emberkeep/Drake V2"
{
    Properties
    {
        _Patina ("Hide, iris and wing atlas", 2D) = "white" {}
        _Flash ("Hit", Range(0,1)) = 0
        _Filigree ("Island ornaments", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            ZWrite On Cull Back
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Pixel
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "../Resources/Emberkeep/KeepLighting.hlsl"
            TEXTURE2D(_Patina);
            SAMPLER(sampler_Patina);
            CBUFFER_START(UnityPerMaterial)
                float4 _Flex, _Anatomy, _Iris, _Gaze, _IslandScale, _IslandAccent;
                float4 _Aura, _Coat;
                float _Pattern, _Flash, _Filigree;
            CBUFFER_END
            struct Vertex
            {
                float3 pos : POSITION;
                float3 normal : NORMAL;
                half4 pigment : COLOR;
                float2 uv : TEXCOORD0;
            };
            struct Surface
            {
                float4 pos : SV_POSITION;
                half3 normal : TEXCOORD0;
                half3 view : TEXCOORD1;
                half4 pigment : COLOR;
                float2 uv : TEXCOORD2;
                half2 eye : TEXCOORD3;
                half breath : TEXCOORD4;
            };

            Surface Vert(Vertex i)
            {
                Surface o;
                float3 p=i.pos;
                // As in Heartwood, only distal vertices flex beyond the animated joints.
                float span=smoothstep(.55,4.35,abs(p.x))*_Anatomy.x;
                p.y-=span*(.32*_Flex.x+.12*_Flex.y);
                p.z+=span*(.38*_Flex.y-.19*_Flex.x);
                float d=length(p);
                float wind=smoothstep(.38,4.65,d)*_Anatomy.w;
                p.y+=wind*.31*sin(3.5*_Flex.w-1.6*d+.43*p.x);
                p.z+=wind*.36*cos(3.5*_Flex.w-1.27*d);
                float3 world=TransformObjectToWorld(p);
                o.pos=TransformWorldToHClip(world);
                o.normal=TransformObjectToWorldNormal(i.normal);
                o.view=GetWorldSpaceViewDir(world);
                o.pigment=i.pigment;
                o.uv=i.uv;
                o.eye=0;
                if(i.pigment.a<.25)
                {
                    // Move the iris underneath the sculpted lids. The separate
                    // highlight surfaces stay still while the pupil contracts.
                    float2 q=(i.uv-float2(.75,.387))/float2(.235,.102);
                    o.eye=q;
                    q-=_Iris.xy*float2(3.4*sign(p.x),6.1);
                    q.x*=1+.46*_Flex.z*saturate(1-abs(q.x)*1.8);
                    o.uv=float2(.75,.387)+float2(.235,.102)*clamp(q,-1,1);
                }
                o.breath=_Anatomy.z*smoothstep(1.25,2.10,-p.z)*_Flex.z*_Flex.z;
                return o;
            }

            half4 Pixel(Surface i):SV_Target
            {
                half3 n=normalize(i.normal);
                half3 v=normalize(i.view);
                half3 texel=SAMPLE_TEXTURE2D(_Patina,sampler_Patina,i.uv).rgb;
                half3 paint=i.pigment.rgb*lerp(texel,half3(1,1,1),_Filigree);
                half level=dot(paint,half3(.3,.56,.14));
                half3 dye=lerp(_IslandScale.rgb,_IslandAccent.rgb,smoothstep(.33,.81,level));
                paint=lerp(paint,dye*(.14+level*1.25),_IslandScale.w*.57);
                half3 key=normalize(half3(-.54,.84,-.56));
                half diffuse=saturate(dot(n,key)*.62+.38);
                half edge=1-saturate(dot(n,v));
                half rim=saturate(dot(n,normalize(half3(.73,.75,.42))));
                half spec=saturate(dot(n,normalize(key+v)));
                half3 col=paint*(half3(.43,.49,.57)+half3(.83,.76,.63)*diffuse);
                col+=half3(.96,.81,.58)*(.18*rim*rim*rim+.107*pow(spec,19));
                col+=half3(.055,.11,.14)*edge*edge;
                half aura=_Aura.w*(.04+.51*edge*edge);
                col=lerp(col,_Aura.rgb,aura*.74)+_Aura.rgb*(aura*.41+i.breath*.43);
                if(_Coat.w>0)
                {
                    half3 stain=_Coat.rgb*(.27+1.06*level);
                    half lines=smoothstep(.78,.94,texel.r);
                    if(_Pattern==2) stain+=half3(.43,.71,1)*(.56*lines+edge*edge*.53);
                    else if(_Pattern==4) stain+=half3(.63,.48,1)*lines;
                    else if(_Pattern==5) stain*=.48+.63*texel.g+.63*lines;
                    else stain+=half3(1,.58,.17)*(.64*lines+.58*edge*edge);
                    col=lerp(col,stain,saturate(_Coat.w*.75));
                }
                if(i.pigment.a<.25)
                {
                    col=paint*(1+.23*_Flex.z)*(1-.6*smoothstep(.70,1,length(i.eye)));
                    col+=.16*_Gaze.rgb*texel.r*_Gaze.w;
                }
                else if(i.pigment.a<.75 && _Filigree<.5) col=i.pigment.rgb;
                col=KeepAtmosphere(col,i.view,n);
                col=lerp(col,half3(1,.98,.76),_Flash);
                #if !defined(UNITY_COLORSPACE_GAMMA)
                col=SRGBToLinear(max(0,col));
                #endif
                return half4(col,1);
            }
            ENDHLSL
        }
    }
}
