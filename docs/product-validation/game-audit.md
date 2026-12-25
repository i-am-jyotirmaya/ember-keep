# Ember Keep · Checkpoint 1

This is the preserved baseline. See the [Checkpoint 2 results](gameplay-improvements.md#checkpoint-2-results) for the save repair, offline opening, controls and retry changes. Commercial scores have not been revised without player evidence.

**Decision — continue iterating before recruiting the main closed cohort.** Keep the egg mortar and reflection loop. Fix one conditional combat blocker, shorten the path to the first catch, and teach one live return. Spend the next test budget on actual players and low-end hardware. Adding a tenth island would tell us little about why someone stops at the second dragon.

[Priority register](gameplay-improvements.md) · [Signature options](signature-mechanic.md) · [QA measurements](performance-audit.md) · [Evidence and scope](implementation-progress.md) · [Decision gates](launch-readiness.md)

## What I inspected

The baseline is the **local working tree** on 25 December 2026 over `0eaf7bc`, including 39 previously modified files and 16 untracked files. These contain material gameplay changes. A checkout of just that commit will behave differently. I reviewed the tracked tree and working changes across game, scenes, assets, settings, editor and test code, release tooling, website, verification service and existing QA documentation. Binary art, audio, builds and historical captures were sampled. I did not rebuild the APK, open every source model, or verify the live store. Runtime file references below are relative to [Assets/Emberkeep/Runtime](../../Assets/Emberkeep/Runtime/).

**Evidence key** — **Observed** means a local runtime or emulator observation, **code** means behavior traced in the working files, **simulation** means a scripted policy using the actual combat system, and **hypothesis** means a prediction about people. No retention, sentiment, revenue, device compatibility or actual uninstall rate has been measured.

| Surface | What exists and what matters |
|---|---|
| Execution | Unity 6000.7.1f1, URP 17.7, Input System, uGUI and TMP. `Opening` loads `SampleScene` asynchronously. `EmberGame` routes pages, input and presentation. `Siege` and its partial classes advance combat. `Lookout` projects animated rigs and `Hud` presents state. It is a landscape 2.5D game with a 900-unit reference height. |
| Core decisions | Roll along a rail. Stop to lead a moving target. Stay exposed after firing, use a hen to replenish, dodge a lane, or spend a six-second shield recharge to turn a shot back. Catching a live hen usually gives three eggs. A roasted hen can heal half a heart. Eggs resolve at arrival against head, jaw and body volumes. A wing crossing the arc does not count. |
| Difficulty | Five base species, elemental status, multi-lane and paired attacks, telegraphed specials, distinct challenges and nine boss finales. The first four fights taper assistance. Later chapters reuse species and change objectives, pacing, positioning and phases. `SkyRoute` creates 88 missions with 167 main stages and nine separate escorts. |
| Progress | The continuous first book carries health, score and seven forge choices. Atlas duels and subsequent multi-stage missions use separate progression. Victory, at least 70% round accuracy and finishing with at least three hearts without a revive earn persistent stars on final stages. Replay can fill different goals. Escorts use separate objectives. Permanent gear, awards, outfits, stickers, seasonal costumes and seeded Night Watch add reasons to replay. |
| Presentation | Animated cloth, jaws, turns and recoil, flash, flinch, returns, smoke, elemental effects and landing markers sit over illustrated backgrounds. `Soundtrack` crossfades scores and ambience, ducks music and plays creature and impact variants. One master mute. No gameplay haptics, dedicated impact freeze or player-facing shake reduction found. Practice deliberately freezes a projectile. |
| Saves | Local PlayerPrefs JSON separates collection, campaign and sky profile. Campaign validation and credit markers limit duplicate payouts. Stage starts and pending forge decisions survive restarts. Quitting mid-fight can lose that fight's progress by design. A malformed purchased-rank array can block entry. See [reproduction](performance-audit.md#save-integrity). |
| Commerce and data | Installed packages include IAP, Authentication, LevelPlay and local notifications. Source has an optional Flask/SQLite purchase verifier and static Firebase hosting. The sampled Test Shop APK is offline, with simulated inventory and ad screens. No working product funnel or engagement dashboard was found. [Monetization](monetization-review.md) and [measurement](analytics-design.md) cover the distinction. |

## First session

![The practice reflection window on Android](evidence/reflect.jpg)

| Window from launch | Evidence and likely decision |
|---|---|
| First 30 seconds | On the timed emulator relaunch the studio was visible at 1.13 s, crest at 3.26 s, loading at 4.98 s and [age choice](evidence/gate.jpg) at 8.13 s. I chose **Prefer not to say**, then [Play](evidence/title.jpg). Default illustrated autoplay spends a nominal 22.24 s on pages 1–3. The [fourth page](evidence/story.jpg) waits for Start Practice. It was visible at Play +24.16 s and still waiting at +36.74 s. Skip Story is available immediately. Combining clocks suggests a default player could spend the entire first 30 s outside play, even with quick menu choices. There is no measured median. |
| First minute | [Move](evidence/practice.jpg) → [net](evidence/catch.jpg) → aim and release → reflect → [Play again](evidence/parry.jpg). I used Android input commands to complete these actions. The lesson highlights a target, refunds misses and waits indefinitely at the reflect window. Its first useful reward is eggs. Its first real choice of risk comes later. A skip after Play can reach practice with one more tap. The inspected waits include operator time and cannot establish human time to combat. |
| First five minutes | [Cinder](evidence/cinder.jpg) starts again with five eggs. The first landed campaign egg earns On target and a diamond, visible as a balance change from three to four [mid-fight](evidence/midfight.jpg). With 24 HP versus 5 × 4 base damage, ordinary shots alone need replenishment or another source of damage. Decide whether to return the attack or move for a hen. The first win offers faster fire or another heart. In the emulator I fired, then allowed attacks to land. [Defeat](evidence/death.jpg) reported score, accuracy, reflections and revive price. [Free retry](evidence/retry.jpg) immediately restored the encounter. No cold-start player has been timed through this window. |
| First fifteen minutes | A fast map pilot needed only 117.5 s of winning combat in Book I, excluding story, navigation, arrival, departure and escorts. A continuous campaign carries health and upgrades differently. Players might reach linked shields, the twins and Night Watch or still be learning Glacia. Track cumulative time in each state and the first voluntary replay. Treat this range as scenarios, never a forecast. |

The objective is clear during guided play. The story explains rescue, while the action reads as attacking a dragon and the defeat screen says the keep fell. The player actually loses **Pip's hearts** or fails a flock condition. The impact lane and damage are visible, yet a new player may fail to connect burning, the delayed second half-heart or a missed return with death. Losing fairly and knowing what to try next are separate tests.

## Commercial assessment

Judgment on this offline build, with 0 meaning unusable, 5 functional with substantial friction and 10 outstanding for the intended audience. Scores are ordinal. Evidence confidence varies. Priority IDs refer to the [register](gameplay-improvements.md).

| Area | /10 | Evidence and judgment |
|---|---:|---|
| First impression | 5 | Beautiful crest and story, then privacy and a long path to agency. The skip competes with the narrative. G1 |
| Visual identity | 8 | Pip's scarf, brass mortar, costumed drakes and painted islands read clearly. Dense gold panels compete with small targets. G4 |
| Gameplay satisfaction | 7 | Stopping to shoot while the next lane lights up creates risk. Empty stretches and braking break the rhythm. G2, B2 |
| Control responsiveness | 5 | Touch actions worked, including aiming and shield. A second release at 650 ms produced no shot or notice in an isolated probe. No hardware latency measurement. G2 |
| Combat feedback | 7 | Arcs, splats, recoil, hit reactions, marked impact and returns are strong. The game teaches timing on a frozen shot. G2, G3 |
| Gameplay originality | 8 | Live hens become ammo, threatened hens change value, and enemy fire can become a weapon. Individual aiming and cooldown rules are familiar. S1 |
| Replayability | 7 | Skill stars, alternative forge builds, escorts and Night Watch give distinct goals. Repeated combinations still share one rail. R1 |
| Progression satisfaction | 6 | Early free diamond and meaningful forge choice. Temporary versus permanent gear and two first-book entry points can be hard to distinguish. R1 |
| Enemy variety | 6 | Five recognizable species, status effects and variations. In the sweep, 22 winning stages used Mirror alone. B2 |
| Boss encounter quality | 7 | The shifting crown, elemental chorus and linked targets support skill. One late boss lasted just 16.7 s for the geared pilot. Test whether its gimmick registers. B2 |
| Difficulty balance | 5 | Timed guarding transformed Glacia outcomes. Root Keeper produced the longest time without eggs. Real novice difficulty is unmeasured. B1, B2 |
| Audio experience | 6 | Provisional implementation score. Score changes, distinct cues, layered voices and ducking exist. No phone-speaker listening test or separate cue volume. G4 |
| Mobile usability | 6 | Both 20:9 and 4:3 paths worked. Text, simultaneous aiming and movement, thumb occlusion and grip remain concerns. G4 |
| Performance | 4 | Low confidence. The software-rendered emulator visibly struggled. Pooling and Android scaling help, but no physical performance pass exists. T1 |
| Monetization fairness | 7 | No real charge or forced purchase in the sample. Free retry works. Simulated power sales and equally prominent revive compete with learning. M1 |
| Market differentiation | 6 | The combat has a clear hook. The title alone and old store assets undersell it. K1 |
| Organic marketing potential | 8 | Catch, counter, bell freeze and hen rescue each have visible cause and payoff. No creative conversion data. K2 |
| Long-term retention potential | 5 | Meaningful goals are present. Repeated rules and quick mastery could exhaust the appeal. No voluntary cohort data. R1, A1 |

## Five most credible uninstall risks

Ordered by likely exposure and impact. No player has supplied an uninstall reason.

1. **I wanted to play immediately.** Confirmed pre-play questions and default reading time. Hypothesis that the opening loses people before a first catch. Compare time to first pickup and exits by screen.
2. **My cannon ignored me.** Confirmed post-fire lock, reload and discarded releases. Hypothesis that a correct-looking early tap feels broken. Observe rapid repeats, rejected releases and recovery.
3. **I passed practice and still cannot defend.** Confirmed guided freeze, six-second cooldown and simulation split. Hypothesis that a live timing gap makes Glacia feel unfair. Compare guided and unaided returns and exits after the first loss.
4. **I lost and the game asked me to spend.** Confirmed score, diamond revive and retry on the same card. Hypothesis that unclear damage and similar button hierarchy weaken retry intent. Measure free retries and ask what the player would change.
5. **I have seen this fight already.** Confirmed reuse of species and rules, especially Mirror. Hypothesis that later goals feel interchangeable. Compare voluntary replay, different build choices, self-described discoveries and multi-day returns.

A malformed save could be much worse for the affected person. Exposure is unknown, so it is a release blocker rather than a presumed common uninstall reason. Physical device performance could also reorder this list.

## Comparables

These games overlap different parts of the loop. Download bands establish reach only. Cancellations and closures do not reveal retention rates or prove causes.

| Reference and public evidence | What to test here |
|---|---|
| Bowmasters pairs an aimed projectile with an expressive impact. The Play listing shows 100M+ downloads. [Publisher listing](https://play.google.com/store/apps/details?id=com.playgendary.bowmasters) | Can someone understand a complete launch, miss or return without a caption? Use the egg and the dragon's reaction. |
| Archero presents repeatable enemy waves and stacking skill choices, with 50M+ downloads on Play. [Publisher listing](https://play.google.com/store/apps/details?id=com.habby.archero) | Show the effect of a forge choice on the next volley. Ask players to describe the choice after a break. |
| Smash Land used aimed character launches. Supercell cited positive early reactions alongside insufficient confidence in lasting play when it stopped development. [Gameplay description](https://www.gamepressure.com/games/smash-land/zf41a9) [Studio retrospective](https://supercell.com/en/news/10-learnings-10-years/7436/) | Test whether a satisfying shot sustains voluntary return before expanding the campaign. The studio's multi-year bar need not be a solo game's target. |
| Mighty DOOM is an adjacent mobile arcade shooter. Bethesda reports its servers shut down on 7 August 2024. [Bethesda support](https://hilfe.bethesda.net/app/answers/detail/a_id/59113/~/wo-ist-mighty-doom-derzeit-erh%C3%A4ltlich%3F) | Keep the entire offline campaign, saves and retry usable when services are absent. The cause of closure is outside this comparison. |

**Commercial conclusion.** The best asset is a visible decision under pressure. Test whether people can describe and repeat it. There is no evidence yet for sustainable acquisition cost, purchase demand or long-term return. A forecast would be premature.
