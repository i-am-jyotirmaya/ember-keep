# Forge, Night Watch and inventory

**27 December 2026 · EK-NAV-06 and EK-NAV-07** · [Local Android Test Shop APK](../../../../Builds/Android/EK-NAV-07/Emberkeep-Forge-Watch-TestShop.apk) · [Campaign and Daily Missions](../home/README.md)

The [current Home layout](../shop/README.md) adds Shop and a shortcut to supplies. The captures below show the earlier four rows.

**Play** opens Home. Each illustration, label and status line belongs to one button. The four status lines appear on Home only, keeping the full width of the current layout available for [chapter previews](header.jpg).

![Home with 360 gold, 5 ore, 3 diamonds, four affordable upgrades and a saved fifth wave](rich.jpg)

## Forge

The count covers recipes you could craft individually right now. Forge opens with an affordable recipe selected when one is available. Only the gold action button commits a craft.

| Before crafting | After one craft |
| --- | --- |
| ![Egg Basket selected for 120 gold and 2 ore](forge.jpg) | ![Rank 1 earned with 240 gold and 3 ore left](crafted.jpg) |

[Home after crafting](after.jpg) shows the same balance and three remaining options. The permanent workshop leaves the [saved Book I upgrade](retained.jpg) intact.

## Night Watch

The page shows the Book I requirement until chapter 8 is cleared. Opening it never begins a wave, chooses a perk or ends a run. **Back** or **Keep Run** cancels the [end-run confirmation](confirm.jpg).

| Pending choice | Wave 5 cleared |
| --- | --- |
| ![Saved wave 4 with both perks available](perk.jpg) | ![Watch with 45 gold and 3 ore earned and wave 6 ready](payout.jpg) |

The perk example uses a separate profile. In the crafting example the automated pilot continued wave 5. [Home after the win](paidHome.jpg) shows wave 6, 285 gold, 6 ore and 7 diamonds. The four additional diamonds came from hits during the fight.

## Inventory

The Unity Editor used temporary profiles and simulated purchases. Each row below shows the resulting totals for that step. No real money changed hands.

| Step | Gold | Ore | Spendable diamonds |
| --- | ---: | ---: | ---: |
| Initial balance | 80 | 1 | 0 |
| Simulated Smith’s Supplies delivery | 680 | 15 | 0 |
| [One Egg Basket craft using earned and purchased supplies](mixed.jpg) | 560 | 13 | 0 |
| [Applied the same restored inventory snapshot twice](restored.jpg) | 550 | 11 | 10 |

The restore supplied 450 gold, 8 ore and 7 diamonds plus the Keeper Pass. The one completed book earned a single grant of 100 gold, 3 ore and 3 diamonds. An older snapshot was ignored. A pending inventory debit disabled crafting and left only the three local diamonds available.

The [navigation checks](../../../../Assets/Emberkeep/Tests/Playtest.cs) ran with zero balances, locked and unlocked Watch, a live run, a pending perk, a pending inventory debit, a completed campaign and maximum balances. The [inventory checks](../../../../Assets/Emberkeep/Tests/MonetizationChecks.cs) include combined spending and repeated delivery. Compare [zero balances](zero.jpg) and [the largest supported counters](max.jpg).

## Android

On a fresh API 37 emulator, [Play](phone-title.jpg) opened [Home](phone-home.jpg) with 0 gold, 0 ore and 3 diamonds. Tapping the row artwork or text opened [Forge](phone-forge.jpg) and [Night Watch](phone-watch.jpg) directly. Android Back returned to Home.

| Delivery at 1600 × 720 | Cold restart at 1280 × 720 |
| --- | --- |
| ![Test Shop after one simulated supplies purchase](phone-delivery.jpg) | ![Home with the same 600 gold, 14 ore and 3 diamonds after a restart](restart.jpg) |

The [Forge before restart](phone-owned.jpg) and [Forge after restart](forge1280.jpg) kept the same inventory and mission requirement. No recipe unlocked just by receiving materials. Physical-device comfort and live billing remain untested.

## Test setup

Unity 6000.7.1f1, uGUI and TextMesh Pro. The Unity CLI ran the Play Mode checks, inspected the console and captured the 2560 × 1440 Game view at 1280 × 720. The review covered safe area, Rect Transform sizing, Canvas scaling, button hit areas, TMP text overflow and the existing game UI style. Editor preferences were restored after testing.
