// 把 src/*.html 截成 PNG：node shot.mjs <输出目录> [文件名前缀]
// 只截 .fig 元素；deviceScaleFactor 2 让图片在高分屏上清楚
import pw from "/inner_container/opt/toolchains/.nvm/versions/node/v24.24.0/lib/node_modules/@playwright/mcp/node_modules/playwright-core/index.js";
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

const { chromium } = pw;
const here = path.dirname(fileURLToPath(import.meta.url));   // 中文路径要解码，不能直接用 pathname
const out = process.argv[2];
const prefix = process.argv[3] ?? "";
const exe = "/inner_container/opt/playwright/chromium_headless_shell-1232/chrome-headless-shell-linux64/chrome-headless-shell";

const browser = await chromium.launch({ executablePath: exe });
const page = await browser.newPage({ deviceScaleFactor: 2, viewport: { width: 900, height: 600 } });
for (const f of fs.readdirSync(path.join(here, "src")).filter(f => f.endsWith(".html") && f.startsWith(prefix))) {
  await page.goto("file://" + path.join(here, "src", f));
  await page.evaluate(() => document.fonts.ready);
  const png = path.join(out, f.replace(/\.html$/, ".png"));
  await page.locator(".fig").screenshot({ path: png });
  console.log("saved", png);
}
await browser.close();
