# 第 23 章 mpnews 图文

> 返回 [目录](../README.md)

## 这一章解决什么问题

第 18 章的图文消息 `news` 看上去像一篇文章，其实只是一张卡片：点开以后跳到 `url`，正文要放在你自己的网站上，而且要能从手机打开。很多公司的 OA 在内网，手机在外面打不开；有的通知根本没有网页，只是一段制度说明。

mpnews 解决这个问题：**正文直接写进请求，存在企业微信里**。接收人点开卡片，在企业微信里看正文，不需要你有网站。它还支持保密消息，包括 news 没有的 `safe = 2`「仅限企业内分享」。

这一章发一篇「差旅费报销制度修订通知」给销售部。

## 开始之前

- 前面几章你已经会了：
  - 第 18 章：news 的 `articles` 数组，1 到 8 篇；
  - 第 19、20 章：上传图片拿 media_id；
  - 第 21 章：`safe` 的取值，news 不支持保密。
- 准备一张封面图 `cover.jpg`（JPG 或 PNG，官方建议的大图尺寸是 1068×455，见第 18 章），放进 `D:\wecom-msg\Ch23Demo\`。配套代码 `code/ch23/` 各项目文件夹里有，借用《企业微信群聊会话教程》第 28 章的素材。第 2 步还要 `差旅费报销制度.html`。
- 本章预计用时：45 分钟。

本章的新概念有三个：**mpnews**、**封面 `thumb_media_id`**、**正文 `content`（HTML）**。

---

## 23.1 和 news 的区别

**白话定义**：mpnews 是「内容存在企业微信里的图文消息」。官方文档的说法是，它和普通图文消息一致，唯一的差异是图文内容存储在企业微信（内容已转述）。

![news 和 mpnews：正文放在哪里](images/ch23-01-news和mpnews对比.png)

| | news（第 18 章） | mpnews（本章） |
|---|---|---|
| 内容存在哪里 | 你的网站。请求里只有网址 | 企业微信服务器。正文写在请求里 |
| 能不能写正文 | 不能，点开跳到 `url` | 能，`content` 支持 HTML，不超过 666K 字节 |
| 封面怎样给 | `picurl` 写图片网址，可以不填 | 先上传图片，填 `thumb_media_id`，**必填** |
| 要不要自己的网站 | 要，而且手机能打开 | 不要 |
| 调几次接口 | 1 次 | 2 次（上传封面 + 发送） |
| 能否保密 | 不能，safe = 1 报 40074（第 21 章） | 能：safe = 1 不能分享、显示水印；safe = 2 仅限企业内分享 |
| safe = 2 | 不支持 | **只有 mpnews 支持** |
| 多次发送同一篇 | 都指向同一个网址 | 每次发送都是一篇新的图文，阅读、点赞**分开统计** |
| 篇数 | 1–8 篇 | 1–8 篇 |
| 改正文 | 改网页就行，已发的消息也会看到新内容 | 已发出的改不了，要重新发 |

**用在什么场景**：

| 场景 | 为什么用 mpnews |
|---|---|
| 制度、通知全文 | 没有网页，正文就在消息里 |
| OA 在内网，手机打不开 | 正文存在企业微信，在外面也能看 |
| 只限内部传阅的通知 | safe = 2 仅企业内分享；更敏感的用 safe = 1 |
| 想看有多少人读过 | 阅读统计在管理后台查看（⚠ 位置未核实、未实机验证） |

**什么时候不该用**：

| 情况 | 更合适的做法 |
|---|---|
| 正文已经在网站上，而且手机能打开 | news（第 18 章）：一次调用，不用传封面 |
| 内容经常改，要大家看最新版 | news 指向网页；mpnews 发出去就改不了 |
| 一句话的通知 | 文本（第 15 章）或文本卡片（第 17 章） |
| 同一篇文章想累计阅读数 | 每发一次就是新的一篇，统计分开。一次发给所有人，不要分几批重复发同一篇 |
| 没有合适的封面图 | 封面必填。可以做一张通用的「公司通知」封面反复用（每次都要重新上传，第 20 章） |

### 原理：两次调用，正文跟着请求走

```mermaid
graph TB
    A["取 access_token"] --> B["① media/upload<br/>type=image 上传封面"]
    B --> C{"上传成功？"}
    C -- 否 --> D["输出「上传失败」"]
    C -- 是 --> E["② message/send<br/>msgtype=mpnews"]
    E --> F["请求里带：<br/>thumb_media_id + content"]
    F --> G["正文存进企业微信<br/>成员点开在应用内看"]
