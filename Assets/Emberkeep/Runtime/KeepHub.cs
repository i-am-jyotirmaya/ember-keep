using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static UnityEngine.Mathf;
using static Emberkeep.GildedPanel;
using static Emberkeep.Inlay;
using Tab = Emberkeep.SkyAtlas.Tab;

namespace Emberkeep
{
    internal sealed class KeepHub
    {
        static readonly Tab[] routes={
            Tab.Map,Tab.Daily,Tab.Forge,Tab.Watch,
#if !EMBERKEEP_STUDY
            Tab.Shop
#endif
        };
        static readonly int ShopIndex=Array.IndexOf(routes,Tab.Shop);
        static readonly string[] names={"CAMPAIGN","DAILY MISSIONS","FORGE","NIGHT WATCH","SHOP"};
        const float CapWidth=88;
        readonly GildedPanel ui,menu;
        readonly CanvasGroup group;
        readonly SkyAtlas atlas;
        readonly Action<Choice> act;
        readonly Action<Tab> open;
        readonly Action title;
        readonly Button soundButton;
        readonly Button[] links=new Button[routes.Length];
        readonly RawImage[] art=new RawImage[routes.Length];
        readonly TMP_Text[] details=new TMP_Text[routes.Length];
        readonly List<Button> utilities=new();
        readonly Button primary,options,home,back;
        readonly TMP_Text heading;
        readonly RectTransform purse;
        readonly RawImage balancePlate;
        readonly SupplyCap face;
        readonly Button supplies;
        readonly Button done;
        readonly RawImage[] symbols=new RawImage[3];
        readonly TMP_Text[] balances=new TMP_Text[3];
        (int gold,int ore,int diamonds)? values;
        (int cleared,int stamps,int ready,int wave,bool choosing)? summary;
        float purseWidth;
        float started;
        bool entering,showMenu,highlight;
        int focus,utility;
        Vector2 screen;
        (bool inside,bool parent,bool confirming,Tab tab,int focus,bool highlight,float w,float h)? layout;
        internal float Reveal => entering?SmoothStep(0,1,(Time.unscaledTime-started)/.55f):1;
        internal bool Ready => !entering && !showMenu;

        internal KeepHub(Hud hud,SkyAtlas atlas,Action<Choice> act,Action<Tab> open,Action title)
        {
            this.atlas=atlas;
            this.act=act;
            this.open=open;
            this.title=title;
            ui=new GildedPanel(hud,"Keep home",false);
            ui.root.transform.Find("Dimmer").gameObject.SetActive(false);
            group=ui.dialog.gameObject.AddComponent<CanvasGroup>();
            home=ui.Link("HOME",atlas.Home);
            back=ui.Link("BACK",atlas.Back);
            options=ui.Link("MENU",()=>{ showMenu=true; utility=0; });
            primary=ui.Link("START CAMPAIGN",()=>{ focus=0; act(Choice.Campaign); },true);
            heading=ui.Text("Destination",Gold,true);
            var sheet=Resources.Load<Texture>("Emberkeep/KeepLandmarks");
            for(int i=0;i<routes.Length;i++)
            {
                int id=i;
                links[i]=ui.Link(names[i],()=>Visit(id));
                var picture=art[i]=ui.Art(names[i]+" landmark",sheet);
                if(routes[i]==Tab.Shop) KeeperIcons.Set(picture,KeeperIcon.Chest);
                else picture.uvRect=new Rect(i%2*.5f,i<2?.508f:0,.5f,i<2?.492f:.502f);
                // A tap on either the landmark or its caption goes to one button.
                picture.transform.SetParent(links[i].transform,false);
                // The parent button covers the entire row, including its padding.
                links[i].GetComponentInChildren<TMP_Text>(true).raycastTarget=false;
                var detail=details[i]=ui.Text(names[i]+" status",Aqua);
                detail.transform.SetParent(links[i].transform,false);
                detail.raycastTarget=false;
                if(routes[i]==Tab.Shop) detail.text="Skins, gear and supplies";
            }
            purse=(RectTransform)new GameObject("Treasury",typeof(RectTransform)).transform;
            purse.gameObject.layer=ui.dialog.gameObject.layer;
            purse.SetParent(ui.dialog,false);
            if(ShopIndex>=0)
            {
                var cap=new GameObject("Add resources Button",typeof(RectTransform),typeof(SupplyCap));
                cap.layer=purse.gameObject.layer;
                cap.transform.SetParent(purse,false);
                face=cap.GetComponent<SupplyCap>();
                face.raycastPadding=new Vector4(-10,-19,-14,-19);
                supplies=cap.AddComponent<Button>();
                supplies.targetGraphic=face;
                supplies.navigation=new Navigation{mode=Navigation.Mode.None};
                supplies.onClick.AddListener(()=>Visit(ShopIndex,Goods.Materials));
                var plus=ui.Text("Plus",0xffffff,true);
                plus.transform.SetParent(cap.transform,false);
                plus.text="+";
                // Center the mark optically between the two sloping ends.
                Type(plus,-4,0,CapWidth,100,68);
            }
            var plaque=hud.recordGroup.Find("Plaque").GetComponent<RawImage>();
            balancePlate=ui.Art("Balance plate",plaque.texture);
            balancePlate.transform.SetParent(purse,false);
            for(int i=0;i<3;i++)
            {
                var currency=i==2?KeeperIcon.Diamond:(KeeperIcon)i;
                var symbol=symbols[i]=ui.Art(currency+" icon",null);
                KeeperIcons.Set(symbol,currency);
                symbol.transform.SetParent(purse,false);
                var label=balances[i]=ui.Text(currency+" balance",White,true);
                label.transform.SetParent(purse,false);
                Type(label,0,0,96,55,32);
            }
            menu=new GildedPanel(hud,"Keep menu");
            var titleText=menu.Text("Title",Gold,true);
            titleText.text="MENU";
            Type(titleText,0,305,740,72,51);
            Button Add(string label,Action action)
            {
                int i=utilities.Count;
                var button=menu.Link(label,()=>{ showMenu=false; action(); });
                Fit(button,(i%2==0?-1:1)*221,184-i/2*116,416,96,34);
                utilities.Add(button);
                return button;
            }
            Add("HOW TO PLAY",()=>act(Choice.Guide));
            Add("CONTROLS",()=>act(Choice.Controls));
            Add("SETTINGS",()=>act(Choice.Settings));
            Add("STORY",()=>act(Choice.Story));
            Add("COLLECTION",()=>act(Choice.Collection));
            soundButton=Add("SOUND",()=>{ act(Choice.Sound); showMenu=true; });
#if (UNITY_EDITOR || UNITY_ANDROID) && !EMBERKEEP_CHECK && !EMBERKEEP_STUDY
            Add("PRIVACY",()=>act(Choice.Privacy));
#elif EMBERKEEP_STUDY && UNITY_ANDROID && !UNITY_EDITOR
            Add("STUDY",()=>act(Choice.Privacy));
#endif
            Add("TITLE SCREEN",title);
            done=menu.Link("BACK",()=>showMenu=false,true);
            Fit(done,0,-298,350,90,35);
            utilities.Add(done);
        }

