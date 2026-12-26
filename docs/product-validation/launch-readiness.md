# Readiness decision · Checkpoint 4 · 26 December 2026

**Proceed to closed testing.** The [Android evidence](evidence/checkpoint-4/README.md) supports a limited test of Cinder first and same-duel revives. Public launch remains premature. The owner approved the opening on the tablet study build. There is no independent evidence of enjoyment, comprehension or voluntary return yet.

## Release status

Google Play received **1.0 (5) – Cinder first and revive fix** for a full rollout to the existing [closed Alpha track](https://play.google.com/console/u/0/developers/6133366737213124191/app/4975135979704104563/tracks/4701340745200245703). The approved fix restarted build 4's pending review. After automated checks finished, the [publishing overview](https://play.google.com/console/u/0/developers/6133366737213124191/app/4975135979704104563/publishing) listed build 5 alone under **Changes in review** and confirmed “Your changes are now in review.” Managed publishing was off. Google approval and availability to testers were still pending at the last check. No internal, open or production release, change of testers or countries, recruitment or advertising spend. Only the authorized privacy notice changed on the website.

Play estimated **219 MB** for new installs. The intentional touchscreen requirement excludes 19 models from build 3's catalog. Play reported zero affected installs across one phone, three tablets, six TVs and nine desktops. Build 5 had no further exclusions. The remaining Java mapping warning is expected with release minification off. Play recognized the native symbols for both uploads.

## Decision gates

1. **P0 · Delivery and saves.** Once Play reports availability, check a Play-installed upgrade from 3 to 5 and a clean install on separate profiles. Keep the existing save. Verify the opening, campaign checkpoint, mute setting, wallet, interruptions, boss state and both revive paths. The emulator exercised 3 → 4 and 4 → 5. A direct Play update still needs validation. For reproducible data loss, crashes or a blocked first duel, pause expansion, preserve a repro and ship a higher-code fix after approval. Avoid a reinstall that erases local progress.
2. **P1 · Hardware.** Run the [phone and tablet matrix](performance-audit.md#device-gates-for-checkpoints-2-and-4) before broader distribution. Validate fast releases, aim, heat, battery, audio, frame pacing and readability on the actual Play build. The software-rendered emulator is unsuitable for sign-off.
3. **P1 · Evidence of fun.** The Alpha package gives new players Cinder first and contains no study recorder. Its four observed opt-ins are enrollment only. Use the [separate 20-person study](playtesting-plan.md) for comparisons, with consent and withdrawal procedures reviewed first. Anyone already exposed to this opening cannot be an unassisted first-time control. Report prompted and voluntary sessions separately. The Play production-access counter and [testing rules](https://support.google.com/googleplay/android-developer/answer/14151465?hl=en) are separate from product validation.
4. **P1/P2 · Commercial readiness.** Refresh the [listing evidence](marketing-strategy.md) before public distribution. Keep live monetization, balance experiments and the [three signature proposals](signature-mechanic.md) deferred. Retain the original core while testing the hen rescue. Review privacy and audience decisions again if services change.

## Checkpoint 1 gates at entry

| Gate | Current evidence | Needed to move forward |
|---|---|---|
| Reproducible baseline | Local game contains 55 pre-existing changes outside the requested branch's original commit. Android evidence is from an existing APK. | Preserve and identify the intended gameplay revision in version control before distributing a candidate. Build a separately named, hashed test artifact. |
| Reliability F1 | Ordinary retry, pause and checkpoint worked. Two synthetic cached inventory shapes blocked duel construction. | Migrate or safely normalize inputs, verify legitimate paid and earned progress and repeat interruption checks without data loss. |
| First session G1–G5 | Time to control can exceed 30 seconds. Early releases lack immediate explanation. Skip and completion collapse. | Demonstrate quick access, accurate skip handling, visible reload and live defense teaching. Preserve story access and instant free retry. |
| Balance B1/B2 | Scripted map clear with one loss. Large response to guard policy in Book I. | Paired regression runs and fresh players before HP, cooldown or reward changes. Verify readability through the first paired boss and investigate Root Keeper. |
| Technical T1 | AVD tests cover two aspect ratios. Performance evidence is software-rendered only. | Physical-device smoke pass, stable frame pacing, input, thermal, memory and resume checks on the actual candidate. No blanket compatibility claim. |
| Measurement A1/V1 | Design and recruitment protocol only. | Validate consent and offline failure modes, authorized dashboard access, known event counts and denominator coverage. An observation-only pilot can run without analytics if consented. |
| Commercial M1/K1 | Test-only inventory and stale artwork. | Isolate all test offers, refresh truthful materials, check candidate permissions, policy, store identity and target audience. Any commercial change requires its own review. |

Consider a redesign only if players can reliably aim, catch and defend, yet repeatedly choose to stop because the next fight offers no interesting decision. Public-launch preparation requires repeatable quality, real unprompted return evidence with mature cohorts and uncertainty, an accurate listing and a separate owner decision. The [targets](analytics-design.md#provisional-interpretation) are hypotheses. No current retention value exists.
