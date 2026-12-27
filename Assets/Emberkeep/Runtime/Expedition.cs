using UnityEngine;
using static UnityEngine.Mathf;

namespace Emberkeep
{
    internal sealed partial class Siege
    {
        internal Mission Mission { get; private set; }
        internal bool Expedition => Escorting || Mission.watch || Mission.number>8;
        internal int RoundAccuracy => roundFired==0?0:RoundToInt(100f*roundHits/roundFired);
        internal bool StarStage => Escorting || !Practice && !Mission.watch && Mission.stage+1==SkyRoute.Stages(Mission.number-1);
        internal StarGoal SavedGoals => StarStage && profile!=null?
            Escorting?profile.EscortGoals(Mission.region):profile.Goals(Mission.number-1):StarGoal.None;
        internal StarGoal CurrentGoals =>
            (Phase is Phase.Falling or Phase.Forge or Phase.Victory?StarGoal.Win:StarGoal.None) |
            ((Escorting?Rescued==3:RoundAccuracy>=SkyProgress.StarAccuracy)?StarGoal.Accuracy:StarGoal.None) |
            ((Escorting?Interrupts>=2:!Revived && Health>=SkyProgress.StarHearts)?StarGoal.Hearts:StarGoal.None);
        internal bool Claimed;
        internal int LostHens { get; private set; }
        internal int Needed => Mission.trial==Trial.Mirror?Max(0,2-Returns):0;
        internal bool Hidden(Raider dragon) => Mission.trial==Trial.Eclipse && Phase==Phase.Fight &&
            dragon.Alive && dragon.Charge<=0 && (!StoryBoss || armorTime<=0) &&
            Repeat(Elapsed,4.5f)>(StoryBoss && finalPhase?2.8f:3.5f);
        internal Element Resonance => (Element)(1+FloorToInt(Elapsed/5)%5);
        internal bool Armored => Mission.trial is Trial.Armor or Trial.Crown && armorTime<=0 &&
            !(StoryBoss && Mission.region==7 && finalPhase);
        internal string RuleLabel => (StoryBoss?BossStatus:null) ?? Mission.trial switch {
            Trial.Escort=>$"SAFE  {Rescued}/3    LOST  {LostHens}",
            Trial.Bells=>BellEcho>0?"NEXT NOTE":BellFreeze>0?$"FROZEN   {CeilToInt(BellFreeze)}s":"REFLECT TO FREEZE",
            Trial.Linked=>ShieldLabel,
            Trial.Nest=>$"FLOCK LOST   {LostHens} / 6",
            Trial.Mirror=>Needed>0?$"REFLECT   {2-Needed} / 2":"CHAIN BROKEN",
            Trial.Tide=>Elements.Name(Resonance)+"   x2",
            Trial.Armor or Trial.Crown=>Armored?"ARMORED":"OPEN   "+CeilToInt(armorTime)+"s",
            _=>Mission.boss && finalPhase?"FINAL PHASE":""
        };

        readonly SkyProgress profile;
        readonly Mission? expedition;
        readonly WatchRun run;
        int hazardIndex, protection;
        float nextHazard, armorTime, nextAssist;
        bool finalPhase,streak;
        int Rank(Gear slot) => profile?.Rank(slot)??0;
        int Perk(Boon boon) => run?.Level(boon)??0;
        float Respawn => SpawnInterval-.7f*Rank(Gear.Companion);
        int StartingEggs => Min(Capacity,5+extraAmmo+2*Rank(Gear.Basket)+(run?.extraEggs??0));
        internal bool NestLost => Escorting?LostHens>=2: Mission.trial==Trial.Nest && LostHens>=6;

        void Rules(int round)
        {
            Mission=expedition??SkyRoute.All[round];
            protection=Rank(Gear.Armor);
            Claimed=finalPhase=streak=false;
            Notes=noteCount=0;
            PhasePulse=0;
            LostHens=hazardIndex=0;
            nextHazard=4.6f;
            nextAssist=4;
            armorTime=0;
            if(run!=null) Health=run.health;
        }

        void FollowUp(Shot shot)
        {
            // These trials add a second marked lane to a signature attack.
            // The second shot uses the same release position and stays fixed.
            bool spread=Mission.trial is Trial.Vents or Trial.Surge or Trial.Storm;
            bool echo=Mission.trial is Trial.Frost or Trial.Roots or Trial.Tide;
            if(!spread && !echo) return;
            // Hail already comes as a series. Vary the single-shot signatures.
            if(shot.technique==Technique.Hail) return;
            float direction=shot.target>(left+right)*.5f?-1:1;
            shot.target+=direction*(right-left)*(spread?.27f:.19f);
            shot.spread=-shot.spread;
            // A secondary stone marks a second lane but must not produce two
            // additional ground waves on top of the primary split.
            shot.echo=!Mission.watch;
            if(echo) shot.duration+=.65f;
            Shots.Add(shot);
        }

