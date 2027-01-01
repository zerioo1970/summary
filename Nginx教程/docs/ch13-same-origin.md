# 第 13 章 前端和后端放在同一个域名下

> 第四部分"后端"的第 3 章。

## 这一章解决什么问题

页面在 `www.price.test`，接口在 `api.price.test`，两边都单独测过，都正常。可是让 React 页面去调用接口，页面上显示"读取失败"，浏览器控制台里一行红字：`blocked by CORS policy`。

常见的解决办法是让后端返回跨域许可头（CORS）。还有一个更省事的办法：**让页面和接口用同一个域名**。nginx 按路径分工：`/api/` 开头的转给 .NET，其余的直接给 React 文件。浏览器眼里只有一个网站，跨域问题根本不会出现。这一章先亲眼看到跨域失败，再用这个办法解决，最后弄清 `proxy_pass` 末尾那个斜杠的作用。

## 开始之前

- 上一章你已经会了：`proxy_pass`、`include proxy_params`；PriceApi（第 12 章版本，带 `UseForwardedHeaders`）运行在 `127.0.0.1:5080`。
- 第 10 章的 `web` 站点（`www.price.test`）正在运行，放的是第 9 章打包的 React 页面。
- 本章的 React 项目在第 9 章的基础上改了 2 个文件、加了 1 个文件，在仓库 [`code/ch13/price-web/src/`](../code/ch13/price-web/src/)；打包好的同域名版本在 [`code/ch13/dist/`](../code/ch13/dist/)。

本章 3 个新概念：**同源和跨域（CORS）**、**按路径分工：/api/ 交给后端**、**proxy_pass 末尾的斜杠**。

---

## 13.1 先看跨域失败

### 白话定义

浏览器把"协议 + 域名 + 端口"三样都相同的叫**同源**（same origin）。`http://www.price.test` 和 `http://api.price.test` 域名不同，是**不同源**。

页面里的 JS 去请求另一个源的接口，叫**跨域**。浏览器出于安全考虑，默认**不让页面读到跨域请求的结果**，除非对方在响应里写明 `Access-Control-Allow-Origin: 允许的源`。这套规则叫 CORS（Cross-Origin Resource Sharing，跨源资源共享）。

关键一点：这是**浏览器**的限制。用 curl、Postman 直接访问接口不会有这个问题，所以"接口单独测是好的，页面一调用就失败"。

### 🖼 图解

```mermaid
graph TB
    A["浏览器打开 http://www.price.test<br/>页面 JS 请求 http://api.price.test/api/products"] --> B["请求照常发到 nginx → PriceApi<br/>接口返回 200 和 JSON"]
    B --> C{"响应里有<br/>Access-Control-Allow-Origin 吗"}
    C -->|"没有"| D["浏览器把结果扣下<br/>JS 只拿到 Failed to fetch"]
```

### 💻 动手：修改 React 代码，让列表从接口读取

**步骤 1**：在第 9 章的 React 项目里，把 `src/products.ts` 换成：

```ts
// src/products.ts：产品类型和读取接口的函数（第 13 章：数据改为从 .NET 接口读取）
export type Product = {
  id: number
  code: string
  name: string
  price: number
}

// 接口地址的前缀。默认是空字符串，也就是"和页面同一个域名"：请求 /api/products。
// 打包时可以用环境变量 VITE_API_BASE 改成别的域名（13.1 节用来演示跨域）。
const apiBase: string = import.meta.env.VITE_API_BASE ?? ''

export async function fetchProducts(): Promise<Product[]> {
  const response = await fetch(`${apiBase}/api/products`)
  if (!response.ok) throw new Error(`接口返回 ${response.status}`)
  return (await response.json()) as Product[]
}
```

**步骤 2**：新建 `src/vite-env.d.ts`，声明这个环境变量的类型（TypeScript strict 模式下不声明会报错）：

```ts
// src/vite-env.d.ts：告诉 TypeScript 有哪些 VITE_ 开头的环境变量
/// <reference types="vite/client" />

interface ImportMetaEnv {
  readonly VITE_API_BASE?: string
}
```

