# Validation log · 25–27 December 2026

## Checkpoints

| Checkpoint | Status | Record |
|---|---|---|
| 1 · Audit | Complete for review | [Commercial and first-session audit](game-audit.md), [ranked work and balance](gameplay-improvements.md), [signature proposals](signature-mechanic.md), [technical QA](performance-audit.md) |
| 2 · Gameplay | Implemented and checked locally | [Results](gameplay-improvements.md#checkpoint-2-results) · [Android captures and local builds](evidence/checkpoint-2/README.md). Human and hardware validation pending. |
| 3 · Measurement and testing | Implemented and tested locally | [Offline recorder and protected dashboard](analytics-design.md), [20-player pilot](playtesting-plan.md), [Android and synthetic evidence](evidence/checkpoint-3/README.md). No participant observations or deployment. |
| 4 · Readiness | Proceed to closed testing | [Build 5 evidence](evidence/checkpoint-4/README.md), [marketing and ten clips](marketing-strategy.md), [monetization](monetization-review.md), [readiness gates](launch-readiness.md). Google Play Alpha review submitted. |

## EK-SOP-01

**27 December 2026 · Implemented locally.** [Home, Shop and phone captures](evidence/shop/README.md) · [Android Test Shop APK](../../Builds/Android/EK-SOP-01/Emberkeep-Shop-Back-TestShop.apk). Shop moved from Menu to the fifth illustrated row below Night Watch. The [green extension](evidence/shop/resource-bar.png) keeps the original angled join and adds a reflection across the top half. The white **+** moved four units left within its original tap area. The shortcut previews Smith’s supplies. Study builds retain the previous four rows and omit both Shop controls.

| Check | Result |
| --- | --- |
| Navigation | Eight profiles passed. Taps across each button reached its target. Controller cycling, return focus, pending Book I upgrades and Watch confirmation passed. |
| Inventory | The Editor and emulator each credited 600 gold and 14 ore for one simulated purchase. Previewing the offer left all three balances unchanged. Existing combat, monetization and privacy checks passed. |
| Android Back | [One press returned Home](evidence/shop/README.md#android-back-after-a-purchase) after simulated purchases through both Shop entry points, including a press immediately after the purchase tap. |
| Layout | No overflow in the six Editor offer previews. All five rows fit at 1600 × 720, 1280 × 720 and 960 × 540 on the API 37 emulator. |
| Package | All 15 offline checks passed. The installed APK matched the saved file. No live purchase, production build or upload. |

The local Test Shop build shares saves with earlier versions of `com.littlehavocgames.emberkeep.testshop`, version code 5. SHA-256 `c825b79e359ecdfeedeb45874af2880698fd0d6d62bd1d185f7e4e87664e0f57`. The isolated import logged the same three LevelPlay ad-size exceptions as prior builds. The build succeeded and the emulator log showed no Unity or Android runtime errors. Restored Editor preferences and stopped Play Mode.

## EK-FLOW-01

**27 December 2026 · Implemented locally.** [Campaign and checks](evidence/campaign-escorts/README.md) · [Local Android Test Shop APK](../../Builds/Android/EK-FLOW-01/Emberkeep-Campaign-TestShop.apk). Each book offers an optional Flock escort after Chapter 4. The card remains available whenever its book is unlocked. Players can skip it or return later. The separate Bonus Level button, picker and shortcuts have been removed.

| Check | Result |
| --- | --- |
| Campaign | The Unity pilot won all nine escorts. Each first win paid 80 gold and 2 ore. Replaying in Book III paid 15 gold. Winning or skipping preserved chapter progress. Saved escort stars survived reload. |
| Book I | Skipping, returning after defeat and winning on a free retry all preserved the Chapter 5 story, five hearts, 5,050 points and four upgrade choices. |
| Unity | Eight navigation profiles passed. Checked 88 chapter selections and 167 stage previews. No text overflow in the tested views. Combat, checkpoint, engagement, monetization and privacy checks passed. Preferences restored and Play Mode stopped with a clean console. |
| Android API 37 | Verified early access in Book I, return to Chapters after defeat, locked Book III and Back on a 1600 × 720 emulator. All 15 offline package checks passed. The installed APK matched the local file. |

The local APK uses `com.littlehavocgames.emberkeep.testshop`, version code 5. It shares saves with earlier Test Shop builds. SHA-256 `4db482916c07fba20075f95ce95e6001dbbff8148ea2434991b81ae9996f7cda`. The isolated Unity import logged the same three LevelPlay ad-size exceptions as earlier builds. The build succeeded and the emulator log showed no Unity or Android runtime errors. No production build or upload.

## EK-NAV-06 and EK-NAV-07

**27 December 2026 · Implemented locally.** [Forge, Night Watch and balances](evidence/forge-watch/README.md) · [Android Test Shop APK](../../Builds/Android/EK-NAV-07/Emberkeep-Forge-Watch-TestShop.apk). Home shows the number of individually affordable recipes and the current Watch state. One tap previews each destination. The shared resource display expands for large counts and stays hidden on the title.

| Check | Result |
| --- | --- |
| Unity route checks | Eight temporary profiles passed. Visiting both pages preserved the Book I upgrade checkpoint. Canceling End Run retained the save and confirming it cleared the run while preserving rewards. |
| Craft and fight | One Egg Basket craft spent 120 gold and 2 ore. The pilot cleared wave 5. Home and Watch agreed on wave 6, 285 gold, 6 ore and 7 diamonds. |
| Inventory | Combined earned and purchased materials, duplicate restore, stale response, pending debit, zero and maximum counters passed. Gameplay, checkpoint, engagement, monetization and privacy checks passed. Editor preferences were restored and Play Mode stopped with a clean console. |
| Android API 37 | The simulated purchase added 600 gold and 14 ore and left the 3 diamonds intact. Home and Forge matched after a cold restart. All 15 offline package checks passed. The installed APK matched the local file. |

The local APK uses `com.littlehavocgames.emberkeep.testshop`, version code 5. It shares saves with prior Test Shop builds. SHA-256 `71b9802a299ee01c5961a92bd4b67f818ae5ee6f1fb67b23b7a0137c0a4a51b4`. The isolated build logged the same three LevelPlay ad-size exceptions during import as the earlier builds and completed successfully. The emulator log showed no Unity or Android runtime errors. No live purchases, production build or upload.

## Layout A and Home

**27 December 2026 · EK-NAV-03, EK-NAV-05 and EK-NAV-04 implemented locally.** [Screens and verification](evidence/home/README.md) · [Local Android Test Shop APK](../../Builds/Android/EK-Home/Emberkeep-Home-TestShop.apk). The selected layout keeps **Play** as the entry and uses **Home** throughout. The switch between prototypes has been removed. The four rows grew from 332 × 112 to 432 × 128 design units on Home. Beside the Campaign view, widths range from 380 to 432. A 28-unit left inset and 14-unit gap keep the art and label aligned.

| Check | Result |
| --- | --- |
| Campaign | Book, chapter and continuous reading returned to the previous page. Chapter and stage selection and gallery offset survived reading. The saved Book I fixture offered reading and Continue alongside a separate restart action. Canceling replacement preserved the save. |
| Daily Missions | The chapter lock, preview return, goal, completion and rollover checks passed. Extra hits awarded no duplicate stamp. [Engagement checks](../../Assets/Emberkeep/Tests/EngagementChecks.cs) covered active, completed and stale reminders and previous-day credit. |
| Unity | [Navigation and gameplay checks](../../Assets/Emberkeep/Tests/Playtest.cs) passed, including checkpoints, engagement, monetization and privacy. Stopped Play Mode, restored preferences and confirmed zero Editor console errors or warnings. |
| Android | Tested the fresh profile on an API 37 emulator at 1600 × 720 and 1280 × 720. Checked the menu, locked stages, reader, daily preview, reminders and Back. Inspected Campaign at 960 × 720. All 15 offline checks passed. The installed APK matched the local SHA-256. |

The APK uses `com.littlehavocgames.emberkeep.testshop` version code 5 and shares saves with previous Test Shop builds. SHA-256 `bcf5d3b68215dd4d000587339765b7df5ced747a800fd6071c58408382fd5ccd`. The isolated Unity import logged three LevelPlay ad-size exceptions before the successful build. No Unity or Android runtime errors appeared in the emulator log. No production build or upload. The [Forge and Watch follow-up](evidence/forge-watch/README.md) covers EK-NAV-06 and EK-NAV-07.

## EK-NAV-01 through EK-NAV-03

**27 December 2026 · Archived prototype.** [Compare the two layouts](evidence/navigation/README.md). The shared title had one Play button plus a read-only best. The logo rose and Cinder and Pip repositioned over 0.55 seconds. Input waited for release. A was the launch default and the layout switch was temporary. The comparison build stored no layout preference.

| Check | Result |
| --- | --- |
| Unity 6000.7.1f1, 2560 × 1440 Game view | One title button. W stayed on the title. Enter, held Space and a simulated gamepad south button entered the hub. Submit stayed blocked until release. East returned to title. All four labels and all four landmarks hit their own button in both layouts. |
| Progressed profile | Switching A/B kept Book 3, chapter 7, stage 2 and the visible chapter row. Continue previewed the current stage. Escape returned to Books and then the hub. Menu reopened Privacy. |
| [CheckNavigation and CheckCombat](../../Assets/Emberkeep/Tests/Playtest.cs) | Both layouts passed the route, return, entry and balance checks. Combat, checkpoint, stars, engagement, monetization and privacy checks passed with a fresh in-memory profile. An initial run using upgraded gear started with seven eggs and failed the combat fixture’s five-egg assumption. No combat changes. Restored the Editor preferences and stopped Play Mode. |
| Android Test Shop, API 37 emulator | [Local build](../../Builds/Android/EK-NAV/Emberkeep-Navigation-TestShop.apk) passed all 15 offline package checks. A fresh profile completed age selection. Two rapid Play taps entered the hub. Forge and locked Watch opened without a spend or launch. Android Back returned to the hub. The app reopened directly to the title after the emulator restart. Start Campaign opened the story and practice. After skipping practice, Pause → Main Menu returned to the hub. Continue displayed the saved Round 1 checkpoint. [Android walkthrough](evidence/navigation/walkthrough.mp4). |
| Screen sizes | Inspected the hubs and Campaign at 16∶9 and 4∶3, plus both hubs, Daily Missions, Forge and Watch across the 20∶9 phone checks. The list leaves less room for stage controls on a tablet. Physical touch comfort, notches, both rotation directions and player preference remain unverified. |

The APK is a local test build of the working tree with the existing test package ID. It shares saves with earlier Test Shop installations. The disposable build logged three LevelPlay mock ad-size import exceptions before completing successfully. The packaged build uses local ads only. The APK SHA-256 is `b77676ef3ecf104d89299cc1c1a540d8af9971de597af749dea95a037ac811f1`. No production build, upload or release changes. Follow up on the [remaining navigation checks](navigation-plan.md), especially checkpoint and reminder variants, after layout review.

## EK-AGE-01

**26 December 2026 · Local working copy on `42d91c8`.** The [reference review](navigation-references.md) preceded the change. [Navigation](navigation-plan.md) was at the planning stage for this check. No Play release or hosting changes.

The original Test Shop APK asked again after a completed adult choice. Selecting 18 or Over a second time went straight to the title. [AdSession](../../Assets/Emberkeep/Runtime/AdSession.cs) now restores every valid choice at startup using the existing key, revision and timestamp. A shared device will reuse an adult choice until it is changed or invalidated. Adults can select **Privacy → Restrict Ads**. Review this shared-device behavior before enabling live services. Rollback would restore the adult-only recheck in `Update` and prior-choice lookup in `SelectAge`. No data migration is required.

| Android check | Observed after a force-stop and cold launch |
|---|---|
| Update the old Test Shop installation in place with a completed adult choice | Title opened directly. Privacy still showed personalization declined. |
| Fresh profile, then exit before choosing anything | Age Group appeared both times. |
| Choose 18 or Over, decline personalization, exit at Sale or Sharing | Age Group returned. The same profile could finish with Decline Both. |
| Finish as an adult using Decline Both or the separate Decline and Opt Out buttons | Both paths opened the title on restart. Privacy remained accessible. |
| Finish with Under 18 or Prefer not to say on separate profiles | Both opened the title on restart. Privacy showed ads off. |
| Change the returning adult choice to Restrict Ads | Title opened directly. Privacy showed ads off after restart. |

**Scope.** Unity 6000.7.1f1, Android API 37 ARM64 emulator, offline `com.littlehavocgames.emberkeep.testshop`, version code 3 → 5. These are local tests separate from Play Alpha. Both APKs passed all 15 offline checks. The new APK SHA-256 is `fc02810f0eb1707121ff3a523c854959193ea25278f4289740430a7b176f9925`. Local APK and screenshots are under `Builds/Android/EK-AGE-01/`. The disposable build used `EmberBuild.AndroidTest` after disabling diagnostics. Its clean import logged three LevelPlay mock prefab exceptions in `GetAdSize`. The build succeeded and no matching runtime errors appeared. No physical handset or live advertising test.

**Unity checks.** [AdPrivacyChecks.Run](../../Assets/Emberkeep/Tests/AdPrivacyChecks.cs) and `SkyProgress.CheckMonetization` passed in the Editor. Coverage includes an unset choice, next-day restoration and eligibility for all three groups, corruption, revision change, clock rollback and 180-day expiry. No new Editor console errors. The existing uGUI panels, scenes and packages are unchanged.

Local workflow references included the Unity UI and CLI guides, uGUI Event System, Input Modules and Graphic Raycaster, CLI common workflows, integration, build/run/test and Play Mode verification, and Pipeline connectivity, Editor lifecycle, scripts, build and compilation, wait and runtime.

## Checkpoint 4 implementation log

The owner approved Cinder first after hands-on review of the study opening. Authorization covered the existing Google Play Alpha track, the follow-up build 5 fix, and the privacy page for each. No other distribution, merge, production rollout, messaging, ad spend, store creative or tester change.

| Commit | Work and priority | Verification and outcome |
|---|---|---|
| `5d2a0ce` | S1 · P1 · small change, medium release risk. Expose Cinder first to new Alpha campaigns with the regular package and offline privacy flow. | Build 3 continued on 4. A clean 4 reached dialogue, rescue, story and a scored duel. No study recorder in the Play package. |
| `aa1044a` | M1 · P1 · small change, low risk. Bring the public privacy notice through build 4. | Compared the live hosting inventory before and after, then verified the returned page. Build 4 entered Play review. |
| `f2c6483` | R2 · P1 · small change, low risk. Prevent a result-screen tap spending an egg after revive. | [Zero-shot control](evidence/checkpoint-4/README.md) retained 4/5 on build 4 and 5/5 on build 5. Next-frame pointer regression and offline reward passed. Both bundles passed preflight and 16 offline checks each. |
| `397b9ba` | M1 · P1 · extend the notice to the authorized hotfix. | Verified the sole changed file and public content. Play restarted the pending review with only version 5 in closed Alpha. |
| `6994c7c` | V1 · P1 · preserve experience and study evidence. | Matching private APKs each passed 15 offline checks, decline, opening order, scored duel and five-egg revive. Both remain local. Play's quick checks finished and the Alpha change entered Google review. Tester availability is pending. |

**Rebuild risk.** Clean commits lack the concurrent working files used for both builds. Preserved private input archives alongside the signed bundles and matching symbol ZIPs. Restored each archive over its Git base in a disposable checkout and verified all 1,026 input hashes per candidate. Keep these archives private and retain the corresponding working files until integrated. No signing secrets were copied. A later fix should use a higher version code and repeat the update and fresh-profile checks.

**Verification limits.** Editor combat and privacy checks, 58 synthetic event checks, six study and eight purchase verifier tests passed. Android evidence is emulator-only for both closed bundles. [Hardware gates](performance-audit.md#device-gates-for-checkpoints-2-and-4) and [independent observation](playtesting-plan.md) remain open. Play submission provides no evidence of tester delivery or voluntary return.

## Checkpoint 3 implementation log

Approved scope covered measurement, the opening comparison and revive continuity. Work stayed on the feature branch. No deployment, publication, live requests, recruitment or change to monetization during Checkpoint 3.

| Commit | Work and priority | Verification and outcome |
|---|---|---|
| `6e720bc` | R1 · P0 · preserve the frozen duel | [Attack timing and save evidence](gameplay-improvements.md#checkpoint-3--revive-continuity). Existing Play Mode combat and privacy checks passed. |
| `93720a5` | A1 · P1 · optional Android journal and picker | No prior game event sink. New recording is gated to the offline study builds. Decline, opt-in, export and erase exercised. |
| `97a7c31`, `2a28bc5` | A1 · P1 · timing, story identity and Skip attribution | Measured pre-control time fell from 6,183 gameplay ms to zero. Three observed cinematic pages per final test trace. No false blocked releases. Twin boss regression added. |
| `95ea679` | A1 · P1 · private Flask and SQLite dashboard | No prior analytics view. Two authenticated QA imports added 60 records total and zero duplicates. Withdrawal removed all 60. Viewer and owner restrictions tested. |
| `7d6ed7b` | V1 · P1 · randomized pilot tooling | Blank assignment file produced five open slots in each combination of experience and arm. Zero actual observations. Synthetic test excludes assisted and prompted activity. |

**Risk and rollback.** The medium-risk instrumentation is isolated by study build defines. Use the standard build to omit the recorder and export activity, or decline/erase on a study profile. Remove the local database and private study material under the retention policy when retiring the tool. Reverting R1 would restore disruptive resets, so repeat the same-duel tests for any replacement. Keep the source manifest with candidate hashes. The working-copy opening revision is not part of the checkpoint commits.

**Verification boundary.** [Evidence](evidence/checkpoint-3/README.md) records the build inputs, lab environment, test failures and corrections, sample limits and remaining real-device gates. The Unity console was not cleared. The test emulator and private ADB server were stopped. No independently observed player behavior or market outcome is claimed.

## Checkpoint 2 implementation log

The owner approved F1, G1–G3, G5, S1, M1 and measured T1 work. The study uses the owner's direct Cinder encounter idea. No new signature mechanic, gameplay tuning, monetization, telemetry, distribution or deployment. [S2–S4 remain TODO](signature-mechanic.md).

| Commit | Implementation | Verification |
|---|---|---|
| `92bfaec` | Repair cached crafting arrays | Unity profile round trips and store/privacy checks |
| `eb299bb` | Basket reload and rejection cues | 30 timing cases, movement and no late fire |
| `c8edbec` | Hen danger, live shield ring and tutorial history | Guarded vs exposed bird, miss geometry, skip and replay |
| `619b7fd` | Offline Android build and Cinder-first practice | Both rehearsal sequences in Play Mode, Android preview, original service checks |
| `dad4b9f` | Retry priority, round deltas and lethal event | Restored tally, upgrade reset, burn and hit cases, revive eligibility and free restart |
| `5059b69` | Hide unbanked practice rewards and cache idle loss controls | Allocation recorder, ad-ready and wallet invalidation, before/after Android inspection |
| `90b8e0c` | Extend migration tests | Every shorter array length, oversized, missing, null, healthy and malformed remote balance |
| `f77c1c8` | Separate offline story-first control | Built, installed and inspected both routes. Control reached ordinary practice and Skip reached scored Cinder. |

**Provenance.** Work began at `9222066` with the 55 existing edits listed in the baseline. Both APKs were built locally from disposable copies including that work. The treatment build predates the addition of the control switch. Both variants share the same gameplay fixes. They are QA artifacts in the ignored local build directory. Final working fingerprint using the baseline method is `18d1fe585ccae954c2c4767b341d46a921e07bd5a8e3388daee2451b092e844c` over 1,078 paths. No pre-existing standalone changes were committed. The branch's 13 updated C# files were checked separately against the compiled clean source copy. Unity's local Roslyn response files compiled both C# assemblies with Android Editor symbols and player scripts for the regular, study and control configurations. Only the working version received full game and APK execution.

**What ran.** Unity 6000.7.1f1 SampleScene Play Mode on isolated in-memory progress, wallet and slot. `CheckCombat`, `CampaignSave.Check`, `CheckMonetization`, `AdPrivacyChecks.Run` and additional route probes passed. Skip invoked its callback once. A skipped replay recorded Skipped and Replayed. Ad-ready transitions and a wallet reduction updated button eligibility. [The original experiment](evidence/method.md) was repeated at 16:9, followed by `CampaignSweep("EK_AuditC2",1,42)`. Byte comparisons to both existing CSVs passed. No duplicate results added. Mobile observations and limits are in the [technical audit](performance-audit.md).

**Corrections during verification.** A proposed negative test lane was occupied by a different hen. The corrected off-target lane passed. A standalone HUD probe initially omitted the active game required by its sound callback. The bound probe passed. The headless CLI wrapper stalled before import, so the isolated builds used the installed Unity binary in batch mode. An initial build stopped at the diagnostics guard on a fresh profile. Study builds now invoke the project's existing disable step synchronously and leave validation enabled. The first preview exposed a misleading practice score. Final captures verify that it is gone.

**Closeout.** Unity stopped with a clean scene, auto tick and Run In Background false, compilation successful and console ground truth clear. No differences in the ten checked Editor preference keys on exit. The temporary emulator and its own ADB server were stopped. The original modified/untracked path list, untracked hashes and untouched project files matched the pre-change snapshot. This does not prove recovery of a real corrupted save or compatibility on physical devices.

## Baseline identity

- Local branch `feat/product-validation-and-retention` created from `main` at `0eaf7bc26bff28eed41743c6bb0c20e6a6cda2226eb75cf1d09f2640965d3c46`. The remote advertised that same commit on its only development branch at inspection.
- 1,277 tracked paths at entry. Reviewed project layout, current diffs, runtime and test paths, build/asset settings, developer tools, historical docs, policy, store imagery and website. Builds, Library, Temp, Backups and generated hosting outputs are local artifacts. Binary content was inventoried and sampled. No comprehensive read of every generated file is implied.
- **Working files are essential.** The 39 modified and 16 untracked paths at entry include the new challenges, intro, battle changes, fonts, music, tests and prior QA reports. They were deliberately left unstaged and uncommitted. The evidence reflects those changes. A fresh clone of this docs branch alone cannot reproduce that baseline. Some referenced working files may be absent there.
- Local fingerprint for 1,078 regular files beneath Assets, Packages, ProjectSettings, Tools and Website, excluding .DS_Store, was `b9f1900471d4497e049992f4b94b9d0e5fbaf89222bd110b4416857b02807aab`. Compute SHA-256 over sorted relative paths, each followed by a null byte and the binary SHA-256 of its contents. Android artifact hash is recorded [separately](performance-audit.md#environment-and-method).

## Checkpoint 1 execution

| Check | Outcome |
|---|---|
| Unity CLI / Pipeline | Running Editor 6000.7.1f1, SampleScene, actual Play Mode, frame advance confirmed. `EmberGame.CheckCombat` passed, including practice, challenge, checkpoint, engagement, inventory, pointer and pause checks. `AdPrivacyChecks.Run` passed separately. Custom checks, not a Unity Test Runner count. |
| Additional diagnostic probes | A skip on the Move lesson set the persisted-behavior flag in an in-memory slot. Repeated firing edges exposed the reload boundary. Two malformed cached rank arrays threw caught exceptions in the real combat constructor. The issue was deliberately left unfixed at the audit gate. |
| Behavior profiles | An initial exploratory six-seed run preceded the controlled experiment. Its results are excluded. The fixed-aspect experiment covered 768 attempts and the rerun was byte-identical. [Method and source](evidence/method.md), [synthetic results](evidence/simulated-book-i.csv). |
| Whole route | `CampaignSweep` pass 42, 167 main stages and nine escorts completed, one retry. [Synthetic rows](evidence/simulated-campaign.csv). This tests combat and economy paths, not human navigation. |
| Android | `python3 Tools/check_test_ads.py --offline Builds/Android/Emberkeep-TestShop.apk` passed. Installed only on a temporary AVD. Captured age, title, intro, practice, combat, loss, retry, pause and checkpoint. Five attempted shot gestures during one live sequence ended with three scored attempts. The trace cannot separate timing locks from injected-event delivery. See [performance limits](performance-audit.md). |
| Inventory backend | `python -B Tools/PlayStore/test_verifier.py -v` passed 8/8 after installing the declared test dependencies in a temporary virtual environment. Tests used local fixtures. No live authorization, money, ad request or transaction. |
| Evidence integrity | Checked outcome counts, 768 unique policy/mission/seed combinations, 176 distinct cleared routes, 26 timing samples, 154 frame histogram samples and 14 JPEG previews. No synthetic row belongs in an engagement cohort. |

## Checkpoint 1 environment and follow-up

Editor stopped after tests, scene clean, auto tick and Run In Background returned to false. Nine backed-up Editor preference keys were compared after Play Mode. Zero needed restoration. Final Unity console ground truth showed zero errors, compilation failure false and no new log cursor entries. Historical counts were left alone. The temporary AVD and dedicated ADB server were stopped. The disposable emulator files, virtual environment and duplicate output were removed. The existing APK, player source, existing player saves, production services and project settings were not edited. The only repository additions are under this documentation folder.

Local workflow references consulted for this survey included `unity-cli.md`, `integration-advanced.md`, `playmode-verification-loop.md`, `unity-pipeline.md` and the installed Pipeline pages `connectivity.md`, `editor-lifecycle-and-observability.md`, `scripts.md`, `wait.md`, `runtime.md` and `capture.md`. For telemetry scoping, `instrument-game-telemetry/SKILL.md`, `api-surface.md` and `survey-procedure.md` informed the inventory. No telemetry implementation workflow was run.

For each approved increment append its work ID, commit, candidate hash, starting observation, tests, actual after result, any deviation and rollback method. Keep generated captures isolated from release Assets. Do not substitute these measurements for human feedback.
