using UnityEngine;
using static UnityEngine.Mathf;

namespace Emberkeep
{
    internal enum Species { Cinder, Glacia, Vesper, Bramble, Volta }
    internal enum Technique { Basic, Inferno, Hail, Thunderbolt, Fault, Arc, GroundWave, StaticField }

    internal readonly struct Encounter
    {
        public readonly Species first,second;
        public readonly int health,other,sky;
        public bool Pair => other>0;
        public Encounter(Species first,int health,int sky,Species second=default,int other=0)
        {
            this.first=first; this.health=health; this.sky=sky;
            this.second=second; this.other=other;
        }

        public static readonly Encounter[] All={
            new(Species.Cinder,24,0),
            new(Species.Glacia,40,1),
            new(Species.Vesper,56,2),
            new(Species.Bramble,68,0),
            new(Species.Volta,60,1),
            new(Species.Cinder,52,0,Species.Glacia,48),
            new(Species.Bramble,40,1,Species.Volta,40),
            new(Species.Vesper,56,2,Species.Glacia,56)
        };

        public string Label => Pair ? first+" + "+second : first.ToString();
    }

    // Per-dragon simulation. The slot fixes ownership of damage, breath and
    // reflected shots even after a partner has fallen.
    internal sealed class Raider
    {
        public readonly Species Kind;
        public readonly int Slot, MaxHealth;
        public readonly Conditions Status=new();
        public readonly string Name;
        public int Health;
        public bool Alive => Health>0;
        public float Ratio => (float)Health/MaxHealth;
        public float Flash,Flinch,Charge,Fall;
        // Let the jaw close after release without keeping the warning active.
        public float Gape { get; private set; }
        public float Focus { get; private set; }
        public float Yaw,Bank,Scale;
        public Vector2 Boss,Face,Mouth,Belly,Chin;
        public Element Breath { get; private set; }
        public Technique Attack { get; private set; }
        public bool WindingUp => Alive && Attack!=Technique.Basic && Charge>0;
        public string Warning => Attack switch {
            Technique.Inferno=>"INFERNO",
            Technique.Hail=>"ICE RAIN",
            Technique.Thunderbolt=>"THUNDERCLAP",
            Technique.Fault=>"FAULT LINE",
            Technique.Arc=>"ARC TRAP",
            _=>""
        };

        readonly bool paired;
        readonly System.Random random;
        readonly Mission mission;
        int volley,remaining;
        int bossRegion=-1,voice;
        bool enraged;
        public void Enrage() => enraged=true;
        bool midVolley;
        float next,windup,clock,turn,angle,height;
        Vector2 drift,desired,offset;
        // Preserve the old third-duel timebase, slowed by eight percent.
        internal const float VesperSpeed=.92f;

        public Raider(Species species,int slot,int hp,bool pair,System.Random random,Mission mission)
        {
            Kind=species; Name=species.ToString().ToUpperInvariant();
            Slot=slot; MaxHealth=Health=hp; paired=pair; this.random=random;
            this.mission=mission;
            Plan();
            next=(species==Species.Cinder?1.85f:1.62f)+slot*1.47f+.8f*mission.Grace;
        }

        void Plan(bool cycle=false)
        {
            bool firstDuel=mission.Grace==1;
            bool special=firstDuel?volley%4==2:volley%(enraged?2:3)==1;
            var source=bossRegion switch {
                4 or 6=>Species.Vesper,
                8=>(Species)(voice%5),
                _=>cycle?(Species)((volley/2)%5):Kind
            };
            Attack=special ? source switch {
                Species.Cinder=>Technique.Inferno, Species.Glacia=>Technique.Hail,
                Species.Vesper=>Technique.Thunderbolt, Species.Bramble=>Technique.Fault,
                _=>Technique.Arc
            } : Technique.Basic;
            Breath=special ? source switch {
                Species.Cinder=>Element.Fire,Species.Glacia=>Element.Ice,
                Species.Vesper=>Element.Thunder,Species.Bramble=>Element.Earth,
                _=>Element.Shock
            } : Elements.Attack((int)Kind,volley);
            windup=special?1.06f:Kind switch {
                Species.Cinder=>.72f, Species.Bramble=>.63f, Species.Vesper=>.39f, _=>.51f };
            windup+=.18f*mission.Grace;
            remaining=special ? (source==Species.Glacia && bossRegion!=2?3:1) : Kind switch {
                Species.Glacia=>2, Species.Vesper=>volley%2==0?2:1,
                Species.Volta=>2,_=>1
            };
            if(mission.Grace>=.75f) remaining=Min(remaining,special?2:1);
        }

