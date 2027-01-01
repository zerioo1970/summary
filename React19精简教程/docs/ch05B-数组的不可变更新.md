# 第 5B 章 数组的不可变更新：删除一行、修改一行

## 这一章解决什么问题

表格要能点「删除」去掉一行、点「入库 +1」让某一行库存加 1。产品数组要放进 state，修改时有一条规矩：**不改原来的数组，而是生成一个新数组**。不守这条规矩，会出现「点了删除页面不变、点别的按钮后才突然变」这种很难查的 bug。

本章讲两个技术点：**不可变更新**，以及它背后的**引用**（为什么说「同一个数组」）。

## 开始之前

- 上一章你已经会了：用 `map` 生成表格行、`key` 写在最外层元素上、用 `filter` 挑出一部分元素。
- 起点代码：仓库 `code/ch05A/price-list`（不含练习答案）。在 `D:\react-study\price-list` 执行 `npm run dev`。
- 预计耗时：40 分钟。

## 正文

### 5B.1 不可变更新是什么

**白话定义**：不可变更新（immutable update）指修改 state 里的数组或对象时，**不改原来那份，而是生成一份新的**交给 `setXxx`。React 通过比较「新旧是不是同一个数组」来判断有没有变化。

**业务场景**：点「删除」去掉一行，点「入库 +1」让某一行库存加 1。两种操作都要生成新数组。

**反例（什么时候不该用）**：不在 state 里的普通局部数组（比如在函数里临时拼一个数组用来计算合计），想怎么改就怎么改，`push`、`splice` 都可以。规则只针对 state，以及从 props 传进来的数据。

#### 🖼 图解

```mermaid
graph TB
    A["旧数组 products<br/>5 行"] --> B["products.filter(...)<br/>生成新数组，4 行"]
    B --> C["setProducts(新数组)"]
    C --> D["React：新旧不是同一个数组<br/>重新渲染"]
```

| 操作 | 会改原数组，**不要用在 state 上** | 返回新数组，**用这个** |
| --- | --- | --- |
| 删除 | `splice` | `filter` |
| 修改某一项 | `arr[i].stock = 1` | `map` + `{ ...p, stock: 1 }` |
| 添加 | `push` | `[...arr, 新项]`（第 6B 章练习 2、第 8A 章用） |
| 排序 | `sort`（原地排序） | `[...arr].sort(...)`（先复制再排） |

`{ ...p, stock: 1 }` 是对象展开（spread）：把 `p` 的所有字段复制到一个新对象里，再用 `stock: 1` 覆盖其中一个。`[...arr]` 是数组展开，复制出一个新数组。

### 5B.2 删除和入库

#### 💻 最小可运行代码

用下面的内容整个替换 `src/App.tsx`：

```tsx
// src/App.tsx
import { useState } from 'react'
import type { Product } from './types.ts'
import { initialProducts } from './data.ts'
import { PageHeader } from './components/PageHeader.tsx'
import { PageFooter } from './components/PageFooter.tsx'

function App() {
  // 尖括号里写明 state 的类型：Product 数组
  const [products, setProducts] = useState<Product[]>(initialProducts)

  function handleDelete(id: number) {
    // filter 返回一个新数组，原数组不动
    setProducts(products.filter((p) => p.id !== id))
  }

  function handleRestock(id: number) {
    // map 返回新数组；要改的那一行用 { ...p, stock: 新值 } 生成新对象，其余行原样保留
    setProducts(products.map((p) => (p.id === id ? { ...p, stock: p.stock + 1 } : p)))
  }

  return (
    <main>
      <PageHeader />
      <table className="product-table">
        <thead>
          <tr>
            <th>编号</th>
            <th>名称</th>
            <th>单价（元）</th>
            <th>库存</th>
            <th>操作</th>
          </tr>
        </thead>
        <tbody>
          {products.map((p) => (
            <tr key={p.id}>
              <td>{p.code}</td>
              <td>{p.name}</td>
              <td>{p.price.toLocaleString()}</td>
              <td>{p.stock}</td>
              <td>
                {/* 要把 p.id 传进去，所以包一层箭头函数，点击时才执行 */}
                <button type="button" onClick={() => handleRestock(p.id)}>入库 +1</button>{' '}
                <button type="button" onClick={() => handleDelete(p.id)}>删除</button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
      <PageFooter />
    </main>
  )
}

export default App
```

#### 🔍 拆解运行结果

