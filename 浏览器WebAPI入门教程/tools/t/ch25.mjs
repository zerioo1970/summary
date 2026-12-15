import { launch, open, show, shot, sleep } from '../lib.mjs';
import { execSync } from 'node:child_process';
import fs from 'node:fs';
const W = '/projects/sandbox/.tools/w/WebApiStudy/wwwroot/ch25';
console.log(execSync("curl -s -i http://localhost:5080/api/error | head -12").toString());
const b = await launch();
let p = await open(b, '/ch25/', { viewport: { width: 640, height: 200 } }); await sleep(300);
for (const u of ['/api/products/2', '/api/products/99', '/api/error', 'http://localhost:5999/api/products']) {
  await p.click(`button[data-url="${u}"]`); await sleep(500);
  show(u, [await p.textContent('#message'), p.flush()]);
  if (u === '/api/error') await shot(p, 'ch25-01-500错误');
}
// 不判断 ok 的版本
const src = fs.readFileSync(W + '/app.js', 'utf8');
fs.writeFileSync(W + '/tmp.js', src.replace("  if (!response.ok) {\n    throw new Error('请求失败，状态码 ' + response.status);\n  }\n", ''));
fs.writeFileSync(W + '/tmp.html', fs.readFileSync(W + '/index.html', 'utf8').replace('app.js', 'tmp.js'));
p = await open(b, '/ch25/tmp.html'); await sleep(300);
for (const u of ['/api/products/99', '/api/error']) { await p.click(`button[data-url="${u}"]`); await sleep(500); show('no ok ' + u, [await p.textContent('#message'), p.flush()]); }
show('500 headers', await p.evaluate(async () => { const r = await fetch('/api/error'); return [r.status, r.ok, r.headers.get('content-type'), (await r.text()).slice(0, 120)]; }));
show('404 html', await p.evaluate(async () => { const r = await fetch('/ch25/none.html'); return [r.status, r.ok, r.headers.get('content-type')]; }));
// JSON 解析 HTML 页面
show('json of html', await p.evaluate(async () => { try { await (await fetch('/ch25/index.html')).json(); } catch (e) { return e.name + ': ' + e.message; } }));
fs.unlinkSync(W + '/tmp.js'); fs.unlinkSync(W + '/tmp.html');
p = await open(b, '/ch25/answers/retry.html');
await p.click('#show'); await sleep(300); const r1 = [await p.textContent('#message'), await p.evaluate(() => retry.hidden)];
await p.fill('#id', '3'); await p.click('#show'); await sleep(300); const r2 = await p.textContent('#message');
show('retry', [r1, r2]);
await b.close();
