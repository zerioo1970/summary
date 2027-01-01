# 第 30 章 建 WebForm 网站并装驱动

> 第七部分 WebForm 实战和发布

## 这一章学什么

前 29 章已经在控制台程序里跑通连接、查询和数据类型。本章把同一套 MySql.Data 代码放进 ASP.NET Web Forms，做出一个能在浏览器显示 MySQL 版本的最小网站。学完能做到：

- 建立 ASP.NET Web 应用程序(.NET Framework)，选择“空”并启用 Web Forms。
- 用 NuGet 给网站安装 MySql.Data 26.10.0。
- 从 `web.config` 读取连接字符串，在 `Default.aspx` 显示 MySQL 版本。
- 分清 Web 应用程序项目与网站项目，知道本教程为什么选前者。

## 开始之前

- 已完成第 29 章，并能用 `app_invoice` 连接 `invoice_demo`。
- Visual Studio 2026 已安装“.NET Framework 项目和项模板”及“ASP.NET 和 Web 开发”工作负载。
- 本章完整项目在 `code/ch30/InvoiceWeb/`。
- ⚠ Visual Studio、IIS Express 和 Web Forms 页面无法在写作环境实机运行。界面步骤和页面效果标注“未实机验证”。相同的 `SELECT VERSION()` 数据库逻辑已用 MySQL 8.4.13 + MySql.Data 26.10.0 实测；C# 代码按 C# 7.3 和 net48 编译检查。

## 原理

### 30.1 这次只是换了程序入口

![页面请求流程](images/ch30-03-页面请求流程.png)

*图 30-1 浏览器请求页面后才打开数据库连接*

控制台程序从 `Main` 开始，Web Forms 页面从请求事件开始。本页第一次加载时进入 `Page_Load`，读取配置、打开连接、执行命令，把结果写到 Label。`MySqlConnection`、`MySqlCommand` 和 `using` 的用法没有变化。

不要把连接保存为页面字段、`static` 字段或 Session。每次请求在局部 `using` 中打开，用完立即归还连接池。第 13 章的规则在网站里更重要，因为多个请求会并发执行。

### 30.2 Web 应用程序与网站项目

两者都能运行 `.aspx`，但项目模型不同：

| 项目类型 | 识别方法 | 代码编译 | NuGet 和发布 |
|---|---|---|---|
| Web 应用程序（Web Application） | 有 `.csproj`，页面有 `CodeBehind` 和 `.designer.cs` | 生成网站程序集到 `bin` | 项目引用明确，适合本教程 |
| 网站项目（Web Site） | 通常没有 `.csproj`，常见 `CodeFile`，代码可放 `App_Code` | ASP.NET 可在运行时动态编译 | 也能装包，但引用和发布操作不同 |

本教程选择 Web 应用程序，因为项目文件、编译错误和发布内容更明确。已有系统若是网站项目，不要为了跟教程一致就转换项目；第 31 章按原项目类型加入驱动。

不要把“Web Forms”与“Web 应用程序项目”当成同一个概念。Web Forms 是页面框架，Web Application / Web Site 是项目组织方式。

### 30.3 `web.config` 是网站配置入口

控制台的 `App.config` 会复制成 `.exe.config`。网站由 ASP.NET 直接读取应用根目录的 `web.config`。两者都用 `<connectionStrings>` 和 `ConfigurationManager.ConnectionStrings["名字"]`。

`web.config` 改动通常会让应用重新启动。生产环境不要频繁改它，也不要把真实生产密码提交到代码库。第 12 章的 `configSource` 和第 35 章的部署保护会继续使用。

## 功能和目的

本章页面只回答一个问题：“网站进程能否加载驱动并连到目标 MySQL？”它适合首次接线和部署前冒烟检查。

它不该成为长期健康检查页面。页面把数据库版本和错误号显示给所有访问者会增加信息暴露。确认成功后应限制访问或删除，业务异常由第 34 章的友好提示和服务端日志处理。

## 方法

本章按最短闭环操作：

