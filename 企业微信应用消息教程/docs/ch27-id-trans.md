# 第 27 章 消息里显示成员姓名

> 返回 [目录](../README.md)

## 这一章解决什么问题

业务系统的单据里，存的往往是账号，不是姓名：报销单的申请人列是 `lisi`，请假单的部门列是 `2`。要在通知里写「李四（销售部）提交了报销单」，平常的做法是先查员工表、部门表，把姓名拼进内容。

`message/send` 可以把这一步交给企业微信：内容里写 `$userName=lisi$`，再打开 **id 转译**，接收人看到的就是「李四」。这一章讲清四种写法、哪些消息类型和字段支持、什么情况下会原样显示，以及模拟接口能验证到哪一步。

## 开始之前

- 前面几章你已经会了：
  - 第 8 章：`message/send` 给张三发文本消息；
  - 第 17 章：文本卡片 `textcard`；
  - 第 24 章：文本通知型模板卡片（练习 2 用到）。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。不需要 SQL Server。
- 本章新建项目 `D:\wecom-msg\Ch27Demo`（步骤见第 5 章，⚠ VS 界面操作未实机验证）。
- 本章预计用时：35 分钟。

本章的新概念只有一个：**id 转译**（id translation，企业微信在投递时把消息里的成员账号、部门 ID 换成姓名、部门名）。

---

## 27.1 id 转译是什么

**白话定义**：你在消息内容里按约定的格式写账号或部门 ID，请求体里加 `"enable_id_trans": 1`，企业微信按它的通讯录把这些占位写法换成姓名或部门名，再显示给接收人。

![id 转译：请求里写账号，接收人看到姓名](images/ch27-01-转译前后.png)

示意图，实际界面以企业微信为准。

**用在什么场景**：

| 场景 | 为什么适合 |
|---|---|
| 审批、报销、请假通知里写申请人 | 单据表里只有账号，不用为了一个姓名去查员工表 |
| 你的员工表和企业微信通讯录不同步 | 姓名、部门名以企业微信为准，员工表里没有、写错了都不影响 |
| 按部门发的汇总通知（「销售部本月业绩」） | 部门 ID 在 `toparty` 里本来就有，部门名让企业微信填 |

**什么时候不该用**：

| 情况 | 原因 |
|---|---|
| 程序自己的日志、数据库里也要存这段文字 | 替换只发生在企业微信那边，你的程序拿到的、存下的还是 `$userName=lisi$`。日志里要姓名，还是得自己查 |
| markdown 消息 | 官方列出的支持范围里没有 markdown（27.2 节） |
| 你手头已经有姓名 | 直接写姓名更简单，也不用担心写错语法时原样显示 |
| 要写的是外部联系人、客户群名称 | 那几种写法（`$externalUserName=…$` 等）需要会话内容存档权限，本书不讲 |

## 27.2 接口原始格式

id 转译不是新接口，是 `message/send` 请求体最外层的一个参数，加上内容字段里的占位写法。地址和第 8 章一样：`POST https://qyapi.weixin.qq.com/cgi-bin/message/send?access_token=ACCESS_TOKEN`。

| 参数 | 必须 | 说明 |
|---|---|---|
| `enable_id_trans` | 否 | 是否开启 id 转译，0 否、1 是，默认 0 |

### 四种写法

![四种写法和替换结果](images/ch27-02-四种写法.png)

| 写法 | 换成 | 说明 |
|---|---|---|
| `$userName=USERID$` | 成员姓名 | USERID 是成员账号 |
| `$departmentName=DEPARTMENT_ID$` | 部门名 | DEPARTMENT_ID 是数字的部门 ID |
| `$userAlias=USERID$` | 成员别名 | 成员没有别名时不替换，保留原样 |
| `$userAliasOrName=USERID$` | 别名或姓名 | 有别名用别名，没有用姓名 |

