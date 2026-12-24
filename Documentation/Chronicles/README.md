# Emberkeep • The illustrated campaign

[Android test APK](../../Builds/Android/Emberkeep-Chronicles.apk) · [Read the complete story](Story.md) · [Book selector](IslandBooks.png) · [Chapters and stages](StagePicker.png) · [Illustration sheets and prompts](Illustrations.md)

## Playing and reading

Choose **World Map → Books** to choose an island. **Chapters** displays every fight in the selected book. A single-stage chapter has one button. Longer chapters have separate stage buttons below the chapter name. Select an available stage and use the gold button to start. Stages unlock in order. A replay can never move the highest unlocked stage backward. A battle interrupted before victory restarts from that stage’s opening.

The original **Play** campaign still follows Pip’s first eight duels in order and retains the Book I forge checkpoint. Selecting a different duel from the chapter list leaves that checkpoint intact. **Night Watch**, permanent equipment and the [shop](../ShatteredSky.md) share the existing profile. Night Watch changes island themes every ten waves.

Choose **Story** and tap an island to read its full book, or select **Read All Nine Books** for uninterrupted storytelling. **Read This Book** and **Read Chapter** are also available on the world map and chapter screens. Reading is available whether or not the battles have been won. The reader remembers the autoplay preference and starts at the selected section’s opening each time.

| Action | Keyboard | Controller |
| --- | --- | --- |
| World Map / Story from title | W / S | Left shoulder / west |
| Change tab | Tab | Shoulders |
| Browse stages and chapters | Left or right for stages, up or down for chapters | D-pad |
| Primary / alternative action | Enter or Space / 2 | South / west |
| Pause or resume autoplay | A | West |
| Turn pages manually | Left or right | D-pad left or right |
| Skip sequence or close book | Esc | East |

Autoplay is on by default. A small bar tracks the reading time for each page. Longer pages stay on screen longer. In the campaign the reader waits at **To Battle** or **Defend** so an unattended player cannot be attacked. In reading mode it can play all 140 pages. Book I has 33 pages, including a new prologue about Pip’s grandmother, Linn. Books II–VII have 13 pages each, Book VIII has 14 and Book IX has 15. Every chapter has its own illustrated opening.

![Book I prologue](BookOne.png)

## The nine island bosses

The new models use the original flight skeletons and hit volumes. Each island has fitted 3D wings, crests, tails, scale colors and boss variants. Seasonal decorations remain on the tower, Pip and hens, while the bosses keep their crowns visible. Two encounters have a pair of guardians.

![The nine boss encounters, in campaign order](BossSheet.png)

| Book | Boss | How the fight changes |
| --- | --- | --- |
| The Evening Bell | Eclipse Twins | Free one twin to refresh the shield for the surviving dragon. |
| Cinderfall | Furnace Heart | Reflect the furnace vents before they spread across the deck. |
| Frostglass Sea | Winter’s Eye | Sidestep a widening ice fan. Returns load fire eggs. |
| The Briar Crown | [Root Keeper](Guardian38.png) | Return a stone before it breaks into rebounding waves. |
| Stormreach | Nimbus | Move after the first bolt. The echo can fork inward. |
| The Sunken Library | [Keeper of Names](Guardian58.png) | Match the changing seal or reflect a shot to open the armor. |
| The Hollow Isles | Voice of Night | Watch the mirrored shots and use a return to reveal the silhouette. |
| The Broken Crown | Broken King | Follow the crown between two dragons, then break the surviving guard. |
| The First Dawn | [Eclipse Guardian](Guardian88.png) | Combine the five allies’ elemental gifts into a chorus. |

## Music and scene structure

The title keeps **Cloudstep**. Story sequences crossfade into [Paper Wings](../../Assets/Emberkeep/Resources/Emberkeep/Audio/PaperWings.wav) or [Silver Ink](../../Assets/Emberkeep/Resources/Emberkeep/Audio/SilverInk.wav) with a page turn and an ambient loop for each island. Regular combat rotates through [Cinder Rush](../../Assets/Emberkeep/Resources/Emberkeep/Audio/CinderRush.wav), Windward and Night Current. Bosses use Chainbreaker and [Last Eclipse](../../Assets/Emberkeep/Resources/Emberkeep/Audio/LastEclipse.wav). The music briefly dips for attack warnings. The [score generator](../../Tools/sky_score.py) reproduces the 17 new clips.

The existing two-scene build is sufficient. **Opening** loads **SampleScene**, which runs the map, reader and all battles. Each mission supplies the island, encounter and boss state. Lookout selects the sky painting, lighting and dragon geometry when that state changes. Keeping one gameplay scene preserves the camera, hit tests, profile, audio crossfades and pause behavior across islands. No scene or prefab files changed.

## Implementation and checks

- [Chronicles](../../Assets/Emberkeep/Runtime/Chronicles.cs) binds the manuscript to illustrations and campaign boundaries. Storybook manages reading and playback. SkyAtlas, SkyRoute, SkyProgress, Voyage and EmberGame manage book, chapter and stage selection. Hud fits the boss names. The profile keeps the original keys plus `emberkeep.story.auto`.
- [IslandDrakes](../../Assets/Emberkeep/Runtime/IslandDrakes.cs), Drake, Lookout, FestivalWardrobe and the Glaze and Panorama shaders supply geometry, materials and skies. [BossPatterns](../../Assets/Emberkeep/Runtime/BossPatterns.cs), Siege, Encounter, Expedition and Fireworks implement the attacks and warnings. Soundtrack handles music and ambience. Unity generated the asset metadata. No packages were added.
- The first visual review caught overlapping boss labels and hats obscuring the crests. The second verified the resized labels, exposed crowns and revised stage controls. The final eclipse capture used the lower Android graphics tier. The open Editor returned to quality level 5, stopped Play Mode, no background running, auto-tick off and a clean scene.
- Play Mode rendered **140 distinct illustrations** with no text overflow. Tests checked actual autoplay, accelerated full-book playback, pause, resume, waiting before battle, all 88 chapters, all 167 stage selections, island assignments, locks and replay checkpoints. The existing combat and save tests passed. Scripted victories checked progression through all 167 campaign stages and 31 Night Watch waves. Separate tests checked all nine boss phase transitions and Night Watch isolation. Human difficulty and full playtime still need playtesting.
- The Editor reported zero new console errors. The Android build succeeded with zero errors and 375 warnings, including 370 shader warnings, three IL2CPP compilation notices, the missing Play license key and a diagnostics symbols notice. The 206.8 MB debug-signed APK passed archive integrity, ARM64, alignment, orientation and font checks. It has not been installed on a phone. Google Play release still needs a signed bundle and [billing setup](../ShatteredSky.md). The previous builds are preserved.
- The temporary restore point and test captures are in `Temp/restore/Chronicles` and `Temp/UIReview`. Selected previews are preserved here. Workflow references included Unity CLI, Pipeline, uGUI, UI visual design, Canvas, Canvas Scaler, RectTransform, event handling, TextMeshPro, safe areas, art direction, character motion, game audio and visual scorecard guides. The project’s existing painted style, Universal Render Pipeline, uGUI and Input System were retained.
