#if EMBERKEEP_CHECK || UNITY_EDITOR
using System;
using UnityEngine;

namespace Emberkeep
{
    internal sealed partial class CampaignSave
    {
        // Real combat steps and JSON round-trips. No reads from, or writes
        // to, the local player's wallet, tutorial or collection.
        internal static void Check()
        {
            void Expect(bool value,string message)
            {
                if(!value) throw new InvalidOperationException(message);
            }
            var book=new ProgressBook(false);
            var purse=new Diamonds(0);
            var save=new CampaignSave(false);
            Siege Fresh(int level) => new((_,_,_)=>HitPart.Head,13,purse,level);
            Siege Reload()
            {
                var json=JsonUtility.ToJson(save.saved);
                save=new CampaignSave(false){saved=Read(json)};
                Expect(save.CanResume,"Lost the campaign after serialization");
                var run=Fresh(save.Level);
                int kills=book.Progress(7),balance=purse.Balance;
                Expect(save.Restore(run,book),"Could not resume a valid checkpoint");
                book.Observe(run);
                Expect(book.Progress(7)==kills && purse.Balance==balance,"Replayed a checkpoint reward");
                return run;
            }
            void Fire(Siege run,int count)
            {
                run.SetRail(.04f,.96f);
                int expected=run.ShotsHit+count;
                for(int i=0;i<700 && run.ShotsHit<expected;i++)
                {
                    var input=new Orders{aimPoint=new Vector2(.5f,320),firing=run.ShotsFired<expected};
                    run.AimAt(input);
                    run.Step(.01f,input);
                }
                Expect(run.ShotsHit==expected,"Campaign test shot missed");
            }

            Expect(!save.TutorialDone && !save.CanResume && Read("{}")==null &&
                Read("{")==null && Read("{\"version\":1,\"level\":91}")==null,
                "Invalid checkpoint enabled Continue");
            var game=Fresh(0);
            save.Track(game);
            Fire(game,4);
            Expect(purse.Balance==1,"Missing campaign diamond");
            game=Reload();
            Expect(game.Score==0 && game.ShotsHit==0 && game.Eggs==5,"Mid-fight score or ammo leaked");
            Fire(game,4);
            Expect(purse.Balance==1,"Retry paid the same diamond twice");

            for(int i=0;i<Encounter.All.Length-1;i++)
            {
                // Finish each encounter with one final shot per surviving dragon.
                foreach(var enemy in game.Dragons) enemy.Health=1;
                Fire(game,game.Dragons.Length);
                if(i%2==0) for(int j=0;j<160;j++) game.Step(.01f,default);
                book.Observe(game);
                save.Track(game);
                int score=game.Score,bonus=game.Bonus;
                game=Reload();
                Expect(game.Phase==Phase.Forge && game.Enemy==0 && game.Score==score &&
                    game.Bonus==bonus && save.InForge,"Lost pending forge choice or round bonus");
                game.Upgrade(i==2 || i==6);
                save.Track(game);
                float health=game.Health,cooldown=game.CooldownMax;
                int eggs=game.Eggs;
                game=Reload();
                Expect(game.Phase==Phase.Arrival && game.Round==i+1 && game.Health==health &&
                    game.FullLife==6 && game.Eggs==eggs && game.CooldownMax==cooldown &&
                    game.Score==score && game.Kills==book.Progress(7),"Encounter loadout changed on resume");
            }
            Expect(game.Eggs==Siege.Capacity && save.Level==7,"Final forge choice missing");
            save.FinishTutorial();
            foreach(var enemy in game.Dragons) enemy.Health=1;
            Fire(game,game.Dragons.Length);
            save.Track(game);
            Expect(!save.CanResume && save.TutorialDone,"Clearing a run reset the tutorial");
        }
    }
}
#endif
