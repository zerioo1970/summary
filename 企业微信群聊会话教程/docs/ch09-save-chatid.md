# 第 9 章 把 chatid 存进 SQL Server

## 这一章解决什么问题

第 7、8 章建群成功后，chatid 只是打印在屏幕上。关掉窗口，它就没了。企业微信没有「列出这个应用建过的全部群」的接口，管理后台和手机上也看不到 chatid。所以建群成功的那一刻，程序就要把 chatid 记下来。

这一章在 SQL Server 里建一张 `dbo.WeComAppChat` 表，用你熟悉的 ADO.NET 写法，**建群成功后马上把 chatid 写进去**。后面的章节（查群、改群、发消息、停用群）都从这张表里取 chatid。

## 开始之前

- 前面几章你已经会了：
  - 第 7 章：用 `appchat/create` 建群，返回里有 chatid；
  - 第 8 章：自己指定 chatid，例如 `proj2027001`，以及 86215「会话ID已经存在」。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK，再加一个 **SQL Server**（2019 以上任何版本，Express 版也行）和 **SSMS**（SQL Server Management Studio，用来建库、执行脚本）。
- 本章预计用时：60 分钟。

本章的新概念有两个：**建群成功后立即写库**、**`Microsoft.Data.SqlClient`**（新的 SQL Server 驱动包）。`SqlConnection`、`SqlCommand`、参数化查询你在 WebForm 里天天用，不算新概念。

> ⚠ 第 2 步的程序会在你的企业里真的建群（第 7 章讲过，建了不能用接口解散）。连真实企业测试时，chatid 加个后缀，比如 `proj2027001t1`。

---

## 9.1 为什么一定要存

| 想做的事 | 需要什么 | 不存 chatid 会怎样 |
|---|---|---|
| 往群里发消息（第 19 章起） | chatid | 发不了 |
| 查群成员、加人、踢人（第 11–17 章） | chatid | 做不了 |
| 盘点「程序建过哪些群」（第 12 章） | 全部 chatid | 没有接口能列出来 |
| 在手机或管理后台找到 chatid | 无 | 都看不到 |

第 8 章自己指定 chatid 以后，知道项目编号就能算出 chatid。但算得出不等于知道这个群**建没建过、现在叫什么、还用不用**。这些只能靠自己记。

除了 chatid，表里还要记几样企业微信不替你记、或者你查起来很费事的东西：

![同一个群，两边各存了什么](images/ch09-01-表和企业微信两边的数据.png)

| 企业微信里有，表里也存一份 | 只在表里有 | 只在企业微信里有，不存 |
|---|---|---|
| chatid、群名、群主 | 用途说明、写库时间、在用还是停用 | 成员名单 |

成员名单不存，是因为它变得快（第 13、14 章加人踢人，手机上也能拉人），存了也很快不准；要用时调 `appchat/get` 现查（第 11 章），和数据库里的名单比对是第 17 章的事。群名和群主存一份，是为了页面显示、发通知时不用每次调接口（第 11 章 11.6 节）。它们也可能被人在手机上改，第 12 章定期查一遍写回来。

## 9.2 建表 dbo.WeComAppChat

### 表结构

| 列 | 类型 | 说明 |
|---|---|---|
| ChatId | `varchar(32)`，主键 | chatid 只有字母数字、最长 32 个字符（第 8 章），用 `varchar` 就够 |
| ChatName | `nvarchar(50)` | 群名最多 50 个字（第 7 章），有中文，用 `nvarchar` |
| OwnerId | `varchar(64)` | 群主的账号。企业微信的账号（userid）最长 64 个字符 |
| Purpose | `nvarchar(100)`，可以为空 | 用途说明，例如「2027年彩超新品项目」。企业微信里没有这一项 |
| CreateTime | `datetime2`，默认 `SYSDATETIME()` | 写库的时间。写库紧跟在建群之后，可以当建群时间用 |
| IsActive | `bit`，默认 1 | 1 在用，0 停用。接口不能解散群，群不用了就把它改成 0（第 18 章） |

全书用到这张表的章节都以这一节为准。

### 建表脚本

```sql
-- code\ch09\sql\01-create-table.sql（第 9 章：保存程序建的群）
-- 在 WeComDemo 库里执行。全书用到这张表的章节都以这个脚本为准。
IF OBJECT_ID(N'dbo.WeComAppChat', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.WeComAppChat
    (
        ChatId     varchar(32)   NOT NULL,                       -- 群 ID：只有字母数字，最长 32 个字符（第 8 章）
        ChatName   nvarchar(50)  NOT NULL,                       -- 群名：最多 50 个字，有中文，用 nvarchar
        OwnerId    varchar(64)   NOT NULL,                       -- 群主账号（userid 最长 64 个字符）
        Purpose    nvarchar(100) NULL,                           -- 用途说明，例如「2026 年超声项目」，可以不填
        CreateTime datetime2     NOT NULL DEFAULT SYSDATETIME(), -- 写库的时间，约等于建群时间
        IsActive   bit           NOT NULL DEFAULT 1,             -- 1 在用，0 停用（第 18 章）
        CONSTRAINT PK_WeComAppChat PRIMARY KEY (ChatId)          -- 主键起个名字，报错时一眼看出是哪张表
    );
END
```

