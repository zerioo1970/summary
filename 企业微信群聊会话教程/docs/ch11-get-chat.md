# 第 11 章 查询一个群的信息

## 这一章解决什么问题

群建好以后，经常要回答这些问题：这个群现在叫什么名字？群主是谁？里面有哪些人？有人在手机上改过群名、拉过人吗？

建群接口只返回 chatid，不返回别的。这一章用 `appchat/get` 接口，**按 chatid 查出一个群的群名、群主和全部成员**，并用 `JsonArray` 把成员一个个列出来。

## 开始之前

- 前面几章你已经会了：
  - 第 4 章：用 `GetFromJsonAsync<JsonNode>` 发 GET 请求，按字段名取值；
  - 第 7、8 章：建群，chatid 的样子；
  - 第 9 章：chatid 存在 `dbo.WeComAppChat` 表里。本章直接写死一个 chatid，不连数据库，第 12 章再从表里读。
- 本章查的是模拟接口里已有的群 `proj2026`（2026年超声项目群，群主张三，成员张三、李四、王五）。连真实企业时，换成你自己建过的群的 chatid。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：40 分钟。

本章的新概念有三个：**`appchat/get`**、**`chat_info`**（返回里装群信息的那一层）、**`chat_type`**（群类型）。

本章的程序**只读不写**，可以放心反复运行。

---

## 11.1 能查到什么

**白话定义**：`appchat/get`（获取群聊会话）按 chatid 查一个群的当前状态：群名、群主、成员账号列表、群类型。

![appchat/get 返回了什么，没返回什么](images/ch11-01-返回和群的对应.png)

| 能查到 | 查不到 |
|---|---|
| 群名（`name`），是**现在的**群名，群主在手机上改过的话就是改过以后的 | 成员的**姓名**、部门：只有账号。要姓名得另外调通讯录接口 |
| 群主（`owner`）的账号 | 群公告、群头像 |
| 全部成员（`userlist`）的账号 | 建群时间、每个人进群的时间 |
| 群类型（`chat_type`） | 聊天记录、消息有没有人看过 |

⚠ 群主在手机上改群名、拉人、踢人后，`appchat/get` 能不能马上查到最新状态，需要真实企业验证，未实机验证。

**用在什么场景**：

| 场景 | 怎么用 |
|---|---|
| 建群或改群以后确认结果 | 第 7 章不写群主时查谁被选成了群主；第 13–16 章改完群后查一下 |
| 核对群成员 | 和项目成员表比对，找出多的和少的（第 17 章） |
| 定期盘点程序建的群 | 从数据库读出全部 chatid，逐个查（第 12 章） |
| 群名、群主有没有被人在手机上改过 | 查到的和数据库里存的比一比（第 12 章） |

## 11.2 接口原始格式

### 请求

```
GET https://qyapi.weixin.qq.com/cgi-bin/appchat/get?access_token=ACCESS_TOKEN&chatid=CHATID
```

| 参数 | 位置 | 必填 | 说明 |
|---|---|---|---|
| access_token | 地址 | 是 | 调用凭证 |
| chatid | 地址 | 是 | 要查的群 |

这是本书第一个**业务参数也放在地址里**的接口：查询只是「取数据」，不提交数据，所以用 GET，没有请求体。两个参数之间用 `&` 隔开（第 1 章的练习 2 用 curl 试过）。

### 权限

| 项 | 内容 |
|---|---|
| 谁能调用 | 只允许企业自建应用调用，且应用的可见范围必须是根部门 |
| 能查哪些群 | chatid 所代表的群**必须是该应用所创建**，别的应用建的、手机上拉的都查不了 |
| 第三方应用 | 不可调用 |

### 返回

模拟接口查 `proj2026` 的原始返回（用 curl 直接访问模拟接口实测）：

```json
{"errcode": 0, "errmsg": "ok", "chat_info": {"chatid": "proj2026", "name": "2026年超声项目群", "owner": "zhangsan", "userlist": ["zhangsan", "lisi", "wangwu"], "chat_type": 0}}
```

