# 第 8 章 给一个人发第一条消息

> 返回 [目录](../README.md)

## 这一章解决什么问题

第 1–7 章把准备做完了：应用「通知助手」建好了，可见范围设成销售部，可信 IP 配好了，你会取 access_token、会发 POST、会判断 errcode 和 invaliduser。第 6、7 章为了演示，已经调过几次 `message/send`，当时只说「照着写」。

这一章把 `message/send`（发送应用消息）正式讲清楚：地址、每个参数、返回的每个字段。然后给张三发一条「你的报销单已审批通过。」，再故意改坏四处，看服务器怎样拒绝。

后面第 9–14 章换接收人（多个人、部门、标签、全员），第 15–25 章换消息类型，都用这一个接口。这一章的请求体弄懂了，后面每章只看「换了哪个字段」。

## 开始之前

- 前面几章你已经会了：
  - 第 2 章：建好自建应用「通知助手」，记下企业 ID、AgentId（本书是 `1000002`）、Secret；
  - 第 3 章：可见范围设成销售部（含华东区），孙七不在范围内；
  - 第 4 章：电脑的公网 IP 加进了企业可信IP；
  - 第 5–7 章：取 access_token，`PostAsJsonAsync` + 匿名对象，先看 errcode 再看 invaliduser。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。不需要 SQL Server。
- 需要知道一个同事的**账号**（userid），而且他在「通知助手」的可见范围内。账号在管理后台「通讯录」里点开成员就能看到（⚠ 后台界面未实机验证）。第一次运行建议发给你自己。
- 本章预计用时：50 分钟。

本章的新概念有三个：**`message/send`**、**`msgtype`**、**`agentid`**。

---

## 8.1 应用消息能做什么

**白话定义**：`message/send` 让你的程序以一个自建应用（本书是「通知助手」）的名义，给指定的成员发一条消息。消息出现在接收人和这个应用的单独会话里，像应用给他发了一条私信。不用建群，别人看不到。

**用在什么场景**：

| 场景 | 为什么用应用消息 |
|---|---|
| 审批结果通知申请人 | 只和申请人一个人有关 |
| 合同到期提醒负责人 | 按业务数据里的负责人账号发，每人收到自己的那条 |
| 系统出错时通知管理员 | 程序里直接调，不需要谁在手机上操作 |

**什么时候不该用**：

| 情况 | 更合适的做法 |
|---|---|
| 要几个人一起讨论这件事 | 应用消息每人一份，互相看不到回复。用群聊（第 1 章 1.4） |
| 接收人是外部客户（微信用户） | 应用消息只能发给本企业通讯录里的成员 |
| 接收人不在应用的可见范围内 | 发不到，返回 81013 或列进 invaliduser（8.6 节）。先改可见范围（第 3 章） |
| 同一个人一分钟内要收几十条 | 每个应用对同一成员每分钟最多 30 条，超出的被丢弃（第 29 章）。合并成一条 |

## 8.2 原理：一个请求，四个字段

`message/send` 的请求体里，最少要有四样东西：

![message/send 请求体的四个字段](images/ch08-01-请求体的四个字段.png)

| 编号 | 字段 | 白话 |
|---|---|---|
| 0 | 地址里的 `access_token` | 用哪个应用的凭证。消息的发送人由它决定，请求体里**没有**「发送人」字段 |
| 1 | `touser` | 发给谁。写**账号**，不是姓名，也不是手机号 |
| 2 | `msgtype` | 消息类型（message type）：这一条是文本、图片还是卡片 |
| 3 | `agentid` | 应用的 ID（AgentId，管理后台应用详情页上的那个数字）。**必须是 token 所属的那个应用** |
| 4 | 和 msgtype 同名的字段 | `msgtype` 是 `text`，就放一个 `text` 对象，内容在里面 |

为什么 access_token 已经说明了是哪个应用，还要再写一次 agentid？官方文档没有解释原因（⚠ 未核实）。你可以把它当成一道核对：程序声明「我要用 1000002 发」，服务器核对 token 也确实属于 1000002，不一致就拒绝（8.6 改坏 2）。