| 写法 | 为什么 |
|---|---|
| `IF OBJECT_ID(...) IS NULL` | 脚本可以重复执行：表已经有了就什么也不做，不会报「数据库中已存在名为 … 的对象」 |
| `CONSTRAINT PK_WeComAppChat PRIMARY KEY` | 主键起个名字。不起名字，SQL Server 会生成 `PK__WeComApp__A9FBE7C6…` 这样的名字，报主键冲突时不好认（9.6 节改坏 3 能看到） |
| 没有 IDENTITY 列 | chatid 本身就是唯一的，直接做主键。和第 8 章「业务主键」的类比一致 |
| `CreateTime` 用 `datetime2` 不用 `datetime` | 新表推荐 `datetime2`：精度更高，范围更大。默认值在 SQL Server 这边生成，程序不用传 |

### 在 SSMS 里建库、执行脚本（⚠ SSMS 界面未实机验证）

| 步骤 | 操作 |
|---|---|
| 1 | 打开 SSMS，「连接到服务器」：服务器名称写 `.`（Express 版写 `.\SQLEXPRESS`），身份验证选「Windows 身份验证」，点「连接」 |
| 2 | 左边「对象资源管理器」里，右键「数据库」→「新建数据库」，数据库名称写 `WeComDemo`，点「确定」 |
| 3 | 先把上面的脚本存成 `D:\wecom-chat\01-create-table.sql`（记事本另存为时编码选 UTF-8，注释里的中文才不会乱码）。菜单「文件」→「打开」→「文件」，选这个文件；或者点工具栏的「新建查询」，把上面的脚本直接粘进去 |
| 4 | 工具栏左边的数据库下拉框选 `WeComDemo`（默认是 `master`，选错了表会建到 master 里） |
| 5 | 按 F5（或点工具栏的「执行」），下面的「消息」窗口显示「命令已成功完成」 |
| 6 | 对象资源管理器里展开 `WeComDemo` →「表」，右键「刷新」，能看到 `dbo.WeComAppChat` |

第 4 步最容易漏。也可以在脚本最前面加一行 `USE WeComDemo;`，就不用管下拉框了。

不想点界面的话，用命令行的 sqlcmd 也行（⚠ Windows 上未实机验证，沙箱里用 SQL 登录执行过同样的脚本）：

```
PS D:\wecom-chat> sqlcmd -S . -E -Q "CREATE DATABASE WeComDemo"
PS D:\wecom-chat> sqlcmd -S . -E -d WeComDemo -i 01-create-table.sql
```

`-E` 是用 Windows 身份验证，`-d` 指定库，`-i` 指定脚本文件。

### 检查表结构（实测）

沙箱里的 SQL Server 2022 执行脚本后，查 `sys.columns`（SQL Server 记录每张表有哪些列的系统视图）的结果。你可以在 SSMS 的查询窗口里执行同样的查询核对：

```sql
SELECT name, system_type_id, max_length, is_nullable FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.WeComAppChat');
```


```
name|system_type_id|max_length|is_nullable
----|--------------|----------|-----------
ChatId|167|32|0
ChatName|231|100|0
OwnerId|167|64|0
Purpose|231|200|1
CreateTime|42|8|0
IsActive|104|1|0
```

`ChatName` 的 `max_length` 是 100：`nvarchar` 每个字符占 2 个字节，50 个字就是 100 个字节，说明列的定义是对的。

## 9.3 第 1 步：安装 NuGet 包，连上数据库

### Microsoft.Data.SqlClient 是什么

**白话定义**：`Microsoft.Data.SqlClient` 是微软现在维护的 SQL Server 驱动，以 NuGet 包的形式发布。你在 WebForm 里用的是 .NET Framework 自带的 `System.Data.SqlClient`；.NET（Core）以后，微软把新功能都放进了这个新包，老的只修安全问题。

| | WebForm 里的 `System.Data.SqlClient` | 本书的 `Microsoft.Data.SqlClient` |
|---|---|---|
| 怎样得到 | .NET Framework 自带，加引用就行 | 装 NuGet 包 |
| 命名空间 | `using System.Data.SqlClient;` | `using Microsoft.Data.SqlClient;` |
| 类名和用法 | `SqlConnection`、`SqlCommand`、`SqlDataReader`、`Parameters.AddWithValue` | **完全一样** |
| 连接默认加密 | 不加密 | 加密（4.0 版起），所以连接串要加 `TrustServerCertificate=True`，见下文 |

也就是说，除了 `using` 那一行和连接串里多一段，代码和你写了 20 年的一样。

### 安装两个包

本书固定用这两个版本：

| 包 | 版本 | 为什么要装 |
|---|---|---|
| `Microsoft.Data.SqlClient` | 7.1.1 | SQL Server 驱动本身 |
| `System.Security.Cryptography.Pkcs` | 10.0.16 | 消除漏洞警告，原因看下面 |

