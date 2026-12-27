# Emberkeep navigation and game flow backlog

This brief records player feedback for future work. Each task has a stable tag that can be requested by itself, for example, “Work on `EK-AGE-01`.”

**27 December 2026 · Layout A selected.** **Play** opens **Home**. The selected destination appears beside a persistent left menu. [Campaign and Daily Missions](evidence/home/README.md) and [Home, Forge and Night Watch](evidence/forge-watch/README.md) cover EK-NAV-01 through EK-NAV-07. [Reference review](navigation-references.md) and [remaining work](navigation-plan.md).

## `EK-AGE-01` · Ask for age once

**Implemented and [verified on Android](implementation-progress.md#ek-age-01).** Prompt on first use and remember the completed age selection across app launches. A fresh profile sees the prompt, a returning player with a valid choice skips it, and a player who leaves before completion can finish it later. The [existing privacy limits](../../Documentation/AdsAndRevives.md#privacy-and-eligibility) still apply.

## `EK-NAV-01` · Give the title screen one entry button

**Implemented.** The title shows the logo, dragon, read-only personal best and one **Play** button. It opens Home without starting a fight.

## `EK-NAV-02` · Animate the entrance to Home

**Implemented.** The logo slides up and Cinder moves aside to reveal Home. Navigation waits until the transition finishes and the player releases the entry control.

## `EK-NAV-03` · Give each destination its own content view

**Selected and implemented.** [Layout A](evidence/home/README.md) keeps the list on the left and the current page on the right. Each padded row has one hit target for its icon and name. **Home** returns to the keep. The [earlier comparison](evidence/navigation/README.md) records both options.

## `EK-NAV-04` · Give Daily Missions a clear destination

**Implemented.** **Daily Missions** has its own Home row and opens Pip’s sticker book. Show the first-chapter requirement, goal progress or earned stamp, plus decal progress and supported reminder settings. **Find Fight** opens a preview with a return to the book.

## `EK-NAV-05` · Combine Books and Chapters

**Implemented.** Campaign starts with the illustrated Books page. Selecting a book opens Chapters and stage previews. Read one chapter, a book or all nine. Closing the reader keeps the selected book, chapter, stage and scroll position.

## `EK-NAV-06` · Add Forge and Night Watch shortcuts to Home

**Implemented.** One tap on **Forge** or **Night Watch** opens its page. Home shows affordable upgrades and the Watch requirement, saved wave or pending perk. Opening either shortcut preserves the campaign checkpoint, inventory and run. [Shortcut checks](evidence/forge-watch/README.md).

## `EK-NAV-07` · Show resources after entry

**Implemented.** Home and its destinations share one display for gold, ore and spendable diamonds. It expands for large totals. The title shows the personal best and hides resources. [Balance checks](evidence/forge-watch/README.md#inventory).

## `EK-FLOW-01` · Integrate bonus encounters into the campaign

**Implemented.** [Flock escorts](evidence/campaign-escorts/README.md) appear between Chapters 4 and 5 in all nine books. Players can play, skip or return later. The separate Bonus Level destination and its controls have been removed. Existing chapter numbers, earned stars and checkpoints are preserved.

## `EK-SOP-01` · Give Shop its own destination

**Implemented.** [Shop](evidence/shop/README.md) is the fifth illustrated row, below Night Watch. Its catalog replaces the old Menu entry. The white **+** on the [green end of the resource bar](evidence/shop/resource-bar.png) opens **Smith’s supplies** for review. Buying requires a separate action. Study builds omit both shortcuts.

## `EK-REF-01` · Review navigation in comparable games

**Complete.** [Examples, sources and implications for Emberkeep](navigation-references.md)

Before selecting a hub layout, review similar games for how they handle the first Play tap, interactive hubs, mode and upgrade shortcuts, daily missions, resource balances and returning from a destination. Capture examples and identify patterns that could work in Emberkeep. The existing [game audit’s comparables](game-audit.md#comparables) provide a starting list.
