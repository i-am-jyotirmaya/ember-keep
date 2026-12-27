using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using static UnityEngine.Mathf;

namespace Emberkeep
{
    internal enum Page { Title, Guide, Battle, Pause, Upgrade, Result, Controls, Collection, Story, Checkpoint, Atlas, Home, Report, Settings }
    public enum Choice
    {
        None, Play, Guide, Close, Sound, Pause, Resume, Home, First, Second, Reflect, Revive,
        Controls, KeysAD, KeysJL, PadsLeft, PadsRight, StandardSticks, SwapSticks, ResetControls, Collection, Campaign, Story,
        Practice, FinishPractice, Atlas, WatchAd, Privacy, AcknowledgePractice, Enter, Settings
    }
    public enum ScreenPanel { Title, Guide, Battle, Pause, Forge, Arsenal, Victory, Defeat, Controls, Collection, Story }

    [Serializable]
    public struct Control
    {
        public Button button;
        public Choice action;
    }

    [Serializable]
    public struct Summary
    {
        public TMP_Text record, score, stats, best;
    }

    // The Canvas owns the actual layout. Only adaptive group transforms and
    // game data change here. All artwork and static copy live in the prefabs.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    [RequireComponent(typeof(Canvas))]
    public sealed class Hud : MonoBehaviour
    {
        public Camera lens;
        public GameObject[] panels;
        public Control[] controls;
        public RectTransform[] dialogs;
        public RectTransform logoGroup, startGroup, recordGroup;
        public RawImage[] speakers;
        public Texture sound, muted;
        public TMP_Text best;
        [Header("How to play")]
        public GameObject mouseTips, touchTips;
        [Header("Battle")]
        public RectTransform lifeGroup, scoreGroup, bossGroup, shieldGroup;
        public RawImage[] hearts;
        public Color healthy, empty;
        public TMP_Text score, round, dragon, percent, cooldown, guardKey, notice;
        public TMP_Text ammunition;
        public GameObject keyboardHint, touchHint;
        public RawImage healthBar;
        public Color[] healthColors;
        [Header("Round end")]
        public TMP_Text[] bonuses;
        public Summary victory, defeat;
        public Inlay effects;
        internal ControlMenu Menu { get; private set; }

        // Store only the difference from the original landscape design. The
        // same artist adjustments are then added to each responsive layout.
        readonly Dictionary<RectTransform,(Vector2 delta, Vector3 scale)> edits=new();
        Vector2 logoHome;
        RawImage[] halfHearts;
        RectTransform hintPlate;
        Vector2 keyboardHome,touchHome;
        RectTransform basket;
        TMP_Text eggCount,fullNotice;
        RawImage reloadBar;
        RectTransform goals;
        Material pendingStar;
        readonly RawImage[] stars=new RawImage[3];
        readonly TMP_Text[] goalLabels=new TMP_Text[3];
        TMP_Text battleBonus;
        int shownAccuracy=-2;
        static readonly string heartGoal=$"{SkyProgress.StarHearts}+ hearts, no revive";
        int lastEggs=-1;
        float expandSide=1;
        internal const int LowAmmoColor=0xff8a78;
        TMP_Text pickupKey, affinity, enemyEffect, wallet;
        RawImage nextEgg;
        readonly RawImage[] progress=new RawImage[Diamonds.HitsPerGem];
        Button revive,again,retryButton,watchAd,defeatExit;
        TMP_Text defeatTip;
        RawImage reviveCost;
        Vector2 retryOrigin;
        GameObject shieldArt;
        RawImage partnerBar;
        TMP_Text partnerEffect;
        TMP_Text[] arsenal;
        RawImage firstUpgrade,secondUpgrade;
        Vector2 nameHome,percentHome,roundHome;
        float nameSize,percentSize;
        static readonly (KeeperIcon first,KeeperIcon second,string[] labels)[] upgrades={
            (KeeperIcon.Mortar,KeeperIcon.Shield,new[]{"HEAVY SHOT","Every third hit deals double damage","QUICK SHIELD",$"Recharge in {Siege.QuickSeconds} seconds"}),
            (KeeperIcon.Basket,KeeperIcon.Heart,new[]{"EGG CRATE","Start rounds with 3 more eggs","RATIONS","Heal 2 hearts between rounds"}),
            (KeeperIcon.Star,KeeperIcon.Shield,new[]{"ATTUNEMENT","Elemental eggs deal +2 damage","LONG GUARD","Reflect for 0.55 seconds"}),
            (KeeperIcon.Armor,KeeperIcon.Heart,new[]{"IRON SHELL","All eggs deal +1 damage","MENDING","Heal half a heart every 5 hits"}),
            (KeeperIcon.Bundle,KeeperIcon.Shield,new[]{"BACKLASH","Reflections deal 9 damage","SWIFT GUARD",$"Recharge in {Siege.SwiftSeconds} seconds"}),
            (KeeperIcon.Basket,KeeperIcon.Heart,new[]{"FULL BASKET","Start with 12 eggs","SECOND WIND","Start with full health"})
        };
        readonly Texture[] shells=new Texture[(int)Element.Earth+1];

        RawImage Icon(Transform parent,string label,Texture art,float x,float size)
        {
            var obj=new GameObject(label,typeof(RectTransform),typeof(RawImage));
            obj.layer=parent.gameObject.layer;
            var image=obj.GetComponent<RawImage>();
            image.raycastTarget=false;
            image.texture=art;
            var rect=image.rectTransform;
            rect.SetParent(parent,false);
            rect.sizeDelta=Vector2.one*size;
            rect.anchoredPosition=new Vector2(x,0);
            return image;
        }

