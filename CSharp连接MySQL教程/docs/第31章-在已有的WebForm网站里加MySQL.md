# 第 31 章 在已有的 WebForm 网站里加 MySQL

> 第七部分 WebForm 实战和发布

## 这一章学什么

已有网站不能按新项目处理。它可能有手工复制的旧驱动、GAC 程序集、多个类库引用或生产专用配置。本章完成一次可回滚的迁移，并让 SqlClient 与 MySqlClient 在同一页面中不混淆。

学完能做到：

- 先盘点项目类型、bin、packages.config、web.config、项目引用和 GAC。
- 把手工 MySql.Data 引用迁到 NuGet，不覆盖未知来源的 dll。
- 用类型别名让 SqlClient 与 MySqlClient 明确共存。
- 在测试环境回归原页面，失败时按基线回滚。

## 开始之前

- 已完成第 30 章，知道 Web Application 与 Web Site 的区别。
- 准备已有网站的**测试副本**、对应测试数据库和当前可运行发布包。不要直接在生产网站操作。
- 本章示例文件在 `code/ch31/`。
- MySQL 查询在 MySQL 8.4.13 + MySql.Data 26.10.0 实测，代码按 C# 7.3 / net48 编译检查。
- ⚠ 写作环境没有真实 SQL Server 和 Windows Web Forms，因此员工查询、GAC 检查、页面显示和 Visual Studio 操作未实机验证。

## 原理

### 31.1 已有网站先取证，再改引用

![已有网站改造顺序](images/ch31-01-改造顺序.png)

*图 31-1 备份、盘点、迁移、回归和回滚的顺序*

“项目引用里的版本”“bin 里的实际文件”“运行时最终加载的程序集”可能不是同一个来源。Web Application 的项目引用可能指向旧文件；Web Site 可能只靠 bin；机器上的 GAC 还可能让本机成功、服务器失败。

因此先记录，再修改。不要先把新版 `MySql.Data.dll` 覆盖进 bin。单独替换主 dll 会留下旧依赖和错误的绑定重定向。

### 31.2 手工引用迁到 NuGet

NuGet 的目的不只是下载 dll。它把包版本写进项目、还原依赖，并使下一台电脑能重建相同引用。迁移的安全单位是“驱动及其依赖和配置”，不是单个文件。

不该迁移的情况：当前变更窗口只允许紧急修复，且没有测试环境和回滚包。此时先记录技术债，不能把依赖升级混进无关修复。

### 31.3 两套客户端类名要明确

`System.Data.SqlClient` 和 `MySql.Data.MySqlClient` 都有 Connection、Command 和 Parameter。若同时写短类名或引入同名类型，维护者容易把连接和命令配错。

![双数据库页面](images/ch31-03-双数据库页面.png)

*图 31-2 两条连接各自查询，不共享 Connection 或事务的页面示意图，与真实界面可能有细节差异*

本章用 C# 类型别名：

```csharp
using SqlConnection = System.Data.SqlClient.SqlConnection;
using SqlCommand = System.Data.SqlClient.SqlCommand;
using MySqlConnection = MySql.Data.MySqlClient.MySqlConnection;
using MySqlCommand = MySql.Data.MySqlClient.MySqlCommand;
```

别名只消除代码歧义，不会让两个数据库加入同一个事务。页面分别查询后在内存中组合显示；第 36 章再比较跨库方案。

## 功能和目的

本章流程用于“业务网站继续运行，同时逐步加 MySQL”。它保护三样东西：原页面行为、可还原的依赖版本、生产发布边界。

不要借这次接入顺便升级全部 NuGet 包、改项目类型或重构数据访问层。变化越多，回归失败时越难确定原因。

## 方法

![检查旧网站](images/ch31-02-检查旧网站.png)

*图 31-3 旧网站引用盘点界面示意图，与真实界面可能有细节差异*

本章分四阶段：

