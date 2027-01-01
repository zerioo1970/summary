// 用无头 Chromium 打开页面：*.price.test 都解析到 127.0.0.1；输出控制台消息，可选截图
// 用法：node browse.mjs 网址 [截图文件] [宽] [高]
import { chromium } from '/projects/sandbox/.tools/pw/node_modules/playwright-core/index.mjs';
const [url, out, w = '900', h = '260'] = process.argv.slice(2);
const browser = await chromium.launch({
  executablePath: '/inner_container/opt/playwright/chromium_headless_shell-1232/chrome-headless-shell-linux64/chrome-headless-shell',
  args: ['--host-resolver-rules=MAP *.price.test 127.0.0.1'],
});
const page = await browser.newPage({ ignoreHTTPSErrors: true, viewport: { width: +w, height: +h } });
page.on('console', (m) => console.log(`[console.${m.type()}] ${m.text()}`));
page.on('response', (r) => console.log(`[response] ${r.status()} ${r.url()}`));
await page.goto(url);
await page.waitForTimeout(1500);
console.log('[page] ' + (await page.locator('body').innerText()).replace(/\n+/g, ' | '));
if (out) await page.screenshot({ path: out });
await browser.close();
