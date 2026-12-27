// The coordinates ride with the smoke, not with the screen. Use the
// simulation clock for every layer so pause holds the entire shot still.
half4 Powder(float2 uv, int style, bool lit, half4 tint)
{
    float2 p=uv*2-1;
    float t=_Clock*(lit?3.9:.39);
    float2 drift=float2(.013*t,-.117*t);
    float2 sampleAt=p*.029+drift+style*float2(.119,.223);
    half2 roll=SAMPLE_TEXTURE2D(_Noise,sampler_Noise,sampleAt).rg-.5;
    float2 eddy=p*.072+.026*roll+drift*1.47;
    half detail=SAMPLE_TEXTURE2D(_Noise,sampler_Noise,eddy).b-.5;
    detail+=.48*(SAMPLE_TEXTURE2D(_Noise,sampler_Noise,eddy*2.39+drift).r-.5);
    half edge=1-smoothstep(.68,1,length(p));
    if(!lit)
    {
        // Preserve a soft boundary. Density, not just the tint, changes
        // between the milky frost, thin silk and coarse furnace smoke.
        half grain=style==5?.51:style==3?.18:.32;
        half density=.82-length(p+.33*roll)+grain*detail;
        if(style==1 || style==6)
            density-=.22*abs(sin(p.x*5+p.y*2+roll.g*2+t));
        half soft=smoothstep(-.08,.68,density)*edge;
        half light=.91+.18*roll.g+.16*detail+.1*p.y;
        return half4(tint.rgb*light,tint.a*soft);
    }

    float y=uv.y;
    float x=p.x+.38*roll.x*y;
    half heat=1.27-1.51*abs(x)-1.23*y+.6*detail;
    // Shape each flash inside the jet. The core is shared, while the tips
    // curl, separate or fracture without ever painting a solid decal.
    if(style==1)
    {
        float hook=x-.38*sin(y*5-t*.47)*y;
        heat=max(heat*.61,1.09-1.94*abs(hook)-.98*y+.41*detail);
    }
    else if(style==2)
    {
        float petal=abs(abs(x)-.65*sin(2.47*y));
        heat=max(heat*.72,1.03-2.91*petal-.94*y+.52*detail);
    }
    else if(style==3)
    {
        float rim=abs(abs(x)-.76*y);
        heat=max(1.19-3.24*abs(x)-y,1.05-4.8*rim-1.21*y)+.31*detail;
    }
    else if(style==4)
    {
        float threadDistance=x+.16*sin(18*y+1.6*t)+.11*sin(35*y-2.5*t);
        heat=max(heat*.64,1.25-4.7*abs(threadDistance)-.87*y+.22*detail);
    }
    else if(style==5)
    {
        float tongue=abs(abs(x+.18*roll.g)-.41*y);
        heat=max(heat,1.16-2.73*tongue-1.05*y+detail*.83);
    }
    else if(style==6)
    {
        float arc=.44*sin(y*6.05-t*.69);
        heat=max(heat*.62,1.08-2.68*abs(abs(x)-abs(arc)*y)-.91*y+.42*detail);
    }
    else if(style==7)
    {
        float fin=min(abs(x),abs(abs(x)-.84*y));
        heat=max(heat*.63,1.11-3.86*fin-y+.31*detail);
    }
    half3 fire=lerp(tint.rgb,half3(1,.97,.82),smoothstep(.34,.99,heat)*.86);
    return half4(fire,tint.a*edge*smoothstep(.038,.54,heat));
}

