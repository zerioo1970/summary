# 第 11 章 发给一个标签

> 返回 [目录](../README.md)

## 这一章解决什么问题

第 10 章用 toparty 发给整个部门。但有些通知的对象不是一个部门：值班人员分散在销售部和华东区，管理层分散在三个部门。用部门发会多发，用名单发又要在程序里维护一串账号，人员一变就要改程序或改数据。

企业微信的**标签**就是为这种「跨部门的一类人」准备的：在管理后台建一个标签「值班人员」，把李四、赵六加进去，程序里 `totag = "1"` 就能发给他们。换人时管理员在后台改标签成员，程序不用动。

这一章讲标签是什么、和部门的区别、在后台怎样建、怎样用 totag 发送；标签里有人不在可见范围时会发生什么；最后给一张「部门、标签、名单怎样选」的对照表。

## 开始之前

- 前面几章你已经会了：
  - 第 3 章：可见范围是销售部（含华东区），孙七不在范围内；
  - 第 8 章：`message/send` 的请求体和返回字段；
  - 第 9、10 章：touser 写名单、toparty 写部门 ID，都用 `|` 分隔。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。不需要 SQL Server。
- 需要能登录企业微信管理后台建标签（⚠ 后台界面未实机验证）。
- 本章预计用时：45 分钟。

本章的新概念有两个：**标签**、**`totag`**。

---

## 11.1 标签是什么

**白话定义**：标签（tag，通讯录里给成员分组的名字）是管理员在通讯录里建的一个**人员分组**，可以把不同部门的成员放进同一个标签。每个标签有一个数字编号，叫标签 ID。

本书示例企业有两个标签：

| 标签 ID | 标签 | 成员 | 成员所在部门 |
|---|---|---|---|
| 1 | 值班人员 | lisi 李四、zhaoliu 赵六 | 销售部、华东区 |
| 2 | 管理层 | zhangsan 张三、wangwu 王五、sunqi 孙七 | 销售部、华东区、根部门 |

**用在什么场景**：

| 场景 | 为什么用标签 |
|---|---|
| 系统告警发给值班人员 | 值班的人来自几个部门，轮换时后台改标签就行 |
| 经营日报发给管理层 | 管理层分散在各个部门，又不是这些部门的全部人 |
| 安全员、消防员、党员这类按身份分的人 | 和组织结构无关 |

**什么时候不该用**：

| 情况 | 更合适的做法 |
|---|---|
| 通知对象正好是一个部门的全体 | 用部门（第 10 章），不用再维护一个标签 |
| 名单每次都不一样（这批到期合同的负责人） | 用 touser 写名单（第 9、14 章）。标签适合相对固定的一组人 |
| 标签里有人不在应用的可见范围内 | 这些人收不到，而且返回里看不出来（11.7 改坏 2）。先调整可见范围或标签 |

## 11.2 原理：标签和部门的区别

![部门是一棵树，标签是贴在人身上的签](images/ch11-01-标签和部门的区别.png)

| 比较 | 部门 | 标签 |
|---|---|---|
| 结构 | 一棵有上下级的树 | 平的，标签之间没有上下级 |
| 一个人 | 在一个部门（也可以同时在几个部门） | 可以同时有很多个标签 |
| 谁来维护 | 组织架构调整时改 | 管理员按业务需要随时建、随时改 |
| 发消息时 | `toparty` 写部门 ID | `totag` 写标签 ID |
| 下级 | 是否包含下级部门 ⚠ 未核实（第 10 章 10.3） | 没有下级 |

用 SQL Server 对照：部门像员工表里的 `DeptId` 外键列，一个人一个值，组成一棵树；标签像一张单独的「员工-标签」关联表 `EmployeeTag(UserId, TagId)`，一个人可以有很多行。发给标签就是 `SELECT UserId FROM EmployeeTag WHERE TagId = 1`。

服务器拿到 `totag = "1"` 后的处理：

```mermaid
graph TB
    A["请求：totag = 1"] --> B{"标签 1 存在吗"}
    B -- 不存在 --> C["列进 invalidtag"]
    B -- 存在 --> D["取出标签 1 的成员<br/>标签里放了部门时也算上"]
    D --> E["只留下在可见范围内的人<br/>范围外的人 ⚠ 不列出"]
    E --> F["和 touser、toparty 选中的人合并<br/>每人投递一条"]
```

