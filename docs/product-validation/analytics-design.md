# Measurement design · A1

Checkpoint 2 added local tutorial outcome flags only. The legacy bypass is ambiguous. For future measurement distinguish guided saves, skips, completed rehearsals, replays, voluntary exits and first live returns. Do not backfill historical completions or treat QA traces as engagement events.

**Checkpoint 1 is a survey and proposal.** No new collection, schema registration, analytics dependency, dashboard, endpoint or service has been enabled. There are zero measured player cohorts. Unknown values must remain unavailable.

## Existing boundaries

The package manifest and lock contain authentication, IAP and LevelPlay and the built-in analytics module. A project-wide search of C# for `LogEvent`, `TrackEvent`, `SendEvent`, `Analytics.`, telemetry and Insights calls found no game analytics integration. No Insights Events package, analytics registry, engagement data store or dashboard was found. `UnityConnectSettings.asset` disables Insights, analytics and cloud crash reporting. A generic player setting alone cannot establish actual SDK traffic. `AndroidAdPrivacy` rejects Android builds with engine diagnostics enabled. The sampled APK lacks internet permission.

The [existing public policy file](../../Documentation/PlayStore/privacy-policy.html) describes offline builds and distinguishes historical diagnostics. Firebase here hosts static content. `Tools/PlayStore/verifier.py` is a separate authenticated inventory service. Do not reuse purchase identity, receipt, authorization or database records as analytics identity. A public website is an inappropriate location for event files or dashboards.

## Proposed collection boundary