来源：[发送应用消息](https://developer.work.weixin.qq.com/document/path/90236) 附录「id转译说明」（内容已转述）。格式是两个 `$` 包住「名称=值」，等号两边没有空格，名称的大小写照写（`userName` 的 N 是大写）。

官方还写明：**模板不符合语法、不在权限范围内、账号或部门 ID 无效时，不替换，保留原样**。不会报错，接收人直接看到 `$userName=…$` 这串字。

### 支持的消息类型和字段

| 消息类型 | 支持转译的字段 |
|---|---|
| 文本 `text` | `content` |
| 文本卡片 `textcard` | `title`、`description` |
| 图文 `news` | `title`、`description` |
| 图文 `mpnews` | `title`、`digest`、`content` |
| 小程序通知 `miniprogram_notice` | `title`、`description`、`content_item.value` |
| 模版消息 `template_msg` | `value` |
| 模板卡片 `template_card` | `source.desc`、`main_title.title`、`main_title.desc`、`sub_title_text`、`horizontal_content_list.value` |

来源同上（附录表格，已整理）。

| 要点 | 说明 |
|---|---|
| 不在表里的字段 | 例如 `textcard.url`、`textcard.btntxt`、按钮文字：⚠ 未核实是否转译，按官方表格理解是不转译 |
| markdown、图片、文件等 | 不在表里，不支持 |
| 文档正文和附录的出入 | 正文说支持「八种消息类型」，并提到任务卡片；附录表格只列了上面七种。本书以附录表格为准（⚠ 未核实） |
| 和长度限制的关系 | 文本 `content` 最长 2048 字节（第 15 章）。按占位写法的长度算还是按替换后的长度算，文档没写（⚠ 未核实），按写法算更保险 |

请求示例（本章第 1 步）：

```json
{
  "touser": "zhangsan",
  "msgtype": "text",
  "agentid": 1000002,
  "text": { "content": "$userName=lisi$（$departmentName=2$）提交了报销单 BX20260305，等你审批。" },
  "enable_id_trans": 1
}
```

返回和第 8 章一样，没有「转译结果」字段。你的程序**看不到**替换后的文字。

## 27.3 第 1 步：文本消息里写账号和部门 ID

### 代码

新建项目 `Ch27Demo`，`Program.cs` 整个替换成：

```csharp
// Ch27Demo\Program.cs（第 1 步：消息里写账号和部门 ID，开启 id 转译）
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

// ② 审批系统的单据里只存了申请人的账号 lisi 和部门 ID 2，没有姓名。
//    内容里写 $userName=账号$、$departmentName=部门ID$，由企业微信换成姓名和部门名
string applicant = "lisi";
int deptId = 2;
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "zhangsan",
    msgtype = "text",
    agentid = agentId,
    text = new { content = $"$userName={applicant}$（$departmentName={deptId}$）提交了报销单 BX20260305，等你审批。" },
    enable_id_trans = 1,   // 开启 id 转译：不写或写 0，接收人看到的是原样的 $userName=lisi$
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
PS D:\wecom-msg\Ch27Demo> dotnet run
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
```

模拟接口收到的请求和投递日志（`SHOWMOCK=1` 实测）：

```
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"zhangsan","msgtype":"text","agentid":1000002,"text":{"content":"$userName=lisi$（$departmentName=2$）提交了报销单 BX20260305，等你审批。"},"enable_id_trans":1}
[收到] zhangsan 张三  text  李四（销售部）提交了报销单 BX20260305，等你审批。
```

**看到什么算对**：

| 位置 | 看到什么 |
|---|---|
| 请求体（`POST` 那一行） | `content` 里是原样的 `$userName=lisi$`、`$departmentName=2$`，最外层有 `"enable_id_trans":1` |
| 投递日志（`[收到]` 那一行） | 显示成「李四（销售部）」 |

**模拟接口能验证到哪一步**：模拟接口只在自己的日志里演示替换结果，规则按官方文档写：账号查不到、语法不对时保留原样。真实企业里张三手机上是不是这样显示，⚠ 未实机验证。模拟接口能帮你确认的是**请求格式**：占位写法有没有拼对、开关有没有加、放在了哪个字段。

注意 C# 的写法：`$"$userName={applicant}$…"` 里，开头的 `$"` 是 C# 的字符串插值，`{applicant}` 被换成 `lisi`；字符串里面的 `$` 只是普通字符，原样发出。两种 `$` 不冲突。

连真实服务器（✅ 真实服务器）：示例企业 ID 是假的，在取 token 时得到 40013；用 curl 带假 token 发同样的请求体，返回 40014：

```
$ curl -s -X POST -H "Content-Type: application/json" -d '{"touser":"zhangsan","msgtype":"text","agentid":1000002,"text":{"content":"$userName=lisi$（$departmentName=2$）提交了报销单 BX20260305，等你审批。"},"enable_id_trans":1}' "https://qyapi.weixin.qq.com/cgi-bin/message/send?access_token=FAKE"
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797466176378850493961973], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
```

### 拆解

| 代码 | 作用 |
|---|---|
| `string applicant = "lisi";` | 实际项目里从单据表读出来。这里写死，方便改坏 |
| `$userName={applicant}$` | 先由 C# 插值成 `$userName=lisi$`，再由企业微信换成「李四」 |
| `$departmentName={deptId}$` | 部门 ID 是数字，插值后是 `$departmentName=2$` |
| `enable_id_trans = 1` | 放在请求体最外层，和 `touser` 同一级。不写就是 0，不转译 |

## 27.4 第 2 步：文本卡片里也能用

文本卡片（第 17 章）的 `title`、`description` 在支持范围内。`Program.cs` 整个替换成：

```csharp
// Ch27Demo\Program.cs（第 2 步：文本卡片的标题和描述里也能转译）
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

// ② 文本卡片（第 17 章）：官方列出 title、description 两个字段支持 id 转译，url 不在列表里
string applicant = "wangwu";
int deptId = 3;
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "zhangsan",
    msgtype = "textcard",
    agentid = agentId,
    textcard = new
    {
        title = $"$userName={applicant}$ 的请假申请",
        description = $"部门：$departmentName={deptId}$\n时间：3 月 9 日至 3 月 10 日\n点开卡片审批",
        url = "https://example.com/leave/QJ20260309",
        btntxt = "去审批",
    },
    enable_id_trans = 1,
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

模拟接口日志（`SHOWMOCK=1` 实测）：

```
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"zhangsan","msgtype":"textcard","agentid":1000002,"textcard":{"title":"$userName=wangwu$ 的请假申请","description":"部门：$departmentName=3$\n时间：3 月 9 日至 3 月 10 日\n点开卡片审批","url":"https://example.com/leave/QJ20260309","btntxt":"去审批"},"enable_id_trans":1}
[收到] zhangsan 张三  textcard  王五 的请假申请
```

模拟接口的日志对文本卡片只显示标题，所以只看得到「王五 的请假申请」；`description` 里的 `$departmentName=3$` 按官方文档会显示成「华东区」（⚠ 未实机验证）。

`url` 不在支持列表里。不要指望 `https://example.com/leave?user=$userName=wangwu$` 这种写法被替换；链接里本来就该放账号或单号，由你的网页自己去查姓名。

