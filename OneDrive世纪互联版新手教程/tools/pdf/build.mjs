// OneDrive世纪互联版新手教程/tools/pdf/build.mjs
// 把 README（阅读说明）+ 全部章节 + 附录合成一个带封面、目录、书签、页码的 PDF。
// 用法：cd OneDrive世纪互联版教程 && HOME=/projects/sandbox/.tools/home node tools/pdf/build.mjs
// 依赖：marked（MARKED 指向，默认 /projects/sandbox/.tools/pdf/node_modules/marked）、
//       mermaid.min.js、playwright-core、无头 Chromium、Noto Sans SC 字体（放在 $HOME/.fonts）。
// 输出：pdf/OneDrive世纪互联版新手教程.pdf
import { createRequire } from 'node:module';
import { readFileSync, writeFileSync, readdirSync, mkdirSync } from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
const require = createRequire(import.meta.url);
const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
const { marked } = require(process.env.MARKED || '/projects/sandbox/.tools/pdf/node_modules/marked');
const { chromium } = require(process.env.PWCORE ||
  '/inner_container/opt/toolchains/.nvm/versions/node/v24.24.0/lib/node_modules/@playwright/mcp/node_modules/playwright-core');
const CHROME = process.env.CHROME ||
  '/inner_container/opt/playwright/chromium_headless_shell-1232/chrome-headless-shell-linux64/chrome-headless-shell';
const MERMAID = process.env.MERMAID || '/projects/sandbox/.tools/mm/node_modules/mermaid/dist/mermaid.min.js';
const DATE = process.env.BOOKDATE || '2026 年 12 月';

const docs = readdirSync(path.join(ROOT, 'docs')).filter(f => f.endsWith('.md'));
const fileOf = key => docs.find(f => f.startsWith(key + '-'));
const idOf = key => key.startsWith('第') ? 'ch' + key.slice(1, 3) : 'apx' + key.slice(2);

// 字体里没有的符号换成有的
const fixSym = s => s.replace(/\uFE0F/g, '').replace(/📌/g, '■').replace(/👉\s*/g, '→ ')
  .replace(/✔/g, '√').replace(/✅/g, '√').replace(/⭐/g, '★');

