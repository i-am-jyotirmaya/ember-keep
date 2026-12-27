using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static UnityEngine.Mathf;
using static Emberkeep.GildedPanel;
using static Emberkeep.Inlay;

namespace Emberkeep
{
    // Uses the same screen-space camera, button sprites, and typefaces as the storybook.
    internal sealed partial class SkyAtlas
    {
        internal enum Tab { Map, Chapters, Forge, Watch, Shop, Daily }
        readonly GildedPanel ui;
        readonly SkyProgress progress;
        readonly Action<int,int> sail;
        readonly Action<int,bool,int> read;
        readonly Action back;
        readonly Action<Cue> play;
        readonly Button[] islands=new Button[9];
        readonly Button prev,next,action,alternate,readingButton;
        readonly TMP_Text kicker,title,body,objective,rewards,heading;
        readonly RawImage map,art,focus,rule;
        readonly Texture atlas,endings;
        readonly Texture2D seal,goalTick;
        readonly Material pendingGoal;
        readonly Inlay ink;
        readonly CampaignSave campaign;
        Tab tab;
        int index,gear,stage;
        internal Action<Action> ChapterBreak;
        internal int Selected => index;
        internal int SelectedStage => stage;
        bool library;
        bool veteran,confirmEnd,won,showEnd;
        string loot="";
        float opened;
        int Region => SkyRoute.Region(index);
        bool Unlocked => index<=progress.Next;
        internal bool EscortSelected { get; private set; }
        bool fromDaily;
        internal Tab DestinationTab => fromDaily?Tab.Daily:tab==Tab.Chapters?Tab.Map:tab;
        internal bool Confirming => confirmEnd || settingsPanel.root.activeSelf;
        internal bool HasParent => Confirming || tab==Tab.Chapters;

        internal SkyAtlas(Hud hud,SkyProgress progress,CampaignSave campaign,Action<int,int> sail,Action<int,bool,int> read,Action back,Action<Cue> play,KeeperStore store,Reminders reminders,ProgressBook outfits,Action<int> showSkin)
        {
            this.store=store;
            this.outfits=outfits;
            this.showSkin=showSkin;
            this.progress=progress;
            this.campaign=campaign;
            this.sail=sail;
            this.read=read;
            this.play=play;
            this.back=back;
            ink=hud.effects;
            ui=new GildedPanel(hud,"Sky atlas",false);
            seal=MakeSeal();
            goalTick=MakeSeal(true);
            pendingGoal=new Material(Resources.Load<Shader>("Emberkeep/PendingGoal"));
            hud.destroyCancellationToken.Register(()=>
            {
                UnityEngine.Object.Destroy(seal);
                UnityEngine.Object.Destroy(goalTick);
                UnityEngine.Object.Destroy(pendingGoal);
            });
            ui.dialog.sizeDelta=new Vector2(1540,846);
            var background=ui.root.transform.Find("Dimmer").GetComponent<RawImage>();
            background.texture=Resources.Load<Texture>("Emberkeep/Dusk");
            background.color=C(0x273253);
            atlas=Resources.Load<Texture>("Emberkeep/Archipelago");
            endings=Resources.Load<Texture>("Emberkeep/SkyEndings");
            void Plate(float x,float y,float width,float height,int color)
            {
                Box(ui.Art("Gold trim",null,0xb89255),x,y,width+5,height+5);
                Box(ui.Art("Enamel",null,color),x,y,width,height);
            }
            Plate(-280,-25,940,610,Ink);
            map=ui.Art("Floating islands",atlas);
            Box(map,-280,-25,940,610);
            art=ui.Art("Landscape",atlas);
            Box(art,-280,-25,940,610);
            focus=ui.Art("Selected island",ink.glow,Gold);
            Box(focus,0,0,320,125);
            for(int i=0;i<islands.Length;i++)
            {
                int id=i;
                var point=IslandPlace(i);
                islands[i]=Link("Island "+(i+1),()=>SelectIsland(id),point.x,point.y,290,74,29);
            }
            heading=Label("Heading",-283,319,930,64,40,Gold,true);
            Plate(487,-25,520,610,0x111938);
            rule=ui.Art("Inset rule",null,0x52628c);
            kicker=Label("Chapter",487,235,474,41,24,Aqua,true);
            title=Label("Name",487,176,474,70,41,Gold,true);
            body=Label("Story",487,40,454,162,28,White,false,true);
            objective=Label("Objective",487,-86,450,80,26,Aqua,false,true);
            rewards=Label("Rewards",487,-169,467,56,24,Gold,true,true);
            prev=Link("Previous",()=>Step(-1),285,-257,83,90,40);
            next=Link("Next",()=>Step(1),689,-257,83,90,40);
            action=Link("Set sail",Activate,487,-257,303,94,31,true);
            alternate=Link("Alternative",Secondary,487,-257,303,94,26);
            readingButton=Link("Reading",ReadSelection,487,323,515,74,30);
            IconAt(readingButton.transform,KeeperIcon.Book,-180,2,54);
            Type(readingButton.GetComponentInChildren<TMP_Text>(true),29,2,350,60,30);
            MakeShopTabs();
            MakeInfo();
            MakeCards();
            BuildTasks(hud,reminders);
        }

