import { copyFileSync, cpSync, mkdirSync, rmSync } from "node:fs";

const site = new URL("../Website/", import.meta.url);
const policy = new URL(
  "../Documentation/PlayStore/privacy-policy.html",
  import.meta.url,
);
const output = new URL("../hosting-dist/", import.meta.url);
const gameDirectory = new URL("ember-keep/", output);

rmSync(output, { force: true, recursive: true });
cpSync(site, output, { recursive: true });
mkdirSync(gameDirectory, { recursive: true });
copyFileSync(policy, new URL("privacy-policy.html", gameDirectory));

// Keep the published site static. Only these two explicit release states can
// expose the production URL, after operations has verified the deployment.
import { readFileSync, writeFileSync } from "node:fs";
const origin = "https://littlehavocgames.com";
const state = process.env.SPRINGS_STATE || "Public Beta";
if (
  !["Coming Soon", "Private Playtest", "Public Beta", "Available Now"].includes(
    state,
  )
)
  throw Error("Unknown SPRINGS_STATE");
const live = ["Public Beta", "Available Now"].includes(state);
const game = "https://squeak.littlehavocgames.com/";
const playAttrs = `href="${game}" target="_blank" rel="noopener noreferrer" aria-label="Play Squeak Springs (opens in a new tab)"`;
const playButton = `<a class="cta" ${playAttrs}>Play now <b aria-hidden="true">↗</b></a>`;
const pages = [
  [
    "",
    "Little Havoc Games | Small games. Big chaos.",
    "Meet a fox with an egg cannon and four competitive capybaras. Explore Ember Keep and Squeak Springs.",
  ],
  [
    "games/squeak-springs",
    "Squeak Springs",
    "Hold to inhale, aim and release to hug rubber ducks with up to three friends.",
  ],
  [
    "games/ember-keep",
    "Ember Keep: Shattered Sky",
    "Defend a floating keep with an egg cannon and a reflecting shield.",
  ],
  [
    "about",
    "About the studio",
    "The independent studio behind Ember Keep and Squeak Springs.",
  ],
  [
    "privacy-policy",
    "Studio privacy",
    "How our site works and where to find game privacy information.",
  ],
  [
    "squeak-springs/privacy-policy",
    "Squeak Springs privacy",
    "Learn how device progress, multiplayer and optional measurement work.",
  ],
  ["contact", "Contact the studio", "Send feedback or get help with a game."],
  ["404", "Page not found", "Return to Little Havoc Games."],
];
const mark =
  '<a class="wordmark" href="/"><img src="/assets/havoc.svg" width="56" height="50" alt=""><span>Little Havoc<small>Games</small></span></a>';
const baths = [
  "Maple Springs",
  "Snowfall Springs",
  "Sakura Springs",
  "Firefly Grotto",
]
  .map(
    (name, i) =>
      '<figure><img loading="lazy" alt="" width="360" height="268" src="/assets/springs/' +
      ["maple", "snow", "sakura", "grotto"][i] +
      '.webp"><figcaption><strong>' +
      name +
      "</strong>" +
      [
        "Classic, steady water",
        "Watch for slippery ice",
        "Aim across petal currents",
        "Chase the star duck",
      ][i] +
      "</figcaption></figure>",
  )
  .join("");
const ducks = [119, 286, 170, 216, 328, 0]
  .map(
    (v, i) =>
      '<i style="filter:hue-rotate(' +
      v +
      "deg);animation-delay:-" +
      i / 4 +
      's"></i>',
  )
  .join("");
