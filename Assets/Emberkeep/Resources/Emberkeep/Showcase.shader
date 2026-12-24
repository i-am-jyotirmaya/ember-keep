Shader "Emberkeep/Showcase"
{
    Properties { _Accent ("Inlay", Vector) = (.4,.7,1,1) }
    SubShader
    {
        Tags { "Queue"="Background" }
        Pass
        {
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Pixel
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Accent;
            CBUFFER_END
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            V Vert(float3 pos:POSITION,float2 uv:TEXCOORD0)
            {
                V o;
                o.pos=TransformObjectToHClip(pos);
                o.uv=uv;
                return o;
            }
            float stroke(float d,float r,float w) { return 1-smoothstep(w,w+.002,abs(d-r)); }
            half4 Pixel(V i):SV_Target
            {
                float2 p=i.uv-.5;
                p.x*=_Accent.w;
                float3 hue=_Accent.xyz;
                float d=length(p);
                float3 gold=float3(1,.79,.38);
                float3 col=float3(.045,.068,.17)+hue*(.07+.37*exp2(-6.1*d*d));
                // Enamel compass and fine gold ticks behind the turntable.
                float a=atan2(p.y,p.x+.0001);
                float tick=smoothstep(.81,.95,cos(a*64));
                col+=hue*.15*(stroke(d,.452,.001)+stroke(d,.426,.0005));
                col+=gold*.24*tick*stroke(d,.44,.007);
                col+=hue*.042*pow(abs(cos(a*12+_Time.y*.065)),6)*smoothstep(.13,.6,d);
                // Sparse glints travel through a staggered lattice.
                float2 cell=(p+float2(0,-_Time.y*.033))*7;
                float2 id=floor(cell);
                float rnd=frac(sin(dot(id,float2(51.9,12.7)))*921.56);
                float2 q=abs(frac(cell)-.15-.7*frac(float2(17.2,1)*rnd));
                float sparkle=1-smoothstep(.06,.17,3*min(q.x,q.y)+max(q.x,q.y));
                col+=lerp(hue,gold,rnd)*sparkle*pow(saturate(sin(44*rnd+_Time.y*1.5)),3);
                float2 base=float2(p.x,(p.y+.371)*5.8);
                float disk=length(base);
                float rim=length(base+float2(0,.19));
                col=lerp(col,float3(.08,.095,.18),1-smoothstep(.49,.5,rim));
                col+=gold*.55*stroke(rim,.488,.003);
                col=lerp(col,float3(.09,.12,.21)+hue*.29,1-smoothstep(.49,.499,disk));
                col+=gold*.64*stroke(disk,.49,.004)+hue*.39*stroke(disk,.463,.001);
                col*=1-.76*exp2(-dot(base,base)*12);
                #if !defined(UNITY_COLORSPACE_GAMMA)
                col=SRGBToLinear(max(0,col));
                #endif
                return half4(col,1);
            }
            ENDHLSL
        }
    }
}
