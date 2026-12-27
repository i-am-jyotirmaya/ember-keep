# Pip V2

[Eight new outfits](Wardrobe.md) · [Watch the 16-second turntable](PipV2/Wardrobe.mp4) · [Compare all eight shooting effects](PipV2/Shooting.mp4) · [Watch the dragon impacts](PipV2/Impacts.mp4) · [Compare shield reflections](PipV2/Shields.mp4)

### Original rider and effects study

[Watch the 12-second preview](PipV2/Preview.mp4) · [Night Watch](PipV2/NightWatch.jpg) · [Far hand and lever](PipV2/Port.jpg) · [Volta](PipV2/Arc.jpg) · [Vesper](PipV2/Thunder.jpg)

![Pip reacting to a hit on the target](PipV2/Pip.jpg)

The silent preview uses Play Mode footage. It opens on a close-up of Pip, shows four launches, then shows Volta's split arc and Vesper's thunderbolt. The close-up of the salvo plays at two-thirds speed. The preview stages the attacks for timing. The battle camera, shot timing, and damage rules in the game are unchanged.

## Editing a skin

Open [Wardrobe.blend](../Tools/PipV2/Wardrobe.blend) in Blender 5.3. Use the scene selector to switch among the eight outfits. The first scene is Emberkeep, which uses ID 0 in Unity. Each scene includes six editable pieces and a fixed reference rider. Edit the near rear wheel once for all four instances. The linked far wheels mirror it.

| Object | Local coordinates in Blender |
| --- | --- |
| Hat | Moves with the head. Leave room for the moving ears and eyebrows. |
| Suit | Sits over the arms and boots. The torso leans during recoil and net catches. |
| Silk | Extends along negative X. Paint alpha 255 drives the upper end and 240 drives the lower end. |
| Carriage | Both axles sit at height 0.285 and X ±0.47. Keep the steering posts clear. |
| Wheel | Keep the outer radius near 0.285. The near wheel faces negative Y. |
| Mortar | The bore follows local positive Y. The launch socket sits at 0.98 along that axis. |

Use **Edit Mode** so the joint pivots stay fixed. Keep the six objects and their `fitting` properties. Each piece has a point color attribute named **Paint**. Preserve alpha 255 for regular paint and 240 for glints on jewelry. The **Direction** vector stores smooth normals in local space. Remove that attribute on a reshaped piece to export newly calculated normals.

### Exporting edited clothing or gear

From the project root, stage the 48 meshes, regenerate the eight portraits, then copy approved assets into Unity. The commands below refresh every set and preserve Unity metadata. Change the Blender filename in the second command when editing a copy. The first step supplies the reference rider for the portraits.

```sh
blender -b Tools/PipV2/PipV2.blend --python-exit-code 1 -P Tools/PipV2/export.py
blender -b Tools/PipV2/Wardrobe.blend --python-exit-code 1 -P Tools/PipV2/Wardrobe/studio.py -- export
blender -b --factory-startup --python-exit-code 1 -P Tools/Wardrobe/Portraits.py -- v2
cp Temp/OutfitsV2/*.regalia Temp/OutfitsV2/*_Portrait.png Assets/Emberkeep/Resources/Emberkeep/Outfits/V2/
```

The procedural source lives in [Wardrobe](../Tools/PipV2/Wardrobe). To rebuild from the original designs, substitute the command below for the second command above. It regenerates all staged parts, including the shadows baked into their paint. To rebuild only one category, append `-- Wheel`, `-- Mortar`, `-- Carriage`, `-- Suit`, `-- Hat` or `-- Silk`.

```sh
blender -b --factory-startup --python-exit-code 1 -P Tools/PipV2/Wardrobe/bake.py
```

After installing the assets, run `blender -b --factory-startup --python-exit-code 1 -P Tools/PipV2/Wardrobe/studio.py` to assemble a fresh `Temp/Wardrobe.blend` from the installed meshes and the exported rider. This leaves the editable master untouched.

## Editing the rider

Open [PipV2.blend](../Tools/PipV2/PipV2.blend) in Blender. The face, muzzle, smile, ears, brow and eye assemblies, cap, jacket, sleeves, gloves and boots are separate editable objects in the Pip frame. The wheels share a mesh. The two levers also share a mesh. Edit these sources once for all copies. The import combines the rider into one mesh for Unity and places the wheel and lever copies on the carriage. When the wardrobe initializes, the selected outfit supplies the chassis, wheels, scarf and barrel.

