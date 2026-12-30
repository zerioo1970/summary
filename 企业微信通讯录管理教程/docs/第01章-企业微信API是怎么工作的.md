# 第 1 章 企业微信 API 是怎么工作的

## 这本教程要做什么

公司的员工都在企业微信里。人事每入职一个人、调一次岗、走一个人，管理员就要到企业微信管理后台手工加人、改部门、删人。人一多，手工操作慢，也容易漏。

企业微信提供了一套服务端 API（Application Programming Interface，应用程序接口，就是「让程序代替人操作」的入口）。这本教程用 C# 控制台程序调用这些接口，管理企业通讯录：

| 部分 | 章节 | 学完能做什么 |
|---|---|---|
| 原理和准备 | 第 1–12 章 | 弄清请求、凭证、错误码，在后台把 Secret 和可信 IP 配好，写出能调通接口的最小程序 |
| 成员 | 第 13–24 章 | 读取全部成员，新增、修改、禁用、删除成员 |
| 部门 | 第 25–31 章 | 读取部门、输出组织架构、增删改部门 |
| 标签 | 第 32–38 章 | 建标签、给成员加标签、去标签 |
| 批量处理 | 第 39–48 章 | 用 Excel 批量导入成员，异步批量导入和导出 |

每章只讲一个功能点，每章的程序都能单独运行。

## 怎么读这本书

- 标 ⚠️ 的说明（未实机验证的操作、特殊情况、官方没写清楚的地方）第一遍可以跳过，先把每章的主线跑通，遇到问题再回来看。
- 运行结果标「✅ 真实服务器」的，是连企业微信服务器实测的；标「模拟接口实测」的，是写书时用本地的模拟接口（按官方文档格式返回数据的小程序，见 README「怎样验证的」）跑出来的。你不需要自己搭模拟接口，对照输出看就行。

## 这一章解决什么问题

调用任何一个企业微信接口，背后都是同一件事：**你的程序发一个请求，企业微信服务器回一段 JSON**。这一章不写业务代码，只把这一问一答看清楚：请求由哪几部分组成，回答由哪几部分组成，JSON 怎么读。后面 47 章的每个接口都是这个过程，只是地址和参数不同。

## 开始之前

- 这是第一章，不需要前置知识。你会 C#，做过 ASP.NET WebForm，知道表单的 GET 和 POST 就够了。
- 全书需要的环境：

| 需要什么 | 说明 | 这一章用不用 |
|---|---|---|
| Windows 10 或 11 | 本书的命令行示例都是 Windows 的 PowerShell | 用 |
| Visual Studio 2026 | 安装时勾选「.NET 桌面开发」或「ASP.NET 和 Web 开发」工作负载（⚠️ 工作负载名称未实机验证） | 用 |
| .NET 10 SDK | VS 2026 一般会一起装上。在 PowerShell 里运行 `dotnet --version`，显示 `10.0.xxx` 就对了 | 用 |
| 一个企业微信企业，和这个企业的**管理员**账号 | 第 3 章开始要在管理后台开启通讯录同步、查看 Secret。没有的话，可以到企业微信官网免费注册一个测试企业 | 不用 |
| 能上网的电脑 | 要连 `qyapi.weixin.qq.com` | 用 |

- 全书的练习都放在 `D:\wecom-study` 文件夹里，先在 D 盘建好这个文件夹（放别的盘也行，后面的命令里把路径换掉）。
- 这一章不需要真的 Secret。代码里的 `ww1234567890abcdef` 和 `通讯录同步的Secret` 都是占位的假值，Secret 是什么第 2 章讲；全书要用两个 Secret，见 README「先看这里：两个 Secret」。变量名 `syncSecret` 的 sync 指「通讯录同步」；全书凡是通讯录同步的都叫 `syncSecret`、`syncToken`，自建应用的都叫 `appSecret`、`appToken`，看变量名就知道用的是哪个。
- 本章预计用时：40 分钟。

本章的新概念有三个：**请求**、**响应**、**errcode**。

---

## 1.1 企业微信 API 是什么

