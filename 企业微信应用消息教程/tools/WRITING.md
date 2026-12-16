# 写作与实测说明（写每一章前先读完）

本文件给编写本教程的人（包括 AI）看，读者不需要读。写法沿用《企业微信群聊会话教程》（分支 `docs/wecom-appchat-tutorial`，本机副本 `/projects/sandbox/ref-appchat/企业微信群聊会话教程/`），结构、深度、语气照它的第 1、7、19 章来。那本书讲的是 `appchat/*`（群聊），本书讲 `message/send`（应用消息，不建群），**不要照抄它的接口细节**，只学写法。

每章的小节计划在 `详细目录.md`，写之前先读对应章节；按实测结果可以调整小节，但不要删掉计划里的功能点。

## 1. 用户的要求（必须做到）

- **一章只讲一个功能点**。新概念 ≤ 3 个，单章可以超过 400 行（内容讲清楚优先），一般 450–750 行。
- **本书可以单独阅读**：原理和准备（第 1–7 章）重写，不要求读者看过别的企业微信教程。
- **原理讲清楚、多配图**：每章至少 2 张 HTML 画的示意图（PNG），流程类再配 Mermaid 图。
- **重点讲清可见范围**：谁能收到消息由应用的可见范围决定，第 3 章讲透，后面各章遇到「没收到」时都回到这一点。
- 每章写清：这个功能是什么、用在什么场景、**什么时候不该用** → 原理 → **接口原始格式**（地址、方法、参数表、请求示例、返回示例、返回字段表、限制）→ **最简 C# 代码** → 运行结果 → 拆解 → **改坏一处试试**（2–3 处，都要实测）→ **出错了怎么办**（错误码表，标明实测与否）→ 🧱 类比 → ⚠ 踩坑警告（表格，≥2 条，真实）→ 🎯 动手练习（1–2 个，带验收标准，末尾「卡住了看文末参考答案」）→ 📌 一句话总结（≤40 字）→ 下一章 → 参考答案（`---` + `<!-- 以下是参考答案，先自己动手 -->` + 30 多个空行隔离，放文件最后）。
- **代码最简**：完整的控制台程序（顶级语句），复制就能运行。请求体用匿名对象（要按条件加字段时用 `JsonObject`），返回值用 `JsonNode` 按字段名取。**不定义 JSON 类、不做 token 缓存、不写通用封装、不用第三方企业微信 SDK**。每个程序开头自带取 access_token 的那几行。
- 回调相关内容（接收用户回复、按钮交互/投票/多项选择卡片、更新模板卡片、小程序通知）**正文不讲**，只在附录 D 简介；正文遇到时写一句「需要回调地址，见附录 D」。
- 综合实战（第 30–32 章）的场景是「通知表 → 按人或部门发送 → 发送记录」。

## 2. 语言和格式

- 全中文，第二人称「你」，短句。能用表格的不写大段文字。术语首次出现写「中文（English，一句解释）」。
- 读者是 20 年 C# WebForm + SQL Server 经验的开发者，55 岁，企业微信接口是新学的：不解释变量、循环、类；要讲为什么这样设计、和熟悉的做法差在哪。类比可以用 ADO.NET / SQL 正式对照，或日常生活（例如公司前台代收快递、内部通知栏）；凑不出就直说。
- 不用营销词（强大、优雅、轻松、赋能），不用「以此类推」「同理」「留给读者」。少用破折号串句子。不要空洞小结。
- 代码块第一行注释写文件路径，格式 `// Ch08Demo\Program.cs（第 1 步：……）`。注释解释「为什么」。命令行写明执行目录，例如 `PS D:\wecom-msg\Ch08Demo> dotnet run`。
- Mermaid：`graph TB`，最宽 2 列节点，同层并列 ≤2，标签每行 ≤20 个汉字用 `<br/>` 换行，标签里有括号、冒号、引号等符号时用双引号包住整段标签，边标签不要用 `|` 字符，不用带 direction 的 subgraph。
- 标题格式 `# 第 N 章 标题`（标题和 README 目录一致），小节 `## N.1 …`。开头紧跟一行 `> 返回 [目录](../README.md)`。
- 引用官方文档写成链接并注明「内容已转述」，不要大段照抄（连续不超过 30 个字）。
- 「开始之前」写清：需要先完成哪几章、需要准备什么（后台设置、上一章的项目）；「下一章」写一两句并链接到下一章文件。

## 3. 文件和命名

