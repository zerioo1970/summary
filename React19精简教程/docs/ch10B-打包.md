# 第 10B 章 npm run build：打包成浏览器能直接用的文件

## 这一章解决什么问题

开发服务器只适合开发：它边运行边翻译 `.tsx`，没有为正式访问做优化，也不该暴露给别人用。要交给运维部署，得先把项目打包成一组纯静态文件：HTML、JS、CSS。本章执行打包，看清楚打包出来的是什么。

本章讲两个技术点：**`npm run build`**，以及**为什么必须打包**。

## 开始之前

- 上一章你已经会了：用 CSS Modules 写组件专用的样式。
- 起点代码：仓库 `code/ch10A/price-list`（不含练习答案）。在 `D:\react-study\price-list` 执行 `npm run dev`。
- 预计耗时：30 分钟。

## 正文

### 10B.1 npm run build 是什么

**白话定义**：`npm run build` 先用 TypeScript 做一遍完整的类型检查（`tsc -b`），通过后再由 Vite 把所有 `.tsx`、`.css` 翻译、合并、压缩，输出到 `dist` 文件夹。`dist` 里只有浏览器能直接用的 HTML、JS、CSS 和 `public/` 里的文件。第 1D 章用它找过类型错误。

**业务场景**：开发完成后，把 `dist` 交给运维部署到服务器。服务器上不需要装 Node.js，也不需要 `node_modules`。

**反例（什么时候不该用）**：开发调试时不要每次改代码都 `build` 再看结果，那样要等完整打包，也没有热更新。开发时用 `npm run dev`，交付或验证打包结果时才 `build`。

#### 🖼 图解

```mermaid
graph TB
    A["src/*.tsx、*.css<br/>public/*"] --> B["tsc -b 类型检查<br/>有错误就停止"]
    B --> C["vite build<br/>翻译、合并、压缩"]
    C --> D["dist/<br/>index.html + assets/"]
```

### 10B.2 打包和预览

#### 💻 最小可运行代码

先删掉第 7C 章为了看「加载中」加的模拟延迟：打开 `src/hooks/useProducts.ts`，删掉这两行：

```ts
        // 模拟慢网络，便于看到「加载中」。正式代码删掉这一行
        await new Promise((resolve) => setTimeout(resolve, 1000))
```

删完的完整文件：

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
        const response = await fetch('/products.json')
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

然后另开一个终端（开发服务器不用停）：

```powershell
# 在 D:\react-study\price-list 目录执行
npm run build
npm run preview
```

#### 🔍 拆解运行结果

`npm run build` 的输出（实测。文件名中间那一串叫内容哈希，由文件内容算出：内容不变它就不变，内容一变它就变）：

```text
vite v8.3.5 building client environment for production...
transforming...
✓ 106 modules transformed.
rendering chunks...
computing gzip size...
dist/index.html                   0.47 kB │ gzip:  0.32 kB
dist/assets/index-DO0M7wN0.css    0.83 kB │ gzip:  0.42 kB
dist/assets/index-ViYoyZsM.js   262.95 kB │ gzip: 83.59 kB

✓ built in 146ms
```

`dist` 里的文件：

| 文件 | 来源 |
| --- | --- |
| `index.html` | 项目根目录的 `index.html`，`<script>` 已经换成指向打包后的 JS |
| `assets/index-xxxx.js` | 所有 `.tsx`/`.ts` 加上 React、React Router，合成一个文件 |
| `assets/index-xxxx.css` | `index.css` 和所有 `.module.css` 合成一个文件 |
| `products.json`、`favicon.svg` | 从 `public/` 原样复制 |

| 输出 | 含义 |
| --- | --- |
| `106 modules transformed` | 一共处理了 106 个文件（你的代码加上用到的库） |
| `262.95 kB │ gzip: 83.59 kB` | 文件大小，以及服务器开启 gzip 压缩后实际传输的大小 |

文件名里的 `ViYoyZsM` 这类字符串由文件内容算出来（练习 2 验证）。内容变了文件名就变，浏览器不会用到旧缓存，所以服务器可以放心地让 `assets/` 下的文件长期缓存。`index.html` 的名字永远不变，就不能长期缓存，否则用户拿到的是旧的 `index.html`，里面写的还是旧的 JS 文件名（第 10C 章）。