```

用 SQL Server 对照：news 像表里只存一个文件路径，文件放在文件服务器上；mpnews 像把内容直接存进 `nvarchar(max)` 列，数据库就是唯一的存放地点。

## 23.2 原始格式

### 请求

```
POST https://qyapi.weixin.qq.com/cgi-bin/message/send?access_token=ACCESS_TOKEN
```

```json
{
  "toparty": "2",
  "msgtype": "mpnews",
  "agentid": 1000002,
  "mpnews": {
    "articles": [
      {
        "title": "Title",
        "thumb_media_id": "MEDIA_ID",
        "author": "Author",
        "content_source_url": "URL",
        "content": "Content",
        "digest": "Digest description"
      }
    ]
  },
  "safe": 0,
  "enable_id_trans": 0,
  "enable_duplicate_check": 0,
  "duplicate_check_interval": 1800
}
```

| 参数 | 必填 | 说明 |
|---|---|---|
| msgtype | 是 | 固定写 `mpnews` |
| mpnews.articles | 是 | 图文数组，1 到 8 篇 |
| title | 是 | 标题，不超过 128 字节，超过自动截断 |
| thumb_media_id | 是 | 封面的 media_id，就是上传接口返回的 media_id |
| author | 否 | 作者，不超过 64 字节 |
| content_source_url | 否 | 正文页「阅读原文」打开的链接 |
| content | 是 | 正文，支持 HTML 标签，不超过 666K 字节 |
| digest | 否 | 摘要，不超过 512 字节，超过自动截断 |
| safe | 否 | 0 可对外分享（默认），1 不能分享且显示水印，2 仅限企业内分享 |
| enable_id_trans | 否 | id 转译，第 27 章 |
| enable_duplicate_check、duplicate_check_interval | 否 | 重复消息检查，第 26 章 |

和 news 的字段对照：news 的 `url`、`picurl`、`description` 在 mpnews 里**都没有**，对应的是 `content`、`thumb_media_id`、`digest`。

「666 K个字节」的 K 是 1000 还是 1024，文档没写（⚠ 未核实）。本章程序按 666×1024 检查，模拟接口也是这样；离上限很近时留点余量。

返回和其他消息类型一样（第 7 章）。格式依据官方文档 [发送应用消息](https://developer.work.weixin.qq.com/document/path/90236)（内容已转述）。

用 curl 带假 token 发 `safe = 2` 的 mpnews（✅ 真实服务器，2026-12-17 实测）：

```
$ curl -s -X POST -H "Content-Type: application/json" -d '{"toparty":"2","msgtype":"mpnews","agentid":1000002,"mpnews":{"articles":[{"title":"t","thumb_media_id":"MEDIA_ID","content":"<p>x</p>"}]},"safe":2}' "https://qyapi.weixin.qq.com/cgi-bin/message/send?access_token=FAKE"
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797466549176910089417998], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
```

## 23.3 第 1 步：上传封面 → 发一篇制度通知

### 建项目

```
PS D:\wecom-msg> dotnet new console -n Ch23Demo
```

把 `cover.jpg` 复制到 `D:\wecom-msg\Ch23Demo\`。

### 代码

`Program.cs` 整个替换成：

```csharp
// Ch23Demo\Program.cs（第 1 步：上传封面 → 发一篇 mpnews 制度通知给销售部）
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

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 上传封面图，type=image（第 19 章讲过）。mpnews 的封面只能用 media_id，不能写网址
string fileName = "cover.jpg";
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
Console.WriteLine($"① 封面上传成功，media_id：{mediaId}");

// ③ 正文是 HTML，直接写在请求里，存进企业微信。C# 的原始字符串（三个双引号）里，HTML 的双引号不用转义
string content = """
    <p>各位同事：</p>
    <p>为规范出差费用报销，公司修订了《差旅费报销制度》，自 2027 年 1 月 1 日起执行。</p>
    <p><b>主要变化</b>：市内交通每天包干 80 元，不再逐张贴票；报销时限由 30 天缩短为 15 天。</p>
    <p style="color:#888888">财务部 2026 年 12 月 16 日</p>
    """;

