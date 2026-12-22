# 第 22 章 邀请成员激活企业微信

## 这一章解决什么问题

你用程序把新员工加进了通讯录（第 17 章，新增时写了 `to_invite = false`，当时没发邀请），但这些人在企业微信里一直显示「未激活」：他们没登录过，收不到消息，也用不了审批、打卡。挨个打电话让人去下载企业微信太慢。这一章用 `batch/invite` 接口，让企业微信替你给这些人发邀请通知。

## 开始之前

- 前面几章你已经会了：
  - 第 13 章：用 `user/list_id` 取出全部账号并去重；
  - 第 14 章：用 `user/get` 读一个人的详情，其中 `status` 字段是激活状态；
  - 第 17 章：用 `user/create` 新增成员，新增的人是「未激活」。`to_invite` 不传时默认 true，企业微信新增时就会自动发邀请；第 17 章的代码为了不给测试手机号发短信，写的是 `to_invite = false`，这些人还没收到邀请，正好用本章补发；
  - 第 21 章：用 `user/batchdelete` 一次处理一批账号，传的是账号数组。本章的 `batch/invite` 也是传数组，但处理方式不同：有无效账号时不会整批失败（22.4）。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：40 分钟。

本章的新概念有两个：**激活**、**部分无效**。

---

## 22.1 这个接口是做什么的

**白话定义**：`batch/invite`（邀请成员）让企业微信给你指定的成员发一条邀请通知（通过微信或邮件），告诉他「你已经被加入某某企业，请登录企业微信」。可以按账号、按部门、按标签指定要邀请的人。

**用在什么场景**：

| 场景 | 做法 |
|---|---|
| 用程序批量新增了一批新员工，新增时写了 `to_invite = false` | 确认名单无误后调一次本接口，新员工就会收到通知。新增时没写 `to_invite`（默认 true）的人已经自动收到过邀请，不用再调 |
| 每周检查一次还有谁没激活，再催一次 | 先找出 `status` 是 4 的人（本章练习），再邀请 |
| 新成立的部门，全部门的人都要用企业微信 | 按部门 ID 邀请，不用一个个列账号 |

**什么时候不该用它**：

| 情况 | 应该怎么办 |
|---|---|
| 你想让程序替员工「激活」 | 做不到。激活必须由员工本人登录企业微信完成（22.2） |
| 你还没把这个人加进通讯录 | 先用第 17 章的 `user/create` 新增，再邀请。本接口不会新增成员 |
| 你想让企业外的人自己扫码申请加入 | 用第 23 章的加入企业二维码 |
| 这个人已经是「已禁用」（status 2） | 先用第 19 章启用。对已禁用的人发邀请会怎样，文档没写（⚠️ 未核实） |
| 同一个人刚邀请过 | 不要重复调。官方文档说同一用户只须邀请一次（22.5） |

## 22.2 原理：什么是「激活」

