# 第 15 章 文本消息

> 返回 [目录](../README.md)

## 这一章解决什么问题

第 8–14 章一直在发同一种消息：一句话的文本消息，变的只是接收人。从这一章起换一个方向：接收人固定是张三，变的是**消息本身**。

文本消息（text）是最常用的一种。实际的通知很少只有一句话：报销单要写单号、金额，到期提醒要附一个「点这里查看」的链接，日报可能有几十行。这一章讲清楚三件事：

| 问题 | 本章答案 |
|---|---|
| 怎样换行 | content 里放换行符，JSON 里写成 `\n`（15.3） |
| 怎样放一个能点的链接 | content 里写 `<a href="…">文字</a>`，注意双引号的写法（15.4） |
| 能写多长 | 最长 2048 **字节**，超出的部分被截断，接口不报错（15.5） |

## 开始之前

- 前面几章你已经会了：
  - 第 5–7 章：取 access_token，`PostAsJsonAsync` + 匿名对象发 POST，用 `JsonNode` 读返回，先看 errcode 再看 invaliduser；
  - 第 8 章：`message/send` 的最小请求（`touser`、`msgtype`、`agentid`、`text`）；
  - 第 3、13 章：只有可见范围内的人能收到。本章只发给张三，他在「通知助手」的可见范围内。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK，「通知助手」的企业 ID、Secret、AgentId（第 2 章）。不需要 SQL Server。
- 本章预计用时：60 分钟。

本章的新概念有三个：**换行符 `\n`**、**A 标签**（HTML 里写超链接的 `<a>` 标签）、**2048 字节上限**。

---

## 15.1 文本消息是什么，什么时候用

**白话定义**：文本消息是一段纯文字，接收人在「通知助手」的会话里看到一个文字气泡。它可以换行，可以夹带能点的链接；不能加粗、不能改颜色、不能放图片。

![文本消息：请求体里的 content，在手机上显示成一个文字气泡](images/ch15-01-文本消息在手机上的样子.png)

示意图，按官方文档的说明绘制，实际界面以企业微信为准（⚠ 未实机验证）。

**用在什么场景**：

| 场景 | 为什么用文本消息 |
|---|---|
| 审批结果、到账提醒 | 两三行字说清楚，最省事 |
| 到期提醒带一个「查看详情」 | 文本里可以放 A 标签链接（15.4） |
| 程序运行结果、日报 | 程序拼一段文字发出去；注意 2048 字节上限（15.5） |
| 接收人可能在用微信插件（微工作台） | 文本是兼容性最好的一种（15.2 末尾和第 16 章） |

**什么时候不该用**：

| 情况 | 更合适的做法 |
|---|---|
| 要突出重点：标题、加粗、红绿颜色 | 第 16 章 markdown 消息 |
| 一张单据，要有标题、灰色日期和「详情」按钮 | 第 17 章文本卡片 |
| 要配图 | 第 18 章图文消息，或第 20 章发图片 |
| 内容几千字，比如完整的周报 | 放到网页或文件里，文本消息里只发摘要和链接；或者发文件（第 21 章） |

## 15.2 接口原始格式

### 请求

```
POST https://qyapi.weixin.qq.com/cgi-bin/message/send?access_token=ACCESS_TOKEN
```

请求体（官方示例的结构，内容换成本书的例子）：

```json
{
  "touser": "zhangsan",
  "toparty": "",
  "totag": "",
  "msgtype": "text",
  "agentid": 1000002,
  "text": {
    "content": "【报销审批通过】\n单号：BX20261216-008\n<a href=\"https://oa.example.com/expense/view?no=BX20261216-008\">点这里查看审批详情</a>"
  },
  "safe": 0,
  "enable_id_trans": 0,
  "enable_duplicate_check": 0,
  "duplicate_check_interval": 1800
}
```

文本消息的全部参数：

