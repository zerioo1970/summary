# 第 25 章 模板卡片二：图文展示型

> 返回 [目录](../README.md)

## 这一章解决什么问题

第 24 章的文本通知型卡片只有文字。新品上市、客户活动这类通知，一张图比几行字更能让人点进去看。第 18 章的 news 能放图，但它只有标题和描述，放不下「建议零售价」「产品经理」这样的明细。

图文展示型模板卡片（card_type `news_notice`）把两者合在一起：上面一张大图（或左图右文），下面是垂直排列的几段说明、键值列表和跳转链接。这一章给销售部发一张「US-300 新品上市」卡片，最后对比文本卡片、图文消息、模板卡片怎样选。

## 开始之前

- 前面几章你已经会了：
  - 第 24 章：模板卡片的结构、card_action 必填、数组里的匿名对象；
  - 第 18 章：图片网址要能从手机打开。
- 不需要上传文件：图文展示型的图片都用网址。准备一张放在公网上的 JPG 或 PNG，宽高比在 1.3 到 2.25 之间（例如 900×450）。示例代码里的 `https://www.example.com/images/…` 要换成你自己的图片地址。
- 本章预计用时：45 分钟。

本章的新概念有两个：**大图 `card_image`（宽高比 aspect_ratio）**、**左图右文 `image_text_area`**。`vertical_content_list` 的写法和第 24 章的列表一样。

---

## 25.1 图文展示型是什么

**白话定义**：图文展示型卡片是带图片的模板卡片。和文本通知型相比，多了图片和垂直内容列表，少了关键数据（emphasis_content）和二级文本（sub_title_text）。

![图文展示型卡片：两种放图片的方式](images/ch25-01-图文展示型两种图片.png)

示意图，按官方文档的字段说明绘制，实际界面以企业微信为准（⚠ 未实机验证）。

**用在什么场景**：

| 场景 | 卡片上放什么 |
|---|---|
| 新品上市 | 产品大图，垂直内容写卖点，列表写价格、负责人 |
| 客户活动、培训报名 | 活动海报，垂直内容写时间、地点、名额（练习 1） |
| 内部宣传、表彰 | 照片，引用区写一段话 |
| 一篇文章的推荐 | 左图右文：缩略图 + 标题 + 摘要 |

**什么时候不该用**：

| 情况 | 更合适的做法 |
|---|---|
| 最重要的是一个数字（金额、天数） | 文本通知型（第 24 章），有 emphasis_content |
| 没有合适的图 | 文本通知型。图文展示型的图片两种必选一种 |
| 图片只在内网 | 手机打不开就是一块空白（⚠ 显示效果未实机验证）。放到公网，或者改用 mpnews 上传封面（第 23 章） |
| 一次推荐好几篇文章 | news 或 mpnews，一次 1–8 篇（第 18、23 章） |
| 要员工点按钮反馈 | 需要回调地址，见附录 D |

## 25.2 原始格式

### 请求

```
POST https://qyapi.weixin.qq.com/cgi-bin/message/send?access_token=ACCESS_TOKEN
```

本章第 1 步实际发出的请求体（整理了缩进）：

```json
{
  "toparty": "2",
  "msgtype": "template_card",
  "agentid": 1000002,
  "template_card": {
    "card_type": "news_notice",
    "source": { "desc": "产品中心", "desc_color": 1 },
    "main_title": { "title": "新品上市：US-300 便携超声", "desc": "2027 年 1 月 5 日起接受订货" },
    "card_image": { "url": "https://www.example.com/images/us-300-banner.jpg", "aspect_ratio": 2 },
    "vertical_content_list": [
      { "title": "整机 2.8 公斤", "desc": "单手可提，适合床旁和上门检查。" },
      { "title": "续航 4 小时", "desc": "内置电池，停电也能完成一上午的检查。" }
    ],
    "horizontal_content_list": [
      { "keyname": "建议零售价", "value": "128,000 元" },
      { "keyname": "产品经理", "value": "王五" }
    ],
    "jump_list": [
      { "type": 1, "title": "产品资料下载", "url": "https://www.example.com/products/us-300/docs" }
    ],
    "card_action": { "type": 1, "url": "https://www.example.com/products/us-300" }
  }
}
```

