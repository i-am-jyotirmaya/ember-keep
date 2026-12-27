using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;
using static Emberkeep.GildedPanel;
using static Emberkeep.Inlay;

namespace Emberkeep
{
    internal sealed partial class SkyAtlas
    {
        const int CardWidth=436, CardHeight=278, RowStep=298, ViewHeight=610;
        const int Mint=0x7bffca, Slate=0x526993;
        const int Margin=(ViewHeight-RowStep-CardHeight)/2;
        readonly Card[] cards=new Card[11];
        readonly Button[] stages=new Button[3];
        readonly TMP_Text[] amounts=new TMP_Text[3];
        ScrollRect scroll;
        Tab lastList;
        int lastSelection=-1,lastBook=-1;
        float animationEnd;

        sealed class Card
        {
            internal Button button;
            internal RawImage border,back,painting,glow,item,tag,badge;
            internal TMP_Text name,number,price;
            internal Rect crop;
            internal readonly RawImage[] stars=new RawImage[3];
        }

        RawImage ImageAt(Transform parent,string name,Texture texture,float x,float y,float w,float h,int color=0xffffff)
        {
            var image=ui.Art(name,texture,color);
            image.rectTransform.SetParent(parent,false);
            Box(image,x,y,w,h);
            return image;
        }

        RawImage IconAt(Transform parent,KeeperIcon icon,float x,float y,float size)
        {
            var image=ImageAt(parent,icon.ToString(),null,x,y,size,size);
            KeeperIcons.Set(image,icon);
            return image;
        }

        TMP_Text Amount(Transform parent,KeeperIcon icon,float x,float y,float width)
        {
            var label=Label(icon+" count",x,y,width,50,31,White,true);
            label.transform.SetParent(parent,false);
            label.alignment=TextAlignmentOptions.Left;
            IconAt(label.transform,icon,-width*.5f-32,0,46);
            return label;
        }

        void MakeCards()
        {
            for(int i=0;i<amounts.Length;i++) amounts[i]=Amount(ui.dialog,i==2?KeeperIcon.Diamond:(KeeperIcon)i,0,0,91);
            for(int i=0;i<stages.Length;i++)
            {
                int slot=i;
                stages[i]=Link("Stage "+i,()=>Pick(index-SkyRoute.First(Region),slot),0,0,146,64,23);
                IconAt(stages[i].transform,KeeperIcon.Lock,-44,2,29);
            }

            RectTransform Group(Transform parent,string name)
            {
                var obj=new GameObject(name,typeof(RectTransform));
                obj.layer=ui.dialog.gameObject.layer;
                var rect=(RectTransform)obj.transform;
                rect.SetParent(parent,false);
                return rect;
            }
            var root=Group(ui.dialog,"Card gallery");
            Box(root,-280,-25,940,ViewHeight);
            scroll=root.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal=false;
            scroll.movementType=ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity=14;
            scroll.decelerationRate=.11f;
            var view=ImageAt(root,"Viewport",null,-13,0,914,ViewHeight);
            view.color=Color.clear;
            view.raycastTarget=true;
            view.gameObject.AddComponent<RectMask2D>();
            scroll.viewport=view.rectTransform;
            var content=scroll.content=Group(view.transform,"Cards");
            content.anchorMin=new Vector2(0,1);
            content.anchorMax=Vector2.one;
            content.pivot=new Vector2(.5f,1);
            for(int i=0;i<cards.Length;i++) cards[i]=MakeCard(content,i);

            var track=ImageAt(root,"Scroll track",null,453,0,26,ViewHeight-32,0x0a102a);
            track.raycastTarget=true;
            var bar=track.gameObject.AddComponent<Scrollbar>();
            var handle=ImageAt(track.transform,"Grip",null,0,0,0,0,Gold);
            handle.raycastTarget=true;
            handle.rectTransform.sizeDelta=new Vector2(-12,0);
            for(int i=-1;i<=1;i++) ImageAt(handle.transform,"Notch",null,0,i*7,9,3,0x926331);
            bar.targetGraphic=handle;
            bar.handleRect=handle.rectTransform;
            bar.direction=Scrollbar.Direction.BottomToTop;
            bar.navigation=new Navigation{mode=Navigation.Mode.None};
            scroll.verticalScrollbar=bar;
            scroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
        }

