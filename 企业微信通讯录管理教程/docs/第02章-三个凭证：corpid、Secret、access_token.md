# 第 2 章 三个凭证：corpid、Secret、access_token

## 这一章解决什么问题

第 1 章的请求里有两个参数 `corpid`、`corpsecret`，服务器回的是一个 `access_token`。以后每个业务接口的地址里都要带 `access_token`。这一章讲清这三样东西各是什么、在哪里看到、谁发给谁、能用多久，以及企业微信为什么要多绕一步，不让你直接拿 Secret 调接口。

## 开始之前

- 前面你已经会了：
  - 第 1 章：一次调用就是一问一答；请求由方法、地址、查询字符串、请求体组成；回答先看 `errcode`。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。这一章的程序用假企业 ID 也能运行，还不需要企业微信管理员账号，第 3 章开始需要。
- 用哪个 Secret：本章的程序调 `gettoken` 和 `department/simplelist`，用的是通讯录同步的 Secret（代码里的变量 `syncSecret`）。现在还没有真的 Secret，保持代码里的假值运行即可，第 3 章拿到以后再换。
- 本章预计用时：40 分钟。

本章的新概念有三个：**corpid**、**Secret**、**access_token**。

---

## 2.1 三个凭证各是什么

| | corpid | Secret | access_token |
|---|---|---|---|
| 中文名 | 企业 ID | 凭证密钥 | 调用凭证 |
| 白话 | 「哪家企业」 | 「这个程序是被企业授权的」，相当于密码 | 「临时通行证」，证明你刚刚出示过密码 |
| 长什么样 | `ww` 开头的一串字符（本书示例 `ww1234567890abcdef`） | 一长串字母、数字 | 一长串字符，官方说最长 512 字节 |
| 在哪里看到 | 管理后台「我的企业」→「企业信息」页面下方的「企业ID」 | 管理后台。通讯录同步的 Secret 在「通讯录同步」页面（第 3 章），自建应用的 Secret 在「应用管理」里点进应用 | 后台看不到，只能调 `gettoken` 接口拿 |
| 有效期 | 一直不变 | 长期有效 | 7200 秒（2 小时），企业微信也可能提前让它失效 |
| 是不是秘密 | 不算。知道 corpid 什么也做不了 | **是**。拿到它就能换 token、操作通讯录 | 是，但泄露的影响小：最多 2 小时 |
| 出现在哪些请求里 | 只有 `gettoken` | 只有 `gettoken` | **除 `gettoken` 以外的所有接口** |

