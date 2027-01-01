# C# 连接 MySQL 新手教程

> **版本基线**
> - 数据库：MySQL 8.4 LTS 社区版（写作时 8.4.13）；图形工具 DBeaver 社区版
> - 程序：C# + .NET Framework 4.8 + Visual Studio 2026；前面的章节用「控制台应用(.NET Framework)」讲清每一步，第七部分把同样的代码放进 ASP.NET WebForm 网站
> - 驱动（NuGet 包）：**MySql.Data 26.10.0**（Oracle 官方驱动，正文主线）；**MySqlConnector 3.1.1**（社区驱动，第 9、10 章讲安装、使用和切换）
> - 部署：Windows Server + IIS
> - 正文里的 SQL 输出、驱动行为和报错信息都在 MySQL 8.4 上实测（驱动行为用同一个 NuGet 包在 .NET 10 上测）；Visual Studio 界面、`App.config` / `web.config` 读取、WebForm 页面和 IIS 操作无法在写作环境实测，标注「⚠ 未实机验证」

## 这本教程写给谁

- 会写 C# WebForm + SQL Server 程序、**第一次用 C# 连 MySQL** 的开发人员。
- 学完能做到：装好驱动，写对连接字符串；能查询、分页、按多个条件查询、增删改、用事务、调用 MySQL 存储过程；在新网站或已有的 WebForm 网站里做查询页和录入页，发布到 IIS 后也能连上；连不上、报错、查不出数据、乱码时知道怎么查。
- C# 和 ADO.NET 里容易迷糊的地方（`using`、`DBNull`、返回值类型转换）讲细，不跳步。
- 读者熟悉的 `SqlConnection` / `SqlCommand` 写法在每章末尾正式对照，附录 D 集中成一张表。
- MySQL 本身的 SQL 写法只讲本书用到的部分。想系统学 MySQL，看本仓库的 `MySQL8.4新手教程/`。本书不依赖它，可以单独读。

## 每章怎么写

| 顺序 | 小节 | 写什么 |
|---|---|---|
| 1 | 这一章学什么 | 学完能做到什么 |
| 2 | 开始之前 | 需要先完成哪一章、准备什么 |
| 3 | 原理 | 它是什么、为什么这样设计，配图说明 |
| 4 | 功能和目的 | 能解决什么问题，**什么时候不该用** |
| 5 | 方法 | 有几种做法，本章用哪种、为什么 |
| 6 | 操作步骤 | 编号步骤，每步标明在哪里操作（Visual Studio 菜单路径 / `PS C:\Users\zhang>` / `mysql>` / DBeaver），给完整代码、实测输出和「看到什么算做对」；再故意改错一处，看报错是什么、为什么 |
| 7 | ⚠ 常见问题 | 每个问题固定写：现象 → 原因 → 处理步骤 → 怎样算处理好 → 怎样预防 |
| 8 | 🎯 动手练习 | 1–2 题，每题带验收标准 |
| 9 | 📌 一句话总结 | |
| 10 | 和 SqlClient 的对照 | 小表：SQL Server 怎么写 → MySQL 怎么写 → 要注意什么 |
| 11 | 下一章 | |
| 12 | 参考答案 | 放在文末，和正文隔开 |

其他约定：

- 内容完整优先，单章可以超过 400 行；每章新概念不超过 3 个。
- 原理图和界面示意图用 HTML 画成 PNG，流程用 Mermaid；界面示意图下注明「示意图，与真实界面可能有细节差异」。
- 报错信息贴英文原文，中文版 Visual Studio 只是外层提示翻译了，驱动返回的错误文字相同。
- 标「📖 遇到时再看」的章节不影响后面的学习，第一次可以跳过，遇到对应问题时再回来读。
- 文件组织：正文 `docs/第NN章-标题.md`，图片 `docs/images/chNN-序号-中文名.png`，代码 `code/chNN/`，建库脚本 `code/sql/`。

## 示例环境