        Card MakeCard(RectTransform parent,int i)
        {
            var card=new Card();
            card.button=Link("Card "+i,()=>ChooseCard(i),0,0,CardWidth,CardHeight,30);
            var r=(RectTransform)card.button.transform;
            r.SetParent(parent,false);
            r.anchorMin=r.anchorMax=new Vector2(.5f,1);
            card.border=card.button.GetComponent<RawImage>();
            card.border.texture=null;
            card.back=ImageAt(r,"Enamel",null,0,0,428,270);
            card.painting=ImageAt(r,"Illustration",null,0,28,424,210);
            card.glow=ImageAt(r,"Halo",ink.glow,0,38,380,230);
            card.item=ImageAt(r,"Item",null,0,45,154,154);
            card.tag=ImageAt(r,"Number plate",ink.disc,-181,102,55,55,Ink);
            card.number=Label("Number",0,1,50,42,26,White,true);
            card.number.transform.SetParent(card.tag.transform,false);
            card.badge=ImageAt(r,"Status",seal,180,102,50,50);
            card.name=card.button.GetComponentInChildren<TMP_Text>(true);
            card.name.transform.SetAsLastSibling();
            card.price=Label("Price",0,-105,388,45,30,Gold,true);
            card.price.transform.SetParent(r,false);
            for(int star=0;star<3;star++) card.stars[star]=IconAt(r,KeeperIcon.Star,0,0,35);
            return card;
        }

        void ChooseCard(int i)
        {
            if(tab==Tab.Chapters)
            {
                if(i==SkyRoute.EscortSlot) PickEscort();
                else Pick(ChapterRow(i),-1);
                return;
            }
            if(tab==Tab.Forge) gear=i;
            else ShopSlot=i;
            Refresh();
        }

        void MoveRow(int direction)
        {
            if(showEnd) return;
            if(tab==Tab.Map) SelectIsland(Clamp(Region-direction,0,8),false);
            else if(tab==Tab.Watch) Step(direction);
            else
            {
                int row=lastSelection+2*direction;
                // The book finale is centered below the last pair of cards.
                if(tab==Tab.Chapters && row==SkyRoute.First(Region+1)-SkyRoute.First(Region)+1) row--;
                if(row>=0 && row<cards.Length && cards[row].button.gameObject.activeSelf)
                    ChooseCard(row);
            }
        }

        // Ease in on a new painting without moving the button's hit area.
        void AnimateCard()
        {
            if(lastSelection<0 || animationEnd<=0) return;
            var card=cards[lastSelection];
            float t=SmoothStep(0,1,1-(animationEnd-Time.unscaledTime)*4);
            if(t>=1) animationEnd=0;
            if(tab==Tab.Chapters && !EscortSelected)
            {
                var uv=card.crop;
                uv.size*=1-.04f*t;
                uv.center=card.crop.center;
                card.painting.uvRect=uv;
            }
            else card.item.rectTransform.localScale=Vector3.one*(1+.07f*t);
        }

        // Only the gallery has an extra slot. Chapter selection, save data
        // and story page offsets always use the original chapter numbers.
        static int ChapterRow(int slot) => slot>SkyRoute.EscortSlot?slot-1:slot;
        static int ChapterSlot(int row) => row>=SkyRoute.EscortSlot?row+1:row;

        // Keep the same card pool and hit targets when the gallery changes
        // between four rows of portraits, two rows of gear and one of extras.
        static void LayoutCard(Card card,int width,int height,bool skin)
        {
            bool tall=height>CardHeight;
            var rect=(RectTransform)card.button.transform;
            rect.sizeDelta=new Vector2(width,height);
            Box(card.back,0,0,width-8,height-8);
            card.painting.gameObject.SetActive(!skin);
            Box(card.painting,0,28,width-12,height-68);
            if(skin)
            {
                Box(card.item,-144,0,116,116);
                Box(card.glow,-140,0,168,122);
                Box(card.badge,180,0,44,44);
                Type(card.name,45,22,242,46,31);
                Type(card.price,45,-24,242,45,26);
                card.name.alignment=card.price.alignment=TextAlignmentOptions.Left;
                return;
            }
            int size=tall?254:154;
            Box(card.item,0,tall?62:45,size,size);
            Box(card.glow,0,38,width-56,tall?396:230);
            Box(card.badge,width/2-38,height/2-37,50,50);
            Type(card.price,0,34-height/2,388,45,30);
        }

