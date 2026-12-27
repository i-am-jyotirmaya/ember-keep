using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Brush=Emberkeep.BreathFX.Brush;

namespace Emberkeep
{
    internal sealed partial class Fireworks
    {
        // Same order as ProgressBook.Skins. All colors are sRGB, including
        // the two different pigments on the inside and outside of a wisp.
        internal enum Style { Emberkeep, NightWatch, Briar, Frostfall, Thunderbolt, Wildfire, Starlight, Sovereign }

        internal readonly struct Powder
        {
            public readonly Brush fleck;
            public readonly int hot,trim,smoke,haze;
            public readonly float width,length,lift;
            public Powder(Brush fleck,int hot,int trim,int smoke,int haze,float width,float length,float lift)
            {
                this.fleck=fleck;
                this.hot=hot;
                this.trim=trim;
                this.smoke=smoke;
                this.haze=haze;
                this.width=width;
                this.length=length;
                this.lift=lift;
            }
        }

        internal static Powder Palette(Style style) => powders[(int)style];
        static readonly Powder[] powders={
            new(Brush.Spark, 0xff9028,0xffdf76,0xe8d6c0,0xfff8df, 59,66,42),
            new(Brush.Moon,  0x8953ff,0xffeab0,0x7856c6,0xdad3ff, 62,73,34),
            new(Brush.Petal, 0xff527d,0x98f04c,0x99cf6b,0xffcad6, 69,58,31),
            new(Brush.Flake, 0x22dfff,0xe1ffff,0xa3e3ff,0xf5ffff, 53,87,21),
            new(Brush.Bolt,  0xffdf00,0xb764ff,0xae83de,0xffed81, 55,82,45),
            new(Brush.Ember, 0xff4618,0xffac21,0x835d63,0xffad62, 61,82,61),
            new(Brush.Star,  0x15fffa,0xff65ce,0xae84ee,0x91f8ff, 68,68,40),
            new(Brush.Jewel, 0xffba27,0xff3054,0xe2ac87,0xffedb9, 73,65,37)
        };

        // A delay below zero vents from the moving barrel. Once released,
        // each wisp keeps its own lane, launch axis and costume through a turn.
        struct Wisp
        {
            public Vector2 lane,axis;
            public float age,life,spin;
            public Style style;
            public int index;
            public void Anchor(Siege game)
            {
                lane=game.Muzzle+Vector2.right*game.Scroll;
                axis=game.Aim;
            }
        }
        readonly List<Wisp> exhaust=new(54);
        readonly List<(Shot egg,float age)> wakes=new(3);
        const float WakeLife=.18f;
        static readonly Vector2 Rise=Vector2.down; // Canvas Y grows down the screen.

        public void Launch(Siege game)
        {
            float phase=Rnd()*PI*2;
            for(int i=0;i<9;i++)
            {
                // Space the initial lobes around the bore, then vent more
                // slowly. Randomness is confined to the effects generator.
                var p=new Wisp{index=i,style=(Style)game.Outfit,age=i<5?0:-.088f*(i-4),
                    life=1.62f+.61f*Rnd(),spin=phase+i*2.4f+.31f*Rnd()};
                p.Anchor(game);
                exhaust.Add(p);
            }
        }

        void TickPowder(float dt,Siege game)
        {
            for(int i=exhaust.Count-1;i>=0;i--)
            {
                var p=exhaust[i];
                if(p.age<0 && game!=null) p.Anchor(game);
                p.age+=dt;
                if(p.age>=p.life) exhaust.RemoveAt(i);
                else exhaust[i]=p;
            }
            for(int i=wakes.Count-1;i>=0;i--)
            {
                var (egg,age)=wakes[i];
                if(age+dt>=WakeLife) wakes.RemoveAt(i);
                else wakes[i]=(egg,age+dt);
            }
        }

