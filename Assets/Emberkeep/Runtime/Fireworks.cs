using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Emberkeep.Inlay;

namespace Emberkeep
{
    internal sealed partial class Fireworks
    {
        struct Dust
        {
            public Vector2 origin, speed;
            public float life, age, size;
            public int color;
            public bool smoke;
        }
        readonly List<Dust> cloud=new(196);
        readonly System.Random dice=new(432);
        readonly Inlay ink;
        readonly Texture[] shells=new Texture[(int)Element.Earth+1];
        readonly Texture diamond=Resources.Load<Texture>("Emberkeep/Diamond");
        Vector2 gemStart;
        float gemAge=1;
        readonly Texture inferno=Resources.Load<Texture>("Emberkeep/Inferno");
        readonly Texture smoke=Resources.Load<Texture>("Emberkeep/Smoke");
        const int Flame=0xff480c;
        float Rnd() => (float)dice.NextDouble();
        readonly HarvestFX pickup=new();
        readonly EggImpacts impacts;
        readonly Texture[] casts=new Texture[(int)Element.Earth+1];
        public Fireworks(Inlay ink)
        {
            this.ink=ink;
            impacts=new EggImpacts(ink);
            shells[0]=Resources.Load<Texture>("Emberkeep/Shell");
            for(int i=1;i<shells.Length;i++)
            {
                var kind=(Element)i;
                shells[i]=Resources.Load<Texture>("Emberkeep/"+kind+" egg");
                if(kind!=Element.Fire) casts[i]=Resources.Load<Texture>("Emberkeep/"+kind+" cast");
            }
        }
        public void Reset() { cloud.Clear(); exhaust.Clear(); wakes.Clear(); impacts.Clear(); strikes.Clear(); landings.Clear(); activeReturns=0; gemAge=1; }

        public void Impact(Siege game,Raider dragon,Shot shot,HitPart part)
        {
            if(part!=HitPart.Miss)
            {
                impacts.Break(game,dragon,shot,part);
                return;
            }
            bool hot=shot.spell==Spell.Fire;
            var kind=shot.element;
            if(hot && kind is Element.Fire or Element.Ice or Element.Earth) return;
            for(int i=0;i<(hot?19:5);i++)
            {
                float speed=50+Rnd()*215;
                float a=PI*(hot?Rnd():Rnd()*2);
                cloud.Add(new Dust{origin=shot.position,speed=new Vector2(Cos(a),-Sin(a))*speed,
                    life=.23f+.35f*Rnd(),size=3+9*Rnd(),
                    color=i%3==0?White:kind==Element.Plain?Gold:Elements.Color(kind)});
            }
        }

        public void Spray(Cue cue,Vector2 where,Element kind)
        {
            if(cue==Cue.Diamond)
            {
                gemStart=where;
                gemAge=0;
            }
            if(cue==Cue.Flame)
            {
                for(int i=0;i<7;i++)
                    cloud.Add(new Dust{origin=where,smoke=true,size=36+Rnd()*62,life=.35f+.35f*Rnd(),
                        speed=new Vector2(Rnd()*160-80,-42-Rnd()*129),
                        color=Elements.Color(kind)});
            }
            int n=cue switch {
                Cue.Clear=>80, Cue.Diamond=>10, Cue.Revive=>36, Cue.Damage=>6, Cue.Reward=>9,
                Cue.Flame=>15, Cue.Strike=>4, _=>0
            };
            for(int i=0;i<n;i++)
            {
                float a=Rnd()*PI*2;
                float speed=120+Rnd()*(n>10?469:180);
                float life=.18f+Rnd()*(n>10?.544f:.186f);
                int color=cue==Cue.Damage||cue==Cue.Flame?Elements.Color(kind):
                    cue is Cue.Diamond or Cue.Revive?Aqua:0xffae12;
                cloud.Add(new Dust { origin=where, life=life,
                    speed=new Vector2(Cos(a),Sin(a))*speed, size=(6+14*Rnd())*(cue==Cue.Flame?.49f:.92f),
                    color=i%3==0?White:color });
            }
        }

        public void Tick(float dt,Siege game)
        {
            gemAge+=dt;
            TickPowder(dt,game);
            TickReturns(dt);
            impacts.Tick(dt);
            for(int i=landings.Count-1;i>=0;i--)
            {
                var (shot,age)=landings[i];
                if(age+dt>=(shot.element==Element.Earth?.72f:.68f)) landings.RemoveAt(i);
                else landings[i]=(shot,age+dt);
            }
            for(int i=strikes.Count-1;i>=0;i--)
            {
                var (shot,age)=strikes[i];
                if(age+dt>=StrikeLife) strikes.RemoveAt(i);
                else strikes[i]=(shot,age+dt);
            }
            for(int i=cloud.Count-1;i>=0;i--)
            {
                var p=cloud[i];
                p.age+=dt;
                if(p.age>p.life) cloud.RemoveAt(i);
                else cloud[i]=p;
            }
        }

