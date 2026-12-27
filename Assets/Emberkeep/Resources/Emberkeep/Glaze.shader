Shader "Emberkeep/Glaze"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        _Patina ("Stone, flecks, grain, moss", 2D) = "gray" {}
        [HideInInspector] _Festival ("Seasonal dressing", Float) = 0
        _Scutes ("Scale relief and wing veins", 2D) = "gray" {}
        _Anatomy ("Wing, eyes, crown, tail", Vector) = (0,0,0,0)
        _Gaze ("Eye light and lid", Vector) = (0,0,0,0)
        _Iris ("Dragon pupil travel", Vector) = (0,0,0,0)
        [HideInInspector] _IslandScale ("Island scales", Vector) = (0,0,0,0)
        [HideInInspector] _IslandAccent ("Island highlights", Vector) = (0,0,0,0)
        _Fleece ("Pip combed fur", 2D) = "gray" {}
        _Actor ("Blink, intent, worry, part", Vector) = (0,0,0,0)
        _Look ("Head angles and clock", Vector) = (0,0,0,0)
        _Act ("Jaw, ear fold, flinch, stride", Vector) = (0,0,0,0)
        _Sight ("Pip eye travel", Vector) = (0,0,0,0)
        _Reach ("Glove offset and grip", Vector) = (0,0,0,0)
        _Breeze ("Silk time, wind, gust, enabled", Vector) = (0,0,0,0)
        _Filigree ("Engraved fittings", Float) = 0
        _Plume ("Elemental plumage", 2D) = "white" {}
        _Breed ("Shell material", Float) = 0
        _HenStep ("Stride, movement, alert, blink", Vector) = (0,0,0,0)
        _HenPose ("Peck, flap, glint, enabled", Vector) = (0,0,0,0)
        [Enum(Scale,0,Stone,1,Timber,2,Brass,3,Feather,4)] _Finish ("Surface", Float) = 0
        _Coat ("Condition and pulse", Vector) = (0,0,0,0)
        _Pattern ("Condition pattern", Float) = 0
        _Aura ("Element light", Vector) = (0,0,0,0)
        _Flash ("Hit", Range(0,1)) = 0
        _Rim ("Rim light", Range(0,1)) = 0.8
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
            #include "KeepLighting.hlsl"
            TEXTURE2D(_KeepRelief);
            SAMPLER(sampler_KeepRelief);
            TEXTURE2D(_KeepShadows);
            SAMPLER(sampler_KeepShadows);
            TEXTURE2D(_Patina);
            SAMPLER(sampler_Patina);
            TEXTURE2D(_Scutes);
            SAMPLER(sampler_Scutes);
            TEXTURE2D(_Fleece); SAMPLER(sampler_Fleece);
            TEXTURE2D(_Plume);
            SAMPLER(sampler_Plume);
            CBUFFER_START(UnityPerMaterial)
                float4x4 _HideSpace, _Seat;
                float4 _HenPose, _HenStep;
                float4 _Actor, _Look, _Act, _Sight, _Breeze, _Reach;
                float4 _Flex;
                float4 _Track, _Footprints;
                float _Penumbra;
                float _Breed, _Realm, _Festival;
                float4 _Anatomy, _Gaze, _Iris;
                float4 _IslandScale, _IslandAccent;
                float4 _Tint, _Aura, _Coat;
                float _Pattern, _Filigree;
                float _Rim;
                float _Flash, _Finish;
            CBUFFER_END
            #include "PipMotion.hlsl"
            #include "HenMotion.hlsl"
            struct Attributes
            {
                float3 position : POSITION;
                float3 normal : NORMAL;
                half4 color : COLOR;
                float4 pose : TEXCOORD0;
                float4 groom : TEXCOORD1;
            };
            struct Surface
            {
                float4 pos : SV_POSITION;
                float3 normal : TEXCOORD0;
                float3 view : TEXCOORD1;
                half4 ink : COLOR;
                float3 local : TEXCOORD2;
                float3 hide : TEXCOORD3;
                float3 fiber : TEXCOORD4;
            };
            Surface Vert(Attributes i)
            {
                Surface o;
                float3 local = i.position;
                o.hide = _HideSpace[3][3]>.5 ? mul(_HideSpace,float4(i.position,1)).xyz : i.position;
                if (_Anatomy.x>.5)
                {
                    // Delay the tips and the soft trailing edge behind the
                    // stronger wing bones without moving the shoulder seam.
                    float span=smoothstep(.84,3.85,abs(o.hide.x));
                    float web=1-smoothstep(-1.2,1.1,local.y);
                    local.y-=span*(.27*_Flex.x+.07*_Flex.y);
                    local.z+=span*(.20+.22*web)*(_Flex.y-.43*_Flex.x);
                }
                if (_Anatomy.y>.5)
                {
                    // Iris, slit and catchlight share the cornea mesh. Slide
                    // them together on its slope and pin the rim under the lids.
                    float offset=abs(local.x)-.44;
                    float inset=1-smoothstep(.065,.22,abs(offset));
                    inset*=1-smoothstep(.031,.112,abs(local.y-.39*offset));
                    float2 shift=_Iris.xy*inset;
                    local.xy+=shift;
                    local.z+=.50*sign(local.x)*shift.x;
                }
                if (_Anatomy.w>.5)
                {
                    // A travelling wave down the tail lags the heavier root.
                    float dist=length(local);
                    float wave=smoothstep(.48,2.91,dist)*(.65+.35*_Flex.z);
                    local.y+=.265*wave*sin(3.7*_Flex.w-1.56*dist+local.x*.45);
                    local.z+=.235*wave*cos(3.7*_Flex.w-1.31*dist);
                }
                // The upper pennant is sewn to the staff along x=0.
                if (_Finish==1 && local.y>2.70 && local.x>.025)
                {
                    float wave=local.x*10-_Time.y*4;
                    local.y+=.074*local.x*sin(wave);
                    local.z+=.115*local.x*cos(wave);
                }
                if (_HenPose.w > .5) HenMotion(local,i.normal,i.pose);
                o.fiber=float3(i.groom.xy,i.groom.z>=1 && i.groom.z<=2 ? 1 : 0);
                if (_Actor.w > .5) PipPose(local,i.normal,i.pose,i.groom.w);
                // Phase lags along the cloth. Pin the knot, let the bias-cut
                // hems curl, and carry the surface normals along the folds.
                if (_Breeze.w > .5)
                {
                    float lower = i.color.a < .992 ? 1 : 0;
                    float k = 1.02+.24*lower;
                    float t = max(0,.012-local.x)*k;
                    float wind = _Breeze.y, gust = _Breeze.z;
                    float3 freq = float3(7.45,3.22,14.8);
                    float3 phase = freq*t - float3(5.8,2.74,11.3)*_Breeze.x
                        + float3(.82,1.05,-1.55)*lower;
                    float3 s,c;
                    sincos(phase,s,c);
                    float gain = (1-.43*lower)*(1+.24*abs(wind));
                    float3 amp = float3(.089,.058,.016)*gain;
                    float bend = .075*abs(wind)+.115*gust;
                    float2 wave = float2(dot(amp,s)+bend,.057*c.x+.024*s.z);
                    float2 slope = float2(dot(amp*freq,c),-.057*freq.x*s.x+.024*freq.z*c.z);
                    float weight = t*t*(1.88-.88*t);
                    float dw = t*(3.76-2.64*t);
                    float edge = local.y-(.208-.175*lower)*t;
                    float curl = .54*c.z;
                    wave.y+=edge*curl;
                    slope.y-=edge*.54*freq.z*s.z+(.208-.175*lower)*curl;
                    float pull = .034+.041*c.y-.042*wind+.055*gust;
                    i.normal.y-=i.normal.z*weight*curl;
                    i.normal.x=(i.normal.x+k*dot(i.normal.yz,dw*wave+weight*slope))
                        /(1-k*(dw*pull-weight*.041*freq.y*s.y));
                    local.x+=weight*pull;
                    local.yz+=weight*wave;
                }

                float3 p = TransformObjectToWorld(local);
                o.pos = TransformWorldToHClip(p);
                o.normal = TransformObjectToWorldNormal(i.normal);
                o.view = GetWorldSpaceViewDir(p);
                o.ink = i.color;
                // Regrade only the original skin. Hand-modeled island wings
                // and tails already carry pigment, as do eyes and ivory fangs.
                if (_IslandScale.w > 0 && _Anatomy.x + _Anatomy.y + _Anatomy.w < .5)
                {
                    float value = max(i.color.r,max(i.color.g,i.color.b));
                    float chroma = value-min(i.color.r,min(i.color.g,i.color.b));
                    float3 dye = lerp(_IslandScale.rgb,_IslandAccent.rgb,smoothstep(.58,.98,value));
                    float3 pigmented = dye * (value * 1.18 + .08);
                    float preserve = smoothstep(.76,.97,value)*(1-smoothstep(.11,.41,chroma));
                    o.ink.rgb = lerp(i.color.rgb,pigmented,_IslandScale.w*(1-preserve));
                }
                o.local = i.position;
                return o;
            }
            float2 Lantern(float3 p,float index)
            {
                // Wall coordinates mirror the two shelf heights in SeasonalDeck.
                bool low=abs(index-3*round(index/3))<.5;
                float side=1-4*frac(index*.5);
                float x=2.21*index+(low?.98:-.116)*side;
                float2 d=float2(p.x-x,_Finish==2?(p.z-11.48)*.69:p.y+(low?2.91:2.32));
                float light=exp2(-3.75*dot(d,d))*(.88+.08*sin(_Time.y*7.2+x));
                float shadow=0;
                if(_Finish==1)
                {
                    float3 delta=(p-float3(x,low?-3:-2.42,11.78))*float3(3.3,9,3.45);
                    shadow=.75*exp2(-dot(delta,delta));
                }
                return float2(light,shadow);
            }
            half4 Pixel(Surface i) : SV_Target
            {
                float3 n = normalize(i.normal), v = normalize(i.view);
                float3 l = normalize(float3(-.57,.84,-.52));
                float3 albedo = i.ink.rgb;
                float3 p = i.local;
                float energy=0;
                float gloss = .115;
                float rimGain = .33;
                float snowCover=0;
                half baked=1;
                if (_Finish == 1)
                {
                    gloss=.018;
                    // Project the same stone grain over the caps, sides and faces.
                    float3 w = pow(abs(n),4);
                    w /= max(.001,w.x+w.y+w.z);
                    float3 uv = p*.64;
                    float4 stone = SAMPLE_TEXTURE2D(_Patina,sampler_Patina,uv.zy)*w.x
                        + SAMPLE_TEXTURE2D(_Patina,sampler_Patina,uv.xz)*w.y
                        + SAMPLE_TEXTURE2D(_Patina,sampler_Patina,uv.xy)*w.z;
                    float neutral = 1-smoothstep(.18,.44,abs(albedo.r-albedo.b)+abs(albedo.g-albedo.r));
                    // Dressed edges and cut faces gather lichen, while the
                    // slate, gold embroidery and foliage retain their colors.
                    neutral*=smoothstep(.24,.54,albedo.g)*smoothstep(.28,.54,albedo.r);
                    float wet = saturate(.5+1.6*(stone.r-.5)+.22*n.y);
                    float moss = smoothstep(.66,.87,stone.a+.24*wet+.08*n.y-.13)*neutral;
                    float4 pits = SAMPLE_TEXTURE2D(_Patina,sampler_Patina,p.xy*1.45+p.z*.22);
                    float wear = smoothstep(.49,.8,stone.r*.62+pits.g*.38);
                    albedo *= .61+stone.r*.51+stone.g*.23+.10*pits.a;
                    albedo *= lerp(float3(.87,.89,.95),float3(1.12,1.07,.94),wear);
                    albedo *= 1-.26*smoothstep(.77,.92,pits.g);
                    moss = saturate(moss*.80+.11*smoothstep(.59,.79,stone.a)*neutral);
                    n=normalize(n+float3(pits.g-.5,pits.r-.5,.0)*.19);
                    albedo = lerp(albedo,float3(.30,.38,.15)*(.37+stone.g*1.2+stone.r*.45),moss);
                    n = normalize(n+float3(stone.g-.5,stone.r-.5,stone.a-.5)*.41);
                    if(_KeepQuality>.5 && p.y<0)
                    {
                        half4 light=SAMPLE_TEXTURE2D(_KeepShadows,sampler_KeepShadows,
                            float2(.5+p.x/34,(p.y+3.8)/1.75));
                        baked=light.r;
                        albedo*=1-light.b*half3(.32,.24,.38);
                    }
                    if(_KeepQuality>1.5)
                    {
                        // Wrap the cut-stone trim over the coping and towers.
                        // Explicit gradients keep the mip level continuous at the fold.
                        float2 tile=float2(p.x*.29+p.z*.09,p.y*.62+p.z*.39);
                        half4 cut=SAMPLE_TEXTURE2D_GRAD(_KeepRelief,sampler_KeepRelief,
                            float2(tile.x,.006+frac(tile.y)*.488),ddx(tile)*float2(1,.488),ddy(tile)*float2(1,.488));
                        half weight=.28h+.72h*neutral;
                        half2 slope=(cut.rg-.5h)*weight;
                        n=normalize(n+float3(slope.x,slope.y*(1-abs(n.y)),slope.y*abs(n.y))*.74);
                        albedo*=1+weight*((cut.b-.53h)*.49h-.42h*cut.a);
                        gloss+=.045h*cut.b;
                    }
                    if (_Festival==1)
                    {
                        // Snow gathers on ledges and shingles. Vertical mortar
                        // stays legible even when the coping is buried.
                        float settle=n.y+.26*(stone.a-.5)+.17*(pits.a-.5);
                        snowCover=smoothstep(.35,.79,settle);
                    }
                    if (_Festival==2)
                        albedo=lerp(albedo,float3(.38,.62,.23),.69*moss);
                    rimGain = .085;
                }
                else if (_Finish == 2)
                {
                    // Pick a different knot and split pattern on each plank.
                    float board=floor(p.x/.68+.5);
                    float seed=frac(sin(board*13.57)*845.23);
                    float2 woodUV=float2((p.x-board*.68)*.49+seed,p.z*.243+seed*4.7);
                    // Warp each board’s growth lines around an offset knot.
                    float2 knot=float2(p.x-board*.68-(seed-.5)*.39,(p.z-9.72-1.44*frac(seed*7.19))*.43);
                    float rings=length(knot);
                    float swirl=exp2(-90*rings*rings);
                    woodUV.x+=.052*swirl*clamp(knot.x*27,-1.,1.);
                    float4 timber = SAMPLE_TEXTURE2D(_Patina,sampler_Patina,woodUV);
                    float4 grooves = SAMPLE_TEXTURE2D(_Patina,sampler_Patina,woodUV*float2(1.23,.73)+.34);
                    float grain = timber.b*.68+grooves.b*.32;
                    float crease=1-smoothstep(.19,.4,grain);
                    float bleach=smoothstep(.48,.82,grooves.r+.27*(timber.g-.5));
                    albedo *= (.38+1.08*grain+.21*timber.r)*float3(.97,1.04,1.12);
                    albedo=lerp(albedo,float3(.84,.69,.52),bleach*.23);
                    albedo *= 1-.35*crease-.26*swirl*(.63+.37*cos(rings*186));
                    albedo *= 1-.37*(1-smoothstep(.008,.036,rings));
                    float seam=smoothstep(.39,.5,abs(p.x/.68-board));
                    albedo*=1-.24*seam;
                    float damp=smoothstep(10.62,11.64,p.z+.45*(grooves.a-.5));
                    albedo=lerp(albedo,float3(.21,.29,.10),damp*smoothstep(.59,.82,timber.a)*.76);
                    albedo*=1-.44*damp;
                    if (_Festival==1)
                    {
                        // A scuffed lane between drifts, with two compressed
                        // wheel ruts. Carry the pattern across plank seams.
                        float4 powder=SAMPLE_TEXTURE2D(_Patina,sampler_Patina,p.xz*float2(.27,.58));
                        float wind=.16*sin(2.13*p.x)+.23*sin(3.79*p.x+p.z);
                        float ridge=abs(p.z-9.87+.38*(powder.r-.5)+wind);
                        float rut=1-smoothstep(.035,.15,abs(ridge-.27));
                        float coverage=.51+.31*smoothstep(.15,.91,ridge)+.72*(powder.a-.5)
                            +.10*(timber.g-.5)+.1*seam-.07*rut+.15*sin(p.x*3.7-p.z);
                        snowCover=smoothstep(.24,.74,coverage)*(.99-.075*rut);
                    }
                    n=normalize(n+float3(.68*(grain-.5),.0,.17*(timber.g-.5)));
                    rimGain = .05;
                    gloss = .035;
                    if(_KeepQuality>.5)
                    {
                        half4 light=SAMPLE_TEXTURE2D(_KeepShadows,sampler_KeepShadows,
                            float2(.5+p.x/34,(p.z-8)/4.5));
                        baked=light.g;
                        // Pressed wheel tracks collect dust along worn edges.
                        albedo*=1-light.a*half3(.31,.29,.22);
                        if(_KeepQuality>1.5)
                        {
                            half4 plank=SAMPLE_TEXTURE2D(_KeepRelief,sampler_KeepRelief,
                                float2(p.x/3.4+seed*.14,.51+saturate((p.z-8)/4.5)*.48));
                            float bevel=(p.x/.68-board)*seam;
                            n=normalize(n+float3((plank.r-.5)*.49+bevel*.6,0,(plank.g-.5)*.45));
                            albedo*=1+.42*(plank.b-.53)-.38*plank.a;
                            gloss+=.06*light.a;
                        }
                    }
                }
                else if (_Finish == 5)
                {
                    // The molded drifts and blossoms have painted gradients.
                    float grain=SAMPLE_TEXTURE2D(_Patina,sampler_Patina,p.xy*1.37+p.z*.86).g;
                    albedo*=.91+.16*grain;
                    if (_Festival==1)
                        albedo*=float3(.83,.90,.96)*(.968+.043*sin(p.x*6.36+p.z*7.2));
                    rimGain=.11;
                    gloss=.045;
                }
                else
                {
                    float3 weave = _Finish == 0 ? i.hide : p;
                    float2 uv = weave.xy+weave.z*float2(.32,.61);
                    float4 surface = SAMPLE_TEXTURE2D(_Patina,sampler_Patina,uv*.82);
                    if (_Finish == 3)
                    {
                        float band = saturate(2.5*(albedo.g-albedo.r))*saturate(2*albedo.b);
                        float brass = saturate(2*(albedo.r-albedo.b));
                        float grain = SAMPLE_TEXTURE2D(_Patina,sampler_Patina,float2(p.x+p.y,p.z*7)).b;
                        albedo *= .73+.30*surface.r+.14*surface.g+.12*grain;
                        albedo += brass*float3(.12,.067,.016)*smoothstep(.24,.59,abs(n.y));
                        n=normalize(n+float3(surface.r-.5,grain-.5,surface.g-.5)*.099);
                        // A cool reflected sky above the horizon on the turned barrel.
                        float bounce=smoothstep(-.21,.19,reflect(-v,n).y);
                        albedo+=lerp(float3(.048,.022,.013),float3(.047,.094,.168),bounce)*(.84-.43*brass);
                        gloss = .27+.24*brass;
                        rimGain = .48;
                        energy = band*1.6;
                    }
                    else if (_Finish == 0)
                    {
                        // The creases flow over the cheek and down the ribs.
                        float2 skin = weave.xy+weave.z*float2(.39,.24);
                        skin.y += .105*cos(weave.x*2.65)+.08*sin(weave.z*3);
                        skin += (surface.ra-.5)*.088;
                        float4 hide;
                        float ivory = smoothstep(.41,.75,albedo.g)*smoothstep(.54,.85,albedo.r);
                        float scales = (1-ivory)*(1-_Anatomy.x)*(1-_Anatomy.y);
                        // Denser, finer relief on the face than on the trunk.
                        if (_Anatomy.z>.5)
                            skin*=1.68;
                        hide=SAMPLE_TEXTURE2D(_Scutes,sampler_Scutes,skin*float2(.67,.84));
                        float2 relief = hide.rg-.5;
                        float3 grad = float3(relief,.39*relief.x+.24*relief.y);
                        n = normalize(n+grad*scales*.56+(surface.rgb-.5)*.052);
                        float vein = (hide.a-.5)*_Anatomy.x;
                        albedo *= 1+.68*scales*(hide.b-.59)+.19*vein+.16*(surface.r-.5);
                        float light = smoothstep(.58,.86,surface.a);
                        energy = (.046+.12*light+.19*scales*smoothstep(.64,.88,hide.b))*(1-ivory);
                        gloss = .114+.088*ivory+.07*light;
                        rimGain = .54;
                    }
                    else
                    {
                        // UV1 follows the comb direction, independent of the
                        // mouth corrective shape and the moving ear/cheek tips.
                        if (i.fiber.z>.5 && _Sight.w>.5)
                        {
                            half3 silk=SAMPLE_TEXTURE2D(_Fleece,sampler_Fleece,i.fiber.xy).rgb-.5h;
                            albedo*=1+.31*silk.r+.14*silk.b;
                            n=normalize(n+float3(.07*silk.g,.21*silk.g,.06*silk.r));
                            gloss=.048+.034*silk.b;
                            rimGain=.69;
                        }
                        else
                        {
                            float2 flow=float2(uv.x+.14*sin(uv.y*13),uv.y);
                            float4 strands=SAMPLE_TEXTURE2D(_Patina,sampler_Patina,flow*float2(3.1,.48));
                            albedo *= .78+.13*surface.g+.30*strands.g;
                            n=normalize(n+float3(strands.g-.5,.5-strands.b,strands.r-.5)*.26);
                            energy=.72*smoothstep(.3,.91,albedo.b);
                            rimGain=.57;
                            gloss = .058;
                        }
                    }
                }
                float edge = 1-saturate(dot(n,v));
                float facing = saturate(.48+.52*dot(n,l));
                float3 sky = lerp(float3(.49,.39,.51),float3(.80,.78,.93),n.y*.5+.5);
                float3 col = albedo*(sky*.74+float3(.66,.59,.48)*facing*facing);
                col += float3(.048,.037,.068)*(1-facing);
                float shine = saturate(dot(n,normalize(l+v)));
                col += float3(1,.86,.69)*gloss*(.58*pow(shine,42)+.48*pow(shine,9));
                float rim = saturate(dot(n,normalize(float3(.64,.62,.51))));
                col += float3(1,.72,.37)*pow(rim,3)*_Rim*rimGain;
                col += float3(.13,.24,.32)*edge*edge*saturate(-n.x+.2)*rimGain;
                col=KeepAtmosphere(col,i.view,n);
                if(_KeepQuality>2.5 && (_Finish==3 || _Finish==2))
                {
                    half3 skyReflection=KeepReflection(reflect(-v,n));
                    col+=skyReflection*gloss*(.16+.35*edge*edge);
                }
                col*=lerp(half3(.14,.17,.22),half3(1,1,1),baked);
                if ((_Finish==1 || _Finish==2) && _Realm>.5)
                {
                    // Keep the stone in the same light as the painted sky.
                    // The downward-facing blocks stay cooler than the coping.
                    bool frost=_Realm==1 || _Realm==4 || _Realm==6;
                    bool dusk=_Realm==2 || _Realm==7;
                    float3 shade=frost?float3(.68,.81,1.04):dusk?float3(.8,.59,.88):float3(.85,.94,.83);
                    col*=lerp(shade,float3(1,.96,.93),facing*facing*.72);
                    if (frost && _Finish==1 && p.z>8)
                    {
                        float snow=smoothstep(.53,.96,n.y)*smoothstep(.38,.73,i.ink.r);
                        col=lerp(col,float3(.83,.93,1)*(.73+.33*facing),snow*.88);
                    }
                    if (dusk)
                        col+=float3(.33,.113,.04)*pow(saturate(.74*n.y-.62*n.x),3);
                }
                if (_Festival==1 && (_Finish==1 || _Finish==2))
                {
                    float3 winter=lerp(float3(.34,.52,.79),float3(.89,.947,1),
                        saturate(facing*facing+.18*n.y));
                    if (_Finish==2)
                        winter*=1-.20*smoothstep(10.65,11.56,p.z);
                    col=lerp(col*float3(.86,.92,1.07),winter,snowCover);
                }
                if (_Festival==3 && (_Finish==1 || _Finish==2))
                {
                    // Both adjacent pools reach past the stone's midpoint.
                    float index=floor(p.x/2.21);
                    float2 pool=Lantern(p,index)+Lantern(p,index+1);
                    col*=float3(.47,.39,.68);
                    col+=float3(.67,.22,.026)*pool.x*(.34+.66*saturate(n.y+.4));
                    col*=1-pool.y;
                }
                if (_Finish==2 && _Track.z>0)
                {
                    float x=p.x*_Track.w;
                    float2 d=(float2(x,p.z)-_Track.xy)*_Track.z;
                    float contact=dot(d*float2(.87,1.54),d*float2(.87,1.54));
                    float2 tires=float2(abs(d.x)-.47,d.y+.25);
                    float shade=.44*(1-smoothstep(.035,1,contact))+.39*(1-smoothstep(0,.10,dot(tires,tires)));
                    float4 dx=abs(_Footprints-x);
                    float bird=min(min(dx.x,dx.y),min(dx.z,dx.w));
                    float2 hen=float2(bird*1.86,(p.z-_Penumbra)*2.82)*_Track.z;
                    shade+=.54*(1-smoothstep(0,1,dot(hen,hen)));
                    col*=1-float3(1,.96,.82)*min(shade,.78);
                }
                if (_Breed > .5)
                {
                    // Project the curved face of the matching egg into the
                    // plumage. Clamp inside the shell to avoid its clear border.
                    float2 q=float2((p.x+.026)*2.55+.19*p.z,(p.y-.318)*3.57);
                    q/=max(1,length(q)*1.062);
                    float2 shellUV=.5+.5*q*float2(.705-.115*q.y,.935);
                    float3 shell=SAMPLE_TEXTURE2D(_Plume,sampler_Plume,shellUV).rgb;
                    #if !defined(UNITY_COLORSPACE_GAMMA)
                        shell=LinearToSRGB(shell);
                    #endif
                    float3 pigment=i.ink.rgb;
                    float pale=min(pigment.r,min(pigment.g,pigment.b));
                    float peak=max(pigment.r,max(pigment.g,pigment.b));
                    float feather=smoothstep(.53,.79,pale/max(.01,peak))*smoothstep(.12,.17,p.y);
                    float gleam=.2*pow(shine,14)+.15*edge*edge;
                    // Let the egg pigment follow the shaded feather tiers.
                    // Leave a lighter, warm patch around the eyes and beak.
                    float3 plume=shell*(.19+.35*facing+.45*peak+.058*_HenPose.z);
                    plume+=gleam*lerp(shell,1,.27);
                    float face=smoothstep(.061,.207,p.x)*smoothstep(.31,.436,p.y);
                    col=lerp(col,plume,feather*(.93-.54*face));
                }
                if (_Finish==0)
                {
                    // Cool occluded folds against sunlit gold edges. Let a
                    // little sky light through the thin outer flight feathers.
                    float3 shade=lerp(float3(.69,.68,.93),float3(1.08,1.06,1.02),facing);
                    col*=shade;
                    float backing=smoothstep(1.65,4.2,abs(i.hide.x))*_Anatomy.x;
                    float backlight=saturate(.21+n.y*.56+n.x*.27);
                    col+=albedo*(.09+.26*backing)*(.35+backlight);
                    col+=float3(.51,.68,1)*edge*edge*(.076+.21*backlight);
                    col+=float3(1,.79,.48)*pow(rim,5)*.22;
                }
                col = lerp(i.ink.rgb,col,i.ink.a);
                if (_Finish==5 && _Festival==3)
                {
                    float t=_Time.y+p.x*.15;
                    col+=float3(1,.67,.21)*(1-i.ink.a)*(.15+.07*sin(8*t)+.04*sin(17*t));
                }
                if (_Anatomy.z>.5)
                {
                    // Small pools of light above the cheekbones. Coordinates
                    // follow the skull and intensity falls with the eyelids.
                    float3 eye=float3(abs(p.x),p.yz)-float3(.46,.16,-.80);
                    eye*=float3(2.9,4.8,3.4);
                    col+=_Gaze.rgb*exp2(-dot(eye,eye)*1.3)*_Gaze.a*(.25+.17*_Flex.z);
                }
                if (_Anatomy.y>.5)
                    col+=(_Gaze.rgb+.45*col)*(.27+.145*_Flex.z)*smoothstep(.20,.65,max(i.ink.b,i.ink.g));
                if (_Filigree>.5)
                {
                    // A narrow glint travels along the polished edge. Only
                    // the stamped stones and runes pulse, never the full kit.
                    float jewel=1-smoothstep(.004,.024,abs(i.ink.a-240.0/255.0));
                    float glint=pow(saturate(cos(dot(p,float3(7,3,4))-_Time.y*1.4)),36);
                    col+=i.ink.rgb*(jewel*(.36+.14*sin(_Time.y*2.8+2*p.y))+.23*glint*edge);
                }
                float aura=_Aura.w*(energy+(_Finish==0?.43:.73)*edge*edge)*i.ink.a;
                col=lerp(col,_Aura.rgb,saturate(aura*.83));
                col+=_Aura.rgb*aura*.45;
                if(_Finish==0 && _Flex.z>0)
                {
                    // The charged breath throws light onto the jaw and fangs.
                    float3 mouth=i.hide-float3(0,.075,-2.08);
                    col+=_Aura.rgb*_Flex.z*_Flex.z*exp2(-2.4*dot(mouth,mouth))*.48;
                }
                // The condition is a wash on the moving mesh. Preserve the
                // original shading so facial features and fur stay visible.
                if (_Coat.w>0)
                {
                    float3 rest=_Finish==0 ? i.hide : p;
                    float2 uv=rest.xy+float2(.47,-.26)*rest.z;
                    float4 field=SAMPLE_TEXTURE2D(_Patina,sampler_Patina,uv*.59);
                    float light=dot(col,float3(.30,.56,.14));
                    float3 glaze=_Coat.rgb*(.30+1.06*light);
                    float band=pow(edge,2.4);
                    float veins=1-smoothstep(.018,.08,abs(field.r-.5));
                    if (_Pattern==2)
                    {
                        float frost=smoothstep(.41,.82,field.a+.18*n.y);
                        glaze+=float3(.44,.73,.95)*(.38*frost+band*.55+veins*.15);
                    }
                    else if (_Pattern==1)
                        glaze+=float3(1,.48,.07)*(veins*.52+.68*band+.16*field.r);
                    else if (_Pattern==3)
                        glaze+=float3(1,1,.61)*(.78*veins+band);
                    else if (_Pattern==4)
                    {
                        float bolt=1-smoothstep(.014,.07,abs(field.a-.43+.09*cos(uv.x*5+_Coat.w*6)));
                        glaze+=float3(.79,.44,1)*(.41*veins+.49*bolt+.72*band);
                    }
                    else
                        glaze*=.48+.63*field.a+.63*veins;
                    float wash=_Finish==0 ? .74*lerp(.28,1,i.ink.a) : .92;
                    if (_Actor.w==1) wash*=1-.58*smoothstep(.31,.51,p.y);
                    col=lerp(col,glaze,saturate(_Coat.w*wash));
                }
                col = lerp(col, float3(1,.98,.76), _Flash);
                #if !defined(UNITY_COLORSPACE_GAMMA)
                col = SRGBToLinear(max(0,col));
                #endif
                return half4(col*_Tint.rgb,1);
            }
            ENDHLSL
        }
    }
}
