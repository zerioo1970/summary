// 检查 docs 里的 Mermaid 图：能否渲染、宽度（≤ 700px）、节点每行 ≤ 20 个中文字符。用法：node tools/mmcheck.mjs docs/第01章-*.md
import { createRequire } from 'module'; import fs from 'fs';
const require = createRequire(import.meta.url);
const pw = require('/projects/sandbox/.tools/pw/node_modules/playwright-core');
const mm = '/projects/sandbox/.tools/pw/node_modules/mermaid/dist/mermaid.min.js';
const blocks = [];
for (const f of process.argv.slice(2)) {
  const t = fs.readFileSync(f, 'utf8'); const re = /```mermaid\n([\s\S]*?)```/g; let m;
  while ((m = re.exec(t))) blocks.push([f, m[1]]);
}
const browser = await pw.chromium.launch({ executablePath: '/inner_container/opt/playwright/chromium_headless_shell-1232/chrome-headless-shell-linux64/chrome-headless-shell', args: ['--no-sandbox'] });
const page = await browser.newPage();
await page.setContent('<html><body></body></html>'); await page.addScriptTag({ path: mm });
await page.evaluate(() => mermaid.initialize({ startOnLoad: false }));
let bad = 0, i = 0;
for (const [f, code] of blocks) {
  i++;
  const r = await page.evaluate(async ([c, n]) => { try { const { svg } = await mermaid.render('m' + n, c); const d = document.createElement('div'); d.innerHTML = svg; document.body.appendChild(d); const w = d.querySelector('svg').viewBox.baseVal.width; d.remove(); return { w }; } catch (e) { return { e: String(e.message || e).slice(0, 200) }; } }, [code, i]);
  const long = code.split('\n').flatMap(l => [...l.matchAll(/\["([^"]*)"\]|\{"([^"]*)"\}|\("([^"]*)"\)/g)].map(m => m[1] || m[2] || m[3])).flatMap(s => s.split('<br/>')).filter(s => [...s].reduce((a, c) => a + (c.charCodeAt(0) < 128 ? 0.5 : 1), 0) > 20);
  const lr = /graph LR|flowchart LR/.test(code);
  if (r.e || r.w > 700 || long.length || lr) { bad++; console.log('⚠', f.split('/').pop(), '#' + i, r.e || ('宽 ' + Math.round(r.w)), long.join(' / '), lr ? 'LR' : ''); }
}
console.log('Mermaid 图', blocks.length, '个，有问题', bad, '个');
await browser.close();
process.exit(bad ? 1 : 0);
