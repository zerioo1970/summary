import { launch, open, show, shot, sleep } from '../lib.mjs';
const b = await launch();
let p = await open(b, '/ch04/', { viewport: { width: 560, height: 300 } }); await sleep(200);
show('console', p.flush());
await shot(p, 'ch04-01-页面');
const exprs = [
  "document.querySelector('title')",
  "document.querySelector('price')",
  "document.querySelector('.price').textContent",
  "document.querySelector('.btn.primary').textContent",
  "document.querySelector('.btn .primary')",
  "document.querySelector('table > tr')",
  "document.querySelector('tbody > tr').dataset.code",
  "document.querySelector('tr[data-code=\"C001\"] .price').textContent",
  "document.querySelector('#products td:nth-child(2)').textContent",
  "document.querySelector('.')",
  "document.querySelector('#1001')",
  "document.querySelector('[data-code=C001]').dataset.code",
  "document.getElementById('#title')",
  "document.querySelector('input[name=\"keyword\"]').placeholder",
];
for (const e of exprs) {
  const r = await p.evaluate((e) => { try { const v = eval(e); return v === null ? 'null' : (v && v.outerHTML) ? v.outerHTML : JSON.stringify(v); } catch (x) { return x.name + ': ' + x.message; } }, e);
  console.log(e, ' ⇒ ', r);
}
p = await open(b, '/ch04/answers/discontinued.html'); await sleep(200);
show('ans2', await p.textContent('.discontinued .name')); show('log', p.flush());
await b.close();
