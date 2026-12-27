using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Emberkeep.GildedPanel;
using static Emberkeep.Inlay;

namespace Emberkeep
{
    internal sealed partial class SkyAtlas
    {
        readonly KeeperStore store;
        readonly ProgressBook outfits;
        readonly System.Action<int> showSkin;
        enum ShopGroup { Gear, Skins, Extras }
        readonly Button[] shopTabs=new Button[3];
        readonly int[] selections=new int[3];
        readonly Texture[] portraits=new Texture[ProgressBook.Skins.Length];
        ShopGroup group;
        TMP_Text shopStatus;
        RawImage featuredSkin,skinGem;
        int lastRevision;

        // Slots are local to a tab. Only platform offers map to store IDs.
        const int FirstExtra=(int)Goods.Pass;
        int ShopCount => group switch {
            ShopGroup.Skins=>portraits.Length,
            ShopGroup.Extras=>store.OfferCount-FirstExtra,
            _=>FirstExtra
        };
        internal int ShopSlot
        {
            get=>selections[(int)group];
            set=>selections[(int)group]=Mathf.Clamp(value,0,ShopCount-1);
        }
        Goods OfferAt(int slot) => (Goods)(slot+(group==ShopGroup.Extras?FirstExtra:0));
        internal Goods? SelectedOffer => group==ShopGroup.Skins?null:OfferAt(ShopSlot);

        void MakeShopTabs()
        {
            void Add(ShopGroup target,string label,int x,int w,KeeperIcon? icon)
            {
                var button=shopTabs[(int)target]=Link(label,()=>SelectGroup(target),x,325,w,78,31);
                Type(button.GetComponentInChildren<TMP_Text>(true),25,2,w-86,64,31);
                if(icon.HasValue) IconAt(button.transform,icon.Value,51-w/2,3,55);
                else ImageAt(button.transform,"Pip",Portrait(0),54-w/2,4,61,61);
            }
            Add(ShopGroup.Gear,"GEAR & SUPPLIES",-555,390,KeeperIcon.Chest);
            Add(ShopGroup.Skins,"SKINS",-216,254,null);
            Add(ShopGroup.Extras,"EXTRAS",63,254,KeeperIcon.Pass);
            shopStatus=Label("Shop status",487,322,515,67,31,Gold,true);
            featuredSkin=ui.Art("Featured skin",null);
            Box(featuredSkin,487,43,160,160);
            skinGem=IconAt(ui.dialog,KeeperIcon.Diamond,434,-163,50);
        }

        Texture Portrait(int id) => portraits[id]??=Resources.Load<Texture>($"Emberkeep/Outfits/V2/{id}_Portrait");

        void ShowShopTabs()
        {
            bool shop=tab==Tab.Shop;
            heading.gameObject.SetActive(!shop);
            shopStatus.gameObject.SetActive(shop);
            featuredSkin.gameObject.SetActive(shop && group==ShopGroup.Skins);
            skinGem.gameObject.SetActive(false);
            for(int i=0;i<shopTabs.Length;i++)
            {
                var button=shopTabs[i];
                button.gameObject.SetActive(shop);
                if(!shop) continue;
                bool selected=i==(int)group;
                var source=selected?action:readingButton;
                ((RawImage)button.targetGraphic).texture=((RawImage)source.targetGraphic).texture;
                var caption=button.GetComponentInChildren<TMP_Text>(true);
                caption.color=C(selected?Ink:White);
                if(caption.TryGetComponent<Shadow>(out var shadow)) shadow.enabled=!selected;
            }
            // Ad eligibility can change while the Extras tab is open.
            if(shop && ShopSlot>=ShopCount) ShopSlot=ShopCount-1;
        }

        void SelectGroup(ShopGroup target)
        {
            if(group==target) return;
            group=target;
            lastSelection=-1;
            Refresh();
        }

        void CycleGroup(int direction) =>
            shopTabs[((int)group+direction+shopTabs.Length)%shopTabs.Length].onClick.Invoke();

        // Set the preview before entering Shop so a shortcut renders the
        // requested item once, without invoking the purchase action.
        internal void SelectOffer(Goods offer)
        {
            group=(int)offer>=FirstExtra?ShopGroup.Extras:ShopGroup.Gear;
            ShopSlot=(int)offer-(group==ShopGroup.Extras?FirstExtra:0);
            selections[(int)ShopGroup.Skins]=outfits.Skin;
            lastSelection=-1;
        }

        void SkinTile(Card card,int id)
        {
            bool owned=outfits.HasSkin(id);
            var skin=ProgressBook.Skins[id];
            card.button.name=skin.name+" Button";
            card.item.texture=Portrait(id);
            card.item.uvRect=new Rect(0,0,1,1);
            card.glow.color=C(skin.scarf,.72f);
            card.name.text=skin.name.ToUpperInvariant();
            card.price.text=id==outfits.Skin?"Equipped":owned?"Owned":$"{ProgressBook.Price(id)} diamonds";
            card.price.color=C(owned?Mint:Gold);
            Badge(card,id==outfits.Skin,false);
            Stars(card,0,0,0);
        }

