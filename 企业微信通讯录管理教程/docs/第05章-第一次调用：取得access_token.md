# 第 5 章 第一次调用：取得 access_token

## 这一章解决什么问题

第 3、4、4A 章你在管理后台拿到了两个 Secret，也配好了两处企业可信IP。这一章写第一个程序：在 VS 2026 里建一个控制台项目，调 `gettoken` 接口，用企业 ID 和 Secret 换回 access_token。后面每一章的程序开头都是这几行代码。

## 开始之前

- 前面几章你已经会了：
  - 第 2 章：corpid、Secret、access_token 三个凭证各是什么；
  - 第 3 章：在管理后台开启「通讯录同步」，复制企业 ID 和通讯录同步的 Secret；
  - 第 4 章：把电脑的公网 IP 加进**企业可信IP**（[第 4 章](第04章-后台准备二：配置企业可信IP.md)）。没配的话，这一章的程序在真实企业上会收到 60020；
  - 第 4A 章：建了一个自建应用，取得自建应用的 Secret，也给它配了可信 IP（[第 4A 章](第04A章-后台准备三：创建自建应用并取得Secret.md)）。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：40 分钟。
- 关于 Secret：本章示例为了简单只用一个 Secret，就是通讯录同步的 Secret，换来的是通讯录同步的 token；在真实企业里读成员详情（`user/get`）要用[第 4A 章](第04A章-后台准备三：创建自建应用并取得Secret.md)的自建应用 Secret。

本章的新概念有两个：**access_token 的有效期**、**顶级语句**（top-level statements，不写 `class Program` 和 `Main`，直接写代码）。`HttpClient` 和 `JsonNode` 这一章只用不细讲，每行都有注释，第 6 章再讲清楚。

---

## 5.1 这个接口是做什么的

**白话定义**：`gettoken`（获取 access_token）把企业 ID 和 Secret 交给企业微信，换回一个有效期 2 小时的调用凭证 access_token。之后调通讯录的任何接口，网址里都带 access_token，不再带 Secret。

**用在什么场景**：

| 场景 | 说明 |
|---|---|
| 程序要调企业微信的任何接口 | 第一步都是取 access_token。本教程每个程序开头都调一次 |
| 检查企业 ID、Secret、可信IP 有没有配对 | `gettoken` 是最简单的接口，三项里有一项不对就会报错，适合用来做「连通测试」 |

**什么时候不该用它**：

| 情况 | 应该怎么做 |
|---|---|
| 程序里每调一个接口都先调一次 `gettoken` | 一个程序开头取一次，后面一直用同一个 token。官方文档说频繁调用 `gettoken` 会被拦截 |
| 想把 access_token 交给网页前端，让浏览器直接调接口 | 官方文档要求 access_token 只保存在服务器后台，不能返回给前端 |
| 用某个自建应用的 Secret 取 token，再去新增、修改、删除成员 | 换来的 token 只有那个应用的权限，自建应用只能读通讯录。写通讯录要用「通讯录同步」的 Secret（第 3 章）；读成员详情反过来要用自建应用的 Secret（第 14 章） |

## 5.2 原理：一问一答，换一张有时效的通行证

![gettoken 的请求和返回](images/ch05-01-gettoken一问一答.png)

`gettoken` 是一个 GET 请求，参数都在网址里。企业微信服务器核对三件事：企业 ID 存不存在、Secret 对不对、请求是不是从可信IP发来的。都对了，返回 access_token 和它的有效秒数。

整个程序的执行过程：

```mermaid
graph TB
    A["程序启动"] --> B["拼出 gettoken 网址<br/>带上 corpid 和 corpsecret"]
    B --> C["HttpClient 发 GET 请求"]
    C --> D["企业微信服务器核对<br/>企业 ID、Secret、IP"]
    D --> E["返回 JSON"]
    E --> F{"errcode 是 0 吗"}
    F -- 是 --> G["取出 access_token<br/>和 expires_in"]
    F -- 不是 --> H["打印错误后结束"]
```

为什么不直接用 Secret 调接口，第 2 章讲过：Secret 长期有效，泄露了就要去后台重新生成；access_token 2 小时后自动作废，就算被人看到，危害也有限。所以 Secret 只在 `gettoken` 这一个请求里出现。

![access_token 的有效期](images/ch05-02-token有效期.png)

本教程的程序都是运行几秒就结束的控制台程序，开头取一次 token 就够用，不需要考虑过期。程序要长时间运行时怎么处理过期，见第 10 章。

## 5.3 接口的原始格式

### 请求

```
GET https://qyapi.weixin.qq.com/cgi-bin/gettoken?corpid=ID&corpsecret=SECRET
```

