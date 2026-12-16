# 第 7 章 创建一个群

## 这一章解决什么问题

第 1–6 章把准备工作做完了：应用建好、可信 IP 配好、能取到 access_token、会发 POST、会看 errcode。从这一章开始真正操作群。

这一章用 `appchat/create` 接口**由程序建一个群**：告诉服务器群名、群主、成员，服务器建好群，返回群的编号 chatid。你会看到请求里每个字段对应群的哪一部分，不写群主时会发生什么，以及成员写错时服务器怎样拒绝。

## 开始之前

- 前面几章你已经会了：
  - 第 2 章：建好自建应用「群通知助手」，可见范围设成根部门，拿到企业 ID 和 Secret；
  - 第 3 章：把电脑的公网 IP 加进企业可信IP；
  - 第 4 章：调 `gettoken` 取 access_token，用 `JsonNode` 按字段名取值；
  - 第 5 章：用 `PostAsJsonAsync` + 匿名对象发 POST 请求；
  - 第 6 章：先看 errcode，不是 0 就停。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 需要知道几个同事的**账号**（userid）。账号不是姓名，是通讯录里每个成员的唯一编号，例如 `zhangsan`。在管理后台「通讯录」里点开一个成员，详情页里的「账号」就是（⚠ 后台界面未实机验证）。
- 本章预计用时：50 分钟。

本章的新概念有三个：**`appchat/create`**、**群主**、**群成员列表**。

> ⚠ 本章的程序会在你的企业里**真的建群**，群里的同事手机上会看到这个群，而且接口**不能解散群**（第 18 章）。第一次运行建议只放你自己和一个愿意配合的同事，群名写上「测试」。

---

## 7.1 建群能做什么

**白话定义**：`appchat/create`（创建群聊会话）让应用以自己的名义建一个企业内部群。你给出群名、群主、成员账号，服务器建好群，把群的编号 chatid 返回给你。

**用在什么场景**：

| 场景 | 怎么用 |
|---|---|
| 新项目立项，自动建项目群 | 立项单里有项目名和成员，程序拿来直接建群，群名用项目名 |
| 每个部门建一个通知群 | 按部门名单建群，以后业务系统往群里发通知（第 19 章起） |
| 值班群 | 按排班表建群，值班的人都在里面 |

**什么时候不该用**：

| 情况 | 更合适的做法 |
|---|---|
| 几个人临时讨论一件事 | 在手机上直接拉群更快，不值得写程序 |
| 群里要有外部客户（微信用户） | 这个接口只能拉本企业员工，有客户的群是「客户群」（第 1 章 1.4） |
| 想往一个已有的、手机上拉的群发消息 | 这个接口建的是新群，管不了旧群。在旧群里加群机器人 |
| 只是通知某几个人，不需要讨论 | 用应用消息直接发给个人，不用建群 |

## 7.2 原理：请求里的三个字段就是群的三样东西

建群请求的请求体里，主要就是三个字段：

![请求里的三个字段，对应建好的群的三样东西](images/ch07-01-请求和建好的群.png)

| 请求体字段 | 对应群的什么 | 白话 |
|---|---|---|
| `name` | 群名 | 手机上群聊顶部显示的名字 |
| `owner` | 群主（owner，群的管理者） | 在手机上能改群名、管理成员的那个人。程序建的群也要有一个群主，手机上的日常管理由他来做 |
| `userlist` | 群成员列表（userlist，账号数组） | 群里有哪些人。写的是**账号**，手机上显示的是**姓名** |

请求发出去以后，服务器会先做一系列检查，全部通过才建群：

![建群请求要过的几道检查](images/ch07-02-请求不合格时返回什么.png)

整个过程用流程图表示：

```mermaid
graph TB
    A["程序：取 access_token<br/>第 4 章"] --> B["程序：POST appchat/create<br/>带 name、owner、userlist"]
    B --> C{"服务器检查<br/>token、人数、账号、群主"}
    C -- 不合格 --> D["返回 errcode 不是 0<br/>群没有建出来"]
    C -- 都合格 --> E["建好群<br/>返回 errcode 0 和 chatid"]
    E --> F["程序：记下 chatid<br/>第 9 章存进数据库"]
```

