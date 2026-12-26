# Closed Alpha verification · 26 December 2026

These are engineering tests with synthetic input. There are no participant results. See the [release decision](../../launch-readiness.md) and [performance limits](../../performance-audit.md).

## What changed on screen

The screenshots are size-reduced exports from a private Android emulator. The two zero-shot runs control for how many eggs the player used before defeat.

| Case | Evidence | Observed |
|---|---|---|
| Update 3 → 4 | [Before](prior.jpg) · [after](upgrade.jpg) · [checkpoint](checkpoint4.jpg) · [resume](resumed4.jpg) | Continue, muted audio preference and three diamonds survived. The round-start save went to Cinder without forcing the new tutorial. |
| First campaign, 4 | [Dialogue](fresh.jpg) · [shield](guide4.jpg) · [story](story4.jpg) · [duel](duel4.jpg) | After choosing Prefer not to say and Play, Pip asked why Cinder was attacking. OK released the guide. Reflection, pickup and a hit led into the flashback. Skip Story started the scored duel. |
| Diamond revive, 4 | [During the fight](hit4.jpg) · [defeat](afterhit4.jpg) · [return](revive4.jpg) | 67% boss health and 800 points survived. Four diamonds became one. Accuracy went from 50% at defeat to 40% on return. This prompted the separate zero-shot check. |
| Update 4 → 5 | [After upgrade](v5start.jpg) | Continue and the previous zero balance survived the in-place install. |
| First campaign, 5 | [Dialogue](dialog5.jpg) · [shield](shield5.jpg) · [automatic story](story5.jpg) · [duel](duel5.jpg) · [manual guide skip on a separate profile](skips5.jpg) | Both paths reached the flashback. The scored duel started with five eggs, three diamonds and four hens. |
| Zero shots, 4 | [Before](idle.jpg) · [defeat](idlelost.jpg) · [revive](idlerevive.jpg) | One fast Revive tap wrongly left four of five eggs. |
| Zero shots, 5 | [Before](idle5.jpg) · [defeat](idleloss5.jpg) · [revive](idlerevive5.jpg) · [separate tap](deliberate5.jpg) | Same tap at (953, 465) retained five eggs. Another tap at that position fired one. Three diamonds spent once, three hearts restored. |
| Offline reward, 5 | [Damaged boss](damage5.jpg) · [defeat](lostad5.jpg) · [local timer](testad5.jpg) · [return](adrevive5.jpg) | Synthetic adult profile, Decline Both. Cinder remained at 84%, with 400 points, 25% accuracy, one egg and four diamonds. Three hearts returned. No live ad was requested. |

The pictures span multiple frames. Exact pose, surviving projectiles, cooldown, clock, immunity and one-time payment are covered by the combat regression in [CheckpointChecks](../../../../Assets/Emberkeep/Tests/CheckpointChecks.cs). The [input regression](../../../../Assets/Emberkeep/Tests/Playtest.cs) simulates the UI handling a quick click before the game reads the pointer in the same frame. It also checks that the next frame accepts a fresh tap.

## Reproducing the release inputs

Both versions use Unity 6000.7.1f1, IL2CPP ARM64, version 1.0, package `com.littlehavocgames.emberkeep`, SDK 26–36 (minimum and target respectively). Invoke `Emberkeep.Editor.EmberBuild.AndroidRelease` with `-closedCinder` and a separate `-buildOutput`. The temporary staging helper used a local intermediate signature. Only the bundles re-signed with the existing Play upload key went to Alpha. No signing material is in the evidence.

| Build | Git base and verified inputs | AAB bytes and SHA-256 | Native symbols ZIP SHA-256 |
|---|---|---|---|
| 4 | `aa1044a` · [manifest](build4.sha256) | 247162409 · `7b99ddb7190ace756316daccffaed28956af6dc4eb834782b88f96fb89f5cdf6` | `40afcc550a8ccfbbbc50412e1bf3322cc03a606b69108e360b4a35390347889f` |
| 5 | `397b9ba` · [manifest](build5.sha256) | 247160688 · `ef2d861ce27bafc3fbf472de7262a2c6cf04d07111e12fa968c8db99fc37956f` | `6c9733c0f63ca8d872887eff74c0c10d328a138d18418d88188118bfb7f6569c` |