没有请求体。

| 参数 | 位置 | 必填 | 说明 |
|---|---|---|---|
| corpid | 网址 | 是 | 企业 ID，在管理后台「我的企业」页面最下方 |
| corpsecret | 网址 | 是 | 通讯录同步的 Secret 或某个自建应用的 Secret。本章用「通讯录同步」的 Secret |

注意参数名是 `corpsecret`，不是 `syncSecret`。

**权限**：每个应用有自己的 Secret，换来的 access_token 只有这个应用的权限。用通讯录同步的 Secret 换来的 token 能读 ID 列表、能写通讯录；读成员和部门详情要用自建应用的 Secret（第 2 章 2.4、第 14 章）。哪一章用哪个 Secret，见第 3 章 3.4 的表。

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
| errcode | 数字 | 0 表示成功，其他值表示出错（第 9 章） |
| errmsg | 字符串 | 错误说明，成功时是 `ok` |
| access_token | 字符串 | 调用凭证。官方文档说最长 512 字节，保存它的地方（比如数据库字段）至少留 512 字节 |
| expires_in | 数字 | 凭证还能用多少秒，正常是 7200（2 小时） |

出错时只有 `errcode` 和 `errmsg` 两个字段，没有 `access_token` 和 `expires_in`。

格式依据官方文档 [获取access_token](https://developer.work.weixin.qq.com/document/path/91039)（内容已转述）。文档还提到：企业微信可能出于运营需要提前让 access_token 失效，程序要能在失效时重新获取（第 10 章）。

## 5.4 建项目

### 在 VS 2026 里建

1. 打开 VS 2026，在启动窗口点「创建新项目」。已经打开了 VS 的话，用菜单「文件」→「新建」→「项目」。
2. 在搜索框输入「控制台」，选标着 **C#** 的「控制台应用」（不要选「控制台应用 (.NET Framework)」），点「下一步」。
3. 项目名称填 `Ch05Demo`，位置选 `D:\wecom-study`，点「下一步」。
4. 框架选「.NET 10.0」，「不使用顶级语句」**不要勾**，点「创建」。

⚠️ 以上 VS 界面操作未实机验证（沙箱里没有 VS），菜单和选项的文字以你看到的界面为准。

第 4 步的「不使用顶级语句」不勾，生成的 `Program.cs` 只有一行 `Console.WriteLine("Hello, World!");`，没有 `class Program` 和 `static void Main`。这就是**顶级语句**：编译器自动替你生成 `Main` 方法，文件里的代码从上到下就是 `Main` 的内容。本教程所有程序都这样写，读起来短。

### 用命令行建（效果一样）

装好 .NET 10 SDK 以后，打开 PowerShell：

```
PS D:\wecom-study> dotnet new console -n Ch05Demo
PS D:\wecom-study> cd Ch05Demo
```

`-n Ch05Demo` 是项目名，命令会建一个同名文件夹，里面有 `Ch05Demo.csproj` 和 `Program.cs`。生成的 `Ch05Demo.csproj` 是这样的（沙箱里用 .NET 10 SDK 10.0.405 实测生成）：

```xml
﻿<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>

</Project>
```

| 设置 | 意思 |
|---|---|
| `TargetFramework` 是 `net10.0` | 用 .NET 10 |
| `ImplicitUsings` 是 `enable` | 自动加上常用的 `using`（`System`、`System.Net.Http` 等），所以代码里不用写 `using System;` |
| `Nullable` 是 `enable` | 打开可空检查，编译器会提醒「这里可能是 null」。代码里的 `!` 就是告诉编译器「这里我确定不是 null」（第 6 章讲） |

## 5.5 代码

把 `Program.cs` 的内容整个替换成下面的代码，再把企业 ID 和 Secret 换成你自己的：

```csharp
// Ch05Demo\Program.cs（第 1 步：取得 access_token）
using System.Net.Http.Json;      // GetFromJsonAsync 在这个命名空间里（第 7 章讲为什么）
using System.Text.Json.Nodes;    // JsonNode 在这个命名空间里

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 3 章）
string syncSecret = "通讯录同步的Secret"; // 换成「通讯录同步」的 Secret（第 3 章）

// 所有接口的地址都以这一段开头，末尾的 / 不能少（第 6 章讲原因）
var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// 发 GET 请求，把返回的 JSON 读成 JsonNode（第 6 章细讲）
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");

// 第一次调接口，先把返回的原始 JSON 整个打印出来
Console.WriteLine(syncJson!.ToJsonString());

// errcode 不是 0 说明出错了，上一行已经打印出错误内容，直接结束（第 9 章细讲）
if ((int)syncJson["errcode"]! != 0) return;

string syncToken = (string)syncJson["access_token"]!; // 调用凭证，后面每个接口都要带上它
int expiresIn = (int)syncJson["expires_in"]!;        // 有效秒数，正常是 7200

Console.WriteLine($"access_token：{syncToken}");
Console.WriteLine($"有效期：{expiresIn} 秒");
```

### 运行

在 VS 里按 `Ctrl+F5`（开始执行，不调试）。用命令行的话：

```
PS D:\wecom-study\Ch05Demo> dotnet run
```

### 运行结果

模拟接口实测输出（模拟接口按官方文档的格式返回，token 是假的）：

```
{"errcode":0,"errmsg":"ok","access_token":"MOCK_ACCESS_TOKEN_0001_0123456789abcdef","expires_in":7200}
access_token：MOCK_ACCESS_TOKEN_0001_0123456789abcdef
有效期：7200 秒
```

⚠️ 真实企业的成功输出未实机验证。连你自己企业的真实服务器时，access_token 是一长串字母数字，格式同上。

用代码里的示例企业 ID `ww1234567890abcdef` 直接连真实服务器，实测返回（✅ 真实服务器）：

```
{"errcode":40013,"errmsg":"invalid corpid, hint: [1797436402614671161581987], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

这个企业 ID 是编的，企业微信找不到这家企业，返回 40013。`errcode` 不是 0，程序打印完就结束了，没有往下取 `access_token`。你换成自己的企业 ID 和 Secret 后，看到的应该是成功的输出。`hint` 是每次请求不同的编号，`from ip` 是发请求的电脑的公网 IP。

### 拆解

| 代码 | 作用 |
|---|---|
| `using System.Net.Http.Json;` | `GetFromJsonAsync` 定义在这个命名空间里。`ImplicitUsings` 不会自动加它，要自己写（第 7 章讲为什么少了它会编译不过） |
| `BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/")` | 所有接口共用的开头只写一次，后面只写 `gettoken?…`。末尾的 `/` 不能少，第 6 章实测少了会怎样 |
| `$"gettoken?corpid={corpId}&corpsecret={syncSecret}"` | 用字符串插值把企业 ID 和 Secret 拼进网址 |
| `await http.GetFromJsonAsync<JsonNode>(…)` | 发 GET 请求，把返回的 JSON 文本读成 `JsonNode`，可以按字段名取值。`await` 表示等请求完成再往下走 |
| `syncJson!.ToJsonString()` | 把整个返回原样打印出来。第一次调接口时先看原始 JSON |
| `(int)syncJson["errcode"]!` | 按字段名取 `errcode`，转成 `int` 和 0 比较 |
| `(string)syncJson["access_token"]!` | 取出 token，转成 C# 字符串 |
| `(int)syncJson["expires_in"]!` | 取出有效秒数，转成 `int` |

`await` 能直接写在顶级语句里，因为编译器生成的是 `async Task Main`，不需要你自己写 `async`。

## 5.6 改坏一处试试

### 改坏 1：企业 ID 写错

把企业 ID 开头的 `ww` 写成 `wx`（微信公众号的 AppID 是 `wx` 开头，复制时容易拿错）：

```csharp
string corpId = "wx1234567890abcdef";
```

模拟接口实测输出：

```
{"errcode":40013,"errmsg":"invalid corpid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

真实服务器对任何不存在的企业 ID 都返回 40013，5.5 节已经实测过（✅ 真实服务器）。看到 40013，就回管理后台「我的企业」页面重新复制企业 ID。

### 改坏 2：corpsecret 参数名写错

把网址里的 `corpsecret=` 少写一个字母，写成 `corpsecre=`：

```csharp
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecre={syncSecret}");
```

模拟接口实测输出：

```
{"errcode":41004,"errmsg":"corpsecret missing, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=41004"}
```

真实服务器实测（✅ 真实服务器）：

```
{"errcode":41004,"errmsg":"corpsecret missing, hint: [1797436424358772440928427], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=41004"}
```

企业微信不认识 `corpsecre` 这个参数，就当作没传 Secret，返回 41004「缺少secret参数」。注意真实服务器这次没有报 40013：示例企业 ID 是假的，但它**先检查参数齐不齐，再检查企业 ID 对不对**。所以看到 41004，先检查网址的拼写，不要去怀疑 Secret 的内容。

### 改坏 3：地址少了 cgi-bin

把 BaseAddress 写成 `https://qyapi.weixin.qq.com/`，漏掉 `cgi-bin/`：

```csharp
var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/") };
```

连真实服务器实测（✅ 真实服务器）：

```
Unhandled exception. System.Net.Http.HttpRequestException: Response status code does not indicate success: 403 (Forbidden).
   at System.Net.Http.HttpResponseMessage.EnsureSuccessStatusCode()
   at System.Net.Http.Json.HttpClientJsonExtensions.<FromJsonAsyncCore>g__Core|12_0[TValue,TJsonOptions](HttpClient client, Task`1 responseTask, Boolean usingResponseHeadersRead, CancellationTokenSource linkedCTS, Func`4 deserializeMethod, TJsonOptions jsonOptions, CancellationToken cancellationToken)
   at Program.<Main>$(String[] args) in /tmp/wecomrun.ckbK/Program.cs:line 12
   at Program.<Main>(String[] args)
```

这次连 JSON 都没有。`https://qyapi.weixin.qq.com/gettoken` 这个地址不是接口，服务器返回 HTTP 403 和一个 HTML 页面（用 curl 实测，页面标题是 `403 Forbidden`）。`GetFromJsonAsync` 发现 HTTP 状态码不是 2xx，直接抛出 `HttpRequestException`，程序崩溃退出。

| 现象 | 说明问题出在哪 |
|---|---|
| 返回 JSON，`errcode` 不是 0 | 请求到了接口，是参数或凭证不对（改坏 1、2） |
| 抛出 `HttpRequestException`，状态码 403 或 404 | 请求没到接口，先检查地址（改坏 3） |

网络断开、超时等异常怎样捕获，见第 11 章。

## 5.7 出错了怎么办

| errcode | errmsg（开头部分） | 原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40013 | invalid corpid | 企业 ID 不对 | 到管理后台「我的企业」页面最下方重新复制 | ✅ 真实服务器 |
| 41002 | corpid missing | 网址里没有 `corpid` 参数（参数名拼错） | 检查 `?corpid=` 的拼写 | ✅ 真实服务器（curl 不带 corpid） |
| 41004 | corpsecret missing | 网址里没有 `corpsecret` 参数（参数名拼错，或 Secret 是空字符串） | 检查 `&corpsecret=` 的拼写，确认 Secret 变量有值 | ✅ 真实服务器 |
| 40001 | invalid credential | Secret 不对，比如复制时多了空格或少了字符 | 重新复制通讯录同步的 Secret | ⚠️ 未实测 |
| 40091 | （未实测） | 官方错误码说明是「secret不合法」，可能用了别的企业的 Secret | 确认 Secret 和企业 ID 是同一个企业的 | ⚠️ 未实测 |
| 60020 | not allow to access from your ip | 电脑的公网 IP 不在企业可信IP里 | 按第 4 章添加 IP | ⚠️ 未实测 |
| （HTTP 403） | 不是 JSON | 地址写错，比如少了 `cgi-bin/` | 检查 BaseAddress | ✅ 真实服务器 |

40001、40091、60020 需要真实企业才能触发，按官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313) 整理（内容已转述），没有实测，`errmsg` 的确切文字以你看到的为准。

