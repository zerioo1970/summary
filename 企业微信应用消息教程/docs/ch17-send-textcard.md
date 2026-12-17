# 第 17 章 文本卡片

> 返回 [目录](../README.md)

## 这一章解决什么问题

合同到期、报销驳回、待办审批，这类通知有一个共同点：员工看完要**点进去处理**。第 15 章的文本可以夹一个链接，但它混在文字里，不显眼；第 16 章的 markdown 也一样。

文本卡片（msgtype `textcard`）把一条通知做成一张卡片：上面是加粗的标题，中间是描述（可以用灰色、黑色、高亮三种颜色），最下面一行是按钮。整张卡片对应一个网址，点哪里都打开它。这一章发一张「合同到期提醒」卡片。

## 开始之前

- 前面几章你已经会了：
  - 第 5–8 章：取 access_token，`message/send` 的请求体结构，判断结果；
  - 第 15 章：C# 字符串里双引号的写法（`\"` 和原始字符串字面量），链接要带 `https://`；
  - 第 10、11 章：发给部门 `toparty`、发给标签 `totag`。练习 2 会用到。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK，「通知助手」的企业 ID、Secret、AgentId（第 2 章）。
- 本章预计用时：45 分钟。

本章的新概念有三个：**文本卡片**、**description 里的三种颜色**（`div` 的 `class` 写 gray、normal、highlight）、**按钮文字 btntxt**。

---

## 17.1 文本卡片是什么，什么时候用

**白话定义**：文本卡片是一张带标题、描述和按钮的卡片，四个字段 `title`、`description`、`url`、`btntxt` 分别对应卡片的四个位置。

![文本卡片：四个字段各显示在哪里](images/ch17-01-卡片字段对应.png)

示意图，按官方文档的说明绘制，实际界面以企业微信为准（⚠ 未实机验证）。

**用在什么场景**：

| 场景 | 为什么用文本卡片 |
|---|---|
| 合同、证照到期提醒 | 标题说什么事，高亮写截止日期，按钮「查看合同」 |
| 报销、请假被驳回 | 高亮写驳回原因，按钮「重新提交」直接打开修改页 |
| 待审批提醒 | 灰色写提交时间，按钮「去审批」 |

**什么时候不该用**：

| 情况 | 原因 | 更合适的做法 |
|---|---|---|
| 没有要打开的网页 | `url` 是必填的，没有地址就发不出去（17.4 改坏 1） | 文本或 markdown |
| 要两个以上按钮（同意 / 驳回） | 文本卡片只有一个按钮，点了只能打开网页 | 第 24 章模板卡片；按钮交互需要回调地址，见附录 D |
| 要配图 | 卡片里没有图片字段 | 第 18 章图文消息 |
| 内容很长（几百字的说明） | description 不超过 512 个字符，超过被截断 | 卡片写摘要，详情放在 url 打开的页面里 |

三种文字类消息的对比：

![文本、markdown、文本卡片怎样选](images/ch17-03-三种消息怎样选.png)

## 17.2 接口原始格式

### 请求

```
POST https://qyapi.weixin.qq.com/cgi-bin/message/send?access_token=ACCESS_TOKEN
```

```json
{
  "touser": "zhangsan",
  "msgtype": "textcard",
  "agentid": 1000002,
  "textcard": {
    "title": "合同到期提醒",
    "description": "<div class=\"gray\">2026年12月16日</div><div class=\"normal\">合同号：HT-2026-0158</div><div class=\"highlight\">请在 12 月 25 日前完成续签</div>",
    "url": "https://oa.example.com/contract/view?no=HT-2026-0158",
    "btntxt": "查看合同"
  },
  "enable_id_trans": 0,
  "enable_duplicate_check": 0,
  "duplicate_check_interval": 1800
}
```

| 参数 | 必填 | 说明 |
|---|---|---|
| touser、toparty、totag | 至少一个 | 和文本消息一样（第 8–12 章） |
| msgtype | 是 | 固定写 `textcard` |
| agentid | 是 | 应用的 AgentId |
| textcard.title | 是 | 标题，不超过 128 个**字符**，超过自动截断；支持 id 转译 |
| textcard.description | 是 | 描述，不超过 512 个**字符**，超过自动截断；支持 id 转译 |
| textcard.url | 是 | 点卡片后打开的地址，最长 2048 字节，**要包含协议头**（http 或 https） |
| textcard.btntxt | 否 | 按钮文字，默认「详情」，不超过 4 个字，超过自动截断 |
| enable_id_trans | 否 | id 转译（第 27 章） |
| enable_duplicate_check、duplicate_check_interval | 否 | 重复消息检查（第 26 章） |