**白话定义**：企业微信在互联网上开了一个地址 `https://qyapi.weixin.qq.com/cgi-bin/`，下面挂着几百个接口，每个接口做一件事，比如「取 access_token」「读一个成员」「新增部门」。你的程序按约定的格式发请求过去，它按约定的格式回一段 JSON。

管理后台的网页和接口操作的是同一份通讯录。区别是：后台是给人点的，接口是给程序调的。

**用在什么场景**：

| 场景 | 为什么用接口 |
|---|---|
| 人事系统里新增了员工，要同步到企业微信 | 程序自动建人，不用管理员再手工录一遍 |
| 每月核对企业微信和人事系统的人员名单 | 程序读出全部成员，和人事库比对 |
| 一次给 300 个人改部门 | 后台要点 300 次，程序循环 300 次 |

**什么时候不该用**：

| 情况 | 更合适的做法 |
|---|---|
| 偶尔加一两个人 | 直接在管理后台操作，比写程序快 |
| 一次性导入几百人，以后不再导 | 管理后台自带「批量导入」Excel 模板，不用写代码 |
| 想在网页前端（浏览器里的 JavaScript）直接调接口 | 不行。接口要带 Secret 换来的凭证，凭证不能放到浏览器里（第 2 章）。接口只能由你的服务器端程序调用 |

## 1.2 原理：一问一答

![程序和企业微信服务器之间：一问一答](images/ch01-01-一问一答.png)

整个过程只有两步：

1. **请求**（Request，程序发给服务器的一段数据）：说清楚「我要调哪个接口、带了哪些参数」。
2. **响应**（Response，服务器回给程序的一段数据）：说清楚「结果是什么」，企业微信的结果都是 JSON 文本。

传输用的是 HTTPS（HTTP 加密版）。你在 WebForm 里处理过浏览器发来的请求、返回网页，这里方向反过来：**你的程序是「浏览器」，企业微信是「网站」**，只不过它返回的不是 HTML，是 JSON。

一次调用的完整流程：

```mermaid
graph TB
    A["C# 程序拼好请求<br/>方法 + 地址 + 参数"] --> B["通过 HTTPS 发到<br/>qyapi.weixin.qq.com"]
    B --> C["企业微信服务器<br/>检查参数和凭证"]
    C --> D["服务器回一段 JSON"]
    D --> E{"errcode 是 0 吗"}
    E -- 是 --> F["从 JSON 里取需要的字段"]
    E -- 否 --> G["看 errmsg，按错误码处理<br/>（第 9 章）"]
```

两个要点：

| 要点 | 说明 |
|---|---|
| 服务器不会主动找你 | 一定是程序先问，服务器才答。程序不问，服务器什么也不发 |
| 每次都是独立的 | 服务器不记得你上一次问过什么。所以每次调用都要带上凭证（access_token，第 2 章），就像每次进门都要刷卡 |

## 1.3 请求由哪几部分组成

![一个请求由哪几部分组成](images/ch01-02-请求的组成.png)

| 部分 | 英文 | 说明 | 本章的例子 |
|---|---|---|---|
| ① 方法 | Method | 告诉服务器要做什么。企业微信只用两种：GET 取数据，POST 提交数据 | `GET` |
| ② 地址 | URL | 哪台服务器、哪个接口。企业微信的接口地址都以 `https://qyapi.weixin.qq.com/cgi-bin/` 开头 | `https://qyapi.weixin.qq.com/cgi-bin/gettoken` |
| ③ 查询字符串 | Query String | 地址里 `?` 后面的部分，`名=值`，多个参数用 `&` 隔开 | `?corpid=ww1234567890abcdef&corpsecret=…` |
| ④ 请求体 | Body | POST 时随请求一起发送的数据，企业微信要求是 JSON。GET 没有请求体 | `{"limit":10000}`（第 13 章的 `user/list_id`） |

和 WebForm 对照：查询字符串就是你熟悉的 `Request.QueryString["corpid"]`，请求体相当于表单提交时 `Request.Form` 里的内容，只是格式换成了 JSON。