在「探头保护套」那行点「入库 +1」，库存从 0 变成 1。点「耦合剂 250ml」那行的「删除」，这一行消失，表格剩 4 行。

| 代码 | 说明 |
| --- | --- |
| `useState<Product[]>(initialProducts)` | 尖括号是泛型参数，明确 state 的类型。初始值是空数组 `[]` 时必须写，否则 TypeScript 推断不出元素类型（见踩坑警告） |
| `onClick={() => handleDelete(p.id)}` | 第 4B 章说过不能写 `onClick={handleDelete(p.id)}`。要传参数时包一层箭头函数，点击时才执行 |
| `p.id === id ? {...} : p` | 三元表达式：是要改的那行就生成新对象，不是就原样返回 |
| `setProducts(products.filter(...))` 没用更新函数 | 每次点击只改一次，直接用这次渲染的 `products` 没问题（第 4C 章的规则是「同一次操作改多次」才要用更新函数）。第 12B 章会看到：要等服务器返回后再改时，必须改用更新函数 |

用具体数据走一遍。原数组 `products` 有 5 个产品，id 依次是 1、2、3、4、5：

| 操作 | 执行的代码 | 得到的新数组 | 原数组 |
| --- | --- | --- | --- |
| 删除耦合剂（id 4） | `products.filter((p) => p.id !== 4)` | 4 个产品：id 1、2、3、5。`filter` 对每个产品问一次「`p.id !== 4` 吗？」，回答 `true` 的留下 | 不变，仍是 5 个 |
| 探头保护套（id 5）入库 | `products.map((p) => (p.id === 5 ? { ...p, stock: p.stock + 1 } : p))` | 5 个产品，前 4 个就是原来那 4 个对象；第 5 个是新对象 `{ id: 5, ..., stock: 1 }` | 不变，第 5 个的 `stock` 仍是 0 |

所以「不可变」不是说数据不能变，而是**每次变化都产生一份新的**，旧的那份保持原样。React 拿新旧两份一比，发现不是同一个数组，就知道要重新渲染。

### 5B.3 违反规矩会怎样

#### 改坏一处试试

**① 用 `splice` 删除。** 把 `handleDelete` 里的那一行换成：

```tsx
    const index = products.findIndex((p) => p.id === id)
    products.splice(index, 1)
    setProducts(products)
```

`findIndex` 返回第一个满足条件的元素的下标（位置，从 0 开始），找不到返回 `-1`；`splice(index, 1)` 从这个位置删掉 1 个元素，直接改原数组。

点「耦合剂 250ml」的「删除」，实测**表格没有变化**，还是 5 行。原数组确实被改了，但交给 `setProducts` 的还是同一个数组，React 认为没变，不重新渲染。

再点第一行的「入库 +1」，表格突然变成 4 行，耦合剂不见了。`handleRestock` 用 `map` 生成了新数组，触发重新渲染，前面那次被「偷偷」做掉的删除这才显示出来。页面显示和数据不一致，这类 bug 很难查。改回 `filter`。

**② 用数组下标当 key。** 上一章说 key 要用唯一 id，现在有了删除，可以亲眼看到原因。为了看出区别，在每行最前面临时加一个备注输入框 `<td><input placeholder="备注" /></td>`，然后：

- 用 `key={p.id}`：在第一行备注里输入「预留给张医生」，删除第一行。现在排第一的线阵探头那行备注是**空的**，正确。
- 改成 `products.map((p, index) => (` 和 `key={index}`，再做一次：删除第一行后，「预留给张医生」**出现在了线阵探头那一行**。

`map` 的箭头函数可以有第二个参数 `index`，是元素在数组里的位置（从 0 开始）。用下标当 key 时，删掉第 0 行后，原来的第 1 行变成新的第 0 行，React 认为「key 为 0 的那一行还在，只是内容变了」，于是保留了这一行里的输入框，只换了文字。实验完删掉备注列，key 改回 `p.id`。

什么时候可以用下标当 key：列表只用来显示，不会增删、不会排序，而且每一行里没有输入框、也没有自己的 state。只要列表会变，就用 id。

### 5B.4 「同一个数组」是什么意思：引用

前面一直说 React 比较「新旧是不是同一个数组」。这一节把「同一个」讲清楚，顺带讲对象怎么改。

**白话定义**：数组和对象放进变量时，变量里存的不是数组本身，而是「这个数组在内存里的位置」，叫**引用**（reference）。把一个变量赋给另一个变量，复制的只是这个位置，两个变量指向的还是同一个数组。`===` 比较两个数组时，比的也是位置：同一个位置才相等，内容一模一样但位置不同，也不相等。数字、字符串、`true`/`false` 没有这个问题，比的就是值本身（第 4D 章）。

