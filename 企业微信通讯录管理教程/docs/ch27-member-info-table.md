# 第 27 章 组合：取出全部员工的账号、姓名、部门名称、手机号

## 这一章解决什么问题

领导要一张全公司的通讯录：账号、姓名、部门、手机号。企业微信没有一个接口能直接给出这张表。这一章不引入新接口，把第 13、14、25、26 章学过的四个接口串起来，在 C# 里把数据拼成一张表，输出到控制台，练习里再保存成 Excel 能打开的 CSV 文件。

## 开始之前

- 本章要用到的四个接口，前面都讲过：

| 章 | 接口 | 给出什么 | 用哪个 Secret |
|---|---|---|---|
| 第 13 章 | `user/list_id` | 全部账号（要去重） | 通讯录同步 |
| 第 14 章 | `user/get` | 一个人的姓名、部门 ID、手机号 | 自建应用 |
| 第 25 章 | `department/simplelist` | 全部部门 ID | 通讯录同步 |
| 第 26 章 | `department/get` | 一个部门的名称 | 自建应用 |

- 还会用到第 12 章的频率限制（45009），以及第 14 章练习 1 的「读某个人失败时跳过并记录」。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：60 分钟。

本章的新概念有两个：**在内存里做关联（相当于 SQL 的 JOIN）**，**按显示宽度对齐中文**。

---

## 27.1 这个组合是做什么的

**白话定义**：先读全部部门，建「部门 ID → 名称」字典；再取全部账号，逐个读详情，把每个人的部门 ID 查字典换成名称。最后每人一行输出。

**用在什么场景**：

| 场景 | 说明 |
|---|---|
| 导出一份全员通讯录给领导、给人事核对 | 本章的直接用途 |
| 和人事系统的员工表做对比 | 把本章的结果和人事库按账号对比，找出姓名、部门不一致的人 |
| 第 40、41 章「按 Excel 更新成员」之前，先看一眼企业微信里现在是什么样 | 本章的 CSV 就是一份现状快照 |

**什么时候不该用它**：

| 情况 | 应该用什么 |
|---|---|
| 只查一两个人 | 第 14 章的 `user/get` 直接读 |
| 只要人数或者每个部门的人数 | 第 13 章练习 1，只调一次 `user/list_id` |
| 人数上万，或者要定期全量备份 | 第 46 章的异步导出（27.9 对比两种做法） |

## 27.2 原理：四个接口的调用顺序

四个接口分成两组：通讯录同步的 Secret 取 **ID**，自建应用的 Secret 按 ID 读**详情**（第 25 章 25.2 讲过原因）。部门和人各走一遍「取 ID → 读详情」：

```mermaid
graph TB
    A["取两个 access_token<br/>通讯录同步、自建应用"] --> B["simplelist<br/>全部部门 ID"]
    B --> C["每个部门调 department/get<br/>建 ID → 名称字典"]
    C --> D["user/list_id<br/>全部账号，去重"]
    D --> E["每个账号调 user/get"]
    E --> F{"errcode 是 0？"}
    F -- 是 --> G["部门 ID 查字典换成名称<br/>放进结果"]
    F -- 否 --> H["记进失败名单<br/>接着读下一个"]
    G --> I["全部读完<br/>输出表格和失败名单"]
    H --> I
```

数据怎样拼在一起，用赵六这一行看：

![四个接口按顺序调用，拼出赵六的一行](images/ch27-01-四个接口怎样拼成一行.png)

| 顺序 | 为什么这样排 |
|---|---|
| 部门在前，人在后 | 读到一个人的时候，字典已经建好，部门 ID 当场就能换成名称 |
| 部门名称先读进字典 | 每个部门只读一次。示例企业 5 个人、4 个部门，`department/get` 调 4 次；如果每个人的每个部门都去读一次，要调 7 次（第 13 章的 7 条「人-部门」记录） |
| 读人失败不中断 | 一个人读不到（被删了、不在可见范围里、频率超限），不能让整张表都出不来。记下来，最后统一报告 |

