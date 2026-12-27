# Emberkeep on Google Play

## Offline test build · 24 December 2026

The [local test APK](../Builds/Android/PrivacyCheck/EmberKeep-Offline-1.0-2.apk) is Android 1.0 (2), signed with a development key. It cannot update the Play-signed installation. Keep existing player saves intact by using a separate test device or emulator. This APK has not been uploaded. Google Play still serves internal build 1.

Unity 6000.7.1f1 returned false for `EngineDiagnosticsSettings.enabled` on Android before and after the build. The [build guard](../Assets/Emberkeep/Editor/AndroidAdPrivacy.cs) disables Diagnostics after Android profile initialization and rejects a build if it is still enabled. For LocalTest without a PlayVerifier it removes INTERNET and ACCESS_NETWORK_STATE. The billing library remains packaged but there is no verifier or active checkout. Live ads and ad SDK startup remain off.

### Reproducing the network check

Unity workflow references used for this check were `build-run-test.md`, `integration-advanced.md`, `connectivity.md`, `editor-lifecycle-and-observability.md`, `scripts.md`, `build-and-compilation.md` and `runtime.md`. The pre-change settings and files can be restored selectively from `Backups/BeforeDiagnosticsOff/restore.tgz` with the Editor closed.

1. Run `python3 Tools/check_test_ads.py --offline PATH_TO_APK_OR_AAB`. This checks the merged manifest, startup providers, advertising dependencies and test configuration. The older internal bundle is expected to fail the stricter internet permission check.
2. Use a clean Android emulator connected to a working network. Install the test APK. Verify the package version and permissions with `adb shell dumpsys package com.littlehavocgames.emberkeep`. Get its UID with `adb shell pm list packages -U com.littlehavocgames.emberkeep`.
3. Before first launch and after each scenario, run `adb shell dumpsys netstats --poll` and `adb shell dumpsys netstats detail`. Match the exact UID in the UID stats section across interfaces and foreground/background sets. Sum received and transmitted bytes and packets. Avoid counting the per-tag breakdown twice. Confirm other app UIDs have traffic as a positive control. Repeat for each age option with fresh test profiles.

