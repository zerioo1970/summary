# 附录 D　升级到 MySQL 9.7 LTS 的注意事项

> 本附录是升级规划清单，不是要求你现在升级。生产变更当天必须重新阅读目标 9.7.x 的 Release Notes、平台升级说明和已知问题；不要只依赖本书写作时的结论。

## D.1 先确认升级路径

MySQL 的发布轨道分为 LTS 与 Innovation。8.4 和 9.7 都是 LTS 系列。官方升级路径表允许从一个 LTS/Bugfix 系列升级到下一个 LTS 系列，支持原地升级、逻辑导出导入和复制；从 8.0 出发则应先到 8.4，不能跳过这个 LTS 节点。

| 当前版本 | 到 9.7 的规划 | 原因 |
|---|---|---|
| 8.4.x LTS | 先升级到最新可用 8.4.x，再按官方路径到目标 9.7.x | 减少已修复升级问题，8.4 → 9.7 是相邻 LTS 路径 |
| 8.0.x | 先到 8.4 LTS，完成一次升级验收，再到 9.7 | 不能跳过 8.4 |
| 5.7 | 先 5.7 → 8.0 → 8.4 → 9.7，每一步单独验收 | 不能跳过 Bugfix/LTS 系列 |
| 9.x Innovation | 按该具体起始版本查询官方路径 | 不要假设任意 Innovation 版本都能跳到任意目标 |

官方的 Yum 升级说明明确以“8.0 先升 8.4，再升 9.7”为例。通用路径表也列出相邻 LTS 的支持方法。托管数据库、Windows MSI、Ubuntu/Oracle 仓库、InnoDB Cluster 和 Group Replication 还各有平台限制，必须叠加对应平台文档。

### 三种主要方法

| 方法 | 适用场景 | 主要代价 | 回退方式 |
|---|---|---|---|
| 原地升级 | 单实例、维护窗口足够、已通过兼容检查 | 原数据目录会被新版本升级；停机与回退压力集中 | 不能靠旧二进制直接打开已升级目录，只能按预案恢复升级前备份 |
| 逻辑导出/导入 | 数据量可承受重建，希望顺便清理对象/字符集问题 | 导出导入慢；账号、过程、事件、权限需单独核对 | 保留原实例不动，验收新实例后切换 |
| 复制迁移 | 需要缩短切换窗口且拓扑受支持 | 架构和运维复杂；跨版本复制规则要逐项验证 | 切换前保留旧主库；切换后的回退必须考虑新增写入 |

MySQL Clone 不能替代所有跨 LTS 方法。官方通用路径表把 Clone 列在同一 LTS/Bugfix 系列内，没有把它列为相邻 LTS 升级方法。

## D.2 `mysql_native_password` 必须在升级前清零

`mysql_native_password` 在 MySQL 8.0.34 被弃用，MySQL 8.4 默认禁用，并在 MySQL 9.0 删除。因此 9.7 不再提供这条兼容路径。只要账号、旧客户端或配置仍依赖它，升级就可能导致登录失败。

### 盘点服务器账号

在 8.4 上由受控管理员执行：

```sql
-- MySQL8.4新手教程/docs/附录D-升级到MySQL9.7注意事项.md
SELECT user,host,plugin
FROM mysql.user
ORDER BY plugin,user,host;
```

只查看遗留账号：

```sql
-- MySQL8.4新手教程/docs/附录D-升级到MySQL9.7注意事项.md
SELECT user,host
FROM mysql.user
WHERE plugin='mysql_native_password';
```

目标验收结果是 **0 行**。不能只看 `default_authentication_plugin` 或新建账号的默认值；旧账号会保留各自的 plugin。

### 在 8.4 阶段迁移账号

对每个遗留账号确认应用负责人、来源主机和轮换窗口，然后改为 8.4 默认使用的 `caching_sha2_password`：