一个人在几个部门时，`user/get` 返回的 `department` 是数组，比如赵六是 `[3, 4]`。查字典得到「华东区」「销售部」，用顿号连成「华东区、销售部」放进一个格子。

## 27.3 第 1 步：串起来，每人输出一行

### 建项目

新建控制台项目 `Ch27Demo`，步骤和第 13 章 13.5 一样。⚠️ VS 界面操作未实机验证。

```
PS D:\wecom-study> dotnet new console -n Ch27Demo
```

### 代码

`Program.cs` 整个替换成下面的代码。要填**两个** Secret：通讯录同步的和自建应用的（第 14 章 14.2）：

```csharp
// Ch27Demo\Program.cs（第 1 步：四个接口串起来，输出每个人的账号、姓名、部门名称、手机号）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";    // 取 ID 用它：user/list_id、department/simplelist
string appSecret = "自建应用的Secret";       // 读详情用它：user/get、department/get

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 两个 Secret 各换一个 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// ② 第 25、26 章：先把全部部门的名称读进字典
var deptList = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}");
if ((int)deptList!["errcode"]! != 0) { Console.WriteLine(deptList.ToJsonString()); return; }

var deptNames = new Dictionary<int, string>();
foreach (var d in deptList["department_id"]!.AsArray())
{
    int id = (int)d!["id"]!;
    var dj = await http.GetFromJsonAsync<JsonNode>($"department/get?access_token={appToken}&id={id}");
    if ((int)dj!["errcode"]! != 0) { Console.WriteLine($"读取部门 {id} 失败：{dj.ToJsonString()}"); continue; }
    deptNames[id] = (string)dj["department"]!["name"]!;
}

// ③ 第 13 章：取全部账号并去重
var resp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }
if (((string?)page["next_cursor"] ?? "") != "")
    Console.WriteLine("注意：还有记录没有取到，本程序只适用于记录不超过 10000 条的企业");
var userIds = page["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct().ToList();

// ④ 第 14 章：逐个读详情。读某个人失败时记下来，接着读下一个
var failed = new List<string>();
foreach (var userId in userIds)
{
    var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
    if ((int)u!["errcode"]! != 0)
    {
        failed.Add($"{userId}：{u["errcode"]} {u["errmsg"]}");
        continue;
    }

    // ⑤ 把部门 ID 换成名称：查字典，查不到就显示 ID，几个部门用顿号连起来
    var deptText = string.Join("、", u["department"]!.AsArray()
        .Select(x => (int)x!)
        .Select(id => deptNames.GetValueOrDefault(id, $"部门{id}")));

    // 新建的自建应用读不到手机号（第 14 章 14.2），这时显示空白
    string mobile = (string?)u["mobile"] ?? "";
    Console.WriteLine($"{u["userid"]}\t{u["name"]}\t{deptText}\t{mobile}");
}

// ⑥ 最后统一报告失败名单
Console.WriteLine($"共 {userIds.Count} 人，成功 {userIds.Count - failed.Count} 人，失败 {failed.Count} 人");
foreach (var f in failed)
    Console.WriteLine("失败：" + f);
```

### 运行

```
PS D:\wecom-study\Ch27Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
zhangsan	张三	示例科技有限公司、销售部	13800000001
lisi	李四	销售部	13800000002
wangwu	王五	华东区	13800000003
zhaoliu	赵六	华东区、销售部	13800000004
sunqi	孙七	示例科技有限公司	13800000005
共 5 人，成功 5 人，失败 0 人
```

模拟接口收到的请求依次是（`SHOWMOCK=1` 实测，access_token 省略）：

```
GET  gettoken（通讯录同步的 Secret）
GET  gettoken（自建应用的 Secret）
GET  department/simplelist
GET  department/get?id=1
GET  department/get?id=2
GET  department/get?id=3
GET  department/get?id=4
POST user/list_id {"limit":10000}
GET  user/get?userid=zhangsan
GET  user/get?userid=lisi
GET  user/get?userid=wangwu
GET  user/get?userid=zhaoliu
GET  user/get?userid=sunqi
```

