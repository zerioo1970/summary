# 附录 B　常见错误码速查

> 版本基线：MySQL 8.4 LTS。错误消息中的表名、列名和主机是定位证据；处理日志时要遮盖密码、连接字符串和个人数据。

## B.1 先判断错误来自哪一层

| 层 | 常见表现 | 先检查 |
|---|---|---|
| 客户端/网络 | 2002、2003、2013 | 服务进程、地址、端口、socket、防火墙、TLS、网络路径 |
| 认证与授权 | 1045、1130、1142、1227 | `CURRENT_USER()`、来源主机、密码、`SHOW GRANTS` |
| SQL 与对象 | 1054、1064、1146 | SQL 原文、当前数据库、对象名、版本语法 |
| 数据与约束 | 1048、1062、1292、1364、1366、1406、1451、1452 | 输入值、列类型、约束、字符集、父子记录 |
| 并发与事务 | 1205、1213 | 事务长度、锁顺序、索引、重试与幂等 |
| 服务器容量 | 1040、1114 | 连接池总量、内存、磁盘、临时空间 |

错误号用于程序分类，SQLSTATE 用于标准化类别，完整消息用于现场定位。不要只保留“数据库失败”。

## B.2 连接、认证与权限

| 错误 | 含义 | 常见原因 | 处理与验收 |
|---|---|---|---|
| 1040 `Too many connections` | 当前连接数达到限制 | 连接泄漏、池总上限过大、流量突增 | 按 USER/HOST 找来源；修复归还；核对 `Threads_connected`、`Max_used_connections`；保留管理救援余量 |
| 1045 `Access denied` | 用户认证失败或没有登录权限 | 密码错；`用户@来源` 不匹配；认证插件/传输条件不满足 | 用与应用相同地址测试；查 `CURRENT_USER()` 与账号定义；轮换凭据；成功后不要放宽成 root 或 `%` |
| 1130 `Host ... is not allowed` | 服务器没有允许该来源的匹配账号 | 只建了 `user@localhost`，远程来自另一 IP | 建立精确来源账号并最小授权；重新连接后核对 `CURRENT_USER()` |
| 1142 `command denied` | 已登录，但对象操作无权限 | 缺 SELECT/INSERT/UPDATE/DELETE 等对象权限 | `SHOW GRANTS`；只补目标库、表或列的权限；重新连接并做正反向测试 |
| 1227 `Access denied; you need ... privilege` | 管理操作缺少动态或管理权限 | 普通账号执行 KILL、SET GLOBAL、复制或管理命令 | 由受控管理员执行，或只授予职责必需的动态权限；不要授予全局 ALL |
| 1370 `execute command denied` | 没有执行指定存储程序的权限 | 忘记授予 EXECUTE，或授权给了另一个来源账号 | `GRANT EXECUTE ON PROCEDURE db.p TO 'u'@'host';`；CALL 成功且其他过程仍不可执行 |
| 1396 `Operation ... failed for user` | CREATE/ALTER/DROP USER 操作与现有账号状态冲突 | 账号已存在、账号不存在、用户名/来源写错 | 查 `mysql.user` 的 user/host 或使用账号管理语句确认；按意图用 `IF EXISTS`/`IF NOT EXISTS`，不要盲目删除 |

### 1045 快速排查顺序

1. 记录程序实际的 Server、Port、User ID，但不要记录 Password。
2. 从同一台应用主机，用同一 TCP 地址连接。
3. 管理员检查账号是否精确匹配来源，认证插件与密码是否正确。
4. 登录成功后执行 `SELECT USER(),CURRENT_USER();`。
5. 再用 `SHOW GRANTS` 验证对象权限；1045 解决不代表 SQL 已获授权。

## B.3 SQL 语法、名称与分组

| 错误 | 含义 | 常见原因 | 处理与验收 |
|---|---|---|---|
| 1049 `Unknown database` | 默认数据库不存在 | 连接字符串 Database 拼错；目标环境尚未建库 | `SHOW DATABASES`；确认部署顺序和大小写；连接后 `SELECT DATABASE()` |
| 1054 `Unknown column` | 当前作用域找不到列 | 列名拼错、别名作用域错误、表结构未升级 | `DESC table`；检查表别名和 SELECT 执行顺序；迁移后复测 |
| 1055 `isn't in GROUP BY` | `ONLY_FULL_GROUP_BY` 拒绝不确定的非聚合列 | SELECT 了既未聚合也未由分组决定的列 | 把列加入合理分组、聚合它或重写查询；不要为绕过而关闭模式 |
| 1064 `SQL syntax` | 服务器无法按当前版本语法解析 | 漏逗号/引号/括号；关键字冲突；复制了其他数据库写法；DELIMITER 用错位置 | 从报错附近向前检查；缩成最小语句；对照 8.4 手册；修正后用边界输入复测 |
| 1093 `can't specify target table for update in FROM clause` | 更新目标同时被某些子查询直接读取 | UPDATE/DELETE 的子查询结构触发限制 | 改写 JOIN、CTE 或增加派生表层；先 SELECT 验证目标行，再执行写入 |
| 1146 `Table doesn't exist` | 当前数据库中找不到表/视图 | 未 USE 正确库；迁移漏执行；Linux 大小写不同 | `SELECT DATABASE()`、`SHOW TABLES`；使用正确限定名；统一小写命名 |
| 1305 `PROCEDURE ... does not exist` | 过程或函数不存在于解析到的库 | 库名错、对象未部署、把函数当过程调用 | `SHOW PROCEDURE STATUS` / `SHOW FUNCTION STATUS`；核对限定名和部署版本 |

