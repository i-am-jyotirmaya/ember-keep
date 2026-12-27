Shader "Emberkeep/Panorama"
{
    Properties
    {
        _MainTex ("Paint", 2D) = "white" {}
        _Realm ("Encounter", Float) = 0
        [HideInInspector] _SkyPanel ("Offset, height, island, phase", Vector) = (0,0,0,0)
        [HideInInspector] _SkyLamp ("Boss light position", Vector) = (0,0,0,0)
        [HideInInspector] _SkyLight ("Boss light color", Vector) = (0,0,0,0)
        _Festival ("Occasion", Float) = 0
        [HideInInspector] _MoonRock ("Lunar relief", 2D) = "gray" {}
    }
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
            float4 _MainTex_TexelSize;
            float _KeepQuality;
            TEXTURE2D(_KeepRelief);
            SAMPLER(sampler_KeepRelief);
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_MoonRock);
            SAMPLER(sampler_MoonRock);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _SkyPanel, _SkyLamp, _SkyLight;
                float _Realm, _Festival;
            CBUFFER_END
            struct V { float4 pos: SV_POSITION; float2 uv: TEXCOORD0; float aspect: TEXCOORD1; };
            V Vert(float3 pos: POSITION, float2 uv: TEXCOORD0)
            {
                V o;
                o.pos = TransformObjectToHClip(pos);
                o.uv = TRANSFORM_TEX(uv, _MainTex);
                o.aspect=length(unity_ObjectToWorld._m00_m10_m20)/length(unity_ObjectToWorld._m01_m11_m21);
                return o;
            }
            half3 HarvestNight(half3 sky,float2 uv,float aspect)
            {
                // Keep the distant castle and the original cloud brushwork.
                half l=dot(sky,half3(.27,.61,.12));
                half dusk=1-smoothstep(.27,.84,uv.y);
                half3 c=lerp(half3(.004,.002,.021),half3(.035,.013,.092),dusk);
                c+=sky*half3(.045,.035,.143)+l*l*half3(.11,.044,.11);
                c+=half3(.21,.046,.006)*dusk*saturate(sky.r+.1-sky.b*.36);
                float2 cells=uv*float2(aspect,1)*57;
                float3 h=frac(floor(cells).xyx*float3(.1031,.1030,.0973));
                h+=dot(h,h.yzx+33.33);
                half star=step(.971,frac((h.x+h.y)*h.z))*smoothstep(.51,.89,uv.y);
                c+=half3(.49,.31,.24)*star*(1-smoothstep(.012,.088,length(frac(cells)-.5)));
                float2 m=(uv-float2(.294,.745))*float2(aspect,1);
                float r=length(m);
                half halo=exp2(-9*r);
                c+=half3(.77,.123,.014)*halo*(.68+.6*l);
                // A warm rim beyond the disc and thin threads of foreground mist.
                half3 ground=SAMPLE_TEXTURE2D(_MoonRock,sampler_MoonRock,m*.41+.46).rgb;
                half4 veil=SAMPLE_TEXTURE2D(_MoonRock,sampler_MoonRock,uv*float2(.45,3.6));
                half relief=saturate(.54*ground.g+.3*ground.r+.16*ground.b);
                half3 moon=lerp(half3(1,.23,.028),half3(1.3,.80,.33),relief+.09+m.y*3);
                moon+=half3(.55,.42,.25)*smoothstep(.078,.096,r);
                half haze=smoothstep(.53,.78,veil.g+.10*veil.a)*(.035+.55*smoothstep(.015,.10,-m.y));
                half fog=1-smoothstep(0,.128,abs(uv.y-.377+.074*(veil.r-.5)+.024*sin(18*uv.x)));
                c=lerp(c,half3(.21,.15,.37),fog*.32);
                c=lerp(c,moon,(1-smoothstep(.094,.096,r))*(1-haze));
                c+=half3(.45,.155,.055)*exp2(-68*abs(r-.095));
                return c;
            }
            // Restrict the strongest light to distant landmarks and leave
            // enough contrast for eggs, warning lanes and the flying silhouette.
            half3 GuardianSky(half3 paint,float2 uv,float aspect)
            {
                float t=_Time.y;
                float2 d=(uv-_SkyLamp.xy)*float2(aspect,1);
                float r=length(d);
                float zone=_SkyPanel.z;
                half deep=_SkyPanel.w-1;
                half pulse=.5+.5*sin(t*(1.42+deep*.64));
                half glow=exp2(-8*r);
                half haze=0;
                half3 sky=paint*(.75-.10*deep);
                if(zone<.5)
                {
                    // The twins pull a moon over the valley's setting sun.
                    half moon=1-smoothstep(.064,.068,r);
                    glow+=.6*exp2(-90*abs(r-.067));
                    sky=lerp(sky*half3(.61,.59,1.02),half3(.024,.014,.073),moon);
                    glow*=1-moon;
                }
                else if(zone<1.5)
                {
                    float flow=d.x*24+sin(d.x*13+t)*2;
                    haze=(.13+.06*sin(flow+t*.8))*exp2(-12*abs(uv.y-.29));
                    glow*=1.4+.18*sin(t*3.5);
                }
                else if(zone<2.5)
                {
                    float band=.77+.083*sin(8*uv.x+t*.53)+.049*cos(17*uv.x-.3*t);
                    haze=.13*exp2(-10*abs(uv.y-band));
                }
                else if(zone<3.5 || (zone>4.5 && zone<5.5))
                {
                    // Sunlight filters through the oak or the ocean surface.
                    float ray=d.x/(.13+abs(d.y));
                    half rays=saturate(.49+.28*sin(11*ray+.28*t)+.24*cos(24*ray-.35*t));
                    haze=.17*rays*smoothstep(.28,.92,uv.y);
                }
                else if(zone<4.5)
                {
                    half thunder=saturate(.44+.33*sin(t*2.17)+.25*sin(t*3.11));
                    glow+=thunder*thunder*exp2(-6*abs(d.x-.28*d.y))*.71;
                }
                else if(zone<6.5)
                {
                    float fog=.38+.047*sin(13*uv.x+t*.64)+.035*cos(18*uv.x-.31*t);
                    haze=.14*exp2(-13*abs(uv.y-fog));
                    glow*=1.08+pulse*.33;
                }
                else if(zone<7.5)
                {
                    half glint=saturate(sin(d.x*15+d.y*8-t));
                    glow*=.47+glint*glint;
                    haze=.16*exp2(-19*abs(r-.136));
                }
                else
                {
                    // An annular glow around the painted eclipse. Its dark
                    // centre stays legible as the last guardian changes phase.
                    glow*=smoothstep(.086,.115,r);
                    haze=.34*exp2(-35*abs(r-.111));
                }
                return sky+_SkyLight.rgb*(haze+glow*(.23+.09*pulse+.10*deep));
            }

            half4 Pixel(V i): SV_Target
            {
                float2 uv=i.uv;
                if(_SkyPanel.y>0)
                    uv=float2(lerp(.0098,.9902,saturate(uv.x)),_SkyPanel.x+_SkyPanel.y*saturate(uv.y));
                half4 paint=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv);
                half3 c=paint.rgb;
                if(_KeepQuality>2.5 && _SkyPanel.y>0)
                {
                    // Recover local contrast in the 1024-wide chapter art.
                    // The ten-texel panel gutters also protect these taps.
                    float2 d=_MainTex_TexelSize.xy*.82;
                    half3 around=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv+d).rgb
                                +SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv-d).rgb
                                +SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv+float2(d.x,-d.y)).rgb
                                +SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv+float2(-d.x,d.y)).rgb;
                    c=max(0,c+clamp((c-.25*around)*.47,-.037,.037));
                }
                half l=dot(c,half3(.25,.61,.14));
                half horizon=1-smoothstep(.23,.82,i.uv.y);
                if(_SkyPanel.y>0)
                {
                    // Gentle distance haze tones down the central battle lane.
                    float2 lane=i.uv-float2(.5,.61);
                    c=lerp(c,half3(.16,.21,.38),.105*exp2(-14*dot(lane,lane)));
                    if(_SkyPanel.w>.5) c=GuardianSky(c,i.uv,i.aspect);
                }
                else if (_Realm<2.5) c=paint.rgb;
                else if (_Realm<3.5) // sunlit canopy
                    c=lerp(c,c.gbr,.28)*half3(.82,1.08,.63)+l*horizon*half3(.23,.12,.015);
                else if (_Realm<4.5) // electric dusk
                    c=lerp(c,c.brg,.22)*lerp(half3(.29,.34,.67),half3(.91,.66,.83),horizon);
                else if (_Realm<5.5) // embers in the snow
                    c=lerp(c,c.bgr,.43)*half3(1.15,.72,.88)+l*horizon*half3(.22,.08,0);
                else if (_Realm<6.5) // jade mist
                    c=lerp(c,c.grb,.29)*half3(.42,.81,.66)+l*horizon*half3(.20,.10,.01);
                else // Keep the copper corona visible through the violet storm.
                    c=lerp(c,c.bgr,.28)*half3(.78,.60,1.03)+l*horizon*half3(.22,.08,.15);
                if(_KeepQuality>1.5)
                {
                    // A little tooth in shadowed cliffs, anchored to the art.
                    // Preserve the smooth cloud tops and the open aiming lane.
                    half cliff=(1-smoothstep(.08,.48,l))*horizon;
                    half grain=SAMPLE_TEXTURE2D(_KeepRelief,sampler_KeepRelief,
                        float2(i.uv.x*2.5,i.uv.y*.48)).b;
                    c*=1+cliff*(grain-.52h)*.36h;
                    half mist=horizon*saturate(1-abs(i.uv.x-.5)*2.5);
                    c=lerp(c,half3(.47,.55,.68),mist*.085h);
                }
                // Keep each island's painted lighting underneath the weather.
                if (_Festival==1)
                {
                    half mist=dot(c,half3(.26,.57,.17));
                    c=lerp(c,half3(.39,.73,1.06)*mist+half3(.008,.034,.093),.43);
                    c*=half3(.88,.96,1.04);
                }
                else if (_Festival==2)
                    c=c*half3(1.04,1.05,.97)+l*horizon*half3(.06,.022,.046);
                else if (_Festival==3)
                    c=lerp(c,HarvestNight(c,i.uv,i.aspect),_SkyPanel.y>0?.59:1);
                return half4(c,paint.a);
            }
            ENDHLSL
        }
    }
}
