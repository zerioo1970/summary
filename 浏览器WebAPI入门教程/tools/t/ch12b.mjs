import { launch, open, show } from '../lib.mjs';
import fs from 'node:fs';
const W = '/projects/sandbox/.tools/w/WebApiStudy/wwwroot/ch12';
const src = fs.readFileSync(W + '/app.js', 'utf8');
fs.writeFileSync(W + '/tmp1.js', src.replace("    product.price = Math.round(product.price * 1.05);\n  }\n  render();", "    product.price = Math.round(product.price * 1.05);\n  }"));
fs.writeFileSync(W + '/tmp2.js', src.replace("    const index = products.findIndex((p) => p.id === product.id);\n    products.splice(index, 1);\n    render();", "    tr.remove();"));
const b = await launch();
const rows = (p) => p.evaluate(() => Array.from(document.querySelectorAll('#rows tr')).map((r) => r.children[1].textContent + '|' + r.children[3].textContent).concat(summary.textContent));
for (const [f, act] of [['tmp1', async (p) => { await p.click('#raise'); show('raise no render', await rows(p)); await p.click('#sort'); show('then sort', await rows(p)); }], ['tmp2', async (p) => { await p.click('#rows tr[data-id="2"] button'); show('remove only', await rows(p)); await p.click('#sort'); show('then sort', await rows(p)); }]]) {
  fs.writeFileSync(W + '/' + f + '.html', fs.readFileSync(W + '/index.html', 'utf8').replace('app.js', f + '.js'));
  const p = await open(b, '/ch12/' + f + '.html'); await act(p);
}
for (const f of ['tmp1', 'tmp2']) { fs.unlinkSync(W + '/' + f + '.js'); fs.unlinkSync(W + '/' + f + '.html'); }
await b.close();
