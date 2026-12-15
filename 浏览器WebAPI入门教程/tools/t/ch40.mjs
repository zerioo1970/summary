import { launch, open, show, shot, sleep } from '../lib.mjs';
import { execSync } from 'node:child_process';
console.log(execSync("curl -s 'http://localhost:5080/api/products/paged?page=2&pageSize=2'; echo; curl -s 'http://localhost:5080/api/products/paged?pageSize=999' | head -c 120; echo").toString());
const b = await launch();
const ctx = await b.newContext({ viewport: { width: 860, height: 380 } });
let p = await open(ctx, '/ch40/'); await sleep(500);
const st = async () => [decodeURIComponent(p.url().replace('http://localhost:5080', '')), await p.evaluate(() => Array.from(document.querySelectorAll('#rows tr')).map((r) => r.cells[1]?.textContent).join('、')), await p.evaluate(() => document.querySelector('.pager').textContent.replace(/\s+/g, ' ').trim()), await p.evaluate(() => [prev.disabled, next.disabled, document.querySelector('#pageSize').value])];
show('open', await st()); await shot(p, 'ch40-01-第1页');
await p.click('#next'); await sleep(400); show('next', await st());
await p.goBack(); await sleep(400); show('back', await st());
await p.selectOption('#pageSize', '2'); await sleep(400); show('pageSize 2', [await st(), await p.evaluate(() => localStorage.getItem('ch40.settings'))]);
await p.click('#next'); await p.waitForTimeout(400); await p.click('#next'); await sleep(400); show('page3 size2', await st());
await shot(p, 'ch40-02-每页2条第3页');
// 删除最后一页最后一条
await p.click('#rows tr:last-child [data-action=delete]'); await sleep(800); show('delete last', [await p.textContent('#message'), await st()]);
// 查询条件变化回到第 1 页
await p.selectOption('#search [name=category]', '探头'); await sleep(400); show('category', await st());
// 关掉再打开：恢复上次条件和每页条数
await p.close();
p = await open(ctx, '/ch40/'); await sleep(500); show('reopen', [await st(), await p.evaluate(() => history.length)]);
// 带条件的链接优先
p = await open(ctx, '/ch40/?category=%E4%B8%BB%E6%9C%BA'); await sleep(500); show('link wins', await st());
// 清空条件后再打开：不恢复
await p.click('#clear'); await sleep(400); await p.close();
p = await open(ctx, '/ch40/'); await sleep(500); show('after clear reopen', [await st(), await p.evaluate(() => localStorage.getItem('ch40.settings'))]);
// 坏的页码
p = await open(ctx, '/ch40/?page=abc'); await sleep(500); show('bad page', await st());
p = await open(ctx, '/ch40/?page=9'); await sleep(800); show('page too big', await st());
await b.close();
