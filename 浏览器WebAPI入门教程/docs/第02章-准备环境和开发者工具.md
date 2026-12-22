# 第 2 章 准备环境和开发者工具

## 这一章解决什么问题

第 1 章用记事本写页面、双击打开，改一次要来回切换好几个窗口；而且双击打开的页面地址是 `file:///D:/...`，第 3 章的模块脚本、第 24 章的 fetch 在这种地址下都不能用。这一章用 Visual Studio 2026 建一个 .NET 10 网站专门放练习页面，并把开发者工具里最常用的两个面板 Console 和 Elements 用熟。后面所有章节都在这个网站里做。

## 开始之前

- 上一章你已经会了：页面显示的是内存里的 DOM；JS 通过 Web API 改 DOM；`window` 是每个页面的全局对象。
- 需要的环境：
  - Visual Studio 2026，安装时勾选「ASP.NET 和 Web 开发」工作负载（它会带上 .NET 10 SDK）。
  - Edge 或 Chrome。
- 本章实测环境：.NET SDK 10.0.405、Chromium 151。

---

## 2.1 用 .NET 网站来放页面

### 白话定义

**静态文件**（static file）是网站原样发给浏览器、不经过程序加工的文件，例如 `.html`、`.js`、`.css`、图片。ASP.NET Core 约定把它们放在项目的 **`wwwroot`** 文件夹里。浏览器访问 `http://localhost:5080/ch02/index.html`，网站就把 `wwwroot\ch02\index.html` 读出来发回去。

### 为什么不继续双击打开

| 对比 | 双击打开（`file://`） | 通过网站打开（`http://`） |
|---|---|---|
| 地址 | `file:///D:/webapi-study/ch01/hello.html` | `http://localhost:5080/ch02/` |
| 第 3 章的 `<script type="module">` | 浏览器拦截，不能运行 | 正常 |
| 第 24 章起用 fetch 调后端接口 | 不能直接调用 | 页面和接口在同一个网站，直接调用 |
| 和正式上线的情况 | 不一样 | 一样，上线时页面也是由网站发给浏览器 |

### 🖼 图解

```mermaid
graph TB
  A["浏览器地址栏输入<br/>http://localhost:5080/ch02/"] --> B["请求发到本机 5080 端口<br/>由 WebApiStudy 网站接收"]
  B --> C["UseDefaultFiles<br/>把 /ch02/ 改成 /ch02/index.html"]
  C --> D["UseStaticFiles<br/>读取 wwwroot\ch02\index.html"]
  D --> E["文件内容发回浏览器"]
  E --> F["浏览器解析 HTML、建 DOM<br/>（第 1 章讲的过程）"]
```

### 💻 第 1 步：新建项目

> ⚠️ 本小节的 Visual Studio 菜单和对话框名称按 VS 2026 中文版写出，未实机验证；项目生成的文件内容已用 `dotnet new web` 实测（VS 的「ASP.NET Core 空」模板对应的就是这个命令）。

1. 打开 Visual Studio 2026，在启动窗口点「创建新项目」。
2. 在搜索框输入 `空`，选择 **「ASP.NET Core 空」**（C#），点「下一步」。
3. 按下表填写，点「下一步」：

   | 项 | 填什么 |
   |---|---|
   | 项目名称 | `WebApiStudy` |
   | 位置 | `D:\webapi-study` |
   | 将解决方案和项目放在同一目录中 | 勾选 |

4. 「其他信息」页：框架选 **.NET 10.0**，**取消勾选「配置 HTTPS」**，点「创建」。

   不用 HTTPS 的原因：本教程只在自己电脑上练习，用 http 可以少处理开发证书的信任提示。

建好后，项目文件夹里有这些文件：

| 文件 | 作用 |
|---|---|
| `WebApiStudy.csproj` | 项目文件 |
| `Program.cs` | 网站的启动代码，本章要改 |
| `Properties\launchSettings.json` | 按 F5 时用什么地址启动，本章要改 |
| `appsettings.json`、`appsettings.Development.json` | 配置文件，本教程不改 |

`WebApiStudy.csproj` 的内容（模板生成，不用改）：

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>

</Project>
```

### 💻 第 2 步：改 Program.cs

模板生成的 `Program.cs` 只会在首页返回 `Hello World!`。把它**整个替换**成：

```csharp
// D:\webapi-study\WebApiStudy\Program.cs
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// 访问 /ch02/ 这样的文件夹地址时，自动改成找里面的 index.html
// 必须写在 UseStaticFiles 前面，否则不起作用
app.UseDefaultFiles();

