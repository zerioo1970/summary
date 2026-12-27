import { launch, open, show, shot, sleep } from '../lib.mjs';
import fs from 'node:fs';
const W = '/projects/sandbox/.tools/w/WebApiStudy/wwwroot/ch07';
const b = await launch();
const V = { viewport: { width: 560, height: 300 } };
let p = await open(b, '/ch07/', V); await sleep(200); show('read', p.flush());
show('innerText', await p.evaluate(() => [document.querySelector('#note').innerText]));
await p.click('#byText'); show('text', [await p.evaluate(() => [output.textContent, output.innerHTML, output.children.length])]);
await shot(p, 'ch07-01-textContent显示');
await p.click('#byHtml'); show('html', [await p.evaluate(() => [output.textContent, output.innerHTML, output.children.length])]);
await shot(p, 'ch07-02-innerHTML显示');
const atk = `<img src="x" onerror="alert('你的登录信息被偷走了：' + document.cookie)">`;
await p.fill('#input', atk); await p.click('#byText'); await sleep(300); show('atk text', [p.flush(), await p.evaluate(() => output.innerHTML)]);
await p.click('#byHtml'); await sleep(500); show('atk html', [p.flush(), await p.evaluate(() => output.innerHTML)]);
await p.fill('#input', `<script>alert('script 标签')</script>`); await p.click('#byHtml'); await sleep(500); show('script', [p.flush(), await p.evaluate(() => output.innerHTML)]);
show('set', await p.evaluate(() => { const n = document.querySelector('#note'); n.textContent = '新的 <i>说明</i>'; return [n.innerHTML, n.children.length]; }));
show('num', await p.evaluate(() => { output.textContent = 3800; return [typeof output.textContent, output.textContent]; }));
show('clear', await p.evaluate(() => { output.textContent = ''; return [output.childNodes.length]; }));
// 练习 2
fs.writeFileSync(W + '/answers/tmp-unsafe.html', fs.readFileSync(W + '/answers/comments.html', 'utf8').replace('comments.js', 'comments-unsafe.js'));
for (const f of ['tmp-unsafe.html', 'comments.html']) {
  p = await open(b, '/ch07/answers/' + f);
  await p.fill('#comment', '同意，<b>请尽快</b>'); await p.click('#add');
  await p.fill('#comment', atk); await p.click('#add'); await sleep(500);
  show(f, [p.flush(), await p.evaluate(() => list.innerHTML), await p.evaluate(() => list.textContent)]);
  if (f === 'comments.html') await shot(p, 'ch07-03-练习2修复后');
}
fs.unlinkSync(W + '/answers/tmp-unsafe.html');
await b.close();
