// 把 src/*.html 截图成 ../../docs/images/同名.png。用法：node shot.mjs [前缀...]
import { createRequire } from 'module';
import fs from 'fs'; import path from 'path'; import url from 'url';
const require = createRequire(import.meta.url);
const pw = require(process.env.PWCORE);
const here = path.dirname(url.fileURLToPath(import.meta.url));
const src = path.join(here, 'src'); const out = path.join(here, '../../docs/images');
const pre = process.argv.slice(2);
const files = fs.readdirSync(src).filter(f => f.endsWith('.html') && (pre.length === 0 || pre.some(p => f.startsWith(p)))).sort();
const browser = await pw.chromium.launch({ executablePath: process.env.CHROME, args: ['--no-sandbox'] });
const page = await browser.newPage({ deviceScaleFactor: 1.5, viewport: { width: 1300, height: 900 } });
for (const f of files) {
  await page.goto(url.pathToFileURL(path.join(src, f)).href);
  await page.evaluate(() => document.fonts.ready);
  const el = await page.$('#fig');
  const of = await page.evaluate(() => [...document.querySelectorAll('#fig *')].filter(e => e.scrollWidth > e.clientWidth + 2 && getComputedStyle(e).overflow === 'visible' && e.clientWidth > 0 && !['SPAN','B','I','CODE'].includes(e.tagName) && getComputedStyle(e).whiteSpace !== 'pre').length);
  const fam = await page.evaluate(() => document.fonts.check('14px "Noto Sans SC"'));
  const box = await el.boundingBox();
  await el.screenshot({ path: path.join(out, f.replace(/\.html$/, '.png')) });
  console.log((of ? '⚠溢出' + of + ' ' : '') + (fam ? '' : '⚠字体 ') + f + ' ' + Math.round(box.width) + 'x' + Math.round(box.height));
}
await browser.close();