The first candidate lacked INTERNET, yet Android attributed 2,950,201 received and 21,016 sent bytes to its UID. Google Play services reported a simultaneous font download. The merged manifest included [AndroidX EmojiCompat startup](https://developer.android.com/develop/ui/views/text-and-emoji/emoji2). Removing that initializer and repeating on a second fresh Android 17 ARM64 emulator eliminated the observed traffic. The timing and comparison support the font explanation. No encrypted payloads were inspected. Build 1 also includes this initializer.

**Final APK.** The installed file matched SHA-256 `070dcace1ea0b43dc2f5291d8d83866d357196d31cdd7a1003402d5330800844`. All [21 samples](Android/OfflineCheck/usage.csv) over six minutes showed zero bytes and packets attributed to the game. Other UIDs had network usage. The test covered cold starts, each age choice on a fresh profile, adult acceptance and withdrawal, story, tutorial, combat, defeat, the [offline test card](Android/OfflineCheck/TestRevive.png), [three-heart revive](Android/OfflineCheck/Revived.png) and process stop. During gameplay Android logged two DexFile finalizer errors. The app continued running. No Unity console errors were reported. This is one emulator test of an APK, not coverage of system traffic, every SDK path or Play-generated splits. Recheck after adding the URL and building the signed AAB. A browser opening an external link has its own network usage.

**Hosting.** Upload only [Ember-Keep-Privacy.zip](PlayStore/Ember-Keep-Privacy.zip) via [Cloudflare Pages Direct Upload](https://developers.cloudflare.com/pages/get-started/direct-upload/). Use the production pages.dev address. Confirm anonymous access and review the support address before adding the URL in both places below. If the HTML changes, recreate the ZIP with just the updated file named `index.html` at its root.

## Play Console and signing · 23 December 2026

The [Ember Keep internal test](https://play.google.com/console/u/0/developers/6133366737213124191/app/4975135979704104563/tracks/internal-testing) requires `com.littlehavocgames.emberkeep`. The earlier preview ID `com.emberkeep.arcade` was rejected. The two Android identities have separate local data. No tester addresses were added.

[Version 1.0 (1)](https://play.google.com/console/u/0/developers/6133366737213124191/app/4975135979704104563/tracks/4701451392921425372/releases/1/details) was released on December 23 at 8:33 PM to internal testing only. Play reported **Available to internal testers** and **Not reviewed**. The track showed **Inactive** with the tester list empty. Add allowed accounts on the Testers tab before sharing the [opt-in link](https://play.google.com/apps/internaltest/4701451392921425372). Expect a temporary package-based name until Play reviews the app.

The [signed bundle](../Builds/Android/Internal/EmberKeep-Internal-1.0-1.aab) targets API 36 and supports ARM64 from API 26. Play estimated a 216 MB download. Local checks passed for signing, bundle structure, 16 KB native alignment and an ARM64 split generated by bundletool. The bundle uses offline sample ads. The audit found no native LevelPlay or Unity Ads code, Google advertising ID client, AD_ID permission or known ad startup providers. Live monetization remains disabled. The Play review screen flagged the empty tester list, missing native debug symbols and missing deobfuscation file. Android release minification was off. The production release still needs a separate review of diagnostics, privacy, ad eligibility, billing and device behavior.

Play manages the app signing key. The local upload certificate matches the Play Console upload certificate. The upload keystore is `~/.android/emberkeep-upload/emberkeep-upload.p12`, alias `emberkeep-upload`. The password is in macOS Keychain under **Ember Keep Play upload key**. Back up the keystore and password securely outside the repository. Never upload the keystore to Play or distribute it with the game.

For later builds, increment the Android version code and use the existing upload key. Run `python3 Tools/play_preflight.py PATH_TO_BUNDLE --last-code PREVIOUS_CODE` and `python3 Tools/check_test_ads.py --offline PATH_TO_BUNDLE` for internal builds with offline ads. Review app permissions, data disclosures and Play Console findings before rollout.

### Store setup and review · 23 December 2026

Play shows **9 of 12** setup tasks complete. The [English (India) default listing](https://play.google.com/console/u/0/developers/6133366737213124191/app/4975135979704104563/store-listings) is saved with the title Ember Keep, both descriptions, [icon](PlayStore/Emberkeep-Icon-512.png), [feature graphic](PlayStore/Emberkeep-Feature-1024x500.png) and seven landscape phone screenshots. All nine images were labeled for AI-assisted art, including the backgrounds in the gameplay captures. Category is Arcade. Play confirmed the support email was published separately. The [Publishing overview](https://play.google.com/console/u/0/developers/6133366737213124191/app/4975135979704104563/publishing) showed the listing awaiting submission. Internal build 1 retains its temporary unreviewed identity until review.

The [App content](https://play.google.com/console/u/0/developers/6133366737213124191/app/4975135979704104563/app-content/overview) forms saved for this build cover unrestricted access, no commercial ads, no advertising ID, content rating, no government affiliation, no financial or health features and the existing account trader designation. The IARC preview included ESRB Everyone 10+, PEGI 7, USK 6+, Taiwan PG 12 and Indonesia 15+. Recheck regional ratings and distribution before launch. The offline test cards contain no promotions. Revisit the ads, rating, access and data forms before adding ad delivery, purchases or sign-in.

**Three tasks remain before closed testing**

1. **Privacy policy.** Review the [standalone HTML draft](PlayStore/privacy-policy.html) covering builds 1 and 2. The [upload ZIP](PlayStore/Ember-Keep-Privacy.zip) contains the same file as index.html. Confirm the support address, email retention, diagnostics handling and publisher details. Host the approved page at a public HTTPS URL with no sign-in or regional restrictions. Put that URL in Play and in `privacyUrl` in [Ads.json](../Assets/Emberkeep/Resources/Emberkeep/Ads.json). Keep `LocalTest` and all live delivery flags off. Build with a new version code and verify **Privacy → Privacy notice** on adult, under-18 and unspecified profiles.
2. **Target audience and content.** Select 9–12, 13–15, 16–17 and 18+. The wizard has no draft button before the children's compliance certification. Verify all SDKs and data handling before certifying. Version 1 enables Unity Diagnostics independently of ad choices. Build 2 turns it off. Verify the Play-delivered package and confirm how to handle requests for earlier reports. See [Unity Diagnostics privacy](https://docs.unity.com/en-us/cloud/developer-data/privacy-overview) and [Play Families requirements](https://support.google.com/googleplay/android-developer/answer/9893335?hl=en).
3. **Data safety.** A draft is saved. For build 1 the [Unity disclosure table](https://docs.unity.com/en-us/cloud/developer-data/google-data-safety) specifies crash logs, diagnostics, other performance data and device or other IDs. All four are required, collected for analytics, encrypted in transit, retained and processed by a service provider. Verify the actual package and device traffic, including any still-distributed builds. Update the policy and draft together if practices change. Final saving requires both the policy URL and target audience.

After setup, select closed-test countries and testers, upload a signed build, review all pending changes including the Google Play Games on PC setting, then send the closed release for review. The account dashboard requires at least 12 continuously opted-in closed testers for 14 days before applying for production. It showed zero at the time of this check.

The signed AAB points to `@mipmap/app_icon`. Its Android 8+ adaptive icon uses the red dragon with a blue background. Its legacy MDPI fallback is the Unity logo. Review that fallback and the intended visual match with the store art before the next build.

## Earlier device testing

**21 December 2026 · Ready for device testing.** [Installable test APK](../Builds/Android/Emberkeep-Story.apk) · [Full story](EveningBell.mp4) · [30-second preview](ReleasePreview.mp4) · [Store artwork](Emberkeep-Play-Store-Art.zip) · [Seven landscape screenshots](PlayStore/)

The following device-testing notes describe the earlier build. For the current ad configuration see [the inventory review](AdsAndRevives.md).

**Recommended first release** — Ship the complete eight-encounter campaign with earned diamonds and local progress. Keep real payments out of the first test cycle. The [purchase plan](Purchases.md) covers a later billing test. Cloud saves, Play Games achievements and Sidekick are a separate [Level Up](https://developer.android.com/games/guidelines) decision.

## What the Android build shows

| Check | Evidence and remaining action |
| --- | --- |
| Project | Unity 6000.7.1f1, Android Build Support, SDK, NDK, OpenJDK and bundletool installed here. `Assets/Scenes/Opening.unity` loads `Assets/Scenes/SampleScene.unity` asynchronously. |
| Phone test | `Emberkeep-Story.apk` is 119.8 MB on disk, signed with the Android debug certificate. Use this build for the 24-page story. `Emberkeep-Preview.apk` and `Emberkeep-Test.apk` predate the expanded story. |
| Bundle test | Before the story update, a temporary 121.7 MB debug-signed AAB passed bundletool validation. Preflight correctly rejected the debug certificate. The bundle contains ARM64 symbol tables for all seven native libraries. No private upload key was configured in Unity. |
| Display | The APK and AAB both declare `userLandscape` for the Unity activity. Both landscape directions are enabled. The game blocks portrait input and pauses a fight if the OS supplies a tall window. The launcher now uses Emberkeep artwork with adaptive and monochrome layers. Both font license notices were verified inside each artifact. |
| Identity | `com.emberkeep.arcade`, version `1.0`, code `1`. Confirm ownership before reserving the [permanent package name](https://support.google.com/googleplay/android-developer/answer/9859152?hl=en). Increase the code above all previous Play uploads, including test tracks. |
| Compatibility | The APK declares minimum API 26 and target 36. Unity auto-selects the target, so check every bundle against the [current phone minimum](https://support.google.com/googleplay/android-developer/answer/11926878?hl=en), API 36. IL2CPP targets [64-bit](https://developer.android.com/google/play/requirements/64-bit) ARM only. Check excluded devices in Play Console. |
| Native code | All seven ARM64 libraries passed ELF segment alignment checks. APK ZIP alignment passed too. Exercise the delivered game on both 4 KB and [16 KB page sizes](https://developer.android.com/guide/practices/page-sizes). A static check cannot catch runtime assumptions. |
| Data | Both artifacts request internet, vibration and an app-specific receiver permission. Local game code uses PlayerPrefs. No billing or ad SDK integration was identified. Inspect the final manifest, included SDKs, OS backup behavior and network activity before making any privacy claim. |

**Unity Diagnostics was enabled for the earlier APK and internal build 1.** Build 2 disables it in the Android profile. Review **Build Profiles → Android → Diagnostic Data Collection**, the [dashboard settings](https://docs.unity.com/en-us/cloud/developer-data-framework/data-collection-settings) and [Unity's disclosure table](https://docs.unity.com/en-us/cloud/developer-data/google-data-safety) for crash logs, diagnostics, other performance data and device identifiers. Decide what the publisher will retain. Verify the final behavior on device before answering Data safety, even if diagnostics are disabled. The in-game privacy link stays hidden until an approved HTTPS policy URL is configured.

## Steps to release

1. **Identify the publisher.** Verify the [Play Console account](https://support.google.com/googleplay/android-developer/answer/6112435?hl=en) and contact details. Registration costs US$25 once for a new account. Personal accounts may need physical device verification. Organizations normally need a [D‑U‑N‑S number](https://support.google.com/googleplay/android-developer/answer/13628312?hl=en). Check [Android developer verification](https://developer.android.com/developer-verification) and package registration in the console. Decide on launch countries, support email, free or paid distribution, languages and intended ages.
2. **Prepare the candidate.** Configure a private upload keystore outside the project and retain a secure backup. Use [Play App Signing](https://developer.android.com/studio/publish/app-signing) and sign the release Android App Bundle with the upload key. Keep the test APK and Unity backup folders out of the submission. Archive matching [native symbols](https://developer.android.com/build/include-native-symbols) for crash reports. Confirm release mode, launcher icon under different masks, [font notices](https://openfontlicense.org/open-font-license-official-text/), asset rights and the [compressed download size](https://support.google.com/googleplay/android-developer/answer/9859372?hl=en) shown by Play.
3. **Complete policy work before closed testing.** Publish an accessible, read-only HTML [privacy policy](https://support.google.com/googleplay/android-developer/answer/10144311?hl=en) with no sign-in or geographic restriction. Enter the URL in Play Console and provide a link or text in the app. Name the game and publisher, specify a privacy contact, data types, uses, recipients, safeguards, retention and deletion. Explain where saves live and what clearing app data does. Recheck these statements when adding billing or cloud storage.
4. **Complete [App content](https://support.google.com/googleplay/android-developer/answer/9859455?hl=en).** Resolve ads, app access, target audience, content rating and all additional declarations the console presents. Describe fantasy combat, roasting hens and revives accurately. If children are among the intended players, address [Families policies](https://support.google.com/googleplay/android-developer/answer/9893335?hl=en) before enabling paid features. Complete [Data safety](https://support.google.com/googleplay/android-developer/answer/10787469?hl=en) even for zero collection once distribution extends beyond internal-only testing.
5. **Test the signed build.** Use an [internal track](https://support.google.com/googleplay/android-developer/answer/9845334?hl=en) for the device checks below. Review the [pre-launch report](https://support.google.com/googleplay/android-developer/answer/9844487?hl=en). For a personal developer account created after 13 November 2023, run a [closed test](https://support.google.com/googleplay/android-developer/answer/14151465?hl=en) with at least 12 testers opted in continuously for 14 days or more. Record feedback and fixes, then apply for production access. Recruit extra testers in case someone leaves.
6. **Publish only after approval.** Save the tested version, release notes, symbols and prior save fixtures. First releases [have no percentage rollout](https://support.google.com/googleplay/android-developer/answer/9859348?hl=en), so select countries deliberately. Monitor [Android vitals](https://developer.android.com/topic/performance/vitals), reviews and support reports. Prepare a higher-code fix if needed. Stage subsequent updates.

## Local preflight

Activate the Android build profile. **Emberkeep → Build Android Test APK** creates the local test build with a separate symbol archive. For a release, set the new code, configure the upload keystore and alias in Android Publishing Settings and choose **Emberkeep → Build Google Play Bundle**. The [build helper](../Assets/Emberkeep/Editor/EmberBuild.cs) checks the key settings and IL2CPP ARM64, includes [native symbols](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Android.UserBuildSettings.DebugSymbols-level.html) in the bundle, saves a separate symbols ZIP and restores the editor options afterward.

Run [play_preflight.py](../Tools/play_preflight.py) from the project root. Supply the actual file path and the highest version code ever uploaded. Use zero only for the first upload.

```sh
python3 Tools/play_preflight.py Builds/Android/Emberkeep-Story.apk
python3 Tools/play_preflight.py Builds/Android/Emberkeep.aab --last-code 0
```

The script uses Python 3 and the installed Unity Android tools. For a custom installation pass `--android-player` with the path to the AndroidPlayer directory. Exit 1 lists local blockers, including any APK or debug certificate. Exit 2 means the inspection could not complete. Exit 0 still requires checking the registered upload certificate, Play-generated APKs, policy and device behavior. The script reads existing artifacts. It never signs, installs or uploads anything.

## Verification so far

**The story APK ran on a fresh Android 17 emulator** in 1440 × 648 landscape. A cold launch showed the [crest](EveningBell/Splash.png), [loading art](EveningBell/Loading.png) and title. Touch input advanced the [prologue](EveningBell/Opening.png), went back a page and skipped to training. After entering the first fight and force-stopping the app, [Continue](EveningBell/Continue.png) led to the [Cinder checkpoint](EveningBell/Checkpoint.png) and back into battle. The current APK passed local ARM64 and 16 KB alignment checks. It is a debug-signed test APK. The story update still needs a release bundle and physical device tests.

**The previous preview APK ran on a fresh Android 17 emulator** with a 1280 × 576 landscape viewport, ARM64, Vulkan and 4 KB memory pages. I used touch input to move, net a hen, land an egg and [reflect Cinder's fireball](Android/Reflect.png). The [completion screen](Android/Trained.png) showed the recharge countdown. After Android force-stopped the app in the first fight, the [title screen](Android/Continue.png) offered [the correct checkpoint](Android/Checkpoint.png). Continue restarted the fight without repeating training. Both landscape rotations worked. Requesting portrait kept the game landscape. The system Back gesture paused the resumed fight. Android logged a warning about predictive Back being disabled. Check gesture and three-button navigation again on shipping devices. No physical phone, 16 KB runtime or Play-delivered build was tested.

The Unity Editor playtest finished all eight encounters and defeated eleven dragons at both 2960 × 1440 and 1920 × 1080. The second run used the Android Medium quality setting. Both restored seven upgrade stops and cleared the active checkpoint on victory. Tests covered missed practice shots, a reflected shot, repeated Reflect taps, malformed checkpoints, wallet credit across retries, and solo and paired attacks. The title, guided practice, skipping, replay, checkpoint menu, replacement confirmation and forced rotation prompt were also checked on screen.

The [preview](ReleasePreview.mp4) uses Unity Game view captures with touch controls and timed game audio mixed over Cloudstep. It shows practice at 0:00, Cinder at 0:07, Glacia at 0:11, Bramble at 0:15, Vesper at 0:19, Volta at 0:23 and the paired fight at 0:26. These are scripted gameplay captures. They do not measure phone performance. Unity emitted shader warnings from the bundled inference package during Android compilation. Check whether that dependency can be excluded in a future build and compare size and rendering before removing packages.

### Opening and story review

The [review film](EveningBell.mp4) uses Unity captures and the game’s music and sound cues. It holds each page for twelve seconds and has a chapter marker for each page. In the game, readers control the pace. The Unity playtest completed eight fights with eleven dragons and seven upgrade choices. It reached the epilogue and cleared the active campaign checkpoint. All 24 captions fit in the 1920 × 1080 Game view. The [browser download screen](EveningBell/Browser.png) was previewed in Chrome at 960 × 540 with simulated progress. The WebGL player still needs rebuilding.

| Area | Before | After | What to look for |
| --- | --- | --- | --- |
| Palette | 4/5 | 4/5 | The [opening](EveningBell/Splash.png) keeps the gold crest on midnight blue. |
| Style | 4/5 | 4/5 | The [new paintings](StoryArt.md) follow the original brushwork and character designs. |
| Lighting | 4/5 | 4/5 | The [loading screen](EveningBell/Loading.png) keeps the sunset clear of the shaded aiming tip. |
| Silhouette | 4/5 | 4/5 | The [eclipse and chains](EveningBell/Chains.png) stay legible beside the story text. |
| Interface | 3/5 | 4/5 | A separate reading column leaves the whole painting visible. The [chapter heading and page count](EveningBell/Opening.png) show where you are. |
| Feedback | 3/5 | 4/5 | The gem tracks loading. Page turns crossfade. The bell and Marigold have distinct musical cues in the story. [Pip listens to Marigold](EveningBell/Listen.jpg) before the last fight. |

The [opening scene](../Assets/Scenes/Opening.unity) uses [GameOpening](../Assets/Emberkeep/Runtime/GameOpening.cs) to carry its overlay into the game scene. The [Unity references](../README.md#unity-references-used-for-this-conversion) cover the Editor workflow and Canvas. For startup and layout, see Unity’s [scene loading](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/SceneManagement.SceneManager.LoadSceneAsync.html), [progress](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/AsyncOperation-progress.html), [activation](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/AsyncOperation-allowSceneActivation.html), [splash settings](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/PlayerSettings.SplashScreen.html), [logo timing](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/PlayerSettings.SplashScreenLogo.html), [safe area](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Screen-safeArea.html), [orientation](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/PlayerSettings-defaultInterfaceOrientation.html) and [TextMeshPro](https://docs.unity3d.com/Packages/com.unity.ugui@2.0/manual/TextMeshPro/index.html) documentation. No packages, player data formats or telemetry settings changed in the story update.

### Earlier combat and tutorial review

Scores are subjective comparisons against the prior version. Keep the warm brass, indigo panels and bright teal controls. Give the hottest parts of attacks a white center. Leave the landing rings, Pip and the hens readable against the painted sky.

| Area | Before | After | Evidence |
| --- | --- | --- | --- |
| Palette | 4/5 | 4/5 | The prompts reuse the existing gold and navy. Teal identifies the next control. |
| Style | 3/5 | 4/5 | [Flame and smoke](PlayStore/01-Cinder.jpg), mist and rock fragments match the textures on the eggs. |
| Lighting | 4/5 | 4/5 | The [ice trail](PlayStore/03-Glacia.jpg) has a brighter center against the blue sky. The warm wall separates the foreground. |
| Silhouette | 4/5 | 4/5 | Both bosses and the hens remain distinct in [the paired fight](PlayStore/07-Two-dragons.jpg). |
| Interface | 3/5 | 4/5 | Practice instructions take the boss bar’s place. Recharge time replaces the shield icon until it is ready. |
| Feedback | 3/5 | 4/5 | The [lightning](PlayStore/04-Vesper.jpg) follows a straight centerline. Frost trails, embers and [fracturing stone](PlayStore/05-Bramble.jpg) show direction and impact. |

### Project changes and references

The pass covered combat feedback, the tutorial and save flow, display handling, visual checks, Android builds and purchase planning. It retained the URP scene, uGUI, TextMeshPro and Input System. New practice, skip, resume and replacement actions have touch routes. There are no new keyboard-only actions. Only landscape is supported. The lower quality check used Medium and kept the trails, hit effects and tutorial legible. The Unity build reports succeeded with zero errors for the 101,764,043-byte preview APK and 121,699,640-byte temporary bundle. The newer story build completed with zero errors at 119,846,889 bytes. Its separate symbols archive is beside the APK.

Changes include the combat scripts, Arsenal layout, a batched effects shader, checkpoint tests, Android build menu, orientation and launcher settings, a navy icon background and two font notices in StreamingAssets. Unity also serialized the existing Input System actions asset in the preload list and refreshed the App UI editor define for Android. No package dependencies changed. Gameplay telemetry was outside this pass. No custom events or analytics uploads were added. The existing diagnostics configuration needs the review above. No publishing or store integration was performed.

The local Unity workflow references were `game-shell.md`, `game-feel.md`, `vfx.md`, `visual-scorecard.md`, `common-workflows.md`, `integration-advanced.md`, `scripts.md`, `build-and-compilation.md` and `editor-lifecycle-and-observability.md`. Input references included `Actions.md`, `about-project-wide-actions.md`, `on-screen-controls.md` and `handling-input-target-ambiguity.md`. Purchase planning used `pre-check.md` and `path-add-iap-to-new-project.md`. Relevant Unity documentation includes [screen orientation](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/PlayerSettings-defaultInterfaceOrientation.html), [safe areas](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Screen-safeArea.html), [local save writes](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/PlayerPrefs.Save.html), [quality levels](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/QualitySettings.SetQualityLevel.html) and [Android signing](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/PlayerSettings.Android-useCustomKeystore.html).

## Device acceptance

The next Android build requires a touchscreen in its manifest and renders the world at 85% scale with 2× MSAA. Test aim alignment, warning rings and text readability alongside frame pacing. The Device catalog lists Samsung Galaxy XR and XREAL Aura as manually excluded. Recheck the Android XR form factor when reviewing a new release, since newly launched models can appear later. [Ember Keep Device catalog](https://play.google.com/console/u/0/developers/6133366737213124191/app/4975135979704104563/devices) · [Android XR distribution guidance](https://developer.android.com/develop/xr/package-and-distribute#manage-device-exclusions)

| Scenario | Pass condition |
| --- | --- |
| First install and update | Complete and skip the tutorial on separate clean installs. Restart mid-campaign, then update in place via the same Play track. Check progress, outfits, achievements, diamonds, controls and mute state. No duplicate rewards. |
| Interruptions and touch | Lock and unlock, switch apps, use Android Back and rotate at the title, in battle and during a pickup. Test landscape left and right on a cutout phone and tablet. Check both pad layouts, safe buttons and no unintended shot on resume. A forced portrait window must show the rotate prompt and suspend play. |
| Combat and performance | Complete Book I, including a paired fight, and play a later island trial on an older supported ARM64 phone and a recent device. Test multi-touch, rapid reflect taps, empty ammo, revival, elemental hit feedback and pause. Check frame pacing, heat, memory and audio over 20 minutes. Track reproducible crashes and freezes before release. |
| Network and save loss | Start in airplane mode, reconnect and retry. Check the game after process death and confirm behavior matches the documented save boundary. Use a test account and spare device for destructive reset cases. |

## Listing draft

**Emberkeep** · Games · Arcade

**Short description** — Fire eggs, reflect dragon attacks and save a floating castle with Pip.

**Full description**

The evening bell has fallen silent. Join Pip, a fox engineer with a brass egg cannon, and help five dragons find their way home.

Roll along the castle wall to catch hens. Stop, aim ahead of a moving dragon and fire. A well-timed shield sends an attack back, but the next one might arrive before the shield is ready.

Learn each dragon’s rhythm across eight battles, then face two at once. Collect elemental eggs, earn diamonds and dress Pip and the cannon in new outfits.

**Screenshots prepared** — [Cinder](PlayStore/01-Cinder.jpg) · [Practice](PlayStore/02-Practice.jpg) · [Glacia](PlayStore/03-Glacia.jpg) · [Vesper](PlayStore/04-Vesper.jpg) · [Bramble](PlayStore/05-Bramble.jpg) · [Volta](PlayStore/06-Volta.jpg) · [Two dragons](PlayStore/07-Two-dragons.jpg). These are 1920 × 1080 landscape JPEGs with the touch HUD visible. Check them against the phone release candidate and recapture any changed scenes. [Play requires at least two screenshots](https://support.google.com/googleplay/android-developer/answer/9866151?hl=en).

### Store artwork

Both files show Pip defending the rampart against Cinder. Upload the two PNGs individually in the main store listing. The [ZIP](Emberkeep-Play-Store-Art.zip) packages them together for handoff.

| Artwork | Verified export | Play guidance |
| --- | --- | --- |
| [App icon](PlayStore/Emberkeep-Icon-512.png) | 512 × 512, 32-bit sRGB PNG, 629,526 bytes, full square | [Icon specifications](https://developer.android.com/distribute/google-play/resources/icon-design-specifications) |
| [Feature graphic](PlayStore/Emberkeep-Feature-1024x500.png) | 1024 × 500, 24-bit sRGB PNG, no alpha, 1,082,055 bytes | [Feature graphic specifications](https://support.google.com/googleplay/android-developer/answer/9866151?hl=en) |

The [full-size artwork and prompts](PlayStore/Sources/Art.md) are available for future adaptations. The Android adaptive launcher icon remains separate. Check the final store preview in Play Console before publishing.
