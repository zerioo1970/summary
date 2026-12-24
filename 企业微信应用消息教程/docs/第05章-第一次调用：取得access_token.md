# 第 5 章 第一次调用：取得 access_token

> 返回 [目录](../README.md)

## 这一章解决什么问题

第 2–4 章在管理后台准备好了企业 ID、「通知助手」的 AgentId 和 Secret、可见范围、企业可信IP。这一章开始写 C# 程序：在 VS 2026 里建一个控制台项目，调 `gettoken` 接口，用企业 ID 和 Secret 换回 access_token。

以后每一章的程序开头都有这几行。这一章把每一行讲清楚，后面的章节只写一句「第 5 章讲过」。

## 开始之前

- 前面几章你已经会了：
  - 第 2 章：三个凭证（企业 ID、Secret、access_token）各是什么，在哪里找到企业 ID 和「通知助手」的 Secret（[第 2 章](第02章-后台准备一：建自建应用.md)）；
  - 第 4 章：把电脑的公网 IP 加进了「通知助手」的企业可信IP（[第 4 章](第04章-后台准备三：配置企业可信IP.md)）。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 准备好两样东西：企业 ID（`ww` 开头）和「通知助手」的 Secret。手头没有也能学完这一章：程序可以连本书的模拟接口运行，连真实服务器时会看到 40013。
- 本章预计用时：50 分钟。

本章的新概念有三个：**access_token**、**`GetFromJsonAsync`**（发 GET 请求，把返回读成 JSON）、**`JsonNode`**（按字段名取值的 JSON 对象）。

---

## 5.1 gettoken 接口原始格式

**白话定义**：access_token（调用凭证）是企业微信发给你的程序的一张临时通行证。`gettoken`（获取 access_token）接口用企业 ID 和应用的 Secret 换这张通行证，有效期一般是 2 小时。之后调 `message/send` 等接口，地址里带 access_token，不再带 Secret。

![gettoken：企业 ID + Secret，换一个 2 小时有效的 token](images/ch05-01-gettoken一问一答.png)

图里第 1、2 条的错误码是用示例企业 ID 对真实服务器实测的，第 3 条要真实企业才能触发。

**用在什么场景**：

| 场景 | 说明 |
|---|---|
| 程序要调企业微信的任何接口 | 第一步都是取 access_token。本书每个程序开头调一次 |
| 检查企业 ID、Secret 有没有填对 | `gettoken` 是最简单的接口，只有两个参数，适合做「连通测试」 |

**什么时候不该调它**：

| 情况 | 应该怎么做 |
|---|---|
| 每发一条消息之前都调一次 `gettoken` | 一个程序开头取一次，后面一直用同一个 token。官方说频繁调 `gettoken` 会被频率拦截 |
| 想把 token 交给网页前端，让浏览器直接发消息 | 官方要求 access_token 只保存在服务器后台，所有接口请求由后台发起 |
| Secret 报错后写个循环一直重试 | 先查原因。错误的 Secret 重试多少次都不会变对 |

### 请求

```
GET https://qyapi.weixin.qq.com/cgi-bin/gettoken?corpid=ID&corpsecret=SECRET
```

方法是 GET，没有请求体，两个参数都在地址里。

| 参数 | 位置 | 必填 | 说明 |
|---|---|---|---|
| corpid | 地址 | 是 | 企业 ID（第 2 章） |
| corpsecret | 地址 | 是 | 应用的 Secret，本书用「通知助手」的。应用必须是启用状态 |

参数名是 `corpsecret`，不是 `secret`。

**权限**：每个应用有独立的 Secret。用「通知助手」的 Secret 换来的 token 只能以「通知助手」的身份调接口，发出的消息显示「通知助手」的名字和头像。换成别的应用的 Secret，发消息时 `agentid` 就对不上了（第 2 章）。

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
| errcode | 数字 | 0 表示成功，其他值表示出错（第 7 章） |
| errmsg | 字符串 | 错误说明，成功时是 `ok` |
| access_token | 字符串 | 调用凭证。官方说最长 512 字节，要存起来时至少留 512 字节 |
| expires_in | 数字 | 凭证的有效秒数，正常是 7200 |

