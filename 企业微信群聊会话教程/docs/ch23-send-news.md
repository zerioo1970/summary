# 第 23 章 发图文消息

## 这一章解决什么问题

公司内刊、项目喜报、放假通知，常常是「一张图 + 一个标题 + 点进去看全文」。一周有好几条这样的消息时，一条条发会刷屏。

图文消息（news）一次可以发 1 到 8 条图文，每条有自己的标题、图片和链接，在群里合成一条消息显示。这一章先发 1 条，再一次发 3 条，并讲清楚它和第 22 章文本卡片的区别、图片地址要放在哪里。

## 开始之前

- 前面几章你已经会了：
  - 第 19 章：`appchat/send` 的请求体结构（chatid + msgtype + 同名字段）；
  - 第 22 章：文本卡片的 title、description、url。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。练习 1 要用 SQL Server。
- 图文的图片和点开的网页都要放在你们自己的网站上。本章的图片用官方文档示例里的那张（`res.mail.qq.com` 上的一张 PNG，沙箱里用 curl 实测能打开，返回 200），链接用 `https://work.weixin.qq.com/`。
- 本章预计用时：40 分钟。

本章的新概念有两个：**`news`**、**`articles`**。

---

## 23.1 和文本卡片的区别

**白话定义**：图文消息（msgtype 为 `news`）是一组「标题 + 描述 + 图片 + 链接」。每一组叫一条图文（article），全部放在 `articles` 数组里，一次 1 到 8 条。点哪一条，就打开哪一条的链接。

![文本卡片和图文消息的区别](images/ch23-03-文本卡片和图文的区别.png)

| | textcard 文本卡片（第 22 章） | news 图文消息 |
|---|---|---|
| 一次几件事 | 1 件 | 1 到 8 件 |
| 图片 | 没有 | 每条可以有一张，填图片网址 `picurl` |
| 描述 | 必填，可以用 div 分颜色 | 可不填。官方没说支持 div 颜色（⚠ 未核实），本书只写纯文字 |
| 按钮 | 有，`btntxt` | 没有 |

**图片是怎样到手机上的**：请求体里只有图片的**网址** `picurl`，没有图片本身。企业微信拿到网址后自己去取图片（官方文档没写是企业微信服务器去取还是成员的手机去取，⚠ 未核实）。所以：

| 图片放在哪 | 能不能显示 |
|---|---|
| 公网上能直接打开的地址（公司官网、对象存储） | 能 |
| 内网地址，比如 `http://192.168.1.10/a.jpg` | 不能，外面访问不到（⚠ 未实机验证） |
| 要登录才能打开的地址 | 不能（⚠ 未实机验证） |

要发存在你电脑上的图片本身，用第 24、25 章：先上传取得 media_id，再发图片消息。

**用在什么场景**：

| 场景 | 为什么用图文 |
|---|---|
| 每周把几条公司新闻一起发出 | 一条消息放 3–5 条，不刷屏 |
| 项目喜报、活动回顾 | 有图片更醒目 |
| 新产品介绍 | 点进去看完整介绍页 |

**什么时候不该用**：

| 情况 | 更合适的做法 |
|---|---|
| 内容就是一张单据，没有图片 | 第 22 章的文本卡片，有按钮、有颜色 |
| 没有自己的网站放正文 | 每条图文的 url 是必填的。正文想存在企业微信里，用第 28 章的 mpnews |
| 图片在内网或本机上 | 先上传（第 24 章），发图片消息（第 25 章）或 mpnews（第 28 章） |
| 只有一句话 | 文本消息（第 19 章） |

## 23.2 接口原始格式

```
POST https://qyapi.weixin.qq.com/cgi-bin/appchat/send?access_token=ACCESS_TOKEN
```

```json
{
  "chatid": "proj2026",
  "msgtype": "news",
  "news": {
    "articles": [
      {
        "title": "超声项目一期顺利验收",
        "description": "客户对设备性能和培训服务给予了高度评价。",
        "url": "https://work.weixin.qq.com/",
        "picurl": "https://res.mail.qq.com/node/ww/wwopenmng/images/independent/doc/test_pic_msg1.png"
      }
    ]
  },
  "safe": 0
}
```

