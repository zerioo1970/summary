# 第 13 章 往群里加人

## 这一章解决什么问题

项目群建好以后，人员总会变：项目来了新同事，要把他拉进群。手机上可以由群主手动拉，但项目一多、变动一频繁，就会有人被漏掉。这一章用 `appchat/update` 接口的 `add_user_list` 字段，由程序把人加进一个已有的群，然后用第 11 章的 `appchat/get` 确认加进去了。

## 开始之前

- 前面几章你已经会了：
  - 第 4–6 章：取 access_token、用 `PostAsJsonAsync` 发匿名对象、检查 `errcode`；
  - 第 7、8 章：建群，知道 chatid、群主（owner）、成员列表（userlist）是什么；
  - 第 11 章：用 `appchat/get` 查一个群的群名、群主、成员；
  - 第 12 章：从数据库读出全部 chatid、逐个查询。本章换个方向：**不是读群，而是改群**。
- 本章的程序直接操作模拟接口里已有的群 `proj2026`（2026年超声项目群：张三、李四、王五，群主张三），不连数据库。连你自己的企业时，把 chatid 换成你在第 7–9 章建的、存在 `dbo.WeComAppChat` 里的那个。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：45 分钟。

本章的新概念有两个：**`appchat/update`**、**`add_user_list`**。

---

## 13.1 场景：什么时候往群里加人

**白话定义**：`appchat/update`（修改群聊会话）是改一个已有群的接口。它一个接口管四件事：加人、移出人、改群名、换群主。这一章只用其中的「加人」，字段名是 `add_user_list`（要加进群的成员账号列表）。

**用在什么场景**：

| 场景 | 为什么用程序加 |
|---|---|
| 项目来了新同事 | 项目系统里登记了新成员，程序直接把他加进项目群，不用等群主想起来 |
| 新员工入职分到某个部门 | 人事系统建好账号后，顺手把他加进部门通知群 |
| 某人被误移出群 | 程序按账号加回去，比在手机上一个个找人快 |

**什么时候不该用**：

| 情况 | 更合适的做法 |
|---|---|
| 要一次把群成员重新排成和某个名单完全一样（有人要加、有人要移出） | 第 17 章：两个名单求差集，一次 update 同时带 add 和 del |
| 群是手机上手动拉的，或者是别的应用建的 | 接口管不了，返回 86008。只能在手机上拉人 |
| 要加的是外部客户（微信用户） | 群聊会话只能有本企业员工（第 1 章 1.4 节） |
| 只是想通知这个人一件事，不需要他进群讨论 | 用应用消息直接发给他，不用拉进群 |

## 13.2 接口原始格式

### 请求

```
POST https://qyapi.weixin.qq.com/cgi-bin/appchat/update?access_token=ACCESS_TOKEN
```

请求体（JSON），本章只写 `chatid` 和 `add_user_list`：

```json
{
  "chatid": "proj2026",
  "add_user_list": ["zhaoliu"]
}
```

`appchat/update` 的全部参数：

| 参数 | 位置 | 必填 | 说明 | 本书章节 |
|---|---|---|---|---|
| access_token | 网址 | 是 | 调用凭证（第 4 章） | |
| chatid | 请求体 | 是 | 要改哪个群 | |
| add_user_list | 请求体 | 否 | 要加进群的成员账号列表（数组） | 本章 |
| del_user_list | 请求体 | 否 | 要移出群的成员账号列表（数组） | 第 14 章 |
| name | 请求体 | 否 | 新群名。不改就不要传。最多 50 个 utf8 字符，超过截断 | 第 15 章 |
| owner | 请求体 | 否 | 新群主的账号。不改就不要传。`del_user_list` 里有群主时必填 | 第 16 章 |

![一个 appchat/update，四种改法](images/ch13-02-update的四个字段.png)

官方文档对 `name` 和 `owner` 写的是「若不需更新，请忽略此参数」，也就是**不传的字段不变**。四个可选字段可以只写一个，也可以在同一次调用里写几个（第 14 章练习 1、第 17 章会这样用）。

### 返回

```json
{
  "errcode": 0,
  "errmsg": "ok"
}
```