`npm run preview` 用一个本机服务器提供 `dist` 里的文件，输出 `Local: http://localhost:4173/`。打开这个地址，页面和开发时一样，但用的是打包后的文件。确认打包结果没问题再交付。

#### 改坏一处试试

**① 双击打开打包结果。** 在资源管理器里双击 `dist\index.html`。页面是空白的，控制台报 `Access to script at 'file:///assets/index-....js' from origin 'null' has been blocked by CORS policy`。CORS 是浏览器的一条安全规则，第 11C 章讲；现在只要知道用 `file://` 打开不行。和第 1A 章一样，打包后的文件也必须通过 Web 服务器（`http://`）访问，不能直接双击打开。

### 10B.3 为什么必须打包

开发时页面也能在浏览器里跑，为什么不能把 `src` 文件夹直接复制到服务器上？原因有三个，每个都能实测看到。

**白话定义**：打包（bundle）是把「浏览器看不懂、也找不到」的源代码，变成「浏览器拿来就能用」的少量文件。开发服务器每次请求时现场替你做这件事，打包是提前一次做完。

| 原因 | 开发服务器怎么解决 | 打包怎么解决 |
| --- | --- | --- |
| ① 浏览器不认识 `.tsx`：类型标注、JSX 都不是 JavaScript | 浏览器请求 `/src/main.tsx` 时，现场翻译成 JavaScript 再返回 | 提前全部翻译好 |
| ② 浏览器不知道 `import … from 'react'` 里的 `react` 在哪 | 返回代码前，把 `'react'` 改写成 `/node_modules/.vite/deps/react.js?v=…` 这种真实地址 | 把用到的 React 代码直接拼进同一个 JS 文件 |
| ③ 文件太多：每个 `.tsx` 都是一次请求 | 本机访问很快，不在乎 | 合成一个 JS、一个 CSS，再压缩 |

**业务场景**：交给运维的是 `dist`，服务器上只需要一个普通的 Web 服务器（IIS、Nginx 都行），不用装 Node.js。

**反例（什么时候不该用）**：不要为了「省一步」把开发服务器（`npm run dev`）放到正式环境给别人访问。它是为本机开发设计的，每次请求都现场翻译，也没有做安全和性能方面的考虑。

#### 🖼 图解

```mermaid
graph TB
    A["开发时<br/>浏览器请求 /src/main.tsx"] --> B["Vite 现场翻译<br/>并改写 import 地址"]
    B --> C["页面打开共 28 个请求<br/>其中 23 个是脚本"]
    D["打包后<br/>浏览器请求 index.html"] --> E["只引用一个 JS、一个 CSS<br/>页面打开共 4 个请求"]
```

#### 💻 最小可运行代码

不用改代码，分别看开发和打包后的「网络」面板：

1. 打开 `http://localhost:5173/`（`npm run dev`），`F12` 切到「网络（Network）」，按 `F5` 刷新，看请求列表。
2. 打开 `http://localhost:4173/`（`npm run preview`），同样刷新，看请求列表。
3. 在开发时的地址栏打开 `http://localhost:5173/src/main.tsx`，看开发服务器返回的代码。

#### 🔍 拆解运行结果

实测（本章的代码，打开列表页）：

| | 开发时（5173） | 打包后（4173） |
| --- | --- | --- |
| 请求总数 | 28 个 | 4 个 |
| 其中脚本 | 23 个：`/src/main.tsx`、`/src/App.tsx`……每个文件一个，还有 `/node_modules/.vite/deps/react.js?v=…` 等 | 1 个：`/assets/index-ViYoyZsM.js` |

第 3 步看到的是翻译后的 JavaScript，`import` 那几行已经被改写，例如：

```js
import __vite__cjsImport0_react from "/node_modules/.vite/deps/react.js?v=dd978fb4";
```

这就是原因 ②：源代码里写的是 `'react'`，浏览器看到这个名字根本不知道去哪个地址下载，是开发服务器把它换成了真实地址。`?v=` 后面那串每台电脑可能不同。

打包后的 `dist/index.html`（实测）：

```html
<script type="module" crossorigin src="/assets/index-ViYoyZsM.js"></script>
<link rel="stylesheet" crossorigin href="/assets/index-DO0M7wN0.css">
```

