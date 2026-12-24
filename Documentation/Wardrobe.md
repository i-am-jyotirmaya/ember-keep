# Pip’s wardrobe

Open **Collection → Skins**, select an outfit and choose **Preview**. The viewer uses a second copy of Pip and the cannon so you can turn the model or raise the shield during a pause without moving the character in the fight.

[All eight portraits](Wardrobe.png) · [Briar ready to equip](BriarPreview.png) · [Locked Frostfall](Frostfall.png) · [Wildfire with shield](WildfireShield.png) · [Portrait layout](PortraitPreview.png)

| Outfit | Details | Free unlock | Early unlock |
| --- | --- | --- | --- |
| Emberkeep | Teal flight feathers and brass wings | Starter | Free |
| Night Watch | Bat wings and gold crescents | Reflect three attacks | 6 diamonds |
| Briar | Flowering antlers and vines | Collect five hens | 6 diamonds |
| Frostfall | Crystal crown, ice-rimmed barrel and snowflakes | Clear level 2 | 9 diamonds |
| Thunderbolt | Winged lightning bolts and coils | Clear level 5 | 9 diamonds |
| Wildfire | Swept horns, burning barrel rim and flame crest | Clear level 6 | 12 diamonds |
| Starlight | Floating halo, silver wings and stars | Clear level 8 | 15 diamonds |
| Sovereign | Crown, gold filigree and cut jewels | Defeat 20 dragons | 18 diamonds |

## What changed after playing

| What appeared in the Game view | Fix |
| --- | --- |
| The raised shield hid Pip's face on entering the preview. | The preview starts with the shield down. Raising it displays the crest beside Pip. |
| The far side of the carriage lacked wheels when turned around. | Both axles now have a far wheel and matching hubs. |
| Turning the barrel left across Pip crowded the crown. | [Pip and the cannon turn together](FrostfallBattle.png). A small dead band keeps the carriage steady near vertical aim. |
| The incoming attack marker covered Pip during large blasts. | The warning stays above the crown. The rings on the floor still indicate blast size. |
| The desktop pointer covered the center of the reticle. | The game hides the pointer while aiming over the playfield and restores it over controls and menus. |
| Portraits ran into names, and wheels showed beneath the dialog. | The cards leave room for the portrait. The title carriage and its shadow disappear under the collection and story. |
| The portrait menu covered Pip and the diamond counter. | The narrow layout separates Cinder, the buttons and Pip. Subtitles retain their sentence breaks. |

## Verification

Inspected Unity Play mode at 2560 × 1440 and 1080 × 1920, including resizing the open preview. Played the opening encounter, inspected the outfits, turned the carriage, raised the shield, canceled a purchase, checked a purchase against an isolated wallet, and navigated the campaign prologue and story gallery. The in-editor combat checks passed, including the purchase, duplicate charge and insufficient balance assertions in [Playtest.cs](../Assets/Emberkeep/Tests/Playtest.cs).

The portrait check used Unity's Game view. Physical phone, controller and exported builds were outside this test pass.
