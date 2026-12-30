# 第 6 章 C# 发 GET 请求并读取 JSON

## 这一章解决什么问题

第 5 章的程序里，`GetFromJsonAsync<JsonNode>`、`(int)syncJson["errcode"]!` 这些写法只用没讲。这一章把它们讲清楚：GET 请求的地址是怎样拼出来的，返回的 JSON 怎样按字段名取出字符串、数字和数组，字段不存在时会得到什么。后面每一章读返回值都用这一套写法。

## 开始之前

- 前面几章你已经会了：
  - 第 1 章：程序发请求，企业微信服务器返回 JSON；
  - 第 5 章：建控制台项目，调 `gettoken` 取 access_token。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：50 分钟。
- 关于 Secret：本章示例为了简单只用一个 Secret；在真实企业里读成员详情（`user/get`）要用[第 4A 章](第04A章-后台准备三：创建自建应用并取得Secret.md)的自建应用 Secret。

本章的新概念有三个：**BaseAddress 的拼接规则**、**JsonNode**（JSON 节点，按字段名取值的对象）、**`!` 和 `?`**（可空标记）。

演示用的接口是 `user/get`（读取成员），读示例企业里张三的信息。这一章只用它来演示 GET 请求和取值，返回里每个字段的含义、哪些字段可能读不到，在第 14 章讲。

---

## 6.1 GET 请求是做什么的

**白话定义**：GET 请求（GET request，只读取、不提交数据的 HTTP 请求）把所有参数都写在网址的 `?` 后面，没有请求体。企业微信里「读」一类的接口大多是 GET，比如 `gettoken`、`user/get`、`department/get`。

**用在什么场景**：

| 场景 | 本教程里的例子 |
|---|---|
| 接口文档写的请求方式是 GET | 第 5 章 `gettoken`、第 14 章 `user/get`、第 26 章 `department/get` |
| 参数很少，都是简单的值 | `access_token`、`userid`、部门 `id` 这样一两个参数 |

**什么时候不该用它**：

| 情况 | 应该用什么 |
|---|---|
| 接口文档写的是 POST | 用第 7 章的 `PostAsJsonAsync`。方法不对，接口不会按你想的处理 |
| 要提交一组数据（新增成员、修改成员） | 企业微信这类接口都是 POST，数据放在请求体里（第 7、8 章） |
| 返回的不是 JSON，是文件 | `GetFromJsonAsync` 会在解析 JSON 时出错。下载文件的做法见第 46 章 |

## 6.2 原理：从网址到 C# 的值

一个 GET 请求从发出到取出值，经过下面几步：

```mermaid
graph TB
    A["相对地址<br/>user/get?access_token=…&userid=zhangsan"] --> B["和 BaseAddress 拼成完整地址"]
    B --> C["HttpClient 发 GET 请求"]
    C --> D["服务器返回 JSON 文本"]
    D --> E["GetFromJsonAsync 解析成 JsonNode"]
    E --> F["按字段名取出节点"]
    F --> G["(string)、(int) 转成 C# 的值"]
```

`GetFromJsonAsync<JsonNode>` 一个方法做了中间三步：发请求、检查 HTTP 状态码、把返回的文本解析成 `JsonNode`。HTTP 状态码不是 2xx（比如 403、404）时，它不解析，直接抛出 `HttpRequestException`（第 5 章改坏 3 见过）。

解析出来的 `JsonNode` 像一个字典，按字段名取值；取出来的还是 JSON 节点，要转换一下才是 C# 的 `string`、`int`：

![JsonNode 按字段名取值](images/ch06-02-JsonNode按字段名取值.png)

## 6.3 第 1 步：BaseAddress 和相对地址怎样拼

第 5 章说 BaseAddress 末尾的 `/` 不能少。这一步不发请求，只把四种写法拼出来的地址打印出来，看看差在哪。

`HttpClient` 发请求前，用 `new Uri(BaseAddress, 相对地址)` 拼出完整地址。下面的程序直接调用这个构造函数：

