# 第 3 章 HTML 和 fetch 显示员工信息

## 这一章做什么

第 2 章的接口在浏览器里打开只能看到一行 JSON。员工要看的是一个页面：

![本章做出的页面](images/ch03-01-张三.png)

这一章写一个 `index.html`，放在网站项目的 `wwwroot` 文件夹里。员工打开 `http://localhost:5080/`，页面里的 JavaScript 用 `fetch` 调用第 2 章的 `/api/employees/zhangsan`，把返回的 JSON 填进页面。

本章在完整流程（第 1 章 1.6 节，共 19 步）里的位置，橙色底的是本章负责的步骤：

```mermaid
sequenceDiagram
    autonumber
    participant P as 手机企业微信<br/>（App + 网页）
    participant S as 你的后台服务器<br/>（网站 + SQL Server）
    participant W as 企业微信服务器<br/>（腾讯）
    Note over P,W: 第一段：认人，拿到 code
    P->>S: 点开应用，打开应用主页 https://hr.abc.com/
    rect rgb(255, 224, 178)
        S-->>P: 返回网页 index.html
    end
    P->>S: 网页发现没有 code，请求 /api/auth-url
    S-->>P: 返回授权链接 open.weixin.qq.com/...
    P->>W: 打开授权链接，App 同时带上登录身份
    Note over W: 认出员工<br/>生成 code
    W-->>P: 跳转：请去 https://hr.abc.com/?code=CODE&state=wecom
    P->>S: 浏览器自动打开带 code 的网址
    rect rgb(255, 224, 178)
        S-->>P: 再次返回 index.html
    end
    Note over P,W: 第二段：后台用 code 换出身份
    P->>P: 网页先把 code 从地址栏去掉
    P->>S: 请求 /api/me?code=CODE
    S->>W: gettoken：CorpID + Secret
    W-->>S: access_token
    S->>W: auth/getuserinfo：access_token + code
    W-->>S: userid = zhangsan
    Note over P,W: 第三段：查部门、查数据库，返回结果
    S->>W: user/get：access_token + userid
    W-->>S: department = [2]（部门 ID）
    S->>W: department/get：access_token + 部门 ID
    W-->>S: name = 销售部
    Note over S: 查 HRDB.dbo.Employee<br/>得到姓名、手机号
    rect rgb(255, 224, 178)
        S-->>P: JSON：登录名、姓名、手机号、部门
        Note over P: 网页显示员工信息
    end
```

| 步骤 | 做什么 | 本章怎么做 |
|---|---|---|
| 2、8 | 你的服务器返回网页 `index.html` | `UseDefaultFiles` + `UseStaticFiles`，网页放在 `wwwroot`（3.1 节、步骤 1–2） |
| 19 | 网页拿到 JSON | `fetch` + `await`（3.3、3.4 节）。本章先请求第 2 章的 `/api/employees/zhangsan`，第 7 章换成 `/api/me?code=` |
| 显示 | 网页把 JSON 填进页面 | `getElementById` + `textContent`（3.4 节） |

本章引入 3 个新概念：

| 概念 | 一句话 |
|---|---|
| `wwwroot` 和静态文件 | 网站项目顺便把 `wwwroot` 里的 HTML 文件原样发给浏览器 |
| `fetch` 和 `await` | 网页里的 JavaScript 向后端发请求，等结果回来再往下执行 |
| 修改页面元素 | 按 id 找到页面上的元素，改它的文字、显示或隐藏 |

## 开始之前

- 上一章你已经做好：`http://localhost:5080/api/employees/zhangsan` 能返回张三的 JSON，查不到返回 404。
- 本章继续用 `D:\wecom-login\WeComLogin` 项目，SQL Server 要在运行。
- 浏览器用 Edge 或 Chrome。

本章的页面实测用的是无头 Chromium 浏览器（和 Chrome、Edge 用同一个内核），文中截图都来自实测。VS 的菜单操作和 F12 开发者工具的界面没有实测，标"未实机验证"。

---

## 一、原理

### 3.1 同一个网站既给网页，也给数据

