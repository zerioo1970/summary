# 第 8 章 自己指定群 ID

## 这一章解决什么问题

第 7 章建群时没写 chatid，服务器给了一个 `wrMockChat000001` 这样的编号。这种编号有两个麻烦：看不出是哪个群；运行几次程序就建几个群。

`appchat/create` 允许你**自己指定 chatid**。这一章讲 chatid 能用哪些字符、怎样从业务数据（比如项目编号）定一个命名规则，以及怎样在调接口之前先在本地把格式检查一遍。

## 开始之前

- 前面几章你已经会了：
  - 第 6 章：判断 errcode，不是 0 就停；
  - 第 7 章：用 `appchat/create` 建群，知道 name、owner、userlist 三个字段。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：40 分钟。

本章的新概念有两个：**chatid 的字符规则**、**命名规则**。正则表达式你在 WebForm 的 `RegularExpressionValidator` 里用过，这里用的是同一套写法，不算新概念。

> ⚠ 和第 7 章一样，本章的程序会在你的企业里真的建群。自己指定的 chatid 一旦用过就不能再用来建群，测试时在 chatid 后面加 `test` 之类的后缀，正式的编号留给正式的群。

---

## 8.1 为什么要自己指定

![系统生成的 chatid 和自己指定的 chatid](images/ch08-01-系统生成和自己指定.png)

| | 不写 chatid（第 7 章） | 自己指定（本章） |
|---|---|---|
| chatid 长什么样 | 服务器生成，看不出含义 | 你定的，例如 `proj2027001` |
| 以后怎样找到这个群 | 只能查自己存的记录 | 知道项目编号就能算出 chatid |
| 程序重复运行 | 每次都多建一个群 | 第二次返回 86215「会话ID已经存在」，不会多建 |
| 什么时候适合 | 群和业务数据没有一一对应关系，比如临时的活动群 | 一个项目一个群、一个部门一个群这类一一对应的情况 |

**命名规则**（naming rule）就是「从业务数据算出 chatid 的公式」。本章用的规则是：

```
chatid = "proj" + 项目编号
```

项目编号 `2027001` 的群，chatid 就是 `proj2027001`。部门通知群可以用 `dept` + 部门编号，值班群可以用 `duty` + 年月。前缀让人一眼看出群的类型，也避免不同类型的编号撞在一起（项目 2027001 和部门 2027001 是两个不同的群）。

注意：**能算出 chatid，不等于不用存**。算得出编号，不代表知道这个群建没建过、群名是什么、现在还用不用。第 9 章照样要把 chatid 存进数据库。

## 8.2 规则：chatid 能用哪些字符