```csharp
// Ch06Demo\Program.cs（第 1 步：看 BaseAddress 和相对地址拼出来的完整地址）
// HttpClient 发请求前，用 new Uri(BaseAddress, 相对地址) 拼出完整地址，这里不发请求，只看拼的结果
string[] baseAddresses = { "https://qyapi.weixin.qq.com/cgi-bin/", "https://qyapi.weixin.qq.com/cgi-bin" };
string[] relatives = { "gettoken?corpid=ID", "/gettoken?corpid=ID" };

foreach (var b in baseAddresses)
    foreach (var r in relatives)
        Console.WriteLine($"{b,-38} + {r,-20} = {new Uri(new Uri(b), r)}");
```

实测输出：

```
https://qyapi.weixin.qq.com/cgi-bin/   + gettoken?corpid=ID   = https://qyapi.weixin.qq.com/cgi-bin/gettoken?corpid=ID
https://qyapi.weixin.qq.com/cgi-bin/   + /gettoken?corpid=ID  = https://qyapi.weixin.qq.com/gettoken?corpid=ID
https://qyapi.weixin.qq.com/cgi-bin    + gettoken?corpid=ID   = https://qyapi.weixin.qq.com/gettoken?corpid=ID
https://qyapi.weixin.qq.com/cgi-bin    + /gettoken?corpid=ID  = https://qyapi.weixin.qq.com/gettoken?corpid=ID
```

**`$"…"` 是什么**：字符串插值（string interpolation），字符串前面加 `$`，`{}` 里写变量或表达式，运行时换成它的值，相当于 `string.Format("{0} + {1}", b, r)` 的简写。本教程拼网址（`$"gettoken?corpid={corpId}…"`）和打印结果都用它，参数直接写在要出现的位置，不用数 `{0}`、`{1}` 的顺序。`{b,-38}` 里逗号后面的 `-38` 表示占 38 个字符宽、左对齐，只是为了让输出排成整齐的列；冒号后面还可以写格式，例如第 12 章的 `{秒数:F1}` 表示保留 1 位小数，规则和 `string.Format` 一样。去掉开头的 `$`，`{b,-38}` 会被当成普通文字原样打印出来，不会换成值。

只有第一行对，另外三行的 `cgi-bin` 都丢了：

![BaseAddress 拼接规则](images/ch06-01-BaseAddress拼接规则.png)

| 规则 | 原因 |
|---|---|
| 相对地址以 `/` 开头，BaseAddress 的路径整段作废 | `/` 开头表示「从网站根目录开始」，和网页里 `<a href="/x">` 一样 |
| BaseAddress 末尾没有 `/`，最后一段 `cgi-bin` 被替换 | 没有 `/` 时，`cgi-bin` 被当成「文件名」，相对地址替换掉文件名，和网页里 `<a href="x">` 一样 |

这是 `Uri` 类按网址标准（RFC 3986）拼接的结果，不是 `HttpClient` 的毛病。做过 WebForm 的话，可以把 BaseAddress 想成「当前页面的地址」：当前页面是 `/cgi-bin/`（一个目录）时，相对链接 `gettoken` 指向 `/cgi-bin/gettoken`；当前页面是 `/cgi-bin`（一个文件）时，相对链接指向同级的 `/gettoken`。

**本教程统一写法**：BaseAddress 末尾带 `/`，相对地址开头不带 `/`。

## 6.4 演示接口：user/get 的原始格式

### 请求

```
GET https://qyapi.weixin.qq.com/cgi-bin/user/get?access_token=ACCESS_TOKEN&userid=USERID
```

| 参数 | 位置 | 必填 | 说明 |
|---|---|---|---|
| access_token | 网址 | 是 | 第 5 章取得的调用凭证 |
| userid | 网址 | 是 | 成员账号，不区分大小写 |

### 返回（节选本章用到的字段）

```json
{
  "errcode": 0,
  "errmsg": "ok",
  "userid": "zhangsan",
  "name": "张三",
  "department": [1, 2],
  "mobile": "13800000001",
  "main_department": 2
}
```

