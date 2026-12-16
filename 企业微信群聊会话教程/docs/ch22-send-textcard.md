# 第 22 章 发文本卡片

## 这一章解决什么问题

业务系统里很多通知都对应一张单据：报价单审批通过了、订单发货了、合同快到期了。看到通知的人下一步往往是「打开这张单据看看」。用文本或 markdown 消息时，只能在文字里放一个链接，点链接文字才能打开。

文本卡片（textcard）把通知做成一张卡片：上面是标题和几行描述，下面是一个按钮，**点卡片任何地方都打开你指定的网页**。这一章发一张「报价单审批通过」的卡片，讲清楚四个字段各显示在哪里、描述里怎样分颜色。

## 开始之前

- 前面几章你已经会了：
  - 第 19 章：`appchat/send` 的请求体结构（chatid + msgtype + 同名字段）、原始字符串字面量 `"""`；
  - 第 21 章：原始字符串里双引号不用转义，`$"""` 可以插值。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 卡片点开的网页要你们自己的系统提供，本章用示例地址 `https://erp.example.com/…`，点开会打不开，不影响发送。
- 本章预计用时：40 分钟。

本章的新概念有三个：**`textcard`**、**跳转链接**、**按钮文字**。

---

## 22.1 卡片长什么样

**白话定义**：文本卡片是一条带标题、描述和按钮的消息。成员点卡片，企业微信打开 `url` 字段里的网页（跳转链接）。卡片底部按钮上的字由 `btntxt` 字段决定（按钮文字），不填时显示「详情」。

![textcard 的四个字段，对应卡片的哪里](images/ch22-01-卡片字段对应.png)

| 卡片上的位置 | 字段 | 说明 |
|---|---|---|
| 最上面的粗体字 | `title` | 标题，一眼看出是什么事 |
| 中间几行 | `description` | 描述，可以用 `<div class="…">` 分三种颜色，用 `<br>` 换行 |
| 底部按钮 | `btntxt` | 按钮文字，最多 4 个字 |
| 卡片上看不到 | `url` | 点卡片后打开的网页地址 |

和第 19、21 章的消息对比，怎样选：

![文本、markdown、文本卡片怎样选](images/ch22-03-三种消息怎样选.png)

**用在什么场景**：

| 场景 | 卡片的 url 指向 |
|---|---|
| 审批结果通知 | 审批单详情页 |
| 订单发货通知 | 物流跟踪页 |
| 合同到期提醒 | 合同详情页 |

**什么时候不该用**：

| 情况 | 更合适的做法 |
|---|---|
| 没有可以打开的网页 | `url` 是必填的。没有详情页就用文本或 markdown 消息 |
| 一次要通知好几件事（比如 3 条新闻） | 一张卡片只能放一件事。多条用第 23 章的图文消息，一次 1–8 条 |
| 要 @ 某个人 | 文本卡片没有 `mentioned_list`。先发卡片，再发一条文本消息 @ 他（第 20 章） |
| 内容要放图片 | 卡片没有图片。用第 23 章的图文消息 |

## 22.2 接口原始格式

```
POST https://qyapi.weixin.qq.com/cgi-bin/appchat/send?access_token=ACCESS_TOKEN
```

```json
{
  "chatid": "proj2026",
  "msgtype": "textcard",
  "textcard": {
    "title": "报价单审批通过",
    "description": "<div class=\"gray\">2026年12月16日</div><div class=\"normal\">报价单 BJ2026120 已由王五审批通过，金额 128000 元。</div><div class=\"highlight\">请在 3 天内把报价单发给客户。</div>",
    "url": "https://erp.example.com/quote/view.aspx?no=BJ2026120",
    "btntxt": "查看"
  },
  "safe": 0
}
```

| 参数 | 必填 | 说明 |
|---|---|---|
| chatid | 是 | 群的编号 |
| msgtype | 是 | 固定写 `textcard` |
| textcard.title | 是 | 标题，不超过 128 个字节，超过自动截断 |
| textcard.description | 是 | 描述，不超过 512 个字节，超过自动截断 |
| textcard.url | 是 | 点击后跳转的链接 |
| textcard.btntxt | 否 | 按钮文字，默认「详情」，不超过 4 个文字，超过自动截断 |
| safe | 否 | 是否保密消息，0 否、1 是，默认 0 |

返回只有 errcode 和 errmsg。用 curl 带假 token 调一次，同样得到 40014（✅ 真实服务器，凭证先被检查，和第 19 章 19.3 节相同）。

注意几个限制的单位不一样：

