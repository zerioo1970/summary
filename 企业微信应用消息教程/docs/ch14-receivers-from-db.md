# 第 14 章 组合：从 SQL Server 读接收人

> 返回 [目录](../README.md)

## 这一章解决什么问题

第 9–13 章的接收人都写死在代码里。实际系统里，「销售部有哪些人」记在 HR 系统或业务系统的员工表里，人员进出由那边维护。你要做的是：**从员工表按条件查出账号，拼成 `touser` 发送**。

这一章把第 9 章（多个账号、分批）和第 13 章（无效接收人）组合起来，加上你熟悉的 ADO.NET：

1. 在 SQL Server 里建员工表 `dbo.Employee`，放测试数据；
2. 用参数化的 `SqlCommand` 按部门名读出在职员工；
3. 拼成 `touser` 发送，超过 1000 人分批；
4. 数据库里的账号和企业微信里的不一致时（大小写、离职没同步），用 `invaliduser` 找出来，回写到表里。

## 开始之前

- 前面几章你已经会了：
  - 第 9 章：`string.Join("|", 账号)`；超过 1000 人时 `Chunk(1000)` 分批，每批单独检查；
  - 第 13 章：invaliduser 的几种原因；返回包里的账号统一是小写；无效接收人不要自动重试。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK，再加一个 **SQL Server**（2019 以上任何版本，Express 版也行）和 **SSMS**（SQL Server Management Studio）。
- 本章预计用时：70 分钟。

本章的新概念有两个：**员工表**（企业微信账号作为表里的一列）、**按条件取账号**（参数化查询的结果变成接收人）。`SqlConnection`、`SqlCommand`、`SqlDataReader` 你在 WebForm 里天天用，不算新概念。

---

## 14.1 为什么从数据库读、什么时候不该这样做

**用在什么场景**：

| 场景 | 查询条件 |
|---|---|
| 按 HR 系统的部门通知 | `WHERE DeptName = @DeptName AND IsActive = 1` |
| 合同到期提醒，发给合同负责人 | 合同表关联员工表，取负责人的账号 |
| 审批结果，发给申请人 | 审批单里存的申请人账号 |
| 企业微信部门和业务分组不一致，例如「参加培训的人」 | 培训报名表 |

这些场景的共同点：**谁该收由业务数据决定**，企业微信的部门、标签表达不了，或者维护两份太麻烦。

**什么时候不该这样做**：

| 情况 | 问题 | 更合适的做法 |
|---|---|---|
| 员工表的部门和企业微信的部门完全一致 | 从库里查一遍再发，等于绕远路；HR 表没同步时还会多出无效账号 | 直接 `toparty`（第 10 章） |
| 发给全员 | 查出几千个账号再分批 | `@all`（第 12 章），范围由可见范围管 |
| 员工表里没有企业微信账号这一列 | 只有工号、姓名，没法发 | 先补齐账号列（导出企业微信通讯录对照填写），不要按姓名去匹配：重名的人会收错 |

## 14.2 原理：从员工表到接收人

![从员工表到接收人：查出账号 → 拼 touser → 看返回](images/ch14-01-从员工表到接收人.png)

```mermaid
graph TB
    A["SELECT UserId FROM dbo.Employee<br/>WHERE DeptName = @DeptName<br/>AND IsActive = 1"] --> B["读进 List，关连接"]
    B --> C{"查到人了吗"}
    C -- 0 人 --> D["不发送，提示检查条件"]
    C -- 有 --> E["Chunk(1000) 分批<br/>每批 string.Join"]
    E --> F["message/send"]
    F --> G["每批检查 errcode<br/>收集 invaliduser"]
    G --> H["回写 Remark<br/>交给人核对"]
```

| 要点 | 为什么 |
|---|---|
| 先读完、关连接，再调接口 | 调接口要等网络，不该一直占着数据库连接 |
| 查到 0 人就停 | touser 为空时接口报 82001（14.8 节改坏 1） |
| 每批单独检查 | 一批失败（比如这一批全部无效 81013）不该挡住下一批 |
| invaliduser 回写到表 | 数据问题要回到数据源去改，下次查询就不会再查出这个人 |

## 14.3 建员工表 dbo.Employee

### 表结构

| 列 | 类型 | 说明 |
|---|---|---|
| UserId | `varchar(64)`，主键 | 企业微信账号（userid），最长 64 个字符，没有中文，用 `varchar` |
| EmpName | `nvarchar(50)` | 姓名，有中文 |
| DeptName | `nvarchar(50)` | 部门名称，**按 HR 系统的叫法**，不一定和企业微信的部门名一样 |
| IsActive | `bit`，默认 1 | 1 在职，0 离职 |
| Remark | `nvarchar(200)`，可以为空 | 备注。发送时发现账号无效，写在这里（练习 2） |

全书用到这张表的章节都以这一节为准。

### 建表脚本

```sql
-- code\ch14\sql\01-create-employee.sql（第 14 章：员工表）
-- 在 WeComDemo 库里执行。全书用到这张表的章节都以这个脚本为准。
IF OBJECT_ID(N'dbo.Employee', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Employee
    (
        UserId   varchar(64)   NOT NULL,              -- 企业微信账号（userid 最长 64 个字符，只有字母、数字和少数符号）
        EmpName  nvarchar(50)  NOT NULL,              -- 姓名，有中文，用 nvarchar
        DeptName nvarchar(50)  NOT NULL,              -- 部门名称，按 HR 系统的叫法
        IsActive bit           NOT NULL DEFAULT 1,    -- 1 在职，0 离职
        Remark   nvarchar(200) NULL,                  -- 备注：发送时发现账号无效，写在这里（练习 2）
        CONSTRAINT PK_Employee PRIMARY KEY (UserId)   -- 主键起个名字，报错时一眼看出是哪张表
    );
END
```