```sql
-- MySQL8.4新手教程/docs/附录D-升级到MySQL9.7注意事项.md
ALTER USER 'app'@'10.0.0.%'
  IDENTIFIED WITH caching_sha2_password BY '替换为新高强度密码';
```

这条语句会设置新密码。不要把真实密码放进仓库、命令历史或工单正文。生产环境使用受控密钥流程，并同步更新应用密钥。

迁移后必须用真实连接路径测试：

- 每一种语言驱动和运行时能否认证；
- TLS 配置、CA 与服务器主机名是否正确；
- 连接池清空后能否用新凭据重新连接；
- 备份、监控、ETL、报表和运维脚本是否也换了账号；
- `SELECT USER(),CURRENT_USER();` 是否匹配预期来源账号。

不要为了让旧客户端继续工作而在 8.4 长期开启 `mysql_native_password=ON`。这只能暂时暴露依赖，不能成为 9.7 的解决方案，因为插件已经在 9.0 删除。

## D.3 先运行 Upgrade Checker，再做人工检查

MySQL Shell 提供 `util.checkForServerUpgrade()`。官方 9.7 文档说明 Upgrade Checker 可针对目标版本检查已知不兼容配置和数据，并提示仍需人工完成的项目。

### 使用原则

1. 安装当前可用、版本不低于目标服务器的 MySQL Shell。
2. 连接 8.4 测试副本或受控生产实例，明确指定计划安装的 **具体 9.7.x** 目标版本。
3. 同时提供实际服务器配置文件路径，使检查覆盖配置选项。
4. 保存机器可读和人工可读结果，给每项问题指定负责人。
5. 修复后重复执行，直到没有阻塞项；警告也必须逐项解释，不能只看退出码。
6. 目标补丁版本变化后重新运行，因为检查规则与目标版本相关。

命令语法会随 MySQL Shell 版本变化。执行前使用该版本的 `\? util.checkForServerUpgrade` 或 CLI 帮助确认参数，不从旧博客复制命令。检查账号只授予工具文档要求的读取权限，不直接使用日常应用账号。

### Upgrade Checker 之外还要人工核对

| 检查项 | 要找什么 | 完成证据 |
|---|---|---|
| Release Notes | 从 8.4 之后到目标 9.7.x 的累计移除、行为变化和已知问题 | 有逐项影响结论和测试编号 |
| 移除/弃用变量 | `my.ini`/`my.cnf`、命令行、`mysqld-auto.cnf` 中的旧选项 | 目标二进制配置验证通过 |
| 认证 | `mysql_native_password` 账号、旧驱动、无 TLS 的遗留连接 | 遗留账号查询 0 行，全部调用方重连成功 |
| 对象定义 | 过程、函数、触发器、视图、EVENT 的语法与 DEFINER | 全部对象可创建、调用，DEFINER 存在 |
| 数据与表 | 非 InnoDB 表、损坏表、异常字符集、超大行、分区与空间 | 检查报告无阻塞，关键表抽样/校验通过 |
| 配置持久化 | `SET PERSIST` 产生的 `mysqld-auto.cnf` | 逐项确认仍有效，不把旧文件盲目复制 |
| 驱动与工具 | MySqlConnector、DBeaver、备份、监控、代理、连接器 | 厂商兼容声明已核对，集成测试通过 |
| 复制/HA | 版本混跑规则、升级顺序、写入限制、路由器版本 | 在同构测试拓扑演练切换与故障 |
| 性能 | 关键 SQL 执行计划、延迟、吞吐、锁等待、临时空间 | 有 8.4 基线和 9.7 同负载对比 |

## D.4 配置文件不要原样照搬

9.7 是跨 LTS 升级。中间 Innovation 版本中发生的移除最终都会体现在 9.7。升级前阅读官方“Added, Deprecated, or Removed”清单，而不是只看 9.7.0 一页。

### 安全检查方式

