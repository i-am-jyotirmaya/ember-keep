using System;
using Unity.Services.LevelPlay;
using UnityEngine;

namespace Emberkeep
{
    [Serializable]
    internal sealed class AdSettings
    {
        public string mode="",androidAppKey="",rewardedId="",interstitialId="",shortInterstitialId="";
        public bool rewarded=false,automatic=false,shortBreaks=false;
        public int privacyRevision=0;
        public string privacyUrl="",familyInterstitialId="",reviewedChain="";
        public bool releaseVerified=false,privacyVerified=false,sdkVerified=false,contextualVerified=false;
        public bool familyDeliveryPermitted=false,familyInventoryVerified=false,shortInventoryVerified=false;
        public long reviewUntilUtc=0;
        internal bool GameplayTest => mode=="LevelPlayGameplayTest";
        internal bool ValidGameplayTest => GameplayTest && rewarded && automatic && !shortBreaks &&
            !releaseVerified && !privacyVerified && !sdkVerified && !contextualVerified &&
            !familyDeliveryPermitted && !familyInventoryVerified && !shortInventoryVerified &&
            androidAppKey=="2ae262495" && rewardedId=="iue0x9b0mw8z9oiq" && interstitialId=="axazrupzp7ibc5oe";
    }

    internal sealed class AdSession : IDisposable
    {
        readonly AdSettings settings;
        readonly AdPanel panel;
        readonly KeeperStore store;
        readonly SkyProgress progress;
        readonly BreakSchedule schedule=new();
        readonly string prefix;
        readonly bool editorMocks;
        readonly LevelPlayPrivacy privacy=new();
        readonly AdPrivacy.FamilyReview review=AdPrivacy.Review();
        RewardedAdManager rewarded;
        InterstitialAdManager breaks;
        Siege last;
        int round;
        PrivacyChoice choice;
        AdAccess access;
        bool pending=true,started,disposed,subscribed,sessionCounted,shopStarted;
        internal bool Blocking => pending || panel.Blocking;
        internal bool Ready => !Blocking && access!=AdAccess.Off && rewarded?.Ready==true;
        string Key => prefix+"privacy";

        internal AdSession(Hud hud,KeeperStore store,SkyProgress progress)
        {
            this.store=store;
            this.progress=progress;
            var asset=Resources.Load<TextAsset>("Emberkeep/Ads");
            try { settings=asset?JsonUtility.FromJson<AdSettings>(asset.text):null; }
            catch(ArgumentException) { settings=null; }
            settings??=new AdSettings();
            bool local=settings.mode=="LocalTest";
            editorMocks=Application.isEditor && settings.mode=="EditorMock";
            panel=new AdPanel(hud,local);
            prefix=settings.GameplayTest?"emberkeep.gameplaytest.":settings.mode=="LevelPlayTest"?"emberkeep.suite.":local || editorMocks?"emberkeep.testads.":"emberkeep.ads.";
        }

        AdAccess Decide() => AdPrivacy.Decide(choice,settings,AdPrivacy.Now,
            Application.platform==RuntimePlatform.Android,Application.isEditor,
            review?.Matches(settings,AdPrivacy.Now)==true,Debug.isDebugBuild);

        void SelectAge(Audience age)
        {
            if(age==Audience.Adult)
            {
                var prior=PrivacyChoice.Read(PlayerPrefs.GetString(Key,""),settings.privacyRevision,AdPrivacy.Now);
                if(prior?.age==Audience.Adult) { choice=prior; Initialize(); }
                else panel.Consent(null,settings,SaveAdult);
            }
            else Save(age,false,true);
        }

        internal void Settings()
        {
            if(Blocking) return;
            if(choice?.age==Audience.Adult)
                panel.Consent(choice,settings,SaveAdult,()=>Save(Audience.Unknown,false,true));
            else panel.Restricted(access==AdAccess.Family,settings);
        }

        void SaveAdult(bool consent,bool optOut) => Save(Audience.Adult,consent,optOut);