        // The title uses Cinder's projected muzzle, so the sparks stay at the
        // lip throughout a bank. A trailing ember cools as it leaves the jaw.
        public void Embers(Lookout view,float time)
        {
            float roar=Pow(.5f+.5f*Cos(time*1.46f),4);
            if(roar<.02f) return;
            var p=view.Mouth;
            float scale=view.Tall?Min(view.Width*.082f,44)/64:Min(view.Width*.041f,74)/64;
            ink.Mark(ink.glow,p.x,p.y,123*scale,Flame,roar*.92f);
            for(int k=0;k<10;k++)
            {
                float t=Repeat(1.48f*time+k*.38197f,1);
                float wind=Sin(8*t+k*4.74f);
                float x=p.x-t*(85+47*Sin(k*13))*scale;
                float y=p.y+t*(14+37*wind-42*t)*scale;
                float r=(8-6*t)*scale;
                ink.Mark(ink.glow,x,y,4*r,Flame,roar*(1-t));
                ink.Mark(ink.gem,x,y,r,0xffdf76,roar*(1-t*t));
            }
        }

        // The chain can be seen on approach and as it breaks. Keep the
        // player's sightline clear for the entire interval between those cues.
        void Chain(Raider d,float width,float arrival)
        {
            float burst=d.Alive?0:Clamp01(d.Fall/.65f);
            float opacity=d.Alive?SmoothStep(0,1,arrival/.45f)*SmoothStep(1,0,(arrival-1)/.42f):1-burst*burst;
            if(opacity<=0) return;
            var p=d.Belly;
            float r=d.Scale;
            for(int i=-5;i<=5;i++)
            {
                float u=i*.2f, turn=Sin(i*2.23f);
                float x=p.x*width+r*(1.34f*u+burst*2.85f*(u+.22f*turn));
                float y=p.y+r*(.18f-.76f*u*u-.33f*u+burst*(1.39f*turn-.79f)+burst*burst);
                float angle=Rad2Deg*Atan(1.13f*u+.246f)+burst*(i%2==0?246:-198);
                float h=(i%2==0?.245f:.126f)*r;
                ink.Mark(ink.glow,x,y,.74f*r,0x981cff,opacity);
                ink.Stamp(ink.ring,x,y,.451f*r,h,0x51148f,opacity,angle);
                ink.Stamp(ink.ring,x,y-.034f*r,.404f*r,h*.92f,0xe6a4ff,opacity,angle);
                if(i%3==0 || burst>0) ink.Mark(ink.spark,x-.08f*r,y-h*.36f,.192f*r,0xffeaff,opacity);
            }
        }

