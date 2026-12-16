# 第 14 章 把人移出群

## 这一章解决什么问题

员工调岗、离开项目、离职，都要把他从群里移出去。人还留在项目群里，就还能看到项目的消息，这在价格、客户资料这类内容上是真实的泄密风险。这一章用 `appchat/update` 的 `del_user_list` 把人移出群；因为移出不容易撤回，程序在执行前先把要移出的人列出来，让操作员确认一次。最后讲离职员工的处理顺序，以及哪些情况官方文档没有写清楚。

## 开始之前

- 前面几章你已经会了：
  - 第 11 章：用 `appchat/get` 查群名和成员；
  - 第 13 章：用 `appchat/update` 的 `add_user_list` 加人。本章用的是**同一个接口**，参数表、返回、限制都在第 13 章 13.2 节，这里不再重复。
- 本章的程序操作模拟接口里已有的群 `proj2026`（张三、李四、王五，群主张三），不连数据库。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：50 分钟。

本章的新概念只有一个：**`del_user_list`**。

---

## 14.1 场景：什么时候把人移出群

**白话定义**：`del_user_list`（要移出群的成员账号列表）是 `appchat/update` 请求体里的一个数组字段。数组里的人会被移出群，其他成员、群名、群主都不变。

**用在什么场景**：

| 场景 | 为什么用程序移出 |
|---|---|
| 员工调岗，不再负责这个项目 | 项目系统里改了成员，程序跟着把他移出项目群，不用等群主想起来 |
| 员工离职 | 离职流程里统一处理他所在的全部群（14.5 节） |
| 部门通知群按部门名单维护 | 人调去别的部门，就从原部门通知群里移出 |

**什么时候不该用**：

| 情况 | 更合适的做法 |
|---|---|
| 要让群成员和某个名单完全一致 | 第 17 章：算差集，一次 update 同时带 add 和 del |
| 要移出的是群主 | 本章的写法会报错，要同时指定新群主（第 16 章） |
| 想把群里的人全部移走，让群「消失」 | 接口没有解散群；群不用了按第 18 章停用 |
| 只是不想让某人收到应用发的消息 | 移出群是唯一的办法。群聊会话没有「屏蔽某个成员」的接口 |

请求格式和第 13 章一样，只是字段换了：

```json
{
  "chatid": "proj2026",
  "del_user_list": ["lisi"]
}
```

