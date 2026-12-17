# 第 19 章 上传文件取得 media_id

> 返回 [目录](../README.md)

## 这一章解决什么问题

第 15–18 章发的文本、markdown、卡片、图文，内容都直接写在 `message/send` 的 JSON 里。图文消息的图片也只是一个网址，企业微信自己去下载。

接下来几章要发**图片、文件、语音、视频**：报表截图、价格表 PDF、一段语音通知。这些东西是一个个文件，JSON 里装不下。企业微信的办法是分两步：先用 `media/upload`（上传临时素材）把文件交给企业微信，换回一个编号 `media_id`；发消息时只写这个编号。

这一章只做第一步：上传一张 PNG 图片和一个 txt 文件，拿到 media_id。第 20 章用它发图片，第 21 章发文件，第 22 章发语音和视频，第 23 章做 mpnews 的封面。

## 开始之前

- 前面几章你已经会了：
  - 第 5–7 章：取 access_token，读 `JsonNode`，先看 errcode；
  - 第 18 章：图片在公网上时，图文消息的 `picurl` 写网址就行。这一章讲另一条路：文件在你电脑上，先上传。
- 准备两个文件，放进项目文件夹（和 `Program.cs` 同一层）：
  - `sales-chart.png`：任意一张 PNG 截图改名即可。本书配套代码 `code/ch19/Step1-UploadImage/` 里有一张 292 字节的柱状图；
  - `price-notice.txt`：随便写几行字，存成 UTF-8。配套代码 `code/ch19/Step2-UploadFile/` 里有一个 138 字节的。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK，「通知助手」的企业 ID 和 Secret（第 2 章）。上传不需要 AgentId。
- 本章预计用时：60 分钟。

本章的新概念有三个：**临时素材**（上传后 3 天内有效的文件）、**media_id**（临时素材的编号）、**multipart/form-data**（浏览器上传文件时用的请求格式）。

---

## 19.1 为什么要先上传

**白话定义**：`media/upload` 把一个文件传到企业微信，企业微信把它存成**临时素材**（temporary media），返回编号 `media_id`。发消息时，消息里只写 media_id，企业微信按编号找到文件，推给接收人。

![图片、文件要分两步：先上传换 media_id，再拿 media_id 去发消息](images/ch19-01-先上传再发送.png)

为什么不把文件直接放进 `message/send` 的 JSON 里？

| 原因 | 说明 |
|---|---|
| JSON 只能装文字 | 文件是字节。硬塞进 JSON 只能先转成 Base64（把字节写成字母数字的办法），体积变大三分之一，企业微信也不收这种写法（19.5 改坏 3 后面的说明） |
| 一个文件可以发多次 | 同一份价格表发给销售部和华东区，只上传一次，两次发送写同一个 media_id |
| 上传和发送分开出错 | 文件太大、type 不对，在上传这一步报错；发送这一步只管接收人和消息类型。出错时容易判断是哪一步 |

**media_id 3 天有效**。官方文档写明：素材上传得到的 media_id 只在三天内有效；同一企业内的应用之间可以共享。所以本书的做法是**上传完马上发送，两步写在同一个程序里**，不要把 media_id 存进数据库留着下周用。

**用在什么场景**：

| 场景 | 上传时的 type | 在哪一章发送 |
|---|---|---|
| 把报表截图发给经理 | `image` | 第 20 章 |
| 发价格表 PDF、日报 Excel、工资条 | `file` | 第 21 章 |
| 发一段语音通知 | `voice` | 第 22 章 |
| 发一段产品演示视频 | `video` | 第 22 章 |
| mpnews 图文的封面图 | `image` | 第 23 章 |

**什么时候不该用**：

| 情况 | 更合适的做法 |
|---|---|
| 图片已经在公网能访问的网站上，只想配一段说明 | 第 18 章图文消息，`picurl` 写网址，不用上传 |
| 想把文件长期放在企业微信里，过几周再发 | 临时素材 3 天后失效。每次发送前重新上传 |
| 文件超过 20MB | 上传接口不收（19.2）。放到公司文件服务器或微盘，发一个链接（第 15 章文本或第 17 章卡片） |

## 19.2 接口原始格式

### 请求

