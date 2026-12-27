import { launch, open, show, shot, sleep } from '../lib.mjs';
const b = await launch();
const ctx = await b.newContext({ viewport: { width: 640, height: 260 } });
let p = await open(ctx, '/ch33/'); await sleep(400);
const st = async () => [await p.textContent('#saved'), await p.evaluate(() => Array.from(document.querySelectorAll('#list li')).map((l) => l.textContent).join('；'))];
show('first', await st());
await p.fill('[name=keyword]', '探头'); await p.check('[name=onlyCheap]'); await p.click('form button'); await sleep(300);
show('saved', await st());
await p.reload(); await sleep(400);
show('reload', [await st(), await p.evaluate(() => [document.querySelector('[name=keyword]').value, document.querySelector('[name=onlyCheap]').checked])]);
await shot(p, 'ch33-01-刷新后条件还在');
// 改坏数据
for (const [label, val] of [['坏 JSON', '{keyword:探头'], ['数字', '123'], ['null 字符串', 'null'], ['旧版本缺字段', '{"keyword":"主机"}']]) {
  await p.evaluate((v) => localStorage.setItem('ch33.query', v), val);
  await p.reload(); await sleep(400);
  show(label, [p.flush(), await p.evaluate(() => [document.querySelector('[name=keyword]').value, document.querySelector('[name=category]').value, document.querySelector('[name=onlyCheap]').checked]), (await st())[1]]);
}
show('json', await p.evaluate(() => {
  const r = {};
  r.stringify = JSON.stringify({ name: '探头 A', price: 3800, onSale: true, tags: ['新品'], note: undefined, at: new Date(Date.UTC(2026, 11, 15, 8, 0, 0)), bad: NaN });
  const back = JSON.parse(r.stringify); r.atType = typeof back.at; r.hasNote = 'note' in back; r.bad = back.bad;
  try { JSON.parse('{keyword:探头'); } catch (e) { r.parseErr = e.name + ': ' + e.message; }
  try { JSON.parse(undefined); } catch (e) { r.parseUndef = e.name + ': ' + e.message; }
  r.parseNull = JSON.parse(null);
  r.pretty = JSON.stringify({ a: 1, b: [1, 2] }, null, 2);
  const d = { a: 1, b: 2 }; const s = { b: 20, c: 30 }; r.spread = JSON.stringify({ ...d, ...s }); r.spread2 = JSON.stringify({ ...s, ...d });
  const o = { x: { y: 1 } }; const c = { ...o }; c.x.y = 2; r.shallow = o.x.y;
  return r;
}));
p = await open(ctx, '/ch33/answers/columns.html'); await sleep(200);
const cols = () => p.evaluate(() => Array.from(document.querySelectorAll('#head th')).map((t) => t.textContent).join(','));
const c1 = await cols();
await p.uncheck('#checks label:nth-child(3) input'); await p.uncheck('#checks label:nth-child(1) input');
const c2 = [await cols(), await p.evaluate(() => localStorage.getItem('ch33.columns'))];
await p.reload(); await sleep(200); const c3 = await cols();
show('columns', [c1, c2, c3]);
await b.close();
