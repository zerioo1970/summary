import { launch, open, show, sleep } from '../lib.mjs';
const b = await launch();
for (const tz of ['Asia/Shanghai']) {
  const ctx = await b.newContext({ timezoneId: tz });
  const p = await open(ctx, '/ch18/answers/order.html');
  show(tz, await p.evaluate(() => { const now = new Date(); return [now.toString(), now.toISOString().slice(0, 10)]; }));
  await p.fill('[name=hospital]', '市第一医院'); await p.fill('[name=qty]', '3'); await p.fill('[name=date]', '2020-01-01'); await p.click('button'); await sleep(100);
  show('past', [await p.textContent('#message'), await p.evaluate(() => document.querySelector('[name=date]').validationMessage)]);
  await p.fill('[name=date]', '2099-12-31'); await p.click('button'); await sleep(100); show('ok', await p.textContent('#message'));
  // 模拟北京时间早上 6 点
  await p.clock?.setFixedTime?.(new Date('2026-12-15T06:00:00+08:00'));
  show('6am', await p.evaluate(() => { const now = new Date(); return [now.toString(), now.toISOString().slice(0, 10), now.getFullYear() + '-' + String(now.getMonth() + 1).padStart(2, '0') + '-' + String(now.getDate()).padStart(2, '0')]; }));
}
await b.close();
