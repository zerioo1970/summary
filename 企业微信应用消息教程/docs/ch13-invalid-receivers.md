# 第 13 章 接收人有误时怎么办

> 返回 [目录](../README.md)

## 这一章解决什么问题

前几章已经多次碰到「有人没收到」：第 8 章发给孙七，第 10 章发给根部门，第 12 章把 `@all` 写成 `@ALL`。有时 errcode 是 0、返回里多一个 `invaliduser`，有时直接返回 81013。

这一章把这些情况放在一起讲清楚：

1. 接收人无效有哪几种原因，分别出现在返回的哪个字段；
2. 一部分无效时，其余的人照常收到；全部无效时返回 81013，一条也没发；
3. `unlicenseduser` 里的「接口许可」是什么，只讲到你能看懂返回；
4. 拿到无效名单以后程序该做什么，以及为什么**不要自动重试**。

## 开始之前

- 前面几章你已经会了：
  - 第 3 章：可见范围；孙七在根部门，不在「通知助手」的可见范围内；
  - 第 7 章：先看 errcode，再看 `invaliduser`、`invalidparty`、`invalidtag`、`unlicenseduser`；
  - 第 9 章：多个账号用 `|` 连起来；返回包里的账号统一是小写。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK，第 2–4 章的后台设置。
- 本章预计用时：50 分钟。

本章的新概念有三个：**可见范围外的接收人**（前面见过，这里系统地讲）、**接口许可**（`unlicenseduser`）、**81013**。

---

## 13.1 四种无效接收人

本章用到的 5 个账号：

| 账号 | 是谁 | 情况 |
|---|---|---|
| `zhangsan` | 张三，销售部 | 正常 |
| `sunqi` | 孙七，根部门 | 在通讯录里，但不在「通知助手」的可见范围内 |
| `zhangsna` | 不存在 | 把 zhangsan 拼错了 |
| `zhouba` | 周八，上个月离职 | 离职时管理员在通讯录里删除了他，账号已经不存在 |
| `zhaoliu` | 赵六，华东区 | 在可见范围内，但没有基础接口许可（13.4 节） |

![四种无效接收人：服务器逐个检查 touser 里的账号](images/ch13-01-四种无效接收人.png)

| 原因 | 例子 | 出现在哪个字段 | 收到消息吗 | 来源 |
|---|---|---|---|---|
| 不在可见范围 | sunqi | `invaliduser` | 否 | 官方文档写明：常见原因是接收人不在应用的可见范围内 |
| 账号不存在 | zhangsna | `invaliduser` | 否 | 官方文档：部分接收人「不存在」时返回无效的部分 |
| 已离职（账号已删除） | zhouba | `invaliduser` | 否 | 删除后通讯录里就没有这个账号，和「不存在」一样；全局错误码 81013 的说明里也把「成员已被删除」列为原因 |
| 没有基础接口许可 | zhaoliu | `unlicenseduser` | 否 | 官方文档写明：unlicenseduser 里的成员在可见范围内，但没有基础接口许可 |

几点说明：

| 要点 | 说明 |
|---|---|
| 前三种返回一模一样 | 都是账号出现在 `invaliduser` 里，返回**不告诉你是哪一种**。要自己去通讯录、可见范围里查（13.5 节） |
| 返回里的账号是小写 | 官方文档写明：返回包中的 userid 不区分大小写，统一转为小写。你发的是 `SunQi`，返回的是 `sunqi`（13.4 节第 3 步） |
| 部门、标签也有对应字段 | 部门 ID 不存在或不在可见范围 → `invalidparty`（第 10 章）；标签 ID 不存在 → `invalidtag`（第 11 章）。本章只讲成员 |
| 被「禁用」但没删除的成员 | 管理后台可以禁用成员而不删除。这种成员会不会出现在 invaliduser 里，官方文档没写（⚠ 未核实） |
| 离职后账号还在 | 有的公司离职不删账号，只把人移出可见范围的部门，结果和孙七一样，也是 invaliduser |

