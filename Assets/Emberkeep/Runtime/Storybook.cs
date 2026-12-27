using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using static Emberkeep.GildedPanel;
using static Emberkeep.Inlay;


namespace Emberkeep
{
    internal sealed class Storybook
    {
        readonly GildedPanel ui;
        readonly TMP_Text heading,title,subtitle,chapter,counter;
        readonly Button next,back,skip,auto;
        readonly RawImage track,fill;
        readonly RawImage picture,previous;
        readonly OpeningStory opening;
        const string AutoKey="emberkeep.story.auto";
        bool autoplay=PlayerPrefs.GetInt(AutoKey,1)==1, continuous, cinematic;
        float duration;
        internal int Region { get; private set; }
        internal int PageIndex => cinematic?-1:index;
        Chronicles.Leaf[] Pages => cinematic?Chronicles.Opening:Chronicles.Books[Region];
        readonly Action<Cue> sound;
        readonly CanvasGroup fade;
        int first,last,index;
#if EMBERKEEP_STUDY && UNITY_ANDROID && !UNITY_EDITOR
        // The audio mix can deliberately hide cinematic page numbers.
        internal int StudyPageIndex => index;
#endif
        Action finish,restart,close;
        bool confirm,gallery;
        float age;
        Vector2 available;
        Rect tileRect;

        internal Storybook(Hud hud,Action<Cue> sound)
        {
            this.sound=sound;
            ui=new GildedPanel(hud,"The evening bell",false);
            fade=ui.dialog.gameObject.AddComponent<CanvasGroup>();
            var sky=ui.root.transform.Find("Dimmer").GetComponent<RawImage>();
            sky.texture=Resources.Load<Texture>("Emberkeep/Dusk");
            sky.color=C(0x35294e);
            sky.raycastTarget=true;
            // Keep the full-bleed sky behind the safe area, including on cutout phones.
            var shade=ui.Art("Night",null);
            shade.transform.SetParent(ui.root.transform,false);
            shade.transform.SetSiblingIndex(1);
            shade.rectTransform.anchorMin=Vector2.zero;
            shade.rectTransform.anchorMax=Vector2.one;
            shade.rectTransform.offsetMin=shade.rectTransform.offsetMax=Vector2.zero;
            shade.color=C(0x080e2e,.69f);

            var star=hud.effects.spark;
            void Line(float y)
            {
                var line=ui.Art("Rule",null);
                Box(line,0,y,1460,2);
                line.color=C(Gold,.42f);
                Box(ui.Art("Star",star,Gold),0,y,27,27);
            }
            Line(291);
            Line(-291);
            heading=ui.Text("Book",Gold,true);
            Type(heading,-244,357,900,62,38);
            heading.alignment=TextAlignmentOptions.Left;
            heading.characterSpacing=3;
            heading.text="THE EVENING BELL";
            Box(ui.Art("North star",star,Gold),-722,357,49,49);

            Box(ui.Art("Shadow",null,0x060b20),-299,-7,900,514);
            Box(ui.Art("Gilt",null,Gold),-299,0,896,508);
            Box(ui.Art("Inset",null,Ink),-299,0,890,502);
            previous=ui.Art("Previous painting",null);
            picture=ui.Art("Illustration",null);
            Box(previous,-299,0,880,495);
            Box(picture,-299,0,880,495);
            foreach(int x in new[]{-747,149})
                foreach(int y in new[]{-254,254})
                {
                    var jewel=ui.Art("Corner",null,Gold);
                    Box(jewel,x,y,15,15);
                    jewel.rectTransform.localRotation=Quaternion.Euler(0,0,45);
                }
            chapter=ui.Text("Chapter",Aqua,true);
            title=ui.Text("Title",Gold,true);
            subtitle=ui.Text("Story",White);
            Type(chapter,475,224,550,46,26);
            chapter.characterSpacing=5;
            Type(title,475,162,550,75,57);
            Type(subtitle,475,-64,550,360,34,true);
            title.alignment=chapter.alignment=TextAlignmentOptions.Left;
            subtitle.alignment=TextAlignmentOptions.TopLeft;
            subtitle.paragraphSpacing=44;
            subtitle.lineSpacing=6;
            counter=ui.Text("Page number",White,true);
            Type(counter,0,-339,460,42,28);
            counter.characterSpacing=3;
            track=ui.Art("Reading time",null,0x3a4666);
            fill=ui.Art("Page progress",null,Aqua);
            Box(track,0,-381,360,6);
            Box(fill,-180,-381,360,6);
            fill.rectTransform.pivot=new Vector2(0,.5f);
            auto=ui.Link("Autoplay",ToggleAuto);
            Fit(auto,326,357,336,86,30);
            back=ui.Link("BACK",Back);
            skip=ui.Link("SKIP",Done);
            next=ui.Link("NEXT",Next,true);
            Fit(back,-629,-360,224,92,34);
            Fit(skip,629,357,224,86,30);
            Fit(next,592,-360,298,96,36);
            opening=new OpeningStory(hud,Back,Next,Done,ToggleAuto);
        }

