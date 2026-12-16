# 第 16 章 用邮箱查账号

## 这一章解决什么问题

有些系统里没有手机号，只有邮箱，比如公司的 AD 域账号、OA 系统、境外员工的资料。这一章用 `user/get_userid_by_email` 接口，**按邮箱查出企业微信账号**。用法和第 15 章几乎一样，本章只讲不一样的地方：**一个人可以有两种邮箱，要告诉接口查哪一种**。

## 开始之前

- 前面几章你已经会了：
  - 第 7 章：用 `PostAsJsonAsync` 发 POST 请求；
  - 第 15 章：用手机号查账号，把 46004「查无此人」和其他错误分开处理，以及「查错太多会被限制 1 天」。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：30 分钟。

本章的新概念有一个：**email_type（邮箱类型）**。

---

## 16.1 这个接口是做什么的

**白话定义**：`user/get_userid_by_email`（邮箱获取userid）传一个邮箱，返回企业微信里邮箱是它的那个人的账号。一次查一个邮箱。

这个接口目前仍在官方文档里，文档最后更新时间是 2025 年 8 月 29 日（[邮箱获取userid](https://developer.work.weixin.qq.com/document/path/95895)）。

**用在什么场景**：

| 场景 | 为什么用它 |
|---|---|
| OA、AD 域账号里只有邮箱 | 邮箱在企业微信里也不能重复，可以当连接键 |
| 境外员工没有大陆手机号 | 文档写明境外成员可以用邮箱登录企业微信，他们的资料里通常有邮箱 |
| 公司开通了企业微信邮箱，别的系统只记了企业邮箱地址 | 用 `email_type = 1` 按企业邮箱查 |

**什么时候不该用它**：

| 情况 | 应该用什么 |
|---|---|
| 有手机号 | 第 15 章的 `user/getuserid`。手机号几乎人人都填，邮箱常常是空的 |
| 已经知道账号 | 第 14 章的 `user/get` |
| 想按邮箱后缀（比如 `@example.com`）找出一批人 | 这个接口只能精确查一个邮箱。要先取全部成员再筛选（第 14 章练习 1 的办法，但新建的自建应用读不到邮箱） |

## 16.2 原理：两种邮箱

企业微信的成员资料里有两个邮箱字段：

| 字段（第 14 章 `user/get` 的返回） | 名称 | 从哪来 |
|---|---|---|
| `email` | 个人邮箱 | 新增或修改成员时填写，可以是任何邮箱，例如 QQ 邮箱、公司原有的邮件系统 |
| `biz_mail` | 企业邮箱 | 企业开通了企业微信邮箱（腾讯企业邮）后，系统里分配的邮箱 |

`email_type` 就是告诉接口去哪个字段里找：

![一个成员可以有两个邮箱，email_type 决定查哪一个](images/ch16-01-两种邮箱.png)

**不传 `email_type` 时默认是 1，也就是查企业邮箱**。很多企业没开通企业微信邮箱，`biz_mail` 是空的，人事系统里记的又是个人邮箱，这时不传 `email_type` 就一个人也查不到。

```mermaid
graph TB
    A["手上有一个邮箱"] --> B{"确定是企业微信邮箱<br/>分配的地址？"}
    B -- 是 --> C["email_type = 1"]
    B -- 否 --> D{"确定是个人邮箱？"}
    D -- 是 --> E["email_type = 2"]
    D -- 不确定 --> F["先查 2，查不到再查 1<br/>查错次数会翻倍"]
```

## 16.3 接口的原始格式

### 请求

```
POST https://qyapi.weixin.qq.com/cgi-bin/user/get_userid_by_email?access_token=ACCESS_TOKEN
```

请求体：

```json
{
  "email": "zhangsan@example.com",
  "email_type": 2
}
```

| 参数 | 位置 | 必填 | 说明 |
|---|---|---|---|
| access_token | 网址 | 是 | 调用凭证 |
| email | 请求体 | 是 | 要查的邮箱 |
| email_type | 请求体 | 否 | 邮箱类型，**数字**：1 企业邮箱（默认），2 个人邮箱 |

**权限**：应用要对这个成员有查看权限。和第 15 章一样，它不在「通讯录同步接口调整」停用的接口列表里，本章用通讯录同步的 Secret。⚠️ 用通讯录同步 Secret 从新 IP 调用，未实机验证。

**限制**：和手机号一样，**查错的次数超过企业人数上限的 20%，1 天内不能调用**（[邮箱获取userid](https://developer.work.weixin.qq.com/document/path/95895)，内容已转述）。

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
| errcode | 数字 | 0 成功；46004 表示查无此人 |
| errmsg | 字符串 | 错误说明 |
| userid | 字符串 | 成员账号。查不到时没有这个字段 |

## 16.4 第 1 步：用个人邮箱查账号

建一个控制台项目 `Ch16Demo`，`Program.cs` 整个替换成：

```csharp
// Ch16Demo\Program.cs（第 1 步：用个人邮箱查账号）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 和第 15 章一样，见 16.3

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ① email_type：1 = 企业邮箱（不传时默认是 1），2 = 个人邮箱
//    人事系统里记的一般是个人邮箱，所以这里明确传 2
string email = "zhangsan@example.com";
var resp = await http.PostAsJsonAsync($"user/get_userid_by_email?access_token={token}",
    new { email, email_type = 2 });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());

// ② 和第 15 章一样：46004 是查无此人，其他是调用出错
int errcode = (int)result["errcode"]!;
if (errcode == 0)
    Console.WriteLine($"邮箱 {email} 的账号是 {result["userid"]}");
else if (errcode == 46004)
    Console.WriteLine($"企业微信里没有个人邮箱是 {email} 的人");
else
    Console.WriteLine($"调用出错：{errcode}");
```

### 运行

```
PS D:\wecom-study\Ch16Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
{"errcode":0,"errmsg":"ok","userid":"zhangsan"}
邮箱 zhangsan@example.com 的账号是 zhangsan
```

模拟接口收到的请求体：

```
{"email":"zhangsan@example.com","email_type":2}
```

⚠️ 真实企业的成功输出未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `new { email, email_type = 2 }` | `email` 用变量名当属性名；`email_type` 带下划线，C# 属性名可以这样写，序列化后原样是 `email_type` |
| `email_type = 2` 是数字 | 文档里是数字 1、2，匿名对象里写 `2` 而不是 `"2"` |
| 46004 单独处理 | 和第 15 章一样，查无此人是正常结果 |

## 16.5 改坏一处试试

### 改坏 1：不传 email_type

把请求体改成 `new { email }`。运行结果（模拟接口实测）：

```
{"errcode":46004,"errmsg":"user no exist, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=46004"}
企业微信里没有个人邮箱是 zhangsan@example.com 的人
```

不传就是 1，接口去企业邮箱里找。示例企业没开通企业邮箱，张三的 `biz_mail` 是空的，所以查不到。这是本章最容易踩的坑：邮箱明明没写错，就是查不到。而且每次这样查不到，都算一次「查错」。

### 改坏 2：参数名写成 emailType

C# 习惯用驼峰命名，顺手写成 `new { email, emailType = 2 }`。运行结果（模拟接口实测）：

```
{"errcode":46004,"errmsg":"user no exist, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=46004"}
企业微信里没有个人邮箱是 zhangsan@example.com 的人
```

模拟接口收到的是 `{"email":"zhangsan@example.com","emailType":2}`，不认识 `emailType`，当成没传，按默认值 1 查。第 7 章说过，`PostAsJsonAsync` 只会把属性名的首字母改成小写（`EmailType` 也会变成 `emailType`），不会加下划线。所以发出去的字段名要和文档一模一样，属性名就照文档写 `email_type`。⚠️ 真实服务器遇到不认识的字段是忽略还是报错，未核实；不管哪种，结果都不是你想要的。

### 改坏 3：access_token 拼错

把 `access_token=` 写成 `acess_token=`。真实服务器的返回（用 curl 实测）：

```
{"errcode":41001,"errmsg":"access_token missing, hint: [1797436502022870423774578], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=41001"}
```

## 16.6 出错了怎么办

| errcode | errmsg（开头部分） | 原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 46004 | user no exist | 邮箱不在通讯录里；**email_type 不对**；这个人不在应用的可见范围里 | 先确认 email_type；当作查无此人记下来，不要反复重试 | 模拟接口；真实服务器 ⚠️ 未实测 |
| 41001 | access_token missing | 网址里没有 `access_token` | 检查拼写 | ✅ 真实服务器 |
| 40014 | invalid access_token | access_token 不对 | 重新调 `gettoken` | ✅ 真实服务器 |
| 不确定 | | 邮箱为空或格式不对 | 查之前检查格式 | ⚠️ 未核实（模拟接口返回 60105「邮箱不合法」，借用全局错误码） |
| 不确定 | | 查错次数超过人数上限的 20%，被限制 1 天 | 等第二天；先整理数据、传对 email_type | ⚠️ 未核实 |

---

## 🧱 类比

| 企业微信 | SQL Server 里的对应写法 |
|---|---|
| `email_type = 2` | `SELECT UserId FROM WeComUser WHERE Email = @email` |
| `email_type = 1`（默认） | `SELECT UserId FROM WeComUser WHERE BizMail = @email` |
| 不传 email_type 查个人邮箱 | 拿个人邮箱去 `BizMail` 列里找，当然找不到 |

相当于一张表上有两个唯一列，接口让你自己选按哪一列查，而且默认选的那一列很多企业是空的。

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 邮箱没写错，就是 46004 | 没传 `email_type`，默认查的是企业邮箱 | 个人邮箱传 `email_type = 2`（16.5 改坏 1） |
| 写了 `emailType = 2` 还是查不到 | 字段名不对，接口没认出来 | 匿名对象的属性名照文档写 `email_type` |
| 不知道是哪种邮箱，两种都查，很快被限制调用 | 每个查不到的邮箱算两次查错 | 能确定类型就只查一种；先过滤掉格式不对的 |
| 同一个人用手机号能查到，用邮箱查不到 | 新增成员时没填 `email`，邮箱是空的 | 优先用手机号查（第 15 章） |

## 🎯 动手练习

### 练习：不知道是哪种邮箱时两种都试

有一组邮箱：`zhangsan@example.com`、`nobody@example.com`、`不是邮箱`。写程序逐个查：格式明显不对的（没有 `@` 或 `.`）不查；其余的先按个人邮箱（2）查，查不到再按企业邮箱（1）查。最后输出一共查错了几次。

**验收标准**：

- 每个邮箱一行：`邮箱 → 账号` 或 `邮箱 → 企业微信里没有`；
- `不是邮箱` 输出「格式不对，没有查询」，没有为它调接口；
- 最后一行 `查错 N 次`，N 等于实际返回 46004 的次数（`nobody@example.com` 两种都查不到，算 2 次）。

卡住了看文末参考答案。

## 📌 一句话总结

`user/get_userid_by_email` 按邮箱查账号；个人邮箱必须传 `email_type = 2`。

## 下一章

前面几章都是「读」。从第 17 章开始「写」：[新增成员](ch17-create-member.md)。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习参考答案

思路：外层循环逐个邮箱，先做格式检查；内层循环依次试 2 和 1，查到就 `break`；每次 46004 计一次查错；遇到 46004 以外的错误直接停。

```csharp
// Ch16Demo\Program.cs（练习参考答案：不知道是哪种邮箱时，先查个人邮箱，查不到再查企业邮箱）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

string[] emails = { "zhangsan@example.com", "nobody@example.com", "不是邮箱" };
int misses = 0;   // 查错的次数，超过企业人数上限的 20% 会被限制 1 天

foreach (var raw in emails)
{
    string email = raw.Trim();
    if (!email.Contains('@') || !email.Contains('.'))
    {
        Console.WriteLine($"{raw}\t→ 格式不对，没有查询");
        continue;
    }

    string? userId = null;
    // ① 先查个人邮箱（2），查不到再查企业邮箱（1）
    foreach (int type in new[] { 2, 1 })
    {
        var resp = await http.PostAsJsonAsync($"user/get_userid_by_email?access_token={token}",
            new { email, email_type = type });
        var r = await resp.Content.ReadFromJsonAsync<JsonNode>();
        int errcode = (int)r!["errcode"]!;
        if (errcode == 0) { userId = (string)r["userid"]!; break; }
        if (errcode != 46004) { Console.WriteLine($"查询出错，程序停止：{r.ToJsonString()}"); return; }
        misses++;
    }
    Console.WriteLine($"{raw}\t→ {userId ?? "企业微信里没有"}");
}
Console.WriteLine($"查错 {misses} 次");
```

模拟接口实测输出：

```
zhangsan@example.com	→ zhangsan
nobody@example.com	→ 企业微信里没有
不是邮箱	→ 格式不对，没有查询
查错 2 次
```

张三按个人邮箱第一次就查到了，没有查错。`nobody@example.com` 两种都查不到，查错 2 次。所以「两种都试」只适合少量数据；人多的时候，先弄清楚你手上的是哪种邮箱。