官方文档原文的意思（[发送应用消息](https://developer.work.weixin.qq.com/document/path/90236)，内容已转述）：部分接收人无权限或不存在时，发送仍然执行，返回无效的部分；权限包括应用可见范围和基础接口权限；全部接收人无权限或不存在时，调用失败，errcode 为 81013。

## 13.2 原理：服务器怎样处理一份名单

```mermaid
graph TB
    A["touser 里的每个账号"] --> B{"通讯录里有吗"}
    B -- 没有 --> X["列进 invaliduser"]
    B -- 有 --> C{"在可见范围内吗"}
    C -- 不在 --> X
    C -- 在 --> D{"有基础接口许可吗"}
    D -- 没有 --> Y["列进 unlicenseduser"]
    D -- 有 --> Z["这个人收到消息"]
    Z --> E{"一个收到的人都没有吗"}
    E -- 至少一个 --> F["errcode 0<br/>返回无效的部分"]
    E -- 一个都没有 --> G["errcode 81013<br/>一条也没发"]
```

用 SQL 对照，服务器做的事情像这样：

| 服务器的处理 | SQL 里的类比 |
|---|---|
| 逐个账号检查，有效的人收到 | `INSERT … SELECT … WHERE 账号 IN (名单) AND 在可见范围 AND 有许可` |
| 无效的账号列出来还给你 | 名单里 `NOT EXISTS` 的那几行 |
| 部分无效照常执行 | INSERT 插入了 3 行而不是 5 行，不报错 |
| 全部无效报 81013 | 插入 0 行时，服务器选择报错，而不是返回「成功，0 行」 |

这和你熟悉的「批量操作要么全部成功、要么全部回滚」不一样。企业微信选择**能发的先发**：一个人账号写错，不应该挡住其他人的通知。代价是你必须自己看返回里的无效名单，否则不会知道有人没收到。

## 13.3 第 1 步：部分无效，发送照常执行

建项目 `Ch13Demo`，`Program.cs` 整个替换成：

```csharp
// Ch13Demo\Program.cs（第 1 步：名单里有一部分无效，发送照常执行，打印无效名单）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

// 5 个账号：张三正常；孙七不在可见范围；zhangsna 是张三拼错了；
// zhouba 周八上个月离职，账号已从通讯录删除；赵六在可见范围内，但可能没有接口许可（13.4 节）
string[] toUsers = { "zhangsan", "sunqi", "zhangsna", "zhouba", "zhaoliu" };

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 发消息（第 9 章讲过：多个账号用 | 连起来）
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = string.Join("|", toUsers),
    msgtype = "text",
    agentid = agentId,
    text = new { content = "请于本周五前提交第四季度销售预测表。" },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine($"原始返回：{result!.ToJsonString(json)}");

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
int bad = 0;
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
{
    string value = $"{result[key]}";                 // 字段不存在时得到空字符串
    if (value == "") continue;
    string[] ids = value.Split('|');
    bad += ids.Length;
    Console.WriteLine($"  {key}（{ids.Length} 个）：{string.Join("、", ids)}");
}
Console.WriteLine($"提交 {toUsers.Length} 个账号，其中 {bad} 个没收到。");
```

```
PS D:\wecom-msg\Ch13Demo> dotnet run
```

### 运行结果（模拟接口实测，所有人都有接口许可）

```
原始返回：{"errcode":0,"errmsg":"ok","invaliduser":"sunqi|zhangsna|zhouba","invalidparty":"","invalidtag":"","unlicenseduser":"","msgid":"MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9"}
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
  invaliduser（3 个）：sunqi、zhangsna、zhouba
提交 5 个账号，其中 3 个没收到。
```

投递日志（`SHOWMOCK=1`，实测）：

```
[收到] zhangsan 张三  text  请于本周五前提交第四季度销售预测表。
[收到] zhaoliu 赵六  text  请于本周五前提交第四季度销售预测表。
```

### 运行结果（模拟接口实测，赵六没有接口许可：`MOCK_UNLICENSED=zhaoliu`）

```
原始返回：{"errcode":0,"errmsg":"ok","invaliduser":"sunqi|zhangsna|zhouba","invalidparty":"","invalidtag":"","unlicenseduser":"zhaoliu","msgid":"MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9"}
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
  invaliduser（3 个）：sunqi、zhangsna、zhouba
  unlicenseduser（1 个）：zhaoliu
提交 5 个账号，其中 4 个没收到。
```

```
[收到] zhangsan 张三  text  请于本周五前提交第四季度销售预测表。
```

**看到什么算对**：errcode 是 0，有 msgid；无效的账号分两行列出；5 个人里只有张三收到。`[收到]` 是模拟接口的日志，真实企业里要在手机上看（⚠ 未实机验证）。

⚠ 真实企业的成功输出未实机验证；无效账号出现在哪个字段是按官方文档实现的。连真实服务器时（✅ 真实服务器），示例企业 ID 是假的，在取 token 这一步就返回 40013，和第 12 章一样。

### 拆解

| 代码 | 作用 |
|---|---|
| `Console.WriteLine($"原始返回：…")` | 调试阶段先把原始 JSON 打出来，对照下面的判断看。正式程序可以去掉 |
| `$"{result[key]}"` | 字段不存在时 `result[key]` 是 null，插值得到空字符串。真实服务器成功时这几个字段是否总出现未实测，这样写两种情况都对（WRITING 统一写法） |
| `value.Split('\|')` | 无效名单也是 `\|` 分隔的字符串，拆开才能数个数、逐个处理 |
| `bad += ids.Length` | 本例只用了 touser，所以加起来就是没收到的人数。用了 toparty、totag 时，`invalidparty` 是部门 ID，不能和人数相加 |
| 最后一行「提交 5 个，其中 4 个没收到」 | 给人看的结论。日常运行时，有这一行就够判断这次发送要不要人工跟进 |

## 13.4 第 2 步：全部无效，返回 81013

名单里只留孙七和周八，两个人都收不到：

```csharp
// Ch13Demo\Program.cs（第 2 步：名单全部无效，返回 81013）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

// 两个账号都收不到：孙七不在可见范围，周八已离职
string[] toUsers = { "sunqi", "zhouba" };

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 发消息。请求体单独放在一个变量里，下面打印出来方便核对
var body = new
{
    touser = string.Join("|", toUsers),
    msgtype = "text",
    agentid = agentId,
    text = new { content = "请于本周五前提交第四季度销售预测表。" },
};
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", body, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果：81013 单独处理。它说明名单本身有问题，原样再发一次结果不会变，所以不重试
int errcode = (int)result!["errcode"]!;
if (errcode == 81013)
{
    Console.WriteLine($"没有一个接收人有效（81013），这次什么也没发出去。");
    Console.WriteLine($"  原始返回：{result.ToJsonString(json)}");
    Console.WriteLine($"  请求的 touser：{body.touser}");
    Console.WriteLine("  请检查：账号是否拼错、是否已离职，是否在「通知助手」的可见范围内。");
    return;
}
if (errcode != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
```

### 运行结果（模拟接口实测）

```
没有一个接收人有效（81013），这次什么也没发出去。
  原始返回：{"errcode":81013,"errmsg":"user & party & tag all invalid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=81013"}
  请求的 touser：sunqi|zhouba
  请检查：账号是否拼错、是否已离职，是否在「通知助手」的可见范围内。
```

模拟接口日志里只有一次 `message/send` 请求，没有 `[收到]` 行。

![部分无效照常发送，全部无效才报 81013](images/ch13-02-部分无效和全部无效.png)

| | 部分无效 | 全部无效 |
|---|---|---|
| errcode | 0 | 81013 |
| msgid | 有 | 没有 |
| 有没有人收到 | 有效的人收到 | 没有人 |
| 返回里有没有无效名单 | 有，在 invaliduser 等字段 | 模拟接口没有；真实服务器会不会附带，⚠ 未实测 |
| 程序怎样处理 | 记下无效名单，继续 | 输出请求的名单，停下来 |

81013 的官方说明（[全局错误码](https://developer.work.weixin.qq.com/document/path/90313)，内容已转述）：UserID、部门 ID、标签 ID 全部非法或无权限，一般有两种原因：成员、部门或标签已被删除，要调整接收人参数；或者被移出了应用的可见范围，可以在管理端把接收人加回可见范围。

因为返回里可能没有无效名单，Step2 把**请求的 touser** 打印出来。你要拿着自己发出的名单去查，所以发送前的名单要留在手边（`body.touser`）。

还有一个相近的错误码 82001「指定的成员/部门/标签全部为空」：touser、toparty、totag 一个都没写，或者都是空字符串。它和 81013 的区别是：82001 是**没写人**，81013 是**写了人但都无效**。第 14 章从数据库查出 0 个人时会碰到 82001。

### 拆解

| 代码 | 作用 |
|---|---|
| `var body = new { … };` 单独放一个变量 | 出错时要打印请求里的 touser，所以先存起来。`body.touser` 能直接读，因为匿名对象的属性是只读的公开属性 |
| `if (errcode == 81013)` 写在 `!= 0` 前面 | 81013 有固定的处理办法（查名单），给出明确提示；别的错误码照旧原样输出 |
| `return`，不重试 | 名单不变，再发一次还是 81013（13.7 节改坏 3） |

## 13.5 接口许可是什么

`unlicenseduser` 的字段说明是：没有基础接口许可（包含已过期）的 userid。这个「接口许可」需要先讲清来历。

官方说明在「第三方应用开发 → 接口调用许可 → 概述与指引」（[接口调用许可](https://developer.work.weixin.qq.com/document/path/95652)，最后更新 2023/08/04，内容已转述）：

| 要点 | 官方说明 |
|---|---|
| 是什么 | 企业微信向**服务商**颁发的接口调用许可。服务商为企业买好许可账号，绑定到企业成员身上，才能以该成员的身份调用接口 |
| 两种账号 | 基础账号、互通账号。至少要有基础账号，才能给这个成员调用身份验证、应用发消息等接口；互通账号用于微信客户联系，自动包含基础账号的能力 |
| 谁需要 | 服务商的第三方应用和代开发应用。FAQ 里写明：代开发应用也需要接入 |
| 试用期 | 应用安装后有 90 天免费试用期，试用期内不买也能正常使用 |
| 对发消息的影响 | touser 里基础账号失效的成员，返回在 `unlicenseduser` 中；toparty、totag 里基础账号失效的成员收不到消息 |

和本书的关系：

| 你的应用是 | 会不会遇到 unlicenseduser |
|---|---|
| 公司自己在管理后台建的自建应用（本书的「通知助手」） | 官方许可文档写的是服务商的应用，没有提到企业自建应用（⚠ 未核实自建应用是否完全不受影响）。按本书方式自建的应用，一般不会遇到 |
| 请服务商用「代开发」方式做的应用，或者从应用市场装的第三方应用 | 会。试用期过后，没有给某个员工开通许可，他就出现在 unlicenseduser 里 |

所以程序照样要检查 `unlicenseduser`：代码判断它不费事，应用的开发方式以后也可能变。看到它有值时，不要自己去改代码，告诉管理员「这几个人没有接口许可」，由管理员联系服务商开通。购买、续期、激活的规则不在本书范围内。

### 一个和官方说明不一样的地方：按部门发时

按官方说明，**toparty、totag 选中的人**没有许可时只是收不到，没说会列进 `unlicenseduser`。模拟接口的做法不同。把第 1 步的 touser 换成 `toparty = "3"`（华东区：王五、赵六），赵六没有许可（`code/ch13/bad/c1-party-unlicensed.sed`，模拟接口实测）：

```
原始返回：{"errcode":0,"errmsg":"ok","invaliduser":"","invalidparty":"","invalidtag":"","unlicenseduser":"zhaoliu","msgid":"MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9"}
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
  unlicenseduser（1 个）：zhaoliu
提交 5 个账号，其中 1 个没收到。
```

（最后一行的「5 个账号」是程序按 toUsers 数组写死的，这次没有用 touser，忽略它。）

模拟接口把赵六列进了 unlicenseduser，按官方说明真实服务器可能不列（⚠ 真实服务器未实测）。你的程序要记住：**按部门、标签发送时，unlicenseduser 为空不代表人人都收到了**。

## 13.6 第 3 步：拿到无效名单以后做什么

### 逐个账号对照返回

名单来自别的系统时，大小写往往不统一。返回包里的账号统一是小写，所以对照时两边都要转小写。

```csharp
// Ch13Demo\Program.cs（第 3 步：逐个账号对照返回，列出谁收到、谁没收到）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

// 名单可能来自别的系统，大小写不统一：ZhangSan、SunQi
string[] toUsers = { "ZhangSan", "lisi", "SunQi", "zhouba", "zhaoliu" };

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 发消息（第 9 章讲过）
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = string.Join("|", toUsers),
    msgtype = "text",
    agentid = agentId,
    text = new { content = "请于本周五前提交第四季度销售预测表。" },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");

// ④ 返回包里的 userid 统一是小写（官方文档写明），所以两边都转成小写再比
var invalid = $"{result["invaliduser"]}".Split('|', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
var unlicensed = $"{result["unlicenseduser"]}".Split('|', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
int okCount = 0;
foreach (string u in toUsers)
{
    string id = u.ToLowerInvariant();
    if (invalid.Contains(id)) Console.WriteLine($"  × {u}：在 invaliduser 里");
    else if (unlicensed.Contains(id)) Console.WriteLine($"  × {u}：在 unlicenseduser 里");
    else { Console.WriteLine($"  √ {u}"); okCount++; }
}
Console.WriteLine($"共 {toUsers.Length} 人，{okCount} 人可以收到，{toUsers.Length - okCount} 人收不到。");
```

运行结果（模拟接口实测，`MOCK_UNLICENSED=zhaoliu`）：

```
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
  √ ZhangSan
  √ lisi
  × SunQi：在 invaliduser 里
  × zhouba：在 invaliduser 里
  × zhaoliu：在 unlicenseduser 里
共 5 人，2 人可以收到，3 人收不到。
```

```
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"ZhangSan|lisi|SunQi|zhouba|zhaoliu","msgtype":"text","agentid":1000002,"text":{"content":"请于本周五前提交第四季度销售预测表。"}}
[收到] zhangsan 张三  text  请于本周五前提交第四季度销售预测表。
[收到] lisi 李四  text  请于本周五前提交第四季度销售预测表。
```

请求里是 `ZhangSan`，张三照样收到：发送时账号不区分大小写。返回的 invaliduser 里是小写的 `sunqi`，程序转小写后才能对上名单里的 `SunQi`。

| 代码 | 作用 |
|---|---|
| `Split('\|', StringSplitOptions.RemoveEmptyEntries)` | 字段为空字符串时得到空数组，不会多出一个空账号 |
| `.ToHashSet()` | 查「在不在里面」用集合，比数组逐个比快；名单上千人时差别明显 |
| `u.ToLowerInvariant()` | 和返回包统一成小写。用 `Invariant` 是为了不受系统区域设置影响 |
| 显示时用原来的 `u` | 屏幕上显示你名单里的写法，方便回到原系统查 |
| 判断「√」的依据是「不在两个无效名单里」 | 返回里没有「收到的人」名单，只能用排除法。√ 表示接口没说他无效；有没有被频率限制丢弃（第 29 章）看不出来 |

### 拿到无效名单以后的处理清单

| 字段 | 先查什么 | 怎么处理 |
|---|---|---|
| invaliduser | 管理后台「通讯录」里搜这个账号：搜不到 → 拼错或已删除；搜得到 → 看他的部门在不在应用可见范围内 | 拼错：改数据源；已离职：从数据源里停用；不在范围：管理员决定要不要加进可见范围（第 3 章） |
| unlicenseduser | 应用是不是服务商的第三方应用或代开发应用 | 告诉管理员，由管理员联系服务商开通许可 |
| invalidparty / invalidtag | 第 10、11 章 | 核对部门 ID、标签 ID |
| 81013 | 全部名单逐个按上面查 | 名单改好之前不要再发 |

无论哪一种，程序该做的都是同一件事：**把无效名单输出、记进日志，交给人去处理**。练习 2 把它写进日志文件；第 14 章从数据库读名单时回写到员工表的备注列；第 30 章写进发送记录表。

### 为什么不要自动重试

| 情况 | 重试会怎样 |
|---|---|
| 部分无效（errcode 0） | 有效的人已经收到了，重发一次他们收到两条；无效的人照样无效 |
| 全部无效（81013） | 名单没变，结果不会变（13.7 节改坏 3 实测：连发 3 次都是 81013） |
| 真正值得重试的错误 | 网络超时、系统繁忙这类**暂时**的问题，第 31 章讲哪些该重试 |

接收人无效是**数据问题**，不是暂时故障。数据问题要人去改数据，重试只会多发、多占频率限制的次数。

## 13.7 改坏一处试试

### 改坏 1：只看 errcode，不看无效名单

把第 1 步里打印原始返回、检查四个字段的代码删掉，只留 errcode 的判断。运行结果（模拟接口实测，`MOCK_UNLICENSED=zhaoliu`）：

```
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

屏幕上一切正常，实际 5 个人里只有张三收到。业务部门问「为什么孙七没收到」时，程序里没有任何记录。这就是第 7 章「errcode 是 0 也可能有人没收到」的实际样子。

### 改坏 2：对照时不转小写

把第 3 步的 `string id = u.ToLowerInvariant();` 改成 `string id = u;`。运行结果（模拟接口实测）：

```
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
  √ ZhangSan
  √ lisi
  √ SunQi
  × zhouba：在 invaliduser 里
  × zhaoliu：在 unlicenseduser 里
共 5 人，3 人可以收到，2 人收不到。
```

`SunQi` 被错标成 √。返回里是 `sunqi`，C# 的字符串比较区分大小写，`"SunQi"` 和 `"sunqi"` 对不上。只有名单全是小写时这个错误才不会出现，所以平时测试很难发现。你在 SQL Server 里习惯了不区分大小写的比较（默认排序规则），C# 里要自己处理。

### 改坏 3：遇到 81013 自动重试

在第 2 步的发送前面加一个循环：发 3 次，每次是 81013 就等 2 秒再发。运行结果（模拟接口实测）：

```
第 1 次：errcode 81013
第 2 次：errcode 81013
第 3 次：errcode 81013
没有一个接收人有效（81013），这次什么也没发出去。
  原始返回：{"errcode":81013,"errmsg":"user & party & tag all invalid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=81013"}
  请求的 touser：sunqi|zhouba
  请检查：账号是否拼错、是否已离职，是否在「通知助手」的可见范围内。
```

模拟接口日志里收到了 4 次一模一样的 `message/send`（循环 3 次，加上原来那一次）。等多久都一样：孙七不会因为你多发几次就进入可见范围。

## 13.8 出错了怎么办

| errcode / 现象 | 含义 | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 0，invaliduser 有值 | 部分成员无效 | 不在可见范围、账号拼错、已离职删除 | 13.6 节的清单；记日志 | 模拟接口；真实服务器 ⚠ 未实测 |
| 0，unlicenseduser 有值 | 部分成员没有基础接口许可 | 服务商应用没给这些人开通许可，或已过期 | 告诉管理员联系服务商 | 模拟接口（`MOCK_UNLICENSED`）；真实服务器 ⚠ 未实测 |
| 0，invalidparty / invalidtag 有值 | 部门、标签无效 | ID 写错，部门不在可见范围 | 第 10、11 章 | 模拟接口 |
| 81013 | 接收人全部非法或无权限 | 名单里没有一个有效的人 | 打印请求的名单逐个查；不要重试 | 模拟接口；真实服务器 ⚠ 未实测 |
| 82001 | 接收人全部为空 | touser、toparty、totag 都没写或都是空字符串 | 发送前检查名单是否为空（第 14 章） | 模拟接口；真实服务器 ⚠ 未实测 |
| 40031 | 不合法的 UserID 列表 | 全局错误码表的说明是：检查 UserID 列表拼写、是否都在可见范围内。`message/send` 什么时候返回它而不是 invaliduser，文档没写 | 按 invaliduser 的办法查 | ⚠ 未实测，取自全局错误码文档 |
| 40014 | access_token 不合法 | token 写错或过期 | 重新取 token（第 5 章） | ✅ 真实服务器 |
| 41001 | 缺少 access_token | 地址里没带 token | 检查请求地址 | ✅ 真实服务器 |

40014、41001 用 curl 带假 token 和不带 token 调真实服务器得到，命令和输出见第 12 章 12.8 节（✅ 真实服务器，2026-12-16）。

---

## 🧱 类比

发应用消息像**公司前台按名单分发工资条**：

| 前台分工资条 | 应用消息 |
|---|---|
| 名单上 5 个人，3 个人的信封发不出去，另外 2 个照常发 | 部分无效时，有效的人照常收到 |
| 发不出去的原因：查无此人、人已离职、不是本楼层的 | 账号不存在、已删除、不在可见范围，统统进 invaliduser |
| 前台退回一张「未送达名单」，不写原因 | invaliduser 只列账号，不写原因 |
| 名单上一个人都找不到，前台整包退回 | 81013 |
| 第二天拿同一份名单再去，结果一样 | 不要自动重试，先改名单 |

用 SQL 对照：像一条 `INSERT … SELECT` 遇到外键不存在的行时，不是整条失败，而是跳过那几行，并把跳过的主键列表还给你；一行都插不进去时才报错。

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 程序说「已发送」，业务部门说有人没收到 | 只判断了 errcode | 每次都检查四个 invalid 字段并输出（改坏 1） |
| 无效名单里的人被判断为「收到了」 | 返回包是小写，比较时没转小写 | 两边都 `ToLowerInvariant()`（改坏 2） |
| 81013 之后程序一直重试，日志刷屏 | 把数据问题当成暂时故障 | 81013 直接停下，输出名单（改坏 3） |
| 按部门发，unlicenseduser 是空的，仍有人没收到 | 官方说明：toparty、totag 里没有许可的成员只是收不到 | 用了服务商应用时，向管理员确认许可开通情况 |
| 员工离职后，每次发送 invaliduser 里都有他 | 业务系统的名单没有同步离职 | 第 14 章：把 invaliduser 回写到员工表，定期清理 |

## 🎯 动手练习

### 练习 1：发给张三、孙七、不存在的 nobody，解释返回

把第 1 步的名单改成 `zhangsan`、`sunqi`、`nobody`，运行后回答：

- errcode 是多少？为什么不是 81013？
- invaliduser 里有谁？各是什么原因？能不能只从返回里区分出这两个原因？

**验收标准**：输出里 invaliduser 是 `sunqi`、`nobody` 两个，只有张三收到；三个问题都能说出依据。

### 练习 2：逐个输出原因提示，并追加到日志文件

在第 3 步的基础上：

- 每个没收到的账号，输出它在哪个字段，以及「下一步该查什么」的提示；
- 把时间、msgid、账号、提示追加到当前目录的 `invalid-receivers.log`，一个账号一行，用 Tab 分隔；
- 不重发。

**验收标准**：

- 用 `MOCK_UNLICENSED=zhaoliu` 运行：屏幕上 SunQi、zhouba、zhaoliu 三行带提示，ZhangSan、lisi 是 √；
- 日志文件里多 3 行，账号是小写；运行前文件里已有的内容还在；
- 全部有效时不写文件。

卡住了看文末参考答案。

## 📌 一句话总结

部分无效照发并列出名单，全部无效报 81013；无效是数据问题，记下来交给人，不重试。

## 下一章

本章的名单都写死在代码里。实际系统里，名单来自 HR 或业务数据库。第 14 章 [组合：从 SQL Server 读接收人](ch14-receivers-from-db.md)：从员工表按部门查出在职员工发送，再把 invaliduser 回写到表里。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

只改名单那一行：

```csharp
// Ch13Demo\Program.cs（练习 1：发给张三、孙七、nobody）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

// 张三正常；孙七不在可见范围；nobody 企业里没有这个账号
string[] toUsers = { "zhangsan", "sunqi", "nobody" };

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 发消息（第 9 章讲过：多个账号用 | 连起来）
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = string.Join("|", toUsers),
    msgtype = "text",
    agentid = agentId,
    text = new { content = "请于本周五前提交第四季度销售预测表。" },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine($"原始返回：{result!.ToJsonString(json)}");

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
int bad = 0;
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
{
    string value = $"{result[key]}";                 // 字段不存在时得到空字符串
    if (value == "") continue;
    string[] ids = value.Split('|');
    bad += ids.Length;
    Console.WriteLine($"  {key}（{ids.Length} 个）：{string.Join("、", ids)}");
}
Console.WriteLine($"提交 {toUsers.Length} 个账号，其中 {bad} 个没收到。");
```

运行结果（模拟接口实测）：

```
原始返回：{"errcode":0,"errmsg":"ok","invaliduser":"sunqi|nobody","invalidparty":"","invalidtag":"","unlicenseduser":"","msgid":"MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9"}
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
  invaliduser（2 个）：sunqi、nobody
提交 3 个账号，其中 2 个没收到。
```

```
[收到] zhangsan 张三  text  请于本周五前提交第四季度销售预测表。
```

| 问题 | 回答 |
|---|---|
| errcode 是多少，为什么不是 81013 | 0。张三有效，至少一个人收到，所以是「部分无效」；81013 只在一个有效接收人都没有时出现 |
| invaliduser 里有谁 | sunqi：在通讯录里，但在根部门，不在可见范围；nobody：通讯录里没有这个账号 |
| 能不能只从返回里区分 | 不能。两个人都在 invaliduser 里，返回不带原因。要去管理后台通讯录搜一下：搜得到的是可见范围问题，搜不到的是账号问题 |

### 练习 2 参考答案

思路：在第 3 步的逐个对照里，给两种字段各写一句提示；收集成 `List<string>`，最后一次性 `File.AppendAllLines`。全部有效时列表为空，不写文件。

```csharp
// Ch13Demo\Program.cs（练习 2：逐个输出原因提示，并追加到日志文件）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

// 名单可能来自别的系统，大小写不统一：ZhangSan、SunQi
string[] toUsers = { "ZhangSan", "lisi", "SunQi", "zhouba", "zhaoliu" };

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 发消息（第 9 章讲过）
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = string.Join("|", toUsers),
    msgtype = "text",
    agentid = agentId,
    text = new { content = "请于本周五前提交第四季度销售预测表。" },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");

// ④ 返回包里的 userid 统一是小写（官方文档写明），所以两边都转成小写再比
var invalid = $"{result["invaliduser"]}".Split('|', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
var unlicensed = $"{result["unlicenseduser"]}".Split('|', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
var logLines = new List<string>();
foreach (string u in toUsers)
{
    string id = u.ToLowerInvariant();
    string? reason = null;
    // invaliduser 不区分「不在可见范围」「账号不存在」「已离职」，只能把几种可能都列出来
    if (invalid.Contains(id)) reason = "invaliduser：不在可见范围，或账号不存在、已离职。先在通讯录里搜这个账号";
    else if (unlicensed.Contains(id)) reason = "unlicenseduser：在可见范围内，但没有基础接口许可。联系管理员或服务商";
    if (reason == null) { Console.WriteLine($"  √ {u}"); continue; }
    Console.WriteLine($"  × {u}  {reason}");
    logLines.Add($"{DateTime.Now:yyyy-MM-dd HH:mm:ss}\t{result["msgid"]}\t{id}\t{reason}");
}

// ⑤ 追加到日志文件，留给管理员核对。不自动重发：名单不改，重发结果一样
if (logLines.Count > 0)
{
    File.AppendAllLines("invalid-receivers.log", logLines);
    Console.WriteLine($"{logLines.Count} 个无效接收人已追加到 {Path.GetFullPath("invalid-receivers.log")}");
}
```

测试前先在当前目录放一个已有一行的 `invalid-receivers.log`，用 `MOCK_UNLICENSED=zhaoliu` 运行（模拟接口实测）：

```
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
  √ ZhangSan
  √ lisi
  × SunQi  invaliduser：不在可见范围，或账号不存在、已离职。先在通讯录里搜这个账号
  × zhouba  invaliduser：不在可见范围，或账号不存在、已离职。先在通讯录里搜这个账号
  × zhaoliu  unlicenseduser：在可见范围内，但没有基础接口许可。联系管理员或服务商
3 个无效接收人已追加到 /tmp/wecomrun.94ZH/invalid-receivers.log
```

文件内容（实测，各列之间是 Tab）：

```
2026-12-15 08:00:00	MOCK_MSG_OLD	zhouba	上次记下的
2026-12-16 23:52:02	MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9	sunqi	invaliduser：不在可见范围，或账号不存在、已离职。先在通讯录里搜这个账号
2026-12-16 23:52:02	MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9	zhouba	invaliduser：不在可见范围，或账号不存在、已离职。先在通讯录里搜这个账号
2026-12-16 23:52:02	MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9	zhaoliu	unlicenseduser：在可见范围内，但没有基础接口许可。联系管理员或服务商
```

第一行是原来就有的。注意 zhouba 昨天就出现过：同一个账号反复出现在日志里，说明数据源没有同步离职，这正是第 14 章要解决的。

沙箱里的路径是临时目录；你在 `D:\wecom-msg\Ch13Demo` 里 `dotnet run`，文件就在 `D:\wecom-msg\Ch13Demo\invalid-receivers.log`。

| 写法 | 为什么 |
|---|---|
| 日志里写小写的 `id` | 和返回包一致，以后按账号搜日志时不用考虑大小写 |
| 日志里带 msgid | 以后要撤回这条消息（第 28 章），或者对照第 30 章的发送记录时用得上 |
| `File.AppendAllLines` 一次写完 | 文件不存在时自动创建，存在时追加 |
| 提示写「先在通讯录里搜」 | invaliduser 的三种原因从返回里分不出来，提示写的是下一步动作，不假装知道原因 |