## 11.3 在后台建标签

![管理后台：通讯录 → 标签 → 添加标签](images/ch11-02-后台建标签.png)

| 步骤 | 操作 |
|---|---|
| 1 | 管理后台进入「通讯录」 |
| 2 | 切到「标签」 |
| 3 | 点「添加标签」，填标签名「值班人员」 |
| 4 | 选中这个标签，点「添加成员」，选李四、赵六。也可以选一整个部门 |
| 5 | 找到这个标签的标签 ID，记下来写进程序 |

⚠ 后台界面未实机验证，尤其是标签 ID 显示在哪里不确定。后台找不到时，可以调通讯录接口「获取标签列表」（`tag/list`）查出全部标签的 ID 和名称，本书不展开。

标签里可以放部门：这时部门里的成员都算这个标签的成员（模拟接口按「部门及其下级部门」算，⚠ 真实服务器是否包含下级部门未核实）。本书示例的两个标签只放了成员。

> 标签名全局错误码 40072 写明「不允许为空，最大长度限制为 32 个字」；标签名重复时返回 40071。这两条是建标签接口的错误码，在后台手工建标签时不会看到错误码。

## 11.4 接口原始格式：本章用到的部分

地址和第 8 章相同：

```
POST https://qyapi.weixin.qq.com/cgi-bin/message/send?access_token=ACCESS_TOKEN
```

```json
{
  "totag": "1",
  "msgtype": "text",
  "agentid": 1000002,
  "text": { "content": "今晚 20:00–22:00 系统升级，请值班人员留意告警。" }
}
```

| 参数 | 说明 |
|---|---|
| totag | 标签 ID 列表，多个用 `\|` 分隔，**最多 100 个**。当 touser 是 `@all` 时忽略这个参数 |
| touser、toparty | 可以和 totag 同时写，接收人是合在一起的全部人（第 10 章 10.6） |
| 其他参数 | 和第 8 章 8.3 节相同 |

| 返回字段 | 说明 |
|---|---|
| invalidtag | 无效的标签 ID，`\|` 分隔 |

相关错误码（全局错误码）：

| errcode | 含义 |
|---|---|
| 82003 | 不合法的 TagID 列表长度：发消息时单次不能超过 100 个标签 |
| 81013 | UserID、部门ID、标签ID 全部非法或无权限 |
| 40068 | 不合法的标签 ID：未指定或不存在。⚠ 发消息时返回它还是列进 invalidtag，官方文档没写，未实测 |