        void SetUpUpgrades()
        {
            var panel=panels[(int)ScreenPanel.Arsenal];
            var labels=panel.GetComponentsInChildren<TMP_Text>(true);
            arsenal=Array.ConvertAll(upgrades[0].labels,name=>Array.Find(labels,label=>label.text==name));
            foreach(var link in controls)
            {
                if(link.action is not (Choice.First or Choice.Second)) continue;
                var button=link.button;
                var art=Icon(button.transform,"Upgrade",null,-155,68);
                GildedPanel.Type(button.GetComponentInChildren<TMP_Text>(true),30,2,294,53,35);
                bool first=link.action==Choice.First;
                if(button.transform.IsChildOf(panels[(int)ScreenPanel.Forge].transform))
                    KeeperIcons.Set(art,first?KeeperIcon.Mortar:KeeperIcon.Armor);
                else if(first) firstUpgrade=art;
                else secondUpgrade=art;
            }
        }

        void SetUpRevive(Action<Choice> act)
        {
            var panel=panels[(int)ScreenPanel.Defeat].transform;
            var retry=Array.Find(controls,c=>c.action==Choice.Play && c.button.transform.IsChildOf(panel)).button;
            retryButton=retry;
            again=Array.Find(controls,c=>c.action==Choice.Play && c.button.transform.IsChildOf(panels[(int)ScreenPanel.Victory].transform)).button;
            // Clone before binding controls, so a revive can never also retry.
            revive=Instantiate(retry,retry.transform.parent,false);
            revive.name="Revive";
            revive.onClick=new Button.ButtonClickedEvent();
            revive.onClick.AddListener(()=>act(Choice.Revive));
            var rect=(RectTransform)retry.transform;
            retryOrigin=rect.anchoredPosition;
            watchAd=Instantiate(retry,retry.transform.parent,false);
            watchAd.name="Watch ad";
            watchAd.onClick=new Button.ButtonClickedEvent();
            watchAd.onClick.AddListener(()=>act(Choice.WatchAd));
            // Reserve gold for the action that cannot spend currency.
            var secondary=retry.transform.parent.Find("MAIN MENU Button");
            defeatExit=secondary.GetComponent<Button>();
            foreach(var button in new[]{revive,watchAd})
            {
                button.GetComponent<RawImage>().texture=secondary.GetComponent<RawImage>().texture;
                button.GetComponentInChildren<TMP_Text>(true).color=Inlay.C(Inlay.White);
            }
            var other=(RectTransform)revive.transform;
            defeatTip=Instantiate(defeat.best,defeat.best.transform.parent,false);
            defeatTip.name="Last hit";
            GildedPanel.Type(defeat.record,0,163,660,34,26);
            GildedPanel.Type(defeat.score,0,110,664,79,65);
            GildedPanel.Type(defeat.stats,0,54,696,36,24);
            GildedPanel.Type(defeatTip,0,7,670,41,29);
            defeatTip.color=Inlay.C(Inlay.Aqua);
            GildedPanel.Type(revive.GetComponentInChildren<TMP_Text>(true),-32,2,220,59,40);
            GildedPanel.Type(watchAd.GetComponentInChildren<TMP_Text>(true),0,2,298,68,36);
            GildedPanel.Caption(watchAd,"WATCH AD");
            reviveCost=Icon(other,"Cost",null,113,56);
            KeeperIcons.Set(reviveCost,KeeperIcon.Diamond);
        }

        (bool recoverable,bool watch,bool funding,long price,int balance)? lastOffer;

        internal void ReviveOptions(Siege g,KeeperStore store,bool ready)
        {
            bool both=g.CanWatch && ready;
            // LateUpdate polls async funding and ad availability. Avoid formatting
            // identical offer text and touching the layout on every idle frame.
            var state=(g.Recoverable,both,store.Funding,g.RevivePrice,g.Wallet.Balance);
            if(lastOffer==state) return;
            lastOffer=state;
            revive.gameObject.SetActive(g.Recoverable);
            watchAd.gameObject.SetActive(both);
            void Position(Button b,float dx)
            {
                var r=(RectTransform)b.transform;
                r.anchoredPosition=retryOrigin+Vector2.right*dx;
                r.localScale=Vector3.one*(b==retryButton?(both?.72f:.96f):(both?.60f:.80f));
            }
            Position(revive,both?-249:185);
            Position(retryButton,!g.Recoverable || both?0:-154);
            if(both) Position(watchAd,249);
            watchAd.interactable=!store.Funding;
            revive.interactable=g.CanRevive && !store.Funding;
            if(!g.Recoverable) return;
            GildedPanel.Caption(revive,"REVIVE   "+g.RevivePrice);
            string hint=g.CanRevive?"Revive with 3 hearts":$"Need {g.RevivePrice-g.Wallet.Balance} more";
            if(both) hint=g.CanRevive?"Watch or pay for 3 hearts":"Watch for 3 hearts   /   "+hint;
            defeat.best.text=store.Funding?"Checking diamonds...":$"{g.Wallet.Balance} diamonds{Inlay.Divider}{hint}";
        }

