#!/usr/bin/env python3
# 给第 3–26 章补原理和示意图（这些章没有模板，直接改 docs）
import pathlib, re
D = pathlib.Path('/projects/sandbox/summary/浏览器WebAPI入门教程/docs')
C = pathlib.Path('/projects/sandbox/summary/浏览器WebAPI入门教程/code')

def doc(n):
    return next(D.glob(f'ch{n:02d}-*.md'))

def code(path, lang):
    return f'```{lang}\n' + (C / path).read_text() + '```'

def edit(n, fn):
    p = doc(n); s = p.read_text(); s2 = fn(s)
    assert s2 != s, f'ch{n} 没有改动'
    p.write_text(s2)

def before(s, anchor, text, nth=1):
    i = -1
    for _ in range(nth):
        i = s.index(anchor, i + 1)
    return s[:i] + text + s[i:]

def after(s, anchor, text, nth=1):
    i = -1
    for _ in range(nth):
        i = s.index(anchor, i + 1)
    j = i + len(anchor)
    return s[:j] + text + s[j:]

WARN = '\n## ⚠'
def warn_anchor(s):
    m = re.search(r'\n## ⚠\S* 踩坑警告', s)
    return m.group(0)

def before_warn(s, text):
    return before(s, warn_anchor(s), text)

def img(name, alt):
    return f'![{alt}](images/{name}.png)\n'

# ---------------- 第 3 章：async 和时间线 ----------------
def ch3(s):
    sec = '''
---

## 3.4 async：下载完就运行，顺序不固定

### 白话定义

`<script src="..." async>` 也是**在后台下载、不暂停建 DOM**，和 defer 的区别是：**下载完就立刻运行**，不等 DOM 建好，也不按书写顺序。

下图把四种写法放在同一条时间线上对比：

''' + img('ch03-02-脚本加载时间线', '四种脚本写法的时间线') + '''
### 🔍 实测：同一个页面打开三次

测试页面在 head 里放一个 `async` 脚本，body 里有 2 万行文字，脚本运行时打印 `document.readyState`（`loading` 表示还在建 DOM，`interactive` 表示 DOM 已经建好）。同一个页面打开三次，实测：

| 第几次 | Console 的顺序 | 脚本运行时的 readyState |
|---|---|---|
| 1 | async 脚本运行 → DOMContentLoaded | `loading`（DOM 还没建完） |
| 2 | DOMContentLoaded → async 脚本运行 | `interactive` |
| 3 | DOMContentLoaded → async 脚本运行 | `interactive` |

**同一个页面，每次的顺序都可能不同**，取决于脚本下载得快还是慢。

| 写法 | 运行时机 | 多个脚本之间的顺序 |
|---|---|---|
| 普通 | 读到就运行，暂停建 DOM | 按书写顺序 |
| defer / module | DOM 建好后 | 按书写顺序 |
| async | 下载完立刻 | 谁先下完谁先运行 |

### 什么时候用 async

只适合**和页面元素、和其他脚本都没有关系**的独立脚本，例如网站访问统计。要操作页面元素、或者依赖别的脚本的，用 module 或 defer。读别人的代码时看到 async，要知道它运行时 DOM 可能还没建好。
'''
    return before_warn(s, sec)
edit(3, ch3)

# ---------------- 第 5 章：改正说法 ----------------
edit(5, lambda s: s.replace(
    '| 产品有几千行，要在页面上逐个改 | 每改一个元素浏览器都要更新页面，很慢 | 改数据，再整块重新生成表格（第 12 章） |',
    '| 产品有几千行，要在页面上逐个改 | 数据只存在页面文字里，每次都要从 textContent 读回来再转换，代码绕、容易错；改的同时如果还读元素尺寸，会让浏览器反复排版（第 10 章 10.4 实测） | 数据放在数组里，改数据后整块重新生成表格（第 12 章） |'))

# ---------------- 第 7 章：两种写法的解析示意图 ----------------
edit(7, lambda s: before(s, '### 改坏一处试试：script 标签不会运行',
    '下图对比两种写法拿到同一段文字以后，浏览器分别做了什么：\n\n' + img('ch07-04-两种写法的解析', 'textContent 和 innerHTML 对同一段文字的处理') + '\n'))

