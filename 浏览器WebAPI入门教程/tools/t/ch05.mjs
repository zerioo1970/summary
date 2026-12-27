import { launch, open, show, shot, sleep } from '../lib.mjs';
const b = await launch();
let p = await open(b, '/ch05/'); await sleep(200);
show('console', p.flush());
await shot(p, 'ch05-01-打折前');
await p.click('#discount');
show('after1', await p.evaluate(() => Array.from(document.querySelectorAll('.price')).map((c) => c.textContent)));
await p.click('#discount');
show('after2', await p.evaluate(() => Array.from(document.querySelectorAll('.price')).map((c) => c.textContent)));
await shot(p, 'ch05-02-打折两次后');
const exprs = [
  "document.querySelectorAll('.price')",
  "document.querySelectorAll('.price').map((c) => c.textContent)",
  "document.querySelectorAll('.none').length",
  "document.querySelector('.none')",
  "Array.from(document.querySelectorAll('.price')).map((c) => c.textContent)",
  "document.querySelector('.price').textContent + 1",
  "Number(document.querySelector('.price').textContent) + 1",
  "Number('3,800')",
  "Number('')",
  "(() => { const s = document.querySelectorAll('tbody tr'); const l = document.getElementsByClassName('price'); const tr = document.createElement('tr'); tr.innerHTML = '<td class=\"price\">1</td>'; document.querySelector('tbody').append(tr); const r = [s.length, document.querySelectorAll('tbody tr').length, l.length]; tr.remove(); return r; })()",
  "document.querySelectorAll('.price')[5]",
];
for (const e of exprs) {
  const r = await p.evaluate((e) => { try { const v = eval(e); if (v === null) return 'null'; if (v === undefined) return 'undefined'; if (v instanceof NodeList) return 'NodeList(' + v.length + ')'; return JSON.stringify(v); } catch (x) { return x.name + ': ' + x.message; } }, e);
  console.log(e, ' ⇒ ', r);
}
p = await open(b, '/ch05/answers/rank.html'); await sleep(200);
show('ans', await p.evaluate(() => [Array.from(document.querySelectorAll('tbody td:first-child')).map((c) => c.textContent), document.querySelector('#expensive').textContent])); show('log', p.flush());
await b.close();
