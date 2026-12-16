# 第 31 章 用任务计划程序定时发送

## 这一章解决什么问题

第 30 章的发送程序要有人在 VS 里按 F5，或在命令行里 `dotnet run`，它才会发一次。业务系统随时都在往通知表里写通知，不可能有人守在电脑前每 5 分钟运行一次。

这一章让 Windows 自己定时运行它：

1. 把程序发布（publish）成一个 exe，放到服务器上的固定文件夹；
2. 企业 ID、Secret、连接串从代码里挪到配置文件 `appsettings.json`，改配置不用重新编译；
3. 用 Windows 的「任务计划程序」每 5 分钟运行一次 exe，不管有没有人登录；
4. 没人看控制台了，运行结果写进日志文件，再用退出码告诉任务计划程序这次是成功还是失败。

这是本书的最后一章。学完以后，「业务系统写一行通知，几分钟后群里收到消息」这件事就完整地跑起来了。

## 开始之前

- 前面几章你已经会了：
  - 第 30 章：从 `dbo.Notice` 读通知，发到对应的群，写 `dbo.NoticeSendLog`，失败的下次重发；
  - 第 2 章 2.6 节：Secret 怎样保管，泄露了怎样重置；
  - 第 14 章：程序里有 `Console.ReadLine()` 确认的，定时运行时没人按键，要改成别的保护办法。本章的发送程序不需要确认。
- 需要的环境：Windows 10/11 或 Windows Server + .NET 10 SDK（开发用）+ SQL Server。运行 exe 的电脑上要装 .NET 10 运行时（31.2 节）。
- 测试数据：沿用第 30 章的 `code/ch30/sql/01-create-tables.sql` 和 `02-test-data.sql`。
- 本章预计用时：1.5 小时。

本章的新概念有三个：**发布控制台程序**、**Windows 任务计划程序**、**退出码**。

---

## 31.1 为什么要定时运行

![任务计划程序每 5 分钟运行一次发送程序](images/ch31-01-定时运行的全过程.png)

第 30 章说过，业务系统只写表，发送由另一个程序完成。这个程序怎样「一直在」，有三种做法：

| 做法 | 是什么 | 适合 | 本书选不选 |
|---|---|---|---|
| 任务计划程序 + 控制台程序 | Windows 自带的定时器，到点启动 exe，exe 发完就退出 | 几分钟一次、每次几秒钟的活 | **选**：程序最简单，和第 30 章的代码几乎一样 |
| Windows 服务 | 开机就启动、一直在后台运行的程序，自己在循环里 `Task.Delay` | 要秒级响应 | 不选：要学服务的安装、启动、停止，出了问题更难查 |
| SQL Server 代理作业 | SQL Server 自带的定时作业 | 纯 SQL 的活 | 不选：发消息要调 HTTP 接口，SQL 里不好写；Express 版没有代理 |

你在 WebForm 项目里可能用过「每天凌晨跑一次的对账程序」，一般也是任务计划程序 + 控制台程序。这里是同一个做法，只是间隔短一些。

**每次运行都是全新的进程**：读配置、取 token、处理完待发通知、退出。上一次运行的变量、token 都不会留到下一次，所以「失败的下次重发」必须靠数据库里的状态（第 30 章），不能靠内存。

**什么时候不该用**：

| 情况 | 更合适的做法 |
|---|---|
| 通知必须在几秒内送到 | 任务计划程序最短间隔 1 分钟（⚠ 未实机验证），做不到秒级。改成 Windows 服务，或者业务系统直接调接口 |
| 程序要接收企业微信推过来的消息（回调） | 那要一个一直在线的网站，不是定时程序，本书不涉及 |
| 公司的服务器都是 Linux | 用 cron 或 systemd timer，程序本身不用改（本章就是在 Linux 沙箱里实测的） |

## 31.2 第 1 步：发布成 exe

### 先把配置挪出代码

第 30 章的程序把企业 ID、Secret、连接串写在 `Program.cs` 里。放到服务器上定时运行之前，要先把它们挪出去。原因有三个，最重要的是第一个：

| 写在代码里的问题 | 说明 |
|---|---|
| **Secret 会跟着代码到处走** | 代码要提交到 Git、发给同事、拷到别的电脑上。Secret 就是这个应用的密码：拿到企业 ID 和 Secret 的人，可以用「群通知助手」的名义往本应用建的所有群里发任何消息，还能查群成员（第 2 章 2.6 节） |
| 编译后也能看到 | 字符串原样存在 `Ch31Demo.dll` 里，用反编译工具（例如 ILSpy）打开就能看到 |
| 改一个配置要重新编译、重新发布 | 换测试库、Secret 重置以后，都要改代码 |

挪到哪里，常见的有两种：

| 放在哪里 | 怎么读 | 优点 | 缺点 |
|---|---|---|---|
| **appsettings.json**（exe 旁边的配置文件） | `File.ReadAllText` + `JsonNode.Parse`，和读接口返回的 JSON 一样 | 打开文件就能看到、能改；跟着 exe 一起拷贝；一个文件管全部配置 | Secret 是明文，要靠文件夹权限保护；不能提交到 Git |
| 环境变量 | `Environment.GetEnvironmentVariable("WECOM_SECRET")` | 不在任何文件里，不会被误提交到 Git | 要在「系统属性 → 高级 → 环境变量」里设（⚠ 未实机验证）；任务用别的账号运行时，要设在那个账号或系统级别；改了以后什么时候对任务生效不直观（⚠ 未核实）；出问题时不好查当时的值 |

本书选 **appsettings.json**：最简单，和 WebForm 的 `web.config` 是同一个思路。你在 WebForm 里把连接串放在 `web.config` 的 `<connectionStrings>` 里，这里放在 `appsettings.json` 里。

Secret 用明文放在文件里，安全靠这几条：

| 做法 | 说明 |
|---|---|
| 不提交到 Git | 在 `.gitignore` 里加一行 `appsettings.json`，另外提交一个把 Secret 换成占位文字的 `appsettings.example.json` 给同事参考 |
| 文件夹设权限 | 在 `D:\wecom-chat\publish\Ch31Demo` 文件夹的「属性 → 安全」里，只留管理员和运行任务的账号（⚠ 未实机验证） |
| 怀疑泄露就重置 | 在管理后台重置 Secret（第 2 章 2.6 节），改 appsettings.json，不用重新发布 |

.NET 的 `Microsoft.Extensions.Configuration` 也能读 appsettings.json，还能自动叠加环境变量。它要多装几个 NuGet 包，学的东西也多，本书用 `JsonNode` 自己读，几行就够了。

### 项目文件

项目还是用第 30 章的写法建（`dotnet new console -n Ch31Demo`，加两个 NuGet 包），然后在项目文件夹里新建 `appsettings.json`：

```json
{
  "CorpId": "ww1234567890abcdef",
  "Secret": "自建应用的Secret",
  "ConnectionString": "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;",
  "MaxRetry": 3
}
```

再打开 `Ch31Demo.csproj`，加上中间那段 `<None Update=...>`，让编译和发布时把 appsettings.json 复制到 exe 旁边：

```xml
﻿<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.Data.SqlClient" Version="7.1.1" />
    <PackageReference Include="System.Security.Cryptography.Pkcs" Version="10.0.16" />
  </ItemGroup>

  <ItemGroup>
    <!-- 编译和发布时把 appsettings.json 复制到 exe 旁边 -->
    <None Update="appsettings.json" CopyToOutputDirectory="PreserveNewest" />
  </ItemGroup>

</Project>
```