两个要点：

| 要点 | 说明 |
|---|---|
| 返回里只有 chatid | 群名、群主、成员服务器都不回给你。想看建好的群是什么样，要用第 11 章的 `appchat/get` 查 |
| 应用本身也在群里 | 官方文档的人数限制写的是「最多 2000 人（含应用）」，消息由应用发到群里。⚠ 应用在手机成员列表里怎样显示，未实机验证 |

## 7.3 接口原始格式

### 请求

```
POST https://qyapi.weixin.qq.com/cgi-bin/appchat/create?access_token=ACCESS_TOKEN
```

请求体：

```json
{
  "name": "2026年超声项目群",
  "owner": "zhangsan",
  "userlist": ["zhangsan", "lisi", "wangwu"],
  "chatid": "proj2026"
}
```

| 参数 | 位置 | 必填 | 说明 |
|---|---|---|---|
| access_token | 地址 | 是 | 第 4 章取得的调用凭证 |
| name | 请求体 | 否 | 群名，最多 50 个 utf8 字符，**超过会被截断**（不报错） |
| owner | 请求体 | 否 | 群主的账号。不写时，系统从 userlist 里**随机**选一人当群主 |
| userlist | 请求体 | 是 | 群成员账号的数组，**至少 2 人，最多 2000 人** |
| chatid | 请求体 | 否 | 群 ID。只能用 0-9、a-z、A-Z，最长 32 个字符，不能和已有的群重复。**不写时系统随机生成**。本章不写，第 8 章专门讲 |

### 权限和限制

| 项 | 内容 |
|---|---|
| 谁能调用 | 只允许企业**自建应用**调用，且应用的**可见范围必须是根部门**（第 2 章） |
| 群人数 | 不能超过管理后台配置的「群成员人数上限」，最大不超过 2000 人（含应用） |
| 建群次数 | 每个企业每天最多建 1000 个群 |

### 返回

```json
{
  "errcode": 0,
  "errmsg": "ok",
  "chatid": "CHATID"
}
```

| 字段 | 类型 | 说明 |
|---|---|---|
| errcode | 数字 | 0 表示成功（第 6 章） |
| errmsg | 字符串 | 成功时是 `ok` |
| chatid | 字符串 | 群 ID。**只在这里返回一次**，以后查群、改群、发消息都要用它 |

官方文档还有一句提醒：刚建的群如果没有发过消息，在旧版本企业微信上可能不显示，第 10 章专门处理。