- **Paint** holds vertex colors and the original shading weights. **Direction** holds the artist normals. Keep these point attributes when editing topology.
- **Groom** stores the fur texture coordinates in X and Y. Z selects the dye channel. Zero protects the base paint, 1 takes the coat color, 2 preserves cream, 3 takes trim, and 4 takes silk. Values between 1 and 2 blend the brush tip and cheeks into cream. **Bend** gives a soft lock more movement near its tip. The export creates a 512 × 512 repeating texture for fiber color, slope and sheen.
- **FacePart** selects the motion in [PipMotion.hlsl](../Assets/Emberkeep/Resources/Emberkeep/PipMotion.hlsl). Preserve the **Close mouth** shape key when editing the smile or whisker pads. The heel weights on part 14 use the local forward coordinate to hold the boots on the carriage. Part 15 follows the port lever grip. The other glove reaches for the net.
- Palette entries live in [ProgressBook.cs](../Assets/Emberkeep/Runtime/ProgressBook.cs). The exporter marks the aviator cap, jacket, straps and cravat with dye code −1 so the alternate suits can replace them. Codes 5 and 6 dye the boots and sleeves. Keep the numbered object prefixes when editing the base outfit. The original scene model remains available through **Use Legacy Pip** on Lookout before Play.

### Rebuilding the base rig

With Blender 5.3 and the project open in Unity 6000.7, exit Play Mode. From the project root run

```sh
blender --background Tools/PipV2/PipV2.blend --python Tools/PipV2/export.py
unity command script run --file Tools/PipV2/Import.cs --entry PipImporter.Build
```

The first step writes intermediate files under `Temp/PipV2`. The second updates the [prefab](../Assets/Emberkeep/Resources/Emberkeep/PipV2.prefab), meshes, material and texture. Adjust joint placement in the importer if changing proportions. The import takes component transforms relative to each parent frame. It preserves the original Unity muzzle, shield and accessory sockets.

## Effects

[CannonFX.cs](../Assets/Emberkeep/Runtime/CannonFX.cs) emits five puffs at launch and four more over 0.35 seconds. Each follows the muzzle until release, then stays in its own lane as the cart rolls away. Lifetimes range from 1.62 to 2.23 seconds after release. The egg trail samples the last 0.18 seconds of the flight path. At impact, the remaining samples fade in place as the shell breaks.

