# 第 20 章 发图片

> 返回 [目录](../README.md)

## 这一章解决什么问题

第 19 章把一个文件传到了企业微信，拿到了 media_id，可是没有人收到任何东西：上传只是把文件交给服务器保管，没有发给谁。

这一章把两次调用串起来：先 `media/upload?type=image` 上传一张销售图表，再用返回的 media_id 调 `message/send` 发图片消息（msgtype `image`）给销售部。程序跑完，张三、李四、王五、赵六在「通知助手」的会话里就能看到这张图。

## 开始之前

- 前面几章你已经会了：
  - 第 5–8 章：取 access_token、`message/send` 的请求体结构、判断结果；
  - 第 10 章：`toparty` 发给部门，销售部的部门 ID 是 2，包含下级部门华东区；
  - 第 19 章：用 `MultipartFormDataContent` 上传临时素材，取得 media_id。本章的上传代码和第 19 章相同，不再逐行讲。
- 准备一张 PNG 或 JPG 图片，改名 `sales-chart.png`，放进项目文件夹 `D:\wecom-msg\Ch20Demo\`。配套代码 `code/ch20/Step1-UploadAndSend/` 里有一张 567 字节的柱状图。
- 程序按相对路径读文件，所以要在项目文件夹里用 `dotnet run` 运行。在 VS 2026 里按 F5 时，程序的当前目录是 `bin\Debug\net10.0`，要在「解决方案资源管理器」里选中图片，把属性「复制到输出目录」设为「如果较新则复制」（⚠ 未实机验证）。
- 本章预计用时：30 分钟。

本章的新概念只有一个：**图片消息 `image`**。其余都是第 8、19 章的组合。

---

## 20.1 图片消息是什么

**白话定义**：图片消息是 `message/send` 的一种消息类型，请求里只写一个 media_id，接收人在应用会话里看到一张图片，点开看大图。

**用在什么场景**：

| 场景 | 说明 |
|---|---|
| 每天把报表截图发给销售部 | 报表系统导出 PNG，程序上传后发送，大家在手机上直接看图，不用登录报表系统 |
| 发活动海报、产品图 | 设计好的图片原样发出 |
| 发签到二维码、排班表截图 | 接收人存图或长按识别（⚠ 长按识别二维码未实机验证） |

**什么时候不该用**：

| 情况 | 更合适的做法 |
|---|---|
| 图片要配标题和说明，点开跳到详情页 | 第 18 章的图文消息 `news`，图片写网址 |
| 发的是要保存、打印的原图或 PDF | 第 21 章的文件消息 `file`，接收人可以下载原文件 |
| 图片超过 10MB，或者是 BMP、GIF | 图片素材只支持 JPG、PNG，最大 10MB（第 19 章）。先转换、压缩，或者改用 `file` 发（练习 2） |
| 一句话就能说清楚 | 第 15 章的文本消息，不用做图 |
| 图片内容敏感（工资、报价） | 加 `safe = 1` 发保密消息，第 21 章讲 |

### 原理：两次调用，第 1 次的返回值是第 2 次的参数

![发图片 = 两次调用：第 1 次的返回值是第 2 次的参数](images/ch20-01-两次调用串起来.png)

图里是本章程序的数据流向。上传返回的 `media_id` 存进变量 `mediaId`，再放进发送请求的 `image.media_id`。两次调用之间要检查一次 errcode：上传失败时没有 media_id，发送就不该再做。

```mermaid
graph TB
    A["取 access_token"] --> B["① media/upload<br/>type=image"]
    B --> C{"上传 errcode 是 0？"}
    C -- 否 --> D["输出「上传失败」<br/>程序结束"]
    C -- 是 --> E["mediaId = media_id"]
    E --> F["② message/send<br/>msgtype=image"]
    F --> G{"发送 errcode 是 0？"}
    G -- 否 --> H["输出「发送失败」"]
    G -- 是 --> I["销售部成员收到图片"]
