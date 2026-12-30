import { open } from './lib.mjs';
const { browser, ctx } = await open();
const page = await ctx.newPage();
await page.goto('http://localhost:5080/?code=bad'); await page.waitForTimeout(2500);
console.log('== /?code=bad\n' + await page.innerText('body'));
if (process.env.WHO) { await page.goto('http://localhost:5080/'); await page.waitForTimeout(800); await page.click(`text=${process.env.WHO}`); await page.waitForTimeout(1200); console.log('== ' + process.env.WHO + '\n' + await page.innerText('body')); }
await browser.close();
