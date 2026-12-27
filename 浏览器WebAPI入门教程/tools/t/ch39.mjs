import { launch, open, show, shot, sleep } from '../lib.mjs';
const b = await launch();
const ctx = await b.newContext({ viewport: { width: 820, height: 560 } });
let p = await open(ctx, '/ch39/'); await sleep(400);
const rows = () => p.evaluate(() => Array.from(document.querySelectorAll('#rows tr')).map((r) => r.dataset.id + ':' + r.cells[1]?.textContent + ' ' + r.cells[3]?.textContent).join('；'));
const errs = () => p.evaluate(() => Array.from(document.querySelectorAll('#edit .error')).map((s) => (s.dataset.for ?? 'form') + '=' + s.textContent).filter((x) => !x.endsWith('=')).join('；'));
show('open', [await p.textContent('#status'), await rows()]);
await p.click('#add'); show('open editor', [await p.textContent('#editTitle'), await p.evaluate(() => document.activeElement.name)]);
await p.click('#save'); await sleep(200); show('browser validation', [await p.evaluate(() => document.querySelector('[name=code]').validationMessage), await errs()]);
await p.fill('#edit [name=code]', '   '); await p.fill('#edit [name=name]', '彩超 E'); await p.selectOption('#edit [name=category]', '主机'); await p.fill('#edit [name=price]', '260000');
await p.click('#save'); await sleep(400); show('backend validation', [await errs(), await p.isHidden('#edit')]);
await shot(p, 'ch39-01-后端校验错误');
await p.fill('#edit [name=code]', 'H009');
await p.route('**/api/products', async (r) => { if (r.request().method() === 'POST') await new Promise((x) => setTimeout(x, 500)); await r.continue(); });
await p.click('#save'); await sleep(150); const dis = await p.evaluate(() => document.querySelector('#save').disabled);
await sleep(800); show('saved', [dis, await p.textContent('#message'), await p.isHidden('#edit'), await rows()]);
await p.unroute('**/api/products');
await p.click('#rows tr[data-id="1"] [data-action=edit]');
show('edit fill', [await p.textContent('#editTitle'), await p.evaluate(() => ['code', 'name', 'category', 'price'].map((n) => document.querySelector('#edit [name=' + n + ']').value).join('|'))]);
await p.fill('#edit [name=price]', '3650'); await p.click('#save'); await sleep(500);
show('after put', [await p.textContent('#message'), await rows()]);
await shot(p, 'ch39-02-修改后');
// 删除：取消
p.removeAllListeners('dialog'); p.once('dialog', (d) => { p.log.push('[dialog] ' + d.message()); d.dismiss(); });
await p.click('#rows tr[data-id="3"] [data-action=delete]'); await sleep(300); show('delete cancel', [p.flush(), await rows()]);
p.once('dialog', (d) => { p.log.push('[dialog] ' + d.message()); d.accept(); });
await p.click('#rows tr[data-id="3"] [data-action=delete]'); await sleep(500); show('delete ok', [p.flush(), await p.textContent('#message'), await rows()]);
// 别人已经删掉：先用接口删 id 4，再在页面上点删除
await p.evaluate(() => fetch('/api/products/4', { method: 'DELETE' }));
p.once('dialog', (d) => d.accept());
await p.click('#rows tr[data-id="4"] [data-action=delete]'); await sleep(500); show('delete 404', [await p.textContent('#message'), await rows()]);
// 修改时别人删了
await p.click('#rows tr[data-id="5"] [data-action=edit]'); await p.evaluate(() => fetch('/api/products/5', { method: 'DELETE' }));
await p.fill('#edit [name=price]', '300'); await p.click('#save'); await sleep(500); show('put 404', [await errs(), await p.isHidden('#edit')]);
// 筛选状态下新增后仍按条件
await p.click('#cancel'); await p.selectOption('#search [name=category]', '主机'); await sleep(400); show('filtered', [decodeURIComponent(p.url()), await rows()]);
const a = await open(ctx, '/ch39/answers/index.html'); await sleep(400);
await a.click('#rows tr[data-id="2"] [data-action=copy]');
const c1 = [await a.textContent('#editTitle'), await a.evaluate(() => ['code', 'name', 'category', 'price'].map((n) => document.querySelector('#edit [name=' + n + ']').value).join('|'))];
await a.fill('#edit [name=code]', 'H010'); await a.fill('#edit [name=name]', '主机 B2'); await a.click('#save'); await sleep(500);
const c2 = [await a.textContent('#message'), await a.evaluate(() => document.querySelectorAll('#rows tr').length)];
await a.click('#add'); await a.keyboard.press('Escape'); const c3 = await a.isHidden('#edit');
show('answer', [c1, c2, c3]);
await b.close();
