# 附录 A 连接字符串参数速查

> 适用版本：MySql.Data 26.10.0、MySqlConnector 3.1.1。默认值与是否接受参数名使用两个版本的 `MySqlConnectionStringBuilder` 实测；行为说明再与两个项目的官方资料核对。

## 怎么使用这份表

- 参数名不区分大小写，但一个项目应统一写法。
- “接受”只表示 Builder 能解析，不表示两个驱动行为相同。例如 MySqlConnector 接受 `Character Set`，但官方迁移说明指出它固定使用 utf8mb4，该选项不改变连接字符集。
- 默认值指没有写该参数时 Builder 的值。服务器配置、账号认证和 TLS 能力仍会影响最终连接。
- 密码含分号或引号时，使用 `MySqlConnectionStringBuilder` 赋值，不手工转义。
- 不要把完整连接字符串写入日志。`Password`、证书密码和 Token 都按秘密处理。

## A.1 地址、数据库和账号

| 推荐参数 | 常用别名 | MySql.Data 默认 / 支持 | MySqlConnector 默认 / 支持 | 作用和注意事项 |
|---|---|---|---|---|
| `Server` | `Host`、`Data Source` | 空 / 是 | 空 / 是 | MySQL 主机名或 IP；不要带 `http://` |
| `Port` | 无常用别名 | 3306 / 是 | 3306 / 是 | MySQL Classic Protocol 端口，不是 X Protocol 33060 |
| `Database` | `Initial Catalog` | 空 / 是 | 空 / 是 | 登录后的默认库；省略时 SQL 要写完整库名，权限仍由账号决定 |
| `User ID` | `Uid`、`Username` | 空 / 是 | 空 / 是 | MySQL 用户名；账号实际还包含服务器匹配的 Host |
| `Password` | `Pwd` | 空 / 是 | 空 / 是 | 密码；用 Builder 处理特殊字符，真实值不进代码库 |
| `Persist Security Info` | `PersistSecurityInfo` | false / 是 | false / 是 | false 时连接打开后不再从 ConnectionString 暴露密码；不要因此打印字符串 |

推荐的最小形态：

```csharp
MySqlConnectionStringBuilder builder = new MySqlConnectionStringBuilder();
builder.Server = "192.168.1.60";
builder.Port = 3306;
builder.Database = "invoice_demo";
builder.UserID = "app_invoice";
builder.Password = passwordFromSecretStore;
builder.SslMode = MySqlSslMode.Required;
string connectionString = builder.ConnectionString;
```

两个包都有同名 Builder，但命名空间不同：MySql.Data 使用 `MySql.Data.MySqlClient`，MySqlConnector 使用 `MySqlConnector`。不要在同一文件无别名地同时引入两者。

## A.2 超时与连接池

| 推荐参数 | 常用别名 | MySql.Data 默认 / 支持 | MySqlConnector 默认 / 支持 | 作用和注意事项 |
|---|---|---|---|---|
| `Connection Timeout` | `Connect Timeout` | 15 秒 / 是 | 15 秒 / 是 | `Open()` 建连或等待池连接的时限；不是 SQL 执行时限 |
| `Default Command Timeout` | 无 | 30 秒 / 是 | 30 秒 / 是 | 新 Command 默认执行时限；可被 `CommandTimeout` 覆盖 |
| `Pooling` | 无 | true / 是 | true / 是 | 启用连接池；正常网站通常保持 true |
| `Minimum Pool Size` | `Min Pool Size` | 0 / 是 | 0 / 是 | 池维持的最小连接数；不要无容量预算地增大 |
| `Maximum Pool Size` | `Max Pool Size` | 100 / 是 | 100 / 是 | 每进程、每有效连接池的最大连接数；不是服务器 `max_connections` |
| `Connection Lifetime` | `ConnectionLifeTime` | 0 秒 / 是 | 0 秒 / 是 | 连接归还时超过寿命可被销毁；0 表示不按寿命淘汰 |
| `Connection Reset` | `ConnectionReset` | false / 是 | true / 是 | 从池再次使用时是否重置会话；两个驱动默认不同 |
| `Keepalive` | `Keep Alive` | 0 秒 / 是 | 0 秒 / 是 | TCP keepalive 间隔；0 表示不由此选项启用 |

三个时间不要混淆：

