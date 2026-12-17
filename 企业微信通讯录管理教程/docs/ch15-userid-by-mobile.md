# 第 15 章 用手机号查账号

## 这一章解决什么问题

公司的人事系统里有每个员工的工号、姓名、手机号，但没有企业微信的账号（userid）。你要把两边对起来，比如给人事系统里的某个人改企业微信资料，第一步就是知道他在企业微信里的账号。这一章用 `user/getuserid` 接口，**按手机号查出账号**。

## 开始之前

- 前面几章你已经会了：
  - 第 5 章：调 `gettoken` 拿 access_token；
  - 第 7 章：用 `PostAsJsonAsync` 发 POST 请求，请求体用匿名对象；
  - 第 9 章：判断 `errcode` 是不是 0；
  - 第 14 章：用 `user/get` 按账号读详情。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：40 分钟。

本章的新概念有一个：**把「查不到」当成正常结果处理**。

---

## 15.1 这个接口是做什么的

**白话定义**：`user/getuserid`（手机号获取userid）传一个手机号，返回企业微信里手机号是它的那个人的账号。一次查一个手机号。

**用在什么场景**：

| 场景 | 为什么用它 |
|---|---|
| 人事系统和企业微信对账：人事系统只有手机号 | 手机号在两边都有，而且在企业微信里不能重复，可以当连接键 |
| 新员工入职前，先看看企业微信里有没有这个人 | 查不到（46004）再用第 17 章新增，避免重复建人 |
| 员工打电话来说「企业微信里我的职务不对」 | 按来电号码查出账号，再用第 18 章修改 |

**什么时候不该用它**：

| 情况 | 应该用什么 |
|---|---|
| 已经知道账号 | 直接用第 14 章的 `user/get` |
| 要把全公司几百人一次性对上 | 本章的办法也能做，但每人调一次。人很多、又不确定手机号准不准时，先整理好数据（练习 1），因为查错太多会被限制调用（15.3） |
| 人事系统里只有邮箱 | 第 16 章的 `user/get_userid_by_email` |
| 想反过来：按账号查手机号 | `user/get`（第 14 章），但新建的自建应用读不到手机号 |

## 15.2 原理：手机号为什么能当连接键

![人事系统只有手机号：用手机号当「连接键」对上企业微信账号](images/ch15-01-用手机号对上账号.png)

企业微信规定同一个企业里成员的手机号不能重复（新增或修改时重复会报 60104，第 17 章会遇到），所以一个手机号**最多对上一个人**。这和 SQL 里两张表按一个唯一列做 `JOIN` 是一回事，只是右边那张表在企业微信的服务器上，只能一行一行地问。

查询的结果只有两种正常情况：

```mermaid
graph TB
    A["人事系统里的一个手机号"] --> B["POST user/getuserid"]
    B --> C{"errcode"}
    C -- 0 --> D["对上了<br/>返回 userid"]
    C -- 46004 --> E["企业微信里没有这个人<br/>记下来，接着查下一个"]
    C -- 其他 --> F["调用出错<br/>停下来查原因"]
```

46004 不是程序的错，是数据的结果（这个人还没加进企业微信，或者手机号变了）。它和 40014、45009 这类「调用本身出错」要分开处理：前者记下来接着查，后者继续查下去也是错，应该停。

## 15.3 接口的原始格式

### 请求

```
POST https://qyapi.weixin.qq.com/cgi-bin/user/getuserid?access_token=ACCESS_TOKEN
```

请求体：

```json
{
  "mobile": "13800000003"
}
```

| 参数 | 位置 | 必填 | 说明 |
|---|---|---|---|
| access_token | 网址 | 是 | 调用凭证 |
| mobile | 请求体 | 是 | 成员在企业微信通讯录里的手机号，长度 5~32 个字节 |

