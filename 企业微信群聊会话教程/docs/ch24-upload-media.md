# 第 24 章 上传文件取得 media_id

## 这一章解决什么问题

第 19–23 章发的文本、markdown、文本卡片、图文，内容都直接写在 `appchat/send` 的 JSON 里。图文消息里的图片也只是一个网址，服务器自己去下载。

接下来要往群里发**图片、文件、语音、视频**。这些东西是一个个文件，JSON 里装不下。企业微信的办法是分两步：先用 `media/upload`（上传临时素材）把文件交给服务器，换回一个编号 `media_id`；发消息时只写这个编号。

这一章只做第一步：把一张 PNG 图片上传到企业微信，拿到 media_id。第 25 章用它发图片，第 26 章发文件，第 27 章发语音和视频。

## 开始之前

- 前面几章你已经会了：
  - 第 4–6 章：取 access_token，用 `PostAsJsonAsync` 发 JSON 请求，检查 errcode；
  - 第 19 章：`appchat/send` 的请求体结构（chatid + msgtype + 同名字段）；
  - 第 23 章：图文消息 `news`，图片写成网址 `picurl`。这一章要讲的是另一条路：图片不放在网上，而是从你电脑上传给企业微信。
- 准备一张图片：任意一张 PNG 或 JPG 截图，改名 `sales-chart.png`，放进项目文件夹（和 `Program.cs` 同一层）。本书配套代码的 `code/ch24/files/` 里有一张 567 字节的柱状图，可以直接用。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK，「群通知助手」应用的 Secret（第 2 章）。
- 本章预计用时：50 分钟。

本章的新概念有三个：**临时素材**（上传后 3 天内有效的文件）、**`media/upload`**（上传临时素材的接口）、**`MultipartFormDataContent`**（.NET 里拼 multipart/form-data 请求体的类）。

---

## 24.1 为什么要先上传

**白话定义**：`media/upload` 把一个文件传到企业微信服务器，服务器把它存成**临时素材**（temporary media，存 3 天就删的文件），返回一个编号 `media_id`。以后发消息时，消息里只写 media_id，服务器按编号找到文件，推给群成员。

![先上传换 media_id，再拿 media_id 去发送](images/ch24-01-先上传再发送.png)

为什么不把文件直接放进 `appchat/send` 的 JSON 里？

| 原因 | 说明 |
|---|---|
| JSON 只能装文字 | 文件是字节。硬塞进 JSON 只能先转成 Base64（一种把字节写成字母数字的办法），体积变大约三分之一，企业微信也不认这种写法（24.5 改坏 3） |
| 一个文件可以发多次 | 同一张图发到 5 个群，只上传一次，5 次发送都写同一个 media_id（第 25 章练习 2） |
| 上传和发送分开出错 | 文件太大、格式不对，在上传这一步就报错；发送这一步只管群和消息类型。出了错容易判断是哪一步的问题 |

**用在什么场景**：

| 场景 | 上传时的 type | 在哪一章发送 |
|---|---|---|
| 把报表截图、海报发到群里 | `image` | 第 25 章 |
| 把日报 Excel、合同 PDF 发到群里 | `file` | 第 26 章 |
| 发一段语音通知 | `voice` | 第 27 章 |
| 发一段产品演示视频 | `video` | 第 27 章 |
| mpnews 图文的封面图 | `image` | 第 28 章 |

**什么时候不该用**：

| 情况 | 更合适的做法 |
|---|---|
| 图片已经在公司网站上，只想配一句说明发出去 | 第 23 章的图文消息 `news`，`picurl` 写图片网址，不用上传 |
| 想把文件长期存在企业微信里，过几周再发 | 临时素材 3 天后失效（24.2）。每次发送前重新上传 |
| 文件超过 20MB | 上传接口不收（24.2 的大小限制）。放到公司文件服务器或微盘，往群里发一个链接（第 19 章文本或第 22 章卡片） |

## 24.2 接口原始格式

### 请求

```
POST https://qyapi.weixin.qq.com/cgi-bin/media/upload?access_token=ACCESS_TOKEN&type=TYPE
```