        static Vector2 IslandPlace(int region)
        {
            int row=region/3, column=row==1?2-region%3:region%3;
            return new Vector2(-580+column*300,-278+row*202);
        }

        TMP_Text Label(string name,float x,float y,float w,float h,float size,int color,bool bold,bool wrap=false)
        {
            var t=ui.Text(name,color,bold);
            Type(t,x,y,w,h,size,wrap);
            return t;
        }

        Button Link(string name,Action onClick,float x,float y,float w,float h,float size,bool gold=false)
        {
            var b=ui.Link(name,()=>{ play(Cue.Click); onClick(); },gold);
            Fit(b,x,y,w,h,size);
            return b;
        }

        static TMP_Text Select(Button b,string text,bool selected,bool locked=false)
        {
            var label=b.GetComponentInChildren<TMP_Text>(true);
            label.text=text;
            label.color=C(selected?Gold:locked?0xb2c4dc:White);
            b.targetGraphic.color=selected?C(0x83fdff):locked?C(0xa5acc6):Color.white;
            return label;
        }

        // Mipmapped checks for cards and goals, independent of font glyph support.
        static Texture2D MakeSeal(bool goal=false)
        {
            const int size=96;
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,true)
                {name=goal?"Goal tick":"Campaign seal",wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[size*size];
            var bend=new Vector2(-6,-14);
            float Stroke(Vector2 p,Vector2 tip)
            {
                var line=tip-bend;
                return (p-bend-line*Clamp01(Vector2.Dot(p-bend,line)/line.sqrMagnitude)).magnitude;
            }
            for(int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                var p=new Vector2(x-47.5f,y-47.5f);
                float radius=p.magnitude,t=(p.y+45)/90;
                Color color=goal?C(0x09392d):Color.Lerp(C(0x04514e),C(0x10a482),t);
                if(radius>37) color=goal?C(0x24cb74):Color.Lerp(C(0xe69832),C(0xfff4aa),t);
                if(radius>44) color=C(Ink,Clamp01(47-radius));
                if(Min(Stroke(p,new Vector2(-22,1)),Stroke(p,new Vector2(21,16)))<(goal?8:6.5f))
                    color=C(goal?0x55ff86:White);
                pixels[y*size+x]=color;
            }
            texture.SetPixels32(pixels);
            texture.Apply(true,true);
            return texture;
        }

        void SelectLevel(Button button,string text,bool selected,bool locked,bool cleared,bool small=false)
        {
            var label=Select(button,text,selected,locked);
            var mark=button.transform.Find("Cleared") as RectTransform;
            float size=small?28:36;
            // Chapter and stage buttons are reused when the player changes books.
            label.margin=cleared?new Vector4(size+6,0,0,0):Vector4.zero;
            if(cleared && !mark)
            {
                mark=ui.Art("Cleared",seal).rectTransform;
                mark.SetParent(button.transform,false);
                mark.anchorMin=mark.anchorMax=new Vector2(0,.5f);
                mark.anchoredPosition=new Vector2((small?10:14)+size*.5f,2);
                mark.sizeDelta=Vector2.one*size;
            }
            if(mark) mark.gameObject.SetActive(cleared);
            if(cleared && small && !selected) label.color=C(Aqua);
        }

        bool StageCleared(int id,int slot) => id<progress.Cleared ||
            id==progress.Cleared && slot<progress.StageIndex(id);

