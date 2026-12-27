using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Brush=Emberkeep.BreathFX.Brush;

namespace Emberkeep
{
    // Project the shield's own axes. The edge follows the lift, the turn
    // of the cart and the independent turntable camera in the wardrobe.
    internal readonly struct WardPose
    {
        internal readonly Vector2 center,right,up;
        internal readonly float radius;

        WardPose(Vector2 center,Vector2 right,Vector2 up)
        {
            this.center=center;
            this.right=right;
            this.up=up;
            radius=(right.magnitude+up.magnitude)*.5f;
        }

        internal static WardPose Project(Camera camera,Transform shield,float width,float height)
        {
            Vector2 Point(float x,float y)
            {
                var q=camera.WorldToViewportPoint(shield.TransformPoint(x,y,.025f));
                return new Vector2(q.x*width,(1-q.y)*height);
            }
            var p=Point(0,0);
            return new WardPose(p,Point(.58f,0)-p,Point(0,.58f)-p);
        }

        // The outline has a pointed foot, rounded shoulders and a low peak.
        // A mirrored pair of strokes meets at the top of the shield.
        internal Vector2 Edge(float u,int side)
        {
            float t=Clamp01(u/.71f),v=Clamp01((u-.71f)/.29f);
            float x=t*(2.1f-1.1f*t)*(1-v);
            float y=-1.17f+t*(.97f+.84f*t)+v*(.5f-.17f*v);
            return right*(side*x)+up*y;
        }
    }

    internal sealed partial class Fireworks
    {
        static Vector2 Polar(float a)=>new(Cos(a),Sin(a));

        static Brush Motif(Style style) => style switch {
            Style.Emberkeep=>Brush.Feather, Style.Briar=>Brush.Blossom,
            Style.Frostfall=>Brush.Prism, Style.Sovereign=>Brush.Ruby,
            _=>Palette(style).fleck
        };

        internal static void Raise(BreathFX fx,WardPose pose,int outfit,float time,float age,float alpha)
        {
            if(pose.radius<1 || alpha<=0) return;
            var style=(Style)outfit;
            var dye=Palette(style);
            float open=1-Pow(1-Clamp01(age/.21f),2);
            float surge=1-SmoothStep(0,1,age/.32f);
            float r=pose.radius;
            float pulse=.5f+.5f*Sin(11*age);
            for(int side=-1;side<=1;side+=2)
            {
                // A narrow edge light sweeps round the actual kite contour.
                const int steps=24;
                for(int i=0;i<=steps;i++)
                {
                    float u=open*i/steps;
                    Vector2 edge=pose.Edge(u,side);
                    float lead=Exp(-11*(open-u));
                    float flare=style switch {
                        Style.Emberkeep=>.09f*Sin(u*PI),
                        Style.NightWatch=>.085f*Sin(u*PI+age*6),
                        Style.Briar=>.065f*Sin(u*19+age*6),
                        Style.Frostfall=>.13f*Abs(Sin(PI*u*6)),
                        Style.Thunderbolt=>.081f*Sin(i*2.7f+age*33+side),
                        Style.Wildfire=>.095f*Sin(i*1.42f-age*16),
                        Style.Starlight=>.11f*Cos(u*8+age*9*side),
                        _=>.092f*Abs(Sin(PI*u*4))
                    };
                    float a=(.46f+.27f*surge+.18f*pulse+.17f*lead)*alpha;
                    var point=pose.center+edge*(1.07f+flare);
                    fx.Thread(time,point,edge*(.083f+.068f*lead),side>0?dye.hot:dye.trim,a,i==0);
                    if(i==steps)
                        fx.Puff(time,Brush.Light,point,Vector2.up,.8f*r,.8f*r,dye.haze,surge*alpha);
                }

                for(int i=0;i<4;i++)
                {
                    float f=Clamp01((age-.024f*i)/.16f);
                    if(f<=0) continue;
                    float u=(i+.9f)*.22f;
                    float phase=age*6+side*i;
                    var radial=pose.Edge(u,side);
                    var direction=radial.normalized;
                    var p=pose.center+radial*(.84f+.43f*f);
                    var axis=direction;
                    float w=.23f,h=.32f;
                    int color=i%2==0?dye.hot:dye.trim;
                    var brush=Motif(style);
                    switch(style)
                    {
                        case Style.Emberkeep:
                            p=pose.center+pose.right*(side*(.78f+.44f*f+.058f*i))+pose.up*(.38f*i-.47f);
                            axis=(pose.right*side+pose.up*(.18f+.28f*i)).normalized;
                            h=.6f-.07f*(3-i); w=.17f;
                            break;
                        case Style.NightWatch:
                            p=pose.center+pose.Edge(Clamp01(u+.12f*Sin(phase)),side)*1.16f;
                            axis=Polar(.79f*side+age*3);
                            if(i%2==0) brush=Brush.Star;
                            else w=h=.31f;
                            break;
                        case Style.Briar:
                            axis=Polar(Atan2(radial.y,radial.x)+side*(1.1f-.55f*f+.21f*Sin(phase)));
                            h=.39f;
                            break;
                        case Style.Frostfall:
                            h=.39f+.21f*(i%2);
                            w=.17f;
                            break;
                        case Style.Thunderbolt:
                            axis=Vector2.Perpendicular(direction);
                            h=.55f; w=.29f;
                            break;
                        case Style.Wildfire:
                            axis=(direction+Vector2.down*1.55f).normalized;
                            p.y-=.13f*r*Sin(phase*2);
                            h=.39f+.17f*Sin(phase*3); w=.26f;
                            break;
                        case Style.Starlight:
                            float a=age*4+i*PI*.5f;
                            p=pose.center+pose.right*(1.32f*Cos(a))+pose.up*(.62f*Sin(a)+side*.73f*Cos(a));
                            w=h=.24f+.13f*Sin(a+side);
                            axis=Polar(a); color=side==1?dye.hot:dye.trim;
                            break;
                        case Style.Sovereign:
                            color=dye.trim;
                            fx.Puff(time,Brush.Jewel,p,axis,.34f*r,.44f*r,dye.hot,f*alpha);
                            break;
                    }
                    float s=r*1.17f*SmoothStep(0,1,f);
                    fx.Puff(time,Brush.Light,p,axis,s*.52f,s*.52f,color,.34f*alpha);
                    fx.Puff(time,brush,p,axis,w*s,h*s,color,alpha*(.89f+.11f*Cos(phase)));
                }
            }
        }

