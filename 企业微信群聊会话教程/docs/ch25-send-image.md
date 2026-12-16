# 第 25 章 发图片

## 这一章解决什么问题

第 24 章把一张柱状图上传到企业微信，拿到了 media_id，但群里什么也没看到：上传只是把文件交给服务器保管，没有发给任何人。

这一章把两次调用串起来：先 `media/upload` 上传，马上用返回的 media_id 调 `appchat/send`，把图片发进 2026年超声项目群。程序跑完，张三、李四、王五的企业微信里就能看到这张图。

## 开始之前

- 前面几章你已经会了：
  - 第 19 章：`appchat/send` 的请求体是 chatid + msgtype + 和 msgtype 同名的字段；
  - 第 24 章：用 `MultipartFormDataContent` 上传文件，取得 media_id（本章直接用第 24 章第 2 步的上传代码）。
- 准备一张 PNG 或 JPG 图片，改名 `sales-chart.png`，放进项目文件夹。配套代码的 `code/ch25/files/` 里有。
- 模拟接口和本书示例里已经有群 `proj2026`（2026年超声项目群，张三、李四、王五）。用真实企业时，换成你在第 7–9 章建好并存进数据库的 chatid。
- 本章预计用时：30 分钟。

本章的新概念只有一个：**图片消息 `image`**。其余都是第 19、24 章的组合。

---

## 25.1 图片消息是什么

**白话定义**：图片消息（msgtype 为 `image`）是 `appchat/send` 的一种消息类型，请求里只写一个 media_id，群成员看到的是一张图片，发送者显示为应用「群通知助手」。

**用在什么场景**：

| 场景 | 说明 |
|---|---|
| 每天把报表截图发到销售群 | 报表系统导出 PNG，程序上传后发送，大家在手机上直接看图，不用登录报表系统 |
| 发活动海报、产品图 | 设计好的图片原样发出，不压成链接 |
| 发二维码 | 例如会议签到二维码，成员长按识别（⚠ 群里长按识别二维码未实机验证） |

**什么时候不该用**：

| 情况 | 更合适的做法 |
|---|---|
| 图片要配标题和说明，点开跳到详情页 | 第 23 章的图文消息 `news`：有标题、描述、跳转链接，图片用网址 |
| 发的是要保存、打印的原图或 PDF | 第 26 章的文件消息 `file`，成员可以下载原文件 |
| 一句话就能说清楚 | 第 19 章的文本消息，不用做图 |
| 图片超过 10MB，或者是 BMP、GIF | 图片素材只支持 JPG、PNG，最大 10MB（第 24 章 24.2）。先转换、压缩；或者改用 `file` 发 |

### 原理：两次调用，第 1 次的返回值是第 2 次的参数

![发图片 = 两次调用：第 1 次的返回值，是第 2 次的参数](images/ch25-01-两次调用串起来.png)

程序里的数据流向只有一条：上传返回的 `media_id` 存进变量 `mediaId`，再放进发送请求的 `image.media_id`。两次调用之间要检查一次 errcode：上传失败时没有 media_id，发送这一步就不该再做。

```mermaid
graph TB
    A["取 access_token"] --> B["① media/upload<br/>type=image"]
    B --> C{"上传 errcode 是 0？"}
    C -- 否 --> D["输出「上传失败」<br/>程序结束"]
    C -- 是 --> E["mediaId = media_id"]
    E --> F["② appchat/send<br/>msgtype=image"]
    F --> G{"发送 errcode 是 0？"}
    G -- 否 --> H["输出「发送失败」"]
    G -- 是 --> I["群成员收到图片"]
```

用 SQL Server 对照：这很像先 `INSERT` 一行主表取回 `SCOPE_IDENTITY()`，再用这个 ID 插明细表。主表插失败就没有 ID，明细表也不该插。

## 25.2 接口原始格式

地址和第 19 章一样：

```
POST https://qyapi.weixin.qq.com/cgi-bin/appchat/send?access_token=ACCESS_TOKEN
```

