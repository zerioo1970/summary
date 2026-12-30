# 第 10 章 access_token 过期了怎么办

## 这一章解决什么问题

access_token 不是永久有效的，取到以后 2 小时就过期。本教程的程序每次运行都重新取一次 token，几秒钟就跑完，一般碰不到过期。但如果你写一个要跑好几个小时的程序，比如逐个处理几千人、每个人还要做几步操作，跑到一半就会收到 42001「access_token 已过期」。这一章讲 token 什么时候会失效、失效时返回什么，以及最简单的处理办法：**重新取一次 token，再试一次**。

## 开始之前

- 前面几章你已经会了：
  - 第 2 章：access_token 是什么、为什么要用它；
  - 第 5 章：调 `gettoken` 取 access_token；
  - 第 9 章：判断 `errcode`，以及 40014、41001 是什么意思。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：40 分钟。
- 关于 Secret：本章示例为了简单只用一个 Secret；在真实企业里读成员详情（`user/get`）要用[第 4A 章](第04A章-后台准备三：创建自建应用并取得Secret.md)的自建应用 Secret。

本章的新概念有两个：**有效期**（`expires_in`）和**重试**（retry，失败后把同一个请求再发一次）。

---

## 10.1 token 失效时会收到什么

**白话定义**：`gettoken` 返回的 `expires_in` 是 token 的有效秒数，正常是 7200 秒（2 小时）。过了有效期再用这个 token，企业微信返回 42001；token 本身不对（复制少了字符、被提前作废），返回 40014。两种情况的处理办法相同：重新取一个 token。

| errcode | errmsg 开头 | 全局错误码文档里的说明（内容已转述） | 实测 |
|---|---|---|---|
| 42001 | access_token expired | access_token 已过期，有时效性，需要重新获取一次 | ⚠️ 真实服务器未实测（需要真实企业的 token 等 2 小时）；模拟接口实测 |
| 40014 | invalid access_token | 不合法的 access_token。帮助里列的第一条原因就是 token 已失效，可以重新获取一次 | ✅ 真实服务器（假 token） |

