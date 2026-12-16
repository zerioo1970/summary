# 第 18 章 群用完了怎么办

## 这一章解决什么问题

项目结项了，2026年超声项目群用不着了。你想让程序把它「解散」：群消失，以后也不再往里发通知。

先说结论：**群聊会话的接口里没有解散群这个功能**。这一章先核对官方文档，把「接口能做什么、不能做什么」说清楚；然后给出程序能做的替代做法：**发一条说明、群名加「【已停用】」、数据库里 IsActive 改成 0**，并且以后发消息前先检查 IsActive。最后说一说群主在手机上解散了群，程序会遇到什么（这部分大多需要真实企业验证）。

## 开始之前

- 前面几章你已经会了：
  - 第 9 章：`dbo.WeComAppChat` 的 `IsActive` 列（1 在用，0 停用）；
  - 第 12 章：从表里读群、单个群出错 `continue`；
  - 第 15 章：只传 `name` 改群名，先改企业微信、后改数据库；
  - 第 10 章：用 `appchat/send` 发一条文本消息（第 19 章细讲）。
- 需要的环境：和第 9 章一样，项目装好 `Microsoft.Data.SqlClient` 7.1.1 和 `System.Security.Cryptography.Pkcs` 10.0.16（第 9 章 9.3 节）。
- 本章预计用时：45 分钟。

本章的新概念有两个：**接口不能解散群**、**停用标记**（只在自己的表里有意义的「停用」）。

> ⚠ 第 1 步会真的往群里发一条消息、改群名，群成员手机上都能看到。连真实企业时用测试群。

---

## 18.1 现状：接口不能解散群

### 核对官方文档（2026-12 核对）

