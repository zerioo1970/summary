// OneDrive世纪互联版教程/tools/fig/shot.mjs
// 把 tools/fig/src/*.html 截成 docs/images/*.png（只截 .fig 元素）。
// 用法：node shot.mjs            → 全部
//       node shot.mjs ch01       → 文件名以 ch01 开头的
// 环境：HOME 指向放了 .fonts/NotoSansSC.ttf 的目录；CHROME 指向 headless shell。
import { createRequire } from 'node:module';
import { readdirSync, mkdirSync } from 'node:fs';
import { join, dirname, basename } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const require = createRequire(import.meta.url);
const pwPath = process.env.PWCORE ||
  '/inner_container/opt/toolchains/.nvm/versions/node/v24.24.0/lib/node_modules/@playwright/mcp/node_modules/playwright-core';
const { chromium } = require(pwPath);
const chrome = process.env.CHROME ||
  '/inner_container/opt/playwright/chromium_headless_shell-1232/chrome-headless-shell-linux64/chrome-headless-shell';

const here = dirname(fileURLToPath(import.meta.url));
const src = join(here, 'src');
const out = join(here, '..', '..', 'docs', 'images');
mkdirSync(out, { recursive: true });

const prefix = process.argv[2] || '';
const files = readdirSync(src).filter(f => f.endsWith('.html') && f.startsWith(prefix)).sort();

const browser = await chromium.launch({ executablePath: chrome, args: ['--no-sandbox'] });
const page = await browser.newPage({ viewport: { width: 1400, height: 1000 }, deviceScaleFactor: 1.5 });
for (const f of files) {
  await page.goto(pathToFileURL(join(src, f)).href);
  await page.evaluate(() => document.fonts.ready);
  const el = await page.$('.fig');
  if (!el) { console.log('没有 .fig：', f); continue; }
  const png = join(out, basename(f, '.html') + '.png');
  await el.screenshot({ path: png });
  const box = await el.boundingBox();
  console.log(`${f} → ${basename(png)}  ${Math.round(box.width)}x${Math.round(box.height)}`);
}
await browser.close();
