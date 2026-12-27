using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Authentication.PlayerAccounts;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Purchasing;

namespace Emberkeep
{
    [Serializable]
    internal sealed class StoreRequest
    {
        public string product,token,operation,player;
        public int gear=-1,rank,earnedGold,earnedOre,diamonds;
    }

    internal sealed class KeeperStore : IDisposable
    {
        readonly SkyProgress progress;
        StoreController store;
        string endpoint;
        bool ready,busy,disposed,signingIn;
        readonly HashSet<string> validating=new();
        internal string Message { get; private set; }="Purchases unavailable on this device.";
        internal int Revision { get; private set; }
        internal bool Busy => busy || validating.Count>0;
        internal bool Available => ready && !Busy;
        internal bool CanConnect => !ready && !Busy && endpoint!=null;
#if UNITY_ANDROID && EMBERKEEP_TEST_SHOP && !UNITY_EDITOR
        internal bool Testing => Application.identifier.EndsWith(".testshop",StringComparison.Ordinal);
#else
        internal bool Testing => Application.isEditor;
#endif
        internal bool Funding { get; private set; }
        bool offersAds;
        internal bool OffersAds
        {
            get=>offersAds;
            set { if(offersAds!=value) { offersAds=value; Revision++; } }
        }
        internal int OfferCount => Offer.All.Length-(OffersAds?0:1);
        internal int AvailableDiamonds => OwnershipKnown && string.IsNullOrEmpty(progress.Pending)?progress.Paid.diamonds:0;
        internal bool OwnershipKnown => Available && (Testing || AuthenticationService.Instance.IsAuthorized &&
            AuthenticationService.Instance.PlayerId==progress.Paid.player);

        // Local recipes stay available offline. A pending inventory debit
        // reserves its earned contribution until the store has resolved it.
        internal bool CanForge(Gear slot) => string.IsNullOrEmpty(progress.Pending) && progress.CanCraft(slot)
            && (!progress.NeedsMaterials(slot) || OwnershipKnown);

        internal KeeperStore(SkyProgress progress)
        {
            this.progress=progress;
            progress.Wallet.Store=this;
        }

        void Status(string status,bool processing=false)
        {
            Message=status;
            busy=processing;
            Revision++;
        }

        internal void Initialize(bool autoConnect=true)
        {
            if(Testing)
            {
                ready=true;
                Status("Simulated purchases only. Saved on this device.");
                return;
            }
            if(Application.platform!=RuntimePlatform.Android) return;
            var config=Resources.Load<TextAsset>("Emberkeep/PlayVerifier");
            if(!config || !Uri.TryCreate(config.text.Trim(),UriKind.Absolute,out var uri) || uri.Scheme!="https") return;
            endpoint=uri.AbsoluteUri;
            Status("Sign in to restore gear and use Google Play.");
            if(autoConnect) Connect(false);
        }

        internal async void Connect(bool interactive)
        {
            if(!CanConnect || disposed) return;
            try
            {
                Status("Connecting to the shop...",true);
                if(UnityServices.State!=ServicesInitializationState.Initialized) await UnityServices.InitializeAsync();
                if(disposed) return;
                var auth=AuthenticationService.Instance;
                if(!auth.IsAuthorized && auth.SessionTokenExists)
                {
                    try { await auth.SignInAnonymouslyAsync(); }
                    catch(RequestFailedException) { if(!interactive) throw; }
                }
                if(!auth.IsAuthorized)
                {
                    if(!interactive) { Status("Sign in to restore gear and use Google Play."); return; }
                    var account=PlayerAccountService.Instance;
                    if(!signingIn)
                    {
                        account.SignedIn+=SignedIn;
                        account.SignInFailed+=SignInFailed;
                        signingIn=true;
                    }
                    if(account.IsSignedIn) SignedIn();
                    else
                    {
                        Status("Finish signing in through your browser.",true);
                        await account.StartSignInAsync();
                    }
                    return;
                }
                await StartStore();
            }
            catch(Exception) { Offline(); }
        }

        async void SignedIn()
        {
            try
            {
                Status("Checking account...",true);
                await AuthenticationService.Instance.SignInWithUnityAsync(PlayerAccountService.Instance.AccessToken);
                await StartStore();
            }
            catch(Exception) { Offline(); }
        }

        void SignInFailed(RequestFailedException error) => Offline();

