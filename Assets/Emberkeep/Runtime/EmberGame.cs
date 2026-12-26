using System;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace Emberkeep
{
    [RequireComponent(typeof(Camera))]
    public sealed partial class EmberGame : MonoBehaviour
    {
        const string HighScore="emberkeep.best", Muted="emberkeep.muted";
        public Lookout scene;
        Inlay ink;
        public Hud hud;
        Fireworks fx;
        public Soundtrack audioBed;
        Siege game;
        AdSession ads;
        bool paying,lateReward;
        Siege payingFor;
        int reviveFrame=-1;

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
                reviveFrame=Time.frameCount;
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
        InputAction revive;
        bool reviveRequested;
        Page page, previous;
        float clock,moveAxis;
        int best, previousBest, finger=-1;
        bool touch, mouseDeck, stickAim, gamepadHints;
        int moveFinger=-1;
        int moveDirection;
        bool TouchUI => touch || Application.isMobilePlatform;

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
            scene.Initialize();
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
            atlas=new SkyAtlas(hud,progress,save,SelectStage,ReadBook,()=>Act(Choice.Home),audioBed.Play,store,reminders);
#if EMBERKEEP_STUDY
            // No ad session, age collection, store initialization or sign in.
            ads=null;
#elif (UNITY_EDITOR || UNITY_ANDROID) && !EMBERKEEP_CHECK
            ads=new AdSession(hud,store,progress);
            atlas.ChapterBreak=ads.ChapterBreak;
#else
            store.Initialize();
#endif
            practice=new Practice(hud,Act);
            landscape=new LandscapeGate(hud);
            fx=new Fireworks(ink);
            audioBed.Initialize(PlayerPrefs.GetInt(Muted)==0);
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

        void OnEnable() => revive?.Enable();
        void OnDisable()
        {
            ShowPointer(true);
            revive?.Disable();
            reviveRequested=false;
        }
        void OnDestroy()
        {
#if EMBERKEEP_STUDY && UNITY_ANDROID && !UNITY_EDITOR
            study?.Dispose();
#endif
            ads?.Dispose();
            store?.Dispose();
            collection?.Dispose();
            revive?.Dispose();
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
            if(page==Page.Atlas) atlas.Close();
            if(page is Page.Upgrade or Page.Result) atlas.ReturnGoals();
            if(to==Page.Checkpoint) reminders.Visited(Destination.Campaign);
            if(to is Page.Result or Page.Upgrade) progress.Today(DateTime.Now,save.TutorialDone);
            if(to==Page.Title) singleDuel=false;
            page=to;
            if(to!=Page.Battle) ShowPointer(true);
            finger=-1;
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

        void Signal(Cue sound,Vector2 at)
        {
            var kind=sound==Cue.Flame?game.CastElement:sound==Cue.Damage?game.PlayerStatus.Latest:Element.Plain;
            fx.Spray(sound,at,kind);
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
#if EMBERKEEP_CLOSED_CINDER || (EMBERKEEP_STUDY && !EMBERKEEP_STORY_FIRST)
            // FinishPractice sets TutorialSeen before re-entering here. Show
            // the intact, skippable story once, then launch a fresh scored duel.
            if(FirstTime) { Train(NewCampaign,true); return; }
#endif
            Chapter(0,()=>
            {
                if(FirstTime) Train(()=>Launch(0,true));
                else Launch(0,true);
            });
        }

        Siege EncounterGame(int level,Diamonds purse,Mission? mission=null) => new Siege(scene.ResolveEgg,
            seed:mission?.watch==true?progress.Watch.seed+mission.Value.number:null,
            wallet:purse,level:level,profile:purse==wallet?progress:null,mission:mission)
        {
            Signal=Signal,Inflict=audioBed.ElementHit,Impact=fx.Impact,PrepareCast=scene.ProjectDragon,
            HurtVoice=audioBed.HurtVoice,HenVoice=audioBed.HenVoice,Discharge=fx.Discharge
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

        void Act(Choice action)
        {
            if(action==Choice.None || opening || ads?.Blocking==true) return;
#if EMBERKEEP_STUDY && UNITY_ANDROID && !UNITY_EDITOR
            if(study?.Blocking==true) return;
            if(action==Choice.Privacy && page==Page.Title) { study?.Open(); return; }
            if(action==Choice.Campaign) study?.Session?.Emit("play_pressed",FirstTime?"new":"continue");
            if(action==Choice.Play && page==Page.Result && !paying) study?.Session?.Retrying();
#endif
            switch(action)
            {
                case Choice.Privacy:
                    if(page==Page.Title) ads?.Settings();
                    return;
                case Choice.Atlas:
                    OpenAtlas();
                    break;
                case Choice.Campaign:
                    if(!save.CanResume && progress.Cleared>=8) OpenAtlas();
                    else if(!save.CanResume) NewCampaign();
                    else
                    {
                        Change(Page.Checkpoint);
                        story.Checkpoint(save,ResumeCampaign,NewCampaign,()=>Change(Page.Title));
                    }
                    break;
                case Choice.Practice:
                    if(page==Page.Guide && previous==Page.Title) Train();
                    break;
                case Choice.FinishPractice:
                    if(page!=Page.Battle || !game.Practice) return;
#if EMBERKEEP_STUDY && UNITY_ANDROID && !UNITY_EDITOR
                    study?.Session?.FinishLesson(practice.Lesson==Practice.Step.Ready);
#endif
                    save.FinishTutorial(practice.Lesson==Practice.Step.Ready,afterPractice==null);
                    var next=afterPractice;
                    afterPractice=null;
                    if(next==null) Act(Choice.Home);
                    else next();
                    break;
                case Choice.Story:
                    OpenAtlas(library:true);
                    break;
                case Choice.Play:
                    // An already revived duel must ignore stale result clicks.
                    if(paying || page is not (Page.Title or Page.Result)) return;
                    if(JourneyResult()) return;
                    if(page==Page.Result && campaign && save.CanResume && game.Phase==Phase.Defeat)
                    { ResumeCampaign(); return; }
                    // A retry starts right at the selected encounter.
                    Launch(page==Page.Result && game.Phase==Phase.Defeat?startLevel:0,campaign && page==Page.Result);
                    return;
                case Choice.Collection:
                    if(page!=Page.Title && page!=Page.Pause) return;
                    previous=page;
                    Change(Page.Collection);
                    break;
                case Choice.WatchAd:
                case Choice.Revive:
                    if(page==Page.Result) RequestRevive(action==Choice.WatchAd);
                    return;
                case Choice.Home:
                    if(game!=null && game.Mission.watch && game.Phase==Phase.Defeat) progress.EndWatch();
                    Record();
                    afterPractice=null;
                    game=null;
                    fx.Reset();
                    Change(Page.Title);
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
                case Choice.Close: Change(previous); break;
                case Choice.Pause: Change(Page.Pause); break;
                case Choice.Resume: Change(Page.Battle); break;
                case Choice.First:
                case Choice.Second:
                    if(page!=Page.Upgrade || game.Phase!=Phase.Forge) return;
                    game.Upgrade(action==Choice.First);
                    if(campaign) save.Track(game);
                    fx.Reset();
                    // The original campaign advances from the forge without opening the atlas.
                    void ContinueCampaign() => Chapter(game.Round,()=>Change(Page.Battle));
                    if(!campaign) Change(Page.Battle);
                    else if(ads==null) ContinueCampaign();
                    else ads.ChapterBreak(ContinueCampaign);
                    break;
                case Choice.Sound:
                    audioBed.Enabled=!audioBed.Enabled;
                    PlayerPrefs.SetInt(Muted,audioBed.Enabled?0:1);
                    PlayerPrefs.Save();
                    break;
            }
            audioBed.Play(Cue.Click);
        }

        void Pointer(ref Orders order,int id,Vector2 p,bool down,bool held)
        {
            // A short tap can press and release in one frame. If the UI ran
            // first, its revive click still belongs to the result screen.
            if(page!=Page.Battle || reviveFrame==Time.frameCount) return;
            var viewport=scene.lens.ScreenToViewportPoint(p);
            var point=new Vector2(viewport.x,900*(1-viewport.y));
            if(game.Practice && practice.Over(p) && (down || id<0 && !mouseDeck)) return;
            if(id<0 && !TouchUI && !stickAim && point.y<690) order.aimPoint=point;
            if(down)
            {
                var hit=hud.At(p);
                if(hit==Choice.Reflect) order.guard=true;
                if(hit!=Choice.None) return;
                if(TouchUI && hud.PickupAt(point,scene.Width))
                {
                    order.pickup=true;
                    return;
                }
                int direction=TouchUI?hud.MoveAt(point,scene.Width):0;
                if(direction!=0 && moveFinger<0)
                {
                    moveFinger=id;
                    moveDirection=direction;
                }
                else if(direction==0 && point.y>=690)
                {
                    if(id<0) mouseDeck=true;
                    else if(finger<0) finger=id;
                }
                else if(direction==0)
                {
                    order.aimPoint=point;
                    order.aimStick=null;
                    order.firing=true;
                }
            }
            if(id>=0 && moveFinger==id)
            {
                if(!held) moveFinger=-1;
                else
                {
                    int over=hud.MoveAt(point,scene.Width);
                    if(over!=0) moveDirection=over;
                    order.axis=moveDirection;
                }
                return;
            }
            if(id<0?!mouseDeck:finger!=id) return;
            if(!held)
            {
                if(id<0) mouseDeck=false;
                else finger=-1;
                return;
            }
            order.destination=point.x+game.Scroll;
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
            if(page==Page.Atlas)
            {
                atlas.Navigate(keys,pad);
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
            if(page==Page.Controls)
            {
                Act(hud.Menu.Navigate(keys,pad));
                return default;
            }
            var action=Choice.None;
            var order=new Orders();
            bool enter=false,back=false,second=false;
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
                order.firing=keys.spaceKey.wasPressedThisFrame;
                order.guard=keys.leftShiftKey.wasPressedThisFrame || keys.rightShiftKey.wasPressedThisFrame ||
                    (alt?keys.uKey:keys.eKey).wasPressedThisFrame;
                if(keys.wKey.wasPressedThisFrame && page==Page.Title) action=Choice.Atlas;
                if(keys.sKey.wasPressedThisFrame && page==Page.Title) action=Choice.Story;
                if(keys.mKey.wasPressedThisFrame) action=Choice.Sound;
                if(keys.hKey.wasPressedThisFrame && page is Page.Pause or Page.Title) action=Choice.Guide;
                if(keys.cKey.wasPressedThisFrame && page is Page.Pause or Page.Title) action=Choice.Controls;
                if(keys.bKey.wasPressedThisFrame && page is Page.Pause or Page.Title) action=Choice.Collection;
                if(keys.qKey.wasPressedThisFrame && page is Page.Pause or Page.Result) action=Choice.Home;
            }
            if(pad!=null)
            {
                enter|=pad.buttonSouth.wasPressedThisFrame;
                second|=pad.buttonWest.wasPressedThisFrame;
                back|=pad.startButton.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame;
                bool swap=hud.Menu.SwapSticks;
                var stick=(swap?pad.leftStick:pad.rightStick).ReadValue();
                if(stick.sqrMagnitude>.04f)
                {
                    stickAim=true;
                    order.aimStick=new Vector2(stick.x,-stick.y);
                }
                order.axis=Clamp(order.axis+(swap?pad.rightStick:pad.leftStick).ReadValue().x+pad.dpad.ReadValue().x,-1,1);
                order.pickup|=pad.buttonNorth.wasPressedThisFrame;
                order.firing|=pad.buttonSouth.wasPressedThisFrame || pad.rightTrigger.wasPressedThisFrame;
                order.guard|=pad.leftShoulder.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame;
                if(second && page is Page.Pause or Page.Result) action=Choice.Home;
                if(pad.buttonNorth.wasPressedThisFrame && page is Page.Title or Page.Pause) action=Choice.Guide;
                if(pad.leftShoulder.wasPressedThisFrame && page==Page.Title) action=Choice.Atlas;
                if(pad.buttonWest.wasPressedThisFrame && page==Page.Title) action=Choice.Story;
                if(pad.selectButton.wasPressedThisFrame && page is Page.Title or Page.Pause) action=Choice.Controls;
                if(pad.rightShoulder.wasPressedThisFrame && page is Page.Title or Page.Pause) action=Choice.Collection;
            }
            if(mouse!=null && !Application.isMobilePlatform && (screen==null || !screen.primaryTouch.press.isPressed))
            {
                if(mouse.leftButton.wasPressedThisFrame || mouse.delta.ReadValue().sqrMagnitude>1)
                    touch=stickAim=false;
                Pointer(ref order,-1,mouse.position.ReadValue(),mouse.leftButton.wasPressedThisFrame,mouse.leftButton.isPressed);
                order.guard|=mouse.rightButton.wasPressedThisFrame;
            }
            if(screen!=null)
            {
                for(int i=0;i<screen.touches.Count;i++)
                {
                    var point=screen.touches[i];
                    if(!point.press.isPressed && !point.press.wasPressedThisFrame && i!=finger && i!=moveFinger) continue;
                    touch=true;
                    Pointer(ref order,i,point.position.ReadValue(),
                        point.press.wasPressedThisFrame,point.press.isPressed);
                }
            }
            if(back) action=page switch
            {
                Page.Battle=>Choice.Pause,Page.Pause=>Choice.Resume,Page.Guide=>Choice.Close,
                Page.Result=>Choice.Home,_=>Choice.None
            };
            if(page==Page.Guide && previous==Page.Title &&
                (keys?.tKey.wasPressedThisFrame==true || pad?.buttonWest.wasPressedThisFrame==true))
                action=Choice.Practice;
            if(page==Page.Battle && game.Practice &&
                (keys?.tabKey.wasPressedThisFrame==true || pad?.selectButton.wasPressedThisFrame==true ||
                enter && practice.Lesson==Practice.Step.Ready)) action=Choice.FinishPractice;
            if(page==Page.Upgrade && second) action=Choice.Second;
            if(enter) action=page switch
            {
                Page.Title=>Choice.Campaign,Page.Result=>Choice.Play,Page.Pause=>Choice.Resume,Page.Guide=>Choice.Close,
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
            if(page is Page.Title or Page.Atlas)
            {
                var target=reminders.TakeTap();
                if(target!=Destination.None)
                {
                    if(target==Destination.Campaign) Act(Choice.Campaign);
                    else if(target==Destination.Festival) Act(Choice.Home);
                    else
                    {
                        OpenAtlas(target==Destination.Stage?progress.Next:-1,night:target==Destination.Watch);
                        if(target==Destination.Daily) atlas.FindFight();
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
            if(page!=Page.Pause && (page is not (Page.Guide or Page.Controls or Page.Collection) || previous==Page.Title))
            {
                clock+=dt;
                fx.Tick(dt);
            }
            if(game==null) scene.Attract(clock);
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
                    if(game.Practice) { audioBed.Mix(page,dt); return; }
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
                        if((game.Expedition || singleDuel) && game.Phase!=Phase.Defeat)
                            StageWon(game.Mission);
                        else if(campaign && game.Phase==Phase.Victory)
                        {
                            if(save.CanResume) save.Clear();
                            Chapter(8,()=>Change(Page.Result));
                        }
                        else Change(game.Phase==Phase.Forge?Page.Upgrade:Page.Result);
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
                fx.Draw(scene.Width,clock,game,page==Page.Battle && !TouchUI,scene.Festival);
                if(page==Page.Title) fx.Embers(scene,clock);
                if(page==Page.Battle || page==Page.Title)
                    fx.Outfit(scene.keep.Outfit,scene.Muzzle,clock,scene.rail.localScale.x,game?.Recoil??0);
            }
            if(TouchUI && page==Page.Battle) hud.TouchButtons(scene.Width,moveAxis,game);
            if(page==Page.Battle && (game.Practice || book.Cleared==0 && game.Round==0 && !game.Expedition))
                practice.Highlight(game,ink,scene.Width,clock,TouchUI);
            ink.EndFrame();
            hud.Menu.UseDevice(TouchUI,gamepadHints && !TouchUI);
            hud.Render(page,game,scene.Width,best,audioBed.Enabled,TouchUI,best>previousBest,wallet.Balance,scene.Festival);
            if(page==Page.Upgrade || page==Page.Result && game.Phase==Phase.Victory)
            {
                var panel=page==Page.Result?ScreenPanel.Victory:game.Round==0?ScreenPanel.Forge:ScreenPanel.Arsenal;
                atlas.RoundGoals(hud.panels[(int)panel].transform,game.Mission.number-1,scene.Width);
            }
            if(page is Page.Upgrade or Page.Result)
                atlas.ResultTask(hud,game,scene.Width,PreviewResult);
            if(page==Page.Result && game.Phase==Phase.Defeat) hud.ReviveOptions(game,store,ads?.Ready==true);
            practice.Menu(save.CanResume,page==Page.Guide && previous==Page.Title);
            practice.Render(game,scene.Width,TouchUI,gamepadHints && !TouchUI);
            if(page==Page.Atlas) atlas.Render(scene.Width);
            else if(reading) story.Render(scene.Width,Time.unscaledDeltaTime);
            collection.Render(page,scene.Width,Time.unscaledDeltaTime,TouchUI,previous==Page.Pause);
        }
    }
}
