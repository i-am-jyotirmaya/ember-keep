"""Private local storage. Never use a store, account or device identifier."""
import hashlib
import json
import os
import re
import sqlite3
import time
from pathlib import Path

REGISTRY = json.loads(Path(__file__).with_name("registry.json").read_text())
ID = re.compile("[0-9a-f]{32}")
VERSION = re.compile(r"[0-9]{1,3}(?:\.[0-9]{1,4}){1,3}")
DAY = 86_400_000
MAX_FILE = 1024 * 1024
BOUNDS = dict(seq=10**8, mission=100000, stage=100, book=1000, trial=100, cleared=10000,
              best=1000000, gear=100, enemy=1000000, eggs=100, hearts=200, cooldown=60000,
              value=2**31-1, elapsed=45*DAY, play=45*DAY, utc=10**14, v=1)
FIELDS = set(BOUNDS) | set("id install session version arm kind detail attempt parent mode band build difficulty source".split())


def clock():
    return time.time_ns() // 1_000_000


def require(ok):
    if not ok:
        raise ValueError("Invalid study data")


def connect(path, source="study"):
    path = Path(path).expanduser()
    path.parent.mkdir(mode=0o700, parents=True, exist_ok=True)
    if path.parent.stat().st_mode & 0o077 or path.is_symlink():
        raise ValueError("Use a private directory with permissions 0700")
    if not path.exists():
        os.close(os.open(path, os.O_CREAT | os.O_EXCL | os.O_WRONLY, 0o600))
    os.chmod(path, 0o600)
    db = sqlite3.connect(path)
    db.execute("PRAGMA secure_delete=ON")
    db.executescript("""
      CREATE TABLE IF NOT EXISTS environment(singleton INTEGER PRIMARY KEY CHECK(singleton=1), source TEXT);
      CREATE TABLE IF NOT EXISTS users(name TEXT PRIMARY KEY, password TEXT, role TEXT, revision TEXT);
      CREATE TABLE IF NOT EXISTS events(id TEXT PRIMARY KEY, installation TEXT, session TEXT, seq INTEGER,
        utc INTEGER, payload TEXT, UNIQUE(session,seq));
      CREATE INDEX IF NOT EXISTS by_install ON events(installation);
      CREATE INDEX IF NOT EXISTS by_attempt_session ON events(session,installation);
      CREATE TABLE IF NOT EXISTS revoked(digest TEXT PRIMARY KEY, expires INTEGER);
      CREATE TABLE IF NOT EXISTS coverage(installation TEXT PRIMARY KEY, through_day TEXT);
    """)
    with db:
        db.execute("INSERT OR IGNORE INTO environment VALUES(1,?)", (source,))
    if source not in ("synthetic", "study") or environment(db) != source:
        db.close()
        raise ValueError("Choose a separate database for synthetic tests")
    purge(db)
    return db


def environment(db):
    return db.execute("SELECT source FROM environment").fetchone()[0]


def purge(db):
    now = clock()
    with db:
        db.execute("DELETE FROM events WHERE utc<?", (now-45*DAY,))
        db.execute("DELETE FROM revoked WHERE expires<?", (now,))
        db.execute("DELETE FROM coverage WHERE installation NOT IN (SELECT installation FROM events)")


def digest(code):
    return hashlib.sha256(code.encode("ascii")).hexdigest()


def withdraw(db, code):
    require(ID.fullmatch(code))
    with db:
        db.execute("INSERT OR REPLACE INTO revoked VALUES(?,?)", (digest(code), clock()+46*DAY))
        db.execute("DELETE FROM coverage WHERE installation=?", (code,))
        return db.execute("DELETE FROM events WHERE installation=?", (code,)).rowcount


def unique(pairs):
    obj = dict(pairs)
    require(len(obj) == len(pairs))
    return obj


