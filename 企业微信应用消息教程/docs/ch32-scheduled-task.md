# 第 32 章 用任务计划程序定时发送

> 返回 [目录](../README.md)

## 这一章解决什么问题

第 30、31 章的发送程序要有人在 VS 里按 F5，或者在命令行里 `dotnet run`，它才会发一次。业务系统随时往通知表里写通知，不可能每天早上有人守着电脑运行一次。

这一章让 Windows 每天自动运行它：

1. Secret 和连接串从代码里挪到环境变量，代码里不再有机密，可以放心提交到 Git；
2. 用 `dotnet publish` 把程序发布成 exe，放到服务器上的固定文件夹；
3. 用 Windows 的任务计划程序每天 8:05 运行这个 exe，不管有没有人登录；
4. 没人看控制台了，输出写进日志文件，再用退出码告诉任务计划程序这次运行是否正常。

这是本书的最后一章。学完以后，「业务系统写一行通知，第二天早上 8:05 员工收到消息，失败的自动重发，结果都有记录」这件事就完整地跑起来了。

## 开始之前

- 前面几章你已经会了：
  - 第 2 章：Secret 是这个应用的密码，泄露了要到管理后台重置，不能提交到 Git；
  - 第 4 章：服务器的公网 IP 要配进企业可信IP，否则报 60020；
  - 第 29 章：官方建议避开每小时的 0 分和 30 分发消息；
  - 第 31 章：发送程序 `Ch31Demo`（发新通知 + 重发可以重发的失败通知）。
- 需要的环境：Windows 10/11 或 Windows Server + .NET 10 SDK（开发用）+ SQL Server。运行 exe 的电脑要装 .NET 10 运行时（32.3 节）。
- 测试数据：沿用第 30 章的 `code/ch30/sql/01-create-tables.sql` 和 `02-test-data.sql`。
- 本章预计用时：1.5 小时。

本章的新概念有三个：**发布**（dotnet publish）、**任务计划程序**（Windows 自带的定时器）、**退出码**（程序结束时交给系统的整数）。环境变量你一定用过（PATH），不算新概念。

---

## 32.1 为什么用任务计划程序

![每天 8:05，Windows 自己把发送程序跑一遍](images/ch32-01-定时运行的全过程.png)

让发送程序「到点就运行」，常见的做法有三种：

| 做法 | 是什么 | 适合 | 本书选不选 |
|---|---|---|---|
| 任务计划程序 + 控制台程序 | Windows 自带的定时器，到点启动 exe，exe 发完就退出 | 每天几次、每次几分钟以内的活 | **选**：程序就是第 31 章那个，几乎不用改 |
| Windows 服务 | 开机就启动、一直在后台运行的程序，自己在循环里等时间 | 要秒级响应 | 不选：要学服务的安装、启动、停止，出问题更难查 |
| SQL Server 代理作业 | SQL Server 自带的定时作业 | 纯 SQL 的活 | 不选：发消息要调 HTTP 接口，SQL 里不好写；Express 版没有代理 |

你在 WebForm 项目里可能做过「每天凌晨跑一次的对账程序」，用的也是任务计划程序 + 控制台程序，这里是同一个做法。

**每次运行都是一个全新的进程**：读配置、取 token、发送、退出。上一次的变量、token 不会留到下一次，所以「哪些通知还没发、失败了几次」只能靠数据库（第 30、31 章已经是这样设计的）。

**什么时候不该用**：

| 情况 | 更合适的做法 |
|---|---|
| 通知必须几秒内送到 | 定时程序做不到。由业务系统直接调接口 |
| 要接收员工的回复、按钮点击 | 需要回调地址，是一个一直在线的网站，见附录 D |
| 服务器是 Linux | 用 cron 或 systemd timer，程序本身不用改（本章就是在 Linux 沙箱里实测的） |

## 32.2 Secret 和连接串放在哪里

第 30、31 章的程序把 Secret 和连接串写在 `Program.cs` 里。放到服务器上定时运行之前，要先挪出去：

| 写在代码里的问题 | 说明 |
|---|---|
| **Secret 会跟着代码到处走** | 代码要提交到 Git、发给同事。拿到企业 ID 和 Secret 的人，可以用「通知助手」的名义给可见范围内的所有人发任何消息（第 2 章） |
| 编译后也能看到 | 字符串原样存在 `Ch32Demo.dll` 里，用反编译工具（例如 ILSpy）打开就能看到 |
| 换环境要改代码 | 开发电脑连测试库、服务器连正式库；Secret 重置以后也要改。每次都要重新编译、重新发布 |

挪到哪里，常见的有两种：

| 放在哪里 | 怎么读 | 优点 | 缺点 |
|---|---|---|---|
| **环境变量**（本书用） | `Environment.GetEnvironmentVariable("WECOM_SECRET")`，一行，不用装包 | 不在任何文件里，不会被误提交到 Git，也不会在重新发布时被覆盖 | 要在服务器上设一次；改了以后对任务什么时候生效不直观（下面讲） |
| appsettings.json（exe 旁边的配置文件） | 自己用 `JsonNode.Parse(File.ReadAllText(...))` 读，或者用 `Microsoft.Extensions.Configuration` | 打开文件就能看能改，和 WebForm 的 web.config 一个思路 | Secret 是明文，要靠文件夹权限保护；要记得写进 `.gitignore`；重新发布时项目里的那份会覆盖服务器上的 |

本书选环境变量：代码最少（两行），也最不容易犯「把 Secret 提交到 Git」的错误。`Microsoft.Extensions.Configuration` 能同时读 json 文件和环境变量，但要装几个 NuGet 包、学 `ConfigurationBuilder`，对两个配置项来说不值得。

本章用两个环境变量：

| 环境变量 | 内容 | 例子 |
|---|---|---|
| `WECOM_SECRET` | 「通知助手」的 Secret | 后台复制出来的那串字符 |
| `WECOM_DB` | 连接串 | `Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;` |

企业 ID 和 AgentId 不是机密（企业 ID 会出现在网页授权链接里），仍写在代码里。连接串用 Windows 身份验证时里面没有密码，放进环境变量是为了开发电脑和服务器可以连不同的库，不用改代码。

### 在哪里设

环境变量分「用户」和「系统」两级。系统级的，这台电脑上所有用户的程序都能读到；用户级的，只有那个账号的程序能读到。Secret 只该给运行任务的那个账号看，所以**设在运行任务的账号的用户环境变量里**（最小权限）。

用运行任务的账号登录服务器一次，打开 PowerShell（⚠ 未实机验证）：

```
PS C:\Users\svc-wecom> setx WECOM_SECRET "这里粘贴Secret"
PS C:\Users\svc-wecom> setx WECOM_DB "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;"
```

`setx` 把值写进当前用户的环境变量，**对已经打开的窗口不生效**，新打开的窗口才读得到。也可以在「系统属性 → 高级 → 环境变量 → 用户变量 → 新建」里填（⚠ 界面未实机验证）。`setx` 的命令会留在 PowerShell 的历史记录里，设完以后可以用 `Clear-History` 清掉当前会话的历史，或者改用界面填写。

两点 ⚠ 未核实：

- 任务计划程序以「不管用户是否登录都要运行」启动程序时，会不会加载这个账号的用户环境变量。一般的说法是会加载用户配置文件；如果读不到，改设成系统级（`setx ... /M`，要管理员权限），代价是本机所有用户都能读到。
- 改了环境变量以后，任务下一次运行时能不能读到新值。如果读不到，注销该账号或重启服务器后再试。