| 字段 | 类型 | 说明 |
|---|---|---|
| errcode | 数字 | 0 表示成功 |
| errmsg | 字符串 | 成功时是 `ok` |
| chat_info | 对象 | 群信息。**下面的字段都在它里面** |
| chat_info.chatid | 字符串 | 群 ID，就是你查的那个 |
| chat_info.name | 字符串 | 群名 |
| chat_info.owner | 字符串 | 群主的账号 |
| chat_info.userlist | 字符串数组 | 全部成员的账号 |
| chat_info.chat_type | 数字 | 群类型：0 普通群聊，1 课程群聊 |

**chat_type** 是群的类型。官方文档只写了两个值：0 是普通群聊，1 是课程群聊。课程群是给高校用的（全局错误码里 86227 写着「调用课程群 API 接口的企业不是高等教育行业」）。用本书的 `appchat/create` 建的群，模拟接口返回的都是 0。⚠ 真实服务器上程序建的群 chat_type 是不是一定是 0，未实机验证；课程群怎么建，不在本书范围内。

⚠ `userlist` 里包不包括应用本身，文档没写（建群的人数上限写的是「含应用」），未核实。模拟接口里不包括。

以上依据官方文档 [获取群聊会话](https://developer.work.weixin.qq.com/document/path/98914)，内容已转述。

## 11.3 第 1 步：查 proj2026

建项目 `Ch11Demo`（方法同第 7 章），`Program.cs` 整个替换成：

```csharp
// Ch11Demo\Program.cs（第 1 步：查 proj2026 的群名、群主、成员）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 查群是 GET：chatid 和 access_token 一样放在地址里，没有请求体
string chatId = "proj2026";
var result = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }

// ③ 群的信息都在 chat_info 里面，先取出这一层
var chat = result["chat_info"]!;
Console.WriteLine($"chatid：{chat["chatid"]}");
Console.WriteLine($"群名：{chat["name"]}");
Console.WriteLine($"群主：{chat["owner"]}");
Console.WriteLine($"成员：{chat["userlist"]!.ToJsonString()}");
Console.WriteLine($"群类型：{chat["chat_type"]}（0 普通群，1 课程群）");
```

### 运行

```
PS D:\wecom-chat\Ch11Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
chatid：proj2026
群名：2026年超声项目群
群主：zhangsan
成员：["zhangsan","lisi","wangwu"]
群类型：0（0 普通群，1 课程群）
```

**看到什么算对**：五行都有值，没有空的。群名、群主、成员和你建群时写的一样（如果有人在手机上改过，就是改过以后的）。

模拟接口收到的请求，只有地址，没有请求体：

```
GET /cgi-bin/appchat/get?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef&chatid=proj2026
```

⚠ 真实企业的成功输出未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `GetFromJsonAsync<JsonNode>(…)` | 发 GET 并把返回解析成 `JsonNode`，和第 4 章取 token 是同一个方法 |
| `&chatid={chatId}` | chatid 拼在地址里。本书的 chatid 只有字母数字，不用编码；如果拼的值里可能有 `&`、空格、中文，要先用 `Uri.EscapeDataString()` |
| `var chat = result["chat_info"]!;` | 群信息在 `chat_info` 这一层里面。先取出这一层放进变量，后面 `chat["name"]` 比每次都写 `result["chat_info"]!["name"]` 短 |
| `chat["name"]` 直接放进 `$"…"` | 字符串字段插进字符串里，输出的就是正常中文，不会变成 `\uXXXX`。整个 `result.ToJsonString()` 才会转义中文（第 5 章 5.4） |
| `chat["userlist"]!.ToJsonString()` | 数组直接插进 `$"…"` 会输出带缩进、分成 5 行的 JSON（实测）；`ToJsonString()` 把整个数组打成一行，正好看一眼。账号都是英文，不会被转义。要一个个处理成员，看 11.4 节 |
| `chat["chat_type"]` | 数字字段插进字符串就是数字本身 |

## 11.4 第 2 步：遍历成员数组

第 1 步把成员整个打成了一行 JSON。实际用的时候要一个个处理：标出群主、数人数、和别的名单比对。

![从返回里一层一层取到每个成员](images/ch11-02-JsonNode逐层取值.png)

`Program.cs` 整个替换成：

```csharp
// Ch11Demo\Program.cs（第 2 步：逐个列出群成员）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 查群（和第 1 步一样）
string chatId = "proj2026";
var result = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
var chat = result["chat_info"]!;
string owner = (string)chat["owner"]!;

// ③ userlist 是 JSON 数组：AsArray() 变成 JsonArray，就能 foreach
var users = chat["userlist"]!.AsArray();
Console.WriteLine($"{chat["name"]}（{chatId}）的成员：");
foreach (var u in users)
{
    string userId = (string)u!;                        // 数组里每一项是一个字符串
    string mark = userId == owner ? "（群主）" : "";
    Console.WriteLine($"  {userId}{mark}");
}
Console.WriteLine($"共 {users.Count} 人");
```

### 运行结果（模拟接口实测）

```
2026年超声项目群（proj2026）的成员：
  zhangsan（群主）
  lisi
  wangwu
共 3 人
```

**看到什么算对**：每个成员一行，群主后面有「（群主）」，最后的人数和成员行数一样。

### 拆解

| 代码 | 作用 |
|---|---|
| `chat["userlist"]!.AsArray()` | `chat["userlist"]` 的类型是 `JsonNode`，不能直接 foreach。`AsArray()` 把它当成 `JsonArray`（JSON 数组，一个可以 foreach、有 `Count` 的集合）。如果这个字段其实不是数组，`AsArray()` 会抛异常 |
| `foreach (var u in users)` | 每次取出一个元素，类型还是 `JsonNode?` |
| `string userId = (string)u!;` | 把 `JsonNode` 转成 C# 字符串。不转的话 `u == owner` 比较的是对象，永远不相等 |
| `string owner = (string)chat["owner"]!;` | 群主也先转成字符串，后面才能用 `==` 比较 |
| `users.Count` | 数组元素个数，就是群人数。建群返回里没有人数，要人数只能这样查 |

用 ADO.NET 对照：`chat` 像 `SqlDataReader` 读出来的一行，`chat["name"]` 像 `reader["Name"]`；`userlist` 像这一行里存了一个子表，`AsArray()` 之后 foreach，就像对子表再开一个循环。

## 11.5 改坏一处试试

### 改坏 1：chatid 不存在

把 `string chatId = "proj2026";` 改成 `"proj2099"`（没有这个群）。运行结果（模拟接口实测）：

```
{"errcode":86003,"errmsg":"chatid not exist, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=86003"}
```

86003 是「参数 chatid 不存在」。常见原因：chatid 抄错了；数据库里存的 chatid 前后多了空格。全局错误码里另有一个 40050「chatid不存在」，⚠ 真实服务器返回哪一个未实测。

### 改坏 2：查别的应用建的群

把 chatid 改成 `"other001"`（模拟接口里一个别的应用建的群）。运行结果（模拟接口实测）：

```
{"errcode":86008,"errmsg":"not allowed to operate chat created by other app, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=86008"}
```

86008 是「非法操作非自己创建的群」，全局错误码的说明是：检查是否跨应用，chatid 所代表的群必须是该应用所创建。群存在，只是不归你管：**只读也不行**。

### 改坏 3：少取一层 chat_info

把 `var chat = result["chat_info"]!;` 改成 `var chat = result;`，也就是直接从最外层取 `name`。运行结果（模拟接口实测，异常信息只列前两行）：

```
chatid：
群名：
群主：
Unhandled exception. System.NullReferenceException: Object reference not set to an instance of an object.
   at Program.<Main>$(String[] args) in /tmp/wecomrun.u62u/Program.cs:line 25
```

最外层没有 `name`、`owner` 这些字段，`result["name"]` 得到 `null`，插进字符串就是空的，**不报错**。到了 `chat["userlist"]!.ToJsonString()` 这一行，对 `null` 调方法，才抛出 `NullReferenceException`。`!` 只是告诉编译器「我保证不是 null」，并不会检查。

看到一排空值或者 `NullReferenceException`，先对照返回字段表确认字段在哪一层。

> 86003、86008 是用模拟接口演示的：模拟接口按官方错误码表返回，真实服务器 ⚠ 未实测。

## 11.6 什么时候不该用

| 情况 | 问题 | 更合适的做法 |
|---|---|---|
| 页面上要显示群名列表 | 每打开一次页面，每个群调一次接口，慢，而且占调用次数 | 读第 9 章的 `dbo.WeComAppChat` 表；定期用第 12 章的程序把最新群名写回表里 |
| 发消息前「先查一下群在不在」 | 多一次调用。群不在时 `appchat/send` 自己也会返回错误 | 直接发，检查 send 的 errcode |
| 想知道成员的姓名 | 只返回账号 | 账号和姓名的对照存在自己的员工表里，用 SQL 关联；或者调通讯录接口 |
| 想找到「所有程序建的群」 | 这个接口一次只查一个，没有列出全部群的接口 | 第 12 章：从数据库读出全部 chatid，逐个查 |
| 想查手机上手动拉的群 | 不是本应用建的，返回错误 | 接口管不了这种群（第 1 章 1.4） |

## 11.7 出错了怎么办

| errcode | 含义 | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 86003 | 参数 chatid 不存在 | chatid 抄错、多了空格 | 从数据库原样取 chatid，取出后 `Trim()` | 模拟接口；真实服务器 ⚠ 未实测 |
| 86008 | 非法操作非自己创建的群 | 群是别的应用建的，或者 Secret 用错了应用 | 用建群的那个应用的 Secret | 模拟接口；真实服务器 ⚠ 未实测 |
| 86201 | 参数需要 chatid | 地址里没有 `chatid=`；或者写成了 `chatId=`（模拟接口区分大小写，真实服务器 ⚠ 未实测） | 照文档写全小写的 `chatid` | 模拟接口；真实服务器 ⚠ 未实测 |
| 48002 | API 接口无权限调用 | 应用可见范围不是根部门 | 改成根部门（第 2 章） | ⚠ 未实测 |
| 40014 | 不合法的 access_token | token 不对 | 重新调 `gettoken` | ✅ 真实服务器 |
| 41001 | 缺少 access_token | 地址里没有 `access_token=` | 检查拼写 | ✅ 真实服务器 |
| 40013 | 不合法的企业 ID | 企业 ID 写错；本章程序连真实服务器时在 gettoken 这一步停下 | 到管理后台「我的企业」复制 | ✅ 真实服务器 |

错误码含义取自官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)，内容已转述。用 curl 实测真实服务器（✅ 真实服务器）：

