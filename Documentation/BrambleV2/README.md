# Bramble V2 and campaign checkmarks

[Watch Bramble in flight](BrambleFlight.mp4) · [Portrait](BramblePortrait.png) · [Eye detail](BrambleAmber.png) · [Original Bramble](Legacy.png) · [Book I fight](Bramble4.png) · [The Root Keeper](Bramble38.png)

![Bramble in flight with leaf wings, bark scales and a branching tail](BrambleV2.png)

## Find Bramble in Unity

The game loads the [V2 prefab](../../Assets/Emberkeep/Resources/Emberkeep/BrambleV2.prefab) by default. In **Books → The Evening Bell → Chapter 4**, play **Hold on, Bramble** for a single encounter. The final stage of **Book 4 → Chapter 10** shows his guardian form. Bramble keeps his leaf wings and branching tail across the islands. Island colors still affect the foliage, and the guardian carries a floating seal.

To switch back, exit Play Mode and enable **Use Legacy Bramble** on the scene's **Lookout** component before pressing Play. The [original prefab](../../Assets/Emberkeep/Resources/Emberkeep/Bramble.prefab) and its nine meshes remain in the project. [Bramble-v1.zip](../../Backups/Bramble-v1.zip) also preserves the original files, source materials, Blender project and related scripts. Use the Inspector toggle for normal comparisons. Restoring the older scripts over the new ones would remove the V2 integration.

## Edit the model

Bramble's [editor scripts](../../Assets/Emberkeep/Editor/BrambleV2) build nine mesh assets. To regenerate them after editing the geometry, choose **Emberkeep → Models → Rebuild Bramble V2** in Edit Mode. This replaces the generated V2 meshes, materials and prefab while preserving asset IDs. Keep manual artwork edits outside those generated assets.

The [Heartwood shader](../../Assets/Emberkeep/Materials/Heartwood.shader) adds bark grain and amber iris fibers. Vertical pupils follow the target, tighten during attacks and move under fixed highlights. The meshes store shadows between plates and leaves in vertex alpha. The game animates the joints, wing membranes and tail without generating the model in battle.

| Base rig | Vertices | Triangles |
| --- | ---: | ---: |
| Original | 169,797 | 303,024 |
| V2 | 169,394 | 271,474 |

Counts exclude seasonal accessories and island ornaments.

## Campaign progress

Gold-rimmed checks mark each cleared [book](BookChecks.png), [chapter](ChapterChecks.png) and stage. In the example below, the first stage of **The root keeper** is complete, the second is available and the third is locked. The chapter earns its own check after the last fight. [Replaying a completed stage](ReplayChecks.png) leaves the latest checkpoint intact. A resumable campaign keeps its **Continue** action.

![An in-progress boss chapter on The Briar Crown](StageChecks.png)

The examples use an isolated test profile. In Unity Play Mode, 15,008 marker checks covered all 168 progression states. The route tests used simulated victories for all 167 fights and 31 Night Watch waves. The button tests opened all 88 chapters and all 167 fights and checked lock states, replay, selected opponents and text overflow. Combat checks exercised the moving head, open jaw, body and wing hit regions. Both ordinary and guardian configurations retained V2's wing and tail meshes on every island.
