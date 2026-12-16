# 第 38 章 给成员去掉标签

## 这一章解决什么问题

王五调去做别的工作了，不再属于「管理层」；或者第 37 章加错了人，要撤回来。这一章用 `tag/deltagusers` 接口把人、部门从标签里去掉。它的写法和第 37 章几乎一样，本章讲清三件事：**去掉标签不影响成员本身**；**部分无效时 errcode 仍是 0**，但全部无效时的错误码和第 37 章不同；**人和部门要分开去掉**。

## 开始之前

- 前面几章你已经会了：
  - 第 36 章：用 `tag/get` 读标签里的成员和部门，`partylist` 里的部门不会展开成人；
  - 第 37 章：`tag/addtagusers` 的请求格式，以及「全部成功、部分成功、全部失败」三步判断。本章直接沿用；
  - 第 20 章：`user/delete` 删除成员，不能恢复。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：40 分钟。

本章的新概念只有一个：**解除关系**（去掉的是「人-标签」这条关系，不是人）。

---

## 38.1 这个接口是做什么的

**白话定义**：`tag/deltagusers`（删除标签成员）把一批账号、一批部门从一个标签里拿掉。名字里有「删除」，删的是**标签和人的关系**，成员本身还在企业里。

**用在什么场景**：

| 场景 | 怎么用 |
|---|---|
| 有人调岗，不再属于某个标签 | `userlist` 放他的账号 |
| 第 37 章加错了人 | 原样把这些账号传进来 |
| 标签要重新整理，先清空 | 先 `tag/get` 读出全部成员和部门，再一次去掉（本章练习 1） |
| 有人离职前，把他从所有标签里去掉 | 逐个标签检查、去掉（本章练习 2） |

**什么时候不该用它**：

| 情况 | 应该用什么 |
|---|---|
| 这个标签整个不要了 | 第 34 章的 `tag/delete` 删除标签 |
| 要把人从企业里删掉 | 第 20 章的 `user/delete`。删掉成员以后，他和标签的关系也一起没了，不用先去标签 |
| 只是暂时不想让他用企业微信 | 第 19 章禁用 |

## 38.2 接口的原始格式

### 请求

```
POST https://qyapi.weixin.qq.com/cgi-bin/tag/deltagusers?access_token=ACCESS_TOKEN
```

```json
{
  "tagid": 1,
  "userlist": ["wangwu"],
  "partylist": [2]
}
```

| 参数 | 位置 | 必填 | 说明 |
|---|---|---|---|
| access_token | 网址 | 是 | 通讯录同步的 Secret 换来的 access_token（第 37 章 37.2） |
| tagid | 请求体 | 是 | 标签 ID |
| userlist | 请求体 | 否 | 要去掉的账号数组，一次最多 1000 个 |
| partylist | 请求体 | 否 | 要去掉的部门 ID 数组，一次最多 100 个 |

`userlist` 和 `partylist` 不能同时为空。**权限**和第 37 章一样：调用的应用必须是标签的创建者，成员要在应用的可见范围里。

### 返回

```json
// a) 全部有效
{ "errcode": 0, "errmsg": "deleted" }

// b) 部分账号或部门无效：errcode 仍是 0
{ "errcode": 0, "errmsg": "deleted", "invalidlist": "usr1|usr2|usr", "invalidparty": [2, 4] }

// c) 全部无效
{ "errcode": 40031, "errmsg": "all list invalid" }
```

| 字段 | 类型 | 说明 |
|---|---|---|
| errcode | 数字 | 0 表示至少处理了一部分；全部无效时是 **40031** |
| errmsg | 字符串 | 成功时是 `deleted`，不是 `ok` |
| invalidlist | 字符串 | 无效的账号，用 `\|` 分隔 |
| invalidparty | 数字数组 | 无效的部门 ID |