```

用 SQL Server 对照：这像先 `INSERT` 主表取回 `SCOPE_IDENTITY()`，再用这个 ID 插明细表。主表插失败就没有 ID，明细表也不该插。

## 20.2 接口原始格式

### 请求

```
POST https://qyapi.weixin.qq.com/cgi-bin/message/send?access_token=ACCESS_TOKEN
```

请求体（照官方文档的图片消息示例，接收人换成本书的示例数据）：

```json
{
  "toparty": "2",
  "msgtype": "image",
  "agentid": 1000002,
  "image": {
    "media_id": "MEDIA_ID"
  },
  "safe": 0,
  "enable_duplicate_check": 0,
  "duplicate_check_interval": 1800
}
```

| 参数 | 必填 | 说明 |
|---|---|---|
| touser / toparty / totag | 三者不能同时为空 | 接收人，和第 8–12 章一样 |
| msgtype | 是 | 固定写 `image` |
| agentid | 是 | 应用的 AgentId，整数 |
| image.media_id | 是 | 图片的 media_id，调上传临时素材接口取得（第 19 章） |
| safe | 否 | 0 可对外分享（默认），1 不能分享且显示水印。第 21 章讲 |
| enable_duplicate_check、duplicate_check_interval | 否 | 重复消息检查，第 26 章讲 |

`image` 里**只有 media_id 一个字段**，没有标题、说明文字。

图片素材本身的限制在上传时检查（第 19 章，官方文档 [上传临时素材](https://developer.work.weixin.qq.com/document/path/90253)，内容已转述）：

| 限制 | 内容 |
|---|---|
| 格式 | JPG、PNG |
| 大小 | 大于 5 个字节，不超过 10MB |
| 有效期 | media_id 3 天内有效 |
| 共享 | 同一企业内的应用之间可以共用 media_id |

### 返回

和其他消息类型一样（第 7 章）：

```json
{
  "errcode": 0,
  "errmsg": "ok",
  "invaliduser": "",
  "invalidparty": "",
  "invalidtag": "",
  "unlicenseduser": "",
  "msgid": "xxxx"
}
```

| 字段 | 说明 |
|---|---|
| errcode、errmsg | 0 和 ok 表示请求被接受 |
| invaliduser、invalidparty、invalidtag、unlicenseduser | 没收到的人、部门、标签，第 13 章讲 |
| msgid | 消息 ID，撤回时用（第 28 章） |

格式依据官方文档 [发送应用消息](https://developer.work.weixin.qq.com/document/path/90236)（内容已转述）。

用 curl 带假 token 发上面的请求体（✅ 真实服务器，2026-12-17 实测）：

```
$ curl -s -X POST -H "Content-Type: application/json" -d '{"touser":"zhangsan","msgtype":"image","agentid":1000002,"image":{"media_id":"MEDIA_ID"}}' "https://qyapi.weixin.qq.com/cgi-bin/message/send?access_token=FAKE"
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797465710155543129971924], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
$ curl -s -X POST -H "Content-Type: application/json" -d '{"touser":"zhangsan","msgtype":"image","agentid":1000002,"image":{"media_id":"MEDIA_ID"}}' "https://qyapi.weixin.qq.com/cgi-bin/message/send"
{"errcode":41001,"errmsg":"access_token missing, hint: [1797465710560333665657972], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=41001"}
```

凭证最先被检查，media_id 是不是真的，这时服务器还没看。

## 20.3 第 1 步：上传 → 发送

### 建项目

```
PS D:\wecom-msg> dotnet new console -n Ch20Demo
```

把 `sales-chart.png` 复制到 `D:\wecom-msg\Ch20Demo\`。

### 代码

`Program.cs` 整个替换成：

```csharp
// Ch20Demo\Program.cs（第 1 步：上传销售图表 → 作为图片消息发给销售部）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）。上传和发送用同一个 token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 第 1 次调用：上传图片，换回 media_id（第 19 章讲过）
string fileName = "sales-chart.png";
byte[] bytes = File.ReadAllBytes(fileName);
var file = new ByteArrayContent(bytes);
file.Headers.TryAddWithoutValidation("Content-Disposition",
    $"form-data; name=\"media\"; filename=\"{fileName}\"; filelength={bytes.Length}");
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.Add(file);

