# 第 18 章 图文消息

> 返回 [目录](../README.md)

## 这一章解决什么问题

第 15–17 章的消息都只有文字。公司的大会通知、活动海报、每周新闻，配上一张图更容易被点开。

图文消息（msgtype `news`）就是为这个准备的：一条消息里放 1 到 8 条「图文」，每条有标题、描述、一张图片和一个链接，点了打开对应的网页。图片不用上传，只给一个**网址**，企业微信自己去下载。这一章先发一条带图的通知，再一次发三条。

## 开始之前

- 前面几章你已经会了：
  - 第 5–8 章：取 access_token，`message/send` 的请求体结构，判断结果；
  - 第 10 章：`toparty` 发给部门。本章发给部门 2 销售部，销售部和华东区的四个人都会收到；
  - 第 17 章：链接要带 `https://`，要手机能访问。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK，「通知助手」的企业 ID、Secret、AgentId（第 2 章）。
- 本章预计用时：45 分钟。

本章的新概念有三个：**news 图文消息**、**articles 数组**（一条消息里的多条图文）、**picurl**（图片的网址）。

---

## 18.1 图文消息是什么，什么时候用

**白话定义**：图文消息是一张或一组带图片的链接卡片。JSON 里的 `news.articles` 是一个数组，数组里每个元素是一条图文，有 `title`、`description`、`url`、`picurl` 四个字段。

![图文消息：一条 article 的四个字段](images/ch18-01-图文字段对应.png)

示意图，按官方文档的参数说明绘制，实际排版以企业微信为准（⚠ 未实机验证）。

**用在什么场景**：

| 场景 | 为什么用图文消息 |
|---|---|
| 大会、培训、活动通知 | 配一张海报，比纯文字醒目 |
| 每周新闻、制度更新汇总 | 一条消息放几条，每条一个链接 |
| 图片已经在公司官网或文件服务器上 | 只要给地址，不用上传 |

**什么时候不该用**：

| 情况 | 原因 | 更合适的做法 |
|---|---|---|
| 图片只在你电脑上，或在公司内网里 | picurl 要企业微信能下载到（18.4） | 先上传（第 19 章），再发图片消息（第 20 章） |
| 正文要存在企业微信里，不想自己做网页 | news 只放链接，正文在你的网站上 | 第 23 章 mpnews，正文直接写在消息里 |
| 要设成保密消息 | news 不支持 `safe = 1`，返回 40074（18.6） | mpnews 或文件消息（第 21、23 章） |
| 没有图、只有一个链接 | 用 news 也行，但文本卡片能写多行描述和颜色 | 第 17 章文本卡片 |

## 18.2 接口原始格式

### 请求

```
POST https://qyapi.weixin.qq.com/cgi-bin/message/send?access_token=ACCESS_TOKEN
```

```json
{
  "toparty": "2",
  "msgtype": "news",
  "agentid": 1000002,
  "news": {
    "articles": [
      {
        "title": "2026 年度销售大会日程公布",
        "description": "12 月 28 日 9:00，总部 3 楼大会议室",
        "url": "https://www.example.com/notice/2026-sales-meeting",
        "picurl": "https://res.mail.qq.com/node/ww/wwopenmng/images/independent/doc/test_pic_msg1.png"
      }
    ]
  },
  "enable_id_trans": 0,
  "enable_duplicate_check": 0,
  "duplicate_check_interval": 1800
}
```