查看位置依据官方文档 [基本概念介绍](https://developer.work.weixin.qq.com/document/path/90665)，有效期依据 [获取access_token](https://developer.work.weixin.qq.com/document/path/91039)（内容已转述）。⚠️ 后台菜单名称未实机验证，以企业微信后台为准。

## 2.2 原理：谁发给谁

![三个凭证：两个换一个，换来的那个去办事](images/ch02-01-三个凭证的关系.png)

按时间顺序走一遍：

```mermaid
graph TB
    A["管理员在后台复制<br/>corpid 和 Secret"] --> B["写进你的程序的配置"]
    B --> C["程序调 gettoken<br/>带上 corpid + Secret"]
    C --> D["企业微信核对无误<br/>发回 access_token"]
    D --> E["程序调业务接口<br/>地址里只带 access_token"]
    E --> F{"超过 2 小时了吗"}
    F -- 没有 --> E
    F -- 超过了 --> C
```

| 步骤 | 谁 | 发给谁 | 发的是什么 |
|---|---|---|---|
| 1 | 企业微信后台 | 管理员 | corpid、Secret（管理员在后台看到，Secret 要在企业微信里确认后才显示，第 3 章） |
| 2 | 管理员 | 你的程序 | corpid、Secret（写进配置） |
| 3 | 你的程序 | 企业微信服务器 | corpid + Secret（`gettoken` 请求） |
| 4 | 企业微信服务器 | 你的程序 | access_token + 有效秒数 |
| 5 | 你的程序 | 企业微信服务器 | access_token + 业务参数（每个业务接口） |

Secret 只在第 3 步上网一次。业务调用可能一天几百、几千次，带的都是 access_token。

## 2.3 为什么不直接用 Secret 调业务接口

企业微信完全可以设计成「每个接口都带 corpid + Secret」，为什么要多一步换 token？

| 理由 | 说明 |
|---|---|
| Secret 露面的次数少 | Secret 只在 `gettoken` 里出现。如果每个请求都带 Secret，日志、代理服务器、抓包工具里到处都是它，泄露的机会多几百倍 |
| 泄露了也会自己作废 | access_token 2 小时后失效。日志里的 token 被人看到，过两个小时就没用了。Secret 长期有效，被人拿到就一直能用 |
| 服务器核对起来快 | 企业微信服务器收到 token 后只要查它属于哪个企业、哪个 Secret，有什么权限。这些在发 token 时已经算好了（⚠️ 这一条是对设计意图的推测，官方文档没有写） |

和 WebForm 的登录对照：用户名密码只在登录页提交一次，登录成功后服务器发一个 Session Cookie，之后每个页面请求带的都是 Cookie，不再带密码。Secret 就是密码，access_token 就是那个 Cookie，只是有效期固定 2 小时。

## 2.4 通讯录同步 Secret 和自建应用 Secret

企业微信里不止一个 Secret。和通讯录有关的有两种，权限范围不一样：

![通讯录同步 Secret 和自建应用 Secret：权限范围不同](images/ch02-02-两种Secret的权限范围.png)

| | 通讯录同步 Secret | 自建应用 Secret |
|---|---|---|
| 在哪里 | 管理后台「管理工具」→「通讯录同步」（第 3 章） | 管理后台「应用管理」→「应用」→ 点进某个自建应用（[第 4A 章](第04A章-后台准备三：创建自建应用并取得Secret.md)讲怎样新建应用、取得 Secret） |
| 有几个 | 一个企业一个 | 每个应用一个 |
| 权限范围 | 全公司（根部门），不用配置 | 应用的「可见范围」：设了哪些部门、成员、标签，就只能操作这些 |
| 能不能写 | 能。后台可以设成只读或「API 编辑通讯录」 | 不能，只能读通讯录 |
| 能读到什么 | 从新 IP（过去 90 天通讯录同步没用过的 IP，2022 年 8 月起生效）调用时，只返回 userid 和部门 ID，不返回姓名、手机号、部门名称 | 可见范围内的详情。2022 年 6 月 20 日以后新建的应用，手机号等敏感字段要成员本人授权才能拿到 |

依据官方文档 [基本概念介绍](https://developer.work.weixin.qq.com/document/path/90665)、[通讯录管理概述](https://developer.work.weixin.qq.com/document/path/90193)、[通讯录同步接口调整](https://developer.work.weixin.qq.com/document/path/96079)（内容已转述）。

两个要点：

| 要点 | 说明 |
|---|---|
| token 跟着 Secret 走 | 用哪个 Secret 换的 token，就只有那个 Secret 的权限。用自建应用 Secret 换的 token 去调 `user/create`，会被拒绝（第 3 章的错误码表） |
| 本教程两种都用 | 新增、修改、删除成员和部门、标签都用通讯录同步 Secret；读成员、部门详情（第 14、26、27 章等）和异步导出（第 46–48 章）用自建应用 Secret。哪一章用哪个，见第 3 章 3.4 的表 |

## 2.5 Secret 应该放在哪里

这一节只说明原则，不写封装代码。本书的示例为了能复制就运行，把 Secret 直接写在 `Program.cs` 第二行，**这只适合在自己电脑上学习**。

| 不要这样做 | 原因 |
|---|---|
| 把 Secret 写进网页前端（JavaScript、HTML、小程序代码） | 浏览器里的代码谁都能看到源文件，等于把密码贴在门上。官方文档也要求 access_token 不能返回给前端，所有接口请求由后台发起 |
| 把写了 Secret 的代码提交到 GitHub 等公开仓库 | 公开仓库会被人自动扫描密钥。删掉文件也没用，提交历史里还在 |
| 把 Secret 发在聊天群、邮件里 | 转发几次就不知道谁手里有了 |
| 把完整的 Secret、access_token 写进日志 | 日志会被很多人看到，也会被备份到别处 |

正式使用时，Secret 放在服务器上的配置文件或环境变量里，配置文件不进代码仓库。第 3 章的练习会示范从环境变量读 Secret。

万一 Secret 泄露了：第 4 章的企业可信 IP 能挡住从别的 IP 发来的调用；管理员还应该在后台更换 Secret（⚠️ 后台更换 Secret 的具体操作未核实）。

## 2.6 接口的原始格式

`gettoken` 的请求和返回格式第 1 章 1.5 节已经列过，这里只补充和凭证有关的说明：

```
GET https://qyapi.weixin.qq.com/cgi-bin/gettoken?corpid=ID&corpsecret=SECRET
```

| 参数 | 必填 | 说明 |
|---|---|---|
| corpid | 是 | 企业 ID |
| corpsecret | 是 | 通讯录同步 Secret 或某个应用的 Secret。用哪个，换来的 token 就有哪个的权限。用应用的 Secret 时，应用必须是启用状态 |

| 返回字段 | 说明 |
|---|---|
| access_token | 调用凭证。官方建议至少留 512 字节的存储空间 |
| expires_in | 有效秒数，正常是 7200 |

官方文档还要求：不能频繁调 `gettoken`，否则会被频率限制拦截；拿到的 token 应该在有效期内重复使用（来源：[获取access_token](https://developer.work.weixin.qq.com/document/path/91039)，内容已转述）。本书每个程序开头换一次 token，程序跑完就结束，一次运行只调一次 `gettoken`，不会触发限制。

## 2.7 第 1 步：用 corpid + Secret 换 access_token

### 建项目

和第 1 章一样，在 `D:\wecom-study` 下建一个控制台项目，名称 `Ch02Demo`：

```
PS D:\wecom-study> dotnet new console -n Ch02Demo
PS D:\wecom-study> cd Ch02Demo
```

改好 `Program.cs` 后，在 `D:\wecom-study\Ch02Demo` 里运行 `dotnet run`，或者在 VS 里按 `Ctrl+F5`（第 1 章 1.7 节）。

### 代码

`Program.cs` 整个替换成：

```csharp
// Ch02Demo\Program.cs（第 1 步：用 corpid + Secret 换 access_token）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 企业 ID：标识「哪家企业」，可以公开
string syncSecret = "通讯录同步的Secret"; // Secret：相当于密码，只在换 token 时用这一次

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 拿 corpid + Secret 去换 access_token。GetFromJsonAsync 把回答的正文解析成 JSON（第 6 章细讲）
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }

// ② 换到的 access_token 和它的有效秒数
string syncToken = (string)syncJson["access_token"]!;
int expiresIn = (int)syncJson["expires_in"]!;

Console.WriteLine($"access_token：{syncToken}");
Console.WriteLine($"有效期：{expiresIn} 秒（{expiresIn / 60} 分钟）");
Console.WriteLine($"大约在 {DateTime.Now.AddSeconds(expiresIn):HH:mm:ss} 过期，过期后要重新换");
```

这一章开始用 `GetFromJsonAsync<JsonNode>` 直接把回答解析成 JSON，再用 `syncJson["access_token"]` 按字段名取值。它的用法第 6 章细讲，现在你只要知道：`(string)` 和 `(int)` 把 JSON 里的值转成 C# 的字符串和整数。代码里跟在变量或 `]` 后面的 `!` 是告诉编译器「这里不会是 null，别给警告」，运行时什么也不做（[第 6 章 6.6 节](第06章-C＃发GET请求并读取JSON.md)细讲）。`if` 里的 `return;` 在顶级语句里就是结束整个程序。

### 运行结果

连**真实服务器**（✅ 实测），企业 ID 是假的，在第一个 `if` 那里打印返回后结束：

```
{"errcode":40013,"errmsg":"invalid corpid, hint: [1797436689414941047992668], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

连**模拟接口**（模拟接口实测），看成功时的样子：

```
access_token：MOCK_ACCESS_TOKEN_0001_0123456789abcdef
有效期：7200 秒（120 分钟）
大约在 17:57:59 过期，过期后要重新换
```

⚠️ 真实企业的成功输出未实机验证。第 3 章拿到真实的 Secret 以后，你会看到真实的 access_token，格式是一长串没有规律的字符。

### 拆解

| 代码 | 作用 |
|---|---|
| `BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/")` | 把公共的地址前缀设一次，后面只写 `gettoken?...`。本书以后的程序都这样写 |
| `if ((int)syncJson!["errcode"]! != 0)` | 先看 errcode（第 1 章 1.4 节）。不是 0 就打印整个返回，结束程序 |
| `(string)syncJson["access_token"]!` | 取出 access_token |
| `(int)syncJson["expires_in"]!` | 取出有效秒数。不要在程序里写死 7200，以返回值为准 |

最后一行的 `{DateTime.Now.AddSeconds(expiresIn):HH:mm:ss}` 是在字符串插值里带格式，冒号后面是格式串，效果等于 `.ToString("HH:mm:ss")`。

## 2.8 第 2 步：用 access_token 调一个业务接口

换到 token 以后，用它调一个真正的业务接口。这里用「获取子部门ID列表」`department/simplelist`，它是 GET，不用请求体，第 25 章细讲。

`Program.cs` 整个替换成：

```csharp
// Ch02Demo\Program.cs（第 2 步：用 access_token 调一个业务接口）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 换成你的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 先换 access_token：这是 Secret 唯一出现在网络上的地方
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// ② 业务接口只认 access_token，不认 Secret。这里调「获取子部门ID列表」（第 25 章细讲）
var result = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}");
Console.WriteLine(result!.ToJsonString());
```

### 运行结果（模拟接口实测）

```
{"errcode":0,"errmsg":"ok","department_id":[{"id":1,"parentid":0,"order":100000000},{"id":2,"parentid":1,"order":99999000},{"id":3,"parentid":1,"order":99998000},{"id":4,"parentid":3,"order":99997000}]}
```

模拟接口里的示例企业有 4 个部门。⚠️ 真实企业的成功输出未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `$"department/simplelist?access_token={syncToken}"` | 业务接口的地址里只有 access_token，没有 corpid，也没有 Secret |
| `result!.ToJsonString()` | 原样打印返回，先看清企业微信回了什么 |

企业微信只凭 access_token 就知道「这是哪家企业、用的哪个 Secret、有什么权限」，所以业务接口不用再传 corpid。

## 2.9 改坏一处试试

### 改坏 1：直接拿 Secret 当 access_token

把第 2 步里的 `access_token={syncToken}` 改成 `access_token={syncSecret}`：

```csharp
var result = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncSecret}");
```

运行结果（模拟接口实测）：

```
{"errcode":40014,"errmsg":"invalid access_token, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
```

用 curl 带一个 43 位、形状像 Secret 的字符串调真实服务器（✅ 真实服务器）：

```
PS D:\wecom-study> curl.exe -s "https://qyapi.weixin.qq.com/cgi-bin/department/simplelist?access_token=AbCdEfGhIjKlMnOpQrStUvWxYz0123456789abcdefg"
{"errcode":40014,"errmsg":"invalid access_token","department_id":[]}
```

业务接口不认 Secret，Secret 只能拿去 `gettoken` 换 token。注意真实服务器出错时也带了一个空的 `department_id` 数组，不看 errcode 的话会以为「企业里没有部门」。

### 改坏 2：corpid 和 Secret 传反了

把 `gettoken` 那一行的两个参数对调：

```csharp
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={syncSecret}&corpsecret={corpId}");
```

运行结果（✅ 真实服务器，模拟接口结果相同）：

```
{"errcode":40013,"errmsg":"invalid corpid, hint: [1797436696227223985750705], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

企业微信先核对企业 ID，Secret 不是 `ww` 开头的企业 ID，直接报 40013。

### 改坏 3：access_token 少了最后一个字符

模拟从日志里复制 token 时少复制了一位。把取 token 那一行改成：

```csharp
string syncToken = ((string)syncJson["access_token"]!)[..^1];
```

运行结果（模拟接口实测）：

```
{"errcode":40014,"errmsg":"invalid access_token, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
```

token 差一个字符就是另一个 token。`[..^1]` 是 C# 的范围写法，意思是「从头取到倒数第 1 个之前」。

## 2.10 出错了怎么办

| errcode | errmsg（开头部分） | 原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40013 | invalid corpid | 企业 ID 不对，或者和 Secret 传反了 | 到「我的企业」页面复制企业 ID，检查参数顺序 | ✅ 真实服务器 |
| 40001 | invalid credential | Secret 不对 | 重新复制 Secret（第 3 章） | 模拟接口；⚠️ 真实服务器未实测 |
| 41004 | corpsecret missing | 没传 corpsecret | 检查查询字符串 | ✅ 真实服务器 |
| 40014 | invalid access_token | access_token 不对：拿 Secret 当 token、复制少了字符 | 用 `gettoken` 返回的 access_token，原样使用 | ✅ 真实服务器 |
| 41001 | access_token missing | 地址里没带 access_token | 检查 `?access_token=` 的拼写 | ✅ 真实服务器 |
| 42001 | access_token expired | 超过有效期 | 重新调 `gettoken`（第 10 章） | ⚠️ 未实测 |

---

## 🧱 类比

三个凭证很像**写字楼的访客登记**：

| 写字楼 | 企业微信 |
|---|---|
| 公司名称（「示例科技，18 楼」） | corpid：说明找哪家企业，谁都可以知道 |
| 公司发给你的长期门禁卡 | Secret：只有被授权的人才有，丢了很麻烦 |
| 前台凭门禁卡发的当日临时通行证 | access_token：限时有效，过期作废 |
| 每过一道闸机都刷临时通行证，长期门禁卡收在包里 | 每个业务接口都带 access_token，Secret 只在 `gettoken` 用一次 |
| 临时通行证丢了，捡到的人最多用到今天下班 | token 泄露，最多 2 小时后作废 |
| 不同门禁卡能进的楼层不同 | 通讯录同步 Secret 管全公司，自建应用 Secret 只管可见范围 |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 业务接口返回 40014 | 把 Secret 当成 access_token 传了 | 先 `gettoken` 换 token，业务接口带 token |
| 用某个应用的 Secret 增删成员，返回无权限 | 自建应用 Secret 只能读，不能写通讯录 | 写操作用通讯录同步 Secret（第 3 章） |
| Secret 出现在公开仓库或网页源代码里 | 示例代码写死了 Secret，直接提交或部署到前端 | Secret 只放在服务器端的配置里，配置不进代码仓库 |
| 程序每调一个接口前都调一次 `gettoken` | 不知道 token 能反复用 | 有效期内复用同一个 token（练习 2）。官方说频繁调 `gettoken` 会被限频 |

## 🎯 动手练习

### 练习 1：输出凭证时只显示开头几位

改第 1 步的程序，输出企业 ID、Secret、access_token，但 Secret 和 access_token 只显示开头 4 位，后面用 `****` 代替，并显示总长度。

**验收标准**：

- 企业 ID 完整显示；
- Secret 和 access_token 都只能看到开头 4 个字符；
- 能看到它们各有多少位。

### 练习 2：一个 access_token 连用两次

改第 2 步的程序：只调一次 `gettoken`，用同一个 token 连续调两次 `department/simplelist`，每次输出 errcode 和部门个数。

**验收标准**：

- 程序里 `gettoken` 只出现一次；
- 两次输出的 errcode 都是 0，部门个数相同（模拟接口里是 4）。

卡住了看文末参考答案。

## 📌 一句话总结

corpid 和 Secret 只用来换 access_token，业务接口一律带 access_token。

## 下一章

通讯录同步 Secret 在后台哪里开、怎么看？只读和「API 编辑通讯录」有什么区别？第 3 章到管理后台把它拿到手。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：写一个小函数 `Mask`，用范围写法 `s[..4]` 取开头 4 个字符，后面拼上 `****` 和长度。顶级语句的程序里，本地函数写在文件最后。`=>` 后面的表达式就是函数的返回值，等于写 `{ return …; }`。

```csharp
// Ch02Demo\Program.cs（练习 1 参考答案：输出凭证时只显示开头几位）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 换成你的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// 屏幕和日志里只留开头 4 位和总长度，够你核对「是不是同一个」，别人看到了也用不了
Console.WriteLine($"企业 ID：{corpId}");
Console.WriteLine($"Secret：{Mask(syncSecret)}");
Console.WriteLine($"access_token：{Mask(syncToken)}");

static string Mask(string s) => s.Length <= 4 ? "****" : $"{s[..4]}****（共 {s.Length} 位）";
```

模拟接口实测输出：

```
企业 ID：ww1234567890abcdef
Secret：通讯录同****（共 12 位）
access_token：MOCK****（共 39 位）
```

示例里的 Secret 是中文占位符，所以只有 12 位。换成真实 Secret 后，开头 4 位是字母或数字。

### 练习 2 参考答案

思路：`gettoken` 放在循环外面，循环里只调业务接口。`result["department_id"]?.AsArray().Count` 数出数组里有几项；出错时没有这个字段，`?.` 让结果变成空，不会抛异常。

```csharp
// Ch02Demo\Program.cs（练习 2 参考答案：一个 access_token 连用两次）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret"; // 换成你的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// 只换一次 token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

// 有效期内，同一个 token 可以调用任意多次，不用每次都换
for (int i = 1; i <= 2; i++)
{
    var result = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}");
    Console.WriteLine($"第 {i} 次：errcode = {result!["errcode"]}，部门数 = {result["department_id"]?.AsArray().Count}");
}
```

模拟接口实测输出：

```
第 1 次：errcode = 0，部门数 = 4
第 2 次：errcode = 0，部门数 = 4
```

同一个 token 在 7200 秒内可以一直用。过期以后怎么办，第 10 章讲。