// 把 wwwroot 文件夹里的文件原样发给浏览器
app.UseStaticFiles();

app.Run();
```

| 行 | 作用 |
|---|---|
| `UseDefaultFiles()` | 地址以 `/` 结尾时，在后面补上 `index.html` 再往下找 |
| `UseStaticFiles()` | 去 `wwwroot` 里找同名文件，找到就发回去；找不到交给后面的处理，最后返回 404 |

### 💻 第 3 步：固定端口

模板会随机分配一个端口（实测生成的是 `5179`，每次新建都不一样）。为了全书地址统一，改成 5080。打开 `Properties\launchSettings.json`，**整个替换**成：

```json
{
  "$schema": "https://json.schemastore.org/launchsettings.json",
  "profiles": {
    "http": {
      "commandName": "Project",
      "dotnetRunMessages": true,
      "launchBrowser": true,
      "launchUrl": "ch02/",
      "applicationUrl": "http://localhost:5080",
      "environmentVariables": {
        "ASPNETCORE_ENVIRONMENT": "Development"
      }
    }
  }
}
```

| 键 | 作用 |
|---|---|
| `applicationUrl` | 网站监听的地址和端口 |
| `launchUrl` | 启动后浏览器自动打开的路径。以后每章把它改成那一章的文件夹，例如 `ch03/`；不改也行，自己在地址栏输入 |
| `ASPNETCORE_ENVIRONMENT` | `Development` 表示开发环境，出错时会显示详细信息（第 25 章会用到） |

### 💻 第 4 步：建 wwwroot 和第一个页面

1. 在「解决方案资源管理器」里右键项目 `WebApiStudy` →「添加」→「新建文件夹」，命名为 `wwwroot`。
2. 右键 `wwwroot` →「添加」→「新建文件夹」，命名为 `ch02`。
3. 右键 `ch02` →「添加」→「新建项」，选「HTML 页」，名称填 `index.html`。
4. 把文件内容**整个替换**成：

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch02\index.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 2 章 开发者工具</title>
</head>
<body>
  <h1>产品价格</h1>
  <ul id="list">
    <li>探头 A：3800 元</li>
    <li>主机 B：52000 元</li>
    <li>耗材 C：120 元</li>
  </ul>

  <script>
    // 方括号是数组，花括号是对象（键: 值，用逗号隔开）
    const products = [
      { code: 'P001', name: '探头 A', price: 3800 },
      { code: 'H001', name: '主机 B', price: 52000 },
      { code: 'C001', name: '耗材 C', price: 120 },
    ];

    // console.log 可以一次输出多个值，用逗号隔开
    console.log('页面地址：', location.href);
    console.log('第一个产品：', products[0]);

    // 数组里放的是对象时，用表格看最清楚
    console.table(products);

    console.warn('耗材 C 的价格低于 200 元');
    console.error('这是一条演示用的错误信息');
  </script>
</body>
</html>
```

> **JavaScript 语法：对象和数组**
>
> - `{ code: 'P001', name: '探头 A', price: 3800 }` 是一个**对象**：花括号里写若干个「键: 值」，用逗号隔开。不需要先定义类，直接写出来就能用。读取用 `products[0].name`。
> - `[ ..., ..., ... ]` 是**数组**，下标从 0 开始，`products.length` 是个数。
> - 最后一个元素后面多写的逗号是允许的，方便以后追加一行。

现在 VS 里的文件结构是：

```text
D:\webapi-study\WebApiStudy\
├── Program.cs
├── WebApiStudy.csproj
├── Properties\launchSettings.json
└── wwwroot\
    └── ch02\
        └── index.html
```

### 💻 第 5 步：运行

按 `Ctrl+F5`（「调试」→「开始执行(不调试)」）。VS 会编译、启动网站，弹出一个黑色控制台窗口，并打开浏览器。

控制台窗口里的内容（实测，网站启动日志）：

```text
info: Microsoft.Hosting.Lifetime[14]
      Now listening on: http://localhost:5080
info: Microsoft.Hosting.Lifetime[0]
      Application started. Press Ctrl+C to shut down.
info: Microsoft.Hosting.Lifetime[0]
      Hosting environment: Development
info: Microsoft.Hosting.Lifetime[0]
      Content root path: D:\webapi-study\WebApiStudy
```

