import { launch, open, show, shot, sleep } from '../lib.mjs';
import fs from 'node:fs';
import zlib from 'node:zlib';
// 生成一张 80x50 的蓝色 PNG
function png(w, h) {
  const crcTable = []; for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; crcTable[n] = c >>> 0; }
  const crc = (buf) => { let c = 0xffffffff; for (const b of buf) c = crcTable[(c ^ b) & 0xff] ^ (c >>> 8); return (c ^ 0xffffffff) >>> 0; };
  const chunk = (type, data) => { const len = Buffer.alloc(4); len.writeUInt32BE(data.length); const td = Buffer.concat([Buffer.from(type), data]); const c = Buffer.alloc(4); c.writeUInt32BE(crc(td)); return Buffer.concat([len, td, c]); };
  const ihdr = Buffer.alloc(13); ihdr.writeUInt32BE(w, 0); ihdr.writeUInt32BE(h, 4); ihdr[8] = 8; ihdr[9] = 2;
  const raw = Buffer.alloc((w * 3 + 1) * h); for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const o = y * (w * 3 + 1) + 1 + x * 3; raw[o] = 30; raw[o + 1] = 110; raw[o + 2] = 220; }
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', ihdr), chunk('IDAT', zlib.deflateSync(raw)), chunk('IEND', Buffer.alloc(0))]);
}
const img = png(80, 50);
const b = await launch();
let p = await open(b, '/ch28/', { viewport: { width: 520, height: 520 }, responses: true }); await sleep(300); p.flush();
await p.setInputFiles('#file', { name: '探头A.png', mimeType: 'image/png', buffer: img });
show('info', [await p.textContent('#info'), await p.evaluate(() => document.querySelector('#preview').src.slice(0, 30))]);
const [req] = await Promise.all([p.waitForRequest((r) => r.method() === 'POST'), p.click('form button')]);
show('request', [req.url(), req.headers()['content-type'], (req.postDataBuffer() || Buffer.alloc(0)).toString('latin1').split('\r\n').slice(0, 8)]);
await sleep(500);
const msg = await p.textContent('#message'); show('uploaded', [msg, p.flush()]);
await shot(p, 'ch28-01-上传成功');
const url = msg.match(/\/uploads\/[0-9a-f]+\.png/)[0];
show('get file', await p.evaluate(async (u) => { const r = await fetch(u); return [r.status, r.headers.get('content-type'), (await r.blob()).size]; }, url));
// 错误类型
await p.setInputFiles('#file', { name: '说明书.pdf', mimeType: 'application/pdf', buffer: Buffer.from('%PDF-1.4 test') });
await p.click('form button'); await sleep(400); show('pdf', await p.textContent('#message'));
await p.setInputFiles('#file', { name: 'big.png', mimeType: 'image/png', buffer: Buffer.alloc(3 * 1024 * 1024, 1) });
await p.click('form button'); await sleep(600); show('big', await p.textContent('#message'));
// 不选文件提交
await p.setInputFiles('#file', []); await p.click('form button'); await sleep(300); show('no file (required)', [await p.textContent('#message'), await p.evaluate(() => document.querySelector('#file').validationMessage)]);
// 手动写 Content-Type
show('manual content-type', await p.evaluate(async () => { const d = new FormData(); d.append('file', new Blob(['x'], { type: 'image/png' }), 'a.png'); const r = await fetch('/api/products/1/image', { method: 'POST', headers: { 'Content-Type': 'multipart/form-data' }, body: d }); return [r.status, (await r.text()).slice(0, 160)]; }));
show('file name field wrong', await p.evaluate(async () => { const d = new FormData(); d.append('image', new Blob(['x'], { type: 'image/png' }), 'a.png'); const r = await fetch('/api/products/1/image', { method: 'POST', body: d }); return [r.status, (await r.text()).slice(0, 200)]; }));
show('json body file', await p.evaluate(async () => { const f = new File(['x'], 'a.png', { type: 'image/png' }); return JSON.stringify({ file: f }); }));
show('file props', await p.evaluate(async () => { const f = new File(['hello'], '报价单.png', { type: 'image/png', lastModified: 0 }); return [f.name, f.size, f.type, f instanceof Blob, typeof f.lastModified]; }));
show('404 product', await p.evaluate(async () => { const d = new FormData(); d.append('file', new Blob(['x'], { type: 'image/png' }), 'a.png'); const r = await fetch('/api/products/99/image', { method: 'POST', body: d }); return r.status; }));
p = await open(b, '/ch28/answers/check.html');
await p.setInputFiles('#file', { name: 'big.png', mimeType: 'image/png', buffer: Buffer.alloc(3 * 1024 * 1024, 1) });
const c1 = [await p.textContent('#message'), await p.evaluate(() => send.disabled)];
await p.setInputFiles('#file', { name: '主机B.png', mimeType: 'image/png', buffer: img });
const c2 = [await p.textContent('#message'), await p.evaluate(() => send.disabled)];
await p.click('#send'); await sleep(500);
show('check', [c1, c2, await p.textContent('#message')]);
await b.close();