        void SkinDetails()
        {
            int id=ShopSlot,count=0;
            for(int i=0;i<portraits.Length;i++) if(outfits.HasSkin(i)) count++;
            bool owned=outfits.HasSkin(id);
            shopStatus.text=$"PIP SKINS{Divider}{count} OF {portraits.Length} OWNED";
            kicker.text=id==outfits.Skin?"EQUIPPED":owned?"IN YOUR COLLECTION":"AVAILABLE TO UNLOCK";
            title.text=ProgressBook.Skins[id].name;
            featuredSkin.texture=portraits[id];
            body.text="";
            Type(objective,487,-87,470,82,28,true);
            objective.text=owned?"Turn Pip and try the shield in the preview.":
                ProgressBook.Awards[id].task+" to unlock for free.";
            skinGem.gameObject.SetActive(!owned);
            Type(rewards,513,-164,104,55,39);
            rewards.text=owned?"":ProgressBook.Price(id).ToString();
            Caption(action,owned?"PREVIEW":"PREVIEW & BUY");
            Info(KeeperIcon.Diamond,"SKINS","Includes Pip’s outfit, cart, cannon, shield and effects.");
        }

        // A crafted item or a bundle can grant an unlock without buying its
        // standalone offer. Both prevent a duplicate purchase.
        string Receipt(Goods item) =>
            progress.Bought(item)?"BOUGHT":progress.Owned(item)?"OWNED":"";

        void OfferTile(Card card,Goods item)
        {
            var icon=item switch {
                Goods.Mortar=>KeeperIcon.Mortar, Goods.Shield=>KeeperIcon.Shield,
                Goods.RemoveAds=>KeeperIcon.Shield, Goods.Materials=>KeeperIcon.Chest,
                Goods.Guardian=>KeeperIcon.Bundle, _=>KeeperIcon.Pass
            };
            KeeperIcons.Set(card.item,icon);
            card.name.text=Offer.All[(int)item].title;
            string receipt=Receipt(item);
            bool owned=progress.Owned(item);
            string price=store.Price((int)item);
            card.price.color=C(receipt!=""?Mint:Gold);
            card.price.text=owned?receipt:receipt!=""?receipt+"    "+price:price!=""?price:"UNAVAILABLE";
            Badge(card,receipt!="",false);
            Stars(card,0,0,0);
        }

        void Shop()
        {
            prev.interactable=next.interactable=ShopCount>1;
            if(group==ShopGroup.Skins) { SkinDetails(); return; }
            shopStatus.text=store.Testing?"TEST SHOP"+Divider+"NO CHARGES":"BELLKEEPER'S SHOP";
            var item=OfferAt(ShopSlot);
            int product=(int)item;
            var offer=Offer.All[product];
            bool supply=offer.type==UnityEngine.Purchasing.ProductType.Consumable;
            bool have=progress.Owned(item);
            string receipt=Receipt(item);
            kicker.text=item==Goods.Pass?$"SEASON 1{Divider}{progress.Books} OF 9 BOOKS":
                supply?"SUPPLIES":"ONE-TIME UNLOCK";
            title.text=offer.title;
            body.text=offer.description;
            objective.text="";
            switch(item)
            {
                case Goods.Mortar:
                    objective.text=$"Mortar rank    {progress.Rank(Gear.Mortar)} of {progress.Cap(Gear.Mortar)}";
                    break;
                case Goods.Shield:
                    objective.text=$"Shield rank    {progress.Rank(Gear.Shield)} of {progress.Cap(Gear.Shield)}";
                    break;
                case Goods.Materials: ResourcesRow(-83,600,14); break;
                case Goods.Pass: ResourcesRow(-83,100,3,3); break;
            }
            string price=store.Price(product);
            Caption(action,store.CanConnect?"SIGN IN":have?receipt:store.Busy?"PLEASE WAIT":
                price==""?"UNAVAILABLE":(store.Testing?"TEST ":supply && receipt!=""?"BUY AGAIN ":"BUY ")+price);
            action.interactable=store.CanConnect || store.Available && !have && price!="";
            SetAlternate(store.Available && !store.Testing?"RESTORE PURCHASES":null);
            rewards.text="";
            Info(KeeperIcon.Info,"SHOP STATUS",store.Message);
        }

        void Buy()
        {
            if(group==ShopGroup.Skins) { showSkin(ShopSlot); return; }
            if(store.CanConnect) store.Connect(true);
            else store.Buy((int)OfferAt(ShopSlot));
            Refresh();
        }

        void Restore()
        {
            store.Restore();
            Refresh();
        }

        void UpdateStore()
        {
            if(lastRevision!=store.Revision) Refresh();
        }
    }
}