在 VS 2026 里也可以这样设：在「解决方案资源管理器」里选中 appsettings.json，在「属性」窗口里把「复制到输出目录」改成「如果较新则复制」（⚠ VS 界面未实机验证）。效果一样，VS 会把这段写进 csproj。

### 代码

发送的部分和第 30 章第 3 步一样。改了三处：配置从 appsettings.json 读；输出同时写进日志文件；最后用 `return` 返回退出码。日志和退出码在 31.4 节细讲。

```csharp
// Ch31Demo\Program.cs（第 1 步：给任务计划程序运行的版本：配置文件、日志文件、退出码）
// 发送逻辑和第 30 章第 3 步一样，改了三处：
//   ① 企业 ID、Secret、连接串从 appsettings.json 读，不写在代码里
//   ② 输出同时写进 logs\send-日期.log，没人看控制台时也能查
//   ③ 用 return 返回退出码：0 正常，1 有通知发送失败，2 取不到 access_token
using System.Data;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

// ① 读配置。相对路径：在「当前目录」里找，所以任务计划程序必须设好「起始于」（31.3 节）
var config = JsonNode.Parse(File.ReadAllText("appsettings.json"))!;
string corpId = (string)config["CorpId"]!;
string secret = (string)config["Secret"]!;
string connStr = (string)config["ConnectionString"]!;
int maxRetry = (int)config["MaxRetry"]!;

// ② 日志：每天一个文件，追加写。同样是相对路径，写在当前目录下的 logs 文件夹
Directory.CreateDirectory("logs");
string logFile = Path.Combine("logs", $"send-{DateTime.Now:yyyyMMdd}.log");
void Log(string text)
{
    string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {text}";
    Console.WriteLine(line);
    File.AppendAllText(logFile, line + Environment.NewLine);
}

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// 取 access_token（第 4 章讲过）。失败时返回退出码 2
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Log("取 access_token 失败：" + tokenJson.ToJsonString()); return 2; }
string token = (string)tokenJson["access_token"]!;

using var conn = new SqlConnection(connStr);
conn.Open();

// 下面到循环结束，和第 30 章第 3 步相同，Console.WriteLine 换成了 Log
var notices = new DataTable();
new SqlDataAdapter(
    "SELECT NoticeId, Purpose, MsgType, Title, Content, RetryCount FROM dbo.Notice WHERE Status = 'pending' ORDER BY NoticeId",
    conn).Fill(notices);
Log($"开始运行，待发通知 {notices.Rows.Count} 条");

int ok = 0, fail = 0;
foreach (DataRow n in notices.Rows)
{
    int noticeId = (int)n["NoticeId"];
    string msgType = (string)n["MsgType"];

    var find = new SqlCommand(
        "SELECT TOP 1 ChatId FROM dbo.WeComAppChat WHERE Purpose = @Purpose AND IsActive = 1", conn);
    find.Parameters.Add("@Purpose", SqlDbType.NVarChar, 100).Value = n["Purpose"];
    var chatId = find.ExecuteScalar() as string;

    int errcode;
    string errmsg;
    bool stop = false;
    if (chatId == null)
    {
        errcode = -1;
        errmsg = $"没有可用的群（用途：{n["Purpose"]}）";
    }
    else
    {
        string content = msgType == "markdown"
            ? $"## {n["Title"]}\n{n["Content"]}"
            : $"【{n["Title"]}】\n{n["Content"]}";
        var body = new JsonObject
        {
            ["chatid"] = chatId,
            ["msgtype"] = msgType,
            [msgType] = new JsonObject { ["content"] = content },
        };
        try
        {
            var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", body, json);
            var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
            errcode = (int)result!["errcode"]!;
            errmsg = (string)result["errmsg"]!;
        }
        catch (HttpRequestException ex)
        {
            errcode = -1;
            errmsg = "网络错误：" + ex.Message;
            stop = true;
        }
        if (errcode == 45009) stop = true;
    }

    var log = new SqlCommand(
        "INSERT INTO dbo.NoticeSendLog (NoticeId, ChatId, ErrCode, ErrMsg) VALUES (@NoticeId, @ChatId, @ErrCode, @ErrMsg)", conn);
    log.Parameters.Add("@NoticeId", SqlDbType.Int).Value = noticeId;
    log.Parameters.Add("@ChatId", SqlDbType.VarChar, 32).Value = (object?)chatId ?? DBNull.Value;
    log.Parameters.Add("@ErrCode", SqlDbType.Int).Value = errcode;
    log.Parameters.Add("@ErrMsg", SqlDbType.NVarChar, 500).Value = errmsg;
    log.ExecuteNonQuery();

    var update = new SqlCommand(errcode == 0
        ? "UPDATE dbo.Notice SET Status = 'sent', SendTime = SYSDATETIME() WHERE NoticeId = @NoticeId"
        : """
          UPDATE dbo.Notice
          SET RetryCount = RetryCount + 1,
              Status = CASE WHEN RetryCount + 1 >= @MaxRetry THEN 'failed' ELSE 'pending' END
          WHERE NoticeId = @NoticeId
          """, conn);
    update.Parameters.Add("@NoticeId", SqlDbType.Int).Value = noticeId;
    update.Parameters.Add("@MaxRetry", SqlDbType.Int).Value = maxRetry;
    update.ExecuteNonQuery();

    if (errcode == 0)
    {
        ok++;
        Log($"  通知 {noticeId} → {chatId}：成功");
    }
    else
    {
        fail++;
        int times = (int)n["RetryCount"] + 1;
        Log($"  通知 {noticeId} → {chatId ?? "(无)"}：失败 {errcode} {errmsg}，第 {times} 次{(times >= maxRetry ? "，不再重发" : "，下次重发")}");
    }

    if (stop) { Log("  剩下的通知下次再发"); break; }
    if (chatId != null) await Task.Delay(600);
}

// ③ 退出码：任务计划程序的「上次运行结果」显示的就是它
Log($"运行结束，成功 {ok} 条，失败 {fail} 条");
return fail == 0 ? 0 : 1;
```

### 先用 dotnet run 试一次（模拟接口实测）

运行前在 SSMS 里重新执行第 30 章的 `01-create-tables.sql` 和 `02-test-data.sql`，让通知回到初始状态，结果才和下面一样。

```
PS D:\wecom-chat\Ch31Demo> dotnet run
2026-12-16 22:13:15 开始运行，待发通知 6 条
2026-12-16 22:13:15   通知 1 → notice01：成功
2026-12-16 22:13:16   通知 2 → proj2026：成功
2026-12-16 22:13:17   通知 3 → (无)：失败 -1 没有可用的群（用途：2025项目），第 1 次，下次重发
2026-12-16 22:13:17   通知 4 → (无)：失败 -1 没有可用的群（用途：财务部通知），第 1 次，下次重发
2026-12-16 22:13:17   通知 5 → other001：失败 86008 not allowed to operate chat created by other app, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=86008，第 1 次，下次重发
2026-12-16 22:13:17   通知 6 → other001：失败 86008 not allowed to operate chat created by other app, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=86008，第 3 次，不再重发
2026-12-16 22:13:18 运行结束，成功 2 条，失败 4 条
```

结果和第 30 章第 3 步的第 1 次运行相同。和第 30 章相比，日志里多了 errmsg 原文：定时运行时没人看控制台，出了错只能靠日志查原因，所以要记全。`dotnet run` 时当前目录是项目文件夹，所以读的是项目文件夹里的 appsettings.json。

### 发布

