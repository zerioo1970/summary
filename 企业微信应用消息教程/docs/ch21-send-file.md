# 第 21 章 发文件和保密消息

> 返回 [目录](../README.md)

## 这一章解决什么问题

销售日报 Excel、合同 PDF、制度 Word，这些文件员工要下载、打开、打印，发成图片不合适。文件消息（msgtype `file`）把原文件发到接收人的应用会话里，点开就能看、能存。

有些文件发出去以后不希望再被转走，比如工资条、给客户的报价单。在请求体里加一个 `safe = 1`，文件就成了保密消息：官方文档的说法是「不能分享且内容显示水印」。

这一章先发一个普通的销售日报 Excel，再把张三的工资条作为保密消息只发给他本人。

## 开始之前

- 前面几章你已经会了：
  - 第 19 章：上传临时素材，取得 media_id；
  - 第 20 章：上传和发送两次调用串起来，上传失败就不发送；type 和 msgtype 要一致。
- 准备两个文件放进 `D:\wecom-msg\Ch21Demo\`：`销售日报.xlsx`（任意 Excel 改名即可）和 `工资条-张三-2026年11月.pdf`（任意 PDF 改名即可）。配套代码 `code/ch21/` 各项目文件夹里都有，是 `code/ch21/files/make-files.py` 生成的小文件。
- 本章预计用时：45 分钟。

本章的新概念有三个：**文件消息 `file`**、**中文文件名的编码**（`HeaderEncodingSelector`）、**保密消息 `safe`**。

---

## 21.1 文件消息是什么

**白话定义**：文件消息是 `message/send` 的一种消息类型，请求里只写一个 media_id，接收人看到一张文件卡片（文件名、大小），点开可以预览或下载。

**用在什么场景**：

| 场景 | 说明 |
|---|---|
| 每天把销售日报 Excel 发给销售部 | 大家拿到原文件，可以筛选、汇总 |
| 合同、制度、操作手册 PDF | 要保存、打印的正式文件 |
| 工资条、报价单 | 加 `safe = 1`，不能分享（21.4） |

**什么时候不该用**：

| 情况 | 更合适的做法 |
|---|---|
| 只是想让大家看一眼图表 | 第 20 章发图片，不用点开文件 |
| 文件超过 20MB | 普通文件上限 20MB（第 19 章）。放到网盘或内部网站，用第 17 章文本卡片发链接 |
| 文件要经常改、大家看最新版 | 发出去的是一份副本，改了要重发。发链接指向内部系统里的最新版 |
| 需要知道谁看过、谁确认了 | 文件消息没有已读回执。第 23 章 mpnews 有阅读统计（在管理后台看，⚠ 未实机验证） |

### 原理：接收人看到的文件名从哪里来

接收人看到的文件名，不是你在服务器上存的名字，也不是 `message/send` 里的某个字段：`file` 里只有 media_id。文件名来自**上传时** `Content-Disposition` 里的 `filename`。官方文档 [上传临时素材](https://developer.work.weixin.qq.com/document/path/90253) 写明，filename 决定用这个 media_id 发消息时展示的文件名（内容已转述）。

所以中文文件名要在上传这一步就原样写对，21.3 讲怎样写。

## 21.2 接口原始格式

### 请求

```
POST https://qyapi.weixin.qq.com/cgi-bin/message/send?access_token=ACCESS_TOKEN
```

```json
{
  "touser": "zhangsan",
  "msgtype": "file",
  "agentid": 1000002,
  "file": {
    "media_id": "1Yv-zXfHjSjU-7LH-GwtYqDGS-zz6w22KmWAT5COgP7o"
  },
  "safe": 0,
  "enable_duplicate_check": 0,
  "duplicate_check_interval": 1800
}
```

| 参数 | 必填 | 说明 |
|---|---|---|
| touser / toparty / totag | 三者不能同时为空 | 接收人 |
| msgtype | 是 | 固定写 `file` |
| agentid | 是 | 应用的 AgentId，整数 |
| file.media_id | 是 | 文件的 media_id，上传时 `type=file` |
| safe | 否 | 0 可对外分享（默认），1 不能分享且内容显示水印。保密消息只支持下面 14 种格式 |
| enable_duplicate_check、duplicate_check_interval | 否 | 重复消息检查，第 26 章 |

官方文档列出的文件保密消息支持的格式：

| 类别 | 扩展名 |
|---|---|
| 文本 | txt、xml |
| PDF | pdf |
| Office | doc、docx、ppt、pptx、xls、xlsx |
| 图片 | jpg、jpeg、png、bmp、gif |

不在表里的格式（例如 zip、rar、csv、mp4）发保密消息会怎样（报错，还是当普通文件发出），文档没写，⚠ 未核实。本章的程序在本地先检查，不在表里就不发。

返回和其他消息类型一样：`errcode`、`errmsg`、`invaliduser`、`invalidparty`、`invalidtag`、`unlicenseduser`、`msgid`（第 7 章）。

格式依据官方文档 [发送应用消息](https://developer.work.weixin.qq.com/document/path/90236)（内容已转述）。

用 curl 带假 token 发 `safe = 1` 的文件消息（✅ 真实服务器，2026-12-17 实测）：

```
$ curl -s -X POST -H "Content-Type: application/json" -d '{"touser":"zhangsan","msgtype":"file","agentid":1000002,"file":{"media_id":"MEDIA_ID"},"safe":1}' "https://qyapi.weixin.qq.com/cgi-bin/message/send?access_token=FAKE"
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797466012181141088878382], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
```

不带 access_token 时返回 41001，和第 20 章一样。

## 21.3 第 1 步：发一个 Excel 文件

### 建项目

```
PS D:\wecom-msg> dotnet new console -n Ch21Demo
```

把 `销售日报.xlsx` 复制到 `D:\wecom-msg\Ch21Demo\`。

### 代码

`Program.cs` 整个替换成：

```csharp
// Ch21Demo\Program.cs（第 1 步：上传「销售日报.xlsx」→ 作为文件消息发给销售部）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 上传（第 19 章讲过）。filename 就是接收人看到的文件名，所以用中文原名
string fileName = "销售日报.xlsx";
byte[] bytes = File.ReadAllBytes(fileName);
var file = new ByteArrayContent(bytes);
file.Headers.TryAddWithoutValidation("Content-Disposition",
    $"form-data; name=\"media\"; filename=\"{fileName}\"; filelength={bytes.Length}");
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.HeaderEncodingSelector = (_, _) => Encoding.UTF8;   // 各部分的头按 UTF-8 写，中文文件名才不会变成问号
form.Add(file);

