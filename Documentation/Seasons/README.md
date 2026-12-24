# Seasons at Emberkeep

[![Cinder fires over the jack-o’-lanterns](spells.jpg)](Halloween.mp4)

[Watch the Halloween gameplay clip](Halloween.mp4) · [Pip’s net scoop](nightnet.jpg) · [Glacia over the moonlit valley](midnight.jpg) · [The final fight](finalnight.jpg)

| Occasion | Local dates, inclusive | In the arena |
| --- | --- | --- |
| [Halloween](halloween.jpg) | October 20–31 | Bats cross a harvest moon. Carved lanterns light the stonework and timber. Pip, the hens and dragons all wear pointed plum hats with gold buckles. |
| [Christmas](yule.jpg) | December 20 – January 2 | Falling snow, drifts, icicles and scuffed planks. The whole cast wears Santa caps. |
| [Spring](wreaths.jpg) | March 20 – April 12 | Petals blow over the flowering walls, towers and deck. The cast wears flower crowns. |

| [Halloween](witches.jpg) | [Christmas](yule.jpg) | [Spring](wreaths.jpg) | [No event](unadorned.jpg) |
| --- | --- | --- | --- |
| ![Matching witch hats](witches.jpg) | ![Fleece cuffs and pompoms](yule.jpg) | ![Flowers on the wall and cast](wreaths.jpg) | ![Ordinary arena](unadorned.jpg) |

## Run an event

1. In Unity, enter Play Mode and open **Emberkeep → Seasons**. Choose **Halloween**, **Christmas**, **Spring** or **No event** for a temporary preview. Choose **Follow calendar** to return to the scheduled theme. Stopping Play Mode clears the preview.
2. For the next build, choose **Emberkeep → Seasons → Edit calendar**. The [calendar asset](../../Assets/Emberkeep/Resources/Emberkeep/FestivalCalendar.asset) ships with the game. Keep **Mode** on **Automatic** to use the list. Choose a specific theme to run it all year, or **Off** to disable seasonal effects.
3. In **Events**, choose a theme and enter both dates as month and day. Both endpoints count. Windows repeat every year and can wrap across New Year. The first matching row wins. To skip one day, put an **Off** row with identical start and end dates above the longer event.

The game checks the player's local date at startup and every 30 seconds of running time. It works offline. Editing the asset requires a new build to reach installed players. Scheduling a second run of an existing theme only needs another row. A new visual theme also needs artwork and code.

Seasonal headgear temporarily replaces Pip’s skin headpiece. The equipped skin, collection preview, elemental plumage and egg types are preserved. Live birds keep their hats when they flap, peck or get scooped up. Roasts have no hats. The baskets and warning icons move up to clear taller hats. The hats, bats and pumpkins have no hitboxes.

### Santa cap fittings

| Cinder | Glacia | Vesper | Bramble | Volta |
| --- | --- | --- | --- | --- |
| ![Cinder](crown0.jpg) | ![Glacia](crown1.jpg) | ![Vesper](crown2.jpg) | ![Bramble](crown3.jpg) | ![Volta](crown4.jpg) |

## Camera comparison

| Original | Moving the whole camera back | Selected framing |
| --- | --- | --- |
| [![Original sixth fight](old6.jpg)](old6.jpg) | [![Test with the bottom of the platform exposed](dolly.jpg)](dolly.jpg) | [![Final sixth fight](normal6.jpg)](normal6.jpg) |

Moving the camera back exposed the lower edge of the platform and put the ammo badge over Pip's crown. The selected view moves only the dragons farther from the lens. Projection size is 6% smaller in solo fights and 7% smaller relative to the previous paired fights. Paired dragons also have slightly less travel at the outside edges. Pip, the towers, touch controls and aiming plane stay in place. See [fight seven](normal7.jpg) and [fight eight](normal8.jpg).

## Hit area

The animated head, jaw and torso keep their species-specific shapes. [TargetVolume](../../Assets/Emberkeep/Runtime/TargetVolume.cs) increases their local radii by 16% to compensate for the smaller models and give grazing shots a little more room. [Drake](../../Assets/Emberkeep/Runtime/Drake.cs) uses these same radii for Scene view outlines. Wings, tails, horns and clothing add no targets. Eggs still resolve at the chosen point when they arrive.

The table measures the combined target as seen through the actual game camera. Each row averages six poses in a seeded fight (seed 42) at 16∶9. Samples use camera rays at four-unit intervals on the 1600 × 900 reference plane. Values are approximate square units. The percentage measures the difference in hittable area, not a player's accuracy.

| Fight | Dragon | Previous | New | Change |
| --- | --- | ---: | ---: | ---: |
| 1 | Cinder | 28261 | 31005 | +9.7% |
| 2 | Glacia | 20562 | 22405 | +9.0% |
| 3 | Vesper | 13877 | 15224 | +9.7% |
| 4 | Bramble | 33445 | 36741 | +9.9% |
| 5 | Volta | 16578 | 18592 | +12.1% |
| 6 | Cinder | 18621 | 20034 | +7.6% |
| 6 | Glacia | 14133 | 15138 | +7.1% |
| 7 | Bramble | 21754 | 23472 | +7.9% |
| 7 | Volta | 11248 | 12360 | +9.9% |
| 8 | Vesper | 9098 | 9760 | +7.3% |
| 8 | Glacia | 14133 | 15136 | +7.1% |

