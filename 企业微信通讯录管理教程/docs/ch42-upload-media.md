# 第 42 章 上传文件到企业微信

## 这一章解决什么问题

第 43–45 章的异步导入接口不接收 JSON 里的成员列表，只接收一个**文件**：你先把 CSV 文件交给企业微信，拿到一个编号（media_id），再把编号交给导入接口。这一章用 `media/upload` 上传一个 CSV 文件，取得 media_id，为第 43 章做准备。

## 开始之前

- 前面几章你已经会了：
  - 第 7 章：用 `PostAsJsonAsync` 发 POST 请求，请求体是 JSON；
  - 第 27 章练习 1：用 `new UTF8Encoding(true)` 保存带 BOM 的 CSV 文件；
  - 第 40、41 章：读 Excel，逐个调用接口新增、修改、禁用成员。本章开始换一种做法：把整份名单做成文件，一次交给企业微信。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：45 分钟。

本章的新概念有两个：**multipart/form-data**（上传文件用的请求体格式），**临时素材**（media_id 只在 3 天内有效）。

---

## 42.1 这个接口是做什么的

**白话定义**：`media/upload`（上传临时素材）把一个文件传到企业微信服务器上，返回一个 `media_id`。以后别的接口要用这个文件时，只传 `media_id`，不用再传文件本身。

**用在什么场景**：

| 场景 | 说明 |
|---|---|
| 异步导入成员、部门（第 43–45 章） | 导入接口的参数只有 `media_id`，CSV 文件必须先用本章的接口上传 |
| 应用给员工发文件、图片消息 | 消息里也是写 `media_id`。本教程只讲通讯录，不讲发消息 |

**什么时候不该用它**：

| 情况 | 应该用什么 |
|---|---|
| 只改几个人，或者 2000 人以内想逐个看结果 | 第 17–19 章、第 40 章逐个调接口，不用上传文件 |
| 想长期保存一个文件，过几周再用 | 临时素材 3 天后失效（42.3），到时候重新上传 |
| 上传成员头像 | 头像不是通讯录导入的一部分，本教程不讲 |

## 42.2 原理：为什么上传文件不能用 JSON

前面各章的请求体都是 JSON：一段文字，`Content-Type: application/json`。JSON 只能装文字，装不了文件的原始字节。硬要用 JSON，只能先把文件转成 Base64（一种把字节写成字母和数字的办法），体积变大约三分之一，而且企业微信的上传接口不认这种格式（42.6 改坏 3）。

HTTP 里上传文件的标准格式是 **multipart/form-data**（多部分表单数据，网页上 `<input type="file">` 提交表单时浏览器用的就是它）。做过 WebForm 的你见过它：`FileUpload` 控件所在的表单会被设成 `enctype="multipart/form-data"`，服务器端用 `Request.Files` 取文件。现在反过来，你的程序是「浏览器」，企业微信是服务器。

![上传文件时，请求体不是 JSON，而是 multipart/form-data](images/ch42-01-multipart请求体.png)

multipart 请求体的规则：

| 部分 | 说明 |
|---|---|
| 请求头 `Content-Type` | `multipart/form-data; boundary=分隔线`。分隔线（boundary）是一串不会在文件里出现的字符，由发送方自己定 |
| 每一部分 | 以 `--分隔线` 开头，接着是这一部分自己的头（`Content-Disposition`、`Content-Type`），空一行，再是内容 |
| `Content-Disposition` | 写这一部分的名字 `name` 和文件名 `filename`。企业微信要求名字是 **media** |
| 结尾 | `--分隔线--`（末尾多两个减号） |

在 C# 里不用自己拼这些文字：`MultipartFormDataContent` 是一个装各个部分的容器，往里 `Add` 一个 `ByteArrayContent`（内容是 `byte[]`）或 `StreamContent`（内容是文件流），它负责生成分隔线和格式。

整个流程：