1. Default off. In a distinct closed-research variant, offer adults a plain-language, optional measurement choice with equal accept and decline actions. Keep play and rewards unchanged on refusal. No ad-consent inference. No analytics for unknown age or minors in this pilot. A no-age research build may instead be distributed only through an independently screened, adult-only study. Never bypass any required audience screen in a service-enabled build.
2. Separate voluntary study consent from the first in-game action. Start collection only after authorization. If authorization comes after launch, use `first_observed` with left-censoring. Never backfill an unobserved launch or silent pre-consent history. Use an observer stopwatch for a true first-open baseline. Reports must name the covered population.
3. Generate a random installation token only on opt-in. Treat it as pseudonymous. Exclude it and the queue from backups, avoid device IDs, fingerprints, ad IDs, account data, location, names, contacts, IP logging, advertising choices, age values, payment tokens, free text, screenshots, raw touch coordinates, chat, stack traces and device model. No external sign-in for gameplay measurement.
4. On withdrawal stop new events immediately, cancel queued submissions, delete local data and revoke the token. Provide an independent deletion secret or authenticated study withdrawal channel for previously exported data. Rotate on a new opt-in. Proposed retention is 45 days of raw data, then remove identifiers and keep only sufficiently aggregated results. Explain export limits and retention before enrollment.
5. Review the exact candidate, audience, jurisdiction, consent language, data safety disclosure, deletion workflow and SDK inventory before any expansion. [Google Play user data policy](https://support.google.com/googleplay/android-developer/answer/10144311) and [Families policies](https://support.google.com/googleplay/android-developer/answer/9893335?hl=en) are review inputs. This plan does not certify compliance.

## Smallest viable implementation for Checkpoint 3

- Begin with a versioned event registry, typed allowlist and pair definitions. One adapter inside the game consumes state changes. Keep instrumentation outside frame rendering and out of the player save. Never wait on disk or network in input, combat, reward or save paths.
- An in-memory bounded queue accepts immutable, small records via nonblocking enqueue. One writer drains up to 32 events or every five seconds to an app-private, rotated journal. Cap at 1 MiB or seven days. Drop verbose performance samples first, record aggregate drop counts, recover complete records after interruption. Use one asynchronous flush request on background. Test a process kill before flush and report missing tails honestly.
- Offline first. Participants may deliberately export their own consented event file to the developer through an agreed private channel. No email or share destination is embedded. Retain batches until acknowledged or expired. For online delivery only after separate service approval, use authenticated HTTPS with bounded batches, retry transient failures with jittered exponential backoff and respect server retry delays. Quarantine invalid schema or permanently rejected rows. Deduplicate by event ID inside a database transaction. Reimport of the same export must change no count.
- Reuse the project's Python, Flask and SQLite experience in a **separate local tool**. Use a validation-only import command, private database outside hosting, loopback binding, no debug mode and a developer-provisioned password hash or existing private identity provider. Require authenticated sessions on every HTML, API and export route, role checks for read versus import/delete, CSRF protection, short-lived secure cookies, no shared defaults and no raw-event export by default. Local authentication is still required. Do not expose it remotely without a separate access and transport review.
- Manual exports create survivorship bias. If only returning players submit, show **insufficient coverage** for population DAU and retention. Include zero-return installations only with documented observation coverage through the horizon. A verifiable multi-day cohort needs synchronized opt-in delivery or a consented end-of-study collection that reaches dropouts too. A missing device file is unknown. Do not count it as either a retained user or a churned user.

## Version 1 contract

Common fields are `schema_version`, unique `event_id`, pseudonymous `install_id`, `session_id`, sequence, UTC occurrence timestamp, monotonic foreground and gameplay milliseconds, game version and build, environment, coarse performance band or unknown, input class and relevant progress buckets. Where applicable include mode, book, mission, stage, trial, attempt, retry parent, boss phase, difficulty configuration ID, gear tier, hearts and egg buckets. Distinguish first-book continuous, map, escort, practice and Watch. Use stable IDs, never labels. No invented easy/hard selector. Record the actual tuning revision.

| Candidate events | Single source of truth and counting rule |
|---|---|
| first_launch / first_observed, session_started, session_ended, application_backgrounded, application_resumed | One observed first event per install. Combine focus and pause into a single transition. Foreground after 30 minutes away starts a new session. Short interruptions resume the same one, excluding time away. Store last activity for interrupted sessions. |
| tutorial_started, tutorial_step, tutorial_completed, tutorial_skipped, tutorial_abandoned | `Train` and transitions in `Practice.Prepare`. Ready after a successful guided return is completion. `FinishPractice` before Ready is skip. Track replays separately. Only classify an unresolved exit after the inactivity window. Never read historical completion from the skip flag. |
| gameplay_started, first_meaningful_interaction, level_started, level_completed, level_abandoned | Enter controllable battle once. Track first accepted movement and first effective catch, shot or guard separately. Use `Siege.Begin` and actual battle entry together since a forge can prepare the next level before the story ends. One terminal result per attempt. Include explicit exit reasons and censored missing exits. |
| ability_used, first_enemy_defeated, boss_encountered, boss_phase, boss_defeated | Count executed fire, catch, guard and actual return separately. Summarize rejected releases by reason per attempt. `Hit` can finish a bell or escort synthetically. Count the first real dragon freed only, and finish paired bosses after the last dragon. |
| player_death, revive, retry_initiated | Record defeat once with last damage type, cooldown and remaining enemy HP. Separate nest loss. A revive continues the same attempt and can lead to another death. Retry requires a new same-encounter attempt with a causal link. Watch End Run is different. |
| reward_received, achievement_unlocked, item_unlocked | Post-commit deltas from `SkyProgress.Reward`, `ProgressBook.Observe`, crafting and ownership transitions. Use one grant ID per credit. Exclude save hydration, previews and duplicate callbacks. |
| performance_degradation, application_error | Summarized frame-time buckets during active play, with minimum sample duration and cooldown. Bounded allowlist of subsystem and error codes. No arbitrary log strings. No native crash claim without a verified source. |
| purchase_initiated, purchase_completed, purchase_failed, ad_offered, ad_started, ad_completed, ad_rewarded, ad_failed | Only in applicable authorized builds. Count verified fulfillment once, distinguish restores and refunds. Ad close differs from earned reward. Tag mock traffic as test. Do not transfer receipts, redemption codes or ad network IDs. |

## Dashboard and denominators

Scope filters include install-date cohort, first observed version, current play version, environment, mode and date range. Preserve the original install version across upgrades. Use UTC calendar days, display sample size, observation cutoff and missing coverage. Default excludes Editor, synthetic, mock and compulsory traffic. No live data or demonstration numbers exist.

| Panel | Definition |
|---|---|
| Activity | Distinct covered installations with foreground activity over trailing 1/7/30 calendar days ending on the selected day. Report gameplay actives separately. New installs require an observed first launch. Show late opt-ins separately. |
| Sessions | Sessions per active install for the range. Mean and median foreground duration of completed sessions. Show incomplete counts separately and exclude paused time. |
| Retention | D1, D3, D7, D14 and D30 exact-day return to foreground and separately to combat. Numerator is distinct returning cohort installs on day N. Denominator is that same eligible observed launch cohort after the entire day N has elapsed. Separate voluntary from prompted return. |
| Learning and failure | Unique first-time tutorial completions / first-time starts. Display skips and unresolved starts. First-death retry is installs starting the same encounter again within 120 foreground seconds / installs with a first eligible death and observed follow-up. Show revives, exits and incomplete follow-up separately. |
| Progress | Per-stage clears / matured attempts started, including abandoned attempts. Also unique first clears / unique starters. Boss encounter denominators include only actual entries. Break down exit at gate, story page, lesson step, empty basket, death and forge. Plot furthest mission and Watch best by cohort age. |
| Reliability | Per-session performance band and frame distributions including unknown. Crash-free percentage requires verified crash coverage. Otherwise display unavailable, plus separate error-free and incomplete counts. An abrupt exit alone is not a crash. |
| Economy | Earned and spent by source, distinct verified payers, conversion, net verified revenue per active install with consistent currency and refund scope, rewarded opt-in and fulfillment. Mark real commerce **inactive** while only mocks exist. |

### Provisional interpretation

| Metric | Concerning below | Promising from | Strong from |
|---|---:|---:|---:|
| D1 | 20% | 30% | 40% |
| D7 | 5% | 10% | 15% |
| D30 | 2% | 5% | 8% |
| Tutorial | 60% | 80% | 90% |

Keep the supplied hypotheses until session structure is measured. Values between concerning and promising are inconclusive. D3 and D14 are descriptive. Immature cohorts, unknown coverage and zero denominators display unavailable. Show exact counts and Wilson intervals for proportions. Suppress small breakdowns under five installs. Below 50 eligible installs use directional labels only, never a green or red verdict. At larger sizes flag uncertainty when intervals overlap thresholds. The 20-person study is qualitative.

**Acceptance tests.** Consent refusal writes zero events. Withdrawal purges a queued batch. Repeated pause/focus and reimport do not duplicate. Validate skip, replay, revive then loss, paired boss, escort victory, abandoned stage, clocks crossing UTC midnight, version upgrades, invalid schema, queue overflow, fatal interruption and unavailable storage. Assert no frame waits, no save changes, no device secrets, login and role enforcement, blocked cross-site writes, deletion and exact aggregate reconciliation on clearly labeled synthetic fixtures.