        internal void Open(int selected=-1,string reward="",bool victory=false,bool night=false,bool reading=false,int selection=-1,int hitRate=-1,bool escort=false,Tab? destination=null)
        {
            progress.Today(DateTime.Now,campaign.TutorialDone);
            accuracy=hitRate;
            taskPreview=previewReplay=false;
            index=selected>=0?selected:progress.Next;
            stage=selection>=0?selection:victory && !night?SkyRoute.Stages(index)-1:progress.StageIndex(index);
            library=reading;
            gear=-1;
            lastSelection=-1;
            veteran=false;
            loot=reward;
            opened=Time.unscaledTime;
            ui.root.SetActive(true);
            confirmEnd=false;
            fromDaily=false;
            EscortSelected=escort;
            tab=destination??(night?Tab.Watch:!library && selected>=0?Tab.Chapters:Tab.Map);
            won=victory;
            showEnd=won && SkyRoute.All[index].boss && !night;
            if(showEnd) play(index==SkyRoute.Count-1?Cue.Daybreak:Cue.Bell);
            Refresh();
        }

        // Reading and the wardrobe only hide the atlas. Keep the selection,
        // scroll offset and return path when coming back.
        internal void ReturnToSelection()
        {
            ui.root.SetActive(true);
            progress.Today(DateTime.Now,campaign.TutorialDone);
            Refresh();
        }

        internal void Close()
        {
            scroll.StopMovement();
            bookPanel.root.SetActive(false);
            settingsPanel.root.SetActive(false);
            ui.root.SetActive(false);
            infoStrip.gameObject.SetActive(true);
        }

        internal void Switch(Tab target)
        {
            EscortSelected=false;
            if(fromDaily) (index,stage)=beforePreview;
            fromDaily=false;
            bookPanel.root.SetActive(false);
            taskPreview=previewReplay=false;
            won=showEnd=confirmEnd=false;
            loot="";
            library=false;
            tab=target;
            Refresh();
        }

        void SelectIsland(int region,bool enter=true)
        {
            taskPreview=previewReplay=false;
            index=Clamp(progress.Next,SkyRoute.First(region),SkyRoute.First(region+1)-1);
            stage=progress.StageIndex(index);
            won=showEnd=false;
            loot="";
            if(enter && library) { read(region,false,-1); return; }
            if(enter) tab=Tab.Chapters;
            Refresh();
        }

        void Pick(int row,int slot)
        {
            taskPreview=previewReplay=false;
            int selected=SkyRoute.First(Region)+row;
            if(selected>=SkyRoute.First(Region+1)) return;
            if(slot>=0 && (selected>progress.Next || slot>progress.Furthest(selected))) return;
            EscortSelected=false;
            index=selected;
            stage=slot<0?progress.StageIndex(index):slot;
            won=showEnd=false;
            loot="";
            Refresh();
        }

        void PickEscort()
        {
            // Keep the neighboring chapter as the book anchor only. All
            // rewards, stages and stars for this tile belong to the escort.
            index=SkyRoute.BeforeEscort(Region);
            stage=SkyRoute.Stages(index)-1;
            EscortSelected=true;
            won=showEnd=taskPreview=previewReplay=false;
            loot="";
            Refresh();
        }

        void Step(int direction)
        {
            taskPreview=previewReplay=false;
            if(showEnd) return;
            if(tab==Tab.Map) { SelectIsland(Clamp(Region+direction,0,8),false); return; }
            if(tab==Tab.Chapters)
            {
                int anchor=SkyRoute.BeforeEscort(Region);
                if(EscortSelected)
                {
                    EscortSelected=won=false;
                    index=direction<0?anchor:anchor+1;
                    stage=direction<0?SkyRoute.Stages(index)-1:0;
                    loot="";
                    Refresh();
                    return;
                }
                int s=stage+direction;
                if(index==anchor && s==SkyRoute.Stages(index) || index==anchor+1 && s<0)
                {
                    PickEscort();
                    return;
                }
                if(s>=0 && s<SkyRoute.Stages(index)) stage=s;
                else if(index+direction>=0 && index+direction<SkyRoute.Count)
                {
                    index+=direction;
                    stage=direction<0?SkyRoute.Stages(index)-1:0;
                }
                won=false;
                loot="";
            }
            else if(tab==Tab.Forge) gear=(gear+direction+SkyProgress.Equipment.Length)%SkyProgress.Equipment.Length;
            else if(tab==Tab.Shop) ShopSlot=(ShopSlot+direction+ShopCount)%ShopCount;
            else if(progress.Watch==null && progress.Best>=20) veteran=!veteran;
            confirmEnd=false;
            Refresh();
        }

