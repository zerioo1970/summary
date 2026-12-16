# 企业微信群聊会话教程（C#）

用 C# 调用企业微信服务端 API：由程序建群、查群、增删群成员、往群里发各种消息，并把群 ID（chatid）存进 SQL Server 管理起来。

> **版本基线**
>
> - .NET 10 SDK + C# 14 + Visual Studio 2026，示例都是控制台程序
> - HTTP 和 JSON 只用 .NET 自带的 `HttpClient`、`System.Net.Http.Json`、`System.Text.Json.Nodes`，不用第三方企业微信 SDK
> - 存 chatid 和发送记录用 SQL Server + ADO.NET（`Microsoft.Data.SqlClient`）
> - 企业微信服务端 API：「消息接收与发送 → 应用发送消息到群聊会话」一组接口，接口格式以 [企业微信开发者中心](https://developer.work.weixin.qq.com/) 官方文档为准，写每章时逐个核对

> 全书 31 章和附录 A–C 已写完。写之前的计划见 [详细目录](详细目录.md)，正文的小节编号以各章为准。

## 这本教程写给谁

- 会 C#，做过 ASP.NET WebForm 和 SQL Server 开发，不需要再讲变量、循环、类；
- 想让程序自动建「项目群」「部门通知群」，自动拉人、踢人，并把系统里的通知直接发进群；
- 调过或没调过企业微信接口都可以，access_token、权限、错误码会从头讲。

## 先看这里：这套接口能做什么、不能做什么

官方文档中这组接口一共 4 个：

| 接口 | 作用 | 官方文档 |
|---|---|---|
| `appchat/create` | 建群，返回 chatid | [90245](https://developer.work.weixin.qq.com/document/path/90245) |
| `appchat/update` | 改群名、换群主、加人、踢人 | [98913](https://developer.work.weixin.qq.com/document/path/98913) |
| `appchat/get` | 按 chatid 查群名、群主、成员 | [98914](https://developer.work.weixin.qq.com/document/path/98914) |
| `appchat/send` | 往群里发消息（文本、图片、语音、视频、文件、文本卡片、图文、mpnews 图文、markdown，共 9 种） | [90248](https://developer.work.weixin.qq.com/document/path/90248) |

官方文档写明的限制：

| 限制 | 内容 |
|---|---|
| 谁能调用 | 只允许企业自建应用调用，且应用的可见范围必须是根部门 |
| 能管哪些群 | 只能管这个应用自己建的群；手机上手动拉的群管不了 |
| 群人数 | 至少 2 人，最多 2000 人（含应用） |
| 建群次数 | 每个企业每天最多建 1000 个群 |
| 改群次数 | 每个企业每小时最多改 1000 次 |
| 发消息 | 每个企业每分钟最多 2 万人次（100 人的群发一条算 100 人次）；每个成员每分钟最多收同一应用 200 条、每天 1 万条，超出的消息会被丢弃，接口**不报错** |

还有两件事要先知道：

1. **没有"列出全部群"的接口。** chatid 只在建群时返回一次，程序必须自己存起来（第 9 章）。
2. **刚建的群可能在客户端看不到**（官方文档说旧版本企业微信会这样），发一条消息后才出现（第 10 章）。

## 每章怎么写

- **一章只讲一个功能点**，章数多，每章短。
- 每章按同样的顺序展开：这个功能是什么、用在什么场景、什么时候不该用 → 原理图 → 接口原始格式（地址、方法、参数表、返回字段表）→ 最简 C# 代码 → 运行结果 → 改坏一处试试 → 出错了怎么办（错误码表）→ 踩坑警告 → 练习和参考答案。
- 代码保持最简：每章都是一个完整的控制台程序，复制就能运行；请求体用匿名对象，返回值用 `JsonNode` 按字段名取，不为 JSON 定义类，不做 token 缓存之类的封装。
- 每个程序开头都有几行取 access_token 的代码。这几行在每章重复出现，是为了让每章都能单独运行。
- 发请求时，请求体里的中文原样发送，不转成 `\uXXXX`（每个程序开头有一行 `json` 设置，第 5 章 5.4 节讲为什么）。

## 怎样验证

- 代码逻辑（成功返回、成员同步、批量发送）用一个按官方文档格式返回数据的**模拟接口**实测。
- 真实服务器的报错用**假企业 ID、假 access_token** 实测，正文标「✅ 真实服务器」。
- 用到数据库的章节（第 9、12、17、18、20、23、30、31 章）在 SQL Server 2022 上实测，正文贴了程序输出和查询结果。
- 需要真实企业才能看到的成功输出、手机上群里的显示效果、后台界面操作、VS 2026 和 Windows 任务计划程序的界面，标「⚠ 未实机验证」。

## 学习路径

| 路径 | 章节 | 用时 | 学完能做什么 |
|---|---|---|---|
| 最短路径 | 第 1–14 章 + 第 19 章 | 约 18 小时，每天 2 小时约 9 天 | 建群、存 chatid、查群、加人踢人、往群里发文字 |
| 完整路径 | 第 1–31 章 + 附录 | 约 40 小时，每天 2 小时约 3 周 | 全部群管理操作、9 种消息（text、image、voice、video、file、textcard、news、mpnews、markdown）、按数据库名单同步群成员、定时发送通知 |

## 进度

第 1–31 章和附录 A–C 全部写完（✅）。

## 目录

### 第一部分 原理和准备

| 章 | 标题 | 讲的功能点 | 状态 |
|---|---|---|---|
| 1 | [群聊会话是什么](docs/ch01-what-is-appchat.md) | 应用建的群、手动拉的群、客户群、群机器人四者的区别；什么场景用群聊会话，什么场景该用「应用消息」或「群机器人」 | ✅ |
| 2 | [后台准备一：建自建应用并设置可见范围](docs/ch02-app-and-visibility.md) | 建应用、取 AgentId 和 Secret；可见范围为什么必须是根部门，不是根部门时的报错 | ✅ |
| 3 | [后台准备二：配置企业可信IP](docs/ch03-trusted-ip.md) | 为什么要配；怎样查电脑的公网 IP；不配时的 60020 报错 | ✅ |
| 4 | [第一次调用：取得 access_token](docs/ch04-access-token.md) | 在 VS 2026 建控制台项目，调 `gettoken` | ✅ |
| 5 | [C# 发 POST 请求并读取 JSON](docs/ch05-post-json.md) | `PostAsJsonAsync` + 匿名对象发请求，`JsonNode` 按字段名取返回值 | ✅ |
| 6 | [判断接口有没有出错](docs/ch06-check-errcode.md) | HTTP 是 200 也可能出错；errcode 和 errmsg；怎样查错误码 | ✅ |

### 第二部分 建群和查群

| 章 | 标题 | 讲的功能点 | 状态 |
|---|---|---|---|
| 7 | [创建一个群](docs/ch07-create-chat.md) | `appchat/create`：群名、群主、成员；不填 chatid 时系统自动生成 | ✅ |
| 8 | [自己指定群 ID](docs/ch08-custom-chatid.md) | chatid 的字符规则（0-9a-zA-Z，≤32 个字符）；怎样定命名规则；重复时的报错 | ✅ |
| 9 | [把 chatid 存进 SQL Server](docs/ch09-save-chatid.md) | 建表 `WeComAppChat`；建群成功后用 ADO.NET 立即写入；为什么一定要存 | ✅ |
| 10 | [刚建的群看不到怎么办](docs/ch10-chat-not-shown.md) | 发一条消息让群出现在成员的会话列表里 | ✅ |
| 11 | [查询一个群的信息](docs/ch11-get-chat.md) | `appchat/get`：群名、群主、成员列表、chat_type | ✅ |
| 12 | [组合：查询所有程序建的群](docs/ch12-list-all-chats.md) | 从 `WeComAppChat` 表读出全部 chatid，逐个调 `appchat/get`，查不到的标记出来 | ✅ |

### 第三部分 管理群成员

| 章 | 标题 | 讲的功能点 | 状态 |
|---|---|---|---|
| 13 | [往群里加人](docs/ch13-add-members.md) | `appchat/update` 的 `add_user_list`；账号不存在、超过 2000 人时的报错 | ✅ |
| 14 | [把人移出群](docs/ch14-remove-members.md) | `appchat/update` 的 `del_user_list`；离职员工怎样处理 | ✅ |
| 15 | [修改群名](docs/ch15-rename-chat.md) | `appchat/update` 的 `name`；不传的字段不变 | ✅ |
| 16 | [更换群主](docs/ch16-change-owner.md) | `appchat/update` 的 `owner`；要移出的人是群主时必须同时指定新群主 | ✅ |
| 17 | [组合：按数据库名单同步群成员](docs/ch17-sync-members.md) | 例如项目成员表：算出要加的人和要移出的人，先列出名单确认，再一次 `update` 提交 | ✅ |
| 18 | [群用完了怎么办](docs/ch18-retire-chat.md) | 接口不能解散群（写这章时再核对官方文档）；替代做法：改名「已停用」、移出成员、数据库标记停用 | ✅ |

### 第四部分 往群里发消息

| 章 | 标题 | 讲的功能点 | 状态 |
|---|---|---|---|
| 19 | [发文本消息](docs/ch19-send-text.md) | `appchat/send` 的 `text`；换行；2048 字节上限 | ✅ |
| 20 | [在消息里 @ 某个人或所有人](docs/ch20-mention.md) | `mentioned_list`、`@all`；正文里的 `<@userid>` 写法 | ✅ |
| 21 | [发 markdown 消息](docs/ch21-send-markdown.md) | 支持的语法子集：加粗、引用、颜色、链接；不支持的写法会怎样显示 | ✅ |
| 22 | [发文本卡片](docs/ch22-send-textcard.md) | `textcard`：标题、描述、跳转链接、按钮文字；三种字体颜色 | ✅ |
| 23 | [发图文消息](docs/ch23-send-news.md) | `news`：1 到 8 条图文、图片链接 | ✅ |
| 24 | [上传文件取得 media_id](docs/ch24-upload-media.md) | `media/upload`（上传临时素材）：发图片、语音、视频、文件前必须先上传 | ✅ |
| 25 | [发图片](docs/ch25-send-image.md) | `image` | ✅ |
| 26 | [发文件和保密消息](docs/ch26-send-file.md) | `file`；`safe = 1` 保密消息支持哪些文件格式 | ✅ |
| 27 | [发语音和视频](docs/ch27-send-voice-video.md) | `voice`、`video`；沿用第 24 章的上传流程，只讲不同的地方 | ✅ |
| 28 | [发 mpnews 图文](docs/ch28-send-mpnews.md) | `mpnews`：内容存在企业微信里，和第 23 章 `news` 的区别 | ✅ |
| 29 | [发送频率限制](docs/ch29-send-limits.md) | 2 万人次/分钟怎么算；成员收超 200 条/分钟时消息被丢弃却不报错，怎样避免 | ✅ |

### 第五部分 综合实战

| 章 | 标题 | 讲的功能点 | 状态 |
|---|---|---|---|
| 30 | [从数据库读通知发到对应的群](docs/ch30-notice-to-chats.md) | 通知表 → 找到对应 chatid → 发送 → 写发送记录表；发送失败的记录下次重发 | ✅ |
| 31 | [用任务计划程序定时发送](docs/ch31-scheduled-task.md) | 发布控制台程序；Windows 任务计划程序每天定时运行；怎样看运行结果 | ✅ |

### 附录

| 附录 | 内容 | 状态 |
|---|---|---|
| A | [接口速查表](docs/appendix-a-api-list.md)：全部接口的地址、方法、用途、所在章节 | ✅ |
| B | [错误码速查](docs/appendix-b-errcodes.md)：本书遇到的错误码、含义、处理办法 | ✅ |
| C | [调试方法](docs/appendix-c-debugging.md)：官方接口调试工具、错误码查询页、怎样看原始 JSON | ✅ |

## 文件组织

```
企业微信群聊会话教程/
├── README.md              # 本文件
├── docs/
│   ├── chNN-<英文slug>.md  # 每章一个文件
│   └── images/            # 配图
├── code/
│   └── chNN/              # 每章的完整项目：StepN-…（正文步骤）、AnswerN-…（练习答案）
└── tools/                 # 模拟接口、运行脚本、配图源文件
```
