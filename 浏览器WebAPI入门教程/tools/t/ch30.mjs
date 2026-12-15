// 用法：URLS="http://localhost:5080;http://localhost:5081" bash run.sh 30 t/ch30.mjs  （MODE 环境变量只用于输出标题）
import { launch, open, show, shot, sleep } from '../lib.mjs';
import fs from 'node:fs';
const mode = process.env.MODE || 'cors';
const b = await launch();
for (const origin of ['http://localhost:5080', 'http://localhost:5081']) {
  const p = await open(b, origin + '/ch30/', { viewport: { width: 560, height: 220 } }); await sleep(300); p.flush();
  const reqs = [];
  p.on('request', (r) => { if (r.url().includes('/api/')) reqs.push(r.method() + ' ' + r.url()); });
  p.on('response', async (r) => { if (r.url().includes('/api/')) reqs.push('响应 ' + r.status() + ' ' + r.request().method() + ' ACAO=' + (await r.allHeaders())['access-control-allow-origin']); });
  await p.click('#get'); await sleep(400); const g = await p.textContent('#message');
  await p.click('#post'); await sleep(400); const po = await p.textContent('#message');
  show(mode + ' ' + origin, [g, po, p.flush(), reqs]);
  if (origin.endsWith('5081')) await shot(p, 'ch30-' + mode);
}
await b.close();
const log = fs.readFileSync('/projects/sandbox/.tools/server.log', 'utf8').split('\n').filter((l) => l.includes('收到请求') && l.includes('/api/'));
show(mode + ' server', log);
