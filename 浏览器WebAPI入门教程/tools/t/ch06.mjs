import { launch, open, show, sleep } from '../lib.mjs';
import fs from 'node:fs';
const W = '/projects/sandbox/.tools/w/WebApiStudy/wwwroot/ch06';
const b = await launch();
let p = await open(b, '/ch06/'); await sleep(200); show('index', p.flush());
await p.click('#btn'); show('click', [await p.textContent('#price'), p.flush()]);
p.on('pageerror', (e) => console.log('STACK', e.stack));
const exprs = [
  "document.querySelector('#tip').textContent",
  "document.querySelector('#tip').textContent = 'a'",
  "document.querySelector('#tip')?.textContent",
  "document.querySelector('#tip')?.textContent ?? '无'",
  "document.querySelector('#title')?.textContent ?? '无'",
  "document.querySelector('#tip')?.textContent || '无'",
  "'' ?? '无'",
  "'' || '无'",
  "undefined.textContent",
];
for (const e of exprs) {
  const r = await p.evaluate((e) => { try { const v = eval(e); return v === undefined ? 'undefined' : JSON.stringify(v); } catch (x) { return x.name + ': ' + x.message; } }, e);
  console.log(e, ' ⇒ ', r);
}
show('syntax', await p.evaluate(() => { try { eval("document.querySelector('#tip')?.textContent = 'a'"); } catch (x) { return x.name + ': ' + x.message; } }));
// mustFind 写错选择器
fs.writeFileSync(W + '/tmp-must.js', fs.readFileSync(W + '/app.js', 'utf8').replace("mustFind('#btn')", "mustFind('#button')"));
fs.writeFileSync(W + '/tmp-must.html', fs.readFileSync(W + '/index.html', 'utf8').replace('app.js', 'tmp-must.js'));
p = await open(b, '/ch06/tmp-must.html'); await sleep(200); show('must bad', p.flush());
// 不用 mustFind 写错
fs.writeFileSync(W + '/tmp-plain.js', fs.readFileSync(W + '/app.js', 'utf8').replace("mustFind('#btn')", "document.querySelector('#button')"));
fs.writeFileSync(W + '/tmp-plain.html', fs.readFileSync(W + '/index.html', 'utf8').replace('app.js', 'tmp-plain.js'));
p = await open(b, '/ch06/tmp-plain.html'); p.on('pageerror', (e) => console.log('STACK', e.stack)); await sleep(200); show('plain bad', p.flush());
// 练习
p = await open(b, '/ch06/answers/bug.html'); p.on('pageerror', (e) => console.log('STACK', e.stack)); await sleep(200); await p.click('#btn'); await sleep(100); show('bug', p.flush());
fs.writeFileSync(W + '/answers/tmp-bugfixed.html', fs.readFileSync(W + '/answers/bug.html', 'utf8').replace('bug.js', 'bug-fixed.js'));
p = await open(b, '/ch06/answers/tmp-bugfixed.html'); await sleep(200); await p.click('#btn'); show('bugfixed', [await p.textContent('.stock'), p.flush()]);
p = await open(b, '/ch06/answers/tip.html'); await sleep(200); show('tip', p.flush()); await p.click('#btn'); show('tip click', [await p.textContent('#tip'), await p.textContent('#price')]);
for (const f of fs.readdirSync(W)) if (f.startsWith('tmp-')) fs.unlinkSync(W + '/' + f);
fs.unlinkSync(W + '/answers/tmp-bugfixed.html');
await b.close();
