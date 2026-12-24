using System;
using Unity.Services.LevelPlay;
using UnityEngine;

namespace Emberkeep
{
    // Each impression has its own listeners. A delayed reward can never
    // satisfy the request for another defeat, even if auction IDs are empty.
    internal sealed class RewardedAdManager : IDisposable
    {
        readonly string id;
        readonly AdPanel panel;
        readonly Action impression;
        readonly bool unityOnly;
        RewardSlot current,previous;
        float retryAt;
        bool disposed;
        internal bool Showing { get; private set; }
        internal bool Ready => !disposed && !Showing && (panel.Local || current?.Ready==true);

        internal RewardedAdManager(string unit,AdPanel panel,Action impression,bool unityOnly)
        {
            id=unit;
            this.panel=panel;
            this.impression=impression;
            this.unityOnly=unityOnly;
        }

        internal void Tick()
        {
            if(disposed || panel.Local || Showing) return;
            if(current!=null && !current.Failed) return;
            if(Time.realtimeSinceStartup<retryAt) return;
            current?.Dispose();
            retryAt=Time.realtimeSinceStartup+30;
            try
            {
                current=new RewardSlot();
                current.Load(id,unityOnly);
            }
            catch(Exception) { current?.Dispose(); current=null; }
        }

        internal void Show(Action grant)
        {
            if(!Ready) return;
            Showing=true;
            if(panel.Local)
            {
                impression();
                panel.Test(true,false,completed=>{ Showing=false; if(completed) grant(); });
                return;
            }
            panel.Cover();
            var slot=current;
            slot.Play(impression,grant,()=>
            {
                Showing=false;
                panel.Hide();
                previous?.Dispose();
                previous=slot;
                current=null;
                retryAt=Time.realtimeSinceStartup+1;
            });
        }

        public void Dispose()
        {
            disposed=true;
            current?.Dispose();
            previous?.Dispose();
        }

        sealed class RewardSlot : IDisposable
        {
            LevelPlayRewardedAd ad;
            Action impression,grant,finish;
            bool rewarded,closed,loaded,unityOnly;
            internal bool Failed { get; private set; }
            internal bool Ready
            {
                get
                {
                    if(!loaded || Failed) return false;
                    try { return ad.IsAdReady(); }
                    catch(Exception) { Failed=true; return false; }
                }
            }

            internal void Load(string id,bool test)
            {
                unityOnly=test;
                ad=new LevelPlayRewardedAd(id);
                ad.OnAdLoaded+=Loaded;
                ad.OnAdLoadFailed+=LoadFailed;
                ad.OnAdDisplayed+=Displayed;
                ad.OnAdDisplayFailed+=DisplayFailed;
                ad.OnAdRewarded+=Reward;
                ad.OnAdClosed+=Close;
                ad.LoadAd();
            }

            internal void Play(Action shown,Action reward,Action done)
            {
                impression=shown;
                grant=reward;
                finish=done;
                try { ad.ShowAd(); }
                catch(Exception) { DisplayFailed(null,null); }
            }

            void Loaded(LevelPlayAdInfo info)
            {
                loaded=!unityOnly || AdPrivacy.TestNetwork(info?.AdNetwork,info?.Revenue);
                Failed=!loaded;
                if(unityOnly) Debug.Log($"Revive test load from {info?.AdNetwork}, accepted={loaded}");
            }
            void LoadFailed(LevelPlayAdError _) => Failed=true;
            void Displayed(LevelPlayAdInfo _)
            {
                var callback=impression;
                impression=null;
                callback?.Invoke();
            }
            void DisplayFailed(LevelPlayAdInfo info,LevelPlayAdError error)
            {
                grant=null;
                Close(info);
            }
            void Reward(LevelPlayAdInfo info,LevelPlayReward reward)
            {
                rewarded=true;
                Resolve();
            }
            void Close(LevelPlayAdInfo _)
            {
                if(closed) return;
                closed=true;
                finish?.Invoke();
                Resolve();
            }
            void Resolve()
            {
                if(!closed || !rewarded || grant==null) return;
                var callback=grant;
                grant=null;
                callback();
            }

            public void Dispose()
            {
                grant=finish=impression=null;
                if(ad==null) return;
                ad.OnAdLoaded-=Loaded;
                ad.OnAdLoadFailed-=LoadFailed;
                ad.OnAdDisplayed-=Displayed;
                ad.OnAdDisplayFailed-=DisplayFailed;
                ad.OnAdRewarded-=Reward;
                ad.OnAdClosed-=Close;
                ad.DestroyAd();
                ad=null;
            }
        }
    }
}
