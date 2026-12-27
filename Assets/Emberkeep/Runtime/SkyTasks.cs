using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Emberkeep.GildedPanel;
using static Emberkeep.Inlay;

namespace Emberkeep
{
    internal sealed partial class SkyAtlas
    {
#if EMBERKEEP_STUDY
        static bool ShowReminders => false;
#else
        static bool ShowReminders => Application.platform==RuntimePlatform.Android;
#endif
        Reminders reminders;
        GildedPanel bookPanel,settingsPanel;
        Button replay,taskFight,taskReminders;
        Button savedToggle,dailyToggle,festivalToggle,testToggle,systemSettings,cycle;
        TMP_Text taskTitle,taskDetail,stampTotal,taskHint,preview,clockLabel,savedLabel;
        readonly RawImage[] steps=new RawImage[8];
        readonly RawImage[] decals=new RawImage[5], stamps=new RawImage[5];
        readonly TMP_Text[] captions=new TMP_Text[5];
        Destination selectedSave;
        (int index,int stage) beforePreview;
        bool taskPreview,previewReplay;
        int accuracy=-1;
        float nextUpdate;
        bool waiting;
        DateTime lastDate;
        bool Overlay => bookPanel.root.activeSelf || settingsPanel.root.activeSelf;

        Button Option(GildedPanel panel,string name,Action click,float x,float y,float w,bool gold=false)
        {
            var b=panel.Link(name,()=>{play(Cue.Click); click();},gold);
            Fit(b,x,y,w,78,28);
            return b;
        }

        static TMP_Text Line(GildedPanel panel,string name,float y,int size,int color,bool bold=false)
        {
            var t=panel.Text(name,color,bold);
            Type(t,0,y,944,size*1.6f,size);
            return t;
        }

        void BuildTasks(Hud hud,Reminders service)
        {
            reminders=service;
            replay=Link("Replay goal",PreviewReplay,487,-166,444,76,26);
            bookPanel=new GildedPanel(hud,"Pip's sticker book");
            settingsPanel=new GildedPanel(hud,"Reminder settings");
            foreach(var panel in new[]{bookPanel,settingsPanel})
            {
                var dim=panel.root.transform.Find("Dimmer").GetComponent<RawImage>();
                dim.raycastTarget=true;
                dim.color=C(Ink,.94f);
            }
            Line(bookPanel,"Album",302,49,Gold,true).text="PIP'S STICKER BOOK";
            taskTitle=Line(bookPanel,"Daily challenge",227,40,Aqua,true);
            taskDetail=Line(bookPanel,"Task progress",173,34,White);
            for(int i=0;i<steps.Length;i++)
                steps[i]=bookPanel.Art("Progress "+(i+1),null);
            for(int i=0;i<5;i++)
            {
                float x=(i-2)*173;
                var decal=decals[i]=bookPanel.Art("Egg decal "+i,Resources.Load<Texture>("Emberkeep/"+DailyTask.Decal(i)+" egg"));
                Box(decal,x,34,126,126);
                var label=captions[i]=bookPanel.Text("Decal "+i,Gold,true);
                Type(label,x,-49,167,45,28);
                var mark=stamps[i]=bookPanel.Art("Stamp "+i,null);
                KeeperIcons.Set(mark,KeeperIcon.Star);
                Box(mark,(i-2)*65,-116,56,56);
            }
            stampTotal=Line(bookPanel,"Stamps",-173,33,Gold,true);
            taskHint=Line(bookPanel,"Tip",-220,27,White);
            taskReminders=Option(bookPanel,"REMINDERS",ShowSettings,-174,-302,328);
            taskFight=Option(bookPanel,"FIND FIGHT",FindFight,ShowReminders?174:0,-302,328,true);

            Line(settingsPanel,"Title",308,49,Gold,true).text="PIP'S REMINDERS";
            Line(settingsPanel,"Schedule",247,25,White).text="Local time   •   One at a time   •   Up to two per week";
            clockLabel=Line(settingsPanel,"Hour",182,36,Aqua,true);
            Option(settingsPanel,"<",()=>SetHour(-1),-200,182,101);
            Option(settingsPanel,">",()=>SetHour(1),200,182,101);
            savedLabel=Line(settingsPanel,"Destination",108,26,White);
            savedToggle=Option(settingsPanel,"Saved game",()=>Toggle(selectedSave),-116,40,622);
            cycle=Option(settingsPanel,"CHANGE",CycleSave,322,40,211);
            dailyToggle=Option(settingsPanel,"Daily tasks",()=>Toggle(Destination.Daily),-219,-48,418);
            festivalToggle=Option(settingsPanel,"Festivals",()=>Toggle(Destination.Festival),219,-48,418);
            preview=Line(settingsPanel,"Next reminder",-123,25,Aqua,true);
            testToggle=Option(settingsPanel,"TEST IN 1 MIN",()=>Toggle(Destination.Map),0,-188,490);
            systemSettings=Option(settingsPanel,"ANDROID SETTINGS",reminders.Settings,0,-188,490);
            Option(settingsPanel,"TURN ALL OFF",()=>{reminders.TurnOff(); RefreshSettings();},-220,-295,417);
            Option(settingsPanel,"DONE",HideOverlay,220,-295,417,true);
        }