### 1064 不要只盯报错词

解析器通常在“无法继续理解”的位置报错，真正遗漏可能在它前面。例如 `SELECT id name price FROM product` 可能在 `price` 附近报错，根因是列之间缺逗号。

## B.4 数据、类型和约束

| 错误 | 含义 | 常见原因 | 处理与验收 |
|---|---|---|---|
| 1048 `Column cannot be null` | 给 NOT NULL 列写入 NULL | 参数映射错误；业务必填值缺失 | 在应用边界校验；核对 `DBNull.Value` 映射；合法输入写入后列不为空 |
| 1062 `Duplicate entry` | 主键或唯一键重复 | 重复业务编码、重复请求、并发插入 | 找出约束名和重复值；按业务返回冲突、做幂等或使用受控 upsert；不要删除唯一约束掩盖问题 |
| 1292 `Incorrect ... value` | 日期、数字等值无法按目标类型转换 | 非法日期、空字符串当数字、严格模式转换失败 | 检查参数类型和原始值；使用类型化参数；合法值写入且非法值在边界被拒绝 |
| 1364 `Field doesn't have a default value` | INSERT 未给必填且无默认值的列 | 列清单漏项、迁移后代码未同步 | `DESC table`；补列值或有业务依据的 DEFAULT；INSERT 明确列名 |
| 1366 `Incorrect string value` | 字符不能按列/连接字符集编码 | 非 utf8mb4 列写 emoji/生僻字；连接字符集不一致 | 查列、表、库和连接字符集；迁移到 utf8mb4；用原输入复测，不要丢字符 |
| 1406 `Data too long` | 值超过列长度/容量 | VARCHAR 长度不足；单位误解；导入列错位 | 查 `CHAR_LENGTH`/`LENGTH` 和表定义；修正数据或经评审扩大列；不要关闭严格模式截断 |
| 1451 `Cannot delete/update parent row` | 父记录仍被外键引用 | 删除客户/产品时仍有订单明细 | 查约束与子记录；按业务阻止、先处理子记录或采用合适删除策略；不要临时关外键检查后遗留孤儿 |
| 1452 `Cannot add/update child row` | 子记录引用的父键不存在 | 顺序错误、参数 ID 错、父记录被并发删除 | 先验证父记录和事务顺序；修正 ID；成功后外键关系可 JOIN 到父行 |
| 3819 `Check constraint is violated` | 写入值不满足 CHECK | 数量、价格、状态超出定义范围 | 查看约束表达式；在应用与数据库两层校验；合法边界值成功、非法值稳定拒绝 |

### 1062 的处理取决于业务

| 场景 | 正确方向 |
|---|---|
| 用户名已经存在 | 返回明确冲突，不自动覆盖 |
| 同一请求重复提交 | 用唯一请求键实现幂等，返回已有结果 |
| 定期同步同一产品编码 | 经业务确认后使用 `ON DUPLICATE KEY UPDATE` |
| 主键生成器重复 | 停止写入并修复生成机制，不能改成忽略 |

## B.5 事务、锁与并发

| 错误 | 含义 | 常见原因 | 处理与验收 |
|---|---|---|---|
| 1205 `Lock wait timeout exceeded` | 等锁超过 `innodb_lock_wait_timeout` | 长事务、缺索引导致锁范围大、事务未提交 | 查阻塞链和长事务；优化索引与事务长度；当前语句/事务状态按上下文处理，不能假设全部已回滚 |
| 1213 `Deadlock found` | InnoDB 检测到循环等待并选择牺牲者 | 多事务以不同顺序锁行、范围锁交叉 | 查看 `SHOW ENGINE INNODB STATUS`；统一锁顺序、缩短事务；从事务开头有限重试并保证幂等 |
| 3572 `Statement aborted because lock(s) could not be acquired immediately` | `NOWAIT` 请求的锁当前不可立即获得 | 目标行正被其他事务持锁 | 向业务返回忙或稍后重试；不要把 NOWAIT 当普通等待；确认持锁事务及时结束 |

1205 与 1213 不同。1213 的受害事务会被回滚；1205 的回滚范围受语句和配置影响，应用应显式结束当前事务并从清晰边界重新开始。

## B.6 存储程序、函数与定义者

