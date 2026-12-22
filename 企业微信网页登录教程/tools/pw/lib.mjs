import pw from 'playwright-core';
export const exe = '/inner_container/opt/playwright/chromium_headless_shell-1232/chrome-headless-shell-linux64/chrome-headless-shell';
export async function open(opts = {}) {
  const browser = await pw.chromium.launch({ executablePath: exe });
  const ctx = await browser.newContext({ viewport: { width: 390, height: Number(process.env.VH || 420) }, deviceScaleFactor: 2, ...opts });
  return { browser, ctx };
}
// 访问一个网址，返回页面可见文字和期间所有请求
export async function visit(ctx, url, { wait = 800, shot } = {}) {
  const page = await ctx.newPage();
  const reqs = [];
  page.on('response', r => reqs.push(`${r.request().method()} ${r.url().replace('http://localhost:5080', '')} → ${r.status()}${r.headers()['location'] ? ' Location: ' + r.headers()['location'] : ''}`));
  const logs = [];
  page.on('console', m => logs.push(`[console.${m.type()}] ${m.text()}`));
  page.on('pageerror', e => logs.push(`[pageerror] ${e.message}`));
  await page.goto(url).catch(e => logs.push('[goto] ' + e.message));
  await page.waitForTimeout(wait);
  const text = await page.evaluate(() => document.body ? document.body.innerText : '').catch(() => '');
  if (shot) await page.screenshot({ path: shot });
  const finalUrl = page.url();
  await page.close();
  return { text, reqs, logs, finalUrl };
}
export function show(title, r) {
  console.log(`===== ${title}`);
  console.log('最终地址：' + r.finalUrl.replace('http://localhost:5080', 'http://localhost:5080'));
  console.log('--- 页面文字\n' + r.text.trim());
  console.log('--- 请求\n' + r.reqs.join('\n'));
  if (r.logs.length) console.log('--- 控制台\n' + r.logs.join('\n'));
}