        // Only scroll to a new selection. A price or delivery refresh must not
        // pull the player back to the top while browsing the other cards.
        void Gallery()
        {
            bool chapters=tab==Tab.Chapters;
            bool visible=!showEnd && (chapters || tab==Tab.Shop || tab==Tab.Forge);
            scroll.gameObject.SetActive(visible);
            foreach(var button in stages) button.gameObject.SetActive(false);
            if(!visible) { lastSelection=-1; return; }
            int first=SkyRoute.First(Region);
            int count=chapters?SkyRoute.First(Region+1)-first+1:tab==Tab.Shop?ShopCount:SkyProgress.Equipment.Length;
            int selected=chapters?(EscortSelected?SkyRoute.EscortSlot:ChapterSlot(index-first)):tab==Tab.Shop?ShopSlot:gear;
            bool newList=lastList!=tab || lastBook!=Region;
            bool skins=tab==Tab.Shop && group==ShopGroup.Skins;
            bool extras=tab==Tab.Shop && group==ShopGroup.Extras;
            // All Shop tabs fit without a scrollbar. Use both columns for
            // Keeper Pass when ad removal is unavailable on this account.
            scroll.viewport.anchoredPosition=tab==Tab.Shop?Vector2.zero:new Vector2(-13,0);
            int width=extras && count==1?888:CardWidth;
            int tile=skins?132:extras?ViewHeight-2*Margin:CardHeight;
            int pitch=skins?148:RowStep;
            float height=2*Margin+tile+((count-1)/2)*pitch;
            scroll.content.sizeDelta=new Vector2(0,height);
            if(newList || selected!=lastSelection)
            {
                scroll.StopMovement();
                float top=selected/2*pitch;
                float bottom=top+tile+2*Margin;
                float offset=newList?0:scroll.content.anchoredPosition.y;
                scroll.content.anchoredPosition=new Vector2(0,Clamp(offset,bottom-ViewHeight,top));
                animationEnd=Time.unscaledTime+.25f;
                lastSelection=selected;
                lastBook=Region;
                lastList=tab;
            }

            for(int i=0;i<cards.Length;i++)
            {
                var card=cards[i];
                card.button.gameObject.SetActive(i<count);
                if(i>=count) continue;
                bool active=selected==i;
                bool escort=chapters && i==SkyRoute.EscortSlot;
                var rect=(RectTransform)card.button.transform;
                if(rect.sizeDelta.x!=width || rect.sizeDelta.y!=tile) LayoutCard(card,width,tile,skins);
                rect.anchoredPosition=new Vector2(count==1 || chapters && i==count-1?0:i%2==0?-226:226,
                    -Margin-tile/2-i/2*pitch);
                if(!active) card.item.rectTransform.localScale=Vector3.one;
                card.border.color=C(active?Gold:Slate);
                card.back.color=C(active?0x14516a:0x182646);
                card.item.gameObject.SetActive(!chapters || escort);
                card.glow.gameObject.SetActive(!chapters || escort);
                card.tag.gameObject.SetActive(chapters && !escort);
                card.price.gameObject.SetActive(tab==Tab.Shop);
                card.name.color=C(active?Gold:White);
                if(escort) EscortTile(card);
                else if(chapters) ChapterTile(card,ChapterRow(i),first+ChapterRow(i),newList);
                else if(skins) SkinTile(card,i);
                else ItemTile(card,tab==Tab.Shop?(int)OfferAt(i):i);
            }
        }

        void Badge(Card card,bool done,bool locked)
        {
            card.badge.gameObject.SetActive(done || locked);
            if(done)
            {
                card.badge.texture=seal;
                card.badge.uvRect=new Rect(0,0,1,1);
            }
            else if(locked) KeeperIcons.Set(card.badge,KeeperIcon.Lock);
        }

        void Stars(Card card,int earned,int count,float x,StarGoal goals=StarGoal.None)
        {
            // A legacy two-star save knows the total but not the bonus.
            // Show just the pair, without assigning a pending slot.
            bool legacy=earned==2 && goals==StarGoal.Win;
            if(legacy) count=2;
            for(int s=0;s<3;s++)
            {
                var star=card.stars[s];
                star.gameObject.SetActive(s<count);
                star.rectTransform.anchoredPosition=new Vector2(x+(s-(count-1)*.5f)*37,-105);
                bool chapter=goals!=StarGoal.None;
                bool filled=chapter && !legacy?(goals&(StarGoal)(1<<s))!=0:s<earned;
                star.material=chapter && !filled?pendingGoal:null;
                star.color=filled?Color.white:chapter?C(0xb4bcc9,.78f):C(0x7cbaff,.65f);
            }
        }

        void EscortTile(Card card)
        {
            var goals=progress.EscortGoals(Region);
            bool locked=!progress.CanEscort(Region);
            card.button.name="Flock escort Button";
            int row=Region/3,col=row==1?2-Region%3:Region%3;
            card.painting.texture=atlas;
            card.painting.uvRect=new Rect(col/3f+.004f,row/3f+.004f,1f/3-.008f,1f/3-.008f);
            card.painting.color=C(locked?0x526290:0x92add7);
            card.glow.color=C(Gold,.85f);
            KeeperIcons.Set(card.item,KeeperIcon.Hen);
            Type(card.name,-56,-104,286,56,32);
            card.name.alignment=TextAlignmentOptions.Left;
            card.name.text="Flock escort";
            Badge(card,goals!=StarGoal.None,locked);
            Stars(card,progress.EscortStars(Region),3,143,goals);
        }