## 27.5 改坏一处试试

都改在第 1 步的程序上，模拟接口实测（`SHOWMOCK=1`，只贴投递日志）。三种情况**接口都返回 errcode 0**，问题只出现在接收人看到的文字上。

### 改坏 1：忘了 enable_id_trans

删掉 `enable_id_trans = 1,` 这一行：

```
[收到] zhangsan 张三  text  $userName=lisi$（$departmentName=2$）提交了报销单 BX20260305，等你审批。
```

开关默认 0，张三看到的是原样的占位写法。这是最常见的错误：内容写对了，开关忘了。

### 改坏 2：语法拼错

把 `$userName=` 写成 `$username=`（N 小写）：

```
[收到] zhangsan 张三  text  $username=lisi$（销售部）提交了报销单 BX20260305，等你审批。
```

拼错的那一处保留原样，同一条消息里写对的 `$departmentName=2$` 照常替换。模拟接口按大小写敏感处理；真实服务器是否区分大小写，文档没写（⚠ 未实测），照官方写法 `userName` 写最稳。

### 改坏 3：账号不存在

把 `applicant` 改成 `lisi007`：

```
[收到] zhangsan 张三  text  $userName=lisi007$（销售部）提交了报销单 BX20260305，等你审批…
```

（末尾的「…」是模拟接口日志只显示前 60 个字，不是内容被截断。）