| 参数 | 必填 | 说明 |
|---|---|---|
| chatid | 是 | 群的编号 |
| msgtype | 是 | 固定写 `news` |
| news.articles | 是 | 图文数组，1 到 8 条 |
| articles[].title | 是 | 标题，不超过 128 字节，超过自动截断 |
| articles[].description | 否 | 描述，不超过 512 字节，超过自动截断 |
| articles[].url | 是 | 点击后跳转的链接 |
| articles[].picurl | 否 | 图片链接，支持 JPG、PNG 格式。较好的效果是大图 1068×455、小图 150×150 |
| safe | 否 | 是否保密消息，默认 0 |

返回只有 errcode 和 errmsg。用 curl 带假 token 调一次，同样得到 40014（✅ 真实服务器，凭证先被检查，和第 19 章 19.3 节相同）。

格式依据官方文档 [应用推送消息](https://developer.work.weixin.qq.com/document/path/90248)，内容已转述。

结构比前几章多了一层：

| 层 | 是什么 | C# 里怎么写 |
|---|---|---|
| `news` | 对象 | `news = new { … }` |
| `news.articles` | 数组 | `articles = new[] { … }` |
| `articles[0]` | 对象，一条图文 | `new { title = …, url = …, … }` |

## 23.3 第 1 步：发一条图文

![一条图文的四个字段，对应消息的哪里](images/ch23-01-图文字段对应.png)

### 代码

在 `D:\wecom-chat` 里新建项目 `Ch23Demo`（`dotnet new console -n Ch23Demo`，再 `cd Ch23Demo`），`Program.cs` 整个替换成：

```csharp
// Ch23Demo\Program.cs（第 1 步：发一条图文）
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

// ② news 里只有一个字段 articles，它是数组：一条图文就是数组里的一个对象。
//    picurl 是图片的网址，企业微信去这个地址取图，所以图片要放在手机能访问到的地方
var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "news",
    news = new
    {
        articles = new[]
        {
            new
            {
                title = "超声项目一期顺利验收",
                description = "客户对设备性能和培训服务给予了高度评价。",
                url = "https://work.weixin.qq.com/",
                picurl = "https://res.mail.qq.com/node/ww/wwopenmng/images/independent/doc/test_pic_msg1.png",
            },
        },
    },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine("图文消息已发出");
```

### 运行结果（模拟接口实测）

```
PS D:\wecom-chat\Ch23Demo> dotnet run
图文消息已发出
```

模拟接口收到的请求体（`SHOWMOCK=1` 实测）：

```json
{"chatid":"proj2026","msgtype":"news","news":{"articles":[{"title":"超声项目一期顺利验收","description":"客户对设备性能和培训服务给予了高度评价。","url":"https://work.weixin.qq.com/","picurl":"https://res.mail.qq.com/node/ww/wwopenmng/images/independent/doc/test_pic_msg1.png"}]}}
```

⚠ 真实企业的成功输出、图文在手机上的排版都未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `news = new { articles = new[] { new { … } } }` | 三层嵌套：对象里有数组，数组里有对象。只有一条也要写成数组 |
| `new[] { new { title = …, … } }` | 元素是匿名对象的数组，C# 推断出元素类型，序列化成 `[{…}]` |
| `picurl` | 图片的网址。示例用的是官方文档里的图片，换成你们网站上的 |
| `url` | 点这条图文打开的网页 |

## 23.4 第 2 步：一次发 3 条

![articles 数组里放 3 个对象，就是 3 条图文](images/ch23-02-一次发三条.png)

### 代码

`Program.cs` 整个替换成：

```csharp
// Ch23Demo\Program.cs（第 2 步：一次发 3 条图文）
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

// ② 先把 3 条图文放进一个数组。每个匿名对象的字段名和类型都一样，C# 才能把它们放进同一个数组。
//    示例图片用官方文档里的那张，换成你们自己网站上的图片地址
string pic = "https://res.mail.qq.com/node/ww/wwopenmng/images/independent/doc/test_pic_msg1.png";
var articles = new[]
{
    new { title = "超声项目一期顺利验收", description = "客户对设备性能和培训服务给予了高度评价。", url = "https://work.weixin.qq.com/", picurl = pic },
    new { title = "华东区 12 月销售额创新高", description = "同比增长 35%，感谢各位同事。", url = "https://work.weixin.qq.com/", picurl = pic },
    new { title = "2027 年春节放假安排", description = "1 月 28 日至 2 月 4 日放假，共 8 天。", url = "https://work.weixin.qq.com/", picurl = pic },
};

// ③ 官方限制 1 到 8 条，发之前自己检查
if (articles.Length < 1 || articles.Length > 8) { Console.WriteLine($"图文有 {articles.Length} 条，只能是 1 到 8 条"); return; }

var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "news",
    news = new { articles },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine($"图文消息已发出，共 {articles.Length} 条");
```

### 运行结果（模拟接口实测）

```
图文消息已发出，共 3 条
```

模拟接口收到的 `articles` 是 3 个对象，顺序和代码里一样。⚠ 手机上的排版未实机验证：图里画的是常见的多图文排法，第一条大图、后面几条小图。官方给出大图 1068×455、小图 150×150 两个建议尺寸，正好对应这种排法，但官方没有写明哪一条用大图。

### 拆解

| 代码 | 作用 |
|---|---|
| `var articles = new[] { new {…}, new {…}, new {…} };` | 三个匿名对象的**字段名、顺序、类型完全一样**，C# 才认为它们是同一个匿名类型，才能放进一个数组。有一个少写了 description，编译就报错（CS0826，找不到最佳类型；沙箱编译实测） |
| `if (articles.Length < 1 \|\| articles.Length > 8)` | 发之前自己检查条数，原因见 23.5 改坏 1 |
| `news = new { articles }` | 属性名取变量名，等于 `articles = articles` |
| `string pic = …` | 三条用同一张示例图片，只为少写几遍长地址。实际每条用各自的图片 |

如果有的图文没有图片，三个匿名对象就对不上了。这时用 `JsonObject` 按条件加字段，见练习 2。

## 23.5 改坏一处试试

### 改坏 1：9 条

在第 2 步代码 `// ③ 官方限制 1 到 8 条` 那行注释的前面插一行，把数组变成 9 条（把第 1 条重复 9 次）：

```csharp
articles = Enumerable.Repeat(articles[0], 9).ToArray();
```

运行结果（模拟接口实测）：

```
图文有 9 条，只能是 1 到 8 条
```

程序在本地拦住了。再把检查那一行删掉，让它发出去（模拟接口实测）：

```
{"errcode":45008,"errmsg":"article size out of limit, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=45008"}
```

模拟接口返回 45008。官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313) 里 45008 是「图文消息的文章数量不符合系统限制」，排查建议是图文消息的文章数量不能超过 8 条（内容已转述），模拟接口按这一条实现。⚠ 真实服务器超过 8 条时返回什么未实测。处理办法：多于 8 条就分两次发，或者只发最新的 8 条。