**步骤 3**：把 `src/App.tsx` 换成：

```tsx
// src/App.tsx：产品列表改为从接口读取（第 13 章）
import { useEffect, useState } from 'react'
import { Link, Route, Routes, useParams } from 'react-router'
import { fetchProducts, type Product } from './products.ts'

// 读取的三种状态：读取中、成功、失败
type LoadState =
  | { kind: 'loading' }
  | { kind: 'ok'; products: Product[] }
  | { kind: 'error'; message: string }

function useProducts(): LoadState {
  const [state, setState] = useState<LoadState>({ kind: 'loading' })
  useEffect(() => {
    fetchProducts()
      .then((products) => setState({ kind: 'ok', products }))
      .catch((e: unknown) => setState({ kind: 'error', message: e instanceof Error ? e.message : String(e) }))
  }, [])
  return state
}

function ProductList() {
  const state = useProducts()
  if (state.kind === 'loading') return <p>读取中……</p>
  if (state.kind === 'error') return <p>读取失败：{state.message}</p>
  return (
    <table>
      <thead>
        <tr><th>型号</th><th>名称</th><th>单价</th></tr>
      </thead>
      <tbody>
        {state.products.map((p) => (
          <tr key={p.id}>
            <td><Link to={`/products/${p.id}`}>{p.code}</Link></td>
            <td>{p.name}</td>
            <td>{p.price}</td>
          </tr>
        ))}
      </tbody>
    </table>
  )
}

function ProductDetail() {
  const { id } = useParams()
  const state = useProducts()
  if (state.kind !== 'ok') return <p>读取中……</p>
  const product = state.products.find((p) => String(p.id) === id)
  if (!product) return <p>没有这个产品</p>
  return <p>{product.code}：{product.name}，单价 {product.price} 元</p>
}

export default function App() {
  return (
    <>
      <h1>产品价格</h1>
      <nav>
        <Link to="/">产品列表</Link>
        <Link to="/about">关于</Link>
      </nav>
      <Routes>
        <Route path="/" element={<ProductList />} />
        <Route path="/products/:id" element={<ProductDetail />} />
        <Route path="/about" element={<p>产品数据来自 /api/products。</p>} />
      </Routes>
    </>
  )
}
```

> `tsc -b`、`oxlint` 实测都没有错误和警告。

**步骤 4**：先打一个"跨域版"：让页面去请求 `http://api.price.test`。在 PowerShell 里设置环境变量后打包：

```powershell
PS D:\nginx-study\price-web> $env:VITE_API_BASE = "http://api.price.test"
PS D:\nginx-study\price-web> npm run build
PS D:\nginx-study\price-web> Remove-Item Env:VITE_API_BASE
```

最后一行删掉这个环境变量，免得后面打包时还带着它。

> ⚠️ PowerShell 设置环境变量的写法未实机验证；打包在 Linux 上用 `VITE_API_BASE=http://api.price.test npx vite build` 实测。

**步骤 5**：按第 9 章"发布新版本"的步骤发布到 `/var/www/web`。

**步骤 6**：浏览器打开 `http://www.price.test`：

![跨域失败](images/ch13-跨域失败.png)

*图 13-1：页面调用另一个域名的接口，显示"读取失败：Failed to fetch"（无头浏览器实测截图）。*

按 `F12` 打开开发者工具，`Console`（控制台）里能看到（实测）：

```text
Access to fetch at 'http://api.price.test/api/products' from origin 'http://www.price.test' has been blocked by CORS policy: No 'Access-Control-Allow-Origin' header is present on the requested resource.
```

### 🔍 拆解

| 看哪里 | 说明 |
|---|---|
| `from origin 'http://www.price.test'` | 页面所在的源 |
| `fetch at 'http://api.price.test/...'` | 要访问的另一个源 |
| `No 'Access-Control-Allow-Origin' header` | 对方没有声明允许，浏览器扣下结果 |

请求其实已经到达了 PriceApi（nginx 访问日志里有这一条，状态 200）。被拦住的是**浏览器把结果交给 JS 这一步**。

