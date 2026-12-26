# Organic marketing readiness

**Checkpoint 4 · suitable for closed testing.** Play Console identifies the app as **Ember Keep: Shattered Sky**. Lead with [Marigold in danger](evidence/checkpoint-4/shield5.jpg), a reflected shot and an egg hit. Cut to [Earlier that day](evidence/checkpoint-4/story5.jpg) only after the payoff. Label the opening as guided. Record a second take of a live save in the [scored duel](evidence/checkpoint-4/duel5.jpg) for an honest comparison. The captured seasonal outfits depend on the date. The emulator's slow pacing makes these QA frames unsuitable as finished gameplay video.

**K1 · P2 · S / low risk.** The older practice and Cinder screenshots below still show different controls or HUD. Recapture the seven views from the same approved build on a phone, including the actual current ammo and objective panel. Play estimated a 219 MB initial download, so test whether the first two frames communicate enough value before asking for an install. Ask first-time players what they expect to do after seeing those frames at store size. No listing creatives were changed. Discovery and conversion remain unmeasured.

**K3 · P2 · S / low risk.** Inspection of build 5's packaged MDPI resources confirmed that the adaptive foreground shows the red dragon on a navy background, the monochrome layer shows a shield and the legacy fallback still shows the Unity mark. Actual launcher selection varies. Before public release, align the fallback with the existing dragon and check the round, themed and task-switcher icons on actual devices. Keep the adaptive design stable during the opening comparison.

The [new Android frames](evidence/checkpoint-2/README.md) demonstrate the Cinder rescue. Label it as guided gameplay when showing the frozen fireball. The moving live cue is a separate capture. No promotional video or listing was published.

**K1 — promise an egg cannon and a last-second rescue.** A dragon over a castle could advertise many genres. An egg breaks on a moving jaw and a hen survives its own fireball. That sequence signals the actual game.

## Discoverability review

| Asset | Evidence | Proposed decision |
|---|---|---|
| Name | [Website](../../Website/index.html) uses **Ember Keep: Shattered Sky**, the [store draft](../../Documentation/GooglePlay.md#listing-draft) uses **Emberkeep**, the [title screen](evidence/title.jpg) says **Ember Keep**. Search surfaced unrelated [tower defense](https://555xx-gaming.itch.io/emberkeep-tower-defense) and [platformer](https://world.truemarch.com/docs/games/emberkeep) titles. | Use the existing full subtitle consistently in external drafts. Keep package IDs unchanged. Check unaided search and spelling with testers. Search overlap is a discoverability signal only. No trademark assessment or live listing inspection. |
| Icon | [Project art](../../Assets/Emberkeep/Icon.png) shows a smiling dragon. [Store icon](../../Documentation/PlayStore/Emberkeep-Icon-512.png) shows a dramatic fox, dragon and cannon. | At real launcher size test the existing image against a tighter Pip and brass muzzle crop. Ask which image players recognize after playing. Verify adaptive masking on-device. |
| Feature graphic | [Current graphic](../../Documentation/PlayStore/Emberkeep-Feature-1024x500.png) conveys intense rivalry, with little suggestion of hens or humor. | Keep the duel silhouette. Let the first screenshot establish the playful mechanic. |
| Screenshots | The [practice image](../../Documentation/PlayStore/02-Practice.jpg) teaches a tap at the chest. [Today's practice](evidence/catch.jpg) teaches drag and release. [Cinder](../../Documentation/PlayStore/01-Cinder.jpg) has a different ammo readout and no current star panel. | Recapture from the reviewed release candidate. Order by return, live catch, moving bells, linked pair, forge choice, escort and the atlas. Check the website gallery at the same time. |
| Copy | The draft sells eight battles. That describes the first book. The current working game has nine books, 88 missions and Night Watch. | Proposed short copy — “Catch hens, fire eggs and turn dragon fire back to save your floating keep.” Describe the broader campaign only after confirming the candidate contains it. |

## Ten real gameplay briefs

All are capture plans for existing rules. Use the original game mix or silence, preserve readable cause and effect, and review vertical crops on a phone. Keep the full rail in a landscape inset when the outcome depends on opposite sides. Do not fake an interaction.

| # | Opening and payoff | Where to capture |
|---|---|---|
| 1 | “Wrong chicken.” Stand beside a hen, intercept the incoming fire and show the bird still walking. | Cinder, 6–9 s |
| 2 | “One shot short.” Exhaust the basket, net a live hen and land the next egg. | Early duel, 8–12 s |
| 3 | “You missed. Or did you?” Show an egg landing behind the moving jaw, then aim ahead and splat. | Glacia, 6–9 s |
| 4 | “Lunch or ammunition?” Dodge late, let a hen roast, then collect the half-heart with health missing. | Cinder, 6–10 s |
| 5 | “Stop the clock.” Show swinging gold bells, return a shot, finish a note during the freeze. | Mission 3, 5–8 s |
| 6 | “Catch to counter.” Show shield cooldown, net a hen, then return the next attack. | Bramble Rally, 6–10 s |
| 7 | “Hit the other one.” A plain egg bounces off the barrier, return a shot and hit the exposed partner. | Mission 7, 8–12 s |
| 8 | “One hen left to save.” Intercept a marked attack and show the rescued count. | Optional escort, 7–12 s |
| 9 | “One twin down.” Free one, show the fresh shield and use it against the survivor. | Eclipse Twins, 6–10 s |
| 10 | “Five voices.” Show four notes already lit, land the missing element and capture Full Chorus. | Eclipse Guardian, 7–12 s |

Clips 1, 4 and 6 depend on positioning. Clip 10 is a difficult setup, not a random drop. No evidence of share rates, viral potential or a player transformation. Existing seasonal costumes are alternate visuals, not extra powers.

**K2 — capture workflow.** `Editor/StagePreview.cs` offers limited preview states, `FestivalPreview` handles seasons, `CampaignSweep` seeds simulation and `Debug.isDebugBuild` gates the combat skip. None is a complete replay director. If repeated QA footage warrants it, use an editor-only launcher with a nonpersistent profile, mission, stage and seed. Disable mock commerce and reminders. Allow a toggle for ancillary HUD only. Preserve the danger lanes, relevant health and timing cues. Record native 16:9 at stable pacing and normal speed. Projection controls hit detection, so avoid moving a gameplay camera for dramatic effect. Verify no capture UI or cheat path is active in the release player.

The ten concepts remain briefs. No promotional material, social posts or paid campaigns were released. The approved closed Alpha submission and privacy notice are recorded in [launch readiness](launch-readiness.md).
