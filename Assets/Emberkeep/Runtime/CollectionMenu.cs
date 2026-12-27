using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static UnityEngine.Mathf;
using static UnityEngine.Object;
using static Emberkeep.Inlay;

namespace Emberkeep
{
    // Reuse the authored Guide dialog and its typography. All input devices
    // select a tile, then use a separate action to start or preview.
    internal sealed class CollectionMenu
    {
        const int Levels=0, Awards=1, Skins=2;
        sealed class Card
        {
            public Button button;
            public TMP_Text title, status, number;
            public RawImage icon;
            public RectTransform swatch;
        }

        readonly GameObject panel;
        readonly RectTransform dialog,frame;
        readonly TMP_Text heading,detail,help,toastLabel;
        readonly Button[] tabs=new Button[3];
        readonly Card[] cards=new Card[8];
        readonly Button action,back;
        readonly Texture active,idle,gem;
        readonly RectTransform toast;
        readonly Hud hud;
        readonly Bastion player;
        readonly OutfitPreview preview;
        readonly Action close;
        readonly Action<int> launch;
        ProgressBook book;
        float toastTimer;
        bool touch,paused,confirm;
        int tab,index;
        Vector2 bounds;

        internal CollectionMenu(Hud hud,ProgressBook book,Bastion player,Action close,Action<int> launch,Diamonds purse,Action<Cue> sound)
        {
            this.hud=hud;
            this.player=player;
            this.close=close;
            this.launch=launch;
            var guide=hud.panels[(int)ScreenPanel.Guide];
            panel=Instantiate(guide,guide.transform.parent,false);
            panel.name="Collection";
            panel.SetActive(false);
            dialog=(RectTransform)panel.transform.Find("Dialog");
            frame=(RectTransform)dialog.Find("Frame");
            foreach(RectTransform child in dialog)
                child.gameObject.SetActive(child.name is "Heading" or "Frame" or "Star Left" or "Star Right"
                    or "Gold" or "Setting" or "Turquoise" or "Diamond rule" or "GOT IT Button");
            heading=dialog.Find("Heading").GetComponent<TMP_Text>();
            heading.text="COLLECTION";
            detail=dialog.Find("Diamond rule").GetComponent<TMP_Text>();
            help=Instantiate(detail,dialog,false);
            help.name="Navigation";
            help.color=C(0xb2cbe3);
            var secondary=hud.panels[(int)ScreenPanel.Pause].transform.Find("Dialog/HOW TO PLAY Button").GetComponent<Button>();
            var primary=dialog.Find("GOT IT Button").GetComponent<Button>();
            idle=((RawImage)secondary.targetGraphic).texture;
            active=((RawImage)primary.targetGraphic).texture;
            gem=Resources.Load<Texture>("Emberkeep/Diamond");
            Button Bind(Button btn,string name,Action callback)
            {
                btn.name=name+" Button";
                btn.onClick=new Button.ButtonClickedEvent();
                btn.onClick.AddListener(()=>callback());
                btn.navigation=new Navigation{mode=Navigation.Mode.None};
                var text=btn.GetComponentInChildren<TMP_Text>(true);
                text.text=name;
                text.alignment=TextAlignmentOptions.Center;
                text.raycastTarget=false;
                return btn;
            }
            Button New(string name,Action callback)=>Bind(Instantiate(secondary,dialog,false),name,callback);
            action=Bind(primary,"PLAY LEVEL",Activate);
            back=New("BACK",Back);
            tabs[Levels]=New("LEVELS",()=>SelectTab(Levels));
            tabs[Awards]=New("AWARDS",()=>SelectTab(Awards));
            tabs[Skins]=New("SKINS",()=>SelectTab(Skins));
            for(int i=0;i<cards.Length;i++)
            {
                int id=i;
                var b=New("Entry "+(i+1),()=>Select(id));
                var title=b.GetComponentInChildren<TMP_Text>(true);
                var caption=Instantiate(detail,b.transform,false);
                caption.name="Status";
                title.alignment=caption.alignment=TextAlignmentOptions.Left;
                var icon=Art(b.transform,gem,"Badge",0,0,52,52);
                var number=Instantiate(title,b.transform,false);
                number.name="Number";
                number.alignment=TextAlignmentOptions.Center;
                number.color=C(White);
                cards[i]=new Card{button=b,title=title,status=caption,icon=icon,number=number,swatch=Badge(b.transform,i)};
            }

            var plate=hud.ammunition.transform.parent.GetComponentInChildren<RawImage>(true);
            var image=Instantiate(plate,panel.transform.parent,false);
            image.name="Award earned";
            image.raycastTarget=false;
            toast=image.rectTransform;
            toast.anchorMin=toast.anchorMax=new Vector2(.5f,1);
            toast.sizeDelta=new Vector2(552,64);
            Art(toast,gem,"Reward",-229,0,45,45);
            toastLabel=Instantiate(heading,toast,false);
            Label(toastLabel,21,0,430,49,25);
            toastLabel.color=C(Gold);
            toast.gameObject.SetActive(false);
            preview=new OutfitPreview(hud,player,purse,sound);
            SetBook(book);
        }