// Excel 不是图片、语音、视频，type 用 file
var upResp = await http.PostAsync($"media/upload?access_token={token}&type=file", form);
var upJson = await upResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)upJson!["errcode"]! != 0) { Console.WriteLine($"上传失败：{upJson.ToJsonString(json)}"); return; }
string mediaId = (string)upJson["media_id"]!;
Console.WriteLine($"① 上传成功，{fileName}（{bytes.Length} 字节），media_id：{mediaId}");

// ③ 发文件消息：msgtype 是 file，同名字段 file 里只有 media_id
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    toparty = "2",
    msgtype = "file",
    agentid = agentId,
    file = new { media_id = mediaId },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ④ 判断结果（第 7 章讲过）
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"② 已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
```

### 运行

```
PS D:\wecom-msg\Ch21Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
① 上传成功，销售日报.xlsx（1648 字节），media_id：MOCK_MEDIA_0001_3a8asd892asd8asd
② 已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口收到的请求和投递日志（`SHOWMOCK=1` 实测，节选）：

```
Content-Disposition: form-data; name="media"; filename="销售日报.xlsx"; filelength=1648
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"toparty":"2","msgtype":"file","agentid":1000002,"file":{"media_id":"MOCK_MEDIA_0001_3a8asd892asd8asd"}}
[收到] zhangsan 张三  file  销售日报.xlsx
[收到] lisi 李四  file  销售日报.xlsx
[收到] wangwu 王五  file  销售日报.xlsx
[收到] zhaoliu 赵六  file  销售日报.xlsx
```