        void Refresh()
        {
            lastRevision=store.Revision;
            ui.dialog.gameObject.SetActive(tab!=Tab.Daily);
            if(tab==Tab.Daily)
            {
                if(!settingsPanel.root.activeSelf) ShowBook();
                return;
            }
            if(tab==Tab.Watch) reminders.Visited(Destination.Watch);
            if(tab==Tab.Chapters && !EscortSelected && index==progress.Next && stage==progress.StageIndex(index)) reminders.Visited(Destination.Stage);
            Type(rewards,487,-169,467,56,24,true);
            bool world=tab==Tab.Map,night=tab==Tab.Watch,chapter=tab==Tab.Chapters && !showEnd && !EscortSelected;
            foreach(var value in amounts) value.gameObject.SetActive(false);
            readingButton.gameObject.SetActive(!library && (world || chapter && !won));
            ShowShopTabs();
            Caption(readingButton,world?"READ ALL NINE BOOKS":"READ CHAPTER");
            map.gameObject.SetActive(world);
            art.gameObject.SetActive(night || showEnd);
            focus.gameObject.SetActive(world);
            // Pick a useful recipe once per visit. Refreshes and purchases must
            // leave the player's selection and gallery position alone.
            if(tab==Tab.Forge && gear<0) gear=ForgeOptions().first;
            Gallery();
            art.texture=showEnd?endings:atlas;
            art.uvRect=new Rect(.354f,.374f,.286f,.286f);
            art.color=C(0xc3ceff);
            if(showEnd)
            {
                int row=Region/3,col=Region%3;
                art.uvRect=new Rect(col/3f+.004f,(2-row)/3f+.004f,1f/3-.008f,1f/3-.008f);
                art.color=Color.white;
            }
            for(int i=0;i<islands.Length;i++) islands[i].gameObject.SetActive(world && !showEnd);
            Box(rule,487,chapter?157:132,430,2);
            Type(kicker,487,chapter?247:235,474,41,27);
            Type(title,487,chapter?199:176,474,70,41);
            Type(body,487,40,474,172,30,true);
            Type(objective,487,-86,450,80,26,true);
            bool arrows=!night || progress.Watch==null && progress.Best>=20;
            prev.gameObject.SetActive(arrows);
            next.gameObject.SetActive(arrows);
            Caption(prev,"<");
            Caption(next,">");
            prev.interactable=world?Region>0:tab!=Tab.Chapters || index>0 || stage>0;
            next.interactable=world?Region<8:tab!=Tab.Chapters || index<SkyRoute.Count-1 || stage+1<SkyRoute.Stages(index);
            Fit(action,487,-257,303,94,31);
            action.interactable=true;
            SetAlternate(null);
            switch(tab)
            {
                case Tab.Chapters when EscortSelected: EscortCard(); break;
                case Tab.Map: Map(); break;
                case Tab.Chapters: ChapterCard(); break;
                case Tab.Forge: Forge(); break;
                case Tab.Watch: Night(); break;
                case Tab.Shop: Shop(); break;
            }
            TaskLayout();
        }

        int AfterEscort => Min(index+1,progress.Next);

        void EscortCard()
        {
            var mission=SkyRoute.FlockEscort(Region);
            bool ready=progress.CanEscort(Region);
            bool cleared=progress.EscortGoals(Region)!=StarGoal.None;
            heading.text=$"BOOK {Region+1}"+Divider+SkyRoute.Islands[Region].ToUpperInvariant();
            kicker.text=won?"FLOCK SAVED":"OPTIONAL"+Divider+mission.Opponent.ToUpperInvariant();
            title.text=mission.title;
            body.text=won?"Marigold leads the flock to safety. The path ahead is clear.":mission.Objective;
            Type(body,487,65,454,126,29,true);
            Type(objective,487,-60,460,82,29,true);
            objective.text=!ready?$"Reach Book {Region+1} to unlock":won?loot:cleared?"Replay for 15 gold":"First win   +80 gold   +2 ore";
            rewards.text="";
            action.interactable=ready;
            string nextChapter=$"CHAPTER {AfterEscort-SkyRoute.First(Region)+1}";
            Caption(action,!ready?"LOCKED":won?nextChapter:cleared?"REPLAY ESCORT":"PLAY ESCORT");
            if(ready) SetAlternate(won?"REPLAY ESCORT":"GO TO "+nextChapter);
            StarGoals(index,true);
        }

