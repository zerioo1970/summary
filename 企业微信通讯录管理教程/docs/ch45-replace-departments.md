# 第 45 章 全量覆盖部门

## 这一章解决什么问题

公司调整组织架构：撤销一个部门、新设一个部门、几个部门改名。第 29–31 章的做法是逐个调 `department/create`、`update`、`delete`。这一章用 `batch/replaceparty`（全量覆盖部门）：把调整后完整的组织架构写成一个 CSV 交给企业微信，任务完成后企业的部门和文件完全一致。重点讲两件事：**文件里没有的部门，下面还有人时不会马上删除**；**结果里的 `action` 怎样看出每个部门做了什么**。

## 开始之前

- 前面几章你已经会了：
  - 第 25 章：用 `department/simplelist` 取全部部门 ID、上级、排序；
  - 第 26 章：用自建应用的 Secret 调 `department/get` 读部门名称；
  - 第 31 章：部门下还有成员或子部门时删不掉；
  - 第 43 章：上传、提交、轮询的完整流程；
  - 第 44 章：全量覆盖之前先预览，列出将被删除的东西。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：60 分钟。

本章的新概念有两个：**延迟删除**（部门里还有人，等人移走以后再删）、**按位或**（一个数字里同时记录几个开关）。

> ⚠️ 本章的程序会修改、可能删除你企业里的部门。先在测试企业里试，或者只运行第 1 步的预览。

---

## 45.1 这个接口是做什么的

**白话定义**：`batch/replaceparty` 接收一个部门 CSV 的 media_id，以**部门 ID** 为准对上号：文件里有的部门新建或修改，文件里没有的部门删除（有人的暂缓）。和第 44 章一样是异步任务，用 `batch/getresult` 查结果，`type` 是 `replace_party`。

**用在什么场景**：

