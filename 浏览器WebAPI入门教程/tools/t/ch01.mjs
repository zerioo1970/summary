// 第 1 章实测：用无头 Chromium 打开页面，记录正文要引用的输出
import pw from '/inner_container/opt/toolchains/.nvm/versions/node/v24.24.0/lib/node_modules/@playwright/mcp/node_modules/playwright-core/index.js';
const { chromium } = pw;
import fs from 'node:fs';
import path from 'node:path';

const CODE = '/projects/sandbox/summary/浏览器WebAPI入门教程/code/ch01';
const IMG = '/projects/sandbox/summary/浏览器WebAPI入门教程/docs/images';
const TMP = '/projects/sandbox/.tools/ch01/tmp';
fs.mkdirSync(TMP, { recursive: true });
fs.mkdirSync(IMG, { recursive: true });

const browser = await chromium.launch({
  executablePath: '/inner_container/opt/playwright/chromium_headless_shell-1232/chrome-headless-shell-linux64/chrome-headless-shell',
});
const url = (p) => 'file://' + p;

async function open(file, log) {
  const page = await browser.newPage({ viewport: { width: 480, height: 220 } });
  page.on('console', (m) => log.push('[console.' + m.type() + '] ' + m.text()));
  page.on('pageerror', (e) => log.push('[pageerror] ' + e.name + ': ' + e.message));
  await page.goto(url(file));
  return page;
}

// 1. hello.html：点击前后，文件和 DOM
{
  const log = [];
  const page = await open(path.join(CODE, 'hello.html'), log);
  const t = () => page.textContent('#price');
  console.log('初始:', await t());
  await page.screenshot({ path: path.join(IMG, 'ch01-01-打开页面.png') });
  await page.click('#btn');
  console.log('点 1 次:', await t());
  await page.click('#btn');
  console.log('点 2 次:', await t());
  await page.screenshot({ path: path.join(IMG, 'ch01-02-点两次后.png') });
  const file = fs.readFileSync(path.join(CODE, 'hello.html'), 'utf8');
  console.log('文件里仍是 3800:', file.includes('探头 A：3800 元'), ' 文件里有 4598:', file.includes('4598'));
  console.log('DOM 的 #price:', await page.evaluate(() => document.querySelector('#price').outerHTML));
  await page.reload();
  console.log('刷新后:', await t());
  // Console 里可以运行的表达式
  const r = await page.evaluate(() => ({
    bodyChildren: Array.from(document.body.children).map((e) => e.tagName),
    titleText: document.querySelector('#title').textContent,
    windowDoc: window.document === document,
    alert: typeof window.alert,
    fetch: typeof fetch,
    localStorage: typeof localStorage,
    setTimeout: typeof setTimeout,
    Math: typeof Math,
    JSON: typeof JSON,
    MathOnWindow: 'Math' in window,
    nodeName: document.nodeName,
    htmlFirst: document.documentElement.tagName,
    pChild: document.querySelector('#price').firstChild.nodeName,
  }));
  console.log('Console 表达式:', JSON.stringify(r));
  await page.evaluate(() => { document.querySelector('#title').textContent = '超声产品价格表'; });
  console.log('练习1 改标题:', await page.textContent('#title'));
  await page.reload();
  console.log('练习1 刷新后:', await page.textContent('#title'));
  console.log('日志:', log);
  await page.close();
}

// 2. 改坏的几个版本
const src = fs.readFileSync(path.join(CODE, 'hello.html'), 'utf8');
const bad = {
  'bad-id': src.replace("querySelector('#price')", "querySelector('#prise')"),
  'bad-method': src.replace("document.querySelector('#btn')", "document.querySeletor('#btn')"),
  'bad-window': src.replace("let price = 3800;", "let price = 3800;\n    windows.alert('hi');"),
};
for (const [name, html] of Object.entries(bad)) {
  const f = path.join(TMP, name + '.html');
  fs.writeFileSync(f, html);
  const log = [];
  const page = await open(f, log);
  try { await page.click('#btn', { timeout: 1000 }); } catch (e) { log.push('click 失败'); }
  console.log(name, '初始文字:', await page.textContent('#price'), log);
  await page.close();
}

// 3. table.html：浏览器补 tbody
{
  const log = [];
  const page = await open(path.join(CODE, 'table.html'), log);
  const file = fs.readFileSync(path.join(CODE, 'table.html'), 'utf8');
  console.log('文件里有 tbody:', file.includes('<tbody'), ' DOM 里有 tbody:', await page.evaluate(() => !!document.querySelector('tbody')));
  console.log('DOM table:', await page.evaluate(() => document.querySelector('table').outerHTML));
  await page.screenshot({ path: path.join(IMG, 'ch01-03-表格页面.png') });
  await page.close();
}

// 4. var name 陷阱
{
  const f = path.join(TMP, 'var-name.html');
  fs.writeFileSync(f, `<!DOCTYPE html><meta charset="utf-8"><script>
var name = 123;
console.log(typeof name, name, window.name);
var price = 3800;
console.log(window.price);
</script><script>
let total = 5;
console.log(window.total);
</script>`);
  const log = [];
  const page = await open(f, log);
  console.log('var name:', log);
  await page.close();
}

// 5. 练习 2 答案
{
  const log = [];
  const page = await open(path.join(CODE, 'answers/restore.html'), log);
  await page.click('#btn'); await page.click('#btn');
  console.log('练习2 两次涨价:', await page.textContent('#price'));
  await page.click('#reset');
  console.log('练习2 恢复:', await page.textContent('#price'));
  await page.click('#btn');
  console.log('练习2 再涨价:', await page.textContent('#price'));
  // 错误做法：只改文字不改变量
  const wrong = fs.readFileSync(path.join(CODE, 'answers/restore.html'), 'utf8').replace("      price = originalPrice;\n      priceText.textContent = '探头 A：' + price + ' 元';", "      priceText.textContent = '探头 A：' + originalPrice + ' 元';");
  const f = path.join(TMP, 'restore-wrong.html'); fs.writeFileSync(f, wrong);
  const p2 = await open(f, log);
  await p2.click('#btn'); await p2.click('#btn'); await p2.click('#reset');
  console.log('错误版 恢复:', await p2.textContent('#price'));
  await p2.click('#btn');
  console.log('错误版 再涨价:', await p2.textContent('#price'));
  console.log('日志:', log);
}

await browser.close();
