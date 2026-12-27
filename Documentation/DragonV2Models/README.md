# Emberkeep · Dragon V2 models

[Detailed Blender scene](../../Tools/DrakesV2.blend) · [Light Blender scene](../../Tools/DrakesV2-Light.blend) · [Attack pose](Attack.png) · [Mobile exports](../../Tools/DrakesV2-Mobile/Light/)

![Cinder and Glacia above Vesper and Volta, rendered in Blender](Lineup.png)

Open either scene in Blender 5.3. Material Preview shows the textured finish. Press F12 for the studio view. Solid mode shows the vertex paint alone.

## Play in Unity

Play Mode loads [Cinder V2](../../Assets/Emberkeep/Resources/Emberkeep/CinderV2.prefab), [Glacia V2](../../Assets/Emberkeep/Resources/Emberkeep/GlaciaV2.prefab), [Vesper V2](../../Assets/Emberkeep/Resources/Emberkeep/VesperV2.prefab) and [Volta V2](../../Assets/Emberkeep/Resources/Emberkeep/VoltaV2.prefab) from the Light exports. [Bramble V2](../BrambleV2/README.md) keeps its original Heartwood setup.

To compare a dragon with V1, stop Play Mode and open **SampleScene → World → Lookout**. Enable **Use Legacy** for that species before the next start. The original Cinder, Glacia and Vesper remain available for Edit Mode previews. The original Volta and Bramble are still in Resources. [Lookout](../../Assets/Emberkeep/Runtime/Lookout.cs) falls back to these originals if the corresponding V2 prefab is absent.

After updating the Light GLBs, run **Emberkeep → Models → Rebuild mobile dragons V2** in Edit Mode. The [Editor importer](../../Assets/Emberkeep/Editor/MobileDrakes.cs) expects the nine uncompressed meshes, named pivots and shared embedded PNG produced by the Blender script below. It updates the four V2 prefabs and their native Unity meshes in place. Keep manual V2 edits separately before rebuilding.

The [shared shader](../../Assets/Emberkeep/Materials/DrakeV2.shader) uses the atlas, vertex colors and the game's existing animation parameters. The [Drake component](../../Assets/Emberkeep/Runtime/Drake.cs) poses the joints, tracks the target and moves the breath marker between the jaws. Island colors, crests and guardian seals follow the encounter while the V2 wings and tails keep their species shapes.

### Verification

Unity 6000.7.1f1 passed the project's `EmberGame.CheckCombat` in Play Mode at a logical width of 1600. A [campaign simulation](UnityCampaign.csv) using temporary progress cleared 176 stages across 88 missions, including the nine escorts. This was one automated run with the project's pilot.

Additional checks covered all eight original encounters, both casters in pairs, projectile origins, focus, jaw opening, blinking, moving damage targets and the V1 switches. Each of the four Light rigs retained contact between its modeled parts across 32 sampled Unity poses, checked against the exported geometry before shader deformation. Rebuilding preserved the metadata for all 36 meshes, four prefabs, material and texture.

## Compare each dragon

| Dragon | Shape and surface | Approved study | Blender render | Close-up |
| --- | --- | --- | --- | --- |
| Cinder | Ridged ram horns, scarlet scales, orange wing tips and a basalt mace | [Study](../DragonV2DetailStudy/Cinder.png) | [Full](Cinder.png) | [Head](CinderPortrait.png) |
| Glacia | Forked ice antlers, white whiskers and overlapping ice-blue feathers | [Study](../DragonV2DetailStudy/Glacia.png) | [Full](Glacia.png) | [Head](GlaciaPortrait.png) |
| Vesper | Violet scales, curved fangs, magenta membranes and a hooked tail | [Study](../DragonV2DetailStudy/Vesper.png) | [Full](Vesper.png) | [Head](VesperPortrait.png) |
| Volta | Bright yellow crown, cobalt scales, lightning veins and twin barbed tails | [Study](../DragonV2DetailStudy/Volta.png) | [Full](Volta.png) | [Head](VoltaPortrait.png) |

The [reference studies](../DragonV2DetailStudy/Prompts.md) used [Bramble V2](../BrambleV2/BrambleV2.png) as the style guide. The raised scales, layered eyelids, nostril rims, fangs and wing ribs are geometry. A shared texture adds grain, iris fibers, feather barbs and membrane veins. The crevice shading is baked into vertex colors. In Unity the pupils track the target under fixed highlights and narrow as the attack charges.

