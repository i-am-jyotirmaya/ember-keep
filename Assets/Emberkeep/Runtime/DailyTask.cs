using System;

namespace Emberkeep
{
    internal enum TaskKind { Eggs, Hens, Reflect }

    [Serializable]
    internal sealed class DailyTask
    {
        public int day, count, stamps, lastStamp;
        public TaskKind kind;
        public bool shieldLearned;

        internal static int Day(DateTime local) => (int)(local.Date.Ticks/TimeSpan.TicksPerDay);
        internal TaskKind ForDay(int date) => (TaskKind)(date%(shieldLearned?3:2));
        internal int Target => kind==TaskKind.Eggs?8:2;
        internal bool Done => day>0 && lastStamp==day;
        internal string Name => kind switch {
            TaskKind.Eggs=>"Egg marksman", TaskKind.Hens=>"Quick paws", _=>"Send it back"
        };
        internal static string Goal(TaskKind task) => task switch {
            TaskKind.Eggs=>"Land 8 direct egg hits", TaskKind.Hens=>"Catch 2 live hens", _=>"Reflect 2 attacks"
        };
        internal string Summary => Goal(kind)+"   "+count+"/"+Target+(Done?"   Stamp earned!":"");
        internal int Unlocked => Math.Min(5,stamps/5);
        internal string Next => Unlocked==5?"All five decals collected":
            $"{5-stamps%5} to {Decal(Unlocked)}";
        internal static string Decal(int slot) => slot switch {
            0=>"Fire", 1=>"Ice", 2=>"Shock", 3=>"Thunder", _=>"Earth"
        };

        internal bool Roll(int date)
        {
            if(date<=day || date<=lastStamp) return false;
            day=date;
            count=0;
            kind=ForDay(date);
            return true;
        }

        internal bool Credit(TaskKind action,int date)
        {
            if(action==TaskKind.Reflect) shieldLearned=true;
            if(day==0 || day!=date || day<=lastStamp || action!=kind || count>=Target) return false;
            if(++count==Target)
            {
                lastStamp=day;
                stamps++;
            }
            return true;
        }
    }

    internal sealed partial class SkyProgress
    {
        internal sealed partial class Profile
        {
            public DailyTask daily;
            public ReminderPrefs reminders;
        }

        internal DailyTask Daily => data.daily??=new DailyTask();
        internal ReminderPrefs Reminders => data.reminders??=new ReminderPrefs();

        internal void Today(DateTime now,bool trained=false)
        {
            if(Cleared<1) return;
            var task=Daily;
            bool learned=!task.shieldLearned && (trained || Cleared>=2);
            if(learned) task.shieldLearned=true;
            if(task.Roll(DailyTask.Day(now)) || learned) Save();
        }

        // Use the date pinned when this fight began, even across a pause or midnight.
        internal void CountTask(TaskKind action,int date)
        {
            if(Cleared<1 || !Daily.Credit(action,date)) return;
            Save();
        }

        internal string ReplayGoal(int chapter,int accuracy)
        {
            if(Stars(chapter)==0 || Stars(chapter)==3) return "";
            var goals=Goals(chapter);
            if(Stars(chapter)==2 && goals==StarGoal.Win)
                return "Confirm stars: 70% accuracy and 3+ hearts without reviving.";
            if((goals&StarGoal.Accuracy)==0)
                return (accuracy>=0?$"You hit {accuracy}%. ":"")+$"Reach {StarAccuracy}% accuracy.";
            return $"Finish with {StarHearts}+ hearts without reviving.";
        }
    }
}