        void GunSmoke(Siege g,float time)
        {
            if(exhaust.Count==0) return;
            float s=Lookout.DeckScale(g.Width,g.Size)*ink.projectileScale;
            var lip=new Vector2(g.Muzzle.x*g.Width,g.Muzzle.y);
            var fx=ink.Breath;
            foreach(var p in exhaust)
            {
                if(p.age<0) continue;
                var start=new Vector2((p.lane.x-g.Scroll)*g.Width,p.lane.y);
                var dye=powders[(int)p.style];
                bool jet=p.index<5;
                float age=p.age,t=age/p.life,spread=1-Exp(-age*6);
                float ahead=(jet?39+13*Cos(p.spin):12)*spread;
                float across=(jet?22:9)*Sin(p.spin)*spread;
                float roll=p.spin+age*.84f;
                float curl=Sin(p.spin+age*2.6f);
                float size=(jet?38:21)+spread*(jet?44:29)+55*t;
                float shape=.92f;
                float lift=age*(dye.lift+10*Cos(p.spin));
                // The wake expands differently even in silhouette. A heavy
                // cold bank sinks after the jet, while cinders climb rapidly.
                switch(p.style)
                {
                    case Style.Emberkeep:
                        across+=spread*8*Sin(roll+age*4);
                        break;
                    case Style.NightWatch:
                        across=spread*(jet?29:14)*Sin(roll+age*3);
                        ahead+=spread*15*Cos(roll+age*3);
                        roll+=age*1.7f;
                        shape=.69f;
                        break;
                    case Style.Briar:
                        across*=1.45f;
                        lift+=spread*12*Sin(roll*2);
                        ahead*=.81f;
                        break;
                    case Style.Frostfall:
                        lift-=32*spread*age;
                        across*=1.28f;
                        roll=-PI/2+.21f*curl;
                        shape=.61f;
                        break;
                    case Style.Thunderbolt:
                        across=.55f*across+spread*11*Sin(roll+age*8);
                        ahead*=1.24f;
                        shape=.72f;
                        break;
                    case Style.Wildfire:
                        across+=13*spread*curl;
                        lift+=14*spread;
                        size*=.87f;
                        roll+=age;
                        break;
                    case Style.Starlight:
                        across=spread*(13*Sin(roll)+18*Cos(roll+age*4));
                        ahead+=spread*13*Sin(roll+age*4);
                        shape=.66f;
                        break;
                    case Style.Sovereign:
                        across=spread*((p.index%3)-1)*(jet?28:13);
                        lift+=spread*(p.index%3==1?16:0);
                        shape=1.17f;
                        break;
                }
                var drift=p.axis*ahead+Vector2.Perpendicular(p.axis)*across+
                    new Vector2(10*age+13*spread*curl,-lift);
                float fade=(1-t)*(1-.67f*t)*(jet?.35f:.26f);
                if(!jet) fade*=SmoothStep(0,1,age/.085f);
                int pigment=p.index%3==1?dye.haze:dye.smoke;
                var axis=new Vector2(Cos(roll),Sin(roll));
                fx.Puff(time,Brush.Vapor,start+s*drift,axis,
                    s*size,s*size*shape,pigment,fade,(int)p.style);
                // The two last little flecks tumble on the edges of the
                // escaping gas, after the bright sparks have gone out.
                if((p.index==5 || p.index==8) && age<.96f)
                {
                    float u=age/.96f;
                    float r=s*13*(1-.5f*u);
                    var tip=start+s*(drift+axis*spread*18);
                    fx.Puff(time,dye.fleck,tip,axis,r,1.2f*r,p.index==5?dye.trim:dye.hot,
                        .52f*Sin(PI*u)*(1-u*u));
                }
            }

            // Render the bright part last, once per launch. Only its root
            // follows recoil. Loose sparks stay on their original flight path.
            foreach(var p in exhaust)
                if(p.index==0 && p.age<.53f)
                    Flash(fx,time,p,lip,new Vector2((p.lane.x-g.Scroll)*g.Width,p.lane.y),s);
        }