        void ContinueAfterEscort()
        {
            if(Region==0 && campaign.CanResume && !campaign.InForge && campaign.Level==index+1)
                sail(-2,0);
            else Pick(AfterEscort-SkyRoute.First(Region),-1);
        }

        void SetAlternate(string label)
        {
            bool show=!string.IsNullOrEmpty(label);
            alternate.gameObject.SetActive(show);
            if(show) Caption(alternate,label);
            if(show) Fit(alternate,487,-165,424,69,25);
            rewards.gameObject.SetActive(!show);
        }

        void Map()
        {
            heading.text=library?"STORYBOOK"+Divider+"CHOOSE A BOOK":"CHOOSE A BOOK";
            for(int i=0;i<islands.Length;i++)
            {
                var name=SkyRoute.Islands[i];
                bool locked=SkyRoute.First(i)>progress.Cleared;
                SelectLevel(islands[i],$"{i+1}   {name}",i==Region,!library && locked,SkyRoute.First(i+1)<=progress.Cleared);
            }
            focus.rectTransform.anchoredPosition=IslandPlace(Region);
            var book=Chronicles.Books[Region];
            int first=SkyRoute.First(Region),count=SkyRoute.First(Region+1)-first;
            kicker.text=$"BOOK {Region+1}{Divider}{count} CHAPTERS"+(first+count<=progress.Cleared?Divider+"CLEARED":"");
            title.text=SkyRoute.Islands[Region];
            body.text=book[0].text;
            objective.text=library?$"{book.Length} illustrated pages":$"{Clamp(progress.Cleared-first,0,count)} of {count} chapters cleared";
            SetAlternate(library?"READ ALL NINE BOOKS":"READ THIS BOOK");
            Caption(action,library?"READ BOOK":"CHAPTERS");
            if(library) Info(KeeperIcon.Info,"STORY MODE","Read any book without changing your campaign progress.");
            else if(progress.Cleared==SkyRoute.Count)
                Info(KeeperIcon.Trophy,"ALL BOOKS COMPLETE","Replay any chapter or take the Night Watch.");
            else
            {
                int region=SkyRoute.Region(progress.Next);
                Info((KeeperIcon.Book,"SAVED PROGRESS"),(null,$"Book {region+1}"),
                     (null,$"Chapter {progress.Next-SkyRoute.First(region)+1}"),(null,$"Stage {progress.StageIndex(progress.Next)+1}"));
            }
        }

