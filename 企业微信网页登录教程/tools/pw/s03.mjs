import { open } from './lib.mjs';
const { browser, ctx } = await open({ viewport: { width: 390, height: 360 } });
const page = await ctx.newPage();
await page.goto('http://localhost:5080/'); await page.waitForTimeout(800);
await page.addStyleTag({ content: `
  h1, #info p { outline: 2px dashed #1f6feb; outline-offset: 3px; }
  #info span { outline: 3px solid #f08c00; outline-offset: 1px; background: #fff4e0; }
  .tag { position: absolute; font: 13px sans-serif; padding: 1px 6px; border-radius: 4px; color: #fff; }
`});
await page.evaluate(() => {
  const add = (txt, color, top, left) => { const d = document.createElement('div'); d.className = 'tag'; d.textContent = txt; d.style.background = color; d.style.top = top + 'px'; d.style.left = left + 'px'; document.body.appendChild(d); };
  const r = document.querySelector('#info').getBoundingClientRect();
  add('蓝色虚线：index.html 里写好的', '#1f6feb', 4, 24);
  add('橙色实线：fetch 取回后填进去的', '#f08c00', r.bottom + 14, 24);
});
await page.screenshot({ path: '/projects/sandbox/.tools/shots/ch03-00-页面哪些来自接口.png' });
await browser.close();