| 参数 | 位置 | 必填 | 说明 |
|---|---|---|---|
| access_token | 地址 | 是 | 调用凭证（第 4 章） |
| type | 地址 | 是 | 素材类型：`image` 图片、`voice` 语音、`video` 视频、`file` 普通文件 |
| media | 请求体（multipart） | 是 | 文件那一部分的名字必须是 `media`。这一部分的头里应包含 `filename`、`filelength`、`Content-Type` |

注意两点：

- **type 在地址上**，不在请求体里；
- 请求体**不是 JSON**，是 `multipart/form-data`（多部分表单数据）。网页上 `<input type="file">` 提交文件时浏览器用的就是这种格式。你在 WebForm 里用过：放 `FileUpload` 控件的表单要设 `enctype="multipart/form-data"`，服务器端用 `Request.Files` 取文件。现在方向反过来，你的程序是「浏览器」，企业微信是服务器。

`filename` 不只是个摆设。官方文档写明：用这个 media_id 发消息时，**群里显示的文件名由 filename 决定**。第 26 章发文件时会用到这一点。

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

这段示例里有两个第一次见的词：

| 词 | 白话解释 |
|---|---|
| `boundary`（分隔线） | 请求头里先声明一串字符，请求体里用「`--` + 这串字符」把各部分隔开，最后用「`--` + 这串字符 + `--`」表示结束。这串字符由发送方自己定，只要不在文件内容里出现就行 |
| `Content-Disposition`（内容说明头） | 每一部分开头的一行，写这一部分叫什么名字（`name`）、文件名是什么（`filename`） |

C# 里不用自己拼这些分隔线，`MultipartFormDataContent` 会生成，24.4 节再看它实际发出了什么。

**上传的文件有什么限制**：

| type | 大小上限 | 格式 | 本书哪一章用 |
|---|---|---|---|
| 所有类型 | 必须**大于 5 个字节** | | |
| image | 10MB | JPG、PNG | 第 25、28 章 |
| voice | 2MB，播放不超过 60 秒 | 只支持 AMR | 第 27 章 |
| video | 10MB | MP4 | 第 27 章 |
| file | 20MB | 不限 | 第 26 章 |

全局错误码文档里 45001 的说明写的是「图片不可超过 5M」，和上传文档的 10MB 不一致（⚠ 未核实以哪个为准）。截图类图片一般只有几百 KB，碰不到这个上限；大图先压缩到 5MB 以内最稳妥。

**权限**：官方文档写明 media_id 在同一企业内的应用之间可以共享。本书统一用「群通知助手」的 Secret 取 token，上传和发送用同一个 token，最简单。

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
| errmsg | 字符串 | 文档示例里成功时是**空字符串**，不是前面各章见到的 `ok`。只判断 errcode |
| type | 字符串 | 和请求的 type 一样 |
| media_id | 字符串 | 文件的编号，**3 天内有效** |
| created_at | 字符串 | 上传时间的 Unix 时间戳（从 1970-01-01 UTC 起的秒数）。文档示例里带引号，是字符串 |