返回同样只有 `{"errcode":0,"errmsg":"ok"}`。格式依据官方文档 [修改群聊会话](https://developer.work.weixin.qq.com/document/path/98913)（内容已转述）。

## 14.2 原理：只拿掉数组里的人

![把人移出群：proj2026 移出李四](images/ch14-01-移出前后对比.png)

`del_user_list` 和第 13 章的 `add_user_list` 是一对：

| | add_user_list | del_user_list |
|---|---|---|
| 作用 | 往名单里追加 | 从名单里拿掉 |
| 没写到的成员 | 不变 | 不变 |
| 群主在数组里 | 群主本来就在群里，不影响 | **必须同时传 `owner`**，否则报错（14.6 改坏 1） |
| 数组里的人本来就（不）在群里 | 已在群里：模拟接口忽略 | 不在群里：模拟接口忽略（14.6 改坏 2） |
| 能不能撤回 | 再移出即可 | 再加回来即可，但被移出期间他看不到群里的消息 ⚠（加回后能否看到期间的记录，未实机验证） |

两个字段可以写在同一个请求体里，一次调用同时加人和移出（练习 1）。

## 14.3 第 1 步：把 lisi 移出 proj2026

### 建项目

在 `D:\wecom-chat` 下建控制台项目 `Ch14Demo`（VS 2026 的操作见第 4 章 4.2 节），或者用命令行：

```
PS D:\wecom-chat> dotnet new console -n Ch14Demo
PS D:\wecom-chat> cd Ch14Demo
```

### 代码

`Program.cs` 整个替换成：

```csharp
// Ch14Demo\Program.cs（第 1 步：把 lisi 移出 proj2026）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string chatId = "proj2026";
string removeUser = "lisi";             // 要移出的人

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 移出前查一次（第 11 章）
var before = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)before!["errcode"]! != 0) { Console.WriteLine(before.ToJsonString()); return; }
Console.WriteLine($"移出前：{before["chat_info"]!["userlist"]!.ToJsonString()}");

// ③ 和第 13 章是同一个接口，只是字段换成 del_user_list
var resp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", new
{
    chatid = chatId,
    del_user_list = new[] { removeUser },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine($"update 返回：{result.ToJsonString()}");

// ④ 移出后再查一次
var after = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)after!["errcode"]! != 0) { Console.WriteLine(after.ToJsonString()); return; }
var afterUsers = after["chat_info"]!["userlist"]!.AsArray();
Console.WriteLine($"移出后：{afterUsers.ToJsonString()}");
bool stillIn = afterUsers.Any(u => (string)u! == removeUser);
Console.WriteLine(stillIn ? $"注意：{removeUser} 还在群里" : $"确认：{removeUser} 已不在群里");
```

### 运行

```
PS D:\wecom-chat\Ch14Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
移出前：["zhangsan","lisi","wangwu"]
update 返回：{"errcode":0,"errmsg":"ok"}
移出后：["zhangsan","wangwu"]
确认：lisi 已不在群里
```

**看到什么算对**：「移出后」的名单里没有 lisi，最后一行是「确认：lisi 已不在群里」。模拟接口每次启动都恢复成 3 人，可以反复运行；连真实企业时李四是真的被移出了，练完记得用第 13 章的程序把他加回来。

⚠ 真实企业的成功输出未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `del_user_list = new[] { removeUser }` | 和第 13 章一样必须是数组，只移出一个人也写成数组 |
| 第 ② 步的 get | 留下「移出前」的名单。万一移错了，你知道该把谁加回来 |
| `afterUsers.Any(u => (string)u! == removeUser)` | 在移出后的名单里找这个人，找到说明没移成 |

## 14.4 第 2 步：移出前确认

第 1 步一运行就执行。如果 `removeUser` 写错了一个字母、或者 chatid 指向了另一个群，被移出的就是别人。移出比加人风险大：被误移出的人马上看不到群，他自己也不知道发生了什么。

这一步让程序先把「对哪个群、移出谁」列出来，操作员在键盘上输入 `y` 才真正调用 update。

![移出之前先让人看一眼：第 2 步程序的流程](images/ch14-02-确认后再执行.png)

图里的名单多了一个 `sunqi（不在群里）`，那是 14.6 节改坏 2 的运行画面；本节程序的名单里只有 `lisi`。

`Program.cs` 整个替换成：

```csharp
// Ch14Demo\Program.cs（第 2 步：先列出要移出的人，键盘输入 y 才执行）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string chatId = "proj2026";
string[] removeUsers = { "lisi" };      // 要移出的人，可以写几个

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 先查群，确认群名和要移出的人都对得上
var chat = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)chat!["errcode"]! != 0) { Console.WriteLine(chat.ToJsonString()); return; }
var info = chat["chat_info"]!;
var current = info["userlist"]!.AsArray().Select(u => (string)u!).ToList();

Console.WriteLine($"群：{info["name"]}（{chatId}），现有 {current.Count} 人");
Console.WriteLine("将要移出：");
foreach (var u in removeUsers)
{
    // 不在群里的人也列出来，让操作员看到名单可能写错了
    Console.WriteLine(current.Contains(u) ? $"  {u}" : $"  {u}（不在群里）");
}

// ③ 移出是不容易撤回的操作：被移出的人马上看不到这个群。让人确认一次再执行
Console.Write("确认移出吗？输入 y 回车执行，直接回车取消：");
string? answer = Console.ReadLine();
if (answer?.Trim().ToLower() != "y") { Console.WriteLine("已取消，没有调用 update"); return; }

// ④ 执行
var resp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", new
{
    chatid = chatId,
    del_user_list = removeUsers,
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }

// ⑤ 再查一次，输出结果
var after = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)after!["errcode"]! != 0) { Console.WriteLine(after.ToJsonString()); return; }
var afterUsers = after["chat_info"]!["userlist"]!.AsArray();
Console.WriteLine($"已移出。现有 {afterUsers.Count} 人 {afterUsers.ToJsonString()}");
```

### 运行

```
PS D:\wecom-chat\Ch14Demo> dotnet run
```

程序列出名单后停在「确认移出吗？」这一行等你输入。要用键盘输入，所以在 VS 里也要用 `Ctrl+F5`（会打开一个控制台窗口），在窗口里输入。

### 运行结果（模拟接口实测）

输入 `y` 回车：

```
群：2026年超声项目群（proj2026），现有 3 人
将要移出：
  lisi
确认移出吗？输入 y 回车执行，直接回车取消：y
已移出。现有 2 人 ["zhangsan","wangwu"]
```

输入 `n` 回车：

```
群：2026年超声项目群（proj2026），现有 3 人
将要移出：
  lisi
确认移出吗？输入 y 回车执行，直接回车取消：n
已取消，没有调用 update
```

（沙箱里的输入是用管道喂给程序的，屏幕上不显示键入的 `y`、`n`，上面的 `y`、`n` 是为了好读补上的。你在 PowerShell 里运行时会看到自己输入的字母。）

### 拆解

| 代码 | 作用 |
|---|---|
| `info["name"]` | 列出群名，不只是 chatid。人看 `proj2026` 不一定反应得过来，看「2026年超声项目群」就知道对不对 |
| `current.Contains(u) ? ... : "（不在群里）"` | 名单里有不在群里的人，往往说明名单写错了，标出来让操作员注意 |
| `Console.ReadLine()` | 读一行键盘输入。返回类型是 `string?`：输入流结束时（比如被别的程序调用、没有键盘）返回 `null` |
| `answer?.Trim().ToLower() != "y"` | `null`、空行、`n`、其他任何内容都算取消，只有 `y` 或 `Y` 才执行。**默认是不执行**，按错键也不会出事 |
| 取消时 `return` | 不调用 update，也就不占用每小时 1000 次的修改额度 |

这种确认适合人坐在电脑前运行的程序。第 31 章用任务计划程序定时运行时没有人在键盘前。没有键盘输入时（实测：不给程序任何输入，输出「已取消，没有调用 update」），`ReadLine()` 立刻返回 `null`，程序按「取消」处理，什么都不做。⚠ 任务计划程序里的实际表现未实机验证：选「不管用户是否登录都要运行」时程序在后台运行，应该同上；选「只在用户登录时运行」时会弹出控制台窗口，程序可能一直停在那里等人输入。定时程序要换成别的保护办法（第 17 章练习 1 的预览模式）。

## 14.5 离职员工怎样处理

员工离职时，他可能在好几个程序建的群里，其中一些群他还是群主。一种很自然的想法是：「在通讯录里把他删了，群里自然就没他了。」这件事官方文档**没有写清楚**。

### 能查到的（来自官方文档）

| 事实 | 来源（内容已转述） |
|---|---|
| 删除成员接口 `user/delete` 的文档只说会同时删除绑定的腾讯企业邮账号，**没有提到群聊会话** | [删除成员](https://developer.work.weixin.qq.com/document/path/90198) |
| 「离职继承」里分配群主的接口 `externalcontact/groupchat/transfer` 只针对**客户群**（群主离职了的客户群才能继承），不能用于群聊会话 | [分配离职成员的客户群](https://developer.work.weixin.qq.com/document/path/92127) |
| 错误码 60111（UserID 不存在）的常见原因里，列出了「成员已退出企业」「成员被企业删除」两种。也就是说，接口需要传 userid 时，传一个已删除的账号，可能得到 60111 | [全局错误码](https://developer.work.weixin.qq.com/document/path/90313) 60111 |
| 错误码 86216（存在非法会话成员ID）的说明里有一条「删除会话成员时，指定的成员ID不存在于会话中」。它是否适用于 `appchat/update`，文档没写 | [全局错误码](https://developer.work.weixin.qq.com/document/path/90313) 86216 |
| `appchat/update` 的 `owner` 说明：`del_user_list` 包含群主时 `owner` 必填 | [修改群聊会话](https://developer.work.weixin.qq.com/document/path/98913) |

### 查不到的（⚠ 未核实，需要真实企业验证）

| 问题 | 状态 |
|---|---|
| 在通讯录删除成员后，他会不会自动离开程序建的群 | ⚠ 未核实 |
| 删除后 `appchat/get` 返回的 `userlist` 里还有没有他 | ⚠ 未核实 |
| 删除后再用 `del_user_list` 移出他，返回 0、60111、86007 还是 86216 | ⚠ 未核实 |
| 群主被删除后，群主会不会自动换人、换成谁 | ⚠ 未核实 |
| 只是「禁用」账号（不删除）时，群成员身份会不会变 | ⚠ 未核实 |

社区里能搜到的讨论基本都是关于客户群（外部群）的群主离职，不能套用到群聊会话上。

### 建议的做法：先处理群，再删通讯录

不管上面那些问题的答案是什么，下面这个顺序的每一步都用的是有文档、能确认结果的接口：

![员工离职：先处理群，再删通讯录](images/ch14-03-离职员工的处理顺序.png)

| 顺序 | 做什么 | 用到的章节 |
|---|---|---|
| 1 | 从 `dbo.WeComAppChat` 读出全部群，逐个 get，找出成员里有他的群 | 第 12 章 |
| 2 | 他是群主的群：同一次 update 里 `del_user_list` 写他、`owner` 写新群主 | 第 16 章 |
| 3 | 其他群：`del_user_list` 写他 | 本章 |
| 4 | 最后在通讯录里删除或禁用账号 | 管理后台，或通讯录同步接口（不在本书范围） |

如果已经先删了通讯录，就用第 12 章的程序把全部群查一遍：`userlist` 里还有他的群，按第 2、3 步处理，然后记下真实服务器的返回，补进你们自己的操作手册。

## 14.6 改坏一处试试

下面两处改在第 1 步的程序上。

### 改坏 1：移出群主

把 `string removeUser = "lisi";` 改成 `"zhangsan"`（张三是群主）。

运行结果（模拟接口实测）：

```
移出前：["zhangsan","lisi","wangwu"]
{"errcode":86005,"errmsg":"invalid chat owner, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=86005"}
```

86005 在官方全局错误码里是「群主不合法」。文档写明 `del_user_list` 包含群主时 `owner` 必填，所以只移出群主、不说新群主是谁，接口拒绝执行。模拟接口按官方错误码表返回，真实服务器 ⚠ 未实测，返回的错误码可能是 86005，也可能是 86203（需要群主）。怎样同时指定新群主，第 16 章讲。

### 改坏 2：移出不在群里的人

把 `removeUser` 改成 `"sunqi"`（孙七不在 `proj2026` 里）。

运行结果（模拟接口实测）：

```
移出前：["zhangsan","lisi","wangwu"]
update 返回：{"errcode":0,"errmsg":"ok"}
移出后：["zhangsan","lisi","wangwu"]
确认：sunqi 已不在群里
```

模拟接口不报错，成员也没变。最后一行「确认：sunqi 已不在群里」在字面上是对的，但他本来就不在，程序并没有做成什么事。⚠ 真实服务器对这种情况是忽略还是报 86216（见 14.5 节），未实测。

第 2 步的程序就是为这种情况准备的：在确认环节把不在群里的人标出来。把第 2 步的名单改成 `{ "lisi", "sunqi" }` 再运行（模拟接口实测，输入 y）：

```
群：2026年超声项目群（proj2026），现有 3 人
将要移出：
  lisi
  sunqi（不在群里）
确认移出吗？输入 y 回车执行，直接回车取消：y
已移出。现有 2 人 ["zhangsan","wangwu"]
```

操作员看到「（不在群里）」，就该停下来想想：是名单写错了，还是群选错了。

### 真实服务器（✅ 真实服务器）

用 curl 带假 access_token 调 `appchat/update`，和第 13 章 13.6 节一样返回 40014（`invalid access_token`）；不带 access_token 返回 41001。用示例企业 ID 运行第 1 步的程序连真实服务器，在取 token 时返回 40013：

```
{"errcode":40013,"errmsg":"invalid corpid, hint: [1797455015192271990585842], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

## 14.7 出错了怎么办

| errcode | 含义（官方全局错误码） | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40013 / 40014 / 41001 | 企业 ID 不对 / token 不对 / 缺 token | 见第 13 章 | 见第 13 章 | ✅ 真实服务器 |
| 86005 | 群主不合法 | 移出的人里有群主，没传 `owner` | 同时传新群主（第 16 章） | 模拟接口；⚠ 真实服务器未实测 |
| 86007 | 不合法的群成员 | `del_user_list` 里有不存在的账号 | 核对账号 | 模拟接口；⚠ 真实服务器未实测 |
| 86216 | 存在非法会话成员ID | 文档说明里有「删除时成员不在会话中」一条；是否适用于本接口未核实 | 先 get，只移出在群里的人 | ⚠ 未实测 |
| 86003 / 86008 | chatid 不存在 / 不是本应用建的群 | 见第 13 章 | 见第 13 章 | 模拟接口；⚠ 真实服务器未实测 |
| 0，人还在群里 | | 字段名写错（如 `delUserList`），接口当成没传 | 对照文档检查字段名；移出后用 get 确认 | 模拟接口（同第 13 章改坏 3） |
| 0，但移出后只剩 1 人 | | 文档没写改群的人数下限，模拟接口不拦 | 程序自己检查（练习 2） | 模拟接口 |

86xxx 错误码只能用模拟接口演示：模拟接口按官方错误码表返回，真实服务器 ⚠ 未实测。

---

## 🧱 类比

`del_user_list` 像对成员关联表执行 `DELETE`，第 2 步的确认像在 SSMS 里先跑 `SELECT`：

| 企业微信 | SQL Server |
|---|---|
| `{"chatid":"proj2026","del_user_list":["lisi"]}` | `DELETE FROM ChatMember WHERE ChatId = 'proj2026' AND UserId = 'lisi'` |
| 移出不在群里的人：模拟接口返回 0 | `DELETE` 影响 0 行，也不报错 |
| 移出群主必须同时指定新群主 | 像有一个外键 `ChatOwner → ChatMember`：被引用的行不能直接删，要先改引用 |
| 第 2 步先列出名单、输入 y 才执行 | 先 `SELECT * FROM ChatMember WHERE ...` 看一眼，确认 WHERE 没写错，再换成 `DELETE` |
| 先处理群、再删通讯录 | 先删子表的行，再删主表的行，不依赖「级联删除」到底开没开 |

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 移出一个人，报 86005 | 他是群主，没传 `owner` | 同一次调用里传新群主（第 16 章） |
| 删了离职员工的账号，过几天发现他是好几个群的群主，群主变成了谁不清楚 | 删通讯录后群会怎样，文档没写（14.5 节） | 先处理群（换群主、移出），再删账号 |
| 移错了人 | 账号或 chatid 写错，程序直接执行 | 执行前列出群名和名单，人工确认（第 2 步）；保留「移出前」的名单，错了照着加回 |
| 程序被定时任务调用时什么也不做 | 没有键盘，`ReadLine()` 返回 `null`，按取消处理 | 定时程序不用键盘确认，改用预览模式和日志（第 17 章） |
| 把群移到只剩 1 个人 | 改群时接口不检查下限（模拟接口；真实服务器 ⚠ 未实测） | 移出前在本地算剩余人数（练习 2） |

## 🎯 动手练习

### 练习 1：同一次调用里一个加、一个移出

李四调走、赵六调来。只调用一次 `appchat/update`，同时把赵六加进 `proj2026`、把李四移出。

**验收标准**：

- 程序里只有一次 `appchat/update`；
- 输出 `调整前：["zhangsan","lisi","wangwu"]` 和 `调整后：` 后面的名单里有 zhaoliu、没有 lisi，共 3 人。

### 练习 2：移出后人数少于 2 人时会怎样

要从 `proj2026` 移出李四和王五，移出后只剩张三一个人。先想一想：接口会不会拒绝？然后写程序：调用前先在本地算出移出后还剩几人，少于 2 人就不执行。

**验收标准**：

- 输出 `现有 3 人，移出后剩 1 人 zhangsan` 和「不执行」的提示，程序**没有调用** update；
- 能说出：去掉本地检查后，模拟接口返回什么，为什么程序还是应该自己检查。

卡住了看文末参考答案。

## 📌 一句话总结

`del_user_list` 移出群成员；先列出名单确认，群主要同时指定新群主。

## 下一章

[第 15 章](ch15-rename-chat.md)用 `name` 字段修改群名，看清楚「只传要改的字段」是什么意思。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：`add_user_list` 和 `del_user_list` 是同一个请求体里的两个字段，写在一个匿名对象里就行。一次调用只占一次「每小时 1000 次」的额度。

```csharp
// Ch14Demo\Program.cs（练习 1：同一次调用里一个加、一个移出）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string chatId = "proj2026";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

var before = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)before!["errcode"]! != 0) { Console.WriteLine(before.ToJsonString()); return; }
Console.WriteLine($"调整前：{before["chat_info"]!["userlist"]!.ToJsonString()}");

// ② 李四调走、赵六调来：add_user_list 和 del_user_list 写在同一个请求体里，只算一次修改
var resp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", new
{
    chatid = chatId,
    add_user_list = new[] { "zhaoliu" },
    del_user_list = new[] { "lisi" },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }

var after = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)after!["errcode"]! != 0) { Console.WriteLine(after.ToJsonString()); return; }
Console.WriteLine($"调整后：{after["chat_info"]!["userlist"]!.ToJsonString()}");
```

模拟接口实测输出：

```
调整前：["zhangsan","lisi","wangwu"]
调整后：["zhangsan","wangwu","zhaoliu"]
```

同一个人同时出现在 add 和 del 里会怎样，文档没写，⚠ 未核实。程序里不要这样写。

### 练习 2 参考答案

思路：先 get 拿到现有成员，用 LINQ 的 `Except` 算出移出后剩下的人：`current.Except(removeUsers)` 返回在 `current` 里、不在 `removeUsers` 里的账号，和 SQL 的 `EXCEPT` 一样（第 17 章细讲），不到 2 人就不调接口。

```csharp
// Ch14Demo\Program.cs（练习 2：移出后少于 2 人时不执行）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string chatId = "proj2026";
string[] removeUsers = { "lisi", "wangwu" };   // 移出后只剩张三 1 个人

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 查现有成员，在本地先算出移出后还剩谁
var chat = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)chat!["errcode"]! != 0) { Console.WriteLine(chat.ToJsonString()); return; }
var current = chat["chat_info"]!["userlist"]!.AsArray().Select(u => (string)u!).ToList();
var remain = current.Except(removeUsers).ToList();
Console.WriteLine($"现有 {current.Count} 人，移出后剩 {remain.Count} 人 {string.Join(",", remain)}");

// ③ 建群时至少要 2 人（第 7 章）。改群时文档没写下限，所以由程序自己守住
if (remain.Count < 2) { Console.WriteLine("移出后不到 2 人，不执行。群不用了请按第 18 章停用"); return; }

var resp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", new
{
    chatid = chatId,
    del_user_list = removeUsers,
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
```

模拟接口实测输出：

```
现有 3 人，移出后剩 1 人 zhangsan
移出后不到 2 人，不执行。群不用了请按第 18 章停用
```

把 `if (remain.Count < 2) ...` 这一行删掉再运行（模拟接口实测）：

```
现有 3 人，移出后剩 1 人 zhangsan
{"errcode":0,"errmsg":"ok"}
```

模拟接口接受了，群里只剩张三一个人。官方文档只在建群接口写了「至少 2 人」，改群接口只写了「不超过 2000 人」，没有写下限；真实服务器会不会拒绝，⚠ 未实测（可能返回 86006「群成员数过多或过少」）。不管真实服务器怎样，一个人的群已经没有「群」的意义，往里发消息也只有群主一个人看到。所以程序自己守住这条线，群不用了按第 18 章停用。
