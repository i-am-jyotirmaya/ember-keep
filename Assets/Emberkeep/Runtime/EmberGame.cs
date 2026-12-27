using System;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace Emberkeep
{
    [RequireComponent(typeof(Camera))]
    public sealed partial class EmberGame : MonoBehaviour
    {
        const string HighScore="emberkeep.best";
        public Lookout scene;
        Inlay ink;
        public Hud hud;
        Fireworks fx;
        public Soundtrack audioBed;
        Siege game;
        AdSession ads;
        bool paying,lateReward;
        Siege payingFor;
        int consumedPointerFrame=-1;

        void RequestRevive(bool watch)
        {
            if(paying || game==null || !game.Recoverable) return;
            var fallen=game;
            int count=fallen.ReviveCount;
            bool Current() => this && page==Page.Result && game==fallen &&
                fallen.ReviveCount==count && fallen.Recoverable;

            void Return(bool rewarded)
            {
                if(!Current() || !fallen.Revive(rewarded)) return;
                if(fallen.Mission.watch) { progress.Watch.defeated=false; progress.Save(); }
                consumedPointerFrame=Time.frameCount;
                Change(Page.Battle);
            }

            if(watch)
            {
                if(!fallen.CanWatch || ads==null) return;
                ads.Watch(()=>
                {
                    if(!Current()) return;
                    if(paying && payingFor==fallen) lateReward=true;
                    else Return(true);
                });
            }
            else if(fallen.CanRevive)
            {
                paying=true;
                payingFor=fallen;
                lateReward=false;
                fallen.Wallet.Pay((int)fallen.RevivePrice,ok=>
                {
                    paying=false;
                    payingFor=null;
                    if(ok || lateReward) Return(!ok);
                    lateReward=false;
                });
            }
        }

        Diamonds wallet;
        ProgressBook book;
        CollectionMenu collection;
        Storybook story;
        CampaignSave save;
        Practice practice;
        KeepHub hub;
        Reminders reminders;
        LandscapeGate landscape;
        GameOpening opening;
#if EMBERKEEP_STUDY && UNITY_ANDROID && !UNITY_EDITOR
        StudyPanel study;
        bool studyInitialized;
        void StudyFrame(double dt,bool moving)
        {
            try { study?.Session?.Frame(dt,page,story.StudyPageIndex,game,campaign,afterPractice==null,practice.Lesson,moving); }
            catch { study?.Dispose(); study=null; }
        }
#endif
        Action afterPractice;
        bool campaign,cursorHidden;
        int startLevel;
        InputAction revive,menuBack;
        bool reviveRequested;
        Page page, previous;
        float clock,moveAxis;
        int best, previousBest;
        bool touch, mouseDeck, stickAim, gamepadHints;
        const int NoPointer=-2; // Mouse is -1. Touches use their slot index.
        int aimPointer=NoPointer;
        bool spaceArmed, southArmed, triggerArmed, padAiming, waitForCenter, cancelledMouse;
        bool HoldingAim => aimPointer!=NoPointer || spaceArmed || southArmed || triggerArmed || padAiming;
        int moveFinger=-1;
        bool TouchUI => touch || Application.isMobilePlatform;

        DisplayOptions display;
        SettingsPanel settings;

        void Awake()
        {
            Application.targetFrameRate=60;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            Screen.autorotateToLandscapeLeft=Screen.autorotateToLandscapeRight=true;
            Screen.autorotateToPortrait=Screen.autorotateToPortraitUpsideDown=false;
            Screen.orientation=ScreenOrientation.AutoRotation;
#endif
            best=PlayerPrefs.GetInt(HighScore);
            previousBest=best;
            revive=new InputAction("Revive",InputActionType.Button,binding:"<Keyboard>/r");
            revive.AddBinding("<Gamepad>/buttonNorth");
            revive.performed+=_=>reviveRequested=page==Page.Result;
            // Android can deliver both edges of the first Back press in one input update.
            menuBack=new InputAction("Menu Back",InputActionType.Button,binding:"<Keyboard>/escape");
            menuBack.AddBinding("<Gamepad>/buttonEast");
            scene.Initialize();
            display=new DisplayOptions(scene);
            ink=hud.effects;
            hud.Bind(Act);
            book=new ProgressBook();
            progress=new SkyProgress(book);
            wallet=progress.Wallet;
            collection=new CollectionMenu(hud,book,scene.keep,()=>Act(Choice.Close),StartLevel,wallet,audioBed.Play);
            story=new Storybook(hud,audioBed.Play);
            save=new CampaignSave(book.Persistent);
            if(save.CanResume && save.Level+(save.InForge?1:0)>book.Cleared) save.Clear();
            store=new KeeperStore(progress);
            progress.Today(DateTime.Now,save.TutorialDone);
            reminders=new Reminders(progress,save);
            atlas=new SkyAtlas(hud,progress,save,SelectStage,ReadBook,()=>Act(Choice.Home),audioBed.Play,store,reminders,book,OpenShopSkin);
            hub=new KeepHub(hud,atlas,Act,tab=>
            {
                if(page==Page.Atlas) atlas.Switch(tab);
                else if(page==Page.Home) OpenAtlas(destination:tab);
                audioBed.Play(Cue.Click);
            },()=>Change(Page.Title));
#if EMBERKEEP_STUDY
            // No ad session, age collection, store initialization or sign in.
            ads=null;
#elif (UNITY_EDITOR || UNITY_ANDROID) && !EMBERKEEP_CHECK
            ads=new AdSession(hud,store,progress,()=>audioBed.Play(Cue.Click));
            atlas.ChapterBreak=ads.ChapterBreak;
#else
            store.Initialize();
#endif
            practice=new Practice(hud,Act);
            report=new BattleReport(hud,FinishReport);
            settings=new SettingsPanel(hud,display,()=>Act(Choice.Close));
            landscape=new LandscapeGate(hud);
            fx=new Fireworks(ink);
            audioBed.Initialize(PlayerPrefs.GetInt(Soundtrack.Muted)==0);
            touch=Application.isMobilePlatform;
            scene.Attract(0);
#if !EMBERKEEP_CHECK
            opening=FindAnyObjectByType<GameOpening>();
#if UNITY_EDITOR
            if(!opening) opening=GameOpening.Preview(hud);
#endif
#endif
#if EMBERKEEP_CHECK
            Application.runInBackground=true;
            best=previousBest=0;
            AudioListener.volume=0;
            audioBed.Enabled=true;
            StartCoroutine(Playtest());
#endif
        }

        void OnEnable()
        {
            revive?.Enable();
            menuBack?.Enable();
        }
        void OnDisable()
        {
            ShowPointer(true);
            display?.StopPulse(true);
            revive?.Disable();
            menuBack?.Disable();
            reviveRequested=false;
        }
        void OnDestroy()
        {
#if EMBERKEEP_STUDY && UNITY_ANDROID && !UNITY_EDITOR
            study?.Dispose();
#endif
            display?.Dispose();
            ads?.Dispose();
            store?.Dispose();
            collection?.Dispose();
            revive?.Dispose();
            menuBack?.Dispose();
            story?.Dispose();
        }

        void ShowPointer(bool visible)
        {
            if(visible!=cursorHidden) return;
            Cursor.visible=visible;
            cursorHidden=!visible;
        }

        void OnApplicationFocus(bool focused)
        {
#if EMBERKEEP_STUDY && UNITY_ANDROID && !UNITY_EDITOR
            study?.Visibility(focus:focused);
#endif
            if(!focused) ShowPointer(true);
            if(!focused && page==Page.Battle) Change(Page.Pause);
        }
        void OnApplicationPause(bool paused)
        {
            if(paused && page==Page.Home) hub.Settle();
            if(paused && page==Page.Battle) Change(Page.Pause);
#if EMBERKEEP_STUDY && UNITY_ANDROID && !UNITY_EDITOR
            study?.Visibility(pause:paused);
#endif
            if(paused) reminders?.Pause();
            else { reminders?.Resume(); atlas?.ResumeSettings(); }
            if(!paused && store is { Testing:false, Available:true }) store.Restore();
        }

        void Change(Page to)
        {
            if(page==Page.Report) report.Close();
            if(page==Page.Settings) settings.Close();
            if(to==Page.Home) pendingRound=null;
            if(page==Page.Atlas) atlas.Close();
            if(page is Page.Upgrade or Page.Result) atlas.ReturnGoals();
            if(to==Page.Checkpoint) reminders.Visited(Destination.Campaign);
            if(to is Page.Result or Page.Upgrade) progress.Today(DateTime.Now,save.TutorialDone);
            if(to is Page.Title or Page.Home) singleDuel=false;
            if(to==Page.Home) hub.Enter(page==Page.Title);
            page=to;
            if(to!=Page.Battle)
            {
                ShowPointer(true);
                display.StopPulse(true);
            }
            aimPointer=NoPointer;
            spaceArmed=southArmed=triggerArmed=padAiming=waitForCenter=cancelledMouse=false;
            mouseDeck=false;
            moveFinger=-1;
        }

        void Record()
        {
            if(game==null || game.Practice || game.Expedition || game.Score<=best) return;
            best=game.Score;
#if !EMBERKEEP_CHECK
            if(!book.Persistent) return;
            PlayerPrefs.SetInt(HighScore,best);
            PlayerPrefs.Save();
#endif
        }

        void DamageFeedback() => display.DamagePulse(gamepadHints?Gamepad.current:null);

        void Signal(Cue sound,Vector2 at)
        {
            var kind=sound==Cue.Flame?game.CastElement:sound==Cue.Damage?game.PlayerStatus.Latest:Element.Plain;
            if(sound==Cue.Launch) fx.Launch(game);
            else fx.Spray(sound,at,kind);
            audioBed.Play(sound);
        }

        bool FirstTime => !save.TutorialSeen && !save.CanResume && book.Cleared==0 && best==0;

        void StartLevel(int level)
        {
            if(level==0 && FirstTime) Train(()=>Launch(0,false));
            else Launch(level,false);
        }

        void NewCampaign()
        {
#if EMBERKEEP_CINDER_FIRST
            if(FirstTime)
            {
                Train(()=>
                {
                    Change(Page.Story);
                    story.OpenIntro(()=>Launch(0,true),false,flashback:true);
                },true);
                return;
            }
#endif
            bool train=FirstTime;
            Change(Page.Story);
            story.OpenIntro(()=>
            {
                if(train) Train(()=>Launch(0,true));
                else Launch(0,true);
            },train);
        }

        Siege EncounterGame(int level,Diamonds purse,Mission? mission=null) => new Siege(scene.ResolveEgg,
            seed:mission?.watch==true?progress.Watch.seed+mission.Value.number:null,
            wallet:purse,level:level,profile:purse==wallet?progress:null,mission:mission)
        {
            Signal=Signal,Damaged=DamageFeedback,Inflict=audioBed.ElementHit,Impact=fx.Impact,PrepareCast=scene.ProjectDragon,
            HurtVoice=audioBed.HurtVoice,HenVoice=audioBed.HenVoice,Discharge=fx.Discharge,ReturnFlight=fx.TrackReturn
        };

        void Train(Action after=null,bool rescue=false)
        {
            campaign=false;
            afterPractice=after;
            practice.Begin(after==null,rescue);
            game=EncounterGame(0,new Diamonds(0));
            game.Practice=true;
            fx.Reset();
            Change(Page.Battle);
        }

        void FinishPractice()
        {
#if EMBERKEEP_STUDY && UNITY_ANDROID && !UNITY_EDITOR
            study?.Session?.FinishLesson(practice.Lesson==Practice.Step.Ready);
#endif
            save.FinishTutorial(practice.Lesson==Practice.Step.Ready,afterPractice==null);
            var next=afterPractice;
            afterPractice=null;
            if(next==null) Act(Choice.Home);
            else next();
        }

        void ResumeCampaign()
        {
            if(!save.CanResume) return;
            reminders.Visited(Destination.Campaign);
            Record();
            var restored=EncounterGame(save.Level,wallet);
            if(!save.Restore(restored,book)) { save.Clear(); Act(Choice.Home); return; }
            campaign=true;
            previousBest=best;
            startLevel=save.Level;
            game=restored;
            fx.Reset();
            Change(save.InForge?Page.Upgrade:Page.Battle);
            audioBed.Play(Cue.Start);
        }

        void Launch(int level,bool withStory)
        {
            if(level<0 || level>book.HighestLevel) return;
            Record();
            previousBest=best;
            singleDuel=false;
            campaign=withStory;
            startLevel=level;
            game=EncounterGame(level,wallet);
            afterPractice=null;
            if(campaign) save.Track(game);
            fx.Reset();
            Change(Page.Battle);
            audioBed.Play(Cue.Start);
        }

        void Chapter(int round,Action after)
        {
            Change(Page.Story);
            story.Open(0,round==0?0:Chronicles.Start(0,round),Chronicles.End(0,round),after);
        }

        void OpenShopSkin(int skin)
        {
            if(page!=Page.Atlas || atlas.DestinationTab!=SkyAtlas.Tab.Shop || atlas.Confirming) return;
            previous=page;
            Change(Page.Collection);
            collection.PreviewSkin(skin,selected=>
            {
                atlas.ShopSlot=selected;
                Act(Choice.Close);
            });
        }

        void Act(Choice action)
        {
            if(action==Choice.None || opening || ads?.Blocking==true) return;
            if(page==Page.Title && action!=Choice.Enter) return;
            if(page==Page.Home && action==Choice.Campaign && !hub.Ready) return;
#if EMBERKEEP_STUDY && UNITY_ANDROID && !UNITY_EDITOR
            if(study?.Blocking==true) return;
            if(action==Choice.Privacy && page==Page.Home) { study?.Open(); return; }
            if(action==Choice.Campaign) study?.Session?.Emit("play_pressed",FirstTime?"new":"continue");
            if(action==Choice.Play && page==Page.Result && !paying) study?.Session?.Retrying();
#endif
            switch(action)
            {
                case Choice.Enter:
                    if(page!=Page.Title) return;
                    Change(Page.Home);
                    break;
                case Choice.Privacy:
                    if(page==Page.Home) ads?.Settings();
                    return;
                case Choice.Atlas:
                    OpenAtlas();
                    break;
                case Choice.Campaign:
                    if(!save.CanResume && progress.Cleared>=8) OpenAtlas(progress.Next);
                    else if(!save.CanResume) NewCampaign();
                    else
                    {
                        Change(Page.Checkpoint);
                        story.Checkpoint(save,ResumeCampaign,NewCampaign,()=>Change(Page.Home));
                    }
                    break;
                case Choice.Practice:
                    if(page==Page.Guide && previous==Page.Home) Train();
                    break;
                case Choice.AcknowledgePractice:
                    if(page!=Page.Battle || !game.Practice || practice.Lesson!=Practice.Step.Dialogue) return;
                    practice.Acknowledge();
                    break;
                case Choice.FinishPractice:
                    if(page!=Page.Battle || !game.Practice || !practice.CanFinishManually) return;
                    FinishPractice();
                    break;
                case Choice.Story:
                    OpenAtlas(library:true);
                    break;
                case Choice.Play:
                    // An already revived duel must ignore stale result clicks.
                    if(paying || page is not (Page.Home or Page.Result)) return;
                    if(JourneyResult()) return;
                    if(page==Page.Result && campaign && save.CanResume && game.Phase==Phase.Defeat)
                    { ResumeCampaign(); return; }
                    // A retry starts right at the selected encounter.
                    Launch(page==Page.Result && game.Phase==Phase.Defeat?startLevel:0,campaign && page==Page.Result);
                    return;
                case Choice.Collection:
                    if(page!=Page.Home && page!=Page.Pause) return;
                    previous=page;
                    Change(Page.Collection);
                    break;
                case Choice.WatchAd:
                case Choice.Revive:
                    if(page==Page.Result) RequestRevive(action==Choice.WatchAd);
                    return;
                case Choice.Home:
                    if(page==Page.Result && game.Escorting)
                    {
                        OpenAtlas(SkyRoute.BeforeEscort(game.Mission.region),escort:true);
                        break;
                    }
                    if(game!=null && game.Mission.watch && game.Phase==Phase.Defeat) progress.EndWatch();
                    Record();
                    afterPractice=null;
                    game=null;
                    fx.Reset();
                    Change(Page.Home);
                    break;
                case Choice.Settings:
                    if(page is not (Page.Home or Page.Pause)) return;
                    previous=page;
                    Change(Page.Settings);
                    settings.Open();
                    break;
                case Choice.Guide:
                case Choice.Controls:
                    previous=page;
                    Change(action==Choice.Controls?Page.Controls:Page.Guide);
                    break;
                case Choice.KeysAD:
                case Choice.KeysJL:
                case Choice.PadsLeft:
                case Choice.PadsRight:
                case Choice.StandardSticks:
                case Choice.SwapSticks:
                case Choice.ResetControls:
                    if(page!=Page.Controls) return;
                    hud.Menu.Apply(action);
                    break;
                case Choice.Close:
                    Change(previous);
                    if(page==Page.Atlas) atlas.ReturnToSelection();
                    break;
                case Choice.Pause: Change(Page.Pause); break;
                case Choice.Resume: Change(Page.Battle); break;
                case Choice.First:
                case Choice.Second:
                    if(page!=Page.Upgrade || game.Phase!=Phase.Forge) return;
                    game.Upgrade(action==Choice.First);
                    if(campaign) save.Track(game);
                    fx.Reset();
                    void ContinueCampaign()
                    {
                        if(progress.OfferEscort(game.Round-1)) OpenAtlas(game.Round-1,escort:true);
                        else Chapter(game.Round,()=>Change(Page.Battle));
                    }
                    if(!campaign) Change(Page.Battle);
                    else if(ads==null) ContinueCampaign();
                    else ads.ChapterBreak(ContinueCampaign);
                    break;
                case Choice.Sound:
                    audioBed.Enabled=!audioBed.Enabled;
                    PlayerPrefs.SetInt(Soundtrack.Muted,audioBed.Enabled?0:1);
                    PlayerPrefs.Save();
                    break;
            }
            audioBed.Play(Cue.Click);
        }

        void CancelAim(ref Orders order)
        {
            cancelledMouse=aimPointer==-1 || spaceArmed;
            waitForCenter=padAiming;
            aimPointer=NoPointer;
            spaceArmed=southArmed=triggerArmed=padAiming=false;
            game.CancelAim();
            order.aimPoint=order.aimStick=null;
            order.firing=false;
        }

        void Pointer(ref Orders order,int id,Vector2 p,bool down,bool held,bool cancelled=false)
        {
            // A short tap can press and release in one frame. If the UI ran
            // first, a revive or replay click belongs to the previous screen.
            if(page!=Page.Battle || consumedPointerFrame==Time.frameCount) return;
            var viewport=scene.lens.ScreenToViewportPoint(p);
            var point=new Vector2(viewport.x,900*(1-viewport.y));
            bool sky=viewport.x>=0 && viewport.x<=1 && point.y>=0 && point.y<690;
            bool lesson=game.Practice && practice.Over(p);
            if(down)
            {
                // A new touch can reuse a slot before we see the old release.
                if(aimPointer==id) aimPointer=NoPointer;
                if(moveFinger==id) moveFinger=-1;
                if(id<0) mouseDeck=cancelledMouse=false;
                if(id>=0 && hud.CancelAt(p))
                {
                    CancelAim(ref order);
                    return;
                }
                if(lesson) return;
            }
            if(id<0 && !TouchUI && !stickAim && !mouseDeck && !cancelledMouse && aimPointer==NoPointer && sky && !lesson)
                order.aimPoint=point;
            int direction=id>=0?hud.MoveAt(point,scene.Width):0;
            if(down)
            {
                var hit=hud.At(p);
                if(hit==Choice.Reflect) order.guard=true;
                if(hit!=Choice.None) return;
                if(TouchUI && !game.Escorting && hud.PickupAt(point,scene.Width))
                {
                    order.pickup=true;
                    return;
                }
                if(direction!=0)
                {
                    if(moveFinger<0 && !HoldingAim) moveFinger=id;
                }
                else if(sky && aimPointer==NoPointer && moveFinger<0 && !order.Moving)
                    aimPointer=id;
                else if(id<0 && point.y>=690)
                    mouseDeck=true;
            }
            // A drag owns the shot until release. Crossing the deck, the
            // arrows or another control holds the last valid target.
            if(aimPointer==id)
            {
                if(cancelled || !held && id>=0 && hud.CancelAt(p))
                {
                    CancelAim(ref order);
                    return;
                }
                order.axis=0;
                order.destination=null;
                if(sky && !lesson && direction==0 && hud.At(p)==Choice.None &&
                    (!TouchUI || game.Escorting || !hud.PickupAt(point,scene.Width)) && !hud.CancelAt(p))
                    order.aimPoint=point;
                order.aimStick=null;
                if(!held)
                {
                    aimPointer=NoPointer;
                    order.firing=true;
                }
                return;
            }
            if(id>=0 && moveFinger==id)
            {
                if(!held || cancelled) moveFinger=-1;
                else if(direction!=0) order.axis=direction;
                return;
            }
            if(id>=0 || !mouseDeck) return;
            if(!held)
            {
                mouseDeck=false;
                return;
            }
            order.destination=point.x+game.Scroll;
        }

        bool Released(UnityEngine.InputSystem.Controls.ButtonControl button,ref bool armed)
        {
            if(button.wasPressedThisFrame) armed=page==Page.Battle;
            bool fire=armed && button.wasReleasedThisFrame;
            if(!button.isPressed) armed=false;
            return fire;
        }

        Orders InputFrame()
        {
            var keys=Keyboard.current;
            if(Debug.isDebugBuild && page==Page.Battle && keys!=null &&
                (keys.leftCtrlKey.isPressed || keys.rightCtrlKey.isPressed) &&
                (keys.leftShiftKey.isPressed || keys.rightShiftKey.isPressed) &&
                keys.nKey.wasPressedThisFrame && game.SkipFight())
                return default;
            var pad=Gamepad.current;
            var mouse=Mouse.current;
            var screen=Touchscreen.current;
            if(pad==null || keys?.anyKey.wasPressedThisFrame==true ||
                mouse?.leftButton.wasPressedThisFrame==true || mouse?.rightButton.wasPressedThisFrame==true ||
                mouse?.delta.ReadValue().sqrMagnitude>1 || screen?.primaryTouch.press.isPressed==true)
                gamepadHints=false;
            else if(pad.buttonSouth.wasPressedThisFrame || pad.buttonNorth.wasPressedThisFrame ||
                pad.buttonEast.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame ||
                pad.startButton.wasPressedThisFrame || pad.selectButton.wasPressedThisFrame ||
                pad.rightTrigger.wasPressedThisFrame || pad.leftShoulder.wasPressedThisFrame ||
                pad.leftStick.ReadValue().sqrMagnitude>.04f || pad.rightStick.ReadValue().sqrMagnitude>.04f ||
                pad.dpad.ReadValue().sqrMagnitude>.04f) gamepadHints=true;
            if(page is Page.Home or Page.Atlas)
            {
                hub.Navigate(page==Page.Atlas,keys,pad,menuBack.WasPressedThisFrame());
                return default;
            }
            if(page is Page.Story or Page.Checkpoint)
            {
                story.Navigate(keys,pad);
                return default;
            }
            if(page==Page.Collection)
            {
                collection.Navigate(keys,pad);
                return default;
            }
            if(page==Page.Settings)
            {
                settings.Navigate(keys,pad,menuBack.WasPressedThisFrame());
                return default;
            }
            if(page==Page.Report)
            {
                if(keys?.enterKey.wasPressedThisFrame==true || keys?.spaceKey.wasPressedThisFrame==true ||
                    pad?.buttonSouth.wasPressedThisFrame==true || menuBack.WasPressedThisFrame()) FinishReport(false);
                else if(keys?.rKey.wasPressedThisFrame==true || pad?.buttonWest.wasPressedThisFrame==true)
                    FinishReport(true);
                reviveRequested=false;
                return default;
            }
            if(page==Page.Controls)
            {
                Act(hud.Menu.Navigate(keys,pad));
                return default;
            }
            var action=Choice.None;
            var order=new Orders();
            bool enter=false,back=false,second=false;
            if(pad==null) padAiming=triggerArmed=southArmed=waitForCenter=false;
            bool wasAiming=HoldingAim;
            bool cancel=false;
            if(keys!=null)
            {
                enter=keys.enterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame ||
                      keys.digit1Key.wasPressedThisFrame;
                back=keys.escapeKey.wasPressedThisFrame || keys.pKey.wasPressedThisFrame;
                second=keys.digit2Key.wasPressedThisFrame;
                bool alt=hud.Menu.KeysJL;
                if((alt?keys.jKey:keys.aKey).isPressed || keys.leftArrowKey.isPressed) order.axis--;
                if((alt?keys.lKey:keys.dKey).isPressed || keys.rightArrowKey.isPressed) order.axis++;
                order.pickup=(alt?keys.kKey:keys.fKey).wasPressedThisFrame;
                order.firing=Released(keys.spaceKey,ref spaceArmed);
                order.guard=keys.leftShiftKey.wasPressedThisFrame || keys.rightShiftKey.wasPressedThisFrame ||
                    (alt?keys.uKey:keys.eKey).wasPressedThisFrame;
                if(keys.mKey.wasPressedThisFrame) action=Choice.Sound;
                if(keys.hKey.wasPressedThisFrame && page==Page.Pause) action=Choice.Guide;
                if(keys.gKey.wasPressedThisFrame && page==Page.Pause) action=Choice.Settings;
                if(keys.cKey.wasPressedThisFrame && page==Page.Pause) action=Choice.Controls;
                if(keys.bKey.wasPressedThisFrame && page==Page.Pause) action=Choice.Collection;
                if(keys.qKey.wasPressedThisFrame && page is Page.Pause or Page.Result) action=Choice.Home;
            }
            if(pad!=null)
            {
                enter|=pad.buttonSouth.wasPressedThisFrame;
                second|=pad.buttonWest.wasPressedThisFrame;
                back|=pad.startButton.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame;
                bool swap=hud.Menu.SwapSticks;
                var stick=(swap?pad.leftStick:pad.rightStick).ReadValue();
                if(stick.sqrMagnitude<=.04f) waitForCenter=false;
                else if(!waitForCenter && page==Page.Battle && aimPointer==NoPointer)
                {
                    stickAim=padAiming=true;
                    touch=false;
                    order.aimStick=new Vector2(stick.x,-stick.y);
                }
                order.axis=Clamp(order.axis+(swap?pad.rightStick:pad.leftStick).ReadValue().x+pad.dpad.ReadValue().x,-1,1);
                order.pickup|=pad.buttonNorth.wasPressedThisFrame;
                order.firing|=Released(pad.buttonSouth,ref southArmed);
                order.firing|=Released(pad.rightTrigger,ref triggerArmed);
                order.guard|=pad.leftShoulder.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame;
                if(second && page is Page.Pause or Page.Result) action=Choice.Home;
                if(pad.buttonNorth.wasPressedThisFrame && page==Page.Pause) action=Choice.Guide;
                if(pad.leftShoulder.wasPressedThisFrame && page==Page.Pause) action=Choice.Settings;
                if(pad.selectButton.wasPressedThisFrame && page==Page.Pause) action=Choice.Controls;
                if(pad.rightShoulder.wasPressedThisFrame && page==Page.Pause) action=Choice.Collection;
            }
            if(mouse!=null && !Application.isMobilePlatform && (screen==null || !screen.primaryTouch.press.isPressed))
            {
                if(mouse.leftButton.wasPressedThisFrame || mouse.delta.ReadValue().sqrMagnitude>1)
                    touch=stickAim=false;
                if(!mouse.leftButton.isPressed && mouse.delta.ReadValue().sqrMagnitude>1) cancelledMouse=false;
                Pointer(ref order,-1,mouse.position.ReadValue(),mouse.leftButton.wasPressedThisFrame,mouse.leftButton.isPressed,
                    !mouse.leftButton.isPressed && !mouse.leftButton.wasReleasedThisFrame);
                if(mouse.rightButton.wasPressedThisFrame)
                {
                    if(wasAiming || HoldingAim || order.firing) cancel=true;
                    else order.guard=true;
                }
            }
            if(screen!=null)
            {
                for(int i=0;i<screen.touches.Count;i++)
                {
                    var point=screen.touches[i];
                    var phase=point.phase.ReadValue();
                    bool held=point.press.isPressed;
                    bool down=point.press.wasPressedThisFrame || phase==UnityEngine.InputSystem.TouchPhase.Began;
                    if(!held && !down && i!=moveFinger && i!=aimPointer) continue;
                    touch=true;
                    Pointer(ref order,i,point.position.ReadValue(),down,held,
                        !held && phase!=UnityEngine.InputSystem.TouchPhase.Ended);
                }
            }
            if(page==Page.Battle)
            {
                if((wasAiming || HoldingAim) && pad?.buttonEast.wasPressedThisFrame==true)
                {
                    back=false;
                    cancel=true;
                }
                if(cancel) CancelAim(ref order);
                // A hover preview is never a lock. Include the release frame
                // so movement cannot win the very frame the egg is fired.
                if(wasAiming || HoldingAim)
                {
                    order.axis=0;
                    order.destination=null;
                }
                if(order.firing && padAiming)
                {
                    padAiming=false;
                    waitForCenter=true;
                }
            }
            if(back) action=page switch
            {
                Page.Battle=>Choice.Pause,Page.Pause=>Choice.Resume,Page.Guide=>Choice.Close,
                Page.Result=>Choice.Home,_=>Choice.None
            };
            if(page==Page.Guide && previous==Page.Home &&
                (keys?.tKey.wasPressedThisFrame==true || pad?.buttonWest.wasPressedThisFrame==true))
                action=Choice.Practice;
            if(page==Page.Battle && game.Practice)
            {
                if(enter && practice.Lesson==Practice.Step.Dialogue) action=Choice.AcknowledgePractice;
                else if(practice.CanFinishManually &&
                    (keys?.tabKey.wasPressedThisFrame==true || pad?.selectButton.wasPressedThisFrame==true ||
                    enter && practice.Lesson==Practice.Step.Ready)) action=Choice.FinishPractice;
            }
            if(page==Page.Upgrade && second) action=Choice.Second;
            if(enter) action=page switch
            {
                Page.Title=>Choice.Enter,Page.Result=>Choice.Play,Page.Pause=>Choice.Resume,Page.Guide=>Choice.Close,
                Page.Upgrade=>Choice.First,_=>action
            };
            if(reviveRequested && page==Page.Result && action==Choice.None) action=Choice.Revive;
            reviveRequested=false;
            if(action!=Choice.None) order=default;
            Act(action);
            return order;
        }

        void Update()
        {
#if !EMBERKEEP_CHECK
            display.StopPulse();
            scene.Resize();
            if(opening) return;
            if(landscape.Blocked(scene.Width))
            {
                if(page==Page.Battle) Change(Page.Pause);
                ShowPointer(true);
                audioBed.Mix(Page.Pause,Time.unscaledDeltaTime);
                return;
            }
#if EMBERKEEP_STUDY && UNITY_ANDROID && !UNITY_EDITOR
            if(!studyInitialized)
            {
                studyInitialized=true;
                try { study=new StudyPanel(hud,progress,book); } catch { study=null; }
            }
            study?.Update(scene.Width);
            if(study?.Blocking==true) return;
#endif
            if(ads!=null)
            {
                ads.Update(scene.Width,page==Page.Battle && !game.Practice?game:null);
                if(ads.Blocking) { reviveRequested=false; return; }
            }
            reminders.Poll();
            // Defer navigation until it won't interrupt a fight, upgrade or story.
            if(page==Page.Home && hub.Ready || page==Page.Atlas && !atlas.Confirming)
            {
                var target=reminders.TakeTap();
                if(target!=Destination.None)
                {
                    if(target==Destination.Campaign) Act(Choice.Campaign);
                    else if(target==Destination.Festival) Act(Choice.Home);
                    else
                    {
                        OpenAtlas(target==Destination.Stage?progress.Next:-1,night:target==Destination.Watch,
                            destination:target==Destination.Daily?SkyAtlas.Tab.Daily:null);
                    }
                    return;
                }
            }
            var orders=InputFrame();
#if EMBERKEEP_STUDY && UNITY_ANDROID && !UNITY_EDITOR
            StudyFrame(0,orders.Moving);
#endif
            Advance(Min(.08f,Time.unscaledDeltaTime),orders);
#if EMBERKEEP_STUDY && UNITY_ANDROID && !UNITY_EDITOR
            StudyFrame(Time.unscaledDeltaTime,orders.Moving);
#endif
#endif
        }

        void Advance(float dt,Orders orders)
        {
            moveAxis=orders.axis;
            if(page is Page.Story or Page.Checkpoint or Page.Atlas) { audioBed.Mix(page,dt,game,story.Region,story.PageIndex); return; }
            if(page!=Page.Pause && (page is not (Page.Guide or Page.Controls or Page.Collection or Page.Settings) || previous==Page.Home))
            {
                clock+=dt;
                fx.Tick(dt,game);
            }
            if(game==null) scene.Attract(clock,page==Page.Title?0:hub.Reveal);
            else
            {
                // Prime the muzzle and the head before the first shot and
                // recompute the anchor positions after every simulation step.
                if(game.Time==0 || game.Width!=scene.Width || page!=Page.Battle) scene.Show(game);
                if(page==Page.Battle)
                {
                    bool tick=!game.Practice || practice.Prepare(game,ref orders,dt);
                    scene.Aim(game,orders);
                    // Substep collisions on slow displays, keeping buttons edge-triggered.
                    int steps=Max(1,CeilToInt(dt*100));
                    for(int i=0;tick && i<steps;i++)
                    {
                        game.Step(dt/steps,orders);
                        orders.guard=orders.firing=orders.pickup=false;
                    }
                    scene.Show(game);
                    if(game.Practice)
                    {
                        if(practice.AutoFinish) FinishPractice();
                        audioBed.Mix(page,dt);
                        return;
                    }
                    if(!game.Expedition) book.Observe(game);
                    if(!game.Claimed && game.Phase==Phase.Falling)
                        lastLoot=progress.Reward(game);
                    if(campaign && game.Phase==Phase.Falling && save.CanResume && !save.InForge)
                        save.Track(game);
                    if(game.Phase is Phase.Victory or Phase.Defeat or Phase.Forge)
                    {
                        Record();
                        if(game.Mission.watch && game.Phase==Phase.Defeat)
                        {
                            progress.Watch.defeated=true;
                            progress.Save();
                        }
                        if(campaign && game.Phase==Phase.Forge) save.Track(game);
                        if(game.Phase==Phase.Defeat) Change(Page.Result);
                        else
                        {
                            Change(Page.Report);
                            report.Show(game,progress,lastLoot);
                        }
                    }
                }
            }
            audioBed.Mix(page is Page.Controls or Page.Collection?Page.Guide:page,dt,game,story.Region,story.PageIndex);
        }

        void PreviewResult()
        {
            audioBed.Play(Cue.Click);
            OpenAtlas(game.Mission.number-1,selectedStage:0);
        }

        void LateUpdate()
        {
            // The OS arrow obscures the exact center of a small reticle.
            // Leave it available over controls and while steering the cart.
            bool aiming=page==Page.Battle && !TouchUI && !stickAim && game.CanAim && game.Aimed;
            bool hide=false;
            if(aiming && Mouse.current!=null && Application.isFocused)
            {
                var mouse=Mouse.current.position.ReadValue();
                var pos=scene.lens.ScreenToViewportPoint(mouse);
                hide=pos.x>=0 && pos.x<=1 && pos.y>1-690/900f && pos.y<=1 && hud.At(mouse)==Choice.None &&
                    !(game.Practice && practice.Over(mouse));
            }
            ShowPointer(!hide);
            // The title carriage extends below the modal, leaving two stray
            // wheels on the deck. The studio has its own independent model.
            bool reading=page is Page.Story or Page.Checkpoint or Page.Atlas;
            bool showCarriage=game!=null || !reading && page!=Page.Collection;
            scene.ShowCarriage(showCarriage);
            scene.ShowFlight(!reading);
            ink.BeginFrame();
            ink.Weather(reading?Occasion.Off:scene.Festival,scene.Width,clock);
            if(!reading)
            {
                fx.Draw(scene.Width,clock,game,page==Page.Battle && (!TouchUI || aimPointer!=NoPointer),scene.Festival);
                if(page is Page.Title or Page.Home) fx.Embers(scene,clock);
                if(page is Page.Battle or Page.Title or Page.Home)
                    fx.Outfit(scene.keep.Outfit,scene.Muzzle,clock,scene.rail.localScale.x,game?.Recoil??0);
            }
            if(page==Page.Report) report.Layout(scene.Width);
            if(page==Page.Settings) settings.Layout(scene.Width);
            hud.ShowCancel(TouchUI && page==Page.Battle && aimPointer>=0,scene.Width);
            if(TouchUI && page==Page.Battle) hud.TouchButtons(scene.Width,moveAxis,game);
            if(page==Page.Battle && (game.Practice || book.Cleared==0 && game.Round==0 && !game.Expedition))
                practice.Highlight(game,ink,scene.Width,clock,TouchUI);
            ink.EndFrame();
            hud.Menu.UseDevice(TouchUI,gamepadHints && !TouchUI);
            hud.Render(page,game,scene.Width,best,audioBed.Enabled,TouchUI,best>previousBest,wallet.Balance,scene.Festival,page==Page.Home?hub.Reveal:0);
            if(page==Page.Upgrade || page==Page.Result && game.Phase==Phase.Victory)
            {
                var panel=page==Page.Result?ScreenPanel.Victory:game.Round==0?ScreenPanel.Forge:ScreenPanel.Arsenal;
                atlas.RoundGoals(hud.panels[(int)panel].transform,game.Mission.number-1,scene.Width);
            }
            if(page is Page.Upgrade or Page.Result)
                atlas.ResultTask(hud,game,scene.Width,PreviewResult);
            if(page==Page.Result && game.Phase==Phase.Defeat) hud.ReviveOptions(game,store,ads?.Ready==true);
            practice.Menu(page==Page.Guide && previous==Page.Home);
            practice.Render(game,scene.Width,TouchUI,gamepadHints && !TouchUI);
            hub.Render(page,scene.Width,progress,save.CanResume,audioBed.Enabled);
            if(page is Page.Story or Page.Checkpoint) story.Render(scene.Width,Time.unscaledDeltaTime);
            collection.Render(page,scene.Width,Time.unscaledDeltaTime,TouchUI,previous==Page.Pause);
        }
    }
}
