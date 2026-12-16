# 第 43 章 异步增量导入成员

## 这一章解决什么问题

第 40 章用 Excel 新增或更新成员，是一个人调一次接口：500 个人就是 500 次请求，要自己处理频率限制，每次都要等返回。企业微信还提供了另一种做法：把整份名单做成一个 CSV 文件交给它，它在后台慢慢处理，你过一会儿再去问结果。这一章完整走一遍：**生成 CSV → 上传（第 42 章）→ `batch/syncuser` 提交任务 → `batch/getresult` 轮询直到完成，看每一行的结果**。

## 开始之前

- 前面几章你已经会了：
  - 第 13 章：用 `user/list_id` 取全部账号（本章用它核对导入结果）；
  - 第 17 章：新增成员的规则（必填字段、手机号重复 60104、`to_invite`）；
  - 第 27 章练习 1：写带 BOM 的 UTF-8 CSV；
  - 第 40 章：用 Excel 逐个新增或更新成员；
  - 第 42 章：用 `MultipartFormDataContent` 上传文件，取得 media_id。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：90 分钟（合并章，分 3 步）。

本章的新概念有三个：**异步任务**（先交给你、过一会儿再来问）、**增量**（文件里有的新增或更新，没有的不动）、**轮询**（每隔几秒问一次，直到完成）。

> ⚠️ 本章的程序会真的往你的企业里加人、改人。第一次运行请换成测试账号和不存在的测试手机号。

---

## 43.1 这个接口是做什么的

**白话定义**：`batch/syncuser`（增量更新成员）接收一个已上传的 CSV 文件的 media_id，按文件内容新增或更新成员。它马上返回一个任务编号 `jobid`，真正的导入在企业微信后台进行；你用 `batch/getresult`（获取异步任务结果）拿 jobid 查询进度和每一行的结果。

**用在什么场景**：

| 场景 | 说明 |
|---|---|
| 人事系统每天晚上把当天入职、调岗的人同步到企业微信 | 导出一个 CSV，一次提交 |
| 上线时一次导入全公司几百上千人 | 一个文件代替几百上千次 `user/create` |
| 名单本来就是表格 | 照官方模板的列名生成 CSV，不用逐个拼请求体 |

**什么时候不该用它，什么时候用第 40 章的逐个调用**：

| 情况 | 用哪个 | 原因 |
|---|---|---|
| 一次只改几个人 | 第 17、18 章逐个调 | 立刻知道结果，不用上传、轮询 |
| 要按「部门名称路径」找部门、不存在就建（第 40 章） | 第 40 章 | 导入文件里部门只能写 ID；写了不存在的 ID 会在「其他（待设置部门）」下新建一个部门，不是按名称建 |
| 每个人处理完要接着做别的事（比如加标签） | 第 40 章 | 逐个调用时每一步都在你的程序里 |
| 几百人以上，或者经常遇到频率限制（第 12 章） | 本章 | 只发几个请求，处理在企业微信后台 |
| 要让企业微信和文件「完全一致」，文件里没有的人删掉 | 第 44 章 | 本章只增不删 |

2000 人以内的企业，两种做法都能用。逐个调用更直观、更容易排查；异步导入请求少、代码里没有循环调用接口。

## 43.2 原理一：异步任务

前面各章的接口都是**同步**（synchronous，一问一答）：`user/create` 返回的时候，人已经建好了。

`batch/syncuser` 是**异步**（asynchronous，先交给你、过一会儿再来问）：它返回的时候只是「收到了」，给你一个 jobid，一个人都还没导入。像去银行办批量业务，柜员收下材料给你一张回执，你过一会儿拿回执来问「办好了没有」。

![异步任务：先交给企业微信，过一会儿再来问结果](images/ch43-01-异步任务.png)

`batch/getresult` 返回的 `status`：

| status | 含义 | result 字段 |
|---|---|---|
| 1 | 任务开始 | 还没有意义 |
| 2 | 任务进行中 | 还没有意义 |
| 3 | 任务已完成，`percentage` 是 100 | 每一行的处理结果 |

文档写明「result 当任务完成后此字段有效」，所以**只有 status 是 3 才去读 result**。

不停地问「好了没有」叫**轮询**（polling）。本章的程序每 2 秒问一次，最多问 30 次（约 1 分钟）。这两个数是本教程定的：文档没有规定查询间隔，2000 人的文件要多久完成也没写，⚠️ 未实机验证。1 分钟还没完成时程序退出并打印 jobid，你稍后再查同一个 jobid 就行。

