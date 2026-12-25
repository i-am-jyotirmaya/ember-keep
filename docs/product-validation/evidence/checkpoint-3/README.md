# Checkpoint 3 · local test evidence

**No independent participants or retention observations.** Everything below is engineering QA. Do not compare the timing of injected touches to a human session. The dashboard screenshot uses a separate, explicitly synthetic dataset.

## Candidate identity

Both local APKs are in the ignored `Builds/Android/Checkpoint3/` folder, version 1.0 (3), ARM64, minimum SDK 26, target 36. Unity 6000.7.1f1 built a disposable copy of the shared workspace. The C# changes through `2a28bc5` are included. Both APKs also include pre-existing working edits and the concurrent opening changes, including the dialogue and PracticeShade shader. These dependencies remain outside the checkpoint commits. A clean branch checkout alone will not reproduce the visual comparison. Verify the [source manifest](source.sha256) against the intended working files before rebuilding. It covers Emberkeep C# sources, Java source template, opening scene and guidance shader, not every imported asset or build setting.

| APK | Application suffix | Bytes | SHA-256 |
|---|---|---:|---|
| Emberkeep-Study.apk | .study | 221272052 | `9010124b407d37536dbb8aa1c534a638e509527ba3a3cd4492f7985878bd2eb9` |
| Emberkeep-StoryStudy.apk | .story.study | 221272600 | `274ad31e781d243bf375aee4642b3f1c63f71df163c6dd9d8d1c31bc0fd6ae3c` |

No installation on a participant device, distribution, upload, service change or deployment by this checkpoint. Both use the existing AndroidStudy builder. Pass `-studyStoryFirst` only for the control. Test-only profiles do not replace the normal app, but upgrading an existing study profile preserves progress. Do not use a returning profile to time a first play.

## Android evidence

Disposable Android API 37 ARM64 emulator, 1600 × 720 landscape, 300 dpi, 2 GiB virtual RAM, software graphics. The first emulator process exited during boot and ADB connection. A separate software-rendered boot succeeded. These are screen and flow checks, with no claim about real frame pacing, touch latency, thermals, battery or device compatibility.

- Both final archives passed all 15 checks in `python3 Tools/check_test_ads.py --offline <apk>`. Android badging showed VIBRATE and the package-specific dynamic receiver permission. No internet, network-state, billing or notification permission. No live SDK or ad request was exercised.
- On a development iteration, declined recording, reached Play, then opted in via Study. Exported through the Android picker. After Stop & Erase, enabled again and exported four fresh events with a different installation code and zero shared event IDs. Updating the APK in place still showed Continue. Android rejected direct inspection of the private directory on the non-debuggable build. Local deletion was checked separately with the Unity temporary journal. No physical storage erasure or process-kill guarantee follows from this.
- Initial Cinder trace showed 6,183 gameplay ms before control and zero cinematic pages. A later build recorded zero at first control and three pages. An arrival-frame Skip gesture initially appeared as a blocked shot in both openings. Final traces recorded zero such rejections.
- Final Cinder APK recorded the first guard, reflection, rescue, catch, hit, one completed lesson, three observed story pages and a scored level. The control recorded three pages, one background/resume pair during the story, first movement, one explicit skip and a scored level. Both were paused and returned to the title deliberately. There were no application_error or events_dropped rows in these two files. This is not a crash or delivery guarantee.
- Authenticated Flask test-client import accepted 36 and 24 records respectively, then zero on both repeats. Verified 60 rows in the isolated store and zero following two owner withdrawals. No participant database was created. Exports containing pseudonymous identifiers are excluded from these artifacts.

| Final Cinder shield cue | Final story-first opening |
|---|---|
| ![Guided reflection](guided-reflect.png) | ![Story-first control](story-first.png) |

[Consent screen](consent.png) · [Pip’s dialogue](dialogue.png) · [Automatic flashback](flashback.png) were captured on earlier CP3 iterations. The shield and control images above are from the final APKs.

## Regression evidence

- Editor Play Mode, SampleScene at 1570 × 799, passed `EmberGame.CheckCombat` and `AdPrivacyChecks.Run`. Ten monitored Editor preference keys compared after the run, zero changed. Scene clean, Play stopped, auto tick restored, no current Unity console errors. These are custom checks.
- In the Editor run `Emberkeep.StudyChecks.Run(null)` from the project assembly. Its synthetic test exported 58 events. Cases include skip, replay, abandonment, defeat, revive, second defeat, parent retry, paired boss credit, bounded error categories, pause/focus bounce, timeout, disk failure, overflow and queued withdrawal. A 58-record Unity file also imported into the synthetic environment, with zero added on repeat.
- Compiled clean branch sources using Unity compiler response files for Android Editor, normal Player, Cinder and Story variants. This checks compilation separately from the working-copy APK tests.
- Python 3.15 and Flask 3.1.3. Six unittest cases passed in [Tools/Study](../../../../Tools/Study/README.md), including constructed 20-person fixtures, role boundaries, insecure origins, CSRF, lockout, credential rotation, data isolation, invalid schema, deletion, expiry, cohort maturity and blank or assisted observations. Rendered the resulting HTML in isolated headless Chrome. No public or persistent server was launched.

## Dashboard preview · synthetic data only

![Viewer page using only synthetic fixtures](synthetic-dashboard.png)
