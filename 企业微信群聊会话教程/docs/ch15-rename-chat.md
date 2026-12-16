# 第 15 章 修改群名

## 这一章解决什么问题

项目改了名字、进入二期，或者项目结束了，群名也要跟着改，否则大家在会话列表里找不到群，或者以为项目还在进行。这一章用 `appchat/update` 的 `name` 字段改群名，重点讲清楚「**只传要改的字段**」：请求体里只写群名，群主和成员一点都不会动。改完以后，再把企业微信里实际保存的群名同步到数据库。

## 开始之前

- 前面几章你已经会了：
  - 第 9 章：群的信息存在 `dbo.WeComAppChat` 表里，群名在 `ChatName` 列；
  - 第 12 章：从数据库读出群、和 `appchat/get` 的结果比对、把最新群名写回数据库；
  - 第 13、14 章：`appchat/update` 的参数表和 `add_user_list`、`del_user_list`。接口格式见第 13 章 13.2 节。
- 本章的程序操作模拟接口里已有的群 `proj2026`（群名「2026年超声项目群」），**不连数据库**：第 2 步只输出要写进数据库的值，ADO.NET 的写法第 9、12 章已经讲过。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：40 分钟。

本章的新概念只有一个：**只传要改的字段**。

---

## 15.1 场景：什么时候改群名

**白话定义**：`name` 是 `appchat/update` 请求体里的「新群名」。写了它，群名就改成这个值；不写，群名不变。

**用在什么场景**：

| 场景 | 例子 |
|---|---|
| 项目改名、进入新阶段 | 「2026年超声项目群」→「2026年超声项目群（二期）」 |
| 项目结束，群暂时保留 | 加前缀：「【已结束】2026年超声项目群」（练习 1，第 18 章停用群时也会用到） |
| 部门改名 | 「销售部通知群」→「销售一部通知群」 |
| 有人在手机上把群名改乱了 | 程序按数据库里的群名改回来（练习 2） |

**什么时候不该用**：

| 情况 | 更合适的做法 |
|---|---|
| 只是想换一个 chatid | 做不到。chatid 建群后不能改，改名不影响 chatid |
| 想在群名里放实时数据（如「今日订单 37 单」） | 不合适。群名改动会占用每小时 1000 次的修改额度；而且⚠ 每次改名群里是否都会出现系统提示，未实机验证。实时数据用消息发（第 19 章起） |
| 只想知道群名是什么 | 查自己的数据库就够了（第 11 章 11.6 节） |

请求体：

```json
{
  "chatid": "proj2026",
  "name": "2026年超声项目群（二期）"
}
```