把数组改成 0 条（`articles.Take(0).ToArray()`）并去掉检查，模拟接口返回 40035（不合法的参数，模拟接口实测）：

```
{"errcode":40035,"errmsg":"invalid parameter, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40035"}
```

官方文档没写 0 条时返回哪个错误码，模拟接口用了 40035（⚠ 真实服务器未实测）。

### 改坏 2：图片地址打不开

把 `pic` 改成一个不存在的地址：

```csharp
string pic = "https://erp.example.com/images/no-such-file.jpg";
```

运行结果（模拟接口实测）：

```
图文消息已发出，共 3 条
```

接口返回成功。服务器收到的只是一个字符串，发送时不会去检查它能不能打开（模拟接口如此；真实服务器是否检查 ⚠ 未实测）。这个地址在沙箱里用 curl 实测打不开（域名解析失败）。手机上会显示空白、默认占位图还是不显示图片区域，⚠ 未实机验证。

所以图片地址出问题时，程序发现不了，只能靠人在手机上看到。发之前可以用 `HttpClient` 先请求一次图片地址，返回 200 再发（本书不展开）。

## 23.6 出错了怎么办

| 现象 | 原因 | 处理办法 | 实测 |
|---|---|---|---|
| errcode 40014 / 41001 | access_token 不对或缺失 | 同第 19 章 | ✅ 真实服务器 |
| 45008 图文消息的文章数量不符合系统限制 | articles 超过 8 条 | 发前检查条数，多了分批 | 模拟接口（按全局错误码文档实现）；⚠ 真实服务器未实测 |
| 40035 不合法的参数 | articles 是空数组（0 条） | 没有内容就不发 | 模拟接口；⚠ 真实服务器的错误码未实测，文档没写 |
| 返回 0，图片不显示 | picurl 打不开：内网地址、要登录、拼错、格式不是 JPG/PNG | 在手机浏览器里打开一次 picurl；图片放到公网地址 | ⚠ 未实机验证 |
| 返回 0，点开 404 | url 拼错 | 在浏览器里打开一次 url | ⚠ 未实机验证 |
| 编译错误 CS0826 | 数组里几个匿名对象的字段不一样 | 字段写成一样，或改用 `JsonArray` + `JsonObject`（练习 2） | 沙箱编译实测 |
| 标题后半截没了 | 超过 128 字节，自动截断 | 标题控制在 40 个汉字以内 | ⚠ 未实机验证 |