        internal void Open(int region,int start,int end,Action onDone,bool replay=false,bool readAll=false)
        {
            cinematic=false;
            Region=region;
            restart=close=null;
            first=start;
            last=end;
            finish=onDone;
            continuous=readAll;
            gallery=replay;
            ui.root.SetActive(true);
            Display(start,false);
        }

        internal void OpenIntro(Action onDone,bool practice,bool flashback=false)
        {
            cinematic=true;
            Region=first=0;
            last=Pages.Length-1;
            restart=close=null;
            gallery=continuous=false;
            finish=onDone;
            opening.Open(practice,flashback);
            Display(first,false);
        }

        internal void Dispose() => opening.Dispose();

        bool WaitForBattle => !gallery && index==last && Pages[index].chapter<(Region==0?8:10);

        void ToggleAuto()
        {
            autoplay=!autoplay;
            PlayerPrefs.SetInt(AutoKey,autoplay?1:0);
            PlayerPrefs.Save();
            sound(Cue.Click);
            AutoLabel();
        }

        void AutoLabel()
        {
            if(cinematic) { opening.SetAutoplay(autoplay,!WaitForBattle); return; }
            auto.gameObject.SetActive(!WaitForBattle);
            Caption(auto,autoplay?"PAUSE AUTOPLAY":"AUTOPLAY");
            track.gameObject.SetActive(!WaitForBattle);
            fill.gameObject.SetActive(!WaitForBattle);
        }

        // A save made at the forge must never show the following chapter's reveal.
        internal void Checkpoint(CampaignSave save,Action resume,Action newGame,Action cancel)
        {
            cinematic=false;
            Region=0;
            heading.text="THE EVENING BELL";
            first=last=index=Chronicles.End(0,save.Level);
            restart=newGame;
            finish=resume;
            close=cancel;
            confirm=false;
            ui.root.SetActive(true);
            Paint(index,false);
            string encounter=Siege.Names[save.Level].ToUpperInvariant();
            chapter.text="SAVED CAMPAIGN";
            title.text=save.InForge?"The forge":encounter;
            subtitle.text=save.InForge?$"You freed {encounter}. Pick an upgrade before the next chapter.\nYour score and equipment are saved.":
                "Continue from the start of this round.\nYour score, health and upgrades are saved.";
            counter.text=$"ROUND {save.Level+1} OF {Encounter.All.Length}";
            auto.gameObject.SetActive(false);
            track.gameObject.SetActive(false);
            fill.gameObject.SetActive(false);
            back.gameObject.SetActive(true);
            skip.gameObject.SetActive(true);
            Caption(back,"BACK");
            Caption(skip,"NEW RUN");
            Caption(next,save.InForge?"UPGRADE":"CONTINUE");
        }

        void Paint(int page,bool crossfade)
        {
            readTime=age=0;
            previous.gameObject.SetActive(crossfade);
            previous.texture=crossfade?picture.texture:null;
            previous.uvRect=picture.uvRect;
            Pages[page].Paint(picture);
            tileRect=picture.uvRect;
            picture.color=Color.white;
            fade.alpha=crossfade?1:0;
        }

        void Display(int i,bool crossfade=true)
        {
            index=i;
            var page=Pages[i];
            if(page.cue is Cue cue) sound(cue);
            int words=page.text.Split(new[]{' ','\n'},StringSplitOptions.RemoveEmptyEntries).Length;
            if(cinematic)
            {
                readTime=0;
                duration=2f+.28f*words;
                opening.Show(page,crossfade,i>first,i==last);
                AutoLabel();
                return;
            }
            Paint(i,crossfade);
            heading.text=$"BOOK {Region+1}{Divider}"+Chronicles.Name(Region).ToUpperInvariant();
            bool ending=page.chapter==(Region==0?8:10);
            chapter.text=page.chapter<0?$"PROLOGUE{Divider}{i+1} OF {Chronicles.Start(Region,0)}":ending?"EPILOGUE":
                $"CHAPTER {page.chapter+1}{Divider}"+(Region==0?Siege.Names[page.chapter]:
                SkyRoute.All[SkyRoute.First(Region)+page.chapter].title).ToUpperInvariant();
            title.text=page.title;
            subtitle.text=page.text;
            counter.text=continuous?$"BOOK {Region+1} OF 9{Divider}PAGE {i-first+1} OF {last-first+1}":$"PAGE {i-first+1} OF {last-first+1}";
            duration=Mathf.Clamp(1.8f+.335f*words,6,22);
            AutoLabel();
            Caption(next,i<last?"NEXT":continuous && Region<8?"NEXT BOOK":gallery||ending?"FINISH":Region==0 && page.chapter==0?"DEFEND":"TO BATTLE");
            back.gameObject.SetActive(i>first || continuous && Region>0);
            skip.gameObject.SetActive(gallery || i<last);
            Caption(skip,gallery?"CLOSE":"SKIP");
        }