格式依据官方文档 [上传临时素材](https://developer.work.weixin.qq.com/document/path/90253)（内容已转述）。

![media_id 是临时素材的编号，只在 3 天内有效](images/ch24-03-media_id三天有效.png)

3 天有效期决定了 media_id 的用法：**上传完马上发送，两步写在同一个程序里**。不要把 media_id 存进数据库或配置文件留着以后用。

整个流程：

```mermaid
graph TB
    A["读文件<br/>File.ReadAllBytes"] --> B["装进 ByteArrayContent<br/>名字 media、文件名"]
    B --> C["放进 MultipartFormDataContent"]
    C --> D["PostAsync media/upload<br/>地址带 type=image"]
    D --> E{"errcode 是 0？"}
    E -- 是 --> F["记下 media_id<br/>马上交给 appchat/send"]
    E -- 否 --> G["打印整个返回<br/>查 24.6 错误码表"]
```

## 24.3 第 1 步：上传一张图片

### 建项目

```
PS D:\wecom-chat> dotnet new console -n Ch24Demo
PS D:\wecom-chat> cd Ch24Demo
```

在 VS 2026 里建项目的步骤见第 4 章（⚠ VS 2026 界面操作未实机验证）。把 `sales-chart.png` 复制到 `D:\wecom-chat\Ch24Demo\`。

### 代码

`Program.cs` 整个替换成：

```csharp
// Ch24Demo\Program.cs（第 1 步：上传一张图片，取得 media_id）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 把图片读成字节。sales-chart.png 放在项目文件夹里，和 Program.cs 在同一层
byte[] bytes = File.ReadAllBytes("sales-chart.png");
Console.WriteLine($"文件 sales-chart.png，{bytes.Length} 字节");

// ③ 请求体是 multipart/form-data：装一个文件部分，名字必须叫 media，再带上文件名
using var form = new MultipartFormDataContent();
form.Add(new ByteArrayContent(bytes), "media", "sales-chart.png");

// ④ type=image 写在地址上；发 form 用 PostAsync，不是 PostAsJsonAsync
var resp = await http.PostAsync($"media/upload?access_token={token}&type=image", form);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;   // 成功时 errmsg 是空字符串，只看 errcode
Console.WriteLine($"上传成功，media_id：{result["media_id"]}");
```

### 运行

```
PS D:\wecom-chat\Ch24Demo> dotnet run
```

一定要在项目文件夹里运行。程序用相对路径 `"sales-chart.png"` 读文件，相对的是**当前目录**；`dotnet run` 的当前目录就是你执行命令的那个文件夹。

### 运行结果（模拟接口实测）

```
文件 sales-chart.png，567 字节
{"errcode":0,"errmsg":"","type":"image","media_id":"MOCK_MEDIA_0001_3a8asd892asd8asd","created_at":"1797454746"}
上传成功，media_id：MOCK_MEDIA_0001_3a8asd892asd8asd
```

模拟接口的 media_id 是固定格式的假编号，真实的 media_id 是一长串随机字符（见 24.2 的文档示例）。`created_at` 是运行那一刻的时间。⚠ 真实企业的成功输出未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `File.ReadAllBytes("sales-chart.png")` | 把文件读成 `byte[]`。上传的是字节，不是字符串 |
| `new MultipartFormDataContent()` | multipart 请求体的「容器」。分隔线、空行、结束线都由它生成 |
| `new ByteArrayContent(bytes)` | 把字节包成一个 `HttpContent`，作为容器里的一部分 |
| `form.Add(…, "media", "sales-chart.png")` | 第 2 个参数是这一部分的名字，**必须写 `media`**；第 3 个参数是文件名 filename |
| `type=image` 写在地址上 | type 是地址参数，不放进请求体 |
| `http.PostAsync(…, form)` | 发 `HttpContent` 用 `PostAsync`。`PostAsJsonAsync` 会把参数序列化成 JSON，这里不能用 |
| `Console.WriteLine(result!.ToJsonString())` | 先把整个返回打印出来，让你看到成功时 errmsg 是空字符串 |
| `if ((int)result["errcode"]! != 0) return;` | 和前面各章一样，只认 errcode（第 6 章） |

## 24.4 拆解：multipart 请求体长什么样

### 第 1 步实际发出了什么

用模拟接口记录下第 1 步发出的请求体（`SHOWMOCK=1` 实测，PNG 的二进制部分省略）：

```
--c4714ce5-485d-4a41-b968-aceb987381f6
Content-Disposition: form-data; name=media; filename=sales-chart.png; filename*=utf-8''sales-chart.png

（这里是 PNG 文件的 567 个字节，打印出来是乱码，省略）
--c4714ce5-485d-4a41-b968-aceb987381f6--
```

和 24.2 的文档示例对比，有几处不一样：

| 位置 | 文档示例 | .NET 默认（第 1 步实测） |
|---|---|---|
| 请求头里的 boundary | `boundary=------…acebdf13572468`，没有引号 | `boundary="c4714ce5-…"`，带双引号 |
| 文件部分的名字 | `name="media"`，带引号 | `name=media`，没有引号 |
| 文件名 | `filename="wework.txt"` | `filename=sales-chart.png; filename*=utf-8''sales-chart.png`，多一个 `filename*` |
| 文件长度 | `filelength=6` | 没有 |
| 文件部分的 Content-Type | `application/octet-stream` | 没有 |

这些差别在 HTTP 标准里都是合法写法，模拟接口两种都接受。真实服务器对 .NET 默认格式是否一样接受，需要真实企业，⚠ 未实测。微信开放社区里 C# 开发者分享的上传代码，普遍会去掉 boundary 的引号、给 name 加上引号（例如[这篇社区文章](https://developers.weixin.qq.com/community/develop/article/doc/000ec89daf867816f2e3d9df964413)，内容已转述）。最稳妥的做法是**照文档示例写**。第 25–28 章都用下面第 2 步的写法。

### 第 2 步：照文档的请求示例写各个头

`Program.cs` 整个替换成：

```csharp
// Ch24Demo\Program.cs（第 2 步：照官方文档的请求示例写各个头，发之前打印出来看）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

byte[] bytes = File.ReadAllBytes("sales-chart.png");

// ② 文件部分：Content-Disposition 整行自己写，和文档示例一样带 name、filename、filelength
var file = new ByteArrayContent(bytes);
file.Headers.TryAddWithoutValidation("Content-Disposition",
    $"form-data; name=\"media\"; filename=\"sales-chart.png\"; filelength={bytes.Length}");
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

// ③ 分隔线自己定。.NET 默认会给 boundary 加双引号，文档示例里没有，这里改成和文档一样
string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.Add(file);

// ④ 发之前看看请求头和文件部分的头。文件内容是二进制，打印出来是乱码，只打印长度
Console.WriteLine($"Content-Type: {form.Headers.ContentType}");
Console.WriteLine($"Content-Length: {form.Headers.ContentLength}");
Console.Write(file.Headers);
Console.WriteLine($"（文件内容 {bytes.Length} 字节）");

var resp = await http.PostAsync($"media/upload?access_token={token}&type=image", form);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;
Console.WriteLine($"上传成功，media_id：{result["media_id"]}");
```

### 运行结果（模拟接口实测）

```
Content-Type: multipart/form-data; boundary=----WeComBoundary8df5bb770e772a6
Content-Length: 775
Content-Disposition: form-data; name="media"; filename="sales-chart.png"; filelength=567
Content-Type: application/octet-stream
（文件内容 567 字节）
{"errcode":0,"errmsg":"","type":"image","media_id":"MOCK_MEDIA_0001_3a8asd892asd8asd","created_at":"1797454754"}
上传成功，media_id：MOCK_MEDIA_0001_3a8asd892asd8asd
```

现在每个头都和文档示例的格式一致了。分隔线里的十六进制数字每次运行都不一样。整个请求体的结构：

![multipart/form-data 请求体的结构](images/ch24-02-multipart请求体结构.png)

| 代码 | 作用 |
|---|---|
| `file.Headers.TryAddWithoutValidation("Content-Disposition", $"form-data; name=\"media\"; …")` | 把 Content-Disposition 整行按文档的样子自己写出来。`TryAddWithoutValidation` 表示「原样加上，不要按 .NET 的规则改写」 |
| `filelength={bytes.Length}` | 文件的字节数。.NET 没有现成的属性，写在这一行里最直接 |
| `new MediaTypeHeaderValue("application/octet-stream")` | 文件部分的 Content-Type。`application/octet-stream` 的意思是「一串字节，不说明是什么格式」，和文档示例一样 |
| `new MultipartFormDataContent(boundary)` | 分隔线自己定。`DateTime.Now.Ticks` 转十六进制，每次不同，碰巧和文件内容里的某段字节一样的可能性极小 |
| `form.Headers.ContentType = MediaTypeHeaderValue.Parse(…)` | 重新写请求头，去掉 .NET 默认加在 boundary 两边的引号。写进请求体的分隔线和这里是同一个字符串 |
| `form.Add(file)` | 名字已经写在 Content-Disposition 里了，`Add` 不再传名字 |
| `form.Headers.ContentLength` | 整个请求体的字节数（775 = 567 字节文件 + 分隔线和各个头），发之前就能算出来 |
| `Console.Write(file.Headers)` | 打印文件部分的头。文件内容是二进制，不打印 |

用 SQL Server 对照：multipart 请求体像 `BULK INSERT` 用的格式文件加数据文件。格式（分隔线、各部分的头）说明「数据从哪里开始、到哪里结束、叫什么」，数据本身原样放着，不做转换。

## 24.5 改坏一处试试

都在第 1 步的代码上改。

### 改坏 1：type 写成扩展名

把地址里的 `type=image` 改成 `type=png`：

```csharp
var resp = await http.PostAsync($"media/upload?access_token={token}&type=png", form);
```

运行结果（模拟接口实测）：

```
文件 sales-chart.png，567 字节
{"errcode":40005,"errmsg":"invalid file type, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40005"}
```

type 只有 `image`、`voice`、`video`、`file` 四种，说的是「素材的用途类别」，不是扩展名。PNG、JPG 填 `image`；Excel、PDF、Word、压缩包都填 `file`。40005 在全局错误码里是「不合法的type参数」。英文 errmsg 是模拟接口写的。⚠ 真实服务器返回的错误码未实测：用 curl 带假 token、`type=png` 上传，真实服务器先检查凭证，返回的是 40014（24.6）。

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
文件 sales-chart.png，567 字节
{"errcode":44001,"errmsg":"empty media data, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=44001"}
```

服务器只找名字叫 `media` 的那一部分，找不到就当作「没有文件」。44001 在全局错误码里是「多媒体文件为空」，排查建议是确认 header 和 body 的内容正确。用 `PostAsJsonAsync` 把 `byte[]` 放进匿名对象发出去，也是同样的结果：请求体变成了 JSON（`byte[]` 被序列化成 Base64 字符串），里面没有叫 media 的文件部分。⚠ 真实服务器未实测。

## 24.6 出错了怎么办

| errcode | 含义 | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40014 | 不合法的 access_token | token 不对 | 重新调 `gettoken`（第 4 章） | ✅ 真实服务器 |
| 41001 | 缺少 access_token 参数 | 地址里没有 `access_token=` | 检查地址 | ✅ 真实服务器 |
| 40005 | 不合法的 type 参数 | type 写成了扩展名，或者没写 | 只能是 image、voice、video、file | 模拟接口；⚠ 真实服务器未实测 |
| 40006 | 不合法的文件大小 | 文件不超过 5 个字节 | 检查文件是不是空的 | 模拟接口；⚠ 真实服务器未实测 |
| 44001 | 多媒体文件为空 | 文件部分的名字不是 media；用了 JSON 请求体 | 按 24.4 第 2 步的写法 | 模拟接口；⚠ 真实服务器未实测 |
| 45001 | 多媒体文件大小超过限制 | 超过 24.2 表里的上限 | 压缩图片，或者改发链接 | ⚠ 未实测 |
| 40004 | 不合法的媒体文件类型 | 比如 type=image 却传了 PDF、BMP | type 和文件格式对应 | ⚠ 未实测 |
| 40013 | 不合法的 CorpID | 企业 ID 写错（不改代码、用书里的示例企业 ID 连真实服务器运行本章程序，就是这个结果） | 第 2 章找到企业 ID | ✅ 真实服务器 |
| 60020 | 不安全的访问 IP | 公网 IP 不在企业可信IP里 | 第 3 章 | ⚠ 未实测 |

✅ 的几行是在沙箱里对真实服务器实测的。用 curl 带假 access_token 上传图片：

```
$ curl -s -F "media=@sales-chart.png" "https://qyapi.weixin.qq.com/cgi-bin/media/upload?access_token=abc123&type=image"
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797454819229780992250243], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
```

不带 access_token：

```
$ curl -s -F "media=@sales-chart.png" "https://qyapi.weixin.qq.com/cgi-bin/media/upload?type=image"
{"errcode":41001,"errmsg":"access_token missing, hint: [1797454820038292624640280], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=41001"}
```

`-F "media=@文件"` 是 curl 发 multipart 的写法，`media` 是部分名，`@` 后面是文件路径。Windows 上写 `curl.exe`（第 1 章）。另外把第 1、2 步的程序改成跳过 gettoken、直接用假 token `abc123`，连真实服务器运行，两个程序发出的 multipart 请求都得到 40014，说明请求能送到这个接口。成功上传需要真实 token，⚠ 未实机验证。

错误码的含义依据官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)（内容已转述）。

