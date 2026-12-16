# 第 16 章 更换群主

## 这一章解决什么问题

项目负责人换了，群主也该跟着换；原群主离职，更要先把群主交出去。第 14 章已经看到：直接把群主移出群会报错。这一章用 `appchat/update` 的 `owner` 字段更换群主，再把「移出原群主」和「指定新群主」放进同一次调用。

## 开始之前

- 前面几章你已经会了：
  - 第 7 章：建群时 `owner` 指定群主，不指定时系统从成员中随机选一个；
  - 第 13、14 章：`add_user_list`、`del_user_list`；第 14 章改坏 1 里移出群主报了 86005；
  - 第 14 章 14.5 节：员工离职时「先处理群，再删通讯录」，第 2 步就是本章要做的事。
- 本章的程序操作模拟接口里已有的群 `proj2026`（张三、李四、王五，群主张三），不连数据库。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：45 分钟。

本章的新概念有两个：**`owner`**、**移出群主时必须同时指定新群主**。

---

## 16.1 群主能做什么

**白话定义**：群主（owner）是群里有管理权限的那个成员。每个群有且只有一个群主。`appchat/update` 请求体里的 `owner` 字段是「新群主的账号」，写了就换群主，不写群主不变。

群主在手机上的权限（一般的企业微信内部群）：

![群主在手机上：群聊信息页](images/ch16-03-手机上的群主.png)

| 群主一般能做 | 说明 |
|---|---|
| 转让群主 | 把群主交给群里另一个人 |
| 移除成员 | 普通成员一般不能踢人 |
| 设置群管理员、群公告等 | 具体有哪些开关以客户端版本为准 |
| 解散群聊 | 接口不能解散群（第 18 章），群主可以在手机上解散 |

⚠ 这张表按企业微信内部群的一般情况整理，官方接口文档没有列出群主的权限；程序建的群里群主的按钮是否和手动拉的群完全一样，未实机验证。

**为什么程序建的群也要有群主**：

| 理由 | 说明 |
|---|---|
| 程序不是群主 | 「群通知助手」能用接口改群，但它不是群主，在手机上做不了任何管理 |
| 手机上要有人管 | 有人发了不合适的内容、要临时拉一个人、要解散群，都要一个真人群主来处理 |
| 群主是责任人 | 大家知道「这个群有事找谁」。所以群主一般应是项目负责人，不是随便一个成员 |

**用在什么场景**：

| 场景 | 本章哪一步 |
|---|---|
| 项目负责人换人，原负责人还在项目里 | 第 1 步：只传 `owner` |
| 原群主离职或离开项目 | 第 2 步：同一次调用传 `del_user_list` 和 `owner` |
| 新负责人还不在群里 | 练习 1：先加人，再换群主 |

**什么时候不该用**：

| 情况 | 更合适的做法 |
|---|---|
| 群主想自己转让 | 在手机上「转让群主」就行，程序下次 get 时会看到新群主（⚠ 未实机验证） |
| 只是想让某人也有管理权限 | 群主只有一个；设群管理员没有接口（⚠ 官方接口文档里没有，未核实），在手机上由群主设置 |
| 群是别的应用建的或手机上拉的 | 接口管不了（86008） |

## 16.2 接口原始格式和规则

请求体（第 1 步，只换群主）：

```json
{
  "chatid": "proj2026",
  "owner": "wangwu"
}
```

请求体（第 2 步，原群主离开、同时指定新群主）：

```json
{
  "chatid": "proj2026",
  "owner": "wangwu",
  "del_user_list": ["zhangsan"]
}
```

