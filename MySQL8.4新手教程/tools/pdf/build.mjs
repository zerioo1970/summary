import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
import { marked } from 'marked';
import pw from '/inner_container/opt/toolchains/.nvm/versions/node/v24.24.0/lib/node_modules/@playwright/mcp/node_modules/playwright-core/index.js';

const here = path.dirname(fileURLToPath(import.meta.url));
const root = path.resolve(here, '../..');
const docsDir = path.join(root, 'docs');
const output = path.join(root, 'MySQL8.4新手教程.pdf');
const htmlOutput = path.join(here, 'book.html');
const browserExe = '/inner_container/opt/playwright/chromium_headless_shell-1232/chrome-headless-shell-linux64/chrome-headless-shell';
const fontDir = '/projects/sandbox/.tools/home/.fonts';
const githubBase = 'https://github.com/zerioo1970/summary/blob/docs/mysql84-beginner-tutorial/MySQL8.4新手教程/';

function chapterNumber(name) {
  const m = name.match(/^第(\d+)章-/);
  return m ? Number(m[1]) : 999;
}

const chapterFiles = fs.readdirSync(docsDir)
  .filter(n => /^第\d+章-.*\.md$/.test(n))
  .sort((a, b) => chapterNumber(a) - chapterNumber(b));
const appendixFiles = fs.readdirSync(docsDir)
  .filter(n => /^附录[A-D]-.*\.md$/.test(n))
  .sort((a, b) => a.localeCompare(b, 'zh-CN'));

if (chapterFiles.length !== 50 || appendixFiles.length !== 4) {
  throw new Error(`文件数量不对：正文 ${chapterFiles.length}，附录 ${appendixFiles.length}`);
}