第一行是上传请求里文件那一部分的头，文件名是原样的「销售日报.xlsx」。`[收到]` 行是模拟接口的日志，最后一列是模拟接口按 media_id 查出的上传文件名。⚠ 真实企业的成功输出和手机上的显示效果未实机验证。

### 拆解

和第 20 章相比，变化只有下面几处：

| 代码 | 作用 |
|---|---|
| `string fileName = "销售日报.xlsx";` | 读文件和写 filename 用同一个变量。filename 就是接收人看到的文件名 |
| `type=file` | Excel、PDF、Word、压缩包都是普通文件，用 `file` |
| `msgtype = "file"` + `file = new { media_id = mediaId }` | 发文件消息。匿名对象的属性名 `file` 只是 JSON 字段名，和前面的变量 `file`（`ByteArrayContent`）互不影响 |
| `using System.Text;` | `Encoding.UTF8` 在这个命名空间里 |
| `form.HeaderEncodingSelector = (_, _) => Encoding.UTF8;` | 让中文文件名按 UTF-8 原样写进请求，下面细讲 |

### 中文文件名：HeaderEncodingSelector

HTTP 头原本只允许 ASCII 字符。.NET 写 multipart 各部分的头时，默认也按 ASCII 写，汉字写不进去，会被换成 `?`。

`HeaderEncodingSelector` 是 `MultipartFormDataContent` 的一个属性（.NET 5 起有），类型是一个函数：.NET 每写一个头就问它一次「这个头用什么编码」。`(_, _) => Encoding.UTF8` 的意思是「不管哪个头都用 UTF-8」。两个 `_` 是头名和所属的部分，这里用不到。

去掉这一行会怎样，21.6 的改坏 1 实测。

用 SQL Server 对照：这和往 `varchar` 列插中文差不多。排序规则不支持中文时，插进去的汉字变成 `?`，再也读不回来；改用 `nvarchar`，汉字才原样保存。

## 21.4 第 2 步：保密消息 safe = 1

### safe 有什么效果

**白话定义**：保密消息（safe message）是请求体里 `safe = 1` 的消息。按官方文档，这条消息不能分享，内容显示水印。

![普通文件消息和保密文件消息](images/ch21-01-普通文件和保密文件.png)

示意图，实际界面以企业微信为准。官方文档只有「不能分享且内容显示水印」一句（内容已转述），具体哪些菜单不能用、水印显示什么文字（姓名、账号还是手机号），⚠ 未核实、⚠ 未实机验证。

`safe` 的三个取值：

| 值 | 含义 | 哪些类型能用 |
|---|---|---|
| 0 | 可对外分享（默认） | 所有带 safe 参数的类型 |
| 1 | 不能分享，内容显示水印 | text、image、video、file、mpnews |
| 2 | 仅限在企业内分享 | **只有 mpnews**（第 23 章） |

### 哪些消息类型有 safe

逐个核对了发送应用消息文档里每种消息类型的参数表：

![官方文档里，哪些消息类型的参数表有 safe](images/ch21-02-哪些消息类型有safe.png)

| 类型 | 参数表里有 safe 吗 | 说明 |
|---|---|---|
| text、image、video、file | 有，0 或 1 | file 只限 14 种格式 |
| mpnews | 有，0、1 或 2 | 唯一支持 2 的类型 |
| news | 没有 | 填 1 返回 40074「news消息不支持保密消息类型」，全局错误码的帮助说要保密就改用 mpnews |
| voice | 没有 | 语音消息的参数表里没有 safe（第 22 章） |
| textcard、markdown、template_card、miniprogram_notice | 没有 | ⚠ 填了 safe = 1 是被忽略还是报错，未实测 |

40074 是全局错误码里专门为 news 写的一条，这是文档唯一明确写出「填了 safe 会报错」的类型。

### 代码

把 `工资条-张三-2026年11月.pdf` 复制到项目文件夹。`Program.cs` 整个替换成：

