import { launch, open, show, shot, sleep } from '../lib.mjs';
import fs from 'node:fs';
const W = '/projects/sandbox/.tools/w/WebApiStudy/wwwroot/ch22';
const b = await launch();
let p = await open(b, '/ch22/', { viewport: { width: 520, height: 300 } }); await sleep(600);
const st = async () => [await p.textContent('#status'), await p.textContent('#count'), await p.evaluate(() => Array.from(list.children).map((l) => l.textContent).join('；'))];
show('init', await st());
await p.click('#keyword'); await p.keyboard.type('探头', { delay: 100 }); await sleep(100); show('typing', await st());
await sleep(700); show('after stop', await st()); await shot(p, 'ch22-01-停止输入后');
await p.keyboard.type('A', { delay: 50 }); await sleep(800); show('type A', await st());
await p.keyboard.press('Backspace'); await sleep(200); await p.keyboard.press('Backspace'); await sleep(450); await p.keyboard.type('主机', { delay: 100 }); await sleep(800); show('pause in middle', await st());
// 不防抖
const src = fs.readFileSync(W + '/app.js', 'utf8');
fs.writeFileSync(W + '/tmp1.js', src.replace("  clearTimeout(timer);\n  status.textContent = '输入中……';\n  timer = setTimeout(search, 300);", '  search();'));
fs.writeFileSync(W + '/tmp1.html', fs.readFileSync(W + '/index.html', 'utf8').replace('app.js', 'tmp1.js'));
p = await open(b, '/ch22/tmp1.html'); await sleep(600);
await p.click('#keyword'); await p.keyboard.type('探头 A', { delay: 100 }); await sleep(800); show('no debounce', await st());
// 只 setTimeout 不 clear
fs.writeFileSync(W + '/tmp2.js', src.replace("  clearTimeout(timer);\n", ''));
fs.writeFileSync(W + '/tmp2.html', fs.readFileSync(W + '/index.html', 'utf8').replace('app.js', 'tmp2.js'));
p = await open(b, '/ch22/tmp2.html'); await sleep(600);
await p.click('#keyword'); await p.keyboard.type('探头 A', { delay: 100 }); await sleep(800); show('no clear', await st());
for (const f of fs.readdirSync(W)) if (f.startsWith('tmp')) fs.unlinkSync(W + '/' + f);
p = await open(b, '/ch22/answers/draft.html');
await p.click('#content'); await p.keyboard.type('申请特价原因：医院招标', { delay: 150 }); await sleep(300);
const a1 = await p.textContent('#times'); await sleep(900); const a2 = [await p.textContent('#times'), await p.textContent('#saved')];
await p.keyboard.type('，数量 3 台', { delay: 150 }); await sleep(1200); show('draft', [a1, a2, await p.textContent('#times'), await p.textContent('#saved')]);
await b.close();
