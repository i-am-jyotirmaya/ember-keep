#if UNITY_EDITOR || EMBERKEEP_CHECK
using System;
using UnityEngine;

namespace Emberkeep
{
    internal sealed partial class SkyProgress
    {
        internal static void CheckEngagement()
        {
            void Expect(bool ok,string error)
            {
                if(!ok) throw new InvalidOperationException(error);
            }
            var book=new ProgressBook(false);
            // Exercise the actual combat sites with practice and a real duel.
            var live=new SkyProgress(book,"{\"cleared\":2}");
            foreach(var kind in new[]{TaskKind.Eggs,TaskKind.Hens,TaskKind.Reflect})
            {
                live.Today(DateTime.Now);
                live.Daily.kind=kind;
                live.Daily.count=0;
                foreach(bool practice in new[]{true,false})
                {
                    var duel=new Siege((_,_,_)=>HitPart.Head,31,live.Wallet,profile:live){Practice=practice};
                    duel.SetRail(.05f,.95f);
                    for(int step=0;step<200 && duel.Phase==Phase.Arrival;step++) duel.Step(.01f,default);
                    if(kind==TaskKind.Hens) duel.Flock[0].Place(duel.Player,0);
                    else duel.Shots.Add(new Shot{spell=kind==TaskKind.Eggs?Spell.Egg:Spell.Fire,
                        caster=duel.Lead,target=duel.Player,destination=duel.Lead.Face,duration=.01f});
                    duel.Step(.01f,new Orders{guard=kind==TaskKind.Reflect,pickup=kind==TaskKind.Hens});
                    Expect(live.Daily.count==(practice?0:1),"Combat task "+kind+" practice="+practice);
                }
                live=new SkyProgress(book,JsonUtility.ToJson(live.data));
                Expect(live.Daily.count==1,"Partial task did not survive reload");
            }
            var empty=new SkyProgress(book);
            empty=new SkyProgress(book,JsonUtility.ToJson(empty.data));
            Expect(empty.Watch==null && ReminderPlan.Saved(empty,new CampaignSave(false))==Destination.None,
                "Empty save produced a Night Watch reminder");
            var date=new DateTime(2026,12,19,18,0,0,DateTimeKind.Local);
            var save=new CampaignSave(false);
            var sky=new SkyProgress(book,"{\"cleared\":1,\"gold\":45}");
            var calendar=Resources.Load<FestivalCalendar>("Emberkeep/FestivalCalendar");
            ReminderPlan Next(string key="",bool daily=true,bool festival=false) =>
                ReminderPlan.Next(date,sky,save,calendar,key,daily,festival);
            Expect(!sky.Reminders.Any && sky.Reminders.hour==18 && sky.Daily.stamps==0,"Legacy defaults");
            sky.Today(date,true);
            for(int i=0;i<5;i++)
            {
                sky.Today(date.AddDays(i*2));
                var d=sky.Daily;
                var kind=d.kind;
                int day=d.day;
                sky.CountTask((TaskKind)(((int)kind+1)%3),day);
                sky.CountTask(kind,day-1);
                Expect(d.count==0,"Incorrect goal or stale event counted");
                for(int j=0;j<d.Target+2;j++) sky.CountTask(kind,day);
                sky=new SkyProgress(book,JsonUtility.ToJson(sky.data));
                sky.Today(date.AddDays(-1));
                sky.CountTask(kind,day);
                Expect(sky.Daily.stamps==i+1 && sky.Daily.Done && sky.Daily.day==day,"Repeated/lost stamp");
            }
            Expect(sky.Daily.Unlocked==1 && sky.Gold==45,"Cosmetic reward affected economy");
            sky=new SkyProgress(book,"{\"cleared\":8,\"stars\":[2]}");
            sky.Today(date,true);
            Expect(sky.ReplayGoal(0,60).Contains("70%") && sky.ReplayGoal(0,60).Contains("hearts"),"Legacy goal");
            sky.CompleteChapter(0,StarGoal.Win|StarGoal.Hearts);
            Expect(sky.ReplayGoal(0,67).Contains("67%"),"Missing accuracy prompt");
            sky.CompleteChapter(0,StarGoal.Win|StarGoal.Accuracy);
            Expect(sky.ReplayGoal(0,90)=="","Unneeded replay suggestion");

            var d1=Next();
            Expect(d1.target==Destination.Daily && d1.Local==date.AddDays(1),"Daily time");
            // Delivery may cross midnight or arrive after the player finished.
            var recipient=new SkyProgress(book,"{\"cleared\":8}");
            recipient.Today(d1.Local);
            Expect(d1.Resolve(d1.Local,recipient,save,calendar)==Destination.Daily,"Live daily reminder missed the book");
            var mission=recipient.Daily;
            for(int i=0;i<=mission.Target;i++) recipient.CountTask(mission.kind,mission.day);
            Expect(mission.Done && mission.stamps==1 && d1.Resolve(d1.Local,recipient,save,calendar)==Destination.Map,
                "Completed mission reopened or stamped twice");
            var tomorrow=d1.Local.AddDays(1);
            recipient.Today(tomorrow);
            recipient.CountTask(mission.kind,d1.day);
            Expect(!mission.Done && mission.count==0 && mission.stamps==1 &&
                d1.Resolve(tomorrow,recipient,save,calendar)==Destination.Map,"Old fight or reminder crossed midnight");
            var festival=Next("",false,true);
            Expect(festival.target==Destination.Festival && festival.day==d1.day,"Season opening");
            Expect(Next("",false,false)==null,"Default off");
            sky.StartWatch(false);
            sky.Watch.wave=4;
            sky.Watch.choosing=true;
            sky=new SkyProgress(book,JsonUtility.ToJson(sky.data));
            Expect(sky.Watch!=null && sky.Watch.wave==4 && sky.Watch.choosing,"Real watch lost after reload");
            var request=ReminderPlan.Checkpoint(sky,save,Destination.Watch);
            sky.Reminders.requested=request.key;
            var watch=Next(request.key,true,true);
            Expect(watch.Resolve(watch.Local,sky,save,calendar)==Destination.Watch && sky.Watch.choosing,"Perk lost");
            sky.EndWatch();
            sky=new SkyProgress(book,JsonUtility.ToJson(sky.data));
            Expect(sky.Watch==null,"Ended run reappeared after reload");
            Expect(watch.Resolve(watch.Local,sky,save,calendar)==Destination.Map,"Expired run");
            watch.Record(sky.Reminders);
            watch.Record(sky.Reminders);
            Expect(sky.Reminders.requested=="" && sky.Reminders.earliest==0,"Duplicate delivery");
            var d2=Next();
            Expect(d2.utc>=watch.utc+TimeSpan.TicksPerDay,"24h cap");
            d2.Record(sky.Reminders);
            Expect(Next().utc>=watch.utc+7*TimeSpan.TicksPerDay,"7 day cap");
            date=watch.Local;
            var later=Next("",false,true);
            Expect(later.Local.Month==3,"Christmas crossed year twice");
            sky.Reminders.Clear();
            Expect(!sky.Reminders.Any && string.IsNullOrEmpty(sky.Reminders.pending),"Opt out");
        }
    }
}
#endif
