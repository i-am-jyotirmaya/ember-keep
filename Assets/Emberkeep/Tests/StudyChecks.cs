#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;

namespace Emberkeep
{
    internal static class StudyChecks
    {
        // Editor-only, synthetic, non-persistent game data. No study accounts.
        internal static string Run(string output)
        {
            void Check(bool result,string why)
            {
                if(!result) throw new InvalidOperationException(why);
            }
            var events=new List<StudyEvent>();
            var book=new ProgressBook(false);
            var progress=new SkyProgress(book);
            long time=StudySession.Utc()-2000000;
            var test=new StudySession(Guid.NewGuid().ToString("N"),"1.0","cinder",true,progress,book,
                e=>{ e.source="synthetic"; events.Add(e); },()=>time);
            int Count(string key)=>events.Count(e=>e.kind==key);
            void Frame(Page page,Siege duel=null,Practice.Step step=Practice.Step.Move,bool replay=false)
            {
                time+=20;
                test.Frame(.02,page,0,duel,true,replay,step,false);
            }
            Frame(Page.Title);
            test.Emit("play_pressed","new");
            var lesson=new Siege((_,_,_)=>HitPart.Miss,7){Practice=true};
            Frame(Page.Battle,lesson);
            test.FinishLesson(false);
            test.FinishLesson(true);
            Frame(Page.Title);
            Frame(Page.Battle,lesson,Practice.Step.Ready,true);
            test.FinishLesson(true);
            Frame(Page.Title);
            Frame(Page.Battle,lesson);
            Frame(Page.Title);
            Check(Count("tutorial_skipped")==1 && Count("tutorial_completed")==1 &&
                Count("tutorial_abandoned")==1 && Count("tutorial_started")==3,"Lesson outcomes");
            var duel=new Siege((_,_,_)=>HitPart.Miss,7,new Diamonds(6));
            duel.Restore(new CampaignSave.Record{halfHearts=1});
            duel.SetRail(.04f,.96f);
            while(duel.Phase==Phase.Arrival) duel.Step(.01f,default);
            Frame(Page.Battle,duel);
            for(int i=0;i<510;i++) Frame(Page.Battle,duel);
            Check(Count("performance_sample")==1 && events.Last().value==50,"Sample window");
            void Lose()
            {
                duel.Shots.Add(new Shot { spell=Spell.Fire,target=duel.Player,duration=.01f,element=Element.Fire });
                for(int i=0;i<10000 && duel.Phase!=Phase.Defeat;i++) duel.Step(.01f,default);
                Frame(Page.Result,duel);
                Frame(Page.Result,duel);
            }
            Lose();
            Check(duel.Revive(),"Cannot revive");
            Frame(Page.Battle,duel);
            Lose();
            test.Retrying();
            Frame(Page.Battle,new Siege((_,_,_)=>HitPart.Miss,7));
            Check(Count("player_death")==2 && Count("revive")==1 && Count("retry_initiated")==1 &&
                events.First(e=>e.kind=="retry_initiated").parent==events.First(e=>e.kind=="player_death").attempt,
                "Revive/retry mismatch");
            test.Visibility(focus:false);
            test.Visibility(pause:true);
            time+=1800000;
            test.Visibility(focus:true);
            Frame(Page.Pause);
            test.Visibility(pause:false);
            Check(Count("application_backgrounded")==1 && Count("application_resumed")==1 &&
                Count("session_started")==2 && events.Last().elapsed==0,"Focus bounce or timeout");
            for(int i=0;i<9;i++) test.Error("exception");
            Check(Count("application_error")==5,"Log flood");
            test.Emit("export_requested");
            test.Quit();
            var dir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
            var journal=new StudyJournal(dir);
            foreach(var e in events) journal.Add(e);
            journal.Flush(true);
            Check(SpinWait.SpinUntil(()=>journal.ExportResult==1,5000),"Export timeout");
            Check(File.ReadAllLines(journal.Snapshot).Length==events.Count,"Incomplete snapshot");
            if(!string.IsNullOrEmpty(output)) File.Copy(journal.Snapshot,output,true);
            journal.Add(events.First());
            journal.Close(true);
            Check(SpinWait.SpinUntil(()=>!Directory.Exists(dir),5000),"Queued withdrawal");
            File.WriteAllText(dir,"unavailable");
            try
            {
                var blocked=new StudyJournal(dir);
                for(int i=0;i<512;i++) blocked.Add(events.First());
                blocked.Flush(true);
                Check(SpinWait.SpinUntil(()=>blocked.ExportResult==-1,5000) && blocked.TakeLoss()>=256,"Overflow");
                blocked.Close(true);
            }
            finally { File.Delete(dir); }
            return $"PASS {events.Count} synthetic records, transitions, offline export, withdrawal, unavailable disk";
        }
    }
}
#endif
