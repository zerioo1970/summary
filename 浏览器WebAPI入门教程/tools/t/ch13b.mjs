import { launch, open, sleep } from '../lib.mjs';
const b = await launch(); const p = await open(b, '/ch13/tmp.html'); await sleep(200);
await p.click('#b1'); await p.click('#b2'); await sleep(100); console.log(p.flush());
await b.close();