| 内容 | 位置 |
|---|---|
| 正文模板（写这个） | `tools/tpl/chNN-slug.md`，代码用 `{{code/chNN/目录/Program.cs}}` 注入 |
| 渲染后的正文（不要手改） | `docs/chNN-slug.md`，运行 `python3 tools/render.py chNN-slug` 生成 |
| 代码 | `code/chNN/StepN-英文名/` 和 `code/chNN/AnswerN-英文名/`，项目名统一 `ChNNDemo`（`ChNNDemo.csproj` + `Program.cs`） |
| 改坏一处用的 sed 脚本 | `code/chNN/bad/N-说明.sed`（只用于实测，正文里展示改坏后的那一行） |
| SQL 脚本 | `code/chNN/sql/NN-说明.sql` |
| 配图源文件 | `tools/fig/src/chNN-MM-中文名.html`（`<link rel="stylesheet" href="../common.css">`，内容放在 `<div class="fig">` 里） |
| 配图 | `docs/images/chNN-MM-中文名.png`；生成：`cd tools/fig && HOME=/projects/sandbox/.tools/home node shot.mjs ../../docs/images chNN-` |
| 模拟接口 | `tools/mock/core.py`（示例企业数据、gettoken）、`h_50_message.py`（message/send、message/recall）、`h_42_media.py`（上传临时素材），其他 `h_*.py` 是按环境变量启用的演示开关 |

图里不要用 emoji 和 ✔✘，用 √ ×。中文字体 Noto Sans SC 在 `/projects/sandbox/.tools/home/.fonts`。界面（管理后台、手机客户端、VS 2026）不能截图，用 HTML 画**示意图**，图下写「示意图，实际界面以企业微信为准」。

`ChNNDemo.csproj` 统一写法（用到数据库的章节另加两个 PackageReference，见第 8 节）：

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>