var upResp = await http.PostAsync($"media/upload?access_token={token}&type=image", form);
var upJson = await upResp.Content.ReadFromJsonAsync<JsonNode>();
// 上传失败就没有 media_id，后面的发送不能再做
if ((int)upJson!["errcode"]! != 0) { Console.WriteLine($"上传失败：{upJson.ToJsonString(json)}"); return; }
string mediaId = (string)upJson["media_id"]!;
Console.WriteLine($"① 上传成功，media_id：{mediaId}");

// ③ 第 2 次调用：发图片消息。msgtype 是 image，同名字段 image 里只有 media_id 一项
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    toparty = "2",                 // 销售部（含下级部门华东区，第 10 章）
    msgtype = "image",
    agentid = agentId,
    image = new { media_id = mediaId },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ④ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"② 已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
```

### 运行

```
PS D:\wecom-msg\Ch20Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
① 上传成功，media_id：MOCK_MEDIA_0001_3a8asd892asd8asd
② 已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口收到的请求和投递日志（`SHOWMOCK=1` 实测，图片字节省略）：

```
GET /cgi-bin/gettoken?corpid=ww1234567890abcdef&corpsecret=%E9%80%9A%E7%9F%A5%E5%8A%A9%E6%89%8B%E7%9A%84Secret
POST /cgi-bin/media/upload?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef&type=image ------WeComBoundary8df5bd0bca91f22
Content-Disposition: form-data; name="media"; filename="sales-chart.png"; filelength=567
Content-Type: application/octet-stream
（567 字节的 PNG）
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"toparty":"2","msgtype":"image","agentid":1000002,"image":{"media_id":"MOCK_MEDIA_0001_3a8asd892asd8asd"}}
[收到] zhangsan 张三  image  sales-chart.png
[收到] lisi 李四  image  sales-chart.png
[收到] wangwu 王五  image  sales-chart.png
[收到] zhaoliu 赵六  image  sales-chart.png
```

两次 POST 用的是同一个 token，发送请求里的 media_id 正是上传返回的那个。`[收到]` 行是模拟接口的日志，后面的 `sales-chart.png` 是模拟接口按 media_id 查出的上传文件名，方便你看出发的是哪张图。孙七在根部门，不在销售部，也不在可见范围内，所以没有他（第 3 章）。真实企业里要到手机上看，⚠ 真实企业的成功输出未实机验证。

用真实服务器运行（`REAL=1`，示例企业 ID 是假的）：

```
{"errcode":40013,"errmsg":"invalid corpid, hint: [1797465765443032680162637], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

程序在取 token 这一步就停了，没有去上传。换成你自己的企业 ID 和 Secret 再运行。

### 手机上看到什么

![张三手机上看到的图片消息](images/ch20-02-手机上的图片消息.png)

示意图，实际界面以企业微信为准（⚠ 未实机验证）。图片出现在「通知助手」的会话里，因为 agentid 是 1000002。

## 20.4 拆解

| 代码 | 作用 |
|---|---|
| `using System.Net.Http.Headers;` | `MediaTypeHeaderValue` 在这个命名空间里，上传要用（第 19 章） |
| 第 ② 段上传 | 和第 19 章一样：`ByteArrayContent` 装文件字节，自己写 `Content-Disposition`，字段名 `media` |
| `&type=image` | 告诉服务器这是图片素材。服务器按图片的规则检查格式和大小 |
| `if (… != 0) { … return; }`（上传后） | 上传失败就结束，不再发送。输出写明是「上传失败」，排查时不用猜是哪一步 |
| `string mediaId = (string)upJson["media_id"]!;` | 取成 `string` 存起来，下一步用 |
| `msgtype = "image"` + `image = new { media_id = mediaId }` | msgtype 写什么，就要有一个同名字段装内容（第 8 章）。属性名 `media_id` 带下划线，照接口字段名写 |
| `toparty = "2"` | 部门 ID 也是字符串，多个用 `\|` 分隔（第 10 章） |
| `PostAsync` 和 `PostAsJsonAsync` | 上传发的是 multipart，用 `PostAsync`；发送发的是 JSON，用 `PostAsJsonAsync`。同一个 `HttpClient` 两种都能发 |

和第 18 章的图文消息比一比：

| | 图文消息 `news`（第 18 章） | 图片消息 `image`（本章） |
|---|---|---|
| 图片从哪来 | `picurl` 写网址，服务器自己去下载 | 先上传，写 media_id |
| 调几次接口 | 1 次 | 2 次 |
| 能不能带文字 | 能：标题、描述 | 不能，只有图片 |
| 点开后 | 跳到 `url` 指定的网页 | 看大图 |
| 图片要放在公网上吗 | 要 | 不用，在你电脑上就行 |
| 能不能保密 | 不能（第 21 章） | 能，`safe = 1` |

## 20.5 改坏一处试试

都在第 1 步的代码上改，每次只改一处。

![上传时的 type 和发送时的 msgtype 必须是同一个词](images/ch20-03-type和msgtype要对应.png)

### 改坏 1：用几天前记下的 media_id

有人图省事，把以前上传得到的 media_id 写死在程序里，跳过上传直接发。这里用官方文档示例里的那个 media_id，代表「一个早就过期的编号」：

```csharp
    image = new { media_id = "1G6nrLmr5EC3MMb_-zK1dDdzmd0p7cNliYu9V5w7o8K0" },
