#if EMBERKEEP_CHECK || UNITY_EDITOR
using System;
using UnityEngine;

namespace Emberkeep
{
    internal sealed partial class CampaignSave
    {
        static void CheckReleases()
        {
            foreach(int hz in new[]{30,60,120})
            foreach(int ms in new[]{100,200,350,400,500,600,650,680,700,800})
            {
                var duel=new Siege((_,_,_)=>HitPart.Miss,13);
                duel.SetRail(.04f,.96f);
                void Frame(float dt,bool fire=false,float axis=0)
                {
                    var input=new Orders { aimPoint=duel.Belly,firing=fire,axis=axis };
                    duel.AimAt(input);
                    int steps=Mathf.CeilToInt(dt*100);
                    for(int i=0;i<steps;i++)
                    {
                        duel.Step(dt/steps,input);
                        input.firing=false;
                    }
                }
                float frame=1f/hz;
                while(duel.Phase==Phase.Arrival) Frame(frame);
                Frame(frame,true);
                for(float left=ms*.001f-frame;left>.00001f;left-=frame) Frame(Mathf.Min(frame,left));
                bool ready=duel.Ready;
                if(duel.BlockedShot!=null || ms<680 && ready || ms>680 && !ready)
                    throw new InvalidOperationException("Unexpected reload or cue without a release");
                Frame(frame,true);
                if(duel.ShotsFired!=(ready?2:1) || duel.BlockedShot!=(ready?null:"TOO SOON"))
                    throw new InvalidOperationException($"Release at {ms}ms, {hz}Hz");
                for(int i=0;i<hz;i++) Frame(frame);
                if(duel.BlockedShot!=null || duel.ShotsFired!=(ready?2:1))
                    throw new InvalidOperationException("Stale cue or buffered shot");
                Frame(frame,true,1);
                if(duel.BlockedShot!="STOP TO AIM" || duel.ShotsFired!=(ready?2:1))
                    throw new InvalidOperationException("Movement priority");
            }
        }