```mermaid
graph TB
  A["浏览器打开 http://localhost:5080/"] --> B["网站在 wwwroot 里找到 index.html<br/>原样发回浏览器"]
  B --> C["浏览器显示页面<br/>运行页面里的 JavaScript"]
  C --> D["JavaScript 用 fetch 请求<br/>/api/employees/zhangsan"]
  D --> E["网站执行第 2 章的代码<br/>查库返回 JSON"]
  E --> F["JavaScript 把 JSON 填进页面"]
```

员工打开一次页面，浏览器实际向网站发了**两次请求**（实测）：

| 次序 | 请求 | 返回 | 谁发的 |
|---|---|---|---|
| 1 | `GET /` | `index.html` 的内容（HTML 文字） | 你在地址栏回车，浏览器发的 |
| 2 | `GET /api/employees/zhangsan` | `{"loginName":"zhangsan",...}` | 页面里的 JavaScript 发的 |

第 1 次请求拿到的是一个"空架子"：标题、"登录名："这些字是写死在 `index.html` 里的；张三、手机号是第 2 次请求拿回来以后才填进去的。

![页面哪些部分来自 index.html，哪些来自接口](images/ch03-00-页面哪些来自接口.png)

框和颜色是为说明而加的标注，你的页面上没有这些样式。

### 3.2 为什么页面和接口放在同一个网站

| 做法 | 结果 |
|---|---|
| 页面放在 `wwwroot`，和接口同一个网站（本书做法） | 网页里写 `fetch('/api/...')` 就行，不用写域名和端口；部署时只有一个网站；企业微信后台只配一个可信域名 |
| 页面单独放在另一个网站（另一个端口或域名） | 浏览器的跨域限制（CORS，Cross-Origin Resource Sharing，浏览器默认不让 A 网站的页面读 B 网站的接口返回）会拦住请求，后端要专门配置放行；部署两个网站 |

### 3.3 JavaScript 为什么要 `await`

`fetch` 发出请求以后，要等网络和数据库，可能几十毫秒，也可能好几秒。JavaScript 不会停在那里干等，`fetch` 会马上返回一个"以后会有结果"的对象，叫 Promise（承诺）：现在还没有结果，结果到了再告诉你；也可能告诉你"失败了"。

在前面加上 `await`，意思是"等这个结果回来再执行下一行"。用了 `await` 的函数前面要写 `async`。

```javascript
const res = await fetch('/api/employees/zhangsan');  // 等响应回来
const data = await res.json();                        // 等响应内容读完、转成对象
```

为什么要等两次：第一次 `await` 等到的是状态码和响应头，这时内容可能还在路上；第二次 `await res.json()` 等内容全部到达，再把 JSON 文字转成 JavaScript 对象。

---

## 二、实现思路

| 要做的事 | 怎么做 | 为什么这样做 |
|---|---|---|
| 让网站能发 HTML 文件 | `Program.cs` 加 `UseDefaultFiles()` 和 `UseStaticFiles()` | ASP.NET Core 默认不发任何文件，要明确打开 |
| 页面上先放好位置 | `index.html` 里写好标题和"登录名："等文字，数据的位置放空的 `<span id="...">` | 用 id 找元素最直接 |
| 取数据 | `fetch('/api/employees/' + 登录名)` | 浏览器自带，不用装任何东西 |
| 区分三种结果 | 404 显示后端给的说明；其他错误显示状态码；成功时填数据 | 第 2 章接口查不到时返回 404 + JSON，出异常时返回 500 + 一段文字（不是 JSON） |
| 填数据 | `元素.textContent = 值` | 只当文字显示，安全（3.9 节实测对比） |
| 本章先查谁 | 从网址 `?loginName=lisi` 读，没写就查 zhangsan | 方便试不同员工；第 7 章换成从企业微信拿 code |

---

## 三、开发步骤

### 步骤 1：新建 `wwwroot` 文件夹和 `index.html`

1. 在 VS 的「解决方案资源管理器」里右键项目 `WeComLogin` →「添加」→「新建文件夹」，命名为 `wwwroot`。
2. 右键 `wwwroot` →「添加」→「新建项」，选「HTML 页」，名称 `index.html`。
3. 把文件内容整个替换成下面的代码（仓库 `code/ch03/WeComLogin/wwwroot/index.html`）。

