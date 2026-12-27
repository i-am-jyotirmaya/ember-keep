using System;
using Unity.Services.LevelPlay;
using UnityEngine;

namespace Emberkeep
{
    internal enum Audience { Unset, Unknown, Under18, Adult }
    internal enum AdAccess { Off, Contextual, Personalized, Family, GameplayTest }

    [Serializable]
    internal sealed class PrivacyChoice
    {
        public Audience age;
        public bool consent,doNotSell;
        public int revision;
        public long savedUtc;

        internal static PrivacyChoice Create(Audience age,bool allow,bool optOut,int revision,long now)
        {
            bool adult=age==Audience.Adult;
            return new PrivacyChoice { age=age,consent=adult && allow,doNotSell=!adult || optOut,
                revision=revision,savedUtc=now };
        }

        internal bool Valid(int policy,long now) => revision==policy && policy>0 &&
            age is Audience.Unknown or Audience.Under18 or Audience.Adult &&
            savedUtc>0 && now>=savedUtc && now-savedUtc<180L*86400;

        internal static PrivacyChoice Read(string json,int policy,long now)
        {
            try
            {
                if(string.IsNullOrEmpty(json)) return null;
                var value=JsonUtility.FromJson<PrivacyChoice>(json);
                if(value==null || !value.Valid(policy,now) ||
                    json!=JsonUtility.ToJson(value)) return null;
                return Create(value.age,value.consent,value.doNotSell,policy,value.savedUtc);
            }
            catch(ArgumentException) { return null; }
        }
    }

    internal interface IAdPrivacySink
    {
        void Metadata(string name,string value);
        void Child(bool value);
        void Consent(bool value);
        void OptOut(bool value);
    }

    internal sealed class LevelPlayPrivacy : IAdPrivacySink
    {
        public void Metadata(string name,string value) => LevelPlay.SetMetaData(name,value);
        public void Child(bool value) => LevelPlayPrivacySettings.SetCOPPA(value);
        public void Consent(bool value) => LevelPlayPrivacySettings.SetGDPRConsent(value);
        public void OptOut(bool value) => LevelPlayPrivacySettings.SetCCPA(value);
    }

    internal static class AdPrivacy
    {
        internal static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        [Serializable]
        internal sealed class FamilyReview
        {
            public string sdkChain="",placement="",evidence="";
            public long validUntilUtc=0;
            public bool certifiedVersions=false,noTracking=false,childCreativeReview=false,closeWithinFiveSeconds=false;

            internal bool Matches(AdSettings config,long now) =>
                certifiedVersions && noTracking && childCreativeReview && closeWithinFiveSeconds &&
                validUntilUtc>now && !string.IsNullOrWhiteSpace(evidence) &&
                !string.IsNullOrWhiteSpace(sdkChain) && sdkChain==config.reviewedChain &&
                !string.IsNullOrWhiteSpace(placement) && placement==config.familyInterstitialId;
        }

        internal static FamilyReview Review()
        {
            var file=Resources.Load<TextAsset>("Emberkeep/FamilyReview");
            try { return file?JsonUtility.FromJson<FamilyReview>(file.text):null; }
            catch(ArgumentException) { return null; }
        }

        internal static AdAccess Decide(PrivacyChoice choice,AdSettings settings,long now,bool android,
            bool editor,bool familyCertified,bool development=false)
        {
            if(choice==null || !choice.Valid(settings.privacyRevision,now)) return AdAccess.Off;
            bool adult=choice.age==Audience.Adult;
            if(settings.GameplayTest)
                return adult && android && !editor && development && settings.ValidGameplayTest
                    ? AdAccess.GameplayTest : AdAccess.Off;
            bool test=settings.mode=="LocalTest" || editor && settings.mode=="EditorMock";
            if(!test && (!android || editor || settings.mode!="Live" || !settings.releaseVerified ||
                !settings.privacyVerified || !settings.sdkVerified || settings.reviewUntilUtc<=now ||
                string.IsNullOrWhiteSpace(settings.androidAppKey) || string.IsNullOrWhiteSpace(settings.reviewedChain) ||
                !Uri.TryCreate(settings.privacyUrl,UriKind.Absolute,out var uri) || uri.Scheme!="https"))
                return AdAccess.Off;
            if(!adult)
            {
                // Never fall through to the adult inventory, even for missing ages.
                return !test && settings.automatic && familyCertified && settings.familyDeliveryPermitted &&
                    settings.familyInventoryVerified && !string.IsNullOrWhiteSpace(settings.familyInterstitialId) &&
                    settings.familyInterstitialId!=settings.rewardedId && settings.familyInterstitialId!=settings.interstitialId &&
                    settings.familyInterstitialId!=settings.shortInterstitialId ? AdAccess.Family:AdAccess.Off;
            }
            if(choice.consent && !choice.doNotSell) return AdAccess.Personalized;
            return test || settings.contextualVerified?AdAccess.Contextual:AdAccess.Off;
        }

        // The dashboard must also force test creatives for every device.
        // Reject a reported paid bid. Even zero revenue cannot prove test delivery.
        internal static bool TestNetwork(string network,double? revenue) =>
            revenue==0 && string.Equals(network?.Replace(" ",""),"UnityAds",StringComparison.OrdinalIgnoreCase);

        internal static void Apply(IAdPrivacySink sdk,AdAccess access,PrivacyChoice choice)
        {
            bool family=access==AdAccess.Family || choice?.age!=Audience.Adult;
            bool personalized=!family && access==AdAccess.Personalized && choice.consent && !choice.doNotSell;
            sdk.Metadata("is_deviceid_optout","true");
            sdk.Metadata("is_child_directed",family?"true":"false");
            sdk.Metadata("Google_Family_Self_Certified_SDKS",family?"true":"false");
            sdk.Child(family);
            sdk.Consent(personalized);
            sdk.OptOut(family || choice.doNotSell || access==AdAccess.Off || access==AdAccess.GameplayTest);
        }

#if UNITY_EDITOR || DEBUG || EMBERKEEP_CHECK
        internal static bool CanTest(PrivacyChoice choice,AdSettings settings,long now,bool android,bool development)
            => android && development && settings.mode=="LevelPlayTest" && !settings.releaseVerified &&
               !settings.privacyVerified && !settings.sdkVerified && choice?.age==Audience.Adult &&
               choice.Valid(settings.privacyRevision,now);

        internal static bool TestKey(string key) => key!=null &&
            System.Text.RegularExpressions.Regex.IsMatch(key,@"\A[a-zA-Z0-9]{6,16}\z");

        internal static void StartTest(IAdPrivacySink sdk,PrivacyChoice choice,AdSettings settings,long now,
            bool android,bool development,string key,Action<string> initialize)
        {
            if(!CanTest(choice,settings,now,android,development) || !TestKey(key)) return;
            // Keep diagnostics non-personalized even for an adult who previously consented.
            Apply(sdk,AdAccess.Contextual,PrivacyChoice.Create(Audience.Adult,false,true,settings.privacyRevision,now));
            sdk.Metadata("is_test_suite","enable");
            initialize(key);
        }
#endif

        internal static void Start(IAdPrivacySink sdk,AdAccess access,PrivacyChoice choice,Action initialize)
        {
            if(access==AdAccess.Off || choice==null || (choice.age!=Audience.Adult && access!=AdAccess.Family)) return;
            Apply(sdk,access,choice);
            initialize();
        }
    }
}
