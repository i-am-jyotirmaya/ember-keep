# Closed qualitative study · Checkpoint 3

**Status — prepared, no participants recruited or observed.** Identify where a stranger hesitates, whether a loss teaches a tactic and whether anyone chooses to return without prompting. This study cannot estimate market retention precisely.

**Checkpoint 4 separation.** Play Alpha uses Cinder first for new campaigns and has no private study recording. Keep existing testers out of the fresh opening comparison if they have played either version. Use the [matching private build 5 APKs](evidence/checkpoint-4/README.md#private-study-pair) for a new pilot. The original study APKs predate the input correction. Report the build, exposure and recruitment channel. Never count a Play opt-in as a return.

## Setup

- Recruit at least **20 independent adult first-time players** outside the development circle. Aim for ten occasional mobile players and ten familiar with action or arcade games. Include varied phone sizes, handedness and older supported hardware. Record broad classes only. Exclude developers, prior testers and anyone who watched a walkthrough from first-exposure results.
- Run five blocks of four, one person at a time. Allow 15 minutes of optional play and five minutes for feedback per person. Total observation time is under seven hours before setup and synthesis. No task is contingent on playing long enough, spending or returning.
- Use a separate closed build and fresh study profile. Preserve personal saves. After device smoke tests and the [save checks](performance-audit.md#save-integrity), use the two [offline variants](evidence/checkpoint-3/README.md). For an opening comparison, assign ten players to the original story order and ten to the faster reveal, five from each experience group per arm. Keep the same offline safeguards and no simulated commerce in both. Do not simultaneously change enemy tuning. If only one version exists, observe all 20 on it. Do not compare repeat players with first-time players.
- Explain the study, data retained, deletion option and voluntary withdrawal before starting. Ask independently for observation, optional telemetry and optional gameplay-only recording. No recording by default. Exclude faces, personal notifications, voices and identifying screens. Stop capture on request. Use encrypted local storage, restrict access to the developer and delete recordings after coding within 14 days. External use requires separate explicit permission.
- Offer an anonymous form without names, email, account login or identifying questions. For people who volunteer to link feedback to behavior, issue a random study code and describe the result as pseudonymous. Keep recruitment contacts separate. Compare truly anonymous answers only at group level.

### Opening comparison

Use one build per new participant. Counterbalance order by device class and experience. Time launch, Play, first accepted input, pickup, first hit and entry into **scored** combat separately. Code a rehearsal return separately from the first live return. Record skips, timeouts, voluntary reading and exits as distinct outcomes. Never ask participants to find the shield or prompt them to skip. Ask for a description of the attack and the next objective after play.

Look for a median of at most ten seconds from Play to pickup in the fast arm. Report how many never picked up. Retain the opening only if people can also move independently, understand why Cinder attacked, enter the scored fight, and recognize the rescue without prompting. Watch for confusion when the story interrupts a successful attack. Treat ten observations per arm as qualitative evidence.

## Assignment and data entry

Use the [local tools](../../Tools/Study/README.md) to generate a fresh, private, randomized 20-row assignment file. The generator refuses to overwrite an existing roster. Each block includes one player from each combination of experience and opening. Enroll the next eligible person in their stratum before seeing gameplay. Hide the alternate version. Do not install over a prior pilot profile. A refreshed APK can retain an existing checkpoint and bypass the opening. Use a clean, separate study profile on a dedicated device. Never erase an existing player profile.

- Leave the random slot, code, experience and arm columns unchanged. No names, contact details, exact device model or deletion token. Store recruitment details separately. Assignments alone represent zero observations.
- Status values are `invited`, `observed` (fully unassisted), `assisted`, `withdrawn` and `excluded`. Set observation, telemetry and recording independently to `yes` or `no`. Permission for recording and optional linking is separate from observation. Keep only a vacant slot on withdrawal, remove observations and associated material. Use fresh replacements if needed to obtain 20 independent first sessions. Retain the count and reasons for exclusions at group level.
- Use seconds from app launch for Play, first accepted gameplay input, guard, catch, first egg hit, entry to scored play, first live reflection and stop. Leave unobserved milestones blank. Cap at 900 seconds. The summary subtracts Play time. Record first touch and apparent confusion separately, including the initial consent gate and reading time. Distinguish acknowledging Pip’s dialogue from a successful shield.
- Stop reasons are `choice`, `cap`, `interruption`, `technical` and `unknown`. Lesson codes are `complete`, `skip`, `left` and `unknown`. Use `yes`, `no`, `unclear` or blank for objective, recall, confusion, frustration and tomorrow intent. Leave intent blank for anonymous feedback. Keep any separately consented notes outside the roster.
- For D1, D3, D7, D14 and D30 use `voluntary`, `no_return`, `prompted`, `required` or `unknown`. No response means unknown. Only use no_return with complete observation through the exact UTC day. Follow-up reminders and export-only visits are ineligible. Pilot summaries omit prompted, required, unknown and assisted observations. Compare respondent intent with the same person's D1 choice only with consent. Keep broad cohort conclusions qualitative.
- Use the dashboard for exposure and action sequences in opted-in exports, and the roster for unassisted behavior including people who declined telemetry. Report the two denominators separately. Exclude staff runs and files containing prompted or compulsory tasks from the participant database. No participant recruitment, messages or recordings have been performed here.

## Session script

> Please open the game as you normally would. Play for as long as you like, up to 15 minutes. You may stop at any time. I’m testing the game. You don’t need to explain yourself or accomplish anything. I’ll stay quiet while you play.

Do not point to Play, explain the plot, teach the shield, suggest that they retry or request think-aloud narration during timing. If help is requested, record the time and the question. Offer to end or proceed with help if requested. Mark subsequent play assisted. Stop for distress, a privacy issue or a blocking error. No forced death, mandatory completion or purchase.

## Observation sheet

| Study code / arm / broad experience | Build, screen class, session date, consented modalities |
|---|---|
| 0–30 s | First interactive screen, reading or skipping, first purposeful control, pauses or exits. |
| 30–60 s | Time to first catch, hit and shield, repeated taps, first visible reward and attempt to move while planted. |
| 1–5 min | First unprompted guard, dodge or empty basket, loss source, next action and time to retry. Note if no loss. |
| 5–15 min or stop | Forge selection, map or chapter path, story pacing, replay, voluntary stop or time cap. |
| Observed friction | Timestamp, visible action, consequence, exact volunteered words if permitted, assistance and recovery. Keep interpretation in a separate column. |
| Follow-up | Observability through each day, spontaneous foreground and combat returns, prompted or required activity, unknown coverage. |

Record repeated disabled actions, tapping a wing, mistaking the frozen warning for a normal pause, seeking the net, missing a charging threat and opening the wrong continuation. Never infer frustration from silence alone. Distinguish stopped by choice, study cap, interruption and technical failure.

## Short voluntary questionnaire

1. What was your first impression?
2. When, if at all, did you start enjoying the game?
3. What, if anything, confused or frustrated you?
4. Which moment, if any, do you remember most?
5. How did the controls respond when you tried to do something?
6. What made you stop playing, if you chose to stop?
7. Would you choose to play again tomorrow? Why or why not?
8. Would you recommend it to someone? What influenced that answer?
9. What, if anything, makes this different from other games you have played?
10. What one change, if any, would make you more likely to return?

Do not ask about specific mechanics before unaided recall. After the form, an optional neutral follow-up is “What did you expect to happen there?”

## Voluntary return and decision

Leave the build available. Disable study reminders. Do not contact players about returning or offer return rewards during the observation window. Mark platform-mandated participation, QA tasks, incentives and reminders separately. Ask once after the agreed window for optional feedback or export, with prior permission. If contacting after D7, flag subsequent days as potentially prompted. Use a separate no-contact group through D30 if evaluating longer horizons.

For each issue count affected **people** and opportunities. Compare reported responsiveness with rejected actions, claimed understanding with the next live defense, stated intent with observed voluntary play, and memorable moments with chosen replays. Preserve contradictory cases. Do not infer non-return from a missing export. Archive anonymous notes and report the top three obstacles, representative consented comments and denominators by arm.

Block on any verified save loss or inaccessible action. As a working trigger, investigate the same blocking confusion in three independent players or two in one experience group. Prefer the faster opening only if more people reach control unaided, time to meaningful action improves and at least as many players can explain why they are helping Cinder. If unclear, repeat with fresh players. Compliments, installs, study compliance and a single small cohort cannot authorize launch.
