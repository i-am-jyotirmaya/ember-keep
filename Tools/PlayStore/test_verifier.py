"""Offline checks. Google Play and Unity sign-in are replaced with local fixtures."""
import hashlib
import os
import tempfile
import unittest
from concurrent.futures import ThreadPoolExecutor
from contextlib import closing
from unittest.mock import patch

import verifier as v


class InventoryTests(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        env = patch.dict(os.environ, KEEPER_DB=os.path.join(folder.name, "test.sqlite"))
        env.start()
        self.addCleanup(env.stop)
        v.app.testing = True
        self.results = {}
        self.finished = []

        def mock_play(product, token, finish=""):
            if finish:
                self.finished.append((token, finish))
                return {}
            return dict(purchaseState=0, quantity=1, productId=product,
                        obfuscatedExternalAccountId=hashlib.sha256(b"pilot").hexdigest(),
                        consumptionState=0, acknowledgementState=0) | self.results.get(token, {})

        play = patch.object(v, "play", side_effect=mock_play)
        self.play = play.start()
        self.addCleanup(play.stop)
        self.auth = patch.object(v, "authenticate", return_value="pilot")
        self.authenticate = self.auth.start()
        self.addCleanup(self.auth.stop)

    def post(self, code=200, **data):
        response = v.app.test_client().post("/inventory", json=data)
        self.assertEqual(response.status_code, code)
        return response.get_json()

    def test_authorization_required(self):
        self.auth.stop()
        self.post(401)

    def test_reject_invalid_order(self):
        self.post(400, product="bad", token="unknown")
        for key, value in [("purchaseState", 1), ("purchaseState", 2), ("quantity", 2),
                           ("consumptionState", 1), ("obfuscatedExternalAccountId", "other"),
                           ("productId", "other")]:
            self.results["bad"] = {key: value}
            self.post(403, product="emberkeep.revive_supplies", token="bad")
        self.play.side_effect = RuntimeError("network unavailable")
        self.post(503, product="emberkeep.guardian_shield", token="new")
        self.assertEqual(self.post()["version"], 1)

    def test_grant_restore_and_repeat(self):
        for product, flag in v.permanent.items():
            self.assertTrue(self.post(product=product, token=product)[flag])
            self.assertTrue(self.post(product=product, token=product)[flag])
        state = self.post()
        self.assertEqual(state["version"], 1+len(v.permanent))
        self.assertTrue(all(state[flag] for flag in v.permanent.values()))
        self.post(403, product="emberkeep.guardian_shield", token="emberkeep.guardian_bundle")
        self.authenticate.return_value = "other"
        self.assertEqual(self.post()["version"], 1)

    def test_concurrent_purchase_and_spend_retries(self):
        with ThreadPoolExecutor(5) as pool:
            grant = dict(product="emberkeep.revive_supplies", token="three")
            orders = list(pool.map(lambda _: self.post(**grant), range(10)))
            self.assertTrue(all(item["diamonds"] == 9 for item in orders))
            spend = dict(player="pilot", operation="a"*32, gear=-1, rank=0, diamonds=3)
            states = list(pool.map(lambda _: self.post(**spend), range(10)))
            self.assertTrue(all(item["diamonds"] == 6 for item in states))
        self.post(409, **(spend | {"rank": 1}))
        self.post(**(spend | {"operation": "b"*32}))
        self.post(**(spend | {"operation": "c"*32}))
        self.post(409, **(spend | {"operation": "d"*32}))
        self.assertEqual(self.post(**grant)["diamonds"], 0)

    def test_legacy_recovery_and_partial_spend(self):
        import json
        self.post(product="emberkeep.revive_supplies", token="old")
        old = dict(player="pilot", operation="a"*32, gear=-1, rank=0)
        with closing(v.connect()) as db:
            db.execute("INSERT INTO spends VALUES(?,?,?,?,?,?,?,?)",
                       ("pilot", old["operation"], json.dumps(old, sort_keys=True), 0, 0, 1, -1, 0))
        self.assertEqual(self.post(**old, diamonds=0)["diamonds"], 6)
        old["operation"] = "b"*32
        self.post(409, **old)
        for amount in (-1, True, 1.5):
            self.post(400, **old, diamonds=amount)
        self.assertEqual(self.post(**old, diamonds=2)["diamonds"], 4)
        self.assertEqual(self.post()["diamonds"], 4)
        self.post(409, **old, diamonds=1)
        self.results["old"] = {"purchaseState": 1}
        self.assertEqual(v.app.test_cli_runner().invoke(args=["reconcile"]).exit_code, 0)
        self.assertEqual(self.post()["diamonds"], 0)

    def test_remove_ads_refund(self):
        self.assertTrue(self.post(product="emberkeep.remove_ads", token="quiet")["removeAds"])
        self.results["quiet"] = {"purchaseState": 1}
        self.assertEqual(v.app.test_cli_runner().invoke(args=["reconcile"]).exit_code, 0)
        self.assertFalse(self.post().get("removeAds"))

    def test_materials(self):
        self.post(product="emberkeep.forge_materials", token="ore")
        craft = dict(player="pilot", operation="a"*32, gear=0, rank=1, earnedGold=20, earnedOre=1)
        self.post(**craft)
        result = self.post(**craft)
        self.assertEqual((result["gold"], result["ore"], result["crafted"][0]), (500, 13, 1))
        self.post(409, **(craft | {"operation": "b"*32}))
        self.post(400, **(craft | {"operation": [7]}))
        self.post(400, **(craft | {"operation": "b"*32, "gear": 6}))

    def test_interrupted_confirmation_and_refund(self):
        self.post(product="emberkeep.forge_materials", token="materials")
        self.post(product="emberkeep.founders_forge", token="gear")
        with closing(v.connect()) as db:
            db.execute("UPDATE orders SET received=0")
        runner = v.app.test_cli_runner()
        self.assertEqual(runner.invoke(args=["reconcile"]).exit_code, 0)
        self.assertCountEqual(self.finished, [("materials", "consume"), ("gear", "acknowledge")])
        self.results = {token: {"purchaseState": 1} for token in ("gear", "materials")}
        self.assertEqual(runner.invoke(args=["reconcile"]).exit_code, 0)
        state = self.post()
        self.assertEqual(state["gold"], 0)
        self.assertFalse(state.get("mortar"))
        self.post(403, product="emberkeep.founders_forge", token="gear")


if __name__ == "__main__":
    unittest.main()