1. 保存源代码提交、发布目录副本、数据库测试基线和配置副本。
2. 只读盘点项目类型、包、dll、配置、GAC 和调用点。
3. 在测试分支或测试副本迁移到 NuGet，先生成，再加入新页面。
4. 回归原页面和新页面；失败则恢复整套基线，不拼凑回退。

## 操作步骤

### 31.4 建立可回滚基线

在开始前记录：

| 项 | 要保存的内容 | 回滚用途 |
|---|---|---|
| 源代码 | 当前提交号或只读压缩包 | 恢复项目、页面和配置 |
| 发布包 | 当前生产目录的离线副本 | 恢复 bin 和 web.config |
| NuGet | packages.config / PackageReference 和 packages.lock（若有） | 恢复依赖版本 |
| 配置 | 测试、生产分别保存；密码副本放受控位置 | 防止覆盖环境值 |
| 数据 | 测试库快照或可重复建库脚本 | 回归后恢复数据 |

备份不是把 `web.config` 复制进公共仓库。真实密码仍放在有访问控制的位置。

验收：你能说出“哪一个提交、哪一个发布包、哪一个配置”是改造前基线，并能在测试机器恢复。

### 31.5 识别项目类型和旧驱动

在网站解决方案目录用 PowerShell 执行只读脚本：

```powershell
PS D:\Sites\ExistingInvoiceWeb> powershell -ExecutionPolicy Bypass -File .\Inspect-MySqlDriver.ps1
```

完整脚本在 `code/ch31/Inspect-MySqlDriver.ps1`，它检查：

- 是否存在 `.csproj`；没有时可能是 Web Site。
- 所有 `packages.config`，防止只看网站项目漏掉类库。
- web.config 中 MySql、bindingRedirect 和 connectionStrings 相关行。
- 项目目录、bin 下每个 `MySql.Data.dll` 的程序集版本。
- `C:\Windows\Microsoft.NET\assembly` 下可能存在的 GAC 版本。

⚠ PowerShell 和 GAC 路径未在 Windows 实机验证。GAC 也可用 Visual Studio 开发人员命令提示符的 `gacutil -l MySql.Data` 检查，但 `gacutil` 属于 SDK 工具，不保证生产服务器安装。

另外在 Visual Studio 中逐个检查项目“引用 → MySql.Data → 属性”：版本、路径、复制本地。全局搜索：

```text
MySql.Data
MySqlClient
MySqlConnection
providerName
```

把调用页面、类库和配置名称列成表。看到旧版不等于马上删除；先确认谁在用。

### 31.6 判断三种起点

| 起点 | 证据 | 做法 |
|---|---|---|
| 从没使用 MySQL | 无包、无引用、无 bin dll、无调用代码 | 按第 30 章安装 26.10.0 |
| NuGet 已管理 | packages.config 或 PackageReference 有 MySql.Data | 先按现有版本还原并回归，再决定是否升级 |
| 手工引用 | csproj HintPath 指向自建 lib，或 Web Site 只有 bin dll | 记录版本和依赖，移除旧引用后用 NuGet 安装 |

若网站和类库引用不同版本，先把依赖关系画清。不要通过在 web.config 随便加一个 bindingRedirect 掩盖二进制不兼容；统一包版本，重新编译所有相关项目。

### 31.7 从手工引用迁到 NuGet

以下操作只在测试副本完成：

1. 提交或备份当前状态，停止 IIS Express 调试。
2. 在 Visual Studio 中删除项目对旧 `MySql.Data` 的引用。Web Site 则先记录 bin 文件，再从测试副本移走旧驱动及确认属于它的旧依赖。
3. 不要删除其他业务程序集，不要清空整个 bin。
4. 右击实际使用驱动的项目，安装 `MySql.Data` **26.10.0**。若多个类库直接引用驱动，每个项目都应使用同一版本。
5. 检查 NuGet 对 packages.config / 项目文件 / web.config 的改动。
6. 清理并重新生成解决方案，确认 bin 的 MySql.Data 和依赖来自 NuGet。
7. 运行改造前已有的 MySQL 页面。如果老代码使用 `SslMode=None` 等已删除写法，按第 8 章迁移，不要降回未知旧版来绕过。