        internal void Enter(bool animate)
        {
            showMenu=false;
            entering=animate;
            if(!animate) return;
            screen=new Vector2(Screen.width,Screen.height);
            started=Time.unscaledTime;
            focus=0;
            highlight=false;
        }

        internal void Settle() => started=Time.unscaledTime-1;

        void Visit(int id,Goods offer=Goods.Mortar)
        {
            if(atlas.Confirming) return;
            if(routes[id]==Tab.Shop) atlas.SelectOffer(offer);
            focus=id+1;
            open(routes[id]);
        }

        static void Mark(Button button,bool selected)
        {
            button.targetGraphic.color=selected?C(0x82fcff):Color.white;
            button.GetComponentInChildren<TMP_Text>(true).color=C(selected?Gold:White);
        }

        internal void Navigate(bool inside,Keyboard keys,Gamepad pad,bool cancel)
        {
            if(entering)
            {
                if(screen!=new Vector2(Screen.width,Screen.height)) Settle();
                if(Reveal>=1 && keys?.enterKey.isPressed!=true && keys?.spaceKey.isPressed!=true &&
                    keys?.digit1Key.isPressed!=true && pad?.buttonSouth.isPressed!=true &&
                    Mouse.current?.leftButton.isPressed!=true && Touchscreen.current?.primaryTouch.press.isPressed!=true)
                    entering=false;
                return;
            }
            if(inside)
            {
                if(!atlas.Confirming)
                {
                    int step=keys?.tabKey.wasPressedThisFrame==true || pad?.rightShoulder.wasPressedThisFrame==true?1:
                        pad?.leftShoulder.wasPressedThisFrame==true?-1:0;
                    if(step!=0) { Visit((Array.IndexOf(routes,atlas.DestinationTab)+step+routes.Length)%routes.Length); return; }
                }
                atlas.Navigate(keys,pad,cancel);
                return;
            }
            bool submit=keys?.enterKey.wasPressedThisFrame==true || keys?.spaceKey.wasPressedThisFrame==true ||
                keys?.digit1Key.wasPressedThisFrame==true || pad?.buttonSouth.wasPressedThisFrame==true;
            int horizontal=keys?.leftArrowKey.wasPressedThisFrame==true || pad?.dpad.left.wasPressedThisFrame==true?-1:
                keys?.rightArrowKey.wasPressedThisFrame==true || pad?.dpad.right.wasPressedThisFrame==true?1:0;
            int vertical=keys?.upArrowKey.wasPressedThisFrame==true || pad?.dpad.up.wasPressedThisFrame==true?-1:
                keys?.downArrowKey.wasPressedThisFrame==true || pad?.dpad.down.wasPressedThisFrame==true?1:0;
            if(horizontal!=0 || vertical!=0) highlight=true;
            if(showMenu)
            {
                if(cancel) showMenu=false;
                else if(submit) utilities[utility].onClick.Invoke();
                else utility=(utility+horizontal+vertical*2+utilities.Count)%utilities.Count;
                return;
            }
            if(cancel) { title(); return; }
            if(submit)
            {
                if(focus==0) primary.onClick.Invoke();
                else if(focus==routes.Length+1) options.onClick.Invoke();
                else Visit(focus-1);
                return;
            }
            int count=routes.Length+2;
            focus=(focus+(horizontal!=0?horizontal:vertical)+count)%count;
            if(keys?.wKey.wasPressedThisFrame==true || pad?.leftShoulder.wasPressedThisFrame==true) Visit(0);
            else if(keys?.dKey.wasPressedThisFrame==true) Visit(1);
            else if(keys?.sKey.wasPressedThisFrame==true || pad?.buttonWest.wasPressedThisFrame==true) act(Choice.Story);
            else if(keys?.bKey.wasPressedThisFrame==true || pad?.rightShoulder.wasPressedThisFrame==true) act(Choice.Collection);
            else if(keys?.gKey.wasPressedThisFrame==true) act(Choice.Settings);
            else if(keys?.cKey.wasPressedThisFrame==true || pad?.selectButton.wasPressedThisFrame==true) act(Choice.Controls);
            else if(keys?.hKey.wasPressedThisFrame==true || pad?.buttonNorth.wasPressedThisFrame==true) act(Choice.Guide);
            else if(keys?.mKey.wasPressedThisFrame==true) act(Choice.Sound);
            else if(keys?.tabKey.wasPressedThisFrame==true || pad?.startButton.wasPressedThisFrame==true) showMenu=true;
        }