        // Decorative cues use the existing Inlay pool and battle clock, so
        // the marks and their targets always freeze together on pause.
        void BossSigns(Siege game,float width)
        {
            var d=game.Lead;
            float x=d.Boss.x*width,y=d.Boss.y,s=d.Scale;
            float t=game.Elapsed;
            if(game.PhasePulse>0)
            {
                float p=1-game.PhasePulse/.78f;
                float r=(1.5f+3.3f*p)*s;
                ink.Mark(ink.ring,x,y,r*2,Gold,.38f*(1-p));
                for(int i=0;i<12;i++)
                {
                    float a=i*PI/6+p*.25f;
                    ink.Mark(ink.spark,x+r*Cos(a),y+r*Sin(a),.49f*s*(1-p),White,1-p);
                }
            }
            switch(game.Mission.region)
            {
                case 5 when game.Armored:
                    // Echo the egg artwork in the player's basket.
                    float h=y+s*1.83f;
                    int hue=Elements.Color(game.Resonance);
                    ink.Mark(ink.glow,x,h,1.65f*s,hue,.88f);
                    ink.Mark(ink.disc,x,h,.96f*s,Ink);
                    ink.Mark(ink.ring,x,h,1.02f*s,hue);
                    ink.Mark(shells[(int)game.Resonance],x,h,.76f*s,0xffffff);
                    break;
                case 6 when game.Hidden(d):
                    // An empty crescent marks the passage of the veiled dragon.
                    float r=s*(1.08f+.12f*Sin(t*6));
                    for(int i=0;i<12;i++)
                    {
                        float a=PI*(.11f+i*.085f);
                        ink.Mark(ink.glow,x+Cos(a)*r,y+Sin(a)*r,.68f*s,0xc292ff,.61f);
                        if(i%3==0) ink.Mark(ink.spark,x+Cos(a)*r,y+Sin(a)*r,.23f*s,White,.85f);
                    }
                    break;
                case 7 when !game.LastStand:
                    var crown=game.Dragons[game.CrownBearer];
                    s=crown.Scale;
                    x=crown.Boss.x*width;
                    y=Max(177,crown.Boss.y-2.32f*s)+4*Sin(4*t);
                    ink.Mark(ink.glow,x,y,s*2,Gold,.93f);
                    ink.Stamp(ink.disc,x,y+.24f*s,1.35f*s,.16f*s,Ink);
                    for(int i=-1;i<=1;i++)
                    {
                        float px=x+i*.38f*s,py=y+Abs(i)*.12f*s;
                        ink.Stamp(ink.gem,px,py,.52f*s,(i==0?.91f:.67f)*s,Ink);
                        ink.Stamp(ink.gem,px,py,.40f*s,(i==0?.72f:.52f)*s,Gold);
                    }
                    ink.Stamp(ink.disc,x,y+.24f*s,1.14f*s,.11f*s,Gold);
                    break;
                case 8:
                    // One light for each voice that has reached the guardian.
                    for(int i=1;i<=5;i++)
                    {
                        float a=(i-3)*.25f;
                        float px=x+Sin(a)*2.33f*s, py=y+Cos(a)*2.05f*s;
                        bool lit=(game.Notes&(1<<i))!=0;
                        int color=Elements.Color((Element)i);
                        ink.Mark(ink.disc,px,py,.49f*s,Ink,.88f);
                        ink.Mark(ink.ring,px,py,.42f*s,color);
                        if(!lit) continue;
                        ink.Mark(ink.glow,px,py,1.08f*s,color);
                        ink.Mark(ink.spark,px,py,.39f*s,White);
                    }
                    break;
            }
        }

        void ChallengeSigns(Siege game,float width)
        {
            if(game.Bells)
            {
                for(int i=0;i<3;i++)
                {
                    var bell=game.BellAt(i);
                    bool next=i==game.GoldBell,lit=next && game.BellEcho<=0,done=game.BellDone(i);
                    float x=bell.x*width,y=bell.y,s=game.BellSize*(lit?1:.78f);
                    int rim=lit?0xffdf63:done?Aqua:0xc1cfe3;
                    int shade=lit?0xc76714:done?0x197880:0x526384;
                    ink.Stamp(Texture2D.whiteTexture,x,y*.5f,3,y,rim,.68f);
                    if(next && !lit)
                    {
                        float progress=game.BellEcho/Siege.EchoSeconds;
                        ink.Mark(ink.ring,x,y,s*(1.45f+progress*.7f),Gold,1-.4f*progress);
                    }
                    if(lit)
                    {
                        ink.Mark(ink.glow,x,y,s*2.6f,Gold);
                        ink.Mark(ink.ring,x,y,s*(1.2f+.05f*Sin(game.Time*7)),game.BellFreeze>0?Aqua:White,.9f);
                    }
                    ink.Mark(ink.ring,x,y-s*.36f,.2f*s,rim);
                    ink.Mark(ink.disc,x,y+s*.29f,s*.24f,Ink);
                    ink.Mark(ink.disc,x,y+s*.29f,s*.17f,rim);
                    // Domed crown, flared skirt and a bright lip.
                    ink.Mark(ink.disc,x,y-.074f*s,.59f*s,Ink);
                    ink.Stamp(Texture2D.whiteTexture,x,y+.065f*s,.59f*s,.32f*s,Ink);
                    ink.Stamp(ink.disc,x,y+.226f*s,.86f*s,.2f*s,Ink);
                    ink.Mark(ink.disc,x,y-.074f*s,.53f*s,shade);
                    ink.Stamp(Texture2D.whiteTexture,x,y+.058f*s,.53f*s,.33f*s,shade);
                    ink.Mark(ink.disc,x-.038f*s,y-.082f*s,.45f*s,rim);
                    ink.Stamp(Texture2D.whiteTexture,x-.038f*s,y+.038f*s,.45f*s,.25f*s,rim);
                    ink.Stamp(ink.disc,x,y+.226f*s,.78f*s,.134f*s,rim);
                    ink.Mark(ink.spark,x-.12f*s,y-.16f*s,.24f*s,White);
                    if(done) ink.Mark(ink.spark,x,y,.67f*s,Aqua);
                }
            }
            if(game.Linked)
            {
                Vector2 Center(Raider d) => Vector2.Lerp(d.Face,d.Belly,.55f);
                var a=Center(game.Dragons[0]);
                var b=Center(game.Dragons[1]);
                bool locked=game.Shielded(game.Dragons[0]) && game.Shielded(game.Dragons[1]);
                for(int i=0;i<18;i++)
                {
                    float t=(i+Repeat(game.Time*2,1))/18;
                    if(!locked && t>.33f && t<.67f) continue;
                    var p=Vector2.Lerp(a,b,t);
                    ink.Mark(ink.gem,p.x*width,p.y+Sin(PI*t)*38,14,locked?0xc69dff:Aqua);
                }
                foreach(var d in game.Dragons)
                {
                    var p=Center(d);
                    float x=p.x*width,y=p.y,s=244*game.Size;
                    bool shield=game.Shielded(d);
                    if(shield) ink.Mark(ink.disc,x,y,s,0x7440ea,.21f);
                    ink.Mark(ink.ring,x,y,s,shield?0xb597ff:Aqua,shield?.79f:.96f);
                    if(shield) ink.Mark(ink.ring,x,y,s*.94f,White,.42f);
                    else for(int i=0;i<4;i++)
                    {
                        float angle=game.Time+i*PI*.5f;
                        ink.Mark(ink.spark,x+.5f*s*Cos(angle),y+.5f*s*Sin(angle),s*.19f,Aqua);
                    }
                }
            }
            if(game.Escorting && game.Flock[0].Live)
            {
                float x=width*(game.Flock[0].x-game.Scroll);
                float s=game.Size;
                ink.Stamp(ink.ring,x,862,103*s,29*s,Aqua);
                for(int side=-1;side<=1;side+=2)
                    ink.Stamp(Texture2D.whiteTexture,x+side*9*s,706+Sin(game.Time*5)*6,27*s,7*s,Aqua,1,side*36);
                if(game.Lead.Charge>0)
                {
                    var p=game.Face;
                    ink.Mark(ink.ring,p.x*width,p.y,s*(176-85*game.Lead.Charge),0xff6538);
                    ink.Mark(ink.ring,p.x*width,p.y,s*(167-85*game.Lead.Charge),Gold);
                }
            }
        }

