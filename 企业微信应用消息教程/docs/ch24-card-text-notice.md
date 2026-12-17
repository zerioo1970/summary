# 第 24 章 模板卡片一：文本通知型

> 返回 [目录](../README.md)

## 这一章解决什么问题

第 17 章的文本卡片只有标题、描述、一个按钮。审批结果、到期提醒这类通知，读的人最想一眼看到的往往是一个数字（金额、剩余天数），再加几行「申请人：李四」「审批人：张三」这样的键值对。文本卡片的 description 只能靠 `<div class="highlight">` 改颜色，排不出这种版式。

模板卡片（msgtype `template_card`）把卡片分成固定的几块：来源、标题、关键数据、引用、键值列表、跳转链接。你只管往各块里填内容，排版由企业微信负责。这一章发一张「报销审批通过」的文本通知型卡片给李四。

## 开始之前

- 前面几章你已经会了：
  - 第 6 章：匿名对象、`JsonObject` 和 `JsonArray`；
  - 第 17 章：文本卡片 `textcard`；
  - 第 18、23 章：`articles = new[] { new { … } }` 这种数组里套匿名对象的写法。
- 不需要上传任何文件，也不需要后台额外设置。
- 本章预计用时：60 分钟。

本章的新概念有三个：**模板卡片 `template_card`**、**卡片类型 `card_type`**、**整张卡片的点击跳转 `card_action`**。

---

## 24.1 模板卡片是什么

**白话定义**：模板卡片是企业微信预先设计好版式的卡片消息。`card_type` 选一种版式，再按字段填内容。

![模板卡片的五种 card_type](images/ch24-01-五种模板卡片.png)

| card_type | 中文名 | 要回调地址吗 | 本书 |
|---|---|---|---|
| `text_notice` | 文本通知型 | 不要 | 本章 |
| `news_notice` | 图文展示型 | 不要 | 第 25 章 |
| `button_interaction` | 按钮交互型 | 要 | 附录 D |
| `vote_interaction` | 投票选择型 | 要 | 附录 D |
| `multiple_interaction` | 多项选择型 | 要 | 附录 D |

后三种卡片上有按钮、选项，员工点了以后，企业微信要把点击结果推送到你的服务器（回调地址，callback URL，企业微信主动调用你的网址），你的服务器再告诉它卡片变成什么样。官方文档写明，没有配置回调接口的应用不能发这类卡片（内容已转述）。本书正文只讲前两种，需要回调地址的见附录 D。

客户端版本要求（官方文档，内容已转述）：文本通知型、图文展示型要企业微信 3.1.6 及以上；微工作台（原企业号）不显示模板卡片。员工的企业微信太旧时看到什么，⚠ 未核实。

**用在什么场景**：

| 场景 | 卡片上放什么 |
|---|---|
| 报销、请假审批结果 | 关键数据放金额或天数，列表放申请人、审批人，引用区放审批意见 |
| 合同、证照到期提醒 | 关键数据放「还剩 5 天」（练习 1） |
| 系统告警 | 来源用红色，关键数据放指标值，跳转到监控页面 |
| 每日业绩播报 | 关键数据放今日销售额，列表放各区数字 |

**什么时候不该用**：

| 情况 | 更合适的做法 |
|---|---|
| 一两句话就说清楚，不需要跳转 | 文本（第 15 章）。模板卡片的 card_action 必填，必须有个地方可跳 |
| 要员工在卡片上点「同意」「驳回」 | 按钮交互型，需要回调地址，见附录 D |
| 要配一张大图 | 图文展示型（第 25 章） |
| 正文很长 | mpnews（第 23 章），卡片上的文字都有建议字数 |
| 接收人还在用微工作台或很旧的客户端 | 文本卡片（第 17 章） |
| 内容敏感 | 模板卡片的参数表里没有 safe，不能发保密消息（第 21 章） |

## 24.2 文本通知型原始格式

### 请求

