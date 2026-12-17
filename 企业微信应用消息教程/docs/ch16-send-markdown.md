# 第 16 章 markdown 消息

> 返回 [目录](../README.md)

## 这一章解决什么问题

第 15 章的文本消息只能是一种字号、一种颜色。审批结果这类通知，最想让人一眼看到的是「已通过」还是「被驳回」、金额是多少。用文本，只能靠「【】」和换行来区分。

markdown 消息（msgtype `markdown`）让你在内容里写标题、加粗、引用和三种颜色，手机上显示成有格式的文字。代价是：它只支持 markdown 的一小部分语法，而且**在微工作台（微信插件）里不能显示**。这一章讲清楚能写什么、不能写什么、什么时候不该用它。

## 开始之前

- 前面几章你已经会了：
  - 第 5–8 章：取 access_token，`message/send` 的请求体结构，判断结果；
  - 第 15 章：内容里换行用 `\n`、原始字符串字面量、`ReplaceLineEndings("\n")`、用 `Encoding.UTF8.GetByteCount` 算字节数。本章都会用到。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK，「通知助手」的企业 ID、Secret、AgentId（第 2 章）。
- 本章预计用时：45 分钟。

本章的新概念有三个：**markdown**（一种用 `#`、`**` 这类记号表示格式的写法）、**语法子集**（企业微信只认其中一部分）、**微工作台**（在个人微信里使用企业微信应用的方式，原来叫企业号）。

---

## 16.1 markdown 消息是什么，支持哪些语法

**白话定义**：markdown 是一种「用普通字符写格式」的约定。`**单号**` 表示加粗，`## 标题` 表示二级标题。你在 GitHub 上看到的 README、本书的正文，都是 markdown 写的。企业微信收到 markdown 消息后，在客户端上把这些记号换成对应的格式显示。

企业微信只支持其中一部分。官方文档附录「支持的 markdown 语法」列出的就是下面这些（内容已转述）：

![应用消息的 markdown 只支持一个子集](images/ch16-01-支持的markdown语法.png)

| 语法 | 写法 | 注意 |
|---|---|---|
| 标题 | `#` 到 `######`，一到六级 | `#` 和文字之间**要有空格** |
| 加粗 | `**文字**` | |
| 链接 | `[显示的文字](https://…)` | 地址带协议头 |
| 行内代码 | `` `文字` `` | 不支持跨行 |
| 引用 | `> 文字` | 每行开头一个 `>` |
| 字体颜色 | `<font color="info">文字</font>` | 只有 3 种：`info` 绿色、`comment` 灰色、`warning` 橙红色 |

和你熟悉的 HTML 对照：`**文字**` 相当于 `<b>文字</b>`，`## 标题` 相当于 `<h2>`，`[文字](地址)` 相当于 `<a href="地址">文字</a>`。颜色这一项本身就是一个 HTML 标签，但只认这三个 class 一样的名字，写 `red`、`#FF0000` 都不在列表里。

**用在什么场景**：

| 场景 | 为什么用 markdown |
|---|---|
| 审批结果 | 「已通过」绿色、「被驳回」橙红色，一眼看清 |
| 告警、到期提醒 | 用 `warning` 颜色和加粗突出日期、金额 |
| 几项字段的汇总（申请人、金额、状态） | 用引用 `>` 把它们框成一块，比纯文本整齐 |

## 16.2 什么时候不该用

| 情况 | 原因 | 更合适的做法 |
|---|---|---|
| 接收人里有人用微工作台（在个人微信里收企业消息） | 官方文档写明：微工作台（原企业号）不支持展示 markdown 消息 | 第 15 章文本消息 |
| 要放图片、表格 | 不在支持的子集里（16.5） | 图片用第 18 章图文或第 20 章发图片；表格改写成几行「项目：值」 |
| 需要一个明显的按钮，点了打开详情页 | markdown 只能放文字链接 | 第 17 章文本卡片（带按钮），或第 24 章模板卡片 |
| 通知要用 id 转译（账号显示成姓名）、要设成保密消息 | 官方 markdown 的参数表里没有 `enable_id_trans`、`safe`，附录的 id 转译支持列表里也没有 markdown | 文本、文本卡片（第 27 章）；保密消息用文件或 mpnews（第 21、23 章） |