| 核对了什么 | 结果 |
|---|---|
| 「应用发送消息到群聊会话」目录下有哪些文档 | 概述（[90244](https://developer.work.weixin.qq.com/document/path/90244)）、创建群聊会话（[90245](https://developer.work.weixin.qq.com/document/path/90245)）、修改群聊会话（[98913](https://developer.work.weixin.qq.com/document/path/98913)）、获取群聊会话（[98914](https://developer.work.weixin.qq.com/document/path/98914)）、应用推送消息（[90248](https://developer.work.weixin.qq.com/document/path/90248)）。没有第六篇 |
| 四篇接口文档的正文里有没有「解散」 | 没有。出现「解散」两个字的地方都在左边的文档导航里，是别的产品（微盘的「解散空间」） |
| `appchat/update` 的参数 | 只有 chatid、name、owner、add_user_list、del_user_list，没有「解散」「状态」之类的参数 |
| 全局错误码（[90313](https://developer.work.weixin.qq.com/document/path/90313)）里和「解散」有关的 | 49008「群已经解散」，说明是「群主已经解散群聊」。没写哪些接口会返回它（见 18.5 节） |
| 网上搜索 | 能搜到的讨论都是客户群、微信群的解散，和群聊会话无关 |

![群聊会话的接口里，没有「解散群」](images/ch18-01-接口能做和不能做的.png)

以上内容已转述。

### 不能靠「试一下」来确认

用假 token 调一个不存在的接口名（`appchat/dismiss`，dismiss 是英文「解散」），真实服务器返回的仍然是 40014（✅ 真实服务器）。`body.json` 的内容写成 `{"chatid":"proj2026"}`，建文件的方法见第 1 章 1.6 节：

```
PS D:\wecom-chat> curl.exe -s -X POST -H "Content-Type: application/json" -d "@body.json" "https://qyapi.weixin.qq.com/cgi-bin/appchat/dismiss?access_token=abc123"
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797460760448151859210143], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
```

和第 1 章 1.7 节一样：凭证不对时，服务器不看接口名。所以「接口不存在」只能以官方文档为准，没法用假 token 试出来。⚠ 带真 token 调 `appchat/dismiss` 会返回什么，未实测。

### 手机上能不能解散

| 问题 | 状态 |
|---|---|
| 群主在手机上能不能解散程序建的群 | 本书目录计划里写的是「群主可以在手机上解散」，但官方接口文档没有说明。⚠ 未实机验证 |
| 群主以外的成员能不能退群 | 普通群一般可以，程序建的群是否一样，⚠ 未实机验证 |
| 管理后台能不能解散 | ⚠ 未核实 |

## 18.2 替代做法：停用

**停用标记**：在你自己的表里把这个群标成「不用了」（`IsActive = 0`），程序以后不再管它。企业微信那边群还在，成员也还在，只是程序不再往里发通知、不再同步成员、不再盘点。

光改表还不够：群成员不知道发生了什么，看到群名也不知道这个群还用不用。所以停用做三件事：

| 做什么 | 用哪个接口 | 为什么 |
|---|---|---|
| ① 发一条停用说明 | `appchat/send` | 让成员知道以后不会再有通知，可以自己退群或者把群设成免打扰 |
| ② 群名前加「【已停用】」 | `appchat/update`，只传 name（第 15 章） | 在会话列表里一眼看出这个群不用了 |
| ③ 表里 IsActive 改成 0 | 自己的 `UPDATE` | 程序以后靠它判断「这个群不管了」（18.4 节） |

还有一些做法，本书不推荐：

| 做法 | 问题 |
|---|---|
| 把成员都移出，只留群主一个人 | 移出群主要同时指定新群主（第 16 章），最后总要留一个人；聊天记录对被移出的人就看不到了（⚠ 未实机验证）；以后项目复盘想找人也麻烦 |
| 直接 `DELETE` 表里这一行 | chatid 只返回一次（第 1 章），删了以后就再也管不了这个群，连「它是哪个项目的」都查不到 |
| 只改表，不发说明、不改名 | 成员不知道这个群停用了，可能还在里面等通知 |

**什么时候不该停用**：

| 情况 | 更合适的做法 |
|---|---|
| 项目只是暂停，过几个月还要用 | 保持在用，或者只改群名加「【暂停】」，表里不动 |
| 群里大家还在讨论，只是不需要程序发通知了 | 只改表（IsActive = 0），不改名、不发说明，免得打扰 |
| 想彻底清理企业里的群 | 接口做不到。请群主在手机上处理（⚠ 未实机验证） |

## 18.3 第 1 步：停用一个群

停用的顺序和第 9、15 章一样，**先改企业微信，后改数据库**：

![停用一个群：先企业微信，后数据库](images/ch18-02-停用的三步顺序.png)

本章的测试数据。在 SSMS 里选 `WeComDemo` 库，先执行第 9 章的 `01-create-table.sql`，再执行下面的脚本（做法见第 9 章 9.2 节；如果表里已经有第 9–12 章留下的同名行，会因为主键重复报 2627，先 `DELETE FROM dbo.WeComAppChat;` 清空再执行）：

```sql
-- code\ch18\sql\01-test-data.sql（第 18 章：测试数据，先执行第 9 章的 01-create-table.sql）
-- 和模拟接口里已有的群对照：proj2026、notice01 是本应用建的，other001 是别的应用建的（操作返回 86008）
INSERT INTO dbo.WeComAppChat (ChatId, ChatName, OwnerId, Purpose, CreateTime) VALUES
('proj2026', N'2026年超声项目群', 'zhangsan', N'2026年超声项目，已结项', '2025-11-01 09:00'),
('notice01', N'销售部通知群',     'wangwu',   N'销售部日常通知',         '2026-03-01 14:00'),
('other001', N'别的应用建的群',   'sunqi',    N'录错的数据',             '2025-06-01 10:00');
```

在 `D:\wecom-chat` 下建项目 `Ch18Demo`，装好两个 NuGet 包（命令和第 9 章 9.3 节一样）：

```
PS D:\wecom-chat> dotnet new console -n Ch18Demo
PS D:\wecom-chat> cd Ch18Demo
PS D:\wecom-chat\Ch18Demo> dotnet add package Microsoft.Data.SqlClient --version 7.1.1
PS D:\wecom-chat\Ch18Demo> dotnet add package System.Security.Cryptography.Pkcs --version 10.0.16
```

`Program.cs` 整个替换成：

```csharp
// Ch18Demo\Program.cs（第 1 步：停用一个群：发说明 → 改名加「【已停用】」→ 数据库 IsActive 改成 0）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";
string chatId = "proj2026";
string prefix = "【已停用】";

// ① 先查自己的表：没有这个群、或者已经停用过，就什么都不做
using (var conn = new SqlConnection(connStr))
{
    conn.Open();
    using var cmd = new SqlCommand("SELECT IsActive FROM dbo.WeComAppChat WHERE ChatId = @ChatId", conn);
    cmd.Parameters.AddWithValue("@ChatId", chatId);
    object? isActive = cmd.ExecuteScalar();            // 查不到是 null；bit 列读出来是 bool
    if (isActive == null) { Console.WriteLine($"表里没有 {chatId}"); return; }
    if (!(bool)isActive) { Console.WriteLine($"{chatId} 已经停用过了"); return; }
}

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ② 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ③ 读现在的群名（可能有人在手机上改过，第 12 章）
var chat = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)chat!["errcode"]! != 0) { Console.WriteLine(chat.ToJsonString()); return; }
string name = (string)chat["chat_info"]!["name"]!;

// ④ 先发说明：让群成员知道发生了什么。这一步失败，后面什么都不改
var sendResp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = chatId,
    msgtype = "text",
    text = new { content = $"「{name}」对应的工作已经结束，本群停用：程序不再往这里发通知，也不再同步成员。聊天记录保留，大家可以自行退群。" },
}, json);
var sendResult = await sendResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)sendResult!["errcode"]! != 0) { Console.WriteLine(sendResult.ToJsonString()); return; }
Console.WriteLine("已发停用说明");

// ⑤ 改群名：加前缀。已经有前缀就不重复加；超过 50 个字时自己先截断，和企业微信的截断结果一样（第 15 章）
string newName = name.StartsWith(prefix) ? name : prefix + name;
if (newName.Length > 50) newName = newName[..50];
var updResp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", new
{
    chatid = chatId,
    name = newName,
}, json);
var updResult = await updResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)updResult!["errcode"]! != 0) { Console.WriteLine(updResult.ToJsonString()); return; }
Console.WriteLine($"群名已改成：{newName}");

// ⑥ 最后改数据库：企业微信两步都成功了才标记停用（先改企业微信，后改库，第 15 章）
using (var conn = new SqlConnection(connStr))
{
    conn.Open();
    using var cmd = new SqlCommand(
        "UPDATE dbo.WeComAppChat SET IsActive = 0, ChatName = @ChatName WHERE ChatId = @ChatId", conn);
    cmd.Parameters.AddWithValue("@ChatName", newName);
    cmd.Parameters.AddWithValue("@ChatId", chatId);
    cmd.ExecuteNonQuery();
}
Console.WriteLine($"{chatId} 已停用（dbo.WeComAppChat.IsActive = 0）");
```

```
PS D:\wecom-chat\Ch18Demo> dotnet run
```

### 运行结果（模拟接口 + 沙箱 SQL Server 实测）

```
已发停用说明
群名已改成：【已停用】2026年超声项目群
proj2026 已停用（dbo.WeComAppChat.IsActive = 0）
```

运行后在 SSMS 里查表（实测，查询是 `SELECT ChatId, ChatName, IsActive FROM dbo.WeComAppChat ORDER BY CreateTime`）：

```
ChatId|ChatName|IsActive
------|--------|--------
other001|别的应用建的群|1
proj2026|【已停用】2026年超声项目群|0
notice01|销售部通知群|1
```

模拟接口收到的两个 POST 请求体，中文原样发出（实测，地址里的 access_token 省略）：

```
POST /cgi-bin/appchat/send {"chatid":"proj2026","msgtype":"text","text":{"content":"「2026年超声项目群」对应的工作已经结束，本群停用：程序不再往这里发通知，也不再同步成员。聊天记录保留，大家可以自行退群。"}}
POST /cgi-bin/appchat/update {"chatid":"proj2026","name":"【已停用】2026年超声项目群"}
```

**看到什么算对**：三行输出都有；表里 proj2026 的 IsActive 是 0，ChatName 带前缀；其他两行不变。

⚠ 真实企业的成功输出、手机上看到的说明和新群名未实机验证。连真实服务器（✅ 真实服务器，先查完表，再在 gettoken 停下）：

```
{"errcode":40013,"errmsg":"invalid corpid, hint: [1797460719356212105330316], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

### 拆解

| 代码 | 作用 |
|---|---|
| `cmd.ExecuteScalar()` 返回 `object?` | 只取一个值。查不到行时是 `null`；`bit` 列有值时读出来是 `bool` |
| 第 ① 步在取 token 之前 | 表里没有、或者已经停用过，就不必连企业微信。已经停用的群再跑一遍，什么都不会发生（18.6 节改坏 3） |
| 群名从 `appchat/get` 读，不用表里的 | 群名可能被人在手机上改过（第 12 章）。说明里写的、加前缀的都应该是现在的群名 |
| 先 send 再 update | 说明里写的是原来的群名，成员能对上号。顺序反过来也可以，只是说明里会出现「【已停用】…」 |
| `name.StartsWith(prefix)` | 已经有前缀就不重复加，避免「【已停用】【已停用】…」 |
| `newName[..50]` | 范围运算符，取前 50 个字。第 15 章讲过群名超过 50 个字会被截断，这里自己先截，写进表里的和企业微信里的一样 |
| 每一步失败都 `return` | 单个群的停用，任何一步失败都不该往下走。最后一步才改表，所以表里的 IsActive = 0 一定代表企业微信那边也改好了 |

## 18.4 第 2 步：以后不再往停用的群发消息

停用只记在你的表里，**企业微信不知道**。往停用的群发消息，接口照样成功（18.6 节改坏 2）。所以每个发消息的程序，发之前都要查一下 IsActive。

![「停用」只记在你的表里，企业微信不知道](images/ch18-03-发送前检查IsActive.png)

再加一份测试数据，表示 proj2026 已经按第 1 步停用过：

```sql
-- code\ch18\sql\02-retired.sql（第 18 章第 2 步用：proj2026 已经按第 1 步停用过）
UPDATE dbo.WeComAppChat SET IsActive = 0, ChatName = N'【已停用】2026年超声项目群' WHERE ChatId = 'proj2026';
```

`Program.cs` 整个替换成：

```csharp
// Ch18Demo\Program.cs（第 2 步：发消息前先查 IsActive，停用的群不发）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";
string[] targets = { "notice01", "proj2026", "proj2099" };   // 要发通知的群（实际从业务数据来）
string content = "明天上午 10 点在三楼会议室开月度例会。";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

using var conn = new SqlConnection(connStr);
conn.Open();
foreach (var chatId in targets)
{
    // ② 发之前查自己的表。企业微信不知道你「停用」了这个群，往里发照样成功，只能自己拦
    using var cmd = new SqlCommand("SELECT IsActive FROM dbo.WeComAppChat WHERE ChatId = @ChatId", conn);
    cmd.Parameters.AddWithValue("@ChatId", chatId);
    object? isActive = cmd.ExecuteScalar();
    if (isActive == null) { Console.WriteLine($"{chatId}：表里没有，不发"); continue; }
    if (!(bool)isActive) { Console.WriteLine($"{chatId}：已停用，不发"); continue; }

    // ③ 在用的群才发（第 19 章细讲 appchat/send）
    var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
    {
        chatid = chatId,
        msgtype = "text",
        text = new { content },
    }, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    Console.WriteLine((int)result!["errcode"]! == 0 ? $"{chatId}：已发送" : $"{chatId}：发送失败 {result["errcode"]}");
}
```

### 运行结果（模拟接口 + 沙箱 SQL Server 实测）

```
notice01：已发送
proj2026：已停用，不发
proj2099：表里没有，不发
```

模拟接口只收到一条 send，发给 notice01（实测，地址里的 access_token 省略）：

```
POST /cgi-bin/appchat/send {"chatid":"notice01","msgtype":"text","text":{"content":"明天上午 10 点在三楼会议室开月度例会。"}}
```

**看到什么算对**：三个群三种结果，只有 notice01 真的发了。

### 拆解

| 代码 | 作用 |
|---|---|
| 一个连接用到底，循环里每次 `new SqlCommand` | 这里每次只 `ExecuteScalar` 取一个值，没有开着的 reader，所以可以在同一个连接上一条接一条执行（和第 12 章改坏 2 不同） |
| 表里没有也不发 | 表里没有的 chatid 来路不明，可能是手工抄错的。只往登记过、在用的群发 |
| `text = new { content }` | `content` 是同名变量，匿名对象里只写变量名，属性名就是 `content`。和写 `content = content` 一样 |

更省事的办法：发消息的程序直接用 `SELECT ChatId FROM dbo.WeComAppChat WHERE IsActive = 1 …` 取要发的群，停用的群根本不会出现在名单里。第 12 章读表时就带了这个条件，第 30 章发通知时也会这样做。本步的写法适合「目标群是别人给的」的情况，比如通知表里写着要发到哪个 chatid。

## 18.5 群主在手机上解散了群，程序会怎样

这一节的内容大多**需要真实企业验证**，下面把查到的和查不到的分开列出来。

### 查到的

| 事实 | 出处 |
|---|---|
| 全局错误码里有 49008「群已经解散」，说明是「群主已经解散群聊」 | [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)，内容已转述 |
| 49008 适用于哪些接口，文档没写 | 同上 |
| 四篇群聊会话接口文档都没有提到群被解散的情况 | 90245、98913、98914、90248 |
| 企业微信不会主动通知你的程序「群被解散了」（群聊会话接口没有回调） | 第 1 章 1.2 节：服务器不会主动找你。⚠ 是否有相关的事件回调，未核实 |

### 查不到的（⚠ 未核实，需要真实企业验证）

| 问题 | 状态 |
|---|---|
| 解散后调 `appchat/get`，返回 49008、86003 还是别的 | ⚠ 未核实 |
| 解散后调 `appchat/send`，返回错误还是返回 0（消息被丢弃） | ⚠ 未核实 |
| 解散后能不能用同一个 chatid 再建群（86215 还是成功） | ⚠ 未核实 |
| 程序建的群，群主在手机上是否有「解散群聊」按钮 | ⚠ 未实机验证 |

### 建议的做法

不管上面的答案是什么，程序都能这样应对：

| 做法 | 说明 |
|---|---|
| 定期跑第 12 章的盘点程序 | 解散的群一定会在 get 时出错，出现在「查不到的群」里 |
| 第 12 章练习 2 的停用条件里加上 49008 | `int[] notOurs = { 86003, 86008, 49008 };`。真实服务器如果返回的是 86003，原来的写法已经能处理 |
| 发送失败时记录 errcode | 第 30 章的发送记录表会记下每次的发送结果。看到 49008 或 86003，就知道这个群没了 |
| 第一次遇到时，把真实的返回记下来 | 补进你们自己的操作手册，也欢迎补进本书 |

还有一个办法能减少这种情况：和群主说好，程序建的群**不要在手机上解散**，用完了告诉管理员，按本章停用。群在，chatid 就在，程序始终知道它的状态。

## 18.6 改坏一处试试

### 改坏 1：停用一个别的应用建的群

把第 1 步的 `chatId` 改成 `"other001"`（表里有这一行，但群是别的应用建的）。运行结果（模拟接口 + 实测）：

```
{"errcode":86008,"errmsg":"not allowed to operate chat created by other app, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=86008"}
```

查表（实测）：

```
ChatId|ChatName|IsActive
------|--------|--------
other001|别的应用建的群|1
proj2026|2026年超声项目群|1
notice01|销售部通知群|1
```

在 `appchat/get` 这一步就停下了，没发说明、没改名，表里的 IsActive 也还是 1。这就是「先企业微信、后数据库」的效果：企业微信那边没办成，表里就不会被标成停用。这种群程序本来就管不了，按第 12 章练习 2 的办法，只改表就行。86008 是模拟接口按官方错误码表返回的，真实服务器 ⚠ 未实测。

### 改坏 2：发消息前不查 IsActive

把第 2 步里 `if (!(bool)isActive) { … continue; }` 这一行删掉。运行结果（模拟接口 + 实测）：

```
notice01：已发送
proj2026：已发送
proj2099：表里没有，不发
```

模拟接口收到了两条 send，第二条发给了已停用的 proj2026（实测，地址里的 access_token 省略）：

```
POST /cgi-bin/appchat/send {"chatid":"notice01","msgtype":"text","text":{"content":"明天上午 10 点在三楼会议室开月度例会。"}}
POST /cgi-bin/appchat/send {"chatid":"proj2026","msgtype":"text","text":{"content":"明天上午 10 点在三楼会议室开月度例会。"}}
```

errcode 是 0，**没有任何报错**。群名改成了「【已停用】」，对接口来说只是一个普通的群名。停用的群还在收通知，成员只会更糊涂。

### 改坏 3：对已经停用的群再跑一次第 1 步

用 `02-retired.sql` 把 proj2026 标成已停用，再运行第 1 步（模拟接口 + 实测）：

```
proj2026 已经停用过了
```

模拟接口的日志是空的：程序查完表就结束了，连 gettoken 都没有调。不会重复发说明，也不会改出「【已停用】【已停用】…」。

## 18.7 出错了怎么办

| 错误 | 含义 | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| errcode 86008 | 非法操作非自己创建的群 | 群是别的应用建的 | 程序管不了，只在表里停用 | 模拟接口；真实服务器 ⚠ 未实测 |
| errcode 86003 | chatid 不存在 | 表里录错；群可能已被解散（⚠ 未核实） | 只在表里停用 | 模拟接口（第 12 章）；真实服务器 ⚠ 未实测 |
| errcode 49008 | 群已经解散 | 群主已经解散群聊。哪些接口返回它，文档没写 | 只在表里停用 | ⚠ 未实测，取自全局错误码 |
| errcode 86101 | 仅群主才有操作权限 | 全局错误码里有，是否会出现在群聊会话接口，文档没写 | ⚠ 未核实 | ⚠ 未实测，取自全局错误码 |
| errcode 40014 | 不合法的 access_token | token 不对；带假 token 时连不存在的接口名也返回它 | 重新取 token；接口是否存在看官方文档 | ✅ 真实服务器 |
| errcode 40013 | 不合法的企业 ID | 企业 ID 写错 | 到管理后台「我的企业」复制 | ✅ 真实服务器 |
| 停用的群还在收通知，接口返回 0 | 发消息的程序没查 IsActive | 改坏 2 | 发前检查，或只从 `IsActive = 1` 里取 chatid | ✅ 模拟接口 |
| 群名变成「【已停用】【已停用】…」 | 重复加前缀 | 没检查 `StartsWith` | 加前缀前先检查 | ⚠ 未实测（本章程序已防住） |

错误码含义取自官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)，内容已转述。

---

## 🧱 类比

停用群很像你在业务系统里做**逻辑删除**：

| 业务系统 | 群聊会话 |
|---|---|
| 客户表不真删，`IsDeleted = 1` | 群不能解散，`IsActive = 0` |
| 所有查询都要带 `WHERE IsDeleted = 0`，漏一个地方就把「已删除」的客户显示出来了 | 所有发消息的程序都要查 IsActive，漏一个就往停用的群发通知（改坏 2） |
| 删除前在页面上提示「此客户已停用」 | 群名加「【已停用】」，发一条说明 |
| 真删一行，关联数据就找不回来了 | 删了表里这一行，chatid 就丢了 |

区别在于：逻辑删除时，数据整个在你的库里；群却在企业微信那边，你只能管住自己的程序，管不住群里的人。

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 找遍文档也找不到解散群的接口 | 群聊会话接口本来就没有 | 用本章的停用做法 |
| 停用的群还在收通知 | 有一个发消息的程序没查 IsActive | 发消息的程序统一从 `IsActive = 1` 里取 chatid |
| 表里标了停用，企业微信里群名没变 | 先改了库，企业微信那一步失败了 | 先企业微信、后数据库 |
| 删了表里的一行，后来想找这个群找不到 | chatid 只返回一次 | 不删，只停用 |
| 群主在手机上解散了群，程序天天报错 | 程序不知道群没了 | 定期盘点（第 12 章），出错的群停用 |
| 把成员全移出想让群「消失」 | 群主必须留一个，群也不会消失 | 不要这样做，用停用 |

## 🎯 动手练习

### 练习 1：批量停用创建超过一年的群

停用表里 `IsActive = 1`、并且 `CreateTime` 早于一年前的全部群。用本章的测试数据（今天按 2026-12-16 算）：proj2026 建于 2025-11-01，other001 建于 2025-06-01，notice01 建于 2026-03-01。

**验收标准**：

- 选中的是 other001 和 proj2026，notice01 不在里面；
- other001 返回 86008，跳过，不影响 proj2026；
- 运行后表里只有 proj2026 的 IsActive 变成 0，群名带「【已停用】」；
- 「超过一年」在 SQL 里判断，不把全表读进程序再筛。

注意：结果取决于你运行那天的日期。比如 2027-03-01 以后运行，notice01 也满一年了，会一起被选中。想得到和上面一样的结果，把测试数据里的 `CreateTime` 改成相对今天的日期，例如 `DATEADD(MONTH, -13, SYSDATETIME())`。

### 练习 2：停用前把群成员名单存档

停用 proj2026 之前，把它当时的成员和群主存进一张存档表 `dbo.WeComAppChatMemberArchive`：

```sql
-- code\ch18\sql\03-archive-table.sql（第 18 章练习 2：停用前把群成员存档）
IF OBJECT_ID(N'dbo.WeComAppChatMemberArchive', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.WeComAppChatMemberArchive
    (
        ChatId      varchar(32) NOT NULL,                       -- 哪个群
        UserId      varchar(64) NOT NULL,                       -- 成员账号
        IsOwner     bit         NOT NULL DEFAULT 0,             -- 存档时是不是群主
        ArchiveTime datetime2   NOT NULL DEFAULT SYSDATETIME(), -- 什么时候存的
        CONSTRAINT PK_WeComAppChatMemberArchive PRIMARY KEY (ChatId, UserId)
    );
END
```

**验收标准**：

- 存档表里有 proj2026 的 3 个成员，zhangsan 的 IsOwner 是 1；
- 存档和 `IsActive = 0` 要么都写进去，要么都不写（用事务）；
- 企业微信那边（发说明、改名）失败时，两张表都不动。

卡住了看文末参考答案。

## 📌 一句话总结

接口不能解散群：发说明、改名加【已停用】、表里 IsActive 改 0，发消息前查 IsActive。

## 下一章

第三部分（管理群成员）到这里结束。第 19 章开始往群里发各种消息，先从最常用的 [发文本消息](ch19-send-text.md) 开始。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：「一年前」用 SQL 的 `DATEADD(YEAR, -1, SYSDATETIME())` 算，筛选在数据库里完成。读出 chatid 列表后，每个群做第 1 步的事；任何一步失败 `continue`。

```csharp
// Ch18Demo\Program.cs（练习 1 参考答案：批量停用 IsActive = 1 且创建超过一年的群）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";
string prefix = "【已停用】";

// ① 「超过一年」在 SQL 里算：以数据库服务器的时间为准，和 CreateTime 的默认值用的是同一个时钟
var chatIds = new List<string>();
using (var conn = new SqlConnection(connStr))
{
    conn.Open();
    using var cmd = new SqlCommand(
        "SELECT ChatId FROM dbo.WeComAppChat WHERE IsActive = 1 AND CreateTime < DATEADD(YEAR, -1, SYSDATETIME()) ORDER BY CreateTime", conn);
    using var reader = cmd.ExecuteReader();
    while (reader.Read())
        chatIds.Add(((string)reader["ChatId"]).Trim());
}
Console.WriteLine($"创建超过一年、还在用的群：{(chatIds.Count == 0 ? "无" : string.Join("、", chatIds))}");
if (chatIds.Count == 0) return;

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ② 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ③ 每个群做第 1 步的事。一个群失败 continue，不影响下一个（第 12 章）
int done = 0;
foreach (var chatId in chatIds)
{
    var chat = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
    if ((int)chat!["errcode"]! != 0) { Console.WriteLine($"× {chatId} 查询失败 {chat["errcode"]}，跳过"); continue; }
    string name = (string)chat["chat_info"]!["name"]!;

    var sendResp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
    {
        chatid = chatId,
        msgtype = "text",
        text = new { content = $"「{name}」已建立超过一年，本群停用：程序不再往这里发通知，也不再同步成员。聊天记录保留。" },
    }, json);
    var sendResult = await sendResp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)sendResult!["errcode"]! != 0) { Console.WriteLine($"× {chatId} 发说明失败 {sendResult["errcode"]}，跳过"); continue; }

    string newName = name.StartsWith(prefix) ? name : prefix + name;
    if (newName.Length > 50) newName = newName[..50];
    var updResp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", new { chatid = chatId, name = newName }, json);
    var updResult = await updResp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)updResult!["errcode"]! != 0) { Console.WriteLine($"× {chatId} 改名失败 {updResult["errcode"]}，跳过"); continue; }

    using var conn = new SqlConnection(connStr);
    conn.Open();
    using var cmd = new SqlCommand("UPDATE dbo.WeComAppChat SET IsActive = 0, ChatName = @ChatName WHERE ChatId = @ChatId", conn);
    cmd.Parameters.AddWithValue("@ChatName", newName);
    cmd.Parameters.AddWithValue("@ChatId", chatId);
    cmd.ExecuteNonQuery();
    Console.WriteLine($"√ {chatId} 已停用：{newName}");
    done++;
}
Console.WriteLine($"停用了 {done} 个群");
```

运行结果（模拟接口 + 沙箱 SQL Server 实测，沙箱的日期是 2026-12-16）：

```
创建超过一年、还在用的群：other001、proj2026
× other001 查询失败 86008，跳过
√ proj2026 已停用：【已停用】2026年超声项目群
停用了 1 个群
```

查表（实测）：

```
ChatId|ChatName|IsActive|CreateTime
------|--------|--------|----------
other001|别的应用建的群|1|2025-06-01 10:00:00.0000000
proj2026|【已停用】2026年超声项目群|0|2025-11-01 09:00:00.0000000
notice01|销售部通知群|1|2026-03-01 14:00:00.0000000
```

| 写法 | 为什么 |
|---|---|
| `DATEADD(YEAR, -1, SYSDATETIME())` | 用数据库服务器的时钟。`CreateTime` 的默认值也是 `SYSDATETIME()`，两边是同一个时钟，不会因为程序所在电脑的时间不准而选错 |
| `CreateTime < …` 直接比较列 | 不要写成 `DATEDIFF(DAY, CreateTime, SYSDATETIME()) > 365`：对列套函数，`CreateTime` 上就算有索引也用不上（这条你在 SQL 优化里应该见过） |
| 在循环里每个群开一次连接 | 一个群的企业微信两步都成功才写库，写完就关。群多时也可以像第 12 章那样，最后统一写 |

other001 是别的应用建的，程序停用不了它的群名，但它确实「超过一年、程序管不了」。如果想把它在表里也标成停用，用第 12 章练习 2 的办法单独处理。

### 练习 2 参考答案

思路：企业微信的部分（get、send、update）和第 1 步一样，失败就 `return`，两张表都不碰。写库时 `BeginTransaction()`，存档的 INSERT 和停用的 UPDATE 都挂在这个事务上，最后 `Commit()`。中间任何一条出错抛异常，`using` 结束时事务没提交就会自动回滚。

```csharp
// Ch18Demo\Program.cs（练习 2 参考答案：停用前把群成员名单存档到表里）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";
string chatId = "proj2026";
string prefix = "【已停用】";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 读现在的群：群名、群主、成员。存档要的就是这一刻的名单
var chat = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)chat!["errcode"]! != 0) { Console.WriteLine(chat.ToJsonString()); return; }
string name = (string)chat["chat_info"]!["name"]!;
string owner = (string)chat["chat_info"]!["owner"]!;
var users = chat["chat_info"]!["userlist"]!.AsArray().Select(u => (string)u!).ToList();

