# 写作与实测说明（写每一章前先读完）

本文件给编写本教程的人（包括 AI）看，读者不需要读。写法沿用《企业微信通讯录管理教程》（分支 `docs/wecom-contacts-tutorial`），结构、深度、语气照它的第 1、13 章来。

## 1. 用户的要求（必须做到）

- **一章只讲一个功能点**。新概念 ≤ 3 个，单章可以超过 400 行（内容讲清楚优先）。
- **本书可以单独阅读**：原理和准备（第 1–6 章）重写一遍，不要求读者看过通讯录教程。
- **原理讲清楚、多配图**：每章至少 1 张 HTML 画的示意图（PNG），流程类再配 Mermaid 图。
- 每章写清：这个功能是什么、用在什么场景、**什么时候不该用** → 原理 → **接口原始格式**（地址、方法、参数表、返回示例、返回字段表、权限和限制）→ **最简 C# 代码** → 运行结果 → 拆解 → **改坏一处试试**（2–3 处，都要实测）→ **出错了怎么办**（错误码表，标明实测与否）→ 🧱 类比 → ⚠ 踩坑警告（表格，≥2 条，真实）→ 🎯 动手练习（1–2 个，带验收标准，末尾「卡住了看文末参考答案」）→ 📌 一句话总结（≤40 字）→ 下一章 → 参考答案（`---` + 注释 + 30 多个空行隔离，放文件最后）。
- **代码最简**：完整的控制台程序（顶级语句），复制就能运行。请求体用匿名对象（要按条件加字段时用 `JsonObject`），返回值用 `JsonNode` 按字段名取。**不定义 JSON 类、不做 token 缓存、不写通用封装、不用第三方企业微信 SDK**。每个程序开头自带取 access_token 的那几行。
- 综合实战（第 30、31 章）的场景是「通知表 → 发到对应的群」。

## 2. 语言和格式

- 全中文，第二人称「你」，短句。能用表格的不写大段文字。术语首次出现写「中文（English，一句解释）」。
- 读者是 20 年 C# WebForm + SQL Server 经验的开发者：不解释变量、循环、类；要讲为什么这样设计、和熟悉的做法差在哪。类比可以用 ADO.NET / SQL 正式对照，或日常生活；凑不出就直说。
- 不用营销词，不用「以此类推」「同理」「留给读者」。少用破折号串句子。
- 代码块第一行注释写文件路径，格式 `// ChNNDemo\Program.cs（第 N 步：……）`。注释解释「为什么」。命令行写明执行目录，例如 `PS D:\wecom-chat\ChNNDemo> dotnet run`。
- Mermaid：`graph TB`，最宽 2 列节点，同层并列 ≤2，标签每行 ≤20 个汉字用 `<br/>` 换行，标签里有括号、冒号等符号时用双引号包住，边标签不要用 `|`。
- 标题格式 `# 第 N 章 标题`，小节 `## N.1 …`。
- 引用官方文档写成链接并注明「内容已转述」，不要大段照抄。

## 3. 文件和命名

| 内容 | 位置 |
|---|---|
| 正文模板（写这个） | `tools/tpl/chNN-slug.md`，代码用 `{{code/chNN/目录/Program.cs}}` 注入 |
| 渲染后的正文（不要手改） | `docs/chNN-slug.md`，运行 `python3 tools/render.py chNN-slug` 生成 |
| 代码 | `code/chNN/StepN-英文名/` 和 `code/chNN/AnswerN-英文名/`，项目名统一 `ChNNDemo` |
| 配图源文件 | `tools/fig/src/chNN-MM-中文名.html`（样式用 `../common.css`） |
| 配图 | `docs/images/chNN-MM-中文名.png`；生成：`cd tools/fig && HOME=/projects/sandbox/.tools/home node shot.mjs ../../docs/images chNN` |
| 模拟接口 | `tools/mock/core.py`（示例企业数据、凭证、限制开关）、`h_01_gettoken.py`、`h_11_slow_first.py`、`h_12_rate_window.py`、`h_42_media.py`（上传临时素材）、`h_50_appchat.py`（群聊会话 4 个接口） |

读者的工作目录统一是 `D:\wecom-chat`。

章节 slug：

