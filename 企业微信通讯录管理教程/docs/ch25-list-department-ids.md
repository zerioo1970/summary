# 第 25 章 读取全部部门 ID

## 这一章解决什么问题

第 13 章你拿到了全部账号，每条记录里带着部门号，比如「zhaoliu 在部门 4」。部门 4 是什么、它的上级是谁、企业里一共有几个部门，`user/list_id` 不告诉你。这一章用 `department/simplelist` 接口，一次取回企业里全部部门的 ID，以及每个部门的上级和排序值。

## 开始之前

- 前面几章你已经会了：
  - 第 13 章：用通讯录同步的 Secret 调 `user/list_id`，取回全部账号；
  - 第 14 章：读成员详情要换成**自建应用**的 Secret（2022 年的接口调整）；
  - 第 24 章：用 `user/get_active_stat` 查活跃成员数，第二部分「成员」到这里结束。
- 本章开始第三部分「部门」。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：40 分钟。

本章的新概念有两个：**上级部门 ID（parentid）**，**排序值（order）**。

---

## 25.1 这个接口是做什么的

**白话定义**：`department/simplelist`（获取子部门ID列表）返回部门的 ID、上级部门的 ID、在上级部门里的排序值。**不返回部门名称**，名称要用第 26 章的 `department/get` 读。

**用在什么场景**：

| 场景 | 怎么用 |
|---|---|
| 把成员的部门号换成部门名称 | 先用本章拿到全部部门 ID，再逐个读名称，建一个「部门 ID → 名称」字典（第 26、27 章） |
| 画组织架构树 | 用 parentid 把部门连起来，用 order 排同级的先后（第 28 章） |
| 只处理某个部门和它下面的部门 | 调用时带上 `id`，只返回这个部门及其所有下级（本章第 2 步） |
| 新建部门前看看上级部门在不在 | 在返回的 ID 里找一下（第 29 章） |

**什么时候不该用它**：

| 情况 | 应该用什么 |
|---|---|
| 你要的是部门名称、负责人 | 第 26 章的 `department/get`，本接口只给数字 |
| 你要的是部门里有哪些人 | 第 13 章的 `user/list_id`，按 `department` 分组 |
| 你只关心一个已知 ID 的部门 | 直接用第 26 章的 `department/get` 读这一个 |

## 25.2 为什么不用 department/list

企业微信还有一个 `department/list`（获取部门列表），一次返回全部部门，**连名称和负责人一起给**，看起来比本章的接口省事。官方文档对它写了两条：

- 这个接口性能较低，建议换用「获取子部门ID列表」（本章）和「获取单个部门详情」（第 26 章）；
- 从 2022 年 8 月 15 日起，「通讯录同步」里新增的 IP 不能再调用它，官方让改用「获取部门ID列表」取部门 ID。