var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    toparty = "2",
    msgtype = "mpnews",
    agentid = agentId,
    mpnews = new
    {
        articles = new[]
        {
            new
            {
                title = "差旅费报销制度修订通知",
                thumb_media_id = mediaId,                 // 封面：上传返回的 media_id
                author = "财务部",                        // 不超过 64 字节
                content_source_url = "https://oa.example.com/policy/travel-2027",   // 正文底部「阅读原文」的链接
                content,                                  // 正文 HTML，不超过 666K 字节
                digest = "市内交通改为包干，报销时限缩短为 15 天，2027 年 1 月 1 日起执行。",   // 卡片上的摘要
            },
        },
    },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ④ 判断结果（第 7 章讲过）
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"② 已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
```

### 运行结果（模拟接口实测）

```
PS D:\wecom-msg\Ch23Demo> dotnet run
① 封面上传成功，media_id：MOCK_MEDIA_0001_3a8asd892asd8asd
② 已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口收到的发送请求和投递日志（`SHOWMOCK=1` 实测）：

```
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"toparty":"2","msgtype":"mpnews","agentid":1000002,"mpnews":{"articles":[{"title":"差旅费报销制度修订通知","thumb_media_id":"MOCK_MEDIA_0001_3a8asd892asd8asd","author":"财务部","content_source_url":"https://oa.example.com/policy/travel-2027","content":"<p>各位同事：</p>\n<p>为规范出差费用报销，公司修订了《差旅费报销制度》，自 2027 年 1 月 1 日起执行。</p>\n<p><b>主要变化</b>：市内交通每天包干 80 元，不再逐张贴票；报销时限由 30 天缩短为 15 天。</p>\n<p style=\"color:#888888\">财务部 2026 年 12 月 16 日</p>","digest":"市内交通改为包干，报销时限缩短为 15 天，2027 年 1 月 1 日起执行。"}]}}
[收到] zhangsan 张三  mpnews  差旅费报销制度修订通知
[收到] lisi 李四  mpnews  差旅费报销制度修订通知
[收到] wangwu 王五  mpnews  差旅费报销制度修订通知
[收到] zhaoliu 赵六  mpnews  差旅费报销制度修订通知
```

正文里 HTML 属性的双引号在 JSON 里变成了 `\"`，换行变成了 `\n`，这是 JSON 本身的转义，服务器读出来还原成原样。⚠ 真实企业的成功输出和显示效果未实机验证。

### 手机上看到什么

![mpnews 各字段显示在哪里](images/ch23-02-字段和手机显示.png)

示意图，实际界面以企业微信为准（⚠ 未实机验证）。

### 拆解

| 代码 | 作用 |
|---|---|
| 上传封面 `type=image` | 封面是图片素材，和第 20 章一样上传 |
| `string content = """ … """;` | C# 11 的原始字符串字面量：三个双引号开头和结尾，中间的双引号不用转义，写 HTML 很方便。每行前面和结尾 `"""` 对齐的空格会被去掉 |
| `mpnews = new { articles = new[] { new { … } } }` | 三层：mpnews 对象 → articles 数组 → 每篇文章一个对象。和第 18 章 news 的结构一样 |
| `thumb_media_id = mediaId` | 封面。这里填网址会报错（23.5 改坏 1） |
| `content,` | `content = content` 的简写 |
| `content_source_url` | 正文页底部的「阅读原文」。可以指向内网 OA 的完整制度，手机打不开也不影响看正文 |
| `digest` | 卡片上的摘要。不写时显示什么 ⚠ 未核实 |
| 没写 `safe` | 默认 0，可以对外分享 |

content 能用哪些 HTML 标签，官方文档只说「支持html标签」，没有列出清单（⚠ 未核实）。本章只用 `<p>`、`<b>`、`<br/>`、`<table>` 和行内 `style` 的颜色，这些在公众号类文章里很常见；`<script>`、外部 CSS 文件不要用。正文里要放图片时，图片地址怎样给（外链图片能不能显示）⚠ 未核实。

## 23.4 第 2 步：正文从文件读，safe = 2

正文长了，写在 C# 字符串里不好改。让行政人员用编辑器写好存成 `差旅费报销制度.html`，程序读出来发送：