### 比文本通知型多的字段

| 字段 | 必填 | 说明 |
|---|---|---|
| card_type | 是 | 写 `news_notice` |
| main_title.title | **是** | 一级标题，建议不超过 36 个字。文本通知型可以不填，图文展示型必填 |
| card_image.url | card_image 和 image_text_area 必填一个 | 大图的网址 |
| card_image.aspect_ratio | 否 | 宽高比，要大于 1.3、小于 2.25，不填默认 1.3 |
| image_text_area.image_url | 同上 | 左图右文的图片网址，必填 |
| image_text_area.title、desc | 否 | 右边的标题和描述 |
| image_text_area.type | 否 | 0 或不填：不可点；1 跳网址（填 `url`）；2 跳小程序 |
| vertical_content_list | 否 | 垂直内容，最多 4 项：`title` 必填（建议不超过 38 个字），`desc` 可选（建议不超过 160 个字） |

和文本通知型相同的字段：source、quote_area、horizontal_content_list（最多 6 项）、jump_list（最多 3 个）、card_action（必填），写法见第 24 章 24.2。文本通知型有、图文展示型**没有**的：emphasis_content、sub_title_text。action_menu 两种都有，填了就需要回调地址，本书不用。

关于 aspect_ratio，文档的说法有两处要注意（内容已转述）：

| 要点 | 说明 |
|---|---|
| 「大于 1.3」又「默认 1.3」 | 默认值本身不在「大于 1.3」的范围里。本书理解为 1.3 可以用，练习 2 允许等于 1.3（⚠ 未核实） |
| 上限 2.25 | 第 18 章 news 建议的大图尺寸 1068×455，宽高比约 2.35，**超过了 2.25**，那张图不能原样拿来当 card_image |
| 图片实际比例和 aspect_ratio 不一致 | 显示时裁剪还是拉伸 ⚠ 未核实。按图片的真实比例填 |