以上依据官方文档 [创建群聊会话](https://developer.work.weixin.qq.com/document/path/90245)，内容已转述。

## 7.4 第 1 步：建一个 3 人的群

### 建项目

在 `D:\wecom-chat` 下建一个控制台项目 `Ch07Demo`（VS 2026 的操作见第 4 章 4.2），或者用命令行：

```
PS D:\wecom-chat> dotnet new console -n Ch07Demo
```

### 代码

把 `Program.cs` 整个替换成下面的代码，把 `corpId`、`secret` 两行换成你的企业 ID 和 Secret，把三个账号换成你企业里真实的账号：

```csharp
// Ch07Demo\Program.cs（第 1 步：建一个 3 人的群）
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

// ② 建群：群名、群主、成员。这里没写 chatid，由服务器生成
var resp = await http.PostAsJsonAsync($"appchat/create?access_token={token}", new
{
    name = "2026年超声项目群",                          // 群名，最多 50 个字，超过会被截断
    owner = "zhangsan",                                  // 群主，必须是 userlist 里的人
    userlist = new[] { "zhangsan", "lisi", "wangwu" },   // 成员账号，至少 2 人
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());               // 先看一眼服务器的原始返回

// ③ errcode 不是 0 就停（第 6 章讲过）；是 0 才取 chatid
if ((int)result["errcode"]! != 0) return;
Console.WriteLine($"建群成功，chatid：{result["chatid"]}");
Console.WriteLine("这个 chatid 只返回这一次，请记下来（第 9 章改成存进数据库）");
```

### 运行

在 VS 里按 `Ctrl+F5`，或者：

```
PS D:\wecom-chat\Ch07Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
{"errcode":0,"errmsg":"ok","chatid":"wrMockChat000001"}
建群成功，chatid：wrMockChat000001
这个 chatid 只返回这一次，请记下来（第 9 章改成存进数据库）
```

**看到什么算对**：第一行 `errcode` 是 `0`，第二行有一个 chatid。连真实企业时，张三、李四、王五的手机上会出现「2026年超声项目群」（如果没出现，看第 10 章）。

模拟接口收到的请求（用 `SHOWMOCK=1` 看到的）。模拟接口是本书实测用的一个假服务器，按官方文档的格式返回数据，`SHOWMOCK=1` 让它把收到的请求打印出来；你连真实企业运行时看不到这一段，想自己跑模拟接口见[附录 C](appendix-c-debugging.md) C.5：

```
POST /cgi-bin/appchat/create?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"name":"2026年超声项目群","owner":"zhangsan","userlist":["zhangsan","lisi","wangwu"]}
```

群名是原样的中文：`PostAsJsonAsync` 传了第三个参数 `json`，不转成 `\uXXXX`（第 5 章 5.4 节）。

⚠ `wrMockChat000001` 是模拟接口生成的。真实服务器生成的 chatid 长什么样，未实机验证；真实企业的成功输出也未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `var json = …` 和 `PostAsJsonAsync(…, json)` | 请求体里的中文原样发出，不转成 `\uXXXX`，第 5 章 5.4 节讲过。本书每个发请求体的程序都带这一行 |
| `$"appchat/create?access_token={token}"` | access_token 放在地址里，和第 5 章一样。`BaseAddress` 已经有 `https://qyapi.weixin.qq.com/cgi-bin/`，这里只写后半段 |
| `new { name = …, owner = …, userlist = … }` | 匿名对象，属性名就是 JSON 字段名，要和文档**完全一样**（全小写）。写成 `userList` 服务器会当成没传（第 5 章 5.5） |
| `userlist = new[] { "zhangsan", … }` | C# 数组序列化成 JSON 数组 `["zhangsan",…]`。不能写成一个逗号分隔的字符串 |
| `Console.WriteLine(result!.ToJsonString())` | 第一次调一个接口，先把原始返回打出来看一眼。返回里没有中文，所以不会出现 `\uXXXX` |
| `if ((int)result["errcode"]! != 0) return;` | 出错时原始返回已经打出来了，直接结束。不能跳过这一行去取 chatid（第 6 章 6.6） |
| `result["chatid"]` | 按字段名取 chatid，放进 `$"…"` 里直接输出 |

## 7.5 第 2 步：不指定群主

`owner` 是选填的。不写时，官方文档说系统会**从 userlist 里随机选一人**当群主。建群的返回里没有群主，想知道选了谁，只能再查一次。这一步先借用第 11 章的 `appchat/get` 查一下（第 11 章细讲）。

`Program.cs` 整个替换成：

```csharp
// Ch07Demo\Program.cs（第 2 步：不指定群主）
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

// ② 建群：这次不写 owner，服务器从 userlist 里选一个人当群主
var resp = await http.PostAsJsonAsync($"appchat/create?access_token={token}", new
{
    name = "销售部周例会群",
    userlist = new[] { "zhangsan", "lisi", "zhaoliu" },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
string chatId = (string)result["chatid"]!;
Console.WriteLine($"建群成功，chatid：{chatId}");

// ③ 想知道群主是谁，建群的返回里没有，只能再查一次。
//    这里先借用第 11 章的 appchat/get，只取群主一个字段
var info = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)info!["errcode"]! != 0) { Console.WriteLine(info.ToJsonString()); return; }
Console.WriteLine($"服务器选的群主：{info["chat_info"]!["owner"]}");
```

### 运行结果（模拟接口实测）

```
建群成功，chatid：wrMockChat000001
服务器选的群主：zhangsan
```

**看到什么算对**：群主是 userlist 里的三个人之一。

注意：模拟接口为了让输出固定，**总是选 userlist 里的第一个人**。真实服务器按文档是随机选的，你运行时可能是 lisi 或 zhaoliu（⚠ 未实机验证）。

### 拆解

| 代码 | 作用 |
|---|---|
| 匿名对象里没有 `owner` | 匿名对象里没写的属性，序列化后的 JSON 里就没有这个字段，服务器按「没传」处理。模拟接口收到的是 `{"name":"…","userlist":["zhangsan","lisi","zhaoliu"]}` |
| `string chatId = (string)result["chatid"]!;` | 后面查群要用 chatid，先转成 C# 字符串存进变量 |
| `appchat/get?access_token={token}&chatid={chatId}` | 查群是 GET，chatid 放在地址里（第 11 章） |
| `info["chat_info"]!["owner"]` | 返回的群信息在 `chat_info` 里面，要取两层 |

**建议总是写 owner**。群主在手机上有管理权限，随机选到一个普通员工当群主，后面他可能会随手改群名、踢人。项目群写项目经理，部门群写部门负责人。

## 7.6 拆解：chatid 和群名

### 不写 chatid 时，chatid 是服务器给的

第 1、2 步都没写 chatid，服务器各生成了一个。这种 chatid 只能从这次的返回里拿到：

- 管理后台和手机上都看不到 chatid；
- 企业微信没有「列出全部群」的接口（README「先看这里」）；
- 所以**返回的那一刻没记下来，这个群程序就再也管不了**。

自己指定一个有规律的 chatid（比如 `proj2027001`），就能从业务数据推算出来，第 8 章讲。不管哪种，都要在建群成功后马上存进数据库，第 9 章讲。

### 程序每运行一次，就多一个群

![程序每运行一次，就多建一个群](images/ch07-03-运行一次多一个群.png)

第 1 步的程序你如果运行了 3 次，企业里就有 3 个「2026年超声项目群」，chatid 各不相同。官方文档没有说群名不能重复，模拟接口也不检查。这一点和数据库里「插入一行」一样：没有唯一约束，就会插进重复的行。第 8 章自己指定 chatid 以后，同一个 chatid 第二次建会报错，这就相当于加了唯一约束。

### 群名超过 50 个字会被截断

文档写的是「最多 50 个 utf8 字符，超过将截断」：**不报错**，多出来的字直接丢掉。在第 2 步的程序里把 `name = "销售部周例会群"` 换成 60 个字（把「一二三四五六七八九十」重复 6 遍），再在程序最后加一行，把查到的群名和字数打印出来：

```csharp
Console.WriteLine($"群名 {((string)info["chat_info"]!["name"]!).Length} 个字：{info["chat_info"]!["name"]}");
```

结果（模拟接口实测）：

```
建群成功，chatid：wrMockChat000001
服务器选的群主：zhangsan
群名 50 个字：一二三四五六七八九十一二三四五六七八九十一二三四五六七八九十一二三四五六七八九十一二三四五六七八九十
```

这里的「字」按字符算，一个汉字算一个。⚠ 真实服务器截断的规则（按字符还是按字节、emoji 怎么算）未实测，以文档为准。群名从业务数据拼出来时（比如项目名很长），自己先截短，比让服务器截断更好看。

## 7.7 改坏一处试试

下面每一处都在第 1 步的程序上改，改完运行，看服务器怎么拒绝。每次只改一处，试完改回来。

### 改坏 1：只放 1 个人

把 userlist 改成只有张三：

```csharp
    userlist = new[] { "zhangsan" },
```

运行结果（模拟接口实测）：

```
{"errcode":86006,"errmsg":"invalid chat member count, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=86006"}
```

86006 是「群成员数过多或过少」。群至少要 2 人：只有群主一个人的群不能建。超过 2000 人也是这个错误码。

### 改坏 2：账号写错

把 `"wangwu"` 写成 `"wangwy"`：

```csharp
    userlist = new[] { "zhangsan", "lisi", "wangwy" },
```

运行结果（模拟接口实测）：

```
{"errcode":86007,"errmsg":"invalid chat member, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=86007"}
```

86007 是「不合法的群成员」。注意两点：

- 错误信息**不告诉你是哪个账号错了**，只能自己逐个核对。成员多时，先用通讯录接口（例如读取成员 `user/get`，本书不讲）确认账号存在再建群；
- 一个账号错，**整个群都不建**，不会只拉进另外两个人。

已经离职、被删除的员工，账号也不在通讯录里了，结果一样。⚠ 账号存在但不在应用可见范围内时返回什么，未实测（本书的应用可见范围是根部门，不会遇到）。

### 改坏 3：群主不在成员里

把 `owner = "zhangsan"` 改成 `owner = "zhaoliu"`，userlist 不变（赵六不在里面）：

运行结果（模拟接口实测）：

```
{"errcode":86207,"errmsg":"chat owner not in userlist, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=86207"}
```

86207 是「群主不在群成员列表」。服务器不会自动把群主加进成员，**群主必须同时写在 userlist 里**。

> 三个 86xxx 错误码都是用模拟接口演示的：模拟接口按官方全局错误码表返回，真实服务器 ⚠ 未实测（需要真实企业）。errmsg 的英文是模拟接口写的，真实服务器的原文未核实。

## 7.8 出错了怎么办

| errcode | 含义 | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 86006 | 群成员数过多或过少 | userlist 少于 2 人或多于 2000 人；也可能超过了后台设置的群人数上限（⚠ 这种情况的错误码未核实） | 至少写 2 个账号；人多时分几个群 | 模拟接口；真实服务器 ⚠ 未实测 |
| 86007 | 不合法的群成员 | 账号拼错、已离职、不在通讯录里 | 逐个核对账号 | 模拟接口；真实服务器 ⚠ 未实测 |
| 86207 | 群主不在群成员列表 | owner 没写进 userlist | 把群主也写进 userlist | 模拟接口；真实服务器 ⚠ 未实测 |
| 86204 | 需要群成员 | 没写 userlist，或者字段名写错（如 `userList`） | 检查字段名，全小写 | 模拟接口；真实服务器 ⚠ 未实测 |
| 48002 | API 接口无权限调用 | 应用可见范围不是根部门，或者用的不是自建应用的 Secret（第 2 章） | 把可见范围改成根部门 | ⚠ 未实测 |
| 40014 | 不合法的 access_token | token 不对 | 重新调 `gettoken` | ✅ 真实服务器 |
| 41001 | 缺少 access_token | 地址里没有 `access_token=` | 检查拼写 | ✅ 真实服务器 |
| 40013 | 不合法的企业 ID | 企业 ID 写错 | 到管理后台「我的企业」复制 | ✅ 真实服务器 |

错误码含义取自官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)，内容已转述。真实服务器的三行实测方法：