官方参数表里没有 `safe`，文本卡片不能设成保密消息（⚠ 写了 `safe = 1` 会怎样未实测）。

**长度单位要注意**：文本卡片的 title、description 写的是「字符」；第 18 章图文消息的 title、description 写的是「字节」（128 字节、512 字节）。两处的单位不同，是官方原文就这样写的。按字符算，512 个字符可以是 512 个汉字；按字节算只有约 170 个。哪个才是服务器的实际算法，⚠ 未核实；另外 description 里的 `<div class="gray">` 这些标签算不算进 512，也 ⚠ 未核实。保守的做法是描述写短，控制在 100 个字以内。

**description 的格式**（官方「特殊说明」，内容已转述）：可以用 `<br>` 标签或空格换行；可以用 `div` 标签选颜色，内置三种：灰色 `gray`、高亮 `highlight`、默认黑色 `normal`，写在 `div` 的 `class` 属性里。

![description 里能用的写法：三种颜色和换行](images/ch17-02-描述里的颜色和换行.png)

### 返回

和文本消息一样：`errcode`、`errmsg`、`invaliduser`、`invalidparty`、`invalidtag`、`unlicenseduser`、`msgid`（第 15 章 15.2）。

格式依据官方文档 [发送应用消息](https://developer.work.weixin.qq.com/document/path/90236) 的「文本卡片消息」（内容已转述）。

### 真实服务器

用 curl 带假 token 调 `message/send` 返回 40014，不带 token 返回 41001（✅ 真实服务器，2026-12-16 实测，输出见第 15 章 15.2）。请求体换成文本卡片，结果不变：凭证先被检查。

## 17.3 第 1 步：发一张合同到期卡片

### 建项目

```
PS D:\wecom-msg> dotnet new console -n Ch17Demo
PS D:\wecom-msg> cd Ch17Demo
```

### 代码

`Program.cs` 整个替换成：

```csharp
// Ch17Demo\Program.cs（第 1 步：发一张合同到期的文本卡片）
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

// ② 卡片的四个字段
string contractNo = "HT-2026-0158";
string title = "合同到期提醒";
// description 里用 div 的 class 选颜色：gray 灰色、normal 黑色、highlight 高亮；<br> 换行
string description =
    "<div class=\"gray\">2026年12月16日</div>" +
    $"<div class=\"normal\">合同号：{contractNo}<br>客户：示例客户有限公司<br>到期日：2026-12-31</div>" +
    "<div class=\"highlight\">请在 12 月 25 日前完成续签</div>";
string url = $"https://oa.example.com/contract/view?no={contractNo}";   // 必须带 https:// 或 http://
string btntxt = "查看合同";                                             // 不超过 4 个字

// 官方：title 不超过 128 个字符、description 不超过 512 个字符，超过会被自动截断
Console.WriteLine($"title {title.Length} 个字符，description {description.Length} 个字符，btntxt {btntxt.Length} 个字");
if (description.Length > 512) Console.WriteLine("description 超过 512 个字符，后面的内容会被截断");

var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "zhangsan",
    msgtype = "textcard",
    agentid = agentId,
    textcard = new { title, description, url, btntxt },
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
PS D:\wecom-msg\Ch17Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
title 6 个字符，description 156 个字符，btntxt 4 个字
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口收到的请求体和投递日志（`SHOWMOCK=1` 实测）：

```
{"touser":"zhangsan","msgtype":"textcard","agentid":1000002,"textcard":{"title":"合同到期提醒","description":"<div class=\"gray\">2026年12月16日</div><div class=\"normal\">合同号：HT-2026-0158<br>客户：示例客户有限公司<br>到期日：2026-12-31</div><div class=\"highlight\">请在 12 月 25 日前完成续签</div>","url":"https://oa.example.com/contract/view?no=HT-2026-0158","btntxt":"查看合同"}}
[收到] zhangsan 张三  textcard  合同到期提醒
```

模拟接口日志里文本卡片只显示标题。张三手机上的样子见 17.1 的图（⚠ 手机显示未实机验证；⚠ 真实企业的成功输出未实机验证）。

### 拆解

| 代码 | 作用 |
|---|---|
| `string description = "..." + $"..." + "..."` | 三段字符串接起来，每段一个 `div`。中间那段要插入合同号，所以前面加 `$` |
| `<div class=\"gray\">` | 普通字符串里双引号写 `\"`（第 15 章 15.4）。不想写反斜杠，可以用原始字符串字面量（练习 1） |
| `<br>` | 同一个 `div` 里换行。卡片里不用 `\n` 换行，官方说明写的是 br 标签或空格 |
| 每个 `div` 自成一行 | 两个 `div` 之间不用再加 `<br>` |
| `url = $"https://oa.example.com/...?no={contractNo}"` | 地址里带上合同号，打开的页面直接显示这份合同 |
| `btntxt = "查看合同"` | 正好 4 个字。不写这个字段，按钮显示「详情」 |
| `title.Length`、`description.Length` | 官方写的是「字符」，这里就用 `Length` 数。和第 15 章用 `GetByteCount` 数字节不同 |
| `textcard = new { title, description, url, btntxt }` | 匿名对象简写，四个属性名取自四个变量名，正好就是接口字段名 |

**颜色怎样分配**，一个简单的规则：

| class | 放什么 |
|---|---|
| gray | 时间、来源这类「看一眼就行」的信息 |
| normal | 单据本身的内容：编号、客户、金额 |
| highlight | 要对方做的事、截止时间。一张卡片只放一处，多了就不显眼了 |

和 WebForm 对照：这很像你在 `GridView` 的一行里，按状态给 `Label` 设 `CssClass`。区别是这里只有三个内置的 class 可选，不能自己写样式表。

## 17.4 改坏一处试试

### 改坏 1：不写 url

把 `textcard` 那一行改成不带 url：

```csharp
    textcard = new { title, description, btntxt },
```

运行结果（模拟接口实测）：

```
title 6 个字符，description 156 个字符，btntxt 4 个字
发送失败：{"errcode":40035,"errmsg":"invalid parameter, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40035"}
```

url 是必填参数。模拟接口对 title、description、url 缺任何一个都返回 40035（全局错误码「不合法的参数」）。这是模拟接口自己定的：官方文档没写缺了 url 返回哪个错误码，全局错误码里还有一个 41010「缺少 url 参数」也可能是它（⚠ 真实服务器返回哪个未实测）。处理办法一样：卡片一定要有地址；没有可打开的页面，就别用卡片。

### 改坏 2：url 没有协议头

把地址前面的 `https://` 去掉：

```csharp
string url = $"oa.example.com/contract/view?no={contractNo}";   // 必须带 https:// 或 http://
```

运行结果（模拟接口实测）：

```
title 6 个字符，description 156 个字符，btntxt 4 个字
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口只检查 url 有没有填，不检查格式，所以照常成功。官方文档特意写了「请确保包含了协议头（http/https）」，说明不带协议头的地址会出问题：点卡片可能打不开页面（⚠ 真实服务器是否拒收、手机上点了会怎样，都未实测）。这是最容易犯的错，因为在浏览器地址栏里不写 `https://` 也能打开网站，写代码时就顺手省了。发送前用 `Uri.TryCreate(url, UriKind.Absolute, out var u) && u.Scheme is "https" or "http"` 检查一次。

### 改坏 3：description 超长

在 `string url =` 那一行前面追加一个有 500 个字的 `div`：

```csharp
description += $"<div class=\"normal\">{new string('好', 500)}</div>";
```

运行结果（模拟接口实测）：

```
title 6 个字符，description 682 个字符，btntxt 4 个字
description 超过 512 个字符，后面的内容会被截断
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

接口照常成功。官方写的是「超过会自动截断」，所以服务器不会报错，接收人看到的描述只有前半截（模拟接口不模拟截断，⚠ 真实服务器的截断位置未实测）。更麻烦的是，如果从中间截断，结尾的 `</div>` 可能被截掉，标签不完整，后面的颜色和换行会怎样显示 ⚠ 未实机验证。程序里那行 `Length > 512` 的检查只是提醒；真正的做法是把长内容放到 url 打开的页面里。

btntxt 同理：写成「查看合同详情」（6 个字）也不报错，官方说超过 4 个字自动截断，按钮上只剩「查看合同」（⚠ 未实机验证）。

## 17.5 出错了怎么办

| errcode / 现象 | 含义 | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40014 | 不合法的 access_token | token 不对 | 重新调 gettoken | ✅ 真实服务器 |
| 41001 | 缺少 access_token 参数 | 地址里没有 token | 检查地址 | ✅ 真实服务器 |
| 40035 | 不合法的参数 | 缺 title、description 或 url | 三个都要填 | 模拟接口（⚠ 模拟接口自定，真实服务器返回哪个未实测） |
| 41010 | 缺少 url 参数 | 没写 url | 加上 url | ⚠ 未实测，全局错误码里有这一条 |
| 40008 | 不合法的 msgtype | 写成 `text_card`、`card` | `textcard`，中间没有下划线 | 模拟接口（第 8 章）；⚠ 真实服务器未实测 |
| 返回 0，点卡片打不开 | url 没有协议头，或是手机访问不到的内网地址 | 17.4 改坏 2 | 写完整的 `https://` 地址 | ⚠ 未实机验证 |
| 返回 0，描述只有一半 | 超过 512 个字符被截断 | 17.4 改坏 3 | 描述写短，详情放在页面里 | ⚠ 未实机验证 |
| 返回 0，颜色没变 | class 写了别的值，例如 `red`、`Gray` | 只认 gray、normal、highlight | 照这三个写，全小写 | ⚠ 未实机验证 |

错误码含义取自官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)（内容已转述）。

