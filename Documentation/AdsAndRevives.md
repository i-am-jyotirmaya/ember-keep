# Emberkeep Android ads, privacy and revives

[Android test APK](../Builds/Android/Emberkeep-Preview.apk) · [Ad configuration](../Assets/Emberkeep/Resources/Emberkeep/Ads.json) · [Families review](../Assets/Emberkeep/Resources/Emberkeep/FamilyReview.json) · [Shop setup](ShatteredSky.md#enabling-real-purchases)

**Default mode is `LocalTest`.** The game shows offline test cards to eligible adults. They earn no revenue and send no ad requests. The offline APK excludes the native LevelPlay bridge, mediation, Unity Ads and advertising ID client. Unity Editor purchases are simulated. Android purchases are unavailable until the verifier and Google Play setup are complete. Keep the test APK off production tracks.

## LevelPlay gameplay test on Android

Install the [gameplay test APK](../Builds/Android/Emberkeep-GameplayAds.apk) on an isolated ARM64 Android test device. The previously built APK shares the original preview package and save files. The Play internal release has its own package and save files. Never distribute this development build. It uses the actual network and unit IDs below. It cannot check the dashboard remotely. **Both LevelPlay units are paused. Keep the all-devices test override enabled.** The release approvals remain off. Retire test builds before changing the override or adding demand sources.

1. On a fresh adult test profile complete the privacy screen. Choose **Offline** for local sample ads, an accelerated chapter break and no network initialization. **Play Without Ads** skips both formats. Under-18 and unknown profiles never enter this test.
2. For network QA, first confirm with Unity that forced test mode covers bidding on Game ID 800553429 with device ID opt-out, and that the previous impression was classified as test. [LevelPlay device targeting](https://docs.unity.com/en-us/grow/levelplay/sdk/unity/integration-testing) normally requires an advertising ID. This build deliberately suppresses it. Keep both units paused pending confirmation. Once confirmed, verify the sole bidder and override, resume both units for a controlled test and choose **Network**. Test mode forces personalization off and sale/sharing opt-out. The final build rejects any other source and any missing or nonzero reported revenue at load. [AdInfo revenue](https://docs.unity.com/en-us/grow/levelplay/sdk/unity/levelplay-listener-adinfo-integration) provides an extra check. It cannot establish test classification. If absent, the ad is skipped. Pause both units afterwards.
3. Choose **Next Win** to bypass the returning-session, duel-count and timer requirements for a chapter transition. Win a chapter and choose the forge upgrade or continue from its completed chapter card. A missing ad must never block progress. **Normal Pacing** uses the six-minute schedule. Both respect Remove Automatic Ads and the once-per-session limit.
4. In a separate run lose a duel with hens left. Complete **Watch Ad** and close the test creative. Verify a single revive. The next defeat should offer three diamonds and no ad. A displayed rewarded ad cancels the accelerated break. Never interact with an unlabeled or unexpected ad.
5. To rebuild, open the project in Unity on Android and run `python3 Tools/build_gameplay_ads.py`. The script imports the [gameplay profile](../Tools/LevelPlayGameplayTest.json) temporarily, builds the development APK, restores the original resource and audits the packaged IDs, native components and permissions. Do not edit the resource during the build.

### Gameplay observations

An isolated Android emulator loaded both placements from Unity Ads. Using a temporary low-health checkpoint, [the first defeat](LevelPlay/FirstDefeat.png) offered Watch Ad or three diamonds. Completing the network ad and closing the end cards [returned the player with three hearts](LevelPlay/Revived.png) and all three diamonds. [The next defeat](LevelPlay/SecondDefeat.png) offered a three-diamond revive and no ad. The ad opened Google Play without an install or sign-in. The creative lacked a visible test label despite the dashboard override. Billing classification remains unconfirmed. Further network displays stopped before the chapter transition. These network observations predate the stricter revenue check and the offline option.

On the final APK, using [Offline](LevelPlay/GameplayTest.png) at a campaign forge checkpoint produced [one chapter break](LevelPlay/ForgeBreak.png) after selecting Fast Reload. The saved test impression count was one and the game [continued to Chapter 2](LevelPlay/AfterForgeBreak.png). The network interstitial was loaded in the earlier build and displayed separately in the standalone test suite. In-game network display and close still need a controlled retest.

## Standalone LevelPlay test suite

Use the separate [LevelPlay Suite development APK](../Builds/Android/Emberkeep-LevelPlaySuite.apk) on an adult tester's ARM64 Android device. It uses the same package name as the offline APK. Use a separate test device or profile to preserve game saves. Do not distribute it. The public Android **App Key** is enough for the suite. The SDK discovers configured units. The test app starts with no key, offers entry on the device and does not save what you type. No account secrets are needed.

### Ember Keep dashboard configuration

The [Android app](https://platform.ironsrc.com/partners/next/mediation/apps/2ae262495) is marked **Not live yet**. Both [existing ad units](https://platform.ironsrc.com/partners/next/adUnits/2ae262495) are paused after controlled gameplay testing. Reuse these IDs. The offline game configuration intentionally keeps its ID fields empty.

| Dashboard entry | Configuration field | Public identifier |
|---|---|---|
| Ember Keep · Android | `androidAppKey` | `2ae262495` |
| First Revive · Rewarded · 1 Revive | `rewardedId` | `iue0x9b0mw8z9oiq` |
| Chapter Break · Interstitial | `interstitialId` | `axazrupzp7ibc5oe` |

### Android test results · December 23, 2026

Unity Ads Game ID `800553429` belongs to Ember Keep on Google Play in the DragonSlayer2D project. [Unity Ads test mode](https://cloud.unity.com/organizations/13469070254565/monetization-v2/test-devices?appId=9bc6120e-8043-4c5f-b171-55c10983a401) showed **Using test ads for all devices**. The two ironSource bidders were deactivated. Each [LevelPlay unit](LevelPlay/AdUnits.png) had one bidder, Unity Ads. Both units were paused after the suite run and reactivated for the gameplay test after confirming the override. Both were paused again after the rewarded run. Keep forced test mode on.

| Unit | Unity Ads placement | LevelPlay unit test | Unity Ads network test |
|---|---|---|---|
| First Revive | `BP_Rewarded_Android` | [Loaded](LevelPlay/FirstRevive.png) | [Loaded](LevelPlay/RewardedLoaded.png) and [shown](LevelPlay/RewardedShown.png) |
| Chapter Break | `BP_Interstitial_Android` | [Loaded](LevelPlay/ChapterBreak.png) | [Loaded](LevelPlay/InterstitialLoaded.png) and [shown](LevelPlay/InterstitialShown.png) |

The native suite ran on an isolated Android emulator using a simulated adult profile. [App info](LevelPlay/AppInfo.png) reported LevelPlay 9.8.0, device ID opt-out by publisher, GDPR consent false, CCPA true and all-networks COPPA false. Unity Ads reported SDK 4.22.0 and adapter 5.17.0. These results verify test inventory. The suite runs separately from gameplay, so no revive was granted and the chapter timer was not exercised by this network test. The test creative opened Google Play and displayed multiple end cards. No store sign-in or install occurred. This run does not establish skip timing or child-safe inventory.

### Android inventory audit · December 23, 2026

**Live ads and child delivery remain off.** The [Unity Ads app](https://cloud.unity.com/organizations/13469070254565/apps/9bc6120e-8043-4c5f-b171-55c10983a401?pillar=monetization&tab=monetization) shows Mixed Audience and Store ID not set. [LevelPlay](https://platform.ironsrc.com/partners/next/mediation/apps/2ae262495) shows Partially directed and Not live yet. First Revive and Chapter Break were both paused on a fresh read. Unity Ads still forces test ads on all Google Play devices. There is no separate Family Break unit. No ad requests were initiated in this audit.

**Verified settings.** Under [Unity Ad Controls](https://cloud.unity.com/organizations/13469070254565/projects/f74af204-050d-46b0-9d68-292df8a745c2/monetization/ad-blocking-combined), Ember Keep → Google Play Store excludes games and apps rated 13+ and above. This is the [Unity Families threshold](https://docs.unity.com/en-us/monetization/dashboard/ad-controls) for this 10+ design target. The app-level filters also affect adults. Apple and organization controls were unchanged. After a reload, all 12 exclusions persisted.

| Group | Blocked Unity categories |
|---|---|
| Games | Casino · Fighting · Plane Shooting |
| Sensitive products | Alcoholic Beverages · Lottery and Gambling · Dating and Social Media |
| Commercial offers | Personal Finance · Contests and Shopping |
| Health and sensitive topics | Health and Medicine · Health and Fitness Apps · Law, Government, and Politics · Religion and Spirituality |

**Checks passed.** The signed 1.0 (1) internal bundle passed `Tools/check_test_ads.py`. Its LocalTest profile excludes known native ad SDKs, identifier client, ad startup providers and advertising permissions. Unity privacy tests passed for under-18 and unknown profiles, including no SDK calls when ineligible. The simulated family branch sets device ID opt-out, child-directed and certified-SDK flags before initialization. These tests use a recording test double.

**Verification still required.** Unity Ad Review had no creatives for the last seven days. LevelPlay Ad Quality showed no qualifying rows and only reports creatives with at least five impressions. Unity's app-category controls alone cannot establish compliance for every ad or destination. Keep every approval in [FamilyReview.json](../Assets/Emberkeep/Resources/Emberkeep/FamilyReview.json) false pending the following checks.

1. Obtain confirmation of handling for the exact mediation stack, eligible bidders and user-level child signals under the [Google mediation requirements](https://support.google.com/googleplay/android-developer/answer/9900633) and [Unity mixed-audience guidance](https://docs.unity.com/en-us/grow/levelplay/sdk/unity/regulation-advanced-settings). Verify that the adapter forwards child status and the nonbehavioral designation and that no ineligible network starts.
2. Verify identifier and network behavior on devices with synthetic child and unknown profiles in a separate, confirmed test-only configuration. Reconcile the App Set dependency difference below. Require contextual delivery, no behavioral targeting or remarketing, and no restricted identifier transmission.
3. For each relevant market and source, verify the creative, playable interactions, end cards, store destination, clear ad labeling and a working close control after five seconds for interruptive formats. Check that close never opens the store or another ad. Record the test evidence, versions and expiry before any approval. See [Google Play Families policies](https://support.google.com/googleplay/android-developer/answer/9893335?hl=en).

[Unity's sunset FAQ](https://unity.com/products/ironsource-ads-sunset) confirms ironSource Ads delivery and the ironSource Exchange end on December 31, 2026. LevelPlay mediation continues. Neither tested placement depends on ironSource Ads demand.

### Repeat the controlled test

1. Verify [forced test mode for all Google Play devices](https://docs.unity.com/en-us/grow/ads/optimization/test-ads-integration) and the exact Game ID above. Check [Instances](https://platform.ironsrc.com/partners/next/mediation/instances/2ae262495) for both formats. Keep only Unity Ads bidding active. Other networks have separate test controls.
2. If paused, resume the two [LevelPlay units](https://platform.ironsrc.com/partners/next/adUnits/2ae262495) for testing. Launch the development APK as an adult tester. Complete the privacy choices, select **Enter App Key**, type `2ae262495`, press Done and choose **Confirm & Open**. The button confirms your own review of the dashboard. It does not check or change the dashboard remotely.
3. In portrait orientation choose **Ad networks → UnityAds**. **Switch Live to Test before every load.** Opening an individual unit can reset the switch to Live. Require the on-screen test label. Stop if Test is unavailable. Load and show both formats. Under **Ad units** check each ID and repeat the Test selection before loading. Never request a non-bidding line item. See [LevelPlay integration test suite](https://docs.unity.com/en-us/grow/levelplay/sdk/unity/integration-test-suite).
4. Pause both LevelPlay units when all device testing is finished. Keep account secrets out of app files and chat.

To rebuild the diagnostic APK only, temporarily change Ads.json mode to `LevelPlayTest`, switch `automatic`, `rewarded` and `shortBreaks` off, keep the review flags false and build Android with **Development Build** enabled. Restore `LocalTest` and the three simulator switches afterwards. Release builds reject the suite mode and exclude its launch code.

### Audience and child-safe ad inventory

The intended design age is **10+** given the cartoon fantasy combat. Complete the [IARC questionnaire](https://support.google.com/googleplay/android-developer/answer/9859655?hl=en) for regional ratings. Include the [9–12 group and intended older age groups](https://support.google.com/googleplay/android-developer/answer/9867159?hl=en) if targeting 10-year-olds. This includes children. Unity [recommends Mixed Audience](https://docs.unity.com/en-us/grow/levelplay/platform/legal-resources/children-child-directed-apps) for a partially child-directed app with a neutral age screen. Review the actual audience and make the corresponding declaration before launch.

Inventory is the set of ads that can actually be served. For each market and demand source, obtain evidence that only age-appropriate contextual ads, playable content, end cards and destinations can be served. Verify the exact SDK versions, data flows and identifier restrictions on devices. Check clear ad labeling, real close controls, no misleading taps and the [Families five-second dismissibility rule](https://support.google.com/googleplay/android-developer/answer/18977446?rd=1) for interruptive ads. Repeat on SDK or configuration changes. Keep protected delivery disabled until the full chain and the dedicated placement are verified.

### Families verification findings

| Resolved component | Finding |
|---|---|
| Unity Ads `com.unity3d.ads:unity-ads:4.22.0` | Within Google's listed 4.0.1+ range. The [Google Play SDK Index](https://play.google.com/sdks/details/com-unity3d-ads-unity-ads) shows the Families badge and 4.22.0. |
| LevelPlay Unity package 9.7.1, Android mediation SDK 9.8.0 | Meets Unity's documented 7.2.1+ Android integration minimum. The [Google Families list](https://support.google.com/googleplay/android-developer/answer/12955712?hl=en) does not separately list this mediation coordinate. No approval inferred from the Unity Ads listing. |
| Unity Ads adapter 5.17.0 and Ad Quality 9.13.0 | No separate listing for these artifacts. Verify their role, startup and data handling with Unity. An absent standalone entry is not by itself proof of noncompliance. |
| Google Play services ads identifier 18.1.0 | This is an identifier client. The suite removes the AD_ID permission and opts out before init. Check older devices independently. The offline simulator excludes the client. |
| Google Play services App Set | Absent from the resolved graph. Unity's [Regulation advanced settings for Unity](https://docs.unity.com/en-us/grow/levelplay/sdk/unity/regulation-advanced-settings) mixed-audience example includes App Set and AD_ID. Reconcile the dependency and identifier-minimizing setup with Unity before enabling protected traffic. Keep the current ID restrictions. |

**The full chain is unverified for children.** Google's [Families policy and mediation rules](https://support.google.com/googleplay/android-developer/answer/18977446?rd=1) apply to every served ad and all relevant data handling. Confirm the precise mediation setup, restrict every participating source and creative to eligible contextual inventory, and test zero identifier transmission, no behavioral tracking, content rating and closing within five seconds for children and unknown ages. No six-second unskippable breaks or rewarded revive placements for those users. The dashboard test mode for all devices does not override the protected player rules. The separate protected path also requires verified purchase ownership before a break can appear. Signed-out users without resolved ownership will not see live automatic ads.

## Try the game in the offline simulator

Select **18 or over** on a fresh test profile. Choose **Decline both** to test the contextual path. Open **Play → Menu → Privacy** to review or change choices. Use a separate fresh test profile for each protected age choice. Clearing app data erases local game progress.

| First choice in a duel | Revive 1 | Revive 2 | Revive 3 | Revive 4 |
|---|---:|---:|---:|---:|
| Watch Ad | Ad | 3 diamonds | 6 diamonds | 9 diamonds |
| Pay diamonds | 3 diamonds | 6 diamonds | 9 diamonds | 12 diamonds |

Each successful revive restores three hearts. A five-second test ad can be closed early to return to defeat without spending diamonds or using up the offer. Only a completed reward and a closed ad can revive the same unresolved defeat. Each paid revive raises the next price by three. There is no count limit. A new duel or retry resets the price. Retry is free. A lost flock still requires a retry. Any revive forfeits the no-revive star.

Automatic ads occur only when leaving a completed chapter via a campaign forge upgrade, Next Chapter, Next Book or World Map. Allow six minutes of active fighting this session, skip the first session and the first three duels, and allow at most one automatic impression per session. A displayed reward ad resets the timer and excludes that duel. Missed breaks are skipped. The local skippable card lasts eight seconds. Every third automatic impression across sessions is a six-second unskippable card. In production the network controls closing and skipping. Use the short unit only if the entire experience including end cards is guaranteed to finish within six seconds.

**Remove Automatic Ads** permanently suppresses automatic impressions. Watch Ad stays optional. The offer is hidden when automatic ads are unavailable for the audience. Live automatic ads require resolved ownership on the signed-in account. The offline Android simulator can show test cards without a store on a fresh profile. Simulate the purchase and restore in the Unity Editor.

## Privacy and eligibility

- The neutral screen asks for an age group once per valid local choice. Under 18 and Prefer not to say save immediately and remain protected. Adults finish the privacy questions or choose **Decline Both** to save. Leaving before completion brings the age screen back on the next launch.
- The game collects no birthday. Local PlayerPrefs store the group, consent, sale/sharing choice, policy revision and timestamp. Relaunching reuses a completed choice, including an adult choice on a shared device, without renewing its timestamp. Missing or invalid records, a clock earlier than the save, a changed `privacyRevision` or an age of 180 days require a new choice. Test and live settings use separate keys.
- Adults can decline or allow personalized advertising, opt out of sale/sharing separately and decline both in one step. The game applies both controls worldwide. Personalization requires consent and no opt-out. Other adults require verified contextual delivery, otherwise ads stay off. **Restrict Ads** switches to protected status. Changing settings after SDK startup drops ad objects, applies restrictive signals and stops ads for the session. Restart to use the new settings. There is no in-process SDK restart.
- [AdPrivacy.cs](../Assets/Emberkeep/Runtime/AdPrivacy.cs) applies device ID opt-out for everyone, child-directed metadata, Families metadata, COPPA, GDPR consent and CCPA opt-out before LevelPlay initialization. [AndroidAdPrivacy.cs](../Assets/Emberkeep/Editor/AndroidAdPrivacy.cs) removes AD_ID, AdServices permissions and known ad startup hooks. Keep LevelPlay automatic initialization, AD_ID declaration, integration helper and adapter debugging off. See [Unity privacy settings](https://docs.unity.com/en-us/grow/levelplay/sdk/unity/regulation-advanced-settings) and [child-directed configuration](https://docs.unity.com/en-us/grow/levelplay/platform/legal-resources/children-child-directed-apps).
- Children and unknown ages currently get **no ad SDK initialization and no ads**. Their only possible future placement is a dedicated, age-appropriate contextual chapter break. No rewarded, adult or non-skippable fallback is allowed. The game does not infer jurisdiction from IP or GPS. Approval must cover every market in that build. If eligibility varies, restrict distribution or keep the feature disabled.
- The flags record a human review. They cannot certify legal compliance or inspect traffic. Before release, review notices, partner and purpose disclosures, consent records, withdrawal, applicable regional controls, and any required certified consent platform with your privacy reviewer. Review the entire app, including non-ad services. Test cold startup before age selection, shared-device changes, opt-out and withdrawal with network inspection on physical devices, including Android versions before 13. Check for ad ID access, identifiers in traffic, automatic initialization and behavioral tracking. Block any configuration that fails these checks.

## Review the Android SDKs without turning on ads

After building Android IL2CPP in LocalTest, run this from the project root on this Mac. The Gradle task only resolves dependencies. It cannot be combined with a build task.

```sh
export ANDROID_PLAYER="/Applications/Unity/Hub/Editor/6000.7.1f1/PlaybackEngines/AndroidPlayer"
export JAVA_HOME="$ANDROID_PLAYER/OpenJDK"
cd Library/Bee/Android/Prj/IL2CPP/Gradle && \
  "$JAVA_HOME/bin/java" -classpath "$ANDROID_PLAYER/Tools/gradle/lib/*" org.gradle.launcher.GradleMain --no-configuration-cache :launcher:emberkeepReview
```

Inspect `emberkeep-review.txt` in that Gradle directory. Regenerate it after any SDK, resolver, adapter or dependency change. The reviewed app graph includes non-ad dependencies. The observed versions included LevelPlay Unity package 9.7.1, mediation SDK 9.8.0, Ad Quality 9.13.0, Unity Ads adapter 5.17.0, Unity Ads 4.22.0 and Google Play services advertising ID client 18.1.0. These are observations only. Review local AARs, JARs, native libraries, the merged manifest and any dynamically delivered inventory separately. Maven coordinates alone do not identify their contents.

## Enabling real ads

1. Confirm the existing Android app and register its store listing for package `com.littlehavocgames.emberkeep` in [LevelPlay](https://docs.unity.com/en-us/grow/levelplay/platform/get-started/add-app). Complete publisher, payment and app verification. Configure the mixed audience and every network's privacy, content rating and creative restrictions. Complete the Play Console audience, ads, privacy and Data safety declarations.
2. Reuse the existing [ad units](https://docs.unity.com/en-us/grow/levelplay/platform/get-started/ad-units) for first-revive rewarded video and skippable chapter breaks. Populate `androidAppKey`, `rewardedId`, `interstitialId` and your HTTPS `privacyUrl` in Ads.json. Enable each placement separately with `rewarded`, `automatic` and `shortBreaks`. Only set `shortInterstitialId` and `shortInventoryVerified` for a separately verified short unit. Otherwise use the normal skippable placement. Disable automatic ads if the normal unit cannot guarantee the required behavior.
3. Verify the exact dependency report and privacy controls. Record the unmodified comma-separated list in `reviewedChain`. Set `reviewUntilUtc` to the review expiry in Unix seconds. Enable `contextualVerified` only if all participating adult sources respect non-personalized delivery. Configure [test devices and the LevelPlay test suite](https://docs.unity.com/en-us/grow/levelplay/sdk/unity/integration-test-suite) in a controlled test environment before production delivery. Keep test-only tools out of shipping builds. Use the separate development APK described above for the native test suite. The optional `EditorMock` mode uses Unity's Editor simulation. Use LocalTest for early-close checks.
4. Only after sign-off set `privacyVerified`, `sdkVerified`, `releaseVerified` and change `mode` to `Live` for Android. Use network-side test inventory first. The build checks the resolved graph and approval expiry. The runtime rechecks eligibility and expiry. Verify callbacks, loss of connectivity, close timing, purchase restores, refunds, and zero requests for ineligible users before enabling paying traffic. Keep the ability to turn off units in the dashboard. The JSON resources ship with the app and require rebuilding to change.
5. **Keep protected delivery disabled unless independently verified.** Compare each relevant version and mediation configuration against [Google Play Families policy](https://support.google.com/googleplay/android-developer/answer/9893335?hl=en) and [Families Self-Certified Ads SDKs](https://support.google.com/googleplay/android-developer/answer/12955712?hl=en). Validate all initialized adapters, no tracking or ad ID access, age-appropriate creatives, no behavioral targeting or remarketing, and closing within five seconds. If permitted throughout the release territory, set a distinct `familyInterstitialId` and enable `familyDeliveryPermitted` and `familyInventoryVerified`. In FamilyReview.json copy the same reviewed graph into `sdkChain`, the dedicated unit ID into `placement`, a non-secret review reference into `evidence` and expiry in Unix seconds into `validUntilUtc`. Record the four verified checks. Any missing, mismatched or expired review leaves that route off. Never ship credentials or private review evidence in Resources.

## One-time purchase and migration

1. In [Google Play Console](https://support.google.com/googleplay/android-developer/answer/1153481?hl=en), create and activate `emberkeep.remove_ads` as a one-time non-consumable with quantity one. Choose regions and prices. $2.99 is the Editor placeholder. Android displays the localized Play price.
2. Follow [the shop deployment steps](ShatteredSky.md#enabling-real-purchases) for Unity Player Accounts, the Android return link, Google Play license key, server credentials, persistent database and hourly reconciliation. Deploy the updated [verifier](../Tools/PlayStore/verifier.py) before distributing the new client. Set the HTTPS endpoint ending in `/inventory` in `Assets/Emberkeep/Resources/Emberkeep/PlayVerifier.txt`. Keep service account credentials on the server.
3. Stop selling `emberkeep.revive_supplies`. Keep its historical ID for pending deliveries and refunds. Unused local and purchased tokens convert to three diamonds each. Local conversion and pass claims are saved with the wallet. The server projects its own remaining token ledger into diamonds and records spends by operation ID. Local diamonds are spent first. Paid diamonds require a verified connection. Back up the database and test with copies of existing profiles before rollout.
4. Upload a release-signed AAB with an incremented version code to an internal track and use [Google Play license testers](https://developer.android.com/google/play/billing/test). Verify cancellation, deferred purchase, network interruption, duplicate delivery, relaunch, [restore on a second device](https://docs.unity.com/en-us/iap/restore-purchases), refund and retained optional revives. No live purchase or production deployment was performed here.

## Repeatable checks

With the project open in Unity and Android selected, run from the project root. Unity workflow references include `build-run-test.md`, `scripts.md`, `build-and-compilation.md` and `editor-lifecycle-and-observability.md`. The Unity suite uses isolated in-memory profiles. The Python verifier tests use mock store responses. Install [the verifier requirements](../Tools/PlayStore/requirements.txt) in a virtual environment first.

```sh
unity command script eval 'var type=typeof(Emberkeep.EmberGame).Assembly.GetType("Emberkeep.SkyProgress"); type.GetMethod("CheckMonetization",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static).Invoke(null,null); return "privacy, shop, migration, pacing and revives passed";' --format json
python3 Tools/check_test_ads.py Builds/Android/Emberkeep-Preview.apk
python3 Tools/check_test_ads.py --gameplay Builds/Android/Emberkeep-GameplayAds.apk
python3 Tools/check_test_ads.py --suite Builds/Android/Emberkeep-LevelPlaySuite.apk
(cd Tools/PlayStore && python3 -B -m unittest -v test_verifier)
```

The [privacy checks](../Assets/Emberkeep/Tests/AdPrivacyChecks.cs) cover choice validation, expiry, both adult controls, withdrawal, initialization order, protected eligibility, SDK changes and missing approvals. [Monetization checks](../Assets/Emberkeep/Tests/MonetizationChecks.cs) cover pacing, both revive sequences, conversion, split spending, ownership, duplicate purchase, restore and refund. [The APK check](../Tools/check_test_ads.py) inspects the packaged manifest and Android bytecode using Unity's SDK. The suite check separately verifies the development flag, packaged configuration, native SDK bridge and test activity.
