// 把 tools/fig/mmd/<前缀>*.mmd（Mermaid 源文件）渲染成 docs/images/<同名>.png
// 为什么不直接在 MD 里写 Mermaid：GitHub 要从 viewscreen.githubusercontent.com 加载渲染器，
// 国内网络经常加载失败，页面只显示 "Unable to render rich display"。图片在任何地方都能显示。
// 用法：HOME=/projects/sandbox/.tools/home node mmshot.mjs ch01
import pw from '/inner_container/opt/toolchains/.nvm/versions/node/v24.24.0/lib/node_modules/@playwright/mcp/node_modules/playwright-core/index.js';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
const here = path.dirname(fileURLToPath(import.meta.url));
const prefix = process.argv[2] || '';
const exe = '/inner_container/opt/playwright/chromium_headless_shell-1232/chrome-headless-shell-linux64/chrome-headless-shell';
const mm = '/projects/sandbox/.tools/mm/node_modules/mermaid/dist/mermaid.min.js';
const browser = await pw.chromium.launch({ executablePath: exe });
const page = await browser.newPage({ viewport: { width: 1000, height: 800 }, deviceScaleFactor: 1.5 });
const out = path.resolve(here, '../../docs/images');
let bad = 0;
for (const f of fs.readdirSync(path.join(here, 'mmd')).filter(n => n.startsWith(prefix) && n.endsWith('.mmd')).sort()) {
  const code = fs.readFileSync(path.join(here, 'mmd', f), 'utf8');
  await page.setContent('<html><body style="margin:0;background:#fff"><div class="fig" style="display:inline-block;padding:20px 28px;background:#fff"></div></body></html>');
  await page.addScriptTag({ path: mm });
  const r = await page.evaluate(async (code) => {
    mermaid.initialize({ startOnLoad: false, theme: 'default', fontFamily: 'Noto Sans SC', flowchart: { htmlLabels: true, wrappingWidth: 420 } });
    try { const { svg } = await mermaid.render('g', code); document.querySelector('.fig').innerHTML = svg; const s = document.querySelector('.fig svg'); s.style.width = s.style.maxWidth; s.removeAttribute('height'); await document.fonts.ready; const b = document.querySelector('.fig svg').getBoundingClientRect(); return { w: Math.round(b.width), h: Math.round(b.height) }; }
    catch (e) { return { err: String(e.message || e).slice(0, 200) }; }
  }, code);
  if (r.err) { bad++; console.log(f, '错误', r.err); continue; }
  await page.locator('.fig').screenshot({ path: path.join(out, f.replace(/\.mmd$/, '.png')) });
  console.log(f, `${r.w}x${r.h}`, r.w > 700 ? '⚠ 太宽' : '');
  if (r.w > 700) bad++;
}
await browser.close();
process.exit(bad ? 1 : 0);
