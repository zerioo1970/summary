import { open, visit, show } from './lib.mjs';
const IMG = process.env.IMG || '/projects/sandbox/.tools/shots';
const { browser, ctx } = await open();
for (const [t, u, shot] of (JSON.parse(process.env.CASES || 'null') || [
  ['zhangsan', '/', 'ch03-01-张三.png'],
  ['lisi', '/?loginName=lisi'],
  ['wangwu', '/?loginName=wangwu', 'ch03-02-王五未登记.png'],
  ['nobody', '/?loginName=nobody', 'ch03-03-查不到.png'],
  ['html', '/?loginName=%3Cb%3E%E7%B2%97%E4%BD%93'],
  ['img', '/?loginName=%3Cimg%20src%3Dx%20onerror%3Dalert(1)%3E'],
])) show(t, await visit(ctx, "http://localhost:5080" + u, { shot: shot && `${IMG}/${shot}`, wait: Number(process.env.WAIT || 800) }));
await browser.close();
