# 附录 B 常见错误信息速查

> 适用范围：本书 MySQL 8.4.13、MySql.Data 26.10.0、MySqlConnector 3.1.1、.NET Framework 4.8 示例。表中的英文原文来自正文实测或明确标注的 IIS/Visual Studio 情形。

## 怎么查

1. 先记录完整异常类型、`MySqlException.Number`、Message、内部异常、发生页面、时间和关联编号。
2. 不记录密码、完整连接字符串、Token 或未经分类的业务参数。
3. 按“网络 → 账号 → 数据库 → SQL/参数 → 数据 → 资源 → IIS”分层，不从表中随便挑一个修复。
4. 同一问题的外层 Message 可能相同。例如 1042 外层都是 Unable to connect，内部异常才区分拒绝与超时。
5. MySQL 错误号通常比本地化 Message 稳定；.NET、驱动和操作系统版本仍可能改变外层文字。

## B.1 网络、认证和数据库

| 错误原文或关键文字 | 错误号 | 常见原因 | 处理步骤 | 详见 |
|---|---:|---|---|---|
| `ERROR 2003 (HY000): Can't connect to MySQL server...` | mysql 客户端 2003 | 主机/端口错、服务未启动、防火墙或 bind_address | 在应用所在机器执行 Test-NetConnection；核对服务、端口和监听地址 | 第 3 章 |
| `Unable to connect to any of the specified MySQL hosts` | MySqlException 1042 | TCP 被拒绝、路由超时、DNS 或端口错 | 展开内部异常；从应用服务器测 3306；不要先增大超时 | 第 5、14 章 |
| `Connection refused` | 1042 的内部异常 | 目标主机可达，但目标端口没有监听或主动拒绝 | 核对 MySQL 服务和 Port；检查地址是否误写为本机 | 第 14 章 |
| `Connection timed out` / 约 Connection Timeout 后失败 | 1042 的内部异常 | 数据包被丢弃、路由或防火墙超时 | Test-NetConnection；查网络 ACL；记录实际耗时 | 第 14 章 |
| `Access denied for user 'app_invoice'@'192.168.1.23' (using password: YES)` | 1045 | 密码错、账号不存在、Host 不匹配或认证配置不兼容 | 用同主机 mysql 客户端登录；核对 `USER()`、`CURRENT_USER()` 和账号 Host | 第 2、3、14 章 |
| `Access denied for user ... to database 'invoice_demo'` | 1044 | 账号存在但没有库权限；受限账号也可能用此错误隐藏库存在性 | `SHOW GRANTS`；核对 Database；由 DBA 授最小权限 | 第 5、14 章 |
| `Unknown database 'invoice_dem'` | 1049 | 库名拼错或库未创建；高权限账号通常能明确看到 | 核对连接字符串和 `SHOW DATABASES`；运行建库脚本 | 第 14 章 |
| `Retrieval of the RSA public key is not enabled for insecure connections` | 驱动认证错误 | 非 TLS 连接使用 caching_sha2_password，驱动不允许取公钥 | 优先配置 TLS；测试环境确认风险后再评估 AllowPublicKeyRetrieval | 第 14 章 |
| `Authentication method 'caching_sha2_password' not supported...` | 老驱动行为 | Connector/NET 太旧，不支持 MySQL 8 默认认证 | 升级受支持驱动并做回归，不把账号降级当长期方案 | 第 8、14 章 |
| `Plugin 'mysql_native_password' is not loaded` | 1524 | MySQL 8.4 默认关闭旧认证插件，旧账号或脚本仍要求它 | 迁移账号认证与驱动；不要为单个旧程序永久打开弱旧插件 | 第 8 章 |
| TLS/SSL certificate validation 相关错误 | 证书链相关 | CA 缺失、主机名不匹配、证书过期或 SslMode 不合适 | 核对证书链、DNS 名和系统时间；按组织 CA 策略配置 Verify 模式 | 第 14、35 章 |
| `Too many connections` | 1040 | MySQL 当前总连接达到 `max_connections` | 查 Threads_connected、Max_used_connections、Processlist 和来源；修泄漏或重新做容量 | 第 37 章 |

## B.2 驱动、程序集和连接字符串