```csharp
// Ch23Demo\Program.cs（第 2 步：正文从 HTML 文件读出来，safe = 2 仅限企业内分享）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

// ⓪ 正文由行政人员用编辑器写好存成 HTML 文件，程序只负责读出来发送
string content = File.ReadAllText("差旅费报销制度.html", Encoding.UTF8);
int contentBytes = Encoding.UTF8.GetByteCount(content);
Console.WriteLine($"正文 {contentBytes} 字节");
// 文档写「不超过 666 K个字节」，这里按 666×1024 算（K 是 1000 还是 1024 ⚠ 未核实，留余量更稳）
if (contentBytes > 666 * 1024) { Console.WriteLine("正文超过 666K 字节，请删减或拆成几篇"); return; }

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 上传封面图（第 19 章讲过）
string fileName = "cover.jpg";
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

// ③ 发送。safe = 2：仅限在企业内分享，只有 mpnews 支持这个值
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    toparty = "2",
    msgtype = "mpnews",
    agentid = agentId,
    mpnews = new
    {
        articles = new[]
        {
            new
            {
                title = "差旅费报销制度（2027 年版）",
                thumb_media_id = (string)upJson["media_id"]!,
                author = "财务部",
                content,
                digest = "住宿、交通标准和报销时限，2027 年 1 月 1 日起执行。",
            },
        },
    },
    safe = 2,
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送（仅限企业内分享），msgid：{result["msgid"]}");
```

### 运行结果（模拟接口实测）

```
PS D:\wecom-msg\Ch23Demo> dotnet run
正文 658 字节
已发送（仅限企业内分享），msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口日志（`SHOWMOCK=1` 实测，节选）：

```
[收到] zhangsan 张三  mpnews  [保密]  差旅费报销制度（2027 年版）
[收到] lisi 李四  mpnews  [保密]  差旅费报销制度（2027 年版）
[收到] wangwu 王五  mpnews  [保密]  差旅费报销制度（2027 年版）
[收到] zhaoliu 赵六  mpnews  [保密]  差旅费报销制度（2027 年版）
```

`[保密]` 是模拟接口看到 safe 为 1 或 2 时加的标记，它不区分 1 和 2。

### 拆解

| 代码 | 作用 |
|---|---|
| `File.ReadAllText(…, Encoding.UTF8)` | 按 UTF-8 读。文件用记事本另存为「UTF-8」；如果是 ANSI（GBK）编码，要换成对应的编码读，否则中文乱码 |
| `Encoding.UTF8.GetByteCount(content)` | 正文按字节算，一个汉字 3 字节 |
| `> 666 * 1024` 就不发 | 超了模拟接口返回 45002（23.5 改坏 3），真实服务器怎样处理 ⚠ 未实测；不如先在本地拦住 |
| `safe = 2` | 仅限在企业内分享。和 1 的区别：1 是不能分享且显示水印；2 允许分享，但只能分享给企业内的人（⚠ 具体能分享到哪里，未实机验证） |
| 没写 `content_source_url` | 这是可选字段，没有原文网页就不写 |

safe 三个值怎样选：

| 值 | 适合 |
|---|---|
| 0 | 公开的通知、可以转给客户的产品介绍 |
| 2 | 内部制度、内部通知：同事之间可以转，不能转到企业外面 |
| 1 | 报价、薪酬方案这类敏感内容：谁都不能转，看的时候有水印 |

## 23.5 改坏一处试试

### 改坏 1：封面用网址代替 media_id

照 news 的习惯，封面写成图片网址：

```csharp
                picurl = "https://oa.example.com/images/cover.jpg",
```

运行结果（模拟接口实测）：

```
① 封面上传成功，media_id：MOCK_MEDIA_0001_3a8asd892asd8asd
发送失败：{"errcode":41006,"errmsg":"missing media_id, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=41006"}
```

mpnews 没有 `picurl` 字段，服务器只看 `thumb_media_id`，找不到就是「缺少media_id参数」（41006）。把网址填进 `thumb_media_id` 也一样不行：它要的是上传返回的编号，不是地址。⚠ 真实服务器返回哪个错误码未实测（也可能是 40007）。

### 改坏 2：照 news 的写法，用 url 代替 content

以为正文也可以给个网址：

```csharp
                url = "https://oa.example.com/policy/travel-2027",