> ⚠ VS 菜单未实机验证。文件夹名必须是 `wwwroot`，ASP.NET Core 默认只从这个文件夹发文件。

```html
<!-- D:\wecom-login\WeComLogin\wwwroot\index.html -->
<!doctype html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <!-- 让手机按屏幕宽度显示，不缩成一小块 -->
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <title>员工信息</title>
  <style>
    body { font-family: sans-serif; margin: 24px; font-size: 18px; }
    .err { color: #c00; }
  </style>
</head>
<body>
  <h1>员工信息</h1>
  <p id="msg">正在查询…</p>
  <div id="info" hidden>
    <p>登录名：<span id="loginName"></span></p>
    <p>姓名：<span id="empName"></span></p>
    <p>手机：<span id="mobile"></span></p>
  </div>

  <script>
    // 本章先从网址里读登录名（例如 /?loginName=lisi），没写就查 zhangsan
    // 第 7 章会换成"从企业微信拿 code"
    const loginName = new URLSearchParams(location.search).get('loginName') ?? 'zhangsan';
    const msg = document.getElementById('msg');

    async function load() {
      // 页面和接口在同一个网站，地址只写 /api/... 就行
      const res = await fetch('/api/employees/' + encodeURIComponent(loginName));

      if (res.status === 404) {
        // 404 时后端返回 { message: "找不到登录名为 ... 的员工" }
        const err = await res.json();
        msg.textContent = err.message;
        msg.className = 'err';
        return;
      }
      if (!res.ok) {
        // 500 等：后端出了异常，返回的不是 JSON，只显示状态码，详情看 VS 控制台
        msg.textContent = '服务器出错，状态码 ' + res.status;
        msg.className = 'err';
        return;
      }

      const data = await res.json();

      // textContent 只当文字显示，不会把内容当成 HTML 执行
      document.getElementById('loginName').textContent = data.loginName;
      document.getElementById('empName').textContent = data.empName;
      document.getElementById('mobile').textContent = data.mobile ?? '（未登记）';
      msg.hidden = true;
      document.getElementById('info').hidden = false;
    }

    // 网络不通、返回的不是 JSON 等意外，都在这里显示出来
    load().catch(err => {
      msg.textContent = '出错了：' + err.message;
      msg.className = 'err';
    });
  </script>
</body>
</html>
```

看到什么算做对：「解决方案资源管理器」里 `wwwroot` 的图标是一个地球，下面有 `index.html`。

### 3.4 读懂 `index.html` 里的 JavaScript

HTML 部分你应该看得懂。先说 `<script>` 放的位置：它写在 `<body>` 的**最后**。浏览器从上往下读页面，读到 `<script>` 就马上执行里面的代码。放在最后，执行时上面的 `msg`、`info` 这些元素都已经有了，`getElementById` 才找得到；放到 `<head>` 里，执行时元素还没出现，找到的是 `null`。

下面逐行讲 `<script>` 里的写法：

| 写法 | 含义 |
|---|---|
| `// ...` | 注释，浏览器不执行 |
| `const loginName = ...` | 声明一个变量，`const` 表示以后不再给它赋新值。要改值的变量用 `let` 声明（第 7 章会用到） |
| `location.search` | 网址里 `?` 及后面的部分，例如 `?loginName=lisi` |
| `new URLSearchParams(...).get('loginName')` | 从 `?loginName=lisi` 里取出 `lisi`；网址里没有这一项时得到 `null` |
| `?? 'zhangsan'` | 左边是 `null` 或 `undefined` 时，用右边的值 |
| `document.getElementById('msg')` | 找到页面上 `id="msg"` 的元素 |
| `async function load() { ... }` | 定义一个函数，里面可以用 `await` |
| `encodeURIComponent(loginName)` | 把登录名转成能安全放进网址的形式，例如空格变成 `%20` |
| `res.status`、`res.ok` | 状态码；`ok` 在状态码是 200–299 时为 `true` |
| `res.status === 404` | 三个等号是"值和类型都相同才算相等"。两个等号 `==` 会先把类型转成一样再比，`'404' == 404` 也是 `true`，容易出意外，所以 JavaScript 里一般都写 `===`；不等写 `!==` |
| `!res.ok` | `!` 是"不是"，`res.ok` 为 `false` 时条件成立 |
| `return;` | 结束 `load` 函数，后面的代码不再执行 |
| `'服务器出错，状态码 ' + res.status` | 用 `+` 把文字和数字连成一段文字 |
| `data.loginName` | 取 JSON 对象里的字段，名字和后端返回的 JSON 字段名一致（第 2 章 2.5.1 节） |
| `元素.textContent = 值` | 把元素里的文字换成这个值 |
| `元素.hidden = true` | 隐藏元素；`false` 是显示 |
| `元素.className = 'err'` | 给元素加上 `<style>` 里定义的 `.err` 样式（红字） |
| `load().catch(err => { ... })` | 调用 `load`；里面任何一步出错，都转到这里。`err => { ... }` 是一个简写的函数，`err` 是错误对象 |