        // Real combat steps and JSON round-trips. No reads from, or writes
        // to, the local player's wallet, tutorial or collection.
        internal static void Check()
        {
            void Expect(bool value,string message)
            {
                if(!value) throw new InvalidOperationException(message);
            }
            CheckReleases();
            foreach(bool reward in new[]{false,true})
            {
                var duel=new Siege((_,_,_)=>HitPart.Miss,7,new Diamonds(6));
                duel.Restore(new Record {halfHearts=1});
                duel.SetRail(.04f,.96f);
                while(duel.Phase==Phase.Arrival) duel.Step(.01f,default);
                duel.Lead.Health=13;
                duel.Step(.01f,new Orders {guard=true});
                for(int j=0;j<40;j++) duel.Step(.01f,default);
                for(int j=0;j<4;j++) duel.Shots.Add(new Shot {spell=Spell.Egg,duration=1});
                duel.Shots.Add(new Shot {spell=Spell.Fire,duration=.01f,target=duel.Player,element=Element.Fire});
                duel.Step(.01f,default);
                var dragon=duel.Lead;
                var pose=dragon.Boss;
                float cooldown=duel.Cooldown,time=duel.Time,phase=duel.PhaseTime;
                int ammo=duel.Eggs;
                Expect(duel.Phase==Phase.Defeat && duel.Shots.Count==4,"Lost surviving shots on defeat");
                duel.Step(5,default);
                Expect(duel.Revive(reward) && !duel.Revive(reward) && duel.Lead==dragon &&
                    dragon.Health==13 && dragon.Boss==pose && duel.Time==time && duel.PhaseTime==phase &&
                    duel.Cooldown==cooldown && cooldown>0 && duel.Shots.Count==4 && duel.Eggs==ammo &&
                    duel.Wallet.Balance==(reward?6:3),"Revive restarted the duel or spent twice");
                for(int j=0;j<60;j++) duel.Step(.01f,default);
                Expect(duel.Health==3,"Lethal burn repeated through revive protection");
            }
            foreach(int halfHearts in new[]{1,2})
            {
                var fresh=new Siege((_,_,_)=>HitPart.Miss,9,new Diamonds(3),1);
                fresh.Restore(new Record { level=1,halfHearts=halfHearts,fired=8,hits=8,returns=3 });
                fresh.SetRail(.04f,.96f);
                while(fresh.Phase==Phase.Arrival) fresh.Step(.01f,default);
                var miss=new Orders { firing=true,aimPoint=Vector2.zero };
                fresh.AimAt(miss);
                fresh.Step(.01f,miss);
                for(int i=0;i<80;i++) fresh.Step(.01f,default);
                Expect(fresh.Accuracy==89 && fresh.RoundAccuracy==0 && fresh.Returns==3 && fresh.RoundReturns==0,
                    "Round counters included the restored run");
                fresh.Shots.Add(new Shot { spell=Spell.Fire,target=fresh.Player,duration=.01f,element=Element.Fire });
                for(int i=0;i<60;i++) fresh.Step(.01f,default);
                Expect(fresh.Phase==Phase.Defeat && fresh.DefeatTip.StartsWith(halfHearts==1?"Fireball":"Burn"),
                    "Direct hit and delayed burn confused");
                Expect(fresh.Revive() && fresh.DefeatTip==null && fresh.Wallet.Balance==0,"Stale defeat after revive");
            }
            var lesson=new CampaignSave(false);
            lesson.FinishTutorial(false);
            Expect(lesson.TutorialSeen && !lesson.TutorialDone,"Skip counted as mastery");
            lesson.FinishTutorial(true,true);
            lesson.FinishTutorial(false,true);
            Expect(lesson.TutorialDone && lesson.History==
                (LessonHistory.Skipped|LessonHistory.Completed|LessonHistory.Replayed),"Lost lesson history");

            foreach(bool guard in new[]{true,false})
            {
                var duel=new Siege(null,31);
                duel.SetRail(.04f,.96f);
                while(duel.Phase==Phase.Arrival) duel.Step(.01f,default);
                var hen=duel.Flock[1];
                hen.Place(duel.Player,0);
                duel.Cast(duel.Lead);
                var shot=duel.Shots[0];
                Expect(!duel.ShowGuardCue(shot),"Guard cue too early");
                shot.progress=.84f;
                duel.Shots[0]=shot;
                Expect(duel.ShowGuardCue(shot) && duel.ThreatenedHen(shot)==hen,"Missing rescue cue");
                var wide=shot;
                wide.target=.29f;
                Expect(!duel.ShowGuardCue(wide) && duel.ThreatenedHen(wide)==null,"False rescue cue");
                duel.Step(.01f,new Orders{guard=guard});
                for(int j=0;j<30;j++) duel.Step(.01f,default);
                Expect(hen.Live==guard && duel.Returns==(guard?1:0) && !duel.ShowGuardCue(guard?shot:wide)
                    && (duel.Notice=="HEN SAVED!")==guard,"Rescue disagreed with actual damage");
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
                    // Play the actual alternate objectives before checking the forge save.
                    if(run.Phase==Phase.Fight && run.Linked && run.Shielded(run.Lead) && run.Cooldown==0)
                    {
                        run.Shots.Add(new Shot{spell=Spell.Fire,caster=run.Dragons[1],target=run.Player,duration=.01f});
                        run.Step(.01f,new Orders{guard=true});
                    }
                    var aim=run.Bells?run.BellAt(run.GoldBell,run.FlightTime(run.BellAt(run.GoldBell))):new Vector2(.5f,320);
                    var input=new Orders{aimPoint=aim,firing=run.ShotsFired<expected};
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
                Fire(game,game.Bells?game.Mission.BellGoal:game.Dragons.Length);
                if(i%2==0) for(int j=0;j<160;j++) game.Step(.01f,default);
                book.Observe(game);
                save.Track(game);
                int score=game.Score,bonus=game.Bonus;
                game=Reload();
                Expect(game.Phase==Phase.Forge && game.Enemy==0 && game.Score==score &&
                    game.Bonus==bonus && save.InForge,"Lost pending forge choice or round bonus");
                game.Upgrade(i==2 || i==6);
                Expect(game.RoundReturns==0 && game.RoundAccuracy==0,"Previous round stats survived forge");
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
