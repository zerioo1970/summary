# 第 11C 章 跨域：浏览器为什么拦下了请求

## 这一章解决什么问题

模拟接口已经在 3001 端口运行，地址栏打开它也能看到数据。可是让页面直接 `fetch('http://localhost:3001/api/products')`，页面却显示「加载失败：Failed to fetch」。本章看清楚是谁拦下了请求、为什么拦，以及它保护的是谁。

本章只讲一个技术点：**跨域（CORS）**。

## 开始之前

- 上一章你已经会了：用 `npm run mock` 启动模拟接口，它和开发服务器同时运行。
- 起点代码：仓库 `code/ch11B/price-list`（不含练习答案）。两个终端分别启动开发服务器和模拟接口。
- 预计耗时：35 分钟。

## 正文

### 11C.1 跨域是什么

**白话定义**：同源（same origin）指两个地址的**协议、主机名、端口**三样都相同。浏览器默认不允许页面里的 JavaScript 读取**不同源**接口的响应，除非那个接口在响应头里明确声明「允许这个来源访问」。这套规则叫 CORS（Cross-Origin Resource Sharing，跨源资源共享），违反时的报错俗称「跨域」。

**业务场景**：前端开发服务器在 `http://localhost:5173`，模拟接口在 `http://localhost:3001`。端口不同，就是不同源，页面直接请求接口会被浏览器拦下。连公司的真实后端时也一样。

**反例（什么时候不该用）**：这一节讲的是一个**要避开**的问题，不是一个要用的功能。不要为了让请求通过，去装浏览器插件关掉检查，或者用参数启动一个关闭安全检查的浏览器：只有你自己的电脑能用，用户那边照样失败。正确的做法是第 11D 章的开发代理，或者由后端在响应里加上 CORS 响应头（11C.2 节实测）。

| 地址 A | 地址 B | 同源吗 | 原因 |
| --- | --- | --- | --- |
| `http://localhost:5173/` | `http://localhost:5173/api/products` | 是 | 三样都相同，路径不算 |
| `http://localhost:5173/` | `http://localhost:3001/api/products` | 否 | 端口不同 |
| `http://localhost:5173/` | `https://localhost:5173/` | 否 | 协议不同 |
| `http://localhost:5173/` | `http://127.0.0.1:5173/` | 否 | 主机名写法不同，浏览器按字面比较 |

#### 🖼 图解

```mermaid
graph TB
    A["5173 上的页面<br/>fetch 3001 的接口"] --> B["本例的 GET 请求照常发出<br/>服务器照常处理、返回"]
    B --> C["浏览器检查响应头<br/>没有允许 5173 访问"]
    C --> D["浏览器扣下响应<br/>fetch 报 Failed to fetch"]
```

拦截发生在**浏览器**里，不在服务器上：像本例这样的 GET 请求其实已经到达服务器并被处理了，只是浏览器不把结果交给页面。带 JSON 请求体的 POST、PUT 和 DELETE 不一样：浏览器会先发一个 OPTIONS「预检」请求问服务器允不允许，不允许就根本不发真正的请求（第 15B 章练习 2 会看到）。

#### 💻 最小可运行代码

开发服务器（第一个终端的 `npm run dev`）和模拟接口（第二个终端的 `npm run mock`）都保持运行。用下面的内容整个替换 `src/hooks/useProducts.ts`，只改了 `fetch` 那一行，直接写模拟接口的完整地址：

```ts
// src/hooks/useProducts.ts
// 自定义 Hook：把「加载产品 + 增删改」这一整套逻辑打包，任何组件调用它都能用
import { useEffect, useState } from 'react'
import type { Product } from '../types.ts'

export type LoadState =
  | { status: 'loading' }
  | { status: 'error'; message: string }
  | { status: 'success'; products: Product[] }

// 名字以 use 开头是约定：lint 靠它认出这是 Hook，按 Hook 的规则检查（React 运行时并不看名字）
export function useProducts() {
  const [state, setState] = useState<LoadState>({ status: 'loading' })

  useEffect(() => {
    let ignore = false

    async function load() {
      try {
        // 直接写模拟接口的完整地址。页面在 5173 端口，接口在 3001 端口，浏览器会拦下这个请求
        const response = await fetch('http://localhost:3001/api/products')
        if (!response.ok) {
          throw new Error(`服务器返回 ${response.status}`)
        }
        const products: Product[] = await response.json()
        if (!ignore) {
          setState({ status: 'success', products })
        }
      } catch (err) {
        if (!ignore) {
          setState({ status: 'error', message: err instanceof Error ? err.message : String(err) })
        }
      }
    }

    load()
    return () => {
      ignore = true
    }
  }, [])

  function addProduct(product: Product) {
    if (state.status !== 'success') return
    // 添加：展开旧数组，在末尾放新产品，得到一个新数组
    setState({ status: 'success', products: [...state.products, product] })
  }

  function deleteProduct(id: number) {
    if (state.status !== 'success') return
    setState({ status: 'success', products: state.products.filter((p) => p.id !== id) })
  }

  function restockProduct(id: number) {
    if (state.status !== 'success') return
    setState({
      status: 'success',
      products: state.products.map((p) => (p.id === id ? { ...p, stock: p.stock + 1 } : p)),
    })
  }

  // 返回一个对象，调用方按名字取自己需要的部分
  return { state, addProduct, deleteProduct, restockProduct }
}
```

