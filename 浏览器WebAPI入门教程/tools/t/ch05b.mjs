import { launch, open } from '../lib.mjs';
const b = await launch(); const p = await open(b, '/ch05/');
console.log(await p.evaluate(() => { const r = [document.querySelector('#summary').textContent, [...document.querySelectorAll('.price')].length, 0 + 1 + '. ' + 'P001']; try { document.querySelectorAll('.price')[5].textContent; } catch (e) { r.push(e.message); } return r; }));
await b.close();