用 SQL Server 对照：这很像一张「消息」表用 `msgtype` 列区分类型，每种类型的具体内容放在各自的子表里。`msgtype` 说「去哪个子表找」，同名字段就是那张子表里的一行。两者对不上，服务器就找不到内容（8.6 改坏 3）。

请求发到服务器后，要依次过几道检查，全部通过才投递：

![一条 message/send 请求要过的几道检查](images/ch08-03-请求要过的几道检查.png)

整个过程：

```mermaid
graph TB
    A["程序：取 access_token<br/>第 5 章"] --> B["程序：POST message/send<br/>touser、msgtype、agentid、text"]
    B --> C{"服务器检查<br/>token、agentid、内容、接收人"}
    C -- 不合格 --> D["errcode 不是 0<br/>谁都没收到"]
    C -- 合格 --> E["errcode 0，返回 msgid<br/>无效的人列进 invaliduser"]
    E --> F["张三手机上<br/>通知助手的会话多一条消息"]
```

## 8.3 接口原始格式

### 请求

```
POST https://qyapi.weixin.qq.com/cgi-bin/message/send?access_token=ACCESS_TOKEN
```

请求体（文本消息，本章用到的字段）：

```json
{
  "touser": "zhangsan",
  "msgtype": "text",
  "agentid": 1000002,
  "text": {
    "content": "你的报销单已审批通过。"
  }
}
```

全部参数（文本消息）：

| 参数 | 位置 | 必填 | 说明 | 在哪章讲 |
|---|---|---|---|---|
| access_token | 地址 | 是 | 调用凭证 | 第 5 章 |
| touser | 请求体 | 否 | 成员账号，多个用 `\|` 分隔，最多 1000 个；写 `@all` 发给应用的全部成员 | 本章；多人第 9 章；`@all` 第 12 章 |
| toparty | 请求体 | 否 | 部门 ID，多个用 `\|` 分隔，最多 100 个 | 第 10 章 |
| totag | 请求体 | 否 | 标签 ID，多个用 `\|` 分隔，最多 100 个 | 第 11 章 |
| msgtype | 请求体 | 是 | 消息类型，文本消息固定写 `text` | 本章；其他类型第 15–25 章 |
| agentid | 请求体 | 是 | 应用的 AgentId，**整数** | 本章 |
| text.content | 请求体 | 是 | 消息内容，最长 2048 字节，超过截断；支持换行和超链接 | 本章；细节第 15 章 |
| safe | 请求体 | 否 | 保密消息：0 可以分享（默认），1 不能分享且显示水印 | 第 21 章 |
| enable_id_trans | 请求体 | 否 | id 转译：消息里的账号显示成姓名，0 否（默认）1 是 | 第 27 章 |
| enable_duplicate_check | 请求体 | 否 | 重复消息检查，0 否（默认）1 是 | 第 26 章 |
| duplicate_check_interval | 请求体 | 否 | 重复检查的时间间隔，默认 1800 秒，最长 4 小时 | 第 26 章 |

**touser、toparty、totag 不能同时为空**，至少写一个。本章只写 touser，另外两个不写，JSON 里就没有这两个字段。

### 返回

```json
{
  "errcode": 0,
  "errmsg": "ok",
  "invaliduser": "userid1|userid2",
  "invalidparty": "partyid1|partyid2",
  "invalidtag": "tagid1|tagid2",
  "unlicenseduser": "userid3|userid4",
  "msgid": "xxxx",
  "response_code": "xyzxyz"
}
```