来源：[获取部门列表](https://developer.work.weixin.qq.com/document/path/90208)，内容已转述。

这和第 13 章 13.2 讲的 `user/list` 是同一次调整。官方在 [通讯录同步接口调整](https://developer.work.weixin.qq.com/document/path/96079) 里列出了通讯录同步的 Secret 在新 IP 上停用的接口（内容已转述）：

![2022 年 8 月以后，通讯录同步的新 IP 只能读 ID](images/ch25-02-通讯录同步还能读什么.png)

规律很简单：通讯录同步的 Secret 在新 IP 上**只能读 ID，不能读详情**。所以全书的读取都分两步：

```mermaid
graph TB
    A["要读通讯录"] --> B["第一步：取 ID<br/>通讯录同步的 Secret"]
    B --> C["user/list_id<br/>全部账号（第 13 章）"]
    B --> D["department/simplelist<br/>全部部门（本章）"]
    C --> E["第二步：按 ID 读详情<br/>自建应用的 Secret"]
    D --> E
    E --> F["user/get（第 14 章）<br/>department/get（第 26 章）"]
```

本章只做第一步，用的还是通讯录同步的 Secret。

## 25.3 接口的原始格式

### 请求

```
GET https://qyapi.weixin.qq.com/cgi-bin/department/simplelist?access_token=ACCESS_TOKEN&id=ID
```

| 参数 | 位置 | 必填 | 说明 |
|---|---|---|---|
| access_token | 网址 | 是 | 第 5 章取得的调用凭证 |
| id | 网址 | 否 | 部门 ID。**不填**：返回企业的全部部门。**填了**：返回这个部门，以及它下面所有层级的部门（下级的下级也算） |

这是 GET 请求，参数都在网址里，没有请求体。

**权限**：官方文档按调用方分开写。和本书有关的两种：

| 用哪个 Secret | 能取到哪些部门 |
|---|---|
| 通讯录同步 | 企业的全部部门 |
| 自建应用 | 只有这个应用可见范围里的部门 |

本章用通讯录同步的 Secret，取到的是全部部门。

### 返回

```json
{
  "errcode": 0,
  "errmsg": "ok",
  "department_id": [
    { "id": 2, "parentid": 1, "order": 10 },
    { "id": 3, "parentid": 2, "order": 40 }
  ]
}
```

| 字段 | 类型 | 说明 |
|---|---|---|
| errcode | 数字 | 0 表示成功（第 9 章） |
| errmsg | 字符串 | 错误说明，成功时是 `ok` |
| department_id | 数组 | 部门列表。字段名叫 `department_id`，但里面每一项是一个对象，不是单个数字 |
| department_id[].id | 数字 | 部门 ID |
| department_id[].parentid | 数字 | 上级部门的 ID。根部门的 ID 是 1 |
| department_id[].order | 数字 | 在上级部门里的排序值，**值大的排在前面**，范围 0 到 2³²−1 |

格式依据官方文档 [获取子部门ID列表](https://developer.work.weixin.qq.com/document/path/95350)。

返回里没有「还有数据」之类的字段，一次就把全部部门给你，不用分页。

## 25.4 原理：三个数字怎样变成组织架构

企业微信的部门是一棵树：最上面是根部门（企业本身，ID 1），下面一层层挂着子部门。接口不直接给你树，而是把树拆成一行行「我是谁、我的上级是谁、我在兄弟里排第几」：

![simplelist 只给三个数字，靠 parentid 拼出组织架构](images/ch25-01-三个数字拼出组织架构.png)

| 字段 | 回答的问题 | 注意 |
|---|---|---|
| parentid | 这个部门挂在哪个部门下面 | 根部门的 parentid 是 0（模拟接口按这个返回；真实企业的根部门 parentid ⚠️ 未实机验证） |
| order | 同一个上级下面，谁排前面 | 值**大**的排前面，和 SQL 的 `ORDER BY order DESC` 一样。不同上级下的 order 不用比 |

order 有两个容易出错的地方：

| 地方 | 说明 |
|---|---|
| 方向 | 习惯上「序号小的排前面」，这里正好相反 |
| 范围 | 最大可以到 4294967295（2³²−1），超出了 C# `int` 的范围（最大 2147483647）。取值时用 `long`，见 25.7 改坏 3 |

官方文档**没有说**返回的数组按什么顺序排列。要按后台的顺序显示，自己按 parentid 分组、按 order 从大到小排（第 28 章）。

## 25.5 第 1 步：取全部部门

### 建项目

在 VS 2026 里新建「控制台应用」，项目名 `Ch25Demo`，位置 `D:\wecom-study`，框架选「.NET 10.0」，「不使用顶级语句」不要勾（步骤和第 13 章 13.5 一样）。⚠️ VS 界面操作未实机验证。命令行建项目：

```
PS D:\wecom-study> dotnet new console -n Ch25Demo
```

### 代码

`Program.cs` 整个替换成下面的代码，换成你的企业 ID 和**通讯录同步**的 Secret：

```csharp
// Ch25Demo\Program.cs（第 1 步：取全部部门，先看原始 JSON）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 部门 ID 列表用通讯录同步的 Secret 能取到全部部门（25.3）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② department/simplelist 是 GET 请求；不带 id 参数，取全部部门
var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={token}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
Console.WriteLine(list.ToJsonString());

// ③ 每一项只有 3 个数字：部门 ID、上级部门 ID、排序值。没有部门名称
var depts = list["department_id"]!.AsArray();
foreach (var d in depts)
    Console.WriteLine($"部门 {d!["id"]}\t上级 {d["parentid"]}\torder {d["order"]}");
Console.WriteLine($"共 {depts.Count} 个部门");
```

### 运行

```
PS D:\wecom-study\Ch25Demo> dotnet run
```

### 运行结果（模拟接口实测）

模拟接口里是示例科技有限公司的 4 个部门：

```
{"errcode":0,"errmsg":"ok","department_id":[{"id":1,"parentid":0,"order":100000000},{"id":2,"parentid":1,"order":99999000},{"id":3,"parentid":1,"order":99998000},{"id":4,"parentid":3,"order":99997000}]}
部门 1	上级 0	order 100000000
部门 2	上级 1	order 99999000
部门 3	上级 1	order 99998000
部门 4	上级 3	order 99997000
共 4 个部门
```

⚠️ 真实企业的成功输出未实机验证。ID 和 order 换成你企业的数据，格式相同。

### 拆解

| 代码 | 作用 |
|---|---|
| `GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={token}")` | GET 请求，没有请求体。不带 `id`，取全部部门 |
| `list["department_id"]!.AsArray()` | 字段名是 `department_id`，内容是对象数组 |
| `d!["id"]`、`d["parentid"]`、`d["order"]` | 每一项只有这三个字段，没有 `name` |

从输出能看出：部门 2、3 的上级都是 1，部门 4 的上级是 3。这就是 25.4 图里的那棵树。

## 25.6 第 2 步：只取一个部门和它下面的部门

带上 `id` 参数，只取「华东区」（部门 3）这一支。`Program.cs` 整个替换成：

```csharp
// Ch25Demo\Program.cs（第 2 步：只取一个部门和它下面的部门）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 部门 ID 列表用通讯录同步的 Secret 能取到全部部门（25.3）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ① 带上 id：返回这个部门自己，加上它下面所有层级的部门
int rootId = 3;   // 示例企业里的「华东区」
var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={token}&id={rootId}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }

var depts = list["department_id"]!.AsArray();
Console.WriteLine($"部门 {rootId} 及其下级共 {depts.Count} 个部门：");
foreach (var d in depts)
{
    // ② 部门自己的那一项，parentid 是它的上级，不是 rootId
    string mark = (int)d!["id"]! == rootId ? "（本部门）" : "";
    Console.WriteLine($"部门 {d["id"]}\t上级 {d["parentid"]}\torder {d["order"]}{mark}");
}
```

### 运行结果（模拟接口实测）

```
部门 3 及其下级共 2 个部门：
部门 3	上级 1	order 99998000（本部门）
部门 4	上级 3	order 99997000
```

### 拆解

| 代码 | 作用 |
|---|---|
| `&id={rootId}` | 网址里加上 `id`，只返回部门 3 这一支 |
| 返回 2 项 | 部门 3 **自己也在结果里**，部门 4 是它的下级。如果部门 4 下面还有部门，也会一起返回 |
| `(int)d!["id"]! == rootId` | 找出部门自己那一项。它的 parentid 是 1，不是 3 |

什么时候用 `id`：比如你只负责华东区的通讯录，程序只处理这一支，不用先取全部再自己筛。

## 25.7 改坏一处试试

### 改坏 1：id 填一个不存在的部门

把第 2 步的 `int rootId = 3;` 改成 `int rootId = 99;`。

模拟接口实测：

```
{"errcode":60123,"errmsg":"invalid party id, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=60123"}
```

60123 在官方全局错误码里的意思是「无效的部门id，部门不存在通讯录中」。全局错误码里还有一个 60003「部门ID不存在」，第 30、31 章修改、删除部门时模拟接口用的是它。两个码说的都是部门不存在；⚠️ 真实服务器的 `simplelist` 对不存在的部门具体返回哪一个未实测（要真实企业的 access_token 才能走到这一步）。改回 3。

### 改坏 2：access_token 拼错，又没判断 errcode

把第 1 步网址里的 `access_token=` 写成 `acess_token=`，同时删掉判断 `list` 的 `errcode` 那一行。

真实服务器的返回（✅ 真实服务器实测：程序跳过了取 token 这一步，直接用假 token `abc123` 调用）：

```
{"errcode":41001,"errmsg":"access_token missing, hint: [1797437625404100539351706], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=41001","department_id":[]}
共 0 个部门
```

和第 13 章一样，出错的返回里**也带了一个空的 `department_id`**。不判断 `errcode`，程序会说「共 0 个部门」，看起来像企业里没有部门。把两处都改回去。

### 改坏 3：order 按 int 取

第 1 步只是把 order 放进字符串输出。真正用它排序时（练习 1、第 28 章）要把它转成数字。如果写成 `(int)d!["order"]!`，模拟接口里的值都在 1 亿左右，不会出问题；但 order 最大可以是 4294967295。用这个值实测：

```csharp
var d = JsonNode.Parse("{\"id\":5,\"parentid\":1,\"order\":4294967295}")!;
Console.WriteLine((long)d["order"]!);
Console.WriteLine((int)d["order"]!);
```

输出（实测）：

```
4294967295
Unhandled exception. System.InvalidOperationException: An element of type 'Number' cannot be converted to a 'System.Int32'.
```

`(long)` 正常，`(int)` 直接抛异常。order 一律按 `long` 取。

## 25.8 出错了怎么办

| errcode | errmsg（开头部分） | 原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40013 | invalid corpid | 企业 ID 填错 | 到管理后台「我的企业」复制企业 ID | ✅ 真实服务器 |
| 41001 | access_token missing | 网址里没有 `access_token`，常见原因是拼错 | 检查 `?access_token=` 的拼写 | ✅ 真实服务器 |
| 40014 | invalid access_token | access_token 不对 | 重新调 `gettoken` | ✅ 真实服务器 |
| 42001 | access_token expired | access_token 过期 | 重新取，见第 10 章 | ⚠️ 未实测 |
| 60123 | invalid party id | `id` 填的部门不存在 | 先不带 `id` 取全部，看看有哪些部门 | 模拟接口；真实服务器 ⚠️ 未实测 |
| 60020 | not allow to access from your ip | 电脑的公网 IP 不在可信 IP 里 | 按第 4 章添加 | ⚠️ 未实测 |

用自建应用的 Secret 调本接口不会报错，但只返回应用可见范围里的部门。如果你发现部门比后台少，先检查用的是哪个 Secret。

---

## 🧱 类比

把部门存进 SQL Server，最常见的写法是一张「自引用表」：

```sql
CREATE TABLE Dept (Id INT PRIMARY KEY, ParentId INT, SortOrder BIGINT, Name NVARCHAR(64))
```

| 企业微信 | 数据库里的对应写法 |
|---|---|
| 不带 id 调 simplelist | `SELECT Id, ParentId, SortOrder FROM Dept`（不取 Name 列） |
| 带 id 调 simplelist | 用递归 CTE（`WITH ... UNION ALL`）取一个部门及其全部下级 |
| order 大的排前面 | `ORDER BY SortOrder DESC` |
| 名称要另外读（第 26 章） | 像是这张表的 Name 列被单独锁起来，要换一个账号才能查 |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 同级部门的顺序和后台相反 | 按 order 从小到大排了 | order 大的排前面，用 `OrderByDescending` |
| 某些企业里程序抛 `cannot be converted to a 'System.Int32'` | order 超过了 int 的范围 | 用 `(long)` 取 order（25.7 改坏 3） |
| 输出「共 0 个部门」 | 调用出错了，出错的返回里也有空的 `department_id` | 先判断 `errcode` |
| 部门数量比后台少 | 用的是自建应用的 Secret，只能看到可见范围内的部门 | 取全部部门用通讯录同步的 Secret |
| 想用 `department/list` 一次拿名称，新电脑上报错 | 2022 年 8 月以后，通讯录同步的新 IP 不能调它 | 本章取 ID，第 26 章读名称 |

## 🎯 动手练习

### 练习 1：列出一级部门

在第 1 步的基础上改，只列出一级部门（上级是根部门 1 的部门），顺序和后台一样（order 大的在前）。

**验收标准**：

- 第一行是 `一级部门共 N 个：`；
- 在示例企业里输出部门 2、部门 3，部门 2 在前；
- order 用 `long` 取。

### 练习 2：数一数一个部门下面有几个部门

程序运行后让你输入一个部门 ID，输出 `部门 X 下面共有 N 个部门，其中直属下级 M 个`。

**验收标准**：

- 输入 1，输出共 3 个、直属 2 个；输入 3，输出共 1 个、直属 1 个；
- 只调一次 `department/simplelist`；
- 输入的不是数字时给出提示，不抛异常。

提示：带 `id` 调用时，返回里包含部门自己。

卡住了看文末参考答案。

## 📌 一句话总结

`simplelist` 给出全部部门的 ID、上级、order，order 大的排前面，名称另读。

## 下一章

拿到部门 ID 以后，怎样读出部门名称和负责人？第 26 章讲 [读取一个部门的详细信息](ch26-get-department.md)：`department/get`。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：不带 `id` 取全部部门，挑出 parentid 是 1 的，按 order 从大到小排。

```csharp
// Ch25Demo\Program.cs（练习 1 参考答案：列出一级部门，按后台的显示顺序排列）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 部门 ID 列表用通讯录同步的 Secret 能取到全部部门（25.3）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={token}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }

// 一级部门：上级是根部门（ID 1）的部门。order 大的排在前面，所以用 OrderByDescending
var top = list["department_id"]!.AsArray()
    .Where(d => (int)d!["parentid"]! == 1)
    .OrderByDescending(d => (long)d!["order"]!)
    .ToList();

Console.WriteLine($"一级部门共 {top.Count} 个：");
foreach (var d in top)
    Console.WriteLine($"部门 {d!["id"]}\torder {d["order"]}");
```

模拟接口实测输出：

```
一级部门共 2 个：
部门 2	order 99999000
部门 3	order 99998000
```

### 练习 2 参考答案

思路：带上输入的 `id` 调一次。返回的总数减 1（去掉部门自己）就是下面的部门数；parentid 等于输入 ID 的就是直属下级。

```csharp
// Ch25Demo\Program.cs（练习 2 参考答案：输入部门 ID，数出它下面有几个部门）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 部门 ID 列表用通讯录同步的 Secret 能取到全部部门（25.3）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

Console.Write("请输入部门 ID：");
if (!int.TryParse(Console.ReadLine(), out int rootId)) { Console.WriteLine("要输入数字"); return; }

var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={token}&id={rootId}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }

var depts = list["department_id"]!.AsArray();
// 返回里包含部门自己，下级部门数要减 1
int under = depts.Count - 1;
int direct = depts.Count(d => (int)d!["parentid"]! == rootId);
Console.WriteLine($"部门 {rootId} 下面共有 {under} 个部门，其中直属下级 {direct} 个");
```

模拟接口实测输出（分别输入 3 和 1）：

```
请输入部门 ID：3
部门 3 下面共有 1 个部门，其中直属下级 1 个
```

```
请输入部门 ID：1
部门 1 下面共有 3 个部门，其中直属下级 2 个
```

实测时输入是用程序喂进去的，控制台上不显示输入的数字，上面把输入的 `3`、`1` 补上了。
