# 第 11 章 网络异常和超时

## 这一章解决什么问题

第 9 章处理的是企业微信「回答了，但说不行」的情况。还有一类情况是**根本没收到回答**：公司网络断了、代理没配好、域名写错、企业微信那边太慢。这时 `GetFromJsonAsync` 不会返回 JSON，而是直接抛异常，程序崩溃，屏幕上是一大段英文调用栈。这一章讲两种最常见的异常 `HttpRequestException` 和 `TaskCanceledException`，用最简单的 try/catch 把它们接住，打印一行看得懂的原因。

## 开始之前

- 前面几章你已经会了：
  - 第 6 章：`GetFromJsonAsync` 发 GET 请求；
  - 第 9 章：判断 `errcode`；地址写错时 `GetFromJsonAsync` 抛 `HttpRequestException`；
  - 第 10 章：token 过期时重新取一次再试。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：40 分钟。
- 关于 Secret：本章示例为了简单只用一个 Secret；在真实企业里读成员详情（`user/get`）要用[第 4A 章](ch04A-app-secret.md)的自建应用 Secret。

本章的新概念有两个：**网络异常**（`HttpRequestException`）和**超时**（timeout，等了规定的时间还没收到回答就放弃，`TaskCanceledException`）。try/catch 你很熟，不再解释语法。

---

## 11.1 两种异常各是什么

**白话定义**：

| 异常 | 什么时候抛 | 一句话 |
|---|---|---|
| `HttpRequestException` | 连不上服务器、域名解析失败，或者收到的 HTTP 状态码不是 2xx（第 9 章的 404） | 请求没送到，或者送错了地方 |
| `TaskCanceledException` | 超过 `HttpClient.Timeout`（默认 100 秒）还没收到回答 | 请求可能送到了，回答没等到 |

**和 errcode 错误的区别**：errcode 错误是企业微信**收到了请求，回答你「不行」**；这两种异常是**没收到回答**。

![一次调用的四种结果：上面两种没收到回答，下面两种收到了](images/ch11-01-四种结果.png)

| | errcode 不是 0 | 网络异常、超时 |
|---|---|---|
| 有没有收到企业微信的回答 | 有 | 没有 |
| 程序里的表现 | 正常返回 JSON，不抛异常 | 抛异常，不处理就崩溃 |
| 用什么处理 | `if` 判断 errcode（第 9 章） | try/catch（本章） |
| 原因在哪 | 参数、权限、token 等业务问题 | 网络、代理、防火墙、域名、服务器太慢 |
| 重试有没有用 | 大多没用，要改参数（-1 系统繁忙、42001 例外） | 临时的网络问题，等几秒重试常常有用 |

**用在什么场景**：

| 场景 | 要不要 try/catch |
|---|---|
| 本教程的单次小程序，自己运行、自己看结果 | 可以不加。崩溃时异常信息里也有原因，只是不好读 |
| 批量处理几千人、运行很久的程序 | 要加。网络抖一下，不能让程序在第 1500 人时崩掉而不知道停在哪 |
| 交给别人用的程序 | 要加，打印一行看得懂的原因 |

**什么时候不该用 try/catch**：

| 情况 | 应该怎样 |
|---|---|
| 想用 try/catch 处理 errcode 错误 | errcode 错误不抛异常，catch 不到。还是用第 9 章的 `if` |
| `catch (Exception)` 把所有异常都吞掉、什么也不打印 | 只接你认识的两种，并打印 `ex.Message`；不认识的异常让它崩，才能发现代码错误 |

## 11.2 原理：一次调用在哪里会断

```mermaid
graph TB
    A["程序调用<br/>GetFromJsonAsync"] --> B{"按域名找到<br/>服务器 IP 了吗"}
    B -- 没有 --> X1["HttpRequestException<br/>Name or service not known"]
    B -- 找到了 --> C{"连上服务器了吗"}
    C -- 没有 --> X2["HttpRequestException<br/>Connection refused"]
    C -- 连上了 --> D{"Timeout 之内<br/>收到回答了吗"}
    D -- 没有 --> X3["TaskCanceledException<br/>HttpClient.Timeout"]
    D -- 收到了 --> E{"HTTP 状态码<br/>是 2xx 吗"}
    E -- 不是 --> X4["HttpRequestException<br/>404 Not Found 等"]
    E -- 是 --> F["返回 JSON<br/>接着判断 errcode"]
```