### 什么时候跨域是对的

| 情况 | 原因 |
|---|---|
| 接口要给好几个不同域名的网站、手机 App、合作方用 | 接口独立一个域名更合理，在 .NET 里配置 CORS（`builder.Services.AddCors`），明确列出允许的源。注意：页面发 `POST` 提交 JSON、或者带了自定义请求头时，浏览器会先发一个 `OPTIONS` 请求问对方"允许吗"（叫预检，preflight），对方答应了才发真正的请求。CORS 要在 .NET 里配，由程序回答这个 `OPTIONS`，不要在 nginx 里手写一堆 `add_header Access-Control-...` |
| 开发时页面在 `localhost:5173`，接口在别处 | 开发阶段用 Vite 的开发代理解决，和部署无关 |

---

## 13.2 同一个域名：/api/ 交给后端

### 🖼 图解

```mermaid
graph TB
    A["浏览器只访问 http://www.price.test"] --> B{"nginx 按路径分"}
    B -->|"/api/products"| C["location /api/<br/>proxy_pass → PriceApi"]
    B -->|"/、/about、/assets/..."| D["location / 和 /assets/<br/>读 /var/www/web 的文件"]
```

页面和接口同源，浏览器不做跨域检查，也就不需要 CORS。

### 💻 动手

**步骤 1**：不设环境变量，重新打包（这次 `apiBase` 是空字符串，页面请求 `/api/products`）：

```powershell
PS D:\nginx-study\price-web> npm run build
```

发布到 `/var/www/web`。现在先**不改** nginx，看看会怎样。浏览器刷新 `http://www.price.test`，页面显示（实测）：

```text
读取失败：Unexpected token '<', "<!doctype "... is not valid JSON
```

`/api/products` 没有对应的 location，走了 `location /` 的 `try_files ... /index.html`，nginx 返回了 **200 的 index.html**。JS 把 HTML 当 JSON 解析，第一个字符 `<` 就出错了。看到这个错误，就去查 `/api/` 有没有被转到后端。

**步骤 2**：修改 `web` 站点（仓库 [`code/ch13/web.conf`](../code/ch13/web.conf)）：

```nginx
# /etc/nginx/sites-available/web：页面和接口放在同一个域名 www.price.test 下（第 13 章）
server {
    listen 80;
    listen [::]:80;

    server_name www.price.test;

    root /var/www/web;
    index index.html;

    # /api/ 开头的交给 .NET 程序，其余的由 nginx 直接给 React 的文件
    location /api/ {
        proxy_pass http://127.0.0.1:5080;      # 末尾不带 /：请求路径原样转过去（/api/products → /api/products）
        include proxy_params;
    }

    location / {
        try_files $uri $uri/ /index.html;
    }

    location /assets/ {
        try_files $uri =404;
    }
}
```

**步骤 3**：上传到服务器家目录：

```powershell
PS D:\nginx-study> scp ch13\web.conf ubuntu@192.168.1.50:~/
```

这里假设你把仓库的 `code/ch13/web.conf` 放在了 `D:\nginx-study\ch13\` 里；你自己新建的文件放在别处，就换成你的路径。

**步骤 4**：备份、覆盖、检查、reload（第 6 章流程）：

```bash
ubuntu@web01:~$ cp /etc/nginx/sites-available/web ~/nginx-backup/web.$(date +%Y%m%d-%H%M)
ubuntu@web01:~$ sudo cp ~/web.conf /etc/nginx/sites-available/web
ubuntu@web01:~$ sudo nginx -t
ubuntu@web01:~$ sudo systemctl reload nginx
ubuntu@web01:~$ curl -s -i -H "Host: www.price.test" http://192.168.1.50/api/products/2 | grep -E 'HTTP|Content-Type|"id"'
HTTP/1.1 200 OK
Content-Type: application/json; charset=utf-8
{"id":2,"code":"US-200","name":"台式超声主机","price":25600}
```

实测输出，`Content-Type` 是 JSON 了。

第一行的 `$(date +%Y%m%d-%H%M)` 会先被替换成当前的日期时间（比如 `20261211-0715`），所以备份文件名是 `web.20261211-0715`，每次备份都不会重名。`$( )` 的意思是"先执行括号里的命令，把它的输出放在这里"。最后一行的 `curl -i` 把响应头和内容一起显示，`grep -E 'A|B|C'` 只留下包含 A、B 或 C 的行。

**步骤 5**：浏览器刷新 `http://www.price.test`：