1. 用 Visual Studio 模板生成 Web 应用程序。
2. 用 NuGet 安装固定版本驱动，让引用和依赖可还原。
3. 在 `web.config` 配置连接字符串。
4. 添加一个 Default 页面，第一次加载时查版本。
5. 用控制台探针实测相同数据库命令；Web 页面保留“⚠ 未实机验证”边界。

不采用“复制一个 MySql.Data.dll 到 bin”的办法。该办法会漏掉依赖包，也不能让下一位开发者通过 NuGet 还原环境。

## 操作步骤

### 30.4 第一步：创建 Web 应用程序

⚠ 以下 Visual Studio 2026 界面未实机验证；不同安装组件或小版本的文字可能略有差异。

![创建 Web 项目](images/ch30-01-新建Web项目.png)

*图 30-2 创建项目界面示意图，与真实界面可能有细节差异*

1. 打开 Visual Studio，选择“创建新项目”。
2. 搜索 `ASP.NET Web 应用程序(.NET Framework)`。注意名称中必须有 `.NET Framework`，不要选 ASP.NET Core。
3. 项目名填 `InvoiceWeb`，框架选择 `.NET Framework 4.8`。
4. 在模板页选择“空”，勾选“Web Forms”，不要勾选 MVC 或 Web API。
5. 点击“创建”。

看到解决方案下有 `InvoiceWeb.csproj`、`Web.config` 和 `Properties`，项目属性的目标框架是 4.8，就算做对。

若搜索不到模板，打开 Visual Studio Installer，修改当前安装，勾选“ASP.NET 和 Web 开发”以及 .NET Framework 4.8 开发工具。安装后重启 Visual Studio。

### 30.5 第二步：安装 MySql.Data

在解决方案资源管理器中右击 **InvoiceWeb 项目**，不是解决方案，选择“管理 NuGet 程序包”。

![NuGet 安装驱动](images/ch30-02-NuGet安装.png)

*图 30-3 NuGet 包管理界面示意图，与真实界面可能有细节差异*

1. 程序包源选择 `nuget.org`，打开“浏览”。
2. 搜索并选择发布者为 Oracle 的 `MySql.Data`。
3. 版本选择 **26.10.0**，项目勾选 InvoiceWeb，点击“安装”。
4. 查看更改并接受许可证。
5. 生成项目一次。

本仓库按 `packages.config` 形式保存完整解析结果。安装后应看到：

- 引用中有 `MySql.Data`；
- 项目根目录有 `packages.config`；
- 生成后 `bin` 中有 `MySql.Data.dll` 和依赖 dll；
- `web.config` 可能由 NuGet 加入程序集绑定重定向。不同 NuGet 客户端生成的重定向内容可能不同，不要照抄另一台电脑的版本号。

第 7 章已经解释 14 个包。这里仍要通过 NuGet 安装，不要只复制仓库里的 `packages.config` 后期待 dll 自动出现；先还原包并生成项目。

### 30.6 第三步：写连接字符串

把下面节点放在 `web.config` 的 `<configuration>` 直接子级。完整文件见 `code/ch30/InvoiceWeb/Web.config`。

```xml
<connectionStrings>
  <add name="InvoiceMySql"
       providerName="MySql.Data.MySqlClient"
       connectionString="Server=192.168.1.60;Port=3306;Database=invoice_demo;Uid=app_invoice;Pwd=Inv#App2027;CharSet=utf8mb4;SslMode=Preferred;" />
</connectionStrings>
```

按实际服务器修改 Server、Uid 和 Pwd。不要把 `<connectionStrings>` 放进 `<system.web>`，否则 ASP.NET 会报配置节无法识别。

这里沿用教程练习密码，方便第一次跑通。真实项目把私密值移到不进 Git 的配置文件，并限制文件权限。

### 30.7 第四步：添加 Web Form

右击项目，选择“添加 → 新建项 → Web 窗体”，名称填 `Default.aspx`。Web 应用程序会生成三个关联文件：

```text
Default.aspx
├─ Default.aspx.cs
└─ Default.aspx.designer.cs
```

页面标记完整内容如下：

