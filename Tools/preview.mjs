import "./prepare-hosting.mjs";
import { createServer } from "node:http";
import { readFileSync, existsSync } from "node:fs";
import { extname } from "node:path";
const types = {
  ".html": "text/html; charset=utf-8",
  ".css": "text/css",
  ".js": "text/javascript",
  ".webp": "image/webp",
  ".svg": "image/svg+xml",
  ".woff2": "font/woff2",
  ".mp4": "video/mp4",
  ".xml": "application/xml",
};
createServer((req, res) => {
  const path = new URL(req.url, "http://localhost").pathname;
  const file =
    path === "/" ? "/index.html" : extname(path) ? path : path + ".html";
  let target = new URL("../hosting-dist" + file, import.meta.url);
  if (!existsSync(target)) {
    target = new URL("../hosting-dist/404.html", import.meta.url);
    res.statusCode = 404;
  }
  res.setHeader(
    "Content-Type",
    types[extname(target.pathname)] || "text/plain",
  );
  res.end(readFileSync(target));
}).listen(3182, "127.0.0.1");