格式依据官方文档 [删除标签成员](https://developer.work.weixin.qq.com/document/path/90215)（内容已转述）。

### 和第 37 章的不同

| | `tag/addtagusers`（第 37 章） | `tag/deltagusers`（本章） |
|---|---|---|
| 请求体 | `tagid`、`userlist`、`partylist` | 完全一样 |
| 成功时的 errmsg | `ok` | `deleted` |
| 全部无效 | 40070 | **40031**（全局错误码里是「不合法的UserID列表」） |
| 部分无效 | `invalidlist` + `invalidparty`，errcode 0 | 一样 |

两个接口的「全部无效」错误码不同，是文档原样写的。程序里**不要按某个具体错误码判断**，`errcode` 不是 0 就当全部失败，这样两个接口可以用同一段判断代码。

## 38.3 原理：去掉的是关系，不是人

第 36 章的类比里，标签像两张关联表 `TagUser`、`TagDept`。`tag/deltagusers` 只删关联表里的行，成员表一点不动：

![去掉标签只解除「人-标签」关系，成员本身不动](images/ch38-01-去掉标签不动成员.png)

| 被去掉标签以后 | 变不变 |
|---|---|
| 账号、姓名、部门、职务、手机号 | 不变 |
| 能不能登录企业微信 | 不变 |
| 在别的标签里的关系 | 不变 |
| 在这个标签里 | 没有了。之后按这个标签发的通知、设的权限不再包括他 |

去掉以后想恢复，用第 37 章再加回来就行。这一点和第 20 章的删除成员完全不同，后者不能恢复。

## 38.4 原理：人和部门要分开去掉

第 36 章说过，标签里的人和部门是分开存的。去掉的时候也是分开的，**去掉一样不会顺带去掉另一样**：

![标签 2：人和部门要分开去掉](images/ch38-02-人和部门分开去掉.png)

示例企业的标签 2「华东区项目组」里有赵六本人，还有部门 3 华东区，而赵六就在部门 3 里。

| 你传的 | 结果（模拟接口实测） | 赵六和标签 2 还有关系吗 |
|---|---|---|
| `userlist: ["zhaoliu"]` | `userlist` 空了，`partylist` 还是 `[3]` | 还在部门 3 里，⚠️ 部门成员算不算标签成员，文档没写（第 36 章 36.4） |
| `partylist: [3]` | `partylist` 空了，`userlist` 还是 `[zhaoliu]` | 有，他是单独加的 |
| 两样都传 | 都空了 | 没有了 |

所以要让一个人和某个标签彻底没有关系，要做两件事：从 `userlist` 去掉他，再看看 `partylist` 里有没有他所在的部门。后一件不能简单地把部门去掉，因为那会影响部门里的其他人，要人工决定。

```mermaid
graph TB
    A["要让某人和标签没有关系"] --> B["tag/get 读出<br/>userlist 和 partylist"]
    B --> C{"他在 userlist 里？"}
    C -- 是 --> D["deltagusers<br/>userlist 传他的账号"]
    C -- 否 --> E{"partylist 里有<br/>他所在的部门？"}
    D --> E
    E -- 有 --> F["人工决定：去掉部门<br/>会影响部门里其他人"]
    E -- 没有 --> G[完成]
```

## 38.5 第 1 步：把王五从「管理层」标签里去掉

### 建项目

新建控制台项目 `Ch38Demo`，步骤和第 13 章 13.5 一样。⚠️ VS 界面操作未实机验证。

```
PS D:\wecom-study> dotnet new console -n Ch38Demo
```

### 代码

`Program.cs` 整个替换成下面的代码，换成你的企业 ID 和**通讯录同步**的 Secret：

```csharp
// Ch38Demo\Program.cs（第 1 步：把王五从「管理层」标签里去掉）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 写入接口用通讯录同步的 Secret（第 37 章 37.2）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 请求体和第 37 章的 addtagusers 一模一样，只是地址换成 deltagusers
int tagId = 1;
string[] users = { "wangwu" };
var resp = await http.PostAsJsonAsync($"tag/deltagusers?access_token={token}", new { tagid = tagId, userlist = users });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

// ③ 读标签核对：人和部门都打印出来
var tag = await http.GetFromJsonAsync<JsonNode>($"tag/get?access_token={token}&tagid={tagId}");
if ((int)tag!["errcode"]! != 0) { Console.WriteLine(tag.ToJsonString()); return; }
Console.WriteLine($"标签 {tagId} 现在的成员：{string.Join(", ", tag["userlist"]!.AsArray().Select(u => (string)u!["userid"]!))}");
Console.WriteLine($"标签 {tagId} 现在的部门：{string.Join(", ", tag["partylist"]!.AsArray().Select(p => (int)p!))}");

// ④ 第 13 章：确认这个人还在企业里。去掉标签只是解除关系，不动成员本身
var listResp = await http.PostAsJsonAsync($"user/list_id?access_token={token}", new { limit = 10000 });
var page = await listResp.Content.ReadFromJsonAsync<JsonNode>();
var all = page!["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).ToHashSet();
foreach (var u in users)
    Console.WriteLine($"{u}：{(all.Contains(u) ? "还在企业里" : "不在企业里")}");
```

### 运行

```
PS D:\wecom-study\Ch38Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
{"errcode":0,"errmsg":"deleted"}
标签 1 现在的成员：zhangsan
标签 1 现在的部门：
wangwu：还在企业里
```

⚠️ 真实企业的成功输出未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `tag/deltagusers` | 请求体和第 37 章一样，只换了地址 |
| `{"errcode":0,"errmsg":"deleted"}` | 成功时 `errmsg` 是 `deleted`。判断成功看 `errcode`，不要比较 `errmsg` |
| 第 ③ 步 `tag/get` | 返回里没有明细，再读一次标签核对。人和部门都打印，因为两者是分开的（38.4） |
| 第 ④ 步 `user/list_id` | 证明王五还在企业里。`ToHashSet()` 顺便去重，查找也快 |

## 38.6 第 2 步：判断全部成功还是部分成功

名单里放三种人：在标签里的 `wangwu`、不存在的 `nobody`、存在但本来就不在标签 1 里的 `lisi`，再加一个不存在的部门 99。

`Program.cs` 整个替换成：

```csharp
// Ch38Demo\Program.cs（第 2 步：判断是全部成功、部分成功还是全部失败）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 写入接口用通讯录同步的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ① wangwu 在标签 1 里；nobody 不存在；lisi 存在但本来就不在标签 1 里；部门 99 不存在
int tagId = 1;
string[] users = { "wangwu", "nobody", "lisi" };
int[] parties = { 99 };
var resp = await http.PostAsJsonAsync($"tag/deltagusers?access_token={token}",
    new { tagid = tagId, userlist = users, partylist = parties });
var r = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(r!.ToJsonString());

// ② 和第 37 章 37.6 一样分三步判断。全部无效时这里是 40031，不是 40070
if ((int)r["errcode"]! != 0)
{
    Console.WriteLine("全部失败：一个都没有去掉");
    return;
}

string[] badUsers = ((string?)r["invalidlist"] ?? "").Split('|', StringSplitOptions.RemoveEmptyEntries);
var badParties = r["invalidparty"]?.AsArray().Select(p => (int)p!).ToList() ?? new List<int>();

if (badUsers.Length == 0 && badParties.Count == 0)
{
    Console.WriteLine("全部成功");
    return;
}

var okUsers = users.Where(u => !badUsers.Contains(u, StringComparer.OrdinalIgnoreCase)).ToList();
Console.WriteLine("部分成功：");
Console.WriteLine($"  已处理 {okUsers.Count} 人：{string.Join(", ", okUsers)}");
Console.WriteLine($"  无效的账号 {badUsers.Length} 个：{string.Join(", ", badUsers)}");
Console.WriteLine($"  无效的部门 {badParties.Count} 个：{string.Join(", ", badParties)}");
```

### 运行结果：部分成功（模拟接口实测）

```
{"errcode":0,"errmsg":"deleted","invalidlist":"nobody","invalidparty":[99]}
部分成功：
  已处理 2 人：wangwu, lisi
  无效的账号 1 个：nobody
  无效的部门 1 个：99
```

判断代码和第 37 章 37.6 完全一样。`nobody` 和部门 99 被列为无效；王五被去掉了。

李四不在 `invalidlist` 里：模拟接口把「非法」理解为「企业里不存在」，李四存在，只是本来就不在标签里，就当作没事。⚠️ 文档只写了「非法」，没写本来不在标签里的人算不算非法，真实服务器未核实。所以输出写的是「已处理」，不是「已去掉」。

### 运行结果：全部无效（模拟接口实测）

把名单改成 `{ "nobody" }`，部门仍是 `{ 99 }`：

```
{"errcode":40031,"errmsg":"all list invalid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40031"}
全部失败：一个都没有去掉
```

是 40031，不是第 37 章的 40070。程序只判断「不是 0」，所以不用改。⚠️ 真实服务器未实测。

## 38.7 改坏一处试试

### 改坏 1：tagid 写成不存在的值

把第 1 步的 `int tagId = 1;` 改成 `99`。运行结果（模拟接口实测）：

```
{"errcode":40068,"errmsg":"invalid tagid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40068"}
```

标签被第 34 章删掉以后再去标签成员，就是这个错误。⚠️ 真实服务器未实测。

### 改坏 2：access_token 拼错

把网址里的 `access_token=` 写成 `acess_token=`。真实服务器的返回（用 curl 实测）：

```
{"errcode":41001,"errmsg":"access_token missing, hint: [1797438891183700407275005], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=41001","invalidparty":[]}
```

和第 37 章一样，出错时也带着空的 `invalidparty`。第 2 步先判断 `errcode`，再按值看无效列表，这个返回会被判为「全部失败」。

### 改坏 3：想去掉赵六，只去掉了部门

第 1 步改成针对标签 2：`tagId` 改成 2，账号改成 `zhaoliu`，请求体改成只传部门 `new { tagid = tagId, partylist = new[] { 3 } }`。运行结果（模拟接口实测）：

```
{"errcode":0,"errmsg":"deleted"}
标签 2 现在的成员：zhaoliu
标签 2 现在的部门：
zhaoliu：还在企业里
```

部门 3 去掉了，赵六还在标签 2 的成员里，因为他是单独加的（38.4）。反过来只传 `userlist: ["zhaoliu"]`，结果是成员空了、部门 3 还在（模拟接口实测）：

```
{"errcode":0,"errmsg":"deleted"}
标签 2 现在的成员：
标签 2 现在的部门：3
zhaoliu：还在企业里
```

## 38.8 出错了怎么办

| errcode | errmsg（开头部分） | 原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40014 | invalid access_token | access_token 不对 | 重新调 `gettoken` | ✅ 真实服务器 |
| 41001 | access_token missing | 网址里没有 `access_token` | 检查拼写 | ✅ 真实服务器 |
| 0 + invalidlist | | 部分账号无效 | 按 38.6 列出来核对 | 模拟接口；⚠️ 真实服务器未实测 |
| 40031 | all list invalid | 账号和部门**全部**无效 | 核对名单 | 模拟接口；⚠️ 真实服务器未实测 |
| 40068 | invalid tagid | 标签不存在 | 第 35 章重新查 tagid | 模拟接口；⚠️ 真实服务器未实测 |
| 40035 | ⚠️ 未核实 | 两个列表都为空、超过上限、写成了字符串（第 37 章 37.3） | 改成数组；分批 | 模拟接口；⚠️ 真实服务器未实测 |
| 60011 或 81011 | ⚠️ 未核实 | 标签不是这个应用建的（第 37 章 37.2） | 用通讯录同步的 Secret | ⚠️ 未实测 |
| 60020 | not allow to access from your ip | IP 不在企业可信IP里 | 第 4 章 | ⚠️ 未实测 |

真实服务器的 40014 是用 curl 带假 token 实测的：

```
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797438890253801721825040], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
```

---

## 🧱 类比

| 企业微信 | SQL Server |
|---|---|
| `tag/deltagusers` 的 `userlist` | `DELETE FROM TagUser WHERE TagId = 1 AND UserId IN ('wangwu')` |
| `tag/deltagusers` 的 `partylist` | `DELETE FROM TagDept WHERE TagId = 1 AND DeptId IN (2)` |
| 成员本身不受影响 | `Employee` 表一行没动 |
| 第 20 章 `user/delete` | `DELETE FROM Employee WHERE UserId = 'wangwu'`，再由级联删除清掉 `TagUser` 里他的行 |

`DELETE … WHERE UserId IN (…)` 遇到本来就没有的行，只是影响 0 行，不报错。模拟接口对「存在但不在标签里」的人也这样处理，真实服务器未核实（38.6）。

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 程序说去掉了，有人还在标签里 | 部分成功，只看了 `errcode` | 按值检查 `invalidlist`、`invalidparty`（38.6） |
| 去掉了部门，部门里单独加的人还在标签里 | 人和部门分开存，去掉一样不影响另一样 | 两样都检查（38.4） |
| 从 `userlist` 去掉了他，他还能收到按标签发的通知 | 他所在的部门还在 `partylist` 里（是否算标签成员 ⚠️ 未核实） | 看 `partylist`，人工决定 |
| 程序按 40070 判断「全部无效」，去标签时没识别出来 | 去标签全部无效是 40031 | 只判断 `errcode != 0` |
| 想清空标签，结果把标签删了 | 用了第 34 章的 `tag/delete` | 清空成员用本章接口（练习 1），标签本身保留 |
| 为了去掉标签把成员删了 | 把「去标签」理解成了删除 | 本章接口只解除关系；删除成员不能恢复 |

## 🎯 动手练习

### 练习 1：清空一个标签，标签本身保留

读出标签 2 现有的全部成员和部门，一次全部去掉；再核对标签里空了，而且标签还在 `tag/list` 里。

**验收标准**：

- 输出清空前的成员和部门：`成员 1 个 [zhaoliu]，部门 1 个 [3]`；
- 清空后输出 `成员 0 个，部门 0 个`；
- 最后一行 `标签 2 还在标签列表里：是`。

### 练习 2：把一个人从他直接所在的全部标签里去掉

赵六要离职交接，先把他从所有标签里去掉（不删除他本人）。用第 35 章的 `tag/list` 取全部标签，逐个 `tag/get`，`userlist` 里有他就去掉；如果这个标签里还有部门，提醒一下。

**验收标准**：

- 每个处理过的标签一行：`标签 N（名称）：已去掉`；
- 标签里有部门时，下一行给出提醒；
- 最后一行 `共从 N 个标签中去掉了 zhaoliu`，示例企业里 N 是 1。

卡住了看文末参考答案。

## 📌 一句话总结

`deltagusers` 只解除人和标签的关系；人和部门分开去，部分无效同样要看 invalidlist。

## 下一章

成员、部门、标签的单个操作到这里讲完了。第五部分开始批量处理，第一步是读入人事部门给的表格：第 39 章讲 [用 C# 读取 Excel](ch39-read-excel.md)。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：先用 `tag/get` 读出现有的 `userlist` 和 `partylist`，原样传给 `deltagusers`。两个列表都空时不能调（接口要求不能同时为空），直接结束。

```csharp
// Ch38Demo\Program.cs（练习 1 参考答案：清空一个标签，标签本身保留）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 写入接口用通讯录同步的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ① 第 36 章：先读出标签里现有的人和部门
int tagId = 2;
var tag = await http.GetFromJsonAsync<JsonNode>($"tag/get?access_token={token}&tagid={tagId}");
if ((int)tag!["errcode"]! != 0) { Console.WriteLine(tag.ToJsonString()); return; }
var users = tag["userlist"]!.AsArray().Select(u => (string)u!["userid"]!).ToList();
var parties = tag["partylist"]!.AsArray().Select(p => (int)p!).ToList();
Console.WriteLine($"清空前：成员 {users.Count} 个 [{string.Join(", ", users)}]，部门 {parties.Count} 个 [{string.Join(", ", parties)}]");

// ② 两个列表都空时不用调（接口要求不能同时为空）
if (users.Count == 0 && parties.Count == 0) { Console.WriteLine("标签本来就是空的"); return; }

// ③ 人和部门一次传进去。2000 人以内的企业：userlist 超过 1000 时要像第 37 章练习 2 那样分批
var resp = await http.PostAsJsonAsync($"tag/deltagusers?access_token={token}",
    new { tagid = tagId, userlist = users, partylist = parties });
var r = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(r!.ToJsonString());
if ((int)r["errcode"]! != 0) return;

// ④ 核对：标签里空了，但标签还在 tag/list 里
var after = await http.GetFromJsonAsync<JsonNode>($"tag/get?access_token={token}&tagid={tagId}");
Console.WriteLine($"清空后：成员 {after!["userlist"]!.AsArray().Count} 个，部门 {after["partylist"]!.AsArray().Count} 个");
var list = await http.GetFromJsonAsync<JsonNode>($"tag/list?access_token={token}");
bool exists = list!["taglist"]!.AsArray().Any(t => (int)t!["tagid"]! == tagId);
Console.WriteLine($"标签 {tagId} 还在标签列表里：{(exists ? "是" : "否")}");
```

模拟接口实测输出：

```
清空前：成员 1 个 [zhaoliu]，部门 1 个 [3]
{"errcode":0,"errmsg":"deleted"}
清空后：成员 0 个，部门 0 个
标签 2 还在标签列表里：是
```

2000 人以内的企业，一个标签直接加的人可能超过 1000，这时 `userlist` 要像第 37 章练习 2 那样用 `Chunk(1000)` 分批。示例企业只有 1 个人，没有分批。

### 练习 2 参考答案

思路：标签和人之间没有「按人查标签」的接口，只能逐个读标签（第 36 章练习 2 的做法）。这里只关心账号，所以全程用通讯录同步的一个 token，`tag/get` 只取 `userid`。输出里的标签名来自 `tag/list`，通讯录同步的新 IP 能不能拿到标签名，和第 36 章 36.2 的姓名一样 ⚠️ 未核实，拿不到时这一处显示为空，不影响去标签。

```csharp
// Ch38Demo\Program.cs（练习 2 参考答案：把一个人从他直接所在的全部标签里去掉）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 写入接口用通讯录同步的 Secret；读标签时只取 ID

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

string userId = "zhaoliu";

// ① 第 35 章：取全部标签；第 36 章：逐个读，找出直接包含这个人的
var list = await http.GetFromJsonAsync<JsonNode>($"tag/list?access_token={token}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }

int removed = 0;
foreach (var t in list["taglist"]!.AsArray())
{
    int tagId = (int)t!["tagid"]!;
    var tag = await http.GetFromJsonAsync<JsonNode>($"tag/get?access_token={token}&tagid={tagId}");
    if ((int)tag!["errcode"]! != 0) { Console.WriteLine($"读标签 {tagId} 失败：{tag.ToJsonString()}"); continue; }
    if (!tag["userlist"]!.AsArray().Any(u => (string)u!["userid"]! == userId)) continue;

    // ② 从这个标签里去掉
    var resp = await http.PostAsJsonAsync($"tag/deltagusers?access_token={token}", new { tagid = tagId, userlist = new[] { userId } });
    var r = await resp.Content.ReadFromJsonAsync<JsonNode>();
    string bad = (string?)r!["invalidlist"] ?? "";
    bool ok = (int)r["errcode"]! == 0 && bad == "";
    if (ok) removed++;
    Console.WriteLine($"标签 {tagId}（{t["tagname"]}）：{(ok ? "已去掉" : "失败 " + r.ToJsonString())}");

    // ③ 去掉以后，这个标签里如果还有部门，提醒一下：他可能还通过部门被这个标签覆盖（38.4）
    var parties = tag["partylist"]!.AsArray().Select(p => (int)p!).ToList();
    if (parties.Count > 0)
        Console.WriteLine($"  注意：这个标签里还有部门 {string.Join("、", parties)}，如果 {userId} 在这些部门里，仍会被标签覆盖");
}
Console.WriteLine($"共从 {removed} 个标签中去掉了 {userId}");
```

模拟接口实测输出：

```
标签 2（华东区项目组）：已去掉
  注意：这个标签里还有部门 3，如果 zhaoliu 在这些部门里，仍会被标签覆盖
共从 1 个标签中去掉了 zhaoliu
```

赵六在部门 3 里，所以这条提醒是实际有效的。要不要把部门 3 也从标签 2 去掉，会影响王五，要人工决定。程序只提醒，不自动去掉部门。

判断「去掉成功」用的是 `errcode == 0` 且 `invalidlist` 为空：这里只传了一个账号，有内容就说明他无效。
