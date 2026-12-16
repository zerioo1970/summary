# 第 28 章 发 mpnews 图文

## 这一章解决什么问题

第 23 章的 news 图文，点开以后跳到一个网址，正文得放在你自己的网站上，而且要能从公网打开。很多内部通知（项目通报、制度说明、活动安排）根本没有现成的网页，为了发一条通知去建一个网站不值得。

mpnews 是另一种图文消息：**正文直接写在请求里，存在企业微信上**，成员点开就在企业微信里看，不需要你的网站。这一章先上传一张封面图，再把一篇 HTML 正文以 mpnews 发到群里。

## 开始之前

- 前面几章你已经会了：
  - 第 23 章：news 图文消息，`articles` 数组、1 到 8 篇；
  - 第 24、25 章：上传图片取得 media_id，再拿 media_id 去发送；
  - 第 27 章：上传的 type 和发送的消息类型要一致。
- 本章往模拟接口里已有的群 `proj2026`（2026年超声项目群）发消息。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：45 分钟。

本章的新概念有三个：**`mpnews`**（正文存在企业微信的图文消息）、**`thumb_media_id`**（封面图的 media_id）、**正文存在企业微信**（content 字段写 HTML）。

---

## 28.1 和 news 的区别

**白话定义**：mpnews 和 news 在群里看起来一样，都是一张带封面图和标题的卡片（⚠ 未实机验证）。区别在点开之后：news 跳到你给的网址，mpnews 打开的是你在请求里写的那段 HTML 正文，这段正文存在企业微信的服务器上。

