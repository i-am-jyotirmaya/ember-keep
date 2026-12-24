using System;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using Unity.Notifications.Android;
#endif

namespace Emberkeep
{
    internal sealed class Reminders
    {
        readonly SkyProgress sky;
        readonly CampaignSave save;
        readonly FestivalCalendar calendar;
        internal ReminderPrefs Prefs => sky.Reminders;
        internal string Status { get; private set; }
        internal bool TestArmed { get; private set; }
        internal bool Requesting => accept!=null;
        Action accept;
        internal bool NeedsSettings { get; private set; }
        ReminderPlan tapped;
        bool background;

        internal Reminders(SkyProgress sky,CampaignSave save)
        {
            this.sky=sky;
            this.save=save;
            calendar=Resources.Load<FestivalCalendar>("Emberkeep/FestivalCalendar");
            Resume();
        }

        internal ReminderPlan Preview(string request,bool daily,bool festivals) =>
            ReminderPlan.Next(DateTime.Now,sky,save,calendar,request,daily,festivals);

        internal void TurnOff()
        {
            accept=null;
            TestArmed=false;
            Prefs.Clear();
            sky.Save();
            Status="All reminders are off.";
#if UNITY_ANDROID && !UNITY_EDITOR
            try { AndroidNotificationCenter.CancelNotification(Id); }
            catch(AndroidJavaException) { Status="Check notification access in Android settings."; }
#endif
        }

        internal void Toggle(Destination category,string key="")
        {
            if(Requesting) return;
            bool active=category switch {
                Destination.Daily=>Prefs.daily, Destination.Festival=>Prefs.festivals,
                Destination.Map=>TestArmed, _=>Prefs.requested==key && key!=""
            };
            void Apply()
            {
                if(category==Destination.Daily) Prefs.daily=!active;
                else if(category==Destination.Festival) Prefs.festivals=!active;
                else if(category==Destination.Map) TestArmed=!active;
                else Prefs.requested=active?"":key;
                sky.Save();
                Status=null;
            }
            if(active) { Apply(); return; }
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                EnsureChannel();
                request=new PermissionRequest();
                accept=Apply;
                Poll();
            }
            catch(AndroidJavaException) { Failed(); }
#else
            Status="Device reminders are available on Android.";
#endif
        }

        internal void Settings()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try { AndroidNotificationCenter.OpenNotificationSettings(); }
            catch(AndroidJavaException) { Failed(); }
#endif
        }

        internal void Poll()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if(!Requesting || request.Status==PermissionStatus.RequestPending) return;
            var apply=accept;
            accept=null;
            try
            {
                if(Allowed())
                {
                    NeedsSettings=false;
                    apply();
                }
                else Blocked();
            }
            catch(AndroidJavaException) { Failed(); }
#endif
        }

        internal void Visited(Destination target)
        {
            if(string.IsNullOrEmpty(Prefs.requested)) return;
            var saved=ReminderPlan.Saved(sky,save,Prefs.requested);
            if(saved!=target && saved!=Destination.None) return;
            Prefs.requested="";
            sky.Save();
        }

        internal Destination TakeTap()
        {
            var plan=tapped;
            tapped=null;
            if(plan==null) return Destination.None;
            var now=DateTime.Now;
            sky.Today(now,save.TutorialDone);
            return plan.Resolve(now,sky,save,calendar);
        }

        internal void Pause()
        {
            if(background) return;
            background=true;
#if UNITY_ANDROID && !UNITY_EDITOR
            Visited(Destination.None);
            if(Requesting || (!Prefs.Any && !TestArmed)) return;
            try
            {
                if(!Allowed()) { Blocked(); return; }
                var plan=ReminderPlan.Next(DateTime.Now,sky,save,calendar,Prefs.requested,Prefs.daily,Prefs.festivals,TestArmed);
                if(plan==null) return;
                var note=new AndroidNotification(plan.preview?"Ember Keep • Test":"Ember Keep",plan.text,plan.Local) {
                    ShowInForeground=false, ShouldAutoCancel=true, IntentData=plan.utc.ToString()
                };
                AndroidNotificationCenter.SendNotificationWithExplicitID(note,Channel,Id);
                Prefs.pending=JsonUtility.ToJson(plan);
                TestArmed=false;
                sky.Save();
            }
            catch(AndroidJavaException) { Failed(); }
#endif
        }

        internal void Resume()
        {
            background=false;
#if UNITY_ANDROID && !UNITY_EDITOR
            if(!Prefs.Any && string.IsNullOrEmpty(Prefs.pending) && !NeedsSettings) return;
            try
            {
                if(!string.IsNullOrEmpty(Prefs.pending))
                {
                    var plan=JsonUtility.FromJson<ReminderPlan>(Prefs.pending);
                    var intent=AndroidNotificationCenter.GetLastNotificationIntent();
                    bool opened=intent?.Id==Id && intent.Notification.IntentData==plan.utc.ToString();
                    var status=AndroidNotificationCenter.CheckScheduledNotificationStatus(Id);
                    if(opened) tapped=plan;
                    // A dismissed notification also counts. An early return cancels without spending a slot.
                    if(opened || status==NotificationStatus.Delivered ||
                       (plan.utc<=DateTime.UtcNow.Ticks && status!=NotificationStatus.Scheduled))
                        plan.Record(Prefs);
                    AndroidNotificationCenter.CancelNotification(Id);
                    Prefs.pending="";
                    sky.Save();
                }
                if(!Requesting)
                {
                    EnsureChannel();
                    if(!Allowed()) Blocked();
                    else { NeedsSettings=false; Status=null; }
                }
            }
            catch(AndroidJavaException) { Failed(); }
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        const string Channel="emberkeep.reminders";
        const int Id=71053;
        PermissionRequest request;

        static void EnsureChannel() =>
            AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel(
                Channel,"Pip’s reminders","Saved games, daily tasks and festivals",Importance.Low) {
                    EnableVibration=false,CanShowBadge=false
                });

        static bool Allowed() => AndroidNotificationCenter.UserPermissionToPost==PermissionStatus.Allowed &&
            AndroidNotificationCenter.GetNotificationChannel(Channel).Enabled;

        void Blocked()
        {
            NeedsSettings=true;
            Prefs.Clear();
            TestArmed=false;
            sky.Save();
            Status="Reminders are off. Check Android notification settings.";
        }

        void Failed()
        {
            accept=null;
            Status="Android reminders are unavailable. Try again later.";
        }
#endif
    }
}
