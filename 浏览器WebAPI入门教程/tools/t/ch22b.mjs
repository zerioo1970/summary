import { launch, open, show, sleep } from '../lib.mjs';
const b = await launch(); const p = await open(b, '/ch22/'); await sleep(600);
const st = async () => [await p.textContent('#status'), await p.textContent('#count'), await p.evaluate(() => Array.from(list.children).map((l) => l.textContent).join('；'))];
await p.click('#keyword'); await p.keyboard.type('主'); await sleep(500); show('after 主 + 500ms', await st());
await p.keyboard.type('机'); await sleep(700); show('after 机', await st());
await b.close();