// ③ 发说明、改名（第 1 步）
var sendResp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = chatId,
    msgtype = "text",
    text = new { content = $"「{name}」对应的工作已经结束，本群停用：程序不再往这里发通知，也不再同步成员。聊天记录保留。" },
}, json);
var sendResult = await sendResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)sendResult!["errcode"]! != 0) { Console.WriteLine(sendResult.ToJsonString()); return; }

string newName = name.StartsWith(prefix) ? name : prefix + name;
if (newName.Length > 50) newName = newName[..50];
var updResp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", new { chatid = chatId, name = newName }, json);
var updResult = await updResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)updResult!["errcode"]! != 0) { Console.WriteLine(updResult.ToJsonString()); return; }

// ④ 存档和停用放在同一个事务里：要么都写进去，要么都不写，不会出现「停用了却没存档」
using var conn = new SqlConnection(connStr);
conn.Open();
using var tran = conn.BeginTransaction();
foreach (var u in users)
{
    using var ins = new SqlCommand(
        "INSERT INTO dbo.WeComAppChatMemberArchive (ChatId, UserId, IsOwner) VALUES (@ChatId, @UserId, @IsOwner)", conn, tran);
    ins.Parameters.AddWithValue("@ChatId", chatId);
    ins.Parameters.AddWithValue("@UserId", u);
    ins.Parameters.AddWithValue("@IsOwner", u == owner);
    ins.ExecuteNonQuery();
}
using var upd = new SqlCommand(
    "UPDATE dbo.WeComAppChat SET IsActive = 0, ChatName = @ChatName WHERE ChatId = @ChatId", conn, tran);