---

## 🧱 类比

| 企业微信 | 你熟悉的做法 |
|---|---|
| multipart/form-data 请求体 | WebForm 里 `enctype="multipart/form-data"` 的表单；服务器端的 `Request.Files["media"]` 就是按名字 media 取文件 |
| media_id | 快递柜的取件码：东西先放进柜子，把码告诉别人，别人凭码取件。超时没取，柜子清空 |
| 临时素材 3 天有效 | SQL Server 的临时表 `#temp`：给这一次操作用的，用完就没，不能当正式数据存 |
| `MultipartFormDataContent` | 一个会自动画分隔线的 `StringBuilder`，你只往里放各个部分 |

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 返回 44001，文件明明传了 | `form.Add` 的名字写成了 `file`、`upload`，不是 `media` | 名字写 `media` |
| 用 `PostAsJsonAsync` 上传，一直报错 | JSON 只能装文字，`byte[]` 变成了 Base64 字符串 | 用 `MultipartFormDataContent` + `PostAsync` |
| 判断 `errmsg == "ok"`，上传成功也当失败 | 文档示例里上传成功的 errmsg 是空字符串 | 只判断 errcode |
| `dotnet run` 正常，在 VS 里按 F5 报 `FileNotFoundException` | VS 调试时当前目录是 `bin\Debug\net10.0`，那里没有图片（⚠ 未实机验证） | 在解决方案资源管理器里把图片的「复制到输出目录」设成「如果较新则复制」，或者写完整路径 `@"D:\wecom-chat\Ch24Demo\sales-chart.png"` |
| `(long)result["created_at"]` 抛异常 | 文档示例里 created_at 是字符串 `"1380000000"` | 先 `(string)` 再 `long.Parse`（练习 2）。⚠ 真实服务器返回的是字符串还是数字未实机验证 |
| 上周存下的 media_id，今天发送报错 | 临时素材 3 天后失效 | 上传和发送写在同一个程序里 |
| 文件名是中文，群里显示乱码或问号 | .NET 默认按 ASCII 写头，中文文件名会被改写 | 第 26 章讲怎样按 UTF-8 写中文文件名 |