官方文档对 chatid 的要求（[创建群聊会话](https://developer.work.weixin.qq.com/document/path/90245)，内容已转述）：

| 规则 | 内容 |
|---|---|
| 字符 | 只允许 0-9、a-z、A-Z。横线、下划线、空格、中文都不行 |
| 长度 | 最长 32 个字符 |
| 唯一 | 不能和已有的群重复 |

![chatid 的三条规则，本地能查两条](images/ch08-02-chatid的规则.png)

前两条只看 chatid 本身，程序在本地就能检查；第三条要看企业里已经有哪些群，只有服务器知道。

还有两件文档没说清楚的事：

| 问题 | 现状 | 本书的做法 |
|---|---|---|
| 纯数字的 chatid 行不行 | 全局错误码里有一个 86206「数字 chatid 过大」，说明纯数字的 chatid 可能被当成数字处理（⚠ 未核实） | chatid 一律用字母开头，比如 `proj2027001`，不用 `2027001` |
| 区分大小写吗 | `Proj2027001` 和 `proj2027001` 算不算同一个群，文档没写（⚠ 未核实） | chatid 一律用小写字母 |

## 8.3 第 1 步：用项目编号生成 chatid

建项目 `Ch08Demo`（方法同第 7 章），`Program.cs` 整个替换成：

```csharp
// Ch08Demo\Program.cs（第 1 步：用项目编号生成 chatid）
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

// ② 业务数据：项目编号和项目名（实际项目里从立项表读出来）
string projectNo = "2027001";
string projectName = "2027年彩超新品项目";

// 命名规则：proj + 项目编号。以后只要知道项目编号，就能算出这个群的 chatid
string chatId = "proj" + projectNo;

// ③ 建群时把 chatid 一起传过去
var resp = await http.PostAsJsonAsync($"appchat/create?access_token={token}", new
{
    name = projectName + "群",
    owner = "zhangsan",
    userlist = new[] { "zhangsan", "lisi", "wangwu" },
    chatid = chatId,
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;
Console.WriteLine($"建群成功，chatid：{result["chatid"]}（自己算的是 {chatId}）");
```

### 运行

```
PS D:\wecom-chat\Ch08Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
{"errcode":0,"errmsg":"ok","chatid":"proj2027001"}
建群成功，chatid：proj2027001（自己算的是 proj2027001）
```

**看到什么算对**：返回的 chatid 和你自己算出来的一模一样。

模拟接口收到的请求体：

```
{"name":"2027年彩超新品项目群","owner":"zhangsan","userlist":["zhangsan","lisi","wangwu"],"chatid":"proj2027001"}
```

⚠ 真实企业的成功输出未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `string chatId = "proj" + projectNo;` | 命名规则写在这一行。以后要找这个项目的群，用同一个公式就能算出来 |
| `chatid = chatId,` | 匿名对象里多一个 `chatid` 属性，JSON 里就多一个 `"chatid":"proj2027001"`。左边的 `chatid` 是 JSON 字段名（全小写），右边的 `chatId` 是 C# 变量 |
| `result["chatid"]` | 自己指定时，返回的 chatid 就是你传的那个 |
| 项目名拼群名 `projectName + "群"` | 群名和 chatid 都从业务数据来，代码里不再手写 |

## 8.4 第 2 步：建群前检查格式

第 1 步把 chatid 原样交给服务器。如果项目编号里混进了横线（比如有人录成 `2027-001`），要等服务器返回 86001 才知道，而且 86001 只说「chatid 不合法」，不说哪里不合法。

第 2 步在调接口**之前**先用正则表达式检查一遍。`Program.cs` 整个替换成：

```csharp
// Ch08Demo\Program.cs（第 2 步：建群前先在本地检查 chatid 的格式）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

string projectNo = "2027001";
string projectName = "2027年彩超新品项目";
string chatId = "proj" + projectNo;

// ① 先检查格式：只能是 0-9、a-z、A-Z，1 到 32 个字符。
//    不合格就不调接口，省得浪费一次调用，也能告诉用户具体哪里不对
if (!Regex.IsMatch(chatId, "^[0-9a-zA-Z]{1,32}$"))
{
    Console.WriteLine($"chatid 不合格：{chatId}（{chatId.Length} 个字符）");
    Console.WriteLine("只能用数字和英文字母，最长 32 个字符");
    return;
}
Console.WriteLine($"chatid 格式检查通过：{chatId}");

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ② 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ③ 建群（和第 1 步一样）
var resp = await http.PostAsJsonAsync($"appchat/create?access_token={token}", new
{
    name = projectName + "群",
    owner = "zhangsan",
    userlist = new[] { "zhangsan", "lisi", "wangwu" },
    chatid = chatId,
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
Console.WriteLine($"建群成功，chatid：{result["chatid"]}");
```

### 运行结果（模拟接口实测）

```
chatid 格式检查通过：proj2027001
建群成功，chatid：proj2027001
```

**看到什么算对**：先出现「格式检查通过」，然后建群成功。

### 拆解

| 代码 | 作用 |
|---|---|
| `using System.Text.RegularExpressions;` | `Regex` 在这个命名空间里，控制台项目的隐式 using 里没有它 |
| `^[0-9a-zA-Z]{1,32}$` | `^` 开头、`$` 结尾，中间是 1 到 32 个数字或字母。一条正则同时查了 8.2 节的前两条规则。和 WebForm `RegularExpressionValidator` 的 `ValidationExpression` 写法一样 |
| 检查放在取 token 之前 | 格式不对就不必连服务器了。一个程序里先做便宜的检查，再做花时间的调用 |
| 输出 `chatId.Length` | 太长时直接告诉你有几个字符，不用自己数 |
| 本地检查查不了重复 | 第三条规则只有服务器知道，所以第 ③ 步的 errcode 检查照样要有 |

一个细节：.NET 的 `$` 也能匹配字符串末尾的一个换行符，所以 `"proj2027001\n"` 也能通过这条正则。chatid 从文本文件或 Excel 里读出来时，先 `Trim()` 一下。

## 8.5 改坏一处试试

### 改坏 1：chatid 带横线

把第 1 步的命名规则改成 `string chatId = "proj-" + projectNo;`，chatid 变成 `proj-2027001`。

第 1 步（没有本地检查）的运行结果（模拟接口实测）：

```
{"errcode":86001,"errmsg":"invalid chatid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=86001"}
```

86001 是「参数 chatid 不合法」。同样的改动放到第 2 步，运行结果（模拟接口实测）：

```
chatid 不合格：proj-2027001（12 个字符）
只能用数字和英文字母，最长 32 个字符
```

本地就拦下来了，没有调接口，提示也比 86001 具体。下划线、空格、中文都是一样的结果。

### 改坏 2：超过 32 个字符

把项目编号改成 29 位的 `20270010000000000000000000000`，chatid 变成 33 个字符。

第 1 步的运行结果（模拟接口实测）：

```
{"errcode":86205,"errmsg":"chatid too long, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=86205"}
```

86205 是「字符串 chatid 过长」。第 2 步的运行结果（模拟接口实测）：

```
chatid 不合格：proj20270010000000000000000000000（33 个字符）
只能用数字和英文字母，最长 32 个字符
```

定命名规则时算一下最长能有多长：前缀 4 个字符 + 编号最长几位，加起来不超过 32。

### 改坏 3：chatid 和已有的群重复

模拟接口启动时已经有一个 `proj2026` 群（2026年超声项目群）。把项目编号改成 `"2026"`，chatid 变成 `proj2026`。

第 1 步、第 2 步的运行结果都是（模拟接口实测，第 2 步多一行「格式检查通过」）：

```
{"errcode":86215,"errmsg":"chatid already exists, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=86215"}
```

86215 是「会话ID已经存在」。格式没有问题，本地检查拦不住，只有服务器知道这个 chatid 用过了。这时**群不会被修改**：群名、成员都还是原来的。想改原来的群，用第 13–16 章的 `appchat/update`。

> 三个 86xxx 错误码都是用模拟接口演示的：模拟接口按官方错误码表返回，真实服务器 ⚠ 未实测。用 curl 带假 token 发 chatid 为 `proj-2027` 的请求，真实服务器返回的仍然是 40014（✅ 真实服务器）：凭证不对时它不检查 chatid。

## 8.6 什么时候不该自己指定

| 情况 | 问题 | 怎么办 |
|---|---|---|
| 业务编号可能会变（比如项目改编号、部门合并） | chatid 建群后**不能改**（4 个接口里没有改 chatid 的），编号变了，公式算出来的就不是原来的群了 | 用不会变的编号（数据库主键、立项流水号）；或者不自己指定，只靠第 9 章存的记录找群 |
| 编号里有中文、横线、斜杠 | 直接拼不合格 | 换一个只有字母数字的编号；不要自己发明替换规则（把 `-` 去掉），容易撞车：`20-27` 和 `2-027` 去掉横线都是 `2027` |
| 同一个业务对象要建多个群 | 一个公式只能算出一个 chatid | 规则里加区分的部分，比如 `proj2027001a`、`proj2027001b`；或者干脆不自己指定 |
| 测试时反复建群 | 用过的 chatid 不能再用来建群，正式编号被测试占掉了 | 测试用的 chatid 加后缀，比如 `proj2027001t1` |

## 8.7 出错了怎么办

| errcode | 含义 | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 86001 | 参数 chatid 不合法 | 有横线、下划线、空格、中文，或者是空字符串 | 只用数字和字母；建群前用正则检查 | 模拟接口；真实服务器 ⚠ 未实测 |
| 86205 | 字符串 chatid 过长 | 超过 32 个字符 | 缩短前缀或编号 | 模拟接口；真实服务器 ⚠ 未实测 |
| 86206 | 数字 chatid 过大 | 可能是用了纯数字的 chatid（⚠ 触发条件未核实，模拟接口没有实现） | chatid 用字母开头 | ⚠ 未实测 |
| 86215 | 会话ID已经存在 | 这个 chatid 建过群了；或者程序运行了两次 | 确认是不是同一个群：是就不用再建；不是就换 chatid | 模拟接口；真实服务器 ⚠ 未实测 |
| 40014 | 不合法的 access_token | token 不对 | 重新调 `gettoken` | ✅ 真实服务器 |
| 40013 | 不合法的企业 ID | 企业 ID 写错。第 2 步连真实服务器时，先输出「格式检查通过」，再在 gettoken 停下 | 到管理后台「我的企业」复制 | ✅ 真实服务器 |

错误码含义取自官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)，内容已转述。