```
curl -s "https://qyapi.weixin.qq.com/cgi-bin/appchat/get?access_token=abc123&chatid=proj2026"
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797454446406663251066726], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}

curl -s "https://qyapi.weixin.qq.com/cgi-bin/appchat/get?chatid=proj2026"
{"errcode":41001,"errmsg":"access_token missing, hint: [1797454447038294151564161], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=41001"}
```

假 token 时，连 chatid 都不写，真实服务器返回的也是 40014；把 GET 换成 POST，返回的还是 40014。凭证不对时服务器什么都不往下查，所以 86201 这类错误要等有了真实 token 才能看到。

---

## 🧱 类比

| appchat/get | SQL Server |
|---|---|
| `appchat/get?chatid=proj2026` | `SELECT Name, Owner FROM AppChat WHERE ChatId = 'proj2026'` |
| `chat_info.userlist` | `SELECT UserId FROM AppChatMember WHERE ChatId = 'proj2026'`，一次连子表一起带回来 |
| 86003 chatid 不存在 | 查询结果是空集。**不同**：SQL 返回 0 行不算错误，这里直接给错误码 |
| 86008 别的应用建的群 | 当前登录用户对这张表没有 `SELECT` 权限 |
| 少取一层 chat_info 得到 null | 读了一个不存在的列名，只是这里不报错，返回 null |

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 群名、群主全是空的，然后 `NullReferenceException` | 直接从 `result` 取 `name`，少了 `chat_info` 这一层 | 先 `var chat = result["chat_info"]!;` |
| 判断「某人在不在群里」永远是否 | 拿 `JsonNode` 和字符串比较 | 先 `(string)u!` 转成字符串再比 |
| 86003，chatid 明明是对的 | 数据库里存的 chatid 带了空格，或者 `nchar` 列补了空格 | chatid 列用 `varchar(32)`，取出来 `Trim()` |
| 86008，群明明是你建的 | 换了另一个自建应用的 Secret | 群归建它的应用管，Secret 要用那个应用的 |
| 查到的群名和数据库里不一样 | 群主在手机上改过群名 | 以接口查到的为准，第 12 章写回数据库 |
| 想显示成员姓名，只拿到账号 | 接口只返回账号 | 用自己的员工表或通讯录接口对照 |

