import { launch, open, sleep } from '../lib.mjs';
const b = await launch(); const p = await open(b, '/tmpx/assign.html'); await sleep(400); console.log(p.flush()); await b.close();
