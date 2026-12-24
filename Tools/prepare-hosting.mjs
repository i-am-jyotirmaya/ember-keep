import { copyFileSync, cpSync, mkdirSync, rmSync } from 'node:fs';

const site = new URL('../Website/', import.meta.url);
const policy = new URL('../Documentation/PlayStore/privacy-policy.html', import.meta.url);
const output = new URL('../hosting-dist/', import.meta.url);
const gameDirectory = new URL('ember-keep/', output);

rmSync(output, { force: true, recursive: true });
cpSync(site, output, { recursive: true });
mkdirSync(gameDirectory, { recursive: true });
copyFileSync(policy, new URL('privacy-policy.html', gameDirectory));
