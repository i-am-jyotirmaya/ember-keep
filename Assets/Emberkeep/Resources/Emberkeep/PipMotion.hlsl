// UV0.x is the FacePart attribute in Emberkeep.blend. The remaining
// components carry a closed-mouth corrective shape in local space.
float2 PipTurn(float2 p, float radians)
{
    float s,c;
    sincos(radians,s,c);
    return float2(c*p.x-s*p.y,s*p.x+c*p.y);
}

void PipPose(inout float3 p, inout float3 n, float4 shape, float tip)
{
    float clock = _Look.w;
    float shut = _Actor.x, intent = _Actor.y, worry = _Actor.z;
    float closeMouth = _Act.x, fold = _Act.y, sting = _Act.z, step = _Act.w;
    float joy=_Sight.z;
    bool seated=_Sight.w>.5;
    if (tip>0)
    {
        // Only the soft ends follow the breeze. Keep roots sewn to the
        // silhouette and delay the distal locks behind the heavier brush.
        float phase=clock*5.2+3*p.y+5*p.x-2.8*tip;
        float lift=tip*(.012+.016*step+.013*sting);
        p.yz+=lift*float2(sin(phase)+.42*sin(1.71*phase),cos(phase*.79));
        n.yz=PipTurn(n.yz,4*lift*sin(phase));
    }
    if (_Actor.w > 2.5)
    {
        // The root follows the pelvis. The tip trails the turn of the brush.
        float end = smoothstep(.06,.96,-p.x);
        p.yz += end * float2(.078*sin(5*clock-3*end)+.084*step-.065*fold,
                            .155*sin(3.6*clock-2.5*end)+.076*sting);
        return;
    }
    bool fittings = _Actor.w > 1.5;
    float region = fittings ? 1 : shape.x;
    if (region == 0 || region == 15) return; // Body and port glove.
    if (region == 14)
    {
        float pin=smoothstep(-.015,.184,p.z);
        p=lerp(p,mul(_Seat,float4(p,1)).xyz,pin);
        n=lerp(n,mul((float3x3)_Seat,n),pin);
        return;
    }
    if (region == 12)
    {
        // Flex between shoulder and wrist. During a catch the same paw
        // lets go of the tiller and follows the shaft of the net.
        float elbow = smoothstep(.17,.34,abs(p.x))*(1-smoothstep(.13,.35,p.z));
        if (seated && p.x<0) elbow*=1-smoothstep(-.219,-.053,p.z);
        p.y += elbow*(.021*sin(clock*4.3+sign(p.x))-.042*intent+.048*sting);
        if (p.x>0) p += _Reach.xyz*(_Reach.w*smoothstep(.02,.397,p.z));
        return;
    }
    float side = sign(p.x);
    if (region == 2)
    {
        float3 base = float3(side*.22,.727,-.105);
        float freeEnd = smoothstep(.73,1.05,p.y);
        float twitch = pow(saturate(cos(clock*2.8+side*1.8)),28)*sin(clock*15);
        float tilt = -side*freeEnd*(.91*fold+.16*twitch+.054*sin(clock*4+side)
            +.035*sin(clock*6.1-3*freeEnd+side)-.105*joy);
        p.xy = base.xy+PipTurn(p.xy-base.xy,tilt);
        n.xy = PipTurn(n.xy,tilt);
        p.z -= freeEnd*(.17*fold+.035*sin(clock*3.7+side));
    }
    else if (region == 5)
    {
        // Opposing brow slopes read as concentration and distress.
        float inner = 1-smoothstep(.045,.225,abs(p.x));
        p.y += (.013-.096*inner)*intent+(.079*inner-.045)*worry-.027*shut+.023*joy;
        p.z += .021*intent+.012*shut;
    }
    else if (region == 3 || region == 4 || region == 6 || region == 13)
    {
        // Move the painted iris and its highlights over a curved cornea.
        // Pin the rim. Sweep both lash lines onto the same arc for a blink.
        float2 radii=seated?float2(.102,.108):float2(.092,.099);
        float u = (abs(p.x)-.148)/radii.x;
        float v = (p.y-.618-.007*u+.004*u*u)/radii.y;
        if (region == 3 || region == 6)
        {
            float2 shift = _Sight.xy*float2(side,1)*(1-smoothstep(.42,1,length(float2(u,v))));
            float2 uv = float2(u,v)+shift;
            p.z -= dot(shift,float2(.052,.013))+.042*(dot(uv,uv)-u*u-v*v);
            p.x += side*radii.x*shift.x;
            p.y += radii.y*shift.y+.007*shift.x-.004*(uv.x*uv.x-u*u);
            u = uv.x;
            v = uv.y;
            if (region == 6) p.z -= .042*shut;
        }
        float lid = .6-.4*clamp(u,-1,1);
        float squint = saturate(intent*.6*lid+joy*.17);
        float arc = .615+.009*u+(.021*sting-.011+.029*joy)*(1-u*u);
        if (region == 4 || region == 13)
        {
            float edge = sqrt(saturate(1-u*u))*(region == 4 ? 1 : -1);
            p.y += (arc-(.618+.007*u-.004*u*u+radii.y*edge))*lerp(squint,1.,shut);
            p.z += .051*shut*(1-saturate(u*u))+.006*intent;
        }
        else
        {
            p.y = lerp(p.y,arc,lerp(squint,.995,shut));
            p.z -= shut*.019;
        }
    }
    else if (region >= 7 && region <= 11)
    {
        p += closeMouth*shape.yzw;
        float corner = smoothstep(.046,.158,abs(p.x));
        p.y += corner*(.022*joy-.037*worry-.018*sting);
        p.x *= 1+.082*joy-.12*worry;
        p.x *= 1-.10*sting;
    }

    // The cap and outfit fittings share this pivot with the skull.
    float3 joint = float3(0,.334,.01);
    p -= joint;
    p.xy = PipTurn(p.xy,_Look.z);
    n.xy = PipTurn(n.xy,_Look.z);
    p.yz = PipTurn(p.yz,_Look.y);
    n.yz = PipTurn(n.yz,_Look.y);
    p.zx = PipTurn(p.zx,_Look.x);
    n.zx = PipTurn(n.zx,_Look.x);
    p += joint;
}
