# 第 1 章 应用消息是什么

> 返回 [目录](../README.md)

## 这一章解决什么问题

业务系统里经常要「通知某个人」：报销单审批通过了，要告诉提交人；合同下个月到期，要提醒负责的销售；每天早上的销售日报，要推给销售部每个人。以前的做法是发邮件、发短信，或者有人手工在企业微信里一个个发。

企业微信提供了「发送应用消息」接口，让你的后端程序直接把消息推到员工的企业微信上。不用建群，指定接收人就能发。

这一章先不写 C# 代码，只弄清楚四件事：应用消息是什么、消息出现在哪里、它和群聊会话、群机器人差在哪、本书要用到哪几个接口。最后用 curl.exe 向真实的企业微信服务器发一次请求，看服务器怎样回答。

## 开始之前

- 这是第一章，不需要读过别的企业微信教程。你会 C#，做过 ASP.NET WebForm，知道 HTTP 的 GET 和 POST 就够了。
- 全书需要的环境：

| 需要什么 | 说明 | 这一章用不用 |
|---|---|---|
| Windows 10 或 11 | 本书的命令行示例都是 PowerShell，工作目录 `D:\wecom-msg` | 用 |
| Visual Studio 2026 | 第 5 章开始建控制台项目（⚠ 安装时要勾选的工作负载名称未实机验证） | 不用 |
| .NET 10 SDK | PowerShell 里运行 `dotnet --version`，显示 `10.0.xxx` 就对了 | 不用 |
| 一个企业微信企业和它的**管理员**账号 | 第 2–4 章要在管理后台建应用、设可见范围、配可信 IP。没有的话，可以在企业微信官网免费注册一个测试企业 | 不用 |
| SQL Server | 第 14 章开始用来存接收人、通知和发送记录。2019 以上任何版本都可以，Express 版也行 | 不用 |
| 能上网的电脑 | 要连 `qyapi.weixin.qq.com` | 用 |

- 本章预计用时：40 分钟。

本章的新概念有三个：**应用消息**、**接收人**、**三种发消息方式的区别**。

---

## 1.1 应用消息是什么

**白话定义**：应用消息（app message）是企业微信里的一个**自建应用发给成员的消息**。你的程序调用接口，告诉企业微信「用哪个应用、发给谁、发什么」，企业微信就把消息送到每个接收人的手机和电脑上。接收人看到的，是这个应用给他单独发来的一条消息，很像应用给他发了一条私信。

本书的示例企业叫「示例科技有限公司」，自建应用叫「通知助手」。后面每一章的程序，都是以「通知助手」的身份给员工发消息。

**接收人**（receiver）就是这条消息要送给的人。发送时有四种写法：

| 写法 | 字段 | 例子 | 在哪一章 |
|---|---|---|---|
| 指定成员 | `touser` | `zhangsan\|lisi` | 第 8、9 章 |
| 指定部门 | `toparty` | `2`（销售部的部门 ID） | 第 10 章 |
| 指定标签 | `totag` | `1`（「值班人员」标签的 ID） | 第 11 章 |
| 全部成员 | `touser` 写 `@all` | `@all` | 第 12 章 |

不管用哪种写法，**最终能收到的只有这个应用「可见范围」里的人**。可见范围是第 3 章的内容，也是全书最重要的一个设置，先记住这个名字。

**用在什么场景**：

| 场景 | 为什么用应用消息 |
|---|---|
| 审批结果：报销单、请假单审批通过后通知提交人 | 只和提交人一个人有关，不需要拉群 |
| 合同到期提醒：到期前 30 天提醒负责的销售 | 程序每天查一次数据库，到期的逐个发 |
| 日报推送：每天早上把销售日报发给销售部全体 | 按部门发，部门里新来的人自动能收到 |
| 值班通知：服务器告警发给当天的值班人员 | 按标签「值班人员」发，换班时只改标签成员 |

**什么时候不该用**：

