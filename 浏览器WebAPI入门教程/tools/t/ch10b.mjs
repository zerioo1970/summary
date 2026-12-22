import { launch, open } from '../lib.mjs';
const b = await launch(); const p = await open(b, '/ch10/');
await p.click('#add');
console.log(await p.evaluate(() => { const t = document.querySelector('#rows'); t.append(t.firstElementChild.cloneNode(true)); return [t.children.length, t.textContent]; }));
await b.close();
