# Player impact register and balance baseline

The register below preserves the Checkpoint 1 prioritization. Checkpoint 2 results supersede the proposals where indicated. Priority reflects severity and likely exposure. P0 blocks reliable play, P1 materially affects satisfaction or validation, P2 improves polish and differentiation, P3 is optional. Effort for one developer is S up to one day, M two to four days, L five or more days, excluding recruitment and review. Risk refers to technical regression potential.

## Checkpoint 4 · revive input

**R2 · P1 · S / low risk.** On a long frame, Unity UI can finish a revive before the game processes the same touch. The restored duel was correct at the instant of revival, but the touch could immediately fire an egg. A zero-shot control on build 4 went from five eggs to four. This also explained the accuracy drop in the earlier damaged-boss run.

Build 5 records the successful return frame for both revive paths. It ignores combat pointer input only for the remainder of that frame. This protects ammo and accuracy without introducing a timed cooldown. A separate finger starting on that exact frame is also ignored. Check rapid multi-touch on phones. The automated input test verifies a fresh tap on the next frame. [Android before and after](evidence/checkpoint-4/README.md) show five eggs retained on revive and four after a deliberate shot. The offline test reward kept 84% boss health, one egg, 400 points and 25% accuracy. The next hardware pass should include backgrounding while an offline reward is pending.

## Checkpoint 3 · revive continuity

**R1 · P0 · S / medium risk.** A player reported a dragon returning to full health and spinning after revival. That exact visual symptom was not reproduced in the baseline seed. Both revive paths did clear projectiles, restart attack planning, reset phase time, clear statuses and change ammo and cooldowns. A stale result action could reach the restart path. These are confirmed continuity failures.

| Seed 7 or UI check | Before | After |
|---|---|---|
| Paid and rewarded revive | Next attack changed from 1.724585 s to 2.65 s | Both retained 1.724585 s and phase time 16.58028 s |
| Dragon simulation coordinates and health | Both paths already retained 13 HP at (0.58, 372.25) in the probe | Same measured HP and pose. No separate health-only fix claimed. |
| Other shots and state | Defeat or revive cleared remaining shots. Shield timing and ammunition reset. | Lethal shot consumed once. Four other shots survived the regression case. Preserve eggs, active effects, streak timing, movement and shield cooldowns. |
| UI and currency | A delayed retry had no page guard | Simulated gem-button invocation and stale retry retained the same duel at 9 HP and (0.55, 375.88), attack 1.666251 s, clock 17.80031 s. Three gems became zero once. |
| Pip | Advertised three-heart return and two seconds of protection | Same return, capped by maximum life. Zero health would immediately lose the duel. The payment and revive count still apply. |

The fix freezes the defeated duel, continues its existing simulation in place and restricts Retry to valid pages. Existing game saves are unchanged. An actual retry still starts a new attempt. Test both outcomes with a physical device and an authorized test ad before treating the reported spin as closed. No live ads or transactions were used.

**A1 / V1 · P1 · M / medium risk.** The two opening builds previously provided no event evidence. The [measured local runs](evidence/checkpoint-3/README.md) show that a guided reflection, voluntary skip and scored combat can now be distinguished. The Cinder arm includes the concurrent dialogue, timed flashback and focus shade. This compares the complete opening experiences. It cannot isolate the effect of the shade or dialogue by itself. Use [independent participants](playtesting-plan.md) to evaluate clarity, frustration and voluntary return before deciding which opening belongs in the game.

## Checkpoint 2 results

[Side-by-side Android evidence](evidence/checkpoint-2/README.md) · [QA log](implementation-progress.md) · [Performance and saves](performance-audit.md)

