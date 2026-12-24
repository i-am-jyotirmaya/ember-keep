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
        readonly Card[] cards=new Card[10];
        readonly Button[] stages=new Button[3];
        readonly TMP_Text[] balances=new TMP_Text[3],amounts=new TMP_Text[3];
        ScrollRect scroll;
        RawImage readIcon;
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
            balances[0]=Amount(ui.dialog,KeeperIcon.Gold,351,319,128);
            balances[1]=Amount(ui.dialog,KeeperIcon.Ore,539,319,106);
            balances[2]=Amount(ui.dialog,KeeperIcon.Diamond,706,319,90);
            for(int i=0;i<amounts.Length;i++) amounts[i]=Amount(ui.dialog,i==2?KeeperIcon.Diamond:(KeeperIcon)i,0,0,91);
            readIcon=IconAt(alternate.transform,KeeperIcon.Book,-152,2,48);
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
            r.anchoredPosition=new Vector2(i%2==0?-226:226,-Margin-CardHeight/2-i/2*RowStep);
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
            if(tab==Tab.Chapters) { Pick(i,-1); return; }
            if(tab==Tab.Forge) gear=i;
            else product=i;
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
            if(tab==Tab.Chapters)
            {
                var uv=card.crop;
                uv.size*=1-.04f*t;
                uv.center=card.crop.center;
                card.painting.uvRect=uv;
            }
            else card.item.rectTransform.localScale=Vector3.one*(1+.07f*t);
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
            int count=chapters?SkyRoute.First(Region+1)-first:tab==Tab.Shop?store.OfferCount:SkyProgress.Equipment.Length;
            int selected=chapters?index-first:tab==Tab.Shop?product:gear;
            bool newList=lastList!=tab || lastBook!=Region;
            float height=2*Margin+CardHeight+((count-1)/2)*RowStep;
            scroll.content.sizeDelta=new Vector2(0,height);
            if(newList || selected!=lastSelection)
            {
                scroll.StopMovement();
                float top=selected/2*RowStep;
                float bottom=top+CardHeight+2*Margin;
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
                if(!active) card.item.rectTransform.localScale=Vector3.one;
                card.border.color=C(active?Gold:Slate);
                card.back.color=C(active?0x14516a:0x182646);
                card.item.gameObject.SetActive(!chapters);
                card.glow.gameObject.SetActive(!chapters);
                card.tag.gameObject.SetActive(chapters);
                card.price.gameObject.SetActive(tab==Tab.Shop);
                card.name.color=C(active?Gold:White);
                if(chapters) ChapterTile(card,i,first+i,newList);
                else ItemTile(card,i);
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
            if(id!=index || load || animationEnd>0) card.painting.uvRect=card.crop;
            card.painting.color=locked && id!=index?C(0x99a5c4):Color.white;
            card.number.text=(i+1).ToString("D2");
            card.number.fontSizeMax=26;
            card.tag.color=C(mission.boss?0x982d48:Ink,.95f);
            Type(card.name,-57,-105,278,47,29);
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
            card.painting.uvRect=new Rect((i%3)*.333f+.02f,(i/3)*.333f+.05f,.29f,.23f);
            card.painting.color=C(0x525b82);
            Type(card.name,0,-53,400,46,33);
            if(forge)
            {
                var slot=(Gear)i;
                int rank=progress.Rank(slot),cap=progress.Cap(slot);
                KeeperIcons.Set(card.item,KeeperIcon.Mortar+i);
                card.name.text=SkyProgress.Equipment[i];
                Badge(card,rank>0,progress.Cleared<progress.Required(slot));
                if(progress.CanCraft(slot))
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
                float pitch=count==2?195:157;
                Fit(b,487+(s-(count-1)*.5f)*pitch,113,pitch-6,64,24);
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
