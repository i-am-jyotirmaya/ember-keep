"""Prepare or summarize a private, independent 2 x 2 opening pilot."""
import argparse
import csv
import os
from collections import Counter
from pathlib import Path
from secrets import SystemRandom, token_hex
from statistics import median

ARMS = ("cinder", "story")
EXPERIENCE = ("casual", "experienced")
TIMES = ("play", "first_input", "guard", "catch", "hit", "scored", "live_reflect", "stop")
CHOICES = {
    "status": ("invited", "observed", "assisted", "withdrawn", "excluded"),
    "observation": ("yes", "no"), "telemetry": ("yes", "no"), "recording": ("yes", "no"),
    "stop_reason": ("choice", "cap", "interruption", "technical", "unknown"),
    "lesson": ("complete", "skip", "left", "unknown"),
    "objective_clear": ("yes", "no", "unclear"), "rescue_recalled": ("yes", "no", "unclear"),
    "confused": ("yes", "no", "unclear"), "frustrated": ("yes", "no", "unclear"),
    "tomorrow_intent": ("yes", "no", "unclear"),
}
DAYS = ("D1", "D3", "D7", "D14", "D30")
FIELDS = ["slot", "code", "experience", "arm", *CHOICES, *TIMES, *DAYS]


def prepare(path):
    rng = SystemRandom()
    # Five mini-blocks, one independent assignment per stratum and arm.
    rows = []
    for _ in range(5):
        block = [(a, e) for a in ARMS for e in EXPERIENCE]
        rng.shuffle(block)
        for arm, experience in block:
            rows.append(dict(slot=len(rows)+1, code="EK-"+token_hex(5), experience=experience, arm=arm,
                             status="invited", recording="no"))
    with os.fdopen(os.open(path, os.O_WRONLY | os.O_CREAT | os.O_EXCL, 0o600), "w", newline="") as output:
        writer = csv.DictWriter(output, FIELDS)
        writer.writeheader()
        writer.writerows(rows)


def check(condition, why):
    if not condition:
        raise ValueError(why)


def validate(rows):
    check(len(rows) == 20 and len({x["code"] for x in rows}) == 20, "Expected twenty distinct assignments.")
    for arm in ARMS:
        for exp in EXPERIENCE:
            check(sum(r["arm"] == arm and r["experience"] == exp for r in rows)==5, "Unbalanced allocation.")
    for i, row in enumerate(rows, 1):
        msg = f"Check row {i+1}"
        check(set(row) == set(FIELDS) and None not in row.values(), msg)
        for key, options in CHOICES.items():
            check(row[key] in options or (key != "status" and not row[key]), msg+" "+key)
        for key in DAYS:
            check(row[key] in ("", "unknown", "voluntary", "no_return", "prompted", "required"), msg+" "+key)
        if row["status"] not in ("observed", "assisted"):
            check(not any(row[k] for k in (*TIMES, *DAYS, *list(CHOICES)[4:])), msg+" remove observations")
            continue
        check(row["observation"] == "yes" and row["stop_reason"] and row["stop"], msg+" consent / stop")
        for key in TIMES:
            if row[key]:
                check(0 <= float(row[key]) <= float(row["stop"]) <= 900, msg+" "+key)
                if key not in ("play", "stop"):
                    check(row["play"] and float(row["play"]) <= float(row[key]), msg+" before Play")


def summary(rows):
    validate(rows)
    output = []
    for arm in ARMS:
        sample = [r for r in rows if r["arm"] == arm and r["status"] == "observed"]
        output.append(f"{arm} · {len(sample)}/10 unassisted")
        if len(sample) < 5:
            output.append("Insufficient observations")
            continue
        for key in TIMES[1:-1]:
            delays = [float(r[key])-float(r["play"]) for r in sample if r[key]]
            timing = f"{median(delays):.1f}s" if len(delays)>=5 else "insufficient"
            output.append(f"  {key} {len(delays)}/{len(sample)} · median from Play {timing}")
        for key in ("stop_reason", "lesson", "objective_clear", "rescue_recalled", "confused", "frustrated"):
            output.append(f"  {key} {dict(Counter(r[key] or 'unknown' for r in sample))}")
        for day in DAYS:
            known = [r for r in sample if r[day] in ("voluntary", "no_return")]
            yes = sum(r[day] == "voluntary" for r in known)
            output.append(f"  {day} voluntary {yes}/{len(known)}" if len(known)>=5 else f"  {day} insufficient")
            if day == "D1":
                intent = [r for r in known if r["tomorrow_intent"] == "yes"]
                if len(intent)>=5:
                    output.append(f"  Said yes and returned {sum(r[day]=='voluntary' for r in intent)}/{len(intent)}")
    return "\n".join(output)


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("command", choices=["prepare", "summary"])
    parser.add_argument("file", type=Path)
    args = parser.parse_args()
    if args.command == "prepare":
        prepare(args.file)
    else:
        with args.file.open(newline="", encoding="utf-8-sig") as stream:
            print(summary(list(csv.DictReader(stream))))