| 字段 | 类型 | 说明 |
|---|---|---|
| errcode | 数字 | 0 表示请求被接受（第 7 章） |
| errmsg | 字符串 | 成功时是 `ok`，失败时是英文说明加 hint |
| invaliduser | 字符串 | 无效的账号，`\|` 分隔，统一转成小写（第 9 章 9.3） |
| invalidparty | 字符串 | 无效的部门 ID（第 10 章） |
| invalidtag | 字符串 | 无效的标签 ID（第 11 章） |
| unlicenseduser | 字符串 | 在可见范围内、但没有基础接口许可的账号（第 13 章） |
| msgid | 字符串 | 这条消息的 ID，撤回时要用（第 28 章） |
| response_code | 字符串 | 只有需要回调的模板卡片才返回，本书正文用不到，见附录 D |

官方文档对部分无效的说法（内容已转述）：有接收人无权限或不存在时，发送照常执行，返回里列出无效的部分，最常见的原因是接收人不在应用的可见范围内；**全部**接收人都无效时返回失败，errcode 是 81013。

### 限制

| 限制 | 内容 |
|---|---|
| 每个应用每天 | 不超过「企业账号上限数 × 200」人次，一次发给 1000 人算 1000 人次 |
| 同一个成员 | 每个应用每分钟不超过 30 次、每小时不超过 1000 次，超出的被丢弃，接口不报错（第 29 章） |
| 调用时间 | 官方建议避开每小时的 0 分和 30 分（第 32 章） |

