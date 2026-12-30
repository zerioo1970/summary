# 第 4A 章 后台准备三：创建自建应用并取得 Secret

> 这是插在第 4 章和第 5 章之间的一章。第 3、4 章准备好了「通讯录同步」的 Secret 和可信 IP，这一章再准备第二个 Secret：自建应用的 Secret。

## 这一章解决什么问题

第 3 章拿到的通讯录同步 Secret 能写通讯录，但在你新配置的 IP 上**读不到姓名、手机号、部门名称**。要读这些，得另建一个自建应用，用它的 Secret。这一章讲为什么要两个 Secret、在后台怎样建应用并拿到 Secret、可见范围和可信 IP 怎样设，最后写一个程序同时取两个 access_token，各调各的接口。

## 开始之前

- 前面你已经会了：
  - 第 2 章 2.4：通讯录同步 Secret 和自建应用 Secret 的权限范围不同；
  - 第 3 章：开启通讯录同步，取得通讯录同步 Secret，用 `gettoken` 验证过；3.4 节有每章用哪个 Secret 的表；
  - 第 4 章：在「通讯录同步」页面配置了企业可信IP，并会用 `from ip` 查电脑的公网 IP。
- 需要的环境：
  - Windows + VS 2026 + .NET 10 SDK；
  - 企业微信管理员账号，和装了企业微信客户端的手机或电脑（查看 Secret 时要用）。
- 本章预计用时：40 分钟（后台操作 15 分钟，程序 25 分钟）。
- 本章的程序第一次在一个程序里取两个 token：`syncSecret`（通讯录同步的 Secret）换 `syncToken`，`appSecret`（自建应用的 Secret）换 `appToken`。代码的写法第 5–7 章细讲，这里照抄即可。

本章的新概念有三个：**自建应用**、**AgentId**、**可见范围**。

---

## 4A.1 为什么还要一个自建应用