        internal void Dispose() => preview.Dispose();

        internal void SetBook(ProgressBook value)
        {
            if(preview.Visible) preview.Hide();
            dialog.gameObject.SetActive(true);
            book=value;
            player.SetSkin(value.Skin);
            toastTimer=0;
            toast.gameObject.SetActive(false);
            if(panel.activeSelf) SelectTab(Levels);
        }

        static RawImage Art(Transform parent,Texture tex,string name,float x,float y,float w,float h,int tint=0xffffff)
        {
            var obj=new GameObject(name,typeof(RectTransform),typeof(RawImage));
            obj.layer=parent.gameObject.layer;
            var art=obj.GetComponent<RawImage>();
            art.raycastTarget=false;
            art.texture=tex;
            art.color=C(tint);
            art.rectTransform.SetParent(parent,false);
            Place(art.rectTransform,x,y,w,h);
            return art;
        }

        RectTransform Badge(Transform parent,int id)
        {
            var skin=ProgressBook.Skins[id];
            var disk=Art(parent,hud.effects.disc,"Portrait",0,0,62,62,skin.barrel).rectTransform;
            Art(disk,hud.effects.ring,"Rim",0,0,62,62,skin.trim);
            string folder=player.seated?"Emberkeep/Outfits/V2":"Emberkeep/Outfits";
            Art(disk,Resources.Load<Texture>($"{folder}/{id}_Portrait"),"Headgear",0,2,73,73);
            return disk;
        }

        static void Place(RectTransform rect,float x,float y,float w,float h)
        {
            rect.anchoredPosition=new Vector2(x,y);
            rect.sizeDelta=new Vector2(w,h);
        }

        static void Label(TMP_Text label,float x,float y,float w,float h,float size)
        {
            Place(label.rectTransform,x,y,w,h);
            label.enableAutoSizing=true;
            label.fontSizeMin=size*.68f;
            label.fontSizeMax=label.fontSize=size;
            label.textWrappingMode=TextWrappingModes.NoWrap;
            label.raycastTarget=false;
        }

        static void Fit(Button b,float x,float y,float w,float h,float size)
        {
            Place((RectTransform)b.transform,x,y,w,h);
            Label(b.GetComponentInChildren<TMP_Text>(true),0,2,w-24,h-12,size);
        }

        void Resize(Vector2 safe)
        {
            bounds=safe;
            bool tall=safe.y>safe.x*1.22f;
            float h=tall?1156:787;
            float w=tall?758:850;
            dialog.sizeDelta=frame.sizeDelta=new Vector2(w,h);
            dialog.localScale=Vector3.one*Min(1,Min(safe.x/(w+32),safe.y/(h+55)));
            foreach(string ornament in new[]{"Gold","Setting","Turquoise"})
                ((RectTransform)dialog.Find(ornament)).anchoredPosition=new Vector2(0,h/2);
            float top=h/2-(tall?79:67);
            Label(heading,0,top,500,66,49);
            ((RectTransform)dialog.Find("Star Left")).anchoredPosition=new Vector2(-258,top);
            ((RectTransform)dialog.Find("Star Right")).anchoredPosition=new Vector2(258,top);
            float pitch=(w-94)/3;
            for(int i=0;i<3;i++) Fit(tabs[i],(i-1)*pitch,top-(tall?94:74),pitch-12,tall?99:69,tall?32:28);
            float dx=(w-96)/2;
            float row=tall?145:92;
            for(int i=0;i<cards.Length;i++)
            {
                var c=cards[i];
                float x=(i%2-.5f)*dx,y=top-(tall?236:172)-row*(i/2);
                Place((RectTransform)c.button.transform,x,y,dx-12,row-7);
                float center=tall?44:40,offset=tall?21:15;
                Label(c.title,center-4,offset,dx-134,tall?51:36,tall?31:27);
                Label(c.status,center-4,-offset,dx-134,tall?44:33,tall?26:22);
                float at=-dx/2+59;
                Place(c.icon.rectTransform,at,0,55,55);
                Label(c.number,at,0,44,43,27);
                c.swatch.anchoredPosition=new Vector2(at+4,0);
                c.swatch.localScale=Vector3.one*(tall?1.19f:1f);
            }
            float bottom=-h/2;
            Label(detail,0,bottom+(tall?224:168),w-112,49,tall?30:26);
            Label(help,0,bottom+(tall?174:131),w-104,40,tall?26:21);
            Fit(back,-dx*.5f,bottom+(tall?94:75),dx-12,tall?106:78,tall?34:31);
            Fit(action,dx*.5f,bottom+(tall?94:75),dx-12,tall?106:78,tall?34:31);
        }

