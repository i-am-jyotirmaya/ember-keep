#if UNITY_EDITOR || EMBERKEEP_CHECK
using System;
using UnityEngine;

namespace Emberkeep
{
    internal sealed partial class SkyProgress
    {
        internal static void CheckMonetization()
        {
            void Check(bool ok,string message)
            {
                if(!ok) throw new InvalidOperationException(message);
            }

            AdPrivacyChecks.Run();
            var book=new ProgressBook(false);
            foreach(string ranks in new[]{"null","[]","[0]","[1]","[1,0]","[1,0,2]","[1,0,2,0]",
                "[1,0,2,0,0]","[1,0,2,0,0,1]","[1,0,2,0,0,1,2]"})
            {
                string json=@"{""gold"":91,""walletImported"":true,""diamonds"":7,""pendingSpend"":""pending"",
                    ""purchases"":{""player"":""fixture"",""version"":9,""shield"":true,""removeAds"":true,
                    ""ore"":2,""crafted"":"+ranks+"}}";
                var repair=new SkyProgress(book,json);
                for(int load=0;load<2;load++)
                {
                    var duel=new Siege(null,7,repair.Wallet,0,repair);
                    Check(duel.Phase==Phase.Arrival && repair.Paid.crafted.Length==6 &&
                        repair.Rank(Gear.Mortar)==(ranks.StartsWith("[1")?1:0) &&
                        repair.Rank(Gear.Basket)==(ranks.StartsWith("[1,0,2")?2:0) &&
                        repair.Rank(Gear.Armor)==(ranks.StartsWith("[1,0,2,0,0,1")?1:0) && repair.Rank(Gear.Shield)==1 &&
                        repair.Paid.player=="fixture" && repair.Paid.version==9 && repair.Owned(Goods.RemoveAds) &&
                        repair.Gold==91 && repair.Ore==2 && repair.Pending=="pending" && repair.Wallet.Local==7,
                        "Cached inventory migration lost progress: "+ranks);
                    repair=new SkyProgress(book,JsonUtility.ToJson(repair.data));
                }
            }
            var legacy=new SkyProgress(book,@"{""purchases"":{""player"":""fixture"",""guardian"":true}}");
            Check(legacy.Rank(Gear.Armor)==2 && legacy.Rank(Gear.Basket)==0,"Legacy gear without slots");
            bool rejected=false;
            try { legacy.SetBalance(new StoreBalance { player="fixture",crafted=new int[5] }); }
            catch(ArgumentException) { rejected=true; }
            Check(rejected && legacy.Rank(Gear.Armor)==2,"Malformed remote balance replaced local state");
            var old=new Profile { bonusTokens=2,cleared=8 };
            old.purchases=new StoreBalance { player="pilot",version=2,pass=true,tokens=7 };
            var profile=new SkyProgress(book,JsonUtility.ToJson(old));
            Check(profile.Wallet.Local==12 && profile.data.bonusTokens==0 && profile.data.passBooks==1,
                "Local token conversion or pass grant incorrect");
            profile=new SkyProgress(book,JsonUtility.ToJson(profile.data));
            Check(profile.Wallet.Local==12,"Converted twice or credited cached server tokens");
            var request=new StoreRequest { player="pilot",operation="pending" };
            profile.Pending=JsonUtility.ToJson(request);
            var converted=new StoreBalance { player="pilot",version=3,diamonds=18,pass=true };
            profile.FinishSpend(request,converted);
            profile.FinishSpend(request,converted);
            Check(profile.Wallet.Local==15 && profile.Wallet.Balance==15,"Legacy recovery or offline balance");
#if UNITY_EDITOR
            // No billing service or persistent save is used by these fixtures.
            var supplies=new SkyProgress(book,@"{""cleared"":8,""gold"":80,""ore"":1,
                ""walletImported"":true,""diamonds"":0}");
            using var workshop=new KeeperStore(supplies);
            workshop.Initialize();
            Check(!workshop.CanForge(Gear.Basket) && supplies.Wallet.Balance==0,"Unfunded recipe or wallet");
            workshop.Buy((int)Goods.Materials);
            Check(workshop.CanForge(Gear.Basket) && supplies.Gold==680 && supplies.Ore==15,
                "Supplies missing or double counted");
            int crafts=0;
            workshop.Spend(Gear.Basket,()=>crafts++);
            Check(crafts==1 && supplies.Rank(Gear.Basket)==1 && supplies.Gold==560 && supplies.Ore==13 &&
                supplies.EarnedGold==0 && supplies.EarnedOre==0 && string.IsNullOrEmpty(supplies.Pending),
                "Mixed craft did not debit 120 gold and 2 ore exactly once");
            var restored=new StoreBalance { player="editor",version=6,gold=450,ore=8,diamonds=7,pass=true };
            restored.crafted[(int)Gear.Basket]=1;
            for(int i=0;i<2;i++)
            {
                supplies.SetBalance(restored);
                supplies.CheckPass();
            }
            supplies.SetBalance(new StoreBalance { player="editor",version=5,gold=4000,ore=300,diamonds=80 });
            Check(supplies.Gold==550 && supplies.Ore==11 && supplies.Wallet.Balance==10,
                "Repeated restore or stale callback changed totals");
            supplies.Pending="in flight";
            Check(!workshop.CanForge(Gear.Carriage) && supplies.Wallet.Balance==3,
                "Pending debit allowed another craft or exposed store diamonds");
            supplies.Pending="";
            Check(workshop.CanForge(Gear.Carriage) && supplies.Wallet.Balance==10,"Inventory did not recover");
            var maxed=new SkyProgress(book,@"{""gold"":2147483647,""ore"":2147483647,
                ""walletImported"":true,""diamonds"":2147483647,""cleared"":8}");
            using var high=new KeeperStore(maxed);
            high.Initialize();
            high.Buy((int)Goods.Materials);
            high.Buy((int)Goods.Pass);
            Check(maxed.Gold==int.MaxValue && maxed.Ore==int.MaxValue && maxed.Wallet.Balance==int.MaxValue,
                "Large balance wrapped on delivery");
            var local=new SkyProgress(book);
            using var test=new KeeperStore(local);
            test.Initialize();
            Check(test.Testing && !test.CanConnect && test.Available,"Simulation connected to billing");
            for(int i=0;i<test.OfferCount;i++)
            {
                Check(test.Price(i)!="","Missing test price");
                test.Buy(i);
            }
            var reopened=new SkyProgress(book,JsonUtility.ToJson(local.data));
            Check(reopened.Owned(Goods.Guardian) && reopened.Owned(Goods.Pass) &&
                reopened.Gold==600 && reopened.Ore==14,"Simulated inventory was lost on restart");
            using var shop=new KeeperStore(profile);
            shop.Initialize();
            Check(shop.OfferCount==5 && profile.Wallet.Balance==33,"Store eligibility or balance");
            bool funded=false;
            profile.Wallet.Pay(18,ok=>funded=ok && profile.Wallet.Spend(18));
            Check(funded && profile.Wallet.Local==0 && profile.Paid.diamonds==15,"Split wallet spend");
            shop.Buy((int)Goods.RemoveAds);
            Check(!profile.Paid.removeAds,"Hidden product purchased");
            shop.OffersAds=true;
            shop.Buy((int)Goods.RemoveAds);
            int version=profile.Paid.version;
            shop.Buy((int)Goods.RemoveAds);
            shop.Restore();
            Check(profile.Owned(Goods.RemoveAds) && profile.Paid.version==version,"Duplicate purchase or lost entitlement");
            profile.SetBalance(new StoreBalance {player="editor",version=version+1});
            Check(!profile.Owned(Goods.RemoveAds),"Refund left active entitlement");
#endif
            var schedule=new BreakSchedule { Duels=4,Seconds=360 };
            Check(!schedule.Eligible,"Ad in first session");
            schedule.Returning=true;
            schedule.Duels=3;
            Check(!schedule.Eligible,"Ad in first three duels");
            schedule.Duels++;
            schedule.Seconds=359;
            Check(!schedule.Eligible,"Early automatic ad");
            schedule.Seconds++;
            Check(schedule.Eligible && !schedule.Short,"Skipped first eligible break");
            schedule.RewardShown();
            Check(!schedule.Eligible && schedule.Seconds==0,"Stacked after rewarded ad");
            schedule.Seconds=360;
            Check(!schedule.Eligible,"Break after revive in same duel");
            schedule.WatchedThisDuel=false;
            schedule.Impressions=2;
            Check(schedule.Eligible && schedule.Short,"Third ad rotation");
            schedule.BreakShown();
            schedule.BreakShown();
            schedule.Seconds=360;
            Check(!schedule.Eligible && schedule.Impressions==3,"Session cap or duplicated impression");

            foreach(bool watch in new[]{true,false})
            {
                var wallet=new Diamonds(60);
                var game=new Siege((g,d,p)=>HitPart.Miss,42,wallet);
                game.SetRail(.05f,.95f);
                for(int i=0;i<5;i++)
                {
                    for(int j=0;j<6000 && game.Phase!=Phase.Defeat;j++) game.Step(.01f,default);
                    bool reward=watch && i==0;
                    int expected=reward?0:3*(i+1-(watch?1:0));
                    int before=wallet.Balance;
                    Check(game.CanWatch==(i==0) && (i==0 || !game.Revive(true)),"Ad offered too late");
                    Check(game.Revive(reward) && !game.Revive() && game.Health==3 && game.ReviveCount==i+1 &&
                        wallet.Balance==before-expected && game.RevivePrice==3*(i+2-(watch?1:0)),"Revive price or duplicate grant");
                }
            }
        }
    }
}
#endif
