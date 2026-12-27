# EK-FLOW-01 · Flock escorts in Campaign

**27 December 2026** · [Local Android test build](../../../../Builds/Android/EK-FLOW-01/Emberkeep-Campaign-TestShop.apk) · [Validation log](../../implementation-progress.md#ek-flow-01)

After Chapter 4 in each book, the chapter gallery highlights **Flock escort**. Choose **Play Escort** to protect the hens or **Go to Chapter 5** to continue. The Hen card is also available whenever the book is unlocked. If you visit it early, the other action returns to your current chapter.

![Flock escort between Chapter 4 and Chapter 5 with the choice to play or continue](escort.jpg)

The [Books page](books.jpg) retains the illustrated map and reading controls. The [chapter gallery](chapter.jpg) keeps the original numbers and stage selections. The separate bonus picker and its keyboard and controller shortcuts have been removed.

## Playing and replaying

Save at least two hens by shooting the charging dragon or reflecting its attack in the marked lane. Saving all three hens and interrupting two casts each earn an extra star. Escort stars stay separate from chapter stars.

| First win | Continuing |
| --- | --- |
| ![Three escort stars, 80 gold and 2 ore earned](won.jpg) | ![Chapter 5 selected with the escort stars still visible](advance.jpg) |

The first win in each book pays 80 gold and 2 ore. A [repeat win](replay.jpg) pays 15 gold. Once you win the escort, advancing past Chapter 4 takes you straight to Chapter 5. You can still select the escort card to replay it.

## Book I checkpoint

The game saves Chapter 5 and the upgrade chosen after Chapter 4 before showing the [optional escort](book1.jpg). On a [loss](defeat.jpg), **Free Retry** restarts the same escort. **Chapters** returns to the card where you can choose to continue. Both paths preserve the saved campaign.

The Unity test started with a pending Chapter 4 upgrade. Skipping the escort, returning from a loss and retrying successfully all reached the [Chapter 5 story](story.jpg) and [Volta fight](fight5.jpg) with the same 5,050 points, five hearts and four upgrade choices.

## Local verification

- A Play Mode test simulated the Chapter 4 completion screen for each book. It checked the optional offer, skipping without a reward, arrow navigation in both directions and all 88 chapter selections. The automated pilot won each escort. The test then checked the first payout, the unchanged chapter count and the return to Chapter 5.
- TextMesh Pro reported no overflows in nine book views, 167 stage previews and the nine escort preview and result pairs. Captures above show the Unity 6000.7.1f1 Game view at 1280 × 720 using disposable profiles.
- [Navigation checks](../../../../Assets/Emberkeep/Tests/Playtest.cs) cover the gallery and stage transitions. [Challenge checks](../../../../Assets/Emberkeep/Tests/ChallengeChecks.cs) cover availability, star saves, rewards and existing challenge mechanics. The [campaign simulation](../../../../Assets/Emberkeep/Tests/CampaignSweep.cs) now schedules escorts after Chapter 4.

## Android phone layout

On a fresh API 37 emulator at 1600 × 720, the [Books page](phone-books.jpg) opened Book I. The [escort card](phone-escort.jpg) launched the [rescue](phone-play.jpg) even though Chapter 5 was locked. After a [loss](phone-defeat.jpg), **Chapters** returned to the same card. **Go to Chapter 1** selected the [current chapter](phone-early.jpg) without advancing the story.

In [locked Book III](phone-locked.jpg), tapping **Locked** did not start a fight. Android Back returned to Books with Book III selected. Physical device testing remains open.