官方文档的示例写的是 `"totag": "TagID1 | TagID2"`，竖线两边带空格。模拟接口会去掉空格；⚠ 真实服务器是否接受带空格的写法未实测，本书一律不加空格。格式依据官方文档 [发送应用消息](https://developer.work.weixin.qq.com/document/path/90236)、[全局错误码](https://developer.work.weixin.qq.com/document/path/90313)，内容已转述。

用上面的请求体和假 token 调真实服务器，返回 40014；去掉 access_token 返回 41001（✅ 真实服务器，2026-12-16 实测）：

```
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797465454038293714743933], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
{"errcode":41001,"errmsg":"access_token missing, hint: [1797465455443030869885090], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=41001"}
```

## 11.5 第 1 步：发给值班人员

### 建项目

```
PS D:\wecom-msg> dotnet new console -n Ch11Demo
PS D:\wecom-msg> cd Ch11Demo
```

### 代码

`Program.cs` 整个替换成下面的代码，`totag` 换成你在 11.3 节建的标签 ID：

```csharp
// Ch11Demo\Program.cs（第 1 步：发给标签「值班人员」）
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

// ② 发消息：totag 写标签 ID（数字），写成字符串。标签 1 是「值班人员」
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    totag = "1",
    msgtype = "text",
    agentid = agentId,
    text = new { content = "今晚 20:00–22:00 系统升级，请值班人员留意告警。" },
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
PS D:\wecom-msg\Ch11Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口收到的请求和投递日志（`SHOWMOCK=1`）：

```
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"totag":"1","msgtype":"text","agentid":1000002,"text":{"content":"今晚 20:00–22:00 系统升级，请值班人员留意告警。"}}
[收到] lisi 李四  text  今晚 20:00–22:00 系统升级，请值班人员留意告警。
[收到] zhaoliu 赵六  text  今晚 20:00–22:00 系统升级，请值班人员留意告警。
```

李四在销售部，赵六在华东区，同一个标签一次发到。同部门的张三、王五没收到。和发给部门一样，**返回里没有接收人名单**，程序只知道发出去了。

⚠ 真实企业的成功输出和手机上的显示效果未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `totag = "1"` | 标签 ID 写成字符串，和官方示例一致。多个标签写 `"1\|2"` |
| 没写 touser、toparty | 三个字段至少写一个，这里只写 totag |
| ③ 判断结果不变 | 标签写错时看 `invalidtag`，第 8 章的循环已经包含了它 |

下周值班的人换成了王五：管理员在后台把王五加进「值班人员」、把李四移出去，这个程序**一个字不改**，下次运行就发给王五和赵六。这就是用标签而不用名单的理由。

## 11.6 部门、标签、名单怎样选

三种指定接收人的方式，按「这组人是怎样定出来的」来选：

| 这组人是 | 用 | 例子 | 人员变动时 |
|---|---|---|---|
| 组织结构里的一个部门 | `toparty`（第 10 章） | 销售部全体、财务部全体 | 通讯录调整部门，程序不改 |
| 跨部门、相对固定的一类人 | `totag`（本章） | 值班人员、管理层、安全员 | 管理员在后台改标签，程序不改 |
| 由业务数据算出来、每次都不同 | `touser`（第 9 章） | 这批到期合同的负责人、审批单的申请人 | 数据变了名单就变，程序不改 |
| 应用可见范围内的全部人 | `touser = "@all"`（第 12 章） | 全员放假通知 | 改可见范围 |

再看几个容易犹豫的情况：

| 情况 | 建议 | 理由 |
|---|---|---|
| 销售部的经理们 | 标签 | 不是销售部全体 |
| 华东区全体 + 销售经理张三 | `toparty = "3"` + `touser = "zhangsan"` | 部门加个别人，两个字段同时写（第 10 章 10.6） |
| 每月轮换的值班表，排班数据在业务系统里 | touser | 排班数据在数据库里，从表里查出当月值班的人更准；用标签要每月有人去后台改 |
| 只有两三个人、多年不变 | touser 或标签都行 | 人少时直接写账号最简单；以后可能加人就用标签 |

**每种方式都受可见范围限制**：不管用哪种方式选中的人，不在应用可见范围内就收不到（第 3 章）。

## 11.7 改坏一处试试

下面每一处都在第 1 步的程序上改。

### 改坏 1：标签 ID 不存在

企业里没有标签 9，和标签 1 一起写：

```csharp
    totag = "1|9",
```

运行结果（模拟接口实测）：

```
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
  invalidtag：9
```

值班人员李四、赵六照常收到，9 列进 invalidtag。只写 `"9"` 时一个接收人都没有，返回 81013。标签被管理员删掉以后，程序里写死的标签 ID 就会变成这样。⚠ 真实服务器的返回未实测，也可能是全局错误码 40068「不合法的标签ID」。

### 改坏 2：标签里有人不在可见范围

改成发给标签 2「管理层」，里面有孙七：

```csharp
    totag = "2",
```

运行结果（模拟接口实测）：

```
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

投递日志（`SHOWMOCK=1`）：

```
[收到] zhangsan 张三  text  今晚 20:00–22:00 系统升级，请值班人员留意告警。
[收到] wangwu 王五  text  今晚 20:00–22:00 系统升级，请值班人员留意告警。
```

![标签 2「管理层」里有孙七，他不在可见范围](images/ch11-03-标签里有人不在可见范围.png)

孙七没收到，**返回里却什么都没有**：invaliduser、invalidtag 都是空的，程序看到的就是一次完全成功的发送。