```aspx
<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="Default.aspx.cs" Inherits="InvoiceWeb._Default" %>

<!DOCTYPE html>
<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <meta charset="utf-8" />
    <title>MySQL 连接检查</title>
</head>
<body>
    <form id="form1" runat="server">
        <main>
            <h1>MySQL 连接检查</h1>
            <asp:Label ID="lblResult" runat="server" />
        </main>
    </form>
</body>
</html>
```

`CodeBehind` 指向源文件，`Inherits` 必须与代码后的命名空间和类名完全一致。`runat="server"` 让 Label 成为服务端控件。

代码后置文件完整内容：

```csharp
using System;
using System.Configuration;
using MySql.Data.MySqlClient;

namespace InvoiceWeb
{
    public partial class _Default : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack)
            {
                return;
            }

            ConnectionStringSettings setting =
                ConfigurationManager.ConnectionStrings["InvoiceMySql"];
            if (setting == null)
            {
                lblResult.Text = "配置错误：找不到 InvoiceMySql 连接字符串。";
                return;
            }

            try
            {
                using (MySqlConnection conn = new MySqlConnection(setting.ConnectionString))
                using (MySqlCommand cmd = new MySqlCommand("SELECT VERSION()", conn))
                {
                    conn.Open();
                    string version = Convert.ToString(cmd.ExecuteScalar());
                    lblResult.Text = "连接成功，MySQL 版本：" +
                        Server.HtmlEncode(version);
                }
            }
            catch (MySqlException ex)
            {
                // 第 34 章会把详细异常写入安全日志；本页先避免向浏览器暴露连接信息。
                lblResult.Text = "连接失败，MySQL 错误号：" + ex.Number;
            }
        }
    }
}
```

Designer 文件声明页面标记中的服务端控件：

```csharp
namespace InvoiceWeb
{
    public partial class _Default
    {
        protected global::System.Web.UI.HtmlControls.HtmlForm form1;
        protected global::System.Web.UI.WebControls.Label lblResult;
    }
}
```

通常由 Visual Studio 根据 `.aspx` 自动维护 Designer。若你重命名控件后字段没更新，右击页面执行“转换为 Web 应用程序”可尝试重新生成；先提交或备份，避免覆盖手工改动。

### 30.8 第五步：运行页面

⚠ IIS Express 页面运行未实机验证。

1. 右击 `Default.aspx`，选择“设为起始页”。
2. 按 `Ctrl+F5` 启动且不调试。
3. 浏览器打开类似 `https://localhost:44300/Default.aspx` 的地址。
4. 预期页面显示：

```text
MySQL 连接检查
连接成功，MySQL 版本：8.4.13
```

端口由本机项目设置决定。版本号应以实际服务器返回为准。看到“连接成功”且版本与 `SELECT VERSION()` 一致，就算做对。

页面使用 `Server.HtmlEncode` 输出驱动返回文字。版本字符串通常可信，但把外部数据编码后再放进 HTML 是网站的默认安全边界。

### 30.9 数据库逻辑的实测边界

写作环境不能启动 .NET Framework Web Forms，但 `code/ch30/Ch30VersionProbe/Program.cs` 用完全相同的连接和 SQL 做了探针。C# 7.3、net48 编译通过，MySQL 8.4.13 实测输出：

```text
连接成功，MySQL 版本：8.4.13
```

这证明驱动、账号和 SQL 路径可行，不等于证明 IIS Express、`web.config` 读取或页面生命周期已在真实 Windows 环境验证。后者必须按 30.8 在读者电脑验收。

### 30.10 故意改错：连接字符串名字不一致

把代码里的 `InvoiceMySql` 临时改成 `InvoiceMysqlX`，保持配置不动。页面应显示：

```text
配置错误：找不到 InvoiceMySql 连接字符串。
```

如果直接对 null 取 `.ConnectionString`，只会得到 `NullReferenceException`，不容易看出是名字错。恢复一致名称后重新运行。

## ⚠ 常见问题

### 找不到 ASP.NET Web 应用程序(.NET Framework)

**现象**：新建项目只能看到 ASP.NET Core 或普通类库。

**原因**：没有安装 ASP.NET 和 Web 开发工作负载，或筛选条件排除了 C# / Windows / Web。

