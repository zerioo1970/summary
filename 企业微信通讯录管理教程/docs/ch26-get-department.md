# 第 26 章 读取一个部门的详细信息

## 这一章解决什么问题

第 25 章拿到的部门只有数字：ID、上级 ID、order。要在报表里写「销售部」而不是「部门 2」，要知道一个部门的负责人是谁，就得读部门详情。这一章用 `department/get` 接口，按部门 ID 读出名称、英文名称、负责人。

## 开始之前

- 前面几章你已经会了：
  - 第 14 章：读详情用**自建应用**的 Secret，应用只能读到**可见范围**里的数据；
  - 第 25 章：用 `department/simplelist` 取全部部门 ID。本章练习 1 会接着用它。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：40 分钟。

本章的新概念只有一个：**用字典把 ID 换成名称**（练习 1）。

---

## 26.1 这个接口是做什么的

**白话定义**：`department/get`（获取单个部门详情）按部门 ID 返回这一个部门的名称、英文名称、负责人、上级部门 ID 和排序值。一次只读一个部门。

**用在什么场景**：

| 场景 | 怎么用 |
|---|---|
| 报表里把部门号换成部门名称 | 先用第 25 章取全部 ID，逐个读名称，建字典（本章练习 1，第 27 章要用） |
| 找出没设负责人的部门，提醒管理员补上 | 逐个读，看 `department_leader` 是不是空的（本章练习 2） |
| 新建、修改部门后核对结果 | 读一下这个部门，看名称、上级对不对（第 29、30 章） |

**什么时候不该用它**：

| 情况 | 应该用什么 |
|---|---|
| 只要 ID、上级、排序，不要名称 | 第 25 章的 `simplelist`，一次全取回 |
| 要的是部门里有哪些人 | 第 13 章的 `user/list_id` |
| 部门有几千个，想一次导出全部 | 第 47 章的异步导出 |

## 26.2 原理：为什么要换 Secret

