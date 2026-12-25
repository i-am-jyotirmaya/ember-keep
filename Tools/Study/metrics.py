"""UTC metrics for observed exports. No forecasts or extrapolated players."""
import json
from collections import Counter, defaultdict
from datetime import date, timedelta
from math import sqrt
from statistics import mean, median

from store import DAY

ARM = {"cinder": "Cinder first", "story": "Story first"}
TARGETS = {1: (20, 30, 40), 7: (5, 10, 15), 30: (2, 5, 8), "lesson": (60, 80, 90)}
COMBAT = {"gameplay_started", "ability_used", "performance_sample", "player_death", "level_completed"}
ACTIVE = COMBAT | {"play_pressed", "level_started", "tutorial_started", "story_page", "retry_initiated"}


class Breakdown:
    """Hide breakdown rows attributable to fewer than five installations."""
    def __init__(self):
        self.totals = Counter()
        self.contributors = defaultdict(set)

    def add(self, row, label, amount=1):
        self.totals[label] += amount
        self.contributors[label].add(row["install"])

    def public(self):
        return Counter({k: value for k, value in self.totals.items() if len(self.contributors[k]) >= 5})


def day(event):
    return date(1970, 1, 1) + timedelta(days=event["utc"] // DAY)


def groups(rows, by):
    result = defaultdict(list)
    for row in rows:
        result[row[by]].append(row)
    return result


def first(rows, kind, detail=None):
    return next((r for r in rows if r["kind"] == kind and (detail is None or r["detail"] == detail)), None)


def rate(hits, total, benchmark=None, people=None):
    if total == 0:
        return "Unavailable"
    if (people if people is not None else total) < 5:
        return "Under 5 · hidden"
    p = hits/total
    z = 1.96
    factor = 1+z*z/total
    center = (p+z*z/(2*total))/factor
    radius = z*sqrt((p*(1-p)+z*z/(4*total))/total)/factor
    status = ""
    if total < 50:
        status = " · directional"
    elif benchmark in TARGETS:
        targets = TARGETS[benchmark]
        status = " · " + ("uncertain" if any(center-radius <= t/100 <= center+radius for t in targets)
                           else ["concerning", "inconclusive", "promising", "strong"][sum(p*100 >= t for t in targets)])
    return f"{hits}/{total} · {100*p:.0f}% ({100*(center-radius):.0f}–{100*(center+radius):.0f}%){status}"


def seconds(times, method=median):
    return f"{method(times)/1000:.1f}s" if times else "Unavailable"


def opening(rows):
    timings = defaultdict(list)
    entrants = skipped = abandoned = unresolved = completed = 0
    outcomes = Counter()
    for records in groups(rows, "install").values():
        start = first(records, "play_pressed", "new")
        if start:
            entrants += 1
            run = [r for r in records if r["session"] == start["session"] and r["seq"] > start["seq"]]
            for key in ("guard", "reflect", "catch", "hit", "scored", "live reflect"):
                event = next((r for r in run if (
                    r["kind"] == "gameplay_started" and r["mode"] != "practice" if key == "scored"
                    else r["kind"] == "ability_used" and
                    (r["detail"] == "reflect" and r["mode"] != "practice" if key == "live reflect"
                     else r["detail"] == key))), None)
                if event:
                    timings[key].append(event["elapsed"]-start["elapsed"])
        lesson = first(records, "tutorial_started", "initial")
        if lesson:
            attempt = [r for r in records if r["attempt"] == lesson["attempt"]]
            if first(attempt, "tutorial_completed"):
                completed += 1
            elif first(attempt, "tutorial_skipped"):
                skipped += 1
            elif first(attempt, "tutorial_abandoned"):
                abandoned += 1
            else:
                unresolved += 1
        death = first(records, "player_death")
        if death:
            result = "unknown"
            for r in records:
                if r["session"] != death["session"] or r["seq"] <= death["seq"]:
                    continue
                if r["elapsed"]-death["elapsed"] > 120000:
                    result = "timeout"
                    break
                if r["kind"] == "retry_initiated" and r["parent"] == death["attempt"]:
                    result = "retry"
                    break
                if r["attempt"] == death["attempt"]:
                    if r["kind"] == "revive":
                        result = "revive"
                        break
                    if r["kind"] == "level_abandoned" and r["detail"] != "retry":
                        result = "exit"
                        break
            outcomes[result] += 1
    total = completed+skipped+abandoned+unresolved
    data = {"Fresh Play presses": entrants if entrants >= 5 else "Insufficient"}
    for key, label in [("guard", "First guard"), ("reflect", "First reflection"), ("catch", "First catch"),
                       ("hit", "First egg hit"), ("scored", "Scored combat"), ("live reflect", "Live reflection")]:
        times = timings[key]
        data[label] = (f"{seconds(times) if len(times)>=5 else '—'} · {len(times)}/{entrants}"
                       if entrants >= 5 else "Insufficient")
    data["Tutorial completed"] = rate(completed, total, "lesson")
    data["Skip / exit / unresolved"] = f"{skipped} / {abandoned} / {unresolved}" if total >= 5 else "—"
    n = sum(outcomes.values())
    data["First-death retry"] = rate(outcomes["retry"], n-outcomes["unknown"])
    data["Revive / exit / timeout / unknown"] = (" / ".join(str(outcomes[k]) for k in (
        "revive", "exit", "timeout", "unknown")) if n >= 5 else "—")
    return data


def encounters(rows):
    totals = defaultdict(list)
    exits = Breakdown()
    for records in groups(rows, "attempt").values():
        start = first(records, "level_started")
        loss = first(records, "level_abandoned")
        if loss:
            exits.add(loss, f"{loss['mode'].title()} {loss['mission']} · {loss['detail']}")
        if first(records, "tutorial_abandoned"):
            last = first(reversed(records), "tutorial_step")
            exits.add(records[0], "Lesson · "+(last["detail"] if last else "entry"))
        if not start:
            continue
        label = f"{start['mode'].title()} {start['mission']} · stage {start['stage']+1}"
        for boss in (False, True):
            if boss and not first(records, "boss_encountered"):
                continue
            won = first(records, "boss_defeated" if boss else "level_completed")
            totals[("Boss · " if boss else "")+label].append((start["install"], bool(won), bool(won or loss)))
    output = []
    for label, attempts in sorted(totals.items()):
        resolved = [x for x in attempts if x[2]]
        starters = {i for i, _, _ in attempts}
        if len(starters) < 5:
            continue
        output.append((label, rate(sum(w for _, w, _ in resolved), len(resolved),
                                   people=len({i for i, _, _ in resolved})),
                       len(attempts)-len(resolved), rate(len({i for i, w, _ in attempts if w}), len(starters))))
    return output, exits


def report(db, cutoff, cohort="", version="", arm=""):
    rows = [json.loads(x[0]) for x in db.execute("SELECT payload FROM events ORDER BY utc,session,seq")]
    rows = [r for r in rows if day(r) <= cutoff]
    origins = {r["install"]: r for r in rows if r["kind"] == "first_observed"}
    versions = sorted({r["version"] for r in origins.values()})
    rows = [r for r in rows if (not arm or r["arm"] == arm) and
            (not cohort or r["install"] in origins and str(day(origins[r["install"]])) == cohort) and
            (not version or origins.get(r["install"], {}).get("version") == version)]
    players = groups(rows, "install")
    info = dict(versions=versions, count=len(players))
    if len(players) < 5:
        return info
    sessions = groups(rows, "session")
    active = {s: events for s, events in sessions.items() if any(r["kind"] in ACTIVE for r in events)}
    durations, errors = [], 0
    fps, tails, progress, watch = Breakdown(), Breakdown(), Breakdown(), Breakdown()
    balances, windows, deaths, reactions = Breakdown(), Breakdown(), Breakdown(), Breakdown()
    for events in active.values():
        last = events[-1]
        end = first(events, "session_ended")
        if end and first(events, "session_started") and len(events) == max(r["seq"] for r in events):
            durations.append(end["elapsed"])
        else:
            clue = next((r for r in reversed(events) if r["kind"] in (
                "screen", "story_page", "tutorial_step", "player_death", "release_blocked", "level_completed")), None)
            if clue:
                tails.add(clue, ("Story · page "+str(clue["value"]+1)) if clue["kind"] == "story_page" else
                      clue["kind"].replace("_", " ")+" · "+clue["detail"])
        fps.add(last, last["band"])
        errors += int(bool(first(events, "application_error")))
    for records in players.values():
        progress.add(records[0], str(max(r["cleared"] for r in records))+" cleared")
        watch.add(records[0], "Wave "+str(max(r["best"] for r in records)))
        for r in records:
            if r["kind"] == "performance_sample":
                windows.add(r, r["band"])
            if r["kind"] == "player_death":
                deaths.add(r, r["detail"])
            if r["kind"] == "release_blocked":
                reactions.add(r, r["detail"])
            if r["kind"] in ("reward_received", "resource_spent"):
                label = " earned" if r["kind"] == "reward_received" else " spent"
                balances.add(r, r["detail"].title()+label, r["value"])
    activity = []
    for label, days in (("DAU", 1), ("WAU", 7), ("MAU", 30)):
        recent = [r for r in rows if (cutoff-day(r)).days < days]
        activity.append((label, *(len({r["install"] for r in recent if r["kind"] in kinds})
                                   for kinds in (ACTIVE, COMBAT))))
    coverage = dict(db.execute("SELECT installation,through_day FROM coverage"))
    retention = []
    for n in (1, 3, 7, 14, 30):
        eligible = mature = returned = fought = 0
        for code, records in players.items():
            if code not in origins:
                continue
            target = day(origins[code])+timedelta(days=n)
            if target >= cutoff:
                continue
            mature += 1
            if coverage.get(code, "") < str(target) or first(records, "events_dropped"):
                continue
            eligible += 1
            kinds = {r["kind"] for r in records if day(r) == target}
            returned += int(bool(kinds & ACTIVE))
            fought += int(bool(kinds & COMBAT))
        retention.append((n, eligible, mature, rate(returned, eligible, n), rate(fought, eligible)))
    stages, exits = encounters(rows)
    unique = len({events[0]["install"] for events in active.values()})
    info.update(
        activity=activity, observed=sum(day(origins[k]) == cutoff for k in players if k in origins),
        retention=retention, arms={label: opening([r for r in rows if r["arm"] == key])
                                  for key, label in ARM.items() if not arm or arm == key},
        stages=stages, summaries={"Confirmed exits": exits, "Last observed screens · unresolved": tails,
                                 "Furthest progress": progress, "Watch best": watch,
                                 "Last performance band": fps, "Net changes by resource": balances,
                                 "10-second frame samples": windows, "Causes of defeat": deaths,
                                 "Rejected releases": reactions},
        stats={"Active sessions": len(active), "Sessions / active player": f"{len(active)/unique:.2f}" if unique else "—",
               "Mean duration": seconds(durations, mean) if len(durations)>=5 else "Insufficient",
               "Median duration": seconds(durations) if len(durations)>=5 else "Insufficient",
               "Incomplete sessions": len(active)-len(durations), "Sessions with errors": errors},
        dropped=sum(r["value"] for r in rows if r["kind"] == "events_dropped"))
    info["summaries"] = {k: v.public() for k,v in info["summaries"].items()}
    return info
