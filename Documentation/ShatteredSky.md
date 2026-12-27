# Emberkeep • The Shattered Sky

The [Chronicles update](Chronicles/README.md) adds the stage picker, full nine-book reader, new dragon geometry, boss moves, island landscapes and music. This page records the earlier release and still describes the forge, store and payment setup.

[Android test build](../README.md#rebuild-and-test) · [World map](WorldMap.png) · [Permanent gear](PermanentGear.png) · [Night Watch](NightWatch.png) · [Editor shop](TestShop.png) · [Final illustration, spoilers](EndOfBook.png)

## Start playing

In Unity Play Mode, choose **Play → Campaign** or press Enter, then W. Pick an island and use the arrows to browse missions. **Continue** opens the Evening Bell checkpoint when one exists. After Book I it previews the current stage. **Menu → Story** opens the complete illustrated library.

The [Home layout](../docs/product-validation/evidence/home/README.md) keeps destinations on the left. Choose an island to see its chapters, then tap a stage to preview it. **Read This Book** and **Read All Nine Books** are on the Books page. **Read Chapter** stays available beside saved fights. Closing a reading session restores the original selection and scroll position.

Use Tab or the shoulder buttons to switch destinations. Use arrows or the D-pad to browse. Enter or Space activates the gold button. Press 2 for the secondary action or R for the reading button. On a controller, use south to select, west for the alternative and the right stick button for reading. Esc or east goes back one step. **Home** leaves the destination directly.

**The campaign has 88 numbered chapters, 167 regular stages and 9 optional flock escorts.** Each book includes [moving bells, a linked dragon pair and a flock escort](BattleReview.md#special-encounters). The [escort card](../docs/product-validation/evidence/campaign-escorts/README.md) sits between Chapters 4 and 5. Continue from Chapter 4 to see it, or select it in any unlocked book. You can go straight to Chapter 5 and return for the escort later. Completed escorts stay available for replay without interrupting progression again.

Book I keeps its story, practice and temporary upgrade choices. Cinderfall adds nine single fights and a three-stage finale. Each of the next seven islands has nine two-stage missions and a three-stage finale. Stage wins save immediately. Leaving a fight returns to the start of that stage. Use **Read This Book** to revisit the full story, including its ending.

| Book | Missions | What changes |
| --- | --- | --- |
| I · The Evening Bell | 1–8 | Learn to catch hens, fire eggs and return attacks. Clear the book to unlock Night Watch. |
| II · Cinderfall | 9–18 | Protect the flock, dodge eruptions and crack the Furnace Heart's armor. |
| III · Frostglass Sea | 19–28 | Read alternating ice lanes and time returns to open the gate. |
| IV · The Briar Crown | 29–38 | Deal with splitting earth waves and free the root keeper. |
| V · Stormreach | 39–48 | Evade marked lightning strikes and face Nimbus. |
| VI · The Sunken Library | 49–58 | Match rotating elements, break shields and fight with fewer eggs. |
| VII · The Hollow Isles | 59–68 | Watch for dragons disappearing between volleys. |
| VIII · The Broken Crown | 69–78 | Use elemental eggs and returns to open the shell. |
| IX · The First Dawn | 79–88 | The five allies send elemental eggs during the eclipse guardian fight. |

Each mission awards up to three stars on its **final stage** for victory, at least 70% egg accuracy and finishing with at least three hearts without a revive. Stars persist across wins. You can earn accuracy and hearts on separate final-stage wins. First clears earn gold and ore. Intermediate stages and repeat clears pay 15 gold each. The new guardians use the existing dragon rigs, with different names, auras, attacks and phase changes. The map, story text and nine ending illustrations are new. The [research estimates](CampaignAndMonetizationResearch.md) for total playing time remain unverified. Automated fights are short.

### Permanent forge and Night Watch

From **Home**, tap the forge illustration or its label to view permanent gear. The count shows recipes you can afford one at a time. The workshop highlights an available recipe when you open it. Check the cost below the effect, then choose **Craft** or **Upgrade**. The free upgrade choice between Book I battles stays in your campaign checkpoint.

The [shared resource display](../docs/product-validation/evidence/forge-watch/README.md) shows gold, ore and spendable diamonds on Home and its destination pages. Gold and ore include confirmed purchased supplies. A purchase that needs verification adds nothing until delivery. Using purchased supplies requires a shop connection. A pending inventory debit blocks new crafts and temporarily excludes store diamonds.

Tap **Night Watch** to see the Book I requirement, begin a new run, review a saved wave or choose a perk. **End Run** asks for confirmation. Choose **Keep Run** or **Back** to cancel.

| Recipe | Unlock after mission | Each rank adds |
| --- | ---: | --- |
| Egg basket | 2 | 2 starting eggs, up to basket capacity |
| Carriage | 4 | 8% travel speed |
| Marigold | 4 | Hens return 0.7 seconds sooner |
| Scale armor | 8 | Block half a heart on one hit per duel |
| Brass mortar | 10 | 1 egg damage |
| Guardian shield | 20 | Shield recharges 0.9 seconds sooner |

Ranks cost 120 gold and 2 ore, then 340 and 7, then 560 and 12. Ranks two and three unlock after missions 28 and 48. Armor caps at two. Purchased and crafted ranks use the higher value. All gear equips automatically in both modes.

**Night Watch** saves its seed, wave, hearts, perk choices and best wave. Half a heart returns per cleared wave before perk bonuses. Choose one of two perks every third wave. Elites arrive every fifth wave and bosses every tenth. Gold increases in deeper runs. Milestones pay ore. Clear wave 20 to unlock a wave 11 start with three perks. A loss ends the run unless revived. Earned rewards stay with the player. Ending a live run through the Watch screen requires confirmation.

Choose **Revive** or use R or gamepad north to pay 3 diamonds, then 6, 9 and so on. Each revive restores three hearts. When available, **Watch Ad** covers the first revive and leaves the first diamond payment at 3. See [ads and revives](AdsAndRevives.md). A failed flock objective requires a retry.

## Implementation and files

The existing uGUI screens are extended at runtime. No scene or prefab edits are required. Source files are in [Assets/Emberkeep/Runtime](../Assets/Emberkeep/Runtime/).

| Files | Change |
| --- | --- |
| `SkyRoute.cs`, `SkyProgress.cs` | Mission definitions, stage rules, wave generator, saved progress, stars, gear and rewards. |
| `EmberGame.cs`, `Voyage.cs`, `CampaignSave.cs` | Start, continue, retry, victory, defeat, stage checkpoints and restored starting ammo. |
| `Siege.cs`, `Expedition.cs`, `Encounter.cs`, `Lookout.cs`, `Fireworks.cs` | Encounters, objectives, equipment, assists, pacing, warning effects and stage visuals. |
| `Hud.cs`, `SkyAtlas.cs`, `SkyShop.cs` | Title entry, mission selection, workshop, run choices, purchases, revives and input. |
| `KeeperGoods.cs`, `KeeperStore.cs` | Six offers, versioned balances, player sign-in, Google Play through Unity IAP v5 and a simulation for the Editor and the dedicated Android test app. |
| [Archipelago](../Assets/Emberkeep/Resources/Emberkeep/Archipelago.png), [SkyEndings](../Assets/Emberkeep/Resources/Emberkeep/SkyEndings.png) | Two original ImageGen texture sheets. Unity generated metadata for the scripts and art. |
| [Tools/PlayStore](../Tools/PlayStore/) | `verifier.py`, `requirements.txt` and `test_verifier.py` implement and test the inventory endpoint. |
| `Packages/manifest.json`, `Packages/packages-lock.json` | Added Purchasing 5.6.2 and Authentication 3.9.1. Dependencies include Services Core 1.19.1, Deployment 1.8.1 and Deployment API 1.1.3. |
| `ProjectSettings/ProjectSettings.asset` | Unity's Android build added the existing InputSystem_Actions asset to the preload list. |

### Purchase catalogue

**The Editor and the [Android test build](../README.md#rebuild-and-test) simulate purchases.** Open **Home → Shop** and check for **TEST SHOP · NO CHARGES**. The **+** on the resource bar opens [Smith’s supplies](../docs/product-validation/evidence/shop/README.md) for review. The USD amounts below are examples. Test items persist locally in each app. The Android test build uses `EMBERKEEP_TEST_SHOP` and the separate `.testshop` package so it can coexist with Play. It shares progress with previous Test Shop builds. Removing the test app can erase its progress.

The Google Play bundle does not set the test flag. Its purchase actions require a configured verifier, an authenticated session and available products with localized prices.

| Product ID | Type | Test price | Grant |
| --- | --- | ---: | --- |
| `emberkeep.founders_forge` | Non-consumable | $2.99 | Mortar rank 1, raising base egg damage from 4 to 5. |
| `emberkeep.guardian_shield` | Non-consumable | $4.99 | Shield rank 1, reducing normal recharge from 6 to 5.1 seconds. |
| `emberkeep.remove_ads` | Non-consumable | $2.99 | Permanently remove automatic ads. Optional rewarded revives remain available. |
| `emberkeep.forge_materials` | Consumable | $4.99 | 600 gold and 14 ore. Recipe gates still apply. |
| `emberkeep.guardian_bundle` | Non-consumable | $9.99 | Raise mortar, shield and armor to at least rank 2. |
| `emberkeep.keeper_pass_s1` | Non-consumable | $5.99 | One-time Season 1 pass for all nine books. Each completed book gives an extra 100 gold, 3 ore and 3 diamonds, including past books. |

The pass has no renewal. The Founder's Forge grants the damage upgrade only. The expansion uses one ore currency, automatic equipment and fixed recipes. These choices simplify the [original proposal](CampaignAndMonetizationResearch.md).

### Save, purchase and restore flow

The local profile in `PlayerPrefs` at `emberkeep.sky.v2` imports earlier clears with one star and their first-clear rewards. Book I checkpoints, controls, achievements and cosmetics retain their keys. The profile imports the previous diamond balance once, converts local tokens at three diamonds each and records pass claims with the local wallet. The server converts unused purchased tokens from order and spend history. Reinstalling can lose those local entries. The local cache and earned resources are editable. This is designed for single-player play.

The [Unity IAP v5 flow](https://docs.unity.com/en-us/iap/purchases) uses `StoreController` with success and failure callbacks registered before `Connect`, then `FetchProducts` and `FetchPurchases`. A pending order is sent to the backend with its Google purchase token. The backend checks the account, product, purchase status and quantity through [Google Play](https://developers.google.com/android-publisher/api-ref/rest/v3/purchases.products/get). It commits the order under a unique token and returns a complete balance. The client saves that balance before calling `ConfirmPurchase`. Deferred orders show a waiting message. Disconnections retain pending deliveries.

**Restore Purchases** refreshes verified permanent grants, purchased balances and ranks crafted with purchased materials. The five non-consumables are also checked against fetched orders. Purchased spends have a persistent operation ID for retry following interrupted responses. Snapshot versions prevent older responses replacing a newer balance. Refund reconciliation removes revoked direct grants and debits refunded supplies. Already used boosts, crafted ranks and locally claimed pass rewards are not rolled back. Campaign saves do not sync across devices.

## Verification

- In the open Unity 6000.7.1f1 Editor, the existing combat and checkpoint suite passed. Scripted victories exercised 159 expansion stages and 31 waves, including perk choices, elite and boss transitions. Tests used isolated progress and inventory. The original player still had a Book I checkpoint.
- The automated pilot separately beat mission 88's three stages in 16, 15 and 31 seconds with maxed craftable gear in an isolated test profile. That test supplied forge materials directly. It did not measure earning time. Human balance and campaign duration need playtesting.
- Play Mode checks covered all 17 gear ranks and caps, the six simulated offers, material spending, damage and cooldown changes, duplicate pass delivery, the two revive choices, defeat, the wave 11 start and a JSON checkpoint round trip. The first UI review improved the saved-story buttons and removed adjacent islands from the Watch crop. The next added book artwork, clearer workshop states and run milestones. Final in-game captures are linked above. 189 rendered layouts at 1920 × 1080 reported no TextMeshPro overflow.
- Six offline service tests passed with stand-ins for Play responses. They cover missing authentication, invalid orders, retries, concurrency, restore, spending, interrupted confirmations and refunds. Live account authorization and billing still require store testing.
- Final Unity Console showed zero errors. Android built successfully with 375 build warnings, comprising 370 shader warnings, 3 IL2CPP compilation notices, the missing Play license key and a debug-symbol notice. APK archive integrity, package, landscape orientation, ARM64, native alignment and fonts passed local checks. The APK uses debug signing and is for testing only. No device install, real charge, release signing, upload or backend deployment was performed.
- The Editor was returned to stopped Play Mode with background running and auto-tick off. The scene remained clean. Temporary test scripts, dependency copies, captures and the pre-edit backup are under `Temp/`, including `Temp/UIReview`, `Temp/SkyWork` and `Temp/restore/ShatteredSky.68zgv9zb`. Unity may clear these on restart.

## Enabling real purchases

1. In the linked Unity project, enable [Unity Player Accounts](https://docs.unity.com/en-us/authentication/platform-signin/unity-player-accounts), configure the client ID and Android browser return link, and enter the Google Play license key in Unity project settings. Confirm the account can be recovered on a fresh install.
2. Create the six current products above in Play Console for `com.littlehavocgames.emberkeep`. Configure regions and local prices with quantity one. Set up license testers and a test track. Review the [Android release guide](GooglePlay.md), privacy disclosures and permissions.
3. Host [the verifier](../Tools/PlayStore/verifier.py) behind HTTPS. In `Tools/PlayStore`, install `requirements.txt` in an isolated Python environment and run `python -m unittest -v test_verifier`. Set `KEEPER_DB` to an absolute persistent SQLite file with a private writable parent directory. Check `UNITY_PROJECT_ID` and `PLAY_PACKAGE` against the defaults in the script. Configure server-side Google application default credentials with Play Developer API access to the app. Keep credentials outside Unity. The endpoint validates [Unity access tokens](https://docs.unity.com/en-us/services-web-apis/client-auth) and binds purchases to a hashed account ID following [Google Play guidance](https://developer.android.com/google/play/billing/security).
4. Start `gunicorn verifier:app` behind the HTTPS proxy. Keep the database on one durable host, back it up and restrict access. Schedule `flask --app verifier reconcile` hourly in the same environment. Monitor errors and retry failed lookups. Reconciliation checks cancellations and finishes interrupted acknowledgement or consumption. Review the refund policy for already spent items before opening sales.
5. Put the full HTTPS endpoint ending in `/inventory` on a single line in `Assets/Emberkeep/Resources/Emberkeep/PlayVerifier.txt`. Rebuild for the internal track with the correct upload key and version code. The current test APK will remain offline.
6. On a Play-installed test build exercise sign-in, local prices, cancellation, deferred payment, offline retry, interrupted confirmation, duplicate callbacks, restore on another device with the same account, consumed supplies and refunds. Confirm inventory before and after relaunch. Review [Unity restoration](https://docs.unity.com/en-us/iap/restore-purchases) and [receipt validation](https://docs.unity.com/en-us/iap/receipt-validation).

### Development references

The Unity workflow used local CLI diagnostics, integration and Play Mode verification guides, Pipeline connectivity, lifecycle, runtime, compilation, scripting, waiting, capture and package commands. UI references included the uGUI and visual design guides, Canvas, Canvas Scaler, multi-resolution layout, RectTransform, EventSystem, input modules, graphic raycasting, safe areas and TextMeshPro. Purchasing references included the IAP pre-check, new-project path, API and platform notes, installed 5.6 API definitions, [catalogue](https://docs.unity.com/en-us/iap/code-catalog), [Play extensions](https://docs.unity.com/en-us/iap/use-google-play-billing-extensions) and [session management](https://docs.unity.com/en-us/authentication/session-management).