请求体（官方文档的图片消息示例）：

```json
{
  "chatid": "CHATID",
  "msgtype": "image",
  "image": {
    "media_id": "MEDIAID"
  },
  "safe": 0
}
```

| 参数 | 必填 | 说明 |
|---|---|---|
| chatid | 是 | 群的 chatid，必须是本应用建的群 |
| msgtype | 是 | 固定写 `image` |
| image.media_id | 是 | 图片的 media_id，用第 24 章的上传临时素材接口取得 |
| safe | 否 | 是否保密消息：0 否，1 是，默认 0。第 26 章讲 |

`image` 里**只有 media_id 一个字段**，没有标题、说明文字。返回和其他消息类型一样：

```json
{ "errcode": 0, "errmsg": "ok" }
```

权限和限制与第 19 章相同：只有自建应用能调，应用可见范围必须是根部门，只能发到本应用建的群；发送量按人次计算（第 29 章）。格式依据官方文档 [应用推送消息](https://developer.work.weixin.qq.com/document/path/90248)（内容已转述）。

## 25.3 第 1 步：上传 → 发送

### 建项目

```
PS D:\wecom-chat> dotnet new console -n Ch25Demo
```

把 `sales-chart.png` 复制到 `D:\wecom-chat\Ch25Demo\`。

### 代码

`Program.cs` 整个替换成：

```csharp
// Ch25Demo\Program.cs（第 1 步：上传图片 → 把 media_id 发到 2026年超声项目群）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）。上传和发送用同一个 token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 第 1 次调用：上传图片，换回 media_id（第 24 章第 2 步的写法）
byte[] bytes = File.ReadAllBytes("sales-chart.png");
var file = new ByteArrayContent(bytes);
file.Headers.TryAddWithoutValidation("Content-Disposition",
    $"form-data; name=\"media\"; filename=\"sales-chart.png\"; filelength={bytes.Length}");
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.Add(file);

var upResp = await http.PostAsync($"media/upload?access_token={token}&type=image", form);
var upJson = await upResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)upJson!["errcode"]! != 0) { Console.WriteLine("上传失败：" + upJson.ToJsonString()); return; }
string mediaId = (string)upJson["media_id"]!;
Console.WriteLine($"① 上传成功，media_id：{mediaId}");

// ③ 第 2 次调用：发图片消息。msgtype 是 image，同名字段 image 里只有 media_id
var sendResp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "image",
    image = new { media_id = mediaId },
    safe = 0,                      // 0 普通消息（默认值，可以不写）；1 保密消息，第 26 章讲
}, json);
var sendJson = await sendResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)sendJson!["errcode"]! != 0) { Console.WriteLine("发送失败：" + sendJson.ToJsonString()); return; }
Console.WriteLine("② 图片已发到 proj2026（2026年超声项目群）");
```

### 运行

```
PS D:\wecom-chat\Ch25Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
① 上传成功，media_id：MOCK_MEDIA_0001_3a8asd892asd8asd
② 图片已发到 proj2026（2026年超声项目群）
```

模拟接口按顺序收到了 3 个请求（`SHOWMOCK=1` 实测，上传请求里的图片字节省略）：

```
GET /cgi-bin/gettoken?corpid=ww1234567890abcdef&corpsecret=%E8%87%AA%E5%BB%BA%E5%BA%94%E7%94%A8%E7%9A%84Secret
POST /cgi-bin/media/upload?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef&type=image
    （multipart 请求体：name="media"; filename="sales-chart.png"; filelength=567，后面是图片字节）
POST /cgi-bin/appchat/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef
    {"chatid":"proj2026","msgtype":"image","image":{"media_id":"MOCK_MEDIA_0001_3a8asd892asd8asd"},"safe":0}