upd.Parameters.AddWithValue("@ChatName", newName);
upd.Parameters.AddWithValue("@ChatId", chatId);
upd.ExecuteNonQuery();
tran.Commit();
Console.WriteLine($"{chatId} 已停用，存档了 {users.Count} 个成员（群主 {owner}）");
```

运行结果（模拟接口 + 沙箱 SQL Server 实测）：

```
proj2026 已停用，存档了 3 个成员（群主 zhangsan）
```

查两张表（实测）：

```
ChatId|UserId|IsOwner
------|------|-------
proj2026|lisi|0
proj2026|wangwu|0
proj2026|zhangsan|1

ChatId|ChatName|IsActive
------|--------|--------
proj2026|【已停用】2026年超声项目群|0
```

| 写法 | 为什么 |
|---|---|
| `new SqlCommand(sql, conn, tran)` | 第三个参数把命令挂到事务上。开了事务以后，这个连接上的命令**必须**带上 tran，否则会抛异常，这和你在 WebForm 里用 `SqlTransaction` 时一样 |
| `ins.Parameters.AddWithValue("@IsOwner", u == owner)` | C# 的 `bool` 传给 `bit` 列，true 存成 1 |
| 主键 `(ChatId, UserId)` | 同一个群同一个人只存一次。同一个群存档两次会报 2627（第 9 章），说明已经停用过了 |
| 存档放在企业微信两步之后 | 存档记的是「停用那一刻」的名单。企业微信那边失败时群没停用，也就不需要存档 |

事务只能管住数据库这一边。企业微信改名成功、写库失败时，两边仍然会不一致；这时表里 IsActive 还是 1，再运行一次：群名已经有前缀不会重复加，但会再发一次说明。要避免重发，可以先读群名，已经带「【已停用】」就跳过发说明这一步。