![同域名下读取成功](images/ch13-同域成功.png)

*图 13-2：页面和接口同一个域名，列表从接口读取成功（无头浏览器实测截图）。*

浏览器实测发出的请求：

```text
200 http://www.price.test/
200 http://www.price.test/assets/index-M61W-sng.css
200 http://www.price.test/assets/index-CPfE80ey.js
200 http://www.price.test/api/products
```

四个请求都是 `www.price.test`，控制台没有任何错误。直接打开 `http://www.price.test/products/3`，也显示 `PR-01：线阵探头，单价 3200 元`。

### 🔍 拆解：location 怎么分

按第 8 章的规则，没有 `=`、没有正则，比最长前缀：

| 请求 | 对得上的前缀 | 选中 |
|---|---|---|
| `/api/products` | `/`、`/api/` | `/api/` → 转给 PriceApi |
| `/assets/index-xxx.js` | `/`、`/assets/` | `/assets/` → 读文件 |
| `/about`、`/products/3` | `/` | `/` → 回退到 index.html |

所以 `location /api/` 写在 `location /` 前面还是后面都一样。

这样部署还有两个好处：

| 好处 | 原因 |
|---|---|
| 接口不需要单独的域名和证书 | 第 14 章只给 `www.price.test` 配 HTTPS，接口自动跟着变成 HTTPS |
| 页面代码里不写死接口地址 | 测试环境、正式环境都请求 `/api/...`，换服务器不用重新打包 |

### 改坏一处试试：location 写成 /api（不带斜杠）

写成 `location /api {`，`/apifoo` 这种网址也会被转给后端（第 8 章 8.1 节：前缀不带斜杠会匹配更多）。实测：

```bash
ubuntu@web01:~$ curl -s -o /dev/null -w '%{http_code}\n' -H "Host: www.price.test" http://192.168.1.50/apifoo
404
```

这个 `404` 是 .NET 返回的，而不是 React 页面（写成 `location /api/` 时，`/apifoo` 走 `location /`，返回 index.html，状态 200）。给接口写前缀时带上末尾的 `/`。

### 什么时候不该放在同一个域名

13.1 节"什么时候跨域是对的"里的情况。另外，页面和接口的发布、扩容由不同团队负责时，分开域名能各自独立配置。

---

## 13.3 proxy_pass 末尾的斜杠

### 白话定义

`proxy_pass` 后面的地址**有没有路径部分**，决定 nginx 怎样改写转过去的路径：

| 写法 | 规则 | `/api/products/2` 转成 |
|---|---|---|
| `proxy_pass http://127.0.0.1:5080;`（只有地址，没有路径） | 请求路径**原样**转过去 | `/api/products/2` |
| `proxy_pass http://127.0.0.1:5080/;`（末尾一个 `/`，算有路径） | 去掉 location 的前缀 `/api/`，换成 `/` | `/products/2` |
| `proxy_pass http://127.0.0.1:5080/api/;` | 去掉前缀，换成 `/api/` | 原 location 是 `/backend/` 时：`/backend/products/2` → `/api/products/2` |

这和第 9 章 `root` 与 `alias` 的区别是同一个道理：一个原样拼接，一个替换掉前缀。

### 💻 动手

**步骤 1**：把 `web` 里的 `proxy_pass` 改成末尾带 `/`：

```nginx
        proxy_pass http://127.0.0.1:5080/;
```

检查、reload 后（实测）：

```bash
ubuntu@web01:~$ curl -s -o /dev/null -w '%{http_code}\n' -H "Host: www.price.test" http://192.168.1.50/api/products/2
404
ubuntu@web01:~$ curl -s -H "Host: www.price.test" http://192.168.1.50/api/api/products/2
{"id":2,"code":"US-200","name":"台式超声主机","price":25600}
```