| 现象 | 首先检查 | 不应先改什么 |
|---|---|---|
| 主机不可达，Open 超时 | `Connection Timeout`、网络、防火墙 | `Default Command Timeout` |
| SQL 已开始但执行超时 | SQL、锁、索引、`CommandTimeout` | `Connection Timeout` |
| 提示从 pool 获取连接超时 | Dispose、慢 SQL、池上限 | MySQL `wait_timeout` |

`Connection Reset` 的默认差异会影响会话变量、临时表等状态是否可能跨逻辑借用保留。无论驱动如何重置，业务代码都不应依赖上一个请求留下的会话状态。

## A.3 TLS 与认证

| 推荐参数 | 常用别名 | MySql.Data 默认 / 支持 | MySqlConnector 默认 / 支持 | 作用和注意事项 |
|---|---|---|---|---|
| `SslMode` | `Ssl Mode` | Preferred / 是 | Preferred / 是 | 控制是否加密及是否校验证书；生产按组织 CA 策略选择 |
| `AllowPublicKeyRetrieval` | `Allow Public Key Retrieval` | false / 是 | false / 是 | 非 TLS 下是否允许取 RSA 公钥完成密码认证；开启前理解中间人风险 |
| `Certificate File` | `CertificateFile` | 空 / 是 | 空 / 是 | 客户端证书文件路径；格式和配套密码按驱动文档配置 |
| `Certificate Password` | `CertificatePassword` | 空 / 是 | 空 / 是 | 客户端证书密码；属于秘密 |
| `CA Certificate File` | 驱动写法有差异 | 查目标版本文档 | 是，默认空 | 用于校验服务端证书的 CA 文件；不要照搬另一驱动参数名 |
| `TLS Version` | `TlsVersion` | 空 / 是 | 空 / 是 | 限制 TLS 版本；值格式规范化不同，先在目标环境测试 |

两个驱动当前 Builder 的 `SslMode` 默认都显示 Preferred。默认不等于生产安全策略。Preferred 在服务器不提供 TLS 时可能回落，生产若要求加密至少使用 Required；若要求验证 CA 或主机名，应使用相应验证模式并部署可信证书。

MySql.Data 26.10.0 的枚举不再接受旧字符串 `None`，本书实测会报：

```text
Requested value 'None' was not found.
```

迁移旧配置时使用当前版本支持的 `Disabled` 等枚举值，不按旧博客照抄。MySqlConnector 3.1.1 接受 `SslMode=None` 并把它视作 Disabled，但跨驱动配置应统一改成含义明确的当前值。

## A.4 数据类型和兼容行为

| 推荐参数 | 常用别名 | MySql.Data 默认 / 支持 | MySqlConnector 默认 / 支持 | 作用和注意事项 |
|---|---|---|---|---|
| `Character Set` | `CharSet` | 空 / 是 | 空 / 接受但忽略 | MySql.Data 可指定连接字符集；MySqlConnector 固定使用 utf8mb4 |
| `Treat Tiny As Boolean` | `TreatTinyAsBoolean` | true / 是 | true / 是 | `TINYINT(1)` 映射为 Boolean；状态列可能需要 false |
| `Allow Zero Datetime` | `AllowZeroDateTime` | false / 是 | false / 是 | true 时零日期可返回驱动专用 MySqlDateTime |
| `Convert Zero Datetime` | `ConvertZeroDateTime` | false / 是 | false / 是 | true 时零日期转换为 `DateTime.MinValue`；先清理历史数据 |
| `Use Affected Rows` | `UseAffectedRows` | false / 是 | false / 是 | false 通常返回匹配行数，true 返回实际改变行数 |
| `Allow User Variables` | `AllowUserVariables` | false / 是 | false / 是 | 允许 SQL 中未作为参数提供的 `@变量` 交给服务器解释 |
| `Old Guids` | `OldGuids` | false / 是 | false / 是 | 旧 GUID 二进制布局兼容；新项目不应随意开启 |
| `Guid Format` | `GuidFormat` | 不支持 | Default / 是 | MySqlConnector 精细控制 GUID 存储格式；迁移前核对实际列 |

零日期两个选项不是修复数据库的手段。MySQL 8.4 严格模式通常拒绝新零日期；对历史数据应先盘点，再决定临时读取兼容和清理方案。

金额列不依赖连接参数改变类型：`DECIMAL` 应用 `decimal`，不要改成 `double`。无符号整数、BLOB 和日期映射见附录 C。