前三个关卡在你的电脑和网络上，第四个在企业微信那边。只有全部通过，才轮到第 9 章的 errcode 判断。

`HttpClient.Timeout` 是 `HttpClient` 的一个属性，默认值 100 秒（本章 11.6 实测）。从发出请求开始计时，到收完回答为止，超过这个时间 `HttpClient` 就放弃等待。

## 11.3 第 1 步：连不上时捕获 HttpRequestException

本章不涉及新接口，用的还是 `gettoken` 和 `user/get`。

### 建项目

在 VS 2026 里新建控制台应用，项目名称 `Ch11Demo`，位置 `D:\wecom-study`，框架选「.NET 10.0」（步骤同第 5 章）。⚠️ VS 界面操作未实机验证（沙箱里没有 VS）。命令行建项目：

```
PS D:\wecom-study> dotnet new console -n Ch11Demo
```

### 代码

把第 9 章第 2 步的程序整个放进 `try` 里，后面接一个 `catch`：

```csharp
// Ch11Demo\Program.cs（第 1 步：连不上时捕获 HttpRequestException）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 连模拟接口演示用；真实企业里 user/get 要换成自建应用的 Secret（第 14 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

try
{
    // ① 取 access_token
    var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
    if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
    string token = (string)tokenJson["access_token"]!;

    // ② 读一个成员
    var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={token}&userid=zhangsan");
    if ((int)user!["errcode"]! != 0) { Console.WriteLine(user.ToJsonString()); return; }
    Console.WriteLine($"{user["userid"]}  {user["name"]}");
}
catch (HttpRequestException ex)
{
    // ③ 没收到企业微信的回答：网络不通、域名解析失败、地址写错导致 404 等
    Console.WriteLine($"请求失败：{ex.Message}");
}
```

### 运行结果

```
PS D:\wecom-study\Ch11Demo> dotnet run
```

网络正常时（模拟接口实测），和第 9 章一样：

```
zhangsan  张三
```

**连不上**：把地址改成本机一个没有程序监听的端口 `18139`（模拟接口实测，沙箱是 Linux）：

```
请求失败：Connection refused (127.0.0.1:18139)
```

**域名写错**：把 `qyapi.weixin.qq.com` 写成 `qyapi.weixin.qq.con`，连真实网络（沙箱实测，Linux）：

```
请求失败：Name or service not known (qyapi.weixin.qq.con:443)
```

写成 `qyapi.weixn.qq.com`（少一个 i）结果一样：

```
请求失败：Name or service not known (qyapi.weixn.qq.com:443)
```

⚠️ 上面的英文是 Linux 上的原文。`ex.Message` 的文字来自操作系统，Windows 上会不同：连不上时通常是 `No connection could be made because the target machine actively refused it.`，域名找不到时通常是 `No such host is known.`，后面同样带括号里的地址。Windows 上的原文未实机验证，以你运行时看到的为准。

### 拆解

| 代码 / 现象 | 说明 |
|---|---|
| `try { ... }` 包住全部调用 | 本教程的程序短，一个 try 包住全部最简单。哪一步连不上，都跳到同一个 catch |
| `catch (HttpRequestException ex)` | 只接网络类异常。超时不是这个类型，下一步再加 |
| `ex.Message` | 一行原因，括号里是你的程序想连的**地址和端口**。看到地址不对，就是网址写错了 |
| `Connection refused` | 找到了这台机器，但对方端口上没有程序在听。连企业微信时出现，多半是公司防火墙或代理拦截 |
| `Name or service not known` | 域名解析（DNS，把域名换成 IP）失败。先检查域名拼写，再检查电脑能不能上网 |
| 第 9 章的 404 也是 `HttpRequestException` | 消息是 `Response status code does not indicate success: 404 (Not Found).`，同一个 catch 也能接住 |

## 11.4 第 2 步：设置超时，捕获 TaskCanceledException

默认要等 100 秒才超时。批量处理时，一个请求卡 100 秒太久了。下面把 `Timeout` 改成 2 秒（方便演示），再加一个 catch。

`Program.cs` 整个替换成：