- 本章两个程序直接连真实服务器，用的是示例企业 ID，在第 ① 步 `gettoken` 就停下了：

```
{"errcode":40013,"errmsg":"invalid corpid, hint: [1797454529358771005661480], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

- 用 curl 带假 token 调 `appchat/create`（请求体和第 1 步相同）：

```
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797454445229780984249535], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
```

- 去掉地址里的 access_token：

```
{"errcode":41001,"errmsg":"access_token missing, hint: [1797454446356210891362719], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=41001"}
```

---

## 🧱 类比

建群和往 SQL Server 的表里插一行很像：

| 建群 | SQL Server |
|---|---|
| `appchat/create` | `INSERT INTO AppChat (Name, Owner, …) VALUES (…)` |
| 不写 chatid，服务器生成 | 主键是 `IDENTITY`，数据库生成 |
| 返回 chatid，只有这一次 | `SELECT SCOPE_IDENTITY()`，插完不取就很难再找回来 |
| 群名可以重复，运行几次就有几个群 | 表上没有唯一约束，执行几次就插几行 |
| 86007 账号不存在，整个群不建 | 外键约束失败，整条 INSERT 回滚 |
| 86207 群主不在成员里 | `CHECK` 约束失败 |
| 群名超过 50 个字被截断、不报错 | **不同**：SQL Server 默认会报「字符串将被截断」，这里静悄悄地截掉 |

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 同事手机上出现好几个同名的群 | 调试时程序运行了好几次，每次都建了一个新群 | 调试时只拉自己和一个同事；用第 8 章自己指定 chatid，重复建会报错 |
| 建了群，第二天想发消息，找不到 chatid | chatid 只在建群返回里出现一次，当时只打印在屏幕上 | 第 9 章：建群成功后马上存进数据库 |
| 86007，可是账号看起来都对 | 写的是姓名或手机号，不是账号；或者有一个人离职了 | userlist 写账号（userid）；成员多时逐个排查 |
| 86207 | 只写了 owner，没把群主写进 userlist | 群主也要在 userlist 里 |
| 群主是一个普通员工 | 没写 owner，服务器随机选了一个 | 总是写 owner |
| 群名后半截没了 | 群名超过 50 个字，被截断，接口不报错 | 建群前自己检查 `name.Length` |
| 建群返回成功，同事手机上找不到群 | 旧版本客户端上，没发过消息的群可能不显示 | 第 10 章：建群后马上发一条消息 |

## 🎯 动手练习

### 练习 1：4 个人的群，输出人数

建一个「华东区项目协调群」，群主王五，成员张三、李四、王五、赵六。建群成功后输出 chatid 和成员人数。

**验收标准**：

- 输出两行：`建群成功，chatid：…` 和 `成员 4 人：zhangsan、lisi、wangwu、zhaoliu`；
- 成员名单只在代码里写一次（请求体和输出用同一个变量）。

### 练习 2：群名带上当天日期

建一个群名为「当天日期 + 例会群」的群，例如 `2026-12-16 例会群`。

**验收标准**：

- 输出 `建群成功：2026-12-16 例会群，chatid：…`，日期是你运行那天；
- 换一台区域设置不同的电脑运行，日期格式也一样是 `yyyy-MM-dd`。

卡住了看文末参考答案。

## 📌 一句话总结

`appchat/create` 用群名、群主、成员建群，返回的 chatid 只有这一次。

## 下一章

系统生成的 chatid 看不出是哪个群。第 8 章讲 [自己指定群 ID](ch08-custom-chatid.md)：按规则从项目编号算出 chatid，并且在本地先检查格式。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：建群的返回里没有人数，人数就是请求里 userlist 的个数。把名单放进一个数组变量，请求体用它，输出也用它，名单只写一次。

```csharp
// Ch07Demo\Program.cs（练习 1 参考答案：4 个成员建群，输出人数）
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

