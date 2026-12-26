// 把整本教程合成一个 PDF：封面 + 带页码的目录 + 全部章节和附录 + PDF 书签。
// 用法：bash tools/pdf/build.sh   （输出 Teams世纪互联版教程.pdf 到教程根目录）
// 第一遍生成 PDF 后，用 pages.py 读出书签里每章的页码，第二遍把页码填进目录。
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { pathToFileURL, fileURLToPath } from 'node:url';

const req = createRequire(process.env.PDFMOD + '/');
const { marked } = req('marked');
const pw = req(process.env.PWCORE);

const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..');
const DOCS = path.join(ROOT, 'docs');
const OUT = process.argv[2];
const PAGES = process.argv[3] && fs.existsSync(process.argv[3]) ? JSON.parse(fs.readFileSync(process.argv[3], 'utf8')) : {};

// 从 README 的「## 目录」读出部分和章节顺序
const readme = fs.readFileSync(path.join(ROOT, 'README.md'), 'utf8');
const tocPart = readme.split('## 目录')[1];
const parts = [];
for (const line of tocPart.split('\n')) {
  let m = line.match(/^### (.+)/);
  if (m) { parts.push({ title: m[1].trim(), items: [] }); continue; }
  m = line.match(/^- \[(.+?)\]\(docs\/(.+?\.md)\)/);
  if (m) parts.at(-1).items.push({ title: m[1], file: m[2] });
}
const idOf = f => {
  const m = f.match(/^第(\d+)章/);
  return m ? 'ch' + m[1] : 'apx' + f.match(/^附录([A-E])/)[1];
};
const fileIds = {};
for (const p of parts) for (const it of p.items) { it.id = idOf(it.file); fileIds[it.file] = it.id; }

const esc = s => s.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
const fixText = s => s.replace(/📌\s*/g, '').replace(/💡\s*/g, '提示：').replace(/✅/g, '√');

function chapterHtml(it) {
  let md = fs.readFileSync(path.join(DOCS, it.file), 'utf8');
  md = fixText(md);
  // 去掉每章最后的「下一章」，PDF 里按顺序往下读即可
  md = md.replace(/\n## 下一章[\s\S]*$/, '\n');
  let html = marked.parse(md);
  // 标题降一级：章 h2、节 h3；### 及以下改成不进书签的样式段落
  html = html.replace(/<(\/?)h([1-6])>/g, (_, sl, n) => {
    n = Number(n);
    if (n === 1) return `<${sl}h2>`;
    if (n === 2) return `<${sl}h3>`;
    return sl ? '</p>' : `<p class="h${n + 1}">`;
  });
  html = html.replace('<h2>', `<h2 id="${it.id}">`);
  // 图片改成绝对路径
  html = html.replace(/src="images\/([^"]+)"/g, (_, f) =>
    `src="${pathToFileURL(path.join(DOCS, 'images', decodeURIComponent(f))).href}"`);
  // 章节之间的链接改成 PDF 内部跳转
  html = html.replace(/href="([^"#]+\.md)(#[^"]*)?"/g, (m, f) => {
    const id = fileIds[decodeURIComponent(f)];
    return id ? `href="#${id}"` : m;
  });
  return `<section class="chapter">${html}</section>`;
}

// README 里开头几节（写给谁、写法、阅读路径）放在目录后面当「使用说明」
let intro = readme.split('## 进度')[0].split('\n').slice(1).join('\n');
intro = intro.replace(/## 文件命名[\s\S]*?(?=## )/, '').replace(/^每一节小节的内容见.*$/m, '');
intro = intro.replace(/\[([^\]]+)\]\((?:docs\/)?(详细目录\.md|docs\/[^)]+)\)/g, '$1');
intro = marked.parse(fixText(intro)).replace(/<(\/?)h2>/g, '<$1h3>');

const tocHtml = parts.map(p => `
  <div class="toc-part">${esc(p.title)}</div>
  ${p.items.map(it => `<div class="toc-item"><a href="#${it.id}">${esc(it.title)}</a><span class="dots"></span><span class="pg">${PAGES[it.title] ?? '000'}</span></div>`).join('')}`).join('');

const body = parts.map(p => `
  <section class="part"><h1>${esc(p.title)}</h1></section>
  ${p.items.map(chapterHtml).join('')}`).join('');

