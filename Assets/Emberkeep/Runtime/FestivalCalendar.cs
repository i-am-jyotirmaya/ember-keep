using System;
using UnityEngine;

namespace Emberkeep
{
    public enum Occasion { Automatic=-1, Off=0, Christmas=1, Spring=2, Halloween=3 }

    // Recurring local dates, inclusive of both ends. A December-to-January
    // event wraps across New Year without having to ship a new calendar.
    public sealed class FestivalCalendar : ScriptableObject
    {
        [Serializable]
        public struct Window
        {
            public Occasion theme;
            [Range(1,12)] public int startMonth;
            [Range(1,31)] public int startDay;
            [Range(1,12)] public int endMonth;
            [Range(1,31)] public int endDay;

            internal bool Includes(int today)
            {
                int start=startMonth*100+startDay, end=endMonth*100+endDay;
                return start<=end ? today>=start && today<=end : today>=start || today<=end;
            }
        }

        [Tooltip("Automatic follows the player's local calendar. Choose a theme to force it in builds.")]
        public Occasion mode=Occasion.Automatic;
        [Tooltip("Inclusive dates. The first matching entry wins. Choose Off to exclude dates.")]
        public Window[] events={
            new() { theme=Occasion.Christmas,startMonth=12,startDay=20,endMonth=1,endDay=2 },
            new() { theme=Occasion.Spring,startMonth=3,startDay=20,endMonth=4,endDay=12 },
            new() { theme=Occasion.Halloween,startMonth=10,startDay=20,endMonth=10,endDay=31 }
        };

        void OnValidate()
        {
            // Allow leap day but keep the inspector from scheduling April 31.
            for(int i=0;i<events.Length;i++)
            {
                ref var entry=ref events[i];
                entry.startMonth=Math.Clamp(entry.startMonth,1,12);
                entry.endMonth=Math.Clamp(entry.endMonth,1,12);
                entry.startDay=Math.Clamp(entry.startDay,1,DateTime.DaysInMonth(2000,entry.startMonth));
                entry.endDay=Math.Clamp(entry.endDay,1,DateTime.DaysInMonth(2000,entry.endMonth));
            }
        }

        public Occasion OnDate(DateTime date)
        {
            if(mode!=Occasion.Automatic) return mode;
            int today=date.Month*100+date.Day;
            foreach(var entry in events)
                if(entry.theme!=Occasion.Automatic && entry.Includes(today)) return entry.theme;
            return Occasion.Off;
        }
    }
}
