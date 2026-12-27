import assert from "node:assert/strict";
import { execFileSync } from "node:child_process";
import { readFileSync, existsSync } from "node:fs";
const read = (file) => readFileSync("hosting-dist/" + file, "utf8");
for (const state of [
  "Coming Soon",
  "Available Now",
  "Public Beta",
  "Private Playtest",
]) {
  execFileSync(process.execPath, ["Tools/prepare-hosting.mjs"], {
    env: { ...process.env, SPRINGS_STATE: state },
  });
  const live = ["Public Beta", "Available Now"].includes(state);
  const springs = read("games/squeak-springs.html");
  const game = "https://squeak.littlehavocgames.com/";
  for (const html of [read("index.html"), springs]) {
    const links = [...html.matchAll(/<a [^>]+>/g)]
      .map(([a]) => a)
      .filter((a) => a.includes(`href="${game}"`));
    assert.equal(links.length, live ? 2 : 0);
    for (const link of links) {
      assert.match(link, /target="_blank"/);
      assert.match(link, /rel="noopener noreferrer"/);
      assert.match(link, /opens in a new tab/);
    }
    assert.doesNotMatch(
      html,
      /https?:\/\/(?:[\d.]+\/|springs\.littlehavocgames\.com)/,
    );
  }
  assert.match(read("index.html"), /href="\/games\/squeak-springs"/);
  assert.equal(existsSync("hosting-dist/assets/springs/play.svg"), live);
  assert.equal(
    read("ember-keep/privacy-policy.html"),
    readFileSync("Documentation/PlayStore/privacy-policy.html", "utf8"),
  );
  assert.ok(read("games/ember-keep.html").includes("Emberkeep-Engagement.apk"));
  const routes = [...read("sitemap.xml").matchAll(/<loc>(.*?)<\/loc>/g)].map(
    (m) => new URL(m[1]).pathname,
  );
  assert.equal(routes.length, 8);
  for (const path of routes) {
    const page = read(path === "/" ? "index.html" : path.slice(1) + ".html");
    assert.match(page, /<h1/);
    assert.ok(!page.includes("{{"));
    for (const [, asset] of page.matchAll(/(?:href|src)="(\/assets\/[^"]+)"/g))
      assert.ok(existsSync("hosting-dist" + asset), asset);
  }
  console.log("PASS", state);
}
execFileSync(process.execPath, ["Tools/prepare-hosting.mjs"]);