| 字段 | 说明 |
|---|---|
| errcode | 0 表示成功（第 6 章） |
| errmsg | 错误说明，成功时是 `ok` |

返回里**没有**改完后的群信息。想知道群里现在有谁，要再调一次 `appchat/get`（13.4 节）。

### 权限和限制

官方文档 [修改群聊会话](https://developer.work.weixin.qq.com/document/path/98913) 写明（内容已转述）：

| 限制 | 内容 | 影响 |
|---|---|---|
| 谁能调用 | 只有企业自建应用，应用的可见范围必须是根部门 | 第 2 章已经设好 |
| 能改哪个群 | chatid 代表的群必须是**这个应用建的** | 别的应用建的群返回 86008 |
| 群人数 | 群成员不能超过 2000 人 | 加人后超过 2000 人会报错（86006，⚠ 未实测） |
| 修改次数 | 每个企业每小时最多改 1000 次 | **所有群加起来**算，加人、改名、换群主都算一次。一次调用加 10 个人只算一次，所以能合并的就合并成一次调用 |

## 13.3 原理：update 只动你写到的那一项

`add_user_list` 是「**往现有名单里追加**」，不是「把成员名单换成这几个人」。原来的张三、李四、王五都还在，只多了赵六。群名、群主没写在请求体里，也不变。

![往群里加人：proj2026 加入赵六](images/ch13-01-加人前后对比.png)

程序一侧的完整流程：

```mermaid
graph TB
    A["① gettoken<br/>取 access_token"] --> B["② appchat/get<br/>看加人前有谁"]
    B --> C["③ appchat/update<br/>add_user_list 写要加的人"]
    C --> D{"errcode 是 0 吗"}
    D -- 不是 --> E["输出 errmsg，结束"]
    D -- 是 --> F["④ appchat/get<br/>确认新成员在名单里"]
```

第 ② 步和第 ④ 步不是必须的，只调第 ③ 步就能加人（13.4 第 1 步就是这样）。加上它们，你能亲眼看到「改之前、改之后」，出问题时也好查。

成员手机上的变化：

![加人以后，成员在手机上看到什么](images/ch13-03-手机上看到的变化.png)

⚠ 被加进来的人会不会收到通知、群里显示什么提示、能不能看到加入之前的聊天记录，官方接口文档没写，需要真实企业验证，未实机验证。

## 13.4 第 1 步：把 zhaoliu 加进 proj2026

### 建项目

和前几章一样，在 `D:\wecom-chat` 下建一个控制台项目 `Ch13Demo`（VS 2026 的操作见第 4 章 4.2 节），或者用命令行：

```
PS D:\wecom-chat> dotnet new console -n Ch13Demo
PS D:\wecom-chat> cd Ch13Demo
```

⚠ VS 2026 的界面操作未实机验证。

### 代码

把 `Program.cs` 整个替换成下面的代码，再把前两行的企业 ID 和 Secret 换成你自己的：

```csharp
// Ch13Demo\Program.cs（第 1 步：把 zhaoliu 加进 proj2026）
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

// ② 调 appchat/update：chatid 指定改哪个群，add_user_list 写要加的人。
//    name、owner、del_user_list 都不写，企业微信就不动它们
var resp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", new
{
    chatid = "proj2026",
    add_user_list = new[] { "zhaoliu" },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 返回里只有 errcode 和 errmsg，先原样打印出来看看
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;
Console.WriteLine("已把 zhaoliu 加进 proj2026");
```

### 运行

在 VS 里按 `Ctrl+F5`，或者在项目文件夹里执行：

```
PS D:\wecom-chat\Ch13Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
{"errcode":0,"errmsg":"ok"}
已把 zhaoliu 加进 proj2026
```

**看到什么算对**：第一行 `errcode` 是 `0`，第二行是「已把 zhaoliu 加进 proj2026」。连真实企业时，打开手机上的「2026年超声项目群」，成员里多了赵六（13.3 节的图）。

⚠ 真实企业的成功输出未实机验证。格式按官方文档的返回示例，应该相同。

### 拆解

| 代码 | 作用 |
|---|---|
| `new { chatid = "proj2026", add_user_list = new[] { "zhaoliu" } }` | 匿名对象变成请求体。`add_user_list` 必须是数组，哪怕只加一个人，也写成 `new[] { "zhaoliu" }`，不能写成字符串 `"zhaoliu"` |
| 属性名 `add_user_list` | 带下划线、全小写，和文档里的字段名一字不差。C# 一般不这样给属性起名，但这里属性名就是 JSON 字段名（第 5 章 5.2 节） |
| 没写 `name`、`owner`、`del_user_list` | 匿名对象里没有的属性，请求体里就没有这个字段，企业微信就不改这一项 |
| `result!.ToJsonString()` | 返回只有两个字段，全是英文，直接打印不会出现 `\uXXXX`（第 5 章 5.4 节） |

用 `SHOWMOCK=1` 看模拟接口收到的请求体：

```
POST /cgi-bin/appchat/update?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"chatid":"proj2026","add_user_list":["zhaoliu"]}
```

和 13.2 节的请求示例一样。

## 13.5 第 2 步：加完用 get 确认

第 1 步只看到 `ok`，看不到群里现在到底有谁。这一步在加人前后各调一次 `appchat/get`，对比两份名单，并在新名单里找新加的人。

`Program.cs` 整个替换成：

```csharp
// Ch13Demo\Program.cs（第 2 步：加人前后各查一次，确认真的加进去了）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string chatId = "proj2026";             // 要改的群
string newUser = "zhaoliu";             // 要加的人

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 加人前先查一次（第 11 章的 appchat/get），留作对比
var before = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)before!["errcode"]! != 0) { Console.WriteLine(before.ToJsonString()); return; }
var beforeUsers = before["chat_info"]!["userlist"]!.AsArray();
Console.WriteLine($"加人前：{beforeUsers.Count} 人 {beforeUsers.ToJsonString()}");

// ③ 加人
var resp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", new
{
    chatid = chatId,
    add_user_list = new[] { newUser },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine($"update 返回：{result.ToJsonString()}");

// ④ 再查一次。update 的返回里没有成员名单，只有再调 get 才知道现在群里有谁
var after = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)after!["errcode"]! != 0) { Console.WriteLine(after.ToJsonString()); return; }
var afterUsers = after["chat_info"]!["userlist"]!.AsArray();
Console.WriteLine($"加人后：{afterUsers.Count} 人 {afterUsers.ToJsonString()}");

// ⑤ 在成员名单里找新加的人。JsonArray 的元素是 JsonNode，转成 string 再比较
bool found = afterUsers.Any(u => (string)u! == newUser);
Console.WriteLine(found ? $"确认：{newUser} 已在群里" : $"注意：群里没有找到 {newUser}");
```

### 运行结果（模拟接口实测）

```
加人前：3 人 ["zhangsan","lisi","wangwu"]
update 返回：{"errcode":0,"errmsg":"ok"}
加人后：4 人 ["zhangsan","lisi","wangwu","zhaoliu"]
确认：zhaoliu 已在群里
```

**看到什么算对**：「加人后」比「加人前」多 1 人，最后一行是「确认：zhaoliu 已在群里」。

注意：模拟接口每次启动都恢复成 3 人。连真实企业时，第 1 步已经把赵六加进去了，再运行第 2 步，「加人前」就已经是 4 人，人数不会再变（13.6 节改坏 2 讲这种情况）。

⚠ 真实企业的成功输出未实机验证。真实服务器返回的 `userlist` 里成员按什么顺序排列，文档没写，⚠ 未核实。所以第 ⑤ 步用 `Any` 在整个名单里找，不假设新成员排在最后。

### 拆解

| 代码 | 作用 |
|---|---|
| `string chatId`、`string newUser` | 群和人放在变量里，get、update、get 三次调用用的是同一个值，不会出现「改的是 A 群、查的是 B 群」 |
| `before["chat_info"]!["userlist"]!.AsArray()` | get 的成员列表在 `chat_info` 下面一层（第 11 章）。`AsArray()` 得到 `JsonArray`，有 `Count` |
| `beforeUsers.ToJsonString()` | 账号都是英文，直接打印成 `["zhangsan",...]`，方便对比 |
| `afterUsers.Any(u => (string)u! == newUser)` | `JsonArray` 的每个元素是 `JsonNode`，`(string)` 转成 C# 字符串才能和 `newUser` 比较。`Any` 是 LINQ（Language Integrated Query，.NET 自带的一组集合查询方法，命名空间 `System.Linq`，.NET 10 控制台项目默认已经引入，不用自己写 using）里的方法：对每个元素执行括号里的判断，有一个为真就返回 `true`，像 SQL 的 `EXISTS`。`u => (string)u! == newUser` 是 lambda 表达式，读作「对每个 u，判断它是不是 newUser」 |

为什么不只看 `errcode` 就算了？13.6 节的改坏 3 会给你一个 `errcode` 是 0、人却没加进去的例子。

## 13.6 改坏一处试试

下面三处都改在第 2 步的程序上。

### 改坏 1：账号不存在

把 `string newUser = "zhaoliu";` 改成 `"zhaoliuu"`（多打了一个 u）。

运行结果（模拟接口实测）：

```
加人前：3 人 ["zhangsan","lisi","wangwu"]
{"errcode":86007,"errmsg":"invalid chat member, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=86007"}
```

86007 在官方全局错误码里是「不合法的群成员」。模拟接口按官方错误码表返回，真实服务器 ⚠ 未实测：账号不存在时真实服务器返回 86007、40031（不合法的 UserID 列表）还是 60111（UserID 不存在），需要真实企业验证；全局错误码里还有一条 86216「存在非法会话成员ID」，说明里写的是「添加会话成员时，指定的成员ID不存在通讯录」，也可能是它。`errmsg` 的英文是模拟接口写的。

还要注意：在模拟接口上，`add_user_list` 里只要有一个账号不对，**整次调用失败，其他正确的人也没加进去**。真实服务器是不是这样，⚠ 未实测。所以批量加人前，最好先确认每个账号都存在。

### 改坏 2：加一个已经在群里的人

把 `newUser` 改成 `"lisi"`（李四本来就在群里）。

运行结果（模拟接口实测）：

```
加人前：3 人 ["zhangsan","lisi","wangwu"]
update 返回：{"errcode":0,"errmsg":"ok"}
加人后：3 人 ["zhangsan","lisi","wangwu"]
确认：lisi 已在群里
```

模拟接口不报错，也不会让李四在名单里出现两次。⚠ 真实服务器对「加已在群里的人」是忽略、还是报错，官方文档没写，未实测。

不管真实服务器怎样处理，这种调用都白白用掉了一次「每小时 1000 次」的额度。练习 2 就是先查再加，已在群里的人不再加。

### 改坏 3：字段名写错

把 `add_user_list = new[] { newUser },` 改成 `addUserList = new[] { newUser },`（按 C# 的命名习惯写成了驼峰）。

运行结果（模拟接口实测）：

```
加人前：3 人 ["zhangsan","lisi","wangwu"]
update 返回：{"errcode":0,"errmsg":"ok"}
加人后：3 人 ["zhangsan","lisi","wangwu"]
注意：群里没有找到 zhaoliu
```

`errcode` 是 0，人却没加进去。`SHOWMOCK=1` 看模拟接口收到的请求体：

```
{"chatid":"proj2026","addUserList":["zhaoliu"]}
```

接口不认识 `addUserList` 这个字段，当成没传，于是「什么也不改」，也算成功。这就是第 2 步要用 get 确认的原因：只看 `errcode` 发现不了这种错误。⚠ 真实服务器遇到不认识的字段是不是也这样忽略，需要真实 access_token，未实测。第 5 章 5.5 节把 `userlist` 写成 `userList` 时，模拟接口也是把它当成没传。

### 真实服务器（✅ 真实服务器）

用 curl 带假 access_token 调 `appchat/update`。先在 `D:\wecom-chat` 里用记事本新建 `body.json`（保存时编码选 UTF-8），内容是 13.2 节的请求示例（做法和第 1 章 1.6 节一样）：

```
PS D:\wecom-chat> curl.exe -s -X POST -H "Content-Type: application/json" -d "@body.json" "https://qyapi.weixin.qq.com/cgi-bin/appchat/update?access_token=abc123"
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797454594609660865515459], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
```

去掉 `?access_token=abc123`：

```
{"errcode":41001,"errmsg":"access_token missing, hint: [1797454595035894208192337], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=41001"}
```

用示例企业 ID 运行第 1 步的程序（连真实服务器），程序在 ① 取 token 那一步就停下了：

```
{"errcode":40013,"errmsg":"invalid corpid, hint: [1797454727192273167649361], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

hint 和 IP 每次都不一样。

## 13.7 出错了怎么办

| errcode | 含义（官方全局错误码） | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40013 | 不合法的 corpid | 企业 ID 填错 | 第 2 章 2.5 节重新复制 | ✅ 真实服务器 |
| 40014 | 不合法的 access_token | token 不对 | 重新调 gettoken | ✅ 真实服务器 |
| 41001 | 缺少 access_token | 网址里 `access_token=` 漏了或拼错 | 检查网址 | ✅ 真实服务器 |
| 86007 | 不合法的群成员 | `add_user_list` 里有不存在的账号 | 核对账号拼写；用通讯录接口确认这个人在企业里 | 模拟接口；⚠ 真实服务器未实测 |
| 86216 | 存在非法会话成员ID | 账号不在通讯录里（全局错误码的说明） | 同上 | ⚠ 未实测 |
| 86003 | chatid 不存在 | chatid 写错 | 用库里存的 chatid（第 9 章） | 模拟接口；⚠ 真实服务器未实测 |
| 86008 | 非法操作非自己创建的群 | 改的是别的应用建的群 | 换成本应用建的群 | 模拟接口；⚠ 真实服务器未实测 |
| 86006 | 群成员数过多或过少 | 加完超过 2000 人 | 减少人数，或拆成两个群 | ⚠ 未实测 |
| 86201 | 需要 chatid | 请求体里没有 `chatid` | 补上 | 模拟接口；⚠ 真实服务器未实测 |
| 48002 | api forbidden | 用了别的应用或通讯录同步的 Secret；可见范围不是根部门 | 第 2 章 | ⚠ 未实测 |
| 45009 | 接口调用超过限制 | 一小时内改群超过 1000 次 | 合并调用，或者等一小时 | ⚠ 未实测 |
| 0，但人没加进去 | | 字段名写错（13.6 改坏 3） | 对照文档检查字段名；加完用 get 确认 | 模拟接口 |

86xxx 错误码只能用模拟接口演示：模拟接口按官方错误码表返回，真实服务器 ⚠ 未实测。错误码含义依据官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)（内容已转述）。

---

## 🧱 类比

`add_user_list` 像往项目成员关联表里 `INSERT` 几行：

| 企业微信 | SQL Server |
|---|---|
| `{"chatid":"proj2026","add_user_list":["zhaoliu"]}` | `INSERT INTO ChatMember (ChatId, UserId) VALUES ('proj2026', 'zhaoliu')` |
| 原来的成员都还在 | `INSERT` 不影响已有的行 |
| 群名、群主不传就不变 | 这条语句本来就不碰 `ChatName`、`OwnerId` 这些列 |
| 加一个已在群里的人：模拟接口不报错、也不重复 | 像 `INSERT ... WHERE NOT EXISTS (...)`：已经有了就不插。普通 `INSERT` 遇到主键重复会报错，这里不会 |
| 返回只有 `ok`，要再 `get` 一次才看到结果 | 像 `INSERT` 只返回「影响 1 行」，要再 `SELECT` 才看到整张表 |

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| `errcode` 是 0，人没加进去 | 字段名写成了 `addUserList`、`add_userlist` 等，接口当成没传（13.6 改坏 3） | 字段名从文档复制；加完用 `appchat/get` 确认 |
| 一个账号写错，同一批的其他人也没加进去 | 模拟接口上整次调用失败（13.6 改坏 1；真实服务器 ⚠ 未实测） | 批量加人前先核对账号；失败后检查 errmsg，改正后整批重发 |
| 下午批量同步了很多群，后面的调用开始报错 | 每个企业每小时最多改群 1000 次，所有群加起来算 | 同一个群的多个人放进同一个 `add_user_list`；已在群里的人不要再加（练习 2） |
| 请求体写成 `"add_user_list":"zhaoliu"` | 用了字符串，不是数组 | C# 里写 `new[] { "zhaoliu" }` |

## 🎯 动手练习

### 练习 1：一次加两个人

把赵六和孙七一次加进 `proj2026`。

**验收标准**：

- 程序里只调用一次 `appchat/update`；
- 输出「加人前：3 人」和「加人后：5 人」，名单里有 `zhaoliu` 和 `sunqi`。

### 练习 2：加之前先查，已在群里的人不再加

要加的名单是 `lisi`、`zhaoliu`。先用 `appchat/get` 查出现在的成员，已经在群里的人跳过，只把不在群里的人传给 `add_user_list`。

**验收标准**：

- 输出 `lisi 已在群里，跳过` 和 `已加入：zhaoliu`；
- 把名单改成 `lisi`、`wangwu`（都在群里）时，输出 `没有要加的人，不调用 update`，程序**不调用** update。

卡住了看文末参考答案。

## 📌 一句话总结

`appchat/update` 只传 `add_user_list` 就是加人，其他不变；加完用 get 确认。

## 下一章

有人加进来，就有人要移出去。[第 14 章](ch14-remove-members.md)用 `del_user_list` 把人移出群，并在执行前让操作员确认。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：`add_user_list` 本来就是数组，放两个账号就是一次调用加两个人，只算一次修改次数。

```csharp
// Ch13Demo\Program.cs（练习 1：一次加两个人）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string chatId = "proj2026";
string[] newUsers = { "zhaoliu", "sunqi" };   // add_user_list 是数组，放几个人都是一次调用

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 加人前查一次
var before = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)before!["errcode"]! != 0) { Console.WriteLine(before.ToJsonString()); return; }
Console.WriteLine($"加人前：{before["chat_info"]!["userlist"]!.AsArray().Count} 人");

