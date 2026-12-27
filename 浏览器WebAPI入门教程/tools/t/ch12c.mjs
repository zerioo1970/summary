import { launch, open } from '../lib.mjs';
const b = await launch(); const p = await open(b, '/ch12/');
console.log(await p.evaluate(() => { const t = document.querySelector('#rows'); const rows = Array.from(t.children); t.replaceChildren(rows); return [t.children.length, t.textContent.slice(0, 80)]; }));
await b.close();