```

运行结果（模拟接口实测）：

```
① 封面上传成功，media_id：MOCK_MEDIA_0001_3a8asd892asd8asd
发送失败：{"errcode":40035,"errmsg":"invalid parameter, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40035"}
```

content 是必填的。编译时还有一条警告 `warning CS0219: The variable 'content' is assigned but its value is never used`，这是编译器在提醒你：写好的正文没用上。⚠ 真实服务器返回哪个错误码未实测。要「点开跳网页」就用 news，要「正文在企业微信里」就用 mpnews，两种写法不能混。

### 改坏 3：正文超过 666K 字节

在第 2 步读完文件后，往正文后面加 23 万个汉字，并删掉本地检查那一行：

```csharp
content += new string('好', 230000);   // 23 万个汉字，约 690000 字节
```

运行结果（模拟接口实测）：

```
正文 690658 字节
发送失败：{"errcode":45002,"errmsg":"content size out of limit, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=45002"}
```

45002 是「消息内容大小超过限制」。和 title、digest 不同，文档没有说 content 超长会自动截断，模拟接口按报错处理（⚠ 真实服务器未实测）。23 万个汉字的制度很少见，更常见的超长原因是**把图片转成 base64 直接嵌进了 HTML**（`<img src="data:image/png;base64,…">`），一张截图就有几百 KB。

## 23.6 出错了怎么办

| errcode | 含义 | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40014 | 不合法的 access_token | token 不对 | 重新调 gettoken | ✅ 真实服务器 |
| 41001 | 缺少 access_token 参数 | 地址里没有 token | 检查地址 | ✅ 真实服务器 |
| 41006 | 缺少 media_id 参数 | 没写 thumb_media_id，或写成了 picurl | 先上传封面，填 media_id | 模拟接口；⚠ 真实服务器未实测 |
| 40007 | 不合法的 media_id 参数 | 封面的 media_id 写错或过期 | 每次发送前重新上传 | 模拟接口；⚠ 真实服务器未实测 |
| 41016 | 缺少 title 参数 | 有一篇没写标题 | 每篇都写 title | 模拟接口；⚠ 真实服务器未实测 |
| 40035 | 不合法的参数 | 没有 content | 补上正文 | 模拟接口（⚠ 错误码是模拟接口定的）；⚠ 真实服务器未实测 |
| 45002 | 消息内容大小超过限制 | content 超过 666K 字节 | 删减、拆篇；图片不要用 base64 嵌入 | 模拟接口；⚠ 真实服务器未实测 |
| 45008 | 图文消息的文章数量不符合系统限制 | 超过 8 篇 | 拆成两条消息 | 模拟接口；⚠ 真实服务器未实测 |
| 40033 | 不合法的请求字符 | 请求里有 `\uXXXX` 形式的转义 | 见下面踩坑第 1 条 | ⚠ 未实测 |

错误码的含义依据官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)（内容已转述）。

---

## 🧱 类比

news 和 mpnews 的区别，像**内部通知栏贴一张二维码**和**直接贴一份打印好的通知**：

| 内部通知栏 | 消息 |
|---|---|
| 贴一张二维码，扫了去公司网站看全文 | news：只有链接，正文在你的网站 |
| 网站在内网，外面的人扫了打不开 | 手机打不开内网地址 |
| 直接贴一份打印好的全文，配一张封面 | mpnews：正文和封面都交给企业微信保存 |
| 打印件贴出去就改不了，要改得重新贴一张 | 已发出的 mpnews 改不了正文 |
| 盖章「仅限内部传阅」 | safe = 2 |

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 正文里的全角空格「　」在请求 JSON 里变成了 `\u3000` | 实测 `UnsafeRelaxedJsonEscaping` 也会转义全角空格（第 1 步最初的落款「财务部　2026」，模拟接口收到的是 `财务部\u30002026`）。全局错误码 40033 写着不能包含 `\uxxxx` 格式的字符，真实服务器会不会因此报错 ⚠ 未实测 | 正文里用普通空格或 `&nbsp;`，不用全角空格 |
| 封面写网址，返回缺少 media_id | mpnews 没有 picurl | 上传封面，填 thumb_media_id |
| 同一篇制度分三批发，后台看到三篇文章、阅读数各算各的 | 每次发送 mpnews 都是一篇新图文 | 一次发完：toparty、totag 能合在一个请求里（第 10、11 章） |
| 发出去发现错别字，想改正文 | mpnews 发出后改不了 | 撤回（第 28 章）后重新发 |
| 从 Word 复制的 HTML 很大、格式乱 | Word 生成的 HTML 带大量样式代码 | 用简单的 `<p>`、`<b>`、`<table>` 手写，或者用纯文本编辑器整理 |
| 正文读出来是乱码 | HTML 文件不是 UTF-8 | 另存为 UTF-8，或用对应编码读 |

## 🎯 动手练习

### 练习 1：一条消息放两篇文章

制度通知后面附一篇「报销常见问题」，两篇放在同一条 mpnews 里，共用一张封面，只上传一次。

**验收标准**：

- 模拟接口只收到 1 次 `media/upload`、1 次 `message/send`；
- 发送请求的 `articles` 里有两个元素，`thumb_media_id` 相同；
- 模拟接口日志是 `[收到] zhangsan 张三  mpnews  差旅费报销制度修订通知 / 报销常见问题（12 问）`。

### 练习 2：正文里放一张表格

把下面的住宿标准做成 HTML 表格放进正文，并加「阅读原文」链接 `https://oa.example.com/policy/travel-2027`：