这两点都不用猜：程序读不到环境变量时会在日志里写一行「没有设置环境变量 WECOM_SECRET 或 WECOM_DB」，并返回退出码 1（32.6 节改坏 2）。设好以后在任务计划程序里手动运行一次，看日志就知道。

开发电脑上也一样设这两个环境变量（设完以后重新打开 VS）。在 VS 2026 里也可以只给调试时用：项目属性 → 调试 → 常规 → 打开调试启动配置文件 UI → 环境变量（⚠ 未实机验证）。注意这样会写进项目里的 `Properties\launchSettings.json`，这个文件要加进 `.gitignore`，否则 Secret 又跟着代码走了。

## 32.3 第 1 步：改造程序、发布

### 代码

发送的部分和第 31 章第 1 步完全一样。改了四处：

| 改了什么 | 为什么 |
|---|---|
| Secret、连接串从环境变量读，读不到就 `return 1` | 32.2 节 |
| `Console.WriteLine` 全部换成 `Log`，同时写日志文件 | 定时运行时没人看控制台（32.5 节） |
| 日志路径用 `AppContext.BaseDirectory` | 不受「起始于」影响（32.4 节） |
| 订阅 `UnhandledException`，最后 `return 0` | 崩溃时也写日志；用退出码报告结果（32.5 节） |

```csharp
// Ch32Demo\Program.cs（定时运行版：Secret 和连接串从环境变量读，输出写日志文件，用退出码报告结果）
using System.Data;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）。企业 ID 不是机密，可以写在代码里
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）
// Secret 和连接串不写在代码里，从环境变量读（32.2 节）
string secret = Environment.GetEnvironmentVariable("WECOM_SECRET") ?? "";
string connStr = Environment.GetEnvironmentVariable("WECOM_DB") ?? "";
int maxRetry = 3;                       // 最多重发 3 次（第 31 章）
int waitSeconds = 10;                   // 每一轮之间等几秒再重发

// 日志放在 exe 所在文件夹的 logs 里，每天一个文件。用 AppContext.BaseDirectory，不受「起始于」影响（32.4 节）
string logDir = Path.Combine(AppContext.BaseDirectory, "logs");
Directory.CreateDirectory(logDir);
string logFile = Path.Combine(logDir, $"send-{DateTime.Now:yyyyMMdd}.log");
void Log(string text)
{
    string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {text}";
    Console.WriteLine(line);
    File.AppendAllText(logFile, line + Environment.NewLine);
}
// 没有 catch 住的异常（例如数据库连不上）也写进日志，否则定时运行时谁也看不到
AppDomain.CurrentDomain.UnhandledException += (_, e) => Log($"程序异常结束：{e.ExceptionObject}");

Log("开始运行");
if (secret == "" || connStr == "") { Log("没有设置环境变量 WECOM_SECRET 或 WECOM_DB，不发送"); return 1; }

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/"), Timeout = TimeSpan.FromSeconds(10) };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Log($"取 access_token 失败：{tokenJson.ToJsonString(json)}"); return 1; }
string token = (string)tokenJson["access_token"]!;

using var conn = new SqlConnection(connStr);
conn.Open();

// ② 选出要发的通知：新的 + 可以重发的（第 31 章）
string selectSql = """
    SELECT n.NoticeId, n.Title, n.Content, n.ToUser, n.ToParty, s.SendCount
    FROM dbo.Notice AS n
    CROSS APPLY (SELECT COUNT(*) AS SendCount FROM dbo.NoticeSendLog AS l WHERE l.NoticeId = n.NoticeId) AS s
    OUTER APPLY (SELECT TOP 1 l.ErrCode FROM dbo.NoticeSendLog AS l WHERE l.NoticeId = n.NoticeId ORDER BY l.LogId DESC) AS last
    WHERE n.Status = 0
       OR (n.Status = 2
           AND s.SendCount <= @MaxRetry
           AND last.ErrCode IN (-1, -99, 40014, 42001, 45009))
    ORDER BY n.NoticeId
    """;

int okCount = 0, failCount = 0;
bool needNewToken = false;
for (int round = 1; round <= maxRetry + 1; round++)
{
    var notices = new DataTable();
    var adapter = new SqlDataAdapter(selectSql, conn);
    adapter.SelectCommand.Parameters.AddWithValue("@MaxRetry", maxRetry);
    adapter.Fill(notices);
    if (notices.Rows.Count == 0) break;
    if (round > 1)
    {
        Log($"等 {waitSeconds} 秒再重发");
        await Task.Delay(waitSeconds * 1000);
    }
    if (needNewToken)
    {
        tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
        if ((int)tokenJson!["errcode"]! != 0) { Log($"取 access_token 失败：{tokenJson.ToJsonString(json)}"); return 1; }
        token = (string)tokenJson["access_token"]!;
        needNewToken = false;
        Log("已重新取 access_token");
    }
    Log($"第 {round} 轮：要发送的通知 {notices.Rows.Count} 条");

    foreach (DataRow n in notices.Rows)
    {
        int noticeId = (int)n["NoticeId"];
        int times = (int)n["SendCount"] + 1;
        string toUser = n["ToUser"] as string ?? "";
        string toParty = n["ToParty"] as string ?? "";

        var body = new JsonObject
        {
            ["msgtype"] = "text",
            ["agentid"] = agentId,
            ["text"] = new JsonObject { ["content"] = $"【{n["Title"]}】\n{n["Content"]}" },
            ["enable_duplicate_check"] = 1,
            ["duplicate_check_interval"] = 14400,
        };
        if (toUser != "") body["touser"] = toUser;
        if (toParty != "") body["toparty"] = toParty;

        int errcode;
        string errmsg;
        JsonNode? result = null;
        try
        {
            var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", body, json);
            result = await resp.Content.ReadFromJsonAsync<JsonNode>();
            errcode = (int)result!["errcode"]!;
            errmsg = (string)result["errmsg"]!;
        }
        catch (HttpRequestException ex)
        {
            errcode = -99;
            errmsg = "网络错误：" + ex.Message;
        }
        catch (TaskCanceledException)
        {
            errcode = -99;
            errmsg = $"超时：{http.Timeout.TotalSeconds} 秒内没有收到返回";
        }

        var cmd = new SqlCommand("""
            SET XACT_ABORT ON;
            BEGIN TRAN;
            INSERT INTO dbo.NoticeSendLog (NoticeId, ErrCode, ErrMsg, MsgId, InvalidUser, InvalidParty, InvalidTag, UnlicensedUser)
            VALUES (@NoticeId, @ErrCode, LEFT(@ErrMsg, 500), @MsgId, @InvalidUser, @InvalidParty, @InvalidTag, @UnlicensedUser);
            UPDATE dbo.Notice SET Status = @Status WHERE NoticeId = @NoticeId;
            COMMIT;
            """, conn);
        cmd.Parameters.AddWithValue("@NoticeId", noticeId);
        cmd.Parameters.AddWithValue("@ErrCode", errcode);
        cmd.Parameters.AddWithValue("@ErrMsg", errmsg);
        cmd.Parameters.AddWithValue("@MsgId", Db(result, "msgid"));
        cmd.Parameters.AddWithValue("@InvalidUser", Db(result, "invaliduser"));
        cmd.Parameters.AddWithValue("@InvalidParty", Db(result, "invalidparty"));
        cmd.Parameters.AddWithValue("@InvalidTag", Db(result, "invalidtag"));
        cmd.Parameters.AddWithValue("@UnlicensedUser", Db(result, "unlicenseduser"));
        cmd.Parameters.AddWithValue("@Status", errcode == 0 ? 1 : 2);
        cmd.ExecuteNonQuery();

        if (errcode == 0)
        {
            okCount++;
            Log($"  通知 {noticeId}【{n["Title"]}】第 {times} 次发送：成功，msgid：{result!["msgid"]}");
            foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
                if ($"{result[key]}" != "") Log($"      {key}：{result[key]}");
        }
        else
        {
            failCount++;
            Log($"  通知 {noticeId}【{n["Title"]}】第 {times} 次发送：失败 {errcode}：{errmsg}");
        }

        if (errcode is 40014 or 42001) { needNewToken = true; break; }
        await Task.Delay(2000);
    }
}
Log($"运行结束，成功 {okCount} 次，失败 {failCount} 次");
return 0;   // 0：程序正常跑完（个别通知失败也算，失败的看日志和发送记录）

static object Db(JsonNode? result, string key)
{
    string s = $"{result?[key]}";
    return s == "" ? DBNull.Value : s;
}
```

