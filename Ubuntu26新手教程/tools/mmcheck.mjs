// 渲染 MD 里的每个 Mermaid 图，报告语法错误和宽度（宽度 > 700 像素报警）
// 用法：HOME=/projects/sandbox/.tools/home node tools/mmcheck.mjs docs/第01章-*.md
import pw from '/inner_container/opt/toolchains/.nvm/versions/node/v24.24.0/lib/node_modules/@playwright/mcp/node_modules/playwright-core/index.js';
import fs from 'node:fs';
const exe = '/inner_container/opt/playwright/chromium_headless_shell-1232/chrome-headless-shell-linux64/chrome-headless-shell';
const mm = '/projects/sandbox/.tools/mm/node_modules/mermaid/dist/mermaid.min.js';
const browser = await pw.chromium.launch({ executablePath: exe });
const page = await browser.newPage();
await page.setContent('<html><body style="font-family:Noto Sans SC"></body></html>');
await page.addScriptTag({ path: mm });
await page.evaluate(() => mermaid.initialize({ startOnLoad: false, fontFamily: 'Noto Sans SC' }));
let bad = 0;
for (const file of process.argv.slice(2)) {
  const md = fs.readFileSync(file, 'utf8');
  const blocks = [...md.matchAll(/```mermaid\n([\s\S]*?)```/g)].map(m => m[1]);
  for (let i = 0; i < blocks.length; i++) {
    const r = await page.evaluate(async ([code, id]) => {
      try { const { svg } = await mermaid.render(id, code); const d = document.createElement('div'); d.innerHTML = svg; document.body.appendChild(d); const b = d.querySelector('svg').getBBox(); d.remove(); return { w: Math.round(b.width), h: Math.round(b.height) }; }
      catch (e) { return { err: String(e.message || e).slice(0, 200) }; }
    }, [blocks[i], 'm' + i]);
    const warn = r.err || r.w > 700;
    if (warn) bad++;
    console.log(`${file} 图${i + 1}:`, r.err ? '错误 ' + r.err : `${r.w}x${r.h}${r.w > 700 ? '  ⚠ 太宽' : ''}`);
  }
}
await browser.close();
process.exit(bad ? 1 : 0);
