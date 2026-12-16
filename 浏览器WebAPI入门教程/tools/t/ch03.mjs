import { launch, open, show, shot, sleep } from '../lib.mjs';
import fs from 'node:fs';
const W = '/projects/sandbox/.tools/w/WebApiStudy/wwwroot/ch03';
const b = await launch();
let p = await open(b, '/ch03/head.html'); await sleep(200); show('head', p.flush());
p = await open(b, '/ch03/order.html'); await sleep(300); show('order', p.flush());
p = await open(b, '/ch03/'); await sleep(200); show('index', p.flush());
await p.click('#btn'); show('click', await p.textContent('#price'));
show('module 变量', await p.evaluate(() => { try { return String(price); } catch (e) { return e.name + ': ' + e.message; } }));
show('window.price', await p.evaluate(() => String(window.price)));
// 内联脚本加 defer 无效
fs.writeFileSync(W + '/tmp-inline-defer.html', fs.readFileSync(W + '/head.html', 'utf8').replace('<script>', '<script defer>'));
p = await open(b, '/ch03/tmp-inline-defer.html'); await sleep(200); show('inline defer', p.flush());
// 内联 module 可以
fs.writeFileSync(W + '/tmp-inline-module.html', fs.readFileSync(W + '/head.html', 'utf8').replace('<script>', '<script type="module">'));
p = await open(b, '/ch03/tmp-inline-module.html'); await sleep(200); show('inline module', p.flush());
// 文件名写错
fs.writeFileSync(W + '/tmp-badsrc.html', fs.readFileSync(W + '/index.html', 'utf8').replace('app.js', 'apps.js'));
p = await open(b, '/ch03/tmp-badsrc.html', { responses: true }); await sleep(200); show('bad src', p.flush());
// file:// 打开 module
p = await open(b, 'file://' + W + '/index.html'); await sleep(300); show('file module', p.flush());
p = await open(b, '/ch03/answers/head-fixed.html'); await sleep(200); show('ans1', p.flush());
p = await open(b, '/ch03/answers/quiz.html'); await sleep(200); show('ans2', p.flush());
for (const f of fs.readdirSync(W)) if (f.startsWith('tmp-')) fs.unlinkSync(W + '/' + f);
await b.close();
