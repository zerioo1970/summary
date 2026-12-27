import { launch, open, show, shot, sleep } from '../lib.mjs';
import fs from 'node:fs';
const W = '/projects/sandbox/.tools/w/WebApiStudy/wwwroot/ch24';
const b = await launch();
let p = await open(b, '/ch24/', { viewport: { width: 520, height: 260 }, responses: true }); await sleep(600);
show('console', p.flush()); show('status', await p.textContent('#status')); await shot(p, 'ch24-01-加载完成');
show('exprs', await p.evaluate(async () => {
  const r = {}; const res = await fetch('/api/products'); r.type = String(res); r.ok = res.ok; r.status = res.status; r.statusText = res.statusText; r.url = res.url;
  const pr = fetch('/api/products/2'); r.fetchReturns = String(pr); const res2 = await pr; const j = res2.json(); r.jsonReturns = String(j); r.obj = await j;
  const res3 = await fetch('/api/products/2'); await res3.json(); try { await res3.json(); } catch (e) { r.twice = e.name + ': ' + e.message; }
  const res4 = await fetch('/api/products/2'); r.text = await res4.text();
  return r;
}));
const src = fs.readFileSync(W + '/app.js', 'utf8');
const variants = { rel: src.replace("fetch('/api/products')", "fetch('api/products')"), nojsonawait: src.replace('const products = await response.json();', 'const products = response.json();'), noawait: src.replace("const response = await fetch('/api/products');", "const response = fetch('/api/products');") };
for (const [k, v] of Object.entries(variants)) {
  fs.writeFileSync(W + '/tmp.js', v); fs.writeFileSync(W + '/tmp.html', fs.readFileSync(W + '/index.html', 'utf8').replace('app.js', 'tmp.js'));
  p = await open(b, '/ch24/tmp.html', { responses: true }); await sleep(600); show(k, [p.flush(), await p.textContent('#status')]);
}
fs.unlinkSync(W + '/tmp.js'); fs.unlinkSync(W + '/tmp.html');
p = await open(b, '/ch24/answers/detail.html'); await sleep(500);
await p.click('#show'); await sleep(300);
show('ans', [await p.textContent('#detail'), await p.evaluate(() => Array.from(list.children).map((l) => l.textContent)), await p.textContent('#time')]);
await b.close();
