# 第 13 章 读取全部成员的账号

## 这一章解决什么问题

你要给全公司的人批量做一件事，比如逐个读取详细信息、核对手机号、批量加标签，第一步都是要知道「企业里到底有哪些人」。这一章用 `user/list_id` 接口，一次把企业里所有成员的账号（userid）取回来。

## 开始之前

- 前面几章你已经会了：
  - 第 3、4 章：取得**通讯录同步 Secret**，把电脑的公网 IP 加进**企业可信IP**；
  - 第 5 章：调 `gettoken` 拿 access_token；
  - 第 6、7 章：用 `GetFromJsonAsync`、`PostAsJsonAsync` 发请求，用 `JsonNode` 按字段名取值；
  - 第 9 章：判断 `errcode` 是不是 0。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：45 分钟。

本章的新概念只有一个：**去重**。

---

## 13.1 这个接口是做什么的

**白话定义**：`user/list_id`（获取成员ID列表）返回企业里每个成员的账号，以及这个人在哪个部门。它只给账号和部门号，**不给姓名、手机号**这些信息。

**用在什么场景**：

| 场景 | 为什么要先拿账号列表 |
|---|---|
| 导出全公司员工的姓名和手机号 | 先拿到所有账号，再用第 14 章的 `user/get`（自建应用的 Secret）逐个读详情，第 27 章把它们串起来 |
| 核对企业微信和公司人事系统是不是一致 | 拿到企业微信的全部账号，和人事系统的员工编号对比，找出多的和少的 |
| 统计每个部门有多少人 | 返回里本来就有部门号，按部门分组就能数出来（本章练习 1） |

**什么时候不该用它**：

| 情况 | 应该用什么 |
|---|---|
| 你已经知道账号，只想看这一个人的信息 | 直接用第 14 章的 `user/get`，不用把全公司的人都取一遍 |
| 你只知道手机号，想查账号 | 用第 15 章的 `user/getuserid` |
| 你要的是姓名、部门名称 | 这个接口给不了，要配合 `user/get`（第 14 章）和 `department/get`（第 26 章） |

## 13.2 为什么不用 user/list

