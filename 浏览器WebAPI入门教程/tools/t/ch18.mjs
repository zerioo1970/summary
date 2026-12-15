import { launch, open, show, shot, sleep } from '../lib.mjs';
const b = await launch();
const ctx = await b.newContext({ locale: 'zh-CN', viewport: { width: 560, height: 640 } });
let p = await open(ctx, '/ch18/'); await sleep(200);
// 直接提交
await p.click('form button:not([type])'); await sleep(200);
show('empty submit', [p.flush(), await p.textContent('#output'), await p.evaluate(() => { const f = document.querySelector('#apply'); return Array.from(f.elements).filter((e) => e.name).map((e) => e.name + ':' + e.validity.valid + ':' + e.validationMessage); })]);
await shot(p, 'ch18-01-空表单提交');
await p.selectOption('select[name=product]', 'P001'); await p.fill('input[name=price]', '0'); await p.click('form button:not([type])');
show('price 0', await p.evaluate(() => document.querySelector('[name=price]').validationMessage));
await p.fill('input[name=price]', '3500'); await p.fill('input[name=phone]', '12345'); await p.click('form button:not([type])');
show('phone', [p.flush(), await p.evaluate(() => document.querySelector('[name=phone]').validationMessage)]);
await p.fill('input[name=phone]', '13800138000'); await p.fill('input[name=qty]', '1000'); await p.click('form button:not([type])');
show('qty', await p.evaluate(() => document.querySelector('[name=qty]').validationMessage));
await p.fill('input[name=qty]', '2'); await p.click('input[name=urgent]'); await p.click('input[value="合同"]'); await p.fill('textarea', '医院招标价');
await p.click('form button:not([type])'); await sleep(200);
show('ok submit', [p.flush(), await p.textContent('#output')]);
await shot(p, 'ch18-02-提交成功');
show('exprs', await p.evaluate(() => {
  const f = document.querySelector('#apply'); const r = {};
  r.checkValidity = f.checkValidity();
  f.elements.price.value = ''; r.afterClear = [f.checkValidity(), f.elements.price.validity.valueMissing];
  r.namedItem = f.elements.docs.length + ' ' + f.elements.docs.constructor.name;
  const d = new FormData(f); r.has = [d.has('operator'), d.has('urgent'), typeof d.get('qty')];
  r.entries = Array.from(d.entries()).map((e) => e.join('=')).join(' & ');
  return r;
}));
// novalidate
await p.evaluate(() => document.querySelector('#apply').noValidate = true);
await p.fill('input[name=price]', ''); await p.click('form button:not([type])'); await sleep(100); show('novalidate', [p.flush().length, await p.textContent('#output')]);
// reset
await p.click('button[type=reset]'); show('reset', await p.evaluate(() => [document.querySelector('[name=qty]').value, document.querySelector('[name=product]').value, document.querySelector('[name=docs][value=合同]').checked]));
p = await open(ctx, '/ch18/answers/order.html');
await p.click('button'); show('ans empty', await p.evaluate(() => Array.from(document.querySelector('#order').elements).filter((e) => e.name).map((e) => e.name + ':' + e.validationMessage)));
await p.fill('[name=hospital]', '市第一医院'); await p.fill('[name=qty]', '3'); await p.fill('[name=date]', '2020-01-01'); await p.click('button'); await sleep(100);
show('ans past', [await p.textContent('#message'), await p.evaluate(() => [document.querySelector('[name=date]').validationMessage, document.querySelector('#order').checkValidity()])]);
await p.fill('[name=date]', '2099-12-31'); await p.click('button'); await sleep(100);
show('ans ok', [await p.textContent('#message')]);
show('today', await p.evaluate(() => [new Date().toISOString().slice(0, 10), new Date().toString()]));
await b.close();
