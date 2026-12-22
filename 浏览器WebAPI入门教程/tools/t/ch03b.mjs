import { launch, open, show, sleep } from '../lib.mjs';
const b = await launch();
const p = await open(b, '/ch03/'); await sleep(200);
show('r', await p.evaluate(() => { const r = {}; for (const n of ['priceText', 'btn', 'price', 'title']) { try { r[n] = String(eval(n)); } catch (e) { r[n] = e.name + ': ' + e.message; } } return r; }));
const q = await open(b, '/ch02/'); show('ch02 products', await q.evaluate(() => typeof products + ' / window.products=' + typeof window.products));
await b.close();
