# 第 3 章 后台准备一：开启通讯录同步并取得 Secret

## 这一章解决什么问题

第 2 章说过，增删改通讯录要用**通讯录同步 Secret**。这一章到企业微信管理后台把它拿到手：在哪个菜单、怎样开启、怎样查看 Secret、权限选只读还是编辑。最后用一个小程序调 `gettoken`，确认你复制的企业 ID 和 Secret 是对的。

## 开始之前

- 前面你已经会了：
  - 第 1 章：一次调用是一问一答，回答先看 `errcode`；
  - 第 2 章：corpid + Secret 只用来换 access_token；通讯录同步 Secret 管全公司、能写，自建应用 Secret 只能读可见范围。
- 需要的环境：
  - Windows + VS 2026 + .NET 10 SDK；
  - 一个企业微信企业，和这个企业的**管理员**账号（官方文档说只有管理员能看到「通讯录同步」，分级管理员没有操作权限。分级管理员是只被授权管理部分部门或部分功能的管理员）；
  - 管理员的手机或电脑上装了企业微信客户端，查看 Secret 时要在客户端里确认。
- 用哪个 Secret：本章的程序只用通讯录同步的 Secret 调 `gettoken`。自建应用的 Secret 在第 4A 章再取。
- 本章预计用时：30 分钟（后台操作 10 分钟，验证程序 20 分钟）。

本章的新概念有两个：**API 接口同步**、**只读和编辑权限**。

---

## 3.1 通讯录同步是什么

**白话定义**：通讯录同步（官方也叫「通讯录同步助手」）是管理后台「管理工具」里的一个工具。打开它的「API 接口同步」开关，企业微信就会给你一个通讯录同步 Secret，你的程序用它换来的 access_token 可以通过接口读写整个企业的通讯录。

**用在什么场景**：

| 场景 | 为什么要用通讯录同步 Secret |
|---|---|
| 用程序新增、修改、禁用、删除成员 | 只有它能写通讯录，自建应用 Secret 只能读 |
| 把人事系统的组织架构同步到企业微信 | 要建部门、调部门，同样是写操作 |
| 拿全公司的 userid 和部门 ID 做比对 | 它的范围是全公司，不用配可见范围（第 13、25 章） |

**什么时候不该用它**：

| 情况 | 应该用什么 |
|---|---|
| 要读成员的姓名、职务、部门名称 | 通讯录同步 Secret 在新 IP（过去 90 天没用过的 IP）上读不到这些（见 3.4），要用自建应用的 Secret |
| 给员工发应用消息、做网页登录 | 这些属于自建应用的功能，用应用自己的 Secret |
| 只是偶尔手工改几个人 | 直接在后台改，不用开 API |

## 3.2 后台操作：开启 API 接口同步

![「通讯录同步」页面示意图](images/ch03-01-通讯录同步页面示意图.png)

示意图，按官方文档的说明绘制，实际界面以企业微信后台为准。

步骤：

1. 用管理员账号登录企业微信管理后台 `https://work.weixin.qq.com/`（用企业微信扫码登录）。
2. 左侧菜单进入「管理工具」。新版后台把「管理工具」放在「安全与管理」分组下，路径是「安全与管理」→「管理工具」；官方开发文档写的是「管理工具」→「通讯录同步」，两种写法指同一个地方。
3. 点「通讯录同步」。
4. 开启「API 接口同步」。
5. 设置通讯录 API 的权限：读取，或者编辑通讯录（见 3.4）。
6. 配置「企业可信IP」。官方文档写明：2022 年 6 月 20 日起新开启的通讯录同步**必须**配置企业可信 IP，只有配置的 IP 能调用通讯录接口。这一步放在第 4 章。

| 要找的东西 | 位置 |
|---|---|
| 企业 ID（corpid） | 「我的企业」→「企业信息」页面最下方的「企业ID」 |
| 通讯录同步 Secret | 「管理工具」→「通讯录同步」页面的 Secret 一栏 |

