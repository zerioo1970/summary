# 第 6A 章 受控输入框：输入框的内容由 state 决定

## 这一章解决什么问题

要录入新产品：填编号、名称、分类、单价。第一步是让输入框里的内容「进到」React 里，随时能拿来校验、预览、一键清空。本章做出表单的输入部分，下一章再做「保存」。

录入的产品加进表格要等第 8A 章：表格的数据在 `App` 里，表单在另一个组件里，两者怎么连起来是第 8A 章的内容。

本章只讲一个技术点：**受控输入框**。

## 开始之前

- 上一章你已经会了：`map` + `key` 渲染列表、不可变更新、条件渲染（`&&` 和 `? :`）。
- 起点代码：仓库 `code/ch05C/price-list`（不含练习答案）。在 `D:\react-study\price-list` 执行 `npm run dev`。
- 预计耗时：40 分钟。

## 正文

### 6A.1 把表单放到页面上

用下面的内容整个替换 `src/App.tsx`。和第 5C 章相比只改了两处：import 区最后多了 `ProductForm` 这一行；`<PageFooter />` 上面多了 `<ProductForm />`。第 6 章后面都不再改这个文件。

```tsx
// src/App.tsx
import { useState } from 'react'
import type { Product } from './types.ts'
import { initialProducts } from './data.ts'
import { PageHeader } from './components/PageHeader.tsx'
import { PageFooter } from './components/PageFooter.tsx'
import { ProductForm } from './components/ProductForm.tsx'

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
      <p>共 {products.length} 种产品</p>
      {/* 条件 ? A : B：二选一。列表空了显示提示，否则显示表格 */}
      {products.length === 0 ? (
        <p className="empty">暂无产品</p>
      ) : (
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
                <td>
                  {p.name}
                  {/* 条件 && A：条件成立才显示 A，否则什么都不显示 */}
                  {p.stock === 0 && <span className="out-of-stock">缺货</span>}
                </td>
                <td>{p.price.toLocaleString()}</td>
                {/* 库存少于 5 用红色提醒：三元表达式也可以用在属性上 */}
                <td className={p.stock < 5 ? 'low' : undefined}>{p.stock}</td>
                <td>
                  {/* 要把 p.id 传进去，所以包一层箭头函数，点击时才执行 */}
                  <button type="button" onClick={() => handleRestock(p.id)}>入库 +1</button>{' '}
                  <button type="button" onClick={() => handleDelete(p.id)}>删除</button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
      {/* 第 6 章：表单先独立工作，第 8A 章再把录入的产品加进上面的表格 */}
      <ProductForm />
      <PageFooter />
    </main>
  )
}

export default App
```

`src/index.css` 本章不用改。表单暂时没有专门的样式，四个输入框挤在同一行，窗口窄时自动换行；第 8B 章整理样式时再让它们一行一个。

`ProductForm.tsx` 下面马上新建。在它建好之前，页面空白，终端里显示 `Failed to load url /src/components/ProductForm.tsx ... Does the file exist?`，这是正常的。

### 6A.2 受控输入框是什么

**白话定义**：受控输入框（controlled input）是指输入框显示的内容**来自 state**（`value={code}`），用户每输入一个字，`onChange` 就把新内容写回 state。输入框里是什么，以 state 为准。

**业务场景**：表单的编号、名称、单价都放在 state 里，所以随时可以拿来做校验、显示预览、在保存后一键清空。

**反例（什么时候不该用）**：只在提交那一刻才需要读值、中间不需要校验或联动的简单表单（比如一个「意见反馈」文本框），也可以不受控：只写 `defaultValue`，提交时从表单里读。本教程统一用受控写法，便于做即时校验。

#### 🖼 图解

```mermaid
graph TB
    A["state：code = 'P-0'"] --> B["input value={code}<br/>显示 P-0"]
    B --> C["用户又输入 3<br/>触发 onChange"]
    C --> D["setCode('P-03')"]
    D --> A
```

### 6A.3 写表单

#### 💻 最小可运行代码

新建 `src/components/ProductForm.tsx`：