        internal void Bind(Action<Choice> act)
        {
            Menu=new ControlMenu(this,act);
            shieldArt=shieldGroup.Find("Shield Button/Icon").gameObject;
            var pause=panels[(int)ScreenPanel.Pause].transform.Find("Dialog");
            var navy=pause.Find("HOW TO PLAY Button").GetComponent<Button>();
            void Link(Transform parent,float x,float y,float w,string label,Choice choice)
            {
                var b=Instantiate(navy,parent,false);
                b.name=label+" Button";
                b.onClick=new Button.ButtonClickedEvent();
                b.onClick.AddListener(()=>act(choice));
                ControlMenu.Place(b,x,y,w,80,26);
                b.GetComponentInChildren<TMP_Text>(true).text=label;
            }
            startGroup.Find("HOW TO PLAY Button").gameObject.SetActive(false);
            panels[(int)ScreenPanel.Title].transform.Find("Sound Button").gameObject.SetActive(false);
            Link(pause,-200,-151,200,"COLLECTION",Choice.Collection);
            Link(pause,4,-151,190,"SETTINGS",Choice.Settings);
            ControlMenu.Place(pause.Find("MAIN MENU Button").GetComponent<Button>(),205,-151,182,80,30);

            SetUpUpgrades();
            nameHome=dragon.rectTransform.anchoredPosition;
            percentHome=percent.rectTransform.anchoredPosition;
            roundHome=round.rectTransform.anchoredPosition;
            nameSize=dragon.fontSize;
            percentSize=percent.fontSize;
            partnerBar=Instantiate(healthBar,bossGroup,false);
            partnerBar.name="Second dragon";
            partnerBar.rectTransform.anchoredPosition=new Vector2(5,-17);
            partnerBar.gameObject.SetActive(false);
            // Overlay the left half of a filled heart on its empty outline.
            halfHearts=new RawImage[hearts.Length];
            for(int i=0;i<hearts.Length;i++)
            {
                var half=halfHearts[i]=Instantiate(hearts[i],hearts[i].transform,false);
                half.name="Half heart";
                half.uvRect=new Rect(0,0,.5f,1);
                half.color=healthy;
                var rt=half.rectTransform;
                rt.anchorMin=Vector2.zero;
                rt.anchorMax=new Vector2(.5f,1);
                rt.offsetMin=rt.offsetMax=Vector2.zero;
                half.enabled=false;
            }
            TMP_Text Badge(Transform parent,string label,float y)
            {
                var plate=Instantiate(ammunition.transform.parent.GetComponentInChildren<RawImage>(true),parent,false);
                plate.name=label;
                plate.rectTransform.anchoredPosition=new Vector2(0,y);
                plate.rectTransform.sizeDelta=new Vector2(168,42);
                var text=Instantiate(ammunition,plate.transform,false);
                text.name="Effect";
                text.fontSize=21;
                text.text="";
                return text;
            }
            affinity=Badge(ammunition.transform.parent,"Player condition",-47);
            enemyEffect=Badge(bossGroup,"Dragon condition",-69);
            partnerEffect=Badge(bossGroup,"Second condition",-69);
            partnerEffect.transform.parent.gameObject.SetActive(false);
            var plate=Instantiate(ammunition.transform.parent.GetComponentInChildren<RawImage>(true),
                keyboardHint.transform.parent,false);
            plate.name="First shot instructions";
            hintPlate=plate.rectTransform;
            keyboardHome=((RectTransform)keyboardHint.transform).anchoredPosition;
            touchHome=((RectTransform)touchHint.transform).anchoredPosition;
            hintPlate.SetSiblingIndex(Min(keyboardHint.transform.GetSiblingIndex(),touchHint.transform.GetSiblingIndex()));
            hintPlate.sizeDelta=new Vector2(510,50);
            shells[0]=Resources.Load<Texture>("Emberkeep/Shell");
            for(int i=1;i<shells.Length;i++)
                shells[i]=Resources.Load<Texture>("Emberkeep/"+(Element)i+" egg");
            eggCount=Badge(panels[(int)ScreenPanel.Battle].transform,"Cart ammunition",0);
            basket=(RectTransform)eggCount.transform.parent;
            basket.GetComponent<RawImage>().raycastTarget=false;
            nextEgg=Icon(basket,"Loaded shell",shells[0],-38,36);
            GildedPanel.Type(eggCount,17,0,78,38,28);
            eggCount.name="Egg count";
            reloadBar=Icon(basket,"Reload",Texture2D.whiteTexture,0,0);
            reloadBar.rectTransform.pivot=new Vector2(0,.5f);
            reloadBar.color=Inlay.C(Inlay.Aqua);
            fullNotice=Instantiate(ammunition,basket,false);
            fullNotice.name="Ammo notice";
            fullNotice.text="EGGS FULL";
            GildedPanel.Type(fullNotice,64,0,134,38,26);
            fullNotice.gameObject.SetActive(false);
            var battle=panels[(int)ScreenPanel.Battle].transform;
            cancelAim=Instantiate(navy,battle,false);
            cancelAim.name="Cancel aim";
            cancelAim.onClick=new Button.ButtonClickedEvent();
            cancelAim.navigation=new Navigation {mode=Navigation.Mode.None};
            GildedPanel.Caption(cancelAim,"CANCEL");
            GildedPanel.Fit(cancelAim,0,0,221,87,32);
            cancelAim.gameObject.SetActive(false);
            pendingStar=new Material(Resources.Load<Shader>("Emberkeep/PendingGoal"));
            destroyCancellationToken.Register(()=>Destroy(pendingStar));
            var goalPlate=Instantiate(plate,battle,false);
            goalPlate.raycastTarget=false;
            goalPlate.name="Star objectives";
            goals=goalPlate.rectTransform;
            goals.anchorMin=goals.anchorMax=goals.pivot=Vector2.up;
            for(int i=0;i<3;i++)
            {
                var star=stars[i]=Icon(goals,"Objective star",null,0,27);
                KeeperIcons.Set(star,KeeperIcon.Star);
                var label=goalLabels[i]=Instantiate(ammunition,goals,false);
                GildedPanel.Type(label,18,0,195,32,21);
                label.alignment=TextAlignmentOptions.Left;
            }
            battleBonus=Instantiate(ammunition,goals,false);
            GildedPanel.Type(battleBonus,0,0,227,32,20);
            battleBonus.color=Inlay.C(Inlay.Aqua);
            var gem=Resources.Load<Texture>("Emberkeep/Diamond");
            TMP_Text Counter(Transform parent)
            {
                var label=Badge(parent,"Diamonds",0);
                var rect=(RectTransform)label.transform.parent;
                rect.sizeDelta=new Vector2(132,46);
                label.rectTransform.anchoredPosition=new Vector2(17,0);
                label.rectTransform.sizeDelta=new Vector2(82,35);
                label.fontSize=26;
                label.color=Inlay.C(Inlay.White);
                Icon(rect,"Diamond",gem,-37,41);
                return label;
            }
            wallet=Counter(scoreGroup);
            for(int i=0;i<progress.Length;i++)
            {
                var pip=progress[i]=Icon(wallet.transform.parent,"Hit "+(i+1),Texture2D.whiteTexture,0,1);
                pip.rectTransform.sizeDelta=new Vector2(23,3.5f);
                pip.rectTransform.anchoredPosition=new Vector2((i-1.5f)*27,-16);
            }
            SetUpRevive(act);
            pickupKey=Instantiate(guardKey,shieldGroup.parent,false);
            pickupKey.name="Pick up";
            pickupKey.text="PICK UP";
            pickupKey.rectTransform.anchorMin=pickupKey.rectTransform.anchorMax=Vector2.up;
            pickupKey.gameObject.SetActive(false);
            var groups=new List<RectTransform>{logoGroup,startGroup,recordGroup,
                lifeGroup,scoreGroup,bossGroup,shieldGroup,(RectTransform)ammunition.transform.parent,
                (RectTransform)keyboardHint.transform,(RectTransform)touchHint.transform};
            groups.AddRange(dialogs);
            foreach(var speaker in speakers) groups.Add((RectTransform)speaker.transform.parent);
            foreach(var t in groups) edits[t]=(t.anchoredPosition,t.localScale);
            ApplyLayout(1600,0,0);
            foreach(var t in groups)
            {
                var original=edits[t];
                edits[t]=(original.delta-t.anchoredPosition,original.scale/t.localScale.x);
            }
            foreach(var link in controls)
            {
                var action=link.action;
                if(action==Choice.Play && link.button.transform.IsChildOf(panels[(int)ScreenPanel.Title].transform))
                    action=Choice.Enter;
                if(action==Choice.Home) GildedPanel.Caption(link.button,"HOME");
                if(action!=Choice.Reflect)
                    link.button.onClick.AddListener(()=>act(action));
            }
        }