第一条是选型时最常漏掉的。你的公司如果允许员工不装企业微信、只在微信里关注企业，这些人收不到能看的 markdown 内容。微信端具体显示成什么（空白、提示升级、还是原文），⚠ 未实机验证。

![同一条 markdown，在哪里能正常显示](images/ch16-03-在哪里不能显示.png)

## 16.3 接口原始格式

### 请求

```
POST https://qyapi.weixin.qq.com/cgi-bin/message/send?access_token=ACCESS_TOKEN
```

```json
{
  "touser": "zhangsan",
  "msgtype": "markdown",
  "agentid": 1000002,
  "markdown": {
    "content": "## 报销审批结果\n**单号**：BX20261216-008\n> 状态：<font color=\"info\">已通过</font>"
  },
  "enable_duplicate_check": 0,
  "duplicate_check_interval": 1800
}
```

| 参数 | 必填 | 说明 |
|---|---|---|
| touser、toparty、totag | 至少一个 | 和文本消息一样（第 8–12 章） |
| msgtype | 是 | 固定写 `markdown` |
| agentid | 是 | 应用的 AgentId |
| markdown.content | 是 | markdown 内容，**最长 2048 个字节，必须是 UTF-8 编码** |
| enable_duplicate_check、duplicate_check_interval | 否 | 重复消息检查（第 26 章） |

和文本消息相比只换了两处：`msgtype` 写 `markdown`，内容放在 `markdown` 字段里。官方参数表里没有 `safe` 和 `enable_id_trans`。

「必须是 UTF-8 编码」不用你操心：`PostAsJsonAsync` 发出的 JSON 就是 UTF-8。

**2048 字节，超过会怎样**：文本消息的文档写的是「超过将截断」；markdown 的文档只写了「最长不超过 2048 个字节」，没说超过时截断还是报错。模拟接口按报错处理，返回 45002「消息内容大小超过限制」（16.5 改坏 3）。⚠ 真实服务器的行为未实测。不管哪种，都要在发送前自己检查。

### 返回

和文本消息完全一样：`errcode`、`errmsg`、`invaliduser`、`invalidparty`、`invalidtag`、`unlicenseduser`、`msgid`（第 15 章 15.2）。

