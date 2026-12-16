// 附录 A：在真实页面里逐个运行最小示例，记录结果
import { launch, open, show, sleep } from '../lib.mjs';
const b = await launch();
const ctx = await b.newContext();
const p = await open(ctx, '/ch02/'); await sleep(300);
const cases = {
  IntersectionObserver: `return await new Promise((res) => { const el = document.createElement('div'); el.style.height = '50px'; document.body.append(el); const ob = new IntersectionObserver((entries) => { ob.disconnect(); res('isIntersecting=' + entries[0].isIntersecting); }); ob.observe(el); });`,
  ResizeObserver: `return await new Promise((res) => { const el = document.createElement('div'); document.body.append(el); const ob = new ResizeObserver((entries) => { const w = Math.round(entries[0].contentRect.width); if (w === 300) { ob.disconnect(); res('width=' + w); } }); ob.observe(el); setTimeout(() => { el.style.width = '300px'; }, 50); });`,
  MutationObserver: `return await new Promise((res) => { const list = document.querySelector('#list'); const ob = new MutationObserver((records) => { ob.disconnect(); res('addedNodes=' + records[0].addedNodes.length); }); ob.observe(list, { childList: true }); list.append(document.createElement('li')); });`,
  Canvas: `const c = document.createElement('canvas'); c.width = 200; c.height = 100; const ctx = c.getContext('2d'); ctx.fillStyle = '#1a73e8'; ctx.fillRect(10, 10, 80, 50); const px = ctx.getImageData(20, 20, 1, 1).data; return 'pixel=' + Array.from(px).join(',') + ' dataURL=' + c.toDataURL().slice(0, 22);`,
  WebGL: `const c = document.createElement('canvas'); const gl = c.getContext('webgl'); return gl ? 'webgl ok, ' + gl.getParameter(gl.VERSION) : 'webgl=null';`,
  WebGPU: `return 'navigator.gpu=' + typeof navigator.gpu;`,
  HTMLMediaElement: `const v = document.createElement('video'); return 'canPlayType(webm)=' + JSON.stringify(v.canPlayType('video/webm')) + ' paused=' + v.paused;`,
  getUserMedia: `try { await navigator.mediaDevices.getUserMedia({ video: true }); return 'ok'; } catch (e) { return e.name + ': ' + e.message; }`,
  RTCPeerConnection: `const pc = new RTCPeerConnection(); const s = pc.signalingState; pc.close(); return 'signalingState=' + s;`,
  WebSocket: `return await new Promise((res) => { const ws = new WebSocket('ws://localhost:5999'); ws.onerror = () => res('error 事件, readyState=' + ws.readyState); });`,
  EventSource: `return 'typeof EventSource=' + typeof EventSource;`,
  IndexedDB: `return await new Promise((res, rej) => { const req = indexedDB.open('demo', 1); req.onupgradeneeded = () => req.result.createObjectStore('products', { keyPath: 'id' }); req.onsuccess = () => { const db = req.result; const tx = db.transaction('products', 'readwrite'); tx.objectStore('products').put({ id: 1, name: '探头 A' }); tx.oncomplete = () => { const g = db.transaction('products').objectStore('products').get(1); g.onsuccess = () => { db.close(); res(JSON.stringify(g.result)); }; }; }; req.onerror = () => rej(req.error); });`,
  CacheAPI: `const cache = await caches.open('v1'); await cache.add('/ch02/index.html'); const r = await cache.match('/ch02/index.html'); return 'cached status=' + r.status + ' keys=' + (await cache.keys()).length;`,
  ServiceWorker: `return 'serviceWorker in navigator=' + ('serviceWorker' in navigator) + ' isSecureContext=' + isSecureContext;`,
  Push: `return 'PushManager=' + typeof PushManager;`,
  Notification: `return 'Notification.permission=' + Notification.permission;`,
  Worker: `const code = 'onmessage = (e) => { let s = 0; for (let i = 1; i <= e.data; i++) s += i; postMessage(s); };'; const url = URL.createObjectURL(new Blob([code], { type: 'text/javascript' })); const w = new Worker(url); return await new Promise((res) => { w.onmessage = (e) => { w.terminate(); res('sum=' + e.data); }; w.postMessage(1000000); });`,
  BroadcastChannel: `const a = new BroadcastChannel('prices'); const b2 = new BroadcastChannel('prices'); return await new Promise((res) => { b2.onmessage = (e) => { a.close(); b2.close(); res('收到：' + e.data); }; a.postMessage('价格已更新'); });`,
  Clipboard: `try { await navigator.clipboard.writeText('P001'); return 'writeText ok'; } catch (e) { return e.name + ': ' + e.message; }`,
  DragDrop: `const el = document.createElement('div'); el.draggable = true; return 'draggable=' + el.draggable + ' typeof DataTransfer=' + typeof DataTransfer;`,
  FileSystemAccess: `return 'showOpenFilePicker=' + typeof window.showOpenFilePicker;`,
  Geolocation: `return 'navigator.geolocation=' + typeof navigator.geolocation;`,
  WebShare: `return 'navigator.share=' + typeof navigator.share;`,
  Fullscreen: `try { await document.documentElement.requestFullscreen(); return 'ok'; } catch (e) { return e.name + ': ' + e.message; }`,
  WakeLock: `return "'wakeLock' in navigator=" + ('wakeLock' in navigator);`,
  WebCrypto: `const bytes = new TextEncoder().encode('探头 A'); const hash = await crypto.subtle.digest('SHA-256', bytes); const hex = Array.from(new Uint8Array(hash)).map((x) => x.toString(16).padStart(2, '0')).join(''); return 'sha256=' + hex.slice(0, 16) + '… uuid长度=' + crypto.randomUUID().length;`,
  WebAuthn: `return 'PublicKeyCredential=' + typeof PublicKeyCredential;`,
  Performance: `const t0 = performance.now(); let s = 0; for (let i = 0; i < 1e6; i++) s += i; const t1 = performance.now(); const nav = performance.getEntriesByType('navigation')[0]; return '循环耗时>0=' + (t1 - t0 > 0) + ' navigation.type=' + nav.type + ' domContentLoaded>0=' + (nav.domContentLoadedEventEnd > 0);`,
  sendBeacon: `return 'sendBeacon 返回=' + navigator.sendBeacon('/api/products', JSON.stringify({ a: 1 }));`,
  ElementInternals: `return 'structuredClone=' + JSON.stringify(structuredClone({ a: [1, 2] }));`,
};
for (const [name, code] of Object.entries(cases)) {
  const r = await p.evaluate(async (c) => { try { return await (new Function('return (async () => {' + c + '})()'))(); } catch (e) { return 'ERR ' + e.name + ': ' + e.message; } }, code).catch((e) => 'EVAL ' + e.message.slice(0, 120));
  console.log(name.padEnd(22), r);
}
show('console', p.flush());
await b.close();