以上依据官方文档 [发送应用消息](https://developer.work.weixin.qq.com/document/path/90236)，内容已转述。

### 先用 curl.exe 问一次真实服务器

把上面的请求体存成 `D:\wecom-msg\send08.json`（UTF-8 编码），带一个假 token 调用：

```
PS D:\wecom-msg> curl.exe -s -X POST -H "Content-Type: application/json" -d "@send08.json" "https://qyapi.weixin.qq.com/cgi-bin/message/send?access_token=abc123"
```

运行结果（✅ 真实服务器，2026-12-16 实测）：

```
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797464642550093128154604], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
```

去掉 `?access_token=abc123` 再调一次（✅ 真实服务器）：

```
{"errcode":41001,"errmsg":"access_token missing, hint: [1797464643494182473511426], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=41001"}
```

再把请求体里的 agentid 删掉、仍带假 token 调用，返回的还是 40014（✅ 真实服务器）。说明服务器**先查凭证**，凭证不对就不看请求体。以上在 Linux 沙箱里用 curl 实测，Windows 上的 `curl.exe` 结果应当相同（⚠ Windows 上未实机验证）。

## 8.4 第 1 步：发给张三

### 建项目

```
PS D:\wecom-msg> dotnet new console -n Ch08Demo
PS D:\wecom-msg> cd Ch08Demo
```

在 VS 2026 里建项目的菜单路径见第 5 章 5.2 节（⚠ VS 界面未实机验证）。

### 代码

把 `Program.cs` 整个替换成下面的代码。前三行换成你的企业 ID、Secret、AgentId，`touser` 换成你自己的账号：

```csharp
// Ch08Demo\Program.cs（第 1 步：给张三发一条文本消息）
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

// ② 发消息：touser 写接收人的账号，msgtype 说是哪种消息，
//    agentid 说用哪个应用发，再放一个和 msgtype 同名的字段 text 装内容
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "zhangsan",
    msgtype = "text",
    agentid = agentId,
    text = new { content = "你的报销单已审批通过。" },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
```

### 运行

在 VS 里按 `Ctrl+F5`，或者：

```
PS D:\wecom-msg\Ch08Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

**看到什么算对**：只有这一行，没有 `invaliduser：…` 之类的行。

模拟接口收到的请求和投递日志（`SHOWMOCK=1` 实测）：

```
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"zhangsan","msgtype":"text","agentid":1000002,"text":{"content":"你的报销单已审批通过。"}}
[收到] zhangsan 张三  text  你的报销单已审批通过。
```

`[收到]` 这一行是模拟接口自己的日志，表示它把消息投给了张三。真实企业里要在张三的手机上看。中文是原样发出的，因为 `PostAsJsonAsync` 传了第三个参数 `json`（第 6 章 6.4 节）。

⚠ `MOCK_MSG_…` 是模拟接口生成的，真实 msgid 的样子未实机验证；真实企业的成功输出也未实机验证。

连真实服务器运行（企业 ID 还是示例值 `ww1234567890abcdef` 时），程序在第 ① 步就停下了（✅ 真实服务器）：

```
{"errcode":40013,"errmsg":"invalid corpid, hint: [1797464653404101864003120], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

### 手机上的显示效果

按官方文档的说明，张三的企业微信里会多出一条「通知助手」的消息：

![张三的手机上：消息列表和应用会话](images/ch08-02-手机上的显示效果.png)

| 位置 | 显示什么 |
|---|---|
| 消息列表 | 「通知助手」和单聊、群聊排在一起，下面一行是最新一条消息的开头 |
| 点进去 | 只有张三和应用两方，别的同事看不到 |
| 名字和头像 | 第 2 章建应用时设置的，不是你个人的 |

⚠ 手机上的显示效果未实机验证，图是按官方文档的文字说明画的示意图。

## 8.5 第 2 步：看一眼完整的返回

第 1 步只打印了 msgid 和不为空的 invalid 字段。第一次调一个接口时，把原始返回整个打出来，对照 8.3 节的返回字段表看一遍。

`Program.cs` 整个替换成：

```csharp
// Ch08Demo\Program.cs（第 2 步：把完整的返回打印出来）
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

// ② 发消息：touser 写接收人的账号，msgtype 说是哪种消息，
//    agentid 说用哪个应用发，再放一个和 msgtype 同名的字段 text 装内容
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "zhangsan",
    msgtype = "text",
    agentid = agentId,
    text = new { content = "你的报销单已审批通过。" },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
// 第一次调一个接口，先看一眼原始返回，知道里面有哪些字段
Console.WriteLine(result!.ToJsonString(json));

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
```

### 运行结果（模拟接口实测）

```
{"errcode":0,"errmsg":"ok","invaliduser":"","invalidparty":"","invalidtag":"","unlicenseduser":"","msgid":"MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9"}
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口成功时总是返回四个 invalid 字段（空字符串）。⚠ 真实服务器成功时这几个字段是否总出现未实测，可能整个字段都没有。所以代码写的是 `$"{result[key]}" != ""`：字段不存在时 `result[key]` 是 `null`，放进 `$"…"` 得到空字符串，和空字符串一样处理（第 7 章 7.4）。

### 拆解

| 代码 | 作用 |
|---|---|
| `int agentId = 1000002;` | AgentId 是整数，变量用 `int`。序列化后 JSON 里是 `1000002`，不带引号 |
| `$"message/send?access_token={token}"` | access_token 放在地址里，不在请求体里。`BaseAddress` 已经有 `https://qyapi.weixin.qq.com/cgi-bin/` |
| `touser = "zhangsan"` | 接收人账号。一个人就直接写，多个人第 9 章讲 |
| `msgtype = "text"` | 告诉服务器内容在 `text` 字段里 |
| `agentid = agentId` | 用哪个应用发。必须和 Secret 属于同一个应用 |
| `text = new { content = "…" }` | 匿名对象套匿名对象，序列化后是 `"text":{"content":"…"}` |
| 没写 toparty、totag、safe 等 | 匿名对象里没写的属性，JSON 里就没有这个字段，服务器按默认值处理 |
| `Console.WriteLine(result!.ToJsonString(json))` | 打印原始返回。返回里有中文（例如 errmsg）时，带 `json` 才不会变成 `\uXXXX` |

### msgid 有什么用

msgid 是这条消息的编号，**只在这次返回里出现**。现在用到它的地方只有一个：撤回。发错了的消息，24 小时内可以拿 msgid 调 `message/recall` 撤回（第 28 章）。所以真实系统里，发送成功后要把 msgid 存进数据库，第 28 章建 `dbo.MessageLog` 表来存。本章只打印出来。

## 8.6 改坏一处试试

下面每一处都在第 1 步的程序上改，改完运行。每次只改一处，试完改回来。

### 改坏 1：不写 agentid

把请求体里的这一行删掉：

```csharp
    agentid = agentId,
```

运行结果（模拟接口实测）：

```
发送失败：{"errcode":41011,"errmsg":"missing agentid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=41011"}
```

41011 是「缺少 agentid 参数」（全局错误码）。编译时只有一个警告 `CS0219: The variable 'agentId' is assigned but its value is never used`，程序照样能运行。看到这个警告，就要想想是不是漏写了 agentid。⚠ 真实服务器返回 41011 未实测（需要真 token）。

### 改坏 2：agentid 写成别的应用

假设企业里还有一个应用，AgentId 是 `1000003`。把第三行改成：

```csharp
int agentId = 1000003;                  // 换成「通知助手」的 AgentId（第 2 章）
```

Secret 还是「通知助手」的，agentid 却是另一个应用的。运行结果（模拟接口实测）：

```
发送失败：{"errcode":301002,"errmsg":"not allow to operate another app, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=301002"}
```

301002 在全局错误码里是「无权限操作指定的应用」。官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313) 里 301002 的帮助正好说明了这种情况（内容已转述）：发消息接口填的 agentid，和换 access_token 用的不是同一个应用，就报这个错（第 2 章 2.6 节）。模拟接口按这条帮助返回 301002；⚠ 真实服务器的结果未实测。写成一个企业里不存在的数字（例如 `1000009`），模拟接口返回 40056「不合法的agentid」：

