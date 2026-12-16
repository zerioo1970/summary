# 第 35 章 列出全部标签

## 这一章解决什么问题

第 33、34 章改名、删除都要先知道 tagid，可是人记得的是名称「管理层」，不是数字 1。这一章用 `tag/list` 一次取回企业里的全部标签，每个标签给出 tagid 和名称。练习 1 用它做「按名称找 tagid」，第 36–38 章读成员、加人、去人都会用到。

## 开始之前

- 前面几章你已经会了：
  - 第 6 章：用 `GetFromJsonAsync` 发 GET 请求，用 `JsonNode` 按字段名取值；
  - 第 13 章：返回里是数组时用 `AsArray()` 遍历；出错的返回里也可能带空数组，所以先判断 `errcode`；
  - 第 32、33 章：tagid、tagname 是什么，标签只有创建者能改、能删。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：30 分钟。

本章的新概念只有一个：**看得到不等于改得了**（读标签和写标签的权限范围不同）。

---

## 35.1 这个接口是做什么的

**白话定义**：`tag/list`（获取标签列表）返回企业里全部标签的 tagid 和名称。不需要任何参数，一次全部返回。

**用在什么场景**：

| 场景 | 怎么用 |
|---|---|
| 按名称找 tagid | 遍历列表，名称相同的那一项就是（本章练习 1，第 36–38 章要用） |
| 改名前查重 | 看新名称是不是已经被别的标签用了（第 33 章练习 2） |
| 改名、删除后核对 | 再列一次，看结果对不对（第 33、34 章第 1、2 步） |
| 清理标签 | 列出全部，找出测试时建的、没用的（练习 2 按关键字搜索） |

**什么时候不该用它**：

| 情况 | 应该用什么 |
|---|---|
| 要看某个标签里有哪些人 | 第 36 章 `tag/get`，`tag/list` 不返回成员 |
| 要知道某个人身上有哪些标签 | 没有直接的接口。要逐个标签调 `tag/get` 再筛选；`user/get` 的返回里没有标签字段 |
| 要导出全部标签的成员 | 第 48 章的异步导出 |

## 35.2 原理：看得到不等于改得了

