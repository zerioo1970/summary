import { launch, open, show, sleep } from '../lib.mjs';
const b = await launch();
const p = await open(b, 'http://127.0.0.1:5081/ch30/'); await sleep(300);
await p.click('#get'); await sleep(400);
show(process.env.MODE, [await p.textContent('#origin'), await p.textContent('#message'), p.flush().filter((x) => x.includes('CORS'))]);
await b.close();