官方文档对它的说明是：mpnews 和普通图文消息一致，唯一的差别是图文内容存储在企业微信（[应用推送消息](https://developer.work.weixin.qq.com/document/path/90248)，内容已转述）。

![news 和 mpnews：正文放在哪里](images/ch28-01-news和mpnews对比.png)

把第 23 章那篇「超声项目一期顺利验收」换成两种写法对照：

| | news（第 23 章） | mpnews（本章） |
|---|---|---|
| 点开后看到什么 | `url` 指向的网页 | `content` 里的 HTML |
| 封面图怎么给 | `picurl`：图片网址，可以不填 | `thumb_media_id`：先上传图片拿到的 media_id，**必填** |
| 正文放在哪 | 你的网站 | 企业微信 |
| 要几次调用 | 1 次：send | 2 次：upload + send |
| 摘要 | `description` | `digest` |
| 作者 | 没有 | `author` |
| 外链 | `url` 本身就是 | `content_source_url`：正文底部「阅读原文」的链接 |

**用在什么场景**：

| 场景 | 为什么用 mpnews |
|---|---|
| 项目通报、会议纪要、制度说明，正文有几段文字、加粗、列表 | 没有现成网页，正文直接写在请求里 |
| 公司官网是外包维护的，内部通知不方便放上去 | 不需要网站 |
| 正文里有不想公开到外网的内容 | 正文不放在你自己的公网网站上（企业微信内部打开，外部阅读有次数限制，见 28.2） |

**什么时候不该用**：

| 情况 | 更合适的做法 |
|---|---|
| 文章已经在公司网站上 | 用 news（第 23 章），不用再上传封面、复制正文 |
| 只有一两句话 | 文本（第 19 章）或 markdown（第 21 章），一次调用就够 |
| 要一个「查看详情」按钮跳到审批单、订单页 | 文本卡片（第 22 章） |
| 正文是 Word、PDF，要让人下载 | 发文件（第 26 章） |

## 28.2 原理：正文存在企业微信

```mermaid
graph TB
    A["media/upload type=image<br/>上传封面图"] --> B["拿到 media_id<br/>填进 thumb_media_id"]
    B --> C["appchat/send msgtype=mpnews<br/>title + content 正文 HTML"]
    C --> D["企业微信保存正文<br/>推送卡片到群里"]
    D --> E["成员点开卡片<br/>在企业微信里看正文"]
```

和 news 相比，要注意的几件事：

| 要点 | 说明 |
|---|---|
| 封面必须先上传 | thumb_media_id 就是 `media/upload` 返回的 media_id（官方文档原话的意思）。上传用 `type=image`，写法和第 25 章一样。media_id 3 天有效，所以上传完马上发送 |
| 正文是 HTML | 官方文档写 content「支持 html 标签」，没有列出支持哪些标签。`<p>`、`<b>`、`<br/>` 这类基本标签最稳妥；表格、样式、图片能不能正常显示，⚠ 未实机验证 |
| 正文最长 666K 个字节 | 一般的通知几 KB，用不完。官方没说 K 是 1000 还是 1024，本书按 666000 检查 |
| 每次发送都是一篇新文章 | 官方文档写明：多次发送 mpnews 会被当成不同的图文，阅读、点赞的统计分开计算。同一篇通知发到两个群，就是两篇文章（⚠ 统计在哪里看，未核实） |
| 外部人员阅读有上限 | 频率限制文档写明：每篇文章被企业**外部**人员阅读的次数不能超过企业成员上限 × 3，超过后外部人员打不开，企业内成员不受影响（[频率限制](https://developer.work.weixin.qq.com/document/path/90312)的「图文访问频率」一条，内容已转述） |
| 正文里的图片 | content 里写 `<img src="…">` 时图片地址要用什么，官方 mpnews 说明里没写。素材管理下有一个单独的「上传图片」接口（`media/uploadimg`，返回图片网址），⚠ 是否必须用它未核实，本书的正文不放图片 |

用 SQL Server 对照：news 像表里只存一个文件路径，文件放在文件服务器上；mpnews 像把内容直接存进 `NVARCHAR(MAX)` 列，数据库自己管。前者要保证路径一直能打开，后者不用管存放，但受列长度限制。

## 28.3 接口原始格式

上传封面图和第 24 章一样：

```
POST https://qyapi.weixin.qq.com/cgi-bin/media/upload?access_token=ACCESS_TOKEN&type=image
```

发送：

```
POST https://qyapi.weixin.qq.com/cgi-bin/appchat/send?access_token=ACCESS_TOKEN
```

请求体：

```json
{
  "chatid": "proj2026",
  "msgtype": "mpnews",
  "mpnews": {
    "articles": [
      {
        "title": "超声项目一期顺利验收",
        "thumb_media_id": "MEDIA_ID",
        "author": "项目办公室",
        "content_source_url": "https://www.example.com/news/2026/0410.html",
        "content": "<p>各位同事：</p><p>……</p>",
        "digest": "一期验收通过，4 月 20 日二期启动"
      }
    ]
  },
  "safe": 0
}
```

| 参数 | 必填 | 说明 |
|---|---|---|
| chatid | 是 | 群的 chatid |
| msgtype | 是 | 固定写 `mpnews` |
| articles | 是 | 文章数组，1 到 8 篇 |
| articles[].title | 是 | 标题，不超过 128 个字节，超过自动截断 |
| articles[].thumb_media_id | 是 | 封面图的 media_id，用上传临时素材接口获得 |
| articles[].author | 否 | 作者，不超过 64 个字节 |
| articles[].content_source_url | 否 | 点正文下方「阅读原文」打开的网址 |
| articles[].content | 是 | 正文，支持 HTML 标签，不超过 666K 个字节 |
| articles[].digest | 否 | 摘要，不超过 512 个字节，超过自动截断 |
| safe | 否 | 0 普通（默认），1 保密消息（第 26 章） |

返回：

```json
{ "errcode": 0, "errmsg": "ok" }
```

格式依据官方文档 [应用推送消息](https://developer.work.weixin.qq.com/document/path/90248)（内容已转述）。

和第 27 章视频的 title 一样，title、digest 超长是**自动截断、不报错**；author 超长时全局错误码里有 45032「图文消息author参数长度超过限制，最长64个字节」，会报错（⚠ 未实测）。

## 28.4 第 1 步：上传封面 → 发 mpnews

### 准备

1. 建项目 `Ch28Demo`（步骤见第 4 章，⚠ VS 界面操作未实机验证）：

   ```
   PS D:\wecom-chat> dotnet new console -n Ch28Demo
   ```

2. 准备一张 JPG 或 PNG 封面图，改名 `cover.jpg`，放进项目文件夹。封面的比例官方 mpnews 说明里没写；news 的 picurl 推荐大图 1068×455，本书的测试封面就用这个尺寸（`code/ch28/files/cover.jpg`，10769 字节，一张渐变色图）。

### 代码

`Program.cs` 整个替换成：

```csharp
// Ch28Demo\Program.cs（第 1 步：上传封面图 → 发 mpnews 图文到 2026年超声项目群）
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

// ② 上传封面图：和第 25 章上传图片完全一样，type=image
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
if ((int)upJson!["errcode"]! != 0) { Console.WriteLine("上传失败：" + upJson.ToJsonString()); return; }
string thumbId = (string)upJson["media_id"]!;
Console.WriteLine($"① 封面上传成功，media_id：{thumbId}");

// ③ 正文是一段 HTML。C# 11 起的原始字符串 """ … """ 里，双引号和换行都不用转义
string content = """
    <p>各位同事：</p>
    <p>2026 年超声项目一期已于 4 月 10 日通过客户验收，感谢大家三个月来的付出。</p>
    <p><b>下一步安排</b></p>
    <p>1. 4 月 15 日前提交一期总结；<br/>2. 4 月 20 日召开二期启动会，地点 3 楼会议室。</p>
    <p>项目办公室</p>
    """;

// ④ 发 mpnews：articles 是数组，这里只放一篇
var sendResp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "mpnews",
    mpnews = new
    {
        articles = new[]
        {
            new
            {
                title = "超声项目一期顺利验收",            // 必填，不超过 128 个字节
                thumb_media_id = thumbId,                  // 必填，封面图的 media_id
                author = "项目办公室",                      // 可以不写，不超过 64 个字节
                content,                                   // 必填，正文 HTML，不超过 666K 个字节
                digest = "一期验收通过，4 月 20 日二期启动", // 可以不写，列表里显示的摘要
            },
        },
    },
}, json);
var sendJson = await sendResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)sendJson!["errcode"]! != 0) { Console.WriteLine("发送失败：" + sendJson.ToJsonString()); return; }
Console.WriteLine("② mpnews 图文已发到 proj2026（2026年超声项目群）");
```

### 运行

```
PS D:\wecom-chat\Ch28Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
① 封面上传成功，media_id：MOCK_MEDIA_0001_3a8asd892asd8asd
② mpnews 图文已发到 proj2026（2026年超声项目群）
```

模拟接口收到的发送请求体（`SHOWMOCK=1` 实测，节选，中间省略）：

```
{"chatid":"proj2026","msgtype":"mpnews","mpnews":{"articles":[{"title":"超声项目一期顺利验收","thumb_media_id":"MOCK_MEDIA_0001_3a8asd892asd8asd","author":"项目办公室","content":"<p>各位同事：</p>\n<p>2026 年超声项目一期已于 4 月 10 日通过客户验收，……</p>\n……<p>项目办公室</p>","digest":"一期验收通过，4 月 20 日二期启动"}]}}
```

⚠ 真实企业的成功输出未实机验证。

### 群里看到什么

![mpnews 的字段在手机上显示在哪里](images/ch28-02-字段和手机显示.png)

示意图，实际界面以企业微信为准。⚠ 未实机验证：卡片上是否显示 digest；不填 digest 时卡片上显示什么。图里正文页底部的「阅读原文」要填了 `content_source_url` 才有，第 1 步的代码没有填，练习 2 加上它。

### 拆解

| 代码 | 作用 |
|---|---|
| `&type=image` | 封面就是一张普通图片，上传写法和第 25 章完全一样 |
| `thumb_media_id = thumbId` | 把上传返回的 media_id 填进来。字段名不叫 media_id，叫 thumb_media_id（thumb 是缩略图 thumbnail 的缩写） |
| `string content = """ … """;` | C# 11 起的原始字符串字面量（raw string literal）。里面的双引号、换行都原样保留，不用写 `\"`、`\n`。结尾 `"""` 前面的缩进会从每一行去掉 |
| `content,` | 等于 `content = content,`，匿名对象用变量名当属性名 |
| `articles = new[] { new { … } }` | 数组里只有一个匿名对象，就是一篇文章。要发几篇，就在 `new[] { }` 里写几个 `new { … }`，字段必须一样（第 23 章讲过） |
| 请求体里的 `<p>` 和换行 | 用了 json 设置，`<p>` 原样发出（默认设置会写成 `\u003Cp\u003E`，第 5 章 5.4 节）。正文里的换行在 JSON 里写成 `\n`，这是 JSON 本身的规则 |

## 28.5 第 2 步：正文从 HTML 文件读

真实的通知往往有十几段。把整篇 HTML 写在 C# 代码里不好改，也不方便让写通知的同事改。第 2 步把正文放进 `notice.html` 文件，程序读文件，发之前检查大小。

`notice.html` 的内容（放在项目文件夹，保存为 UTF-8，配套代码 `code/ch28/files/notice.html`）：

```html
<p>各位同事：</p>
<p>2026 年超声项目一期已于 4 月 10 日通过客户验收，感谢大家三个月来的付出。</p>
<p><b>一期完成情况</b></p>
<p>1. 交付设备 12 台，全部一次调试通过；<br/>2. 完成用户培训 6 场，共 85 人次；<br/>3. 客户满意度评分 4.8 分（满分 5 分）。</p>
<p><b>下一步安排</b></p>
<p>1. 4 月 15 日前，各小组把一期总结发给张三；<br/>2. 4 月 20 日上午 9 点召开二期启动会，地点 3 楼会议室。</p>
<p style="color:#888888">项目办公室　2026 年 4 月 11 日</p>
```

`Program.cs` 整个替换成：

```csharp
// Ch28Demo\Program.cs（第 2 步：正文从 HTML 文件读，发之前检查大小）
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

// ① 先读正文。notice.html 可以用任何编辑器写，保存成 UTF-8
string content = File.ReadAllText("notice.html");
int contentBytes = Encoding.UTF8.GetByteCount(content);
Console.WriteLine($"正文 notice.html，{contentBytes} 字节");

// 文档写的上限是 666K 个字节，没说 K 是 1000 还是 1024，按小的算
if (contentBytes > 666_000)
{
    Console.WriteLine("正文超过 666K 字节，请删减，或者把正文放到网站上改发 news（第 23 章）");
    return;
}

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ② 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ③ 上传封面图（同第 1 步）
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
if ((int)upJson!["errcode"]! != 0) { Console.WriteLine("上传失败：" + upJson.ToJsonString()); return; }
string thumbId = (string)upJson["media_id"]!;

// ④ 发 mpnews（同第 1 步，正文换成文件内容）
var sendResp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "mpnews",
    mpnews = new
    {
        articles = new[]
        {
            new
            {
                title = "超声项目一期顺利验收",
                thumb_media_id = thumbId,
                author = "项目办公室",
                content,
                digest = "一期验收通过，4 月 20 日二期启动",
            },
        },
    },
}, json);
var sendJson = await sendResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)sendJson!["errcode"]! != 0) { Console.WriteLine("发送失败：" + sendJson.ToJsonString()); return; }
Console.WriteLine("mpnews 图文已发到 proj2026（2026年超声项目群）");
```

### 运行结果（模拟接口实测）

```
正文 notice.html，582 字节
mpnews 图文已发到 proj2026（2026年超声项目群）
```

### 拆解

| 代码 | 作用 |
|---|---|
| `File.ReadAllText("notice.html")` | 把整个文件读成字符串。不指定编码时按 UTF-8 读（文件开头有 BOM 也能识别） |
| `Encoding.UTF8.GetByteCount(content)` | 算正文的字节数。限制是按字节算的，中文一个字 3 个字节，不能用 `content.Length`（那是字符数） |
| `contentBytes > 666_000` | `666_000` 里的下划线只是分隔符，等于 666000。超了就在本地停下，不浪费两次调用 |
| 字节检查放在取 token 之前 | 正文不合格，一个请求都不发 |
| `<p style="color:#888888">` | 正文最后一行用了行内样式。⚠ 企业微信是否保留 style 属性，未实机验证；不保留的话就是普通黑字，不影响阅读 |

## 28.6 改坏一处试试

本章新增了模拟接口文件 `tools/mock/h_28_mpnews.py`，按官方文档检查 mpnews 的必填字段和正文长度。下面的错误码取自全局错误码文档，⚠ 真实服务器在这些情况下具体返回哪一个，需要真实企业，未实测。

### 改坏 1：缺封面

把第 1 步里 `thumb_media_id = thumbId,` 这一行删掉，运行（模拟接口实测）：

```
① 封面上传成功，media_id：MOCK_MEDIA_0001_3a8asd892asd8asd
发送失败：{"errcode":41006,"errmsg":"missing media_id, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=41006"}
```

41006「缺少media_id参数」。news 可以没有图片，mpnews 不行：thumb_media_id 是必填的。

### 改坏 2：正文超长

把 `notice.html` 换成一个 693007 字节的文件（一段话重复 21000 次），运行第 2 步（模拟接口实测）：

```
正文 notice.html，693007 字节
正文超过 666K 字节，请删减，或者把正文放到网站上改发 news（第 23 章）
```

本地检查拦住了。再把检查的那个 `if` 整段删掉，让它发出去（模拟接口实测）：

```
正文 notice.html，693007 字节
发送失败：{"errcode":45002,"errmsg":"content size out of limit, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=45002"}
```

45002「消息内容大小超过限制」。全局错误码文档里 45002 的帮助写明图文消息最长不超过 666k 个字节（内容已转述）。和 title 不同，正文超长不会被截断，而是整条发不出去。

### 改坏 3：照 news 的写法写 mpnews

从第 23 章复制代码时容易犯这个错：msgtype 改成了 mpnews，文章里还是 news 的字段。把第 1 步的 `thumb_media_id = thumbId,` 换成 `picurl = "https://www.example.com/images/cover.jpg",`，`content,` 换成 `url = "https://www.example.com/news/2026/0410.html",`，运行（模拟接口实测）：

```
① 封面上传成功，media_id：MOCK_MEDIA_0001_3a8asd892asd8asd
发送失败：{"errcode":41006,"errmsg":"missing media_id, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=41006"}
```

编译时还有一个警告 `CS0219: The variable 'content' is assigned but its value is never used`，提示正文变量没用上。服务器不认 picurl、url，当成没传 thumb_media_id 和 content。两种图文的字段名对照见 28.1 节的表。

### 真实服务器（✅ 真实服务器）

用 curl 带假 access_token 发 mpnews：

```
$ curl -s -X POST -H "Content-Type: application/json" -d '{"chatid":"proj2026","msgtype":"mpnews","mpnews":{"articles":[{"title":"t","thumb_media_id":"x","content":"<p>a</p>"}]}}' "https://qyapi.weixin.qq.com/cgi-bin/appchat/send?access_token=abc123"
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797456184547532583679108], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}

$ curl -s -X POST -H "Content-Type: application/json" -d '{"chatid":"proj2026","msgtype":"mpnews","mpnews":{"articles":[{"title":"t"}]}}' "https://qyapi.weixin.qq.com/cgi-bin/appchat/send"
{"errcode":41001,"errmsg":"access_token missing, hint: [1797456185404102945240194], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=41001"}
```

第二条连封面和正文都没有，服务器也只报 41001：凭证先检查。本章 4 个程序直接连真实服务器运行，都在取 token 时得到 40013（示例企业 ID 是假的），✅ 真实服务器实测。

## 28.7 出错了怎么办

| errcode / 现象 | 原因 | 处理办法 | 实测 |
|---|---|---|---|
| 41006 缺少media_id参数 | 没有 thumb_media_id，或者写成了 news 的 picurl | 先上传封面，填 thumb_media_id | 模拟接口；⚠ 真实服务器未实测 |
| 40007 不合法的media_id参数 | thumb_media_id 写错或超过 3 天 | 发送前重新上传封面 | 模拟接口；⚠ 真实服务器未实测 |
| 41016 缺少title参数 | 没有 title，或者是空字符串 | 每篇都写标题 | 模拟接口；⚠ 真实服务器未实测 |
| 40035 不合法的参数 | 没有 content；文章数是 0 篇 | 每篇都写正文 | 模拟接口；⚠ 真实服务器未实测 |
| 45002 消息内容大小超过限制 | 正文超过 666K 个字节 | 删减，或者放到网站上改发 news | 模拟接口；⚠ 真实服务器未实测 |
| 45032 author 长度超过限制 | 作者超过 64 个字节 | 作者写短一点 | ⚠ 未实测（取自全局错误码文档） |
| 45008 图文消息的文章数量不符合系统限制 | 超过 8 篇 | 分几次发 | 模拟接口（9 篇，按全局错误码文档实现）；⚠ 真实服务器未实测 |
| 40014 / 41001 | access_token 不对 / 没带 | 见第 4 章 | ✅ 真实服务器 |
| 返回 0，正文里表格、颜色没显示 | 企业微信对 HTML 标签和样式有过滤 | 只用 `<p>`、`<b>`、`<br/>` 这类基本标签 | ⚠ 未实机验证 |
| 转发到企业外后别人打不开 | 外部阅读次数超过企业成员上限 × 3 | 要公开的内容放到网站上用 news | ⚠ 未实测（取自频率限制文档） |

---

## 🧱 类比

news 和 mpnews 的区别，很像 WebForm 页面里显示一篇文章的两种做法：

| WebForm 里的做法 | 企业微信 |
|---|---|
| 页面上放一个 `HyperLink`，`NavigateUrl` 指向另一台服务器上的文章 | news：`url` 指向你的网站 |
| 文章存在 SQL Server 的 `NVARCHAR(MAX)` 列里，页面用 `Literal` 直接输出 HTML | mpnews：`content` 存在企业微信 |
| 文章服务器宕机，链接就打不开 | news 的网站打不开，成员点开是错误页 |
| 列长度有限制，超了 `INSERT` 失败 | 正文超过 666K，整条发不出去 |
| 输出 HTML 前要过滤不安全的标签 | 企业微信对正文的 HTML 有自己的过滤（⚠ 规则未核实） |

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 从第 23 章复制代码改成 mpnews，报 41006 | 字段还是 picurl、url，mpnews 要 thumb_media_id、content | 对照 28.1 节的字段表逐个改 |
| 把 thumb_media_id 存起来下周再用，报 40007 | media_id 3 天有效 | 每次发送前重新上传封面 |
| 正文用 `content.Length` 判断长度，还是被拒 | 限制按字节算，中文一个字 3 个字节 | 用 `Encoding.UTF8.GetByteCount` |
| 正文在 C# 里写成普通字符串，满屏 `\"` | HTML 里双引号很多 | 用原始字符串 `"""`，或者像第 2 步一样放进文件 |
| 同一篇通知发到 5 个群，阅读数分成了 5 份 | 每次发送 mpnews 都是一篇新文章 | 要合并统计就自己记录；或者正文放网站用 news |
| 请求体里看到 `\u003Cp\u003E` | `PostAsJsonAsync` 没传 json 设置，默认设置把 `<`、`>` 转义了 | 传第三个参数 json（第 5 章 5.4 节） |

## 🎯 动手练习

### 练习 1：正文里放一张表格

改第 1 步的程序，发一篇「超声项目二期分工表」：正文里用 HTML 的 `<table>` 列出三个小组（硬件、软件、培训）的负责人和截止日期。表格在手机上能不能正常显示 ⚠ 未实机验证，连真实企业时请自己在手机上看一下。

**验收标准**：

- 模拟接口返回 0，程序输出发送成功；
- 正文里有 `<table>`、表头 `<th>` 和三行 `<tr>`；
- 能说出为什么表格在手机上不一定显示成你想的样子（28.2 节）。

### 练习 2：加「阅读原文」链接

在第 1 步的基础上，加一个「阅读原文」链接，指向 `https://www.example.com/news/2026/0410.html`（换成你们网站上的完整版通知）。

**验收标准**：

- 程序发送成功；
- 用 `SHOWMOCK=1`（或者自己打印请求体）能看到文章里多了 `content_source_url` 字段，其他字段不变。

卡住了看文末参考答案。

## 📌 一句话总结

mpnews 先上传封面，正文 HTML 写进请求，存在企业微信，不用自己的网站。

## 下一章

到这里，群里能发的各种消息都讲完了。批量往很多群发消息时，还有一条容易被忽略的规则：消息发多了会被悄悄丢弃，接口却返回成功。[第 29 章](ch29-send-limits.md)讲发送频率限制。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：只改正文和标题。表格的边框用 `border="1"`、`cellpadding="6"` 这种写在标签上的属性，不依赖样式表，被过滤的可能性小一些。原始字符串里属性的双引号不用转义。

```csharp
// Ch28Demo\Program.cs（练习 1：正文里放一张表格）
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

// ② 上传封面图：和第 25 章上传图片完全一样，type=image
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
if ((int)upJson!["errcode"]! != 0) { Console.WriteLine("上传失败：" + upJson.ToJsonString()); return; }
string thumbId = (string)upJson["media_id"]!;
Console.WriteLine($"① 封面上传成功，media_id：{thumbId}");

// ③ 正文里放一张表格。border、cellpadding 写在标签上，不依赖样式表
string content = """
    <p>二期各小组负责人和截止日期如下：</p>
    <table border="1" cellpadding="6" style="border-collapse:collapse">
      <tr><th>小组</th><th>负责人</th><th>截止日期</th></tr>
      <tr><td>硬件</td><td>李四</td><td>5 月 10 日</td></tr>
      <tr><td>软件</td><td>王五</td><td>5 月 20 日</td></tr>
      <tr><td>培训</td><td>张三</td><td>5 月 31 日</td></tr>
    </table>
    <p>项目办公室</p>
    """;

// ④ 发 mpnews：articles 是数组，这里只放一篇
var sendResp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "mpnews",
    mpnews = new
    {
        articles = new[]
        {
            new
            {
                title = "超声项目二期分工表",              // 必填，不超过 128 个字节
                thumb_media_id = thumbId,                  // 必填，封面图的 media_id
                author = "项目办公室",                      // 可以不写，不超过 64 个字节
                content,                                   // 必填，正文 HTML，不超过 666K 个字节
                digest = "硬件、软件、培训三个小组的负责人和截止日期",
            },
        },
    },
}, json);
var sendJson = await sendResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)sendJson!["errcode"]! != 0) { Console.WriteLine("发送失败：" + sendJson.ToJsonString()); return; }
Console.WriteLine("② mpnews 图文已发到 proj2026（2026年超声项目群）");
```

模拟接口实测输出：

```
① 封面上传成功，media_id：MOCK_MEDIA_0001_3a8asd892asd8asd
② mpnews 图文已发到 proj2026（2026年超声项目群）
```

官方文档只说 content「支持 html 标签」，没有列出支持哪些。表格能不能显示边框、在手机窄屏上会不会挤在一起，⚠ 未实机验证。正式使用前先发到一个测试群看一下效果；表格很宽时，改成「硬件：李四，5 月 10 日」这样一行一项更稳妥。

### 练习 2 参考答案

思路：文章对象里加一个 `content_source_url` 字段，其他不变。

```csharp
// Ch28Demo\Program.cs（练习 2：加「阅读原文」链接）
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

// ② 上传封面图：和第 25 章上传图片完全一样，type=image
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
if ((int)upJson!["errcode"]! != 0) { Console.WriteLine("上传失败：" + upJson.ToJsonString()); return; }
string thumbId = (string)upJson["media_id"]!;
Console.WriteLine($"① 封面上传成功，media_id：{thumbId}");

// ③ 正文是一段 HTML。C# 11 起的原始字符串 """ … """ 里，双引号和换行都不用转义
string content = """
    <p>各位同事：</p>
    <p>2026 年超声项目一期已于 4 月 10 日通过客户验收，感谢大家三个月来的付出。</p>
    <p><b>下一步安排</b></p>
    <p>1. 4 月 15 日前提交一期总结；<br/>2. 4 月 20 日召开二期启动会，地点 3 楼会议室。</p>
    <p>项目办公室</p>
    """;

// ④ 发 mpnews：articles 是数组，这里只放一篇
var sendResp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "mpnews",
    mpnews = new
    {
        articles = new[]
        {
            new
            {
                title = "超声项目一期顺利验收",            // 必填，不超过 128 个字节
                thumb_media_id = thumbId,                  // 必填，封面图的 media_id
                author = "项目办公室",                      // 可以不写，不超过 64 个字节
                content,                                   // 必填，正文 HTML，不超过 666K 个字节
                content_source_url = "https://www.example.com/news/2026/0410.html",   // 点「阅读原文」打开的网址
                digest = "一期验收通过，4 月 20 日二期启动", // 可以不写，列表里显示的摘要
            },
        },
    },
}, json);
var sendJson = await sendResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)sendJson!["errcode"]! != 0) { Console.WriteLine("发送失败：" + sendJson.ToJsonString()); return; }
Console.WriteLine("② mpnews 图文已发到 proj2026（2026年超声项目群）");
```

模拟接口实测输出：

```
① 封面上传成功，media_id：MOCK_MEDIA_0001_3a8asd892asd8asd
② mpnews 图文已发到 proj2026（2026年超声项目群）
```

模拟接口收到的请求体里，`content` 后面多了一项（节选）：

```
"content_source_url":"https://www.example.com/news/2026/0410.html"
```

匿名对象的属性按代码里写的顺序变成 JSON 字段，顺序对服务器没有影响。content_source_url 指向的网页和 news 的 url 一样，要能从公网打开。