</Project>
```

读者的工作目录统一是 `D:\wecom-msg`，每章项目 `D:\wecom-msg\ChNNDemo`。

章节文件名（slug，互相链接时用 `chNN-slug.md`）：

| 章 | slug | 章 | slug | 章 | slug |
|---|---|---|---|---|---|
| 1 | ch01-what-is-app-message | 12 | ch12-send-to-all | 23 | ch23-send-mpnews |
| 2 | ch02-create-app | 13 | ch13-invalid-receivers | 24 | ch24-card-text-notice |
| 3 | ch03-visibility | 14 | ch14-receivers-from-db | 25 | ch25-card-news-notice |
| 4 | ch04-trusted-ip | 15 | ch15-send-text | 26 | ch26-duplicate-check |
| 5 | ch05-access-token | 16 | ch16-send-markdown | 27 | ch27-id-trans |
| 6 | ch06-post-json | 17 | ch17-send-textcard | 28 | ch28-recall |
| 7 | ch07-check-result | 18 | ch18-send-news | 29 | ch29-send-limits |
| 8 | ch08-send-to-one | 19 | ch19-upload-media | 30 | ch30-notice-to-users |
| 9 | ch09-send-to-many | 20 | ch20-send-image | 31 | ch31-retry-and-recall |
| 10 | ch10-send-to-party | 21 | ch21-send-file | 32 | ch32-scheduled-task |
| 11 | ch11-send-to-tag | 22 | ch22-send-voice-video | | |

附录：`appendix-a-api-list.md`、`appendix-b-errcodes.md`、`appendix-c-debugging.md`、`appendix-d-callback.md`。

## 4. 示例企业（模拟接口里的数据，全书统一）

「示例科技有限公司」，企业 ID 写 `ww1234567890abcdef`，Secret 写 `通知助手的Secret`，自建应用名「通知助手」，AgentId `1000002`（另有一个别的应用 1000003，只用来演示 agentid 填错）。

| 部门 ID | 部门 | 上级 |
|---|---|---|
| 1 | 示例科技有限公司（根部门） | 无 |
| 2 | 销售部 | 1 |
| 3 | 华东区 | 2（销售部的下级部门） |

| 账号 | 姓名 | 职务 | 部门 | 在可见范围内吗（默认） |
|---|---|---|---|---|
| zhangsan | 张三 | 销售经理 | 销售部 | 是 |
| lisi | 李四 | 销售员 | 销售部 | 是 |
| wangwu | 王五 | 区域经理 | 华东区 | 是 |
| zhaoliu | 赵六 | 销售员 | 华东区 | 是 |
| sunqi | 孙七 | 行政专员 | 根部门 | **否** |

| 标签 ID | 标签 | 成员 |
|---|---|---|
| 1 | 值班人员 | lisi、zhaoliu |
| 2 | 管理层 | zhangsan、wangwu、sunqi |

「通知助手」的可见范围默认是**销售部（含华东区）**，所以孙七收不到，用来演示 invaliduser。

## 5. 模拟接口的规则（tools/mock/h_50_message.py 开头有完整说明，先读它）

- 返回格式按官方文档。成功时总是带 `invaliduser`、`invalidparty`、`invalidtag`、`unlicenseduser`（空字符串）和 `msgid`。⚠ 真实服务器成功时这几个字段是否总出现未实测，所以**代码里一律按「字段不存在和空字符串一样」处理**：`$"{result["invaliduser"]}"`（null 插值得到空字符串）。
- 模拟接口日志（`SHOWMOCK=1`）里，每次投递打印一行 `[收到] zhangsan 张三  text  内容摘要`，还有 `[丢弃]`、`[不重复投递]`、`[撤回]`、`[截断]`。正文里可以贴这些行来说明「谁收到了」，并写明这是模拟接口的日志，真实企业里要在手机上看（⚠ 未实机验证）。
- 环境变量开关：`MOCK_VISIBLE`（可见范围，如 `party=1`、`party=3;user=sunqi`、`tag=1`）、`MOCK_UNLICENSED=zhaoliu`、`MOCK_RECALL_EXPIRED=1`、`MOCK_PER_MINUTE`、`MOCK_PER_HOUR`、`MOCK_BLOCK_IP=1`（60020）、`MOCK_TOKEN_TTL`、`MOCK_DELAY`、`MOCK_SLOW_FIRST`/`MOCK_SLOW_SECONDS`、`MOCK_RATE_LIMIT`（45009）。
- 标「⚠」的规则（例如发给部门包含下级部门、接收人全空返回 82001、撤回不存在的 msgid 返回 40035）是模拟接口自己定的，正文用到时要写明「官方文档没写，模拟接口按 X 处理，⚠ 真实服务器未实测」。
- **不要改已有的 mock 文件**（几个人同时在写，会冲突）。需要新的演示开关时，新建 `tools/mock/h_6N_说明.py`（N 用你负责的章号，例如 `h_61_xxx.py`），只在你自己定的环境变量存在时才生效，写法参考 `h_03_trusted_ip.py`。发现 h_50 有错时，在最终报告里写出来。

## 6. 实测方法

环境：`. /projects/sandbox/.tools/env.sh`（.NET 10 SDK 10.0.405，HOME 指向可写目录）。**单条命令不超过 3 分钟**（工具 timeout ≤ 170000 ms），超时就换办法，不要干等、不要重复跑同样的命令。

```bash
cd <你的工作目录>/企业微信应用消息教程
tools/run.sh code/ch08/Step1-SendToOne                    # 连模拟接口运行
SHOWMOCK=1 tools/run.sh code/ch08/Step1-SendToOne         # 同时看模拟接口收到的请求和投递日志
tools/run.sh code/ch08/Step1-SendToOne code/ch08/bad/1-no-agentid.sed   # 改坏一处
MOCK_VISIBLE=party=1 tools/run.sh code/ch03/...           # 换可见范围
REAL=1 tools/run.sh code/ch08/Step1-SendToOne             # 连真实服务器（会在 gettoken 报 40013）
```

**`/tmp` 在两次工具调用之间不保留**：要留到下一步的文件放在你的工作目录或 `/projects/sandbox/.tools/work/` 下。

同时有几个人在跑时，用 `PORT=180NN`（NN 用你负责的第一个章号）避免端口冲突。

- 成功路径用模拟接口实测，正文写「模拟接口实测」，并注明「⚠ 真实企业的成功输出未实机验证」。
- **真实服务器的报错要实测**：用 curl 带假 token 调本章接口，得到 40014；不带 access_token 得到 41001。正文标「✅ 真实服务器」。已实测（2026-12-16）：`message/send?access_token=FAKE` → 40014；`message/send` 不带 token → 41001；`message/recall?access_token=FAKE` → 40014；拼错的 `message/sendd?access_token=FAKE` 也返回 40014（不是 404）；`http://` 返回 301 跳到 https；gettoken 假 corpid → 40013。
- 需要真实企业才会出现的错误码，标「⚠ 未实测」，并写明取自全局错误码文档。
- VS 2026、企业微信管理后台、手机客户端、Windows 任务计划程序的界面操作沙箱里做不了：写清菜单路径，标「⚠ 未实机验证」。
- 正文贴的输出必须是实测输出（可以删掉无关行，但不能改内容）。

## 7. 官方文档编号

gettoken 91039、全局错误码 90313、频率限制 90312、发送应用消息 90236、撤回应用消息 94867、上传临时素材 90253、更新模板卡片 94888、接收消息与事件 90238（附录 D）。

文档正文已经下载到 `/projects/sandbox/.tools/docs/dNNNNN.txt`（90236、90253、90312、90313、91039、94867）。要别的文档：`cd /projects/sandbox/.tools/docs && python3 doc.py 编号`。文档里没写清楚的事情不要编，写「⚠ 未核实」。

## 8. 代码骨架

第 5–7 章逐步讲出这些行；第 8 章起每个程序都用这个骨架开头，注释写「第 5 章讲过」「第 7 章讲过」：

```csharp
// Ch08Demo\Program.cs（第 1 步：给张三发一条文本消息）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ② 发消息
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = "zhangsan",
    msgtype = "text",
    agentid = agentId,
    text = new { content = "你的报销单已审批通过。" },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ③ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
```

