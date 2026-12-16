# 第 26 章 发文件和保密消息

## 这一章解决什么问题

销售日报是 Excel，合同是 PDF，价格表也是 Excel。这些文件发成图片看不清，发成链接又要大家登录别的系统。最直接的办法是把文件本身发进群里，成员点开就能看、能下载。

这一章用第 24、25 章的两步（上传 → 发送）发文件消息，再解决两个发文件时才会遇到的问题：

1. 文件名是中文时，怎样保证群里显示的是「销售日报.xlsx」，而不是问号或乱码；
2. 价格表这类敏感文件，怎样用**保密消息**（`safe = 1`）发出，它支持哪些格式。

## 开始之前

- 前面几章你已经会了：
  - 第 24 章：上传临时素材，`type=file` 用于 Excel、PDF 这类普通文件；上传时的 `filename` 决定发消息时显示的文件名；
  - 第 25 章：上传后检查 errcode，再用 media_id 调 `appchat/send`。本章代码和第 25 章只差 msgtype、type 和几行文件名处理。
- 准备两个 Excel 文件：`销售日报.xlsx`、`价格表.xlsx`，内容随意，放进项目文件夹。配套代码 `code/ch26/files/` 里有这两个文件，还有一个 `价格表.zip`（改坏一处时用）。
- 本章预计用时：45 分钟。

本章的新概念有三个：**文件消息 `file`**、**保密消息 `safe`**、**`HeaderEncodingSelector`**（让 multipart 各部分的头按 UTF-8 写，中文文件名才不丢）。

---

## 26.1 文件消息是什么

**白话定义**：文件消息（msgtype 为 `file`）是 `appchat/send` 的一种消息类型。请求里只写一个 media_id，群成员看到的是一个文件卡片：文件图标、文件名、大小，点开可以预览或下载。

**用在什么场景**：

| 场景 | 说明 |
|---|---|
| 每天早上把销售日报 Excel 发到销售部通知群 | 报表系统生成文件，程序上传发送（练习 1） |
| 合同、制度文件发到项目群 | PDF 原样发出，成员可以下载保存 |
| 价格表、报价单只给内部人看 | 用保密消息（26.4），减少被转发出去的风险 |

**什么时候不该用**：

| 情况 | 更合适的做法 |
|---|---|
| 大家只需要看一眼数字 | 截图发图片（第 25 章），或者把关键数字写进 markdown（第 21 章） |
| 文件超过 20MB | 上传接口不收。放到公司文件服务器或微盘，发链接（第 19、22 章） |
| 文件经常更新，大家要看最新版 | 发一个指向在线文档的链接。群里的文件发出后就固定了，更新后要重新发 |
| 担心敏感文件外传，以为 `safe = 1` 就万无一失 | 保密消息只是减少转发（26.4），挡不住拍照。真正敏感的内容不要进群 |

### 原理：群里显示的文件名从哪里来

