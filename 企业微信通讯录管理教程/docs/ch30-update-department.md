# 第 30 章 修改部门

## 这一章解决什么问题

「华东区」要改叫「华东大区」；公司调整架构，华东区不再直属公司，改归销售部管；后台里部门的上下顺序也要调一调。这三件事都用同一个接口 `department/update`：改名、移动到别的上级、改排序。这一章逐个演示，并讲清楚移动部门时下级部门和成员会怎样，以及哪些移动是不允许的。

## 开始之前

- 前面几章你已经会了：
  - 第 18 章：`user/update` **不传的字段不变**。`department/update` 也是这个规则；
  - 第 25 章：`simplelist` 的 parentid、order，order 大的排前面；
  - 第 26 章：用**自建应用**的 Secret 调 `department/get` 读部门名称；
  - 第 29 章：用 `department/create` 新建部门，同一上级下不能重名（60008）。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：45 分钟。

本章的新概念有两个：**移动部门时整支一起走**、**不能移到自己下面**（循环关系）。

---

## 30.1 这个接口是做什么的

**白话定义**：`department/update`（更新部门）按部门 ID 修改一个部门的名称、英文名称、上级部门、排序值。只改你传了的字段。

**用在什么场景**：

| 场景 | 传哪些字段 |
|---|---|
| 部门改名 | `id` + `name`（第 1 步） |
| 组织架构调整，部门换了上级 | `id` + `parentid`（第 2 步） |
| 调整后台里部门的上下顺序 | `id` + `order`（第 3 步） |
| 移动到的新上级下已经有同名部门 | `id` + `name` + `parentid`，一次请求里同时改（练习 1） |

**什么时候不该用它**：

| 情况 | 应该用什么 |
|---|---|
| 要改的是部门里的人（调岗、加入部门） | 第 18 章的 `user/update` 改成员的 `department` |
| 部门撤销了 | 第 31 章的 `department/delete` |
| 改部门负责人 | `department/update` 的参数表里没有负责人字段。负责人在成员一侧设置：`user/update` 的 `is_leader_in_dept`（第 18 章） |
| 几百个部门按一张表整体调整 | 第 45 章的全量覆盖部门 |

## 30.2 用哪个 Secret

和第 29 章一样，修改部门是写入接口，用**通讯录同步**的 Secret。确认结果时：

| 要确认什么 | 接口 | 用哪个 Secret |
|---|---|---|
| 上级、排序有没有变 | `simplelist`（第 25 章） | 通讯录同步 |
| 名称有没有变 | `department/get`（第 26 章） | 自建应用 |

所以第 1 步（改名）的程序要取两个 access_token，第 2、3 步只要一个。

## 30.3 接口的原始格式

### 请求

```
POST https://qyapi.weixin.qq.com/cgi-bin/department/update?access_token=ACCESS_TOKEN
```

请求体（JSON），**除了 id，其他字段不传就不改**：

```json
{
  "id": 3,
  "name": "华东大区",
  "parentid": 1,
  "order": 99998000
}
```

| 参数 | 必填 | 说明 |
|---|---|---|
| access_token | 是 | 放在网址里，通讯录同步的 Secret 换来的 |
| id | **是** | 要修改的部门 ID |
| name | 否 | 新名称。更新部门文档写「长度限制为1~64个UTF-8字符」，全局错误码 60001 的说明写「不能超过32个字」，以哪个为准 ⚠️ 未核实（第 29 章 29.3）；不能包含 `\ : * ? " < > \|` |
| name_en | 否 | 英文名称，要在后台开启多语言支持才生效，本教程不用 |
| parentid | 否 | 新的上级部门 ID。传了就是**移动部门** |
| order | 否 | 在上级部门里的排序值，值大的排前面，范围 0 到 2³²−1 |