---

## 🧱 类比

文本卡片像贴在员工工位上的**待办便利贴，下面印着一个二维码**：

| 便利贴 | 文本卡片 |
|---|---|
| 最上面一行大字：「合同到期」 | title |
| 灰色小字写日期，黑字写合同号，红笔写「25 日前续签」 | description 里的 gray、normal、highlight |
| 下面的二维码，扫了打开合同页面 | url，整张卡片一个地址 |
| 二维码旁边印着「扫码查看」 | btntxt，最多 4 个字 |
| 便利贴就那么大，写不下的放到系统里 | description 512 个字符，超过被截断 |

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 卡片发不出去，报参数错误 | 没写 url，或 url 是空字符串（从数据库读到 NULL） | 发之前检查 url |
| 卡片发出去了，点了打不开 | url 少了 `https://` | `Uri.TryCreate` 检查是否完整地址 |
| 员工在外面点卡片打不开 | 地址是内网 OA（`http://192.168.x.x`），手机 4G 访问不到 | 用公网能访问的地址，或让员工连公司 VPN |
| 描述里写 `\n` 不换行 | 卡片换行靠 `<br>` 和 div | 用 `<br>` |
| 按钮文字被截成几个字 | btntxt 超过 4 个字 | 「查看合同」「去审批」「重新提交」这样的 2–4 个字 |
| 链接参数里的中文、`&` 让页面拿错参数 | 地址里的特殊字符没编码 | 参数值用 `Uri.EscapeDataString`（练习 2） |