- **请求体一律用 `json` 设置发送**（`PostAsJsonAsync(地址, 匿名对象, json)`）。原因：`System.Text.Json` 默认把中文和 `<`、`>`、`&`、`'` 转成 `\uXXXX`，企业微信全局错误码 40033 是「不合法的请求字符，不能包含 \uxxxx 格式的字符」，真实服务器是否接受转义写法无法用假 token 验证；原样发送没有这个风险。
- `JsonSerializerOptions.Web` 会把属性名转成小驼峰（camelCase），所以匿名对象属性名直接写成接口字段名（全小写、带下划线的照写，例如 `enable_duplicate_check`、`card_type`），转换后不变。
- 输出含中文的 JSON 时用 `ToJsonString(json)`，否则中文会显示成 `\uXXXX`。
- 用到数据库的章节：NuGet 包 `Microsoft.Data.SqlClient` 7.1.1，同时显式引用 `System.Security.Cryptography.Pkcs` 10.0.16（消除 NU1903 漏洞警告）；连接串 `Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;`（第 14 章同时讲 SQL 登录写法 `User Id=wecom;Password=…`）；ADO.NET 写法和读者在 WebForm 里用的一样：`SqlConnection` + 参数化 `SqlCommand`。

```xml
  <ItemGroup>
    <PackageReference Include="Microsoft.Data.SqlClient" Version="7.1.1" />
    <PackageReference Include="System.Security.Cryptography.Pkcs" Version="10.0.16" />
  </ItemGroup>
```

## 9. 数据库章节的实测

沙箱里有 SQL Server 2022（`/projects/sandbox/.tools/mssql`，bwrap 运行，每次启动约 6 秒）。用 `tools/dbrun.sh`：

```bash
SQL="code/ch14/sql/01-create-employee.sql" AFTER="SELECT * FROM dbo.Employee" PORT=18014 tools/dbrun.sh code/ch14/Step1-Xxx
DBONLY=1 SQL="…" AFTER="…" tools/dbrun.sh       # 只执行脚本和查询
```

它会重建 `WeComDemo` 库、执行建表脚本、把程序里的连接串换成沙箱的 SQL 登录、运行程序，再执行 AFTER 查询。同一时间只有一个 SQL Server，dbrun.sh 用 flock 排队。正文里给出完整脚本，并说明在 SSMS 里怎样执行（⚠ SSMS 界面未实机验证）。

全书表结构（以首次建表的章为准，后面的章沿用，不要改列名）：

| 表 | 建表章 | 列 |
|---|---|---|
| `dbo.Employee` | 14 | `UserId varchar(64) 主键`、`EmpName nvarchar(50)`、`DeptName nvarchar(50)`、`IsActive bit`、`Remark nvarchar(200) NULL` |
| `dbo.MessageLog` | 28 | `LogId int IDENTITY 主键`、`MsgId varchar(128)`、`ToUser varchar(max)`、`MsgType varchar(32)`、`Summary nvarchar(200)`、`SendTime datetime2 默认 SYSDATETIME()`、`Recalled bit 默认 0` |
| `dbo.Notice` | 30 | `NoticeId int IDENTITY 主键`、`Title nvarchar(100)`、`Content nvarchar(1000)`、`ToUser varchar(max) NULL`、`ToParty varchar(500) NULL`、`Status tinyint 默认 0`（0 待发送、1 已发送、2 发送失败、3 已撤回）、`CreateTime datetime2 默认 SYSDATETIME()` |
| `dbo.NoticeSendLog` | 30 | `LogId int IDENTITY 主键`、`NoticeId int`、`SendTime datetime2 默认 SYSDATETIME()`、`ErrCode int`、`ErrMsg nvarchar(500)`、`MsgId varchar(128) NULL`、`InvalidUser varchar(max) NULL`、`InvalidParty varchar(500) NULL`、`InvalidTag varchar(500) NULL`、`UnlicensedUser varchar(max) NULL` |

## 10. 交付前自查

- [ ] 骨架顺序完整，标题、开头返回链接、开始之前、下一章链接正确
- [ ] 每个代码块都来自 `code/`（用 `{{code/...}}` 注入），渲染后的 docs 与 code 逐字一致；每个项目都用 run.sh 实测过
- [ ] 正文贴的输出都是实测输出；未实测的地方都标了 ⚠
- [ ] 改坏一处 2–3 处、踩坑 ≥2 条、练习 1–2 个，参考答案的代码也实测过
- [ ] 配图 ≥2 张，PNG 已生成并在正文里用 `![说明](images/xxx.png)` 引用，图下有一句说明
- [ ] Mermaid 符合第 2 节规则
- [ ] 一句话总结 ≤ 40 字
