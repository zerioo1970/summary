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
- 本章预计用时：60 分钟。

本章的新概念有两个：**游标分页**、**去重**。

---

## 13.1 这个接口是做什么的

**白话定义**：`user/list_id`（获取成员ID列表）返回企业里每个成员的账号，以及这个人在哪个部门。它只给账号和部门号，**不给姓名、手机号**这些信息。

**用在什么场景**：

| 场景 | 为什么要先拿账号列表 |
|---|---|
| 导出全公司员工的姓名和手机号 | 先拿到所有账号，再用第 14 章的 `user/get` 逐个读详情 |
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

也就是说，你现在新配置的服务器 IP 基本只能走这条路：**先用 `user/list_id` 拿账号，再按需读详情**。

## 13.3 接口的原始格式

### 请求

```
POST https://qyapi.weixin.qq.com/cgi-bin/user/list_id?access_token=ACCESS_TOKEN
```

请求体（JSON）：

```json
{
  "cursor": "",
  "limit": 10000
}
```

| 参数 | 位置 | 必填 | 说明 |
|---|---|---|---|
| access_token | 网址 | 是 | 第 5 章取得的调用凭证 |
| cursor | 请求体 | 否 | 游标，字符串。第一次不填（或填空字符串），之后填上一次返回的 `next_cursor` |
| limit | 请求体 | 否 | 每页最多返回多少条，取值 1 ~ 10000 |

**权限**：只能用「通讯录同步」的 Secret 换来的 access_token 调用。用某个自建应用的 Secret 不行。

### 返回

```json
{
  "errcode": 0,
  "errmsg": "ok",
  "next_cursor": "aaaaaaaaa",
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
| next_cursor | 字符串 | 下一页的游标。**为空表示没有下一页了** |
| dept_user | 数组 | 「成员-部门」关系列表，每一项有两个字段 |
| dept_user[].userid | 字符串 | 成员账号 |
| dept_user[].department | 数字 | 这个成员所在的一个部门的 ID |

格式依据官方文档 [获取成员ID列表](https://developer.work.weixin.qq.com/document/path/96067)。

## 13.4 原理一：返回的是「人-部门」关系，不是人

注意返回示例里 `zhangsan` 出现了两次。`dept_user` 的每一项不是「一个人」，而是「**一个人在一个部门**」。一个人同时属于两个部门，就有两条记录。

![一个人在几个部门，dept_user 里就有几条记录](images/ch13-01-一个人多个部门.png)

所以想知道「有哪些人」，取出所有 userid 以后要**去重**（deduplicate，把重复的值只留一个）。图里 7 条记录去重后是 5 个人。

## 13.5 第 1 步：只取第一页，看看返回了什么

先写最简单的版本：取一页，把原始 JSON 打印出来。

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
// Ch13Demo\Program.cs（第 1 步：只取第一页）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 必须是「通讯录同步」的 Secret，应用的 Secret 不能调这个接口

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 调用 user/list_id：POST，请求体里写每页要多少条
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
| `new { limit = 10000 }` | 匿名对象变成请求体 `{"limit":10000}`。属性名必须和接口字段名一模一样（小写） |
| `page!.ToJsonString()` | 把整个返回原样打印出来。第一次调一个接口时先看原始 JSON，比直接取字段更容易发现问题 |
| `page["dept_user"]!.AsArray()` | `dept_user` 是 JSON 数组，`AsArray()` 把它变成可以 `foreach` 的集合 |
| `item!["userid"]` | 按字段名取值。放在 `$"..."` 里直接输出，不用转成 string |

运行结果的第一行里 `next_cursor` 是 `""`，表示一页就取完了。7 条记录不到 `limit` 设的 10000 条，所以只有一页。

## 13.6 原理二：游标分页

`limit` 最大只能设 10000。如果企业的「人-部门」记录超过 10000 条，一次取不完，就要分好几次取。`user/list_id` 用的分页方式叫**游标分页**（cursor-based pagination）：每次返回的结果里带一个 `next_cursor`，下一次请求把它原样传回去，企业微信就知道该从哪里接着给。

下图用 7 条记录、每页 2 条演示，要请求 4 次：

![游标分页：每次请求带上一页给的 next_cursor](images/ch13-02-分页和游标.png)

程序的流程是一个循环：

```mermaid
graph TB
    A["取 access_token"] --> B["cursor = 空字符串"]
    B --> C["POST user/list_id<br/>带上 cursor 和 limit"]
    C --> D{"errcode 是 0 吗"}
    D -- 不是 --> E["打印错误，结束"]
    D -- 是 --> F["这一页的 userid<br/>加进列表"]
    F --> G["cursor = next_cursor"]
    G --> H{"cursor 是空的吗"}
    H -- 不是 --> C
    H -- 是 --> I["去重，输出"]