## 🎯 动手练习

### 练习 1：群主是否在成员列表里

依次查 `proj2026` 和 `notice01` 两个群，每个群输出一行，说明群主在不在成员列表里。

**验收标准**：

- 输出两行：`proj2026：群主 zhangsan，在成员列表里：是` 和 `notice01：群主 wangwu，在成员列表里：是`；
- 查两个群的代码只写一份（循环）；
- 其中一个群查询失败时，另一个照样输出。

### 练习 2：离 2000 人上限还有多少

查 `proj2026`，输出现有人数和离 2000 人上限还差多少人。

**验收标准**：

- 输出 `2026年超声项目群：现有 3 人，离 2000 人上限还差 1997 人`；
- 2000 写成一个常量，不在算式里直接写数字。

卡住了看文末参考答案。

## 📌 一句话总结

`appchat/get` 按 chatid 查群名、群主和成员账号，数据都在 `chat_info` 里。

## 下一章

一次只能查一个群。想知道「程序建过的所有群现在是什么样」，第 12 章讲 [查询所有程序建的群](ch12-list-all-chats.md)：从数据库读出全部 chatid，逐个调本章的接口。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：把两个 chatid 放进数组循环查。成员数组先用 LINQ 的 `Select` 转成 `List<string>`，再用 `Contains` 判断。`Select(u => (string)u!)` 的意思是「把数组里的每一项取出来转成字符串」，和 SQL 的 `SELECT 列 FROM 表` 一样是逐行取值；`u => …` 叫 lambda，读作「对每个 u，算出 …」。某个群出错时用 `continue`，不影响下一个。