---

## 🧱 类比

图文消息很像公司公告栏上**一次贴一组海报**：

| 公告栏 | 图文消息 |
|---|---|
| 一次最多贴 8 张 | articles 1 到 8 条 |
| 每张海报有标题、照片、一句话简介 | title、picurl、description |
| 海报上印二维码，扫了看全文 | url，点了打开网页 |
| 照片要先洗出来贴上去 | 图片要先放在能公开访问的网址上 |

用 SQL 对照：`articles` 数组就像一个 `SELECT TOP 8 Title, Summary, Url, PicUrl FROM 新闻表` 的结果集，一行就是一条图文。练习 1 就是这样做的。

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 超过 8 条报错 | 官方限制 1 到 8 条 | 发前检查，多了分批或取最新 8 条 |
| 只有一条也报错或格式不对 | 写成了 `articles = new { … }`（对象），不是数组 | 写成 `new[] { new { … } }` |
| 图片不显示，接口却返回 0 | picurl 是内网地址或需要登录 | 放到公网；本机图片用第 24–25 章上传 |
| 匿名对象数组编译不过 | 有的元素少了字段 | 字段一致，或用 `JsonObject` |
| 照抄官方示例用了 http:// 的图片地址 | 官方示例的图片地址是 http，明文传输；http 图片在客户端能否正常显示 ⚠ 未实机验证 | 图片、链接都用 https://（示例图片的 https 地址沙箱实测能打开） |

## 🎯 动手练习

### 练习 1：从数据库读最近 3 条新闻发出

在 `WeComDemo` 库里建一张新闻表 `dbo.CompanyNews`（建表脚本在答案里），放几条数据。程序按发布时间倒序读出最近 3 条，作为 3 条图文发到 proj2026。

**验收标准**：

- 用 `TOP 3 … ORDER BY PublishTime DESC` 读，不是读全部再在 C# 里取前 3 条；
- 表里没有数据时，输出提示并且不发送；
- 输出「图文消息已发出，共 N 条」，N 等于读出的行数。

### 练习 2：没有图片时怎样处理

发 2 条图文：第 1 条有图片，第 2 条没有图片。没有图片的那一条，请求体里**不要有 picurl 字段**（而不是 `"picurl": null` 或 `""`）。

