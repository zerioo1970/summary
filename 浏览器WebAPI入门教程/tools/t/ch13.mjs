import { launch, open, show, shot, sleep } from '../lib.mjs';
import fs from 'node:fs';
const W = '/projects/sandbox/.tools/w/WebApiStudy/wwwroot/ch13';
const b = await launch();
let p = await open(b, '/ch13/'); await sleep(200);
await p.click('#submit'); show('click1', [p.flush(), await p.textContent('#count')]);
await p.click('#submit', { modifiers: ['Control'] }); show('ctrl', [p.flush(), await p.textContent('#count')]);
await p.click('#stop'); await p.click('#submit'); show('after stop', [p.flush(), await p.textContent('#count'), await p.textContent('#message')]);
await p.click('#coupon'); await p.click('#coupon'); show('coupon x2', [p.flush(), await p.textContent('#message')]);
await shot(p, 'ch13-01-页面');
// 错误：加了括号
const src = fs.readFileSync(W + '/app.js', 'utf8');
fs.writeFileSync(W + '/tmp1.js', src.replace("submitBtn.addEventListener('click', countClick);", "submitBtn.addEventListener('click', countClick());"));
fs.writeFileSync(W + '/tmp1.html', fs.readFileSync(W + '/index.html', 'utf8').replace('app.js', 'tmp1.js'));
p = await open(b, '/ch13/tmp1.html'); await sleep(200); show('paren load', [p.flush(), await p.textContent('#count')]);
await p.click('#submit'); await p.click('#submit'); show('paren click', [p.flush(), await p.textContent('#count')]);
show('exprs', await p.evaluate(() => {
  const r = {}; const btn = document.querySelector('#stop'); let a = 0, c = 0;
  btn.onclick = () => { a = a + 1; }; btn.onclick = () => { a = a + 10; };
  btn.addEventListener('click', () => { c = c + 1; }); btn.addEventListener('click', () => { c = c + 10; });
  btn.click(); r.onclick = a; r.listener = c;
  let d = 0; btn.addEventListener('click', () => { d++; }); btn.removeEventListener('click', () => { d++; }); btn.click(); r.anonRemove = d;
  let e = 0; const f = () => { e++; }; btn.addEventListener('click', f); btn.addEventListener('click', f); btn.click(); r.sameTwice = e;
  try { btn.addEventListener('clik', () => { r.typo = 'ran'; }); btn.click(); r.typo = r.typo || 'never ran, no error'; } catch (x) { r.typo = x.message; }
  r.typeOf = typeof btn.onclick;
  return r;
}));
fs.unlinkSync(W + '/tmp1.js'); fs.unlinkSync(W + '/tmp1.html');
p = await open(b, '/ch13/answers/confirm.html');
await p.click('#submit'); const m1 = await p.textContent('#message');
await p.click('#submit', { modifiers: ['Shift'] }); const m2 = await p.textContent('#message');
await p.click('#lock'); await p.click('#submit'); const m3 = await p.textContent('#message'); const l1 = await p.textContent('#lock');
await p.click('#lock'); await p.click('#submit'); const m4 = await p.textContent('#message'); const l2 = await p.textContent('#lock');
show('ans', [m1, m2, JSON.stringify(m3), l1, m4, l2]);
await b.close();