1. 复制 8.4 配置到隔离目录，保留原文件只读副本。
2. 把密码、keyring 路径、证书私钥和环境专属路径移出评审副本。
3. 对照 9.7 累计变量清单删除或替换已移除项。
4. 用**目标 9.7 二进制**对副本运行 `mysqld --validate-config`。
5. 修复第一个错误后重复验证；该命令遇到配置错误可能提前停止，第一次通过前不能假设后面没有问题。
6. 在空白测试实例启动，检查 error log，不要让配置验证命令指向生产数据目录。

示意命令：

```bash
# Ubuntu 测试机；路径按目标 9.7 安装位置调整
/path/to/mysql-9.7/bin/mysqld \
  --defaults-file=/safe/test/my97.cnf \
  --validate-config
```

> ⚠ 上述路径是占位示例，未在本书的 8.4.13 沙箱实机验证。不要把生产数据目录加入这条配置验证命令。

重点检查三处配置来源：

- 静态文件 `my.ini` / `my.cnf` 及其 include；
- systemd、Windows 服务或容器启动参数；
- 数据目录中的持久化配置 `mysqld-auto.cnf`。

只改 `my.cnf` 不代表已经清除 `SET PERSIST` 保存的旧变量。

## D.5 备份必须能恢复，降级不能靠换回二进制

官方 9.7 升级说明明确指出，不支持从 9.7 降到更早版本，也不支持退回更早的 9.7 补丁版本；可用的安全替代是恢复升级前备份。

升级前至少准备：

| 资产 | 要求 |
|---|---|
| 全量备份 | 包含业务数据；根据方法包含过程、触发器、EVENT、账号/授权或另存清单 |
| binlog | 文件连续、保留期覆盖升级和观察窗口；记录精确起止位置/GTID |
| 配置与密钥清单 | 配置文件、持久化变量、插件/组件、证书、keyring 的安全备份 |
| 安装介质 | 8.4 与目标 9.7 的已批准包、校验值和依赖清单 |
| 恢复演练 | 在隔离环境从备份恢复到 8.4，验证耗时与关键业务 |
| 回退触发条件 | 启动失败、校验失败、错误率/延迟阈值、数据不一致的明确判定 |

不要把 9.7 已经启动并升级过的数据目录交给 8.4 二进制。回退流程应创建干净的 8.4 环境，恢复升级前备份，并按需要重放升级前截止点以内的 binlog。

若切换后 9.7 已接受新写入，回退会面临数据回迁。必须在演练中选择：短观察窗口禁止写入、双写/复制方案，或把 9.7 新数据以受控逻辑方式迁回。不能到事故时再决定。

## D.6 测试环境升级步骤

以下顺序同时适用于选择原地升级前的演练。每一步都要保存输出。

### 阶段 1：建立 8.4 基线

```sql
-- MySQL8.4新手教程/docs/附录D-升级到MySQL9.7注意事项.md
SELECT VERSION();
SELECT @@version_comment,@@transaction_isolation;
SELECT user,host,plugin FROM mysql.user ORDER BY user,host;
SHOW BINARY LOGS;
```

另行导出：

- `SHOW VARIABLES` 与 `SHOW GLOBAL STATUS`；
- 所有对象的 `SHOW CREATE`；
- `SHOW GRANTS`；
- 库表行数/校验策略和空间；
- 关键查询的 EXPLAIN ANALYZE 与延迟；
- 复制、EVENT、备份和监控状态。

### 阶段 2：修复升级前阻塞

1. 把 8.4 升到当前 8.4 系列的最新可用补丁，并稳定观察。
2. 清零 `mysql_native_password` 账号，升级所有不兼容客户端。
3. 运行 Upgrade Checker，修复错误并解释警告。
4. 清理已移除配置、失效 DEFINER、损坏表和不支持对象。
5. 在隔离环境完成一次 8.4 备份恢复，记录实际 RPO/RTO。

### 阶段 3：升级测试副本