## 🎯 动手练习

### 练习 1：上传一个 PDF

在第 2 步的基础上，把上传的文件换成一个 PDF（`price-list.pdf`，任意一个小 PDF 改名即可，配套代码 `code/ch24/files/` 里有一个）。

**验收标准**：

- 上传成功，输出文件名、字节数和返回的 type；
- 返回的 type 是 `file`；
- 能说出为什么这里不能用 `type=image`。

### 练习 2：记录 media_id 和过期时间

在第 2 步的基础上，上传成功后把 `created_at` 转成本地时间，算出过期时间（上传时间加 3 天），把「media_id、上传时间、过期时间」三列追加到项目文件夹的 `media-log.txt`，用 Tab 分隔。

**验收标准**：

- 屏幕输出 media_id、上传时间、过期时间三行，格式 `yyyy-MM-dd HH:mm:ss`；
- 运行两次，`media-log.txt` 里有两行；
- 过期时间正好比上传时间晚 3 天。

提示：`DateTimeOffset.FromUnixTimeSeconds`、`File.AppendAllText`。

卡住了看文末参考答案。

## 📌 一句话总结

图片、文件要先用 multipart 上传，部分名叫 media，换回的 media_id 只管 3 天。

## 下一章

有了 media_id，第 25 章 [发图片](ch25-send-image.md) 把「上传 → 发送」两次调用串起来，把这张柱状图发到 2026年超声项目群。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：和第 2 步只差两处：文件名和 type。PDF 不是图片、语音、视频，属于「普通文件」，type 用 `file`。type=image 只收 JPG、PNG，传 PDF 会被拒绝（全局错误码 40004「不合法的媒体文件类型」，⚠ 未实测）。文件名放进变量 `fileName`，读文件和写 filename 用同一个变量，不会一处改了另一处忘改。

