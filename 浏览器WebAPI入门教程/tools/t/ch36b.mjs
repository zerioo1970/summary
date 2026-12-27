import { launch, open, show, sleep } from '../lib.mjs';
const b = await launch(); const p = await open(b, '/ch36/', { responses: true }); await sleep(400);
await p.click('a[href="/ch36/products"]'); await sleep(400); p.flush();
await p.reload(); await sleep(400); show('no fallback refresh', [p.url(), p.flush(), (await p.content()).slice(0, 80)]);
await b.close();