**处理步骤**：关闭 VS；用 Visual Studio Installer 修改安装；勾选 ASP.NET 和 Web 开发及 .NET Framework 4.8 开发工具；安装后清除模板筛选重新搜索。

**怎样算处理好**：模板名称含 `.NET Framework`，创建页能选框架 4.8 和 Web Forms。

**怎样预防**：给新开发机的环境清单写明工作负载和目标框架开发包。

### 页面报 Could not load file or assembly MySql.Data

**现象**：生成成功或打开页面时提示无法加载 MySql.Data 或某个依赖程序集。

**原因**：NuGet 包未还原、bin 缺 dll，或绑定重定向与实际 dll 版本不一致。

**处理步骤**：还原 NuGet 包；清理并重新生成；核对引用属性“复制本地=True”；检查 bin 和绑定重定向；不要从别的项目只复制单个 dll。

**怎样算处理好**：bin 中驱动及依赖完整，页面不再出现程序集加载异常。

**怎样预防**：提交 packages.config / 项目包引用和配置，发布前检查 bin 清单。

### 配置文件的 connectionStrings 节无法识别

**现象**：页面返回配置错误，指出不能识别 `connectionStrings`。

**原因**：把该节放进了 `system.web`，或 XML 结束标签位置错误。

**处理步骤**：确认它是 `configuration` 的直接子节点；检查 XML 成对标签；重新生成并运行。

**怎样算处理好**：`ConfigurationManager.ConnectionStrings["InvoiceMySql"]` 返回非 null。

**怎样预防**：从完整 Web.config 修改，不在多个片段之间猜嵌套位置。

### 网站项目里没有 designer.cs

**现象**：已有网站只有 `.aspx` 和 `.aspx.cs`，页面指令使用 `CodeFile`。

**原因**：它可能是 Web Site，不是本章创建的 Web Application。

**处理步骤**：先确认是否有 `.csproj`；不要随意添加 Designer 或改 CodeFile；按网站项目原有方式添加页面和 NuGet 引用。

**怎样算处理好**：项目保持原类型，页面能编译并加载驱动。

**怎样预防**：接手网站先识别项目模型，再选择安装和发布步骤。

## 🎯 动手练习

**练习 1**：把页面查询改为 `SELECT DATABASE()`。

验收标准：页面显示 `invoice_demo`；仍从 `web.config` 取连接字符串；命令和连接都在 using 中。

**练习 2**：把配置名字改为 `InvoiceMySqlDev`。

验收标准：配置和 C# 同时修改后页面成功；只改一处时显示明确的“找不到连接字符串”，不出现 NullReferenceException。

## 📌 一句话总结

Web Forms 只是换了请求入口，MySqlConnection 的用法不变。

## 和 SqlClient 的对照

| 项 | SQL Server（SqlClient） | MySQL（MySql.Data） | 要注意什么 |
|---|---|---|---|
| NuGet / 引用 | System.Data.SqlClient 常由框架提供 | 安装 MySql.Data 及依赖 | 不要只复制一个 dll |
| 配置节 | web.config 的 connectionStrings | 相同 | providerName 不同 |
| 连接对象 | SqlConnection | MySqlConnection | 都应局部 using |
| 查版本 | `SELECT @@VERSION` | `SELECT VERSION()` | SQL 函数不同 |
| 页面项目 | Web Application / Web Site 都可 | 两者也都可 | 安装与编译模型不同 |

## 下一章

下一章不新建干净项目，而是在已有 Web Forms 网站中识别旧驱动、迁移手工引用，并让 SqlClient 与 MySqlClient 安全共存。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

**练习 1**

把命令改为：

```csharp
using (MySqlCommand cmd = new MySqlCommand("SELECT DATABASE()", conn))
```

其余代码不变。输出应为 `连接成功，MySQL 版本：invoice_demo`；为了文字准确，也可以把 Label 前缀改为“当前数据库：”。

**练习 2**

`web.config` 使用 `name="InvoiceMySqlDev"`，C# 使用：

```csharp
ConfigurationManager.ConnectionStrings["InvoiceMySqlDev"];
```

两处名称必须逐字符一致。先判断 setting 是否为 null，能把配置问题与数据库连接问题分开。