> 最后一行实测时显示的是测试机上的路径，你的电脑上是项目文件夹 `D:\webapi-study\WebApiStudy`。

**看到什么算做对**：浏览器打开 `http://localhost:5080/ch02/`，显示标题和三行产品。

![第 2 章页面](images/ch02-01-页面.png)

> **改 HTML 不用重启网站**：网站运行期间，在 VS 里改 `wwwroot` 下的文件、按 `Ctrl+S` 保存，然后在浏览器按 F5 刷新就能看到新内容。因为静态文件是每次请求时才从硬盘读取的。只有改 `Program.cs` 这类 C# 代码时才需要停掉网站（关掉控制台窗口）再按 `Ctrl+F5`。

### 🔍 拆解：每个地址返回什么

网站运行时，在地址栏分别输入下面的地址。实测结果：

| 地址 | 状态码 | 说明 |
|---|---|---|
| `http://localhost:5080/ch02/` | 200 | `UseDefaultFiles` 补成 `/ch02/index.html` |
| `http://localhost:5080/ch02/index.html` | 200 | 直接找到文件 |
| `http://localhost:5080/ch02` | 301 | 末尾没有 `/`，网站让浏览器跳转到 `/ch02/`，地址栏会自动变成带 `/` 的 |
| `http://localhost:5080/ch02/none.html` | 404 | 文件不存在 |
| `http://localhost:5080/` | 404 | `wwwroot` 下面没有 `index.html` |

**状态码**（status code）是网站回复的三位数，表示处理结果：200 成功，301 换个地址，404 找不到。第 23 章细讲。

### 改坏一处试试

**实验 1：删掉 `app.UseStaticFiles();`**。停止网站，删掉这一行，重新 `Ctrl+F5`。实测：

| 地址 | 状态码 |
|---|---|
| `/ch02/` | 404 |
| `/ch02/index.html` | 404 |

没有 `UseStaticFiles`，网站根本不会去 `wwwroot` 找文件。

**实验 2：把两行的顺序反过来**（先 `UseStaticFiles` 再 `UseDefaultFiles`）。实测：

| 地址 | 状态码 |
|---|---|
| `/ch02/` | 404 |
| `/ch02/index.html` | 200 |

请求按代码顺序经过每一步。`/ch02/` 先到 `UseStaticFiles`，它找不到叫 `/ch02/` 的文件；等走到 `UseDefaultFiles` 时已经来不及了。所以 `UseDefaultFiles` 必须在前面。

实验完把 `Program.cs` 改回原样。

### 业务场景

公司内部的报表页、价格查询页，经常就是几个 HTML + JS 文件，放在后端项目的 `wwwroot` 里，和接口一起发布。用户访问网站时，页面和数据都来自同一个网站。

### 什么时候不该这样放页面

| 场景 | 原因 | 应该怎么做 |
|---|---|---|
| 前端用 React、Vue 等框架开发 | 源代码要先经过构建工具编译，不能直接放进 `wwwroot` | 用框架自己的开发服务器开发，构建出来的结果再放进 `wwwroot` 或单独部署 |
| 页面和后端由不同团队、不同服务器部署 | 放在同一个项目里会互相影响发布 | 页面单独部署，接口要处理跨域（第 30 章） |

---

## 2.2 Console 面板：看输出、直接运行代码

### 白话定义

**开发者工具**（DevTools）是浏览器自带的调试工具，按 `F12` 打开。其中的 **Console**（中文界面叫「控制台」）面板有两个作用：显示页面里 `console.xxx()` 输出的内容和 JS 报错；让你直接输入 JS 代码，在当前页面里运行。

### 💻 最小可运行代码

上面的 `index.html` 里已经有了。打开 `http://localhost:5080/ch02/`，按 `F12`，切到 Console 面板。

### 🔍 拆解运行结果

实测 Console 里依次出现 5 条消息：

| 代码 | Console 里显示 | 级别 |
|---|---|---|
| `console.log('页面地址：', location.href)` | `页面地址： http://localhost:5080/ch02/` | 普通（log） |
| `console.log('第一个产品：', products[0])` | `第一个产品： {code: 'P001', name: '探头 A', price: 3800}`，点三角可以展开 | 普通 |
| `console.table(products)` | 一张表格：(index)、code、name、price 四列，三行 | 普通 |
| `console.warn(...)` | 黄色背景，前面有警告图标 | 警告（warning） |
| `console.error(...)` | 红色背景，前面有错误图标 | 错误（error） |

