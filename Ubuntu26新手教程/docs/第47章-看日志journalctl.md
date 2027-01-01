# 第 47 章 看日志：用 journalctl 找到故障证据

> 所属部分：第八部分 进程管理和服务　·　预计用时：55 分钟（阅读 30 分钟 + 动手 25 分钟）

## 这一章学什么

服务启动失败时，status 只显示最近几行。真正的原因可能在更早的位置，也可能只在某次启动、某个时间段或某个级别里。systemd-journald 集中收集内核和服务日志，`journalctl` 用来查询这些日志。

这一章讲：

- journal 从哪里来，为什么 Ubuntu 26.04 不一定有 `/var/log/syslog`。
- 按服务、启动次数、时间、级别和文字筛选。
- 用 `-f` 实时跟踪，用 `-n` 控制数量，选择适合复制的输出格式。
- 查看占用空间和保留策略，怎样把日志用于服务故障排查。

学完后，你能从大量日志中取出与一次故障有关的几行，而不是把整份日志从头翻到尾。

## 开始之前

- 第 45 章会用 systemctl status；第 46 章创建了 ch46-demo.service。本章优先用它练习，没有保留该服务也可用 cron.service。
- 日志可能包含用户名、路径、IP、请求参数和令牌。发到公开场合前先检查和遮盖敏感内容。

> 实测说明：在 Ubuntu 26.04.1 官方 WSL 根文件系统内临时启动 systemd-journald，使用 systemd-cat 写入两条日志，实测 journalctl 259 的标识符、级别和输出格式筛选。写作容器没有运行完整 systemd，按真实 service unit 和跨启动查询无法实测，已明确标“⚠ 未实机验证”。临时 journald 的主机名和日期来自写作环境，读者输出会不同。

---

## 47.1 journal 是什么

### 原理

**systemd-journald 是收集日志的服务，journal 是它保存的结构化日志库，journalctl 是查询工具。**

![日志进入 journal：内核、systemd 服务、程序标准输出和 syslog 接口都交给 journald；journalctl 再按服务、时间、级别查询](images/ch47-01-journal来源.png)

*图 47-1　日志从多个来源汇入 journal*

journal 不只保存一行文字，还为每条记录附上字段：时间、主机名、进程 PID、程序标识、systemd unit、优先级等。因此按服务查询比 `grep` 一大堆文本文件准确。

### `/var/log/syslog` 为什么可能不存在

Ubuntu 26.04 默认由 journal 保存系统日志，不一定安装传统 rsyslog，所以 `/var/log/syslog` 可能不存在。这不代表系统没有日志，先用：

```bash
journalctl --no-pager -n 20
```

有些服务器为了兼容旧工具会安装 rsyslog，同时出现 journal 和 `/var/log/syslog`。不要为了“缺一个文件”就创建空 syslog。

### 普通用户能看多少

普通用户通常能看自己的用户日志。加入 `adm` 或 `systemd-journal` 组的管理员可以读取更多系统日志；Ubuntu WSL 首次创建的默认用户通常在 adm 组：

```bash
zhang@ZHANG-PC:~$ id -nG
zhang adm cdrom sudo dip plugdev
```

组权限变更后通常要退出并重新登录才生效。需要时也可对单条管理命令使用 sudo，不要把 journal 文件改成全员可读。

---

## 47.2 先学会控制输出

直接运行 `journalctl` 可能有成千上万行，并进入 less。新手先用以下三个参数：

```bash
journalctl -n 20 --no-pager
journalctl -r -n 20 --no-pager
journalctl -e
```

| 参数 | 作用 |
|---|---|
| `-n 20` | 只取最后 20 条 |
| `--no-pager` | 直接打印后回到提示符，适合复制和脚本 |
| `-r` | 反向，最新的在最上面 |
| `-e` | 跳到日志末尾，仍进入分页器 |

分页器里用 `/文字` 搜索、`n` 下一个、`q` 退出（第 13 章）。

### 一组实测日志

本章用 systemd-cat 写了两条：