| 参数 | 必填 | 说明 |
|---|---|---|
| touser、toparty、totag | 至少一个 | 和前几章一样 |
| msgtype | 是 | 固定写 `news` |
| agentid | 是 | 应用的 AgentId |
| news.articles | 是 | 图文数组，**1 到 8 条** |
| articles[].title | 是 | 标题，不超过 128 个字节，超过自动截断；支持 id 转译 |
| articles[].description | 否 | 描述，不超过 512 个字节，超过自动截断；支持 id 转译 |
| articles[].url | 否 | 点了打开的链接，最长 2048 字节，要包含协议头；**和小程序二选一，必须填一个** |
| articles[].picurl | 否 | 图片链接，最长 2048 字节，支持 JPG、PNG；较好的效果是大图 1068×455、小图 150×150 |
| articles[].appid、pagepath | 否 | 点了打开小程序：小程序 appid 和页面路径必须同时填，填了就忽略 url。小程序要和应用关联，本书不用 |
| enable_id_trans | 否 | id 转译（第 27 章） |
| enable_duplicate_check、duplicate_check_interval | 否 | 重复消息检查（第 26 章） |

几点说明：

- 这里的长度单位是**字节**：128 字节的标题约 42 个汉字。第 17 章文本卡片写的是「字符」，官方原文两处单位不同（⚠ 实际算法未核实）。
- 参数表里没有 `safe`。全局错误码 40074 的说明是「news 消息不支持保密消息类型，图文消息要保密需改用 mpnews」。这一条在第 21 章保密消息里细讲。
- `picurl` 是网址，不是文件，也不是 media_id。

### 返回

和文本消息一样：`errcode`、`errmsg`、`invaliduser`、`invalidparty`、`invalidtag`、`unlicenseduser`、`msgid`（第 15 章 15.2）。

