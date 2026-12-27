# EK-SOP-01 · Shop and resource shortcut

**27 December 2026** · [Local Android Test Shop APK](../../../../Builds/Android/EK-SOP-01/Emberkeep-Shop-Back-TestShop.apk) · [Validation log](../../implementation-progress.md#ek-sop-01)

**Play** opens Home. The fifth row below Night Watch opens the Shop catalog. The treasure chest, label and padding all respond to a tap. The white **+** on the green end of the balance display goes directly to Smith’s supplies. You can review the offer, browse the catalog or leave without buying.

![The green extension follows the bar’s angled edge, with a reflection across the upper half](resource-bar.png)

![All five Home rows and the extended resource bar](home.jpg)

| Shop row | Resource bar + |
| --- | --- |
| ![Catalog starting with Founder's Forge](catalog.jpg) | ![Smith's supplies selected, showing 600 gold and 14 ore](supplies.jpg) |

The [simulated purchase](delivery.jpg) moved gold from 3,620 to 4,220 and ore from 66 to 80. Diamonds stayed at 68. The product, price, grants and purchase controls come from the existing [catalog](../../../../Documentation/ShatteredSky.md#purchase-catalogue). The separate Study build keeps its four rows and omits the shortcut.

## Android phone checks

The API 37 emulator showed five complete rows with single-line labels at all three landscape sizes. The [utility menu](small-menu.jpg) retained Privacy and had no duplicate Shop button.

| Size | Home | Destination |
| --- | --- | --- |
| 1600 × 720 | [Fresh profile](phone-home.jpg) | [Catalog](phone-catalog.jpg) · [Supplies preview](phone-supplies.jpg) · [Test purchase](phone-delivery.jpg) |
| 1280 × 720 | [Updated balances](phone-home16.jpg) | [Campaign](phone-campaign16.jpg) |
| 960 × 540 | [All five rows](small-home.jpg) | [Chapter gallery](small-campaign.jpg) · [Shop](small-shop.jpg) |

Tapping the chest and the Shop label each opened the catalog. The plus opened the resource offer from Home, Chapters and Shop. The preview left balances alone. One simulated purchase credited 600 gold and 14 ore, leaving all three diamonds intact.

## Android Back after a purchase

The previous APK missed the first Back press after a simulated purchase. It also missed that press on a fresh launch without a purchase. In Unity, pressing and releasing Escape in the same input update on a new keyboard reproduced the failure.

[EmberGame](../../../../Assets/Emberkeep/Runtime/EmberGame.cs) now enables the menu Back action at startup. The [regression test](../../../../Assets/Emberkeep/Tests/Playtest.cs) sends both events together and checks that Home opens and stays open on the next update. All eight profiles passed. A separate Play Mode check verified the same input directly after a simulated purchase of Smith’s supplies.

On the API 37 emulator at 1600 × 720, each row below started with a cold launch of the updated APK. After delivery, the first and only Back input was `adb shell input keyevent 4`.

| Shop entry | Simulated purchase | After one Back press |
| --- | --- | --- |
| Resource bar **+** | [Smith’s supplies](back-supplies.jpg) credited 600 gold and 14 ore | [Home](back-supplies-home.jpg) retained 1,800 gold, 42 ore and 3 diamonds |
| Shop row | [Founder’s Forge](back-catalog.jpg) unlocked mortar rank 1 | [Home](back-catalog-home.jpg) retained all three balances |

On a third cold launch, sending the purchase tap and Back consecutively without a delay returned Home with 2,400 gold, 56 ore and 3 diamonds. Those balances persisted on relaunch. Back also returned Home from a preview without a purchase. Holding Back did not dismiss Home.

Campaign still returned from Chapters to Books on the first press and from Books to Home on the next. Testing used the offline Test Shop. Physical phones and Google Play billing remain untested.

## Unity verification

- [KeepHub](../../../../Assets/Emberkeep/Runtime/KeepHub.cs) uses the existing uGUI panels and artwork. Five 124-unit rows fit with 19-unit gaps. Their labels kept the original 33-unit Home size and 30-unit compact size in the 16∶9 Game view. The 88-unit extension has a padded 112 × 112 hit area.
- [SupplyCap](../../../../Assets/Emberkeep/Runtime/SupplyCap.cs) draws the green extension and its upper reflection. The plus moved four units left and changed to white. Gold trim ends at the balance plate. The first preview showed green through the plate. Matching its angled edge removed the overlap, including at [maximum balances](maximum.jpg).
- Raycast checks at 90 points inside and outside the shortcut passed at both 540 and 810 units of balance plate width. The join had zero gap and the padded hit area stayed the same.
- [SkyShop](../../../../Assets/Emberkeep/Runtime/SkyShop.cs) selects the requested item before [SkyAtlas](../../../../Assets/Emberkeep/Runtime/SkyAtlas.cs) displays it. The [navigation tests](../../../../Assets/Emberkeep/Tests/Playtest.cs) covered the Shop row, the plus from Home, Forge and Shop, returning Home, unchanged inventory and the Night Watch confirmation. Eight profiles passed.
- Play Mode checks sampled the left, middle and right of the five rows and the plus. All samples reached their intended buttons. No text overflow appeared in the tested views or six offer previews. A simulated controller cycled from Night Watch to Shop to Campaign and back. Cancel returned Home and submit reopened Shop.
- Opening both shortcuts left a pending Book I upgrade unchanged. Checkpoint, combat, engagement, monetization and privacy checks passed. The test used temporary profiles. The Editor console had no warnings or errors after restoring preferences.

The project uses Unity 6000.7.1f1. The existing [Opening](../../../../Assets/Scenes/Opening.unity) and [SampleScene](../../../../Assets/Scenes/SampleScene.unity) files and package list are unchanged. The local Unity references for the checks were *Designing UI for Multiple Resolutions*, *Canvas Scaler*, *Basic Layout*, *Rect Transform*, *Raw Image*, *Safe Area*, *Event System*, *Input Modules*, *Graphic Raycaster*, *TextMesh Pro Documentation* and the Pipeline commands for scripts, compilation, Play Mode, console and capture.

### Back input verification

- `unity recompile` succeeded. `unity command script eval` drove Play Mode checks in an isolated copy. With a newly added keyboard, the first quick press returned `false` from `ButtonControl.wasPressedThisFrame` and `true` from `InputAction.WasPressedThisFrame()`. [KeepHub](../../../../Assets/Emberkeep/Runtime/KeepHub.cs) passes that action result to [SkyAtlas](../../../../Assets/Emberkeep/Runtime/SkyAtlas.cs) when a destination is open.
- The controller check went from Night Watch through Shop and Campaign, returned to Shop, then canceled to Home and reopened Shop. Combat, checkpoint, engagement, monetization and privacy checks passed. After stopping Play Mode and restoring preferences, `unity command console status` reported zero errors and zero warnings.
- Local Input System references included `ButtonControl.cs`, `polling-actions.md` and `timing-optimize-dynamic-update.md`. Unity CLI references included `common-workflows.md`, `playmode-verification-loop.md`, `integration-advanced.md`, `scripts.md`, `editor-lifecycle-and-observability.md` and `build-and-compilation.md`.