| 城市 | 经理 | 其他人员 |
|---|---|---|
| 北京、上海、广州、深圳 | 600 | 450 |
| 省会城市 | 500 | 400 |
| 其他城市 | 450 | 350 |

**验收标准**：

- 表格的行由数据循环生成，不是手写三行 HTML；
- 数据里的文字经过 HTML 转义；
- 输出正文的字节数，模拟接口收到的请求里有 `content_source_url`。

卡住了看文末参考答案。

## 📌 一句话总结

mpnews 正文存在企业微信：封面先上传，正文写 HTML，可用 safe=2。

## 下一章

前面的消息样式都是固定的。第 24 章 [模板卡片一：文本通知型](ch24-card-text-notice.md) 用 `template_card` 拼出带关键数据、键值列表和跳转链接的通知卡片，适合审批结果、到期提醒。

---

<!-- 以下是参考答案，先自己动手 -->


































## 参考答案

### 练习 1 参考答案

思路：封面上传一次，两篇都用同一个 `mediaId`。`new[] { new { … }, new { … } }` 里两个元素的字段名、顺序、类型完全一样，编译器才能把它们推断成同一个匿名类型；少写一个字段就编译不过，第 24 章细讲。

```csharp
// Ch23Demo\Program.cs（练习 1：一条 mpnews 里放两篇文章，共用一张封面，只上传一次）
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

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 上传封面（第 19 章讲过）。两篇用同一个 media_id
string fileName = "cover.jpg";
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

// ③ articles 数组放两个元素。两个元素的字段名、类型完全一样，new[] 才能推断出同一个匿名类型（第 24 章细讲）
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    toparty = "2",
    msgtype = "mpnews",
    agentid = agentId,
    mpnews = new
    {
        articles = new[]
        {
            new
            {
                title = "差旅费报销制度修订通知",
                thumb_media_id = mediaId,
                author = "财务部",
                content = "<p>自 2027 年 1 月 1 日起，市内交通每天包干 80 元，报销时限缩短为 15 天。</p>",
                digest = "2027 年 1 月 1 日起执行",
            },
            new
            {
                title = "报销常见问题（12 问）",
                thumb_media_id = mediaId,
                author = "财务部",
                content = "<p><b>问：</b>包干的 80 元要不要发票？</p><p><b>答：</b>不需要，按出差天数自动计算。</p>",
                digest = "包干、发票、超期怎么办",
            },
        },
    },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"两篇已发送，msgid：{result["msgid"]}");
```

模拟接口实测输出：