若迁移失败，恢复源代码和完整发布包，再分析错误。不要只把旧主 dll 复制回来并保留新依赖。

### 31.8 两种连接字符串并存

把两个 `<add>` 放在同一个 `<connectionStrings>` 中：

```xml
<connectionStrings>
  <add name="HrSqlServer"
       providerName="System.Data.SqlClient"
       connectionString="Data Source=SQL01;Initial Catalog=HRDB;Integrated Security=True;" />
  <add name="InvoiceMySql"
       providerName="MySql.Data.MySqlClient"
       connectionString="Server=192.168.1.60;Port=3306;Database=invoice_demo;Uid=app_invoice;Pwd=Inv#App2027;CharSet=utf8mb4;SslMode=Preferred;" />
</connectionStrings>
```

名称表达用途，不用 `ConnectionString1`。两个 providerName 不同。生产密码处理沿用第 12 章，不能把示例密码直接发布。

### 31.9 添加双数据库检查页

完整页面在 `code/ch31/ExistingInvoiceWeb/`。关键点：

- `LoadEmployeeName` 只使用 SqlConnection / SqlCommand。
- `LoadUnusedInvoiceCount` 只使用 MySqlConnection / MySqlCommand。
- 两个方法各自读取命名连接字符串，各自打开和关闭连接。
- 登录名按最后一个反斜杠截取，既兼容 `DOMAIN\zhangsan`，也兼容 `zhangsan`。

MySQL 查询：

```sql
SELECT COUNT(*) FROM input_invoice
WHERE submit_by = @submitBy AND apply_status = 0
```

初始数据实测：

```text
zhangsan 未使用发票：7
```

SQL Server 示例使用假定的 `HRDB.dbo.Employee(LoginName, EmpName)`，参数化查询当前登录人。⚠ 该表结构、SQL Server 连接和页面组合未实机验证，必须按你的真实员工表修改后在测试环境验收。它用于说明共存边界，不是本教程的依赖环境。

### 31.10 生成与回归测试

先生成整个解决方案，不只生成网站。按清单执行：

- 原 SQL Server 页面查询、保存、导出正常。
- 原 MySQL 页面（若有）结果与迁移前一致。
- 新页面的 MySQL 计数与 DBeaver 同一账号查询一致。
- SQL Server 配置缺失时，新页面显示“未配置 HrSqlServer”，不影响 MySQL 探针。
- bin 不含多个不同来源的 MySql.Data.dll。
- 测试日志无程序集加载、绑定或认证异常。

Web Forms 页面未实机验证；MySQL 方法已用 `Ch31MySqlProbe` 在 MySQL 8.4.13 实测，net48 / C# 7.3 编译通过。

### 31.11 故意改错：去掉类型别名

同时添加：

```csharp
using System.Data.SqlClient;
using MySql.Data.MySqlClient;
```

再写 `Connection conn` 或把两个库都想当然写成同一种短名，会出现类型不存在、歧义或命令与连接不匹配。恢复显式别名。别名的价值是让代码审查者一眼看出每条 SQL 去哪个数据库。

## ⚠ 常见问题

### 本机正常，服务器找不到 MySql.Data

**现象**：开发机页面正常，测试服务器报 Could not load file or assembly。

**原因**：本机从 GAC 或旧目录加载了驱动，发布包 bin 没有完整依赖。

**处理步骤**：查看开发机引用 Path 和加载位置；把引用改为 NuGet 且复制本地；重新生成发布包；核对服务器 bin；不要在服务器临时装 GAC 版来掩盖缺包。

**怎样算处理好**：干净测试机只靠发布包即可运行，bin 依赖完整。

**怎样预防**：构建和发布从 NuGet 还原，部署清单检查 bin，不依赖机器 GAC。