```mermaid
graph TB
    A["生成 members.csv<br/>带 BOM 的 UTF-8"] --> B["读成 byte[]<br/>放进 ByteArrayContent"]
    B --> C["装进 MultipartFormDataContent<br/>名字 media、文件名"]
    C --> D["POST media/upload<br/>网址带 type=file"]
    D --> E{"errcode 是 0？"}
    E -- 是 --> F["记下 media_id<br/>3 天内交给第43章"]
    E -- 否 --> G["打印整个返回<br/>查 42.7 错误码表"]
```

## 42.3 接口的原始格式

### 请求

```
POST https://qyapi.weixin.qq.com/cgi-bin/media/upload?access_token=ACCESS_TOKEN&type=TYPE
```

| 参数 | 位置 | 必填 | 说明 |
|---|---|---|---|
| access_token | 网址 | 是 | 调用凭证 |
| type | 网址 | 是 | 文件类型：`image` 图片、`voice` 语音、`video` 视频、`file` 普通文件。CSV 用 **file** |
| media | 请求体（multipart） | 是 | 文件部分的名字必须是 `media`。这一部分的头里应包含 `filename`、`filelength`、`Content-Type` |

官方文档的请求示例（摘录格式）：

```
Content-Type: multipart/form-data; boundary=-------------------------acebdf13572468

---------------------------acebdf13572468
Content-Disposition: form-data; name="media";filename="wework.txt"; filelength=6
Content-Type: application/octet-stream

mytext
---------------------------acebdf13572468--
```

**文件大小限制**：

| type | 大小上限 | 格式 |
|---|---|---|
| 所有类型 | 必须**大于 5 个字节** | |
| file 普通文件 | 20MB | 不限 |
| image 图片 | 10MB | JPG、PNG |
| voice 语音 | 2MB，播放不超过 60 秒 | AMR |
| video 视频 | 10MB | MP4 |