# ---------------- 第 9 章：两份属性示意图 ----------------
edit(9, lambda s: before(s, '### 💻 最小可运行代码',
    '用输入框的 value 举例，两份属性的关系：\n\n' + img('ch09-02-两份属性', 'HTML 属性和 DOM 属性') + '\n', 1))

# ---------------- 第 10 章：改正说法 + 新增 10.4 ----------------
def ch10(s):
    s = s.replace(
        '一次要加几百上千行时，每 append 一次页面就可能更新一次。先把所有行建好，再一次性放进去：',
        '一次要加几百上千行时，建议先把所有行建好，再一次性放进去，代码更清楚，也不会在中途读尺寸时触发反复排版（原理见 10.4）：')
    sec = '''
---

## 10.4 改了 DOM，浏览器什么时候重新排版

### 白话定义

改了 DOM 以后，浏览器要做两件事才能让你看到变化：

1. **排版**（layout，也叫重排）：计算每个元素的位置和大小。
2. **绘制**（paint）：把结果画到屏幕上。

浏览器不会每改一次就做一遍，而是把修改**攒起来**，等当前这段 JS 运行完（第 20 章的事件循环），再统一排版、绘制一次。但有一个例外：代码里**读取元素的尺寸或位置**（`offsetHeight`、`offsetWidth`、`getBoundingClientRect()` 等）时，浏览器必须马上排版，才能给出正确的数字。

### 💻 最小可运行代码

''' + code('ch10/wwwroot/ch10/layout.html', 'html') + '''

### 🔍 拆解运行结果

打开 `http://localhost:5080/ch10/layout.html`，实测 Console：

```text
只 append： 2 毫秒
每次 append 后读高度： 1675 毫秒
```

> 毫秒数和电脑快慢有关，两次实测分别是 2 / 1675 和 10 / 1705 毫秒左右，差距都在几百倍。

''' + img('ch10-02-改DOM与重新排版', '只 append 和每次 append 后读高度的对比') + '''
| 写法 | 排版次数 | 为什么 |
|---|---|---|
| 循环里只 append | 1 次 | 修改攒起来，代码运行完才排版 |
| 每次 append 后读 `offsetHeight` | 2000 次 | 每读一次，浏览器都要先把刚才的修改排好版才能回答 |

### 什么时候要注意

日常操作几十行数据时，两种写法感觉不出差别，不需要刻意优化。要注意的是：**不要在同一个循环里交替「改 DOM」和「读尺寸」**。需要读尺寸时，先把要读的全部读完，再统一修改。
'''
    return before_warn(s, sec)
edit(10, ch10)

# ---------------- 第 12 章：数据驱动示意图 ----------------
edit(12, lambda s: before(s, '| 对比 | 直接改页面 | 改数据 + render |',
    '用一张示意图看清楚两种做法：\n\n' + img('ch12-03-数据驱动渲染', '数据驱动渲染和直接改页面的对比') + '\n'))

# ---------------- 第 15 章：三阶段示意图 ----------------
edit(15, lambda s: after(s, '`addEventListener` 默认登记在**冒泡阶段**。第三个参数写 `{ capture: true }`，就登记在**捕获阶段**，会比所有冒泡阶段的监听更早运行。\n',
    '\n' + img('ch15-02-事件传递三阶段', '事件传递的三个阶段')))

# ---------------- 第 16 章：委托示意图 ----------------
edit(16, lambda s: before(s, '### 💻 最小可运行代码',
    '下图是本节代码的结构：\n\n' + img('ch16-02-事件委托', '事件委托的结构') + '\n', 1))