        void Steer(float dt)
        {
            turn-=dt;
            if(turn<=0)
            {
                float Rand()=>(float)random.NextDouble();
                turn=.40f+.86f*Rand();
                float direction=Rand()*2*PI;
                desired=new Vector2(Cos(direction),Sin(direction))*(.58f+.42f*Rand());
            }
            drift=Vector2.MoveTowards(drift,desired,dt*4.7f);
            offset+=(drift-offset)*Min(1,dt*2.8f);
        }

        public void Tick(Siege game,float dt)
        {
            Flash=Max(0,Flash-dt*6.8f);
            Flinch=Max(0,Flinch-dt/.52f);
            Gape=Max(0,Gape-5.5f*dt);
            // Keep sight of Pip between breaths, even if frost slows the volley.
            if(!midVolley || !Alive) Focus=Max(0,Focus-2.5f*dt);
            if(!Alive) { Fall+=dt; Pose(game); return; }
            if(game.Phase==Phase.Arrival) { Pose(game); return; }
            // A steady first target. The lesson releases one real fireball
            // when the player has connected with the first egg.
            if(game.Practice)
            {
                if(game.ShotsHit>0 && game.Returns==0) Focus=Gape=1;
                clock+=dt*.14f;
                Pose(game);
                return;
            }

            if(game.Escorting)
            {
                Gape=Focus=Charge;
                clock+=dt*.68f;
                angle+=dt*.83f;
                height+=dt*.92f;
                Pose(game);
                return;
            }
            float old=next;
            next-=dt*Status.AttackRate;
            Charge=Clamp01(1-next/windup);
            Gape=Max(Charge,Gape);
            Focus=Max(Focus,Clamp01(Charge*1.32f));
            float travel=dt*Status.Movement*(1-.32f*mission.Grace);
            if(Kind==Species.Vesper)
            {
                travel*=VesperSpeed;
                Steer(travel);
                angle+=travel*(1.05f+.115f*(1-Ratio));
                height+=travel*(1.76f+.21f*Sin(angle));
            }
            clock+=travel;
            Pose(game);
            if(old>windup && next<=windup) game.Signal?.Invoke(Cue.Warn,Mouth);
            if(next>0) return;

            game.Cast(this);
            remaining--;
            midVolley=remaining>0;
            if(midVolley)
            {
                next=Attack==Technique.Hail?.39f:Kind switch {
                    Species.Glacia=>.67f, Species.Vesper=>.44f, _=>.36f };
                windup=next*.75f;
            }
            else
            {
                float pause=Kind switch {
                    Species.Cinder=>2.54f, Species.Glacia=>2.2f,Species.Vesper=>1.86f,
                    Species.Bramble=>2.38f, _=>1.96f };
                bool together=paired && game.Dragons[1-Slot].Alive;
                next=(pause-.28f*(1-Ratio))*(together?1.56f:1)+(Attack==Technique.Basic?0:.45f);
                // Give the cart time to brake and shoot between a returning
                // root or thunder echo and the next regular volley.
                if(Attack!=Technique.Basic && game.StoryBoss)
                    next+=game.Mission.region switch { 3=>.60f,4=>.70f,_=>0 };
                next/=game.Mission.pace;
                if(Attack!=Technique.Basic) voice++;
                volley++;
                bossRegion=game.StoryBoss?game.Mission.region:-1;
                Plan(game.Mission.trial==Trial.Dawn);
            }
            Charge=0;
        }