---

## 🧱 类比

自己指定 chatid，就像在 SQL Server 里不用 `IDENTITY`，改用**业务主键**：

| 群聊会话 | SQL Server |
|---|---|
| 不写 chatid，服务器生成 | `Id INT IDENTITY` 自增主键 |
| 自己指定 `proj2027001` | `ProjectNo VARCHAR(32) PRIMARY KEY`，插入时自己给值 |
| 86215 会话ID已经存在 | 违反主键约束（错误 2627） |
| 本地正则检查 | `CHECK (ProjectNo NOT LIKE '%[^0-9a-zA-Z]%')`，只不过放在程序里提前做 |
| 业务编号会变就不要做 chatid | 会变的字段不要做主键，这条你在数据库设计里早就熟悉了 |

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 86001，chatid 看起来没问题 | 里面有一个横线、下划线或空格；或者从 Excel 复制时带了不可见的空格 | 建群前用 `^[0-9a-zA-Z]{1,32}$` 检查，读进来的值先 `Trim()` |
| 正式上线时 86215 | 测试时已经用这个 chatid 建过群 | 测试用的 chatid 加后缀，不要占用正式编号 |
| 程序运行两遍，第二遍报错退出 | 第二遍 chatid 已存在，返回 86215 | 把 86215 当成「群已经有了」单独处理（练习 2） |
| 项目改了编号，按公式算出的 chatid 找不到群 | chatid 建群后不能改 | 用不会变的编号做 chatid；第 9 章把 chatid 和业务数据存在一起 |
| 两个不同的项目算出了同一个 chatid | 把横线之类的字符去掉后撞车了 | 不要自己发明替换规则，换一个本来就只有字母数字的编号 |

