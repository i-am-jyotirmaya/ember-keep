# Egg splat button cue

The shared `Cue.Click` in [Audio.prefab](../../Assets/Emberkeep/Prefabs/World/Audio.prefab) uses [Click.wav](../../Assets/Emberkeep/Resources/Emberkeep/Audio/Click.wav). Keep the existing Unity GUID. [EggButton.mp3](EggButton.mp3) is a listening copy outside the build. [Tools/score.py](../../Tools/score.py) leaves the WAV untouched.

The old cue played one pitched note. The replacement uses 79–299 ms of a Sound-generated egg splat, downmixed to mono and high-pass filtered at 110 Hz. A quieter layer of the first 220 ms of the existing combat splat adds weight. The mix fades in over 5 ms and fades out over the final 61 ms. The combat asset, playback gain and mute controls are unchanged.

## Verification

Unity 6000.7.1f1 imported 7,040 mono samples at 32 kHz. In a batch Play Mode session, `job wait` confirmed advancing frames. The opening privacy panel blocked normal menu input, so the test temporarily detached the ad session in memory during the How to Play callback and restored it immediately. No privacy choice was made. The Guide opened, the effects source played and then stopped. A separate `script eval` check measured nonzero output for the click and no playback while muted. `console status` reported zero errors and warnings. Play Mode and auto tick were stopped and the test editor closed. Device audio remains untested.

The audio-only check followed Unity's `game-audio.md` and the single-floor scope of `visual-scorecard.md`. CLI references were `integration-advanced.md` and `playmode-verification-loop.md`. Pipeline references were `connectivity.md`, `editor-lifecycle-and-observability.md`, `scripts.md`, `wait.md` and `runtime.md`. Unity's [Audio Mixer window](https://docs.unity3d.com/6000.7/Documentation/Manual/AudioMixer.html) and [SetFloat](https://docs.unity3d.com/6000.7/Documentation/ScriptReference/Audio.AudioMixer.SetFloat.html) references were checked. This change keeps the game's existing Soundtrack routing.