格式依据官方文档 [发送应用消息](https://developer.work.weixin.qq.com/document/path/90236) 的「图文消息」（内容已转述）。

### 真实服务器

用 curl 带假 token 调 `message/send` 返回 40014，不带 token 返回 41001（✅ 真实服务器，2026-12-16 实测，输出见第 15 章 15.2）。

## 18.3 第 1 步：发一条带图的通知

### 建项目

```
PS D:\wecom-msg> dotnet new console -n Ch18Demo
PS D:\wecom-msg> cd Ch18Demo
```

### 代码

`Program.cs` 整个替换成：

```csharp
// Ch18Demo\Program.cs（第 1 步：发一条带图片的图文消息）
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

// ② news.articles 是一个数组，这里只放一条。图片只给地址，企业微信自己去下载
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    toparty = "2",                 // 部门 2 销售部，含下级部门华东区（第 10 章）
    msgtype = "news",
    agentid = agentId,
    news = new
    {
        articles = new[]
        {
            new
            {
                title = "2026 年度销售大会日程公布",
                description = "12 月 28 日 9:00，总部 3 楼大会议室，请各区域负责人提前 15 分钟到场",
                url = "https://www.example.com/notice/2026-sales-meeting",   // 点了打开的页面
                // 图片地址要公网能访问；这是官方文档示例里的图片
                picurl = "https://res.mail.qq.com/node/ww/wwopenmng/images/independent/doc/test_pic_msg1.png",
            },
        },
    },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
```

### 运行

```
PS D:\wecom-msg\Ch18Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口收到的请求体和投递日志（`SHOWMOCK=1` 实测）：

```
{"toparty":"2","msgtype":"news","agentid":1000002,"news":{"articles":[{"title":"2026 年度销售大会日程公布","description":"12 月 28 日 9:00，总部 3 楼大会议室，请各区域负责人提前 15 分钟到场","url":"https://www.example.com/notice/2026-sales-meeting","picurl":"https://res.mail.qq.com/node/ww/wwopenmng/images/independent/doc/test_pic_msg1.png"}]}}
[收到] zhangsan 张三  news  2026 年度销售大会日程公布
[收到] lisi 李四  news  2026 年度销售大会日程公布
[收到] wangwu 王五  news  2026 年度销售大会日程公布
[收到] zhaoliu 赵六  news  2026 年度销售大会日程公布
```

发给销售部，下级部门华东区的王五、赵六也收到了（模拟接口按「包含下级部门」处理，⚠ 真实服务器未实测，见第 10 章）。孙七在根部门，不在发送范围内。⚠ 真实企业的成功输出和手机显示未实机验证。

代码里的图片地址是官方文档示例用的图片。在沙箱里用 curl 访问它，返回 200、`image/png`、90662 字节，说明是公网能下载到的图片。`url` 用的 `www.example.com` 是示例域名，换成你公司的通知页面。

### 拆解

| 代码 | 作用 |
|---|---|
| `news = new { articles = new[] { new { ... } } }` | 三层嵌套：`news` 对象里有 `articles` 数组，数组里是一个匿名对象。C# 的 `new[] { ... }` 序列化成 JSON 的 `[ ... ]` |
| `title`、`description` | 标题和描述 |
| `url` | 点了打开的通知页面 |
| `picurl` | 图片网址。程序**不下载、不上传**这张图，只把地址交给企业微信 |
| `toparty = "2"` | 部门 ID 写成字符串，多个部门用 `\|` 分隔（第 10 章） |

## 18.4 图片地址要公网能访问

`picurl` 只是一个字符串，接口不检查它能不能打开（18.6 改坏 2）。图片由企业微信那一边按地址去下载：

![picurl 只是一个网址：图片由企业微信那一边去下载](images/ch18-03-图片地址要公网能访问.png)

官方文档没写是企业微信的服务器去下载，还是接收人的手机去下载（⚠ 未核实）。不管哪一种，**内网地址都不行**：企业微信服务器在腾讯的机房里，访问不到你公司的 `192.168.x.x`；手机在外面用 4G 时也访问不到。

| 图片在哪里 | 怎样发 |
|---|---|
| 公司官网、公网能访问的文件服务器、云存储 | 本章：picurl 写网址 |
| 只在内网服务器上 | 让管理员把图片放到公网能访问的地方；或者走下面一行 |
| 在你电脑上、程序刚生成的报表截图 | 先用 `media/upload` 上传（第 19 章），再发图片消息（第 20 章）或 mpnews（第 23 章） |

和 WebForm 对照：这和你在 `.aspx` 里写 `<img src="…">` 一样。页面发给浏览器的只是地址，图片由浏览器自己去取；地址只有你内网能访问，外面的人打开页面就看不到图。

## 18.5 第 2 步：一次发三条

### 代码

`Program.cs` 整个替换成：

```csharp
// Ch18Demo\Program.cs（第 2 步：一次发三条图文，第一条大图、后面小图）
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

// ① 三条通知。真实程序里从通知表查出来（第 30 章）
string site = "https://www.example.com/notice/";
var notices = new[]
{
    (Title: "2026 年度销售大会日程公布", Page: "2026-sales-meeting", Pic: "banner-1068x455.png"),
    (Title: "华东区 12 月业绩排名", Page: "2026-12-ranking", Pic: "thumb-ranking.png"),
    (Title: "春节值班安排征集意见", Page: "2027-spring-duty", Pic: "thumb-duty.png"),
};

// ② 用 Select 把每条通知变成一个匿名对象，ToArray 后序列化成 JSON 数组
var articles = notices.Select(n => new
{
    title = n.Title,
    url = site + n.Page,
    picurl = "https://www.example.com/img/" + n.Pic,
}).ToArray();
Console.WriteLine($"共 {articles.Length} 条图文（上限 8 条）");

// ③ 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    toparty = "2",
    msgtype = "news",
    agentid = agentId,
    news = new { articles },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ④ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
```

### 运行结果（模拟接口实测）

```
共 3 条图文（上限 8 条）
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口收到的请求体和投递日志（`SHOWMOCK=1` 实测，投递日志节选张三一行）：

```
{"toparty":"2","msgtype":"news","agentid":1000002,"news":{"articles":[{"title":"2026 年度销售大会日程公布","url":"https://www.example.com/notice/2026-sales-meeting","picurl":"https://www.example.com/img/banner-1068x455.png"},{"title":"华东区 12 月业绩排名","url":"https://www.example.com/notice/2026-12-ranking","picurl":"https://www.example.com/img/thumb-ranking.png"},{"title":"春节值班安排征集意见","url":"https://www.example.com/notice/2027-spring-duty","picurl":"https://www.example.com/img/thumb-duty.png"}]}}
[收到] zhangsan 张三  news  2026 年度销售大会日程公布 / 华东区 12 月业绩排名 / 春节值班安排征集意见
```

三条图文在一条消息里，一次发送、一个 msgid。这一步的图片地址都是示例地址，实际打不开，换成你自己的图片。

![一条图文消息可以带 1 到 8 条图文](images/ch18-02-一次发多条.png)

### 拆解

| 代码 | 作用 |
|---|---|
| `var notices = new[] { (Title: …, Page: …, Pic: …), … }` | 元组数组，像一张三列的小表。真实程序里是从通知表查出来的 |
| `notices.Select(n => new { title = …, url = …, picurl = … })` | LINQ 的 `Select`：每条通知变成一个匿名对象。和 SQL 的 `SELECT Title AS title, … FROM Notice` 一个意思 |
| `.ToArray()` | 变成数组，序列化后就是 JSON 数组 |
| `news = new { articles }` | 匿名对象简写，属性名 `articles` 取自变量名 |
| 没写 description | 多条图文时，后几条一般只显示标题和小图（⚠ 未实机验证），这里省掉 |
| 第一张图叫 `banner-1068x455.png` | 官方建议大图 1068×455、小图 150×150。第一条按大图准备 |

## 18.6 改坏一处试试

### 改坏 1：9 条图文

在第 2 步的代码上，把三条通知重复三遍，变成 9 条：

```csharp
var articles = notices.Concat(notices).Concat(notices).Select(n => new
```

运行结果（模拟接口实测）：

```
共 9 条图文（上限 8 条）
发送失败：{"errcode":45008,"errmsg":"article size out of limit, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=45008"}
```

45008 是全局错误码「图文消息的文章数量不符合系统限制」，说明里写明不能超过 8 条。整条消息被拒，前 8 条也没有发出去。超过 8 条时要分批发（练习 2）。⚠ 真实服务器返回 45008 未实测，错误码取自全局错误码文档。

### 改坏 2：picurl 是内网地址

在第 1 步的代码上，把图片地址换成公司内网服务器：

```csharp
                picurl = "http://192.168.1.20/img/sales-meeting.png",
```

运行结果（模拟接口实测）：

```
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

接口照常成功，四个人都「收到」了。接口不下载、不检查图片，所以这类错误在程序里看不出来，要到手机上才发现：图片位置是空的或者显示默认占位图（⚠ 未实机验证）。办法见 18.4。发布前，把 picurl 复制到手机浏览器里（关掉公司 Wi-Fi）打开一次，是最直接的检查。

### 改坏 3：没有 url

在第 1 步的代码上，删掉 `url = …` 那一行。运行结果（模拟接口实测）：

```
发送失败：{"errcode":40035,"errmsg":"invalid parameter, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40035"}
```

官方文档写的是「小程序或者 url 必须填写一个」。两个都没有，模拟接口返回 40035「不合法的参数」。官方没写具体返回哪个错误码（⚠ 真实服务器未实测）。

### 再试两个：没有 title、写了 safe = 1

删掉 `title = …` 那一行（模拟接口实测）：

```
发送失败：{"errcode":41016,"errmsg":"missing title, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=41016"}
```

41016 在全局错误码里是「缺少 title 参数」，说明里特意写了「发送图文消息，标题是必填参数」。

在 `msgtype = "news",` 下面加一行 `safe = 1,`（模拟接口实测）：

```
发送失败：{"errcode":40074,"errmsg":"news msg not support safe, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40074"}
```

40074 是「news 消息不支持保密消息类型」，全局错误码文档建议改用 mpnews。哪些类型支持保密消息，第 21 章讲。两条都是 ⚠ 真实服务器未实测。

## 18.7 出错了怎么办

| errcode / 现象 | 含义 | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40014 | 不合法的 access_token | token 不对 | 重新调 gettoken | ✅ 真实服务器 |
| 41001 | 缺少 access_token 参数 | 地址里没有 token | 检查地址 | ✅ 真实服务器 |
| 45008 | 图文消息的文章数量不符合系统限制 | 超过 8 条 | 按 8 条分批（练习 2） | 模拟接口；⚠ 真实服务器未实测 |
| 41016 | 缺少 title 参数 | 某条图文没有标题，或标题是空字符串 | 每条都要有 title | 模拟接口；⚠ 真实服务器未实测 |
| 40035 | 不合法的参数 | url 和小程序都没填；`articles` 是空数组 | 每条都写 url | 模拟接口（⚠ 模拟接口自定）；⚠ 真实服务器未实测 |
| 40074 | news 消息不支持保密消息类型 | 写了 `safe = 1` | 去掉 safe，或改用 mpnews（第 23 章） | 模拟接口；⚠ 真实服务器未实测 |
| 返回 0，没有图片 | 图片下载不到 | 内网地址、本地路径、地址拼错、图片不是 JPG/PNG | 18.4 | ⚠ 未实机验证 |
| 返回 0，点了打不开 | url 是内网地址或没有协议头 | 同第 17 章 | 写完整的公网 `https://` 地址 | ⚠ 未实机验证 |

错误码含义取自官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)（内容已转述）。

