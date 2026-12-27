using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static Emberkeep.GildedPanel;
using static Emberkeep.Inlay;

namespace Emberkeep
{
    internal sealed class AdPanel
    {
        readonly GildedPanel ui;
        readonly TMP_Text title,description,timer;
        readonly Button left,right,skip,notice,restrict;
        readonly RawImage symbol;
        readonly Action click;
        Action negative,positive,cancel,details,protect;
        Action<bool> finish;
        float remaining;
        int closedFrame=-1;
        internal bool Local { get; private set; }
        internal bool Blocking => ui.root.activeSelf || Time.frameCount==closedFrame;

        internal AdPanel(Hud hud,bool local,Action click)
        {
            Local=local;
            this.click=click;
            ui=new GildedPanel(hud,"Player choices");
            var dimmer=ui.root.transform.Find("Dimmer").GetComponent<RawImage>();
            dimmer.raycastTarget=true;
            dimmer.color=C(Ink,.94f);
            title=ui.Text("Privacy heading",Gold,true);
            description=ui.Text("Description",White);
            timer=ui.Text("Status",Aqua,true);
            Type(title,0,198,850,80,55);
            Type(description,0,73,880,156,32,true);
            Type(timer,0,-37,890,55,28);
            symbol=ui.Art("Emblem",null);
            Box(symbol,0,292,92,92);
            left=ui.Link("First option",()=>Select(negative));
            right=ui.Link("Second option",()=>Select(positive));
            skip=ui.Link("Continue",()=>Select(cancel));
            notice=ui.Link("PRIVACY NOTICE",()=>Select(details));
            restrict=ui.Link("RESTRICT ADS",()=>Select(protect));
            Fit(left,-219,-113,418,82,31);
            Fit(right,219,-113,418,82,31);
            Fit(skip,0,-213,460,76,29);
            Fit(notice,-193,-300,350,64,24);
            Fit(restrict,193,-300,350,64,24);
        }

        void Select(Action action)
        {
            if(action==null) return;
            click();
            action();
        }

        void Page(string heading,string body,string status,string first,Action a,string second,Action b,
            string bottom,Action c,AdSettings settings=null,Action restricted=null)
        {
            negative=a; positive=b; cancel=c; protect=restricted;
            title.text=heading;
            description.text=body;
            timer.text=status;
            KeeperIcons.Set(symbol,KeeperIcon.Book);
            left.gameObject.SetActive(a!=null);
            right.gameObject.SetActive(b!=null);
            skip.gameObject.SetActive(c!=null);
            Caption(left,first); Caption(right,second); Caption(skip,bottom);
            bool link=Uri.TryCreate(settings?.privacyUrl,UriKind.Absolute,out var url) && url.Scheme=="https";
            details=link?()=>Application.OpenURL(url.AbsoluteUri):null;
            notice.gameObject.SetActive(link);
            restrict.gameObject.SetActive(protect!=null);
            ui.dialog.gameObject.SetActive(true);
            ui.root.transform.SetAsLastSibling();
            ui.root.SetActive(true);
        }

        internal void Ask(Action<Audience> selected)
        {
            void Choose(Audience age) { Hide(); selected(age); }
            Page("AGE GROUP","Which age group are you in?\nYou can play either way.","We save your age group on this device.",
                "UNDER 18",()=>Choose(Audience.Under18),"18 OR OVER",()=>Choose(Audience.Adult),
                "PREFER NOT TO SAY",()=>Choose(Audience.Unknown));
        }

        internal void Consent(PrivacyChoice saved,AdSettings settings,Action<bool,bool> save,Action restricted=null)
        {
            void Done(bool consent,bool optOut) { Hide(); save(consent,optOut); }
            void Limit() { Hide(); restricted(); }
            string test=Local || settings.mode=="EditorMock"?"Test mode. No live ad requests. ":"";
            void Sharing(bool consent)
            {
                string current=saved==null?"You can change this in Privacy.":saved.doNotSell?"Current choice: opted out":"Current choice: allowed";
                Page("SALE OR SHARING",test+"Do you want to opt out of the sale or sharing of personal information for advertising across apps? You can opt out and keep playing.",current,
                    "OPT OUT",()=>Done(consent,true),"ALLOW SHARING",()=>Done(consent,false),
                    "DECLINE BOTH",()=>Done(false,true),settings,restricted==null?null:Limit);
            }
            Page("AD PRIVACY",test+"Allow Unity and its ad partners to use your IP address, device information and ad interactions to personalize and measure ads? Decline for contextual ads only, if available.",
                saved==null?"Change your choices anytime in Privacy.":saved.consent?"Personalization allowed":"Personalization declined",
                "DECLINE",()=>Sharing(false),"ALLOW",()=>Sharing(true),"DECLINE BOTH",()=>Done(false,true),
                settings,restricted==null?null:Limit);
        }

