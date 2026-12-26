// OneDrive世纪互联版新手教程/tools/mmcheck.mjs
// 检查一个 Markdown 文件里的所有 Mermaid 图：能否渲染、渲染后宽度多少。
// 用法：node tools/mmcheck.mjs docs/第01章-xxx.md
// 需要 MERMAID 指向 mermaid.min.js（默认 /projects/sandbox/.tools/mm/node_modules/mermaid/dist/mermaid.min.js）
import { createRequire } from 'node:module';
import { readFileSync } from 'node:fs';
const require = createRequire(import.meta.url);
const { chromium } = require(process.env.PWCORE ||
  '/inner_container/opt/toolchains/.nvm/versions/node/v24.24.0/lib/node_modules/@playwright/mcp/node_modules/playwright-core');
const chrome = process.env.CHROME ||
  '/inner_container/opt/playwright/chromium_headless_shell-1232/chrome-headless-shell-linux64/chrome-headless-shell';
const mm = process.env.MERMAID || '/projects/sandbox/.tools/mm/node_modules/mermaid/dist/mermaid.min.js';

const md = readFileSync(process.argv[2], 'utf8');
const blocks = [...md.matchAll(/```mermaid\n([\s\S]*?)```/g)].map(m => m[1]);
const browser = await chromium.launch({ executablePath: chrome, args: ['--no-sandbox'] });
const page = await browser.newPage();
await page.setContent('<html><body></body></html>');
await page.addScriptTag({ path: mm });
let bad = 0;
for (let i = 0; i < blocks.length; i++) {
  const r = await page.evaluate(async ([code, i]) => {
    try {
      mermaid.initialize({ startOnLoad: false });
      const { svg } = await mermaid.render('m' + i, code);
      const d = document.createElement('div'); d.innerHTML = svg; document.body.appendChild(d);
      const s = d.querySelector('svg'); const w = s.viewBox.baseVal.width; const h = s.viewBox.baseVal.height;
      d.remove(); return { ok: true, w: Math.round(w), h: Math.round(h) };
    } catch (e) { return { ok: false, err: String(e.message || e).slice(0, 300) }; }
  }, [blocks[i], i]);
  if (r.ok) console.log(`Mermaid #${i + 1}: 正常，宽 ${r.w} 高 ${r.h}${r.w > 700 ? '  ⚠ 偏宽' : ''}`);
  else { bad++; console.log(`Mermaid #${i + 1}: 渲染失败 ${r.err}`); }
}
console.log(`共 ${blocks.length} 个 Mermaid 图，失败 ${bad} 个`);
await browser.close();
process.exit(bad ? 1 : 0);