        // Button positions and hit areas share the same 900-unit canvas.
        internal (Vector2 left,Vector2 right,float diameter) Pads(float w)
        {
            float d=Min(116,w*.187f);
            float inset=Max(Screen.safeArea.xMin,Screen.width-Screen.safeArea.xMax)*900/Max(1,Screen.height);
            float x=inset+d*.76f;
            if(Menu.PadsRight) x=w-x-1.18f*d;
            float y=w<765?617:659;
            return (new Vector2(x,y),new Vector2(x+1.18f*d,y),d);
        }

        internal int MoveAt(Vector2 point,float w)
        {
            var pad=Pads(w);
            point.x*=w;
            if(Vector2.Distance(point,pad.left)<pad.diameter*.59f) return -1;
            if(Vector2.Distance(point,pad.right)<pad.diameter*.59f) return 1;
            return 0;
        }

        internal (Vector2 center,float diameter) PickupPad(float w)
        {
            float d=Min(103,w*.18f);
            float inset=Max(Screen.safeArea.xMin,Screen.width-Screen.safeArea.xMax)*900/Max(1,Screen.height);
            float side=w<765?Min(.7f,(w-2*inset)/607):Min(1,(w-2*inset)/1165);
            float edge=inset+90*side+d*1.26f;
            return (new Vector2(Menu.PadsRight?edge:w-edge,w<765?604:588),d);
        }

        internal bool PickupAt(Vector2 point,float w)
        {
            var pad=PickupPad(w);
            point.x*=w;
            return Vector2.Distance(point,pad.center)<pad.diameter*.57f;
        }

        Button cancelAim;

        // Like the movement pads, this is hit-tested on press, so a second
        // thumb can cancel without waiting for either finger to lift.
        internal void ShowCancel(bool show,float w)
        {
            if(cancelAim.gameObject.activeSelf!=show) cancelAim.gameObject.SetActive(show);
            if(!show) return;
            var pad=Pads(w);
            ((RectTransform)cancelAim.transform).anchoredPosition=new Vector2((pad.left.x+pad.right.x-w)*.5f,450-pad.left.y+123);
        }

        internal bool CancelAt(Vector2 screen) => cancelAim.isActiveAndEnabled &&
            RectTransformUtility.RectangleContainsScreenPoint((RectTransform)cancelAim.transform,screen,lens);

        internal void TouchButtons(float w,float axis,Siege game)
        {
            if(!game.Escorting)
            {
                var (center,size)=PickupPad(w);
                var bird=game.Nearby;
                bool full=bird is { Live:true } && game.EggsFull;
                bool near=bird!=null && !full;
                Set(pickupKey,full?"FULL":"PICK UP");
                pickupKey.color=Inlay.C(full?Inlay.Gold:Inlay.White);
                effects.Mark(effects.disc,center.x,center.y,size,Inlay.Ink,near?.98f:.8f);
                effects.Mark(effects.ring,center.x,center.y,size,near?Inlay.Aqua:Inlay.Gold);
                effects.Net(center.x,center.y,size*.82f,near?Inlay.Aqua:Inlay.White);
                pickupKey.rectTransform.anchoredPosition=new Vector2(center.x,-center.y-size*.61f);
                pickupKey.rectTransform.localScale=Vector3.one*(size/103);

            }
            var pad=Pads(w);
            void Button(Vector2 center,int side)
            {
                float d=pad.diameter,x=center.x,y=center.y;
                bool pressed=side*axis>0;
                effects.Mark(effects.disc,x,y,d,Inlay.Ink,pressed?.98f:.79f);
                effects.Mark(effects.ring,x,y,d,pressed?Inlay.Aqua:Inlay.Gold);
                for(int i=-1;i<=1;i+=2)
                    effects.Stamp(Texture2D.whiteTexture,x,y+i*d*.09f,d*.29f,d*.078f,
                        pressed?Inlay.Aqua:Inlay.White,1,i*side*45);
            }
            Button(pad.left,-1);
            Button(pad.right,1);
        }