```

两次 POST 用的是同一个 token，发送请求里的 media_id 正是上传返回的那个。⚠ 真实企业的成功输出未实机验证。

### 群里看到什么

![图片消息在群里大致的样子](images/ch25-02-群里显示效果.png)

这是示意图，实际界面以企业微信为准。手机和电脑客户端上的实际显示效果 ⚠ 未实机验证。

## 25.4 拆解

代码注释里的 ①②③ 是程序的三段（取 token、上传、发送）；屏幕输出里的 ①② 只数两次接口调用（上传、发送），取 token 那一步成功时不输出。两套编号不是一回事，对不上不用奇怪。

| 代码 | 作用 |
|---|---|
| 上传那一段 | 和第 24 章第 2 步一样，只是返回值从 `result` 换成了变量名 `upJson`，和后面的 `sendJson` 区分开 |
| `if (… != 0) { Console.WriteLine("上传失败：" + …); return; }` | 上传失败就结束，不再发送。输出里写明是哪一步失败，排查时不用猜 |
| `string mediaId = (string)upJson["media_id"]!;` | 把 media_id 取成 `string`。`JsonNode` 直接放进匿名对象也能序列化，但取成 string 后意思更清楚，也方便打印 |
| `msgtype = "image"` + `image = new { media_id = mediaId }` | msgtype 写什么，就要有一个同名的字段装内容（第 19 章）。匿名对象的属性名 `media_id` 就是 JSON 里的字段名，带下划线照写 |
| `safe = 0` | 普通消息。默认值就是 0，不写也一样；写出来是为了提醒你还有保密消息这个选项（第 26 章） |
| `PostAsync` 和 `PostAsJsonAsync` | 上传发的是 multipart，用 `PostAsync`；发送发的是 JSON，用 `PostAsJsonAsync`。同一个 `HttpClient` 两种都能发 |

和第 23 章的图文消息比一比：

| | 图文消息 `news`（第 23 章） | 图片消息 `image`（本章） |
|---|---|---|
| 图片从哪来 | `picurl` 写网址，服务器自己去下载 | 先上传，写 media_id |
| 调几次接口 | 1 次 | 2 次 |
| 能不能带文字 | 能：标题、描述 | 不能，只有图片 |
| 点开后 | 跳到 `url` 指定的网页 | 看大图 |
| 图片要放在网上吗 | 要，而且手机能访问到 | 不用，在你电脑上就行 |

## 25.5 改坏一处试试

都在第 1 步的代码上改。

### 改坏 1：media_id 写错

把发送请求里的 media_id 后面多拼一个字母：

```csharp
    image = new { media_id = mediaId + "x" },
```

运行结果（模拟接口实测）：

```
① 上传成功，media_id：MOCK_MEDIA_0001_3a8asd892asd8asd
发送失败：{"errcode":40007,"errmsg":"invalid media_id, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40007"}
```

上传成功了，发送却失败：服务器按 media_id 找不到文件。40007 在全局错误码里是「不合法的media_id参数」。实际工作中，多半是变量用错了（比如上传了两个文件，发送时写成了另一个的 media_id），或者从别处复制 media_id 时少复制了几个字符。⚠ 真实服务器未实测。

### 改坏 2：用 3 天前记下的 media_id

有人图省事，把以前上传得到的 media_id 直接写死在程序里，跳过上传。这里用官方文档示例里的那个 media_id 代替「一个早就过期的编号」：

```csharp
    image = new { media_id = "1G6nrLmr5EC3MMb_-zK1dDdzmd0p7cNliYu9V5w7o8K0" },
```

运行结果（模拟接口实测）：

```
① 上传成功，media_id：MOCK_MEDIA_0001_3a8asd892asd8asd
发送失败：{"errcode":40007,"errmsg":"invalid media_id, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40007"}
```

模拟接口不认识这个编号，返回 40007。真实服务器上，过期的 media_id 返回什么错误码需要等 3 天才能验证，⚠ 未实测；按全局错误码的说明，最可能也是 40007。不管返回什么，结论一样：**media_id 不能存起来以后用**，每次发送前重新上传。

### 改坏 3：msgtype 和字段名对不上

msgtype 还是 `image`，装内容的字段却写成了 `picture`：

```csharp
    picture = new { media_id = mediaId },