`/api/products/2` 被改成了 `/products/2`，PriceApi 没有这个接口，返回 404。要写成 `/api/api/products/2` 才能对上。

**步骤 2**：替换前缀的正确用法。假设页面要用 `/backend/` 这个前缀，而后端接口是 `/api/`：

```nginx
    location /backend/ {
        proxy_pass http://127.0.0.1:5080/api/;
        include proxy_params;
    }
```

实测：

```bash
ubuntu@web01:~$ curl -s -H "Host: www.price.test" http://192.168.1.50/backend/products/2
{"id":2,"code":"US-200","name":"台式超声主机","price":25600}
```

**步骤 3**：改回 13.2 节的写法：`proxy_pass http://127.0.0.1:5080;`（不带斜杠），并**删掉步骤 2 加的整个 `location /backend/ { ... }` 块**（页面用不到它，留着等于多开了一个接口入口），检查、reload。

三种写法放在一起看：

```mermaid
graph TB
    A["请求 /api/products/2<br/>进了 location /api/"] --> B{"proxy_pass 地址后面<br/>有没有路径"}
    B -->|"没有<br/>http://127.0.0.1:5080"| C["原样转发<br/>/api/products/2"]
    B -->|"有"| D{"写的路径是"}
    D -->|"/"| E["去掉 /api/ 换成 /<br/>/products/2，404"]
    D -->|"/api/"| F["去掉前缀换成 /api/<br/>/api/products/2"]
```

### 🔍 怎么选

**前端请求的路径和后端接口的路径一致时（本教程就是这样，都是 `/api/...`），`proxy_pass` 只写地址，末尾不加任何东西。**这是最不容易出错的写法。只有两边路径不一样、需要换前缀时，才在后面写路径。

### 改坏一处试试

上面步骤 1 就是：多一个斜杠，所有接口 404，而且 404 是 .NET 返回的（响应内容是空的，不是 nginx 那个写着 `404 Not Found` 和 `nginx/1.28.3` 的错误页面），容易误以为是程序的问题。遇到"经过 nginx 是 404，直接 `curl http://127.0.0.1:5080/api/...` 是 200"，先看 `proxy_pass` 末尾。

---

## 🧱 类比

| 概念 | 日常生活里的样子 |
|---|---|
| 同源策略 | 小区门卫规定：住户可以收自己小区快递点的包裹；别的小区送来的，要有对方开的"允许转交"条子才能领 |
| 同一个域名按路径分 | 把快递点直接开在小区里，包裹从此都算"本小区的"，不需要条子 |
| proxy_pass 的斜杠 | 转寄地址只写"3 号楼"：原信封上的"3 号楼 502 室"照抄；写成"3 号楼/"：把原地址前缀划掉换成新的，抄错一个字就送错门 |

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 页面显示 `Failed to fetch`，控制台 `blocked by CORS policy`（实测） | 页面和接口不同源 | 按 13.2 节放到同一个域名下；或者在 .NET 里配置 CORS |
| `Unexpected token '<', "<!doctype "... is not valid JSON`（实测） | `/api/` 没转给后端，被 `try_files` 回退成了 index.html | 加 `location /api/ { proxy_pass ...; }` |
| 所有接口经过 nginx 是 404，直连 5080 是 200（实测） | `proxy_pass` 末尾多了 `/`，路径前缀被去掉了 | 写成 `proxy_pass http://127.0.0.1:5080;` |
| 用 curl 测接口一切正常，但页面调用失败 | 跨域限制只在浏览器里发生 | 用浏览器 `F12` 的控制台和"网络"面板看 |
| 打包后的页面还在请求旧的接口域名 | 打包时环境变量 `VITE_API_BASE` 还在，被写进了 JS | `Remove-Item Env:VITE_API_BASE` 后重新打包 |

---

## 🎯 动手练习

**练习 1：接口健康检查也走同一个域名**