文件消息的请求里**没有文件名字段**，只有 media_id。群里显示的文件名，是第 24 章上传时 multipart 请求体里的 `filename`。官方文档写明：使用该 media_id 发消息时，展示的文件名由 filename 控制（[上传临时素材](https://developer.work.weixin.qq.com/document/path/90253)，内容已转述）。

```mermaid
graph TB
    A["磁盘上的文件<br/>销售日报.xlsx"] --> B["media/upload<br/>filename=销售日报.xlsx"]
    B --> C["服务器存成临时素材<br/>记住 filename"]
    C --> D["返回 media_id"]
    D --> E["appchat/send<br/>msgtype=file，只写 media_id"]
    E --> F["群里显示<br/>销售日报.xlsx"]
```

这带来两个结果：

| 结果 | 用法 |
|---|---|
| 磁盘上的文件名和群里显示的名字可以不一样 | 磁盘上一直叫 `销售日报.xlsx`，上传时 filename 写成 `销售日报-2026-12-16.xlsx`（练习 1） |
| filename 一旦写错，发送时已经改不了 | 中文文件名的编码必须在上传这一步处理好（26.3） |

## 26.2 接口原始格式

地址和第 19 章一样：

```
POST https://qyapi.weixin.qq.com/cgi-bin/appchat/send?access_token=ACCESS_TOKEN
```

请求体（官方文档的文件消息示例）：

```json
{
  "chatid": "CHATID",
  "msgtype": "file",
  "file": {
    "media_id": "1Yv-zXfHjSjU-7LH-GwtYqDGS-zz6w22KmWAT5COgP7o"
  },
  "safe": 0
}
```

| 参数 | 必填 | 说明 |
|---|---|---|
| chatid | 是 | 群的 chatid，必须是本应用建的群 |
| msgtype | 是 | 固定写 `file` |
| file.media_id | 是 | 文件的 media_id，用上传临时素材接口取得（上传时 `type=file`） |
| safe | 否 | 是否保密消息：0 否，1 是，默认 0。**safe 和 file 同级**，不在 file 里面 |

文档在文件消息的 safe 说明里列出了保密消息支持的文件格式，共 14 种：

| 类别 | 扩展名 |
|---|---|
| 文本 | txt、xml |
| 办公文档 | pdf、doc、docx、ppt、pptx、xls、xlsx |
| 图片 | jpg、jpeg、png、bmp、gif |

不在表里的格式（例如 csv、zip、rar、mp4）不能作为保密文件发送。发了会怎样（报错，还是当普通文件发出），文档没写，⚠ 未核实。本章的程序在本地先检查，不在表里就不发（26.4）。

safe 不是文件消息独有的：文档里文本、图片、视频、文本卡片、图文、mpnews 的示例也都带 safe 字段（语音和 markdown 的示例里没有）。本章只讲文件。

返回：

```json
{ "errcode": 0, "errmsg": "ok" }
```

权限和限制与第 19 章相同。格式依据官方文档 [应用推送消息](https://developer.work.weixin.qq.com/document/path/90248)（内容已转述）。

## 26.3 第 1 步：发一个 Excel 文件

### 建项目

```
PS D:\wecom-chat> dotnet new console -n Ch26Demo
```

把 `销售日报.xlsx` 复制到 `D:\wecom-chat\Ch26Demo\`。

### 代码

`Program.cs` 整个替换成：

```csharp
// Ch26Demo\Program.cs（第 1 步：上传「销售日报.xlsx」→ 作为文件消息发到 2026年超声项目群）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 上传。filename 就是群里显示的文件名，所以用中文原名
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

// ③ Excel 不是图片、语音、视频，type 用 file
var upResp = await http.PostAsync($"media/upload?access_token={token}&type=file", form);
var upJson = await upResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)upJson!["errcode"]! != 0) { Console.WriteLine("上传失败：" + upJson.ToJsonString()); return; }
string mediaId = (string)upJson["media_id"]!;
Console.WriteLine($"① 上传成功，{fileName}（{bytes.Length} 字节），media_id：{mediaId}");

// ④ 发文件消息：msgtype 是 file，同名字段 file 里只有 media_id
var sendResp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "file",
    file = new { media_id = mediaId },
}, json);
var sendJson = await sendResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)sendJson!["errcode"]! != 0) { Console.WriteLine("发送失败：" + sendJson.ToJsonString()); return; }
Console.WriteLine($"② 文件已发到 proj2026，群里显示的文件名：{fileName}");
```

### 运行

```
PS D:\wecom-chat\Ch26Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
① 上传成功，销售日报.xlsx（1648 字节），media_id：MOCK_MEDIA_0001_3a8asd892asd8asd
② 文件已发到 proj2026，群里显示的文件名：销售日报.xlsx
```

模拟接口收到的两个请求（`SHOWMOCK=1` 实测，文件字节省略）：

```
POST /cgi-bin/media/upload?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef&type=file
    ------WeComBoundary8df5bb92cca1a6c
    Content-Disposition: form-data; name="media"; filename="销售日报.xlsx"; filelength=1648
    Content-Type: application/octet-stream
    （1648 字节的 Excel 文件）
POST /cgi-bin/appchat/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef
    {"chatid":"proj2026","msgtype":"file","file":{"media_id":"MOCK_MEDIA_0001_3a8asd892asd8asd"}}