| 错误原文或关键文字 | 错误号 | 常见原因 | 处理步骤 | 详见 |
|---|---:|---|---|---|
| `Could not load file or assembly 'MySql.Data...'` | .NET 加载异常 | bin 缺 dll、版本冲突、绑定重定向错或依赖缺失 | 记录完整程序集身份和内部异常；从同次 Release 包恢复全部依赖 | 第 7、8、30、35 章 |
| `Character set 'utf8mb3' is not supported` | 老 MySql.Data 实测 | 旧驱动读取 MySQL 8.4 字符集信息失败 | 升级驱动；统一版本；回归旧连接参数 | 第 8 章 |
| `Requested value 'None' was not found` | ArgumentException | 新 MySql.Data 不接受旧 `SslMode=None` 字符串 | 按当前枚举改为 Disabled 或生产所需的 TLS 模式 | 第 8、10、附录 A |
| `Option 'xxx' not supported` | ArgumentException | 参数名拼错、把另一驱动专用参数照搬过来，或密码分号导致后半段被当键名 | 用 Builder；逐项核对附录 A；不要让驱动忽略未知项 | 第 9、11 章 |
| `Option 'logging' not supported` | ArgumentException | MySqlConnector 不支持 MySql.Data 的 `Logging=true` | 删除该项，使用 MySqlConnector 的日志集成方式 | 第 9、10 章 |
| `Object reference...` 发生在读取 ConnectionStrings 后 | NullReferenceException | 配置名称写错，索引返回 null 后直接取 ConnectionString | 先检查配置项是否为 null；核对 App.config/Web.config 和生成文件 | 第 12 章 |
| configSource 文件缺失或格式错误 | ConfigurationErrorsException | 私密文件没部署、路径错、又套了一层 `<configuration>` | 文件放主配置相对路径；外部文件只保留目标节；检查 ACL | 第 12、35 章 |
| `error connecting: Timeout expired... obtaining a connection from the pool...` | MySqlException 0（26.10.0 实测） | 当前进程的连接池全部被借出 | 审计 Connection/Reader/Transaction 的 Dispose；查慢 SQL；用小池复现 | 第 13、37 章 |

## B.3 SQL、参数和权限

| 错误原文或关键文字 | 错误号 | 常见原因 | 处理步骤 | 详见 |
|---|---:|---|---|---|
| `You have an error in your SQL syntax...` / `ERROR 1064` | 1064 | MySQL 语法错误、照搬 SQL Server 语法、DELIMITER 用错或批处理被禁用 | 在相同账号与库中运行最小 SQL；看错误附近位置；核对方言 | 第 20、24 章 |
| `Parameter '@missing' must be defined`（常在外层 Fatal error 内） | 参数异常 | SQL 引用了未加入集合的参数，或名称拼错 | 对照 CommandText 与 Parameters；每个占位符只绑定明确参数 | 第 18 章 |
| 存储过程参数“不在集合中” | ArgumentException | 参数名错、缺参数，或 CheckParameters 行为变化 | 明确参数名、类型、方向；核对过程定义；不要依赖错误顺序绑定 | 第 25 章 |
| `There is already an open DataReader associated with this Connection...` | InvalidOperationException | 同一连接的 Reader 未关闭，又执行另一命令 | Reader 放 using；读完再执行；不要用静态共享连接 | 第 16 章 |
| `SELECT command denied...` / `command denied to user` | 1142 | 缺少表级 SELECT/INSERT/UPDATE/DELETE 权限 | `SHOW GRANTS`；由 DBA 只补需要的对象与动作 | 第 2、24 章 |
| `Table 'invoice_demo.xxx' doesn't exist` | 1146 | 表名/库名错、脚本未执行；Linux 表名大小写可能不同 | `SELECT DATABASE()`；`SHOW TABLES`；核对部署脚本和大小写 | 第 23、34 章 |
| `PROCEDURE ... does not exist` | 1305（常见） | 过程未创建、默认库错或名称错 | `SHOW PROCEDURE STATUS`；执行脚本；命令文本只写正确过程名 | 第 25 章 |
| `PROCEDURE ... already exists` / `ERROR 1304` | 1304 | 重复 CREATE，MySQL 不支持本章写法的 CREATE OR REPLACE | 用 `DROP PROCEDURE IF EXISTS` 后 CREATE 的可重复脚本 | 第 24 章 |
| `execute command denied to user... for routine...` | 1370 | 程序账号没有 EXECUTE | 由 DBA 对指定过程或库授最小 EXECUTE，并复测程序账号 | 第 24、25 章 |
| `Operation CREATE USER failed...` / `ERROR 1396` | 1396 | 同名 user@host 已存在或账号状态与脚本预期不同 | 先查 `mysql.user`/账号清单；明确 ALTER、DROP 或保留，不盲目重建 | 第 2 章 |
| `not the connection's active transaction` | InvalidOperationException（MySqlConnector） | 活动事务中 Command 没关联该事务或关联错连接 | 每个事务内 Command 显式设置 Connection 与 Transaction | 第 10、22 章 |
| `Lock wait timeout exceeded; try restarting transaction` | 1205 | 行锁被其他事务长时间持有 | 查阻塞会话；缩短事务；回滚当前事务；只在幂等设计后重试 | 第 22 章 |