账号无效，保留原样。实际项目里这种情况多半是：单据表里存的是旧账号，员工换过账号，或者离职后账号被删了。

### 和 invaliduser 的区别

| | `touser` 里的账号无效 | 内容里 `$userName=…$` 的账号无效 |
|---|---|---|
| 接口怎样反映 | 列进 `invaliduser`（第 13 章） | 什么都不说，errcode 0 |
| 后果 | 那个人收不到 | 大家都收到了，看到一串 `$userName=lisi007$` |
| 怎样发现 | 程序判断返回值 | 只能靠接收人反馈，或发之前自己校验账号 |

所以内容里用到的账号，最好和接收人一样来自同一张员工表（第 14 章），而且只取 `IsActive = 1` 的。

## 27.6 出错了怎么办

| errcode / 现象 | 原因 | 处理办法 | 实测 |
|---|---|---|---|
| 接收人看到 `$userName=lisi$` 原样 | 没加 `enable_id_trans = 1` | 加在请求体最外层 | 模拟接口；⚠ 真实服务器未实测 |
| 只有一处没替换 | 那一处拼错（大小写、少一个 `$`、等号两边有空格） | 照 27.2 节的写法逐字核对 | 模拟接口（拼错大小写）；⚠ 真实服务器未实测 |
| `$userName=xxx$` 没替换，拼写没错 | 账号不存在、已删除 | 用员工表里在职的账号 | 模拟接口；⚠ 真实服务器未实测 |
| 账号存在，还是原样 | 「不在权限范围内」（官方说明），例如这个人不在应用的可见范围里 | 换成可见范围内的人，或直接写姓名 | ⚠ 未实测，「权限范围」怎样算未核实 |
| `$userAlias=…$` 原样 | 这个人没设置别名 | 改用 `$userAliasOrName=…$` | 模拟接口（练习 1）；⚠ 真实服务器未实测 |
| markdown 消息里没替换 | markdown 不在支持范围内 | 改用 text 或 textcard | ⚠ 未实机验证（模拟接口在日志里照样替换了，见踩坑警告） |
| 40014 / 41001 | access_token 不对 / 没带 | 见第 5 章 | ✅ 真实服务器 |

---

## 🧱 类比

id 转译像邮件合并（Word 的「邮件合并」或 SQL 里的 `REPLACE`）：模板里留一个 `«姓名»` 占位，打印时按通讯录填进真名。区别是这次由企业微信替你查通讯录、替你填，你的程序只管把占位写对。

用 SQL 对照：不用转译时，你写的是

```sql
SELECT e.EmpName + N' 提交了报销单' FROM dbo.Expense x JOIN dbo.Employee e ON e.UserId = x.UserId
```

用了转译，`JOIN` 这一步交给企业微信做；占位写错或账号查不到时，相当于 `LEFT JOIN` 没匹配上，又用 `ISNULL` 把原来的账号串显示了出来。

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 程序日志、发送记录里全是 `$userName=lisi$` | 替换只在企业微信那边做，程序拿不到替换后的文字 | 记录里存账号就够了；要给人看的报表自己 `JOIN` 员工表 |
| 模拟接口日志里 markdown 也替换了，真实环境里可能不替换 | 模拟接口对所有消息类型都做替换，官方支持列表里没有 markdown | 按 27.2 节的表选消息类型，不要以模拟接口的日志为准 |
| 模拟接口里 `$userName=sunqi$` 显示成「孙七」 | 模拟接口只查账号存不存在，不查「权限范围」；孙七不在可见范围内，真实服务器可能保留原样 | 内容里提到的人尽量在应用可见范围内（第 3 章），⚠ 未实测 |
| 把转译写进了 `url` | `url` 不在支持列表里 | 链接里放单号，网页自己查姓名 |
| 内容里有真实的 `$` 符号，例如「金额 $100」 | 一般不会误替换，只有完整的 `$名称=值$` 格式才替换（⚠ 未实测） | 金额用「美元」或「USD」写，避免和占位写法混在一起 |

## 🎯 动手练习

### 练习 1：别名的两种写法