        async Task StartStore()
        {
            if(disposed) return;
            var player=AuthenticationService.Instance.PlayerId;
            if(!string.IsNullOrEmpty(progress.Paid.player) && progress.Paid.player!=player)
            {
                Status("Restore with the original player account.");
                return;
            }
            // Establish a verified session before exposing any real-money button.
            var balance=await Send(new StoreRequest());
            if(disposed) return;
            if(!string.IsNullOrEmpty(progress.Pending))
            {
                var spend=JsonUtility.FromJson<StoreRequest>(progress.Pending);
                if(spend.player!=player) throw new InvalidOperationException();
                balance=await Send(spend);
                if(disposed) return;
                progress.FinishSpend(spend,balance);
            }
            progress.SetBalance(balance);
            progress.CheckPass();
            if(store==null)
            {
                store=UnityIAPServices.StoreController(GooglePlay.Name);
                store.OnStoreConnected+=Fetch;
                store.OnStoreDisconnected+=Disconnected;
                store.OnProductsFetched+=Products;
                store.OnProductsFetchFailed+=ProductsFailed;
                store.OnPurchasesFetched+=Purchases;
                store.OnPurchasesFetchFailed+=PurchasesFailed;
                store.OnPurchasePending+=Pending;
                store.OnPurchaseConfirmed+=Confirmed;
                store.OnPurchaseDeferred+=Deferred;
                store.OnPurchaseFailed+=Failed;
            }
            using var digest=System.Security.Cryptography.SHA256.Create();
            var hash=digest.ComputeHash(System.Text.Encoding.UTF8.GetBytes(player));
            store.GooglePlayStoreExtendedService?.SetObfuscatedAccountId(BitConverter.ToString(hash).Replace("-","").ToLowerInvariant());
            if(store.GetConnectionState()==ConnectionState.Connected) Fetch();
            else await store.Connect();
        }

        void Fetch()
        {
            ready=false;
            Status("Loading Google Play prices...",true);
            // Keep the retired product registered for outstanding transactions only.
            var catalog=Offer.All.Select(p=>new ProductDefinition(p.id,p.type)).ToList();
            catalog.Add(new ProductDefinition("emberkeep.revive_supplies",ProductType.Consumable));
            store.FetchProducts(catalog);
        }

        void Products(List<Product> products) => store.FetchPurchases();
        void ProductsFailed(ProductFetchFailed failure) => Offline();
        void PurchasesFailed(PurchasesFetchFailureDescription failure) => Offline();
        void Disconnected(StoreConnectionFailureDescription failure) => Offline();
        void Offline()
        {
            ready=false;
            Status("Shop offline. Reconnect to check pending deliveries.");
        }

        void Purchases(UnityEngine.Purchasing.Orders orders)
        {
            ready=true;
            Status("Google Play connected.");
            foreach(var item in orders.PendingOrders) Pending(item);
            foreach(var item in orders.ConfirmedOrders)
                if(item.CartOrdered.Items().Any(c=>c.Product.definition.type==ProductType.NonConsumable)) Verify(item);
            if(orders.DeferredOrders.Count>0) Status("Waiting for payment approval.");
        }

        void Pending(PendingOrder order) => Verify(order);
        void Deferred(DeferredOrder order) => Status("Waiting for payment approval.");
        void Failed(FailedOrder order) => Status("Purchase cancelled or declined.");
        void Confirmed(Order order)
        {
            if(order is FailedOrder) Offline();
            else Status("Delivered to your inventory.");
        }

        async void Verify(Order order)
        {
            var token=order.Info.Google?.PurchaseToken;
            var items=order.CartOrdered.Items();
            if(items.Count!=1 || items[0].Quantity!=1 || string.IsNullOrEmpty(token)) { Offline(); return; }
            if(!validating.Add(token)) return;
            Status("Verifying with Google Play...");
            try
            {
                var result=await Send(new StoreRequest {token=token,product=items[0].CatalogListingId});
                if(disposed) return;
                progress.SetBalance(result);
                progress.CheckPass();
                if(order is PendingOrder paid) store.ConfirmPurchase(paid);
                else Status("Owned gear restored.");
            }
            catch(Exception) { Offline(); }
            finally { validating.Remove(token); Revision++; }
        }

        async Task<StoreBalance> Send(StoreRequest request)
        {
            var auth=AuthenticationService.Instance;
            if(!auth.IsAuthorized) throw new InvalidOperationException();
            using var post=UnityWebRequest.Post(endpoint,JsonUtility.ToJson(request),"application/json");
            post.SetRequestHeader("Authorization","Bearer "+auth.AccessToken);
            post.timeout=20;
            post.redirectLimit=0;
            try { await post.SendWebRequest(); }
            catch(Exception) when(post.responseCode is 400 or 409) { }
            // A rejected spend was never debited. Discard only a definitive rejection.
            // Retain the exact request on a timeout so reconnect can recover it.
            if(!disposed && !string.IsNullOrEmpty(request.operation) && post.responseCode is 400 or 409)
                progress.Pending="";
            if(post.result!=UnityWebRequest.Result.Success) throw new InvalidOperationException();
            var balance=JsonUtility.FromJson<StoreBalance>(post.downloadHandler.text);
            if(balance==null || balance.player!=auth.PlayerId || balance.crafted?.Length!=6 || balance.version<1)
                throw new InvalidOperationException();
            return balance;
        }

