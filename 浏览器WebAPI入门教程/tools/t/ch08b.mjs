import { launch, open, show } from '../lib.mjs';
const b = await launch(); const p = await open(b, '/ch08/');
show('exprs', await p.evaluate(() => {
  const r = {}; const row = document.querySelector('.discontinued'); const h = document.querySelector('h1');
  r.contains = row.classList.contains('discontinued');
  r.styleColor = JSON.stringify(row.style.color);
  r.computed = getComputedStyle(row).color;
  h.style.fontSize = '30'; r.noUnit = JSON.stringify(h.style.fontSize);
  h.style.fontSize = '30px'; r.unit = h.style.fontSize;
  h.style['background-color'] = 'yellow'; r.dash = h.style.backgroundColor;
  h.style.backgroundColor = ''; r.cleared = JSON.stringify(h.getAttribute('style'));
  h.style.fontSize = ''; r.cleared2 = JSON.stringify(h.getAttribute('style'));
  return r;
}));
await b.close();