        void ChapterCard()
        {
            heading.text=$"BOOK {Region+1}"+Divider+SkyRoute.Islands[Region].ToUpperInvariant();
            var m=SkyRoute.Stage(index,stage);
            int stages=SkyRoute.Stages(index);
            if(showEnd)
            {
                heading.text="THE SHATTERED SKY"+Divider+"BOOK "+(Region+1);
                kicker.text=won?"BOOK COMPLETE":"BOOK ENDING";
                title.text=SkyRoute.Islands[Region];
                body.text=Region==0?SkyRoute.Endings[0]:Chronicles.Books[Region][Chronicles.Last(Region)].text;
                int total=0;
                for(int i=SkyRoute.First(Region);i<=index;i++) total+=progress.Stars(i);
                objective.text=$"Book stars    {total} of {3*(index+1-SkyRoute.First(Region))}\n"+
                    (Region==8?"Night Watch awaits.":"Next island"+Divider+SkyRoute.Islands[Region+1]);
                rewards.text=won?loot:"";
                StarGoals(index);
                Caption(action,won && Region<8?"NEXT BOOK":"WORLD MAP");
                prev.gameObject.SetActive(false);
                next.gameObject.SetActive(false);
                return;
            }
            bool crossing=stage+1<stages, ready=Unlocked && stage<=progress.Furthest(index);
            bool saved=index<8 && campaign.CanResume && index==campaign.Level;
            bool cleared=StageCleared(index,stage);
            int chapter=index-SkyRoute.First(Region)+1;
            bool multi=stages>1 && !won;
            if(multi) StageButtons(stages,chapter);
            string detail=SkyRoute.All[index].boss?Divider+"BOSS":cleared?Divider+"CLEARED":"";
            kicker.text=won?"CHAPTER COMPLETE":stage>0 && !string.IsNullOrEmpty(loot)?loot:
                $"CHAPTER {chapter}{Divider}MISSION {m.number}"+detail;
            title.text=m.title;
            Type(body,487,multi?14:60,474,multi?104:176,30,true);
            Type(objective,487,multi?-91:-83,474,100,28,true);
            body.text=m.story;
            objective.text=won?$"{progress.Cleared} of {SkyRoute.Count} chapters cleared":m.trial==Trial.Duel && !m.boss?m.fight.Label:
                m.Opponent+"\n"+m.Objective;
            rewards.text=won?loot:"";
            if(!Unlocked) Info(KeeperIcon.Lock,"CHAPTER LOCKED",$"Clear mission {index} to unlock this fight.");
            else if(!ready) Info(KeeperIcon.Lock,"STAGE LOCKED",$"Finish stage {stage} to unlock this fight.");
            else if(crossing && index>=progress.Cleared)
                Info((KeeperIcon.Info,"STAGE GOAL"),(null,cleared?"Replay this stage for gold.":"Win to save a checkpoint."),
                     (KeeperIcon.Star,"Earn stars in the final stage."));
            else StarGoals(index);
            if(!won)
            {
                bool bonus=crossing || index<progress.Cleared;
                if(saved)
                {
                    Type(body,487,68,474,158,30,true);
                    Type(objective,487,-49,474,72,26,true);
                    SetAlternate("PLAY FROM STAGE START");
                }
                ResourcesRow(saved?-108:-173,bonus?15:m.Gold,bonus?0:m.Ore);
            }
            Caption(action,won?(index==SkyRoute.Count-1?"WORLD MAP":progress.OfferEscort(index)?"CONTINUE":"NEXT CHAPTER"):
                !ready?"LOCKED":saved?"CONTINUE":cleared?"REPLAY":index==0 && !campaign.CanResume?"BEGIN STORY":stage>0?"NEXT STAGE":"TO BATTLE");
            action.interactable=ready;
        }

        internal (int first,int ready) ForgeOptions()
        {
            int first=-1,ready=0;
            for(int i=0;i<SkyProgress.Equipment.Length;i++)
            {
                var slot=(Gear)i;
                if(store.CanForge(slot))
                {
                    if(ready==0) first=i;
                    ready++;
                }
                else if(first<0 && progress.Rank(slot)<progress.Cap(slot) && progress.Cleared>=progress.Required(slot))
                    first=i;
            }
            return (Max(0,first),ready);
        }

        void Forge()
        {
            heading.text="PIP'S WORKSHOP";
            var slot=(Gear)gear;
            int rank=progress.Rank(slot),cap=progress.Cap(slot);
            bool full=rank>=cap;
            kicker.text=$"PERMANENT{Divider}RANK {rank} OF {cap}";
            title.text=SkyProgress.Equipment[gear];
            body.text=SkyProgress.Effects[gear];
            bool locked=!full && progress.Cleared<progress.Required(slot);
            bool pending=!string.IsNullOrEmpty(progress.Pending);
            bool ready=store.CanForge(slot);
            objective.text=full?"Fully upgraded":locked?$"Clear mission {progress.Required(slot)} to unlock":
                pending?"Updating inventory":ready?"Ready to forge":progress.CanCraft(slot)?
                "Connect to use purchased supplies":"Gather more materials";
            rewards.text="";
            if(!full) ResourcesRow(-162,progress.GoldCost(slot),progress.OreCost(slot),spending:true);
            Caption(action,full?"MAX RANK":locked?"LOCKED":rank>0?"UPGRADE":"CRAFT");
            action.interactable=ready;
            if(pending) Info(KeeperIcon.Info,"SHOP STATUS",store.Message);
            else if(!ready && progress.CanCraft(slot))
                Info(KeeperIcon.Info,"SHOP STATUS","Select Shop to reconnect.");
            else Info(KeeperIcon.Info,"FORGE TIP","Each rank adds this bonus in the campaign and Night Watch.");
        }

