# Hens and lightning

[Watch 13 seconds of Unity gameplay with sound](Flock.mp4)

![A hen pecks and reacts to Pip, followed by Volta’s gold arc and Vesper’s violet strike](Flock.jpg)

| Time | What to watch |
| --- | --- |
| 0–5.8 s | A hen pecks twice, takes a few steps, turns and flaps when Pip rolls up. Listen for the cluck on approach and the flutter as the net lifts. |
| 5.8–9.5 s | Volta’s gold arc splits below the muzzle. A short discharge lights up the boards and leaves a live trap. |
| 9.5–13.3 s | Vesper sends a charge skyward. A white filament with a violet halo curls down to the warning ring. |

The first shot uses a temporary close-up with the HUD hidden. Both dragon shots use the gameplay camera. The video pairs Unity frames at 30 fps with the game's music and effect clips, using the recorded trigger times and gains. The capture used temporary progress.

## Tuning

- [Chicken.cs](../Assets/Emberkeep/Runtime/Chicken.cs) gives each bird its own sequence of looks, steps, pecks and wing stretches. Foot timing follows distance. A nearby bird holds its ground so Pip can catch it or lure a shot. [Siege.cs](../Assets/Emberkeep/Runtime/Siege.cs) uses the moving bird's position for the net and collateral damage. Roasted birds stay still.
- [Emberkeep.blend](../Tools/Emberkeep.blend) contains the hen generator in `Flock.py`. Run the embedded `Rebuild.py` and keep `Battlement_White hen.pose` beside the matching `.bin`. [DrakeMeshes.cs](../Tools/DrakeMeshes.cs) imports the weights into UV0. [HenMotion.hlsl](../Assets/Emberkeep/Resources/Emberkeep/HenMotion.hlsl) animates the neck, eyelids, wings, tail and feet on the same mesh across the different elemental finishes.
- [hen_voices.py](../Tools/hen_voices.py) generates three short sounds. [Soundtrack.cs](../Assets/Emberkeep/Runtime/Soundtrack.cs) spaces approach calls by at least 780 ms so a fast pass through the flock stays quiet.
- [Lightning.cs](../Assets/Emberkeep/Runtime/Lightning.cs) draws the core, halo and fine forks in one reusable Canvas mesh. [Fireworks.cs](../Assets/Emberkeep/Runtime/Fireworks.cs) controls the charge, tip glint and 0.36-second impact sparks. The glow follows the lane as the camera moves and causes no additional damage. Volta's existing trap remains active. The screenshot of [Zap VFX](https://assetstore.unity.com/packages/vfx/particles/spells/zap-vfx-303478) guided the lighting. The game uses its own geometry and requires no asset package.

## Play mode review

[Checks](../Assets/Emberkeep/Tests/Playtest.cs) covered all five rigs and eight encounters, including approach and manual pickup at simulated widths of 390 and 1600, refill after four roasts, shield returns, single-hit thunder damage and clearing the lightning mesh. The automated campaign reached victory with 89 hits and 11 dragons defeated. The Blender rebuild reproduced ten mesh files and both sets of animation weights. The review used the macOS Unity Editor. Device and Web builds remain untested.

| Visual check | Score out of 5 | Evidence |
| --- | --- | --- |
| Palette discipline | 5 | Both bolts share a bright core. The gold and violet edges identify the caster. |
| Style uniformity | 5 | Moving wing feathers retain the layered finish and the elemental surface of each hen. |
| Lighting depth | 4 | The breast and wing shade each other as the bird turns. Contact light is a screen effect. |
| Silhouette | 4 | The dipping head and raised wing stand out against the deck. The cart can briefly obscure a far wing. |
| UI intentionality | 5 | The charge sits below the health bar and the warning ring stays visible during the descent. |
| Feedback visibility | 4 | The hop and the cluck carry across the battlefield. Blinks and toe motion are clearest in close-up. |
