# Signature mechanic decision

## Recommendation S1 · Show the player how to save a hen with a fireball

**Keep the existing interaction.** A hen is walking ammunition, a target the player can protect, and a possible half-heart if it gets roasted. When a dragon aims near one, Pip can collect it, move away, or hold the lane and send the attack home. That is more specific to this game than a shield button or egg projectile by itself.

The normal attack locks to Pip's lane at launch. `Siege.AdvanceShots` checks an aligned shield before roasting hens. A successful riposte returns to its caster. `Challenges` extends that vocabulary to escorts, freezes moving bells for three seconds and exposes a linked partner for five seconds. These are already implemented. A normal catch does **not** always refresh the shield. That is the Rally rule.

**Proposed reveal for approval.** Keep the frozen lesson for one safe success. On the first relevant live threat, if the current impact lane really covers a live hen and Pip can defend it, briefly outline that hen and repeat the existing shield ring. Use the same contact geometry as damage resolution. No forced hold, new resource, free damage or scripted win. If the natural opportunity is rare, show a short existing escort replay in the optional guide. Test the prompt behind a flag and remove it if it conceals warnings. Suppress in reduced effects mode except for the essential shape cue.

**A five-second clip to capture.** Show the warning ring under a hen, a late guard, the reflected shot striking the dragon and the hen still walking. Keep the lane and hen on screen. A viewer should be able to point to what the player saved and what caused the counterattack. This is a shot plan. No clip was created.

## Ranked alternatives if the existing hook fails

The following are new concepts for this project. They have no implementation or user results. Scores are design judgments from 1–5 with 5 most favorable. Effort and risk are implementation estimates. **S1 remains the first choice overall.**

| Rank | Option | Originality | Enjoyment | Depth | Replay | Marketing | Complexity and risk | Performance and fit |
|---|---|---:|---:|---:|---:|---:|---|---|
| 1 | S2 · Ring the return | 4 | 5 | 4 | 4 | 5 | M, medium | One swept crossing test per riposte against three existing bell positions. Reuses `BellAt` and `RingBell`. Limit to a bonus variant. |
| 2 | S3 · Pass the ember | 5 | 4 | 5 | 4 | 4 | L, high | A short-lived state on one hen and one pickup modifier. Fits `Chicken`, `special` and elemental art. Must handle despawn, queue capacity and revive. |
| 3 | S4 · Split the flock | 4 | 4 | 5 | 5 | 3 | L, high | Two simultaneous runners instead of one require lane prediction, per-hen attack attribution and extra UI. Higher collision and readability risk in `Challenges`. |

### S2 · Ring the return

Intercept from a position that sends the return through the gold bell. It plays the note in place of an egg. Today returning freezes bells but never plays one. Choose between an easy egg shot and a timed two-purpose counter. Preview one return path in a bonus stage only. Credit once even if two physics steps overlap. A player who only fires eggs must still be able to finish. Reject if blind shielding solves the stage or if most trajectories cannot intersect.

### S3 · Pass the ember

Protect a live hen from a marked elemental breath. It briefly carries that element. Catch it now to convert the next plain egg, or leave it and keep aiming. The conversion replaces one shot and cannot stack. This differs from the existing predetermined hen elements. Prototype one fire encounter and test whether players can explain the transfer and predict expiry without additional text. Reject if it encourages standing still or obscures incoming threats.

### S4 · Split the flock

Two hens cross in opposite directions. The dragon signals one and then the other. Choose which lane to guard and which cast to interrupt. Existing escorts send one hen at a time. Make at least one rescue reachable on every seed without gear. Reject any overlap that requires two shields inside one cooldown without a feasible cannon interrupt.

**Decision rule.** Ask for unaided recall before showing an example. If players describe the hen, the timing and the consequence and voluntarily attempt a second rescue, retain S1. If timing is unclear, repair the feedback first. Only if the action is understood but feels exhausted should S2 receive a separate prototype decision. No new mechanic, balance change or capture mode is approved by this document.