和第 14 章的 `user/get` 一样，`department/get` 也在 2022 年 8 月的调整名单里：「通讯录同步」里新加的可信 IP 不能再调用它（来源：[获取单个部门详情](https://developer.work.weixin.qq.com/document/path/95351)、[通讯录同步接口调整](https://developer.work.weixin.qq.com/document/path/96079)，内容已转述）。

所以读部门名称要两个 Secret 配合：

![读部门名称：ID 和详情用两个不同的 Secret](images/ch26-01-两个Secret各管一段.png)

| 步骤 | 接口 | 用哪个 Secret | 原因 |
|---|---|---|---|
| 取全部部门 ID | `department/simplelist`（第 25 章） | 通讯录同步 | 能取到全部部门，新 IP 也能调 |
| 读一个部门的名称 | `department/get`（本章） | 自建应用 | 通讯录同步的新 IP 调不了 |

自建应用的 Secret 怎么取、可见范围怎么设，[第 4A 章](ch04A-app-secret.md)已经讲过。要读全公司的部门，可见范围设成根部门。⚠️ 后台操作未实机验证。

如果你的通讯录同步 IP 是 2022 年 8 月 15 日以前就在用的（官方叫「历史 IP」），它暂时还能调 `department/get`。本书按新 IP 写，统一用自建应用。

部门名称不属于第 14 章说的敏感字段。官方文档对自建应用只写了「只能拉取应用可见范围内的部门详情」，没有说名称会被隐藏，所以 2022 年 6 月以后新建的自建应用也能读到部门名称。⚠️ 这一点未实机验证。

## 26.3 接口的原始格式

### 请求

```
GET https://qyapi.weixin.qq.com/cgi-bin/department/get?access_token=ACCESS_TOKEN&id=ID
```

| 参数 | 位置 | 必填 | 说明 |
|---|---|---|---|
| access_token | 网址 | 是 | 自建应用的 Secret 换来的 access_token |
| id | 网址 | **是** | 部门 ID。和第 25 章不同，这里必须填 |

**权限**：自建应用只能读可见范围里的部门。

### 返回

```json
{
  "errcode": 0,
  "errmsg": "ok",
  "department": {
    "id": 2,
    "name": "广州研发中心",
    "name_en": "RDGZ",
    "department_leader": ["zhangsan", "lisi"],
    "parentid": 1,
    "order": 10
  }
}
```

| 字段 | 类型 | 说明 |
|---|---|---|
| errcode | 数字 | 0 表示成功 |
| errmsg | 字符串 | 成功时是 `ok` |
| department | 对象 | 部门详情，下面的字段都在它里面 |
| department.id | 数字 | 部门 ID |
| department.name | 字符串 | 部门名称。官方说明：代开发应用要管理员授权才返回，第三方应用拿不到。自建应用没有额外限制 |
| department.name_en | 字符串 | 英文名称，限制同 name。后台没填时，模拟接口返回空字符串（真实服务器 ⚠️ 未实机验证） |
| department.department_leader | 字符串数组 | 部门负责人的账号。官方说明只返回应用可见范围里的负责人。没有负责人时是空数组 `[]` |
| department.parentid | 数字 | 上级部门 ID。官方文档写「根部门为1」，意思是根部门的 ID 是 1（所以一级部门的 parentid 是 1）。根部门自己的 parentid 在本书模拟数据里是 0，真实企业里是多少 ⚠️ 未实机验证（第 25 章 25.4） |
| department.order | 数字 | 在上级部门里的排序值，**值大的排前面**，范围 0 到 2³²−1，用 `long` 取（第 25 章） |

格式依据官方文档 [获取单个部门详情](https://developer.work.weixin.qq.com/document/path/95351)。

注意两点：

| 注意 | 说明 |
|---|---|
| 字段包在 `department` 里 | 和 `user/get` 不同，`user/get` 的字段直接在最外层（第 14 章） |
| 负责人是数组 | 一个部门可以有多个负责人，取的时候要 `AsArray()`，不能当字符串取（26.7 改坏 3） |

## 26.4 第 1 步：读一个部门

### 建项目

新建控制台项目 `Ch26Demo`，步骤和第 13 章 13.5 一样。⚠️ VS 界面操作未实机验证。

```
PS D:\wecom-study> dotnet new console -n Ch26Demo
```

### 代码

`Program.cs` 整个替换成下面的代码，换成你的企业 ID 和**自建应用**的 Secret：

```csharp
// Ch26Demo\Program.cs（第 1 步：读一个部门，先看原始 JSON）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 读部门详情要用自建应用的 Secret，见 26.2

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② department/get 是 GET 请求，部门 ID 放在网址里，必填
int deptId = 2;
var json = await http.GetFromJsonAsync<JsonNode>($"department/get?access_token={token}&id={deptId}");

// ③ 先原样打印
Console.WriteLine(json!.ToJsonString());
```

### 运行

```
PS D:\wecom-study\Ch26Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
{"errcode":0,"errmsg":"ok","department":{"id":2,"name":"\u9500\u552E\u90E8","name_en":"","parentid":1,"order":99999000,"department_leader":["zhangsan"]}}
```

⚠️ 真实企业的成功输出未实机验证。

`"\u9500\u552E\u90E8"` 就是「销售部」。`ToJsonString()` 默认把中文写成 `\u` 编码，内容没变，下一步按字段取出来就是正常的中文。

## 26.5 第 2 步：取出各个字段

`Program.cs` 整个替换成：

```csharp
// Ch26Demo\Program.cs（第 2 步：取出部门的各个字段）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 读部门详情要用自建应用的 Secret，见 26.2

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

int deptId = 2;
var json = await http.GetFromJsonAsync<JsonNode>($"department/get?access_token={token}&id={deptId}");
if ((int)json!["errcode"]! != 0) { Console.WriteLine(json.ToJsonString()); return; }

// ① 部门的字段都在 department 对象里，不在最外层
var dept = json["department"]!;

// ② 英文名称没设置时是空字符串；可能读不到这个字段时（26.3），?? 让它也变成空字符串
string nameEn = (string?)dept["name_en"] ?? "";

// ③ 负责人是一个账号数组，可能有几个人，也可能一个都没有
var leaders = dept["department_leader"]!.AsArray().Select(x => (string)x!).ToList();

Console.WriteLine($"部门 ID：{dept["id"]}");
Console.WriteLine($"名称：{dept["name"]}");
Console.WriteLine($"英文名称：{(nameEn == "" ? "（未设置）" : nameEn)}");
Console.WriteLine($"负责人：{(leaders.Count == 0 ? "（未设置）" : string.Join("、", leaders))}");
Console.WriteLine($"上级部门 ID：{dept["parentid"]}");
Console.WriteLine($"排序值：{(long)dept["order"]!}");
```

### 运行结果（模拟接口实测）

```
部门 ID：2
名称：销售部
英文名称：（未设置）
负责人：zhangsan
上级部门 ID：1
排序值：99999000
```

### 拆解

| 代码 | 作用 |
|---|---|
| `json["department"]!` | 先进到 `department` 对象，后面的字段都从它取 |
| `(string?)dept["name_en"] ?? ""` | 英文名称多数企业不填。字段是空字符串或者干脆没有这个字段，结果都是 `""` |
| `dept["department_leader"]!.AsArray().Select(x => (string)x!)` | 负责人数组里每一项是账号字符串，转成 `List<string>` |
| `string.Join("、", leaders)` | 几个负责人用顿号连起来 |
| `(long)dept["order"]!` | order 用 `long` 取，原因见第 25 章 25.7 改坏 3 |

负责人给的是**账号**，不是姓名。要显示姓名，再拿这个账号调第 14 章的 `user/get`。

## 26.6 原理：从「部门号」到「部门名称」

成员详情里的部门是一串数字（`user/get` 返回 `"department":[1,2]`）。要显示成名称，最直接的办法是：每遇到一个部门号就调一次 `department/get`。这样同一个部门会被读很多次，100 个人都在销售部，就读 100 次。

更好的做法是先把**所有部门的名称读一遍**，放进一个字典，后面查字典，不再调接口：

![逐个读部门名称，建「部门 ID → 名称」字典](images/ch26-02-逐个读名称建字典.png)

```mermaid
graph TB
    A["第25章 simplelist<br/>拿到全部部门 ID"] --> B["对每个 ID<br/>调 department/get"]
    B --> C["把 ID 和名称<br/>放进 Dictionary"]
    C --> D["以后查字典<br/>不再调接口"]
```

| 做法 | 请求次数（100 人、20 个部门，每人 1 个部门） |
|---|---|
| 每个人的部门都去调一次 `department/get` | 100 次 |
| 先建字典 | 20 次 |

字典的键用部门 **ID**，值是名称。不能反过来用名称当键：示例企业里部门 2 和部门 4 都叫「销售部」，名称不唯一。这个字典本章练习 1 来建，第 27 章直接用。

## 26.7 改坏一处试试

### 改坏 1：读一个不存在的部门

把 `int deptId = 2;` 改成 `int deptId = 99;`。

模拟接口实测：

```
{"errcode":60123,"errmsg":"invalid party id, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=60123"}
```

60123 在官方全局错误码里是「无效的部门id，部门不存在通讯录中」（第 25 章 25.7 也是这个码）；全局错误码里另有 60003「部门ID不存在」，第 30、31 章的模拟接口用它。⚠️ 真实服务器的 `department/get` 对不存在的部门返回 60123 还是 60003（或别的错误码），官方文档没有写，未实测。改回 2。

### 改坏 2：字段名大小写写错

把 `dept["name"]` 写成 `dept["Name"]`。按理说 JSON 区分大小写，应该取不到。实测输出（模拟接口）：

```
名称：销售部
```

照样取到了。原因是 `GetFromJsonAsync` 用的是 Web 默认设置，属性名**不区分大小写**，它生成的 `JsonNode` 也跟着不区分。同一份 JSON，换成 `JsonNode.Parse(...)` 解析，再取 `["Name"]`，实测是空的：

```
Parse 后取 Name：[]
```

结论：字段名还是照文档的大小写写。代码以后如果改成从文件或字符串解析 JSON，大小写错了就取不到。

### 改坏 3：把负责人当字符串取

把取负责人的那一行改成 `string leaders0 = (string)dept["department_leader"]!;`，运行（模拟接口实测）：

```
Unhandled exception. System.InvalidOperationException: The node must be of type 'JsonValue'.
```

`department_leader` 是数组（`JsonArray`），不是单个值（`JsonValue`），不能直接转成 `string`。改回 `AsArray()`。

## 26.8 出错了怎么办

| errcode | errmsg（开头部分） | 原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40013 | invalid corpid | 企业 ID 填错 | 复制后台「我的企业」里的企业 ID | ✅ 真实服务器 |
| 41001 | access_token missing | 网址里没有 `access_token` | 检查拼写 | ✅ 真实服务器 |
| 40014 | invalid access_token | access_token 不对 | 重新调 `gettoken` | ✅ 真实服务器 |
| 48009 | ⚠️ 未核实（官方说明：不再允许通讯录同步助手从新增 IP 读取通讯录详情） | 用了通讯录同步的 Secret，从新 IP 调用 | 改用自建应用的 Secret（26.2） | ⚠️ 未实测，错误码来自官方全局错误码 |
| 60123 | invalid party id | 部门不存在 | 先用第 25 章看有哪些部门 | 模拟接口；真实服务器 ⚠️ 未实测 |
| 60011 | ⚠️ 未核实 | 部门不在自建应用的可见范围里 | 把应用可见范围设成根部门 | ⚠️ 未实测，按全局错误码 60011「指定的成员/部门/标签参数无权限」推断 |
| 60020 | not allow to access from your ip | IP 不在自建应用的可信 IP 里 | 在自建应用详情页添加 | ⚠️ 未实测 |

用假 access_token 调 `department/get` 时，不带 `id` 也是先报 40014（✅ 真实服务器实测）。说明服务器先检查凭证，再检查参数，所以「不带 id 会报什么」要真实企业才能看到，⚠️ 未实测。

---

## 🧱 类比

| 企业微信 | SQL Server |
|---|---|
| `department/get?id=2` | `SELECT * FROM Dept WHERE Id = 2` |
| 先建「ID → 名称」字典再查 | 报表里不用每行子查询 `(SELECT Name FROM Dept WHERE Id = u.DeptId)`，而是先把 Dept 表读进内存 `Dictionary<int,string>`，或者直接 `JOIN` |
| `department_leader` 是数组 | 像是一个部门对应多行负责人的子表，这里直接嵌在一行里返回 |

企业微信没有 JOIN。第 27 章就是在 C# 里手工做这个 JOIN。

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 用通讯录同步的 Secret 读部门名称，新电脑上报错 | 2022 年 8 月以后，通讯录同步的新 IP 不能调 `department/get` | 改用自建应用的 Secret |
| 有的部门读得到，有的报错 | 报错的部门不在自建应用的可见范围里 | 可见范围设成根部门 |
| 取名称时报 `NullReferenceException` | 直接从最外层取 `json["name"]`，字段其实在 `department` 里面 | `json["department"]!["name"]` |
| 报 `The node must be of type 'JsonValue'` | 把负责人数组当字符串取 | `AsArray()` |
| 用名称当字典的键，程序报 `An item with the same key has already been added`（第 28 章 28.5 改坏 3 实测） | 不同上级下可以有同名部门 | 键用部门 ID |

## 🎯 动手练习

### 练习 1：建「部门 ID → 名称」字典

先用第 25 章的 `simplelist` 取全部部门 ID，再逐个用 `department/get` 读名称，放进 `Dictionary<int, string>`，输出每一项；最后演示查部门 4 和不存在的部门 99。

**验收标准**：

- 输出 `字典里共 N 个部门：`，N 等于第 25 章的部门数，每行 `ID → 名称`；
- 查部门 4 输出「销售部」，查部门 99 输出「（未知部门）」，不抛异常；
- 某个部门读取失败时打印出来，接着读下一个。

提示：两个接口用两个不同的 Secret，程序里要取两个 access_token。

### 练习 2：找出没有设置负责人的部门

逐个读全部部门，列出 `department_leader` 为空的部门，每行 `ID 名称`。

**验收标准**：

- 第一行是 `没有设置负责人的部门共 N 个：`；
- 示例企业里输出部门 1 和部门 4。

卡住了看文末参考答案。

## 📌 一句话总结

`department/get` 用自建应用的 Secret 读部门名称，先建 ID → 名称字典再查。

## 下一章

有了「部门 ID → 名称」字典，加上第 13、14 章的成员接口，[第 27 章](ch27-member-info-table.md)把它们串起来，输出全部员工的账号、姓名、部门名称、手机号。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：通讯录同步的 token 取全部 ID，自建应用的 token 逐个读名称。读失败的部门打印出来、不放进字典。查字典用 `GetValueOrDefault`，查不到时返回给定的默认值。

```csharp
// Ch26Demo\Program.cs（练习 1 参考答案：建「部门 ID → 名称」字典）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";    // 取全部部门 ID 用它（第 25 章）
string appSecret = "自建应用的Secret";       // 读部门名称用它（26.2）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 两个 Secret 各换一个 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// ② 第 25 章：取全部部门 ID
var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }

// ③ 逐个读名称，放进字典。读不到的部门打印出来，不放进字典
var deptNames = new Dictionary<int, string>();
foreach (var d in list["department_id"]!.AsArray())
{
    int id = (int)d!["id"]!;
    var json = await http.GetFromJsonAsync<JsonNode>($"department/get?access_token={appToken}&id={id}");
    if ((int)json!["errcode"]! != 0) { Console.WriteLine($"读取部门 {id} 失败：{json.ToJsonString()}"); continue; }
    deptNames[id] = (string)json["department"]!["name"]!;
}

Console.WriteLine($"字典里共 {deptNames.Count} 个部门：");
foreach (var (id, name) in deptNames)
    Console.WriteLine($"{id} → {name}");

// ④ 用法：拿成员的部门号查名称。查不到时 GetValueOrDefault 返回第二个参数，不抛异常
Console.WriteLine($"部门 4 的名称：{deptNames.GetValueOrDefault(4, "（未知部门）")}");
Console.WriteLine($"部门 99 的名称：{deptNames.GetValueOrDefault(99, "（未知部门）")}");
```

模拟接口实测输出：

```
字典里共 4 个部门：
1 → 示例科技有限公司
2 → 销售部
3 → 华东区
4 → 销售部
部门 4 的名称：销售部
部门 99 的名称：（未知部门）
```

部门 2 和部门 4 都是「销售部」。只看名称分不出是哪一个，第 28 章用组织架构树把它们区分开。

### 练习 2 参考答案

思路：和练习 1 一样逐个读，看负责人数组的 `Count` 是不是 0。

```csharp
// Ch26Demo\Program.cs（练习 2 参考答案：找出没有设置负责人的部门）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";    // 取全部部门 ID 用它（第 25 章）
string appSecret = "自建应用的Secret";       // 读部门详情用它（26.2）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }

var noLeader = new List<string>();
foreach (var d in list["department_id"]!.AsArray())
{
    int id = (int)d!["id"]!;
    var json = await http.GetFromJsonAsync<JsonNode>($"department/get?access_token={appToken}&id={id}");
    if ((int)json!["errcode"]! != 0) { Console.WriteLine($"读取部门 {id} 失败：{json.ToJsonString()}"); continue; }

    var dept = json["department"]!;
    // 负责人数组是空的，就是没设置负责人
    if (dept["department_leader"]!.AsArray().Count == 0)
        noLeader.Add($"{id} {dept["name"]}");
}

Console.WriteLine($"没有设置负责人的部门共 {noLeader.Count} 个：");
foreach (var x in noLeader)
    Console.WriteLine(x);
```

模拟接口实测输出：

```
没有设置负责人的部门共 2 个：
1 示例科技有限公司
4 销售部
```