官方文档《通讯录同步接口调整》规定了通讯录同步 Secret 能做什么（来源：[通讯录同步接口调整](https://developer.work.weixin.qq.com/document/path/96079)，内容已转述）：

| 规定 | 具体内容 |
|---|---|
| 影响谁 | 管理后台「管理工具」→「通讯录同步」的 Secret。自建应用、代开发应用、第三方应用不受影响 |
| 影响哪些 IP | 新的 IP：过去 90 天通讯录同步没用过的 IP。2022 年 8 月 15 日开始灰度（先对一部分企业生效），8 月 22 日全量（对所有企业生效） |
| 新 IP 上还能做什么 | 读 ID（成员账号、部门 ID，用 `user/list_id`、`department/simplelist`）；新增、修改、删除这些写入接口不受影响 |
| 新 IP 上停用了什么 | 读取成员、获取部门成员、获取部门成员详情、获取部门列表、获取单个部门详情、导出成员、导出成员详情、导出部门 |
| 官方的建议 | 通讯录同步只用来把外部通讯录写进企业微信；要读姓名等信息，通过企业自建应用实现 |

你按第 4 章配置的可信 IP 是新加的，所以在你的企业里，读姓名、手机号、部门名称、导出都要换成**自建应用的 Secret**。

本书用到自建应用 Secret 的章节（完整的表在第 3 章 [3.4 节](第03章-后台准备一：开启通讯录同步并取得Secret.md)，以那张表为准）：

| 章节 | 用自建应用 Secret 做什么 |
|---|---|
| 第 14、26 章 | `user/get` 读成员详情、`department/get` 读部门名称 |
| 第 18–21、30 章 | 改完以后用 `user/get`、`department/get` 读回来核对 |
| 第 22 章练习 | 用 `user/get` 读 `status` |
| 第 27、28 章 | 读姓名、部门名称，和通讯录同步取的 ID 拼起来 |
| 第 36 章 | `tag/get` 要显示成员姓名时 |
| 第 40、41 章 | 读部门名称和成员详情 |
| 第 42–45 章部分练习 | 读详情 |
| 第 46–48 章 | 异步导出成员、部门、标签成员 |

第 1–12 章为了少讲一个概念，示例只用一个 Secret，连模拟接口演示；到了真实企业，其中读成员详情（`user/get`）的地方要换成本章的自建应用 Secret。

## 4A.2 自建应用是什么

**白话定义**：自建应用（Self-built App，企业自己在管理后台建的应用）原本是给员工用的工作台应用，比如请假、报销。每个应用有自己的 **AgentId**（应用 ID，一串数字）和 **Secret**。本书不做应用的界面，只借它的 Secret 换 access_token，用来读通讯录。

**用在什么场景**：

| 场景 | 为什么用自建应用 Secret |
|---|---|
| 读成员的姓名、职务、手机号 | 新 IP 上通讯录同步读不到（4A.1） |
| 读部门名称 | 同上，`department/get` 也在停用名单里 |
| 异步导出全部成员、部门 | 导出成员、导出部门也在停用名单里（第 46、47 章） |

**什么时候不该用它**：

| 情况 | 应该用什么 |
|---|---|
| 新增、修改、禁用、删除成员和部门，管理标签，异步导入 | 通讯录同步 Secret。全局错误码对 48002 的说明写明，写通讯录的接口只能用通讯录同步助手的 access_token（[全局错误码](https://developer.work.weixin.qq.com/document/path/90313)，内容已转述） |
| 取全部成员账号 | `user/list_id` 的文档写明只支持通讯录同步 Secret（[获取成员ID列表](https://developer.work.weixin.qq.com/document/path/96067)，内容已转述） |
| 需要手机号，而应用是 2022 年 6 月 20 日以后建的 | 服务端接口拿不到（4A.6），手机号要从你自己的系统里来 |

## 4A.3 后台操作：新建自建应用

![自建应用的详情页示意图](images/ch04A-01-自建应用详情页示意图.png)

示意图，按官方文档的说明绘制，实际界面以企业微信后台为准。

整个过程：

```mermaid
graph TB
    A["应用管理 → 应用 → 自建<br/>点「创建应用」"] --> B["填应用名称<br/>上传 logo"]
    B --> C["进入应用详情页<br/>记下 AgentId"]
    C --> D["点 Secret 旁的「查看」<br/>到管理员的企业微信里复制"]
    D --> E["可见范围设成根部门<br/>要读全公司时"]
    E --> F["配置应用自己的<br/>企业可信IP"]
    F --> G["用 4A.9 的程序<br/>验证两个 token"]
```

步骤：

1. 管理员登录管理后台 `https://work.weixin.qq.com/`。
2. 进入「应用管理」→「应用」→「自建」，点「创建应用」。
3. 填应用名称（例如「通讯录读取」）、上传 logo，创建。
4. 创建完成后，在应用列表里点进这个应用，详情页上有 AgentId 和 Secret。

| 要找的东西 | 位置 |
|---|---|
| AgentId | 应用详情页。本书的程序用不到它，发应用消息时才用 |
| Secret | 应用详情页，点「查看」（4A.4） |

菜单路径的依据：官方 [基本概念介绍](https://developer.work.weixin.qq.com/document/path/90665)（2023-10 更新）写的是「应用管理」→「应用」→「自建」，点进应用就能看到 Secret；官方 [简易教程](https://developer.work.weixin.qq.com/document/path/90487)（2022-01 更新）写的是「应用与小程序」→「应用」→「自建」→「创建应用」，设置 logo、名称后创建（内容已转述）。两处的一级菜单名称不同，本书按较新的「应用管理」写。⚠️ 以上后台操作未实机验证（沙箱里没有企业微信企业），按钮名称以后台为准。

## 4A.4 查看 Secret，设置可见范围

### 查看 Secret

点 Secret 旁边的「查看」，和第 3 章 3.3 节的通讯录同步 Secret 一样，Secret 会发到管理员的企业微信客户端里，在客户端里打开消息复制。⚠️ 自建应用的 Secret 是不是也这样发送，官方文档没有写，本书按第 3 章的流程推断，未核实。

| 要点 | 说明 |
|---|---|
| 每个应用一个 Secret | 建了几个自建应用就有几个 Secret，互不通用。程序里用的是哪个应用的，可见范围和可信 IP 就要在哪个应用里设 |
| 不要和通讯录同步的弄混 | 两个 Secret 外观差不多，都是一长串字母数字。复制时就在变量名上分清：`syncSecret`、`appSecret`（4A.9） |

### 可见范围

**可见范围**（visible range）决定哪些成员能在企业微信工作台看到这个应用，同时也是应用的**权限范围**：应用只能用接口读可见范围里的成员。可见范围可以选成员、部门、标签；选了部门，部门下的子部门和成员都在范围里（来源：[基本概念介绍](https://developer.work.weixin.qq.com/document/path/90665)，内容已转述）。

| 设置 | 结果 |
|---|---|
| 设成根部门（示例企业是「示例科技有限公司」） | 全公司的人都能读。本书按这样设 |
| 只设了销售部 | 只能读销售部的人。读华东区的王五时，`user/get` 返回 60111（第 14 章 14.7 改坏 1） |
| 没把某个人加进来 | 这个人在后台看得见，程序却报 60111「UserID不存在」，官方把「成员不在应用可见范围内」列为 60111 的原因之一 |

通讯录同步不用设可见范围，它的范围默认就是全公司（同一份官方文档）。

⚠️ 可见范围设成根部门以后，全公司的人都会在工作台看到这个应用。只用来读通讯录、不想让员工看到时有没有办法隐藏，未核实。

## 4A.5 应用自己的企业可信IP

官方 [开发前必读](https://developer.work.weixin.qq.com/document/path/90664) 写明：2022 年 6 月 20 日 20 点以后，新开启的通讯录同步和**新创建的自建应用**都必须配置可信 IP，只有配置了的 IP 能调接口（内容已转述）。

自建应用的可信 IP 和第 4 章「通讯录同步」页面那一处是**分开的**：

| 要配的地方 | 位置 | 管的是 |
|---|---|---|
| 通讯录同步的可信 IP（第 4 章已配） | 「管理工具」→「通讯录同步」页面 | 用 `syncSecret` 换的 token |
| 自建应用的可信 IP（本章要配） | 「应用管理」→「应用」→ 点进应用，页面下方的「企业可信IP」 | 用这个应用的 `appSecret` 换的 token |

填的 IP 和第 4 章一样，是企业微信看到的公网 IP（第 4 章 4.4、4.7 的办法）。两处都要填，少填一处，用那个 Secret 调接口就会报 60020。

自建应用可信 IP 的位置和第 4 章 4.5 一样，来自开发者社区的回答，不是官方文档；官方全局错误码对 60020 的说明里也提到要配置到「应用详情的企业可信IP」（内容已转述）。开发者社区有人反映配置前要先设置可信域名（应用网页使用的域名，本书不做网页，只是按后台要求填写），⚠️ 未核实。⚠️ 以上后台操作未实机验证。

## 4A.6 2022 年 6 月 20 日以后新建的应用读不到手机号

你现在新建的应用，一定属于这一类。官方的说法是：2022 年 6 月 20 日以后新创建的自建应用，成员的敏感信息要成员在登录应用时自主授权才能获取；这个日期以前建的应用不受影响（来源：[通讯录同步接口调整](https://developer.work.weixin.qq.com/document/path/96079) 的问答部分，内容已转述）。

| 读得到 | 读不到（敏感字段） |
|---|---|
| 账号、姓名、职务、部门、激活状态 | 手机、邮箱、企业邮箱、性别、头像、地址、员工个人二维码 |

具体哪些字段读不到、程序怎样写才不出错，见第 14 章 14.2 和 14.6；把手机号放进汇总表时的处理见第 27 章。本书需要手机号的地方，手机号都是本来就在你手上的（人事系统、Excel 表格）。

## 4A.7 原理：哪个接口用哪个 token

token 跟着 Secret 走（第 2 章 2.4）。一个程序里有两个 Secret，就换两个 token，每个接口用对应的那一个：

![哪个接口用哪个 token](images/ch04A-02-哪个接口用哪个token.png)

| token | 用它调的接口 |
|---|---|
| `syncToken`（通讯录同步） | `user/list_id`、`department/simplelist`、所有写入（成员、部门的新增、修改、删除）、异步导入（`batch/*`）、标签管理 |
| `appToken`（自建应用） | `user/get`、`department/get`、`tag/get`（要显示姓名时）、导出（`export/*`） |

和 SQL Server 对照：像一个程序里开两个连接字符串，一个用只能写同步表的登录，一个用只读报表库的登录。连接本身写法一样，区别全在登录名上，用错了就是权限错误。

## 4A.8 接口的原始格式

两个 token 都用 `gettoken` 换，格式见第 1 章 1.5 节，只是 `corpsecret` 不同：

```
GET https://qyapi.weixin.qq.com/cgi-bin/gettoken?corpid=企业ID&corpsecret=通讯录同步的Secret
GET https://qyapi.weixin.qq.com/cgi-bin/gettoken?corpid=企业ID&corpsecret=自建应用的Secret
```

两次的返回格式一样，`access_token` 的值不同。**从返回里看不出这个 token 是哪种**，所以程序里要靠变量名分清。

用错 token 时的返回：

| 情况 | errcode | 依据 |
|---|---|---|
| `syncToken` 从新 IP 调读详情的接口 | 48009 | 全局错误码 48009 的说明「不再允许通讯录同步助手从新增 IP 读取通讯录详情」（内容已转述）。读取成员等文档只写了「停用」，没写返回哪个错误码，⚠️ 真实服务器是不是返回 48009 未核实 |
| `appToken` 调写入接口 | 48002 | 全局错误码 48002 的说明第 1 条：写通讯录的接口只能用通讯录同步助手的 access_token 调用（内容已转述） |

两种情况的 errmsg 原文真实服务器都未核实（需要真实企业）。

模拟接口默认不区分两种 Secret。写本章时打开了模拟接口的区分开关：`corpsecret` 里含「自建应用」四个字的算自建应用 token，其余算通讯录同步 token，并假定 IP 都是新 IP。下面标「模拟接口实测（区分 Secret）」的结果都是这样得到的，48009、48002 的 errmsg 是模拟接口自拟的。

## 4A.9 第 1 步：两个 token 的通用写法

### 建项目

```
PS D:\wecom-study> dotnet new console -n Ch04ADemo
PS D:\wecom-study> cd Ch04ADemo
```

### 代码

`Program.cs` 整个替换成下面的代码，把 `corpId`、`syncSecret`、`appSecret` 三行换成你的企业 ID 和两个 Secret：

```csharp
// Ch04ADemo\Program.cs（第 1 步：两个 Secret 各换一个 token，各调各的接口）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";    // 取 ID 和写入用它：user/list_id、user/create 等（第 3 章）
string appSecret = "自建应用的Secret";       // 读详情用它：user/get、department/get 等（本章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 两个 Secret 各换一个 access_token。写法一样，只是 corpsecret 不同
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// ② 取全部账号：user/list_id 只能用 syncToken（第 13 章）
var resp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine("user/list_id 失败：" + page.ToJsonString()); return; }
var userIds = page["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct().ToList();
Console.WriteLine($"syncToken 调 user/list_id：{userIds.Count} 个账号 {string.Join("、", userIds)}");

// ③ 读一个人的详情：user/get 用 appToken（第 14 章）
var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid=zhangsan");
if ((int)u!["errcode"]! != 0) { Console.WriteLine("user/get 失败：" + u.ToJsonString()); return; }
Console.WriteLine($"appToken 调 user/get：{u["userid"]} {u["name"]} {u["position"]}");
```

### 运行

```
PS D:\wecom-study\Ch04ADemo> dotnet run
```

### 运行结果（模拟接口实测，区分 Secret 的开关打开和关闭时相同）

```
syncToken 调 user/list_id：5 个账号 zhangsan、lisi、wangwu、zhaoliu、sunqi
appToken 调 user/get：zhangsan 张三 销售经理
```

⚠️ 真实企业的成功输出未实机验证。

不换代码里的假企业 ID，直接连**真实服务器**（✅ 实测），第一次 `gettoken` 就停下：

```
{"errcode":40013,"errmsg":"invalid corpid, hint: [1797810613593750857204006], from ip: 18.212.34.19, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

### 拆解

| 代码 | 作用 |
|---|---|
| `syncSecret`、`appSecret` 两个变量 | 名字写明是哪种 Secret。第 27 章等用两个 Secret 的章节都这样命名 |
| 两段 `gettoken` | 写法完全一样，只换 `corpsecret`。两个都成功了才往下走，哪个失败就打印哪个的原始回答 |
| `user/list_id?access_token={syncToken}` | 取账号用通讯录同步的 token |
| `user/get?access_token={appToken}` | 读详情用自建应用的 token |
| 每个接口后面的 `errcode` 判断 | 用错 token 时，错误出现在调接口这一步，不是 `gettoken` 这一步。`gettoken` 只核对企业 ID 和 Secret 配不配对（第 3 章 3.5） |

第 ② 步里的 `PostAsJsonAsync` 和 `new { limit = 10000 }`（匿名对象，变成请求体 `{"limit":10000}`）是 [第 7 章](第07章-C＃发POST请求.md) 的内容；`.Select(x => (string)x!["userid"]!).Distinct().ToList()` 是 LINQ，取出每一项的 userid 再去掉重复的（为什么会重复见 [第 13 章](第13章-读取全部成员的账号.md)）。

## 4A.10 改坏一处试试

### 改坏 1：用 syncToken 调 user/get

把第 ③ 步的 `access_token={appToken}` 改成 `access_token={syncToken}`：

```csharp
var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={syncToken}&userid=zhangsan");
```

运行结果（模拟接口实测，区分 Secret）：

```
syncToken 调 user/list_id：5 个账号 zhangsan、lisi、wangwu、zhaoliu、sunqi
user/get 失败：{"errcode":48009,"errmsg":"api forbidden, mock: contact sync secret cannot read details from new ip, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=48009"}
```

通讯录同步的 token 能取账号，读详情时被拒绝。⚠️ 真实服务器：如果你的 IP 是历史 IP（2022 年 8 月 15 日以前就配在通讯录同步可信 IP 里的，定义见[第 3 章 3.4 节](第03章-后台准备一：开启通讯录同步并取得Secret.md#34-只读和api-编辑通讯录的区别)），这样写也能读到；新 IP 上返回什么未实测，按全局错误码应是 48009。

### 改坏 2：用 appToken 新增成员

把第 ③ 步整个换成用 `appToken` 调 `user/create`（第 17 章的接口）：

```csharp
// ③ 改坏：用 appToken 新增成员
var r = await http.PostAsJsonAsync($"user/create?access_token={appToken}", new { userid = "zhouba", name = "周八", mobile = "13800000006", department = new[] { 2 } });
var created = await r.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine("user/create：" + created!.ToJsonString());
```

运行结果（模拟接口实测，区分 Secret）：

```
syncToken 调 user/list_id：5 个账号 zhangsan、lisi、wangwu、zhaoliu、sunqi
user/create：{"errcode":48002,"errmsg":"api forbidden, mock: app secret cannot write contacts, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=48002"}
```

自建应用只能读。⚠️ 真实服务器的 48002 未实测，errmsg 原文未核实。模拟接口不打开区分开关时，这样写会返回 `{"errcode":0,"errmsg":"created"}`，所以不要拿默认的模拟接口来判断 Secret 用得对不对。

### 改坏 3：两个 Secret 填反了

把两个 Secret 的值互换：

```csharp
string syncSecret = "自建应用的Secret";
string appSecret = "通讯录同步的Secret";
```

运行结果（模拟接口实测，区分 Secret）：

```
syncToken 调 user/list_id：5 个账号 zhangsan、lisi、wangwu、zhaoliu、sunqi
user/get 失败：{"errcode":48009,"errmsg":"api forbidden, mock: contact sync secret cannot read details from new ip, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=48009"}
```

两个 `gettoken` 都成功了：企业微信只核对 Secret 是不是这个企业的，不知道你打算拿它做什么。错误要到调接口时才出现。

模拟接口只拦截 4A.8 表里的两种情况，所以 `user/list_id` 这一步照常成功。真实服务器上 `user/list_id` 文档写明只支持通讯录同步 Secret，填反以后很可能在第 ② 步就报错，返回哪个错误码 ⚠️ 未核实（第 27 章的错误码表写作「48002 等权限错误」）。

### 真实服务器上能测到的部分（✅ 实测）

用假 token `abc123` 分别调 `user/get`、`user/create`、`user/list_id`，三个都返回 40014：

```
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797810615486500977594308], from ip: 18.212.34.19, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
```

token 本身不对时，企业微信先报 40014，轮不到检查这是哪种 token。所以 48009、48002 只能在真实企业里、用真的 token 才能看到。

## 4A.11 出错了怎么办

| errcode | errmsg（开头部分） | 原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 48009 | ⚠️ 真实原文未核实（模拟接口自拟） | 用 `syncToken` 从新 IP 调 `user/get`、`department/get`、导出 | 这些接口换成 `appToken` | 模拟接口；真实服务器 ⚠️ 未实测 |
| 48002 | api forbidden（⚠️ 原文未核实） | 用 `appToken` 调写入接口；或者通讯录同步的权限是只读（第 3 章） | 写入换成 `syncToken` | 模拟接口；真实服务器 ⚠️ 未实测 |
| 60111 | userid not found | 成员不在自建应用的可见范围里（或账号确实不存在） | 可见范围设成根部门（4A.4） | 模拟接口；真实服务器 ⚠️ 未实测 |
| 60020 | not allow to access from your ip | 公网 IP 没加进**自建应用**的企业可信IP；只配了通讯录同步那一处 | 在应用详情页配置（4A.5） | ⚠️ 未实测 |
| 40001 | invalid credential | Secret 复制错，或者复制成了另一个应用的 Secret | 回应用详情页重新查看、完整复制 | 模拟接口；⚠️ 真实服务器未实测 |
| 40013 | invalid corpid | 企业 ID 不对 | 「我的企业」页面最下方复制 | ✅ 真实服务器 |
| 40014 | invalid access_token | token 不对：拼错、拿 Secret 当 token | 检查 token 变量 | ✅ 真实服务器 |

错误码含义依据 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)（内容已转述）。

---

## 🧱 类比

两个 Secret 像公司里的**两张门禁卡**：

| 门禁卡 | Secret |
|---|---|
| 仓库卡：能进仓库搬货、上架，但档案室进不去 | 通讯录同步 Secret：能写、能看 ID，读不了详情 |
| 档案室卡：能看档案，不能往仓库里搬东西 | 自建应用 Secret：能读详情，不能写 |
| 档案室卡上写着能看哪几个部门的档案 | 可见范围 |
| 每张卡分别登记能从哪个门进 | 两处企业可信IP分开配 |
| 刷错卡，门不开，卡本身没坏 | 用错 token，`gettoken` 成功，调接口报 48009 / 48002 |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 程序在模拟接口上全对，到真实企业读详情报错 | 默认的模拟接口不区分两种 Secret | 读详情一律用 `appToken`；到真实企业先用练习 2 的程序检查 `appSecret` |
| 通讯录同步那边配好了可信 IP，用自建应用还是 60020 | 两处可信 IP 是分开的 | 应用详情页里再配一次（4A.5） |
| 后台能看到的人，`user/get` 说不存在（60111） | 不在应用的可见范围里 | 可见范围设成根部门 |
| 新建的应用读出来手机号是空的 | 2022 年 6 月 20 日以后建的应用读不到敏感字段 | 服务端没有办法，手机号从自己的系统里取（4A.6） |
| 两个 Secret 换 token 都成功，调接口却报权限错误 | 两个 Secret 填反了，或者变量用混了 | 变量名写成 `syncSecret`、`appSecret`，对照 4A.7 的表 |

## 🎯 动手练习

### 练习 1：部门 ID 和部门名称

照第 1 步的写法取两个 token：用 `syncToken` 调 `department/simplelist` 取全部部门 ID（第 25 章的接口，返回的 `department_id` 数组里每项有 `id`、`parentid`），再用 `appToken` 逐个调 `department/get?id=…` 读部门名称（第 26 章的接口，名称在 `department.name`），输出 `部门 2：销售部（上级 1）` 这样的行。

**验收标准**：

- 示例企业输出 4 行，部门 1–4 的名称和上级都对；
- 把 `department/get` 那一行的 token 换成 `syncToken`，在打开区分开关的模拟接口上每个部门都显示读取失败 48009。

### 练习 2：检查 appSecret 有没有填对

写一个程序，只用 `appSecret` 换 token，调一次 `user/get` 读张三，按 errcode 输出提示：0 表示填对了；48009 表示填成了通讯录同步的 Secret；60111 提示检查可见范围；60020 提示检查应用的可信 IP；其他错误原样打印。

**验收标准**：

- `appSecret` 是 `自建应用的Secret` 时输出「填对了」；
- 改成 `通讯录同步的Secret`，在打开区分开关的模拟接口上输出 48009 的提示；
- 程序只读不写。

卡住了看文末参考答案。

## 📌 一句话总结

写入和取 ID 用 syncToken，读详情和导出用 appToken，两个都要配可信 IP。

## 下一章

两个 Secret 和两处可信 IP 都准备好了。第 5 章在 VS 2026 里建项目，正式调 `gettoken` 拿到 access_token，并讲清有效期。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：第 1 步的两段 `gettoken` 原样保留；`department/simplelist` 一次返回全部部门，循环里逐个 `department/get`。读某个部门失败时打印错误码，接着读下一个。

```csharp
// Ch04ADemo\Program.cs（练习 1 参考答案：syncToken 取部门 ID，appToken 读部门名称）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";    // department/simplelist 用它
string appSecret = "自建应用的Secret";       // department/get 用它

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// ① 部门 ID 列表：只有 ID 和上级，用 syncToken（第 25 章）
var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine("department/simplelist 失败：" + list.ToJsonString()); return; }

// ② 逐个读部门名称：department/get 用 appToken（第 26 章）
foreach (var d in list["department_id"]!.AsArray())
{
    int id = (int)d!["id"]!;
    var dj = await http.GetFromJsonAsync<JsonNode>($"department/get?access_token={appToken}&id={id}");
    if ((int)dj!["errcode"]! != 0) { Console.WriteLine($"部门 {id}：读取失败 {dj["errcode"]}"); continue; }
    Console.WriteLine($"部门 {id}：{dj["department"]!["name"]}（上级 {d["parentid"]}）");
}
```

运行结果（模拟接口实测，区分 Secret 的开关打开和关闭时相同）：

```
部门 1：示例科技有限公司（上级 0）
部门 2：销售部（上级 1）
部门 3：华东区（上级 1）
部门 4：销售部（上级 3）
```

`department/get` 改用 `syncToken` 时（模拟接口实测，区分 Secret）：

```
部门 1：读取失败 48009
部门 2：读取失败 48009
部门 3：读取失败 48009
部门 4：读取失败 48009
```

⚠️ 真实企业的输出未实机验证。

### 练习 2 参考答案

思路：只换一个 token，`user/get` 只读不写，用 `switch` 表达式把错误码翻译成提示。`code switch { 0 => …, 48009 => …, _ => … }` 按 `code` 的值选出一个结果，`_` 表示其他所有值，作用相当于 `switch` 语句的 `default`。

```csharp
// Ch04ADemo\Program.cs（练习 2 参考答案：检查 appSecret 是不是填成了通讯录同步的 Secret）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string appSecret = "自建应用的Secret";       // 要检查的就是这一个

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine("appSecret 换 token 失败：" + appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// ① 用 appToken 读一个人。只读，不改任何数据
var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid=zhangsan");
int code = (int)u!["errcode"]!;

// ② 按错误码给出提示
string hint = code switch
{
    0 => "appSecret 能读成员详情，填对了",
    48009 => "appSecret 填成了通讯录同步的 Secret，换成自建应用的 Secret",
    60111 => "账号 zhangsan 不存在，或者不在自建应用的可见范围里（第 14 章）",
    60020 => "电脑的公网 IP 不在自建应用的企业可信IP里（本章 4A.5）",
    _ => "其他错误：" + u.ToJsonString(),
};
Console.WriteLine($"user/get 返回 {code}：{hint}");
```

运行结果（模拟接口实测，区分 Secret）：

```
user/get 返回 0：appSecret 能读成员详情，填对了
```

`appSecret` 改成 `通讯录同步的Secret` 时：

```
user/get 返回 48009：appSecret 填成了通讯录同步的 Secret，换成自建应用的 Secret
```

用模拟接口的 `MOCK_FAIL_USERS=zhangsan` 模拟张三不在可见范围时：

```
user/get 返回 60111：账号 zhangsan 不存在，或者不在自建应用的可见范围里（第 14 章）
```

⚠️ 这个检查依赖真实服务器在这种情况下返回 48009，未实测（4A.8）。你的 IP 如果是历史 IP，填成通讯录同步的 Secret 也会返回 0，检查不出来。连真实服务器、不换假企业 ID 时输出 `appSecret 换 token 失败：{"errcode":40013,…}`（✅ 实测）。