### 步骤 2：修改 `Program.cs`

把 `Program.cs` 整个替换成下面的内容（仓库 `code/ch03/WeComLogin/Program.cs`）：

```csharp
// D:\wecom-login\WeComLogin\Program.cs
using System.Data;
using Microsoft.Data.SqlClient;

var builder = WebApplication.CreateBuilder(args);

var app = builder.Build();

// 从 appsettings.json 的 "ConnectionStrings": { "HRDB": ... } 读连接串
// 末尾的 ! 表示"我确定配置里有它"；真没配时，下面 OpenAsync 会报错
string connStr = builder.Configuration.GetConnectionString("HRDB")!;

// 访问 / 时改成找 wwwroot/index.html（只改路径，不发文件）
app.UseDefaultFiles();
// 把 wwwroot 里的文件原样发给浏览器
app.UseStaticFiles();

// {loginName} 是路由参数，会自动传给同名的 lambda 参数 loginName
app.MapGet("/api/employees/{loginName}", async (string loginName) =>
{
    // 写一行日志，运行时在 VS 的控制台窗口里能看到每次查的是谁
    app.Logger.LogInformation("查询员工：{LoginName}", loginName);

    await using var conn = new SqlConnection(connStr);
    await conn.OpenAsync();

    await using var cmd = new SqlCommand(
        "SELECT LoginName, EmpName, Mobile FROM dbo.Employee WHERE LoginName = @LoginName", conn);
    // 用参数传值，不拼接字符串：地址栏里输入什么都只会被当成一个登录名
    cmd.Parameters.Add("@LoginName", SqlDbType.VarChar, 64).Value = loginName;

    await using var reader = await cmd.ExecuteReaderAsync();
    if (!await reader.ReadAsync())
    {
        app.Logger.LogWarning("没有这个员工：{LoginName}", loginName);
        // 查不到返回 404，前端据此显示"没有这个员工"
        return Results.NotFound(new { message = $"找不到登录名为 {loginName} 的员工" });
    }

    // 匿名对象会被自动转成 JSON，属性名就是 JSON 的字段名
    return Results.Ok(new
    {
        loginName = reader.GetString(0),
        empName = reader.GetString(1),
        mobile = reader.IsDBNull(2) ? null : reader.GetString(2)
    });
});

app.Run();
```

和第 2 章相比改了一处：删掉 `app.MapGet("/", () => "WeComLogin 正在运行");`，换成两行：

| 写法 | 作用 |
|---|---|
| `app.UseDefaultFiles()` | 请求的是 `/` 这样的文件夹地址时，把路径改成 `/index.html`。它只改路径，不发文件 |
| `app.UseStaticFiles()` | 请求的路径对应 `wwwroot` 里的一个文件时，把文件发回去 |

**两行的顺序不能反**，而且原来的 `MapGet("/")` **必须删掉**，3.8 节会实测不这样做的后果。

### 步骤 3：按 F5 时打开根地址

打开 `Properties\launchSettings.json`，删掉 `"launchUrl": "api/employees/zhangsan",` 这一行。删掉后按 F5，浏览器打开的就是 `http://localhost:5080/`。完整内容：

```json
{
  "$schema": "https://json.schemastore.org/launchsettings.json",
  "profiles": {
    "http": {
      "commandName": "Project",
      "dotnetRunMessages": true,
      "launchBrowser": true,
      "applicationUrl": "http://localhost:5080",
      "environmentVariables": {
        "ASPNETCORE_ENVIRONMENT": "Development"
      }
    }
  }
}
```

