import { open } from './lib.mjs';
const { browser, ctx } = await open();
const page = await ctx.newPage();
for (const who of (process.env.WHO || '张三（zhangsan）,公司外部人员（不是企业成员）,孙七（sunqi）').split(',')) {
  await page.goto('http://localhost:5080/'); await page.waitForTimeout(800);
  await page.click(`text=${who}`); await page.waitForTimeout(Number(process.env.WAIT || 1200));
  const retry = await page.evaluate(() => !document.getElementById('retry').hidden);
  console.log(`== ${who}\n${await page.innerText('body')}\n（重新打开链接显示：${retry}）`);
}
await browser.close();