**方法一：VS 2026 里装**（⚠ 界面未实机验证）：「解决方案资源管理器」里右键项目 `Ch09Demo` →「管理 NuGet 程序包」→「浏览」，搜索 `Microsoft.Data.SqlClient`，右边「版本」选 `7.1.1`，点「安装」，弹出许可协议点「我接受」。再用同样的办法装 `System.Security.Cryptography.Pkcs` 的 `10.0.16`。

**方法二：命令行**（实测）：

```
PS D:\wecom-chat\Ch09Demo> dotnet add package Microsoft.Data.SqlClient --version 7.1.1
PS D:\wecom-chat\Ch09Demo> dotnet add package System.Security.Cryptography.Pkcs --version 10.0.16
```

装好后，`Ch09Demo.csproj` 里多了两行（实测）：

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

</Project>
```

### 为什么要多装一个 Pkcs 包

只装 `Microsoft.Data.SqlClient` 7.1.1，编译时会出现这样的警告（沙箱实测，`dotnet build` 的输出，路径已省略）：

```
Ch09Demo.csproj : warning NU1902: Package 'System.Security.Cryptography.Pkcs' 9.0.18 has a known moderate severity vulnerability, https://github.com/advisories/GHSA-2fmv-rv2c-59x7
Ch09Demo.csproj : warning NU1903: Package 'System.Security.Cryptography.Pkcs' 9.0.18 has a known high severity vulnerability, https://github.com/advisories/GHSA-846f-f764-76mx
```

意思是：`Microsoft.Data.SqlClient` 依赖 `System.Security.Cryptography.Pkcs`，NuGet 顺带装上的是 9.0.18 版，这个版本有一个中危（NU1902）和一个高危（NU1903）的已知漏洞。用 `dotnet list package --include-transitive` 能看到这个「间接依赖」（实测）：

```
   > System.Security.Cryptography.Pkcs                          9.0.18
```

解决办法是在项目里**直接引用**一个修好了的版本。NuGet 的规则是：项目直接引用的版本优先于间接依赖的版本。加上 `System.Security.Cryptography.Pkcs` 10.0.16 后再编译，输出是 `0 Warning(s)`（实测）。

| 问题 | 回答 |
|---|---|
| 不加会怎样 | 程序照样能编译运行，只是每次编译都有警告。警告说的是真的漏洞，不该放着 |
| 为什么写死 10.0.16 | 不写 `--version`，NuGet 会装最新的 11.x 版；本书用 .NET 10，选同一代的 10.0.16 |
| 以后 SqlClient 升级了还要不要 | 新版 SqlClient 依赖的 Pkcs 版本修好以后就不用了。判断办法：去掉这一行编译一次，没有 NU1902/NU1903 就可以去掉 |

### 连接串的两种写法

![连接串的两种写法，只差「用谁的身份登录」](images/ch09-03-两种连接串.png)

| 写法 | 连接串 | 什么时候用 |
|---|---|---|
| Windows 身份验证 | `Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;` | 程序和 SQL Server 在同一台电脑，或者同一个域里。本书代码都用这个 |
| SQL 登录 | `Server=.;Database=WeComDemo;User Id=wecom;Password=你的密码;TrustServerCertificate=True;` | SQL Server 在别的电脑、不在域里，或者程序以后由任务计划程序用别的账号运行（第 31 章） |

两点要注意：

| 要点 | 说明 |
|---|---|
| Windows 身份验证用的是「运行程序的那个 Windows 账号」 | 你在 VS 里按 F5，是你自己的账号；第 31 章放进任务计划程序，是任务设置里的那个账号。那个账号在 SQL Server 里也要有登录名和权限 |
| SQL 登录的密码不要写进代码提交到 Git | 和第 2 章的 Secret 一样处理：本书为了能复制就运行写在代码里；正式程序放环境变量或配置文件 |

`wecom` 这个 SQL 登录名要自己在 SSMS 里建：「安全性」→「登录名」右键「新建登录名」，选「SQL Server 身份验证」，「用户映射」里勾上 `WeComDemo` 并给 `db_datareader`、`db_datawriter` 角色（⚠ 界面未实机验证）。SQL Server 要开启「SQL Server 和 Windows 身份验证模式」才能用 SQL 登录（服务器属性 →「安全性」，改完重启服务）。

### 先连一下试试

建项目 `Ch09Demo`（方法同第 4 章），装好两个包，`Program.cs` 整个替换成：

```csharp
// Ch09Demo\Program.cs（第 1 步：连上 WeComDemo 库，数一数表里有几个群）
using Microsoft.Data.SqlClient;

// Windows 身份验证：用你登录 Windows 的账号连 SQL Server，连接串里不写密码
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";
// SQL 登录：换成下面这行，User Id 和 Password 换成你的
// string connStr = "Server=.;Database=WeComDemo;User Id=wecom;Password=你的密码;TrustServerCertificate=True;";

using var conn = new SqlConnection(connStr);
conn.Open();
Console.WriteLine($"已连上：{conn.DataSource}，库 {conn.Database}，SQL Server 版本 {conn.ServerVersion}");

