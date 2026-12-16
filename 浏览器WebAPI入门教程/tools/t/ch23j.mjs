import { launch, open } from '../lib.mjs';
const b = await launch(); const p = await open(b, '/ch23/');
console.log(await p.evaluate(() => { const r = []; for (const s of ["{'id': 2}", '{"id": 2,}', '{"id": 2}']) { try { r.push(JSON.stringify(JSON.parse(s))); } catch (e) { r.push(e.name + ': ' + e.message); } } return r; }));
await b.close();