| 参数 | 必填 | 说明 | 本书在哪一章讲 |
|---|---|---|---|
| access_token | 是 | 地址参数，调用凭证 | 第 5 章 |
| touser | 否 | 成员账号，多个用 `\|` 分隔，最多 1000 个；`@all` 表示应用可见范围内的全部成员 | 第 8、9、12 章 |
| toparty | 否 | 部门 ID，多个用 `\|` 分隔，最多 100 个；touser 是 `@all` 时忽略 | 第 10 章 |
| totag | 否 | 标签 ID，多个用 `\|` 分隔，最多 100 个；touser 是 `@all` 时忽略 | 第 11 章 |
| msgtype | 是 | 固定写 `text` | 本章 |
| agentid | 是 | 应用的 AgentId，整数 | 第 2、8 章 |
| text.content | 是 | 消息内容，**最长 2048 个字节，超过将截断**；可以换行、可以放 A 标签；支持 id 转译 | 本章 |
| safe | 否 | 0 可以对外分享（默认），1 保密消息：不能分享、内容显示水印 | 第 21 章 |
| enable_id_trans | 否 | 是否开启 id 转译（把账号显示成姓名），0 否 1 是，默认 0 | 第 27 章 |
| enable_duplicate_check | 否 | 是否开启重复消息检查，0 否 1 是，默认 0 | 第 26 章 |
| duplicate_check_interval | 否 | 重复消息检查的时间间隔，默认 1800 秒，最大 4 小时 | 第 26 章 |

touser、toparty、totag 不能同时为空。和前几章比，只有 `text.content` 是本章的新内容；其他参数在每种消息里都一样，后面各章不再重复列出。

### 返回

```json
{
  "errcode": 0,
  "errmsg": "ok",
  "invaliduser": "",
  "invalidparty": "",
  "invalidtag": "",
  "unlicenseduser": "",
  "msgid": "xxxx"
}
```

| 字段 | 说明 |
|---|---|
| errcode | 0 表示成功（第 7 章） |
| errmsg | 错误说明，成功时是 `ok` |
| invaliduser、invalidparty、invalidtag | 无效的接收人，最常见的原因是不在可见范围内（第 13 章） |
| unlicenseduser | 在可见范围内、但没有基础接口许可的成员（第 13 章） |
| msgid | 消息 ID，撤回时用（第 28 章） |
| response_code | 只有部分模板卡片才返回，文本消息没有 |