```bash
systemd-cat -t ch47-demo echo 'backup completed'
systemd-cat -t ch47-demo -p warning echo 'disk usage 85 percent'
```

`-t` 设置程序标识 SYSLOG_IDENTIFIER；`-p warning` 设置优先级。查询：

```bash
zhang@ZHANG-PC:~$ journalctl -t ch47-demo --no-pager -o short-iso
2027-01-01T10:36:14+00:00 ZHANG-PC ch47-demo[8]: backup completed
2027-01-01T10:36:14+00:00 ZHANG-PC ch47-demo[9]: disk usage 85 percent
```

正文把实测环境的长主机名整理为教程主机名 ZHANG-PC；消息、PID 和格式来自实测。

**看到什么算做对**：只出现标识为 ch47-demo 的两条记录。

---

## 47.3 按服务和本次启动筛选

### 按 unit

```bash
journalctl -u ch46-demo.service --no-pager
journalctl -u ch46-demo.service -n 20 --no-pager
journalctl -u ch46-demo.service -f
```

`-u` 是 unit。它按 journal 的 `_SYSTEMD_UNIT` 字段匹配，不只是对文字 grep，因此不会误收名字碰巧相似的程序。

![journalctl 常用筛选器可以组合：u 服务、b 启动、since until 时间、p 级别、g 消息正则；组合后范围越来越小](images/ch47-02-筛选器.png)

*图 47-2　多个筛选条件组合使用*

### 按启动次数

```bash
journalctl --list-boots
journalctl -b -u ch46-demo.service --no-pager
journalctl -b -1 -u ch46-demo.service --no-pager
```

- `--list-boots` 列出 journal 里保留的启动记录。
- `-b` 或 `-b 0` 是本次启动。
- `-b -1` 是上一次启动，`-b -2` 是上上次。

如果日志只保存在 `/run/log/journal`（内存中的临时存储），重启后旧日志消失，`-b -1` 会没有记录。47.8 节讲存储位置。

⚠ 按真实 service unit 和上次 WSL 启动查询未实机验证；参数由本机 journalctl 259 帮助和手册核对。

### 多个服务

```bash
journalctl -u nginx.service -u php8.4-fpm.service --since today --no-pager
```

重复 `-u` 表示两者任一匹配。排查一个请求穿过多个服务时很有用。

---

## 47.4 按时间筛选

### 常用写法

```bash
journalctl --since '2026-10-12 09:30:00' --until '2026-10-12 09:40:00' --no-pager
journalctl --since today --no-pager
journalctl --since yesterday --until today --no-pager
journalctl --since '10 minutes ago' --no-pager
```

时间含空格时必须加引号。`--since` 包含起点后的记录，`--until` 截止到终点。服务器跨时区时先运行 `timedatectl` 或 `date --iso-8601=seconds` 确认系统时间和时区。

![时间窗口：先从报错或用户反馈取得故障时间，向前后各扩几分钟，再用 since 和 until 截取；不要只搜故障发生后的日志](images/ch47-03-时间窗口.png)

*图 47-3　围绕故障时间取一个窗口*

### 为什么要前后都留范围

09:35 报错，根因可能是 09:33 的配置重载；09:36 的自动重启又说明系统怎样恢复。建议先取故障前后各 5 分钟，再缩小：

```bash
journalctl -u 服务 --since '09:30' --until '09:40' -o short-iso --no-pager
```

只知道“今天早上”时先宽后窄，不要凭印象猜精确秒数。

---

## 47.5 按级别和文字筛选

### 日志级别

Linux/syslog 级别从严重到普通：

| 数字 | 名字 | 含义 |
|---|---|---|
| 0 | emerg | 系统不可用 |
| 1 | alert | 必须立即处理 |
| 2 | crit | 严重错误 |
| 3 | err | 错误 |
| 4 | warning | 警告 |
| 5 | notice | 值得注意的正常事件 |
| 6 | info | 一般信息 |
| 7 | debug | 调试细节 |

```bash
journalctl -p err -b --no-pager
journalctl -p warning -u ch46-demo.service --since today --no-pager
```

