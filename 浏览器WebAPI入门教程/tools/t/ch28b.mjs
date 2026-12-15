import { launch, open, show } from '../lib.mjs';
const b = await launch(); const p = await open(b, '/ch28/');
show('r', await p.evaluate(async () => { const d = new FormData(); d.append('file', new Blob(['x'], { type: 'image/png' }), 'a.png'); const r = await fetch('/api/products/1/image', { method: 'POST', headers: { 'Content-Type': 'multipart/form-data' }, body: d }); const t = await r.text(); return [r.status, t.split('\n').slice(0, 2)]; }));
show('ok', await p.evaluate(async () => { const d = new FormData(); d.append('file', new Blob(['x'], { type: 'image/png' }), 'a.png'); const r = await fetch('/api/products/1/image', { method: 'POST', body: d }); return [r.status, (await r.text()).split('\n').slice(0, 2)]; }));
await b.close();