**白话定义**：发布（publish）是把程序和它需要的所有 dll 整理到一个文件夹里，拷到别的电脑上就能运行。`dotnet run` 是开发时用的：每次都先编译，还要有源代码和 SDK。服务器上只放发布出来的文件。

```
PS D:\wecom-chat\Ch31Demo> dotnet publish -c Release -r win-x64 --self-contained false -o D:\wecom-chat\publish\Ch31Demo
```

| 参数 | 意思 |
|---|---|
| `-c Release` | 用 Release 配置编译（优化过，不带调试检查）。.NET 8 起 `dotnet publish` 默认就是 Release（沙箱里不写 `-c` 实测，输出在 `bin/Release` 下），写出来更清楚 |
| `-r win-x64` | 目标是 64 位 Windows。会生成 `Ch31Demo.exe`，并且把 SqlClient 需要的 Windows 版本地 dll 放进来 |
| `--self-contained false` | 不把 .NET 运行时打包进去。运行的电脑上要装 .NET 10 运行时 |
| `-o 文件夹` | 输出到哪里。不写的话在 `bin\Release\net10.0\win-x64\publish\` 下面 |

发布出来的文件（在沙箱里用 .NET 10 SDK 10.0.405 交叉编译 win-x64 实测，共 44 项、7.3 MB）：

```
appsettings.json                    ← 配置文件（csproj 里设了复制）
Ch31Demo.exe                        ← 任务计划程序要运行的就是它
Ch31Demo.dll                        ← 你的代码编译成的程序集，exe 启动后加载它
Ch31Demo.deps.json                  ← 依赖了哪些 dll
Ch31Demo.runtimeconfig.json         ← 要用哪个版本的 .NET 运行时
Ch31Demo.pdb                        ← 调试符号，出异常时显示行号
Microsoft.Data.SqlClient.dll        ← 下面这些都是 SqlClient 和它依赖的包
Microsoft.Data.SqlClient.SNI.dll
Microsoft.Data.SqlClient.Extensions.Abstractions.dll
Microsoft.Data.SqlClient.Internal.Logging.dll
Microsoft.Bcl.Cryptography.dll
Microsoft.Extensions.Caching.Abstractions.dll
Microsoft.Extensions.Caching.Memory.dll
Microsoft.Extensions.DependencyInjection.Abstractions.dll
Microsoft.Extensions.Logging.Abstractions.dll
Microsoft.Extensions.Options.dll
Microsoft.Extensions.Primitives.dll
Microsoft.IdentityModel.Abstractions.dll
Microsoft.IdentityModel.JsonWebTokens.dll
Microsoft.IdentityModel.Logging.dll
Microsoft.IdentityModel.Protocols.dll
Microsoft.IdentityModel.Protocols.OpenIdConnect.dll
Microsoft.IdentityModel.Tokens.dll
Microsoft.SqlServer.Server.dll
System.Configuration.ConfigurationManager.dll
System.Diagnostics.EventLog.dll
System.Diagnostics.EventLog.Messages.dll
System.IdentityModel.Tokens.Jwt.dll
System.Security.Cryptography.Pkcs.dll
System.Security.Cryptography.ProtectedData.dll
System.Threading.RateLimiting.dll
cs\ de\ es\ fr\ it\ ja\ ko\ pl\ pt-BR\ ru\ tr\ zh-Hans\ zh-Hant\   ← SqlClient 各种语言的错误信息
```

一个控制台程序带出 40 多个文件，几乎都来自 `Microsoft.Data.SqlClient`。**整个文件夹一起拷**，少一个 dll 程序就会在用到它时报错。

| 两种发布方式 | 命令 | 实测大小 | 运行的电脑要装什么 |
|---|---|---|---|
| 依赖框架（本书用） | `--self-contained false` | 44 项，7.3 MB | .NET 10 运行时（Microsoft 官网下载「.NET Runtime 10.0」，⚠ 安装步骤未实机验证） |
| 独立部署 | `--self-contained true` | 231 项，85 MB | 什么都不用装 |

服务器上能装运行时就用第一种，文件少，.NET 出安全补丁时 Windows Update 或重装运行时就能更新（⚠ 运行时的更新方式未实机验证）。

### 运行发布出来的 exe

先在 SSMS 里再执行一次那两个脚本（上面的 `dotnet run` 已经把通知 1、2 发掉了），然后：

```
PS D:\wecom-chat> cd D:\wecom-chat\publish\Ch31Demo
PS D:\wecom-chat\publish\Ch31Demo> .\Ch31Demo.exe
PS D:\wecom-chat\publish\Ch31Demo> $LASTEXITCODE
```

`$LASTEXITCODE` 是 PowerShell 里「上一个程序的退出码」（cmd 里是 `echo %ERRORLEVEL%`）。看到和下面一样的输出、退出码是 1，发布文件夹里多了 `logs\send-日期.log`，就说明发布出来的程序能独立运行。

沙箱是 Linux，不能运行 exe。下面是同一个项目用 `-r linux-x64` 发布后，在发布文件夹里运行的实测输出（Linux 上的可执行文件叫 `Ch31Demo`，没有 `.exe`，其他都一样）：

```
2026-12-16 22:13:39 开始运行，待发通知 6 条
2026-12-16 22:13:39   通知 1 → notice01：成功
2026-12-16 22:13:40   通知 2 → proj2026：成功
2026-12-16 22:13:40   通知 3 → (无)：失败 -1 没有可用的群（用途：2025项目），第 1 次，下次重发
2026-12-16 22:13:40   通知 4 → (无)：失败 -1 没有可用的群（用途：财务部通知），第 1 次，下次重发
2026-12-16 22:13:40   通知 5 → other001：失败 86008 not allowed to operate chat created by other app, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=86008，第 1 次，下次重发
2026-12-16 22:13:41   通知 6 → other001：失败 86008 not allowed to operate chat created by other app, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=86008，第 3 次，不再重发
2026-12-16 22:13:41 运行结束，成功 2 条，失败 4 条
退出码 1
```

退出码是 1，因为有 4 条通知失败（31.4 节）。⚠ Windows 上运行 exe 未实机验证。

**改服务器上的配置，改的是发布文件夹里的那份 appsettings.json。** 注意：下次重新发布时，项目里的 appsettings.json 会覆盖发布文件夹里的那份。服务器上的 Secret、连接串和开发电脑上不一样时，重新发布前先把服务器上的那份备份出来。

## 31.3 第 2 步：建计划任务

**白话定义**：任务计划程序（Task Scheduler）是 Windows 自带的定时器。你告诉它「什么时候」（触发器）、「运行什么」（操作）、「用谁的身份运行」（安全选项），它到点就启动程序，并记下程序的退出码。

以下菜单和选项名称按 Windows 10/11 中文版写，⚠ 未实机验证。

### 打开任务计划程序

按 `Win + R`，输入 `taskschd.msc`，回车。或者在开始菜单里搜索「任务计划程序」。

左边是「任务计划程序库」，可以在下面新建一个文件夹（右键 →「新文件夹」）比如叫「群通知助手」，把自己的任务放在一起，和 Windows 自带的任务分开。

选中这个文件夹，在右边的「操作」窗格里点 **「创建任务…」**。不要用「创建基本任务…」：基本任务的向导里没有「每 5 分钟重复」和「不管用户是否登录都要运行」这两项（⚠ 未实机验证，向导完成时可以勾「打开属性对话框」再改，但直接用「创建任务」更省事）。

![「创建任务」对话框里要改的地方](images/ch31-02-任务计划程序设置示意图.png)

示意图，实际界面以 Windows 为准。

### ① 「常规」选项卡

| 项 | 填什么 | 为什么 |
|---|---|---|
| 名称 | `群通知助手-发送通知` | 以后在列表里找它 |
| 运行任务时，请使用下列用户帐户 | 点「更改用户或组…」选一个专门的账号，例如 `DOMAIN\svc-wecom`。服务器没加入域时，用本机账号，写成 `计算机名\账号`（先在「计算机管理 → 本地用户和组」里建好，⚠ 未实机验证） | 不要用你自己的账号：你改密码、离职，任务就停了 |
| **不管用户是否登录都要运行** | 选这个 | 选「只在用户登录时运行」的话，服务器没人登录时任务不运行。保存时会让你输入这个账号的密码 |
| 不存储密码 | **不勾** | 勾了以后任务只能访问本机资源。SQL Server 在另一台电脑上、连接串用 Windows 身份验证时会连不上（⚠ 未实机验证，按微软说明推断） |
| 使用最高权限运行 | 不勾 | 程序只读写自己的文件夹和数据库，不需要管理员权限（最小权限） |

这个账号要能做三件事：读写 `D:\wecom-chat\publish\Ch31Demo` 文件夹（写日志）；登录 SQL Server（连接串是 `Integrated Security=True` 时，要在 SQL Server 里给这个 Windows 账号建登录名并授权 WeComDemo 库，第 9 章）；「作为批处理作业登录」的权限（⚠ 未实机验证，域策略可能禁止，找管理员）。

### ② 「触发器」选项卡

点「新建…」：

| 项 | 填什么 |
|---|---|
| 开始任务 | 按预定计划 |
| 设置 | 每天，开始时间例如 `7:00:00`，每隔 1 天发生一次 |
| 高级设置 → **重复任务间隔** | 勾上，选 `5 分钟` |
| 持续时间 | `1 天`（每天 7:00 开始，每 5 分钟一次，到第二天 7:00 又重新开始，等于全天运行）。下拉框里也有「无限期」 |
| 已启用 | 勾上 |

只想在上班时间发：持续时间选 `12 小时`，就是 7:00 到 19:00。

### ③ 「操作」选项卡

点「新建…」：

| 项 | 填什么 |
|---|---|
| 操作 | 启动程序 |
| 程序或脚本 | `D:\wecom-chat\publish\Ch31Demo\Ch31Demo.exe`（点「浏览…」选，不容易写错） |
| 添加参数(可选) | 空着 |
| **起始于(可选)** | `D:\wecom-chat\publish\Ch31Demo` |

**「起始于」一定要填**，虽然它写着「可选」。程序用相对路径读 `appsettings.json`、写 `logs`，相对路径是相对「当前目录」的，「起始于」就是任务给程序设的当前目录。不填会怎样，31.5 节实测。

「起始于」里**不要加引号**，即使路径里有空格（⚠ 未实机验证，常见的说法是加了引号会导致任务启动失败）。

### ④ 「条件」和「设置」选项卡

| 选项卡 | 项 | 填什么 | 为什么 |
|---|---|---|---|
| 条件 | 只有在计算机使用交流电源时才启动此任务 | 在笔记本上测试时不勾 | 默认是勾上的，拔了电源任务就不跑 |
| 设置 | 如果任务运行时间超过以下时间，停止任务 | 勾上，`1 小时` | 万一程序卡住（例如网络不通、HttpClient 默认等 100 秒），不会一直占着 |
| 设置 | 如果此任务已经运行，以下规则适用 | **请勿启动新实例**（新建任务时默认就是这一项，确认一下没被改掉，⚠ 未实机验证） | 上一次还没跑完（比如积压了几百条），下一次不要同时启动，否则两个进程会读到同一批 pending 通知，**每条发两遍** |

点「确定」，输入账号密码，任务就建好了。在任务上右键 →「运行」可以马上运行一次，不用等到点。

怎样算做对：几秒钟后在中间的任务列表上按 F5 刷新，「上次运行结果」显示「操作成功完成。(0x0)」或「(0x1)」，并且 `D:\wecom-chat\publish\Ch31Demo\logs` 里有当天的日志文件。用第 30 章的测试数据时是 0x1，因为有 4 条通知故意设计成失败（31.4 节）。如果显示的是别的数、日志文件也没有，按 31.5、31.6 节查。

### 也可以用命令行建任务（⚠ 未实机验证）

服务器多、要重复部署时，可以用 PowerShell 的 ScheduledTasks 模块一条命令建好。它能设「起始于」（`-WorkingDirectory`）：

```powershell
# 用管理员身份打开 PowerShell 执行。-Password 会留在命令历史里，执行完关掉窗口
$action   = New-ScheduledTaskAction -Execute 'D:\wecom-chat\publish\Ch31Demo\Ch31Demo.exe' -WorkingDirectory 'D:\wecom-chat\publish\Ch31Demo'
$trigger  = New-ScheduledTaskTrigger -Once -At '2027-01-04 07:00' -RepetitionInterval (New-TimeSpan -Minutes 5)
$settings = New-ScheduledTaskSettingsSet -MultipleInstances IgnoreNew -ExecutionTimeLimit (New-TimeSpan -Hours 1)
Register-ScheduledTask -TaskName '群通知助手-发送通知' -TaskPath '\群通知助手\' -Action $action -Trigger $trigger -Settings $settings -User 'DOMAIN\svc-wecom' -Password '这个账号的密码'
```

老的 `schtasks.exe` 也能建，但它**没有设置「起始于」的参数**：

```
schtasks /Create /TN "群通知助手\发送通知" /TR "D:\wecom-chat\publish\Ch31Demo\Ch31Demo.exe" /SC MINUTE /MO 5 /RU DOMAIN\svc-wecom /RP *
```

`/SC MINUTE /MO 5` 是每 5 分钟，`/RP *` 让它提示输入密码。用 schtasks 建的任务，当前目录不是 exe 所在的文件夹，要么事后在界面里补填「起始于」，要么用练习 2 的写法（程序按 exe 所在的文件夹找配置文件）。

## 31.4 第 3 步：看运行结果

定时运行时，控制台窗口不会出现（选了「不管用户是否登录都要运行」时，程序在后台运行，⚠ 未实机验证），`Console.WriteLine` 的输出没有人看得到。看结果有三个地方：

| 地方 | 能看到什么 | 什么时候看 |
|---|---|---|
| 任务列表的「上次运行时间」「上次运行结果」（左边选中「群通知助手」文件夹，中间列表里的两列；不是最新的就按 F5 刷新） | 最近一次什么时候跑的、退出码是几 | 每天扫一眼 |
| 日志文件 `logs\send-日期.log` | 每次运行发了哪些通知、失败的 errmsg | 退出码不是 0 时 |
| 数据库 `dbo.NoticeSendLog`、`dbo.Notice` | 每条通知的发送历史和状态（第 30 章） | 要查某一条通知时 |

### 日志文件

代码里的 `Log` 函数每输出一行，同时追加到日志文件：

| 代码 | 作用 |
|---|---|
| `Directory.CreateDirectory("logs")` | 文件夹不存在就建，已经存在就什么都不做 |
| `$"send-{DateTime.Now:yyyyMMdd}.log"` | 每天一个文件，例如 `send-20261216.log`。一个文件不会无限变大，按日期也好找 |
| `File.AppendAllText` | 追加到文件末尾，文件不存在就新建。每 5 分钟运行一次，同一天的都追加在同一个文件里 |
| 每行开头的时间 | 多次运行的输出混在一个文件里，靠时间分开 |

在发布文件夹里运行后，`logs` 文件夹里多了一个文件，内容和控制台输出一样（实测）：

```
send-20261216.log
2026-12-16 22:13:39 开始运行，待发通知 6 条
2026-12-16 22:13:39   通知 1 → notice01：成功
……（和上面的控制台输出相同）
2026-12-16 22:13:41 运行结束，成功 2 条，失败 4 条
```

日志文件不会自动删除，每 5 分钟几行，一年也就几 MB。要清理的话，手工删掉几个月前的文件即可。

### 退出码

**白话定义**：退出码（exit code）是程序结束时交给操作系统的一个整数。约定 0 表示成功，非 0 表示有问题，具体数字的意思由程序自己定。任务计划程序把它显示在「上次运行结果」里。

本章的约定：

| 退出码 | 意思 | 代码里在哪 |
|---|---|---|
| 0 | 正常：通知全部发出，或者没有待发通知 | 最后一行 `return fail == 0 ? 0 : 1;` |
| 1 | 有通知发送失败（找不到群、86008、网络错误等） | 同上 |
| 2 | 取不到 access_token（企业 ID、Secret 不对，或 IP 不在可信 IP 里） | 取 token 那一行的 `return 2;` |
| 其他 | 程序崩溃（未处理的异常），由 .NET 运行时决定 | 31.5 节 |

在顶级语句里返回退出码，有两种写法：

| 写法 | 说明 |
|---|---|
| `return 1;` | 本章用的。顶级语句里只要出现 `return 数字;`，编译器就把入口方法生成为返回 `int`。**这时所有的 `return` 都要带数字**，第 30 章那种 `return;` 会编译报错 CS0126（实测，英文原文 `An object of a type convertible to 'int' is required`，中文版的译文 ⚠ 未实机验证） |
| `Environment.ExitCode = 1;` | 设一个值，程序正常结束时用它当退出码。适合在中间记下「有错误」、继续往下执行的情况 |

本章程序连真实服务器时，示例企业 ID 是假的，在取 token 时得到 40013，退出码是 2（✅ 真实服务器，最后一行 `[exit 2]` 是沙箱的运行脚本打印的退出码）：

```
2026-12-16 22:18:36 取 access_token 失败：{"errcode":40013,"errmsg":"invalid corpid, hint: [1797459516617231162433139], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
[exit 2]
```

任务计划程序里看到的是十六进制（⚠ 未实机验证）：

| 退出码 | 「上次运行结果」大致显示 |
|---|---|
| 0 | 操作成功完成。(0x0) |
| 1 | (0x1) |
| 2 | (0x2) |
| 任务还在运行 | 任务正在运行。(0x41301) |

「历史记录」选项卡默认可能是关闭的，在右边「操作」窗格里点「启用所有任务历史记录」才会记录每次运行（⚠ 未实机验证）。

**为什么「有通知失败」也返回非 0？** 86008 这种错误程序自己解决不了，要人来处理。返回 1，任务列表里就能看到「上次运行结果」不是 0x0，比翻日志快。如果你觉得「找不到群」不算程序的问题，也可以只在取 token 失败、网络错误时返回非 0，按你们的运维习惯定。

## 31.5 改坏一处试试：起始于没有设

![相对路径在哪里找文件，取决于「当前目录」](images/ch31-03-起始于和相对路径.png)

在任务的「操作」里把「起始于」清空。任务启动 exe 时，当前目录就不是 exe 所在的文件夹了（一般是 `C:\Windows\System32`，⚠ 未实机验证）。

沙箱里用同样的方法实测：把 exe 发布到 `pub` 文件夹，然后在另一个文件夹 `other` 里运行它（实测）：

```
当前目录：/tmp/wecomrun.dmVV/other
Unhandled exception. System.IO.FileNotFoundException: Could not find file '/tmp/wecomrun.dmVV/other/appsettings.json'.
File name: '/tmp/wecomrun.dmVV/other/appsettings.json'
   at Interop.ThrowExceptionForIoErrno(ErrorInfo errorInfo, String path, Boolean isDirError)
   ……（中间省略）
   at System.IO.File.ReadAllText(String path, Encoding encoding)
   at Program.<Main>$(String[] args) in /tmp/wecomrun.dmVV/Program.cs:line 14
   at Program.<Main>(String[] args)
退出码 134
```

运行后查 `dbo.Notice`，状态一条都没变：

```
NoticeId|Status|RetryCount
--------|------|----------
1|pending|0
2|pending|0
3|pending|0
4|pending|0
5|pending|0
6|pending|2
7|sent|0
```

看这几行：

| 现象 | 说明 |
|---|---|
| 找的是 `other/appsettings.json` | 相对路径 `"appsettings.json"` 被拼在**当前目录**后面，不是 exe 所在的文件夹 |
| `line 14` | 第 14 行是读配置那一行，程序在一开始就崩溃了 |
| 退出码 134 | 未处理的异常让 .NET 运行时终止了进程。134 是 Linux 上的值；Windows 上一般是 `0xE0434352`，任务计划程序的「上次运行结果」显示这个数（⚠ 未实机验证） |
| 没有日志文件 | 程序在建日志之前就崩溃了。定时运行时，上面这段异常信息只输出到看不见的控制台，**你什么都看不到**，只能看到「上次运行结果」不是 0x0 |
| 通知没有被处理 | 不会丢，修好以后下次运行照常发 |

这是定时任务最常见的问题：**你在命令行里 `cd` 到 exe 的文件夹运行，一切正常；放进任务计划程序就失败**。在资源管理器里双击 exe 也正常，因为双击时当前目录就是 exe 所在的文件夹。

两种改法，做一种就行：

| 改法 | 怎么做 | 优缺点 |
|---|---|---|
| ① 填「起始于」 | 任务的「操作」里「起始于」填 exe 所在的文件夹 | 代码不用改。每建一个任务都要记得填，schtasks 建的任务填不了 |
| ② 代码里用 exe 所在的文件夹 | `Path.Combine(AppContext.BaseDirectory, "appsettings.json")` | 不管从哪里启动都能找到。练习 2 就是这样写的，实测在别的文件夹运行也正常 |

`AppContext.BaseDirectory` 是 exe（准确说是 `Ch31Demo.dll`）所在的文件夹，以 `\` 结尾。用 `dotnet run` 运行时，它是 `bin\Debug\net10.0\`，所以 csproj 里要设「复制到输出目录」，否则开发时也会找不到配置文件。

## 31.6 出错了怎么办

| 现象 | 原因 | 处理办法 | 实测 |
|---|---|---|---|
| 上次运行结果不是 0x0，也没有日志文件 | 没填「起始于」，找不到 appsettings.json | 填「起始于」，或用练习 2 的写法 | ✅ 沙箱实测（不同当前目录运行）；⚠ 任务计划程序未实机验证 |
| 上次运行结果 0x2，日志里 40013 / 40001 | appsettings.json 里企业 ID / Secret 不对 | 对照第 2 章核对；Secret 重置过就更新配置 | ✅ 真实服务器（40013） |
| 日志里 60020 | 运行任务的这台服务器的公网 IP 不在可信 IP 里 | 第 3 章：把服务器的出口 IP 加进去。开发电脑能用、服务器不能用，多半是这个 | ⚠ 未实测 |
| 上次运行结果 0x1 | 有通知发送失败 | 看日志里的 errmsg，或查 `dbo.NoticeSendLog`（第 30 章） | ✅ 模拟接口 |
| 0xE0434352，日志里只有「开始运行」 | 程序中途出了未处理的异常（例如数据库连不上） | 用练习 2 的写法把异常写进日志 | ⚠ 未实机验证 |
| 任务一直显示「准备就绪」，从来没运行过 | 触发器没启用、开始时间在将来；或「只有在使用交流电源时才启动」 | 检查触发器和「条件」选项卡；右键「运行」试一次 | ⚠ 未实机验证 |
| 自己登录时任务正常，注销后不运行 | 选的是「只在用户登录时运行」 | 改成「不管用户是否登录都要运行」 | ⚠ 未实机验证 |
| 连 SQL Server 报「用户 'NT AUTHORITY\…' 登录失败」或类似信息 | 任务用的账号在 SQL Server 里没有登录名；或勾了「不存储密码」 | 给运行任务的账号建登录名并授权；不勾「不存储密码」；或改用 SQL 登录（第 9 章） | ⚠ 未实机验证 |
| 群里同一条通知出现两次 | 上一次还没跑完，下一次又启动了 | 「设置」里选「请勿启动新实例」 | ⚠ 未实机验证 |
| 启动时报找不到 .NET 运行时 | 服务器没装 .NET 10 运行时 | 安装运行时，或用 `--self-contained true` 发布 | ⚠ 未实机验证 |
| 重新发布后程序连到了开发库 | 发布时项目里的 appsettings.json 覆盖了服务器上的 | 发布前备份服务器上的配置；或发布到别的文件夹再只拷 dll | 按发布行为推断 |

---

## 🧱 类比

任务计划程序 + 发送程序很像**写字楼的保洁排班**：

| 保洁排班 | 本章 |
|---|---|
| 物业的排班表：每天 7 点起，每 2 小时巡一次 | 触发器：每天 7:00 起，每 5 分钟一次 |
| 保洁员拿着工牌进楼，不管业主在不在 | 「不管用户是否登录都要运行」，用指定账号的身份 |
| 排班表上写着「从 3 楼工具间出发」 | 「起始于」：从哪个文件夹开始 |
| 没写从哪出发，保洁员站在大堂找不到拖把，什么都没干就走了 | 没设「起始于」，找不到 appsettings.json，程序崩溃 |
| 每次巡完在登记表上签字、写备注 | 日志文件 |
| 交班时报告「正常」或「3 楼有问题」 | 退出码 0 / 1 |
| 上一轮还没扫完，下一个人不要来同一层重扫 | 「请勿启动新实例」 |

用 SQL Server 对照：任务计划程序很像 SQL Server 代理作业。触发器就是作业的「计划」，操作就是「作业步骤」，「上次运行结果」就是作业历史里的成功、失败；作业步骤也是靠返回值判断成败，非 0 算失败。

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 命令行运行正常，放进任务计划程序就失败 | 没填「起始于」，相对路径找错了地方 | 填「起始于」，或用 `AppContext.BaseDirectory`（31.5 节） |
| Secret 被提交到了 Git 仓库 | appsettings.json 没写进 `.gitignore` | 加进 `.gitignore`；已经提交过的，**立刻在后台重置 Secret**，删提交记录不够 |
| 程序崩溃了，日志里什么都没有 | 异常发生在写日志之前，或者异常没有写进日志 | 先准备好日志，再把整个程序包进 `try/catch`（练习 2） |
| 同一条通知群里收到两遍 | 两个进程同时运行，读到了同一批 pending | 「请勿启动新实例」；任务只建一个，不要在两台服务器上各建一个 |
| 顶级语句里加了 `return 1;` 后编译报错 CS0126 | 有了带值的 `return`，其他 `return;` 也必须带值 | 所有 `return` 都写数字 |
| 用自己的账号建任务，改密码后任务全部失败 | 任务里存的是旧密码 | 用专门的服务账号；改密码后到任务里重新输入 |
| 笔记本上测试，任务时有时无 | 「只有在计算机使用交流电源时才启动此任务」默认勾选 | 去掉勾选 |
| 发布后服务器上的配置被开发配置覆盖 | 重新发布时 appsettings.json 也被复制过去了 | 发布前备份；或把服务器的配置改名后在部署脚本里拷回去 |

## 🎯 动手练习

### 练习 1：每天早上 8 点发一次汇总

写一个程序，每天早上 8 点运行一次：统计**昨天**发送成功、失败各多少次，列出状态为 `failed` 的通知，拼成一条 markdown 发到一个汇总群（appsettings.json 里的 `SummaryChatId`，练习用 proj2026）。再写出这个任务的触发器怎样设。

测试数据：先执行第 30 章的 `01-create-tables.sql`、`02-test-data.sql`，再执行下面的脚本，它写入昨天的 8 条发送记录：

```sql
-- code/ch31/sql/answer1-yesterday-log.sql（练习 1：昨天的发送记录）
-- 先执行第 30 章的 01-create-tables.sql、02-test-data.sql，再执行本脚本。
SET NOCOUNT ON;
DECLARE @yesterday datetime2 = DATEADD(day, -1, CAST(CAST(SYSDATETIME() AS date) AS datetime2));   -- 昨天 0 点

-- 模拟昨天 9:00、9:05、9:10 运行了 3 次：通知 1、2 成功，通知 3、5 失败 3 次后放弃
INSERT INTO dbo.NoticeSendLog (NoticeId, ChatId, ErrCode, ErrMsg, SendTime) VALUES
(1, 'notice01', 0,     N'ok',                              DATEADD(minute, 540, @yesterday)),
(2, 'proj2026', 0,     N'ok',                              DATEADD(minute, 540, @yesterday)),
(3, NULL,       -1,    N'没有可用的群（用途：2025项目）',  DATEADD(minute, 540, @yesterday)),
(5, 'other001', 86008, N'not allowed to operate chat ...', DATEADD(minute, 540, @yesterday)),
(3, NULL,       -1,    N'没有可用的群（用途：2025项目）',  DATEADD(minute, 545, @yesterday)),
(5, 'other001', 86008, N'not allowed to operate chat ...', DATEADD(minute, 545, @yesterday)),
(3, NULL,       -1,    N'没有可用的群（用途：2025项目）',  DATEADD(minute, 550, @yesterday)),
(5, 'other001', 86008, N'not allowed to operate chat ...', DATEADD(minute, 550, @yesterday));

UPDATE dbo.Notice SET Status = 'sent', SendTime = DATEADD(minute, 540, @yesterday) WHERE NoticeId IN (1, 2);
UPDATE dbo.Notice SET Status = 'failed', RetryCount = 3 WHERE NoticeId IN (3, 5);
```

**验收标准**：

- 汇总里：发送成功 2 次、失败 6 次，放弃发送的通知 2 条（3 和 5）；
- 发出的是一条 `markdown` 消息，用了第 21 章的颜色；
- 程序有退出码：发送成功 0，失败 1，取不到 token 2；
- 写出触发器的设置：每天 8:00，**不要**勾「重复任务间隔」。

### 练习 2：程序出错时退出码不是 0

第 1 步的程序遇到未处理的异常（找不到配置文件、数据库连不上、取 token 时网络断了）会直接崩溃：退出码是运行时给的，异常信息也没有写进日志。改写它：

- 任何异常都写进日志文件，退出码 3；
- 配置文件和日志按 exe 所在的文件夹找，不依赖「起始于」。

**验收标准**：

- 在别的文件夹里运行发布出来的程序，能正常发送，日志写在 exe 旁边的 `logs` 里；
- 删掉 appsettings.json 再运行：日志里有 `FileNotFoundException`，退出码是 3。

卡住了看文末参考答案。

## 📌 一句话总结

发布成 exe，配置放 appsettings.json，任务计划程序每 5 分钟运行，记得填「起始于」。

## 下一章

这是本书的最后一章。全书用到的接口地址、方法、用途和所在章节，汇总在 [附录 A 接口速查表](appendix-a-api-list.md)；遇到的错误码见附录 B，调试方法见附录 C。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：

- 「昨天」是 `昨天 0 点 <= SendTime < 今天 0 点`，两个时间在 C# 里算好，用参数传进 SQL；
- 聚合查询（`SUM`）总是返回一行，没有记录时 `SUM` 是 NULL，要判断 `IsDBNull`；
- 汇总用 markdown 拼（第 21 章），`StringBuilder` 一行一行加，换行用 `\n`；
- 这是另一个程序，单独发布到另一个文件夹，单独建一个任务。

`appsettings.json` 多一项 `SummaryChatId`：

```json
{
  "CorpId": "ww1234567890abcdef",
  "Secret": "自建应用的Secret",
  "ConnectionString": "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;",
  "SummaryChatId": "proj2026"
}
```

```csharp
// Ch31Demo\Program.cs（练习 1：每天早上 8 点运行一次，把昨天的发送情况汇总成一条 markdown 发到群里）
using System.Data;
using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

// 配置和日志的写法同第 1 步（相对路径，任务里要设「起始于」）
var config = JsonNode.Parse(File.ReadAllText("appsettings.json"))!;
string corpId = (string)config["CorpId"]!;
string secret = (string)config["Secret"]!;
string connStr = (string)config["ConnectionString"]!;
string summaryChatId = (string)config["SummaryChatId"]!;   // 汇总发到哪个群，例如管理员群

Directory.CreateDirectory("logs");
string logFile = Path.Combine("logs", $"summary-{DateTime.Now:yyyyMMdd}.log");
void Log(string text)
{
    string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {text}";
    Console.WriteLine(line);
    File.AppendAllText(logFile, line + Environment.NewLine);
}

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Log("取 access_token 失败：" + tokenJson.ToJsonString()); return 2; }
string token = (string)tokenJson["access_token"]!;