The current V2 models have broader chests and slightly thicker forelimbs and tail bases. The [body script](../../Tools/DragonV2/bodies.py) increases the widest chest sections by 7.5% for Cinder, 11.5% for Glacia, 10% for Vesper and 10.5% for Volta. The joint positions, attack timing and hit volumes stay the same.

## Mobile geometry

Use the **Light** models as the starting point for gameplay. Use **Detailed** for large portraits or close views. Click a triangle count to open the individual GLB.

| Dragon | V1 triangles | Detailed triangles | Detailed GLB | Light triangles | Light GLB | Light reduction vs V1 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Cinder | 265,180 | [125,338](../../Tools/DrakesV2-Mobile/CinderV2.glb) | 5.25 MiB | [49,922](../../Tools/DrakesV2-Mobile/Light/CinderV2.glb) | 2.28 MiB | 81.2% |
| Glacia | 279,508 | [88,720](../../Tools/DrakesV2-Mobile/GlaciaV2.glb) | 4.15 MiB | [39,414](../../Tools/DrakesV2-Mobile/Light/GlaciaV2.glb) | 1.83 MiB | 85.9% |
| Vesper | 274,122 | [102,056](../../Tools/DrakesV2-Mobile/VesperV2.glb) | 4.57 MiB | [42,268](../../Tools/DrakesV2-Mobile/Light/VesperV2.glb) | 2.02 MiB | 84.6% |
| Volta | 160,816 | [84,560](../../Tools/DrakesV2-Mobile/VoltaV2.glb) | 4.02 MiB | [36,570](../../Tools/DrakesV2-Mobile/Light/VoltaV2.glb) | 1.77 MiB | 77.3% |

[Detailed counts](geometry.json) · [Light counts](Light/geometry.json) · [Light render](Light/Lineup.png) · [Reimported Light GLBs](Light/Imported.png) · [Reimported Detailed GLBs](Imported.png)

Both versions have nine rigid meshes and one opaque material per dragon. Each part uses 16-bit indices. The detailed scene uses a 1024 × 1024 packed texture. Light uses 512 × 512, fewer sections per scale, simpler horn rings and fewer subdivisions on the wings. Each GLB embeds its texture and multiplies it by vertex color. The Blender material adds bump shading that the GLBs omit. The GLB vertex count includes splits at hard edges.

The [original Blender file](../../Tools/Drakes.blend) and all V1 assets remain intact. The [earlier V2 models](../../Tools/DrakesV2-Distance/) and [first-pass renders](FirstPass/Lineup.png) are archived separately. Unity uses the Light geometry throughout gameplay with procedural animation. Device frame time, memory and draw calls still require profiling.

## Posing

Use the top-level empty to move a whole dragon. Front is Blender −Y. Rotate **Crown** around local Z, with zero aiming forward. Rotate **Teeth** around local X for a bite. Scale **Eyes** along local Z to blink. **Breath** follows the muzzle. **Scales** carries the torso, with **Spade**, **Wing Left**, **Wing Right**, **Talons Left** and **Talons Right** turning at their own pivots.

## Rebuilding and checking

Run these from the repository root with Blender 5.3 on the path. Back up any manual V2 edits before rebuilding. The model scripts use Blender's bundled Python libraries.

```sh
blender --background --factory-startup --python-exit-code 1 -P Tools/DragonV2/build.py
blender --background --factory-startup --python-exit-code 1 -P Tools/DragonV2/build.py -- --light

for scene in Tools/DrakesV2.blend Tools/DrakesV2-Light.blend
do
    blender --background --factory-startup --disable-autoexec "$scene" --python-exit-code 1 -P Tools/DragonV2/audit.py
    blender --background --factory-startup --disable-autoexec "$scene" --python-exit-code 1 -P Tools/DragonV2/mobile_preview.py
done
blender --background --factory-startup --disable-autoexec Tools/DrakesV2.blend --python-exit-code 1 -P Tools/DragonV2/pose.py
blender --background --factory-startup --disable-autoexec Tools/DrakesV2.blend --python-exit-code 1 -P Tools/DragonV2/portraits.py
```

The audit checks for disconnected surfaces in the presentation pose, then imports each GLB into an empty session to check triangle counts, bounds, hierarchy, vertex colors, UVs and packed images. The preview script renders the imported models under the same lights. The pose and portrait scripts only change objects in memory.

For a temporary build, append `-- --preview` to the first command. Add `--test` after `--preview` to export temporary files and render a forward-facing pose with open jaws.