```csharp
// Ch21Demo\Program.cs（第 2 步：把张三的工资条作为保密消息发给他本人）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

// ⓪ 官方文档列出的、文件保密消息支持的 14 种格式。不在表里的不发，先在本地拦住
string fileName = "工资条-张三-2026年11月.pdf";
string[] safeTypes = { ".txt", ".pdf", ".doc", ".docx", ".ppt", ".pptx", ".xls", ".xlsx",
                       ".xml", ".jpg", ".jpeg", ".png", ".bmp", ".gif" };
string ext = Path.GetExtension(fileName).ToLowerInvariant();
if (!safeTypes.Contains(ext)) { Console.WriteLine($"{fileName} 是 {ext} 格式，不能作为保密消息发送"); return; }

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 上传（第 19 章讲过，和第 1 步相同）
byte[] bytes = File.ReadAllBytes(fileName);
var file = new ByteArrayContent(bytes);
file.Headers.TryAddWithoutValidation("Content-Disposition",
    $"form-data; name=\"media\"; filename=\"{fileName}\"; filelength={bytes.Length}");
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.HeaderEncodingSelector = (_, _) => Encoding.UTF8;
form.Add(file);

var upResp = await http.PostAsync($"media/upload?access_token={token}&type=file", form);
var upJson = await upResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)upJson!["errcode"]! != 0) { Console.WriteLine($"上传失败：{upJson.ToJsonString(json)}"); return; }
string mediaId = (string)upJson["media_id"]!;

// ③ 和第 1 步只差一个字段：safe = 1，不能分享、显示水印
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "zhangsan",           // 工资条只发本人，不用部门、标签
    msgtype = "file",
    agentid = agentId,
    file = new { media_id = mediaId },
    safe = 1,
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ④ 判断结果（第 7 章讲过）。工资条发给一个人，invaliduser 不为空就等于没发到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
if ($"{result["invaliduser"]}" != "" || $"{result["unlicenseduser"]}" != "")
{
    Console.WriteLine($"张三没有收到：{result.ToJsonString(json)}");
    return;
}
Console.WriteLine($"{fileName} 已作为保密消息发给张三，msgid：{result["msgid"]}");
```

### 运行结果（模拟接口实测）

```
工资条-张三-2026年11月.pdf 已作为保密消息发给张三，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口收到的发送请求和投递日志（`SHOWMOCK=1` 实测）：

```
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"zhangsan","msgtype":"file","agentid":1000002,"file":{"media_id":"MOCK_MEDIA_0001_3a8asd892asd8asd"},"safe":1}
[收到] zhangsan 张三  file  [保密]  工资条-张三-2026年11月.pdf
```

`"safe":1` 和 `"file"` 是同一层的字段，不在 `file` 里面。`[保密]` 是模拟接口看到 safe 为 1 时加的标记。⚠ 真实企业的保密效果未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `string[] safeTypes = { ".txt", … ".gif" };` | 文档列出的 14 种格式。扩展名带点，因为 `Path.GetExtension` 返回 `.pdf` |
| `Path.GetExtension(fileName).ToLowerInvariant()` | 取扩展名转小写，`.PDF` 也能通过 |
| `safeTypes.Contains(ext)` | 数组的 `Contains` 来自 LINQ（`System.Linq` 在默认的全局 using 里） |
| 检查放在取 token 之前 | 格式不对就什么请求都不发 |
| `touser = "zhangsan"` | 工资条只发本人。用 toparty 发给部门，等于把张三的工资给全部门看 |
| `safe = 1` | 唯一和第 1 步不同的请求字段 |
| 检查 `invaliduser`、`unlicenseduser` | 只发一个人时，他在 invaliduser 里就等于没发到，要单独提示（第 13 章） |

### 不支持的格式：先在本地拦住

把文件名改成压缩包（配套代码 `code/ch21/Step2-SafePayslip/` 里有 `价格表.zip`）：

```csharp
string fileName = "价格表.zip";
```

运行结果（模拟接口实测）：

```
价格表.zip 是 .zip 格式，不能作为保密消息发送
```

本地检查拦住了，没有发出任何请求。再把 `if (!safeTypes.Contains(ext)) …` 这一行也删掉，看接口本身怎么回答（模拟接口实测）：

```
价格表.zip 已作为保密消息发给张三，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口不检查 safe 和文件格式的对应关系，照样返回成功，日志里也标了 `[保密]`。真实服务器对「safe = 1 + zip」是报错还是当普通文件发出，⚠ 未核实、⚠ 未实测。正因为不知道服务器怎样处理，才要在程序里自己先检查。