using var conn = new SqlConnection(connStr);
conn.Open();

// ① 昨天的发送次数：昨天 0 点 <= SendTime < 今天 0 点（第 30 章练习 2 的写法）
DateTime today = DateTime.Today;
var stats = new SqlCommand("""
    SELECT SUM(CASE WHEN ErrCode = 0 THEN 1 ELSE 0 END)  AS OkCount,
           SUM(CASE WHEN ErrCode <> 0 THEN 1 ELSE 0 END) AS FailCount
    FROM dbo.NoticeSendLog
    WHERE SendTime >= @From AND SendTime < @To
    """, conn);
stats.Parameters.Add("@From", SqlDbType.DateTime2).Value = today.AddDays(-1);
stats.Parameters.Add("@To", SqlDbType.DateTime2).Value = today;
int okCount = 0, failCount = 0;
using (var reader = stats.ExecuteReader())
{
    reader.Read();   // 聚合查询总是返回一行；没有记录时 SUM 是 NULL
    okCount = reader.IsDBNull(0) ? 0 : reader.GetInt32(0);
    failCount = reader.IsDBNull(1) ? 0 : reader.GetInt32(1);
}

// ② 放弃发送（failed）的通知：每天都列出来，直到有人处理
var failed = new DataTable();
new SqlDataAdapter(
    "SELECT NoticeId, Title, Purpose FROM dbo.Notice WHERE Status = 'failed' ORDER BY NoticeId",
    conn).Fill(failed);