```

游标和你熟悉的「第几页」分页有两点不同：

| | 按页码分页 | 游标分页 |
|---|---|---|
| 下一页怎么要 | 自己算：第 2 页、第 3 页 | 用服务器给的 `next_cursor` |
| 怎么知道结束了 | 要先知道总条数，或者某页返回不足一页 | `next_cursor` 为空就结束 |
| 能不能直接跳到第 5 页 | 能 | 不能，只能一页接一页往下取 |

## 13.7 第 2 步：取全部页并去重

把第 1 步改成循环。为了在只有几个人的企业里也能看到分页效果，先把 `limit` 设成 2。

`Program.cs` 整个替换成：

```csharp
// Ch13Demo\Program.cs（第 2 步：取全部页并去重）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 必须是「通讯录同步」的 Secret
int limit = 2;                          // 每页条数。先设 2 方便看清分页，正式使用改成 10000（最大值）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 一页一页地取，直到 next_cursor 为空
var userIds = new List<string>();
string cursor = "";                     // 第一次传空字符串，表示从头开始
int pageNo = 0;
do
{
    pageNo++;
    var resp = await http.PostAsJsonAsync($"user/list_id?access_token={token}", new { cursor, limit });
    var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }

    var records = page["dept_user"]!.AsArray();
    Console.WriteLine($"第 {pageNo} 页：{records.Count} 条，next_cursor = \"{page["next_cursor"]}\"");

    foreach (var item in records)
        userIds.Add((string)item!["userid"]!);

    // 把这一页返回的游标交给下一次请求；返回空（或没有这个字段）表示已经是最后一页
    cursor = (string?)page["next_cursor"] ?? "";
} while (cursor != "");

// ③ 同一个人在几个部门就出现几次，所以要去重
Console.WriteLine($"记录共 {userIds.Count} 条");
var distinctIds = userIds.Distinct().ToList();
Console.WriteLine($"去重后共 {distinctIds.Count} 人：");
foreach (var id in distinctIds)
    Console.WriteLine(id);
```

### 运行结果（模拟接口实测）

```
第 1 页：2 条，next_cursor = "287739ab343be172"
第 2 页：2 条，next_cursor = "9a03d08f6acd582c"
第 3 页：2 条，next_cursor = "4fcbd31fe2e2d3cd"
第 4 页：1 条，next_cursor = ""
记录共 7 条
去重后共 5 人：
zhangsan
lisi
wangwu
zhaoliu
sunqi
```

模拟接口收到的 4 次请求体如下，可以看到每次的 `cursor` 都是上一次返回的 `next_cursor`：

```
{"cursor":"","limit":2}
{"cursor":"287739ab343be172","limit":2}
{"cursor":"9a03d08f6acd582c","limit":2}
{"cursor":"4fcbd31fe2e2d3cd","limit":2}
```

真实服务器返回的游标是另一串字符，每次运行也可能不同，你不用关心它的内容。

### 拆解

| 代码 | 作用 |
|---|---|
| `string cursor = "";` | 第一次请求从头开始，传空字符串 |
| `new { cursor, limit }` | 匿名对象的简写，等于 `new { cursor = cursor, limit = limit }`，生成 `{"cursor":"…","limit":2}` |
| `do { … } while (cursor != "");` | 先请求一次再判断，所以至少请求一次。用 `while` 先判断的话，`cursor` 一开始就是空，一次都不会请求 |
| `(string?)page["next_cursor"] ?? ""` | 文档说没有下一页时 `next_cursor` 为空。这样写不管它返回空字符串还是干脆不返回这个字段，`cursor` 都会变成 `""`，循环都能正确结束 |
| `userIds.Distinct().ToList()` | `Distinct()` 去掉重复的账号（实测保留了第一次出现的顺序）。7 条记录变成 5 个人 |

确认分页没问题后，把 `limit` 改成 10000。几千人的企业通常一次就取完，请求次数最少。

## 13.8 改坏一处试试

### 改坏 1：忘了更新游标

把循环里这一行注释掉：

```csharp
    // cursor = (string?)page["next_cursor"] ?? "";
```

运行结果（模拟接口实测）：

```
第 1 页：2 条，next_cursor = "287739ab343be172"
记录共 2 条
去重后共 2 人：
zhangsan
lisi
```

**程序没有报错，但只取到了第一页。** 原因是 `cursor` 一直是 `""`，第一圈结束时 `while (cursor != "")` 不成立，循环就退出了。`limit` 设 10000 时，人少的企业根本看不出这个错误，等企业的记录超过 10000 条，就会悄悄少掉后面的人。这也是本章先把 `limit` 设成 2 来测试的原因。

### 改坏 2：网址里的 access_token 拼错

把 `access_token=` 写成 `acess_token=`：

```csharp
    var resp = await http.PostAsJsonAsync($"user/list_id?acess_token={token}", new { cursor, limit });