half4 PowderDetail(float2 uv, int mode, half4 tint)
{
    float2 p=2*uv-1;
    float2 a=abs(p);
    float r=length(p);
    float glow=saturate(1-r);
    float core=0;
    if(mode==9)
    {
        // Soft edges across a continuous strip. Widen the core by its
        // subpixel coverage on the far end instead of aliasing as it fades.
        float aa=clamp(fwidth(p.x),.08,1.0);
        float filament=1-smoothstep(.09,.34+.38*aa,a.x);
        return half4(lerp(tint.rgb,1,.29*filament),tint.a*(.38*exp2(-4*a.x*a.x)+.62*filament));
    }
    if(mode==10) // brass spark
        core=1-smoothstep(.06,.71,length(float2(1.6*p.x,.84*p.y)));
    else if(mode==11) // the shadow bites into a crescent
    {
        float cut=length(p-float2(.31,.21));
        core=(1-smoothstep(.65,.85,r))*smoothstep(.51,.69,cut);
    }
    else if(mode==12) // folded petal, vein and turned lip
    {
        float d=abs(p.x+.19*p.y*p.y);
        float leaf=length(float2(d*(1.27-.36*p.y),p.y*.89));
        core=(1-smoothstep(.62,.79,leaf))*(.72+.28*smoothstep(.0,.19,d));
        tint.rgb=lerp(tint.rgb,1,.54*(1-smoothstep(0,.15,d)));
    }
    else if(mode==13) // three crossing axes of a six-point crystal
    {
        float threadDistance=min(a.x,abs(.5*a.x-.866*a.y));
        core=(1-smoothstep(.038,.23,threadDistance))*(1-smoothstep(.62,.95,r));
    }
    else if(mode==14) // a changing thread of static
    {
        float threadDistance=p.x-.28*sin(p.y*6+_Clock*21)-.19*sin(p.y*11-_Clock*29);
        core=(1-smoothstep(.02,.29,abs(threadDistance)))*(1-smoothstep(.55,.97,a.y));
    }
    else if(mode==15)
    {
        float flicker=length(float2(p.x+.22*sin(4*p.y-_Clock*24),.81*p.y));
        core=(1-smoothstep(.1,.74,flicker))*(1-smoothstep(.69,.99,a.y));
    }
    else if(mode==16)
        core=1-smoothstep(.09,.34,min(a.x,a.y)+.31*max(a.x,a.y));
    else if(mode==17)
    {
        core=1-smoothstep(.54,.83,a.x+a.y);
        tint.rgb=lerp(tint.rgb,1,.56*smoothstep(-.02,.09,p.y-.6*p.x));
    }
    else if(mode==18) // expanding shock front, with a soft split in the rim
    {
        float arc=abs(r-.76);
        float light=.67+.33*sin(6*p.x+3*p.y+_Clock*13);
        return half4(lerp(tint.rgb,1,.29),tint.a*light*(1-smoothstep(.014,.167,arc)));
    }
    // The larger impact fragments have room for cut edges and facets.
    // Keep the brightest value on a ridge so the body keeps its colour.
    else if(mode==19 || mode==20)
    {
        bool feather=mode==19;
        float x=p.x+(feather?.31:.21)*(p.y*p.y-.4);
        float width=(feather?.61:.72)*sqrt(saturate(1-1.22*p.y*p.y));
        float vein=abs(x);
        float rib=abs(frac(3.1*(p.y-.51*vein))-.5);
        float notch=feather?.18*(1-smoothstep(.04,.21,rib)):.08*smoothstep(.6,.9,p.y);
        float edge=width-vein-notch;
        float mask=smoothstep(-.04,.12,edge)*(1-smoothstep(.76,.93,a.y));
        float ridge=1-smoothstep(.01,.11,vein);
        half3 body=tint.rgb*(.77+.23*smoothstep(-.1,.1,x)+.15*p.y);
        float lip=1-smoothstep(.02,.22,edge);
        float stripe=feather?.19*exp2(-32*rib*rib):.13*smoothstep(.2,.75,a.y);
        return half4(lerp(body,1,.67*ridge+.34*lip+stripe),tint.a*mask);
    }
    else // a long blue ice needle or a short rose-cut jewel
    {
        bool ice=mode==21;
        float d=a.x+(ice?max(.5*a.y,1.65*a.y-.75):a.y);
        float mask=1-smoothstep(.72,.92,d);
        half3 shadow=ice?half3(.046,.28,.72):half3(.61,.03,.18);
        half3 base=lerp(shadow,tint.rgb,.23+.77*smoothstep(-.18,.09,p.x));
        float cut=ice?p.y-.47*p.x:a.y-.51*a.x;
        float facet=.51*smoothstep(.14,.22,cut)+.18*smoothstep(.49,.71,d);
        float ridge=1-smoothstep(.012,.13,a.x);
        return half4(lerp(base,1,saturate(facet+.6*ridge)),tint.a*mask);
    }
    half3 ink=lerp(tint.rgb,1,saturate(core*glow)*.51);
    return half4(ink,tint.a*saturate(core+.34*glow*glow));
}