### 步骤 4：运行

按 F5。浏览器打开 `http://localhost:5080/`，看到本章开头的那张图（登录名 zhangsan、姓名张三、手机 13800000001），就算做对了。

---

## 四、运行和验证

### 3.5 试几个员工

在地址栏依次输入（实测结果）：

| 地址 | 页面显示 | 后端控制台日志 |
|---|---|---|
| `http://localhost:5080/` | 登录名 zhangsan、姓名张三、手机 13800000001 | `查询员工：zhangsan` |
| `http://localhost:5080/?loginName=lisi` | 登录名 lisi、姓名李四、手机 13800000002 | `查询员工：lisi` |
| `http://localhost:5080/?loginName=wangwu` | 手机一行显示"（未登记）"，见下图左 | `查询员工：wangwu` |
| `http://localhost:5080/?loginName=nobody` | 红字"找不到登录名为 nobody 的员工"，见下图右 | `查询员工：nobody`，下一条 `warn` `没有这个员工：nobody` |

![王五没有手机号](images/ch03-02-王五未登记.png)
![查不到员工](images/ch03-03-查不到.png)

### 3.6 用 F12 看这两次请求

按 F12 打开开发者工具 → 选「网络」（Network）选项卡 → 按 F5 刷新页面。列表里能看到（请求和状态码是实测的，开发者工具的界面未实机验证）：

| 名称 | 状态 | 类型 |
|---|---|---|
| `localhost`（即 `/`） | 200 | document（网页） |
| `zhangsan`（即 `/api/employees/zhangsan`） | 200 | fetch |

在 Edge、Chrome 里还可能多一行 `favicon.ico`，状态 404。这是浏览器自己去要网站的小图标（标签页上那个），本书没有放图标，所以是 404，和你的代码无关，不用管（作者实测用的无头浏览器不要图标，没有这一行；⚠ 未在桌面浏览器上验证）。控制台里对应的那行 404 红字也一样。

点 `zhangsan` 这一行，右边「响应」（Response）里就是接口返回的 JSON。以后页面显示不对，先在这里看接口返回了什么：

| 网络面板里看到 | 说明问题在哪 |
|---|---|
| 接口那一行没出现 | JavaScript 没执行到 `fetch`，看「控制台」（Console）有没有红字报错 |
| 接口状态 500 | 后端出了异常，看 VS 控制台窗口里的 `fail` |
| 接口状态 200，内容也对，页面却不对 | 问题在 `index.html` 填数据的那几行 |

查 nobody 时，「控制台」里会有一行红字（实测）：

```text
Failed to load resource: the server responded with a status of 404 (Not Found)
```

这是浏览器自动记录的"有个请求返回了 404"，不是你的代码出错。接口本来就用 404 表示"查不到"，页面也已经正确显示了说明，这行红字可以不管。

### 3.7 数据库没启动时

停掉 SQL Server 服务再刷新页面。连不上数据库时，后端最长会等 15 秒（SqlClient 默认的连接超时）才放弃，所以页面可能先停在"正在查询…"一会儿，然后显示：

![数据库没启动](images/ch03-04-数据库没启动.png)

接口返回 500，后端控制台里是第 2 章 2.6.3 节那段 `fail` 日志。页面只显示状态码，原因要到控制台里看。

---

## 五、改坏一处试试

### 3.8 后端的几种写错

以下都是实测：

| 改法 | 打开 `http://localhost:5080/` 的结果 | 原因 |
|---|---|---|
| 删掉 `app.UseDefaultFiles();` | 浏览器的错误页（"HTTP ERROR 404"），网络面板里 `/` 是 404；但打开 `/index.html` 正常 | 没人把 `/` 改成 `/index.html`，`UseStaticFiles` 在 `wwwroot` 里找不到名叫空的文件 |
| 两行顺序反过来（先 `UseStaticFiles` 再 `UseDefaultFiles`） | 同上，`/` 是 404 | `UseStaticFiles` 先处理请求，那时路径还是 `/`，找不到文件；等 `UseDefaultFiles` 改好路径，已经没人发文件了 |
| 保留第 2 章的 `app.MapGet("/", ...)` | 页面上只有一行 `WeComLogin 正在运行` | `MapGet("/")` 优先于静态文件，`index.html` 永远显示不出来 |
| `index.html` 放在项目根目录，不在 `wwwroot` 里 | 同上，`/` 是 404 | 只有 `wwwroot` 里的文件才会被发出去 |

