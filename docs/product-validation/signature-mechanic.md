# Signature mechanic decision

## Recommendation S1 · Show the player how to save a hen with a fireball

**Keep the existing interaction.** A hen is walking ammunition, a target the player can protect, and a possible half-heart if it gets roasted. When a dragon aims near one, Pip can collect it, move away, or hold the lane and send the attack home. That is more specific to this game than a shield button or egg projectile by itself.

The normal attack locks to Pip's lane at launch. `Siege.AdvanceShots` checks an aligned shield before roasting hens. A successful riposte returns to its caster. `Challenges` extends that vocabulary to escorts, freezes moving bells for three seconds and exposes a linked partner for five seconds. These are already implemented. A normal catch does **not** always refresh the shield. That is the Rally rule.

**Checkpoint 2 decision · S1 approved.** In the offline Cinder-first opening the first real fireball targets Pip beside Marigold. One ring marks the endangered bird. The shield ring appears once the safe rehearsal pauses. The reflected shot must travel back, then the net supplies three eggs for the player's shot. The same input, range, collision, recoil and cooldown rules apply. There is no automatic return and no campaign payout. [See the recorded sequence](evidence/checkpoint-2/README.md).

During the first uncleared Cinder fight the projectile keeps moving. The ring on the shield appears once a press can survive to the reflect window and stops after the first successful return. Hen outlines depend on actual overlap, current reach and shield availability. A return with a live bird in the danger area gets “HEN SAVED!” unless a more specific encounter rule takes precedence. The cue reports the danger at interception. Hens can move before the original impact time.

Test whether players recognize the relationship without a prompt, whether they protect the flock in a later duel and whether they know when to dodge instead. Compare attempts to move and dodge because the opening can now be finished without rolling to a hen.

**A five-second clip to capture.** Show the warning ring under a hen, a late guard, the reflected shot striking the dragon and the hen still walking. Keep the lane and hen on screen. A viewer should be able to point to what the player saved and what caused the counterattack. This is a shot plan. No clip was created.

## TODO · Deferred signature mechanics

All three proposals are deferred by owner decision. Revisit only after independent tests of S1. Obtain separate approval before prototyping any of them.

- [ ] **S2 · Ring the return** — revisit if players want greater control over reflected shots.
- [ ] **S3 · Pass the ember** — revisit if the distinction between hen types remains weak.
- [ ] **S4 · Split the flock** — revisit only if players read single-lane rescues reliably and want a harder escort.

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
