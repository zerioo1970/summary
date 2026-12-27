// 用 mermaid.parse 校验 docs 下所有 mermaid 代码块
import { launch } from './lib.mjs';
import fs from 'node:fs';
const R = '/projects/sandbox/summary/浏览器WebAPI入门教程/docs';
const b = await launch(); const p = await b.newPage();
await p.setContent('<html><body></body></html>');
await p.addScriptTag({ path: '/projects/sandbox/.tools/mermaid.min.js' });
let bad = 0, n = 0;
for (const f of fs.readdirSync(R).filter((x) => x.endsWith('.md')).sort()) {
  const s = fs.readFileSync(R + '/' + f, 'utf8');
  for (const m of s.matchAll(/```mermaid\n([\s\S]*?)```/g)) {
    n++;
    const r = await p.evaluate(async (code) => { try { await mermaid.parse(code); return 'ok'; } catch (e) { return String(e.message || e).slice(0, 300); } }, m[1]);
    if (r !== 'ok') { bad++; console.log(f, '\n', m[1].slice(0, 120), '\n=>', r); }
  }
}
console.log('mermaid 图', n, '个，失败', bad);
await b.close();