```
POST https://qyapi.weixin.qq.com/cgi-bin/message/send?access_token=ACCESS_TOKEN
```

本章第 1 步实际发出的请求体（整理了缩进）：

```json
{
  "touser": "lisi",
  "msgtype": "template_card",
  "agentid": 1000002,
  "template_card": {
    "card_type": "text_notice",
    "source": { "desc": "报销系统", "desc_color": 0 },
    "main_title": { "title": "报销审批通过", "desc": "单号 BX-2026-1216-007" },
    "emphasis_content": { "title": "3,280.00", "desc": "报销金额（元）" },
    "quote_area": { "title": "审批意见", "quote_text": "张三：费用合理，同意。" },
    "sub_title_text": "款项预计 3 个工作日内打到工资卡。",
    "horizontal_content_list": [
      { "keyname": "申请人", "value": "李四" },
      { "keyname": "费用类型", "value": "差旅费" },
      { "keyname": "审批人", "value": "张三" }
    ],
    "jump_list": [
      { "type": 1, "title": "查看报销单", "url": "https://oa.example.com/expense/view?no=BX-2026-1216-007" }
    ],
    "card_action": { "type": 1, "url": "https://oa.example.com/expense/view?no=BX-2026-1216-007" }
  }
}
```

![文本通知型卡片：字段显示在哪里](images/ch24-02-文本通知型字段位置.png)

示意图，按官方文档的字段说明绘制，实际界面以企业微信为准（⚠ 未实机验证）。

### 常用字段

| 字段 | 必填 | 说明（建议字数是官方的「建议」，超过的效果 ⚠ 未核实） |
|---|---|---|
| card_type | 是 | 写 `text_notice` |
| source.icon_url | 否 | 来源图标的网址，建议 72×72 |
| source.desc | 否 | 来源文字，建议不超过 20 个字 |
| source.desc_color | 否 | 来源文字颜色：0 灰色（默认）、1 黑色、2 红色、3 绿色 |
| main_title.title | 否 | 一级标题，建议不超过 36 个字。**和 sub_title_text 不能都不填** |
| main_title.desc | 否 | 标题下面的辅助文字，建议不超过 44 个字 |
| emphasis_content.title | 否 | 关键数据，放大显示，建议不超过 14 个字 |
| emphasis_content.desc | 否 | 关键数据的说明，建议不超过 22 个字 |
| quote_area | 否 | 引用样式：`title`、`quote_text`；`type` 0 不可点、1 跳网址（填 `url`）、2 跳小程序 |
| sub_title_text | 否 | 二级普通文本，建议不超过 160 个字 |
| horizontal_content_list | 否 | 键值列表，最多 6 项，见下表 |
| jump_list | 否 | 底部跳转链接，最多 3 个：`title` 必填；`type` 1 跳网址（填 `url`）、2 跳小程序 |
| card_action | **是** | 点卡片时的跳转：`type` 1 跳网址（`url` 必填）、2 打开小程序（`appid` 必填） |

horizontal_content_list 每一项：

| 字段 | 必填 | 说明 |
|---|---|---|
| keyname | 是 | 左边的标题，建议不超过 5 个字 |
| value | 否 | 右边的文字，建议不超过 30 个字 |
| type | 否 | 0 或不填：普通文字；1 跳网址；2 下载附件；3 点开成员详情 |
| url | type 为 1 时必填 | 网址 |
| media_id | type 为 2 时必填 | 附件的 media_id（第 19 章上传，type=file）；value 写文件名，要带扩展名 |
| userid | type 为 3 时必填 | 成员账号 |

### 其余字段（本章不用）

| 字段 | 为什么不用 |
|---|---|
| action_menu、task_id | 卡片右上角的菜单。员工点了菜单项会产生回调事件，**需要回调地址**，见附录 D。填了 action_menu 时 task_id 必填 |
| card_action.type = 2 及各处的 appid、pagepath | 跳转小程序，要先把小程序关联到应用 |
| enable_id_trans | id 转译，第 27 章 |
| enable_duplicate_check、duplicate_check_interval | 重复消息检查，第 26 章 |