PriceApi 没有 `/health` 接口。在 `web` 站点里加一个 `location = /api/health`，由 nginx 转给 PriceApi 的 `/api/products`，这样监控访问 `http://www.price.test/api/health` 时，真正检查的是后端程序。

验收标准：

- PriceApi 运行时，`curl -s -o /dev/null -w '%{http_code}\n' -H "Host: www.price.test" http://192.168.1.50/api/health` 显示 `200`；
- PriceApi 停止时显示 `502`。

提示：`location = /api/health` 里的 `proxy_pass` 要写上完整的目标路径。

**练习 2：说出每个请求的去向**

不运行，判断下面 5 个请求在 13.2 节的配置下分别由哪个 location 处理、最终是 nginx 读文件还是 PriceApi 回答，以及状态码：

1. `/api/products/9`
2. `/assets/not-exist.js`
3. `/products/9`
4. `/api`
5. `/api/whoami`

验收标准：5 个都判断正确，然后用 curl 逐个验证。

卡住了看文末参考答案。

---

## 📌 一句话总结

页面和接口同一个域名，/api/ 转给后端，proxy_pass 末尾不加斜杠。

## 下一章

网站和接口都能用了，但还是 http。下一章给 `www.price.test` 配上 HTTPS，并让 http 自动跳转到 https。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

思路：`= /api/health` 是精确匹配，优先于 `/api/` 前缀；`proxy_pass` 的地址带路径时，精确匹配的整个路径被替换成这个路径。

在 `web` 的 `location /api/` 上面加：

```nginx
    # 健康检查：真正去问一次后端
    location = /api/health {
        proxy_pass http://127.0.0.1:5080/api/products;
        include proxy_params;
    }
```

```bash
ubuntu@web01:~$ sudo nginx -t
ubuntu@web01:~$ sudo systemctl reload nginx
ubuntu@web01:~$ curl -s -o /dev/null -w '%{http_code}\n' -H "Host: www.price.test" http://192.168.1.50/api/health
200
ubuntu@web01:~$ sudo systemctl stop priceapi
ubuntu@web01:~$ curl -s -o /dev/null -w '%{http_code}\n' -H "Host: www.price.test" http://192.168.1.50/api/health
502
ubuntu@web01:~$ sudo systemctl start priceapi
```

完整文件 [`code/ch13/answers/web-health.conf`](../code/ch13/answers/web-health.conf)。更好的做法是在 .NET 里加一个专门的健康检查接口（`app.MapGet("/api/health", ...)`），这里是为了只改 nginx。

### 练习 2

| 请求 | location | 谁回答 | 状态码 |
|---|---|---|---|
| `/api/products/9` | `/api/` | PriceApi，没有 9 号产品 | 404 |
| `/assets/not-exist.js` | `/assets/` | nginx，`try_files $uri =404` | 404 |
| `/products/9` | `/` | nginx 回退到 index.html（页面里会显示"没有这个产品"） | 200 |
| `/api` | 特殊情况，见下 | nginx 跳转到 `/api/` | 301 |
| `/api/whoami` | `/api/` | PriceApi | 200 |

```bash
ubuntu@web01:~$ for u in /api/products/9 /assets/not-exist.js /products/9 /api /api/whoami; do curl -s -o /dev/null -w "$u %{http_code} %{content_type}\n" -H "Host: www.price.test" http://192.168.1.50$u; done
```

实测输出：

```text
/api/products/9 404 
/assets/not-exist.js 404 text/html
/products/9 200 text/html
/api 301 text/html
/api/whoami 200 application/json; charset=utf-8
```

`content_type` 能帮你区分谁回答的：`application/json` 是 PriceApi；PriceApi 的 404 没有内容，所以类型是空的；`text/html` 是 nginx 给的文件或页面。

第 4 个最容易判断错。按第 8 章的规则它应该进 `location /`，但实测是 301。nginx 有一条专门的规则：一个以 `/` 结尾的前缀 location 里写了 `proxy_pass`，访问者请求的正好是"去掉末尾斜杠"的那个路径（`/api`）时，nginx 直接 301 跳转到 `/api/`。和第 7 章目录不带斜杠时的 301 是同样的用意。
