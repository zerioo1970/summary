# 第 4 章 第一次调用：取得 access_token

## 这一章解决什么问题

第 2、3 章在后台准备好了企业 ID、「群通知助手」的 Secret、可见范围和可信 IP，也用 curl.exe 调过 `gettoken`。这一章把同一件事写成 C# 程序：在 VS 2026 里建一个控制台项目，调 `gettoken`，从返回的 JSON 里取出 access_token。

以后每一章的程序开头都是这几行代码。这一章把每一行讲清楚，后面就不再解释。

## 开始之前

- 前面几章你已经会了：
  - 第 1 章：程序发请求，服务器回 JSON，先看 errcode；
  - 第 2 章：corpid + Secret 只用来换 access_token；用的是「群通知助手」这个自建应用的 Secret；
  - 第 3 章：把电脑的公网 IP 加进了企业可信IP（[第 3 章](第03章-后台准备二：配置企业可信IP.md)）。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK（第 1 章「开始之前」的表）。
- 本章预计用时：50 分钟。

本章的新概念有三个：**access_token**、**`GetFromJsonAsync`**（发 GET 请求并把返回读成 JSON）、**`JsonNode`**（按字段名取值的 JSON 对象）。

---

## 4.1 gettoken 接口原始格式

**白话定义**：access_token（调用凭证）是企业微信发给你的程序的一张临时通行证。`gettoken`（获取 access_token）接口用企业 ID 和 Secret 换这张通行证，有效期 2 小时。之后调群聊的任何接口，地址里都带 access_token，不再带 Secret。

![gettoken：一次 GET 请求，换回一个 2 小时有效的 token](images/ch04-01-gettoken一问一答.png)

**用在什么场景**：

| 场景 | 说明 |
|---|---|
| 程序要调企业微信的任何接口 | 第一步都是取 access_token。本书每个程序开头调一次 |
| 检查企业 ID、Secret 有没有配对 | `gettoken` 是最简单的接口，适合做「连通测试」 |

**什么时候不该调它**：

| 情况 | 应该怎么做 |
|---|---|
| 每调一个业务接口之前都调一次 `gettoken` | 一个程序开头取一次，后面一直用同一个 token。官方说频繁调 `gettoken` 会被频率拦截 |
| 想把 token 交给网页前端，让浏览器直接调接口 | 官方要求 access_token 只保存在服务器后台，所有接口请求由后台发起 |
| Secret 报错后写个循环一直重试 | 官方 45009 的帮助里写着：Secret 错误多次会让同一个 IP 被禁用一小时。先查原因 |

### 请求

```
GET https://qyapi.weixin.qq.com/cgi-bin/gettoken?corpid=ID&corpsecret=SECRET
```

没有请求体，参数都在地址里。

| 参数 | 位置 | 必填 | 说明 |
|---|---|---|---|
| corpid | 地址 | 是 | 企业 ID（第 2 章 2.5 节） |
| corpsecret | 地址 | 是 | 应用的 Secret，本书用「群通知助手」的。应用必须是启用状态 |

参数名是 `corpsecret`，不是 `secret`。

**权限**：每个应用有独立的 Secret，换来的 access_token 只能这个应用用，只有这个应用的权限。

### 返回

```json
{
  "errcode": 0,
  "errmsg": "ok",
  "access_token": "accesstoken000001",
  "expires_in": 7200
}
```

| 字段 | JSON 类型 | 说明 |
|---|---|---|
| errcode | 数字 | 0 表示成功，其他值表示出错（第 6 章） |
| errmsg | 字符串 | 错误说明，成功时是 `ok` |
| access_token | 字符串 | 调用凭证。官方说最长 512 字节，存数据库时至少留 512 字节 |
| expires_in | 数字 | 凭证还能用多少秒，正常是 7200 |

出错时只有 `errcode` 和 `errmsg`，**没有** `access_token` 和 `expires_in`。