**手机号的格式**：这个接口的文档只写了长度。新增成员的文档里写着：中国大陆手机号可以不带 `+86`，其他国家或地区必须带国际区号（[创建成员](https://developer.work.weixin.qq.com/document/path/90195)，内容已转述）。所以：

| 号码 | 怎么传 |
|---|---|
| 中国大陆手机号 | 11 位数字，例如 `13800000003`。本教程统一这样传 |
| 境外手机号 | 带国际区号，例如官方示例里的写法 `+86 13800000000`（区号、空格、号码） |
| 带空格、横线的大陆号码，如 `138 0000 0003` | 先整理成 11 位数字再传（练习 1） |

⚠️ 大陆号码写成 `+86 13800000003` 能不能查到同一个人，未核实（需要真实企业）。统一传 11 位数字最稳妥。

**权限**：应用要对这个成员有查看权限。官方的「通讯录同步接口调整」停用的查询接口列表里**没有**这个接口，所以本章用通讯录同步的 Secret；自建应用的 Secret 也可以，但只能查到它可见范围里的人。⚠️ 用通讯录同步 Secret 从新 IP 调用，未实机验证。

**限制**：官方文档提醒，要保证手机号正确，**查错的次数超过企业人数上限的 20%，会导致 1 天内不能调用**（[手机号获取userid](https://developer.work.weixin.qq.com/document/path/95402)，内容已转述）。比如企业人数上限是 500，一天查错 100 次左右就可能被限。所以：

- 格式明显不对的号码，不要拿去查；
- 查到 46004 不要反复重试同一个号码。

被限制时返回哪个错误码，文档没写，⚠️ 未核实。

### 返回

```json
{
  "errcode": 0,
  "errmsg": "ok",
  "userid": "wangwu"
}
```

| 字段 | 类型 | 说明 |
|---|---|---|
| errcode | 数字 | 0 成功；46004 表示查无此人 |
| errmsg | 字符串 | 错误说明 |
| userid | 字符串 | 成员账号。查不到时没有这个字段 |

## 15.4 第 1 步：用一个手机号查账号

建一个控制台项目 `Ch15Demo`（做法同第 13 章），`Program.cs` 整个替换成：

```csharp
// Ch15Demo\Program.cs（第 1 步：用一个手机号查账号）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 这个接口不在通讯录同步的停用名单里，新 IP 能否调用未实机验证，见 15.3

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② POST，手机号放在请求体里（不是网址里）
string mobile = "13800000003";
var resp = await http.PostAsJsonAsync($"user/getuserid?access_token={token}", new { mobile });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());

// ③ 46004 是「查无此人」，属于正常的业务结果，和其他错误分开处理
int errcode = (int)result["errcode"]!;
if (errcode == 0)
    Console.WriteLine($"手机号 {mobile} 的账号是 {result["userid"]}");
else if (errcode == 46004)
    Console.WriteLine($"企业微信里没有手机号是 {mobile} 的人");
else
    Console.WriteLine($"调用出错：{errcode}");
```

### 运行

```
PS D:\wecom-study\Ch15Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
{"errcode":0,"errmsg":"ok","userid":"wangwu"}
手机号 13800000003 的账号是 wangwu
```

模拟接口收到的请求是：

```
POST /cgi-bin/user/getuserid?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"mobile":"13800000003"}
```

⚠️ 真实企业的成功输出未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `new { mobile }` | 匿名对象的简写，等于 `new { mobile = mobile }`，属性名取变量名，变成 `{"mobile":"13800000003"}`。变量名必须正好是 `mobile` |
| 手机号放在请求体里 | 这个接口是 POST，手机号不放网址。放请求体也避免手机号出现在服务器访问日志的网址里 |
| `errcode == 46004` 单独一个分支 | 查无此人是正常结果，和其他错误分开（15.2） |

## 15.5 第 2 步：给人事系统的员工逐个对上账号

实际工作中你要查的是一批人。下面用一个数组假装是人事系统查出来的数据，逐个查，最后列出企业微信里没有的人。

`Program.cs` 整个替换成：

```csharp
// Ch15Demo\Program.cs（第 2 步：给人事系统的员工逐个对上账号）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ① 假装这是从人事系统查出来的：工号、姓名、手机号
var employees = new[]
{
    (No: "E001", Name: "张三", Mobile: "13800000001"),
    (No: "E002", Name: "李四", Mobile: "13800000002"),
    (No: "E006", Name: "周八", Mobile: "13900000006"),   // 还没加进企业微信
};

var notFound = new List<string>();
foreach (var e in employees)
{
    var resp = await http.PostAsJsonAsync($"user/getuserid?access_token={token}", new { mobile = e.Mobile });
    var r = await resp.Content.ReadFromJsonAsync<JsonNode>();
    int errcode = (int)r!["errcode"]!;

    if (errcode == 0)
        Console.WriteLine($"{e.No}\t{e.Name}\t{e.Mobile}\t→ {r["userid"]}");
    else if (errcode == 46004)
        notFound.Add($"{e.No} {e.Name} {e.Mobile}");
    else
    {
        // ② 其他错误（token、权限、频率）继续查下去也是错，直接停
        Console.WriteLine($"{e.No} 查询出错，程序停止：{r.ToJsonString()}");
        return;
    }
}

Console.WriteLine($"共 {employees.Length} 人，对上 {employees.Length - notFound.Count} 人，企业微信里没有 {notFound.Count} 人：");
foreach (var x in notFound)
    Console.WriteLine("  " + x);
```

### 运行结果（模拟接口实测）

```
E001	张三	13800000001	→ zhangsan
E002	李四	13800000002	→ lisi
共 3 人，对上 2 人，企业微信里没有 1 人：
  E006 周八 13900000006
```

### 拆解

| 代码 | 作用 |
|---|---|
| `(No: "E001", Name: "张三", Mobile: "…")` | C# 的命名元组，临时放三列数据，不用专门定义类。实际项目里这里换成从 SQL Server 读出来的数据 |
| `new { mobile = e.Mobile }` | 这次变量名不是 `mobile`，所以要写出属性名 |
| 46004 → `notFound.Add` | 记下来接着查 |
| 其他 errcode → `return` | token 错、没权限、频率超限时，后面的人也一定会错，接着查只会增加出错次数 |

## 15.6 改坏一处试试

### 改坏 1：手机号里带空格

把第 1 步的手机号改成 `"138 0000 0003"`（人事系统里常见的写法）。运行结果（模拟接口实测）：

```
{"errcode":46004,"errmsg":"user no exist, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=46004"}
企业微信里没有手机号是 138 0000 0003 的人
```

模拟接口按原样比较手机号，所以查不到。⚠️ 真实服务器会不会自动去掉空格，未核实。不管它会不会，查之前自己整理成 11 位数字（练习 1）：既不依赖服务器的处理方式，也不会白白增加出错次数。

### 改坏 2：不判断 errcode，直接取 userid

把第 ③ 步整段换成一行：

```csharp
Console.WriteLine($"手机号 {mobile} 的账号是 {result["userid"]}");
```

再把手机号改成企业微信里没有的 `"13900000006"`。运行结果（模拟接口实测）：

```
{"errcode":46004,"errmsg":"user no exist, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=46004"}
手机号 13900000006 的账号是 
```

查不到时返回里没有 `userid` 字段，`result["userid"]` 是 `null`，放进 `$"…"` 里就是空，程序不报错。如果这个空账号再被拿去调 `user/update`，就会报另一个莫名其妙的错。

### 改坏 3：access_token 拼错

把 `access_token=` 写成 `acess_token=`。真实服务器的返回（用 curl 实测）：

```
{"errcode":41001,"errmsg":"access_token missing, hint: [1797436501184591201663906], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=41001"}
```

第 2 步的程序遇到这种错误会在第一个人就停下来，不会把后面的人都查一遍。

## 15.7 出错了怎么办

| errcode | errmsg（开头部分） | 原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 46004 | user no exist | 手机号不在企业通讯录里，或者这个人不在应用的可见范围里 | 当作「查无此人」记下来；不要反复重试 | 模拟接口；真实服务器 ⚠️ 未实测 |
| 41001 | access_token missing | 网址里没有 `access_token` | 检查拼写 | ✅ 真实服务器 |
| 40014 | invalid access_token | access_token 不对 | 重新调 `gettoken` | ✅ 真实服务器 |
| 40013 | invalid corpid | 企业 ID 填错 | 复制正确的企业 ID | ✅ 真实服务器 |
| 不确定 | | 手机号为空或格式不对 | 查之前检查格式 | ⚠️ 未核实（模拟接口返回 60103「手机号码不合法」，这是借用全局错误码，不一定和真实服务器一致） |
| 不确定 | | 查错次数超过人数上限的 20%，1 天内被限制 | 等第二天；先整理数据 | ⚠️ 未核实 |
| 60020 | not allow to access from your ip | IP 不在企业可信IP里 | 按第 4 章添加 | ⚠️ 未实测 |

46004 的含义来自官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)：根据手机号或邮箱查 userid 时，号码不在通讯录里或不在应用可见范围内（内容已转述）。

---

## 🧱 类比

| 企业微信 | SQL Server 里的对应写法 |
|---|---|
| `user/getuserid` | `SELECT UserId FROM WeComUser WHERE Mobile = @mobile` |
| 手机号在企业内不能重复 | `Mobile` 列上有唯一索引 |
| 46004 | 查询返回 0 行，不是异常 |
| 第 2 步逐个查 | 没法 `JOIN` 另一台服务器的表，只能循环里每行查一次 |

和数据库不同的是，企业微信会统计你「查了没结果」的次数，多了就不让查。数据库从来不会因为你 `WHERE` 条件查不到东西而封你一天。

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 明明在企业微信里的人，查出来 46004 | 手机号里带了空格、横线、`86` 前缀，或者这个人不在自建应用的可见范围里 | 先整理成 11 位数字（练习 1）；检查 Secret 的可见范围 |
| 程序跑了一阵，后面全部报错 | 查错太多，触发了「出错超过人数上限 20%」的限制 | 格式不对的不查；46004 不重试；第二天再跑 |
| 打印出的账号是空的 | 没判断 errcode，查不到时没有 `userid` 字段（15.6 改坏 2） | 先判断 errcode |
| 第一个人就 40014，程序却查完了全部 | 遇到非 46004 的错误没有停 | 非 46004 的错误直接停（第 2 步的写法） |

## 🎯 动手练习

### 练习 1：先整理手机号格式再查

人事系统里的手机号有这几种写法：`138 0000 0003`、`138-0000-0004`、`+86 13800000005`、`8613800000002`、`1380000000`（少了一位）。写程序把它们整理成 11 位数字再查；整理后不是 1 开头的 11 位数字的，不查，直接提示格式不对。

**验收标准**：

- 每个号码一行：`原始写法 → 整理后 → 账号`；
- 前 4 个都能查到账号；
- 第 5 个输出「格式不对，没有查询」，并且**没有**为它调接口。

### 练习 2：把对照结果保存成两个 CSV 文件

在第 2 步的基础上，把对上的人保存到 `matched.csv`（工号、姓名、手机号、账号），查不到的保存到 `notfound.csv`（工号、姓名、手机号），用 Excel 打开中文不乱码。

**验收标准**：

- 两个文件第一行是列名；
- 两个文件的数据行数加起来等于员工总数；
- 用 Excel 打开，中文正常显示。

卡住了看文末参考答案。

## 📌 一句话总结

`user/getuserid` 按手机号查账号；46004 是查无此人，先整理号码，别反复查错。

## 下一章

人事系统里没有手机号、只有邮箱时，第 16 章讲 [用邮箱查账号](ch16-userid-by-email.md)。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：先只留数字；13 位且以 86 开头的去掉 86；整理后检查是不是 1 开头的 11 位，不是就跳过，不调接口。

```csharp
// Ch15Demo\Program.cs（练习 1 参考答案：先整理手机号格式再查）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// 人事系统里各种写法的手机号
string[] raw = { "138 0000 0003", "138-0000-0004", "+86 13800000005", "8613800000002", "1380000000" };

foreach (var m in raw)
{
    // ① 只留数字；13 位且以 86 开头的，去掉 86
    string digits = new string(m.Where(char.IsDigit).ToArray());
    if (digits.Length == 13 && digits.StartsWith("86"))
        digits = digits[2..];

    // ② 不是 1 开头的 11 位数字就不查：查错的次数太多会被限制调用（15.3）
    if (digits.Length != 11 || digits[0] != '1')
    {
        Console.WriteLine($"{m}\t→ 格式不对，没有查询");
        continue;
    }

    var resp = await http.PostAsJsonAsync($"user/getuserid?access_token={token}", new { mobile = digits });
    var r = await resp.Content.ReadFromJsonAsync<JsonNode>();
    int errcode = (int)r!["errcode"]!;
    if (errcode == 0)
        Console.WriteLine($"{m}\t→ {digits}\t→ {r["userid"]}");
    else if (errcode == 46004)
        Console.WriteLine($"{m}\t→ {digits}\t→ 企业微信里没有");
    else
    {
        Console.WriteLine($"查询出错，程序停止：{r.ToJsonString()}");
        return;
    }
}
```

模拟接口实测输出：

```
138 0000 0003	→ 13800000003	→ wangwu
138-0000-0004	→ 13800000004	→ zhaoliu
+86 13800000005	→ 13800000005	→ sunqi
8613800000002	→ 13800000002	→ lisi
1380000000	→ 格式不对，没有查询
```

这个整理规则只适合中国大陆手机号。企业里有境外号码的，境外号码要保留国际区号，不能套用这个规则。

### 练习 2 参考答案

思路：对上的和查不到的各放一个列表，第一项是列名；`File.WriteAllLines` 时指定带 BOM 的 UTF-8，Excel 才能认出中文。

```csharp
// Ch15Demo\Program.cs（练习 2 参考答案：对照结果保存成 CSV，查不到的另存一个文件）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

var employees = new[]
{
    (No: "E001", Name: "张三", Mobile: "13800000001"),
    (No: "E002", Name: "李四", Mobile: "13800000002"),
    (No: "E003", Name: "王五", Mobile: "13800000003"),
    (No: "E006", Name: "周八", Mobile: "13900000006"),
    (No: "E007", Name: "吴九", Mobile: "13900000007"),
};

var matched = new List<string> { "工号,姓名,手机号,账号" };
var notFound = new List<string> { "工号,姓名,手机号" };

foreach (var e in employees)
{
    var resp = await http.PostAsJsonAsync($"user/getuserid?access_token={token}", new { mobile = e.Mobile });
    var r = await resp.Content.ReadFromJsonAsync<JsonNode>();
    int errcode = (int)r!["errcode"]!;
    if (errcode == 0)
        matched.Add($"{e.No},{e.Name},{e.Mobile},{r["userid"]}");
    else if (errcode == 46004)
        notFound.Add($"{e.No},{e.Name},{e.Mobile}");
    else
    {
        Console.WriteLine($"查询出错，程序停止：{r.ToJsonString()}");
        return;
    }
}

// UTF-8 带 BOM，Excel 直接打开中文不乱码
var utf8Bom = new System.Text.UTF8Encoding(true);
File.WriteAllLines("matched.csv", matched, utf8Bom);
File.WriteAllLines("notfound.csv", notFound, utf8Bom);
Console.WriteLine($"对上 {matched.Count - 1} 人，已保存到 {Path.GetFullPath("matched.csv")}");
Console.WriteLine($"没有 {notFound.Count - 1} 人，已保存到 {Path.GetFullPath("notfound.csv")}");
```

模拟接口实测输出（沙箱是 Linux，路径是 `/tmp/…` 的形式）：

```
对上 3 人，已保存到 /tmp/wecomrun.9bbt/matched.csv
没有 2 人，已保存到 /tmp/wecomrun.9bbt/notfound.csv
```

`matched.csv`：

```
工号,姓名,手机号,账号
E001,张三,13800000001,zhangsan
E002,李四,13800000002,lisi
E003,王五,13800000003,wangwu
```

`notfound.csv`：

```
工号,姓名,手机号
E006,周八,13900000006
E007,吴九,13900000007
```

在 Windows 上用 `dotnet run` 运行时，文件在项目文件夹里；在 VS 里按 `Ctrl+F5` 运行时在 `bin\Debug\net10.0` 里，以程序输出的路径为准。用 Excel 打开中文正常显示这一点，⚠️ 沙箱里没有 Excel，未实机验证。