步骤依据官方文档 [通讯录管理概述](https://developer.work.weixin.qq.com/document/path/90193) 和 [基本概念介绍](https://developer.work.weixin.qq.com/document/path/90665)（内容已转述）；「安全与管理」分组的写法依据腾讯云文档 [使用 OpenClaw 搭建企业微信 AI 助手](https://cloud.tencent.com/document/product/1689/128999) 里的菜单描述。⚠️ 以上后台操作未实机验证（沙箱里没有企业微信企业），按钮名称以后台为准。

## 3.3 查看 Secret：要管理员在企业微信里确认

Secret 不直接显示在网页上。点「查看」以后的流程：

```mermaid
graph TB
    A["管理员在后台网页<br/>点 Secret 旁边的「查看」"] --> B["企业微信把 Secret<br/>发到管理员的企业微信客户端"]
    B --> C["管理员在手机或电脑的<br/>企业微信里打开这条消息"]
    C --> D["看到 Secret，复制出来"]
    D --> E["粘贴到程序的配置里<br/>用 3.6 的程序验证"]
```

| 要点 | 说明 |
|---|---|
| 为什么要发到客户端 | 防止有人趁管理员离开电脑时偷看 Secret。只开着网页后台不够，还要拿到管理员的企业微信 |
| 谁能看 | 只有管理员。如果你是开发人员不是管理员，要请管理员查看后**用安全的方式**交给你，不要发在群里 |
| 复制时注意 | 完整复制，前后不要带空格。少一位、多一个空格，`gettoken` 都会报错（3.7 节） |

「发送到管理员企业微信」的流程依据开发者社区的说明整理。⚠️ 未实机验证，消息的具体样式以企业微信为准。

## 3.4 只读和「API 编辑通讯录」的区别

![同一个通讯录同步 Secret：权限设成只读和编辑的区别](images/ch03-02-只读和编辑权限.png)

| | 读取通讯录（只读） | API 编辑通讯录 |
|---|---|---|
| 读 ID 列表（`user/list_id`、`department/simplelist`） | 能 | 能 |
| 新增、修改、删除成员、部门、标签 | 不能 | 能 |
| 异步批量导入（`batch/*`） | 不能 | 能 |
| 出事时的影响 | Secret 泄露，别人最多读到 ID | Secret 泄露，别人能删人 |

建议：

- 学习时先用一个测试企业，权限选「API 编辑通讯录」，才能把全书的例子都跑一遍；
- 正式企业里，只需要读的程序（比如每天核对名单）就设成只读，能少一分风险；
- 同一个企业只有一个通讯录同步 Secret，所以权限是全企业共用的。改成只读后，所有用这个 Secret 的程序都不能写了。

**和权限无关、两种设置都读不到的东西**：官方文档写明，从 2022 年 8 月 15 日起，用通讯录同步 Secret 调接口时，新的 IP（过去 90 天没用过通讯录同步的 IP）不再能调用读取详情的接口，包括读取成员（`user/get`）、获取部门成员和部门成员详情、获取部门列表、获取单个部门详情、导出成员、导出成员详情、导出部门。官方建议「通讯录同步」只用来把外部通讯录写入企业微信，要读姓名等信息用自建应用（来源：[通讯录同步接口调整](https://developer.work.weixin.qq.com/document/path/96079)，内容已转述）。

**「新 IP」和「历史 IP」怎么区分**：官方文档同时给了两种说法，意思一致。受影响的「新 IP」是过去 90 天通讯录同步没用过的 IP；不受影响的「历史 IP」，官方的具体定义是 2022 年 8 月 15 日以前已经配在通讯录同步「企业可信IP」里的 IP（当时没配可信 IP 的企业，系统把过去 90 天调用过的 IP 自动配了进去）。你现在新加的 IP 都算新 IP。官方还说针对历史 IP 的调整会另行通知，所以本书一律按新 IP 写（同一来源，内容已转述）。

### 哪些章节用哪种 Secret、要不要编辑权限

按第 13–48 章代码里实际用的 Secret 整理。「通讯录同步」一列只对用通讯录同步 Secret 的接口有意义；用自建应用 Secret 的接口看的是应用的可见范围。自建应用怎样新建、Secret 怎样取得、可见范围怎样设，见 [第 4A 章](第04A章-后台准备三：创建自建应用并取得Secret.md)。

| 章节 | 用到的接口 | 用哪个 Secret | 通讯录同步要什么权限 |
|---|---|---|---|
| 第 1–12 章 | `gettoken`，演示用的 `user/get`、`user/getuserid`、`user/update` 等 | 为了少讲一个概念只用一个 Secret，连模拟接口演示；真实企业里 `user/get` 要换成自建应用的（第 4A 章、第 6 章说明） | 第 8 章演示 `user/update` 要编辑，其余只读够 |
| 第 13、15、16、25 章 | 读成员 ID 列表、部门 ID 列表，按手机号或邮箱查账号 | 通讯录同步 | 只读够 |
| 第 14、26 章 | `user/get`、`department/get` 读详情 | **自建应用** | 不涉及 |
| 第 17–21 章 | 新增、修改、禁用、删除、批量删除成员 | 通讯录同步；第 18–21 章改完用 `user/get` 读回来核对时，另取一个自建应用的 token | **要编辑权限** |
| 第 22 章 | `batch/invite` 邀请成员 | 通讯录同步；练习里读 `status` 的 `user/get` 用自建应用 | 本教程按编辑权限写（⚠️ 只读能不能调未核实） |
| 第 23、24 章 | 加入企业二维码、活跃成员数 | 通讯录同步（这两个接口的文档写明要用通讯录同步） | ⚠️ 只读够不够未核实 |
| 第 27、28 章 | 组合：ID 列表 + 成员和部门详情 | 两个都用：通讯录同步读 ID，自建应用读姓名、部门名称 | 只读够 |
| 第 29–31 章 | 新增、修改、删除部门 | 通讯录同步；第 30 章核对部门名称时用自建应用 | **要编辑权限** |
| 第 32–35、37、38 章 | 建标签、改名、删除、列表、加成员、去成员 | 通讯录同步（标签归创建它的 Secret 管，全书统一用通讯录同步，第 32 章） | 第 35 章只读够，其余**要编辑权限** |
| 第 36 章 | `tag/get` 读标签成员 | 要显示姓名用**自建应用**（可见范围设成根部门）；只要账号时通讯录同步也可以 | 只读够 |
| 第 39 章 | 只读 Excel，不调接口 | 不用 | 不涉及 |
| 第 40、41 章 | 用 Excel 新增、修改、禁用成员 | 两个都用：通讯录同步写，自建应用读部门名称和成员详情 | **要编辑权限** |
| 第 42–45 章 | 上传文件、异步导入、全量覆盖 | 通讯录同步；部分练习读详情时另用自建应用 | **要编辑权限** |
| 第 46–48 章 | 异步导出成员、部门、标签成员 | **自建应用**（导出成员、导出部门在新 IP 上对通讯录同步停用了，见上一段；第 48 章为了显示姓名也用自建应用，和第 36 章一致） | 不涉及 |

⚠️ 每个接口的权限以对应章节核对的官方文档为准。

## 3.5 接口的原始格式

验证 Secret 用的还是 `gettoken`，格式见第 1 章 1.5 节。这里只看和本章有关的两种返回：

成功（模拟接口实测）：

```json
{"errcode": 0, "errmsg": "ok", "access_token": "MOCK_ACCESS_TOKEN_0001_0123456789abcdef", "expires_in": 7200}
```

Secret 不对（模拟接口按官方错误码返回）：

```json
{"errcode": 40001, "errmsg": "invalid credential, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40001"}
```

| errcode | 官方说明（转述） | 什么时候出现 |
|---|---|---|
| 0 | 成功 | 企业 ID 和 Secret 都对 |
| 40013 | 不合法的 CorpID | 企业 ID 不对 |
| 40001 | 不合法的 secret 参数 | 企业 ID 对，Secret 不对 |
| 41004 | 缺少 secret 参数 | Secret 是空的 |

错误码含义依据 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)（内容已转述）。

`gettoken` 只核对「企业 ID 和 Secret 配不配对」。它成功了，**不代表**权限设对了、可信 IP 配好了。权限不对会在调写接口时报错，可信 IP 的问题见第 4 章。

## 3.6 第 1 步：用程序验证 Secret

### 建项目

```
PS D:\wecom-study> dotnet new console -n Ch03Demo
PS D:\wecom-study> cd Ch03Demo
```

或者在 VS 2026 里按第 1 章 1.7 节的步骤建，项目名称 `Ch03Demo`。改好代码后在 `D:\wecom-study\Ch03Demo` 里运行 `dotnet run`，或者在 VS 里按 `Ctrl+F5`。

### 代码

`Program.cs` 整个替换成下面的代码，把 `corpId`、`syncSecret` 这两行换成你在后台复制的企业 ID 和 Secret（「通讯录同步」页面里的那个，不是某个应用的）。两个值都写在双引号里面，引号不要删：

```csharp
// Ch03Demo\Program.cs（第 1 步：验证企业 ID 和通讯录同步 Secret 是不是对的）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成后台「我的企业」页面下方的企业ID
string syncSecret = "通讯录同步的Secret"; // 换成「通讯录同步」页面查看到的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// 能换到 access_token，就说明企业 ID 和 Secret 都对
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");

if ((int)syncJson!["errcode"]! == 0)
{
    string syncToken = (string)syncJson["access_token"]!;
    // 只输出长度，不输出 token 本身：验证用不着看到它
    Console.WriteLine($"Secret 正确：换到了 access_token（{syncToken.Length} 个字符），有效期 {syncJson["expires_in"]} 秒");
}
else
{
    Console.WriteLine("换 access_token 失败，企业微信的回答是：");
    Console.WriteLine(syncJson.ToJsonString());
}
```

### 运行结果

连**模拟接口**（模拟接口实测），模拟接口把示例企业的 ID 和 Secret 当成正确的：

```
Secret 正确：换到了 access_token（39 个字符），有效期 7200 秒
```

⚠️ 换成你自己企业的企业 ID 和 Secret 连真实服务器时，应该看到同样格式的一行，token 的长度以实际为准。真实企业的成功输出未实机验证。

不换代码里的假企业 ID，直接连**真实服务器**（✅ 实测）：

```
换 access_token 失败，企业微信的回答是：
{"errcode":40013,"errmsg":"invalid corpid, hint: [1797436886448150171149282], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

看到 40013，说明你还没把 `corpId` 那一行换成自己的企业 ID。

### 拆解

| 代码 | 作用 |
|---|---|
| `if ((int)syncJson!["errcode"]! == 0)` | errcode 是 0 就是换到了 token，企业 ID 和 Secret 都对 |
| `syncToken.Length` | 只输出长度。验证 Secret 用不着看到 token 本身，少输出一次就少一次泄露的机会 |
| `syncJson.ToJsonString()` | 失败时把原始回答整个打印出来，errcode 和 errmsg 都在里面，方便对照 3.8 的表 |

## 3.7 改坏一处试试

### 改坏 1：Secret 复制少了一位

真实的 Secret 少复制一位，在真实服务器上会得到 40001。模拟接口里约定 Secret 写成 `wrong` 时按「Secret 不对」处理，所以这样改：

```csharp
string syncSecret = "wrong";               // 模拟少复制了一位的 Secret
```

运行结果（模拟接口实测）：

```
换 access_token 失败，企业微信的回答是：
{"errcode":40001,"errmsg":"invalid credential, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40001"}
```

40001 `invalid credential`：企业 ID 对，Secret 不对。⚠️ 真实服务器的 40001 需要真实的企业 ID 才能触发，未实测。如果你已经换成了自己的企业 ID，可以直接删掉真 Secret 的最后一位连真实服务器试。

### 改坏 2：Secret 忘了粘贴

把 Secret 改成空字符串：

```csharp
string syncSecret = "";
```

运行结果（✅ 真实服务器，模拟接口结果相同）：

```
换 access_token 失败，企业微信的回答是：
{"errcode":41004,"errmsg":"corpsecret missing, hint: [1797436893445594265738730], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=41004"}
```

`corpsecret=` 后面什么也没有，企业微信当成没传，报 41004。

### 改坏 3：企业 ID 复制少了一位

把企业 ID 最后一个字符删掉：

```csharp
string corpId = "ww1234567890abcde";
```

运行结果（✅ 真实服务器）：

```
换 access_token 失败，企业微信的回答是：
{"errcode":40013,"errmsg":"invalid corpid, hint: [1797436896201853271045219], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

企业 ID 错了，企业微信先报 40013，不会再去核对 Secret。所以排查顺序是：**先看到 40013 就查企业 ID，企业 ID 对了才会看到 40001**。

## 3.8 出错了怎么办

| errcode | errmsg（开头部分） | 原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40013 | invalid corpid | 企业 ID 不对 | 到「我的企业」页面最下方重新复制 | ✅ 真实服务器 |
| 40001 | invalid credential | Secret 不对：少复制、多了空格、复制成了别的应用的 Secret | 回到「通讯录同步」页面重新查看、完整复制 | 模拟接口；⚠️ 真实服务器未实测 |
| 41004 | corpsecret missing | Secret 是空的 | 检查是不是忘了粘贴 | ✅ 真实服务器 |
| 40091 | （官方说明：secret 不合法，可能用了别的企业的 secret） | 企业 ID 和 Secret 不是同一个企业的 | 确认两者都来自同一个企业的后台 | ⚠️ 未实测 |
| 60020 | not allow to access from your ip | 电脑的公网 IP 不在企业可信IP里 | 第 4 章 | ⚠️ 未实测 |
| 48002 | api forbidden（⚠️ 原文未实测） | 用自建应用 Secret 调了写接口；或者通讯录同步的权限是只读 | 写操作用通讯录同步 Secret，后台权限改成「API 编辑通讯录」 | ⚠️ 未实测。全局错误码对 48002 的说明写明：写通讯录的接口只能用通讯录同步助手的 access_token 调用，且通讯录同步要开启（内容已转述）；只读权限下调写接口返回的是不是 48002，未核实 |

---

## 🧱 类比

开启通讯录同步，很像在 SQL Server 里**给一个程序建登录账号**：

| SQL Server | 企业微信通讯录同步 |
|---|---|
| `CREATE LOGIN` 建一个给程序用的登录 | 开启「API 接口同步」 |
| 登录密码 | 通讯录同步 Secret |
| 只给 `db_datareader` 角色 | 权限设成「读取通讯录」 |
| 再给 `db_datawriter` 角色 | 权限设成「API 编辑通讯录」 |
| 连接字符串里的服务器名 + 登录名 | 企业 ID + Secret |
| 用连接字符串试连一下，能连上说明密码对 | 调 `gettoken`，能换到 token 说明 Secret 对 |
| 能连上不代表有写权限 | `gettoken` 成功不代表权限设对了 |

差别是 SQL Server 可以给一个登录只授权某几张表，企业微信的通讯录同步 Secret 只有一个，范围是全公司。

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 后台找不到「通讯录同步」 | 登录的不是管理员，或者是分级管理员 | 请管理员登录操作 |
| 点了「查看」，网页上没有显示 Secret | Secret 发到了管理员的企业微信客户端 | 打开管理员的企业微信查看消息 |
| `gettoken` 成功，调写接口却报无权限 | 权限设的是只读 | 后台改成「API 编辑通讯录」 |
| `gettoken` 成功，调 `user/get` 读不到 | 新 IP（过去 90 天没用过的 IP）不能用通讯录同步 Secret 读详情 | 读详情改用自建应用 Secret |
| 40001，Secret 明明是复制的 | 复制时带了空格或换行，或者复制成了某个应用的 Secret | 重新从「通讯录同步」页面复制，粘贴后检查首尾 |

## 🎯 动手练习

### 练习 1：Secret 从环境变量读

把 3.6 的程序改成：企业 ID 照旧写在代码里，Secret 从环境变量 `WECOM_CONTACT_SECRET` 读取。没有设置这个环境变量时，提示用户先设置，不要发请求。

在 PowerShell 里设置环境变量再运行（只对当前这个 PowerShell 窗口有效）：

```
PS D:\wecom-study\Ch03Demo> $env:WECOM_CONTACT_SECRET = "你的Secret"
PS D:\wecom-study\Ch03Demo> dotnet run
```

**验收标准**：

- `Program.cs` 里找不到 Secret；
- 没设环境变量时输出提示，并且不发请求；
- 设了正确的 Secret 时输出「Secret 正确」。

卡住了看文末参考答案。

## 📌 一句话总结

管理员在「管理工具 → 通讯录同步」开启 API，查看 Secret，用 `gettoken` 验证。

## 下一章

拿到了 Secret，还要告诉企业微信「只有这几台电脑可以用它」。第 4 章配置企业可信 IP，并教你查到自己电脑的公网 IP。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：`Environment.GetEnvironmentVariable` 读环境变量，没有设置时返回 `null`，所以变量类型写成 `string?`（带 `?` 表示可以是 null，[第 6 章 6.6 节](第06章-C＃发GET请求并读取JSON.md)）。用 `string.IsNullOrEmpty` 同时挡住「没设置」和「设成了空」两种情况。

```csharp
// Ch03Demo\Program.cs（练习 1 参考答案：Secret 从环境变量读，不写在代码里）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 企业 ID 不是秘密，可以写在代码里

// Secret 放在环境变量 WECOM_CONTACT_SECRET 里，代码提交到哪里都不会带上它
string? syncSecret = Environment.GetEnvironmentVariable("WECOM_CONTACT_SECRET");
if (string.IsNullOrEmpty(syncSecret))
{
    Console.WriteLine("没有找到环境变量 WECOM_CONTACT_SECRET，请先设置再运行");
    return;
}

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");

if ((int)syncJson!["errcode"]! == 0)
    Console.WriteLine($"Secret 正确：换到了 access_token，有效期 {syncJson["expires_in"]} 秒");
else
    Console.WriteLine(syncJson.ToJsonString());
```

没设环境变量时（模拟接口实测）：

```
没有找到环境变量 WECOM_CONTACT_SECRET，请先设置再运行
```

设了环境变量以后（模拟接口实测，模拟接口里任何非空、不是 `wrong` 的 Secret 都算对）：

```
Secret 正确：换到了 access_token，有效期 7200 秒
```

⚠️ PowerShell 设置环境变量的写法未在 Windows 上实机验证；沙箱里是用 Linux 的环境变量实测的。在 VS 里按 `Ctrl+F5` 运行时，`$env:` 设的变量不会传给 VS，要在项目属性的「调试」→「打开调试启动配置文件 UI」里添加环境变量（⚠️ 菜单名称未实机验证）。