返回和其他消息类型一样。填了 action_menu 的卡片还会多返回一个 `response_code`，用来更新卡片（附录 D）。

格式依据官方文档 [发送应用消息](https://developer.work.weixin.qq.com/document/path/90236) 的「模板卡片消息 → 文本通知型」（内容已转述）。

用 curl 带假 token 发一张最小的文本通知型卡片（✅ 真实服务器，2026-12-17 实测）：

```
$ curl -s -X POST -H "Content-Type: application/json" -d '{"touser":"lisi","msgtype":"template_card","agentid":1000002,"template_card":{"card_type":"text_notice","main_title":{"title":"t"},"card_action":{"type":1,"url":"https://a.com"}}}' "https://qyapi.weixin.qq.com/cgi-bin/message/send?access_token=FAKE"
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797466772025433059045081], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
```

## 24.3 第 1 步：发一张审批结果卡片

### 建项目

```
PS D:\wecom-msg> dotnet new console -n Ch24Demo
```

### 代码

`Program.cs` 整个替换成：

```csharp
// Ch24Demo\Program.cs（第 1 步：给李四发一张「报销审批通过」的文本通知型模板卡片）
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

string billNo = "BX-2026-1216-007";
string detailUrl = $"https://oa.example.com/expense/view?no={billNo}";

// ② 发模板卡片。卡片的内容全在 template_card 里，按卡片从上到下的顺序写
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "lisi",
    msgtype = "template_card",
    agentid = agentId,
    template_card = new
    {
        card_type = "text_notice",                                   // 文本通知型
        source = new { desc = "报销系统", desc_color = 0 },           // 卡片左上角的来源，0 灰色
        main_title = new { title = "报销审批通过", desc = $"单号 {billNo}" },
        emphasis_content = new { title = "3,280.00", desc = "报销金额（元）" },   // 放大显示的关键数据
        quote_area = new { title = "审批意见", quote_text = "张三：费用合理，同意。" },
        sub_title_text = "款项预计 3 个工作日内打到工资卡。",
        // 二级标题 + 文本的列表，最多 6 项。这里每项字段都一样，new[] 能推断出同一个匿名类型
        horizontal_content_list = new[]
        {
            new { keyname = "申请人", value = "李四" },
            new { keyname = "费用类型", value = "差旅费" },
            new { keyname = "审批人", value = "张三" },
        },
        jump_list = new[] { new { type = 1, title = "查看报销单", url = detailUrl } },   // 卡片底部的跳转链接，最多 3 个
        card_action = new { type = 1, url = detailUrl },             // 点卡片空白处跳到哪里，文本通知型必填
    },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
```

### 运行结果（模拟接口实测）

```
PS D:\wecom-msg\Ch24Demo> dotnet run
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口收到的请求和投递日志（`SHOWMOCK=1` 实测）：

```
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"lisi","msgtype":"template_card","agentid":1000002,"template_card":{"card_type":"text_notice","source":{"desc":"报销系统","desc_color":0},"main_title":{"title":"报销审批通过","desc":"单号 BX-2026-1216-007"},"emphasis_content":{"title":"3,280.00","desc":"报销金额（元）"},"quote_area":{"title":"审批意见","quote_text":"张三：费用合理，同意。"},"sub_title_text":"款项预计 3 个工作日内打到工资卡。","horizontal_content_list":[{"keyname":"申请人","value":"李四"},{"keyname":"费用类型","value":"差旅费"},{"keyname":"审批人","value":"张三"}],"jump_list":[{"type":1,"title":"查看报销单","url":"https://oa.example.com/expense/view?no=BX-2026-1216-007"}],"card_action":{"type":1,"url":"https://oa.example.com/expense/view?no=BX-2026-1216-007"}}}
[收到] lisi 李四  template_card  报销审批通过
```

返回里没有 `response_code`，因为这张卡片不需要回调。⚠ 真实企业的成功输出和卡片样子未实机验证。

### 拆解：嵌套的匿名对象怎样对应 JSON

模板卡片的请求体有四层：请求体 → `template_card` → `main_title` 这样的块 → 块里的字段。匿名对象一层套一层，和 JSON 的层次一一对应：

| C# 写法 | 生成的 JSON | 说明 |
|---|---|---|
| `template_card = new { … }` | `"template_card": { … }` | 对象：`new { }` |
| `source = new { desc = "报销系统", desc_color = 0 }` | `"source": {"desc":"报销系统","desc_color":0}` | 数字不加引号，序列化出来就是 JSON 数字 |
| `horizontal_content_list = new[] { new { … }, new { … } }` | `"horizontal_content_list": [ {…}, {…} ]` | 数组：`new[] { }`，元素用逗号分隔 |
| `jump_list = new[] { new { type = 1, … } }` | `"jump_list": [ {…} ]` | 只有一项也要写成数组 |
| `card_action = new { type = 1, url = detailUrl }` | `"card_action": {"type":1,"url":"…"}` | 属性值可以是变量 |

几个容易写错的地方：

| 要点 | 说明 |
|---|---|
| 每个 `}` 后面的逗号 | 匿名对象的最后一个属性后面可以留逗号（C# 允许），本书统一留，增删字段时不容易漏 |
| `new[]` 不能写成 `new` | `new { … }` 是一个对象，`new[] { … }` 才是数组。写成对象，服务器收到的就不是数组 |
| 属性名照抄接口 | `card_type`、`desc_color`、`horizontal_content_list` 带下划线，`JsonSerializerOptions.Web` 不会改它们（第 6 章） |
| 不用的块整个不写 | 不写 `quote_area`，JSON 里就没有它。不要写成 `quote_area = new { }`（空对象），服务器怎样处理空对象 ⚠ 未实测 |

用 SQL Server 对照：这像 `FOR JSON PATH` 里用 `AS [main_title.title]` 这种点号别名拼出嵌套对象，层次全由名字决定。

## 24.4 第 2 步：列表里的项字段不同

第 1 步的三项列表都是 `keyname` + `value`。现在想让「报销单」这一项可以点开（type 1 + url），「审批人」这一项点开成员详情（type 3 + userid）。三项的字段各不相同。

直接写成 `new[] { … }` 会怎样，24.5 的改坏 3 实测：**编译不过**。

![数组里的匿名对象：字段不一样时怎么写](images/ch24-03-匿名类型数组.png)

原因：每个 `new { … }` 都由编译器生成一个匿名类型，字段名、顺序、类型完全相同的才是同一个类型。`new[]` 要求所有元素是同一个类型，推断不出来就报 CS0826。

三种解决办法：

| 办法 | 写法 | 适合 |
|---|---|---|
| 1. 声明成 `object[]` | `new object[] { new { … }, new { type = 1, … } }` | 写死在代码里的几项，改动最小（本步） |
| 2. 用 `JsonArray` + `JsonObject` | 一项一项 `Add`，字段按条件加 | 从数据生成，有的项有链接、有的没有（练习 2） |
| 3. 每项字段写全 | 每项都写 `type`、`keyname`、`value`、`url`、`userid`，用不到的写 `null` | 不推荐：序列化后会出现 `"url":null`，服务器怎样处理 null ⚠ 未实测 |

`object[]` 为什么可以：`System.Text.Json` 序列化声明类型是 `object` 的值时，按它运行时的实际类型输出，每个元素各自的字段都会写出来。

`Program.cs` 整个替换成：

```csharp
// Ch24Demo\Program.cs（第 2 步：列表里有的项是普通文字、有的是链接、有的点开成员详情）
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