        void FlightGuide(Shot egg,float width,float time,bool ready)
        {
            // Sample the same projected arc used by AdvanceShots. The marker
            // predicts the impact point, not where a moving dragon will be.
            var span=egg.destination-egg.start;
            span.x*=width;
            float length=span.magnitude;
            if(length<55) return;
            int count=Clamp(RoundToInt(length/27),3,42);
            float drift=Repeat(time*2.4f,1);
            for(int i=0;i<count;i++)
            {
                float t=(i+drift)/count;
                if((1-t)*length<36) break;
                var p=egg.At(t,default);
                float size=Lerp(10,6,t);
                float alpha=Min(1,t*length/30)*(ready?1:.5f);
                ink.Mark(ink.disc,p.x*width,p.y,size+4,Ink,.8f*alpha);
                ink.Mark(ink.disc,p.x*width,p.y,size,ready?White:0xb7bbc5,alpha);
            }
        }

        public void Draw(float width,float time,Siege game,bool cursor,Occasion festival)
        {
            ink.Stamp(ink.vignette,width/2,450,width,900);
            int sky=game==null?0:game.Mission.fight.sky;
            bool snow=sky==1;
            int light=snow?0x9bdeff:sky==2?0xff8531:Gold;
            int center=sky==2?0xffdfa1:White;
            int motes=festival!=Occasion.Off?0:game==null?28:snow?29:15;
            for(int i=0;i<motes;i++)
            {
                float speed=9+Repeat(14.065f*i,35);
                float x=Repeat(765.671f*i+14*time+24*Sin(time*.69f+i),width);
                float rise=Repeat(153.377f*i+speed*time*(snow?1.64f:1),940);
                float y=snow?rise-40:900-rise;
                float a=Clamp01(.46f+.48f*Sin(1.45f*time+i*.71f));
                float r=2+speed*(game==null?.232f:.137f);
                ink.Mark(ink.glow,x,y,4*r,light,a*.58f);
                ink.Mark(i%4==0?ink.spark:ink.gem,x,y,r,center,a);
            }
            if(game==null) return;

            if(game.StoryBoss && game.Phase==Phase.Fight) BossSigns(game,width);
            if(game.Phase==Phase.Fight) ChallengeSigns(game,width);
            pickup.Draw(ink,game,width,time);
            impacts.Draw(game,time,inferno,smoke,casts[(int)Element.Earth]);
            if(gemAge<.84f)
            {
                float f=SmoothStep(0,1,(gemAge-.14f)/.7f);
                float x=Lerp(gemStart.x*width,ink.GemTarget.x,f);
                float y=Lerp(gemStart.y,ink.GemTarget.y,f)-Sin(f*PI)*81;
                float size=(55-26*f)*Min(1,game.Size+.13f);
                ink.Mark(ink.glow,x,y,size*2.2f,Aqua,1-f*.45f);
                ink.Mark(diamond,x,y,size,0xffffff);
            }
            foreach(var dragon in game.Dragons)
            {
                if(game.Phase==Phase.Arrival || (!dragon.Alive && dragon.Fall<.65f))
                    Chain(dragon,width,game.PhaseTime);
                if(!dragon.Alive || dragon.Charge<=0) continue;
                int hot=Elements.Color(dragon.Breath);
                var p=dragon.Mouth;
                float t=dragon.Charge;
                float size=Clamp(dragon.Scale/57,.68f*game.Size,game.Size);
                if(dragon.WindingUp)
                {
                    for(int i=0;i<8;i++)
                    {
                        float a=time*2+i*.7854f;
                        float r=(86-45*t)*size;
                        float x=p.x*width+Cos(a)*r,y=p.y+Sin(a)*r;
                        ink.Mark(ink.glow,x,y,28*game.Size,hot,t);
                        ink.Mark(ink.gem,x,y,10*game.Size,White,t);
                    }
                }
                ink.Mark(ink.glow,p.x*width,p.y,181*t*size,hot,.83f);
                ink.Mark(ink.glow,p.x*width,p.y,88*t*size,White,.69f);
                Ball(p.x*width,p.y,(44+4*Sin(time*26))*t*size,time,dragon.Breath);
            }
            if(game.Nearby is Chicken bird && game.Phase==Phase.Fight)
            {
                int color=!bird.Live?0xff6454:bird.element==Element.Plain?Gold:Elements.Color(bird.element);
                ink.Stamp(ink.ring,width*(bird.x-game.Scroll),863,88*game.Size,28*game.Size,color);
            }
            if(cursor && game.CanAim && game.Aimed)
            {
                float x=game.Target.x*width,y=game.Target.y;
                int color=game.Eggs==0?Hud.LowAmmoColor:game.Ready?Gold:0xb7bbc5;
                if(game.Eggs>0) FlightGuide(game.AimedEgg(),width,time,game.Ready);
                ink.Mark(ink.ring,x,y,40+game.Reload*20,Ink,.83f);
                ink.Mark(ink.ring,x,y,35+game.Reload*20,color);
                ink.Mark(ink.disc,x,y,6,color);
                // Count remaining shells without leaving the target to look down.
                float radius=26+game.Reload*10;
                for(int i=0;i<Siege.Capacity;i++)
                {
                    float a=i*(2*PI/Siege.Capacity);
                    float px=x+radius*Sin(a),py=y-radius*Cos(a);
                    ink.Mark(ink.disc,px,py,7,Ink,.9f);
                    if(i<game.Eggs) ink.Mark(ink.disc,px,py,4.5f,game.Eggs<=2?Hud.LowAmmoColor:Gold);
                }
            }
            foreach(var shot in game.Shots)
                if(shot.spell==Spell.Egg)
                {
                    float x=shot.destination.x*width,y=shot.destination.y;
                    float radius=18+(1-shot.progress)*44;
                    ink.Mark(ink.ring,x,y,radius,White,.9f);
                    ink.Mark(ink.ring,x,y,radius+4,Ink,.67f);
                }
            foreach(var p in game.Shots)
                if(p.spell==Spell.Fire)
                {
                    float sz=game.Size*(1+.12f*Cos(time*14));
                    if(p.GroundHazard) continue;
                    float x=width*(p.target-game.Scroll);
                    sz*=p.Radius/78f;
                    ink.Mark(ink.glow,x,818,Min(235*game.Size,199*sz),Elements.Color(p.element),.72f);
                    ink.Stamp(ink.ring,x,838,164*sz,44*game.Size,0xff4238);
                    ink.Stamp(ink.ring,x,838,(176-p.progress*114)*sz,(48-p.progress*30)*game.Size,White);
                    // Keep the warning above the tallest crown. Only the
                    // ground rings should grow with a dragon's blast radius.
                    float badge=Min(sz,1.13f*game.Size);
                    float y=850-(293+FestivalWardrobe.Headroom(festival))*Min(1,Max(.68f,game.Size));
                    // Rise above the touch controls as the lane approaches a tower.
                    if(!cursor) y=Lerp(485,y,InverseLerp(320,405,Min(x,width-x)));
                    ink.Mark(ink.disc,x,y,46*badge,Ink);
                    ink.Mark(ink.disc,x,y,39*badge,0xfa3134);
                    ink.Mark(ink.exclamation,x,y-1,33*badge);
                }
            foreach(var (shot,age) in landings)
            {
                float size=shot.technique switch {
                    Technique.GroundWave=>43, Technique.Inferno=>104, Technique.Fault=>112, _=>73
                };
                ink.Breath.Submit(game,shot,time,size*Max(.78f,game.Size)*ink.projectileScale,age);
            }
            GunSmoke(game,time);
            DrawGuard(game,time);
            foreach(var (egg,age) in wakes) EggWake(game,egg,time,age);
            foreach(var p in game.Shots) Projectile(game,p,time);
            Afterglow(game,time);
            ink.StackCasts();
            foreach(var p in cloud)
            {
                float a=p.age, f=1-p.age/p.life;
                float x=p.origin.x*width+p.speed.x*a;
                float y=p.origin.y+p.speed.y*a+351*a*a;
                if(p.smoke)
                {
                    ink.Mark(smoke,x,y,p.size*(1.7f-f),p.color,f*.52f);
                    continue;
                }
                ink.Mark(ink.glow,x,y,p.size*2.5f*f,p.color,f);
                float length=p.size*(.35f+.65f*f);
                ink.Stamp(ink.disc,x,y,length*1.32f,length*.52f,p.color,Min(1,3*f),
                    -Atan2(p.speed.y+702*a,p.speed.x)*Rad2Deg);
            }
            if(game.Hurt>.05f)
            {
                int tint=Elements.Color(game.PlayerStatus.Latest);
                ink.Mark(ink.glow,width*game.ScreenPlayer,791,255*game.Size,tint,game.Hurt*.49f);
            }
        }