另一种办法是不轮询，在提交时填 `callback`，任务完成后企业微信主动通知你的服务器（[异步任务完成通知](https://developer.work.weixin.qq.com/document/path/90973)）。这需要一个公网能访问的接收地址，还要处理消息加解密，本教程不讲。

## 43.3 原理二：「增量」是什么意思

官方文档规定的三种情况（[增量更新成员](https://developer.work.weixin.qq.com/document/path/90980)，内容已转述）：

| 这个账号 | 结果 |
|---|---|
| 文件里有，通讯录里没有 | **新增** |
| 文件里有，通讯录里也有 | **更新**文件里写了的字段；文件里没写的字段不更新 |
| 通讯录里有，文件里没有 | **不变** |

![增量导入：文件里有的新增或更新，文件里没有的不动](images/ch43-02-增量的含义.png)

成员按**账号（userid）**对上号，和第 40 章「账号存在就修改，不存在就新增」是同一个规则，只是由企业微信替你做。

和 SQL 对照，增量导入相当于 `MERGE … WHEN MATCHED THEN UPDATE … WHEN NOT MATCHED THEN INSERT`，**没有** `WHEN NOT MATCHED BY SOURCE THEN DELETE`。加上那一句，就是第 44 章的全量覆盖。

## 43.4 CSV 文件的格式

### 官方模板

文档要求先下载官方 CSV 模板，照模板的格式填写。模板地址在文档页面上：`https://work.weixin.qq.com/wework_admin/downloadfile/batch_user_sample.csv`（增量更新和全量覆盖用同一个模板）。下载下来（2026 年 12 月实测）是一个 469 字节、**带 BOM 的 UTF-8** 文件，表头 15 列：

```
姓名,账号,手机号,邮箱,企业邮箱,所在部门,职位,性别,是否部门内领导,排序,别名,地址,座机,禁用,禁用项说明：(0-启用;1-禁用)
```

模板里的示例行（摘录一行）：

```
李四,lisi,18913112121,lisi@gzmailteam.com,lisi@qyycs2.wecom.work,6;7,工程师,女,0;1,1000;10,si li,,,0,
```

![成员 CSV：官方模板的列，和本章用到的列](images/ch43-03-成员CSV模板.png)

| 列 | 怎么写 | 依据 |
|---|---|---|
| 账号 | 成员 userid，按它对上号 | 文档：以 userid 为主键 |
| 姓名 | 新成员必须有 | ⚠️ 文档没有列出必填列；按创建成员（第 17 章）的规则，新成员要有账号、姓名，手机号和邮箱至少一个 |
| 手机号、邮箱 | 新成员至少写一个 | 同上 |
| 所在部门 | **部门 ID**，不是名称；多个部门用**分号**分隔；根部门是 1 | 文档注意事项 |
| 是否部门内领导、排序 | 也用分号分隔，和「所在部门」按位置对应（第 14 章 14.4 的三个数组） | 模板示例 `6;7`、`0;1`、`1000;10` |
| 性别 | 「男」「女」 | 模板示例 |
| 禁用 | 0 启用，1 禁用 | 模板最后一列的说明 |
| 禁用项说明：… | 只是说明文字，不用写 | 模板里这一列的数据都是空的 |

部门 ID 不存在时，企业微信会在「其他（待设置部门）」下新建这个部门（和第 17 章 `user/create` 的行为一样）。部门 ID 要从第 25 章的 `department/simplelist` 取。

### 本章的写法

| 规则 | 本章怎么做 |
|---|---|
| 表头的列名 | 照模板逐字写，「所在部门」不能写成「部门」 |
| 只写需要的列 | 本章只写 `姓名,账号,手机号,所在部门,职位` 5 列。文档说「文件中没指定的字段，不更新」，所以没写的列（邮箱、性别……）不会被改。⚠️ 删掉模板里的列后真实服务器是否接受，未实机验证；不放心就照模板写全 15 列 |
| 编码 | 带 BOM 的 UTF-8（`new UTF8Encoding(true)`）。概述文档要求数据文件「必须保持为 utf-8 格式」（[异步批量接口概述](https://developer.work.weixin.qq.com/document/path/90979)，内容已转述） |
| 换行 | `AppendLine` 在 Windows 上是 `\r\n`，在 Linux 上是 `\n`。官方成员模板用 `\r\n`，部门模板用 `\n`，两种都在官方文件里出现过 |
| 格子里有逗号 | 用双引号包起来（第 27 章练习 1）。本章的数据里没有逗号。⚠️ 真实服务器对带引号的格子的处理，未核实 |
| 格子是空的 | ⚠️ 文档没写空格子是「清空」还是「不改」，未核实（模拟接口按不改处理）。不想改的字段，整列不写最稳妥 |

## 43.5 接口的原始格式

### 提交任务：batch/syncuser

```
POST https://qyapi.weixin.qq.com/cgi-bin/batch/syncuser?access_token=ACCESS_TOKEN
```

```json
{
  "media_id": "MOCK_MEDIA_0001_3a8asd892asd8asd",
  "to_invite": false
}
```

| 参数 | 必填 | 说明 |
|---|---|---|
| media_id | 是 | 第 42 章上传 CSV 得到的 media_id |
| to_invite | 否 | 要不要邀请**新建的**成员使用企业微信，默认 true。邀请通过微信服务通知、短信或邮件发送，每天一次，最多 3 个工作日（和第 17 章一样）。本章写 false |
| callback | 否 | 任务完成后的回调：`url`、`token`、`encodingaeskey`。本教程不用 |

**权限**：文档写「须拥有通讯录的写权限」，也就是**通讯录同步的 Secret，并且是「API 编辑通讯录」权限**（第 3 章）。2022 年 8 月的通讯录同步接口调整只停用了查询接口，写入接口不受影响（[通讯录同步接口调整](https://developer.work.weixin.qq.com/document/path/96079)，内容已转述），异步导入属于写入。`batch/getresult` 也不在停用名单里，用同一个 token 查询。

返回：

```json
{
  "errcode": 0,
  "errmsg": "ok",
  "jobid": "xxxxx"
}
```

`jobid` 是任务编号，最长 64 字节。

### 查询结果：batch/getresult

```
GET https://qyapi.weixin.qq.com/cgi-bin/batch/getresult?access_token=ACCESS_TOKEN&jobid=JOBID
```

| 参数 | 必填 | 说明 |
|---|---|---|
| jobid | 是 | 提交任务时返回的 jobid。只能查已经提交过的任务 |

返回（任务完成时）：

```json
{
  "errcode": 0,
  "errmsg": "ok",
  "status": 3,
  "type": "sync_user",
  "total": 4,
  "percentage": 100,
  "result": [
    { "userid": "zhouba", "errcode": 0, "errmsg": "ok" },
    { "userid": "zhengshi", "errcode": 60104, "errmsg": "mobile existed" }
  ]
}
```

| 字段 | 类型 | 说明 |
|---|---|---|
| status | 数字 | 1 任务开始，2 进行中，3 已完成 |
| type | 字符串 | `sync_user` 增量更新成员、`replace_user` 全量覆盖成员（第 44 章）、`replace_party` 全量覆盖部门（第 45 章） |
| total | 数字 | 任务的总条数 |
| percentage | 数字 | 目前完成的百分比，完成时是 100 |
| result | 数组 | 每一行的结果，**任务完成后才有效** |
| result[].userid | 字符串 | 这一行的账号 |
| result[].errcode | 数字 | 这一行的结果，0 是成功。错误码和逐个调接口时一样，比如 60104 手机号已存在 |
| result[].errmsg | 字符串 | 这一行的错误说明 |

格式依据官方文档 [获取异步任务结果](https://developer.work.weixin.qq.com/document/path/90983)（内容已转述）。

**两层 errcode**：最外层的 `errcode` 说的是「这次查询」成没成功；`result` 里每一项的 `errcode` 说的是「这一行导入」成没成功。外层是 0、里面有几行失败，是很正常的结果。和 SQL Server 的 `BULK INSERT` 设了 `MAXERRORS` 一样，个别坏行不影响其他行。

全局错误码里还有两条和查询有关：40088「jobid 不存在」；40089「批量任务的结果已清理」，系统只保存**最近 5 次**批量任务的结果（[全局错误码](https://developer.work.weixin.qq.com/document/path/90313)，内容已转述）。所以拿到结果要马上处理或保存下来，不要指望过几天再查。

## 43.6 第 1 步：生成 CSV

### 建项目

```
PS D:\wecom-study> dotnet new console -n Ch43Demo
```

⚠️ VS 2026 界面操作未实机验证，步骤见第 13 章。

### 代码

名单里有 4 个人，故意安排了 4 种情况：两个新人（其中吴九在两个部门）、一个已有的人改职务、一个手机号和张三重复。`Program.cs` 整个替换成：

```csharp
// Ch43Demo\Program.cs（第 1 步：按官方模板的列名生成成员 CSV）
using System.Text;

// ① 要导入的人。实际工作中这份名单来自人事系统或 Excel（第 39 章）
var people = new[]
{
    (Name: "周八", UserId: "zhouba", Mobile: "13900000006", Depts: new[] { 2 }, Position: "销售员"),     // 新人
    (Name: "吴九", UserId: "wujiu", Mobile: "13900000007", Depts: new[] { 3, 4 }, Position: "销售员"),  // 新人，两个部门
    (Name: "李四", UserId: "lisi", Mobile: "13800000002", Depts: new[] { 2 }, Position: "销售主管"),    // 已有，职务变了
    (Name: "郑十", UserId: "zhengshi", Mobile: "13800000001", Depts: new[] { 2 }, Position: "销售员"), // 手机号和张三重复
};

// ② 表头用官方模板里的列名，一个字都不能差；只写要导入的列，没写的列企业微信不更新
var sb = new StringBuilder();
sb.AppendLine("姓名,账号,手机号,所在部门,职位");
foreach (var p in people)
{
    // 所在部门写部门 ID，多个部门用分号分隔（逗号已经用来分列了）
    sb.AppendLine($"{p.Name},{p.UserId},{p.Mobile},{string.Join(";", p.Depts)},{p.Position}");
}

// ③ 带 BOM 的 UTF-8，和官方模板文件一样
File.WriteAllText("members.csv", sb.ToString(), new UTF8Encoding(true));

byte[] bytes = File.ReadAllBytes("members.csv");
Console.WriteLine($"已生成 {Path.GetFullPath("members.csv")}，{people.Length} 人，{bytes.Length} 字节");
Console.WriteLine($"文件开头 6 个字节：{BitConverter.ToString(bytes, 0, 6)}");
Console.WriteLine(File.ReadAllText("members.csv"));
```

### 运行结果（实测）

```
已生成 /tmp/wecomrun.Fcku/members.csv，4 人，203 字节
文件开头 6 个字节：EF-BB-BF-E5-A7-93
姓名,账号,手机号,所在部门,职位
周八,zhouba,13900000006,2,销售员
吴九,wujiu,13900000007,3;4,销售员
李四,lisi,13800000002,2,销售主管
郑十,zhengshi,13800000001,2,销售员
```

这一步不调接口。沙箱是 Linux，所以路径是 `/tmp/…`；在 Windows 上用 `dotnet run` 时文件在项目文件夹里。`EF-BB-BF` 是 BOM，`E5-A7-93` 是「姓」字。

### 拆解

| 代码 | 作用 |
|---|---|
| `var people = new[] { (Name: …, …) }` | 元组数组，一个元素一个人。实际工作中换成从 Excel（第 39 章）或数据库读出来的数据 |
| `sb.AppendLine("姓名,账号,手机号,所在部门,职位")` | 表头，列名照官方模板写 |
| `string.Join(";", p.Depts)` | 部门 ID 数组 `{ 3, 4 }` 变成 `3;4`。不能用逗号，逗号是 CSV 的分列符 |
| `File.WriteAllText(…, new UTF8Encoding(true))` | 带 BOM 的 UTF-8，和官方模板一样。不写编码参数时 .NET 写的是不带 BOM 的 UTF-8（第 27 章） |

## 43.7 第 2 步：上传、提交，马上查一次

把第 1 步的 CSV 上传，提交 `batch/syncuser`，然后**马上**查一次结果，再看看企业里有几个人。`Program.cs` 整个替换成：

```csharp
// Ch43Demo\Program.cs（第 2 步：上传 CSV，提交增量导入任务，马上查一次）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 导入是写通讯录，只能用通讯录同步的 Secret（API 编辑通讯录权限）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 生成 CSV（同第 1 步）
var people = new[]
{
    (Name: "周八", UserId: "zhouba", Mobile: "13900000006", Depts: new[] { 2 }, Position: "销售员"),
    (Name: "吴九", UserId: "wujiu", Mobile: "13900000007", Depts: new[] { 3, 4 }, Position: "销售员"),
    (Name: "李四", UserId: "lisi", Mobile: "13800000002", Depts: new[] { 2 }, Position: "销售主管"),
    (Name: "郑十", UserId: "zhengshi", Mobile: "13800000001", Depts: new[] { 2 }, Position: "销售员"),
};
var sb = new StringBuilder();
sb.AppendLine("姓名,账号,手机号,所在部门,职位");
foreach (var p in people)
    sb.AppendLine($"{p.Name},{p.UserId},{p.Mobile},{string.Join(";", p.Depts)},{p.Position}");
File.WriteAllText("members.csv", sb.ToString(), new UTF8Encoding(true));
byte[] bytes = File.ReadAllBytes("members.csv");

// ③ 上传（第 42 章第 2 步的写法）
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
string mediaId = (string)up["media_id"]!;
Console.WriteLine($"已上传，media_id：{mediaId}");

// ④ 提交增量导入任务。to_invite = false：新成员先不发邀请（第 17 章）
var resp = await http.PostAsJsonAsync($"batch/syncuser?access_token={token}", new { media_id = mediaId, to_invite = false });
var job = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(job!.ToJsonString());
if ((int)job["errcode"]! != 0) return;
string jobId = (string)job["jobid"]!;

// ⑤ 马上查一次任务结果
var r = await http.GetFromJsonAsync<JsonNode>($"batch/getresult?access_token={token}&jobid={jobId}");
Console.WriteLine(r!.ToJsonString());

// ⑥ 再看看企业里现在有几个人
var listResp = await http.PostAsJsonAsync($"user/list_id?access_token={token}", new { limit = 10000 });
var list = await listResp.Content.ReadFromJsonAsync<JsonNode>();
var ids = list!["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct().ToList();
Console.WriteLine($"现在企业共 {ids.Count} 人：{string.Join(", ", ids)}");
```

### 运行结果（模拟接口实测）

```
已上传，media_id：MOCK_MEDIA_0001_3a8asd892asd8asd
{"errcode":0,"errmsg":"ok","jobid":"MOCK_JOB_0001_S0MrnndvRG5fadSlLwiBqiDD"}
{"errcode":0,"errmsg":"ok","status":1,"type":"sync_user","total":4,"percentage":0,"result":[]}
现在企业共 5 人：zhangsan, lisi, wangwu, zhaoliu, sunqi
```

提交成功了，但查询结果是 `status: 1`（任务开始），企业里还是原来的 5 个人。**提交成功不等于导入完成**，这是异步任务和前面各章最大的不同。

⚠️ 模拟接口的规则是「第 1 次查询返回 1、第 2 次返回 2、第 3 次起返回 3，完成时才真正导入」。真实企业里一个 4 行的文件可能很快就完成，第一次查询就是 3，未实机验证。程序不能假设第一次就完成，也不能假设第一次一定没完成，要看 status。

### 拆解

| 代码 | 作用 |
|---|---|
| `new { media_id = mediaId, to_invite = false }` | 请求体是普通 JSON。文件已经在第 ③ 段上传过了，这里只传 media_id |
| `(string)job["jobid"]!` | 任务编号，查询结果要用它 |
| `GetFromJsonAsync($"batch/getresult?…&jobid={jobId}")` | 查询是 GET，jobid 在网址上 |
| `"result":[]` | 任务没完成时 result 为空（模拟接口返回空数组；真实服务器未完成时返回什么，⚠️ 未实机验证）|

## 43.8 第 3 步：轮询到完成，看每一行的结果

```mermaid
graph TB
    A["生成 CSV<br/>上传得到 media_id"] --> B["POST batch/syncuser<br/>得到 jobid"]
    B --> C["GET batch/getresult"]
    C --> D{"status 是 3？"}
    D -- "不是，1 或 2" --> E["等 2 秒"]
    E --> F{"已经问了 30 次？"}
    F -- 没有 --> C
    F -- 是 --> G["打印 jobid<br/>稍后再查"]
    D -- 是 --> H["逐行看 result<br/>errcode 是 0 才成功"]
    H --> I["user/list_id 核对"]
```

`Program.cs` 整个替换成：

```csharp
// Ch43Demo\Program.cs（第 3 步：完整流程。生成 CSV → 上传 → 提交 → 轮询到完成 → 每行结果 → 核对）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 导入是写通讯录，只能用通讯录同步的 Secret（API 编辑通讯录权限）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 生成 CSV：表头用官方模板的列名，所在部门写 ID、多个用分号分隔，带 BOM 的 UTF-8
var people = new[]
{
    (Name: "周八", UserId: "zhouba", Mobile: "13900000006", Depts: new[] { 2 }, Position: "销售员"),
    (Name: "吴九", UserId: "wujiu", Mobile: "13900000007", Depts: new[] { 3, 4 }, Position: "销售员"),
    (Name: "李四", UserId: "lisi", Mobile: "13800000002", Depts: new[] { 2 }, Position: "销售主管"),
    (Name: "郑十", UserId: "zhengshi", Mobile: "13800000001", Depts: new[] { 2 }, Position: "销售员"),
};
var sb = new StringBuilder();
sb.AppendLine("姓名,账号,手机号,所在部门,职位");
foreach (var p in people)
    sb.AppendLine($"{p.Name},{p.UserId},{p.Mobile},{string.Join(";", p.Depts)},{p.Position}");
File.WriteAllText("members.csv", sb.ToString(), new UTF8Encoding(true));
byte[] bytes = File.ReadAllBytes("members.csv");

// ③ 上传，取得 media_id（第 42 章）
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
string mediaId = (string)up["media_id"]!;

// ④ 提交增量导入任务，拿到 jobid
var resp = await http.PostAsJsonAsync($"batch/syncuser?access_token={token}", new { media_id = mediaId, to_invite = false });
var job = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)job!["errcode"]! != 0) { Console.WriteLine(job.ToJsonString()); return; }
string jobId = (string)job["jobid"]!;
Console.WriteLine($"已提交，jobid：{jobId}");

// ⑤ 轮询：每 2 秒问一次，status 是 3 才算完成；最多问 30 次（约 1 分钟）
JsonNode result;
for (int i = 1; ; i++)
{
    result = (await http.GetFromJsonAsync<JsonNode>($"batch/getresult?access_token={token}&jobid={jobId}"))!;
    if ((int)result["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
    int status = (int)result["status"]!;
    Console.WriteLine($"第 {i} 次查询：status={status}，进度 {result["percentage"]}%");
    if (status == 3) break;
    if (i == 30) { Console.WriteLine($"1 分钟还没完成，稍后用 jobid {jobId} 再查"); return; }
    await Task.Delay(2000);
}

// ⑥ 每一行的结果：errcode 是 0 才是这一行成功
var rows = result["result"]!.AsArray();
int ok = 0;
foreach (var row in rows)
{
    int code = (int)row!["errcode"]!;
    if (code == 0) ok++;
    Console.WriteLine(code == 0 ? $"{row["userid"]}\t成功" : $"{row["userid"]}\t失败：{code} {row["errmsg"]}");
}
Console.WriteLine($"任务类型 {result["type"]}，共 {result["total"]} 行，成功 {ok} 行，失败 {rows.Count - ok} 行");

// ⑦ 用 user/list_id 核对：文件里没有的人（张三、王五、赵六、孙七）不受影响
var listResp = await http.PostAsJsonAsync($"user/list_id?access_token={token}", new { limit = 10000 });
var list = await listResp.Content.ReadFromJsonAsync<JsonNode>();
var ids = list!["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct().ToList();
Console.WriteLine($"现在企业共 {ids.Count} 人：{string.Join(", ", ids)}");
```

### 运行结果（模拟接口实测）

```
已提交，jobid：MOCK_JOB_0001_S0MrnndvRG5fadSlLwiBqiDD
第 1 次查询：status=1，进度 0%
第 2 次查询：status=2，进度 50%
第 3 次查询：status=3，进度 100%
zhouba	成功
wujiu	成功
lisi	成功
zhengshi	失败：60104 mobile existed
任务类型 sync_user，共 4 行，成功 3 行，失败 1 行
现在企业共 7 人：zhangsan, lisi, wangwu, zhaoliu, sunqi, zhouba, wujiu
```

逐项对照 43.3 的规则：

| 账号 | 情况 | 结果 |
|---|---|---|
| zhouba、wujiu | 只在文件里 | 新增，企业从 5 人变成 7 人 |
| lisi | 两边都有 | 更新职务为「销售主管」。`user/list_id` 看不到职务，要看用第 14 章的 `user/get`（练习 2 的写法） |
| zhengshi | 只在文件里，但手机号和张三重复 | 这一行失败（60104），**其他行照常导入** |
| zhangsan、wangwu、zhaoliu、sunqi | 只在企业里 | 不变 |

⚠️ 真实企业的成功输出未实机验证；每行失败时的英文 errmsg 是模拟接口写的。

### 拆解

| 代码 | 作用 |
|---|---|
| `for (int i = 1; ; i++)` | 没有结束条件的循环，靠里面的 `break`（完成）和 `return`（出错、超时）出去 |
| `if ((int)result["errcode"]! != 0)` | 外层 errcode：查询本身失败（比如 jobid 写错 40088），打印后退出 |
| `if (status == 3) break;` | 只有 3 才是完成。不要写成 `percentage == 100`，文档对 status 的说明更明确 |
| `if (i == 30)` | 最多问 30 次。不设上限的话，任务卡住时程序会一直问下去 |
| `await Task.Delay(2000)` | 每次查询之间等 2 秒，别连续不停地问（第 12 章频率限制） |
| `(int)row!["errcode"]! == 0` | 内层 errcode：这一行成功没有 |
| 最后的 `user/list_id` | 核对人数。导入完成后才看得到新人（对比第 2 步） |

## 43.9 改坏一处试试

都在第 3 步的代码上改。

### 改坏 1：所在部门写部门名称

把周八那一行的部门写成名称「销售部」：

```csharp
sb.AppendLine($"{p.Name},{p.UserId},{p.Mobile},{(p.UserId == "zhouba" ? "销售部" : string.Join(";", p.Depts))},{p.Position}");
```

运行结果（模拟接口实测，只列结果部分）：

```
zhouba	失败：60123 invalid party id
wujiu	成功
lisi	成功
zhengshi	失败：60104 mobile existed
任务类型 sync_user，共 4 行，成功 2 行，失败 2 行
现在企业共 6 人：zhangsan, lisi, wangwu, zhaoliu, sunqi, wujiu
```

文档写明部门 ID 必须是数字。第 40 章的 Excel 里写的是部门名称路径，直接搬到 CSV 里就会出这个错：要先把名称换成 ID。⚠️ 真实服务器这一行返回哪个错误码未核实，60123（无效的部门id）是模拟接口选的。

### 改坏 2：同一个账号写了两行

把郑十的账号改成 `zhouba`，文件里就有两行 `zhouba`：

```csharp
(Name: "郑十", UserId: "zhouba", Mobile: "13800000001", Depts: new[] { 2 }, Position: "销售员"),
```

运行结果（模拟接口实测）：

```
{"errcode":302003,"errmsg":"duplicate userid in import file, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=302003"}
```

302003 在全局错误码里是「批量导入任务的文件中userid有重复」。这次是**整个任务**失败，一行都不导入。⚠️ 真实服务器是在提交时就返回 302003，还是提交成功、在查询结果时才返回，文档没写，未核实（模拟接口在提交时返回）。生成文件前用 `people.GroupBy(p => p.UserId.ToLower()).Where(g => g.Count() > 1)` 先查一遍重复。

### 改坏 3：文件存成 GBK 编码

在 Excel 里「另存为 CSV」，中文 Windows 上默认存的是 GBK（ANSI）编码。用代码模拟这种情况：

```csharp
Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
File.WriteAllText("members.csv", sb.ToString(), Encoding.GetEncoding("GB2312"));
```

运行结果（模拟接口实测）：

```
{"errcode":40092,"errmsg":"invalid import file content: not utf-8, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40092"}
```

概述文档要求数据文件必须是 UTF-8。40092 在全局错误码里是「导入文件存在不合法的内容」。⚠️ 真实服务器遇到 GBK 文件是报 40092，还是把中文读成乱码照样导入，未实机验证。后一种情况更麻烦：表头的列名对不上，姓名变成乱码。所以文件一律用程序以 UTF-8 生成，不要手工在 Excel 里另存。

## 43.10 出错了怎么办

| errcode | 含义 | 出现在 | 处理办法 | 实测 |
|---|---|---|---|---|
| 41001 | 缺少 access_token | 提交、查询 | 检查网址 | ✅ 真实服务器 |
| 40014 | 不合法的 access_token | 提交、查询 | 重新调 `gettoken` | ✅ 真实服务器 |
| 41006 | 缺少 media_id 参数 | 提交 | 请求体写 `media_id` | 模拟接口；⚠️ 真实服务器未实测 |
| 40007 | 不合法的 media_id | 提交 | media_id 写错或超过 3 天；重新上传 | 模拟接口；⚠️ 真实服务器未实测 |
| 302003 | 文件中 userid 有重复 | 提交（⚠️ 未核实） | 去掉重复的行（改坏 2） | 模拟接口；⚠️ 真实服务器未实测 |
| 302008 | 已经有一个导入任务在进行中 | 提交 | 等上一个任务完成（查到 status 3）再提交 | 模拟接口；⚠️ 真实服务器未实测 |
| 40092 | 导入文件存在不合法的内容 | 提交（⚠️ 未核实） | 检查编码、表头列名（改坏 3） | 模拟接口；⚠️ 真实服务器未实测 |
| 40088 | jobid 不存在 | 查询 | 检查 jobid 来源 | 模拟接口；⚠️ 真实服务器未实测 |
| 40089 | 批量任务的结果已清理 | 查询 | 系统只保存最近 5 次任务的结果；到后台看实际导入情况 | ⚠️ 未实测 |
| 48002 | API 接口无权限调用 | 提交 | 换成通讯录同步的 Secret，确认是编辑权限 | ⚠️ 未实测 |
| 60104 / 60106 / 60129 / 60112 等 | 手机号已存在、邮箱已存在、手机和邮箱都为空、姓名不合法 | result 里的某一行 | 改好这一行再导入（练习 1） | 模拟接口（60104、60123）；⚠️ 真实服务器未实测 |

错误码的含义依据官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)（内容已转述）。真实服务器的 4 行是用 curl 带假 access_token、不带 access_token 调这两个接口实测的：

```
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797438984035892527401545], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
{"errcode":41001,"errmsg":"access_token missing, hint: [1797438985445591381379093], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=41001"}
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797438988140183639775469], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
{"errcode":41001,"errmsg":"access_token missing, hint: [1797438989617340598022873], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=41001","result":[]}
```

前两行是 `batch/syncuser`，后两行是 `batch/getresult`。注意查询接口出错时也带了一个空的 `result`：和第 13 章的 `dept_user` 一样，不先判断外层 errcode 就去读 result，会以为「0 行，全部成功」。

---

## 🧱 类比

| 企业微信 | SQL Server |
|---|---|
| 增量导入 | `MERGE Employee USING 临时表 ON UserId WHEN MATCHED THEN UPDATE WHEN NOT MATCHED THEN INSERT`，没有 DELETE 分支 |
| 上传 CSV + 提交 | `BULK INSERT` 一个文件，而不是逐行 `INSERT` |
| result 里个别行失败，其他行照样导入 | `BULK INSERT … WITH (MAXERRORS = …, ERRORFILE = …)`：坏行记下来，好行照样进 |
| 异步任务 + jobid | SQL Server 代理作业（Agent Job）：`sp_start_job` 马上返回，作业在后台跑，用 `sp_help_jobactivity` 看跑完没有 |
| 302008 同时只能有一个任务 | 同一个作业正在运行时，再 `sp_start_job` 会报错 |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 提交返回 ok，马上查人数，一个新人都没有 | 异步任务还没完成（43.7） | 轮询到 status 3 再看 |
| 外层 errcode 是 0，以为全部导入成功 | 每一行有自己的 errcode，有几行可能失败了 | 逐行检查 `result[].errcode` |
| 新人跑到了「其他（待设置部门）」下面的一个新部门里 | 所在部门写了不存在的部门 ID，企业微信自动建了部门 | 部门 ID 从第 25 章的接口取 |
| 第二次提交报 302008 | 上一个任务还没完成 | 等上一个任务完成；不要并行跑两个导入程序 |
| 上周的任务结果查不到了（40089） | 系统只保存最近 5 次批量任务的结果 | 任务完成后马上把结果保存下来（练习 1） |
| 测试导入的新成员收到了邀请短信 | `to_invite` 默认 true | 测试时写 `to_invite = false` |
| 表头写成「部门」「手机」，导入后部门、手机号都没变 | 列名和模板不一致，企业微信不认这一列。⚠️ 不认的列是忽略还是报错，未核实 | 列名照模板逐字写 |

## 🎯 动手练习

### 练习 1：把失败的行另存成文件

在第 3 步的基础上改：导入完成后，把失败的行从原名单里找出来，按同样的表头保存成 `failed.csv`，并打印每一行失败的原因。改好 `failed.csv` 里的数据后，可以直接再导入一次。

**验收标准**：

- 打印 `zhengshi	失败：60104 mobile existed`；
- `failed.csv` 是带 BOM 的 UTF-8，第一行是表头 `姓名,账号,手机号,所在部门,职位`，第二行是郑十；
- 失败原因不写进文件（模板里没有这一列）。

### 练习 2：用导入禁用一个人

文件只有两列 `账号,禁用`，一行 `sunqi,1`，用增量导入把孙七禁用。完成后用自建应用的 Secret 调第 14 章的 `user/get`，输出孙七的姓名、手机、部门和 status。

**验收标准**：

- 导入结果是 `[{"userid":"sunqi","errcode":0,"errmsg":"ok"}]`；
- status 是 2（已禁用，第 19 章）；
- 姓名、手机、部门和导入前一样，没被清空。

卡住了看文末参考答案。

## 📌 一句话总结

增量导入：上传 CSV、提交拿 jobid、轮询到 status 3，再逐行看 errcode；文件外的人不动。

## 下一章

增量导入只增不删。想让企业微信和文件完全一致，文件里没有的人删掉，用第 44 章的 [全量覆盖成员](ch44-replace-users.md)，以及怎样防止误删。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：`result` 里只有账号和错误码，没有原来那一行的其他数据。用失败账号建一个字典（账号 → 原因），再回到原名单 `people` 里按账号找出这几个人，重新拼成 CSV。

```csharp
// Ch43Demo\Program.cs（练习 1 参考答案：导入后把失败的行另存成 failed.csv，改好后可以直接重新导入）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 导入是写通讯录，只能用通讯录同步的 Secret（API 编辑通讯录权限）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 生成 CSV：表头用官方模板的列名，所在部门写 ID、多个用分号分隔，带 BOM 的 UTF-8
var people = new[]
{
    (Name: "周八", UserId: "zhouba", Mobile: "13900000006", Depts: new[] { 2 }, Position: "销售员"),
    (Name: "吴九", UserId: "wujiu", Mobile: "13900000007", Depts: new[] { 3, 4 }, Position: "销售员"),
    (Name: "李四", UserId: "lisi", Mobile: "13800000002", Depts: new[] { 2 }, Position: "销售主管"),
    (Name: "郑十", UserId: "zhengshi", Mobile: "13800000001", Depts: new[] { 2 }, Position: "销售员"),
};
var sb = new StringBuilder();
sb.AppendLine("姓名,账号,手机号,所在部门,职位");
foreach (var p in people)
    sb.AppendLine($"{p.Name},{p.UserId},{p.Mobile},{string.Join(";", p.Depts)},{p.Position}");
File.WriteAllText("members.csv", sb.ToString(), new UTF8Encoding(true));
byte[] bytes = File.ReadAllBytes("members.csv");

// ③ 上传，取得 media_id（第 42 章）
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
string mediaId = (string)up["media_id"]!;

// ④ 提交增量导入任务，拿到 jobid
var resp = await http.PostAsJsonAsync($"batch/syncuser?access_token={token}", new { media_id = mediaId, to_invite = false });
var job = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)job!["errcode"]! != 0) { Console.WriteLine(job.ToJsonString()); return; }
string jobId = (string)job["jobid"]!;
Console.WriteLine($"已提交，jobid：{jobId}");

// ⑤ 轮询：每 2 秒问一次，status 是 3 才算完成；最多问 30 次（约 1 分钟）
JsonNode result;
for (int i = 1; ; i++)
{
    result = (await http.GetFromJsonAsync<JsonNode>($"batch/getresult?access_token={token}&jobid={jobId}"))!;
    if ((int)result["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
    int status = (int)result["status"]!;
    Console.WriteLine($"第 {i} 次查询：status={status}，进度 {result["percentage"]}%");
    if (status == 3) break;
    if (i == 30) { Console.WriteLine($"1 分钟还没完成，稍后用 jobid {jobId} 再查"); return; }
    await Task.Delay(2000);
}

// ⑥ 找出失败的账号和原因
var failed = result["result"]!.AsArray()
    .Where(row => (int)row!["errcode"]! != 0)
    .ToDictionary(row => (string)row!["userid"]!, row => $"{row!["errcode"]} {row["errmsg"]}");
if (failed.Count == 0) { Console.WriteLine("全部成功"); return; }

// ⑦ 从原名单里取出失败的那几行，表头不变，写成 failed.csv。原因只打印，不写进文件（模板里没有这一列）
var again = new StringBuilder();
again.AppendLine("姓名,账号,手机号,所在部门,职位");
foreach (var p in people.Where(p => failed.ContainsKey(p.UserId)))
{
    again.AppendLine($"{p.Name},{p.UserId},{p.Mobile},{string.Join(";", p.Depts)},{p.Position}");
    Console.WriteLine($"{p.UserId}\t失败：{failed[p.UserId]}");
}
File.WriteAllText("failed.csv", again.ToString(), new UTF8Encoding(true));
Console.WriteLine($"已把 {failed.Count} 行失败的记录保存到 {Path.GetFullPath("failed.csv")}：");
Console.Write(File.ReadAllText("failed.csv"));
```

模拟接口实测输出：

```
已提交，jobid：MOCK_JOB_0001_S0MrnndvRG5fadSlLwiBqiDD
第 1 次查询：status=1，进度 0%
第 2 次查询：status=2，进度 50%
第 3 次查询：status=3，进度 100%
zhengshi	失败：60104 mobile existed
已把 1 行失败的记录保存到 /tmp/wecomrun.4qV5/failed.csv：
姓名,账号,手机号,所在部门,职位
郑十,zhengshi,13800000001,2,销售员
```

`result` 里的 userid 按原样返回（模拟接口如此；真实服务器会不会改成小写，⚠️ 未核实）。名单里账号有大写时，字典改用 `StringComparer.OrdinalIgnoreCase`。

### 练习 2 参考答案

思路：文件里只写账号和禁用两列。按文档「文件中没指定的字段，不更新」，姓名、手机、部门都不受影响。导入要用通讯录同步的 token，读详情要用自建应用的 token（第 14 章），所以程序里取两个 token。

```csharp
// Ch43Demo\Program.cs（练习 2 参考答案：文件只有「账号,禁用」两列，用增量导入禁用孙七）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 导入用它
string appSecret = "自建应用的Secret";    // 读成员详情（user/get）用它，第 14 章

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ① 只有两列。姓名、手机号、部门这些列文件里没有，企业微信不会去改
var sb = new StringBuilder();
sb.AppendLine("账号,禁用");
sb.AppendLine("sunqi,1");          // 模板说明：0 启用，1 禁用
File.WriteAllText("members.csv", sb.ToString(), new UTF8Encoding(true));
byte[] bytes = File.ReadAllBytes("members.csv");

// ② 上传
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

// ③ 提交并轮询
var resp = await http.PostAsJsonAsync($"batch/syncuser?access_token={token}", new { media_id = (string)up["media_id"]!, to_invite = false });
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
Console.WriteLine("导入结果：" + result["result"]!.ToJsonString());

// ④ 用自建应用的 token 读孙七的详情，看 status（2 = 已禁用）和姓名、手机号有没有被改
var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;
var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid=sunqi");
Console.WriteLine($"sunqi：姓名 {u!["name"]}，手机 {u["mobile"]}，部门 {u["department"]!.ToJsonString()}，status {u["status"]}");
```

模拟接口实测输出：

```
导入结果：[{"userid":"sunqi","errcode":0,"errmsg":"ok"}]
sunqi：姓名 孙七，手机 13800000005，部门 [1]，status 2
```

⚠️ 真实企业里「只有两列的文件」是否被接受、禁用列写 1 以后 status 是否立刻变成 2，未实机验证。另外，2022 年 6 月 20 日以后新建的自建应用读不到手机号（第 14 章），真实企业里手机号可能显示为空，那不是导入清空的。