```csharp
// Ch11Demo\Program.cs（第 2 步：设置超时，并捕获超时异常）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 连模拟接口演示用；真实企业里 user/get 要换成自建应用的 Secret（第 14 章）

// 默认超时是 100 秒。这里改成 2 秒，方便演示；正式程序用 30 秒左右
var http = new HttpClient
{
    BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/"),
    Timeout = TimeSpan.FromSeconds(2)
};

try
{
    var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
    if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
    string token = (string)tokenJson["access_token"]!;

    var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={token}&userid=zhangsan");
    if ((int)user!["errcode"]! != 0) { Console.WriteLine(user.ToJsonString()); return; }
    Console.WriteLine($"{user["userid"]}  {user["name"]}");
}
catch (HttpRequestException ex)
{
    Console.WriteLine($"请求失败：{ex.Message}");
}
catch (TaskCanceledException ex)
{
    // 超过 Timeout 还没收到回答，HttpClient 放弃等待，抛的是这个异常
    Console.WriteLine($"请求超时：{ex.Message}");
}
```

### 运行结果

网络正常时（模拟接口实测）：

```
zhangsan  张三
```

模拟接口打开开关 `MOCK_DELAY=5`（每个请求等 5 秒再回答），程序 2 秒就放弃（模拟接口实测，整个程序运行约 4 秒，含编译后启动时间）：

```
请求超时：The request was canceled due to the configured HttpClient.Timeout of 2 seconds elapsing.
```

### 拆解

| 代码 | 作用 |
|---|---|
| `Timeout = TimeSpan.FromSeconds(2)` | 在创建 `HttpClient` 时设置。对这个 `HttpClient` 发出的每个请求都生效 |
| `catch (TaskCanceledException ex)` | 超时抛的是「任务被取消」异常。消息里直接写了是 `HttpClient.Timeout` 到了，以及设置的秒数 |
| 两个 catch 的顺序 | 这两个类型互不继承，谁先谁后都可以 |
| 正式程序设多少 | 企业微信的接口一般很快就回答，30 秒足够；设得太短会把正常请求也判成超时（11.7 改坏 2） |

## 11.5 什么时候值得重试

收到异常时，你不知道请求有没有被企业微信处理。模拟接口的日志可以说明这一点：程序 2 秒超时放弃以后，模拟接口在第 5 秒照样把请求处理完了，往回写结果时才发现程序已经断开（日志里是 `BrokenPipeError: [Errno 32] Broken pipe`，模拟接口实测）。

所以要按接口的类型决定：