| 项 | 值 |
|---|---|
| 读者电脑 | Windows 11，用户 zhang，工作目录 `D:\mysql-study` |
| MySQL 服务器 | `192.168.1.60`，端口 3306；第 2 章也讲在自己电脑上装一个（`127.0.0.1`） |
| 练习库 | `invoice_demo`：票夹表 `invoice_folder`、发票表 `input_invoice`、使用记录表 `invoice_use_log`、存储过程 `get_input_invoice_info` |
| 程序账号 | `app_invoice`，只授予 `invoice_demo` 库的必要权限 |
| 项目 | 控制台 `Ch04Demo`……（每章一个），WebForm 网站 `InvoiceWeb` |

示例业务是「进项发票」：员工把发票放进不同的票夹，页面按票夹列出还没使用的发票，可以录入新发票、把发票标记为已使用。

## 最短路径和完整路径

- **最短路径**：第 1–7、11–12、14–22、24–25、30、32–33 章，共 23 章，约 23 小时，做出一个能按票夹和条件查询、分页、录入发票、标记已使用的 WebForm 页面。
- **完整路径**：37 章 + 附录 A–E，约 46 小时，每天 2 小时约 23 天。

## 进度

| 部分 | 章节 | 状态 |
|---|---|---|
| 一 原理和准备 | 1–5 | ✅ |
| 二 驱动的安装和使用 | 6–10 | ✅ |
| 三 建立连接 | 11–14 | ✅ |
| 四 执行 SQL | 15–23 | ✅ |
| 五 存储过程 | 24–26 | ✅ |
| 六 数据类型、中文和日期 | 27–29 | ✅ |
| 七 WebForm 实战和发布 | 30–35 | ✅ |
| 八 对照和进阶 | 36–37 | ✅ |
| 附录 | A–E | ✅ |

## 目录

每章的小节和常见问题见 [详细目录](详细目录.md)。

### 第一部分 原理和准备