```tsx
// src/components/ProductForm.tsx
import { useState } from 'react'
import type { ChangeEvent } from 'react'

export function ProductForm() {
  // 每个输入框对应一个 state。输入框里的内容永远是字符串，单价也先按字符串存
  const [code, setCode] = useState('')
  const [name, setName] = useState('')
  const [category, setCategory] = useState('探头')
  const [price, setPrice] = useState('')

  // 单独写成函数时，参数类型要写明：input 元素上的变化事件
  function handlePriceChange(e: ChangeEvent<HTMLInputElement>) {
    setPrice(e.target.value)
  }

  return (
    <form className="product-form">
      <h2>录入新产品</h2>
      {/* value 来自 state，onChange 把用户输入写回 state：输入框完全由 React 控制 */}
      <label>编号 <input value={code} onChange={(e) => setCode(e.target.value)} /></label>
      <label>名称 <input value={name} onChange={(e) => setName(e.target.value)} /></label>
      <label>
        分类{' '}
        <select value={category} onChange={(e) => setCategory(e.target.value)}>
          <option value="探头">探头</option>
          <option value="主机">主机</option>
          <option value="耗材">耗材</option>
        </select>
      </label>
      <label>单价 <input value={price} onChange={handlePriceChange} /></label>
      <p>预览：{code} {name}（{category}）{price} 元</p>
    </form>
  )
}
```

#### 🔍 拆解运行结果

表格下面出现「录入新产品」表单。编号输入 `P-9`、分类选「耗材」、单价输入 `12`，预览那行实时显示「预览：P-9 （耗材）12 元」。

| 代码 | 说明 |
| --- | --- |
| `useState('')` | 输入框的值永远是字符串，所以单价也用 `''` 作初始值，保存时再转成数字 |
| `onChange={(e) => setCode(e.target.value)}` | `e.target` 是触发事件的那个输入框，`.value` 是它现在的内容。直接写在 JSX 里的箭头函数，TypeScript 能从 `onChange` 推断出 `e` 的类型，不用手写 |
| `onChange={handlePriceChange}` | 单价用了另一种写法：把处理函数单独定义出来，这里只写函数名。下一小节细讲 |
| `<label>编号 <input /></label>` | 输入框写在 `label` 里面，点文字也能把光标放进输入框 |
| `<select value={category}>` | 下拉框也一样受控：`value` 决定选中哪项。`value` 和选项上显示的文字有什么区别，6A.4 节讲 |

React 的 `onChange` 在**每输入一个字符**时都触发，这和原生 HTML 里「离开输入框才触发 change」不同。每触发一次就 `setXxx` 一次，`ProductForm` 整个函数重新执行一次（第 4C.4 节的情况 ②）。state 在 `ProductForm` 里，所以它的父组件 `App` 和表格不会跟着渲染。React 只改页面上真正变了的地方，输入框本身没有被换掉，所以光标不会跳，也不会卡。

单价为什么不用 `<input type="number">`：那样浏览器只让输入数字，但 `e.target.value` 拿到的**仍然是字符串**（实测是 `'12'`），转换和校验一步都省不了。本教程统一用普通输入框，第 6C 章再做数字校验。

#### 单价为什么单独写成函数

编号、名称、分类用的是行内写法，单价用的是单独函数。两种写法运行效果完全一样，都是把 `e.target.value` 写进 state。这里让单价换一种写法，是为了把两种写法放在一起对比。

| 对比 | 行内写法 | 单独函数 |
| --- | --- | --- |
| 写法 | `onChange={(e) => setCode(e.target.value)}` | 先定义 `function handlePriceChange(e: ChangeEvent<HTMLInputElement>) { ... }`，再写 `onChange={handlePriceChange}` |
| `e` 的类型 | 不用写。函数直接写在 `onChange` 里，TypeScript 知道 `onChange` 会传什么进来 | **必须手写**。函数定义在 JSX 外面，TypeScript 不知道它以后会交给谁，不写就报 `TS7006`（见下面实验 ④） |
| 适合 | 处理只有一行 `setXxx(...)` | 处理有好几行（比如先去掉空格再存），或者好几个地方共用同一个处理 |

类型的写法和第 4B 章的 `MouseEvent<HTMLButtonElement>` 一样：事件类型从 `react` 导入（`import type { ChangeEvent } from 'react'`），尖括号里写发生事件的元素。

| 元素 | 参数类型 |
| --- | --- |
| `<input>` | `ChangeEvent<HTMLInputElement>` |
| `<select>` | `ChangeEvent<HTMLSelectElement>` |
| `<textarea>` | `ChangeEvent<HTMLTextAreaElement>` |

#### 改坏一处试试

**① 只写 `value`，不写 `onChange`。** 把编号输入框改成 `<input value={code} />`，再往里输入 `ABC`。实测输入框**一直是空的**，打不进字。控制台报：

```text
You provided a `value` prop to a form field without an `onChange` handler. This will render a read-only field. If the field should be mutable use `defaultValue`. Otherwise, set either `onChange` or `readOnly`.
```

每次按键后 React 都按 `value={code}` 把输入框恢复成 state 里的值，而 state 从没被改过。

