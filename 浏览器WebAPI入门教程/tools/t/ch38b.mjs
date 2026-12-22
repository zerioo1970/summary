import { launch, open, show, sleep } from '../lib.mjs';
const b = await launch(); const p = await open(b, '/ch38/?keyword=%E5%BD%A9%E8%B6%85&category=%E6%8E%A2%E5%A4%B4'); await sleep(400);
show('before', [p.url(), await p.inputValue('[name=keyword]')]);
await p.click('#reset'); await sleep(400);
show('after', [p.url(), await p.inputValue('[name=keyword]'), await p.inputValue('[name=category]'), p.flush()]);
show('reset type', await p.evaluate(() => [typeof document.querySelector('#search').reset, document.querySelector('#search').elements.reset?.id]));
await b.close();