```

运行结果（模拟接口实测）：

```
① 上传成功，media_id：MOCK_MEDIA_0001_3a8asd892asd8asd
发送失败：{"errcode":40007,"errmsg":"invalid media_id, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40007"}
```

40007 在全局错误码里是「不合法的media_id参数」。模拟接口不认识这个编号，所以返回 40007。真实服务器对过期的 media_id 返回什么，要等 3 天才能验证，⚠ 未实测；按全局错误码的说明，最可能也是 40007。不管返回什么，结论一样：**media_id 不能存起来长期用**，每次发送前重新上传，或者记下上传时间，超过 3 天就重传。

### 改坏 2：用 file 类型上传，再发图片

上传时把 `type=image` 写成了 `type=file`（例如从第 21 章的发文件程序复制过来，忘了改）：

```csharp
var upResp = await http.PostAsync($"media/upload?access_token={token}&type=file", form);
```

运行结果（模拟接口实测）：

```
① 上传成功，media_id：MOCK_MEDIA_0001_3a8asd892asd8asd
发送失败：{"errcode":40007,"errmsg":"invalid media_id, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40007"}
```

上传是成功的：PNG 当普通文件上传完全合法。问题出在发送：这个 media_id 登记的是「文件素材」，拿来发图片消息就对不上。全局错误码 40007 的帮助写明，媒体文件类型要符合接口要求，例如发图片消息时不能用音频文件的 media_id（内容已转述）。模拟接口照这一条检查 type 和 msgtype 是否一致。⚠ 真实服务器对「file 素材发 image」是否返回 40007 未实测。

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

服务器看 msgtype 是 image，就去找名叫 `image` 的字段，找不到。40035 是「不合法的参数」。⚠ 真实服务器返回哪个错误码未实测（也可能是 41006「缺少media_id参数」）。C# 编译器发现不了这种错误：匿名对象的属性名写什么都能编译通过。

## 20.6 出错了怎么办

| errcode | 含义 | 哪一步 | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|---|
| 40013 | 不合法的 CorpID | 取 token | 企业 ID 写错 | 到管理后台「我的企业」复制（第 2 章） | ✅ 真实服务器 |
| 40014 | 不合法的 access_token | 上传或发送 | token 不对 | 重新调 gettoken | ✅ 真实服务器 |
| 41001 | 缺少 access_token 参数 | 上传或发送 | 地址里没有 `access_token=` | 检查地址 | ✅ 真实服务器 |
| 40005、40006、44001、45001 | type 不对、文件太小、没有 media 部分、文件太大 | 上传 | 见第 19 章 | 见第 19 章 | 模拟接口；⚠ 真实服务器未实测 |
| 40004 | 不合法的媒体文件类型 | 上传 | type=image 传了 BMP、GIF、PDF | 只传 JPG、PNG（练习 1 先在本地检查） | 模拟接口（第 22 章，`MOCK_MEDIA_FORMAT=1`）；⚠ 真实服务器未实测 |
| 40007 | 不合法的 media_id 参数 | 发送 | media_id 写错、过期，或上传时 type 不是 image | 用刚上传、type=image 返回的 media_id | 模拟接口；⚠ 真实服务器未实测 |
| 40035 | 不合法的参数 | 发送 | 字段名和 msgtype 对不上 | msgtype 写 image，字段也叫 image | 模拟接口；⚠ 真实服务器未实测 |
| 41006 | 缺少 media_id 参数 | 发送 | `image` 里没写 media_id | 补上 | 模拟接口；⚠ 真实服务器未实测 |
| 81013 | 接收人全部无效 | 发送 | 都不在可见范围内 | 回到第 3 章检查可见范围 | 模拟接口（第 13 章）；⚠ 真实服务器未实测 |

图片发出去了、errcode 是 0，但有人说没看到：先看 `invaliduser`、`invalidparty`，再看他在不在可见范围内（第 3、13 章）。这和消息类型无关。

错误码的含义依据官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)（内容已转述）。

---

## 🧱 类比

发图片像**公司前台代收快递再转交**：

| 前台转交 | 发图片 |
|---|---|
| 先把包裹交给前台，拿到一张取件单 | `media/upload` 把图片交给服务器，拿到 media_id |
| 在内部系统里写「把取件单 123 的包裹送给销售部」 | `message/send` 写 `image.media_id` 和 `toparty` |
| 前台只保管 3 天，过期退回 | media_id 3 天有效 |
| 寄存时登记的是「文件袋」，却要求按「相框」转交 | 用 file 素材发 image，40007 |

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 上传失败了，程序还接着发送，返回一个看不懂的错误 | 两次调用之间没检查 errcode，`mediaId` 是 null | 上传后先检查 errcode，失败就 `return` |
| 第一次运行正常，把 media_id 抄进代码，过几天开始报错 | media_id 3 天后失效 | 每次运行都重新上传 |
| 想给图片配一句说明，找不到放文字的字段 | `image` 只有 media_id | 再发一条文本消息（练习 1），或者改用第 18 章的图文消息 |
| 在 VS 里按 F5 报「找不到文件 sales-chart.png」 | 当前目录是 `bin\Debug\net10.0` | 用 `dotnet run`，或者把图片设为「复制到输出目录」（⚠ 未实机验证） |
| 字段写成 `mediaId` 或 `MediaId`，返回参数错误 | JSON 字段名是 `media_id`，下划线和小写都要一致 | 匿名对象里写 `media_id = …` |

## 🎯 动手练习

### 练习 1：发报表截图，再补一句说明

报表系统每天导出一张截图 `report-20261216.png`（配套代码 `code/ch20/Answer1-CheckBeforeSend/` 里有）。写一个程序：

1. 上传前在本地检查：文件存在、扩展名是 `.png`、`.jpg`、`.jpeg`、大小大于 5 字节且不超过 10MB，不合格就输出原因并结束，不调接口；
2. 上传并发给销售部；
3. 图片发出后，再发一条文本消息「以上是 12 月 16 日的销售日报截图，有问题请找张三。」。

**验收标准**：

- 正常时输出 `已把 report-20261216.png（558 字节）和文字说明发给销售部`，模拟接口日志里四个人各收到一条 image 和一条 text；
- 把文件名改成 `report-20261216.bmp`（准备一个同名文件），程序输出「图片消息只支持 JPG、PNG」并结束，模拟接口一个请求也没收到。

### 练习 2：不是 JPG、PNG 就改成发文件

周报系统导出的是 `weekly-chart.bmp`（配套代码 `code/ch20/Answer2-FallbackToFile/` 里有）。写一个程序：扩展名是 JPG、PNG 且不超过 10MB 时按图片发，否则按文件发（msgtype `file`，第 21 章细讲，结构和 image 一样，字段名换成 `file`）。文件名从命令行参数读，不给参数时用 `weekly-chart.bmp`。

**验收标准**：

- `dotnet run` 输出 `weekly-chart.bmp（.bmp，21654 字节）→ 按 file 发送`，模拟接口收到 `type=file` 的上传和 msgtype 为 `file` 的发送；
- `dotnet run -- sales-chart.png` 按 image 发送；
- 上传的 type 和发送的 msgtype 在代码里只算一次。

卡住了看文末参考答案。

## 📌 一句话总结

发图片是两次调用：type=image 上传拿 media_id，成功后马上发 image 消息。

## 下一章

图片之外，日报 Excel、合同 PDF、工资条也常要发给员工。第 21 章 [发文件和保密消息](ch21-send-file.md) 用同样的两步发文件，并讲 `safe = 1` 的保密消息：不能分享、显示水印。

---

<!-- 以下是参考答案，先自己动手 -->


































## 参考答案

### 练习 1 参考答案

思路：检查放在最前面，连 access_token 都不取，不合格的文件不会产生任何网络请求。扩展名用 `ToLowerInvariant()` 转小写再比较，`.PNG` 也能通过。`ext is not (".png" or ".jpg" or ".jpeg")` 是 C# 9 起的模式匹配写法，等于三个 `!=` 用 `&&` 连起来。说明文字只能另发一条文本消息；第二条失败时提示「图片已发出」，让人知道不用重发图片。

```csharp
// Ch20Demo\Program.cs（练习 1：发送前先在本地检查图片，发图后再补一条文字说明）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