**验收标准**：

- 程序输出每条有没有 picurl；
- 模拟接口收到的请求体里，第 2 条只有 title 和 url。

卡住了看文末参考答案。

## 📌 一句话总结

news 的 articles 数组放 1–8 条图文，图片只传网址，要公网能打开。

## 下一章

图文消息的图片只能是网址。要把电脑上的图片、文件发进群里，先得把它上传到企业微信。[第 24 章](ch24-upload-media.md)讲 `media/upload` 上传临时素材、取得 media_id。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：读出几行事先不知道，匿名对象数组要在写代码时就确定元素，不方便。改用 `JsonArray`，每读一行就 `Add` 一个 `JsonObject`。`JsonArray` 可以直接放进匿名对象 `new { articles }`，序列化结果和匿名对象数组一样。

建表脚本（在 SSMS 里对 `WeComDemo` 库执行）：

```sql
CREATE TABLE dbo.CompanyNews (
    NewsId      INT IDENTITY(1,1) PRIMARY KEY,
    Title       NVARCHAR(40)   NOT NULL,   -- 40 个汉字约 120 字节，不超过 128 字节
    Summary     NVARCHAR(150)  NOT NULL,   -- 150 个汉字约 450 字节，不超过 512 字节
    Url         NVARCHAR(500)  NOT NULL,
    PicUrl      NVARCHAR(500)  NOT NULL,
    PublishTime DATETIME2      NOT NULL DEFAULT SYSDATETIME()
);

INSERT INTO dbo.CompanyNews (Title, Summary, Url, PicUrl, PublishTime) VALUES
(N'超声项目一期顺利验收', N'客户对设备性能和培训服务给予了高度评价。', N'https://work.weixin.qq.com/', N'https://res.mail.qq.com/node/ww/wwopenmng/images/independent/doc/test_pic_msg1.png', '2026-12-14'),
(N'华东区 12 月销售额创新高', N'同比增长 35%，感谢各位同事。', N'https://work.weixin.qq.com/', N'https://res.mail.qq.com/node/ww/wwopenmng/images/independent/doc/test_pic_msg1.png', '2026-12-15'),
(N'2027 年春节放假安排', N'1 月 28 日至 2 月 4 日放假，共 8 天。', N'https://work.weixin.qq.com/', N'https://res.mail.qq.com/node/ww/wwopenmng/images/independent/doc/test_pic_msg1.png', '2026-12-16');
```

项目要先装两个 NuGet 包（第 9 章 9.3 节讲过）：

```
PS D:\wecom-chat\Ch23Demo> dotnet add package Microsoft.Data.SqlClient --version 7.1.1
PS D:\wecom-chat\Ch23Demo> dotnet add package System.Security.Cryptography.Pkcs --version 10.0.16
```

```csharp
// Ch23Demo\Program.cs（练习 1：从数据库读最近 3 条新闻发出）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";

// ① 读最近 3 条新闻，每一行变成一个 JsonObject，放进 JsonArray。
//    行数是运行时才知道的，所以不用匿名对象数组，用 JsonArray 一条条加
var articles = new JsonArray();
using (var conn = new SqlConnection(connStr))
{
    conn.Open();
    var cmd = new SqlCommand("SELECT TOP 3 Title, Summary, Url, PicUrl FROM dbo.CompanyNews ORDER BY PublishTime DESC", conn);
    using var reader = cmd.ExecuteReader();
    while (reader.Read())
    {
        articles.Add(new JsonObject
        {
            ["title"] = reader.GetString(0),
            ["description"] = reader.GetString(1),
            ["url"] = reader.GetString(2),
            ["picurl"] = reader.GetString(3),
        });
    }
}
if (articles.Count == 0) { Console.WriteLine("表里没有新闻，不发送"); return; }

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ② 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ③ JsonArray 可以直接放进匿名对象，序列化后就是 JSON 数组
var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "news",
    news = new { articles },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine($"图文消息已发出，共 {articles.Count} 条");
```