        void SetHour(int delta)
        {
            var prefs=reminders.Prefs;
            prefs.hour=9+(prefs.hour-9+delta+12)%12;
            progress.Save();
            RefreshSettings();
        }

        void Toggle(Destination target)
        {
            if(target==Destination.None) return;
            reminders.Toggle(target,ReminderPlan.Checkpoint(progress,campaign,target).key);
            RefreshSettings();
        }

        void CycleSave()
        {
            for(int i=0;i<3;i++)
            {
                selectedSave=(Destination)((int)selectedSave%3+1);
                if(ReminderPlan.Checkpoint(progress,campaign,selectedSave).key!="") break;
            }
            RefreshSettings();
        }

        void ShowSettings()
        {
            bookPanel.root.SetActive(false);
            settingsPanel.root.SetActive(true);
            selectedSave=ReminderPlan.Saved(progress,campaign,reminders.Prefs.requested);
            if(selectedSave==Destination.None) selectedSave=ReminderPlan.Saved(progress,campaign);
            RefreshSettings();
        }

        internal void ResumeSettings()
        {
            if(settingsPanel.root.activeSelf) RefreshSettings();
        }

        void RefreshSettings()
        {
            var prefs=reminders.Prefs;
            waiting=reminders.Requesting;
            lastDate=DateTime.Today;
            var point=ReminderPlan.Checkpoint(progress,campaign,selectedSave);
            bool chosen=point.key!="" && prefs.requested==point.key;
            var plan=reminders.Preview(point.key,false,false);
            clockLabel.text=DateTime.Today.AddHours(prefs.hour).ToString("h tt",System.Globalization.CultureInfo.InvariantCulture);
            savedLabel.text=plan==null?"Clear a chapter or save a run for a one-time reminder.":point.label+"   •   "+plan.Local.ToString("ddd, MMM d");
            Type(savedLabel,0,plan==null?62:108,944,44,26);
            savedToggle.gameObject.SetActive(plan!=null);
            cycle.gameObject.SetActive(plan!=null);
            cycle.interactable=plan!=null && (ReminderPlan.Saved(progress,campaign)!=selectedSave ||
                (selectedSave==Destination.Watch && campaign.CanResume) ||
                (selectedSave!=Destination.Stage && ReminderPlan.Checkpoint(progress,campaign,Destination.Stage).key!=""));
            bool tomorrow=plan!=null && plan.Local.Date==DateTime.Today.AddDays(1);
            if(plan!=null)
                Select(savedToggle,chosen?"SAVED REMINDER ON  •  CANCEL":tomorrow?"REMIND ME TOMORROW":"REMIND ME "+plan.Local.ToString("MMM d").ToUpperInvariant(),chosen);
            Select(dailyToggle,"DAILY TASKS   "+(prefs.daily?"ON":"OFF"),prefs.daily);
            Select(festivalToggle,"FESTIVALS   "+(prefs.festivals?"ON":"OFF"),prefs.festivals);
            var next=reminders.Preview(prefs.requested,prefs.daily,prefs.festivals);
            string status=next==null?(prefs.daily && progress.Cleared<1?"Daily tasks unlock after chapter 1.":"Choose a reminder above. You can turn it off anytime."):
                "Next   •   "+next.Local.ToString("ddd, MMM d")+"   •   "+ReminderPlan.Checkpoint(progress,campaign,next.target).label;
            if(next!=null && next.target is Destination.Daily or Destination.Festival)
                status+=next.target==Destination.Daily?"Daily task":"Festival";
            preview.text=reminders.Requesting?"Waiting for Android permission":reminders.TestArmed?
                "Leave the app to test. This replaces the next scheduled alert.":reminders.Status??status;
            systemSettings.gameObject.SetActive(reminders.NeedsSettings);
#if EMBERKEEP_REMINDER_TEST
            testToggle.gameObject.SetActive(!reminders.NeedsSettings);
            Caption(testToggle,reminders.TestArmed?"CANCEL TEST":"TEST IN 1 MIN");
#else
            testToggle.gameObject.SetActive(false);
#endif
        }