一共 13 个请求，顺序和 27.2 的流程图一致。

⚠️ 真实企业的成功输出未实机验证。另外，如果你的自建应用是 2022 年 6 月 20 日以后创建的，`user/get` 不返回手机号（第 14 章 14.2），手机号这一列会是空白。代码用 `(string?)u["mobile"] ?? ""` 处理了字段不存在的情况，不会报错。让模拟接口去掉敏感字段（`MOCK_SENSITIVE_HIDDEN=1`，第 14 章 14.6 用的同一个开关），同一个程序输出（模拟接口实测）：

```
zhangsan	张三	示例科技有限公司、销售部	
lisi	李四	销售部	
wangwu	王五	华东区	
zhaoliu	赵六	华东区、销售部	
sunqi	孙七	示例科技有限公司	
共 5 人，成功 5 人，失败 0 人
```

手机号一列是空的，其他列照常，也不算失败。真实服务器是不返回 `mobile` 字段还是返回空字符串 ⚠️ 未核实，这行代码两种情况都能处理。

### 读某个人失败时

让模拟接口在读李四时返回 60111（`MOCK_FAIL_USERS=lisi`，模拟李四不在自建应用的可见范围里），同一个程序输出（模拟接口实测）：

```
zhangsan	张三	示例科技有限公司、销售部	13800000001
wangwu	王五	华东区	13800000003
zhaoliu	赵六	华东区、销售部	13800000004
sunqi	孙七	示例科技有限公司	13800000005
共 5 人，成功 4 人，失败 1 人
失败：lisi：60111 userid not found, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=60111
```

李四被跳过，其他人照常输出，最后报告了失败名单和原因。

### 拆解

| 代码 | 作用 |
|---|---|
| `syncToken`、`appToken` | 两个 token 分别用在取 ID 和读详情的接口上，用错了会报错（第 26 章 26.8） |
| 第 ② 段的 `deptNames` | 第 26 章练习 1 的字典，原样搬过来 |
| `u["department"]!.AsArray().Select(x => (int)x!)` | 成员的部门 ID 数组，变成 `int` 序列 |
| `.Select(id => deptNames.GetValueOrDefault(id, $"部门{id}"))` | 查字典换成名称。万一某个部门在第 ② 段读失败了，字典里没有它，就显示「部门4」这样的 ID，不抛异常 |
| `string.Join("、", ...)` | 几个部门名称用顿号连起来 |
| `failed.Add(...)`、`continue` | 失败的记下账号和错误码，跳到下一个人 |

用制表符 `\t` 分隔，列看起来大致对齐，但「示例科技有限公司、销售部」这种长名称会把后面的列挤歪。下一步把它排成真正对齐的表格。

## 27.4 原理：中文在控制台里占两格

控制台用等宽字体，一个英文字母占 1 格，一个汉字占 2 格。C# 的 `PadRight(10)` 按**字符数**补空格：`"张三".PadRight(10)` 补 8 个空格，总共 10 个字符，屏幕上却占 2×2 + 8 = 12 格，比 `"zhangsan".PadRight(10)` 宽 2 格。中文越多，偏得越多。

| 字符串 | 字符数（`Length`） | 屏幕上占几格 |
|---|---|---|
| `zhangsan` | 8 | 8 |
| `张三` | 2 | 4 |
| `华东区、销售部` | 7 | 14 |

所以要自己算「显示宽度」：编码大于 0x7F 的字符（汉字、中文标点）按 2 格算，其余按 1 格算。这是简化的算法，对常见的汉字、中文标点、英文、数字够用；少数特殊符号（比如某些 emoji）宽度会算错。

## 27.5 第 2 步：对齐的表格，加上请求次数和用时

`Program.cs` 整个替换成：