> ⚠️ 消息的文字和级别已实测；颜色、图标、表格和展开三角的样子是开发者工具界面，未实机验证。

常用的 console 方法：

| 方法 | 用途 |
|---|---|
| `console.log(值1, 值2, ...)` | 最常用，输出任意值，多个值用逗号隔开 |
| `console.table(数组)` | 数组里是对象时，按表格显示，比 log 清楚 |
| `console.warn(...)` | 输出警告，Console 顶部可以按级别筛选 |
| `console.error(...)` | 输出错误 |

**直接在 Console 里运行代码**：在 Console 最下面的 `>` 后面逐行输入，每行按回车。实测结果：

| 输入 | 结果 |
|---|---|
| `products.length` | `3` |
| `products[1].price * 0.9` | `46800` |
| `location.origin` | `'http://localhost:5080'` |
| `document.querySelectorAll('li').length` | `3` |

页面 script 里定义的 `products`，在 Console 里可以直接用。这在排查问题时非常方便：想知道某个变量现在是什么值，直接输入它的名字。

几个操作技巧（⚠️ 界面操作，未实机验证）：

| 操作 | 作用 |
|---|---|
| 按 `↑` / `↓` | 翻出之前输入过的代码 |
| `Shift+Enter` | 换行，用来输入多行代码 |
| `Ctrl+L` 或输入 `clear()` | 清空 Console |
| Console 顶部的级别下拉框 | 只看错误、警告等 |

### 改坏一处试试

在 Console 里输入一个不存在的变量：

```js
// 在 Console 里输入
product.length
```

报错：`ReferenceError: product is not defined`（少了一个 s）。这和第 1 章 `windows` 写错是同一种错误。

### 业务场景

接口返回的数据不对、某个按钮没反应时，第一步就是开 Console：看有没有红色报错，再用 `console.log` / `console.table` 把中间结果打出来。

### 什么时候不该用 console

| 场景 | 原因 | 应该怎么做 |
|---|---|---|
| 在正式上线的代码里留着大量 `console.log` | 用户按 F12 能看到所有输出，可能泄露数据，也让真正的错误不好找 | 调试完删掉；需要长期记录的，发给后端写日志 |
| 用 `console.log` 给用户提示 | 用户不会打开 Console | 把提示写到页面上（第 7 章） |

---

## 2.3 Elements 面板：看当前的 DOM

### 白话定义

**Elements**（中文界面叫「元素」）面板显示当前页面的 **DOM 树**，可以展开、选中、直接修改。第 1 章说过：它显示的是内存里的 DOM，不是 HTML 文件。

> ⚠️ 本节全部是开发者工具界面操作，未实机验证。

### 💻 动手操作

在 `http://localhost:5080/ch02/` 按 `F12`，切到 Elements 面板：

1. **展开**：点 `<body>` 前面的三角，展开后能看到 `<h1>`、`<ul>`、`<script>`。
2. **从页面上选元素**：点面板左上角的箭头图标（快捷键 `Ctrl+Shift+C`），然后在页面上点「主机 B：52000 元」那一行，Elements 面板会自动跳到对应的 `<li>`。
3. **改文字**：双击 `<li>` 里的文字「主机 B：52000 元」，改成「主机 B：48000 元」，按回车。页面马上变了。
4. **改结构**：右键 `<ul>` →「以 HTML 格式编辑」（Edit as HTML），在最后加一行 `<li>彩超 D：260000 元</li>`，点面板外面的地方结束编辑。页面多了一行。
5. **在 Console 里用选中的元素**：在 Elements 里选中某个元素后，切到 Console 输入 `$0`，得到的就是这个元素。`$0` 只在开发者工具里有效，页面代码里不能用。
6. **刷新页面**：按 F5，刚才的修改全部消失。

### 🔍 拆解

第 3、4 步改的都是内存里的 DOM，所以刷新后浏览器重新读取 `index.html`，修改就没了。Elements 面板适合用来：

| 用途 | 例子 |
|---|---|
| 确认 JS 改 DOM 改对了没有 | 点按钮后看某个元素的 class、文字有没有变 |
| 查元素的 id、class，写选择器用 | 第 4 章写 `querySelector` 前先来这里看 |
| 临时试改文字、样式 | 试好了再回 VS 改文件 |