```

上传请求里的文件名是原样的「销售日报.xlsx」。第 2 行「群里显示的文件名」是程序自己打印的变量，不是服务器返回的：服务器的返回只有 errcode 和 errmsg。⚠ 真实企业的成功输出和群里的显示效果未实机验证。

### 拆解

和第 25 章相比，变化只有下面几处：

| 代码 | 作用 |
|---|---|
| `string fileName = "销售日报.xlsx";` | 读文件和写 filename 用同一个变量。filename 就是群里显示的文件名 |
| `type=file` | Excel、PDF、Word 都是普通文件，用 `file` |
| `msgtype = "file"` + `file = new { media_id = mediaId }` | 发文件消息。匿名对象的属性名 `file` 和 C# 里常见的变量名一样，但这里它只是 JSON 字段名，和前面的变量 `file`（`ByteArrayContent`）互不影响 |
| `using System.Text;` | `Encoding.UTF8` 在这个命名空间里 |
| `form.HeaderEncodingSelector = (_, _) => Encoding.UTF8;` | 本章的第三个新概念，下面细讲 |

### 中文文件名：HeaderEncodingSelector

HTTP 头原本只允许 ASCII 字符（英文字母、数字、符号）。.NET 写 multipart 各部分的头时，默认也按 ASCII 写。文件名里有汉字时会出现两种情况，都在模拟接口上实测过：

![中文文件名写进请求后变成什么](images/ch26-02-中文文件名的三种写法.png)

| 写法 | 模拟接口收到的 filename | 说明 |
|---|---|---|
| A：`form.Add(content, "media", fileName)`（第 24 章第 1 步的写法） | `"=?utf-8?B?6ZSA5ZSu5pel5oqlLnhsc3g=?="`，另加 `filename*=utf-8''%E9%94%80…` | .NET 把汉字编码成 RFC 2047 格式（邮件头里写非英文字符的老办法，`=?utf-8?B?` 后面是文件名的 UTF-8 字节转成的 Base64），再加一个 `filename*`（另一种标准写法，`%E9%94%80` 这样的是 UTF-8 字节的百分号编码）。服务器要认识这两种写法才能还原 |
| B：整行自己写，不设 `HeaderEncodingSelector` | `"????.xlsx"` | 汉字在发出前就被换成了问号，服务器没有办法还原 |
| C：整行自己写 + `HeaderEncodingSelector` 返回 UTF-8 | `"销售日报.xlsx"` | 汉字按 UTF-8 原样写进去，和文档示例的格式一致 |

`HeaderEncodingSelector` 是 `MultipartFormDataContent` 的一个属性（.NET 5 起有），类型是一个函数：.NET 每写一个头就问它一次「这个头用什么编码写」。`(_, _) => Encoding.UTF8` 的意思是「不管哪个头，都用 UTF-8」。两个 `_` 是头名和所属的部分，这里用不到。

本书用写法 C。真实服务器对写法 A 显示成什么，⚠ 未实测；微信开放社区里有开发者反映上传后发文件消息，中文文件名显示乱码（例如[这个问题](https://developers.weixin.qq.com/community/personal/oCJUsw1XZvwYQ5hRyZJsrhXEXuDk/answer)，内容已转述），写法 C 发出的字节和文档示例一样是原样文字，是最不容易出问题的写法。写法 C 在真实企业里的显示效果 ⚠ 未实机验证，第一次用真实企业运行时，到手机上看一眼文件名。

用 SQL Server 对照：这和往 `varchar` 列插中文差不多。列的排序规则不支持中文时，插进去的汉字变成 `?`，再也读不回来（写法 B）；改用 `nvarchar` 或 UTF-8 排序规则，汉字才原样保存（写法 C）。

## 26.4 第 2 步：保密消息

### safe = 1 有什么效果

**白话定义**：保密消息（safe message）是请求体里 `safe = 1` 的消息，企业微信对它加上限制，减少内容被转发出去。

![普通文件消息和保密文件消息](images/ch26-01-普通文件和保密文件.png)

官方文档对效果的说明分两处，写法不一样：

| 文档 | 对 safe 的说明（内容已转述） |
|---|---|
| [应用推送消息](https://developer.work.weixin.qq.com/document/path/90248)（本章的 `appchat/send`） | 是否是保密消息，0 否、1 是，默认 0；文件消息另列出支持的 14 种格式 |
| [发送应用消息](https://developer.work.weixin.qq.com/document/path/90236)（`message/send`，发给个人的应用消息） | 0 表示可对外分享，1 表示**不能分享且内容显示水印**；mpnews 还有一个 2，表示仅限在企业内分享 |

群聊会话的文档没有写保密消息在群里具体是什么样子。「不能分享、显示水印」是发送应用消息文档的说明，在群里是否完全一样（能不能转发给同事、能不能下载、水印显示什么内容）⚠ 未核实、⚠ 未实机验证。另外，保密消息挡不住用另一部手机拍照，敏感内容的保护不能只靠它。

### 代码

把 `价格表.xlsx` 复制到项目文件夹。`Program.cs` 整个替换成：

```csharp
// Ch26Demo\Program.cs（第 2 步：把「价格表.xlsx」作为保密消息发出，发之前检查格式）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