项目文件 `Ch32Demo.csproj` 和第 30 章一样（两个 NuGet 包），没有要复制到输出目录的配置文件。

### 先用 dotnet run 试一次（模拟接口 + SQL Server 实测）

开发电脑上设好两个环境变量，执行第 30 章的建表和测试数据脚本，再运行：

```
PS D:\wecom-msg\Ch32Demo> dotnet run
2026-12-17 00:46:55 开始运行
2026-12-17 00:46:55 第 1 轮：要发送的通知 5 条
2026-12-17 00:46:55   通知 2【销售例会】第 1 次发送：成功，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
2026-12-17 00:46:57   通知 3【十二月销售数据】第 1 次发送：成功，msgid：MOCK_MSG_000002_vcT8gGc7dFb4bxT35ONjBDz9
2026-12-17 00:46:59   通知 4【工位调整】第 1 次发送：失败 81013：user & party & tag all invalid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=81013
2026-12-17 00:47:01   通知 5【客户回访】第 1 次发送：成功，msgid：MOCK_MSG_000003_vcT8gGc7dFb4bxT35ONjBDz9
2026-12-17 00:47:01       invaliduser：sunqi
2026-12-17 00:47:03   通知 6【没填接收人】第 1 次发送：失败 82001：All touser & toparty & totag invalid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=82001
2026-12-17 00:47:05 运行结束，成功 3 次，失败 2 次
```