### 测试数据

示例企业的 5 个员工（李四的账号故意录成 `LiSi`），再加 2 个员工，用来演示「数据库和企业微信不一致」：

```sql
-- code\ch14\sql\02-test-data.sql（第 14 章：测试数据，先执行 01-create-employee.sql）
-- 示例企业的 5 个员工（李四的账号故意录成 LiSi），再加 2 个员工，用来演示 14.6 节（数据库和企业微信账号不一致）：
--   LiSi     李四的账号在 HR 系统里录成了大小写混写（企业微信里是 lisi）
--   zhouba   周八上个月离职，企业微信里已经删除，HR 表还没改成离职
--   qianjiu  钱九已离职，HR 表里已经是 IsActive = 0
INSERT INTO dbo.Employee (UserId, EmpName, DeptName, IsActive) VALUES
('zhangsan', N'张三', N'销售部', 1),
('LiSi',     N'李四', N'销售部', 1),
('wangwu',   N'王五', N'华东区', 1),
('zhaoliu',  N'赵六', N'华东区', 1),
('sunqi',    N'孙七', N'行政部', 1),
('zhouba',   N'周八', N'销售部', 1),
('qianjiu',  N'钱九', N'销售部', 0);
```

| 账号 | 在表里 | 在企业微信里 | 用来演示 |
|---|---|---|---|
| zhangsan | 销售部，在职 | zhangsan，销售部 | 正常 |
| LiSi | 销售部，在职 | lisi | 大小写不一致（14.6 节） |
| zhouba | 销售部，在职 | 已删除 | 离职没同步到 HR 表 |
| qianjiu | 销售部，离职 | 已删除 | `IsActive = 0` 被过滤掉 |
| sunqi | 行政部，在职 | sunqi，根部门 | HR 的部门名和企业微信不一样，不影响按账号发送 |

### 在 SSMS 里执行脚本（⚠ SSMS 界面未实机验证）

| 步骤 | 操作 |
|---|---|
| 1 | 打开 SSMS，「连接到服务器」：服务器名称写 `.`（Express 版写 `.\SQLEXPRESS`），身份验证选「Windows 身份验证」，点「连接」 |
| 2 | 「对象资源管理器」里右键「数据库」→「新建数据库」，数据库名称写 `WeComDemo`，点「确定」。第 28、30 章也用这个库 |
| 3 | 工具栏「新建查询」，把 `01-create-employee.sql` 粘进去；或者菜单「文件」→「打开」→「文件」选这个脚本 |
| 4 | 工具栏左边的数据库下拉框选 `WeComDemo`（默认是 `master`，选错了表会建到 master 里） |
| 5 | 按 F5 执行，「消息」窗口显示「命令已成功完成」 |
| 6 | 用同样的办法执行 `02-test-data.sql`，显示「7 行受影响」 |

也可以用命令行（⚠ Windows 上未实机验证，沙箱里用 SQL 登录执行过同样的脚本）：

```
PS D:\wecom-msg> sqlcmd -S . -E -Q "CREATE DATABASE WeComDemo"
PS D:\wecom-msg> sqlcmd -S . -E -d WeComDemo -i 01-create-employee.sql
PS D:\wecom-msg> sqlcmd -S . -E -d WeComDemo -i 02-test-data.sql
```

`-E` 是 Windows 身份验证，`-d` 指定库，`-i` 指定脚本文件。

### 检查表结构（实测）

沙箱里的 SQL Server 2022 执行脚本后，查 `sys.columns` 的结果：

```
name|system_type_id|max_length|is_nullable
----|--------------|----------|-----------
UserId|167|64|0
EmpName|231|100|0
DeptName|231|100|0
IsActive|104|1|0
Remark|231|400|1
```

`nvarchar` 每个字符占 2 个字节，所以 `EmpName` 是 100、`Remark` 是 400，和定义一致。

## 14.4 第 1 步：用 ADO.NET 读出账号

### 装 NuGet 包

建项目 `Ch14Demo`（方法同第 5 章），装两个包：

```
PS D:\wecom-msg\Ch14Demo> dotnet add package Microsoft.Data.SqlClient --version 7.1.1
PS D:\wecom-msg\Ch14Demo> dotnet add package System.Security.Cryptography.Pkcs --version 10.0.16
```

VS 2026 里也可以：右键项目 →「管理 NuGet 程序包」→「浏览」，搜索包名，选版本安装（⚠ 界面未实机验证）。装好后 `Ch14Demo.csproj`：

```xml
<Project Sdk="Microsoft.NET.Sdk">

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

| 包 | 为什么 |
|---|---|
| `Microsoft.Data.SqlClient` 7.1.1 | 微软现在维护的 SQL Server 驱动。类名、用法和 WebForm 里的 `System.Data.SqlClient` 一样，只是 `using` 换成 `Microsoft.Data.SqlClient` |
| `System.Security.Cryptography.Pkcs` 10.0.16 | SqlClient 7.1.1 间接依赖的 Pkcs 9.0.18 有已知漏洞，编译时报 NU1902、NU1903 警告。直接引用修好的版本，警告消失 |

### 连接串的两种写法

![连接串的两种写法，只差「用谁的身份登录」](images/ch14-02-两种连接串.png)

| 写法 | 连接串 | 什么时候用 |
|---|---|---|
| Windows 身份验证 | `Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;` | 程序和 SQL Server 在同一台电脑或同一个域里。本书代码都用这个 |
| SQL 登录 | `Server=.;Database=WeComDemo;User Id=wecom;Password=你的密码;TrustServerCertificate=True;` | SQL Server 在别的电脑、不在域里；或者程序由任务计划程序用别的账号运行（第 32 章） |

| 要点 | 说明 |
|---|---|
| Windows 身份验证用的是「运行程序的那个 Windows 账号」 | VS 里按 F5 是你自己；放进任务计划程序是任务设置里的账号。那个账号在 SQL Server 里也要有登录名 |
| SQL 登录要先建登录名 | SSMS「安全性」→「登录名」右键「新建登录名」，选「SQL Server 身份验证」；「用户映射」勾 `WeComDemo`，给 `db_datareader`、`db_datawriter`（练习 2 要写表）。服务器要开启「SQL Server 和 Windows 身份验证模式」（⚠ 界面未实机验证） |
| 密码和 Secret 一样处理 | 本书为了复制就能运行写在代码里；正式程序放环境变量或配置文件（第 32 章），不要提交到 Git |
| `TrustServerCertificate=True` | 新驱动默认加密连接并验证证书，本机 SQL Server 用的是自签名证书，不加这一段会报证书错误 |

沙箱实测用的是 SQL 登录（测试脚本把代码里的连接串换成了 `User Id=sa;…`）；⚠ Windows 身份验证的连接未在沙箱实测。

### 第 1 步的程序

这一步只读库，不连企业微信。`Program.cs` 整个替换成：

```csharp
// Ch14Demo\Program.cs（第 1 步：从 dbo.Employee 按部门名读出在职员工的账号）
using Microsoft.Data.SqlClient;

