# Emberkeep — Campaign, endless mode and monetization research

**Recommended product direction:** a free-to-play, single-player action RPG built around Emberkeep's existing dragon battles. Keep the current Evening Bell adventure as Book I. Add a continuing story across floating islands, persistent equipment, repeatable expeditions and an endless siege. Sell meaningful combat advantages and progression boosts through clearly priced purchases. Every main story chapter should also be beatable with equipment earned through play.

The first expansion should deliver 28 missions in total, with the existing eight battles followed by two ten-mission regions. The longer-term target is 88 story missions plus replayable challenges and survival. All proposed content, prices, progression values and playtime estimates below need playtesting. The game has no measured retention or monetization data on which to base a revenue forecast.

## 1. Market research

| Reference | What the released game demonstrates | Application to Emberkeep |
| --- | --- | --- |
| **Archero** | Action encounters and character equipment coexist with long chapter progression. Its store listing also describes repeatable raids, battle-pass experience and gems as subscription benefits. [Official App Store listing](https://apps.apple.com/be/app/archero/id1453651052) | Permanent mortar, shield and egg upgrades give players reasons to return to familiar battles. |
| **Plants vs. Zombies 2** | EA describes more than 300 levels, 11 worlds, world bosses, repeatable survival areas and upgrades. Its original release also offered purchasable gameplay enhancements. [EA features](https://www.ea.com/en-gb/games/plants-vs-zombies/plants-vs-zombies-2/features), [EA launch announcement](https://news.ea.com/press-releases/press-releases-details/2013/PopCap-Launches-Plants-vs.-Zombies-2-Worldwide/default.aspx) | A small collection of recognizable dragon abilities can support many levels through environments, different encounter goals and boss combinations. |
| **Hades** | The developer describes permanent growth, selectable difficulty modifiers, and an evolving character-driven narrative that rewards repeated attempts. [Supergiant FAQ](https://www.supergiantgames.com/blog/hades-faq/) | Pip, Marigold and the rescued dragons can have new conversations after victories, setbacks and rescue milestones. |
| **Vampire Survivors** | Survivors earn gold during attempts that can improve later runs. [Official poncle site](https://poncle.games/vampire-survivors.html) | An endless siege can award resources for the permanent forge, even when Pip eventually falls. |
| **Angry Birds 2** | Its flock can be upgraded, seasonal events offer repeatable goals, and its Treasure Pass offers free and paid reward tracks. [Rovio game page](https://www.rovio.com/games/angry-birds-2/), [Treasure Pass announcement](https://www.rovio.com/articles/introducing-treasure-pass-in-angry-birds-2/) | Hens, equipment, collectible outfits and seasonal events are natural extensions of Emberkeep's existing cast and wardrobe. |

Sensor Tower reported that hybridcasual in-app purchase revenue increased 37% in 2024, and its H1 2026 market index reported about 23% growth to $2.4 billion in that segment. Broader mobile-game spending growth was comparatively modest in 2025. This supports investigating long-term progression alongside short, accessible battles, with the caveat that market totals cannot predict results for Emberkeep. [2025 market report](https://sensortower.com/press/press-release-sensor-tower-mobile-gaming-rebounds-in-2024-as-player-engagement-and-spending-reach-new-highs), [H1 2026 index](https://sensortower.com/blog/h1-2026-digital-gaming-market-index), [2026 market report](https://sensortower.com/blog/state-of-mobile-2026)

GameAnalytics' 2025 benchmarks identify long-term retention as a challenge for arcade games. The cross-genre median session was around five to six minutes and the middle group of games retained roughly 3.4–3.9% of players at day seven. Emberkeep should test short, satisfying missions with visible goals spanning several sessions. [GameAnalytics benchmarks](https://www.gameanalytics.com/reports/2025-mobile-gaming-benchmarks?hss_channel=tw-153729505)

## 2. What Emberkeep already has

- Pip's move, stop, aim and shoot combat loop, five elemental attack types, reflect shield and hen-based ammo pickups.
- Five dragon species, eight encounters, three pairs, and temporary upgrades chosen between fights.
- Story pictures, an existing ending, a collection screen, achievements and eight outfits.
- A local campaign checkpoint, persistent cosmetic ownership and a diamond wallet. The player begins with three diamonds, earns one per four successful egg hits and can spend three for one revive per duel.
- Android preview and desktop support, with no Unity IAP package in the current manifest. The existing [purchase plan](Purchases.md) proposes a cosmetic purchase and documents billing prerequisites.

The strong foundation is the existing battle encounter. Preserve its timing, animation and distinctive egg mechanic. Use the forge and campaign structure to add depth and the opportunity for paid power. Sources in the project include [Encounter.cs](../Assets/Emberkeep/Runtime/Encounter.cs), [Siege.cs](../Assets/Emberkeep/Runtime/Siege.cs), [ProgressBook.cs](../Assets/Emberkeep/Runtime/ProgressBook.cs) and [EveningBell.cs](../Assets/Emberkeep/Runtime/EveningBell.cs).

## 3. Long campaign — The Shattered Sky (working title)

The current story ends with Pip and Marigold using an unpredictable sixth note to break the eclipse's shadow and bring the five guardian dragons home. Continue from that ending. On the following morning, a distant island rings a broken bell. Its guardian has disappeared, and a fragment of the old shadow is still trapped beneath the island. Pip turns his mortar carriage into a traveling skyship defense station. Each region contains a corrupted bell tower, a mystery about the vanished guardians and a recovered piece of the original sky bell. The final chapters reveal that the eclipse was originally a protective creature whose song fractured when the ancient bell was broken. Pip must reunite the notes to restore it.

| Book / region | Missions | Story and boss encounter | Gameplay addition |
| --- | ---: | --- | --- |
| I — The Evening Bell | 1–8 | The existing five guardians and eclipse ending | Current combat and controls |
| II — Cinderfall | 9–18 | Rescue Cinder's lost flock amid burning islands | Blast vents, nest defense; Cinder elite boss |
| III — Frostglass Sea | 19–28 | Glacia leads Pip through frozen waterways to the missing third bell | Moving safe lanes, ice nests, charged shields; Glacia elite boss |
| IV — The Briar Crown | 29–38 | The roots of an island imprison a guardian | Earth barricades and terrain hazards; Bramble boss |
| V — Stormreach | 39–48 | Vesper and Volta discover a storm-born guardian making echoes | Visible lightning lanes, timed reflection challenge; new storm guardian |
| VI — The Sunken Library | 49–58 | The histories of the five dragons reveal who constructed the original bell | Shielded weak points, limited-ammo trials and rotating elemental vulnerabilities |
| VII — The Hollow Isles | 59–68 | Shadow fragments begin stealing the guardians' songs | Illusory silhouettes, phase-shifting elites and escort missions |
| VIII — The Broken Crown | 69–78 | Pip reunites the bell fragments while the islands drift apart | Multi-phase encounters and paired boss combinations |
| IX — The First Dawn | 79–88 | Restore the first sky bell and free the eclipse guardian | Final original boss, allied dragon assists, satisfying illustrated ending |

An early release contains Books I–III; the remaining six regions are expansion targets. Each ten-mission region can use a cadence of four regular battles, two mission-objective variations, two paired encounters, one elite and one regional boss. Introduce a rule and teach its counter before pairing it with another difficult mechanic. Reuse the current dragons with purposeful new tactics and visual variants, while producing new bosses at major milestones. Keep the same readable play area with at most two simultaneous dragons until the camera, warning indicators and input have been tested for higher counts.

### Example region — Cinderfall

1. **The falling bridge** — defeat a Cinder echo and collect the first forge materials.
2. **Marigold's rescue** — defend a marked nest through three attack patterns.
3. **The smoldering deck** — use safe space between periodic, telegraphed floor vents.
4. **The brass courier** — land a sequence of timed reflections to protect the courier.
5. **Ashwing duel** — fight an ember-armored variant with an exposed weak point after reflection.
6. **Ice over flame** — exploit Glacia's attack effects while facing a Cinder pair.
7. **The trapped bell** — limited-ammo mission with replenishment through successful counters.
8. **The broken span** — paired Bramble and Cinder encounter with alternating hazards.
9. **Fire from below** — elite attack trial featuring the region's mechanics.
10. **The Furnace Heart** — a two-phase Cinder encounter that reveals a shadow fragment and unlocks the next island.

Use the current illustrated story UI for region introductions and boss endings. Between those moments, small scenes at the forge and conversations with freed dragons can carry discoveries and character arcs. Let Marigold's recovered songs be the collection that ties the entire campaign together. Missions should stay skippable into combat for returning players, with the journal available to reread.

Aim for three to five minutes per mission including story and rewards. At that pace, 88 missions represent approximately 4.4–7.3 hours for one successful pass. Optional three-star goals, harder versions, retries and equipment crafting could bring a typical story playthrough toward 8–15 hours. These are design targets based on proposed session timings, subject to real player measurements. Additional chapters can extend the story without requiring a new core combat system.

## 4. Endless mode — Night Watch

Unlock Night Watch after the original eight fights. Every attempt starts at a selected checkpoint difficulty and generates a sequence of waves from a seeded encounter pool. The player takes equipped permanent gear into battle, chooses a temporary forge perk every three waves and faces elites at every fifth wave. Every tenth wave is a more complex boss encounter. Award resources after reached milestones and on defeat. Once a player reaches wave 20, allow a new attempt at wave 11 with a fixed selection of starting perks. Deep progress should earn visibly better rewards.

| Wave range | Encounter rhythm |
| --- | --- |
| 1–10 | Familiar solo dragons, one pair, one elite and a boss |
| 11–20 | Mixed elements, pairs, shifting deck hazards and tighter timing |
| 21–30 | Armored enemies, faster but readable volleys, phase changes |
| 31+ | Rotating validated combinations, elite traits and challenge goals, with optional harder difficulty tiers |

Prototype with enemy health approximately +3% per completed wave within a tier, capped at 1.6× the chosen encounter baseline, and attack speed capped at +25% with explicit minimum warning and dodge windows. Use additional encounter combinations and difficulty tiers after the caps. Test fatigue, projectile overlaps, ammunition availability and the ability to survive without reviving. Avoid ever-growing health values that turn a fight into repetitive shooting.

The mode can run indefinitely because the generator reuses the encounter pool and seeded modifiers. Provide safe suspend points between waves. Keep personal records for highest wave reached with the player's gear. A future fixed-loadout daily challenge can support a comparable leaderboard based on execution. Each mode uses the same combat but a different encounter scheduler and progression rules.

## 5. Permanent progression and the forge

The core repeat loop is **select mission → fight and collect eggs → earn materials → improve equipment → unlock another mission or attempt a harder challenge**.

| Equipment slot | Example progression and decision |
| --- | --- |
| Mortar | Brass barrel → reinforced barrel (+1 base egg damage) → elemental barrel. Alternate fast reload and stronger shot upgrade paths. |
| Shield | Wider reflect window, modest cooldown reduction or increased return damage. |
| Carriage | Acceleration, braking or resistance to ice and ground effects. |
| Egg basket | Starting capacity and elemental egg access, with caps to preserve hen pickups. |
| Hen companion | Marigold variants, elemental egg specialty, small replenishment benefits. |
| Armor | Additional half-hearts, conditional elemental resistance or healing perks. |

Introduce three equipment slots first: mortar, shield and basket. More slots add depth after the initial forge proves its value. Use deterministic recipe unlocks and allow players to inspect exact stat changes before equipping. Channel upgrade choices during an endless run into temporary stacking perks with upper bounds. Keep campaign mission rewards and permanent inventory when the player retries.

Suggested currencies for the expanded game:

- **Gold** for routine upgrades, awarded after missions with smaller repeat-clear rewards.
- **Forge materials** for recipe tiers, earned from objectives, bosses and Night Watch milestones. Five elemental materials eventually support different builds.
- **Diamonds** remain the existing earned currency for the legacy outfits and revives. Add optional purchase-backed offers after a secure wallet is implemented. Account for the existing earnings of one diamond per four landed eggs; preserve the saved balance and existing item prices, and avoid assuming diamonds are scarce.

Use first-clear and objective bonuses alongside smaller replay rewards. Show the next affordable upgrade and what it improves. Start by targeting a meaningful forge unlock within the first three missions and another every few successful missions. Later recipes can require rarer materials from the named region whose guardian grants the ability.

## 6. Pay-to-win features and store design

Paid power should visibly improve a player's chances of clearing a fight, shorten the progression grind and produce higher potential results in unrestricted survival. Keep the economy predominantly single-player and offer viable earned routes to core combat gear. The following USD reference prices are proposed experiments, with actual prices obtained from store product metadata.

| Offer | Example price | What the player receives |
| --- | ---: | --- |
| Founder's Forge (one-time) | $2.99 | Reinforced mortar (+1 base egg damage), small fixed gold grant and a special banner. The same functional mortar is craftable during Cinderfall. |
| Guardian's Shield (one-time) | $4.99 | Shield cooldown of 5.1 seconds from the normal 6.0, before compatible temporary effects and caps. A matching earned shield unlocks during Frostglass Sea. |
| Revival supplies | $1.99 | A fixed three-use revive-token bundle. Redeem a token in place of the existing three-diamond price, subject to the same once-per-duel cap. |
| Smith's materials | $4.99 / $9.99 | Transparent, fixed amounts of gold and forge materials to complete visible recipes sooner. Calibrate amounts against observed earning rates. |
| Guardian equipment bundle | $9.99 | An attainable mid-game armor, mortar and shield set, unlocked once. Present each item's numerical effects and the paid shortcut. |
| Seasonal Keeper Pass | $4.99–$7.99 | A free reward track and a paid track with additional materials, revive tokens, equipment unlocks and cosmetics. Introduce once the game has enough recurring challenges. |
| Bellkeeper Pack | $2.99 | The existing proposed outfit, cannon appearance and victory chime as a supporting permanent offer. |

The paid mortar is a measurable advantage. A plain egg currently deals four damage, so a flat +1 increases direct damage by 25%. Against an 80-health dragon, the number of plain egg hits required falls from 20 to 16, a 20% reduction. Reflections, elemental damage and existing heavy-shot perks change actual battle length. This can be measured in a simple prototype before any real payment work.

Keep gear advantages bounded. For example, limit sustained combined bonuses and retain a minimum shield cooldown and minimum enemy attack warnings. If a player already owns the functional item, show an appropriate alternative reward or hide the duplicate offer. Publish exactly what each fixed bundle grants. Place purchase options in the forge, wardrobe and store, with an optional use-token action on the defeat screen. Preserve the current free retry button. Avoid paid random loot, unlimited revives and aggressive prompts, especially because the playful animals and illustrations may appeal to children.

If a future economy uses purchasable currency, maintain an auditable distinction between earned and purchased balances even if both are displayed together. Keep payment-backed goods recoverable. A fixed, permanent starter offer and a fixed consumable are enough to validate willingness to pay before adding currency packs, campaigns passes or subscriptions.

## 7. Player-facing screens

The title screen can become a navigation hub with **Story**, **Night Watch**, **Forge**, **Collection** and **Shop**. Inside Story, show a scrollable sky-island map, chapter progress and three-star mission goals. The mission detail card shows the dragons, objectives, rewards, equipped loadout and Play button. The forge shows equipment slots, the exact next upgrade, price and materials, with no compulsory purchase to proceed. The result screen presents first-clear rewards, stars, Retry and Next Mission. Only after persistent progression works should the shop and seasonal tabs become available.

## 8. Changes needed in the Unity project

| Existing system | Implementation direction |
| --- | --- |
| [Encounter.cs](../Assets/Emberkeep/Runtime/Encounter.cs) and `Raider` | Replace the eight-entry campaign array as the sole source of gameplay with a mission catalog. Use stable mission IDs, region, encounter species and tactics, sky/deck theme, objectives, difficulty parameters and reward references. Generate Night Watch encounters using the same definitions. |
| [Siege.cs](../Assets/Emberkeep/Runtime/Siege.cs) | Supply an explicit encounter, player loadout and temporary perk set. Make victory, wave scheduling, recovery and damage modifiers depend on the selected mode. Use a seeded generator and current one- or two-dragon combat. |
| [CampaignSave.cs](../Assets/Emberkeep/Runtime/CampaignSave.cs) | The current format checks an eight-fight sequence, its fixed enemy counts, health limits and a bitmask for forge choices. Add a versioned migration, replace the single linear checkpoint with mission progress plus optional active runs, and store rewards consistently across retries and crashes. An integer bitmask cannot represent 88 unique choices. |
| [ProgressBook.cs](../Assets/Emberkeep/Runtime/ProgressBook.cs) and [Diamonds.cs](../Assets/Emberkeep/Runtime/Diamonds.cs) | Add persistent inventory, recipe unlocks, chapter and mission stars, and new resource types. Preserve earned legacy achievements and diamond balances. Keep transactional reward IDs for first clears and paid grants to prevent duplication. |
| [EveningBell.cs](../Assets/Emberkeep/Runtime/EveningBell.cs), [Storybook.cs](../Assets/Emberkeep/Runtime/Storybook.cs) | Move narrative pages and chapter boundaries into catalog data so new regions can be appended and the original ending remains available. |
| [EmberGame.cs](../Assets/Emberkeep/Runtime/EmberGame.cs), [Hud.cs](../Assets/Emberkeep/Runtime/Hud.cs), [CollectionMenu.cs](../Assets/Emberkeep/Runtime/CollectionMenu.cs) | Support explicit mission and survival modes, a map, forge, equipment inventory and scrolling/paginated mission cards. Existing HUD round labels, hardcoded upgrade choices, eight fixed collection cards and story transitions need dynamic data. |
| New purchase service | Unity IAP product catalog, a test store adapter, authenticated account and an authoritative transaction ledger for purchased resources and entitlements. Process refunds, restores, interrupted and repeated transactions. Keep free offline gameplay available. |

An installed v1 save at any battle or forge should migrate without losing unlocked cosmetics, awarded diamonds or its current Book I checkpoint. Campaign and survival saves should have independent run IDs. Use stable identifiers for each mission, recipe and entitlement, so new regions can be inserted or shipped later without changing old save data.

Google Play's digital-purchase rules generally require its billing system, subject to the documented exceptions. Both Play and Apple's review guidelines require transparent disclosure of purchase odds for paid random items. Apple's guidelines also require restoration for restorable purchases and prohibit expiration of purchased virtual currency. Because Emberkeep's intended age range is still unresolved, evaluate the Play Families monetization requirements before introducing commercial prompts and advertising. [Google Play payments policy](https://support.google.com/googleplay/android-developer/answer/18977446), [Apple App Review Guidelines](https://developer.apple.com/app-store/review/guidelines/), [Google Play Families policies](https://support.google.com/googleplay/android-developer/answer/9893335)

Use server-side receipt verification, record fulfillment idempotently using the provider transaction identifier, grant only verified paid orders and acknowledge them after durable fulfillment. Test delayed payments, dropped connections, refunds, reinstalls and repeat callbacks. Build this on top of the detailed [current purchase plan](Purchases.md). Android's billing guidance recommends secure backend verification and fulfillment, and Unity's IAP documentation identifies remote validation as essential for delivering server-backed virtual goods. [Google billing security](https://developer.android.com/google/play/billing/security), [Unity receipt validation](https://docs.unity.com/en-us/iap/receipt-validation)

## 9. Development sequence

| Phase | Deliverable | Validation |
| --- | --- | --- |
| A — Vertical slice | Preserve the eight missions, add the catalog and save migration, prototype ten extra Cinderfall missions, forge, and one new elite attack. | Old saves load; a new player can clear Book I and equip earned gear; Cinderfall feels meaningfully different. |
| B — Repeatable progression | Night Watch with seeded waves, perk pool, rewards, milestone records and safe checkpoints. | Test at least 30 waves and restarts at different checkpoints; verify no impossible attack overlaps or replay-reward duplication. |
| C — First expanded release | Frostglass Sea, 28 total story missions, polished chapter map, three equipment slots and deterministic upgrade rewards. | Run free and accelerated loadouts through all regions on actual phones; measure defeat, completion and resource flow by mission. |
| D — Paid beta | Founder's Forge and revive supplies, recoverable account-backed purchases, restore/refund flow and telemetry. | License-test interruption, retry, duplicate purchase, refund and restoration. Confirm the earned mortar unlock and free repeat path work. |
| E — Long-term content | Expand toward 88 authored missions with new dragon variants, more abilities, events and optional keeper pass. | Gate each region on playtest variety and progression quality. Add weekly and seasonal challenges only once recurring content and rewards are sustainable. |

Use a small telemetry plan with tutorial start/finish, mission attempts and results, defeat reason, loadout strength, forge purchase, Night Watch wave, store product views, verified purchase, refund and resource source/sink deltas. Evaluate paid and free cohorts by chapter completion, time to upgrade, D1/D7/D28 retention, revive usage, purchase conversion and revenue per player, plus refund and churn rates. Validate privacy disclosures and consent needs before shipping telemetry. [GameAnalytics metric definitions](https://docs.gameanalytics.com/events-metrics-and-filtering/metrics/)

### Decision

Build story progression and endless replay first, using the same catalog and equipment model. Start monetization with a clearly measurable single-player upgrade and fixed revive offer after purchase infrastructure is tested. The first measurable goal is a replayable 28-mission Emberkeep with Night Watch and a compelling forge. Expand to 88 missions once the new loop demonstrates that players want to continue to the next island.
