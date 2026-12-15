import { launch, open, show, shot, sleep } from '../lib.mjs';
const b = await launch();
const ctx = await b.newContext({ viewport: { width: 760, height: 360 } });
let p = await open(ctx, '/ch38/', { responses: true }); await sleep(400);
const st = async () => [decodeURIComponent(p.url().replace('http://localhost:5080', '')), await p.textContent('#status'), await p.evaluate(() => Array.from(document.querySelectorAll('#rows tr')).map((r) => r.cells[1]?.textContent).join('、')), await p.evaluate(() => [document.querySelector('table').className, document.querySelector('#error').hidden])];
show('open', await st()); await shot(p, 'ch38-01-打开页面');
await p.selectOption('[name=category]', '探头'); await sleep(400); show('category change', await st());
await p.click('[name=keyword]'); await p.keyboard.type('D', { delay: 50 }); await sleep(100); const mid = await st(); await sleep(600); show('typing', [mid, await st()]);
await p.fill('[name=keyword]', '彩超'); await sleep(700); show('empty', await st()); await shot(p, 'ch38-02-没有结果');
await p.click('#clear'); await sleep(400); show('reset', await st());
await p.goBack(); await sleep(400); show('back', await st());
// 慢网络：拦截，看加载中
await p.route('**/api/products*', async (r) => { await new Promise((x) => setTimeout(x, 800)); await r.continue(); });
await p.selectOption('[name=category]', '主机'); await sleep(200); const loading = await st(); await shot(p, 'ch38-03-加载中'); await sleep(900); show('slow', [loading, await st()]);
await p.unroute('**/api/products*');
// 出错
await p.route('**/api/products*', (r) => r.fulfill({ status: 500, body: 'err' }));
await p.selectOption('[name=category]', '耗材'); await sleep(400); show('500', [await st(), await p.textContent('#errorText')]); await shot(p, 'ch38-04-加载失败');
await p.unroute('**/api/products*');
await p.click('#retry'); await sleep(400); show('retry', await st());
// 快速切换：慢的旧请求不覆盖
await p.route('**/api/products?category=%E6%8E%A2%E5%A4%B4', async (r) => { await new Promise((x) => setTimeout(x, 1000)); await r.continue(); });
await p.selectOption('[name=category]', '探头'); await sleep(100); await p.selectOption('[name=category]', '附件'); await sleep(1300); show('race', await st());
await p.unroute('**/api/products?category=%E6%8E%A2%E5%A4%B4');
// XSS：名称带 HTML
show('xss', await p.evaluate(async () => { const r = await fetch('/api/products', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ code: 'X1', name: '<img src=x onerror=alert(1)>', category: '附件', price: 1 }) }); return r.status; }));
await p.reload(); await sleep(400); show('xss render', [p.flush().filter((x) => x.includes('dialog')), await p.evaluate(() => document.querySelector('#rows tr:last-child td:nth-child(2)').innerHTML)]);
const a = await open(ctx, '/ch38/answers/index.html?keyword=%E6%8E%A2%E5%A4%B4'); await sleep(400);
show('answer', [await a.textContent('#status'), await a.evaluate(() => document.querySelector('#rows tr td:nth-child(2)').innerHTML)]);
await shot(a, 'ch38-05-练习高亮');
await b.close();