using var cmd = new SqlCommand("SELECT COUNT(*) FROM dbo.WeComAppChat", conn);
int count = (int)cmd.ExecuteScalar();
Console.WriteLine($"dbo.WeComAppChat 里现在有 {count} 个群");
```

```
PS D:\wecom-chat\Ch09Demo> dotnet run
```

运行结果（沙箱 SQL Server 2022 实测，连接串被测试脚本换成了 SQL 登录，所以 DataSource 显示 IP）：

```
已连上：127.0.0.1，库 WeComDemo，SQL Server 版本 16.00.4335
dbo.WeComAppChat 里现在有 0 个群
```

**看到什么算对**：能显示 SQL Server 版本，表里有 0 个群。你那里 DataSource 会显示 `.`，版本号随你装的 SQL Server 不同（2019 是 15.x，2022 是 16.x）。⚠ Windows 身份验证的连接未在沙箱实测。

这一步不连企业微信，先把数据库这一头单独调通。后面建群写库失败时，你就知道不是连接串的问题。

## 9.4 第 2 步：建群 → 写库

建群和第 8 章一样，成功以后接着写库。`Program.cs` 整个替换成：

```csharp
// Ch09Demo\Program.cs（第 2 步：建群成功后，马上把 chatid 写进数据库）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";