        void UpdateBalances(SkyProgress progress)
        {
            var current=(progress.Gold,progress.Ore,progress.Wallet.Balance);
            if(values==current) return;
            values=current;
            // Keep ordinary amounts steady. Expand only the fields that need it,
            // retaining exact counts so a small purchase is still visible.
            float Measure(int i,int amount)
            {
                var t=balances[i];
                t.text=amount.ToString("N0",System.Globalization.CultureInfo.InvariantCulture);
                return Clamp(Ceil(t.GetPreferredValues(t.text,Infinity,Infinity).x)+6,96,186);
            }
            float gold=Measure(0,current.Gold),ore=Measure(1,current.Ore),diamonds=Measure(2,current.Balance);
            const float padding=24, iconSpace=60, gap=12;
            float width=2*padding+3*iconSpace+2*gap+gold+ore+diamonds;
            float extension=supplies?CapWidth:0;
            Box(balancePlate,-extension/2,0,width,74);
            if(supplies)
            {
                Box(supplies,width/2,0,extension,74);
                face.MatchPlate(width);
            }
            width+=extension;
            if(width!=purseWidth) layout=null;
            purseWidth=width;
            float x=padding-width/2;
            void Place(int i,float space)
            {
                Box(symbols[i],x+27,0,54,54);
                Type(balances[i],x+iconSpace+space/2,0,space,55,32);
                balances[i].alignment=TextAlignmentOptions.Left;
                x+=space+iconSpace+gap;
            }
            Place(0,gold);
            Place(1,ore);
            Place(2,diamonds);
        }

        void UpdateShortcuts(SkyProgress progress)
        {
            var run=progress.Watch;
            int ready=atlas.ForgeOptions().ready,stamps=progress.Daily.stamps;
            var state=(progress.Cleared,stamps,ready,run?.wave??0,run?.choosing??false);
            if(summary==state) return;
            summary=state;
            int book=SkyRoute.Region(progress.Next);
            details[0].text=progress.Cleared==SkyRoute.Count?"All books cleared":
                $"Book {book+1}  •  Chapter {progress.Next-SkyRoute.First(book)+1}";
            details[1].text=progress.Cleared==0?"Clear chapter 1":stamps==1?"1 stamp":$"{stamps} stamps";
            details[2].text=ready==0?"Permanent gear":ready==1?"1 upgrade ready":$"{ready} upgrades ready";
            details[2].color=C(ready>0?Gold:Aqua);
            details[3].text=!progress.WatchUnlocked?"Finish Book 1":run==null?"Endless waves":
                run.choosing?$"Wave {run.wave}  •  Pick a perk":$"Resume wave {run.wave}";
            details[3].color=C(run!=null?Gold:Aqua);
        }