```
POST https://qyapi.weixin.qq.com/cgi-bin/media/upload?access_token=ACCESS_TOKEN&type=TYPE
```

| 参数 | 位置 | 必填 | 说明 |
|---|---|---|---|
| access_token | 地址 | 是 | 调用凭证（第 5 章） |
| type | 地址 | 是 | 素材类型：`image` 图片、`voice` 语音、`video` 视频、`file` 普通文件 |
| media | 请求体（multipart） | 是 | 文件那一部分的名字（官方叫「文件标识名」）必须是 `media`；这一部分的头里应包含 `filename`、`filelength`、`content-type` |

三点要注意：

- **type 在地址上**，不在请求体里；
- 请求体**不是 JSON**，是 `multipart/form-data`（多部分表单数据）。网页上 `<input type="file">` 提交文件时浏览器用的就是这种格式。你在 WebForm 里用过：放 `FileUpload` 控件的表单要设 `enctype="multipart/form-data"`，服务器端用 `Request.Files` 取文件。现在方向反过来，你的程序是「浏览器」，企业微信是服务器；
- `filename` 不只是个摆设。官方文档写明：用这个 media_id 发消息时，**显示的文件名由 filename 决定**。第 21 章发文件时会用到。

官方文档的请求示例（格式摘录）：

```
POST https://qyapi.weixin.qq.com/cgi-bin/media/upload?access_token=accesstoken001&type=file HTTP/1.1
Content-Type: multipart/form-data; boundary=-------------------------acebdf13572468
Content-Length: 220

---------------------------acebdf13572468
Content-Disposition: form-data; name="media";filename="wework.txt"; filelength=6
Content-Type: application/octet-stream

mytext
---------------------------acebdf13572468--
```

**上传的文件有什么限制**：

![四种 type 的限制，以及 media_id 只管 3 天](images/ch19-03-四种type和3天有效.png)

| type | 大小上限 | 格式 |
|---|---|---|
| 所有类型 | 必须**大于 5 个字节** | |
| image | 10MB | JPG、PNG |
| voice | 2MB，播放长度不超过 60 秒 | 只支持 AMR |
| video | 10MB | MP4 |
| file | 20MB | 不限 |

