# 第 21 章 发 markdown 消息

## 这一章解决什么问题

第 19 章的文本消息只有一种样子：同样大小、同样颜色的字。一条价格调整通知里，「新价格」和「生效日期」是最要紧的，混在一堆字里不显眼。

markdown 消息可以有标题、加粗、引用、链接，还能把字标成绿色、灰色、橙红色。这一章用它发一条价格调整通知，并讲清楚两件事：企业微信只支持 markdown 的一部分写法，哪些能用；在 C# 里怎样写这种带很多符号和双引号的文字。

## 开始之前

- 前面几章你已经会了：
  - 第 19 章：`appchat/send` 的请求体结构（chatid + msgtype + 同名字段）、原始字符串字面量 `"""`、`ReplaceLineEndings("\n")`、2048 字节的上限；
  - 第 20 章：`<@userid>` 写法，markdown 里同样能用。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：40 分钟。

本章的新概念有两个：**markdown 子集**、**字体颜色**。

---

## 21.1 能用哪些语法

**白话定义**：markdown 是一种用普通符号表示格式的写法，比如 `**重点**` 表示加粗、`## 标题` 表示标题。你在 GitHub 的 README 里见过它。企业微信的 markdown 消息（msgtype 为 `markdown`）收到这段文字后，按这些符号排好版显示给成员。