### 升级后旧页面报 SslMode 或 utf8mb3 错误

**现象**：新驱动加载成功，但旧连接字符串或老服务器行为报错。

**原因**：旧版参数值或字符集行为已变化。

**处理步骤**：保留完整错误；按第 8 章核对 SslMode、认证和 utf8mb3；在测试配置修正；回归所有调用点。

**怎样算处理好**：新旧页面均使用同一受支持版本，连接和中文数据测试通过。

**怎样预防**：驱动升级单独安排测试，不混在业务改动中。

### 两个类库引用不同 MySql.Data

**现象**：生成时出现版本冲突，或运行时绑定到意外版本。

**原因**：只升级了网站项目，直接使用驱动的类库仍引用旧版。

**处理步骤**：列出所有引用项目；统一 NuGet 版本；删除手工引用；重新编译整个解决方案；确认 bin 只有一套程序集。

**怎样算处理好**：构建无冲突警告，实际加载版本与锁定版本一致。

**怎样预防**：在解决方案级管理包版本，升级时搜索所有项目。

### 回滚后仍报加载错误

**现象**：复制回旧 MySql.Data.dll 后仍失败。

**原因**：只回退主 dll，依赖、web.config 绑定或类库仍是新版本。

**处理步骤**：停止测试站点；恢复完整源代码提交和完整发布包；清除临时编译目录后重启应用；验证基线。

**怎样算处理好**：网站回到迁移前可重复运行状态。

**怎样预防**：把发布包作为整体回滚，不做单文件拼凑回退。

## 🎯 动手练习

**练习 1**：在自己的测试网站运行盘点，不做任何修改。

验收标准：写出项目类型、MySql.Data 来源和版本、bin 实际版本、GAC 是否存在、调用项目清单；没有覆盖或删除文件。

**练习 2**：在双数据库页新增两个独立状态 Label。

验收标准：SQL Server 失败不会让 MySQL 的错误被误报为同一连接；代码中的每个 Connection 和 Command 从类型名就能看出数据库；不共享事务。

## 📌 一句话总结

已有网站先盘点和备份，再统一驱动并回归原页面。

## 和 SqlClient 的对照

| 项 | SqlClient | MySql.Data | 共存注意点 |
|---|---|---|---|
| 连接类型 | SqlConnection | MySqlConnection | 用别名或完整类型名 |
| 配置名 | HrSqlServer | InvoiceMySql | 同节不同名称和 provider |
| 参数类型 | SqlDbType | MySqlDbType | 不要混用枚举 |
| 事务 | SqlTransaction | MySqlTransaction | 不能组成普通本地事务 |
| 部署 | 框架程序集为主 | NuGet 驱动及依赖 | 不依赖开发机 GAC |

## 下一章

下一章用 MySQL 做完整“未使用发票”查询页，包括票夹、销售方、日期条件、GridView 和自定义分页。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

**练习 1**

参考记录表：

```text
项目类型：Web Application（找到 ExistingInvoiceWeb.csproj）
包格式：packages.config
项目引用：MySql.Data 8.0.33，Path 指向 packages
bin：MySql.Data.dll AssemblyVersion=8.0.33.0
GAC：未找到
调用项目：ExistingInvoiceWeb、InvoiceService
配置：InvoiceMySql，存在 System.Memory 绑定重定向
```

实际内容以你的只读盘点为准。信息不齐时不要开始迁移。

**练习 2**

分别包住两个方法调用：

```csharp
try
{
    lblEmployee.Text = LoadEmployeeName(User.Identity.Name);
}
catch (Exception)
{
    lblEmployee.Text = "SQL Server 查询失败";
}

try
{
    lblInvoiceCount.Text = LoadUnusedInvoiceCount("zhangsan").ToString();
}
catch (Exception)
{
    lblInvoiceCount.Text = "MySQL 查询失败";
}
```

这里只给用户分开的提示。第 34 章会把异常写到服务端安全日志，不能在浏览器显示连接字符串或堆栈。