| 错误 | 含义 | 常见原因 | 处理与验收 |
|---|---|---|---|
| 1308 `LEAVE with no matching label` | LEAVE 找不到对应标签 | 标签拼错或作用域不包含当前语句 | 核对 `label: LOOP...LEAVE label`；覆盖退出分支 |
| 1329 `No data` | SELECT ... INTO 或 FETCH 没得到行 | 查询条件无结果、游标结束未设置处理器 | 明确“未找到”是否正常；过程内声明 NOT FOUND handler；对 0/1/多行分别测试 |
| 1336 `USE is not allowed in stored function or trigger` | 存储函数/触发器内不能切换默认库 | 在对象体中写 USE | 删除 USE，使用 `db.table` 限定名；重新创建对象 |
| 1418 `function ... and binary logging is enabled` | 函数特征声明/信任设置不满足 binlog 安全要求 | 未声明 DETERMINISTIC、NO SQL 或 READS SQL DATA，且账号权限不足 | 按函数真实行为声明特征；由管理员评审，不要为了创建而虚假声明 |
| 1449 `The user specified as a definer does not exist` | 视图/过程/触发器的 DEFINER 账号不存在 | 从其他环境迁移对象后 definer 未同步 | `SHOW CREATE` 查 DEFINER；改为受控存在账号或按部署规范重建；调用与备份恢复复测 |
| 1644 `Unhandled user-defined exception` | `SIGNAL` 主动抛出的业务错误 | 过程检测到库存不足、非法参数等 | 读取消息与 SQLSTATE；映射为业务结果；不要按网络故障重试 |

## B.7 客户端与网络

这些代码常由客户端库显示，不一定是服务器返回的 SQL 错误号。

| 错误 | 含义 | 常见原因 | 处理与验收 |
|---|---|---|---|
| 2002 `Can't connect ... socket` | 本地 Unix socket/命名端点连接失败 | 服务未启动、socket 路径不一致、权限问题 | 查服务和实际 socket；需要 TCP 时显式 `-h 127.0.0.1`；连接后查 `STATUS` |
| 2003 `Can't connect ... (10061/111)` | TCP 连接被拒绝或不可达 | 服务停止、地址/端口错、bind-address、防火墙 | 从客户端测试端口；查监听与防火墙；成功建立 TCP 后再排认证 |
| 2013 `Lost connection during query` | 查询期间连接断开 | 网络中断、服务器重启/崩溃、超时、大包或长查询 | 对齐应用和错误日志时间；查重启、网络、查询时长和包大小；写操作先确认结果是否已提交再决定重试 |
| 2026 `SSL connection error` | TLS 协商或证书验证失败 | CA 不信任、主机名不匹配、TLS 版本/模式不兼容 | 核对连接 TLS 模式、CA、证书有效期和主机名；不要用永久关闭验证代替修复 |

### 2003 排查顺序

1. MySQL 服务是否运行并出现 `ready for connections`。
2. 服务器是否在目标地址和端口监听。
3. 客户端到服务器的网络和防火墙是否放行。
4. 连接字符串是否使用了正确地址与端口。
5. TCP 建立后再排 1045/1130；不要在端口不通时反复改密码。

## B.8 容量与磁盘

| 错误 | 含义 | 常见原因 | 处理与验收 |
|---|---|---|---|
| 1114 `The table is full` | 表或临时空间无法继续写入 | 磁盘满、临时目录满、表空间/配额限制 | 立即保护现场和写入；查数据、日志、binlog、tmpdir 所在文件系统；安全扩容或按保留策略清理 |
| 1129 `Host is blocked` | 来源主机连续连接错误过多被阻止 | 网络抖动、错误握手、旧客户端反复失败 | 修复来源问题后由管理员执行受控解锁；监控连接错误，不能只反复 FLUSH HOSTS |
| 1153 `Got a packet bigger than max_allowed_packet` | 单个通信包超过双方限制 | 超大 BLOB、批量 INSERT、配置两端不一致 | 拆小批次/文件；核对客户端与服务器限制；用真实最大输入复测并评估内存 |

## B.9 程序中的处理原则

| 类别 | 是否通常重试 | 程序动作 |
|---|---|---|
| 1045、1049、1054、1064、1142 | 否 | 修复配置、部署、SQL 或权限；原样重试不会恢复 |
| 1062、1451、1452、1644 | 否，除非业务定义了新动作 | 转成明确业务冲突/校验结果 |
| 1205、1213 | 可有限重试整个事务 | 退避、幂等、记录尝试次数；不能从中间继续 |
| 2003 | 只对已知短暂故障有限重试 | 先区分拒绝、超时和配置错误，避免重试风暴 |
| 2013 | 谨慎 | 写操作结果可能不确定，先靠幂等键或查询确认 |

建议日志至少包含：时间、操作名、MySQL 错误号、SQLSTATE、服务器/数据库的非敏感标识、请求关联 ID。不要记录密码、完整连接字符串或未经处理的个人数据。