| 情况 | 更合适的做法 |
|---|---|
| 需要大家在一起讨论，比如项目组讨论一个问题 | 应用消息是一对一的，接收人之间看不到彼此。要讨论就用群：程序建群用「群聊会话」，已有的群用「群机器人」（1.4 节） |
| 接收人是外部客户（微信用户） | 应用消息只能发给本企业的成员。给客户发消息走「客户联系」那一组接口，不在本书范围 |
| 只想往一个已经存在的群里发一条通知 | 在那个群里加一个群机器人，比建应用简单（1.4 节） |
| 需要接收人回复，程序要读到回复内容 | 应用消息本身能发不能收。接收回复要给应用配置回调地址，见附录 D |

## 1.2 原理：业务系统 → 企业微信服务器 → 员工手机

![应用消息：业务系统 → 企业微信服务器 → 每个接收人的应用会话](images/ch01-01-业务系统到员工手机.png)

图里有三个角色：

| 角色 | 是什么 | 在哪一章准备 |
|---|---|---|
| 你的 C# 程序 | 本书要写的控制台程序，跑在你的电脑或公司服务器上 | 第 5 章开始写 |
| 企业微信服务器 | 腾讯的服务器，接口地址 `https://qyapi.weixin.qq.com/cgi-bin/` | 不用准备 |
| 「通知助手」应用 | 你在企业微信管理后台建的自建应用。消息显示为这个应用发的，名字和头像都是它的 | 第 2 章建 |

程序和企业微信服务器之间，每一次都是同一个模式：**程序发一个 HTTPS 请求，服务器回一段 JSON**。

| 名词 | 英文 | 意思 |
|---|---|---|
| 请求 | Request | 程序发给服务器的数据：调哪个接口、带了哪些参数 |
| 响应 | Response | 服务器回给程序的数据。企业微信的响应都是 JSON 文本 |
| 接口 | API（Application Programming Interface） | 服务器开放给程序调用的功能入口。「发送应用消息」就是一个接口 |

你在 WebForm 里处理的是浏览器发来的请求。这里方向反过来：**你的程序是「浏览器」，企业微信服务器是「网站」**，它返回的不是网页，是 JSON。

从准备到发出一条消息，完整流程是这样的：

```mermaid
graph TB
    A["第 2 章<br/>建自建应用，取得 AgentId 和 Secret"] --> B["第 3 章<br/>设置可见范围"]
    B --> C["第 4 章<br/>配置企业可信IP"]
    C --> D["第 5 章<br/>用企业 ID 和 Secret 换 access_token"]
    D --> E["第 8 章起<br/>调 message/send 发消息"]
    E --> F["服务器按可见范围投递<br/>返回 errcode 和 msgid"]
    F --> G["第 7、13 章<br/>看返回值，找出没收到的人"]
```

几个要点：

| 要点 | 说明 |
|---|---|
| 服务器不会主动找你的程序 | 一定是程序先问，服务器才答。员工在应用会话里回复，服务器也不会通知你的程序，除非配了回调地址（附录 D） |
| 每次请求都是独立的 | 服务器不记得你上一次问过什么，所以每次都要带凭证 access_token（第 2、5 章） |
| 发出去不等于每个人都收到 | 不在可见范围里的人收不到，返回结果会列出他们（第 3、7、13 章） |

## 1.3 消息出现在哪里

![消息出现在哪里：张三手机上的「消息」列表](images/ch01-02-消息出现在哪里.png)

示意图，实际界面以企业微信为准。

张三的企业微信「消息」列表里有好几种会话。应用消息出现在**以应用名字命名的那个会话**里，本书是「通知助手」。和别的会话对照：

| 会话 | 谁发的 | 谁能看到 | 能不能回复 |
|---|---|---|---|
| 应用会话「通知助手」 | 应用（你的程序） | 只有张三自己 | 取决于应用有没有配置接收消息（附录 D）。⚠ 没配时客户端显不显示输入框，未实机验证 |
| 群聊 | 群成员，或者程序以应用的名义发（群聊会话接口） | 全体群成员 | 能，大家都看得到 |
| 单聊 | 某个同事 | 两个人 | 能 |
| 有群机器人的群 | 机器人 | 全体群成员 | 群成员可以在群里说话，机器人读不到 |