**② 把数字存进字符串 state。** 把 `handlePriceChange` 里改成 `setPrice(Number(e.target.value))`，`npx tsc -b` 报：

```text
src/components/ProductForm.tsx(14,14): error TS2345: Argument of type 'number' is not assignable to parameter of type 'SetStateAction<string>'.
```

**③ 事件类型用错元素。** 把下拉框改成 `onChange={handlePriceChange}`，报：

```text
src/components/ProductForm.tsx(25,34): error TS2322: Type '(e: ChangeEvent<HTMLInputElement, Element>) => void' is not assignable to type 'ChangeEventHandler<HTMLSelectElement, HTMLSelectElement>'.
  ...
      Type 'HTMLSelectElement' is missing the following properties from type 'HTMLInputElement': accept, align, alt, capture, and 38 more.
```

**④ 单独函数不写参数类型。** 把 `handlePriceChange(e: ChangeEvent<HTMLInputElement>)` 改成 `handlePriceChange(e)`，`npx tsc -b` 报：

```text
src/components/ProductForm.tsx(3,15): error TS6196: 'ChangeEvent' is declared but never used.
src/components/ProductForm.tsx(13,30): error TS7006: Parameter 'e' implicitly has an 'any' type.
```

第二行是关键：没写类型，TypeScript 只能把 `e` 当成 `any`，严格模式不允许。第一行是顺带的：导入的 `ChangeEvent` 没人用了。

每次实验后改回。

### 6A.4 其他表单控件：下拉框、复选框、多行文本框

业务表单里除了输入框，最常见的还有下拉框、复选框（「是否启用」）和多行文本框（「备注」）。它们都按受控的方式写，但各有一个和输入框不一样的地方：

| 控件 | 受控时写什么 | 读用户的输入 | state 的类型 | 和输入框不一样的地方 |
| --- | --- | --- | --- | --- |
| 下拉框 `<select>` | `value={state}` | `e.target.value` | 字符串 | 拿到的是选中项的 `value`，不是显示的文字 |
| 复选框 `<input type="checkbox">` | `checked={state}` | `e.target.checked` | `true` / `false` | 用 `checked`，不用 `value` |
| 多行文本框 `<textarea>` | `value={state}` | `e.target.value` | 字符串 | 没有不同，写法和输入框一样 |

**下拉框的 value 和显示文字**：`<option value="consumable">耗材</option>` 里，`耗材` 是给人看的；`consumable` 是这一项的值，选中后存进 state、以后交给后端。上面 6A.3 的表单里两者写得一样（`<option value="耗材">耗材</option>`），看不出区别；实际项目里后端常常要的是编码，这时两者就不同了。还有三条规则：

- **state 决定选中哪一项**：state 等于哪个 `option` 的 `value`，下拉框就显示哪一项。state 的初始值就是默认选中项。
- **`value=""` 常用来表示「请选择」或「全部」**：初始值给 `''`，一开始就显示这一项。第 16A 章的「全部」就是这样写的。
- **选项可以用 `map` 生成**：和生成表格行一样，每个 `option` 要写 `key`。

#### 💻 最小可运行代码

新建 `src/components/ControlsDemo.tsx`，这是一个临时演示组件，本章收尾时删掉：

```tsx
// src/components/ControlsDemo.tsx（6A.4 版本：临时演示其他表单控件，本章收尾时删掉）
import { useState } from 'react'

// 下拉框的选项：value 是存进 state、交给后端的值，label 是给人看的文字
const CATEGORIES = [
  { value: 'probe', label: '探头' },
  { value: 'host', label: '主机' },
  { value: 'consumable', label: '耗材' },
]

export function ControlsDemo() {
  // 下拉框：state 存的是选中那一项的 value。'' 对应下面的「请选择」
  const [categoryValue, setCategoryValue] = useState('')
  // 复选框：state 是 true / false，不是字符串
  const [enabled, setEnabled] = useState(true)
  // 多行文本框：和单行输入框一样，值是字符串
  const [remark, setRemark] = useState('')

  return (
    <section>
      <h2>其他表单控件（临时演示）</h2>
      <label>
        分类{' '}
        <select value={categoryValue} onChange={(e) => setCategoryValue(e.target.value)}>
          <option value="">请选择</option>
          {/* 用 map 生成选项，和生成表格行一样要写 key */}
          {CATEGORIES.map((c) => (
            <option key={c.value} value={c.value}>
              {c.label}
            </option>
          ))}
        </select>
      </label>
      <label>
        {/* 复选框受控用 checked，读用户的选择用 e.target.checked */}
        <input type="checkbox" checked={enabled} onChange={(e) => setEnabled(e.target.checked)} /> 启用
      </label>
      <label>
        备注 <textarea value={remark} onChange={(e) => setRemark(e.target.value)} />
      </label>
      <p>
        state：categoryValue = '{categoryValue}'，enabled = {String(enabled)}，remark = '{remark}'
      </p>
    </section>
  )
}
```