企业微信的习惯是：**access_token 总是放在查询字符串里，业务数据放在请求体里**。看官方文档时，「请求地址」一栏里 `?` 后面的是查询字符串参数，「请求包体」一栏是请求体。

## 1.4 回答由哪几部分组成，JSON 怎么看

![回答由哪几部分组成，JSON 怎么看](images/ch01-03-回答的组成.png)

| 部分 | 说明 | 企业微信的情况 |
|---|---|---|
| ① 状态码 | HTTP 这一层的结果，200 表示请求送到了、接口存在 | 接口存在时基本都是 200，**出错也是 200** |
| ② 响应头 | 关于这个回答的说明，比如正文是什么格式 | `Content-Type: application/json; charset=UTF-8` |
| ③ 正文 | 真正的结果 | 一段 JSON，里面一定有 `errcode` 和 `errmsg` |

JSON（JavaScript Object Notation，一种用文本表示数据的格式）的读法：

| 写法 | 意思 | C# 里的对应 |
|---|---|---|
| `{ ... }` | 一个对象，里面是若干个「字段名: 值」 | 一行记录 |
| `"errmsg": "ok"` | 值带双引号，是字符串 | `string` |
| `"errcode": 0` | 值不带引号，是数字 | `int` |
| `[ ... ]` | 数组，里面是若干个值或对象 | `List<…>`，或者查询返回的多行 |

**errcode 是什么**：企业微信每个接口的回答里都有 `errcode`（错误码）。`0` 表示成功，其他数字表示出错，`errmsg` 是英文的出错原因。状态码只管「送没送到」，`errcode` 才管「办没办成」。怎样判断和处理放在第 9 章细讲，这一章你只要记住：**看回答先看 errcode**。

## 1.5 接口的原始格式：gettoken

本章用 `gettoken`（获取 access_token）做例子，因为它是所有调用的第一步，而且是 GET，参数全在地址里，最容易看清。它的用途第 2 章讲，这里只看格式。

### 请求

```
GET https://qyapi.weixin.qq.com/cgi-bin/gettoken?corpid=ID&corpsecret=SECRET
```

| 参数 | 位置 | 必填 | 说明 |
|---|---|---|---|
| corpid | 查询字符串 | 是 | 企业 ID |
| corpsecret | 查询字符串 | 是 | 凭证密钥（Secret） |

### 返回

```json
{
  "errcode": 0,
  "errmsg": "ok",
  "access_token": "accesstoken000001",
  "expires_in": 7200
}
```

| 字段 | 类型 | 说明 |
|---|---|---|
| errcode | 数字 | 0 表示成功 |
| errmsg | 字符串 | 成功时是 `ok`，出错时是错误说明 |
| access_token | 字符串 | 换到的调用凭证，成功时才有 |
| expires_in | 数字 | 凭证有效秒数，正常是 7200 |