## 21.5 什么时候用保密消息

| 场景 | 用不用 | 说明 |
|---|---|---|
| 工资条 | 用 | 每人只发自己的那份（练习 1），`touser` 写一个人 |
| 给客户的报价单、价格表 | 用 | 防止员工随手转给外部联系人 |
| 合同扫描件、人事档案 | 用 | 格式要在 14 种之内，扫描件用 pdf 或 jpg |
| 放假通知、制度文件 | 不用 | 本来就希望大家转告。保密反而让人没法转给新同事 |
| 销售日报 | 一般不用 | 大家要在电脑上用 Excel 打开分析，保密消息能不能「用其他应用打开」⚠ 未核实 |
| 真正的机密文件 | 不能只靠它 | 保密消息挡不住用另一部手机拍照。水印的作用是事后能追查是谁的手机拍的 |

```mermaid
graph TB
    A{"文件内容敏感吗？<br/>工资、报价、合同"} -- 不敏感 --> B["safe = 0<br/>普通文件消息"]
    A -- 敏感 --> C{"扩展名在<br/>14 种格式里吗"}
    C -- 在 --> D["safe = 1<br/>touser 只写该看的人"]
    C -- 不在 --> E["不发<br/>先转成 pdf 或 xlsx"]
```

敏感文件格式不支持时，宁可不发，也不要退回成普通文件发出去。

## 21.6 改坏一处试试

### 改坏 1：去掉 HeaderEncodingSelector

把第 1 步的这一行删掉：

```csharp
form.HeaderEncodingSelector = (_, _) => Encoding.UTF8;   // 各部分的头按 UTF-8 写，中文文件名才不会变成问号
```

运行结果（模拟接口实测）：

```
① 上传成功，销售日报.xlsx（1648 字节），media_id：MOCK_MEDIA_0001_3a8asd892asd8asd
② 已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

程序输出看不出任何问题。看模拟接口收到的请求才发现（`SHOWMOCK=1` 实测）：

```
Content-Disposition: form-data; name="media"; filename="????.xlsx"; filelength=1648
[收到] zhangsan 张三  file  ????.xlsx
```

四个汉字变成了四个问号。**程序说成功，接收人看到的文件名却是 `????.xlsx`**（真实客户端上的样子 ⚠ 未实机验证）。程序第 ① 行打印的是变量 `fileName`，不是服务器收到的内容，所以看不出来。文件名里有中文时，第一次用真实企业运行，一定到手机上看一眼。

### 改坏 2：news 消息加 safe = 1

想给工资条通知配个标题和链接，把第 2 步的消息改成第 18 章的图文消息，safe 保留：

```csharp
    msgtype = "news",
    news = new { articles = new[] { new { title = "11 月工资条", url = "https://hr.example.com/payslip/202611" } } },
```

运行结果（模拟接口实测）：

```
发送失败：{"errcode":40074,"errmsg":"news msg not support safe, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40074"}
```

40074 在全局错误码里是「news消息不支持保密消息类型」，帮助写着要保密就改用 mpnews（第 23 章）。模拟接口按这条规则返回；⚠ 真实服务器未实测（假 token 时先报 40014，见 21.2 的做法）。

### 改坏 3：文件消息用 safe = 2

以为 2 比 1 更严格：

```csharp
    safe = 2,
