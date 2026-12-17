# 第 44 章 全量覆盖成员

## 这一章解决什么问题

第 43 章的增量导入只增不删：人事系统里离职的人，企业微信里还在。`batch/replaceuser`（全量覆盖成员）让企业通讯录和文件**完全一致**：文件里没有的人会被**删除**。这一章讲清它和增量导入的区别、企业微信自带的删除保护，以及最重要的一件事：**提交前先用 `user/list_id` 和文件对比，列出将被删除的人，确认后才提交**。

## 开始之前

- 前面几章你已经会了：
  - 第 13 章：用 `user/list_id` 取全部账号；
  - 第 20 章：删除不能恢复，删除前显示名单、输入 y 才删；
  - 第 41 章：以表格为准，表格里没有的人**禁用**（本章练习 2 用导入实现同样的效果）；
  - 第 43 章：生成 CSV、上传、提交、轮询的完整流程，本章直接沿用。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：60 分钟。

本章的新概念有两个：**全量覆盖**（文件里没有的删除）、**删除保护**（要删的人太多时企业微信拒绝执行）。

> ⚠️ 本章的程序会**删除**企业里的成员，不能恢复。不要在正式企业里直接运行；先在测试企业里试，或者只运行第 1 步的预览。

---

## 44.1 这个接口是做什么的

**白话定义**：`batch/replaceuser` 的用法和第 43 章的 `batch/syncuser` 完全一样（上传 CSV、提交、轮询），区别只在规则：任务完成后，企业的成员和文件完全一致，文件里没有的人被删除。

**用在什么场景**：