格式依据官方文档 [获取access_token](https://developer.work.weixin.qq.com/document/path/91039)（内容已转述）。

这一章没有真实企业，企业 ID 用全书统一的假 ID `ww1234567890abcdef`。用假 ID 连**真实服务器**，服务器会认真回答你「企业 ID 不对」，这正好让你看到一次真实的一问一答。

## 1.6 先用 curl.exe 问一次

不写代码，先用命令行工具 curl 发一个请求。Windows 10（1803 版以后）和 Windows 11 自带 `curl.exe`。

打开 PowerShell（开始菜单里搜「PowerShell」），先输入 `cd D:\wecom-study` 进入练习文件夹。下面命令前面的 `PS D:\wecom-study>` 是 PowerShell 的提示符，表示当前在哪个目录，不用输入，从 `curl.exe` 开始输入。

在 PowerShell 里**一定要写 `curl.exe`**，只写 `curl` 的话，Windows PowerShell 5.1 会把它当成自己的 `Invoke-WebRequest` 命令，输出格式完全不同。

```
PS D:\wecom-study> curl.exe -s -i "https://qyapi.weixin.qq.com/cgi-bin/gettoken?corpid=ww1234567890abcdef&corpsecret=abc"
```

| 参数 | 作用 |
|---|---|
| `-s` | 不显示下载进度条 |
| `-i` | 把状态码和响应头也打印出来，不只是正文 |
| 地址两边的双引号 | 地址里有 `&`，不加引号 PowerShell 会把 `&` 当成命令符号 |

### 运行结果（✅ 真实服务器）

```
HTTP/2 200 
date: Wed, 16 Dec 2026 15:54:53 GMT
content-type: application/json; charset=UTF-8
content-length: 169
server: Wwebsvr
error-code: 40013
error-msg: invalid corpid, hint: [1797436493609110918329090], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=40013
x-w-no: 4

{"errcode":40013,"errmsg":"invalid corpid, hint: [1797436493609110918329090], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

这是在 Linux 沙箱里用 curl 实测的输出。⚠️ Windows 上的 `curl.exe` 输出格式相同，第一行可能是 `HTTP/1.1 200 OK`（取决于 curl 版本），时间、hint、IP 每次都不一样，Windows 上的运行未实机验证。

### 拆解

| 部分 | 内容 | 说明 |
|---|---|---|
| 第 1 行 | `HTTP/2 200` | 状态码 200。请求送到了，接口存在 |
| `content-type` 行 | `application/json; charset=UTF-8` | 正文是 JSON |
| `error-code`、`error-msg` 行 | `40013` | 企业微信把错误码在响应头里也放了一份，正文里才是我们要读的 |
| 空行之后 | `{"errcode":40013,...}` | 正文。`errcode` 是 40013，不是 0，说明出错了 |

`errmsg` 由几段组成：

| 片段 | 意思 |
|---|---|
| `invalid corpid` | 出错原因：企业 ID 不合法（我们用的是假 ID） |
| `hint: [1797…]` | 这次请求的编号，找企业微信客服排查时用，每次不同 |
| `from ip: 44.201.86.56` | 企业微信看到的你的公网 IP（第 4 章会用到它） |
| `more info at https://…?e=40013` | 官方的错误码查询页，浏览器打开能看到解释 |

状态码是 200，errcode 却是 40013。这就是 1.4 说的「出错也是 200」，以后判断成功与否要看 errcode。

### 再问一次：带请求体的 POST

GET 没有请求体。再用 curl 发一个 POST，看看请求体放在哪里。在 `D:\wecom-study` 里新建一个文本文件 `body.json`，内容是：

```json
{"limit":10000}
```

然后运行（access_token 是随便写的 `abc123`）：

```
PS D:\wecom-study> curl.exe -s -X POST -H "Content-Type: application/json" -d "@body.json" "https://qyapi.weixin.qq.com/cgi-bin/user/list_id?access_token=abc123"
```

| 参数 | 作用 |
|---|---|
| `-X POST` | 方法用 POST |
| `-H "Content-Type: application/json"` | 告诉服务器请求体是 JSON |
| `-d "@body.json"` | 请求体从 `body.json` 文件读。直接在 PowerShell 里写 JSON 要处理引号转义，放进文件最省事 |

运行结果（✅ 真实服务器）：

```
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797436494378854102955317], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
```

40014 表示 access_token 不合法。服务器先检查凭证，凭证不对就不看请求体了。四个部分在这条命令里都出现了：方法 `POST`、地址 `…/user/list_id`、查询字符串 `?access_token=abc123`、请求体 `{"limit":10000}`。

## 1.7 第 1 步：用 C# 问一次

现在用 C# 做同样的事。

### 建项目

在 VS 2026 里：

1. 菜单「文件」→「新建」→「项目」。
2. 搜索「控制台应用」，选 C# 的那一个，点「下一步」。
3. 项目名称填 `Ch01Demo`，位置选 `D:\wecom-study`，点「下一步」。
4. 框架选「.NET 10.0」，「不使用顶级语句」**不要勾**，点「创建」。不勾时生成的 `Program.cs` 没有 `class Program` 和 `Main`，直接从上往下写代码，这种写法叫顶级语句，[第 5 章 5.4 节](第05章-第一次调用：取得access_token.md)细讲。

⚠️ 以上 VS 界面操作未实机验证（沙箱里没有 VS）。也可以用命令行建项目，效果一样：

```
PS D:\wecom-study> dotnet new console -n Ch01Demo
```

命令会在 `D:\wecom-study` 下建一个 `Ch01Demo` 文件夹，`Program.cs` 就在里面。后面运行时要先 `cd Ch01Demo` 进入这个文件夹。

### 代码

把 `Program.cs` 的内容整个替换成下面的代码。企业 ID 和 Secret 保持假值不用改，这一章要看的就是假值换来的报错：

```csharp
// Ch01Demo\Program.cs（第 1 步：发一个请求，看企业微信怎么回答）
string corpId = "ww1234567890abcdef";   // 假的企业 ID，第 3 章以后换成你自己的
string syncSecret = "通讯录同步的Secret"; // 假的 Secret，这一章不需要真的

var http = new HttpClient();

// ① 拼出请求地址：? 前面是接口地址，? 后面是查询字符串，参数之间用 & 隔开
string url = $"https://qyapi.weixin.qq.com/cgi-bin/gettoken?corpid={corpId}&corpsecret={syncSecret}";
Console.WriteLine($"问：GET {url}");

// ② 发出 GET 请求，等服务器回答。回答的正文是一段 JSON 文本，先原样打印
string body = await http.GetStringAsync(url);
Console.WriteLine($"答：{body}");
```

### 运行

在 VS 里按 `Ctrl+F5`（开始执行，不调试）。用命令行的话：

```
PS D:\wecom-study\Ch01Demo> dotnet run
```

### 运行结果（✅ 真实服务器）

```
问：GET https://qyapi.weixin.qq.com/cgi-bin/gettoken?corpid=ww1234567890abcdef&corpsecret=通讯录同步的Secret
答：{"errcode":40013,"errmsg":"invalid corpid, hint: [1797436381414940681021444], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

和 curl 的结果一样：企业 ID 是假的，服务器回答 40013。

### 如果企业 ID 和 Secret 是对的，回答是什么样

同一个程序连**模拟接口**（按官方文档格式返回数据的本地服务，见 README「怎样验证的」）运行，模拟接口把示例企业的 ID 当成正确的，输出是：

```
问：GET http://127.0.0.1:18110/cgi-bin/gettoken?corpid=ww1234567890abcdef&corpsecret=通讯录同步的Secret
答：{"errcode": 0, "errmsg": "ok", "access_token": "MOCK_ACCESS_TOKEN_0001_0123456789abcdef", "expires_in": 7200}
```

errcode 是 0，多了 `access_token` 和 `expires_in` 两个字段。⚠️ 真实企业的成功输出未实机验证，格式和这里相同，access_token 是一长串随机字符。

### 拆解

| 代码 | 作用 |
|---|---|
| `new HttpClient()` | .NET 自带的 HTTP 客户端，负责发请求、收回答。不需要装任何 NuGet 包 |
| `$"…gettoken?corpid={corpId}&corpsecret={syncSecret}"` | 用字符串插值拼出地址和查询字符串，和你拼 SQL 语句的写法很像 |
| `http.GetStringAsync(url)` | 方法是 GET，把回答的正文当成字符串返回 |
| `await` | 等服务器回答。网络请求要花时间（几十到几百毫秒），`await` 让程序等结果回来再往下走 |

模拟接口记录下来的请求是这样的：

```
GET /cgi-bin/gettoken?corpid=ww1234567890abcdef&corpsecret=%E9%80%9A%E8%AE%AF%E5%BD%95%E5%90%8C%E6%AD%A5%E7%9A%84Secret
```

查询字符串里的中文被 `HttpClient` 自动编码成了 `%E9%80%9A…`（URL 编码，把中文和特殊字符变成 `%` 加十六进制的形式）。真实的 Secret 只有英文字母、数字和少数符号，不受影响。

## 1.8 第 2 步：把回答拆开看

`GetStringAsync` 只给正文。换成 `GetAsync`，能拿到整个回答，看清 1.4 说的三个部分。

`Program.cs` 整个替换成：

```csharp
// Ch01Demo\Program.cs（第 2 步：把回答拆开看）
string corpId = "ww1234567890abcdef";   // 假的企业 ID
string syncSecret = "通讯录同步的Secret"; // 假的 Secret

var http = new HttpClient();
string url = $"https://qyapi.weixin.qq.com/cgi-bin/gettoken?corpid={corpId}&corpsecret={syncSecret}";

// ① GetAsync 返回整个回答（HttpResponseMessage），不只是正文
var resp = await http.GetAsync(url);

// ② 状态码：HTTP 这一层有没有送到。注意企业微信报错时这里通常也是 200
Console.WriteLine($"状态码：{(int)resp.StatusCode} {resp.StatusCode}");

// ③ 响应头里的内容类型：告诉你正文是什么格式
Console.WriteLine($"内容类型：{resp.Content.Headers.ContentType}");

// ④ 正文：真正的结果在这里，errcode 是 0 才表示成功
string body = await resp.Content.ReadAsStringAsync();
Console.WriteLine($"正文：{body}");
```

### 运行结果（✅ 真实服务器）

```
状态码：200 OK
内容类型：application/json; charset=UTF-8
正文：{"errcode":40013,"errmsg":"invalid corpid, hint: [1797436383192272697160888], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

### 拆解

| 代码 | 作用 |
|---|---|
| `http.GetAsync(url)` | 返回 `HttpResponseMessage`，就是整个回答 |
| `(int)resp.StatusCode` | 状态码的数字。`StatusCode` 是枚举，直接输出是 `OK`，转成 `int` 是 `200` |
| `resp.Content.Headers.ContentType` | 响应头里的内容类型 |
| `resp.Content.ReadAsStringAsync()` | 把正文读成字符串 |

输出证明了一件事：**状态码 200，但业务是失败的**。如果你只判断 `resp.IsSuccessStatusCode`，会以为调用成功了。第 6 章开始，程序会把正文解析成 JSON 再取 `errcode`。

## 1.9 改坏一处试试

### 改坏 1：接口名拼错

把第 1 步程序地址里的 `gettoken` 写成 `gettokn`：

```csharp
string url = $"https://qyapi.weixin.qq.com/cgi-bin/gettokn?corpid={corpId}&corpsecret={syncSecret}";
```

运行结果（✅ 真实服务器）：

```
问：GET https://qyapi.weixin.qq.com/cgi-bin/gettokn?corpid=ww1234567890abcdef&corpsecret=通讯录同步的Secret
Unhandled exception. System.Net.Http.HttpRequestException: Response status code does not indicate success: 404 (Not Found).
   at System.Net.Http.HttpResponseMessage.EnsureSuccessStatusCode()
   at System.Net.Http.HttpClient.GetStringAsyncCore(HttpRequestMessage request, CancellationToken cancellationToken)
   at Program.<Main>$(String[] args) in /tmp/wecomrun.OiwE/Program.cs:line 12
   at Program.<Main>(String[] args)
```

堆栈里的 `/tmp/wecomrun.OiwE/Program.cs` 是写书时沙箱里的路径，在你的电脑上显示的是你自己的项目路径。

接口不存在时，服务器回的是状态码 404，没有 JSON。`GetStringAsync` 遇到不是 2xx 的状态码会直接抛异常。

同样的改法用在第 2 步的程序上，`GetAsync` 不抛异常，输出（✅ 真实服务器）：

```
状态码：404 NotFound
内容类型：
正文：
```

正文是空的，连 errcode 都没有。所以有两类错误：

| 错误类型 | 状态码 | 正文 | 例子 |
|---|---|---|---|
| HTTP 层的错 | 404 等 | 没有 JSON | 地址拼错 |
| 业务层的错 | 200 | JSON，errcode 不是 0 | 企业 ID 不对 |

### 改坏 2：少传一个参数

把查询字符串里的 `corpid=…&` 整个删掉，只留 `corpsecret`。这个改法就是本章的练习 1，结果放在文末参考答案里，先自己试。

### 改坏 3：把 https 写成 http

把地址开头的 `https://` 改成 `http://`。用 curl 实测（✅ 真实服务器）：

```
PS D:\wecom-study> curl.exe -s -i "http://qyapi.weixin.qq.com/cgi-bin/gettoken?corpid=ww1234567890abcdef&corpsecret=abc"
HTTP/1.1 301 Moved Permanently
Date: Wed, 16 Dec 2026 15:52:26 GMT
Content-Type: text/html
Content-Length: 164
Connection: keep-alive
Server: Wwebsvr
Location: https://qyapi.weixin.qq.com/cgi-bin/gettoken?corpid=ww1234567890abcdef&corpsecret=abc
X-W-No: 6

<html>
<head><title>301 Moved Permanently</title></head>
…
```

（末尾几行 HTML 省略。）服务器回 301，让你改用 https 地址。`HttpClient` 默认会自动跟着跳过去，所以 C# 程序表面上照常拿到 40013。但第一次请求是用不加密的 http 发出去的，**Secret 已经明文走过一遍网络**。地址一律写 `https://`。

## 1.10 出错了怎么办

| 现象 | 原因 | 处理办法 | 实测 |
|---|---|---|---|
| errcode 40013，`invalid corpid` | 企业 ID 不对 | 第 3 章教你在后台找到正确的企业 ID | ✅ 真实服务器 |
| errcode 41002，`corpid missing` | 查询字符串里没有 corpid | 检查参数名拼写和 `&` | ✅ 真实服务器 |
| errcode 41004，`corpsecret missing` | 查询字符串里没有 corpsecret | 同上 | ✅ 真实服务器 |
| errcode 40014，`invalid access_token` | access_token 不对 | 第 5 章取得真实的 access_token | ✅ 真实服务器 |
| 状态码 404，正文为空 | 接口地址拼错 | 对照官方文档检查地址 | ✅ 真实服务器 |
| `HttpRequestException`，提示无法连接（`Connection refused`）、找不到主机（`Name or service not known`） | 电脑上不了网、域名写错，或公司防火墙拦了 `qyapi.weixin.qq.com` | 浏览器打开 `https://qyapi.weixin.qq.com/cgi-bin/gettoken` 试试，能看到一段 JSON 就说明网络通（第 11 章） | ✅ 第 11 章沙箱实测（Linux 原文）；⚠️ Windows 上的原文未实机验证 |

完整的错误码列表见官方文档 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)。也可以直接打开 errmsg 末尾的 `more info at` 链接。

---

## 🧱 类比

一问一答很像**去银行柜台办业务**：

| 银行柜台 | 企业微信 API |
|---|---|
| 填一张业务单：办什么业务、账号、金额 | 拼一个请求：方法、地址、参数 |
| 递进窗口 | 发 HTTPS 请求 |
| 柜员递回一张回执 | 服务器回一段 JSON |
| 回执上盖「办理成功」或写「账号有误」 | errcode 是 0 或别的数字 |
| 窗口开着、柜员收了你的单子，不代表业务办成 | 状态码 200，不代表 errcode 是 0 |
| 柜员不记得你，每次都要出示证件 | 每次调用都要带 access_token |

用 SQL Server 对照也行：请求像执行一个存储过程，地址是存储过程名，查询字符串和请求体是参数，返回的 JSON 像存储过程的输出参数加结果集，errcode 像 `RETURN` 的返回值。

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 程序没报错，其实调用失败了 | 只看了状态码 200，没看 errcode | 每次都先看正文里的 errcode（1.8 节） |
| PowerShell 里 `curl` 的输出是一张属性表，不是 JSON | Windows PowerShell 5.1 把 `curl` 当成 `Invoke-WebRequest` 的别名（PowerShell 7 已去掉这个别名） | 写成 `curl.exe` |
| PowerShell 报错，提示不允许使用与号（&）（⚠️ 报错原文未实机验证） | 地址里有 `&`，没加双引号 | 整个地址用双引号包起来 |
| 地址写成 `http://` 也能用 | 服务器 301 跳转到了 https，`HttpClient` 自动跟随 | 一律写 `https://`，否则第一次请求是明文 |

## 🎯 动手练习

### 练习 1：少传一个参数

把第 1 步的程序改成只传 `corpsecret`、不传 `corpid`，看真实服务器怎么回答。

**验收标准**：

- 程序输出的「问」那一行里没有 `corpid`；
- 「答」那一行的 errcode 不是 40013，而是另一个错误码，并且你能从 errmsg 读出它的意思。

### 练习 2：打印全部响应头

把第 2 步的程序改成输出状态码以后，逐行输出全部响应头（`名称: 值`）。

**验收标准**：

- 输出里能找到 `Content-Type: application/json; charset=UTF-8`；
- 输出里能找到企业微信放在响应头里的错误码那一行。

提示：响应头分在 `resp.Headers` 和 `resp.Content.Headers` 两个地方，两个都要遍历。

卡住了看文末参考答案。

## 📌 一句话总结

程序发请求、服务器回 JSON；状态码 200 不等于成功，要看 errcode。

## 下一章

请求里的 corpid、corpsecret 是什么？为什么换来一个 access_token 以后才能调别的接口？第 2 章讲这三个凭证。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：把地址里的 `corpid={corpId}&` 删掉，变量 `corpId` 也用不到了，一起删。

```csharp
// Ch01Demo\Program.cs（练习 1 参考答案：查询字符串里少一个参数）
string syncSecret = "通讯录同步的Secret"; // 假的 Secret

var http = new HttpClient();

// 故意不写 corpid 参数，只留 corpsecret
string url = $"https://qyapi.weixin.qq.com/cgi-bin/gettoken?corpsecret={syncSecret}";
Console.WriteLine($"问：GET {url}");

string body = await http.GetStringAsync(url);
Console.WriteLine($"答：{body}");
```

运行结果（✅ 真实服务器）：

```
问：GET https://qyapi.weixin.qq.com/cgi-bin/gettoken?corpsecret=通讯录同步的Secret
答：{"errcode":41002,"errmsg":"corpid missing, hint: [1797436386378850262809958], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=41002"}
```

41002 是 `corpid missing`：缺少 corpid 参数。服务器先检查参数齐不齐，再检查参数对不对。顺带一提，两个参数都不传时实测返回的是 41004 `corpsecret missing`。

### 练习 2 参考答案

思路：`resp.Headers` 和 `resp.Content.Headers` 都可以 `foreach`，每一项的 `Key` 是名称，`Value` 是值的集合（一个头可以有多个值），用 `string.Join` 连起来。

```csharp
// Ch01Demo\Program.cs（练习 2 参考答案：打印全部响应头）
string corpId = "ww1234567890abcdef";   // 假的企业 ID
string syncSecret = "通讯录同步的Secret"; // 假的 Secret

var http = new HttpClient();
string url = $"https://qyapi.weixin.qq.com/cgi-bin/gettoken?corpid={corpId}&corpsecret={syncSecret}";
var resp = await http.GetAsync(url);

Console.WriteLine($"状态码：{(int)resp.StatusCode}");

// 响应头分两处放：resp.Headers 是通用的头，resp.Content.Headers 是描述正文的头（内容类型、长度）
foreach (var h in resp.Headers)
    Console.WriteLine($"{h.Key}: {string.Join(", ", h.Value)}");
foreach (var h in resp.Content.Headers)
    Console.WriteLine($"{h.Key}: {string.Join(", ", h.Value)}");
```

运行结果（✅ 真实服务器）：

```
状态码：200
Date: Wed, 16 Dec 2026 15:53:08 GMT
Connection: keep-alive
Server: Wwebsvr
Error-Code: 40013
Error-Msg: invalid corpid, hint: [1797436388593752525189283], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=40013
X-W-No: 5
Content-Type: application/json; charset=UTF-8
Content-Length: 169
```

`Error-Code: 40013` 就是企业微信放在响应头里的错误码。本书不读响应头，只读正文里的 errcode：正文里还有成功时的业务数据，读一处就够了。