        void Back()
        {
            if(close!=null) { finish=close; close=restart=null; Done(); return; }
            if(index>first) Display(index-1);
            else if(continuous && Region>0)
            {
                Region--;
                last=Chronicles.Last(Region);
                Display(last);
            }
        }

        void Next()
        {
            if(close!=null) { close=restart=null; Done(); return; }
            if(index<last) Display(index+1);
            else if(continuous && Region<8)
            {
                Region++;
                last=Chronicles.Last(Region);
                Display(0);
            }
            else Done();
        }

        void Done()
        {
            if(restart!=null)
            {
                if(!confirm)
                {
                    confirm=true;
                    subtitle.text="Replace this checkpoint and start at round one?\nYour collection, diamonds and best score will stay.";
                    Caption(skip,"REPLACE");
                    sound(Cue.Click);
                    return;
                }
                finish=restart;
                close=restart=null;
            }
            if(finish==null) return;
            if(cinematic) opening.Close();
            else ui.root.SetActive(false);
            var after=finish;
            finish=null;
            after();
        }

        internal void Navigate(Keyboard k,Gamepad p)
        {
            if(close!=null)
            {
                if(k?.escapeKey.wasPressedThisFrame==true || p?.buttonEast.wasPressedThisFrame==true) Back();
                else if(k?.nKey.wasPressedThisFrame==true || p?.buttonWest.wasPressedThisFrame==true) Done();
                else if(k?.enterKey.wasPressedThisFrame==true || k?.spaceKey.wasPressedThisFrame==true ||
                    p?.buttonSouth.wasPressedThisFrame==true) Next();
                return;
            }
            if(!WaitForBattle && (k?.aKey.wasPressedThisFrame==true || p?.buttonWest.wasPressedThisFrame==true)) ToggleAuto();
            else if(k?.escapeKey.wasPressedThisFrame==true || p?.buttonEast.wasPressedThisFrame==true) Done();
            else if(k?.leftArrowKey.wasPressedThisFrame==true || p?.dpad.left.wasPressedThisFrame==true) Back();
            else if(k?.rightArrowKey.wasPressedThisFrame==true || k?.enterKey.wasPressedThisFrame==true ||
                k?.spaceKey.wasPressedThisFrame==true || p?.dpad.right.wasPressedThisFrame==true ||
                p?.buttonSouth.wasPressedThisFrame==true) Next();
        }

        float readTime;
        internal void Render(float width,float dt)
        {
            if(cinematic)
            {
                opening.Render(width,dt);
                if(autoplay && !WaitForBattle)
                {
                    readTime+=Mathf.Min(.2f,dt);
                    if(readTime>=duration) Next();
                }
                return;
            }
            var safe=Screen.safeArea;
            float unit=900f/Mathf.Max(1,Screen.height);
            var room=new Vector2(width-2*unit*Mathf.Max(safe.xMin,Screen.width-safe.xMax),
                900-2*unit*Mathf.Max(safe.yMin,Screen.height-safe.yMax));
            if(available!=room)
            {
                available=room;
                ui.dialog.sizeDelta=new Vector2(1600,900);
                ui.dialog.localScale=Vector3.one*Mathf.Min(room.x/1580,room.y/870);
            }
            if(close==null && !WaitForBattle)
            {
                if(autoplay) readTime+=Mathf.Min(.2f,dt);
                fill.rectTransform.localScale=new Vector3(Mathf.Clamp01(readTime/duration),1,1);
                if(readTime>=duration) { Next(); return; }
            }
            age+=dt;
            float t=Mathf.SmoothStep(0,1,age/.30f);
            fade.alpha=previous.gameObject.activeSelf?1:t;
            if(previous.gameObject.activeSelf)
            {
                picture.color=C(0xffffff,t);
                if(t>=1) { previous.gameObject.SetActive(false); previous.texture=null; }
            }
            float crop=.006f*Mathf.SmoothStep(0,1,age/7);
            picture.uvRect=new Rect(tileRect.x+crop,tileRect.y+crop,tileRect.width-2*crop,tileRect.height-2*crop);
        }
    }
}