string billNo = "BX-2026-1216-007";
string detailUrl = $"https://oa.example.com/expense/view?no={billNo}";

var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "lisi",
    msgtype = "template_card",
    agentid = agentId,
    template_card = new
    {
        card_type = "text_notice",
        source = new { desc = "报销系统", desc_color = 0 },
        main_title = new { title = "报销审批通过", desc = $"单号 {billNo}" },
        emphasis_content = new { title = "3,280.00", desc = "报销金额（元）" },
        // 三项的字段各不相同，匿名类型就不一样。数组声明成 object[]，每个元素按自己的实际类型序列化
        horizontal_content_list = new object[]
        {
            new { keyname = "申请人", value = "李四" },
            new { type = 1, keyname = "报销单", value = "点击查看", url = detailUrl },      // 1：跳转网址
            new { type = 3, keyname = "审批人", value = "张三", userid = "zhangsan" },     // 3：点开成员详情
        },
        card_action = new { type = 1, url = detailUrl },
    },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ② 判断结果（第 7 章讲过）
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
```

### 运行结果（模拟接口实测）

```
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口收到的请求（`SHOWMOCK=1` 实测，只看列表部分）：

```
"horizontal_content_list":[{"keyname":"申请人","value":"李四"},{"type":1,"keyname":"报销单","value":"点击查看","url":"https://oa.example.com/expense/view?no=BX-2026-1216-007"},{"type":3,"keyname":"审批人","value":"张三","userid":"zhangsan"}]
```

