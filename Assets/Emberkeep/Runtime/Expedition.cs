using UnityEngine;
using static UnityEngine.Mathf;

namespace Emberkeep
{
    internal sealed partial class Siege
    {
        internal Mission Mission { get; private set; }
        internal bool Expedition => Mission.watch || Mission.number>8;
        internal int RoundAccuracy => roundFired==0?0:RoundToInt(100f*roundHits/roundFired);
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
        bool finalPhase;
        int Rank(Gear slot) => profile?.Rank(slot)??0;
        int Perk(Boon boon) => run?.Level(boon)??0;
        float Respawn => SpawnInterval-.7f*Rank(Gear.Companion);
        int StartingEggs => Min(Capacity,5+extraAmmo+2*Rank(Gear.Basket)+(run?.extraEggs??0));
        internal bool NestLost => Mission.trial==Trial.Nest && LostHens>=6;

        void Rules(int round)
        {
            Mission=expedition??SkyRoute.All[round];
            protection=Rank(Gear.Armor);
            Claimed=finalPhase=false;
            Notes=noteCount=0;
            PhasePulse=0;
            LostHens=hazardIndex=0;
            nextHazard=4.6f;
            nextAssist=4;
            armorTime=0;
            if(run!=null) Health=run.health;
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
            if(Mission.trial==Trial.Ration) Eggs=Min(Capacity,Eggs+3);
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