# ---------------- 第 20 章：新增 20.4 微任务 ----------------
def ch20(s):
    sec = '''
---

## 20.4 任务和微任务

### 白话定义

20.3 说「浏览器有一个任务队列」，其实还有第二个队列：**微任务队列**（microtask queue）。

| 队列 | 放进去的是什么 | 什么时候运行 |
|---|---|---|
| 任务队列（task） | 定时器回调、用户的点击和输入、网络请求完成后的处理 | 事件循环**每轮取一个** |
| 微任务队列（microtask） | Promise 的 `then` / `catch` 回调、`await` 之后的代码（第 21 章） | 当前这段代码一运行完就**全部清空**，然后才轮到下一个任务和页面绘制 |

所以同样是「等一会儿再运行」，Promise 的回调总是比 `setTimeout(…, 0)` 先运行。

### 🖼 图解

''' + img('ch20-02-事件循环', '事件循环：任务队列和微任务队列') + '''
```mermaid
graph TB
  A["运行一个任务<br/>（一段脚本、一次点击）"] --> B["运行完"]
  B --> C["清空微任务队列<br/>then 回调、await 之后的代码"]
  C --> D["需要的话，排版、绘制页面"]
  D --> E["从任务队列取下一个<br/>例如到时间的 setTimeout"]
```

### 💻 最小可运行代码

''' + code('ch20/wwwroot/ch20/order.html', 'html') + '''

`async`、`await`、`Promise.resolve().then(...)` 第 21 章才正式讲，这里先看它们和 setTimeout 的先后。

### 🔍 拆解运行结果

打开 `http://localhost:5080/ch20/order.html`，实测 Console：

```text
1 同步代码开始
2 async 函数里，await 之前
2.5 同步代码结束
3 then 的回调
4 async 函数里，await 之后
5 setTimeout 0
```

| 输出 | 为什么排在这里 |
|---|---|
| 1、2、2.5 | 同步代码，从上往下运行；调用 `demo()` 时，`await` 之前的部分也是同步运行的 |
| 3、4 | 同步代码结束后，立刻清空微任务队列 |
| 5 | 下一个任务，等微任务全部运行完才轮到它 |

### 什么时候要知道这个顺序

日常写代码只要记住一句话：**`await` 之后的代码不是马上运行的，要等当前这段代码运行完**。微任务的细节一般在排查「为什么这两行的输出顺序和我想的不一样」时才用得上。
'''
    return before_warn(s, sec)
edit(20, ch20)

# ---------------- 第 21 章：微任务 + await 示意图 ----------------
def ch21(s):
    s = s.replace(
        '- 第三行代码先于 then 里的函数运行：then 只是登记，800 毫秒后结果出来才运行。',
        '- 第三行代码先于 then 里的函数运行：then 只是登记，800 毫秒后结果出来才运行。即使 Promise 一开始就是成功的，then 的回调也要等当前代码运行完，作为**微任务**才运行（第 20 章 20.4）。')
    s = after(s, '关键点：**`await` 只是让「这个函数」停在这里等，不会让整个页面停住**。',
        '')
    s = before(s, '### 💻 最小可运行代码', img('ch21-02-Promise状态', 'Promise 的三种状态和 await 的过程') + '\n', 2)
    return s
edit(21, ch21)

# ---------------- 第 22 章：防抖时间线 ----------------
edit(22, lambda s: before(s, '---\n\n## 22.2 完整代码',
    '用时间线看「输入 4 个字符只查一次」的过程：\n\n' + img('ch22-02-防抖时间线', '防抖的时间线') + '\n'))

# ---------------- 第 23 章：请求和响应原文示意图 ----------------
edit(23, lambda s: before(s, '### 💻 用命令行看原始请求',
    img('ch23-02-请求和响应', 'HTTP 请求和响应的原文') + '\n'))

# ---------------- 第 24 章：两步示意图 ----------------
edit(24, lambda s: before(s, '`response.json()` 也返回 Promise',
    img('ch24-02-fetch两步', 'fetch 的两次 await') + '\n'))

# ---------------- 第 26 章：UTF-8 编码 ----------------
def ch26(s):
    old = '**编码**（URL 编码，也叫百分号编码）就是把这些字符换成 `%` 加两位十六进制数，例如 `#` → `%23`，「探」→ `%E6%8E%A2`。服务器收到后会自动解码回来。'
    new = old + '''

为什么「探」一个字变成了三组？过程分两步：

1. 先把字符转成 **UTF-8 字节**。英文字母、数字、`#` 这类字符是 1 个字节，常用汉字是 3 个字节。
2. 每个字节写成 `%` 加两位十六进制数。

在 Console 里用 `new TextEncoder().encode('探')` 可以看到字节，实测：

| 字符 | UTF-8 字节（十六进制） | 编码后 |
|---|---|---|
| `探` | `E6 8E A2` | `%E6%8E%A2` |
| `#` | `23` | `%23` |
| 空格 | `20` | `%20`（查询字符串里也可以写成 `+`） |
| `A` | `41` | `A`（字母数字本来就安全，不编码） |

''' + img('ch26-02-网址编码', '探头 A 编码成网址的过程')
    assert old in s
    return s.replace(old, new)
edit(26, ch26)
print('done')
