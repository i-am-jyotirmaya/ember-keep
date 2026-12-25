# Validation log · 25 December 2026

## Checkpoints

| Checkpoint | Status | Record |
|---|---|---|
| 1 · Audit | Complete for review | [Commercial and first-session audit](game-audit.md), [ranked work and balance](gameplay-improvements.md), [signature proposals](signature-mechanic.md), [technical QA](performance-audit.md) |
| 2 · Gameplay | Awaiting scope approval | [Decision and proposed order](launch-readiness.md#approval-requested). No product change or after result. |
| 3 · Measurement and testing | Design only | [Analytics and dashboard](analytics-design.md), [return hypotheses](retention-strategy.md), [20-player protocol](playtesting-plan.md). No one recruited and no data collection enabled. |
| 4 · Readiness | Preliminary review only | [Marketing and ten clips](marketing-strategy.md), [monetization](monetization-review.md), [readiness gates](launch-readiness.md). No release action. |

## Baseline identity

- Local branch `feat/product-validation-and-retention` created from `main` at `0eaf7bc26bff28eed41743c6bb0c20e6a6cda2226eb75cf1d09f2640965d3c46`. The remote advertised that same commit on its only development branch at inspection.
- 1,277 tracked paths at entry. Reviewed project layout, current diffs, runtime and test paths, build/asset settings, developer tools, historical docs, policy, store imagery and website. Builds, Library, Temp, Backups and generated hosting outputs are local artifacts. Binary content was inventoried and sampled. No comprehensive read of every generated file is implied.
- **Working files are essential.** The 39 modified and 16 untracked paths at entry include the new challenges, intro, battle changes, fonts, music, tests and prior QA reports. They were deliberately left unstaged and uncommitted. The evidence reflects those changes. A fresh clone of this docs branch alone cannot reproduce that baseline. Some referenced working files may be absent there.
- Local fingerprint for 1,078 regular files beneath Assets, Packages, ProjectSettings, Tools and Website, excluding .DS_Store, was `b9f1900471d4497e049992f4b94b9d0e5fbaf89222bd110b4416857b02807aab`. Compute SHA-256 over sorted relative paths, each followed by a null byte and the binary SHA-256 of its contents. Android artifact hash is recorded [separately](performance-audit.md#environment-and-method).

## What ran

| Check | Outcome |
|---|---|
| Unity CLI / Pipeline | Running Editor 6000.7.1f1, SampleScene, actual Play Mode, frame advance confirmed. `EmberGame.CheckCombat` passed, including practice, challenge, checkpoint, engagement, inventory, pointer and pause checks. `AdPrivacyChecks.Run` passed separately. Custom checks, not a Unity Test Runner count. |
| Additional diagnostic probes | A skip on the Move lesson set the persisted-behavior flag in an in-memory slot. Repeated firing edges exposed the reload boundary. Two malformed cached rank arrays threw caught exceptions in the real combat constructor. The issue was deliberately left unfixed at the audit gate. |
| Behavior profiles | An initial exploratory six-seed run preceded the controlled experiment. Its results are excluded. The fixed-aspect experiment covered 768 attempts and the rerun was byte-identical. [Method and source](evidence/method.md), [synthetic results](evidence/simulated-book-i.csv). |
| Whole route | `CampaignSweep` pass 42, 167 main stages and nine escorts completed, one retry. [Synthetic rows](evidence/simulated-campaign.csv). This tests combat and economy paths, not human navigation. |
| Android | `python3 Tools/check_test_ads.py --offline Builds/Android/Emberkeep-TestShop.apk` passed. Installed only on a temporary AVD. Captured age, title, intro, practice, combat, loss, retry, pause and checkpoint. Five attempted shot gestures during one live sequence ended with three scored attempts. The trace cannot separate timing locks from injected-event delivery. See [performance limits](performance-audit.md). |
| Inventory backend | `python -B Tools/PlayStore/test_verifier.py -v` passed 8/8 after installing the declared test dependencies in a temporary virtual environment. Tests used local fixtures. No live authorization, money, ad request or transaction. |
| Evidence integrity | Checked outcome counts, 768 unique policy/mission/seed combinations, 176 distinct cleared routes, 26 timing samples, 154 frame histogram samples and 14 JPEG previews. No synthetic row belongs in an engagement cohort. |

## Environment and follow-up

Editor stopped after tests, scene clean, auto tick and Run In Background returned to false. Nine backed-up Editor preference keys were compared after Play Mode. Zero needed restoration. Final Unity console ground truth showed zero errors, compilation failure false and no new log cursor entries. Historical counts were left alone. The temporary AVD and dedicated ADB server were stopped. The disposable emulator files, virtual environment and duplicate output were removed. The existing APK, player source, existing player saves, production services and project settings were not edited. The only repository additions are under this documentation folder.

Local workflow references consulted for this survey included `unity-cli.md`, `integration-advanced.md`, `playmode-verification-loop.md`, `unity-pipeline.md` and the installed Pipeline pages `connectivity.md`, `editor-lifecycle-and-observability.md`, `scripts.md`, `wait.md`, `runtime.md` and `capture.md`. For telemetry scoping, `instrument-game-telemetry/SKILL.md`, `api-surface.md` and `survey-procedure.md` informed the inventory. No telemetry implementation workflow was run.

For each approved increment append its work ID, commit, candidate hash, starting observation, tests, actual after result, any deviation and rollback method. Keep generated captures isolated from release Assets. Do not substitute these measurements for human feedback.