```csharp
// Ch27Demo\Program.cs（第 2 步：输出成对齐的表格，并统计请求次数和用时）
using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";    // 取 ID 用它：user/list_id、department/simplelist
string appSecret = "自建应用的Secret";       // 读详情用它：user/get、department/get

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
var watch = Stopwatch.StartNew();
int requests = 0;   // 每发一个请求加 1，用来估算人多时的用时

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}"); requests++;
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}"); requests++;
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

var deptList = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}"); requests++;
if ((int)deptList!["errcode"]! != 0) { Console.WriteLine(deptList.ToJsonString()); return; }

var deptNames = new Dictionary<int, string>();
foreach (var d in deptList["department_id"]!.AsArray())
{
    int id = (int)d!["id"]!;
    var dj = await http.GetFromJsonAsync<JsonNode>($"department/get?access_token={appToken}&id={id}"); requests++;
    if ((int)dj!["errcode"]! != 0) { Console.WriteLine($"读取部门 {id} 失败：{dj.ToJsonString()}"); continue; }
    deptNames[id] = (string)dj["department"]!["name"]!;
}

var resp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 }); requests++;
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }
if (((string?)page["next_cursor"] ?? "") != "")
    Console.WriteLine("注意：还有记录没有取到，本程序只适用于记录不超过 10000 条的企业");
var userIds = page["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct().ToList();

// ① 先把每一行放进列表，全部读完再输出，这样才知道每列要多宽
var rows = new List<string[]> { new[] { "账号", "姓名", "部门", "手机号" } };
var failed = new List<string>();
foreach (var userId in userIds)
{
    var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}"); requests++;
    if ((int)u!["errcode"]! != 0) { failed.Add($"{userId}：{u["errcode"]} {u["errmsg"]}"); continue; }

    var deptText = string.Join("、", u["department"]!.AsArray()
        .Select(x => (int)x!)
        .Select(id => deptNames.GetValueOrDefault(id, $"部门{id}")));
    rows.Add(new[] { (string)u["userid"]!, (string)u["name"]!, deptText, (string?)u["mobile"] ?? "" });
}

// ② 控制台里一个汉字占两个英文字母的宽度，PadRight 按字符数补空格会对不齐，所以自己算显示宽度
int Width(string s) => s.Sum(c => c > 0x7F ? 2 : 1);
string Pad(string s, int w) => s + new string(' ', w - Width(s));

int[] widths = Enumerable.Range(0, 4).Select(i => rows.Max(r => Width(r[i]))).ToArray();
foreach (var r in rows)
    Console.WriteLine(string.Join("  ", r.Select((cell, i) => Pad(cell, widths[i]))).TrimEnd());

Console.WriteLine($"共 {userIds.Count} 人，成功 {userIds.Count - failed.Count} 人，失败 {failed.Count} 人");
foreach (var f in failed)
    Console.WriteLine("失败：" + f);
Console.WriteLine($"请求 {requests} 次，用时 {watch.Elapsed.TotalSeconds:F1} 秒");
```

### 运行结果（模拟接口实测）

```
账号      姓名  部门                      手机号
zhangsan  张三  示例科技有限公司、销售部  13800000001
lisi      李四  销售部                    13800000002
wangwu    王五  华东区                    13800000003
zhaoliu   赵六  华东区、销售部            13800000004
sunqi     孙七  示例科技有限公司          13800000005
共 5 人，成功 5 人，失败 0 人
请求 13 次，用时 0.1 秒
```

在用等宽字体显示中文的控制台里，每一列都对齐。上面这段在网页上的对齐效果取决于浏览器的字体，以控制台为准。

用 `MOCK_FAIL_USERS=lisi` 再跑一次，李四那一行不出现，表格下面多一行 `失败：lisi：60111 userid not found, ……`，其他输出不变（模拟接口实测）。

### 拆解