        void Night()
        {
            var run=progress.Watch;
            bool locked=!progress.WatchUnlocked;
            int wave=run?.wave??(veteran?11:1);
            heading.text=$"NIGHT WATCH{Divider}BEST WAVE {progress.Best}";
            kicker.text=locked?"AFTER BOOK 1":run==null?"NEW EXPEDITION":$"HEARTS    {run.health:0.#} OF 5";
            title.text="Wave "+wave;
            bool perk=run?.choosing==true;
            body.text="Hold the tower through endless waves. Pick a perk every 3 waves. Elites arrive every 5 and bosses every 10.";
            objective.text=locked?"Finish Book 1 (chapter 8) to unlock.":veteran && run==null?"Start with Powder, Rebound and Clockwork.":"Gear carries over. Perks last one run.";
            rewards.text="Gold each wave"+Divider+"Ore every 5";
            Caption(action,locked?"LOCKED":run==null?"BEGIN WATCH":"CONTINUE");
            action.interactable=!locked;
            if(run==null)
            {
                Info(KeeperIcon.Info,"WATCH TIP",progress.Best>=20?"Use the arrows to start at wave 1 or 11.":
                    "Clear wave 20 to unlock a wave 11 start.");
                return;
            }
            var m=SkyRoute.Wave(run.seed,wave);
            int stacks=0;
            foreach(int level in run.perks) stacks+=level;
            string perks=stacks==1?"1 perk":$"{stacks} perks";
            string boss=$"Next boss at wave {((wave+9)/10)*10}";
            if(won && !string.IsNullOrEmpty(loot))
                Info((KeeperIcon.Trophy,"WAVE CLEARED"),(null,loot),(null,perks),(null,boss));
            else Info((KeeperIcon.Shield,"CURRENT RUN"),(null,perks),(null,boss));
            body.text=m.fight.Label+"\n"+m.Objective;
            objective.text=perk?"Choose a perk for this run":$"{m.Gold} gold{Divider}{m.title}";
            if(perk)
            {
                SetAlternate(WatchRun.Describe(run.Offer(false)));
                Caption(action,WatchRun.Describe(run.Offer(true)));
                Fit(action,487,-257,456,90,27);
            }
            else
            {
                SetAlternate(confirmEnd?"KEEP RUN":"END RUN");
                if(confirmEnd)
                {
                    body.text="Abandon this run and its perks? Your rewards and best wave are safe.";
                    Caption(action,"ABANDON");
                }
            }
        }

        void Activate()
        {
            if(!action.interactable) return;
            switch(tab)
            {
                case Tab.Chapters when EscortSelected:
                    if(won) ContinueAfterEscort();
                    else sail(-3,Region);
                    break;
                case Tab.Map:
                    if(library) read(Region,false,-1);
                    else Switch(Tab.Chapters);
                    break;
                case Tab.Chapters:
                    if(won || showEnd)
                    {
                        void Continue()
                        {
                            if(won && progress.OfferEscort(index)) PickEscort();
                            else if(index<SkyRoute.Count-1)
                            {
                                index++;
                                stage=progress.StageIndex(index);
                                Switch(Tab.Chapters);
                            }
                            else Switch(Tab.Map);
                        }
                        if(won && ChapterBreak!=null) ChapterBreak(Continue);
                        else Continue();
                    }
                    else sail(index<8 && campaign.CanResume && index==campaign.Level?-2:index,stage);
                    break;
                case Tab.Forge:
                    if(!store.CanForge((Gear)gear)) { Refresh(); return; }
                    if(progress.NeedsMaterials((Gear)gear))
                        // Store revision refreshes the visible page, even if the
                        // player leaves the workshop while the debit is pending.
                        store.Spend((Gear)gear,()=>play(Cue.Reward));
                    else if(progress.Craft((Gear)gear)) play(Cue.Reward);
                    Refresh();
                    break;
                case Tab.Watch:
                    if(!progress.WatchUnlocked) return;
                    if(confirmEnd) { progress.EndWatch(); Switch(Tab.Watch); return; }
                    if(progress.Watch==null) progress.StartWatch(veteran);
                    LaunchWave(true);
                    break;
                case Tab.Shop: Buy(); break;
            }
        }

        void LaunchWave(bool left)
        {
            progress.Watch.Choose(left);
            progress.Save();
            sail(-1,0);
        }

        void ReadSelection()
        {
            if(tab==Tab.Map) read(0,true,-1);
            else if(tab==Tab.Chapters) read(Region,false,index-SkyRoute.First(Region));
        }