示例企业里李四没有设置别名。在一条文本消息里同时写 `$userAlias=lisi$` 和 `$userAliasOrName=lisi$`，开启转译发给张三。

**验收标准**：

- 模拟接口日志里，`$userAlias=lisi$` 保留原样，`$userAliasOrName=lisi$` 显示成「李四」；
- 能说出：给全公司发的通知里写人名，该用哪一种。

### 练习 2：模板卡片的标题里写申请人

用第 24 章的文本通知型模板卡片：一级标题写「$userName=zhaoliu$ 的报销单待审批」，标题辅助信息写赵六的部门 `$departmentName=3$`，开启转译发给张三。

**验收标准**：

- 返回 errcode 0；
- 模拟接口日志显示「赵六 的报销单待审批」；
- 能说出：卡片的哪几个字段支持转译。

卡住了看文末参考答案。

## 📌 一句话总结

内容写 `$userName=账号$`，加 `enable_id_trans=1`；写错不报错，原样显示。

## 下一章

消息发出去以后发现写错了，可以撤回。下一章把发送返回的 msgid 存进 SQL Server，再按记录调 `message/recall`：[第 28 章 撤回消息](ch28-recall.md)。

---

<!-- 以下是参考答案，先自己动手 -->


































## 参考答案

### 练习 1 参考答案

```csharp
// Ch27Demo\Program.cs（练习 1：别名的两种写法）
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

// ② $userAlias=账号$ 换成别名；$userAliasOrName=账号$ 有别名用别名，没有别名用姓名。
//    示例企业里李四没有设置别名
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "zhangsan",
    msgtype = "text",
    agentid = agentId,
    text = new { content = "别名：$userAlias=lisi$；别名或姓名：$userAliasOrName=lisi$" },
    enable_id_trans = 1,
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
```

模拟接口实测（`SHOWMOCK=1`）：

```
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
--- mock log
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"zhangsan","msgtype":"text","agentid":1000002,"text":{"content":"别名：$userAlias=lisi$；别名或姓名：$userAliasOrName=lisi$"},"enable_id_trans":1}
[收到] zhangsan 张三  text  别名：$userAlias=lisi$；别名或姓名：李四
```

官方说明：转译 `userAlias` 时成员没有别名就保留原样；`userAliasOrName` 有别名用别名，没有用姓名。

给全公司发的通知里写人名，用 `$userName=…$` 或 `$userAliasOrName=…$`。`$userAlias=…$` 只适合确定每个人都设了别名的企业，否则一部分人看到的是原样的占位写法。

### 练习 2 参考答案

```csharp
// Ch27Demo\Program.cs（练习 2：模板卡片的一级标题里写申请人账号）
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

// ② 文本通知型模板卡片（第 24 章）：main_title.title、main_title.desc、sub_title_text 等字段支持 id 转译
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "zhangsan",
    msgtype = "template_card",
    agentid = agentId,
    template_card = new
    {
        card_type = "text_notice",
        main_title = new { title = "$userName=zhaoliu$ 的报销单待审批", desc = "$departmentName=3$" },
        sub_title_text = "金额 1,280.00 元，提交时间 3 月 5 日",
        card_action = new { type = 1, url = "https://example.com/expense/BX20260305" },
    },
    enable_id_trans = 1,
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
```

模拟接口实测（`SHOWMOCK=1`）：

```
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
--- mock log
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"zhangsan","msgtype":"template_card","agentid":1000002,"template_card":{"card_type":"text_notice","main_title":{"title":"$userName=zhaoliu$ 的报销单待审批","desc":"$departmentName=3$"},"sub_title_text":"金额 1,280.00 元，提交时间 3 月 5 日","card_action":{"type":1,"url":"https://example.com/expense/BX20260305"}},"enable_id_trans":1}
[收到] zhangsan 张三  template_card  赵六 的报销单待审批
```

模拟接口日志对模板卡片只显示一级标题。按官方表格，模板卡片支持转译的字段是 `source.desc`、`main_title.title`、`main_title.desc`、`sub_title_text`、`horizontal_content_list.value`，所以 `main_title.desc` 里的 `$departmentName=3$` 也会显示成「华东区」（⚠ 未实机验证）。`card_action.url` 不在列表里。