## 🎯 动手练习

### 练习 1：部门编号 + 年份

两个部门各建一个当年的通知群，chatid 规则是「部门编号 + 年份」，年份用 2027：

| 部门编号 | 部门 | 成员（第一个人当群主） |
|---|---|---|
| sales | 销售部 | zhangsan、lisi |
| hd-01 | 华东区 | wangwu、zhaoliu |

**验收标准**：

- 销售部输出 `销售部：建群成功，chatid：sales2027`，群名是「销售部2027年通知群」；
- 华东区的编号有横线，输出 `华东区：chatid hd-012027 不合格，跳过`，**不调接口**；
- 华东区不合格不影响销售部，两行都要输出。

### 练习 2：同一个 chatid 建两次

用 `proj2027001` 连续建两次群（模拟「程序不小心运行了两遍」）。

**验收标准**：

- 第 1 次输出 `第 1 次：建群成功，chatid：proj2027001`；
- 第 2 次输出 `第 2 次：群已存在（chatid proj2027001），不再重复建`，而不是一串错误 JSON；
- 其他错误码照样输出原始返回。

卡住了看文末参考答案。

## 📌 一句话总结

chatid 只能用字母数字、最长 32 个字符；按规则自己定，建群前先在本地检查。

## 下一章

不管是服务器生成的还是自己算的，chatid 都要存下来。第 9 章讲 [把 chatid 存进 SQL Server](ch09-save-chatid.md)。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：把部门数据放进一个元组数组，逐个拼 chatid、检查、建群。不合格或建群失败都用 `continue` 跳到下一个部门，不用 `return`。