        // Pointer aiming uses the Input System directly. Reserve the real
        // RectTransforms of buttons, including the second-finger shield tap.
        internal Choice At(Vector2 screen)
        {
            foreach(var link in controls)
                if(link.button.isActiveAndEnabled && RectTransformUtility.RectangleContainsScreenPoint(
                    (RectTransform)link.button.transform,screen,lens)) return link.action;
            return Choice.None;
        }

        public void Display(ScreenPanel panel)
        {
            Menu?.Show(panel==ScreenPanel.Controls);
            for(int i=0;i<panels.Length;i++)
            {
                bool show=i==(int)panel;
                if(panels[i].activeSelf!=show) panels[i].SetActive(show);
            }
        }

        // Layout wrappers shift at narrow aspect ratios. Their children keep
        // all authored offsets, so moving a label or button survives Play.
        void ApplyLayout(float w, float edgeX, float edgeY)
        {
            bool tall=w<1020, compact=w<765;
            float u=Min(1,w/830);
            foreach(var dialog in dialogs) dialog.localScale=Vector3.one*u;
            float x=w*(tall?.5f:.277f);
            logoGroup.anchoredPosition=new Vector2(x,tall?-126-Max(0,edgeY-19):-290);
            logoGroup.localScale=Vector3.one*(tall?Min(w*.65f,330):Min(w*.39f,631))/624;
            float s=tall?Min(.83f,w/606):Min(1,w/1360);
            startGroup.anchoredPosition=new Vector2(x,tall?-555:-580);
            startGroup.localScale=recordGroup.localScale=Vector3.one*s;
            recordGroup.anchoredPosition=new Vector2(-147*s-edgeX,58);
            float width=w-2*edgeX;
            float side=compact?Min(.7f,width/607):Min(1,width/1165);
            float bar=compact?Min(.7f,width/495):side;
            float y=(compact?42:62)+edgeY;
            lifeGroup.localScale=scoreGroup.localScale=goals.localScale=Vector3.one*side;
            lifeGroup.anchoredPosition=new Vector2(148*side+edgeX,-y);
            scoreGroup.anchoredPosition=new Vector2(-edgeX,-y);
            bossGroup.localScale=Vector3.one*bar;
            bossGroup.anchoredPosition=new Vector2(0,-edgeY-(compact?109:57));
            float guardOffset=90*side+edgeX;
            shieldGroup.anchoredPosition=new Vector2(mirrored?guardOffset-w:-guardOffset,compact?-604:-588);
            shieldGroup.localScale=Vector3.one*(compact?.76f:1);
            // On narrow displays share a row between the counters. Center
            // the condition in the gap left by their unequal widths.
            // Keep the two attack warnings to the right of Pip's condition
            // on phones. They share the row just below the hen counter.
            var walletPos=compact?new Vector2(-101,-(109+88*bar-y+edgeY)/side):new Vector2(-198,-68);
            ((RectTransform)wallet.transform.parent).anchoredPosition=walletPos;
            effects.GemTarget=new Vector2(w-edgeX+(walletPos.x-37)*side,y-walletPos.y*side);
            ammunition.transform.parent.GetComponent<RectTransform>().anchoredPosition=
                new Vector2(148*side+edgeX,compact?-edgeY-109-88*bar:-y-68*side);
            ammunition.transform.parent.localScale=Vector3.one*side;
            foreach(var hint in new[]{keyboardHint,touchHint})
                hint.transform.localScale=Vector3.one*Min(side,w/587);
            foreach(var icon in speakers)
            {
                var t=(RectTransform)icon.transform.parent;
                t.localScale=Vector3.one*(compact?.7f:1);
                t.anchoredPosition=new Vector2(-edgeX-(compact?49:67),-edgeY-(compact?49:62));
            }
        }

        static void Set(TMP_Text label,string value)
        {
            if(label.text!=value) label.text=value;
        }

        void ShowGoals(Siege g,bool condition)
        {
            bool show=!g.Practice && !g.Mission.watch;
            goals.gameObject.SetActive(show);
            if(!show) return;
            var counter=(RectTransform)ammunition.transform.parent;
            float scale=goals.localScale.x;
            goals.anchoredPosition=counter.anchoredPosition-new Vector2(124,condition?73:30)*scale;
            bool final=g.StarStage;
            var bonus=g.Mission.BonusRule;
            bool extra=!final || bonus!=null;
            float height=extra?158:126;
            goals.sizeDelta=new Vector2(248,height);
            battleBonus.gameObject.SetActive(extra);
            if(extra)
            {
                battleBonus.rectTransform.anchoredPosition=new Vector2(0,final?-48:48);
                Set(battleBonus,bonus??(SkyRoute.Stages(g.Mission.number-1)==2?"STARS ON STAGE 2":"STARS ON STAGE 3"));
            }
            var saved=g.SavedGoals;
            var live=g.CurrentGoals;
            if(g.Escorting)
            {
                shownAccuracy=-2;
                Set(goalLabels[0],"Save 2 hens");
                Set(goalLabels[1],"Save all 3");
                Set(goalLabels[2],$"Interrupts {Min(g.Interrupts,2)} / 2");
            }
            else
            {
                Set(goalLabels[0],g.Bells?$"Play {g.Mission.BellGoal} notes":"Win the battle");
                int accuracy=final?g.RoundAccuracy:-1;
                if(accuracy!=shownAccuracy)
                {
                    shownAccuracy=accuracy;
                    goalLabels[1].text=final?$"Accuracy {accuracy}% / {SkyProgress.StarAccuracy}%":$"{SkyProgress.StarAccuracy}%+ accuracy";
                }
                Set(goalLabels[2],final && g.Revived?"Revive used":heartGoal);
            }
            for(int i=0;i<3;i++)
            {
                float y=32-i*32+(extra?(final?16:-16):0);
                var flag=(StarGoal)(1<<i);
                bool banked=(saved&flag)!=0;
                stars[i].rectTransform.anchoredPosition=new Vector2(-99,y);
                stars[i].material=banked?null:pendingStar;
                stars[i].color=banked?Color.white:Inlay.C(0xc4d4eb);
                var label=goalLabels[i];
                label.rectTransform.anchoredPosition=new Vector2(18,y);
                label.color=Inlay.C(banked?Inlay.Gold:!final || i==0?Inlay.White:
                    (live&flag)!=0?0x83ffd9:i==2 && g.Revived?LowAmmoColor:Inlay.White);
            }
        }