// ③ 拼 markdown（第 21 章）
var sb = new StringBuilder();
sb.Append($"## 群通知发送汇总（{today.AddDays(-1):yyyy-MM-dd}）\n");
sb.Append($"> 发送成功：<font color=\"info\">{okCount}</font> 次\n");
sb.Append($"> 发送失败：<font color=\"warning\">{failCount}</font> 次（含重发）\n");
if (failed.Rows.Count == 0)
{
    sb.Append("没有放弃发送的通知");
}
else
{
    sb.Append($"**放弃发送的通知 {failed.Rows.Count} 条，请检查：**\n");
    foreach (DataRow r in failed.Rows)
        sb.Append($"{r["NoticeId"]}.【{r["Title"]}】用途：{r["Purpose"]}\n");
}
string content = sb.ToString();
Log("汇总内容：\n" + content);

// ④ 发到汇总群
var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = summaryChatId,
    msgtype = "markdown",
    markdown = new { content },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Log("汇总发送失败：" + result.ToJsonString(json)); return 1; }
Log($"汇总已发到 {summaryChatId}");
return 0;
```

运行结果（模拟接口实测，沙箱的日期是 2026-12-16）：

```
2026-12-16 22:18:18 汇总内容：
## 群通知发送汇总（2026-12-15）
> 发送成功：<font color="info">2</font> 次
> 发送失败：<font color="warning">6</font> 次（含重发）
**放弃发送的通知 2 条，请检查：**
3.【结项提醒】用途：2025项目
5.【停车位调整】用途：行政通知