```csharp
// Ch11Demo\Program.cs（练习 1 参考答案：群主是否在成员列表里）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 两个群都查一遍，代码只写一份
foreach (string chatId in new[] { "proj2026", "notice01" })
{
    var result = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"{chatId}：{result.ToJsonString()}"); continue; }
    var chat = result["chat_info"]!;
    string owner = (string)chat["owner"]!;

    // ③ 先把 JsonArray 转成 string 列表，再用 Contains 判断
    var userIds = chat["userlist"]!.AsArray().Select(u => (string)u!).ToList();
    bool inList = userIds.Contains(owner);
    Console.WriteLine($"{chatId}：群主 {owner}，在成员列表里：{(inList ? "是" : "否")}");
}
```

模拟接口实测输出：

```
proj2026：群主 zhangsan，在成员列表里：是
notice01：群主 wangwu，在成员列表里：是
```

正常情况下群主一定在成员里：建群时群主不在 userlist 会报 86207（第 7 章），移出群主时必须同时指定新群主（第 16 章）。这个检查用来发现数据异常，平时应该总是「是」。

### 练习 2 参考答案

思路：人数是 `userlist` 的 `Count`。上限写成 `const`，以后后台改了上限只改一处。

```csharp
// Ch11Demo\Program.cs（练习 2 参考答案：群人数和离 2000 人上限还差多少）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 查群
string chatId = "proj2026";
var result = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
var chat = result["chat_info"]!;

// ③ 人数就是 userlist 的元素个数。
//    官方上限是 2000 人（含应用），后台还可能设了更小的上限，这里按 2000 算
const int MaxMembers = 2000;
int count = chat["userlist"]!.AsArray().Count;
Console.WriteLine($"{chat["name"]}：现有 {count} 人，离 {MaxMembers} 人上限还差 {MaxMembers - count} 人");
```

模拟接口实测输出：

```
2026年超声项目群：现有 3 人，离 2000 人上限还差 1997 人
```

两点说明：

- 官方的 2000 人「含应用」。如果 `userlist` 不包括应用，实际还能加的人可能少 1 个（⚠ 未核实）；
- 管理后台还可以设置「群成员人数上限」，比 2000 小时以后台为准（⚠ 后台设置的位置未实机验证）。
