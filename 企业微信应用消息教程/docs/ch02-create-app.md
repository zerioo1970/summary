# 第 2 章 后台准备一：建自建应用

> 返回 [目录](../README.md)

## 这一章解决什么问题

第 1 章用假的 access_token 调了一次 `message/send`，服务器回 40014「凭证不对」。要拿到真的 access_token，先得有两样东西：**企业 ID** 和一个**自建应用的 Secret**。发消息时还要告诉服务器「用哪个应用发」，这就是应用的 **AgentId**。

这一章到企业微信管理后台把这三样准备好：建一个叫「通知助手」的自建应用，记下 AgentId 和 Secret，找到企业 ID。最后用 curl.exe 调一次 `gettoken`，确认复制的东西是对的。

这一章不写 C# 代码，第 5 章开始写。

## 开始之前

- 前面你已经会了：
  - 第 1 章：应用消息是应用发给个人的消息；程序和服务器一问一答；用 curl.exe 发请求，看 errcode。
- 需要准备：
  - 一个企业微信企业和这个企业的**管理员**账号。没有的话，到企业微信官网免费注册一个测试企业，注册的人就是管理员；
  - 管理员的手机或电脑上装了企业微信客户端，查看 Secret 时要用到；
  - 一张方形图片当应用的头像（logo），比如公司标志；
  - Windows 的 PowerShell 和 `curl.exe`（第 1 章用过）。
- 本章预计用时：40 分钟（后台操作 15 分钟，其余是理解原理和验证）。

本章的新概念有三个：**自建应用**、**AgentId**、**Secret**。

---

## 2.1 三个凭证：企业 ID、Secret、access_token

调接口要和三个凭证打交道，另外还有一个编号 AgentId。先看它们的关系：

![三个凭证：两个换一个，换来的那个去调接口](images/ch02-01-三个凭证的关系.png)

| | 企业 ID（corpid） | Secret | access_token | AgentId |
|---|---|---|---|---|
| 白话 | 「哪家企业」 | 「这个应用的密码」 | 「临时通行证」 | 「用哪个应用发」 |
| 长什么样 | `ww` 开头的一串字符，本书写 `ww1234567890abcdef` | 一长串字母和数字，本书写 `通知助手的Secret` | 一长串字符，官方说最长 512 字节 | 一串数字，本书是 `1000002` |
| 在哪里拿 | 后台「我的企业」→「企业信息」（2.4 节） | 应用详情页 →「查看」（2.3 节） | 后台看不到，只能调 `gettoken` 接口换（第 5 章） | 应用详情页（2.3 节） |
| 有效期 | 不变 | 长期有效，重置后旧的作废（2.5 节） | 一般 7200 秒（2 小时） | 不变 |
| 是不是秘密 | 不算 | **是** | 是，但最多 2 小时就失效 | 不是 |
| 出现在哪里 | 只在 `gettoken` 的地址里 | 只在 `gettoken` 的地址里 | 除 `gettoken` 以外每个接口的地址里 | 发消息的请求体里 `"agentid": 1000002` |

