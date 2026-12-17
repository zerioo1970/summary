# 第 37 章 给成员加标签

## 这一章解决什么问题

新提拔了两位经理，要把他们加进「管理层」标签；或者人事系统给了一份名单，要统一打上某个标签。这一章用 `tag/addtagusers` 接口给标签加人、加部门，重点讲一件和第 21 章正好相反的事：**名单里有无效账号时，接口照样返回 `errcode` 0，有效的人加上了，无效的放在 `invalidlist` 里**。只看 `errcode` 就会以为全部成功。

## 开始之前

- 前面几章你已经会了：
  - 第 32 章：标签是什么，标签接口用哪个 Secret；
  - 第 35 章：按名称找到 tagid；
  - 第 36 章：用 `tag/get` 读标签里的成员和部门，改完后用它核对；
  - 第 21 章：`user/batchdelete` 有一个无效账号就整批失败；用 `Chunk` 分批。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：50 分钟。

本章的新概念有两个：**部分成功**（errcode 是 0，但有一部分没做成）、**标签的创建者**（谁建的标签谁才能改成员）。

---

## 37.1 这个接口是做什么的

**白话定义**：`tag/addtagusers`（增加标签成员）把一批账号、一批部门加进一个标签。已经在标签里的人再加一次不会重复。

**用在什么场景**：

| 场景 | 怎么用 |
|---|---|
| 给几个人加上「管理层」标签 | `userlist` 放这几个账号 |
| 给整个部门打标签 | `partylist` 放部门 ID（部门里的人怎样算，见第 36 章 36.4） |
| 按人事系统的名单批量打标签 | 名单超过 1000 人时分批（本章练习 2） |

**什么时候不该用它**：

| 情况 | 应该用什么 |
|---|---|
| 标签还不存在 | 先用第 32 章的 `tag/create` 建 |
| 要把人从标签里去掉 | 第 38 章的 `tag/deltagusers` |
| 想「以名单为准」，名单外的人从标签里去掉 | 这个接口只加不减。先用第 36 章读出现有成员，比较后多的用第 38 章去掉 |
| 标签是别的应用建的 | 改不了，见 37.2 |

## 37.2 原理：用哪个 Secret，标签是谁建的