1. 停止应用写入并正常关闭 8.4，确认错误日志没有未完成恢复。
2. 按所选平台的 9.7 官方步骤升级软件；不要混用 Yum、APT、MSI/ZIP 的说明。
3. 启动 9.7，只观察一个启动进程；不要在失败时循环重启破坏证据。
4. 等待数据字典和系统表升级完成，检查 error log 直到 `ready for connections`。
5. 记录 `SELECT VERSION()`，确认目标补丁版本。

MySQL 8.4/9.7 的服务器启动过程负责所需升级检查与数据字典升级。不要照搬旧版本要求手动运行 `mysql_upgrade` 的流程。

### 阶段 4：验收

| 层 | 验收项目 |
|---|---|
| 启动 | error log 无升级失败；版本、端口、数据目录、时区正确 |
| 数据 | 库表数量、关键表行数/校验、外键、字符集和排序规则符合基线 |
| 对象 | 视图、过程、函数、触发器、EVENT 可查看并执行 |
| 身份 | 应用、备份、监控账号可登录；最小权限和 TLS 未放宽 |
| 应用 | 第 48–50 章同类连接、参数、事务、过程 OUT 参数全部通过 |
| 性能 | 关键 SQL 计划、P95/P99 延迟、吞吐、CPU、I/O、锁等待与 8.4 基线比较 |
| 运维 | 备份成功并能恢复；binlog、告警、监控、日志采集正常 |
| HA | 副本/集群状态、故障转移和路由按官方版本规则通过 |

### 阶段 5：生产切换与观察

1. 冻结配置和 schema 变更，确认审批、负责人和回退触发条件。
2. 取得最后备份与 binlog 位置，验证可读性和异地副本。
3. 排空/停止写入，确认长事务结束。
4. 执行演练过的升级步骤，不临场添加未经测试的参数。
5. 先做数据库验收，再放少量应用流量，最后逐步恢复全部流量。
6. 在既定观察窗口持续比较错误率、延迟、连接、锁、复制和备份。
7. 到达任何回退阈值就停止扩流，按已演练方案恢复，而不是现场尝试降级数据目录。

## D.7 Windows、Linux 与拓扑的额外边界

### Windows

9.7 的 Windows 升级应使用 9.7 手册对应的 Server MSI 或 ZIP 发行方式，并按文档使用 MySQL Configurator。旧版 MySQL Installer 的工作流不能直接套到 9.7。跨 release series 时尤其要阅读 Windows 专节，确认安装目录、Windows 服务名、数据目录和 Configurator 动作，避免向导误建新实例或指错目录。

### Linux 仓库

切换 Yum/APT 仓库系列前先列出将升级的 MySQL 包，确认 server、client、shell、router 和共享库来自兼容仓库。不要用一次无审查的系统全量升级同时改变数据库和大量无关软件。包管理器成功只说明文件安装完成，不代表数据与应用验收完成。

### 复制与 Group Replication

升级顺序、允许混跑的版本、主节点版本约束和写入限制由具体拓扑决定。官方 Group Replication 文档要求按成员版本规则规划；某些在线升级阶段要禁止对成员写入。不要从单实例步骤推断集群步骤。

MySQL Shell 与 Router 应采用官方建议的兼容版本；旧管理工具可能无法理解新服务器能力。先在同构测试拓扑演练滚动升级、主节点切换和失败恢复。

## D.8 明确不要做的事

| 不安全做法 | 为什么不成立 |
|---|---|
| 从 8.0 直接跳 9.7 | 跳过了必经的 8.4 LTS 节点 |
| 只查默认认证插件 | 遗留账号各自保存 plugin，仍可能使用已删除的 mysql_native_password |
| 看到 Upgrade Checker 退出 0 就直接生产升级 | 工具会提示人工检查项，也不替代应用、性能、恢复测试 |
| 原样复制 8.4 配置和 `mysqld-auto.cnf` | 可能包含已移除变量或环境专属路径 |
| 备份生成后不恢复 | 无法证明文件完整、依赖齐全和恢复时间可接受 |
| 升级失败就换回 8.4 二进制启动原目录 | 已升级数据目录不支持这样降级 |
| 同时升级数据库、驱动、操作系统和业务大版本 | 变量过多，失败时无法快速定位和回退 |
| 为兼容旧程序恢复弱认证 | 9.7 已没有 mysql_native_password，应升级客户端与账号 |
| 忽略 DEFINER | 迁移后对象可能因定义者不存在而在运行时失败 |
| 只做功能测试，不比较执行计划和延迟 | 跨 LTS 优化器变化可能让结果正确但性能退化 |