        // Small trails stay close to the barrel. The much larger warning
        // circles and the egg itself retain their gameplay colours.
        internal void Outfit(int id,Vector2 muzzle,float time,float size,float recoil)
        {
            // Let the launch particles take over from the stationary idle motes.
            if(exhaust.Count>0 && exhaust[^1].age<.19f) return;
            int tint=id switch {
                0=>0xffc768,1=>0xc4abff,2=>0xb6fb62,3=>0x87edff,
                4=>0xffe964,5=>0xff7725,6=>0xfba1eb,_=>0xffd458
            };
            int count=id==0?2:5;
            for(int i=0;i<count;i++)
            {
                float t=Repeat(time*(id==5?1.36f:.69f)+i*.618f,1);
                float x=muzzle.x+size*((i%2==0?1:-1)*(10+8*t)+9*Sin(5*t+2*i));
                float y=muzzle.y-size*(t*(id==5?49:38)+2);
                float a=Sin(PI*t)*.8f;
                float r=size*(6+3*Sin(t*5+i)+recoil*5);
                ink.Mark(ink.glow,x,y,3*r,tint,a*.56f);
                if(id==3)
                    for(int j=0;j<3;j++) ink.Stamp(Texture2D.whiteTexture,x,y,r,1.65f*size,0xdfffff,a,60*j+t*53);
                else if(id==4)
                    ink.Stamp(ink.gem,x,y,r*.4f,r*1.45f,tint,a,30*Sign(Sin(i+time*13)));
                else if(id==2)
                    ink.Stamp(ink.disc,x,y,r*.55f,r,i%2==0?tint:0xff8ea5,a,180*t+i*39);
                else ink.Mark(id is 5 or 0?ink.gem:ink.spark,x,y,r,tint,a);
            }
        }