        void ShowBook()
        {
            bookPanel.root.SetActive(true);
            var d=progress.Daily;
            bool unlocked=progress.Cleared>0;
            bool done=unlocked && d.Done;
            taskTitle.text=!unlocked?"YOUR FIRST MISSION":done?"STAMP EARNED":"TODAY   •   "+d.Name.ToUpperInvariant();
            taskTitle.color=C(done?Gold:Aqua);
            taskDetail.text=unlocked?$"{DailyTask.Goal(d.kind)}    {d.count} / {d.Target}":"Clear chapter 1 to unlock daily missions.";
            for(int i=0;i<steps.Length;i++)
            {
                var segment=steps[i];
                bool visible=unlocked && i<d.Target;
                segment.gameObject.SetActive(visible);
                if(!visible) continue;
                float pitch=612f/d.Target;
                Box(segment,(i-(d.Target-1)*.5f)*pitch,127,pitch-6,16);
                segment.color=C(i<d.count?(done?Gold:Aqua):0x415882);
            }
            stampTotal.text=$"{d.stamps} stamp{(d.stamps==1?"":"s")}   •   "+d.Next;
            taskHint.text=done?"Come back tomorrow for a new mission.":
                "Earn one stamp a day. Every five stamps unlock a decal.";
            for(int i=0;i<5;i++)
            {
                bool owned=d.Unlocked>i;
                decals[i].color=owned?Color.white:C(0x8391ab,.48f);
                captions[i].text=owned?DailyTask.Decal(i):$"{(i+1)*5} stamps";
                captions[i].color=C(owned?Gold:0xb5c5de);
                stamps[i].color=i<(d.stamps>0 && d.stamps%5==0?5:d.stamps%5)?Color.white:C(0x707896,.65f);
            }
            taskReminders.gameObject.SetActive(ShowReminders);
            Fit(taskReminders,done?0:-185,-302,348,86,30);
            taskFight.gameObject.SetActive(!done);
            Fit(taskFight,ShowReminders?185:0,-302,348,86,30);
            Caption(taskFight,unlocked?"FIND FIGHT":"VIEW CHAPTER 1");
        }

        void HideOverlay()
        {
            settingsPanel.root.SetActive(false);
            bookPanel.root.SetActive(false);
            Refresh();
        }

        void FindFight()
        {
            if(!bookPanel.root.activeSelf || !taskFight.gameObject.activeSelf) return;
            bookPanel.root.SetActive(false);
            beforePreview=(index,stage);
            index=stage=0;
            tab=Tab.Chapters;
            fromDaily=taskPreview=true;
            Refresh();
        }

        void PreviewReplay()
        {
            showEnd=won=false;
            loot="";
            stage=SkyRoute.Stages(index)-1;
            previewReplay=true;
            Refresh();
        }

        void TaskLayout()
        {
            replay.gameObject.SetActive(false);
            Type(heading,-283,319,930,64,40);
            var d=progress.Daily;
            if(won && progress.Cleared>0)
            {
                Type(heading,-283,319,930,62,32,true);
                heading.text+="\n<size=70%><color=#80FFDF>DAILY   •   "+d.Summary+"</color></size>";
            }
            if(tab!=Tab.Chapters || EscortSelected) return;
            if(taskPreview && progress.Cleared>0) objective.text="DAILY MISSION\n"+d.Summary;
            string goal=progress.ReplayGoal(index,accuracy);
            if(previewReplay && goal!="") objective.text="ONE MORE STAR\n"+goal;
            if(!won || goal=="") return;
            replay.gameObject.SetActive(true);
            Caption(replay,"PREVIEW REPLAY");
            Type(body,487,59,454,118,25,true);
            Type(objective,487,-52,458,84,25,true);
            objective.text=goal;
            Type(rewards,487,-108,467,30,22);
        }

        Button resultGoal;
        TMP_Text resultProgress;
        internal void ResultTask(Hud hud,Siege game,float width,Action previewStage)
        {
            if(progress.Cleared<1 || game.Practice) return;
            if(!resultGoal)
            {
                resultGoal=ui.Link("Preview stage",previewStage);
                resultProgress=ui.Text("Daily result",Aqua,true);
            }
            bool lost=game.Phase==Phase.Defeat;
            var panel=hud.panels[(int)(lost?ScreenPanel.Defeat:game.Phase==Phase.Victory?ScreenPanel.Victory:
                game.Round==0?ScreenPanel.Forge:ScreenPanel.Arsenal)].transform;
            if(resultProgress.transform.parent==panel && resultProgress.gameObject.activeSelf) return;
            resultProgress.transform.SetParent(panel,false);
            resultGoal.transform.SetParent(panel,false);
            resultProgress.gameObject.SetActive(true);
            var goal=lost?"":progress.ReplayGoal(game.Mission.number-1,game.RoundAccuracy);
            resultGoal.gameObject.SetActive(goal!="");
            resultProgress.text="DAILY   •   "+progress.Daily.Summary;
            float unit=900f/Mathf.Max(1,Screen.height);
            float w=Mathf.Min(1500,width-2*unit*Mathf.Max(Screen.safeArea.xMin,Screen.width-Screen.safeArea.xMax));
            float y=401-unit*(Screen.height-Screen.safeArea.yMax);
            Type(resultProgress,goal==""?0:-w*.26f,y,goal==""?w:w*.46f,68,27,true);
            if(goal=="") return;
            Caption(resultGoal,"PREVIEW REPLAY   •   "+goal);
            Fit(resultGoal,w*.24f,y,w*.51f,73,25);
        }

        void UpdateTasks()
        {
            if(Time.unscaledTime<nextUpdate) return;
            nextUpdate=Time.unscaledTime+.5f;
            if(progress.Cleared>0 && DailyTask.Day(DateTime.Now)>progress.Daily.day)
            {
                progress.Today(DateTime.Now,campaign.TutorialDone);
                Refresh();
            }
            if(settingsPanel.root.activeSelf && (reminders.Requesting || waiting || lastDate!=DateTime.Today))
                RefreshSettings();
        }
    }
}
