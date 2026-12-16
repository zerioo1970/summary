import { launch, open, show, shot, sleep } from '../lib.mjs';
import fs from 'node:fs';
const W = '/projects/sandbox/.tools/w/WebApiStudy/wwwroot/ch20';
const b = await launch();
const ctx = await b.newContext({ timezoneId: 'Asia/Shanghai', viewport: { width: 560, height: 360 } });
let p = await open(ctx, '/ch20/'); await sleep(200);
const c1 = await p.textContent('#clock'); await sleep(2100); const c2 = await p.textContent('#clock'); show('clock', [c1, c2]);
await p.click('#save'); const t0 = Date.now(); show('toast shown', await p.evaluate(() => toast.hidden));
await sleep(1500); await p.click('#save'); await sleep(2000); show('after 3.5s (second click at 1.5s)', await p.evaluate(() => toast.hidden));
await sleep(1200); show('after 4.7s', await p.evaluate(() => toast.hidden));
await p.click('#code'); const s = [await p.textContent('#code'), await p.evaluate(() => document.querySelector('#code').disabled)];
await sleep(1100); s.push(await p.textContent('#code')); await shot(p, 'ch20-01-倒计时');
await sleep(4200); s.push(await p.textContent('#code'), await p.evaluate(() => document.querySelector('#code').disabled)); show('countdown', s);
await p.click('#order'); await sleep(100); show('order', await p.evaluate(() => Array.from(log.children).map((l) => l.textContent)));
const before = await p.textContent('#clock');
const busy = p.click('#busy');
await sleep(300); const tc = Date.now(); await p.click('#save', { noWaitAfter: true }).catch(() => {}); const clickTook = Date.now() - tc;
await busy; await sleep(50);
show('busy', [before, await p.evaluate(() => Array.from(log.children).map((l) => l.textContent)), 'click took ms ~', clickTook]);
// 定时器 ID 和 setTimeout 实际延迟
show('ids', await p.evaluate(() => { const id = setTimeout(() => {}, 1000); clearTimeout(id); return [typeof id, id > 0]; }));
show('delay', await p.evaluate(() => new Promise((res) => { const t = performance.now(); setTimeout(() => { const s = performance.now(); while (performance.now() - s < 0) {} res(Math.round(performance.now() - t)); }, 0); const st = Date.now(); while (Date.now() - st < 500) {} })));
// 错误：不清除上一次 setTimeout
const src = fs.readFileSync(W + '/app.js', 'utf8');
fs.writeFileSync(W + '/tmp1.js', src.replace("  clearTimeout(toastTimer);                 // 没有定时器时传 null 也不会报错\n", ''));
fs.writeFileSync(W + '/tmp1.html', fs.readFileSync(W + '/index.html', 'utf8').replace('app.js', 'tmp1.js'));
p = await open(ctx, '/ch20/tmp1.html'); await sleep(200);
await p.click('#save'); await sleep(1500); await p.click('#save'); await sleep(1700); show('no clear at 3.2s', await p.evaluate(() => toast.hidden));
// 错误：倒计时不禁用按钮，连点两次
fs.writeFileSync(W + '/tmp2.js', src.replace("  codeBtn.disabled = true;\n", ''));
fs.writeFileSync(W + '/tmp2.html', fs.readFileSync(W + '/index.html', 'utf8').replace('app.js', 'tmp2.js'));
p = await open(ctx, '/ch20/tmp2.html'); await sleep(200);
await p.click('#code'); await sleep(500); await p.click('#code');
const seq = []; for (let i = 0; i < 6; i++) { await sleep(1000); seq.push(await p.textContent('#code')); } show('double interval', seq);
for (const f of fs.readdirSync(W)) if (f.startsWith('tmp')) fs.unlinkSync(W + '/' + f);
// 练习
p = await open(ctx, '/ch20/answers/undo.html');
await p.click('#todos li:nth-child(1) .delete'); const u1 = await p.evaluate(() => [todos.children.length, todos.children[0].hidden, undoBar.hidden]);
await sleep(1000); await p.click('#undo'); const u2 = await p.evaluate(() => [todos.children.length, todos.children[0].hidden, undoBar.hidden]);
await sleep(2500); const u3 = await p.evaluate(() => todos.children.length);
await p.click('#todos li:nth-child(2) .delete'); await sleep(3300); const u4 = await p.evaluate(() => [todos.children.length, todos.textContent.trim().replace(/\s+/g, ' '), undoBar.hidden]);
show('undo', [u1, u2, u3, u4]);
await p.click('#auto'); await sleep(4300); const r1 = await p.textContent('#times'); await p.click('#auto'); await sleep(2500); const r2 = await p.textContent('#times'); show('auto', [r1, r2]);
await b.close();