        // Cache uniformly spaced samples of the actual homing path. A change
        // in the caster's pose must not drag earlier trail points with it.
        const float Spacing=.01f,TailLife=.19f;
        sealed class Rebound
        {
            internal int id,last;
            internal Style style;
            internal float elapsed,quiet;
            internal Vector2 tip;
            internal readonly Vector2[] path=new Vector2[CeilToInt(Shot.ReturnDuration/Spacing)+1];

            internal void Begin(Shot shot)
            {
                id=shot.reflection;
                style=(Style)shot.outfit;
                path[0]=tip=shot.start;
                last=0;
                quiet=elapsed=0;
            }

            internal void Record(Shot shot)
            {
                float now=shot.progress*shot.duration;
                while(last+1<path.Length && (last+1)*Spacing<=now)
                {
                    last++;
                    path[last]=Vector2.Lerp(tip,shot.position,InverseLerp(elapsed,now,last*Spacing));
                }
                tip=shot.position;
                elapsed=now;
                quiet=0;
            }

            internal Vector2 Sample(float t,float width)
            {
                float u=t/Spacing;
                int i=Clamp(FloorToInt(u),0,last);
                var p=i==last?Vector2.Lerp(path[i],tip,InverseLerp(i*Spacing,elapsed,t)):
                    Vector2.Lerp(path[i],path[i+1],u-i);
                return new Vector2(p.x*width,p.y);
            }
        }

        readonly List<Rebound> rebounds=new(4);
        int activeReturns;

        internal void TrackReturn(Shot shot)
        {
            for(int i=0;i<activeReturns;i++)
                if(rebounds[i].id==shot.reflection) { rebounds[i].Record(shot); return; }
            if(activeReturns==rebounds.Count) rebounds.Add(new Rebound());
            rebounds[activeReturns++].Begin(shot);
        }

        void TickReturns(float dt)
        {
            for(int i=activeReturns-1;i>=0;i--)
            {
                var trail=rebounds[i];
                trail.quiet+=dt;
                if(trail.quiet<TailLife) continue;
                activeReturns--;
                rebounds[i]=rebounds[activeReturns];
                rebounds[activeReturns]=trail;
            }
        }