最后一条反过来说明了一件好事：`appsettings.json`、`Program.cs` 这些文件不在 `wwwroot` 里，浏览器访问不到，连接串不会被人看到。

### 3.9 `textContent` 换成 `innerHTML`

把显示错误说明的那一行改成：

```javascript
msg.innerHTML = err.message;
```

打开 `http://localhost:5080/?loginName=<b>粗体`（实测）：

| 写法 | 页面显示 |
|---|---|
| `textContent`（本书写法） | `找不到登录名为 <b>粗体 的员工`，`<b>` 原样显示成文字 |
| `innerHTML` | `找不到登录名为 粗体 的员工`，"粗体"两个字变成粗体，见下图 |

![innerHTML 会把内容当成 HTML](images/ch03-05-innerHTML.png)

再试 `http://localhost:5080/?loginName=<img src=x onerror=alert(1)>`：用 `innerHTML` 时，浏览器真的创建了一个图片元素，网络面板里多出一个请求 `GET /x → 404`，接着执行了 `onerror` 里的代码（实测）。也就是说，**别人在网址里写的代码会在员工的页面上运行**。这类漏洞叫 XSS（跨站脚本，Cross-Site Scripting）。用 `textContent` 时，同样的网址只显示一串文字。

**规则：把接口返回的数据放进页面，一律用 `textContent`。**

### 3.10 忘了写 `await`

把 `const err = await res.json();` 里的 `await` 删掉，打开 `/?loginName=nobody`，页面上只剩标题"员工信息"，红字说明不见了（实测）。

原因：没有 `await` 时，`err` 是一个 Promise，不是 JSON 对象，`err.message` 是 `undefined`，页面就什么都不显示。浏览器不会报错，所以这种错误最难找。看到"页面上该有的字没有"，先检查 `res.json()` 前面有没有 `await`。

---

## 六、常见问题

| 现象 | 在哪里看到 | 原因 | 怎么处理 |
|---|---|---|---|
| 页面上的中文全是乱码，例如标题变成 `Ա����Ϣ`（实测，见下图） | 页面 | `index.html` 存成了 GBK（ANSI），但 `<meta charset="utf-8">` 说它是 UTF-8。张三这两个字从接口来，所以不乱 | 用 VS 新建的文件默认是 UTF-8。如果用记事本编辑，「另存为」时编码选"UTF-8" |
| 打开 `/` 是浏览器的 404 错误页（"HTTP ERROR 404"），网络面板里 `/` 是 404 | 网络面板 | `UseDefaultFiles` 漏了、顺序反了，或者文件不在 `wwwroot` 里 | 对照 3.8 节 |
| 页面只显示 `WeComLogin 正在运行` | 页面 | 第 2 章的 `MapGet("/")` 没删 | 删掉那一行 |
| 一直显示"正在查询…" | 页面；网络面板里接口那一行状态是"(待定)"或很久才返回 | 后端在等数据库连接，默认等 15 秒左右 | 等一会儿会变成"服务器出错，状态码 500"；看 VS 控制台的 `fail` |
| 显示"服务器出错，状态码 500" | 页面 | 后端抛了异常 | 看 VS 控制台窗口的 `fail` 日志（第 2 章 2.6.3 节） |
| 改了 `index.html`，刷新后页面没变 | 页面 | 浏览器用了缓存 | 按 Ctrl + F5 强制刷新 |
| 控制台有 `Failed to load resource: ... 404` | F12 控制台 | 查不到员工时接口本来就返回 404 | 页面显示了说明就不用管 |

![文件编码不对时的乱码](images/ch03-06-文件编码不对.png)

> 最后一条"Ctrl + F5"未实机验证。ASP.NET Core 发静态文件时带了 `ETag` 响应头，一般普通刷新也会取到新文件。

---

## 🎯 练习

**练习 1：没有手机号时整行不显示**