```
发送失败：{"errcode":40056,"errmsg":"invalid agentid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40056"}
```

这种错误常见于企业里有好几个应用：从配置文件里复制 Secret 和 AgentId 时，两个值复制的不是同一个应用的。

### 改坏 3：msgtype 和内容字段不一致

msgtype 还是 `text`，内容却放在 `markdown` 字段里：

```csharp
    markdown = new { content = "你的报销单已审批通过。" },
```

运行结果（模拟接口实测）：

```
发送失败：{"errcode":40035,"errmsg":"invalid parameter, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40035"}
```

服务器按 msgtype 去找 `text` 字段，找不到。C# 编译器帮不了你：匿名对象写什么属性名都能编译通过。⚠ 官方文档没写这种情况返回哪个错误码，模拟接口按 40035「不合法的参数」处理，真实服务器未实测（也可能是 44004「文本消息 content 参数为空」）。

反过来，`msgtype` 拼错成 `"txt"`，模拟接口返回 40008「不合法的msgtype参数」，第 15 章再讲。

### 改坏 4：touser 写成孙七

孙七在根部门，不在「通知助手」的可见范围内（第 3 章 3.4）：

```csharp
    touser = "sunqi",
```

运行结果（模拟接口实测）：

```
发送失败：{"errcode":81013,"errmsg":"user & party & tag all invalid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=81013"}
```

81013 是「UserID、部门ID、标签ID全部非法或无权限」。官方文档写明：**全部**接收人都无效时返回 81013。这次只有孙七一个接收人，他无效，就是全部无效。注意这时返回里没有 invaliduser，程序只能从 81013 知道「一个人都没发到」。

孙七的账号是存在的，问题出在可见范围：账号存在但不在范围内，和账号不存在，返回一样（练习 2 发给 `nobody`，也是 81013）。遇到 81013，先回第 3 章检查可见范围，再核对账号拼写。第 13 章专门讲各种无效接收人。