```

运行结果（模拟接口实测）：

```
① 上传成功，media_id：MOCK_MEDIA_0001_3a8asd892asd8asd
发送失败：{"errcode":40035,"errmsg":"invalid parameter, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40035"}
```

服务器看 msgtype 是 image，就去找名叫 `image` 的字段，找不到。40035 在全局错误码里是「不合法的参数」。⚠ 真实服务器返回哪个错误码未实测（也可能是 41006「缺少media_id参数」）。C# 编译器不会帮你发现这种错误：匿名对象的属性名随便写都能编译通过。

## 25.6 出错了怎么办

| errcode | 含义 | 哪一步 | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|---|
| 40014 | 不合法的 access_token | 上传或发送 | token 不对 | 重新调 `gettoken` | ✅ 真实服务器 |
| 41001 | 缺少 access_token 参数 | 上传或发送 | 地址里没有 `access_token=` | 检查地址 | ✅ 真实服务器 |
| 40005、40006、44001 | type 不对、文件太小、没有 media 部分 | 上传 | 见第 24 章 24.5 | 见第 24 章 | 模拟接口；⚠ 真实服务器未实测 |
| 40004 | 不合法的媒体文件类型 | 上传 | type=image 传了 BMP、GIF、PDF | 只传 JPG、PNG（练习 1 在本地先检查） | ⚠ 未实测 |
| 40007 | 不合法的 media_id 参数 | 发送 | media_id 写错、过期 | 用刚上传返回的 media_id | 模拟接口；⚠ 真实服务器未实测 |
| 40035 | 不合法的参数 | 发送 | 字段名和 msgtype 对不上 | msgtype 写 image，字段也叫 image | 模拟接口；⚠ 真实服务器未实测 |
| 41006 | 缺少 media_id 参数 | 发送 | `image` 里没写 media_id（⚠ 是否返回这个码未实测） | 补上 media_id | ⚠ 未实测 |
| 86003 | chatid 不存在 | 发送 | chatid 写错 | 从数据库取 chatid（第 9 章） | ⚠ 未实测 |
| 86008 | 非法操作非自己创建的群 | 发送 | 发到了别的应用建的群 | 只能发本应用建的群 | ⚠ 未实测 |

✅ 的两行是用 curl 带假 token 调 `appchat/send` 实测的。先把 25.2 的图片消息请求体存成当前目录下的 `img.json`，`-d @img.json` 表示「请求体从这个文件读」：

```
$ curl -s -X POST -H "Content-Type: application/json" -d @img.json "https://qyapi.weixin.qq.com/cgi-bin/appchat/send?access_token=abc123"
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797455206617340980856677], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
$ curl -s -X POST -H "Content-Type: application/json" -d @img.json "https://qyapi.weixin.qq.com/cgi-bin/appchat/send"
{"errcode":41001,"errmsg":"access_token missing, hint: [1797455207414940942865399], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=41001"}
```

把第 1 步的程序改成跳过 gettoken、用假 token 连真实服务器运行，输出 `上传失败：{"errcode":40014,…}`，程序在第一次调用后就停下，没有去发送，这正是两次调用之间那次检查的作用。

错误码的含义依据官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)（内容已转述）。

---

## 🧱 类比

发图片像**寄存行李再托人去取**：

| 寄存行李 | 发图片 |
|---|---|
| 把行李交给寄存处，拿到一张牌子 | `media/upload` 把图片交给服务器，拿到 media_id |
| 把牌子交给朋友，朋友凭牌子取行李 | 把 media_id 写进 `appchat/send`，服务器凭它把图片推给群成员 |
| 寄存处只保管 3 天 | media_id 3 天有效 |
| 牌子上的号码抄错了，取不到 | media_id 写错，40007 |

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 上传失败了，程序还接着发送，报一个看不懂的错 | 两次调用之间没检查 errcode，media_id 是 null | 上传后先检查 errcode，失败就 `return` |
| 第一次运行正常，把 media_id 抄进代码，几天后报错 | media_id 3 天后失效 | 每次运行都重新上传 |
| 图片消息想带一句说明，找不到放文字的字段 | `image` 只有 media_id | 再发一条文本消息（练习 1），或者改用第 23 章的图文消息 |
| 上传用 `type=file`，发送用 `msgtype=image`，群里显示不对 | 两处类型要对应：发图片就用 `type=image` 上传 | ⚠ 真实服务器怎样处理未实测；模拟接口不检查这一点，照样返回成功 |
| 字段写成 `mediaId` 或 `MediaId`，返回参数错误 | JSON 字段名是 `media_id`，大小写和下划线都要一致（第 5 章） | 匿名对象里写 `media_id = …` |

## 🎯 动手练习

### 练习 1：把报表截图发到群里

报表系统每天导出一张截图 `report-20261216.png`（配套代码 `code/ch25/files/` 里有）。写一个程序：

1. 上传前在本地检查：文件存在、扩展名是 `.png`/`.jpg`/`.jpeg`、大小大于 5 字节且不超过 10MB，不合格就输出原因并结束，不调接口；
2. 上传并发到 proj2026；
3. 图片发出后，再发一条文字说明「以上是 12 月 16 日的销售日报截图，有问题请在群里提出。」。

**验收标准**：

- 正常时输出 `已把 report-20261216.png（558 字节）和文字说明发到 proj2026`；
- 把文件名改成 `report-20261216.bmp`，程序输出「图片消息只支持 JPG、PNG」并结束，模拟接口没有收到上传请求。

### 练习 2：同一张图发到两个群，只上传一次

把 `sales-chart.png` 同时发到 proj2026 和 notice01（销售部通知群）。

**验收标准**：

- 整个程序只调一次 `media/upload`，调两次 `appchat/send`；
- 每个群输出一行「发送成功」或「发送失败」，一个群失败时另一个群照样发。

卡住了看文末参考答案。

## 📌 一句话总结

发图片是两次调用：上传拿 media_id，检查成功后马上用它发 image 消息。

## 下一章

图片之外，日报 Excel、合同 PDF 也常要发进群里。第 26 章 [发文件和保密消息](ch26-send-file.md) 用同样的两步发文件，并讲 `safe = 1` 的保密消息和中文文件名。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：检查放在最前面，连 access_token 都不取，不合格的文件不会产生任何网络请求。扩展名用 `ToLowerInvariant()` 转小写再比较，`.PNG` 也能通过。图片消息没有文字字段，说明文字只能另发一条文本消息；第二条失败时提示「图片已发出」，让人知道不用重发图片。

```csharp
// Ch25Demo\Program.cs（练习 1 参考答案：上传前先检查报表截图，发图片再补一句文字说明）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