来源：官方文档 [基本概念介绍](https://developer.work.weixin.qq.com/document/path/90665)、[获取access_token](https://developer.work.weixin.qq.com/document/path/91039)（内容已转述）。

AgentId 严格说不是凭证，它只是应用的编号。但发消息时一定要写，而且必须和换 token 用的 Secret 属于**同一个应用**（2.6 节）。

### 为什么不直接拿 Secret 调接口

企业微信完全可以设计成每个接口都带企业 ID + Secret，为什么要多换一次 token？

| 理由 | 说明 |
|---|---|
| Secret 露面的次数少 | Secret 只在 `gettoken` 这一个请求里出现。业务一天可能发几百条消息，带的都是 token。如果每次都带 Secret，日志、代理服务器、抓包工具里到处都是它 |
| 泄露了会自己作废 | token 2 小时后失效。日志里的 token 被人看到，过两个小时就没用了；Secret 长期有效，被人拿到就一直能用 |

和 WebForm 的登录对照：用户名密码只在登录页提交一次，登录成功后服务器发一个 Session Cookie，之后每个页面带的都是 Cookie。Secret 是密码，access_token 是那个 Cookie，只是有效期固定 2 小时左右。

## 2.2 自建应用是什么

**白话定义**：自建应用（self-built app，企业自己在管理后台建的应用）是企业微信里的一个「身份」。它有名字、头像、编号 AgentId 和密码 Secret。你的程序拿它的 Secret 换 token，就是在以这个应用的身份办事。

对应用消息来说，**应用就是「发消息的人」**。员工手机上看到的是「通知助手」发来的消息，名字和头像都是这个应用的（第 1 章 1.3 节）。所以名字要起得让员工一看就懂，头像用公司标志之类正式的图片。

**用在什么场景**：

| 场景 | 说明 |
|---|---|
| 业务系统给员工发通知 | 本书的主题，`message/send` 只能由应用调用 |
| 按业务分开发送 | 可以建多个应用，比如「审批通知」「IT 告警」，员工在会话列表里一眼分得清是哪类通知 |

**什么时候不该新建一个应用**：

| 情况 | 应该怎么做 |
|---|---|
| 企业里已经有一个合适的自建应用，名字、可见范围都对 | 直接用它的 AgentId 和 Secret，不必再建 |
| 已有的应用归别的系统管，可见范围是它控制的 | 新建一个，不要为了发通知去改别人的可见范围（第 3 章会讲改可见范围影响什么） |
| 只想往一个已有的群发通知 | 用群机器人（第 1 章 1.4 节），不需要应用 |

### 为什么要用这个应用自己的 Secret

企业微信里不止一种 Secret。每个自建应用有自己的 Secret；管理后台「管理工具」→「通讯录同步」里还有一个通讯录同步的 Secret。

官方的规定（内容已转述）：

| 规定 | 来源 |
|---|---|
| 每个应用有独立的 Secret，换来的 access_token **只能本应用使用** | [获取access_token](https://developer.work.weixin.qq.com/document/path/91039) 的权限说明 |
| 通讯录同步助手的 access_token 只用来同步通讯录，**不能用来发消息** | [全局错误码](https://developer.work.weixin.qq.com/document/path/90313) 48002 的帮助 |

所以记住一条：**token 跟着 Secret 走**。用哪个应用的 Secret 换的 token，就只能以那个应用的身份发消息。本书所有程序用的都是「通知助手」的 Secret。⚠ 用通讯录同步的 Secret 换的 token 调 `message/send`，真实服务器返回什么需要真实企业，未实测；按官方帮助应该是 48002「API接口无权限调用」。

## 2.3 在后台建应用

![在管理后台建自建应用「通知助手」](images/ch02-02-创建应用示意图.png)

示意图，实际界面以企业微信为准。

### 第 1 步：登录管理后台

用浏览器打开 `https://work.weixin.qq.com/`，点「企业登录」，用管理员的企业微信扫码。

**看到什么算对**：进入了后台首页，左边有「通讯录」「应用管理」「我的企业」等菜单。

### 第 2 步：创建应用

1. 左边菜单点「应用管理」；
2. 在「应用」页找到「自建」一栏，点「创建应用」；
3. 上传应用 logo（方形图片，员工收到消息时显示为发送者的头像）；
4. 应用名称填 `通知助手`；
5. 可见范围选「销售部」（为什么这样选、怎样选，第 3 章细讲。现在选错了也没关系，以后随时能改）；
6. 点「创建应用」。

**看到什么算对**：页面跳到这个应用的详情页，最上面是「通知助手」和你上传的 logo。

菜单路径依据官方 [基本概念介绍](https://developer.work.weixin.qq.com/document/path/90665)：AgentId 在「应用管理」→「应用」里点进应用可以看到，Secret 在「应用管理」→「应用」→「自建」里点进应用可以看到（内容已转述）。⚠ 以上后台操作未实机验证（沙箱里没有企业微信企业），按钮名称、logo 尺寸要求以后台为准。

### 第 3 步：记下 AgentId 和 Secret

![应用详情页：要记下的两样东西](images/ch02-03-应用详情页示意图.png)

示意图，实际界面以企业微信为准。

| 要记下的 | 在哪里 | 示例企业里的值 | 用在哪里 |
|---|---|---|---|
| AgentId | 详情页上方，一串数字 | `1000002` | 发消息的请求体 `"agentid": 1000002`（第 8 章起） |
| Secret | AgentId 下面，显示成一串圆点，旁边有「查看」 | 本书写成 `通知助手的Secret` | 换 access_token（第 5 章） |

同一页上还有两个以后要用的设置：「可见范围」（第 3 章）和「开发者接口」一栏里的「企业可信IP」（第 4 章）。

### 第 4 步：查看 Secret

Secret 不直接显示在网页上：

```mermaid
graph TB
    A["管理员在应用详情页<br/>点 Secret 旁边的「查看」"] --> B["确认发送<br/>Secret 发到管理员的企业微信"]
    B --> C["管理员在手机或电脑的<br/>企业微信里打开这条消息"]
    C --> D["复制 Secret<br/>存到安全的地方"]
    D --> E["2.7 节用 curl.exe 验证"]
```

| 要点 | 说明 |
|---|---|
| 为什么要发到客户端 | 只拿到后台网页不够，还要拿到管理员的企业微信才能看到 Secret，防止有人趁管理员离开电脑时偷看 |
| 你不是管理员怎么办 | 请管理员查看后用安全的方式交给你（2.5 节），不要发在群里 |
| 复制时注意 | 完整复制，前后不要带空格或换行 |

「点查看后发送到管理员企业微信」来自开发者社区的描述，⚠ 未实机验证，消息样式以企业微信为准。

## 2.4 找到企业 ID

1. 后台左边菜单点「我的企业」；
2. 在「企业信息」页面拉到最下面，找到「企业ID」；
3. 复制下来。

**看到什么算对**：一串以 `ww` 开头的字符。

位置依据官方 [基本概念介绍](https://developer.work.weixin.qq.com/document/path/90665)，需要管理员权限才能看到。⚠ 未实机验证。

一个企业 ID 下面可以有很多个应用，每个应用一个 AgentId、一个 Secret。企业 ID 加某个应用的 Secret，才换得到那个应用的 token。

## 2.5 Secret 的保管

本书的示例为了复制就能运行，把 Secret 直接写在 `Program.cs` 里。**这只适合在自己电脑上学习。**

| 不要这样做 | 原因 |
|---|---|
| 写进网页前端（JavaScript、HTML） | 浏览器里的源代码谁都能看到。官方 [获取access_token](https://developer.work.weixin.qq.com/document/path/91039) 也要求 access_token 不要返回给前端，所有接口请求都由后台发起 |
| 提交到 Git 仓库，尤其是公开仓库 | 删掉文件也没用，提交历史里还在。公开仓库会被人自动扫描密钥 |
| 发在聊天群、邮件里 | 转发几次就不知道谁手里有了 |
| 把完整的 Secret 打印到日志 | 日志会被很多人看到，还会被备份到别处 |

正式使用时，Secret 放在服务器上的配置文件或环境变量里，配置文件不进代码仓库。和你在 WebForm 里把数据库连接串放在 `web.config`、不写进 `.aspx.cs` 是一个道理。第 32 章发布到服务器时再讲具体做法。

**泄露了怎么办**：

| 措施 | 说明 |
|---|---|
| 到应用详情页重置 Secret | 官方 40001 的帮助里提到「重置了应用的 Secret，但程序仍用旧的调用」会报 40001，说明重置后旧的作废。⚠ 重置按钮的位置和名称未核实 |
| 改完所有程序的配置 | 用旧 Secret 的程序都要换成新的，否则换 token 时报 40001 |
| 第二道防线：企业可信IP | 别人拿到 Secret，从不在名单里的电脑也调不了接口（第 4 章） |

## 2.6 AgentId 写错会怎样

发消息时请求体里要写 `"agentid": 1000002`。如果写成了另一个应用的 AgentId，会怎样？

![token 跟着 Secret 走：agentid 必须是同一个应用](images/ch02-04-agentid和token要配对.png)

官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313) 301002「无权限操作指定的应用」的帮助正好讲了这种情况（内容已转述）：发消息接口里填的 agentid，和换 access_token 用的不是同一个应用，就会报这个错。

这一处要真实企业才能在真实服务器上试，本书用模拟接口演示。模拟接口里「通知助手」的 AgentId 是 1000002，企业里另有一个应用 1000003。先换 token，再分别发 4 个请求体：

| 请求体 | agentid |
|---|---|
| 第 1 个 | `1000002`（通知助手，正确） |
| 第 2 个 | `1000003`（别的应用） |
| 第 3 个 | 不写 agentid |
| 第 4 个 | `1000099`（企业里不存在的应用） |

第 2 个请求体是这样的，只有 agentid 和第 1 章的 `body.json` 不同：

```json
{"touser":"zhangsan","msgtype":"text","agentid":1000003,"text":{"content":"你的报销单已审批通过。"}}
```

运行结果（模拟接口实测，第 1 行是 gettoken 的返回，后面 4 行依次是 4 个请求体的返回）：

```
{"errcode": 0, "errmsg": "ok", "access_token": "MOCK_ACCESS_TOKEN_0001_0123456789abcdef", "expires_in": 7200}
{"errcode": 0, "errmsg": "ok", "invaliduser": "", "invalidparty": "", "invalidtag": "", "unlicenseduser": "", "msgid": "MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9"}
{"errcode": 301002, "errmsg": "not allow to operate another app, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=301002"}
{"errcode": 41011, "errmsg": "missing agentid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=41011"}
{"errcode": 40056, "errmsg": "invalid agentid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40056"}
```

模拟接口的投递日志里只有一行，只有第 1 个请求发了出去：

```
[收到] zhangsan 张三  text  你的报销单已审批通过。
```

| agentid | 模拟接口返回 | 依据 | 真实服务器 |
|---|---|---|---|
| 1000002 | 0 | 官方文档 | ⚠ 成功输出未实机验证 |
| 1000003（别的应用） | 301002 | 官方 301002 的帮助 | ⚠ 未实测 |
| 不写 | 41011「缺少agentid参数」 | 全局错误码 | ⚠ 未实测 |
| 1000099（不存在） | 40056「不合法的agentid」 | 全局错误码 40056 的帮助说要确认「在管理端存在该应用」；模拟接口按 40056 处理 | ⚠ 未实测，也可能是 301002 |

errmsg 的英文是模拟接口写的，真实服务器的文字以你看到的为准。看到 301002 或 40056，就回应用详情页核对 AgentId，同时确认程序里的 Secret 也是这个应用的。

## 2.7 用 curl.exe 验证企业 ID 和 Secret

后台的东西都准备好了，调一次 `gettoken`，确认企业 ID 和 Secret 是一对。`gettoken` 是 GET 请求，两个参数都写在地址里：

```
GET https://qyapi.weixin.qq.com/cgi-bin/gettoken?corpid=ID&corpsecret=SECRET
```

| 参数 | 必填 | 说明 |
|---|---|---|
| corpid | 是 | 企业 ID |
| corpsecret | 是 | 应用的 Secret。官方说明应用必须是启用状态 |

在 PowerShell 里执行，把 `ww1234567890abcdef` 和 `你的Secret` 换成你复制的值：

```
PS D:\wecom-msg> curl.exe -s "https://qyapi.weixin.qq.com/cgi-bin/gettoken?corpid=ww1234567890abcdef&corpsecret=你的Secret"
```

### 运行结果

先不替换，用示例企业 ID 和一个假 Secret `abc` 运行（✅ 真实服务器，在 Linux 沙箱里用 curl 实测，Windows 的 curl.exe 结果相同）：

```
PS D:\wecom-msg> curl.exe -s "https://qyapi.weixin.qq.com/cgi-bin/gettoken?corpid=ww1234567890abcdef&corpsecret=abc"
{"errcode":40013,"errmsg":"invalid corpid, hint: [1797464608199951542321218], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

示例企业 ID 是编的，服务器找不到这家企业，回 40013。

换成你自己的企业 ID 和 Secret 以后，应该看到这样的回答（格式依据官方文档，⚠ 真实企业的成功输出未实机验证）：

```
{"errcode":0,"errmsg":"ok","access_token":"一长串字符","expires_in":7200}
```

**看到什么算对**：errcode 是 0，有 access_token。这说明企业 ID 和 Secret 是同一个企业、同一个应用的，复制没有出错。

`gettoken` 成功只证明这一件事。它**不检查**：AgentId 有没有记对（2.6 节，发消息时才知道）；可见范围设得对不对（第 3 章）；可信 IP 配好没有（第 4 章）。

### 一个安全提醒

这条命令里有明文 Secret。PowerShell 会把执行过的命令记在历史记录里（按上箭头还能翻出来）。验证完关掉这个 PowerShell 窗口；在公用电脑上不要这样做。⚠ PowerShell 历史记录的保存位置和清除方法未实机验证。

## 2.8 改坏一处试试

### 改坏 1：企业 ID 少复制一位

把企业 ID 最后一个字符删掉：

```
PS D:\wecom-msg> curl.exe -s "https://qyapi.weixin.qq.com/cgi-bin/gettoken?corpid=ww1234567890abcde&corpsecret=abc"
```

运行结果（✅ 真实服务器）：

```
{"errcode":40013,"errmsg":"invalid corpid, hint: [1797464933184593082695317], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

企业 ID 错了，服务器先报 40013，不会再去核对 Secret。实测把开头的 `ww` 写成 `wx`（微信公众号的 AppID 是 `wx` 开头，容易拿错），或者在企业 ID 前面多一个空格（`corpid=%20ww…`），结果也都是 40013。**看到 40013 先查企业 ID，企业 ID 对了才轮到 Secret。**

### 改坏 2：Secret 忘了粘贴

把 `corpsecret=` 后面留空：

```
PS D:\wecom-msg> curl.exe -s "https://qyapi.weixin.qq.com/cgi-bin/gettoken?corpid=ww1234567890abcdef&corpsecret="
```

运行结果（✅ 真实服务器）：

```
{"errcode":41004,"errmsg":"corpsecret missing, hint: [1797464609401543870828775], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=41004"}
```

这次企业 ID 是假的，服务器却没报 40013，而是 41004「缺少 secret」：它**先检查参数齐不齐，再检查企业 ID 对不对**。实测把参数名写成 `secret=abc`（少了 `corp`），也是 41004；把 `corpid=` 留空，是 41002 `corpid missing`。

### 改坏 3：agentid 写成别的应用

2.6 节已经演示过：Secret 是「通知助手」的，请求体里 `agentid` 写成 1000003，模拟接口返回 301002。这一处 `gettoken` 完全正常，错误要到发消息时才出现。⚠ 真实服务器未实测。

## 2.9 出错了怎么办

| errcode | errmsg（开头部分） | 原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40013 | invalid corpid | 企业 ID 不对：少复制、多了空格、拿成了公众号的 AppID | 到「我的企业」→「企业信息」页面最下方重新复制 | ✅ 真实服务器 |
| 41004 | corpsecret missing | 没传 Secret，或参数名写错 | 检查 `corpsecret=` 的拼写和值 | ✅ 真实服务器 |
| 41002 | corpid missing | 没传企业 ID | 检查 `corpid=` 的拼写和值 | ✅ 真实服务器 |
| 40001 | （官方说明：不合法的 secret 参数） | Secret 不对：少复制、复制成别的应用的、已被重置；或应用已停用 | 回应用详情页重新查看、完整复制；确认应用是启用状态 | 模拟接口（第 5 章）；⚠ 真实服务器未实测（要真实企业 ID 才能触发） |
| 301002 | （官方说明：无权限操作指定的应用） | 请求体的 agentid 和 token 不属于同一个应用 | 核对 AgentId 和 Secret 是不是同一个应用的 | 模拟接口；⚠ 真实服务器未实测 |
| 40056 | （官方说明：不合法的 agentid） | agentid 不是整数，或管理端没有这个应用 | 回应用详情页复制 AgentId，写成数字，不加引号 | 模拟接口；⚠ 真实服务器未实测 |
| 41011 | （官方说明：缺少 agentid 参数） | 请求体里没写 agentid | 加上 `"agentid": 1000002` | 模拟接口；⚠ 真实服务器未实测 |
| 48002 | （官方说明：API 接口无权限调用） | 用通讯录同步的 Secret 换的 token 去发消息 | 换成「通知助手」的 Secret | ⚠ 未实测 |

错误码含义依据官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)（内容已转述）。

另外要知道一条：官方 45009 的帮助里写着，换 token 时**应用的 Secret 错误多次，会导致同一个 IP 被禁用一小时**。所以 Secret 不对时，不要写个循环反复重试，先找原因。

---

## 🧱 类比

建自建应用很像在 SQL Server 里**给业务程序建一个专用登录**：

| SQL Server | 企业微信自建应用 |
|---|---|
| 服务器名 | 企业 ID |
| `CREATE LOGIN TongZhi WITH PASSWORD = '…'` | 建应用「通知助手」，得到 Secret |
| 用这个登录连上数据库，拿到一个连接 | 用企业 ID + Secret 调 `gettoken`，拿到 access_token |
| 连接串里的 `Application Name`，在 `sys.dm_exec_sessions` 里显示是谁连的 | AgentId：发消息时写明「是通知助手发的」 |
| 用 A 登录连上，却想以 B 登录的身份执行，被拒绝 | token 是通知助手的，agentid 却写别的应用，返回 301002 |
| 登录能访问哪些数据库 | 应用的可见范围（第 3 章） |
| 改了登录密码，用旧密码的程序都连不上 | 重置了 Secret，用旧 Secret 的程序都换不到 token |

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 后台找不到「创建应用」 | 登录的不是管理员，或者分级管理员没有应用管理权限 | 请管理员操作（⚠ 分级管理员的具体权限未核实） |
| 点了「查看」，网页上没有显示 Secret | Secret 发到了管理员的企业微信客户端 | 打开管理员的企业微信查看消息 |
| 40001，Secret 明明是复制的 | 复制时带了空格或换行；复制成了另一个应用的 Secret；有人重置过 Secret | 重新查看并复制，粘贴后检查首尾 |
| 企业里建了好几个应用，`gettoken` 成功了，发消息返回 301002 | Secret 是 A 应用的，AgentId 抄的是 B 应用的 | 两样都从同一个应用详情页抄 |
| 员工收到消息，不知道是哪个系统发的 | 应用名字、头像起得太随意，比如「test」 | 名字写清用途，如「通知助手」「审批通知」；头像用正式图片 |

## 🎯 动手练习

### 练习 1：按清单核对后台设置

在后台核对下面 3 项，把结果填进表里：

| 项 | 在哪里看 | 你的值 | 怎样算对 |
|---|---|---|---|
| 企业 ID | 「我的企业」→「企业信息」 | | 以 `ww` 开头 |
| AgentId | 「通知助手」详情页 | | 一串数字 |
| Secret | 「通知助手」详情页 →「查看」 | 只写开头 4 位 | 用 2.7 节的命令验证 |

**验收标准**：

- 2.7 节的 curl.exe 命令换成你的企业 ID 和 Secret 后，errcode 是 0；
- AgentId 和 Secret 是从同一个应用详情页抄的；
- 表里的 Secret 只写了开头几位，没有写全。

### 练习 2：AgentId 和 Secret 各用在哪一步

下面是发一条应用消息的完整过程。在每一步后面写上：这一步要用企业 ID、Secret、access_token、AgentId 中的哪几样，分别放在请求的哪个位置（地址里还是请求体里）。

1. 调 `gettoken` 换 token；
2. 调 `message/send` 发消息。

**验收标准**：两步都写对了用到的东西和位置，并且能说出：只换了 Secret、没换 AgentId 时，哪一步会出错、可能是什么错误码。

卡住了看文末参考答案。

## 📌 一句话总结

建自建应用，记下 AgentId 和 Secret；两样必须来自同一个应用。

## 下一章

应用建好了，还要决定「谁能收到它的消息」。[第 3 章](ch03-visibility.md)讲可见范围：它是什么、怎样设置、影响哪些事，以及本书示例为什么让孙七不在范围内。

---

<!-- 以下是参考答案，先自己动手 -->


































## 参考答案

### 练习 1 参考答案

示例企业填好的样子：

| 项 | 你的值 | 对不对 |
|---|---|---|
| 企业 ID | `ww1234567890abcdef` | 以 `ww` 开头，√ |
| AgentId | `1000002` | 一串数字，√ |
| Secret | `AbCd…` | curl.exe 验证 errcode 是 0，√ |

curl.exe 验证时的几种结果：

| 看到 | 说明 |
|---|---|
| errcode 0 | 企业 ID 和 Secret 都对 |
| 40013 | 企业 ID 不对，Secret 还没被检查 |
| 41004 | Secret 没粘贴上，或参数名写错 |
| 40001 | 企业 ID 对，Secret 不对（模拟接口实测见第 5 章；⚠ 真实服务器未实测） |

errcode 0 不能证明 AgentId 抄对了，AgentId 要到第 8 章第一次发消息时才检验得到。

### 练习 2 参考答案

| 步骤 | 用到什么 | 放在哪里 |
|---|---|---|
| 1. `gettoken` | 企业 ID、Secret | 都在地址的查询字符串里：`?corpid=…&corpsecret=…` |
| 2. `message/send` | access_token、AgentId | access_token 在地址里：`?access_token=…`；AgentId 在请求体里：`"agentid": 1000002` |

只换了 Secret（比如换成另一个应用 B 的 Secret）、AgentId 还是「通知助手」的 1000002：

- 第 1 步照样成功，换到的是 B 应用的 token；
- 第 2 步出错：token 属于 B，请求体却说用「通知助手」发，按官方 301002 的帮助，返回 301002「无权限操作指定的应用」。⚠ 真实服务器未实测，模拟接口按 301002 处理（2.6 节）。