## B.4 数据、类型和约束

| 错误原文或关键文字 | 错误号 | 常见原因 | 处理步骤 | 详见 |
|---|---:|---|---|---|
| `Duplicate entry '...' for key 'uk_invoice_no'` | 1062 | 唯一键重复，常见于重复提交或并发双击 | 捕获 1062 给友好提示；保留唯一约束；使用 PRG 减少重复提交 | 第 21、33 章 |
| `Data too long for column 'purpose'...` | 1406 | 字符串超过 VARCHAR 长度；严格模式拒绝截断 | 服务端按同一长度验证；核对字符数与列定义；不要静默截断 | 第 21、22、33 章 |
| `Incorrect string value: ... for column...` | 1366 | 列/连接字符集不能表示字符，例如 utf8mb3 写 emoji 或 latin1 写中文 | 查 SHOW CREATE TABLE 和会话字符集；迁移到 utf8mb4；已变 `???` 需从源恢复 | 第 28 章 |
| `Incorrect date value: '0000-00-00'...` | 1292 | 严格模式拒绝零日期或日期文本非法 | 传 `DateTime` 参数；修数据来源；历史零日期按第 29 章处理 | 第 29 章 |
| 读取零日期时报 `MySqlConversionException` | 驱动转换异常 | 历史列含零日期，默认不转换为 DateTime | 先清理数据；必要时临时评估 Convert/Allow Zero Datetime | 第 10、29 章 |
| `Data is Null. This method or property cannot be called on Null values.` | InvalidOperationException | 对 SQL NULL 直接调用 GetString/GetDateTime 等类型方法 | 先 `IsDBNull`；在模型中定义 null 的业务语义 | 第 16 章 |
| `Specified cast is not valid` | InvalidCastException | 把 COUNT 的 Int64 强转 Int32、把无符号值强转有符号，或 GetString 读数字 | 看 `GetType()`；用正确 Reader 方法或受检查的 Convert | 第 10、15、27 章 |
| `Value was either too large or too small...` | OverflowException | Int64/UInt32 等缩小转换越界 | 保留足够宽的 CLR 类型；转换前检查范围 | 第 15、27 章 |
| UPDATE 同值返回 1，不是异常 | 无 | `UseAffectedRows=false` 返回匹配行数 | 按业务定义结果；需要实际改变行数时评估 true | 第 21 章 |
| `SUM(...)` 结果是 `DBNull.Value` | 无 | 有结果行但聚合输入为空 | `COALESCE` 或在 C# 判断 DBNull；不要只判断 null | 第 15、26 章 |

## B.5 编译错误

