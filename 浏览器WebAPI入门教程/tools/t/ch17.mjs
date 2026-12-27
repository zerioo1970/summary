import { launch, open, show, shot, sleep } from '../lib.mjs';
import fs from 'node:fs';
const W = '/projects/sandbox/.tools/w/WebApiStudy/wwwroot/ch17';
const b = await launch();
let p = await open(b, '/ch17/'); await sleep(200);
await p.fill('#keyword', '探头'); await p.selectOption('#category', '探头');
await p.click('form button:not([type])'); await sleep(200);
show('submit click', [p.url(), await p.textContent('#result')]);
await p.fill('#keyword', '主机 B'); await p.press('#keyword', 'Enter'); await sleep(200);
show('submit enter', [p.url(), await p.textContent('#result')]);
await p.click('#clear'); show('clear', [p.url(), await p.evaluate(() => [keyword.value, category.value])]);
await p.click('#help'); await sleep(200); show('help', [p.url(), await p.textContent('#result')]);
await p.click('#rows tr:nth-child(1) td:first-child'); show('row', await p.textContent('#detail'));
await p.click('#more'); show('menu open', await p.evaluate(() => menu.hidden));
await p.click('#rows tr:nth-child(2) .delete'); show('delete', [await p.textContent('#detail'), await p.evaluate(() => [rows.children.length, menu.hidden])]);
await p.click('#more'); await p.click('h1'); show('menu close outside', await p.evaluate(() => menu.hidden));
// 不阻止默认行为
const src = fs.readFileSync(W + '/app.js', 'utf8');
fs.writeFileSync(W + '/tmp1.js', src.replace("  event.preventDefault();\n  result.textContent = '查询：", "  result.textContent = '查询："));
fs.writeFileSync(W + '/tmp1.html', fs.readFileSync(W + '/index.html', 'utf8').replace('app.js', 'tmp1.js'));
p = await open(b, '/ch17/tmp1.html', { responses: true }); await sleep(200); p.flush();
await p.fill('#keyword', '探头'); await p.selectOption('#category', '探头');
await p.click('form button:not([type])'); await sleep(500);
show('no prevent', [decodeURIComponent(p.url()), p.url(), await p.textContent('#result'), await p.inputValue('#keyword'), p.flush()]);
// 清空按钮去掉 type=button
fs.writeFileSync(W + '/tmp2.html', fs.readFileSync(W + '/index.html', 'utf8').replace('<button type="button" id="clear">', '<button id="clear">'));
p = await open(b, '/ch17/tmp2.html'); await sleep(200);
await p.fill('#keyword', '探头'); await p.click('#clear'); await sleep(200);
show('clear no type', [p.url(), await p.textContent('#result')]);
// 链接不阻止
fs.writeFileSync(W + '/tmp3.js', src.replace("  event.preventDefault();\n  result.textContent = '查询说明", "  result.textContent = '查询说明"));
fs.writeFileSync(W + '/tmp3.html', fs.readFileSync(W + '/index.html', 'utf8').replace('app.js', 'tmp3.js'));
p = await open(b, '/ch17/tmp3.html', { responses: true }); await sleep(200); p.flush();
await p.click('#help'); await sleep(400); show('link no prevent', [p.url(), p.flush()]);
// stopPropagation 版本
fs.writeFileSync(W + '/tmp4.js', src.replace("    if (event.target.closest('button') !== null) {\n      return;\n    }\n", '').replace("  btn.addEventListener('click', () => {\n    const row", "  btn.addEventListener('click', (event) => {\n    event.stopPropagation();\n    const row"));
fs.writeFileSync(W + '/tmp4.html', fs.readFileSync(W + '/index.html', 'utf8').replace('app.js', 'tmp4.js'));
p = await open(b, '/ch17/tmp4.html'); await sleep(200);
await p.click('#more'); await p.click('#rows tr:nth-child(1) .delete');
show('stopProp', [await p.textContent('#detail'), await p.evaluate(() => menu.hidden)]);
// 什么都不处理版本：删除也显示详情
fs.writeFileSync(W + '/tmp5.js', src.replace("    if (event.target.closest('button') !== null) {\n      return;\n    }\n", ''));
fs.writeFileSync(W + '/tmp5.html', fs.readFileSync(W + '/index.html', 'utf8').replace('app.js', 'tmp5.js'));
p = await open(b, '/ch17/tmp5.html'); await sleep(200);
await p.click('#rows tr:nth-child(1) .delete'); show('no filter', await p.textContent('#detail'));
show('defaultPrevented', await p.evaluate(() => { const r = []; const f = document.querySelector('#search'); f.addEventListener('submit', (e) => { e.preventDefault(); r.push(e.defaultPrevented); }); f.requestSubmit(); return r; }));
for (const f of fs.readdirSync(W)) if (f.startsWith('tmp')) fs.unlinkSync(W + '/' + f);
p = await open(b, '/ch17/answers/login.html');
await p.click('#login button:not([type])'); const m1 = await p.textContent('#message');
await p.fill('#user', ' 10086 '); await p.fill('#password', 'abc'); await p.press('#password', 'Enter'); await sleep(100); const m2 = await p.textContent('#message');
await p.click('#show'); const t1 = await p.evaluate(() => password.type); const u1 = p.url();
await p.click('#forgot'); await sleep(200);
show('login', [m1, m2, t1, u1, p.url(), await p.textContent('#message')]);
await b.close();