全局错误码文档里 45001 的说明写的是「图片不可超过 5M；音频不可超过 5M」，和上传文档的 10MB、2MB 不一致。本书以 [上传临时素材](https://developer.work.weixin.qq.com/document/path/90253) 文档为准，它是这个接口专门的文档；全局错误码帮助里的 5M 为什么和它不同 ⚠ 未核实。截图一般只有几百 KB，碰不到这个上限；大图先压缩到 5MB 以内最稳妥。

### 返回

```json
{
  "errcode": 0,
  "errmsg": "",
  "type": "image",
  "media_id": "1G6nrLmr5EC3MMb_-zK1dDdzmd0p7cNliYu9V5w7o8K0",
  "created_at": "1380000000"
}
```

| 字段 | 类型 | 说明 |
|---|---|---|
| errcode | 数字 | 0 表示成功 |
| errmsg | 字符串 | 文档示例里成功时是**空字符串**，不是 `message/send` 的 `ok`。只判断 errcode |
| type | 字符串 | 和请求的 type 一样 |
| media_id | 字符串 | 文件的编号，**3 天内有效** |
| created_at | 字符串 | 上传时间的 Unix 时间戳（从 1970-01-01 UTC 起的秒数）。文档示例里带引号，是字符串 |

格式依据官方文档 [上传临时素材](https://developer.work.weixin.qq.com/document/path/90253)（内容已转述）。

整个流程：

```mermaid
graph TB
    A["读文件<br/>ReadAllBytes 或 OpenRead"] --> B["装进 ByteArrayContent<br/>或 StreamContent"]
    B --> C["放进 MultipartFormDataContent<br/>名字 media、带文件名"]
    C --> D["PostAsync media/upload<br/>地址带 type"]
    D --> E{"errcode 是 0？"}
    E -- 是 --> F["记下 media_id<br/>马上交给 message/send"]
    E -- 否 --> G["打印整个返回<br/>查 19.6 错误码表"]
```

## 19.3 第 1 步：上传一张图片

### 建项目

```
PS D:\wecom-msg> dotnet new console -n Ch19Demo
PS D:\wecom-msg> cd Ch19Demo
```

把 `sales-chart.png` 复制到 `D:\wecom-msg\Ch19Demo\`。

### 代码

`Program.cs` 整个替换成：

```csharp
// Ch19Demo\Program.cs（第 1 步：上传一张图片，取得 media_id）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 输出含中文的 JSON 时不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 把图片读成字节。sales-chart.png 放在项目文件夹里，和 Program.cs 在同一层
byte[] bytes = File.ReadAllBytes("sales-chart.png");
Console.WriteLine($"文件 sales-chart.png，{bytes.Length} 字节");

// ③ 请求体是 multipart/form-data：放一个文件部分，名字必须叫 media，再带上文件名
using var form = new MultipartFormDataContent();
form.Add(new ByteArrayContent(bytes), "media", "sales-chart.png");

// ④ type=image 写在地址上；发 form 用 PostAsync，不是 PostAsJsonAsync
var resp = await http.PostAsync($"media/upload?access_token={token}&type=image", form);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString(json));

// ⑤ 成功时 errmsg 是空字符串，不是 ok，所以只看 errcode
if ((int)result["errcode"]! != 0) return;
Console.WriteLine($"上传成功，media_id：{result["media_id"]}（3 天内有效）");
```

### 运行

```
PS D:\wecom-msg\Ch19Demo> dotnet run
```

一定要在项目文件夹里运行。程序用相对路径 `"sales-chart.png"` 读文件，相对的是**当前目录**；`dotnet run` 的当前目录就是你执行命令的文件夹。

### 运行结果（模拟接口实测）

```
文件 sales-chart.png，292 字节
{"errcode":0,"errmsg":"","type":"image","media_id":"MOCK_MEDIA_0001_3a8asd892asd8asd","created_at":"1797465707"}
上传成功，media_id：MOCK_MEDIA_0001_3a8asd892asd8asd（3 天内有效）
```

模拟接口的 media_id 是固定格式的假编号，真实的 media_id 是一长串随机字符（见 19.2 的文档示例）。`created_at` 是运行那一刻的时间。⚠ 真实企业的成功输出未实机验证。

连真实服务器运行（`corpId` 还是示例值时）在取 token 这一步停下（✅ 真实服务器）：

```
{"errcode":40013,"errmsg":"invalid corpid, hint: [1797465755496743996874567], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

### 拆解

| 代码 | 作用 |
|---|---|
| 没有 `agentId` | 上传接口不需要 AgentId。media_id 属于企业，同一企业的应用之间可以共享 |
| `File.ReadAllBytes("sales-chart.png")` | 把文件读成 `byte[]`。上传的是字节，不是字符串 |
| `new MultipartFormDataContent()` | multipart 请求体的「容器」。分隔线、空行、结束线都由它生成 |
| `new ByteArrayContent(bytes)` | 把字节包成一个 `HttpContent`，作为容器里的一部分 |
| `form.Add(…, "media", "sales-chart.png")` | 第 2 个参数是这一部分的名字，**必须写 `media`**；第 3 个参数是文件名 filename |
| `type=image` 写在地址上 | type 是地址参数 |
| `http.PostAsync(…, form)` | 发 `HttpContent` 用 `PostAsync`。`PostAsJsonAsync` 会把参数序列化成 JSON，这里不能用 |
| `Console.WriteLine(result!.ToJsonString(json))` | 先把整个返回打印出来，让你看到成功时 errmsg 是空字符串 |
| `if ((int)result["errcode"]! != 0) return;` | 只认 errcode（第 7 章）。如果写成 `errmsg == "ok"`，上传成功也会被当成失败 |

## 19.4 第 2 步：用流上传普通文件，头照文档写

### 第 1 步实际发出了什么

用模拟接口记录第 1 步发出的请求（`SHOWMOCK=1` 实测，PNG 的二进制部分省略；请求头是在发送前加一行 `Console.WriteLine(form.Headers.ContentType)` 打印的）：

```
Content-Type: multipart/form-data; boundary="59191a68-d262-4b12-8fe6-2ce6046493a6"

--9a51e262-598f-4450-9f62-6c7fef2d946a
Content-Disposition: form-data; name=media; filename=sales-chart.png; filename*=utf-8''sales-chart.png

（PNG 文件的 292 个字节，打印出来是乱码，省略）
--9a51e262-598f-4450-9f62-6c7fef2d946a--
```

两行的分隔线编号不同，是因为它们来自两次运行；同一次运行里请求头和请求体用的是同一个编号。和 19.2 的文档示例对比，.NET 默认的写法有几处不一样：

| 位置 | 文档示例 | .NET 默认（实测） |
|---|---|---|
| 请求头里的 boundary | 没有引号 | 带双引号 |
| 文件部分的名字 | `name="media"`，带引号 | `name=media`，没有引号 |
| 文件名 | `filename="wework.txt"` | `filename=sales-chart.png; filename*=utf-8''sales-chart.png`，多一个 `filename*` |
| 文件长度 | `filelength=6` | 没有 |
| 文件部分的 Content-Type | `application/octet-stream` | 没有 |

这些差别在 HTTP 标准里都是合法写法，模拟接口两种都接受。真实服务器对 .NET 默认格式是否一样接受，需要真实企业才能验证（⚠ 未实测）。最稳妥的做法是**照文档示例写**，第 2 步就这样做。第 20–23 章都用第 2 步的写法。

### 代码

把 `price-notice.txt` 复制到项目文件夹，`Program.cs` 整个替换成：

```csharp
// Ch19Demo\Program.cs（第 2 步：用 StreamContent 上传普通文件，各个头照官方文档的示例写）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 输出含中文的 JSON 时不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 文件不整个读进内存，用流边读边发；大文件（最大 20MB）也不占太多内存
string fileName = "price-notice.txt";
using var stream = File.OpenRead(fileName);
var file = new StreamContent(stream);

// ③ 文件部分的头：Content-Disposition 整行自己写，和文档示例一样带 name、filename、filelength
file.Headers.TryAddWithoutValidation("Content-Disposition",
    $"form-data; name=\"media\"; filename=\"{fileName}\"; filelength={stream.Length}");
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

// ④ 分隔线自己定，请求头里的 boundary 不加引号，和文档示例一样
string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.Add(file);

// ⑤ 发之前看看请求头和文件部分的头
Console.WriteLine($"Content-Type: {form.Headers.ContentType}");
Console.Write(file.Headers);
Console.WriteLine($"（文件内容 {stream.Length} 字节）");

// ⑥ Excel、PDF、Word、txt 都属于普通文件，type=file
var resp = await http.PostAsync($"media/upload?access_token={token}&type=file", form);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString(json));
if ((int)result["errcode"]! != 0) return;
Console.WriteLine($"上传成功，media_id：{result["media_id"]}（3 天内有效）");
```

### 运行结果（模拟接口实测）

```
Content-Type: multipart/form-data; boundary=----WeComBoundary8df5bd0f44c642a
Content-Disposition: form-data; name="media"; filename="price-notice.txt"; filelength=138
Content-Type: application/octet-stream
（文件内容 138 字节）
{"errcode":0,"errmsg":"","type":"file","media_id":"MOCK_MEDIA_0001_3a8asd892asd8asd","created_at":"1797465712"}
上传成功，media_id：MOCK_MEDIA_0001_3a8asd892asd8asd（3 天内有效）
```

模拟接口收到的完整请求体（`SHOWMOCK=1` 实测，txt 是文字，可以完整打印）：

```
------WeComBoundary8df5bd0f44c642a
Content-Disposition: form-data; name="media"; filename="price-notice.txt"; filelength=138
Content-Type: application/octet-stream

2027 年产品价格调整通知
自 2027-01-01 起，A 系列产品单价上调 5%，B 系列不变。
详情请咨询销售部张三。

------WeComBoundary8df5bd0f44c642a--
```

现在每个头都和文档示例的格式一致了。分隔线里的十六进制数字每次运行都不一样。

![第 2 步实际发出的请求（模拟接口实测记录）](images/ch19-02-multipart请求体结构.png)

### 拆解

| 代码 | 作用 |
|---|---|
| `File.OpenRead(fileName)` + `new StreamContent(stream)` | 不把文件整个读进内存，发送时边读边发。20MB 的文件用 `ReadAllBytes` 也行，但流的写法更省内存 |
| `using var stream` | 程序结束时关闭文件 |
| `stream.Length` | 文件的字节数，写进 `filelength`。`FileStream` 能直接告诉你长度 |
| `TryAddWithoutValidation("Content-Disposition", $"form-data; name=\"media\"; …")` | 把 Content-Disposition 整行按文档的样子写出来。`TryAddWithoutValidation` 表示「原样加上，不按 .NET 的规则改写」 |
| `new MediaTypeHeaderValue("application/octet-stream")` | 文件部分的 Content-Type，意思是「一串字节，不说明是什么格式」，和文档示例一样 |
| `new MultipartFormDataContent(boundary)` | 分隔线自己定。`DateTime.Now.Ticks` 转十六进制，每次不同，也不会碰巧出现在文件内容里 |
| `form.Headers.ContentType = MediaTypeHeaderValue.Parse(…)` | 重写请求头，去掉 .NET 默认加在 boundary 两边的引号。写进请求体的分隔线和这里是同一个字符串 |
| `form.Add(file)` | 名字已经写在 Content-Disposition 里了，`Add` 不再传名字 |
| `type=file` | txt、Excel、PDF、Word、压缩包都是普通文件 |

**两种装文件的类怎样选**：

| 类 | 怎样用 | 适合 |
|---|---|---|
| `ByteArrayContent` | 先 `File.ReadAllBytes` 读成 `byte[]` | 小文件；内容是程序刚生成的（比如内存里画好的图） |
| `StreamContent` | 传一个 `Stream`，发送时才读 | 大文件；从数据库 `varbinary(max)` 用 `SqlDataReader.GetStream` 读出的文件 |

文件名是中文时（比如「价格调整通知.txt」），`filename="…"` 里直接写中文能不能被企业微信正确识别，⚠ 未核实。第 21 章发文件时专门讲文件名。

用 SQL Server 对照：multipart 请求体像 `BULK INSERT` 用的「格式文件 + 数据文件」。格式部分（分隔线、各部分的头）说明「数据从哪里开始、到哪里结束、叫什么」，数据本身原样放着，不做转换。

## 19.5 改坏一处试试

都在第 1 步的代码上改。

### 改坏 1：type 写成扩展名

把地址里的 `type=image` 改成 `type=png`：

```csharp
var resp = await http.PostAsync($"media/upload?access_token={token}&type=png", form);
```

运行结果（模拟接口实测）：

```
文件 sales-chart.png，292 字节
{"errcode":40005,"errmsg":"invalid file type, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40005"}
```

type 只有 `image`、`voice`、`video`、`file` 四种，说的是「素材的用途类别」，不是扩展名。PNG、JPG 填 `image`；Excel、PDF、Word、txt 都填 `file`。40005 在全局错误码里是「不合法的 type 参数」。⚠ 真实服务器返回的错误码未实测：用 curl 带假 token、`type=png` 上传，真实服务器先检查凭证，返回的是 40014（19.6）。

### 改坏 2：文件只有 5 个字节

把读文件那一行改成只取前 5 个字节：

```csharp
byte[] bytes = File.ReadAllBytes("sales-chart.png")[..5];
```

运行结果（模拟接口实测）：

```
文件 sales-chart.png，5 字节
{"errcode":40006,"errmsg":"invalid file size, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40006"}
```

文档要求文件**大于** 5 个字节，正好 5 个字节也不行。40006 在全局错误码里是「不合法的文件大小」。实际工作中遇到它，多半是程序生成文件时出错，写出了一个空文件。⚠ 真实服务器未实测。

### 改坏 3：表单字段名不是 media

把 `form.Add` 的第 2 个参数改成 `"file"`：

```csharp
form.Add(new ByteArrayContent(bytes), "file", "sales-chart.png");
```

运行结果（模拟接口实测）：

```
文件 sales-chart.png，292 字节
{"errcode":44001,"errmsg":"empty media data, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=44001"}
```

服务器只找名字叫 `media` 的那一部分，找不到就当作「没有文件」。44001 在全局错误码里是「多媒体文件为空」，排查建议是确认 header 和 body 的内容正确。用 `PostAsJsonAsync` 把 `byte[]` 放进匿名对象发出去，也是同样的道理：请求体变成了 JSON（`byte[]` 被序列化成 Base64 字符串），里面没有叫 media 的文件部分。⚠ 真实服务器未实测。

## 19.6 出错了怎么办

| errcode | 含义 | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40014 | 不合法的 access_token | token 不对 | 重新调 gettoken（第 5 章） | ✅ 真实服务器 |
| 41001 | 缺少 access_token 参数 | 地址里没有 `access_token=` | 检查地址 | ✅ 真实服务器 |
| 40013 | 不合法的 CorpID | 企业 ID 写错 | 第 2 章找企业 ID | ✅ 真实服务器 |
| 40005 | 不合法的 type 参数 | type 写成了扩展名，或者没写 | 只能是 image、voice、video、file | 模拟接口；⚠ 真实服务器未实测 |
| 40006 | 不合法的文件大小 | 文件不超过 5 个字节 | 检查文件是不是空的 | 模拟接口；⚠ 真实服务器未实测 |
| 44001 | 多媒体文件为空 | 文件部分的名字不是 media；用了 JSON 请求体 | 按 19.4 第 2 步的写法 | 模拟接口；⚠ 真实服务器未实测 |
| 45001 | 多媒体文件大小超过限制 | 超过 19.2 表里的上限 | 压缩图片，或者改发链接 | 模拟接口有这条规则，本章未演示；⚠ 真实服务器未实测 |
| 40004 | 不合法的媒体文件类型 | 比如 type=image 却传了 PDF、BMP | type 和文件格式对应 | 模拟接口（第 22 章，`MOCK_MEDIA_FORMAT=1`；默认不检查文件格式）；⚠ 真实服务器未实测 |
| 60020 | 不安全的访问 IP | 公网 IP 不在企业可信IP里 | 第 4 章 | 模拟接口（第 4 章）；⚠ 真实服务器未实测 |

✅ 的几行是在沙箱里对真实服务器实测的（2026-12-16）。用 curl 带假 access_token 上传图片：

```
$ curl -s -F "media=@sales-chart.png" "https://qyapi.weixin.qq.com/cgi-bin/media/upload?access_token=abc123&type=image"
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797465756016360647386028], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
```

不带 access_token：

```
$ curl -s -F "media=@sales-chart.png" "https://qyapi.weixin.qq.com/cgi-bin/media/upload?type=image"
{"errcode":41001,"errmsg":"access_token missing, hint: [1797465756194173266156882], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=41001"}
```

假 token 加 `type=png`，结果还是 40014：凭证先被检查，type 对不对在这一步看不出来。

`-F "media=@文件"` 是 curl 发 multipart 的写法，`media` 是部分名，`@` 后面是文件路径。Windows 上写 `curl.exe`（⚠ Windows 上未实机验证）。另外把第 1、2 步的程序改成跳过 gettoken、直接用假 token `abc123`，连真实服务器运行，两个程序发出的 multipart 请求都得到 40014，说明请求能送到这个接口。成功上传需要真实 token（⚠ 未实机验证）。

错误码的含义依据官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)（内容已转述）。

---

## 🧱 类比

| 企业微信 | 你熟悉的做法 |
|---|---|
| multipart/form-data 请求体 | WebForm 里 `enctype="multipart/form-data"` 的表单；服务器端 `Request.Files["media"]` 就是按名字 media 取文件 |
| media_id | 快递柜的取件码：东西先放进柜子，把码告诉别人，别人凭码取件。超时没取，柜子清空 |
| 临时素材 3 天有效 | SQL Server 的临时表 `#temp`：给这一次操作用，用完就没了，不能当正式数据存 |
| `MultipartFormDataContent` | 一个会自动画分隔线的 `StringBuilder`，你只往里放各个部分 |

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 返回 44001，文件明明传了 | `form.Add` 的名字写成了 `file`、`upload`，不是 `media` | 名字写 `media` |
| 用 `PostAsJsonAsync` 上传，一直报错 | JSON 只能装文字，`byte[]` 变成了 Base64 字符串 | 用 `MultipartFormDataContent` + `PostAsync` |
| 判断 `errmsg == "ok"`，上传成功也当失败 | 文档示例里上传成功的 errmsg 是空字符串 | 只判断 errcode |
| `dotnet run` 正常，在 VS 里按 F5 报 `FileNotFoundException` | VS 调试时当前目录是 `bin\Debug\net10.0`，那里没有图片（⚠ 未实机验证） | 在解决方案资源管理器里把图片的「复制到输出目录」设成「如果较新则复制」，或者写完整路径 `@"D:\wecom-msg\Ch19Demo\sales-chart.png"` |
| `(long)result["created_at"]` 抛异常 | 文档示例里 created_at 是字符串 `"1380000000"` | 先 `(string)` 再 `long.Parse`（练习 2）。⚠ 真实服务器返回字符串还是数字未实机验证 |
| 上周存下的 media_id，今天发送报错 | 临时素材 3 天后失效 | 上传和发送写在同一个程序里 |

## 🎯 动手练习

### 练习 1：按扩展名选 type，上传前先检查

写一个程序，从命令行参数读几个文件名，对每个文件：按扩展名决定 type（`.jpg`、`.jpeg`、`.png` 是 image，`.amr` 是 voice，`.mp4` 是 video，其他是 file），在本地检查大小（大于 5 字节、不超过该类型的上限），合格的才上传。准备三个文件：`sales-chart.png`、`price-notice.txt`，再建一个空文件 `empty.txt`。

**验收标准**：

- `dotnet run -- sales-chart.png price-notice.txt empty.txt` 输出三行；
- 前两个上传成功，返回的 type 分别是 image 和 file；
- `empty.txt` 在本地就被拦下，没有调接口。

### 练习 2：记录 media_id 和过期时间

在第 1 步的基础上，上传成功后把 `created_at` 转成本地时间，算出过期时间（上传时间加 3 天），把「media_id、上传时间、过期时间」三列追加到项目文件夹的 `media-log.txt`，用 Tab 分隔。

**验收标准**：

- 屏幕输出 media_id、上传时间、过期时间三行，格式 `yyyy-MM-dd HH:mm:ss`；
- 运行两次，`media-log.txt` 里有两行；
- 过期时间正好比上传时间晚 3 天。

提示：`DateTimeOffset.FromUnixTimeSeconds`、`File.AppendAllText`。

卡住了看文末参考答案。

## 📌 一句话总结

文件先用 multipart 上传，部分名叫 media，type 写在地址上；media_id 只管 3 天。

## 下一章

有了 media_id，[第 20 章](ch20-send-image.md)把「上传 → 发送」两次调用串起来，把这张柱状图发给张三。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：`switch` 表达式按扩展名一次返回两个值（type 和上限），写成元组 `(type, maxBytes)`。`FileInfo.Length` 不用读文件就能知道大小。不合格的 `continue` 跳过，一个文件出问题不影响下一个。`Path.GetExtension` 取到的扩展名带点，先 `ToLowerInvariant()`，`.PNG` 和 `.png` 都能认出来。

```csharp
// Ch19Demo\Program.cs（练习 1：按扩展名选 type，上传前先在本地检查大小）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 输出含中文的 JSON 时不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 文件名从命令行参数来，例如 dotnet run -- sales-chart.png price-notice.txt
foreach (string fileName in args)
{
    // 官方文档的限制：图片 JPG/PNG 10MB、语音 AMR 2MB、视频 MP4 10MB、其他普通文件 20MB
    var (type, maxBytes) = Path.GetExtension(fileName).ToLowerInvariant() switch
    {
        ".jpg" or ".jpeg" or ".png" => ("image", 10 * 1024 * 1024),
        ".amr" => ("voice", 2 * 1024 * 1024),
        ".mp4" => ("video", 10 * 1024 * 1024),
        _ => ("file", 20 * 1024 * 1024),
    };
    long size = new FileInfo(fileName).Length;
    if (size <= 5) { Console.WriteLine($"{fileName}：{size} 字节，必须大于 5 个字节，不上传"); continue; }
    if (size > maxBytes) { Console.WriteLine($"{fileName}：{size} 字节，超过 {type} 的上限 {maxBytes} 字节，不上传"); continue; }

    using var form = new MultipartFormDataContent();
    form.Add(new ByteArrayContent(File.ReadAllBytes(fileName)), "media", fileName);
    var resp = await http.PostAsync($"media/upload?access_token={token}&type={type}", form);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"{fileName}：上传失败 {result.ToJsonString(json)}"); continue; }
    Console.WriteLine($"{fileName}：{size} 字节，type={result["type"]}，media_id：{result["media_id"]}");
}
```

把三个文件复制到项目文件夹后运行。模拟接口实测输出：

```
PS D:\wecom-msg\Ch19Demo> dotnet run -- sales-chart.png price-notice.txt empty.txt
sales-chart.png：292 字节，type=image，media_id：MOCK_MEDIA_0001_3a8asd892asd8asd
price-notice.txt：138 字节，type=file，media_id：MOCK_MEDIA_0002_3a8asd892asd8asd
empty.txt：0 字节，必须大于 5 个字节，不上传
```

扩展名只是文件名的一部分，不能保证内容真的是 PNG。把 PDF 改名成 `.png` 再上传，本地检查会放行，企业微信会不会拒收（全局错误码 40004「不合法的媒体文件类型」）⚠ 未实测，模拟接口不检查文件内容。

### 练习 2 参考答案

思路：`created_at` 是字符串，先 `long.Parse`；`FromUnixTimeSeconds` 得到 UTC 时间，`.LocalDateTime` 转成电脑所在时区，再 `AddDays(3)`。`File.AppendAllText` 在文件不存在时会自动创建，存在时接在末尾写。

```csharp
// Ch19Demo\Program.cs（练习 2：上传后算出过期时间，记到 media-log.txt）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 输出含中文的 JSON 时不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 和第 1 步一样上传图片
using var form = new MultipartFormDataContent();
form.Add(new ByteArrayContent(File.ReadAllBytes("sales-chart.png")), "media", "sales-chart.png");
var resp = await http.PostAsync($"media/upload?access_token={token}&type=image", form);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString(json)); return; }

// ③ created_at 在文档示例里是字符串形式的秒数，先转成 long 再转成本地时间
string mediaId = (string)result["media_id"]!;
long seconds = long.Parse((string)result["created_at"]!);
DateTime uploaded = DateTimeOffset.FromUnixTimeSeconds(seconds).LocalDateTime;
DateTime expires = uploaded.AddDays(3);
Console.WriteLine($"media_id：{mediaId}");
Console.WriteLine($"上传时间：{uploaded:yyyy-MM-dd HH:mm:ss}");
Console.WriteLine($"过期时间：{expires:yyyy-MM-dd HH:mm:ss}（3 天内有效）");

// ④ 追加一行，Tab 分隔；文件不存在时会自动创建
File.AppendAllText("media-log.txt", $"{mediaId}\t{uploaded:yyyy-MM-dd HH:mm:ss}\t{expires:yyyy-MM-dd HH:mm:ss}\n");
Console.WriteLine("已追加到 media-log.txt");
```

模拟接口实测输出（沙箱的时区是 UTC，北京时间的电脑上显示的时间会晚 8 小时）：

```
media_id：MOCK_MEDIA_0001_3a8asd892asd8asd
上传时间：2026-12-17 00:03:05
过期时间：2026-12-20 00:03:05（3 天内有效）
已追加到 media-log.txt
```

`media-log.txt` 的内容（沙箱每次运行都是新目录，所以运行前先放进一行，代表上一次运行留下的记录）：

```
MOCK_MEDIA_0001_3a8asd892asd8asd	2026-12-16 23:59:01	2026-12-19 23:59:01
MOCK_MEDIA_0001_3a8asd892asd8asd	2026-12-17 00:03:05	2026-12-20 00:03:05
```

两行的 media_id 一样，是因为模拟接口每次启动都从 0001 开始编号；真实的 media_id 每次上传都不同。文档只写了「3 天内有效」，没写按 72 小时算还是按自然日算（⚠ 未核实）。这份记录用来排查问题（「这个 media_id 是什么时候传的」），不要用来卡着过期时间复用 media_id。