三项各有各的字段，没有多余的 null。

### 拆解

| 代码 | 作用 |
|---|---|
| `new object[] { … }` | 数组元素类型是 object，三个不同的匿名类型都能放进去 |
| `type = 1, …, url = detailUrl` | 这一项点了跳网址 |
| `type = 3, …, userid = "zhangsan"` | 这一项点了打开张三的成员详情（企业微信 3.1.18 及以上，官方文档写明） |
| 删掉了 quote_area、sub_title_text、jump_list | 都是可选块，不写就不显示 |

## 24.5 改坏一处试试

### 改坏 1：漏了 card_action

删掉第 1 步的这一行：

```csharp
        card_action = new { type = 1, url = detailUrl },             // 点卡片空白处跳到哪里，文本通知型必填
```

运行结果（模拟接口实测）：

```
发送失败：{"errcode":40035,"errmsg":"invalid parameter, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40035"}
```

官方文档写明文本通知型必填 card_action。模拟接口缺了就返回 40035「不合法的参数」，这个错误码是模拟接口定的，⚠ 真实服务器返回哪个错误码未实测。jump_list 里已经有链接也不能省：jump_list 是底部那一行，card_action 管的是点卡片其他位置。

### 改坏 2：card_type 写错

少了一个下划线：

```csharp
        card_type = "textnotice",                                    // 文本通知型
```

运行结果（模拟接口实测）：

```
发送失败：{"errcode":40035,"errmsg":"invalid parameter, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40035"}
```

card_type 只能是 24.1 表里的五个值之一。⚠ 真实服务器返回哪个错误码未实测（模拟接口定为 40035）。

### 改坏 3：字段不同的项放进 new[]

把第 2 步的 `new object[]` 改回 `new[]`：

```csharp
        horizontal_content_list = new[]
```

运行结果（实测）：

```
/tmp/wecomrun.mFoo/Program.cs(35,35): error CS0826: No best type found for implicitly-typed array [/tmp/wecomrun.mFoo/Ch24Demo.csproj]

The build failed. Fix the build errors and run again.
```

这次连服务器都没走到：编译器在第 35 行（`new[]` 的位置）报 CS0826。中文版 VS 2026 里的提示是「找不到隐式类型数组的最佳类型」（⚠ 中文提示文字未实机验证）。改回 `new object[]`，或者用练习 2 的 JsonArray。

### 顺便试一下：加 action_menu

在第 1 步的 card_action 后面加一个右上角菜单，不写 task_id：

```csharp
        action_menu = new { desc = "更多操作", action_list = new[] { new { text = "不再提醒", key = "mute" } } },
```

运行结果（模拟接口实测）：