## Validation

The Halloween pass used both Medium and Ultra in the Unity Game view. At each setting, a paired battle showed seven hats (two dragons, four live hens and Pip) in each event and zero after switching events off. The scripted player completed all eight Halloween fights. The silent 10.2-second clip shows two separate gameplay captures at 30 frames per second. On the first visual pass the counter obscured Pip’s hat and light ended abruptly between lanterns. After adjusting the indicator heights and blending neighbouring lights, interface and lighting each improved from 3/5 to 4/5. Palette, style, silhouette and feedback remained at 4/5.

Unity 6000.7.1f1, landscape Game view, 1920 × 1080. [Playtest.cs](../../Assets/Emberkeep/Tests/Playtest.cs) checks grazing hits, jaw movement, misses, combat, pickups, training, saves and calendar boundaries. The scripted player uses temporary progress. The snow and petal layer ignores touch input and switches off outside those events.

The visual check used the existing gold and navy HUD, painted skies, bright character silhouettes and shaded 3D models. The first pass needed more visible flowers and snow that showed wear on the timber. The second pass also reduced the size change in paired fights to preserve the extra target area.

| Visual check, out of 5 | First pass | Final | Observation |
| --- | ---: | ---: | --- |
| Palette | 4 | 4 | White cuffs, red velvet and gold trim remain distinct against cold skies. |
| Style | 3 | 4 | Larger flower clusters and sculpted drifts follow the masonry. |
| Lighting | 3 | 4 | Plank seams and blue contact shading show through the snow. |
| Silhouette | 4 | 4 | Caps sit above the eyes and move with each head. |
| Interface | 3 | 4 | The chosen view keeps the ammo badge clear of Pip at centre. |
| Feedback | 4 | 4 | Landing rings and the red warning remain visible through the weather. |

Medium quality retained the seasonal meshes, weather and shadows in the Unity Editor. The original Ultra quality, Play Mode, background and tick settings were restored. Physical-device frame rate and touch play remain untested. This change adds no new gameplay inputs, packages, telemetry or save fields.

The [Android test APK](../../Builds/Android/Emberkeep-Halloween.apk) uses **Automatic** scheduling and built successfully at 120,032,276 bytes with zero errors. Unity reported 370 package warnings, three TextMesh Pro compilation warnings and one warning about missing debug symbols for crash diagnostics. Preflight verified landscape orientation, ARM64, ZIP alignment and 16 KB compatibility of the seven native libraries. The APK uses the Android debug certificate. Play distribution requires a release-signed App Bundle.

## Implementation references

[NightFlight](../../Assets/Emberkeep/Runtime/NightFlight.cs) animates eleven bats in a single mesh attached to the distant sky. [FestivalWardrobe](../../Assets/Emberkeep/Runtime/FestivalWardrobe.cs) fits the [witch hats and wreaths](../../Assets/Emberkeep/Runtime/FestivalHats.cs) and Santa caps. The dragon joints and existing Pip and hen vertex animations drive the headgear. [FestivalPreview](../../Assets/Emberkeep/Editor/FestivalPreview.cs) defines the Unity menu.

[Encounter](../../Assets/Emberkeep/Runtime/Encounter.cs) controls flight projection. [Lookout](../../Assets/Emberkeep/Runtime/Lookout.cs) keeps the game's custom camera and applies the [calendar](../../Assets/Emberkeep/Runtime/FestivalCalendar.cs) to the [wall and deck](../../Assets/Emberkeep/Runtime/SeasonalDeck.cs), [caps](../../Assets/Emberkeep/Runtime/SolsticeHat.cs) and [weather](../../Assets/Emberkeep/Runtime/FestivalWeather.cs). [Glaze](../../Assets/Emberkeep/Resources/Emberkeep/Glaze.shader) shades the surfaces and [Panorama](../../Assets/Emberkeep/Resources/Emberkeep/Panorama.shader) adjusts the sky.

Unity references for projection and shading include [WorldToViewportPoint](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Camera.WorldToViewportPoint.html), [ViewportPointToRay](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Camera.ViewportPointToRay.html) and [MaterialPropertyBlock](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/MaterialPropertyBlock.html). The effects and preview review also covered [ObjectPool](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Pool.ObjectPool_1.html), [ParticleSystemRenderer](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/ParticleSystemRenderer.html), [runInBackground](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Application-runInBackground.html) and [SetQualityLevel](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/QualitySettings.SetQualityLevel.html).

Local Unity guidance covered camera framing, effects and visual checks (`camera-rigs.md`, `vfx.md`, `visual-scorecard.md`), CLI testing (`playmode-verification-loop.md`, `integration-advanced.md`) and Pipeline commands (`connectivity.md`, `scripts.md`, `capture.md`, `editor-lifecycle-and-observability.md`, `build-and-compilation.md`, `wait.md`, `runtime.md`).