```
两篇已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口日志（`SHOWMOCK=1` 实测）：

```
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"toparty":"2","msgtype":"mpnews","agentid":1000002,"mpnews":{"articles":[{"title":"差旅费报销制度修订通知","thumb_media_id":"MOCK_MEDIA_0001_3a8asd892asd8asd","author":"财务部","content":"<p>自 2027 年 1 月 1 日起，市内交通每天包干 80 元，报销时限缩短为 15 天。</p>","digest":"2027 年 1 月 1 日起执行"},{"title":"报销常见问题（12 问）","thumb_media_id":"MOCK_MEDIA_0001_3a8asd892asd8asd","author":"财务部","content":"<p><b>问：</b>包干的 80 元要不要发票？</p><p><b>答：</b>不需要，按出差天数自动计算。</p>","digest":"包干、发票、超期怎么办"}]}}
[收到] zhangsan 张三  mpnews  差旅费报销制度修订通知 / 报销常见问题（12 问）
[收到] lisi 李四  mpnews  差旅费报销制度修订通知 / 报销常见问题（12 问）
[收到] wangwu 王五  mpnews  差旅费报销制度修订通知 / 报销常见问题（12 问）
[收到] zhaoliu 赵六  mpnews  差旅费报销制度修订通知 / 报销常见问题（12 问）
```

多篇图文在手机上一般显示为第一篇大图、后面几篇小图列表（⚠ 未实机验证）。两篇用同一张封面时，可以另传一张小图给第二篇。

### 练习 2 参考答案

思路：用 `StringBuilder` 拼 HTML，和在 WebForm 里拼 `Literal` 的 HTML 一样。每个单元格的文字都过一遍 `WebUtility.HtmlEncode`（`System.Net` 命名空间），数据里有 `<`、`&` 时不会把表格弄乱。`border`、`cellpadding` 这类老式属性写法最简单，客户端是否认 `style` 里的 `border-collapse` ⚠ 未实机验证。

```csharp
// Ch23Demo\Program.cs（练习 2：正文里放一张住宿标准表格，并加「阅读原文」链接）
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

// 表格数据。实际工作中从 SQL Server 查出来（第 14 章）
var rows = new (string City, int Manager, int Staff)[]
{
    ("北京、上海、广州、深圳", 600, 450),
    ("省会城市", 500, 400),
    ("其他城市", 450, 350),
};

// ⓪ 拼 HTML 表格。数据里可能有 < > &，用 WebUtility.HtmlEncode 转义，免得把表格弄乱
var sb = new StringBuilder();
sb.Append("<p>2027 年起住宿标准如下（元/晚）：</p>");
sb.Append("<table border=\"1\" cellpadding=\"6\" style=\"border-collapse:collapse\">");
sb.Append("<tr><th>城市</th><th>经理</th><th>其他人员</th></tr>");
foreach (var r in rows)
    sb.Append($"<tr><td>{WebUtility.HtmlEncode(r.City)}</td><td>{r.Manager}</td><td>{r.Staff}</td></tr>");
sb.Append("</table><p>完整制度请点下方「阅读原文」。</p>");
string content = sb.ToString();
Console.WriteLine($"正文 {Encoding.UTF8.GetByteCount(content)} 字节");

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 上传封面（第 19 章讲过）
string fileName = "cover.jpg";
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

// ③ content_source_url：正文底部「阅读原文」打开的网页
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    toparty = "2",
    msgtype = "mpnews",
    agentid = agentId,
    mpnews = new
    {
        articles = new[]
        {
            new
            {
                title = "2027 年住宿标准",
                thumb_media_id = (string)upJson["media_id"]!,
                author = "财务部",
                content_source_url = "https://oa.example.com/policy/travel-2027",
                content,
                digest = "一线城市经理 600 元/晚，其他人员 450 元/晚",
            },
        },
    },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
```

模拟接口实测输出：

```
正文 422 字节
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口收到的请求（`SHOWMOCK=1` 实测）：

```
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"toparty":"2","msgtype":"mpnews","agentid":1000002,"mpnews":{"articles":[{"title":"2027 年住宿标准","thumb_media_id":"MOCK_MEDIA_0001_3a8asd892asd8asd","author":"财务部","content_source_url":"https://oa.example.com/policy/travel-2027","content":"<p>2027 年起住宿标准如下（元/晚）：</p><table border=\"1\" cellpadding=\"6\" style=\"border-collapse:collapse\"><tr><th>城市</th><th>经理</th><th>其他人员</th></tr><tr><td>北京、上海、广州、深圳</td><td>600</td><td>450</td></tr><tr><td>省会城市</td><td>500</td><td>400</td></tr><tr><td>其他城市</td><td>450</td><td>350</td></tr></table><p>完整制度请点下方「阅读原文」。</p>","digest":"一线城市经理 600 元/晚，其他人员 450 元/晚"}]}}
```

表格在手机窄屏上列多了会挤，三四列以内比较合适（⚠ 显示效果未实机验证）。