const today = new Date().toISOString().slice(0, 10);
const doc = `<!doctype html><html lang="zh-CN"><head><meta charset="utf-8">
<title>Teams 世纪互联版使用教程</title>
<style>
@page { size: A4; margin: 18mm 16mm 18mm 16mm; }
body { font-family: "Noto Sans SC", sans-serif; font-size: 10.5pt; line-height: 1.7; color: #222; }
.cover { height: 250mm; display: flex; flex-direction: column; justify-content: center; text-align: center; break-after: page; }
.cover .t { font-size: 30pt; font-weight: 700; color: #4b53bc; }
.cover .s { font-size: 13pt; margin-top: 10mm; color: #555; }
.cover .d { font-size: 10pt; margin-top: 40mm; color: #888; }
.toc { break-after: page; }
.toc h1, .intro h1 { font-size: 18pt; color: #4b53bc; }
.toc-part { font-weight: 700; margin-top: 4mm; font-size: 11pt; }
.toc-item { display: flex; font-size: 10pt; line-height: 1.75; padding-left: 6mm; }
.toc-item a { color: #222; text-decoration: none; }
.toc-item .dots { flex: 1; border-bottom: 1px dotted #aaa; margin: 0 2mm 1.2mm; }
.toc-item .pg { width: 9mm; text-align: right; }
.intro { break-after: page; }
.part { break-before: page; height: 240mm; display: flex; align-items: center; justify-content: center; }
.part h1 { font-size: 24pt; color: #4b53bc; }
.chapter { break-before: page; }
h2 { font-size: 17pt; color: #4b53bc; border-bottom: 2px solid #4b53bc; padding-bottom: 2mm; }
h3 { font-size: 13pt; margin-top: 7mm; color: #333; border-left: 4px solid #4b53bc; padding-left: 2mm; break-after: avoid; }
p.h4 { font-size: 11pt; font-weight: 700; margin-top: 5mm; break-after: avoid; }
p.h5, p.h6 { font-weight: 700; break-after: avoid; }
img { display: block; max-width: 100%; margin: 3mm auto 0; break-inside: avoid; }
img + em, p > em:only-child { display: block; text-align: center; color: #888; font-size: 9pt; }
table { border-collapse: collapse; width: 100%; font-size: 9.5pt; margin: 3mm 0; }
th, td { border: 1px solid #ccc; padding: 1.2mm 2mm; vertical-align: top; }
th { background: #eef0fb; }
tr { break-inside: avoid; }
blockquote { margin: 3mm 0; padding: 2mm 4mm; background: #f5f6fb; border-left: 4px solid #8b8fd6; color: #444; }
code { font-family: "Noto Sans SC", monospace; background: #f2f2f2; padding: 0 1mm; font-size: 9.5pt; }
pre { background: #f6f6f6; padding: 3mm; white-space: pre-wrap; word-break: break-all; font-size: 9pt; break-inside: avoid; }
pre code { background: none; padding: 0; }
a { color: #3a46b0; text-decoration: none; word-break: break-all; }
</style></head><body>
<div class="cover"><div class="t">Teams 世纪互联版使用教程</div>
<div class="s">给公司员工：聊天、团队和频道、文件、会议、通话、手机、问题处理<br>给 IT 管理员：Teams 管理中心</div>
<div class="d">示例公司「示例科技」、人名和账号均为虚构 · 生成日期 ${today}</div></div>
<div class="toc"><h1>目录</h1>${tocHtml}</div>
<div class="intro"><h1>使用说明</h1>${intro}</div>
${body}
</body></html>`;

const htmlPath = OUT.replace(/\.pdf$/, '.html');
fs.writeFileSync(htmlPath, doc);

const browser = await pw.chromium.launch({ executablePath: process.env.CHROME });
const page = await browser.newPage();
await page.goto(pathToFileURL(htmlPath).href, { waitUntil: 'load', timeout: 120000 });
// 示意图按 2 倍图截取，PDF 里按一半宽度显示
await page.evaluate(() => {
  for (const img of document.images) img.style.width = Math.round(img.naturalWidth / 2) + 'px';
});
await page.pdf({
  path: OUT, format: 'A4', printBackground: true, outline: true, tagged: true,
  displayHeaderFooter: true,
  headerTemplate: '<div></div>',
  footerTemplate: '<div style="width:100%;text-align:center;font-size:8pt;color:#888;font-family:Noto Sans SC"><span class="pageNumber"></span> / <span class="totalPages"></span></div>',
  margin: { top: '16mm', bottom: '18mm', left: '16mm', right: '16mm' },
});
await browser.close();
fs.unlinkSync(htmlPath);
console.log('生成', OUT);
