using System;

namespace Emberkeep
{
    internal enum Destination { None, Watch, Campaign, Stage, Daily, Festival, Map }

    [Serializable]
    internal sealed class ReminderPrefs
    {
        public bool daily, festivals;
        public int hour=18;
        public string requested;
        public long earliest, latest;
        public int lastFestival;
        // Store only the queued request. Unity's JSON format can turn null objects into empty ones.
        public string pending;
        internal bool Any => daily || festivals || !string.IsNullOrEmpty(requested);
        internal void Clear() { daily=festivals=false; requested=pending=""; }
        internal bool Allows(long utc) => utc-latest>=TimeSpan.TicksPerDay && utc-earliest>=7*TimeSpan.TicksPerDay;
    }

    [Serializable]
    internal sealed class ReminderPlan
    {
        public Destination target;
        public int day;
        public long utc;
        public string key, text;
        public bool preview;
        internal DateTime Local => new DateTime(utc,DateTimeKind.Utc).ToLocalTime();

        internal static (string key,string label) Checkpoint(SkyProgress sky,CampaignSave save,Destination target)
        {
            var run=sky.Watch;
            if(target==Destination.Watch && sky.Cleared>=8 && run!=null && !run.defeated)
                return ($"w/{run.seed}/{run.wave}",$"Night Watch • Wave {run.wave}");
            if(target==Destination.Campaign && save.CanResume)
                return ($"c/{save.Level}/{save.InForge}",save.InForge?"Book I • Upgrade ready":$"Book I • Chapter {save.Level+1}");
            if(target==Destination.Stage && sky.Cleared<SkyRoute.Count &&
                (sky.Cleared>0 || sky.StageIndex(sky.Next)>0))
                return ($"s/{sky.Next}/{sky.StageIndex(sky.Next)}",$"Mission {sky.Next+1} • Stage {sky.StageIndex(sky.Next)+1}");
            return ("","");
        }

        internal static Destination Saved(SkyProgress sky,CampaignSave save,string key=null)
        {
            foreach(var target in new[]{Destination.Watch,Destination.Campaign,Destination.Stage})
            {
                var point=Checkpoint(sky,save,target);
                if(point.key!="" && (key==null || point.key==key)) return target;
            }
            return Destination.None;
        }

        internal static ReminderPlan Next(DateTime now,SkyProgress sky,CampaignSave save,FestivalCalendar calendar,
            string requested,bool daily,bool festivals,bool preview=false)
        {
            var prefs=sky.Reminders;
            var checkpoint=Saved(sky,save,requested??"");
            if(!preview && checkpoint==Destination.None && !festivals && (!daily || sky.Cleared==0)) return null;
            for(int offset=preview?0:1;offset<=(preview?0:366);offset++)
            {
                DateTime local=preview?now.AddMinutes(1):now.Date.AddDays(offset).AddHours(Math.Clamp(prefs.hour,9,20));
                long utc=local.ToUniversalTime().Ticks;
                if(!preview && !prefs.Allows(utc)) continue;
                int day=DailyTask.Day(local);
                bool opening=festivals && calendar && calendar.mode==Occasion.Automatic &&
                    day>prefs.lastFestival && calendar.OnDate(local)!=Occasion.Off &&
                    calendar.OnDate(local)!=calendar.OnDate(local.AddDays(-1));
                if(!preview && checkpoint==Destination.None && !opening &&
                    (!daily || sky.Cleared==0 || day<=sky.Daily.day)) continue;
                var plan=new ReminderPlan{day=day,utc=utc,preview=preview};
                if(checkpoint!=Destination.None)
                {
                    var point=Checkpoint(sky,save,checkpoint);
                    plan.target=checkpoint;
                    plan.key=point.key;
                    plan.text="Pick up where you left off. "+point.label;
                }
                else if(preview)
                {
                    plan.target=Destination.Map;
                    plan.text="Your test reminder is here. Visit the World Map.";
                }
                else if(opening)
                {
                    // Give the single opening day precedence over a recurring daily task.
                    var theme=calendar.OnDate(local);
                    plan.target=Destination.Festival;
                    plan.key=theme.ToString();
                    plan.text=theme switch {
                        Occasion.Christmas=>"The hens have their Christmas caps on. Visit the snowy keep!",
                        Occasion.Halloween=>"The hens are wearing Halloween hats. Visit the keep!",
                        _=>"Spring flowers are blooming at the keep. Come see the hens!"
                    };
                }
                else
                {
                    plan.target=Destination.Daily;
                    plan.key=sky.Daily.ForDay(day).ToString();
                    plan.text="Pip’s task today • "+DailyTask.Goal(sky.Daily.ForDay(day))+".";
                }
                return plan;
            }
            return null;
        }

        internal Destination Resolve(DateTime now,SkyProgress sky,CampaignSave save,FestivalCalendar calendar)
        {
            if(day!=DailyTask.Day(now)) return Destination.Map;
            if(target==Destination.Daily)
                return sky.Cleared>0 && !sky.Daily.Done && sky.Daily.kind.ToString()==key?target:Destination.Map;
            if(target==Destination.Festival)
                return calendar && calendar.OnDate(now).ToString()==key?target:Destination.Map;
            return !string.IsNullOrEmpty(key) && Checkpoint(sky,save,target).key==key?target:Destination.Map;
        }

        internal void Record(ReminderPrefs prefs)
        {
            if(preview || utc<=prefs.latest) return;
            prefs.earliest=prefs.latest;
            prefs.latest=utc;
            if(target==Destination.Festival) prefs.lastFestival=day;
            if(prefs.requested==key) prefs.requested="";
        }
    }
}