const write = (name, body) => writeFileSync(new URL(name, output), body);
for (const [path, heading, desc] of pages) {
  const file = (path || "index") + ".html";
  let body = readFileSync(new URL(file, site), "utf8");
  const url = origin + "/" + path,
    title = heading + (path ? " | Little Havoc Games" : "");
  const img =
    origin +
    "/assets/" +
    (path.includes("squeak") ? "springs/solo.webp" : "ember-keep-key-art.webp");
  const schema = path.startsWith("games/")
    ? {
        "@type": "VideoGame",
        name: heading,
        gamePlatform: path.includes("ember") ? "Android" : "Web browser",
        publisher: { "@type": "Organization", name: "Little Havoc Games" },
      }
    : {
        "@type": "Organization",
        name: "Little Havoc Games",
        logo: origin + "/assets/havoc.svg",
      };
  const meta = `<link rel="canonical" href="${url}">
 <link rel="icon" href="/assets/havoc.svg">
 <meta property="og:type" content="website"><meta property="og:url" content="${url}">
 <meta property="og:title" content="${title}"><meta property="og:description" content="${desc}"><meta property="og:image" content="${img}">
 <meta name="twitter:card" content="summary_large_image">
 <script type="application/ld+json">${JSON.stringify({ "@context": "https://schema.org", ...schema, url: schemeURL() })}</script>`;
  function schemeURL() {
    return path.startsWith("games/") ? url : origin;
  }
  if (path === "games/ember-keep") {
    body = body
      .replace(
        /  <meta property="og:type"[\s\S]*?(?=  <link rel="stylesheet")/,
        meta,
      )
      .replace(
        "The independent studio behind Ember Keep: Shattered Sky.",
        '<a href="/">Discover both games at Little Havoc Games</a>',
      )
      .replace(
        '    <section id="screenshots"',
        `    <section class="wrap" id="watch"><h2>Watch Pip in action</h2>
    <video controls preload="none" playsinline poster="/assets/cinder.webp" style="width:100%;aspect-ratio:16/9;margin:2rem auto" src="/assets/duels.mp4" aria-label="Practice and the five dragon attacks"></video>
    <p>Android 8+ · ARM64 · Test APK · Play in landscape</p><a class="button" href="https://github.com/i-am-jyotirmaya/ember-keep/releases/download/v1.0.0/Emberkeep-Engagement.apk">Download Android test build ↓</a></section>
    <section id="screenshots"`,
      );
    write(file, body);
    continue;
  }
  body = body
    .replaceAll("{{STATE}}", state)
    .replace(
      "{{SPRINGS_LINK}}",
      live
        ? playAttrs
        : 'href="/games/squeak-springs" aria-label="Explore Squeak Springs"',
    )
    .replace(
      "{{SPRINGS_TITLE}}",
      live ? "Play Squeak Springs" : "Squeak Springs",
    )
    .replace(
      "{{SPRINGS_ACTIONS}}",
      live
        ? `<div class="play-actions">${playButton}<a href="/games/squeak-springs">Game details →</a></div>`
        : '<a class="cta" href="/games/squeak-springs">Explore the springs <b>→</b></a>',
    )
    .replace("{{BATHS}}", baths)
    .replace("{{DUCKS}}", ducks)
    .replace(
      "{{PLAY}}",
      live
        ? `<div class="play-actions">${playButton}<a class="qr" ${playAttrs}><img width="111" height="111" src="/assets/springs/play.svg" alt="Scan to play Squeak Springs"></a></div>`
        : '<a class="cta" href="#how">Watch gameplay ↓</a>',
    );
  write(
    file,
    `<!DOCTYPE html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
 <title>${title}</title><meta name="description" content="${desc}"><meta name="theme-color" content="#180f29">
 ${meta}<link rel="preload" href="/assets/lilita-one.woff2" as="font" type="font/woff2" crossorigin><link rel="stylesheet" href="/studio.css"><script defer src="/motion.js"></script></head>
 <body><a class="skip" href="#main">Skip to content</a><header class="mast">${mark}<nav aria-label="Main"><a href="/#games">Games</a><a href="/about">About</a><a href="/contact">Contact</a></nav></header>
 <main id="main">${body}</main>
 <footer class="foot" id="studio">${mark}<div class="links"><a href="/contact">Contact</a><a href="/privacy-policy">Privacy</a><a href="/ember-keep/privacy-policy">Ember Keep privacy</a><a href="/squeak-springs/privacy-policy">Springs privacy</a></div><p>© 2026 Little Havoc Games</p></footer></body></html>`,
  );
}
if (!live) rmSync(new URL("assets/springs/play.svg", output));
write(
  "robots.txt",
  "User-agent: *\nAllow: /\nSitemap: " + origin + "/sitemap.xml\n",
);
write(
  "sitemap.xml",
  '<?xml version="1.0" encoding="UTF-8"?><urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">' +
    [...pages.map(([p]) => p), "ember-keep/privacy-policy"]
      .filter((p) => p !== "404")
      .map((p) => "<url><loc>" + origin + "/" + p + "</loc></url>")
      .join("") +
    "</urlset>",
);