        void Ball(float x,float y,float size,float t,Element kind)
        {
            if(kind!=Element.Fire)
            {
                int color=Elements.Color(kind);
                ink.Mark(ink.glow,x,y,size*2.4f,color);
                float angle=kind switch
                {
                    Element.Ice=>176+8*Sin(9*t),
                    Element.Earth=>t*142,
                    Element.Shock=>Floor(t*21)*64,
                    _=>-144*t
                };
                ink.Stamp(casts[(int)kind],x,y,size*1.31f,size*1.31f,0xffffff,1,angle);
                if(kind==Element.Thunder)
                {
                    float wave=Repeat(t*3,1);
                    ink.Mark(ink.ring,x,y,size*(.82f+.76f*wave),color,1-wave);
                }
                return;
            }
            ink.Breath.Kindle(new Vector2(x,y),size,t);
        }

        // Hold the return stroke briefly after contact. The discharge
        // follows the original lane through camera movement and deals no damage.
        readonly List<(Shot shot,float age)> strikes=new(3);
        readonly List<(Shot shot,float age)> landings=new(6);
        const float StrikeLife=.36f;
        internal void Discharge(Shot shot)
        {
            if(shot.spell==Spell.Egg) wakes.Add((shot,0));
            else if(shot.technique is Technique.Arc or Technique.Thunderbolt) strikes.Add((shot,0));
            else if(shot.element is Element.Fire or Element.Ice or Element.Earth) landings.Add((shot,0));
        }