        static void Flash(BreathFX fx,float time,Wisp p,Vector2 lip,Vector2 origin,float s)
        {
            var dye=powders[(int)p.style];
            float age=p.age;
            var side=Vector2.Perpendicular(p.axis);
            float hot=(.58f+.42f*SmoothStep(0,1,age/.032f))*
                (1-SmoothStep(0,1,(age-.018f)/(p.style==Style.Wildfire?.235f:.18f)));
            if(hot>0)
            {
                float length=s*dye.length*(.54f+.46f*hot);
                fx.Puff(time,Brush.Ignition,lip+p.axis*(length*.38f),p.axis,s*dye.width,length,
                    dye.hot,.88f*hot,(int)p.style);
                fx.Puff(time,Brush.Light,lip+p.axis*(10*s),p.axis,71*s,56*s,dye.hot,.3f*hot);
            }

            // Compression rings travel up the bore. Starlight's second
            // ring counter-rotates through the first, like the two orbits.
            if(p.style is Style.Emberkeep or Style.Thunderbolt or Style.Starlight)
            {
                int count=p.style==Style.Emberkeep?1:2;
                for(int i=0;i<count;i++)
                {
                    float f=Clamp01((age-i*.045f)/.235f);
                    float a=p.style==Style.Starlight?(i==0?1:-1)*(.42f+f):0;
                    float w=s*(27+64*f);
                    fx.Puff(time,Brush.Ring,origin+p.axis*s*(7+59*f),p.axis*Cos(a)+side*Sin(a),
                        w,w*(p.style==Style.Thunderbolt?.36f:.5f),i==0?dye.hot:dye.trim,.64f*Sin(PI*f));
                }
            }
            for(int i=0;i<6;i++)
            {
                float phase=p.spin+i*2.4f;
                float f=Clamp01((age-.012f*(i%3))/(.34f+.15f*Abs(Cos(phase))));
                if(f<=0 || f>=1) continue;
                float u=1-Pow(1-f,2.4f);
                float sign=i%2==0?1:-1;
                float reach=28+42*Abs(Cos(phase));
                float fan=sign*(11+24*Abs(Sin(phase)));
                float lift=-24*f*f;
                float spin=sign*(.45f+2.6f*f);
                float width=10,length=14;
                int tint=i%2==0?dye.hot:dye.trim;
                Brush brush=dye.fleck;
                switch(p.style)
                {
                    case Style.Emberkeep:
                        width=5; length=23-13*f; spin=sign*.47f;
                        break;
                    case Style.NightWatch:
                        fan=34*Sin(phase+4*f);
                        lift=15*f*f;
                        if(i%3!=0) brush=Brush.Star;
                        else { width=length=19; tint=dye.trim; }
                        break;
                    case Style.Briar:
                        fan+=14*Sin(phase+4*f);
                        width=7+7*Abs(Cos(phase+5*f)); length=18;
                        spin+=phase; lift-=21*f*f;
                        break;
                    case Style.Frostfall:
                        reach*=1.24f; fan*=.68f;
                        width=length=13+5*Sin(phase);
                        spin*=.54f;
                        break;
                    case Style.Thunderbolt:
                        reach*=.87f; fan*=1.1f;
                        width=14; length=31; spin=sign*.74f+.16f*Sin(phase+19*f);
                        break;
                    case Style.Wildfire:
                        lift=34*f*f; length=18; width=8;
                        fan*=1.12f; spin=sign*.43f+f*Sin(phase);
                        break;
                    case Style.Starlight:
                        fan=35*Sin(phase+5*f); reach+=17*Cos(phase+5*f);
                        width=length=14+7*Sin(phase+7*f);
                        break;
                    case Style.Sovereign:
                        fan=(i-2.5f)*16; reach=73-.39f*Abs(fan);
                        width=14; length=19; spin=fan*.019f;
                        break;
                }
                var point=origin+s*(p.axis*(reach*u)+side*(fan*u*1.32f)+Rise*lift);
                float alpha=.94f*Sin(PI*Pow(f,.66f));
                float scale=s*1.22f*(1-.58f*f*f);
                fx.Puff(time,brush,point,p.axis*Cos(spin)+side*Sin(spin),width*scale,length*scale,tint,alpha);
            }
        }

