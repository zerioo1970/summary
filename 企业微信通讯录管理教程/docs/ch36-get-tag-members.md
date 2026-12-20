# 第 36 章 查看标签里有哪些人

## 这一章解决什么问题

第 35 章列出了企业里的全部标签，拿到了每个标签的 tagid。可是「管理层」这个标签里现在到底有谁？给标签加人、减人之前，也要先看一眼现状。这一章用 `tag/get` 接口，按 tagid 读出标签名、标签里的成员和部门，并讲清楚一件容易误会的事：**标签里加了部门，部门里的人不会出现在成员列表里**。

## 开始之前

- 前面几章你已经会了：
  - 第 32 章：标签是什么，标签和部门有什么不同，标签接口用哪个 Secret；
  - 第 35 章：用 `tag/list` 列出全部标签，按名称找到 tagid。本章直接用第 35 章查到的 tagid；
  - 第 14 章：读详情用**自建应用**的 Secret，应用只能读到**可见范围**里的人；
  - 第 13 章：用 `user/list_id` 取全部「人-部门」记录。本章练习 1 会接着用它。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：45 分钟。

本章的新概念只有一个：**标签里的部门**（标签可以直接放进整个部门，返回时只给部门 ID）。

---

## 36.1 这个接口是做什么的

**白话定义**：`tag/get`（获取标签成员）按 tagid 返回一个标签的名称、直接加进标签的成员（账号和姓名）、加进标签的部门（部门 ID）。一次读一个标签。

**用在什么场景**：

| 场景 | 怎么用 |
|---|---|
| 看「管理层」标签里现在有谁 | 读一次，输出 `userlist` |
| 给标签加人、减人之后核对结果 | 第 37、38 章改完以后再读一次 |
| 按标签发通知前，确认会通知到哪些人 | 读出成员和部门，再把部门里的人展开（本章练习 1） |
| 查一个人身上有哪些标签 | 逐个读全部标签，看他在不在里面（本章练习 2） |

**什么时候不该用它**：

| 情况 | 应该用什么 |
|---|---|
| 只想知道有哪些标签、tagid 是多少 | 第 35 章的 `tag/list` |
| 想要标签成员的手机号、职务 | `tag/get` 只给账号和姓名，详情要拿账号调第 14 章的 `user/get` |
| 标签有几万个成员，想一次导出 | 第 48 章的异步导出 |

## 36.2 原理：用哪个 Secret 读标签

第 14、26 章说过，2022 年 8 月以后，「通讯录同步」的 Secret 从新加的可信 IP 调用时，停用了读取成员、读取部门详情等 8 个查询接口。那 `tag/get` 呢？我核对了两份文档：