用下面的内容整个替换 `src/App.tsx`，在表单下面放上它：

```tsx
// src/App.tsx（6A.4 版本：表单下面临时放一个 ControlsDemo）
import { useState } from 'react'
import type { Product } from './types.ts'
import { initialProducts } from './data.ts'
import { PageHeader } from './components/PageHeader.tsx'
import { PageFooter } from './components/PageFooter.tsx'
import { ProductForm } from './components/ProductForm.tsx'
import { ControlsDemo } from './components/ControlsDemo.tsx'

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
      <p>共 {products.length} 种产品</p>
      {/* 条件 ? A : B：二选一。列表空了显示提示，否则显示表格 */}
      {products.length === 0 ? (
        <p className="empty">暂无产品</p>
      ) : (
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
                <td>
                  {p.name}
                  {/* 条件 && A：条件成立才显示 A，否则什么都不显示 */}
                  {p.stock === 0 && <span className="out-of-stock">缺货</span>}
                </td>
                <td>{p.price.toLocaleString()}</td>
                {/* 库存少于 5 用红色提醒：三元表达式也可以用在属性上 */}
                <td className={p.stock < 5 ? 'low' : undefined}>{p.stock}</td>
                <td>
                  {/* 要把 p.id 传进去，所以包一层箭头函数，点击时才执行 */}
                  <button type="button" onClick={() => handleRestock(p.id)}>入库 +1</button>{' '}
                  <button type="button" onClick={() => handleDelete(p.id)}>删除</button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
      {/* 第 6 章：表单先独立工作，第 8A 章再把录入的产品加进上面的表格 */}
      <ProductForm />
      <ControlsDemo />
      <PageFooter />
    </main>
  )
}

export default App
```

#### 🔍 拆解运行结果

表单下面出现「其他表单控件（临时演示）」。实测：

| 操作 | 最后一行显示 |
| --- | --- |
| 刚打开 | `state：categoryValue = ''，enabled = true，remark = ''`，下拉框显示「请选择」，复选框是勾上的 |
| 下拉框选「耗材」、去掉「启用」的勾、备注填「先联系张医生」 | `state：categoryValue = 'consumable'，enabled = false，remark = '先联系张医生'` |

下拉框上看到的是「耗材」，state 里是 `consumable`。

#### 改坏一处试试

**⑤ 复选框读成了 value。** 把 `setEnabled(e.target.checked)` 改成 `setEnabled(e.target.value)`，`npx tsc -b` 报：

```text
src/components/ControlsDemo.tsx(36,78): error TS2345: Argument of type 'string' is not assignable to parameter of type 'SetStateAction<boolean>'.
```

复选框的 `value` 是一个固定的字符串，和勾没勾上无关，勾选状态在 `checked` 里。TypeScript 看到要把字符串存进 `boolean` 的 state，直接拦住了。

**⑥ 复选框只写 checked 不写 onChange。** 删掉复选框的 `onChange={...}`，点它。实测勾去不掉，控制台报：

```text
You provided a `checked` prop to a form field without an `onChange` handler. This will render a read-only field. If the field should be mutable use `defaultChecked`. Otherwise, set either `onChange` or `readOnly`.
```

和 6A.3 改坏 ① 的输入框是同一个问题。

**⑦ state 不等于任何一个选项。** 把 `useState('')` 改成 `useState('xyz')`。实测下拉框显示「请选择」，最后一行却显示 `categoryValue = 'xyz'`。没有哪个 `option` 的 `value` 是 `'xyz'`，浏览器只好显示第一项，但 state 并没有变成 `''`。如果这时直接保存，交给后端的是 `'xyz'`。初始值一定要是某个选项的 `value`。

每次实验后改回。

#### 本章收尾