// ① 保密消息只支持这 14 种格式（官方文档 90248 文件消息的 safe 说明）。不在表里就不发
string[] safeTypes = { ".txt", ".pdf", ".doc", ".docx", ".ppt", ".pptx", ".xls", ".xlsx", ".xml", ".jpg", ".jpeg", ".png", ".bmp", ".gif" };
string fileName = "价格表.xlsx";
string ext = Path.GetExtension(fileName).ToLowerInvariant();
if (!safeTypes.Contains(ext)) { Console.WriteLine($"{fileName} 是 {ext} 格式，不能作为保密消息发送"); return; }

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ② 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ③ 上传，和第 1 步一样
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
if ((int)upJson!["errcode"]! != 0) { Console.WriteLine("上传失败：" + upJson.ToJsonString()); return; }
string mediaId = (string)upJson["media_id"]!;

// ④ 和第 1 步只差一个字段：safe = 1。safe 和 file 同级，不在 file 里面
var sendResp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "file",
    file = new { media_id = mediaId },
    safe = 1,
}, json);
var sendJson = await sendResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)sendJson!["errcode"]! != 0) { Console.WriteLine("发送失败：" + sendJson.ToJsonString()); return; }
Console.WriteLine($"{fileName} 已作为保密消息发到 proj2026");
```

### 运行结果（模拟接口实测）

```
价格表.xlsx 已作为保密消息发到 proj2026
```

模拟接口收到的发送请求（`SHOWMOCK=1` 实测）：

```
POST /cgi-bin/appchat/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"chatid":"proj2026","msgtype":"file","file":{"media_id":"MOCK_MEDIA_0001_3a8asd892asd8asd"},"safe":1}
```

`"safe":1` 和 `"file"` 是同一层的字段。⚠ 真实企业的成功输出和群里的保密效果未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `string[] safeTypes = { ".txt", … ".gif" };` | 文档列出的 14 种格式。扩展名带点，因为 `Path.GetExtension` 返回的是 `.xlsx` |
| `Path.GetExtension(fileName).ToLowerInvariant()` | 取扩展名并转小写，`价格表.XLSX` 也能通过 |
| `safeTypes.Contains(ext)` | 数组的 `Contains` 来自 LINQ（`System.Linq`，.NET 默认的全局 using 里已经有了） |
| 检查放在取 token 之前 | 格式不对就什么请求都不发，和第 25 章练习 1 一样 |
| `safe = 1` | 唯一和第 1 步不同的请求字段 |

怎样决定一个文件用不用保密消息：

```mermaid
graph TB
    A{"文件内容敏感吗？<br/>价格、合同、工资"} -- 不敏感 --> B["safe = 0<br/>普通文件消息"]
    A -- 敏感 --> C{"扩展名在<br/>14 种格式里吗"}
    C -- 在 --> D["safe = 1<br/>保密消息"]
    C -- 不在 --> E["不发<br/>先转成 pdf 或 xlsx"]