| 写法 | 孙七没收到时，返回里能看出来吗 |
|---|---|
| `touser = "zhangsan\|lisi\|sunqi"` | 能，invaliduser 里有 sunqi（第 9 章练习 1，模拟接口实测） |
| `totag = "2"` | 不能（模拟接口实测） |

> ⚠ 这是模拟接口的规则：标签里不在可见范围的成员不收消息，也不列进 invaliduser。官方文档只说「部分接收人无权限或不存在」时返回无效的部分，没有说标签里的成员怎样算，真实服务器未实测。

模拟接口这样处理的理由：invaliduser 列的是你**在 touser 里写的**账号，孙七不是你写的，是标签带进来的；标签 2 本身存在，也不算 invalidtag。不管真实服务器怎样处理，这个现象提醒你：**用标签、部门发送时，返回结果不能证明标签里每个人都收到了**。上线前在管理后台对一遍标签成员和可见范围。

### 改坏 3：写成标签名称

```csharp
    totag = "值班人员",
```

运行结果（模拟接口实测）：

```
发送失败：{"errcode":81013,"errmsg":"user & party & tag all invalid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=81013"}
```

totag 只认标签 ID，和 toparty 只认部门 ID 一样。标签名可以改，ID 不变，程序里存 ID。⚠ 真实服务器对非数字的标签 ID 返回什么未实测。

## 11.8 出错了怎么办

| errcode / 现象 | 含义 | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 0，invalidtag 不为空 | 部分标签无效 | 标签被删除；标签 ID 写错 | 后台或 `tag/list` 核对标签 ID | 模拟接口；⚠ 真实服务器未实测 |
| 81013 | 接收人全部无效 | 唯一的标签不存在、写成名称；标签里的人都不在可见范围 | 核对标签 ID 和可见范围 | 模拟接口；⚠ 真实服务器未实测 |
| 0，标签里有人说没收到 | 无 | 这个人不在可见范围内，返回里看不出来（⚠ 模拟接口的规则）；或者他被移出了标签 | 后台核对标签成员和可见范围（第 3 章） | 模拟接口；⚠ 真实服务器未实测 |
| 82003 | 标签个数超过 100 | totag 写了 100 个以上标签 | 分批 | ⚠ 未实测 |
| 40068 | 不合法的标签 ID | ⚠ 发消息时是否返回未核实 | 核对标签 ID | ⚠ 未实测 |
| 40014 / 41001 | token 不对 / 缺少 token | 同第 8 章 | 重新取 token | ✅ 真实服务器 |

---

## 🧱 类比

标签很像公司前台墙上的**几张常用通知名单**：

| 前台的常用名单 | 标签 |
|---|---|
| 「值班人员」名单贴在墙上，行政随时改 | 管理员在后台改标签成员 |
| 你只说「按值班名单发」，不用知道今天是谁 | `totag = "1"`，程序不知道具体成员 |
| 名单上的人来自几个部门 | 标签跨部门 |
| 名单上有人不在前台负责的楼层，那份信就没送，前台也没告诉你（⚠ 模拟接口的规则） | 可见范围外的成员不收、不列出 |
| 名单的编号不变，名单的标题可以改 | 标签 ID 不变，标签名可以改 |

用 SQL 对照，三种方式就是三种 WHERE 条件：

| 方式 | 相当于 |
|---|---|
| touser | `WHERE UserId IN ('zhangsan', 'lisi')` |
| toparty | `WHERE DeptId = 2` |
| totag | `WHERE UserId IN (SELECT UserId FROM EmployeeTag WHERE TagId = 1)` |

三种条件之间是 `OR`，最后都要再加一个 `AND 在可见范围内`。

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 发给「管理层」，孙七没收到，返回却全部成功 | 孙七不在可见范围；标签带进来的人不在可见范围时，返回里看不出来（⚠ 模拟接口的规则） | 发送前在后台核对标签成员都在可见范围内 |
| 标签被删除后，通知悄悄少发了一组人 | 标签 ID 进了 invalidtag，errcode 还是 0 | 每次都检查并记录 invalidtag |
| totag 写标签名，81013 | 只认标签 ID | 程序里存标签 ID |
| 值班换人了，通知还发给上周的人 | 管理员没去后台改标签 | 标签成员的维护要有人负责；排班数据在系统里时改用 touser |
| 官方示例 `"TagID1 \| TagID2"` 照抄，带了空格 | 示例里竖线两边有空格，真实服务器是否接受 ⚠ 未实测 | 不加空格 |