**业务场景**：`setProducts(新数组)` 时，React 只用 `===` 比一下新旧数组，不会逐行逐字段去比内容。所以「生成新数组」等于告诉 React「变了」；把改过内容的同一个数组交回去，React 一比位置相同，就认为没变。5B.3 的改坏 ① 就是这样。

**反例（什么时候不该用）**：不要为了「保险」每次都把 state 里的所有对象都复制一遍。没改的行原样放进新数组就行（5B.2 的 `map` 里 `: p` 就是原样保留），只有要改的那一项才生成新对象。

#### 🖼 图解

```mermaid
graph TB
    A["const a = [1, 2, 3]<br/>a 指向数组①"] --> B["const b = a<br/>b 也指向数组①"]
    B --> C["b.push(4)<br/>数组①变成 1,2,3,4<br/>a 看到的也变了"]
    D["const c = [...a]<br/>复制出数组②"] --> E["c === a 是 false<br/>位置不同"]
```

#### 💻 最小可运行代码

在页面上按 `F12` 打开「控制台」，一行一行输入，每行回车：

```js
const a = [1, 2, 3]
const b = a
b.push(4)
a
a === b
const c = [...a]
c === a
```

#### 🔍 拆解运行结果

| 输入 | 实测结果 | 说明 |
| --- | --- | --- |
| `a` | `[1, 2, 3, 4]` | 明明改的是 `b`，`a` 也变了：两个变量指向同一个数组 |
| `a === b` | `true` | 同一个位置 |
| `c === a` | `false` | `[...a]` 复制出了一个新数组，内容一样，位置不同 |

#### 改坏一处试试：只复制了外面一层

`[...products]` 复制的只是**外面那个数组**，里面的每个产品对象还是原来那几个（这叫浅复制）。所以下面这种写法看起来生成了新数组，其实还是改了旧数据。把 `handleRestock` 里的那一行换成：

```tsx
    const next = [...products]
    const i = next.findIndex((p) => p.id === id)
    next[i].stock = next[i].stock + 1
    console.log('新数组里的库存：', next[i].stock, '旧数组里的库存：', products[i].stock)
    setProducts(next)
```

点「探头保护套」的「入库 +1」。实测：库存从 0 变成 1，页面看起来正常；但控制台打印：

```text
新数组里的库存： 1 旧数组里的库存： 1
```

旧数组里的那个对象也被改了。`next` 是新数组，所以 React 会重新渲染；但 `next[i]` 和 `products[i]` 是同一个对象，改它就是改旧数据。第 4C 章说过每次渲染的 state 是一张快照，这样写等于把旧快照也涂改了，以后做「撤销」、比较修改前后的值，都会拿到错的数据。改回 5B.2 的 `map` + `{ ...p, stock: p.stock + 1 }`：它给要改的那一项生成了新对象，旧对象没动。

#### 对象怎么改

规则和数组一样：生成新的，不改旧的。用对象展开：

| 情况 | 写法 |
| --- | --- |
| 改一个字段 | `{ ...product, stock: 10 }` |
| 改几个字段 | `{ ...product, stock: 10, price: 9800 }` |
| 对象里还有对象（比如产品里的供应商） | 每一层都要展开：`{ ...product, supplier: { ...product.supplier, phone: '222' } }` |

最后一行为什么要写两层：`{ ...product }` 只复制了外层，里面的 `supplier` 还是原来那个对象，直接改 `product.supplier.phone` 就又回到了上面的浅复制问题。实测在控制台里按第三行的写法生成新对象后，原对象的电话仍是 `'111'`，新对象是 `'222'`，两个 `supplier` 也不是同一个对象。

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
| --- | --- | --- |
| 点了删除，页面不变；点别的按钮后才突然变 | 用 `splice` / `push` / `sort` / 直接赋值改了 state 里的数组，再把同一个数组交给 `setXxx` | 用 `filter` / `map` / `[...arr, x]` / `[...arr].sort()` 生成新数组 |
| 删除一行后，输入框里的内容「跑」到了下一行 | 用数组下标 `index` 当 key | 用数据自带的唯一 id 当 key |
| 写了 `const next = [...products]` 再改 `next[i].stock`，页面正常，但旧数据也被改了 | `[...arr]` 只复制外层数组，里面的对象还是原来那些（浅复制） | 要改的那一项生成新对象：`map` + `{ ...p, stock: 新值 }`；对象里有对象时每层都展开 |
| 写 `useState([])`，后面报一串 `TS2339: Property 'id' does not exist on type 'never'.` | 空数组推断不出元素类型，TypeScript 把它当成「永远不会有元素」的 `never[]` | 写明泛型：`useState<Product[]>([])` |
| 写 `products.map((p) => { ...p, stock: 0 })`，报一串 `TS1128: Declaration or statement expected.` | 箭头函数后面的 `{` 被当成了函数体，不是对象 | 对象外面再包一层圆括号：`(p) => ({ ...p, stock: 0 })` |