#### 🔍 拆解运行结果

刷新列表页，实测显示「共 0 种产品」「加载失败：Failed to fetch」。`F12` 控制台里是：

```text
Access to fetch at 'http://localhost:3001/api/products' from origin 'http://localhost:5173' has been blocked by CORS policy: No 'Access-Control-Allow-Origin' header is present on the requested resource.
```

逐段看这句报错：

| 片段 | 含义 |
| --- | --- |
| `Access to fetch at 'http://localhost:3001/...'` | 要请求的接口地址 |
| `from origin 'http://localhost:5173'` | 发起请求的页面来源 |
| `blocked by CORS policy` | 被跨域规则拦下 |
| `No 'Access-Control-Allow-Origin' header` | 原因：响应里没有「允许谁访问」的响应头 |

再看第二个终端（模拟接口）：多了两行 `GET /api/products`（StrictMode 让 effect 执行了两次）。这证明请求确实到达了服务器，服务器也返回了数据，是浏览器没让页面拿到。

#### 改坏一处试试

在浏览器地址栏**直接打开** `http://localhost:3001/api/products`，JSON 正常显示，没有任何报错。

跨域规则只管「一个页面里的 JavaScript 读取另一个来源的数据」。直接在地址栏打开时，当前页面就是 3001 自己，不存在「跨」。所以「地址栏能打开，页面里请求却失败」几乎一定是跨域问题。

### 11C.2 浏览器为什么要管：它保护的是谁

请求已经到了服务器，数据也返回了，浏览器再把响应扣下来，有什么用？为什么 curl、Postman、后端程序去请求同一个地址，就没有这个限制？

**白话定义**：跨域规则保护的是**正在用浏览器的那个人**。浏览器替用户上网：它能访问用户能访问的地方（公司内网里的系统、用户已经登录的网站），还会自动带上这个用户的登录信息。如果任何网页里的 JavaScript 都能读取别的网站的响应，那么用户打开一个陌生网页时，这个网页的代码就能悄悄请求公司内网的接口，把读到的数据发走，用户完全不知道。所以浏览器默认规定：页面只能读**自己来源**的响应；别的来源要读，必须那个接口**自己声明**「允许这个来源」。

curl、Postman、后端程序不受限，是因为它们没有「一个陌生网页借用户身份发请求」这回事：是谁在请求、请求什么，都是用它的人自己决定的。

**浏览器怎么判断**：发跨域请求时，浏览器会自动在请求里加一个请求头 `Origin`，写明发起请求的页面来源；服务器如果允许，就在响应里加一个响应头 `Access-Control-Allow-Origin`，写上允许的来源。浏览器拿到响应，对一下这两个值，对上了才把响应交给页面。

```mermaid
graph TB
    A["5173 的页面发请求<br/>浏览器自动加上<br/>Origin: http://localhost:5173"] --> B["3001 的服务器处理<br/>返回 200 和数据"]
    B --> C{"响应头里有<br/>Access-Control-Allow-Origin<br/>并且对得上吗"}
    C -->|"没有"| D["浏览器扣下响应<br/>fetch 报 Failed to fetch"]
    C -->|"有"| E["交给页面<br/>正常显示"]
```

**业务场景**：公司的后端要允许前端页面调用，后端开发者就在接口上配置允许哪些来源（Spring Boot、ASP.NET Core 都有现成的配置，第 15B 章练习 2 用 ASP.NET Core 配一次）。开发时用第 11D 章的代理，连这一步都省了。

**反例（什么时候不该用）**：不要在后端把允许的来源写成 `*`（允许任何来源）了事。那等于把上面的保护关掉，任何网页都能读你的接口。应该写明具体的前端地址。

#### 💻 最小可运行代码

两个实测，只为看清原理，看完都改回去。