王五没有手机号，现在显示"手机：（未登记）"。改成：没有手机号时，"手机："这一整行都不显示。

验收标准：`/?loginName=wangwu` 只显示登录名和姓名两行；`/` 仍然显示张三的三行。

**练习 2：wwwroot 里放一个文本文件**

在 `wwwroot` 里新建 `hello.txt`，内容是 `hello wwwroot`，然后在浏览器打开 `http://localhost:5080/hello.txt`。

验收标准：浏览器显示 `hello wwwroot`。第 11 章企业微信验证域名时，要把它给的 `WW_verify_xxx.txt` 文件照这样放进 `wwwroot`。

卡住了看文末参考答案。

## 📌 一句话总结

页面放 `wwwroot`，`fetch` 加 `await` 取 JSON，用 `textContent` 填进页面。

## 下一章

让后端去调企业微信：CorpID、Secret 放进用户机密，用 `HttpClient` 取回 access_token。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

**练习 1**

思路：给"手机"那一整行的 `<p>` 加一个 id，有手机号时填数据，没有时把这一行 `hidden = true`。

完整文件（仓库 `code/ch03/answers/wwwroot/index.html`）：

```html
<!-- D:\wecom-login\WeComLogin\wwwroot\index.html（练习 1 参考答案） -->
<!doctype html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <!-- 让手机按屏幕宽度显示，不缩成一小块 -->
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <title>员工信息</title>
  <style>
    body { font-family: sans-serif; margin: 24px; font-size: 18px; }
    .err { color: #c00; }
  </style>
</head>
<body>
  <h1>员工信息</h1>
  <p id="msg">正在查询…</p>
  <div id="info" hidden>
    <p>登录名：<span id="loginName"></span></p>
    <p>姓名：<span id="empName"></span></p>
    <!-- 🟨 练习 1：给整行加 id，没有手机号时整行隐藏 -->
    <p id="mobileRow">手机：<span id="mobile"></span></p>
  </div>

  <script>
    // 本章先从网址里读登录名（例如 /?loginName=lisi），没写就查 zhangsan
    // 第 7 章会换成"从企业微信拿 code"
    const loginName = new URLSearchParams(location.search).get('loginName') ?? 'zhangsan';
    const msg = document.getElementById('msg');

    async function load() {
      // 页面和接口在同一个网站，地址只写 /api/... 就行
      const res = await fetch('/api/employees/' + encodeURIComponent(loginName));

      if (res.status === 404) {
        // 404 时后端返回 { message: "找不到登录名为 ... 的员工" }
        const err = await res.json();
        msg.textContent = err.message;
        msg.className = 'err';
        return;
      }
      if (!res.ok) {
        // 500 等：后端出了异常，返回的不是 JSON，只显示状态码，详情看 VS 控制台
        msg.textContent = '服务器出错，状态码 ' + res.status;
        msg.className = 'err';
        return;
      }

      const data = await res.json();

      // textContent 只当文字显示，不会把内容当成 HTML 执行
      document.getElementById('loginName').textContent = data.loginName;
      document.getElementById('empName').textContent = data.empName;
      // 🟨 练习 1：有手机号才显示这一行
      if (data.mobile) {
        document.getElementById('mobile').textContent = data.mobile;
      } else {
        document.getElementById('mobileRow').hidden = true;
      }
      msg.hidden = true;
      document.getElementById('info').hidden = false;
    }

    // 网络不通、返回的不是 JSON 等意外，都在这里显示出来
    load().catch(err => {
      msg.textContent = '出错了：' + err.message;
      msg.className = 'err';
    });
  </script>
</body>
</html>
```

实测：`/?loginName=wangwu` 页面文字只有"登录名：wangwu""姓名：王五"两行；`/` 显示张三的三行。

**练习 2**

思路：`UseStaticFiles` 会把 `wwwroot` 里的任何文件按原样发出去，不只是 HTML。

1. 右键 `wwwroot` →「添加」→「新建项」→「文本文件」，名称 `hello.txt`，内容 `hello wwwroot`。
2. 按 F5，打开 `http://localhost:5080/hello.txt`。

实测响应：

```text
HTTP/1.1 200 OK
Content-Length: 14
Content-Type: text/plain

hello wwwroot
```
