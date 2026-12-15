import { launch, open } from '../lib.mjs';
const b = await launch(); const p = await open(b, '/ch11/');
console.log(await p.evaluate(() => { const tb = document.querySelector('#rows'); const row1 = tb.firstElementChild; return [tb.childNodes.length, tb.children.length, Array.from(tb.childNodes).map((n) => n.nodeName).join(','), row1.nextSibling.nodeName, JSON.stringify(row1.nextSibling.textContent), row1.nextElementSibling.querySelector('.name').textContent, row1.childNodes.length, row1.children.length]; }));
await b.close();