        void DrawGuard(Siege game,float time)
        {
            if(game.Guard>0)
                Raise(ink.Breath,game.Ward,game.GuardOutfit,time,game.GuardPoseAge,
                    SmoothStep(0,1,game.Guard/.07f));
            for(int i=0;i<activeReturns;i++)
            {
                var trail=rebounds[i];
                float scale=Max(.78f,game.Size)*ink.projectileScale;
                float age=trail.elapsed+trail.quiet;
                if(age<.39f) Clash(ink.Breath,time,game.Ward,trail.Sample(0,game.Width),trail.style,age,scale);
                if(trail.elapsed>0) ReturnTrail(ink.Breath,time,game.Width,trail,scale);
            }
        }

        static void Clash(BreathFX fx,float time,WardPose pose,Vector2 hit,Style style,float age,float s)
        {
            var dye=Palette(style);
            float f=age/.39f;
            float spread=1-Pow(1-f,3);
            float flash=1-SmoothStep(0,1,age/.188f);
            // A low ground wave and a high bolt can intercept outside the
            // visible crest. Carry light from the contact back to the shield.
            if(pose.radius>1 && flash>0)
            {
                var delta=hit-pose.center;
                var across=Vector2.Perpendicular(delta.normalized);
                fx.Puff(time,Brush.Light,pose.center,Vector2.up,pose.radius*2.4f,pose.radius*2.4f,
                    dye.hot,.54f*flash);
                for(int j=0;j<=12;j++)
                {
                    float v=j/12f;
                    float bend=style==Style.Thunderbolt?Sin(j*2+41*age)*6:Sin(v*PI+age*17)*8;
                    var p=pose.center+delta*v+across*(bend*Sin(PI*v)*s);
                    fx.Thread(time,p,across*(7*s),dye.trim,flash*.7f*Sin(PI*v),j==0);
                }
            }
            fx.Puff(time,Brush.Light,hit,Vector2.up,98*s,98*s,dye.haze,.76f*flash);
            float d=(36+110*spread)*s;
            int rings=style is Style.NightWatch or Style.Starlight?2:1;
            for(int i=0;i<rings;i++)
            {
                float angle=style==Style.Starlight?(i==0?1:-1)*(.63f+f):
                    style==Style.NightWatch?i*.76f+2*f:PI*.5f;
                float tilt=style switch { Style.Starlight=>.47f, Style.NightWatch=>.72f,
                    Style.Emberkeep=>.58f, Style.Thunderbolt=>.31f, _=>.94f };
                fx.Puff(time,Brush.Ring,hit,Polar(angle),d,d*tilt,i==0?dye.hot:dye.trim,
                    .68f*(1-f)*(1-f));
            }
            int count=style==Style.Frostfall?6:9;
            for(int i=0;i<count;i++)
            {
                float wave=Sin(i*2.4f+1);
                float a=i*2*PI/count;
                float r=spread*(64+20*wave);
                var brush=Motif(style);
                float w=15,h=22,spin=a;
                float fall=14*f*f;
                int color=i%2==0?dye.hot:dye.trim;
                switch(style)
                {
                    case Style.Emberkeep:
                        a=-PI*.5f+(i-4)*.45f; spin=a+wave*f;
                        h=34; w=11; fall*=2;
                        break;
                    case Style.NightWatch:
                        a+=1.8f*f; spin=a+f;
                        w=h=22; fall=-13*f;
                        if(i%3!=0) brush=Brush.Star;
                        break;
                    case Style.Briar:
                        a+=.47f*Sin(f*6+i); spin=a+wave*4*f;
                        w=10+8*Abs(Cos(spin)); fall*=2.4f;
                        break;
                    case Style.Frostfall:
                        r=73*spread; fall*=1.6f; h=37;
                        break;
                    case Style.Thunderbolt:
                        a+=.15f*Sin(27*age+2*i); spin=a;
                        h=43; w=21; fall=0;
                        break;
                    case Style.Wildfire:
                        fall=-55*f*f; spin=a-Cos(a)*f*1.7f;
                        h=34+9*Sin(age*18+i);
                        break;
                    case Style.Starlight:
                        a+=wave*3*f; spin=a+f;
                        w=h=17+9*Sin(i+f*9); fall=0;
                        break;
                    case Style.Sovereign:
                        a=-PI*.5f+(i-4)*.37f;
                        r=(i%2==0?81:53)*spread;
                        spin=a+.4f*wave; fall*=2;
                        break;
                }
                var p=hit+s*(Polar(a)*r+Vector2.up*fall);
                float scale=1.12f*s*(1-.71f*f*f);
                float alpha=.97f*SmoothStep(0,1,f/.13f)*(1-SmoothStep(0,1,(f-.23f)/.77f));
                fx.Puff(time,brush,p,Polar(spin),w*scale,h*scale,color,alpha);
                if(i%2==0) fx.Puff(time,Brush.Light,p,Vector2.up,28*scale,28*scale,color,.42f*alpha);
            }
        }