**① 看 Origin 请求头。** 把 `mock-server/server.ts` 里打印每个请求的那一行改成：

```ts
  console.log(`${new Date().toLocaleTimeString()} ${req.method} ${req.url} Origin=${req.headers.origin}`)
```

重启模拟接口（`Ctrl+C` 再 `npm run mock`），刷新列表页。

**② 让服务器声明允许。** 把 `send` 函数里的 `res.writeHead(...)` 那一行改成：

```ts
  res.writeHead(status, { 'Content-Type': 'application/json; charset=utf-8', 'Access-Control-Allow-Origin': 'http://localhost:5173' })
```

再重启模拟接口，刷新列表页。

#### 🔍 拆解运行结果

| 实验 | 实测 |
| --- | --- |
| ① | 模拟接口终端打印 `GET /api/products Origin=http://localhost:5173`。这个请求头是浏览器自己加的，`useProducts.ts` 里没写 |
| ② | 页面正常显示「共 5 种产品」和表格，控制台不再报 CORS 错误。请求、地址都没变，只是响应里多了一个头，浏览器就放行了 |

实验 ② 证明了问题确实只在「服务器有没有声明允许」。但本教程不这样改：模拟接口以后会有 POST、PUT、DELETE，那些请求还要再配更多的头（11C.1 说的预检）；第 11D 章的开发代理让页面和接口变成同源，一个头都不用加。两个实验都改回原样，重启模拟接口。

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
| --- | --- | --- |
| 控制台 `blocked by CORS policy: No 'Access-Control-Allow-Origin' header`，页面显示 `Failed to fetch`；但地址栏直接打开接口地址是好的 | 页面和接口不同源（端口不同），浏览器拦下了响应 | 开发时用 Vite 开发代理（下一章）；部署时前后端放同一网站，或由后端开启 CORS |
| 以为请求没发出去，去查后端代码 | 跨域报错时请求其实已经到了服务器，模拟接口终端里能看到 `GET /api/products` | 跨域是浏览器的规则，问题不在后端的处理逻辑，而在响应头 |
| 为了省事，后端把允许的来源写成 `*` | 任何网页都能读这个接口，等于关掉了跨域保护 | 写明具体的前端地址（11C.2 节） |
| 用 `127.0.0.1:5173` 打开页面，请求 `localhost:3001`，或者反过来，以为「都是本机」没问题 | 浏览器按字面比较主机名，`localhost` 和 `127.0.0.1` 是不同源 | 统一用一种写法；用开发代理后就不用操心 |

## 🎯 动手练习

**练习 1：在两个页面的控制台里请求同一个接口**

1. 打开 `http://localhost:3001/api/products`，按 `F12` 在「控制台」里执行 `(await (await fetch('http://localhost:3001/api/products')).json()).length`。
2. 回到 `http://localhost:5173/`，在控制台里执行同一句。

验收标准：

- 第 1 步输出 `5`。
- 第 2 步报 `TypeError: Failed to fetch`，并出现 CORS 报错。
- 能说出两次结果不同的原因。

**练习 2：判断是否同源**

不用写代码，判断下面每组地址是否同源：

| 页面 | 接口 |
| --- | --- |
| `http://localhost:5173/products/2` | `http://localhost:5173/api/products/2` |
| `http://localhost:5173/` | `http://localhost:3001/` |
| `http://intranet.example.com/` | `https://intranet.example.com/` |
| `http://intranet.example.com/` | `http://api.example.com/` |

验收标准：

- 四组都判断正确，并说出不同源时是哪一样不同。

卡住了看文末参考答案。

## 📌 一句话总结

协议、主机、端口有一样不同就是跨域，浏览器会扣下响应。

## 下一章

第 11D 章用 Vite 的开发代理让页面和接口「看起来」同源，绕开跨域。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

实测第 1 步输出 `5`，第 2 步报 `TypeError: Failed to fetch`。在 3001 的页面里请求 3001 的接口，页面和接口同源；在 5173 的页面里请求 3001，端口不同，浏览器拦下了响应。同一个接口、同一句代码，结果取决于**发起请求的页面**在哪个源。

### 练习 2

| 页面 | 接口 | 同源吗 | 原因 |
| --- | --- | --- | --- |
| `http://localhost:5173/products/2` | `http://localhost:5173/api/products/2` | 是 | 路径不算 |
| `http://localhost:5173/` | `http://localhost:3001/` | 否 | 端口不同 |
| `http://intranet.example.com/` | `https://intranet.example.com/` | 否 | 协议不同（`http` 和 `https`） |
| `http://intranet.example.com/` | `http://api.example.com/` | 否 | 主机名不同 |