| 字段 | JSON 类型 | 本章怎样取 |
|---|---|---|
| name | 字符串 | `(string)user["name"]!` |
| mobile | 字符串（虽然全是数字） | `(string)user["mobile"]!` |
| department | 数字数组 | `user["department"]!.AsArray()` |
| main_department | 数字 | `(int)user["main_department"]!` |

完整的返回字段和权限说明见第 14 章，格式依据官方文档 [读取成员](https://developer.work.weixin.qq.com/document/path/90196)（内容已转述）。

## 6.5 第 2 步：读取张三的信息

用第 5 章的 `Ch05Demo` 项目，或者按第 5 章的步骤新建一个 `Ch06Demo` 项目。`Program.cs` 整个替换成：

```csharp
// Ch06Demo\Program.cs（第 2 步：GET 读取张三的信息，按字段名取值）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 连模拟接口演示用；真实企业里 user/get 要换成自建应用的 Secret（第 14 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token（第 5 章）
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ② GET 请求：参数都在网址里。这里只用 user/get 演示怎样取值，字段含义见第 14 章
var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={syncToken}&userid=zhangsan");
if ((int)user!["errcode"]! != 0) { Console.WriteLine(user.ToJsonString()); return; }

// ③ 字符串字段：(string) 转成 C# 的 string
string name = (string)user["name"]!;
string mobile = (string)user["mobile"]!;
Console.WriteLine($"姓名：{name}，手机：{mobile}");

// ④ 数字字段：(int) 转成 C# 的 int
int mainDept = (int)user["main_department"]!;
Console.WriteLine($"主部门：{mainDept}");

// ⑤ 数组字段：AsArray() 以后可以 foreach，也可以用 [0] 按下标取
var departments = user["department"]!.AsArray();
Console.WriteLine($"所在部门有 {departments.Count} 个，第一个是 {(int)departments[0]!}");
foreach (var d in departments)
    Console.WriteLine($"  部门 {(int)d!}");

// ⑥ 返回里没有的字段：得到 null，不报错。转成 string? 才能装得下 null
string? nickname = (string?)user["nickname"];
Console.WriteLine($"nickname 是 null 吗：{nickname == null}");
```

### 运行

```
PS D:\wecom-study\Ch06Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
姓名：张三，手机：13800000001
主部门：2
所在部门有 2 个，第一个是 1
  部门 1
  部门 2
nickname 是 null 吗：True
```

模拟接口收到的两个请求（`SHOWMOCK=1` 实测）。中文 Secret 在网址里被自动编码成了 `%E9%80%9A…`：

```
GET /cgi-bin/gettoken?corpid=ww1234567890abcdef&corpsecret=%E9%80%9A%E8%AE%AF%E5%BD%95%E5%90%8C%E6%AD%A5%E7%9A%84Secret
GET /cgi-bin/user/get?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef&userid=zhangsan
```

⚠️ 真实企业的成功输出未实机验证。模拟接口默认不区分 Secret，所以这里用通讯录同步的 Secret 也能读到全部字段；真实企业里不是这样（本章「开始之前」的提醒）。到了真实企业，`user/get` 要换成**自建应用的 Secret**（[第 4A 章](第04A章-后台准备三：创建自建应用并取得Secret.md)）：通讯录同步的 Secret 从新的可信 IP（过去 90 天没用过的 IP）调不了读取成员（全局错误码 48009 说的就是这件事，`user/get` 是不是返回 48009 ⚠️ 未核实）；换成自建应用以后，2022 年 6 月 20 日以后新建的应用读不到手机号等字段，上面输出里的手机号会是空的。两件事都在第 14 章 14.2 讲。

### 拆解

| 代码 | 作用 |
|---|---|
| `GetFromJsonAsync<JsonNode>(…)` | 发 GET 请求，返回解析好的 `JsonNode?`。`<JsonNode>` 告诉它解析成什么类型。本教程不为 JSON 定义类，统一用 `JsonNode` |
| `user["name"]` | 按字段名取出一个 JSON 节点，类型是 `JsonNode?` |
| `(string)user["name"]!` | 把节点转成 C# 的 `string`。只能用在 JSON 字符串上 |
| `(int)user["main_department"]!` | 把节点转成 C# 的 `int`。只能用在 JSON 数字上 |
| `user["department"]!.AsArray()` | 把节点当作数组，得到 `JsonArray`，有 `Count`，能 `foreach`，能用 `[0]` 取第一个 |
| `(int)d!` | 数组里的每个元素也是 `JsonNode?`，同样要转换 |
| `(string?)user["nickname"]` | 返回里没有 `nickname` 这个字段，`user["nickname"]` 得到 `null`，不报错。转成 `string?` 才能装下 `null` |

`(string)`、`(int)` 是 `JsonNode` 定义的**显式转换**（explicit conversion，写了括号才转换）。它在运行时检查 JSON 的类型：字符串只能转 `string`，数字只能转 `int`、`long` 等，类型不对就抛异常（改坏 2）。这和 `SqlDataReader` 的 `GetInt32()` 在列不是整数时报错是一样的道理。

为什么一定要写 `(string)`、`(int)`：`user["name"]` 得到的是 JSON 节点（`JsonNode`），不是 C# 的 `string`，就像 `row["Name"]` 得到的是 `object`，要转一下才能赋给 `string` 变量。去掉 `(string)` 写成 `string name = user["name"]!;`，编译不通过，因为 `JsonNode` 不能自动（隐式）转成 `string`（⚠️ 这一条按编译规则写，未单独实测）。`(string)` 和 `(string?)` 遇到 null 节点时都得到 null，不抛异常，区别只是写给编译器和读代码的人看的「这里可能没有值」（6.6）；`(int)` 遇到 null 节点会抛异常（改坏 1）。

**`await` 是什么**：`GetFromJsonAsync` 这类名字以 `Async` 结尾的方法不直接返回结果，先返回一个「将来会完成的任务」（`Task<JsonNode?>`）。`await` 等这个任务完成，再把里面的 `JsonNode?` 取出来赋给变量。为什么这里需要：`GetFromJsonAsync`、`PostAsJsonAsync` 只有异步版本，等网络回答时不占着线程（第 7 章 7.5 节的新旧写法对照表）。去掉 `await`，变量拿到的是 `Task` 而不是 `JsonNode`，后面取字段时编译报错；不接返回值的调用还能编译通过，但请求可能根本没发出去，两种情况的实测见 [第 7 章 7.6 节改坏 3](第07章-C＃发POST请求.md)。顶级语句里能直接写 `await`，原因见第 5 章 5.5 节的拆解。

## 6.6 `!` 和 `?` 是什么意思

项目文件里 `Nullable` 是 `enable`（第 5 章），编译器会检查「这个值可能是 null 吗」。`user["name"]` 的类型是 `JsonNode?`，带 `?` 表示**可能是 null**：字段可能不存在，编译器不知道 JSON 里有什么。

| 写法 | 意思 | 运行时做什么 |
|---|---|---|
| `JsonNode?`、`string?` | 这个变量可以是 null | 什么都不做，只是给编译器看的标记 |
| `user["name"]!` | 告诉编译器「我确定这里不是 null」，不要再警告 | **什么都不做**。如果实际是 null，后面照样出错（改坏 1） |
| `user["xx"]?["yy"]` | `?.`、`?[]`：左边是 null 就不往下取，整个结果是 null | 左边为 null 时跳过，不抛异常 |
| `a ?? "默认值"` | 左边是 null 就用右边的值 | 用在字段可能不存在的地方（练习 2） |

为什么代码里到处是 `!`：取 `name`、`errcode` 这些一定存在的字段时，写 `!` 让编译器不再给出「可能为 null」的警告。去掉 `!` 程序照样能编译运行，只是多一堆警告（第 9 章 9.8 节改坏 1 能看到其中一条 CS8602）。`!` 不会帮你检查，字段名写错了它也不会报错。

`syncJson!["errcode"]!` 里有两个 `!`，各管一处：第一个说 `syncJson` 本身不是 null（`GetFromJsonAsync` 返回的是 `JsonNode?`），第二个说取出来的 `errcode` 节点不是 null。

**`?.` 和 `??` 什么时候需要、去掉会怎样**：

| 写法 | 为什么需要 | 去掉会怎样 |
|---|---|---|
| `Console.ReadLine()?.Trim()` | `ReadLine()` 在输入结束时返回 null，`?.` 让整个表达式得到 null，不抛异常（第 20 章确认删除时用这个写法） | 写成 `Console.ReadLine().Trim()`，遇到 null 抛 `NullReferenceException` |
| `(string?)user["english_name"] ?? "（无）"` | 字段可能不存在，`??` 把 null 换成默认值（练习 2） | 变量里是 null，打印出来是空的，看不出是「没有这个字段」 |

两个也常连着用：`Console.ReadLine()?.Trim() ?? ""`（第 41 章），先防 null 出错，再把 null 换成空字符串。

**本教程的约定**：

| 字段 | 写法 |
|---|---|
| 接口文档里一定返回的字段（`errcode`、成功时的 `access_token`） | `(int)node["errcode"]!` |
| 可能没有的字段 | `(string?)node["xx"]`，再用 `?? 默认值` 或判断 `== null` |

## 6.7 改坏一处试试

### 改坏 1：字段名写错

先把 `user["name"]` 写成 `user["Name"]`，首字母大写：

```csharp
string name = (string)user["Name"]!;
```

模拟接口实测，输出**和原来一模一样**，照样是 `姓名：张三`。原因是 `GetFromJsonAsync` 默认用 Web 设置（`JsonSerializerOptions.Web`），里面打开了「属性名不区分大小写」，它解析出来的 `JsonNode` 按字段名取值时也不区分大小写。实测还发现：同一段 JSON 用 `JsonNode.Parse(…)` 解析，`["Name"]` 就取不到，得到 `null`。所以不要依赖这个行为，字段名照抄文档，全部小写。

再把 `main_department` 写成 C# 习惯的 `mainDepartment`，这次是真的写错了：

```csharp
int mainDept = (int)user["mainDepartment"]!;
```

模拟接口实测输出：

```
姓名：张三，手机：13800000001
Unhandled exception. System.NullReferenceException: Object reference not set to an instance of an object.
   at System.Text.Json.Nodes.JsonNode.op_Explicit(JsonNode value)
   at Program.<Main>$(String[] args) in /tmp/wecomrun.N2Ky/Program.cs:line 25
   at Program.<Main>(String[] args)
```

JSON 里没有 `mainDepartment` 字段，`user["mainDepartment"]` 得到 `null`。`!` 只是让编译器闭嘴，不做检查，`null` 一路传到 `(int)` 转换里，抛出 `NullReferenceException`。堆栈里的 `JsonNode.op_Explicit` 就是 `(int)` 这个显式转换。看到这一行，先检查字段名的拼写。

如果写错的是字符串字段，比如 `(string)user["mobil"]!`，不会抛异常，得到的是 `null`，输出里手机号是空的。这种情况更难发现。

### 改坏 2：把字符串字段转成 int

手机号全是数字，想当然地转成 `int`：

```csharp
int mobile = (int)user["mobile"]!;
```

模拟接口实测输出：

```
Unhandled exception. System.InvalidOperationException: An element of type 'String' cannot be converted to a 'System.Int32'.
   at System.Text.Json.ThrowHelper.ThrowInvalidOperationException_NodeUnableToConvertElement(JsonValueKind valueKind, Type destinationType)
   at System.Text.Json.Nodes.JsonValueOfElement.GetValue[TypeToConvert]()
   at Program.<Main>$(String[] args) in /tmp/wecomrun.nW5u/Program.cs:line 21
   at Program.<Main>(String[] args)
```

异常信息说得很清楚：JSON 里这个元素是 `String`（带引号的 `"13800000001"`），不能转成 `Int32`。`(int)` 不会帮你把字符串解析成数字。反过来也一样，把数字字段 `main_department` 转成 `(string)`，实测得到 `An element of type 'Number' cannot be converted to a 'System.String'.`。

先看 JSON 里有没有引号，再决定用 `(string)` 还是 `(int)`。手机号本来就该当字符串处理：开头可能是 `+86`，11 位数字也超出了 `int` 的范围。

### 改坏 3：BaseAddress 末尾少了 /

```csharp
var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin") };
```

连真实服务器实测（✅ 真实服务器）：

```
Unhandled exception. System.Net.Http.HttpRequestException: Response status code does not indicate success: 403 (Forbidden).
   at System.Net.Http.HttpResponseMessage.EnsureSuccessStatusCode()
   at System.Net.Http.Json.HttpClientJsonExtensions.<FromJsonAsyncCore>g__Core|12_0[TValue,TJsonOptions](HttpClient client, Task`1 responseTask, Boolean usingResponseHeadersRead, CancellationTokenSource linkedCTS, Func`4 deserializeMethod, TJsonOptions jsonOptions, CancellationToken cancellationToken)
   at Program.<Main>$(String[] args) in /tmp/wecomrun.K1ti/Program.cs:line 11
   at Program.<Main>(String[] args)
```

按 6.3 的规则，请求发到了 `https://qyapi.weixin.qq.com/gettoken`，和第 5 章改坏 3 漏写 `cgi-bin` 的结果一样。相对地址写成 `/gettoken?…` 也是同样的结果。

## 6.8 出错了怎么办

| 现象或 errcode | 原因 | 处理办法 | 实测 |
|---|---|---|---|
| `NullReferenceException`，堆栈里有 `JsonNode.op_Explicit` | 字段名写错，取到 null 后又做了 `(int)` 转换 | 对照接口文档检查字段名 | ✅ 模拟接口 |
| `InvalidOperationException: An element of type 'String' cannot be converted…` | JSON 类型和转换类型不一致 | 带引号的用 `(string)`，不带引号的数字用 `(int)` | ✅ 模拟接口 |
| `HttpRequestException … 403 (Forbidden)` | 地址拼错，`cgi-bin` 丢了 | BaseAddress 末尾带 `/`，相对地址开头不带 `/` | ✅ 真实服务器 |
| 40014 invalid access_token | access_token 不对 | 重新调 `gettoken` 取 | ✅ 真实服务器（curl 带假 token） |
| 41001 access_token missing | 网址里没有 `access_token` 参数 | 检查 `?access_token=` 的拼写 | ✅ 真实服务器（curl 不带 token） |
| 60111 userid not found | 账号不存在 | 确认账号，第 14 章 | ⚠️ 未实测（模拟接口返回 60111，错误码含义按官方全局错误码「UserID不存在」） |

`user/get` 不带 access_token 时，真实服务器实测返回里除了 `errcode`、`errmsg`，还带了几个空数组：

```
{"errcode":41001,"errmsg":"access_token missing, hint: [1797436929598873128279849], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=41001","department":[],"order":[],"is_leader_in_dept":[],"direct_leader":[]}
```

所以出错时 `department` 字段**存在**，只是空数组。不先判断 `errcode` 就取 `department`，会误以为这个人不在任何部门。这就是每次取值前先判断 `errcode` 的原因（第 9 章）。

---

## 🧱 类比

`JsonNode` 按字段名取值，和 ADO.NET 的 `DataRow` 按列名取值几乎一样：

| JsonNode | DataRow |
|---|---|
| `user["name"]` | `row["Name"]`，得到 `object` |
| `(string)user["name"]!` | `(string)row["Name"]` |
| `(int)user["main_department"]!` | `(int)row["MainDept"]`，列不是 int 时抛 `InvalidCastException` |
| 字段不存在得到 `null` | 列不存在抛 `ArgumentException`（这一点不一样） |
| `GetFromJsonAsync` 解析的结果不区分大小写 | `DataRow` 按列名取值默认也不区分大小写 |

最大的区别在第四行：`DataRow` 列名写错立刻报错，`JsonNode` 字段名写错只是得到 `null`，错误会拖到后面才暴露。

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 程序崩溃，提示 403 (Forbidden) | BaseAddress 末尾没写 `/`，或相对地址开头多了 `/` | 按 6.3 的统一写法 |
| 某个字段总是空的，没有报错 | 字符串字段名写错，取到 null（改坏 1） | 对照接口文档检查字段名；第一次调接口先打印整个返回看看 |
| 手机号、账号转 `(int)` 时抛异常 | JSON 里是字符串（改坏 2） | 手机号、账号、部门名一律用 `(string)` |
| 用 `ToJsonString()` 打印整个返回，中文变成了 `\u5F20\u4E09` | 默认的 JSON 写法把非英文字符转义了，这是合法的 JSON，`\u5F20\u4E09` 就是「张三」（实测） | 只是显示问题，不影响取值。要看中文，按字段取出来再打印 |
| 出错时以为「这个人不在任何部门」 | 出错的返回里也带了空的 `department` 数组 | 先判断 `errcode` 是不是 0 |

## 🎯 动手练习

### 练习 1：张三在每个部门是不是负责人

`user/get` 的返回里有 `is_leader_in_dept` 数组，和 `department` 一一对应，1 表示在这个部门是负责人，0 表示不是。输出张三在每个部门的情况。

**验收标准**：

- 输出两行：`部门 1：不是负责人`、`部门 2：是负责人`（模拟接口的数据）；
- 部门号和是否负责人都从返回里取，不写死。

### 练习 2：字段不存在时显示默认值

读李四（`userid=lisi`）的信息，输出职务 `position` 和英文名 `english_name`。返回里没有某个字段时，显示 `（无）`。

**验收标准**：

- 输出 `职务：销售员` 和 `英文名：（无）`（模拟接口的数据里没有 `english_name`）；
- 程序不抛异常。

卡住了看文末参考答案。

## 📌 一句话总结

`JsonNode` 按字段名取节点，再用 `(string)`、`(int)` 转成 C# 的值。

## 下一章

GET 请求的参数都在网址里。要把一组数据交给企业微信时，用 POST 请求把 JSON 放在请求体里。第 7 章讲 `PostAsJsonAsync`。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：两个数组下标相同的元素说的是同一个部门，所以用 `for` 按下标同时取两个数组，不用 `foreach`。

```csharp
// Ch06Demo\Program.cs（练习 1 参考答案：列出张三在每个部门是不是负责人）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 连模拟接口演示用；真实企业里 user/get 要换成自建应用的 Secret（第 14 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={syncToken}&userid=zhangsan");
if ((int)user!["errcode"]! != 0) { Console.WriteLine(user.ToJsonString()); return; }

// 两个数组一一对应：department[i] 是部门号，is_leader_in_dept[i] 是在这个部门是不是负责人
var departments = user["department"]!.AsArray();
var leaders = user["is_leader_in_dept"]!.AsArray();
for (int i = 0; i < departments.Count; i++)
{
    string role = (int)leaders[i]! == 1 ? "是负责人" : "不是负责人";
    Console.WriteLine($"部门 {(int)departments[i]!}：{role}");
}
```

模拟接口实测输出：

```
部门 1：不是负责人
部门 2：是负责人
```

### 练习 2 参考答案

思路：字段不存在时 `(string?)` 转换得到 `null`，`??` 把 `null` 换成 `（无）`。这里不能写 `(string)user["english_name"]!`，那样得到的是 `null`，不是 `（无）`。

```csharp
// Ch06Demo\Program.cs（练习 2 参考答案：字段不存在时显示默认值）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 连模拟接口演示用；真实企业里 user/get 要换成自建应用的 Secret（第 14 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={syncToken}&userid=lisi");
if ((int)user!["errcode"]! != 0) { Console.WriteLine(user.ToJsonString()); return; }

// 字段不存在时 (string?) 得到 null，?? 把 null 换成右边的默认值
string position = (string?)user["position"] ?? "（无）";
string englishName = (string?)user["english_name"] ?? "（无）";
Console.WriteLine($"职务：{position}");
Console.WriteLine($"英文名：{englishName}");
```

模拟接口实测输出：

```
职务：销售员
英文名：（无）
```

注意 `??` 只处理「字段不存在」（null）。字段存在但值是空字符串 `""` 时，`??` 不会换成默认值，要另外判断 `string.IsNullOrEmpty`。
