# 第 29 章 新增部门

## 这一章解决什么问题

公司新成立了「华南区」，要在企业微信里建一个对应的部门，以后新员工才能加进去。部门少的时候在后台点几下就行；部门要和人事系统保持一致、或者第 40 章按 Excel 自动建部门时，就要用接口。这一章用 `department/create` 新建一个部门，拿到它的 ID，再用第 25 章的 `simplelist` 确认它已经在组织架构里。

## 开始之前

- 前面几章你已经会了：
  - 第 17 章：写入接口（新增成员）用**通讯录同步**的 Secret；
  - 第 25 章：用 `department/simplelist` 取全部部门的 id、parentid、order；
  - 第 28 章：用 parentid 把部门排成树，部门名称只在同一个上级下面不能重复。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：40 分钟。

本章的新概念有两个：**部门 ID 由谁来定**、**同一上级下不能重名**。

---

## 29.1 这个接口是做什么的

**白话定义**：`department/create`（创建部门）在指定的上级部门下面新建一个部门，返回新部门的 ID。一次建一个。

**用在什么场景**：

| 场景 | 怎么用 |
|---|---|
| 公司新设了一个区域、一个项目组 | 建一个部门，再用第 17、18 章把人加进去 |
| 以人事系统为准同步组织架构 | 人事系统里有、企业微信里没有的部门，逐个新建 |
| 按 Excel 导入成员时，表格里的部门还不存在 | 第 40 章：路径里不存在的部门自动新建，用的就是本章的接口 |

**什么时候不该用它**：

| 情况 | 应该用什么 |
|---|---|
| 部门已经有了，只是名称、上级、排序要变 | 第 30 章的 `department/update`。删了再建，部门 ID 会变，里面的人也要重新加 |
| 一次要建几百个部门 | 第 45 章的异步全量覆盖部门 `batch/replaceparty` |
| 只是想把一批人归在一起发消息，人还留在原来的部门 | 用标签（第 32 章），不用新建部门 |

## 29.2 原理：用哪个 Secret

