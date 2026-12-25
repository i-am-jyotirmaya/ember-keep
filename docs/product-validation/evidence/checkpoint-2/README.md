# Checkpoint 2 · Two ways into Cinder

**Decision** — Keep the rescue opening as a study option. A player can protect a named hen, turn a friend's attack back on him and fire an egg before hearing the backstory. That gives the first chapter a question to answer. The new opening also lets someone succeed without learning to move. Test that trade-off before changing the default.

These are Android emulator captures and scripted inputs on 25 December 2026. No human study results, voluntary returns or retention estimates exist. [Test log](../../implementation-progress.md) · [Device measurements](../../performance-audit.md) · [Raw timestamps](opening.csv)

## At about four seconds after Play

| Story first · control | Cinder first · study |
|---|---|
| ![The first story page offers Skip Story and Next](control-threat.jpg) | ![Cinder's fireball, hen and shield ring](trial-threat.jpg) |
| +3.711 s. The illustrated story is skippable. | +3.706 s. The real fireball waits in the reflection window. |

The original [Checkpoint 1 sample](../emulator-startup.csv) showed page four at +24.155 s. In the offline [control](control-fourth.jpg), page four displayed Start Practice at +25.006 s with autoplay and no intervention. The control then led into the [original movement lesson](training.jpg). Both arms had the same desktop host, virtual device, display settings, input method and offline safeguards. The control changes both order and the content of the rehearsal relative to the study. These observations cannot isolate the impact of dialogue alone.

## Cinder-first sequence

| Capture request after Play | What happened |
|---|---|
| [0.945 s](trial-first.jpg) | Pip asks “Cinder, why are you attacking us?” The first breath is aimed at Pip beside Marigold. Skip is available. |
| [3.706 s](trial-threat.jpg) | A ring marks the hen, another marks the shield. Waiting here cannot damage Pip. |
| [5.859 s](trial-saved.jpg) | The shield tap at 4.705 s returned the shot. Four hens remain. The net lights up. |
| [7.704 s](trial-pickup.jpg) | A net tap at 6.876 s took the basket from 5 to 8. The aiming ring moves to Cinder. |
| [10.305 s](trial-ready.jpg) | The shot at 8.953 s hit. Pip calls Cinder his friend and offers Story. Seven eggs remain. |
| [Story](book.jpg) → [scored fight](defend.jpg) | Later taps opened the illustrated flashback and skipped it. No second tutorial. Cinder starts at 100%, with five hearts, five eggs, three diamonds and zero points for Pip. |

Timing is from a host monotonic clock. The CSV records command start and return, including screenshot transfer. The image was sampled within that interval. The reference resets for Play. Guard, net and aim are planned taps. Other than these and Play the rows are capture requests. The control uses the same sampling labels, so “threat” there means the corresponding time sample. End-to-end time depends on how and when players respond, read, skip or abandon. The single scripted catch falls inside the ten-second design goal. A human median remains unknown. Both routes still contain the story and a rehearsal. Earlier control does not establish earlier entry into scored combat.

## Feedback during combat

| Before | After |
|---|---|
| [Earlier loss](../death.jpg) gave both choices equal gold styling and described the cost. | [New loss](loss.jpg) identifies a lethal fireball and recommends a late shield. Gold marks Free Retry. The tap [restarted](retry.jpg) with the same three diamonds. |
| An early release could leave no notice. | [Two releases 251 ms apart](blocked.jpg) spent one egg. The second displayed Too Soon beside the reload bar. |
| Only the frozen rehearsal showed the shield ring. | [A moving fireball](cuerestore.jpg) triggered the echo in a restored 4:3 duel. Guard timing and projectile speed stayed unchanged. |

![Fireball defeat with a cyan cause and a gold Free Retry button](loss.jpg)

The [study map](map.jpg) has no Shop or reminder control. Returning from Home [paused combat](resume.jpg). Force-stop, restart and Continue [restored Cinder](restore.jpg). These are separate QA routes. The measured first-session sequence ends at the Story action.

## Local build recipe

Use the Android target in Unity 6000.7.1f1. Use an isolated project copy for batch builds. Both entry points require LocalTest and no PlayVerifier. Do not define study symbols globally. The ordinary Android test and release entry points keep their existing paths. Local artifacts were copied into the ignored directory `Builds/Android/Checkpoint2`. Nothing was published.

| Build | Invocation in batch mode | Application ID | Size and SHA-256 |
|---|---|---|---|
| Emberkeep-Study.apk | `-executeMethod Emberkeep.Editor.EmberBuild.AndroidStudy` | `com.littlehavocgames.emberkeep.study` | 221,226,234 B · `e662ae5de711b686db97a26e36dc6e7593d16445b19daa7384d61860a342746a` |
| Emberkeep-StoryStudy.apk | same method with `-studyStoryFirst` | `com.littlehavocgames.emberkeep.story.study` | 221,225,298 B · `6d1972d1102cf86280b438b1eecdf0bf633797034c81595bbc99b281d26da0b7` |

Both use the same product label. Identify the package before testing and present one variant per participant. The menu entry **Emberkeep → Build Offline Study APK** selects Cinder first. Verify each output with `python3 Tools/check_test_ads.py --offline <apk>` and inspect the merged permissions. The APKs include the pre-existing local game changes recorded in the [baseline](../../implementation-progress.md#baseline-identity). A clean branch checkout alone will differ.