string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";
string deptName = "销售部";               // 要通知的部门，按 HR 系统里的叫法

var userIds = new List<string>();
using (var conn = new SqlConnection(connStr))
{
    conn.Open();
    using var cmd = new SqlCommand(
        "SELECT UserId, EmpName FROM dbo.Employee WHERE DeptName = @DeptName AND IsActive = 1 ORDER BY UserId", conn);
    cmd.Parameters.AddWithValue("@DeptName", deptName);   // 参数化，和 WebForm 里一样
    using var reader = cmd.ExecuteReader();
    while (reader.Read())
    {
        string userId = ((string)reader["UserId"]).Trim();   // 从 Excel 导入的数据末尾常带空格
        Console.WriteLine($"{userId,-10} {reader["EmpName"]}");
        userIds.Add(userId);
    }
}   // 读完就关连接，下面调接口时不占着数据库
Console.WriteLine($"{deptName}在职 {userIds.Count} 人");
```

```
PS D:\wecom-msg\Ch14Demo> dotnet run
```

运行结果（沙箱 SQL Server 2022 实测）：

```
LiSi       李四
zhangsan   张三
zhouba     周八
销售部在职 3 人
```

**看到什么算对**：3 个人。钱九（离职）、王五赵六（华东区）、孙七（行政部）都没有查出来。

| 代码 | 作用 |
|---|---|
| `WHERE DeptName = @DeptName AND IsActive = 1` | 只要这个部门的在职员工。离职的人企业微信里多半已删除，发了也是 invaliduser |
| `cmd.Parameters.AddWithValue("@DeptName", deptName)` | 参数化，和 WebForm 里一样（14.8 节改坏 2 对比拼字符串） |
| `using (var conn = …) { … }` 带大括号 | 读完就关连接，下一步调接口时不占着 |
| `.Trim()` | 从 Excel 导入的账号末尾常带空格，带空格的账号企业微信认不出 |
| `ORDER BY UserId` | 每次顺序一样，分批时同一个人总在同一批，排查方便 |
| 排序结果 `LiSi` 在 `zhangsan` 前面 | 库的排序规则是 `SQL_Latin1_General_CP1_CI_AS`（实测查 `DATABASEPROPERTYEX`），`CI` 表示不区分大小写，按 l、z 排，不是按 ASCII 大写在前 |

## 14.5 第 2 步：拼成 touser 发送

`Program.cs` 整个替换成：

```csharp
// Ch14Demo\Program.cs（第 2 步：读出销售部在职员工，拼成 touser 发送）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";
string deptName = "销售部";

// ① 先读库：和第 1 步一样，读完就关连接
var userIds = new List<string>();
using (var conn = new SqlConnection(connStr))
{
    conn.Open();
    using var cmd = new SqlCommand(
        "SELECT UserId FROM dbo.Employee WHERE DeptName = @DeptName AND IsActive = 1 ORDER BY UserId", conn);
    cmd.Parameters.AddWithValue("@DeptName", deptName);
    using var reader = cmd.ExecuteReader();
    while (reader.Read()) userIds.Add(((string)reader["UserId"]).Trim());
}
Console.WriteLine($"从 dbo.Employee 查到{deptName}在职 {userIds.Count} 人：{string.Join("、", userIds)}");

// 一个人都没查到就不发：touser 为空时接口报错（14.8 节改坏 1）
if (userIds.Count == 0) { Console.WriteLine("没有接收人，不发送。请检查部门名称。"); return; }

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ② 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ③ 发消息：账号用 | 连起来（第 9 章讲过）
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = string.Join("|", userIds),
    msgtype = "text",
    agentid = agentId,
    text = new { content = "请于本周五前提交第四季度销售预测表。" },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ④ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
```

### 运行结果（模拟接口 + 沙箱 SQL Server 实测）

```
从 dbo.Employee 查到销售部在职 3 人：LiSi、zhangsan、zhouba
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
  invaliduser：zhouba