## D.9 可打印的升级门禁

### 进入测试升级前

- [ ] 当前版本与目标具体 9.7.x 已记录，路径符合官方 Upgrade Paths。
- [ ] 当前 8.4 已升到计划采用的最新补丁并稳定运行。
- [ ] `mysql_native_password` 查询返回 0 行，所有调用方已重连验证。
- [ ] 最新 MySQL Shell Upgrade Checker 无阻塞项，所有警告有结论。
- [ ] 9.0–目标 9.7.x 的累计 Release Notes 与移除清单已评审。
- [ ] 目标二进制 `--validate-config` 通过，静态/启动/持久化配置都已覆盖。
- [ ] 备份已在隔离 8.4 环境恢复，RPO/RTO 有实测数字。
- [ ] 驱动、工具、插件、组件、HA/复制兼容性已有证据。

### 进入生产升级前

- [ ] 完整同构演练成功，步骤、耗时和负责人已经冻结。
- [ ] 关键业务、事务、过程、权限、备份、监控和性能基线全部通过。
- [ ] 最后备份、binlog/GTID 边界和异地副本已核对。
- [ ] 维护窗口、停写方式、扩流步骤、观察窗口已批准。
- [ ] 回退触发条件明确，恢复环境和安装介质可用。
- [ ] 已决定如何处理 9.7 切换后的新增写入，不能依赖二进制降级。

## D.10 官方资料

- [MySQL 9.7：Upgrade Paths](https://docs.oracle.com/cd/E17952_01/mysql-9.7-en/upgrade-paths.html)：支持路径与各路径可用方法。
- [MySQL 9.7：Upgrading MySQL](https://dev.mysql.com/doc/refman/9.7/en/upgrading.html)：升级总入口。
- [MySQL 9.7：Before You Begin](https://dev.mysql.com/doc/refman/9.7/en/upgrade-before-you-begin.html)：备份、变量与不支持降级等前置事项。
- [MySQL 9.7：Preparing Your Installation for Upgrade](https://dev.mysql.com/doc/refman/9.7/en/upgrade-prerequisites.html)：Upgrade Checker 与升级前检查。
- [MySQL Shell 9.7：Upgrade Checker Utility](https://dev.mysql.com/doc/mysql-shell/9.7/en/mysql-shell-utilities-upgrade.html)：工具参数与检查范围。
- [MySQL 9.7：Added, Deprecated, or Removed](https://dev.mysql.com/doc/refman/9.7/en/added-deprecated-removed.html)：9.7 变量与选项变化入口。
- [MySQL 8.4：Native Pluggable Authentication](https://dev.mysql.com/doc/refman/8.4/en/native-pluggable-authentication.html)：`mysql_native_password` 的弃用、默认禁用与 9.0 删除时间线。
- [MySQL 9.7 Release Notes](https://dev.mysql.com/doc/relnotes/mysql/9.7/en/)：目标补丁版本变化与已知问题。
- [MySQL 9.7：Windows Upgrading](https://dev.mysql.com/doc/refman/9.7/en/windows-upgrading.html)：Windows MSI/ZIP 升级边界。
- [MySQL 9.7：Server Configuration Validation](https://dev.mysql.com/doc/refman/9.7/en/server-configuration-validation.html)：`--validate-config` 行为。

资料内容已为遵守许可要求改写；升级当天应直接阅读上述官方页面的最新版本。
