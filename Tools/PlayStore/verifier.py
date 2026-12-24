"""Emberkeep's Google Play fulfillment endpoint. Run behind HTTPS with a durable SQLite volume."""
import hashlib
import json
import os
import re
import sqlite3
import time
from contextlib import closing
from urllib.parse import quote

import google.auth
import jwt
import requests
from flask import Flask, abort, jsonify, request
from google.auth.exceptions import GoogleAuthError
from google.auth.transport.requests import AuthorizedSession

app = Flask(__name__)
app.config["MAX_CONTENT_LENGTH"] = 16384
issuer = "https://player-auth.services.api.unity.com"
keys = jwt.PyJWKClient(issuer + "/.well-known/jwks.json", lifespan=28800, timeout=5)
project = os.environ.get("UNITY_PROJECT_ID", "f74af204-050d-46b0-9d68-292df8a745c2")
package = os.environ.get("PLAY_PACKAGE", "com.littlehavocgames.emberkeep")
permanent = {
    "emberkeep.founders_forge": "mortar",
    "emberkeep.guardian_shield": "shield",
    "emberkeep.guardian_bundle": "guardian",
    "emberkeep.keeper_pass_s1": "pass",
    "emberkeep.remove_ads": "removeAds",
}
supplies = {"emberkeep.revive_supplies": (0, 0, 3), "emberkeep.forge_materials": (600, 14, 0)}


def authenticate():
    header = request.headers.get("Authorization", "")
    if not header.startswith("Bearer "):
        abort(401)
    token = header[7:]
    try:
        key = keys.get_signing_key_from_jwt(token)
        claims = jwt.decode(token, key.key, algorithms=["RS256"], issuer=issuer,
                            options={"require": ["sub", "project_id", "exp", "nbf", "iss"]})
    except jwt.PyJWTError:
        abort(401)
    if claims["project_id"] != project or not claims["sub"]:
        abort(403)
    return claims["sub"]


def connect():
    db = sqlite3.connect(os.environ["KEEPER_DB"], timeout=8, isolation_level=None)
    db.row_factory = sqlite3.Row
    db.executescript("""
        CREATE TABLE IF NOT EXISTS orders(
            token TEXT PRIMARY KEY, player TEXT NOT NULL, product TEXT NOT NULL,
            received INTEGER NOT NULL, revoked INTEGER DEFAULT 0);
        CREATE INDEX IF NOT EXISTS owner ON orders(player);
        CREATE TABLE IF NOT EXISTS spends(
            player TEXT NOT NULL, operation TEXT NOT NULL, request TEXT NOT NULL,
            gold INTEGER, ore INTEGER, tokens INTEGER, gear INTEGER, rank INTEGER,
            PRIMARY KEY(player,operation));
    """)
    return db


def play(product, token, finish=""):
    credentials, _ = google.auth.default(scopes=["https://www.googleapis.com/auth/androidpublisher"])
    url = (f"https://androidpublisher.googleapis.com/androidpublisher/v3/applications/{package}"
           f"/purchases/products/{product}/tokens/{quote(token, safe='')}")
    with AuthorizedSession(credentials) as session:
        if finish:
            response = session.post(url + ":" + finish, json={}, timeout=8)
        else:
            response = session.get(url, timeout=8)
        if response.status_code == 404 or response.status_code == 410:
            return None
        if not response.ok:
            raise RuntimeError("Play lookup failed")
        return {} if finish else response.json()


def valid(result, product, player):
    return (result and result.get("purchaseState") == 0 and result.get("quantity", 1) == 1
            and result.get("productId", product) == product
            and result.get("obfuscatedExternalAccountId") == hashlib.sha256(player.encode()).hexdigest())


def snapshot(db, player):
    state = dict(player=player, version=1, gold=0, ore=0, tokens=0, crafted=[0]*6)
    for row in db.execute("SELECT product, revoked FROM orders WHERE player=?", (player,)):
        state["version"] += 1 + row["revoked"]
        if row["revoked"]:
            continue
        product = row["product"]
        if product in permanent:
            state[permanent[product]] = True
        else:
            for name, amount in zip(("gold", "ore", "tokens"), supplies[product]):
                state[name] += amount
    for row in db.execute("SELECT * FROM spends WHERE player=?", (player,)):
        state["version"] += 1
        for name in ("gold", "ore", "tokens"):
            state[name] -= row[name]
        if row["gear"] >= 0:
            slot = row["gear"]
            state["crafted"][slot] = max(state["crafted"][slot], row["rank"])
    # Project the historical ledger into diamonds on every read. Never mutate
    # old transactions or create a second grant when a device restores them.
    state["diamonds"] = state.pop("tokens") * 3
    for row in db.execute("SELECT request FROM spends WHERE player=? AND gear=-2", (player,)):
        state["diamonds"] -= json.loads(row["request"])["diamonds"]
    # A reversal can put the account in debt. Apply future grants to the debt first.
    for name in ("gold", "ore", "diamonds"):
        state[name] = max(0, state[name])
    return state


