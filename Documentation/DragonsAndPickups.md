# Dragons, impacts and pickups

[Watch the gameplay clip](Highcourt.mp4) · [Final battle](EclipseBattle.png) · [Controls](Controls.png) · [Play instructions](../README.md#controls)

![The five posed models in the Unity Game view](FlightOfFive.png)

## The illustrated dragons

Compare the [previous Blender lineup](Drakes.png) with the [rebuilt meshes](EclipseDrakes.png) and [campaign illustrations](StoryArt.md). The group picture above uses the five animated rigs together for comparison. In the game, one or two dragons appear at a time. The [title](EclipseTitle.png) and [eighth encounter](EclipseBattle.png) use the regular game cameras.

The art direction and shading references in the craft-game-floors skill informed the silhouette, palette and rim light review. The existing Glaze shader retains the painted scales, lighting and the rig’s pigment data. It now casts eye light on the cheeks, lights the throat during attacks and bends each tail behind its root. The game clock drives that movement so it freezes on pause. The wing on the far side opens during a bank. The approach and release use the same violet chain motif as the illustrations.

Blender 5.3 regenerated 58 meshes across the three source files. The imported positions, normals, vertex colors and triangle indices matched the exported data. The existing meshes kept their Unity GUIDs. Play mode checks covered the head, jaw, torso and wing misses, both lanes of paired encounters, the Bramble to Volta HUD transition and all twelve pages through level eight victory. These checks ran on desktop. The highest triangle count for a single dragon is 303,024 for Bramble. Profile the paired levels on target phones when assessing mobile performance.

[Compare the original attack pose with the revised attack and resting poses](HighcourtFaces.png). The smaller teeth sit along each dragon’s own jawline. Each dragon now holds its heading and bank through a volley. Its flight determines the position of the mouth on the release tick. The shot targets Pip independently. The jaw closes gradually after release.

## Pip and the keep

The [opening illustration](../Assets/Emberkeep/Resources/Emberkeep/Bell.png) guided the cheek fur, goggles, scarf, flared bell of the mortar, stepped stonework and conical roofs. The [hens and roast](Marigold.png) use separate models. Elemental plumage picks up the color of its matching shell while keeping the feather shadows and a lighter face.

[Emberkeep.blend](../Tools/Emberkeep.blend) contains the character, birds and cannon. The firing lever pivots on the oak carriage. Its grip follows the near glove through recoil, then returns to rest when Pip raises the shield or sweeps the net. The hand position is set by `Grip` in Bastion.cs. The eight wardrobe portraits use the same head and goggles as the player.

[Three landscape paintings](Highcourt.md) establish the light on the front wall, the planks and both towers. The towers share a single mesh, with a flexible pennant above each roof. Collision remains on the stone base. The clip is a silent, fixed-step capture from the Unity Game view with the playtest pilot controlling Pip. It shows excerpts from the first and last fights.

## Dragon targets

[Front view](DragonTargets.png) · [Banked turn](DragonTurn.png) · [Breath attack](DragonJaws.png)

With Gizmos on, select a dragon root under **World → Dragon Flight** or open Bramble or Volta from **Resources → Emberkeep** in Prefab Mode. The yellow volumes follow the head, muzzle and moving jaw. Cyan volumes cover the torso. Edit **Skull**, **Chin** and **Torso** on the Drake component to tune the offsets and radii in the corresponding marker's local coordinates.

| Dragon | Build | Animation | Target shape |
| --- | --- | --- | --- |
| Cinder | Striped ram horns, ember sails, plated chest and reaching talons | Heavy strokes with a wide arc | Broad skull, wide snout and barrel chest |
| Glacia | Branching crystal antlers, whiskers, blue and white feather fans | Long glides and a sweeping tail | Narrow snout and two offset volumes along the curved body |
| Vesper | High bat ears, magenta wing membranes, curved spine and stinger | Quick, shallow strokes | Tapered jaw, broad upper chest and short, narrow abdomen |
| Bramble | Flowering antlers, bark plates and wings of veined leaves | A dip into a steep dive followed by a hold | Broad shoulders and overlapping chest and belly volumes |
| Volta | Golden crown, navy manta fins and forked lightning streamers | Fast lateral dashes with a short glide | Wide skull, shallow chest and small lower torso |

When an egg arrives, Lookout samples the current pose and casts a camera ray through the aim point. [TargetVolume.cs](../Assets/Emberkeep/Runtime/TargetVolume.cs) tests that ray in each marker's local space. The impact stays attached to the part struck. The overlays above show sampled hit tests and appear only in these reference images.

## Editing the art

- [Drakes.blend](../Tools/Drakes.blend) holds five collections with nine parts each. Keep the pivots in place when adjusting the eyelids, jaw, wings, talons or tail. The Finish vertex attribute stores pigment and lighting weight. [Drake.cs](../Assets/Emberkeep/Runtime/Drake.cs) projects the scales across the assembled rest pose and keeps them attached to the moving pieces. Wing tips flex a little behind each stroke.
- [Keep.blend](../Tools/Keep.blend) contains the staggered stonework, deck, handle, hoop and glove. [Lookout.cs](../Assets/Emberkeep/Runtime/Lookout.cs) projects soft shadows onto the planks. [HarvestRig.cs](../Assets/Emberkeep/Runtime/HarvestRig.cs) moves the glove and net during play.
- [Glaze.shader](../Assets/Emberkeep/Resources/Emberkeep/Glaze.shader) bends the hens at the neck and wing and maps the matching egg surface onto the plumage. The beak, comb and feet retain their own colors.
- [Siege.cs](../Assets/Emberkeep/Runtime/Siege.cs) controls recoil and grants pickups immediately. [Bastion.cs](../Assets/Emberkeep/Runtime/Bastion.cs) animates Pip and the cannon. [HarvestFX.cs](../Assets/Emberkeep/Runtime/HarvestFX.cs) draws eggs or a healing pulse. [EggImpacts.cs](../Assets/Emberkeep/Runtime/EggImpacts.cs) anchors the splat to the moving face or belly and releases fragments from the original impact point.
- [ControlMenu.cs](../Assets/Emberkeep/Runtime/ControlMenu.cs) reuses the authored Guide frame and button styles. The title and pause links appear in Play mode. Presets are saved on the device under `emberkeep.controls`.

## Rebuilding generated assets

Each Blender source contains its own Rebuild.py. Run it in Blender’s Text Editor. Drakes produces 45 meshes, Emberkeep produces 10 and Keep produces 3. The same importer accepts any of these baked folders. It writes a new temporary folder and prints the path. Manual sculpt edits need their own export. In the example below, substitute the printed path for /path/to/Drakes. The first command validates the entire set. Passing true in place of false updates the 45 Unity meshes while retaining their asset references. The next two commands rebake the surface and impact textures.

```sh
unity command script run --file Tools/DrakeMeshes.cs --entry DrakeMeshes.Main --args '["/path/to/Drakes/baked",false]'
unity command script run --file Tools/HideArt.cs --entry HideArt.Main
unity command script run --file Tools/ImpactArt.cs --entry ImpactArt.Main
```

## Campaign checks

[Playtest.cs](../Assets/Emberkeep/Tests/Playtest.cs) checks the five dragons in three poses. It compares the head and wing rotations with the jaw open and closed at the same instant, then compares the flight path with and without attack charge. The same flank shot lands on Cinder and Bramble and misses the other three. The checks also cover each special, including the split rock wave and Volta’s lingering trap. The paired tests defeat opposite slots first, verify that an egg only affects the struck dragon, and verify that reflected shots stay with their caster.

The illustrated campaign ran in Unity 6000.7.1f1 at 2560 × 1440 with an isolated wallet and progress record. The automated player cleared the eight levels with 96 hits and 11 dragons freed. The final campaign run advanced through all twelve story pages.

### Earlier checks before the model update

The automated player previously cleared all eight levels at 16:9 and simulated 390:844. It used the first upgrade choices in landscape and the second in portrait. Two consecutive runs with an isolated wallet and progress record unlocked all eight awards. The Collection checks equipped Starlight, started a paired level, cancelled a new run from pause and retried the selected level after defeat. The last Play session reported zero errors and warnings. The Blender project regenerated all 45 mesh files byte for byte.

The earlier [campaign preview](Campaign.mp4) shows selected moments from separate encounters with scripted input and a different outfit in each. It uses frames from Unity and the game's music and sound effects synchronized to the recording. The older standalone and Web builds were left unchanged. Testing used the Unity Editor and simulated screen sizes.

The workflow used Unity CLI’s playmode-verification-loop and integration-advanced guides, Pipeline command references for scripts, build and compilation, editor lifecycle, runtime, assets and capture, the game polish guidance for visual feedback, and the uGUI guidance for adaptive layouts and safe areas.