| 文档 | 说了什么（已转述） |
|---|---|
| [获取标签成员](https://developer.work.weixin.qq.com/document/path/90213) | 权限「无限制」，但返回的列表只包含应用可见范围里的成员。`name` 字段只对代开发应用、第三方应用有限制 |
| [通讯录同步接口调整](https://developer.work.weixin.qq.com/document/path/96079) | 停用名单里**没有** `tag/get`；但开头的总述说，通过通讯录同步调用接口时，不再返回 ID 以外的信息，**包括姓名** |

两份文档合起来，结论是：

![tag/get 用两种 Secret 调，能拿到什么](images/ch36-02-用哪个Secret读标签.png)

- 用通讯录同步的 Secret 调 `tag/get` 是可以的，`userid` 一定有；
- 但 `userlist` 里的 `name` 会不会返回，文档前后两处说法对不上，⚠️ 未核实（沙箱里没有真实企业）；
- 用自建应用的 Secret 调，`name` 有，但**只能看到可见范围里的人**，范围外的人不报错，直接不出现。

所以本章的做法和第 14 章一致：要显示姓名，用**自建应用**的 Secret，可见范围设成根部门（设置方法见[第 4A 章](ch04A-app-secret.md)，⚠️ 后台操作未实机验证）。第 37、38 章加人、减人用通讯录同步的 Secret，改完后用同一个 token 调 `tag/get` 核对，只取 `userid`。

```mermaid
graph TB
    A["要调 tag/get"] --> B{"需要成员姓名吗？"}
    B -- 要 --> C["用自建应用的Secret<br/>可见范围设成根部门"]
    B -- "只要账号" --> D["通讯录同步的Secret<br/>也可以，只取userid"]
    C --> E["name 取不到时<br/>程序也不能出错"]
    D --> E
```

不管用哪个，代码里取 `name` 都按「可能没有」来写（36.6 的 `?? "（没有返回姓名）"`）。

## 36.3 接口的原始格式

### 请求

```
GET https://qyapi.weixin.qq.com/cgi-bin/tag/get?access_token=ACCESS_TOKEN&tagid=TAGID
```

| 参数 | 位置 | 必填 | 说明 |
|---|---|---|---|
| access_token | 网址 | 是 | 调用凭证。用哪个 Secret 换，见 36.2 |
| tagid | 网址 | 是 | 标签 ID，用第 35 章的 `tag/list` 查 |

**权限**：文档写「无限制」，但返回的成员只包含应用可见范围里的人。

### 返回

```json
{
  "errcode": 0,
  "errmsg": "ok",
  "tagname": "华东区项目组",
  "userlist": [
    { "userid": "zhaoliu", "name": "赵六" }
  ],
  "partylist": [3]
}
```

这是示例企业里标签 2 的数据，格式和官方文档的返回示例一致。

| 字段 | 类型 | 说明 |
|---|---|---|
| errcode | 数字 | 0 表示成功 |
| errmsg | 字符串 | 成功时是 `ok` |
| tagname | 字符串 | 标签名 |
| userlist | 对象数组 | **直接**加进标签的成员，每一项有下面两个字段 |
| userlist[].userid | 字符串 | 成员账号 |
| userlist[].name | 字符串 | 成员姓名。代开发应用要管理员授权才返回，第三方应用不返回；通讯录同步的情况见 36.2 |
| partylist | 数字数组 | 加进标签的部门 ID。**只有 ID** |

格式依据官方文档 [获取标签成员](https://developer.work.weixin.qq.com/document/path/90213)（内容已转述）。

注意 `userlist` 和 `partylist` 的形状不一样：

| 字段 | 每一项是 | 取值写法 |
|---|---|---|
| userlist | 对象 `{"userid":…, "name":…}` | `u!["userid"]` |
| partylist | 数字 `3` | `(int)p!` |

## 36.4 原理：标签里的部门

在管理后台给标签加成员时，可以加人，也可以直接加一个部门。示例企业的标签 2「华东区项目组」就是这样：直接加了赵六，还加了部门 3 华东区。

`tag/get` **原样返回你加进去的东西**：人在 `userlist`，部门在 `partylist`。部门 3 里的王五**不会**出现在 `userlist` 里。

![标签 2：tag/get 只返回加进去的东西](images/ch36-01-标签里的人和部门.png)

这就带来一个问题：部门里的人算不算这个标签的成员？

| 问题 | 文档怎么说 |
|---|---|
| `tag/get` 会不会把部门展开成人 | 不会。返回示例里 `userlist` 和 `partylist` 是分开的，模拟接口按此实现 |
| 部门的直属成员算不算标签成员 | 文档 90213 没有说明。从「标签里能放部门」这个设计看，用途就是一次覆盖整个部门，⚠️ 未核实 |
| 子部门（部门 4）里的人算不算 | 文档没有说明，⚠️ 未核实 |

所以本书的做法是：**`userlist` 是「直接加的人」，不是「标签覆盖到的全部人」**。要知道覆盖到哪些人，自己把 `partylist` 里的部门展开：用第 13 章的 `user/list_id` 找出这些部门的直属成员，再和 `userlist` 合并去重（练习 1）。子部门要不要算，按你们公司的用法决定。

去重是必须的：赵六既是直接加的，又在部门 3 里，不去重就数了两次。这和第 13 章一个人在多个部门是同一个道理。

## 36.5 第 1 步：读一个标签，先看原始 JSON

### 建项目

新建控制台项目 `Ch36Demo`，步骤和第 13 章 13.5 一样。⚠️ VS 界面操作未实机验证。

```
PS D:\wecom-study> dotnet new console -n Ch36Demo
```

### 代码

`Program.cs` 整个替换成下面的代码，换成你的企业 ID 和**自建应用**的 Secret，`tagId` 换成第 35 章查到的值：

```csharp
// Ch36Demo\Program.cs（第 1 步：读一个标签，先看原始 JSON）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 要看到成员姓名，用自建应用的 Secret，见 36.2

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② tag/get 是 GET 请求，标签 ID 放在网址里。tagid 怎么查，见第 35 章
int tagId = 2;
var json = await http.GetFromJsonAsync<JsonNode>($"tag/get?access_token={token}&tagid={tagId}");

// ③ 先原样打印
Console.WriteLine(json!.ToJsonString());
```

### 运行

```
PS D:\wecom-study\Ch36Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
{"errcode":0,"errmsg":"ok","tagname":"\u534E\u4E1C\u533A\u9879\u76EE\u7EC4","userlist":[{"userid":"zhaoliu","name":"\u8D75\u516D"}],"partylist":[3]}
```

⚠️ 真实企业的成功输出未实机验证。

`\u534E\u4E1C…` 是「华东区项目组」，`\u8D75\u516D` 是「赵六」。`ToJsonString()` 默认把中文写成 `\u` 编码，按字段取出来就是正常的中文。

## 36.6 第 2 步：取出标签名、成员、部门

`Program.cs` 整个替换成：

```csharp
// Ch36Demo\Program.cs（第 2 步：取出标签名、成员、部门）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 要看到成员姓名，用自建应用的 Secret，见 36.2

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

int tagId = 2;
var json = await http.GetFromJsonAsync<JsonNode>($"tag/get?access_token={token}&tagid={tagId}");
if ((int)json!["errcode"]! != 0) { Console.WriteLine(json.ToJsonString()); return; }

Console.WriteLine($"标签：{json["tagname"]}（tagid={tagId}）");

// ① userlist 是对象数组，每一项有 userid 和 name。name 可能不返回（36.2），所以用 ?? 兜底
var users = json["userlist"]!.AsArray();
Console.WriteLine($"直接加进标签的成员 {users.Count} 人：");
foreach (var u in users)
{
    string name = (string?)u!["name"] ?? "（没有返回姓名）";
    Console.WriteLine($"  {u["userid"]}\t{name}");
}

// ② partylist 是部门 ID 的数字数组。tag/get 不会把部门里的人展开到 userlist 里（36.4）
var parties = json["partylist"]!.AsArray();
Console.WriteLine($"加进标签的部门 {parties.Count} 个：{string.Join("、", parties.Select(p => (int)p!))}");
```

### 运行结果（模拟接口实测）

```
标签：华东区项目组（tagid=2）
直接加进标签的成员 1 人：
  zhaoliu	赵六
加进标签的部门 1 个：3
```

注意输出写的是「直接加进标签的成员 1 人」。如果把部门 3 的直属成员也算上，标签覆盖赵六和王五两个人（36.4，部门成员算不算标签成员 ⚠️ 未核实），这一步只输出接口原样给的东西。

### 拆解

| 代码 | 作用 |
|---|---|
| `json["userlist"]!.AsArray()` | `userlist` 是数组，每一项是对象 |
| `(string?)u!["name"] ?? "（没有返回姓名）"` | `name` 不返回时 `u["name"]` 是 `null`，`??` 换成说明文字 |
| `parties.Select(p => (int)p!)` | `partylist` 的每一项直接是数字，转成 `int`。不能当字符串取（36.7 改坏 3） |

### 用通讯录同步的 Secret 读，可能是这样

36.2 说过，通讯录同步的新 IP 调 `tag/get` 会不会返回 `name`，未核实。模拟接口可以模拟「不返回 `name`」（环境变量 `MOCK_TAG_NO_NAME=1`）。第 1 步的原始 JSON 变成（模拟接口实测）：

```
{"errcode":0,"errmsg":"ok","tagname":"\u534E\u4E1C\u533A\u9879\u76EE\u7EC4","userlist":[{"userid":"zhaoliu"}],"partylist":[3]}
```

第 2 步的程序照常运行（模拟接口实测）：

```
标签：华东区项目组（tagid=2）
直接加进标签的成员 1 人：
  zhaoliu	（没有返回姓名）
加进标签的部门 1 个：3
```

⚠️ 这是模拟的情况，不代表真实服务器一定这样返回。真实服务器上 `tagname` 会不会也不返回，同样未核实。

## 36.7 改坏一处试试

### 改坏 1：tagid 写成不存在的值

把 `int tagId = 2;` 改成 `int tagId = 99;`。运行结果（模拟接口实测）：

```
{"errcode":40068,"errmsg":"invalid tagid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40068"}
```

40068 在官方全局错误码里是「不合法的标签ID」：标签 ID 没有指定，或者指定的标签不存在。标签被别人在后台删掉以后，程序里写死的 tagid 就会报这个错，所以 tagid 最好每次用第 35 章的方法按名称查。⚠️ 真实服务器的 40068 未实测（需要真实企业）。改回 2。

### 改坏 2：access_token 拼错

把网址里的 `access_token=` 写成 `acess_token=`。真实服务器的返回（用 curl 实测）：

```
{"errcode":41001,"errmsg":"access_token missing, hint: [1797438887022872800916946], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=41001","userlist":[],"partylist":[]}
```

出错的返回里**带着空的 `userlist` 和 `partylist`**，和第 13、14 章一样。如果不判断 `errcode` 直接取，程序会输出「直接加进标签的成员 0 人」，看起来像标签是空的（按这个返回推算；模拟接口的出错返回不带空数组，所以没有在程序里实测）。

### 改坏 3：把部门 ID 当字符串取

把 `parties.Select(p => (int)p!)` 改成 `parties.Select(p => (string)p!)`。运行结果（模拟接口实测）：

```
标签：华东区项目组（tagid=2）
直接加进标签的成员 1 人：
  zhaoliu	赵六
Unhandled exception. System.InvalidOperationException: An element of type 'Number' cannot be converted to a 'System.String'.
```

`partylist` 里是 JSON 数字 `3`，不是字符串 `"3"`。`JsonNode` 不会帮你转。改回 `(int)`。

## 36.8 出错了怎么办

| errcode | errmsg（开头部分） | 原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40013 | invalid corpid | 企业 ID 填错 | 复制后台「我的企业」里的企业 ID | ✅ 真实服务器 |
| 41001 | access_token missing | 网址里没有 `access_token` | 检查拼写 | ✅ 真实服务器 |
| 40014 | invalid access_token | access_token 不对 | 重新调 `gettoken` | ✅ 真实服务器 |
| 40068 | invalid tagid | tagid 不存在或没写 | 用第 35 章按名称重新查 tagid | 模拟接口；真实服务器 ⚠️ 未实测 |
| 41017 | ⚠️ 未核实 | 全局错误码里有「缺少tagid参数」。网址里不带 `tagid` 时返回 40068 还是 41017，文档没写 | 检查 `&tagid=` | ⚠️ 未实测 |
| 60020 | not allow to access from your ip | 公网 IP 不在自建应用的企业可信IP里 | 在自建应用详情页添加 | ⚠️ 未实测 |
| 不报错 | | 标签里明明有人，`userlist` 里却没有 | 这些人不在自建应用的可见范围里。可见范围设成根部门 | ⚠️ 未实测，依据文档 90213 的权限说明 |

用假 access_token 调 `tag/get` 时，不带 `tagid` 也是先报 40014（✅ 真实服务器实测），服务器先检查凭证，所以 40068、41017 要真实企业才能看到。

错误码的含义依据官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)（内容已转述）。

---

## 🧱 类比

把标签想成数据库里的两张关联表：

| 企业微信 | SQL Server |
|---|---|
| `userlist` | `SELECT UserId FROM TagUser WHERE TagId = 2` |
| `partylist` | `SELECT DeptId FROM TagDept WHERE TagId = 2` |
| 标签覆盖到的全部人（练习 1） | `SELECT UserId FROM TagUser WHERE TagId = 2 UNION SELECT ed.UserId FROM TagDept td JOIN EmployeeDept ed ON ed.DeptId = td.DeptId WHERE td.TagId = 2` |

`tag/get` 只把两张表各自查一遍给你，`UNION` 要你自己在 C# 里做。`UNION` 本身会去重，C# 里对应 `Concat(...).Distinct()`。

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 按 `userlist` 发通知，部门里的人漏了 | `userlist` 只有直接加的人，部门在 `partylist` 里 | 把 `partylist` 的部门展开（练习 1） |
| 后台标签里有 10 个人，程序只读到 6 个 | 用自建应用读，有 4 个人不在应用的可见范围里，接口不报错 | 可见范围设成根部门 |
| 姓名一列全是空的 | 用了通讯录同步的 Secret，`name` 可能不返回（36.2，未核实） | 要姓名就用自建应用的 Secret；代码里 `name` 用 `??` 兜底 |
| 输出「标签里 0 人」，其实调用出错了 | 出错的返回里也带空数组（36.7 改坏 2） | 先判断 `errcode` |
| 同一个人数了两次 | 他既是直接加的，又在加进来的部门里 | 合并后 `Distinct()` |

## 🎯 动手练习

### 练习 1：列出标签覆盖到的全部人

读标签 2，把直接加的人和 `partylist` 里部门的**直属成员**合并、去重，每人一行，注明是「直接」还是「通过部门」。

**验收标准**：

- 第一行输出直接加的人数和通过部门找到的人数；
- 示例企业里合并后共 2 人：赵六（直接+通过部门）、王五（通过部门）；
- 赵六只出现一次。

提示：部门成员用第 13 章的 `user/list_id` 找，它只能用通讯录同步的 Secret，所以程序里要取两个 access_token。

### 练习 2：查一个人在哪些标签里

输入账号 `zhaoliu`，用第 35 章的 `tag/list` 取全部标签，逐个 `tag/get`，列出他所在的标签，注明是直接加入还是通过他所在的部门。

**验收标准**：

- 每个标签一行，格式 `标签名（tagid=N）：直接加入` 或 `通过部门 N`，两者都有时都写；
- 示例企业里只输出「华东区项目组」一行，两种方式都有；
- 最后一行 `共 N 个标签`。

卡住了看文末参考答案。

## 📌 一句话总结

`tag/get` 返回直接加的人和加进来的部门，部门里的人要自己展开。

## 下一章

看清了标签里有谁，下一步是往里加人。第 37 章讲 [给成员加标签](ch37-add-tag-members.md)，重点是部分成员无效时怎样判断成功了没有。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：`tag/get` 拿到直接加的人和部门 ID；`user/list_id` 的每条记录是「一个人在一个部门」，挑出部门在 `partylist` 里的记录，就是这些部门的直属成员。两份名单合并去重。

```csharp
// Ch36Demo\Program.cs（练习 1 参考答案：列出标签覆盖到的全部人）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string appSecret = "自建应用的Secret";       // tag/get 用它（36.2）
string syncSecret = "通讯录同步的Secret";    // user/list_id 只能用它（第 13 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ① 读标签：直接加进来的人 + 加进来的部门
int tagId = 2;
var tag = await http.GetFromJsonAsync<JsonNode>($"tag/get?access_token={appToken}&tagid={tagId}");
if ((int)tag!["errcode"]! != 0) { Console.WriteLine(tag.ToJsonString()); return; }
var direct = tag["userlist"]!.AsArray().Select(u => (string)u!["userid"]!).ToList();
var parties = tag["partylist"]!.AsArray().Select(p => (int)p!).ToList();

// ② 第 13 章：取全部「人-部门」记录，挑出部门在 partylist 里的（只算部门的直属成员）
var resp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }
var viaDept = page["dept_user"]!.AsArray()
    .Where(x => parties.Contains((int)x!["department"]!))
    .Select(x => (string)x!["userid"]!)
    .Distinct().ToList();

// ③ 合并、去重：同一个人可能既是直接加的，又在加进来的部门里
var all = direct.Concat(viaDept).Distinct().ToList();
Console.WriteLine($"标签 {tag["tagname"]}：直接 {direct.Count} 人，部门 {string.Join("、", parties)} 的直属成员 {viaDept.Count} 人");
Console.WriteLine($"合并去重后共 {all.Count} 人：");
foreach (var id in all)
{
    var from = new List<string>();
    if (direct.Contains(id)) from.Add("直接");
    if (viaDept.Contains(id)) from.Add("通过部门");
    Console.WriteLine($"  {id}\t{string.Join("+", from)}");
}
```

模拟接口实测输出：

```
标签 华东区项目组：直接 1 人，部门 3 的直属成员 2 人
合并去重后共 2 人：
  zhaoliu	直接+通过部门
  wangwu	通过部门
```

赵六还在部门 4（华东区下面的销售部），这个程序只看 `partylist` 里的部门本身，不看子部门。子部门要不要算，⚠️ 文档没有说明。要算的话，先用第 25 章的 `department/simplelist?id=3` 取部门 3 和它下面的全部部门 ID，再按这些 ID 挑记录。

### 练习 2 参考答案

思路：先用 `user/get` 读出这个人所在的部门；再逐个读标签，看 `userlist` 里有没有他，`partylist` 和他的部门有没有交集。三个接口都用自建应用的 Secret（文档 90216 写明自建应用可以获取全部标签列表）。

```csharp
// Ch36Demo\Program.cs（练习 2 参考答案：查一个人在哪些标签里）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // tag/list、tag/get、user/get 都用自建应用的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ① 第 14 章：读这个人所在的部门
string userId = "zhaoliu";
var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={token}&userid={userId}");
if ((int)user!["errcode"]! != 0) { Console.WriteLine(user.ToJsonString()); return; }
var myDepts = user["department"]!.AsArray().Select(d => (int)d!).ToList();

// ② 第 35 章：取全部标签
var list = await http.GetFromJsonAsync<JsonNode>($"tag/list?access_token={token}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }

// ③ 逐个读标签，看这个人是直接在里面，还是他的部门在里面
Console.WriteLine($"{userId}（{user["name"]}），所在部门 {string.Join("、", myDepts)}");
int found = 0;
foreach (var t in list["taglist"]!.AsArray())
{
    int tagId = (int)t!["tagid"]!;
    var tag = await http.GetFromJsonAsync<JsonNode>($"tag/get?access_token={token}&tagid={tagId}");
    if ((int)tag!["errcode"]! != 0) { Console.WriteLine($"读标签 {tagId} 失败：{tag.ToJsonString()}"); continue; }

    bool isDirect = tag["userlist"]!.AsArray().Any(u => (string)u!["userid"]! == userId);
    var hitDepts = tag["partylist"]!.AsArray().Select(p => (int)p!).Intersect(myDepts).ToList();
    if (!isDirect && hitDepts.Count == 0) continue;

    found++;
    var how = new List<string>();
    if (isDirect) how.Add("直接加入");
    if (hitDepts.Count > 0) how.Add($"通过部门 {string.Join("、", hitDepts)}");
    Console.WriteLine($"  {t["tagname"]}（tagid={tagId}）：{string.Join("，", how)}");
}
Console.WriteLine($"共 {found} 个标签");
```

模拟接口实测输出：

```
zhaoliu（赵六），所在部门 3、4
  华东区项目组（tagid=2）：直接加入，通过部门 3
共 1 个标签
```

企业微信没有「按人查标签」的接口，只能这样逐个读。标签不多时（几十个）很快；标签上千时，每次都全读一遍比较慢，可以把结果存起来复用。