| Work | Before | Implemented and verified | Still unknown |
|---|---|---|---|
| F1 · P0 | Two truncated cached inventories threw during construction. | Resize the local array to six, retain existing slot values, zero-fill missing ones and keep the original before the first repair. Ten array fixtures passed two loads each, plus a missing-field fixture. Incomplete remote updates still fail. | No real damaged customer data. Exercise the backup on a disposable persistent profile before distribution. |
| G1/M1 · P1 | The original autoplay sample was on page four at +24.155 s. | The offline control showed the same gate at +25.006 s. The study put Pip into Cinder's attack and displayed the shield prompt at +3.706 s. A scripted pickup was visible at +7.704 s. Both APKs passed the offline checks. | Voluntary reading, early exits, agency, human pickup time and movement transfer. |
| S1 · P2 | One practice step taught a counter after firing. The rescue connection was implicit. | In the new opening, a hen actually occupies the target lane. Compare guarded and unguarded tests with the same seed. Only the former kept the bird live and reported the rescue. Unbanked practice points and gem progress are hidden. | Whether players notice and can repeat or describe the rescue. |
| G2 · P1 | Eight early probe times produced no shot or new notice. | A reload bar and a 480 ms rejection label share the basket. Thirty cadence cases cover 100–800 ms at 30, 60 and 120 Hz. A valid edge fired once or was explained. Exact boundary follows readiness. Cancel remains silent. Two Android taps 251 ms apart produced one shot and Too Soon. | Physical input latency and readability with thumbs on the display. |
| G3 · P1 | Skip set the only completion flag. The defense cue existed only on frozen fire. | A legacy bit suppresses repeat prompts. Separate local flags record skipped, completed and replayed exits. Old outcomes remain unknown. Eligible first Cinder threats repeat the ring until a live return. Android capture and simulation checked it. | A frozen success is weak evidence of live timing skill. Check unprompted dodges and defense in Glacia. |
| G5 · P1 | The round card included earlier rounds and gave paid revival equal emphasis. | A synthetic 8/8 plus one new miss and three prior returns showed 89% run accuracy, 0% round accuracy and zero round returns. Lethal hit and delayed burn produced different tips. Free Retry kept three diamonds on Android. Night Watch keeps End Run and flock loss keeps its objective hint. | Verify multi-button reachability on smaller physical screens. No real transactions or ads were tested. |
| T1 · P1 | The unchanged revive controls generated 4,000 allocation samples in 1,000 polls. | Rebuild only on a state change or new panel. Zero samples in the repeated idle test. The clock, simulator and damage rules are untouched. | No inference of faster mobile rendering. Device profiling remains open. |

**Why use the first attack?** A full scored boss battle before instruction would expose new players to an unexplained death and then risk erasing apparent progress during the flashback. Instead the study reverses the existing safe rehearsal once. Cinder attacks, Pip asks why, the player protects Marigold, collects three eggs and lands one hit. Story then opens the four original pages with a skip and leads into a fresh scored duel. There is no extra mandatory fight. Continue, Guide practice, map selection and service-enabled startup retain their routes. Early Skip exits the rehearsal without granting mastery or campaign rewards.

**Balance decision.** B1 and B2 remain deferred. All 768 Book I rows and 177 full-route rows reproduced byte for byte. That is regression evidence only. Do not change cooldowns, health, ammunition, AI or rewards on this basis. The original movement lesson remains available from How to Play. A critical observation in the new arm is whether skipping that exercise makes later dodges or catches harder.

## Checkpoint 1 proposed order