## A.5 驱动专用参数

| 参数 | MySql.Data 默认 / 支持 | MySqlConnector 默认 / 支持 | 说明 |
|---|---|---|---|
| `AllowBatch` | true / 是 | 不支持 | MySql.Data 是否允许一条命令包含多条语句；禁用后第 20 章批处理会失败 |
| `Logging` | false / 是 | 不支持 | MySql.Data 旧式跟踪开关；日志可能含敏感值，生产慎用 |
| `Check Parameters` | true / 是 | 不支持 | MySql.Data 存储过程参数检查；关闭后可能按位置产生意外绑定 |
| `Guid Format` | 不支持 | Default / 是 | MySqlConnector 的 GUID 格式选择 |
| `Ignore Command Transaction` | 不支持 | false / 是 | MySqlConnector 是否允许命令忽略活动事务；保持 false 更容易发现漏绑事务 |
| `No Backslash Escapes` | 查目标版本文档 | false / 是 | MySqlConnector 生成命令文本时配合服务器 SQL mode；不要与服务器设置不一致 |
| `Force Synchronous` | 不支持 | false / 是 | MySqlConnector 兼容特定同步调用场景；一般不设置 |

不认识的参数不会被悄悄忽略。两个 Builder 实测均会在拼错关键字时抛 `ArgumentException`。因此换驱动时要逐项迁移，不能原样复制整条连接字符串。

## A.6 常用模板

### 开发测试，服务器可提供 TLS

```text
Server=192.168.1.60;Port=3306;Database=invoice_demo;Uid=app_invoice;Pwd=从私密配置读取;CharSet=utf8mb4;SslMode=Required;
```

MySqlConnector 会接受 `CharSet` 但忽略；保留它没有改变字符集的作用。若希望两个驱动配置完全准确，可在 MySqlConnector 配置中删掉该项。

### 控制连接池容量

```text
Pooling=true;Minimum Pool Size=0;Maximum Pool Size=50;Connection Timeout=15;
```

50 只是写法示例，不是推荐生产值。按 IIS 实例数、工作进程数、不同连接池数和 MySQL 容量计算，参见第 37 章。

### 读取历史零日期的临时兼容

```text
Allow Zero Datetime=true;
```

或：

```text
Convert Zero Datetime=true;
```

二者返回类型和语义不同，不要同时随意开启。先用第 29 章探针确认实际数据和调用代码。

## A.7 快速排错

| 报错或现象 | 优先核对参数 | 详见 |
|---|---|---|
| `Option '...' not supported` | 参数拼写、当前驱动是否支持 | 第 10、11 章 |
| Open 约 15 秒后超时 | `Connection Timeout`，再查网络 | 第 14 章 |
| SQL 执行 30 秒超时 | `Default Command Timeout` / CommandTimeout，先查 SQL | 第 14、23 章 |
| `Retrieval of the RSA public key...` | TLS、认证方式、`AllowPublicKeyRetrieval` | 第 14 章 |
| 零日期转换失败 | `Allow Zero Datetime` / `Convert Zero Datetime` | 第 29 章 |
| UPDATE 同值返回 1 | `Use Affected Rows=false` | 第 21 章 |
| 池等待超时 | `Maximum Pool Size`、Dispose、慢 SQL | 第 37 章 |
| 换 MySqlConnector 后参数不认识 | 删除 MySql.Data 专用参数 | 第 10 章 |

## A.8 资料来源与核实范围

- Oracle [Connector/NET Connection Options Reference](https://dev.mysql.com/doc/connector-net/en/connector-net-8-0-connection-options.html)：MySql.Data 参数、别名和行为。
- Oracle [Managing a Connection Pool](https://dev.mysql.com/doc/connector-net/en/connector-net-connections-pooling.html)：Connector/NET 池默认启用及相关参数。
- MySqlConnector [Connection Options](https://mysqlconnector.net/connection-options/)：MySqlConnector 参数、默认值与 TLS、池化说明。
- MySqlConnector [Migrating from Connector/NET](https://mysqlconnector.net/tutorials/migrating-from-connector-net/)：两个驱动的行为差异。

官方资料内容均已转述；默认值、别名接受情况和驱动专用参数又用本书锁定版本的 Builder 实测。升级驱动后应重新运行同类探针，因为默认值和可用枚举可能变化。