| 场景 | 说明 |
|---|---|
| 外部系统（人事、ERP）是组织架构的唯一来源 | 导出完整部门表，全量覆盖一次 |
| 整个通讯录按外部系统重建 | 官方建议：**先全量覆盖部门，再全量覆盖成员**（[异步批量接口概述](https://developer.work.weixin.qq.com/document/path/90979)，内容已转述）。先有部门，成员文件里的部门 ID 才对得上 |

**什么时候不该用它**：

| 情况 | 应该用什么 |
|---|---|
| 只新建或改名一两个部门 | 第 29、30 章逐个调，立刻知道结果 |
| 外部系统没有固定的部门 ID，只有部门名称 | 不适合。这个接口按 ID 对上号；ID 对不上，改名会变成「删一个、建一个」 |
| 只想加部门，不想删任何部门 | 逐个调 `department/create`（第 29 章）。全量覆盖会删掉文件里没有的空部门 |

## 45.2 原理：四种情况和延迟删除

官方文档的规则（[全量覆盖部门](https://developer.work.weixin.qq.com/document/path/90982)，内容已转述）：

| 这个部门 ID | 结果 |
|---|---|
| 文件里有，通讯录里也有 | 修改 |
| 文件里有，通讯录里没有 | 新建 |
| 文件里没有，通讯录里有，部门下**没有**任何成员或子部门 | 删除 |
| 文件里没有，通讯录里有，部门下**还有**成员或子部门 | **暂时不删除**；下次导入成员把人从这个部门移出后，自动删除 |

![全量覆盖部门：按部门 ID 对上号，四种情况](images/ch45-01-部门的四种情况.png)

最后一条和第 31 章的 `department/delete` 是同一个道理：部门里还有人时不能删。区别是 `department/delete` 直接报 60005，这里不报错，只是**记着**，等你用第 43、44 章的导入把人移走，企业微信自动补删。

这意味着：任务完成后，企业的部门**不一定**马上和文件一致。要确认，就用 `department/simplelist` 再查一次（第 2 步的 ⑧）。

⚠️ 只有「导入成员」之后才会补删，还是用 `user/update`（第 18 章）逐个把人移走后也会补删，文档没写，未核实。模拟接口只在导入成员完成后检查。

### result 里的 action

每个部门的结果多一个 `action` 字段，表示对这个部门做了什么。它是几个值**按位或**（bitwise OR）合起来的：

| 值 | 含义 |
|---|---|
| 1 | 新建部门 |
| 2 | 更改部门名称 |
| 4 | 移动部门（换了上级） |
| 8 | 修改部门排序 |

![action 是几个开关拼成的数字：按位或](images/ch45-02-action按位或.png)

一个部门同时改了名称和排序，`action` 就是 2 + 8 = 10。判断某一项用 `&`：`(action & 2) != 0` 表示改了名称。这和 SQL Server 里用一个 `int` 列存几个权限开关、用 `& 4` 判断是一样的写法。

`action` 的取值里**没有「删除」**。被删除和暂不删除的部门会不会出现在 result 里，文档没写，⚠️ 未核实（模拟接口不列）。所以删除情况和第 44 章一样，靠提交前的预览和完成后的 `simplelist` 核对。

### 整个流程

```mermaid
graph TB
    A["目标组织架构<br/>部门名称、ID、上级、排序"] --> B["simplelist 现有部门<br/>list_id 每个部门的人数"]
    B --> C["预览：新建、修改<br/>删除、暂不删除"]
    C --> D["生成部门 CSV<br/>上传、batch/replaceparty"]
    D --> E["轮询 getresult<br/>直到 status 3"]
    E --> F["逐个部门看 action<br/>翻译成文字"]
    F --> G["simplelist 核对<br/>有人的部门还在"]
```

## 45.3 CSV 文件的格式

官方部门模板：`https://work.weixin.qq.com/wework_admin/downloadfile/batch_party_sample.csv`。下载下来（2026 年 12 月实测）是 174 字节、**带 BOM 的 UTF-8**，内容（摘录）：

```
部门名称,部门ID,父部门ID,排序
腾讯科技,1,0,1
总办,2,1,1
微信事业群,3,1,2
产品部,4,3,1
```

| 列 | 必填 | 说明 |
|---|---|---|
| 部门名称 | 是 | 同一个上级下面不能重名 |
| 部门ID | 是 | 必须是数字。**根部门的 ID 是 1** |
| 父部门ID | 是 | 上级部门的 ID。根部门的上级写 0（模板第一行就是这样） |
| 排序 | 否 | 数值大的排在前面。**置空或填 0 表示不修改排序** |

必填和排序的规则依据官方文档 [全量覆盖部门](https://developer.work.weixin.qq.com/document/path/90982)（内容已转述）。

几条容易出错的规则（错误码来自 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)）：

| 规则 | 违反时 |
|---|---|
| 文件里的部门要组成一棵树：每个部门的上级都要在文件里，不能有环 | 302004 组织架构不合法 |
| 部门 ID 不能重复 | 302006 文件中 partyid 有重复 |
| 同一个上级下不能有两个同名部门 | 302007 同一个部门下有两个子部门名字一样 |

文件里一定要有根部门 1 这一行：所有部门的上级最终都要追到它。⚠️ 文件里没有根部门时真实服务器怎样处理，未核实（模拟接口返回 302004）。

## 45.4 接口的原始格式

```
POST https://qyapi.weixin.qq.com/cgi-bin/batch/replaceparty?access_token=ACCESS_TOKEN
```

```json
{
  "media_id": "MOCK_MEDIA_0001_3a8asd892asd8asd"
}
```

| 参数 | 必填 | 说明 |
|---|---|---|
| media_id | 是 | 上传的部门 CSV 的 media_id |
| callback | 否 | 任务完成后的回调，本教程不用 |

和成员导入不同，**没有 `to_invite`**：部门不用邀请。

**权限**：须拥有通讯录的写权限，用通讯录同步的 Secret（API 编辑通讯录）。

返回 `{"errcode":0,"errmsg":"ok","jobid":"xxxxx"}`。查询结果（任务完成时）：

```json
{
  "errcode": 0,
  "errmsg": "ok",
  "status": 3,
  "type": "replace_party",
  "total": 4,
  "percentage": 100,
  "result": [
    { "action": 10, "partyid": 3, "errcode": 0, "errmsg": "ok" },
    { "action": 1, "partyid": 5, "errcode": 0, "errmsg": "ok" }
  ]
}
```

| 字段 | 说明 |
|---|---|
| result[].action | 操作类型，按位或：1 新建，2 改名，4 移动，8 改排序 |
| result[].partyid | 部门 ID |
| result[].errcode、errmsg | 这个部门的处理结果 |

格式依据官方文档 [获取异步任务结果](https://developer.work.weixin.qq.com/document/path/90983)（内容已转述）。

## 45.5 第 1 步：只预览，不提交

目标组织架构：部门 3「华东区」改名「华东大区」并调整排序；新设部门 5「市场部」；撤销部门 4「华东区/销售部」（文件里不写它）。先写一个只读的程序，看看会发生什么。

### 建项目

```
PS D:\wecom-study> dotnet new console -n Ch45Demo
```

⚠️ VS 2026 界面操作未实机验证，步骤见第 13 章。

### 代码

```csharp
// Ch45Demo\Program.cs（第 1 步：提交全量覆盖部门之前，先列出会新建、移动、删除哪些部门）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // simplelist、list_id 用通讯录同步的 Secret 就能调（第 13、25 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ① 以它为准的组织架构。部门 4「华东区/销售部」撤销了，不在里面；排序 0 表示不改排序
var depts = new[]
{
    (Name: "示例科技有限公司", Id: 1, ParentId: 0, Order: 0),
    (Name: "销售部", Id: 2, ParentId: 1, Order: 0),
    (Name: "华东大区", Id: 3, ParentId: 1, Order: 99998500),   // 改名，并调整排序
    (Name: "市场部", Id: 5, ParentId: 1, Order: 0),            // 新部门
};

// ② 企业微信里现在的部门（第 25 章）：只有 ID、上级、排序，没有名称
var sl = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={token}");
if ((int)sl!["errcode"]! != 0) { Console.WriteLine(sl.ToJsonString()); return; }
var current = sl["department_id"]!.AsArray()
    .ToDictionary(d => (int)d!["id"]!, d => (ParentId: (int)d!["parentid"]!, Order: (int)d["order"]!));

// ③ 每个部门有几个人（第 13 章的 dept_user，按部门数记录条数）
var lr = await http.PostAsJsonAsync($"user/list_id?access_token={token}", new { limit = 10000 });
var list = await lr.Content.ReadFromJsonAsync<JsonNode>();
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
var members = list["dept_user"]!.AsArray().GroupBy(x => (int)x!["department"]!).ToDictionary(g => g.Key, g => g.Count());

// ④ 文件里的部门：新建，或者对比上级、排序
foreach (var d in depts)
{
    if (!current.TryGetValue(d.Id, out var c)) { Console.WriteLine($"新建　部门 {d.Id}「{d.Name}」，上级 {d.ParentId}"); continue; }
    var changes = new List<string>();
    if (c.ParentId != d.ParentId) changes.Add($"上级 {c.ParentId} → {d.ParentId}");
    if (d.Order != 0 && c.Order != d.Order) changes.Add($"排序 {c.Order} → {d.Order}");
    Console.WriteLine($"保留　部门 {d.Id}「{d.Name}」{(changes.Count > 0 ? "，" + string.Join("，", changes) : "")}");
}

// ⑤ 文件里没有的部门：没有成员、没有子部门才删除；否则暂不删除（文档 90982）
var inFile = depts.Select(d => d.Id).ToHashSet();
foreach (var id in current.Keys.Where(id => !inFile.Contains(id)))
{
    var subs = current.Where(c => c.Value.ParentId == id).Select(c => c.Key).ToList();
    if (members.ContainsKey(id))
        Console.WriteLine($"暂不删除　部门 {id}：还有 {members[id]} 人，把人移出这个部门后才会删除");
    else if (subs.Count > 0)
        Console.WriteLine($"暂不删除　部门 {id}：下面还有子部门 {string.Join("、", subs)}，子部门删掉后才会删除");
    else
        Console.WriteLine($"删除　部门 {id}：没有成员，也没有子部门");
}
Console.WriteLine("部门名称有没有改，simplelist 看不出来（它不返回名称），要用自建应用调 department/get（练习 2）");
```

### 运行结果（模拟接口实测）

```
保留　部门 1「示例科技有限公司」
保留　部门 2「销售部」
保留　部门 3「华东大区」，排序 99998000 → 99998500
新建　部门 5「市场部」，上级 1
暂不删除　部门 4：还有 1 人，把人移出这个部门后才会删除
部门名称有没有改，simplelist 看不出来（它不返回名称），要用自建应用调 department/get（练习 2）
```

部门 4 里有赵六，所以它暂时不会被删。预览里「保留」后面的名称是文件里的新名称，不是企业里现在的名称。

### 拆解

| 代码 | 作用 |
|---|---|
| `ToDictionary(d => (int)d!["id"]!, d => (ParentId: …, Order: …))` | 现有部门做成「ID → (上级, 排序)」字典，按 ID 查 |
| `GroupBy(x => (int)x!["department"]!)` | `dept_user` 每条记录是「一个人在一个部门」（第 13 章），按部门分组数条数，就是每个部门的直属人数 |
| `if (d.Order != 0 && c.Order != d.Order)` | 排序为 0 表示不改（文档规则），所以 0 不算变化 |
| `current.Where(c => c.Value.ParentId == id)` | 找这个部门的直属子部门。子部门也不在文件里时，会先删子部门；子部门删掉以后这个部门才能删 |

## 45.6 第 2 步：提交，把 action 翻译成文字

`Program.cs` 整个替换成：

```csharp
// Ch45Demo\Program.cs（第 2 步：生成部门 CSV，全量覆盖部门，把每个部门的 action 翻译成文字）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 全量覆盖部门是写通讯录，只能用通讯录同步的 Secret（API 编辑通讯录权限）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 以它为准的组织架构（同第 1 步）。根部门 1 一定要写，上级填 0
var depts = new[]
{
    (Name: "示例科技有限公司", Id: 1, ParentId: 0, Order: 0),
    (Name: "销售部", Id: 2, ParentId: 1, Order: 0),
    (Name: "华东大区", Id: 3, ParentId: 1, Order: 99998500),
    (Name: "市场部", Id: 5, ParentId: 1, Order: 0),
};

// ③ 生成 CSV：表头照官方部门模板「部门名称,部门ID,父部门ID,排序」；排序为 0 时留空，表示不改排序
var sb = new StringBuilder();
sb.AppendLine("部门名称,部门ID,父部门ID,排序");
foreach (var d in depts)
    sb.AppendLine($"{d.Name},{d.Id},{d.ParentId},{(d.Order == 0 ? "" : d.Order.ToString())}");
File.WriteAllText("departments.csv", sb.ToString(), new UTF8Encoding(true));
byte[] bytes = File.ReadAllBytes("departments.csv");
Console.Write(File.ReadAllText("departments.csv"));

// ④ 上传（第 42 章）
var file = new ByteArrayContent(bytes);
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
file.Headers.ContentDisposition = new ContentDispositionHeaderValue("form-data") { Name = "\"media\"", FileName = "\"departments.csv\"" };
file.Headers.ContentDisposition.Parameters.Add(new NameValueHeaderValue("filelength", bytes.Length.ToString()));
string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.Add(file);
var upResp = await http.PostAsync($"media/upload?access_token={token}&type=file", form);
var up = await upResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)up!["errcode"]! != 0) { Console.WriteLine(up.ToJsonString()); return; }

// ⑤ 提交全量覆盖部门。没有 to_invite 参数（部门不用邀请）
var resp = await http.PostAsJsonAsync($"batch/replaceparty?access_token={token}", new { media_id = (string)up["media_id"]! });
var job = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)job!["errcode"]! != 0) { Console.WriteLine(job.ToJsonString()); return; }
string jobId = (string)job["jobid"]!;
Console.WriteLine($"已提交，jobid：{jobId}");

// ⑥ 轮询到完成（第 43 章）
JsonNode result;
for (int i = 1; ; i++)
{
    result = (await http.GetFromJsonAsync<JsonNode>($"batch/getresult?access_token={token}&jobid={jobId}"))!;
    if ((int)result["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
    if ((int)result["status"]! == 3) break;
    if (i == 30) { Console.WriteLine($"1 分钟还没完成，稍后用 jobid {jobId} 再查"); return; }
    await Task.Delay(2000);
}

// ⑦ action 是几个二进制位「按位或」起来的：1 新建，2 改名，4 移动，8 改排序
var bits = new[] { (Bit: 1, Text: "新建部门"), (Bit: 2, Text: "更改名称"), (Bit: 4, Text: "移动部门"), (Bit: 8, Text: "修改排序") };
foreach (var row in result["result"]!.AsArray())
{
    int action = (int)row!["action"]!;
    int code = (int)row["errcode"]!;
    string what = action == 0 ? "没有变化" : string.Join("、", bits.Where(b => (action & b.Bit) != 0).Select(b => b.Text));
    Console.WriteLine($"部门 {row["partyid"]}\taction={action}\t{what}\t{(code == 0 ? "成功" : $"失败：{code} {row["errmsg"]}")}");
}

// ⑧ 再取一次部门列表核对
var sl = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={token}");
if ((int)sl!["errcode"]! != 0) { Console.WriteLine(sl.ToJsonString()); return; }
Console.WriteLine("现在的部门：" + string.Join("，", sl["department_id"]!.AsArray().Select(d => $"{d!["id"]}（上级 {d["parentid"]}）")));
```

这一步没有加「输入 y 确认」：本例里没有部门会被真正删除（部门 4 有人）。你的组织架构里有空部门会被删时，照第 44 章在提交前加上预览和确认。

### 运行结果（模拟接口实测）

```
部门名称,部门ID,父部门ID,排序
示例科技有限公司,1,0,
销售部,2,1,
华东大区,3,1,99998500
市场部,5,1,
已提交，jobid：MOCK_JOB_0001_S0MrnndvRG5fadSlLwiBqiDD
部门 1	action=0	没有变化	成功
部门 2	action=0	没有变化	成功
部门 3	action=10	更改名称、修改排序	成功
部门 5	action=1	新建部门	成功
现在的部门：1（上级 0），2（上级 1），3（上级 1），5（上级 1），4（上级 3）
```

部门 3 同时改了名称和排序，action 是 10；部门 5 是新建，action 是 1。部门 4 不在文件里，但赵六还在里面，所以最后的列表里它**还在**。

⚠️ 真实企业的成功输出未实机验证。没有任何变化的部门（1、2）在真实服务器的 result 里是否出现、action 是不是 0，未核实。新建部门 5 时排序留空，模拟接口记为 0；真实服务器给新部门的默认排序是多少，未核实。

### 拆解

| 代码 | 作用 |
|---|---|
| `(d.Order == 0 ? "" : d.Order.ToString())` | 排序为 0 时写空格子，照文档的「置空不修改」。三元运算两边类型要一样，所以 int 要 `ToString()` |
| `new { media_id = … }` | 没有 `to_invite` |
| `var bits = new[] { (Bit: 1, Text: "新建部门"), … }` | 4 个开关和它们的中文，按顺序排好 |
| `bits.Where(b => (action & b.Bit) != 0)` | 逐个检查哪一位是 1。`10 & 2` 是 2，`10 & 8` 是 8，`10 & 1`、`10 & 4` 是 0 |
| 最后的 `simplelist` | 核对：文件里没有的部门 4 是不是还在 |

## 45.7 改坏一处试试

都在第 2 步的代码上改 `depts` 数组。

### 改坏 1：部门 ID 重复

把市场部的 `Id: 5` 改成 `Id: 2`，和销售部重复：

```csharp
(Name: "市场部", Id: 2, ParentId: 1, Order: 0),
```

运行结果（模拟接口实测，CSV 部分省略）：

```
{"errcode":302006,"errmsg":"duplicate partyid in import file, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=302006"}
```

### 改坏 2：上级部门不存在

把市场部的 `ParentId: 1` 改成 `ParentId: 99`：

```csharp
(Name: "市场部", Id: 5, ParentId: 99, Order: 0),
```

运行结果（模拟接口实测）：

```
{"errcode":302004,"errmsg":"invalid party tree, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=302004"}
```

全量覆盖时，企业微信只看文件里的部门是否组成一棵树。部门 99 不在文件里，市场部就「挂空」了。302004 的说明里列了 5 种可能：不是一棵树、partyid 重复、partyid 为空、部门名称为空、同一父部门下子部门重名。

### 改坏 3：同一个上级下有两个同名部门

把市场部改名为「销售部」，它和部门 2 都在根部门下：

```csharp
(Name: "销售部", Id: 5, ParentId: 1, Order: 0),
```

运行结果（模拟接口实测）：

```
{"errcode":302007,"errmsg":"duplicate party name under same parent, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=302007"}
```

示例企业里部门 4 也叫「销售部」，但它的上级是部门 3，不在同一个上级下，所以不冲突。

三处改坏都是**整个任务**被拒绝，一个部门都没改。⚠️ 真实服务器是在提交时返回这些错误码，还是提交成功、在查询结果时才返回，文档没写，未核实（模拟接口在提交时返回）。英文 errmsg 是模拟接口写的。

## 45.8 出错了怎么办

| errcode | 含义 | 处理办法 | 实测 |
|---|---|---|---|
| 302004 | 组织架构不合法 | 检查每个部门的上级是否在文件里、有没有环、名称和 ID 是否为空、根部门 1 是否在 | 模拟接口；⚠️ 真实服务器未实测 |
| 302006 | 文件中 partyid 有重复 | 去掉重复的部门 ID | 模拟接口；⚠️ 真实服务器未实测 |
| 302007 | 同一个部门下有两个子部门名字一样 | 改名 | 模拟接口；⚠️ 真实服务器未实测 |
| 302008 | 已经有一个导入任务在进行中 | 等上一个任务完成（练习 1 就是一个接一个做） | 模拟接口；⚠️ 真实服务器未实测 |
| 302005 | 批量导入系统失败 | 文档建议重新导入 | ⚠️ 未实测 |
| 40092 | 导入文件存在不合法的内容 | 检查编码（UTF-8）、表头列名 | 模拟接口；⚠️ 真实服务器未实测 |
| 48002 | API 接口无权限调用 | 用通讯录同步的 Secret，编辑权限 | ⚠️ 未实测 |
| 41001 | 缺少 access_token | 检查网址 | ✅ 真实服务器 |
| 40014 | 不合法的 access_token | 重新调 `gettoken` | ✅ 真实服务器 |

真实服务器的两行是用 curl 调 `batch/replaceparty` 实测的：

```
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797438987183701708316302], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
{"errcode":41001,"errmsg":"access_token missing, hint: [1797438988256361973888148], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=41001"}
```

错误码的含义依据官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)（内容已转述）。

---

## 🧱 类比

| 企业微信 | SQL Server |
|---|---|
| 全量覆盖部门 | 对 `Department` 表做带 DELETE 分支的 `MERGE`，按 `DeptId` 对上号 |
| 有人的部门暂不删除 | `Employee.DeptId` 有外键指向 `Department`，DELETE 会被外键挡住；企业微信不报错，而是记下来以后再删 |
| 302004 不是一棵树 | `ParentId` 自引用外键：插入一个上级不存在的部门会违反约束 |
| action 按位或 | 用一个 `int` 列存几个开关，`WHERE Flags & 2 <> 0` 查某一位 |
| 先覆盖部门，再覆盖成员 | 先导入主表，再导入引用它的明细表 |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 任务完成了，撤销的部门还在 | 部门下还有成员或子部门，暂不删除 | 用第 43、44 章的导入把人移走，企业微信会自动补删（练习 1） |
| 一个部门在外部系统里只是改了名，导入后部门里的人都到了「新部门」以外 | 外部系统给改名后的部门换了一个新 ID，企业微信当成「删旧的、建新的」；旧部门有人暂不删除，人还在旧部门里 | 部门 ID 一旦定下就不要变；用外部系统的固定编号作部门 ID |
| 302004，看不出哪里错 | 302004 包含 5 种可能 | 提交前在本地检查：每个上级都在文件里、根部门 1 在、ID 不重复、同一上级下不重名 |
| 用文件里的排序 0 想把部门排到最后，排序没变 | 0 和空表示「不修改排序」 | 写一个具体的小数值，比如 1 |
| 判断 `action == 2` 看是否改名，同时改了排序的部门没被算进去 | action 是按位或，改名加改排序是 10 | 用 `(action & 2) != 0` |
| 先覆盖成员、再覆盖部门，成员都进了「待设置部门」下的新部门 | 成员文件里的部门 ID 还不存在，企业微信自动建了部门（第 43 章） | 按官方建议，先覆盖部门，再覆盖成员 |

## 🎯 动手练习

### 练习 1：把人移走，让撤销的部门自动删除

在第 2 步之后接着做：用第 43 章的增量导入，把赵六的部门改成只在部门 3（文件只有 `账号,所在部门` 两列，一行 `zhaoliu,3`）。每个任务完成后输出一次部门 ID 列表。

**验收标准**：

- 全量覆盖部门完成后，部门列表里还有 4；
- 增量导入成员完成后，部门列表是 `1，2，3，5`，部门 4 没了；
- 第二个任务在第一个完成之后才提交。

### 练习 2：预览时列出改名的部门

第 1 步的预览看不出改名。用自建应用的 Secret 调第 26 章的 `department/get`，读出文件里每个已存在部门的现有名称，和文件对比，输出「改名」或「名称不变」。

**验收标准**：

- 输出 `部门 3：改名「华东区」→「华东大区」`；
- 部门 1、2 输出「名称不变」，部门 5 输出「新建」。

卡住了看文末参考答案。

## 📌 一句话总结

全量覆盖部门按 ID 对上号；有人的部门暂不删除，action 按位或记录新建、改名、移动、改排序。

## 下一章

导入讲完了，接下来是反方向：把企业微信里的数据导出来。第 46 章讲 [导出全部成员](ch46-export-members.md)：`export/simple_user`、`export/user`，以及导出文件的下载和解密。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：两个任务的流程完全一样（生成文件、上传、提交、轮询），只有接口地址、文件内容不同。把两个任务放进一个数组，`foreach` 依次做；`foreach` 里等一个完成才进入下一轮，所以不会遇到 302008。

```csharp
// Ch45Demo\Program.cs（练习 1 参考答案：全量覆盖部门后，把赵六移出部门 4，部门 4 自动删除）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ① 两个任务按顺序做：先全量覆盖部门（没有部门 4），再增量导入成员（赵六只留在部门 3）
//    同一时间只能有一个导入任务（302008），所以第一个完成后才提交第二个
var jobs = new[]
{
    (Api: "batch/replaceparty", FileName: "departments.csv",
     Csv: "部门名称,部门ID,父部门ID,排序\n示例科技有限公司,1,0,\n销售部,2,1,\n华东大区,3,1,99998500\n市场部,5,1,\n"),
    (Api: "batch/syncuser", FileName: "members.csv",
     Csv: "账号,所在部门\nzhaoliu,3\n"),
};

foreach (var j in jobs)
{
    File.WriteAllText(j.FileName, j.Csv, new UTF8Encoding(true));
    byte[] bytes = File.ReadAllBytes(j.FileName);

    var file = new ByteArrayContent(bytes);
    file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
    file.Headers.ContentDisposition = new ContentDispositionHeaderValue("form-data") { Name = "\"media\"", FileName = $"\"{j.FileName}\"" };
    file.Headers.ContentDisposition.Parameters.Add(new NameValueHeaderValue("filelength", bytes.Length.ToString()));
    string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
    using var form = new MultipartFormDataContent(boundary);
    form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
    form.Add(file);
    var upResp = await http.PostAsync($"media/upload?access_token={token}&type=file", form);
    var up = await upResp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)up!["errcode"]! != 0) { Console.WriteLine(up.ToJsonString()); return; }

    // ② replaceparty 没有 to_invite 参数，syncuser 有
    string mediaId = (string)up["media_id"]!;
    object body = j.Api == "batch/syncuser" ? new { media_id = mediaId, to_invite = false } : new { media_id = mediaId };
    var resp = await http.PostAsJsonAsync($"{j.Api}?access_token={token}", body);
    var job = await resp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)job!["errcode"]! != 0) { Console.WriteLine(job.ToJsonString()); return; }
    string jobId = (string)job["jobid"]!;

    JsonNode result;
    for (int i = 1; ; i++)
    {
        result = (await http.GetFromJsonAsync<JsonNode>($"batch/getresult?access_token={token}&jobid={jobId}"))!;
        if ((int)result["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
        if ((int)result["status"]! == 3) break;
        if (i == 30) { Console.WriteLine($"1 分钟还没完成，稍后用 jobid {jobId} 再查"); return; }
        await Task.Delay(2000);
    }
    Console.WriteLine($"{j.Api} 完成：{result["result"]!.ToJsonString()}");

    // ③ 每个任务完成后看一次部门列表
    var sl = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={token}");
    Console.WriteLine("　现在的部门：" + string.Join("，", sl!["department_id"]!.AsArray().Select(d => (int)d!["id"]!)));
}
```

模拟接口实测输出：

```
batch/replaceparty 完成：[{"action":0,"partyid":1,"errcode":0,"errmsg":"ok"},{"action":0,"partyid":2,"errcode":0,"errmsg":"ok"},{"action":10,"partyid":3,"errcode":0,"errmsg":"ok"},{"action":1,"partyid":5,"errcode":0,"errmsg":"ok"}]
　现在的部门：1，2，3，5，4
batch/syncuser 完成：[{"userid":"zhaoliu","errcode":0,"errmsg":"ok"}]
　现在的部门：1，2，3，5
```

`object body = … ? new { … } : new { … }`：两个匿名对象类型不同，要先声明成 `object`。`PostAsJsonAsync` 序列化 `object` 时按实际类型输出字段（实测请求体分别是带 `to_invite` 和不带的两种）。

⚠️ 补删是在导入成员之后发生的，这是文档的说法；模拟接口按这个规则实现。真实企业里补删的时机（任务完成时立即删，还是稍后）未实机验证。

### 练习 2 参考答案

思路：simplelist 只有 ID，名称要用自建应用的 token 逐个 `department/get`（第 26 章）。文件里的新部门在企业里还不存在，不用读。

```csharp
// Ch45Demo\Program.cs（练习 2 参考答案：预览时用自建应用读出部门名称，列出改名的部门）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // simplelist 用它
string appSecret = "自建应用的Secret";    // department/get 读名称用它（第 26 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;
var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

var depts = new[]
{
    (Name: "示例科技有限公司", Id: 1, ParentId: 0, Order: 0),
    (Name: "销售部", Id: 2, ParentId: 1, Order: 0),
    (Name: "华东大区", Id: 3, ParentId: 1, Order: 99998500),
    (Name: "市场部", Id: 5, ParentId: 1, Order: 0),
};

// ① 现有部门 ID（通讯录同步）
var sl = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}");
if ((int)sl!["errcode"]! != 0) { Console.WriteLine(sl.ToJsonString()); return; }
var currentIds = sl["department_id"]!.AsArray().Select(d => (int)d!["id"]!).ToHashSet();

// ② 文件里每个已存在的部门，用 department/get 读出现在的名称，和文件对比
foreach (var d in depts)
{
    if (!currentIds.Contains(d.Id)) { Console.WriteLine($"部门 {d.Id}：新建「{d.Name}」"); continue; }
    var g = await http.GetFromJsonAsync<JsonNode>($"department/get?access_token={appToken}&id={d.Id}");
    if ((int)g!["errcode"]! != 0) { Console.WriteLine($"部门 {d.Id}：读名称失败 {g.ToJsonString()}"); continue; }
    string oldName = (string)g["department"]!["name"]!;
    Console.WriteLine(oldName == d.Name ? $"部门 {d.Id}：名称不变「{d.Name}」" : $"部门 {d.Id}：改名「{oldName}」→「{d.Name}」");
}
```

模拟接口实测输出：

```
部门 1：名称不变「示例科技有限公司」
部门 2：名称不变「销售部」
部门 3：改名「华东区」→「华东大区」
部门 5：新建「市场部」
```
