import { launch, open, show, shot, sleep } from '../lib.mjs';
const b = await launch();
const ctx = await b.newContext({ viewport: { width: 640, height: 460 } });
let p = await open(ctx, '/ch35/index.html?keyword=%E6%8E%A2%E5%A4%B4#result'); await sleep(300);
show('parts', await p.evaluate(() => Array.from(document.querySelectorAll('#parts tr')).map((r) => r.cells[0].textContent + ' = ' + r.cells[1].textContent)));
show('log', await p.textContent('#log')); await shot(p, 'ch35-01-网址的各个部分');
await p.evaluate(() => { window.__mark = 'still here'; });
await p.click('#hash'); await sleep(200); show('hash', [await p.textContent('#log'), p.url(), await p.evaluate(() => window.__mark)]);
await p.click('#reload'); await sleep(400); show('reload', [await p.evaluate(() => String(window.__mark)), p.url()]);
await p.click('#assign'); await sleep(500); show('assign', [p.url(), await p.textContent('#info'), await p.evaluate(() => history.length)]);
await p.goBack(); await sleep(400); show('back after assign', p.url());
await p.click('#replace'); await sleep(500); show('replace', [p.url(), await p.evaluate(() => history.length)]);
await p.goBack(); await sleep(400); show('back after replace', p.url());
// 新页面单独测 replace
const q = await open(ctx, '/ch23/'); await sleep(200); await q.goto('http://localhost:5080/ch35/'); await sleep(300);
await q.click('#replace'); await sleep(400); await q.goBack(); await sleep(400); show('replace then back', q.url());
show('href set', await q.evaluate(() => [location.href === location.toString(), String(location)]));
// 练习
const c2 = await b.newContext();
let a = await open(c2, '/ch35/answers/goto.html'); await sleep(800); show('not logged in', a.url());
await a.click('#login button'); await sleep(300);
await a.goto('http://localhost:5080/ch35/answers/goto.html'); await sleep(500);
await a.click('#list li:nth-child(2) button'); await sleep(500); show('detail', [a.url(), await a.textContent('#info')]);
await a.goBack(); await sleep(400); show('back', a.url());
await b.close();
