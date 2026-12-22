import { launch, open, show, shot, sleep } from '../lib.mjs';
import fs from 'node:fs';
const W = '/projects/sandbox/.tools/w/WebApiStudy/wwwroot/ch29';
const b = await launch();
const st = async (p) => [await p.textContent('#status'), await p.evaluate(() => Array.from(list.children).map((l) => l.textContent).join('、'))];
let p = await open(b, '/ch29/', { viewport: { width: 640, height: 260 }, responses: true }); await sleep(300); p.flush();
await p.click('button[data-keyword="探"]'); await sleep(200); await p.click('button[data-keyword="探头 D"]'); await sleep(500);
show('after fast', await st(p)); await sleep(1300); show('after slow time', [await st(p), p.flush()]);
await shot(p, 'ch29-01-取消旧请求后');
await p.click('button[data-keyword="主机"]'); await sleep(3300); show('timeout', [await st(p), p.flush()]);
await p.click('button[data-keyword="主机"]'); await sleep(300); await p.click('#cancel'); await sleep(200); show('cancel', [await st(p), p.flush()]);
// 去掉 abort：竞态
const src = fs.readFileSync(W + '/app.js', 'utf8');
fs.writeFileSync(W + '/tmp.js', src.replace('  controller?.abort();\n  controller = new AbortController();', '  controller = new AbortController();'));
fs.writeFileSync(W + '/tmp.html', fs.readFileSync(W + '/index.html', 'utf8').replace('app.js', 'tmp.js'));
p = await open(b, '/ch29/tmp.html'); await sleep(300);
await p.click('button[data-keyword="探"]'); await sleep(200); await p.click('button[data-keyword="探头 D"]'); await sleep(500);
show('race fast', await st(p)); await sleep(1300); show('race slow', await st(p));
fs.unlinkSync(W + '/tmp.js'); fs.unlinkSync(W + '/tmp.html');
show('errors', await p.evaluate(async () => {
  const r = {}; const c = new AbortController(); const f = fetch('/api/search?delay=1000', { signal: c.signal }); c.abort();
  try { await f; } catch (e) { r.abort = [e.name, e.message, e instanceof DOMException]; }
  try { await fetch('/api/search?delay=1000', { signal: AbortSignal.timeout(200) }); } catch (e) { r.timeout = [e.name, e.message]; }
  const c2 = new AbortController(); c2.abort(); try { await fetch('/api/products', { signal: c2.signal }); } catch (e) { r.alreadyAborted = e.name; }
  const c3 = new AbortController(); c3.abort('用户离开页面'); try { await fetch('/api/products', { signal: c3.signal }); } catch (e) { r.reason = [typeof e, String(e)]; }
  r.signalState = [c.signal.aborted];
  return r;
}));
p = await open(b, '/ch29/answers/stop.html');
await p.click('#start'); await sleep(300); const s1 = [await p.textContent('#status'), await p.evaluate(() => [document.querySelector("#start").disabled, document.querySelector("#stop").disabled])];
await p.click('#stop'); await sleep(200); const s2 = [await p.textContent('#status'), await p.evaluate(() => [document.querySelector("#start").disabled, document.querySelector("#stop").disabled])];
await p.click('#start'); await sleep(4400); const s3 = [await p.textContent('#status'), await p.evaluate(() => [document.querySelector("#start").disabled, document.querySelector("#stop").disabled])];
show('stop', [s1, s2, s3]);
await b.close();
