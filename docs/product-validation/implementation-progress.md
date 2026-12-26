# Validation log · 25–26 December 2026

## Checkpoints

| Checkpoint | Status | Record |
|---|---|---|
| 1 · Audit | Complete for review | [Commercial and first-session audit](game-audit.md), [ranked work and balance](gameplay-improvements.md), [signature proposals](signature-mechanic.md), [technical QA](performance-audit.md) |
| 2 · Gameplay | Implemented and checked locally | [Results](gameplay-improvements.md#checkpoint-2-results) · [Android captures and local builds](evidence/checkpoint-2/README.md). Human and hardware validation pending. |
| 3 · Measurement and testing | Implemented and tested locally | [Offline recorder and protected dashboard](analytics-design.md), [20-player pilot](playtesting-plan.md), [Android and synthetic evidence](evidence/checkpoint-3/README.md). No participant observations or deployment. |
| 4 · Readiness | Proceed to closed testing | [Build 5 evidence](evidence/checkpoint-4/README.md), [marketing and ten clips](marketing-strategy.md), [monetization](monetization-review.md), [readiness gates](launch-readiness.md). Google Play Alpha review submitted. |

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