右边还有一个 **Styles**（样式）窗格，显示选中元素用到的 CSS，可以临时勾掉或修改，第 8 章会用到。

### 改坏一处试试

在 Elements 里把 `<ul id="list">` 的 `id` 改成 `list2`，然后在 Console 里输入：

```js
// 在 Console 里输入
document.querySelector('#list')
```

结果是 `null`：DOM 里已经没有 id 为 `list` 的元素了。第 6 章专门讲找不到元素时怎么办。

### 什么时候不该用 Elements 面板

在 Elements 里改好了样式或文字就以为改完了。所有修改刷新就消失，必须回到 VS 里改文件。

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 访问 `/ch02/` 返回 404，`/ch02/index.html` 能打开 | `UseDefaultFiles()` 写在了 `UseStaticFiles()` 后面（实测） | 把 `UseDefaultFiles()` 移到前面 |
| 所有页面都是 404 | 没写 `UseStaticFiles()`；或者文件夹名拼错，例如 `www` 或 `wwwRoot` 以外的写法 | 检查 `Program.cs` 和文件夹名 `wwwroot` |
| 浏览器打开的是 `http://localhost:5179` 这样的随机端口 | `launchSettings.json` 没改，或者 VS 工具栏上选的不是 `http` 这个启动配置 | 按第 3 步改端口；VS 工具栏的启动按钮下拉框里选 `http` |
| 改了 `Program.cs` 但没效果 | C# 代码要重新编译，网站要重启 | 关掉网站的控制台窗口，再按 `Ctrl+F5` |
| 页面刷新或跳转后，Console 里之前的输出不见了 | Console 默认在页面重新加载时清空 | 需要保留时，在 Console 的设置（齿轮图标）里勾选「保留日志」（Preserve log）。⚠️ 界面操作未实机验证 |

## 🎯 动手练习

**练习 1：在 Console 里算价格**

打开 `http://localhost:5080/ch02/`，在 Console 里输入代码，算出「主机 B 打 85 折」的价格。

验收标准：Console 显示 `44200`。

**练习 2：新建订单页面**

在 `wwwroot\ch02` 下新建 `answers\orders.html`（先建 `answers` 文件夹），页面里定义一个 `orders` 数组，有 3 张订单，每张有订单号 `no`、医院 `hospital`、金额 `amount`。在 Console 里：

- 用表格显示全部订单；
- 用 log 输出第一张订单的医院名称；
- 用 warn 输出订单数量。

验收标准：打开 `http://localhost:5080/ch02/answers/orders.html`，Console 里依次出现一张 3 行的表格、一条普通消息、一条黄色警告 `订单数量： 3`。

卡住了看文末参考答案。

## 📌 一句话总结

页面放进 .NET 网站的 wwwroot，用 Console 看输出和试代码，用 Elements 看 DOM。

## 下一章

页面里的 `<script>` 换个位置就报错找不到元素。第 3 章讲脚本到底在什么时候运行，以及 `defer` 和 `type="module"` 的作用。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

```js
// 在 http://localhost:5080/ch02/ 的 Console 里输入
products[1].price * 0.85
```

思路：主机 B 是数组里的第 2 个，下标是 1；页面 script 里定义的 `products` 在 Console 里可以直接用。

### 练习 2

```html
<!-- D:\webapi-study\WebApiStudy\wwwroot\ch02\answers\orders.html -->
<!DOCTYPE html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>第 2 章 练习 2：订单</title>
</head>
<body>
  <h1>订单列表（打开 F12 的 Console 查看）</h1>

  <script>
    const orders = [
      { no: 'SO-001', hospital: '市第一医院', amount: 56000 },
      { no: 'SO-002', hospital: '妇幼保健院', amount: 3800 },
      { no: 'SO-003', hospital: '中医院', amount: 120 },
    ];

    console.table(orders);
    // 数组下标从 0 开始，所以第一张是 orders[0]
    console.log('第一张订单的医院：', orders[0].hospital);
    console.warn('订单数量：', orders.length);
  </script>
</body>
</html>
```

思路：数组里放对象，用 `console.table` 看最清楚；`orders.length` 是数组的个数。

实测 Console 输出依次是：表格（3 行）、`第一张订单的医院： 市第一医院`、警告 `订单数量： 3`。