| 错误原文或关键文字 | 编译号 | 常见原因 | 处理步骤 | 详见 |
|---|---:|---|---|---|
| `The type or namespace name 'MySql' could not be found` | CS0246 / CS0234 | NuGet 包未安装、引用未还原或 using 属于另一驱动 | 检查 packages.config/引用/bin；还原正确包；核对命名空间 | 第 5、7、9 章 |
| `MySqlConnection is an ambiguous reference` | CS0104 | 同时 using 两个驱动的同名类型 | 二选一卸载，或迁移期用完整命名空间/类型别名 | 第 6、10 章 |
| `The name 'ConfigurationManager' does not exist...` | CS0103 | .NET Framework 项目没引用 System.Configuration 或漏 using | 添加框架引用和 `using System.Configuration;` | 第 12 章 |
| `using declarations` / 功能在 C# 7.3 不可用 | CS8370 | 把 `using var` 等新语法复制到默认 C# 7.3 项目 | 改用 `using (...) {}`，或经团队评估升级语言版本 | 第 4 章 |
| `The 'await' operator can only be used within an async method` | CS4033 | 在普通方法中使用 await | 把调用链正确改为 async；WebForm 异步还需页面配置，勿只改一个方法 | 第 9 章 |
| 类型不包含指定成员 | CS0117 | 驱动版本或命名空间与示例不一致 | 查看实际引用程序集版本；按当前 API 修改，不混用两驱动文档 | 第 8–10 章 |

## B.6 IIS 和发布

| 错误原文或关键文字 | HTTP / 错误码 | 常见原因 | 处理步骤 | 详见 |
|---|---:|---|---|---|
| `HTTP Error 500.19 - Internal Server Error` | 500.19 | Web.config 无效、配置节锁定、模块缺失、重复配置或 ACL 不足 | 记录 Error Code 和 Config Source；按 0x 子码处理；查事件日志 | 第 35 章 |
| 500.19 `0x8007000d` | 0x8007000d | XML/配置数据无效或 IIS 不认识模块配置 | 验证 XML；安装所需 ASP.NET 4.x/模块；不盲删配置 | 第 35 章 |
| 500.19 `0x80070005` | 0x80070005 | IIS 或应用池身份无权读取目录/配置 | 给站点读取权限；日志目录单独给修改，不扩大到全站 | 第 35 章 |
| 500.19 `0x800700b7` | 0x800700b7 | 上层与本站重复 add/handler/module | 查看 Config Source 和继承；移除准确重复项 | 第 35 章 |
| 浏览器显示普通 500 | HTTP 500 | ASP.NET 未处理异常、启动或页面错误 | 用关联编号查服务端日志和事件；不向用户显示堆栈 | 第 34、35 章 |
| 502 | HTTP 502 | 前置代理/ARR/负载均衡无法从上游得到有效响应 | 记录子状态；查代理日志；绕过代理直测后端 | 第 35 章 |
| 503 Service Unavailable | HTTP 503 | 应用池停止、快速失败或站点不可用 | 查应用池状态和 Windows 事件；修启动失败原因 | 第 35 章 |
| 开发机正常，IIS 为 1042/1045 | MySQL 1042/1045 | IIS 到 3306 不通，或账号 Host 只允许开发机 | 在 IIS 服务器测网络；为 IIS IP 建最小权限账号 | 第 35 章 |
| 日志目录 Access denied | UnauthorizedAccessException | 应用池身份无修改权限 | 只给 `App_Data/Logs` 修改权限；验证日志 URL 不可下载 | 第 34、35 章 |

## B.7 先看哪一章

| 问题类型 | 首选章节 | 辅助章节 |
|---|---|---|
| 连不上、账号、TLS | 第 14 章 | 第 2、3、11 章 |
| 驱动安装和版本冲突 | 第 7、8 章 | 第 6、10 章 |
| SQL、参数、查不出数据 | 第 18、23 章 | 第 15–20 章 |
| 写入、事务、锁 | 第 21、22 章 | 第 33 章 |
| 存储过程 | 第 24–26 章 | 附录 D、E |
| 类型、中文、日期 | 第 27–29 章 | 附录 C |
| WebForm 与 IIS | 第 30–35 章 | 第 12、14 章 |
| 连接池和 1040 | 第 37 章 | 第 13 章、附录 A |

## B.8 日志记录最小模板

捕获数据库异常时至少保留：

```text
Time=2026-12-20T10:15:30.123+08:00
Page=/Invoices/UnusedInvoices.aspx
CorrelationId=9f6c...
ExceptionType=MySql.Data.MySqlClient.MySqlException
Number=1042
Message=Unable to connect to any of the specified MySQL hosts.
InnerType=System.Net.Sockets.SocketException
InnerMessage=...
```

Message 仍可能包含账号、主机、表名和输入片段，日志文件必须按敏感数据保护。浏览器只显示固定说明和 CorrelationId。完整规则见第 34 章。