官方文档 [修改群聊会话](https://developer.work.weixin.qq.com/document/path/98913) 对 `owner` 的说明（内容已转述）：

| 规则 | 内容 |
|---|---|
| 不改就不传 | 不需要更新群主时，忽略这个参数 |
| 移出群主时必填 | `del_user_list` 里包含群主时，`owner` 必须填 |
| 课程群 | 课程群的群主必须有课程群创建权限（`chat_type` 为 1 的课程群，本书不涉及） |

文档没有写的一条，但从「群主是群里的成员」可以推出来：**新群主必须在（改完以后的）成员名单里**。模拟接口按这条实现，新群主不在群里返回 86005（群主不合法）；⚠ 真实服务器返回哪个错误码未实测。

返回同样只有 `{"errcode":0,"errmsg":"ok"}`。参数表见第 13 章 13.2 节。

## 16.3 原理

### 只换群主：成员不变

![更换群主：群主标记换人，成员不变](images/ch16-01-换群主前后.png)

`owner` 只改「谁是群主」。原群主张三不会被移出，他变成普通成员。和第 15 章一样，这也是「只传要改的字段」。

### 移出群主：一次调用里交接

为什么不能先移出张三、再把王五设成群主？因为一个群不能有一刻没有群主。第一次调用「移出张三」时，服务器会问：张三走了，群主是谁？请求体里没有答案，就拒绝执行。所以两件事必须在**同一次调用**里说清楚。

![del_user_list 里有群主时，服务器怎样判断](images/ch16-02-移出群主时的判断.png)

反过来的顺序「先把王五设成群主、再移出张三」可以分两次调用完成，每一步都合法。但一次调用更好：只占一次修改额度，也不会出现「群主换了、人没移出」的中间状态。

## 16.4 第 1 步：把群主换成 wangwu

### 建项目

在 `D:\wecom-chat` 下建控制台项目 `Ch16Demo`（VS 2026 的操作见第 4 章 4.2 节），或者用命令行：

```
PS D:\wecom-chat> dotnet new console -n Ch16Demo
PS D:\wecom-chat> cd Ch16Demo
```

### 代码

`Program.cs` 整个替换成：

```csharp
// Ch16Demo\Program.cs（第 1 步：把 proj2026 的群主换成 wangwu）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string chatId = "proj2026";
string newOwner = "wangwu";             // 新群主，必须已经在群里

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 换之前查一次
var before = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)before!["errcode"]! != 0) { Console.WriteLine(before.ToJsonString()); return; }
var b = before["chat_info"]!;
Console.WriteLine($"换之前：群主={b["owner"]}  成员={b["userlist"]!.ToJsonString()}");

// ③ 只传 owner。原群主 zhangsan 不会被移出，只是不再是群主
var resp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", new
{
    chatid = chatId,
    owner = newOwner,
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }

// ④ 换之后再查一次
var after = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)after!["errcode"]! != 0) { Console.WriteLine(after.ToJsonString()); return; }
var a = after["chat_info"]!;
Console.WriteLine($"换之后：群主={a["owner"]}  成员={a["userlist"]!.ToJsonString()}");
```

### 运行

```
PS D:\wecom-chat\Ch16Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
换之前：群主=zhangsan  成员=["zhangsan","lisi","wangwu"]
换之后：群主=wangwu  成员=["zhangsan","lisi","wangwu"]
```

**看到什么算对**：「群主=」从 zhangsan 变成 wangwu，成员名单前后一模一样。⚠ 真实企业的成功输出未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `new { chatid = chatId, owner = newOwner }` | 只传 `owner`。请求体里没有 `add_user_list`、`del_user_list`，成员不变 |
| `b["owner"]` | get 返回的 `chat_info.owner` 是群主账号（第 11 章） |
| 前后两次 get | 换群主之前看清楚现在是谁，换完确认 |

## 16.5 第 2 步：移出原群主并指定新群主

场景：张三离职，群主交给王五，张三离开群。

`Program.cs` 整个替换成：

```csharp
// Ch16Demo\Program.cs（第 2 步：原群主离职，移出他并同时指定新群主）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string chatId = "proj2026";
string leaving = "zhangsan";            // 要离开的人（现在是群主）
string newOwner = "wangwu";             // 接任群主的人

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 先查：要离开的人是不是群主？新群主在不在群里、是不是也要离开？
var chat = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)chat!["errcode"]! != 0) { Console.WriteLine(chat.ToJsonString()); return; }
var info = chat["chat_info"]!;
string owner = (string)info["owner"]!;
var users = info["userlist"]!.AsArray().Select(u => (string)u!).ToList();
Console.WriteLine($"现在：群主={owner}  成员={string.Join(",", users)}");

// 他不是群主时不用换群主，按第 14 章直接移出就行；这里再传 owner 反而会把群主换掉
if (leaving != owner) { Console.WriteLine($"{leaving} 不是群主，按第 14 章直接移出即可"); return; }
if (!users.Contains(newOwner) || newOwner == leaving)
{
    Console.WriteLine($"{newOwner} 不能当新群主：不在群里，或者也要离开");
    return;
}

// ③ del_user_list 和 owner 写在同一次调用里（文档：del_user_list 包含群主时 owner 必填）
var resp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", new
{
    chatid = chatId,
    owner = newOwner,
    del_user_list = new[] { leaving },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }

// ④ 再查一次
var after = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)after!["errcode"]! != 0) { Console.WriteLine(after.ToJsonString()); return; }
var a = after["chat_info"]!;
Console.WriteLine($"之后：群主={a["owner"]}  成员={a["userlist"]!.ToJsonString()}");
```

### 运行结果（模拟接口实测）

```
现在：群主=zhangsan  成员=zhangsan,lisi,wangwu
之后：群主=wangwu  成员=["lisi","wangwu"]
```

**看到什么算对**：「之后」一行群主是 wangwu，成员里没有 zhangsan，只剩 2 人。一次调用，张三离开、王五接任。⚠ 真实企业的成功输出未实机验证。

连真实企业练习时注意：张三真的被移出了，群也只剩 2 人。练完用第 13 章的程序把他加回来，再用第 1 步把群主换回 zhangsan。

### 拆解

| 代码 | 作用 |
|---|---|
| `if (leaving != owner)` | 要离开的人不是群主，就不需要换群主，按第 14 章只传 `del_user_list`。这里如果照样传 `owner`，群主会被**换掉**，这不是你想要的 |
| `!users.Contains(newOwner)` | 新群主必须在群里。不在就先加人（练习 1），这里直接停下 |
| `newOwner == leaving` | 新群主不能是要离开的那个人。名单写错时最容易出现 |
| `owner = newOwner, del_user_list = new[] { leaving }` | 两个字段写在同一个匿名对象里，一次调用完成交接 |

这几个检查都在本地做，失败就不调接口，不占修改额度，也不靠错误码猜原因。把 `leaving` 改成 `"lisi"` 运行（模拟接口实测）：

```
现在：群主=zhangsan  成员=zhangsan,lisi,wangwu
lisi 不是群主，按第 14 章直接移出即可
```

把 `newOwner` 改成 `"zhangsan"` 运行（模拟接口实测）：

```
现在：群主=zhangsan  成员=zhangsan,lisi,wangwu
zhangsan 不能当新群主：不在群里，或者也要离开
```

## 16.6 改坏一处试试

### 改坏 1：新群主不在群里

在第 1 步的程序里，把 `string newOwner = "wangwu";` 改成 `"zhaoliu"`（赵六不在 `proj2026` 里）。

运行结果（模拟接口实测）：

```
换之前：群主=zhangsan  成员=["zhangsan","lisi","wangwu"]
{"errcode":86005,"errmsg":"invalid chat owner, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=86005"}
```

86005 是「群主不合法」。模拟接口按官方错误码表返回，真实服务器 ⚠ 未实测，也可能返回 86207（群主不在群成员列表）。账号拼错（如 `wangwuu`）在模拟接口上也是 86005。

如果在同一个请求体里同时写 `add_user_list = new[] { newOwner }`，模拟接口会先加人、再换群主，一次成功：

```
换之前：群主=zhangsan  成员=["zhangsan","lisi","wangwu"]
换之后：群主=zhaoliu  成员=["zhangsan","lisi","wangwu","zhaoliu"]
```

⚠ 真实服务器在一次调用里是否也按「先加人、后换群主」的顺序处理，文档没写，未实测。所以练习 1 用两次调用，每一步都有文档依据。

### 改坏 2：移出群主但不传 owner

在第 2 步的程序里，删掉请求体中 `owner = newOwner,` 这一行。

运行结果（模拟接口实测）：

```
现在：群主=zhangsan  成员=zhangsan,lisi,wangwu
{"errcode":86005,"errmsg":"invalid chat owner, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=86005"}
```

和第 14 章改坏 1 是同一个错误。文档写明这种情况 `owner` 必填；模拟接口返回 86005，⚠ 真实服务器可能返回 86005 或 86203（需要群主），未实测。

### 真实服务器（✅ 真实服务器）

用 curl 带假 access_token，`D:\wecom-chat\body.json` 的内容换成 16.2 节第 2 步的请求体（建文件的方法见第 1 章 1.6 节）：

```
PS D:\wecom-chat> curl.exe -s -X POST -H "Content-Type: application/json" -d "@body.json" "https://qyapi.weixin.qq.com/cgi-bin/appchat/update?access_token=abc123"
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797455493414943590381124], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
```

去掉 `?access_token=abc123` 返回 41001（`access_token missing`）。用示例企业 ID 运行第 1 步的程序连真实服务器，在取 token 时返回：

```
{"errcode":40013,"errmsg":"invalid corpid, hint: [1797455492560332455929469], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

## 16.7 出错了怎么办

| errcode | 含义（官方全局错误码） | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40013 / 40014 / 41001 | 企业 ID 不对 / token 不对 / 缺 token | 见第 13 章 | 见第 13 章 | ✅ 真实服务器 |
| 86005 | 群主不合法 | 新群主不在群里；账号拼错；移出群主没传 `owner` | 先 get 检查；新群主不在群里先加人；移出群主时同时传 `owner` | 模拟接口；⚠ 真实服务器未实测 |
| 86207 | 群主不在群成员列表 | 新群主不在群里（真实服务器可能用这个码） | 同上 | ⚠ 未实测 |
| 86203 | 需要群主 | 移出群主没传 `owner`（真实服务器可能用这个码） | 传 `owner` | ⚠ 未实测 |
| 86226 | 指定的课程群群主没有课程群创建权限 | 只出现在课程群 | 本书不涉及 | ⚠ 未实测 |
| 86003 / 86008 | chatid 不存在 / 不是本应用建的群 | 见第 13 章 | 见第 13 章 | 模拟接口；⚠ 真实服务器未实测 |
| 0，但群主变成了别人 | | 只想移出一个普通成员，却顺手传了 `owner` | 要离开的人不是群主时不传 `owner`（第 2 步的检查） | 模拟接口 |

86xxx 错误码只能用模拟接口演示：模拟接口按官方错误码表返回，真实服务器 ⚠ 未实测。

---

## 🧱 类比

换群主像公司里的**岗位交接**：

| 企业微信 | 岗位交接 |
|---|---|
| 一个群只有一个群主 | 一个部门只有一个负责人 |
| 只传 `owner`：原群主变成普通成员 | 负责人换了，原负责人还在部门里当普通员工 |
| 移出群主必须同时指定新群主 | 负责人离职前必须先指定接任的人，人事系统不允许「部门负责人」一栏空着 |
| 新群主必须已经在群里 | 接任的人必须是本部门的人；外部门的要先调进来（练习 1） |

用 SQL 对照：`Chat.OwnerId` 有一个外键指向 `ChatMember`，还有 `NOT NULL` 约束。删掉 `ChatMember` 里群主那一行之前，必须先把 `OwnerId` 改成另一个成员，否则外键约束报错。两条语句一般放进同一个事务（transaction，`BEGIN TRAN … COMMIT`，几条语句要么全部生效、要么全部撤回），不会停在「群主换了、人没删」的中间状态。企业微信接口没有事务，「一次调用里同时写 `owner` 和 `del_user_list`」起的就是这个作用。

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 移出群主，报 86005 | `del_user_list` 里有群主，没传 `owner` | 同一次调用里传新群主（第 2 步） |
| 换群主报 86005 | 新群主不在群里，或账号拼错 | 先 get 确认新群主在 `userlist` 里；不在就先加（练习 1） |
| 只想移出李四，结果群主也换了 | 把第 2 步的请求体照抄过来，`owner` 也带上了 | 要离开的人不是群主时，不传 `owner` |
| 群主离职后在通讯录里被删了，群主变成谁不清楚 | 删通讯录后群会怎样，文档没写（第 14 章 14.5 节） | 先换群主、再删账号 |
| 群主在手机上转让了群主，数据库里的 `OwnerId` 还是旧的 | 手机上的改动不会通知程序 | 用第 12 章的程序定期 get，以企业微信为准更新 `OwnerId` |

## 🎯 动手练习

### 练习 1：新群主不在群里时先加人再换群主

要把 `proj2026` 的群主换成赵六，可赵六现在不在群里。程序先查，不在就用 `add_user_list` 加进来，再换群主。

**验收标准**：

- 输出 `第 1 次 update：已把 zhaoliu 加进群` 和 `第 2 次 update：群主已换成 zhaoliu`；
- 最后输出 `现在：群主=zhaoliu`，成员里有 zhaoliu，原来的三个人都还在；
- 加人失败时程序停下，不去换群主。

### 练习 2：换群主后在群里发一条通知

把群主换成王五后，在群里发一条文本消息：「本群群主已变更为王五，群管理事宜请联系王五。」

**验收标准**：

- 输出 `群主已换成 wangwu` 和 `通知已发到群里`；
- 换群主成功、发消息失败时，输出能让人看出「群主已经换好了，只是通知没发出去」。

提示：发消息用 `appchat/send`，请求体是 `{ chatid, msgtype = "text", text = new { content = "…" } }`，第 19 章细讲。

卡住了看文末参考答案。

## 📌 一句话总结

`owner` 换群主；移出群主时，`owner` 和 `del_user_list` 必须同一次传。

## 下一章

第 13–16 章把 `appchat/update` 的四个字段都用过了。[第 17 章](ch17-sync-members.md)把它们组合起来：按数据库里的项目成员名单，算出要加的人和要移出的人，一次同步群成员，群主被移出时自动指定新群主。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：先 get 看赵六在不在 `userlist` 里；不在就先调一次 update 加人，成功后再调一次 update 换群主。两次调用，每一步都有文档依据。

```csharp
// Ch16Demo\Program.cs（练习 1：新群主不在群里时，先加人再换群主）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string chatId = "proj2026";
string newOwner = "zhaoliu";            // 赵六现在不在 proj2026 里

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 查新群主在不在群里
var chat = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)chat!["errcode"]! != 0) { Console.WriteLine(chat.ToJsonString()); return; }
var users = chat["chat_info"]!["userlist"]!.AsArray().Select(u => (string)u!).ToList();

