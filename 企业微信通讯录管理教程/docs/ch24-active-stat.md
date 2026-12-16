# 第 24 章 查询活跃成员数

> ⚠️ **先看这一段**：本章的接口 `user/get_active_stat`（获取企业活跃成员数）在**现在的官方文档目录里已经找不到了**。文档编号 92714 的页面打开是空的，「通讯录管理 → 成员管理」的目录里也没有这一篇（2026 年 12 月核对）。本章的接口格式依据的是网页存档里 2022 年 5 月的版本。真实服务器现在还能不能调这个接口，用假 access_token 测不出来（24.3 说明了原因），⚠️ 未实机验证。如果你在真实企业里调用得到 `48005`（API 接口已废弃）之类的错误，说明接口已经下线，就不要再用了。

## 这一章解决什么问题

前两章你给员工发了邀请、生成了加入二维码。领导会问：「到底有多少人真的在用企业微信？」通讯录里有 2000 人，不等于 2000 人每天都在用。这一章用 `user/get_active_stat` 查某一天的活跃成员数，再用 C# 的 `DateTime` 算出「昨天」「最近 7 天」这些日期。

## 开始之前

- 前面几章你已经会了：
  - 第 5 章：取 access_token；
  - 第 7 章：用 `PostAsJsonAsync` 发 POST 请求；
  - 第 22 章：`status` 是 1 的成员是「已激活」。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：35 分钟。

本章的新概念有两个：**活跃**、**日期格式字符串**。

---

## 24.1 这个接口是做什么的

**白话定义**：`user/get_active_stat` 返回企业在**某一天**的活跃成员数，只有一个数字。

**用在什么场景**：

| 场景 | 做法 |
|---|---|
| 每天早上发一条「昨天活跃人数」给管理层 | 程序每天跑一次，查昨天的数 |
| 推广企业微信一段时间后，看使用情况有没有上升 | 查最近 7 天或 30 天，每天一个数，画成折线 |
| 和已激活人数比一比 | 已激活 2000 人、活跃 800 人，说明很多人激活后不怎么用 |

**什么时候不该用它**：

| 情况 | 应该怎么办 |
|---|---|
| 你想知道**谁**活跃、谁不活跃 | 这个接口只给总数，不给名单。目前没有通讯录接口能查某个人哪天用过企业微信 |
| 你想知道谁激活了 | 用第 14 章 `user/get` 的 `status`（1 已激活、4 未激活），这和「活跃」是两回事（24.2） |
| 你要查一个多月以前的数 | 只能查 30 天以内的（24.3）。要长期保存，就每天查一次，存进自己的数据库 |
| 你要可靠的、长期可用的统计 | 这个接口已经不在现行文档里了（见本章开头），重要的报表不要依赖它 |

## 24.2 原理：「激活」和「活跃」不是一回事

第 22 章的「激活」是一次性的：一个人第一次登录企业微信，`status` 从 4 变成 1，以后一直是 1。「活跃」（active，某一天用过企业微信）是**按天算**的：今天用了就算今天活跃，明天没用，明天就不算。

| | 激活 | 活跃 |
|---|---|---|
| 是什么 | 本人第一次登录，进入企业 | 某一天用过企业微信 |
| 会不会变回去 | 一般不会（除非禁用、退出） | 每天重新算 |
| 怎么查 | 第 14 章 `user/get` 的 `status`，逐个人查 | 本章接口，按天查总数 |
| 一个人的结果 | 1 或 4 | 查不到个人，只有全企业的总数 |

所以通常有：**活跃人数 ≤ 已激活人数 ≤ 通讯录人数**。

「用过」到底指什么（打开 App 就算，还是要发过消息、进过工作台），2022 年版文档只写了返回值是「活跃成员数」，**没有定义**（⚠️ 未核实）。给领导汇报时，不要自己编一个定义，写「企业微信接口返回的活跃成员数」即可。

## 24.3 接口的原始格式

### 请求

```
POST https://qyapi.weixin.qq.com/cgi-bin/user/get_active_stat?access_token=ACCESS_TOKEN
```

