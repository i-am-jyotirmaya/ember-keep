"""Synthetic, in-memory actors. Nothing in this suite is player data."""
import io
import json
from pathlib import Path
import re
import secrets
import tempfile
import unittest
from datetime import datetime, timezone, timedelta

from dashboard import create_app, account
from metrics import report, rate
from store import connect, ingest, withdraw, purge, BOUNDS, DAY, clock

TODAY = datetime.now(timezone.utc).date()
HOST = "https://127.0.0.1"
BASE = (clock()//DAY-32)*DAY


def synthetic(i, arm="cinder", complete=True, retry=True):
    """One participant through D30. A D1 return after a version upgrade."""
    rows = []
    code = f"{i+1:032x}"

    def add(kind, detail="", ms=0, attempt=0, parent=0, mode="menu", day=0):
        session = f"{(i+1)*100+day:032x}"
        seq = 1+sum(r["session"] == session for r in rows)
        event = dict.fromkeys(BOUNDS, 0)
        event.update(v=1, seq=seq, utc=BASE+day*DAY+ms, elapsed=ms, kind=kind, detail=detail, id=secrets.token_hex(16),
                     install=code, session=session, source="synthetic", arm=arm, version="1.1" if day else "1.0",
                     difficulty="route2", build="cp3", mode=mode, mission=1 if attempt else 0, band="unknown",
                     attempt=f"{i*100+attempt:032x}" if attempt else "", parent=f"{i*100+parent:032x}" if parent else "")
        rows.append(event)

    add("session_started", "opt_in")
    add("first_observed")
    add("play_pressed", "new", 1000)
    add("tutorial_started", "initial", 2000, 1, mode="practice")
    add("ability_used", "catch", 7000, 1, mode="practice")
    add("tutorial_completed" if complete else "tutorial_skipped", "", 12000, 1, mode="practice")
    add("level_started", "fresh", 14000, 2, mode="campaign")
    add("gameplay_started", "entry", 15000, 2, mode="campaign")
    add("boss_encountered", "", 15100, 2, mode="campaign")
    add("player_death", "fire", 21000, 2, mode="campaign")
    if retry:
        add("level_abandoned", "retry", 22000, 2, mode="campaign")
        add("retry_initiated", "", 22000, 3, 2, "campaign")
        add("level_started", "retry", 22000, 3, 2, "campaign")
        add("boss_encountered", "", 23000, 3, 2, "campaign")
    else:
        add("revive", "gems", 22000, 2, mode="campaign")
    add("boss_defeated", "", 35000, 3 if retry else 2, mode="campaign")
    add("level_completed", "", 35001, 3 if retry else 2, mode="campaign")
    add("session_ended", "quit", 40000)
    add("session_started", "launch", day=1)
    add("play_pressed", "continue", 3000, day=1)
    add("session_ended", "quit", 10000, day=1)
    add("session_started", "launch", day=31)
    add("export_requested", day=31)
    return rows


def encode(rows):
    return b"".join(json.dumps(r).encode()+b"\n" for r in rows)


def populate(db):
    for i in range(20):
        ingest(db, encode(synthetic(i, "story" if i>=10 else "cinder", i%5 != 0, i%2 == 0)),
               str(TODAY-timedelta(days=2)))


class Study(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.path = Path(tmp.name)/"qa.db"
        self.db = connect(self.path, "synthetic")
        self.addCleanup(self.db.close)

    def test_rollups(self):
        populate(self.db)
        result = report(self.db, TODAY, version="1.0")
        self.assertEqual(result["count"], 20)
        self.assertEqual(result["stats"]["Median duration"], "25.0s")
        self.assertEqual(result["stats"]["Mean duration"], "25.0s")
        self.assertEqual(result["stats"]["Sessions / active player"], "2.00")
        self.assertEqual(result["activity"][0], ("DAU", 0, 0))
        self.assertEqual(len(result["retention"]), 5)
        self.assertIn("20/20", result["retention"][0][3])
        self.assertIn("0/20", result["retention"][0][4])
        self.assertIn("0/20", result["retention"][-1][3])
        for data in result["arms"].values():
            self.assertEqual(data["First catch"], "6.0s · 10/10")
            self.assertIn("8/10", data["Tutorial completed"])
            self.assertIn("5/10", data["First-death retry"])
        self.assertEqual(len(result["stages"]), 2)
        self.assertIn("20/30", result["stages"][0][1])
        self.assertIn("20/20", result["stages"][0][3])
        self.assertEqual(report(self.db, TODAY, version="1.1")["count"], 0)
        early = report(self.db, TODAY-timedelta(days=31), str(TODAY-timedelta(days=32)), arm="cinder")
        self.assertEqual(early["activity"][0], ("DAU", 10, 0))
        self.assertEqual(early["retention"][0][1:3], (0, 0))

    def test_no_imputed_losses(self):
        for i in range(5):
            rows = synthetic(i)
            ingest(self.db, encode(rows[:10]))
        result = report(self.db, TODAY)
        self.assertEqual(result["retention"][0][1:3], (0, 5))
        self.assertEqual(result["retention"][0][3], "Unavailable")
        self.assertEqual(result["arms"]["Cinder first"]["First-death retry"], "Unavailable")
        self.assertEqual(result["stages"][0][1:3], ("Unavailable", 5))
        self.assertIn("directional", rate(0, 10, 1))
        self.assertIn("concerning", rate(0, 500, 1))
        self.assertIn("strong", rate(300, 500, 1))
        self.assertIn("uncertain", rate(20, 50, 1))

    def test_atomic_privacy_schema_expiry(self):
        rows = synthetic(1)
        for bad in (dict(v=2), dict(name="private"), dict(detail="log message"), dict(value=True),
                    dict(version="email"), dict(utc=clock()-46*DAY), dict(source="study"), dict(arm="story"),
                    dict(session="phone"), dict(install="a"*32), dict(kind="location")):
            with self.assertRaises(ValueError):
                ingest(self.db, encode([*rows[:-1], rows[-1] | bad]))
        self.assertEqual(self.db.execute("SELECT count(*) FROM events").fetchone()[0], 0)
        with self.assertRaises(ValueError):
            ingest(self.db, encode(rows[1:]), str(TODAY-timedelta(days=2)))
        self.assertEqual(ingest(self.db, encode(rows)), len(rows))
        self.assertEqual(ingest(self.db, encode(rows)), 0)
        with self.assertRaises(ValueError):
            ingest(self.db, encode([rows[0] | dict(value=1)]))
        with self.assertRaises(ValueError):
            ingest(self.db, encode(rows)[:-1])
        self.assertEqual(withdraw(self.db, rows[0]["install"]), len(rows))
        with self.assertRaises(ValueError):
            ingest(self.db, encode(rows))
        ingest(self.db, encode(synthetic(2)))
        self.db.execute("UPDATE events SET utc=0")
        purge(self.db)
        self.assertFalse(self.db.execute("SELECT 1 FROM events").fetchone())

    def test_small_groups_and_environment_separation(self):
        for i in range(6):
            rows = synthetic(i)
            rows[-1]["best"] = 23 if i==0 else 0
            ingest(self.db, encode(rows))
        result = report(self.db, TODAY)
        self.assertEqual(result["summaries"]["Watch best"], {"Wave 0": 5})
        with self.assertRaises(ValueError):
            connect(self.path, "study")
        with self.assertRaises(ValueError):
            ingest(self.db, encode(synthetic(7)), str(TODAY))

    def test_access(self):
        password = secrets.token_hex()
        app = create_app(self.path, "synthetic")
        app.testing = True
        client = app.test_client()
        def get(path="/"):
            return client.get(path, base_url=HOST)
        def token(path="/"):
            return re.search('name="csrf" value="([^"]+)"', get(path).text)[1]
        def post(path, **fields):
            return client.post(path, data=fields, base_url=HOST)

        self.assertEqual(get().status_code, 302)
        self.assertEqual(client.get("/login", base_url="http://127.0.0.1").status_code, 403)
        self.assertIn(client.get("/login", base_url="https://other.test").status_code, (400, 403))
        self.assertEqual(post("/login", name="local", password=password).status_code, 403)
        for role in ("viewer", "owner"):
            account(self.db, "local", password, role)
            self.assertEqual(get().status_code, 302)
            login = post("/login", csrf=token("/login"), name="local", password=password)
            self.assertEqual(login.status_code, 302)
            for attr in ("Secure", "HttpOnly", "SameSite=Strict"):
                self.assertIn(attr, login.headers["Set-Cookie"])
            page = get()
            self.assertIn("SYNTHETIC ONLY", page.text)
            self.assertIn("no-store", page.headers["Cache-Control"])
            self.assertIn("frame-ancestors 'none'", page.headers["Content-Security-Policy"])
            self.assertEqual(post("/import").status_code, 403)
            self.assertEqual(client.post("/withdraw", base_url=HOST, data=dict(csrf=token()),
                                         headers={"Origin": "https://other.test"}).status_code, 403)
            wanted = 403 if role == "viewer" else 302
            rows = synthetic(40)
            self.assertEqual(post("/import", csrf=token(), journal=(io.BytesIO(encode(rows)), "test")).status_code, wanted)
            self.assertEqual(post("/withdraw", csrf=token(), code=rows[0]["install"], confirm="yes").status_code, wanted)
        populate(self.db)
        page = get()
        self.assertIn("8/10", page.text)
        self.assertNotIn(rows[0]["install"], page.text)
        self.assertEqual(post("/logout", csrf=token()).status_code, 302)
        self.assertEqual(get().status_code, 302)
        for i in range(8):
            self.assertEqual(post("/login", csrf=token("/login"), name="local", password="no").status_code, 200)
        self.assertEqual(post("/login", csrf=token("/login"), name="local", password=password).status_code, 429)


if __name__ == "__main__":
    unittest.main()