格式依据官方文档 [获取access_token](https://developer.work.weixin.qq.com/document/path/91039)（内容已转述）。

## 4.2 准备：在 VS 2026 建控制台项目

### 在 VS 2026 里建

1. 打开 VS 2026，在启动窗口点「创建新项目」。已经打开了 VS 的话，用菜单「文件」→「新建」→「项目」。
2. 搜索框输入「控制台」，选标着 **C#** 的「控制台应用」（不要选「控制台应用 (.NET Framework)」），点「下一步」。
3. 项目名称填 `Ch04Demo`，位置选 `D:\wecom-chat`，勾选「将解决方案和项目放在同一目录中」，点「下一步」。不勾的话，项目会建在 `D:\wecom-chat\Ch04Demo\Ch04Demo` 里，多一层文件夹，后面命令行里的目录就对不上了。
4. 框架选「.NET 10.0」，「不使用顶级语句」**不要勾**，点「创建」。

**看到什么算对**：右边的解决方案资源管理器里有 `Ch04Demo` 项目，`Program.cs` 只有一行 `Console.WriteLine("Hello, World!");`（上面可能还有一行 `// See https://aka.ms/new-console-template …` 注释）。按 `Ctrl+F5` 能看到一个黑窗口输出 `Hello, World!`。

⚠ 以上 VS 界面操作未实机验证（沙箱里没有 VS），菜单和选项的文字以你看到的为准。

`Program.cs` 里没有 `class Program`，也没有 `static void Main`，这叫**顶级语句**（top-level statements）：编译器替你生成 `Main` 方法，文件里的代码从上到下就是 `Main` 的内容。本书所有程序都这样写。

### 用命令行建（效果一样）

```
PS D:\wecom-chat> dotnet new console -n Ch04Demo
PS D:\wecom-chat> cd Ch04Demo
```

生成的 `Ch04Demo.csproj`（沙箱里用 .NET 10 SDK 10.0.405 实测生成）：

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
| `Nullable` 是 `enable` | 打开可空检查，编译器会提醒「这里可能是 null」。代码里的 `!` 和它有关（4.4 节） |

## 4.3 第 1 步：取 token 并打印

把 `Program.cs` 的内容整个替换成下面的代码，再把 `corpId`、`secret` 两行等号右边的值换成你的企业 ID 和 Secret：

```csharp
// Ch04Demo\Program.cs（第 1 步：用企业 ID 和 Secret 换 access_token）
using System.Net.Http.Json;      // GetFromJsonAsync 在这个命名空间里，ImplicitUsings 不会自动加
using System.Text.Json.Nodes;    // JsonNode 在这个命名空间里

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章 2.5 节）
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章 2.3 节）

// 所有接口的地址都以这一段开头。末尾的 / 不能少，否则 cgi-bin 会在拼地址时丢掉
var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// 发 GET 请求，把返回的 JSON 文本解析成 JsonNode，之后按字段名取值
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");

// 第一次调接口，先把服务器回的原始 JSON 整个打印出来看看
Console.WriteLine(tokenJson!.ToJsonString());

// errcode 不是 0 说明出错了。上一行已经打印了错误内容，直接结束程序（第 6 章细讲）
if ((int)tokenJson["errcode"]! != 0) return;

string token = (string)tokenJson["access_token"]!;   // 调用凭证，后面每个接口的地址里都要带上它
int expiresIn = (int)tokenJson["expires_in"]!;        // 有效秒数，正常是 7200，以返回值为准

Console.WriteLine($"access_token：{token}");
Console.WriteLine($"有效期：{expiresIn} 秒");
```

### 运行

在 VS 里按 `Ctrl+F5`（开始执行，不调试）。用命令行的话：

```
PS D:\wecom-chat\Ch04Demo> dotnet run
```

### 运行结果

连**模拟接口**（模拟接口实测，token 是假的）：

```
{"errcode":0,"errmsg":"ok","access_token":"MOCK_ACCESS_TOKEN_0001_0123456789abcdef","expires_in":7200}
access_token：MOCK_ACCESS_TOKEN_0001_0123456789abcdef
有效期：7200 秒
```

**看到什么算对**：第一行 errcode 是 0，后两行打印出 token 和 7200。⚠ 真实企业的成功输出未实机验证，换成你的企业 ID 和 Secret 后，token 是一长串没有规律的字符。

不改代码，直接用示例企业 ID 连**真实服务器**（✅ 真实服务器）：

```
{"errcode":40013,"errmsg":"invalid corpid, hint: [1797455084181142334293634], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

示例企业 ID 是编的，服务器回 40013。errcode 不是 0，程序打印完第一行就结束了，没有往下取 access_token。看到 40013，说明你还没把第一行换成自己的企业 ID。

模拟接口会把它收到的每个请求记下来（`SHOWMOCK=1` 实测，下面是记录的一行）。中文 Secret 在地址里被自动编码成了 `%E8%87%AA…`，这和 WebForm 里 `HttpUtility.UrlEncode` 的结果一样。真实的 Secret 一般是英文字母和数字，不会被编码（⚠ Secret 的字符范围官方没有写明）：

```
GET /cgi-bin/gettoken?corpid=ww1234567890abcdef&corpsecret=%E8%87%AA%E5%BB%BA%E5%BA%94%E7%94%A8%E7%9A%84Secret
```

### 拆解

| 代码 | 作用 |
|---|---|
| `using System.Net.Http.Json;` | `GetFromJsonAsync` 定义在这个命名空间里，`ImplicitUsings` 不会自动加，要自己写 |
| `using System.Text.Json.Nodes;` | `JsonNode` 定义在这里 |
| `new HttpClient { BaseAddress = … }` | 所有接口共用的地址开头只写一次，后面只写 `gettoken?…`。末尾的 `/` 不能少 |
| `$"gettoken?corpid={corpId}&corpsecret={secret}"` | 字符串插值，把企业 ID 和 Secret 拼进地址 |
| `await http.GetFromJsonAsync<JsonNode>(…)` | 发 GET 请求，把返回的 JSON 文本解析成 `JsonNode`。`await` 表示等请求完成再往下走 |
| `tokenJson!.ToJsonString()` | 把整个返回原样打印出来。第一次调接口时先看原始 JSON |
| `(int)tokenJson["errcode"]! != 0` | 按字段名取 errcode，转成 `int`，不是 0 就结束 |
| `(string)tokenJson["access_token"]!` | 取出 token，转成 C# 的字符串 |
| `(int)tokenJson["expires_in"]!` | 取出有效秒数 |

`await` 能直接写在顶级语句里，因为编译器生成的是 `async Task Main`。

`GetFromJsonAsync` 一个方法做了三件事：发请求、检查 HTTP 状态码、把返回的文本解析成 `JsonNode`。HTTP 状态码不是 2xx（比如地址写错得到 404）时，它不解析，直接抛 `HttpRequestException`（第 6 章）。

和你在 .NET Framework 里可能用过的写法对照：以前要 `HttpWebRequest` 发请求、`StreamReader` 读文本、再用 Newtonsoft.Json 的 `JObject.Parse` 解析，至少十行。现在一行，而且不用装第三方包。

## 4.4 第 2 步：JsonNode 怎么取值

`JsonNode` 像一个字典，按字段名取值；取出来的还是 JSON 节点，要转换一下才是 C# 的 `int`、`string`：

![JsonNode：按字段名取出节点，再转成 C# 的值](images/ch04-02-JsonNode按字段名取值.png)

下面的程序把几种写法放在一起，`Program.cs` 整个替换成：

```csharp
// Ch04Demo\Program.cs（第 2 步：JsonNode 的几种取值写法）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }

// ① 按字段名取出来的还是一个 JsonNode，不是 int。GetValueKind() 看它在 JSON 里是什么类型
JsonNode? errcodeNode = tokenJson["errcode"];
Console.WriteLine($"① errcode 在 JSON 里是：{errcodeNode!.GetValueKind()}，access_token 是：{tokenJson["access_token"]!.GetValueKind()}");

// ② 两种转成 int 的写法，结果一样。本书统一用第一种 (int)
int a = (int)tokenJson["errcode"]!;
int b = tokenJson["errcode"]!.GetValue<int>();
Console.WriteLine($"② (int) 得到 {a}，GetValue<int>() 得到 {b}");

// ③ 字符串字段：(string) 和 ToString() 得到的是不带引号的内容，ToJsonString() 带引号
string token = (string)tokenJson["access_token"]!;
Console.WriteLine($"③ (string)：{token}");
Console.WriteLine($"   ToString()：{tokenJson["access_token"]}");
Console.WriteLine($"   ToJsonString()：{tokenJson["access_token"]!.ToJsonString()}");

// ④ 字段不存在时，按字段名取到的是 null，不会抛异常
JsonNode? missing = tokenJson["nickname"];
Console.WriteLine($"④ nickname 字段是 null 吗：{missing is null}");

// ⑤ 可能不存在的字段，转成 string? 再用 ?? 给默认值
string nickname = (string?)tokenJson["nickname"] ?? "（没有这个字段）";
Console.WriteLine($"⑤ nickname：{nickname}");
```

### 运行结果（模拟接口实测）

```
① errcode 在 JSON 里是：Number，access_token 是：String
② (int) 得到 0，GetValue<int>() 得到 0
③ (string)：MOCK_ACCESS_TOKEN_0001_0123456789abcdef
   ToString()：MOCK_ACCESS_TOKEN_0001_0123456789abcdef
   ToJsonString()："MOCK_ACCESS_TOKEN_0001_0123456789abcdef"
④ nickname 字段是 null 吗：True
⑤ nickname：（没有这个字段）
```

连真实服务器时（✅ 真实服务器），在第一个 `if` 那里打印 40013 后结束，和第 1 步一样。

### 拆解

| 写法 | 得到 | 什么时候用 |
|---|---|---|
| `tokenJson["errcode"]` | `JsonNode?`，一个节点，可能是 null | 所有取值都从这里开始 |
| `(int)node!` | `int` | JSON 里不带引号的数字。本书统一用这种写法 |
| `node!.GetValue<int>()` | `int`，和 `(int)` 完全一样 | 看别人的代码时认得就行 |
| `(string)node!` 或 `node.ToString()` | 不带引号的字符串内容 | JSON 里带引号的值 |
| `node.ToJsonString()` | 带引号的 JSON 文本 | 打印整个返回时用 |
| `node.GetValueKind()` | `Number`、`String` 等 | 不确定 JSON 里是什么类型时看一眼 |
| `(string?)tokenJson["nickname"] ?? "默认值"` | 字段不存在时得到默认值 | 可能没有的字段 |

两条规则：

| 规则 | 说明 |
|---|---|
| 类型要对上 | 带引号的用 `(string)`，不带引号的数字用 `(int)`。对不上会抛 `InvalidOperationException`。这和 `SqlDataReader.GetInt32()` 在列不是整数时报错是一个道理 |
| 字段不存在得到 null | 不抛异常。字段名写错时错误会被拖到后面才暴露（4.6 节） |

### `!` 和 `?` 是什么意思

项目里 `Nullable` 是 `enable`，编译器会检查「这个值可能是 null 吗」。`tokenJson["errcode"]` 的类型是 `JsonNode?`，带 `?` 表示可能是 null，因为编译器不知道 JSON 里有什么字段。

| 写法 | 意思 | 运行时做什么 |
|---|---|---|
| `JsonNode?`、`string?` | 这个变量可以是 null | 什么都不做，只是给编译器看的标记 |
| `tokenJson["errcode"]!` | 告诉编译器「我确定这里不是 null」，不要警告 | **什么都不做**。实际是 null 的话，后面照样出错 |
| `a ?? "默认值"` | 左边是 null 就用右边 | 用在可能不存在的字段上 |

本书的约定：接口文档里**一定返回**的字段（errcode、成功时的 access_token）写 `!`；可能没有的字段用 `(string?)` 加 `??`。

## 4.5 token 的有效期

![access_token 的有效期：7200 秒（2 小时）](images/ch04-03-token有效期.png)

| 要点 | 说明 |
|---|---|
| 有效期看 `expires_in` | 正常是 7200 秒。官方说企业微信可能出于运营需要让 token 提前失效，所以不要在代码里写死 7200 |
| 有效期内可以反复用 | 同一个 token 在 2 小时内调多少个接口都行 |
| 过期以后 | 再用它调接口，官方全局错误码是 42001「access_token已过期」，要重新调 `gettoken` |

### 本书为什么每次运行都重新取

本书的程序都是运行几秒就结束的控制台程序，每章一个，互不依赖。每个程序开头调一次 `gettoken`，程序结束时 token 还远没到期，也就不用管过期。这样每章的程序都能单独复制、单独运行。

真实系统（比如一直运行的服务、每 5 分钟跑一次的定时任务）不能这样频繁换 token。官方要求缓存 access_token，在有效期内重复使用，失效时再重新获取（来源：[获取access_token](https://developer.work.weixin.qq.com/document/path/91039)，内容已转述）。怎样缓存本书不展开。

## 4.6 改坏一处试试

### 改坏 1：Secret 写错

真实的 Secret 少复制一位，在真实服务器上会得到 40001。模拟接口约定 Secret 写成 `wrong` 时按「Secret 不对」处理：

```csharp
string secret = "wrong";               // 模拟 Secret 复制错了
```

运行结果（模拟接口实测）：

```
{"errcode":40001,"errmsg":"invalid credential, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40001"}
```

40001 `invalid credential`：企业 ID 对，Secret 不对。官方 40001 的帮助里列了三种常见原因：没传对参数、企业 ID 和 Secret 不匹配（比如 Secret 被重置过，程序还用旧的）、应用已经停用（内容已转述）。⚠ 真实服务器的 40001 要真实企业 ID 才能触发，未实测。

### 改坏 2：企业 ID 写错

把企业 ID 开头的 `ww` 写成 `wx`：

```csharp
string corpId = "wx1234567890abcdef";
```

运行结果（✅ 真实服务器，模拟接口结果相同）：

```
{"errcode":40013,"errmsg":"invalid corpid, hint: [1797455156398983909986164], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

企业 ID 不对时服务器先报 40013，不会去核对 Secret。所以看到 40013 就查企业 ID；企业 ID 对了，才轮到 40001。

### 改坏 3：字段名写成 accessToken

C# 程序员习惯小驼峰命名，容易把 `access_token` 写成 `accessToken`：

```csharp
string token = (string)tokenJson["accessToken"]!;
```

运行结果（模拟接口实测）：

```
{"errcode":0,"errmsg":"ok","access_token":"MOCK_ACCESS_TOKEN_0001_0123456789abcdef","expires_in":7200}
access_token：
有效期：7200 秒
```

没有报错，token 却是空的。JSON 里没有 `accessToken` 这个字段，取到 null；`(string)` 把 null 转成 null，不抛异常；`!` 只是让编译器闭嘴。这个空 token 拿去调群聊接口，服务器会报 41001「缺少 access_token」（✅ 真实服务器：用 curl 调 `appchat/create?access_token=`，等号后面为空，返回 41001），让你以为是地址拼错了，其实错在这一行。

同样写错数字字段 `expires_in`，结果不一样：

```csharp
int expiresIn = (int)tokenJson["expiresIn"]!;
```

运行结果（模拟接口实测，只列异常的前两行）：

```
Unhandled exception. System.NullReferenceException: Object reference not set to an instance of an object.
   at System.Text.Json.Nodes.JsonNode.op_Explicit(JsonNode value)
```

null 不能转成 `int`，抛 `NullReferenceException`。堆栈里的 `JsonNode.op_Explicit` 就是 `(int)` 这个转换。看到它，先检查字段名的拼写。

还有一个实测发现：写成 `tokenJson["Access_Token"]`（大小写不同）照样能取到值。原因是 `GetFromJsonAsync` 默认用 Web 设置，解析出的 `JsonNode` 按字段名取值时不区分大小写。不要依赖这一点，字段名照抄文档，全部小写、带下划线。

## 4.7 出错了怎么办

| errcode 或现象 | errmsg（开头部分） | 原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40013 | invalid corpid | 企业 ID 不对 | 到「我的企业」→「企业信息」重新复制 | ✅ 真实服务器 |
| 41004 | corpsecret missing | Secret 是空字符串，或参数名写错 | 检查 `corpsecret=` 的拼写和 Secret 变量 | ✅ 真实服务器（第 2 章 curl） |
| 41002 | corpid missing | 地址里没有 corpid | 检查 `corpid=` 的拼写 | ✅ 真实服务器（第 2 章 curl） |
| 40001 | invalid credential | Secret 不对，或应用已停用 | 回应用详情页重新复制 Secret；确认应用是启用状态 | 模拟接口；⚠ 真实服务器未实测 |
| 45009 | （官方说明：接口调用超过限制） | Secret 错误多次，IP 被禁用一小时 | 等一小时，先把 Secret 弄对 | ⚠ 未实测 |
| token 是空的，没报错 | | 字段名写错，取到 null | 对照文档检查 `access_token` 的拼写 | 模拟接口实测 |
| `NullReferenceException`，堆栈里有 `JsonNode.op_Explicit` | | 数字字段名写错，null 转 int | 检查字段名 | 模拟接口实测 |

错误码含义依据官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)（内容已转述）。

---

## 🧱 类比

access_token 很像 SQL Server 的**登录会话**：

| 企业微信 | SQL Server |
|---|---|
| 企业 ID + Secret | 连接字符串里的服务器名、用户名、密码 |
| 调 `gettoken` 拿 access_token | `SqlConnection.Open()` 登录 |
| 后面的接口都带 access_token | 同一个连接上执行多条 SQL，不用每条都再发密码 |
| 7200 秒后过期 | 连接空闲太久被服务器断开，要重新 `Open()` |

`JsonNode` 按字段名取值，和 `DataRow` 按列名取值几乎一样：`(string)row["Name"]` 对应 `(string)json["name"]!`。最大的区别是：`DataRow` 列名写错立刻抛异常，`JsonNode` 字段名写错只是得到 null，错误拖到后面才暴露。

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| token 打印出来是空的，程序没报错 | 字段名写成了 `accessToken`（改坏 3） | 照抄文档：`access_token` |
| 后面调群聊接口报 41001，地址明明写了 `access_token=` | 取 token 那一步出错了，没发现，token 是 null | 取 token 后先判断 errcode（第 6 章） |
| 换了正确的 Secret 还是不行，一小时后又好了 | 之前用错误的 Secret 试了很多次，IP 被禁用一小时 | Secret 错了不要循环重试 |
| 编译报 `'HttpClient' does not contain a definition for 'GetFromJsonAsync'` | 少了 `using System.Net.Http.Json;` | 加上这一行（编译实测，错误号 CS1061；⚠ 中文版 VS 的错误文字未实机验证） |
| 把代码发给同事后 Secret 泄露了 | Secret 直接写在 `Program.cs` 里 | 到后台重置 Secret；以后从环境变量读（练习 2） |

## 🎯 动手练习

### 练习 1：输出 token 在几点几分失效

在第 1 步的程序上改，输出 access_token 的长度、获取时间和失效时间，时间格式 `yyyy-MM-dd HH:mm:ss`。

**验收标准**：

- 输出三行：`access_token 长度：N 个字符`、`获取时间：…`、`失效时间：…`；
- 失效时间正好比获取时间晚 2 小时（`expires_in` 是 7200 时）；
- 失效时间是用 `expires_in` 算出来的，不是写死的 2 小时。

### 练习 2：Secret 从环境变量读

把 Secret 改成从环境变量 `WECOM_SECRET` 读取。没设置时输出 `没有找到环境变量 WECOM_SECRET，请先设置「群通知助手」的 Secret` 后结束，不发请求。

**验收标准**：

- `Program.cs` 里搜不到 Secret 的内容；
- 没设环境变量时输出上面那句提示；
- 设了正确的 Secret 时输出 token 的长度和有效期。

提示：读环境变量用 `Environment.GetEnvironmentVariable("WECOM_SECRET")`，读不到时返回 `null`。

卡住了看文末参考答案。

## 📌 一句话总结

`GetFromJsonAsync` 调 `gettoken`，按字段名从 `JsonNode` 取出 access_token。

## 下一章

`gettoken` 是 GET 请求，参数都在地址里。建群、改群、发消息都是 POST，数据放在请求体里。[第 5 章](第05章-CSharp发POST请求并读取JSON.md)用匿名对象写请求体，用 `PostAsJsonAsync` 发出去。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：`expires_in` 是「从现在起还能用多少秒」，在发请求之前记下当前时间，加上这个秒数就是失效时间。

```csharp
// Ch04Demo\Program.cs（练习 1：输出 token 在几点几分失效）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// expires_in 是「从现在起还能用多少秒」，所以发请求前先记下当前时间
DateTime getTime = DateTime.Now;
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }

string token = (string)tokenJson["access_token"]!;
int expiresIn = (int)tokenJson["expires_in"]!;
DateTime expireTime = getTime.AddSeconds(expiresIn);   // 用返回的秒数算，不写死 2 小时

Console.WriteLine($"access_token 长度：{token.Length} 个字符");
Console.WriteLine($"获取时间：{getTime:yyyy-MM-dd HH:mm:ss}");
Console.WriteLine($"失效时间：{expireTime:yyyy-MM-dd HH:mm:ss}（{expiresIn} 秒后）");
```

模拟接口实测输出：

```
access_token 长度：39 个字符
获取时间：2026-12-16 21:05:00
失效时间：2026-12-16 23:05:00（7200 秒后）
```

时间以你运行时为准。模拟接口的 token 是 39 个字符，真实的 token 更长，存数据库时至少留 512 字节。连真实服务器时（✅ 真实服务器）打印 40013 后结束。

### 练习 2 参考答案

思路：`Environment.GetEnvironmentVariable` 读不到时返回 `null`，用 `string.IsNullOrEmpty` 同时排除 `null` 和空字符串。没有 Secret 就不发请求，免得白白得到一个 41004。

```csharp
// Ch04Demo\Program.cs（练习 2：Secret 从环境变量读，代码里不出现 Secret）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 企业 ID 不算秘密，照旧写在代码里

// 读不到时返回 null。IsNullOrEmpty 同时挡住「没设置」和「设成了空字符串」
string? secret = Environment.GetEnvironmentVariable("WECOM_SECRET");
if (string.IsNullOrEmpty(secret))
{
    Console.WriteLine("没有找到环境变量 WECOM_SECRET，请先设置「群通知助手」的 Secret");
    return;   // 不发请求：空 Secret 发出去只会得到 41004
}

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }

string token = (string)tokenJson["access_token"]!;
Console.WriteLine($"Secret 正确，换到了 access_token（{token.Length} 个字符），有效期 {(int)tokenJson["expires_in"]!} 秒");
```

没设置环境变量时（模拟接口实测）：

```
没有找到环境变量 WECOM_SECRET，请先设置「群通知助手」的 Secret
```

设置环境变量以后（模拟接口实测，模拟接口里任何非空、不是 `wrong` 的 Secret 都算对）：

```
Secret 正确，换到了 access_token（39 个字符），有效期 7200 秒
```

在 PowerShell 里先设置再运行（只对当前这个窗口有效）：

```
PS D:\wecom-chat\Ch04Demo> $env:WECOM_SECRET = "你的Secret"
PS D:\wecom-chat\Ch04Demo> dotnet run
```

⚠ PowerShell 的写法未在 Windows 上实机验证，沙箱里是用 Linux 的环境变量实测的。在 VS 里按 `Ctrl+F5` 运行时，`$env:` 设的变量不会传给 VS，要在「项目」→「Ch04Demo 属性」→「调试」→「打开调试启动配置文件 UI」里添加环境变量（⚠ 菜单名称未实机验证），或者在 Windows 的「系统属性」→「环境变量」里添加，添加后重启 VS。