Each base needs its working files, including the approved opening, shader and pre-existing art and gameplay edits. Private local archives in `Builds/Android/Closed/` preserve the 51 modified or untracked project inputs per version. Only use the matching archive in a disposable checkout. Verify with `shasum -a 256 -c docs/product-validation/evidence/checkpoint-4/build5.sha256` from the project root, using the manifest from this evidence directory. The 1,026 input hashes cover Assets, ProjectSettings and Packages before temporary signing settings. They do not guarantee a byte-identical rebuild.

- `EmberKeep-Closed-1.0-4-inputs.tar.gz` SHA-256 `3b22b067f7d89c569e33dfb6f05c0ee85ccffd63e2de972669820a772022a428`
- `EmberKeep-Closed-1.0-5-inputs.tar.gz` SHA-256 `65f4518d6d4072929ab368cf3d971158c7b6f6c0585c0250be17f9b0d43ca64d`

## Checks and boundaries

- Android release preflight and all 16 offline checks passed on each signed AAB. Both upload certificates matched. Seven native libraries passed 16 KB checks. Local ARM64 splits passed `zipalign -c -P 16 4`. Bundletool 1.17.2 used a shared local debug signing key for emulator installs. Play signing, real device delivery and downgrade recovery remain separate checks.
- No INTERNET, ACCESS_NETWORK_STATE, advertising ID or installed purchase verifier. Both bundles retain vibration, notifications, billing and a package-specific signature permission. The closed flag brings in the opening. The player compiler flags and generated game code excluded the private study recorder and export path. No participant telemetry is available from Alpha.
- Both Editor runs passed combat, ad privacy and the 58-record synthetic study suite after startup. The first attempt during the opening reported a missed hen with zero shots in Dialogue. The successful runs used isolated progression after startup. Editor preferences were restored, Play Mode stopped and the scene was clean. Six study/pilot and eight verifier Python tests passed locally.
- The [privacy notice](https://little-havoc-games.web.app/ember-keep/privacy-policy) was published twice with approval. Hosting revisions went from `b426661c4111e6d5` to `31d9205e275f0b0d` to `7e9fa6d8d696cbc7`. The comparison of all 41 paths and the hosting configuration showed only `ember-keep/privacy-policy.html` changed each time. Public responses matched the corresponding files.

## Private study pair

Rebuilt locally from the same build 5 working files using `AndroidStudy` and the `-studyStoryFirst` option for the control. Both are in `Builds/Android/Checkpoint4/`. Neither was sent to Google or to participants. They use separate app identities and omit the Alpha age and test advertising screens. Each passed 15 offline checks and 16 KB ZIP alignment. Badging showed vibration and a package-specific receiver permission only.

| APK | Bytes | SHA-256 | Opening and return after zero shots |
|---|---:|---|---|
| Emberkeep-Study.apk | 221272180 | `0cf77f51841abd4e13051c8a9a6e38028f1dc7064b13c1a61003f2b18ec3d90a` | [Pip’s question](pilotcinder.jpg) · [five eggs](StudyRevived5.jpg) |
| Emberkeep-StoryStudy.apk | 221271916 | `4782de47bbabfcd113ef47829d8f5d573c10cdaf5b3610b01fc29ef287c1886e` | [The Evening Bell](StoryStudyFirst5.jpg) · [five eggs](StoryStudyRevived5.jpg) |

The AVD initially displayed a system timeout while the second build was compiling. ActivityManager identified Android System UI and a Google system process. Discarded that attempt and restarted the Cinder study on a clean synthetic profile. [No Thanks](pilotchoice.jpg) allowed play in both variants. Following the skip controls led to the same scored encounter, then a single gem payment returned with three hearts and all five eggs in both. Repeat the opt-in, export and erasure checks on the intended handsets ahead of enrollment. The [earlier export tests](../checkpoint-3/README.md) cover version 3.