// ③ 不在就先加进来（第 13 章）。加失败就停下，不去换群主
if (!users.Contains(newOwner))
{
    var addResp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", new
    {
        chatid = chatId,
        add_user_list = new[] { newOwner },
    }, json);
    var addResult = await addResp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)addResult!["errcode"]! != 0) { Console.WriteLine(addResult.ToJsonString()); return; }
    Console.WriteLine($"第 1 次 update：已把 {newOwner} 加进群");
}

// ④ 再换群主
var resp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", new
{
    chatid = chatId,
    owner = newOwner,
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine($"第 2 次 update：群主已换成 {newOwner}");

var after = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
var a = after!["chat_info"]!;
Console.WriteLine($"现在：群主={a["owner"]}  成员={a["userlist"]!.ToJsonString()}");
```

模拟接口实测输出：

```
第 1 次 update：已把 zhaoliu 加进群
第 2 次 update：群主已换成 zhaoliu
现在：群主=zhaoliu  成员=["zhangsan","lisi","wangwu","zhaoliu"]
```

16.6 改坏 1 演示过，在模拟接口上把 `add_user_list` 和 `owner` 写在同一次调用里也能成功，只占一次修改额度。真实服务器确认支持以后（⚠ 未实测），可以改成一次调用。

### 练习 2 参考答案

思路：换群主和发消息是两次独立的调用。第二次失败时，第一次已经生效了，提示里要把这一点说清楚，免得有人以为「全失败了」又去换一次群主。

```csharp
// Ch16Demo\Program.cs（练习 2：换群主后在群里发一条通知）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string chatId = "proj2026";
string newOwner = "wangwu";
string newOwnerName = "王五";            // 接口只给账号不给姓名（第 11 章），这里直接写

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 换群主
var resp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", new
{
    chatid = chatId,
    owner = newOwner,
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine($"群主已换成 {newOwner}");

// ③ 发一条文本消息告诉大家（appchat/send 第 19 章细讲，这里只用最简单的文本）
var sendResp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = chatId,
    msgtype = "text",
    text = new { content = $"本群群主已变更为{newOwnerName}，群管理事宜请联系{newOwnerName}。" },
}, json);
var sendResult = await sendResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)sendResult!["errcode"]! != 0)
{
    // 群主已经换好了，只是通知没发出去：说清楚是哪一步失败，免得有人重复换群主
    Console.WriteLine($"群主已换好，但通知没发出去：{sendResult.ToJsonString()}");
    return;
}
Console.WriteLine("通知已发到群里");
```

模拟接口实测输出：

```
群主已换成 wangwu
通知已发到群里
```

`SHOWMOCK=1` 看模拟接口收到的两个请求：

```
POST /cgi-bin/appchat/update?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"chatid":"proj2026","owner":"wangwu"}
POST /cgi-bin/appchat/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"chatid":"proj2026","msgtype":"text","text":{"content":"本群群主已变更为王五，群管理事宜请联系王五。"}}
```

消息内容是原样的中文（程序用了 json 设置，第 5 章 5.4 节）。⚠ 群里实际显示效果未实机验证。

把 `msgtype = "text"` 故意写成 `"txt"`，看发送失败时的输出（模拟接口实测，errmsg 后半截略）：

```
群主已换成 wangwu
群主已换好，但通知没发出去：{"errcode":40008,"errmsg":"invalid message type, hint: [mock], ...}
```