返回和其他消息类型一样。格式依据官方文档 [发送应用消息](https://developer.work.weixin.qq.com/document/path/90236) 的「模板卡片消息 → 图文展示型」（内容已转述）。

用 curl 带假 token 发一张最小的图文展示型卡片（✅ 真实服务器，2026-12-17 实测）：

```
$ curl -s -X POST -H "Content-Type: application/json" -d '{"toparty":"2","msgtype":"template_card","agentid":1000002,"template_card":{"card_type":"news_notice","main_title":{"title":"t"},"card_image":{"url":"https://a.com/1.jpg","aspect_ratio":2},"card_action":{"type":1,"url":"https://a.com"}}}' "https://qyapi.weixin.qq.com/cgi-bin/message/send?access_token=FAKE"
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797467002194171903464462], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
```

## 25.3 第 1 步：发一张新品通知卡片

### 建项目

```
PS D:\wecom-msg> dotnet new console -n Ch25Demo
```

### 代码

`Program.cs` 整个替换成：

```csharp
// Ch25Demo\Program.cs（第 1 步：给销售部发一张带大图的新品通知卡片）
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

string productUrl = "https://www.example.com/products/us-300";

// ② 图文展示型：card_type 写 news_notice，比文本通知型多了 card_image、vertical_content_list
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    toparty = "2",
    msgtype = "template_card",
    agentid = agentId,
    template_card = new
    {
        card_type = "news_notice",
        source = new { desc = "产品中心", desc_color = 1 },
        main_title = new { title = "新品上市：US-300 便携超声", desc = "2027 年 1 月 5 日起接受订货" },   // 图文展示型必填
        // 图片用网址，不用上传。网址要能从手机打开；宽高比 1.3–2.25，这张图 900×450，比例 2
        card_image = new { url = "https://www.example.com/images/us-300-banner.jpg", aspect_ratio = 2.0 },
        // 卡片二级垂直内容：标题 + 一段文字，最多 4 项
        vertical_content_list = new[]
        {
            new { title = "整机 2.8 公斤", desc = "单手可提，适合床旁和上门检查。" },
            new { title = "续航 4 小时", desc = "内置电池，停电也能完成一上午的检查。" },
        },
        horizontal_content_list = new[]
        {
            new { keyname = "建议零售价", value = "128,000 元" },
            new { keyname = "产品经理", value = "王五" },
        },
        jump_list = new[] { new { type = 1, title = "产品资料下载", url = $"{productUrl}/docs" } },
        card_action = new { type = 1, url = productUrl },                 // 和文本通知型一样必填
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
PS D:\wecom-msg\Ch25Demo> dotnet run
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口收到的请求和投递日志（`SHOWMOCK=1` 实测）：

```
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"toparty":"2","msgtype":"template_card","agentid":1000002,"template_card":{"card_type":"news_notice","source":{"desc":"产品中心","desc_color":1},"main_title":{"title":"新品上市：US-300 便携超声","desc":"2027 年 1 月 5 日起接受订货"},"card_image":{"url":"https://www.example.com/images/us-300-banner.jpg","aspect_ratio":2},"vertical_content_list":[{"title":"整机 2.8 公斤","desc":"单手可提，适合床旁和上门检查。"},{"title":"续航 4 小时","desc":"内置电池，停电也能完成一上午的检查。"}],"horizontal_content_list":[{"keyname":"建议零售价","value":"128,000 元"},{"keyname":"产品经理","value":"王五"}],"jump_list":[{"type":1,"title":"产品资料下载","url":"https://www.example.com/products/us-300/docs"}],"card_action":{"type":1,"url":"https://www.example.com/products/us-300"}}}
[收到] zhangsan 张三  template_card  新品上市：US-300 便携超声
[收到] lisi 李四  template_card  新品上市：US-300 便携超声
[收到] wangwu 王五  template_card  新品上市：US-300 便携超声
[收到] zhaoliu 赵六  template_card  新品上市：US-300 便携超声
```

模拟接口不会去下载图片，所以示例里的假网址也能「发送成功」。真实服务器发送时会不会检查图片网址能否打开，⚠ 未实测；手机上图片打不开时显示什么，⚠ 未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `card_type = "news_notice"` | 图文展示型 |
| `main_title = new { title = …, desc = … }` | 图文展示型必填 title |
| `card_image = new { url = …, aspect_ratio = 2.0 }` | 大图。`2.0` 是 double，序列化出来是 `2`：JSON 里整数和小数都是数字，没有区别 |
| `vertical_content_list = new[] { new { title, desc }, … }` | 两项字段相同，`new[]` 能推断（第 24 章 24.4） |
| `desc_color = 1` | 来源文字用黑色 |
| `card_action` | 必填，和文本通知型一样 |

## 25.4 第 2 步：改用左图右文

大图占的地方大，产品介绍类的通知有时更适合「左边小图、右边一段话」。把 card_image 和 vertical_content_list 换成 image_text_area：

```csharp
// Ch25Demo\Program.cs（第 2 步：不用大图，改用左图右文 image_text_area）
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

string productUrl = "https://www.example.com/products/us-300";