        static void Paint(TMP_Text text,bool selected,int color)
        {
            text.color=C(selected?Ink:color);
            if(text.TryGetComponent<Shadow>(out var shadow)) shadow.enabled=!selected;
        }

        void Highlight(Button button,bool selected)
        {
            ((RawImage)button.targetGraphic).texture=selected?active:idle;
            Paint(button.GetComponentInChildren<TMP_Text>(true),selected,White);
        }

        void SelectTab(int next)
        {
            tab=(next+3)%3;
            Select(tab==Levels?book.HighestLevel:tab==Skins?book.Skin:0);
        }

        void Select(int id)
        {
            confirm=false;
            index=id;
            Refresh();
        }

        void Refresh()
        {
            for(int i=0;i<tabs.Length;i++) Highlight(tabs[i],tab==i);
            int completed=0;
            for(int i=0;i<cards.Length;i++)
            {
                var c=cards[i];
                bool selected=i==index;
                bool earned=book.HasAward(i);
                if(earned) completed++;
                bool available=tab==Skins?book.HasSkin(i):tab==Awards?earned:i<=book.HighestLevel;
                Highlight(c.button,selected);
                Paint(c.title,selected,available?White:0xc3d0e2);
                c.status.color=C(selected?0x523313:available?Aqua:0x9fb4d1);
                c.swatch.gameObject.SetActive(tab==Skins);
                c.icon.gameObject.SetActive(tab!=Skins);
                c.number.gameObject.SetActive(tab==Levels);
                if(tab==Levels)
                {
                    c.icon.texture=hud.effects.disc;
                    c.icon.color=C(i<book.Cleared?0x037e84:available?0x17488e:0x334563);
                    c.number.text=(i+1).ToString();
                    c.title.text=Siege.Names[i].ToUpperInvariant();
                    c.status.text=i<book.Cleared?"Cleared":available?"Available":"Locked";
                }
                else if(tab==Awards)
                {
                    var award=ProgressBook.Awards[i];
                    c.icon.texture=gem;
                    c.icon.color=earned?Color.white:C(0x9bb8d7);
                    c.title.text=award.name.ToUpperInvariant();
                    c.status.text=earned?"Earned   +"+award.gems:award.task;
                }
                else
                {
                    c.title.text=ProgressBook.Skins[i].name.ToUpperInvariant();
                    c.status.text=book.Skin==i?"Equipped":available?"Owned":$"{ProgressBook.Price(i)} diamonds";
                }
            }

            bool usable=true;
            string command;
            if(tab==Levels)
            {
                usable=index<=book.HighestLevel;
                command=!usable?"LOCKED":confirm?"NEW RUN":"PLAY LEVEL "+(index+1);
                detail.text=confirm?"Starting this level ends your current run.":
                    !usable?$"Clear level {index} to open level {index+1}.":
                    $"{book.Cleared} of {cards.Length} cleared{Divider}"+(index<5?"Single dragon":"Two dragons");
            }
            else if(tab==Awards)
            {
                var award=ProgressBook.Awards[index];
                string reward=$"+{award.gems} "+(award.gems==1?"diamond":"diamonds");
                if(index>0 && !book.Bought(index)) reward+="  +  "+ProgressBook.Skins[index].name;
                string progress=book.HasAward(index)?"Earned":$"{book.Progress(index)} of {award.goal}";
                detail.text=$"{progress}{Divider}{reward}";
                command="VIEW SKINS";
            }
            else
            {
                bool owned=book.HasSkin(index);
                command=owned?"PREVIEW":"PREVIEW & BUY";
                detail.text=owned?"Turn Pip and inspect the cannon and shield":
                    ProgressBook.Awards[index].task+" to unlock for free.";
            }
            action.interactable=usable;
            action.GetComponentInChildren<TMP_Text>(true).text=command;
            back.GetComponentInChildren<TMP_Text>(true).text=confirm?"CANCEL":"BACK";
            detail.color=C(confirm?Gold:Aqua);
            help.text=confirm?"Your saved rewards will stay with you.":
                touch?tab==Awards?$"{completed} of {cards.Length} awards earned":"Tap an entry to select it.":
                Gamepad.current!=null?"LB / RB for tabs     D-pad to choose     A to accept     B to go back":
                "Tab to switch     Arrows to choose     Enter to accept     Esc to go back";
        }