        public void Pose(Siege game)
        {
            float t=clock,x,y,tilt,depth;
            switch(Kind)
            {
                // Long, weighty turns with a slow vertical dip.
                case Species.Cinder:
                    x=.295f*Sin(.58f*t);
                    y=370+57*Sin(.87f*t-.4f)+13*Cos(t*2.1f);
                    tilt=.63f*Cos(.58f*t);
                    depth=.55f+.38f*Cos(.74f*t);
                    break;
                // A smooth figure eight, with a long glide across the top.
                case Species.Glacia:
                    x=.312f*Sin(.81f*t);
                    y=330+100*Sin(1.62f*t-.36f);
                    tilt=.82f*Cos(.81f*t);
                    depth=.5f+.45f*Sin(.81f*t+.3f);
                    break;
                case Species.Vesper:
                    x=.232f*Sin(angle)+.041f*Sin(angle*2.73f)+.094f*offset.x;
                    y=354+93*Sin(height)+22*Cos(height*1.73f)+72*offset.y+6*Cos(t*5.8f);
                    tilt=Clamp(Cos(angle)*.64f+.23f*Cos(angle*2.73f)+.57f*(drift.x-offset.x),-1,1);
                    depth=.5f+.5f*Cos(angle*1.28f+1);
                    break;
                // Bramble plants at each corner before diving down the wall.
                case Species.Bramble:
                    x=.29f*Clamp(1.45f*Sin(.91f*t),-1,1);
                    y=270+168*SmoothStep(0,1,.5f+.5f*Sin(1.82f*t+1.2f));
                    tilt=.66f*Cos(.91f*t);
                    depth=.5f+.43f*Sin(1.82f*t+1.2f);
                    break;
                default:
                    // Volta snaps between alternating high and low perches.
                    // Leave a full egg flight between dashes, especially at the first meeting.
                    float beat=mission.watch?1.23f:Lerp(1.86f,1.53f,mission.region/8f);
                    int step=FloorToInt(t/beat);
                    float dash=SmoothStep(0,1,Repeat(t,beat)/(mission.watch?.76f:.82f));
                    float Perch(int i)=>.30f*Sin(2.36f*i+.4f);
                    x=Lerp(Perch(step),Perch(step+1),dash);
                    y=342+104*Cos(PI*(step+dash));
                    tilt=Sign(Perch(step+1)-Perch(step))*Sin(dash*PI);
                    depth=.3f+.6f*Sin(dash*PI);
                    break;
            }
            float scale=game.Size*(44+19*depth+Min((int)Kind,2)*1.5f);
            if(paired)
            {
                // Offset the two flight lanes vertically on a narrow phone.
                bool narrow=game.Width<825;
                float side=Slot==0?-1:1;
                x=side*(narrow?.17f:.222f)+x*(narrow?.195f:.35f);
                y=narrow?401+side*78+(y-346)*.30f:350+side*28+(y-346)*.60f;
                scale*=narrow?.71f:.82f;
            }
            else if(game.Width<765)
            {
                x*=Lerp(.73f,1,InverseLerp(390,765,game.Width));
                y=386+(y-346)*.76f;
            }
            // Reserve headroom for the new antlers and crests at the top
            // of each path. Ease the high turn so it never becomes a stop.
            float clearance=Kind switch
            {
                Species.Bramble=>4.17f, Species.Glacia=>3.31f,
                Species.Vesper=>3.15f, Species.Cinder=>3.19f, _=>2.71f
            };
            float ceiling=Min(Kind==Species.Bramble?392:339,128+scale*clearance);
            if(y<ceiling+52) y=ceiling+52*Exp((y-ceiling-52)/52);
            // Leave the outer primaries room at the edges of the arena.
            // Paired opponents stay in their own lanes on narrow screens.
            if(game.Width>=825)
            {
                float lane=paired?(Slot==0?-.222f:.222f):0;
                float travel=paired?.118f:.32f;
                // Glacia's right streamer reaches beyond her wing when
                // banking. Ease the outer arc to include its full sweep.
                float sweep=Kind==Species.Glacia?SmoothStep(0,1,Clamp01((x-lane)/travel)):0;
                float space=.5f-Abs(lane)-(4.61f+1.11f*sweep)*scale/game.Width;
                x=lane+(x-lane)*Clamp(space/travel,paired?.76f-.28f*sweep:.76f,1);
            }
            // The neck tracks Pip independently of the flight path.
            Yaw=-tilt*29;
            Bank=-tilt*(Kind==Species.Cinder?8:14);
            if(Flinch>0 && Alive)
            {
                float dip=Sin(PI*Pow(1-Flinch,.64f));
                y+=42*dip;
                Bank+=11*dip;
            }
            if(game.Phase==Phase.Arrival)
            {
                float approach=SmoothStep(0,1,game.PhaseTime/1.25f);
                scale*=.19f+.81f*approach;
                y-=135*(1-approach);
                x+=(Slot==0?.155f:-.155f)*(1-approach);
                Yaw*=approach;
            }
            if(!Alive)
            {
                // Dip as the links snap, then bank away into the light.
                float side=paired?(Slot==0?-1:1):Sign(x);
                float escape=SmoothStep(0,1,Max(0,(Fall-.24f)/1.21f));
                Bank+=side*(21*Sin(PI*Fall/.80f)-14*escape);
                Yaw=Lerp(Yaw,-side*136,escape);
                x+=side*.18f*escape;
                y+=53*Sin(PI*Min(Fall/.68f,1))-773*escape;
                scale*=1-.74f*escape;
            }
            // FlyRig converts this projection size to distance. Pull just the
            // flight lanes back, keeping the cart, deck and aim plane aligned.
            Scale=scale*(paired?.93f:.94f);
            Boss=new Vector2(.5f+x,y);
        }
    }
}
