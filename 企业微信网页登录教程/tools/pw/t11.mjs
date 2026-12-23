import { open } from './lib.mjs';
const { browser, ctx } = await open({ viewport: { width: 390, height: 560 } });
const page = await ctx.newPage();
await page.goto('http://localhost:5080/'); await page.waitForTimeout(800);
await page.click('text=张三（zhangsan）'); await page.waitForTimeout(1200);
console.log(await page.innerText('body'));
console.log('备案链接：' + await page.getAttribute('footer a', 'href'));
await page.screenshot({ path: '/projects/sandbox/.tools/shots/ch10-01-底部备案号.png' });
await browser.close();