// ⓪ 本地检查放在最前面：不合格就连 token 都不取，不产生任何请求
string fileName = "report-20261216.png";
if (!File.Exists(fileName)) { Console.WriteLine($"找不到文件 {fileName}"); return; }
string ext = Path.GetExtension(fileName).ToLowerInvariant();
if (ext is not (".png" or ".jpg" or ".jpeg")) { Console.WriteLine($"图片消息只支持 JPG、PNG，{fileName} 是 {ext}"); return; }
long size = new FileInfo(fileName).Length;
if (size <= 5 || size > 10 * 1024 * 1024) { Console.WriteLine($"图片要大于 5 字节、不超过 10MB，{fileName} 是 {size} 字节"); return; }

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 上传图片（第 19 章讲过）
byte[] bytes = File.ReadAllBytes(fileName);
var file = new ByteArrayContent(bytes);
file.Headers.TryAddWithoutValidation("Content-Disposition",
    $"form-data; name=\"media\"; filename=\"{fileName}\"; filelength={bytes.Length}");
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.Add(file);

var upResp = await http.PostAsync($"media/upload?access_token={token}&type=image", form);
var upJson = await upResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)upJson!["errcode"]! != 0) { Console.WriteLine($"上传失败：{upJson.ToJsonString(json)}"); return; }
string mediaId = (string)upJson["media_id"]!;

