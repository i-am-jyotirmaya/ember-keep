# Ember Keep battle review

## What the player can do

Pip can move along the wall, catch live hens for plain and elemental eggs, collect roasts for health and reflect incoming shots. Eggs hit a dragon only at the end of their flight. Players can lead a moving dragon, dodge, or bait an attack away from a hen. Campaign upgrades change how much risk they can take. The map adds permanent gear, chapter replays and a survival run in Night Watch. Practice, the story reader, cosmetics, achievements and daily tasks support that loop.

## What changed

| Problem | Change | What to watch in playtests |
| --- | --- | --- |
| A tap committed ammo before the player could adjust the shot. | Hold and drag in the sky. Dots trace the actual egg arc. Movement stays locked until release. Right-click or use the touch Cancel button to abandon the shot. | A finger can cover the center of the ring. Ask tablet players to aim at a jaw and a wingtip. Consider an optional raised sight if they consistently aim low. |
| A missed input and an empty basket felt similar. | A pulsing **NO AMMO** appears beside the empty basket. The dotted line disappears. | Watch whether new players find the net. If they stay still, point toward the closest live hen after a short delay. |
| Star rules were easy to forget once combat started. | A panel on the left shows victory, accuracy and health. Mint indicates a condition currently met. Gold means already saved. Earlier stages identify the scoring stage. | Check readability with two dragons and temporary status badges. The panel can cover part of a wing near the left edge. |
| Book I asked players to repeat the same basic plan. | Glacia rewards pairs of consecutive hits with an egg. Bramble resets shield cooldown on a live catch. In the first paired fight each reflected attack adds up to three eggs. | Compare catches, returns and time to win between rounds 2, 4 and 6. Check whether strong players can ignore the flock entirely in round 6. |
| Android offered items without a working checkout. | The dedicated test APK uses local simulated delivery. The package and save are separate from Play. | Look for **TEST SHOP** and **NO CHARGES**. No real orders or account restore are involved. |

## Special encounters

The 88 chapter IDs, stage counts and boss finales stay in place. The numbers in the table are global mission numbers. Both special encounters use stage 1. Each book also has an optional flock escort between Chapters 4 and 5. See the [campaign playtest](CampaignBalance.md) for timings and retry counts.

| Book | Moving bells | Shared shields | Attacks per escorted hen |
| --- | --- | --- | --- |
| 1 | 3 | 7 | 1 |
| 2 | 9 | 16 | 1 |
| 3 | 21 | 25 | 1 |
| 4 | 36 | 31 | 2 |
| 5 | 42 | 46 | 2 |
| 6 | 57 | 52 | 2 |
| 7 | 63 | 67 | 3 |
| 8 | 69 | 73 | 3 |
| 9 | 84 | 79 | 3 |

- **[Flock escort](../docs/product-validation/evidence/campaign-escorts/README.md)** appears in the chapter gallery. Opening the card previews the fight. Choose **Play Escort** to start or continue to the next chapter. [Shoot during the orange warning](../Builds/Android/BonusReview/hen.png) to interrupt a cast, or roll into the marked lane and reflect. The dragon leads the hen. Three hens cross individually and bring fresh eggs. Save two to win. The other goals are saving all three and interrupting two casts. The first win pays 80 gold and 2 ore. Replays pay 15 gold. [Escort stars](../docs/product-validation/evidence/campaign-escorts/won.jpg) persist separately from chapter stars and checkpoints.
- **[Moving bells](../Builds/Android/BonusReview/bells.png)** replace the health race with three targets. Aim ahead of the gold bell so the egg reaches it at impact. Green marks completed bells. The order rotates by book. Play three to six notes. The gold ring contracts as the next bell prepares to light. A reflection skips the wait and freezes the bells for three seconds.
- **[Shared shields](../Builds/Android/BonusReview/linked.png)** block plain eggs while both dragons are protected. Reflect a shot to gain up to two eggs and expose the other dragon for five seconds. An elemental egg opens the shield it hits. Aim at the mint ring while the countdown runs. Defeating either dragon breaks the link permanently.

## Earlier bonus and control checks

- Unity Play Mode passed the combat suite with the special encounters. The checks include every book’s placement, escort success and failure, shield-only saves, bonus reward persistence, bell order and freeze, linked barriers, the Book I forge and checkpoint reloads. A separate menu-to-results run saved three hens, interrupted three casts and awarded three bonus stars without clearing chapter 1.
- The updated ARM64 [test APK](../Builds/Android/Emberkeep-TestShop.apk) passed the offline package audit. A temporary Android emulator at 1200 × 900 opened the [bonus selection](../Builds/Android/BonusReview/bonus-tablet.png), started [the escort](../Builds/Android/BonusReview/play-tablet2.png), registered [drag and release](../Builds/Android/BonusReview/play-touch.png) and displayed the [two-hen loss and retry screen](../Builds/Android/BonusReview/tablet-result.png). Unity returned to StandaloneOSX with no console errors. Build warnings concerned the Android resolver, TextMesh Pro and the missing live Google Play license key. The test shop remains offline.
- The screenshots under `Builds/Android/BonusReview` show the new encounters. The earlier aiming and shop tests below describe the previous build.