        internal string Price(int i)
        {
            if(!ready) return "";
            var offer=Offer.All[i];
            if(Testing) return offer.testPrice;
            var product=store.GetProductById(offer.id);
            return product?.availableToPurchase==true?product.metadata.localizedPriceString:"";
        }

        internal void Buy(int index)
        {
            if(index<0 || index>=OfferCount || !Available || progress.Owned((Goods)index) || string.IsNullOrEmpty(Price(index))) return;
            if(Testing)
            {
                var snapshot=progress.Paid;
                snapshot.player=Application.isEditor?"editor":"tablet-test";
                snapshot.version++;
                switch((Goods)index)
                {
                    case Goods.Mortar: snapshot.mortar=true; break;
                    case Goods.Shield: snapshot.shield=true; break;
                    case Goods.RemoveAds: snapshot.removeAds=true; break;
                    case Goods.Materials:
                        snapshot.gold=SkyProgress.AddSupplies(snapshot.gold,600);
                        snapshot.ore=SkyProgress.AddSupplies(snapshot.ore,14);
                        break;
                    case Goods.Guardian: snapshot.guardian=true; break;
                    case Goods.Pass: snapshot.pass=true; break;
                }
                progress.SetBalance(snapshot);
                progress.CheckPass();
                Status("Test item delivered. No payment taken.");
                return;
            }
            Status("Waiting for Google Play...",true);
            try { store.PurchaseProduct(store.GetProductById(Offer.All[index].id)); }
            catch(Exception) { Offline(); }
        }

        internal async void Restore()
        {
            if(!Available) return;
            if(Testing) { Status("Test inventory is saved on this device."); return; }
            Status("Checking purchases...",true);
            try
            {
                var result=await Send(new StoreRequest());
                if(disposed) return;
                progress.SetBalance(result);
                progress.CheckPass();
                store.FetchPurchases();
            }
            catch(Exception) { Offline(); }
        }

        internal void Spend(Gear gear,Action complete) => Spend(gear,0,ok=>{ if(ok) complete(); });
        internal void Fund(int amount,Action<bool> complete) => Spend(null,amount,complete);

        async void Spend(Gear? gear,int diamonds,Action<bool> complete)
        {
            if(!Available || !string.IsNullOrEmpty(progress.Pending)) { complete(false); return; }
            var request=new StoreRequest {player=progress.Paid.player,operation=Guid.NewGuid().ToString("N")};
            if(gear is Gear item)
            {
                if(!CanForge(item)) { complete(false); return; }
                request.gear=(int)item;
                request.rank=progress.Rank(item)+1;
                request.earnedGold=Math.Min(progress.EarnedGold,progress.GoldCost(item));
                request.earnedOre=Math.Min(progress.EarnedOre,progress.OreCost(item));
            }
            else
            {
                if(diamonds<=0 || diamonds>AvailableDiamonds) { complete(false); return; }
                request.diamonds=diamonds;
                Funding=true;
            }
            progress.Pending=JsonUtility.ToJson(request);
            Status("Updating inventory...",true);
            try
            {
                StoreBalance result;
                if(Testing)
                {
                    result=progress.Paid;
                    if(gear is Gear slot)
                    {
                        result.gold-=progress.GoldCost(slot)-request.earnedGold;
                        result.ore-=progress.OreCost(slot)-request.earnedOre;
                        result.crafted[(int)slot]=request.rank;
                    }
                    else result.diamonds-=diamonds;
                    result.version++;
                }
                else result=await Send(request);
                if(disposed) return;
                progress.FinishSpend(request,result);
                Status(Testing?"Test inventory updated.":"Inventory updated.");
            }
            catch(Exception)
            {
                Funding=false;
                Offline();
                if(!disposed) complete(false);
                return;
            }
            Funding=false;
            complete(true);
        }

        public void Dispose()
        {
            disposed=true;
            if(signingIn)
            {
                PlayerAccountService.Instance.SignedIn-=SignedIn;
                PlayerAccountService.Instance.SignInFailed-=SignInFailed;
            }
            if(store==null) return;
            store.OnStoreConnected-=Fetch;
            store.OnStoreDisconnected-=Disconnected;
            store.OnProductsFetched-=Products;
            store.OnProductsFetchFailed-=ProductsFailed;
            store.OnPurchasesFetched-=Purchases;
            store.OnPurchasesFetchFailed-=PurchasesFailed;
            store.OnPurchasePending-=Pending;
            store.OnPurchaseConfirmed-=Confirmed;
            store.OnPurchaseDeferred-=Deferred;
            store.OnPurchaseFailed-=Failed;
        }
    }
}