新增部门是**写入接口**。2022 年 8 月的调整只停用了通讯录同步 Secret 的「读详情」接口，写入接口不受影响（来源：[通讯录同步接口调整](https://developer.work.weixin.qq.com/document/path/96079)，内容已转述）。自建应用的 Secret 反过来**只能读、不能写**通讯录（来源：[通讯录管理概述](https://developer.work.weixin.qq.com/document/path/90193)，内容已转述）。

| 步骤 | 接口 | 用哪个 Secret | 原因 |
|---|---|---|---|
| 新建部门 | `department/create`（本章） | 通讯录同步 | 写入接口只有它能调 |
| 确认部门已经建好 | `department/simplelist`（第 25 章） | 通讯录同步 | 只读 ID，新 IP 也能调 |
| 想看新部门的名称 | `department/get`（第 26 章） | 自建应用 | 通讯录同步的新 IP 读不了名称 |

本章只用 `simplelist` 确认，所以程序里一个 Secret 就够了。

## 29.3 接口的原始格式

### 请求

```
POST https://qyapi.weixin.qq.com/cgi-bin/department/create?access_token=ACCESS_TOKEN
```

请求体（JSON）：

```json
{
  "name": "华南区",
  "parentid": 1,
  "order": 1,
  "id": 5
}
```

| 参数 | 必填 | 说明 |
|---|---|---|
| access_token | 是 | 放在网址里，通讯录同步的 Secret 换来的 |
| name | **是** | 部门名称，创建部门文档写「长度限制为1~64个UTF-8字符」；全局错误码 60001 的说明却是「不能超过32个字」，以哪个为准 ⚠️ 未核实（模拟接口按 64 个字符检查）。**同一个上级下不能重名**。不能包含 `\ : * ? " < > \|` 这几个字符 |
| name_en | 否 | 英文名称，规则同 name。要先在管理后台开启多语言支持才生效，本教程不用 |
| parentid | **是** | 上级部门 ID。放在根部门下就填 1 |
| order | 否 | 在上级部门里的排序值，**值大的排前面**，范围 0 到 2³²−1（第 25 章） |
| id | 否 | 新部门的 ID，32 位整数，**指定时必须大于 1**。不填就由企业微信自动生成 |

**权限**：通讯录同步的 Secret，并且「通讯录同步」页面的 API 权限要设成**编辑**（第 3 章）。

**数量限制**：部门最多 **15 层**；全企业部门总数不超过 3 万个；每个部门下的节点不超过 3 万个。官方还建议：建部门和往这个部门里加人**按顺序做**，等部门建好了再加人。

### 返回

```json
{
  "errcode": 0,
  "errmsg": "created",
  "id": 5
}
```

| 字段 | 类型 | 说明 |
|---|---|---|
| errcode | 数字 | 0 表示成功 |
| errmsg | 字符串 | 成功时是 `created`，不是 `ok` |
| id | 数字 | 新部门的 ID。你在请求里指定了 id，这里就是你指定的那个 |

格式依据官方文档 [创建部门](https://developer.work.weixin.qq.com/document/path/90205)，内容已转述。

## 29.4 原理：新部门怎样挂到树上

第 28 章说过，部门之间只靠 parentid 连起来。新建部门就是往 `simplelist` 那张表里加一行：自己的 id、上级的 id、排序值。

![department/create：新部门靠 parentid 挂到树上](images/ch29-01-新部门挂到树上.png)

**部门 ID 由谁来定**，这是本章第一个新概念：

| 做法 | 什么时候用 | 注意 |
|---|---|---|
| 不传 id，企业微信生成 | 多数情况 | 新 ID 只能从返回里拿到，**一定要保存**，后面加人、改名、删除都用它 |
| 自己指定 id | 想让企业微信的部门 ID 和人事系统的部门编号相同，两边对照方便 | 必须大于 1，不能和已有部门重复；人事系统的编号必须是整数 |

自动生成的 ID 是怎么排的，官方文档没写。模拟接口取「现有最大 ID + 1」，真实企业 ⚠️ 未实机验证，不要在程序里猜，用返回的 `id`。

不传 order 时新部门排第几，文档也没写。模拟接口给 0，排在同级最后；⚠️ 真实企业未实机验证。在乎顺序就自己传 order（第 2 步）。

整个过程：

```mermaid
graph TB
    A["准备 name 和 parentid"] --> B["POST department/create"]
    B --> C{"errcode 是 0？"}
    C -- 是 --> D["保存返回的 id"]
    C -- 否 --> E["打印返回<br/>查 29.7 错误码表"]
    D --> F["simplelist 确认<br/>表里多了这一行"]
```

## 29.5 第 1 步：在根部门下新建「华南区」

### 建项目

新建控制台项目 `Ch29Demo`，步骤和第 13 章 13.5 一样。⚠️ VS 界面操作未实机验证。

```
PS D:\wecom-study> dotnet new console -n Ch29Demo
```

### 代码

`Program.cs` 整个替换成下面的代码，换成你的企业 ID 和通讯录同步的 Secret：

```csharp
// Ch29Demo\Program.cs（第 1 步：在根部门下新建「华南区」，再用 simplelist 确认）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 新增部门是写入接口，只能用通讯录同步的 Secret（29.2）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 只传两个必填字段：名称和上级部门。id 不传，由企业微信生成
var resp = await http.PostAsJsonAsync($"department/create?access_token={token}", new { name = "华南区", parentid = 1 });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

// ③ 返回里的 id 就是新部门的 ID，以后改它、删它、往里加人都靠这个数字
int newId = (int)result["id"]!;
Console.WriteLine($"新部门的 ID：{newId}");

// ④ 用第 25 章的 simplelist 确认新部门已经在组织架构里（同一个 Secret 就能调）
var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={token}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
foreach (var d in list["department_id"]!.AsArray())
{
    string mark = (int)d!["id"]! == newId ? "\t← 新建的" : "";
    Console.WriteLine($"部门 {d["id"]}\t上级 {d["parentid"]}\torder {d["order"]}{mark}");
}
```

### 运行

```
PS D:\wecom-study\Ch29Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
{"errcode":0,"errmsg":"created","id":5}
新部门的 ID：5
部门 1	上级 0	order 100000000
部门 2	上级 1	order 99999000
部门 3	上级 1	order 99998000
部门 5	上级 1	order 0	← 新建的
部门 4	上级 3	order 99997000
```

⚠️ 真实企业的成功输出未实机验证。新部门的 ID 以你企业的返回为准。

**注意**：这个程序在真实企业里只能成功运行一次。第二次运行，根部门下已经有「华南区」了，会报 60008（29.8 改坏 1）。模拟接口每次启动都是初始数据，所以每次都能成功。

### 拆解

| 代码 | 作用 |
|---|---|
| `new { name = "华南区", parentid = 1 }` | 请求体只放两个必填字段 |
| `(int)result["id"]!` | 新部门的 ID 在返回的最外层，不像 `department/get` 那样包在 `department` 里 |
| `simplelist` 用同一个 `token` | 读 ID 不需要自建应用的 Secret（29.2） |
| `? "\t← 新建的" : ""` | 只在新部门那一行后面加标记 |

`simplelist` 返回的顺序官方没说（第 25 章），模拟接口是一层一层返回的，所以部门 5 出现在部门 4 前面。要看树形，用第 28 章的程序。

## 29.6 第 2 步：自己指定 id 和 order

在华东区（ID 3）下面建「上海办事处」，ID 定为 30，让它排在华东区下原有的「销售部」前面。`Program.cs` 整个替换成：

```csharp
// Ch29Demo\Program.cs（第 2 步：在华东区下新建「上海办事处」，自己指定 id 和 order）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 写入接口用通讯录同步的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② id 自己定（必须大于 1，不能和已有部门重复）；order 比华东区下的「销售部」（99997000）大，就排在它前面
var body = new { name = "上海办事处", parentid = 3, order = 99998000, id = 30 };
var resp = await http.PostAsJsonAsync($"department/create?access_token={token}", body);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

// ③ 只看华东区（ID 3）和它下面的部门，同级按 order 从大到小排，和后台的显示顺序一致
var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={token}&id=3");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
var below = list["department_id"]!.AsArray()
    .Where(d => (int)d!["parentid"]! == 3)
    .OrderByDescending(d => (long)d!["order"]!);
Console.WriteLine("华东区下面的部门（按 order 从大到小）：");
foreach (var d in below)
    Console.WriteLine($"  部门 {d!["id"]}\torder {d["order"]}");
```

### 运行结果（模拟接口实测）

```
{"errcode":0,"errmsg":"created","id":30}
华东区下面的部门（按 order 从大到小）：
  部门 30	order 99998000
  部门 4	order 99997000
```

### 拆解

| 代码 | 作用 |
|---|---|
| `id = 30` | 返回的 `id` 就是 30。指定 id 前先确认没被占用（29.8 改坏 4） |
| `order = 99998000` | 比「销售部」的 99997000 大，所以排在它前面。order 是同一个上级下面比大小，和别的上级下的部门无关 |
| `simplelist?...&id=3` | 只取华东区这一支（第 25 章） |
| `.Where(d => (int)d!["parentid"]! == 3)` | 去掉华东区自己，只留直接下级 |

## 29.7 原理：同一上级下不能重名

这是本章第二个新概念。第 28 章已经看到，示例企业有两个「销售部」：一个在公司下面，一个在华东区下面。它们能同时存在，是因为名称只要求**在同一个上级下唯一**。

![部门名称只在「同一个上级下面」不能重复](images/ch29-02-同一上级下不能重名.png)

| 你想做的 | 结果 |
|---|---|
| 公司下再建一个「销售部」 | 60008，公司下已经有了 |
| 销售部下面建一个「销售部」 | 可以，销售部下面还没有同名的 |

所以第 40 章按 Excel 建部门时，判断「这个部门有没有」不能只看名称，要看「上级 + 名称」，也就是第 28 章练习 1 的完整路径。

## 29.8 改坏一处试试

### 改坏 1：同一上级下重名

把第 1 步的 `name = "华南区"` 改成 `name = "销售部"`。模拟接口实测：

```
{"errcode":60008,"errmsg":"department existed, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=60008"}
```

全局错误码 60008 的说明是「部门已存在：部门ID或者部门名称已存在」。⚠️ 真实服务器对重名返回 60008 未实测，errmsg 的原文也未实测。改回「华南区」。

### 改坏 2：上级部门不存在

把 `parentid = 1` 改成 `parentid = 99`。模拟接口实测：

```
{"errcode":60004,"errmsg":"parent department not found, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=60004"}
```

全局错误码 60004「父部门不存在：需要确认父亲部门ID是否有带，并且存在通讯录中」。说明里的「是否有带」指的是请求里有没有 parentid，所以**忘了传 parentid** 也是这个错误。把 `parentid = 1` 整个删掉，模拟接口同样返回 60004。⚠️ 真实服务器这两种情况都未实测。

### 改坏 3：名称里有不允许的字符

把名称写成 `"华南区?"`。模拟接口实测：

```
{"errcode":60009,"errmsg":"department name contains invalid char, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=60009"}
```

全局错误码 60009「部门名称含有非法字符」。⚠️ 真实服务器未实测。

注意 `/` **不在**不允许的字符里。理论上可以建一个名字就叫「华东区/销售部」的部门，这会和第 40 章用 `/` 分隔的完整路径混淆。部门名称里不要用 `/`。⚠️ 真实企业能不能建成未实机验证。

### 改坏 4：指定的 id 已被占用

把第 2 步的 `id = 30` 改成 `id = 2`。模拟接口实测：

```
{"errcode":60008,"errmsg":"department id existed, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=60008"}
```

和重名是同一个错误码。全局错误码 60008 把 ID 重复和名称重复写在一起，真实服务器是不是也返回 60008，⚠️ 未实测。只看 errcode 分不出是哪一种原因，要靠 errmsg 或者自己先查 `simplelist`。

## 29.9 出错了怎么办

| errcode | 含义（全局错误码） | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40014 | 不合法的 access_token | token 复制错 | 重新调 `gettoken` | ✅ 真实服务器 |
| 41001 | 缺少 access_token | 网址里 `access_token=` 拼错 | 检查网址 | ✅ 真实服务器 |
| 60008 | 部门已存在 | 同一上级下重名，或指定的 id 被占用 | 换名称或换 id；要「有就跳过」看练习 2 | 模拟接口；⚠️ 真实服务器未实测 |
| 60004 | 父部门不存在 | parentid 写错或没传 | 用第 25 章查上级部门 ID | 模拟接口；⚠️ 真实服务器未实测 |
| 60001 | 部门长度不符合限制 | 名称为空或太长 | 创建部门文档写 1~64 个 UTF-8 字符，60001 的说明写不能超过 32 个字，以哪个为准 ⚠️ 未核实；稳妥起见控制在 32 个字以内 | 模拟接口；⚠️ 真实服务器未实测 |
| 60009 | 部门名称含有非法字符 | 名称里有 `\ : * ? " < > \|` | 去掉这些字符 | 模拟接口；⚠️ 真实服务器未实测 |
| 48002 | API 接口无权限调用 | 用了自建应用的 Secret，或通讯录同步的权限是「只读」 | 换通讯录同步的 Secret，权限设成编辑 | ⚠️ 未实测 |
| 60020 | 不安全的访问 IP | IP 不在通讯录同步的企业可信IP里 | 第 4 章 | ⚠️ 未实测 |
| 不确定 | 超过 15 层、部门总数超过 3 万 | 层级太深 | 减少层级 | ⚠️ 未实测，错误码文档没写，未核实 |

真实服务器的两行是用假 access_token 调 `department/create` 实测的：

```
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797438876427491080642937], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
{"errcode":41001,"errmsg":"access_token missing, hint: [1797438876204411787638760], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=41001"}
```

假 token 的请求体里带了正常的 name 和 parentid，服务器先检查凭证就返回了，所以 60xxx 那几行要真实企业才能看到。指定 `id = 1` 或 `id = 0`（文档要求大于 1）会返回什么，⚠️ 未核实。

---

## 🧱 类比

部门表是自引用表（第 25 章），新建部门就是 `INSERT`：

| 企业微信 | SQL Server |
|---|---|
| 不传 id，返回新 id | `INSERT INTO Dept (Name, ParentId) VALUES (N'华南区', 1); SELECT SCOPE_IDENTITY();`，Id 是自增列 |
| 自己指定 id | `SET IDENTITY_INSERT Dept ON` 后插入指定的 Id |
| 同一上级下不能重名（60008） | 在 `(ParentId, Name)` 上建了唯一索引，插入重复时报 2601 |
| 上级不存在（60004） | `ParentId` 上有外键约束，插入不存在的上级时报 547 |

和 SQL 不同的地方：企业微信没有事务。连着建三个部门，第二个失败了，第一个不会自动撤销。

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 程序第一次运行成功，第二次报 60008 | 部门已经建过了 | 遇到 60008 当作「已存在」跳过（练习 2），或者先查再建 |
| 下级部门建到了错误的地方 | 下级的 parentid 写死了数字，而上级是新建的，ID 和你想的不一样 | 用上级的返回值 `id` 当 parentid（练习 1） |
| 新部门排在同级最后 | 没传 order（模拟接口给 0；⚠️ 真实企业未实机验证） | 需要指定顺序就传 order，值大的排前面 |
| 用自建应用的 Secret 建部门报错 | 自建应用只能读通讯录，不能写 | 用通讯录同步的 Secret |
| 建好部门马上往里加人，偶尔失败 | 官方建议建部门和加人按顺序做 | 等 `department/create` 返回成功、拿到 id 以后再加人 |
| 部门名称里用了 `/` | `/` 是允许的字符，会和完整路径混淆 | 名称里不用 `/` |

## 🎯 动手练习

### 练习 1：建一个带下级的分支

先在根部门下建「华南区」，再在华南区下面建「广州办事处」「深圳办事处」，最后用 `simplelist` 带 `id` 只列出华南区这一支。

**验收标准**：

- 每个部门新建后输出一行，带新 ID 和上级 ID；
- 两个办事处的上级 ID 等于华南区的新 ID，程序里**没有写死**这个数字；
- 最后输出 `部门 N 这一支共 3 个部门：`，下面 3 行。

### 练习 2：已经存在就跳过

写一个程序，依次新建下面 5 个部门，每个输出一行结果：

| 名称 | 上级 |
|---|---|
| 华南区 | 1 |
| 华南区 | 1 |
| 销售部 | 1 |
| 销售部 | 3 |
| 销售部 | 2 |

**验收标准**：

- 遇到 60008 输出「已存在，跳过」，不中断；
- 第 2 行（第二次建华南区）、第 3、4 行显示已存在；第 1、5 行成功；
- 你能说出第 5 行为什么能成功。

卡住了看文末参考答案。

## 📌 一句话总结

`department/create` 传 name 和 parentid，保存返回的 id；同一上级下不能重名。

## 下一章

部门建好以后，名称、上级、排序都可能要改。第 30 章讲 [修改部门](ch30-update-department.md)：`department/update`。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：写一个本地函数 `Create`，成功返回新 ID，失败返回 0。先建华南区，拿到它的 ID，再拿这个 ID 当两个办事处的 parentid。

```csharp
// Ch29Demo\Program.cs（练习 1 参考答案：建「华南区」，再在它下面建两个办事处）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 写入接口用通讯录同步的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// 新建一个部门，成功返回新 ID，失败打印返回并返回 0
async Task<int> Create(string name, int parentId)
{
    var resp = await http.PostAsJsonAsync($"department/create?access_token={token}", new { name, parentid = parentId });
    var json = await resp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)json!["errcode"]! != 0) { Console.WriteLine($"新建「{name}」失败：{json.ToJsonString()}"); return 0; }
    Console.WriteLine($"新建「{name}」成功，ID {json["id"]}，上级 {parentId}");
    return (int)json["id"]!;
}

// ① 先建上级，拿到它的 ID
int southId = await Create("华南区", 1);
if (southId == 0) return;

// ② 下级的 parentid 用上一步返回的 ID，不要写死数字
await Create("广州办事处", southId);
await Create("深圳办事处", southId);

// ③ simplelist 带 id，只看华南区这一支
var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={token}&id={southId}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
Console.WriteLine($"部门 {southId} 这一支共 {list["department_id"]!.AsArray().Count} 个部门：");
foreach (var d in list["department_id"]!.AsArray())
    Console.WriteLine($"  部门 {d!["id"]}\t上级 {d["parentid"]}");
```

模拟接口实测输出：

```
新建「华南区」成功，ID 5，上级 1
新建「广州办事处」成功，ID 6，上级 5
新建「深圳办事处」成功，ID 7，上级 5
部门 5 这一支共 3 个部门：
  部门 5	上级 1
  部门 6	上级 5
  部门 7	上级 5
```

真实企业里华南区的 ID 不一定是 5，程序照样正确，因为它用的是返回值。

### 练习 2 参考答案

思路：每次都直接调 `department/create`，按 errcode 分三种情况输出。60008 当作「已经建过了」。

```csharp
// Ch29Demo\Program.cs（练习 2 参考答案：部门已经存在时跳过，程序可以重复运行）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 写入接口用通讯录同步的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// 要建的部门：（名称，上级 ID）。「华南区」故意写两次，模拟程序运行第二遍；「销售部」在根部门下本来就有
var todo = new[] { ("华南区", 1), ("华南区", 1), ("销售部", 1), ("销售部", 3), ("销售部", 2) };

foreach (var (name, parentId) in todo)
{
    var resp = await http.PostAsJsonAsync($"department/create?access_token={token}", new { name, parentid = parentId });
    var json = await resp.Content.ReadFromJsonAsync<JsonNode>();
    int code = (int)json!["errcode"]!;
    if (code == 0)
        Console.WriteLine($"上级 {parentId} 下新建「{name}」：成功，ID {json["id"]}");
    else if (code == 60008)
        Console.WriteLine($"上级 {parentId} 下新建「{name}」：已存在，跳过");   // 同一上级下重名，当作「已经建过了」
    else
        Console.WriteLine($"上级 {parentId} 下新建「{name}」：失败，errcode={code}");
}
```

模拟接口实测输出：

```
上级 1 下新建「华南区」：成功，ID 5
上级 1 下新建「华南区」：已存在，跳过
上级 1 下新建「销售部」：已存在，跳过
上级 3 下新建「销售部」：已存在，跳过
上级 2 下新建「销售部」：成功，ID 6
```

第 5 行成功，是因为销售部（ID 2）下面原来没有部门，「销售部」这个名字在那里不重复。

这种「先建，报重复就跳过」的做法有一个缺点：跳过时拿不到已有部门的 ID，而且 60008 也可能是指定的 id 被占用（29.8 改坏 4）。需要已有部门的 ID 时，要先用 `simplelist` 和 `department/get` 查出「上级 + 名称」对应的 ID，第 40 章就是这样做的。
