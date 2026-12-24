# Pip and the dragons

[Watch the 16-second gameplay preview with sound](Acting.mp4)

![Pip at rest, recoiling from a fireball and lifting the net](Acting.jpg)

The preview uses Unity Game view frames at 30 fps. The close-ups use a temporary camera crop. The soundtrack pairs the game music with the actual effect clips at the times and gains logged during the take. The normal game keeps its usual camera and HUD.

| Time | What to look and listen for |
| --- | --- |
| 0–4 s | Pip glances around and blinks, then leans into the cart’s movement. His scarf ripples out from the knot. |
| 4–7 s | Cinder lowers his head toward Pip. A short yelp accompanies the hit. Pip squeezes his eyes shut and flattens his ears. |
| 7–10 s | Cinder roars as the eggs connect. Pip lets go of the lever, looks down and lifts the net with his paw. |
| 10–16 s | Vesper and Glacia take turns tracking Pip. Watch the individual heads during their windups and listen for the reflected attack. |

## Adjusting the performance

- [PipActing.cs](../Assets/Emberkeep/Runtime/PipActing.cs) chooses the focus point and drives the eyes, head, ears, jaw, elbows, brush and scarf. Holding the pointer still for about a second lets Pip check the sky again. His aim stays where the player left it. Body motion uses simulation time and stops on pause.
- [Emberkeep.blend](../Tools/Emberkeep.blend) includes the **Close mouth** shape key and **FacePart** vertex attribute on **Pip - Pip**. For a reproducible rebuild, edit the embedded `Fox.py` and run `Rebuild.py`. Keep `Pip_Pip.pose` beside `Pip_Pip.bin` in the generated folder. [DrakeMeshes.cs](../Tools/DrakeMeshes.cs) imports the region ID and shape delta together in UV0. The Blender rebuild reproduced all ten mesh binaries and the pose data byte for byte.
- [PipMotion.hlsl](../Assets/Emberkeep/Resources/Emberkeep/PipMotion.hlsl) handles the facial shapes and headgear. The [Glaze shader](../Assets/Emberkeep/Resources/Emberkeep/Glaze.shader) offsets the two scarf hems separately and adjusts their normals with the folds. The existing URP materials and post-processing remain in use.
- [Drake.cs](../Assets/Emberkeep/Runtime/Drake.cs) steers each neck in the banking body’s local frame. [Lookout.cs](../Assets/Emberkeep/Runtime/Lookout.cs) projects the animated muzzle and hit locations after the turn. Tracking spans a volley and relaxes over 0.4 seconds.
- [Soundtrack.cs](../Assets/Emberkeep/Runtime/Soundtrack.cs) alternates two calls per character with a 220 ms interval per voice. Direct hits and reflected hits trigger calls. Guards, immunity and subsequent burn ticks stay quiet. Run [hurt_voices.py](../Tools/hurt_voices.py) to rebuild the WAVs.

## Play mode review

[Combat checks](../Assets/Emberkeep/Tests/Playtest.cs) passed for all five dragon rigs and eight encounters. A separate automated campaign run finished level eight with 96 hits and 11 dragons defeated. The test run used temporary progress. A normal launch confirmed the equipped Frostfall set and the locked Sovereign preview. The review used the macOS Unity Editor at 2560 × 1440. Mobile and browser builds remain untested for this pass.

| Visual check | Score out of 5 | Evidence |
| --- | --- | --- |
| Palette discipline | 5 | The scarf retains its trim across costume colors. Fire tints the carriage more strongly than the face. |
| Style uniformity | 5 | The eyebrows, whiskers and lips use the same painted surfaces as the cheeks and cap. |
| Lighting depth | 4 | Moving highlights describe the folds. The elemental glow briefly flattens the coat on impact. |
| Silhouette | 4 | Both scarf tips and ear poses read against the stone. The raised mortar can overlap the muzzle in profile. |
| UI intentionality | 5 | The regular battle view retains the reticle, warning markers and health bars without new controls. |
| Feedback visibility | 4 | Ear position, recoil and calls carry across the full battlefield. Small eye movements are clearest in the wardrobe. |