```

敏感文件格式不支持时，宁可不发，也不要退回成普通文件发出去：那等于把价格表以可以转发的方式发了出去。

## 26.5 改坏一处试试

### 改坏 1：保密消息发了不支持的格式

把第 2 步的文件名改成压缩包（并准备一个 `价格表.zip`，配套代码里有）：

```csharp
string fileName = "价格表.zip";
```

运行结果（模拟接口实测）：

```
价格表.zip 是 .zip 格式，不能作为保密消息发送
```

本地检查拦住了，没有发出任何请求。再把检查那一行（`if (!safeTypes.Contains(ext)) …`）也删掉，看看接口本身怎么回答：

```
价格表.zip 已作为保密消息发到 proj2026
```

模拟接口没有检查 safe 和文件格式的对应关系，照样返回成功。真实服务器对「safe=1 + zip 文件」是报错还是当普通文件发出，文档没写，⚠ 未核实、⚠ 未实测（需要真实企业）。正因为不知道服务器会怎样，才要在程序里自己先检查。

### 改坏 2：去掉 HeaderEncodingSelector

把第 1 步的这一行删掉：

```csharp
form.HeaderEncodingSelector = (_, _) => Encoding.UTF8;
```

运行结果（模拟接口实测）：

```
① 上传成功，销售日报.xlsx（1648 字节），media_id：MOCK_MEDIA_0001_3a8asd892asd8asd
② 文件已发到 proj2026，群里显示的文件名：销售日报.xlsx
```

程序的输出看不出任何问题，返回也是成功。看模拟接口收到的请求才发现：

```
Content-Disposition: form-data; name="media"; filename="????.xlsx"; filelength=1648
```

四个汉字变成了四个问号。这是最难发现的一类错误：**程序说成功，群里显示的文件名却是 `????.xlsx`**（真实客户端上的样子 ⚠ 未实机验证）。程序最后一行打印的是变量 `fileName`，不是服务器收到的内容，所以也看不出来。

### 改坏 3：换回第 24 章第 1 步的简单写法

把第 1 步的 `form.Add(file);` 改成第 24 章第 1 步的写法（`HeaderEncodingSelector` 那一行保留）：

```csharp
form.Add(new ByteArrayContent(bytes), "media", fileName);
```

运行结果和改坏 2 一样显示成功。模拟接口收到的头：

```
Content-Disposition: form-data; name=media; filename="=?utf-8?B?6ZSA5ZSu5pel5oqlLnhsc3g=?="; filename*=utf-8''%E9%94%80%E5%94%AE%E6%97%A5%E6%8A%A5.xlsx
```

`form.Add` 带文件名的重载会自己生成 Content-Disposition，遇到汉字就编码成 RFC 2047 和 `filename*` 两种形式，`HeaderEncodingSelector` 管不到它。模拟接口照原文记下了 `=?utf-8?B?…?=` 这串字符。真实服务器会不会把它还原成「销售日报.xlsx」，⚠ 未实测。

## 26.6 出错了怎么办

| errcode | 含义 | 哪一步 | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|---|
| 40014 | 不合法的 access_token | 上传或发送 | token 不对 | 重新调 `gettoken` | ✅ 真实服务器 |
| 41001 | 缺少 access_token 参数 | 上传或发送 | 地址里没有 `access_token=` | 检查地址 | ✅ 真实服务器 |
| 40005、40006、44001 | type 不对、文件太小、没有 media 部分 | 上传 | 见第 24 章 24.5 | 见第 24 章 | 模拟接口；⚠ 真实服务器未实测 |
| 45001 | 多媒体文件大小超过限制 | 上传 | 文件超过 20MB | 拆分文件，或改发链接 | ⚠ 未实测 |
| 40007 | 不合法的 media_id 参数 | 发送 | media_id 写错、过期 | 用刚上传返回的 media_id（第 25 章） | 模拟接口（第 25 章）；⚠ 真实服务器未实测 |
| 40035 | 不合法的参数 | 发送 | msgtype 写 file，内容字段却不叫 file | 字段名和 msgtype 一致 | 模拟接口（第 25 章同类）；⚠ 真实服务器未实测 |
| （没有错误码） | 群里文件名是问号或乱码 | 上传 | 中文 filename 没按 UTF-8 写（26.5 改坏 2、3） | 用 26.3 的写法 C | 模拟接口收到的头实测；群里显示 ⚠ 未实机验证 |
| ⚠ 未核实 | 保密消息发了不支持的格式 | 发送 | 不在 14 种格式里 | 本地先检查扩展名 | ⚠ 未实测 |

✅ 的两行是在沙箱里对真实服务器实测的。用 curl 带假 token 发保密文件消息。请求体按 26.2 的格式、`safe` 改成 1，存成当前目录下的 `file.json`，`-d @file.json` 表示从这个文件读请求体：

```
$ curl -s -X POST -H "Content-Type: application/json" -d @file.json "https://qyapi.weixin.qq.com/cgi-bin/appchat/send?access_token=abc123"
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797455207183703894135984], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
```

带假 token 上传中文名的 Excel：

```
$ curl -s -F "media=@价格表.xlsx" "https://qyapi.weixin.qq.com/cgi-bin/media/upload?access_token=abc123&type=file"
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797455549614673123524370], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
```

不带 access_token 时两个接口都回 41001（第 24、25 章实测）。把第 2 步的程序改成跳过 gettoken、用假 token 连真实服务器，输出 `上传失败：{"errcode":40014,…}`。

错误码的含义依据官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)（内容已转述）。

---

## 🧱 类比

| 发文件 | 你熟悉的做法 |
|---|---|
| 群里显示的文件名由上传时的 filename 决定 | WebForm 下载文件时 `Response.AddHeader("Content-Disposition", "attachment; filename=…")`：浏览器保存的文件名由这个头决定，和服务器磁盘上的文件名无关 |
| 中文 filename 变成问号 | 往 `varchar` 列插中文，排序规则不支持就变成 `?`，再也读不回来 |
| 保密消息 | 公司打印机的「水印打印」：打出来的纸上带着打印人的名字，减少乱传，但挡不住拍照 |

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 群里的文件名是 `????.xlsx` 或一串 `=?utf-8?B?…`（⚠ 真实客户端的样子未实机验证） | 中文 filename 没按 UTF-8 原样写 | 整行自己写 Content-Disposition，并设 `HeaderEncodingSelector`（26.3） |
| 程序显示成功，但不确定文件名对不对 | 程序打印的是自己的变量，服务器不返回文件名 | 第一次在真实企业运行时，到手机上看一眼 |
| `safe = 1` 写进了 `file = new { media_id = …, safe = 1 }` 里面 | safe 和 file 同级 | 写在外层匿名对象里（26.4 的代码） |
| CSV 日报用保密消息发 | csv 不在 14 种格式里 | 改成 xlsx，或者不用保密 |
| 以为保密消息能防止一切外传 | 文档说的是不能分享、显示水印，挡不住拍照 | 真正敏感的内容不要进群 |
| 文件名里有双引号 `"` | 双引号会提前结束 `filename="…"` | 文件名里不要用双引号；需要时先把它替换掉 |