        internal void Render(Page page,float width,SkyProgress progress,bool resume,bool sound)
        {
            bool inside=page==Page.Atlas;
            bool visible=inside || page==Page.Home;
            menu.root.SetActive(page==Page.Home && showMenu);
            ui.root.SetActive(visible);
            if(!visible) { layout=null; return; }
            group.interactable=group.blocksRaycasts=inside || Ready;
            if(menu.root.activeSelf)
            {
                menu.Resize(width);
                Caption(soundButton,sound?"SOUND ON":"SOUND OFF");
                for(int i=0;i<utilities.Count-1;i++) Mark(utilities[i],highlight && i==utility);
                done.targetGraphic.color=highlight && utility==utilities.Count-1?C(0x8affff):Color.white;
                return;
            }
            var safe=Screen.safeArea;
            float unit=900f/Max(1,Screen.height);
            float w=width-2*unit*Max(safe.xMin,Screen.width-safe.xMax);
            float h=900-2*unit*Max(safe.yMin,Screen.height-safe.yMax);
            float scale=Min(1,Min(w/1550,h/900));
            float edge=Min(945,w/scale/2-22),top=h/scale/2-56;
            float fade=inside?1:InverseLerp(.34f,1,Reveal);
            ui.dialog.localScale=Vector3.one*scale;
            ui.dialog.anchoredPosition=Vector2.down*48*(1-fade);
            group.alpha=fade;
            // Reserve the actual left column plus its gutter. Wider phones can
            // give the rows more breathing room without shrinking the atlas.
            float rowWidth=inside?Clamp(w/scale-1560,380,432):432;
            float left=-edge;
            UpdateBalances(progress);
            if(inside)
            {
                // Use the same outer edges for the rail and the page on ultrawide screens.
                atlas.Render(width,Min(w,1934*scale),h,(rowWidth+34)*scale,106*scale);
                int id=Array.IndexOf(routes,atlas.DestinationTab);
                if(id>=0) focus=id+1;
            }
            else
            {
                UpdateShortcuts(progress);
                Caption(primary,resume?"CONTINUE":progress.Cleared==SkyRoute.Count?"REPLAY":progress.Cleared>=8?"CONTINUE":"START CAMPAIGN");
            }

            var state=(inside,atlas.HasParent,atlas.Confirming,atlas.DestinationTab,focus,highlight,w,h);
            if(layout==state) return;
            layout=state;
            options.gameObject.SetActive(!inside);
            primary.gameObject.SetActive(!inside);
            home.gameObject.SetActive(inside && !atlas.Confirming);
            back.gameObject.SetActive(inside && atlas.HasParent);
            heading.gameObject.SetActive(inside);
            Box(purse,edge-purseWidth/2,top,purseWidth,74);
            if(supplies) supplies.interactable=!inside || !atlas.Confirming;
            if(!inside)
            {
                Fit(options,left+94,top,188,78,30);
                Mark(options,highlight && focus==routes.Length+1);
                Fit(primary,386,-288,468,114,42);
                primary.targetGraphic.color=highlight && focus==0?C(0xb2ffff):Color.white;
            }
            else
            {
                Fit(home,left+90,top,180,80,32);
                Fit(back,left+(atlas.Confirming?90:284),top,180,80,32);
                int id=Array.IndexOf(routes,atlas.DestinationTab);
                heading.text=names[id];
                float start=left+(back.gameObject.activeSelf?374:180)+16,end=edge-purseWidth-16;
                float titleWidth=Min(520,end-start);
                Type(heading,Clamp(-70,start+titleWidth/2,end-titleWidth/2),top,titleWidth,78,Min(44,titleWidth/6));
            }
            float pitch=ShopIndex>=0?143:152,first=ShopIndex>=0?258:196;
            for(int i=0;i<links.Length;i++)
            {
                var button=links[i];
                button.interactable=!inside || !atlas.Confirming;
                Mark(button,inside?atlas.DestinationTab==routes[i]:highlight && focus==i+1);
                // Keep the illustrated icon and its label together and left aligned.
                float icon=rowWidth>=410?96:84;
                float inset=28+icon+14;
                Box(button,left+rowWidth/2,first-i*pitch,rowWidth,ShopIndex>=0?124:128);
                float size=i==ShopIndex?icon*.9f:icon;
                Box(art[i],-rowWidth/2+28+icon/2,3,size,size);
                var label=button.GetComponentInChildren<TMP_Text>(true);
                float x=(inset-24)/2,space=rowWidth-inset-24;
                Type(label,x,inside?2:19,space,54,rowWidth>=410?33:30);
                label.alignment=TextAlignmentOptions.Left;
                details[i].gameObject.SetActive(!inside);
                if(!inside)
                {
                    Type(details[i],x,-19,space,40,26);
                    details[i].alignment=TextAlignmentOptions.Left;
                }
            }
        }
    }
}