---

## 🧱 类比

图文消息像公司大堂的**电子海报屏，一次轮播最多 8 张**：

| 电子海报屏 | 图文消息 |
|---|---|
| 一次最多排 8 张海报 | articles 1 到 8 条，9 条整批被退回 |
| 每张海报有标题和一句说明 | title、description |
| 海报下面印着二维码，扫了打开详情页 | url |
| 海报图片放在共享盘上，屏幕按路径去读；共享盘断了，屏幕上就是空白 | picurl：企业微信按地址去下载，下载不到就没有图 |

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 测试时在公司里看得到图，员工在外面看不到 | 图片地址只有公司网络能访问（⚠ 未实机验证） | 图片放在公网能访问的地方，关掉 Wi-Fi 用手机测一次 |
| 程序把 `D:\图片\海报.png` 写进 picurl | picurl 是网址，不是本地路径 | 本地文件先上传（第 19 章） |
| 一周新闻 10 条，一条都没发出去 | 超过 8 条整条被拒（45008） | `Chunk(8)` 分批（练习 2） |
| 想给工资通知加保密，报 40074 | news 不支持保密 | 改用文件或 mpnews（第 21、23 章） |
| 标题在手机上显示不全 | 超过 128 字节被截断，或者客户端只显示前几十个字 | 标题控制在 20 个字以内 |
| 某条没有图片时，把 picurl 写成空字符串 | 空字符串也是一个「地址」，显示效果 ⚠ 未实机验证 | 没有图就不写 picurl 这个字段（练习 1） |

