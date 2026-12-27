# Ember Keep campaign playtest

## Results

Eight automated Unity Play Mode runs each completed 167 campaign stages and nine optional escorts. There were **1,408 wins, 7 defeats and no timeouts**. Every defeat cleared on a later attempt. The pilot also finished Book I as a continuous run with each of the two upgrade paths. These are simulation results. They measure a player that knows the mechanics and do not predict a new player's win rate.

Mean combat times in seconds exclude the entrance, falling animation, story and menu time. The chapter stage average includes the boss and excludes escorts. The last column counts defeats across all eight runs.

| Book | Stages | Stage average | Boss | Bells | Shared shields | Escort | Defeats |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | 8 | 19.0 | 38.6 | 3.5 | 27.2 | 12.0 | 1 |
| 2 | 12 | 20.3 | 27.2 | 3.4 | 20.9 | 12.4 | 1 |
| 3 | 21 | 20.0 | 26.1 | 4.2 | 19.2 | 12.6 | 2 |
| 4 | 21 | 18.5 | 33.2 | 4.1 | 17.7 | 19.9 | 3 |
| 5 | 21 | 21.1 | 37.1 | 4.0 | 26.3 | 21.0 | 0 |
| 6 | 21 | 19.3 | 39.3 | 5.0 | 16.2 | 20.2 | 0 |
| 7 | 21 | 20.3 | 18.1 | 5.2 | 15.5 | 27.8 | 0 |
| 8 | 21 | 24.6 | 43.5 | 4.7 | 30.5 | 28.6 | 0 |
| 9 | 21 | 24.8 | 29.6 | 6.5 | 32.2 | 28.5 | 0 |

## Changes and tradeoffs

- **Volta and shared shields.** Volta holds each perch long enough for a shot to arrive. His first fight drops from 80 health to 60. The first linked pair drops from 56 each to 40 each and a reflection restores up to two eggs. In the four baseline runs, mission 7 averaged 51.9 seconds with 21.6 seconds empty. The eight final runs averaged 27.2 seconds with 2.0 seconds empty.
- **Bells.** Previously a quick player could finish before the first incoming shot. A closing ring now signals the next note. A reflection cancels the wait and freezes the targets. The sequence grows from three to six notes. The pilot averaged 4.5 seconds, up from 2.2. These stages remain short accuracy breaks.
- **Escorts.** Each hen faces one, two, then three attacks as the books progress in groups of three. The last warning narrows to 1.59 seconds. A hen sprints to safety once its lane is clear, cutting out idle time.
- **Hazards.** Secondary rocks and arcs still hit their marked lanes but no longer duplicate ground waves or lingering traps. Independent root quakes wait for the preceding split. The first Surge stage has a gentler volley rate. The first book's twins have 56 health each and freeing one restores up to three eggs along with the shield reset.
- **Watch in human play.** The Root Keeper caused three retries. The pilot handled the later books reliably with earned gear and frequent reflections. Book VII's boss is especially quick if the player knows how to reveal it. Test that fight with less experienced players before increasing its health. The longer linked battles in Books VIII and IX still require deliberate ammo management.

## Method

[CampaignSweep.cs](../Assets/Emberkeep/Tests/CampaignSweep.cs) is editor-only. It runs the map campaign in order using the real camera, dragon rigs, projection, collision, pickups, damage and reward code with an isolated profile. The pilot aims from observed movement. It uses 100 or 160 ms between decisions and up to 15 or 38 units of aim error per axis at a 900-unit reference height. Combat advances in 10 ms steps. It spends earned resources on available gear, uses no revives or purchases and retries up to three times. A timeout is 120 seconds. Initial diagnostic sweeps continued beyond failed gates, so later baseline times can reflect underleveled gear. Final sweeps stop at a blocked chapter.

Local run logs are [tablet](../Builds/Android/CampaignReview/campaign43.csv) and [widescreen](../Builds/Android/CampaignReview/campaign169.csv). Stage 0 denotes an optional escort. The baseline files are [tablet](../Builds/Android/CampaignReview/tablet-base.csv) and [widescreen](../Builds/Android/CampaignReview/baseline.csv).

## Text and startup

Lilita and Lato now each contain 106 baked characters in one 1024 × 1024 static atlas at a sampling size of 90, padding 9 and scale 1. The old dynamic assets stored 15 and zero characters respectively and regenerated letters during play. The new atlases cover printable ASCII and the game's additional punctuation. Add any new characters to the fonts when localizing. Existing TMP fallback settings remain unchanged.

A Unity scan of 9,080 label instances across stage cards, escorts and 140 story pages found no missing-character markers, wrong font textures or text overflow. The original physical tablet was unavailable, so the cause of the reported device-wide corruption is unconfirmed. The editor preview and player now share the [Little Havoc Games card](../Builds/Android/CampaignReview/studio-final.png) before the Ember Keep crest. The separate native crest was disabled to prevent an earlier duplicate.

The final [Android APK](../Builds/Android/Emberkeep-TestShop.apk) passed the offline archive and permissions audit. I installed it on an ARM64 emulator set to 1200 × 900. Cold launch showed the [studio](../Builds/Android/CampaignReview/title02.png), [crest](../Builds/Android/CampaignReview/title04.png), [loading screen](../Builds/Android/CampaignReview/title07.png) and [main menu](../Builds/Android/CampaignReview/title14.png) in order. I also opened the [story reader](../Builds/Android/CampaignReview/read-final.png). The [bonus card](../Builds/Android/CampaignReview/ekbonus.png) and [battle HUD](../Builds/Android/CampaignReview/ekplay.png) were checked before the final spacing adjustment to the studio wordmark.

The open Unity editor returned to StandaloneOSX with Play Mode stopped. A script reload during a prior Play Mode session caused transient null-reference exceptions. Subsequent fresh sessions passed the checks with no console errors.

Reviewed Unity 6000.7.1f1 with uGUI 2.7.0. Local TextMesh Pro references included `FontAssetsDynamicFonts.md`, `FontAssetsFallback.md`, `FontAssetsSDF.md`, `FontAssetsCreator.md`, `FontAssetsProperties.md`, `TMP_FontAsset.cs` and `TMP_FontFeatureTable.cs`.