```csharp
// Ch24Demo\Program.cs（练习 1 参考答案：上传一个 PDF，type 用 file）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 和第 2 步只差两处：文件名换成 price-list.pdf，地址上的 type 换成 file
string fileName = "price-list.pdf";
byte[] bytes = File.ReadAllBytes(fileName);

var file = new ByteArrayContent(bytes);
file.Headers.TryAddWithoutValidation("Content-Disposition",
    $"form-data; name=\"media\"; filename=\"{fileName}\"; filelength={bytes.Length}");
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.Add(file);

// ③ PDF、Excel、Word 都不是图片、语音、视频，一律用 type=file
var resp = await http.PostAsync($"media/upload?access_token={token}&type=file", form);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine($"已上传 {fileName}（{bytes.Length} 字节），type：{result["type"]}");
Console.WriteLine($"media_id：{result["media_id"]}");
```

把 `price-list.pdf` 复制到项目文件夹后运行。模拟接口实测输出：

```
已上传 price-list.pdf（593 字节），type：file
media_id：MOCK_MEDIA_0001_3a8asd892asd8asd
```

这个 PDF 的内容恰好全是可读文字，用 `SHOWMOCK=1` 能看到模拟接口收到的完整请求体：`name="media"; filename="price-list.pdf"; filelength=593` 那一行下面空一行，接着是 `%PDF-1.4` 开头的文件内容，最后是 `------WeComBoundary…--` 结束线，和 24.4 的图一致。