```

运行结果（模拟接口实测）：

```
发送失败：{"errcode":40035,"errmsg":"invalid parameter, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40035"}
```

2 不是「更保密」，是「仅限企业内分享」，而且文档写明只有 mpnews 支持 2。模拟接口对其他类型的 safe = 2 返回 40035「不合法的参数」，这个错误码是模拟接口自己定的，⚠ 真实服务器返回什么未实测。

## 21.7 出错了怎么办

| errcode | 含义 | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40014 | 不合法的 access_token | token 不对 | 重新调 gettoken | ✅ 真实服务器 |
| 41001 | 缺少 access_token 参数 | 地址里没有 token | 检查地址 | ✅ 真实服务器 |
| 45001 | 多媒体文件大小超过限制 | 文件超过 20MB（上限以上传临时素材文档 90253 为准） | 压缩，或改发链接 | ⚠ 未实测（本章没有演示超过 20MB 的文件） |
| 40007 | 不合法的 media_id 参数 | 上传时 type 不是 file，或 media_id 过期 | 用 type=file 刚上传的 media_id | 模拟接口；⚠ 真实服务器未实测 |
| 40074 | news 消息不支持保密消息类型 | news 加了 safe = 1 | 去掉 safe，或改用 mpnews | 模拟接口；⚠ 真实服务器未实测 |
| 40035 | 不合法的参数 | 非 mpnews 用了 safe = 2 | file 只用 0 或 1 | 模拟接口（⚠ 错误码是模拟接口定的）；⚠ 真实服务器未实测 |
| 无报错 | 文件名显示成问号 | 没设 `HeaderEncodingSelector` | 加上那一行 | 模拟接口；⚠ 真实服务器未实测 |
| 无报错 | 不支持的格式发了保密消息 | 没在本地检查扩展名 | 按 14 种格式检查 | 模拟接口不检查；⚠ 真实服务器未核实 |

错误码的含义依据官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)（内容已转述）。

---

## 🧱 类比

保密消息像**带编号的纸质工资单信封**：

| 纸质工资单 | 保密文件消息 |
|---|---|
| 信封上写着收件人，只发给本人 | `touser` 只写一个人 |
| 纸上印着「仅限本人」的底纹 | 内容显示水印 |
| 规定不得复印外传 | 不能分享 |
| 还是能拿手机拍下来 | 保密消息挡不住拍照，水印用来事后追查 |
| 内部通知不需要信封，贴公告栏 | 普通通知用 safe = 0 |

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 接口返回成功，手机上文件名是 `????.xlsx` | 上传时没设 `HeaderEncodingSelector`，汉字发出前就成了问号 | 加 `form.HeaderEncodingSelector = (_, _) => Encoding.UTF8;` |
| 工资条用 `toparty` 发，全部门都收到了每个人的工资条 | 接收人写错范围 | 工资条一人一条，`touser` 只写本人（练习 1） |
| 把 zip 当保密消息发，不知道对方收到的是不是保密的 | 文档只列了 14 种格式，其他格式的行为未写明 | 本地先检查扩展名，不在表里就不发 |
| news 加 safe 报 40074 | news 不支持保密 | 改用 mpnews（第 23 章） |
| 以为 `safe = 2` 比 1 更严 | 2 是「仅企业内分享」，只有 mpnews 支持 | 文件用 1 |
| 在 textcard、markdown 里写了 safe = 1，以为就保密了 | 这些类型的参数表里没有 safe | 要保密就换成 file、text 或 mpnews。模拟接口对这种写法照样返回成功，不能拿它判断 |

## 🎯 动手练习

### 练习 1：每人只收到自己的工资条

有三份工资条要发：张三、李四、孙七（孙七的文件故意没准备）。写一个程序，循环发送，每人一条保密文件消息，`touser` 只写本人。

**验收标准**：

- 输出每个人一行结果，最后一行 `共 3 人，成功 2 人`；
- 孙七那一行写「找不到文件，跳过」，不影响张三和李四；
- 模拟接口日志里张三只收到张三的工资条、李四只收到李四的，都带 `[保密]`。

### 练习 2：按文件名决定要不要保密

有三个文件要发给张三：`销售日报.xlsx`、`报价单-示例客户.pdf`、`价格表.zip`。文件名里有「工资」「报价」「价格」的按保密消息发，其余按普通文件发；敏感文件的格式不支持保密时不发。

**验收标准**：

- 销售日报按普通文件发出（`"safe":0`）；
- 报价单按保密消息发出（`"safe":1`）；
- 价格表.zip 输出「不支持保密消息，不发」，模拟接口没有收到它的上传请求。

卡住了看文末参考答案。

## 📌 一句话总结

文件名在上传时定；敏感文件加 safe=1，只发本人，格式限 14 种。

## 下一章

图片和文件之外，还有两种素材消息：语音和视频。第 22 章 [发语音和视频](ch22-send-voice-video.md) 沿用同样的两步，重点是语音只收 AMR 格式。

---

<!-- 以下是参考答案，先自己动手 -->


































## 参考答案

### 练习 1 参考答案

思路：账号和文件名成对放在一个元组数组里，循环里每人上传一次、发送一次。每个人的文件不同，所以不能只上传一次。任何一步出问题都用 `continue` 跳到下一个人。access_token 在循环外取一次，几个人共用。

```csharp
// Ch21Demo\Program.cs（练习 1：每人只收到自己的工资条，全部用保密消息）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