        void Activate()
        {
            if(tab==Levels)
            {
                if(index>book.HighestLevel) return;
                if(paused && !confirm) { confirm=true; Refresh(); return; }
                launch(index);
            }
            else if(tab==Awards) { tab=Skins; Refresh(); }
            else
            {
                dialog.gameObject.SetActive(false);
                PreviewSkin(index,selected=>{
                    dialog.gameObject.SetActive(true);
                    Select(selected);
                });
            }
        }

        internal void PreviewSkin(int id,Action<int> back) => preview.Show(book,id,back);

        void Back()
        {
            if(confirm) Select(index);
            else close();
        }

        internal void Navigate(Keyboard keys,Gamepad pad)
        {
            if(preview.Visible) { preview.Navigate(keys,pad); return; }
            if(keys?.escapeKey.wasPressedThisFrame==true || pad?.buttonEast.wasPressedThisFrame==true) Back();
            else if(keys?.tabKey.wasPressedThisFrame==true || pad?.rightShoulder.wasPressedThisFrame==true) SelectTab(tab+1);
            else if(pad?.leftShoulder.wasPressedThisFrame==true) SelectTab(tab-1);
            else if(keys?.leftArrowKey.wasPressedThisFrame==true || pad?.dpad.left.wasPressedThisFrame==true)
                Select((index+cards.Length-1)%cards.Length);
            else if(keys?.rightArrowKey.wasPressedThisFrame==true || pad?.dpad.right.wasPressedThisFrame==true)
                Select((index+1)%cards.Length);
            else if(keys?.upArrowKey.wasPressedThisFrame==true || pad?.dpad.up.wasPressedThisFrame==true)
                Select((index+cards.Length-2)%cards.Length);
            else if(keys?.downArrowKey.wasPressedThisFrame==true || pad?.dpad.down.wasPressedThisFrame==true)
                Select((index+2)%cards.Length);
            else if(keys?.enterKey.wasPressedThisFrame==true || keys?.spaceKey.wasPressedThisFrame==true ||
                pad?.buttonSouth.wasPressedThisFrame==true) Activate();
        }

        internal void Render(Page page,float width,float dt,bool touch,bool paused=false)
        {
            float scale=900f/Max(1,Screen.height);
            var safe=Screen.safeArea;
            float top=Max(safe.yMin,Screen.height-safe.yMax)*scale;
            float inset=Max(safe.xMin,Screen.width-safe.xMax)*scale;
            float w=width-inset*2;
            if(page==Page.Collection)
            {
                toast.gameObject.SetActive(false);
                if(preview.Visible) { preview.Render(width,dt); return; }
                var available=new Vector2(w,900-top*2);
                if(available!=bounds) Resize(available);
                this.paused=paused;
                if(!panel.activeSelf)
                {
                    panel.SetActive(true);
                    this.touch=touch;
                    SelectTab(Levels);
                }
                else if(this.touch!=touch) { this.touch=touch; Refresh(); }
                return;
            }
            if(preview.Visible) preview.Hide();
            if(panel.activeSelf)
            {
                dialog.gameObject.SetActive(true);
                panel.SetActive(false);
            }
            bool battle=hud.panels[(int)ScreenPanel.Battle].activeSelf;
            // Daily progress and the replay shortcut own the top of the
            // results screen. Resume the award timer after leaving it.
            if(page is Page.Pause or Page.Guide or Page.Controls or Page.Story or Page.Upgrade or Page.Result)
            {
                toast.gameObject.SetActive(false);
                return;
            }
            if(toastTimer<=0)
            {
                int id=book.NextAward();
                if(id<0)
                {
                    if(toast.gameObject.activeSelf) toast.gameObject.SetActive(false);
                    return;
                }
                var award=ProgressBook.Awards[id];
                toastLabel.text=$"{award.name.ToUpperInvariant()}   +{award.gems}"+
                    (id>0 && !book.Bought(id)?"    •    "+ProgressBook.Skins[id].name+" unlocked":"    •    Award earned");
                toastTimer=2.55f;
            }
            toastTimer=Max(0,toastTimer-dt);
            toast.gameObject.SetActive(true);
            float y=battle?(width<765?703:172):65;
            toast.anchoredPosition=new Vector2(0,-top-y);
            float appear=SmoothStep(0,1,Min(toastTimer,2.55f-toastTimer)/.18f);
            toast.localScale=Vector3.one*(Min(.90f,w/593)*appear);
        }
    }
}