        void ChapterTile(Card card,int i,int id,bool load)
        {
            var mission=SkyRoute.All[id];
            bool locked=id>progress.Next;
            card.button.name=$"Chapter {i+1} Button";
            if(load)
            {
                var leaf=Chronicles.Books[Region][Chronicles.End(Region,i)];
                leaf.Paint(card.painting,424f/210);
                card.crop=card.painting.uvRect;
            }
            bool selected=!EscortSelected && id==index;
            if(!selected || load || animationEnd>0) card.painting.uvRect=card.crop;
            card.painting.color=locked && !selected?C(0x99a5c4):Color.white;
            card.number.text=(i+1).ToString("D2");
            card.number.fontSizeMax=26;
            card.tag.color=C(mission.boss?0x982d48:Ink,.95f);
            Type(card.name,-56,-104,286,56,32);
            card.name.alignment=TextAlignmentOptions.Left;
            card.name.text=mission.title;
            Badge(card,id<progress.Cleared,locked);
            Stars(card,progress.Stars(id),3,143,progress.Goals(id));
        }

        void ItemTile(Card card,int i)
        {
            bool forge=tab==Tab.Forge;
            card.button.name=(forge?"Slot ":"Offer ")+i+" Button";
            int hue=i switch {0=>0xf47735,1=>0x348fff,2=>0xdf5982,3=>0xe59b42,4=>0x39c1ac,_=>0x9058fc};
            card.glow.color=C(hue,.85f);
            card.painting.texture=atlas;
            var crop=new Rect((i%3)*.333f+.02f,(i/3)*.333f+.05f,.29f,.23f);
            if(!forge && group==ShopGroup.Extras)
            {
                // Preserve the island's proportions on the taller cards.
                var size=card.painting.rectTransform.sizeDelta;
                float ratio=size.x*atlas.height/(size.y*atlas.width);
                float w=Min(.29f,.29f*ratio),h=w/ratio;
                crop=new Rect((i%3+.5f)/3-w*.5f,(i/3+.5f)/3-h*.5f,w,h);
            }
            card.painting.uvRect=crop;
            card.painting.color=C(0x525b82);
            Type(card.name,0,86-((RectTransform)card.button.transform).sizeDelta.y/2,400,46,33);
            if(forge)
            {
                var slot=(Gear)i;
                int rank=progress.Rank(slot),cap=progress.Cap(slot);
                KeeperIcons.Set(card.item,KeeperIcon.Mortar+i);
                card.name.text=SkyProgress.Equipment[i];
                Badge(card,rank>0,progress.Cleared<progress.Required(slot));
                if(store.CanForge(slot))
                {
                    card.tag.gameObject.SetActive(true);
                    card.tag.color=C(0x007d6c);
                    card.number.fontSizeMax=40;
                    card.number.text="+";
                }
                Stars(card,rank,cap,0);
            }
            else OfferTile(card,(Goods)i);
        }

        void ResourcesRow(float y,int gold,int ore,int diamonds=0,bool spending=false)
        {
            int count=(gold>0?1:0)+(ore>0?1:0)+(diamonds>0?1:0);
            float x=527-(count-1)*75;
            void Show(TMP_Text label,int amount,int balance)
            {
                if(amount<=0) return;
                label.gameObject.SetActive(true);
                label.rectTransform.anchoredPosition=new Vector2(x,y);
                label.color=C(spending && balance<amount?0xff9480:White);
                label.text=(spending?"":"+")+amount;
                x+=150;
            }
            Show(amounts[0],gold,progress.Gold);
            Show(amounts[1],ore,progress.Ore);
            Show(amounts[2],diamonds,progress.Wallet.Balance);
        }

        void StageButtons(int count,int chapter)
        {
            for(int s=0;s<count;s++)
            {
                var b=stages[s];
                b.gameObject.SetActive(true);
                b.name=$"Chapter {chapter} Stage {s+1} Button";
                float pitch=count==2?220:159;
                Fit(b,487+(s-(count-1)*.5f)*pitch,112,pitch-6,80,28);
                bool locked=!Unlocked || s>progress.Furthest(index);
                b.interactable=!locked;
                SelectLevel(b,"Stage "+(s+1),s==stage,locked,StageCleared(index,s),true);
                var padlock=b.transform.Find("Lock");
                padlock.gameObject.SetActive(locked);
                if(locked)
                {
                    ((RectTransform)padlock).anchoredPosition=new Vector2(32-pitch/2,2);
                    b.GetComponentInChildren<TMP_Text>().margin=new Vector4(28,0,0,0);
                }
            }
        }
    }
}