        void ShowBasket(Siege g,float w,bool touch,float lift)
        {
            if(lastEggs!=g.Eggs)
            {
                lastEggs=g.Eggs;
                eggCount.SetText("{0}/{1}",g.Eggs,Siege.Capacity);
                eggCount.color=Inlay.C(g.EggsFull?Inlay.Gold:g.Eggs<=2?LowAmmoColor:Inlay.White);
                nextEgg.color=Inlay.C(0xffffff,g.Eggs==0?.4f:1);
            }
            nextEgg.texture=shells[(int)g.Loaded];
            // Track the projected cart between the incoming attack marker and
            // Pip's ears. Keep the counter inside the two banks of touch pads.
            float s=Lookout.DeckScale(w,g.Size);
            float margin=Max(Screen.safeArea.xMin,Screen.width-Screen.safeArea.xMax)*900/Max(1,Screen.height);
            float low=margin+10,high=w-low;
            if(touch)
            {
                var pads=Pads(w);
                var net=PickupPad(w);
                low=(mirrored?net.center.x+net.diameter*.5f:pads.right.x+pads.diameter*.5f)+10;
                high=(mirrored?pads.left.x-pads.diameter*.5f:net.center.x-net.diameter*.5f)-10;
            }
            // Unfold toward the open side of the cart. Keep the number still
            // and reveal the message only after it has enough room.
            float cart=g.ScreenPlayer*w-23*s;
            float time=g.FullBasketTime;
            bool empty=g.Eggs==0 && g.Phase==Phase.Fight;
            bool blocked=g.BlockedShot!=null;
            bool show=time>0 || empty || blocked;
            if(show && !fullNotice.gameObject.activeSelf) expandSide=cart<(low+high)*.5f?1:-1;
            float open=empty || blocked?1:SmoothStep(0,1,Min(Siege.FullBasketSeconds-time,time)/.16f);
            float shift=expandSide*74*open;
            basket.sizeDelta=new Vector2(132+148*open,46);
            eggCount.rectTransform.anchoredPosition=new Vector2(17-shift,0);
            nextEgg.rectTransform.anchoredPosition=new Vector2(-38-shift,0);
            reloadBar.enabled=g.Reload>0 && !empty && g.Phase==Phase.Fight;
            if(reloadBar.enabled)
            {
                reloadBar.rectTransform.anchoredPosition=new Vector2(-49-shift,-17);
                reloadBar.rectTransform.sizeDelta=new Vector2(98*(1-g.Reload),4);
            }
            fullNotice.gameObject.SetActive(show);
            Set(fullNotice,empty?"NO AMMO":g.BlockedShot??"EGGS FULL");
            fullNotice.rectTransform.anchoredPosition=new Vector2(64*expandSide,0);
            fullNotice.color=empty?Color.Lerp(Inlay.C(0xff554b),Inlay.C(0xffdbc2),.5f+.5f*Cos(g.Time*8)):
                Inlay.C(Inlay.Gold,InverseLerp(.86f,1,open));
            float scale=Min(s,Max(.5f,(high-low)/basket.sizeDelta.x));
            float half=basket.sizeDelta.x*scale*.5f;
            float x=Clamp(cart+shift*scale,low+half,high-half);
            basket.localScale=Vector3.one*scale;
            basket.anchoredPosition=new Vector2(x-w*.5f,241*s-400+lift);
        }

        Color BossColor(Raider d) => d.Kind switch {
            Species.Bramble=>Inlay.C(0x92e76c), Species.Volta=>Inlay.C(0xffcf47),
            _=>healthColors[(int)d.Kind]
        };
        static string Caption(Raider d) => d.Name+"  "+CeilToInt(d.Ratio*100)+"%";

        void ShowEffect(TMP_Text label,Raider d,int side,bool narrow)
        {
            var plate=(RectTransform)label.transform.parent;
            bool show=d.Alive && (d.WindingUp || d.Status.Latest!=Element.Plain);
            plate.gameObject.SetActive(show);
            if(!show) return;
            float scale=narrow?lifeGroup.localScale.x/bossGroup.localScale.x:1;
            plate.anchoredPosition=narrow?new Vector2((108+side*92)*scale,-88-47*scale):
                new Vector2(side*96,-69);
            plate.localScale=Vector3.one*scale;
            label.color=Inlay.C(Elements.Color(d.WindingUp?d.Breath:d.Status.Latest));
            Set(label,d.WindingUp?d.Warning:Elements.Effect(d.Status.Latest));
        }

