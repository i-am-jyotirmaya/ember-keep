# Deck, elemental effects and revives

This page records the original deck update. See [ads and repeat revives](AdsAndRevives.md) for the current prices and first-revive ad option.

[Play instructions](../README.md#diamonds-and-revives) · [Egg textures](ElementalEggs.png) · [Ice effect](Frost.png) · [Revive screen](Revive.png)

## Project changes

- `Siege.cs` keeps incoming shots tied to physical lanes. `Lookout.cs` moves the towers and pans the camera. `EmberGame.cs` translates deck input and saves the diamond balance with the other local preferences.
- `Diamonds.cs` defines the starting balance, price and hit reward. `Hud.cs`, `Inlay.cs` and the Guide prefab present the counter, four progress segments, next shell and revive choice. The existing keyboard, pointer and touch routes remain. A new Input System action binds R and gamepad north during defeat. The button also works by mouse or touch.
- `Glaze.shader` adds wood grain, weathering, and a pulsing treatment on character surfaces. `Elements.cs`, `Bastion.cs`, `Drake.cs` and `Fireworks.cs` handle effect timing, tint, shells and the diamond pickup animation. The existing URP pipeline and pooled uGUI effects remain in place.
- `Soundtrack.cs` plays five elemental sounds, a diamond chime and a recovery cue through the existing effects source and mute control. `Tools/score.py` regenerates the audio. `Tools/ElementArt.cs` bakes the texture assets.
- `Tests/Playtest.cs` checks the longer rail, attack projection, earnings, insufficient funds, retained progress and the revive limit.

## Play Mode checks

Unity 6000.7.1f1 ran `unity command script recompile --wait`, followed by `unity command editor.playmode start`, a frame advance check with `job wait`, and `script eval` against the combat tests. The automated player cleared all three duels at 16:9 and 390:844 with an isolated diamond balance. Raycasts reached Pause and Revive. The balance fell from 3 to 0 and a second revive was blocked. Retry reset health and score. All seven new clips loaded. Repeating the impact effect ten times reused the same pool. The ice pulse returned to zero. The final `unity command console status` showed no compilation failures, errors or warnings.

The visual review covered the standard camera, a character close-up, incoming attacks, the next-egg indicator, the defeat screen and narrow HUD. These are subjective scores out of five for this pass.

| Area | First pass | Final |
| --- | ---: | ---: |
| Palette | 4 | 4 |
| Consistent style | 4 | 4 |
| Lighting depth | 3 | 4 |
| Silhouette | 4 | 4 |
| HUD layout | 3 | 4 |
| Visible feedback | 4 | 4 |

The second pass reduced the peak overlay to preserve the face and cannon shading, spaced the three portrait badges, added a four-hit progress indicator and explained the diamond rule in How to Play. The existing landscape and portrait layouts remain. Testing used the Editor. Device performance and standalone players were outside this pass.

Play Mode started and ended stopped. Background running and auto tick returned to off. Quality remained at level 5. The open scene already had unsaved changes and was left unsaved. No package or project settings were changed.

## Workflow references

- Unity CLI and Pipeline guides including `integration-advanced.md`, `playmode-verification-loop.md`, `connectivity.md`, `scripts.md`, `build-and-compilation.md`, `assets-and-files.md`, `editor-lifecycle-and-observability.md`, `runtime.md`, `wait.md`, `prefabs.md` and `capture.md`.
- Game polish guidance in `craft-game-floors.md`, `vfx.md`, `game-audio.md`, `game-shell.md` and `visual-scorecard.md`. The existing art direction, audio sources, shader, camera and pooled effects were kept.
- Input System guidance in `Actions.md`, `about-project-wide-actions.md`, `on-screen-controls.md` and `handling-input-target-ambiguity.md`. Unity scripting references consulted for [safe areas](https://docs.unity3d.com/ja/current/ScriptReference/Screen-safeArea.html), [pooling](https://docs.unity3d.com/ja/current/ScriptReference/Pool.ObjectPool_1.html), [audio](https://docs.unity3d.com/ja/current/ScriptReference/Audio.AudioMixer.SetFloat.html) and [quality levels](https://docs.unity3d.com/ja/6000.0/ScriptReference/QualitySettings.GetQualityLevel.html).