| 代码 | 作用 |
|---|---|
| `rows` 先收集，最后再输出 | 每列多宽，要看完所有行才知道 |
| 第一行放表头 | 表头也参与计算列宽 |
| `int Width(string s) => s.Sum(c => c > 0x7F ? 2 : 1);` | 本地函数（写在顶级语句里的小函数），算显示宽度 |
| `Pad(s, w)` | 按显示宽度补空格，补到 `w` 格 |
| `rows.Max(r => Width(r[i]))` | 第 `i` 列最宽的那个格子，就是这一列的宽度 |
| `string.Join("  ", ...)` | 列和列之间空两格 |
| `.TrimEnd()` | 去掉最后一列补出来的空格 |
| `requests++`、`Stopwatch` | 数一数发了多少个请求、花了多久，用来估算人多时的情况（27.6） |

## 27.6 人多时要发多少请求、花多久

请求次数（`gettoken` 2 次 + `simplelist` 1 次 + `list_id` 1 次是固定的）：

| 企业规模 | department/get | user/get | 总请求数 |
|---|---|---|---|
| 示例企业：5 人、4 个部门 | 4 | 5 | 13（实测） |
| 2000 人、100 个部门 | 100 | 2000 | 2104 |

用时取决于每个请求花多少时间。程序是一个接一个地发请求，总用时约等于「请求数 × 每个请求的时间」。用模拟接口的 `MOCK_DELAY=0.2`（每个请求等 0.2 秒）实测：

```
请求 13 次，用时 2.7 秒
```

13 × 0.2 = 2.6 秒，和实测一致。按这个算法估算 2000 人的企业：

| 每个请求的时间（假设） | 2104 个请求的总用时 |
|---|---|
| 0.05 秒 | 约 1.8 分钟 |
| 0.1 秒 | 约 3.5 分钟 |
| 0.2 秒 | 约 7 分钟 |

⚠️ 真实服务器每个请求要多久未实测，和你的网络有关，表里的数字只是按假设算的。你可以在自己的企业里先跑一次，用程序最后一行的「请求 N 次，用时 X 秒」算出平均值。

