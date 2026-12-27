import { launch, open } from '../lib.mjs';
const b = await launch(); const p = await open(b, '/ch04/');
console.log(await p.evaluate(() => [document.querySelector('tbody tr:last-child .price').textContent, document.querySelector('#keyword, #search').tagName, document.querySelector('[placeholder]').id]));
await b.close();