```
发送失败：{"errcode":40035,"errmsg":"invalid parameter, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40035"}
```

文档写明填了 action_menu 时 task_id 必填。就算补上 task_id，这张卡片也变成了「支持回调的卡片」，应用没配回调地址就不能发（官方文档写明；⚠ 真实服务器的错误码未实测）。本书不用 action_menu。

## 24.6 出错了怎么办

| errcode | 含义 | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40014 | 不合法的 access_token | token 不对 | 重新调 gettoken | ✅ 真实服务器 |
| 41001 | 缺少 access_token 参数 | 地址里没有 token | 检查地址 | ✅ 真实服务器 |
| 40035 | 不合法的参数 | 漏 card_action；card_type 拼错；main_title.title 和 sub_title_text 都没填；card_action.type 是 1 却没写 url；action_menu 没有 task_id | 对照 24.2 的必填项 | 模拟接口（⚠ 错误码是模拟接口定的，真实服务器未实测） |
| 40008 | 不合法的 msgtype 参数 | msgtype 写成 `templatecard` | 写 `template_card` | 模拟接口；⚠ 真实服务器未实测 |
| CS0826 | （编译错误）找不到隐式类型数组的最佳类型 | `new[]` 里的匿名对象字段不同 | `new object[]` 或 JsonArray | ✅ 编译器实测 |
| 无报错 | 卡片显示不全或不显示 | 客户端低于 3.1.6，或用微工作台 | 提醒员工升级；重要通知改用文本卡片 | ⚠ 未实机验证 |
| 无报错 | 列表只显示了 6 项、链接只有 3 个 | 超过官方的列表长度 | 列表 ≤ 6、jump_list ≤ 3 | ⚠ 超过时的行为未实测，模拟接口不检查 |

错误码的含义依据官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)（内容已转述）。

---

## 🧱 类比

模板卡片像**公司统一印制的审批结果通知单**：

| 通知单 | 模板卡片 |
|---|---|
| 行政部印好的格式：抬头、金额栏、审批意见栏、明细表 | card_type 选定的版式 |
| 你只往格子里填字，不能自己画表格 | 只能往 main_title、emphasis_content 等字段里填内容 |
| 金额栏的字印得特别大 | emphasis_content |
| 明细表最多 6 行 | horizontal_content_list 最多 6 项 |
| 单子右下角印着「详见 OA 第几号」 | card_action，点卡片跳过去 |
| 有「签字回执」联的那种单子，要有人收回执 | 按钮交互型等卡片，要回调地址 |

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 列表加了一项链接，编译报 CS0826 | `new[]` 里的匿名对象字段不同 | `new object[]`，或者用 JsonArray |
| 字段名和其他项一样，只是顺序不同，也报 CS0826（实测） | 顺序不同也是不同的匿名类型 | 每项按同样的顺序写，或者用 `new object[]` |
| 想让卡片上有「同意」「驳回」两个按钮 | 文本通知型没有按钮；按钮交互型要回调地址 | 文本通知型配 jump_list 跳到 OA 审批页；真要按钮见附录 D |
| 卡片上的文字被截断 | 各字段都有建议字数（标题 36、关键数据 14 个字等） | 关键数据只放数字和单位，说明放 desc |
| 写了 `safe = 1` 想保密 | 模板卡片没有 safe 参数 | 敏感内容不要放在卡片上，卡片只放提示，详情放在要登录的 OA 页面 |
| 卡片的文字里有全角空格，请求里出现 `\u3000` | `UnsafeRelaxedJsonEscaping` 也会转义全角空格（第 23 章踩坑） | 用普通空格或逗号 |

## 🎯 动手练习

### 练习 1：合同到期提醒卡片

给张三发一张合同到期提醒：合同 HT-2026-0158，客户「示例客户有限公司」，2026-12-31 到期。

1. 关键数据显示「还剩 N 天」，N 由到期日减今天算出；
2. 剩 7 天以内，来源文字用红色（desc_color 2），否则黑色；
3. 列表放客户、到期日、负责人；底部两个跳转链接：「查看合同」「发起续签」；
4. 「今天」可以从命令行参数传入，方便测试。