企业微信还有一个 `user/list`（获取部门成员详情）接口，按部门一次返回成员的姓名、手机号等详细信息，看起来更方便。但企业微信官方文档写明：**从 2022 年 8 月 15 日起，「通讯录同步」里新增的 IP 不能再调用 `user/list`**，官方让改用「获取成员ID列表」（就是本章的 `user/list_id`）和「获取部门ID列表」（第 25 章）来取 userid 和部门 ID（来源：[获取部门成员详情](https://developer.work.weixin.qq.com/document/path/90201)，内容已转述）。

也就是说，你现在新配置的服务器 IP 基本只能走这条路：**先用 `user/list_id` 拿账号，再按需读详情**。读详情的 `user/get` 对通讯录同步 Secret 的新 IP 同样停用了，要换成自建应用的 Secret（官方文档 [96079](https://developer.work.weixin.qq.com/document/path/96079)，第 14 章细讲）。本章的 `user/list_id` 只能用通讯录同步的 Secret。

## 13.3 接口的原始格式

### 请求

```
POST https://qyapi.weixin.qq.com/cgi-bin/user/list_id?access_token=ACCESS_TOKEN
```

请求体（JSON）：

```json
{
  "limit": 10000
}
```

| 参数 | 位置 | 必填 | 说明 |
|---|---|---|---|
| access_token | 网址 | 是 | 第 5 章取得的调用凭证 |
| limit | 请求体 | 否 | 一次最多返回多少条记录，取值 1 ~ 10000。本教程固定填 10000 |
| cursor | 请求体 | 否 | 分页游标，取第二页以后才用。记录不超过 10000 条时用不到，本教程不用 |

**权限**：只能用「通讯录同步」的 Secret 换来的 access_token 调用。用某个自建应用的 Secret 不行。

### 返回

```json
{
  "errcode": 0,
  "errmsg": "ok",
  "next_cursor": "",
  "dept_user": [
    { "userid": "zhangsan", "department": 1 },
    { "userid": "zhangsan", "department": 2 },
    { "userid": "lisi", "department": 2 }
  ]
}
```

| 字段 | 类型 | 说明 |
|---|---|---|
| errcode | 数字 | 0 表示成功，其他值表示出错（第 9 章） |
| errmsg | 字符串 | 错误说明，成功时是 `ok` |
| next_cursor | 字符串 | 为空表示记录已经全部返回；不为空表示还有记录没返回 |
| dept_user | 数组 | 「成员-部门」关系列表，每一项有两个字段 |
| dept_user[].userid | 字符串 | 成员账号 |
| dept_user[].department | 数字 | 这个成员所在的一个部门的 ID |

格式依据官方文档 [获取成员ID列表](https://developer.work.weixin.qq.com/document/path/96067)。

### 为什么一次就能取完

`limit` 限制的是**记录条数**，不是人数。一个人在几个部门就有几条记录（见 13.4）。按 2000 人估算：

| 每人平均在几个部门 | 记录条数 | 一次能不能取完 |
|---|---|---|
| 1 个 | 2000 条 | 能 |
| 2 个 | 4000 条 | 能 |
| 5 个 | 10000 条 | 刚好能 |

所以 2000 人以内的企业，`limit` 填 10000，一次请求就能把全部记录取回来，不需要分页。为了防止将来企业变大后悄悄少取人，第 2 步的代码会检查 `next_cursor`，不为空就给出提示。

## 13.4 原理：返回的是「人-部门」关系，不是人

注意返回示例里 `zhangsan` 出现了两次。`dept_user` 的每一项不是「一个人」，而是「**一个人在一个部门**」。企业微信允许一个人同时属于几个部门，比如某人既在销售部，又兼做华东区的工作，这个人就有两条记录。

![一个人在几个部门，dept_user 里就有几条记录](images/ch13-01-一个人多个部门.png)

所以想知道「有哪些人」，取出所有 userid 以后要**去重**（deduplicate，相同的值只留一个）。图里 7 条记录去重后是 5 个人。

不去重会有两个后果：

| 后果 | 例子 |
|---|---|
| 人数算错 | 图里 5 个人算成 7 个 |
| 同一个人被处理两次 | 拿这个列表逐个读详情、加标签、发通知时，张三、赵六各被处理两次 |

如果你们公司每个人都只在一个部门，就不会有重复，去重也不会改变结果。但程序不能假设一定是这样，去重只需要一个 `Distinct()`。

## 13.5 第 1 步：先看看返回了什么

先写最简单的版本：调一次接口，把原始 JSON 打印出来。

### 建项目

在 VS 2026 里：

1. 菜单「文件」→「新建」→「项目」。
2. 搜索「控制台应用」，选 C# 的那一个，点「下一步」。
3. 项目名称填 `Ch13Demo`，位置选 `D:\wecom-study`，点「下一步」。
4. 框架选「.NET 10.0」，「不使用顶级语句」**不要勾**，点「创建」。

⚠️ 以上 VS 界面操作未实机验证（沙箱里没有 VS）。也可以用命令行建项目，效果一样：

```
PS D:\wecom-study> dotnet new console -n Ch13Demo
```

### 代码

把 `Program.cs` 的内容整个替换成下面的代码，再把前两行的企业 ID 和 Secret 换成你自己的：

```csharp
// Ch13Demo\Program.cs（第 1 步：先看看返回了什么）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 必须是「通讯录同步」的 Secret，应用的 Secret 不能调这个接口

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 调用 user/list_id：POST，请求体里写一次最多要多少条
var resp = await http.PostAsJsonAsync($"user/list_id?access_token={token}", new { limit = 10000 });
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();

// 先把原始 JSON 打印出来，看清企业微信到底返回了什么
Console.WriteLine(page!.ToJsonString());

// ③ errcode 不是 0 就是出错了，这时 dept_user 里没有可用的数据
if ((int)page["errcode"]! != 0) return;

// ④ dept_user 是一个数组，每一项是「一个人在一个部门」
foreach (var item in page["dept_user"]!.AsArray())
{
    Console.WriteLine($"{item!["userid"]}\t部门 {item["department"]}");
}
```

### 运行

在 VS 里按 `Ctrl+F5`（开始执行，不调试）。用命令行的话：

```
PS D:\wecom-study\Ch13Demo> dotnet run
```

### 运行结果

下面是在模拟接口上的实测输出。模拟接口按官方文档的格式返回数据，里面放了 5 个人：张三在部门 1 和 2，赵六在部门 3 和 4，其他人各在一个部门。

```
{"errcode":0,"errmsg":"ok","next_cursor":"","dept_user":[{"userid":"zhangsan","department":1},{"userid":"lisi","department":2},{"userid":"zhangsan","department":2},{"userid":"wangwu","department":3},{"userid":"zhaoliu","department":3},{"userid":"zhaoliu","department":4},{"userid":"sunqi","department":1}]}
zhangsan	部门 1
lisi	部门 2
zhangsan	部门 2
wangwu	部门 3
zhaoliu	部门 3
zhaoliu	部门 4
sunqi	部门 1
```

⚠️ 连你自己企业的真实服务器时，账号和部门号换成你企业的数据，格式相同。真实企业的成功输出未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `new { limit = 10000 }` | 匿名对象变成请求体 `{"limit":10000}`。属性名会变成 JSON 字段名（`PostAsJsonAsync` 会把属性名转成小驼峰，例如 `Mobile` 变成 `mobile`，第 7 章讲过），所以写成和接口字段名一样的小写最清楚 |
| `page!.ToJsonString()` | 把整个返回原样打印出来。第一次调一个接口时先看原始 JSON，比直接取字段更容易发现问题 |
| `page["dept_user"]!.AsArray()` | `dept_user` 是 JSON 数组，`AsArray()` 把它变成可以 `foreach` 的集合 |
| `item!["userid"]` | 按字段名取值。放在 `$"..."` 里直接输出，不用转成 string |

从输出可以看到两点：`next_cursor` 是 `""`，说明记录已经全部返回；`zhangsan` 和 `zhaoliu` 各出现了两次，这就是下一步要去重的原因。

## 13.6 第 2 步：取出全部账号并去重

在第 1 步的基础上，把账号放进一个列表，去重后输出；同时检查 `next_cursor`。

`Program.cs` 整个替换成：

```csharp
// Ch13Demo\Program.cs（第 2 步：取出全部账号并去重）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 一次最多取 10000 条记录，2000 人以内的企业一次就能取完
var resp = await http.PostAsJsonAsync($"user/list_id?access_token={token}", new { limit = 10000 });
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }

// ③ next_cursor 不为空，说明还有记录没取到；本教程不处理这种情况，只提示一下
string nextCursor = (string?)page["next_cursor"] ?? "";
if (nextCursor != "")
    Console.WriteLine("注意：还有记录没有取到，本程序只适用于记录不超过 10000 条的企业");

// ④ 取出每条记录的账号
var userIds = new List<string>();
foreach (var item in page["dept_user"]!.AsArray())
    userIds.Add((string)item!["userid"]!);
Console.WriteLine($"记录共 {userIds.Count} 条");

// ⑤ 同一个人在几个部门就出现几次，所以要去重
var distinctIds = userIds.Distinct().ToList();
Console.WriteLine($"去重后共 {distinctIds.Count} 人：");
foreach (var id in distinctIds)
    Console.WriteLine(id);
```

### 运行结果（模拟接口实测）

```
记录共 7 条
去重后共 5 人：
zhangsan
lisi
wangwu
zhaoliu
sunqi
```

### 拆解

| 代码 | 作用 |
|---|---|
| `(string?)page["next_cursor"] ?? ""` | 取 `next_cursor`。不管它是空字符串还是干脆没有这个字段，结果都是 `""` |
| `if (nextCursor != "")` | 不为空说明记录超过了 10000 条，还有没取到的。本教程不处理这种情况，只打印提示，让你知道结果不完整 |
| `userIds.Add((string)item!["userid"]!)` | `item["userid"]` 是 JSON 节点，`(string)` 把它转成 C# 字符串，才能放进 `List<string>` |
| `userIds.Distinct().ToList()` | `Distinct()` 去掉重复的账号（实测保留了第一次出现的顺序），`ToList()` 把结果变回列表。7 条记录变成 5 个人 |

## 13.7 改坏一处试试

### 改坏 1：把 limit 改小

把 `limit = 10000` 改成 `limit = 3`，模拟「记录比 limit 多」的情况：

```csharp
var resp = await http.PostAsJsonAsync($"user/list_id?access_token={token}", new { limit = 3 });
```

运行结果（模拟接口实测）：

```
注意：还有记录没有取到，本程序只适用于记录不超过 10000 条的企业
记录共 3 条
去重后共 2 人：
zhangsan
lisi
```

企业微信只返回了前 3 条记录，`next_cursor` 不为空，程序打印了提示。如果没有第 ③ 步的检查，你只会看到「共 2 人」，不会知道少了 3 个人。试完把 `limit` 改回 10000。

### 改坏 2：网址里的 access_token 拼错

把 `access_token=` 写成 `acess_token=`：

```csharp
var resp = await http.PostAsJsonAsync($"user/list_id?acess_token={token}", new { limit = 10000 });
```

真实服务器的返回（用 curl 实测）：

```
{"errcode":41001,"errmsg":"access_token missing, hint: [1797433998137621659841643], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=41001","dept_user":[]}
```

企业微信没找到 `access_token` 参数，返回 41001。注意返回里**同时带了一个空的 `dept_user`**。如果再把判断 `errcode` 的那一行删掉，程序会照常往下走，输出（模拟接口实测）：

```
记录共 0 条
去重后共 0 人：
```

看起来像是「企业里没有人」，其实是调用出错了。这就是每次都要先判断 `errcode` 的原因（第 9 章）。

### 改坏 3：去掉去重

把 `userIds.Distinct().ToList()` 改成 `userIds.ToList()`，输出变成：

```
去重后共 7 人：
zhangsan
lisi
zhangsan
wangwu
zhaoliu
zhaoliu
sunqi
```

张三、赵六各出现两次，人数多算了 2 个。

## 13.8 出错了怎么办

| errcode | errmsg（开头部分） | 原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40013 | invalid corpid | 企业 ID 填错 | 到管理后台「我的企业」页面最下方复制企业 ID | ✅ 真实服务器 |
| 40001 | invalid credential | Secret 填错 | 重新复制通讯录同步的 Secret | ⚠️ 未实测 |
| 41001 | access_token missing | 网址里没有 `access_token` 参数（常见原因是拼错） | 检查网址 `?access_token=` 的拼写 | ✅ 真实服务器 |
| 40014 | invalid access_token | access_token 不对，比如复制时少了字符 | 重新调 `gettoken` 取 | ✅ 真实服务器 |
| 42001 | access_token expired | access_token 过期（超过 7200 秒） | 重新取，见第 10 章 | ⚠️ 未实测 |
| 60020 | not allow to access from your ip | 电脑的公网 IP 不在企业可信IP里 | 按第 4 章添加 IP | ⚠️ 未实测 |
| 48002 | api forbidden | 用了自建应用的 Secret，没有这个接口的权限 | 换成通讯录同步的 Secret | ⚠️ 未实测 |

真实服务器返回的 `errmsg` 里有一个 `more info at https://open.work.weixin.qq.com/devtool/query?e=错误码` 链接，在浏览器打开能看到官方对这个错误码的解释。

真实服务器的报错是用假企业 ID、假 access_token 实测的。标 ⚠️ 的四行需要真实企业才能触发，错误码按企业微信的全局错误码整理，没有实测。

---

## 🧱 类比

`dept_user` 很像数据库里的**多对多关联表**。假设人事库里有一张 `EmployeeDept` 表，只有 `UserId`、`DeptId` 两列，一个人在几个部门就有几行：

| 企业微信 | 数据库里的对应写法 |
|---|---|
| 返回的 `dept_user` | `SELECT UserId, DeptId FROM EmployeeDept` |
| 去重得到人员名单 | `SELECT DISTINCT UserId FROM EmployeeDept` |
| 练习 1 的按部门数人数 | `SELECT DeptId, COUNT(*) FROM EmployeeDept GROUP BY DeptId` |

C# 的 `Distinct()` 做的事和 SQL 的 `DISTINCT` 一样，只是在程序的内存里做。

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 人数比后台显示的多 | 同一个人在多个部门有多条记录，没去重 | 用 `Distinct()` 去重 |
| 输出「共 0 人」 | 调用出错了，但代码没判断 `errcode`，出错的返回里也带了空的 `dept_user`（13.7 改坏 2） | 取数据前先判断 `errcode` 是不是 0，不是 0 就打印整个返回 |
| 企业变大以后少了一批人，程序却没报错 | 记录超过 10000 条，一次没取完 | 检查 `next_cursor`，不为空就提示（13.7 改坏 1） |
| 改用 `user/list` 一次取详情，返回错误 | 2022 年 8 月 15 日以后新增的可信 IP 不能调 `user/list` | 用本章的 `user/list_id` 取账号，再用第 14 章的 `user/get`（自建应用的 Secret）读详情 |

## 🎯 动手练习

### 练习 1：统计每个部门有多少人

在第 2 步代码的基础上改，输出每个部门的人数，按部门 ID 从小到大排列，格式是 `部门 1：2 人`。

**验收标准**：

- 每个部门一行；
- 所有部门的人数加起来，等于第 2 步输出的「记录共 N 条」；
- 在两个部门的人，在两个部门里都被算上。

提示：这次要留下的是每条记录的部门号，不能去重；分组用 LINQ 的 `GroupBy`。

### 练习 2：把全部账号保存到文件

把去重后的账号保存到 `userids.txt`，每行一个账号，并输出文件保存在哪里。

**验收标准**：

- 程序输出 `已保存 N 个账号到 ……\userids.txt`，N 等于第 2 步「去重后共 N 人」；
- 用记事本打开文件，行数等于 N，没有重复的账号。

卡住了看文末参考答案。

## 📌 一句话总结

`user/list_id` 返回的是「人-部门」记录，去重后才是人员名单。

## 下一章

拿到账号以后，怎样读出一个人的姓名、手机号、职务？第 14 章讲 `user/get`。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：每条 `dept_user` 记录就是「一个人在一个部门」，所以不去重，把每条记录的部门号存下来，按部门号分组数条数，就是这个部门的人数。

```csharp
// Ch13Demo\Program.cs（练习 1 参考答案：统计每个部门有多少人）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

var resp = await http.PostAsJsonAsync($"user/list_id?access_token={token}", new { limit = 10000 });
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }

// 这次要的是「部门 → 人数」，所以每条记录的部门号都要留下，不去重
var deptIds = new List<int>();
foreach (var item in page["dept_user"]!.AsArray())
    deptIds.Add((int)item!["department"]!);

// 一条记录就是「一个人在一个部门」，按部门分组数条数就是这个部门的人数
foreach (var g in deptIds.GroupBy(id => id).OrderBy(g => g.Key))
    Console.WriteLine($"部门 {g.Key}：{g.Count()} 人");
```

模拟接口实测输出：

```
部门 1：2 人
部门 2：2 人
部门 3：2 人
部门 4：1 人
```

加起来是 7，等于第 2 步的「记录共 7 条」。张三在部门 1、2 各算一次，赵六在部门 3、4 各算一次。

### 练习 2 参考答案

思路：和第 2 步一样取出账号、去重，最后用 `File.WriteAllLines` 一次写入，每个元素一行。

```csharp
// Ch13Demo\Program.cs（练习 2 参考答案：把全部账号保存到 userids.txt）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

var resp = await http.PostAsJsonAsync($"user/list_id?access_token={token}", new { limit = 10000 });
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }

var userIds = new List<string>();
foreach (var item in page["dept_user"]!.AsArray())
    userIds.Add((string)item!["userid"]!);

// 去重后每个账号写一行；文件在程序运行的当前目录
var distinctIds = userIds.Distinct().ToList();
File.WriteAllLines("userids.txt", distinctIds);
Console.WriteLine($"已保存 {distinctIds.Count} 个账号到 {Path.GetFullPath("userids.txt")}");
```

模拟接口实测输出（沙箱是 Linux，所以路径是 `/tmp/…` 的形式）：

```
已保存 5 个账号到 /tmp/wecomrun.Avwp/userids.txt
```

文件内容：

```
zhangsan
lisi
wangwu
zhaoliu
sunqi
```

在 Windows 上，用 `dotnet run` 运行时文件在项目文件夹 `D:\wecom-study\Ch13Demo\userids.txt`。在 VS 里按 `Ctrl+F5` 运行时，当前目录是 `bin\Debug\net10.0`，文件会保存在那里，以程序输出的路径为准。