结果和第 30 章相同（81013、82001 不能重发，没有第 2 轮）。退出码是 0。`dotnet run` 时 `AppContext.BaseDirectory` 是 `bin\Debug\net10.0\`，日志在 `bin\Debug\net10.0\logs\send-20261217.log`，内容和上面的控制台输出逐行相同（实测）。

### 发布

**白话定义**：发布（publish）是把程序和它需要的所有 dll 整理到一个文件夹里，拷到别的电脑上就能运行。`dotnet run` 是开发时用的：每次都先编译，要有源代码和 SDK。服务器上只放发布出来的文件。

```
PS D:\wecom-msg\Ch32Demo> dotnet publish -c Release -r win-x64 --self-contained false -o D:\wecom-msg\publish\Ch32Demo
```

| 参数 | 意思 |
|---|---|
| `-c Release` | 用 Release 配置编译（优化过）。.NET 8 起 `dotnet publish` 默认就是 Release，写上更清楚 |
| `-r win-x64` | 目标是 64 位 Windows：生成 `Ch32Demo.exe`，并带上 SqlClient 需要的 Windows 版 `Microsoft.Data.SqlClient.SNI.dll` |
| `--self-contained false` | 不把 .NET 运行时打包进去，运行的电脑上要装 .NET 10 运行时 |
| `-o 文件夹` | 输出到哪里。不写的话在 `bin\Release\net10.0\win-x64\publish\` |

发布方式选哪种（在沙箱里用 .NET 10 SDK 10.0.405 交叉编译 win-x64 实测）：

| 方式 | 命令 | 实测 | 运行的电脑要装什么 |
|---|---|---|---|
| **依赖框架（本书用）** | `--self-contained false` | 43 项，7.3 MB | .NET 10 运行时（官网下载「.NET Runtime 10.0」，⚠ 安装步骤未实机验证） |
| 独立部署 | `--self-contained true` | 230 项，85 MB | 什么都不用装 |
| 独立部署 + 单文件 | 再加 `-p:PublishSingleFile=true` | 3 个文件（exe、pdb、SNI.dll），78 MB | 什么都不用装 |

本书选依赖框架：文件小，.NET 出安全补丁时更新服务器上的运行时就行，不用重新发布每个程序（⚠ 运行时的更新方式未实机验证）。服务器不允许装运行时，再用单文件。

发布出来的文件夹（依赖框架，实测，节选）：

```
Ch32Demo.exe                    ← 任务计划程序要运行的就是它
Ch32Demo.dll                    ← 你的代码，exe 启动后加载它
Ch32Demo.deps.json              ← 依赖了哪些 dll
Ch32Demo.runtimeconfig.json     ← 要用哪个版本的 .NET 运行时
Ch32Demo.pdb                    ← 调试符号，异常信息里显示行号要用它
Microsoft.Data.SqlClient.dll
Microsoft.Data.SqlClient.SNI.dll
……（SqlClient 依赖的 20 多个 dll）
cs\ de\ es\ fr\ it\ ja\ ko\ pl\ pt-BR\ ru\ tr\ zh-Hans\ zh-Hant\   ← SqlClient 各种语言的错误信息
```

几乎都来自 `Microsoft.Data.SqlClient`。**整个文件夹一起拷**到服务器，少一个 dll 程序会在用到它时报错。发布文件夹里没有 Secret，拷来拷去都没关系。

### 在服务器上运行一次

```
PS D:\wecom-msg> cd D:\wecom-msg\publish\Ch32Demo
PS D:\wecom-msg\publish\Ch32Demo> .\Ch32Demo.exe
PS D:\wecom-msg\publish\Ch32Demo> $LASTEXITCODE
```

`$LASTEXITCODE` 是 PowerShell 里「上一个程序的退出码」（cmd 里是 `echo %ERRORLEVEL%`）。沙箱是 Linux，不能运行 exe；同一个项目用 `-r linux-x64` 发布后，在发布文件夹以外的地方运行，结果见 32.6 节（⚠ Windows 上运行 exe 未实机验证）。

## 32.4 第 2 步：建计划任务

**白话定义**：任务计划程序（Task Scheduler）是 Windows 自带的定时器。你告诉它「什么时候」（触发器）、「运行什么」（操作）、「用谁的身份」（账号），它到点就启动程序，并记下程序的退出码。

以下菜单和选项名称按 Windows 10/11 中文版写，**⚠ 界面未实机验证**。

### 打开任务计划程序

按 `Win + R`，输入 `taskschd.msc`，回车。左边是「任务计划程序库」，可以右键 →「新文件夹」建一个「通知助手」文件夹，把自己的任务和 Windows 自带的分开。选中这个文件夹，在右边的「操作」窗格点 **「创建任务…」**（不要用「创建基本任务…」，它的向导里没有「不管用户是否登录都要运行」等选项，⚠ 未实机验证）。

![「创建任务」对话框里要改的地方](images/ch32-02-创建任务的设置示意图.png)

示意图，实际界面以 Windows 为准。

### ① 常规

| 项 | 填什么 | 为什么 |
|---|---|---|
| 名称 | `通知助手-发送通知` | 以后在列表里找它 |
| 运行任务时，请使用下列用户帐户 | 「更改用户或组…」选一个专门的账号，例如 `DOMAIN\svc-wecom` | 不要用你自己的账号：你改密码、离职，任务就停了 |
| **不管用户是否登录都要运行** | 选这个 | 选「只在用户登录时运行」，服务器没人登录时任务不运行。保存时要输入这个账号的密码 |
| 不存储密码 | 不勾 | 勾了以后任务只能访问本机资源，SQL Server 在另一台电脑上、用 Windows 身份验证时会连不上（⚠ 未实机验证） |
| 使用最高权限运行 | 不勾 | 程序只写自己的 logs 文件夹、读写数据库，不需要管理员权限 |

这个账号要能做三件事：写 `D:\wecom-msg\publish\Ch32Demo\logs`（在文件夹「属性 → 安全」里给它「修改」权限，⚠ 未实机验证）；登录 SQL Server（连接串是 `Integrated Security=True` 时，要在 SQL Server 里给这个 Windows 账号建登录名并授权 `WeComDemo` 库，第 14 章）；作为批处理作业登录（本地安全策略里的一项权限，域策略可能限制，找管理员，⚠ 未实机验证）。

### ② 触发器

点「新建…」：开始任务选「按预定计划」，选「每天」，开始时间 **`8:05:00`**，每隔 1 天发生一次，勾「已启用」。

**为什么是 8:05，不是 8:00？** 官方文档的调用建议：大部分企业应用在每小时的 0 分或 30 分推送消息，容易资源挤占、投递不及时，建议避开这两个时间点（[发送应用消息](https://developer.work.weixin.qq.com/document/path/90236)，内容已转述；第 29 章讲过）。8:05 离上班时间近，又避开了整点。要一天发两次，再加一个 13:05 的触发器。

### ③ 操作

点「新建…」：

| 项 | 填什么 |
|---|---|
| 操作 | 启动程序 |
| 程序或脚本 | `D:\wecom-msg\publish\Ch32Demo\Ch32Demo.exe`（点「浏览…」选，不容易写错） |
| 添加参数(可选) | 空着 |
| **起始于(可选)** | `D:\wecom-msg\publish\Ch32Demo` |

「起始于」就是任务给程序设的**当前目录**。程序里的相对路径（例如 `"logs"`）都是相对当前目录的。不填的话，当前目录一般是 `C:\Windows\System32`（⚠ 未实机验证）。

![相对路径跟着「当前目录」走，AppContext.BaseDirectory 跟着 exe 走](images/ch32-03-起始于和日志位置.png)

本章的程序不读配置文件，日志路径用的是 `AppContext.BaseDirectory`（exe 所在的文件夹），所以**填不填「起始于」都能正常运行**（32.6 节改坏 1 实测了用相对路径会怎样）。仍然建议填上：以后程序里有人加了一个相对路径，不会出事。「起始于」里不要加引号，即使路径里有空格（⚠ 未实机验证）。

### ④ 条件和设置

| 选项卡 | 项 | 填什么 | 为什么 |
|---|---|---|---|
| 条件 | 只有在计算机使用交流电源时才启动此任务 | 在笔记本上测试时不勾 | 默认勾着，拔了电源任务就不跑 |
| 设置 | 如果任务运行时间超过以下时间，停止任务 | 勾上，`1 小时` | 万一程序卡住，不会一直占着 |
| 设置 | 如果此任务已经运行，以下规则适用 | **请勿启动新实例** | 上一次还没跑完、又到了触发时间（例如你手动运行时正好赶上 8:05），两个进程会读到同样的待发通知，每条发两遍（第 30 章踩坑） |

点「确定」，输入账号密码，任务就建好了。在任务上右键 →「运行」，马上运行一次，不用等到 8:05。

### 用命令行建任务：schtasks.exe（⚠ 未实机验证）

服务器多、要重复部署时，用管理员身份打开命令提示符：

```
C:\> schtasks /Create /TN "通知助手\发送通知" /TR "D:\wecom-msg\publish\Ch32Demo\Ch32Demo.exe" /SC DAILY /ST 08:05 /RU DOMAIN\svc-wecom /RP *
```

| 参数 | 意思 |
|---|---|
| `/TN "通知助手\发送通知"` | 任务名，`\` 前面是文件夹 |
| `/TR "…\Ch32Demo.exe"` | 要运行的程序 |
| `/SC DAILY /ST 08:05` | 每天 8:05 |
| `/RU DOMAIN\svc-wecom /RP *` | 用这个账号运行，`/RP *` 让它提示你输入密码（不把密码写在命令里）。有密码的任务就是「不管用户是否登录都要运行」 |

其他常用的写法：

```
C:\> schtasks /Run /TN "通知助手\发送通知"
C:\> schtasks /Query /TN "通知助手\发送通知" /V /FO LIST
C:\> schtasks /Delete /TN "通知助手\发送通知" /F
```

分别是马上运行一次、查看详细信息（里面有「上次运行时间」「上次结果」）、删除任务。

schtasks **没有设置「起始于」的参数**，建出来的任务当前目录不是 exe 所在的文件夹。本章程序用 `AppContext.BaseDirectory`，不受影响。「请勿启动新实例」是新建任务的默认值（⚠ 未核实），建好后可以在界面里确认一下。

## 32.5 怎样看运行结果

定时运行时，控制台窗口不会出现（选了「不管用户是否登录都要运行」时程序在后台运行，⚠ 未实机验证），`Console.WriteLine` 的输出没人看得到。看结果有三个地方：

| 地方 | 能看到什么 | 什么时候看 |
|---|---|---|
| 任务列表里的「上次运行时间」「上次运行结果」 | 最近一次什么时候跑的、退出码 | 每天扫一眼 |
| 日志文件 `logs\send-日期.log` | 每次运行发了哪些通知、失败的 errmsg | 退出码不是 0，或有人说没收到 |
| `dbo.Notice`、`dbo.NoticeSendLog` | 每条通知的状态和发送历史（第 30、31 章） | 查某一条通知 |

### 日志文件

| 代码 | 作用 |
|---|---|
| `Path.Combine(AppContext.BaseDirectory, "logs")` | exe 所在文件夹下的 logs，和当前目录无关 |
| `Directory.CreateDirectory(logDir)` | 文件夹不存在就建，存在就什么都不做 |
| `$"send-{DateTime.Now:yyyyMMdd}.log"` | 每天一个文件，例如 `send-20261217.log`，按日期好找，单个文件不会无限变大 |
| `File.AppendAllText` | 追加到文件末尾，文件不存在就新建。同一天手动多跑几次，都追加在同一个文件里 |
| 每行开头的时间 | 多次运行的输出在一个文件里，靠时间分开；每条之间相差 2 秒，就是 `Task.Delay(2000)` |
| `void Log(string text)` | 写在顶级语句里的本地函数，能直接用上面的 `logFile` 变量 |

日志不会自动删除，一天几十行，一年也就几 MB。要自动清理，见练习 2。

### 退出码

**白话定义**：退出码（exit code）是程序结束时交给操作系统的一个整数。约定 0 表示正常，非 0 表示有问题，具体数字的意思由程序自己定。任务计划程序把它显示在「上次运行结果」里。

本章的约定：

| 退出码 | 意思 | 代码里在哪 |
|---|---|---|
| 0 | 程序正常跑完。个别通知失败也算 0，失败的看日志和发送记录 | 最后一行 `return 0;` |
| 1 | 没能开始发送：环境变量没设，或取不到 access_token（企业 ID、Secret 不对，IP 不在可信IP里） | 两处 `return 1;` |
| 其他 | 程序崩溃（例如数据库连不上），由 .NET 运行时决定 | 32.6 节改坏 3 |

**为什么个别通知失败不返回非 0？** 81013、82001 这些要人去改数据，程序重跑也没用；如果每次都返回非 0，「上次运行结果」天天是红的，大家就不看了。想让「有通知最后没发出去」也在任务列表里显示出来，见练习 1。

在顶级语句里返回退出码：只要出现一个 `return 数字;`，编译器就把入口方法生成为返回 `int`，这时**所有的 `return` 都要带数字**，第 30 章那种不带数字的 `return;` 会编译报错 CS0126。

「上次运行结果」里显示的是十六进制（⚠ 未实机验证）：

| 显示 | 意思 |
|---|---|
| 操作成功完成。(0x0) | 退出码 0 |
| (0x1) | 退出码 1：看日志的最后一行 |
| (0xE0434352) | .NET 程序因为没处理的异常崩溃了（这个数是 Windows 上 .NET 异常的代码），看日志里的「程序异常结束」 |
| 任务正在运行。(0x41301) | 还没跑完 |
| 任务尚未运行。(0x41303) | 建好后还没到触发时间 |

「历史记录」选项卡默认可能是关闭的，在右边「操作」窗格点「启用所有任务历史记录」才会记录每次运行（⚠ 未实机验证）。

## 32.6 改坏一处试试

### 改坏 1：日志用相对路径，从别的文件夹启动

把日志文件夹那一行改成相对路径：

```csharp
string logDir = "logs";
```

发布到 `publish/Ch32Demo`，再到另一个文件夹 `other` 里运行它，模拟「任务没填起始于」（Linux 沙箱实测，没设环境变量，程序很快结束）：

```
$ cd other
$ ../publish/Ch32Demo/Ch32Demo
2026-12-17 00:43:10 开始运行
2026-12-17 00:43:10 没有设置环境变量 WECOM_SECRET 或 WECOM_DB，不发送
$ echo $?
1
$ ls -R /projects/sandbox/.tools/work/g8bad/other
/projects/sandbox/.tools/work/g8bad/other:
logs