## 🎯 动手练习

**练习 1：出库按钮**

在「入库 +1」后面加「出库 −1」按钮，库存减 1；库存为 0 时按钮禁用。

验收标准：

- 「探头保护套」（库存 0）的「出库 −1」是灰色的。
- 「便携彩超主机」点两次「出库 −1」，库存变成 0，按钮变灰。

**练习 2：全部入库**

在表格上方加一个「全部入库 +10」按钮，点一次每个产品的库存都加 10。

验收标准：

- 点一次后，凸阵探头库存 16、耦合剂 130、探头保护套 10。
- 「探头保护套」的「出库 −1」随之变成可以点。

卡住了看文末参考答案。

## 📌 一句话总结

变量里存的是引用；改 state 要生成新数组、新对象，删用 filter，改用 map 加展开。

## 下一章

缺货的产品要标红、产品删光了要显示「暂无产品」。第 5C 章用条件渲染按条件决定显示什么。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

两个练习都改 `App.tsx`，下面是都做完后的版本。

### 练习 1

思路：出库和入库一样用 `map` 生成新数组，只是减 1。禁用条件 `p.stock === 0` 每行各算各的。

### 练习 2

思路：每一行都要改，所以 `map` 里不用判断 id，直接对每个 `p` 生成新对象。注意 `({ ...p, ... })` 外面的圆括号，原因见踩坑警告第 4 条。

```tsx
// src/App.tsx
// 两个练习都做完后的版本
import { useState } from 'react'
import type { Product } from './types.ts'
import { initialProducts } from './data.ts'
import { PageHeader } from './components/PageHeader.tsx'
import { PageFooter } from './components/PageFooter.tsx'

function App() {
  // 尖括号里写明 state 的类型：Product 数组
  const [products, setProducts] = useState<Product[]>(initialProducts)

  function handleDelete(id: number) {
    // filter 返回一个新数组，原数组不动
    setProducts(products.filter((p) => p.id !== id))
  }

  function handleRestock(id: number) {
    // map 返回新数组；要改的那一行用 { ...p, stock: 新值 } 生成新对象，其余行原样保留
    setProducts(products.map((p) => (p.id === id ? { ...p, stock: p.stock + 1 } : p)))
  }

  // 练习 1：出库和入库写法相同，只是减 1
  function handleShip(id: number) {
    setProducts(products.map((p) => (p.id === id ? { ...p, stock: p.stock - 1 } : p)))
  }

  // 练习 2：每一行都生成新对象，所以 map 里不用判断 id
  function handleRestockAll() {
    setProducts(products.map((p) => ({ ...p, stock: p.stock + 10 })))
  }

  return (
    <main>
      <PageHeader />
      <p>
        <button type="button" onClick={handleRestockAll}>全部入库 +10</button>
      </p>
      <table className="product-table">
        <thead>
          <tr>
            <th>编号</th>
            <th>名称</th>
            <th>单价（元）</th>
            <th>库存</th>
            <th>操作</th>
          </tr>
        </thead>
        <tbody>
          {products.map((p) => (
            <tr key={p.id}>
              <td>{p.code}</td>
              <td>{p.name}</td>
              <td>{p.price.toLocaleString()}</td>
              <td>{p.stock}</td>
              <td>
                {/* 要把 p.id 传进去，所以包一层箭头函数，点击时才执行 */}
                <button type="button" onClick={() => handleRestock(p.id)}>入库 +1</button>{' '}
                {/* 库存为 0 时不能再出库 */}
                <button type="button" onClick={() => handleShip(p.id)} disabled={p.stock === 0}>
                  出库 −1
                </button>{' '}
                <button type="button" onClick={() => handleDelete(p.id)}>删除</button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
      <PageFooter />
    </main>
  )
}

export default App
```
