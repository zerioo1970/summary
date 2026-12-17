# 第 10 章 发给一个部门

> 返回 [目录](../README.md)

## 这一章解决什么问题

第 9 章用 touser 列出一串账号。如果要通知的正好是「销售部全体」，一个个列账号有两个麻烦：一是要先查出销售部有哪些人；二是人员调动以后，名单要跟着改，忘了改就漏人、多人。

`toparty` 字段直接写**部门 ID**，服务器自己去找这个部门有哪些人。这一章讲：部门 ID 在哪里查，发给销售部时下级部门华东区的人会不会收到，touser 和 toparty 同时写时接收人怎样算，部门写错时返回什么。

## 开始之前

- 前面几章你已经会了：
  - 第 3 章：可见范围是销售部（含华东区），孙七在根部门、不在范围内；
  - 第 8 章：`message/send` 的请求体和返回字段；
  - 第 9 章：多个值用 `|` 分隔。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。不需要 SQL Server。
- 需要能登录企业微信管理后台，查部门 ID（⚠ 后台界面未实机验证）。
- 本章预计用时：45 分钟。

本章的新概念有两个：**`toparty`**、**部门 ID**。

---

## 10.1 发给部门能做什么

**白话定义**：`toparty` 写一个或几个部门 ID（`|` 分隔），服务器把消息发给这些部门里、在应用可见范围内的成员。程序不需要知道部门里具体有谁。

**用在什么场景**：

| 场景 | 为什么用部门 |
|---|---|
| 「销售部本周五开月度总结会」 | 通知对象就是一个部门的全体 |
| 每月给财务部推送报表 | 财务部换了人，程序不用改 |
| 分公司各自的通知 | 每个分公司是一个部门，各发各的 |

**什么时候不该用**：

| 情况 | 更合适的做法 |
|---|---|
| 只发给部门里的一部分人（比如只发给经理） | 用标签（第 11 章）或名单（第 9 章） |
| 接收人跨好几个部门、但不是这些部门的全部人 | 用标签（第 11 章） |
| 想「发给销售部，但不发给某某」 | 接口没有排除写法，接收人只能越加越多。改用名单 |
| 想发给全公司，写了根部门 | 根部门不一定在可见范围内（10.7 改坏 2）；真要发全员用 `@all`（第 12 章） |

## 10.2 部门 ID 在哪里查

部门 ID 是通讯录里每个部门的数字编号，根部门固定是 `1`（⚠ 官方文档在别的接口里提到根部门 ID 为 1，本书示例企业按此设定，你的企业以后台显示为准）。本书示例企业的部门：

| 部门 ID | 部门 | 上级 |
|---|---|---|
| 1 | 示例科技有限公司（根部门） | 无 |
| 2 | 销售部 | 1 |
| 3 | 华东区 | 2（销售部的下级部门） |

在管理后台查：

![管理后台：在通讯录的部门树里查部门 ID](images/ch10-01-后台查看部门ID.png)

| 步骤 | 操作 |
|---|---|
| 1 | 登录管理后台，进入「通讯录」 |
| 2 | 左边是部门树，鼠标移到部门名称上，点右边的「⋯」 |
| 3 | 弹出的菜单里显示「部门 ID」 |

⚠ 后台界面未实机验证，菜单的具体位置以你看到的为准。程序里也可以调通讯录接口「获取部门列表」（`department/list`）查出全部部门 ID，本书不展开。

部门 ID 和部门名称的关系，和数据库里「主键」和「名称列」一样：名称可以改、可以重名，ID 不变。所以程序里存部门 ID，不存部门名称（10.7 改坏 3）。

## 10.3 原理：发给部门时，服务器怎样算接收人

![toparty = "2"：谁收到](images/ch10-02-发给销售部谁收到.png)

服务器拿到 `toparty = "2"` 后做两件事：

| 步骤 | 做什么 |
|---|---|
| 1 | 检查部门 2 存不存在、在不在应用的可见范围内。不合格的部门 ID 列进 `invalidparty` |
| 2 | 找出部门 2 里的成员，只发给其中在可见范围内的人 |

