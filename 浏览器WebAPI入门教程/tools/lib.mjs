// 测试公共库：启动无头 Chromium，记录 console 和页面报错
import pw from '/inner_container/opt/toolchains/.nvm/versions/node/v24.24.0/lib/node_modules/@playwright/mcp/node_modules/playwright-core/index.js';
import fs from 'node:fs';
export const { chromium } = pw;
export const BASE = 'http://localhost:5080';
export const REPO = '/projects/sandbox/summary/浏览器WebAPI入门教程';
export const IMG = REPO + '/docs/images';
fs.mkdirSync(IMG, { recursive: true });

export async function launch() {
  return chromium.launch({
    executablePath: '/inner_container/opt/playwright/chromium_headless_shell-1232/chrome-headless-shell-linux64/chrome-headless-shell',
  });
}

// 打开页面并把 console、报错、请求失败都收集到 log 数组
export async function open(browserOrCtx, url, opts = {}) {
  const page = await browserOrCtx.newPage({ viewport: opts.viewport || { width: 560, height: 320 } });
  const log = [];
  page.on('console', (m) => log.push('[' + m.type() + '] ' + m.text()));
  page.on('pageerror', (e) => log.push('[pageerror] ' + e.name + ': ' + e.message));
  page.on('dialog', async (d) => { log.push('[dialog ' + d.type() + '] ' + d.message()); if (opts.dialog === 'dismiss') await d.dismiss(); else await d.accept(opts.prompt); });
  if (opts.responses) page.on('response', (r) => log.push('[response] ' + r.status() + ' ' + r.request().method() + ' ' + r.url().replace(BASE, '')));
  await page.goto(url.startsWith('http') || url.startsWith('file') ? url : BASE + url);
  page.log = log;
  page.flush = () => { const c = log.splice(0); return c; };
  return page;
}

export function show(title, v) {
  console.log('== ' + title + '\n' + (typeof v === 'string' ? v : JSON.stringify(v, null, 1)));
}

export const sleep = (ms) => new Promise((r) => setTimeout(r, ms));

// 截图：可选只截某个元素
export async function shot(page, name, selector) {
  const p = IMG + '/' + name + '.png';
  if (selector) await page.locator(selector).screenshot({ path: p });
  else await page.screenshot({ path: p });
}