---

## 🧱 类比

access_token 很像 SQL Server 的**登录会话**：

| 企业微信 | SQL Server |
|---|---|
| 企业 ID + Secret | 连接字符串里的用户名 + 密码 |
| 调 `gettoken` 拿 access_token | `SqlConnection.Open()` 登录，建立会话 |
| 后面的接口带 access_token | 同一个连接上执行多条 SQL，不用每条都再发密码 |
| 7200 秒后过期 | 连接空闲太久被服务器断开，要重新 `Open()` |

不同的地方：数据库连接是一直连着的，access_token 只是一个字符串，每次请求都在网址里带上它，请求之间没有连接。

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 返回 41004，但 Secret 明明复制对了 | 参数名写成了 `syncSecret` 或拼错了，真实服务器先检查参数齐不齐 | 参数名是 `corpsecret`（改坏 2） |
| 程序崩溃，提示 403 (Forbidden) | 地址里少了 `cgi-bin/`，请求没到接口 | BaseAddress 写 `https://qyapi.weixin.qq.com/cgi-bin/`（改坏 3） |
| token 能取到，调新增、修改成员等写接口却报 48002 无权限 | 用的是自建应用的 Secret，它只能读 | 写操作换成「通讯录同步」的 Secret |
| 把代码发给同事或传到代码仓库后，Secret 泄露了 | Secret 直接写在 `Program.cs` 里 | 到后台重新生成 Secret；以后从环境变量读（练习 2） |