// 账号 → 工资条文件。实际工作中从工资系统导出，再从数据库查账号（第 14 章）
var payslips = new (string UserId, string FileName)[]
{
    ("zhangsan", "工资条-张三-2026年11月.pdf"),
    ("lisi",     "工资条-李四-2026年11月.pdf"),
    ("sunqi",    "工资条-孙七-2026年11月.pdf"),   // 故意没准备这个文件
};

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）。一次取，循环里共用
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

int ok = 0;
foreach (var (userId, fileName) in payslips)
{
    // 一个人出问题，用 continue 跳过，不影响后面的人
    if (!File.Exists(fileName)) { Console.WriteLine($"{userId}：找不到 {fileName}，跳过"); continue; }

    // ② 上传（第 19 章讲过）。每个人的文件不同，所以每人上传一次
    byte[] bytes = File.ReadAllBytes(fileName);
    var file = new ByteArrayContent(bytes);
    file.Headers.TryAddWithoutValidation("Content-Disposition",
        $"form-data; name=\"media\"; filename=\"{fileName}\"; filelength={bytes.Length}");
    file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
    string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
    using var form = new MultipartFormDataContent(boundary);
    form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
    form.HeaderEncodingSelector = (_, _) => Encoding.UTF8;
    form.Add(file);

    var upResp = await http.PostAsync($"media/upload?access_token={token}&type=file", form);
    var upJson = await upResp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)upJson!["errcode"]! != 0) { Console.WriteLine($"{userId}：上传失败 {upJson.ToJsonString(json)}"); continue; }

    // ③ touser 只写这一个人，safe = 1
    var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
    {
        touser = userId,
        msgtype = "file",
        agentid = agentId,
        file = new { media_id = (string)upJson["media_id"]! },
        safe = 1,
    }, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"{userId}：发送失败 {result.ToJsonString(json)}"); continue; }
    if ($"{result["invaliduser"]}" != "") { Console.WriteLine($"{userId}：不在可见范围内，没收到"); continue; }
    Console.WriteLine($"{userId}：已发送 {fileName}");
    ok++;
}
Console.WriteLine($"共 {payslips.Length} 人，成功 {ok} 人");
```

模拟接口实测输出：

```
zhangsan：已发送 工资条-张三-2026年11月.pdf
lisi：已发送 工资条-李四-2026年11月.pdf
sunqi：找不到 工资条-孙七-2026年11月.pdf，跳过
共 3 人，成功 2 人
```

模拟接口日志（`SHOWMOCK=1` 实测，节选）：

```
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"zhangsan","msgtype":"file","agentid":1000002,"file":{"media_id":"MOCK_MEDIA_0001_3a8asd892asd8asd"},"safe":1}
[收到] zhangsan 张三  file  [保密]  工资条-张三-2026年11月.pdf
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"lisi","msgtype":"file","agentid":1000002,"file":{"media_id":"MOCK_MEDIA_0002_3a8asd892asd8asd"},"safe":1}
[收到] lisi 李四  file  [保密]  工资条-李四-2026年11月.pdf
```

两次发送的 media_id 不同（0001、0002），各是各的文件。就算孙七的文件准备好了，他不在可见范围内，也会进 invaliduser，程序输出「不在可见范围内，没收到」（第 3、13 章）。

### 练习 2 参考答案

思路：先判断敏感不敏感（`secretWords.Any(w => fileName.Contains(w))`），再判断格式。敏感且格式不支持的在上传前就 `continue`。`safe = isSecret ? 1 : 0` 让同一段发送代码处理两种情况。

```csharp
// Ch21Demo\Program.cs（练习 2：文件名里有「工资」「报价」就用保密消息，格式不支持保密的不发）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