        // Lay the wake along the same parabola as the egg. Emit vapor and
        // tiny fragments at fixed flight times so they don't skate forward.
        // Once the shell breaks, advance only the age of existing samples.
        void EggWake(Siege g,Shot egg,float time,float sinceImpact)
        {
            float elapsed=egg.progress*egg.duration;
            if(elapsed<=0 || sinceImpact>=WakeLife) return;
            var style=(Style)egg.outfit;
            var dye=powders[egg.outfit];
            var fx=ink.Breath;
            float scale=Max(.78f,g.Size)*ink.projectileScale;
            float end=elapsed+sinceImpact;
            float start=Max(0,end-WakeLife);
            const float step=.009f;
            var forward=egg.destination-egg.start;
            forward.x*=g.Width;
            Vector2 Axis(float progress)
            {
                var v=forward;
                v.y-=Shot.EggArc*egg.duration*(1-2*progress);
                return v.sqrMagnitude>.01f?v.normalized:Rise;
            }
            for(int j=CeilToInt(start/step);j*step<elapsed;j++)
            {
                float progress=j*step/egg.duration;
                float age=(end-j*step)/WakeLife;
                float fade=(1-age)*SmoothStep(0,1,age/.16f);
                var q=egg.At(progress,default);
                q.x*=g.Width;
                var axis=Axis(progress);
                var side=Vector2.Perpendicular(axis);
                float phase=j*2.39996f;
                float size=(39-16*progress)*scale;
                float drift=age*Sin(phase+age*2.7f);
                float lift=age*age*(style==Style.Frostfall?-9:style==Style.Wildfire?17:7);
                q+=scale*(Rise*lift+side*(drift*(style==Style.Briar?15:8)));
                float spin=phase+age;
                float width=size*(.8f+.92f*age);
                fx.Puff(time,Brush.Vapor,q,new Vector2(Cos(spin),Sin(spin)),
                    width,.88f*width,j%3==0?dye.smoke:dye.haze,.34f*fade,egg.outfit);
                if(j%4!=2) continue;
                float r=scale*(11+6*Abs(Sin(phase)))*(1-.45f*age);
                float stretch=style is Style.Thunderbolt or Style.Emberkeep?1.65f:1;
                var up=style is Style.Thunderbolt or Style.Emberkeep or Style.Wildfire?
                    axis:axis*Cos(spin)+side*Sin(spin);
                int accent=(j/4)%2==0?dye.hot:dye.trim;
                var tip=q+side*(scale*(15*drift+10*Sin(phase)));
                if(style==Style.Sovereign)
                {
                    // A line of inset rubies between gilded edges.
                    tip=q;
                    up=axis;
                    accent=dye.trim;
                    stretch=1.6f;
                }
                else if(style==Style.Briar)
                {
                    // Paired leaves open as they fall away from the vine.
                    float turn=.38f+.91f*age;
                    fx.Puff(time,Brush.Petal,tip-side*(r*.53f),axis*Cos(turn)-side*Sin(turn),
                        .81f*r,1.5f*r,dye.trim,.83f*fade);
                    up=axis*Cos(turn)+side*Sin(turn);
                    accent=dye.hot;
                    stretch=1.5f;
                }
                else if(style==Style.NightWatch && j%12!=2)
                {
                    fx.Puff(time,Brush.Star,tip,up,r,r,dye.trim,.81f*fade);
                    continue;
                }
                fx.Puff(time,dye.fleck,tip,up,r,r*stretch,accent,.94f*fade);
            }

            // Wind the threads around the path, keeping the charged shell
            // clear. Anchor bends in the electric arc to fixed points on the
            // parabola so the sharp corners don't swim as the egg moves.
            int strands=style is Style.NightWatch or Style.Briar?1:2;
            for(int strand=0;strand<strands;strand++)
            {
                float sign=strand==0?1:-1;
                int firstBend=FloorToInt(start/step);
                int samples=style==Style.Thunderbolt?CeilToInt(elapsed/step)-firstBend:20;
                for(int i=0;i<=samples;i++)
                {
                    float birth=Lerp(start,elapsed,(float)i/samples);
                    if(style==Style.Thunderbolt && i>0 && i<samples) birth=(firstBend+i)*step;
                    float progress=birth/egg.duration;
                    float age=Clamp01((end-birth)/WakeLife);
                    var q=egg.At(progress,default);
                    q.x*=g.Width;
                    var side=Vector2.Perpendicular(Axis(progress));
                    float wave=birth*38+age*2;
                    float fade=SmoothStep(0,1,age/.145f)*(1-age)*(1-age*.42f)*SmoothStep(0,1,birth/.022f);
                    if(sinceImpact>0) fade*=SmoothStep(0,1,(elapsed-birth)/.023f);
                    float w=3.7f,offset;
                    int color=strand==0?dye.hot:dye.trim;
                    switch(style)
                    {
                        case Style.Emberkeep: // wingtip contrails
                            offset=sign*(5+10*age)+2*Sin(wave);
                            break;
                        case Style.NightWatch: // curling moonlit silk
                            offset=15*Sin(wave*.91f);
                            w=8+4*Cos(wave*.91f);
                            break;
                        case Style.Briar:
                            offset=12*Sin(wave*1.55f);
                            color=dye.trim;
                            w=3.2f;
                            break;
                        case Style.Frostfall:
                            offset=sign*(3+age*24);
                            w=2.5f+5*age;
                            fade*=.75f+.25f*Cos(birth*108+strand*PI);
                            break;
                        case Style.Thunderbolt:
                            float fork=Sin(birth*271+age*3+strand)+.61f*Cos(birth*119-age*4);
                            offset=sign*6+9*fork;
                            w=strand==0?3.7f:2.6f;
                            break;
                        case Style.Wildfire:
                            float lick=Sin(wave*2.3f+strand*3);
                            offset=sign*(4+8*lick+3*Sin(wave*4));
                            q.y-=age*age*17*scale;
                            w=(strand==0?10:5)*(1+.42f*lick);
                            fade*=.72f+.27f*lick;
                            break;
                        case Style.Starlight: // crossing comet tails
                            offset=sign*15*Cos(wave*1.47f);
                            w=4+sign*2*Sin(wave*1.47f);
                            break;
                        default: // a chain of gold settings
                            float setting=1-Abs(Repeat(birth/(step*4),1)*2-1);
                            offset=sign*(3+11*setting);
                            color=dye.hot;
                            w=3;
                            break;
                    }
                    float taper=scale*SmoothStep(0,1,age/.19f);
                    fx.Thread(time,q+side*(offset*taper),side*(w*scale*(1.28f-.7f*age)),color,.9f*fade,i==0);
                }
            }
        }
    }
}