## 🎯 动手练习

### 练习 1：有的有图、有的没图

两条图文：第一条有图，第二条没有图。没有图的那条，JSON 里**不出现** `picurl` 字段（不是写成空字符串）。

**验收标准**：

- 程序先打印 articles 的 JSON，第二条里没有 `picurl`；
- 发送成功，模拟接口日志里张三收到的 news 有两条标题。

提示：匿名对象的字段是固定的，要按条件加字段，用 `JsonObject`（第 6 章）。

### 练习 2：超过 8 条时分批发

造 11 条「本周新闻」（标题「本周新闻 1」到「本周新闻 11」，每条一个 url），按每批最多 8 条分几次发给张三。

**验收标准**：

- 输出「第 1 批 8 条已发送」「第 2 批 3 条已发送」，各有一个 msgid；
- 模拟接口日志里张三收到两条 news；
- 没有出现 45008。

提示：.NET 6 起有 `Enumerable.Chunk(8)`。

卡住了看文末参考答案。

## 📌 一句话总结

图文消息 1–8 条，每条要 title 和 url；picurl 是公网网址，接口不检查。

## 下一章

图片在公网上才能用 picurl。本地的图片、Excel、PDF 怎样发？[第 19 章](ch19-upload-media.md)先把文件上传到企业微信，换回一个 media_id。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：用 `JsonArray` 装图文，每条图文是一个 `JsonObject`，先放 title 和 url，有图片时再加 `a["picurl"] = …`。没有执行这一句，JSON 里就没有这个字段。元组里的 `Pic` 写成 `(string?)` 是为了让 C# 知道这一列可以是 null。`JsonArray` 放进匿名对象里照样能序列化。