def spend(db, player, body):
    operation = body["operation"]
    if (body.get("player") != player or not isinstance(operation, str)
            or not re.fullmatch("[0-9a-f]{32}", operation)):
        abort(400)
    # Old Unity clients did not serialize the new zero-valued field.
    diamonds = body.get("diamonds", 0)
    if type(diamonds) is not int or not 0 <= diamonds <= 2147483647:
        abort(400)
    if not diamonds:
        body.pop("diamonds", None)
    encoded = json.dumps(body, sort_keys=True)
    previous = db.execute("SELECT request FROM spends WHERE player=? AND operation=?",
                          (player, operation)).fetchone()
    if previous:
        if previous["request"] != encoded:
            abort(409)
        return
    balance = snapshot(db, player)
    gear, rank = body.get("gear"), body.get("rank")
    if type(gear) is not int or type(rank) is not int:
        abort(400)
    gold = ore = tokens = 0
    if gear == -1 and rank == 0:
        if not diamonds:
            # Already committed legacy operations returned above. A fresh
            # legacy debit must never take diamonds away from a new client.
            abort(409)
        gear = -2
    else:
        if diamonds:
            abort(400)
        earned = body.get("earnedGold"), body.get("earnedOre")
        if any(type(v) is not int or v < 0 for v in (gear, rank, *earned)):
            abort(400)
        if gear >= 6 or not 1 <= rank <= (2 if gear == 5 else 3):
            abort(400)
        if balance["crafted"][gear] >= rank:
            abort(409)
        gold = 120 + 220*(rank - 1) - earned[0]
        ore = 2 + 5*(rank - 1) - earned[1]
        if min(gold, ore) < 0 or gold + ore == 0:
            abort(400)
    if gold > balance["gold"] or ore > balance["ore"] or diamonds > balance["diamonds"]:
        abort(409)
    db.execute("INSERT INTO spends VALUES(?,?,?,?,?,?,?,?)",
               (player, operation, encoded, gold, ore, tokens, gear, rank))


@app.post("/inventory")
def inventory():
    player = authenticate()
    body = request.get_json()
    if not isinstance(body, dict):
        abort(400)
    token, product = body.get("token"), body.get("product")
    if token or product:
        if not isinstance(product, str) or product not in permanent and product not in supplies:
            abort(400)
        if not isinstance(token, str) or not token or body.get("operation"):
            abort(400)
        try:
            result = play(product, token)
        except (requests.RequestException, GoogleAuthError, RuntimeError, ValueError):
            abort(503)
        if not valid(result, product, player):
            abort(403)
    with closing(connect()) as db:
        db.execute("BEGIN IMMEDIATE")
        if token:
            row = db.execute("SELECT * FROM orders WHERE token=?", (token,)).fetchone()
            if row:
                if row["revoked"] or row["player"] != player or row["product"] != product:
                    abort(403)
            elif result.get("consumptionState", 0) == 1:
                abort(403)
            else:
                db.execute("INSERT INTO orders(token,player,product,received) VALUES(?,?,?,?)",
                           (token, player, product, int(time.time())))
        elif body.get("operation"):
            spend(db, player, body)
        state = snapshot(db, player)
        db.commit()
    return jsonify(state)


@app.cli.command("reconcile")
def reconcile():
    """Run periodically. Finish interrupted checkouts and remove voided grants."""
    failures = 0
    with closing(connect()) as db:
        rows = db.execute("SELECT * FROM orders WHERE revoked=0").fetchall()
        for row in rows:
            product, token = row["product"], row["token"]
            try:
                result = play(product, token)
                if result and result.get("purchaseState") == 1:
                    db.execute("UPDATE orders SET revoked=1 WHERE token=?", (token,))
                elif valid(result, product, row["player"]) and time.time()-row["received"] > 3600:
                    if product in supplies and result.get("consumptionState") == 0:
                        play(product, token, "consume")
                    elif product in permanent and result.get("acknowledgementState") == 0:
                        play(product, token, "acknowledge")
                elif not result:
                    failures += 1
            except (requests.RequestException, GoogleAuthError, RuntimeError, ValueError):
                failures += 1
    if failures:
        raise RuntimeError(f"{failures} orders need another lookup")