## 🎯 动手练习

### 练习 1：同时发给值班人员和管理层

今晚系统升级，要通知值班人员和管理层两个标签。

**验收标准**：

- totag 写两个标签，一次请求发出；
- 用 `SHOWMOCK=1` 数一数 `[收到]` 有几行，写出是哪几个人；
- 说明孙七为什么没收到，以及程序输出里为什么看不出来。

### 练习 2：选部门、标签还是名单

下面三个场景，各该用哪种方式指定接收人？说出理由。

1. 每天早上 8:05 把前一天的销售日报发给销售部全体；
2. 某张采购单审批通过，通知这张单的申请人和他的直属上级；
3. 机房出现告警，通知 IT 部和行政部里负责机房的 5 个人，这 5 个人一年才换一次。

**验收标准**：每个场景写出用哪个字段、写什么值（用示例企业或假设的 ID），以及一句理由。

卡住了看文末参考答案。

## 📌 一句话总结

totag 写标签 ID，发给跨部门的一组人；标签里范围外的人收不到还看不出来。

## 下一章

想发给应用的全部成员，不用把部门、标签全列一遍。[第 12 章](ch12-send-to-all.md)讲 `touser = "@all"` 发给谁、什么时候不该用，以及测试时怎样防止误发全员。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

```csharp
// Ch11Demo\Program.cs（练习 1：同时发给值班人员和管理层）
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

// ② 发消息：两个标签用 | 分隔。标签 1「值班人员」，标签 2「管理层」
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    totag = "1|2",
    msgtype = "text",
    agentid = agentId,
    text = new { content = "今晚 20:00–22:00 系统升级，期间订单系统暂停使用。" },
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

投递日志（`SHOWMOCK=1`，删掉了请求行）：

```
[收到] lisi 李四  text  今晚 20:00–22:00 系统升级，期间订单系统暂停使用。
[收到] zhaoliu 赵六  text  今晚 20:00–22:00 系统升级，期间订单系统暂停使用。
[收到] zhangsan 张三  text  今晚 20:00–22:00 系统升级，期间订单系统暂停使用。
[收到] wangwu 王五  text  今晚 20:00–22:00 系统升级，期间订单系统暂停使用。
```

| 问题 | 答案 |
|---|---|
| 几个人收到 | 4 个：值班人员李四、赵六，管理层张三、王五 |
| 孙七为什么没收到 | 他在「管理层」标签里，但不在「通知助手」的可见范围内（可见范围是销售部，孙七在根部门） |
| 为什么看不出来 | 孙七是标签带进来的，不是 touser 里写的，模拟接口不把他列进 invaliduser；标签 2 存在，也不算 invalidtag。返回里四个 invalid 字段都是空的（⚠ 模拟接口的规则，真实服务器未实测） |

两个标签没有共同的成员，所以没有重复。如果某人同时在两个标签里，模拟接口只给他投递一条（⚠ 同第 10 章 10.6，未核实）。

### 练习 2 参考答案

| 场景 | 用 | 写什么 | 理由 |
|---|---|---|---|
| 1 销售日报发给销售部全体 | toparty | `toparty = "2"` | 对象就是一个部门的全体，人员调动不用改程序。如果真实服务器不包含下级部门（⚠ 未核实），写 `"2\|3"` |
| 2 采购单的申请人和直属上级 | touser | `touser = "申请人账号\|上级账号"`，从采购单和员工表里查出来 | 每张单的人都不一样，由业务数据决定 |
| 3 负责机房的 5 个人 | totag | 后台建标签「机房负责人」，假设标签 ID 是 3，写 `totag = "3"` | 跨两个部门、又不是部门全体，一年才换一次，适合在后台维护 |

场景 3 也可以直接写 5 个账号，但换人时要改程序或配置；用标签时管理员在后台改就行。不管选哪种，这 5 个人都要在应用的可见范围内。