请求体（JSON）：

```json
{
  "date": "2026-12-15"
}
```

| 参数 | 位置 | 必填 | 说明 |
|---|---|---|---|
| access_token | 网址 | 是 | 第 5 章取得的调用凭证 |
| date | 请求体 | 是 | 要查哪一天，字符串，格式 `yyyy-MM-dd`（文档示例是 `"2020-03-27"`）。**最长支持获取 30 天前的数据** |

**权限**：2022 年版文档写的是「仅通讯录同步助手可调用」，也就是只能用**通讯录同步**的 Secret。

### 返回

```json
{
  "errcode": 0,
  "errmsg": "ok",
  "active_cnt": 100
}
```

| 字段 | 类型 | 说明 |
|---|---|---|
| errcode | 数字 | 0 表示成功（第 9 章） |
| errmsg | 字符串 | 成功时是 `ok` |
| active_cnt | 数字 | 这一天的活跃成员数 |

格式依据官方文档「获取企业活跃成员数」的 [2022 年 5 月网页存档](http://web.archive.org/web/20220526181947/https://developer.work.weixin.qq.com/document/path/92714)（内容已转述）。原地址 [document/path/92714](https://developer.work.weixin.qq.com/document/path/92714) 现在打开是空白页。

### 文档没说清的地方

| 问题 | 情况 |
|---|---|
| 「30 天前」含不含第 30 天当天 | 文档没写（⚠️ 未核实）。本章按「今天往前数 30 天以内」处理，模拟接口也这样实现 |
| 能不能查今天 | 文档没写（⚠️ 未核实）。今天还没过完，就算能查，数字也不完整，本章只查到昨天 |
| 日期按哪个时区算 | 文档没写（⚠️ 未核实）。企业微信是国内服务，一般按北京时间理解；你的程序如果跑在时区不是北京时间的服务器上，`DateTime.Today` 算出的「昨天」可能差一天 |
| 日期格式不对、超过 30 天时返回什么错误码 | 文档没写（⚠️ 未核实）。模拟接口返回 40058（不合法的参数），这是模拟接口自定的 |

### 为什么假 access_token 测不出接口还在不在

用 curl 带假 access_token 调本接口，真实服务器返回 40014（invalid access_token）。但带假 access_token 调一个**根本不存在**的地址 `user/get_active_statxx`，返回的也是 40014。真实服务器先检查 access_token，后找接口，所以假 token 区分不出接口是否下线。

## 24.4 原理：日期怎样变成字符串

接口要的是 `"2026-12-15"` 这样的字符串。C# 里从「今天」得到「昨天的字符串」分三步：

![date 只能是 30 天以内的某一天，格式 yyyy-MM-dd](images/ch24-01-能查哪些日期.png)

| 代码 | 得到 | 说明 |
|---|---|---|
| `DateTime.Today` | 今天 0 点 | 只要日期，时间部分是 00:00:00。`DateTime.Now` 带当前时间，这里用不上 |
| `.AddDays(-1)` | 昨天 0 点 | 负数就是往前推。跨月、跨年（1 月 1 日减 1 天是去年 12 月 31 日）它自己处理 |
| `.ToString("yyyy-MM-dd")` | `"2026-12-15"` | **日期格式字符串**（format string，告诉 `ToString` 每一位写成什么样） |

格式字符串里每个字母的意思：

| 写法 | 意思 | 例子 |
|---|---|---|
| `yyyy` | 4 位年份 | 2026 |
| `MM` | 2 位月份，**大写** | 03、12 |
| `dd` | 2 位日 | 05、15 |
| `mm` | 2 位**分钟**，小写 | 0 点整时是 00 |
| `HH` | 24 小时制的小时 | 09、17 |

大小写写错，编译器不会报错，只是结果不对（24.7 改坏 1）。这和 SQL Server 的 `FORMAT(GETDATE(), 'yyyy-MM-dd')` 用的是同一套写法，因为 `FORMAT` 本来就是调 .NET 实现的。

## 24.5 第 1 步：先查固定的一天

### 建项目

在 VS 2026 里新建 C# 控制台应用，项目名称 `Ch24Demo`，位置 `D:\wecom-study`，框架选「.NET 10.0」，「不使用顶级语句」不要勾（步骤同第 13 章）。⚠️ VS 界面操作未实机验证。命令行：

```
PS D:\wecom-study> dotnet new console -n Ch24Demo
```

### 代码

日期先写死。代码里的 `2026-12-14` 是编写本章时的前两天，你运行时要改成 30 天以内的某一天：

```csharp
// Ch24Demo\Program.cs（第 1 步：查某一天的活跃成员数，先看返回）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 日期写死一天试试。只能查 30 天以内的，运行前改成最近的日期
var resp = await http.PostAsJsonAsync($"user/get_active_stat?access_token={token}", new { date = "2026-12-14" });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 先看原始 JSON
Console.WriteLine(result!.ToJsonString());
```

### 运行

```
PS D:\wecom-study\Ch24Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
{"errcode":0,"errmsg":"ok","active_cnt":4}
```

⚠️ 真实企业的成功输出未实机验证。模拟接口里的活跃数是虚构的：工作日返回已激活的人数（示例企业 5 人里李四未激活，所以是 4），周六返回 2，周日返回 1，只是为了让每天的结果不一样。

### 拆解

| 代码 | 作用 |
|---|---|
| `new { date = "2026-12-14" }` | 请求体 `{"date":"2026-12-14"}`。日期在 JSON 里是**字符串**，不是 JSON 的日期类型（JSON 没有日期类型） |
| `user/get_active_stat` | POST 请求。注意不是 GET，参数在请求体里 |

## 24.6 第 2 步：算出昨天的日期再查

`Program.cs` 整个替换成：

```csharp
// Ch24Demo\Program.cs（第 2 步：算出昨天的日期，查昨天的活跃成员数）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 今天 0 点减 1 天就是昨天。格式必须是 yyyy-MM-dd：MM 大写是月，小写 mm 是分钟
string date = DateTime.Today.AddDays(-1).ToString("yyyy-MM-dd");

var resp = await http.PostAsJsonAsync($"user/get_active_stat?access_token={token}", new { date });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }

// ③ active_cnt 是数字
int count = (int)result["active_cnt"]!;
Console.WriteLine($"{date} 活跃成员 {count} 人");
```

### 运行结果（模拟接口实测，运行日期 2026-12-16）

```
2026-12-15 活跃成员 4 人
```

模拟接口收到的请求体：

```
{"date":"2026-12-15"}
```

你运行时，日期是你运行那天的前一天。

### 拆解

| 代码 | 作用 |
|---|---|
| `DateTime.Today.AddDays(-1).ToString("yyyy-MM-dd")` | 24.4 讲的三步写成一行 |
| `new { date }` | 匿名对象的简写：属性名和变量名都是 `date` 时，可以只写一次，等于 `new { date = date }` |
| `(int)result["active_cnt"]!` | `active_cnt` 是 JSON 数字，直接转成 `int` |

## 24.7 改坏一处试试

### 改坏 1：MM 写成 mm

把 `ToString("yyyy-MM-dd")` 写成 `ToString("yyyy-mm-dd")`。模拟接口收到的请求体（模拟接口实测）：

```
{"date":"2026-00-15"}
```

返回：

```
{"errcode":40058,"errmsg":"invalid date, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40058"}
```

`mm` 是分钟，`DateTime.Today` 是 0 点，所以月份位置变成了 `00`，好歹会报错。更危险的是用 `DateTime.Now` 时：月份位置是运行那一刻的分钟数，9 点 12 分运行得到 `2026-12-15`，碰巧对了；9 点 05 分运行得到 `2026-05-15`，是一个合法但错误的日期。（⚠️ 真实服务器对错误日期返回什么错误码未核实，40058 是模拟接口自定的。）

### 改坏 2：直接把 DateTime 放进匿名对象

偷懒不转字符串：

```csharp
var resp = await http.PostAsJsonAsync($"user/get_active_stat?access_token={token}", new { date = DateTime.Today.AddDays(-1) });
```

模拟接口收到的请求体（模拟接口实测，沙箱的时区是 UTC）：

```
{"date":"2026-12-15T00:00:00+00:00"}
```

返回 40058（同样是模拟接口自定的错误码）。`System.Text.Json` 把 `DateTime` 序列化成 ISO 8601 格式，带上了时间和时区。在北京时间的电脑上，后面是 `+08:00`。接口要的是只有日期的字符串，所以日期一定要自己 `ToString`。

### 改坏 3：查 40 天前

把 `AddDays(-1)` 改成 `AddDays(-40)`，请求体是 `{"date":"2026-11-06"}`，返回（模拟接口实测）：

```
{"errcode":40058,"errmsg":"date out of range, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40058"}
```

模拟接口按文档的「最长支持获取 30 天前数据」拒绝了这个请求。真实服务器是报错、还是返回 0，⚠️ 未核实。如果是返回 0，你的报表就会出现一段「活跃 0 人」，看起来像没人用，其实是查不到。所以程序里最好自己先限制在 30 天以内。

## 24.8 出错了怎么办

| errcode | errmsg（开头部分） | 原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40013 | invalid corpid | 企业 ID 填错 | 到管理后台「我的企业」页面最下方复制企业 ID | ✅ 真实服务器 |
| 41001 | access_token missing | 网址里没有 `access_token` 参数 | 检查 `?access_token=` 的拼写 | ✅ 真实服务器 |
| 40014 | invalid access_token | access_token 不对 | 重新调 `gettoken` 取 | ✅ 真实服务器 |
| （未知） | | date 格式不对，或超过 30 天 | 用 `ToString("yyyy-MM-dd")`，只查 30 天以内 | ⚠️ 未核实，模拟接口返回 40058 |
| 48002 | api forbidden | 用了自建应用的 Secret | 换成通讯录同步的 Secret | ⚠️ 未实测 |
| 48005 | （API 接口已废弃） | 接口已经下线（见本章开头） | 不要再用这个接口 | ⚠️ 未实测，全局错误码里有这个码，本接口是否返回它不确定 |
| 60020 | not allow to access from your ip | 电脑的公网 IP 不在企业可信IP里 | 按第 4 章添加 IP | ⚠️ 未实测 |

---

## 🧱 类比

把这个接口想成一张只开放「按天汇总」视图的统计表：

| 企业微信 | 数据库里的对应写法 |
|---|---|
| 本接口 | `SELECT ActiveCnt FROM DailyActiveStat WHERE StatDate = '2026-12-15'` |
| 只能查 30 天 | 这张表只保留最近 30 天，更早的被定期清掉了 |
| 不给名单 | 你只有这个汇总视图的权限，看不到明细表 |
| `ToString("yyyy-MM-dd")` | 你在 ADO.NET 里拼 SQL 时把日期写成 `'2026-12-15'`，而不是依赖 `DateTime.ToString()` 的默认格式 |

最后一行你应该很熟悉：在 WebForm 里把 `DateTime.ToString()` 直接拼进 SQL，换一台区域设置不同的服务器就出错。这里是同一个问题。

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 日期月份是 00 或者很奇怪的数 | `MM` 写成了 `mm`（分钟） | 月份用大写 `MM` |
| 在自己电脑上正常，换一台电脑就报错 | 用了不带格式的 `ToString()`，结果随区域设置变化：沙箱（en-US）得到 `12/15/2026 12:00:00 AM`，zh-CN 得到 `2026/12/15 上午12:00:00`（沙箱用 ICU 实测，Windows 上可能略有不同） | 总是写 `ToString("yyyy-MM-dd")` |
| 请求体里日期带着 `T00:00:00+08:00` | 把 `DateTime` 直接放进了匿名对象 | 先转成字符串再放 |
| 程序在海外服务器上跑，查到的「昨天」差一天 | `DateTime.Today` 用的是服务器本机时区 | 用北京时间算：`TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "China Standard Time")`（Windows 上的时区 ID，⚠️ 未实机验证） |
| 想补一个多月前的报表，查不到 | 只能查 30 天以内 | 每天查一次存进自己的数据库 |

## 🎯 动手练习

### 练习：查最近 7 天每天的活跃数

从 7 天前查到昨天，每天一行，输出日期、星期几、活跃人数；最后输出 7 天的平均值。

**验收标准**：

- 输出 7 行，日期从早到晚，最后一行是昨天；
- 每行格式是 `2026-12-15 周二  4 人`，星期几用中文；
- 最后一行是 `平均每天 X.X 人`，保留 1 位小数；
- 某一天查询失败时，输出这一天的错误，继续查下一天，平均值只算成功的天数。

提示：`for` 循环里用 `AddDays(-daysAgo)`；星期几可以用格式字符串 `ddd` 加中文的 `CultureInfo`。

卡住了看文末参考答案。

## 📌 一句话总结

活跃数按天查，日期用 `ToString("yyyy-MM-dd")`，只能查 30 天内，接口已不在现行文档里。

## 下一章

成员部分到这里就讲完了。从第 25 章开始讲部门：先用 `department/simplelist` 读取全部部门的 ID，见 [第 25 章](ch25-list-department-ids.md)。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习参考答案

思路：`daysAgo` 从 7 循环到 1，每次算出那一天、转成字符串、调接口；成功的数放进列表，最后用 LINQ 的 `Average()` 求平均。

```csharp
// Ch24Demo\Program.cs（练习参考答案：查最近 7 天每天的活跃成员数）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// 从 7 天前查到昨天，按日期从早到晚输出；今天还没过完，不查
var counts = new List<int>();
for (int daysAgo = 7; daysAgo >= 1; daysAgo--)
{
    DateTime day = DateTime.Today.AddDays(-daysAgo);
    string date = day.ToString("yyyy-MM-dd");

    var resp = await http.PostAsJsonAsync($"user/get_active_stat?access_token={token}", new { date });
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"{date} 查询失败：{result.ToJsonString()}"); continue; }

    int count = (int)result["active_cnt"]!;
    counts.Add(count);
    // ddd 输出星期几的缩写；指定中文区域，在任何电脑上都显示「周一」这样的写法
    Console.WriteLine($"{date} {day.ToString("ddd", new System.Globalization.CultureInfo("zh-CN"))}  {count} 人");
}
if (counts.Count > 0)
    Console.WriteLine($"平均每天 {counts.Average():F1} 人");
```

模拟接口实测输出（运行日期 2026-12-16，星期三）：

```
2026-12-09 周三  4 人
2026-12-10 周四  4 人
2026-12-11 周五  4 人
2026-12-12 周六  2 人
2026-12-13 周日  1 人
2026-12-14 周一  4 人
2026-12-15 周二  4 人
平均每天 3.3 人
```

模拟接口收到 7 次请求，`date` 依次是 `2026-12-09` 到 `2026-12-15`。周末的数是模拟接口虚构的（24.5），你在真实企业里看到的数会不同。

| 代码 | 作用 |
|---|---|
| `for (int daysAgo = 7; daysAgo >= 1; daysAgo--)` | 倒着数，输出的日期就是从早到晚 |
| `day.ToString("ddd", new CultureInfo("zh-CN"))` | `ddd` 是星期几的缩写。指定 zh-CN，不管电脑的区域设置是什么，都输出「周三」这样的中文 |
| `continue` | 某一天失败时不中断，接着查下一天 |
| `counts.Average():F1` | `Average()` 返回 double，`:F1` 保留 1 位小数。(4+4+4+2+1+4+4) ÷ 7 ≈ 3.3 |

7 天要调 7 次接口，离频率限制很远。想查 30 天，把 7 改成 30 即可，但注意 24.3 说的边界问题：第 30 天当天能不能查 ⚠️ 未核实。
