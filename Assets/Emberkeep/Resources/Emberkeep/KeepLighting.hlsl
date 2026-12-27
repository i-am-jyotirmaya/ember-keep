#ifndef EMBERKEEP_LIGHTING
#define EMBERKEEP_LIGHTING
// KeepLighting.Bake packs 12 panoramas vertically. The light field spans
// the carriage rail and flight lane, independent of camera shake and pan.
TEXTURE2D(_KeepProbes);
SAMPLER(sampler_KeepProbes);
float _KeepQuality, _KeepSky;

half3 KeepProbe(float3 view)
{
    float3 world=GetCameraPositionWS()-view;
    float2 location=saturate(world.xy/max(10,world.z)*float2(.58,1.2)+.5);
    float2 probe=(float2(.5,_KeepSky*36+32.5)+location*float2(4,2))/float2(64,432);
    return SAMPLE_TEXTURE2D(_KeepProbes,sampler_KeepProbes,probe).rgb;
}

half3 KeepReflection(half3 direction)
{
    float2 uv=float2(32,16+_KeepSky*36)+direction.xy*float2(31,15);
    return SAMPLE_TEXTURE2D(_KeepProbes,sampler_KeepProbes,uv/float2(64,432)).rgb;
}

// A line source in the same 900-unit plane as the projected combat.
// Approximate the broad illumination with chords, leaving the fine
// branches to the emissive Canvas pass. No additional lights or cameras.
int _KeepArcLightCount;
float4 _KeepArcLines[3], _KeepArcColors[3];

half3 ArcLight(float3 view, half3 normal)
{
    if(_KeepArcLightCount==0 || unity_OrthoParams.w>.5) return 0;
    float4 clip=TransformWorldToHClip(GetCameraPositionWS()-view);
    float2 uv=.5+.5*clip.xy/clip.w*float2(1,-_ProjectionParams.x);
    float2 p=900*uv*float2(_ScaledScreenParams.x/_ScaledScreenParams.y,1);
    half3 light=0;
    for(int i=0;i<_KeepArcLightCount;i++)
    {
        float4 chord=_KeepArcLines[i];
        float2 delta=chord.zw-chord.xy;
        float f=saturate(dot(p-chord.xy,delta)/max(1,dot(delta,delta)));
        float2 toLight=chord.xy+delta*f-p;
        float range=dot(toLight,toLight);
        float3 direction=normalize(float3(toLight.x,-toLight.y,-42));
        half wrap=saturate(.52+.48*dot(normal,direction));
        float4 tint=_KeepArcColors[i];
        light+=tint.rgb*tint.w*(.17+.52*wrap)*exp2(-range*.000115);
    }
    return min(light,.85);
}

half3 KeepAtmosphere(half3 color,float3 view,half3 normal)
{
    color+=ArcLight(view,normal)*(.54+.54*color);
    if(_KeepQuality<1.5) return color;
    half3 sky=KeepProbe(view);
    // The cool skylight wraps down the shadow side of the sculpted forms.
    half wrap=saturate(.58+.42*normal.y);
    color*=1+(sky-.54h)*(.12h+.15h*wrap);
    color+=sky*half3(.025,.034,.047)*wrap;
    // Haze only beyond the foreground. Keep the lead dragon's face clear.
    half fog=smoothstep(17,68,-view.z);
    return lerp(color,sky,fog*.23h);
}
#endif