function firstHeading(file) {
  const text = fs.readFileSync(path.join(docsDir, file), 'utf8');
  return text.match(/^#\s+(.+)$/m)?.[1] ?? file.replace(/\.md$/, '');
}

const records = [
  ...chapterFiles.map((file, i) => ({ file, id: `ch${String(i + 1).padStart(2, '0')}`, title: firstHeading(file), kind: 'chapter' })),
  ...appendixFiles.map(file => ({ file, id: `appendix-${file.match(/^附录([A-D])/)?.[1].toLowerCase()}`, title: firstHeading(file), kind: 'appendix' }))
];
const idByFile = new Map(records.map(r => [path.resolve(docsDir, r.file), r.id]));

function githubUrl(relativeFromRoot) {
  return githubBase + relativeFromRoot.split('/').map(encodeURIComponent).join('/');
}

function makeRenderer(record) {
  const renderer = new marked.Renderer();
  let headingNo = 0;
  renderer.heading = function ({ tokens, depth }) {
    const text = this.parser.parseInline(tokens);
    headingNo += 1;
    return `<h${depth} id="${record.id}-h${headingNo}">${text}</h${depth}>\n`;
  };
  renderer.link = function ({ href, title, tokens }) {
    const text = this.parser.parseInline(tokens);
    let target = href;
    if (!/^(https?:|mailto:|#)/i.test(href)) {
      const clean = decodeURI(href.split('#')[0]);
      const resolved = path.resolve(record.baseDir ?? docsDir, clean);
      if (idByFile.has(resolved)) {
        target = `#${idByFile.get(resolved)}`;
      } else {
        const relativeFromRoot = path.relative(root, resolved).replaceAll(path.sep, '/');
        target = githubUrl(relativeFromRoot);
      }
    }
    const t = title ? ` title="${title.replaceAll('"', '&quot;')}"` : '';
    return `<a href="${target}"${t}>${text}</a>`;
  };
  return renderer;
}

function renderDocument(record) {
  let markdown = fs.readFileSync(path.join(docsDir, record.file), 'utf8');
  markdown = markdown.replace(/\n## 参考答案\n/, '\n<div class="answer-break"></div>\n\n## 参考答案\n');
  const html = marked.parse(markdown, {
    renderer: makeRenderer(record),
    gfm: true,
    breaks: false
  });
  return `<article class="document ${record.kind}" id="${record.id}" data-source="${record.file}">${html}</article>`;
}

const groups = [
  ['第一部分　认识和安装', 1, 5],
  ['第二部分　数据库和表', 6, 10],
  ['第三部分　增删改', 11, 13],
  ['第四部分　查询基础', 14, 18],
  ['第五部分　汇总和分组', 19, 20],
  ['第六部分　多表查询', 21, 25],
  ['第七部分　约束和表设计', 26, 28],
  ['第八部分　索引', 29, 32],
  ['第九部分　事务和锁', 33, 35],
  ['第十部分　视图、存储过程和触发器', 36, 39],
  ['第十一部分　用户和权限', 40, 42],
  ['第十二部分　备份恢复和日常维护', 43, 47],
  ['第十三部分　用 C# 程序连接 MySQL', 48, 50]
];

const toc = groups.map(([name, start, end]) => {
  const links = records.filter(r => r.kind === 'chapter' && chapterNumber(r.file) >= start && chapterNumber(r.file) <= end)
    .map(r => `<li><a href="#${r.id}">${r.title}</a></li>`).join('');
  return `<section class="toc-group"><h2>${name}</h2><ol start="${start}">${links}</ol></section>`;
}).join('') + `<section class="toc-group"><h2>附录</h2><ul>${records.filter(r => r.kind === 'appendix').map(r => `<li><a href="#${r.id}">${r.title}</a></li>`).join('')}</ul></section>`;

const readme = fs.readFileSync(path.join(root, 'README.md'), 'utf8');
let introMd = readme.split(/^## 进度表$/m)[0];
introMd = introMd.replace(/^# .+$/m, '# 使用说明');
const introRecord = { id: 'intro', file: 'README.md', baseDir: root };
const introHtml = marked.parse(introMd, { renderer: makeRenderer(introRecord), gfm: true });

const css = `
@font-face { font-family: "Noto Sans SC"; src: url("${pathToFileURL(path.join(fontDir, 'NotoSansSC-Regular.otf')).href}") format("opentype"); font-weight: 400; }
@font-face { font-family: "Noto Sans SC"; src: url("${pathToFileURL(path.join(fontDir, 'NotoSansSC-Bold.otf')).href}") format("opentype"); font-weight: 700; }
@font-face { font-family: "DejaVu Sans Mono"; src: url("${pathToFileURL(path.join(fontDir, 'DejaVuSansMono.ttf')).href}") format("truetype"); font-weight: 400; }
@font-face { font-family: "DejaVu Sans Mono"; src: url("${pathToFileURL(path.join(fontDir, 'DejaVuSansMono-Bold.ttf')).href}") format("truetype"); font-weight: 700; }
@page { size: A4; margin: 18mm 15mm 20mm; }
* { box-sizing: border-box; }
html { font-family: "Noto Sans SC", sans-serif; font-size: 10pt; color: #202124; line-height: 1.65; }
body { margin: 0; }
a { color: #006b84; text-decoration: none; }
.cover { height: 245mm; display: flex; flex-direction: column; justify-content: center; align-items: center; text-align: center; break-after: page; }
.cover h1 { color: #006f86; font-size: 34pt; margin: 0 0 12mm; letter-spacing: 1px; }
.cover .edition { font-size: 17pt; color: #555; margin-bottom: 28mm; }
.cover .facts { width: 125mm; border-top: 2px solid #f29111; border-bottom: 2px solid #f29111; padding: 7mm 0; font-size: 12pt; line-height: 2; }
.cover .generated { margin-top: 26mm; color: #777; font-size: 9pt; }
.intro { break-after: page; }
.toc { break-after: page; }
.toc > h1 { font-size: 24pt; color: #006f86; border: 0; }
.toc-columns { column-count: 2; column-gap: 12mm; }
.toc-group { break-inside: avoid; margin-bottom: 4mm; }
.toc-group h2 { font-size: 12pt; color: #006f86; border-bottom: 1px solid #aacbd2; padding-bottom: 1mm; margin: 3mm 0 1mm; }
.toc-group ol, .toc-group ul { margin: 0 0 0 5mm; padding: 0; }
.toc-group li { font-size: 8.5pt; margin: .6mm 0; }
.document { break-before: page; }
h1 { font-size: 22pt; line-height: 1.25; color: #006f86; border-bottom: 3px solid #f29111; padding-bottom: 3mm; margin: 0 0 7mm; }
h2 { font-size: 16pt; color: #006f86; border-bottom: 1px solid #b8d3d9; padding-bottom: 1.5mm; margin: 9mm 0 4mm; break-after: avoid; }
h3 { font-size: 12.5pt; color: #174f5c; margin: 6mm 0 2.5mm; break-after: avoid; }
h4 { font-size: 11pt; margin: 4mm 0 2mm; break-after: avoid; }
p { margin: 2.5mm 0; orphans: 3; widows: 3; }
ul, ol { margin: 2mm 0 3mm 6mm; padding-left: 5mm; }
li { margin: 1mm 0; }
blockquote { margin: 4mm 0; padding: 3mm 5mm; border-left: 4px solid #f29111; background: #fff8eb; color: #444; break-inside: avoid; }
blockquote p { margin: 0; }
code { font-family: "DejaVu Sans Mono", "Noto Sans SC", monospace; font-size: 8.2pt; background: #f2f4f5; padding: .2mm 1mm; border-radius: 2px; }
pre { font-family: "DejaVu Sans Mono", "Noto Sans SC", monospace; font-size: 7.2pt; line-height: 1.45; white-space: pre-wrap; overflow-wrap: anywhere; word-break: break-word; background: #15242a; color: #eef6f7; padding: 3.5mm 4mm; border-radius: 4px; break-inside: auto; margin: 3mm 0; }
pre code { font-size: inherit; color: inherit; background: transparent; padding: 0; }
table { width: 100%; border-collapse: collapse; margin: 3mm 0 4mm; font-size: 8.4pt; break-inside: auto; }
thead { display: table-header-group; }
tr { break-inside: avoid; }
th, td { border: .35mm solid #a9b8bc; padding: 1.5mm 2mm; text-align: left; vertical-align: top; overflow-wrap: anywhere; }
th { background: #e7f1f3; color: #174f5c; font-weight: 700; }
img { display: block; max-width: 100%; max-height: 225mm; width: auto; height: auto; margin: 4mm auto 2mm; break-inside: avoid; object-fit: contain; }
p > em:only-child { display: block; text-align: center; color: #666; font-size: 8.5pt; margin-bottom: 4mm; }
hr { border: 0; border-top: .4mm solid #cbd6d9; margin: 8mm 0; }
.answer-break { break-before: page; }
.appendix h1 { color: #7a4c00; border-color: #006f86; }
.warning, strong { font-weight: 700; }
`;

const bookHtml = `<!doctype html><html lang="zh-CN"><head><meta charset="utf-8"><base href="${pathToFileURL(docsDir + path.sep).href}"><title>MySQL 8.4 新手教程</title><style>${css}</style></head><body>
<section class="cover">
  <h1>MySQL 8.4 新手教程</h1>
  <div class="edition">从安装、SQL、索引和事务，到备份维护与 C# 连接</div>
  <div class="facts">基线：MySQL 8.4.13 LTS 社区版<br>50 章正文 + 附录 A–D<br>360 张原理图和操作示意图</div>
  <div class="generated">zerioo1970/summary · docs/mysql84-beginner-tutorial<br>PDF 生成日期：2027-01-01</div>
</section>
<section class="intro" id="intro">${introHtml}</section>
<section class="toc"><h1>目录</h1><div class="toc-columns">${toc}</div></section>
${records.map(renderDocument).join('\n')}
</body></html>`;

fs.writeFileSync(htmlOutput, bookHtml);
console.log(`HTML：${htmlOutput}`);
console.log(`正文 ${chapterFiles.length} 章，附录 ${appendixFiles.length} 个，HTML ${(fs.statSync(htmlOutput).size / 1024 / 1024).toFixed(1)} MB`);

const browser = await pw.chromium.launch({ executablePath: browserExe, args: ['--allow-file-access-from-files'] });
const page = await browser.newPage({ viewport: { width: 1280, height: 900 } });
const failures = [];
page.on('requestfailed', req => failures.push(`${req.url()}：${req.failure()?.errorText}`));
await page.goto(pathToFileURL(htmlOutput).href, { waitUntil: 'load', timeout: 120000 });
await page.evaluate(async () => {
  await document.fonts.ready;
  const images = [...document.images];
  await Promise.all(images.map(img => img.complete ? Promise.resolve() : new Promise((resolve, reject) => {
    img.addEventListener('load', resolve, { once: true });
    img.addEventListener('error', () => reject(new Error(`图片失败：${img.src}`)), { once: true });
  })));
});
const imageStats = await page.evaluate(() => ({ total: document.images.length, broken: [...document.images].filter(i => !i.complete || !i.naturalWidth).map(i => i.src), headings: document.querySelectorAll('h1,h2,h3').length }));
const expectedImages = fs.readdirSync(path.join(docsDir, 'images')).filter(n => n.endsWith('.png')).length;
if (failures.length || imageStats.broken.length || imageStats.total !== expectedImages) {
  throw new Error(`资源加载失败或图片数量不符（HTML ${imageStats.total} / 文件 ${expectedImages}）：\n${[...failures, ...imageStats.broken].join('\n')}`);
}
console.log(`浏览器检查：图片 ${imageStats.total}/${expectedImages} 张全部加载；标题 ${imageStats.headings} 个`);
await page.pdf({
  path: output,
  format: 'A4',
  printBackground: true,
  preferCSSPageSize: true,
  displayHeaderFooter: true,
  headerTemplate: '<span></span>',
  footerTemplate: '<div style="width:100%;font-size:8px;color:#777;padding:0 15mm;display:flex;justify-content:space-between;font-family:Arial,sans-serif"><span>MySQL 8.4 新手教程</span><span><span class="pageNumber"></span> / <span class="totalPages"></span></span></div>',
  margin: { top: '18mm', right: '15mm', bottom: '20mm', left: '15mm' },
  tagged: true,
  outline: true,
  timeout: 180000
});
await browser.close();
console.log(`PDF：${output}`);
console.log(`大小：${(fs.statSync(output).size / 1024 / 1024).toFixed(1)} MB`);
