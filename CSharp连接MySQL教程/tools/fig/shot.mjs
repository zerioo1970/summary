// 把 tools/fig/src/<前缀>*.html 截图成 docs/images/<同名>.png
// 用法：HOME=/projects/sandbox/.tools/home node shot.mjs ch01
import pw from '/inner_container/opt/toolchains/.nvm/versions/node/v24.24.0/lib/node_modules/@playwright/mcp/node_modules/playwright-core/index.js';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
const here = path.dirname(fileURLToPath(import.meta.url));
const prefix = process.argv[2] || '';
const exe = '/inner_container/opt/playwright/chromium_headless_shell-1232/chrome-headless-shell-linux64/chrome-headless-shell';
const browser = await pw.chromium.launch({ executablePath: exe });
const page = await browser.newPage({ viewport: { width: 1000, height: 800 }, deviceScaleFactor: 1.5 });
const out = path.resolve(here, '../../docs/images');
fs.mkdirSync(out, { recursive: true });
for (const f of fs.readdirSync(path.join(here, 'src')).filter(n => n.startsWith(prefix) && n.endsWith('.html')).sort()) {
  await page.goto('file://' + path.join(here, 'src', f));
  await page.evaluate(() => document.fonts.ready);
  const png = path.join(out, f.replace(/\.html$/, '.png'));
  await page.locator('.fig').screenshot({ path: png });
  const box = await page.locator('.fig').boundingBox();
  console.log(f, Math.round(box.width) + 'x' + Math.round(box.height));
}
await browser.close();