| ID | Priority and evidence | Problem and proposed change | Expected impact | Effort / risk | Before → validation for the next build |
|---|---|---|---|---|---|
| F1 | P0 · reproduced | Short cached paid rank arrays prevent constructing combat. Normalize at profile load with a recoverable original and preserve valid fields. | Affected players can play without resetting progress. | S / medium | Two synthetic failures → all [save fixtures](performance-audit.md#save-integrity) reach Arrival with equivalent legitimate balances. |
| G1 | P1 · observed | Age, brand sequence and four story pages precede practice. In a strictly offline, no-ad research build, start with one illustrated line and a visible Play action. Keep the full intro optional in the reader. Allow gameplay without age collection only when all age-dependent services are disabled. | Earlier agency while preserving context and safeguards. | M / medium | Page four visible at Play +24.16 s → target median ≤10 s from Play to first pickup, record cold launch separately. Verify every consent branch and old Continue. |
| G2 | P1 · reproduced | Early releases disappear. Show readiness on the basket during reload and a single brief blocked cue at the cannon on a rejected release. Preserve moving priority, no queue and slide-down cancel. | Distinguish reload, movement, empty and miss. | S / low | No new notice at 650 ms → every valid attempt fires once or signals the correct state. No cue for cancel. Check 30/60/120 Hz and substeps. |
| G3 | P1 · observed and code | Practice freezes the threat. Skip persists completion. Keep that safe rehearsal, then echo its ring on the first **moving** Cinder threat and fade it after an unaided success. Record skipped, replayed and mastered separately. | Transfer shield skill to real play without trapping learners. | M / medium | Skip from Move sets TutorialDone → preserve legacy bypass, store mastery separately, count no false completions. Compare first free return, cooldown waste and Glacia exits. |
| G5 | P1 · observed and code | Defeat emphasizes payment. In a continuous run the card labels the round but displays cumulative `Accuracy` and `Returns`. Use round deltas, retain run score separately, make free retry primary and offer one relevant hint from the last damaging event. | Fairer failure and an actionable next attempt. | M / medium | [Loss card](evidence/death.jpg) → test second-round misses after an accurate first round, burns, mixed causes, depleted flock and Night Watch End Run. Verify one-tap retry and no automatic spend. |
| B1 | P1 · simulation | Outcomes depend strongly on guarding. First ship G2/G3 to a test variant. Only if novices still struggle, test a longer first Glacia warning with an earlier lane cue using a single tuning flag. | Reduce surprise while retaining the skilled route. | M / medium | 0/12 vs 12/12 controlled comparison below → rerun fixed seeds, then compare unassisted defense and retry. Do not infer a needed HP change from these runs. |
| T1 | P1 · measured risk | Emulator pacing and package size warrant device profiling. Isolate startup loads, UI allocation and save flushes. Optimize only proven hot paths. | Prevent stutter and failed starts on actual devices. | M / medium | Two low-FPS traces → [device acceptance procedure](performance-audit.md#device-gates-for-checkpoints-2-and-4). |
| A1 | P1 · code | No engagement events. Separate consented local QA from production and add outcome-based collection and private reporting. | Find drop-offs without changing play or requiring connectivity. | L / high | No denominators → reconcile known scripted traces, blocked collection, offline retry and private access. [Design](analytics-design.md) |
| V1 | P1 · unknown | No independent first-session or voluntary-return evidence. Conduct an unassisted cohort with optional feedback. | Distinguish real issues from predictions. | M / low | Zero observations → ≥20 independent first sessions, with organic returns separated. [Protocol](playtesting-plan.md) |
| M1 | P1 · code | Simulated advantages and timers could distort testing. Isolate monetization QA and remove mock offers from the research variant. Keep commerce off. | Cleaner trust and retry measurements. | S / medium | Offline Test Shop and age gate → no ad, purchase or account prompt on the research path. Rerun existing privacy and entitlement tests. |
| G4 | P2 · observed and code | Small text, layered HUD, shake and one mute. Trial optional reduced shake and fewer decorative particles, independent cue volume, clearer lane shapes. Never hide warnings. | Better control and readability under pressure. | M / medium | Two layouts sampled → test both hands, cutouts, large fingers, low brightness and muted play in paired fights. Compare warning recognition. |
| R1 | P2 · hypothesis | Temporary upgrades, permanent crafting, stars and map continuation compete. Label duration and preview the next attainable skill goal using existing results UI. | Clearer reason to replay and fewer wrong-path starts. | M / low | No human baseline → ask players what persists and observe a self-selected replay. |
| B2 | P2 · simulation | Root Keeper ammo drought, repeated Mirror encounters and short Voice of Night may flatten later play. Log dry time, failure reason and exposed windows before varying a single parameter or rotation. | Less helpless waiting with challenge preserved. | M / medium | 22.2 s dry on one loss, 22 Mirror wins, 16.7 s late boss → compare distributions across seeds, gear and humans. |
| S1 | P2 · code | Catch and counter are memorable together but presented as separate tasks. Highlight a real return that saves a hen, using existing cue art. | A more legible signature moment. | S / low | No identification data → spontaneous recall and unaided protection. [Options](signature-mechanic.md) |
| K1 | P2 · observed | Conflicting names and obsolete screenshots. Align the draft and prepare new accurate captures after gameplay stabilizes. | More accurate expectations. | S / low | [Brand evidence](marketing-strategy.md) → blind thumbnail and listing comprehension test. |
| K2 | P3 · code | Existing previews cannot reliably replay every fight. If needed, add an editor-only seeded launcher with an isolated wallet and cosmetic HUD toggle. | Faster authentic clips. | M / medium | Three preview dragons → two repeatable captures per selected moment, no debug UI in production. |
| S2–S4 | P3 · proposals | Additional interaction variants could deepen positioning, at a cost to readability and tuning. Defer to the [ranked options](signature-mechanic.md). | Only worthwhile if the current signature fails recall. | M–L / medium–high | No prototype → compare comprehension and replay against S1, one variant at a time. |
| G6 | P3 · hypothesis | Haptics might help silent play. Test an optional short return pulse only if visual feedback proves insufficient. Avoid global hit-stop during timed hazards. | Tactile confirmation with minimal distraction. | S / low | No current pulse → verify user opt-out, unsupported devices, comfort and no frame impact. |

## Combat facts that constrain fixes

- `Siege.Step` advances in substeps of at most 10 ms under `EmberGame.Advance`. Movement wins over shooting. Acceleration is 6.8 normalized units/s² toward a base speed of 0.56. Braking precedes the 180 ms settling delay. A shot plants the cart for 360 ms. Reload is 680 ms by default, 480 ms with fast fire. Root, stun, chill and jam have different consequences. Do not buffer a shot after the player has decided to dodge.
- A Unity probe used a stationary Cinder duel and one initial shot, then one fresh firing edge per separate case. At 100, 200, 350, 400, 500, 600, 650 and 680 ms, total fired stayed **one** and `Notice` was empty. At 700 and 800 ms it was **two**. The exact boundary depends on update order and floating point. `Fireworks.Draw` does dim a held sight during reload. A quick touch release loses that sight. This measures software eligibility, not touch latency.
- An egg takes 225–695 ms by formula. Contact resolves on arrival, with the projected pose, not along the visible flight path. The first dragon has 24 HP, Glacia 40, Bramble 68, Volta 60, the refill pair 52+48, linked pair 40+40, twins 56+56. Mission 3 is a bell target challenge rather than a 56 HP duel.
- Five hearts, five starting eggs, twelve capacity and four hens. One shared six-second respawn clock before upgrades. A basic fire hit can cost half a heart on contact and another half through burn. A successful return deals five base damage, carries the element and spends no egg. The 370 ms base shield can convert normal projectiles from 82% progress until impact if aligned. That **activation duration** differs from the effective input window. Normal cooldown is six seconds.
- The first win pays 80 gold and 1 ore. The first basket recipe opens after two clears and costs 120 gold and 2 ore. Optional escorts can accelerate materials. Permanent upgrades also apply when revisiting early fights. Compare first-time with replay, map with campaign and equipped with unequipped before tuning.

## Book I policy experiment

**Synthetic.** Each entry is wins out of 12 independent starts at that mission. Full health, default equipment, no temporary upgrades, revives or purchases. Each policy ran 96 trials. A second identical run produced the same CSV byte for byte. It is a replication check, not another sample. [Raw results](evidence/simulated-book-i.csv) · [Replay method](evidence/method.md)

| Policy | Cinder | Glacia | Bells | Bramble | Volta | Refill | Linked | Twins | Wins / 96 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Beginner proxy | 11 | 0 | 9 | 0 | 0 | 0 | 0 | 0 | 20 |
| Same proxy with timed guard | 12 | 12 | 12 | 11 | 12 | 6 | 4 | 1 | 70 |
| Average proxy | 12 | 12 | 12 | 12 | 11 | 12 | 12 | 11 | 94 |
| Skilled proxy | 12 | 12 | 12 | 12 | 12 | 12 | 12 | 12 | 96 |
| Aggressive | 12 | 12 | 12 | 0 | 0 | 0 | 0 | 0 | 36 |
| Defensive | 12 | 12 | 12 | 12 | 12 | 11 | 10 | 5 | 86 |
| Stationary shield only | 12 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 12 |
| Stationary shooting only | 0 | 0 | 12 | 0 | 0 | 0 | 0 | 0 | 12 |

**Interpretation.** The beginner policy still knows pickup locations and reads the projectile list. It does not represent a measured player. Without guard it can hold position waiting for protection that never activates. Enabling guard left Glacia mean accuracy near 22% (22.08 → 22.75) but yielded 4.17 returns on average. This points to teaching timing and alternatives. It does not demonstrate an unavoidable wall. Aggressive play can still beat Glacia. Standing and reflecting trivializes Cinder alone, an acceptable first victory. Waiting for shield readiness before shooting stretches the sixth stage to a mean 48.2 s across outcomes versus 19.7 s for the skilled policy. That comparison also changes aim and cadence, so it cannot rank forge choices.

## Full route

A separate `CampaignSweep` pass 42 used the existing aim-leading pilot, automatic earned crafting and campaign-map checkpoints. [177 attempts](evidence/simulated-campaign.csv) produced **176 wins, one loss and no timeout**. Combat summed to 3,188.5 seconds including escorts and the failed attempt. No story, menu or human reaction time is included.

| Book | Main stages | Win mean, seconds | Winning boss, seconds | Boss hearts left |
|---|---:|---:|---:|---:|
| I | 8 | 14.7 | 29.0 | 5 |
| II | 12 | 17.9 | 26.7 | 4 |
| III | 21 | 17.9 | 20.6 | 5 |
| IV | 21 | 15.7 | 38.8 | 0.5 |
| V | 21 | 17.7 | 32.0 | 5 |
| VI | 21 | 16.3 | 31.1 | 4 |
| VII | 21 | 17.1 | 16.7 | 5 |
| VIII | 21 | 20.9 | 40.9 | 4.5 |
| IX | 21 | 19.9 | 24.9 | 5 |

Root Keeper ended the failed attempt with **one HP**. The pilot spent 22.2 of 44 s empty and lost four hens. Distinguish no accessible hen, poor route choice and a genuinely empty deck before changing respawn. Geared boss pacing does not rise steadily. The [previous developer sweep](../../Documentation/CampaignBalance.md) also flags Book IV and VII. Its results are historical and separate.

**Next regression batch.** Preserve `CheckCombat` and its checkpoint, engagement, shop, privacy and challenge checks. Add table-driven cases for malformed saves, accepted/rejected releases, no late shots after cancellation or pause, skip versus mastery, round stats versus run totals, one-time reward credit, revive races and both forge paths. Keep any tuning experiment in one versioned configuration behind a default-off flag. Run paired seeds and unchanged controls before soliciting human judgments.