// 要建的群（实际项目里从立项表读出来，第 8 章的命名规则）
string chatId = "proj2027001";
string chatName = "2027年彩超新品项目群";
string owner = "zhangsan";
string[] members = { "zhangsan", "lisi", "wangwu" };

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 先建群（第 7、8 章）
var resp = await http.PostAsJsonAsync($"appchat/create?access_token={token}", new
{
    name = chatName,
    owner = owner,
    userlist = members,
    chatid = chatId,
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
// 建群失败就到此为止，数据库里不写任何东西
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }

// 先打印到屏幕：万一下面写库失败，至少屏幕上还有 chatid，可以手工补录
string newChatId = (string)result["chatid"]!;
Console.WriteLine($"建群成功，chatid：{newChatId}");

// ③ 再写库：参数化 SqlCommand，和 WebForm 里的写法一样
using var conn = new SqlConnection(connStr);
conn.Open();
using var cmd = new SqlCommand(
    "INSERT INTO dbo.WeComAppChat (ChatId, ChatName, OwnerId) VALUES (@ChatId, @ChatName, @OwnerId)", conn);
cmd.Parameters.AddWithValue("@ChatId", newChatId);     // 用返回里的 chatid，不用自己算的那个
cmd.Parameters.AddWithValue("@ChatName", chatName);
cmd.Parameters.AddWithValue("@OwnerId", owner);
int rows = cmd.ExecuteNonQuery();
Console.WriteLine($"已写入 dbo.WeComAppChat：{rows} 行");
```

### 运行结果（模拟接口 + 沙箱 SQL Server 实测）

```
建群成功，chatid：proj2027001
已写入 dbo.WeComAppChat：1 行
```

在 SSMS 里执行 `SELECT * FROM dbo.WeComAppChat` 的结果（实测）：

```
ChatId|ChatName|OwnerId|Purpose|CreateTime|IsActive
------|--------|-------|-------|----------|--------
proj2027001|2027年彩超新品项目群|zhangsan|NULL|2026-12-16 21:48:21.3268613|1
```

**看到什么算对**：屏幕上先有 chatid，再有「已写入 1 行」；表里多了一行，`CreateTime` 是刚才的时间，`IsActive` 是 1。`Purpose` 是 NULL，因为这次没写，练习 1 补上。

模拟接口收到的建群请求体，中文原样发出（实测）：

```
{"name":"2027年彩超新品项目群","owner":"zhangsan","userlist":["zhangsan","lisi","wangwu"],"chatid":"proj2027001"}
```

⚠ 真实企业的成功输出未实机验证。连真实服务器（✅ 真实服务器，示例企业 ID 是假的，在取 token 这一步停下，不会连数据库）：

```
{"errcode":40013,"errmsg":"invalid corpid, hint: [1797458476022872521769772], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

### 拆解

| 代码 | 作用 |
|---|---|
| `using Microsoft.Data.SqlClient;` | 和 WebForm 里唯一不同的一行 |
| `if ((int)result!["errcode"]! != 0) { …; return; }` 在写库之前 | 建群失败就不写库。表里只放真正存在的群 |
| `Console.WriteLine($"建群成功，chatid：…")` 在写库之前 | 写库要是失败了，屏幕上已经有 chatid，可以手工补录（9.5 节） |
| `string newChatId = (string)result["chatid"]!;` | 写进库的是**返回里的** chatid，不是自己算的 `chatId`。自己指定时两者一样；不指定时只有返回里有 |
| `using var conn = new SqlConnection(connStr);` | `using var` 是 C# 8 的写法，等于把后面的代码都包进 `using (…) { }`，程序结束时自动关闭连接 |
| `@ChatId`、`@ChatName`、`@OwnerId` | 参数化查询，和 WebForm 里一样。群名是用户填的，拼字符串会有 SQL 注入，群名里有单引号也会出错 |
| `ExecuteNonQuery()` 返回 1 | 影响的行数。INSERT 一行就是 1 |
| `CreateTime`、`IsActive` 不传 | 用表上的默认值 |

和你在 WebForm 里写的对照，几乎一模一样：

| WebForm（.NET Framework） | 本章（.NET 10 控制台） |
|---|---|
| `using System.Data.SqlClient;` | `using Microsoft.Data.SqlClient;` |
| 连接串放 `Web.config` 的 `<connectionStrings>`，用 `ConfigurationManager` 读 | 本书为了简单写在代码里；第 31 章再讲放配置文件 |
| `using (var conn = new SqlConnection(cs)) { … }` | `using var conn = new SqlConnection(connStr);` |
| `cmd.Parameters.AddWithValue("@ChatId", …)` | 一样 |

`AddWithValue` 会按 C# 的类型推断参数类型：`string` 变成 `nvarchar`。`ChatId` 列是 `varchar`，SQL Server 会自动转换，结果正确。数据量大、要精确控制类型时可以写 `cmd.Parameters.Add("@ChatId", SqlDbType.VarChar, 32).Value = …`，本书不展开。

## 9.5 拆解：顺序为什么是先建群后写库

两次操作，一次在企业微信，一次在 SQL Server，没有办法放进同一个事务。中间总可能有一步失败。比较两种顺序：

![为什么是「先建群，后写库」](images/ch09-02-先建群后写库.png)

```mermaid
graph TB
    A["appchat/create 建群"] --> B{"errcode 是 0 吗"}
    B -- 不是 --> C["输出错误，结束<br/>两边都没有这个群"]
    B -- 是 --> D["先把 chatid 打印出来"]
    D --> E["INSERT dbo.WeComAppChat"]
    E --> F{"写库成功吗"}
    F -- 成功 --> G["两边一致"]
    F -- 失败 --> H["群有了，表里没有<br/>照屏幕上的 chatid 补录"]
```

| 顺序 | 第二步失败时留下什么 | 能不能补救 |
|---|---|---|
| 先建群，后写库（本书） | 企业微信有群，表里没有 | 能：chatid 已经打印出来，补一条 INSERT |
| 先写库，后建群 | 表里有一行，企业微信没有这个群 | 要记得回头删掉这一行；而且不指定 chatid 时建群前根本不知道 chatid，没法先写 |

决定顺序的道理是：**企业微信那一步撤销不了，数据库这一步补得上**。接口不能解散群（第 18 章），建错了只能留着；数据库少一行、多一行都能补。所以先做撤销不了的那一步，成功后马上做补得上的那一步，并且在两步之间把关键数据（chatid）留在屏幕上。

写库失败以后怎样补录：

```sql
INSERT INTO dbo.WeComAppChat (ChatId, ChatName, OwnerId) VALUES ('proj2027001', N'2027年彩超新品项目群', 'zhangsan');
```

屏幕上的输出关掉窗口就没了。练习 2 把它改成追加到一个文本文件里。

还有一种情况：建群成功、写库之前程序被强行关掉（停电、任务被杀）。这时屏幕上也许有 chatid，也许没有。自己指定 chatid（第 8 章）的好处在这里又体现了一次：按规则重新算出 chatid，用第 11 章的 `appchat/get` 查一下，查得到就补录。

## 9.6 改坏一处试试

改坏 1、2 改在第 1 步的程序上，改坏 3、4 改在第 2 步上。下面的报错都是沙箱里的 SQL Server 2022 实测的英文原文（只列异常的前几行和最后的错误号，中间几十行调用堆栈省略）。**中文版 Windows 上提示文字可能是中文，`Error Number` 一样**，按错误号查。

### 改坏 1：SQL 登录的密码写错

在第 1 步的程序里改用 SQL 登录：把 Windows 身份验证那行 `string connStr = …` 前面加 `//` 注释掉，把下面 SQL 登录那行的 `//` 去掉，`Password=` 后面故意写一个错的密码。运行结果（实测）：

```
Unhandled exception. Microsoft.Data.SqlClient.SqlException (0x80131904): Login failed for user 'sa'.
ClientConnectionId:bf21825c-dedc-469b-b9a3-bf7750510a90
Error Number:18456,State:1,Class:14
```

18456 是登录失败。沙箱里用的登录名是 `sa`，你那里显示的是你的登录名。用户名错、密码错都是 18456，SQL Server 故意不告诉你是哪一个；具体原因写在 SQL Server 的错误日志里（SSMS「管理」→「SQL Server 日志」，⚠ 未实机验证）。用 Windows 身份验证时，当前 Windows 账号在 SQL Server 里没有登录名，也是 18456（⚠ 未实测）。

### 改坏 2：去掉 TrustServerCertificate=True

把第 1 步连接串里的 `TrustServerCertificate=True;` 删掉。

运行结果（实测）：

```
Unhandled exception. Microsoft.Data.SqlClient.SqlException (0x80131904): A connection was successfully established with the server, but then an error occurred during the pre-login handshake. (provider: TCP Provider, error: 35 - An internal exception was caught)
 ---> System.Security.Authentication.AuthenticationException: Certificate failed chain validation. Error(s): 'self-signed certificate, [Status: UntrustedRoot]
'.
Certificate name mismatch. The provided 'DataSource' or 'HostNameInCertificate' does not match the name in the certificate.
```

这是从 `System.Data.SqlClient` 换到 `Microsoft.Data.SqlClient` 最常碰到的错误。新驱动默认加密连接，并且要验证服务器的证书；本机装的 SQL Server 用的是自己生成的「自签名证书」，验证不过。`TrustServerCertificate=True` 的意思是「加密照样加，证书不验证了」。开发机和内网这样写可以；连公网上的数据库时，应该给 SQL Server 配正式证书，去掉这一段（⚠ 本书不展开）。Windows 上的错误提示文字可能和 Linux 沙箱略有不同（⚠ 未实机验证）。

### 改坏 3：库名写错

把第 2 步连接串里的 `Database=WeComDemo` 写成 `Database=WeComDemoo`。运行结果（模拟接口 + 实测）：

```
建群成功，chatid：proj2027001
Unhandled exception. Microsoft.Data.SqlClient.SqlException (0x80131904): Cannot open database "WeComDemoo" requested by the login. The login failed.
Login failed for user 'sa'.
   at Microsoft.Data.SqlClient.Connection.SqlConnectionInternal.OnError(SqlException exception, Boolean breakConnection, Action`1 wrapCloseInAction)
   ……（中间省略）
   at Program.<Main>$(String[] args) in /tmp/wecomrun.1okk/Program.cs:line 45
ClientConnectionId:7fd75da8-7c70-42cb-9c21-64aeef0b3b46
Error Number:4060,State:1,Class:11
```

表里查不到任何行。

这一次正好演示了 9.5 节说的「建群成功、写库失败」：**群已经建好了**，表里却没有。屏幕第一行就是 chatid，照它补录。如果没有先打印 chatid，你只能看到一大段异常，chatid 就丢了。错误 4060 是「无法打开登录所请求的数据库」，检查库名，或者在 SSMS 里看看库是不是真的建了。

### 改坏 4：同一个 chatid 插两次（主键冲突）

把 INSERT 执行两次（模拟「程序重跑」或「手工补录后程序又写了一次」）：在第 2 步的 `int rows = cmd.ExecuteNonQuery();` 前面再加一行 `cmd.ExecuteNonQuery();`。运行结果（模拟接口 + 实测）：

```
建群成功，chatid：proj2027001
Unhandled exception. Microsoft.Data.SqlClient.SqlException (0x80131904): Violation of PRIMARY KEY constraint 'PK_WeComAppChat'. Cannot insert duplicate key in object 'dbo.WeComAppChat'. The duplicate key value is (proj2027001).
The statement has been terminated.
ClientConnectionId:86155e28-9bad-4fa0-a523-c5e6d0400501
Error Number:2627,State:1,Class:14
```

表里只有一行（第一次插入的那行还在）：

```
ChatId|ChatName|OwnerId|Purpose|CreateTime|IsActive
------|--------|-------|-------|----------|--------
proj2027001|2027年彩超新品项目群|zhangsan|NULL|2026-12-16 22:01:01.1273587|1
```

2627 是违反主键约束。报错里直接写着约束名 `PK_WeComAppChat` 和重复的值，这就是建表时给主键起名字的好处。主键挡住了重复的行，这是好事：同一个群在表里只会有一行。

正常运行时，第二次建同一个 chatid 的群会先在企业微信那一步得到 86215（第 8 章），走不到写库。所以真遇到 2627，多半是手工补录过、或者从别的库导过数据，查一下已有的那一行对不对就行。

## 9.7 出错了怎么办

| 错误 | 含义 | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| SqlException 18456 | 登录失败 | SQL 登录的用户名或密码错；Windows 账号在 SQL Server 里没有登录名 | 核对连接串；在 SSMS 里建登录名并映射到 WeComDemo | 沙箱 SQL Server 实测（SQL 登录） |
| SqlException 4060 | 无法打开数据库 | 库名写错，或者库没建 | 核对 `Database=`；按 9.2 节建库 | 沙箱 SQL Server 实测 |
| pre-login handshake / Certificate failed chain validation | 证书验证不过 | 连接串里没有 `TrustServerCertificate=True` | 加上它（内网）；或者给服务器配正式证书 | 沙箱 SQL Server 实测 |
| SqlException 2627 | 违反主键约束 | 同一个 chatid 写了两次 | 不用重复写；先查已有的行是否正确 | 沙箱 SQL Server 实测 |
| SqlException 208 `Invalid object name 'dbo.WeComAppChat'` | 表不存在 | 建表脚本执行到了 master 库（9.2 节第 4 步） | 在 WeComDemo 里重新执行脚本 | ⚠ 未实测 |
| 等十几秒后报 error 40 / error 26，找不到服务器 | 连不上 SQL Server | `Server=` 写错；Express 版没写 `\SQLEXPRESS`；SQL Server 服务没启动 | 用 SSMS 能连上的服务器名，原样抄进连接串 | ⚠ 未实测 |
| 编译警告 NU1902、NU1903 | 间接依赖的 Pkcs 9.0.18 有已知漏洞 | 只装了 SqlClient | 再装 `System.Security.Cryptography.Pkcs` 10.0.16 | 沙箱实测 |
| errcode 86215 | 会话ID已经存在 | 这个 chatid 建过群了 | 第 8 章练习 2；表里没有就补录 | 模拟接口；真实服务器 ⚠ 未实测 |
| errcode 40013 | 不合法的企业 ID | 企业 ID 写错 | 到管理后台「我的企业」复制 | ✅ 真实服务器 |

SQL Server 的错误号是全世界统一的，中文版 Windows 上消息文字是中文，错误号不变。

---

## 🧱 类比

建群写库，就像**仓库收货后登记台账**：

| 仓库 | 群聊会话 |
|---|---|
| 货物进了仓库（搬回去很麻烦） | 群建好了（接口解散不了） |
| 收货后马上在台账上登记货位号 | 建群成功后马上 INSERT chatid |
| 台账登记失败，先把货位号写在便签上，回头补登 | 写库失败，chatid 已经打印在屏幕上（练习 2 写进文件），回头补录 |
| 不能先登记再收货：货没到，台账上就多了一条假记录 | 不能先写库再建群：群没建成，表里就多了一个不存在的群 |
| 仓库不会告诉你「我这里有哪些货」 | 企业微信不会列出全部群 |

用 SQL 对照：建群像在一个**不能回滚**的远程服务器上执行了 INSERT，写库是本地的 INSERT。跨两个系统没法放进一个事务，只能安排顺序，并且留下补救的线索。

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 升级到新驱动后连不上，报证书错误 | `Microsoft.Data.SqlClient` 默认加密并验证证书 | 连接串加 `TrustServerCertificate=True` |
| 编译总有 NU1903 警告 | SqlClient 7.1.1 间接引用了有漏洞的 Pkcs 9.0.18 | 显式装 `System.Security.Cryptography.Pkcs` 10.0.16 |
| 群建好了，表里没有 | 写库失败，程序直接崩了，chatid 没打印 | 写库前先输出 chatid；练习 2 写进文件 |
| 表建到了 master 库里，程序报 208 | SSMS 执行脚本时下拉框还是 master | 脚本前加 `USE WeComDemo;`，或执行前看一眼下拉框 |
| 在 VS 里运行好好的，放进任务计划程序就 18456 | Windows 身份验证用的是运行程序的账号，换了账号 | 给那个账号建 SQL Server 登录名，或者改用 SQL 登录（第 31 章） |
| 群名里有单引号，INSERT 报语法错误 | 用字符串拼 SQL | 一律用参数化查询 |

## 🎯 动手练习

### 练习 1：建群时同时写入用途说明

在第 2 步的基础上，写库时把用途「2027年彩超新品项目，立项单号 LX2027001」写进 `Purpose` 列。

**验收标准**：

- 建群请求体里**没有** purpose（`appchat/create` 没有这个参数）；
- `SELECT * FROM dbo.WeComAppChat` 能看到 Purpose 列是这段文字，中文不是问号；
- 用参数化查询。

### 练习 2：写库失败时把 chatid 追加到 lost-chatid.txt

在第 2 步的基础上，写库出错时不要让程序崩溃，而是把时间、chatid、群名、群主、错误号和错误信息追加到当前目录的 `lost-chatid.txt`，一个群一行。

**验收标准**：

- 用改坏 3（库名写错）测试：屏幕显示「写库失败（错误号 4060），chatid 已追加到 …」；
- `lost-chatid.txt` 里多一行，能看出 chatid 是 `proj2027001`；
- 运行两次，文件里是两行，不是被覆盖成一行；
- 建群失败（errcode 不是 0）时不写这个文件。

卡住了看文末参考答案。

## 📌 一句话总结

建群成功马上把 chatid 写进 WeComAppChat，先建群后写库，写库前先打印。

## 下一章

群建好了、chatid 也存好了，成员手机上却可能看不到这个群。第 10 章讲 [刚建的群看不到怎么办](ch10-chat-not-shown.md)：建群后发一条欢迎消息。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：用途说明只在自己的库里有，请求体不变，INSERT 多一列、多一个参数。

```csharp
// Ch09Demo\Program.cs（练习 1 参考答案：建群时同时写入用途说明）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";

string chatId = "proj2027001";
string chatName = "2027年彩超新品项目群";
string owner = "zhangsan";
string[] members = { "zhangsan", "lisi", "wangwu" };
string purpose = "2027年彩超新品项目，立项单号 LX2027001";   // 只存在自己的库里，企业微信不知道

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 建群。请求体里没有 purpose：appchat/create 没有这个参数
var resp = await http.PostAsJsonAsync($"appchat/create?access_token={token}", new
{
    name = chatName,
    owner = owner,
    userlist = members,
    chatid = chatId,
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
string newChatId = (string)result["chatid"]!;
Console.WriteLine($"建群成功，chatid：{newChatId}");

// ③ 写库时多一列 Purpose
using var conn = new SqlConnection(connStr);
conn.Open();
using var cmd = new SqlCommand(
    "INSERT INTO dbo.WeComAppChat (ChatId, ChatName, OwnerId, Purpose) VALUES (@ChatId, @ChatName, @OwnerId, @Purpose)", conn);
cmd.Parameters.AddWithValue("@ChatId", newChatId);
cmd.Parameters.AddWithValue("@ChatName", chatName);
cmd.Parameters.AddWithValue("@OwnerId", owner);
cmd.Parameters.AddWithValue("@Purpose", purpose);
cmd.ExecuteNonQuery();
Console.WriteLine($"已写入 dbo.WeComAppChat，用途：{purpose}");
```

运行结果（模拟接口 + 沙箱 SQL Server 实测）：

```
建群成功，chatid：proj2027001
已写入 dbo.WeComAppChat，用途：2027年彩超新品项目，立项单号 LX2027001
```

查表（实测）：

```
ChatId|ChatName|OwnerId|Purpose|CreateTime|IsActive
------|--------|-------|-------|----------|--------
proj2027001|2027年彩超新品项目群|zhangsan|2027年彩超新品项目，立项单号 LX2027001|2026-12-16 21:56:07.7237602|1
```

`AddWithValue` 传的是 C# 字符串，参数类型是 `nvarchar`，中文不会变成问号。在 SSMS 里手写 SQL 时，中文字符串前要加 `N`（`N'2027年…'`），否则在非中文排序规则的库里会变成问号，这条你应该很熟悉。

### 练习 2 参考答案

思路：`try` 只包住写库那一段。建群在 `try` 外面，建群失败照旧 `return`，不会写文件。`File.AppendAllText` 文件不存在时自动创建，存在时追加到末尾。

```csharp
// Ch09Demo\Program.cs（练习 2 参考答案：写库失败时把 chatid 追加到 lost-chatid.txt）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";

string chatId = "proj2027001";
string chatName = "2027年彩超新品项目群";
string owner = "zhangsan";
string[] members = { "zhangsan", "lisi", "wangwu" };

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 建群
var resp = await http.PostAsJsonAsync($"appchat/create?access_token={token}", new
{
    name = chatName,
    owner = owner,
    userlist = members,
    chatid = chatId,
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
string newChatId = (string)result["chatid"]!;
Console.WriteLine($"建群成功，chatid：{newChatId}");

// ③ 写库。只包住写库这一段：群已经建好了，这里出什么错都不能让 chatid 丢掉
try
{
    using var conn = new SqlConnection(connStr);
    conn.Open();
    using var cmd = new SqlCommand(
        "INSERT INTO dbo.WeComAppChat (ChatId, ChatName, OwnerId) VALUES (@ChatId, @ChatName, @OwnerId)", conn);
    cmd.Parameters.AddWithValue("@ChatId", newChatId);
    cmd.Parameters.AddWithValue("@ChatName", chatName);
    cmd.Parameters.AddWithValue("@OwnerId", owner);
    cmd.ExecuteNonQuery();
    Console.WriteLine("已写入 dbo.WeComAppChat");
}
catch (SqlException ex)
{
    // 一行一个群，用 Tab 隔开：以后可以直接粘进 Excel，或照着写 INSERT 补录
    string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}\t{newChatId}\t{chatName}\t{owner}\t错误号 {ex.Number}：{ex.Message}";
    File.AppendAllText("lost-chatid.txt", line.ReplaceLineEndings(" ") + Environment.NewLine);   // 错误信息里的换行换成空格，保证一个群一行
    Console.WriteLine($"写库失败（错误号 {ex.Number}），chatid 已追加到 {Path.GetFullPath("lost-chatid.txt")}");
    Environment.ExitCode = 1;     // 让调用它的人（以后是任务计划程序，第 31 章）知道这次没有完全成功
}
```

用改坏 3（库名写错成 `WeComDemoo`）测试，运行结果（模拟接口 + 沙箱 SQL Server 实测）：

```
建群成功，chatid：proj2027001
写库失败（错误号 4060），chatid 已追加到 /tmp/wecomrun.7jQa/lost-chatid.txt
```

为了验证「追加，不覆盖」，测试前先在当前目录放了一个已有一行的 `lost-chatid.txt`。运行后的内容（实测，各列之间是 Tab）：

```
2026-12-15 09:00:00	proj2026old	上次漏掉的群	zhangsan	错误号 4060：...
2026-12-16 22:07:04	proj2027001	2027年彩超新品项目群	zhangsan	错误号 4060：Cannot open database "WeComDemoo" requested by the login. The login failed. Login failed for user 'sa'.
```

第一行是原来就有的，第二行是这次追加的，错误信息里的换行已经换成了空格。

沙箱里的路径是临时目录；你在 `D:\wecom-chat\Ch09Demo` 里 `dotnet run`，文件就在 `D:\wecom-chat\Ch09Demo\lost-chatid.txt`。在 VS 里按 F5 运行时，当前目录是 `bin\Debug\net10.0`，文件会写到那里（⚠ 未实机验证）。

| 写法 | 为什么 |
|---|---|
| `catch (SqlException ex)` | 只接住数据库的错误。别的异常（比如代码写错导致的 `NullReferenceException`）照样崩溃，不会被当成「写库失败」悄悄吞掉 |
| `ex.Number` | SQL Server 的错误号，9.7 节的表就是按它查的 |
| `ReplaceLineEndings(" ")` | 错误信息里有换行（上面的 4060 就是两行），不处理的话一个群会占两行 |
| `Environment.ExitCode = 1` | 程序正常结束，但退出码不是 0。第 31 章用任务计划程序运行时，靠退出码判断这次有没有出问题 |