1. **[C# 程序是怎样和 MySQL 对话的](docs/%E7%AC%AC01%E7%AB%A0-CSharp%E7%A8%8B%E5%BA%8F%E6%98%AF%E6%80%8E%E6%A0%B7%E5%92%8CMySQL%E5%AF%B9%E8%AF%9D%E7%9A%84.md)**：客户端和服务器、3306 端口、驱动的作用，ADO.NET 的 Connection / Command / DataReader / DataAdapter 各管什么
2. **[准备练习用的 MySQL 8.4](docs/%E7%AC%AC02%E7%AB%A0-%E5%87%86%E5%A4%87%E7%BB%83%E4%B9%A0%E7%94%A8%E7%9A%84MySQL8.4.md)**：没有 MySQL 时在 Windows 上装一个；建练习库 `invoice_demo`、表和示例数据，建程序专用账号
3. **[先测网络和账号，装好图形工具](docs/%E7%AC%AC03%E7%AB%A0-%E5%85%88%E6%B5%8B%E7%BD%91%E7%BB%9C%E5%92%8C%E8%B4%A6%E5%8F%B7%EF%BC%8C%E8%A3%85%E5%A5%BD%E5%9B%BE%E5%BD%A2%E5%B7%A5%E5%85%B7.md)**：从 Windows 测 3306 端口，用 `mysql` 客户端以程序账号登录，用 DBeaver 看表和数据、执行 `.sql` 脚本
4. **[建第一个控制台项目](docs/%E7%AC%AC04%E7%AB%A0-%E5%BB%BA%E7%AC%AC%E4%B8%80%E4%B8%AA%E6%8E%A7%E5%88%B6%E5%8F%B0%E9%A1%B9%E7%9B%AE.md)**：在 VS 2026 里建「控制台应用(.NET Framework)」，认识项目文件、`App.config`、引用；试一下用 `SqlConnection` 连 MySQL，看它为什么连不上
5. **[最快跑通一次：连上 MySQL 查出版本](docs/%E7%AC%AC05%E7%AB%A0-%E6%9C%80%E5%BF%AB%E8%B7%91%E9%80%9A%E4%B8%80%E6%AC%A1%EF%BC%9A%E8%BF%9E%E4%B8%8AMySQL%E6%9F%A5%E5%87%BA%E7%89%88%E6%9C%AC.md)**：用 NuGet 装 MySql.Data，写 10 行代码打开连接、执行 `SELECT VERSION()`；先跑通，细节在后面各章展开

### 第二部分 驱动的安装和使用

6. **[两个驱动：MySql.Data 和 MySqlConnector](docs/%E7%AC%AC06%E7%AB%A0-%E4%B8%A4%E4%B8%AA%E9%A9%B1%E5%8A%A8%EF%BC%9AMySql.Data%E5%92%8CMySqlConnector.md)**：谁开发、许可证、版本号规则、支持哪些 .NET 版本、怎么选
7. **[安装 MySql.Data](docs/%E7%AC%AC07%E7%AB%A0-%E5%AE%89%E8%A3%85MySql.Data.md)**：NuGet 图形界面和程序包管理器控制台两种装法，依赖包，`bin` 里多了哪些 dll，`App.config` 里的绑定重定向，没有外网时怎么装
8. **MySql.Data 使用注意事项**（📖 遇到时再看）：查看项目里现在用的版本，升级旧版本（6.x / 8.0）要注意什么，`Could not load file or assembly` 怎么处理
9. **安装和使用 MySqlConnector**（📖 遇到时再看）：安装、命名空间、第一次连接
10. **从 MySql.Data 换成 MySqlConnector**（📖 遇到时再看）：要改哪几处，两个驱动行为不同的地方对照

### 第三部分 建立连接

11. **[连接字符串逐项讲解](docs/%E7%AC%AC11%E7%AB%A0-%E8%BF%9E%E6%8E%A5%E5%AD%97%E7%AC%A6%E4%B8%B2%E9%80%90%E9%A1%B9%E8%AE%B2%E8%A7%A3.md)**：Server、Port、Database、Uid、Pwd、CharSet、SslMode、超时等参数，用 `MySqlConnectionStringBuilder` 拼
12. **[连接字符串放进配置文件](docs/%E7%AC%AC12%E7%AB%A0-%E8%BF%9E%E6%8E%A5%E5%AD%97%E7%AC%A6%E4%B8%B2%E6%94%BE%E8%BF%9B%E9%85%8D%E7%BD%AE%E6%96%87%E4%BB%B6.md)**：`App.config` / `web.config` 的 `<connectionStrings>`，`ConfigurationManager` 读取，密码怎样不进代码库
13. **[打开和关闭连接](docs/%E7%AC%AC13%E7%AB%A0-%E6%89%93%E5%BC%80%E5%92%8C%E5%85%B3%E9%97%AD%E8%BF%9E%E6%8E%A5.md)**：`using` 的作用，连接池原理（为什么 Close 以后连接没断）
14. **[连不上、超时怎么查](docs/%E7%AC%AC14%E7%AB%A0-%E8%BF%9E%E4%B8%8D%E4%B8%8A%E8%B6%85%E6%97%B6%E6%80%8E%E4%B9%88%E6%9F%A5.md)**：按报错逐条排查（Unable to connect、Access denied、认证方式、SSL、Unknown database、连接超时、命令超时）

### 第四部分 执行 SQL

15. **[查一个值：ExecuteScalar](docs/%E7%AC%AC15%E7%AB%A0-%E6%9F%A5%E4%B8%80%E4%B8%AA%E5%80%BC%EF%BC%9AExecuteScalar.md)**：统计发票张数、合计金额，返回值的类型
16. **[逐行读数据：ExecuteReader](docs/%E7%AC%AC16%E7%AB%A0-%E9%80%90%E8%A1%8C%E8%AF%BB%E6%95%B0%E6%8D%AE%EF%BC%9AExecuteReader.md)**：按列名取值，判断 `DBNull`
17. **[整表读出来：MySqlDataAdapter 和 DataTable](docs/%E7%AC%AC17%E7%AB%A0-%E6%95%B4%E8%A1%A8%E8%AF%BB%E5%87%BA%E6%9D%A5%EF%BC%9AMySqlDataAdapter%E5%92%8CDataTable.md)**：`Fill`，遍历 DataTable
18. **[参数化查询](docs/%E7%AC%AC18%E7%AB%A0-%E5%8F%82%E6%95%B0%E5%8C%96%E6%9F%A5%E8%AF%A2.md)**：`@参数` 的写法，`Parameters.Add` 和 `AddWithValue`，演示 SQL 注入
19. **[多条件查询](docs/%E7%AC%AC19%E7%AB%A0-%E5%A4%9A%E6%9D%A1%E4%BB%B6%E6%9F%A5%E8%AF%A2.md)**：条件有的填了、有的没填，怎样参数化地拼 WHERE；日期范围、模糊查询
20. **[分页查询](docs/%E7%AC%AC20%E7%AB%A0-%E5%88%86%E9%A1%B5%E6%9F%A5%E8%AF%A2.md)**：`LIMIT` / `OFFSET`，同时查总条数，和 SQL Server `OFFSET ... FETCH` 的对照
21. **[增删改：ExecuteNonQuery](docs/%E7%AC%AC21%E7%AB%A0-%E5%A2%9E%E5%88%A0%E6%94%B9%EF%BC%9AExecuteNonQuery.md)**：影响行数，`LastInsertedId` 取自增 ID，批量插入
22. **[事务](docs/%E7%AC%AC22%E7%AB%A0-%E4%BA%8B%E5%8A%A1.md)**：`MySqlTransaction`，出错回滚，哪些表引擎不支持事务
23. **[程序查不出数据怎么办：看实际执行的 SQL](docs/%E7%AC%AC23%E7%AB%A0-%E7%A8%8B%E5%BA%8F%E6%9F%A5%E4%B8%8D%E5%87%BA%E6%95%B0%E6%8D%AE%E6%80%8E%E4%B9%88%E5%8A%9E%EF%BC%9A%E7%9C%8B%E5%AE%9E%E9%99%85%E6%89%A7%E8%A1%8C%E7%9A%84SQL.md)**：断点看参数值，MySQL 的 general_log，慢查询日志，`EXPLAIN` 入门

### 第五部分 存储过程

24. **[在 MySQL 里写存储过程](docs/%E7%AC%AC24%E7%AB%A0-%E5%9C%A8MySQL%E9%87%8C%E5%86%99%E5%AD%98%E5%82%A8%E8%BF%87%E7%A8%8B.md)**：`DELIMITER`、IN 参数，和 SQL Server 存储过程的区别
25. **[C# 调用存储过程](docs/%E7%AC%AC25%E7%AB%A0-CSharp%E8%B0%83%E7%94%A8%E5%AD%98%E5%82%A8%E8%BF%87%E7%A8%8B.md)**：`CommandType.StoredProcedure`，参数名，传 `DBNull.Value` 查「全部」
26. **[OUT 参数和多个结果集](docs/%E7%AC%AC26%E7%AB%A0-OUT%E5%8F%82%E6%95%B0%E5%92%8C%E5%A4%9A%E4%B8%AA%E7%BB%93%E6%9E%9C%E9%9B%86.md)**：取 OUT 参数，`NextResult` 读第二个结果集

### 第六部分 数据类型、中文和日期

27. **[MySQL 类型和 C# 类型对照](docs/%E7%AC%AC27%E7%AB%A0-MySQL%E7%B1%BB%E5%9E%8B%E5%92%8CCSharp%E7%B1%BB%E5%9E%8B%E5%AF%B9%E7%85%A7.md)**：signed / unsigned 整数、decimal / double、tinyint(1) 和 bool、文本、二进制
28. **[中文和 utf8mb4](docs/%E7%AC%AC28%E7%AB%A0-%E4%B8%AD%E6%96%87%E5%92%8Cutf8mb4.md)**：utf8mb3 与 utf8mb4，表/连接/WebForm 三处编码，错误 1366 和已经损坏的 `???`
29. **[日期时间](docs/%E7%AC%AC29%E7%AB%A0-%E6%97%A5%E6%9C%9F%E6%97%B6%E9%97%B4.md)**：DATE / DATETIME / TIMESTAMP、DateTime 参数和半开区间、零日期兼容、会话时区

### 第七部分 WebForm 实战和发布

30. **[建 WebForm 网站并装驱动](docs/%E7%AC%AC30%E7%AB%A0-%E5%BB%BAWebForm%E7%BD%91%E7%AB%99%E5%B9%B6%E8%A3%85%E9%A9%B1%E5%8A%A8.md)**：从控制台程序搬到网站要改什么，`web.config` 里的变化
31. **[在已有的 WebForm 网站里加 MySQL](docs/%E7%AC%AC31%E7%AB%A0-%E5%9C%A8%E5%B7%B2%E6%9C%89%E7%9A%84WebForm%E7%BD%91%E7%AB%99%E9%87%8C%E5%8A%A0MySQL.md)**：先检查网站里有没有旧版 MySql.Data，和 SqlClient 共存，两种连接字符串放在一起
32. **[做一个「未使用发票」查询页](docs/%E7%AC%AC32%E7%AB%A0-%E5%81%9A%E4%B8%80%E4%B8%AA%E6%9C%AA%E4%BD%BF%E7%94%A8%E5%8F%91%E7%A5%A8%E6%9F%A5%E8%AF%A2%E9%A1%B5.md)**：票夹下拉框 + 多条件 + 分页的 GridView
33. **[做录入和标记已使用的页面](docs/%E7%AC%AC33%E7%AB%A0-%E5%81%9A%E5%BD%95%E5%85%A5%E5%92%8C%E6%A0%87%E8%AE%B0%E5%B7%B2%E4%BD%BF%E7%94%A8%E7%9A%84%E9%A1%B5%E9%9D%A2.md)**：表单录入新发票，勾选发票标记为已使用并写使用记录（事务）
34. **[异常处理和错误日志](docs/%E7%AC%AC34%E7%AB%A0-%E5%BC%82%E5%B8%B8%E5%A4%84%E7%90%86%E5%92%8C%E9%94%99%E8%AF%AF%E6%97%A5%E5%BF%97.md)**：try/catch，给用户友好提示，日志里不能出现密码
35. **[发布到 IIS](docs/%E7%AC%AC35%E7%AB%A0-%E5%8F%91%E5%B8%83%E5%88%B0IIS.md)**：要带上哪些 dll，应用程序池，服务器上连不上 MySQL 怎么查

### 第八部分 对照和进阶

36. **[链接服务器和 C# 直连怎么选](docs/%E7%AC%AC36%E7%AB%A0-%E9%93%BE%E6%8E%A5%E6%9C%8D%E5%8A%A1%E5%99%A8%E5%92%8CCSharp%E7%9B%B4%E8%BF%9E%E6%80%8E%E4%B9%88%E9%80%89.md)**：`EXECUTE (...) AT 链接服务器` 和 `MySqlConnection` 各适合什么场景，一个页面同时用 SQL Server 和 MySQL 的数据
37. **[连接数问题](docs/%E7%AC%AC37%E7%AB%A0-%E8%BF%9E%E6%8E%A5%E6%95%B0%E9%97%AE%E9%A2%98.md)**：`Too many connections`、连接泄漏的原因和查法

### 附录

- A. [连接字符串参数速查](docs/%E9%99%84%E5%BD%95A-%E8%BF%9E%E6%8E%A5%E5%AD%97%E7%AC%A6%E4%B8%B2%E5%8F%82%E6%95%B0%E9%80%9F%E6%9F%A5.md)（两个驱动分别列出）
- B. [常见错误信息速查](docs/%E9%99%84%E5%BD%95B-%E5%B8%B8%E8%A7%81%E9%94%99%E8%AF%AF%E4%BF%A1%E6%81%AF%E9%80%9F%E6%9F%A5.md)（原文 → 原因 → 处理 → 对应章节）
- C. [MySQL 与 C# 类型对照表](docs/%E9%99%84%E5%BD%95C-MySQL%E4%B8%8ECSharp%E7%B1%BB%E5%9E%8B%E5%AF%B9%E7%85%A7%E8%A1%A8.md)
- D. [SqlClient、MySql.Data、MySqlConnector 写法对照](docs/%E9%99%84%E5%BD%95D-SqlClient%E4%B8%8E%E4%B8%A4%E4%B8%AAMySQL%E9%A9%B1%E5%8A%A8%E5%86%99%E6%B3%95%E5%AF%B9%E7%85%A7.md)
- E. [常用代码模板：查列表、查单值、分页、新增取 ID、事务、调存储过程，每段都能直接复制修改](docs/%E9%99%84%E5%BD%95E-%E5%B8%B8%E7%94%A8%E4%BB%A3%E7%A0%81%E6%A8%A1%E6%9D%BF.md)
