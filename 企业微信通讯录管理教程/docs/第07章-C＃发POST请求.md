# 第 7 章 C# 发 POST 请求

## 这一章解决什么问题

企业微信里新增成员、修改成员、查手机号对应的账号这些接口都是 POST：access_token 写在网址里，其他参数写成 JSON 放在请求体里。这一章讲 `PostAsJsonAsync` 怎样把一个匿名对象变成 JSON 请求体发出去，怎样用 `ReadFromJsonAsync` 读返回；再讲清楚 `http.PostAsJsonAsync(…)` 这种写法背后的**扩展方法**是什么。

## 开始之前

- 前面几章你已经会了：
  - 第 5 章：调 `gettoken` 取 access_token；
  - 第 6 章：用 `GetFromJsonAsync` 发 GET 请求，用 `JsonNode` 按字段名取值。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：50 分钟。
- 关于 Secret：本章只调 `gettoken` 和 `user/getuserid`，用**通讯录同步的 Secret** 取 token 就行（和第 15 章一致，见 [第 3 章 3.4 节的对照表](第03章-后台准备一：开启通讯录同步并取得Secret.md)）。读成员详情的 `user/get` 才要换成[第 4A 章](第04A章-后台准备三：创建自建应用并取得Secret.md)的自建应用 Secret，本章用不到。

本章的新概念有三个：**请求体**（request body，POST 请求里网址以外的那部分数据）、**匿名对象序列化**、**扩展方法**（extension method，写在静态类里、看起来像是别的类自带的方法）。

演示用的接口是 `user/getuserid`（手机号获取userid），用手机号 13800000001 查出张三的账号。这一章只用它演示 POST，接口的细节（手机号格式、查错太多次会被限制）在第 15 章讲。

---

## 7.1 POST 请求是做什么的

**白话定义**：POST 请求（POST request，向服务器提交数据的 HTTP 请求）除了网址，还带一段请求体。企业微信的请求体都是 JSON。

**用在什么场景**：

| 场景 | 本教程里的例子 |
|---|---|
| 接口文档写的请求方式是 POST | 第 13 章 `user/list_id`、第 15 章 `user/getuserid`、第 17 章 `user/create` |
| 参数多，或者参数里有数组、嵌套对象 | 新增成员时的部门列表 `"department":[1,2]` 没法放进网址 |
| 参数是手机号、邮箱这类个人信息 | 放在请求体里，不会出现在网址里（网址常被写进各种日志） |

**什么时候不该用它**：

| 情况 | 应该怎么做 |
|---|---|
| 接口文档写的是 GET | 用第 6 章的 `GetFromJsonAsync` |
| 请求体里的字段要「有值才传」，比如修改成员时只改填了的字段 | 匿名对象做不到，用第 8 章的 `JsonObject` |
| 要上传文件 | 企业微信上传文件用的不是 JSON 请求体，见第 42 章 |

## 7.2 原理：匿名对象怎样变成请求体

```mermaid
graph TB
    A["匿名对象<br/>new { mobile = … }"] --> B["PostAsJsonAsync 序列化成 JSON"]
    B --> C["POST 请求<br/>网址带 access_token<br/>请求体是 JSON"]
    C --> D["服务器返回 HttpResponseMessage"]
    D --> E["ReadFromJsonAsync<br/>把内容读成 JsonNode"]
    E --> F["按字段名取值（第 6 章）"]
```

**序列化**（serialize，把 C# 对象变成 JSON 文本）时，匿名对象的每个属性变成 JSON 的一个字段，属性名就是字段名，属性值就是字段值：

![匿名对象变成请求体](images/ch07-01-匿名对象变成请求体.png)

图里「完整的 HTTP 请求」是本章程序实际发出的请求（用一个只打印收到内容的小服务器实测）。`Content-Type: application/json; charset=utf-8` 是 `PostAsJsonAsync` 自动加的，告诉服务器请求体是 UTF-8 编码的 JSON。`Transfer-Encoding: chunked` 表示请求体分块发送，这是 .NET 的默认做法，不用管它。

