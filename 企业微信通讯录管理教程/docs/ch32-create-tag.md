# 第 32 章 标签是什么，新建一个标签

## 这一章解决什么问题

公司要给各部门的消防安全员发一条培训通知。这些人分散在销售部、华东区、行政，没有一个部门正好是「全体消防安全员」。为这个专门建一个部门不合适：一个人的部门代表他的汇报关系，不能因为兼了个安全员就挪位置。企业微信给这种「按某个共同点把人归在一起」的需求准备了**标签**（tag）。这一章讲标签和部门有什么不同，然后用 `tag/create` 新建一个标签，并讲清楚**标签归谁管**，这决定了第 33–38 章用哪个 Secret。

## 开始之前

- 前面几章你已经会了：
  - 第 14、26 章：读详情用自建应用的 Secret，应用只能读到**可见范围**里的数据；
  - 第 25、28 章：部门是一棵树，靠 parentid 分层；
  - 第 29 章：用 `department/create` 新建部门，返回新 ID，重名时报错。本章的 `tag/create` 写法几乎一样。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：45 分钟。

本章的新概念有两个：**标签和部门的区别**、**标签归创建它的应用**。

---

## 32.1 标签是什么

**白话定义**：标签（tag）是贴在成员身上的一个名称，比如「管理层」「消防安全员」。一个标签可以贴给很多人，也可以直接贴给整个部门；一个人可以同时有好几个标签。标签之间没有上下级。

示例企业里本来有两个标签：1「管理层」（张三、王五），2「华东区项目组」（赵六，以及整个部门 3）。

![部门是一棵树，标签是贴在人身上的「便签」](images/ch32-01-部门和标签.png)

### 标签和部门的区别

| 方面 | 部门 | 标签 |
|---|---|---|
| 结构 | 一棵树，有上下级，最多 15 层 | 平的，没有上下级 |
| 一个人能在几个 | 可以在几个部门（第 13 章），但通常代表正式的汇报关系 | 想贴几个贴几个，也可以一个都没有 |
| 能放进去的 | 成员、子部门 | 成员，也可以放整个部门（`partylist`，第 37 章） |
| 名称重复 | 同一上级下不能重名（第 29 章） | 全企业不能重名（32.7 改坏 1） |
| 改了会影响什么 | 后台通讯录里的位置、负责人、汇报线 | 只影响「按标签」做的事，人在通讯录里的位置不变 |
| 谁能改 | 通讯录同步的 Secret，全公司 | 创建这个标签的应用（32.3） |
| 数量上限 | 部门总数 3 万 | 标签总数 3000 个；每个标签下的部门数和人数加起来不超过 3 万 |