删掉 `src/components/ControlsDemo.tsx`，把 `src/App.tsx` 换回 6A.1 的版本（仓库 `code/ch06A/price-list/src/App.tsx`）。第 6B 章从那里接着写。

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
| --- | --- | --- |
| 输入框打不进字，控制台 `You provided a value prop to a form field without an onChange handler` | 写了 `value` 没写 `onChange` | 补上 `onChange={(e) => setXxx(e.target.value)}`；只想给初始值就用 `defaultValue` |
| 写成 `onChange={setCode}`，报 `TS2322: Type 'Dispatch<SetStateAction<string>>' is not assignable to type 'ChangeEventHandler<HTMLInputElement, HTMLInputElement>'.` | `onChange` 传进来的是事件对象，不是字符串。直接交给 `setCode` 会把整个事件对象存进 state | 包一层：`onChange={(e) => setCode(e.target.value)}` |
| 下拉框显示的是「耗材」，保存到后端的却是 `consumable` 之类的编码 | 下拉框的值是选中项的 `value`，不是显示的文字（6A.4 节） | 正常现象，按后端要的值写 `value`，给人看的写在标签中间 |
| 复选框怎么点都勾不上或去不掉 | 只写了 `checked` 没写 `onChange`，或者用了 `e.target.value` | 写 `checked={state}` 和 `onChange={(e) => setXxx(e.target.checked)}` |
| 写成 `useState<string>()` 不给初始值，第一次输入时控制台报 `A component is changing an uncontrolled input to be controlled.` | 初始值是 `undefined`，React 认为这个输入框一开始是「不受控」的，输入后又变成受控 | 输入框的 state 一律给初始值 `''` |

## 🎯 动手练习

**练习 1：加「库存」输入框**

在单价下面加「库存」输入框，同样受控。预览那行末尾显示「，库存 x」。

验收标准：

- 库存输入 `5`，预览末尾实时显示「，库存 5」。

**练习 2：清空按钮**

在表单最后加一个「清空」按钮，点一下五个输入项都回到初始状态（分类回到「探头」）。

验收标准：

- 填了编号和库存后点「清空」，输入框全变空，预览变成「预览： （探头） 元，库存」。
- 点完地址栏仍是 `http://localhost:5173/`，页面没有刷新。

提示：表单里的按钮如果不写 `type`，默认是提交按钮。试试不写 `type` 会发生什么。

卡住了看文末参考答案。

## 📌 一句话总结

value 来自 state，onChange 写回 state，输入框就受 React 控制。

## 下一章

现在填完了没法保存。第 6B 章处理表单提交：点「保存」或按回车，组装出一个新产品。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

两个练习都改 `ProductForm.tsx`，下面是都做完后的版本。

### 练习 1

思路：和单价一样，加一个字符串 state，`value` 和 `onChange` 成对写。

### 练习 2

思路：受控输入框显示的是 state，所以清空就是把每个 state 设回初始值。按钮一定写 `type="button"`。实测不写 `type` 时，点「清空」后页面整个刷新，地址栏变成 `http://localhost:5173/?`：按钮默认是 `submit`，触发了浏览器默认的表单提交（下一章细讲）。

```tsx
// src/components/ProductForm.tsx
// 两个练习都做完后的版本
import { useState } from 'react'
import type { ChangeEvent } from 'react'

export function ProductForm() {
  // 每个输入框对应一个 state。输入框里的内容永远是字符串，单价也先按字符串存
  const [code, setCode] = useState('')
  const [name, setName] = useState('')
  const [category, setCategory] = useState('探头')
  const [price, setPrice] = useState('')
  // 练习 1：库存也是输入框，同样按字符串存
  const [stock, setStock] = useState('')

  // 单独写成函数时，参数类型要写明：input 元素上的变化事件
  function handlePriceChange(e: ChangeEvent<HTMLInputElement>) {
    setPrice(e.target.value)
  }

  // 练习 2：清空就是把 state 设回初始值，输入框跟着变
  function handleClear() {
    setCode('')
    setName('')
    setCategory('探头')
    setPrice('')
    setStock('')
  }

  return (
    <form className="product-form">
      <h2>录入新产品</h2>
      {/* value 来自 state，onChange 把用户输入写回 state：输入框完全由 React 控制 */}
      <label>编号 <input value={code} onChange={(e) => setCode(e.target.value)} /></label>
      <label>名称 <input value={name} onChange={(e) => setName(e.target.value)} /></label>
      <label>
        分类{' '}
        <select value={category} onChange={(e) => setCategory(e.target.value)}>
          <option value="探头">探头</option>
          <option value="主机">主机</option>
          <option value="耗材">耗材</option>
        </select>
      </label>
      <label>单价 <input value={price} onChange={handlePriceChange} /></label>
      <label>库存 <input value={stock} onChange={(e) => setStock(e.target.value)} /></label>
      <p>预览：{code} {name}（{category}）{price} 元，库存 {stock}</p>
      {/* 练习 2：表单里的普通按钮一定要写 type="button"，否则默认是提交按钮 */}
      <button type="button" onClick={handleClear}>清空</button>
    </form>
  )
}
```
