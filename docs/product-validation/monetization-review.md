# Monetization review

**Checkpoint 4 · closed Alpha.** The Play release keeps the offline LocalTest behavior and the age choice. A synthetic adult who declined both preferences could complete a clearly labeled local [test timer](evidence/checkpoint-4/testad5.jpg) without spending diamonds. The no-answer profile had Free Retry and gem revival without an ad. Build 5 passed the offline checks. Live billing, real ad callbacks, revenue and player trust remain untested. Keep simulated interruptions out of the separate opening study, and evaluate how the pre-play age choice affects the Play experience before expanding distribution.

**Checkpoint 2 study exception.** The [two offline APKs](evidence/checkpoint-2/README.md) suppress the shop, billing initialization, ads, sign-in, age collection and reminder UI. The normal service-enabled path retains its privacy choices. Revives still consume visible in-game diamonds by explicit choice. The new primary action is Free Retry in eligible duels. Night Watch still ends the run. No paid mechanism was added.

## Checkpoint 1 baseline

**M1 — keep the validation cohort free of paid advantages and mock interruptions.** The current evidence justifies testing the game first. No prices, purchases, ads or inventory were changed.

## What is active

- The inspected `Ads.json` uses LocalTest with test rewards and automatic breaks enabled. Live approvals are false and IDs blank. `FamilyReview.json` has no verified chain. The [APK audit](performance-audit.md) found no internet permission, native ad components or PlayVerifier. The test package is separate from Play. `SkyShop` labels simulated inventory **TEST SHOP • NO CHARGES**. Real billing and live ad delivery were not exercised.
- Age choice appears before gameplay. Adults can encounter simulated privacy, sharing and ad UX. `AdSession.Update` rechecks adult status on later launches because a device might be shared. The sampled no-answer path suppressed ads and preserved retry. Even a simulated prompt can spend trust before the game has offered value.
- `BreakSchedule` normally requires a return visit, at least four counted duels and 360 seconds of active fighting, with at most one automatic break per process session and no break in a rewarded duel. `AdSession.ChapterBreak` runs at transitions. The first eligible revive can use a rewarded ad. Development previews have separate overrides. No automatic ad was observed on the tested path.
- Ordinary retries are free. Three starting diamonds can buy an initial revive. Further diamond revives in that duel rise by three each. A revive brings up to three hearts, at least three eggs, two seconds of immunity and clears shots. It forfeits the normal no-revive health goal. Nest loss cannot be bought away. Four credited egg hits earn one diamond, alongside achievement payouts. This competes with cosmetic purchases.

## Where fairness breaks down

| Proposed catalog exposure | Actual rule | Risk and recommendation |
|---|---|---|
| Founder's Forge and Guardian shield | Skip normal recipe gates at clears 10 and 20. Rank one mortar changes a plain egg from 4 to 5. | In the opening encounter, five such hits can deal 25 versus 24 HP. This bypasses the natural first catch or return. Exclude power sales from the initial commercial offer. |
| Guardian bundle | Minimum rank two mortar, shield and armor. Six damage instead of four, standard cooldown 4.2 s rather than 6 s, two half-heart protections. | Changes survival, stars and the meaning of personal records. Keep out of baseline cohorts. Do not remove previously earned or owned rights. |
| Materials and pass | Test materials grant 600 gold and 14 ore. The pass grants 100 gold, three ore and three diamonds per completed book including prior books. | Accelerates gearing and revives. No human evidence yet of a grind worth solving. Do not increase costs to manufacture demand. |
| Auto breaks and ad removal | Optional ad reward can rescue a fight. Automatic breaks can interrupt the next story after a forge. | A sale that removes an interruption is a poor first proposition. Avoid automatic breaks in the research build and never charge to retry. |

**Sequence if retention supports it.** First test demand for a modest one-time cosmetic supporter pack with a clear preview, no combat modifiers and restore support. A self-contained premium story expansion is a later alternative if players finish the campaign and want more. Consider opt-in rewarded inventory only after audience, disclosure, placement and verified delivery review. Never condition core progress on watching. Defer actual offers, entitlements and payment changes for separate approval.

**Verification.** Eight local Python inventory tests with temporary SQLite and mocked services passed. Unity's monetization and ad privacy checks passed. Those tests cover authorization fixtures, replays, restoration, refunds and other local cases. They do not validate real credentials, receipts, payouts, moderation, purchase recovery on a real account or legal compliance. Keep commerce credentials and identity out of analytics. Distinguish simulated transactions from real revenue in every report.