## 🎯 动手练习

### 练习 1：每天发一份日报 Excel

报表系统每天在同一个位置生成 `销售日报.xlsx`（文件名不带日期）。写一个程序把它发到销售部通知群 notice01，群里显示的文件名要带当天日期，例如 `销售日报-2026-12-16.xlsx`。

**验收标准**：

- 磁盘上的文件不改名、不复制；
- 输出 `已发到 notice01，群里显示的文件名：销售日报-当天日期.xlsx`；
- 用 `SHOWMOCK=1` 能看到上传请求里 `filename="销售日报-…xlsx"` 是原样的中文。

### 练习 2：只对价格类文件用保密消息

一次处理三个文件：`销售日报.xlsx`、`价格表.xlsx`、`价格表.zip`，都发到 proj2026。文件名含「价格」的用保密消息，其他用普通文件消息；价格类文件格式不支持保密消息时跳过，不能当普通文件发出去。

**验收标准**：输出三行：

```
销售日报.xlsx：已发送，普通文件消息
价格表.xlsx：已发送，保密消息
价格表.zip：价格类文件，但 .zip 不支持保密消息，跳过
```

卡住了看文末参考答案。

## 📌 一句话总结

文件名由上传时的 filename 决定，中文要按 UTF-8 写；保密消息加 safe=1，只支持 14 种格式。

## 下一章

图片和文件之外，还有语音和视频。第 27 章 [发语音和视频](ch27-send-voice-video.md) 沿用同样的上传流程，只讲不同的地方：语音只支持 AMR、60 秒以内，视频可以带标题和描述。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：读文件用磁盘上的名字 `diskFile`，写 filename 用要显示的名字 `showName`。两者分开，磁盘上什么都不用动。`DateTime.Today:yyyy-MM-dd` 在插值字符串里直接格式化日期。