官方文档对读标签列表的权限写的是：自建应用或通讯录同步都能获取**所有**标签；第三方应用只能获取自己建的（来源：[获取标签列表](https://developer.work.weixin.qq.com/document/path/90216)，内容已转述）。`tag/list` 也不在 2022 年通讯录同步停用的接口名单里（来源：[通讯录同步接口调整](https://developer.work.weixin.qq.com/document/path/96079)，内容已转述），所以用通讯录同步的 Secret，从新加的可信 IP 也能调。

可是第 33 章讲过，改、删只能操作自己建的标签（通讯录同步还能操作超级管理组在后台建的）。两边一对比：

![tag/list 看得到，不等于改得了](images/ch35-02-谁能看到哪些标签.png)

| 你拿到的 tagid | 能不能直接去改、删、加人 |
|---|---|
| 用通讯录同步的 Secret 建的（第 32 章） | 能 |
| 超级管理组在后台建的 | 按全局错误码 81011 的说明，用通讯录同步的 Secret 能（⚠️ 未实机验证） |
| 某个自建应用建的 | 不能，会报无权限（第 33 章 33.8，⚠️ 具体错误码未实测） |

`tag/list` 的返回里不标注创建者，所以「列表里有」只说明标签存在，不说明你有权限改它。⚠️ 两种 Secret 返回的范围相同，依据是官方文档，没有在真实企业里对比过。

## 35.3 接口的原始格式

### 请求

```
GET https://qyapi.weixin.qq.com/cgi-bin/tag/list?access_token=ACCESS_TOKEN
```

| 参数 | 位置 | 必填 | 说明 |
|---|---|---|---|
| access_token | 网址 | 是 | 通讯录同步或自建应用的 Secret 换来的都可以（35.2） |

没有别的参数，也没有分页参数。

### 返回

```json
{
  "errcode": 0,
  "errmsg": "ok",
  "taglist": [
    { "tagid": 1, "tagname": "管理层" },
    { "tagid": 2, "tagname": "华东区项目组" }
  ]
}
```

| 字段 | 类型 | 说明 |
|---|---|---|
| errcode | 数字 | 0 表示成功 |
| errmsg | 字符串 | 成功时是 `ok` |
| taglist | 数组 | 全部标签，每一项两个字段 |
| taglist[].tagid | 数字 | 标签 ID |
| taglist[].tagname | 字符串 | 标签名称，企业内不重复 |

格式依据官方文档 [获取标签列表](https://developer.work.weixin.qq.com/document/path/90216)（内容已转述）。

### 为什么一次就能取完

官方文档 [创建标签](https://developer.work.weixin.qq.com/document/path/90210) 写明企业的标签总数不能超过 3000 个，每个标签只有两个字段，一次返回也不大。返回里没有 `next_cursor` 一类的字段，不用像第 13 章那样检查「还有数据」。

![tag/list：一次返回全部标签，每个标签只有两个字段](images/ch35-01-taglist的结构.png)

| 注意 | 说明 |
|---|---|
| tagid 不一定连续 | 删除过的标签留下空号（第 34 章），新建时也可以自己指定 tagid（第 32 章）。不要用「1 到 N」去猜 |
| 没有成员 | 标签里有谁，用第 36 章 `tag/get` |
| 顺序 | 官方文档没有说按什么排序。⚠️ 未核实，需要排序时自己 `OrderBy` |

## 35.4 第 1 步：先看看返回了什么

### 建项目

```
PS D:\wecom-study> dotnet new console -n Ch35Demo
```

⚠️ VS 2026 界面操作未实机验证，步骤见第 13 章。

### 代码

```csharp
// Ch35Demo\Program.cs（第 1 步：先看看 tag/list 返回了什么）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 自建应用的 Secret 也能读到全部标签（35.2）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② tag/list 是 GET，除了 access_token 没有别的参数
var json = await http.GetFromJsonAsync<JsonNode>($"tag/list?access_token={token}");
Console.WriteLine(json!.ToJsonString());
```

### 运行

```
PS D:\wecom-study\Ch35Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
{"errcode":0,"errmsg":"ok","taglist":[{"tagid":1,"tagname":"\u7BA1\u7406\u5C42"},{"tagid":2,"tagname":"\u534E\u4E1C\u533A\u9879\u76EE\u7EC4"}]}
```

⚠️ 真实企业的成功输出未实机验证。

`\u7BA1\u7406\u5C42` 就是「管理层」，原因见第 26 章 26.4。下一步按字段取出来就是正常的中文。

## 35.5 第 2 步：取出 tagid 和名称

`Program.cs` 整个替换成：

```csharp
// Ch35Demo\Program.cs（第 2 步：逐个取出 tagid 和 tagname）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 自建应用的 Secret 也能读到全部标签（35.2）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 读全部标签。出错时返回里也可能带一个空的 taglist，所以先判断 errcode（35.6 改坏 1）
var json = await http.GetFromJsonAsync<JsonNode>($"tag/list?access_token={token}");
if ((int)json!["errcode"]! != 0) { Console.WriteLine(json.ToJsonString()); return; }

// ③ taglist 是数组，每一项只有 tagid（数字）和 tagname（字符串）
var taglist = json["taglist"]!.AsArray();
Console.WriteLine($"企业里共 {taglist.Count} 个标签：");
foreach (var t in taglist)
{
    int tagId = (int)t!["tagid"]!;
    string tagName = (string)t["tagname"]!;
    Console.WriteLine($"{tagId}\t{tagName}");
}
```

### 运行结果（模拟接口实测）

```
企业里共 2 个标签：
1	管理层
2	华东区项目组
```

### 拆解

| 代码 | 作用 |
|---|---|
| 先判断 `errcode` | 不带 access_token 时，返回里也带一个空的 `taglist`（35.6 改坏 1），不判断就会当成「没有标签」 |
| `json["taglist"]!.AsArray()` | `taglist` 是数组，`AsArray()` 后可以 `foreach`、`Count` |
| `(int)t!["tagid"]!` | tagid 是 JSON 数字，用 `(int)` 取。后面拼网址、放进请求体都用这个 `int` |
| `(string)t["tagname"]!` | 名称是 JSON 字符串，用 `(string)` 取 |

## 35.6 改坏一处试试

以下都在第 2 步的代码上改。

### 改坏 1：网址里的 access_token 拼错

把 `tag/list?access_token=` 写成 `tag/list?acess_token=`。真实服务器的返回（用 curl 实测）：

```
{"errcode":41001,"errmsg":"access_token missing, hint: [1797439475378850837984951], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=41001","taglist":[]}
```

和第 13 章的 `user/list_id` 一样，出错的返回里**带了一个空的 `taglist`**。程序先判断了 `errcode`，所以直接打印这段 JSON 结束（模拟接口实测，输出同上，hint 和 IP 是模拟的）。

再把判断 `errcode` 的那一行删掉，输出（模拟接口实测）：

```
企业里共 0 个标签：
```

看起来像「企业里没有标签」，其实是调用出错了。实测还发现：access_token 写对但值不对（40014）时，真实服务器的返回里**没有** `taglist`，这时删掉判断的程序会在 `json["taglist"]!.AsArray()` 抛 `NullReferenceException`（模拟接口按真实服务器的格式返回，实测如此）。同一个接口，出错时返回里有没有数据字段并不固定，所以先判断 `errcode`。

### 改坏 2：把 tagid 当字符串取

把 `int tagId = (int)t!["tagid"]!;` 改成：

```csharp
    string tagId = (string)t!["tagid"]!;
```

运行结果（模拟接口实测）：

```
企业里共 2 个标签：
Unhandled exception. System.InvalidOperationException: An element of type 'Number' cannot be converted to a 'System.String'.
```

tagid 在 JSON 里是数字 `1`，不是字符串 `"1"`。`JsonNode` 不会自动把数字转成字符串。要字符串就先 `(int)` 取出来再 `.ToString()`，或者直接把 `t!["tagid"]` 放进 `$"..."` 里输出（第 32 章第 2 步就是这样写的）。

### 改坏 3：字段名写错

把 `json["taglist"]` 写成 `json["taglists"]`。运行结果（模拟接口实测）：

```
Unhandled exception. System.NullReferenceException: Object reference not set to an instance of an object.
```

没有这个字段时 `json["taglists"]` 是 `null`，后面的 `!` 只是告诉编译器「我保证不是 null」，运行时并不检查，`AsArray()` 就抛了异常。字段名照文档写，一个字母都不能差。

## 35.7 出错了怎么办

| errcode | 含义 | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40014 | 不合法的 access_token | token 复制错 | 重新调 `gettoken` | ✅ 真实服务器 |
| 41001 | 缺少 access_token | 网址里 `access_token=` 拼错。返回里带空的 `taglist` | 检查网址 | ✅ 真实服务器 |
| 42001 | access_token 已过期 | 超过 7200 秒 | 重新取，见第 10 章 | ⚠️ 未实测 |
| 60020 | 不安全的访问 IP | 公网 IP 不在可信 IP 里 | 第 4 章；用自建应用的 Secret 时，在应用详情页配置 | ⚠️ 未实测 |

真实服务器用假 access_token 调 `tag/list` 的返回（✅ 实测）：

```
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797438951489062083025631], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
```

`tag/list` 没有业务参数，所以除了凭证和 IP，基本不会出别的错。错误码的含义依据官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)（内容已转述）。

---

## 🧱 类比

| 企业微信 | SQL Server |
|---|---|
| `tag/list` | `SELECT TagId, TagName FROM Tag`，没有 `WHERE`、没有分页 |
| 按名称找 tagid（练习 1） | `SELECT TagId FROM Tag WHERE TagName = N'管理层'`，`TagName` 有唯一约束，最多一行 |
| 按关键字搜索（练习 2） | `WHERE TagName LIKE N'%华东%'` |
| 看得到不等于改得了 | 像是给账号授了 `SELECT` 权限，`UPDATE`、`DELETE` 却只能作用于 `CreatedBy = 自己` 的行 |

区别是这里的「WHERE」要在 C# 里自己写：接口不支持按名称查询，只能全部取回来再筛。

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 输出「共 0 个标签」 | 调用出错了，出错的返回里带了空的 `taglist`（35.6 改坏 1） | 先判断 `errcode` |
| 列表里有这个标签，改名、删除却报无权限 | 标签不是你这个 Secret 建的（35.2） | 用建它的 Secret；超级管理组在后台建的用通讯录同步的 Secret |
| 按名称找不到，名称明明一样 | 输入的名称带前后空格，或者全角半角不同 | `Trim()`；全角半角要人工核对 |
| 用 1 到 N 循环调 `tag/get`，中间报 40068 | tagid 不连续，删除过的标签留下空号 | 先用 `tag/list` 拿到真实的 tagid |
| 想从列表里看出标签有几个人 | `tag/list` 不返回成员 | 第 36 章 `tag/get` |

## 🎯 动手练习

### 练习 1：按名称找 tagid

从命令行传入标签名称，输出它的 tagid：`dotnet run -- 管理层`。第 36–38 章会直接用到这段代码。

**验收标准**：

- `dotnet run -- 管理层` 输出 `「管理层」的 tagid 是 1`；
- `dotnet run -- " 华东区项目组 "`（前后带空格）输出 `「华东区项目组」的 tagid 是 2`；
- `dotnet run -- 管理`（只是名称的一部分）输出 `找不到名称为「管理」的标签`；
- 不带参数时输出 `用法：dotnet run -- 标签名称`，不调任何接口。

提示：名称完全相同才算找到。可以用 LINQ 的 `FirstOrDefault`。

### 练习 2：按关键字搜索标签

从命令行传入一个关键字，列出名称里包含它的全部标签。

**验收标准**：

- 第一行是 `名称包含「华东」的标签共 N 个：`，后面每行 `tagid 名称`；
- `dotnet run -- 华东` 列出标签 2；
- `dotnet run -- 销售` 输出共 0 个，不报错；
- 英文字母不区分大小写（示例企业里没有英文名称的标签，这一条用你自己企业的数据验证）。

卡住了看文末参考答案。

## 📌 一句话总结

`tag/list` 一次返回全部标签的 tagid 和名称；看得到全部，改得了的只有自己建的。

## 下一章

有了 tagid，第 36 章讲 [查看标签里有哪些人](ch36-get-tag-members.md)：用 `tag/get` 看一个标签里有哪些成员、哪些部门。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：取回全部标签，用 `FirstOrDefault` 找名称完全相同的那一项。标签名在企业里不重复，所以最多找到一个；找不到时 `FirstOrDefault` 返回 `null`。

```csharp
// Ch35Demo\Program.cs（练习 1 参考答案：按名称找 tagid）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 自建应用的 Secret 也能读到全部标签

// ① 要找的名称从命令行传进来，去掉前后空格
if (args.Length != 1 || args[0].Trim() == "")
{
    Console.WriteLine("用法：dotnet run -- 标签名称");
    return;
}
string name = args[0].Trim();

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ② 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ③ 读全部标签
var json = await http.GetFromJsonAsync<JsonNode>($"tag/list?access_token={token}");
if ((int)json!["errcode"]! != 0) { Console.WriteLine(json.ToJsonString()); return; }

// ④ 名称完全相同才算找到。标签名在企业里不重复，所以最多找到一个
var found = json["taglist"]!.AsArray().FirstOrDefault(t => (string)t!["tagname"]! == name);
if (found == null)
{
    Console.WriteLine($"找不到名称为「{name}」的标签");
    return;
}
int tagId = (int)found["tagid"]!;
Console.WriteLine($"「{name}」的 tagid 是 {tagId}");
```

运行（模拟接口实测）：

```
PS D:\wecom-study\Ch35Demo> dotnet run
用法：dotnet run -- 标签名称

PS D:\wecom-study\Ch35Demo> dotnet run -- 管理层
「管理层」的 tagid 是 1

PS D:\wecom-study\Ch35Demo> dotnet run -- " 华东区项目组 "
「华东区项目组」的 tagid 是 2

PS D:\wecom-study\Ch35Demo> dotnet run -- 管理
找不到名称为「管理」的标签
```

第 36–38 章用的时候，把 `args[0]` 换成程序里的名称，后面接着用 `tagId` 调接口即可。找不到时一定要停下，不能拿一个默认值（比如 0）继续调。

### 练习 2 参考答案

思路：和练习 1 一样取回全部标签，换成 `Where` + `Contains` 筛选。`StringComparison.OrdinalIgnoreCase` 让英文字母不区分大小写，对汉字没有影响。

```csharp
// Ch35Demo\Program.cs（练习 2 参考答案：按关键字搜索标签）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 自建应用的 Secret 也能读到全部标签

string keyword = args.Length > 0 ? args[0].Trim() : "";
if (keyword == "") { Console.WriteLine("用法：dotnet run -- 关键字"); return; }

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 读全部标签
var json = await http.GetFromJsonAsync<JsonNode>($"tag/list?access_token={token}");
if ((int)json!["errcode"]! != 0) { Console.WriteLine(json.ToJsonString()); return; }

// ③ 名称里包含关键字的都列出来；英文字母不区分大小写
var matches = json["taglist"]!.AsArray()
    .Where(t => ((string)t!["tagname"]!).Contains(keyword, StringComparison.OrdinalIgnoreCase))
    .ToList();
Console.WriteLine($"名称包含「{keyword}」的标签共 {matches.Count} 个：");
foreach (var t in matches)
    Console.WriteLine($"{t!["tagid"]}\t{t["tagname"]}");
```

模拟接口实测输出：

```
PS D:\wecom-study\Ch35Demo> dotnet run -- 华东
名称包含「华东」的标签共 1 个：
2	华东区项目组

PS D:\wecom-study\Ch35Demo> dotnet run -- 销售
名称包含「销售」的标签共 0 个：
```

⚠️ 示例企业里没有英文名称的标签，不区分大小写这一条沙箱里没有实测。