## 🎯 动手练习

### 练习 1：算出 token 什么时候过期

在本章代码的基础上改，输出 access_token 的长度、获取时间和过期时间，时间格式是 `yyyy-MM-dd HH:mm:ss`。

**验收标准**：

- 输出三行：`access_token 长度：N 个字符`、`获取时间：…`、`过期时间：…`；
- 过期时间正好比获取时间晚 2 小时（`expires_in` 是 7200 时）；
- 过期时间是用 `expires_in` 算出来的，不是写死的 2 小时。

### 练习 2：Secret 不写在代码里

把 Secret 改成从环境变量 `WECOM_SECRET` 读取。没设置这个环境变量时，输出 `没有找到环境变量 WECOM_SECRET，请先设置通讯录同步的 Secret` 后结束。

**验收标准**：

- 代码里搜不到 Secret 的内容；
- 没设置环境变量时，输出上面那句提示，不发请求；
- 设置环境变量后，输出 access_token 和有效期。

提示：读环境变量用 `Environment.GetEnvironmentVariable("WECOM_SECRET")`。

卡住了看文末参考答案。

## 📌 一句话总结

用企业 ID 和 Secret 调 `gettoken`，换回 2 小时有效的 access_token。

## 下一章

这一章的 `GetFromJsonAsync`、`JsonNode`、`(int)`、`!` 都只用没讲。第 6 章细讲怎样发 GET 请求、怎样按字段名从 JSON 里取值。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：`expires_in` 是「从现在起还能用多少秒」，在发请求前记下当前时间，加上这个秒数就是过期时间。`{requestTime:yyyy-MM-dd HH:mm:ss}` 是在字符串插值里带格式（第 2 章 2.7 节）。

