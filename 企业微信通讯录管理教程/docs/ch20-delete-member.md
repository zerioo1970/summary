# 第 20 章 删除一个成员

## 这一章解决什么问题

离职员工交接完了，测试时建错的账号也该清掉了，这时要把成员从企业微信里删除。这一章用 `user/delete` 删除一个成员。删除**不能恢复**，所以本章的重点是：删除前先把这个人显示出来，让操作的人在控制台输入 y 确认，输入别的一律不删。

## 开始之前

- 前面几章你已经会了：
  - 第 6 章：用 `GetFromJsonAsync` 发 GET 请求；
  - 第 14 章：用 `user/get` 读一个人的信息（删除前用它显示「要删的是谁」）。它要用自建应用的 Secret，删除只能用通讯录同步的 Secret，所以本章程序和第 18、19 章一样取两个 access_token：`token` 用来删，`appToken` 用来读；
  - 第 19 章：禁用和删除的区别。拿不准要不要删的，先禁用。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：40 分钟。

本章的新概念只有一个：**不可逆操作前的确认**。

---

## 20.1 这个接口是做什么的

**白话定义**：`user/delete`（删除成员）按账号把一个成员从企业通讯录里彻底删掉。

**用在什么场景**：

| 场景 | 说明 |
|---|---|
| 离职员工交接完、观察期过了 | 第 19 章的做法：先禁用，确认不再需要再删除 |
| 清理测试账号、建错的账号 | 这些账号没有要保留的记录 |
| 要腾出可使用人数的名额 | 帮助中心写明删除会释放名额 |

**什么时候不该用它**：

| 情况 | 应该用什么 |
|---|---|
| 员工刚离职，交接还没做完 | 第 19 章的禁用，以后还能恢复 |
| 一次要删几十上百人 | 第 21 章的 `user/batchdelete`，一次最多 200 人 |
| 只是想把他从某个部门移走 | 第 18 章，改 `department` |
| 要删的是企业的创建人 | 删不掉（返回 301005），要先在后台转移创建人身份 |

## 20.2 删除以后会怎样