第 14 章读成员详情时，返回里有一个 `status` 字段（激活状态）。官方文档定义了 4 个值（来源：[读取成员](https://developer.work.weixin.qq.com/document/path/90196)，内容已转述）：

| status | 含义 | 怎样变成这个状态 |
|---|---|---|
| 1 | 已激活 | 成员本人登录过企业微信，或者关注过微信插件 |
| 2 | 已禁用 | 管理员禁用（第 19 章 `enable = 0`） |
| 4 | 未激活 | 新增成员后，本人还没登录过企业微信，也没关注过微信插件 |
| 5 | 退出企业 | 成员本人退出了企业 |

所以「激活」（activate，成员本人第一次登录企业微信、进入你的企业）是**员工自己的动作**。管理员和程序能做的只是「把人加进通讯录」和「提醒他去登录」。

![激活是成员本人完成的，接口只负责发邀请](images/ch22-01-激活的过程.png)

整个过程：

```mermaid
graph TB
    A["user/create 新增成员<br/>status = 4 未激活"] --> B["batch/invite 发邀请"]
    B --> C["企业微信通过微信或邮件<br/>通知成员"]
    C --> D{"成员本人<br/>登录企业微信了吗"}
    D -- 登录了 --> E["status = 1 已激活"]
    D -- 没登录 --> F["status 还是 4<br/>过几天再查、再提醒"]
```

要记住的一点：**调用成功以后，`status` 不会马上变**。邀请只是发通知，员工什么时候登录不由你控制。在模拟接口上实测，第 1 步邀请李四以后再读李四的详情，`status` 仍然是 4（模拟接口按这个规则实现；真实企业里邀请后的状态 ⚠️ 未实机验证）。

## 22.3 接口的原始格式

### 请求

```
POST https://qyapi.weixin.qq.com/cgi-bin/batch/invite?access_token=ACCESS_TOKEN
```

请求体（JSON）：

```json
{
  "user": ["lisi", "zhaoliu"],
  "party": [2, 3],
  "tag": [1]
}
```

| 参数 | 位置 | 必填 | 说明 |
|---|---|---|---|
| access_token | 网址 | 是 | 第 5 章取得的调用凭证 |
| user | 请求体 | 否 | 成员账号（userid）数组，**最多 1000 个** |
| party | 请求体 | 否 | 部门 ID 数组（数字），**最多 100 个** |
| tag | 请求体 | 否 | 标签 ID 数组（数字），**最多 100 个** |

三个参数都是「否」，但**不能三个都不传**。三个可以同时传，企业微信会邀请三者覆盖到的所有人。超过数量上限时返回什么错误码，文档没有写（⚠️ 未核实）。2000 人以内的企业，一次邀请的账号超过 1000 个的情况很少见，本章练习的答案用 `Chunk(1000)` 分批，以防万一。

**权限**：官方文档写的是「须拥有指定成员、部门或标签的查看权限」。本教程统一用「通讯录同步」的 Secret，它能看到整个通讯录，满足这个要求。用自建应用的 Secret 能不能调、能邀请到哪些人，文档没有明确说（⚠️ 未核实）。

### 返回

```json
{
  "errcode": 0,
  "errmsg": "ok",
  "invaliduser": ["nobody"],
  "invalidparty": [99],
  "invalidtag": [99]
}
```

| 字段 | 类型 | 说明 |
|---|---|---|
| errcode | 数字 | 0 表示请求被接受了，**不代表每个人都邀请到了**（22.4） |
| errmsg | 字符串 | 错误说明，成功时是 `ok` |
| invaliduser | 字符串数组 | 无效的账号：不存在，或者你没有权限看这个人 |
| invalidparty | 数字数组 | 无效的部门 ID |
| invalidtag | 数字数组 | 无效的标签 ID |

格式依据官方文档 [邀请成员](https://developer.work.weixin.qq.com/document/path/90975)（内容已转述）。

## 22.4 原理：部分无效，邀请照样执行

官方文档说：有一部分接收人无权限或不存在时，**邀请仍然执行**，只是把无效的部分放在 `invaliduser`、`invalidparty`、`invalidtag` 里返回。这就是本章的第二个新概念「部分无效」。

和第 21 章的批量删除对比一下：

| | 第 21 章 `user/batchdelete` | 本章 `batch/invite` |
|---|---|---|
| 名单里有一个不存在的账号 | 整批失败，返回错误码，一个人也没删 | 其他人照常邀请，errcode 是 0 |
| 你怎样知道哪些没处理 | 看 errcode | 看三个 invalid 数组 |

所以判断邀请结果要分两步：先看 `errcode` 是不是 0（请求有没有被接受），再看三个数组是不是空的（哪些没邀请到）。只看 errcode 会漏掉拼错的账号（22.8 改坏 2）。

## 22.5 原理：频率限制

官方文档对邀请频率的说明（内容已转述）：

| 规则 | 对你写程序的影响 |
|---|---|
| 同一个用户只须邀请一次 | 不要每天定时把所有未激活的人都邀请一遍 |
| 被邀请的人如果没装企业微信，3 天内每天会收到一次通知，最多 3 天 | 邀请一次，企业微信自己会再提醒 2 次 |
| 邀请频率是**异步检查**的，接口返回成功不代表对方一定收到 | 返回 errcode 0 但超过了频率，通知会被丢掉，你从返回里看不出来 |

文档**没有写**具体数字，比如同一个人一天最多能邀请几次、一个企业一天最多能邀请多少人（⚠️ 未核实）。稳妥的做法是：同一个人邀请过一次以后，至少隔几天再查他的 `status`，还是 4 再提醒一次，并且在自己的程序里记下邀请时间。

此外，所有接口都受第 12 章讲的基础频率限制（每企业调用单个接口每分钟不超过 1 万次）。邀请一次可以带 1000 个账号，2000 人的企业正常使用碰不到这个上限。

## 22.6 第 1 步：邀请一个人，先看返回

示例企业里李四是未激活（status 4）。先只邀请他一个人，看看返回什么。

### 建项目

在 VS 2026 里新建 C# 控制台应用，项目名称 `Ch22Demo`，位置 `D:\wecom-study`，框架选「.NET 10.0」，「不使用顶级语句」不要勾（步骤同第 13 章）。⚠️ VS 界面操作未实机验证。命令行：

```
PS D:\wecom-study> dotnet new console -n Ch22Demo
```

### 代码

`Program.cs` 整个替换成：

```csharp
// Ch22Demo\Program.cs（第 1 步：邀请一个人，先看看返回了什么）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 本教程统一用「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 邀请李四。user 是数组，只邀请一个人也要写成数组
var resp = await http.PostAsJsonAsync($"batch/invite?access_token={token}", new { user = new[] { "lisi" } });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 第一次调用，先把原始 JSON 打印出来
Console.WriteLine(result!.ToJsonString());
```

### 运行

```
PS D:\wecom-study\Ch22Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
{"errcode":0,"errmsg":"ok","invaliduser":[],"invalidparty":[],"invalidtag":[]}
```

⚠️ 真实企业的成功输出未实机验证。模拟接口在成功时也返回三个空数组，依据是真实服务器连报错时都带着这三个空数组（22.8 改坏 3 用 curl 实测过），所以你的代码要按「数组可能是空的」来写。

### 拆解

| 代码 | 作用 |
|---|---|
| `new { user = new[] { "lisi" } }` | 变成请求体 `{"user":["lisi"]}`。只邀请一个人也要写成数组，`user = "lisi"` 是字符串，不符合文档格式 |
| `batch/invite` | 注意地址是 `batch/` 开头，不是 `user/` 开头 |
| `result!.ToJsonString()` | 第一次调用先看原始 JSON。这里能看到成功时也有三个 invalid 数组，只是是空的 |

## 22.7 第 2 步：按人、部门、标签邀请，检查无效的部分

这一步同时传账号、部门、标签，并故意放进去不存在的账号 `nobody`、部门 99、标签 99，看程序怎样把它们找出来。

`Program.cs` 整个替换成：

```csharp
// Ch22Demo\Program.cs（第 2 步：按人、部门、标签邀请，检查哪些无效）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 本教程统一用「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 三种范围可以一起传：账号是字符串，部门 ID 和标签 ID 是数字。
//    nobody、部门 99、标签 99 在示例企业里不存在，故意放进来看返回
var body = new
{
    user = new[] { "lisi", "nobody" },
    party = new[] { 2, 99 },
    tag = new[] { 2, 99 }
};
var resp = await http.PostAsJsonAsync($"batch/invite?access_token={token}", body);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }

// ③ errcode 是 0 只说明请求被接受了；无效的部分放在这三个数组里，要逐个看
//    数组可能是空的，也可能干脆没有这个字段，两种情况都按「没有无效的」处理
var badUsers = result["invaliduser"]?.AsArray() ?? new JsonArray();
var badParties = result["invalidparty"]?.AsArray() ?? new JsonArray();
var badTags = result["invalidtag"]?.AsArray() ?? new JsonArray();

if (badUsers.Count + badParties.Count + badTags.Count == 0)
{
    Console.WriteLine("邀请已提交，没有无效的账号、部门、标签");
    return;
}
Console.WriteLine("邀请已提交，但下面这些没有邀请到：");
foreach (var u in badUsers) Console.WriteLine($"  账号 {u}");
foreach (var p in badParties) Console.WriteLine($"  部门 {p}");
foreach (var t in badTags) Console.WriteLine($"  标签 {t}");
```

### 运行结果（模拟接口实测）

```
邀请已提交，但下面这些没有邀请到：
  账号 nobody
  部门 99
  标签 99
```

模拟接口收到的请求体：

```
{"user":["lisi","nobody"],"party":[2,99],"tag":[2,99]}
```

`lisi`、部门 2（销售部）、标签 2（华东区项目组）都有效，企业微信会邀请它们覆盖的人；三个无效的单独列了出来。

### 拆解

| 代码 | 作用 |
|---|---|
| `party = new[] { 2, 99 }` | 部门 ID 是数字数组，序列化后是 `[2,99]`，不带引号 |
| `result["invaliduser"]?.AsArray()` | 字段存在就转成数组；字段不存在时 `?.` 得到 null |
| `?? new JsonArray()` | null 时换成一个空数组，后面统一用 `Count` 判断，不用分两种情况写 |
| `badUsers.Count + badParties.Count + badTags.Count == 0` | 三个数组都空才算全部有效 |
| `foreach (var u in badUsers)` | 数组元素是 `JsonNode`，放进 `$"..."` 直接输出值 |

部门里有多少人、其中谁已经激活，接口都不返回。部门 2 里的张三已经激活，企业微信会不会还给他发通知，文档没写（⚠️ 未核实）。想精确控制只邀请未激活的人，就按账号邀请（本章练习）。

## 22.8 改坏一处试试

### 改坏 1：把 user 写成 users

在第 1 步的代码里，把匿名对象的属性名 `user` 写成 `users`：

```csharp
var resp = await http.PostAsJsonAsync($"batch/invite?access_token={token}", new { users = new[] { "lisi" } });
```

模拟接口收到 `{"users":["lisi"]}`，返回（模拟接口实测）：

```
{"errcode":40031,"errmsg":"invalid user list, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40031"}
```

企业微信不认识 `users` 这个字段，相当于 `user`、`party`、`tag` 三个都没传。文档只说三者不能同时为空，**没写**这时返回哪个错误码。40031 是模拟接口用的码，官方全局错误码里 40031 的含义是「不合法的UserID列表」，说的不是这种情况；真实错误码未核实。全局错误码里另有 81012「缺失可见范围」（请求没有填写 UserID、部门ID、标签ID），可能是它，⚠️ 未核实。匿名对象的属性名（转成小驼峰后，第 7 章）就是 JSON 字段名，C# 编译器不会帮你检查拼写。

### 改坏 2：账号拼错

把第 1 步的 `"lisi"` 写成 `"lisii"`，运行结果（模拟接口实测）：

```
{"errcode":0,"errmsg":"ok","invaliduser":["lisii"],"invalidparty":[],"invalidtag":[]}
```

errcode 是 0，但 `lisii` 在 `invaliduser` 里，**一个人也没邀请到**。如果你的程序只判断 errcode，就会以为邀请成功了。这就是第 2 步要逐个检查三个数组的原因。

### 改坏 3：网址里的 access_token 拼错，又没判断 errcode

在第 2 步的代码里，把 `access_token=` 写成 `acess_token=`，并删掉判断 `result` 的 errcode 那一行。

真实服务器的返回（用 curl 实测）：

```
{"errcode":41001,"errmsg":"access_token missing, hint: [1797437705160662275469605], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=41001","invaliduser":[],"invalidparty":[],"invalidtag":[]}
```

注意报错的返回里**也带着三个空数组**。程序没判断 errcode，看到三个数组都空，输出（模拟接口实测）：

```
Program.cs(28,16): warning CS8602: Dereference of a possibly null reference.
邀请已提交，没有无效的账号、部门、标签
```

第一行是编译器的警告（路径已缩短）：删掉判断那一行后，编译器发现 `result` 可能是 null。第二行看起来一切正常，其实调用根本没成功，没有人被邀请。先判断 errcode，再看 invalid 数组，顺序不能反。

## 22.9 出错了怎么办

| errcode | errmsg（开头部分） | 原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40013 | invalid corpid | 企业 ID 填错 | 到管理后台「我的企业」页面最下方复制企业 ID | ✅ 真实服务器 |
| 41001 | access_token missing | 网址里没有 `access_token` 参数 | 检查 `?access_token=` 的拼写 | ✅ 真实服务器 |
| 40014 | invalid access_token | access_token 不对 | 重新调 `gettoken` 取 | ✅ 真实服务器 |
| （未知） | | `user`、`party`、`tag` 都没传，或者字段名拼错 | 检查匿名对象的属性名 | ⚠️ 未核实。模拟接口用的是 40031（官方含义是「不合法的UserID列表」），真实错误码未核实，可能是 81012「缺失可见范围」 |
| （未知） | | `user` 超过 1000 个，或 `party`、`tag` 超过 100 个 | 用 `Chunk` 分批 | ⚠️ 未核实 |
| 60020 | not allow to access from your ip | 电脑的公网 IP 不在企业可信IP里 | 按第 4 章添加 IP | ⚠️ 未实测 |
| 48002 | api forbidden | 用的 Secret 没有这个接口的权限 | 换成通讯录同步的 Secret | ⚠️ 未实测 |
| 45009 | ⚠️ 未核实 | 接口调用超过限制 | 见第 12 章，等一会再调 | ⚠️ 未实测。模拟接口的 errmsg 写的是 `api freq out of limit`，真实服务器的原文未核实（第 12 章 12.3） |

真实服务器的报错是用假企业 ID、假 access_token 实测的。errcode 0 但 invalid 数组不空的情况不是错误码，见 22.4。

---

## 🧱 类比

`batch/invite` 很像人事部给新员工发「入职报到通知」：

| 企业微信 | 入职报到 |
|---|---|
| `user/create` 新增成员，status 4 | 人事系统里建好了员工档案，人还没来报到 |
| `batch/invite` | 人事部发短信通知「请于某日来报到」 |
| invaliduser | 名单里有人的手机号查不到，这条通知没发出去 |
| 员工登录企业微信，status 变成 1 | 员工本人来公司报到 |
| 3 天内每天提醒一次 | 没来报到的，人事部再打两次电话 |

通知发出去不等于人来了；员工来没来，要再查档案（`user/get` 的 status）。

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 调用成功了，但读详情 status 还是 4 | 邀请只是发通知，激活要本人登录 | 过几天再查 status，不要以为接口有问题 |
| errcode 是 0，但有人说没收到邀请 | 账号拼错落进了 `invaliduser`；或者受频率限制，通知被异步丢弃 | 检查三个 invalid 数组；同一个人不要频繁重复邀请 |
| 没判断 errcode，程序说「没有无效的」，其实没调成功 | 真实服务器报错时也返回三个空数组（22.8 改坏 3） | 先判断 errcode，再看 invalid 数组 |
| 每天定时把未激活的人全邀请一遍 | 文档说同一用户只须邀请一次，没装企业微信的人会自动收到 3 天通知 | 记录邀请时间，隔几天、确认还是 4 再提醒 |

## 🎯 动手练习

### 练习：找出全部未激活的人，再邀请

把第 13、14 章和本章串起来：取出企业全部账号，逐个读详情，`status` 是 4 的列出来，然后一次邀请。

**验收标准**：

- 每个未激活的人输出一行 `未激活：账号 姓名`；
- 最后输出 `已提交邀请 N 人，无效 M 人`，N 等于未激活的人数；
- 没有未激活的人时，输出 `没有未激活的成员，不用邀请`，不调用 `batch/invite`；
- 未激活的人超过 1000 个时能分批邀请（示例企业只有 1 个，写对就行）。

卡住了看文末参考答案。

## 📌 一句话总结

`batch/invite` 只发通知，激活靠本人登录；errcode 是 0 还要看三个 invalid 数组。

## 下一章

除了按名单邀请，还可以生成一张「加入企业」的二维码，让员工自己扫码加入。第 23 章讲 `corp/get_join_qrcode`。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习参考答案

思路：

1. 用第 13 章的 `user/list_id` 取出全部账号，`Distinct()` 去重；
2. 用第 14 章的 `user/get` 逐个读详情，`status` 是 4 的放进列表。`user/get` 要用自建应用的 Secret，所以程序开头取两个 access_token；
3. 列表为空就结束；不为空就用 `Chunk(1000)` 切成每份最多 1000 个，每份调一次 `batch/invite`。

```csharp
// Ch22Demo\Program.cs（练习参考答案：找出全部未激活的人，再邀请）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // user/list_id、batch/invite 用它
string appSecret = "自建应用的Secret";     // user/get 读详情用它（第 14 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;
var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// ① 第 13 章：取出全部账号并去重
var resp = await http.PostAsJsonAsync($"user/list_id?access_token={token}", new { limit = 10000 });
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }
var userIds = page["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct().ToList();

// ② 第 14 章：逐个读详情，status 是 4 的就是未激活
var inactive = new List<string>();
foreach (var id in userIds)
{
    var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={id}");
    if ((int)u!["errcode"]! != 0) { Console.WriteLine($"读取 {id} 失败：{u.ToJsonString()}"); continue; }
    if ((int)u["status"]! == 4)
    {
        inactive.Add(id);
        Console.WriteLine($"未激活：{id} {u["name"]}");
    }
}
if (inactive.Count == 0) { Console.WriteLine("没有未激活的成员，不用邀请"); return; }

// ③ 一次最多邀请 1000 个账号，Chunk(1000) 把名单切成每份不超过 1000 个
foreach (var batch in inactive.Chunk(1000))
{
    var r = await http.PostAsJsonAsync($"batch/invite?access_token={token}", new { user = batch });
    var result = await r.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
    var bad = result["invaliduser"]?.AsArray() ?? new JsonArray();
    Console.WriteLine($"已提交邀请 {batch.Length} 人，无效 {bad.Count} 人");
    foreach (var b in bad) Console.WriteLine($"  无效账号 {b}");
}
```

模拟接口实测输出：

```
未激活：lisi 李四
已提交邀请 1 人，无效 0 人
```

模拟接口收到的请求依次是：2 次 `gettoken`（两个 Secret 各一次）、1 次 `user/list_id`、5 次 `user/get`（zhangsan、lisi、wangwu、zhaoliu、sunqi）、1 次 `batch/invite`，请求体是 `{"user":["lisi"]}`。

| 代码 | 作用 |
|---|---|
| `.Select(x => (string)x!["userid"]!).Distinct().ToList()` | 第 13 章第 2 步的 `foreach` 写成了一行 LINQ，效果一样 |
| `(int)u["status"]! == 4` | 只挑未激活的。已禁用（2）、退出企业（5）的人不邀请 |
| `continue` | 某个人读取失败时记一行，接着处理下一个，不让一个人的问题中断整个名单 |
| `inactive.Chunk(1000)` | .NET 6 起 LINQ 自带的方法，把列表切成每份最多 1000 个的数组。`batch` 的类型是 `string[]`，可以直接放进匿名对象 |

2000 人的企业要调 2000 次 `user/get`，每分钟 1 万次的基础频率限制够用。