2026-12-16 22:18:18 汇总已发到 proj2026
```

模拟接口收到的请求：

```
POST /cgi-bin/appchat/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"chatid":"proj2026","msgtype":"markdown","markdown":{"content":"## 群通知发送汇总（2026-12-15）\n> 发送成功：<font color=\"info\">2</font> 次\n> 发送失败：<font color=\"warning\">6</font> 次（含重发）\n**放弃发送的通知 2 条，请检查：**\n3.【结项提醒】用途：2025项目\n5.【停车位调整】用途：行政通知\n"}}
```

连真实服务器时在取 token 时得到 40013，退出码 2（✅ 真实服务器）。⚠ 群里的显示效果未实机验证。

任务的设置（⚠ 未实机验证）：

| 选项卡 | 设置 |
|---|---|
| 常规 | 名称 `群通知助手-每日汇总`，其他同 31.3 节 |
| 触发器 | 按预定计划，每天，开始时间 `8:00:00`，**不勾**「重复任务间隔」 |
| 操作 | 程序 `D:\wecom-chat\publish\Ch31Summary\Ch31Demo.exe`，起始于 `D:\wecom-chat\publish\Ch31Summary` |

两个程序的项目名都是 Ch31Demo，发布到不同的文件夹（例如 `Ch31Summary`）就不会互相覆盖。8:00 这一刻发送程序可能也在运行，两个程序互不影响：汇总只读数据，不改通知状态。

### 练习 2 参考答案

思路：

- 先用 `AppContext.BaseDirectory` 准备好日志，再做别的事：后面任何一步出错，都能写进日志；
- 从读配置开始，整个程序放进 `try`，`catch (Exception ex)` 写日志、`return 3`；
- `ex.ToString()` 比 `ex.Message` 多了异常类型和调用栈（带行号），定时任务出错时只能靠它定位。

```csharp
// Ch31Demo\Program.cs（练习 2：程序出错时写日志，退出码 3）
// 和第 1 步相比改了两处：
//   ① 配置文件和日志都按 exe 所在的文件夹找（AppContext.BaseDirectory），不依赖「起始于」
//   ② 整个程序包在 try/catch 里：任何异常都写进日志，退出码 3
// 退出码：0 正常，1 有通知发送失败，2 取不到 access_token，3 程序出错
using System.Data;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

