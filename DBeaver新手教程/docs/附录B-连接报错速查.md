# 附录 B 连接报错速查

使用方法：先复制完整报错，从下表找英文关键词，再跳到对应章节。不要只凭“连接失败”四个字处理。

## B.1 网络和服务

| 报错关键词 | 最可能原因 | 先做什么 | 详见 |
|---|---|---|---|
| `Communications link failure` | 网络、端口、服务或防火墙 | `Test-NetConnection IP -Port 3306` | 第 5 章 |
| `Connection timed out` | 路由或防火墙丢弃连接 | 检查 VPN、服务器 IP 和防火墙 | 第 3、5 章 |
| `Connection refused` | 目标主机可达，但端口无人监听或主动拒绝 | 管理员检查 MySQL 服务和端口 | 第 3、5 章 |
| `No route to host` | 没有到服务器的网络路径 | 检查网络/VPN/路由 | 第 3 章 |
| `The driver has not received any packets` | 未完成 MySQL 握手 | 从网络和监听进程开始查 | 第 5 章 |

## B.2 账号和密码

| 报错关键词 | 最可能原因 | 先做什么 | 详见 |
|---|---|---|---|
| `Access denied for user` | 密码、Host、账号状态或权限 | 保存报错中的用户名和来源地址 | 第 5 章 |
| `using password: YES` | 客户端提供了密码，但不代表密码正确 | 清空后重新输入，联系管理员核对 | 第 5 章 |
| `Host ... is not allowed to connect` | 没有匹配来源 Host 的账号 | 把 SourceAddress 发给管理员 | 第 3、5 章 |
| `account is locked` | MySQL 账号被锁定 | 由管理员检查并按流程解锁 | 第 5 章 |
| `password has expired` | 密码到期 | 由管理员按公司策略更新 | 第 5 章 |

## B.3 数据库和权限

| 报错关键词 | 最可能原因 | 先做什么 | 详见 |
|---|---|---|---|
| `Unknown database 'shop_demo'` | 库名错误或未创建 | 管理员执行 SHOW DATABASES | 第 5 章 |
| `SELECT command denied` | 缺少查询权限 | `SHOW GRANTS` | 第 3、15 章 |
| `CREATE ROUTINE command denied` | 缺少建例程权限 | 核对 CREATE ROUTINE | 第 13、15 章 |
| `execute command denied` | 缺少 EXECUTE | 核对 EXECUTE 授权 | 第 14、15 章 |
| `TRIGGER command denied` | 普通账号没有触发器部署权限 | 按第 15 章交给管理员审核创建 | 第 15 章 |
| `ERROR 1419` / `SUPER privilege and binary logging` | 默认二进制日志策略限制普通账号创建函数或触发器 | 停止扩权，交管理员部署专用脚本 | 第 14、15 章 |
| `ERROR 1044 ... shop_demo_restore` | shop_user 按设计没有还原目标库权限 | 由管理员执行还原和验收 | 第 17 章 |
| `The user specified as a definer ... does not exist` | 对象 DEFINER 在目标环境不存在 | 查看 DDL，由管理员重建 | 第 15、17 章 |

## B.4 认证和 TLS

| 报错关键词 | 最可能原因 | 先做什么 | 详见 |
|---|---|---|---|
| `Public Key Retrieval is not allowed` | caching_sha2_password 未通过 TLS，且驱动不允许取公钥 | 练习环境评估 allowPublicKeyRetrieval；生产配置 TLS | 第 5 章 |
| `PKIX path building failed` | 客户端不信任服务器证书链 | 取得公司 CA，配置证书信任 | 第 5 章 |
| `hostname verification failed` | 连接地址与证书主机名不符 | 使用证书中的域名或修正证书 | 第 5 章 |
| `SSL connection error` | TLS 版本、证书或服务器配置问题 | 保存完整错误，请管理员检查 TLS | 第 5 章 |

## B.5 驱动

| 报错关键词 | 最可能原因 | 先做什么 | 详见 |
|---|---|---|---|
| `Driver files are missing` | MySQL Connector/J 未下载 | 下载或离线添加官方 JAR | 第 4、5 章 |
| `ClassNotFoundException` | JAR 不完整或驱动类错误 | 打开驱动管理器检查 Libraries | 第 5 章 |
| 错误中出现 `mariadb` 类名 | 误用 MariaDB 驱动 | 重新选择 MySQL，清理错误 JAR | 第 4、5 章 |
| 下载超时 | 公司网络无法访问依赖源 | 使用公司代理或可信离线包 | 第 5 章 |

## B.6 SQL 和对象

| 报错关键词 | 最可能原因 | 先做什么 | 详见 |
|---|---|---|---|
| `You have an error in your SQL syntax` | SQL 不完整或客户端错误切分过程体 | 看错误附近和执行范围 | 第 9、13 章 |
| `PROCEDURE ... already exists` | 旧过程未删除 | DROP PROCEDURE IF EXISTS | 第 13 章 |
| `Incorrect number of arguments` | CALL 参数个数错误 | 查看参数列表，NULL 也要占位置 | 第 14 章 |
| `This function has none of DETERMINISTIC...` | 函数特性声明不符合服务器策略 | 按真实行为声明函数特性 | 第 14 章 |
| `Duplicate entry` | 主键或唯一键重复 | 找到冲突值，不能只忽略 | 第 8、16 章 |
| `Cannot add or update a child row` | 外键引用的父行不存在 | 检查 category_id | 第 7、8 章 |
| `Lock wait timeout exceeded` | 其他事务持锁太久 | 找未提交事务，按业务提交或回滚 | 第 11 章 |

## B.7 备份和还原

| 报错关键词 | 最可能原因 | 先做什么 | 详见 |
|---|---|---|---|
| `Native client is not specified` | 未配置 mysqldump/mysql | 指定 MySQL 8.4 本地客户端目录 | 第 17 章 |
| `mysqldump: command not found` | 路径错误或文件缺失 | 检查 bin\mysqldump.exe | 第 17 章 |
| `PROCESS privilege` / `tablespaces` | 备份账号权限受限 | 由管理员评估 no-tablespaces 或专用账号 | 第 17 章 |
| 还原后没有过程 | 备份未包含 routines | 搜索 SQL 文件并重新备份 | 第 17 章 |

## B.8 报错信息模板

需要向管理员求助时，不要只发“连不上”。复制下面模板：

```text
测试时间：
DBeaver 版本：
服务器：
端口：
数据库：
用户名（不要发密码）：
Windows SourceAddress：
Test-NetConnection 结果：
完整错误原文：
最近改过什么：
同事是否能连接：
```

密码、连接串中的密钥和公司敏感数据要先按规定遮盖。