两点要注意：

| 要点 | 说明 |
|---|---|
| 同一条消息发给 4 个人，是 4 份 | 每个人在自己的「通知助手」会话里看到一条，互相看不到对方收没收到、看没看 |
| 发消息的人是应用 | 名字和头像是第 2 章建应用时填的。员工看到的是「通知助手」，看不到是哪个程序、哪台服务器发的 |

官方文档还提到一种特殊情况：如果管理后台给应用设置了「在微工作台中始终进入主页」，成员在微信（不是企业微信）里只能收到文本消息，长度限制 20 字节，其他类型的消息会变成一条提示去企业微信查看的文本（[发送应用消息](https://developer.work.weixin.qq.com/document/path/90236)，内容已转述）。本书只讲企业微信客户端，这个选项保持默认即可。⚠ 这个选项在后台的位置未核实。

## 1.4 三种方式对照

在企业微信里用程序发消息，常见的有三种方式：

![三种发消息的方式：消息去哪、要准备什么](images/ch01-03-三种方式对照.png)

| | 应用消息（本书） | 群聊会话 | 群机器人 |
|---|---|---|---|
| 接口 | `message/send` | `appchat/create`、`appchat/send` 等 | `webhook/send?key=…` |
| 消息出现在哪 | 每个接收人和应用的单独会话 | 应用用接口建的群 | 机器人所在的那一个群 |
| 要不要建群 | 不用 | 要，先用接口建群 | 群已经存在，在群里加机器人 |
| 后台要准备什么 | 自建应用、可见范围、企业可信IP | 自建应用，可见范围**必须是根部门**（整个公司），企业可信IP | 不需要管理后台。群成员在群里添加机器人，得到一个 webhook 地址 |
| 凭证 | access_token（用企业 ID 和应用的 Secret 换） | access_token | webhook 地址里的 key |
| 能发给谁 | 可见范围内的成员，可以按人、部门、标签、`@all` 选 | 群里的全部成员 | 那个群里的人 |
| 能发什么 | 文本、图片、语音、视频、文件、文本卡片、图文、mpnews、markdown、小程序通知、模板卡片 | 文本、图片、语音、视频、文件、文本卡片、图文、mpnews、markdown | 文本、markdown、图片、图文、文件、语音、模板卡片 |
| 发送限制 | 每个应用对同一成员每分钟 30 次、每小时 1000 次 | 每个成员每分钟收同一个应用的群消息不超过 200 条 | 每个机器人每分钟不超过 20 条 |
| 官方文档 | [发送应用消息](https://developer.work.weixin.qq.com/document/path/90236) | [应用推送消息](https://developer.work.weixin.qq.com/document/path/90248) | [消息推送配置说明](https://developer.work.weixin.qq.com/document/path/99110) |

表里的类型和限制依据上面三篇官方文档（内容已转述，2026-12-16 核对）。群机器人在官方文档里现在叫「消息推送（原“群机器人”）」。

怎样选：

```mermaid
graph TB
    A{"接收人要在一起讨论吗"} -- 不需要 --> B["应用消息<br/>本书"]
    A -- 需要 --> C{"群已经存在吗"}
    C -- "是，手机上拉的群" --> D["在群里加群机器人"]
    C -- "不是，要程序建群、管成员" --> E["群聊会话"]
```

一个简单的判断办法：**通知的是「人」就用应用消息，通知的是「群」就用另外两种**。审批结果是给提交人的，日报是给销售部每个人的，都是「人」；项目群里的进度播报是给「这个群」的。

## 1.5 本书用到的接口一览

本书一共用到 4 个接口：

| 接口 | 方法 | 作用 | 本书章节 | 官方文档 |
|---|---|---|---|---|
| `gettoken` | GET | 用企业 ID 和 Secret 换 access_token | 第 5 章起每章都用 | [获取access_token](https://developer.work.weixin.qq.com/document/path/91039) |
| `message/send` | POST | 发送应用消息，返回 msgid 和无效接收人 | 第 8–32 章 | [发送应用消息](https://developer.work.weixin.qq.com/document/path/90236) |
| `media/upload` | POST | 上传图片、语音、视频、文件，得到 media_id | 第 19–23 章 | [上传临时素材](https://developer.work.weixin.qq.com/document/path/90253) |
| `message/recall` | POST | 用 msgid 撤回 24 小时内发出的消息 | 第 28、31 章 | [撤回应用消息](https://developer.work.weixin.qq.com/document/path/94867) |

完整地址都是 `https://qyapi.weixin.qq.com/cgi-bin/` 加上接口名，比如 `https://qyapi.weixin.qq.com/cgi-bin/message/send`。

官方文档写明的发送限制（[发送应用消息](https://developer.work.weixin.qq.com/document/path/90236)，内容已转述）：

| 限制 | 内容 | 在哪一章细讲 |
|---|---|---|
| 每个应用每天 | 不超过「企业账号上限数 × 200」人次。一次发给 1000 人算 1000 人次 | 第 29 章 |
| 同一个成员 | 每个应用给同一个成员每分钟不超过 30 次、每小时不超过 1000 次，**超出的被丢弃，接口不报错** | 第 29 章 |
| 一次的接收人 | `touser` 最多 1000 个，`toparty`、`totag` 各最多 100 个 | 第 9–11 章 |
| 文本长度 | 文本消息内容最长 2048 字节，超出部分被截断 | 第 15 章 |
| 调用时间 | 官方建议避开每小时的 0 分和 30 分，这两个时间点推送的应用多，投递容易不及时 | 第 32 章 |

## 1.6 先用 curl.exe 问一次

不写代码，先用命令行工具 curl 向真实服务器发一条应用消息。现在还没有真实的凭证，access_token 先随便写一个 `abc123`。服务器会回答「凭证不对」，这正好让你看一次真实的一问一答。

Windows 10（1803 版以后）和 Windows 11 自带 `curl.exe`。在 PowerShell 里**一定要写 `curl.exe`**：只写 `curl` 的话，Windows PowerShell 5.1 会把它当成自己的 `Invoke-WebRequest` 命令，参数和输出都不一样。

### 第 1 步：准备请求体

在 `D:\wecom-msg` 文件夹里新建一个文本文件 `body.json`（用记事本，保存时编码选 UTF-8），内容是：

```json
{"touser":"zhangsan","msgtype":"text","agentid":1000002,"text":{"content":"你的报销单已审批通过。"}}
```

这就是「给张三发一条文本消息」要提交的数据。每个字段第 8 章细讲，这里先认一下：

| 字段 | 值 | 意思 |
|---|---|---|
| touser | `zhangsan` | 接收人：张三的账号 |
| msgtype | `text` | 消息类型：文本 |
| agentid | `1000002` | 用哪个应用发：「通知助手」的 AgentId（第 2 章） |
| text.content | `你的报销单已审批通过。` | 消息内容 |

### 第 2 步：发请求

```
PS D:\wecom-msg> curl.exe -s -i -X POST -H "Content-Type: application/json" -d "@body.json" "https://qyapi.weixin.qq.com/cgi-bin/message/send?access_token=abc123"
```

| 参数 | 作用 |
|---|---|
| `-s` | 不显示进度条 |
| `-i` | 把状态码和响应头也打印出来 |
| `-X POST` | 请求方法用 POST |
| `-H "Content-Type: application/json"` | 告诉服务器请求体是 JSON |
| `-d "@body.json"` | 请求体从 `body.json` 读。在 PowerShell 命令行里直接写 JSON 要处理引号转义，放进文件最省事 |
| 地址两边的双引号 | 地址里以后会有 `&`，不加引号 PowerShell 会把 `&` 当成命令符号 |

### 运行结果（✅ 真实服务器）

```
HTTP/2 200 
date: Wed, 16 Dec 2026 23:43:19 GMT
content-type: application/json; charset=utf-8
content-length: 176
server: Wwebsvr
cache-control: no-cache
pragma: no-cache
x-w-no: 2

{"errcode":40014,"errmsg":"invalid access_token, hint: [1797464599427490190418787], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
```

这是在写作用的 Linux 沙箱里用 curl 实测的输出，Windows 的 `curl.exe` 发的是同样的请求，服务器的回答相同。时间、hint、IP 每次都不一样；第一行可能显示成 `HTTP/1.1 200 OK`，取决于 curl 的版本。⚠ Windows 上的运行未实机验证。

### 拆解

一个请求由四部分组成：

| 部分 | 英文 | 这条命令里是什么 |
|---|---|---|
| ① 方法 | Method | `POST`：提交数据。企业微信只用 GET（取数据）和 POST（提交数据） |
| ② 地址 | URL | `https://qyapi.weixin.qq.com/cgi-bin/message/send` |
| ③ 查询字符串 | Query String | `?` 后面的 `access_token=abc123` |
| ④ 请求体 | Body | `body.json` 里的 JSON |

企业微信的习惯是：**access_token 放在查询字符串里，业务数据放在请求体里**。看官方文档时，「请求地址」一栏 `?` 后面的是查询字符串参数，「请求示例」那段 JSON 是请求体。

响应由三部分组成：

| 部分 | 这次的内容 | 说明 |
|---|---|---|
| ① 状态码 | `200` | HTTP 这一层的结果：请求送到了 |
| ② 响应头 | `content-type: application/json` 等 | 说明正文是 JSON |
| ③ 正文 | `{"errcode":40014,...}` | 真正的结果 |

正文 JSON 里的两个字段：

| 字段 | 值 | 意思 |
|---|---|---|
| errcode | `40014` | 错误码。**0 表示成功**，其他数字表示出错 |
| errmsg | `invalid access_token, hint: …` | 出错原因：access_token 不合法。hint 是这次请求的编号；from ip 是服务器看到的你的公网 IP（第 4 章会用到）；more info at 后面是官方的错误码查询页 |

状态码是 200，errcode 却是 40014。**状态码 200 不代表发成功了**，要看 errcode。第 7 章细讲怎样判断。

服务器先检查凭证，凭证不对就不看请求体了。所以 touser、agentid 写成什么，都不影响这次的结果。

### 再问一次：不带 access_token

把地址里的 `?access_token=abc123` 整个删掉：

```
PS D:\wecom-msg> curl.exe -s -X POST -H "Content-Type: application/json" -d "@body.json" "https://qyapi.weixin.qq.com/cgi-bin/message/send"
```

运行结果（✅ 真实服务器）：

```
{"errcode":41001,"errmsg":"access_token missing, hint: [1797464600617230463896589], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=41001"}
```

41001 是 `access_token missing`：缺少 access_token。两次对比：

| 情况 | errcode | 意思 |
|---|---|---|
| 带了 access_token，但值不对 | 40014 | 凭证不合法 |
| 没带 access_token | 41001 | 凭证缺失 |

## 1.7 改坏一处试试

### 改坏 1：接口名拼错

把地址里的 `send` 写成 `sendd`：

```
PS D:\wecom-msg> curl.exe -s -i -X POST -H "Content-Type: application/json" -d "@body.json" "https://qyapi.weixin.qq.com/cgi-bin/message/sendd?access_token=abc123"
```

运行结果（✅ 真实服务器，只列第一行和正文）：

```
HTTP/2 200 
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797464601152984270714177], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
```

接口名拼错了，服务器没有回 404，也没有提示「接口不存在」，还是回 40014。服务器先检查凭证，凭证不对就不往下看了。

所以**用假 token 测试时，地址拼错也看不出来**。以后换成真 token 还报奇怪的错，先对照官方文档逐个字母核对接口地址。⚠ 带正确的 token 调拼错的接口返回什么，需要真实企业，未实测。

### 改坏 2：把 https 写成 http

把地址开头的 `https://` 改成 `http://`：

```
PS D:\wecom-msg> curl.exe -s -i -X POST -H "Content-Type: application/json" -d "@body.json" "http://qyapi.weixin.qq.com/cgi-bin/message/send?access_token=abc123"
```

运行结果（✅ 真实服务器，只列前几行）：

```
HTTP/1.1 301 Moved Permanently
Date: Wed, 16 Dec 2026 23:43:21 GMT
Content-Type: text/html
Content-Length: 164
Connection: keep-alive
Server: Wwebsvr
Location: https://qyapi.weixin.qq.com/cgi-bin/message/send?access_token=abc123

<html>
<head><title>301 Moved Permanently</title></head>
```

服务器回 301，`Location` 指向 https 地址，正文是一段 HTML，不是 JSON。

这里有两个问题：

| 问题 | 说明 |
|---|---|
| access_token 已经明文走过一遍网络 | 第一次请求是用不加密的 http 发出去的，地址里的 token 谁都能看到 |
| POST 跟着跳转后可能变成 GET | 按 HTTP 的规定，客户端跟随 301 时可以把 POST 改成 GET、丢掉请求体。⚠ C# 的 `HttpClient` 遇到这种情况的具体表现未实测 |

地址一律写 `https://`。

## 1.8 出错了怎么办

| 现象 | 原因 | 处理办法 | 实测 |
|---|---|---|---|
| errcode 40014，`invalid access_token` | access_token 不对 | 第 5 章取得真实的 access_token | ✅ 真实服务器 |
| errcode 41001，`access_token missing` | 地址里没有 access_token | 检查 `?access_token=` 有没有拼上 | ✅ 真实服务器 |
| 状态码 301，正文是 HTML | 地址写成了 http | 改成 https | ✅ 真实服务器 |
| 接口名拼错，仍然是 40014 | 服务器先查凭证 | 对照官方文档核对地址 | ✅ 真实服务器 |
| PowerShell 输出一张属性表，不是 JSON | 写的是 `curl`，不是 `curl.exe` | 写成 `curl.exe` | ⚠ 未实机验证 |
| curl 提示读不到文件（⚠ 原文未实机验证） | 当前目录下没有 `body.json` | 先 `cd D:\wecom-msg`，或写完整路径 `-d "@D:\wecom-msg\body.json"` | ⚠ 未实机验证 |
| 提示无法连接、找不到主机 | 电脑上不了网，或公司防火墙拦了 `qyapi.weixin.qq.com` | 浏览器打开 `https://qyapi.weixin.qq.com/cgi-bin/gettoken`，能看到一段 JSON 就说明网络通 | ⚠ 未实测 |

完整的错误码见官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)，也可以打开 errmsg 末尾 `more info at` 后面的链接，不过这个链接会先跳到登录页，要用企业微信扫码登录开发者中心才能看（第 7 章 7.2 节）。全局错误码页公开，不用登录。

---

## 🧱 类比

应用消息很像**公司 OA 系统里的「个人通知」**：

| OA 个人通知 | 企业微信应用消息 |
|---|---|
| 系统以「人事系统」的名义给你发通知 | 程序以「通知助手」应用的名义发消息 |
| 通知出现在你自己的通知栏，别人看不到 | 消息出现在你和应用的单独会话里 |
| 可以按人、按部门、按角色发 | 可以按成员（touser）、部门（toparty）、标签（totag）发 |
| 只有开通了这个系统权限的人才收得到 | 只有在应用可见范围内的人才收得到（第 3 章） |
| 通知栏一般不能回复，要回复得去系统里办 | 能不能回复取决于应用有没有配回调（附录 D） |

和 SQL Server 对照：调一次 `message/send` 像执行一个存储过程。接口地址是存储过程名，请求体是参数，返回的 JSON 像输出参数；errcode 像 `RETURN` 的返回值，0 表示成功。

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 想让几个人在一起讨论，用应用消息发了，结果每个人只看到自己的一条 | 应用消息是一对一投递，接收人之间互相看不到 | 需要讨论就用群聊会话或群机器人 |
| 用假 token 测试时，接口地址拼错也看不出来 | 服务器先检查凭证，凭证不对直接返回 40014 | 对照官方文档逐字核对地址，拿到真 token 后再测一遍 |
| 程序以为发成功了，其实失败了 | 只看了 HTTP 状态码 200，没看 errcode | 每次都先看 errcode（第 7 章） |
| 给全公司发了，有些人说没收到 | 他们不在应用的可见范围里 | 第 3 章设置可见范围；第 13 章从返回值找出没收到的人 |

## 🎯 动手练习

### 练习 1：五个场景选哪种方式

下面 5 个场景，各该用应用消息、群聊会话、群机器人中的哪一种？写出选择和一句理由。

1. 员工的请假单审批通过后，通知这个员工本人。
2. 公司已经有一个手机上拉的「全体员工群」，想每天早上自动发一条天气提醒。
3. 每天早上 8 点把前一天的销售日报发给销售部每个人，各看各的，不需要讨论。
4. 项目管理系统每立一个项目，就建一个项目群，把项目成员拉进去，大家在群里讨论。
5. 给经销商（外部客户，用的是微信）发订单发货通知。

**验收标准**：5 个场景都写出了选择和理由，和参考答案一致；不一致的，能说出参考答案的理由在哪里。

### 练习 2：用 curl.exe 调 message/recall

撤回应用消息的接口是 `message/recall`，方法 POST，请求体只有一个字段 `msgid`（发送时返回的消息 ID，第 28 章细讲）。用 curl.exe 带假 token `abc123` 调一次，读出错误码和它的含义。

**验收标准**：

- 新建了一个只含 `msgid` 字段的请求体文件；
- 能看到正文 JSON，说出 errcode 是多少、为什么是这个数。

卡住了看文末参考答案。

## 📌 一句话总结

应用消息是应用发给个人的消息，不用建群，只有可见范围内的人收得到。

## 下一章

调接口要 access_token，access_token 要用企业 ID 和 Secret 换。[第 2 章](ch02-create-app.md)到管理后台建自建应用「通知助手」，记下 AgentId 和 Secret，并找到企业 ID。

---

<!-- 以下是参考答案，先自己动手 -->


































## 参考答案

### 练习 1 参考答案

| 场景 | 选择 | 理由 |
|---|---|---|
| 1. 请假审批结果通知本人 | 应用消息 | 只通知一个人，不需要讨论，建群反而多余 |
| 2. 已有的全体员工群，发天气提醒 | 群机器人 | 群是手机上拉的，已经存在；在群里加一个机器人，用它的 webhook 地址发 |
| 3. 销售日报发给销售部每个人 | 应用消息 | 通知的是「人」，各看各的；用 `toparty` 按部门发（第 10 章），新来的人自动收到 |
| 4. 每个项目一个讨论群 | 群聊会话 | 要程序建群、拉人，大家在群里讨论 |
| 5. 给经销商（外部客户）发通知 | 三种都不行 | 应用消息只能发给本企业成员；外部客户要用「客户联系」相关接口，不在本书范围 |

### 练习 2 参考答案

在 `D:\wecom-msg` 里新建 `recall.json`：

```json
{"msgid":"vcT8gGc7dFb4bxT35ONjBDz9"}
```

msgid 随便写一个，反正凭证是假的。命令：

```
PS D:\wecom-msg> curl.exe -s -X POST -H "Content-Type: application/json" -d "@recall.json" "https://qyapi.weixin.qq.com/cgi-bin/message/recall?access_token=abc123"
```

运行结果（✅ 真实服务器，在 Linux 沙箱里用 curl 实测，Windows 的 curl.exe 结果相同）：

```
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797464602137620623035412], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
```

errcode 是 40014「不合法的 access_token」，和 1.6 节发消息时一样：access_token 是假的，服务器先检查凭证，凭证不对就不看 msgid 了。