**验收标准**：

- `dotnet run -- 2026-12-26` 输出 `已提醒张三：HT-2026-0158 还剩 5 天`；
- 模拟接口收到的请求里 `"desc_color":2`，`jump_list` 有两项。

### 练习 2：列表按数据生成

报销单的列表数据是一组「标题、文字、链接」，链接可能为空。写一个程序，用 `JsonArray` 生成 horizontal_content_list：有链接的项加 `type = 1` 和 `url`，没有链接的项只有 `keyname` 和 `value`；超过 6 项就提示并结束。

**验收标准**：

- 模拟接口收到的列表里，没有链接的项**没有** `type` 和 `url` 字段（不是 null）；
- 程序其余部分仍用匿名对象。

卡住了看文末参考答案。

## 📌 一句话总结

文本通知型卡片按块填字段，card_action 必填；字段不同的数组用 object[]。

## 下一章

文本通知型只有文字。第 25 章 [模板卡片二：图文展示型](ch25-card-news-notice.md) 在卡片上加一张大图或左图右文，适合新品、活动通知，并对比文本卡片、图文消息、模板卡片怎样选。

---

<!-- 以下是参考答案，先自己动手 -->


































## 参考答案

### 练习 1 参考答案

思路：`(expire - today).Days` 得到相差的整天数（`TimeSpan.Days`）。颜色用条件运算符 `days <= 7 ? 2 : 1` 直接写在匿名对象里。jump_list 的两项字段相同（type、title、url），`new[]` 可以推断；第一项的 `url` 是 `url = url` 的简写。「今天」从 `args[0]` 读，不传时用 `DateTime.Today`，这样测试时不用改系统日期。

```csharp
// Ch24Demo\Program.cs（练习 1：合同到期提醒卡片，关键数据是「还剩几天」）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

// 合同数据。实际工作中从合同表查出来（第 14 章）
string contractNo = "HT-2026-0158";
string customer = "示例客户有限公司";
DateTime expire = new DateTime(2026, 12, 31);
DateTime today = args.Length > 0 ? DateTime.Parse(args[0]) : DateTime.Today;   // 可以在命令行指定「今天」来测试
int days = (expire - today).Days;
string url = $"https://oa.example.com/contract/view?no={contractNo}";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "zhangsan",
    msgtype = "template_card",
    agentid = agentId,
    template_card = new
    {
        card_type = "text_notice",
        // 剩 7 天以内来源文字用红色（2），否则黑色（1）
        source = new { desc = "合同管理", desc_color = days <= 7 ? 2 : 1 },
        main_title = new { title = "合同即将到期", desc = $"{contractNo}，{customer}" },
        emphasis_content = new { title = $"{days} 天", desc = $"距到期（{expire:yyyy-MM-dd}）" },
        horizontal_content_list = new[]
        {
            new { keyname = "客户", value = customer },
            new { keyname = "到期日", value = $"{expire:yyyy-MM-dd}" },
            new { keyname = "负责人", value = "张三" },
        },
        jump_list = new[]
        {
            new { type = 1, title = "查看合同", url },
            new { type = 1, title = "发起续签", url = $"https://oa.example.com/contract/renew?no={contractNo}" },
        },
        card_action = new { type = 1, url },
    },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已提醒张三：{contractNo} 还剩 {days} 天，msgid：{result["msgid"]}");
```

模拟接口实测输出（`dotnet run -- 2026-12-26`）：