格式依据官方文档 [发送应用消息](https://developer.work.weixin.qq.com/document/path/90236)（内容已转述）。

### 文档里关于文本的几条说明

| 说明 | 内容（已转述） |
|---|---|
| 换行和链接 | content 支持换行和 A 标签，点了打开自定义网页；换行符要用转义过的 `\n` |
| 长度 | 最长 2048 个字节，**超过将截断**。注意是截断，不是报错（15.5） |
| 微信插件里只收 20 字节 | 如果在管理后台给应用设置了「在微工作台中始终进入主页」，应用在微信端只能收到文本消息，长度限制为 20 字节，超过的被截断；其他类型的消息也会变成一条文本，提示用户到企业微信里查看 |

最后一条说的「微信端」是指成员在个人微信里通过微工作台（原企业号、微信插件）收消息，不是企业微信 App。这种情况下 20 字节只够放 6 个汉字，所以本书的通知都把最关键的信息写在**第一行开头**，例如「【报销审批通过】」。⚠ 这一设置和微信端的显示效果未实机验证。

### 先用 curl 问一次真实服务器

把 15.2 的请求体存成 `D:\wecom-msg\send.json`（UTF-8 编码），带一个假 token 调一次：

```
PS D:\wecom-msg> curl.exe -s -X POST -H "Content-Type: application/json" -d "@send.json" "https://qyapi.weixin.qq.com/cgi-bin/message/send?access_token=abc123"
```

运行结果（✅ 真实服务器，2026-12-16 实测）：

```
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797464817176910393658951], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
```

去掉 `?access_token=abc123` 再调一次（✅ 真实服务器）：

```
{"errcode":41001,"errmsg":"access_token missing, hint: [1797464818398983764976746], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=41001"}
```

服务器先检查凭证，凭证不对就不看请求体。以上是在 Linux 沙箱里用 curl 实测的，Windows 上的 `curl.exe` 用法相同（⚠ Windows 上未实机验证）。

## 15.3 第 1 步：换行

### 建项目

```
PS D:\wecom-msg> dotnet new console -n Ch15Demo
PS D:\wecom-msg> cd Ch15Demo
```

在 VS 2026 里建项目的菜单路径见第 5 章（⚠ VS 2026 界面未实机验证）。

### 代码

`Program.cs` 整个替换成：

```csharp
// Ch15Demo\Program.cs（第 1 步：发一条多行的文本消息，先把要发的 JSON 打印出来看）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 拼内容：原始字符串字面量（三个双引号）里直接换行写，和手机上看到的样子一致
string content = """
    【报销审批通过】
    单号：BX20261216-008
    金额：1,280.00 元
    预计 3 个工作日内到账。
    """;
// Windows 上保存的 .cs 文件换行是 \r\n，统一换成官方文档要求的 \n
content = content.ReplaceLineEndings("\n");

var body = new
{
    touser = "zhangsan",
    msgtype = "text",
    agentid = agentId,
    text = new { content },
};
// 发之前看一眼：C# 字符串里的换行符，在 JSON 里写成反斜杠加 n
Console.WriteLine(JsonSerializer.Serialize(body, json));

var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", body, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
```

### 运行

```
PS D:\wecom-msg\Ch15Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
{"touser":"zhangsan","msgtype":"text","agentid":1000002,"text":{"content":"【报销审批通过】\n单号：BX20261216-008\n金额：1,280.00 元\n预计 3 个工作日内到账。"}}
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口日志（`SHOWMOCK=1` 实测）：

```
[收到] zhangsan 张三  text  【报销审批通过】\n单号：BX20261216-008\n金额：1,280.00 元\n预计 3 个工作日内到账。
```

这是模拟接口的日志，真实企业里要在张三的手机上看：4 行文字，每个 `\n` 是一次换行（⚠ 手机显示未实机验证；⚠ 真实企业的成功输出未实机验证）。

连真实服务器运行（`corpId` 还是示例值时）会在第 ① 步停下（✅ 真实服务器）：

```
{"errcode":40013,"errmsg":"invalid corpid, hint: [1797464825430054096094363], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

### 拆解：`\n` 在 C# 和 JSON 里分别是什么

官方文档说「换行符请用转义过的 `\n`」，这句话说的是 **JSON 文本**。同一个换行，在三个地方的样子不一样：

![换行和双引号，在三个地方各写成什么样](images/ch15-02-换行和引号在三个地方的样子.png)

| 地方 | 换行是什么 | 谁负责 |
|---|---|---|
| C# 普通字符串 `"第一行\n第二行"` | 源代码里写反斜杠加 n，编译后是**一个**换行字符（码值 10） | 你 |
| C# 原始字符串字面量（`"""` 开头和结尾） | 源代码里直接回车，编译后也是换行字符 | 你 |
| 发出去的 JSON | 换行字符被写成反斜杠加 n **两个**字符 | `PostAsJsonAsync` 自动完成 |
| 手机上 | 换一行显示 | 企业微信客户端 |

所以你在 C# 里**不要**写 `"\\n"`（两个反斜杠）。那样字符串里是真的反斜杠和字母 n，序列化后 JSON 里变成 `\\n`，手机上会显示出 `\n` 这两个字符（⚠ 手机显示未实机验证，JSON 层面的结果可以用 `JsonSerializer.Serialize` 自己打印出来看）。

代码里每一处的作用：

| 代码 | 作用 |
|---|---|
| `string content = """ ... """;` | 原始字符串字面量（raw string literal，C# 11 起）。开头 `"""` 后面直接换行；结尾 `"""` 单独一行，它前面有几个空格，每行开头就去掉几个空格，所以缩进不会进到消息里 |
| `content.ReplaceLineEndings("\n")` | VS 在 Windows 上保存的 `.cs` 文件换行是 `\r\n`（回车 + 换行），原始字符串会把它原样带进来。这一句统一换成 `\n` |
| `var body = new { ... }` | 请求体先放进变量，打印和发送用同一个对象 |
| `JsonSerializer.Serialize(body, json)` | 用和发送时相同的 json 设置序列化，打印出来的就是实际发出的 JSON |
| `text = new { content }` | 匿名对象的简写，等于 `new { content = content }` |

和 WebForm 对照：你在 `Label.Text` 里换行要写 `<br/>`，在 `TextBox`（多行）里写 `Environment.NewLine`。企业微信的文本消息只认 `\n`，不认 `<br/>`。

## 15.4 第 2 步：超链接

文本里的 A 标签写法和 HTML 一样：

```html
<a href="https://oa.example.com/expense/view?no=BX20261216-008">点这里查看审批详情</a>
```

手机上只显示「点这里查看审批详情」几个蓝字，点了在企业微信里打开这个网址（⚠ 未实机验证）。地址要写全，带 `https://`（15.6 改坏 2）。

难点在双引号：href 的值两边有双引号，而 C# 字符串本身也用双引号包着。

| 写法 | 双引号怎样写 | 例子 |
|---|---|---|
| C# 普通字符串 | 写成 `\"` | `$"<a href=\"{url}\">点这里</a>"` |
| C# 逐字字符串 `@"..."` | 写成两个 `""` | `@"<a href=""https://..."">点这里</a>"` |
| C# 原始字符串字面量 | 直接写 `"`，不用转义 | 练习 1 的参考答案 |
| 发出去的 JSON | 序列化自动写成 `\"` | 下面的运行结果 |
| 单引号 `<a href='...'>` | HTML 里合法，C# 里不用转义 | ⚠ 企业微信是否认单引号的写法未核实，本书统一用双引号 |

### 代码

`Program.cs` 整个替换成：

```csharp
// Ch15Demo\Program.cs（第 2 步：文本里放一个超链接，点了打开审批详情页）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 链接地址要写全，带 https://
string url = "https://oa.example.com/expense/view?no=BX20261216-008";

// 普通字符串里，href 两边的双引号写成 \"
string content = "【报销审批通过】\n单号：BX20261216-008\n" +
                 $"<a href=\"{url}\">点这里查看审批详情</a>";

var body = new
{
    touser = "zhangsan",
    msgtype = "text",
    agentid = agentId,
    text = new { content },
};
// 看一眼 JSON：双引号在 JSON 里也要写成 \"，这一步由序列化自动完成
Console.WriteLine(JsonSerializer.Serialize(body, json));

var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", body, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
```

### 运行结果（模拟接口实测）

```
{"touser":"zhangsan","msgtype":"text","agentid":1000002,"text":{"content":"【报销审批通过】\n单号：BX20261216-008\n<a href=\"https://oa.example.com/expense/view?no=BX20261216-008\">点这里查看审批详情</a>"}}
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口日志（`SHOWMOCK=1` 实测）：

```
[收到] zhangsan 张三  text  【报销审批通过】\n单号：BX20261216-008\n<a href="https://oa.example.com…
```

JSON 里的 `<`、`>` 原样发出，`"` 写成 `\"`：这是 JSON 规定必须转义的字符，服务器解析后得到的还是 `"`。

### 拆解

| 代码 | 作用 |
|---|---|
| `string url = "https://...?no=BX20261216-008"` | 链接地址单独放进变量。真实程序里从数据库读单号拼地址 |
| `"...\n" + $"<a href=\"{url}\">..."` | 第一段是普通字符串，第二段是插值字符串，用 `+` 接起来。`\"` 是字符串里的一个双引号 |
| `点这里查看审批详情` | A 标签中间的文字就是手机上显示的蓝字。写成「查看详情」这类动作，比直接露出一长串网址好懂 |

链接打开的页面要接收人的手机能访问。公司内网的 OA 地址，员工在外面用 4G 打不开。打开后想知道「是谁点的」，需要网页授权登录，那是另一套接口，本书不讲。

## 15.5 第 3 步：2048 字节上限

官方文档写的是 content「最长不超过 2048 个字节，超过将截断」。两个要点：

| 要点 | 说明 |
|---|---|
| 是字节，不是字数 | 企业微信按 UTF-8 编码数字节：英文、数字、空格、换行各 1 字节，常用汉字和中文标点各 3 字节，表情符号 4 字节。2048 字节约等于 682 个汉字 |
| 超了不报错 | 服务器把超出的部分截掉，照常返回成功。接收人看到的是半截消息，你的程序不知道 |

第二点最要紧：程序拿到 errcode 0，以为发好了，员工那边日报只到第 32 行。所以要**在发之前自己算字节数**。

### 代码

`Program.cs` 整个替换成：

```csharp
// Ch15Demo\Program.cs（第 3 步：数一数字节数，看超过 2048 字节时会怎样）
using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 先看几种字符各占几个字节：Length 数的是 char，GetByteCount 数的是 UTF-8 字节
foreach (var s in new[] { "A", "8", "\n", "好", "，", "😀" })
    Console.WriteLine($"{(s == "\n" ? "\\n" : s)}  Length={s.Length}  UTF-8 字节={Encoding.UTF8.GetByteCount(s)}");

// ② 拼一份 40 行的销售日报，每行「第 N 行：…」
var sb = new StringBuilder("【销售日报】\n");
for (int i = 1; i <= 40; i++)
    sb.Append($"第 {i} 行：华东区今日新签客户 3 家，回款 2 笔。\n");
string content = sb.ToString();
int bytes = Encoding.UTF8.GetByteCount(content);
Console.WriteLine($"日报共 {content.Length} 个字符，{bytes} 个字节，上限 2048");
if (bytes > 2048) Console.WriteLine($"超出 {bytes - 2048} 个字节，后面的内容会被截断");

// ③ 取 access_token（第 5 章讲过），照原样发出去，看服务器怎样处理
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "zhangsan",
    msgtype = "text",
    agentid = agentId,
    text = new { content },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ④ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
```

### 运行结果（模拟接口实测）

```
A  Length=1  UTF-8 字节=1
8  Length=1  UTF-8 字节=1
\n  Length=1  UTF-8 字节=1
好  Length=1  UTF-8 字节=3
，  Length=1  UTF-8 字节=3
😀  Length=2  UTF-8 字节=4
日报共 1158 个字符，2610 个字节，上限 2048
超出 562 个字节，后面的内容会被截断
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口日志（`SHOWMOCK=1` 实测）：

```
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef <2729 bytes>
[截断] text.content 共 2610 字节，只保留前 2048 字节
[收到] zhangsan 张三  text  【销售日报】\n第 1 行：华东区今日新签客户 3 家，回款 2 笔。\n第 2 行：华东区今日新签客户 3 家，回款 …
```

接口返回成功，日志里有一行 `[截断]`。真实服务器不会告诉你截断了，模拟接口打印这一行只是为了让你看见。

### 拆解：截在哪里

![2048 是字节数：中文一个字 3 字节，截断可能落在一个字的中间](images/ch15-03-2048字节在哪里截断.png)

| 位置 | 累计字节 |
|---|---|
| 标题「【销售日报】」加换行 | 19 |
| 第 1–9 行，每行 64 字节 | 595 |
| 第 10–31 行，每行 65 字节（行号两位数） | 2025 |
| 第 32 行的「第 32 行：华东区」 | 2047 |
| 「今」字的第 1 个字节 | 2048，到此为止 |

用 Python 按字节切开验证过：前 2048 字节的最后一行是「第 32 行：华东区」，后面跟着「今」字 3 个字节里的第 1 个。模拟接口把这半个字丢掉。真实服务器是按字节硬切、还是退回到完整的字，官方没写（⚠ 未实测）。不管哪种，接收人都看不到第 33–40 行。

C# 里两个容易混的数：

| 写法 | 「好」 | 「😀」 | 用途 |
|---|---|---|---|
| `s.Length` | 1 | 2 | `char` 的个数（UTF-16 代码单元） |
| `Encoding.UTF8.GetByteCount(s)` | 3 | 4 | UTF-8 字节数，和企业微信的算法一致 |

用 SQL Server 对照：`LEN(N'好')` 是 1，`DATALENGTH(N'好')` 是 2（nvarchar 按 UTF-16 存）。企业微信数的是 UTF-8 字节，和这两个都不一样；从数据库读出的 `nvarchar(1000)` 通知内容，最长可能是 3000 字节，已经超了。

发送前检查的流程：

```mermaid
graph TB
    A["拼好 content"] --> B["Encoding.UTF8<br/>.GetByteCount"]
    B --> C{"不超过 2048？"}
    C -- 是 --> D["原样发送"]
    C -- 否 --> E["自己截断加省略号<br/>或拆成几条，或改发链接"]
    E --> D
```

自己截断要注意不能切出半个字，练习 2 做这件事。

## 15.6 改坏一处试试

### 改坏 1：内容里是 `\r\n`

在第 1 步的代码上，删掉 `content = content.ReplaceLineEndings("\n");` 这一行，并且把 `Program.cs` 存成 Windows 换行（`\r\n`）。在 VS 2026 里用 Windows 默认设置保存的文件就是这样（⚠ VS 默认换行设置未实机验证）。

运行结果（模拟接口实测，沙箱里用 sed 把每行末尾加上 `\r` 模拟 Windows 换行）：

```
{"touser":"zhangsan","msgtype":"text","agentid":1000002,"text":{"content":"【报销审批通过】\r\n单号：BX20261216-008\r\n金额：1,280.00 元\r\n预计 3 个工作日内到账。"}}
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

每个换行前面多了一个 `\r`。接口照样返回成功（模拟接口不检查 `\r`），但官方文档要求的是 `\n`。手机上 `\r` 会不会显示成空行或怪字符，⚠ 未实机验证。这类问题在开发机上不一定出现（Linux 上的文件本来是 `\n`），换到 Windows 服务器上才冒出来，所以 `ReplaceLineEndings("\n")` 一律保留。

### 改坏 2：链接没有 `https://`

在第 2 步的代码上，把地址前面的 `https://` 去掉：

```csharp
string url = "oa.example.com/expense/view?no=BX20261216-008";
```

运行结果（模拟接口实测）：

```
{"touser":"zhangsan","msgtype":"text","agentid":1000002,"text":{"content":"【报销审批通过】\n单号：BX20261216-008\n<a href=\"oa.example.com/expense/view?no=BX20261216-008\">点这里查看审批详情</a>"}}
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

接口不检查链接的内容，照常成功。问题在点开的时候：没有协议头的地址在浏览器里是「相对地址」，企业微信不知道该去哪个网站找，多半打不开（⚠ 未实机验证）。官方文档在文本卡片和图文的 url 参数里写明「请确保包含了协议头（http/https）」，文本消息里的 A 标签按同样的要求写。真实程序里拼链接时，用 `Uri.TryCreate(url, UriKind.Absolute, out _)` 检查一下是不是完整地址。

### 改坏 3：不用本书的 json 设置

在第 2 步的代码上，把 `Serialize` 和 `PostAsJsonAsync` 里的 `json` 参数去掉：

```csharp
Console.WriteLine(JsonSerializer.Serialize(body));
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", body);
```

运行结果（模拟接口实测）：

```
{"touser":"zhangsan","msgtype":"text","agentid":1000002,"text":{"content":"\u3010\u62A5\u9500\u5BA1\u6279\u901A\u8FC7\u3011\n\u5355\u53F7\uFF1ABX20261216-008\n\u003Ca href=\u0022https://oa.example.com/expense/view?no=BX20261216-008\u0022\u003E\u70B9\u8FD9\u91CC\u67E5\u770B\u5BA1\u6279\u8BE6\u60C5\u003C/a\u003E"}}
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

`System.Text.Json` 默认把中文和 `<`、`>`、`"` 都写成 `\uXXXX`，A 标签变成了 `\u003Ca href=\u0022…`。按 JSON 标准这和原文等价，模拟接口也能解析。但企业微信全局错误码 40033 的说明是「不能包含 \uxxxx 格式的字符」，真实服务器会不会因此拒绝，用假 token 测不出来（⚠ 未实测）。第 6 章讲过本书一律用 `json` 设置原样发送，A 标签里尖括号多，这一点更要注意。

### 再试一个：content 为空

把 `text = new { content }` 改成 `text = new { content = "" }`，运行结果（模拟接口实测）：

```
发送失败：{"errcode":44004,"errmsg":"empty content, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=44004"}
```

44004 是「文本消息 content 参数为空」（全局错误码）。从数据库读的通知内容是 NULL 或空字符串时会遇到。⚠ 真实服务器返回 44004 未实测。

## 15.7 出错了怎么办

| errcode / 现象 | 含义 | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40014 | 不合法的 access_token | token 不对 | 重新调 gettoken（第 5 章） | ✅ 真实服务器 |
| 41001 | 缺少 access_token 参数 | 地址里没有 `?access_token=` | 检查地址 | ✅ 真实服务器 |
| 40013 | 不合法的 CorpID | 企业 ID 填错 | 第 2 章找企业 ID | ✅ 真实服务器 |
| 44004 | 文本消息 content 参数为空 | 内容变量是空的 | 发之前检查 `string.IsNullOrWhiteSpace` | 模拟接口；⚠ 真实服务器未实测 |
| 40008 | 不合法的 msgtype 参数 | `msgtype` 拼错，例如 `txt` | 写 `text` | 模拟接口（第 8 章）；⚠ 真实服务器未实测 |
| 40033 | 不合法的请求字符 | 请求里有 `\uXXXX` 格式的字符 | 用本书的 json 设置（15.6 改坏 3） | ⚠ 未实测 |
| 返回 0，消息只有前半截 | 超过 2048 字节被截断 | 内容太长 | 发之前用 `GetByteCount` 检查（15.5、练习 2） | 模拟接口；⚠ 真实服务器的截断位置未实测 |
| 返回 0，链接点不开 | 地址没有协议头，或者是手机访问不到的内网地址 | 拼地址出错 | 写完整的 `https://` 地址 | ⚠ 未实机验证 |
| 返回 0，微信里只看到几个字 | 应用设置了「在微工作台中始终进入主页」，微信端只收 20 字节 | 后台设置 | 关键信息放在第一行开头 | ⚠ 未实机验证 |
| 返回 0，invaliduser 有值 | 有人不在可见范围内 | 第 3 章 | 第 13 章 | 模拟接口（第 13 章）；⚠ 真实服务器未实测 |

错误码含义取自官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)（内容已转述）。模拟接口的英文 errmsg 是按含义写的，真实服务器的原文未实测。

---

## 🧱 类比

文本消息像公司前台给员工的**手写便条**：

| 手写便条 | 文本消息 |
|---|---|
| 便条纸只有那么大，写不下的就写不上 | 2048 字节，超出的被截掉，不会退回给你 |
| 每写完一项另起一行 | `\n` 换行 |
| 底下写「详情见 OA 系统第 X 页」 | A 标签，点了直接打开 |
| 便条上不能贴照片、不能用彩笔 | 要格式用 markdown（第 16 章），要图片用图文或图片消息 |
| 放进员工自己的信格，不贴在公告栏 | 出现在每个人和应用的单独会话里，不是群 |

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 接口成功，员工说日报只到一半 | 超过 2048 字节被截断，接口不报错 | 发之前 `Encoding.UTF8.GetByteCount` 检查 |
| 用 `content.Length <= 2048` 检查，还是被截断 | `Length` 数的是字符，一个汉字 3 字节 | 用 `GetByteCount`，不用 `Length` |
| 自己截断后最后一个字是乱码 | 按字节切 `byte[]` 切到了汉字中间 | 按 `Rune` 逐个字累加（练习 2） |
| 手机上显示出 `\n` 两个字符 | C# 里写成了 `"\\n"`，或者从配置文件读来的文字里本来就是反斜杠加 n | 字符串里要的是换行字符；配置文件里的可以 `.Replace("\\n", "\n")` |
| 原始字符串编译报错 | 开头 `"""` 后面没有换行，或某一行比结尾 `"""` 缩进少 | 开头 `"""` 后直接换行；每行至少和结尾 `"""` 一样缩进 |
| Windows 服务器上发出的内容多了 `\r` | 源文件换行是 `\r\n` | `ReplaceLineEndings("\n")` |

## 🎯 动手练习

### 练习 1：三行的合同到期提醒

给张三发一条合同到期提醒，正好三行：第一行「【合同到期提醒】」；第二行写合同号和到期日期；第三行是链接，显示「查看合同详情」，地址里带合同号。用原始字符串字面量写，href 的双引号不转义。

**验收标准**：

- 程序先把要发的内容打印出来，正好三行；
- 模拟接口收到的 JSON 里有两个 `\n`，href 两边是 `\"`；
- 发送成功，输出 msgid。

提示：原始字符串里要插值又要写双引号，用 `$"""`；如果内容里还有 `{` `}`，用 `$$"""`，插值写成 `{{变量}}`。

### 练习 2：超出 2048 字节时自己截断并加「…」

在第 3 步的基础上，发送前检查字节数：不超过 2048 原样发；超过时截到 2048 字节以内，最后加一个「…」，并且不能切出半个汉字。

**验收标准**：

- 输出截断前、截断后的字节数，截断后不超过 2048；
- 输出截断后的最后一行，最后一个字是完整的汉字，后面跟「…」；
- 模拟接口日志里**没有** `[截断]`。

提示：`string.EnumerateRunes()`、`Rune.Utf8SequenceLength`。

卡住了看文末参考答案。

## 📌 一句话总结

文本用 `\n` 换行、A 标签放链接；2048 字节超了只截断不报错，先自己算。

## 下一章

文本消息不能加粗、不能变色。[第 16 章](ch16-send-markdown.md)讲 markdown 消息：标题、加粗、三种颜色，以及哪些地方显示不了它。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：原始字符串字面量里双引号直接写；因为要插值，前面加 `$`。这里用了 `$$"""`，插值写成 `{{变量}}`，单个大括号原样保留，以后内容里出现 `{` 也不用改写法。`.ReplaceLineEndings("\n")` 直接接在字符串后面。

```csharp
// Ch15Demo\Program.cs（练习 1：三行的合同到期提醒，第三行是链接）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 三行内容。原始字符串字面量里双引号不用转义；用 $$""" 时插值写成 {{变量}}，单个 { } 原样保留
string contractNo = "HT-2026-0158";
string expireDate = "2026-12-31";
string url = $"https://oa.example.com/contract/view?no={contractNo}";
string content = $$"""
    【合同到期提醒】
    合同 {{contractNo}} 将于 {{expireDate}} 到期，请及时续签。
    <a href="{{url}}">查看合同详情</a>
    """.ReplaceLineEndings("\n");
Console.WriteLine(content);

var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "zhangsan",
    msgtype = "text",
    agentid = agentId,
    text = new { content },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
```

模拟接口实测输出：

```
【合同到期提醒】
合同 HT-2026-0158 将于 2026-12-31 到期，请及时续签。
<a href="https://oa.example.com/contract/view?no=HT-2026-0158">查看合同详情</a>
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口收到的请求体（`SHOWMOCK=1` 实测）：

```
{"touser":"zhangsan","msgtype":"text","agentid":1000002,"text":{"content":"【合同到期提醒】\n合同 HT-2026-0158 将于 2026-12-31 到期，请及时续签。\n<a href=\"https://oa.example.com/contract/view?no=HT-2026-0158\">查看合同详情</a>"}}
```

⚠ 手机上显示效果未实机验证，按官方文档，第三行只显示蓝色的「查看合同详情」。

### 练习 2 参考答案

思路：先整体算一次字节数，不超就直接返回。超了就给「…」留 3 个字节，用 `EnumerateRunes()` 一个字一个字地累加。`Rune` 代表一个完整的 Unicode 字符，表情符号这种在 C# 里占两个 `char` 的字也是一个 `Rune`；`Utf8SequenceLength` 是它的 UTF-8 字节数。加上下一个字会超过限额就停，所以不会切出半个字。

`CutUtf8` 是写在顶级语句末尾的本地函数（`static` 表示它不使用外面的变量），只是为了让主流程读起来短。

```csharp
// Ch15Demo\Program.cs（练习 2：发送前检查字节数，超出时自己截断并加「…」）
using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 和第 3 步一样的 40 行日报，2610 字节
var sb = new StringBuilder("【销售日报】\n");
for (int i = 1; i <= 40; i++)
    sb.Append($"第 {i} 行：华东区今日新签客户 3 家，回款 2 笔。\n");
string content = sb.ToString();
Console.WriteLine($"截断前 {Encoding.UTF8.GetByteCount(content)} 字节");

content = CutUtf8(content, 2048);
string lastLine = content.Split('\n')[^1];
Console.WriteLine($"截断后 {Encoding.UTF8.GetByteCount(content)} 字节，最后一行：{lastLine}");

// ② 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "zhangsan",
    msgtype = "text",
    agentid = agentId,
    text = new { content },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");

// 不超过 maxBytes 就原样返回；超过时一个字一个字地累加，给「…」留出 3 个字节
static string CutUtf8(string s, int maxBytes)
{
    if (Encoding.UTF8.GetByteCount(s) <= maxBytes) return s;
    const string more = "…";
    int limit = maxBytes - Encoding.UTF8.GetByteCount(more);
    var cut = new StringBuilder();
    int used = 0;
    // Rune 是一个完整的字符（表情符号也算一个），按它累加不会切出半个字
    foreach (Rune r in s.EnumerateRunes())
    {
        if (used + r.Utf8SequenceLength > limit) break;
        cut.Append(r.ToString());
        used += r.Utf8SequenceLength;
    }
    return cut + more;
}
```

模拟接口实测输出：

```
截断前 2610 字节
截断后 2047 字节，最后一行：第 32 行：华东…
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口日志里只有 `[收到]`，没有 `[截断]`。2047 不是 2048：限额是 2045（2048 减去「…」的 3 字节），「第 32 行：华东」正好 2044 字节，再加「区」就是 2047，超过 2045，所以停在「东」，加上「…」共 2047 字节。

日报这种按行组织的内容，更好的做法是**按整行**截断，最后一行写「（共 40 行，其余见附件）」；或者拆成几条发送。注意连续发多条会碰到第 29 章的频率限制。