string[] files = { "销售日报.xlsx", "报价单-示例客户.pdf", "价格表.zip" };
string[] secretWords = { "工资", "报价", "价格" };
string[] safeTypes = { ".txt", ".pdf", ".doc", ".docx", ".ppt", ".pptx", ".xls", ".xlsx",
                       ".xml", ".jpg", ".jpeg", ".png", ".bmp", ".gif" };

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

foreach (string fileName in files)
{
    bool isSecret = secretWords.Any(w => fileName.Contains(w));
    string ext = Path.GetExtension(fileName).ToLowerInvariant();
    // 敏感文件格式不支持保密时，宁可不发，也不退回成普通文件
    if (isSecret && !safeTypes.Contains(ext)) { Console.WriteLine($"{fileName}：敏感文件，{ext} 不支持保密消息，不发"); continue; }

    // ② 上传（第 19 章讲过）
    byte[] bytes = File.ReadAllBytes(fileName);
    var file = new ByteArrayContent(bytes);
    file.Headers.TryAddWithoutValidation("Content-Disposition",
        $"form-data; name=\"media\"; filename=\"{fileName}\"; filelength={bytes.Length}");
    file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
    string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
    using var form = new MultipartFormDataContent(boundary);
    form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
    form.HeaderEncodingSelector = (_, _) => Encoding.UTF8;
    form.Add(file);

    var upResp = await http.PostAsync($"media/upload?access_token={token}&type=file", form);
    var upJson = await upResp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)upJson!["errcode"]! != 0) { Console.WriteLine($"{fileName}：上传失败 {upJson.ToJsonString(json)}"); continue; }

    // ③ safe 按文件名决定：敏感文件 1，其余 0
    var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
    {
        touser = "zhangsan",
        msgtype = "file",
        agentid = agentId,
        file = new { media_id = (string)upJson["media_id"]! },
        safe = isSecret ? 1 : 0,
    }, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"{fileName}：发送失败 {result.ToJsonString(json)}"); continue; }
    Console.WriteLine($"{fileName}：已发送（{(isSecret ? "保密" : "普通")}）");
}
```

模拟接口实测输出：

```
销售日报.xlsx：已发送（普通）
报价单-示例客户.pdf：已发送（保密）
价格表.zip：敏感文件，.zip 不支持保密消息，不发
```

模拟接口日志（`SHOWMOCK=1` 实测，节选）：

```
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"zhangsan","msgtype":"file","agentid":1000002,"file":{"media_id":"MOCK_MEDIA_0001_3a8asd892asd8asd"},"safe":0}
[收到] zhangsan 张三  file  销售日报.xlsx
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"zhangsan","msgtype":"file","agentid":1000002,"file":{"media_id":"MOCK_MEDIA_0002_3a8asd892asd8asd"},"safe":1}
[收到] zhangsan 张三  file  [保密]  报价单-示例客户.pdf
```

模拟接口只收到两次上传，价格表.zip 没有上传。按文件名判断只是练习用的简单规则，实际工作中更可靠的是由业务系统在导出文件时就标明「是否保密」。
