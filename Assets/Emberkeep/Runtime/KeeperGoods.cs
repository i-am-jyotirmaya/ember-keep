using System;
using UnityEngine;
using UnityEngine.Purchasing;
using static UnityEngine.Mathf;

namespace Emberkeep
{
    internal enum Goods { Mortar, Shield, Materials, Guardian, Pass, RemoveAds }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal readonly struct Offer
    {
        internal readonly string id,title,description,testPrice;
        internal readonly ProductType type;
        Offer(string suffix,string title,string description,string price,bool repeat=false)
        {
            id="emberkeep."+suffix;
            this.title=title;
            this.description=description;
            testPrice=price;
            type=repeat?ProductType.Consumable:ProductType.NonConsumable;
        }

        internal static readonly Offer[] All={
            new("founders_forge","Founder's Forge","Unlock mortar rank 1 now. Adds 1 egg damage. Also craftable after mission 10.","$2.99"),
            new("guardian_shield","Guardian shield","Unlock shield rank 1 now. Recharge in 5.1 seconds. Also craftable after mission 20.","$4.99"),
            new("forge_materials","Smith's supplies","Gold and ore for permanent upgrades. Clear the required missions to unlock recipes.","$4.99",true),
            new("guardian_bundle","Guardian bundle","Raise mortar, shield and armor to at least rank 2. Includes 2 damage, 1.8s faster recharge and two half-heart blocks.","$9.99"),
            new("keeper_pass_s1","Keeper Pass","Earn these extras for each book you clear, including books you already finished.","$5.99"),
            new("remove_ads","Remove Automatic Ads","Permanently stops automatic ads. You can still choose Watch Ad for your first revive.","$2.99")
        };
    }

    // The server returns a complete account snapshot. Repeated callbacks replace the cache.
    [Serializable]
    internal sealed class StoreBalance
    {
        public string player;
        public int version,gold,ore,tokens,diamonds;
        public bool mortar,shield,guardian,pass,removeAds;
        public int[] crafted=new int[6];
    }

    internal sealed partial class SkyProgress
    {
        internal sealed partial class Profile
        {
            public StoreBalance purchases=new();
            public int passBooks,bonusTokens;
            public string pendingSpend;
            public bool boughtMaterials,walletImported;
            public int diamonds;
        }

        internal StoreBalance Paid => data.purchases??=new StoreBalance();
        internal Diamonds Wallet { get; private set; }

        // Import the old standalone purse once. All future local grants and
        // their claim markers live in the same serialized profile.
        void ImportWallet(int original)
        {
            // Cached balances predate some slots. Repair the local copy only,
            // before any wallet conversion can flush it. Keep the original once.
            var balance=Paid;
            if(balance.crafted?.Length!=6)
            {
                const string backup=Key+".beforeCraftRepair";
                if(persistent && PlayerPrefs.HasKey(Key) && !PlayerPrefs.HasKey(backup))
                    PlayerPrefs.SetString(backup,PlayerPrefs.GetString(Key));
                Array.Resize(ref balance.crafted,6);
            }
            Wallet=new Diamonds(data.walletImported?data.diamonds:original,_=>Save());
            data.walletImported=true;
            Wallet.Credit(3L*Math.Max(0,data.bonusTokens));
            data.bonusTokens=0;
            if(Paid.player=="editor" && Paid.tokens>0)
            {
                Paid.diamonds=(int)Math.Min(int.MaxValue,Paid.diamonds+3L*Paid.tokens);
                Paid.tokens=0;
            }
        }
        internal int Books => (Cleared+2)/10;
        internal int EarnedGold => data.gold;
        internal int EarnedOre => data.ore;
        internal bool NeedsMaterials(Gear slot) => GoldCost(slot)>data.gold || OreCost(slot)>data.ore;
        internal string Pending
        {
            get=>data.pendingSpend;
            set { data.pendingSpend=value; Save(); }
        }

        internal bool Owned(Goods goods) => goods switch {
            Goods.Mortar=>Rank(Gear.Mortar)>=1,
            Goods.Shield=>Rank(Gear.Shield)>=1,
            Goods.Guardian=>Rank(Gear.Mortar)>=2 && Rank(Gear.Shield)>=2 && Rank(Gear.Armor)>=2,
            Goods.Pass=>Paid.pass, Goods.RemoveAds=>Paid.removeAds,
            _=>false
        };

        // Receipts are display history only. Earned supplies and pass rewards
        // live outside Paid, so neither can mark a supply pack as purchased.
        internal bool Bought(Goods goods) => goods switch {
            Goods.Mortar=>Paid.mortar, Goods.Shield=>Paid.shield,
            Goods.Guardian=>Paid.guardian, Goods.Pass=>Paid.pass, Goods.RemoveAds=>Paid.removeAds,
            Goods.Materials=>data.boughtMaterials || Paid.gold>0 || Paid.ore>0,
            _=>false
        };

        int PaidRank(Gear slot)
        {
            int level=Paid.crafted[(int)slot];
            if(Paid.guardian && slot is Gear.Mortar or Gear.Shield or Gear.Armor) return Max(2,level);
            if(slot==Gear.Mortar && Paid.mortar || slot==Gear.Shield && Paid.shield) return Max(1,level);
            return level;
        }

        internal void SetBalance(StoreBalance balance)
        {
            if(balance==null || balance.crafted?.Length!=6 || string.IsNullOrEmpty(balance.player)) throw new ArgumentException();
            if(Paid.player==balance.player && balance.version<Paid.version) return;
            bool sameAccount=Paid.player==balance.player;
            data.boughtMaterials=balance.gold>0 || balance.ore>0 || sameAccount && Bought(Goods.Materials);
            data.purchases=balance;
            Save();
        }

        internal void FinishSpend(StoreRequest request,StoreBalance balance)
        {
            if(string.IsNullOrEmpty(Pending) || JsonUtility.FromJson<StoreRequest>(Pending).operation!=request.operation) return;
            if(request.gear>=0)
            {
                data.gold=Max(0,data.gold-request.earnedGold);
                data.ore=Max(0,data.ore-request.earnedOre);
            }
            else Wallet.Credit(request.diamonds>0?request.diamonds:Diamonds.Cost);
            data.pendingSpend="";
            SetBalance(balance);
            Save();
        }

        internal void CheckPass()
        {
            if(!Paid.pass || data.passBooks>=Books) return;
            int earned=Books-data.passBooks;
            data.gold=AddSupplies(data.gold,100*earned);
            data.ore=AddSupplies(data.ore,3*earned);
            Wallet.Credit(3L*earned);
            data.passBooks=Books;
            Save();
        }
    }
}