## 🎯 动手练习

### 练习 1：报销被驳回的卡片

给李四发一张「报销单被驳回」卡片：灰色写当前时间，黑色写单号和金额（用 `<br>` 分两行），高亮写驳回原因；按钮写「重新提交」，地址是报销单的修改页。description 用原始字符串字面量写，双引号不转义。

**验收标准**：

- 程序先打印 description，里面三个 `div` 连成一行，没有换行符；
- 模拟接口日志里李四收到一条 `textcard`，标题是「报销单被驳回」；
- btntxt 不超过 4 个字。

提示：原始字符串字面量会把源代码里的换行带进字符串，用 `.ReplaceLineEndings("")` 去掉。

### 练习 2：按数据逐条发给华东区

准备两条合同数据（合同号、客户名、到期日），用 `foreach` 逐条发卡片给部门 3 华东区。高亮写「还有 N 天到期」；地址里带上合同号和客户名两个参数，其中一个客户名是「华东贸易 & 物流」。

**验收标准**：

- 每条发送前打印地址，客户名在地址里是 `%E5%8D%8E…` 这样的编码，`&` 变成了 `%26`；
- 模拟接口日志里王五、赵六各收到两张卡片；
- 一条发送失败时打印原因，继续发下一条。

卡住了看文末参考答案。

## 📌 一句话总结

文本卡片四个字段，url 必填且带 https；描述用 div 选三种颜色、br 换行。

## 下一章

卡片只有文字。想在通知里配一张图，一次推几条，用[第 18 章](ch18-send-news.md)的图文消息。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：description 写成插值的原始字符串字面量 `$"""`，每个 `div` 一行，代码好读；写完用 `.ReplaceLineEndings("")` 把换行全部去掉。卡片里的换行只靠 `div` 和 `<br>`，源代码里的换行留着反而多余。时间用插值格式 `{DateTime.Now:yyyy年M月d日 HH:mm}`。