数量上限来源：[创建部门](https://developer.work.weixin.qq.com/document/path/90205)、[创建标签](https://developer.work.weixin.qq.com/document/path/90210)、[增加标签成员](https://developer.work.weixin.qq.com/document/path/90214)，内容已转述。

### 标签用在什么场景

| 场景 | 怎么用 |
|---|---|
| 按人群发消息 | 发应用消息时可以按标签指定接收人，标签里的人都收到。发消息的接口不在本教程范围内，⚠️ 未实测 |
| 设置应用的可见范围 | 可见范围可以配置成员、部门和标签；配了标签，标签里的部门和成员都能看到这个应用（来源：[基本概念介绍](https://developer.work.weixin.qq.com/document/path/90665)，内容已转述）。比如「报销审批」应用只给「财务审批人」标签可见 |
| 跨部门的角色 | 消防安全员、新员工导师、党员、工会委员：人分散在各部门，又需要被一起找出来 |
| 临时的一组人 | 一个跨部门项目组，项目结束删掉标签（第 34 章），人的部门不受影响 |

**什么时候不该用标签**：

| 情况 | 应该用什么 |
|---|---|
| 这组人就是一个正式部门，有负责人、有汇报关系 | 部门（第 29 章） |
| 只是给某一个人记一条信息，比如工号、入职日期 | 成员的扩展属性或别名（第 17、18 章），不是标签 |
| 给**客户**（外部联系人）打标签 | 那是「客户联系」里的企业客户标签，另一套接口，本教程不涉及 |

## 32.2 怎样决定用部门还是标签

```mermaid
graph TB
    A["要把一批人归在一起"] --> B{"这是他们的<br/>正式汇报关系？"}
    B -- 是 --> C["用部门<br/>第 29 章"]
    B -- 否 --> D{"一个人可能<br/>同时属于好几组？"}
    D -- 是 --> E["用标签<br/>本章"]
    D -- 否 --> F{"要用来发消息<br/>或设可见范围？"}
    F -- 是 --> E
    F -- 否 --> G["两个都行<br/>不想动通讯录就用标签"]
```

## 32.3 原理：标签归创建它的应用

这是本章第二个新概念，也是标签和部门最不一样、最容易踩坑的地方。

部门没有「主人」：通讯录同步的 Secret 对全公司的部门都能增删改。标签有主人：**谁创建的标签，就归谁**。官方文档的说法（内容已转述）：

| 接口 | 文档里的权限说明 | 来源 |
|---|---|---|
| `tag/create` 创建标签 | 创建的标签属于调用的应用，只有这个应用的 Secret 才能给它增删成员 | [创建标签](https://developer.work.weixin.qq.com/document/path/90210) |
| `tag/update`、`tag/delete` 改名、删除 | 调用的应用必须是这个标签的创建者 | [更新标签名字](https://developer.work.weixin.qq.com/document/path/90211)、[删除标签](https://developer.work.weixin.qq.com/document/path/90212) |
| `tag/addtagusers`、`tag/deltagusers` 加人、去人 | 调用的应用必须是标签的创建者，并且成员在应用的可见范围里 | [增加标签成员](https://developer.work.weixin.qq.com/document/path/90214)、[删除标签成员](https://developer.work.weixin.qq.com/document/path/90215) |
| `tag/list` 列出标签 | 自建应用或通讯录同步都能取到所有标签 | [获取标签列表](https://developer.work.weixin.qq.com/document/path/90216) |
| `tag/get` 查看标签成员 | 没有限制，但只返回应用可见范围里的成员 | [获取标签成员](https://developer.work.weixin.qq.com/document/path/90213) |

全局错误码 60011「指定的成员/部门/标签参数无权限」的说明里专门举了这个例子：往标签里加成员时，标签不是这个应用创建的，即使标签在可见范围里，也没有编辑权限（来源：[全局错误码](https://developer.work.weixin.qq.com/document/path/90313)，内容已转述）。

![标签归创建它的应用：谁建的，谁才能改](images/ch32-02-谁建的标签谁管.png)

### 本书用哪个 Secret

**本书统一用通讯录同步的 Secret 创建和管理标签**。理由：

| 理由 | 说明 |
|---|---|
| 和第 17–31 章一致 | 改通讯录的事都交给通讯录同步，读详情交给自建应用 |
| 写入接口不受 2022 年的调整影响 | [通讯录同步接口调整](https://developer.work.weixin.qq.com/document/path/96079) 停用的只是读详情的接口，名单里没有标签接口（内容已转述） |
| 权限范围是全公司 | 通讯录同步不用配可见范围，默认就是全公司（来源：[基本概念介绍](https://developer.work.weixin.qq.com/document/path/90665)），给任何人加标签都不会因为「不在可见范围」失败 |
| 标签归属清楚 | 用它建的标签归它，第 33、34、37、38 章改名、删除、加人、去人都用同一个 Secret。第 35、36 章只读不改，其中第 36 章要显示成员姓名，读 `tag/get` 时换成自建应用的 Secret（36.2） |

**要记住的规则**：用哪个 Secret 建的标签，以后就一直用那个 Secret 改。中途换 Secret，会对自己建的标签报 60011。

### 文档没说清的地方

| 问题 | 现状 |
|---|---|
| 自建应用能不能调 `tag/create` 建自己的标签 | ⚠️ 未核实。「创建标签」说标签属于创建它的应用，似乎可以；「通讯录管理概述」又说自建应用只能读通讯录、不能编辑（[90193](https://developer.work.weixin.qq.com/document/path/90193)，内容已转述）。两处说法对不上，本书不用自建应用建标签 |
| 管理员在后台手工建的标签，通讯录同步能不能改名、加人 | 标签接口的文档没写。全局错误码 81011 的说明里写了：通讯录同步助手除了管理自己建的标签，还能操作**超级管理组**建的标签；其他应用和管理组只能操作自己建的（[全局错误码](https://developer.work.weixin.qq.com/document/path/90313)，内容已转述，第 33 章 33.3 再展开）。⚠️ 未实机验证。示例企业的两个标签，模拟接口按「通讯录同步建的」处理 |
| 通讯录同步的新 IP 调 `tag/get`，能不能拿到成员姓名 | ⚠️ 未核实。96079 说通讯录同步「不再返回除 ID 之外的信息」，`tag/get` 返回里有成员姓名，第 36 章再细说 |
| 一个应用建的标签，另一个应用能不能用来发消息、设可见范围 | ⚠️ 未核实，不在本教程范围 |

模拟接口不区分 Secret，所有 Secret 都能管所有标签，所以「换 Secret 报 60011」在沙箱里演示不了。⚠️ 这一节的权限规则都未实机验证，以官方文档为准。

## 32.4 接口的原始格式

### 请求

```
POST https://qyapi.weixin.qq.com/cgi-bin/tag/create?access_token=ACCESS_TOKEN
```

请求体（JSON）：

```json
{
  "tagname": "消防安全员",
  "tagid": 100
}
```

| 参数 | 必填 | 说明 |
|---|---|---|
| access_token | 是 | 放在网址里。用哪个 Secret 换，见 32.3 |
| tagname | **是** | 标签名称，**32 个字以内**（汉字或英文字母都算一个字），不能和别的标签重名 |
| tagid | 否 | 标签 ID，非负整数。指定了就用你给的；不指定时取**现在最大的 ID 加 1** |

**限制**：标签总数不超过 3000 个。

和 `department/create` 对比：

| | `department/create` | `tag/create` |
|---|---|---|
| 名称字段 | `name`，文档写 1~64 个 UTF-8 字符（和全局错误码 60001 的说明不一致，见第 29 章 29.3） | `tagname`，32 个字以内 |
| 重名范围 | 同一上级下 | 全企业 |
| 自己指定 ID | `id`，必须大于 1 | `tagid`，非负整数 |
| 不指定 ID 时 | 自动生成，规则文档没写 | 现在最大的 ID 加 1（文档写明） |
| 有没有上级 | 必须有 `parentid` | 没有 |

### 返回

```json
{
  "errcode": 0,
  "errmsg": "created",
  "tagid": 100
}
```

| 字段 | 类型 | 说明 |
|---|---|---|
| errcode | 数字 | 0 表示成功 |
| errmsg | 字符串 | 成功时是 `created` |
| tagid | 数字 | 新标签的 ID |

格式依据官方文档 [创建标签](https://developer.work.weixin.qq.com/document/path/90210)，内容已转述。官方的返回示例在 `"created"` 后面漏了一个逗号，照抄会是不合法的 JSON，以上面的写法为准。

新建的标签是空的。往里加人是第 37 章的 `tag/addtagusers`。

## 32.5 第 1 步：新建标签「消防安全员」

### 建项目

新建控制台项目 `Ch32Demo`，步骤和第 13 章 13.5 一样。⚠️ VS 界面操作未实机验证。

```
PS D:\wecom-study> dotnet new console -n Ch32Demo
```

### 代码

```csharp
// Ch32Demo\Program.cs（第 1 步：新建标签「消防安全员」）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 标签归创建它的应用所有，本书统一用通讯录同步的 Secret 建（32.3）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 只传标签名。新标签是空的，里面的人用第 37 章的 tag/addtagusers 加
var resp = await http.PostAsJsonAsync($"tag/create?access_token={token}", new { tagname = "消防安全员" });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

// ③ 返回的 tagid 要保存下来，改名、删除、加人都用它
Console.WriteLine($"新标签的 ID：{result["tagid"]}");
```

### 运行

```
PS D:\wecom-study\Ch32Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
{"errcode":0,"errmsg":"created","tagid":3}
新标签的 ID：3
```

示例企业已有标签 1、2，没指定 tagid，新标签就是 3（最大的 ID 加 1）。⚠️ 真实企业的成功输出未实机验证。

和第 29 章一样，这个程序在真实企业里只能成功运行一次，第二次会因为重名报 40071。

### 拆解

| 代码 | 作用 |
|---|---|
| `new { tagname = "消防安全员" }` | 字段名是 `tagname`，不是 `name`。和部门接口不一样 |
| `result["tagid"]` | 新标签的 ID，在返回的最外层 |

## 32.6 第 2 步：自己指定 tagid

如果你的人事系统里给这类角色编了号，可以让企业微信的 tagid 和它一致。`Program.cs` 整个替换成：

```csharp
// Ch32Demo\Program.cs（第 2 步：自己指定 tagid，再用 tag/list 看一眼全部标签）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 用通讯录同步的 Secret 建标签（32.3）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② tagid 是非负整数，指定了就用你给的，不能和已有标签重复
var resp = await http.PostAsJsonAsync($"tag/create?access_token={token}", new { tagname = "消防安全员", tagid = 100 });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

// ③ tag/list 列出全部标签（第 35 章细讲），这里只用来确认新标签在里面
var list = await http.GetFromJsonAsync<JsonNode>($"tag/list?access_token={token}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
foreach (var t in list["taglist"]!.AsArray())
    Console.WriteLine($"标签 {t!["tagid"]}\t{t["tagname"]}");
```

### 运行结果（模拟接口实测）

```
{"errcode":0,"errmsg":"created","tagid":100}
标签 1	管理层
标签 2	华东区项目组
标签 100	消防安全员
```

`tag/list` 第 35 章细讲，这里只用它确认新标签已经在列表里。

文档说不指定 tagid 时「以目前最大的 id 自增」。所以指定过一个大的 tagid（比如 100）以后，后面自动生成的就从 101 开始，中间的 3~99 不会再自动用到。⚠️ 真实企业未实机验证。

## 32.7 改坏一处试试

### 改坏 1：和已有标签重名

把第 1 步的 `tagname = "消防安全员"` 改成 `tagname = "管理层"`。模拟接口实测：

```
{"errcode":40071,"errmsg":"tagname existed, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40071"}
```

全局错误码 40071「不合法的标签名字：标签名字已经存在」。标签名在**全企业**范围内不能重复，不像部门只看同一个上级。⚠️ 真实服务器未实测，errmsg 原文也未实测。

### 改坏 2：名称太长或为空

把名称换成 33 个字（「消防安全员」重复 6 遍再加一个「消防安」）。模拟接口实测：

```
{"errcode":40072,"errmsg":"invalid tagname length, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40072"}
```

名称写成空字符串 `""`，模拟接口同样返回 40072。全局错误码 40072「不合法的标签名字长度：不允许为空，最大长度限制为32个字」。⚠️ 真实服务器未实测。

「32 个字」是按字数算还是按字节算：文档写的是「32 个字（汉字或英文字母）」，模拟接口按 C# 字符串的字数算。⚠️ 真实服务器对表情符号等特殊字符怎么计数，未实测。

### 改坏 3：指定的 tagid 已被占用

把第 2 步的 `tagid = 100` 改成 `tagid = 1`（「管理层」的 ID）。模拟接口实测：

```
{"errcode":40068,"errmsg":"invalid tagid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40068"}
```

40068 是**模拟接口借用的错误码**：官方全局错误码里 40068 的意思是「不合法的标签/标签组ID：标签ID未指定，或者指定的标签ID不存在」，说的不是 ID 被占用。⚠️ tagid 被占用时真实服务器返回哪个错误码，官方文档没写，**未核实**。程序里不要依赖这个数字，指定 tagid 前先用 `tag/list` 看一下有没有被占用。

## 32.8 出错了怎么办

| errcode | 含义（全局错误码） | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40014 | 不合法的 access_token | token 复制错 | 重新调 `gettoken` | ✅ 真实服务器 |
| 41001 | 缺少 access_token | 网址里 `access_token=` 拼错 | 检查网址 | ✅ 真实服务器 |
| 40071 | 标签名字已经存在 | 全企业已有同名标签 | 换名称，或者用已有的标签 | 模拟接口；⚠️ 真实服务器未实测 |
| 40072 | 不合法的标签名字长度 | 名称为空或超过 32 个字 | 本地先检查（练习 2） | 模拟接口；⚠️ 真实服务器未实测 |
| 不确定 | 指定的 tagid 已被占用 | tagid 重复 | 不指定 tagid，或先查 `tag/list` | 模拟接口借用 40068（官方含义是标签 ID 未指定或不存在）；⚠️ 真实错误码未核实 |
| 不确定 | 标签总数超过 3000 | 标签太多 | 删掉不用的标签（第 34 章） | ⚠️ 未实测，错误码文档没写 |
| 48002 | API 接口无权限调用 | 这个 Secret 没有调用权限（例如通讯录同步只开了「只读」） | 通讯录同步的权限设成编辑（第 3 章） | ⚠️ 未实测 |
| 60020 | 不安全的访问 IP | IP 不在企业可信IP里 | 第 4 章 | ⚠️ 未实测 |

真实服务器的两行是用假 access_token 调 `tag/create` 实测的：

```
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797438878137623959108251], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
{"errcode":41001,"errmsg":"access_token missing, hint: [1797438879442853104312683], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=41001"}
```

---

## 🧱 类比

| 企业微信 | SQL Server |
|---|---|
| 部门 | `Dept` 表 + 员工的 `DeptId`：一棵有层级的树 |
| 标签 | `Tag(TagId, TagName)` 表 + `EmpTag(UserId, TagId)` 多对多关联表：没有层级，一个人可以有多行 |
| `tag/create` 不指定 tagid | `INSERT INTO Tag (TagId, TagName) SELECT MAX(TagId) + 1, N'消防安全员' FROM Tag` |
| 标签名全企业唯一（40071） | `TagName` 上的唯一索引 |
| 标签归创建它的应用 | 每行多一列 `OwnerApp`，`UPDATE`/`DELETE` 时 `WHERE OwnerApp = 当前应用`，不是自己的行改不了 |

日常生活里：部门像公司的座位表，每个人坐在固定的位置；标签像会议室门口的签到名单，「消防培训」一张、「年会筹备」一张，同一个人可以出现在好几张名单上，名单由谁印的就由谁改。

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 自己建的标签，换了个 Secret 就改不了，报 60011 | 标签归创建它的应用（32.3） | 一直用建标签的那个 Secret 管理它。本书统一用通讯录同步 |
| 后台手工建的标签，程序加人报错 | 通讯录同步只能操作自己建的和超级管理组建的标签（81011 的说明），分级管理员在后台建的不归它（⚠️ 未实测） | 要用程序管理的标签，用程序来建 |
| 第二次运行报 40071 | 标签已经建过了 | 重名时跳过（练习 1） |
| 想建「华东区/消防安全员」这样分层的标签 | 标签没有层级 | 用名称前缀区分，或者换用部门 |
| 请求体写成 `name` | 部门接口用 `name`，标签接口用 `tagname` | 照文档写字段名 |
| 以为删了标签，人也被删了 | 不会。标签只是一张名单，删标签不影响成员和部门（第 34 章） | — |

## 🎯 动手练习

### 练习 1：一次建几个标签，重名的跳过

依次新建「消防安全员」「管理层」「新员工导师」三个标签。「管理层」是示例企业已有的。

**验收标准**：

- 每个标签输出一行结果；遇到 40071 输出「已有同名标签，跳过」，不中断；
- 最后输出 `共 3 个，新建 2 个：`，后面列出新建标签的名称和 tagid。

### 练习 2：发请求前先在本地检查名称

要建的标签名有三个：`"  "`（两个空格）、33 个「长」字、`"  仓库管理员 "`（前后有空格）。先去掉首尾空格，再在本地检查：为空的、超过 32 个字的不发请求，打印原因；合格的才调 `tag/create`。

**验收标准**：

- 前两个不发请求，各输出一行原因；
- 第三个以「仓库管理员」（没有空格）建成功；
- 输出里只有一行带 `errcode`，说明程序只调了一次 `tag/create`。

卡住了看文末参考答案。

## 📌 一句话总结

标签是没有层级的人员名单；`tag/create` 建的标签归调用的应用，用哪个 Secret 建就用哪个管。

## 下一章

标签建好以后，名字可能要改。第 33 章讲 [修改标签名称](ch33-update-tag.md)：`tag/update`。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：和第 29 章练习 2 一样，每个都直接调接口，按 errcode 分情况输出；成功的放进字典，最后汇总。

```csharp
// Ch32Demo\Program.cs（练习 1 参考答案：一次建几个标签，重名的跳过）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 用通讯录同步的 Secret 建标签（32.3）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// 「管理层」是示例企业里已有的标签
string[] names = { "消防安全员", "管理层", "新员工导师" };
var created = new Dictionary<string, int>();

foreach (var name in names)
{
    var resp = await http.PostAsJsonAsync($"tag/create?access_token={token}", new { tagname = name });
    var json = await resp.Content.ReadFromJsonAsync<JsonNode>();
    int code = (int)json!["errcode"]!;
    if (code == 0) { created[name] = (int)json["tagid"]!; Console.WriteLine($"{name}：成功，tagid {json["tagid"]}"); }
    else if (code == 40071) Console.WriteLine($"{name}：已有同名标签，跳过");
    else Console.WriteLine($"{name}：失败，errcode={code}");
}

Console.WriteLine($"共 {names.Length} 个，新建 {created.Count} 个：{string.Join("、", created.Select(x => $"{x.Key}={x.Value}"))}");
```

模拟接口实测输出：

```
消防安全员：成功，tagid 3
管理层：已有同名标签，跳过
新员工导师：成功，tagid 4
共 3 个，新建 2 个：消防安全员=3、新员工导师=4
```

跳过的「管理层」是已有的标签，它不一定是你这个 Secret 建的（32.3）。以后要往里加人，可能会报 60011。

### 练习 2 参考答案

思路：`Trim()` 去掉首尾空格，`Length` 判断长度，不合格的 `continue` 跳过。本地能挡住的错误不要发给服务器，少一次请求，也少一个要处理的错误码。

```csharp
// Ch32Demo\Program.cs（练习 2 参考答案：发请求前先在本地检查标签名）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 用通讯录同步的 Secret 建标签（32.3）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

string[] names = { "  ", new string('长', 33), "  仓库管理员 " };

foreach (var raw in names)
{
    // ① 去掉首尾空格。从 Excel 或文本框来的名称常带空格
    string name = raw.Trim();

    // ② 文档：标签名不能为空，32 个字以内。不合格的不发请求
    if (name.Length == 0) { Console.WriteLine("（空白）：名称为空，不提交"); continue; }
    if (name.Length > 32) { Console.WriteLine($"{name[..5]}……：{name.Length} 个字，超过 32 个，不提交"); continue; }

    var resp = await http.PostAsJsonAsync($"tag/create?access_token={token}", new { tagname = name });
    var json = await resp.Content.ReadFromJsonAsync<JsonNode>();
    Console.WriteLine($"「{name}」：{json!.ToJsonString()}");
}
```

模拟接口实测输出：

```
（空白）：名称为空，不提交
长长长长长……：33 个字，超过 32 个，不提交
「仓库管理员」：{"errcode":0,"errmsg":"created","tagid":3}
```

`string.Length` 数的是 UTF-16 的字符数。汉字、英文字母各算 1，和文档的「32 个字」一致；表情符号这类字符在 C# 里算 2，真实服务器怎么算 ⚠️ 未实测。名称里只用汉字、字母、数字就不会遇到这个问题。
