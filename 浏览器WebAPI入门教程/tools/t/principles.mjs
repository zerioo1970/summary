import { launch, open, show, sleep } from '../lib.mjs';
const b = await launch();
let p = await open(b, '/tmpx/order.html'); await sleep(300); show('order', p.flush());
p = await open(b, '/tmpx/mod.html'); await sleep(300); show('module once', p.flush());
for (let i = 0; i < 3; i++) { p = await open(b, '/tmpx/async.html'); await sleep(800); show('async ' + i, p.flush()); }
p = await open(b, '/tmpx/layout.html'); await sleep(1500); show('layout', await p.evaluate(() => window.result));
p = await open(b, '/tmpx/layout.html'); await sleep(1500); show('layout2', await p.evaluate(() => window.result));
show('utf8', await p.evaluate(() => ['探', 'A', '#', ' ', '探头 A'].map((s) => s + ' → [' + Array.from(new TextEncoder().encode(s)).map((x) => x.toString(16).toUpperCase().padStart(2, '0')).join(' ') + '] → ' + encodeURIComponent(s))));
await b.close();
