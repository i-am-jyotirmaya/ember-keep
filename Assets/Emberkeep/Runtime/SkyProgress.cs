using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Emberkeep
{
    internal enum Gear { Mortar, Shield, Basket, Carriage, Companion, Armor }
    internal enum Boon { Powder, Rebound, Feather, Clockwork, Remedy, Harvest, Repair, Cache }
    [Flags]
    internal enum StarGoal { None=0, Win=1, Accuracy=2, Hearts=4, All=Win|Accuracy|Hearts }

    [Serializable]
    internal sealed class WatchRun
    {
        public int seed, wave=1, paidHits, extraEggs;
        public float health=5;
        public bool choosing,defeated;
        public int[] perks=new int[6];

        internal int Level(Boon boon) => (int)boon<perks.Length?perks[(int)boon]:0;
        internal Boon Offer(bool left)
        {
            var random=new System.Random(unchecked(seed+wave*137));
            int offset=random.Next(perks.Length);
            int found=0;
            for(int i=0;i<perks.Length;i++)
            {
                int index=(offset+i)%perks.Length;
                if(perks[index]<3 && ++found==(left?1:2)) return (Boon)index;
            }
            return left?Boon.Repair:Boon.Cache;
        }

        internal void Choose(bool left)
        {
            if(!choosing) return;
            var boon=Offer(left);
            if(boon==Boon.Repair) health=5;
            else if(boon==Boon.Cache) extraEggs=7;
            else perks[(int)boon]++;
            choosing=false;
        }

        internal static string Describe(Boon boon) => boon switch {
            Boon.Powder=>"Powder   +1 egg damage",
            Boon.Rebound=>"Rebound   +2 return damage",
            Boon.Feather=>"Feather   +5% movement",
            Boon.Clockwork=>"Clockwork   -0.35s recharge",
            Boon.Remedy=>"Remedy   +0.5 heart per wave",
            Boon.Harvest=>"Harvest   +1 egg per hen",
            Boon.Repair=>"Repair   Refill hearts",
            _=>"Cache   Full basket next wave"
        };
    }

    // One profile write commits rewards and their claim state together.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal sealed partial class SkyProgress
    {
        internal const int StarAccuracy=70, StarHearts=3;
        const string Key="emberkeep.sky.v2";
        readonly bool persistent;
        internal static readonly string[] Equipment={
            "Brass mortar","Guardian shield","Egg basket","Carriage","Marigold","Scale armor"
        };
        internal static readonly string[] Effects={
            "+1 damage per egg","-0.9s shield recharge","+2 starting eggs",
            "+8% travel speed","Hens return 0.7s sooner","Absorb half a heart once per duel"
        };
        [Serializable]
        internal sealed partial class Profile
        {
            public int gold,ore,bestWave,cleared;
            public StarGoal[] escorts=new StarGoal[SkyRoute.Islands.Length];
            public int[] ranks=new int[6],stars=new int[SkyRoute.Count];
            public StarGoal[] goals=new StarGoal[SkyRoute.Count];
            public WatchRun night;
            public int[] stages=new int[SkyRoute.Count], hitCredits=new int[SkyRoute.Count];
        }

        readonly Profile data;
        internal int Cleared => data.cleared;
        internal int Next => Min(Cleared,SkyRoute.Count-1);
        internal int Gold => AddSupplies(data.gold,Paid.gold);
        internal int Ore => AddSupplies(data.ore,Paid.ore);
        // Earned and purchased supplies are separate int balances in the save.
        internal static int AddSupplies(int amount,int extra) => (int)Math.Min(int.MaxValue,(long)amount+extra);
        internal int Best => data.bestWave;
        internal bool WatchUnlocked => Cleared>=SkyRoute.First(1);
        internal WatchRun Watch => data.night;
        internal int StageIndex(int index) => Clamp(data.stages[index],0,SkyRoute.Stages(index)-1);
        internal int Furthest(int index) => index<Cleared?SkyRoute.Stages(index)-1:StageIndex(index);
        internal Mission Current(int index) => SkyRoute.Stage(index,StageIndex(index));
        internal StarGoal EscortGoals(int region) => data.escorts[region];
        internal int EscortStars(int region) => EscortGoals(region) switch
        {
            StarGoal.None=>0, StarGoal.Win=>1, StarGoal.All=>3, _=>2
        };
        internal bool CanEscort(int region) => Cleared>=SkyRoute.First(region);
        internal bool OfferEscort(int chapter)
        {
            int region=SkyRoute.Region(chapter);
            return chapter==SkyRoute.BeforeEscort(region) && Cleared==chapter+1 && EscortGoals(region)==StarGoal.None;
        }
        internal int Stars(int index) => data.stars[index];
        // Count-only saves prove a win but cannot identify a lone bonus.
        internal StarGoal Goals(int index) => Stars(index) switch
        {
            3=>StarGoal.All,
            2=>StarGoal.Win|data.goals[index],
            1=>StarGoal.Win,
            _=>StarGoal.None
        };
        internal int Rank(Gear slot) => Max(data.ranks[(int)slot],PaidRank(slot));
        internal int GoldCost(Gear slot) => 120+Rank(slot)*220;
        internal int OreCost(Gear slot) => 2+Rank(slot)*5;
        internal int Required(Gear slot) => Rank(slot) switch {
            0=>slot switch { Gear.Mortar=>10, Gear.Shield=>20, Gear.Basket=>2, Gear.Armor=>8, _=>4 },
            1=>28, _=>48
        };
        internal int Cap(Gear slot) => slot==Gear.Armor?2:3;
        internal bool CanCraft(Gear slot) => Rank(slot)<Cap(slot) && Cleared>=Required(slot)
            && Gold>=GoldCost(slot) && Ore>=OreCost(slot);

        internal SkyProgress(ProgressBook book, string snapshot=null)
        {
            persistent=book.Persistent;
            if(!persistent && snapshot!=null) data=JsonUtility.FromJson<Profile>(snapshot);
            if(persistent && PlayerPrefs.HasKey(Key))
            {
                try { data=JsonUtility.FromJson<Profile>(PlayerPrefs.GetString(Key)); }
                catch(ArgumentException) { }
            }
            data??=new Profile();
            ImportWallet(persistent?PlayerPrefs.GetInt("emberkeep.diamonds",Diamonds.Cost):Diamonds.Cost);
            if(data.ranks==null || data.ranks.Length!=6) Array.Resize(ref data.ranks,6);
            if(data.stars==null || data.stars.Length!=SkyRoute.Count) Array.Resize(ref data.stars,SkyRoute.Count);
            if(data.escorts?.Length!=SkyRoute.Islands.Length) Array.Resize(ref data.escorts,SkyRoute.Islands.Length);
            if(data.goals?.Length!=SkyRoute.Count) Array.Resize(ref data.goals,SkyRoute.Count);
            if(data.stages?.Length!=SkyRoute.Count) Array.Resize(ref data.stages,SkyRoute.Count);
            if(data.hitCredits?.Length!=SkyRoute.Count) Array.Resize(ref data.hitCredits,SkyRoute.Count);
            data.cleared=Clamp(data.cleared,0,SkyRoute.Count);
            // JsonUtility writes a null inline WatchRun as a default wave-one run.
            // Reserve seed zero for this placeholder so a reload cannot create a checkpoint.
            if(Watch!=null && ((Watch.seed==0 && Watch.wave==1) || Watch.defeated ||
                Watch.wave<1 || Watch.perks?.Length!=6 || Watch.health<=0)) data.night=null;
            // Honor the original collection, even if the player cleared Book I before upgrading.
            while(Cleared<book.Cleared) CompleteChapter(Cleared,StarGoal.Win);
            CheckPass();
            Save();
        }

        void Stage()
        {
            data.diamonds=Wallet.Local;
            if(persistent) PlayerPrefs.SetString(Key,JsonUtility.ToJson(data));
        }

        internal void Save()
        {
            Stage();
            if(persistent) PlayerPrefs.Save();
        }

        internal bool Craft(Gear slot)
        {
            if(!string.IsNullOrEmpty(Pending) || !CanCraft(slot) || NeedsMaterials(slot)) return false;
            data.gold-=GoldCost(slot);
            data.ore-=OreCost(slot);
            data.ranks[(int)slot]=Rank(slot)+1;
            Save();
            return true;
        }

        internal void StartWatch(bool veteran)
        {
            if(!WatchUnlocked || Watch!=null) return;
            int seed=Guid.NewGuid().GetHashCode();
            data.night=new WatchRun {seed=seed==0?1:seed};
            if(veteran && Best>=20)
            {
                Watch.wave=11;
                Watch.perks[0]=Watch.perks[1]=Watch.perks[3]=1;
            }
            Save();
        }

        internal void EndWatch()
        {
            data.night=null;
            Save();
        }

        // The wallet flushes this marker with each earned diamond.
        internal bool Credit(int hits,Mission mission)
        {
            if(mission.trial==Trial.Escort) return false;
            if(mission.watch)
            {
                if(Watch==null || hits<=Watch.paidHits) return false;
                Watch.paidHits=hits;
            }
            else
            {
                int index=mission.number-1;
                if(hits<=data.hitCredits[index]) return false;
                data.hitCredits[index]=hits;
            }
            Stage();
            return true;
        }

        void CompleteChapter(int index,StarGoal goals)
        {
            if(index==Cleared)
            {
                var m=SkyRoute.All[index];
                data.gold=AddSupplies(data.gold,m.Gold);
                data.ore=AddSupplies(data.ore,m.Ore);
                data.cleared=index+1;
            }
            else data.gold=AddSupplies(data.gold,15);

            // Each goal counts once across all final-stage wins. Preserve the
            // total of an older two-star save until a bonus can be identified.
            var earned=Goals(index)|goals;
            data.goals[index]=earned;
            int total=earned==StarGoal.All?3:earned==StarGoal.Win?1:2;
            data.stars[index]=Max(Stars(index),total);
        }

        internal string Reward(Siege game)
        {
            if(game.Practice || game.Claimed || game.Phase is not (Phase.Falling or Phase.Forge or Phase.Victory)) return "";
            game.Claimed=true;
            var m=game.Mission;
            int beforeGold=Gold,beforeOre=Ore;
            if(game.Escorting)
            {
                if(!CanEscort(m.region)) return "";
                bool first=EscortGoals(m.region)==StarGoal.None;
                data.escorts[m.region]|=game.CurrentGoals;
                data.gold=AddSupplies(data.gold,first?80:15);
                if(first) data.ore=AddSupplies(data.ore,2);
            }
            else if(m.watch)
            {
                if(Watch==null || m.number!=Watch.wave) return "";
                data.bestWave=Max(Best,m.number);
                data.gold=AddSupplies(data.gold,m.Gold);
                if(m.number%5==0) data.ore=AddSupplies(data.ore,m.Ore);
                Watch.health=Min(5,game.Health+.5f+.5f*Watch.Level(Boon.Remedy));
                Watch.extraEggs=0;
                Watch.choosing=m.number%3==0;
                Watch.wave++;
                Watch.paidHits=0;
            }
            else
            {
                int index=m.number-1;
                if(index>Cleared) return "";
                data.hitCredits[index]=0;
                if(m.stage+1<SkyRoute.Stages(index))
                {
                    bool advanced=index==Cleared && m.stage==StageIndex(index);
                    if(advanced) data.stages[index]++;
                    data.gold=AddSupplies(data.gold,15);
                    Save();
                    return (advanced?"CHECKPOINT SAVED":"STAGE REPLAY")+Inlay.Divider+"+15 GOLD";
                }
                data.stages[index]=0;
                CompleteChapter(index,game.CurrentGoals);
            }
            Save();
            CheckPass();
            return $"+{Gold-beforeGold} gold"+(Ore>beforeOre?$"   +{Ore-beforeOre} ore":"");
        }
    }
}
