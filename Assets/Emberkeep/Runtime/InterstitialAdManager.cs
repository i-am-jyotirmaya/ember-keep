using System;
using Unity.Services.LevelPlay;
using UnityEngine;

namespace Emberkeep
{
    internal sealed class BreakSchedule
    {
        internal int Duels, Impressions;
        internal bool Preview,Returning,Shown,WatchedThisDuel;
        internal float Seconds;
        internal bool Short => Impressions%3==2;
        internal bool Eligible => (Preview || Returning && Duels>=4 && Seconds>=360) && !WatchedThisDuel && !Shown;

        internal void RewardShown()
        {
            Seconds=0;
            Preview=false;
            WatchedThisDuel=true;
        }

        internal void BreakShown()
        {
            if(Shown) return;
            Shown=true;
            Impressions++;
            Seconds=0;
        }
    }

    internal sealed class InterstitialAdManager : IDisposable
    {
        readonly AdPanel panel;
        readonly string id;
        readonly bool shortAd,unityOnly;
        LevelPlayInterstitialAd ad;
        Action resume,impression;
        float retryAt;
        bool loaded,loading;

        internal InterstitialAdManager(string id,bool shortAd,AdPanel panel,bool unityOnly)
        {
            this.id=id;
            this.shortAd=shortAd;
            this.unityOnly=unityOnly;
            this.panel=panel;
        }

        internal void Tick()
        {
            if(panel.Local || loading || loaded || resume!=null || Time.realtimeSinceStartup<retryAt) return;
            retryAt=Time.realtimeSinceStartup+30;
            try
            {
                if(ad==null)
                {
                    ad=new LevelPlayInterstitialAd(id);
                    ad.OnAdLoaded+=Loaded;
                    ad.OnAdLoadFailed+=LoadFailed;
                    ad.OnAdDisplayed+=Displayed;
                    ad.OnAdClosed+=Close;
                    ad.OnAdDisplayFailed+=DisplayFailed;
                }
                loading=true;
                ad.LoadAd();
            }
            catch(Exception) { loading=false; }
        }

        internal void Show(Action shown,Action next)
        {
            if(panel.Local)
            {
                shown();
                panel.Test(false,shortAd,_=>next());
                return;
            }
            bool ready;
            try { ready=loaded && ad.IsAdReady(); }
            catch(Exception) { ready=false; }
            if(!ready) { loaded=false; next(); return; }
            loaded=false;
            resume=next;
            impression=shown;
            panel.Cover();
            try { ad.ShowAd(); }
            catch(Exception) { Close(null); }
        }

        void Loaded(LevelPlayAdInfo info)
        {
            loaded=!unityOnly || AdPrivacy.TestNetwork(info?.AdNetwork,info?.Revenue);
            loading=false;
            if(unityOnly) Debug.Log($"Chapter test load from {info?.AdNetwork}, accepted={loaded}");
        }
        void LoadFailed(LevelPlayAdError _) => loading=false;
        void Displayed(LevelPlayAdInfo _)
        {
            var shown=impression;
            impression=null;
            shown?.Invoke();
        }
        void DisplayFailed(LevelPlayAdInfo info,LevelPlayAdError error) => Close(info);
        void Close(LevelPlayAdInfo _)
        {
            if(resume==null) return;
            var next=resume;
            resume=impression=null;
            panel.Hide();
            next();
        }

        public void Dispose()
        {
            resume=impression=null;
            if(ad==null) return;
            ad.OnAdLoaded-=Loaded;
            ad.OnAdLoadFailed-=LoadFailed;
            ad.OnAdDisplayed-=Displayed;
            ad.OnAdClosed-=Close;
            ad.OnAdDisplayFailed-=DisplayFailed;
            ad.DestroyAd();
            ad=null;
        }
    }
}