// ③ 一次调用加两个人
var resp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", new
{
    chatid = chatId,
    add_user_list = newUsers,
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }

// ④ 加人后再查一次
var after = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)after!["errcode"]! != 0) { Console.WriteLine(after.ToJsonString()); return; }
var afterUsers = after["chat_info"]!["userlist"]!.AsArray();
Console.WriteLine($"加人后：{afterUsers.Count} 人 {afterUsers.ToJsonString()}");
```

模拟接口实测输出：

```
加人前：3 人
加人后：5 人 ["zhangsan","lisi","wangwu","zhaoliu","sunqi"]
```

### 练习 2 参考答案

思路：先 get，把成员 `JsonArray` 转成 `List<string>`，用 `Contains` 判断每个要加的人在不在里面；最后剩下的人为空就直接结束，不浪费一次调用。

```csharp
// Ch13Demo\Program.cs（练习 2：加之前先查，已在群里的人不再加）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string chatId = "proj2026";
string[] wanted = { "lisi", "zhaoliu" };  // lisi 已经在群里，zhaoliu 不在

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 先查现在的成员，把 JsonArray 变成 List<string>，方便用 Contains 判断
var chat = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)chat!["errcode"]! != 0) { Console.WriteLine(chat.ToJsonString()); return; }
var current = chat["chat_info"]!["userlist"]!.AsArray().Select(u => (string)u!).ToList();

// ③ 只留下不在群里的人
var toAdd = new List<string>();
foreach (var u in wanted)
{
    if (current.Contains(u)) Console.WriteLine($"{u} 已在群里，跳过");
    else toAdd.Add(u);
}
if (toAdd.Count == 0) { Console.WriteLine("没有要加的人，不调用 update"); return; }

// ④ 只把真正要加的人传过去
var resp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", new
{
    chatid = chatId,
    add_user_list = toAdd,
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine($"已加入：{string.Join("、", toAdd)}");
```

模拟接口实测输出：

```
lisi 已在群里，跳过
已加入：zhaoliu
```

把 `wanted` 改成 `{ "lisi", "wangwu" }` 后（模拟接口实测）：

```
lisi 已在群里，跳过
wangwu 已在群里，跳过
没有要加的人，不调用 update
```

`new { chatid = chatId, add_user_list = toAdd }` 里直接放 `List<string>`，序列化出来就是 JSON 数组，不用转成 `string[]`。