        static void ReturnTrail(BreathFX fx,float time,float width,Rebound trail,float scale)
        {
            var style=trail.style;
            var dye=Palette(style);
            float now=trail.elapsed+trail.quiet;
            float end=Max(0,now-TailLife);
            var tip=trail.Sample(trail.elapsed,width);
            float seal=(62+3*Sin(now*22))*scale;
            fx.Puff(time,Brush.Ring,tip,Vector2.up,seal*1.47f,seal*1.47f,dye.hot,
                .76f*(1-SmoothStep(0,1,trail.quiet/.076f)));

            // Each strand uses the same recorded positions. Its offset is in
            // the local normal of the flight path, even around a crossing.
            int first=FloorToInt(end/Spacing);
            for(int strand=0;strand<2;strand++)
            {
                float sign=strand==0?1:-1;
                for(int j=first;j<=trail.last+1;j++)
                {
                    float birth=Clamp(j*Spacing,end,trail.elapsed);
                    float age=(now-birth)/TailLife;
                    float wave=38*birth+2*age;
                    var p=trail.Sample(birth,width);
                    var dir=trail.Sample(Min(trail.elapsed,birth+.011f),width)-trail.Sample(Max(0,birth-.011f),width);
                    var axis=dir.sqrMagnitude>.01f?dir.normalized:Rise;
                    var side=Vector2.Perpendicular(axis);
                    float w=5,offset;
                    float fade=Clamp01(1-age)*(1+.45f*age)*SmoothStep(0,1,(trail.elapsed-birth)/.03f);
                    int color=strand==0?dye.hot:dye.trim;
                    switch(style)
                    {
                        case Style.Emberkeep:
                            offset=sign*(9+16*age);
                            w=4+2*Cos(wave*1.7f);
                            break;
                        case Style.NightWatch:
                            offset=14*Sin(wave*.93f)+sign*7;
                            w=strand==0?11:2.8f;
                            break;
                        case Style.Briar:
                            offset=sign*(7+9*Cos(wave*1.31f))+.6f*age;
                            w=strand==0?3.4f:5;
                            break;
                        case Style.Frostfall:
                            offset=sign*(6+21*age);
                            w=6+3*Cos(wave*2.3f+strand*PI);
                            break;
                        case Style.Thunderbolt:
                            offset=sign*8+10*Sin(268*birth+age*4+strand)+5*Sin(115*birth-age*3);
                            w=strand==0?4.7f:3.2f;
                            break;
                        case Style.Wildfire:
                            float flame=Cos(wave*2.16f+strand*PI);
                            offset=sign*(5+8*flame);
                            w=(strand==0?13:7)*(1+.33f*flame);
                            p.y-=scale*age*age*24;
                            break;
                        case Style.Starlight:
                            offset=sign*19*Sin(wave*1.45f);
                            w=5+sign*2.5f*Cos(wave*1.45f);
                            break;
                        default:
                            float link=1-Abs(Repeat(birth/.06f,1)*2-1);
                            offset=sign*(3+link*14);
                            color=dye.hot;
                            w=4;
                            break;
                    }
                    var q=p+side*(offset*scale*SmoothStep(0,1,age/.22f));
                    fx.Thread(time,q,side*(w*scale*(1.32f-.76f*age)),color,fade,j==first);
                    if(j%2==0 && j<=trail.last)
                        fx.Puff(time,Brush.Light,q,axis,25*scale,38*scale,color,.21f*fade);
                    if(strand!=0 || j<=first || j>trail.last) continue;
                    bool royal=style==Style.Sovereign;
                    if(royal?j%6!=3:j%4!=1) continue;
                    var brush=Motif(style);
                    float spin=age*3.5f+j;
                    var normal=style is Style.Emberkeep or Style.Thunderbolt or Style.Wildfire or Style.Sovereign?
                        axis:Polar(spin);
                    var at=royal?p:q+side*scale*(Sin(j*1.52f)*18);
                    int tint=royal || j%8==1?dye.trim:dye.hot;
                    float s=scale*(1-.37f*age);
                    float stretch=style is Style.NightWatch or Style.Starlight?1:1.55f;
                    fx.Puff(time,brush,at,normal,20*s,20*stretch*s,tint,fade);
                }
            }
        }
    }
}