来源：[全局错误码](https://developer.work.weixin.qq.com/document/path/90313)。

42001 和 40014 的区别：

| | 42001 | 40014 |
|---|---|---|
| token 是不是企业微信发的 | 是，只是过期了 | 不一定：可能是假的、拼错的，也可能是被作废的真 token |
| 常见原因 | 程序运行超过 2 小时 | 复制时少了字符；token 类型用错；企业微信提前让 token 失效 |
| 处理办法 | 重新取 token | 重新取 token；重新取了还是 40014，检查 token 是怎么拼进网址的 |

官方 [获取access_token](https://developer.work.weixin.qq.com/document/path/91039) 文档还写了一句：企业微信可能出于运营需要**提前**让 access_token 失效，开发者应该实现失效时重新获取的逻辑（内容已转述）。所以不能只靠「记住 2 小时」来判断，要看返回的错误码。

**用在什么场景**：

| 场景 | 要不要处理过期 |
|---|---|
| 读 5 个人、改 1 个部门，几秒到几分钟跑完 | 不用。每次运行都重新取 token，一定在有效期内 |
| 逐个处理 2000 人，每人还要读详情、改字段、加标签，跑几个小时 | 要。按本章第 2 步，遇到 42001 / 40014 重新取一次 |
| 程序跑一整天，定时同步人事系统 | 要。而且应该缓存 token（10.4），本教程不展开 |

**什么时候不该用重试**：

| 情况 | 为什么 |
|---|---|
| 错误码是 40013、40001（企业 ID 或 Secret 错） | 重试多少次结果都一样，应该改配置 |
| 重新取 token 后还是 42001 / 40014 | 不是过期的问题，再重试只会浪费调用次数。本章只重试**一次** |
| 取 token 本身失败了 | 直接结束程序。官方说明，Secret 错误多次会导致这个 IP 被禁用一小时（10.4） |

## 10.2 原理：短程序用不完，长程序会遇到过期

![access_token 有效 7200 秒：短程序用不完，长程序会遇到过期](images/ch10-01-token时间线.png)

本教程每个程序开头都取一次 token。程序从启动到结束只有几秒，token 的 2 小时根本用不完。所以前 9 章不处理过期，也没有问题。

运行时间超过 2 小时的程序，中途某一次调用会收到 42001。这时不需要从头再来，只要：

```mermaid
graph TB
    A["用当前 token 调接口"] --> B{"errcode 是<br/>42001 或 40014 吗"}
    B -- 不是 --> E{"errcode 是 0 吗"}
    B -- 是 --> C["重新调 gettoken<br/>换成新 token"]
    C --> D["用新 token<br/>把这次调用再做一遍"]
    D --> E
    E -- 是 --> F["继续处理下一个"]
    E -- 不是 --> G["打印返回，结束程序"]
```

重试后不管结果如何，都按第 9 章的标准写法判断 `errcode`：成功就继续，还失败就结束。这样最多只多调一次 `gettoken`，不会陷入「取 token、失败、再取 token」的死循环。

## 10.3 接口的原始格式

本章不涉及新接口，用的是第 5 章的 `gettoken` 和第 14 章的 `user/get`。只看 `gettoken` 返回里和有效期有关的字段：

```
GET https://qyapi.weixin.qq.com/cgi-bin/gettoken?corpid=ID&corpsecret=SECRET
```

```json
{
  "errcode": 0,
  "errmsg": "ok",
  "access_token": "accesstoken000001",
  "expires_in": 7200
}
```

| 字段 | 类型 | 说明 |
|---|---|---|
| access_token | 字符串 | 调用凭证。官方说明最长 512 字节 |
| expires_in | 数字 | 有效秒数，正常是 7200 |

格式依据官方文档 [获取access_token](https://developer.work.weixin.qq.com/document/path/91039)。token 过期后调任何接口，返回的都是第 9 章那种错误格式，只是 `errcode` 是 42001。

## 10.4 官方建议缓存 token，本教程为什么不做

官方 [获取access_token](https://developer.work.weixin.qq.com/document/path/91039) 文档的注意事项里写着（内容已转述）：

- 开发者需要**缓存** access_token，用于后续接口调用；
- **不能频繁调用** `gettoken`，否则会受到频率拦截；
- token 失效或过期时，需要重新获取。

全局错误码 45009 的帮助里还补充了两条（来源：[全局错误码](https://developer.work.weixin.qq.com/document/path/90313)，内容已转述）：

- access_token 取到之后可以用 2 小时，要在服务端做好缓存；
- 取 token 时如果 Secret 错误多次，同一个 IP 会被禁用一小时。

「缓存」（cache）的意思是：取到 token 后存起来（存在内存、文件或数据库里），下次要用时先看存的那个还在不在有效期内，在就直接用，不再调 `gettoken`。

本教程**只说明、不实现**缓存，原因是：

| 本教程的程序 | 调 gettoken 的次数 |
|---|---|
| 每运行一次 | 开头 1 次，加上中途过期时每 2 小时 1 次 |
| 你一天手动运行 20 次 | 约 20 次 |

一天几十次远不算「频繁」。官方 [访问频率限制](https://developer.work.weixin.qq.com/document/path/90312) 文档没有单独写 `gettoken` 的次数上限，只写了每个企业调用单个接口不超过 1 万次/分、15 万次/小时（第 12 章详细讲）。⚠️ `gettoken` 的具体拦截阈值未核实。

需要缓存的是另一类程序：**每处理一个请求就取一次 token** 的长期运行程序。比如一个 WebForm 网站，每打开一个页面就调一次 `gettoken`，访问量一大就会被拦截。那种情况应该把 token 存在 `Application` 或静态变量里，过期前复用。这超出了本教程「控制台程序、代码最简」的范围。

## 10.5 第 1 步：看看 token 过期后会怎样

真实的 token 要等 2 小时才过期。模拟接口有一个开关 `MOCK_TOKEN_TTL`，可以把有效期改成 3 秒，用来演示过期。模拟接口是本书实测用的本地服务（README「怎样验证的」），`MOCK_…` 开关是启动它时设的环境变量，你的 C# 代码不用改；你连真实企业时没有这些开关，看本书给出的实测输出即可。第 11、12 章的 `MOCK_DELAY`、`MOCK_RATE_LIMIT` 等开关也是这样。

### 建项目

在 VS 2026 里新建控制台应用，项目名称 `Ch10Demo`，位置 `D:\wecom-study`，框架选「.NET 10.0」（步骤同第 5 章）。⚠️ VS 界面操作未实机验证（沙箱里没有 VS）。命令行建项目：

```
PS D:\wecom-study> dotnet new console -n Ch10Demo
```

### 代码

```csharp
// Ch10Demo\Program.cs（第 1 步：看看 token 过期后会怎样）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 连模拟接口演示用；真实企业里 user/get 要换成自建应用的 Secret（第 14 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token，顺便看看有效期 expires_in
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;
Console.WriteLine($"取得 access_token，有效期 {syncJson["expires_in"]} 秒");

// ② 马上用它读一个成员
var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={syncToken}&userid=zhangsan");
if ((int)user!["errcode"]! != 0) { Console.WriteLine(user.ToJsonString()); return; }
Console.WriteLine($"第 1 次读取：{user["name"]}");

// ③ 等 5 秒，再用同一个 token 读一次
await Task.Delay(TimeSpan.FromSeconds(5));
user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={syncToken}&userid=zhangsan");
if ((int)user!["errcode"]! != 0) { Console.WriteLine(user.ToJsonString()); return; }
Console.WriteLine($"5 秒后第 2 次读取：{user["name"]}");
```

### 运行结果

```
PS D:\wecom-study\Ch10Demo> dotnet run
```

模拟接口实测，有效期是默认的 7200 秒：

```
取得 access_token，有效期 7200 秒
第 1 次读取：张三
5 秒后第 2 次读取：张三
```

模拟接口实测，打开开关 `MOCK_TOKEN_TTL=3`（有效期 3 秒）：

```
取得 access_token，有效期 3 秒
第 1 次读取：张三
{"errcode":42001,"errmsg":"access_token expired, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=42001"}
```

⚠️ 真实服务器的 42001 未实测，`errmsg` 开头 `access_token expired` 是按模拟接口写的，真实服务器的原文未核实。

### 拆解

| 代码 / 现象 | 说明 |
|---|---|
| `syncJson["expires_in"]` | 有效秒数。真实服务器正常是 7200。只是打印，所以直接放进插值，不用 `(int)` 转换（第 9 章 9.6 节） |
| `await Task.Delay(TimeSpan.FromSeconds(5))` | 让程序等 5 秒，不占 CPU。用来模拟「程序跑了很久」 |
| 第 2 次读取得到 42001 | 同一个 token，3 秒前能用，现在不能用了。程序在第 9 章的标准判断那里停下 |

## 10.6 第 2 步：重新取一次 token，再试一次

把取 token 的几行写成一个本地函数 `GetToken()`，因为程序开头和过期重试时都要用。在逐个读成员的循环里，遇到 42001 或 40014 就调一次 `GetToken()`，然后把这个人重新读一遍。

`Program.cs` 整个替换成：

```csharp
// Ch10Demo\Program.cs（第 2 步：token 不能用了就重新取一次，再试一次）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 连模拟接口演示用；真实企业里 user/get 要换成自建应用的 Secret（第 14 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 程序开始时取一次 token
string? syncToken = await GetToken();
if (syncToken == null) return;

// ② 逐个读成员。读的时候 token 可能过期
string[] userIds = ["zhangsan", "lisi", "wangwu", "zhaoliu", "sunqi"];
foreach (var id in userIds)
{
    var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={syncToken}&userid={id}");
    int errcode = (int)user!["errcode"]!;

    // ③ 42001 过期、40014 无效：重新取一次 token，用新 token 把这个人再读一次
    if (errcode == 42001 || errcode == 40014)
    {
        Console.WriteLine($"{id}：token 不能用了（{errcode}），重新取 token 后重试");
        syncToken = await GetToken();
        if (syncToken == null) return;
        user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={syncToken}&userid={id}");
    }

    // ④ 重试以后还不是 0，就不是 token 的问题了，按第 9 章的写法结束
    if ((int)user!["errcode"]! != 0) { Console.WriteLine(user.ToJsonString()); return; }
    Console.WriteLine($"{user["userid"]}  {user["name"]}");

    await Task.Delay(TimeSpan.FromSeconds(2));   // 演示用：假装每个人要处理 2 秒，正式程序删掉这一行
}

// 取 token 的几行写成本地函数，因为开头和重试时都要用
async Task<string?> GetToken()
{
    var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
    if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return null; }
    Console.WriteLine($"取得 access_token，有效期 {syncJson["expires_in"]} 秒");
    return (string)syncJson["access_token"]!;
}
```

### 运行结果（模拟接口实测，`MOCK_TOKEN_TTL=3`）

```
取得 access_token，有效期 3 秒
zhangsan  张三
lisi  李四
wangwu：token 不能用了（42001），重新取 token 后重试
取得 access_token，有效期 3 秒
wangwu  王五
zhaoliu  赵六
sunqi：token 不能用了（42001），重新取 token 后重试
取得 access_token，有效期 3 秒
sunqi  孙七
```

模拟接口收到的请求（实测记录，顺序如下）：

```
GET /cgi-bin/gettoken?corpid=ww1234567890abcdef&corpsecret=...
GET /cgi-bin/user/get?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef&userid=zhangsan
GET /cgi-bin/user/get?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef&userid=lisi
GET /cgi-bin/user/get?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef&userid=wangwu
GET /cgi-bin/gettoken?corpid=ww1234567890abcdef&corpsecret=...
GET /cgi-bin/user/get?access_token=MOCK_ACCESS_TOKEN_0002_0123456789abcdef&userid=wangwu
GET /cgi-bin/user/get?access_token=MOCK_ACCESS_TOKEN_0002_0123456789abcdef&userid=zhaoliu
GET /cgi-bin/user/get?access_token=MOCK_ACCESS_TOKEN_0002_0123456789abcdef&userid=sunqi
GET /cgi-bin/gettoken?corpid=ww1234567890abcdef&corpsecret=...
GET /cgi-bin/user/get?access_token=MOCK_ACCESS_TOKEN_0003_0123456789abcdef&userid=sunqi
```

每人之间等 2 秒，token 3 秒过期，所以读到王五时第 1 个 token 过期了，读到孙七时第 2 个也过期了。5 个人一个没少，`wangwu`、`sunqi` 各读了两次，第二次用的是新 token。⚠️ 真实企业的输出未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `async Task<string?> GetToken()` | 本地函数（local function，写在方法里面的函数），可以直接用外面的 `http`、`corpId`、`syncSecret`。取失败时打印返回并返回 `null`。写在文件末尾，前面照样能调用 |
| `async`、`Task<string?>` | 函数里面用了 `await`，函数前面就要加 `async`；返回类型写成 `Task<string?>`，调用时 `await GetToken()` 取出里面的 `string?`。顶级语句不用自己写 `async`（第 5 章），自己写的函数要写。`await` 见第 6 章 6.5 节 |
| `string? syncToken` | 取失败时是 `null`，所以声明成 `string?`（第 6 章 6.6 节） |
| `["zhangsan", "lisi", …]` | C# 12 的集合表达式（collection expression），给数组赋值时和 `{ "zhangsan", … }` 效果一样 |
| `if (syncToken == null) return;` | 取 token 失败就结束程序，不再重试（10.1「什么时候不该用重试」） |
| `errcode == 42001 \|\| errcode == 40014` | 按数字判断，不按 `errmsg` 的文字判断（第 9 章） |
| `syncToken = await GetToken();` | **把新 token 存回 `syncToken` 变量**，后面的人都用新的。漏了赋值见 10.7 改坏 1 |
| 重试后再判断一次 `errcode` | 重试只做一次。重试后还不是 0，说明不是 token 的问题 |
| `await Task.Delay(...)` 那一行 | 只是为了演示过期，正式程序删掉 |

这个写法每个需要 token 的调用都要套一层判断。本教程的批量程序一般只有一两个调用在循环里，套一层还看得清。调用多了想合并成一个通用方法，那是封装的事，本教程不做。

## 10.7 改坏一处试试

### 改坏 1：重新取了 token，但没存回变量

把 `syncToken = await GetToken();` 改成 `await GetToken();`：

```csharp
        await GetToken();
```

运行结果（模拟接口实测，`MOCK_TOKEN_TTL=3`）：

```
取得 access_token，有效期 3 秒
zhangsan  张三
lisi  李四
wangwu：token 不能用了（42001），重新取 token 后重试
取得 access_token，有效期 3 秒
{"errcode":42001,"errmsg":"access_token expired, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=42001"}
```

新 token 取到了，但重试时网址里拼的还是旧 token，还是 42001。因为只重试一次，程序打印后结束，没有死循环。

### 改坏 2：去掉重试

把整个 `if (errcode == 42001 || errcode == 40014) { ... }` 删掉。运行结果（模拟接口实测，`MOCK_TOKEN_TTL=3`）：

```
取得 access_token，有效期 3 秒
zhangsan  张三
lisi  李四
{"errcode":42001,"errmsg":"access_token expired, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=42001"}
```

只读了 2 个人就停了。放到真实环境里，就是一个跑了 2 小时的程序在中途停下，后面的人都没处理。

### 改坏 3：token 一开始就是错的

在 ① 下面那行 `if (syncToken == null) return;` 后面加一行（循环里的那一行不动），模拟 token 复制错了或被作废：

```csharp
syncToken = "abc123";
```

运行结果（模拟接口实测，默认有效期）：

```
取得 access_token，有效期 7200 秒
zhangsan：token 不能用了（40014），重新取 token 后重试
取得 access_token，有效期 7200 秒
zhangsan  张三
lisi  李四
wangwu  王五
zhaoliu  赵六
sunqi  孙七
```

40014 也走了重试，换成新 token 后后面的人都正常。用假 token `abc123` 调真实服务器返回的正是 40014（✅ 真实服务器，见第 9 章）。

## 10.8 出错了怎么办

| errcode / 现象 | 原因 | 处理办法 | 实测 |
|---|---|---|---|
| 42001 access_token expired | token 超过有效期 | 重新取 token，再试一次 | ⚠️ 真实服务器未实测；模拟接口实测 |
| 40014 invalid access_token | token 不对或被提前作废 | 重新取 token，再试一次；还不行就检查网址拼接 | ✅ 真实服务器 |
| 重新取 token 后还是 42001 | 重试时用的还是旧 token | 检查有没有把新 token 赋值回变量（10.7 改坏 1） | ✅ 模拟接口 |
| 40013 / 40001 | 企业 ID 或 Secret 错 | 改配置，不要重试 | ✅ 真实服务器（40013）；40001 ⚠️ 未实测 |
| 45009 | 调用太频繁，例如循环里每次都调 `gettoken` | 见第 12 章 | ⚠️ 未实测 |

---

## 🧱 类比

access_token 很像 ASP.NET 的 **Session**。用户登录后服务器给一个会话，默认 20 分钟不活动就过期；过期了用户再点页面，就被要求重新登录。

| 企业微信 | ASP.NET WebForm |
|---|---|
| `gettoken` 取 token | 用户登录，服务器建 Session |
| `expires_in` 7200 秒 | `<sessionState timeout="20">` |
| 42001 | `Session["UserId"]` 变成 null，跳回登录页 |
| 重新取 token 后重试 | 自动重新登录，再提交一次刚才的表单 |

区别是：Session 不活动才过期，access_token 从取到那一刻起算，一直在用也会到点过期。

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 程序跑了两个多小时后停在 42001 | 只在开头取了一次 token | 遇到 42001 / 40014 时重新取一次再试（10.6） |
| 重新取了 token，还是 42001 | 新 token 没存回变量 | `syncToken = await GetToken();`（10.7 改坏 1） |
| 写成 `while` 循环一直重试，日志刷满 45009 | Secret 错了或接口被拦截，重试不会好 | 只重试一次，重试后还失败就结束 |
| 每次调接口前都调一次 `gettoken`「保证不过期」 | 官方明确说不能频繁调 `gettoken`，会被频率拦截 | 开头取一次，过期时再取 |
| 按 `errmsg.Contains("expired")` 判断过期 | 40014 的 errmsg 里没有 expired，会漏掉；errmsg 也可能调整 | 按 `errcode` 判断 42001 和 40014 |

## 🎯 动手练习

### 练习 1：统计重新取了几次 token

改第 2 步的程序：去掉「token 不能用了」和「取得 access_token」这两行提示，最后输出一行 `读完 N 人，中途重新取了 M 次 token`。开头那一次不算。

**验收标准**（连模拟接口，`MOCK_TOKEN_TTL=3`）：

- 先输出 5 行「账号  姓名」，最后一行是 `读完 5 人，中途重新取了 2 次 token`；
- 有效期是默认的 7200 秒时，最后一行是 `重新取了 0 次`。

卡住了看文末参考答案。

## 📌 一句话总结

token 有效 7200 秒，遇到 42001 或 40014 就重新取一次，再试一次。

## 下一章

前面的错误都是企业微信「回答了，但说不行」。如果连回答都没收到，比如网络断了、服务器太慢，程序会怎样？第 11 章讲网络异常和超时。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：在循环外面放一个计数器，每次在重试分支里取到新 token 后加 1；`GetToken()` 里不再打印成功提示。

```csharp
// Ch10Demo\Program.cs（练习 1 参考答案：最后报告重新取了几次 token）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 连模拟接口演示用；真实企业里 user/get 要换成自建应用的 Secret（第 14 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

string? syncToken = await GetToken();
if (syncToken == null) return;

int refreshCount = 0;   // 重新取 token 的次数，不算开头那一次
string[] userIds = ["zhangsan", "lisi", "wangwu", "zhaoliu", "sunqi"];
foreach (var id in userIds)
{
    var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={syncToken}&userid={id}");
    int errcode = (int)user!["errcode"]!;
    if (errcode == 42001 || errcode == 40014)
    {
        syncToken = await GetToken();
        if (syncToken == null) return;
        refreshCount++;
        user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={syncToken}&userid={id}");
    }
    if ((int)user!["errcode"]! != 0) { Console.WriteLine(user.ToJsonString()); return; }
    Console.WriteLine($"{user["userid"]}  {user["name"]}");

    await Task.Delay(TimeSpan.FromSeconds(2));   // 演示用
}
Console.WriteLine($"读完 {userIds.Length} 人，中途重新取了 {refreshCount} 次 token");

async Task<string?> GetToken()
{
    var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
    if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return null; }
    return (string)syncJson["access_token"]!;
}
```

模拟接口实测输出（`MOCK_TOKEN_TTL=3`）：

```
zhangsan  张三
lisi  李四
wangwu  王五
zhaoliu  赵六
sunqi  孙七
读完 5 人，中途重新取了 2 次 token
```

不打开开关（有效期 7200 秒）时，最后一行是 `读完 5 人，中途重新取了 0 次 token`（模拟接口实测）。
