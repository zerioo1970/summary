// 把整份说明（README + 第 1–23 章 + 附录 A–F）合成一个 PDF。
// 用法：bash tools/pdf.sh            输出：M365加域电脑注册登录授权说明.pdf
// 依赖：marked、mermaid（/projects/sandbox/.tools/mm）、playwright-core、Noto Sans SC 字体（HOME/.fonts）
import { createRequire } from 'node:module';
import { readFileSync, readdirSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';

const require = createRequire(import.meta.url);
const MM = '/projects/sandbox/.tools/mm/node_modules';
const { marked } = await import(MM + '/marked/lib/marked.esm.js');
const { chromium } = require(process.env.PWCORE);
const chrome = process.env.CHROME ||
  '/inner_container/opt/playwright/chromium_headless_shell-1232/chrome-headless-shell-linux64/chrome-headless-shell';

const ROOT = resolve(process.argv[2] || '.');
// 简化版等其他文档：在文档目录里放 pdf.json，覆盖下面的默认值
import { existsSync } from 'node:fs';
const CFG = existsSync(join(ROOT, 'pdf.json')) ? JSON.parse(readFileSync(join(ROOT, 'pdf.json'), 'utf8')) : {};
const OUT = join(ROOT, CFG.out || 'M365加域电脑注册登录授权说明.pdf');
const PREFIX = CFG.prefix || '';
const GH = 'https://github.com/zerioo1970/summary/blob/docs/m365-hybrid-join-guide/M365%E5%8A%A0%E5%9F%9F%E7%94%B5%E8%84%91%E6%B3%A8%E5%86%8C%E7%99%BB%E5%BD%95%E6%8E%88%E6%9D%83%E8%AF%B4%E6%98%8E/';

const docs = readdirSync(join(ROOT, 'docs')).filter(f => f.endsWith('.md'))
  .sort((a, b) => key(a) - key(b) || a.localeCompare(b, 'zh'));
function key(f) { let m = f.match(/^第(\d+)章/); if (m) return +m[1]; m = f.match(/^故障(\d+)/); if (m) return 10 + +m[1]; return f.startsWith('第三部分导读') ? 10.5 : 100; }
const files = [{ name: 'README.md', path: join(ROOT, 'README.md'), dir: '' },
  ...docs.map(f => ({ name: f, path: join(ROOT, 'docs', f), dir: 'docs/' }))];
const idOf = new Map(files.map((f, i) => [f.name, 'f' + i]));

// 第一部分 … 第四部分、附录 的分组标题
const parts = [[1, '第一部分　原理：从开机到 Office 激活'], [5, '第二部分　每一步的原理和操作'],
  [11, '第三部分　常见问题和解决办法'], [23, '第四部分　补充操作']];

let toc = '', body = '', n = 0;
// 第二遍运行时读取第一遍得到的页码（tools/pdf.sh 负责两遍）
const PAGES = process.env.PAGES ? JSON.parse(readFileSync(process.env.PAGES, 'utf8')) : {};
const order = [];
const li = (id, text, cls = '') => { order.push([id, text]); return `<li${cls ? ` class="${cls}"` : ''}><a href="#${id}"><span>${text.replace(/<[^>]+>/g, '')}</span><span class="pg">${PAGES[id] || ''}</span></a></li>`; };
for (const [i, f] of files.entries()) {
  let md = readFileSync(f.path, 'utf8');
  if (i === 0) {
    // README 里只给仓库读者看的部分，PDF 里去掉
    for (const sec of ['文件命名', '进度', '目录', '文件说明']) md = md.replace(new RegExp(`\\n## ${sec}\\n[\\s\\S]*?(?=\\n## |$)`), '\n');
    md = md.replace(/\n\*\*整份打印或离线阅读\*\*[^\n]*\n/, '\n').replace(/每一节小节的内容见 \[详细目录\]\(详细目录\.md\)。\n/, '');
  }
  const title = (md.match(/^# (.+)$/m) || [, f.name])[1];
  const ch = f.name.startsWith('第三部分导读') ? 11 : +(f.name.match(/^第(\d+)章/) || [])[1];
  const firstOfPart = !(ch === 11 && f.name.startsWith('第11章'));
  const part = CFG.parts ? (CFG.parts.find(p => f.name.startsWith(p[0])) ? [f.name, CFG.parts.find(p => f.name.startsWith(p[0]))[1]] : undefined)
    : firstOfPart ? parts.find(p => p[0] === ch) : undefined;
  const pid = 'p' + (CFG.parts ? i : ch);
  if (part) { body += `<div class="part" id="${pid}"><div class="parttitle">${part[1]}</div></div>`; toc += li(pid, part[1], 'tp'); }
  if (f.name === docs.find(d => d.startsWith('附录'))) { body += `<div class="part" id="papx"><div class="parttitle">附录</div></div>`; toc += li('papx', '附录', 'tp'); }
  toc += li(idOf.get(f.name), i === 0 ? title : title); order[order.length - 1][1] = title;

  // Mermaid 代码块先换成占位，渲染时再画
  md = md.replace(/```mermaid\n([\s\S]*?)```/g, (_, c) => `<pre class="mermaid">${c.replace(/</g, '&lt;')}</pre>`);
  let html = marked.parse(md, { gfm: true });
  // 图片：改成本地绝对路径
  html = html.replace(/<img src="([^"]+)"/g, (m, s) => /^https?:/.test(s) ? m : `<img src="${pathToFileURL(join(ROOT, f.dir, decodeURI(s))).href}"`);
  // 链接：指向其他 md 的改成 PDF 内部跳转；指向代码等文件的改成 GitHub 链接
  html = html.replace(/<a href="([^"#]*?)(#[^"]*)?"/g, (m, href, hash) => {
    if (!href || /^(https?:|mailto:)/.test(href)) return m;
    const target = decodeURI(href).split('/').pop();
    if (idOf.has(target)) return `<a href="#${idOf.get(target)}"`;
    if (target === '详细目录.md') return '<a href="#toc"';
    const rel = resolve('/', PREFIX, f.dir, decodeURI(href)).slice(1);
    return `<a href="${GH}${encodeURI(rel)}"`;
  });
  const afterPart = part || f.name === docs.find(d => d.startsWith('附录'));
  body += `<section class="doc${afterPart ? ' nobreak' : ''}" id="${idOf.get(f.name)}">${html}</section>`;
  n++;
}

const css = `
@page { size: A4; margin: 18mm 16mm 18mm 16mm; }
body { font-family: "Noto Sans SC", sans-serif; font-size: 10.5pt; line-height: 1.65; color: #222; }
h1 { font-size: 20pt; border-bottom: 2px solid #2b579a; padding-bottom: 4px; color: #1f3d6b; }
h2 { font-size: 14.5pt; color: #2b579a; margin-top: 1.4em; border-bottom: 1px solid #dde3ee; padding-bottom: 2px; }
h3 { font-size: 12pt; margin-top: 1.2em; }
h2, h3, h4 { break-after: avoid; }
section.doc { break-before: page; }
.part { break-before: page; }
section.doc.nobreak { break-before: avoid; }
.parttitle { font-size: 13pt; font-weight: bold; color: #fff; background: #2b579a; padding: 6px 12px; margin-bottom: 10px; border-radius: 3px; }
table { border-collapse: collapse; width: 100%; margin: 8px 0; font-size: 9.5pt; }
th, td { border: 1px solid #c9d1de; padding: 4px 6px; vertical-align: top; text-align: left; word-break: break-word; }
th { background: #eef2f8; }
tr { break-inside: avoid; }
code { font-family: "Noto Sans Mono", "Noto Sans SC", monospace; font-size: 9pt; background: #f3f4f6; padding: 0 3px; border-radius: 3px; overflow-wrap: anywhere; }
pre { background: #f6f8fa; border: 1px solid #e1e4e8; padding: 8px 10px; white-space: pre-wrap; overflow-wrap: break-word; font-size: 8pt; break-inside: avoid; }
pre code { overflow-wrap: break-word; }
pre code { background: none; padding: 0; }
pre.mermaid { background: none; border: none; text-align: center; }
pre.mermaid svg { max-width: 100%; height: auto; max-height: 150mm; }
img { max-width: 100%; display: block; margin: 6px auto; break-inside: avoid; }
blockquote { border-left: 4px solid #9fb3d1; margin: 8px 0; padding: 4px 12px; color: #444; background: #f7f9fc; }
a { color: #1f5fbf; text-decoration: none; }
.cover { height: 250mm; display: flex; flex-direction: column; justify-content: center; text-align: center; }
.cover h1 { border: none; font-size: 26pt; line-height: 1.4; }
.cover p { font-size: 12pt; color: #555; }
#toc { break-before: page; }
#toc ol { list-style: none; padding-left: 0; }
#toc li { margin: 3px 0; }
#toc a { display: flex; color: #222; }
#toc a span:first-child { flex: 1; }
#toc .pg { color: #555; padding-left: 12px; }
td:first-child, th:first-child { min-width: 4.5em; }
#toc li.tp { margin-top: 12px; font-weight: bold; color: #1f3d6b; }
`;
const today = new Date().toISOString().slice(0, 10);
const page = `<!DOCTYPE html><html lang="zh-CN"><head><meta charset="utf-8"><style>${css}</style></head><body>
<div class="cover"><h1>${CFG.title || '世纪互联版 Microsoft 365 E3<br/>加域电脑的注册、登录与授权说明'}</h1>
<p>读者：公司员工、IT 管理员</p><p>${CFG.scope || '第 1–23 章 + 附录 A–F'}</p><p>生成日期：${today}</p>
<p style="font-size:10pt">在线版（含检查脚本下载）：github.com/zerioo1970/summary，分支 docs/m365-hybrid-join-guide</p></div>
<div id="toc"><h1>目录</h1><ol>${toc}</ol></div>
${body}</body></html>`;
const tmp = join(ROOT, '.pdf-build.html');
writeFileSync(tmp, page);
writeFileSync(join(ROOT, '.pdf-order.json'), JSON.stringify(order));

const browser = await chromium.launch({ executablePath: chrome, args: ['--no-sandbox', '--allow-file-access-from-files'] });
const pg = await browser.newPage();
await pg.goto(pathToFileURL(tmp).href, { waitUntil: 'load' });
await pg.addScriptTag({ path: MM + '/mermaid/dist/mermaid.min.js' });
const r = await pg.evaluate(async () => {
  mermaid.initialize({ startOnLoad: false, theme: 'default', flowchart: { htmlLabels: true } });
  await mermaid.run({ querySelector: 'pre.mermaid' });
  await document.fonts.ready;
  // 很高的图（例如整页的流程总图）：把它所在小节的标题挪到新的一页，避免上一页留下大片空白
  for (const im of document.images) {
    if (!im.complete) await new Promise(r => { im.onload = im.onerror = r; });
    const w = Math.min(im.naturalWidth, 680), h = im.naturalHeight * w / (im.naturalWidth || 1);
    if (h < 700) continue;
    let e = im.closest('p') || im;
    for (let k = 0; k < 4 && e; k++) { e = e.previousElementSibling; if (e && /^H[23]$/.test(e.tagName)) { e.style.breakBefore = 'page'; break; } }
  }
  const imgs = [...document.images];
  await Promise.all(imgs.map(i => i.complete ? 0 : new Promise(r => { i.onload = i.onerror = r; })));
  return { mm: document.querySelectorAll('pre.mermaid svg').length, mmAll: document.querySelectorAll('pre.mermaid').length,
           img: imgs.length, broken: imgs.filter(i => !i.naturalWidth).map(i => i.src) };
});
console.log('文件', n, '个；Mermaid', r.mm, '/', r.mmAll, '；图片', r.img, '张，坏图', r.broken.length, r.broken.slice(0, 5));
await pg.pdf({ path: OUT, format: 'A4', printBackground: true, outline: true, tagged: true,
  displayHeaderFooter: true, margin: { top: '18mm', bottom: '18mm', left: '16mm', right: '16mm' },
  headerTemplate: '<div style="font-size:8px;width:100%;text-align:right;padding-right:16mm;color:#888;font-family:Noto Sans SC">' + (CFG.header || '世纪互联版 M365 加域电脑注册登录授权说明') + '</div>',
  footerTemplate: '<div style="font-size:8px;width:100%;text-align:center;color:#888;font-family:Noto Sans SC"><span class="pageNumber"></span> / <span class="totalPages"></span></div>' });
await browser.close();
console.log('已生成', OUT);