| 章 | slug | 章 | slug | 章 | slug |
|---|---|---|---|---|---|
| 1 | ch01-what-is-appchat | 12 | ch12-list-all-chats | 23 | ch23-send-news |
| 2 | ch02-app-and-visibility | 13 | ch13-add-members | 24 | ch24-upload-media |
| 3 | ch03-trusted-ip | 14 | ch14-remove-members | 25 | ch25-send-image |
| 4 | ch04-access-token | 15 | ch15-rename-chat | 26 | ch26-send-file |
| 5 | ch05-post-json | 16 | ch16-change-owner | 27 | ch27-send-voice-video |
| 6 | ch06-check-errcode | 17 | ch17-sync-members | 28 | ch28-send-mpnews |
| 7 | ch07-create-chat | 18 | ch18-retire-chat | 29 | ch29-send-limits |
| 8 | ch08-custom-chatid | 19 | ch19-send-text | 30 | ch30-notice-to-chats |
| 9 | ch09-save-chatid | 20 | ch20-mention | 31 | ch31-scheduled-task |
| 10 | ch10-chat-not-shown | 21 | ch21-send-markdown | | |
| 11 | ch11-get-chat | 22 | ch22-send-textcard | | |

附录：`appendix-a-api-list.md`、`appendix-b-errcodes.md`、`appendix-c-debugging.md`。

## 4. 示例企业（模拟接口里的数据，全书统一）

「示例科技有限公司」，企业 ID 写 `ww1234567890abcdef`，Secret 写 `自建应用的Secret`，自建应用名「群通知助手」，AgentId `1000002`。

| 账号 | 姓名 | 职务 | 部门 |
|---|---|---|---|
| zhangsan | 张三 | 销售经理 | 销售部 |
| lisi | 李四 | 销售员 | 销售部 |
| wangwu | 王五 | 区域经理 | 华东区 |
| zhaoliu | 赵六 | 销售员 | 华东区 |
| sunqi | 孙七 | 行政专员 | 公司根部门 |

模拟接口启动时已有的群：

| chatid | 群名 | 群主 | 成员 | 说明 |
|---|---|---|---|---|
| proj2026 | 2026年超声项目群 | zhangsan | zhangsan、lisi、wangwu | 本应用建的 |
| notice01 | 销售部通知群 | wangwu | wangwu、zhaoliu、sunqi | 本应用建的 |
| other001 | 别的应用建的群 | sunqi | sunqi、zhangsan | 别的应用建的，本应用操作时返回 86008 |

不填 chatid 建群时，模拟接口生成 `wrMockChat000001`、`wrMockChat000002`……（真实服务器生成的格式 ⚠ 未实机验证）。不指定群主时模拟接口固定选 userlist 里的第一个人，官方文档说的是随机选一人。

## 5. 实测方法

环境：`. /projects/sandbox/.tools/env.sh`（.NET 10 SDK 10.0.405，HOME 指向可写目录）。**单条命令不超过 3 分钟**，超时就换办法，不要干等。

```bash
cd /projects/sandbox/summary/企业微信群聊会话教程
tools/run.sh code/ch07/Step1-Xxx                   # 连模拟接口运行
SHOWMOCK=1 tools/run.sh code/ch07/Step1-Xxx        # 同时看模拟接口收到的请求
tools/run.sh code/ch07/Step1-Xxx bad.sed           # 改坏一处：sed 脚本改复制出来的 Program.cs
REAL=1 tools/run.sh code/ch07/Step1-Xxx            # 连真实服务器（会在 gettoken 报 40013）
```

- 成功路径用模拟接口实测，正文写「模拟接口实测」，并注明「⚠ 真实企业的成功输出未实机验证」。
- **真实服务器的报错要实测**：用 curl 带假 token 调本章接口，得到 40014；不带 access_token 得到 41001。正文标「✅ 真实服务器」。注意：带假 token 时，`appchat/` 下拼错的接口名也返回 40014，不返回 404。
- 86xxx 等需要真实企业才会出现的错误码，标「⚠ 未实测」，并写明取自全局错误码文档。
- VS 2026、企业微信管理后台、手机客户端的界面操作沙箱里做不了：写清菜单路径，标「⚠ 未实机验证」。界面不能截图，可以用 HTML 画**示意图**，图下写明「示意图，实际界面以企业微信为准」。

## 6. 官方文档编号

gettoken 91039、全局错误码 90313、频率限制 90312；创建群聊会话 90245、修改群聊会话 98913、获取群聊会话 98914、应用推送消息（appchat/send）90248、上传临时素材 90253。

取正文的办法（网页是动态的）：`cd /tmp && python3 <教程目录>/tools/doc.py 90245`，结果在当前目录的 `d90245.txt`。文档里没写清楚的事情不要编，写「⚠ 未核实」。