| 场景 | 说明 |
|---|---|
| 人事系统是唯一的数据来源，企业微信要和它完全一致 | 每次导出全体在职员工，全量覆盖一次 |
| 和第 45 章配合，整个通讯录按外部系统重建 | 官方建议：先全量覆盖部门，再全量覆盖成员（[异步批量接口概述](https://developer.work.weixin.qq.com/document/path/90979)，内容已转述） |

**什么时候不该用它**：

| 情况 | 应该用什么 |
|---|---|
| 只想新增、更新，不想删人 | 第 43 章增量导入 |
| 离职的人要先保留一段时间（交接客户、保留聊天记录） | 第 41 章禁用，或者本章练习 2 的做法 |
| 文件是从几个来源拼起来的，拿不准是不是全员 | 不要用。少一个来源，那部分人就全被删了 |
| 只删几个明确的人 | 第 20、21 章逐个或批量删除 |

## 44.2 原理：三种情况，以及删除保护

官方文档的规则（[全量覆盖成员](https://developer.work.weixin.qq.com/document/path/90981)，内容已转述）：

| 这个账号 | 结果 |
|---|---|
| 文件里有，通讯录里没有 | **新增** |
| 文件里有，通讯录里也有 | **完全以文件为准**；文件里没有的列不更新 |
| 通讯录里有，文件里没有 | **删除** |

![全量覆盖：任务完成后，企业通讯录和文件完全一致](images/ch44-01-全量覆盖的三种情况.png)

**是删除，不是禁用**。文档写的是「执行删除操作」，效果和第 20 章的 `user/delete` 一样：不能恢复。

### 删除保护

文档写明，出于安全考虑，下面两种情形系统会**中止导入**并返回错误码：

| 情形 | 要删除的人数 | 占现有人数 |
|---|---|---|
| 一 | 多于 50 人 | 超过 20% |
| 二 | 少于 50 人 | 超过 80% |

![删除保护：要删的人太多，企业微信中止整个导入](images/ch44-02-删除保护.png)

全局错误码里对应的是 45026「触发删除用户数的保护」。

删除保护只防「文件明显不完整」，比如导出时少了一个部门、只导出了新人。删 15% 的人它不会拦。所以自己的预览和确认不能省。

### 有没有不会被删的人

全局错误码里有 301005「不允许删除创建者」：企业创建人不能从通讯录删除，要先在管理后台转移创建者身份。全量覆盖成员的文档没有提到创建人、管理员的例外：文件里漏了创建人时是跳过、整个任务失败还是 result 里报错，⚠️ 未核实。管理员（非创建人）会不会被删，文档也没写，⚠️ 未核实。按最坏情况处理：**创建人和管理员一定要写进文件**。

### result 里没有 action

`batch/getresult` 的文档里，`replace_user` 的 result 每一项只有 `userid`、`errcode`、`errmsg`，**没有 `action` 字段**；`action`（新建、改名、移动、改排序）只出现在第 45 章的 `replace_party` 里（[获取异步任务结果](https://developer.work.weixin.qq.com/document/path/90983)，内容已转述）。被删除的人会不会出现在 result 里，文档没写，⚠️ 未核实（模拟接口不列）。

所以要知道「实际新增了谁、删除了谁」，本章的做法是**导入前后各取一次 `user/list_id`，对比两份名单**（第 2 步的 ⑨）。

### 整个流程

```mermaid
graph TB
    A["人事名单<br/>（以它为准）"] --> B["user/list_id<br/>企业现有账号"]
    B --> C["对比：将新增、将删除"]
    C --> D{"超过删除保护？"}
    D -- 是 --> E["不提交<br/>先检查名单"]
    D -- 否 --> F{"有人会被删除？"}
    F -- 有 --> G{"输入 y 确认？"}
    G -- 否 --> H["已取消"]
    G -- 是 --> I["生成 CSV、上传<br/>batch/replaceuser"]
    F -- 没有 --> I
    I --> J["轮询 getresult<br/>直到 status 3"]
    J --> K["再取 user/list_id<br/>对比前后名单"]
```

## 44.3 接口的原始格式

```
POST https://qyapi.weixin.qq.com/cgi-bin/batch/replaceuser?access_token=ACCESS_TOKEN
```

```json
{
  "media_id": "MOCK_MEDIA_0001_3a8asd892asd8asd",
  "to_invite": false
}
```

| 参数 | 必填 | 说明 |
|---|---|---|
| media_id | 是 | 上传的 CSV 文件的 media_id（第 42 章） |
| to_invite | 否 | 是否邀请新建的成员，默认 true（第 43 章） |
| callback | 否 | 任务完成后的回调，本教程不用 |

返回 `{"errcode":0,"errmsg":"ok","jobid":"xxxxx"}`，查询结果用第 43 章的 `batch/getresult`，`type` 是 `replace_user`。

| 和第 43 章相同的 | 和第 43 章不同的 |
|---|---|
| CSV 模板（同一个 `batch_user_sample.csv`）、编码、部门写 ID | 地址是 `batch/replaceuser` |
| 请求参数、返回格式、轮询方法 | 文件里没有的人被删除 |
| 权限：通讯录写权限，用通讯录同步的 Secret | 多了删除保护（45026） |

**同一份文件，用两个接口的结果对比**：

| | 增量 `syncuser` | 全量 `replaceuser` |
|---|---|---|
| 文件里的新人 | 新增 | 新增 |
| 文件里的老人 | 更新文件里写了的列 | 以文件为准（同样是写了的列） |
| 文件外的人 | 不动 | **删除** |

正因为留下的人也「以文件为准」，文件里每个人的数据都要写对。比如张三在部门 1 和 2，文件里只写了 `2`，导入后他就只在部门 2 了。

## 44.4 第 1 步：只预览，不提交

先写一个只读的程序：拿人事名单和企业现有账号对比，列出将新增、将更新、将删除的人，并算一下会不会触发删除保护。这个程序不改任何数据，可以放心在正式企业里运行。

### 建项目

```
PS D:\wecom-study> dotnet new console -n Ch44Demo
```

⚠️ VS 2026 界面操作未实机验证，步骤见第 13 章。

### 代码

```csharp
// Ch44Demo\Program.cs（第 1 步：提交全量覆盖之前，先列出会新增谁、会删除谁）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ① 以它为准的名单（来自人事系统）。孙七已经离职，人事系统里没有他
var people = new[]
{
    (Name: "张三", UserId: "zhangsan", Mobile: "13800000001", Depts: new[] { 1, 2 }, Position: "销售经理"),
    (Name: "李四", UserId: "lisi", Mobile: "13800000002", Depts: new[] { 2 }, Position: "销售员"),
    (Name: "王五", UserId: "wangwu", Mobile: "13800000003", Depts: new[] { 3 }, Position: "区域经理"),
    (Name: "赵六", UserId: "zhaoliu", Mobile: "13800000004", Depts: new[] { 3, 4 }, Position: "销售员"),
    (Name: "周八", UserId: "zhouba", Mobile: "13900000006", Depts: new[] { 2 }, Position: "销售员"),   // 新人
};

// ② 企业微信里现在有谁（第 13 章，去重）。账号比较忽略大小写
var listResp = await http.PostAsJsonAsync($"user/list_id?access_token={token}", new { limit = 10000 });
var list = await listResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
var current = list["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
var inFile = people.Select(p => p.UserId).ToHashSet(StringComparer.OrdinalIgnoreCase);
var inCorp = current.ToHashSet(StringComparer.OrdinalIgnoreCase);

// ③ 三种情况：只在文件里 → 新增；两边都有 → 以文件为准更新；只在企业里 → 删除
var toAdd = people.Where(p => !inCorp.Contains(p.UserId)).Select(p => p.UserId).ToList();
var toUpdate = people.Where(p => inCorp.Contains(p.UserId)).Select(p => p.UserId).ToList();
var toDelete = current.Where(id => !inFile.Contains(id)).ToList();

Console.WriteLine($"企业现有 {current.Count} 人，文件里 {people.Length} 人");
Console.WriteLine($"将新增 {toAdd.Count} 人：{string.Join(", ", toAdd)}");
Console.WriteLine($"将更新 {toUpdate.Count} 人：{string.Join(", ", toUpdate)}");
Console.WriteLine($"将删除 {toDelete.Count} 人：{string.Join(", ", toDelete)}");

// ④ 官方的删除保护（文档 90981）：超过就整个任务中止。先在本地算一遍
int n = toDelete.Count;
bool blocked = (n >= 50 && n > current.Count * 0.2) || (n < 50 && n > current.Count * 0.8);
Console.WriteLine(blocked
    ? $"删除 {n} 人，占现有人数的 {n * 100 / current.Count}%，会触发企业微信的删除保护，导入会被中止"
    : $"删除 {n} 人，占现有人数的 {n * 100 / current.Count}%，不会触发删除保护");
```

### 运行结果（模拟接口实测）

```
企业现有 5 人，文件里 5 人
将新增 1 人：zhouba
将更新 4 人：zhangsan, lisi, wangwu, zhaoliu
将删除 1 人：sunqi
删除 1 人，占现有人数的 20%，不会触发删除保护
```

人数一样都是 5，但不是同一批人：多了周八，少了孙七。只看人数很容易以为「没变化」。

### 拆解

| 代码 | 作用 |
|---|---|
| `Distinct(StringComparer.OrdinalIgnoreCase)` | 去重（第 13 章），并且忽略大小写。企业微信比较账号时忽略大小写（第 17 章），`LiSi` 和 `lisi` 是同一个人 |
| `ToHashSet(StringComparer.OrdinalIgnoreCase)` | 做成集合，`Contains` 查得快，同样忽略大小写 |
| `current.Where(id => !inFile.Contains(id))` | 在企业里、不在文件里的人，就是将被删除的人 |
| `(n >= 50 && n > current.Count * 0.2) \|\| (n < 50 && n > current.Count * 0.8)` | 文档的两种删除保护情形。正好 50 人时归到哪一种文档没写，这里归到第一种，⚠️ 未核实 |

`user/list_id` 只给账号，所以预览里只有账号，没有姓名。要显示姓名，用自建应用的 Secret 逐个 `user/get`（第 14 章），或者从人事名单里取（只有新增和更新的人才在名单里，将被删除的人只能用 `user/get` 查）。

## 44.5 第 2 步：确认后提交，完成后对比前后名单

在预览的基础上：超过删除保护就不提交；有人会被删就要求输入 y；确认后生成 CSV、上传、提交 `batch/replaceuser`、轮询，最后再取一次 `user/list_id`，对比前后名单。

`Program.cs` 整个替换成：

```csharp
// Ch44Demo\Program.cs（第 2 步：预览、确认后全量覆盖成员，完成后对比前后名单）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 全量覆盖是写通讯录，只能用通讯录同步的 Secret（API 编辑通讯录权限）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 以它为准的名单。全量覆盖时，留下来的人也要把数据写对：文件里写了的字段完全以文件为准
var people = new[]
{
    (Name: "张三", UserId: "zhangsan", Mobile: "13800000001", Depts: new[] { 1, 2 }, Position: "销售经理"),
    (Name: "李四", UserId: "lisi", Mobile: "13800000002", Depts: new[] { 2 }, Position: "销售员"),
    (Name: "王五", UserId: "wangwu", Mobile: "13800000003", Depts: new[] { 3 }, Position: "区域经理"),
    (Name: "赵六", UserId: "zhaoliu", Mobile: "13800000004", Depts: new[] { 3, 4 }, Position: "销售员"),
    (Name: "周八", UserId: "zhouba", Mobile: "13900000006", Depts: new[] { 2 }, Position: "销售员"),
};

// ③ 预览：和企业里现有的人对比（第 1 步）
var listResp = await http.PostAsJsonAsync($"user/list_id?access_token={token}", new { limit = 10000 });
var list = await listResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
var before = list["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
var inFile = people.Select(p => p.UserId).ToHashSet(StringComparer.OrdinalIgnoreCase);
var inCorp = before.ToHashSet(StringComparer.OrdinalIgnoreCase);
var toAdd = people.Where(p => !inCorp.Contains(p.UserId)).Select(p => p.UserId).ToList();
var toDelete = before.Where(id => !inFile.Contains(id)).ToList();
Console.WriteLine($"企业现有 {before.Count} 人，文件里 {people.Length} 人");
Console.WriteLine($"将新增 {toAdd.Count} 人：{string.Join(", ", toAdd)}");
Console.WriteLine($"将删除 {toDelete.Count} 人：{string.Join(", ", toDelete)}");

// ④ 删除保护：本地先算，会被中止的就不提交
int n = toDelete.Count;
if ((n >= 50 && n > before.Count * 0.2) || (n < 50 && n > before.Count * 0.8))
{
    Console.WriteLine($"要删除 {n} 人，超过企业微信的删除保护限制，请先检查名单是否完整。没有提交。");
    return;
}

// ⑤ 有人会被删除时，必须输入 y 确认。删除不能恢复（第 20 章）
if (n > 0)
{
    Console.Write($"以上 {n} 人将被删除，不能恢复。确定提交吗？输入 y 确认：");
    if (Console.ReadLine()?.Trim().ToLower() != "y") { Console.WriteLine("已取消，没有提交。"); return; }
}

// ⑥ 生成 CSV 并上传（第 43 章）
var sb = new StringBuilder();
sb.AppendLine("姓名,账号,手机号,所在部门,职位");
foreach (var p in people)
    sb.AppendLine($"{p.Name},{p.UserId},{p.Mobile},{string.Join(";", p.Depts)},{p.Position}");
File.WriteAllText("members.csv", sb.ToString(), new UTF8Encoding(true));
byte[] bytes = File.ReadAllBytes("members.csv");

var file = new ByteArrayContent(bytes);
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
file.Headers.ContentDisposition = new ContentDispositionHeaderValue("form-data") { Name = "\"media\"", FileName = "\"members.csv\"" };
file.Headers.ContentDisposition.Parameters.Add(new NameValueHeaderValue("filelength", bytes.Length.ToString()));
string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.Add(file);
var upResp = await http.PostAsync($"media/upload?access_token={token}&type=file", form);
var up = await upResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)up!["errcode"]! != 0) { Console.WriteLine(up.ToJsonString()); return; }

// ⑦ 提交全量覆盖。请求体和 batch/syncuser 一样，只是地址不同
var resp = await http.PostAsJsonAsync($"batch/replaceuser?access_token={token}", new { media_id = (string)up["media_id"]!, to_invite = false });
var job = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)job!["errcode"]! != 0) { Console.WriteLine(job.ToJsonString()); return; }
string jobId = (string)job["jobid"]!;
Console.WriteLine($"已提交，jobid：{jobId}");

// ⑧ 轮询到完成（第 43 章）
JsonNode result;
for (int i = 1; ; i++)
{
    result = (await http.GetFromJsonAsync<JsonNode>($"batch/getresult?access_token={token}&jobid={jobId}"))!;
    if ((int)result["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
    if ((int)result["status"]! == 3) break;
    if (i == 30) { Console.WriteLine($"1 分钟还没完成，稍后用 jobid {jobId} 再查"); return; }
    await Task.Delay(2000);
}
foreach (var row in result["result"]!.AsArray())
{
    int code = (int)row!["errcode"]!;
    Console.WriteLine(code == 0 ? $"{row["userid"]}\t成功" : $"{row["userid"]}\t失败：{code} {row["errmsg"]}");
}

// ⑨ result 里没有「删了谁」，用前后两次 user/list_id 对比得出
var afterResp = await http.PostAsJsonAsync($"user/list_id?access_token={token}", new { limit = 10000 });
var afterList = await afterResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)afterList!["errcode"]! != 0) { Console.WriteLine(afterList.ToJsonString()); return; }
var after = afterList["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
var added = after.Except(before, StringComparer.OrdinalIgnoreCase).ToList();
var deleted = before.Except(after, StringComparer.OrdinalIgnoreCase).ToList();
Console.WriteLine($"完成。实际新增 {added.Count} 人：{string.Join(", ", added)}；实际删除 {deleted.Count} 人：{string.Join(", ", deleted)}");
Console.WriteLine($"现在企业共 {after.Count} 人：{string.Join(", ", after)}");
```

### 运行结果：输入 y（模拟接口实测）

```
企业现有 5 人，文件里 5 人
将新增 1 人：zhouba
将删除 1 人：sunqi
以上 1 人将被删除，不能恢复。确定提交吗？输入 y 确认：y
已提交，jobid：MOCK_JOB_0001_S0MrnndvRG5fadSlLwiBqiDD
zhangsan	成功
lisi	成功
wangwu	成功
zhaoliu	成功
zhouba	成功
完成。实际新增 1 人：zhouba；实际删除 1 人：sunqi
现在企业共 5 人：zhangsan, lisi, wangwu, zhaoliu, zhouba
```

确认那一行末尾的 `y` 是按键盘输入时的样子补上的；实测用管道输入，屏幕上不显示（第 20 章说明过）。result 里只有文件里的 5 行，孙七被删除这件事只能从前后对比看出来。⚠️ 真实企业的成功输出未实机验证。

### 运行结果：输入 n（模拟接口实测）

```
企业现有 5 人，文件里 5 人
将新增 1 人：zhouba
将删除 1 人：sunqi
以上 1 人将被删除，不能恢复。确定提交吗？输入 y 确认：n
已取消，没有提交。
```

### 拆解

| 代码 | 作用 |
|---|---|
| 第 ④ 段的删除保护判断 | 企业微信反正会拒绝的任务，本地先拦下，并提示「名单是否完整」 |
| `if (n > 0)` 才要求确认 | 没人会被删时，全量覆盖和增量导入效果一样，不用确认 |
| `PostAsJsonAsync($"batch/replaceuser?…", new { media_id = …, to_invite = false })` | 和第 43 章只差地址 |
| `after.Except(before, …)`、`before.Except(after, …)` | 集合求差：导入后多出来的是新增的，导入后没了的是删除的。相当于 SQL 的 `EXCEPT` |

预览和提交之间如果有人在后台加了人，这个人不在文件里，也会被删除。预览完尽快提交，不要预览完放一晚上再确认。

## 44.6 改坏一处试试

都在第 2 步的代码上改。

### 改坏 1：文件里只剩新人

把 `people` 里张三到赵六 4 行删掉，只留周八，模拟「导出人事数据时只导出了本月入职的人」。运行结果（模拟接口实测）：

```
企业现有 5 人，文件里 1 人
将新增 1 人：zhouba
将删除 5 人：zhangsan, lisi, wangwu, zhaoliu, sunqi
要删除 5 人，超过企业微信的删除保护限制，请先检查名单是否完整。没有提交。
```

本地的判断先拦下了。再把第 ④ 段的 `if` 条件改成 `if (false)`，跳过本地判断，输入 y 提交，看企业微信怎么处理（模拟接口实测）：

```
以上 5 人将被删除，不能恢复。确定提交吗？输入 y 确认：{"errcode":45026,"errmsg":"trigger delete user protection, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=45026"}
```

删 5 人占 100%，属于「少于 50 人且超过 80%」，整个导入被中止，一个人都不删，周八也没有新增。⚠️ 真实服务器是在提交时返回 45026，还是提交成功、在 `getresult` 或回调里才返回，文档只说「中止导入并返回相应的错误码」，未核实（模拟接口在提交时返回）。程序在提交和查询两处都检查了 `errcode`，两种情况都能发现。

### 改坏 2：名单里漏了一个人

把王五那一行删掉，模拟「人事系统里王五的数据被误删」。运行结果（模拟接口实测，输入 n）：

```
企业现有 5 人，文件里 4 人
将新增 1 人：zhouba
将删除 2 人：wangwu, sunqi
以上 2 人将被删除，不能恢复。确定提交吗？输入 y 确认：n
已取消，没有提交。
```

删 2 人占 40%，不会触发删除保护。如果没有预览和确认，王五会被直接删除。这就是本章最重要的一点：**删除保护只拦大面积误删，漏掉一两个人只有你自己的预览能发现。**

## 44.7 出错了怎么办

| errcode | 含义 | 处理办法 | 实测 |
|---|---|---|---|
| 45026 | 触发删除用户数的保护 | 检查文件是否完整；确实要删这么多人，就分几次删（先用第 21 章删掉一部分，再全量覆盖） | 模拟接口；⚠️ 真实服务器未实测，返回位置未核实 |
| 301005 | 不允许删除创建者 | 把创建人写进文件；要删就先在后台转移创建者 | ⚠️ 未实测，全量覆盖时是否返回它未核实 |
| 302003 | 文件中 userid 有重复 | 去掉重复行（第 43 章改坏 2） | 模拟接口；⚠️ 真实服务器未实测 |
| 302008 | 已经有一个导入任务在进行中 | 等上一个任务完成 | 模拟接口；⚠️ 真实服务器未实测 |
| 40092 | 导入文件存在不合法的内容 | 检查编码、列名（第 43 章改坏 3） | 模拟接口；⚠️ 真实服务器未实测 |
| 40007 | 不合法的 media_id | 重新上传 | 模拟接口；⚠️ 真实服务器未实测 |
| 48002 | API 接口无权限调用 | 用通讯录同步的 Secret，编辑权限 | ⚠️ 未实测 |
| 41001 | 缺少 access_token | 检查网址 | ✅ 真实服务器 |
| 40014 | 不合法的 access_token | 重新调 `gettoken` | ✅ 真实服务器 |

真实服务器的两行是用 curl 调 `batch/replaceuser` 实测的：

```
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797438986194831859220630], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
{"errcode":41001,"errmsg":"access_token missing, hint: [1797438986437733801243702], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=41001"}
```

错误码的含义依据官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)（内容已转述）。每一行的错误（60104 手机号已存在等）和第 43 章一样，见 43.10。

---

## 🧱 类比

| 企业微信 | SQL Server |
|---|---|
| 全量覆盖成员 | `MERGE … WHEN MATCHED THEN UPDATE WHEN NOT MATCHED THEN INSERT WHEN NOT MATCHED BY SOURCE THEN DELETE` |
| 第 1 步的预览 | 正式 `MERGE` 之前先跑一遍 `SELECT … FROM Employee WHERE UserId NOT IN (SELECT UserId FROM 临时表)`，看看会删谁 |
| 删除保护 | 像在触发器里写「一次 DELETE 超过 20% 的行就 ROLLBACK」，防的是 `WHERE` 条件写漏 |
| 前后两次 `user/list_id` 对比 | `MERGE` 的 `OUTPUT $action` 能直接告诉你每行做了什么；企业微信的 replace_user 结果里没有这个，只能前后对比 |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 以为离职的人会被禁用，结果被删了 | 全量覆盖是删除，不是禁用 | 要保留就用第 41 章，或练习 2 的做法 |
| 某个部门的人全没了 | 导出人事数据时漏了这个部门，删除人数又没超过保护限制 | 每次都先预览，看将删除名单 |
| 张三从部门 1 消失了 | 文件里只写了他的一个部门，留下的人也以文件为准 | 文件里每个人的数据都要完整、正确 |
| 刚在后台加的人，导入后不见了 | 他不在文件里 | 预览完尽快提交；导入期间不要在后台加人 |
| 想看 result 里的 action 区分新增和删除，没有这个字段 | replace_user 的 result 只有 userid、errcode、errmsg | 用前后两次 `user/list_id` 对比 |
| 一次要删很多人，一直报 45026 | 触发删除保护 | 确认名单无误后，先用第 21 章批量删除一部分，再全量覆盖 |

## 🎯 动手练习

### 练习 1：确认时输入人数，并保存删除名单

把第 2 步的「输入 y 确认」改成「输入将被删除的人数确认」，人数对不上就取消；确认前把将被删除的账号保存到 `to_delete.txt`。

**验收标准**：

- 输入 `1` 时照常提交，最后输出 `实际删除 1 人：sunqi`；
- 输入 `y` 时输出 `人数不对，已取消，没有提交。`；
- `to_delete.txt` 每行一个账号。

### 练习 2：全量覆盖，但一个人都不删

名单外的人不删除，改成禁用：把他们也写进文件，「禁用」列写 1；名单里的人「禁用」列写 0。完成后用自建应用的 Secret 读孙七的详情。

**验收标准**：

- 输出 `实际删除 0 人`，企业共 6 人；
- 孙七的 status 是 2（已禁用），姓名还是「孙七」。

卡住了看文末参考答案。

## 📌 一句话总结

全量覆盖会删除文件外的人；提交前用 user/list_id 对比、列出将删除名单并确认。

## 下一章

成员能全量覆盖了，部门也可以：第 45 章讲 [全量覆盖部门](ch45-replace-departments.md)，以及部门下还有人时为什么删不掉。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：只改第 ⑤ 段。输入 y 太容易「顺手」按下去，输入人数要求操作的人看过名单。名单写进文件，删除以后也能查到删了谁（企业微信的结果里没有）。

```csharp
// Ch44Demo\Program.cs（练习 1 参考答案：确认时要输入将被删除的人数，并把名单保存到文件）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 全量覆盖是写通讯录，只能用通讯录同步的 Secret（API 编辑通讯录权限）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 以它为准的名单。全量覆盖时，留下来的人也要把数据写对：文件里写了的字段完全以文件为准
var people = new[]
{
    (Name: "张三", UserId: "zhangsan", Mobile: "13800000001", Depts: new[] { 1, 2 }, Position: "销售经理"),
    (Name: "李四", UserId: "lisi", Mobile: "13800000002", Depts: new[] { 2 }, Position: "销售员"),
    (Name: "王五", UserId: "wangwu", Mobile: "13800000003", Depts: new[] { 3 }, Position: "区域经理"),
    (Name: "赵六", UserId: "zhaoliu", Mobile: "13800000004", Depts: new[] { 3, 4 }, Position: "销售员"),
    (Name: "周八", UserId: "zhouba", Mobile: "13900000006", Depts: new[] { 2 }, Position: "销售员"),
};

// ③ 预览：和企业里现有的人对比（第 1 步）
var listResp = await http.PostAsJsonAsync($"user/list_id?access_token={token}", new { limit = 10000 });
var list = await listResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
var before = list["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
var inFile = people.Select(p => p.UserId).ToHashSet(StringComparer.OrdinalIgnoreCase);
var inCorp = before.ToHashSet(StringComparer.OrdinalIgnoreCase);
var toAdd = people.Where(p => !inCorp.Contains(p.UserId)).Select(p => p.UserId).ToList();
var toDelete = before.Where(id => !inFile.Contains(id)).ToList();
Console.WriteLine($"企业现有 {before.Count} 人，文件里 {people.Length} 人");
Console.WriteLine($"将新增 {toAdd.Count} 人：{string.Join(", ", toAdd)}");
Console.WriteLine($"将删除 {toDelete.Count} 人：{string.Join(", ", toDelete)}");

// ④ 删除保护：本地先算，会被中止的就不提交
int n = toDelete.Count;
if ((n >= 50 && n > before.Count * 0.2) || (n < 50 && n > before.Count * 0.8))
{
    Console.WriteLine($"要删除 {n} 人，超过企业微信的删除保护限制，请先检查名单是否完整。没有提交。");
    return;
}

// ⑤ 有人会被删除时，保存名单，并要求输入人数确认
if (n > 0)
{
    // 名单先存下来，删除以后还能知道删了谁
    File.WriteAllLines("to_delete.txt", toDelete);
    Console.WriteLine($"名单已保存到 {Path.GetFullPath("to_delete.txt")}");
    // 只按回车或者顺手输入 y 都不算数，必须输入人数。人数对不上说明没看清名单
    Console.Write($"删除不能恢复。请输入将被删除的人数确认：");
    if (Console.ReadLine()?.Trim() != n.ToString()) { Console.WriteLine("人数不对，已取消，没有提交。"); return; }
}

// ⑥ 生成 CSV 并上传（第 43 章）
var sb = new StringBuilder();
sb.AppendLine("姓名,账号,手机号,所在部门,职位");
foreach (var p in people)
    sb.AppendLine($"{p.Name},{p.UserId},{p.Mobile},{string.Join(";", p.Depts)},{p.Position}");
File.WriteAllText("members.csv", sb.ToString(), new UTF8Encoding(true));
byte[] bytes = File.ReadAllBytes("members.csv");

var file = new ByteArrayContent(bytes);
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
file.Headers.ContentDisposition = new ContentDispositionHeaderValue("form-data") { Name = "\"media\"", FileName = "\"members.csv\"" };
file.Headers.ContentDisposition.Parameters.Add(new NameValueHeaderValue("filelength", bytes.Length.ToString()));
string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.Add(file);
var upResp = await http.PostAsync($"media/upload?access_token={token}&type=file", form);
var up = await upResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)up!["errcode"]! != 0) { Console.WriteLine(up.ToJsonString()); return; }

// ⑦ 提交全量覆盖。请求体和 batch/syncuser 一样，只是地址不同
var resp = await http.PostAsJsonAsync($"batch/replaceuser?access_token={token}", new { media_id = (string)up["media_id"]!, to_invite = false });
var job = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)job!["errcode"]! != 0) { Console.WriteLine(job.ToJsonString()); return; }
string jobId = (string)job["jobid"]!;
Console.WriteLine($"已提交，jobid：{jobId}");

// ⑧ 轮询到完成（第 43 章）
JsonNode result;
for (int i = 1; ; i++)
{
    result = (await http.GetFromJsonAsync<JsonNode>($"batch/getresult?access_token={token}&jobid={jobId}"))!;
    if ((int)result["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
    if ((int)result["status"]! == 3) break;
    if (i == 30) { Console.WriteLine($"1 分钟还没完成，稍后用 jobid {jobId} 再查"); return; }
    await Task.Delay(2000);
}
foreach (var row in result["result"]!.AsArray())
{
    int code = (int)row!["errcode"]!;
    Console.WriteLine(code == 0 ? $"{row["userid"]}\t成功" : $"{row["userid"]}\t失败：{code} {row["errmsg"]}");
}

// ⑨ result 里没有「删了谁」，用前后两次 user/list_id 对比得出
var afterResp = await http.PostAsJsonAsync($"user/list_id?access_token={token}", new { limit = 10000 });
var afterList = await afterResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)afterList!["errcode"]! != 0) { Console.WriteLine(afterList.ToJsonString()); return; }
var after = afterList["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
var added = after.Except(before, StringComparer.OrdinalIgnoreCase).ToList();
var deleted = before.Except(after, StringComparer.OrdinalIgnoreCase).ToList();
Console.WriteLine($"完成。实际新增 {added.Count} 人：{string.Join(", ", added)}；实际删除 {deleted.Count} 人：{string.Join(", ", deleted)}");
Console.WriteLine($"现在企业共 {after.Count} 人：{string.Join(", ", after)}");
```

模拟接口实测输出（输入 `1`）：

```
企业现有 5 人，文件里 5 人
将新增 1 人：zhouba
将删除 1 人：sunqi
名单已保存到 /tmp/wecomrun.eM4G/to_delete.txt
删除不能恢复。请输入将被删除的人数确认：1
已提交，jobid：MOCK_JOB_0001_S0MrnndvRG5fadSlLwiBqiDD
zhangsan	成功
lisi	成功
wangwu	成功
zhaoliu	成功
zhouba	成功
完成。实际新增 1 人：zhouba；实际删除 1 人：sunqi
现在企业共 5 人：zhangsan, lisi, wangwu, zhaoliu, zhouba
```

输入 `y` 时（模拟接口实测）：

```
删除不能恢复。请输入将被删除的人数确认：y
人数不对，已取消，没有提交。
```

两段输出里确认行末尾的 `1`、`y` 是补上的键盘输入，实测用管道输入时屏幕上不显示。

### 练习 2 参考答案

思路：全量覆盖只删「文件里没有的人」。把名单外的人也写进文件，他们就不会被删；再用模板里的「禁用」列把他们禁用。通讯录同步的 Secret 只能读到这些人的账号，所以他们那一行只写账号和禁用，其他格子留空。

```csharp
// Ch44Demo\Program.cs（练习 2 参考答案：全量覆盖时一个人都不删，名单外的人写进文件并禁用）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 全量覆盖是写通讯录，只能用通讯录同步的 Secret（API 编辑通讯录权限）
string appSecret = "自建应用的Secret";    // 最后读孙七的详情用它（第 14 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 以它为准的名单。全量覆盖时，留下来的人也要把数据写对：文件里写了的字段完全以文件为准
var people = new[]
{
    (Name: "张三", UserId: "zhangsan", Mobile: "13800000001", Depts: new[] { 1, 2 }, Position: "销售经理"),
    (Name: "李四", UserId: "lisi", Mobile: "13800000002", Depts: new[] { 2 }, Position: "销售员"),
    (Name: "王五", UserId: "wangwu", Mobile: "13800000003", Depts: new[] { 3 }, Position: "区域经理"),
    (Name: "赵六", UserId: "zhaoliu", Mobile: "13800000004", Depts: new[] { 3, 4 }, Position: "销售员"),
    (Name: "周八", UserId: "zhouba", Mobile: "13900000006", Depts: new[] { 2 }, Position: "销售员"),
};

// ③ 预览：和企业里现有的人对比（第 1 步）
var listResp = await http.PostAsJsonAsync($"user/list_id?access_token={token}", new { limit = 10000 });
var list = await listResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
var before = list["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
var inFile = people.Select(p => p.UserId).ToHashSet(StringComparer.OrdinalIgnoreCase);
var inCorp = before.ToHashSet(StringComparer.OrdinalIgnoreCase);
var toAdd = people.Where(p => !inCorp.Contains(p.UserId)).Select(p => p.UserId).ToList();
var toDelete = before.Where(id => !inFile.Contains(id)).ToList();
Console.WriteLine($"企业现有 {before.Count} 人，文件里 {people.Length} 人");
Console.WriteLine($"将新增 {toAdd.Count} 人：{string.Join(", ", toAdd)}");

// ④ 名单外的人也写进文件，「禁用」列写 1：文件里有他们，企业微信就不会删除
//    这些人只知道账号（通讯录同步读不到姓名），其他格子留空
Console.WriteLine($"以下 {toDelete.Count} 人不在名单里，将被禁用（不删除）：{string.Join(", ", toDelete)}");
var sb = new StringBuilder();
sb.AppendLine("姓名,账号,手机号,所在部门,职位,禁用");
foreach (var p in people)
    sb.AppendLine($"{p.Name},{p.UserId},{p.Mobile},{string.Join(";", p.Depts)},{p.Position},0");
foreach (var id in toDelete)
    sb.AppendLine($",{id},,,,1");
File.WriteAllText("members.csv", sb.ToString(), new UTF8Encoding(true));
byte[] bytes = File.ReadAllBytes("members.csv");

var file = new ByteArrayContent(bytes);
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
file.Headers.ContentDisposition = new ContentDispositionHeaderValue("form-data") { Name = "\"media\"", FileName = "\"members.csv\"" };
file.Headers.ContentDisposition.Parameters.Add(new NameValueHeaderValue("filelength", bytes.Length.ToString()));
string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.Add(file);
var upResp = await http.PostAsync($"media/upload?access_token={token}&type=file", form);
var up = await upResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)up!["errcode"]! != 0) { Console.WriteLine(up.ToJsonString()); return; }

// ⑦ 提交全量覆盖。请求体和 batch/syncuser 一样，只是地址不同
var resp = await http.PostAsJsonAsync($"batch/replaceuser?access_token={token}", new { media_id = (string)up["media_id"]!, to_invite = false });
var job = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)job!["errcode"]! != 0) { Console.WriteLine(job.ToJsonString()); return; }
string jobId = (string)job["jobid"]!;
Console.WriteLine($"已提交，jobid：{jobId}");

// ⑧ 轮询到完成（第 43 章）
JsonNode result;
for (int i = 1; ; i++)
{
    result = (await http.GetFromJsonAsync<JsonNode>($"batch/getresult?access_token={token}&jobid={jobId}"))!;
    if ((int)result["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
    if ((int)result["status"]! == 3) break;
    if (i == 30) { Console.WriteLine($"1 分钟还没完成，稍后用 jobid {jobId} 再查"); return; }
    await Task.Delay(2000);
}
foreach (var row in result["result"]!.AsArray())
{
    int code = (int)row!["errcode"]!;
    Console.WriteLine(code == 0 ? $"{row["userid"]}\t成功" : $"{row["userid"]}\t失败：{code} {row["errmsg"]}");
}

// ⑨ result 里没有「删了谁」，用前后两次 user/list_id 对比得出
var afterResp = await http.PostAsJsonAsync($"user/list_id?access_token={token}", new { limit = 10000 });
var afterList = await afterResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)afterList!["errcode"]! != 0) { Console.WriteLine(afterList.ToJsonString()); return; }
var after = afterList["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
var added = after.Except(before, StringComparer.OrdinalIgnoreCase).ToList();
var deleted = before.Except(after, StringComparer.OrdinalIgnoreCase).ToList();
Console.WriteLine($"完成。实际新增 {added.Count} 人：{string.Join(", ", added)}；实际删除 {deleted.Count} 人：{string.Join(", ", deleted)}");
Console.WriteLine($"现在企业共 {after.Count} 人：{string.Join(", ", after)}");

// ⑩ 用自建应用的 token 看被禁用的人
var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
foreach (var id in toDelete)
{
    var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={(string)appJson["access_token"]!}&userid={id}");
    Console.WriteLine($"{id}：姓名 {u!["name"]}，status {u["status"]}");
}
```

模拟接口实测输出：

```
企业现有 5 人，文件里 5 人
将新增 1 人：zhouba
以下 1 人不在名单里，将被禁用（不删除）：sunqi
已提交，jobid：MOCK_JOB_0001_S0MrnndvRG5fadSlLwiBqiDD
zhangsan	成功
lisi	成功
wangwu	成功
zhaoliu	成功
zhouba	成功
sunqi	成功
完成。实际新增 1 人：zhouba；实际删除 0 人：
现在企业共 6 人：zhangsan, lisi, wangwu, zhaoliu, sunqi, zhouba
sunqi：姓名 孙七，status 2
```

⚠️ 这个做法有一个没核实的前提：孙七那一行的姓名、手机号、部门格子是空的。模拟接口把空格子当作「不更新」，所以姓名还在。全量覆盖「完全以文件为准」，真实服务器会不会把空格子当作清空（或者因为姓名为空让这一行失败），文档没写，未实机验证。在真实企业里要达到同样的效果，更稳妥的是第 41 章的逐个禁用，或者先用第 43 章的增量导入只传 `账号,禁用` 两列。
