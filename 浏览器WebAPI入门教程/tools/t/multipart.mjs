// 起一个只用来抓原始请求体的小服务，浏览器用 FormData 上传，打印服务器收到的原文
import http from 'node:http';
import { launch, sleep } from '../lib.mjs';
let raw = null;
const server = http.createServer((req, res) => {
  if (req.method === 'POST') {
    const chunks = []; req.on('data', (c) => chunks.push(c)); req.on('end', () => { raw = { ct: req.headers['content-type'], body: Buffer.concat(chunks).toString('utf8') }; res.end('ok'); });
  } else { res.setHeader('content-type', 'text/html; charset=utf-8'); res.end('<!DOCTYPE html><meta charset="utf-8"><input id="f" type="file">'); }
}).listen(5997);
const b = await launch(); const p = await b.newPage();
await p.goto('http://localhost:5997/');
await p.setInputFiles('#f', { name: 'a.txt', mimeType: 'text/plain', buffer: Buffer.from('探头 A 的说明') });
await p.evaluate(async () => { const d = new FormData(); d.append('id', '1'); d.append('file', document.querySelector('#f').files[0]); await fetch('/upload', { method: 'POST', body: d }); });
await sleep(200);
console.log('Content-Type:', raw.ct); console.log('----- 请求体原文 -----'); console.log(raw.body);
await b.close(); server.close();
