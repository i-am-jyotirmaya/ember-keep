Shader "Emberkeep/Heartwood"
{
    Properties
    {
        _Patina ("Grain", 2D) = "gray" {}
        _Cornea ("Amber eyes", Float) = 0
        _Flash ("Hit", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            ZWrite On Cull Off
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
                float _Pattern, _Flash, _Cornea;
            CBUFFER_END
            struct Vertex
            {
                float3 p:POSITION;
                float3 normal:NORMAL;
                float4 color:COLOR;
                float2 uv:TEXCOORD0;
            };
            struct Surface
            {
                float4 pos:SV_POSITION;
                float3 n:TEXCOORD0;
                float3 view:TEXCOORD1;
                half4 pigment:COLOR;
                float3 local:TEXCOORD2;
                float2 uv:TEXCOORD3;
            };
            Surface Vert(Vertex i)
            {
                Surface o;
                float3 p=i.p;
                float span=smoothstep(.55,4.35,abs(p.x))*_Anatomy.x;
                p.y-=span*(.32*_Flex.x+.12*_Flex.y);
                p.z+=span*(.38*_Flex.y-.19*_Flex.x);
                float d=length(p);
                float wind=smoothstep(.38,4.65,d)*_Anatomy.w;
                p.y+=wind*.31*sin(3.5*_Flex.w-1.6*d+.43*p.x);
                p.z+=wind*.36*cos(3.5*_Flex.w-1.27*d);
                float3 world=TransformObjectToWorld(p);
                o.pos=TransformWorldToHClip(world);
                o.n=TransformObjectToWorldNormal(i.normal);
                o.view=GetWorldSpaceViewDir(world);
                o.pigment=i.color;
                o.uv=i.uv;
                o.local=i.p;
                return o;
            }

            float3 Amber(float2 uv,float side)
            {
                // Curved cornea over a ridged golden iris. Let the iris travel
                // under a fixed pair of window reflections as the dragon aims.
                float2 q=uv-_Iris.xy*float2(3.4,6.1);
                q.y+=.62*q.x*side;
                q.x*=1.73;
                float r=length(q);
                float a=atan2(q.y,q.x+.00001);
                float rays=.58*sin(71*a+9*r)+.34*sin(119*a-5*r)+.18*sin(195*a+sin(a*31)*4);
                float fine=1-smoothstep(.015,.1,fwidth(r));
                float3 honey=lerp(float3(1,.57,.028),float3(1,.94,.31),saturate(.53-q.y*.58+rays*fine*.41));
                honey+=float3(.22,.16,.07)*rays*fine;
                honey+=float3(.15,.11,.025)*cos(39*r+sin(26*a))*.43*fine;
                float3 iris=lerp(honey,float3(.51,.23,.013),smoothstep(.67,.95,r));
                iris=lerp(iris,float3(.08,.109,.037),smoothstep(.94,1.04,r));
                iris+=float3(.26,.285,.083)*exp2(-185*(r-1.19)*(r-1.19));
                float slit=abs(q.x+.046*q.y)+.184*q.y*q.y;
                float w=.178-.075*_Flex.z;
                float soft=clamp(fwidth(slit),.008,.082);
                float3 col=lerp(float3(.053,.028,.009),iris,smoothstep(w-soft,w+soft,slit));
                col*=1-.74*smoothstep(.7,1,length(uv));
                col*=1-.35*smoothstep(.1,.88,uv.y);
                col+=float3(.18,.21,.23)*smoothstep(.35,.43,uv.y)*saturate(1-abs(uv.x)*1.4);
                float2 glint=(uv-float2(-.106,.198))*float2(1.95,1);
                float2 sparkle=(uv-float2(.216,-.34))*float2(2,1);
                col+=float3(1,1,.95)*exp2(-36*dot(glint,glint));
                col+=float3(.64,.74,.83)*exp2(-131*dot(sparkle,sparkle));
                return col*(1+.23*_Flex.z);
            }
            half4 Pixel(Surface i):SV_Target
            {
                float3 p=i.local;
                float3 v=normalize(i.view), n=normalize(i.n);
                if(dot(n,v)<0) n=-n;
                float3 base=i.pigment.rgb;
                float leaf=smoothstep(-.01,.123,base.g-base.r);
                float2 uv=p.xy+p.z*float2(.42,.67);
                float4 field=SAMPLE_TEXTURE2D(_Patina,sampler_Patina,uv*.75);
                float2 wood=float2(uv.x-.49*uv.y,uv.y+.2*uv.x);
                float4 grain=SAMPLE_TEXTURE2D(_Patina,sampler_Patina,wood*float2(3.7,.69)+(field.ra-.5)*.153);
                float fiber=.5+.5*sin(138*wood.x+15*field.r+9*grain.g);
                float detail=1-smoothstep(.008,.034,fwidth(wood.x));
                base*=1+.31*(field.g-.5)+detail*(.45*(grain.r-.5)+.22*(fiber-.5));
                n=normalize(n+detail*(grain.rgb-.5)*.18);
                float lightness=max(base.g,base.r);
                float3 dye=lerp(_IslandScale.rgb,_IslandAccent.rgb,smoothstep(.36,.85,lightness));
                base=lerp(base,dye*(.1+lightness*1.12),_IslandScale.w*(.077+.53*leaf));
                float3 key=normalize(float3(-.54,.84,-.56));
                float diffuse=saturate(dot(n,key)*.62+.38);
                float edge=1-saturate(dot(n,v));
                float rim=saturate(dot(n,normalize(float3(.73,.75,.42))));
                float spec=saturate(dot(n,normalize(key+v)));
                float3 col=base*(float3(.403,.461,.523)+float3(.84,.779,.639)*diffuse);
                col+=float3(.94,.81,.47)*(.21*pow(rim,3)+.135*pow(spec,22)+.052*pow(spec,7));
                col+=float3(.065,.145,.168)*edge*edge;
                col+=leaf*float3(.067,.085,.002)*saturate(n.y);
                float cavity=smoothstep(.24,.92,i.pigment.a);
                col*=lerp(float3(.49,.51,.56),float3(1.064,1.055,1.024),cavity);
                if(_Anatomy.z>.5)
                {
                    float3 socket=(float3(abs(p.x),p.yz)-float3(.58,.112,-.92))*float3(3.7,5,3.05);
                    col+=float3(.155,.107,.017)*exp2(-dot(socket,socket))*_Gaze.w;
                }
                float aura=_Aura.w*(.038+.51*edge*edge);
                col=lerp(col,_Aura.rgb,aura*.74)+_Aura.rgb*(aura*.41);
                float3 breath=p-float3(0,-.346,-2.178);
                col+=_Aura.rgb*(_Flex.z*_Flex.z)*exp2(-2.68*dot(breath,breath))*.49;
                if(_Coat.w>0)
                {
                    float luma=dot(col,float3(.30,.56,.14));
                    float lines=1-smoothstep(.016,.085,abs(field.r-.5));
                    float3 stain=_Coat.rgb*(.27+1.06*luma);
                    if(_Pattern==2) stain+=float3(.43,.71,1)*(.54*smoothstep(.4,.82,field.a)+edge*edge*.53+lines*.14);
                    else if(_Pattern==4) stain+=float3(.63,.48,1)*lines;
                    else if(_Pattern==5) stain*=.48+.63*field.a+.63*lines;
                    else stain+=float3(1,.58,.17)*(.64*lines+.58*edge*edge);
                    col=lerp(col,stain,saturate(_Coat.w*.75));
                }
                if(_Cornea>.5) col=Amber(i.uv,sign(p.x));
                col=KeepAtmosphere(col,i.view,n);
                col=lerp(col,float3(1,.98,.76),_Flash);
                #if !defined(UNITY_COLORSPACE_GAMMA)
                col=SRGBToLinear(max(0,col));
                #endif
                return half4(col,1);
            }
            ENDHLSL
        }
    }
}