// ① exe 所在的文件夹，例如 D:\wecom-chat\publish\Ch31Demo\。不管当前目录是哪里，它都不变
string baseDir = AppContext.BaseDirectory;

// 日志要最先准备好：后面读配置出错，也要能写进日志
Directory.CreateDirectory(Path.Combine(baseDir, "logs"));
string logFile = Path.Combine(baseDir, "logs", $"send-{DateTime.Now:yyyyMMdd}.log");
void Log(string text)
{
    string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {text}";
    Console.WriteLine(line);
    File.AppendAllText(logFile, line + Environment.NewLine);
}

// ② 从这里到最后都包在 try 里
try
{
    var config = JsonNode.Parse(File.ReadAllText(Path.Combine(baseDir, "appsettings.json")))!;
    string corpId = (string)config["CorpId"]!;
    string secret = (string)config["Secret"]!;
    string connStr = (string)config["ConnectionString"]!;
    int maxRetry = (int)config["MaxRetry"]!;

    var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
    // 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
    var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    // 取 access_token（第 4 章讲过）。失败时返回退出码 2
    var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
    if ((int)tokenJson!["errcode"]! != 0) { Log("取 access_token 失败：" + tokenJson.ToJsonString()); return 2; }
    string token = (string)tokenJson["access_token"]!;

    using var conn = new SqlConnection(connStr);
    conn.Open();

    // 下面和第 1 步相同
    var notices = new DataTable();
    new SqlDataAdapter(
        "SELECT NoticeId, Purpose, MsgType, Title, Content, RetryCount FROM dbo.Notice WHERE Status = 'pending' ORDER BY NoticeId",
        conn).Fill(notices);
    Log($"开始运行，待发通知 {notices.Rows.Count} 条");

    int ok = 0, fail = 0;
    foreach (DataRow n in notices.Rows)
    {
        int noticeId = (int)n["NoticeId"];
        string msgType = (string)n["MsgType"];

        var find = new SqlCommand(
            "SELECT TOP 1 ChatId FROM dbo.WeComAppChat WHERE Purpose = @Purpose AND IsActive = 1", conn);
        find.Parameters.Add("@Purpose", SqlDbType.NVarChar, 100).Value = n["Purpose"];
        var chatId = find.ExecuteScalar() as string;

        int errcode;
        string errmsg;
        bool stop = false;
        if (chatId == null)
        {
            errcode = -1;
            errmsg = $"没有可用的群（用途：{n["Purpose"]}）";
        }
        else
        {
            string content = msgType == "markdown"
                ? $"## {n["Title"]}\n{n["Content"]}"
                : $"【{n["Title"]}】\n{n["Content"]}";
            var body = new JsonObject
            {
                ["chatid"] = chatId,
                ["msgtype"] = msgType,
                [msgType] = new JsonObject { ["content"] = content },
            };
            try
            {
                var resp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", body, json);
                var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
                errcode = (int)result!["errcode"]!;
                errmsg = (string)result["errmsg"]!;
            }
            catch (HttpRequestException ex)
            {
                errcode = -1;
                errmsg = "网络错误：" + ex.Message;
                stop = true;
            }
            if (errcode == 45009) stop = true;
        }

        var log = new SqlCommand(
            "INSERT INTO dbo.NoticeSendLog (NoticeId, ChatId, ErrCode, ErrMsg) VALUES (@NoticeId, @ChatId, @ErrCode, @ErrMsg)", conn);
        log.Parameters.Add("@NoticeId", SqlDbType.Int).Value = noticeId;
        log.Parameters.Add("@ChatId", SqlDbType.VarChar, 32).Value = (object?)chatId ?? DBNull.Value;
        log.Parameters.Add("@ErrCode", SqlDbType.Int).Value = errcode;
        log.Parameters.Add("@ErrMsg", SqlDbType.NVarChar, 500).Value = errmsg;
        log.ExecuteNonQuery();

        var update = new SqlCommand(errcode == 0
            ? "UPDATE dbo.Notice SET Status = 'sent', SendTime = SYSDATETIME() WHERE NoticeId = @NoticeId"
            : """
              UPDATE dbo.Notice
              SET RetryCount = RetryCount + 1,
                  Status = CASE WHEN RetryCount + 1 >= @MaxRetry THEN 'failed' ELSE 'pending' END
              WHERE NoticeId = @NoticeId
              """, conn);
        update.Parameters.Add("@NoticeId", SqlDbType.Int).Value = noticeId;
        update.Parameters.Add("@MaxRetry", SqlDbType.Int).Value = maxRetry;
        update.ExecuteNonQuery();

        if (errcode == 0)
        {
            ok++;
            Log($"  通知 {noticeId} → {chatId}：成功");
        }
        else
        {
            fail++;
            int times = (int)n["RetryCount"] + 1;
            Log($"  通知 {noticeId} → {chatId ?? "(无)"}：失败 {errcode} {errmsg}，第 {times} 次{(times >= maxRetry ? "，不再重发" : "，下次重发")}");
        }

        if (stop) { Log("  剩下的通知下次再发"); break; }
        if (chatId != null) await Task.Delay(600);
    }

    Log($"运行结束，成功 {ok} 条，失败 {fail} 条");
    return fail == 0 ? 0 : 1;
}
catch (Exception ex)
{
    // 找不到配置文件、数据库连不上、取 token 时网络断了……都到这里。
    // ex.ToString() 包含异常类型、信息和出错的行号
    Log("程序出错：" + ex);
    return 3;
}
```

用 `-r linux-x64` 发布后，在另一个文件夹 `other` 里运行，再删掉 appsettings.json 运行一次（实测）：

```
=== 在别的目录运行
2026-12-16 22:17:27 开始运行，待发通知 6 条
2026-12-16 22:17:27   通知 1 → notice01：成功
2026-12-16 22:17:27   通知 2 → proj2026：成功
2026-12-16 22:17:28   通知 3 → (无)：失败 -1 没有可用的群（用途：2025项目），第 1 次，下次重发
2026-12-16 22:17:28   通知 4 → (无)：失败 -1 没有可用的群（用途：财务部通知），第 1 次，下次重发
2026-12-16 22:17:28   通知 5 → other001：失败 86008 not allowed to operate chat created by other app, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=86008，第 1 次，下次重发
2026-12-16 22:17:29   通知 6 → other001：失败 86008 not allowed to operate chat created by other app, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=86008，第 3 次，不再重发
2026-12-16 22:17:29 运行结束，成功 2 条，失败 4 条
退出码 1
=== 删掉 appsettings.json 再运行
2026-12-16 22:17:29 程序出错：System.IO.FileNotFoundException: Could not find file '/tmp/wecomrun.x32A/pub/appsettings.json'.
File name: '/tmp/wecomrun.x32A/pub/appsettings.json'
   at Interop.ThrowExceptionForIoErrno(ErrorInfo errorInfo, String path, Boolean isDirError)
   ……（中间省略）
   at System.IO.File.ReadAllText(String path, Encoding encoding)
   at Program.<Main>$(String[] args) in /tmp/wecomrun.x32A/Program.cs:line 29
退出码 3
=== pub/logs
send-20261216.log
```

第一次在 `other` 里运行，找的是 `pub/appsettings.json`（exe 旁边），正常发送；`other` 文件夹里什么都没多，日志在 `pub/logs` 里。第二次找不到配置文件，异常连同行号写进了日志，退出码 3。

`catch (Exception ex)` 接住所有异常，在一般的业务代码里不推荐：它会把不该吞掉的错误也吞掉。这里是整个程序的最外层，接住以后写日志、返回非 0，没有吞掉任何信息，是定时程序常用的写法。