加标签成员是**写入**操作。按第 14 章讲过的分工，写入用**通讯录同步**的 Secret，2022 年 8 月的调整不影响写入接口（[通讯录同步接口调整](https://developer.work.weixin.qq.com/document/path/96079)，内容已转述）。

还有一条容易被忽略的限制：标签有**创建者**。官方文档的说法是（均已转述）：

| 文档 | 说了什么 |
|---|---|
| [创建标签](https://developer.work.weixin.qq.com/document/path/90210) | 创建的标签属于这个应用，只有这个应用的 Secret 才能给它增删成员 |
| [增加标签成员](https://developer.work.weixin.qq.com/document/path/90214) | 调用的应用必须是这个标签的创建者；成员要在应用的可见范围里 |
| [全局错误码](https://developer.work.weixin.qq.com/document/path/90313) 81011 的说明 | 除了通讯录同步助手和通讯录应用，其他应用只能操作自己建的标签；通讯录同步助手还能操作超级管理组（也就是在管理后台）建的标签 |
| [通讯录管理概述](https://developer.work.weixin.qq.com/document/path/90193) | 自建应用只能读通讯录，不能编辑 |

![谁能给哪个标签加人、减人](images/ch37-02-谁能改哪个标签.png)

所以本章统一用通讯录同步的 Secret。你在后台建的标签、用通讯录同步 Secret 在第 32 章建的标签，它都能改。⚠️ 以上权限规则来自文档，没有在真实企业里实测。

## 37.3 接口的原始格式

### 请求

```
POST https://qyapi.weixin.qq.com/cgi-bin/tag/addtagusers?access_token=ACCESS_TOKEN
```

```json
{
  "tagid": 1,
  "userlist": ["lisi", "sunqi"],
  "partylist": [2]
}
```

| 参数 | 位置 | 必填 | 说明 |
|---|---|---|---|
| access_token | 网址 | 是 | 通讯录同步的 Secret 换来的 access_token |
| tagid | 请求体 | 是 | 标签 ID |
| userlist | 请求体 | 否 | 账号数组。**一次最多 1000 个** |
| partylist | 请求体 | 否 | 部门 ID 数组。**一次最多 100 个** |

`userlist` 和 `partylist` 不能同时为空。另外，一个标签里的人数和部门数加起来不能超过 3 万。

### 返回

官方文档列了三种情况：

```json
// a) 全部有效
{ "errcode": 0, "errmsg": "ok" }

// b) 部分账号或部门无效：errcode 仍是 0
{ "errcode": 0, "errmsg": "ok", "invalidlist": "usr1|usr2|usr", "invalidparty": [2, 4] }

// c) 全部无效
{ "errcode": 40070, "errmsg": "all list invalid " }
```

| 字段 | 类型 | 说明 |
|---|---|---|
| errcode | 数字 | 0 表示**至少有一部分**加上了；全部无效时是 40070 |
| errmsg | 字符串 | 成功时是 `ok` |
| invalidlist | **字符串** | 无效的账号，多个用 `\|` 连起来。没有无效账号时不返回 |
| invalidparty | **数字数组** | 无效的部门 ID。没有无效部门时不返回 |

格式依据官方文档 [增加标签成员](https://developer.work.weixin.qq.com/document/path/90214)（内容已转述）。

两个「无效」字段的形状**不一样**，一个是字符串，一个是数组。这是文档原样的设计，取值时要分别处理（37.6）。

### 一次的上限

| 列表 | 一次最多 | 2000 人的企业 |
|---|---|---|
| userlist | 1000 个 | 全公司加标签要分 2 批（练习 2） |
| partylist | 100 个 | 一般够用 |

超过上限返回什么，接口文档没写。全局错误码 40035「不合法的参数」的说明里正好列了这几条：两个列表不能同时为空、userlist 不能超过 1000、partylist 不能超过 100、必须是数组不能是字符串（[全局错误码](https://developer.work.weixin.qq.com/document/path/90313)，内容已转述）。全局错误码里另有 81014「标签添加成员，单次添加 user 或 party 过多」。模拟接口按 40035 实现；真实服务器返回哪一个，⚠️ 未实测。

在模拟接口上传 1001 个账号（模拟接口实测）：

```
{"errcode":40035,"errmsg":"invalid parameter, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40035"}
```

## 37.4 原理：部分成功

第 21 章的 `user/batchdelete` 是「整批失败」：名单里有一个无效账号，一个都不删。`tag/addtagusers` 正好相反：**有效的照加，无效的挑出来告诉你**。

![tag/addtagusers 的三种返回：errcode 是 0 不等于全部成功](images/ch37-01-三种返回.png)

| | `user/batchdelete`（第 21 章） | `tag/addtagusers`（本章） |
|---|---|---|
| 名单里有一个无效账号 | 整批失败，errcode 不是 0 | 有效的加上了，errcode 是 0 |
| 告诉你哪个无效吗 | 不告诉 | `invalidlist`、`invalidparty` |
| 只看 errcode 会怎样 | 能发现出错 | **以为全部成功** |

所以判断结果要分三步：

```mermaid
graph TB
    A["调 tag/addtagusers"] --> B{"errcode 是 0？"}
    B -- 否 --> C["全部失败<br/>一个都没加上"]
    B -- 是 --> D{"invalidlist 或<br/>invalidparty 有内容？"}
    D -- 没有 --> E["全部成功"]
    D -- 有 --> F["部分成功<br/>列出无效的账号和部门"]
```

「有内容」要按值判断，不能只看字段在不在。原因是真实服务器的出错返回里带着一个空的 `"invalidparty":[]`（37.8 用 curl 实测）。成功时会不会也带一个空数组，⚠️ 未核实；按值判断，两种情况都对（37.7 改坏 3）。

还有一个没有写进文档的细节：已经在标签里的人再加一次，会不会算「无效」？模拟接口按「不算无效、不重复添加」实现，⚠️ 真实服务器未核实。

## 37.5 第 1 步：给两个人加上「管理层」标签

### 建项目

新建控制台项目 `Ch37Demo`，步骤和第 13 章 13.5 一样。⚠️ VS 界面操作未实机验证。

```
PS D:\wecom-study> dotnet new console -n Ch37Demo
```

### 代码

`Program.cs` 整个替换成下面的代码，换成你的企业 ID 和**通讯录同步**的 Secret，`tagId` 换成第 35 章查到的值：

```csharp
// Ch37Demo\Program.cs（第 1 步：给两个人加上「管理层」标签）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 写入接口用通讯录同步的 Secret，见 37.2

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② tagid 用第 35 章按名称查到的值。userlist 是账号数组，一次最多 1000 个
int tagId = 1;
string[] users = { "lisi", "sunqi" };
var resp = await http.PostAsJsonAsync($"tag/addtagusers?access_token={token}", new { tagid = tagId, userlist = users });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

// ③ 第 36 章：再读一次标签核对。用通讯录同步的 token，只取 userid（第 36 章 36.2）
var tag = await http.GetFromJsonAsync<JsonNode>($"tag/get?access_token={token}&tagid={tagId}");
if ((int)tag!["errcode"]! != 0) { Console.WriteLine(tag.ToJsonString()); return; }
var ids = tag["userlist"]!.AsArray().Select(u => (string)u!["userid"]!);
Console.WriteLine($"标签 {tagId} 现在的成员：{string.Join(", ", ids)}");
```

### 运行

```
PS D:\wecom-study\Ch37Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
{"errcode":0,"errmsg":"ok"}
标签 1 现在的成员：zhangsan, wangwu, lisi, sunqi
```

⚠️ 真实企业的成功输出未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `new { tagid = tagId, userlist = users }` | 请求体是 `{"tagid":1,"userlist":["lisi","sunqi"]}`（SHOWMOCK=1 实测）。没有 `partylist` 就不写，不用传空数组 |
| `userlist = users` | `string[]` 序列化成 JSON 数组。**不能**写成 `"lisi\|sunqi"` 这样的字符串（37.7 改坏 2） |
| 第 ③ 步 `tag/get` | 返回里没有「加上了谁」的明细，要知道结果就再读一次标签。用通讯录同步的 token，只取 `userid` |

标签 1「管理层」原来有张三、王五，现在多了李四、孙七。

## 37.6 第 2 步：判断全部成功还是部分成功

故意在名单里混进不存在的账号 `nobody` 和不存在的部门 99，按 37.4 的三步判断。

`Program.cs` 整个替换成：

```csharp
// Ch37Demo\Program.cs（第 2 步：判断是全部成功、部分成功还是全部失败）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 写入接口用通讯录同步的 Secret，见 37.2

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ① 故意混进一个不存在的账号 nobody 和一个不存在的部门 99
int tagId = 1;
string[] users = { "lisi", "nobody", "sunqi" };
int[] parties = { 99 };
var resp = await http.PostAsJsonAsync($"tag/addtagusers?access_token={token}",
    new { tagid = tagId, userlist = users, partylist = parties });
var r = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(r!.ToJsonString());

// ② errcode 不是 0：一个都没加上（全部无效时是 40070，37.4）
if ((int)r["errcode"]! != 0)
{
    Console.WriteLine("全部失败：一个都没有加上");
    return;
}

// ③ errcode 是 0 也不等于全部成功：再看 invalidlist（字符串，| 分隔）和 invalidparty（数字数组）
//    字段不存在、是空字符串、是空数组，都当作「没有无效的」
string[] badUsers = ((string?)r["invalidlist"] ?? "").Split('|', StringSplitOptions.RemoveEmptyEntries);
var badParties = r["invalidparty"]?.AsArray().Select(p => (int)p!).ToList() ?? new List<int>();

if (badUsers.Length == 0 && badParties.Count == 0)
{
    Console.WriteLine("全部成功");
    return;
}

// ④ 部分成功：账号不区分大小写，比较时忽略大小写
var okUsers = users.Where(u => !badUsers.Contains(u, StringComparer.OrdinalIgnoreCase)).ToList();
Console.WriteLine("部分成功：");
Console.WriteLine($"  加上了 {okUsers.Count} 人：{string.Join(", ", okUsers)}");
Console.WriteLine($"  无效的账号 {badUsers.Length} 个：{string.Join(", ", badUsers)}");
Console.WriteLine($"  无效的部门 {badParties.Count} 个：{string.Join(", ", badParties)}");
```

### 运行结果：部分成功（模拟接口实测）

```
{"errcode":0,"errmsg":"ok","invalidlist":"nobody","invalidparty":[99]}
部分成功：
  加上了 2 人：lisi, sunqi
  无效的账号 1 个：nobody
  无效的部门 1 个：99
```

`errcode` 是 0，但这不是全部成功。李四、孙七加上了，`nobody` 和部门 99 没有。

### 运行结果：全部成功（模拟接口实测）

把名单改成 `{ "lisi", "sunqi" }`、部门改成 `{ 2 }`：

```
{"errcode":0,"errmsg":"ok"}
全部成功
```

### 运行结果：全部无效（模拟接口实测）

把名单改成 `{ "nobody" }`，部门仍是 `{ 99 }`：

```
{"errcode":40070,"errmsg":"all list invalid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40070"}
全部失败：一个都没有加上
```

40070 是文档写明的「全部非法」返回；全局错误码里 40070 的名称是「指定的标签范围节点全部无效」。⚠️ 真实服务器未实测；模拟接口的 `errmsg` 后面带的 hint 是仿照真实服务器的格式加的。

### 拆解

| 代码 | 作用 |
|---|---|
| `(string?)r["invalidlist"] ?? ""` | 字段不存在时得到 `""` |
| `.Split('\|', StringSplitOptions.RemoveEmptyEntries)` | 把 `"nobody\|x2"` 拆成数组。`RemoveEmptyEntries` 让空字符串拆出来是 0 个，不是 1 个空账号 |
| `r["invalidparty"]?.AsArray()... ?? new List<int>()` | 字段不存在时 `?.` 得到 `null`，`??` 换成空列表；字段是 `[]` 时得到 0 个 |
| `badUsers.Length == 0 && badParties.Count == 0` | 按**值**判断有没有无效的，字段在不在、是不是空都一样处理 |
| `StringComparer.OrdinalIgnoreCase` | 账号不区分大小写（第 14 章）。返回的无效账号是不是统一转成小写，⚠️ 未核实，所以比较时忽略大小写 |

## 37.7 改坏一处试试

### 改坏 1：只看 errcode

把 `if (badUsers.Length == 0 && badParties.Count == 0)` 改成 `if (true)`，相当于「errcode 是 0 就算成功」。运行结果（模拟接口实测）：

```
{"errcode":0,"errmsg":"ok","invalidlist":"nobody","invalidparty":[99]}
全部成功
```

返回里明明写着 `nobody` 无效，程序却说全部成功。实际工作中，这个 `nobody` 往往是人事系统里写错的账号，或者已经离职被删掉的人，这样写永远发现不了。

### 改坏 2：userlist 写成字符串

把 `userlist = users,` 改成 `userlist = string.Join("|", users),`，请求体变成 `"userlist":"lisi|nobody|sunqi"`。运行结果（模拟接口实测）：

```
{"errcode":40035,"errmsg":"invalid parameter, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40035"}
全部失败：一个都没有加上
```

全局错误码 40035 的说明里专门举了这个例子：要写成数组，不能写成 `"user1|user2"` 字符串。容易写错的原因是：返回里的 `invalidlist` 恰好就是 `|` 分隔的字符串，发消息接口的 `touser` 也是。⚠️ 真实服务器返回 40035 未实测（用假 token 调，先报 40014）。

### 改坏 3：用「字段在不在」判断

把判断改成 `if (r["invalidlist"] == null && r["invalidparty"] == null)`，名单全部有效。再让模拟接口像真实服务器的出错返回那样，成功时也带上空的 `invalidparty`（环境变量 `MOCK_TAG_EMPTY_INVALID=1`）。运行结果（模拟接口实测）：

```
{"errcode":0,"errmsg":"ok","invalidparty":[]}
部分成功：
  加上了 2 人：lisi, sunqi
  无效的账号 0 个：
  无效的部门 0 个：
```

全部成功了，程序却报「部分成功，无效 0 个」。改回按值判断，同样的返回输出「全部成功」（模拟接口实测）。真实服务器成功时会不会带空数组，⚠️ 未核实，但按值判断不用关心这个。

## 37.8 出错了怎么办

| errcode | errmsg（开头部分） | 原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40014 | invalid access_token | access_token 不对 | 重新调 `gettoken` | ✅ 真实服务器 |
| 41001 | access_token missing | 网址里没有 `access_token` | 检查拼写 | ✅ 真实服务器 |
| 0 + invalidlist | | 部分账号无效：写错、已删除、不在应用可见范围 | 按 37.6 列出来，逐个核对 | 模拟接口；⚠️ 真实服务器未实测 |
| 40070 | all list invalid | 账号和部门**全部**无效 | 核对名单；检查是不是数组格式 | 模拟接口；⚠️ 真实服务器未实测 |
| 40068 | invalid tagid | 标签不存在 | 用第 35 章重新查 tagid | 模拟接口；⚠️ 真实服务器未实测 |
| 40035 | ⚠️ 未核实 | 两个列表都为空、userlist 超过 1000、partylist 超过 100、写成了字符串 | 分批；改成数组 | 模拟接口；⚠️ 真实服务器未实测 |
| 81014 | ⚠️ 未核实 | 全局错误码：单次添加的人或部门过多 | 分批 | ⚠️ 未实测 |
| 81003 | ⚠️ 未核实 | 标签下的人数和部门数超过 3 万 | 拆成几个标签 | ⚠️ 未实测 |
| 60011 或 81011 | ⚠️ 未核实 | 标签不是这个应用建的，没有编辑权限（37.2） | 用通讯录同步的 Secret；标签由它或后台建 | ⚠️ 未实测 |
| 60020 | not allow to access from your ip | IP 不在通讯录同步的企业可信IP里 | 第 4 章 | ⚠️ 未实测 |

真实服务器的两行是用 curl 实测的：

```
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797438888612220289894123], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
{"errcode":41001,"errmsg":"access_token missing, hint: [1797438889612220587047171], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=41001","invalidparty":[]}
```

注意第二行：出错的返回里带着空的 `"invalidparty":[]`，却没有 `invalidlist`。这说明真实服务器会把空数组输出出来、空字符串省略掉，这就是 37.4 要求「按值判断」的依据。用假 token 时把 `userlist` 写成字符串，也是先报 40014（✅ 真实服务器实测）。

---

## 🧱 类比

| 企业微信 | SQL Server |
|---|---|
| `tag/addtagusers` | `INSERT INTO TagUser (TagId, UserId) SELECT 1, u FROM @list WHERE u IN (SELECT UserId FROM Employee) AND u NOT IN (SELECT UserId FROM TagUser WHERE TagId = 1)` |
| 部分成功 | 上面这句不会因为 `@list` 里有不存在的人而报错，只是插入的行数比名单少。`@@ROWCOUNT` 告诉你少了，企业微信用 `invalidlist` 告诉你是谁 |
| 第 21 章的整批失败 | 加了外键约束的 `INSERT`：有一行违反约束，整句回滚 |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 程序说成功了，有几个人身上却没有标签 | 部分成功，只看了 `errcode` | 再看 `invalidlist`、`invalidparty`（37.6） |
| 返回 40035 | `userlist` 写成了 `"a\|b"` 字符串 | 用数组 |
| 拆出来的无效账号多了一个空字符串 | `"".Split('\|')` 得到 1 个空元素 | 加 `StringSplitOptions.RemoveEmptyEntries` |
| 全部有效，程序却说「部分成功，无效 0 个」 | 用「字段在不在」判断，服务器带了空数组 | 按值判断（37.7 改坏 3） |
| 全公司 2000 人一次加，报错 | userlist 一次最多 1000 个 | `Chunk(1000)` 分批（练习 2） |
| 后台能看到这个标签，加人却报无权限 | 标签是别的应用建的 | 用通讯录同步的 Secret，标签由它或在后台建（37.2，未实测） |

## 🎯 动手练习

### 练习 1：把无效账号存下来，并核对结果

给标签 1 加 `lisi`、`nobody`、`sunqi`、`wangxiaoer`，其中 `nobody` 和 `wangxiaoer` 在示例企业里不存在。把无效账号写进 `invalid.txt`，每行一个；再用 `tag/get` 核对，应该加上的人是不是真的都在标签里。

**验收标准**：

- 输出 `请求 4 人，无效 2 人，应该加上 2 人`；
- `invalid.txt` 里是 `nobody`、`wangxiaoer` 两行；
- 李四、孙七两行都显示「已在标签里」。

### 练习 2：给全公司的人加标签

用第 13 章的 `user/list_id` 取全部账号，每批 1000 个，加进标签 1；每批输出加上几个、无效几个，最后用 `tag/get` 核对标签里的人数。

**验收标准**（模拟接口里加 1995 个测试账号，企业共 2000 人，`MOCK_EXTRA_USERS=1995`）：

- 正好 2 批，每批 1000 个；
- 最后一行 `共加上 2000 人，标签 1 现在有 2000 人`。

卡住了看文末参考答案。

## 📌 一句话总结

`addtagusers` 部分无效时 errcode 仍是 0，要按值检查 invalidlist 和 invalidparty。

## 下一章

加错了人，或者有人调岗了，怎样把他从标签里去掉？第 38 章讲 [给成员去掉标签](ch38-remove-tag-members.md)。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：按 37.6 的写法拆出无效账号，`File.WriteAllLines` 一次写入；再读一次标签，逐个看应该加上的人在不在。

```csharp
// Ch37Demo\Program.cs（练习 1 参考答案：无效账号写进文件，并用 tag/get 核对）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 写入接口用通讯录同步的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

int tagId = 1;
string[] users = { "lisi", "nobody", "sunqi", "wangxiaoer" };
var resp = await http.PostAsJsonAsync($"tag/addtagusers?access_token={token}", new { tagid = tagId, userlist = users });
var r = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)r!["errcode"]! != 0) { Console.WriteLine("全部失败：" + r.ToJsonString()); return; }

// ① 拆出无效账号，写进文件，每行一个
string[] badUsers = ((string?)r["invalidlist"] ?? "").Split('|', StringSplitOptions.RemoveEmptyEntries);
var okUsers = users.Where(u => !badUsers.Contains(u, StringComparer.OrdinalIgnoreCase)).ToList();
Console.WriteLine($"请求 {users.Length} 人，无效 {badUsers.Length} 人，应该加上 {okUsers.Count} 人");
string file = Path.GetFullPath("invalid.txt");
File.WriteAllLines(file, badUsers);
Console.WriteLine($"无效账号已保存到 {file}");

// ② 读标签核对：应该加上的人，是不是真的都在标签里了
var tag = await http.GetFromJsonAsync<JsonNode>($"tag/get?access_token={token}&tagid={tagId}");
if ((int)tag!["errcode"]! != 0) { Console.WriteLine(tag.ToJsonString()); return; }
var inTag = tag["userlist"]!.AsArray().Select(u => (string)u!["userid"]!).ToList();
foreach (var u in okUsers)
    Console.WriteLine($"  {u}：{(inTag.Contains(u, StringComparer.OrdinalIgnoreCase) ? "已在标签里" : "不在标签里！")}");
```

模拟接口实测输出（沙箱是 Linux，所以路径是 `/tmp/…` 的形式）：

```
请求 4 人，无效 2 人，应该加上 2 人
无效账号已保存到 /tmp/wecomrun.KUei/invalid.txt
  lisi：已在标签里
  sunqi：已在标签里
```

文件内容：

```
nobody
wangxiaoer
```

在 Windows 上用 `dotnet run` 运行时，文件在项目文件夹里；在 VS 里按 `Ctrl+F5` 时在 `bin\Debug\net10.0` 里，以程序输出的路径为准。

### 练习 2 参考答案

思路：和第 21 章一样用 `Chunk` 切分，只是每批上限换成 1000。和第 21 章不同的是，某一批里有无效账号不会让这一批失败，所以每批要单独数无效的个数。

```csharp
// Ch37Demo\Program.cs（练习 2 参考答案：给全公司的人加标签，每批最多 1000 个）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // user/list_id 和 addtagusers 都用通讯录同步的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ① 第 13 章：取全部账号并去重
var listResp = await http.PostAsJsonAsync($"user/list_id?access_token={token}", new { limit = 10000 });
var page = await listResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }
var all = page["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct().ToList();
Console.WriteLine($"企业共 {all.Count} 人");

// ② 第 21 章的 Chunk：userlist 一次最多 1000 个，2000 人分 2 批
int tagId = 1;
int added = 0;
foreach (var batch in all.Chunk(1000))
{
    var resp = await http.PostAsJsonAsync($"tag/addtagusers?access_token={token}", new { tagid = tagId, userlist = batch });
    var r = await resp.Content.ReadFromJsonAsync<JsonNode>();
    string[] bad = ((string?)r!["invalidlist"] ?? "").Split('|', StringSplitOptions.RemoveEmptyEntries);
    if ((int)r["errcode"]! != 0)
    {
        Console.WriteLine($"本批 {batch.Length} 个（{batch[0]} ~ {batch[^1]}）失败：{r.ToJsonString()}");
        continue;
    }
    added += batch.Length - bad.Length;
    Console.WriteLine($"本批 {batch.Length} 个（{batch[0]} ~ {batch[^1]}）：加上 {batch.Length - bad.Length} 个，无效 {bad.Length} 个");
}

// ③ 核对
var tag = await http.GetFromJsonAsync<JsonNode>($"tag/get?access_token={token}&tagid={tagId}");
Console.WriteLine($"共加上 {added} 人，标签 {tagId} 现在有 {tag!["userlist"]!.AsArray().Count} 人");
```

模拟接口实测输出（`MOCK_EXTRA_USERS=1995`）：

```
企业共 2000 人
本批 1000 个（zhangsan ~ test995）：加上 1000 个，无效 0 个
本批 1000 个（test996 ~ test1995）：加上 1000 个，无效 0 个
共加上 2000 人，标签 1 现在有 2000 人
```

张三、王五本来就在标签 1 里，再加一次没有报错，也没有重复，所以最后正好 2000 人。⚠️ 「已在标签里的人再加一次不算无效」是模拟接口的实现，真实服务器未核实。

给全公司打标签还有一个办法：`partylist` 放根部门 1，一次就够。但这样标签里只有一个部门，`tag/get` 的 `userlist` 是空的（第 36 章 36.4），部门里的人算不算标签成员、子部门算不算，文档都没写清楚。要每个人都明确在标签里，就用这里的逐人加法。