⚠ 真实服务器返回 81013 是按官方文档写的，未用真实企业实测；模拟接口的 errmsg 用的是 [开发者社区一个提问](https://developers.weixin.qq.com/community/personal/oCJUswyD3GNyGUAzU45oNb2yOZ7k/question) 里贴出的真实报错文字 `user & party & tag all invalid`，⚠ 是否所有情况都是这句未核实。

## 8.7 出错了怎么办

| errcode | 含义 | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40014 | 不合法的 access_token | token 写错、用了别的企业的 token | 重新调 gettoken | ✅ 真实服务器 |
| 41001 | 缺少 access_token | 地址里没有 `access_token=` | 检查地址拼写 | ✅ 真实服务器 |
| 40013 | 不合法的企业 ID | 企业 ID 写错 | 第 2 章 2.4 节复制企业 ID | ✅ 真实服务器 |
| 41011 | 缺少 agentid 参数 | 请求体里没写 agentid；或写成 `agentId`（`JsonSerializerOptions.Web` 只把首字母转小写，`agentId` 原样发出，模拟接口当成没写；属性名大小写的问题见第 6 章 6.6 改坏 1） | 补上，字段名全小写 | 模拟接口；⚠ 真实服务器未实测 |
| 40056 | 不合法的 agentid | AgentId 写错 | 到应用详情页核对 | 模拟接口；⚠ 真实服务器未实测 |
| 301002 | 无权限操作指定的应用 | agentid 和 Secret 不属于同一个应用（官方 301002 的帮助写明） | Secret 和 AgentId 从同一个应用详情页复制 | 模拟接口；⚠ 真实服务器未实测 |
| 40035 | 不合法的参数 | 内容字段和 msgtype 不同名（⚠ 模拟接口的规则） | 同名字段和 msgtype 保持一致 | 模拟接口；⚠ 真实服务器未实测 |
| 40008 | 不合法的 msgtype 参数 | msgtype 拼错 | 对照官方的消息类型列表 | 模拟接口；⚠ 真实服务器未实测 |
| 44004 | 文本消息 content 参数为空 | content 是空字符串 | 发送前检查内容 | 模拟接口；⚠ 真实服务器未实测 |
| 81013 | 接收人全部非法或无权限 | 唯一的接收人不在可见范围、账号不存在 | 检查可见范围（第 3 章）、核对账号 | 模拟接口；⚠ 真实服务器未实测 |
| 82001 | 指定的成员/部门/标签全部为空 | touser、toparty、totag 都没写或都是空字符串 | 至少写一个接收人 | 模拟接口；⚠ 真实服务器未实测 |
| 60020 | 不安全的访问 IP | 公网 IP 不在企业可信IP里 | 第 4 章 | 模拟接口；⚠ 真实服务器未实测 |
| 返回 0，对方说没收到 | 无 | 同一个人一分钟收了 30 条以上，被丢弃 | 第 29 章 | 模拟接口（第 29 章）；⚠ 真实服务器未实测 |

错误码含义取自官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)，内容已转述。模拟接口的 errmsg 是按错误码含义写的英文，真实服务器的原文未全部核实。

---

## 🧱 类比

`message/send` 很像公司前台帮各部门**代发内部信件**：

| 前台代发信件 | message/send |
|---|---|
| 信封上盖的是「行政部」的章，不是写信人的名字 | 消息以「通知助手」的名义发，由 access_token 决定 |
| 填寄件部门编号，前台核对和盖的章是不是同一个部门 | `agentid`：和 token 不属于同一个应用就退回（301002） |
| 收件人写工号 | `touser` 写账号，不是姓名 |
| 信件种类：普通信、挂号信、包裹 | `msgtype` |
| 信纸 | `text.content` |
| 收件人不在这个部门的投递名单里，退回 | 不在可见范围内，81013 |
| 回执上的登记号，以后要追回信件靠它 | `msgid`，撤回时要用 |

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 81013，可是账号明明存在 | 这个人不在应用的可见范围内，账号存在也收不到 | 管理后台检查「通知助手」的可见范围（第 3 章） |
| 换了一个应用的 Secret，消息报 301002 或 40056 | agentid 还是原来那个应用的 | Secret 和 AgentId 成对保存、成对修改 |
| 编译有警告 CS0219，运行报 41011 | 删改代码时把 `agentid = agentId,` 删掉了 | 不要忽略「变量赋值了但没用」的警告 |
| touser 写了姓名「张三」，返回 81013 | touser 要的是账号 | 到通讯录里查账号，或者从员工表里取（第 14 章） |
| 发成功了，msgid 没存，后来想撤回找不到 | msgid 只在返回里出现一次 | 第 28 章：发送成功后马上存进数据库 |
| 调试时连续运行几十次，后面几次对方没收到 | 同一成员每分钟最多 30 条，超出的被丢弃，接口照常返回 0 | 调试时发给自己，别连续狂按；第 29 章 |

