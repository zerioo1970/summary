import { launch, open, show, shot, sleep } from '../lib.mjs';
import fs from 'node:fs';
const W = '/projects/sandbox/.tools/w/WebApiStudy/wwwroot/ch36';
const b = await launch();
const ctx = await b.newContext({ viewport: { width: 520, height: 300 } });
let p = await open(ctx, '/ch36/', { responses: true }); await sleep(400);
const st = async () => [p.url().replace('http://localhost:5080', ''), await p.evaluate(() => document.querySelector('#view').textContent.replace(/\s+/g, ' ').trim()), await p.textContent('#log')];
show('home', await st()); p.flush();
await p.evaluate(() => { window.__alive = 1; });
await p.click('a[href="/ch36/products"]'); await sleep(400); show('products', [await st(), p.flush()]);
await p.click('a[href="/ch36/products/2"]'); await sleep(400); show('detail', await st()); await shot(p, 'ch36-01-详情页');
show('no reload', await p.evaluate(() => window.__alive));
await p.goBack(); await sleep(400); show('back', await st());
await p.goBack(); await sleep(400); show('back2', await st());
await p.goForward(); await sleep(400); show('forward', await st());
// 刷新 /ch36/products/2
await p.goto('http://localhost:5080/ch36/products/2'); await sleep(400); show('refresh deep', [await st(), p.flush()]);
await p.goto('http://localhost:5080/ch36/xyz'); await sleep(400); show('unknown', await st());
await p.goto('http://localhost:5080/ch36/products/99'); await sleep(400); show('99', await st());
show('pushState', await p.evaluate(() => { const before = history.length; history.pushState(null, '', '/ch36/test'); const after = history.length; history.replaceState(null, '', '/ch36/test2'); return [before, after, history.length, location.pathname]; }));
show('cross origin push', await p.evaluate(() => { try { history.pushState(null, '', 'http://localhost:5081/x'); } catch (e) { return e.name + ': ' + e.message; } }));
show('state', await p.evaluate(() => new Promise((res) => { history.pushState({ tab: 'price' }, '', '/ch36/s1'); history.pushState({ tab: 'stock' }, '', '/ch36/s2'); window.addEventListener('popstate', (e) => res([JSON.stringify(e.state), location.pathname, JSON.stringify(history.state)]), { once: true }); history.back(); })));
show('push no popstate', await p.evaluate(() => new Promise((res) => { let fired = false; const h = () => { fired = true; }; window.addEventListener('popstate', h); history.pushState(null, '', '/ch36/p3'); setTimeout(() => { window.removeEventListener('popstate', h); res(fired); }, 200); })));
// 没有 fallback 时刷新
const prog = fs.readFileSync('/projects/sandbox/summary/浏览器WebAPI入门教程/code/ch36/Program.cs', 'utf8');
fs.writeFileSync('/projects/sandbox/.tools/var/nofallback.cs', prog.replace('app.MapFallbackToFile("/ch36/{*path:nonfile}", "ch36/index.html");', ''));
// 相对路径 app.js 的问题
const orig = fs.readFileSync(W + '/index.html', 'utf8');
fs.writeFileSync(W + '/index.html', orig.replace('src="/ch36/app.js"', 'src="app.js"'));
const q = await open(ctx, '/ch36/products/2', { responses: true }); await sleep(500);
show('relative script after refresh deep', [q.url(), q.flush()]);
fs.writeFileSync(W + '/index.html', orig);
// 练习
p = await open(ctx, '/ch36/answers/tabs.html'); await sleep(200);
const t = async () => [p.url().replace('http://localhost:5080', ''), await p.textContent('#panel')];
const r = [await t()]; await p.click('[data-tab=price]'); r.push(await t()); await p.click('[data-tab=stock]'); r.push(await t());
await p.goBack(); await sleep(200); r.push(await t()); await p.reload(); await sleep(300); r.push(await t());
show('tabs', r);
await b.close();
