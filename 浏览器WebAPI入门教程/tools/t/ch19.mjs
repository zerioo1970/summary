import { launch, open, show, sleep } from '../lib.mjs';
const b = await launch();
const ctx = await b.newContext();
let p = await open(ctx, '/ch19/'); await sleep(200);
await p.click('#calc'); show('bug', await p.textContent('#result'));
await p.fill('#rows tr:nth-child(2) .qty', '2'); await p.click('#calc'); show('bug qty2', await p.textContent('#result'));
// 用 CDP 设断点
p = await open(ctx, '/ch19/'); await sleep(200);
const cdp = await ctx.newCDPSession(p);
await cdp.send('Debugger.enable');
const scripts = {};
cdp.on('Debugger.scriptParsed', (e) => { scripts[e.url] = e.scriptId; });
await p.reload(); await sleep(300);
const url = 'http://localhost:5080/ch19/app.js';
// 第 15 行 const pay = goods + shipping;（行号从 0 开始数是 14）
const bp = await cdp.send('Debugger.setBreakpointByUrl', { url, lineNumber: 14 });
const pauses = [];
const scopeVars = async (frame) => {
  const local = frame.scopeChain.find((s) => s.type === 'local' || s.type === 'block');
  const out = {};
  for (const s of frame.scopeChain.filter((s) => s.type === 'local' || s.type === 'block')) {
    const props = await cdp.send('Runtime.getProperties', { objectId: s.object.objectId, ownProperties: true });
    for (const pr of props.result) out[pr.name] = pr.value ? (pr.value.type === 'string' ? JSON.stringify(pr.value.value) : (pr.value.description ?? pr.value.value)) : '?';
  }
  return out;
};
let step = 0;
cdp.on('Debugger.paused', async (e) => {
  const f = e.callFrames[0];
  const vars = await scopeVars(f);
  const ev = async (x) => (await cdp.send('Debugger.evaluateOnCallFrame', { callFrameId: f.callFrameId, expression: x })).result;
  const r = { line: f.location.lineNumber + 1, fn: f.functionName || '(匿名)', vars };
  if (step === 0) { r.typeofShipping = (await ev('typeof shipping')).value; r.typeofGoods = (await ev('typeof goods')).value; r.expr = (await ev('goods + shipping')).value; r.fix = (await ev('goods + Number(shipping)')).value; }
  pauses.push(r);
  step++;
  if (step <= 2) await cdp.send('Debugger.stepOver'); else await cdp.send('Debugger.resume');
});
p.click('#calc');
await sleep(1500);
show('pauses', pauses);
await cdp.send('Debugger.removeBreakpoint', { breakpointId: bp.breakpointId });
// 在 sumGoods 循环里设断点，看 total 每轮的值；条件断点 qty > 1
const pauses2 = [];
cdp.removeAllListeners('Debugger.paused');
cdp.on('Debugger.paused', async (e) => { const f = e.callFrames[0]; pauses2.push({ line: f.location.lineNumber + 1, fn: f.functionName, vars: await scopeVars(f) }); await cdp.send('Debugger.resume'); });
const bp2 = await cdp.send('Debugger.setBreakpointByUrl', { url, lineNumber: 7 });
await p.click('#calc'); await sleep(1500);
show('loop', pauses2);
await cdp.send('Debugger.removeBreakpoint', { breakpointId: bp2.breakpointId });
pauses2.length = 0;
await p.fill('#rows tr:nth-child(2) .qty', '3');
const bp3 = await cdp.send('Debugger.setBreakpointByUrl', { url, lineNumber: 7, condition: 'qty > 1' });
await p.click('#calc'); await sleep(1500);
show('cond', pauses2);
await cdp.send('Debugger.removeBreakpoint', { breakpointId: bp3.breakpointId });
// debugger 语句：开发者工具没打开时不暂停
await cdp.send('Debugger.disable');
await p.evaluate(() => { debugger; window.__x = 'ran'; });
show('debugger no devtools', await p.evaluate(() => window.__x));
p = await open(ctx, '/ch19/answers/fixed.html'); await p.click('#calc'); show('fixed', await p.textContent('#result'));
await b.close();