var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    toparty = "2",
    msgtype = "template_card",
    agentid = agentId,
    template_card = new
    {
        card_type = "news_notice",
        source = new { desc = "产品中心", desc_color = 1 },
        main_title = new { title = "新品上市：US-300 便携超声", desc = "2027 年 1 月 5 日起接受订货" },
        // 左边一张小图，右边标题和描述。image_url 必填；type 1 表示点这一块跳到 url
        image_text_area = new
        {
            type = 1,
            url = productUrl,
            title = "US-300 便携超声",
            desc = "2.8 公斤，续航 4 小时，适合床旁和上门检查。",
            image_url = "https://www.example.com/images/us-300-thumb.jpg",
        },
        horizontal_content_list = new[]
        {
            new { keyname = "建议零售价", value = "128,000 元" },
            new { keyname = "产品经理", value = "王五" },
        },
        card_action = new { type = 1, url = productUrl },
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

模拟接口收到的请求（`SHOWMOCK=1` 实测，只看 image_text_area 部分）：

```
"image_text_area":{"type":1,"url":"https://www.example.com/products/us-300","title":"US-300 便携超声","desc":"2.8 公斤，续航 4 小时，适合床旁和上门检查。","image_url":"https://www.example.com/images/us-300-thumb.jpg"}
```

### 拆解

| 代码 | 作用 |
|---|---|
| `image_text_area = new { … }` | 一个对象，不是数组：卡片上只有一块左图右文 |
| `type = 1, url = productUrl` | 点这一块跳到产品页。不写 type 就是不可点 |
| `image_url` | 左边的图片，必填 |
| 没写 card_image | 两者必填一个，写了 image_text_area 就可以不写 card_image |

card_image 和 image_text_area 怎样选：

| | card_image 大图 | image_text_area 左图右文 |
|---|---|---|
| 图片大小 | 占满卡片宽度 | 小图 |
| 图片比例 | 1.3–2.25，要填 aspect_ratio | 文档没写（⚠ 未核实），方图比较稳妥 |
| 文字 | 另配 vertical_content_list | 自带 title、desc |
| 适合 | 海报、产品图 | 文章推荐、人物介绍 |

两个都写时卡片显示哪个，文档没写，⚠ 未核实。只写一个。

## 25.5 文本卡片、图文消息、模板卡片怎样选

第 17、18、23、24 章和本章讲了五种「卡片样子」的消息。按要放的内容选：

![文本卡片、图文消息、模板卡片怎样选](images/ch25-02-卡片类消息怎样选.png)

| 你要的 | 选 | 章 |
|---|---|---|
| 一句话 + 一个链接，所有客户端都能显示 | textcard 文本卡片 | 17 |
| 几篇文章一起推荐，正文在自己的网站 | news 图文 | 18 |
| 正文存在企业微信、要保密或仅内部分享 | mpnews 图文 | 23 |
| 一个大数字 + 几行明细，例如审批结果、到期提醒 | template_card text_notice | 24 |
| 一张图 + 几段说明 + 明细，例如新品、活动 | template_card news_notice | 本章 |
| 要员工在卡片上点按钮、投票 | 按钮交互型、投票型等，需要回调地址 | 附录 D |

```mermaid
graph TB
    A{"要员工在卡片上<br/>点按钮或投票吗"} -- 要 --> B["交互型模板卡片<br/>需要回调，见附录 D"]
    A -- 不要 --> C{"要配图吗"}
    C -- 不要 --> D{"有要放大的数字<br/>或几行明细吗"}
    D -- 有 --> E["文本通知型<br/>第 24 章"]
    D -- 没有 --> F["文本卡片<br/>第 17 章"]
    C -- 要 --> G{"一次几篇"}
    G -- 多篇 --> H["news 或 mpnews<br/>第 18、23 章"]
    G -- 一篇 --> I["图文展示型<br/>本章"]
```

还有两条横向的限制，选之前先看：

| 限制 | 影响 |
|---|---|
| 模板卡片要企业微信 3.1.6 及以上，微工作台不显示 | 员工里有人用很旧的客户端、或者在微信里用微工作台收消息时，选 textcard 或 news |
| 只有 text、image、video、file、mpnews 有 safe | 内容敏感时，卡片类只有 mpnews 能保密（第 21 章） |

## 25.6 改坏一处试试

都在第 1 步的代码上改。

### 改坏 1：没有图片

删掉这一行，也不写 image_text_area：

```csharp
        card_image = new { url = "https://www.example.com/images/us-300-banner.jpg", aspect_ratio = 2.0 },
```

运行结果（模拟接口实测）：

```
发送失败：{"errcode":40035,"errmsg":"invalid parameter, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40035"}
```

文档写明 news_notice 的 card_image 和 image_text_area 两者必填一个。模拟接口返回 40035，⚠ 真实服务器的错误码未实测。没有图就用文本通知型。

### 改坏 2：没有 main_title.title

照文本通知型的习惯，只写了 desc：

```csharp
        main_title = new { desc = "2027 年 1 月 5 日起接受订货" },
```

运行结果（模拟接口实测）：

```
发送失败：{"errcode":40035,"errmsg":"invalid parameter, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40035"}
```

文本通知型允许不填 main_title.title（只要有 sub_title_text），图文展示型不行，而且它根本没有 sub_title_text。⚠ 真实服务器的错误码未实测。

### 改坏 3：直接用 news 那张 1068×455 的图

把第 18 章 news 用的大图拿来，按真实比例填 aspect_ratio：

```csharp
        card_image = new { url = "https://www.example.com/images/us-300-banner.jpg", aspect_ratio = 2.35 },
```

运行结果（模拟接口实测）：

```
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口**不检查** aspect_ratio 的范围，照样成功。按文档 2.35 超出了 2.25 的上限，真实服务器是报错、按 2.25 处理还是忽略，⚠ 未实测。模拟接口放过的错误，真实服务器不一定放过，所以要在本地自己检查（练习 2）。

## 25.7 出错了怎么办

| errcode | 含义 | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40014 | 不合法的 access_token | token 不对 | 重新调 gettoken | ✅ 真实服务器 |
| 41001 | 缺少 access_token 参数 | 地址里没有 token | 检查地址 | ✅ 真实服务器 |
| 40035 | 不合法的参数 | 没有图片；没有 main_title.title；漏 card_action；card_type 拼错 | 对照 25.2 的必填项 | 模拟接口（⚠ 错误码是模拟接口定的，真实服务器未实测） |
| 未知 | aspect_ratio 超出 1.3–2.25 | 图片太宽或太窄 | 裁成 2:1 左右的图 | 模拟接口不检查；⚠ 真实服务器未实测 |
| 无报错 | 图片显示不出来 | 图片网址手机打不开（内网、要登录） | 放到公网 | ⚠ 未实机验证 |
| 无报错 | 垂直内容只显示了 4 项 | 超过最多 4 项 | 合并或删减 | ⚠ 超过时的行为未实测，模拟接口不检查 |
| 无报错 | 有人没收到 | 不在可见范围内 | 看 invaliduser，回到第 3 章 | 模拟接口；⚠ 真实服务器未实测 |

错误码的含义依据官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)（内容已转述）。

---

## 🧱 类比

文本通知型和图文展示型，像公司内部通知栏上的两种**固定格式的张贴单**：

| 张贴单 | 模板卡片 |
|---|---|
| 「审批结果单」：大字写金额，下面几行明细 | 文本通知型：emphasis_content + 列表 |
| 「活动海报单」：上半张贴照片，下半张写时间地点 | 图文展示型：card_image + vertical_content_list |
| 海报框是固定比例的，太宽的照片塞不进去 | aspect_ratio 1.3–2.25 |
| 两种单子底部都印着「详见 OA」 | card_action 必填 |

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| news 用的 1068×455 大图拿来当 card_image | 宽高比约 2.35，超过 2.25 | 裁成 2:1 左右 |
| 图片是内网 OA 的地址，手机上看不到 | 卡片图片是手机直接去下载的 | 放公网，或用 mpnews 上传封面 |
| 从文本通知型复制代码改 card_type，报参数错误 | 图文展示型必须有图片和 main_title.title；emphasis_content、sub_title_text 不属于它 | 按 25.2 补齐必填字段，删掉不属于它的字段 |
| 模拟接口成功、真实服务器报错 | 模拟接口不检查 aspect_ratio、列表长度 | 在本地检查（练习 2） |
| 卡片里写 safe = 1 想保密 | 模板卡片没有 safe | 敏感内容用 mpnews |

## 🎯 动手练习

### 练习 1：客户答谢会报名卡片

给标签 2「管理层」发一张活动报名卡片：

1. 来源「市场部」用绿色；标题「2027 客户答谢会」，副标题「请在 12 月 25 日前报名」；
2. 一张海报大图，宽高比 1.8；
3. 引用区写总经理寄语；垂直内容三项：时间、地点、名额；
4. 底部两个跳转「立即报名」「查看议程」，点卡片也打开报名页。

**验收标准**：

- 模拟接口日志里张三、王五收到；孙七在标签里但不在可见范围内，没有收到；
- 请求里 `"desc_color":3`、`vertical_content_list` 有三项、`jump_list` 有两项。

### 练习 2：发送前检查各项限制

写一个程序，在发送图文展示型卡片之前检查：main_title.title 不为空；有图片；aspect_ratio 在 1.3–2.25 之间；vertical_content_list ≤ 4 项；horizontal_content_list ≤ 6 项；jump_list ≤ 3 项。有问题时把**所有**问题一次列出来，不发送。

**验收标准**：

- 数据合格时输出「检查通过，已发送」；
- 把 aspect_ratio 改成 2.35、垂直内容加到 5 项，输出两条问题，模拟接口一个请求也没收到。

卡住了看文末参考答案。

## 📌 一句话总结

图文展示型必须有图和标题：大图比例 1.3–2.25，或改用左图右文。

## 下一章

各种消息类型讲完了。第 26 章 [防止重复发送](ch26-duplicate-check.md) 进入发送控制：定时任务重跑、网络超时后重发时，怎样用 `enable_duplicate_check` 让员工不收到两条一样的消息。

---

<!-- 以下是参考答案，先自己动手 -->


































## 参考答案

### 练习 1 参考答案

思路：在第 1 步的基础上加 quote_area，垂直内容三项、跳转两项，每个数组里的元素字段都相同，`new[]` 可以推断。totag 写 `"2"`。

```csharp
// Ch25Demo\Program.cs（练习 1：客户答谢会报名通知，大图 + 三项垂直内容 + 引用区 + 两个跳转）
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

string signUrl = "https://oa.example.com/event/2027-thanks/signup";

var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    totag = "2",                   // 标签「管理层」：张三、王五、孙七（孙七不在可见范围内，第 11 章）
    msgtype = "template_card",
    agentid = agentId,
    template_card = new
    {
        card_type = "news_notice",
        source = new { desc = "市场部", desc_color = 3 },                // 3 绿色
        main_title = new { title = "2027 客户答谢会", desc = "请在 12 月 25 日前报名" },
        card_image = new { url = "https://www.example.com/images/thanks-2027.jpg", aspect_ratio = 1.8 },
        quote_area = new { title = "总经理寄语", quote_text = "感谢每一位客户经理一年的付出。" },
        vertical_content_list = new[]
        {
            new { title = "时间", desc = "2027 年 1 月 8 日 14:00–17:30" },
            new { title = "地点", desc = "公司 3 楼多功能厅" },
            new { title = "名额", desc = "每位客户经理可邀请 2 位客户" },
        },
        jump_list = new[]
        {
            new { type = 1, title = "立即报名", url = signUrl },
            new { type = 1, title = "查看议程", url = "https://oa.example.com/event/2027-thanks/agenda" },
        },
        card_action = new { type = 1, url = signUrl },
    },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
```

模拟接口实测输出：

```
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口日志（`SHOWMOCK=1` 实测）：

```
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"totag":"2","msgtype":"template_card","agentid":1000002,"template_card":{"card_type":"news_notice","source":{"desc":"市场部","desc_color":3},"main_title":{"title":"2027 客户答谢会","desc":"请在 12 月 25 日前报名"},"card_image":{"url":"https://www.example.com/images/thanks-2027.jpg","aspect_ratio":1.8},"quote_area":{"title":"总经理寄语","quote_text":"感谢每一位客户经理一年的付出。"},"vertical_content_list":[{"title":"时间","desc":"2027 年 1 月 8 日 14:00–17:30"},{"title":"地点","desc":"公司 3 楼多功能厅"},{"title":"名额","desc":"每位客户经理可邀请 2 位客户"}],"jump_list":[{"type":1,"title":"立即报名","url":"https://oa.example.com/event/2027-thanks/signup"},{"type":1,"title":"查看议程","url":"https://oa.example.com/event/2027-thanks/agenda"}],"card_action":{"type":1,"url":"https://oa.example.com/event/2027-thanks/signup"}}}
[收到] zhangsan 张三  template_card  2027 客户答谢会
[收到] wangwu 王五  template_card  2027 客户答谢会
```

程序没有输出 invaliduser：按标签发送时，标签里不在可见范围内的人既收不到，也不列进 invaliduser（模拟接口的规则，第 11 章；⚠ 真实服务器的行为未实测）。所以「标签里有几个人」不等于「几个人收到」。

### 练习 2 参考答案

思路：卡片内容先放在变量和数组里，检查完再放进匿名对象：`vertical_content_list = vertical`。问题收集到 `List<string>`，最后一起输出，改数据的人一次就能看全。检查放在取 token 之前，不合格就不产生任何请求。

```csharp
// Ch25Demo\Program.cs（练习 2：发送前在本地检查图文展示型卡片的各项限制）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

// 卡片内容：实际工作中由业务系统填，条数不固定
string mainTitle = "新品上市：US-300 便携超声";
string? imageUrl = "https://www.example.com/images/us-300-banner.jpg";
double aspectRatio = 2.0;
var vertical = new[]
{
    new { title = "整机 2.8 公斤", desc = "单手可提" },
    new { title = "续航 4 小时", desc = "内置电池" },
    new { title = "开机 15 秒", desc = "随开随用" },
    new { title = "保修 3 年", desc = "含探头" },
};
var horizontal = new[] { new { keyname = "建议零售价", value = "128,000 元" } };
var jumps = new[] { new { type = 1, title = "产品资料", url = "https://www.example.com/products/us-300/docs" } };

// ⓪ 把所有问题一次列出来，而不是遇到第一个就停：改的人一次就能改完
var problems = new List<string>();
if (string.IsNullOrWhiteSpace(mainTitle)) problems.Add("main_title.title 必填");
if (imageUrl == null) problems.Add("card_image 和 image_text_area 必须填一个");
// 文档：宽高比要大于 1.3、小于 2.25，不填默认 1.3。这里允许等于 1.3（默认值本身）
if (aspectRatio < 1.3 || aspectRatio >= 2.25) problems.Add($"aspect_ratio 是 {aspectRatio}，要在 1.3–2.25 之间");
if (vertical.Length > 4) problems.Add($"vertical_content_list 有 {vertical.Length} 项，最多 4 项");
if (horizontal.Length > 6) problems.Add($"horizontal_content_list 有 {horizontal.Length} 项，最多 6 项");
if (jumps.Length > 3) problems.Add($"jump_list 有 {jumps.Length} 项，最多 3 项");
if (problems.Count > 0)
{
    Console.WriteLine("卡片不符合限制，没有发送：");
    foreach (var p in problems) Console.WriteLine($"  - {p}");
    return;
}

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    toparty = "2",
    msgtype = "template_card",
    agentid = agentId,
    template_card = new
    {
        card_type = "news_notice",
        main_title = new { title = mainTitle },
        card_image = new { url = imageUrl, aspect_ratio = aspectRatio },
        vertical_content_list = vertical,          // 检查过的数组直接放进去
        horizontal_content_list = horizontal,
        jump_list = jumps,
        card_action = new { type = 1, url = "https://www.example.com/products/us-300" },
    },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"检查通过，已发送（垂直内容 {vertical.Length} 项），msgid：{result["msgid"]}");
```

模拟接口实测输出（数据合格）：

```
检查通过，已发送（垂直内容 4 项），msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

把 `aspectRatio` 改成 2.35、在 vertical 里再加一项 `new { title = "培训 2 次", desc = "上门教学" },` 后实测：

```
卡片不符合限制，没有发送：
  - aspect_ratio 是 2.35，要在 1.3–2.25 之间
  - vertical_content_list 有 5 项，最多 4 项
```

模拟接口日志是空的。`string? imageUrl` 声明成可空，是为了让「没有图片」这条检查有意义：实际工作中图片地址来自数据库，可能是 NULL。
