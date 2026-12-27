#if UNITY_EDITOR || EMBERKEEP_CHECK
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Emberkeep
{
    internal static class AdPrivacyChecks
    {
        sealed class Recorder : IAdPrivacySink
        {
            internal readonly Dictionary<string,string> calls=new();
            public void Metadata(string key,string value) => calls[key]=value;
            public void Child(bool value) => calls["child"]=value.ToString();
            public void Consent(bool value) => calls["gdpr"]=value.ToString();
            public void OptOut(bool value) => calls["ccpa"]=value.ToString();
        }

        internal static void Run()
        {
            void Check(bool condition,string why)
            {
                if(!condition) throw new InvalidOperationException(why);
            }
            const long now=1900000000;
            var cfg=new AdSettings { mode="LocalTest",privacyRevision=1 };
            AdAccess Evaluate(PrivacyChoice c,bool certified=false) => AdPrivacy.Decide(c,cfg,now,true,false,certified);
            Check(Evaluate(null)==AdAccess.Off,"Pending privacy defaults");
            foreach(string bad in new[]{"", "{}", "{", "{\"age\":3,\"revision\":1,\"savedUtc\":1900000000}"})
                Check(PrivacyChoice.Read(bad,1,now)==null,"Invalid consent accepted");

            var unfinished=PrivacyChoice.Create(Audience.Unset,false,true,1,now);
            Check(PrivacyChoice.Read(JsonUtility.ToJson(unfinished),1,now)==null,"Unfinished age selection restored");
            const long tomorrow=now+86400;
            foreach(var age in new[]{Audience.Under18,Audience.Unknown,Audience.Adult})
            {
                // Prefer not to say and Decline Both are completed choices.
                var completed=PrivacyChoice.Create(age,false,true,1,now);
                var restored=PrivacyChoice.Read(JsonUtility.ToJson(completed),1,tomorrow);
                Check(restored?.age==age && !restored.consent && restored.doNotSell && restored.savedUtc==now,
                    $"Returning {age} choice lost or renewed");
                var access=AdPrivacy.Decide(restored,cfg,tomorrow,true,false,false);
                Check(access==(age==Audience.Adult?AdAccess.Contextual:AdAccess.Off),
                    $"Returning {age} eligibility changed");
            }

            var adult=PrivacyChoice.Create(Audience.Adult,true,false,1,now);
            string save=JsonUtility.ToJson(adult);
            Check(PrivacyChoice.Read(save,1,now).consent && PrivacyChoice.Read(save,2,now)==null &&
                  PrivacyChoice.Read(save,1,now+180L*86400)==null && PrivacyChoice.Read(save,1,now-1)==null,
                  "Stored choice revision, expiry or clock rollback");
            foreach(bool allow in new[]{true,false})
            foreach(bool optOut in new[]{true,false})
            {
                var c=PrivacyChoice.Create(Audience.Adult,allow,optOut,1,now);
                var sink=new Recorder();
                bool init=false;
                AdPrivacy.Start(sink,Evaluate(c),c,()=>
                {
                    Check(sink.calls.Count==6 && sink.calls["gdpr"]==(allow && !optOut).ToString() &&
                        sink.calls["ccpa"]==optOut.ToString() && sink.calls["child"]=="False" &&
                        sink.calls["is_deviceid_optout"]=="true","Adult initialization order");
                    init=true;
                });
                Check(init,"Missing initialization");
                AdPrivacy.Apply(sink,AdAccess.Off,PrivacyChoice.Create(Audience.Adult,false,true,1,now));
                Check(sink.calls["gdpr"]=="False" && sink.calls["ccpa"]=="True","Revocation");
            }

            var game=new AdSettings { mode="LevelPlayGameplayTest",privacyRevision=1,rewarded=true,automatic=true,
                androidAppKey="2ae262495",rewardedId="iue0x9b0mw8z9oiq",interstitialId="axazrupzp7ibc5oe" };
            AdAccess Gameplay(PrivacyChoice c) => AdPrivacy.Decide(c,game,now,true,false,false,true);
            Check(Gameplay(adult)==AdAccess.GameplayTest && Gameplay(null)==AdAccess.Off &&
                AdPrivacy.Decide(adult,game,now,true,false,false)==AdAccess.Off &&
                AdPrivacy.Decide(adult,game,now,false,false,false,true)==AdAccess.Off &&
                AdPrivacy.Decide(adult,game,now,true,true,false,true)==AdAccess.Off &&
                AdPrivacy.Decide(adult,game,now+180L*86400,true,false,false,true)==AdAccess.Off,
                "Gameplay requires adult Android development build");
            foreach(var age in new[]{Audience.Unknown,Audience.Under18,Audience.Unset})
                Check(Gameplay(PrivacyChoice.Create(age,true,false,1,now))==AdAccess.Off,"Protected gameplay");
            var recorder=new Recorder();
            bool initialized=false;
            AdPrivacy.Start(recorder,Gameplay(adult),adult,()=>initialized=recorder.calls["gdpr"]=="False" &&
                recorder.calls["ccpa"]=="True" && recorder.calls["is_deviceid_optout"]=="true" &&
                !recorder.calls.ContainsKey("is_test_suite"));
            Check(initialized,"Gameplay privacy before SDK init");
            game.releaseVerified=true;
            Check(Gameplay(adult)==AdAccess.Off,"Gameplay rejects release approval");
            game.releaseVerified=false;
            game.rewardedId="other";
            Check(Gameplay(adult)==AdAccess.Off && AdPrivacy.TestNetwork("UnityAds",0) &&
                !AdPrivacy.TestNetwork("UnityAds",.01) && !AdPrivacy.TestNetwork("unityads",null) &&
                !AdPrivacy.TestNetwork("ironSource",0) && !AdPrivacy.TestNetwork(null,0),"Gameplay unit and source");
            var preview=new BreakSchedule { Preview=true };
            Check(preview.Eligible,"Preview chapter");
            preview.RewardShown();
            preview.WatchedThisDuel=false;
            Check(!preview.Eligible,"Reward cancels accelerated preview");
            preview.Preview=true;
            preview.BreakShown();
            Check(!preview.Eligible,"No consecutive previews");

            cfg.mode="LevelPlayTest";
            const string testKey="abc123456";
            var test=new Recorder();
            int launched=0;
            foreach(var age in new[]{Audience.Unknown,Audience.Under18,Audience.Unset})
            {
                var protectedChoice=PrivacyChoice.Create(age,true,false,1,now);
                AdPrivacy.StartTest(test,protectedChoice,cfg,now,true,true,testKey,_=>launched++);
            }
            foreach(string key in new[]{null,"","editor!","wrong key","12345678901234567"})
                AdPrivacy.StartTest(test,adult,cfg,now,true,true,key,_=>launched++);
            Check(test.calls.Count==0 && launched==0 && Evaluate(adult)==AdAccess.Off &&
                !AdPrivacy.CanTest(adult,cfg,now,true,false) && !AdPrivacy.CanTest(adult,cfg,now,false,true) &&
                !AdPrivacy.CanTest(adult,cfg,now+180L*86400,true,true),"Test isolation");
            AdPrivacy.StartTest(test,adult,cfg,now,true,true,testKey,key=>
            {
                launched++;
                Check(test.calls["is_test_suite"]=="enable" && test.calls["gdpr"]=="False" &&
                    test.calls["ccpa"]=="True" && test.calls["is_deviceid_optout"]=="true" &&
                    key==testKey,"Missing test flags before init");
            });
            Check(launched==1,"Suite did not start");
            cfg.releaseVerified=true;
            Check(!AdPrivacy.CanTest(adult,cfg,now,true,true),"Test combined with release");
            cfg.releaseVerified=false;
            cfg.mode="Live";
            Check(!AdPrivacy.CanTest(adult,cfg,now,true,true),"Suite in release");
            cfg.androidAppKey="fixture";
            cfg.privacyUrl="https://example.invalid/privacy";
            Check(Evaluate(adult)==AdAccess.Off,"Live gates bypassed");
            cfg.sdkVerified=cfg.releaseVerified=cfg.privacyVerified=true;
            cfg.reviewUntilUtc=now+1;
            Check(Evaluate(adult)==AdAccess.Off,"Missing dependency list");
            cfg.reviewedChain="example:fixture:1";
            Check(Evaluate(adult)==AdAccess.Personalized,"Verified adult");
            Check(Evaluate(PrivacyChoice.Create(Audience.Adult,false,true,1,now))==AdAccess.Off,"Unverified contextual delivery");
            cfg.contextualVerified=true;
            cfg.familyDeliveryPermitted=cfg.familyInventoryVerified=true;
            cfg.familyInterstitialId="family";
            cfg.automatic=true;
            var review=new AdPrivacy.FamilyReview { sdkChain=cfg.reviewedChain,placement="family",
                evidence="test fixture",validUntilUtc=now+1,childCreativeReview=true,certifiedVersions=true,
                noTracking=true,closeWithinFiveSeconds=true };
            Check(review.Matches(cfg,now) && !review.Matches(cfg,now+1),"Review expiry");
            cfg.reviewedChain="example:fixture:2";
            Check(!review.Matches(cfg,now),"Changed SDK version was accepted");
            cfg.reviewedChain=review.sdkChain;

            foreach(var age in new[]{Audience.Under18,Audience.Unknown})
            {
                var c=PrivacyChoice.Create(age,true,false,1,now);
                var sink=new Recorder();
                Check(!c.consent && c.doNotSell && Evaluate(c)==AdAccess.Off,"Protected default");
                AdPrivacy.Start(sink,Evaluate(c),c,()=>throw new Exception("Unapproved SDK started"));
                Check(sink.calls.Count==0,"SDK touched before eligibility");
                cfg.familyDeliveryPermitted=false;
                Check(Evaluate(c,true)==AdAccess.Off,"Regional restriction");
                cfg.familyDeliveryPermitted=true;
                cfg.interstitialId="family";
                Check(Evaluate(c,true)==AdAccess.Off,"Reused adult inventory");
                cfg.interstitialId="adult";
                cfg.rewardedId="family";
                Check(Evaluate(c,true)==AdAccess.Off,"Reused adult reward unit");
                cfg.rewardedId="reward";
                cfg.automatic=false;
                Check(Evaluate(c,true)==AdAccess.Off,"SDK allowed without an eligible placement");
                cfg.automatic=true;
                int starts=0;
                AdPrivacy.Start(sink,Evaluate(c,review.Matches(cfg,now)),c,()=>
                {
                    Check(sink.calls.Count==6 && sink.calls["is_deviceid_optout"]=="true" &&
                        sink.calls["is_child_directed"]=="true" && sink.calls["Google_Family_Self_Certified_SDKS"]=="true" &&
                        sink.calls["child"]=="True" && sink.calls["gdpr"]=="False" && sink.calls["ccpa"]=="True",
                        "Unsafe family flags or ordering");
                    starts++;
                });
                Check(starts==1,"Verified contextual path");
            }
            cfg.reviewUntilUtc=now;
            Check(Evaluate(adult)==AdAccess.Off,"Expired live review");
        }
    }
}
#endif