/projects/sandbox/.tools/work/g8bad/other/logs:
send-20261217.log
```

`publish/Ch32Demo` 下面没有 logs 文件夹，日志写到了当前目录 `other/logs` 里。换成 Windows 任务计划程序，当前目录是 `C:\Windows\System32` 时：普通账号没有写权限，程序在 `Directory.CreateDirectory` 就崩溃，一行日志都没有；有权限的话，日志跑到 System32 下面，你在 exe 旁边永远找不到（⚠ 未实机验证）。

用原来的 `AppContext.BaseDirectory` 写法，同样在 `other` 里运行（实测）：日志在 `publish/Ch32Demo/logs/send-20261217.log`，`other` 里什么都没有。

### 改坏 2：服务器上忘了设环境变量

不改代码，在没有设 `WECOM_SECRET`、`WECOM_DB` 的环境里运行发布出来的程序，就是上面改坏 1 的输出：

```
2026-12-17 00:47:20 开始运行
2026-12-17 00:47:20 没有设置环境变量 WECOM_SECRET 或 WECOM_DB，不发送
退出码 1
```

日志里写得清清楚楚，「上次运行结果」是 0x1。环境变量设在了 A 账号、任务用 B 账号运行，也是这个结果。如果代码里没有这个检查，Secret 是空字符串，取 token 时才失败，日志里只有一段取 token 失败的 JSON（模拟接口返回 41004「缺少 secret 参数」，真实服务器 ⚠ 未实测），要想一会儿才明白是怎么回事。

### 改坏 3：数据库连不上

把 `WECOM_DB` 设成一个连不上的地址（`Server=127.0.0.1,1;…;Connect Timeout=3;`，本机 1 号端口没有 SQL Server），运行（模拟接口实测，异常信息很长，中间省略）：

```
2026-12-17 00:43:22 开始运行
2026-12-17 00:43:25 程序异常结束：Microsoft.Data.SqlClient.SqlException (0x80131904): A network-related or instance-specific error occurred while establishing a connection to SQL Server. The server was not found or was not accessible. ……
 ---> System.Net.Sockets.SocketException (0x80004005): Success
   ……
   at Microsoft.Data.SqlClient.SqlConnection.Open()
   at Program.<Main>$(String[] args) in /tmp/wecomrun.fYEu/Program.cs:line 43
   at Program.<Main>(String[] args)