原来的 `<script src="/src/main.tsx">` 换成了这一个 JS 文件，页面用到的 CSS 也合成了一个文件。那个 263 kB 的 JS 里，大部分是 React、React DOM、React Router 的代码，你自己写的只占一小部分。

#### 改坏一处试试

**② 不打包，直接用普通 Web 服务器提供源代码。** 实测用一个只会原样返回文件的服务器（Python 自带的 `http.server`）提供项目文件夹，打开首页：页面空白，控制台报

```text
Failed to load module script: Expected a JavaScript-or-Wasm module script but the server responded with a MIME type of "application/octet-stream". Strict MIME type checking is enforced for module scripts per HTML spec.
```

服务器不认识 `.tsx` 这种扩展名，浏览器拒绝把它当脚本执行。再让服务器把 `.tsx` 当 JavaScript 返回，实测报的是 `missing ) after argument list`：`main.tsx` 里 `getElementById('root')!` 的 `!` 是 TypeScript 的写法，浏览器不认识。就算把类型都去掉，下一步也会卡在原因 ②。这个实验只为说明原理，你不用自己做。⚠ 实测环境用的是 Python 服务器，IIS 等服务器返回的报错文字可能不同。

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
| --- | --- | --- |
| 把 `src` 文件夹直接复制到服务器，页面空白 | 浏览器不认识 `.tsx`，也不知道 `'react'` 在哪（10B.3 节） | 部署 `npm run build` 生成的 `dist` |
| 双击 `dist\index.html` 是空白页 | 浏览器不允许 `file://` 页面加载模块脚本 | 用 `npm run preview` 或部署到 Web 服务器后用 `http://` 访问 |
| `npm run build` 报了类型错误，`dist` 里却还有文件，部署后是旧页面 | `tsc -b` 失败后 `vite build` 没执行，`dist` 是上一次的结果（第 1D 章） | 看输出最后一行是不是 `✓ built in ...ms` |
| `npm run preview` 显示的是旧页面 | `preview` 只是提供 `dist` 里现有的文件，改了代码没重新 `build` | 先 `npm run build` 再 `npm run preview` |
| 正式环境里页面一直显示「加载中」的时间比开发时长 1 秒 | 忘了删模拟延迟 | 打包前删掉 `setTimeout` 那两行 |

## 🎯 动手练习

**练习 1：public 里的文件原样进入 dist**

在 `public/` 下新建 `version.txt`，写上三行：「产品价格清单 前端」「版本：1.0.0」「打包日期：2026-10-31」。重新打包。

验收标准：

- `dist` 里出现 `version.txt`，内容和 `public/version.txt` 一样。
- `npm run preview` 后打开 `http://localhost:4173/version.txt` 能看到这三行。

**练习 2：内容变了，文件名就变**

记下当前 `dist/assets` 里 JS 和 CSS 的文件名。把 `PageFooter.tsx` 里的「数据更新日期：」改成「数据更新于：」，重新打包。

验收标准：

- JS 文件名变了，CSS 文件名没变。
- 能说出为什么 CSS 的文件名没变。

卡住了看文末参考答案。

## 📌 一句话总结

npm run build 先查类型再打包到 dist，用 npm run preview 验证。

## 下一章

`dist` 已经有了，第 10C 章把它部署到 Web 服务器，处理刷新子页面 404 和部署到子路径两个问题。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

### 练习 1

思路：`public/` 里的文件不经过翻译，打包时原样复制到 `dist` 根目录，地址也是从网站根目录算起。新建的文件：

```text
产品价格清单 前端
版本：1.0.0
打包日期：2026-10-31
```

实测打包后 `dist` 里的文件：`assets`、`favicon.svg`、`index.html`、`products.json`、`version.txt`。

### 练习 2

实测：改字之前文件名是 `index-ViYoyZsM.js` 和 `index-DO0M7wN0.css`；改字后变成 `index-DRfx_Vbr.js`，CSS 仍是 `index-DO0M7wN0.css`。

文件名里的字符串是根据文件**内容**算出来的。这次只改了 TSX，打包出来的 JS 内容变了，CSS 内容一个字都没变，所以 CSS 文件名不变。用户再次打开页面时，浏览器会下载新的 JS，CSS 直接用缓存。做完把文字改回去。
