// 用法：node build.mjs 输入.md 输出.pdf
import fs from 'node:fs';
import path from 'node:path';
import { marked } from 'marked';
import pw from 'playwright-core';

const [, , src, out] = process.argv;
const md = fs.readFileSync(src, 'utf8');
const esc = s => s.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
const renderer = new marked.Renderer();
const baseCode = renderer.code.bind(renderer);
renderer.code = (tok) => tok.lang === 'mermaid'
  ? `<div class="mm"><pre class="mermaid">${esc(tok.text)}</pre></div>`
  : baseCode(tok);
const body = marked.parse(md, { renderer });
const mmjs = path.resolve('node_modules/mermaid/dist/mermaid.min.js');
const font = path.resolve(process.env.HOME + '/.fonts/NotoSansSC.ttf');
const html = `<!doctype html><html><head><meta charset="utf-8">
<style>
@font-face{font-family:SC;src:url("file://${font}")}
body{font-family:SC,sans-serif;font-size:10.5pt;line-height:1.65;color:#222;margin:0}
h1{font-size:22pt;border-bottom:3px solid #1f6feb;padding-bottom:6px}
h2{font-size:15pt;color:#1f6feb;border-bottom:1px solid #ccd;padding-bottom:4px;margin-top:28px;page-break-after:avoid}
h3{font-size:12.5pt;margin-top:20px;page-break-after:avoid}
table{border-collapse:collapse;width:100%;margin:8px 0;font-size:9.5pt;page-break-inside:avoid}
th,td{border:1px solid #c8ccd4;padding:4px 6px;vertical-align:top}
th{background:#eef3fb}
code{font-family:SC,monospace;background:#f2f4f7;padding:0 3px;border-radius:3px;font-size:9pt;word-break:break-all}
pre{background:#f6f8fa;border:1px solid #dde;padding:8px;white-space:pre-wrap;word-break:break-all;page-break-inside:avoid}
pre code{background:none;padding:0}
blockquote{border-left:4px solid #f0a020;background:#fff8e8;margin:8px 0;padding:4px 12px}
.mm{text-align:center;margin:10px 0;page-break-inside:avoid}
.mm pre.mermaid{background:none;border:none}
.mm svg{max-width:100%;height:auto;max-height:240mm}
.phone{page-break-inside:avoid;width:240px;border:2px solid #555;border-radius:14px;margin:10px auto;overflow:hidden}
.phone-title{background:#1f6feb;color:#fff;padding:6px 12px;font-weight:bold}
.phone-body{padding:6px 14px}.phone-body p{margin:4px 0}
a{color:#1f6feb;word-break:break-all}
</style></head><body>${body}
<script src="file://${mmjs}"></script>
<script>
mermaid.initialize({startOnLoad:false,theme:'default',fontFamily:'SC',flowchart:{htmlLabels:true,useMaxWidth:true,wrappingWidth:400}});
mermaid.run().then(()=>{document.body.dataset.done='1'}).catch(e=>{document.body.dataset.done='err:'+e.message});
</script></body></html>`;
const tmp = path.resolve('page.html');
fs.writeFileSync(tmp, html);
const exe = '/inner_container/opt/playwright/chromium_headless_shell-1232/chrome-headless-shell-linux64/chrome-headless-shell';
const browser = await pw.chromium.launch({ executablePath: exe });
const page = await browser.newPage();
await page.goto('file://' + tmp);
await page.waitForFunction(() => document.body.dataset.done, null, { timeout: 60000 });
const st = await page.evaluate(() => document.body.dataset.done);
const errs = await page.evaluate(() => [...document.querySelectorAll('.mermaid')].filter(e => !e.querySelector('svg')).length);
console.log('mermaid:', st, 'unrendered:', errs);
await page.pdf({ path: out, format: 'A4', printBackground: true,
  margin: { top: '16mm', bottom: '16mm', left: '15mm', right: '15mm' },
  displayHeaderFooter: true, headerTemplate: '<span></span>',
  footerTemplate: '<div style="font-size:8pt;width:100%;text-align:center;color:#888"><span class="pageNumber"></span> / <span class="totalPages"></span></div>' });
await browser.close();