        internal void GameplayTest(Action<bool> start)
        {
            void Confirm(bool preview) { Hide(); start(preview); }
            void Offline() { Local=true; Confirm(true); }
            void Network() => Page("LEVELPLAY TEST",
                "Confirm Unity Ads is the only network, test ads are forced for all devices and Unity has verified test bidding for this build.",
                "Next Win skips the timer. Personalization is off.",
                "NORMAL PACING",()=>Confirm(false),"NEXT WIN",()=>Confirm(true),"PLAY WITHOUT ADS",Hide);
            Page("GAMEPLAY TEST","Offline uses sample ads and skips the chapter timer. Network requires a verified LevelPlay test setup.",
                "Use Offline if test delivery is unconfirmed.",
                "OFFLINE",Offline,"NETWORK",Network,"PLAY WITHOUT ADS",Hide);
        }

        internal void Restricted(bool family,AdSettings settings) =>
            Page("PRIVACY",family?"Only age-appropriate contextual ads are available.":"Ads are off for this player.",
                "Personalization and advertising ID access are off.","",null,"",null,"DONE",Hide,settings);

        internal void Restart() =>
            Page("PRIVACY SAVED","Ads are off for the rest of this session. Your updated settings will apply when you reopen Emberkeep.",
                "No need to restart to continue playing.","",null,"",null,"DONE",Hide);

#if UNITY_ANDROID && DEBUG && !UNITY_EDITOR
        TouchScreenKeyboard suiteKeyboard;
        Action<string> suiteStart;
        string suiteKey;

        internal void Suite(string key,Action<string> start)
        {
            suiteStart=start;
            suiteKey=key?.Trim();
            void Enter() => suiteKeyboard=TouchScreenKeyboard.Open(suiteKey??"",TouchScreenKeyboardType.ASCIICapable,
                false,false,false,false,"LevelPlay Android App Key",16);
            void Launch() { Hide(); start(suiteKey); }
            bool valid=AdPrivacy.TestKey(suiteKey);
            Page("LEVELPLAY TEST","Confirm only Unity Ads bidding is active and test mode is forced on all devices. Select Test in the suite. Never select Live.",
                valid?"Android App Key  "+suiteKey:"Enter the public Android App Key from LevelPlay.",
                "ENTER APP KEY",Enter,"CONFIRM & OPEN",valid?Launch:null,"PLAY WITHOUT ADS",Hide);
        }

        internal void SuiteWaiting(Action stop)
        {
            void Cancel() { stop(); Hide(); }
            Page("LEVELPLAY TEST","Connecting to the integration test suite.","No gameplay ads will load.",
                "",null,"",null,"CANCEL",Cancel);
        }

        internal void SuiteFailed() => Page("TEST UNAVAILABLE","Check your app key, test configuration and connection, then restart the app.",
            "No gameplay ads will load.","",null,"",null,"DONE",Hide);
#endif

        internal void Cover()
        {
            ui.root.transform.SetAsLastSibling();
            ui.root.SetActive(true);
            ui.dialog.gameObject.SetActive(false);
        }

        internal void Test(bool reward,bool shortAd,Action<bool> done)
        {
            finish=done;
            remaining=shortAd?6:reward?5:8;
            Page("TEST AD",reward?"Finish this test ad to revive with three hearts.":shortAd?
                "Short chapter break":"Chapter break","","",null,"",null,
                reward?"CLOSE WITHOUT REVIVE":"SKIP AD",shortAd?null:()=>End(false));
            KeeperIcons.Set(symbol,reward?KeeperIcon.Heart:KeeperIcon.Trophy);
            Countdown();
        }

        void Countdown() => timer.text=$"{Mathf.CeilToInt(remaining)} seconds";
        void End(bool complete)
        {
            var callback=finish;
            finish=null;
            Hide();
            callback?.Invoke(complete);
        }

        internal void Hide()
        {
            negative=positive=cancel=protect=details=null;
            closedFrame=Time.frameCount;
            ui.root.SetActive(false);
        }

        internal void Tick(float width)
        {
            if(!ui.root.activeSelf) return;
            ui.Resize(width);
            if(!ui.dialog.gameObject.activeSelf || Time.frameCount==closedFrame) return;
#if UNITY_ANDROID && DEBUG && !UNITY_EDITOR
            if(suiteKeyboard!=null)
            {
                if(suiteKeyboard.status==TouchScreenKeyboard.Status.Visible) return;
                if(suiteKeyboard.status==TouchScreenKeyboard.Status.Done) Suite(suiteKeyboard.text,suiteStart);
                suiteKeyboard=null;
                return;
            }
#endif
            var k=Keyboard.current;
            var pad=Gamepad.current;
            if(k?.escapeKey.wasPressedThisFrame==true || pad?.buttonEast.wasPressedThisFrame==true) Select(cancel);
            if(finish==null) return;
            if(Application.isFocused || Application.isEditor) remaining-=Time.unscaledDeltaTime;
            if(remaining<=0) End(true);
            else Countdown();
        }
    }
}