// ③ 发图片
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    toparty = "2",
    msgtype = "image",
    agentid = agentId,
    image = new { media_id = mediaId },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"图片发送失败：{result.ToJsonString(json)}"); return; }

// ④ 图片消息没有文字字段，说明文字另发一条文本消息（第 15 章）
var resp2 = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    toparty = "2",
    msgtype = "text",
    agentid = agentId,
    text = new { content = "以上是 12 月 16 日的销售日报截图，有问题请找张三。" },
}, json);
var result2 = await resp2.Content.ReadFromJsonAsync<JsonNode>();
// 第二条失败时说明图片已经发出，免得有人把图片再发一遍
if ((int)result2!["errcode"]! != 0) { Console.WriteLine($"图片已发出，文字说明发送失败：{result2.ToJsonString(json)}"); return; }
Console.WriteLine($"已把 {fileName}（{size} 字节）和文字说明发给销售部");
```

模拟接口实测输出：

```
已把 report-20261216.png（558 字节）和文字说明发给销售部
```

模拟接口日志（`SHOWMOCK=1` 实测，节选）：

```
POST /cgi-bin/media/upload?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef&type=image ------WeComBoundary8df5bd0e9ff9513
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"toparty":"2","msgtype":"image","agentid":1000002,"image":{"media_id":"MOCK_MEDIA_0001_3a8asd892asd8asd"}}
[收到] zhangsan 张三  image  report-20261216.png
[收到] lisi 李四  image  report-20261216.png
[收到] wangwu 王五  image  report-20261216.png
[收到] zhaoliu 赵六  image  report-20261216.png
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"toparty":"2","msgtype":"text","agentid":1000002,"text":{"content":"以上是 12 月 16 日的销售日报截图，有问题请找张三。"}}
[收到] zhangsan 张三  text  以上是 12 月 16 日的销售日报截图，有问题请找张三。
[收到] lisi 李四  text  以上是 12 月 16 日的销售日报截图，有问题请找张三。
[收到] wangwu 王五  text  以上是 12 月 16 日的销售日报截图，有问题请找张三。
[收到] zhaoliu 赵六  text  以上是 12 月 16 日的销售日报截图，有问题请找张三。
```

注意人次：两条消息各发 4 人，今天一共用掉 8 人次（第 29 章）。

把文件名改成 `report-20261216.bmp` 后实测：

```
图片消息只支持 JPG、PNG，report-20261216.bmp 是 .bmp
```

这次模拟接口的日志是空的，一个请求也没收到。

### 练习 2 参考答案

思路：`kind` 只算一次，上传地址的 `type=` 和请求体的 `msgtype` 都用它，两处不可能对不上（改坏 2 的错误就不会发生）。装内容的字段名也随 `kind` 变，匿名对象的属性名在编译时就定死了，做不到；这里改用 `JsonObject`，`[kind] = …` 让字段名由变量决定。

```csharp
// Ch20Demo\Program.cs（练习 2：JPG、PNG 且不超过 10MB 就发图片，否则改成发文件）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

