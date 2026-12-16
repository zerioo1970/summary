# 附录 A 用时再查的 Web API

正文 40 章讲的是日常开发几乎每天要用的 Web API。浏览器还提供了很多其他能力，平时不一定用到，但**知道有这个东西**，遇到需求时才会想到去查。本附录每个 API 只写四件事：能做什么、典型场景、最小示例、注意事项，最后附 MDN 文档链接。

> **实测说明**：示例代码都在测试用的 Chromium 151（无头模式）里运行过，结果写在「实测」一行。需要用户授权、摄像头等硬件、或者需要真实界面的 API，测试环境拿不到，实测结果是对应的报错或「是否存在」，并标注「⚠️ 完整功能未实机验证」。各浏览器的支持情况以 MDN 页面底部的兼容性表格为准。

## 目录

| 类别 | API |
|---|---|
| [观察元素变化](#a1-观察元素变化) | IntersectionObserver、ResizeObserver、MutationObserver |
| [图形](#a2-图形) | Canvas 2D、WebGL、WebGPU |
| [音视频与实时通信](#a3-音视频与实时通信) | 媒体元素、getUserMedia、WebRTC |
| [服务器推送](#a4-服务器推送) | WebSocket、EventSource（SSE） |
| [更大的存储](#a5-更大的存储) | IndexedDB、Cache API |
| [离线与通知](#a6-离线与通知) | Service Worker、Push、Notifications |
| [后台与多页面](#a7-后台与多页面) | Web Worker、BroadcastChannel |
| [剪贴板与文件](#a8-剪贴板与文件) | Clipboard、拖放、File System Access |
| [设备能力](#a9-设备能力) | Geolocation、Web Share、Fullscreen、Screen Wake Lock |
| [安全与性能](#a10-安全与性能) | Web Crypto、WebAuthn、Performance、sendBeacon、structuredClone |

---

## A.1 观察元素变化

### IntersectionObserver：元素进入视口了吗

**能做什么**：元素出现在屏幕可见区域（或离开）时通知你，不需要自己监听滚动事件去计算位置。

**典型场景**：图片滚到附近时再加载（懒加载）；列表滚到底部时自动加载下一页；统计广告位是否被看到。

```js
const target = document.querySelector('#more');
const observer = new IntersectionObserver((entries) => {
  if (entries[0].isIntersecting) {
    console.log('滚到底了，加载下一页');
  }
});
observer.observe(target);          // 不用时 observer.disconnect()
```

**实测**：观察一个在可见区域内的元素，回调收到 `isIntersecting=true`。

**注意**：回调是异步的，observe 之后不会立刻运行。图片懒加载可以直接用 HTML 的 `<img loading="lazy">`，不用写代码。

[MDN：IntersectionObserver](https://developer.mozilla.org/zh-CN/docs/Web/API/IntersectionObserver)

### ResizeObserver：元素尺寸变了吗

**能做什么**：某个元素的宽高变化时通知你（不管是窗口缩放、内容变化还是 CSS 改变引起的）。

**典型场景**：图表容器变大后重新画图；表格宽度不够时切换成卡片布局。

```js
const observer = new ResizeObserver((entries) => {
  console.log('新的宽度：', entries[0].contentRect.width);
});
observer.observe(document.querySelector('#chart'));
```

**实测**：把一个 div 的宽度改成 300px，回调收到 `width=300`。

**注意**：只关心窗口大小时，用 CSS 的 `@media` 或 window 的 `resize` 事件更简单。

[MDN：ResizeObserver](https://developer.mozilla.org/zh-CN/docs/Web/API/ResizeObserver)

### MutationObserver：DOM 被改了吗

**能做什么**：某个元素的子元素、属性、文字被修改时通知你。

**典型场景**：页面里有第三方组件会自己改 DOM，你要在它改完后做点什么；调试时找出「是谁改了这个元素」。

```js
const observer = new MutationObserver((records) => {
  console.log('新增了', records[0].addedNodes.length, '个节点');
});
observer.observe(document.querySelector('#list'), { childList: true });
```

**实测**：往列表里 append 一个 li，回调收到 `addedNodes=1`。

**注意**：自己的代码改 DOM 时，自己就知道改了什么，不需要它。监听整个 document 的所有变化会拖慢页面。

[MDN：MutationObserver](https://developer.mozilla.org/zh-CN/docs/Web/API/MutationObserver)

---

## A.2 图形

### Canvas 2D：用代码画图

**能做什么**：在 `<canvas>` 元素上用代码画线、矩形、文字、图片，像在一块画布上作画；画好后可以导出成图片。

**典型场景**：简单的图表；签名板；给图片加水印后再上传；生成二维码图片。

```js
const canvas = document.querySelector('canvas');
const ctx = canvas.getContext('2d');
ctx.fillStyle = '#1a73e8';
ctx.fillRect(10, 10, 80, 50);                // 画一个蓝色矩形
const png = canvas.toDataURL();               // 导出成 data:image/png;base64,...
```

**实测**：画完后读取矩形内一个像素，颜色是 `26,115,232,255`（即 #1a73e8），`toDataURL()` 以 `data:image/png;base64,` 开头。

**注意**：画上去的东西不是 DOM 元素，不能用 querySelector 找，也不能绑定点击事件。正式的报表图表一般用现成的图表库（它们底层用 Canvas 或 SVG）。

[MDN：Canvas API](https://developer.mozilla.org/zh-CN/docs/Web/API/Canvas_API)

### WebGL：3D 图形

**能做什么**：用显卡绘制 3D 图形。

**典型场景**：3D 产品展示、地图、数据可视化。

```js
const gl = document.createElement('canvas').getContext('webgl');
console.log(gl ? gl.getParameter(gl.VERSION) : '不支持 WebGL');
```

**实测**：`WebGL 1.0 (OpenGL ES 2.0 Chromium)`。

**注意**：直接写 WebGL 代码非常繁琐，实际都用 Three.js 等库。

[MDN：WebGL](https://developer.mozilla.org/zh-CN/docs/Web/API/WebGL_API)

### WebGPU：新一代显卡接口

**能做什么**：比 WebGL 更现代的显卡接口，除了画图还能做大量并行计算。

```js
console.log('navigator.gpu' in window.navigator ? '有 WebGPU' : '没有 WebGPU');
```

**实测**：`navigator.gpu` 存在（`typeof` 为 `object`）。⚠️ 实际绘制和计算未实机验证。

**注意**：较新的 API，老版本浏览器没有，用之前要判断是否存在。

[MDN：WebGPU](https://developer.mozilla.org/zh-CN/docs/Web/API/WebGPU_API)

---

## A.3 音视频与实时通信

### 媒体元素：控制 video / audio 播放

**能做什么**：`<video>`、`<audio>` 元素本身就是 Web API：`play()`、`pause()`、`currentTime`（当前播放到第几秒）、`volume`，以及 `ended`、`timeupdate` 等事件。

**典型场景**：培训视频看完才能点「下一步」；记录视频播放进度。

```js
const video = document.querySelector('video');
video.addEventListener('ended', () => {
  document.querySelector('#next').disabled = false;
});
```

**实测**：新建的 video 元素 `paused` 为 `true`，`canPlayType('video/webm')` 返回 `"maybe"`（浏览器只能回答「可能」「大概」或空字符串）。⚠️ 实际播放未实机验证。

**注意**：浏览器一般不允许带声音的视频自动播放，必须由用户点击后才能 `play()`。

[MDN：HTMLMediaElement](https://developer.mozilla.org/zh-CN/docs/Web/API/HTMLMediaElement)

### getUserMedia：摄像头和麦克风

**能做什么**：在用户同意后，拿到摄像头、麦克风的实时画面和声音，可以显示在 video 里、录下来或拍照。

**典型场景**：扫码；拍照上传；视频面试。

```js
try {
  const stream = await navigator.mediaDevices.getUserMedia({ video: true });
  document.querySelector('video').srcObject = stream;
} catch (error) {
  console.log('无法打开摄像头：', error.name);
}
```

**实测**：测试环境没有摄像头，报 `NotFoundError: Requested device not found`。⚠️ 正常拍摄未实机验证。

**注意**：只能在 https 或 localhost 下使用；浏览器会弹窗请用户授权，用户拒绝时报 `NotAllowedError`。

[MDN：getUserMedia](https://developer.mozilla.org/zh-CN/docs/Web/API/MediaDevices/getUserMedia)

### WebRTC：浏览器之间直接传音视频

**能做什么**：两个浏览器之间直接建立连接，传音视频或数据，不经过服务器中转（建立连接时仍需要服务器帮忙交换信息）。

**典型场景**：视频会议、远程协助。

```js
const pc = new RTCPeerConnection();
console.log(pc.signalingState);   // 'stable'
pc.close();
```

**实测**：能创建连接对象，状态为 `stable`。⚠️ 实际连接未实机验证。

**注意**：完整实现很复杂，一般用现成的音视频服务或库。

[MDN：WebRTC API](https://developer.mozilla.org/zh-CN/docs/Web/API/WebRTC_API)

---

## A.4 服务器推送

正文的 fetch 都是「浏览器问、服务器答」。如果要**服务器主动通知浏览器**（新订单来了、审批通过了），用下面两种。

### WebSocket：双向长连接

**能做什么**：浏览器和服务器之间保持一条一直打开的连接，双方随时都能发消息。

**典型场景**：在线聊天、实时协作编辑、股票行情。

```js
const ws = new WebSocket('wss://example.com/chat');
ws.addEventListener('message', (event) => console.log('收到：', event.data));
ws.addEventListener('open', () => ws.send('你好'));
```

**实测**：连接一个不存在的地址 `ws://localhost:5999`，触发 `error` 事件，`readyState` 为 `3`（已关闭），Console 报 `WebSocket connection to 'ws://localhost:5999/' failed: ... net::ERR_CONNECTION_REFUSED`。⚠️ 正常收发未实机验证（需要后端写 WebSocket 接口）。

**注意**：连接会断（网络切换、服务器重启），要自己写断线重连。

[MDN：WebSocket](https://developer.mozilla.org/zh-CN/docs/Web/API/WebSocket)

### EventSource（SSE）：服务器单向推送

**能做什么**：服务器通过一个一直不结束的 HTTP 响应，不断往浏览器推送文字消息；断开后浏览器会**自动重连**。

**典型场景**：消息提醒、任务进度、日志实时显示。只需要服务器 → 浏览器一个方向时，比 WebSocket 简单。

```js
const source = new EventSource('/api/notifications');
source.addEventListener('message', (event) => console.log('通知：', event.data));
```

**实测**：`typeof EventSource` 为 `'function'`。⚠️ 推送功能未实机验证（需要后端返回 `text/event-stream`）。

[MDN：EventSource](https://developer.mozilla.org/zh-CN/docs/Web/API/EventSource)

---

## A.5 更大的存储

### IndexedDB：浏览器里的数据库

**能做什么**：在浏览器里存大量结构化数据（几百 MB 也可以），按键查询、建索引，不像 localStorage 只能存字符串、只有 5 MB。

**典型场景**：离线也能查的产品目录；草稿箱存大量内容；缓存大型数据集。

```js
const request = indexedDB.open('demo', 1);
request.onupgradeneeded = () => request.result.createObjectStore('products', { keyPath: 'id' });
request.onsuccess = () => {
  const db = request.result;
  const tx = db.transaction('products', 'readwrite');
  tx.objectStore('products').put({ id: 1, name: '探头 A' });
};
```

**实测**：存入后再按 id 1 读出，得到 `{"id":1,"name":"探头 A"}`。

**注意**：原生 API 是基于事件回调的，写起来比较绕，实际常用封装库（如 idb）。按来源隔离，用户清除浏览器数据时会被删掉。

[MDN：IndexedDB](https://developer.mozilla.org/zh-CN/docs/Web/API/IndexedDB_API)

### Cache API：缓存请求和响应

**能做什么**：把「请求 → 响应」成对存下来，之后不用联网就能拿到响应。通常配合 Service Worker 做离线。

```js
const cache = await caches.open('v1');
await cache.add('/ch02/index.html');                  // 请求一次并存下来
const response = await cache.match('/ch02/index.html');
```

**实测**：存入后 `match` 拿到状态 `200` 的响应，缓存里有 1 条。

**注意**：只能在 https 或 localhost 下使用。它和浏览器自动的 HTTP 缓存是两回事，需要代码自己管理更新和删除。

[MDN：Cache](https://developer.mozilla.org/zh-CN/docs/Web/API/Cache)

---

## A.6 离线与通知

### Service Worker：拦截网络请求的后台脚本

**能做什么**：一个在页面之外运行的脚本，可以拦截本网站发出的所有请求，决定是走网络还是从缓存返回。是做「离线可用」和「可安装的网页应用」（PWA）的基础。

```js
if ('serviceWorker' in navigator) {
  navigator.serviceWorker.register('/sw.js');   // sw.js 里写拦截请求的代码
}
```

**实测**：`'serviceWorker' in navigator` 为 `true`，localhost 被视为安全来源（`isSecureContext` 为 `true`）。⚠️ 注册和拦截请求未实机验证。

**注意**：调试和更新都比较麻烦（旧版本会一直缓存），没有离线需求就不要用。

[MDN：Service Worker API](https://developer.mozilla.org/zh-CN/docs/Web/API/Service_Worker_API)

### Push API：页面关了也能收到推送

**能做什么**：配合 Service Worker 和推送服务，服务器可以在用户没有打开页面时推送消息。

**实测**：`typeof PushManager` 为 `'function'`。⚠️ 推送未实机验证（需要推送服务和服务器配置）。

[MDN：Push API](https://developer.mozilla.org/zh-CN/docs/Web/API/Push_API)

### Notifications：系统通知

**能做什么**：在用户同意后，弹出操作系统级别的通知（屏幕右下角那种）。

```js
const permission = await Notification.requestPermission();
if (permission === 'granted') {
  new Notification('新审批', { body: '探头 A 特价申请待你审批' });
}
```

**实测**：测试环境里 `Notification.permission` 是 `'denied'`。⚠️ 通知弹出未实机验证。

**注意**：要在用户点击后再请求权限，一打开页面就弹授权框，用户多半会拒绝，之后就再也弹不出来了。

[MDN：Notification](https://developer.mozilla.org/zh-CN/docs/Web/API/Notification)

---

## A.7 后台与多页面

### Web Worker：在后台线程运行 JS

**能做什么**：第 20 章说过 JS 一次只能跑一段代码，耗时的计算会卡住页面。Worker 在另一个线程里运行一个 JS 文件，算完再把结果发回来，页面不卡。

**典型场景**：在前端解析很大的 Excel 文件、大量数据的统计计算。

```js
// worker.js
onmessage = (event) => {
  let sum = 0;
  for (let i = 1; i <= event.data; i++) sum += i;
  postMessage(sum);
};

// 页面里
const worker = new Worker('/js/worker.js');
worker.onmessage = (event) => console.log('结果：', event.data);
worker.postMessage(1000000);
```

**实测**：计算 1 到 1000000 的和，收到 `sum=500000500000`。

**注意**：Worker 里**不能操作 DOM**（没有 document），只能计算后把结果发回页面，由页面去改 DOM。

[MDN：Web Workers API](https://developer.mozilla.org/zh-CN/docs/Web/API/Web_Workers_API)

### BroadcastChannel：同一网站的多个标签页互相通知

**能做什么**：同一来源打开的多个标签页之间发消息。

**典型场景**：一个标签页里修改了价格，其他打开着同一列表的标签页自动刷新；一个标签页退出登录，其他标签页也跳到登录页。

```js
const channel = new BroadcastChannel('prices');
channel.postMessage('价格已更新');                         // 发送
channel.onmessage = (event) => console.log(event.data);  // 其他标签页里接收
```

**实测**：两个频道对象之间收到 `价格已更新`。

[MDN：BroadcastChannel](https://developer.mozilla.org/zh-CN/docs/Web/API/BroadcastChannel)

---

## A.8 剪贴板与文件

### Clipboard：读写剪贴板

**能做什么**：把文字（或图片）写进剪贴板，或读出剪贴板内容。

**典型场景**：「复制订单号」按钮、「复制链接」按钮。

```js
document.querySelector('#copy').addEventListener('click', async () => {
  await navigator.clipboard.writeText('SO-2026-0001');
});
```

**实测**：测试环境没有剪贴板权限，报 `NotAllowedError: Failed to execute 'writeText' on 'Clipboard': Write permission denied.`。⚠️ 正常复制未实机验证。

**注意**：要在用户点击等操作的监听里调用；只能在 https 或 localhost 下使用。读剪贴板需要用户授权。

[MDN：Clipboard API](https://developer.mozilla.org/zh-CN/docs/Web/API/Clipboard_API)

### 拖放

**能做什么**：元素设 `draggable="true"` 后可以被拖动，配合 `dragstart`、`dragover`、`drop` 事件实现拖动排序；也能把电脑上的文件直接拖进页面（`drop` 事件的 `event.dataTransfer.files`，和第 28 章的 `input.files` 一样是文件列表）。

**典型场景**：把附件拖进上传区域；拖动调整审批顺序。

```js
const zone = document.querySelector('#dropZone');
zone.addEventListener('dragover', (event) => event.preventDefault());   // 不阻止就不允许放下
zone.addEventListener('drop', (event) => {
  event.preventDefault();                                              // 不阻止浏览器会直接打开文件
  console.log('拖进来的文件：', event.dataTransfer.files[0].name);
});
```

**实测**：`draggable` 属性可以设置，`DataTransfer` 存在。⚠️ 拖动操作未实机验证。

[MDN：HTML 拖放 API](https://developer.mozilla.org/zh-CN/docs/Web/API/HTML_Drag_and_Drop_API)

### File System Access：直接读写本地文件

**能做什么**：让用户选一个本地文件或文件夹，页面可以读取、修改后**写回原文件**（`<input type="file">` 只能读）。

```js
const [handle] = await window.showOpenFilePicker();
const file = await handle.getFile();
console.log(await file.text());
```

**实测**：`showOpenFilePicker` 存在（Chromium 内核）。⚠️ 选择文件、写回未实机验证。

**注意**：目前主要是 Chrome、Edge 支持，Firefox、Safari 不支持完整功能，用之前判断是否存在。

[MDN：File System API](https://developer.mozilla.org/zh-CN/docs/Web/API/File_System_API)

---

## A.9 设备能力

### Geolocation：地理位置

**能做什么**：在用户同意后获取当前位置的经纬度。

**典型场景**：外勤人员签到；查找最近的服务网点。

```js
navigator.geolocation.getCurrentPosition(
  (position) => console.log(position.coords.latitude, position.coords.longitude),
  (error) => console.log('定位失败：', error.message),
);
```

**实测**：`navigator.geolocation` 存在。⚠️ 实际定位未实机验证。

**注意**：只能在 https 或 localhost 下使用；台式机通常是按网络估算的，精度很差。

[MDN：Geolocation API](https://developer.mozilla.org/zh-CN/docs/Web/API/Geolocation_API)

### Web Share：调用系统的分享菜单

**能做什么**：在手机上弹出系统自带的分享菜单（微信、邮件等）。

```js
if (navigator.share) {
  await navigator.share({ title: '探头 A', url: location.href });
}
```

**实测**：测试环境（桌面无头浏览器）里 `navigator.share` 是 `undefined`。⚠️ 分享未实机验证。

**注意**：主要在手机浏览器上可用，桌面浏览器支持不全，要先判断是否存在，不存在时改成「复制链接」。

[MDN：Navigator.share](https://developer.mozilla.org/zh-CN/docs/Web/API/Navigator/share)

### Fullscreen：全屏显示

**能做什么**：让某个元素（或整个页面）占满整个屏幕。

**典型场景**：大屏看板、图片和视频全屏查看。

```js
document.querySelector('#dashboard').requestFullscreen();
// 退出：document.exitFullscreen()
```

**实测**：调用 `requestFullscreen()` 成功（无头浏览器里没有真实的屏幕效果）。⚠️ 全屏显示效果未实机验证。

**注意**：必须由用户操作（点击）触发；用户按 Esc 会退出。

[MDN：Fullscreen API](https://developer.mozilla.org/zh-CN/docs/Web/API/Fullscreen_API)

### Screen Wake Lock：防止屏幕熄灭

**能做什么**：页面显示期间不让屏幕自动变暗、锁屏。

**典型场景**：仓库扫码页面、看板。

```js
const lock = await navigator.wakeLock.request('screen');
// 不需要时：lock.release()
```

**实测**：`'wakeLock' in navigator` 为 `true`。⚠️ 实际效果未实机验证。

[MDN：Screen Wake Lock API](https://developer.mozilla.org/zh-CN/docs/Web/API/Screen_Wake_Lock_API)

---

## A.10 安全与性能

### Web Crypto：加密、哈希、随机数

**能做什么**：计算哈希（SHA-256 等）、加密解密、生成安全的随机数和 UUID。

**典型场景**：上传前计算文件指纹用于去重；生成唯一的临时编号。

```js
const bytes = new TextEncoder().encode('探头 A');
const hash = await crypto.subtle.digest('SHA-256', bytes);
const hex = Array.from(new Uint8Array(hash)).map((x) => x.toString(16).padStart(2, '0')).join('');
const id = crypto.randomUUID();                // 例如 '3b1f...'，36 个字符
```

**实测**：`探头 A` 的 SHA-256 前 16 位是 `946e0f94f8214d05`；`randomUUID()` 长度是 36。

**注意**：`crypto.subtle` 只能在 https 或 localhost 下使用。**前端加密不能代替后端安全**：前端代码用户都看得到，密码校验等必须在后端做。生成随机数要用 `crypto.getRandomValues`，不要用 `Math.random()`。

[MDN：Web Crypto API](https://developer.mozilla.org/zh-CN/docs/Web/API/Web_Crypto_API)

### WebAuthn：指纹、人脸、通行密钥登录

**能做什么**：用电脑或手机自带的指纹、人脸识别、硬件密钥来登录，不需要密码（通行密钥 Passkey 就是基于它）。

**实测**：`typeof PublicKeyCredential` 为 `'function'`。⚠️ 注册和登录未实机验证（需要后端配合，流程复杂）。

**注意**：需要后端实现对应的协议，一般用现成的库。

[MDN：Web Authentication API](https://developer.mozilla.org/zh-CN/docs/Web/API/Web_Authentication_API)

### Performance：测量耗时

**能做什么**：`performance.now()` 返回精确到小数毫秒的时间，用来测量代码耗时；`performance.getEntriesByType('navigation')` 能看到页面加载各阶段的时间。

```js
const t0 = performance.now();
render();
console.log('渲染用了', performance.now() - t0, '毫秒');
```

**实测**：一个 100 万次的循环耗时大于 0；`navigation` 记录的 `type` 是 `navigate`，`domContentLoadedEventEnd` 大于 0。

**注意**：比 `Date.now()` 精确，而且不受修改系统时间的影响，测耗时用它。

[MDN：Performance](https://developer.mozilla.org/zh-CN/docs/Web/API/Performance)

### navigator.sendBeacon：页面关闭时可靠地发一条数据

**能做什么**：把一小段数据用 POST 发给服务器，**即使页面马上就要关闭也能发出去**（普通 fetch 在页面关闭时可能被取消）。

**典型场景**：页面关闭时上报用户停留时间、操作日志。

```js
window.addEventListener('pagehide', () => {
  navigator.sendBeacon('/api/logs', JSON.stringify({ page: location.pathname, seconds: 120 }));
});
```

**实测**：调用返回 `true`（表示浏览器已接收这个发送任务，不代表服务器处理成功）。

**注意**：拿不到响应，只适合「发出去就行」的数据。

[MDN：Navigator.sendBeacon](https://developer.mozilla.org/zh-CN/docs/Web/API/Navigator/sendBeacon)

### structuredClone：深拷贝一个对象

**能做什么**：完整复制一个对象，包括里面嵌套的对象和数组（第 33 章说过展开 `{ ...obj }` 只复制一层）。

```js
const copy = structuredClone({ a: [1, 2] });
```

**实测**：得到 `{"a":[1,2]}`，修改副本不影响原对象。

**注意**：函数、DOM 元素不能被复制，会报错。

[MDN：structuredClone](https://developer.mozilla.org/zh-CN/docs/Web/API/Window/structuredClone)