## 🎯 动手练习

### 练习 1：发给李四，内容带当前时间

改成发给李四，内容两行：第一行「你的报销单已审批通过。」，第二行「审批时间：2026-12-16 23:44」这样的当前时间。

**验收标准**：

- 输出 `已发送，msgid：…`，再把发出去的内容原样打印出来；
- 时间是运行时的时间，24 小时制，精确到分钟；
- 模拟接口日志（`SHOWMOCK=1`）里有一行 `[收到] lisi 李四 …`。

### 练习 2：发给一个不存在的账号

把 touser 改成 `nobody`（通讯录里没有这个人），运行，记录返回。

**验收标准**：

- 写出返回的 errcode 和它的含义；
- 说出它和 8.6 改坏 4（孙七）的返回有没有区别，程序能不能从返回里分辨「账号不存在」和「不在可见范围内」。

卡住了看文末参考答案。

## 📌 一句话总结

touser 写账号，agentid 写应用，内容放进 msgtype 同名字段。

## 下一章

一次只发一个人太慢。[第 9 章](ch09-send-to-many.md)讲怎样在 touser 里写多个账号，超过 1000 人时怎样分批发送。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：内容先拼进一个变量，请求体和输出都用它。`{DateTime.Now:yyyy-MM-dd HH:mm}` 用固定的格式字符串，`HH` 是 24 小时制；换行在 C# 字符串里写 `\n`，序列化后 JSON 里也是 `\n`（第 15 章细讲）。

```csharp
// Ch08Demo\Program.cs（练习 1：发给李四，内容带当前时间）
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

// ② 发消息：内容先拼好放进变量，发完还要打印出来核对
string content = $"你的报销单已审批通过。\n审批时间：{DateTime.Now:yyyy-MM-dd HH:mm}";
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "lisi",
    msgtype = "text",
    agentid = agentId,
    text = new { content },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
Console.WriteLine($"内容：{content}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
```

模拟接口实测输出（沙箱运行时是 2026-12-16 23:44）：

```
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
内容：你的报销单已审批通过。
审批时间：2026-12-16 23:44
```

模拟接口日志（`SHOWMOCK=1`）：

```
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"lisi","msgtype":"text","agentid":1000002,"text":{"content":"你的报销单已审批通过。\n审批时间：2026-12-16 23:44"}}
[收到] lisi 李四  text  你的报销单已审批通过。\n审批时间：2026-12-16 23:44
```

`text = new { content }` 是简写，属性名取变量名，等于 `content = content`。变量要正好叫 `content` 才能这样写。

### 练习 2 参考答案

```csharp
// Ch08Demo\Program.cs（练习 2：发给一个不存在的账号）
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

// ② 发消息：nobody 这个账号在通讯录里不存在
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "nobody",
    msgtype = "text",
    agentid = agentId,
    text = new { content = "你的报销单已审批通过。" },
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
发送失败：{"errcode":81013,"errmsg":"user & party & tag all invalid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=81013"}
```

| 问题 | 答案 |
|---|---|
| errcode 和含义 | 81013，接收人全部非法或无权限。nobody 是唯一的接收人，他无效就是全部无效 |
| 和孙七有没有区别 | 没有区别，两次返回完全一样 |
| 程序能不能分辨 | 不能。返回里不说是哪个原因。要分辨只能另外查：账号存不存在用通讯录接口查，可见范围到管理后台看（第 13 章） |

⚠ 真实服务器对「账号不存在」和「不在可见范围」是否返回同一个错误码，官方文档只说全部无效时返回 81013，未用真实企业实测。