格式依据官方文档 [发送应用消息](https://developer.work.weixin.qq.com/document/path/90236) 的「markdown 消息」和「附录：支持的 markdown 语法」（内容已转述）。

### 真实服务器

和第 15 章一样，用 curl 带假 token 调 `message/send`，返回 40014；不带 token 返回 41001（✅ 真实服务器，2026-12-16 实测，输出见第 15 章 15.2）。服务器先检查凭证，msgtype 换成 markdown 结果不变。

## 16.4 第 1 步：发一条审批结果

### 建项目

```
PS D:\wecom-msg> dotnet new console -n Ch16Demo
PS D:\wecom-msg> cd Ch16Demo
```

### 代码

`Program.cs` 整个替换成：

```csharp
// Ch16Demo\Program.cs（第 1 步：用 markdown 发一条报销审批结果）
using System.Net.Http.Json;
using System.Text;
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

// ② markdown 内容：只用官方列出的语法（标题、加粗、引用、三种颜色、行内代码、链接）
string no = "BX20261216-008";
string content = $"""
    ## 报销审批结果
    **单号**：{no}
    > 申请人：张三
    > 金额：<font color="warning">1,280.00 元</font>
    > 状态：<font color="info">已通过</font>
    > 审批时间：<font color="comment">2026-12-16 10:15</font>

    可以在 `我的报销` 里查看，或者点击：[查看审批详情](https://oa.example.com/expense/view?no={no})
    """;
content = content.ReplaceLineEndings("\n");   // 和文本消息一样，换行统一用 \n（第 15 章）

// markdown 也是最长 2048 字节，这里先算出来看看
Console.WriteLine($"markdown 共 {Encoding.UTF8.GetByteCount(content)} 字节（上限 2048）");

var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "zhangsan",
    msgtype = "markdown",          // 类型换成 markdown
    agentid = agentId,
    markdown = new { content },    // 字段名和 msgtype 一样，里面同样只有 content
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
PS D:\wecom-msg\Ch16Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
markdown 共 362 字节（上限 2048）
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口收到的请求体和投递日志（`SHOWMOCK=1` 实测）：

```
{"touser":"zhangsan","msgtype":"markdown","agentid":1000002,"markdown":{"content":"## 报销审批结果\n**单号**：BX20261216-008\n> 申请人：张三\n> 金额：<font color=\"warning\">1,280.00 元</font>\n> 状态：<font color=\"info\">已通过</font>\n> 审批时间：<font color=\"comment\">2026-12-16 10:15</font>\n\n可以在 `我的报销` 里查看，或者点击：[查看审批详情](https://oa.example.com/expense/view?no=BX20261216-008)"}}
[收到] zhangsan 张三  markdown  ## 报销审批结果\n**单号**：BX20261216-008\n> 申请人：张三\n> 金额：<font color…
```

⚠ 真实企业的成功输出未实机验证。张三在企业微信里看到的样子见下图（⚠ 手机显示未实机验证）：

![第 1 步的 markdown 源码，和它在手机上的样子](images/ch16-02-审批结果的源码和效果.png)

### 拆解

| 代码 | 作用 |
|---|---|
| `$"""` … `"""` | 插值的原始字符串字面量。`<font color="warning">` 里的双引号不用转义，`{no}` 插入单号 |
| `## 报销审批结果` | 二级标题。`#` 后面有一个空格 |
| `**单号**` | 加粗 |
| `> 申请人：张三` 等四行 | 每行开头一个 `>`，连在一起显示成一块引用。中间不要有空行，否则会分成两块（⚠ 未实机验证） |
| `<font color="warning">1,280.00 元</font>` | 金额用橙红色。三种颜色的用法：重点数字 `warning`，正面结果 `info`，次要信息 `comment` |
| 引用块后面的空行 | 让最后一行和引用块分开，不被当成引用的一部分 |
| `` `我的报销` `` | 行内代码，显示成带底色的一小段，这里用来标出菜单名 |
| `[查看审批详情](https://…)` | 链接。和文本消息的 `<a href>` 作用一样，写法换成了 markdown 的 |
| `markdown = new { content }` | 匿名对象的属性名 `markdown` 必须和 `msgtype` 的值一致（第 8 章） |

每行之间只有一个 `\n`。标准 markdown 里单个换行不算换段，但官方示例就是每行之间一个 `\n`，本书照官方示例写。手机上是否每个 `\n` 都换行，⚠ 未实机验证。

**markdown 和文本里的链接对照**：

| 消息类型 | 链接写法 |
|---|---|
| text | `<a href="https://…">查看详情</a>` |
| markdown | `[查看详情](https://…)` |

两种写法不能混用。在 markdown 里写 `<a href>`、在 text 里写 `[文字](地址)`，都不在各自支持的范围里，⚠ 显示效果未实机验证。

## 16.5 改坏一处试试

### 改坏 1：用了表格

在标题下面加三行表格：

```
    ## 报销审批结果
    | 费用项目 | 金额 |
    |---|---|
    | 差旅费 | 1,280.00 元 |
```

运行结果（模拟接口实测）：

```
markdown 共 427 字节（上限 2048）
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

接口照常成功。表格不在官方列出的子集里，服务器不检查内容里写了什么语法，只管投递。问题出在手机上：不认识的记号一般会按原文字显示，接收人看到的是一行行的竖线和横线（⚠ 未实机验证，官方文档没有说明）。

想要「项目：金额」这种对齐效果，改写成引用块里的几行，或者换成第 24 章模板卡片的「二级标题 + 文本」列表。

### 改坏 2：用了图片

在标题下面加一张图片：

```
    ![报销单照片](https://oa.example.com/expense/photo/BX20261216-008.png)
```

运行结果（模拟接口实测）：

```
markdown 共 438 字节（上限 2048）
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

同样成功，同样不在子集里。手机上多半显示成 `![报销单照片](https://…)` 这一串原文，或者只剩一个链接（⚠ 未实机验证）。要配图，用第 18 章的图文消息（图片放在 `picurl`），或第 20 章先上传再发图片。

### 改坏 3：超过 2048 字节

在 `ReplaceLineEndings` 那一行后面追加 600 个「好」（1800 字节）：

```csharp
content += new string('好', 600);
```

运行结果（模拟接口实测）：

```
markdown 共 2162 字节（上限 2048）
发送失败：{"errcode":45002,"errmsg":"content size out of limit, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=45002"}
```

这一次模拟接口拒收，返回 45002（全局错误码：消息内容大小超过限制）。注意和第 15 章的文本消息不同：文本超长时官方明确写了「截断」，模拟接口照收；markdown 的文档没写超过怎样，模拟接口按报错处理（⚠ 真实服务器是报错还是截断未实测）。程序里先打印的字节数已经提示了超出，练习 2 把这个检查做完整。

## 16.6 出错了怎么办

| errcode / 现象 | 含义 | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40014 | 不合法的 access_token | token 不对 | 重新调 gettoken | ✅ 真实服务器 |
| 41001 | 缺少 access_token 参数 | 地址里没有 token | 检查地址 | ✅ 真实服务器 |
| 44004 | content 参数为空 | 内容变量是空的 | 发之前检查 | 模拟接口（模拟接口对 markdown 也返回 44004）；⚠ 真实服务器未实测 |
| 45002 | 消息内容大小超过限制 | 超过 2048 字节 | 发之前 `GetByteCount`（练习 2） | 模拟接口；⚠ 真实服务器未实测 |
| 40008 | 不合法的 msgtype | 写成 `md`、`Markdown` | 全小写 `markdown` | 模拟接口（第 8 章）；⚠ 真实服务器未实测 |
| 返回 0，手机上看到 `##`、`**` 原样 | 记号写法不对 | `#` 后面没空格；`**` 少了一边 | 对照 16.1 的表；用练习 2 的检查 | ⚠ 未实机验证 |
| 返回 0，看到竖线、`![…]` | 用了子集以外的语法 | 表格、图片 | 16.5 的改法 | ⚠ 未实机验证 |
| 返回 0，颜色没变 | color 写了 `red`、`#FF0000` | 只支持三种 | 改成 info、comment、warning | ⚠ 未实机验证 |
| 返回 0，微信里看不到内容 | 接收人用微工作台 | 微工作台不支持 markdown | 改发文本消息 | ⚠ 未实机验证 |

错误码含义取自官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)（内容已转述）。

---

## 🧱 类比

markdown 消息像公司 OA 系统里的**富文本公告编辑器，只开放了工具栏上的几个按钮**：

| 公告编辑器 | markdown 消息 |
|---|---|
| 工具栏只有「标题、加粗、引用、链接、三种颜色」 | 官方列出的子集 |
| 粘贴一张 Excel 表格进来，变成一堆乱字符 | 表格语法不在子集里，按原文字显示（⚠ 未实机验证） |
| 老版本 IE 打开公告，格式全没了 | 微工作台不支持 markdown |
| 公告字数有上限 | 2048 字节 |

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 部分员工说「收到一条看不了的消息」 | 他们在微信里用微工作台，不支持 markdown | 面向全员、接收端不确定的通知用文本 |
| 标题没变大，显示出 `##` | `##报销审批结果`，`#` 后面少了空格 | `## 报销审批结果` |
| 写了 `<font color="red">`，没有红色 | 只支持 info、comment、warning | 想要「红色」的效果用 `warning`（橙红色） |
| 在 Excel 里排好的表格贴进 content，手机上全是竖线 | 不支持表格 | 改成「项目：值」一行一项 |
| 用 `$"""` 写 markdown，编译报错 | 内容里有 `{` 或 `}`，被当成插值 | 用 `$$"""`，插值写成 `{{变量}}`（第 15 章练习 1） |
| 文本里能用的 `<a href>`，在 markdown 里不灵 | 两种消息的链接写法不同 | markdown 用 `[文字](地址)` |

## 🎯 动手练习

### 练习 1：给值班人员发值班提醒

用 markdown 给标签「值班人员」（标签 ID 1，第 11 章）发一条今晚的值班提醒：三级标题「今晚值班提醒」；加粗的「值班日期」后面是当天日期，用 `warning` 颜色；一行值班时间；一个引用块写交接地点，以及一行灰色（`comment`）的换班说明；最后一个「查看值班表」链接，地址里带日期。

**验收标准**：

- 程序先打印要发的内容和字节数；
- 模拟接口日志里，李四和赵六各收到一条 `markdown`；
- 内容里只用了 16.1 表里的语法。

### 练习 2：发送前检查不支持的写法

写一段检查：发送前逐行检查 markdown 内容，发现下面任何一种就列出「第几行、什么问题」，并且**不发送**；都没有才发送。

- `#` 后面没有空格；
- 以 `|` 开头的表格行；
- 图片 `![`；
- `<font color="…">` 的颜色不是 info、comment、warning；
- 总字节数超过 2048。

**验收标准**：用一段带问题的内容运行，列出全部问题、不调接口；用一段合格的内容运行，发送成功。

提示：`Regex.IsMatch(line, @"^#{1,6}[^#\s]")`；`Regex.Matches` 取出 color 的值。

卡住了看文末参考答案。

## 📌 一句话总结

markdown 只认标题、加粗、链接、代码、引用和三种颜色；微工作台看不了。

## 下一章

markdown 能让文字有格式，但没有按钮。[第 17 章](ch17-send-textcard.md)讲文本卡片：标题、灰色日期、高亮提示，下面一个「详情」按钮，点了打开网页。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：接收人换成 `totag = "1"`，其余和第 1 步一样。日期用 `DateTime.Now.ToString("yyyy-MM-dd")`，同一个变量既显示在内容里，又拼进链接地址。`.ReplaceLineEndings("\n")` 直接接在原始字符串后面。

```csharp
// Ch16Demo\Program.cs（练习 1：给值班人员发一条 markdown 值班提醒）
using System.Net.Http.Json;
using System.Text;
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

// ② 值班日期用当天日期；重点用 warning（橙红色），次要信息用 comment（灰色）
string today = DateTime.Now.ToString("yyyy-MM-dd");
string content = $"""
    ### 今晚值班提醒
    **值班日期**：<font color="warning">{today}</font>
    **值班时间**：20:00 - 次日 08:00
    > 交接地点：3 楼监控室
    > <font color="comment">如需换班，请提前 1 天在 OA 里提交申请</font>

    [查看值班表](https://oa.example.com/duty/list?date={today})
    """.ReplaceLineEndings("\n");
Console.WriteLine(content);
Console.WriteLine($"共 {Encoding.UTF8.GetByteCount(content)} 字节");

var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    totag = "1",                   // 标签 1「值班人员」（第 11 章）
    msgtype = "markdown",
    agentid = agentId,
    markdown = new { content },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
```

模拟接口实测输出：

```
### 今晚值班提醒
**值班日期**：<font color="warning">2026-12-16</font>
**值班时间**：20:00 - 次日 08:00
> 交接地点：3 楼监控室
> <font color="comment">如需换班，请提前 1 天在 OA 里提交申请</font>

[查看值班表](https://oa.example.com/duty/list?date=2026-12-16)
共 306 字节
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口日志（`SHOWMOCK=1` 实测）：

```
[收到] lisi 李四  markdown  ### 今晚值班提醒\n**值班日期**：<font color="warning">2026-12-16</font>…
[收到] zhaoliu 赵六  markdown  ### 今晚值班提醒\n**值班日期**：<font color="warning">2026-12-16</font>…
```

日期是沙箱运行那天的日期。⚠ 手机显示未实机验证。

### 练习 2 参考答案

思路：先 `Split('\n')` 分行，每一行跑一遍几条规则，问题放进 `List<string>`；全部检查完再决定发不发。这样一次能看到所有问题，不用改一处跑一次。为了两种情况都能试，程序用命令行参数选内容：`dotnet run` 用有问题的内容，`dotnet run -- ok` 用合格的内容。两段内容是三元运算符 `?:` 两边的两个原始字符串字面量。

| 规则 | 写法 |
|---|---|
| `#` 后没空格 | `^#{1,6}[^#\s]`：行首 1–6 个 `#`，紧跟着一个既不是 `#` 也不是空白的字符 |
| 表格 | `line.TrimStart().StartsWith('\|')` |
| 图片 | `line.Contains("![")` |
| 颜色 | `<font color="([^"]*)">` 取出括号里的值，用 `is not ("info" or "comment" or "warning")` 判断（C# 9 的模式匹配） |

```csharp
// Ch16Demo\Program.cs（练习 2：发送前检查 markdown 里有没有不支持的写法，有就不发）
using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// 命令行参数 ok 时发一份合格的内容，否则发一份有问题的内容，两种情况都能试
string content = args.Length > 0 && args[0] == "ok"
    ? """
      ## 报销审批结果
      **单号**：BX20261216-008
      > 状态：<font color="info">已通过</font>
      """
    : """
      ##报销审批结果
      | 费用项目 | 金额 |
      |---|---|
      ![报销单照片](https://oa.example.com/photo.png)
      > 状态：<font color="red">已通过</font>
      """;
content = content.ReplaceLineEndings("\n");

// ① 逐行检查：每条规则对应官方语法子集之外的一种写法
var problems = new List<string>();
string[] lines = content.Split('\n');
for (int i = 0; i < lines.Length; i++)
{
    string line = lines[i];
    if (Regex.IsMatch(line, @"^#{1,6}[^#\s]")) problems.Add($"第 {i + 1} 行：# 和标题文字之间要有空格");
    if (line.TrimStart().StartsWith('|')) problems.Add($"第 {i + 1} 行：不支持表格");
    if (line.Contains("![")) problems.Add($"第 {i + 1} 行：不支持图片");
    foreach (Match m in Regex.Matches(line, "<font color=\"([^\"]*)\">"))
        if (m.Groups[1].Value is not ("info" or "comment" or "warning"))
            problems.Add($"第 {i + 1} 行：颜色只能是 info、comment、warning，不能是 {m.Groups[1].Value}");
}
int bytes = Encoding.UTF8.GetByteCount(content);
if (bytes > 2048) problems.Add($"共 {bytes} 字节，超过 2048");

if (problems.Count > 0)
{
    Console.WriteLine("内容有问题，没有发送：");
    foreach (var p in problems) Console.WriteLine("  " + p);
    return;
}
Console.WriteLine($"检查通过，共 {bytes} 字节");

// ② 取 access_token（第 5 章讲过），然后发送
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "zhangsan",
    msgtype = "markdown",
    agentid = agentId,
    markdown = new { content },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
```

用有问题的内容运行（模拟接口实测）：

```
PS D:\wecom-msg\Ch16Demo> dotnet run
内容有问题，没有发送：
  第 1 行：# 和标题文字之间要有空格
  第 2 行：不支持表格
  第 3 行：不支持表格
  第 4 行：不支持图片
  第 5 行：颜色只能是 info、comment、warning，不能是 red
```

程序在检查这一步就结束了，没有调 gettoken，也没有调发送接口。

用合格的内容运行（模拟接口实测）：

```
PS D:\wecom-msg\Ch16Demo> dotnet run -- ok
检查通过，共 96 字节
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

这几条规则只覆盖了最常见的写错。列表（`- 项目`）、斜体（`*文字*`）这些也不在子集里，需要时照同样的写法加规则。