```

模拟接口收到的请求和投递日志（`SHOWMOCK=1`，实测）：

```
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"LiSi|zhangsan|zhouba","msgtype":"text","agentid":1000002,"text":{"content":"请于本周五前提交第四季度销售预测表。"}}
[收到] lisi 李四  text  请于本周五前提交第四季度销售预测表。
[收到] zhangsan 张三  text  请于本周五前提交第四季度销售预测表。
```

**看到什么算对**：请求里是表里的原样 `LiSi`，李四照样收到；周八出现在 invaliduser 里。`[收到]` 是模拟接口的日志，真实企业里要在手机上看（⚠ 未实机验证）。

连真实服务器（✅ 真实服务器，先读完库，再在 gettoken 停下）：

```
从 dbo.Employee 查到销售部在职 3 人：LiSi、zhangsan、zhouba
{"errcode":40013,"errmsg":"invalid corpid, hint: [1797465761496743486199481], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

### 拆解

| 代码 | 作用 |
|---|---|
| 先读库，后取 token | 库连不上时直接在第一步报错，一条消息也不会发（14.8 节改坏 3） |
| `if (userIds.Count == 0) { …; return; }` | 查询条件写错、部门没人时不发。去掉它看改坏 1 |
| `string.Join("\|", userIds)` | 和第 9 章一样。这里最多 1000 人，超过看第 3 步 |
| 判断结果和第 7 章一样 | 数据来自哪里不影响返回的判断 |

## 14.6 数据库账号和企业微信账号不一致

第 2 步的结果里已经有两种不一致：

| 表里 | 企业微信里 | 发送结果 | 要不要处理 |
|---|---|---|---|
| `LiSi` | `lisi` | 收到。账号不区分大小写 | 发送不用管；拿返回的名单回表里对照时要注意（练习 2） |
| `zhouba`，在职 | 已删除 | invaliduser | 要：HR 表没同步离职，改成 IsActive = 0 |

常见的不一致原因：

| 原因 | 表现 | 怎样发现 | 怎样处理 |
|---|---|---|---|
| 大小写不同 | 能收到 | 返回里的账号是小写，和表里对不上 | 对照时不区分大小写；最好表里统一存小写 |
| 离职没同步 | invaliduser | 同一个账号每次都在 invaliduser 里 | 通知 HR 改状态，或者定期用 invaliduser 回写备注（练习 2）后核对 |
| 改过账号 | invaliduser | 企业微信里这个人账号变了（管理员可以修改一次账号，⚠ 修改规则未核实），表里还是旧的 | 在通讯录里按姓名找到新账号，更新表 |
| 不在可见范围 | invaliduser | 账号在通讯录里搜得到 | 管理员决定是否把他加进「通知助手」的可见范围（第 3 章） |
| 带空格、全角字符 | invaliduser | 账号看起来对，就是无效 | `Trim()`；查 `LEN(UserId) <> DATALENGTH(UserId)` 这类数据 |
| 按姓名匹配出来的账号 | 收错人 | 重名 | 不要按姓名匹配，账号列单独维护 |

关键点：**invaliduser 是检查数据质量的现成工具**。每次发送都把它记下来，同一个账号反复出现，就是数据源该改了。练习 2 把它写回 `Remark` 列。

SQL Server 这边，默认排序规则不区分大小写，所以 `WHERE UserId = 'lisi'` 能找到 `LiSi` 那一行（练习 2 实测）。如果你的库用了区分大小写的排序规则（名字里带 `CS`），要写成 `WHERE LOWER(UserId) = @UserId`（⚠ 未实测）。

## 14.7 第 3 步：超过 1000 人分批发送

`touser` 最多 1000 个账号（第 9 章）。销售部要是有 1203 人，就要分两批。为了演示，再执行一个脚本，往表里加 1200 个测试员工：

```sql
-- code\ch14\sql\03-many-employees.sql（第 14 章：再加 1200 个销售部员工，演示超过 1000 人分批）
-- 账号 e0001 … e1200 只是测试数据，企业微信（模拟接口）里没有这些人
WITH n AS (
    SELECT TOP (1200) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i
    FROM sys.all_objects a CROSS JOIN sys.all_objects b
)
INSERT INTO dbo.Employee (UserId, EmpName, DeptName, IsActive)
SELECT 'e' + RIGHT('000' + CAST(i AS varchar(4)), 4), N'测试员工' + CAST(i AS nvarchar(4)), N'销售部', 1
FROM n;
```

`Program.cs` 整个替换成：

```csharp
// Ch14Demo\Program.cs（第 3 步：超过 1000 人时分批发送，每批单独检查）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";
string deptName = "销售部";

// ① 先读库：和第 1 步一样，读完就关连接
var userIds = new List<string>();
using (var conn = new SqlConnection(connStr))
{
    conn.Open();
    using var cmd = new SqlCommand(
        "SELECT UserId FROM dbo.Employee WHERE DeptName = @DeptName AND IsActive = 1 ORDER BY UserId", conn);
    cmd.Parameters.AddWithValue("@DeptName", deptName);
    using var reader = cmd.ExecuteReader();
    while (reader.Read()) userIds.Add(((string)reader["UserId"]).Trim());
}
Console.WriteLine($"从 dbo.Employee 查到{deptName}在职 {userIds.Count} 人");

// 一个人都没查到就不发：touser 为空时接口报错（14.8 节改坏 1）
if (userIds.Count == 0) { Console.WriteLine("没有接收人，不发送。请检查部门名称。"); return; }

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ② 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ③ 每批最多 1000 人（第 9 章讲过 Chunk(1000)），每批单独发、单独检查
var invalidAll = new List<string>();
int batchNo = 0, failedBatches = 0;
foreach (string[] batch in userIds.Chunk(1000))
{
    batchNo++;
    var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
    {
        touser = string.Join("|", batch),
        msgtype = "text",
        agentid = agentId,
        text = new { content = "请于本周五前提交第四季度销售预测表。" },
    }, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

    // 一批失败不影响下一批：记下来，continue
    int errcode = (int)result!["errcode"]!;
    if (errcode != 0)
    {
        failedBatches++;
        Console.WriteLine($"第 {batchNo} 批 {batch.Length} 人：发送失败 {errcode}，{result["errmsg"]}");
        continue;
    }
    var invalid = $"{result["invaliduser"]}".Split('|', StringSplitOptions.RemoveEmptyEntries);
    invalidAll.AddRange(invalid);
    Console.WriteLine($"第 {batchNo} 批 {batch.Length} 人：已发送，msgid {result["msgid"]}，invaliduser {invalid.Length} 个");
    if ($"{result["unlicenseduser"]}" != "") Console.WriteLine($"  unlicenseduser：{result["unlicenseduser"]}");
}

// ④ 汇总：名单长时只显示前 20 个
Console.WriteLine($"共 {batchNo} 批，失败 {failedBatches} 批；invaliduser 共 {invalidAll.Count} 个：" +
    string.Join("、", invalidAll.Take(20)) + (invalidAll.Count > 20 ? " …" : ""));
```

### 运行结果（模拟接口 + 沙箱 SQL Server 实测，执行了 01、02、03 三个脚本）

```
从 dbo.Employee 查到销售部在职 1203 人
第 1 批 1000 人：发送失败 81013，user & party & tag all invalid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=81013
第 2 批 203 人：已发送，msgid MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9，invaliduser 201 个
共 2 批，失败 1 批；invaliduser 共 201 个：e1001、e1002、e1003、e1004、e1005、e1006、e1007、e1008、e1009、e1010、e1011、e1012、e1013、e1014、e1015、e1016、e1017、e1018、e1019、e1020 …
```

```
[收到] lisi 李四  text  请于本周五前提交第四季度销售预测表。
[收到] zhangsan 张三  text  请于本周五前提交第四季度销售预测表。
```

| 批 | 里面是谁 | 结果 | 为什么 |
|---|---|---|---|
| 第 1 批 | e0001–e1000 | 81013 | 测试账号在模拟接口里都不存在，这一批一个有效的人都没有 |
| 第 2 批 | e1001–e1200、LiSi、zhangsan、zhouba | errcode 0，201 个无效 | 李四、张三收到；e1001–e1200 和 zhouba 无效 |

这次测试数据是假的，所以第 1 批全部无效。它正好演示了**每批单独检查**的意义：第 1 批 81013 时，如果程序 `return`，第 2 批的张三、李四就收不到了。真实企业里 1200 个人都是真员工，两批都会是 errcode 0。

只有 3 个人时（只执行 01、02 脚本），同一个程序只发一批（实测）：

```
从 dbo.Employee 查到销售部在职 3 人
第 1 批 3 人：已发送，msgid MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9，invaliduser 1 个
共 1 批，失败 0 批；invaliduser 共 1 个：zhouba
```

### 拆解

| 代码 | 作用 |
|---|---|
| `userIds.Chunk(1000)` | .NET 6 起有的 LINQ 方法，第 9 章讲过：每 1000 个一组，最后一组是剩下的 |
| `continue` | 一批失败接着发下一批。和第 13 章「不重试」不矛盾：不重试的是同一批，下一批是别的人 |
| `failedBatches` | 最后汇总失败了几批。有失败时要人去看，第 30 章写进发送记录表 |
| `invalidAll.Take(20)` | 名单很长时屏幕只显示前 20 个；完整名单练习 2 回写到表里 |
| 每批各有一个 msgid | 撤回时要每批各撤一次（第 28 章） |
| 同一个 token 发所有批 | token 2 小时有效（第 5 章），不用每批重新取 |

## 14.8 改坏一处试试

改坏 1、2、3 都改在第 2 步的程序上。

### 改坏 1：查询结果为空仍然发送

部门名写成表里没有的「市场部」，并且删掉 `if (userIds.Count == 0)` 那一行：

```csharp
string deptName = "市场部";
```

运行结果（模拟接口 + 沙箱 SQL Server 实测）：

```
从 dbo.Employee 查到市场部在职 0 人：
发送失败：{"errcode":82001,"errmsg":"All touser & toparty & totag invalid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=82001"}
```

模拟接口收到的请求体里 `"touser":""`。`string.Join` 一个空列表得到空字符串，请求照样发出去了。

82001 在全局错误码里的说明是「指定的成员/部门/标签全部为空」。touser 为空时返回 82001 是模拟接口按这条说明定的，**⚠ 真实服务器未实测**，也可能返回别的错误码（例如 81013 或 40035）。不管返回什么，查到 0 人就不该去调接口：第 2 步的那一行检查要留着，提示里写「请检查部门名称」，比一个错误码好懂。

### 改坏 2：SQL 拼字符串

把参数化查询改成拼字符串，删掉 `AddWithValue` 那一行：

```csharp
        "SELECT UserId FROM dbo.Employee WHERE DeptName = N'" + deptName + "' AND IsActive = 1 ORDER BY UserId", conn);
```

用正常的部门名「销售部」运行，结果和参数化**完全一样**（模拟接口 + 沙箱 SQL Server 实测）：

```
从 dbo.Employee 查到销售部在职 3 人：LiSi、zhangsan、zhouba
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
  invaliduser：zhouba
```

这就是风险所在：正常输入测不出问题。

![同一个部门名，两种写法到了 SQL Server 那里不一样](images/ch14-03-参数化和拼字符串.png)

部门名来自外部输入（页面下拉框的值可以被改、命令行参数、从别的系统传来的数据）时，拼出来的 SQL 会变成什么，推演一下（本书不运行注入）：

| 输入的部门名 | 拼出来的 WHERE | 后果 |
|---|---|---|
| `销售部` | `WHERE DeptName = N'销售部' AND IsActive = 1` | 正常 |
| `销售部' OR 1=1 --` | `WHERE DeptName = N'销售部' OR 1=1 --' AND IsActive = 1 …` | `--` 后面变成注释，条件恒真：**全表的人，包括离职的，都收到消息** |
| `O'Brien 项目组` | `WHERE DeptName = N'O'Brien 项目组' …` | 单引号提前结束字符串，SQL 语法错误 |

对发消息的程序，注入的后果不只是数据泄露：查出来的账号会**直接变成接收人**，一条通知发给全公司。参数化查询把部门名当数据传，SQL 语句结构不会变。用练习 1 的参数化程序传入 `销售部' OR 1=1 --` 实测，结果是查到 0 人、不发送：

```
SQL：SELECT UserId FROM dbo.Employee WHERE DeptName IN (@D0) AND IsActive = 1 ORDER BY UserId
从 dbo.Employee 查到销售部' OR 1=1 --在职 0 人：
没有接收人，不发送。请检查部门名称。
```

### 改坏 3：库名写错

连接串里的 `Database=WeComDemo` 写成 `Database=WeComDemoo`。运行结果（沙箱 SQL Server 实测，只列异常的开头和错误号，中间的调用堆栈省略）：

```
Unhandled exception. Microsoft.Data.SqlClient.SqlException (0x80131904): Cannot open database "WeComDemoo" requested by the login. The login failed.
Login failed for user 'sa'.
ClientConnectionId:f987a577-07fc-4ce9-aced-2498fac82f63
Error Number:4060,State:1,Class:11
```

4060 是「无法打开登录所请求的数据库」。程序在第一步读库时就崩了，还没有取 token，**一条消息也没发**。这是「先读库，后调接口」的好处：数据库这边的问题不会造成发了一半的情况。沙箱里登录名是 `sa`，你那里显示你的登录名；中文版 Windows 上消息文字可能是中文，`Error Number` 一样（⚠ 未实机验证）。

## 14.9 出错了怎么办

| 错误 | 含义 | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 查到 0 人 | 查询条件没有匹配的行 | 部门名写错（全角空格、HR 改了部门名）；部门全员离职 | 用 SSMS 执行同样的 SELECT 核对 | ✅ 沙箱 SQL Server |
| errcode 82001 | 接收人全部为空 | 查到 0 人仍然发送 | 发送前检查 `Count == 0` | 模拟接口；⚠ 真实服务器未实测 |
| errcode 0，invaliduser 有值 | 部分账号无效 | 离职没同步、账号改过、不在可见范围 | 14.6 节；回写备注（练习 2） | 模拟接口；⚠ 真实服务器未实测 |
| 某一批 81013 | 这一批没有一个有效账号 | 这一批全是错误数据 | 记下来，继续下一批，事后核对 | 模拟接口；⚠ 真实服务器未实测 |
| errcode 40032 | UserID 列表长度不合法 | 一批超过 1000 个 | `Chunk(1000)` | 模拟接口；⚠ 真实服务器未实测 |
| SqlException 4060 | 无法打开数据库 | 库名写错，或者库没建 | 核对 `Database=` | ✅ 沙箱 SQL Server |
| SqlException 18456 | 登录失败 | SQL 登录的用户名或密码错；Windows 账号在 SQL Server 里没有登录名 | 核对连接串；建登录名 | ⚠ 未实测 |
| SqlException 208 `Invalid object name 'dbo.Employee'` | 表不存在 | 建表脚本执行到了 master 库 | 在 WeComDemo 里重新执行 | ⚠ 未实测 |
| SqlException 2627 `PK_Employee` | 主键重复 | 测试数据脚本执行了两次 | 不用重复执行；或先 `DELETE dbo.Employee` | ⚠ 未实测 |
| 编译警告 NU1902、NU1903 | 间接依赖的 Pkcs 9.0.18 有漏洞 | 只装了 SqlClient | 再装 Pkcs 10.0.16 | ✅ 沙箱（装了两个包后编译没有警告） |
| errcode 40014 / 41001 | access_token 不合法 / 缺少 | token 写错 / 地址没带 token | 第 5 章 | ✅ 真实服务器 |

40032 是把第 3 步的 `Chunk(1000)` 改成 `Chunk(1500)` 后测出来的（`code/ch14/bad/4-chunk1500.sed`，模拟接口 + 沙箱 SQL Server 实测）：

```
从 dbo.Employee 查到销售部在职 1203 人
第 1 批 1203 人：发送失败 40032，invalid userid list size, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40032
共 1 批，失败 1 批；invaliduser 共 0 个：
```

超过上限时整批失败，一个人也收不到（模拟接口按全局错误码 40032「不合法的UserID列表长度」实现，⚠ 真实服务器未实测）。

40014、41001 用 curl 带假 token、不带 token 调真实服务器得到（✅ 真实服务器，2026-12-16，请求体用本章的 touser）：

```
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797465763176913945787175], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
{"errcode":41001,"errmsg":"access_token missing, hint: [1797465763345571905162885], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=41001"}
```

---

## 🧱 类比

从员工表读接收人，就像**行政按花名册发会议通知**：

| 按花名册发通知 | 本章 |
|---|---|
| 花名册在人事那里，行政按「部门 = 销售部、在职」抄一份名单 | `SELECT … WHERE DeptName = @DeptName AND IsActive = 1` |
| 名单抄出来是空的，就不该去会议室贴通知 | 查到 0 人不发送 |
| 名单上有已经走了的人，通知送不到，退回来 | invaliduser |
| 退回的名单交回人事，让他们改花名册 | 回写 Remark，核对后改 IsActive |
| 人太多，一张纸写不下，分两张贴 | `Chunk(1000)` |
| 有人在「部门」那一栏写了「销售部，全体员工」，名单就变成了全公司 | 拼字符串被注入 |

和 SQL 的对照已经写在代码里了：这一章就是一条参数化 SELECT 的结果集变成了接收人列表。

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 报 82001（或别的错误），touser 是空的 | 查到 0 人仍然发送 | 发送前检查 `Count == 0` |
| 每次发送 invaliduser 里都是那几个人 | HR 表没同步离职或账号变化 | 回写 Remark，定期交给 HR 核对 |
| 回写备注时表里找不到这个账号 | 返回的账号是小写，库用了区分大小写的排序规则 | 用 `LOWER(UserId)` 比较，或表里统一存小写 |
| 正常部门名一切正常，上线后通知发给了全公司 | SQL 拼字符串，部门名来自外部输入 | 一律参数化，IN 列表也用参数（练习 1） |
| 第一批失败，后面的人都没收到 | 分批循环里遇到错误 `return` 了 | 用 `continue`，最后汇总失败的批次 |
| VS 里能连库，任务计划程序里 18456 | Windows 身份验证换了运行账号 | 给那个账号建登录名，或改用 SQL 登录（第 32 章） |

## 🎯 动手练习

### 练习 1：部门名从命令行传入，可以一次传几个部门

在第 2 步的基础上：部门名从命令行第一个参数读，用逗号分隔，例如 `dotnet run -- 销售部,华东区`；不传参数时默认销售部。查询仍然只要在职员工，**必须用参数化查询**，不能把部门名拼进 SQL。

**验收标准**：

- `dotnet run -- 销售部,华东区`：查到 LiSi、wangwu、zhangsan、zhaoliu、zhouba 5 人，invaliduser 是 zhouba；
- 不传参数：和第 2 步结果一样，3 人；
- 打印出执行的 SQL，里面只有 `@D0`、`@D1` 这样的参数名，没有部门名。

### 练习 2：把 invaliduser 回写到表里的备注列

在第 2 步的基础上，发送后把 `invaliduser`、`unlicenseduser` 里的每个账号回写到 `dbo.Employee.Remark`，写上日期和原因。

**验收标准**：

- 用 `MOCK_UNLICENSED=lisi` 运行（假设李四没有接口许可）：屏幕显示回写 zhouba、lisi 各 1 行；
- `SELECT * FROM dbo.Employee` 里 zhouba 和 **LiSi** 两行的 Remark 有内容，其余是 NULL；
- 全部有效时不连数据库写表；
- 用参数化的 UPDATE。

卡住了看文末参考答案。

## 📌 一句话总结

参数化查出在职员工账号，查到 0 人不发，超千人分批，invaliduser 回写到表里。

## 下一章

接收人的几种指定方式讲完了。第三部分讲各种消息类型，第 15 章先把最常用的 [文本消息](ch15-send-text.md) 讲透：换行、超链接和 2048 字节上限。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：`IN (…)` 里有几个部门就生成几个参数名 `@D0`、`@D1`……SQL 里拼的只是参数名（程序自己生成的，没有外部输入），部门名本身通过 `Parameters` 传。

```csharp
// Ch14Demo\Program.cs（练习 1：部门名从命令行传入，可以一次传几个部门）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";
// 用法：dotnet run -- 销售部,华东区　不传参数时默认销售部
string[] deptNames = (args.Length > 0 ? args[0] : "销售部")
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

// ① 先读库：和第 1 步一样，读完就关连接
var userIds = new List<string>();
using (var conn = new SqlConnection(connStr))
{
    conn.Open();
    // IN 里有几个部门就生成几个参数：@D0, @D1, …。SQL 里只有参数名，部门名本身不拼进 SQL
    var names = deptNames.Select((d, i) => $"@D{i}").ToList();
    using var cmd = new SqlCommand(
        $"SELECT UserId FROM dbo.Employee WHERE DeptName IN ({string.Join(", ", names)}) AND IsActive = 1 ORDER BY UserId", conn);
    for (int i = 0; i < deptNames.Length; i++) cmd.Parameters.AddWithValue(names[i], deptNames[i]);
    Console.WriteLine($"SQL：{cmd.CommandText}");
    using var reader = cmd.ExecuteReader();
    while (reader.Read()) userIds.Add(((string)reader["UserId"]).Trim());
}
Console.WriteLine($"从 dbo.Employee 查到{string.Join("、", deptNames)}在职 {userIds.Count} 人：{string.Join("、", userIds)}");

// 一个人都没查到就不发：touser 为空时接口报错（14.8 节改坏 1）
if (userIds.Count == 0) { Console.WriteLine("没有接收人，不发送。请检查部门名称。"); return; }

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ② 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ③ 发消息：账号用 | 连起来（第 9 章讲过）
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = string.Join("|", userIds),
    msgtype = "text",
    agentid = agentId,
    text = new { content = "请于本周五前提交第四季度销售预测表。" },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ④ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
```

```
PS D:\wecom-msg\Ch14Demo> dotnet run -- 销售部,华东区
```

运行结果（模拟接口 + 沙箱 SQL Server 实测）：

```
SQL：SELECT UserId FROM dbo.Employee WHERE DeptName IN (@D0, @D1) AND IsActive = 1 ORDER BY UserId
从 dbo.Employee 查到销售部、华东区在职 5 人：LiSi、wangwu、zhangsan、zhaoliu、zhouba
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
  invaliduser：zhouba
```

```
[收到] lisi 李四  text  请于本周五前提交第四季度销售预测表。
[收到] wangwu 王五  text  请于本周五前提交第四季度销售预测表。
[收到] zhangsan 张三  text  请于本周五前提交第四季度销售预测表。
[收到] zhaoliu 赵六  text  请于本周五前提交第四季度销售预测表。
```

不传参数（实测）：

```
SQL：SELECT UserId FROM dbo.Employee WHERE DeptName IN (@D0) AND IsActive = 1 ORDER BY UserId
从 dbo.Employee 查到销售部在职 3 人：LiSi、zhangsan、zhouba
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
  invaliduser：zhouba
```

| 写法 | 为什么 |
|---|---|
| `StringSplitOptions.RemoveEmptyEntries \| StringSplitOptions.TrimEntries` | `销售部, 华东区,` 这样多了空格、多了逗号的输入也能正确拆开 |
| `deptNames.Select((d, i) => $"@D{i}")` | 只用序号生成参数名，和部门名的内容无关 |
| 打印 `cmd.CommandText` | 验证 SQL 里没有部门名。调试完可以去掉 |
| 部门很多时 | SQL Server 一条命令最多 2100 个参数，部门不会这么多；账号列表这么长时应该换成表值参数或临时表（本书不展开） |

在 VS 里传命令行参数：项目属性 →「调试」→「打开调试启动配置文件 UI」→「命令行参数」填 `销售部,华东区`（⚠ 界面未实机验证）。

### 练习 2 参考答案

思路：发送成功后，把两个字段拆开，各配一句原因，再逐个执行参数化的 UPDATE。`ExecuteNonQuery()` 的返回值是影响的行数，0 行说明表里找不到，要人工核对。

```csharp
// Ch14Demo\Program.cs（练习 2：把 invaliduser、unlicenseduser 回写到 Remark 列）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";
string deptName = "销售部";

// ① 先读库：和第 1 步一样，读完就关连接
var userIds = new List<string>();
using (var conn = new SqlConnection(connStr))
{
    conn.Open();
    using var cmd = new SqlCommand(
        "SELECT UserId FROM dbo.Employee WHERE DeptName = @DeptName AND IsActive = 1 ORDER BY UserId", conn);
    cmd.Parameters.AddWithValue("@DeptName", deptName);
    using var reader = cmd.ExecuteReader();
    while (reader.Read()) userIds.Add(((string)reader["UserId"]).Trim());
}
Console.WriteLine($"从 dbo.Employee 查到{deptName}在职 {userIds.Count} 人：{string.Join("、", userIds)}");

// 一个人都没查到就不发：touser 为空时接口报错（14.8 节改坏 1）
if (userIds.Count == 0) { Console.WriteLine("没有接收人，不发送。请检查部门名称。"); return; }

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ② 取 access_token（第 5 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString(json)); return; }
string token = (string)tokenJson["access_token"]!;

// ③ 发消息：账号用 | 连起来（第 9 章讲过）
var resp = await http.PostAsJsonAsync($"message/send?access_token={token}", new
{
    touser = string.Join("|", userIds),
    msgtype = "text",
    agentid = agentId,
    text = new { content = "请于本周五前提交第四季度销售预测表。" },
}, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

// ④ 判断结果（第 7 章讲过）：先看 errcode，再看有没有人没收到
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：{result.ToJsonString(json)}"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");

// ⑤ 回写备注：返回里的账号是小写，表里可能是 LiSi 这样的写法。
//    WeComDemo 用默认的不区分大小写排序规则，WHERE UserId = 'lisi' 能找到 'LiSi' 那一行
var marks = new List<(string UserId, string Remark)>();
foreach (string u in $"{result["invaliduser"]}".Split('|', StringSplitOptions.RemoveEmptyEntries))
    marks.Add((u, $"{DateTime.Now:yyyy-MM-dd} 发送时无效（invaliduser）：不在可见范围或企业微信里没有这个账号"));
foreach (string u in $"{result["unlicenseduser"]}".Split('|', StringSplitOptions.RemoveEmptyEntries))
    marks.Add((u, $"{DateTime.Now:yyyy-MM-dd} 没有基础接口许可（unlicenseduser）"));

if (marks.Count == 0) { Console.WriteLine("全部有效，不用回写。"); return; }
using var conn2 = new SqlConnection(connStr);
conn2.Open();
foreach (var m in marks)
{
    using var cmd = new SqlCommand("UPDATE dbo.Employee SET Remark = @Remark WHERE UserId = @UserId", conn2);
    cmd.Parameters.AddWithValue("@Remark", m.Remark);
    cmd.Parameters.AddWithValue("@UserId", m.UserId);
    int rows = cmd.ExecuteNonQuery();
    // 0 行说明表里找不到这个账号（例如库用了区分大小写的排序规则），要人工核对
    Console.WriteLine($"  回写 {m.UserId}：{rows} 行");
}
```

运行结果（`MOCK_UNLICENSED=lisi`，模拟接口 + 沙箱 SQL Server 实测）：

```
从 dbo.Employee 查到销售部在职 3 人：LiSi、zhangsan、zhouba
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
  回写 zhouba：1 行
  回写 lisi：1 行
```

```
[收到] zhangsan 张三  text  请于本周五前提交第四季度销售预测表。
```

执行 `SELECT UserId, EmpName, DeptName, IsActive, Remark FROM dbo.Employee ORDER BY UserId`（实测）：

```
UserId|EmpName|DeptName|IsActive|Remark
------|-------|--------|--------|------
LiSi|李四|销售部|1|2026-12-16 没有基础接口许可（unlicenseduser）
qianjiu|钱九|销售部|0|NULL
sunqi|孙七|行政部|1|NULL
wangwu|王五|华东区|1|NULL
zhangsan|张三|销售部|1|NULL
zhaoliu|赵六|华东区|1|NULL
zhouba|周八|销售部|1|2026-12-16 发送时无效（invaliduser）：不在可见范围或企业微信里没有这个账号
```

返回里是小写的 `lisi`，UPDATE 更新到了表里的 `LiSi` 那一行：WeComDemo 的排序规则是 `SQL_Latin1_General_CP1_CI_AS`（实测），比较不区分大小写。

| 写法 | 为什么 |
|---|---|
| 回写的是 Remark，不直接改 IsActive | invaliduser 的原因分不清（第 13 章），周八也可能只是不在可见范围。写备注交给人核对，确认离职后再改 IsActive |
| 每次覆盖 Remark | 只保留最近一次的情况。要保留历史，用第 30 章的发送记录表 |
| `List<(string UserId, string Remark)>` | 元组列表，只在这个程序里用，不值得定义类 |
| 第二个连接 `conn2` | 第一个连接读完就关了；发送后要写库，重新开一个。中间调接口的时间里不占连接 |
| 不自动重发给这些人 | 第 13 章：无效是数据问题，改好数据再发 |