企业微信只支持 markdown 的**一个子集**（subset，只取了其中一部分）。`appchat/send` 的官方文档只写了「目前仅支持 markdown 语法的子集」，具体是哪些写在「发送应用消息」文档的附录「支持的markdown语法」里（来源：[发送应用消息](https://developer.work.weixin.qq.com/document/path/90236)，内容已转述）：

![应用消息支持的 markdown 语法](images/ch21-01-支持的markdown语法.png)

| 语法 | 写法 | 注意 |
|---|---|---|
| 标题 | `# 标题一` 到 `###### 标题六` | `#` 和文字之间要有空格 |
| 加粗 | `**加粗的文字**` | |
| 链接 | `[显示的文字](https://地址)` | 点击打开网页 |
| 行内代码 | `` `代码` `` | 不能跨行 |
| 引用 | `> 引用的文字` | 每一行开头都要写 `>` |
| 字体颜色 | `<font color="info">绿色</font>`、`comment` 灰色、`warning` 橙红色 | 只有这 3 种内置颜色 |
| @ 群成员 | `<@userid>` | 官方 90248 写明 markdown 的 content 也支持，企业微信 5.0.6 及以上（第 20 章） |

**官方列表里没有**的写法：表格、图片 `![](…)`、有序和无序列表、斜体、删除线、其他颜色名（比如 `red`）。官方文档没有说这些写法会显示成什么样（⚠ 未实机验证）。本书的做法是：**列表外的写法一律不用**，需要列表就自己写「1.」「2.」开头的普通文字。

还有一条官方说明：**微信插件（原企业号）不支持展示 markdown 消息**。员工如果是在个人微信里通过「微信插件」接收企业消息，看不到 markdown 消息的正常排版（⚠ 显示成什么样未实机验证）。

**用在什么场景**：

| 场景 | 为什么用 markdown |
|---|---|
| 价格调整、政策变更通知 | 新数字用颜色标出来，生效日期加粗 |
| 日报、周报摘要 | 标题 + 引用块排出层次，比纯文字好读 |
| 带一个「查看详情」链接的通知 | 链接显示成文字，不是一长串地址 |

**什么时候不该用**：

| 情况 | 更合适的做法 |
|---|---|
| 一两句话的提醒 | 文本消息（第 19 章）就够了 |
| 内容是一张单据，整条消息都要能点 | 文本卡片（第 22 章），整张卡片可以点 |
| 要放表格、图片 | markdown 子集不支持。图片用第 25 章，表格可以试着放在 mpnews 的 HTML 正文里（第 28 章，⚠ 显示效果未实机验证） |
| 有员工用微信插件接收消息 | 官方说微信插件不支持展示 markdown，改用文本消息或文本卡片 |

## 21.2 接口原始格式

还是 `appchat/send`，`msgtype` 和同名字段都换成 `markdown`：

```
POST https://qyapi.weixin.qq.com/cgi-bin/appchat/send?access_token=ACCESS_TOKEN
```

```json
{
  "chatid": "proj2026",
  "msgtype": "markdown",
  "markdown": {
    "content": "## 价格调整通知\n**自 2027 年 1 月 1 日起执行**\n> 新价：<font color=\"warning\">13500 元</font>"
  }
}
```

| 参数 | 必填 | 说明 |
|---|---|---|
| chatid | 是 | 群的编号 |
| msgtype | 是 | 固定写 `markdown` |
| markdown.content | 是 | markdown 内容，最长 2048 字节，必须是 UTF-8 编码 |

和文本消息相比：

| | 文本消息 text | markdown |
|---|---|---|
| 同名字段 | `text` | `markdown` |
| 内容字段 | `content` | `content` |
| 长度上限 | 2048 字节 | 2048 字节，**标记符号也算**，`<font color="warning"></font>` 就占 29 字节 |
| `mentioned_list` | 有 | 官方文档没有这个字段，用 `<@userid>` |
| `safe` 保密消息 | 有 | 官方的 markdown 请求示例和参数表里没有 `safe`（⚠ 未核实是否支持） |

返回只有 errcode 和 errmsg。用 curl 带假 token 调一次，同样得到 40014（✅ 真实服务器，凭证先被检查，和第 19 章 19.3 节相同）。

格式依据官方文档 [应用推送消息](https://developer.work.weixin.qq.com/document/path/90248)。

## 21.3 第 1 步：发一条价格调整通知

### 代码

在 `D:\wecom-chat` 里新建项目 `Ch21Demo`（`dotnet new console -n Ch21Demo`，再 `cd Ch21Demo`），`Program.cs` 整个替换成：

```csharp
// Ch21Demo\Program.cs（第 1 步：发一条价格调整通知）
using System.Net.Http.Json;
using System.Text;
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

// ② markdown 正文。原始字符串字面量（第 19 章）里的双引号不用转义，
//    <font color="warning"> 可以照原样写
string content = """
    ## 价格调整通知
    **自 2027 年 1 月 1 日起执行**
    > 产品：超声探头 L12-5
    > 原价：12800 元
    > 新价：<font color="warning">13500 元</font>
    > 原因：<font color="comment">原材料涨价</font>
    已签合同按原价执行，详见 [价格政策说明](https://work.weixin.qq.com/)
    """;
content = content.ReplaceLineEndings("\n");

// ③ markdown 的长度上限也是 2048 字节
int bytes = Encoding.UTF8.GetByteCount(content);
Console.WriteLine($"{bytes} 个字节");
if (bytes > 2048) { Console.WriteLine("超过 2048 字节，没有发送"); return; }

// ④ msgtype 换成 markdown，同名字段也换成 markdown，里面还是 content
var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "markdown",
    markdown = new { content },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine("markdown 消息已发出");
```

### 运行结果（模拟接口实测）

```
PS D:\wecom-chat\Ch21Demo> dotnet run
303 个字节
markdown 消息已发出
```

模拟接口收到的请求体（`SHOWMOCK=1` 实测）。中文、`<`、`>` 都是原样的（json 设置，第 5 章 5.4 节）；双引号在 JSON 字符串里必须写成 `\"`，这是 JSON 本身的规则：

```json
{"chatid":"proj2026","msgtype":"markdown","markdown":{"content":"## 价格调整通知\n**自 2027 年 1 月 1 日起执行**\n> 产品：超声探头 L12-5\n> 原价：12800 元\n> 新价：<font color=\"warning\">13500 元</font>\n> 原因：<font color=\"comment\">原材料涨价</font>\n已签合同按原价执行，详见 [价格政策说明](https://work.weixin.qq.com/)"}}
```

在群里大致是这个样子：

![markdown 源码和群里的显示效果](images/ch21-02-价格通知的源码和效果.png)

⚠ 真实企业的成功输出和手机上的显示效果未实机验证。官方的请求示例也是用 `\n` 分隔每一行，引用块每行开头写 `>`，本章照这个写法。

## 21.4 拆解：在 C# 里拼 markdown

### 为什么用原始字符串字面量

markdown 里双引号很多（每个 `<font color="…">` 有两个）。下图是同一个 font 标签在 C# 普通字符串、C# 原始字符串和最后发出去的 JSON 里的样子；图下的表再加上你在 WebForm 里常用的逐字字符串 `@"..."` 一起对比：

![同一个 font 标签，在三个地方的样子](images/ch21-03-双引号的三种样子.png)

| 写法 | 双引号怎么写 | 换行怎么写 |
|---|---|---|
| 普通字符串 `"..."` | `\"` | `\n` |
| 逐字字符串 `@"..."` | `""`（两个双引号） | 直接回车 |
| 原始字符串 `"""..."""` | 直接写 `"` | 直接回车 |

原始字符串字面量的规则第 19 章 19.5 节讲过：开头 `"""` 后面直接换行，结尾 `"""` 单独一行，它前面的空格数就是每行要去掉的缩进。markdown 对行首空格是敏感的：`>` 和 `#` 前面多了空格，可能就不被当成引用和标题（⚠ 企业微信对行首空格的处理未实机验证）。原始字符串正好会把缩进去干净。

### 要拼变量时：`$"""`

原始字符串前面加 `$`，就能像普通插值字符串一样用 `{变量}`：

```csharp
string content = $"""
    ## 价格调整通知
    调价单 {noticeNo} 已审批通过，自 2027 年 1 月 1 日起执行。
    [查看详情]({url})
    """;
```

练习 2 的答案就是这样写的。如果文字里本身有 `{` `}`，写成 `$$"""`（两个 $），插值就要用两层大括号把变量包起来。本章的 markdown 里没有大括号，用 `$"""` 就够了。

### 代码逐段

| 代码 | 作用 |
|---|---|
| `## 价格调整通知` | 二级标题。`#` 越多字越小，一级标题在手机上太大，通知一般用二级、三级 |
| `**自 2027 年 1 月 1 日起执行**` | 加粗 |
| `> 产品：…` | 引用块，每行都要以 `>` 开头。官方示例用它把「事项详情」框成一块 |
| `<font color="warning">13500 元</font>` | 橙红色。颜色只能是 `info`、`comment`、`warning` 三个词之一 |
| `[价格政策说明](https://work.weixin.qq.com/)` | 链接。示例用的是官方文档里的地址，换成你自己的页面 |
| `ReplaceLineEndings("\n")` | 和第 19 章一样，把 Windows 的 `\r\n` 换成 `\n` |
| `GetByteCount(content)` | 303 字节。其中汉字和中文标点 54 个，占 162 字节；其余 141 字节是数字、空格、换行和标记符号 |
| `msgtype = "markdown"` + `markdown = new { content }` | 两处都要改。只改一处的后果见 21.5 改坏 3 |

### 三种颜色怎样选

| color | 颜色 | 建议的用法 |
|---|---|---|
| `info` | 绿色 | 正面的、完成的：降价、审批通过、已到货 |
| `warning` | 橙红色 | 要注意的：涨价、超期、库存不足 |
| `comment` | 灰色 | 次要的：原因说明、备注、时间 |

这是本书的建议，不是官方规定。练习 1 用它给涨价和降价上色。

## 21.5 改坏一处试试

### 改坏 1：用了表格语法

把引用块里的三行改成一张 markdown 表格：

```csharp
    | 产品 | 原价 | 新价 |
    | --- | --- | --- |
    | 超声探头 L12-5 | 12800 元 | 13500 元 |
```

运行结果（模拟接口实测）：

```
298 个字节
markdown 消息已发出
```

接口照样返回成功。服务器不检查 markdown 写得对不对，**它只管把文字送到，排版由手机客户端来做**。表格不在官方支持的列表里，手机上会不会显示成一行行带 `|` 的原文，⚠ 未实机验证。所以写 markdown 消息时，接口返回 0 只说明发出去了，样子对不对要在手机上看一次。

### 改坏 2：超过 2048 字节

在 content 前面加 700 个「好」：

```csharp
content = new string('好', 700) + content.ReplaceLineEndings("\n");
```

运行结果（模拟接口实测）：

```
2403 个字节
超过 2048 字节，没有发送
```

程序在本地拦住了。再把 `if (bytes > 2048)` 那一行删掉，让它发出去（模拟接口实测）：

```
2403 个字节
{"errcode":45002,"errmsg":"content size out of limit, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=45002"}
```

和文本消息一样是 45002。⚠ 真实服务器返回 45002 未实测，错误码取自全局错误码文档。markdown 的标记符号也算字节，颜色用得多时，682 个汉字的估算就不准了，一定要用 `GetByteCount` 算。

### 改坏 3：msgtype 改了，同名字段没改

把 `markdown = new { content }` 改回第 19 章的 `text = new { content }`，`msgtype` 还是 `"markdown"`：

```csharp
    msgtype = "markdown",
    text = new { content },
```

运行结果（模拟接口实测）：

```
303 个字节
{"errcode":40035,"errmsg":"invalid parameter, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40035"}
```

模拟接口按 msgtype 去找 `markdown` 字段，没找到，就报参数错误。从第 19 章的代码复制过来改时，最容易漏改这一处。模拟接口返回 40035（不合法的参数）；⚠ 真实服务器返回哪个错误码未实测。

## 21.6 出错了怎么办

| 现象 | 原因 | 处理办法 | 实测 |
|---|---|---|---|
| errcode 40014 / 41001 | access_token 不对或缺失 | 同第 19 章 | ✅ 真实服务器 |
| errcode 45002 | content 超过 2048 字节（标记符号也算） | 发前 `GetByteCount` 检查；内容太长改成第 28 章的 mpnews | 模拟接口；⚠ 真实服务器未实测 |
| errcode 44004 | content 为空 | 发前检查 | 模拟接口；⚠ 真实服务器未实测 |
| errcode 40035 等参数错误 | msgtype 是 markdown，同名字段却写成了 text | 两处一起改 | 模拟接口（40035）；⚠ 真实服务器的错误码未实测 |
| 返回 0，手机上显示出 `**`、`|` 等符号 | 用了子集以外的写法；`#` 后面没空格；`>`、`#` 前面有空格 | 对照 21.1 节的表 | ⚠ 未实机验证 |
| 颜色没变 | color 写了 `red` 等不支持的值，或引号、`</font>` 写错 | 只用 info、comment、warning | ⚠ 未实机验证 |
| 有人看不到排版 | 他用微信插件接收消息，官方说不支持 markdown | 对这些群改发文本消息 | ⚠ 未实机验证 |

---

## 🧱 类比

markdown 消息很像你在 WebForm 里往 `Literal` 控件里塞的一段 HTML：

| WebForm | markdown 消息 |
|---|---|
| 服务器端拼一段带 `<b>`、`<font>` 的 HTML 字符串 | 程序拼一段带 `**`、`<font color>` 的 markdown 字符串 |
| 服务器不管 HTML 写得对不对，浏览器负责显示 | 企业微信服务器不检查 markdown，手机客户端负责排版 |
| 老浏览器不支持某些标签，显示就乱了 | 只支持子集，子集以外的写法显示效果不确定；微信插件干脆不支持 |
| 改完要在浏览器里看一眼 | 改完要在手机上看一眼 |

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 标题没变大，显示出 `##` | `##` 后面没有空格 | `## 标题`，中间一个空格 |
| 只有第一行是引用 | 引用块每一行都要以 `>` 开头 | 每行写 `>`，像官方示例那样 |
| 字数不多却报 45002 | 标记符号也算字节，汉字 3 字节 | 用 `GetByteCount` 算 |
| 双引号写得眼花 | 用普通字符串，每个 `"` 都要写成 `\"` | 用原始字符串 `"""` |
| 复制第 19 章代码后报参数错误 | 只改了 msgtype，没改同名字段 | `msgtype` 和字段名一起改成 markdown |
| 返回 0，排版却不对 | 服务器不检查 markdown 语法 | 每种新格式在手机上看一次 |

## 🎯 动手练习

### 练习 1：用颜色标出涨价和降价

三个产品：超声探头 L12-5 从 12800 涨到 13500，超声探头 C5-2 从 11600 降到 10900，耦合剂 250ml 35 元不变。发一条 markdown，每个产品一行引用，新价格按涨、降、不变分别用 warning、info、comment。

**验收标准**：

- 颜色是程序按新旧价格比较得出的，不是手写在每一行里；
- 程序输出发出去的 markdown 原文，三行颜色分别是 warning、info、comment；
- 发送成功，并输出字节数。

### 练习 2：带一个「查看详情」链接

发一条通知「调价单 TJ20270101 已审批通过」，下面带一个「查看详情」链接，地址是 `https://erp.example.com/price/notice.aspx?no=TJ20270101`，其中单据号来自变量。

**验收标准**：程序输出的 markdown 里有 `[查看详情](https://erp.example.com/price/notice.aspx?no=TJ20270101)`，单据号只在变量里写了一次。

卡住了看文末参考答案。

## 📌 一句话总结

markdown 只支持标题、加粗、链接、代码、引用和三种颜色，符号也算字节。

## 下一章

markdown 消息里只有链接文字能点。想让整条消息就是一张可以点开的卡片，比如一张审批结果卡片，用[第 22 章](ch22-send-textcard.md)的文本卡片。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：用一个元组数组存产品和价格，循环里比较新旧价格得出颜色名，再用 `$"""…"""` 把颜色名插进 `<font color="…">`。这里每次只拼一行，用的是**单行**原始字符串：开头和结尾的 `"""` 写在同一行，中间的 `"` 照样不用转义。

```csharp
// Ch21Demo\Program.cs（练习 1：用颜色标出涨价和降价）
using System.Net.Http.Json;
using System.Text;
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

// ② 三个产品的原价和新价（真实程序里从数据库读）
var prices = new[]
{
    (Name: "超声探头 L12-5", Old: 12800, New: 13500),
    (Name: "超声探头 C5-2", Old: 11600, New: 10900),
    (Name: "耦合剂 250ml", Old: 35, New: 35),
};

// ③ 涨价用 warning（橙红色），降价用 info（绿色），不变用 comment（灰色）
var sb = new StringBuilder();
sb.Append("## 价格调整通知\n");
foreach (var p in prices)
{
    string color = p.New > p.Old ? "warning" : p.New < p.Old ? "info" : "comment";
    string change = p.New > p.Old ? "涨价" : p.New < p.Old ? "降价" : "不变";
    // 原始字符串加 $ 就能插值：{ } 里是 C# 表达式，" 照原样写
    sb.Append($"""> {p.Name}：{p.Old} → <font color="{color}">{p.New} 元（{change}）</font>""");
    sb.Append('\n');
}
string content = sb.ToString();
Console.Write(content);

int bytes = Encoding.UTF8.GetByteCount(content);
if (bytes > 2048) { Console.WriteLine("超过 2048 字节，没有发送"); return; }

var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "markdown",
    markdown = new { content },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine($"markdown 消息已发出，{bytes} 个字节");
```

模拟接口实测输出：

```
## 价格调整通知
> 超声探头 L12-5：12800 → <font color="warning">13500 元（涨价）</font>
> 超声探头 C5-2：11600 → <font color="info">10900 元（降价）</font>
> 耦合剂 250ml：35 → <font color="comment">35 元（不变）</font>
markdown 消息已发出，261 个字节
```

`StringBuilder` 一行一行拼时，每行后面自己加 `'\n'`，这样不会出现 `\r\n` 的问题，也就不用 `ReplaceLineEndings`。颜色在手机上的样子 ⚠ 未实机验证。

### 练习 2 参考答案

思路：先用普通插值拼出地址，再在 `$"""` 里用 `[查看详情]({url})` 放进 markdown。单据号只出现在 `noticeNo` 变量里。

```csharp
// Ch21Demo\Program.cs（练习 2：带一个「查看详情」链接）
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

// ② 链接地址里带上调价单号。地址写完整，带 https://
string noticeNo = "TJ20270101";
string url = $"https://erp.example.com/price/notice.aspx?no={noticeNo}";

// ③ [文字](地址) 就是链接：方括号里是显示的文字，圆括号里是地址
string content = $"""
    ## 价格调整通知
    调价单 {noticeNo} 已审批通过，自 2027 年 1 月 1 日起执行。
    [查看详情]({url})
    """;
content = content.ReplaceLineEndings("\n");
Console.WriteLine(content);

var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = "proj2026",
    msgtype = "markdown",
    markdown = new { content },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine("markdown 消息已发出");
```

模拟接口实测输出：

```
## 价格调整通知
调价单 TJ20270101 已审批通过，自 2027 年 1 月 1 日起执行。
[查看详情](https://erp.example.com/price/notice.aspx?no=TJ20270101)
markdown 消息已发出
```

`erp.example.com` 是示例地址，换成你们系统的页面。地址里如果有中文或空格，要先用 `Uri.EscapeDataString` 编码（第 22 章练习 1 会用到）。手机上点链接后用哪个浏览器打开、要不要登录，⚠ 未实机验证。