        void Save(Audience age,bool consent,bool optOut)
        {
            choice=PrivacyChoice.Create(age,consent,optOut,settings.privacyRevision,AdPrivacy.Now);
            PlayerPrefs.SetString(Key,JsonUtility.ToJson(choice));
            PlayerPrefs.Save();
            if(subscribed)
            {
                // Discard preloaded creatives and never re-initialize mediation
                // with a different audience inside the same process.
                StopAds();
                try { AdPrivacy.Apply(privacy,AdAccess.Off,choice); }
                catch(Exception) { Debug.LogWarning("Ads stopped after privacy change."); }
                panel.Restart();
                return;
            }
            StopAds();
            Initialize();
        }

        void Initialize()
        {
#if UNITY_ANDROID && DEBUG && !UNITY_EDITOR
            if(settings.mode=="LevelPlayTest")
            {
                if(AdPrivacy.CanTest(choice,settings,AdPrivacy.Now,true,Debug.isDebugBuild))
                    panel.Suite(settings.androidAppKey,StartSuite);
                return;
            }
#endif
            if(!shopStarted)
            {
                shopStarted=true;
                store.Initialize(choice.age==Audience.Adult);
            }
            access=Decide();
            if(access==AdAccess.Off || !settings.rewarded && !settings.automatic) return;
            if(settings.GameplayTest && !panel.Local)
            {
                panel.GameplayTest(preview=>
                {
                    schedule.Preview=preview;
                    if(panel.Local) Initialized(null);
                    else BeginAds();
                });
                return;
            }
            if(panel.Local) Initialized(null);
            else BeginAds();
        }

        void BeginAds()
        {
            if(disposed || subscribed || access==AdAccess.Off || access!=Decide()) return;
            try
            {
                AdPrivacy.Start(privacy,access,choice,()=>
                {
                    subscribed=true;
                    LevelPlay.OnInitSuccess+=Initialized;
                    LevelPlay.OnInitFailed+=Failed;
                    LevelPlay.Init(editorMocks?"editor":settings.androidAppKey);
                });
            }
            catch(Exception) { Failed(null); }
        }

#if UNITY_ANDROID && DEBUG && !UNITY_EDITOR
        bool waitingForSuite;

        void StartSuite(string key)
        {
            if(disposed || subscribed) return;
            try
            {
                AdPrivacy.StartTest(privacy,choice,settings,AdPrivacy.Now,true,Debug.isDebugBuild,key,appKey=>
                {
                    subscribed=waitingForSuite=true;
                    LevelPlay.OnInitSuccess+=SuiteReady;
                    LevelPlay.OnInitFailed+=Failed;
                    panel.SuiteWaiting(()=>waitingForSuite=false);
                    LevelPlay.Init(appKey);
                });
            }
            catch(Exception) { Failed(null); }
        }

        // Never subscribe the normal gameplay ad managers to a test initialization.
        void SuiteReady(LevelPlayConfiguration _)
        {
            if(!waitingForSuite || disposed) return;
            waitingForSuite=false;
            panel.Hide();
            if(!AdPrivacy.CanTest(choice,settings,AdPrivacy.Now,true,Debug.isDebugBuild)) return;
            try { LevelPlay.LaunchTestSuite(); }
            catch(Exception) { panel.SuiteFailed(); }
        }
#endif

        void Failed(LevelPlayInitError error)
        {
            StopAds();
#if UNITY_ANDROID && DEBUG && !UNITY_EDITOR
            if(waitingForSuite && !disposed) { waitingForSuite=false; panel.SuiteFailed(); }
#endif
            Debug.LogWarning("Ads unavailable. Continuing without ads. "+error);
        }