**`-p warning` 表示 warning 及更严重的 0–4，不是只看 warning。** 要精确范围可写 `-p warning..warning`。

实测：

```bash
zhang@ZHANG-PC:~$ journalctl -t ch47-demo -p warning --no-pager -o cat
disk usage 85 percent
```

info 级的 `backup completed` 被排除。

### 按消息文字

```bash
journalctl -u ch46-demo.service -g 'fail|error|oom' --case-sensitive=no --no-pager
```

| 参数 | 作用 |
|---|---|
| `-g 正则` | 只保留 MESSAGE 匹配正则表达式的记录 |
| `--case-sensitive=no` | 与 `-g` 配合，忽略大小写 |

文字可能因语言和版本变化。能按 unit、时间和级别筛选时，先用结构化字段；`grep` 放在最后一步。

### 内核日志

```bash
sudo journalctl -k -b --no-pager
sudo journalctl -k -p warning --since today --no-pager
```

`-k` 只看内核消息，相当于按 `_TRANSPORT=kernel` 筛选。第 44 章查 OOM 就可以组合 `-k -g 'Out of memory|Killed process'`。

---

## 47.6 实时跟踪日志

### 执行步骤

```bash
journalctl -u ch46-demo.service -f
```

`-f` 是 follow：先显示最后几行，然后等待新记录，和 `tail -f` 类似。另开一个终端重启服务或触发请求，新日志会立即出现。按 Ctrl+C 只结束 journalctl，不会停止服务。

![实时跟踪：终端 A journalctl -u service -f 等待，终端 B 触发请求或重启服务，journald 收到消息后终端 A 立即显示](images/ch47-04-实时跟踪.png)

*图 47-4　两个终端配合观察一次操作*

减少开头旧记录：

```bash
journalctl -u ch46-demo.service -n 0 -f
```

只跟踪 warning 及以上：

```bash
journalctl -u ch46-demo.service -p warning -f
```

### 反例：一直开着 -f 代替历史排查

`-f` 只能看到现在继续产生的内容。故障已经发生时，应先按时间查历史；需要复现时再开 `-f`。生产环境不要为了“看看会发生什么”随意重启重要服务。

---

## 47.7 输出格式：阅读、复制和脚本

```bash
journalctl -u ch46-demo.service -n 10 -o short-iso --no-pager
journalctl -u ch46-demo.service -n 10 -o cat --no-pager
journalctl -u ch46-demo.service -n 1 -o json-pretty --no-pager
```

| 格式 | 适合 |
|---|---|
| `short` | 默认，人读 |
| `short-iso` | 有完整 ISO 风格时间，适合工单和跨机器比较 |
| `cat` | 只要 MESSAGE，简洁但丢失时间和来源 |
| `verbose` | 查看一条记录的所有字段 |
| `json` / `json-pretty` | 程序处理；不要用 grep 解析默认格式 |

查看某条记录有哪些字段：

```bash
journalctl -t ch47-demo -n 1 -o verbose --no-pager
```

常见字段有 `_PID`、`_UID`、`_SYSTEMD_UNIT`、`PRIORITY`、`SYSLOG_IDENTIFIER`、`MESSAGE`。以下按字段精确查 PID：

```bash
journalctl _PID=1234 --no-pager
```

PID 会复用，查询很长时间范围时还要结合 unit、时间和命令判断。

---

## 47.8 日志存在哪里、占多少空间

### 查看空间

```bash
journalctl --disk-usage
```

输出会报告 active 和 archived journal 合计占用。journal 文件是二进制结构，不要用 cat 直接读，也不要在 journald 运行时手工删除单个文件。

![journal 存储：run log journal 是易失存储，重启清空；var log journal 是持久存储；journald 按配置轮转，journalctl disk-usage 查看空间](images/ch47-05-存储和空间.png)

*图 47-5　易失与持久 journal*

| 位置 | 特点 |
|---|---|
| `/run/log/journal/` | 内存文件系统，重启后消失 |
| `/var/log/journal/` | 持久存储，重启后仍可查询 |

实际使用哪个由 `/etc/systemd/journald.conf` 的 `Storage=` 和目录情况决定。查看有效配置：

