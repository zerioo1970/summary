// 把 src/*.html 截图成 ../../docs/images/同名.png
// 用法：node shot.mjs            （全部）
//      node shot.mjs ch01        （文件名以 ch01 开头的）
// 需要：环境变量 PWCORE 指向 playwright-core，CHROME 指向 chrome-headless-shell，HOME 下 .fonts 有 Noto Sans SC
import { createRequire } from 'module';
import fs from 'fs'; import path from 'path'; import url from 'url';
const require = createRequire(import.meta.url);
const pw = require(process.env.PWCORE);
const here = path.dirname(url.fileURLToPath(import.meta.url));
const src = path.join(here, 'src'); const out = path.join(here, '../../docs/images');
const pre = process.argv.slice(2);
const files = fs.readdirSync(src).filter(f => f.endsWith('.html') && (pre.length === 0 || pre.some(p => f.startsWith(p)))).sort();
const browser = await pw.chromium.launch({ executablePath: process.env.CHROME, args: ['--no-sandbox'] });
const page = await browser.newPage({ deviceScaleFactor: 1.5, viewport: { width: 1400, height: 1000 } });
let bad = 0;
for (const f of files) {
  await page.goto(url.pathToFileURL(path.join(src, f)).href);
  await page.evaluate(() => document.fonts.ready);
  // 自动把 #fig 撑高，包住绝对定位的子元素（避免图例被裁掉）
  await page.evaluate(() => { const f = document.querySelector('#fig'); if (!f) return; const top = f.getBoundingClientRect().top; let b = 0; f.querySelectorAll('*').forEach(e => { const r = e.getBoundingClientRect(); if (r.height) b = Math.max(b, r.bottom - top); }); if (b > f.getBoundingClientRect().height) f.style.height = Math.ceil(b + 2) + 'px'; });
  const el = await page.$('#fig');
  if (!el) { console.log('缺少 #fig：', f); bad++; continue; }
  // 检查：文字是否超出容器（简单检查横向溢出）
  const of = await page.evaluate(() => [...document.querySelectorAll('#fig *')].filter(e => e.scrollWidth > e.clientWidth + 2 && getComputedStyle(e).overflow === 'visible' && e.clientWidth > 0 && !['SPAN','B','SMALL'].includes(e.tagName)).length);
  const fam = await page.evaluate(() => document.fonts.check('14px "Noto Sans SC"'));
  await el.screenshot({ path: path.join(out, f.replace(/\.html$/, '.png')) });
  console.log((of ? '⚠溢出' + of + ' ' : '') + (fam ? '' : '⚠字体 ') + f);
}
await browser.close();
process.exit(bad ? 1 : 0);
