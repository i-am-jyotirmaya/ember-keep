"""Run locally with a private directory and a loopback TLS certificate."""
import argparse
from collections import deque
from datetime import datetime, timedelta, timezone, date
from functools import wraps
from getpass import getpass
import hmac
import re
import secrets
import sqlite3
import time

from flask import Flask, abort, g, redirect, render_template, request, session, url_for, flash
from werkzeug.security import check_password_hash, generate_password_hash

from metrics import report, ARM
from store import connect, ingest, withdraw, purge, MAX_FILE


def account(db, name, password, role):
    if not (re.fullmatch(r"[a-zA-Z0-9_-]{2,32}", name) and role in ("owner", "viewer") and 14 <= len(password) <= 200):
        raise ValueError("Use a short account alias and a 14–200 character password.")
    with db:
        db.execute("INSERT OR REPLACE INTO users VALUES(?,?,?,?)",
                   (name, generate_password_hash(password), role, secrets.token_hex()))


def create_app(path, source="study"):
    app = Flask(__name__, static_folder=None)
    app.config.update(SECRET_KEY=secrets.token_bytes(32), SESSION_COOKIE_NAME="__Host-ember",
                      SESSION_COOKIE_SECURE=True, SESSION_COOKIE_SAMESITE="Strict", SESSION_COOKIE_HTTPONLY=True,
                      PERMANENT_SESSION_LIFETIME=timedelta(minutes=20), SESSION_REFRESH_EACH_REQUEST=False,
                      MAX_CONTENT_LENGTH=MAX_FILE+16384, TRUSTED_HOSTS=["127.0.0.1"])
    failures = deque(maxlen=8)
    dummy = generate_password_hash(secrets.token_urlsafe())

    @app.before_request
    def protect():
        if not request.is_secure or request.remote_addr != "127.0.0.1" or request.host.split(":")[0] != "127.0.0.1":
            abort(403)
        if request.method == "POST":
            if not session.get("csrf") or not hmac.compare_digest(
                    session["csrf"].encode(), request.form.get("csrf", "").encode()):
                abort(403)
            if request.origin and request.origin != request.host_url.rstrip("/"):
                abort(403)
        g.db = connect(path, source)
        if request.endpoint == "login":
            return
        user = g.db.execute("SELECT role,revision FROM users WHERE name=?", (session.get("name"),)).fetchone()
        if not user or user[1] != session.get("rev") or session.get("expires", 0) <= time.time():
            session.clear()
            return redirect(url_for("login"))
        g.role = user[0]

    @app.teardown_request
    def close(_):
        if hasattr(g, "db"):
            g.db.close()

    @app.after_request
    def headers(response):
        response.headers.update({
            "Cache-Control": "no-store", "X-Frame-Options": "DENY", "Referrer-Policy": "no-referrer",
            "X-Content-Type-Options": "nosniff",
            "Content-Security-Policy": "default-src 'none'; style-src 'nonce-"+g.get("nonce", "")+
                                       "'; frame-ancestors 'none'; base-uri 'none'; form-action 'self'"})
        return response

    @app.context_processor
    def common():
        g.nonce = secrets.token_hex()
        return dict(nonce=g.nonce, csrf=session.setdefault("csrf", secrets.token_urlsafe()), synthetic=source=="synthetic")

    def owner(fn):
        @wraps(fn)
        def check(*args, **kwargs):
            if g.role != "owner":
                abort(403)
            return fn(*args, **kwargs)
        return check

    @app.route("/login", methods=["GET", "POST"])
    def login():
        if request.method == "POST":
            if len(failures) == 8 and failures[0] > time.monotonic()-300:
                abort(429)
            name = request.form.get("name", "")
            user = g.db.execute("SELECT password,revision FROM users WHERE name=?", (name,)).fetchone()
            if check_password_hash(user[0] if user else dummy, request.form.get("password", "")[:201]) and user:
                session.clear()
                session.permanent = True
                session.update(name=name, rev=user[1], expires=time.time()+1200)
                failures.clear()
                return redirect("/")
            failures.append(time.monotonic())
            flash("Sign-in failed.")
        return render_template("login.html")

    @app.post("/logout")
    def logout():
        session.clear()
        return redirect("/login")

    @app.get("/")
    def home():
        today = datetime.now(timezone.utc).date()
        try:
            cutoff = date.fromisoformat(request.args.get("until") or str(today))
            cohort = request.args.get("cohort", "")
            if cutoff > today or (cohort and date.fromisoformat(cohort)>cutoff):
                abort(400)
        except ValueError:
            abort(400)
        arm = request.args.get("arm", "")
        if arm and arm not in ARM:
            abort(400)
        data = report(g.db, cutoff, cohort, request.args.get("version", ""), arm)
        return render_template("dashboard.html", data=data, labels=ARM, cutoff=cutoff, today=today, cohort=cohort)

    @app.post("/import")
    @owner
    def upload():
        try:
            added = ingest(g.db, request.files["journal"].read(MAX_FILE+1), request.form.get("through",""))
            flash(f"Import complete. {added} new records.")
        except (ValueError, RecursionError, sqlite3.IntegrityError):
            flash("File or coverage rejected. No events imported.")
        return redirect("/")

    @app.post("/withdraw")
    @owner
    def erase():
        if request.form.get("confirm") != "yes":
            abort(400)
        try:
            withdraw(g.db, request.form.get("code", ""))
            flash("Deletion processed. Reimport blocked.")
        except ValueError:
            flash("Check the deletion code.")
        return redirect("/")

    return app


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--db", default="~/.emberkeep-study/pilot.db")
    parser.add_argument("--synthetic", action="store_true", help="Separate synthetic-only database")
    actions = parser.add_subparsers(dest="cmd", required=True)
    provision = actions.add_parser("user")
    provision.add_argument("name")
    provision.add_argument("role", choices=["owner", "viewer"])
    actions.add_parser("purge")
    serve = actions.add_parser("serve")
    serve.add_argument("cert")
    serve.add_argument("key")
    args = parser.parse_args()
    source = "synthetic" if args.synthetic else "study"
    db = connect(args.db, source)
    try:
        if args.cmd == "user":
            password = getpass("Password (14+ characters) ")
            if getpass("Repeat password ") != password:
                raise SystemExit("Passwords differ.")
            account(db, args.name, password, args.role)
        elif args.cmd == "purge":
            purge(db)
        elif not db.execute("SELECT 1 FROM users").fetchone():
            raise SystemExit("Provision a local account first.")
    finally:
        db.close()
    if args.cmd == "serve":
        create_app(args.db, source).run(host="127.0.0.1", port=8443, debug=False, threaded=False,
                                        use_reloader=False, ssl_context=(args.cert, args.key))


if __name__ == "__main__":
    main()
