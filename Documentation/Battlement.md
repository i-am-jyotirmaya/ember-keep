# Battlement rendering and battle reports

Emberkeep uses articulated 3D models, a painted background and a landscape uGUI overlay. The world camera uses URP’s 2D Renderer. Changes to world resolution leave the HUD and hit tests in their original coordinates.

[Settings](Battlement/finalsettings.jpg) · [Aiming on High](Battlement/High.jpg) · [Battle report](Battlement/real.jpg) · [Previously earned star](Battlement/carried.jpg) · [Escort](Battlement/escort.jpg)

## Quality settings

| Tier | Render scale | MSAA | Lighting and surface detail |
| --- | --- | --- | --- |
| Low | 72% | Off | Painted materials, baked shadows, contact shadows and wear. No HDR or camera post-processing. |
| Balanced | 88% | 2× | Adds mipmapped relief, sky probes, atmospheric haze, ACES, vignette and quarter-resolution bloom with three iterations. |
| High | 100% | 4× | Adds a filtered sky reflection, local contrast on island art, a 32³ color lookup table, slight chromatic aberration and up to five bloom iterations. |

The first run records a recommendation in `emberkeep.hardware.v1`. The heuristic in `Runtime/DisplayOptions.cs` considers system memory, CPU cores and graphics shader level. It also uses display pixel count on phones and reported graphics memory on desktop. The device keeps its manual override in `emberkeep.graphics` and vibration preference in `emberkeep.haptics`. Auto returns to the recorded recommendation. These settings are separate from campaign and shop data.

The sky is a single distant billboard at depth 80. The camera stops at 90. Only the active painting and combatants are visible. Mip filtering reduces small-scale detail with distance. Spatial AA keeps the articulated, shader-deformed wings clear without requiring per-vertex motion vectors. The project has no Unity Terrain object. The cliffs belong to the background art.

## Rebuild the maps

With `Assets/Scenes/SampleScene.unity` open in Edit Mode, choose **Emberkeep → Bake battlement lighting and relief**. The editor tool reads the original six sky textures and the wall and deck meshes. It generates four textures. Re-run it after changing the geometry, panorama layout or color treatment. The bake assumes the current local mesh bounds and sky sheet order.

| Asset | Contents |
| --- | --- |
| `KeepShadows.png` | Directional visibility and ambient occlusion projected from wall and deck triangles. The other two channels hold grime and wheel tracks. |
| `KeepRelief.png` | Shared stone and plank trims with normal slopes, height, chipped stone and split wood. |
| `KeepProbes.png` | A 5 × 3 grid of diffuse light samples and a 64 × 32 reflection map per sky. Each sample integrates the nearby painting in linear color. |
| `KeepGrade.png` | Cool shadows and warm highlights for the Ember Light volume. |

The first three files live under `Assets/Emberkeep/Resources/Emberkeep`. Their alpha channels contain data. Keep them out of the transparent-art preprocessing rules. The LUT lives beside the volume in `Assets/Emberkeep/Materials`. The shaders combine these maps with the moving cart and hen shadows, seasonal snow and lantern pools. These are custom baked lighting and decal techniques. They use the existing meshes and materials without extra decal draws, realtime shadow cameras or reflection captures.

The deck and four hens share their source vertex buffers with lower-detail index ranges. After replacing either source mesh, use **Emberkeep → Bake battlement mesh LODs**. The tool skips assets that already contain LODs. Keep the walls and towers at full detail. Simplifying them removed the pennants and windows in the first test.

## Verification in Unity 6000.7.1f1

The captures below use the same frozen Cinder battle and touch HUD in a 2560 × 1440 Editor Game view. Counts are from UnityStats. The shots include the UI and post-processing.

| View | Triangles | Draw calls |
| --- | ---: | ---: |
| [High](Battlement/High.jpg) | 490,911 | 75 |
| [Balanced](Battlement/Balanced.jpg) | 406,963 | 69 |
| [Low](Battlement/Low.jpg) | 355,701 | 61 |

The Editor Play Mode checks `EmberGame.CheckCombat`, `CheckNavigation` and `CheckBattleReport` passed. Run the report check only on a fresh isolated debug profile. The navigation check starts at the title with normal input actions enabled. A virtual mouse and keyboard confirmed right-click cancellation, movement suppression on release and normal shield activation outside aim. Applying a settings change persisted both selections. Back discarded pending changes.

The combat pilot finished one chapter at 56% accuracy, replayed it at 100%, then repeated the 56% victory. The last report showed two goals achieved this time and all three saved. Continue restored the original campaign round and pending upgrade. Additional checks covered an intermediate chapter stage, an escort with three rescues and three interrupts, and a Night Watch wave. Android player script compilation produced 83 assemblies. This pass did not package or install an APK.

The scoped visual review used a five-point scale. Lighting depth improved from 3 to 4 with shadowing and relief. Style consistency on reduced detail improved from 2 to 4 after retaining the original banners and windows. Palette, silhouettes, HUD alignment and feedback were rated 4 throughout the final scene checks. These are visual judgments, separate from the geometry counts.

## Checks on a phone

1. Start with a new install or a new test profile. Inspect the recommendation in **Menu → Settings**. Change quality, tap **Apply**, restart and confirm the choice. Reopen Settings, select another tier and verify that **Back** discards the change.
2. Try both pad layouts. Hold a target and press a movement arrow with a second finger. Check that the cart stays still. Release to fire, then repeat and tap **Cancel** instead. Check the egg count and shield cooldown.
3. Compare a direct hit, burn tick, successful reflect and fully absorbed armor hit. Only lost health should trigger damage feedback. Repeat with haptics off.
4. Win with a missed star. Replay and earn it while missing a previously saved goal. Check the per-battle labels, saved total and original forge choice. Check an escort, an intermediate stage and a Night Watch wave separately.
5. For performance comparisons, use the same paired fight and weather on each tier. Measure frame times, device temperature and battery use over sustained play. Editor timings do not predict heat on a phone.

## Implementation references

The Unity guides used for this pass were scene lighting, game feel, game shell, visual scorecard, uGUI, UI visual design, URP effect reference and code templates, and the CLI Play Mode verification loop. The local Pipeline references covered connectivity, editor lifecycle and observability, scripts, build and compilation, waiting, runtime and capture. The installed UI and Input System references covered canvas scaling, multi-resolution layout, RectTransform, EventSystem, input modules, Graphic Raycaster, TextMesh Pro, actions, on-screen controls and input target ambiguity.

The relevant Unity manual pages cover [post-processing setup](https://docs.unity3d.com/6000.7/Documentation/Manual/urp/add-post-processing.html), [Volumes](https://docs.unity3d.com/6000.7/Documentation/Manual/urp/Volumes.html), [Volume Profiles](https://docs.unity3d.com/6000.7/Documentation/Manual/urp/Volume-Profile.html), [anti-aliasing](https://docs.unity3d.com/6000.7/Documentation/Manual/urp/anti-aliasing.html) and [mesh LOD selection bias](https://docs.unity.com/en-us/engine/6000.7/script-reference/unityengine/renderer/meshlodselectionbias).
