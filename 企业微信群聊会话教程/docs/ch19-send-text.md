# 第 19 章 发文本消息

## 这一章解决什么问题

群建好了、成员也管好了，接下来要做的就是往群里发通知。第 10 章为了让新群出现在会话列表里，已经发过一条最简单的欢迎消息，当时只说了「照着写」。这一章把发消息的接口 `appchat/send` 从头讲清楚：请求体为什么是那个样子、多行文字怎样写、长度上限 2048 字节到底能放多少字。

后面第 20–28 章的各种消息（@ 人、markdown、卡片、图文、图片、文件……）都用同一个接口，只是请求体里换一个字段。这一章的结构弄懂了，后面每章只需要看「换了什么」。

## 开始之前

- 前面几章你已经会了：
  - 第 4–6 章：取 access_token，用 `PostAsJsonAsync` + 匿名对象发 POST 请求，用 `JsonNode` 读返回，检查 `errcode`；
  - 第 7、8 章：建群，chatid 的规则；
  - 第 10 章：建群后马上发一条消息，让群出现在成员的会话列表里；
  - 第 18 章：停用的群不再发消息。本章的程序直接往模拟接口里已有的群 `proj2026` 发，不读数据库；第 30 章把「发送前检查 IsActive」和发消息组合起来。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。不需要 SQL Server。
- 本章预计用时：50 分钟。

本章的新概念有三个：**`appchat/send`**、**`msgtype`**、**文本消息**。

---

## 19.1 场景和限制

**白话定义**：`appchat/send`（应用推送消息）让你的程序以应用（本书是「群通知助手」）的名义，往一个**由这个应用建的群**里发一条消息。群里所有成员都能看到，可以在下面回复。

文本消息（text）是最简单的一种：一段纯文字，可以换行，不能加粗、不能变颜色。

**用在什么场景**：

| 场景 | 为什么用文本消息 |
|---|---|
| 会议、值班、放假之类的短通知 | 几行字就说清楚，不需要格式 |
| 系统检查、定时任务的结果 | 程序拼一段文字发出去，最省事 |
| 要 @ 某个人的提醒 | 文本消息支持 @ 人（第 20 章） |

**什么时候不该用**：

| 情况 | 更合适的做法 |
|---|---|
| 只通知某一两个人，不需要他们在群里讨论 | 用「应用消息」直接发给个人（接口 `message/send`，第 1 章 1.4 节） |
| 要发的群是手机上手动拉的 | `appchat/send` 只能发到本应用建的群，别的群返回 86008。手动拉的群用群机器人 |
| 内容要突出重点（加粗、颜色、标题） | 用第 21 章的 markdown 消息 |
| 内容是一张单据，点开要看详情 | 用第 22 章的文本卡片 |