```bash
systemd-analyze cat-config systemd/journald.conf
```

### 清理旧日志

先让当前文件轮转，再按条件清理归档：

```bash
sudo journalctl --rotate
sudo journalctl --vacuum-time=30d
# 或：sudo journalctl --vacuum-size=500M
```

这是会删除旧日志的操作。先确认审计、合规和故障调查是否需要保留，再执行；不要在本章练习中为了看效果删除真实日志。长期策略应写在 journald 配置中，而不是靠临时手工清理。

---

## 47.9 用日志排查服务失败

### 固定步骤

```bash
# 1. 看状态和失败时间
systemctl status ch46-demo.service --no-pager

# 2. 看本次启动、该服务、最近 50 条
journalctl -b -u ch46-demo.service -n 50 -o short-iso --no-pager

# 3. 围绕失败时间缩小
journalctl -u ch46-demo.service \
  --since '2026-10-12 10:00' --until '2026-10-12 10:10' \
  -p warning --no-pager

# 4. 修复后实时观察一次重启
journalctl -u ch46-demo.service -n 0 -f
```

另一个终端运行 `sudo systemctl restart ch46-demo.service`。确认 Active 为 running 且没有新错误后，才算处理完成。

### 日志没有记录怎么办

1. 确认 unit 名没有写错：`systemctl status 名字`。
2. 去掉 `-p`、`-g`、时间条件，避免筛选太严。
3. 程序可能自己写文件，查 unit 的 `StandardOutput=` 和程序配置。
4. 程序启动前就失败时看 systemd 自己的消息和 status。
5. journal 可能是易失存储，旧启动已经丢失。

---

## ⚠ 常见问题

### 问题 1：journalctl 输出太多，找不到错误

**现象**：直接运行后几万行，不知道从哪里看。

**原因**：没有限定服务、启动、时间和数量。

**处理步骤**：

1. 从 `-b -u 服务 -n 50` 开始。
2. 知道故障时间就加 since/until。
3. 再加 `-p warning` 或 `-g`，不要一开始筛得过窄。

**怎样算处理好**：输出缩小到与一次故障有关的几十行。

**怎样预防**：每次查询至少带服务和时间/启动范围。

### 问题 2：`-p warning` 里出现 error 和 critical

**现象**：要求 warning，却看到更严重级别。

**原因**：单个 `-p warning` 表示 0 到 warning 的范围。

**处理步骤**：

1. 需要 warning 及以上时保持原命令。
2. 只要 warning 时用 `-p warning..warning`。
3. 用 `-o verbose` 查看 PRIORITY 字段确认。

**怎样算处理好**：输出级别范围符合目的。

**怎样预防**：记住数字越小越严重，单个名字表示“到这个级别”。

### 问题 3：`journalctl -b -1` 没有任何日志

**现象**：上一次启动查询为空或提示没有 boot。

**原因**：journal 使用 `/run` 易失存储，重启后旧记录消失；也可能刚启用持久化。

**处理步骤**：

1. `journalctl --list-boots` 看可用启动。
2. `journalctl --disk-usage` 和 `ls -ld /var/log/journal` 看存储。
3. 确有保留需求时评估并配置持久 journal。

**怎样算处理好**：清楚现有保留范围；后续重启日志按策略保存。

**怎样预防**：事故前就确定日志保留需求，不在事故后才发现没有历史。

### 问题 4：普通用户看不到服务日志

**现象**：sudo 能看到，普通用户查询为空或权限不足。

**原因**：用户不在 adm/systemd-journal 等授权组，日志字段受权限保护。

**处理步骤**：

1. `id -nG` 检查组。
2. 由管理员按组织策略加入合适组，重新登录。
3. 临时管理查询可用 sudo，不要 chmod journal 文件。

**怎样算处理好**：授权用户能查询所需系统日志，其他用户仍受限制。

**怎样预防**：按职责授予日志读取权限，不给所有用户开放。

### 问题 5：开着 `journalctl -f`，重启后什么也没看到

**现象**：跟踪窗口没有预期服务消息。