// ① 先在本地检查文件，不合格就不调接口：存在、是 JPG/PNG、大于 5 字节、不超过 10MB
string picture = "report-20261216.png";
if (!File.Exists(picture)) { Console.WriteLine($"找不到 {picture}"); return; }
string ext = Path.GetExtension(picture).ToLowerInvariant();
if (ext is not (".png" or ".jpg" or ".jpeg")) { Console.WriteLine($"图片消息只支持 JPG、PNG，{picture} 是 {ext}"); return; }
long size = new FileInfo(picture).Length;
if (size <= 5 || size > 10 * 1024 * 1024) { Console.WriteLine($"{picture} 有 {size} 字节，要大于 5 字节、不超过 10MB"); return; }

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ② 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ③ 上传（第 24 章第 2 步的写法，文件名换成变量）
byte[] bytes = File.ReadAllBytes(picture);
var file = new ByteArrayContent(bytes);
file.Headers.TryAddWithoutValidation("Content-Disposition",
    $"form-data; name=\"media\"; filename=\"{picture}\"; filelength={bytes.Length}");
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.Add(file);

var upResp = await http.PostAsync($"media/upload?access_token={token}&type=image", form);
var upJson = await upResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)upJson!["errcode"]! != 0) { Console.WriteLine("上传失败：" + upJson.ToJsonString()); return; }
string mediaId = (string)upJson["media_id"]!;