        void Initialized(LevelPlayConfiguration _)
        {
            if(started || disposed || access==AdAccess.Off || access!=Decide()) return;
            started=true;
            if(!sessionCounted)
            {
                sessionCounted=true;
                schedule.Returning=PlayerPrefs.GetInt(prefix+"visited")==1;
                schedule.Impressions=PlayerPrefs.GetInt(prefix+"impressions");
                schedule.Duels=PlayerPrefs.GetInt(prefix+"duels");
                PlayerPrefs.SetInt(prefix+"visited",1);
                PlayerPrefs.Save();
            }
            bool test=panel.Local || editorMocks;
            bool family=access==AdAccess.Family;
            if(!family && settings.rewarded && (test || !string.IsNullOrWhiteSpace(settings.rewardedId)))
                rewarded=new RewardedAdManager(editorMocks?"rewarded":settings.rewardedId,panel,schedule.RewardShown,settings.GameplayTest);
            if(settings.automatic && (family || test || !string.IsNullOrWhiteSpace(settings.interstitialId)))
            {
                store.OffersAds=!family;
                bool brief=!family && settings.shortBreaks && schedule.Short &&
                    (panel.Local || !editorMocks && settings.shortInventoryVerified &&
                     !string.IsNullOrWhiteSpace(settings.shortInterstitialId));
                string id=family?settings.familyInterstitialId:brief?settings.shortInterstitialId:settings.interstitialId;
                breaks=new InterstitialAdManager(editorMocks?"chapter":id,brief,panel,settings.GameplayTest);
            }
        }

        bool AllowBreak => !progress.Paid.removeAds && !store.Busy &&
            (store.OwnershipKnown || (panel.Local || settings.GameplayTest) && !store.CanConnect && string.IsNullOrEmpty(progress.Paid.player));

        internal void Update(float width,Siege duel)
        {
            if(pending)
            {
                pending=false;
                // Do not assume the last adult is still holding a shared device.
                var saved=PrivacyChoice.Read(PlayerPrefs.GetString(Key,""),settings.privacyRevision,AdPrivacy.Now);
                if(saved!=null && saved.age!=Audience.Adult) { choice=saved; Initialize(); }
                else panel.Ask(SelectAge);
            }
            panel.Tick(width);
            if(!started || Blocking) return;
            if(access!=Decide())
            {
                StopAds();
                if(subscribed)
                {
                    try { AdPrivacy.Apply(privacy,AdAccess.Off,null); }
                    catch(Exception) { Debug.LogWarning("Ad session expired and stopped."); }
                }
                return;
            }
            rewarded?.Tick();
            if(duel!=null && (Application.isFocused || Application.isEditor))
            {
                if(last!=duel || round!=duel.Round)
                {
                    last=duel;
                    round=duel.Round;
                    schedule.WatchedThisDuel=false;
                    if(schedule.Duels<4) PlayerPrefs.SetInt(prefix+"duels",++schedule.Duels);
                }
                if(duel.Phase==Phase.Fight) schedule.Seconds+=Mathf.Min(.1f,Time.unscaledDeltaTime);
            }
            if(breaks!=null && !schedule.Shown && (schedule.Returning || schedule.Preview) && AllowBreak) breaks.Tick();
        }

        internal void Watch(Action grant)
        {
            if(Ready && access==Decide()) rewarded.Show(grant);
        }

        internal void ChapterBreak(Action next)
        {
            if(Blocking) return;
            if(breaks==null || !schedule.Eligible || !AllowBreak || access!=Decide()) { next(); return; }
            breaks.Show(()=>
            {
                schedule.BreakShown();
                PlayerPrefs.SetInt(prefix+"impressions",schedule.Impressions);
                PlayerPrefs.Save();
            },next);
        }

        void StopAds()
        {
            access=AdAccess.Off;
            started=false;
            store.OffersAds=false;
            rewarded?.Dispose();
            breaks?.Dispose();
            rewarded=null;
            breaks=null;
        }

        public void Dispose()
        {
            disposed=true;
            if(subscribed)
            {
#if UNITY_ANDROID && DEBUG && !UNITY_EDITOR
                LevelPlay.OnInitSuccess-=SuiteReady;
#endif
                LevelPlay.OnInitSuccess-=Initialized;
                LevelPlay.OnInitFailed-=Failed;
            }
            StopAds();
        }
    }
}