```csharp
// Ch26Demo\Program.cs（练习 1 参考答案：每天发一份日报，群里显示的文件名带上当天日期）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 磁盘上的文件名不变，上传时的 filename 换成带日期的名字。群里显示的是 filename
string diskFile = "销售日报.xlsx";
string showName = $"销售日报-{DateTime.Today:yyyy-MM-dd}.xlsx";
byte[] bytes = File.ReadAllBytes(diskFile);

var file = new ByteArrayContent(bytes);
file.Headers.TryAddWithoutValidation("Content-Disposition",
    $"form-data; name=\"media\"; filename=\"{showName}\"; filelength={bytes.Length}");
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.HeaderEncodingSelector = (_, _) => Encoding.UTF8;
form.Add(file);

var upResp = await http.PostAsync($"media/upload?access_token={token}&type=file", form);
var upJson = await upResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)upJson!["errcode"]! != 0) { Console.WriteLine("上传失败：" + upJson.ToJsonString()); return; }

// ③ 发到销售部通知群
var sendResp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "notice01",
    msgtype = "file",
    file = new { media_id = (string)upJson["media_id"]! },
}, json);
var sendJson = await sendResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)sendJson!["errcode"]! != 0) { Console.WriteLine("发送失败：" + sendJson.ToJsonString()); return; }
Console.WriteLine($"已发到 notice01，群里显示的文件名：{showName}");
```

模拟接口实测输出（沙箱的日期是 2026-12-16）：

```
已发到 notice01，群里显示的文件名：销售日报-2026-12-16.xlsx
```

`SHOWMOCK=1` 看到的上传头：

```
Content-Disposition: form-data; name="media"; filename="销售日报-2026-12-16.xlsx"; filelength=1648
```

要每天自动运行，第 31 章讲怎样用 Windows 任务计划程序定时启动它。

### 练习 2 参考答案

思路：循环里先算 safe，再检查格式，格式不行就 `continue`，在上传之前跳过，不浪费一次上传。匿名对象里只写 `safe,`，属性名自动取变量名 `safe`，和写 `safe = safe` 一样。每个文件都新建一个 `MultipartFormDataContent`：一个 form 发过一次就不要再拿去发第二次。

```csharp
// Ch26Demo\Program.cs（练习 2 参考答案：文件名含「价格」的用保密消息，其他的用普通文件消息）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

string[] safeTypes = { ".txt", ".pdf", ".doc", ".docx", ".ppt", ".pptx", ".xls", ".xlsx", ".xml", ".jpg", ".jpeg", ".png", ".bmp", ".gif" };
string[] files = { "销售日报.xlsx", "价格表.xlsx", "价格表.zip" };

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

foreach (string fileName in files)
{
    // ② 先决定 safe。价格类文件必须保密；格式不支持保密的价格文件宁可不发，也不当普通文件发出去
    int safe = fileName.Contains("价格") ? 1 : 0;
    string ext = Path.GetExtension(fileName).ToLowerInvariant();
    if (safe == 1 && !safeTypes.Contains(ext)) { Console.WriteLine($"{fileName}：价格类文件，但 {ext} 不支持保密消息，跳过"); continue; }

    // ③ 上传（第 1 步的写法）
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
    if ((int)upJson!["errcode"]! != 0) { Console.WriteLine($"{fileName}：上传失败 {upJson.ToJsonString()}"); continue; }

    // ④ 发送，safe 用上面算出来的值
    var sendResp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
    {
        chatid = "proj2026",
        msgtype = "file",
        file = new { media_id = (string)upJson["media_id"]! },
        safe,
    }, json);
    var sendJson = await sendResp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)sendJson!["errcode"]! != 0) { Console.WriteLine($"{fileName}：发送失败 {sendJson.ToJsonString()}"); continue; }
    Console.WriteLine($"{fileName}：已发送，{(safe == 1 ? "保密消息" : "普通文件消息")}");
}
```

把三个文件都复制到项目文件夹后运行。模拟接口实测输出：

```
销售日报.xlsx：已发送，普通文件消息
价格表.xlsx：已发送，保密消息
价格表.zip：价格类文件，但 .zip 不支持保密消息，跳过
```

模拟接口收到 2 次上传、2 次发送：`价格表.zip` 没有被上传。两次发送的请求体里分别是 `"safe":0` 和 `"safe":1`。
