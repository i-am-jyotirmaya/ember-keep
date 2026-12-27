using UnityEngine;
using static UnityEngine.Mathf;
using Brush=Emberkeep.BreathFX.Brush;
using Style=Emberkeep.Fireworks.Style;

namespace Emberkeep
{
    internal sealed partial class EggImpacts
    {
        // The first pulse opens around the attached mark as the dragon
        // recoils. Loose pieces leave the original strike in screen space.
        // Everything is evaluated from contact age, including on pause.
        static void Burst(BreathFX fx,float time,Contact c,Fireworks.Powder dye,
            Vector2 center,float size,Vector2 origin,float initialSize)
        {
            float t=c.age;
            if(t>=.74f) return;
            float turn=c.tilt*Deg2Rad;
            float strength=c.kind==Element.Plain?1:.94f;
            float span=c.part==HitPart.Torso?.89f:.77f;
            float u=Clamp01(t/.36f);
            if(u<1)
            {
                float open=1-Pow(1-u,3);
                float alpha=strength*(.43f+.57f*SmoothStep(0,1,t/.054f))*(1-SmoothStep(0,1,(u-.27f)/.73f));
                float r=size*span*(.48f+1.16f*open);
                switch(c.style)
                {
                    case Style.Emberkeep:
                        // The brass shock front parts into a pair of swept wings.
                        fx.Puff(time,Brush.Ring,center,Direction(turn),2.16f*r,1.73f*r,dye.hot,.59f*alpha);
                        for(int j=-1;j<=1;j+=2)
                            for(int i=0;i<3;i++)
                            {
                                float a=turn-PI*.5f+j*(.65f+i*.29f+u*.46f);
                                var tip=Direction(a);
                                var at=center+tip*r*(1.03f-.1f*i);
                                fx.Puff(time,Brush.Feather,at,Direction(a-.21f*j),.28f*r,(.94f-.16f*i)*r,
                                    i%2==0?dye.trim:dye.hot,.91f*alpha);
                            }
                        break;
                    case Style.NightWatch:
                        // A crescent with a fine gold leading edge.
                        float moon=turn+1.44f+open*1.65f;
                        Arc(fx,time,center,r,.88f,turn,moon,4.52f,.29f*r,dye.hot,alpha);
                        Arc(fx,time,center,1.12f*r,.88f,turn,moon+.29f,3.94f,.067f*r,dye.trim,alpha);
                        break;
                    case Style.Briar:
                        for(int i=0;i<5;i++)
                        {
                            float a=turn+2*PI*i/5+.6f*open;
                            var bud=Direction(a);
                            fx.Puff(time,Brush.Blossom,center+bud*r*.82f,Direction(a+.55f*(1-open)),
                                r*(.29f+.19f*open),r*.79f,dye.hot,.87f*alpha);
                            var leaf=Direction(a+.59f);
                            fx.Puff(time,Brush.Blossom,center+leaf*r*.76f,Direction(a+.92f),
                                r*.28f,r*.66f,dye.trim,.78f*alpha);
                        }
                        break;
                    case Style.Frostfall:
                        for(int i=0;i<6;i++)
                        {
                            var ice=Direction(turn+PI*i/3+u*.24f);
                            var cross=Vector2.Perpendicular(ice);
                            float branch=r*(i%2==0?1:.83f);
                            var root=center+ice*.8f*branch;
                            fx.Puff(time,Brush.Prism,root,ice,branch*.2f,1.19f*branch,dye.hot,alpha);
                            // Smaller branches grow out of each ice needle.
                            for(int j=-1;j<=1;j+=2)
                            {
                                var axis=(ice+cross*j)*.7071f;
                                float length=.57f*branch*SmoothStep(0,1,t/.12f);
                                fx.Puff(time,Brush.Prism,root+axis*.34f*length,axis,
                                    .105f*branch,length,dye.trim,alpha);
                            }
                        }
                        break;
                    case Style.Thunderbolt:
                        for(int i=0;i<5;i++)
                        {
                            var axis=Direction(turn+2*PI*i/5);
                            var across=Vector2.Perpendicular(axis);
                            int color=i%2==0?dye.hot:dye.trim;
                            float length=r*(.84f+.19f*Sin(9*i+1));
                            for(int k=0;k<=6;k++)
                            {
                                float v=k/6f;
                                float kink=.13f*Sin(k*2.51f+i*9+t*29)+.072f*Cos(k*4+i-t*47);
                                var p=center+axis*(.51f*r+length*v)+across*(kink*r);
                                fx.Thread(time,p,across*r*(.115f-.072f*v),color,
                                    alpha*(k==0 || k==6?0:1),k==0);
                                if(k==4)
                                    fx.Puff(time,Brush.Bolt,p+across*r*.14f,Direction(turn+i*1.26f+1),
                                        .17f*r,.59f*r,dye.trim,.86f*alpha);
                            }
                        }
                        break;
                    case Style.Wildfire:
                        // The first tongues spread with the shell. Buoyancy
                        // then bends their tips up and rolls the soot away.
                        for(int i=0;i<7;i++)
                        {
                            float a=turn+2*PI*i/7+.27f*Sin(8*i+u*4);
                            var axis=Direction(a);
                            float length=(.89f+.35f*Sin(i*4+t*15))*r;
                            var p=center+axis*.85f*r+Vector2.down*(.81f*r*u*u);
                            var flame=Direction(a+.31f*Sin(i+t*18)-axis.x*1.48f*u);
                            fx.Puff(time,Brush.Vapor,p+.24f*r*axis,axis,r,.95f*r,dye.smoke,
                                .39f*alpha,(int)c.style);
                            fx.Puff(time,Brush.Ignition,p,flame,.62f*r,length,
                                i%3==1?dye.trim:dye.hot,.88f*alpha,(int)c.style);
                        }
                        break;
                    case Style.Starlight:
                        for(int j=-1;j<=1;j+=2)
                        {
                            float a=turn+j*(.28f+.73f*open);
                            Arc(fx,time,center,r*1.34f,.46f,a,j*(.9f+4*u),j*5.23f,
                                .082f*r,j>0?dye.hot:dye.trim,.91f*alpha);
                        }
                        break;
                    case Style.Sovereign:
                        // Open the coronet from the centre, then let the
                        // stone at each point catch the light in sequence.
                        Arc(fx,time,center,.92f*r,.88f,turn,3.21f,3f,.087f*r,dye.hot,alpha);
                        for(int j=-2;j<=2;j++)
                        {
                            var axis=Direction(turn-PI*.5f+j*(.31f+.2f*open));
                            float h=r*(1.4f-.16f*Abs(j));
                            fx.Puff(time,Brush.Spark,center+axis*h*.72f,axis,
                                .21f*r,.92f*r,dye.hot,alpha);
                            var tip=center+axis*h;
                            fx.Puff(time,Brush.Jewel,tip,axis,.4f*r,.55f*r,dye.hot,alpha);
                            fx.Puff(time,Brush.Ruby,tip,axis,.24f*r,.36f*r,dye.trim,alpha);
                            fx.Puff(time,Brush.Star,tip,axis,.42f*r,.42f*r,dye.haze,
                                alpha*Exp(-22*Abs(t-.13f-j*.029f)));
                        }
                        break;
                }
            }
            // Carry some of the recoil into the first few frames, then
            // let the particles travel independently of the target.
            var release=Vector2.Lerp(origin,center,.42f*(1-SmoothStep(0,1,t/.33f)));
            Fragments(fx,time,c,dye,release,initialSize*span,strength);
        }

