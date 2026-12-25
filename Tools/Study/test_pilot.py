import csv
import tempfile
import unittest
from pathlib import Path
from pilot import prepare, summary


class Pilot(unittest.TestCase):
    def test_synthetic_assignments(self):
        with tempfile.TemporaryDirectory() as tmp:
            path = Path(tmp)/"sample.csv"
            prepare(path)
            with self.assertRaises(FileExistsError):
                prepare(path)
            with path.open() as source:
                rows = list(csv.DictReader(source))
            self.assertIn("Insufficient", summary(rows))
            for i in range(0,20,4):
                self.assertEqual(len({(x["arm"], x["experience"]) for x in rows[i:i+4]}), 4)
            for arm in ("cinder", "story"):
                for i, r in enumerate(x for x in rows if x["arm"] == arm):
                    r.update(status="assisted" if i==9 else "observed", observation="yes",
                             stop="180", stop_reason="choice", play="10", catch="18", tomorrow_intent="yes",
                             D1=("voluntary" if i<4 else "no_return" if i==4 else "prompted"))
            output = summary(rows)
            self.assertEqual(output.count("D1 voluntary 4/5"), 2)
            self.assertIn("9/10 unassisted", output)
            self.assertIn("8.0s", output)
            rows[0]["observation"] = "no"
            with self.assertRaises(ValueError):
                summary(rows)