上表以 [上传临时素材](https://developer.work.weixin.qq.com/document/path/90253) 文档为准。[全局错误码](https://developer.work.weixin.qq.com/document/path/90313) 45001「多媒体文件大小超过限制」的排查说明写的是图片、音频都不能超过 5M，文件不能超过 20M（均已转述），图片和语音的数字和上传文档不同。哪个是真实服务器现在的限制，⚠️ 未核实。本教程只上传普通文件，两处都写 20MB，不受影响。

2000 人的成员 CSV 大约一两百 KB，离 20MB 很远。

**权限**：文档放在「企业自建应用 → 素材管理」下，没有单独写通讯录同步的 Secret 能不能调；文档写明 media_id 在同一企业内的应用之间可以共享。本教程用**通讯录同步的 Secret** 上传，因为第 43–45 章的导入接口要求通讯录写权限，只能用它，一个 token 从头用到尾最简单。⚠️ 通讯录同步的 access_token 调 `media/upload` 在真实企业里能否成功，未实机验证；如果返回 48002（无权限），改用自建应用的 access_token 上传，拿到的 media_id 照样交给导入接口。

### 返回

```json
{
  "errcode": 0,
  "errmsg": "",
  "type": "file",
  "media_id": "1G6nrLmr5EC3MMb_-zK1dDdzmd0p7cNliYu9V5w7o8K0",
  "created_at": "1380000000"
}
```

| 字段 | 类型 | 说明 |
|---|---|---|
| errcode | 数字 | 0 表示成功 |
| errmsg | 字符串 | 文档示例里成功时是空字符串 `""`，**不是** `ok`。只判断 `errcode` |
| type | 字符串 | 和请求的 type 一样 |
| media_id | 字符串 | 文件的唯一标识，**3 天内有效** |
| created_at | 字符串 | 上传时间的 Unix 时间戳（从 1970-01-01 UTC 起的秒数）。文档示例里带引号，是字符串 |

格式依据官方文档 [上传临时素材](https://developer.work.weixin.qq.com/document/path/90253)（内容已转述）。

![media_id：先把文件交给企业微信，再拿「取件号」去用](images/ch42-02-media_id的用途和有效期.png)

media_id 只有 3 天有效，所以正确的用法是「上传完马上交给导入接口」，在同一个程序里做完（第 43 章就是这样写的）。不要今天上传、把 media_id 记在配置文件里，下周再用。

## 42.4 第 1 步：上传一个 CSV 文件

### 建项目

```
PS D:\wecom-study> dotnet new console -n Ch42Demo
```

⚠️ VS 2026 界面操作未实机验证，步骤见第 13 章。

### 代码

程序先生成一个两行的 `members.csv`（第 43 章会详细讲 CSV 的列），再把它上传。`Program.cs` 整个替换成：

```csharp
// Ch42Demo\Program.cs（第 1 步：生成一个 CSV 文件，上传到企业微信，取得 media_id）
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 第 43 章用这个文件导入成员，导入要用通讯录同步的 Secret，上传也用它

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 准备要上传的文件：一个两行的成员 CSV，带 BOM 的 UTF-8（和官方模板一样，第 43 章细讲）
File.WriteAllLines("members.csv", new[]
{
    "姓名,账号,手机号,所在部门,职位",
    "周八,zhouba,13900000006,2,销售员",
}, new UTF8Encoding(true));
byte[] bytes = File.ReadAllBytes("members.csv");
Console.WriteLine($"文件 members.csv，{bytes.Length} 字节");

// ③ 请求体是 multipart/form-data：里面放一个文件部分，名字必须叫 media，再带上文件名
using var form = new MultipartFormDataContent();
form.Add(new ByteArrayContent(bytes), "media", "members.csv");
Console.WriteLine($"Content-Type: {form.Headers.ContentType}");

// ④ type=file 写在网址上；PostAsync 直接发 form，不是 PostAsJsonAsync
var resp = await http.PostAsync($"media/upload?access_token={token}&type=file", form);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;
Console.WriteLine($"media_id：{result["media_id"]}");
```

### 运行

```
PS D:\wecom-study\Ch42Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
文件 members.csv，85 字节
Content-Type: multipart/form-data; boundary="6290b2fc-ca2e-4a5a-b5e2-c6b52e837d31"
{"errcode":0,"errmsg":"","type":"file","media_id":"MOCK_MEDIA_0001_3a8asd892asd8asd","created_at":"1797439297"}
media_id：MOCK_MEDIA_0001_3a8asd892asd8asd
```

分隔线每次运行都不一样，`created_at` 是运行那一刻的时间。模拟接口的 media_id 是固定格式的假编号，真实的 media_id 是一长串随机字符。⚠️ 真实企业的成功输出未实机验证。

模拟接口收到的请求体（`SHOWMOCK=1` 实测，文件内容原样出现在两条分隔线之间）：

```
--9f39ff36-ea4e-4e0e-8fd4-ace0e221ddea
Content-Disposition: form-data; name=media; filename=members.csv; filename*=utf-8''members.csv

姓名,账号,手机号,所在部门,职位
周八,zhouba,13900000006,2,销售员

--9f39ff36-ea4e-4e0e-8fd4-ace0e221ddea--
```

### 拆解

| 代码 | 作用 |
|---|---|
| `File.WriteAllLines(…, new UTF8Encoding(true))` | 写带 BOM 的 UTF-8 文件。85 字节里开头 3 个字节是 BOM（第 27 章） |
| `File.ReadAllBytes` | 把文件读成 `byte[]`。上传的是字节，不是字符串 |
| `new MultipartFormDataContent()` | multipart 请求体的容器，分隔线由它随机生成 |
| `form.Add(new ByteArrayContent(bytes), "media", "members.csv")` | 第 2 个参数是这一部分的名字 `name`，必须写 `media`；第 3 个参数是 `filename` |
| `type=file` 写在网址上 | type 不在请求体里，是网址参数 |
| `http.PostAsync(…, form)` | 发 `HttpContent` 用 `PostAsync`。`PostAsJsonAsync` 会把参数序列化成 JSON，不能用在这里 |

## 42.5 第 2 步：照文档的请求示例写各个头

把第 1 步的请求体和文档示例对比，有几处不一样：

| 位置 | 文档示例 | .NET 默认（第 1 步实测） |
|---|---|---|
| 请求头的 boundary | `boundary=----…`，没有引号 | `boundary="6290b2fc-…"`，带双引号 |
| 文件部分的名字 | `name="media"`，带引号 | `name=media`，没有引号 |
| 文件名 | `filename="wework.txt"` | `filename=members.csv; filename*=utf-8''members.csv`，多一个 `filename*` |
| 文件长度 | `filelength=6` | 没有 |
| 文件部分的 Content-Type | `application/octet-stream` | 没有 |

这些差别在 HTTP 标准里都是合法的写法，模拟接口两种都接受。真实服务器对 .NET 默认格式是否一样接受，沙箱里没有真实企业，⚠️ 未实测。最稳妥的做法是**照文档示例写**，第 43–45 章都用这一步的写法。

`Program.cs` 整个替换成：

```csharp
// Ch42Demo\Program.cs（第 2 步：照官方文档的请求示例写 multipart 的各个头，并打印出要发出去的内容）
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

File.WriteAllLines("members.csv", new[]
{
    "姓名,账号,手机号,所在部门,职位",
    "周八,zhouba,13900000006,2,销售员",
}, new UTF8Encoding(true));
byte[] bytes = File.ReadAllBytes("members.csv");

// ① 文件部分：Content-Disposition 写 name="media"、filename="…"、filelength=字节数，
//    Content-Type 写 application/octet-stream，和文档的请求示例一样
var file = new ByteArrayContent(bytes);
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
file.Headers.ContentDisposition = new ContentDispositionHeaderValue("form-data")
{
    Name = "\"media\"",              // 自己加上双引号，.NET 才会原样输出 name="media"
    FileName = "\"members.csv\"",
};
file.Headers.ContentDisposition.Parameters.Add(new NameValueHeaderValue("filelength", bytes.Length.ToString()));

// ② 分隔线（boundary）自己定。.NET 默认会给它加双引号，文档示例里没有，这里改成和文档一样
string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.Add(file);

// ③ 发之前先看看请求头和请求体长什么样
Console.WriteLine($"Content-Type: {form.Headers.ContentType}");
Console.WriteLine(await form.ReadAsStringAsync());

var resp = await http.PostAsync($"media/upload?access_token={token}&type=file", form);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;
Console.WriteLine($"media_id：{result["media_id"]}");
```

### 运行结果（模拟接口实测）

```
Content-Type: multipart/form-data; boundary=----WeComBoundary8df5b935e3263eb
------WeComBoundary8df5b935e3263eb
Content-Type: application/octet-stream
Content-Disposition: form-data; name="media"; filename="members.csv"; filelength=85

姓名,账号,手机号,所在部门,职位
周八,zhouba,13900000006,2,销售员

------WeComBoundary8df5b935e3263eb--

{"errcode":0,"errmsg":"","type":"file","media_id":"MOCK_MEDIA_0001_3a8asd892asd8asd","created_at":"1797439260"}
media_id：MOCK_MEDIA_0001_3a8asd892asd8asd
```

现在请求体和文档示例的格式一致了。「姓名」前面其实还有 BOM 的 3 个字节，屏幕上看不见。

### 拆解

| 代码 | 作用 |
|---|---|
| `new MediaTypeHeaderValue("application/octet-stream")` | 文件部分的 `Content-Type`。`application/octet-stream` 的意思是「一串字节，不说明是什么格式」 |
| `Name = "\"media\""` | 自己在值的两边加上双引号。.NET 只在值里有特殊字符时才自动加引号，`media` 这种普通单词不加 |
| `FileName = "\"members.csv\""` | 同上。值已经带引号时，.NET 也不再额外生成 `filename*` |
| `Parameters.Add(new NameValueHeaderValue("filelength", …))` | `ContentDispositionHeaderValue` 没有 `filelength` 属性，用 `Parameters` 加一个自定义参数 |
| `new MultipartFormDataContent(boundary)` | 分隔线自己定。`DateTime.Now.Ticks` 转十六进制，每次不同，也不会出现在 CSV 内容里 |
| `form.Headers.ContentType = MediaTypeHeaderValue.Parse(…)` | 重新设置请求头，去掉 .NET 默认加在 boundary 两边的引号。写进请求体的分隔线和这里是同一个字符串 |
| `form.Add(file)` | 文件部分的名字已经写在 `ContentDisposition` 里了，`Add` 不用再传名字 |
| `await form.ReadAsStringAsync()` | 发送前把整个请求体读成文字打印出来，调试用。`ByteArrayContent` 可以读多次，读完照样能发 |

## 42.6 改坏一处试试

都在第 1 步的代码上改。

### 改坏 1：名字不写 media

把 `form.Add(new ByteArrayContent(bytes), "media", "members.csv")` 改成：

```csharp
form.Add(new ByteArrayContent(bytes), "file", "members.csv");
```

运行结果（模拟接口实测）：

```
{"errcode":44001,"errmsg":"empty media data, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=44001"}
```

企业微信只找名字叫 `media` 的部分，找不到就当作「没有文件」。44001 在全局错误码里是「多媒体文件为空」，排查建议是确认 header 和 body 的内容正确。⚠️ 真实服务器返回哪个错误码未实测（假 token 在检查文件之前就报 40014）；英文 errmsg 是模拟接口写的。

### 改坏 2：type 写成 csv

把网址里的 `type=file` 改成 `type=csv`：

```csharp
var resp = await http.PostAsync($"media/upload?access_token={token}&type=csv", form);
```

运行结果（模拟接口实测）：

```
{"errcode":40005,"errmsg":"invalid file type, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40005"}
```

type 只有 image、voice、video、file 四种，说的是「素材的用途类别」，不是文件扩展名。CSV、Excel、PDF 都填 `file`。40005 在全局错误码里是「不合法的type参数」。⚠️ 真实服务器未实测。

### 改坏 3：用 JSON 发文件

照前面各章的习惯，把文件放进匿名对象用 `PostAsJsonAsync` 发：

```csharp
var resp = await http.PostAsJsonAsync($"media/upload?access_token={token}&type=file", new { media = bytes });
```

运行结果（模拟接口实测）：

```
{"errcode":44001,"errmsg":"empty media data, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=44001"}
```

模拟接口收到的请求体：

```
{"media":"77u/5aeT5ZCNLOi0puWPtyzmiYvmnLrlj7cs5omA5Zyo6YOo6ZeoLOiBjOS9jQrlkajlhassemhvdWJhLDEzOTAwMDAwMDA2LDIs6ZSA5ZSu5ZGYCg=="}
```

`System.Text.Json` 把 `byte[]` 序列化成了 Base64 字符串，85 字节变成 116 个字符。请求体不是 multipart，接口找不到文件部分。这就是 42.2 说的「上传文件不能用 JSON」。⚠️ 真实服务器的错误码未实测。

## 42.7 出错了怎么办

| errcode | 含义 | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 41001 | 缺少 access_token 参数 | 网址里 `access_token=` 拼错 | 检查网址 | ✅ 真实服务器 |
| 40014 | 不合法的 access_token | token 复制错 | 重新调 `gettoken` | ✅ 真实服务器 |
| 44001 | 多媒体文件为空 | 文件部分的名字不是 `media`；用了 JSON 请求体 | 按 42.5 的写法 | 模拟接口；⚠️ 真实服务器未实测 |
| 40005 | 不合法的 type 参数 | type 写成了扩展名，或者没写 | 写 `type=file` | 模拟接口；⚠️ 真实服务器未实测 |
| 40006 | 不合法的文件大小 | 文件不超过 5 个字节，比如空文件 | 检查文件内容 | 模拟接口；⚠️ 真实服务器未实测 |
| 45001 | 多媒体文件大小超过限制 | 普通文件超过 20MB（图片、语音的上限两处文档说法不同，见 42.3） | 拆成几个文件 | ⚠️ 未实测 |
| 40004 | 不合法的媒体文件类型 | 比如 type=image 却传了 CSV | type 和文件格式对应 | ⚠️ 未实测 |
| 48002 | API 接口无权限调用 | 这个 Secret 不能调上传接口 | 改用自建应用的 Secret 上传（42.3 权限） | ⚠️ 未实测 |
| 60020 | 不安全的访问 IP | 公网 IP 不在企业可信IP里 | 第 4 章 | ⚠️ 未实测 |

真实服务器的两行是用 curl 带假 access_token 上传一个文件实测的：

```
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797438982356212174194745], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
{"errcode":41001,"errmsg":"access_token missing, hint: [1797438983494184092781787], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=41001"}
```

错误码的含义依据官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)（内容已转述）。

---

## 🧱 类比

| 企业微信 | 你熟悉的做法 |
|---|---|
| multipart/form-data 请求体 | WebForm 里 `enctype="multipart/form-data"` 的表单；服务器端的 `Request.Files["media"]` 就是按名字 `media` 取文件 |
| `media_id` | 快递柜的取件码：东西先放进柜子，把码告诉别人，别人凭码取件。过期了柜子会清空 |
| 3 天有效期 | SQL Server 里 `tempdb` 的临时表：用完就没，不能当正式数据存 |
| `MultipartFormDataContent` | 相当于自动帮你拼好分隔线的 `StringBuilder`，你只负责往里放各个部分 |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 返回 44001，文件明明传了 | `form.Add` 的名字写成了 `file`、`upload` 等，不是 `media` | 名字写 `media` |
| 用 `PostAsJsonAsync` 上传，一直报错 | JSON 只能装文字，`byte[]` 变成了 Base64 字符串（42.6 改坏 3） | 用 `MultipartFormDataContent` + `PostAsync` |
| 判断 `errmsg == "ok"`，上传成功也当失败 | 文档示例里上传成功的 errmsg 是空字符串 | 只判断 `errcode == 0` |
| 上周上传的 media_id 今天导入时报错（全局错误码里对应的是 40007「不合法的media_id参数」，⚠️ 未实测） | media_id 只有 3 天有效 | 上传和导入放在同一个程序里连着做 |
| `(long)result["created_at"]` 抛异常 | 文档示例里 created_at 是字符串 `"1380000000"`，不是数字 | 先 `(string)` 再 `long.Parse`（练习 2）。⚠️ 真实服务器返回的是字符串还是数字未实机验证 |
| 返回 40005，代码里明明写了 type | type 被当成表单字段放进了 multipart 请求体（`form.Add(new StringContent("file"), "type")`），网址上没写 | type 是网址参数，写在网址的 `?` 后面 |

## 🎯 动手练习

### 练习 1：用 StreamContent 上传

把第 2 步的 `ByteArrayContent` 换成 `StreamContent`：用 `File.OpenRead` 打开文件，边读边上传，`filelength` 从文件流取。

**验收标准**：

- 程序里没有 `File.ReadAllBytes`；
- 输出 `已上传 85 字节，media_id：……`；
- 文件在程序结束前被关闭（用 `using`）。

### 练习 2：算出 media_id 什么时候过期

在第 2 步的基础上，上传成功后把 `created_at` 转成本地时间，输出上传时间和过期时间（上传时间加 3 天），格式 `yyyy-MM-dd HH:mm:ss`。

**验收标准**：

- 输出三行：media_id、上传时间、过期时间；
- 过期时间正好比上传时间晚 3 天。

提示：`DateTimeOffset.FromUnixTimeSeconds`。

卡住了看文末参考答案。

## 📌 一句话总结

上传文件用 multipart/form-data，部分名叫 media、type=file，拿到的 media_id 只管 3 天。

## 下一章

文件能上传了。第 43 章讲 [异步增量导入成员](ch43-async-sync-users.md)：按官方模板生成 CSV，上传后交给 `batch/syncuser`，再用 `batch/getresult` 查询进度和每一行的结果。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：`StreamContent` 包住 `FileStream`，发送时一边读文件一边写进请求，不需要先把整个文件读进内存。2000 人的 CSV 很小，两种写法都行；文件大时 `StreamContent` 更省内存。

```csharp
// Ch42Demo\Program.cs（练习 1 参考答案：用 StreamContent 边读文件边上传）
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

// 先准备一个文件。实际工作中这个文件通常已经在磁盘上了
File.WriteAllLines("members.csv", new[]
{
    "姓名,账号,手机号,所在部门,职位",
    "周八,zhouba,13900000006,2,销售员",
}, new UTF8Encoding(true));

// ① 打开文件流，不把整个文件读进 byte[]。using 保证上传完关闭文件
await using var fs = File.OpenRead("members.csv");
var file = new StreamContent(fs);
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
file.Headers.ContentDisposition = new ContentDispositionHeaderValue("form-data")
{
    Name = "\"media\"",
    FileName = "\"members.csv\"",
};
// ② 文件长度从 FileStream.Length 取
file.Headers.ContentDisposition.Parameters.Add(new NameValueHeaderValue("filelength", fs.Length.ToString()));

string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.Add(file);

var resp = await http.PostAsync($"media/upload?access_token={token}&type=file", form);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;
Console.WriteLine($"已上传 {fs.Length} 字节，media_id：{result["media_id"]}");
```

模拟接口实测输出：

```
{"errcode":0,"errmsg":"","type":"file","media_id":"MOCK_MEDIA_0001_3a8asd892asd8asd","created_at":"1797439299"}
已上传 85 字节，media_id：MOCK_MEDIA_0001_3a8asd892asd8asd
```

`await using var fs` 让文件在程序结束时关闭。`FileStream` 可以回到开头重读，所以像第 2 步那样先 `ReadAsStringAsync` 打印再发送也没问题（实测：先读出 250 个字符，再上传，模拟接口收到的文件内容完整）。网络流之类不能回头的流就只能读一次。

### 练习 2 参考答案

思路：`created_at` 是字符串，先 `long.Parse`；`FromUnixTimeSeconds` 得到 UTC 时间，`ToLocalTime()` 转成电脑所在时区，再 `AddDays(3)`。

```csharp
// Ch42Demo\Program.cs（练习 2 参考答案：上传后算出 media_id 什么时候过期）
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

File.WriteAllLines("members.csv", new[]
{
    "姓名,账号,手机号,所在部门,职位",
    "周八,zhouba,13900000006,2,销售员",
}, new UTF8Encoding(true));
byte[] bytes = File.ReadAllBytes("members.csv");

var file = new ByteArrayContent(bytes);
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
file.Headers.ContentDisposition = new ContentDispositionHeaderValue("form-data")
{
    Name = "\"media\"",
    FileName = "\"members.csv\"",
};
file.Headers.ContentDisposition.Parameters.Add(new NameValueHeaderValue("filelength", bytes.Length.ToString()));

string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.Add(file);

var resp = await http.PostAsync($"media/upload?access_token={token}&type=file", form);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }

// ① created_at 在文档示例里是字符串形式的数字，先转成 long
long createdAt = long.Parse((string)result["created_at"]!);

// ② Unix 时间戳（从 1970-01-01 UTC 起的秒数）转成本地时间，加 3 天就是过期时间
var uploaded = DateTimeOffset.FromUnixTimeSeconds(createdAt).ToLocalTime();
Console.WriteLine($"media_id：{result["media_id"]}");
Console.WriteLine($"上传时间：{uploaded:yyyy-MM-dd HH:mm:ss}");
Console.WriteLine($"过期时间：{uploaded.AddDays(3):yyyy-MM-dd HH:mm:ss}（3 天内有效）");
```

模拟接口实测输出（沙箱的时区是 UTC，在北京时间的电脑上会显示晚 8 小时的时间）：

```
media_id：MOCK_MEDIA_0001_3a8asd892asd8asd
上传时间：2026-12-16 16:41:42
过期时间：2026-12-19 16:41:42（3 天内有效）
```

文档只写了「3 天内有效」，没写是按 72 小时算还是按自然日算。⚠️ 未核实，所以别卡着过期时间用，上传后马上交给导入接口。