        int lastGems=-1, lastBest=-1, lastScore=-1, lastEnemy=-1, lastRound=-1;
        float lastLife=-1;
        float width;
        bool mirrored;
        Rect safe;
        ScreenPanel? visible;
        internal void Render(Page page,Siege g,float w,int high,bool audio,bool touch,bool record,int gems,
            Occasion festival=Occasion.Off,float reveal=0)
        {
            ScreenPanel panel=page switch {
                Page.Upgrade=>g.Round==0?ScreenPanel.Forge:ScreenPanel.Arsenal,
                Page.Result=>g.Phase==Phase.Victory?ScreenPanel.Victory:ScreenPanel.Defeat,
                Page.Home=>ScreenPanel.Title,
                Page.Controls=>ScreenPanel.Controls,
                Page.Collection=>ScreenPanel.Collection,
                Page.Story or Page.Checkpoint or Page.Atlas or Page.Report or Page.Settings=>ScreenPanel.Story,
                _=>(ScreenPanel)page
            };
            bool changed=visible!=panel;
            if(changed)
            {
                Display(panel);
                visible=panel;
                lastOffer=null;
                if(page==Page.Battle)
                {
                    // Training points and hit pips are never banked. Leave the
                    // pause button available without displaying a false reward.
                    foreach(Transform item in scoreGroup)
                        if(!item.TryGetComponent<Button>(out _)) item.gameObject.SetActive(!g.Practice);
                }
                lastLife=lastEnemy=lastRound=lastScore=-1;
            }
            if(!Approximately(w,width) || safe!=Screen.safeArea || mirrored!=(touch && Menu.PadsRight))
            {
                width=w;
                safe=Screen.safeArea;
                mirrored=touch && Menu.PadsRight;
                float scale=900f/Max(1,Screen.height);
                float edgeX=Max(Screen.width-safe.xMax,safe.xMin)*scale;
                float edgeY=(Screen.height-safe.yMax)*scale;
                Menu.Resize(w-2*edgeX,900-2*Max(edgeY,safe.yMin*scale));
                ApplyLayout(w,edgeX,edgeY);
                foreach(var edit in edits)
                {
                    var t=edit.Key;
                    t.anchoredPosition+=edit.Value.delta;
                    t.localScale=Vector3.Scale(t.localScale,edit.Value.scale);
                }
                logoHome=logoGroup.anchoredPosition;
            }
            if(panel==ScreenPanel.Title)
            {
                startGroup.gameObject.SetActive(page==Page.Title);
                recordGroup.gameObject.SetActive(page==Page.Title);
                logoGroup.gameObject.SetActive(reveal<1);
                logoGroup.anchoredPosition=logoHome+Vector2.up*(550*reveal+4*Sin(Time.unscaledTime*1.52f));
            }
            foreach(var icon in speakers) icon.texture=audio?sound:muted;
            if(lastGems!=gems)
            {
                wallet.text=gems.ToString();
                lastGems=gems;
            }
            if(high!=lastBest) { best.text=high.ToString("D6"); lastBest=high; }
            if(page==Page.Guide)
            {
                mouseTips.SetActive(!touch);
                touchTips.SetActive(touch);
            }
            if(page==Page.Upgrade && changed)
            {
                bonuses[Min(1,g.Round)].text=$"+{g.Bonus} BONUS{Inlay.Divider}{g.Score:N0} POINTS";
                if(g.Round>0)
                {
                    var choice=upgrades[g.Round-1];
                    for(int i=0;i<arsenal.Length;i++) arsenal[i].text=choice.labels[i];
                    KeeperIcons.Set(firstUpgrade,choice.first);
                    KeeperIcons.Set(secondUpgrade,choice.second);
                }
            }
            if(page==Page.Result && changed)
            {
                var fields=g.Phase==Phase.Victory?victory:defeat;
                GildedPanel.Caption(again,"WORLD MAP");
                fields.record.text=record?"NEW HIGH SCORE":"SCORE";
                fields.score.text=g.Score.ToString("N0");
                fields.stats.text=$"ROUND  {g.Round+1}{Inlay.Divider}{g.RoundAccuracy}% ACCURACY{Inlay.Divider}{g.RoundReturns} REFLECTED";
                string balance=gems+(gems==1?" DIAMOND":" DIAMONDS");
                fields.best.text=$"Best score    {high:N0}{Inlay.Divider}{balance}";
                if(panel==ScreenPanel.Defeat)
                {
                    fields.record.text=record?"NEW HIGH SCORE":"RUN SCORE";
                    defeatTip.text=g.DefeatTip??"";
                    GildedPanel.Caption(retryButton,g.Mission.watch?"END RUN":"FREE RETRY");
                    GildedPanel.Caption(defeatExit,g.Escorting?"CHAPTERS":"HOME");
                    string hint=!g.CanRevive?"4 egg hits earn 1 diamond":
                        touch?"Revive with 3 hearts":$"Revive with 3 hearts  ({Menu.ReviveKey})";
                    fields.best.text=g.Escorting?"Two hens lost. Hit the dragon while it charges.":g.NestLost?"Six hens lost. Draw the attacks away from the flock.":balance+Inlay.Divider+hint;
                    if(g.Escorting) fields.stats.text=$"FLOCK ESCORT{Inlay.Divider}{g.Rescued} SAFE{Inlay.Divider}{g.Interrupts} INTERRUPTED";
                    if(g.Mission.watch) fields.stats.text=$"WAVE {g.Mission.number}{Inlay.Divider}{g.Accuracy}% ACCURACY";
                }
            }
            if(page!=Page.Battle) return;
            if(bossGroup.gameObject.activeSelf==g.Practice) bossGroup.gameObject.SetActive(!g.Practice);
            int towardGem=g.Escorting?0:g.ShotsHit%Diamonds.HitsPerGem;
            for(int i=0;i<progress.Length;i++)
                progress[i].color=Inlay.C(i<towardGem?Inlay.Aqua:0x486082);
            bool pair=g.Dragons.Length==2;
            var one=g.Dragons[0];
            if(lastRound!=g.Round)
            {
                round.text=g.Escorting?"ESCORT":g.Mission.watch?$"W{g.Mission.number}":$"{g.Round+1} / {(g.Expedition?SkyRoute.Count:Encounter.All.Length)}";
                round.rectTransform.anchoredPosition=pair?new Vector2(0,14):roundHome;
                dragon.rectTransform.anchoredPosition=pair?new Vector2(-122,14):nameHome;
                percent.rectTransform.anchoredPosition=pair?new Vector2(122,14):percentHome;
                percent.rectTransform.sizeDelta=new Vector2(pair?185:99,35);
                dragon.enableAutoSizing=true;
                dragon.fontSizeMin=16;
                dragon.fontSizeMax=pair?21:nameSize;
                dragon.textWrappingMode=TextWrappingModes.NoWrap;
                round.enableAutoSizing=true;
                round.fontSizeMin=13;
                round.fontSizeMax=22;
                round.textWrappingMode=TextWrappingModes.NoWrap;
                percent.fontSize=pair?21:percentSize;
                healthBar.color=BossColor(one);
                partnerBar.gameObject.SetActive(pair);
                if(pair) partnerBar.color=BossColor(g.Dragons[1]);
                // Successive encounters can have the same starting health.
                lastEnemy=-1;
                lastRound=g.Round;
            }
            if(lastLife!=g.Health)
            {
                for(int i=0;i<hearts.Length;i++)
                {
                    hearts[i].transform.parent.gameObject.SetActive(i<g.FullLife);
                    hearts[i].color=i+1<=g.Health?healthy:empty;
                    halfHearts[i].enabled=g.Health==i+.5f;
                }
                lastLife=g.Health;
            }
            if(lastEnemy!=g.Enemy)
            {
                dragon.text=pair?Caption(one):g.Mission.Opponent.ToUpperInvariant();
                percent.text=pair?Caption(g.Dragons[1]):CeilToInt(one.Ratio*100)+"%";
                float span=pair?187.5f/385:1;
                healthBar.rectTransform.localScale=new Vector3(span*one.Ratio,1,1);
                if(pair) partnerBar.rectTransform.localScale=new Vector3(span*g.Dragons[1].Ratio,1,1);
                lastEnemy=g.Enemy;
            }
            if(lastScore!=g.Score) { score.text=g.Score.ToString("D6"); lastScore=g.Score; }
            if(g.Escorting || g.Bells)
            {
                int count=g.Escorting?g.Rescued:g.Rung;
                int total=g.Escorting?3:g.Mission.BellGoal;
                Set(dragon,g.Escorting?"HENS SAFE":"NOTES PLAYED");
                Set(percent,$"{count} / {total}");
                healthBar.rectTransform.localScale=new Vector3((float)count/total,1,1);
            }
            pickupKey.gameObject.SetActive(touch && !g.Escorting);
            Set(guardKey,touch?"REFLECT":Menu.GuardKey);
            cooldown.gameObject.SetActive(g.Cooldown>0);
            if(shieldArt.activeSelf!=(g.Cooldown<=0)) shieldArt.SetActive(g.Cooldown<=0);
            if(g.Cooldown>0) Set(cooldown,(Ceil(g.Cooldown*10)/10).ToString("0.0"));
            bool arrival=g.Phase==Phase.Arrival && !g.Practice;
            notice.transform.parent.gameObject.SetActive(arrival);
            if(arrival)
            {
                notice.enableAutoSizing=true;
                notice.fontSizeMin=16;
                notice.fontSizeMax=pair?26:36;
                notice.textWrappingMode=TextWrappingModes.NoWrap;
                Set(notice,g.Escorting?"ESCORT   •   SAVE TWO HENS":g.Bells?"RING THE GOLD BELLS":
                    g.Linked?"REFLECT TO EXPOSE THE OTHER DRAGON":g.StoryBoss?g.Mission.Opponent.ToUpperInvariant():
                    g.Expedition?(g.Mission.watch?"WAVE ":"MISSION ")+g.Mission.number+"   "+g.Mission.Opponent.ToUpperInvariant():
                    $"ROUND {g.Round+1}   {Siege.Names[g.Round].ToUpperInvariant()}");
            }
            ammunition.transform.parent.gameObject.SetActive(true);
            float lift=FestivalWardrobe.Headroom(festival)*Lookout.DeckScale(w,g.Size);
            ShowBasket(g,w,touch,lift);
            string supply=g.HensLeft>0?$"HENS {g.HensLeft}":$"NEXT HEN {CeilToInt(g.NextHen)}s";
            if(g.NoticeTime>0) supply=g.Notice;
            else if((g.Expedition || g.Linked || g.Bells) && g.RuleLabel!="") supply=g.RuleLabel;
            else if(!touch && g.Nearby is Chicken bird && (!bird.Live || !g.EggsFull))
                supply=Menu.PickupKey+"   "+(!bird.Live?"+1/2 HEART":bird.element==Element.Plain?"PICK UP EGGS":Elements.Name(bird.element)+" EGGS");
            var type=g.PlayerStatus.Latest;
            affinity.transform.parent.gameObject.SetActive(type!=Element.Plain);
            ShowGoals(g,type!=Element.Plain);
            ShowEffect(enemyEffect,one,pair?-1:0,w<765);
            if(pair) ShowEffect(partnerEffect,g.Dragons[1],1,w<765);
            else partnerEffect.transform.parent.gameObject.SetActive(false);
            affinity.color=Inlay.C(Elements.Color(type));
            Set(affinity,Elements.Effect(type));
            Set(ammunition,supply);
            bool help=!g.Escorting && !g.Practice && !g.Aimed && g.Eggs>0 && g.Round==0 && g.Phase==Phase.Fight && g.Elapsed<3 && g.Shots.Count==0 && g.ShotsFired==0 &&
                g.ShotsHit==0 && g.Returns==0 && g.NoticeTime<=0 && g.FullBasketTime<=0;
            hintPlate.gameObject.SetActive(help);
            if(help)
            {
                var label=(RectTransform)(touch?touchHint:keyboardHint).transform;
                label.anchoredPosition=(touch?touchHome:keyboardHome)+Vector2.up*lift;
                hintPlate.anchoredPosition=label.anchoredPosition;
                hintPlate.localScale=label.localScale;
            }
            keyboardHint.SetActive(help && !touch);
            touchHint.SetActive(help && touch);
        }
    }
}
