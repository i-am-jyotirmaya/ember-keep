using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Emberkeep
{
    internal enum Phase { Arrival, Fight, Falling, Forge, Victory, Defeat }
    internal enum Cue { Launch, Strike, Warn, Flame, Damage, Guard, Return, Reward, Clear, Lost, Click, Start, Splat, Diamond, Revive, Bell, Daybreak, Chorus, Sixth }
    internal enum Spell { Egg, Fire, Riposte }

    internal struct Orders
    {
        public float axis;
        public float? destination;
        public Vector2? aimPoint, aimStick;
        public bool firing, guard, pickup;
        public bool Moving => destination.HasValue || Abs(axis)>.01f;
    }

    // Egg endpoints stay on screen. Incoming shots target lanes on the
    // longer deck, so their projected destination follows the camera.
    internal struct Shot
    {
        internal const float EggArc=4*126;
        internal const float ReturnDuration=.448f;
        public Spell spell;
        public Element element;
        public Vector2 start, position, destination;
        public float progress, duration, target;
        public Raider caster;
        public Technique technique;
        public float spread;
        public bool rebound,vent,echo;
        // Capture the cosmetic at launch. Changing outfits in a pause must
        // not recolor an egg already in the air.
        public int outfit,reflection;
        public bool GroundHazard => technique is Technique.GroundWave or Technique.StaticField;
        public float Radius => technique switch {
            Technique.Inferno=>144,Technique.Arc or Technique.StaticField=>115,Technique.GroundWave=>52,_=>78
        };
        public Vector2 At(float p,Vector2 boss,float scroll=0)
        {
            if(spell==Spell.Egg)
            {
                // Projected arc only. The destination is in the dragon's
                // plane, while every earlier point is in front of it.
                return Vector2.Lerp(start,destination,p)+Vector2.down*(EggArc*p*(1-p)*duration);
            }
            if(spell==Spell.Riposte)
                return Vector2.Lerp(start,boss,p)+new Vector2(0,-92*Sin(PI*p));
            float lane=target-scroll;
            if(vent) return new Vector2(lane,845-122*Pow(p,8));
            if(technique==Technique.StaticField) return new Vector2(lane,838);
            if(technique==Technique.Hail)
                return new Vector2(lane+spread*(1-p),Lerp(64,842,p*p));
            if(technique==Technique.Thunderbolt)
            {
                var cloud=ThunderSource(scroll);
                if(p<.3f) return Vector2.Lerp(start,cloud,SmoothStep(0,1,p/.3f));
                return Vector2.Lerp(cloud,new Vector2(lane,842),Clamp01((p-.68f)/.32f));
            }
            if(technique==Technique.Arc)
                return new Vector2(Lerp(start.x,lane,p)+spread*Sin(p*PI),Lerp(start.y,842,p));
            if(technique==Technique.GroundWave)
            {
                float travel=rebound?1-Abs(1-2*p):p;
                return new Vector2(Lerp(start.x,target,travel)-scroll,844-15*Sin(PI*travel));
            }
            if(technique==Technique.Inferno || technique==Technique.Fault)
                return new Vector2(Lerp(start.x,lane,p),Lerp(start.y,842,p)-196*Sin(PI*p));
            return new Vector2(Lerp(start.x,lane,p),
                Lerp(start.y,842,p)-82*Sin(p*PI));
        }

        public Vector2 ThunderSource(float scroll) => new(target-scroll,158);
    }

    internal sealed partial class Siege
    {
        public static readonly string[] Names=Array.ConvertAll(Encounter.All,e=>e.Label);
        public const float SpawnInterval=6;
        public float NextHen { get; private set; }
        public readonly Conditions PlayerStatus=new();
        public Raider[] Dragons { get; private set; }
        public Raider Lead => Dragons[0].Alive || Dragons.Length==1 ? Dragons[0] : Dragons[1];
        public Conditions DragonStatus => Lead.Status;
        public Element Breath => Lead.Breath;
        public float Flinch => Lead.Flinch;
        public int Kills { get; private set; }
        public int Pickups { get; private set; }
        public int Enemy => Dragons[0].Health+(Dragons.Length>1?Dragons[1].Health:0);
        public float LifeRatio => (float)Enemy/(Mission.fight.health+Mission.fight.other);
        public Vector2 Face => Lead.Face;
        public Vector2 Belly => Lead.Belly;
        readonly Queue<Element> special=new(Capacity);
        public Element Loaded => special.Count>0 ? special.Peek() : Element.Plain;
        public int HensLeft { get; private set; }
        public const float PickupSeconds=.66f;
        public float NetTime { get; private set; }
        public float PickupPhase => 1-NetTime/PickupSeconds;
        public int Collected { get; private set; }
        public int CatchSlot { get; private set; }
        public int ReachSide { get; private set; }
        public Element CatchKind { get; private set; }
        public Vector2 Hoop;
        public float NetX { get; private set; }
        public float CatchYaw { get; private set; }
        public float CatchHop { get; private set; }
        public int FullLife { get; private set; }=5;
        public Phase Phase { get; private set; }
        public int Round { get; private set; }
        public float Health { get; private set; }=5;
        public int Score { get; private set; }
        public int ShotsFired { get; private set; }
        public int ShotsHit { get; private set; }
        public int Returns { get; private set; }
        int returnsAtStart;
        internal int RoundReturns => Returns-returnsAtStart;
        internal int RoundHits => roundHits;
        internal int RoundShots => roundFired;
        internal int RoundScore => Score-scoreAtStart;
        int scoreAtStart;
        internal string DefeatTip { get; private set; }
#if EMBERKEEP_STUDY || UNITY_EDITOR
        internal Element? FatalElement { get; private set; }
#endif
        public int Accuracy => ShotsFired==0 ? 0 : RoundToInt(100f*ShotsHit/ShotsFired);
        public int Bonus { get; private set; }
        public float Player { get; private set; }=.5f;
        // One unit spans a viewport. The rail extends past both edges.
        float extension;
        public float Scroll => extension*(Player-.5f)/Max(.01f,Player<.5f?.5f-left:right-.5f);
        public float ScreenPlayer => Player-Scroll;
        public readonly Diamonds Wallet;
        internal int ReviveCount { get; private set; }
        internal int DiamondRevives { get; private set; }
        public bool Revived => ReviveCount>0;
        internal bool Recoverable => Phase==Phase.Defeat && !Practice && !NestLost;
        internal bool CanWatch => Recoverable && !Revived;
        internal long RevivePrice => Diamonds.Cost*(1L+DiamondRevives);
        public bool CanRevive => Recoverable && Wallet.Balance>=RevivePrice;
        public float Time { get; private set; }
        public float Elapsed { get; private set; }
        public float PhaseTime { get; private set; }
        public float Guard { get; private set; }
        internal float GuardDuration => extended?.55f:.37f;
        // Time since raising or lowering, including the longer guard upgrade.
        internal float GuardPoseAge => Guard>0?GuardDuration-Guard:CooldownMax-Cooldown-GuardDuration;
        internal int GuardOutfit { get; private set; }
        internal WardPose Ward;
        public float Cooldown { get; private set; }
        public const int Capacity=12;
        public int Eggs { get; private set; }
        public bool EggsFull => Eggs>=Capacity;
        public float FullBasketTime { get; private set; }
        public const float FullBasketSeconds=1.65f;
        public Vector2 Target { get; private set; }=new(.5f,350);
        internal string BlockedShot { get; private set; }
        float blockedTime;
        public float Reload => Clamp01(nextShot/(fast?.48f:.68f));
        public bool CanAim => Phase==Phase.Fight && settle<=0 && planted<=0 && !PlayerStatus.Stunned;
        public bool Ready => CanAim && BellEcho<=0 && Eggs>0 && nextShot<=0 && PlayerStatus.AttackRate>0;
        public bool Aimed { get; private set; }
        internal int Outfit;
        public Vector2 Aim { get; private set; }=Vector2.down;
        public readonly Chicken[] Flock={new(0),new(1),new(2),new(3)};
        float kickTime;
        // A quick kick into the carriage, then a slower return past rest
        // and a small spring back. The aim point stays locked during recoil.
        public float Recoil
        {
            get
            {
                if(kickTime<=0) return 0;
                float t=.34f-kickTime;
                if(t<.045f) return SmoothStep(.35f,1,t/.045f);
                if(t<.245f) return SmoothStep(1,-.095f,(t-.045f)/.20f);
                return SmoothStep(-.095f,0,(t-.245f)/.095f);
            }
        }
        public float Hurt { get; private set; }
        public float Shake { get; private set; }
        public float Immunity { get; private set; }
        internal const float ReflectSeconds=6f, QuickSeconds=4.5f, SwiftSeconds=3.5f;
        public float CooldownMax => Escorting?2.5f:Max(3f,Min(swift?SwiftSeconds:quickGuard?QuickSeconds:ReflectSeconds,
            ReflectSeconds-.9f*Rank(Gear.Shield))-.35f*Perk(Boon.Clockwork));
        internal bool Practice { get; set; }
        public string Notice { get; private set; }
        public float NoticeTime { get; private set; }
        public readonly List<Shot> Shots=new(40);
        public Action<Cue,Vector2> Signal;
        public Action<Siege,Raider> PrepareCast;
        public Action<Element,bool> Inflict;
        // Direct hits only. Residual burn ticks need no second cry.
        public Action<Species?> HurtVoice;
        public Action<bool> HenVoice;
        public Action<Shot> Discharge;
        public Action<Shot> ReturnFlight;
        readonly Func<Siege,Raider,Vector2,HitPart> resolveEgg;
        public Action<Siege,Raider,Shot,HitPart> Impact;
        public Vector2 Muzzle, Pivot;
        public float Width=1600, Size=1;
        float velocity, nextShot, left, right, settle, planted;
        int spawnIndex,roundFired,roundHits,heavyCount,extraAmmo;
        bool fast, heavy, quickGuard, rations, extended, enchanted, power, mend, swift, counter;
        readonly System.Random flightRandom;
        public Siege(Func<Siege,Raider,Vector2,HitPart> resolveEgg,int? seed=null,Diamonds wallet=null,int level=0,
            SkyProgress profile=null,Mission? mission=null)
        {
            this.resolveEgg=resolveEgg;
            this.profile=profile;
            expedition=mission;
            run=mission?.watch==true?profile.Watch:null;
            Wallet=wallet??new Diamonds();
            flightRandom=seed.HasValue?new System.Random(seed.Value):new System.Random();
            Begin(level);
        }

        int taskDay;

        void Begin(int round)
        {
            var now=DateTime.Now;
            taskDay=DailyTask.Day(now);
            profile?.Today(now);
            Round=round;
            ReviveCount=DiamondRevives=0;
            BlockedShot=null;
            Phase=Phase.Arrival;
            PhaseTime=Elapsed=velocity=Cooldown=Guard=Immunity=Hurt=kickTime=0;
            FullBasketTime=NoticeTime=nextShot=settle=planted=NetTime=Shake=0;
            Rules(round);
            var encounter=Mission.fight;
            Dragons=new Raider[encounter.Pair?2:1];
            Dragons[0]=new Raider(encounter.first,0,encounter.health,encounter.Pair,flightRandom,Mission);
            if(encounter.Pair) Dragons[1]=new Raider(encounter.second,1,encounter.other,true,flightRandom,Mission);
            Aim=Vector2.down;
            Aimed=false;
            Eggs=StartingEggs;
            HensLeft=Flock.Length;
            NextHen=Respawn;
            spawnIndex=0;
            special.Clear();
            PlayerStatus.Clear();
            foreach(var bird in Flock) bird.Spawn(Elements.Hen(round,spawnIndex++));
            BeginChallenge();
            roundFired=roundHits=0;
            scoreAtStart=Score;
            returnsAtStart=Returns;
            DefeatTip=null;
            Player=.5f;
            Shots.Clear();
            foreach(var enemy in Dragons) enemy.Pose(this);
        }

        public bool Revive(bool rewarded=false)
        {
            if(rewarded)
            {
                if(!CanWatch) return false;
            }
            else
            {
                if(!CanRevive || !Wallet.Spend((int)RevivePrice)) return false;
                DiamondRevives++;
            }
            // Resume the frozen simulation. Only Pip's life and the existing
            // safety window change. In particular, do not re-plan a volley.
            ReviveCount++;
            Phase=Phase.Fight;
            Health=Min(3,FullLife);
            Immunity=2;
            DefeatTip=null;
            Tell("BACK IN ACTION");
            Signal?.Invoke(Cue.Revive,new Vector2(ScreenPlayer,773));
            return true;
        }

        public void Upgrade(bool first)
        {
            if(Phase!=Phase.Forge) return;
            ApplyChoice(Round,first);
            Health=Min(FullLife,Health+(rations?2:1));
            Begin(Round+1);
        }

        void ApplyChoice(int round,bool first)
        {
            if(first) choices|=1<<round;
            switch(round)
            {
                case 0: if(first) fast=true; else Health=++FullLife; break;
                case 1: if(first) heavy=true; else quickGuard=true; break;
                case 2: if(first) extraAmmo+=3; else rations=true; break;
                case 3: if(first) enchanted=true; else extended=true; break;
                case 4: if(first) power=true; else mend=true; break;
                case 5: if(first) counter=true; else swift=true; break;
                case 6: if(first) extraAmmo=Capacity; else Health=FullLife; break;
            }
        }

        void Tell(string message)
        {
            Notice=message;
            NoticeTime=.92f;
        }

        public void Step(float dt, Orders input)
        {
            if(Phase is Phase.Forge or Phase.Defeat or Phase.Victory) return;
            Time+=dt;
            PhaseTime+=dt;
            PhasePulse=Max(0,PhasePulse-dt);
            NoticeTime=Max(0,NoticeTime-dt);
            FullBasketTime=Max(0,FullBasketTime-dt);
            kickTime=Max(0,kickTime-dt);
            NetTime=Max(0,NetTime-dt);
            Hurt=Max(0,Hurt-dt*3);
            Shake=Max(0,Shake-dt*.27f);
            Immunity=Max(0,Immunity-dt);

            Cooldown=Max(0,Cooldown-dt);
            Guard=Max(0,Guard-dt);

            if(Phase==Phase.Falling)
            {
                foreach(var enemy in Dragons) enemy.Tick(this,dt);
                if(PhaseTime>1.45f)
                {
                    Phase=Expedition || Round==Encounter.All.Length-1?Phase.Victory:Phase.Forge;
                    PhaseTime=0;
                }
                return;
            }

            if(PlayerStatus.Tick(dt) && !(Revived && Immunity>1))
            {
                Wound(.5f,new Vector2(ScreenPlayer,749));
                if(Phase==Phase.Defeat) return;
            }
            foreach(var enemy in Dragons)
            {
                if(!enemy.Alive || !enemy.Status.Tick(dt)) continue;
                Hit(enemy,enemy.Boss,2);
                if(Phase==Phase.Falling) { Shots.Clear(); return; }
            }

            // Held aim is resolved before substepping. A stray tap while
            // already steering still must not fire a delayed shot.
            bool launch=input.firing && Ready && Aimed && !input.Moving;
            // Explain the rejected edge at the basket. Never enqueue it or
            // overwrite a hazard warning. A cancelled drag has no firing edge.
            if(BlockedShot!=null && (launch || (blockedTime-=dt)<=0)) BlockedShot=null;
            if(input.firing && !launch)
            {
                BlockedShot=Phase==Phase.Arrival?"WAIT":PlayerStatus.Stunned?"STUNNED":
                    input.Moving || settle>0?"STOP TO AIM":Eggs==0?"NO AMMO":
                    PlayerStatus.AttackRate<=0?"JAMMED":nextShot>0 || planted>0?"TOO SOON":
                    !Ready?"WAIT":"AIM FIRST";
                blockedTime=.48f;
            }
            if(launch) planted=.36f;
            if(planted>0)
            {
                planted=Max(0,planted-dt);
                velocity=0;
            }
            else
            {
                float speed=.56f*PlayerStatus.Movement*(1+.08f*Rank(Gear.Carriage)+.05f*Perk(Boon.Feather));
                velocity=Clamp(velocity,-speed,speed);
                if(input.destination.HasValue)
                {
                    Player=MoveTowards(Player,input.destination.Value,speed*dt);
                    velocity=0;
                }
                else
                {
                    velocity=MoveTowards(velocity,input.Moving?input.axis*speed:0,dt*6.8f);
                    Player+=velocity*dt;
                }
                ResolveContact();
            }
            bool moving=input.Moving || Abs(velocity)>.001f;
            settle=moving?.18f:Max(0,settle-dt);
            if(moving)
            {
                Aimed=false;
                Aim=Vector2.down;
            }
            if(!Escorting) UpdateFlock(dt);
            if(input.pickup && !launch && planted<=0 && !PlayerStatus.Stunned) PickUp();

            if(Phase==Phase.Arrival)
            {
                foreach(var d in Dragons) d.Pose(this);
                if(PhaseTime<1.45f) return;
                Phase=Phase.Fight;
                PhaseTime=0;
            }
            Elapsed+=dt;
            ChallengeStep(dt);
            if(Phase!=Phase.Fight) return;
            if(Expedition || StoryBoss) Hazards(dt);
            nextShot-=dt*PlayerStatus.AttackRate;
            foreach(var d in Dragons) d.Tick(this,dt);

            if(input.guard && Cooldown<=0 && !PlayerStatus.Stunned)
            {
                Guard=GuardDuration;
                GuardOutfit=Outfit;
                Cooldown=CooldownMax;
                Signal?.Invoke(Cue.Guard,new Vector2(ScreenPlayer,745));
            }

            if(launch)
            {
                Shots.Add(AimedEgg());
                if(special.Count>0) special.Dequeue();
                Eggs--;
                FullBasketTime=0;
                ShotsFired++;
                roundFired++;
                nextShot=fast?.48f:.68f;
                kickTime=.34f;
                Signal?.Invoke(Cue.Launch,Muzzle);
            }
            AdvanceShots(dt);
        }

        public Element CastElement { get; private set; }

        internal void Cast(Raider enemy)
        {
            // A volley always samples the player, never a hen. The warning
            // stays on that lane as the camera scrolls.
            float duration=enemy.Attack switch {
                Technique.Inferno=>1.34f, Technique.Hail=>.97f, Technique.Thunderbolt=>1.02f,
                Technique.Fault=>1.24f, Technique.Arc=>1.15f,
                _=>enemy.Kind switch {
                    Species.Cinder=>1.02f, Species.Glacia=>.94f, Species.Vesper=>.81f,
                    Species.Bramble=>1.1f, _=>.87f }
            };
            duration+=.28f*Mission.Grace;
            if(Dragons.Length==2) duration+=.075f;
            // Simulation can advance several ticks between rendered frames.
            // Sample the moving muzzle on the exact tick that releases the shot.
            PrepareCast?.Invoke(this,enemy);
            CastElement=enemy.Breath;
            var shot=new Shot {spell=Spell.Fire,element=enemy.Breath,caster=enemy,technique=enemy.Attack,
                start=enemy.Mouth,position=enemy.Mouth,target=Player,duration=duration,
                spread=(Player>.5f?-1:1)*(enemy.Attack==Technique.Hail?.062f:.128f) };
            if(StoryBoss && enemy.Attack!=Technique.Basic) BossCast(shot);
            else
            {
                Shots.Add(shot);
                if(Mission.region>0 && !Mission.boss && enemy.Attack!=Technique.Basic)
                    FollowUp(shot);
            }
            Signal?.Invoke(Cue.Flame,enemy.Mouth);
        }

        void Quake(Shot rock)
        {
            for(int side=-1;side<=1;side+=2)
            {
                float reach=StoryBoss && Mission.region==3?.36f*(right-left):
                    Mission.trial==Trial.Roots && !Mission.watch?.19f:.245f;
                float end=Clamp(rock.target+side*reach,left,right);
                if(Abs(end-rock.target)<.04f) continue;
                Shots.Add(new Shot { spell=Spell.Fire,caster=rock.caster,element=Element.Earth,
                    technique=Technique.GroundWave,target=end,start=new Vector2(rock.target,844),
                    position=rock.position,rebound=rock.rebound,
                    duration=Abs(end-rock.target)/.34f*(rock.rebound?2:1) });
            }
        }

        public void SetRail(float min,float max,float extra=0)
        {
            extension=extra;
            left=min;
            right=max;
            ResolveContact();
            if(Escorting) return;
            float radius=Min(.5f-left,right-.5f);
            float span=Min(radius*.86f,.433f);
            float roam=Min(span*.14f,72*Size/Width);
            for(int i=0;i<Flock.Length;i++)
            {
                float lane=span*Lerp(-1,1,i/(Flock.Length-1f));
                // Portrait framing can make the net as wide as the inner
                // perches. Leave a clear lane through the middle at spawn.
                float center=.5f+Sign(lane)*Max(Abs(lane),Min(span*.46f,PickupRange*1.65f));
                float margin=Min(center-left,right-center);
                Flock[i].Place(center,Min(roam,.74f*margin));
            }
            if(NetTime>0) NetX=Flock[CatchSlot].x;
        }

        void ResolveContact()
        {
            if(Player<left || Player>right)
            {
                Player=Clamp(Player,left,right);
                velocity=0;
            }
        }

        internal void CancelAim()
        {
            Aimed=false;
            Aim=Vector2.down;
        }

        public void AimAt(Orders input)
        {
            if(!CanAim || input.Moving) return;
            if(input.aimPoint.HasValue || input.aimStick.HasValue) Aimed=true;
            if(!Aimed) return;
            if(input.aimStick.HasValue)
            {
                var stick=input.aimStick.Value;
                Target=new Vector2(.5f+.5f*stick.x,340+340*stick.y);
            }
            else if(input.aimPoint.HasValue)
                Target=new Vector2(Clamp01(input.aimPoint.Value.x),Clamp(input.aimPoint.Value.y,0,900));
            var v=Target-Pivot;
            v.x*=Width;
            // Elevate the barrel along the tangent of the initial arc.
            v.y-=Shot.EggArc*FlightTime(Target);
            float angle=Clamp(Atan2(v.x,-v.y),-1.36f,1.36f);
            Aim=new Vector2(Sin(angle),-Cos(angle));
        }

        internal Shot AimedEgg() => new Shot {
            spell=Spell.Egg,element=Loaded,outfit=Outfit,start=Muzzle,position=Muzzle,
            destination=Target,duration=FlightTime(Target)
        };

        public float FlightTime(Vector2 point)
        {
            var delta=point-Pivot;
            delta.x*=Min(Width,1750);
            return .225f+Min(.47f,delta.magnitude/2340);
        }

        internal float PickupRange => Min(78*Size/Width,(right-left)*.12f);
        public Chicken Nearby
        {
            get
            {
                if(Escorting) return null;
                float nearest=PickupRange;
                Chicken found=null;
                foreach(var bird in Flock)
                {
                    float distance=Abs(Player-bird.x);
                    if(!bird.Present || distance>nearest) continue;
                    found=bird;
                    nearest=distance;
                }
                return found;
            }
        }

        void UpdateFlock(float dt)
        {
            Chicken vacancy=null, oldest=null;
            float reach=PickupRange;
            float unitsPerLane=Width*Lookout.HenDepth/(Lookout.Focal*Lookout.DeckScale(Width,Size));
            foreach(var bird in Flock)
            {
                if(bird.roasted>0 && (bird.roasted-=dt)<=0) bird.Remove();
                if(bird.Live && bird.Forage(dt,Player,reach,unitsPerLane)) HenVoice?.Invoke(false);
                if(!bird.Present) vacancy??=bird;
                else if(!bird.Live && (oldest==null || bird.roasted<oldest.roasted)) oldest=bird;
            }
            // One clock for the whole flock. With no live birds, even a deck
            // full of roasts must offer ammo within a single interval.
            if(HensLeft==0) vacancy??=oldest;
            if(vacancy==null) { NextHen=Respawn; return; }
            NextHen-=dt;
            if(NextHen>0) return;
            vacancy.Spawn(Elements.Hen(Round,spawnIndex++));
            HensLeft++;
            NextHen=Respawn;
        }

        void PickUp()
        {
            var bird=Nearby;
            if(bird==null) { Tell("MOVE CLOSER"); return; }
            int gain=0;
            if(bird.Live)
            {
                if(EggsFull) { FullBasketTime=FullBasketSeconds; return; }
                if(!Practice) profile?.CountTask(TaskKind.Hens,taskDay);
                HenVoice?.Invoke(true);
                gain=Min((Mission.trial==Trial.Ration?1:3)+Perk(Boon.Harvest),Capacity-Eggs);
                Eggs+=gain;
                HensLeft--;
                if(bird.element!=Element.Plain)
                    for(int i=0;i<gain;i++) special.Enqueue(bird.element);
                if(EggsFull) FullBasketTime=FullBasketSeconds;
                Tell("+"+gain+" "+(bird.element==Element.Plain?(gain==1?"EGG":"EGGS"):Elements.Name(bird.element)));
                if(Mission.trial==Trial.Rally && Cooldown>0)
                {
                    Cooldown=0;
                    Tell("SHIELD READY");
                }
            }
            else
            {
                FullBasketTime=0;
                if(Health>=FullLife) { Tell("FULL HEALTH"); return; }
                Health=Min(FullLife,Health+.5f);
                Tell("+1/2 HEART");
            }
            // Grant the pickup immediately. Animate the collected bird
            // separately so it cannot be picked up twice or roasted in hand.
            Pickups++;
            CatchSlot=Array.IndexOf(Flock,bird);
            CatchKind=bird.Live?bird.element:Element.Plain;
            Collected=gain;
            ReachSide=bird.x>=Player?1:-1;
            NetTime=PickupSeconds;
            NetX=bird.x;
            CatchYaw=bird.Yaw;
            CatchHop=bird.Live?bird.Hop:0;
            bird.Remove();
            Signal?.Invoke(Cue.Reward,new Vector2(bird.x-Scroll,833));
        }

        void AdvanceShots(float dt)
        {
            for(int i=Shots.Count-1;i>=0;i--)
            {
                var p=Shots[i];
                p.progress=Min(1,p.progress+dt/p.duration);
                if(p.spell==Spell.Riposte && p.caster!=null && !p.caster.Alive)
                {
                    Shots.RemoveAt(i);
                    continue;
                }
                p.position=p.At(p.progress,(p.caster??Lead).Face,Scroll);
                bool spent=p.progress>=1;
                if(p.spell==Spell.Egg)
                {
                    if(spent)
                    {
                        var part=HitPart.Miss;
                        Raider victim=null;
                        if(!Bells) foreach(var d in Dragons)
                        {
                            if(!d.Alive) continue;
                            part=resolveEgg(this,d,p.destination);
                            if(part!=HitPart.Miss) { victim=d; break; }
                        }
                        Discharge?.Invoke(p);
                        if(Practice && victim==null) Eggs=Min(Capacity,Eggs+1);
                        bool hit=Bells?RingBell(p.destination):victim!=null && !Hidden(victim);
                        if(hit && !Bells && Shielded(victim) && p.element==Element.Plain)
                        {
                            hit=false;
                            Tell("SHIELD BLOCKED");
                            Signal?.Invoke(Cue.Guard,p.destination);
                        }
                        // Only a successful hit can leave a mark on a dragon.
                        // Carry the fired shell, including its original outfit.
                        Impact?.Invoke(this,victim,p,hit?part:HitPart.Miss);
                        CheckStreak(hit);
                        if(hit)
                        {
                            ShotsHit++;
                            if(!Practice) profile?.CountTask(TaskKind.Eggs,taskDay);
                            if(ShotsHit%Diamonds.HitsPerGem==0 && (CreditHits?.Invoke(ShotsHit)??true))
                            {
                                Wallet.Earn();
                                Signal?.Invoke(Cue.Diamond,p.destination);
                            }
                            roundHits++;
                        }
                        if(hit && !Bells)
                        {
                            ChallengeHit(victim,p.element);
                            victim.Flinch=1;
                            victim.Status.Apply(p.element);
                            Inflict?.Invoke(p.element,true);
                            Signal?.Invoke(Cue.Splat,p.destination);
                            HurtVoice?.Invoke(victim.Kind);
                            if(mend && ShotsHit%5==0) Health=Min(FullLife,Health+.5f);
                            int bonus=BossBonus(victim,p.element);
                            int damage=ShellDamage(p.element)+bonus;
                            Hit(victim,p.destination,heavy && ++heavyCount%3==0?damage*2:damage);
                        }
                    }
                }
                else if(p.spell==Spell.Riposte)
                {
                    ReturnFlight?.Invoke(p);
                    if(spent)
                    {
                        var victim=p.caster??Lead;
                        victim.Status.Apply(p.element);
                        Inflict?.Invoke(p.element,true);
                        HurtVoice?.Invoke(victim.Kind);
                        Hit(victim,p.position,(counter?9:5)+2*Perk(Boon.Rebound)+BossBonus(victim,p.element));
                    }
                }
                else if(Guard>0 && (p.progress>=ReflectAt || p.GroundHazard) && InGuardLane(p))
                {
                    bool rescue=ThreatenedHen(p)!=null;
                    Returns++;
                    p=new Shot { spell=Spell.Riposte,caster=p.caster,element=p.element,start=p.position,
                        position=p.position,duration=Shot.ReturnDuration,outfit=GuardOutfit,reflection=Returns };
                    ReturnFlight?.Invoke(p);
                    spent=false;
                    Score+=350;
                    if(!Practice) profile?.CountTask(TaskKind.Reflect,taskDay);
                    Tell(rescue?"HEN SAVED!":"REFLECT!");
                    ChallengeReturn(p.caster??Lead);
                    CounterEffects();
                    Signal?.Invoke(Cue.Return,p.position);
                }
                else if(spent || p.GroundHazard)
                {
                    float lane=ContactLane(p);
                    if(spent && p.technique!=Technique.StaticField)
                    {
                        Discharge?.Invoke(p);
                        Impact?.Invoke(this,p.caster,p,HitPart.Miss);
                        if(p.technique==Technique.Fault && !p.echo) Quake(p);
                    }
                    foreach(var bird in Flock)
                        if(Threatens(p,bird))
                        {
                            bird.roasted=10;
                            LostHens++;
                            if(Escorting) Tell("HEN LOST");
                            if(NestLost) { protection=0; Wound(Health,p.position); Shots.Clear(); return; }
                            HensLeft--;
                        }
                    bool inRange=Abs(Player-lane)*Width<Min(p.Radius*Size,(right-left)*Width*.21f);
                    // A missed fork leaves a charged lane. Entering it consumes
                    // the trap, so one volley cannot damage Pip twice.
                    if(p.technique==Technique.Arc && !p.echo && !inRange)
                        Shots.Add(new Shot{spell=Spell.Fire,element=Element.Shock,caster=p.caster,
                            target=lane,position=p.position,technique=Technique.StaticField,duration=1.65f});
                    if(inRange && Immunity<=0)
                    {
                        if(!spent && p.technique==Technique.GroundWave) Discharge?.Invoke(p);
                        if(p.GroundHazard) spent=true;
                        PlayerStatus.Apply(p.element);
                        Inflict?.Invoke(p.element,false);
                        Immunity=.74f;
                        Hurt=1;
                        Shake=.072f;
                        Signal?.Invoke(Cue.Damage,p.position);
                        HurtVoice?.Invoke(null);
                        Wound(p.technique==Technique.Inferno?1:p.element==Element.Fire?.5f:1,p.position,p);
                    }
                }
                // Consume the lethal hit once. Other in-flight attacks, eggs
                // and counters stay exactly where they were until a revive.
                if(spent) Shots.RemoveAt(i);
                else Shots[i]=p;
                if(Phase==Phase.Defeat) return;
                if(Phase!=Phase.Fight) { Shots.Clear(); return; }
            }
        }

        internal const float ReflectAt=.82f;
        internal bool InGuardLane(Shot shot) =>
            Abs(Player-ContactLane(shot))*Width<Min(Max(111,shot.Radius)*Size,(right-left)*Width*.22f);

        bool Threatens(Shot shot,Chicken bird) => bird.Live &&
            Abs(ContactLane(shot)-bird.x)*Width<Min(.8f*shot.Radius*Size,(right-left)*Width*.15f);

        internal Chicken ThreatenedHen(Shot shot)
        {
            foreach(var bird in Flock) if(Threatens(shot,bird)) return bird;
            return null;
        }

        // Echo the rehearsal on moving fire only until the first live return.
        internal bool ShowGuardCue(Shot shot) => Phase==Phase.Fight && Returns==0 &&
            Cooldown<=0 && !PlayerStatus.Stunned && shot.spell==Spell.Fire && !shot.GroundHazard &&
            (ReflectAt-shot.progress)*shot.duration<=.37f && InGuardLane(shot);

        float ContactLane(Shot shot) => shot.technique==Technique.GroundWave ? shot.position.x+Scroll : shot.target;

        // A burn can finish Pip after a different status has become Latest.
        // Record the lethal event here, before the projectile list is cleared.
        static string CounterTip(Shot shot)
        {
            if(shot.vent) return "Vent hit. Roll away from the rising flame.";
            return shot.technique switch {
                Technique.GroundWave=>"Ground wave. Shield as it reaches the cart.",
                Technique.StaticField=>"Charged ground. Steer clear until it fades.",
                Technique.Inferno=>"Inferno. Roll beyond the wide blast circle.",
                Technique.Hail=>"Hail. Move out from under the falling ice.",
                Technique.Thunderbolt=>"Lightning. Leave the marked lane early.",
                Technique.Fault=>"Fault. Guard the rock before it splits.",
                Technique.Arc=>"Forked shot. Avoid the charged lane.",
                _=>shot.element switch {
                    Element.Fire=>"Fireball. Shield just before impact.",
                    Element.Ice=>"Ice slows the cart. Dodge before it lands.",
                    Element.Earth=>"Roots stop the cart. Reflect the next shot.",
                    Element.Thunder=>"Thunder stuns. Leave the marked lane early.",
                    Element.Shock=>"Shock jams the cannon. Dodge while it clears.",
                    _=>"Direct hit. Roll out of the marked lane."
                }
            };
        }

        internal Action Damaged;

        void Wound(float amount,Vector2 pos,Shot? source=null)
        {
            if(protection>0 && amount>0)
            {
                protection--;
                amount-=.5f;
                Tell("ARMOR");
            }
            if(amount<=0) return;
            Health=Max(0,Health-amount);
            if(!NestLost) Damaged?.Invoke();
            if(Health>0) return;
#if EMBERKEEP_STUDY || UNITY_EDITOR
            FatalElement=source?.element;
#endif
            DefeatTip=NestLost?null:source.HasValue?CounterTip(source.Value):
                "Burn finished you. Reflect fire before it hits.";
            Phase=Phase.Defeat;
            Signal?.Invoke(Cue.Lost,pos);
        }

        internal bool SkipFight()
        {
            if(!Debug.isDebugBuild || Practice || Phase is not (Phase.Arrival or Phase.Fight)) return false;
            foreach(var dragon in Dragons)
            {
                if(dragon.Alive) Hit(dragon,dragon.Boss,dragon.Health,true);
            }
            Shots.Clear();
            return true;
        }

        void Hit(Raider d,Vector2 pos,int amount,bool skipTrial=false)
        {
            if(!skipTrial && (Escorting || Bells || Shielded(d))) return;
            d.Flash=amount>2?.93f:.48f;
            if(!skipTrial && Needed>0 && Enemy==d.Health && amount>=d.Health)
            {
                amount=d.Health-1;
                Tell("REFLECT TO FREE");
            }
            d.Health=Max(0,d.Health-amount);
            Score+=100*amount;
            Signal?.Invoke(Cue.Strike,pos);
            if(d.Alive) return;
            Kills++;
            d.Charge=0;
            if(Enemy>0)
            {
                Tell(d.Name+" FREED");
                Signal?.Invoke(Cue.Clear,d.Boss);
                return;
            }
            Bonus=Max(0,1500-RoundToInt(Elapsed*32))+
                (roundFired==0?0:RoundToInt(1200f*roundHits/roundFired))+RoundToInt(Health*100);
            Score+=Bonus;
            Phase=Phase.Falling;
            PhaseTime=0;
            Shake=.052f;
            Signal?.Invoke(Cue.Clear,d.Boss);
        }
    }
}