运行结果（沙箱里的 SQL Server 2022 + 模拟接口实测，先执行了上面的建表脚本）：

```
图文消息已发出，共 3 条
```

模拟接口收到的请求体（`SHOWMOCK=1` 实测）。`JsonArray` 放进匿名对象后同样按 json 设置序列化，中文原样；顺序是 12 月 16 日、15 日、14 日，最新的在最前面：

```
{"chatid":"proj2026","msgtype":"news","news":{"articles":[{"title":"2027 年春节放假安排","description":"1 月 28 日至 2 月 4 日放假，共 8 天。","url":"https://work.weixin.qq.com/","picurl":"https://res.mail.qq.com/node/ww/wwopenmng/images/independent/doc/test_pic_msg1.png"},{"title":"华东区 12 月销售额创新高","description":"同比增长 35%，感谢各位同事。","url":"https://work.weixin.qq.com/","picurl":"https://res.mail.qq.com/node/ww/wwopenmng/images/independent/doc/test_pic_msg1.png"},{"title":"超声项目一期顺利验收","description":"客户对设备性能和培训服务给予了高度评价。","url":"https://work.weixin.qq.com/","picurl":"https://res.mail.qq.com/node/ww/wwopenmng/images/independent/doc/test_pic_msg1.png"}]}}
```

⚠ 真实企业的成功输出和手机上的显示效果未实机验证。表里 `Title` 定成 `NVARCHAR(40)`，是在数据库这一层就防住标题超过 128 字节被截断。

### 练习 2 参考答案

思路：匿名对象的字段在写代码时就固定了，要「有就加、没有就不加」，用 `JsonObject`：它像一个字典，字段可以在运行时一个个加。`a["picurl"] = …` 只在有图片时执行，没有图片的那条就没有这个字段。

```csharp
// Ch23Demo\Program.cs（练习 2：有的图文没有图片）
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

// ② 第 2 条没有图片，PicUrl 是 null
var news = new[]
{
    (Title: "超声项目一期顺利验收", Url: "https://work.weixin.qq.com/", PicUrl: (string?)"https://res.mail.qq.com/node/ww/wwopenmng/images/independent/doc/test_pic_msg1.png"),
    (Title: "2027 年春节放假安排", Url: "https://work.weixin.qq.com/", PicUrl: (string?)null),
};

// ③ 有图片才加 picurl 字段：按条件加字段时用 JsonObject（匿名对象的字段是固定的）
var articles = new JsonArray();
foreach (var n in news)
{
    var a = new JsonObject { ["title"] = n.Title, ["url"] = n.Url };
    if (!string.IsNullOrEmpty(n.PicUrl)) a["picurl"] = n.PicUrl;
    articles.Add(a);
    Console.WriteLine($"{n.Title}：{(a.ContainsKey("picurl") ? "有 picurl" : "没有 picurl 字段")}");
}

var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "news",
    news = new { articles },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine($"图文消息已发出，共 {articles.Count} 条");
```

模拟接口实测输出：

```
超声项目一期顺利验收：有 picurl
2027 年春节放假安排：没有 picurl 字段
图文消息已发出，共 2 条
```

模拟接口收到的请求体（`SHOWMOCK=1` 实测）：

```json
{"chatid":"proj2026","msgtype":"news","news":{"articles":[{"title":"超声项目一期顺利验收","url":"https://work.weixin.qq.com/","picurl":"https://res.mail.qq.com/node/ww/wwopenmng/images/independent/doc/test_pic_msg1.png"},{"title":"2027 年春节放假安排","url":"https://work.weixin.qq.com/"}]}}
```

为什么不发 `"picurl": ""`：官方说 picurl 可不填，没说空字符串会怎样。不传这个字段是文档写明的情况，空字符串不是（⚠ 空字符串的效果未实测）。没有图片的那一条在手机上显示成什么样（只有标题，还是有默认图），⚠ 未实机验证。