官方文档 [删除成员](https://developer.work.weixin.qq.com/document/path/90198) 只写了一句和后果有关的话：如果绑定了腾讯企业邮，会同时删除邮箱账号（内容已转述）。更多后果写在帮助中心 [如何删除和禁用成员](https://open.work.weixin.qq.com/help2/pc/17403) 和 [通讯录人数和可使用人数上限](https://open.work.weixin.qq.com/help2/pc/14936)（内容已转述）：

| 方面 | 删除后 |
|---|---|
| 成员信息和日志 | 全部清除，**不可恢复** |
| 消息记录 | 完全清除 |
| 重新加入 | 等同于一个新成员，看不到原来账号的任何记录 |
| 全员群 | 自动退出 |
| 企业邮箱 | 帮助中心说会进入邮箱回收站，30 天内可以重新分配给成员 |
| 他添加的客户和客户群 | 留在企业里，管理员可以用「离职继承」分配给其他成员 |
| 打卡记录 | 打卡日报/月报保留 90 天，人事助手保留 2 年 |
| 审批、汇报记录 | 不删除的话一直保存 |
| 可使用人数名额 | 释放 |

帮助中心还提到，企业如果提前参加了「数据保障计划」，有可能找回记录。本教程不涉及，按「删了就找不回」来写程序。

邮箱这一项，接口文档说「同时删除邮箱账号」，帮助中心说「进入邮箱回收站」。两者不矛盾：账号删了，邮件数据在回收站里暂存。⚠️ 回收站的具体操作未实机验证。

![user/delete：一个 GET 请求，删掉的东西找不回来](images/ch20-01-删除以后.png)

## 20.3 接口的原始格式

### 请求

```
GET https://qyapi.weixin.qq.com/cgi-bin/user/delete?access_token=ACCESS_TOKEN&userid=USERID
```

| 参数 | 位置 | 必填 | 说明 |
|---|---|---|---|
| access_token | 网址 | 是 | 调用凭证 |
| userid | 网址 | 是 | 要删除的成员账号 |

注意是 **GET**，没有请求体，账号直接拼在网址里。这和前面几章的 `user/create`、`user/update`（POST）不一样。

**权限**：只有「通讯录同步」的 Secret 换来的 access_token 能调。

### 返回

```json
{
  "errcode": 0,
  "errmsg": "deleted"
}
```

成功时 `errmsg` 是 `deleted`。

格式依据官方文档 [删除成员](https://developer.work.weixin.qq.com/document/path/90198)（内容已转述）。

### 为什么要自己做确认

接口本身没有「确定吗？」这一步，也没有回收站。程序里一个变量写错、一个循环多跑一次，人就没了。所以确认要由你的程序来做，这就是本章的第 2 步。

## 20.4 第 1 步：删除一个成员

先看最简单的写法：删掉李四，再读一次确认他不在了。

### 建项目

```
PS D:\wecom-study> dotnet new console -n Ch20Demo
```

⚠️ VS 2026 界面操作未实机验证，步骤见第 13 章。

### 代码

```csharp
// Ch20Demo\Program.cs（第 1 步：删除一个成员）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 改通讯录只能用它（第 3 章）
string appSecret = "自建应用的Secret";     // user/get 读详情用它（第 14 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取两个 access_token：通讯录同步的用来改，自建应用的用来读（第 14 章）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;
var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

string userId = "lisi";

// ② user/delete 是 GET 请求，账号放在网址里。删除不能恢复！
var result = await http.GetFromJsonAsync<JsonNode>($"user/delete?access_token={token}&userid={userId}");
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

// ③ 再读一次，确认这个人已经不在了
var check = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
Console.WriteLine($"删除后再读 {userId}：errcode={check!["errcode"]}");
```

⚠️ 这段代码一运行就删人，没有任何确认。连你自己企业的真实服务器之前，先把 `userId` 换成一个测试账号，或者直接用第 2 步的写法。

### 运行

```
PS D:\wecom-study\Ch20Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
{"errcode":0,"errmsg":"deleted"}
删除后再读 lisi：errcode=60111
```

⚠️ 真实企业的成功输出未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `GetFromJsonAsync<JsonNode>($"user/delete?…&userid={userId}")` | 删除用 GET，和读成员的写法一模一样，只是路径不同。正因为长得像「读」，更要小心 |
| `"errmsg":"deleted"` | 删除成功 |
| 再调 `user/get` 得到 60111 | 60111 是「UserID 不存在」，说明人已经删掉了 |

## 20.5 第 2 步：删除前先确认

在删除前加两件事：先用 `user/get` 读出这个人并显示出来，再让操作的人输入 y。

```mermaid
graph TB
    A["user/get 读出这个人"] --> B{"errcode 是 0？"}
    B -- 否 --> C["输出错误，结束<br/>一个人也不删"]
    B -- 是 --> D["显示姓名、账号、<br/>手机、部门"]
    D --> E{"输入的是 y？"}
    E -- 否 --> F["输出「已取消」<br/>结束"]
    E -- 是 --> G["user/delete"]
    G --> H["user/get 再读一次核对"]
```

`Program.cs` 整个替换成：

```csharp
// Ch20Demo\Program.cs（第 2 步：删除前先显示是谁，输入 y 才删）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 改通讯录只能用它（第 3 章）
string appSecret = "自建应用的Secret";     // user/get 读详情用它（第 14 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取两个 access_token：通讯录同步的用来改，自建应用的用来读（第 14 章）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;
var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

string userId = "lisi";

// ② 先读出这个人，让操作的人看清楚要删的是谁；账号不存在在这里就停下
var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
if ((int)user!["errcode"]! != 0) { Console.WriteLine(user.ToJsonString()); return; }
Console.WriteLine($"即将删除：{user["name"]}（{user["userid"]}）  职务={user["position"]}  手机={user["mobile"]}  部门={user["department"]!.ToJsonString()}");
Console.WriteLine("删除后不能恢复，成员的信息和消息记录都会被清除。");

// ③ 只有输入 y（或 Y）才继续；直接回车、输入 n 或别的内容都算取消
Console.Write("确定要删除吗？输入 y 确认：");
string? answer = Console.ReadLine();
if (answer?.Trim().ToLower() != "y")
{
    Console.WriteLine("已取消，没有删除任何人。");
    return;
}

// ④ 删除
var result = await http.GetFromJsonAsync<JsonNode>($"user/delete?access_token={token}&userid={userId}");
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

var check = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
Console.WriteLine($"删除后再读 {userId}：errcode={check!["errcode"]}");
```

### 运行结果：输入 y（模拟接口实测）

```
即将删除：李四（lisi）  职务=销售员  手机=13800000002  部门=[2]
删除后不能恢复，成员的信息和消息记录都会被清除。
确定要删除吗？输入 y 确认：y
{"errcode":0,"errmsg":"deleted"}
删除后再读 lisi：errcode=60111
```

### 运行结果：输入 n（模拟接口实测）

```
即将删除：李四（lisi）  职务=销售员  手机=13800000002  部门=[2]
删除后不能恢复，成员的信息和消息记录都会被清除。
确定要删除吗？输入 y 确认：n
已取消，没有删除任何人。
```

直接按回车（什么都不输入）也是「已取消」，同样实测过。

实测时输入是通过管道喂给程序的，管道里的字符不会显示在屏幕上，所以实际抓到的输出里「输入 y 确认：」后面紧跟着下一行内容。上面的 `y`、`n` 是按你在键盘上输入时看到的样子补上的。用 SHOWMOCK=1 看模拟接口收到的请求：输入 n 时只有一次 `user/get`，没有 `user/delete`。

### 拆解

| 代码 | 作用 |
|---|---|
| 先 `user/get` | 两个用处：让人看清要删的是谁（姓名、部门），账号不存在时在这里就停下 |
| `Console.ReadLine()` | 读一行键盘输入。输入被关掉时（比如程序被别的程序调用、没有键盘）返回 `null` |
| `answer?.Trim().ToLower() != "y"` | `?.` 防止 `null` 出错；`Trim()` 去掉前后空格；`ToLower()` 让 `Y` 也算。**只有 y 才删，其他一律取消** |
| 「已取消」以后直接 `return` | 取消时不调任何删除接口 |

为什么用「只有 y 才删」，而不是「输入 n 才不删」？见改坏 2。

## 20.6 改坏一处试试

### 改坏 1：账号写错

把第 1 步的 `"lisi"` 写成 `"lisii"`：

```csharp
string userId = "lisii";
```

运行结果（模拟接口实测）：

```
{"errcode":60111,"errmsg":"userid not found, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=60111"}
```

账号不存在返回 60111。在第 2 步的写法里，错误会在第一步 `user/get` 就出现，根本走不到确认和删除。`errmsg` 的英文是模拟接口写的，真实服务器的措辞以实际返回为准。

### 改坏 2：把确认条件写反

把第 2 步的判断改成「输入 n 才取消」：

```csharp
if (answer?.Trim().ToLower() == "n")
```

然后什么都不输入，直接按回车。运行结果（模拟接口实测）：

```
即将删除：李四（lisi）  职务=销售员  手机=13800000002  部门=[2]
删除后不能恢复，成员的信息和消息记录都会被清除。
确定要删除吗？输入 y 确认：
{"errcode":0,"errmsg":"deleted"}
删除后再读 lisi：errcode=60111
```

只按了一下回车，李四就被删了。手滑多按一次回车、输入了 `no`、`不`，都会被当成「同意」。不可逆的操作要反过来写：**明确同意才执行，其他一律当成拒绝**。

### 改坏 3：网址里漏了 userid

把第 1 步网址里的 `&userid={userId}` 删掉：

```csharp
var result = await http.GetFromJsonAsync<JsonNode>($"user/delete?access_token={token}");
```

运行结果（模拟接口实测）：

```
{"errcode":41009,"errmsg":"missing userid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=41009"}
```

41009 在全局错误码里是「缺少 userid 参数」。⚠️ 真实服务器未实测：用假 access_token 调时，真实服务器先检查 token，返回的是 40014，走不到检查 userid 这一步。

## 20.7 出错了怎么办

| errcode | 含义 | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40014 | 不合法的 access_token | token 复制错 | 重新调 `gettoken` | ✅ 真实服务器 |
| 41001 | 缺少 access_token | 网址里 `access_token=` 拼错 | 检查网址 | ✅ 真实服务器 |
| 60111 | UserID 不存在 | 账号拼错；这个人已经删过了；他自己退出了企业 | 用 `user/get` 或第 13 章的列表核对账号 | 模拟接口；⚠️ 真实服务器未实测 |
| 41009 | 缺少 userid 参数 | 网址里没有 `userid=` | 检查网址 | 模拟接口；⚠️ 真实服务器未实测 |
| 301005 | 不允许删除创建者 | 要删的是企业的创建人 | 先在后台转移创建人身份 | ⚠️ 未实测 |
| 60011 | 指定的成员/部门/标签参数无权限 | Secret 的权限范围不包括这个人 | 检查通讯录同步的权限设置 | ⚠️ 未实测 |
| 48002 | api forbidden | 用了自建应用的 Secret | 换通讯录同步的 Secret | ⚠️ 未实测 |
| 60020 | 不安全的访问 IP | 公网 IP 不在企业可信IP里 | 第 4 章 | ⚠️ 未实测 |

真实服务器的两行是用假 access_token 调 `user/delete` 实测的：

```
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797436390182032912015846], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
{"errcode":41001,"errmsg":"access_token missing, hint: [1797436390137620965688760], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=41001"}
```

错误码的含义依据官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)（内容已转述）。帮助中心还提到后台删除失败的两种情况：被删的是创建人，或者被删的是操作人自己（不支持自己删自己）。接口是用 Secret 调的，没有「操作人」，第二种情况在接口里是否存在 ⚠️ 未核实。

---

## 🧱 类比

| 企业微信 | SQL Server |
|---|---|
| `user/delete` | `DELETE FROM Employee WHERE UserId = 'lisi'`，而且没有事务可以回滚、没有备份可以还原 |
| 删除前先 `user/get` 显示 | 先跑一次 `SELECT * FROM Employee WHERE UserId = 'lisi'`，确认 WHERE 条件选中的就是你想删的那一行 |
| 输入 y 才删 | SSMS 里没有这一步，所以很多人写 `DELETE` 前先手工 `BEGIN TRAN`。这里没有事务，确认就是唯一的保险 |
| 删除后返回 60111 | `@@ROWCOUNT` 为 0：再删一次已经找不到这一行 |

日常生活里，删除像把纸质档案送进碎纸机，送进去之前要看清楚是哪一份。

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 多按了一下回车，人被删了 | 确认条件写成了「输入 n 才取消」（20.6 改坏 2） | 只有输入 y 才删，其他一律取消 |
| 删错了人，想恢复 | 删除不可逆，重新加入等于新成员 | 删除前先 `user/get` 显示姓名和部门；拿不准的先禁用（第 19 章） |
| 以为 GET 请求只是「读」，随手在浏览器里打开测试 | `user/delete` 是 GET，浏览器打开网址就会执行删除 | 不要在浏览器里打开删除接口的网址；测试用模拟接口 |
| 离职员工删了以后，他的客户没人跟进 | 删除前没交接 | 先禁用、交接，再删除；客户可以用「离职继承」分配（⚠️ 离职继承接口不在本教程范围） |
| 删除创建人返回 301005 | 创建人不能被删除 | 先在后台转移创建人身份，⚠️ 未实机验证 |
| 要删的账号是从键盘或文件读进来的，带了 `&` 等字符，网址被拼坏 | 账号直接拼进网址 | 用 `Uri.EscapeDataString` 转义（练习 1） |

## 🎯 动手练习

### 练习 1：要删的账号从命令行传进来

把第 2 步改成从命令行参数读账号：`dotnet run -- wangwu` 删除王五。没给参数时不删任何人。

**验收标准**：

- 不带参数运行，输出用法提示 `用法：dotnet run -- 要删除的账号`，不调任何接口；
- `dotnet run -- wangwu` 先显示王五的信息，输入 y 后删除成功；
- `dotnet run -- "nobody&x=1"` 输出「找不到账号」，网址没有被 `&` 拼坏。

提示：顶级语句里可以直接用 `args` 拿到命令行参数。

### 练习 2：删除前把这个人的信息记到日志文件

删除以后企业微信里就查不到这个人了。在第 2 步的基础上，删除后把时间、账号、姓名、手机、部门和删除结果追加到 `delete-log.txt`。

**验收标准**：

- 输入 y 删除后，`delete-log.txt` 多一行，包含 `lisi`、`李四`、`13800000002` 和 `errcode=0`；
- 输入 n 取消时，不生成也不修改日志文件；
- 运行两次（每次都删一个人），文件里有两行，第一次的记录没有被覆盖。

卡住了看文末参考答案。

## 📌 一句话总结

`user/delete` 是 GET，删了不能恢复；删除前先显示是谁，明确输入 y 才删。

## 下一章

一个一个删太慢？第 21 章讲 `user/batchdelete`：一次最多删 200 人，名单里有一个无效账号会整批失败，以及超过 200 人怎样分批。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：先检查 `args` 的个数，不对就提示用法、直接结束。账号来自外部输入，拼进网址前用 `Uri.EscapeDataString` 转义。

```csharp
// Ch20Demo\Program.cs（练习 1：要删的账号从命令行参数传进来）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 改通讯录只能用它（第 3 章）
string appSecret = "自建应用的Secret";     // user/get 读详情用它（第 14 章）

// ① 没给参数就提示用法，不要默认删谁
if (args.Length != 1)
{
    Console.WriteLine("用法：dotnet run -- 要删除的账号");
    return;
}
string userId = args[0];

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ② 取两个 access_token：通讯录同步的用来改，自建应用的用来读（第 14 章）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;
var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// ③ 先读出这个人；参数来自命令行，用 Uri.EscapeDataString 防止里面有 & 之类的字符把网址拼坏
string id = Uri.EscapeDataString(userId);
var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={id}");
if ((int)user!["errcode"]! != 0) { Console.WriteLine($"找不到账号 {userId}：{user.ToJsonString()}"); return; }
Console.WriteLine($"即将删除：{user["name"]}（{user["userid"]}）  部门={user["department"]!.ToJsonString()}");

Console.Write("确定要删除吗？输入 y 确认：");
if (Console.ReadLine()?.Trim().ToLower() != "y") { Console.WriteLine("已取消，没有删除任何人。"); return; }

var result = await http.GetFromJsonAsync<JsonNode>($"user/delete?access_token={token}&userid={id}");
Console.WriteLine(result!.ToJsonString());
```

运行（模拟接口实测）：

```
PS D:\wecom-study\Ch20Demo> dotnet run
用法：dotnet run -- 要删除的账号

PS D:\wecom-study\Ch20Demo> dotnet run -- wangwu
即将删除：王五（wangwu）  部门=[3]
确定要删除吗？输入 y 确认：y
{"errcode":0,"errmsg":"deleted"}

PS D:\wecom-study\Ch20Demo> dotnet run -- "nobody&x=1"
找不到账号 nobody&x=1：{"errcode":60111,"errmsg":"userid not found, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=60111"}
```

不转义的话，网址会变成 `…&userid=nobody&x=1`，服务器收到的账号是 `nobody`，`x=1` 成了另一个参数。转义后 `&` 变成 `%26`，整个字符串都是账号。用 SHOWMOCK=1 实测，转义后模拟接口收到的是 `userid=nobody%26x%3D1`，去掉转义收到的是 `userid=nobody&x=1`。

### 练习 2 参考答案

思路：删除前已经用 `user/get` 读到了这个人，把这些信息留着，删除后和结果一起用 `File.AppendAllLines` 追加到文件。`Append` 不会覆盖已有内容。

```csharp
// Ch20Demo\Program.cs（练习 2：删除前把这个人的信息记到日志文件里）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 改通讯录只能用它（第 3 章）
string appSecret = "自建应用的Secret";     // user/get 读详情用它（第 14 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取两个 access_token：通讯录同步的用来改，自建应用的用来读（第 14 章）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;
var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

string userId = "lisi";
string logFile = Path.GetFullPath("delete-log.txt");

var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
if ((int)user!["errcode"]! != 0) { Console.WriteLine(user.ToJsonString()); return; }
Console.WriteLine($"即将删除：{user["name"]}（{user["userid"]}）");

Console.Write("确定要删除吗？输入 y 确认：");
if (Console.ReadLine()?.Trim().ToLower() != "y") { Console.WriteLine("已取消，没有删除任何人。"); return; }

var result = await http.GetFromJsonAsync<JsonNode>($"user/delete?access_token={token}&userid={userId}");
Console.WriteLine(result!.ToJsonString());

// ② 删除后企业微信里就查不到了，所以把删除前读到的信息和结果一起追加到日志
string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}\t{userId}\t{user["name"]}\t手机={user["mobile"]}\t部门={user["department"]!.ToJsonString()}\terrcode={result["errcode"]}";
File.AppendAllLines(logFile, new[] { line });
Console.WriteLine($"已记录到 {logFile}");
```

模拟接口实测输出（沙箱是 Linux，路径是 `/tmp/…` 的形式）：

```
即将删除：李四（lisi）
确定要删除吗？输入 y 确认：y
{"errcode":0,"errmsg":"deleted"}
已记录到 /tmp/wecomrun.oCx3/delete-log.txt
```

文件内容（字段之间是 Tab）：

```
2026-12-16 16:05:38	lisi	李四	手机=13800000002	部门=[2]	errcode=0
```

输入 n 时程序在确认那一步就 `return` 了，实测目录里没有生成 `delete-log.txt`。在 Windows 上用 `dotnet run` 运行时，文件在项目文件夹里；在 VS 里按 `Ctrl+F5` 运行时在 `bin\Debug\net10.0` 里，以程序输出的路径为准。