官方文档 [修改群聊会话](https://developer.work.weixin.qq.com/document/path/98913) 对 `name` 的说明（内容已转述）：新的群名；**不需要更新就忽略这个参数**；最多 50 个 utf8 字符，超过的部分截断。返回同样只有 `{"errcode":0,"errmsg":"ok"}`。

## 15.2 原理：只传要改的字段

![只传 name：群名变了，群主和成员不动](images/ch15-01-只改群名其他不变.png)

**只传要改的字段**（partial update，部分更新）的意思是：请求体里有哪个字段，就改哪一项；没有的字段，服务器保持原样。

这和你在 WebForm 里常见的「整行保存」不一样：

| 做法 | 程序要传什么 | 漏传一个字段会怎样 |
|---|---|---|
| 整行保存：把表单上所有字段都 `UPDATE` 回去 | 全部字段 | 那一列被改成空值或默认值 |
| `appchat/update`：只传要改的 | `chatid` + 要改的那一项 | 那一项不变 |

所以改群名时，**不需要先 get 出群主和成员再原样传回去**。原样传回去反而有风险：`owner` 写错一个字母就成了「换群主」，报错或者换错人。

还有一点：`chatid` 是「找哪个群」的条件，相当于 SQL 的 `WHERE`，不是要改的值。改名以后 chatid 不变，数据库里按 chatid 找到那一行改 `ChatName` 就行。

## 15.3 第 1 步：改 proj2026 的群名

### 建项目

在 `D:\wecom-chat` 下建控制台项目 `Ch15Demo`（VS 2026 的操作见第 4 章 4.2 节），或者用命令行：

```
PS D:\wecom-chat> dotnet new console -n Ch15Demo
PS D:\wecom-chat> cd Ch15Demo
```

### 代码

`Program.cs` 整个替换成：

```csharp
// Ch15Demo\Program.cs（第 1 步：只改 proj2026 的群名）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string chatId = "proj2026";
string newName = "2026年超声项目群（二期）";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 改名前查一次。群名有中文，按字段输出，不用 ToJsonString（第 5 章 5.4 节）
var before = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)before!["errcode"]! != 0) { Console.WriteLine(before.ToJsonString()); return; }
var b = before["chat_info"]!;
Console.WriteLine($"改名前：群名={b["name"]}  群主={b["owner"]}  成员={b["userlist"]!.ToJsonString()}");

// ③ 请求体里只有 chatid 和 name。owner、成员不写，就不会被改
var resp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", new
{
    chatid = chatId,
    name = newName,
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine($"update 返回：{result.ToJsonString()}");

// ④ 改名后再查一次，三项对比着看
var after = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)after!["errcode"]! != 0) { Console.WriteLine(after.ToJsonString()); return; }
var a = after["chat_info"]!;
Console.WriteLine($"改名后：群名={a["name"]}  群主={a["owner"]}  成员={a["userlist"]!.ToJsonString()}");
```

### 运行

```
PS D:\wecom-chat\Ch15Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
改名前：群名=2026年超声项目群  群主=zhangsan  成员=["zhangsan","lisi","wangwu"]
update 返回：{"errcode":0,"errmsg":"ok"}
改名后：群名=2026年超声项目群（二期）  群主=zhangsan  成员=["zhangsan","lisi","wangwu"]
```

**看到什么算对**：两行对比，只有「群名=」后面变了，群主和成员一模一样。⚠ 真实企业的成功输出未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `new { chatid = chatId, name = newName }` | 匿名对象里只有两个属性，请求体就只有两个字段 |
| `$"改名前：群名={b["name"]} ..."` | 群名是中文，直接插进字符串输出，显示正常。如果写成 `b.ToJsonString()`，中文会变成 `\uXXXX`；要整段打印就写 `b.ToJsonString(json)`（第 5 章 5.4 节） |
| `b["userlist"]!.ToJsonString()` | 成员都是英文账号，用 `ToJsonString()` 输出数组最省事 |

用 `SHOWMOCK=1` 看模拟接口收到的请求体：

```
{"chatid":"proj2026","name":"2026年超声项目群（二期）"}
```

请求体里的群名是原样的中文，全角括号也原样发出（程序用了 json 设置，第 5 章 5.4 节）。

群成员在手机上看到的变化：

![改名以后，群成员在手机上看到的变化](images/ch15-03-手机上的群名变化.png)

## 15.4 第 2 步：同步改数据库里的群名

群名在两个地方各存了一份：企业微信里一份，`dbo.WeComAppChat.ChatName` 里一份。改了企业微信，数据库也要跟着改。要注意两件事：

| 问题 | 做法 | 理由 |
|---|---|---|
| 先改哪边 | **先改企业微信，成功后再改数据库** | 企业微信改失败（如 86008）时，数据库还是旧名字，两边一致；反过来先改库，企业微信失败了就不一致 |
| 数据库里写什么值 | **写 get 读回来的群名**，不写你打算改成的值 | 超过 50 个字会被截断（15.5 改坏 2）。读回来的才是企业微信里真正的群名 |

```mermaid
graph TB
    A["本地检查<br/>空的不发，超过 50 字先提示"] --> B["appchat/update<br/>只传 chatid 和 name"]
    B --> C{"errcode 是 0 吗"}
    C -- 不是 --> D["输出 errmsg，结束<br/>数据库不动"]
    C -- 是 --> E["appchat/get<br/>读回实际群名"]
    E --> F["UPDATE dbo.WeComAppChat<br/>ChatName = 读回的群名"]
```

本章不连数据库，程序在最后一步只把要执行的 SQL 和参数值打印出来，不真的执行。

`Program.cs` 整个替换成：

```csharp
// Ch15Demo\Program.cs（第 2 步：改名后读回实际群名，作为写回数据库的值）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string chatId = "proj2026";
string newName = "2026年超声项目群（二期）";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 先在本地挡住明显不对的群名：空的不发；超过 50 个字会被截断，先提示
if (string.IsNullOrWhiteSpace(newName)) { Console.WriteLine("群名为空，不调用 update"); return; }
if (newName.Length > 50) Console.WriteLine($"注意：群名 {newName.Length} 个字，超过 50 个字的部分会被截断");

// ③ 先改企业微信
var resp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", new
{
    chatid = chatId,
    name = newName,
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }

// ④ 再读回来。企业微信里实际保存的群名才是要写进数据库的值（可能被截断过）
var after = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)after!["errcode"]! != 0) { Console.WriteLine(after.ToJsonString()); return; }
string savedName = (string)after["chat_info"]!["name"]!;

Console.WriteLine($"要改成：{newName}");
Console.WriteLine($"实际是：{savedName}");
if (savedName != newName) Console.WriteLine("两者不一致，数据库里以「实际是」为准");

// ⑤ 写回数据库用的参数（本章不连数据库，ADO.NET 写法见第 9、12 章）
Console.WriteLine($"UPDATE dbo.WeComAppChat SET ChatName = @name WHERE ChatId = @chatId");
Console.WriteLine($"  @name = {savedName}");
Console.WriteLine($"  @chatId = {chatId}");
```

### 运行结果（模拟接口实测）

```
要改成：2026年超声项目群（二期）
实际是：2026年超声项目群（二期）
UPDATE dbo.WeComAppChat SET ChatName = @name WHERE ChatId = @chatId
  @name = 2026年超声项目群（二期）
  @chatId = proj2026
```

**看到什么算对**：「要改成」和「实际是」两行相同，没有出现「两者不一致」，最后三行是 SQL 和两个参数。

### 拆解

| 代码 | 作用 |
|---|---|
| `string.IsNullOrWhiteSpace(newName)` | 空字符串、只有空格的群名不发。为什么要挡，见 15.5 改坏 1 |
| `newName.Length > 50` | 只提示，不阻止。文档说的是「50 个 utf8 字符」，C# 的 `Length` 数的是 UTF-16 单元：汉字、字母、数字都算 1。如果企业微信也是一个字算一个字符，两者一致（模拟接口就是这样算的）；emoji 这类字符 `Length` 算 2。⚠ 企业微信具体怎样数字符，未核实 |
| `savedName = (string)after["chat_info"]!["name"]!` | 读回企业微信里实际保存的群名 |
| 输出 `UPDATE ... @name` | 在你自己的项目里，把这三行换成第 9 章的 `SqlConnection` + `SqlCommand`，参数 `@name` 用 `savedName`。第 12 章 12.5 节的程序也能把最新群名批量写回数据库 |

为什么不在改名前顺便检查 50 个字、超了就自己截断再发？可以这样做，结果一样。但「读回来再写库」这个习惯对其他字段同样有用：`errcode` 是 0 不代表每个值都按你想的保存了（第 13 章改坏 3 就是例子）。

## 15.5 改坏一处试试

改坏 1、2 改在第 1 步的程序上（第 1 步没有本地检查，能看到接口本身的行为）。

![群名的两种异常：都返回 errcode 0，不报错](images/ch15-02-群名的两种异常.png)

### 改坏 1：群名传空字符串

把 `string newName = "2026年超声项目群（二期）";` 改成 `string newName = "";`。

运行结果（模拟接口实测）：

```
改名前：群名=2026年超声项目群  群主=zhangsan  成员=["zhangsan","lisi","wangwu"]
update 返回：{"errcode":0,"errmsg":"ok"}
改名后：群名=  群主=zhangsan  成员=["zhangsan","lisi","wangwu"]
```

模拟接口把群名清空了，而且返回成功。⚠ 真实服务器对空群名是清空、忽略，还是返回 86004（群名不合法），官方文档没写，未实测。手机上没有群名的群会显示成什么样（比如显示成员名字拼起来），⚠ 未实机验证。

这种错误在实际系统里很常见：从数据库读出来的群名是 `NULL` 或空字符串，程序照样传了过去。第 2 步的 `IsNullOrWhiteSpace` 检查就是防这个的。同样的程序加上检查后（第 2 步改成 `""`，模拟接口实测）：

```
群名为空，不调用 update
```

### 改坏 2：群名超过 50 个字

把 `newName` 改成一个 60 个字的群名：`华东区2026年第一季度超声诊断设备推广项目联合工作群（销售部、华东区、市场部、技术支持部、售后服务部、财务部共同参与）`。

第 1 步的运行结果（模拟接口实测）：

```
改名前：群名=2026年超声项目群  群主=zhangsan  成员=["zhangsan","lisi","wangwu"]
update 返回：{"errcode":0,"errmsg":"ok"}
改名后：群名=华东区2026年第一季度超声诊断设备推广项目联合工作群（销售部、华东区、市场部、技术支持部、售后服务  群主=zhangsan  成员=["zhangsan","lisi","wangwu"]
```

返回成功，群名停在「售后服务」，后面 10 个字没了。官方文档写明超过 50 个字截断，模拟接口按这句话实现；⚠ 真实服务器截断的位置未实测。

同一个群名用第 2 步的程序跑（模拟接口实测）：

```
注意：群名 60 个字，超过 50 个字的部分会被截断
要改成：华东区2026年第一季度超声诊断设备推广项目联合工作群（销售部、华东区、市场部、技术支持部、售后服务部、财务部共同参与）
实际是：华东区2026年第一季度超声诊断设备推广项目联合工作群（销售部、华东区、市场部、技术支持部、售后服务
两者不一致，数据库里以「实际是」为准
UPDATE dbo.WeComAppChat SET ChatName = @name WHERE ChatId = @chatId
  @name = 华东区2026年第一季度超声诊断设备推广项目联合工作群（销售部、华东区、市场部、技术支持部、售后服务
  @chatId = proj2026
```

如果数据库里写的是「要改成」的 60 个字，下次第 12 章的程序比对时就会报「群名不一致」，其实没有人改过群名。

### 改坏 3：chatid 大小写写错

还是在第 1 步的程序上，把 `string chatId = "proj2026";` 改成 `"Proj2026"`。

运行结果（模拟接口实测）：

```
{"errcode":86003,"errmsg":"chatid not exist, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=86003"}
```

模拟接口认为 chatid 区分大小写，`Proj2026` 和 `proj2026` 是两个群。⚠ 真实服务器的 chatid 是否区分大小写，文档没写，未实测。最稳妥的做法是：chatid 一律从数据库里取，不要手工敲（第 8 章建群时就统一用小写）。

### 真实服务器（✅ 真实服务器）

用 curl 带假 access_token、请求体 `{"chatid":"proj2026","name":"2026年超声项目群（二期）"}` 调 `appchat/update`：

```
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797455323593751078278521], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
```

把请求体换成空群名 `{"chatid":"proj2026","name":""}`，返回也是 40014：服务器先检查凭证，凭证不对就不看请求体，所以空群名在真实服务器上的表现只能用真实企业验证。用示例企业 ID 运行第 1 步的程序连真实服务器，在取 token 时返回 40013（同第 13 章）。

## 15.6 出错了怎么办

| errcode | 含义（官方全局错误码） | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40013 / 40014 / 41001 | 企业 ID 不对 / token 不对 / 缺 token | 见第 13 章 | 见第 13 章 | ✅ 真实服务器 |
| 86003 | chatid 不存在 | chatid 写错，包括大小写 | 从数据库取 chatid | 模拟接口；⚠ 真实服务器未实测 |
| 86008 | 非法操作非自己创建的群 | 别的应用建的群 | 换成本应用建的群 | 模拟接口；⚠ 真实服务器未实测 |
| 86004 | 群名不合法 | 群名里有不允许的内容；空群名是否也报这个未核实 | 换个群名 | ⚠ 未实测 |
| 0，群名被清空 | | 传了空字符串（模拟接口的行为） | 发之前检查 `IsNullOrWhiteSpace` | 模拟接口 |
| 0，群名少了一截 | | 超过 50 个字被截断（官方文档） | 发之前检查长度；写库用读回来的值 | 模拟接口 |

86xxx 错误码只能用模拟接口演示：模拟接口按官方错误码表返回，真实服务器 ⚠ 未实测。

---

## 🧱 类比

`name` 字段就是一条只 `SET` 一列的 `UPDATE`：

| 企业微信 | SQL Server |
|---|---|
| `{"chatid":"proj2026","name":"…（二期）"}` | `UPDATE Chat SET ChatName = N'…（二期）' WHERE ChatId = 'proj2026'` |
| 不传 owner、成员，它们不变 | `SET` 里没写的列不动 |
| 超过 50 个字被截断，不报错 | 像 `SET ANSI_WARNINGS OFF` 时往 `nvarchar(50)` 列里写 60 个字：悄悄截断。SQL Server 默认会报「将截断字符串」的错误，企业微信不报 |
| 传 `""` 把群名清空 | `SET ChatName = N''`：值合法，但业务上是错的 |
| 写库用 get 读回来的值 | 像 `UPDATE ... OUTPUT inserted.ChatName`：以数据库实际存下的值为准 |

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 群名变成空白 | 数据库里的群名是空的，程序没检查就传了（模拟接口会清空，真实服务器 ⚠ 未实测） | 发之前检查 `IsNullOrWhiteSpace`；不改群名就不要放 `name` 字段 |
| 第 12 章的比对程序天天报「群名不一致」 | 群名超过 50 个字被截断，数据库存的是截断前的 | 写库用 get 读回来的群名（第 2 步） |
| 改群名时顺手把 owner 也原样传了，结果报 86005 或群主被换掉 | 原样传回时 owner 写错或取错了值 | 只传要改的字段，不要「读出来再整个传回去」 |
| 程序跑两次，群名变成「【已结束】【已结束】…」 | 加前缀前没检查是不是已经有了 | `StartsWith` 先判断（练习 1） |
| 企业微信改成功了，数据库没改，下次以为群名被别人改了 | 改完企业微信后程序出错退出，没走到写库 | 把写库放在紧跟 update 成功之后；第 12 章的程序定期比对兜底 |

## 🎯 动手练习

### 练习 1：在原群名前加「【已结束】」

项目结束了，给 `proj2026` 的群名加上前缀「【已结束】」。群名不要写死在程序里，从 `appchat/get` 读出原群名再拼。

**验收标准**：

- 输出 `2026年超声项目群 → 【已结束】2026年超声项目群`；
- 群名已经以「【已结束】」开头时，输出「不用改」，不调用 update；
- 加前缀后超过 50 个字时，提示并停下，不调用 update。

### 练习 2：群名和数据库不一致时以谁为准

数据库里 `proj2026` 的群名是「2026年超声项目群（二期）」，企业微信里却是「2026年超声项目群」。先想清楚：该以谁为准？然后写一个程序，选定一个规则，按规则处理。数据库里的值可以先写成变量代替。

**验收标准**：

- 两边一致时输出「一致，不用改」；
- 不一致时输出两边的群名，并按你选的规则处理；
- 能说出你为什么选这个规则，以及另一种规则适合什么情况。

卡住了看文末参考答案。

## 📌 一句话总结

只传 `chatid` 和 `name` 就只改群名；写库用 get 读回的群名。

## 下一章

[第 16 章](ch16-change-owner.md)用 `owner` 字段更换群主，并处理「要移出的人正好是群主」的情况。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：先 get 读出现在的群名，已有前缀就不再加；拼好以后检查长度，超过 50 个字时不发，免得末尾被截掉。

```csharp
// Ch15Demo\Program.cs（练习 1：在原群名前加「【已结束】」）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string chatId = "proj2026";
string prefix = "【已结束】";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 读出现在的群名。不用数据库里的，因为有人可能在手机上改过（第 12 章）
var chat = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)chat!["errcode"]! != 0) { Console.WriteLine(chat.ToJsonString()); return; }
string oldName = (string)chat["chat_info"]!["name"]!;

// ③ 已经加过前缀的不再加，程序运行两次也不会变成「【已结束】【已结束】…」
if (oldName.StartsWith(prefix)) { Console.WriteLine($"群名已经是「{oldName}」，不用改"); return; }

// ④ 加上前缀后超过 50 个字，末尾会被截掉，先停下来让人决定怎么缩短
string newName = prefix + oldName;
if (newName.Length > 50) { Console.WriteLine($"加前缀后 {newName.Length} 个字，超过 50 个字，请先缩短原群名"); return; }

var resp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", new
{
    chatid = chatId,
    name = newName,
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }

var after = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
Console.WriteLine($"{oldName} → {after!["chat_info"]!["name"]}");
```

模拟接口实测输出：

```
2026年超声项目群 → 【已结束】2026年超声项目群
```

「【已结束】」占 5 个字，所以原群名超过 45 个字就会触发长度提示。第 18 章停用群时会用到同样的写法。

### 练习 2 参考答案

先选规则。两种规则各有道理：

| 规则 | 适合什么情况 | 不一致时程序做什么 |
|---|---|---|
| 以数据库为准 | 群名由业务系统决定，比如项目群名 = 项目名称。手机上有人改了群名，属于「改乱了」 | 用 update 把企业微信改回去 |
| 以企业微信为准 | 群名允许群主在手机上自由修改，数据库只是记录 | 把企业微信的群名写回数据库（第 12 章 12.5 节就是这样做的） |

不要两边都「谁新用谁」：程序不知道哪边是新的（`appchat/get` 不返回修改时间），容易来回覆盖。一个系统里定一个规则，写进操作手册。

下面的程序用「以数据库为准」：

```csharp
// Ch15Demo\Program.cs（练习 2：群名和数据库不一致时，以数据库为准改回去）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string chatId = "proj2026";
// 本章不连数据库：这个值代表 dbo.WeComAppChat 里 proj2026 的 ChatName（第 12 章怎样读出来）
string dbName = "2026年超声项目群（二期）";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 读企业微信里现在的群名
var chat = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)chat!["errcode"]! != 0) { Console.WriteLine(chat.ToJsonString()); return; }
string wecomName = (string)chat["chat_info"]!["name"]!;

Console.WriteLine($"数据库：{dbName}");
Console.WriteLine($"企业微信：{wecomName}");
if (wecomName == dbName) { Console.WriteLine("一致，不用改"); return; }

// ③ 本程序的规则：群名由业务系统决定，以数据库为准，把企业微信改回去
var resp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", new
{
    chatid = chatId,
    name = dbName,
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine("不一致，已按数据库改回");
```

模拟接口实测输出：

```
数据库：2026年超声项目群（二期）
企业微信：2026年超声项目群
不一致，已按数据库改回
```

把 `dbName` 改成「2026年超声项目群」后（模拟接口实测）：

```
数据库：2026年超声项目群
企业微信：2026年超声项目群
一致，不用改
```

⚠ 群成员能不能在手机上修改程序建的群的群名、只有群主能改还是谁都能改，官方接口文档没写，未实机验证。