        void Secondary()
        {
            if(!alternate.gameObject.activeSelf)
            {
                if(readingButton.gameObject.activeSelf) ReadSelection();
                return;
            }
            if(tab==Tab.Map) read(library?0:Region,library,-1);
            else if(EscortSelected)
            {
                if(won) sail(-3,Region);
                else ContinueAfterEscort();
            }
            else if(tab==Tab.Chapters) sail(index,0);
            else if(tab==Tab.Shop) Restore();
            else if(progress.Watch.choosing) LaunchWave(false);
            else { confirmEnd=!confirmEnd; Refresh(); }
        }

        internal void Home()
        {
            if(Confirming) Back();
            else back();
        }

        internal void Back()
        {
            if(confirmEnd) { confirmEnd=false; Refresh(); }
            else if(settingsPanel.root.activeSelf) HideOverlay();
            else if(fromDaily) Switch(Tab.Daily);
            else if(tab==Tab.Chapters) Switch(Tab.Map);
            else back();
        }

        internal void Navigate(Keyboard keys,Gamepad pad,bool cancel)
        {
            if(Overlay)
            {
                if(cancel) Back();
                else if(bookPanel.root.activeSelf)
                {
                    if(ShowReminders && (keys?.rKey.wasPressedThisFrame==true || pad?.buttonNorth.wasPressedThisFrame==true))
                        ShowSettings();
                    else if(keys?.enterKey.wasPressedThisFrame==true || keys?.spaceKey.wasPressedThisFrame==true ||
                        pad?.buttonSouth.wasPressedThisFrame==true) FindFight();
                }
                return;
            }
            if(cancel) Back();
            else if(tab==Tab.Shop && keys?.sKey.wasPressedThisFrame==true) SelectGroup(ShopGroup.Skins);
            else if(tab==Tab.Shop && keys?.qKey.wasPressedThisFrame==true) CycleGroup(-1);
            else if(tab==Tab.Shop && (keys?.eKey.wasPressedThisFrame==true || pad?.buttonNorth.wasPressedThisFrame==true))
                CycleGroup(1);
            else if(readingButton.gameObject.activeSelf && (keys?.rKey.wasPressedThisFrame==true ||
                pad?.rightStickButton.wasPressedThisFrame==true)) ReadSelection();
            else if(tab==Tab.Map && (keys?.dKey.wasPressedThisFrame==true || pad?.buttonNorth.wasPressedThisFrame==true)) Switch(Tab.Daily);
            else if(replay.gameObject.activeSelf && (keys?.rKey.wasPressedThisFrame==true || pad?.buttonNorth.wasPressedThisFrame==true)) PreviewReplay();
            else if(keys?.leftArrowKey.wasPressedThisFrame==true || pad?.dpad.left.wasPressedThisFrame==true) Step(-1);
            else if(keys?.rightArrowKey.wasPressedThisFrame==true || pad?.dpad.right.wasPressedThisFrame==true) Step(1);
            else if(keys?.upArrowKey.wasPressedThisFrame==true || pad?.dpad.up.wasPressedThisFrame==true)
                MoveRow(-1);
            else if(keys?.downArrowKey.wasPressedThisFrame==true || pad?.dpad.down.wasPressedThisFrame==true)
                MoveRow(1);
            else if(keys?.digit2Key.wasPressedThisFrame==true || pad?.buttonWest.wasPressedThisFrame==true) Secondary();
            else if(keys?.enterKey.wasPressedThisFrame==true || keys?.spaceKey.wasPressedThisFrame==true ||
                pad?.buttonSouth.wasPressedThisFrame==true) Activate();
        }

        internal void Render(float width,float w,float h,float inset,float header)
        {
            // Center the content (y = -419..360) below Home and the balances.
            float scale=Min(1,Min((w-inset)/1530,(h-header)/800));
            ui.dialog.anchoredPosition=new Vector2(inset/2,30*scale-header/2);
            ui.dialog.localScale=Vector3.one*scale*SmoothStep(.97f,1,(Time.unscaledTime-opened)*6);
            if(Overlay)
            {
                var panel=settingsPanel.root.activeSelf?settingsPanel:bookPanel;
                panel.Resize(width);
                panel.dialog.localScale=Vector3.one*Min(1,Min((w-inset)/1140,(h-header)/846));
                panel.dialog.anchoredPosition=new Vector2(inset/2,-header/2);
            }
            focus.color=C(Gold,.8f+.2f*Sin(Time.unscaledTime*4));
            UpdateTasks();
            AnimateCard();
            UpdateStore();
        }
    }
}