string fileName = args.Length > 0 ? args[0] : "weekly-chart.bmp";   // 可以在命令行换文件
long size = new FileInfo(fileName).Length;
string ext = Path.GetExtension(fileName).ToLowerInvariant();
// 上传的 type 和发送的 msgtype 必须是同一个词，所以只算一次，两处都用它
string kind = ext is ".png" or ".jpg" or ".jpeg" && size <= 10 * 1024 * 1024 ? "image" : "file";
Console.WriteLine($"{fileName}（{ext}，{size} 字节）→ 按 {kind} 发送");

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 上传（第 19 章讲过），type 用上面算出的 kind
byte[] bytes = File.ReadAllBytes(fileName);
var file = new ByteArrayContent(bytes);
file.Headers.TryAddWithoutValidation("Content-Disposition",
    $"form-data; name=\"media\"; filename=\"{fileName}\"; filelength={bytes.Length}");
file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
string boundary = "----WeComBoundary" + DateTime.Now.Ticks.ToString("x");
using var form = new MultipartFormDataContent(boundary);
form.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/form-data; boundary={boundary}");
form.Add(file);

var upResp = await http.PostAsync($"media/upload?access_token={token}&type={kind}", form);
var upJson = await upResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)upJson!["errcode"]! != 0) { Console.WriteLine($"上传失败：{upJson.ToJsonString(json)}"); return; }
string mediaId = (string)upJson["media_id"]!;

// ③ msgtype 和装内容的字段名都随 kind 变，匿名对象做不到，改用 JsonObject（第 6 章）
var body = new JsonObject
{
    ["toparty"] = "2",
    ["msgtype"] = kind,
    ["agentid"] = agentId,
    [kind] = new JsonObject { ["media_id"] = mediaId },
};
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", body, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已按 {kind} 发给销售部，msgid：{result["msgid"]}");
```

模拟接口实测输出（不带参数）：

```
weekly-chart.bmp（.bmp，21654 字节）→ 按 file 发送
已按 file 发给销售部，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口日志（`SHOWMOCK=1` 实测）：

```
POST /cgi-bin/media/upload?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef&type=file <21865 bytes>
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"toparty":"2","msgtype":"file","agentid":1000002,"file":{"media_id":"MOCK_MEDIA_0001_3a8asd892asd8asd"}}
[收到] zhangsan 张三  file  weekly-chart.bmp
[收到] lisi 李四  file  weekly-chart.bmp
[收到] wangwu 王五  file  weekly-chart.bmp
[收到] zhaoliu 赵六  file  weekly-chart.bmp
```

`dotnet run -- sales-chart.png`（先把第 1 步的图片复制过来）实测：

```
sales-chart.png（.png，567 字节）→ 按 image 发送
已按 image 发给销售部，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

`JsonObject` 序列化出来的 JSON 和匿名对象的完全一样，服务器分不出来。只是字段名写在字符串里，拼错了编译器同样不会提醒。