**权限**：要有这个部门的管理权限；**移动部门时还要有新上级部门的管理权限**。通讯录同步的权限范围默认是全公司（来源：[基本概念介绍](https://developer.work.weixin.qq.com/document/path/90665)，内容已转述），所以用它不会遇到这个问题。

**限制**：和创建部门一样，部门最多 15 层。把一支很深的部门移到另一支下面，可能超过 15 层。

### 返回

```json
{
  "errcode": 0,
  "errmsg": "updated"
}
```

只有 errcode 和 errmsg，不返回改完的部门。要看结果，自己再读一次。

格式依据官方文档 [更新部门](https://developer.work.weixin.qq.com/document/path/90206)，内容已转述。

## 30.4 第 1 步：改名

把「华东区」（ID 3）改成「华东大区」，改之前、改之后各读一次。

### 建项目

新建控制台项目 `Ch30Demo`，步骤和第 13 章 13.5 一样。⚠️ VS 界面操作未实机验证。

```
PS D:\wecom-study> dotnet new console -n Ch30Demo
```

### 代码

`Program.cs` 整个替换成下面的代码，填两个 Secret（和第 27 章一样）：

```csharp
// Ch30Demo\Program.cs（第 1 步：把「华东区」改名为「华东大区」，再读名称确认）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";    // 修改部门是写入接口，用它（30.2）
string appSecret = "自建应用的Secret";       // 读部门名称用它（第 26 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 两个 Secret 各换一个 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

int deptId = 3;
await ShowDept("修改前");

// ② 只传 id 和要改的 name。没传的 parentid、order 不变
var resp = await http.PostAsJsonAsync($"department/update?access_token={syncToken}", new { id = deptId, name = "华东大区" });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

await ShowDept("修改后");

// 用自建应用的 token 读部门详情（第 26 章）
async Task ShowDept(string title)
{
    var json = await http.GetFromJsonAsync<JsonNode>($"department/get?access_token={appToken}&id={deptId}");
    if ((int)json!["errcode"]! != 0) { Console.WriteLine(json.ToJsonString()); return; }
    var d = json["department"]!;
    Console.WriteLine($"{title}：ID {d["id"]}  名称={d["name"]}  上级={d["parentid"]}  order={d["order"]}");
}
```

### 运行

```
PS D:\wecom-study\Ch30Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
修改前：ID 3  名称=华东区  上级=1  order=99998000
{"errcode":0,"errmsg":"updated"}
修改后：ID 3  名称=华东大区  上级=1  order=99998000
```

⚠️ 真实企业的成功输出未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `new { id = deptId, name = "华东大区" }` | 只传 id 和 name。上级和 order 没传，所以不变（输出里上级还是 1，order 还是 99998000） |
| `syncToken` 改、`appToken` 读 | 写入用通讯录同步，读名称用自建应用（30.2） |
| `async Task ShowDept(string title)` | 本地函数，改前改后各调一次，和第 19 章的 `ShowStatus` 一样的写法 |

改名不影响部门 ID，所以成员、标签里引用的部门 ID 都还有效。程序里如果用**名称**找部门（比如第 40 章的完整路径），改名以后要用新名称。

## 30.5 第 2 步：移动到别的上级

把华东区（ID 3）移到销售部（ID 2）下面。`Program.cs` 整个替换成：

```csharp
// Ch30Demo\Program.cs（第 2 步：把「华东区」整个移到「销售部」下面）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 修改部门和读部门 ID 都用它

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

await ShowParents("移动前");

// ② 只传 id 和新的 parentid。华东区下面的部门、华东区里的人都不用动
var resp = await http.PostAsJsonAsync($"department/update?access_token={token}", new { id = 3, parentid = 2 });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

await ShowParents("移动后");

// 用 simplelist 列出每个部门的上级（第 25 章）
async Task ShowParents(string title)
{
    var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={token}");
    if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
    var pairs = list["department_id"]!.AsArray().Select(d => $"{d!["id"]}←{d["parentid"]}");
    Console.WriteLine($"{title}（部门←上级）：{string.Join("  ", pairs)}");
}
```

### 运行结果（模拟接口实测）

```
移动前（部门←上级）：1←0  2←1  3←1  4←3
{"errcode":0,"errmsg":"updated"}
移动后（部门←上级）：1←0  2←1  3←2  4←3
```

只有部门 3 的上级变了。部门 4 的上级还是 3，但它跟着 3 一起到了销售部下面。

### 原理：整支一起走

这是本章第一个新概念。部门之间只靠 parentid 连接（第 28 章），所以移动一个部门只需要改它自己的 parentid，它下面的部门和人不用动：

![改一个 parentid，整支部门和里面的人一起移动](images/ch30-01-移动时整支跟着走.png)

| 跟着移动的 | 为什么不用改 |
|---|---|
| 下级部门（部门 4） | 它的 parentid 还是 3，3 移到哪里它就在哪里 |
| 部门里的成员（王五、赵六） | 成员的 `department` 存的是部门 ID，ID 没变 |
| 引用这个部门的标签、应用可见范围 | 也是按部门 ID 引用的。⚠️ 移动后可见范围的实际效果未实机验证 |

如果你们公司原来用「先删旧部门、再在新位置建一个」的办法搬部门，就要逐个改成员的部门，部门 ID 也变了。用 `parentid` 移动省掉了这些。

## 30.6 第 3 步：改排序

后台里根部门下面现在是「销售部」在前、「华东区」在后。把华东区的 order 改大，让它排到前面。`Program.cs` 整个替换成：

```csharp
// Ch30Demo\Program.cs（第 3 步：改 order，让「华东区」排到「销售部」前面）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 修改部门和读部门 ID 都用它

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

await ShowOrder("修改前");

// ② 销售部的 order 是 99999000，华东区改成比它大的数就排到前面
var resp = await http.PostAsJsonAsync($"department/update?access_token={token}", new { id = 3, order = 99999500 });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

await ShowOrder("修改后");

// 根部门的直接下级，按 order 从大到小排，就是后台的显示顺序
async Task ShowOrder(string title)
{
    var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={token}");
    if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
    var top = list["department_id"]!.AsArray()
        .Where(d => (int)d!["parentid"]! == 1)
        .OrderByDescending(d => (long)d!["order"]!)
        .Select(d => $"部门 {d!["id"]}（order {d["order"]}）");
    Console.WriteLine($"{title}：{string.Join(" → ", top)}");
}
```

### 运行结果（模拟接口实测）

```
修改前：部门 2（order 99999000） → 部门 3（order 99998000）
{"errcode":0,"errmsg":"updated"}
修改后：部门 3（order 99999500） → 部门 2（order 99999000）
```

### 拆解

| 代码 | 作用 |
|---|---|
| `order = 99999500` | 比销售部的 99999000 大，排到它前面。只要比较大小，具体多少无所谓 |
| `.Where(d => (int)d!["parentid"]! == 1)` | order 只在同一个上级下面比较，所以只挑根部门的直接下级 |
| `.OrderByDescending(...)` | order 大的在前，和后台一致（第 28 章 28.5 改坏 1） |

示例企业的 order 之间都隔了 1000（99999000、99998000、99997000），中间插一个部门时有空位可用。你自己指定 order 时也可以留出间隔。

## 30.7 原理：不能移到自己下面

这是本章第二个新概念。移动部门时，新上级**不能是这个部门自己，也不能是它下面的任何部门**：

![不能把部门移到它自己或它的下级下面](images/ch30-02-不能移到自己下面.png)

把华东区移到它下面的销售部（ID 4）下，就成了「3 的上级是 4，4 的上级是 3」，往上找永远到不了根部门。全局错误码 60010「部门存在循环关系」专门指这种情况：创建和更新部门时，parentid 不能是部门自己的 ID 或子部门的 ID（来源：[全局错误码](https://developer.work.weixin.qq.com/document/path/90313)，内容已转述）。

第 28 章 28.5 改坏 2 演示过，数据里一旦有循环，递归输出部门树会 `Stack overflow.`。企业微信在写入时就挡住了，所以读出来的数据不会有循环。

要把部门移到「别的分支」之前，先想清楚新上级在不在这个部门的下面：

```mermaid
graph TB
    A["要把部门 X<br/>移到部门 P 下面"] --> B{"P 是 X 自己，<br/>或在 X 下面？"}
    B -- 是 --> C["60010 循环关系<br/>换一个上级"]
    B -- 否 --> D{"P 下面已有<br/>和 X 同名的部门？"}
    D -- 是 --> E["60008 重名<br/>同时传新的 name"]
    D -- 否 --> F["移动成功<br/>下级和成员一起走"]
```

## 30.8 改坏一处试试

### 改坏 1：移到自己的下级下面

把第 2 步的 `new { id = 3, parentid = 2 }` 改成 `new { id = 3, parentid = 4 }`。模拟接口实测：

```
移动前（部门←上级）：1←0  2←1  3←1  4←3
{"errcode":60010,"errmsg":"department has cycle, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=60010"}
```

改成 `parentid = 3`（自己当自己的上级）也是 60010（模拟接口实测）。⚠️ 真实服务器未实测，errmsg 原文也未实测。

### 改坏 2：移到的地方已经有同名部门

把第 2 步改成 `new { id = 4, parentid = 1 }`，想把华东区下的「销售部」移到根部门下。模拟接口实测：

```
移动前（部门←上级）：1←0  2←1  3←1  4←3
{"errcode":60008,"errmsg":"department existed, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=60008"}
```

根部门下已经有一个「销售部」（ID 2）。同一上级下不能重名的规则（第 29 章）在移动时同样检查。要移过去，就在同一个请求里把名称也改掉（练习 1）。⚠️ 真实服务器未实测。

### 改坏 3：改名改成兄弟部门的名字

把第 1 步的 `name = "华东大区"` 改成 `name = "销售部"`。模拟接口实测：

```
修改前：ID 3  名称=华东区  上级=1  order=99998000
{"errcode":60008,"errmsg":"department existed, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=60008"}
```

华东区和销售部（ID 2）都在根部门下面，改名也会检查重名。⚠️ 真实服务器未实测。

### 改坏 4：部门 ID 写错

把第 2 步的 `id = 3` 改成 `id = 99`。模拟接口实测：

```
移动前（部门←上级）：1←0  2←1  3←1  4←3
{"errcode":60003,"errmsg":"department not found, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=60003"}
```

全局错误码 60003「部门ID不存在」。第 25、26 章读部门时，模拟接口对不存在的部门返回的是另一个码 60123（全局错误码「无效的部门id」），两个码说的都是部门不存在。⚠️ 真实服务器的 `department/update` 返回 60003 还是 60123 未实测。

## 30.9 出错了怎么办

| errcode | 含义（全局错误码） | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40014 | 不合法的 access_token | token 复制错 | 重新调 `gettoken` | ✅ 真实服务器 |
| 41001 | 缺少 access_token | 网址里 `access_token=` 拼错 | 检查网址 | ✅ 真实服务器 |
| 60003 | 部门ID不存在 | id 写错或没传 | 用第 25 章查部门 ID | 模拟接口；⚠️ 真实服务器未实测 |
| 60004 | 父部门不存在 | 新的 parentid 写错 | 用第 25 章查上级 ID | 模拟接口；⚠️ 真实服务器未实测 |
| 60008 | 部门已存在 | 新名称和兄弟部门重名，或移到的地方有同名部门 | 换名称；移动时同时传新 name | 模拟接口；⚠️ 真实服务器未实测 |
| 60010 | 部门存在循环关系 | 新上级是自己或自己的下级 | 换一个上级（30.7） | 模拟接口；⚠️ 真实服务器未实测 |
| 60001 | 部门长度不符合限制 | 新名称为空或太长 | 文档写 1~64 个 UTF-8 字符，60001 的说明写不能超过 32 个字，以哪个为准 ⚠️ 未核实（第 29 章 29.3） | 模拟接口；⚠️ 真实服务器未实测 |
| 60009 | 部门名称含有非法字符 | 名称里有 `\ : * ? " < > \|` | 去掉这些字符 | 模拟接口；⚠️ 真实服务器未实测 |
| 48002 | API 接口无权限调用 | 用了自建应用的 Secret | 换通讯录同步的 Secret | ⚠️ 未实测 |
| 不确定 | 移动后超过 15 层 | 把深的一支移到另一支下面 | 先调整层级 | ⚠️ 未实测，错误码文档没写，未核实 |

真实服务器的两行是用假 access_token 调 `department/update` 实测的：

```
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797438877197390793972432], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
{"errcode":41001,"errmsg":"access_token missing, hint: [1797438878158101077897781], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=41001"}
```

修改根部门：改根部门的名称就是改公司在通讯录里显示的名字；能不能通过接口改、改根部门的 parentid 会报什么，⚠️ 都未实测。不要去动根部门的 parentid。

---

## 🧱 类比

| 企业微信 | SQL Server |
|---|---|
| `{"id":3,"name":"华东大区"}` | `UPDATE Dept SET Name = N'华东大区' WHERE Id = 3`，SET 里没写的列不变 |
| 移动部门 `{"id":3,"parentid":2}` | `UPDATE Dept SET ParentId = 2 WHERE Id = 3`。下级部门的 ParentId 指向 3，不用改；员工表的 DeptId 也不用改 |
| 60010 循环关系 | SQL 的外键挡不住循环，要自己写触发器检查。企业微信替你检查了 |
| 60008 重名 | `(ParentId, Name)` 唯一索引，UPDATE 时同样检查 |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 想改名，结果部门跑到了别的上级下面 | 请求体里顺手带了 `parentid`，值写错了 | 只传要改的字段 |
| 移动部门报 60008 | 新上级下已经有同名部门（30.8 改坏 2） | 同一个请求里同时传新的 name（练习 1） |
| 移动部门报 60010 | 新上级是这个部门自己或它的下级 | 换上级；要对调两个部门的上下关系，先把下级移出来 |
| 改了 order，后台顺序没变 | order 是和**同一上级**下的部门比，你比较的是别的上级下的部门 | 只看同级的 order |
| 改名以后，按名称找部门的程序找不到了 | 程序用名称当键 | 程序里用部门 ID 引用部门，名称只用来显示 |
| 改名后用通讯录同步的 Secret 读名称确认，报错 | 通讯录同步的新 IP 读不了 `department/get` | 读名称用自建应用的 Secret（30.2） |

## 🎯 动手练习

### 练习 1：一次请求同时改名和移动

把华东区下面的「销售部」（ID 4）移到根部门下，同时改名为「华东销售部」，再用 `department/get` 读出名称和上级确认。

**验收标准**：

- 只调一次 `department/update`，返回 `updated`；
- 输出 `部门 4：名称=华东销售部  上级=1`；
- 你能说出为什么不能先移动、再改名。

### 练习 2：交换两个部门的排序

把根部门下「销售部」（ID 2）和「华东区」（ID 3）的 order 互换。

**验收标准**：

- 交换前先用 `simplelist` 读出两个部门**现在的** order，程序里不写死 99999000 这样的数字；
- 输出交换前两个部门的 order，交换后按 order 从大到小输出根部门的下级，华东区在前。

卡住了看文末参考答案。

## 📌 一句话总结

`department/update` 只改传了的字段；移动改 parentid，整支一起走，不能移到自己下面。

## 下一章

部门撤销了要删掉，但部门里还有人、还有下级部门时删不掉。第 31 章讲 [删除部门](ch31-delete-department.md)：`department/delete`。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：根部门下已经有「销售部」，只改 parentid 会报 60008。name 和 parentid 放在同一个请求体里，企业微信按改完以后的名称检查重名。

```csharp
// Ch30Demo\Program.cs（练习 1 参考答案：一次请求同时改名和移动）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";    // 修改部门用它
string appSecret = "自建应用的Secret";       // 读部门名称用它

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// ① 根部门下已经有「销售部」，直接移过去会重名（30.8 改坏 2），所以同一次请求里把名称一起改掉
var body = new { id = 4, name = "华东销售部", parentid = 1 };
var resp = await http.PostAsJsonAsync($"department/update?access_token={syncToken}", body);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

// ② 用自建应用读名称和上级
var json = await http.GetFromJsonAsync<JsonNode>($"department/get?access_token={appToken}&id=4");
if ((int)json!["errcode"]! != 0) { Console.WriteLine(json.ToJsonString()); return; }
Console.WriteLine($"部门 4：名称={json["department"]!["name"]}  上级={json["department"]!["parentid"]}");
```

模拟接口实测输出：

```
{"errcode":0,"errmsg":"updated"}
部门 4：名称=华东销售部  上级=1
```

如果分两次做：先移动会因为重名报 60008；先改名、再移动可以成功，但中间有一段时间部门叫新名字却还在旧位置。一次请求更简单。

同一请求里 name 和 parentid 都传时，真实服务器是不是按「新名称 + 新上级」检查重名，⚠️ 未实机验证；模拟接口是这样实现的。

### 练习 2 参考答案

思路：先用 `simplelist` 建「部门 ID → order」字典，再调两次 `department/update`，各自换成对方的 order。

```csharp
// Ch30Demo\Program.cs（练习 2 参考答案：交换销售部和华东区的排序）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 修改部门和读部门 ID 都用它

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ① 先读出两个部门现在的 order，不要凭记忆写数字
var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={token}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
var orders = list["department_id"]!.AsArray().ToDictionary(d => (int)d!["id"]!, d => (long)d!["order"]!);
Console.WriteLine($"交换前：部门 2 order {orders[2]}，部门 3 order {orders[3]}");

// ② 各改一次，把对方的 order 给自己
foreach (var (id, newOrder) in new[] { (2, orders[3]), (3, orders[2]) })
{
    var resp = await http.PostAsJsonAsync($"department/update?access_token={token}", new { id, order = newOrder });
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"部门 {id} 修改失败：{result.ToJsonString()}"); return; }
}

// ③ 再读一次，按 order 从大到小输出根部门的下级
var after = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={token}");
var top = after!["department_id"]!.AsArray()
    .Where(d => (int)d!["parentid"]! == 1)
    .OrderByDescending(d => (long)d!["order"]!)
    .Select(d => $"部门 {d!["id"]}（order {d["order"]}）");
Console.WriteLine($"交换后：{string.Join(" → ", top)}");
```

模拟接口实测输出：

```
交换前：部门 2 order 99999000，部门 3 order 99998000
交换后：部门 3（order 99999000） → 部门 2（order 99998000）
```

两次修改之间如果程序出错退出，两个部门的 order 会暂时相同或者只改了一个。这时重新运行就会再交换一次，结果可能不是你想要的。实际使用前先看一下现在的顺序。
