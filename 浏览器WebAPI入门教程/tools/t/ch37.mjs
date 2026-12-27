import { launch, open, show, shot, sleep } from '../lib.mjs';
const b = await launch();
const ctx = await b.newContext({ viewport: { width: 640, height: 300 } });
let p = await open(ctx, '/ch37/'); await sleep(400);
const st = async () => [decodeURIComponent(p.url().replace('http://localhost:5080', '')), await p.evaluate(() => [document.querySelector('[name=keyword]').value, document.querySelector('[name=category]').value, document.querySelector('[name=minPrice]').value].join('|')), await p.textContent('#status'), await p.evaluate(() => Array.from(document.querySelectorAll('#list li')).map((l) => l.textContent.split('：')[0]).join('、')), await p.evaluate(() => history.length)];
show('open', await st());
await p.selectOption('[name=category]', '探头'); await p.click('form button'); await sleep(400); show('category', await st());
await p.fill('[name=minPrice]', '5000'); await p.click('form button'); await sleep(400); show('minPrice', await st());
await p.click('form button'); await sleep(300); show('same again', await st());
await shot(p, 'ch37-01-条件在网址里');
await p.goBack(); await sleep(400); show('back', await st());
await p.goBack(); await sleep(400); show('back2', await st());
await p.goForward(); await sleep(400); show('forward', await st());
await p.reload(); await sleep(400); show('reload', await st());
await p.click('[name=keyword]'); await p.keyboard.type('探头 A', { delay: 80 }); await sleep(700); show('typing', await st());
// 复制链接给同事：新的浏览器环境直接打开
const c2 = await b.newContext(); const q = await open(c2, p.url()); await sleep(400);
show('shared link', [decodeURIComponent(q.url().replace('http://localhost:5080', '')), await q.textContent('#status')]);
// 练习
const a = await open(ctx, '/ch37/answers/paging.html'); await sleep(400);
const pg = async () => [a.url().replace('http://localhost:5080/ch37/answers/paging.html', '') || '(无)', await a.evaluate(() => Array.from(document.querySelectorAll('#list li')).map((l) => l.textContent).join('、')), await a.textContent('#page'), await a.evaluate(() => [prev.disabled, next.disabled])];
const r = [await pg()]; await a.click('#next'); r.push(await pg()); await a.click('#next'); r.push(await pg());
await a.goBack(); await sleep(200); r.push(await pg()); await a.reload(); await sleep(400); r.push(await pg());
await a.goto('http://localhost:5080/ch37/answers/paging.html?page=abc'); await sleep(400); r.push(await pg());
await a.goto('http://localhost:5080/ch37/answers/paging.html?page=9'); await sleep(400); r.push(await pg());
show('paging', r);
await b.close();
