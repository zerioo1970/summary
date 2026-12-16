import { launch, IMG } from '../lib.mjs';
import fs from 'node:fs';
const dir = '/projects/sandbox/.tools/fig/src';
const only = process.argv[2];
const b = await launch();
const p = await b.newPage({ viewport: { width: 904, height: 400 }, deviceScaleFactor: 2 });
for (const f of fs.readdirSync(dir).filter((x) => x.endsWith('.html') && (!only || x.startsWith(only)))) {
  await p.goto('file://' + dir + '/' + f); await p.evaluate(() => document.fonts.ready);
  await p.locator('body').screenshot({ path: IMG + '/' + f.replace('.html', '.png') });
  console.log('ok', f);
}
await b.close();