        void Hazards(float dt)
        {
            armorTime=Max(0,armorTime-dt);
            if(StoryBoss) BossTurn();
            else if(Mission.boss && Expedition && !finalPhase && LifeRatio<=.5f)
            {
                finalPhase=true;
                Tell("FINAL PHASE");
                foreach(var enemy in Dragons) if(enemy.Alive) enemy.Enrage();
                nextHazard=Elapsed+2;
            }
            if(Mission.region==8 && Mission.trial==Trial.Dawn && Elapsed>=nextAssist && Eggs<Capacity)
            {
                int ally=(int)((nextAssist-4)/7)%5;
                var helper=(Species)ally;
                var gift=helper switch {
                    Species.Cinder=>Element.Fire,Species.Glacia=>Element.Ice,Species.Vesper=>Element.Thunder,
                    Species.Bramble=>Element.Earth,_=>Element.Shock
                };
                int amount=Min(2,Capacity-Eggs);
                Eggs+=amount;
                for(int i=0;i<amount;i++) special.Enqueue(gift);
                Tell(helper.ToString().ToUpperInvariant()+"   +"+amount+" EGGS");
                Signal?.Invoke(Cue.Reward,Muzzle);
                nextAssist+=7;
            }
            if(StoryBoss || Elapsed<nextHazard) return;
            // Avoid stacking an independent quake on a telegraphed rock or its waves.
            if(Mission.trial==Trial.Roots && !Mission.watch &&
                (Lead.WindingUp || Shots.Exists(s=>s.technique is Technique.Fault or Technique.GroundWave)))
            {
                nextHazard=Elapsed+1.2f;
                return;
            }
            var technique=Mission.trial switch {
                Trial.Vents=>Technique.Inferno,
                Trial.Frost=>Technique.Hail,
                Trial.Storm=>Technique.Thunderbolt,
                Trial.Roots=>Technique.Fault,
                _=>finalPhase?Technique.Thunderbolt:Technique.Basic
            };
            if(technique==Technique.Basic) return;
            var element=technique switch {
                Technique.Inferno=>Element.Fire,Technique.Fault=>Element.Earth,
                Technique.Hail=>Element.Ice,_=>Element.Thunder
            };
            float lane=technique==Technique.Hail?Lerp(left,right,hazardIndex%2==0?.3f:.7f):Player;
            hazardIndex++;
            nextHazard=Elapsed+(finalPhase?5:6.5f);
            var start=new Vector2(lane-Scroll,58);
            Shots.Add(new Shot {spell=Spell.Fire,caster=Lead,element=element,technique=technique,
                start=start,position=start,target=lane,duration=1.6f});
            Signal?.Invoke(Cue.Warn,start);
        }

        void CounterEffects()
        {
            armorTime=6;
            if(StoryBoss && Mission.region==2)
            {
                int amount=Min(2,Capacity-Eggs);
                for(int i=0;i<amount;i++) special.Enqueue(Element.Fire);
                Eggs+=amount;
                if(amount>0) Tell("FIRE EGGS   +"+amount);
            }
            if(Mission.trial is Trial.Ration or Trial.Refill)
            {
                int gain=Min(3,Capacity-Eggs);
                Eggs+=gain;
                if(gain>0) Tell(gain==1?"REFLECT +1 EGG":$"REFLECT +{gain} EGGS");
            }
        }

        void CheckStreak(bool hit)
        {
            if(Mission.trial!=Trial.Streak) return;
            streak=hit && !streak;
            if(hit && !streak && !EggsFull)
            {
                Eggs++;
                Tell("STREAK +1 EGG");
            }
        }

        int ShellDamage(Element element)
        {
            int damage=4+Rank(Gear.Mortar)+Perk(Boon.Powder)+(power?1:0)+(enchanted && element!=Element.Plain?2:0);
            if(Mission.trial==Trial.Tide && element==Resonance) damage*=2;
            if(Mission.trial==Trial.Crown && element!=Element.Plain) armorTime=6;
            return Armored?Max(1,damage/2):damage;
        }
    }
}
