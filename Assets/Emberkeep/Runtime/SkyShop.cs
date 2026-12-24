using static Emberkeep.GildedPanel;
using static Emberkeep.Inlay;

namespace Emberkeep
{
    internal sealed partial class SkyAtlas
    {
        readonly KeeperStore store;
        int product,lastRevision;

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
            heading.text=store.Testing?"TEST SHOP"+Divider+"NO CHARGES":"BELLKEEPER'S SHOP";
            var offer=Offer.All[product];
            var item=(Goods)product;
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
            SetAlternate(store.Available?"RESTORE PURCHASES":null);
            rewards.text="";
            Info(KeeperIcon.Info,"SHOP STATUS",store.Message);
        }

        void Buy()
        {
            if(store.CanConnect) store.Connect(true);
            else store.Buy(product);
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
