# Emberkeep

[Build Emberkeep Test](#rebuild-and-test) · [Pip V2](Documentation/PipV2.md) · [Eight skins](Documentation/Wardrobe.md) · [Earlier Android engagement test](https://github.com/i-am-jyotirmaya/ember-keep/releases/download/v1.0.0/Emberkeep-Engagement.apk) · [Daily tasks and reminders](Documentation/Engagement.md) · [Illustrated menus and controls](Documentation/IllustratedAtlas/README.md) · [Bramble V2 and campaign checkmarks](Documentation/BrambleV2/README.md) · [Illustrated campaign and controls](Documentation/Chronicles/README.md) · [Campaign and shop guide](Documentation/ShatteredSky.md) · [Seasons and combat framing](Documentation/Seasons/README.md) · [Watch The Evening Bell](Documentation/EveningBell.mp4) · [Watch practice and the five attacks](Documentation/ReleasePreview.mp4) · [Google Play checklist](Documentation/GooglePlay.md)

An original, single-player 2.5D arcade game built in Unity 6000.7.1f1. Pip, a fox engineer, defends a floating keep with an egg-firing brass mortar and a reflecting shield. The Shattered Sky spans 88 missions across nine islands. Book I has eight chapters. Each book also has a [bonus flock escort](Documentation/BattleReview.md#special-encounters). Choose **Play** to reach the permanent Forge, Night Watch and Shop from Home. The Editor simulates purchases and the Android test build ships with real payments disabled.

![Pip and Cinder on the Emberkeep title screen](docs/product-validation/evidence/navigation/title.jpg)

[Watch the Halloween gameplay clip](Documentation/Seasons/Halloween.mp4) · [See Pip and the hens in their Christmas caps](Documentation/Seasons/yule.jpg) · [See the spring flower crowns](Documentation/Seasons/wreaths.jpg)

[Watch the hens and lightning in action](Documentation/Flock.mp4) · [Animation, effects and playtest notes](Documentation/Flock.md)

[Watch Pip react and hear the dragon calls](Documentation/Acting.mp4) · [Character animation and test notes](Documentation/Acting.md)

[Watch the new flight and firing animations](Documentation/Highcourt.mp4) · [See the five dragons in Unity](Documentation/FlightOfFive.png) · [See the final fight](Documentation/EclipseBattle.png) · [See the Blender models](Documentation/EclipseDrakes.png) · [Open the art and test notes](Documentation/DragonsAndPickups.md)

## Edit the scene

In Play Mode, open **Emberkeep → Seasons** to preview Halloween, Christmas, spring or the ordinary arena. **Edit calendar** sets the recurring local dates for future builds. Halloween runs October 20–31, Christmas runs December 20 through January 2, and spring runs March 20 through April 12. See the [seasonal screenshots, camera comparison and hit area checks](Documentation/Seasons/README.md).

Open [SampleScene](Assets/Scenes/SampleScene.unity) and use **Emberkeep → Frame Scene**. This aligns the Scene view with the game camera. The [saved scene](Documentation/SceneView.png) includes the actual 3D models and a camera-space Canvas. Switch the Scene view to perspective if you want to orbit around the models.

Under **Emberkeep → Preview**, choose one of the first three dragons and its sky to hide the interface. Choose **Battle HUD**, **How to Play**, either upgrade, or another panel to see it over the current artwork. Choose **Title** to restore Cinder, the valley, and the start menu. Preview commands change the active objects in the scene and support Undo. Save the scene to keep a particular preview. Play previews the opening sequence and then shows the title screen.

| To change | Select in the Hierarchy or Project window |
| --- | --- |
| Player and weapon | Expand **World → Player Rail → Pip and Mortar → Warden**. The cannon launches shots from **Sun mortar → Muzzle**. **Ward** is the shield. It appears during a block. |
| A dragon | Play Mode uses the five V2 prefabs in `Assets/Emberkeep/Resources/Emberkeep`. Adjust **Drake** for wing speed and range. For a V1 comparison, enable the species’ **Use Legacy** checkbox on **World → Lookout** before entering Play Mode. The original three scene models still serve the Edit Mode previews. [Mobile V2 models and tests](Documentation/DragonV2Models/README.md) |
| Deck, wall or sky | Expand **World → Battlement** or **World → Sky Parallax**. Edit a material under `Assets/Emberkeep/Materials` to change the painted sky, tint or rim lighting. |
| Menus and HUD | Expand **Canvas** and edit the relevant page. Buttons use uGUI, labels use TextMesh Pro, and the **Hud** component maps buttons to actions. Select the Rect tool to adjust layout. |
| Towers and chickens | **World → Lookout → Battlement** references the three prefabs in `Assets/Emberkeep/Prefabs/World`. The camera follows Pip over the longer deck. The watchtower box colliders stop the carriage. Each end extends 18% of the screen width beyond its previous position. Tune `Extension` in `Lookout.cs`. The two towers and four birds appear under **World → Tower walk** during battle. |
| Shots | **Canvas → Effects** controls projectile scale. **Fireworks** draws the shell, target rings, smoke and fire with textures under `Resources/Emberkeep`. |
| Music and sounds | Expand **Audio** for the two Audio Sources. The **Soundtrack** component holds the sound clips. |

Use the prefab children for permanent placement changes. **Player Rail**, **Dragon Flight** and **Sky Parallax** are motion parents controlled by gameplay. The game also updates live scores, health, cooldowns and screen layouts. Projectiles and particles appear during play using the saved effect assets.

## Play

- **Android** — [Build Emberkeep Test](#rebuild-and-test) for an ARM64 device with Android 8 or later. The earlier engagement APK predates Pip V2 and the tabbed Shop. Play in landscape with either side up. A forced portrait window suspends battle and asks you to turn the device. Resume after returning to landscape.
- **Mac with Apple silicon** — Open `Builds/Emberkeep.app`. The app is signed locally for this Mac. You can resize the window or make it full screen.
- **Unity** — Press Play in [Opening](Assets/Scenes/Opening.unity) to load the game as it starts on a phone. Play in [SampleScene](Assets/Scenes/SampleScene.unity) to preview the same presentation with the game scene already loaded.
- **Browser** — Open [the local game](http://127.0.0.1:8765/). If the server is stopped, run `python3 -m http.server 8765 --bind 127.0.0.1 --directory Builds/Web` from the project folder. Unity needs the web files served over HTTP.
- **Phone** — A touch-capable WebGL 2 browser can use the same Web build. To test on a trusted local network, serve only `Builds/Web` with `python3 -m http.server 8080 --bind 0.0.0.0 --directory Builds/Web`. Open the computer's LAN address on port 8080 in the phone's browser. Other devices on the network can reach this folder while the server runs. Stop it with Control+C.

Use the Android preview or Unity Play Mode for the current mechanics. The original standalone and web builds predate the egg cannon. See [Glacia's ice trail](Documentation/PlayStore/03-Glacia.jpg), [Vesper’s lightning](Documentation/PlayStore/04-Vesper.jpg) and [Cinder and Glacia together](Documentation/PlayStore/07-Two-dragons.jpg).

## Home

Choose **Play** to enter Home. The logo lifts away and Cinder moves aside. Tap anywhere on a row to open **Campaign**, **Daily Missions**, **Forge**, **Night Watch** or **Shop**. The list stays on the left. **Home** returns directly from a destination. **Back** steps out of a chapter, preview or settings page.

[Home and Shop](docs/product-validation/evidence/shop/README.md) · [Forge and inventory screenshots](docs/product-validation/evidence/forge-watch/README.md) · [Campaign and Daily Missions](docs/product-validation/evidence/home/README.md)

Home shows gold, ore and spendable diamonds. **Shop** opens the catalog. Tap **+** at the end of the resource bar to preview **Smith’s supplies** (600 gold and 14 ore). Purchasing requires a separate action. Study builds hide both Shop controls.

**Forge** shows how many upgrades you can afford individually. Opening the workshop selects an available recipe when possible. Only **Craft** or **Upgrade** spends supplies. **Night Watch** shows the unlock requirement, current wave or pending perk. Opening the page lets you review the run before playing.

In **Campaign**, select an illustrated book to see its chapters. Read the book, read all nine continuously or select a chapter and stage. Closing the reader returns to the same place. **Daily Missions** opens Pip’s sticker book with today’s goal and progress. Earlier downloadable builds use the previous menus.

## Practice and progress

New players get a [short practice fight](Documentation/PlayStore/02-Practice.jpg) after the opening story. Roll to a hen, catch it, stop and hit Cinder, then send his fireball back. A missed practice shot gives the egg back. The incoming shot waits for you to reflect it. Choose **Skip** to start the campaign directly. You can replay practice from **Menu → How to Play** from Home. Practice uses its own wallet and leaves your campaign and scores alone.

**Continue** opens the current Book I checkpoint or previews the current stage in later books. The campaign saves on this device at the start of each fight and before each upgrade choice. Leaving during a battle takes you back to that fight's opening health, score and upgrades. Leaving at the forge keeps the choice open. You keep earned diamonds and purchases across retries. Repeating the same four hits cannot award a second diamond. Winning clears the active checkpoint. To replace an unfinished campaign, choose **New Run** and confirm **Replace**. Starting a level from Collection leaves the campaign slot alone.

The local PlayerPrefs keys are `emberkeep.campaign.v1` and `emberkeep.tutorial.v1`. Clearing app data can erase progress. There is no cloud synchronization.

## Graphics and haptics

Open **Menu → Settings** from Home or **Pause → Settings** during a fight. **Auto** uses a hardware recommendation calculated at first launch. Choose **Low**, **Balanced** or **High** to override it. **Apply** saves the selection on the device. **Back** discards changes. Higher settings can reduce frame rate, drain the battery faster and heat up a phone.

**Damage haptics** control vibration on supported phones and controllers. With a keyboard, use the left and right arrows to select quality, H to toggle vibration and Enter to apply. On a controller, use the D-pad, west button and south button. See the [rendering and testing notes](Documentation/Battlement.md).

## Controls

![Pip fires a shot at Cinder](Documentation/CinderFire.jpg)

Open [Controls](Documentation/Controls.png) from the Home menu or pause menu, press **C**, or press **Select** on a controller. Each device keeps its own setting. The table shows the defaults.

- **Keyboard** — Choose J/L to move, K to scoop and U or Shift to reflect. Arrow keys also move in either preset.
- **Touch** — Choose Pads Right to move with your right thumb and use the shield and net with your left.
- **Gamepad** — Choose Swapped to move with the right stick and aim with the left.

Tap a choice or use the arrow keys or D-pad to switch rows and layouts. Changes save locally. Choose **Defaults** to reset or **Done** to return to the previous menu.

| Action | Keyboard | Mouse or touch | Gamepad |
| --- | --- | --- | --- |
| Move | A / D or left / right | Drag on the deck or hold a phone arrow | Left stick or D-pad |
| Aim | | Hold and drag in the sky | Right stick |
| Fire | Release Space | Release the left mouse button or lift your finger | Release the south button or right trigger |
| Pick up | F | Tap the net beside the shield | North button |
| Cancel aim | | Right-click or use Cancel above the movement arrows | East button |
| Reflect | Shift or E | Right-click outside aim or tap the shield | Left shoulder or west button |
| Open Settings | G on Home or pause | Menu → Settings or Pause → Settings | Home menu or left shoulder on pause |
| Continue after a win | Enter or Space | Continue | South button |
| Replay for stars | R | Replay | West button |
| Pause / resume | P or Esc | Pause icon / Resume | Start |
| Choose an upgrade | 1 or 2 | Tap a choice | South or west button |
| Open Collection | B on Home or pause | Menu → Collection or pause Collection | Right shoulder |
| Read the story | S on Home | Menu → Story | West button |
| Campaign books | W on Home | Campaign | Left shoulder |
| Enter Home | Enter or Space | Play | South button |
| Select a destination | Arrows, then Enter | Tap anywhere on a row | D-pad, then south |
| Open Home menu | Tab | Menu | Start |
| Daily Missions | D on Home | Daily Missions | D-pad, then south |
| Read all nine books or the selected chapter | R | Read All Nine Books / Read Chapter | Click right stick |
| Change destination | Tab on a page | Left list | Shoulders |
| Go back | Esc | Back / Home | East button |
| Select mission or gear | Arrows | Arrows, island or item | D-pad |
| Map primary / secondary action | Enter or Space / 2 | Tap action | South / west button |
| Open guide | H on Home or pause | Menu → How to Play or pause How to Play | North button |
| Replay tutorial | T in the guide from Home | Practice | West button in the guide from Home |
| Skip tutorial | Tab | Skip | Select |
| Start / retry | Enter or Space | Start Campaign, Continue or Try Again | South button |
| Revive after defeat | R | Tap Revive | North button |
| Optional first revive | Click Watch Ad | Tap Watch Ad | Use the on-screen button |
| Return Home | Q on pause or result | Home | West button |
| Toggle sound | M | Menu → Sound or pause speaker | |

The [egg counter](Documentation/EggCounter/README.md) follows Pip’s cart. The icon shows which shell fires next. The count turns coral at two eggs or fewer and gold at 12/12. **NO AMMO** pulses above the cart until a refill. Each lit dot around the [aiming ring](Documentation/EggCounter/aim.jpg) represents one egg. When [EGGS FULL](Documentation/EggCounter/full.jpg) appears, fire to make room. A full basket still allows you to pick up a roast for health.

Each duel starts with four hens and, before upgrades, five eggs. You can carry twelve eggs. **HENS** counts live birds. The flock shares a single six-second timer. While there is an empty spot, one new bird arrives every six seconds. There is no limit per round. If there are no live birds, the HUD shows a countdown. Even if all four spots hold roasts, the next bird replaces the oldest roast. Pausing stops the clock.

Hens wander along the boards, peck and ruffle their feathers. Approach one and it turns toward Pip, hops and flaps. It stays within reach once you draw alongside it. Press **F** or tap the net to collect up to three eggs from the nearest hen. Pip [sweeps up the hen](Documentation/Pickup.jpg) and the eggs arc into the cannon. You can use the reward immediately.

For health, stand near a hen until the dragon fires at you, then dodge. A dragon shot that lands on a hen roasts it. Pick up the roast within ten seconds to heal half a heart. Full health or a full egg inventory leaves the corresponding pickup alone.

Release movement and wait for the carriage to stop. Aiming unlocks 0.18 seconds after braking ends. Press in the sky and drag the dotted arc to where you expect the dragon to be. Holding a shot locks the cart in place. Mouse hover still lets you move. Release to fire once at the last valid target, even if you dragged across the deck. Right-click to cancel on PC. On a phone, tap **Cancel** with a second thumb or slide onto **Cancel** and lift. Each egg flies in front of the dragons until it reaches the marked point. Only the head, jaw or torso at that point can take damage at arrival. Longer shots take more time. The dragon can swerve after launch, so watch its speed and direction. A shrinking white ring marks a shot in flight. The gold desktop reticle goes gray while reloading. Firing holds the carriage still for 0.36 seconds. Reload takes 0.68 seconds, or 0.48 seconds with Fast Reload.

On a phone, hold a [movement arrow](Documentation/TouchControls.png), release it, then drag to aim once stationary. Once you start aiming, a second thumb on a movement arrow cannot take over the shot. A tap made while already steering or reloading does not queue a shot. The net and shield work while moving.

Dragons keep their flight paths and banking angles as they fire. Ordinary volleys lock onto your position at launch. On an escort, the dragon targets the hen’s path. Watch the red rings on the deck. Sidestep or raise the shield just before impact. The shield reflects attacks for 0.37 seconds. Raising it starts a **6-second recharge**, even on a miss. Quick Shield reduces it to 4.5 seconds and Swift Guard to 3.5. Watch the countdown and dodge until the shield returns. A return homes in on the caster, deals five damage before upgrades and carries the incoming element back to that dragon. A regular egg deals four damage. Landing an egg causes a splat and a brief dip in flight.

The left panel tracks three chapter objectives. Win the battle, reach 70% egg accuracy and finish with at least three hearts without reviving. Mint text shows a condition currently met. Gold stars are saved across wins. In multi-stage chapters, only the final fight awards stars.

The battle report shows the score for this round, hits, shots, reflects and elapsed time. Compare **Achieved** and **Missed** with your saved total. **Missed • Saved** means you earned that star on an earlier win. Choose **Replay** to try the same scoring stage or **Continue** to advance. Replaying from a Book I victory leaves the campaign’s original score, hearts and pending forge choice intact. Flock escorts have their own goals. Night Watch waves give a battle report without chapter stars.

Faster, more accurate clears and unused hearts earn extra points. At each break, choose one of two upgrades. Recover one heart between levels, or two with Rations. Your best score and sound setting are saved on this device.

## The Evening Bell

Every evening, Pip plays five notes to guide the island dragons home. Marigold the hen improvises a sixth. One night an eclipse sends Pip’s notes back as violet chains. The first dragon forced to attack the tower is Cinder, the friend who taught Pip to toast apples.

[Read all nine books](Documentation/Chronicles/Story.md) · [Original Evening Bell text](Documentation/TheEveningBell.md) · [Watch the original 24 pages](Documentation/EveningBell.mp4) · [See the illustrations and prompts](Documentation/StoryArt.md)

The Little Havoc Games studio card appears first. The [crest](Documentation/EveningBell/Splash.png) gives way to [Pip facing Cinder](Documentation/EveningBell/Loading.png) while the game loads. Tap, press a key or use the lower face button on a gamepad to move on as soon as loading finishes.

**Play → Start Campaign** opens Book I in the standard preview with four animated scenes about Pip, Linn, and the bell. Let them play, pause autoplay, or use **Back** and **Next** to move between them. **Skip Story** goes to practice on the first run or to the first fight on later runs. **Campaign → Choose a book** lets you choose a specific unlocked fight. The main story checkpoint keeps its upgrade choices. Drag or scroll the cards in Chapters, Forge and Shop. Select a chapter to see its stages, illustration, rewards and reading options. The [star guide](Documentation/IllustratedAtlas/FirstBook.png) explains the three stars for the final stage. Win for one star, reach 70% accuracy for another and finish with at least three hearts without reviving for the third. The [chapter checklist](Documentation/IllustratedAtlas/ChapterComplete.png) permanently ticks each goal you earn and greys out pending goals. You can collect the remaining stars on [later wins](Documentation/IllustratedAtlas/ReplayComplete.png).

**Menu → Story** opens a choice of nine illustrated books. Choose **Read All Nine Books** for continuous playback. **A** or the west gamepad button toggles autoplay. Use the arrows to turn pages, Enter or Space to advance and Esc to close. The reader pauses before each campaign fight. Reading leaves battle progress intact.

## Collection

Choose **Menu → Collection** from Home or **Collection** on the pause screen. Select a tab and an entry with a pointer, or use Tab, arrow keys, Enter and Esc. On a controller, use the shoulder buttons, D-pad, south and east buttons.

- [Levels](Documentation/Levels.jpg) unlock in order. Starting through Collection begins a separate run at that level with basic equipment. **Try Again** in that mode restarts at the chosen entry level.
- [Awards](Documentation/Awards.jpg) track eight achievements across runs. The first egg hit earns a diamond. The other seven achievements grant diamonds and a matching skin each. Together the awards grant 12 diamonds once, in addition to regular hit rewards.
- [Skins](Documentation/Wardrobe.png) shows all eight outfits. Choose any portrait and then **Preview**. Tap either side of the model, drag, hold A or D, or use the right stick to turn it. Switch outfits with the side arrows or D-pad. Choose **Shield** or press S or the west button to inspect the crest.
- Choose **Equip** for an owned outfit. Locked outfits show their achievement and price. **Buy** asks for confirmation before spending earned diamonds and equipping the outfit. Canceling or browsing leaves the equipped outfit and balance unchanged. Buying an outfit leaves its achievement and diamond reward available.

Level access, achievement progress, purchased outfits and the equipped skin are saved locally in Unity PlayerPrefs under `emberkeep.collection.v1`. Outfits have no effect on combat stats.

[Outfit gallery, prices and visual checks](Documentation/Wardrobe.md) · [Blender source and rebuild instructions](Tools/Wardrobe/README.md)

## Diamonds and revives

Your saved balance starts at **3 diamonds**. Four successful egg hits in a run earn one diamond. The small segments below the counter show progress. Shield returns and burn damage do not count. Whole diamonds carry over across runs on this device.

After defeat, **Revive** costs 3 diamonds, then 6, 9, 12 and so on. You can keep reviving as long as you have enough diamonds. When available, **Watch Ad** covers only the first revive. Your next revive then costs 3 diamonds. A new duel or retry resets the price. Old revive tokens convert to three diamonds each.

This Android build uses local test ads. Open **Menu → Privacy** from Home to review advertising preferences. Children and players who skip age selection see no ads in this build. **Remove Automatic Ads** preserves optional revive ads. See [test instructions and launch settings](Documentation/AdsAndRevives.md).

Pip returns with three hearts, at least three eggs, a ready shield and two seconds of protection. Incoming shots and conditions on Pip clear. Dragon health, score, upgrades and the current flock stay intact. **Try Again** restarts the current campaign fight for free.

## Elemental combat

![Texture reference for the five special eggs](Documentation/ElementalEggs.png)

Every other hen has the surface pattern of its eggs. Look for molten lava, blue ice, gold electricity, violet thunder or cracked stone. Pick up a live hen to get up to three matching eggs. Special eggs fire first in pickup order. The loaded shell remains visible above Pip while his condition appears under the hen counter. [An ice hit](Documentation/Frost.png) coats the character and cannon in a pulsing blue frost. Each effect has its own material treatment and short sound. The dragon’s condition appears under its health bar. Different effects can overlap. A second hit of the same type refreshes its duration.

A plain egg leaves a [dripping oval yolk](Documentation/Yolk.jpg) on the face or belly. Ice [shatters into fragments](Documentation/Shards.jpg), thunder makes a [small violet star](Documentation/Thunder.jpg), and the other eggs release embers, arcs or stone chips.

| Element | Effect on hit |
| --- | --- |
| Fire | Burn for 0.54 seconds. Pip loses half a heart on contact and half when the burn ends. The dragon takes two extra damage at the end. |
| Ice | Slow movement to 48% speed for 1.55 seconds. |
| Electricity (Shock) | Interrupt firing and stop the reload or attack timer for 0.55 seconds. |
| Thunder | Stagger for 0.32 seconds, interrupting movement and attacks. |
| Earth | Pin the target in place for 0.48 seconds. The target can still attack. |

The shared rules live in [Elements.cs](Assets/Emberkeep/Runtime/Elements.cs). The roster, movement and special attack timing live in [Encounter.cs](Assets/Emberkeep/Runtime/Encounter.cs). Adjust `Siege.SpawnInterval` in [Siege.cs](Assets/Emberkeep/Runtime/Siege.cs) to tune how often hens return.

## Flock escorts in Campaign

Every book has an [illustrated Flock escort card](docs/product-validation/evidence/campaign-escorts/README.md) between Chapters 4 and 5. As you advance past Chapter 4, choose **Play Escort** or **Go to Chapter 5**. Book I saves your upgrade first. You can also select the card in any unlocked book. On the preview, Enter or gamepad south starts the escort. Press 2 or gamepad west to continue the story.

Each escort sends three hens across the bridge. Save two to win. Shoot the dragon while the orange ring closes, or move to the red lane and reflect before impact. The shield recharges in 2.5 seconds and each hen brings fresh eggs. Hens sprint when the last threat passes. Each faces one attack in Books I–III, two in IV–VI and three in VII–IX. Additional stars reward saving all three and interrupting two casts with eggs. The first win in each book awards 80 gold and 2 ore. Later wins pay 15 gold. If two hens are lost, use **Free Retry** or **Chapters** to return to the campaign.

## Book I’s eight levels

![Five dragons with head and jaw targets in gold and torso targets in cyan](Documentation/DragonTargets.png)

Aim for the **head, jaw or torso**. The hitboxes follow the dragon's pose when an egg arrives. Wings, antlers, horns, limbs and tails are decorative. Watch the charge around the mouth, the warning below the health bar and the landing rings on the deck. The first four fights gradually quicken dragon flight and give you less time to dodge. The first Cinder fight opens with two ordinary fireballs before Inferno. In later island trials, some signature attacks mark a second lane immediately or send a delayed follow-up.

| Level | Dragons | Health | Movement and attacks |
| --- | --- | --- | --- |
| 1 | Cinder | 24 | Slow sweeping turns and long gaps between fireballs. **Inferno** lobs a large fireball with a wider blast and extra impact damage. |
| 2 | Glacia | 40 | Every pair of consecutive egg hits refunds one egg. Glides in a figure eight. **Ice Rain** drops two accelerating icicles, each aiming at your position as it launches. |
| 3 | Vesper | 3 bells | Shoot the moving gold bell. Reflect to hold the bells still for 3 seconds. **Thunderclap** marks a column before the strike drops. Time the shield for the last part of the descent. |
| 4 | Bramble | 68 | Catching a live hen resets the shield cooldown. Holds at the sides, then dives. **Fault Line** splits into two stone waves along the deck. Reflect the boulder to prevent the split. |
| 5 | Volta | 60 | Dashes between high and low perches. **Arc Trap** splits into linked sparks that converge. A miss charges the ground for 1.65 seconds. |
| 6 | Cinder + Glacia | 52 + 48 | Each reflection reloads up to three eggs. Dodge the blast while keeping room to escape the falling ice. |
| 7 | Bramble + Volta | 40 + 40 | The pair share a shield. Reflect to recover up to two eggs and expose the other dragon for 5 seconds. An elemental egg opens the shield it hits. |
| 8 | Vesper + Glacia | 56 + 56 | Free the first twin to reset the shield and recover up to three eggs. Stop briefly to shoot between volleys. |

![Bramble and Volta over the battlement](Documentation/Pair.jpg)

The two bars show independent health. A returned shot follows its caster. Both dragons have their own charge, elemental conditions and falling animation. Defeating one leaves the other fighting at its solo cadence. On [narrow screens](Documentation/PhonePair.jpg), the dragons fly in staggered vertical lanes.

## Design and assets

I played the opening round of [Dragon Slayer Junior on PHONEKY](https://mobile.phoneky.com/games/?id=j4j122745) in its browser emulator. Its small portrait battlefield uses layered scenery, a near wall, a distant flying target, and growing fireballs to convey depth. [PHONEKY's alternate listing](https://mobile.phoneky.com/games/?id=j4j140155) describes the lateral movement, automatic fire, pickups and scoring. These were references for pacing and legibility.

Emberkeep uses new characters, settings, a different weapon, a timed counterattack and upgrade choices. It uses no files from the Java game. The camera looks through a 3D scene. Flying, recoil, banking, blinking and wing movement are articulated in code. Projectiles and hit tests share projected screen coordinates. The painted sky moves more slowly than the wall, giving the view parallax.

- `Assets/Emberkeep/Runtime` contains the gameplay, controller, animation, effects, audio and HUD.
- `Assets/Emberkeep/Resources/Emberkeep` contains the three skies, title, fonts, shaders, elemental symbols, five elemental shell textures, a faceted diamond and 40 original audio clips.
- [Emberkeep.blend](Tools/Emberkeep.blend) contains Pip, his mortar and firing lever, the live hen and the roast. [Drakes.blend](Tools/Drakes.blend) contains the five current dragons, and [Keep.blend](Tools/Keep.blend) has the watchtowers, walkway, wall and pickup net. The prefabs use baked mesh assets under `Assets/Emberkeep/Meshes`. The animated lever loads from `Resources/Emberkeep/Tiller` at runtime. Blender edits require re-exporting the corresponding meshes. The animation is driven by the Unity joints.
- The **Ember Light** global volume uses [Ember Light.asset](Assets/Emberkeep/Materials/Ember%20Light.asset). The Main Camera enables HDR and post-processing on layer 0. The profile uses bloom with threshold 0.9, intensity 0.18 and scatter 0.5, contrast +4, saturation −3 and a vignette at 0.10. Use Game view to check the result. Disable the volume to compare without these effects.
- [Art prompts](Documentation/Art.md) document the illustrated assets. See the [castle backgrounds](Documentation/Highcourt.md) and [before and after comparison of the dragon faces](Documentation/HighcourtFaces.png). Fonts are [Lilita One](Documentation/Lilita-OFL.txt) and [Lato](Documentation/Lato-OFL.txt), distributed under the SIL Open Font License.
- [ElementArt.cs](Tools/ElementArt.cs) generates the shells and diamond. To rebake in Unity, run `unity command script run --file "$PWD/Tools/ElementArt.cs" --entry ElementArt.Main`.
- Sound generated three clips in [Audio](Assets/Emberkeep/Resources/Emberkeep/Audio). `CrestChime.wav` plays when the Ember Keep crest follows the Little Havoc Games studio card. In Book I, `FirstFlight.wav` plays against Cinder and Glacia, and `SkyGallop.wav` plays against Vesper, Bramble and Volta. Both tracks loop every 32 seconds. Practice keeps its own music.
- `Tools/score.py` recreates the synthesized score and combat effects, including the softer 360 ms egg hit in `Splat.wav`. It preserves [Click.wav](Assets/Emberkeep/Resources/Emberkeep/Audio/Click.wav), the 220 ms button sound made from a Sound-generated egg splat layered with a quieter cut of the game's egg hit. [hurt_voices.py](Tools/hurt_voices.py) synthesizes the twelve hurt calls. [hen_voices.py](Tools/hen_voices.py) produces two clucks and a wing flutter. These generators use Python and NumPy. The resulting WAVs are included. Python is not needed to play.

## Rebuild and test

During a fight in Unity Play Mode or a Development Build, press **Ctrl + Shift + N** to defeat all remaining dragons and advance through the normal victory, upgrade, and next-stage flow. This shortcut is unavailable in release builds.

For Android, activate the Android build profile and choose **Emberkeep → Build Android Test APK**. The local output is `Builds/Android/Emberkeep-TestShop.apk`. **Emberkeep Test** uses its own save and opens a new campaign with Cinder’s rescue lesson, followed by Book I as a flashback. Existing saves keep their progress. The private Study recorder is excluded.

Open **Home → Shop** for **Gear & Supplies**, [**Skins**](Documentation/Wardrobe.md) and **Extras**. All platform purchases in Test are simulated. Skin purchases spend diamonds from the Test save. [Pip V2](Documentation/PipV2.md) covers the eight outfits and combat effects. The [release guide](Documentation/GooglePlay.md) covers release signing, native symbols, preflight checks and the remaining device tests.

Choose **Emberkeep → Build for Mac** or **Emberkeep → Build for Web** in the editor with the corresponding platform module installed. Run a batch build with an editor version matching `ProjectSettings/ProjectVersion.txt` and a project that is closed in Unity.

The automated playtest runs at startup only in a separate test build. It uses the actual camera, projectile simulation and normal movement, with isolated scoring. It checks both towers, manual harvesting, endpoint hits and misses, blocked shots during movement, touch controls, baiting and half-heart healing, empty-ammo recovery, diamond rewards, revive safeguards, camera scrolling, elemental attacks and shield returns, all seven upgrade breaks, paired opponents, one-time awards, skin changes, pause, victory, defeat and retry. Run these commands in the project directory on macOS.

```sh
UNITY=/Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app/Contents/MacOS/Unity
"$UNITY" -batchmode -nographics -projectPath "$PWD" -buildTarget StandaloneOSX -executeMethod Emberkeep.Editor.EmberBuild.Playtest -quit
Builds/Test/Emberkeep.app/Contents/MacOS/Emberkeep -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile "$PWD/Builds/Test/playtest.log"
```

The test player writes screenshots into `Builds/Test` and quits with status 0 for a pass. Change the width and height to `2160` and `1080` to exercise the defensive upgrades in ultrawide landscape. The regular player does not run this automation.

## Unity references used for this conversion

- The CLI workflow follows `integration-advanced.md`, `playmode-verification-loop.md` and `unity-cli-commands.md`.
- Pipeline 1.2.0 references include `connectivity.md` and the command pages `scripts.md`, `build-and-compilation.md`, `editor-lifecycle-and-observability.md`, `scenes.md`, `gameobjects-and-components.md`, `prefabs.md`, `assets-and-files.md`, `capture.md` and `runtime.md`.
- The Canvas follows `ugui-skill.md`, `ui-visual-design.md` and the local uGUI 2.7.0 pages `UICanvas.md`, `HOWTO-UIMultiResolution.md`, `script-CanvasScaler.md`, `UIBasicLayout.md`, `class-RectTransform.md`, `EventSystem.md`, `InputModules.md`, `script-GraphicRaycaster.md`, `script-SafeArea.md` and `TextMeshPro/index.md`.
