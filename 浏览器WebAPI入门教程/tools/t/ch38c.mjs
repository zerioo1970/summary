import { launch, open } from '../lib.mjs';
const b = await launch(); const p = await open(b, '/ch38/?keyword=%E5%BD%A9%E8%B6%85');
await new Promise((r) => setTimeout(r, 500));
console.log(await p.evaluate(() => [document.querySelector('#rows').innerText, document.querySelector('#rows td').colSpan]));
await b.close();
