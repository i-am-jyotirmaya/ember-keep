# Illustrated menus

[Android test APK](../../Builds/Android/Emberkeep-TestAds.apk) · [Completed chapter](ChapterComplete.png) · [Star goals](FirstBook.png) · [Stage goals](Chapters.png) · [Forge](Workshop.png) · [Shop](Shop.png) · [Night Watch](NightWatch.png)

Open **World Map** from the title screen. Swipe or drag the cards, turn the mouse wheel, or drag the gold scrollbar. Tap a card to see its details. Buying, crafting and starting a fight each have their own button.

| Menu | What to look for |
| --- | --- |
| [Chapters](Chapters.png) | Each card shows a scene from its chapter. The gold frame follows your selection. Stars show which goals you have earned across all wins. Only the selected chapter shows stage buttons. You can still read a locked chapter. |
| [Forge](Workshop.png) | Stars show ranks, a check means you have the gear, and a plus means you have enough materials and progress to craft the next rank. The panel shows the next cost. |
| [Shop](Shop.png) | Bought marks a direct purchase. Owned means you already have the benefit through crafting or a bundle. Both disable repeat purchases of permanent unlocks. Supply packs retain their price and can be bought again. |

The top row counts gold, ore and diamonds from left to right. The screenshots predate the [revive update](../AdsAndRevives.md). Each remaining winged-heart token converts to three diamonds.

## How to earn chapter stars

The [bottom strip](FirstBook.png) explains the goals for the selected stage. Each chapter has three stars. Win its final stage as many times as you like to earn them.

| Icon | How to earn the star |
| --- | --- |
| Trophy | Win the final stage. |
| Target | Win with at least 70% accuracy. |
| Red heart | Win with at least three hearts left and no revive during that fight. |

### Reading the checklist

After a [chapter win](ChapterComplete.png), green ticks mark every goal you have earned in that chapter. A grey icon, grey text and an empty circle show what’s left. The three stars on a [completed chapter card](GoalTicks.png) follow the same order from left to right. The first is for winning, the second for accuracy and the third for hearts. The checklist stays visible when you select an earlier stage of a completed chapter. Book I also shows it [between rounds](UpgradeGoals.png) and at victory.

**Stars carry over.** Once you earn a goal, it stays checked. You can earn the bonuses in either order. Repeating a goal keeps its star and leaves the other goal available.

For example, the [first win](ChapterComplete.png) earned the win and hearts stars with 67% accuracy. The [replay](ReplayComplete.png) reached 80% accuracy after a revive. The hearts star stayed checked, so the chapter now has [all three stars](ThreeStars.png).

[Older saves](OlderSave.png) kept only the star count. A two-star record keeps both stars and shows a tick for the win. Question marks mean the save cannot tell which bonus you earned. The next bonus you earn confirms that goal. You can collect the other bonus on a later win.

Earlier stages award gold and save your progress. When you reach the final stage, the checkpoint message appears above the stage title so you can still see the star goals.

On other screens, the blue information emblem marks tips and shop messages. A padlock explains what to clear next. Gold four-point stars separate details. The strip stays in place while the cards scroll.

## Controls

Use **Tab** or the controller shoulders to change tabs. **Up** and **Down** move between card rows. **Left** and **Right** move through individual items or stages. **Enter** or the south button activates the main action. **2** or the west button activates the secondary action. **Esc** or the east button goes back.

[See the first book](FirstBook.png) · [Icon sheets and generation prompts](Icons.md)

## Implementation

The existing uGUI Canvas in [SampleScene](../../Assets/Scenes/SampleScene.unity) creates the menus at runtime. Neither scene changed and no packages were added.

