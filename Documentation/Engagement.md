# Pip’s sticker book and reminders

[Android test APK](https://github.com/i-am-jyotirmaya/ember-keep/releases/download/v1.0.0/Emberkeep-Engagement.apk) · [World Map and campaign](ShatteredSky.md)

[Sticker book](Engagement/StickerBook.png) · [Replay suggestion](Engagement/StarReplay.png) · [Reminder settings](Engagement/Reminders.png) · [Android notification](Engagement/Notification.png)

The sticker book and replay captures use a disposable Unity profile. The notification and reminder settings captures are from the Android emulator.

## Try it on Android

1. Choose [**Play → Daily Missions**](../docs/product-validation/evidence/home/README.md). The older linked APK has a book at the bottom of World Map. Select **View Chapter 1** to preview the first fight. Clear it to unlock a daily mission. **Find Fight** previews Cinder, an unlocked fight with hens, eggs and attacks to reflect. **Back** returns to the sticker book. You can play any real fight.
2. Land eight direct egg hits, catch two live hens or reflect two attacks, depending on the task. Practice, roasted hens and damage over time do not count. Partial progress survives a loss and an app restart. The progress bar fills once per qualifying action. Finish the mission to earn one automatic stamp. **Stamp Earned** stays visible until the next local day.
3. Collect five stamps for an elemental egg decal. Fire, Ice, Shock, Thunder and Earth unlock in order. Missing a day costs nothing. Decals decorate the book and leave the wallet and combat stats unchanged.
4. On a final-stage win that still has a missing star, tap **Preview Replay** to inspect the stage. You can earn the 70% accuracy and three-heart, no-revive bonuses on different wins. Older two-star saves with an unknown bonus show both rules. Previewing never starts combat automatically.
5. Choose **Daily Missions → Reminders**. Choose an hour from 9 am to 8 pm. Turn on a daily task or festival reminder, or request a one-time reminder for a specific save. **Change** cycles among available saves. Android can ask permission the first time you opt in. **Turn All Off** cancels the pending request.

### Test without waiting overnight

The APK built by **Emberkeep → Build Android Test APK** includes **Test in 1 min**. The Google Play build omits it. Tap it, allow notifications if prompted, then press Android Home and leave the game in the background. Wait for the quiet notification in the notification shade. Android can delay inexact alarms. The test appeared after about 1 minute 45 seconds on the API 37 emulator. Returning before delivery cancels the test.

Tap the notification to return to the map or the selected saved destination. The test replaces the next queued alert, leaves category preferences alone and does not spend a regular reminder slot. Try a second time with permission denied or notifications disabled in Android settings. The rest of the game should stay playable.

## Scheduling rules

- Preferences and stamps stay in the local SkyProgress profile. Device reminders default to off. They use [Unity Mobile Notifications](https://docs.unity3d.com/Packages/com.unity.mobile.notifications@2.5/manual/Android.html) on Android. No remote push server, internet access, exact alarm permission or advertising consent is needed.
- On backgrounding the game, queue at most one alert. A requested save has priority, then the opening day of a festival, then a daily challenge. Giving festivals precedence on opening day keeps daily reminders from hiding every festival. The scheduler targets a minimum of 24 hours between reminders and a maximum of two in seven days. The Android delivery time can differ from the target.
- On return, cancel the old schedule and check the saved notification identity. A tap waits for startup, privacy choices and entry to Home. A stale destination falls back to the map. A fight or story already in progress takes priority. Finishing or abandoning a save invalidates its reminder.
- Campaign, Night Watch and map stage saves have separate destinations. A Watch reminder preserves a pending perk choice. Festival dates follow the local [calendar](../Assets/Emberkeep/Resources/Emberkeep/FestivalCalendar.asset), including the winter window that crosses New Year.
- A daily task uses the local date at the start of a duel. The next day starts after the duel. A backward clock change cannot grant a second stamp for the same day.

## Regression checks

[EngagementChecks.cs](../Assets/Emberkeep/Tests/EngagementChecks.cs) is part of the game’s playtest suite and uses disposable profiles. It covers direct egg hits, live catches, reflects, practice exclusions, old saves, empty and active Night Watch slots, partial progress, stamp deduplication, clock rollback, missed days, cosmetic unlocks, both star goals, a pending perk, ended runs, the winter calendar rollover, opt-out and the two frequency limits.

For hardware testing, also check an overnight reminder, a cold launch, a dismissed reminder, time-zone changes, battery saver, permission revocation and a disabled notification channel. Check play on the narrowest supported landscape screen. Keep the original test APK or profile if comparing progress between builds. Android requires matching app signatures for an in-place update.

## Build and verification notes

- Build with Unity 6000.7.1f1 and the existing AndroidTest entry point. This uses a debug signing key for an ARM64 test APK, Android minimum API 26, version 1.0, code 3. No Play upload or release signing is involved.
- The editor checks run SkyProgress.CheckEngagement, SkyProgress.CheckStarProgress, CampaignSave.Check and SkyProgress.CheckMonetization. The APK checks use apksigner and `python3 Tools/check_test_ads.py --offline Builds/Android/Emberkeep-Engagement.apk`.
- In Unity Play Mode, the replay button selected the correct stage and Find Fight opened Cinder with the daily objective. The Android emulator exercise covered permission denial, opt-in, festival scheduling, test delivery, tapping the alert and cancellation. A reminder test is explicitly requested and separate from regular scheduling limits.
- Implementation references included Unity's uGUI guide, Basic Layout, Rect Transform, Multiple Resolutions, Event System, Input Modules, Graphic Raycaster and TextMesh Pro. Pipeline references included Package Manager, Build and Compilation, Capture, Scripts, Wait, Runtime and Editor Lifecycle. The Unity CLI references covered Play Mode Verification, Integration and Run, Test & Build.
