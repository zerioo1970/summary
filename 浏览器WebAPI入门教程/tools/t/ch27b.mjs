import { launch, open, show, sleep } from '../lib.mjs';
const b = await launch(); const p = await open(b, '/ch27/answers/raise.html'); await sleep(400);
await p.route('**/api/products/2', async (r) => { await new Promise((x) => setTimeout(x, 500)); await r.continue(); });
await p.click('#list li[data-id="2"] button'); await sleep(100);
const mid = await p.evaluate(() => { const b = document.querySelector('#list li[data-id="2"] button'); return [b.disabled, b.textContent]; });
await sleep(900);
show('raise', [mid, await p.textContent('#message'), await p.evaluate(() => Array.from(list.children).map((l) => l.firstChild.textContent))]);
await b.close();