ClientConnectionId:00000000-0000-0000-0000-000000000000
Unhandled exception. Microsoft.Data.SqlClient.SqlException (0x80131904): A network-related or instance-specific error ……
[exit 134]
```

| 现象 | 说明 |
|---|---|
| 「程序异常结束：」那一段在日志文件里也有 | `UnhandledException` 事件在进程结束前执行了 `Log`。没有这一行的话，日志里只有「开始运行」，原因只出现在看不见的控制台上 |
| `line 43` | 第 43 行是 `conn.Open()` |
| 后面又打了一遍 `Unhandled exception.` | 这是 .NET 运行时自己输出到控制台的，定时运行时没人看到 |
| 退出码 134 | Linux 上的值。Windows 上一般是 0xE0434352（⚠ 未实机验证） |
| 通知一条都没动 | 修好连接串，下次运行照常发送 |

Windows 中文版上 SqlException 的信息一般是中文（「在与 SQL Server 建立连接时出现与网络相关的或特定于实例的错误」，⚠ 未实机验证）。

### 真实服务器（✅ 真实服务器）

本章程序连真实服务器（示例企业 ID 是假的），日志里记下取 token 失败，退出码 1（实测，`[exit 1]` 是沙箱运行脚本打印的退出码）：

```
2026-12-17 00:44:01 开始运行
2026-12-17 00:44:02 取 access_token 失败：{"errcode":40013,"errmsg":"invalid corpid, hint: [1797468242351092002791251], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
[exit 1]
```

## 32.7 出错了怎么办

| 现象 | 原因 | 处理办法 | 实测 |
|---|---|---|---|
| 0x1，日志「没有设置环境变量」 | 环境变量没设，或设在了别的账号上，或设了以后还没生效 | 32.2 节：用运行任务的账号设；不行就注销或重启后再试 | ✅ 沙箱实测；⚠ 任务计划程序未实机验证 |
| 0x1，日志里 40013 / 40001 | 企业 ID / Secret 不对 | 第 2 章核对；Secret 重置过就更新环境变量 | ✅ 真实服务器（40013）；40001 模拟接口（第 5 章），⚠ 真实服务器未实测 |
| 0x1，日志里 60020 | 服务器的公网 IP 不在企业可信IP里。开发电脑能用、服务器不能用，多半是这个 | 第 4 章：把服务器的出口 IP 加进去 | 模拟接口（第 4 章）；⚠ 真实服务器未实测 |
| 0xE0434352，日志里「程序异常结束」 | 数据库连不上、账号没有数据库权限等 | 按异常信息处理 | ✅ 沙箱实测（Linux 退出码 134）；⚠ Windows 未实机验证 |
| 上次运行结果不是 0x0，也没有日志文件 | 日志文件夹没有写权限；或者程序根本没启动（找不到 exe、没装 .NET 运行时） | 给运行任务的账号 logs 文件夹的修改权限；装 .NET 10 运行时 | ⚠ 未实机验证 |
| 日志出现在 System32 下面 | 日志用了相对路径，又没填「起始于」 | 用 `AppContext.BaseDirectory`（改坏 1） | ✅ 沙箱实测 |
| 任务一直「准备就绪」，从来没运行 | 触发器没启用；「只有在使用交流电源时才启动」 | 检查触发器和「条件」；右键「运行」试一次 | ⚠ 未实机验证 |
| 自己登录时正常，注销后不运行 | 选了「只在用户登录时运行」 | 改成「不管用户是否登录都要运行」 | ⚠ 未实机验证 |
| 连 SQL Server 报「用户 'DOMAIN\svc-wecom' 登录失败」或类似信息 | 运行任务的账号在 SQL Server 里没有登录名 | 建登录名并授权 `WeComDemo`；或改用 SQL 登录（第 14 章） | ⚠ 未实机验证 |
| 同一条通知收到两遍 | 两个进程同时在跑 | 「设置」里选「请勿启动新实例」 | ⚠ 未实机验证 |
| 0x0，但员工说没收到 | 程序正常，通知本身有问题（81013、invaliduser） | 看日志或第 31 章练习 1 的人工处理清单 | 模拟接口；⚠ 真实服务器未实测 |

---

## 🧱 类比

任务计划程序 + 发送程序像**写字楼的保洁排班**：

| 保洁排班 | 本章 |
|---|---|
| 物业的排班表：每天 8:05 打扫一遍（避开 8 点电梯高峰） | 触发器：每天 8:05（避开整点） |
| 保洁员拿着自己的工牌进楼，不管业主在不在 | 指定账号，「不管用户是否登录都要运行」 |
| 工具间的钥匙只发给保洁员本人，不贴在门上 | Secret 放在运行任务那个账号的环境变量里，不写在代码里 |
| 排班表写明「从 3 楼工具间出发」 | 「起始于」 |
| 不管从哪出发，都按门牌号找工具间 | `AppContext.BaseDirectory`：不管当前目录在哪，都按 exe 的位置找 logs |
| 每次巡完在登记本上签字、写备注 | 日志文件 |
| 交班时只报「正常」或「有问题」 | 退出码 0 / 1 |
| 上一班没扫完，下一班不进场 | 「请勿启动新实例」 |

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| Secret 出现在 Git 历史里 | 写在代码或 `launchSettings.json` 里提交了 | 用环境变量；`launchSettings.json` 加进 `.gitignore`。已经提交过的，到后台重置 Secret（删提交没用，历史里还在） |
| 在命令行里运行正常，放进任务计划程序就不行 | 当前目录、账号、环境变量三样都变了 | 日志用 `AppContext.BaseDirectory`；环境变量设在运行任务的账号上；手动「运行」一次看日志 |
| 定时运行失败，什么线索都没有 | 输出只在控制台；崩溃信息没进日志 | `Log` 同时写文件；订阅 `UnhandledException` |
| 整点发出的通知，有人隔了很久才收到 | 大家都在 0 分、30 分发，资源挤占（官方调用建议） | 触发时间设 8:05 这种 |
| 改成 `return 1;` 以后编译报 CS0126 | 顶级语句里有了 `return 数字;`，其他 `return;` 也要带数字 | 所有 return 都写数字 |
| 服务器上运行报找不到 .NET 运行时 | 依赖框架发布，服务器没装运行时 | 装 .NET 10 运行时，或用 `--self-contained true` |
| 只拷了 exe 到服务器，运行报找不到 dll | 依赖框架发布的 exe 离不开旁边的 dll | 整个发布文件夹一起拷 |

## 🎯 动手练习

### 练习 1：有通知最后没发出去，退出码返回 2

改本章程序：这次运行结束时，如果有通知**最后一次**发送失败（第 1 轮失败、第 2 轮重发成功的不算），日志里列出它们的编号，退出码返回 2；全部成功或没有要发的，返回 0。

**验收标准**：用第 30 章的测试数据运行，日志最后一行是「最后仍然失败的通知：4、6」，退出码是 2；在任务计划程序里会显示 (0x2)（⚠ 未实机验证）。

### 练习 2：自动删除 30 天以前的日志

每次运行时，删掉 logs 文件夹里最后修改时间在 30 天以前的 `send-*.log`，每删一个在日志里记一行。

**验收标准**：logs 里放一个最后修改时间是 2026-11-01 的 `send-20261101.log` 和一个 2026-12-10 的 `send-20261210.log`，2026-12-17 运行后，前一个被删除，后一个还在，日志里有「删除旧日志 send-20261101.log」。

卡住了看文末参考答案。

## 📌 一句话总结

发布成 exe，Secret 放环境变量，任务计划程序每天 8:05 运行，日志和退出码看结果。

## 下一章

本书正文到这里结束。全书用到的接口和错误码，整理在 [附录 A 接口速查表](appendix-a-api-list.md) 和 [附录 B 错误码速查](appendix-b-errcodes.md)；要接收员工的回复、做按钮交互卡片，见 [附录 D 用时再查](appendix-d-callback.md)。

---

<!-- 以下是参考答案，先自己动手 -->


































## 参考答案

### 练习 1 参考答案

思路：用一个 `HashSet<int>` 记「最后一次失败的通知」：失败时加进去，成功时拿出来。第 31 章的重发在同一次运行里进行，第 1 轮失败、第 2 轮成功的通知，最后不在集合里。

```csharp
// Ch32Demo\Program.cs（练习 1：这次运行里有通知最后还是失败，退出码返回 2）
using System.Data;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）。企业 ID 不是机密，可以写在代码里
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）
// Secret 和连接串不写在代码里，从环境变量读（32.2 节）
string secret = Environment.GetEnvironmentVariable("WECOM_SECRET") ?? "";
string connStr = Environment.GetEnvironmentVariable("WECOM_DB") ?? "";
int maxRetry = 3;                       // 最多重发 3 次（第 31 章）
int waitSeconds = 10;                   // 每一轮之间等几秒再重发

// 日志放在 exe 所在文件夹的 logs 里，每天一个文件。用 AppContext.BaseDirectory，不受「起始于」影响（32.4 节）
string logDir = Path.Combine(AppContext.BaseDirectory, "logs");
Directory.CreateDirectory(logDir);
string logFile = Path.Combine(logDir, $"send-{DateTime.Now:yyyyMMdd}.log");
void Log(string text)
{
    string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {text}";
    Console.WriteLine(line);
    File.AppendAllText(logFile, line + Environment.NewLine);
}
// 没有 catch 住的异常（例如数据库连不上）也写进日志，否则定时运行时谁也看不到
AppDomain.CurrentDomain.UnhandledException += (_, e) => Log($"程序异常结束：{e.ExceptionObject}");

Log("开始运行");
if (secret == "" || connStr == "") { Log("没有设置环境变量 WECOM_SECRET 或 WECOM_DB，不发送"); return 1; }

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/"), Timeout = TimeSpan.FromSeconds(10) };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Log($"取 access_token 失败：{tokenJson.ToJsonString(json)}"); return 1; }
string token = (string)tokenJson["access_token"]!;

using var conn = new SqlConnection(connStr);
conn.Open();

// ② 选出要发的通知：新的 + 可以重发的（第 31 章）
string selectSql = """
    SELECT n.NoticeId, n.Title, n.Content, n.ToUser, n.ToParty, s.SendCount
    FROM dbo.Notice AS n
    CROSS APPLY (SELECT COUNT(*) AS SendCount FROM dbo.NoticeSendLog AS l WHERE l.NoticeId = n.NoticeId) AS s
    OUTER APPLY (SELECT TOP 1 l.ErrCode FROM dbo.NoticeSendLog AS l WHERE l.NoticeId = n.NoticeId ORDER BY l.LogId DESC) AS last
    WHERE n.Status = 0
       OR (n.Status = 2
           AND s.SendCount <= @MaxRetry
           AND last.ErrCode IN (-1, -99, 40014, 42001, 45009))
    ORDER BY n.NoticeId
    """;

int okCount = 0, failCount = 0;
var failedIds = new HashSet<int>();     // 这次运行里最后一次发送失败的通知
bool needNewToken = false;
for (int round = 1; round <= maxRetry + 1; round++)
{
    var notices = new DataTable();
    var adapter = new SqlDataAdapter(selectSql, conn);
    adapter.SelectCommand.Parameters.AddWithValue("@MaxRetry", maxRetry);
    adapter.Fill(notices);
    if (notices.Rows.Count == 0) break;
    if (round > 1)
    {
        Log($"等 {waitSeconds} 秒再重发");
        await Task.Delay(waitSeconds * 1000);
    }
    if (needNewToken)
    {
        tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
        if ((int)tokenJson!["errcode"]! != 0) { Log($"取 access_token 失败：{tokenJson.ToJsonString(json)}"); return 1; }
        token = (string)tokenJson["access_token"]!;
        needNewToken = false;
        Log("已重新取 access_token");
    }
    Log($"第 {round} 轮：要发送的通知 {notices.Rows.Count} 条");

    foreach (DataRow n in notices.Rows)
    {
        int noticeId = (int)n["NoticeId"];
        int times = (int)n["SendCount"] + 1;
        string toUser = n["ToUser"] as string ?? "";
        string toParty = n["ToParty"] as string ?? "";

        var body = new JsonObject
        {
            ["msgtype"] = "text",
            ["agentid"] = agentId,
            ["text"] = new JsonObject { ["content"] = $"【{n["Title"]}】\n{n["Content"]}" },
            ["enable_duplicate_check"] = 1,
            ["duplicate_check_interval"] = 14400,
        };
        if (toUser != "") body["touser"] = toUser;
        if (toParty != "") body["toparty"] = toParty;

        int errcode;
        string errmsg;
        JsonNode? result = null;
        try
        {
            var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", body, json);
            result = await resp.Content.ReadFromJsonAsync<JsonNode>();
            errcode = (int)result!["errcode"]!;
            errmsg = (string)result["errmsg"]!;
        }
        catch (HttpRequestException ex)
        {
            errcode = -99;
            errmsg = "网络错误：" + ex.Message;
        }
        catch (TaskCanceledException)
        {
            errcode = -99;
            errmsg = $"超时：{http.Timeout.TotalSeconds} 秒内没有收到返回";
        }

        var cmd = new SqlCommand("""
            SET XACT_ABORT ON;
            BEGIN TRAN;
            INSERT INTO dbo.NoticeSendLog (NoticeId, ErrCode, ErrMsg, MsgId, InvalidUser, InvalidParty, InvalidTag, UnlicensedUser)
            VALUES (@NoticeId, @ErrCode, LEFT(@ErrMsg, 500), @MsgId, @InvalidUser, @InvalidParty, @InvalidTag, @UnlicensedUser);
            UPDATE dbo.Notice SET Status = @Status WHERE NoticeId = @NoticeId;
            COMMIT;
            """, conn);
        cmd.Parameters.AddWithValue("@NoticeId", noticeId);
        cmd.Parameters.AddWithValue("@ErrCode", errcode);
        cmd.Parameters.AddWithValue("@ErrMsg", errmsg);
        cmd.Parameters.AddWithValue("@MsgId", Db(result, "msgid"));
        cmd.Parameters.AddWithValue("@InvalidUser", Db(result, "invaliduser"));
        cmd.Parameters.AddWithValue("@InvalidParty", Db(result, "invalidparty"));
        cmd.Parameters.AddWithValue("@InvalidTag", Db(result, "invalidtag"));
        cmd.Parameters.AddWithValue("@UnlicensedUser", Db(result, "unlicenseduser"));
        cmd.Parameters.AddWithValue("@Status", errcode == 0 ? 1 : 2);
        cmd.ExecuteNonQuery();

        if (errcode == 0)
        {
            okCount++;
            failedIds.Remove(noticeId);       // 重发成功了，从失败名单里拿掉
            Log($"  通知 {noticeId}【{n["Title"]}】第 {times} 次发送：成功，msgid：{result!["msgid"]}");
            foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
                if ($"{result[key]}" != "") Log($"      {key}：{result[key]}");
        }
        else
        {
            failCount++;
            failedIds.Add(noticeId);
            Log($"  通知 {noticeId}【{n["Title"]}】第 {times} 次发送：失败 {errcode}：{errmsg}");
        }

        if (errcode is 40014 or 42001) { needNewToken = true; break; }
        await Task.Delay(2000);
    }
}
Log($"运行结束，成功 {okCount} 次，失败 {failCount} 次");
if (failedIds.Count > 0)
{
    Log($"最后仍然失败的通知：{string.Join("、", failedIds)}");
    return 2;   // 2：程序跑完了，但有通知没发出去，要人看一下
}
return 0;

static object Db(JsonNode? result, string key)
{
    string s = $"{result?[key]}";
    return s == "" ? DBNull.Value : s;
}
```

用第 30 章的测试数据运行（模拟接口 + SQL Server 实测，节选最后几行）：

```
2026-12-17 00:44:39   通知 5【客户回访】第 1 次发送：成功，msgid：MOCK_MSG_000003_vcT8gGc7dFb4bxT35ONjBDz9
2026-12-17 00:44:39       invaliduser：sunqi
2026-12-17 00:44:41   通知 6【没填接收人】第 1 次发送：失败 82001：All touser & toparty & totag invalid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=82001
2026-12-17 00:44:43 运行结束，成功 3 次，失败 2 次
2026-12-17 00:44:43 最后仍然失败的通知：4、6
[exit 2]
```

`HashSet` 加同一个编号两次只算一个，`Remove` 一个不存在的编号也不报错，所以不用先判断。通知 5 成功了但 invaliduser 有孙七，不算失败（第 30 章：errcode 是 0 就是已发送）。

### 练习 2 参考答案

思路：`Directory.GetFiles(logDir, "send-*.log")` 只列出本程序写的日志，别人放在这个文件夹里的文件不会被删；按 `File.GetLastWriteTime` 判断，不按文件名里的日期解析，写法最短。放在「开始运行」之后，删了哪些也记进当天的日志。

```csharp
// Ch32Demo\Program.cs（练习 2：每次运行时删掉 30 天以前的日志文件）
using System.Data;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）。企业 ID 不是机密，可以写在代码里
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）
// Secret 和连接串不写在代码里，从环境变量读（32.2 节）
string secret = Environment.GetEnvironmentVariable("WECOM_SECRET") ?? "";
string connStr = Environment.GetEnvironmentVariable("WECOM_DB") ?? "";
int maxRetry = 3;                       // 最多重发 3 次（第 31 章）
int waitSeconds = 10;                   // 每一轮之间等几秒再重发

// 日志放在 exe 所在文件夹的 logs 里，每天一个文件。用 AppContext.BaseDirectory，不受「起始于」影响（32.4 节）
string logDir = Path.Combine(AppContext.BaseDirectory, "logs");
Directory.CreateDirectory(logDir);
string logFile = Path.Combine(logDir, $"send-{DateTime.Now:yyyyMMdd}.log");
void Log(string text)
{
    string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {text}";
    Console.WriteLine(line);
    File.AppendAllText(logFile, line + Environment.NewLine);
}
// 没有 catch 住的异常（例如数据库连不上）也写进日志，否则定时运行时谁也看不到
AppDomain.CurrentDomain.UnhandledException += (_, e) => Log($"程序异常结束：{e.ExceptionObject}");

Log("开始运行");
// 删掉 30 天以前的日志：只删本程序自己写的 send-*.log，按最后修改时间判断
foreach (string f in Directory.GetFiles(logDir, "send-*.log"))
{
    if (File.GetLastWriteTime(f) < DateTime.Now.AddDays(-30))
    {
        File.Delete(f);
        Log($"删除旧日志 {Path.GetFileName(f)}");
    }
}

if (secret == "" || connStr == "") { Log("没有设置环境变量 WECOM_SECRET 或 WECOM_DB，不发送"); return 1; }

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/"), Timeout = TimeSpan.FromSeconds(10) };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Log($"取 access_token 失败：{tokenJson.ToJsonString(json)}"); return 1; }
string token = (string)tokenJson["access_token"]!;

using var conn = new SqlConnection(connStr);
conn.Open();

// ② 选出要发的通知：新的 + 可以重发的（第 31 章）
string selectSql = """
    SELECT n.NoticeId, n.Title, n.Content, n.ToUser, n.ToParty, s.SendCount
    FROM dbo.Notice AS n
    CROSS APPLY (SELECT COUNT(*) AS SendCount FROM dbo.NoticeSendLog AS l WHERE l.NoticeId = n.NoticeId) AS s
    OUTER APPLY (SELECT TOP 1 l.ErrCode FROM dbo.NoticeSendLog AS l WHERE l.NoticeId = n.NoticeId ORDER BY l.LogId DESC) AS last
    WHERE n.Status = 0
       OR (n.Status = 2
           AND s.SendCount <= @MaxRetry
           AND last.ErrCode IN (-1, -99, 40014, 42001, 45009))
    ORDER BY n.NoticeId
    """;

int okCount = 0, failCount = 0;
bool needNewToken = false;
for (int round = 1; round <= maxRetry + 1; round++)
{
    var notices = new DataTable();
    var adapter = new SqlDataAdapter(selectSql, conn);
    adapter.SelectCommand.Parameters.AddWithValue("@MaxRetry", maxRetry);
    adapter.Fill(notices);
    if (notices.Rows.Count == 0) break;
    if (round > 1)
    {
        Log($"等 {waitSeconds} 秒再重发");
        await Task.Delay(waitSeconds * 1000);
    }
    if (needNewToken)
    {
        tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
        if ((int)tokenJson!["errcode"]! != 0) { Log($"取 access_token 失败：{tokenJson.ToJsonString(json)}"); return 1; }
        token = (string)tokenJson["access_token"]!;
        needNewToken = false;
        Log("已重新取 access_token");
    }
    Log($"第 {round} 轮：要发送的通知 {notices.Rows.Count} 条");

    foreach (DataRow n in notices.Rows)
    {
        int noticeId = (int)n["NoticeId"];
        int times = (int)n["SendCount"] + 1;
        string toUser = n["ToUser"] as string ?? "";
        string toParty = n["ToParty"] as string ?? "";

        var body = new JsonObject
        {
            ["msgtype"] = "text",
            ["agentid"] = agentId,
            ["text"] = new JsonObject { ["content"] = $"【{n["Title"]}】\n{n["Content"]}" },
            ["enable_duplicate_check"] = 1,
            ["duplicate_check_interval"] = 14400,
        };
        if (toUser != "") body["touser"] = toUser;
        if (toParty != "") body["toparty"] = toParty;

        int errcode;
        string errmsg;
        JsonNode? result = null;
        try
        {
            var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", body, json);
            result = await resp.Content.ReadFromJsonAsync<JsonNode>();
            errcode = (int)result!["errcode"]!;
            errmsg = (string)result["errmsg"]!;
        }
        catch (HttpRequestException ex)
        {
            errcode = -99;
            errmsg = "网络错误：" + ex.Message;
        }
        catch (TaskCanceledException)
        {
            errcode = -99;
            errmsg = $"超时：{http.Timeout.TotalSeconds} 秒内没有收到返回";
        }

        var cmd = new SqlCommand("""
            SET XACT_ABORT ON;
            BEGIN TRAN;
            INSERT INTO dbo.NoticeSendLog (NoticeId, ErrCode, ErrMsg, MsgId, InvalidUser, InvalidParty, InvalidTag, UnlicensedUser)
            VALUES (@NoticeId, @ErrCode, LEFT(@ErrMsg, 500), @MsgId, @InvalidUser, @InvalidParty, @InvalidTag, @UnlicensedUser);
            UPDATE dbo.Notice SET Status = @Status WHERE NoticeId = @NoticeId;
            COMMIT;
            """, conn);
        cmd.Parameters.AddWithValue("@NoticeId", noticeId);
        cmd.Parameters.AddWithValue("@ErrCode", errcode);
        cmd.Parameters.AddWithValue("@ErrMsg", errmsg);
        cmd.Parameters.AddWithValue("@MsgId", Db(result, "msgid"));
        cmd.Parameters.AddWithValue("@InvalidUser", Db(result, "invaliduser"));
        cmd.Parameters.AddWithValue("@InvalidParty", Db(result, "invalidparty"));
        cmd.Parameters.AddWithValue("@InvalidTag", Db(result, "invalidtag"));
        cmd.Parameters.AddWithValue("@UnlicensedUser", Db(result, "unlicenseduser"));
        cmd.Parameters.AddWithValue("@Status", errcode == 0 ? 1 : 2);
        cmd.ExecuteNonQuery();

        if (errcode == 0)
        {
            okCount++;
            Log($"  通知 {noticeId}【{n["Title"]}】第 {times} 次发送：成功，msgid：{result!["msgid"]}");
            foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
                if ($"{result[key]}" != "") Log($"      {key}：{result[key]}");
        }
        else
        {
            failCount++;
            Log($"  通知 {noticeId}【{n["Title"]}】第 {times} 次发送：失败 {errcode}：{errmsg}");
        }

        if (errcode is 40014 or 42001) { needNewToken = true; break; }
        await Task.Delay(2000);
    }
}
Log($"运行结束，成功 {okCount} 次，失败 {failCount} 次");
return 0;   // 0：程序正常跑完（个别通知失败也算，失败的看日志和发送记录）

static object Db(JsonNode? result, string key)
{
    string s = $"{result?[key]}";
    return s == "" ? DBNull.Value : s;
}
```

实测：在 logs 里先放好两个旧文件（`touch -d` 改最后修改时间），不设环境变量运行，程序删完旧日志就因为缺环境变量结束：

```
2026-12-17 00:45:09 开始运行
2026-12-17 00:45:09 删除旧日志 send-20261101.log
2026-12-17 00:45:09 没有设置环境变量 WECOM_SECRET 或 WECOM_DB，不发送
[exit 1]
```

运行后的 logs 文件夹：

```
-rw-r--r--. 1 root 64321   4 2026-12-10 send-20261210.log
-rw-r--r--. 1 root 64321 170 2026-12-17 send-20261217.log
```

send-20261101.log 被删掉了，7 天前的 send-20261210.log 还在，当天的 send-20261217.log 是这次运行写的。在 Windows 上，运行任务的账号要有 logs 文件夹的「修改」权限才能删除文件（⚠ 未实机验证）。
