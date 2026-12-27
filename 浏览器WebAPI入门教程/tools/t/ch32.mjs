import { launch, open, show, shot, sleep } from '../lib.mjs';
const b = await launch();
const ctx = await b.newContext({ viewport: { width: 520, height: 260 } });
let p = await open(ctx, '/ch32/'); await sleep(300);
show('first', [await p.inputValue('#pageSize'), await p.isChecked('#dark'), await p.textContent('#visits')]);
await p.selectOption('#pageSize', '50'); await p.check('#dark');
show('stored', await p.evaluate(() => [localStorage.getItem('pageSize'), localStorage.getItem('dark'), typeof localStorage.getItem('dark'), localStorage.length]));
await p.reload(); await sleep(300);
show('after reload', [await p.inputValue('#pageSize'), await p.isChecked('#dark'), await p.textContent('#visits')]);
await shot(p, 'ch32-01-刷新后设置还在');
const p2 = await open(ctx, '/ch32/'); await sleep(300);
show('new tab same origin', [await p2.inputValue('#pageSize'), await p2.textContent('#visits'), await p2.evaluate(() => sessionStorage.length)]);
const p3 = await open(ctx, 'http://localhost:5081/ch32/'); await sleep(300);
show('other origin 5081', [await p3.inputValue('#pageSize'), await p3.isChecked('#dark'), await p3.textContent('#visits')]);
show('types', await p.evaluate(() => {
  const r = {};
  localStorage.setItem('n', 20); r.num = [localStorage.getItem('n'), typeof localStorage.getItem('n')];
  localStorage.setItem('o', { a: 1 }); r.obj = localStorage.getItem('o');
  localStorage.setItem('arr', [1, 2]); r.arr = localStorage.getItem('arr');
  localStorage.setItem('u', undefined); r.undef = localStorage.getItem('u');
  r.missing = localStorage.getItem('nothing');
  r.falseCheck = (localStorage.setItem('f', false), localStorage.getItem('f') ? '当成真' : '当成假');
  r.dotStyle = (localStorage.x = 1, [localStorage.getItem('x'), typeof localStorage.x]);
  r.keys = Object.keys(localStorage).sort().join(',');
  try { localStorage.setItem('big', 'x'.repeat(6 * 1024 * 1024)); r.quota = 'ok'; } catch (e) { r.quota = e.name + ': ' + e.message; }
  try { localStorage.setItem('big', 'x'.repeat(4 * 1024 * 1024)); r.quota4 = 'ok'; localStorage.removeItem('big'); } catch (e) { r.quota4 = e.name; }
  for (const k of ['n', 'o', 'arr', 'u', 'f', 'x']) localStorage.removeItem(k);
  return r;
}));
await p.click('#clear'); await sleep(400);
show('after clear', [await p.inputValue('#pageSize'), await p.isChecked('#dark'), await p.evaluate(() => [localStorage.getItem('pageSize'), localStorage.getItem('visits')])]);
// 新的浏览器上下文（相当于另一个浏览器 / 无痕窗口）
const ctx2 = await b.newContext(); const q = await open(ctx2, '/ch32/'); await sleep(300);
show('fresh context', await q.textContent('#visits'));
// 练习
const a = await open(ctx, '/ch32/answers/notice.html'); await sleep(200);
const n1 = await a.isHidden('#notice'); await a.click('#close'); await a.reload(); await sleep(200); const n2 = await a.isHidden('#notice');
await a.fill('#reason', '医院招标价'); await a.reload(); await sleep(200); const d1 = await a.inputValue('#reason');
const a2 = await open(ctx, '/ch32/answers/notice.html'); await sleep(200); const d2 = await a2.inputValue('#reason');
await a.click('#submit'); await a.reload(); await sleep(200); const d3 = await a.inputValue('#reason');
show('ans', [n1, n2, d1, JSON.stringify(d2), JSON.stringify(d3)]);
await b.close();