| 字段 | 上限 | 单位 | 超了会怎样 |
|---|---|---|---|
| title | 128 | 字节，约 42 个汉字 | 自动截断，不报错 |
| description | 512 | 字节，`<div class="…">` 这些标签也算 | 自动截断，不报错 |
| btntxt | 4 | **文字**，不是字节 | 自动截断，不报错 |

「自动截断」意味着接口不会告诉你超了，卡片上的字就少了一截。description 被截断时可能正好切在一个 `<div>` 标签中间，显示成什么样 ⚠ 未实机验证。所以发之前最好自己检查长度（练习 2 的验收标准里有）。

格式依据官方文档 [应用推送消息](https://developer.work.weixin.qq.com/document/path/90248)，内容已转述。90248 没有写 url 的长度上限和是否必须以 `https://` 开头。「发送应用消息」90236 里发给个人的文本卡片写了 url 最长 2048 字节、要带协议头（http/https），群里的文本卡片是否相同 ⚠ 未核实。稳妥的做法是照 90236 来：地址写完整，带 `https://`。

## 22.3 第 1 步：审批结果卡片

### 代码

在 `D:\wecom-chat` 里新建项目 `Ch22Demo`（`dotnet new console -n Ch22Demo`，再 `cd Ch22Demo`），`Program.cs` 整个替换成：

```csharp
// Ch22Demo\Program.cs（第 1 步：发一张审批结果卡片）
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

// ② 描述用 div 分段，class 选颜色：gray 灰色、normal 默认黑色、highlight 高亮。
//    源代码里一个 div 写一行，看得清楚；发之前把换行去掉，换行交给 div 自己
string description = """
    <div class="gray">2026年12月16日</div>
    <div class="normal">报价单 BJ2026120 已由王五审批通过，金额 128000 元。</div>
    <div class="highlight">请在 3 天内把报价单发给客户。</div>
    """;
description = description.ReplaceLineEndings("");

// ③ textcard 有四个字段：标题、描述、点击后打开的链接、按钮文字
var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "textcard",
    textcard = new
    {
        title = "报价单审批通过",
        description,
        url = "https://erp.example.com/quote/view.aspx?no=BJ2026120",
        btntxt = "查看",
    },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine("文本卡片已发出");
```

### 运行结果（模拟接口实测）

```
PS D:\wecom-chat\Ch22Demo> dotnet run
文本卡片已发出
```

模拟接口收到的请求体（`SHOWMOCK=1` 实测，中文和 `<div>` 原样发出，第 5 章 5.4 节）：

```json
{"chatid":"proj2026","msgtype":"textcard","textcard":{"title":"报价单审批通过","description":"<div class=\"gray\">2026年12月16日</div><div class=\"normal\">报价单 BJ2026120 已由王五审批通过，金额 128000 元。</div><div class=\"highlight\">请在 3 天内把报价单发给客户。</div>","url":"https://erp.example.com/quote/view.aspx?no=BJ2026120","btntxt":"查看"}}
```

⚠ 真实企业的成功输出、卡片在手机上的样子、点击后的跳转都未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `msgtype = "textcard"` + `textcard = new { … }` | 和前两章一样，两处名字一致 |
| `description` 用原始字符串 | 每个 div 里有两个双引号，原始字符串照原样写（第 21 章 21.4 节） |
| `description.ReplaceLineEndings("")` | 把源代码里的换行**全部去掉**（参数是空字符串）。div 本身就会另起一行，源代码里的换行只是为了好读 |
| 匿名对象里只写 `description,` | 属性名取变量名，等于 `description = description` |
| `url = "https://…?no=BJ2026120"` | 地址里带上单据号，点开直接是这张报价单。练习 1 讲地址里有中文时怎么办 |
| `btntxt = "查看"` | 2 个字。不写这一行，按钮显示「详情」 |

为什么要去掉换行：官方文档说描述「支持使用 br 标签或者空格来进行换行处理」，没有说 `\n` 会怎样。把源代码里的 `\n` 也发出去，模拟接口照样返回成功（模拟接口实测，见 22.5 改坏 3），手机上会不会多出空行 ⚠ 未实机验证。去掉以后只剩 div 和 br，行为就是文档写明的。

## 22.4 拆解：描述里的三种颜色

官方文档内置了三种文字颜色，写在 div 的 class 属性里（内容已转述）：

![description 里的颜色、换行和按钮文字](images/ch22-02-描述里的颜色和换行.png)

| class | 官方说明 | 建议的用法 |
|---|---|---|
| `gray` | 灰色 | 时间、单据号、备注 |
| `normal` | 默认黑色 | 正文 |
| `highlight` | 高亮 | 需要对方去做的事 |

和第 21 章 markdown 的颜色对比，名字完全不同，不能混用：

| | 文本卡片 description | markdown content |
|---|---|---|
| 写法 | `<div class="gray">…</div>` | `<font color="comment">…</font>` |
| 颜色名 | gray、normal、highlight | info、comment、warning |
| 换行 | div 自动分行；`<br>` | `\n` |

用你熟悉的 WebForm 对照：这像站点 CSS 里预先写好的三个 class，样式名是事先定义好的，你只能选，不能自己发明 `red`。写了不认识的 class 会显示成什么颜色，⚠ 未实机验证。

## 22.5 改坏一处试试

### 改坏 1：缺 url

把 `textcard` 里 `url = "https://…",` 那一行整行删掉，再运行。

运行结果（模拟接口实测）：

```
{"errcode":40035,"errmsg":"invalid parameter, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40035"}
```

url 是必填字段。模拟接口返回 40035（不合法的参数）；真实服务器缺 url 时返回哪个错误码，⚠ 未实测。把 `title` 改成空字符串也是同样的结果（模拟接口实测）。

C# 这边编译不会报错：匿名对象少一个属性，只是 JSON 里少一个字段。所以从数据库读 url 时，读到 NULL 或空字符串要先拦下来，不要发一张点不开的卡片。

### 改坏 2：按钮文字超过 4 个字

```csharp
        btntxt = "查看审批详情",
```

运行结果（模拟接口实测）：

```
文本卡片已发出
```

接口返回成功。官方文档写明超过 4 个字会自动截断，按这个说明，按钮上会显示「查看审批」（⚠ 未实机验证）。截断是悄悄发生的，没有任何报错，所以按钮文字自己控制在 4 个字以内，比如「查看」「去处理」「看详情」。

### 改坏 3：描述里保留换行

把 `description = description.ReplaceLineEndings("");` 这一行删掉，再运行（模拟接口实测）：

```
文本卡片已发出
```

模拟接口收到的 description 变成 `<div class="gray">2026年12月16日</div>\n<div class="normal">…`，div 之间多了 `\n`。接口不报错；手机上会不会因此多出空行，⚠ 未实机验证。在 Windows 上，这里多出来的是 `\r\n`。

## 22.6 出错了怎么办

| 现象 | 原因 | 处理办法 | 实测 |
|---|---|---|---|
| errcode 40014 / 41001 | access_token 不对或缺失 | 同第 19 章 | ✅ 真实服务器 |
| 参数错误（模拟接口返回 40035） | title、description、url 有一个没传或是空的 | 三个必填字段都要有值 | 模拟接口；⚠ 真实服务器的错误码未实测 |
| 按钮文字少了几个字 | btntxt 超过 4 个字，被截断 | 控制在 4 个字以内 | ⚠ 未实机验证 |
| 标题或描述后半截没了 | 超过 128 / 512 字节，被截断 | 发前用 `Encoding.UTF8.GetByteCount` 检查（第 19 章） | ⚠ 未实机验证 |
| 点卡片打不开，或打开要登录 | url 指向内网地址、要登录的页面 | 页面要能在手机上访问；登录问题用企业微信网页授权解决（不在本书范围） | ⚠ 未实机验证 |
| 地址里的中文参数乱了 | 没有编码 | `Uri.EscapeDataString`（练习 1） | 模拟接口（请求体里是编码后的地址） |

---

## 🧱 类比

文本卡片很像 WebForm 里一个 GridView 行上的 `HyperLinkField`，只不过整行都能点：

| WebForm | 文本卡片 |
|---|---|
| 一行显示单据的标题和摘要 | `title` + `description` |
| `DataNavigateUrlFormatString="view.aspx?no={0}"` | `url` 里拼上单据号 |
| 链接列显示的文字「查看」 | `btntxt` |
| 行样式用 CSS class 区分 | description 的 div 用 gray、normal、highlight |

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 按钮上的字不完整 | btntxt 超过 4 个字被截断，接口不报错 | 4 个字以内 |
| 描述后半截或颜色乱了 | description 超过 512 字节被截断，div 标签也算字节 | 发前检查字节数，描述只写最要紧的 |
| 把 markdown 的 `<font color="warning">` 用在卡片里 | 卡片的颜色写法是 `<div class="…">` | 按 22.4 节的对照表 |
| 想在卡片里 @ 人 | 文本卡片没有 `mentioned_list` 字段 | 另发一条文本消息 @ 他 |
| 卡片点开 404 | url 拼错，或者用了示例地址 | 发之前在浏览器里打开一次这个地址 |

## 🎯 动手练习

### 练习 1：卡片链接带上单据编号参数

单据号 `BJ2026120`、客户名「华东医院」都要放进链接的查询字符串，地址形如 `https://erp.example.com/quote/view.aspx?no=…&customer=…`。标题写「报价单 BJ2026120 审批通过」，描述写客户名。

**验收标准**：

- 程序输出最终的地址，客户名部分是 `%E5%8D%8E…` 这样编码过的；
- 单据号和客户名各只在变量里写一次；
- 卡片发送成功。

### 练习 2：描述分三行显示

描述里放三行：申请人李四、金额 128000 元、审批人王五，三行颜色相同。

**验收标准**：

- 只用一个 div，三行之间用 `<br>` 分隔；
- 程序输出描述的原文；
- 描述不超过 512 字节（自己算一下，答案里有数字）。

卡住了看文末参考答案。

## 📌 一句话总结

文本卡片 = 标题 + 描述 + 必填的 url + 最多 4 字的按钮，超长悄悄截断。

## 下一章

一张卡片只能放一件事，也没有图片。一次通知几件事、每件配一张图，用[第 23 章](ch23-send-news.md)的图文消息。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：地址的查询字符串里，中文、空格、`&`、`=` 这些字符要编码，否则对方网页取参数时会乱。`Uri.EscapeDataString` 把每个字符按 UTF-8 编码成 `%XX`，和 ASP.NET 里 `HttpUtility.UrlEncode` 的作用相同（区别是空格编码成 `%20`，不是 `+`）。单据号虽然只有字母和数字，也一起编码，以后单据号规则变了也不会出问题。

```csharp
// Ch22Demo\Program.cs（练习 1：卡片链接带上单据编号参数）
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

// ② 单据编号和客户名放进地址的查询字符串。
//    中文、空格、& 这些字符不能直接放进地址，用 Uri.EscapeDataString 编码
string quoteNo = "BJ2026120";
string customer = "华东医院";
string url = $"https://erp.example.com/quote/view.aspx?no={Uri.EscapeDataString(quoteNo)}&customer={Uri.EscapeDataString(customer)}";
Console.WriteLine(url);

var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "textcard",
    textcard = new
    {
        title = $"报价单 {quoteNo} 审批通过",
        description = $"""<div class="normal">客户：{customer}</div>""",
        url,
        btntxt = "查看",
    },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine("文本卡片已发出");
```

模拟接口实测输出：

```
https://erp.example.com/quote/view.aspx?no=BJ2026120&customer=%E5%8D%8E%E4%B8%9C%E5%8C%BB%E9%99%A2
文本卡片已发出
```

模拟接口收到的 url 是 `https://erp.example.com/quote/view.aspx?no=BJ2026120&customer=%E5%8D%8E…`（`SHOWMOCK=1` 实测）：`&` 原样发出。默认设置会把它写成 `\u0026`，程序传了 json 设置，所以不会（第 5 章 5.4 节）。⚠ 点开后网页拿到的参数未实机验证。

### 练习 2 参考答案

思路：官方文档说描述支持 `br` 标签换行。三行放进同一个 `<div class="normal">`，中间用 `<br>` 隔开。整段是一行，用单行原始字符串，双引号照原样写。

```csharp
// Ch22Demo\Program.cs（练习 2：描述分三行显示）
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

// ② 官方文档说描述里可以用 br 标签换行。三行放在同一个 div 里，颜色相同
string description = """<div class="normal">申请人：李四<br>金额：128000 元<br>审批人：王五</div>""";

var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "textcard",
    textcard = new
    {
        title = "报价单审批通过",
        description,
        url = "https://erp.example.com/quote/view.aspx?no=BJ2026120",
        btntxt = "查看",
    },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine($"文本卡片已发出，描述：{description}");
```

模拟接口实测输出：

```
文本卡片已发出，描述：<div class="normal">申请人：李四<br>金额：128000 元<br>审批人：王五</div>
```

字节数：标签 `<div class="normal">`、两个 `<br>`、`</div>` 共 20 + 8 + 6 = 34 字节；文字里汉字和中文冒号共 16 个，各 3 字节（48 字节）；数字和空格 7 个，各 1 字节；合计 89 字节，远低于 512。可以在程序里加一行 `Encoding.UTF8.GetByteCount(description)` 自己核对。⚠ 三行在手机上的显示效果未实机验证。