        // A tapered elliptical stroke. Use the normal of the ellipse so
        // even the narrow ends stay round as the orbit turns.
        static void Arc(BreathFX fx,float time,Vector2 center,float radius,float aspect,
            float rotation,float start,float sweep,float width,int color,float opacity)
        {
            var x=Direction(rotation);
            var y=Vector2.Perpendicular(x);
            const int steps=26;
            for(int i=0;i<=steps;i++)
            {
                float v=(float)i/steps;
                float a=start+sweep*v;
                var dx=x*Cos(a);
                var dy=y*Sin(a);
                float taper=Sin(PI*v);
                var normal=(aspect*dx+dy).normalized;
                fx.Thread(time,center+radius*(dx+aspect*dy),normal*width*(.18f+.82f*taper),
                    color,opacity*Min(1,taper*3),i==0);
            }
        }

        static void Fragments(BreathFX fx,float time,Contact c,Fireworks.Powder dye,
            Vector2 origin,float size,float strength)
        {
            int count=c.kind==Element.Plain?10:7;
            for(int i=0;i<count;i++)
            {
                // Stagger release by a few frames. No simulation random
                // numbers or per-hit objects are needed for the variation.
                float seed=2.4f*i+c.tilt*Deg2Rad;
                float weight=.5f+.5f*Sin(i*17.3f+c.tilt);
                float age=c.age-(i%4)*.014f;
                float f=age/(.46f+.23f*weight);
                if(f<=0 || f>=1) continue;
                float speed=1-Exp(-6.8f*age);
                float reach=(1.77f+1.05f*weight)*speed;
                float drift=f*f;
                float spin=seed+age*(i%2==0?5:-6);
                float width=.29f+.18f*weight;
                float length=width;
                float fade=SmoothStep(0,1,age/.065f)*(1-SmoothStep(0,1,(f-.32f)/.68f));
                int color=i%2==0?dye.hot:dye.trim;
                var brush=dye.fleck;
                var p=Direction(seed)*reach;
                switch(c.style)
                {
                    case Style.Emberkeep:
                        p.y+=1.65f*drift;
                        spin=Atan2(p.y+drift,p.x);
                        width=.16f;
                        length=.81f-.57f*f;
                        if(i%3==0) { brush=Brush.Feather; width=.24f; spin+=4*f; }
                        break;
                    case Style.NightWatch:
                        p=Direction(seed+1.51f*f)*reach;
                        p.y-=.52f*f;
                        if(i%3==0) { color=dye.trim; width=length=.51f; }
                        else brush=Brush.Star;
                        break;
                    case Style.Briar:
                        brush=Brush.Blossom;
                        p.x+=.43f*f*Sin(11*age+seed);
                        p.y+=1.63f*drift;
                        width*=.47f+.68f*Abs(Cos(spin));
                        length*=1.44f;
                        break;
                    case Style.Frostfall:
                        p.y+=1.42f*drift;
                        spin*=.42f;
                        width=length=.38f+.12f*weight;
                        if(i%2==0) { brush=Brush.Prism; width*=.52f; length*=1.28f; }
                        break;
                    case Style.Thunderbolt:
                        p=Direction(seed+.085f*Sin(age*28+seed))*reach;
                        spin=seed+.36f*Sin(17*age+seed);
                        length*=1.41f;
                        fade*=.81f+.19f*Sin(32*age+seed);
                        break;
                    case Style.Wildfire:
                        p.y-=2.12f*drift;
                        p.x+=.31f*f*Sin(seed+f*9);
                        spin=.5f*PI+.48f*Sin(spin);
                        length*=1.69f;
                        width*=.75f;
                        break;
                    case Style.Starlight:
                        float orbit=seed+f*(i%2==0?2.41f:-2.41f);
                        p=Direction(orbit)*reach;
                        p.y*=.66f;
                        p.y+=.42f*p.x*(i%2==0?1:-1);
                        width=length=width*(1.14f+.39f*Sin(19*age+seed));
                        break;
                    case Style.Sovereign:
                        if(i%2==1) brush=Brush.Ruby;
                        p=Direction(-2.97f+2.8f*i/(count-1))*reach;
                        p.y+=2.69f*drift;
                        width*=.39f+.57f*Abs(Sin(spin));
                        length*=1.29f;
                        break;
                }
                float scale=size*(1-.67f*drift);
                var at=origin+p*size;
                var axis=Direction(spin);
                if(i%3==0)
                    fx.Puff(time,Brush.Light,at,axis,.91f*scale,.91f*scale,color,.23f*fade*strength);
                fx.Puff(time,brush,at,axis,scale*width,scale*length,color,fade*strength);
                if(i%2==1)
                {
                    var dust=origin+size*(p*.74f+Vector2.Perpendicular(axis)*(.22f*f));
                    float speck=.19f*scale;
                    fx.Puff(time,Brush.Star,dust,axis,speck,speck,dye.haze,
                        fade*strength*(.68f+.29f*Sin(18*age+seed)));
                }
            }
        }
    }
}