**下级部门的成员会不会收到**：官方文档 [发送应用消息](https://developer.work.weixin.qq.com/document/path/90236) 只写了 toparty 是「部门 ID 列表」，**没有写包不包含下级部门**。我在官方文档和开发者社区里搜索过，没有找到可靠的说法。模拟接口按**包含下级部门**处理，所以发给销售部时，华东区的王五、赵六也收到了。

> ⚠ 未核实：发给一个部门时，下级部门的成员是否收到。理由是管理后台设置可见范围时也是按「整个部门」选的，但这只是推断。用真实企业测试的方法：建一个只有一名成员的下级部门，给它的上级部门发一条消息，看这名成员能不能收到。你的业务如果依赖这一点（例如「发给销售部」必须包括各个区），**上线前一定要实测**；保险的写法是把下级部门的 ID 也写进去：`toparty = "2|3"`。

整个过程：

```mermaid
graph TB
    A["请求：toparty = 2"] --> B{"部门 2 存在<br/>并且在可见范围内？"}
    B -- 不是 --> C["列进 invalidparty"]
    B -- 是 --> D["找出部门 2 的成员<br/>下级部门是否包含 ⚠ 未核实"]
    D --> E["只留下在可见范围内的人"]
    E --> F["和 touser、totag 选中的人合并<br/>每人投递一条"]
    C --> G{"合并后一个人都没有？"}
    F --> G
    G -- 是 --> H["errcode 81013"]
    G -- 不是 --> I["errcode 0，返回 msgid"]
```

## 10.4 接口原始格式：本章用到的部分

地址和第 8 章相同：

```
POST https://qyapi.weixin.qq.com/cgi-bin/message/send?access_token=ACCESS_TOKEN
```

```json
{
  "toparty": "2",
  "msgtype": "text",
  "agentid": 1000002,
  "text": { "content": "本周五下午 4 点销售部月度总结会，请准时参加。" }
}
```

| 参数 | 说明 |
|---|---|
| toparty | 部门 ID 列表，多个用 `\|` 分隔，**最多 100 个**。当 touser 是 `@all` 时忽略这个参数 |
| touser | 可以和 toparty 同时写（10.6 节） |
| 其他参数 | 和第 8 章 8.3 节相同 |

| 返回字段 | 说明 |
|---|---|
| invalidparty | 无效的部门 ID，`\|` 分隔 |

相关错误码（全局错误码）：

| errcode | 含义 |
|---|---|
| 82002 | 不合法的 PartyID 列表长度：发消息时单次不能超过 100 个部门 |
| 81013 | UserID、部门ID、标签ID 全部非法或无权限 |
| 60011 | 指定的成员/部门/标签参数无权限。⚠ 发消息时会不会返回它，官方文档没写，未实测 |

官方文档示例里 toparty 是字符串（`"PartyID1|PartyID2"`），本书一律写字符串。格式依据官方文档 [发送应用消息](https://developer.work.weixin.qq.com/document/path/90236)、[全局错误码](https://developer.work.weixin.qq.com/document/path/90313)，内容已转述。

用上面的请求体和假 token 调一次真实服务器，返回 40014；去掉 access_token 返回 41001（✅ 真实服务器，2026-12-16 实测）：

```
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797465281609113173377107], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
{"errcode":41001,"errmsg":"access_token missing, hint: [1797465281160664049550065], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=41001"}
```

## 10.5 第 1 步：发给销售部

### 建项目

```
PS D:\wecom-msg> dotnet new console -n Ch10Demo
PS D:\wecom-msg> cd Ch10Demo
```

### 代码

`Program.cs` 整个替换成下面的代码，`toparty` 换成你企业里一个在可见范围内的部门 ID：

```csharp
// Ch10Demo\Program.cs（第 1 步：发给销售部）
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

// ② 发消息：toparty 写部门 ID（数字），写成字符串；不写 touser
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    toparty = "2",
    msgtype = "text",
    agentid = agentId,
    text = new { content = "本周五下午 4 点销售部月度总结会，请准时参加。" },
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
PS D:\wecom-msg\Ch10Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口收到的请求和投递日志（`SHOWMOCK=1`）：

```
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"toparty":"2","msgtype":"text","agentid":1000002,"text":{"content":"本周五下午 4 点销售部月度总结会，请准时参加。"}}
[收到] zhangsan 张三  text  本周五下午 4 点销售部月度总结会，请准时参加。
[收到] lisi 李四  text  本周五下午 4 点销售部月度总结会，请准时参加。
[收到] wangwu 王五  text  本周五下午 4 点销售部月度总结会，请准时参加。
[收到] zhaoliu 赵六  text  本周五下午 4 点销售部月度总结会，请准时参加。
```

张三、李四在销售部；王五、赵六在下级部门华东区，按模拟接口「包含下级部门」的规则也收到了（⚠ 真实服务器未核实，见 10.3）。孙七在根部门，不在销售部，没收到。

**注意返回里没有接收人名单**。发给部门时，程序只知道「发出去了」，不知道具体发给了谁、几个人。要知道名单，只能另外调通讯录接口查部门成员。这和 touser 不一样：touser 的名单是你自己给的。

⚠ 真实企业的成功输出和手机上的显示效果未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `toparty = "2"` | 部门 ID 写成字符串，和官方示例一致。多个部门写 `"2\|3"` |
| 没写 touser | touser、toparty、totag 至少写一个，这里只写 toparty |
| ③ 判断结果不变 | 部门写错时看 `invalidparty`，第 8 章的循环已经包含了它 |

## 10.6 第 2 步：touser 和 toparty 同时写

三个接收人字段可以同时写。官方文档说的是「touser、toparty、totag 不能同时为空」，没有说不能同时写。同时写时，接收人是**几种方式选中的人合在一起**（并集）。

![touser 和 toparty 同时写：合在一起，重复的只算一次](images/ch10-03-touser和toparty合在一起.png)

场景：华东区的回款情况要报给销售经理张三。消息发给华东区全体，同时抄送张三；王五是华东区的区域经理，名单里也写了他。

`Program.cs` 整个替换成：

```csharp
// Ch10Demo\Program.cs（第 2 步：touser 和 toparty 同时写）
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

// ② 发消息：touser 和 toparty 同时写，接收人是两者合在一起的全部人。
//    王五既在 touser 里，又在华东区（部门 3）里
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "zhangsan|wangwu",
    toparty = "3",
    msgtype = "text",
    agentid = agentId,
    text = new { content = "华东区本月回款情况请于周五前报给张三。" },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
```

### 运行结果（模拟接口实测）

```
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

投递日志（`SHOWMOCK=1`）：

```
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"zhangsan|wangwu","toparty":"3","msgtype":"text","agentid":1000002,"text":{"content":"华东区本月回款情况请于周五前报给张三。"}}
[收到] zhangsan 张三  text  华东区本月回款情况请于周五前报给张三。
[收到] wangwu 王五  text  华东区本月回款情况请于周五前报给张三。
[收到] zhaoliu 赵六  text  华东区本月回款情况请于周五前报给张三。
```

| 现象 | 说明 |
|---|---|
| 张三收到 | 他在 touser 里，虽然不在华东区 |
| 王五只收到一条 | 他在 touser 里，又在华东区。⚠ 「同一个人只收一条」是模拟接口的规则，官方文档没写，未核实 |
| 一次请求，一个 msgid | 撤回时一次就能撤回全部接收人的这条消息（第 28 章） |

⚠ 王五被两种方式同时选中，在每天人次上限里算一次还是两次，官方文档没写，未核实。

用 SQL 对照：接收人就是 `SELECT UserId FROM 名单 UNION SELECT UserId FROM 部门成员`。`UNION` 去掉重复（模拟接口的处理方式）；如果真实服务器不去重，就相当于 `UNION ALL`，王五会收到两条。没有实测前，**不要故意让一个人被重复选中**。

## 10.7 改坏一处试试

下面每一处都在第 1 步的程序上改。

### 改坏 1：部门 ID 不存在

企业里没有部门 99，和销售部一起写：

```csharp
    toparty = "2|99",
```

运行结果（模拟接口实测）：

```
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
  invalidparty：99
```

销售部的 4 人照常收到，99 列进 invalidparty。和 invaliduser 一样：**部分无效时发送照常执行**，errcode 还是 0，只有看了 invalidparty 才知道有一个部门没发到。如果只写 `"99"`，就是全部无效，返回 81013，和第 8 章改坏 4 一样。

部门被删除、合并以后，程序里存的旧部门 ID 就会变成这种情况。

### 改坏 2：部门不在可见范围内

想发给全公司，写了根部门 1：

```csharp
    toparty = "1",
```

运行结果（模拟接口实测）：

```
发送失败：{"errcode":81013,"errmsg":"user & party & tag all invalid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=81013"}
```

「通知助手」的可见范围是销售部，根部门不在范围内，所以部门 1 无效，一个接收人都没有，81013。写成 `"2|1"` 时，销售部的 4 人收到，返回 `invalidparty：1`（模拟接口实测）。

> ⚠ 这是模拟接口的规则：部门不在可见范围内就算无效，**哪怕它的下级部门在范围内**（根部门 1 包含销售部，模拟接口也不发给销售部的人）。用 `MOCK_VISIBLE=party=3` 把可见范围缩小到华东区，再发给销售部，模拟接口同样返回 81013。真实服务器是「整个部门算无效」，还是「只发给部门里在范围内的人」，官方文档没写，未实测。

不管真实服务器怎样处理，结论一样：**发给根部门不等于发给全公司**。谁能收到由可见范围决定（第 3 章）。

### 改坏 3：写成部门名称

```csharp
    toparty = "销售部",
```

运行结果（模拟接口实测）：

```
发送失败：{"errcode":81013,"errmsg":"user & party & tag all invalid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=81013"}
```

toparty 只认部门 ID。「销售部」不是一个合法的部门 ID，列为无效；这里只有它一个，所以 81013。⚠ 真实服务器对非数字的部门 ID 返回什么（81013、invalidparty，还是 40035 之类的参数错误）未实测。

## 10.8 出错了怎么办

| errcode / 现象 | 含义 | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 0，invalidparty 不为空 | 部分部门无效 | 部门已删除；部门不在可见范围 | 后台核对部门 ID 和可见范围 | 模拟接口；⚠ 真实服务器未实测 |
| 81013 | 接收人全部无效 | 唯一的部门 ID 写错、写成名称、不在可见范围 | 同上 | 模拟接口；⚠ 真实服务器未实测 |
| 82002 | 部门个数超过 100 | toparty 写了 100 个以上部门 | 分批，或者改发上级部门（⚠ 先确认下级部门是否包含） | ⚠ 未实测 |
| 82001 | 接收人全部为空 | toparty 是空字符串，touser、totag 也没写 | 发送前检查 | 模拟接口；⚠ 真实服务器未实测 |
| 0，下级部门的人说没收到 | 无 | 真实服务器可能不包含下级部门（⚠ 未核实） | toparty 里把下级部门也写上 | ⚠ 未实测 |
| 40014 / 41001 | token 不对 / 缺少 token | 同第 8 章 | 重新取 token | ✅ 真实服务器 |

---

## 🧱 类比

toparty 很像公司前台的**按部门分发**：

| 前台按部门分发 | toparty |
|---|---|
| 信封上写「销售部全体」，前台按当天的部门花名册一人一份 | 服务器按发送那一刻的通讯录找部门成员 |
| 写部门编号，不写部门名称，因为名称会改 | 只认部门 ID |
| 只投给前台负责的那几层楼的人 | 只发给可见范围内的人 |
| 销售部下面的华东区算不算「销售部全体」，要看公司规定 | 下级部门是否包含：⚠ 官方没写 |
| 「销售部全体，另抄送张三」，张三只拿一份 | touser + toparty 合并（⚠ 模拟接口去重） |
| 前台不告诉你这次一共发给了谁 | 返回里没有接收人名单 |

用 SQL 对照：touser 像 `WHERE UserId IN ('zhangsan','lisi')`，toparty 像 `WHERE DeptId = 2`。前者的名单固定在语句里，后者每次执行时按当时的数据算。

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 发给根部门 1，返回 81013 或 invalidparty 1 | 根部门不在应用的可见范围内 | 按可见范围选部门；发全员用 `@all`（第 12 章） |
| 华东区的人说没收到「销售部」的通知 | 真实服务器可能不包含下级部门（⚠ 未核实） | 上线前用真实企业测一次；保险写法 `toparty = "2\|3"` |
| 部门重组后，通知少发了一个部门，程序没报错 | 旧部门 ID 无效，进了 invalidparty，errcode 还是 0 | 每次都检查并记录 invalidparty |
| 写部门名称，81013 | toparty 只认部门 ID | 程序里存部门 ID |
| 同一个人收到两条（⚠ 是否会发生未核实） | touser 和 toparty 都选中了他 | 不要故意重复选中 |
| 程序写成 `toparty = 2`（数字），模拟接口照样成功 | 模拟接口两种写法都接受；官方示例是字符串，真实服务器是否接受数字 ⚠ 未实测 | 一律写字符串 |

## 🎯 动手练习

### 练习 1：发给华东区

给华东区（部门 3）发一条「华东区下周一上午 10 点开周会。」。

**验收标准**：

- 程序输出 `已发送，msgid：…`，没有 invalidparty；
- 模拟接口日志（`SHOWMOCK=1`）里只有王五、赵六两行 `[收到]`，张三、李四没有。

### 练习 2：同时发给销售部和孙七

一条会议通知要发给销售部全体，同时要请行政专员孙七准备会议室：touser 写孙七，toparty 写销售部。运行后解释返回结果。

**验收标准**：

- 写出程序输出，并说明谁收到了、谁没收到；
- 说出为什么 errcode 是 0、孙七却没收到，以及要让孙七收到该怎么办。

卡住了看文末参考答案。

## 📌 一句话总结

toparty 写部门 ID，发给部门里可见范围内的人；下级部门包不包含要实测。

## 下一章

值班人员、管理层这类人分布在好几个部门，用部门发不准。[第 11 章](ch11-send-to-tag.md)讲在后台建标签，用 totag 发给一组跨部门的人。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

```csharp
// Ch10Demo\Program.cs（练习 1：发给华东区）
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

// ② 发消息：华东区的部门 ID 是 3
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    toparty = "3",
    msgtype = "text",
    agentid = agentId,
    text = new { content = "华东区下周一上午 10 点开周会。" },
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
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

投递日志（`SHOWMOCK=1`）：

```
[收到] wangwu 王五  text  华东区下周一上午 10 点开周会。
[收到] zhaoliu 赵六  text  华东区下周一上午 10 点开周会。
```

发给下级部门只会发给这个部门里的人，不会往上发给销售部的张三、李四。

### 练习 2 参考答案

```csharp
// Ch10Demo\Program.cs（练习 2：同时发给销售部和孙七）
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

// ② 发消息：孙七在根部门，不在「通知助手」的可见范围内
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "sunqi",
    toparty = "2",
    msgtype = "text",
    agentid = agentId,
    text = new { content = "本周五下午 4 点销售部月度总结会，行政请协助准备会议室。" },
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
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
  invaliduser：sunqi
```

投递日志（`SHOWMOCK=1`）：

```
[收到] zhangsan 张三  text  本周五下午 4 点销售部月度总结会，行政请协助准备会议室。
[收到] lisi 李四  text  本周五下午 4 点销售部月度总结会，行政请协助准备会议室。
[收到] wangwu 王五  text  本周五下午 4 点销售部月度总结会，行政请协助准备会议室。
[收到] zhaoliu 赵六  text  本周五下午 4 点销售部月度总结会，行政请协助准备会议室。
```

| 问题 | 答案 |
|---|---|
| 谁收到了 | 销售部和华东区的 4 人（华东区按模拟接口「包含下级部门」的规则） |
| 谁没收到 | 孙七，列在 invaliduser 里 |
| 为什么 errcode 是 0 | 有有效的接收人（销售部的 4 人），属于「部分无效」，发送照常执行。只有一个有效接收人都没有时才是 81013 |
| 怎样让孙七收到 | 孙七不在「通知助手」的可见范围内。到管理后台把孙七（或他所在的部门、标签）加进可见范围（第 3 章），代码不用改。用模拟接口验证：`MOCK_VISIBLE="party=2;user=sunqi"` 再运行，孙七就会出现在 `[收到]` 里（见下） |

把孙七加进可见范围后再运行（模拟接口实测，`MOCK_VISIBLE="party=2;user=sunqi"`）：

```
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

```
[收到] sunqi 孙七  text  本周五下午 4 点销售部月度总结会，行政请协助准备会议室。
[收到] zhangsan 张三  text  本周五下午 4 点销售部月度总结会，行政请协助准备会议室。
[收到] lisi 李四  text  本周五下午 4 点销售部月度总结会，行政请协助准备会议室。
[收到] wangwu 王五  text  本周五下午 4 点销售部月度总结会，行政请协助准备会议室。
[收到] zhaoliu 赵六  text  本周五下午 4 点销售部月度总结会，行政请协助准备会议室。
```

invaliduser 没有了，程序一行没改。