| 情况 | 能不能重试 | 原因 |
|---|---|---|
| 读取类接口（`gettoken`、`user/get`、`user/list_id`）遇到网络异常或超时 | 可以，等几秒重试一次 | 读多少次结果都一样，不会造成副作用 |
| 写入类接口（`user/create`、`user/update`、`user/delete`）超时 | 不要直接重试，先查一下 | 企业微信可能已经办完了。重试新增成员可能收到 60102「UserID已存在」（全局错误码文档，⚠️ 未实测） |
| errcode 是 -1（系统繁忙） | 可以 | 全局错误码文档建议稍后重试，重试次数不超过 3 次（来源：[全局错误码](https://developer.work.weixin.qq.com/document/path/90313)，内容已转述） |
| 每次都是 `Name or service not known`、`Connection refused` | 重试没用 | 网址写错或网络配置问题，改好了再运行 |
| errcode 是 40013、40001 等 | 重试没用 | 参数错了（第 9、10 章） |

练习 1 就是给 `gettoken` 加「等 3 秒重试一次」。

## 11.6 默认超时真的是 100 秒

第 1 步的程序没有设置 `Timeout`。让模拟接口每个请求等 105 秒（`MOCK_DELAY=105`），运行第 1 步的程序，约 100 秒后（模拟接口实测，整个程序运行 1 分 49 秒，含编译）：

```
Unhandled exception. System.Threading.Tasks.TaskCanceledException: The request was canceled due to the configured HttpClient.Timeout of 100 seconds elapsing.
 ---> System.TimeoutException: The operation was canceled.
 ---> System.Threading.Tasks.TaskCanceledException: The operation was canceled.
 ---> System.IO.IOException: Unable to read data from the transport connection: Operation canceled.
 ---> System.Net.Sockets.SocketException (125): Operation canceled
   --- End of inner exception stack trace ---
   ……（中间几十行调用栈省略）
   at Program.<Main>$(String[] args) in D:\wecom-study\Ch11Demo\Program.cs:line 13
   at Program.<Main>(String[] args)
```

（文件路径换成了 Windows 的写法，其他是原样输出。）

两点结论：

- 默认超时是 100 秒，消息里写得很清楚；
- 第 1 步只 catch 了 `HttpRequestException`，超时异常没被接住，程序崩溃了。这也是下一节的改坏 1。

## 11.7 改坏一处试试

### 改坏 1：只 catch 一种异常

就是 11.6 的情况：第 1 步的程序只有 `catch (HttpRequestException ex)`，遇到超时照样崩溃，退出码 134。超时和连不上是两个互不相干的异常类型，要分别 catch。

### 改坏 2：超时设得太小

把第 2 步的 `TimeSpan.FromSeconds(2)` 改成 `TimeSpan.FromMilliseconds(1)`，模拟接口不打开任何开关（正常速度），运行（模拟接口实测）：

```
请求超时：The request was canceled due to the configured HttpClient.Timeout of 0.001 seconds elapsing.
```

服务器明明正常，每次都超时。注意单位：`FromMilliseconds` 是毫秒，`FromSeconds` 是秒，写错单位相差 1000 倍。

### 改坏 3：去掉 try/catch

把第 1 步的 `try {`、`}` 和整个 catch 去掉，连本机没有监听的端口（模拟接口实测）：

```
Unhandled exception. System.Net.Http.HttpRequestException: Connection refused (127.0.0.1:18139)
 ---> System.Net.Sockets.SocketException (111): Connection refused
   --- End of inner exception stack trace ---
   ……（中间几十行调用栈省略）
   at Program.<Main>$(String[] args) in D:\wecom-study\Ch11Demo\Program.cs:line 11
   at Program.<Main>(String[] args)
```

原因其实就在第一行，和 catch 后打印的 `ex.Message` 是同一句话。不加 try/catch，你也能从第一行看出原因；加了 try/catch，输出只剩这一行，批量程序还能接着往下做（练习 1）。

## 11.8 出错了怎么办

| 异常信息（开头） | 原因 | 处理办法 | 实测 |
|---|---|---|---|
| `Connection refused (地址:端口)` | 对方端口没有程序在听；公司防火墙拦截 | 检查网址里的主机和端口；在浏览器打开 `https://qyapi.weixin.qq.com` 看能不能连上 | ✅ 沙箱实测（Linux 原文） |
| `Name or service not known (域名:443)` | 域名写错，或电脑上不了网、DNS 不通 | 检查域名拼写 `qyapi.weixin.qq.com` | ✅ 沙箱实测（Linux 原文） |
| `No connection could be made because the target machine actively refused it.` | 同 Connection refused，Windows 上的写法 | 同上 | ⚠️ Windows 原文未实机验证 |
| `No such host is known.` | 同 Name or service not known，Windows 上的写法 | 同上 | ⚠️ Windows 原文未实机验证 |
| `The request was canceled due to the configured HttpClient.Timeout of N seconds elapsing.` | 超过 Timeout 没收到回答 | 读取类接口等几秒重试一次；写入类接口先查结果 | ✅ 模拟接口实测（N=2、100、0.001） |
| `Response status code does not indicate success: 404 (Not Found).` | 接口名写错 | 对照官方文档检查网址（第 9 章） | ✅ 真实服务器 |

---

## 🧱 类比

和 ADO.NET 连 SQL Server 完全对应：

| HttpClient | ADO.NET |
|---|---|
| `HttpRequestException: Connection refused` | `SqlException`：A network-related or instance-specific error occurred…（连不上数据库） |
| `HttpRequestException: Name or service not known` | 连接字符串里服务器名写错 |
| `HttpClient.Timeout`（默认 100 秒） | `SqlCommand.CommandTimeout`（默认 30 秒） |
| `TaskCanceledException` 超时 | `SqlException`：Execution Timeout Expired |
| errcode 不是 0 | 存储过程正常执行完，`RETURN` 了一个失败值（第 9 章） |

你在 ADO.NET 里也知道：`UPDATE` 超时了，不代表没更新，要查一下再决定要不要重做。HTTP 写入接口是一样的。

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 程序卡住将近 2 分钟才报错 | 默认超时 100 秒 | 创建 `HttpClient` 时设 `Timeout = TimeSpan.FromSeconds(30)` |
| 加了 catch，超时还是崩溃 | 只 catch 了 `HttpRequestException`，超时是 `TaskCanceledException`（11.7 改坏 1） | 两个都 catch |
| 新增成员超时后重试，报「UserID已存在」 | 第一次其实已经成功了，只是回答没收到（11.5） | 写入类接口超时后先读一下，确认没成功再重做 |
| `catch (Exception) { }` 什么也不打印，程序「正常」结束但结果不对 | 异常被吞掉了 | 只 catch 认识的两种，并且打印 `ex.Message` |
| 每次都 `Connection refused`，重试 10 次也一样 | 网址或网络配置错了，不是临时问题 | 检查网址；公司网络要走代理的，先确认浏览器能打开企业微信的地址 |

## 🎯 动手练习

### 练习 1：取 token 时网络出错，等 3 秒重试一次

改第 2 步的程序（Timeout 仍是 2 秒），只看取 token 这一步：网络异常或超时时，打印「第 N 次请求失败/超时：原因」，等 3 秒再试一次；两次都失败就打印「两次都没收到回答，请检查网络后再运行」并结束。收到回答后，仍然按第 9 章判断 errcode。

**验收标准**（连模拟接口）：

- 只有第 1 个请求慢时（模拟接口开关 `MOCK_SLOW_FIRST=1`，本章新增，见 `tools/mock/h_11_slow_first.py`），输出一行超时，然后取得 token；
- 每个请求都慢时（`MOCK_DELAY=5`），输出两行超时和「两次都没收到回答」；
- 连不上时（端口没有监听），输出两行 `Connection refused` 和「两次都没收到回答」。

卡住了看文末参考答案。

## 📌 一句话总结

没收到回答会抛异常，用 try/catch 接住两种并打印 ex.Message；收到了再判断 errcode。

## 下一章

网络和 token 都没问题，批量读几千人时还会遇到另一种「不行」：调用太频繁。第 12 章讲调用频率限制和 45009。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：用一个最多转 2 圈的 `for` 循环，`tokenJson` 拿到值就停。try/catch 只包住发请求那一行，catch 里只打印；第 1 次失败后等 3 秒。

```csharp
// Ch11Demo\Program.cs（练习 1 参考答案：取 token 时网络出错，等 3 秒重试一次）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 必须是「通讯录同步」的 Secret

var http = new HttpClient
{
    BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/"),
    Timeout = TimeSpan.FromSeconds(2)   // 演示用，正式程序用 30 秒左右
};

// 最多试 2 次：第 1 次失败后等 3 秒再试，第 2 次还失败就放弃
JsonNode? tokenJson = null;
for (int i = 1; i <= 2 && tokenJson == null; i++)
{
    try
    {
        tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
    }
    catch (HttpRequestException ex) { Console.WriteLine($"第 {i} 次请求失败：{ex.Message}"); }
    catch (TaskCanceledException ex) { Console.WriteLine($"第 {i} 次请求超时：{ex.Message}"); }

    if (tokenJson == null && i == 1) await Task.Delay(TimeSpan.FromSeconds(3));
}
if (tokenJson == null) { Console.WriteLine("两次都没收到回答，请检查网络后再运行"); return; }

// 收到回答以后，仍然按第 9 章判断 errcode
if ((int)tokenJson["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
Console.WriteLine($"取得 access_token，有效期 {tokenJson["expires_in"]} 秒");
```

模拟接口实测，只有第 1 个请求慢（`MOCK_SLOW_FIRST=1`，慢 5 秒）：

```
第 1 次请求超时：The request was canceled due to the configured HttpClient.Timeout of 2 seconds elapsing.
取得 access_token，有效期 7200 秒
```

模拟接口实测，每个请求都慢（`MOCK_DELAY=5`）：

```
第 1 次请求超时：The request was canceled due to the configured HttpClient.Timeout of 2 seconds elapsing.
第 2 次请求超时：The request was canceled due to the configured HttpClient.Timeout of 2 seconds elapsing.
两次都没收到回答，请检查网络后再运行
```

连本机没有监听的端口（沙箱实测，Linux 原文）：

```
第 1 次请求失败：Connection refused (127.0.0.1:18139)
第 2 次请求失败：Connection refused (127.0.0.1:18139)
两次都没收到回答，请检查网络后再运行
```

连真实服务器（✅ 真实服务器，假企业 ID）：收到了回答，不重试，直接按 errcode 判断：

```
{"errcode":40013,"errmsg":"invalid corpid, hint: [1797437176445412296147848], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```
