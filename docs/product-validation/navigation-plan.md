# Emberkeep navigation plan · EK-NAV-01 through EK-NAV-07

**27 December 2026 · EK-NAV-01 through EK-NAV-07 implemented locally.** [The brief](navigation-and-flow.md) defines the tasks. [The reference review](navigation-references.md) informed the separation of entry from starting a fight. [Campaign and Daily Missions](evidence/home/README.md) and [shortcuts and balances](evidence/forge-watch/README.md) document the selected layout.

## Player journey

1. After the opening and any required first-use choices, show the logo, dragon and one **Play** button. A personal best may remain read-only.
2. Open **Home**. Show **Start campaign** or **Continue** as the primary action and **Campaign**, **Daily Missions**, **Forge**, **Night Watch** and **Shop** as named destinations. Show gold, ore and diamonds together. Entering alone never starts combat, replaces a save, spends resources or counts as a campaign start.
3. A player ready to fight can take the primary action immediately. A player browsing opens a single destination. Back undoes one step. A visible **Home** control returns directly from a destination to the keep and restores focus to its shortcut. Cancel a confirmation before leaving it.

Use the Home menu for Collection, sound, Controls and How to Play with practice replay. Keep Privacy or Study easy to reopen from Home in the builds that offer it. Put Story reading in Campaign. Pause utilities still return to Pause. [EK-FLOW-01](evidence/campaign-escorts/README.md) places each optional flock escort directly in its chapter gallery.

[EK-SOP-01](evidence/shop/README.md) adds Shop below Night Watch. The fifth row opens the catalog. The **+** in the extended resource bar opens the existing gold and ore offer. Both routes wait for an explicit purchase action. Study builds retain four rows and a read-only balance display.

## First prototype and decision

The [original comparison](evidence/navigation/README.md) used shared routes and saves. A kept a labeled list on the left. B used central landmarks and full-screen destinations. The project owner chose **A**, **Play** and the name **Home**, with Campaign legibility on phones as a condition. No participant comparison was conducted.

Each illustrated row is a single button with a fixed left inset, a gap and an aligned label. The list stays visible beside the selected page. On narrower displays the rows and icons scale down before taking more space from Campaign. The layout toggle is retired. Check the longest row, **Daily Missions**, and the longest chapter objectives on real phones during the next playtest.

## Implementation order and acceptance

Campaign supplies the chapter preview used by Daily Missions. The seven rows below describe the local implementation. Device comfort and production billing remain outside the local checks.

| Order | Work | Acceptance check |
|---|---|---|
| 1 · `EK-NAV-01` | Separate title entry from the current campaign action. Move the dynamic Continue label to Home. Move utilities and the diamond counter off the title. | One actionable title control on fresh and returning profiles. Tap, Enter, Space and gamepad submit enter the keep once. No title shortcut bypasses entry. |
| 2 · `EK-NAV-02` | Reveal Home as the logo clears and Cinder moves. Block destination input until the entry gesture ends. Provide a settled state on resize, suspend or interruption. | A rapid double tap or held submit cannot launch a fight. Labels and their art share a hit area. No overlap with the dragon, phone cutouts or each other. |
| 3 · `EK-NAV-03` | Use layout A with one highlighted destination and a shared Home button. Track parent page, selection and focus. | Only the selected content receives input. Back, Escape, Android Back and controller cancel agree. Closing a page never loops through an unrelated destination. |
| 4 · `EK-NAV-05` | Start Campaign with the existing illustrated Books view. Select a book, then a chapter and stage. Keep Read Book, chapter reading and continuous reading available. | No separate top-level Chapters tab. Returning from reading restores the exact book, chapter, stage and scroll position. Locked stages, replay, saved runs and Replace confirmation still behave correctly. |
| 5 · `EK-NAV-04` | Move the shared footer task into a dedicated Daily Missions view. Reuse Pip's sticker book, Find Fight and supported reminder settings. | One tap from Home shows the chapter-one lock or today's goal, progress, stamps and decals. Test completion, midnight rollover, reminders and Back from a fight preview. No extra claim step or second stamp. |
| 6 · `EK-NAV-06` | Open the permanent Forge and Night Watch directly from their illustrated Home rows. | Each opens with one tap from Home. A locked Watch explains the Book I requirement. Opening it cannot start or end a run. Preserve wave, perk and end-run confirmation. Forge opens without crafting. |
| 7 · `EK-NAV-07` | Bind Home and destination balances to the same profile. Refresh after rewards, crafting, purchases, restores and returning from a fight. | Gold, ore and spendable diamonds match the destination at zero and at large values. A craft updates both displays once. Pending purchases cannot inflate balances. No resources appear before entry. |

## Unity handoff

- **Entry and input.** [Hud](../../Assets/Emberkeep/Runtime/Hud.cs) maps the title button to Enter and preserves result retry. [EmberGame](../../Assets/Emberkeep/Runtime/EmberGame.cs) owns the Home state. [Lookout](../../Assets/Emberkeep/Runtime/Lookout.cs) blends Cinder and Pip into position. [KeepHub](../../Assets/Emberkeep/Runtime/KeepHub.cs) gates input, places the shared controls and highlights the selected row.
- **Destinations and return.** [SkyAtlas](../../Assets/Emberkeep/Runtime/SkyAtlas.cs) handles direct entry, the page inset, Back and Home. [SkyTasks](../../Assets/Emberkeep/Runtime/SkyTasks.cs) opens the existing sticker book on its own. Closing the reader restores the existing gallery and its scroll position. Keep Book I upgrades distinct from permanent gear.
- **Reminders and variants.** Navigation waits for entry to Home. A Daily reminder opens Daily Missions before Find Fight. Check real notification delivery, cold launch, Study and Cinder-first variants on hardware. Study telemetry still counts the campaign action separately from title entry.
- **Before merging.** Run the existing [checkpoint](../../Assets/Emberkeep/Tests/CheckpointChecks.cs), [engagement](../../Assets/Emberkeep/Tests/EngagementChecks.cs), [combat](../../Assets/Emberkeep/Tests/Playtest.cs) and [privacy](../../Assets/Emberkeep/Tests/AdPrivacyChecks.cs) checks. Repeat the [profile checks](evidence/forge-watch/README.md) for active Watch and completed books. Check 16:9, wide phones and 4:3 in both landscape orientations. Keep Cinder-first and story-first openings intact. No save migration is planned.