// ② 成员名单先放进一个数组变量，请求体和后面的输出都用它
string[] members = { "zhangsan", "lisi", "wangwu", "zhaoliu" };

var resp = await http.PostAsJsonAsync($"appchat/create?access_token={token}", new
{
    name = "华东区项目协调群",
    owner = "wangwu",
    userlist = members,
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }

// ③ 人数就是请求里 userlist 的个数，建群的返回里没有人数
Console.WriteLine($"建群成功，chatid：{result["chatid"]}");
Console.WriteLine($"成员 {members.Length} 人：{string.Join("、", members)}");
```

模拟接口实测输出：

```
建群成功，chatid：wrMockChat000001
成员 4 人：zhangsan、lisi、wangwu、zhaoliu
```

`userlist = members` 不能简写成 `members`：简写时 JSON 字段名会变成 `members`，服务器找不到 `userlist`。

### 练习 2 参考答案

思路：发请求前把群名拼好。`{DateTime.Today:yyyy-MM-dd}` 用固定的格式字符串，不受 Windows 区域设置影响；直接写 `DateTime.Today.ToShortDateString()` 在不同电脑上可能是 `2026/12/16` 或 `16/12/2026`。

```csharp
// Ch07Demo\Program.cs（练习 2 参考答案：群名带上当天日期）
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

// ② 群名在发请求前拼好。yyyy-MM-dd 固定格式，不受电脑区域设置影响
string name = $"{DateTime.Today:yyyy-MM-dd} 例会群";

var resp = await http.PostAsJsonAsync($"appchat/create?access_token={token}", new
{
    name,                                    // 等于 name = name
    owner = "zhangsan",
    userlist = new[] { "zhangsan", "lisi", "wangwu" },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine($"建群成功：{name}，chatid：{result["chatid"]}");
```

模拟接口实测输出（沙箱运行那天是 2026-12-16）：

```
建群成功：2026-12-16 例会群，chatid：wrMockChat000001
```

匿名对象里只写 `name`，等于写 `name = name`：属性名取变量名。这里变量正好叫 `name`，所以可以简写；练习 1 的 `members` 不能这样简写。