官方文档写明的限制（来源：[应用推送消息](https://developer.work.weixin.qq.com/document/path/90248)，内容已转述）：

| 限制 | 内容 |
|---|---|
| 谁能调用 | 只有自建应用，可见范围必须是根部门（第 2 章） |
| 能发到哪些群 | chatid 代表的群必须是这个应用建的 |
| 文本长度 | content 最长 2048 个**字节**（19.6 节） |
| 企业发送量 | 每个企业每分钟不超过 2 万人次。100 人的群发一条算 100 人次 |
| 每个成员收到的条数 | 每个成员在群里收到同一个应用的消息不超过 200 条/分钟、1 万条/天，**超过的被丢弃，接口不报错**（第 29 章） |

## 19.2 原理：一个接口，九种消息

`appchat/send` 能发九种 `msgtype`：text、image、voice、video、file、textcard、news、mpnews、markdown。它们共用一个接口地址，请求体的结构都一样：

| 层次 | 字段 | 说明 |
|---|---|---|
| 第一层 | `chatid` | 发到哪个群 |
| 第一层 | `msgtype` | 消息类型（message type）：这一条是哪种消息 |
| 第一层 | **和 msgtype 同名的字段** | `msgtype` 是 `text`，就放一个 `text` 对象；是 `markdown`，就放一个 `markdown` 对象。这种消息自己的内容都在这个对象里 |
| 第一层 | `safe` | 是否保密消息，0 或 1，不传就是 0（第 26 章） |

下面这张图是本章第 1 步的请求体，以及它发到群里以后的样子：

![请求体里的字段，对应群里的什么](images/ch19-01-请求体和显示效果.png)

用 SQL Server 对照：这很像一张「消息」表用 `msgtype` 列区分类型，每种类型的具体内容放在各自的子表里。`msgtype` 说「去哪个子表找内容」，同名字段就是那张子表里的一行。`msgtype` 写的和实际放的字段对不上，服务器就找不到内容。

图里 ④ 要单独说一下：请求体里**没有**「发送人」字段。消息以哪个应用的名义发，取决于地址里的 access_token 是用哪个应用的 Secret 换来的。所以在群里，这条消息显示的名字和头像是「群通知助手」的，不是你个人的。

## 19.3 接口原始格式

### 请求

```
POST https://qyapi.weixin.qq.com/cgi-bin/appchat/send?access_token=ACCESS_TOKEN
```

请求体（文本消息）：

```json
{
  "chatid": "proj2026",
  "msgtype": "text",
  "text": {
    "content": "周五下午 3 点在 3 楼会议室开项目例会，请准时参加。"
  },
  "safe": 0
}
```

| 参数 | 位置 | 必填 | 说明 |
|---|---|---|---|
| access_token | 地址 | 是 | 第 4 章取得的调用凭证 |
| chatid | 请求体 | 是 | 群的编号，必须是本应用建的群 |
| msgtype | 请求体 | 是 | 文本消息固定写 `text` |
| text.content | 请求体 | 是 | 消息内容，最长 2048 个字节。可以换行，换行符在 JSON 里写成 `\n` |
| text.mentioned_list | 请求体 | 否 | 要 @ 的成员账号列表（第 20 章） |
| safe | 请求体 | 否 | 是否保密消息，0 否、1 是，默认 0 |

### 返回

```json
{ "errcode": 0, "errmsg": "ok" }
```

| 字段 | 说明 |
|---|---|
| errcode | 0 表示成功 |
| errmsg | 成功时是 `ok` |

返回里只有这两个字段，**没有消息 ID**。没有 ID，程序就没法指定撤回哪一条，也查不到谁读了。官方文档 90248 里没有撤回群消息的接口（⚠ 应用消息的撤回接口 `message/recall` 能不能用于群消息，未核实）。所以发之前要检查好内容。

格式依据官方文档 [应用推送消息](https://developer.work.weixin.qq.com/document/path/90248)。

### 先用 curl 问一次真实服务器

把上面的请求体存成 `D:\wecom-chat\send.json`（做法和第 1 章 1.6 节存 `body.json` 一样：用记事本新建，保存时编码选 UTF-8），然后在 PowerShell 里进入 `D:\wecom-chat`，用假 token 调一次：

```
PS D:\wecom-chat> curl.exe -s -X POST -H "Content-Type: application/json" -d "@send.json" "https://qyapi.weixin.qq.com/cgi-bin/appchat/send?access_token=abc123"
```

运行结果（✅ 真实服务器）：

```
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797454443598871606082052], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
```

去掉 `?access_token=abc123` 再调一次，得到 41001（✅ 真实服务器）：

```
{"errcode":41001,"errmsg":"access_token missing, hint: [1797454444353654280947724], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=41001"}
```

和第 1 章一样，服务器先查凭证，凭证不对就不看请求体。以上是在 Linux 沙箱里用 curl 实测的，Windows 上的 `curl.exe` 结果相同（⚠ Windows 上未实机验证）。

## 19.4 第 1 步：发一条文字

### 建项目

```
PS D:\wecom-chat> dotnet new console -n Ch19Demo
PS D:\wecom-chat> cd Ch19Demo
```

在 VS 2026 里建项目的菜单路径见第 4 章 4.2 节。

### 代码

把 `Program.cs` 整个替换成：

```csharp
// Ch19Demo\Program.cs（第 1 步：往 proj2026 发一条文字）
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

// ② 发消息：chatid 说发到哪个群，msgtype 说是哪种消息，
//    再放一个和 msgtype 同名的字段 text，里面是这种消息自己的内容
var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "text",
    text = new { content = "周五下午 3 点在 3 楼会议室开项目例会，请准时参加。" },
}, json);

// ③ 发消息的返回只有 errcode 和 errmsg，没有别的字段
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine("消息已发出");
```

### 运行

```
PS D:\wecom-chat\Ch19Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
消息已发出
```

**看到什么算对**：只输出这一行，没有打印 errcode 不为 0 的 JSON。

本书的「模拟接口」是一个按官方文档格式返回数据的本机小程序，示例企业的成员和群都在里面；想在自己电脑上运行它，见[附录 C](appendix-c-debugging.md) C.5 节。下面的 `SHOWMOCK=1` 指让模拟接口把收到的请求打印出来。

模拟接口收到的请求体（`SHOWMOCK=1` 实测；程序用了 json 设置，中文原样发出，第 5 章 5.4 节）：

```json
{"chatid":"proj2026","msgtype":"text","text":{"content":"周五下午 3 点在 3 楼会议室开项目例会，请准时参加。"}}
```

⚠ 真实企业的成功输出未实机验证。成功后张三、李四、王五的企业微信里，「2026年超声项目群」会出现一条「群通知助手」发的消息，样子见 19.2 节的图（⚠ 手机上的显示效果未实机验证）。

连真实服务器运行（`corpId` 还是示例值时）会在第 ① 步停下，输出（✅ 真实服务器）：

```
{"errcode":40013,"errmsg":"invalid corpid, hint: [1797454535445411682615192], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

### 拆解

| 代码 | 作用 |
|---|---|
| `chatid = "proj2026"` | 发到哪个群。真实程序里从第 9 章的 `dbo.WeComAppChat` 表里取 |
| `msgtype = "text"` | 告诉服务器：这是文本消息，内容去 `text` 字段里找 |
| `text = new { content = "..." }` | 匿名对象里再套一个匿名对象，序列化后就是 JSON 里的 `"text":{"content":"..."}`。嵌套几层，JSON 就有几层 |
| 没写 `safe` | 不传就是 0（不是保密消息）。匿名对象里不写的字段，JSON 里就没有 |
| `result!["errcode"]` | 发消息的返回只有 errcode 和 errmsg，判断它是不是 0 就够了 |

## 19.5 第 2 步：多行文字

通知往往有好几行：标题、时间、地点、议程。官方文档说 content 里换行要用「转义过的 `\n`」。这是指 **JSON 文本里**写成反斜杠加 n 两个字符。你在 C# 里不用自己写反斜杠，只要字符串里有真正的换行符，`PostAsJsonAsync` 序列化时会自动把它写成 `\n`。

C# 里写多行字符串有两种办法：

| 写法 | 例子 | 适合 |
|---|---|---|
| 普通字符串里写 `\n` | `"时间：周五\n地点：3 楼"` | 两三行，或者每行要拼变量 |
| 原始字符串字面量（raw string literal，C# 11 起） | 三个双引号 `"""` 开头和结尾，中间直接换行写 | 行数多、要和发出去的样子一眼对上 |

原始字符串字面量的三条规则（和你熟悉的 `@"..."` 逐字字符串不同）：

| 规则 | 说明 |
|---|---|
| 写多行时，开头的 `"""` 后面必须直接换行 | 内容从下一行开始 |
| 结尾的 `"""` 单独占一行 | 它前面有几个空格，每一行开头就去掉几个空格。所以代码可以照常缩进，缩进不会进到消息里 |
| 里面的双引号不用转义 | 写 `"` 就是 `"`。第 21、22 章的 markdown 和卡片里有很多双引号，这一点很省事 |

还有一个坑：**源代码文件的换行符会原样进到字符串里**。VS 在 Windows 上保存的 `.cs` 文件，换行一般是 `\r\n`（回车 + 换行）两个字符，不是官方文档说的 `\n`。所以拼好以后用 `ReplaceLineEndings("\n")` 统一换成 `\n`。`ReplaceLineEndings` 是 .NET 6 起字符串自带的方法，把字符串里所有的换行（`\r\n`、`\r`、`\n`）都换成括号里给的写法，返回新字符串。

![源代码里的换行，怎样变成群里的换行](images/ch19-03-多行文字怎样变成换行.png)

### 代码

`Program.cs` 整个替换成：

```csharp
// Ch19Demo\Program.cs（第 2 步：发多行文字，发之前检查长度）
using System.Net.Http.Json;
using System.Text;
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

// ② 多行文字用原始字符串字面量（三个双引号）来写，源代码里怎么换行，消息里就怎么换行。
//    结尾的 """ 前面有几个空格，每一行开头就去掉几个空格
string content = """
    【项目例会通知】
    时间：周五下午 3 点
    地点：3 楼会议室
    议程：
    1. 上周进度回顾
    2. 下周计划
    请准时参加。
    """;

// ③ Windows 上源文件的换行是 \r\n，统一换成文档要求的 \n
content = content.ReplaceLineEndings("\n");

// ④ 官方限制是 2048 个字节，不是 2048 个字。按 UTF-8 数字节，超了就不发
int bytes = Encoding.UTF8.GetByteCount(content);
Console.WriteLine($"共 {content.Length} 个字符，{bytes} 个字节");
if (bytes > 2048) { Console.WriteLine("超过 2048 字节，没有发送"); return; }

// ⑤ 发送，和第 1 步一样
var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "text",
    text = new { content },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine("消息已发出");
```

### 运行结果（模拟接口实测）

```
共 59 个字符，143 个字节
消息已发出
```

模拟接口收到的 content（`SHOWMOCK=1` 实测，节选）：

```
"content":"【项目例会通知】\n时间：周五下午 3 点\n地点：3 楼会议室\n议程：\n1. 上周进度回顾\n2. 下周计划\n请准时参加。"
```

7 行之间是 6 个 `\n`，最后一行后面没有换行：原始字符串字面量不包含结尾 `"""` 前面的那个换行。

⚠ 手机上的显示效果未实机验证，按官方文档，每个 `\n` 显示成一次换行，见上图右侧。

### 拆解

| 代码 | 作用 |
|---|---|
| `string content = """ ... """;` | 原始字符串字面量。每行开头的 4 个空格被去掉，因为结尾的 `"""` 前面正好是 4 个空格 |
| `content.ReplaceLineEndings("\n")` | 把字符串里的 `\r\n`、`\r`、`\n` 一律换成 `\n`。Linux、macOS 上本来就是 `\n`，执行这一句也没坏处 |
| `Encoding.UTF8.GetByteCount(content)` | 按 UTF-8 编码算出这段文字占多少字节（19.6 节） |
| `text = new { content }` | 匿名对象的简写：属性名取变量名，等于 `new { content = content }` |

在沙箱里把 `Program.cs` 改成 `\r\n` 换行、去掉 `ReplaceLineEndings` 那一行再运行（模拟接口实测），输出变成 `共 65 个字符，149 个字节`，多出的 6 个字符就是 6 个 `\r`，模拟接口收到的是 `【项目例会通知】\r\n时间：…`。模拟接口照样返回成功，真实服务器和手机怎样处理 `\r` 未实机验证。

## 19.6 拆解：2048 字节的上限

官方文档写的是 content「最长不超过 2048 个字节」。字节（byte）和字数不是一回事：企业微信按 UTF-8 编码计算，英文字母、数字、空格、换行各占 1 个字节，常用汉字和中文标点各占 3 个字节。

![2048 是字节数，不是字数](images/ch19-02-2048字节怎么算.png)

| 内容 | 2048 字节能放多少 |
|---|---|
| 全是英文字母和数字 | 2048 个 |
| 全是汉字 | 682 个（682 × 3 = 2046） |
| 第 2 步的例会通知 | 59 个字符占 143 字节，还很宽裕 |

C# 里两个容易混的写法：

| 写法 | 「好」算几 | 用途 |
|---|---|---|
| `content.Length` | 1 | 数字符个数（准确说是 UTF-16 代码单元个数，表情符号算 2） |
| `Encoding.UTF8.GetByteCount(content)` | 3 | 数 UTF-8 字节数，和企业微信的算法一致 |

用 SQL Server 对照：`LEN(N'好')` 是 1，`DATALENGTH(N'好')` 是 2（nvarchar 是 UTF-16）；企业微信数的是 UTF-8 字节，和这两个都不一样。

为什么要在发之前自己检查？超长时服务器返回 45002（19.7 改坏 3），程序也能知道。但在本地先检查有两个好处：一是能在日志里写清楚「多少字节、超了多少」，二是可以在发送前就决定怎么处理（截断，或者像练习 1 那样拆成几条）。

在第 2 步的 content 前面加上 700 个「好」再运行（模拟接口实测）：

```
共 759 个字符，2243 个字节
超过 2048 字节，没有发送
```

程序在本地就停下了，没有调接口。

## 19.7 改坏一处试试

### 改坏 1：msgtype 写错

把第 1 步的 `msgtype = "text"` 改成 `msgtype = "txt"`：

```csharp
    msgtype = "txt",
```

运行结果（模拟接口实测）：

```
{"errcode":40008,"errmsg":"invalid message type, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40008"}
```

40008 是「不合法的 msgtype 参数」（全局错误码 90313）。注意 C# 编译器帮不了你：`msgtype` 的值是字符串，写成什么都能编译通过。真实服务器上用假 token 调用只会得到 40014（✅ 真实服务器，凭证先被检查）；用真 token 时返回 40008 是按全局错误码推断的，⚠ 未实测。

### 改坏 2：content 为空

把 content 改成空字符串：

```csharp
    text = new { content = "" },
```

运行结果（模拟接口实测）：

```
{"errcode":44004,"errmsg":"empty content, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=44004"}
```

44004 是「文本消息 content 参数为空」。程序拼消息时某个变量是空的（比如从数据库读的通知内容是 NULL），就会遇到它。⚠ 真实服务器返回 44004 未实测，错误码取自全局错误码文档。

### 改坏 3：超过 2048 字节

把 content 改成 700 个「好」（2100 字节）：

```csharp
    text = new { content = new string('好', 700) },
```

运行结果（模拟接口实测）：

```
{"errcode":45002,"errmsg":"content size out of limit, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=45002"}
```

45002 是「消息内容大小超过限制」，全局错误码文档里写明文本消息最长 2048 字节。700 个汉字看起来不多，已经超了。⚠ 真实服务器返回 45002 未实测。

## 19.8 出错了怎么办

| errcode | errmsg（开头部分） | 原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40014 | invalid access_token | access_token 不对 | 重新调 gettoken | ✅ 真实服务器 |
| 41001 | access_token missing | 地址里没有 access_token | 检查 `?access_token=` | ✅ 真实服务器 |
| 40013 | invalid corpid | 企业 ID 填错 | 第 2 章 2.5 节找企业 ID | ✅ 真实服务器 |
| 40008 | invalid message type | msgtype 拼错 | 对照 19.2 节的九种类型 | 模拟接口；⚠ 真实服务器未实测 |
| 44004 | empty content | content 为空 | 发之前检查内容 | 模拟接口；⚠ 真实服务器未实测 |
| 45002 | content size out of limit | content 超过 2048 字节 | 发之前用 `GetByteCount` 检查，超了就拆分（练习 1） | 模拟接口；⚠ 真实服务器未实测 |
| 86003 | chatid not exist | chatid 写错，或群不存在 | 对照数据库里存的 chatid | 模拟接口；⚠ 真实服务器未实测 |
| 86008 | not allowed to operate chat created by other app | 群不是本应用建的 | 只能往本应用建的群发 | 模拟接口；⚠ 真实服务器未实测 |
| 返回 0，群里却没收到 | 无 | 成员这一分钟已经收了 200 条以上，消息被丢弃 | 控制发送频率（第 29 章） | ⚠ 未实测 |

模拟接口的 errmsg 是按错误码含义写的英文，真实服务器的 errmsg 原文未实测。错误码含义取自官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)。

---

## 🧱 类比

`appchat/send` 很像公司行政部的**广播室**：

| 广播室 | appchat/send |
|---|---|
| 广播员说「这是行政部广播」 | 消息以应用「群通知助手」的名义发，由 access_token 决定 |
| 先说「三楼会议室请注意」 | `chatid`：发到哪个群 |
| 播的是口头通知、音乐还是录音 | `msgtype`：哪种消息 |
| 广播稿 | `text.content` |
| 一次广播有时长限制 | content 最多 2048 字节 |
| 广播出去收不回来 | 返回里没有消息 ID，发出去不能用这个接口撤回 |

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 不到 700 个汉字就报 45002 | 2048 是字节数，一个汉字 3 字节 | 用 `Encoding.UTF8.GetByteCount` 检查，不要用 `Length` |
| 消息里的表情符号（如 👍）在请求体里变成了 `\uD83D\uDC4D` | `json` 设置只让中文原样发出，表情符号仍会转义（第 5 章 5.4 节） | 通知里尽量不用表情符号；真实服务器是否接受这种写法 ⚠ 未实测 |
| 原始字符串里多出 `\r` | Windows 源文件的换行是 `\r\n`，原样进了字符串 | 拼好后 `ReplaceLineEndings("\n")` |
| 原始字符串编译报错 | 开头 `"""` 后面没换行，或者某一行的缩进比结尾 `"""` 少 | 开头 `"""` 后面直接换行；每行至少和结尾 `"""` 缩进一样多 |
| msgtype 写错，编译不报错 | 它只是一个字符串 | 改完运行一次，看 errcode |
| 发消息返回 0，有人说没收到 | 超过「每人每分钟 200 条」被丢弃，接口不报错；或者对方的客户端旧，看不到新群（第 10 章） | 第 29 章控制频率；先确认群在对方手机上能看到 |

## 🎯 动手练习

### 练习 1：超长消息拆成几条发

造一段 4000 多字节的文字（比如 60 行周报），按每段不超过 2000 字节拆开，一段一段发到 proj2026，每段开头标上「（1/3）」这样的序号。

**验收标准**：

- 每段发送前输出它的字节数，都不超过 2048；
- 所有段都发成功，段数和开头标的总数一致；
- 不会把一个汉字切成两半（拆完后每段都是正常的中文）。

提示：为什么是 2000 不是 2048？给序号留出位置。

### 练习 2：发一条带当前时间的消息

发一条「系统检查完成。」，第二行是「检查时间：2026-12-16 20:56」这样的当前时间。

**验收标准**：程序输出发出的内容，时间是运行时的时间，24 小时制，精确到分钟。

卡住了看文末参考答案。

## 📌 一句话总结

`appchat/send` 用 msgtype 选类型、同名字段放内容；文本最多 2048 字节。

## 下一章

文字发出去了，但群里人多时，重要的事要点名提醒。[第 20 章](ch20-mention.md)讲怎样在消息里 @ 某个人或所有人。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：按字符逐个累加 UTF-8 字节数，加上下一个字符会超过 2000 就另起一段。`Rune`（.NET Core 3.0 起）代表一个完整的 Unicode 字符，`Utf8SequenceLength` 是它的 UTF-8 字节数；用 `EnumerateRunes()` 遍历，表情符号这种在 C# 里占两个 `char` 的字符也不会被切开。每段开头的「（1/3）」加一个换行是 10 个字节（两个全角括号各 3 字节，`1/3` 3 字节，换行 1 字节），所以留 48 字节的余量足够。

```csharp
// Ch19Demo\Program.cs（练习 1：超长消息按 2000 字节拆成几条发）
using System.Net.Http.Json;
using System.Text;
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

// ② 造一段超长的文字：60 行，每行约 70 字节，一共 4000 多字节
var all = new StringBuilder();
for (int i = 1; i <= 60; i++)
    all.Append($"第 {i} 项：本周已完成客户回访，下周继续跟进报价。\n");
string content = all.ToString();
Console.WriteLine($"全文 {Encoding.UTF8.GetByteCount(content)} 字节");

// ③ 按字符逐个累加字节数，快超过 2000 就另起一段。
//    Rune 是「一个完整的字符」，Utf8SequenceLength 是它占几个字节，这样不会把一个汉字切成两半。
//    留 48 字节的余量，给每段开头的「（1/3）」用
var parts = new List<string>();
var part = new StringBuilder();
int size = 0;
foreach (Rune r in content.EnumerateRunes())
{
    if (size + r.Utf8SequenceLength > 2000)
    {
        parts.Add(part.ToString());
        part.Clear();
        size = 0;
    }
    part.Append(r.ToString());
    size += r.Utf8SequenceLength;
}
if (part.Length > 0) parts.Add(part.ToString());

// ④ 一段一段发，每段开头标上第几段
for (int i = 0; i < parts.Count; i++)
{
    string text = $"（{i + 1}/{parts.Count}）\n{parts[i]}";
    var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
    {
        chatid = "proj2026",
        msgtype = "text",
        text = new { content = text },
    }, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
    Console.WriteLine($"第 {i + 1} 段已发出，{Encoding.UTF8.GetByteCount(text)} 字节");
}
```

模拟接口实测输出：

```
全文 4251 字节
第 1 段已发出，2008 字节
第 2 段已发出，2010 字节
第 3 段已发出，263 字节
```

按字节硬切会切在一行的中间。想按行拆，可以改成按 `\n` 分行累加；但单独一行就超过 2000 字节时，还是要回到按字符切。⚠ 三条消息在手机上的显示效果未实机验证。连续发很多段时注意第 29 章的频率限制。

### 练习 2 参考答案

思路：字符串插值的大括号里可以在冒号后面写格式，`{DateTime.Now:yyyy-MM-dd HH:mm}` 和 `DateTime.Now.ToString("yyyy-MM-dd HH:mm")` 一样。`HH` 是 24 小时制，`hh` 是 12 小时制。

```csharp
// Ch19Demo\Program.cs（练习 2：发一条带当前时间的消息）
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

// ② 字符串插值里直接写格式：yyyy-MM-dd HH:mm 是 24 小时制，到分钟
string content = $"系统检查完成。\n检查时间：{DateTime.Now:yyyy-MM-dd HH:mm}";

var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "text",
    text = new { content },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine($"消息已发出：{content}");
```

模拟接口实测输出：

```
消息已发出：系统检查完成。
检查时间：2026-12-16 20:56
```

时间是沙箱运行时的时间，你运行时是你电脑的当前时间。
