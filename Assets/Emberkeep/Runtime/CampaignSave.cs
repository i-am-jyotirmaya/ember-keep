using System;
using UnityEngine;

namespace Emberkeep
{
    // A single story slot. Stopping during a fight returns Pip to its
    // opening, with the same health, upgrades and score. The forge itself
    // is also a checkpoint, so a pending choice survives a restart.
    internal sealed partial class CampaignSave
    {
        const string Slot="emberkeep.campaign.v1", Tutorial="emberkeep.tutorial.v1";
        readonly bool persistent;
        Record saved;
        // The original bit means "do not auto-show again". Old saves cannot
        // tell a skip from success. Never infer a completion from that bit.
        const string HistoryKey="emberkeep.tutorial.history.v1";
        [Flags] internal enum LessonHistory { Unknown=0, Skipped=1, Completed=2, Replayed=4 }
        internal LessonHistory History { get; private set; }
        internal bool TutorialSeen { get; private set; }
        internal bool TutorialDone => (History&LessonHistory.Completed)!=0;
        internal bool CanResume => saved!=null;
        internal int Level => saved?.level??-1;
        internal bool InForge => saved?.forge??false;

        [Serializable]
        internal sealed class Record
        {
            public int version,level,choices,halfHearts,score,bonus,fired,hits,returns,pickups,kills,heavyCount,paidThrough;
            public bool forge;

            internal bool Valid()
            {
                if(version!=1 || level<0 || level>=Encounter.All.Length ||
                    choices<0 || choices>=(1<<level)) return false;
                int cleared=level+(forge?1:0);
                if(cleared>=Encounter.All.Length) return false;
                int defeated=0;
                for(int i=0;i<cleared;i++) defeated+=Encounter.All[i].Pair?2:1;
                int life=level>0 && (choices&1)==0?12:10;
                return kills==defeated && halfHearts>0 && halfHearts<=life &&
                    score>=0 && score<=1000000 && bonus>=0 && bonus<=3300 && bonus<=score &&
                    hits>=0 && hits<=fired && fired<=1000000 && returns>=0 && returns<=1000000 &&
                    pickups>=0 && pickups<=1000000 && heavyCount>=0 && heavyCount<=hits &&
                    paidThrough>=0 && paidThrough<=1000000 && paidThrough%Diamonds.HitsPerGem==0 &&
                    paidThrough>=hits-hits%Diamonds.HitsPerGem;
            }
        }

        internal CampaignSave(bool persistent)
        {
#if !EMBERKEEP_CHECK
            this.persistent=persistent;
#else
            this.persistent=false;
#endif
            if(!this.persistent) return;
            TutorialSeen=PlayerPrefs.GetInt(Tutorial)==1;
            History=(LessonHistory)PlayerPrefs.GetInt(HistoryKey);
            saved=Read(PlayerPrefs.GetString(Slot,""));
        }

        static Record Read(string json)
        {
            if(string.IsNullOrEmpty(json)) return null;
            try
            {
                var point=JsonUtility.FromJson<Record>(json);
                return point!=null && point.Valid()?point:null;
            }
            catch(ArgumentException) { return null; }
        }

        internal void FinishTutorial(bool completed=true,bool replay=false)
        {
            TutorialSeen=true;
            History|=completed?LessonHistory.Completed:LessonHistory.Skipped;
            if(replay) History|=LessonHistory.Replayed;
            if(!persistent) return;
            PlayerPrefs.SetInt(Tutorial,1);
            PlayerPrefs.SetInt(HistoryKey,(int)History);
            PlayerPrefs.Save();
        }

        internal void Clear()
        {
            saved=null;
            if(!persistent) return;
            PlayerPrefs.DeleteKey(Slot);
            PlayerPrefs.Save();
        }

        internal void Track(Siege game)
        {
            // Capture the win before the departure animation. The app may
            // be suspended before the upgrade menu is visible.
            if(game.Phase is Phase.Falling or Phase.Forge)
            {
                if(game.Round==Encounter.All.Length-1) { Clear(); return; }
                if(InForge && Level==game.Round) return;
            }
            else if(game.Phase!=Phase.Arrival || game.PhaseTime>0) return;
            int paid=game.CreditHits==null?0:(saved?.paidThrough??0);
            saved=game.Capture(paid);
            game.CreditHits=CreditHits;
            if(!persistent) return;
            PlayerPrefs.SetString(Slot,JsonUtility.ToJson(saved));
            PlayerPrefs.Save();
        }

        // The wallet outlives a retry. Stage the last paid hit with its
        // credit so the wallet's Save flushes both changes together.
        bool CreditHits(int hits)
        {
            if(saved==null || hits<=saved.paidThrough) return false;
            saved.paidThrough=hits;
            if(persistent) PlayerPrefs.SetString(Slot,JsonUtility.ToJson(saved));
            return true;
        }

        internal bool Restore(Siege game,ProgressBook book)
        {
            if(saved==null || game.Round!=Level || game.Phase!=Phase.Arrival ||
                game.Time!=0 || Level+(InForge?1:0)>book.Cleared) return false;
            game.Restore(saved);
            game.CreditHits=CreditHits;
            book.Anchor(game);
            return true;
        }
    }

    internal sealed partial class Siege
    {
        int choices;
        internal Func<int,bool> CreditHits;

        internal CampaignSave.Record Capture(int paid) => new()
        {
            version=1,level=Round,forge=Phase is Phase.Falling or Phase.Forge,choices=choices,
            halfHearts=Mathf.RoundToInt(2*Health),score=Score,bonus=Bonus,
            fired=ShotsFired,hits=ShotsHit,returns=Returns,pickups=Pickups,
            kills=Kills,heavyCount=heavyCount,paidThrough=paid
        };

        internal void Restore(CampaignSave.Record point)
        {
            for(int i=0;i<Round;i++) ApplyChoice(i,(point.choices&(1<<i))!=0);
            Health=point.halfHearts*.5f;
            Eggs=StartingEggs;
            Score=scoreAtStart=point.score;
            Bonus=point.bonus;
            ShotsFired=point.fired;
            ShotsHit=point.hits;
            Returns=returnsAtStart=point.returns;
            Pickups=point.pickups;
            Kills=point.kills;
            heavyCount=point.heavyCount;
            if(!point.forge) return;
            Phase=Phase.Forge;
            foreach(var d in Dragons)
            {
                d.Health=0;
                d.Fall=1.45f;
            }
        }
    }
}