出错时只有 `errcode` 和 `errmsg`，**没有** `access_token` 和 `expires_in`。

格式依据官方文档 [获取access_token](https://developer.work.weixin.qq.com/document/path/91039)（内容已转述）。

## 5.2 第 1 步：在 VS 2026 建控制台项目

### 在 VS 2026 里建

1. 打开 VS 2026，在启动窗口点「创建新项目」。已经打开了 VS 的话，用菜单「文件」→「新建」→「项目」。
2. 搜索框输入「控制台」，选标着 **C#** 的「控制台应用」（不要选「控制台应用 (.NET Framework)」），点「下一步」。
3. 项目名称填 `Ch05Demo`，位置选 `D:\wecom-msg`，点「下一步」。
4. 框架选「.NET 10.0」，「不使用顶级语句」**不要勾**，点「创建」。

**看到什么算对**：解决方案资源管理器里有 `Ch05Demo` 项目，`Program.cs` 只有一行 `Console.WriteLine("Hello, World!");`。按 `Ctrl+F5` 弹出一个黑窗口，输出 `Hello, World!`。

⚠ 以上 VS 2026 界面操作未实机验证（沙箱里没有 VS），菜单和选项的文字以你看到的为准。

`Program.cs` 里没有 `class Program`，也没有 `static void Main`，这叫**顶级语句**（top-level statements，编译器替你生成 `Main` 方法，文件里的代码从上到下就是 `Main` 的内容）。本书所有程序都这样写。

### 用命令行建（效果一样）

```
PS D:\wecom-msg> dotnet new console -n Ch05Demo
PS D:\wecom-msg> cd Ch05Demo
PS D:\wecom-msg\Ch05Demo> dotnet run
```

沙箱里用 .NET 10 SDK 10.0.405 实测，第一行输出 `The template "Console App" was created successfully.`，`dotnet run` 输出 `Hello, World!`。生成的 `Ch05Demo.csproj`：

```xml
<Project Sdk="Microsoft.NET.Sdk">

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
| `ImplicitUsings` 是 `enable` | 自动加上常用的 `using`（`System`、`System.Net.Http` 等），代码里不用写 `using System;` |
| `Nullable` 是 `enable` | 打开可空检查，编译器会提醒「这里可能是 null」。代码里的 `!` 和它有关（5.4 节） |

本书每章的 `.csproj` 都是这几行，不再列出。

## 5.3 第 2 步：取 token 并打印

把 `Program.cs` 的内容整个替换成下面的代码，再把前两行换成你的企业 ID 和 Secret：

```csharp
// Ch05Demo\Program.cs（第 2 步：用企业 ID 和 Secret 换 access_token）
using System.Net.Http.Json;      // GetFromJsonAsync 在这个命名空间里，ImplicitUsings 不会自动加
using System.Text.Json.Nodes;    // JsonNode 在这个命名空间里

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）

// 所有接口的地址都以这一段开头。末尾的 / 不能少，否则拼地址时 cgi-bin 会被丢掉
var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// 发 GET 请求，把返回的 JSON 文本解析成 JsonNode，之后按字段名取值
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");

// 第一次调接口，先把服务器回的原始 JSON 整个打印出来看看
Console.WriteLine(tokenJson!.ToJsonString());

// errcode 不是 0 说明出错了。上一行已经打印了错误内容，直接结束程序（第 7 章细讲）
if ((int)tokenJson["errcode"]! != 0) return;

string token = (string)tokenJson["access_token"]!;   // 调用凭证，后面每个接口的地址里都要带上它
int expiresIn = (int)tokenJson["expires_in"]!;        // 有效秒数，正常是 7200，以返回值为准

Console.WriteLine($"access_token：{token}");
Console.WriteLine($"有效期：{expiresIn} 秒");
```

### 运行

在 VS 里按 `Ctrl+F5`（开始执行，不调试）。用命令行的话：

```
PS D:\wecom-msg\Ch05Demo> dotnet run
```

### 运行结果

连**模拟接口**（模拟接口实测，token 是假的）：

```
{"errcode":0,"errmsg":"ok","access_token":"MOCK_ACCESS_TOKEN_0001_0123456789abcdef","expires_in":7200}
access_token：MOCK_ACCESS_TOKEN_0001_0123456789abcdef
有效期：7200 秒
```

**看到什么算对**：第一行 errcode 是 0，后两行打印出 token 和 7200。⚠ 真实企业的成功输出未实机验证；换成你的企业 ID 和 Secret 后，token 是一长串没有规律的字符。

不改代码，直接用示例企业 ID 连**真实服务器**（✅ 真实服务器）：

```
{"errcode":40013,"errmsg":"invalid corpid, hint: [1797464648199951593359959], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

示例企业 ID 是编的，服务器回 40013「不合法的 CorpID」。errcode 不是 0，程序打印完第一行就结束了，没有往下取 access_token。看到 40013，说明第一行还没换成你自己的企业 ID。

模拟接口收到的请求（`SHOWMOCK=1` 实测）。Secret 里的中文在地址里被自动编码成了 `%E9%80%9A…`，你不用自己处理：

```
GET /cgi-bin/gettoken?corpid=ww1234567890abcdef&corpsecret=%E9%80%9A%E7%9F%A5%E5%8A%A9%E6%89%8B%E7%9A%84Secret
```

### 拆解

| 代码 | 作用 |
|---|---|
| `using System.Net.Http.Json;` | `GetFromJsonAsync` 定义在这个命名空间里，`ImplicitUsings` 不会自动加，要自己写 |
| `using System.Text.Json.Nodes;` | `JsonNode` 定义在这里 |
| `new HttpClient { BaseAddress = … }` | 所有接口共用的地址开头只写一次，后面只写 `gettoken?…`、`message/send?…`。末尾的 `/` 不能少 |
| `$"gettoken?corpid={corpId}&corpsecret={secret}"` | 字符串插值，把企业 ID 和 Secret 拼进地址 |
| `await http.GetFromJsonAsync<JsonNode>(…)` | 发 GET 请求，把返回的 JSON 文本解析成 `JsonNode`。`await` 表示等请求完成再往下走 |
| `tokenJson!.ToJsonString()` | 把整个返回原样打印出来。第一次调接口时先看原始 JSON |
| `(int)tokenJson["errcode"]! != 0` | 按字段名取 errcode，转成 `int`，不是 0 就结束 |
| `(string)tokenJson["access_token"]!` | 取出 token，转成 C# 的字符串 |
| `(int)tokenJson["expires_in"]!` | 取出有效秒数 |

`await` 能直接写在顶级语句里，因为编译器生成的是 `async Task Main`。

`GetFromJsonAsync` 一个方法做了三件事：发请求、检查 HTTP 状态码、把返回的文本解析成 `JsonNode`。HTTP 状态码不是 2xx 时（比如地址写错得到 404），它不解析，直接抛 `HttpRequestException`（第 7 章）。

和你在 .NET Framework 里可能用过的写法对照：以前要 `HttpWebRequest` 发请求、`StreamReader` 读文本、再用 Newtonsoft.Json 的 `JObject.Parse` 解析，十来行代码，还要装第三方包。现在一行，用的都是 .NET 自带的类。

## 5.4 拆解：JsonNode 怎么取值

`JsonNode` 像一个字典，按字段名取值；取出来的还是 JSON 节点，要转换一下才是 C# 的 `int`、`string`：

![JsonNode：先按字段名取出节点，再转成 C# 的值](images/ch05-02-JsonNode按字段名取值.png)

图里每一行都在下面的程序里实测过。`Program.cs` 整个替换成：

```csharp
// Ch05Demo\Program.cs（第 3 步：JsonNode 的几种取值写法）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
// 这一行把「判断 errcode」和「出错时打印」合在一起，以后每个程序都这样写
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }

// ① 按字段名取出来的还是一个 JsonNode，不是 int。GetValueKind() 看它在 JSON 里是什么类型
Console.WriteLine($"① errcode 是 {tokenJson["errcode"]!.GetValueKind()}，access_token 是 {tokenJson["access_token"]!.GetValueKind()}");

// ② 两种转成 int 的写法，结果一样。本书统一用 (int)
int a = (int)tokenJson["errcode"]!;
int b = tokenJson["errcode"]!.GetValue<int>();
Console.WriteLine($"② (int) 得到 {a}，GetValue<int>() 得到 {b}");

// ③ 字符串字段：(string) 和 ToString() 得到不带引号的内容，ToJsonString() 带引号
Console.WriteLine($"③ (string)：{(string)tokenJson["access_token"]!}");
Console.WriteLine($"   ToString()：{tokenJson["access_token"]!.ToString()}");
Console.WriteLine($"   ToJsonString()：{tokenJson["access_token"]!.ToJsonString()}");

// ④ 直接插进 $"…" 里，等于调用 ToString()；节点是 null 时插进去是空字符串，不报错
Console.WriteLine($"④ 插值：[{tokenJson["expires_in"]}]，不存在的字段插值：[{tokenJson["nickname"]}]");

// ⑤ 字段不存在时，按字段名取到的是 null，不会抛异常
Console.WriteLine($"⑤ nickname 字段是 null 吗：{tokenJson["nickname"] is null}");

// ⑥ 可能不存在的字段，转成 string? 再用 ?? 给默认值
string nickname = (string?)tokenJson["nickname"] ?? "（没有这个字段）";
Console.WriteLine($"⑥ nickname：{nickname}");
```

### 运行结果（模拟接口实测）

```
① errcode 是 Number，access_token 是 String
② (int) 得到 0，GetValue<int>() 得到 0
③ (string)：MOCK_ACCESS_TOKEN_0001_0123456789abcdef
   ToString()：MOCK_ACCESS_TOKEN_0001_0123456789abcdef
   ToJsonString()："MOCK_ACCESS_TOKEN_0001_0123456789abcdef"
④ 插值：[7200]，不存在的字段插值：[]
⑤ nickname 字段是 null 吗：True
⑥ nickname：（没有这个字段）
```

连真实服务器时（✅ 真实服务器），在第一个 `if` 那里打印 40013 后结束，和第 2 步一样。

### 拆解

| 写法 | 得到 | 什么时候用 |
|---|---|---|
| `tokenJson["errcode"]` | `JsonNode?`，一个节点，可能是 null | 所有取值都从这里开始 |
| `(int)node!` | `int` | JSON 里不带引号的数字。本书统一用这种写法 |
| `node!.GetValue<int>()` | `int`，和 `(int)` 一样 | 看别人的代码时认得就行 |
| `(string)node!` 或 `node.ToString()` | 不带引号的字符串内容 | JSON 里带引号的值 |
| `node.ToJsonString()` | 带引号的 JSON 文本 | 打印整个返回时用 |
| `$"{tokenJson["字段"]}"` | 字符串；字段不存在时是空字符串 | 只想打印或者和 `""` 比较时用。第 7 章判断有没有人没收到，靠的就是这一条 |
| `(string?)tokenJson["nickname"] ?? "默认值"` | 字段不存在时得到默认值 | 可能没有的字段 |

两条规则：

| 规则 | 说明 |
|---|---|
| 类型要对上 | 带引号的用 `(string)`，不带引号的数字用 `(int)`。对不上会抛 `InvalidOperationException`（第 7 章改坏 2 实测）。这和 `SqlDataReader.GetInt32()` 遇到非整数列时报错是一个道理 |
| 字段不存在得到 null | 不抛异常。字段名写错时，错误会被拖到后面才暴露（5.6 节） |

### `!` 和 `?` 是什么意思

项目里 `Nullable` 是 `enable`，编译器会检查「这个值可能是 null 吗」。`tokenJson["errcode"]` 的类型是 `JsonNode?`，带 `?` 表示可能是 null，因为编译器不知道 JSON 里有哪些字段。

| 写法 | 意思 | 运行时做什么 |
|---|---|---|
| `JsonNode?`、`string?` | 这个变量可以是 null | 什么都不做，只是给编译器看的标记 |
| `tokenJson["errcode"]!` | 告诉编译器「我确定这里不是 null」，不要警告 | **什么都不做**。实际是 null 的话，后面照样出错 |
| `a ?? "默认值"` | 左边是 null 就用右边 | 用在可能不存在的字段上 |

本书的约定：接口文档里**一定返回**的字段（errcode、成功时的 access_token）写 `!`；可能没有的字段用插值 `$"{…}"` 或者 `(string?)` 加 `??`。

## 5.5 token 的有效期

![access_token 的有效期：expires_in 秒，正常是 7200 秒](images/ch05-03-token有效期.png)

| 要点 | 说明 |
|---|---|
| 有效期看 `expires_in` | 正常是 7200 秒。官方说企业微信可能出于运营需要让 token 提前失效，所以不要在代码里写死 7200 |
| 有效期内可以反复用 | 同一个 token 在有效期内发多少条消息都行（发送次数另有限制，第 29 章） |
| 过期以后 | 再用它调接口，官方全局错误码是 42001「access_token 已过期」，要重新调 `gettoken` |

### 本书为什么每次运行都重新取

本书的程序都是运行几秒就结束的控制台程序，每章一个，互不依赖。每个程序开头调一次 `gettoken`，程序结束时 token 远没到期，也就不用管过期。这样做的好处：

| 好处 | 说明 |
|---|---|
| 每章的程序能单独运行 | 复制一个 `Program.cs` 就能跑，不依赖上一章存下的 token |
| 代码最少 | 不用写「token 存在哪、什么时候过期、过期了怎么办」 |
| 第 32 章的定时任务也适用 | 每天运行一次、几秒结束的程序，每次取一次 token，一天只调一次 `gettoken` |

真实系统里，一直运行的服务（比如网站后台每来一个审批就发一条消息）不能这样频繁换 token。官方要求缓存 access_token，在有效期内重复使用，失效时再重新获取，而且每个应用的 token 要分开缓存（来源：[获取access_token](https://developer.work.weixin.qq.com/document/path/91039)，内容已转述）。怎样缓存本书不展开。

## 5.6 改坏一处试试

下面几处都改在第 2 步的程序上。

### 改坏 1：Secret 写错

真实的 Secret 少复制一位，在真实服务器上会得到 40001。模拟接口约定 Secret 写成 `wrong` 时按「Secret 不对」处理：

```csharp
string secret = "wrong";               // 模拟 Secret 复制错了
```

运行结果（模拟接口实测）：

```
{"errcode":40001,"errmsg":"invalid credential, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40001"}
```

40001 在官方全局错误码里是「不合法的 secret 参数」：企业 ID 对，Secret 不对。常见原因有三种：复制时多了或少了字符；Secret 在后台重置过，程序还用旧的；用了别的应用的 Secret 而这个应用已停用。⚠ 真实服务器的 40001 要真实企业 ID 才能触发，未实测。用示例企业 ID 加 `wrong` 连真实服务器，得到的是 40013（✅ 真实服务器）：企业 ID 先被拦下，轮不到检查 Secret。

### 改坏 2：企业 ID 写错

把企业 ID 开头的 `ww` 写成 `wx`：

```csharp
string corpId = "wx1234567890abcdef";
```

运行结果（✅ 真实服务器，模拟接口结果相同）：

```
{"errcode":40013,"errmsg":"invalid corpid, hint: [1797464680612224218903204], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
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

没有报错，token 却是空的。JSON 里没有 `accessToken` 这个字段，取到 null；`(string)` 把 null 转成 null，不抛异常；`!` 只是让编译器不再警告。拿这个空 token 去调 `message/send`，地址变成 `message/send?access_token=`，服务器报 41001「缺少 access_token 参数」（✅ 真实服务器，curl 实测），你会以为是地址拼错了，其实错在这一行。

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

另一个实测发现：写成 `tokenJson["Access_Token"]`（只差大小写）照样能取到值。`GetFromJsonAsync` 默认用 Web 设置解析，得到的 `JsonNode` 按字段名取值时不区分大小写。不要依赖这一点，字段名照抄文档：全部小写、带下划线。

## 5.7 出错了怎么办

| errcode 或现象 | errmsg（开头部分） | 原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40013 | invalid corpid | 企业 ID 不对 | 到「我的企业」→「企业信息」重新复制（第 2 章） | ✅ 真实服务器 |
| 41004 | corpsecret missing | Secret 是空字符串，或参数名写错 | 检查 `corpsecret=` 的拼写和 Secret 变量（练习 2） | ✅ 真实服务器 |
| 41002 | corpid missing | 地址里没有 corpid | 检查 `corpid=` 的拼写 | ✅ 真实服务器（curl 只传 corpsecret） |
| 40001 | invalid credential | Secret 不对、被重置过，或应用已停用 | 回应用详情页重新查看 Secret；确认应用是启用状态 | 模拟接口；⚠ 真实服务器未实测 |
| 42001 | （官方：access_token 已过期） | token 超过有效期 | 重新调 `gettoken` | 模拟接口（第 31 章，`MOCK_TOKEN_TTL=3`）；⚠ 真实服务器未实测 |
| 45009 | （官方：接口调用超过限制） | 调用太频繁 | 不要在循环里反复取 token | ⚠ 未实测（gettoken 返回 45009 没有测过；`message/send` 的 45009 见第 29 章，模拟接口） |
| token 是空的，没报错 | | 字段名写错，取到 null | 对照文档检查 `access_token` 的拼写 | 模拟接口；⚠ 真实服务器未实测 |
| `NullReferenceException`，堆栈里有 `JsonNode.op_Explicit` | | 数字字段名写错，null 转 int | 检查字段名 | 模拟接口；⚠ 真实服务器未实测 |
| 编译报 `error CS1061: 'HttpClient' does not contain a definition for 'GetFromJsonAsync'` | | 少了 `using System.Net.Http.Json;` | 加上这一行 | ✅ 编译实测（⚠ 中文版 VS 的错误文字未实机验证） |

错误码含义依据官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)（内容已转述）。

---

## 🧱 类比

access_token 很像 SQL Server 的**登录会话**：

| 企业微信 | SQL Server |
|---|---|
| 企业 ID + Secret | 连接字符串里的服务器名、用户名、密码 |
| 调 `gettoken` 拿 access_token | `SqlConnection.Open()` 登录 |
| 后面的接口都带 access_token | 同一个连接上执行多条 SQL，不用每条都再发密码 |
| 有效期 7200 秒，过期报 42001 | 连接空闲太久被服务器断开，要重新 `Open()` |
| 不同应用的 token 互不通用 | 不同登录名的权限不同，用 A 的登录做不了 B 才能做的事 |

`JsonNode` 按字段名取值，和 `DataRow` 按列名取值几乎一样：`(string)row["EmpName"]` 对应 `(string)json["access_token"]!`。最大的区别是：`DataRow` 列名写错立刻抛异常，`JsonNode` 字段名写错只是得到 null，错误拖到后面才暴露。

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| token 打印出来是空的，程序没报错 | 字段名写成了 `accessToken`（改坏 3） | 照抄文档：`access_token` |
| 后面发消息报 41001，地址里明明写了 `access_token=` | 取 token 那一步出错没发现，token 是 null | 取 token 后先判断 errcode（第 7 章） |
| 用了另一个应用（比如通讯录同步）的 Secret，token 也取到了，发消息却报错 | token 属于哪个应用，由 Secret 决定 | 用「通知助手」自己的 Secret（第 2 章） |
| 编译报 `CS1061 … 'GetFromJsonAsync'` | 少了 `using System.Net.Http.Json;` | 加上这一行 |
| 把代码发给同事后 Secret 泄露了 | Secret 直接写在 `Program.cs` 里 | 到后台重置 Secret；正式项目从配置文件或环境变量读（第 32 章） |

## 🎯 动手练习

### 练习 1：打印 token 的剩余有效时间

在第 2 步的程序上改，输出三行：剩余有效时间（秒数，同时换算成「几小时几分」）、获取时间、失效时间，时间格式 `yyyy-MM-dd HH:mm:ss`。

**验收标准**：

- 输出 `剩余有效时间：7200 秒，即 2 小时 0 分` 这样的一行，后面是获取时间和失效时间；
- `expires_in` 是 7200 时，失效时间正好比获取时间晚 2 小时；
- 失效时间是用 `expires_in` 算出来的，不是写死的 2 小时：模拟接口把有效期改成 3 秒时（`MOCK_TOKEN_TTL=3`），失效时间只晚 3 秒。

### 练习 2：Secret 换成空字符串

把 Secret 改成 `""`，运行，把 errcode 和 errmsg 分两行打印，再打印返回里有没有 `access_token` 字段。

**验收标准**：

- 记下错误码和它的官方含义；
- 说出为什么这次连真实服务器得到的不是 40013（企业 ID 同样是假的）。

卡住了看文末参考答案。

## 📌 一句话总结

`GetFromJsonAsync` 调 `gettoken`，按字段名从 `JsonNode` 取出 access_token。

## 下一章

`gettoken` 是 GET 请求，参数都在地址里。发消息的 `message/send` 是 POST，消息内容写成 JSON 放在请求体里。[第 6 章](第06章-C%23发POST请求并读取JSON.md)用匿名对象写请求体，用 `PostAsJsonAsync` 发出去，并讲清楚中文为什么要原样发送。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->



































## 参考答案

### 练习 1 参考答案

思路：`expires_in` 是「从现在起还能用多少秒」，在发请求之前记下当前时间，加上这个秒数就是失效时间。`TimeSpan.FromSeconds` 把秒数换成时间段，方便换算成小时和分钟。

```csharp
// Ch05Demo\Program.cs（练习 1：打印 token 的剩余有效时间和失效时刻）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// expires_in 是「从现在起还能用多少秒」，所以发请求前先记下当前时间
DateTime getTime = DateTime.Now;
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }

int expiresIn = (int)tokenJson["expires_in"]!;
TimeSpan left = TimeSpan.FromSeconds(expiresIn);      // 秒数换成「几小时几分」，方便人看
DateTime expireTime = getTime.AddSeconds(expiresIn);  // 用返回的秒数算，不写死 2 小时

Console.WriteLine($"剩余有效时间：{expiresIn} 秒，即 {(int)left.TotalHours} 小时 {left.Minutes} 分");
Console.WriteLine($"获取时间：{getTime:yyyy-MM-dd HH:mm:ss}");
Console.WriteLine($"失效时间：{expireTime:yyyy-MM-dd HH:mm:ss}");
```

模拟接口实测输出：

```
剩余有效时间：7200 秒，即 2 小时 0 分
获取时间：2026-12-16 23:44:57
失效时间：2026-12-17 01:44:57
```

模拟接口把有效期改成 3 秒（`MOCK_TOKEN_TTL=3`）时实测输出，可以看出失效时间是按返回值算的：

```
剩余有效时间：3 秒，即 0 小时 0 分
获取时间：2026-12-16 23:45:54
失效时间：2026-12-16 23:45:57
```

时间以你运行时为准。连真实服务器时（✅ 真实服务器）打印 40013 后结束。

### 练习 2 参考答案

```csharp
// Ch05Demo\Program.cs（练习 2：Secret 是空字符串时服务器回什么）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 示例企业 ID，不用换：这个练习看的是 Secret 为空时的报错
string secret = "";                     // 模拟「Secret 忘了粘贴」

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");

// 出错时只有 errcode 和 errmsg 两个字段，分开打印
Console.WriteLine($"errcode：{tokenJson!["errcode"]}");
Console.WriteLine($"errmsg：{tokenJson["errmsg"]}");
Console.WriteLine($"有没有 access_token 字段：{tokenJson["access_token"] is not null}");
```

连真实服务器实测（✅ 真实服务器）：

```
errcode：41004
errmsg：corpsecret missing, hint: [1797464706356213398946181], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=41004
有没有 access_token 字段：False
```

连模拟接口实测，errcode 和 errmsg 开头相同，hint 是 `[mock]`，IP 是 `127.0.0.1`。

| 问题 | 答案 |
|---|---|
| 错误码和含义 | 41004，官方全局错误码「缺少 secret 参数」 |
| 为什么不是 40013 | 服务器先检查参数齐不齐，再检查企业 ID 对不对。Secret 是空的，在第一步就被拦下，轮不到核对企业 ID |

在你自己的程序里看到 41004，先检查 Secret 变量有没有粘贴上内容，再检查地址里是不是 `corpsecret=`。