```csharp
// Ch17Demo\Program.cs（练习 1：报销被驳回的卡片，三种颜色都用上）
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

// ② 原始字符串字面量里 class="gray" 的双引号不用转义；拼好后去掉换行，卡片里的换行只靠 <br> 和 div
string no = "BX20261216-009";
string description = $"""
    <div class="gray">{DateTime.Now:yyyy年M月d日 HH:mm}</div>
    <div class="normal">单号：{no}<br>金额：3,560.00 元</div>
    <div class="highlight">驳回原因：缺少住宿发票，请补齐后重新提交</div>
    """.ReplaceLineEndings("");
Console.WriteLine(description);

var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "lisi",
    msgtype = "textcard",
    agentid = agentId,
    textcard = new
    {
        title = "报销单被驳回",
        description,
        url = $"https://oa.example.com/expense/edit?no={no}",
        btntxt = "重新提交",
    },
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
<div class="gray">2026年12月16日 23:55</div><div class="normal">单号：BX20261216-009<br>金额：3,560.00 元</div><div class="highlight">驳回原因：缺少住宿发票，请补齐后重新提交</div>
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口日志（`SHOWMOCK=1` 实测）：

```
[收到] lisi 李四  textcard  报销单被驳回
```

时间是沙箱运行时的时间（UTC）。

### 练习 2 参考答案

思路：数据用元组数组 `(No: …, Customer: …, Expire: …)`，像一张只有三列的小表。剩余天数用 `(c.Expire - DateTime.Today).Days`。地址的参数值用 `Uri.EscapeDataString` 编码：中文变成 UTF-8 的 `%XX`，空格变成 `%20`，`&` 变成 `%26`，不会被网页当成第二个参数的开头。失败时 `continue`，不影响后面的合同。

```csharp
// Ch17Demo\Program.cs（练习 2：按几条合同数据逐条发卡片给华东区，链接里的中文要编码）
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

// ② 这几条数据在真实程序里来自数据库（第 14、30 章），这里直接写在数组里
var contracts = new[]
{
    (No: "HT-2026-0158", Customer: "示例客户有限公司", Expire: new DateTime(2026, 12, 31)),
    (No: "HT-2026-0163", Customer: "华东贸易 & 物流", Expire: new DateTime(2027, 1, 5)),
};

foreach (var c in contracts)
{
    int days = (c.Expire - DateTime.Today).Days;
    // 链接里的中文、空格、& 要用 Uri.EscapeDataString 编码，否则 & 会被当成参数分隔符
    string url = $"https://oa.example.com/contract/view?no={c.No}&customer={Uri.EscapeDataString(c.Customer)}";
    string description =
        $"<div class=\"gray\">到期日 {c.Expire:yyyy-MM-dd}</div>" +
        $"<div class=\"normal\">合同号：{c.No}<br>客户：{c.Customer}</div>" +
        $"<div class=\"highlight\">还有 {days} 天到期</div>";
    Console.WriteLine(url);

    var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
    {
        toparty = "3",                 // 部门 3 华东区（第 10 章）
        msgtype = "textcard",
        agentid = agentId,
        textcard = new { title = $"合同 {c.No} 即将到期", description, url, btntxt = "查看合同" },
    }, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

    // ③ 判断结果（第 7 章讲过）：一条失败不影响下一条
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"  {c.No} 发送失败：{result.ToJsonString(json)}"); continue; }
    Console.WriteLine($"  {c.No} 已发送，msgid：{result["msgid"]}");
    foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
        if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
}
```

模拟接口实测输出：

```
https://oa.example.com/contract/view?no=HT-2026-0158&customer=%E7%A4%BA%E4%BE%8B%E5%AE%A2%E6%88%B7%E6%9C%89%E9%99%90%E5%85%AC%E5%8F%B8
  HT-2026-0158 已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
https://oa.example.com/contract/view?no=HT-2026-0163&customer=%E5%8D%8E%E4%B8%9C%E8%B4%B8%E6%98%93%20%26%20%E7%89%A9%E6%B5%81
  HT-2026-0163 已发送，msgid：MOCK_MSG_000002_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口日志（`SHOWMOCK=1` 实测）：

```
[收到] wangwu 王五  textcard  合同 HT-2026-0158 即将到期
[收到] zhaoliu 赵六  textcard  合同 HT-2026-0158 即将到期
[收到] wangwu 王五  textcard  合同 HT-2026-0163 即将到期
[收到] zhaoliu 赵六  textcard  合同 HT-2026-0163 即将到期
```

「还有 15 天」「还有 20 天」是按沙箱运行那天（2026-12-16）算的。

description 里的客户名「华东贸易 & 物流」原样放进了 `div`。在 HTML 里 `&` 本应写成 `&amp;`，企业微信卡片要不要这样写、不写会不会显示异常，⚠ 未核实、未实机验证。客户名里可能有 `<`、`&` 时，可以先用 `System.Net.WebUtility.HtmlEncode` 处理再拼进描述，并在手机上确认显示效果。
