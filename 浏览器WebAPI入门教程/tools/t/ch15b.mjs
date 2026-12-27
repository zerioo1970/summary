import { launch, open } from '../lib.mjs';
const b = await launch(); const p = await open(b, '/ch15/');
await p.click('#row td:first-child');
console.log(await p.evaluate(() => Array.from(document.querySelectorAll('#log li')).map((l) => l.textContent)));
await b.close();