// ④ 发图片
var sendResp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "image",
    image = new { media_id = mediaId },
}, json);
var sendJson = await sendResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)sendJson!["errcode"]! != 0) { Console.WriteLine("发送图片失败：" + sendJson.ToJsonString()); return; }

// ⑤ 图片消息不能带文字，紧接着发一条文本说明（第 19 章）
var textResp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "text",
    text = new { content = "以上是 12 月 16 日的销售日报截图，有问题请在群里提出。" },
}, json);
var textJson = await textResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)textJson!["errcode"]! != 0) { Console.WriteLine("图片已发出，文字说明发送失败：" + textJson.ToJsonString()); return; }
Console.WriteLine($"已把 {picture}（{size} 字节）和文字说明发到 proj2026");
```

模拟接口实测输出：

```
已把 report-20261216.png（558 字节）和文字说明发到 proj2026
```

模拟接口按顺序收到 gettoken、`media/upload?type=image`、`appchat/send`（msgtype image）、`appchat/send`（msgtype text）四个请求。

把代码里的文件名改成 `report-20261216.bmp`（并准备一个同名文件）后实测：

```
图片消息只支持 JPG、PNG，report-20261216.bmp 是 .bmp
```

这次模拟接口一个请求也没收到。BMP 要发的话，可以先转成 PNG，或者按第 26 章当文件发。

### 练习 2 参考答案

思路：上传放在循环外面，只做一次；循环里只换 chatid。一个群发送失败用 `continue` 跳到下一个群，不用 `return` 结束整个程序。

```csharp
// Ch25Demo\Program.cs（练习 2 参考答案：同一张图发到两个群，只上传一次）
using System.Net.Http.Headers;
using System.Net.Http.Json;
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

// ② 上传一次（第 24 章第 2 步的写法）
byte[] bytes = File.ReadAllBytes("sales-chart.png");
var file = new ByteArrayContent(bytes);
file.Headers.TryAddWithoutValidation("Content-Disposition",
    $"form-data; name=\"media\"; filename=\"sales-chart.png\"; filelength={bytes.Length}");
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.Add(file);

var upResp = await http.PostAsync($"media/upload?access_token={token}&type=image", form);
var upJson = await upResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)upJson!["errcode"]! != 0) { Console.WriteLine("上传失败：" + upJson.ToJsonString()); return; }
string mediaId = (string)upJson["media_id"]!;
Console.WriteLine($"上传 1 次，media_id：{mediaId}");

// ③ 同一个 media_id 发到两个群。一个群失败不影响另一个群，所以失败时 continue，不 return
foreach (string chatId in new[] { "proj2026", "notice01" })
{
    var sendResp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
    {
        chatid = chatId,
        msgtype = "image",
        image = new { media_id = mediaId },
    }, json);
    var sendJson = await sendResp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)sendJson!["errcode"]! != 0) { Console.WriteLine($"{chatId} 发送失败：{sendJson.ToJsonString()}"); continue; }
    Console.WriteLine($"{chatId} 发送成功");
}
```

模拟接口实测输出：

```
上传 1 次，media_id：MOCK_MEDIA_0001_3a8asd892asd8asd
proj2026 发送成功
notice01 发送成功
```

`SHOWMOCK=1` 看到模拟接口只收到 1 个 `media/upload`，后面两个 `appchat/send` 的 media_id 相同，chatid 分别是 proj2026 和 notice01。注意人次：proj2026 有 3 人、notice01 有 3 人，这次一共算 6 人次（第 29 章）。