**原因**：unit 名写错、服务没有输出到 journal、筛选级别过严，或操作发生在打开跟踪之前。

**处理步骤**：

1. 先去掉 `-p`，用 `journalctl -f` 确认 journal 有新消息。
2. `systemctl status 服务` 核对准确 unit 名。
3. `systemctl cat 服务` 检查 StandardOutput/StandardError。

**怎样算处理好**：触发一次操作时，跟踪窗口立即出现对应记录。

**怎样预防**：先用历史查询验证筛选条件，再改为 `-f`。

---

## 🎯 动手练习

### 练习 1：组合筛选服务日志

1. 查看 ch46-demo.service 本次启动的最后 20 条日志，使用 ISO 时间且不进入分页器。
2. 只看今天 warning 及更严重的记录。
3. 查看一条记录的 verbose 字段，找出 PID、优先级和消息。

**验收标准**：第一条命令最多 20 条；第二条不含 info；第三步能指出 `_PID`、`PRIORITY`、`MESSAGE`。

### 练习 2：实时观察一次失败和恢复

1. 终端 A 用 `-n 0 -f` 跟踪 ch46-demo.service。
2. 终端 B 把第 46 章服务临时改为 fail 模式并重启，观察两次失败。
3. 恢复正常模式并重启，确认出现正常心跳。
4. 退出跟踪，按时间窗口保存这次实验日志到 `~/ch47-incident.log`。

**验收标准**：日志文件包含失败、重启和恢复三个阶段；退出跟踪后服务仍 active；文件每行有 ISO 时间。

卡住了看文末参考答案。

---

## 📌 一句话总结

journalctl 查询 journald 的结构化日志：用 `-u` 限服务、`-b` 限启动、since/until 限时间、`-p` 限级别、`-g` 搜消息、`-n` 限数量、`-f` 跟踪；先宽后窄，围绕故障时间保留前后文，并同时验证服务状态；`/run` 日志重启消失，`/var/log/journal` 可持久保存。

## 参考资料

- [journalctl(1) - Linux manual page](https://man7.org/linux/man-pages/man1/journalctl.1.html)
- [systemd-journald.service(8) - Linux manual page](https://man7.org/linux/man-pages/man8/systemd-journald.service.8.html)
- [journald.conf(5) - Linux manual page](https://man7.org/linux/man-pages/man5/journald.conf.5.html)

## 下一章

第 48 章进入磁盘管理：认识块设备、分区表、文件系统和挂载点，弄清一块磁盘从硬件到能存文件要经过哪些层。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

> 按真实 service unit 的日志查询需要 WSL 正在运行 systemd，写作环境未实机验证。时间和 PID 以你的输出为准。

### 练习 1

```bash
zhang@ZHANG-PC:~$ journalctl -b -u ch46-demo.service -n 20 -o short-iso --no-pager
zhang@ZHANG-PC:~$ journalctl -u ch46-demo.service --since today -p warning -o short-iso --no-pager
zhang@ZHANG-PC:~$ journalctl -u ch46-demo.service -n 1 -o verbose --no-pager
```

verbose 输出中找类似：

```text
    _PID=1234
    PRIORITY=6
    MESSAGE=2026-10-12 10:12:03 worker 正常
```

PRIORITY 6 是 info；如果第二条没有输出，说明今天该服务没有 warning 及更严重记录，这也是正常结果。

### 练习 2

终端 A：

```bash
journalctl -u ch46-demo.service -n 0 -f -o short-iso
```

终端 B 修改、复制并重启，观察后恢复。记录开始和结束时间，例如：

```bash
start='2026-10-12 10:20:00'
# 完成失败和恢复实验
end='2026-10-12 10:25:00'
journalctl -u ch46-demo.service --since "$start" --until "$end" \
  -o short-iso --no-pager > ~/ch47-incident.log
systemctl is-active ch46-demo.service
wc -l ~/ch47-incident.log
```

终端 A 按 Ctrl+C 不影响服务。用 `less ~/ch47-incident.log` 确认其中有“演示失败”、重新启动和“worker 正常”。
