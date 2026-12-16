import { launch, open, show, shot, sleep } from '../lib.mjs';
const b = await launch();
const V = { viewport: { width: 620, height: 260 } };
let p = await open(b, '/ch10/', V); await sleep(200);
await p.click('#add');
await p.fill('#name', '主机 B'); await p.fill('#price', '52000'); await p.click('#add');
await p.fill('#name', '<b>耗材</b> C'); await p.fill('#price', '120'); await p.click('#add');
show('rows', await p.evaluate(() => rows.innerHTML));
await shot(p, 'ch10-01-添加三行');
await p.click('tbody tr:nth-child(2) button');
show('after delete', await p.evaluate(() => Array.from(document.querySelectorAll('#rows tr td:first-child')).map((c) => c.textContent)));
await p.click('#clear'); show('clear', await p.evaluate(() => [rows.children.length, rows.innerHTML]));
show('exprs', await p.evaluate(() => {
  const r = {}; const t = document.querySelector('#rows');
  const li = document.createElement('td'); li.textContent = '新建的'; r.notInPage = [li.isConnected, document.body.textContent.includes('新建的')];
  ['A', 'B', 'C'].forEach((n) => { const tr = document.createElement('tr'); tr.textContent = n; t.append(tr); });
  const first = t.firstElementChild; t.append(first); r.moved = [t.children.length, t.textContent];
  t.prepend('文字'); r.prependText = [t.childNodes.length, t.children.length, t.firstChild.nodeName];
  t.firstChild.remove();
  const x = document.createElement('tr'); x.textContent = 'X'; t.children[0].after(x); r.after = t.textContent;
  const y = document.createElement('tr'); y.textContent = 'Y'; t.children[0].before(y); r.before = t.textContent;
  t.append('<b>粗</b>'); r.appendHtmlStr = [t.lastChild.nodeName, t.lastChild.textContent]; t.lastChild.remove();
  const n1 = document.createElement('tr'); n1.textContent = '1'; const n2 = document.createElement('tr'); n2.textContent = '2';
  t.replaceChildren(n1, n2); r.replace = t.textContent;
  // 动态列表删除
  t.replaceChildren(); for (const n of ['a', 'b', 'c', 'd']) { const tr = document.createElement('tr'); tr.className = 'old'; tr.textContent = n; t.append(tr); }
  const live = t.getElementsByClassName('old'); for (let i = 0; i < live.length; i++) live[i].remove(); r.liveLeft = t.textContent;
  t.replaceChildren(); for (const n of ['a', 'b', 'c', 'd']) { const tr = document.createElement('tr'); tr.className = 'old'; tr.textContent = n; t.append(tr); }
  for (const e of t.querySelectorAll('.old')) e.remove(); r.staticLeft = JSON.stringify(t.textContent);
  try { document.createElement('<tr>'); } catch (e) { r.badCreate = e.name + ': ' + e.message; }
  return r;
}));
p = await open(b, '/ch10/answers/top.html'); await sleep(100);
await p.click('#todos li:nth-child(3) .top');
show('top', await p.evaluate(() => Array.from(document.querySelectorAll('#todos li')).map((l) => l.firstChild.textContent.trim())));
await p.fill('#comment', '同意，<b>请尽快</b>'); await p.click('#addComment');
await p.fill('#comment', `<img src="x" onerror="alert(1)">`); await p.click('#addComment'); await sleep(300);
show('comments', [p.flush(), await p.evaluate(() => list.innerHTML)]);
await b.close();
