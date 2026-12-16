# 第 20 章 在消息里 @ 某个人或所有人

## 这一章解决什么问题

群里人一多，消息就容易被刷过去。「李四，报价单今天要交」这种针对某个人的事，只写在正文里，李四不一定看得到。手机上发消息时可以 @ 他，他的会话列表里会有醒目的提示。

程序发的消息也能 @ 人。这一章在第 19 章文本消息的基础上，只加一个字段，就能 @ 一个人、几个人或所有人。

## 开始之前

- 前面几章你已经会了：
  - 第 4–6 章：取 access_token、发 POST、检查 errcode；
  - 第 19 章：用 `appchat/send` 发文本消息，请求体是 `chatid` + `msgtype` + 同名字段 `text`。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。练习 1 要用第 9 章的 SQL Server 表 `dbo.WeComAppChat`。
- 本章预计用时：30 分钟。

本章的新概念有三个：**`mentioned_list`**、**`@all`**、**`<@userid>`**。

---

## 20.1 两种 @ 写法

**白话定义**：@ 某人（mention，提醒）就是在群消息里点名。被 @ 的人会收到特别的提醒（⚠ 提醒的具体样子、群设了免打扰时还提不提醒，都未实机验证）。

官方文档 [应用推送消息](https://developer.work.weixin.qq.com/document/path/90248) 给文本消息提供了两种 @ 写法（内容已转述）：

| 写法 | 写在哪里 | 官方说明 |
|---|---|---|
| `mentioned_list` 字段 | `text` 对象里，和 `content` 并列 | 成员账号（userid）的列表，提醒群里的这些成员；特殊值 `@all` 提醒所有人 |
| `<@userid>` 扩展语法 | 直接写在 `content` 正文里 | 在正文中 @ 群成员，企业微信 **5.0.6 及以上版本**支持 |

![在文本消息里 @ 人的两种写法](images/ch20-01-两种@写法.png)

两种写法的对比：

| | `mentioned_list` | `<@userid>` |
|---|---|---|
| @ 显示在哪里 | 官方文档没写（⚠ 未实机验证） | 写在正文哪里就显示在哪里 |
| 能不能 @ 所有人 | 能，写 `"@all"` | 官方文档没写 `<@all>` 的写法（⚠ 未核实） |
| 客户端版本要求 | 官方文档没写 | 5.0.6 及以上，旧版本显示成什么样未实机验证 |
| 其他消息类型 | 只有 text 有这个字段 | text 和 markdown（第 21 章）的 content 都支持 |

两种写法填的都是**账号**（userid），比如 `lisi`，不是姓名「李四」。群里显示的是姓名，由企业微信按账号查出来。

被 @ 的人和没被 @ 的人，看到的区别主要在会话列表里：

![同一条消息，在三个成员的会话列表里](images/ch20-02-被提醒和没被提醒的人.png)

**用在什么场景**：

| 场景 | 用哪种 |
|---|---|
| 某个任务的负责人要处理 | @ 一个人 |
| 几个人要一起准备 | @ 几个人，`mentioned_list` 里放几个账号 |
| 全员必须知道的通知（停电、放假、紧急会议） | @all |

**什么时候不该用**：

| 情况 | 原因 |
|---|---|
| 每条消息都 @all | 成员会习惯性忽略，真正紧急时反而不起作用；也打扰人 |
| 只通知一个人、不需要别人知道 | 不用在群里 @，用应用消息直接发给他（第 1 章 1.4 节） |
| 要 @ 的人不在这个群里 | 他看不到这个群的消息，@ 了也收不到（20.5 节） |

## 20.2 接口原始格式

还是第 19 章的接口，`text` 里多一个字段：

```
POST https://qyapi.weixin.qq.com/cgi-bin/appchat/send?access_token=ACCESS_TOKEN
```

```json
{
  "chatid": "proj2026",
  "msgtype": "text",
  "text": {
    "content": "请今天下班前把客户报价单发到群里。",
    "mentioned_list": ["lisi"]
  }
}
```

| 参数 | 必填 | 说明 |
|---|---|---|
| text.content | 是 | 消息内容，最长 2048 字节（第 19 章）。可以写 `<@userid>` |
| text.mentioned_list | 否 | 字符串数组，每个元素是一个成员账号；`"@all"` 表示所有人 |

返回和第 19 章一样，只有 errcode 和 errmsg。官方文档没有写 `mentioned_list` 最多放几个人，也没有写填了不在群里的账号会怎样（⚠ 未核实）。

用 curl 带假 token 调一次。在 `D:\wecom-chat` 里新建 `mention.json`（UTF-8），内容是：

```json
{"chatid":"proj2026","msgtype":"text","text":{"content":"请李四今天下班前提交周报","mentioned_list":["lisi"]}}
```

```
PS D:\wecom-chat> curl.exe -s -X POST -H "Content-Type: application/json" -d "@mention.json" "https://qyapi.weixin.qq.com/cgi-bin/appchat/send?access_token=abc123"
```

运行结果（✅ 真实服务器）：

```
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797461824603992039898520], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
```

和第 19 章 19.3 节一样，凭证不对时服务器不看请求体。

## 20.3 第 1 步：@ 一个人

### 代码

在 `D:\wecom-chat` 里新建项目 `Ch20Demo`（`dotnet new console -n Ch20Demo`，再 `cd Ch20Demo`，和第 19 章 19.4 节一样），`Program.cs` 整个替换成：

```csharp
// Ch20Demo\Program.cs（第 1 步：@ 一个人）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 和第 19 章一样发文本消息，只在 text 里多一个 mentioned_list：
//    要提醒的人的账号（userid），是数组，不是姓名
var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "text",
    text = new
    {
        content = "请今天下班前把客户报价单发到群里。",
        mentioned_list = new[] { "lisi" },
    },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine("消息已发出，提醒了 lisi");
```

### 运行结果（模拟接口实测）

```
PS D:\wecom-chat\Ch20Demo> dotnet run
消息已发出，提醒了 lisi
```

模拟接口收到的请求体（`SHOWMOCK=1` 实测，中文原样发出，第 5 章 5.4 节）：

```json
{"chatid":"proj2026","msgtype":"text","text":{"content":"请今天下班前把客户报价单发到群里。","mentioned_list":["lisi"]}}
```

⚠ 真实企业的成功输出、李四手机上的提醒样子都未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `text = new { content = ..., mentioned_list = ... }` | `mentioned_list` 和 `content` 放在同一个匿名对象里，所以 JSON 里它在 `text` 里面 |
| `new[] { "lisi" }` | C# 数组序列化成 JSON 数组 `["lisi"]`。只有一个人也要写成数组 |
| `mentioned_list` 这个名字 | 匿名对象的属性名原样变成 JSON 字段名，带下划线也没关系（第 5 章 5.2 节） |

### 换成 `<@userid>` 写法

把 content 改成下面这样，并删掉 `mentioned_list` 那一行：

```csharp
        content = "<@lisi> 请今天下班前把客户报价单发到群里。",
```

运行结果（模拟接口实测）仍是「消息已发出，提醒了 lisi」，因为最后一行的提示文字是写死的。模拟接口收到的 content 是：

```
"content":"<@lisi> 请今天下班前把客户报价单发到群里。"
```

`<@lisi>` 原样发了出去。`System.Text.Json` 的默认设置会把 `<`、`>` 写成 `\u003C`、`\u003E`，本书的程序传了 json 设置，所以不会（第 5 章 5.4 节）。⚠ 真实服务器对 `<@userid>` 的处理未实机验证。

两种写法同时用（正文里写 `<@lisi>`，`mentioned_list` 里也放 `lisi`）会不会 @ 两次，⚠ 未实机验证。本书建议一条消息只用一种写法。

## 20.4 第 2 步：@ 所有人

### 代码

`Program.cs` 整个替换成：

```csharp
// Ch20Demo\Program.cs（第 2 步：@ 所有人）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② "@all" 是一个特殊的值，表示提醒群里所有人。前面的 @ 不能省
var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "text",
    text = new
    {
        content = "明天上午 9 点在 3 楼会议室开项目启动会，全员参加。",
        mentioned_list = new[] { "@all" },
    },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine("消息已发出，提醒了所有人");
```

### 运行结果（模拟接口实测）

```
消息已发出，提醒了所有人
```

模拟接口收到的请求体：

```json
{"chatid":"proj2026","msgtype":"text","text":{"content":"明天上午 9 点在 3 楼会议室开项目启动会，全员参加。","mentioned_list":["@all"]}}
```

### 拆解

| 要点 | 说明 |
|---|---|
| `"@all"` 是约定好的特殊值 | 官方文档写明 `@all` 表示提醒所有人，它不是某个人的账号 |
| 写成 `"all"` 不行 | 少了 @，就不是官方约定的特殊值了（20.5 改坏 3） |
| 能不能和账号混着写 | 例如 `["@all", "lisi"]`。官方的请求示例就是 `["wangqing","@all"]` 这样混着写的，效果 ⚠ 未实机验证 |
| 次数限制 | 官方文档 90248 没有写 @all 的次数限制（⚠ 未核实） |

## 20.5 改坏一处试试

下面几种错误写法，模拟接口都返回成功，因为模拟接口不检查 `mentioned_list`。它们说明了一件事：**errcode 是 0 只代表消息发出去了，不代表 @ 生效了**。

![mentioned_list 的对错写法](images/ch20-03-mentioned_list的对错写法.png)

### 改坏 1：@ 一个不在群里的人

proj2026 的成员是张三、李四、王五。把 `"lisi"` 改成不在群里的 `"zhaoliu"`：

```csharp
        mentioned_list = new[] { "zhaoliu" },
```

运行结果（模拟接口实测）：

```
消息已发出，提醒了 lisi
```

两个问题：

1. 接口返回成功。真实服务器会不会报错，⚠ 未实测。即使不报错，赵六不在群里，看不到这条消息，@ 也就没有意义。
2. 程序最后一行写死了「提醒了 lisi」，改了账号却没改提示文字，输出就是错的。把要 @ 的账号放进一个变量，提示文字也用这个变量，才不会对不上。

要避免 @ 错人，发之前用第 11 章的 `appchat/get` 查一下群成员，确认账号在 `userlist` 里。

### 改坏 2：写成字符串，不是数组

```csharp
        mentioned_list = "lisi",
```

C# 照样编译通过，JSON 变成 `"mentioned_list":"lisi"`。模拟接口返回成功（模拟接口实测）。官方文档写的是「userid 的列表」，真实服务器对字符串会报 40035（不合法的参数）、40058（请求参数不合法）还是忽略，⚠ 未实测。

### 改坏 3：@all 少了 @

把第 2 步的 `"@all"` 改成 `"all"`，模拟接口返回成功（模拟接口实测），请求体里是 `"mentioned_list":["all"]`。它不是官方约定的 `@all`，不会起到提醒所有人的作用（⚠ 真实服务器怎样处理未实测）。

另外两种在图里的错误写法也在模拟接口上试过：`["李四"]`（填了姓名）和把 `mentioned_list` 放到第一层，都返回成功。

## 20.6 出错了怎么办

| 现象 | 原因 | 处理办法 | 实测 |
|---|---|---|---|
| errcode 40014 / 41001 | access_token 不对或缺失 | 同第 19 章 | ✅ 真实服务器 |
| 返回 0，被 @ 的人没有提醒 | 填了姓名而不是账号；写成了字符串；`mentioned_list` 放错了层；对方不在群里 | 对照 20.5 节的图逐项检查；用 `appchat/get` 确认对方在群里 | 模拟接口（都返回 0）；⚠ 手机上的表现未实机验证 |
| 正文里原样显示 `<@lisi>` | 对方客户端低于 5.0.6；或者 `<@` 后面写的不是账号 | 让对方升级客户端；或者改用 `mentioned_list` | ⚠ 未实机验证 |
| 40035 / 40058 | 参数不合法（可能是 `mentioned_list` 格式不对） | 确认是字符串数组 | ⚠ 未实测，错误码含义取自全局错误码 90313 |

---

## 🧱 类比

`mentioned_list` 很像 Outlook 邮件的**收件人和抄送**：

| 邮件 | 群消息 |
|---|---|
| 邮件发到一个邮件组，组里每个人都收到 | 消息发到群里，群成员都看到 |
| 正文里只打「李四」两个字，Outlook 不会特别提醒他 | 正文里只写「李四」两个字，不会触发提醒 |
| 把李四放进收件人，他的收件箱会标出来 | 把 `lisi` 放进 `mentioned_list`，他的会话列表有 @ 提示 |
| 收件人要填邮箱地址，不是姓名 | `mentioned_list` 要填账号，不是姓名 |

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| @ 了没反应 | `mentioned_list` 里填的是姓名 | 填账号（userid），群成员的账号可以用 `appchat/get` 查 |
| @ 了没反应，接口返回 0 | 对方不在这个群里 | 发前用 `appchat/get` 检查 |
| 正文显示 `<@lisi>` 原文 | 对方客户端版本低于 5.0.6（⚠ 未实机验证） | 用 `mentioned_list` |
| 每条都 @all，大家不看了 | 提醒太多 | @all 只用于全员必须知道的事 |
| 请求体里看到 `\u003C@lisi\u003E` | `PostAsJsonAsync` 没传 json 设置，默认设置把 `<` `>` 转义了 | 传第三个参数 json（第 5 章 5.4 节） |

## 🎯 动手练习

### 练习 1：从数据库读负责人并 @ 他

第 9 章的 `dbo.WeComAppChat` 表里有群主账号 `OwnerId`。把 proj2026 的群主当作负责人：从表里读出他的账号，发一条「本周项目周报还没有提交，请负责人今天处理。」并 @ 他。

**验收标准**：

- 账号是从表里读的，不是写死的；
- 用参数化查询，只读 `IsActive = 1` 的群；
- 表里查不到这个群时，输出提示并且不发消息；
- 输出「消息已发出，提醒了 zhangsan」（账号以你表里的为准）。

### 练习 2：@ 两个人

发一条「客户明天来验收，请两位今天把演示环境准备好。」，同时 @ 李四和王五。

**验收标准**：模拟接口收到的请求体里是 `"mentioned_list":["lisi","wangwu"]`。

卡住了看文末参考答案。

## 📌 一句话总结

在 text 里加 mentioned_list 填账号数组，@all 提醒所有人。

## 下一章

文本消息只能是纯文字。想让重点加粗、价格标颜色、加一个链接，用[第 21 章](ch21-send-markdown.md)的 markdown 消息。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：先查库，再调接口。查库和第 9 章一样用 `SqlConnection` + 参数化 `SqlCommand`，只取一个值用 `ExecuteScalar()`，查不到时它返回 `null`，`as string` 把结果转成 `string?`。读出来的账号直接放进 `new[] { ownerId }`。

项目要先装两个 NuGet 包（第 9 章 9.3 节讲过）：

```
PS D:\wecom-chat\Ch20Demo> dotnet add package Microsoft.Data.SqlClient --version 7.1.1
PS D:\wecom-chat\Ch20Demo> dotnet add package System.Security.Cryptography.Pkcs --version 10.0.16
```

```csharp
// Ch20Demo\Program.cs（练习 1：从数据库读群的负责人，发消息时 @ 他）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";
string chatId = "proj2026";

// ① 从第 9 章的 dbo.WeComAppChat 表读出这个群的群主账号，当作负责人
string? ownerId;
using (var conn = new SqlConnection(connStr))
{
    conn.Open();
    var cmd = new SqlCommand("SELECT OwnerId FROM dbo.WeComAppChat WHERE ChatId = @ChatId AND IsActive = 1", conn);
    cmd.Parameters.AddWithValue("@ChatId", chatId);
    ownerId = cmd.ExecuteScalar() as string;      // 查不到时是 null
}
if (ownerId == null) { Console.WriteLine($"表里没有启用中的群 {chatId}"); return; }

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ② 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ③ 读出来的账号放进 mentioned_list
var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = chatId,
    msgtype = "text",
    text = new
    {
        content = "本周项目周报还没有提交，请负责人今天处理。",
        mentioned_list = new[] { ownerId },
    },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine($"消息已发出，提醒了 {ownerId}");
```

还没做第 9 章、库里没有 `dbo.WeComAppChat` 的话，先在 SSMS 里对 `WeComDemo` 库执行下面的脚本（⚠ SSMS 界面操作未实机验证）：

```sql
-- 第 9 章的群表和本书示例企业的两个群（已经按第 9 章建过表、存过数据的，不用执行）
CREATE TABLE dbo.WeComAppChat (
    ChatId     VARCHAR(32)   NOT NULL PRIMARY KEY,
    ChatName   NVARCHAR(50)  NOT NULL,
    OwnerId    VARCHAR(64)   NOT NULL,
    Purpose    NVARCHAR(100) NULL,
    CreateTime DATETIME2     NOT NULL DEFAULT SYSDATETIME(),
    IsActive   BIT           NOT NULL DEFAULT 1
);

INSERT INTO dbo.WeComAppChat (ChatId, ChatName, OwnerId, Purpose) VALUES
('proj2026', N'2026年超声项目群', 'zhangsan', N'超声项目通知'),
('notice01', N'销售部通知群', 'wangwu', N'销售部日常通知');
```

运行结果（沙箱里的 SQL Server 2022 + 模拟接口实测，执行了上面的脚本）：

```
消息已发出，提醒了 zhangsan
```

模拟接口收到的请求体（`SHOWMOCK=1` 实测），从库里读出的 `zhangsan` 进了 `mentioned_list`：

```
{"chatid":"proj2026","msgtype":"text","text":{"content":"本周项目周报还没有提交，请负责人今天处理。","mentioned_list":["zhangsan"]}}
```

⚠ 真实企业的成功输出未实机验证。

本书的示例数据里，第 9 章建群时 proj2026 的群主是 zhangsan。如果第 16 章换过群主，记得数据库里的 OwnerId 也要同步改，否则 @ 的就是原来的群主。

### 练习 2 参考答案

思路：`mentioned_list` 本来就是数组，放两个账号就行。

```csharp
// Ch20Demo\Program.cs（练习 2：@ 两个人）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 数组里放两个账号，就提醒两个人
var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "text",
    text = new
    {
        content = "客户明天来验收，请两位今天把演示环境准备好。",
        mentioned_list = new[] { "lisi", "wangwu" },
    },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine("消息已发出，提醒了 lisi、wangwu");
```

模拟接口实测输出：

```
消息已发出，提醒了 lisi、wangwu
```

模拟接口收到的请求体：

```json
{"chatid":"proj2026","msgtype":"text","text":{"content":"客户明天来验收，请两位今天把演示环境准备好。","mentioned_list":["lisi","wangwu"]}}
```