```csharp
// Ch18Demo\Program.cs（练习 1：有的图文有图、有的没有，没有图的不写 picurl）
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

// ① 第二条没有图片，Pic 是 null
var notices = new[]
{
    (Title: "2026 年度销售大会日程公布", Page: "2026-sales-meeting", Pic: (string?)"banner-1068x455.png"),
    (Title: "华东区 12 月业绩排名", Page: "2026-12-ranking", Pic: (string?)null),
};

// ② 字段要按条件加，匿名对象做不到，改用 JsonObject：有图才加 picurl
var articles = new JsonArray();
foreach (var n in notices)
{
    var a = new JsonObject
    {
        ["title"] = n.Title,
        ["url"] = "https://www.example.com/notice/" + n.Page,
    };
    if (n.Pic != null) a["picurl"] = "https://www.example.com/img/" + n.Pic;
    articles.Add(a);
}
Console.WriteLine(articles.ToJsonString(json));

// ③ 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "zhangsan",
    msgtype = "news",
    agentid = agentId,
    news = new { articles },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ④ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
```

模拟接口实测输出：

```
[{"title":"2026 年度销售大会日程公布","url":"https://www.example.com/notice/2026-sales-meeting","picurl":"https://www.example.com/img/banner-1068x455.png"},{"title":"华东区 12 月业绩排名","url":"https://www.example.com/notice/2026-12-ranking"}]
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口日志（`SHOWMOCK=1` 实测）：

```
[收到] zhangsan 张三  news  2026 年度销售大会日程公布 / 华东区 12 月业绩排名
```

### 练习 2 参考答案

思路：`articles.Chunk(8)` 返回若干个数组，每个最多 8 个元素，最后一个是剩下的。每个数组发一次。和第 9 章「touser 超过 1000 人分批」是同一个做法。

```csharp
// Ch18Demo\Program.cs（练习 2：超过 8 条时按 8 条一批分几次发）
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

// ① 造 11 条本周新闻
var articles = Enumerable.Range(1, 11).Select(i => new
{
    title = $"本周新闻 {i}",
    url = $"https://www.example.com/news/{i}",
}).ToArray();

// ② 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ③ Chunk(8) 把数组切成每段最多 8 个，每段发一次
int batch = 0;
foreach (var part in articles.Chunk(8))
{
    batch++;
    var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
    {
        touser = "zhangsan",
        msgtype = "news",
        agentid = agentId,
        news = new { articles = part },
    }, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"第 {batch} 批失败：{result.ToJsonString(json)}"); continue; }
    Console.WriteLine($"第 {batch} 批 {part.Length} 条已发送，msgid：{result["msgid"]}");
}
```

模拟接口实测输出：

```
第 1 批 8 条已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
第 2 批 3 条已发送，msgid：MOCK_MSG_000002_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口日志（`SHOWMOCK=1` 实测）：

```
[收到] zhangsan 张三  news  本周新闻 1 / 本周新闻 2 / 本周新闻 3 / 本周新闻 4 / 本周新闻 5 / 本周新闻 6 / 本周新闻 7…
[收到] zhangsan 张三  news  本周新闻 9 / 本周新闻 10 / 本周新闻 11
```

第一行末尾的「…」是模拟接口日志只显示前 60 个字，第 8 条也在里面。张三会收到两条消息。如果更希望一条消息，就只发最重要的 8 条，其余放在一个「更多新闻」页面里，第 8 条链接到那个页面。