| File | Role |
| --- | --- |
| [SkyCards](../../Assets/Emberkeep/Runtime/SkyCards.cs) and [SkyAtlas](../../Assets/Emberkeep/Runtime/SkyAtlas.cs) | Reusable card grid, scrolling, input, balances, stage selection, rewards and equipment. |
| [SkyInfo](../../Assets/Emberkeep/Runtime/SkyInfo.cs) and [SkyProgress](../../Assets/Emberkeep/Runtime/SkyProgress.cs) | Goal checklist, saved outcomes for each chapter and shared scoring thresholds. |
| [EmberGame](../../Assets/Emberkeep/Runtime/EmberGame.cs) and [PendingGoal](../../Assets/Emberkeep/Resources/Emberkeep/PendingGoal.shader) | Show the checklist during original campaign upgrades and victory. Dim pending icons and clip grey stars to the gallery viewport. |
| [Inlay](../../Assets/Emberkeep/Runtime/Inlay.cs), [ControlMenu](../../Assets/Emberkeep/Runtime/ControlMenu.cs) and [CollectionMenu](../../Assets/Emberkeep/Runtime/CollectionMenu.cs) | Gold divider for headings, hints and results using a TextMesh Pro sprite. |
| [Chronicles](../../Assets/Emberkeep/Runtime/Chronicles.cs) and [Storybook](../../Assets/Emberkeep/Runtime/Storybook.cs) | Share the story illustration crop for each page and card. |
| [SkyShop](../../Assets/Emberkeep/Runtime/SkyShop.cs) and [KeeperGoods](../../Assets/Emberkeep/Runtime/KeeperGoods.cs) | Offer details, permanent ownership and supply purchase history. |
| [KeeperIcons](../../Assets/Emberkeep/Runtime/KeeperIcons.cs), [EmberBuild](../../Assets/Emberkeep/Editor/EmberBuild.cs) and [Hud](../../Assets/Emberkeep/Runtime/Hud.cs) | Icon selection and texture import, plus illustrated between-round upgrades and revive options. |

The game remembers supply purchases in the local player profile after observing a paid balance. Spending the supplies keeps the badge. Earned materials and pass bonuses do not trigger it. A fresh installation cannot reconstruct a fully spent supply purchase from a zero balance. These display flags never grant items. The existing [store setup](../ShatteredSky.md) still controls billing. The Editor simulates purchases. The Android test build has real purchases disabled.

## Verification

Twenty-one reward simulations, 68 checklist checks and six JSON reloads covered both bonus orders, repeated goals, weaker replays, replay payouts, older saves, checkpoints, book endings and changing screens. [Playtest](../../Assets/Emberkeep/Tests/Playtest.cs) checks that goals survive saving and reloading between wins. The four card patterns matched the saved goals. The same checklist appeared on all seven upgrade screens and the victory screen, then returned to the map without leaving a duplicate.

The star guide was checked in 34 menu states with 950 visible labels. The checks covered gold dividers, checkpoint returns, locked stages, story mode, shop messages and Night Watch. The strip had no text overlap or overflow and never intercepted pointer input. Eighteen scoring checks covered 69%, 70% and 71% accuracy with 2.5, 3 and 4 hearts, both with and without a revive. Another pass checked 472 inline separators in the controls, collection and storybook.

Unity 6000.7.1f1 Play Mode checks used isolated progress and inventory. They covered 88 unique illustrations and story returns, 167 mission launches, nine bosses, 259 chapter layouts, checkpoint replay and stage locks. The tests exercised wheel scrolling, drag gestures over cards, clipping, scrollbars, row navigation and keeping the selected card visible. TextMeshPro reported no overflow in those layouts.

The simulated store checks covered duplicate purchases, repeatable supplies, crafting with purchased materials, maximum ranks, restore, loading saved badges, account changes and revoked permanent items. Additional tests verified the 14 temporary upgrade buttons across seven rounds and both revive currencies.

The first visual review prompted clearer navigation icons, a scrollbar grip and filtering for small icons. The second prompted more space between stage buttons and the story preview. The linked 1920 × 1080 Game view captures show the resulting layouts. Temporary test scripts and review captures are in `Temp/IllustratedAtlas`. The star guide review led to shorter goal labels and finer spacing around the gold separators. The first checklist review led to matching the star positions to the individual goals. The second verified the grey stars at the scroll boundary. Backups are in `Temp/restore/IllustratedAtlas`, `Temp/restore/AtlasInfo`, `Temp/restore/GoalTicks` and `Temp/restore/CumulativeStars`.

The Android build succeeded with zero errors. The five warnings comprised three IL2CPP notices, a missing Google Play license key and a diagnostic symbol notice. The test APK passed archive integrity, signature and 16 KB alignment checks. It targets ARM64. Testing used Unity Play Mode, without a physical device or live payment. The Editor was returned to stopped Play Mode with background running and auto-tick off.

The local Unity references used were the uGUI guide, ScrollView setup, visual design guide, Scroll Rect, Scrollbar, Rect Transform, Basic Layout, Event System, Input Modules, Graphic Raycaster and TextMesh Pro. CLI and Pipeline references covered Play Mode verification, connectivity, Editor lifecycle and observability, scripts, build and compilation, wait, runtime and capture.
