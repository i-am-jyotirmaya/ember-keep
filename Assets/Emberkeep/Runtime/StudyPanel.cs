#if EMBERKEEP_STUDY && UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Emberkeep.GildedPanel;
using static Emberkeep.Inlay;

namespace Emberkeep
{
    // Only present in the two adult, offline research APKs.
    internal sealed class StudyPanel
    {
#if EMBERKEEP_STORY_FIRST
        const string Arm="story";
#else
        const string Arm="cinder";
#endif
        readonly GildedPanel ui;
        readonly TMP_Text heading,body,note;
        readonly Button left,right,back;
        readonly SkyProgress progress;
        readonly ProgressBook book;
        readonly string root,choice;
        string token;
        long expires;
        StudyJournal journal;
        internal StudySession Session { get; private set; }
        int closed=-1;
        internal bool Blocking => ui.root.activeSelf || closed==Time.frameCount;

        static AndroidJavaObject Activity()
        {
            using var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            return player.GetStatic<AndroidJavaObject>("currentActivity");
        }

        internal StudyPanel(Hud hud,SkyProgress profile,ProgressBook collection)
        {
            progress=profile; book=collection;
            ui=new GildedPanel(hud,"Optional play study");
            var dimmer=ui.root.transform.Find("Dimmer").GetComponent<RawImage>();
            dimmer.raycastTarget=true;
            dimmer.color=C(Ink,.95f);
            heading=ui.Text("Study choice",Gold,true);
            body=ui.Text("Details",White);
            note=ui.Text("Study status",Aqua);
            Type(heading,0,252,850,78,50);
            Type(body,0,85,884,245,32,true);
            Type(note,0,-86,890,82,29,true);
            left=ui.Link("Decline",()=>{ if(Session==null) Decline(); else Export(); });
            right=ui.Link("Accept",()=>{ if(Session==null) Accept(); else Withdraw(); });
            back=ui.Link("BACK",Close);
            Fit(left,-220,-194,420,87,30);
            Fit(right,220,-194,420,87,30);
            Fit(back,0,-286,320,75,27);
            try
            {
                using var activity=Activity();
                using var folder=activity.Call<AndroidJavaObject>("getNoBackupFilesDir");
                root=Path.Combine(folder.Call<string>("getAbsolutePath"),"pilot1");
                Directory.CreateDirectory(root);
                choice=Path.Combine(root,"choice");
                string saved=File.Exists(choice)?File.ReadAllText(choice):"";
                bool valid=Guid.TryParseExact(saved,"N",out _) && File.GetLastWriteTimeUtc(choice)>DateTime.UtcNow.AddDays(-45);
                foreach(string dir in Directory.GetDirectories(root))
                    if(!valid || Path.GetFileName(dir)!=saved) Directory.Delete(dir,true);
                if(valid) Enable(saved,false);
                else if(saved!="off") Open();
            }
            catch { Fail(); }
        }

        internal void Open()
        {
            bool on=Session!=null;
            heading.text=on?"Study data":"Help test the opening?";
            body.text=on?
                "Recording on this device for up to 45 days. Save a copy only if you want to share it privately with the study team.\n\nStop & erase deletes local records. Delete any copies you saved. Use the code below to request deletion from the team.":
                "Invited adults only. Compare two openings by recording play times, actions, progress, frame rate and error categories with a random code and game version for up to 45 days.\n\nNothing is sent. You choose whether to export a file.";
            note.text=on?"Your deletion code\n"+token:"Both choices give the same game. Change or erase in Study.";
            Caption(left,on?"SAVE A COPY":"NO THANKS");
            Caption(right,on?"STOP & ERASE":"I’M 18+  /  ALLOW");
            left.interactable=right.interactable=true;
            back.gameObject.SetActive(on);
            ui.root.transform.SetAsLastSibling();
            ui.root.SetActive(true);
        }

        void Close() { ui.root.SetActive(false); closed=Time.frameCount; }
        void Enable(string id,bool first)
        {
            token=id;
            expires=new DateTimeOffset(File.GetLastWriteTimeUtc(choice)).AddDays(45).ToUnixTimeMilliseconds();
            journal=new StudyJournal(Path.Combine(root,id));
            Session=new StudySession(id,Application.version,Arm,first,progress,book,journal.Add);
            Application.logMessageReceived+=OnLog;
        }
        void OnLog(string message,string trace,LogType type)
        {
            if(type is LogType.Exception or LogType.Assert or LogType.Error)
                Session?.Error(type==LogType.Exception?"exception":type==LogType.Assert?"assert":"error");
        }
        void Accept()
        {
            try
            {
                string id=Guid.NewGuid().ToString("N");
                File.WriteAllText(choice,id);
                Enable(id,true);
                Close();
            }
            catch { Fail(); }
        }
        void Decline()
        {
            try { File.WriteAllText(choice,"off"); } catch { /* Ask again next launch. */ }
            Close();
        }
        void Withdraw()
        {
            Dispose(true);
            try
            {
                File.Delete(choice);
                File.WriteAllText(choice,"off");
                Open();
                note.text="Recording stopped. Local deletion requested. Your game save is unchanged.";
                back.gameObject.SetActive(true);
            }
            catch { Fail(); }
        }

        internal void Dispose(bool erase=false)
        {
            Application.logMessageReceived-=OnLog;
            if(!erase) Session?.Quit();
            Session=null;
            journal?.Close(erase);
            journal=null;
        }

        internal void Fail()
        {
            Dispose(true);
            Open();
            note.text="Recording unavailable. Recording is off. Contact the study team for help.";
            left.interactable=right.interactable=false;
            back.gameObject.SetActive(true);
        }

        void Export()
        {
            if(Session==null) return;
            left.interactable=false;
            note.text="Preparing a copy…";
            Session.Emit("export_requested");
            journal.Flush(true);
        }

        internal void Visibility(bool? focus=null,bool? pause=null)
        {
            Session?.Visibility(focus,pause);
            if(Session?.Background==true) journal.Flush();
        }

        internal void Update(float width)
        {
            if(ui.root.activeSelf) ui.Resize(width);
            if(journal==null) return;
            if(StudySession.Utc()>=expires)
            {
                bool visible=ui.root.activeSelf;
                Withdraw();
                if(!visible) Close();
                return;
            }
            int dropped=journal.TakeLoss();
            if(dropped>0) Session.Emit("events_dropped","storage",dropped);
            int result=journal.ExportResult;
            if(result==0) return;
            left.interactable=true;
            if(!ui.root.activeSelf || Session.Background) return;
            note.text="Could not prepare a file. Try again.";
            if(result<0) return;
            try
            {
                using var activity=Activity();
                using var intent=new AndroidJavaObject("android.content.Intent");
                using var target=intent.Call<AndroidJavaObject>("setClassName",activity,"org.emberkeep.StudyExport");
                activity.Call("startActivity",intent);
                note.text="Your deletion code\n"+token;
            }
            catch { note.text="File picker unavailable. Your data stays here."; }
        }
    }
}
#endif