```

真实服务器的返回（用 curl 实测）：

```
{"errcode":41001,"errmsg":"access_token missing, hint: [1797433998137621659841643], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=41001","dept_user":[]}
```

企业微信没找到 `access_token` 参数，返回 41001。注意返回里**同时带了一个空的 `dept_user`**。如果你的代码没有判断 `errcode`，程序会照常往下走，输出：

```
第 1 页：0 条，next_cursor = ""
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

张三、赵六各出现两次，人数多算了 2 个。后面如果拿这个列表逐个读详情，同一个人会被读两遍。

## 13.9 出错了怎么办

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

真实服务器的报错是用假企业 ID、假 access_token 实测的。最后三行需要真实企业才能触发，错误码按企业微信的全局错误码整理，没有实测。

---

## 🧱 类比

`dept_user` 很像数据库里的**多对多关联表**。假设人事库里有一张 `EmployeeDept` 表，只有 `UserId`、`DeptId` 两列，一个人在几个部门就有几行：

| 企业微信 | 数据库里的对应写法 |
|---|---|
| 返回的 `dept_user` | `SELECT UserId, DeptId FROM EmployeeDept` |
| 去重得到人员名单 | `SELECT DISTINCT UserId FROM EmployeeDept` |
| 练习 1 的按部门数人数 | `SELECT DeptId, COUNT(*) FROM EmployeeDept GROUP BY DeptId` |

游标分页则像 SQL Server 里按主键接着往下取的写法：`SELECT TOP (2) … WHERE Id > @上一页最后的Id ORDER BY Id`。区别是企业微信不告诉你「上一页最后的 Id」是什么，只给一个看不懂的 `next_cursor`，你原样传回去就行。

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 人多的企业少了一批人，程序却没报错 | 循环里没有把 `next_cursor` 赋给 `cursor`，只取了第一页（13.8 改坏 1） | 每一圈结束前写 `cursor = (string?)page["next_cursor"] ?? "";`，测试时把 `limit` 设小一点确认能翻页 |
| 输出「共 0 人」 | 调用出错了，但代码没判断 `errcode`，出错的返回里也带了空的 `dept_user`（13.8 改坏 2） | 取数据前先判断 `errcode` 是不是 0，不是 0 就打印整个返回 |
| 人数比后台显示的多 | 同一个人在多个部门有多条记录，没去重 | 用 `Distinct()` 去重 |
| 改用 `user/list` 一次取详情，返回错误 | 2022 年 8 月 15 日以后新增的可信 IP 不能调 `user/list` | 用本章的 `user/list_id` 取账号，再用第 14 章的 `user/get` 读详情 |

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
- 用记事本打开文件，行数等于 N，没有重复的账号；
- 把 `limit` 改成 2 再运行一次，文件内容和 `limit = 10000` 时完全相同。

卡住了看文末参考答案。

## 📌 一句话总结

`user/list_id` 按游标一页页取「人-部门」记录，去重后才是人员名单。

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

// 这次要的是「部门 → 人数」，所以每条记录的部门号都要留下，不去重
var deptIds = new List<int>();
string cursor = "";
do
{
    var resp = await http.PostAsJsonAsync($"user/list_id?access_token={token}", new { cursor, limit = 10000 });
    var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }

    foreach (var item in page["dept_user"]!.AsArray())
        deptIds.Add((int)item!["department"]!);

    cursor = (string?)page["next_cursor"] ?? "";
} while (cursor != "");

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

思路：和第 2 步一样取全部页、去重，最后用 `File.WriteAllLines` 一次写入，每个元素一行。

```csharp
// Ch13Demo\Program.cs（练习 2 参考答案：把全部账号保存到 userids.txt）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 必须是「通讯录同步」的 Secret
int limit = 10000;

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

var userIds = new List<string>();
string cursor = "";
do
{
    var resp = await http.PostAsJsonAsync($"user/list_id?access_token={token}", new { cursor, limit });
    var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }

    foreach (var item in page["dept_user"]!.AsArray())
        userIds.Add((string)item!["userid"]!);

    cursor = (string?)page["next_cursor"] ?? "";
} while (cursor != "");

// 去重后每个账号写一行；文件在程序运行的当前目录（dotnet run 时就是项目文件夹）
var distinctIds = userIds.Distinct().ToList();
File.WriteAllLines("userids.txt", distinctIds);
Console.WriteLine($"已保存 {distinctIds.Count} 个账号到 {Path.GetFullPath("userids.txt")}");
```

模拟接口实测输出（沙箱是 Linux，所以路径是 `/tmp/…` 的形式）：

```
已保存 5 个账号到 /tmp/wecomrun.Gopm/userids.txt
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
