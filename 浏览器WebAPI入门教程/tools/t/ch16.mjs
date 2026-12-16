import { launch, open, show, shot, sleep } from '../lib.mjs';
import fs from 'node:fs';
const W = '/projects/sandbox/.tools/w/WebApiStudy/wwwroot/ch16';
const b = await launch();
const V = { viewport: { width: 560, height: 300 } };
let p = await open(b, '/ch16/', V); await sleep(200);
const rows = () => p.evaluate(() => Array.from(document.querySelectorAll('#rows tr')).map((r) => r.dataset.id + ':' + r.cells[0].textContent + '|' + r.cells[1].textContent).concat(message.textContent));
await p.click('#rows tr[data-id="1"] [data-action="raise"]'); show('raise1', await rows());
await p.click('#add'); show('add', await rows());
await p.click('#rows tr[data-id="4"] [data-action="raise"]'); show('raise new', await rows());
await p.click('#rows tr[data-id="2"] [data-action="delete"]'); show('del2', await rows());
await p.click('#rows tr[data-id="3"] td:first-child'); show('click blank', await rows());
await shot(p, 'ch16-01-操作后');
show('listeners', await p.evaluate(() => document.querySelectorAll('#rows button').length));
// 错误版：dataset 字符串没转数字
fs.writeFileSync(W + '/tmp.js', fs.readFileSync(W + '/app.js', 'utf8').replace("const id = Number(btn.closest('tr').dataset.id);", "const id = btn.closest('tr').dataset.id;"));
fs.writeFileSync(W + '/tmp.html', fs.readFileSync(W + '/index.html', 'utf8').replace('app.js', 'tmp.js'));
p = await open(b, '/ch16/tmp.html'); await sleep(200);
await p.click('#rows tr[data-id="1"] [data-action="raise"]'); show('string id', p.flush());
// 错误版：不判断 null
fs.writeFileSync(W + '/tmp.js', fs.readFileSync(W + '/app.js', 'utf8').replace("  if (btn === null) {\n    return;\n  }\n", ''));
p = await open(b, '/ch16/tmp.html'); await sleep(200);
await p.click('#rows tr[data-id="1"] td:first-child'); show('no null check', p.flush());
// 错误版：用 target 不用 closest，按钮里有 span
fs.unlinkSync(W + '/tmp.js'); fs.unlinkSync(W + '/tmp.html');
p = await open(b, '/ch16/answers/todo.html');
const items = () => p.evaluate(() => Array.from(document.querySelectorAll('#todos li')).map((l) => l.dataset.id + ':' + l.querySelector('.text').textContent + (l.classList.contains('done') ? '(完成)' : '')));
show('t init', await items());
await p.click('#todos li[data-id="1"] .text'); show('t toggle1', await items());
await p.fill('#text', '提交主机 B 申请'); await p.click('#add'); show('t add', await items());
await p.click('#todos li[data-id="3"] .text'); show('t toggle new', await items());
await p.click('#todos li[data-id="2"] button'); show('t del2', await items());
await b.close();
