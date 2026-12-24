// Flock.py encodes the HenPart and feather weights in UV0. The eye
// pieces use the final three components for a closed-lid shape instead.
void HenTurn(inout float2 p, inout float2 n, float2 pivot, float angle)
{
    float s,c;
    sincos(angle,s,c);
    float2 d=p-pivot;
    p=pivot+float2(c*d.x-s*d.y,s*d.x+c*d.y);
    n=float2(c*n.x-s*n.y,s*n.x+c*n.y);
}

void HenMotion(inout float3 p, inout float3 n, float4 shape)
{
    float region=shape.x;
    float peck=_HenPose.x;
    float flap=_HenPose.y*(1-.85*peck);
    float walk=_HenStep.y*(1-peck);
    float alert=_HenStep.z*(1-peck);
    float blink=_HenStep.w;
    float side=sign(p.z);
    float s,c;
    sincos(_HenStep.x,s,c);
    float bob=walk*s*s;
    float rise=.012*bob+.008*flap+.009*alert;

    if (region==4 || region==5)
    {
        // The standing foot slides backward relative to the chest as
        // the root advances. Only the returning foot lifts and curls.
        float lift=max(0,side*s)*walk;
        HenTurn(p.xy,n.xy,float2(.003,.019),-.31*lift*c*side);
        float ankle=1-smoothstep(.026,.095,p.y);
        p.x-=.0526*asin(.98*c*side)*walk*ankle;
        p.y+=lerp(rise,.041*lift,ankle);
        return;
    }

    float neck=shape.y;
    float nod=2*s*c*walk;
    float tilt=(c*c-s*s)*walk;
    if (region==1)
    {
        HenTurn(p.xy,n.xy,float2(-.172,.239),shape.z*(-.23*flap-.12*alert+.11*nod));
        p.z*=1+shape.z*(.17*flap+.11*alert);
    }
    else if (region==2)
    {
        // Unfold the primaries outward first, then sweep above the back.
        float spread=flap*shape.z;
        p.z*=side;
        n.z*=side;
        HenTurn(p.xz,n.xz,float2(.054,.116),-1.045*spread);
        HenTurn(p.yz,n.yz,float2(.294,.116),-1.55*spread);
        p.z*=side;
        n.z*=side;
    }
    else if (region==3)
        HenTurn(p.xy,n.xy,float2(.238,.391),-.43*peck+.11*flap+.15*nod);
    else if (region==6)
    {
        if (_Festival==1 || _Festival==3)
            p=float3(.115,.507,0)+(p-float3(.115,.507,0))*.22;
        HenTurn(p.xy,n.xy,float2(.115,.53),-.125*peck-.145*flap+.105*nod);
    }
    else if (region==8)
        HenTurn(p.xy,n.xy,float2(.225,.379),.376-.455*alert-.05*flap);
    else if (region==9)
        p.y=.402+(p.y-.402)*(.51+.49*alert);
    else if (region>=10 && region<=12)
    {
        p+=shape.yzw*blink;
        neck=1;
    }
    else if (region==13)
        p.y+=.009*alert-.004*blink;

    // Counter rotation keeps the gaze steady in a stride. Feeding bows
    // the chest as well as the neck so the bill actually taps the deck.
    HenTurn(p.xy,n.xy,float2(.013,.233),neck*(-.95*peck+.25*alert+.065*tilt));
    p.xy+=neck*float2(.056*peck+.026*nod,.031*alert-.007*bob);
    HenTurn(p.xy,n.xy,float2(.005,.149),-.18*peck+.056*alert-.041*tilt);
    p.y+=rise;
}