- The existing Unity project runs in `Assets/Scenes/SampleScene.unity` with a uGUI and TextMesh Pro HUD. The runtime scripts extend that canvas. No scene edits or new packages were needed.
- In the open Unity editor, `EmberGame.CheckCombat` passed using an isolated profile. It includes practice, checkpoints, saved stars, shop and combat checks. Added coverage includes cancellation, tracking one finger, comparing the preview with the launched arc, empty and refilled states, the three bonuses and simulated inventory persistence.
- The first visual pass exposed dark stars and tight spacing. The revised panel uses silver pending stars and more padding. TextMesh Pro reported no overflow in the sampled states. See [Bramble](../Builds/Android/TestShopReview/aim2.png) and [paired battle](../Builds/Android/TestShopReview/empty2.png).
- A temporary ARM64 Android emulator at 1200 × 900 showed [five eggs while dragging](../Builds/Android/TestShopReview/tabletaim.png), [four after release](../Builds/Android/TestShopReview/tabletshot.png) and [the empty cue](../Builds/Android/TestShopReview/tabletEmpty.png). The [test delivery](../Builds/Android/TestShopReview/delivered.png) and [restart](../Builds/Android/TestShopReview/restored.png) show mortar rank 1, 600 gold and 14 ore. These captures are local build artifacts.
- The APK passed `python3 Tools/check_test_ads.py --offline Builds/Android/Emberkeep-TestShop.apk`. Testing did not cover a physical tablet, hardware gamepad, real payments or a complete campaign balance run.

## Implementation notes

Paths below are relative to `Assets/Emberkeep/`.

| Files | Responsibility |
| --- | --- |
| `Runtime/Challenges.cs`, `Runtime/Encounter.cs`, `Runtime/Chicken.cs` | Run the three encounter rules and move the escorted hens. |
| `Runtime/SkyAtlas.cs`, `Runtime/SkyInfo.cs`, `Runtime/SkyCards.cs`, `Runtime/Voyage.cs` | Preview, play and replay an escort in the chapter gallery. Keep its stars separate from chapter stars. |
| `Tests/ChallengeChecks.cs`, `Tests/CheckpointChecks.cs` | Check special encounters and campaign compatibility. |
| `Runtime/EmberGame.cs`, `Runtime/ControlMenu.cs`, `Runtime/Practice.cs` | Capture a shot on press and fire on release. Update the guide and practice prompts. |
| `Runtime/Fireworks.cs`, `Runtime/Siege.cs` | Preview and launch through the same shot model. Apply catch and hit bonuses. |
| `Runtime/Hud.cs`, `Runtime/Expedition.cs`, `Runtime/SkyProgress.cs`, `Runtime/SkyRoute.cs` | Display the ammo cue and star conditions, share scoring rules and assign early bonuses. |
| `Editor/EmberBuild.cs`, `Runtime/KeeperStore.cs`, `Runtime/SkyShop.cs` | Extend the Editor simulation to the isolated Android test package. Hide online restore in test mode. Keep existing Unity IAP calls for configured Play builds. |
| `Tests/Playtest.cs`, `Tests/MonetizationChecks.cs` | Extend the project's checks. |

Updated [controls](../README.md) and [shop guide](ShatteredSky.md). Pre-edit copies are in `Backups/BeforeAimAndShop/`. Unity rebuilds dynamic TextMesh Pro atlas caches during player builds.

### References consulted

- Unity CLI and Pipeline guides including `playmode-verification-loop.md`, `build-run-test.md`, `connectivity.md`, `editor-lifecycle-and-observability.md`, `scripts.md`, `build-and-compilation.md`, `wait.md`, `runtime.md` and `capture.md`.
- `ugui-skill.md`, `unity-cli-commands.md`, `ui-visual-design.md` and installed package guides for Canvas, Canvas Scaler, multiple resolutions, basic layout, Rect Transform, the event system, input modules, Graphic Raycaster and TextMesh Pro.
- Unity IAP 5.6.2, `pre-check.md` and `api-notes.md`. The live billing review covered [initialization](https://docs.unity.com/en-us/iap/set-up-in-app-purchasing), [catalog](https://docs.unity.com/en-us/iap/code-catalog), [purchases](https://docs.unity.com/en-us/iap/purchases), [restoration](https://docs.unity.com/en-us/iap/restore-purchases) and [verification](https://docs.unity.com/en-us/iap/receipt-validation).