`(Code: "sales", Name: "销售部", Members: …)` 是 C# 7 起有的**命名元组**（tuple，几个值打成一组，不用为它定义类），用 `d.Code`、`d.Name` 按名字取值，相当于一行临时数据。

```csharp
// Ch08Demo\Program.cs（练习 1 参考答案：部门编号 + 年份拼成 chatid）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 两个部门：编号、名称、成员。华东区的编号里有横线，拼出来的 chatid 不合格
int year = 2027;
var depts = new[]
{
    (Code: "sales", Name: "销售部", Members: new[] { "zhangsan", "lisi" }),
    (Code: "hd-01", Name: "华东区", Members: new[] { "wangwu", "zhaoliu" }),
};

foreach (var d in depts)
{
    string chatId = d.Code + year;           // 例如 sales2027
    if (!Regex.IsMatch(chatId, "^[0-9a-zA-Z]{1,32}$"))
    {
        Console.WriteLine($"{d.Name}：chatid {chatId} 不合格，跳过");
        continue;                            // 一个不合格不影响下一个
    }

    var resp = await http.PostAsJsonAsync($"appchat/create?access_token={token}", new
    {
        name = $"{d.Name}{year}年通知群",
        owner = d.Members[0],
        userlist = d.Members,
        chatid = chatId,
    }, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"{d.Name}：{result.ToJsonString()}"); continue; }
    Console.WriteLine($"{d.Name}：建群成功，chatid：{result["chatid"]}");
}
```

模拟接口实测输出：

```
销售部：建群成功，chatid：sales2027
华东区：chatid hd-012027 不合格，跳过
```

`d.Code + year` 是字符串加整数，C# 会把 2027 转成文字再拼接。`userlist = d.Members` 要写全，只写 `d.Members` 的话 JSON 字段名会变成 `members`，服务器找不到 `userlist`。

### 练习 2 参考答案

思路：先把 errcode 取出来放进变量，再分三种情况：0 是成功，86215 是群已经在了，其他才是真的出错。

```csharp
// Ch08Demo\Program.cs（练习 2 参考答案：同一个 chatid 建两次）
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

string chatId = "proj2027001";

// ② 同样的请求发两次，模拟「程序不小心运行了两遍」
for (int i = 1; i <= 2; i++)
{
    var resp = await http.PostAsJsonAsync($"appchat/create?access_token={token}", new
    {
        name = "2027年彩超新品项目群",
        owner = "zhangsan",
        userlist = new[] { "zhangsan", "lisi", "wangwu" },
        chatid = chatId,
    }, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    int errcode = (int)result!["errcode"]!;

    // ③ 86215 单独处理：群已经在了，不算程序出错
    if (errcode == 0)
        Console.WriteLine($"第 {i} 次：建群成功，chatid：{chatId}");
    else if (errcode == 86215)
        Console.WriteLine($"第 {i} 次：群已存在（chatid {chatId}），不再重复建");
    else
        Console.WriteLine($"第 {i} 次：建群失败 {result.ToJsonString()}");
}
```

模拟接口实测输出：

```
第 1 次：建群成功，chatid：proj2027001
第 2 次：群已存在（chatid proj2027001），不再重复建
```

注意 86215 只说明「这个 chatid 用过了」，不说明那个群就是你想要的群（群名、成员可能不一样）。要确认，用第 11 章的 `appchat/get` 查一下。