        void ContactLight(Vector2 p,float radius,float intensity,bool violet)
        {
            ink.Mark(ink.glow,p.x,p.y,3.7f*radius,violet?0xbb55ff:0xff9214,.73f*intensity);
            ink.Mark(ink.glow,p.x,p.y,1.85f*radius,0xffda49,intensity);
            ink.Stamp(ink.glow,p.x,p.y,2.65f*radius,.23f*radius,White,intensity,6);
            ink.Stamp(ink.glow,p.x,p.y,.3f*radius,1.59f*radius,0xffffaf,intensity,-18);
            ink.Mark(ink.disc,p.x,p.y,.16f*radius,0xffffff,intensity);
        }

        void Afterglow(Siege g,float time)
        {
            foreach(var (shot,age) in strikes)
            {
                bool violet=shot.technique==Technique.Thunderbolt;
                float t=age/StrikeLife;
                float fade=(1-t)*(1-t);
                float scale=Max(.68f,g.Size);
                var hit=new Vector2((shot.target-g.Scroll)*g.Width,842);
                var origin=violet?shot.ThunderSource(g.Scroll):shot.caster?.Mouth??shot.start;
                origin.x*=g.Width;
                float flash=1-SmoothStep(0,1,t*1.56f);
                if(flash>0)
                    ink.Zap(origin,hit,scale*(1.2f+2.65f*flash),flash,time,violet);
                ContactLight(hit,scale*(118-65*t),1-t,violet);
                ink.Stamp(ink.glow,hit.x,hit.y,scale*(240+138*t),scale*47,Gold,fade);
                for(int side=-1;side<=1;side+=2)
                {
                    var end=hit+new Vector2(side*(90+45*t),-9+5*Sin(37*age+side))*scale;
                    ink.Zap(hit,end,1.74f*scale,fade,time+side,violet);
                }
                for(int j=0;j<11;j++)
                {
                    float angle=.08f+2.98f*Repeat(j*.618f,1);
                    float r=(20+146*t)*(.61f+.38f*Cos(j*17))*scale;
                    var pos=hit+new Vector2(Cos(angle)*r,-Sin(angle)*r+44*t*t);
                    ink.Stamp(ink.glow,pos.x,pos.y,(36+6*Sin(j))*scale*(1-t),4*scale,
                        j%3==0?White:Gold,1-t,angle*Rad2Deg);
                }
            }
        }

        void SkyStrike(Siege g,Shot shot,Vector2 tip,float time)
        {
            var source=shot.ThunderSource(g.Scroll);
            source.x*=g.Width;
            float t=shot.progress;
            float scale=Max(.68f,g.Size)*ink.projectileScale;
            float charge=SmoothStep(0,1,t/.68f);
            if(t<.3f)
            {
                var start=new Vector2(shot.start.x*g.Width,shot.start.y);
                ink.Zap(start,tip,1.8f*scale,.8f,time,true);
            }
            else if(t<.68f)
            {
                for(int j=0;j<3;j++)
                {
                    float angle=time*6+j*2.0944f;
                    var edge=source+new Vector2(Cos(angle),Sin(angle))*(58+11*Sin(time*26+j))*scale;
                    ink.Zap(edge,source,1.45f*scale,.84f*charge,time+j,true);
                }
            }
            else
            {
                ink.Zap(source,tip,3.2f*scale,1,time,true);
                ContactLight(source,41*scale,.85f,true);
            }
            ContactLight(tip,(37+42*charge+5*Sin(36*time))*scale,1,true);
        }