def validate(row, source, now):
    require(isinstance(row, dict) and set(row) == FIELDS)
    for key, limit in BOUNDS.items():
        require(type(row[key]) is int and 0 <= row[key] <= limit)
    for key in FIELDS - BOUNDS.keys():
        require(type(row[key]) is str and len(row[key]) <= 40)
    for key in ("id", "install", "session", "attempt", "parent"):
        require(ID.fullmatch(row[key]) or (not row[key] and key in ("attempt", "parent")))
    require(row["v"] == REGISTRY["schema"] and row["source"] == source and row["build"] == "cp3")
    require(row["difficulty"] == "route2" and VERSION.fullmatch(row["version"]))
    require(row["detail"] in REGISTRY["events"].get(row["kind"], ()))
    require(row["arm"] in REGISTRY["arms"] and row["band"] in REGISTRY["bands"])
    require(row["mode"] in REGISTRY["modes"] and row["seq"] and row["elapsed"] >= row["play"])
    require(now-45*DAY <= row["utc"] <= now+300_000)
    require(bool(row["attempt"]) == (row["mode"] != "menu"))
    if row["kind"].startswith(("level_", "tutorial_", "boss_")) or row["kind"] in (
            "player_death", "revive", "retry_initiated", "gameplay_started", "ability_used"):
        require(row["attempt"])
    if row["kind"] == "retry_initiated":
        require(row["parent"] and row["parent"] != row["attempt"])


def ingest(db, data, through=""):
    """One participant's explicit export. Optional audited no-contact coverage."""
    from datetime import date
    require(0 < len(data) <= MAX_FILE and data.endswith(b"\n"))
    now = clock()
    source = environment(db)
    incoming = []
    for line in data.splitlines():
        require(0 < len(line) <= 2048)
        row = json.loads(line.decode("ascii"), object_pairs_hook=unique)
        validate(row, source, now)
        incoming.append(row)
    require(len({r["install"] for r in incoming}) == 1)
    code = incoming[0]["install"]
    added = 0
    with db:
        # Serialize withdrawal and reimport, including across local clients.
        db.execute("BEGIN IMMEDIATE")
        require(not db.execute("SELECT 1 FROM revoked WHERE digest=?", (digest(code),)).fetchone())
        for r in incoming:
            payload = json.dumps(r, sort_keys=True, separators=(",", ":"))
            cur = db.execute("INSERT INTO events VALUES(?,?,?,?,?,?) ON CONFLICT(id) DO NOTHING",
                             (r["id"], code, r["session"], r["seq"], r["utc"], payload))
            if cur.rowcount:
                added += 1
            else:
                require(db.execute("SELECT payload FROM events WHERE id=?", (r["id"],)).fetchone()[0] == payload)
        rows = [json.loads(x[0]) for x in db.execute(
            "SELECT payload FROM events WHERE installation=? ORDER BY session,seq", (code,))]
        require(len({r["arm"] for r in rows}) == 1)
        require(sum(r["kind"] == "first_observed" for r in rows) <= 1)
        for session in {r["session"] for r in incoming}:
            require(not db.execute("SELECT 1 FROM events WHERE session=? AND installation<>?",
                                   (session, code)).fetchone())
        # Any newly filled gap invalidates a prior claim of complete observation.
        if added:
            db.execute("DELETE FROM coverage WHERE installation=?", (code,))
        if through:
            end = date.fromisoformat(through)
            require(through == end.isoformat())
            midnight = (end-date(1970, 1, 1)).days * DAY + DAY
            require(midnight <= now and any(r["utc"] >= midnight and r["kind"] == "export_requested" for r in incoming))
            require(any(r["kind"] == "first_observed" and r["utc"] < midnight for r in rows))
            previous = {}
            for r in rows:
                before = previous.get(r["session"])
                require(r["kind"] != "events_dropped")
                if before:
                    require(r["seq"] == before["seq"]+1 and r["utc"] >= before["utc"] and
                            r["elapsed"] >= before["elapsed"] and r["play"] >= before["play"])
                else:
                    require(r["seq"] == 1 and r["kind"] == "session_started")
                previous[r["session"]] = r
            db.execute("INSERT OR REPLACE INTO coverage VALUES(?,?)", (code, through))
    return added