For the [eight shooting styles](Wardrobe.md#shooting-effects), keep the `Style` and `powders` entries in wardrobe order. Tune the accent shape, colors, flash dimensions and smoke lift in `powders`. The `GunSmoke`, `Flash` and `EggWake` methods control each style’s motion. [BreathFX.cs](../Assets/Emberkeep/Runtime/BreathFX.cs) batches the smoke, sparks and curved strips into one Canvas mesh. The horizontal UV bands select a brush and the vertical bands identify the outfit for the smoke and flame. [Powder.hlsl](../Assets/Emberkeep/Resources/Emberkeep/Powder.hlsl) shades those brushes in the [breath shader](../Assets/Emberkeep/Resources/Emberkeep/Breath.shader).

[EggImpacts.cs](../Assets/Emberkeep/Runtime/EggImpacts.cs) stores the shot’s original outfit, the struck dragon and its head, jaw or torso marker. [SkinImpacts.cs](../Assets/Emberkeep/Runtime/SkinImpacts.cs) draws the themed burst for 0.36 seconds. The particles follow the first part of the recoil, then disperse independently within 0.74 seconds. The [impact comparison](Wardrobe.md#dragon-impacts) shows the palette and movement of each set. The effects reuse the same Canvas mesh and simulation clock as the egg trail.

[WardFX.cs](../Assets/Emberkeep/Runtime/WardFX.cs) projects the moving shield into the battle or preview camera. Tune `Raise` for the rim, `Clash` for the contact flash and fragments, and `ReturnTrail` for the two strands. Each reflected shot records its path at 10 ms intervals in a reusable buffer. The last 0.19 seconds fade in place, so the dragon’s movement cannot drag the entire trail. The [eight shield styles](Wardrobe.md#shields-and-reflections) share the cannon palettes.

[Lightning.cs](../Assets/Emberkeep/Runtime/Lightning.cs) moves the main channel and its branches continuously. [Filament.shader](../Assets/Emberkeep/Resources/Emberkeep/Filament.shader) shades the core, moving thread and halo per pixel. The keep and character shaders light their surfaces from the three strongest projected channels. Each channel uses a straight segment for the wider light spill. This approximation can light objects that overlap in screen space at different depths.

## Verification

The [Shop and shield checks](Wardrobe.md#v2-verification) used the Unity VFX, Game Shell, Visual Scorecard and UI Visual Design guides. The installed uGUI references covered Basic Layout, RectTransform, Button, Scroll Rect, Event System, Input Modules, Graphic Raycaster and TextMesh Pro.

The three tabs in [SkyShop.cs](../Assets/Emberkeep/Runtime/SkyShop.cs) use the existing uGUI Canvas. [SkyCards.cs](../Assets/Emberkeep/Runtime/SkyCards.cs) lays out the shared gallery and [SkyAtlas.cs](../Assets/Emberkeep/Runtime/SkyAtlas.cs) routes keyboard and controller input. [EmberGame.cs](../Assets/Emberkeep/Runtime/EmberGame.cs), [CollectionMenu.cs](../Assets/Emberkeep/Runtime/CollectionMenu.cs) and [OutfitPreview.cs](../Assets/Emberkeep/Runtime/OutfitPreview.cs) share one preview, confirmation and equip flow. No scene edits or new packages were needed.

The first review found stretched island art on tall Extras cards and small diamond prices. The next pass checked proportional crops, illustrated tabs and a larger diamond amount. The final layout centers each Shop grid and expands Keeper Pass when it is the only extra. See the [three Shop captures](Wardrobe.md) for the results.

### Samsung tablet and Shop

Compare the SM-X700 Study title screen [before the grading fix](PipV2/TabletBefore.jpg) and [after the HDR build](PipV2/TabletHDR.jpg). The corrected image retains shading in the gold type, the dragon’s wings and the snow on the wall. The Test Shop build uses the same [UniversalRP asset](../Assets/Settings/UniversalRP.asset), [Ember Light profile](../Assets/Emberkeep/Materials/Ember%20Light.asset) and [quality settings code](../Assets/Emberkeep/Runtime/DisplayOptions.cs) as the corrected Study build. The Editor check found HDR and post-processing enabled on the main camera and six overrides in the active global volume. See Unity’s [Add post-processing in URP](https://docs.unity3d.com/6000.7/Documentation/Manual/urp/add-post-processing.html) for the camera and volume setup.

[Emberkeep Test](../README.md#rebuild-and-test) uses `com.littlehavocgames.emberkeep.testshop`. The combined APK updated the previous Test installation on the SM-X700. Its installed SHA-256 matched the local file. The app launched to the first-run age choice. The Shop captures and input checks used Unity Play Mode. Study provided the tablet color comparisons.

The Test player compiles with `EMBERKEEP_CINDER_FIRST`, `EMBERKEEP_REMINDER_TEST` and `EMBERKEEP_TEST_SHOP`. It shares the Cinder opening with the closed build while keeping the Study recorder out of the player. Run `python3 Tools/check_test_ads.py --offline Builds/Android/Emberkeep-TestShop.apk` to repeat the 15 offline checks.

The automated Mac player passed both runs on 27 December 2026. At 1280 × 720 it finished with 83% accuracy and 12 reflections. At 2160 × 1080 it finished with 81% accuracy and 11 reflections. Both runs passed the navigation, combat, pause, victory, defeat and restart checks. The first captures showed an award obscuring daily progress. Awards now pause on upgrade and result panels. A second visual check confirmed the daily goal remained visible after an upgrade, a win and a defeat.

### Earlier asset checks

- Re-exporting the saved Blender file reproduced all seven mesh buffers and the texture data byte for byte.
- The Editor Play Mode combat suite passed on a fresh isolated profile. Rig checks cover four distinct wheel positions, mouth shape data, the fur and glove regions and restoring paint after a skin change. A separate check cycled all eight outfits and compared iris and tongue colors with the default.
- The latest ten-launch test at 0.48-second intervals peaked at 44 queued or active wisps. The single breath batch remained in use throughout. No wisps remained 2.83 seconds after the last interval. The split arc supplied two light channels and clearing the frame returned the count to zero. Comparing the same frame with light spill disabled confirmed illumination on the model and deck.
- The Editor rendered the arc on Low detail as well. The final shader checks reported no errors. Android player scripts compiled into 83 assemblies. That early asset pass covered script compilation only.

### Visual review

| Axis | Score | Evidence |
| --- | --- | --- |
| Palette discipline | 5/5 | Night Watch changes the fur and trim while keeping the original eyes and mouth. |
| Style uniformity | 4/5 | Rolled brass rims, tread plates and the studded seat share the mortar finish. |
| Lighting depth | 4/5 | Amber and violet light reach the deck and rider. The spill uses projected distances. |
| Silhouette | 4/5 | Ears, scarf and brush separate at battle scale. The far hand is easiest to see on the turntable. |
| UI intentionality | 4/5 | The warning markers and egg count remain readable during the flashes. |
| Feedback visibility | 4/5 | The short ignition gives way to a rising cloud, with a much lighter trail behind each shell. |

The Unity guides consulted were Character Motion, VFX, Visual Scorecard, and the CLI Play Mode verification loop. The installed Pipeline references covered connectivity, editor lifecycle and observability, scripts, build and compilation, waiting, runtime and capture. The reference review also covered [Input System actions](https://docs.unity3d.com/Packages/com.unity.inputsystem@6.7/manual/Actions.html) and [trigger colliders](https://docs.unity.com/en-us/engine/6000.7/manual/physics-section/physics-overview/collision-section/collider-interactions/create-trigger). The game retains its existing input, projection and hit tests.