### 练习 2 参考答案

思路：`created_at` 是字符串，先 `long.Parse`；`FromUnixTimeSeconds` 得到 UTC 时间，`ToLocalTime()` 转成电脑所在时区，再 `AddDays(3)`。`File.AppendAllText` 文件不存在时会自动创建，存在时接在末尾写。

```csharp
// Ch24Demo\Program.cs（练习 2 参考答案：上传后把 media_id 和过期时间记进 media-log.txt）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 上传，写法和第 2 步一样
byte[] bytes = File.ReadAllBytes("sales-chart.png");
var file = new ByteArrayContent(bytes);
file.Headers.TryAddWithoutValidation("Content-Disposition",
    $"form-data; name=\"media\"; filename=\"sales-chart.png\"; filelength={bytes.Length}");
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.Add(file);

var resp = await http.PostAsync($"media/upload?access_token={token}&type=image", form);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }

// ③ created_at 在文档示例里是带引号的字符串，先取成 string 再转 long
long createdAt = long.Parse((string)result["created_at"]!);

// ④ Unix 时间戳（1970-01-01 UTC 起的秒数）转成本地时间，加 3 天就是过期时间
var uploaded = DateTimeOffset.FromUnixTimeSeconds(createdAt).ToLocalTime();
var expires = uploaded.AddDays(3);

// ⑤ 追加一行到日志文件：media_id、上传时间、过期时间，用 Tab 分隔，Excel 能直接打开
File.AppendAllText("media-log.txt",
    $"{result["media_id"]}\t{uploaded:yyyy-MM-dd HH:mm:ss}\t{expires:yyyy-MM-dd HH:mm:ss}{Environment.NewLine}");
Console.WriteLine($"media_id：{result["media_id"]}");
Console.WriteLine($"上传时间：{uploaded:yyyy-MM-dd HH:mm:ss}");
Console.WriteLine($"过期时间：{expires:yyyy-MM-dd HH:mm:ss}（3 天内有效）");
Console.WriteLine("已追加到 media-log.txt");
```

模拟接口实测输出（沙箱的时区是 UTC。同一时刻在北京时间的电脑上运行，显示的钟点会比这里多 8 小时）：

```
media_id：MOCK_MEDIA_0001_3a8asd892asd8asd
上传时间：2026-12-16 20:59:30
过期时间：2026-12-19 20:59:30（3 天内有效）
已追加到 media-log.txt
```

`media-log.txt` 里的一行（这是更早一次运行写下的，所以时间和上面的输出不一样）：

```
MOCK_MEDIA_0001_3a8asd892asd8asd	2026-12-16 20:59:18	2026-12-19 20:59:18
```

文档只写了「3 天内有效」，没写按 72 小时算还是按自然日算（⚠ 未核实）。这份记录用来排查问题（「这个 media_id 是什么时候传的」），不要用来卡着过期时间复用 media_id。