**频率限制**：官方的基础频率是每个企业调同一个接口不超过每分钟 1 万次、每小时 15 万次；超过按分钟拦截的，会被屏蔽 60 秒（[访问频率限制](https://developer.work.weixin.qq.com/document/path/90312)，内容已转述）。2000 次 `user/get` 分摊在几分钟里，离每分钟 1 万次还很远。要注意的是**同一个企业的其他程序也在调 `user/get`** 时，次数是加在一起算的。万一遇到 45009，按第 12 章的办法等一会儿再试，或者等程序跑完，对失败名单里的人单独重读。

## 27.7 改坏一处试试

### 改坏 1：用 PadRight 对齐

把 `Pad(cell, widths[i])` 换成 `cell.PadRight(widths[i])`，输出（模拟接口实测）：

```
账号        姓名    部门                        手机号
zhangsan  张三    示例科技有限公司、销售部              13800000001
lisi      李四    销售部                       13800000002
wangwu    王五    华东区                       13800000003
zhaoliu   赵六    华东区、销售部                   13800000004
sunqi     孙七    示例科技有限公司                  13800000005
```

两个地方出了问题：列宽是按显示宽度算的，`PadRight` 却按字符数补，补出来的空格太多；中文越多的格子多出来的越多，所以手机号那一列参差不齐。

### 改坏 2：调用次数超过频率限制

让模拟接口在第 9 次调用以后返回 45009（`MOCK_RATE_LIMIT=9`，模拟接口的计数不含 `gettoken`），输出（模拟接口实测）：

```
账号      姓名  部门                      手机号
zhangsan  张三  示例科技有限公司、销售部  13800000001
lisi      李四  销售部                    13800000002
wangwu    王五  华东区                    13800000003
共 5 人，成功 3 人，失败 2 人
失败：zhaoliu：45009 api freq out of limit, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=45009
失败：sunqi：45009 api freq out of limit, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=45009
```

因为失败名单里带着错误码，你能分清「这个人读不到（60111）」和「调用太频繁（45009）」。前者要查账号和可见范围，后者过一会儿重读就行。

### 改坏 3：字典里查不到时直接用 `[]`

把 `deptNames.GetValueOrDefault(id, $"部门{id}")` 换成 `deptNames[id]`。所有部门都读成功时，结果和原来一样，看不出问题。

模拟接口没有让 `department/get` 单独失败的开关，所以在建完字典后加一行 `deptNames.Remove(4);`，假装部门 4 没读到（比如它不在自建应用的可见范围里）。运行（模拟接口实测）：

```
Unhandled exception. System.Collections.Generic.KeyNotFoundException: The given key '4' was not present in the dictionary.
```

读到赵六时程序就停了，后面的人都不输出，失败名单也没机会打印。换回 `GetValueOrDefault`，同样去掉部门 4，输出（模拟接口实测）：

```
zhaoliu   赵六  华东区、部门4             13800000004
```

只有这一个格子显示部门 ID，其他人照常输出。把 `deptNames.Remove(4);` 删掉。

## 27.8 出错了怎么办

本章的错误都来自那四个接口，详细的表在各自的章节里。这里列出组合起来以后最常见的几种：

| 现象或 errcode | 出在哪一步 | 原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 48009 | `user/get` 或 `department/get` | 读详情时用了通讯录同步的 token | 读详情用 `appToken` | ⚠️ 未实测 |
| 48002 等权限错误 | `user/list_id` | 取账号时用了自建应用的 token，`user/list_id` 只支持通讯录同步的 Secret（文档 96067） | 取账号用 `syncToken` | ⚠️ 未实测 |
| 60111 出现在失败名单里 | `user/get` | 账号不存在，或不在自建应用的可见范围里 | 检查可见范围（第 14 章） | 模拟接口 |
| 45009 出现在失败名单里 | `user/get` | 调用太频繁 | 等一会儿重读失败的人（第 12 章） | 模拟接口 |
| 部门列显示「部门4」 | `department/get` | 这个部门没读到名称 | 看开头打印的「读取部门 4 失败」 | 模拟接口（27.7 改坏 3） |
| 手机号整列空白 | `user/get` | 自建应用是 2022 年 6 月 20 日以后创建的 | 服务端没有办法，见第 14 章 14.2 | 模拟接口（`MOCK_SENSITIVE_HIDDEN=1`，27.3） |

## 27.9 和第 46 章的导出比，各适合什么情况

第 46 章的异步导出（`export/simple_user`、`export/user`）也能拿到全员信息：提交一个导出任务，等企业微信在后台生成加密文件，再下载、解密。两种做法对比：

| 对比项 | 本章：逐个读 | 第 46 章：异步导出 |
|---|---|---|
| 请求次数 | 约 人数 + 部门数 次（2000 人约 2100 次） | 几次：提交任务、查询结果、下载 |
| 代码量 | 本章这些，都是学过的接口 | 多出轮询任务状态、下载文件、AES 解密 |
| 拿到结果的时间 | 程序跑完就有，人少时几秒钟 | 要等后台任务完成 |
| 想要哪些字段、怎么拼 | 完全由你决定，部门名称当场拼好 | 按导出文件的格式来，部门名称要另外处理（第 47 章导出部门） |
| 一个人失败 | 只少这一个人，失败名单里写清原因 | 整个任务成功或失败 |
| 2022 年的调整 | 详情用自建应用的 Secret 读；2022 年 6 月 20 日以后新建的自建应用读不到手机号 | 导出接口也在通讯录同步新 IP 的停用名单里（文档 96079），改用自建应用的 Secret 导出（第 46 章 46.3）；2022 年 6 月 20 日以后新建的自建应用导出时同样不返回手机号等敏感字段 |

选法：**2000 人以内、要马上看到结果、想自己控制格式**，用本章的做法；**人数很多、要定期做全量备份、不在乎等几分钟**，用第 46 章的导出。

---

## 🧱 类比

把四个接口想成 SQL Server 里的三张表，本章做的就是一条三表 JOIN：

```sql
SELECT u.UserId, u.Name, STRING_AGG(d.Name, '、') AS 部门, u.Mobile
FROM Users u
JOIN UserDept ud ON ud.UserId = u.UserId     -- user/get 的 department 数组
JOIN Dept d      ON d.Id = ud.DeptId          -- 部门字典
GROUP BY u.UserId, u.Name, u.Mobile
```

| SQL | 本章的 C# |
|---|---|
| 数据库替你做 JOIN | 企业微信没有 JOIN，在 C# 内存里做 |
| `Dept` 表 | `Dictionary<int, string> deptNames` |
| `JOIN Dept d ON d.Id = ud.DeptId` | `deptNames.GetValueOrDefault(id, …)` |
| `STRING_AGG(d.Name, '、')` | `string.Join("、", …)` |
| `LEFT JOIN` 时右边为空显示 NULL | 字典里没有时显示「部门4」 |

区别是 SQL 一次查询返回，这里每个人一次 HTTP 请求。

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 两个人都显示「销售部」，其实不在同一个部门 | 部门 2 和部门 4 同名，只显示名称分不出来 | 需要区分时显示完整路径，如「华东区/销售部」（第 28 章练习 1） |
| 一个人读失败，整个程序停了，表一行都没出 | 遇到 errcode 不为 0 就 `return` 了 | 记进失败名单，`continue` 读下一个 |
| 中文表格对不齐 | `PadRight` 按字符数补空格 | 按显示宽度补（27.4） |
| 程序突然报 `KeyNotFoundException` | 用 `deptNames[id]` 查字典，某个部门没读到 | 用 `GetValueOrDefault`（27.7 改坏 3） |
| 2000 人跑了好几分钟 | 每个人一次请求，一个接一个发 | 这是正常的；人更多时考虑第 46 章的导出 |
| 用 Excel 打开 CSV，中文全是乱码 | 文件开头没有 BOM | 保存时用 `new UTF8Encoding(true)`（练习 1） |

## 🎯 动手练习

### 练习 1：保存成 CSV，用 Excel 打开

在第 2 步的基础上改：不在控制台输出表格，而是保存成 `members.csv`，第一行是表头 `账号,姓名,部门,手机号`，然后每人一行。保存时用 `new UTF8Encoding(true)`，保存后读出文件开头的 6 个字节，用十六进制输出。

先了解一下 **BOM**（Byte Order Mark，字节顺序标记）：UTF-8 文件开头可以放 3 个字节 `EF BB BF`，告诉打开它的程序「这是 UTF-8」。中文 Windows 上的 Excel 双击打开 CSV 时，没有 BOM 就按系统默认的 GBK 编码读，UTF-8 写的中文就变成乱码。

![同样的 CSV，差在文件开头的 3 个字节](images/ch27-02-文件开头的BOM.png)

**验收标准**：

- 程序输出 `已保存 N 人到 ……members.csv`，N 等于第 2 步的成功人数；
- 输出 `文件开头 6 个字节：EF-BB-BF-…`，前三个是 `EF-BB-BF`；
- 在 Windows 上双击 `members.csv`，Excel 里中文正常，部门「华东区、销售部」在一个格子里。⚠️ Excel 的打开效果沙箱里无法实机验证。

提示：`File.WriteAllLines(路径, 行列表, 编码)`；读字节用 `File.ReadAllBytes`，转十六进制用 `BitConverter.ToString`。

卡住了看文末参考答案。

## 📌 一句话总结

先建部门字典，再逐个读人，ID 换成名称；读失败的跳过，最后报告。

## 下一章

部门 2 和部门 4 都叫「销售部」，表格里分不出来。第 28 章讲 [输出组织架构树](ch28-department-tree.md)：用 parentid 把部门排成树，一眼看出它们在不同的上级下面。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：数据部分和第 2 步一样，只是把每一行用逗号连起来放进 `lines`。格子里有逗号或双引号时要用双引号包起来（CSV 的规则），否则 Excel 会把一个格子拆成两列；部门之间用的是顿号，不是逗号，所以不受影响。最后用带 BOM 的编码一次写入。

```csharp
// Ch27Demo\Program.cs（练习参考答案：保存成 CSV，用 Excel 打开）
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";    // 取 ID 用它：user/list_id、department/simplelist
string appSecret = "自建应用的Secret";       // 读详情用它：user/get、department/get

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

var deptList = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}");
if ((int)deptList!["errcode"]! != 0) { Console.WriteLine(deptList.ToJsonString()); return; }
var deptNames = new Dictionary<int, string>();
foreach (var d in deptList["department_id"]!.AsArray())
{
    int id = (int)d!["id"]!;
    var dj = await http.GetFromJsonAsync<JsonNode>($"department/get?access_token={appToken}&id={id}");
    if ((int)dj!["errcode"]! != 0) { Console.WriteLine($"读取部门 {id} 失败：{dj.ToJsonString()}"); continue; }
    deptNames[id] = (string)dj["department"]!["name"]!;
}

var resp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }
var userIds = page["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct().ToList();

// CSV 里一个格子含逗号或双引号时，要用双引号包起来，里面的双引号写两次
string Csv(string s) => s.Contains(',') || s.Contains('"') ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;

var lines = new List<string> { "账号,姓名,部门,手机号" };
var failed = new List<string>();
foreach (var userId in userIds)
{
    var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
    if ((int)u!["errcode"]! != 0) { failed.Add($"{userId}：{u["errcode"]} {u["errmsg"]}"); continue; }
    var deptText = string.Join("、", u["department"]!.AsArray()
        .Select(x => (int)x!)
        .Select(id => deptNames.GetValueOrDefault(id, $"部门{id}")));
    string[] cells = { (string)u["userid"]!, (string)u["name"]!, deptText, (string?)u["mobile"] ?? "" };
    lines.Add(string.Join(",", cells.Select(Csv)));
}

// new UTF8Encoding(true)：文件开头写 3 个字节 EF BB BF（BOM），Excel 看到它才按 UTF-8 打开
File.WriteAllLines("members.csv", lines, new UTF8Encoding(true));

Console.WriteLine($"已保存 {lines.Count - 1} 人到 {Path.GetFullPath("members.csv")}");
foreach (var f in failed)
    Console.WriteLine("失败：" + f);

// 检查文件开头的字节，确认 BOM 写进去了
var head = File.ReadAllBytes("members.csv").Take(6).ToArray();
Console.WriteLine($"文件开头 6 个字节：{BitConverter.ToString(head)}");
```

模拟接口实测输出：

```
已保存 5 人到 /tmp/wecomrun.WjFu/members.csv
文件开头 6 个字节：EF-BB-BF-E8-B4-A6
```

`EF-BB-BF` 是 BOM，`E8-B4-A6` 是「账」字。文件内容（实测）：

```
账号,姓名,部门,手机号
zhangsan,张三,示例科技有限公司、销售部,13800000001
lisi,李四,销售部,13800000002
wangwu,王五,华东区,13800000003
zhaoliu,赵六,华东区、销售部,13800000004
sunqi,孙七,示例科技有限公司,13800000005
```

用 `MOCK_FAIL_USERS=lisi` 运行时，输出「已保存 4 人」，文件里没有李四那一行，下面多一行「失败：lisi：60111 ……」（模拟接口实测）。

对比实验（模拟接口实测）：

| 写法 | 文件开头 6 个字节 |
|---|---|
| `File.WriteAllLines("members.csv", lines, new UTF8Encoding(true))` | `EF-BB-BF-E8-B4-A6` |
| `File.WriteAllLines("members.csv", lines, new UTF8Encoding(false))` | `E8-B4-A6-E5-8F-B7` |
| `File.WriteAllLines("members.csv", lines)`（不指定编码） | `E8-B4-A6-E5-8F-B7` |

不指定编码时，.NET 写的是**不带 BOM** 的 UTF-8，这就是「代码没报错，Excel 打开却是乱码」最常见的原因。

文件位置：在 Windows 上用 `dotnet run` 运行时，在项目文件夹 `D:\wecom-study\Ch27Demo\members.csv`；在 VS 里按 `Ctrl+F5` 时在 `bin\Debug\net10.0` 下，以程序输出的路径为准。