**匿名对象**（anonymous type，`new { … }` 不写类名，编译器自动生成一个只读的类）适合做请求体：用一次就扔，不用为每个接口定义一个类。

## 7.3 演示接口：user/getuserid 的原始格式

### 请求

```
POST https://qyapi.weixin.qq.com/cgi-bin/user/getuserid?access_token=ACCESS_TOKEN
```

请求体：

```json
{
  "mobile": "13800000001"
}
```

| 参数 | 位置 | 必填 | 说明 |
|---|---|---|---|
| access_token | 网址 | 是 | 第 5 章取得的调用凭证 |
| mobile | 请求体 | 是 | 成员在通讯录里的手机号，长度 5~32 个字节 |

### 返回

```json
{
  "errcode": 0,
  "errmsg": "ok",
  "userid": "zhangsan"
}
```

| 字段 | 类型 | 说明 |
|---|---|---|
| errcode | 数字 | 0 表示成功 |
| errmsg | 字符串 | 错误说明 |
| userid | 字符串 | 这个手机号对应的成员账号 |

**权限**：应用要有这个成员的查看权限。格式依据官方文档 [手机号获取userid](https://developer.work.weixin.qq.com/document/path/95402)（内容已转述）。

## 7.4 第 1 步：用手机号查账号

新建项目 `Ch07Demo`（步骤见第 5 章），`Program.cs` 整个替换成：

```csharp
// Ch07Demo\Program.cs（第 1 步：POST 请求，用手机号查账号）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token（第 5 章）
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ② 发 POST 请求：access_token 还在网址里，其他参数放在请求体里
//    匿名对象 new { mobile = … } 会被转成 JSON {"mobile":"13800000001"}
var resp = await http.PostAsJsonAsync($"user/getuserid?access_token={syncToken}", new { mobile = "13800000001" });

// ③ POST 返回的是 HttpResponseMessage，要再读一次内容，才能得到 JSON
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

Console.WriteLine($"手机号 13800000001 的账号是：{(string)result["userid"]!}");
```

### 运行

```
PS D:\wecom-study\Ch07Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
{"errcode":0,"errmsg":"ok","userid":"zhangsan"}
手机号 13800000001 的账号是：zhangsan
```

模拟接口收到的请求（`SHOWMOCK=1` 实测），第二行末尾就是请求体：

```
GET /cgi-bin/gettoken?corpid=ww1234567890abcdef&corpsecret=%E9%80%9A%E8%AE%AF%E5%BD%95%E5%90%8C%E6%AD%A5%E7%9A%84Secret
POST /cgi-bin/user/getuserid?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"mobile":"13800000001"}
```

⚠️ 真实企业的成功输出未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `http.PostAsJsonAsync(地址, new { mobile = "13800000001" })` | 把匿名对象序列化成 `{"mobile":"13800000001"}`，作为请求体发 POST 请求 |
| `var resp = await …` | 得到 `HttpResponseMessage`（HTTP 响应），里面有状态码和内容，还不是 JSON |
| `await resp.Content.ReadFromJsonAsync<JsonNode>()` | 把响应内容读出来，解析成 `JsonNode`。和 `GetFromJsonAsync` 一样，按字段名取值不区分大小写（实测） |
| `result!.ToJsonString()` | 先打印原始返回。`ReadFromJsonAsync` 返回的是 `JsonNode?`，所以要写 `!`（第 6 章 6.6 节） |

这一步有两个 `await`，每个 `…Async` 方法前面都要有一个。`await` 是什么、为什么需要，见 [第 6 章 6.5 节](第06章-C＃发GET请求并读取JSON.md) 拆解后面的说明；去掉会怎样，见本章 7.6 节改坏 3。

和 GET 的差别：`GetFromJsonAsync` 一步就拿到 `JsonNode`；POST 要两步，先 `PostAsJsonAsync` 拿到响应，再 `ReadFromJsonAsync` 读内容。还有一点：`GetFromJsonAsync` 遇到 HTTP 403、404 会抛异常，`PostAsJsonAsync` 不会。实测把地址里的 `cgi-bin/` 去掉再 POST，`resp.StatusCode` 是 403，接着 `ReadFromJsonAsync` 抛出 `System.Text.Json.JsonException: '<' is an invalid start of a value.`，因为返回的是 HTML 页面，第一个字符是 `<`。HTTP 状态码的检查放在第 9 章讲。

## 7.5 第 2 步：看清请求体，以及扩展方法是什么

### 扩展方法

`HttpClient` 类本身**没有** `PostAsJsonAsync` 这个方法。它定义在 `System.Net.Http.Json` 命名空间的静态类 `HttpClientJsonExtensions` 里：

![扩展方法](images/ch07-02-扩展方法.png)

一个方法要成为扩展方法，要满足三个条件：

| 条件 | `PostAsJsonAsync` 的情况 |
|---|---|
| 写在一个静态类里 | `public static class HttpClientJsonExtensions` |
| 方法本身是静态的 | `public static Task<HttpResponseMessage> PostAsJsonAsync<TValue>(…)` |
| 第一个参数前面有 `this` | `this HttpClient client`，表示「扩展给 `HttpClient` 用」 |

满足了这三条，你写 `http.PostAsJsonAsync(url, body)`，编译器就改成 `HttpClientJsonExtensions.PostAsJsonAsync(http, url, body)`。`http` 被当作第一个参数传进去。前提是文件开头有 `using System.Net.Http.Json;`，编译器才会去这个命名空间里找。

为什么这样设计：`HttpClient` 在 `System.Net.Http` 里，只管收发 HTTP；JSON 的功能放在另一个程序集里，用扩展方法「挂」到 `HttpClient` 上，不用改 `HttpClient` 本身。LINQ 的 `Where`、`Distinct`（第 13 章会用到）也是扩展方法，挂在 `IEnumerable<T>` 上，所以要 `using System.Linq;`（`ImplicitUsings` 已经自动加了）。

### 代码

下面的程序做两件事：先用 `JsonSerializer.Serialize` 把匿名对象序列化一次，看看会发出什么；再用静态方法的写法调用 `PostAsJsonAsync`，证明两种写法是一回事。

```csharp
// Ch07Demo\Program.cs（第 2 步：看清请求体是什么，以及扩展方法其实是静态方法）
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ① 先自己序列化一次，看看匿名对象变成了什么 JSON。
//    JsonSerializerOptions.Web 是 PostAsJsonAsync 默认用的设置，结果和真正发出去的一样
var body = new { mobile = "13800000001" };
Console.WriteLine($"请求体：{JsonSerializer.Serialize(body, JsonSerializerOptions.Web)}");

// ② 不用 http.PostAsJsonAsync(…) 的写法，直接调用定义它的静态类。两种写法完全一样
var resp = await HttpClientJsonExtensions.PostAsJsonAsync(http, $"user/getuserid?access_token={syncToken}", body);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine($"返回：{result!.ToJsonString()}");
```

模拟接口实测输出：

```
请求体：{"mobile":"13800000001"}
返回：{"errcode":0,"errmsg":"ok","userid":"zhangsan"}
```

模拟接口收到的请求体也是 `{"mobile":"13800000001"}`（`SHOWMOCK=1` 实测），和第 1 步完全一样。

| 代码 | 作用 |
|---|---|
| `JsonSerializer.Serialize(body, JsonSerializerOptions.Web)` | 按 Web 设置序列化。`PostAsJsonAsync` 不指定设置时用的就是 Web 设置，所以打印出来的就是会发出去的内容 |
| `HttpClientJsonExtensions.PostAsJsonAsync(http, 地址, body)` | 把扩展方法当普通静态方法调用。平时不这样写，这里只为了看清它的本来面目 |

### 和 .NET Framework 时代的写法对照

如果你以前在 WebForm 里调过接口，多半是 `HttpWebRequest` 加 Newtonsoft.Json（Json.NET）。同样的请求，旧写法大致是这样（⚠️ 仅作对照，没有运行）：

```csharp
// .NET Framework 4.x 的写法（仅作对照，未运行；需要 NuGet 包 Newtonsoft.Json）
var req = (HttpWebRequest)WebRequest.Create(
    "https://qyapi.weixin.qq.com/cgi-bin/user/getuserid?access_token=" + syncToken);
req.Method = "POST";
req.ContentType = "application/json; charset=utf-8";

string json = JsonConvert.SerializeObject(new { mobile = "13800000001" });  // 序列化
byte[] bytes = Encoding.UTF8.GetBytes(json);
using (var stream = req.GetRequestStream())                                 // 写请求体
    stream.Write(bytes, 0, bytes.Length);

using (var resp = (HttpWebResponse)req.GetResponse())                       // 读返回
using (var reader = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
{
    JObject result = JObject.Parse(reader.ReadToEnd());                     // 解析
    string userid = (string)result["userid"];
}
```

| 步骤 | 旧写法 | 本教程的写法 |
|---|---|---|
| 序列化请求体 | `JsonConvert.SerializeObject` | `PostAsJsonAsync` 内部完成 |
| 设置 Content-Type、写请求流 | 自己写 | `PostAsJsonAsync` 内部完成 |
| 读返回、解析 | `StreamReader` + `JObject.Parse` | `ReadFromJsonAsync<JsonNode>` |
| 按字段名取值 | `(string)result["userid"]` | `(string)result["userid"]!`，几乎一样 |
| 同步还是异步 | 同步，`GetResponse()` 等待时线程被占着 | 异步，`await` 等待时线程可以去做别的事 |
| 第三方包 | 要装 Newtonsoft.Json | 不用，.NET 自带 |
| 属性名 `Mobile` 首字母大写时 | Newtonsoft 默认原样输出 `"Mobile"` | Web 设置改成 `"mobile"`（见改坏 1） |

旧写法里的 `using (var stream = …) { … }` 你很熟：块结束时自动 `Dispose()`。第 39 章会用到它的简写 `using var 变量 = …;`，不写大括号，变量在所在代码块结束时自动 `Dispose()`，那一章再讲。

`HttpWebRequest` 在 .NET 10 里还能用，但微软文档已经标注不建议在新代码里使用，推荐 `HttpClient`。

## 7.6 改坏一处试试

### 改坏 1：属性名写错

先把 `mobile` 写成首字母大写的 `Mobile`，这是写 C# 属性的习惯：

```csharp
var resp = await http.PostAsJsonAsync($"user/getuserid?access_token={syncToken}", new { Mobile = "13800000001" });
```

模拟接口实测，**照样成功**：

```
{"errcode":0,"errmsg":"ok","userid":"zhangsan"}
手机号 13800000001 的账号是：zhangsan
```

模拟接口收到的请求体是 `{"mobile":"13800000001"}`，`M` 变成了小写。原因是 Web 设置里有一条「属性名转成小驼峰」（camelCase，首字母小写）：`Mobile` 变成 `mobile`。实测其他写法的结果：

| 属性名 | 发出去的字段名（实测） | 和接口字段名一致吗 |
|---|---|---|
| `mobile` | `mobile` | 一致 |
| `Mobile` | `mobile` | 碰巧一致 |
| `UserId` | `userId` | 不一致，接口要的是 `userid` |
| `user_id` | `user_id` | 原样输出 |

`Mobile` 能用是碰巧。`UserId` 会变成 `userId`，和企业微信的 `userid` 对不上。换成 Newtonsoft 或者自己指定了别的序列化设置，`Mobile` 也会原样输出。**属性名照抄文档，全部小写**，不要依赖这个转换。

再把属性名写成一个接口不认识的名字 `MobileNo`：

```csharp
var resp = await http.PostAsJsonAsync($"user/getuserid?access_token={syncToken}", new { MobileNo = "13800000001" });
```

模拟接口收到的请求体是 `{"mobileNo":"13800000001"}`，实测返回：

```
{"errcode":60103,"errmsg":"invalid mobile, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=60103"}
```

接口只认 `mobile`，`mobileNo` 被当作没有，等于没传手机号。模拟接口把空手机号按「手机号不合法」处理。⚠️ 未核实：真实服务器缺少 `mobile` 时返回哪个错误码，官方文档没有写；用假 token 实测时，真实服务器先检查 token，返回 40014，到不了检查 `mobile` 这一步。模拟接口借用了官方全局错误码里的 60103（手机号码不合法），以你在真实企业看到的为准。不管是哪个错误码，处理办法都是对照文档检查请求体的字段名。

### 改坏 2：去掉 using System.Net.Http.Json

删掉 `using System.Net.Http.Json;` 这一行，编译报错（实测原文，中文版 VS 的错误号相同，说明文字是中文）：

```
Program.cs(10,27): error CS1061: 'HttpClient' does not contain a definition for 'GetFromJsonAsync' and no accessible extension method 'GetFromJsonAsync' accepting a first argument of type 'HttpClient' could be found (are you missing a using directive or an assembly reference?)
Program.cs(16,23): error CS1061: 'HttpClient' does not contain a definition for 'PostAsJsonAsync' and no accessible extension method 'PostAsJsonAsync' accepting a first argument of type 'HttpClient' could be found (are you missing a using directive or an assembly reference?)
```

错误信息的意思是：`HttpClient` 没有这个方法，也找不到能用在 `HttpClient` 上的扩展方法，问你是不是少了 `using`。这正好印证了 7.5：这两个方法不在 `HttpClient` 里，没有 `using`，编译器就找不到它们。

`ReadFromJsonAsync` 也在这个命名空间里，但这次没有报它：`PostAsJsonAsync` 已经出错，`resp` 的类型推断不出来，编译器就不再检查用到 `resp` 的那一行。补上 `using` 以后三个方法都能用了。

在 VS 里，把光标放在报错的方法名上按 `Ctrl+.`，会提示添加 `using System.Net.Http.Json;`（⚠️ 未实机验证）。

### 改坏 3：忘了 await

**写法 A**：去掉 `PostAsJsonAsync` 前面的 `await`：

```csharp
var resp = http.PostAsJsonAsync($"user/getuserid?access_token={syncToken}", new { mobile = "13800000001" });
```

编译报错（实测原文）：

```
Program.cs(20,25): error CS1061: 'Task<HttpResponseMessage>' does not contain a definition for 'Content' and no accessible extension method 'Content' accepting a first argument of type 'Task<HttpResponseMessage>' could be found (are you missing a using directive or an assembly reference?)
```

没有 `await`，`resp` 的类型是 `Task<HttpResponseMessage>`（一个「将来会完成的任务」），不是响应本身，所以没有 `Content`。`await` 的作用就是等任务完成，把里面的 `HttpResponseMessage` 取出来。

去掉 `ReadFromJsonAsync` 前面的 `await` 也一样，`result` 变成 `Task<JsonNode?>`，实测报 `error CS1061: 'Task<JsonNode?>' does not contain a definition for 'ToJsonString'` 和 `error CS0021: Cannot apply indexing with [] to an expression of type 'Task<JsonNode?>'`。

**写法 B**：不要返回值，直接写一句 `http.PostAsJsonAsync(…);`，后面打印一句「程序结束」。这次能编译，只有一个警告（实测原文）：

```
Program.cs(17,1): warning CS4014: Because this call is not awaited, execution of the current method continues before the call is completed. Consider applying the 'await' operator to the result of the call.
```

运行输出 `程序结束`，模拟接口的记录里**只有 gettoken，没有 POST 请求**（`SHOWMOCK=1` 实测）。程序没等请求发出去就结束了。写法 B 比写法 A 危险：新增、修改、删除成员时这样写，程序不报错，企业微信里什么都没变。看到 CS4014 警告一定要处理。

## 7.7 出错了怎么办

| 现象或 errcode | 原因 | 处理办法 | 实测 |
|---|---|---|---|
| error CS1061: 'HttpClient' does not contain a definition for 'PostAsJsonAsync' | 少了 `using System.Net.Http.Json;` | 在文件开头加上 | ✅ 编译实测 |
| error CS1061: 'Task<…>' does not contain a definition for … | 少了 `await` | 在调用前加 `await` | ✅ 编译实测 |
| warning CS4014 | 没有 `await`，请求可能根本没发出去 | 加 `await` | ✅ 模拟接口 |
| 40014 invalid access_token | access_token 不对 | 重新调 `gettoken` | ✅ 真实服务器（curl 带假 token） |
| 41001 access_token missing | 网址里没有 `access_token` | 检查网址拼写 | ✅ 真实服务器（curl 不带 token） |
| 46004 | 官方全局错误码说明是「指定的用户不存在」，这个手机号在通讯录里查不到 | 确认手机号；见第 15 章 | ⚠️ 未实测（模拟接口返回 46004） |
| 缺少 mobile 时的错误码 | 请求体字段名不对 | 对照文档检查字段名 | ⚠️ 真实错误码未核实。模拟接口借用的是全局错误码里的 60103（手机号码不合法） |

---

## 🧱 类比

匿名对象做请求体，很像 ADO.NET 里给 `SqlCommand` 加参数：

| 企业微信 POST | ADO.NET |
|---|---|
| 网址 `user/getuserid` | 存储过程名 `usp_GetUserIdByMobile` |
| `new { mobile = "13800000001" }` | `cmd.Parameters.AddWithValue("@mobile", "13800000001")` |
| 发出去的字段名（Web 设置会把属性名转成小驼峰）必须和接口字段名一致 | 参数名必须和存储过程的参数名一致 |
| `PostAsJsonAsync` 发请求 | `cmd.ExecuteReader()` 执行 |
| `ReadFromJsonAsync` 读返回 | `reader.Read()` 读结果 |

不同的是：存储过程参数名写错，SQL Server 立刻报「过程需要参数 @mobile」；接口字段名写错，要看接口返回的错误码才知道，有的接口甚至会忽略不认识的字段，不报错（第 18 章）。

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 程序运行没报错，企业微信里什么都没变 | 调用 `PostAsJsonAsync` 时没写 `await`，程序没等请求发出就结束了（改坏 3 写法 B） | 每个 `…Async` 方法前面都写 `await`；VS 里出现 CS4014 警告要处理 |
| 属性名写成 `UserId`，接口说缺少 userid | Web 设置把 `UserId` 转成了 `userId` | 属性名照抄文档，全部小写 |
| 编译报 `'HttpClient' does not contain a definition for 'PostAsJsonAsync'` | 少了 `using System.Net.Http.Json;` | 加上这一行 |
| 用 `GetFromJsonAsync` 调 POST 接口 | 方法不对。实测真实服务器对 GET 方式调 `user/getuserid`（带假 token）返回 40014，只说明它先检查了 token，不能说明 GET 可行 | 照文档的请求方式，POST 接口用 `PostAsJsonAsync` |

## 🎯 动手练习

### 练习 1：逐个查几个手机号

查 `13800000001`、`13800000003`、`13900000000` 三个手机号，每个输出一行。查不到时输出错误码，然后继续查下一个。

**验收标准**：

- 输出三行，前两行是 `13800000001：zhangsan`、`13800000003：wangwu`；
- 第三行是 `13900000000：查不到（errcode 46004）`（模拟接口的数据里没有这个手机号）；
- 一个查不到不影响下一个。

### 练习 2：用邮箱查账号

换一个 POST 接口：`user/get_userid_by_email`（邮箱获取userid），用邮箱 `zhangsan@example.com` 查出账号。请求体有两个字段：`email` 是邮箱，`email_type` 填 2 表示个人邮箱（不传时默认查企业邮箱）。

**验收标准**：

- 打印原始返回，再输出 `邮箱 zhangsan@example.com 的账号是：zhangsan`；
- 请求体是 `{"email":"zhangsan@example.com","email_type":2}`。

提示：只需要改接口名和匿名对象，匿名对象可以有多个属性，用逗号隔开。接口的细节在第 16 章讲。

卡住了看文末参考答案。

## 📌 一句话总结

`PostAsJsonAsync` 把匿名对象变成 JSON 请求体，属性名就是字段名。

## 下一章

匿名对象的每个属性都会被发出去。修改成员时，你只想提交填了值的字段，没填的不传。第 8 章用 `JsonObject` 按条件组装请求体。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：把手机号放进数组，`foreach` 里每次发一个 POST，匿名对象的值换成循环变量 `m`。判断 `errcode` 后分别输出，不 `return`，这样一个失败不会结束整个程序。

```csharp
// Ch07Demo\Program.cs（练习 1 参考答案：逐个查几个手机号）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

string[] mobiles = { "13800000001", "13800000003", "13900000000" };
foreach (var m in mobiles)
{
    // 每个手机号发一次 POST，匿名对象里的值换成循环变量
    var resp = await http.PostAsJsonAsync($"user/getuserid?access_token={syncToken}", new { mobile = m });
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

    // 一个查不到不影响下一个：打印错误码，继续循环
    if ((int)result!["errcode"]! == 0)
        Console.WriteLine($"{m}：{(string)result["userid"]!}");
    else
        Console.WriteLine($"{m}：查不到（errcode {(int)result["errcode"]!}）");
}
```

模拟接口实测输出：

```
13800000001：zhangsan
13800000003：wangwu
13900000000：查不到（errcode 46004）
```

模拟接口收到了三个 POST 请求，请求体分别是 `{"mobile":"13800000001"}`、`{"mobile":"13800000003"}`、`{"mobile":"13900000000"}`（`SHOWMOCK=1` 实测）。

官方文档提醒：手机号查错的次数超过企业人数上限的 20%，接口会被限制 1 天不能调用（内容已转述）。真实企业里不要拿大量不确定的手机号来试。

### 练习 2 参考答案

思路：匿名对象写两个属性 `email` 和 `email_type`。`email_type = 2` 是数字，序列化后不带引号。

```csharp
// Ch07Demo\Program.cs（练习 2 参考答案：换一个 POST 接口，用邮箱查账号）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// 只换了接口名和匿名对象，其他和第 1 步一样
// email_type = 2 表示查个人邮箱（成员的 email 字段），不传时默认查企业邮箱，细节见第 16 章
var resp = await http.PostAsJsonAsync($"user/get_userid_by_email?access_token={syncToken}", new { email = "zhangsan@example.com", email_type = 2 });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

Console.WriteLine($"邮箱 zhangsan@example.com 的账号是：{(string)result["userid"]!}");
```

模拟接口实测输出：

```
{"errcode":0,"errmsg":"ok","userid":"zhangsan"}
邮箱 zhangsan@example.com 的账号是：zhangsan
```

模拟接口收到的请求体是 `{"email":"zhangsan@example.com","email_type":2}`。模拟接口和官方文档一样按 `email_type` 区分：2 查个人邮箱，不传或填 1 查企业邮箱。示例企业里张三只有个人邮箱，所以去掉 `email_type = 2` 会查不到（模拟接口返回 46004），细节见第 16 章。⚠️ 真实服务器未实机验证。
