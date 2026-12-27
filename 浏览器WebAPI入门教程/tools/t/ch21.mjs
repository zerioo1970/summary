import { launch, open, show, shot, sleep } from '../lib.mjs';
import fs from 'node:fs';
const W = '/projects/sandbox/.tools/w/WebApiStudy/wwwroot/ch21';
const b = await launch();
let p = await open(b, '/ch21/', { viewport: { width: 520, height: 300 } }); await sleep(1200);
show('then', p.flush());
await p.click('form button'); await sleep(100); const s1 = await p.textContent('#status');
await sleep(900); show('query 探头', [s1, await p.textContent('#status'), await p.evaluate(() => Array.from(list.children).map((l) => l.textContent))]);
await shot(p, 'ch21-01-查询结果');
await p.fill('#keyword', '出错'); await p.click('form button'); await sleep(1000); show('error', await p.textContent('#status'));
await p.fill('#keyword', '彩超'); await p.click('form button'); await sleep(1000); show('none', await p.textContent('#status'));
// 忘了 await
const src = fs.readFileSync(W + '/app.js', 'utf8');
fs.writeFileSync(W + '/tmp1.js', src.replace('const rows = await queryProducts(keyword.value);', 'const rows = queryProducts(keyword.value);\n    console.log(rows);'));
fs.writeFileSync(W + '/tmp1.html', fs.readFileSync(W + '/index.html', 'utf8').replace('app.js', 'tmp1.js'));
p = await open(b, '/ch21/tmp1.html'); await sleep(1200); p.flush();
await p.click('form button'); await sleep(1000); show('no await', [p.flush(), await p.textContent('#status')]);
// await 在非 async 函数里
fs.writeFileSync(W + '/tmp2.js', src.replace("form.addEventListener('submit', async (event) => {", "form.addEventListener('submit', (event) => {"));
fs.writeFileSync(W + '/tmp2.html', fs.readFileSync(W + '/index.html', 'utf8').replace('app.js', 'tmp2.js'));
p = await open(b, '/ch21/tmp2.html'); await sleep(1200); show('await in non-async', p.flush());
// 没有 catch 的失败
fs.writeFileSync(W + '/tmp3.js', "import { queryProducts } from './fake-api.js';\nqueryProducts('出错').then((rows) => console.log(rows));\n");
fs.writeFileSync(W + '/tmp3.html', fs.readFileSync(W + '/index.html', 'utf8').replace('app.js', 'tmp3.js'));
p = await open(b, '/ch21/tmp3.html'); await sleep(1200); show('unhandled', p.flush());
// 顶层 await
fs.writeFileSync(W + '/tmp4.js', "import { queryProducts } from './fake-api.js';\nconsole.log('开始');\nconst rows = await queryProducts('探头');\nconsole.log('顶层 await 拿到', rows.length, '条');\n");
fs.writeFileSync(W + '/tmp4.html', fs.readFileSync(W + '/index.html', 'utf8').replace('app.js', 'tmp4.js'));
p = await open(b, '/ch21/tmp4.html'); await sleep(1200); show('top await', p.flush());
// promise state
show('state', await p.evaluate(async () => { const m = await import('/ch21/fake-api.js'); const pr = m.queryProducts('探头'); const r = [String(pr), pr instanceof Promise]; const v = await pr; r.push(v.length); const a = async () => 5; r.push(String(a()), await a()); return r; }));
for (const f of fs.readdirSync(W)) if (f.startsWith('tmp')) fs.unlinkSync(W + '/' + f);
p = await open(b, '/ch21/answers/steps.html');
await p.click('#run'); await sleep(100); const d1 = await p.evaluate(() => document.querySelector('#run').disabled); await sleep(2000);
show('steps ok', [d1, await p.evaluate(() => Array.from(log.children).map((l) => l.textContent)), await p.evaluate(() => document.querySelector('#run').disabled)]);
await p.click('#reject'); await p.click('#run'); await sleep(2000);
show('steps reject', [await p.evaluate(() => Array.from(log.children).map((l) => l.textContent)), await p.evaluate(() => document.querySelector('#run').disabled)]);
await b.close();