        void Projectile(Siege g,Shot p,float t)
        {
            bool egg=p.spell==Spell.Egg,fire=p.spell==Spell.Fire;
            float s=egg?39-16*p.progress:fire?34+39*p.progress:61;
            s*=Max(.78f,g.Size)*ink.projectileScale;
            float x=p.position.x*g.Width,y=p.position.y;
            int color=Elements.Color(p.element);
            if(p.vent)
            {
                float rise=850-y;
                ink.Stamp(ink.glow,x,847-rise*.5f,188*g.Size,49+rise*2,Flame,.72f);
                for(int i=-1;i<=1;i++)
                {
                    float h=14+rise*(i==0?1.16f:.78f)+7*Sin(21*t+i);
                    ink.Stamp(inferno,x+44*i*g.Size,846-h*.5f,65*g.Size,h,White);
                }
                return;
            }
            if(fire && p.technique!=Technique.Basic)
            {
                float a=p.progress;
                switch(p.technique)
                {
                    case Technique.Inferno:
                        s*=1.69f;
                        break;
                    case Technique.Thunderbolt:
                        SkyStrike(g,p,new Vector2(x,y),t);
                        return;
                    case Technique.Fault:
                        s*=1.48f;
                        break;
                    case Technique.GroundWave:
                        ink.Stamp(ink.glow,x,827,114*g.Size,65*g.Size,color);
                        for(int j=0;j<4;j++)
                        {
                            float side=Sign(p.target-p.start.x)*(p.rebound && a>.5f?-1:1);
                            float tx=x-side*16*j*g.Size;
                            ink.Stamp(casts[(int)Element.Earth],tx,833+j*4,32*g.Size,(68-j*11)*g.Size,
                                White,1-j*.2f,14*Sin(t*27+j));
                        }
                        return;
                    case Technique.StaticField:
                        float radius=Min(g.Size*p.Radius,g.Width*.21f);
                        float fade=Clamp01((1-a)*8);
                        ink.Stamp(ink.glow,x,827,radius*2.6f,107*g.Size,color,.92f*fade);
                        ink.Stamp(ink.ring,x,839,radius*2,38*g.Size,color,fade);
                        ink.Stamp(ink.ring,x,839,radius*2*(1-a),38*g.Size*(1-a),White,fade);
                        ink.Zap(new Vector2(x-radius,836),new Vector2(x+radius,836),2.12f*g.Size,fade,t);
                        Ball(x,821+Sin(t*14)*5,36*g.Size*fade,t,Element.Shock);
                        return;
                    case Technique.Arc:
                        float opposite=x-2*p.spread*Sin(a*PI)*g.Width;
                        var origin=p.caster?.Mouth??p.start;
                        origin.x*=g.Width;
                        var near=new Vector2(x,y);
                        var far=new Vector2(opposite,y);
                        float power=Max(.68f,g.Size)*ink.projectileScale;
                        bool split=Abs(opposite-x)>24*power;
                        ink.Zap(origin,near,3.32f*power,1,t,split:split?far:null);
                        ContactLight(origin,38*power,.95f,false);
                        if(split) ContactLight(far,s*.75f,.86f,false);
                        ContactLight(near,s*1.06f,1,false);
                        return;
                }
            }
            if(egg)
            {
                EggWake(g,p,t,0);
                ink.Mark(ink.glow,x,y,2.2f*s,p.element==Element.Plain?Gold:color,.8f);
                if(p.element!=Element.Plain)
                {
                    s*=1.32f;
                    for(int i=5;i>0;i--)
                    {
                        float trail=p.progress-i*.017f;
                        if(trail<0) continue;
                        var q=p.At(trail,g.Face);
                        ink.Mark(ink.glow,q.x*g.Width,q.y,s*(1.13f-.12f*i),color,.46f-.075f*i);
                    }
                }
                ink.Stamp(shells[(int)p.element],x,y,s*1.18f,s*1.18f,0xffffff,1,18*Sin(p.progress*PI*3));
                return;
            }
            if(p.spell==Spell.Riposte)
            {
                // Retain the reflected element at the head. The shield
                // supplies the wake instead of the incoming attack's tail.
                if(p.element is Element.Fire or Element.Ice) ink.Breath.Submit(g,p,t,s*.62f);
                else Ball(x,y,s*.78f,t,p.element);
                return;
            }
            if(p.element is Element.Fire or Element.Ice)
            {
                ink.Breath.Submit(g,p,t,s);
                return;
            }
            for(int i=14;i>0;i--)
            {
                float f=1-i/15f,progress=p.progress-i*.014f;
                if(progress<0) continue;
                var a=p.At(progress,(p.caster??g.Lead).Face,g.Scroll);
                float wobble=Sin(t*28+i*1.94f)*s*.33f*(1-f);
                float tx=a.x*g.Width+wobble;
                ink.Mark(ink.glow,tx,a.y,s*f*1.6f,color,.8f*f);
                if(p.element==Element.Earth)
                    ink.Stamp(casts[(int)p.element],tx+wobble,a.y,s*.38f*f,s*.35f*f,White,.89f,t*93+i*80);
                else ink.Mark(ink.gem,tx+wobble,a.y,s*.19f*f,White,.84f);
            }
            Ball(x,y,s,t,p.element);
        }
    }
}