function md2html(md, dir = 'docs') {
  let h = marked.parse(fixSym(md), { gfm: true });
  h = h.replace(/<pre><code class="language-mermaid">([\s\S]*?)<\/code><\/pre>/g, '<div class="mermaid">$1</div>');
  h = h.replace(/href="((?:第\d\d章|附录[A-Z])-[^"]*?\.md)"/g, (m, f) => {
    const key = decodeURIComponent(f).match(/^(第\d\d章|附录[A-Z])/)[1];
    return `href="#${idOf(key)}"`;
  });
  h = h.replace(/href="详细目录\.md"/g, 'href="#toc"');
  h = h.replace(/src="images\//g, `src="../../../${dir}/images/`);
  return h;
}

// 1. 从详细目录读部分和章节
const toc = readFileSync(path.join(ROOT, '详细目录.md'), 'utf8');
const parts = [];
for (const blk of toc.split(/^## /m).slice(1)) {
  const title = blk.split('\n')[0].trim();
  const chs = [...blk.matchAll(/^### (第\d\d章|附录[A-Z])　(.+)$/gm)].map(m => {
    const star = m[2].includes('⭐');
    return { key: m[1], name: m[2].replace(/\s*⭐.*$/, '').trim(), star, opt: m[2].includes('按情况选') };
  });
  if (chs.length) parts.push({ title, chs });
}

// 2. 阅读说明（取 README 的几节）
const readme = readFileSync(path.join(ROOT, 'README.md'), 'utf8');
const sec = name => { const m = readme.match(new RegExp(`^## ${name}\\n([\\s\\S]*?)(?=^## )`, 'm')); return m ? m[1] : ''; };
const intro = `<section class="intro" id="intro"><h1>阅读说明</h1>
${md2html('## 这本书讲什么\n\n' + readme.split('\n')[2] + '\n\n## 版本基线\n' + sec('版本基线') + '## 写给谁\n' + sec('写给谁') +
  '## 写法\n' + sec('写法') + '## 阅读路径\n' + sec('阅读路径').replace('目录里带 ⭐', '目录里带 ★'))}
</section>`;

// 3. 目录
let tocHtml = '<section class="toc" id="toc"><h1>目　录</h1>';
tocHtml += `<div class="ti lv1"><a href="#intro">阅读说明</a><span class="dots"></span><span class="pg" data-id="intro"></span></div>`;
parts.forEach((p, i) => {
  const pid = 'part' + (i + 1);
  tocHtml += `<div class="ti lv1"><a href="#${pid}">${p.title}</a><span class="dots"></span><span class="pg" data-id="${pid}"></span></div>`;
  for (const c of p.chs) {
    const id = idOf(c.key);
    tocHtml += `<div class="ti lv2"><a href="#${id}">${c.key}　${c.name}${c.star ? '<span class="star">★</span>' : ''}</a><span class="dots"></span><span class="pg" data-id="${id}"></span></div>`;
  }
});
tocHtml += (parts.some(p => p.chs.some(c => c.star)) ? '<p class="toc-note">★ 表示最短路径的章节（第 11、12 章按情况选其中一章）。</p>' : '') + '</section>';

// 4. 正文
let body = '';
parts.forEach((p, i) => {
  const pid = 'part' + (i + 1);
  const [no, name] = p.title.includes('　') ? p.title.split('　') : ['附录', p.title];
  body += `<section class="part" id="${pid}"><div class="pno">${no}</div><div class="pname">${name === '附录' ? '' : name}</div><ul>` +
    p.chs.map(c => `<li>${c.key}　${c.name}</li>`).join('') + '</ul></section>';
  for (const c of p.chs) {
    const f = fileOf(c.key);
    if (!f) { console.error('缺文件', c.key); process.exit(1); }
    let h = md2html(readFileSync(path.join(ROOT, 'docs', f), 'utf8'));
    h = h.replace(/<h1>/, `<h1 id="${idOf(c.key)}">`);
    body += `<section class="chapter">${h}</section>`;
  }
});

const cover = `<section class="cover">
  <div class="band"><div class="cloud"></div></div>
  <div class="ctitle">OneDrive 世纪互联版<br/>新手教程</div>
  <div class="csub">第一天登录设置 · 日常使用 · 删错找回 · 遇到问题怎么办</div>
  <div class="cline"></div>
  <table class="cmeta">
    <tr><td>适用</td><td>由世纪互联运营的 Microsoft 365 · Windows 11 · Microsoft Edge</td></tr>
    <tr><td>读者</td><td>公司里的普通员工，不懂技术也能看懂</td></tr>
    <tr><td>内容</td><td>15 章 + 附录 A、B，配界面示意图和流程图</td></tr>
  </table>
  <div class="cnote">书中界面图均为示意图，与真实界面可能有细节差异；带 ⚠ 的地方未能实机核对，以你看到的为准。<br/>示例中的公司「示例科技」、员工张三等均为虚构。</div>
  <div class="cdate">${DATE}</div>
</section>`;

const css = readFileSync(path.join(ROOT, 'tools/pdf/book.css'), 'utf8');
const html = `<!doctype html><html lang="zh-CN"><head><meta charset="utf-8"><title>OneDrive 世纪互联版新手教程</title>
<style>${css}</style></head><body>${cover}${tocHtml}${intro}${body}</body></html>`;
const outDir = path.join(ROOT, 'tools/pdf/out'); mkdirSync(outDir, { recursive: true });
const htmlPath = path.join(outDir, 'book.html');
writeFileSync(htmlPath, html);
console.log('HTML 已生成', Math.round(html.length / 1024), 'KB');

// 5. 渲染
const browser = await chromium.launch({ executablePath: CHROME, args: ['--no-sandbox'] });
const page = await browser.newPage();
await page.goto('file://' + htmlPath, { waitUntil: 'load', timeout: 120000 });
await page.addScriptTag({ path: MERMAID });
const mmErr = await page.evaluate(async () => {
  mermaid.initialize({ startOnLoad: false, theme: 'neutral', fontFamily: 'Noto Sans SC, Noto Sans' });
  try { await mermaid.run({ querySelector: '.mermaid' }); return 0; } catch (e) { return String(e); }
});
if (mmErr) console.error('Mermaid 出错', mmErr);
await page.evaluate(() => Promise.all([...document.images].map(i => i.complete ? 1 : new Promise(r => { i.onload = i.onerror = r; }))));
const footer = `<div style="width:100%;font-size:8px;color:#888;padding:0 16mm;display:flex;justify-content:space-between;font-family:'Noto Sans SC'">
<span>OneDrive 世纪互联版新手教程</span><span><span class="pageNumber"></span></span></div>`;
const opts = { format: 'A4', printBackground: true, displayHeaderFooter: true, headerTemplate: '<span></span>',
  footerTemplate: footer, margin: { top: '16mm', bottom: '16mm', left: '16mm', right: '16mm' }, outline: true, tagged: true };

// 第一遍：只为得到各章的页码
const bad = await page.evaluate(() => [...document.images].filter(i => !i.naturalWidth).length);
if (bad) { console.error('有', bad, '张图片没加载出来'); process.exit(1); }
const pass1 = path.join(outDir, 'pass1.pdf');
await page.pdf({ ...opts, path: pass1 });
console.log('第一遍完成');
const { execFileSync } = await import('node:child_process');
const pages = JSON.parse(execFileSync('python3', [path.join(ROOT, 'tools/pdf/pages.py'), pass1],
  { env: { ...process.env, PYTHONPATH: process.env.PYTHONPATH || '/projects/sandbox/.tools/pylib' } }).toString());
const missing = await page.evaluate(pg => {
  let miss = [];
  document.querySelectorAll('.pg').forEach(s => { const n = pg[s.dataset.id]; if (n) s.textContent = n; else miss.push(s.dataset.id); });
  return miss;
}, pages);
if (missing.length) console.error('找不到页码：', missing.join(' '));
mkdirSync(path.join(ROOT, 'pdf'), { recursive: true });
const out = path.join(ROOT, 'pdf', 'OneDrive世纪互联版新手教程.pdf');
await page.pdf({ ...opts, path: out });
writeFileSync(path.join(outDir, 'outline.json'), JSON.stringify({ pages, parts: parts.map((p, i) => ({ id: 'part' + (i + 1), title: p.title, chs: p.chs.map(c => ({ id: idOf(c.key), title: c.key + '　' + c.name })) })) }));
await browser.close();
execFileSync('python3', [path.join(ROOT, 'tools/pdf/post.py'), out, path.join(outDir, 'outline.json')], { stdio: 'inherit', env: { ...process.env, PYTHONPATH: process.env.PYTHONPATH || '/projects/sandbox/.tools/pylib' } });
console.log('完成：', out, '共', Object.keys(pages).length, '个目标');
