import { launch, open, show, sleep } from '../lib.mjs';
const b = await launch();
for (const u of ['/ch10/layout.html', '/ch20/order.html', '/ch31/once/']) { const p = await open(b, u); await sleep(1500); show(u, p.flush()); }
await b.close();