```
已提醒张三：HT-2026-0158 还剩 5 天，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口收到的请求（`SHOWMOCK=1` 实测）：

```
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"zhangsan","msgtype":"template_card","agentid":1000002,"template_card":{"card_type":"text_notice","source":{"desc":"合同管理","desc_color":2},"main_title":{"title":"合同即将到期","desc":"HT-2026-0158，示例客户有限公司"},"emphasis_content":{"title":"5 天","desc":"距到期（2026-12-31）"},"horizontal_content_list":[{"keyname":"客户","value":"示例客户有限公司"},{"keyname":"到期日","value":"2026-12-31"},{"keyname":"负责人","value":"张三"}],"jump_list":[{"type":1,"title":"查看合同","url":"https://oa.example.com/contract/view?no=HT-2026-0158"},{"type":1,"title":"发起续签","url":"https://oa.example.com/contract/renew?no=HT-2026-0158"}],"card_action":{"type":1,"url":"https://oa.example.com/contract/view?no=HT-2026-0158"}}}
[收到] zhangsan 张三  template_card  合同即将到期
```

`args.Length > 0 ? DateTime.Parse(args[0]) : DateTime.Today` 里，`DateTime.Parse` 按当前区域设置解析，`2026-12-26` 这种格式在中文 Windows 上能正确解析。

### 练习 2 参考答案

思路：先用 `JsonArray` 把列表拼好，再把它当作匿名对象的一个属性值放进去：`horizontal_content_list = list`。`System.Text.Json` 序列化匿名对象时遇到 `JsonArray`，原样写出它的内容。这样只有「字段要按条件变」的那一块用 JsonNode，其余仍是好读的匿名对象。

```csharp
// Ch24Demo\Program.cs（练习 2：horizontal_content_list 按数据生成，有链接的项才加 type 和 url）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

// 每行：标题、文字、链接（没有链接写 null）。实际工作中是查询结果
var rows = new (string Key, string Value, string? Url)[]
{
    ("申请人", "李四", null),
    ("费用类型", "差旅费", null),
    ("报销单", "点击查看", "https://oa.example.com/expense/view?no=BX-2026-1216-007"),
    ("发票", "3 张", "https://oa.example.com/expense/invoice?no=BX-2026-1216-007"),
};
if (rows.Length > 6) { Console.WriteLine("horizontal_content_list 最多 6 项"); return; }

// 用 JsonArray 一项一项加：字段可以按条件增减，不受匿名类型的限制
var list = new JsonArray();
foreach (var (key, value, url) in rows)
{
    var item = new JsonObject { ["keyname"] = key, ["value"] = value };
    if (url != null) { item["type"] = 1; item["url"] = url; }
    list.Add(item);
}

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 其余部分仍用匿名对象，只有列表这一个字段是 JsonArray，两种写法可以混用
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "lisi",
    msgtype = "template_card",
    agentid = agentId,
    template_card = new
    {
        card_type = "text_notice",
        main_title = new { title = "报销审批通过", desc = "单号 BX-2026-1216-007" },
        horizontal_content_list = list,
        card_action = new { type = 1, url = "https://oa.example.com/expense/view?no=BX-2026-1216-007" },
    },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送（列表 {list.Count} 项），msgid：{result["msgid"]}");
```

模拟接口实测输出：

```
已发送（列表 4 项），msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口收到的请求（`SHOWMOCK=1` 实测）：

```
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"lisi","msgtype":"template_card","agentid":1000002,"template_card":{"card_type":"text_notice","main_title":{"title":"报销审批通过","desc":"单号 BX-2026-1216-007"},"horizontal_content_list":[{"keyname":"申请人","value":"李四"},{"keyname":"费用类型","value":"差旅费"},{"keyname":"报销单","value":"点击查看","type":1,"url":"https://oa.example.com/expense/view?no=BX-2026-1216-007"},{"keyname":"发票","value":"3 张","type":1,"url":"https://oa.example.com/expense/invoice?no=BX-2026-1216-007"}],"card_action":{"type":1,"url":"https://oa.example.com/expense/view?no=BX-2026-1216-007"}}}
[收到] lisi 李四  template_card  报销审批通过
```

前两项只有 keyname 和 value。后两项的 `type` 排在 `value` 后面，因为它是后加的；JSON 对象里字段的顺序不影响含义。