```csharp
// Ch05Demo\Program.cs（练习 1 参考答案：算出 access_token 什么时候过期）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 换成「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// 记下发请求的时刻。过期时间从企业微信发出 token 时开始算，用发请求前的时间更保守
DateTime requestTime = DateTime.Now;
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }

string syncToken = (string)syncJson["access_token"]!;
int expiresIn = (int)syncJson["expires_in"]!;

// expires_in 是「从现在起还能用多少秒」，不是一个时刻，要自己加到当前时间上
DateTime expireTime = requestTime.AddSeconds(expiresIn);

Console.WriteLine($"access_token 长度：{syncToken.Length} 个字符");
Console.WriteLine($"获取时间：{requestTime:yyyy-MM-dd HH:mm:ss}");
Console.WriteLine($"过期时间：{expireTime:yyyy-MM-dd HH:mm:ss}");
```

模拟接口实测输出：

```
access_token 长度：39 个字符
获取时间：2026-12-16 15:54:00
过期时间：2026-12-16 17:54:00
```

时间以你运行时为准。模拟接口的 token 是 39 个字符，真实的 token 更长，所以保存时至少留 512 字节。

### 练习 2 参考答案

思路：`Environment.GetEnvironmentVariable` 读不到时返回 `null`，用 `string.IsNullOrEmpty` 同时排除 `null` 和空字符串。

```csharp
// Ch05Demo\Program.cs（练习 2 参考答案：Secret 从环境变量读取，不写在代码里）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 企业 ID 不算机密，可以写在代码里

// 环境变量没设置时 GetEnvironmentVariable 返回 null，这时给出提示并结束
string? syncSecret = Environment.GetEnvironmentVariable("WECOM_SECRET");
if (string.IsNullOrEmpty(syncSecret))
{
    Console.WriteLine("没有找到环境变量 WECOM_SECRET，请先设置通讯录同步的 Secret");
    return;
}

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }

Console.WriteLine($"access_token：{(string)syncJson["access_token"]!}");
Console.WriteLine($"有效期：{(int)syncJson["expires_in"]!} 秒");
```

没设置环境变量时，模拟接口实测输出：

```
没有找到环境变量 WECOM_SECRET，请先设置通讯录同步的 Secret
```

设置环境变量后，模拟接口实测输出：

```
access_token：MOCK_ACCESS_TOKEN_0001_0123456789abcdef
有效期：7200 秒
```

在 Windows 上设置环境变量，可以在 PowerShell 里先设置再运行（只对这个窗口有效）：

```
PS D:\wecom-study\Ch05Demo> $env:WECOM_SECRET = "你的通讯录同步Secret"
PS D:\wecom-study\Ch05Demo> dotnet run
```

在 VS 里按 `Ctrl+F5` 运行时，可以在「项目」→「Ch05Demo 属性」→「调试」→「打开调试启动配置文件 UI」里添加环境变量（⚠️ 未实机验证，菜单文字以你的 VS 为准）。也可以在 Windows 的「系统属性」→「环境变量」里添加，添加后要重启 VS。
