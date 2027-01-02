# 第 77 章 定时任务：cron 和 systemd timer

> 所属部分：第十一部分 定时任务和综合实战　·　预计用时：120 分钟（阅读 75 分钟 + 动手 45 分钟）

## 这一章学什么

定时任务让系统在没人登录时也能按计划工作。本章不只教你写一行时间表达式，还要把“命令能运行、时间写正确、任务真的被调度、结果可以追查”连成闭环。

- 理解 cron 守护进程、用户 crontab 和 `/etc/cron.*` 的分工。
- 读写 cron 的五个时间字段，避免星期和日期的组合陷阱。
- 理解 systemd timer 与 service 的配对关系。
- 用 `systemd-analyze calendar`、`systemd-analyze verify`、`systemctl list-timers` 验证 timer。
- 处理 PATH、工作目录、权限、输出和错过执行时间的问题。

## 开始之前

- 已完成第 16、25–30、33、45 和 47 章。
- 本章在 Ubuntu 26.04.1 rootfs 实测：cron `3.0pl1-200ubuntu1`、systemd `259.5-0ubuntu3.4`、`crontab -n`、`systemd-analyze calendar` 和 unit 静态验证。
- 写作环境没有以 PID 1 运行 systemd。`systemctl enable --now`、journal 中的 timer 触发记录和真实 systemd 定时触发均标为 ⚠ 未实机验证。
- 写作沙箱尝试启动 cron 守护进程时受到用户命名空间和设备权限限制，无法可靠完成跨分钟触发。因此 cron 的语法、安装和手工命令已实测，守护进程到点触发标为 ⚠ 未实机验证。
- 所有示例只写用户家目录和 `/tmp`，不会修改宿主机计划任务。

---

## 77.1 定时任务由哪些部分组成

![cron与systemd timer两种调度器](images/ch77-01-两种调度器.png)

*图 77-1　先准备可重复执行的命令，再选择 cron 或 systemd timer*

一个可靠的定时任务有四部分：

1. **任务**：要执行的脚本或程序。
2. **计划**：何时执行。
3. **身份与环境**：以谁的权限、在哪个目录、带哪些环境变量执行。
4. **证据**：退出码、日志和产物。

反例是把一条尚未手工验证的长命令直接贴进 crontab。到点失败时，你分不清是命令、时间、权限还是环境出错。

## 77.2 cron 和 systemd timer 怎样选

| 情况 | 更适合 | 原因 |
|---|---|---|
| 简单命令，每分钟级调度 | cron | 配置短，跨发行版常见 |
| 普通用户维护自己的任务 | 用户 crontab | 不需要 root |
| 需要秒级、随机延迟或开机补跑 | systemd timer | 原生支持相应选项 |
| 需要依赖网络、挂载点或另一个服务 | systemd timer + service | 可声明 unit 依赖 |
| 要统一查状态、退出码和日志 | systemd timer | `systemctl` 与 `journalctl` 集成 |
| 脚本必须在非 systemd 系统运行 | cron | 依赖较少 |

两者不要重复调度同一个脚本，否则任务可能同时运行两次。

## 77.3 cron 的三个入口

### 用户自己的 crontab

```bash
crontab -e
crontab -l
crontab -r
```

- `-e`：编辑当前用户的时间表。
- `-l`：列出当前用户的时间表。
- `-r`：删除整个时间表，风险较高；先 `crontab -l > backup`。
- root 可用 `crontab -u zhang -l` 查看指定用户，但不要让普通用户冒充别人。

用户 crontab 的每行是“五个时间字段 + 命令”，没有用户名字段。

### `/etc/crontab` 和 `/etc/cron.d/`

系统级格式多一个用户字段：

```text
分钟 小时 日 月 星期 用户 命令
```

例如：

```cron
30 2 * * * root /usr/local/sbin/backup-system
```

`/etc/cron.d/` 适合软件包或管理员放独立文件。文件名应只含字母、数字、下划线和连字符，不要用 `.bak` 作为有效任务文件名。

### `/etc/cron.daily/` 等周期目录

`/etc/cron.hourly/`、`cron.daily/`、`cron.weekly/` 和 `cron.monthly/` 由系统 crontab 或 anacron 调用。脚本要有执行权限，文件名不要带点。可先检查：

```bash
run-parts --test /etc/cron.daily
```

`--test` 只列出会运行的脚本，不执行它们。

## 77.4 cron 五个时间字段

![cron五个时间字段](images/ch77-02-cron五列.png)

*图 77-2　用户 crontab 前五列依次是分钟、小时、日、月、星期*

```text
┌──────── 分钟 0–59
│ ┌────── 小时 0–23
│ │ ┌──── 日 1–31
│ │ │ ┌── 月 1–12
│ │ │ │ ┌ 星期 0–7，0 和 7 都可表示星期日
│ │ │ │ │
* * * * * 命令
```

常用符号：

- `*`：所有允许值。
- `,`：列举，例如 `1,15`。
- `-`：范围，例如 `1-5`。
- `/`：步长，例如 `*/10`。

示例：

```cron
# 每天 02:30
30 2 * * * /home/zhang/bin/backup.sh

# 每 10 分钟
*/10 * * * * /home/zhang/bin/check.sh

# 周一到周五 09:00
0 9 * * 1-5 /home/zhang/bin/report.sh
```

cron 通常按系统本地时区解释，最小粒度是一分钟。不要把 `*/30` 写在“小时”列后期待每 30 分钟；字段位置决定单位。

## 77.5 “日”和“星期”的陷阱

在常见 cron 实现中，当“日”和“星期”都不是 `*` 时，任一字段匹配就可能执行。例如：

```cron
0 9 1 * 1 command
```

它通常表示“每月 1 日**以及**每个星期一”，不是“恰逢星期一的每月 1 日”。

稳妥做法：

- 只限制其中一个字段；或
- 每天调度，再让脚本用明确条件判断；或
- 改用 systemd `OnCalendar=` 并用工具预览下一次时间。

## 77.6 先做一个安全脚本

执行位置：Ubuntu，普通用户提示符 `zhang@ZHANG-PC:~$`。

```bash
mkdir -p ~/bin ~/var/log
nano ~/bin/heartbeat.sh
```

写入：

```bash
#!/bin/bash
set -eu
printf '%s heartbeat ok\n' "$(date --iso-8601=seconds)" >> "$HOME/var/log/heartbeat.log"
```

保存后：

```bash
chmod +x ~/bin/heartbeat.sh
~/bin/heartbeat.sh
tail -n 1 ~/var/log/heartbeat.log
```

实测输出格式：

```text
2027-01-01T11:15:20+00:00 heartbeat ok
```

参数和写法：

- `set -e`：未处理的失败让脚本退出。
- `set -u`：使用未定义变量时报错。
- `date --iso-8601=seconds`：输出带时区的秒级时间。
- `>>`：追加，保留之前记录。
- 使用绝对路径或 `$HOME`，不依赖当前目录。

**看到什么算做对**：脚本手工运行退出码为 0，日志增加一行，连续运行不会破坏旧内容。

## 77.7 安装和检查用户 crontab

先备份现有内容：

```bash
crontab -l > ~/crontab.before 2>/dev/null || true
```

编辑：

```bash
crontab -e
```

加入：

```cron
SHELL=/bin/bash
PATH=/usr/local/bin:/usr/bin:/bin
MAILTO=""
*/5 * * * * /home/zhang/bin/heartbeat.sh
```

再检查：

```bash
crontab -l
```

不要照抄用户名不同的 `/home/zhang`。先运行 `printf '%s\n' "$HOME"`，把路径换成自己的家目录。

Ubuntu 26.04 的 `crontab` 支持语法试装：

```bash
crontab -l > /tmp/my.cron
crontab -n /tmp/my.cron
```

实测语法正确时没有输出，退出码为 0。`-n` 只检查，不安装。

**看到什么算做对**：`crontab -l` 显示原样计划，`crontab -n` 无报错，脚本仍可手工运行。

## 77.8 cron 的环境为什么和终端不同

cron 不会读取你平常的交互式 `.bashrc`。它通常只有精简的 PATH，也没有你 `cd` 过的当前目录和终端。

反例：

```cron
* * * * * backup.sh reports/today.txt
```

可能失败，因为 cron 找不到 `backup.sh`，相对路径 `reports/` 也不确定。

改成：

```cron
* * * * * /home/zhang/bin/backup.sh /home/zhang/reports/today.txt >> /home/zhang/var/log/backup.log 2>&1
```

若确实要先切目录：

```cron
* * * * * cd /home/zhang/app && /usr/bin/python3 manage.py cleanup >> /home/zhang/var/log/cleanup.log 2>&1
```

`&&` 保证 `cd` 失败后不继续在错误目录运行。

## 77.9 cron 输出放在哪里

cron 会收集任务的标准输出和标准错误。传统行为是尝试邮件发送给用户，但练习环境通常没有邮件服务。

明确记录更容易排查：

```cron
*/5 * * * * /home/zhang/bin/heartbeat.sh >> /home/zhang/var/log/heartbeat-cron.log 2>&1
```

脚本内部已经写业务日志时，也可让调度日志只记错误。不要无条件写 `>/dev/null 2>&1`，那会销毁第一手证据。

日志长期追加会占满磁盘。第 79 章会用归档和保留策略处理。

## 77.10 cron 到点没执行怎样查

按顺序检查：

```bash
systemctl status cron --no-pager
crontab -l
journalctl -u cron --since '-30 min' --no-pager
```

再复制 crontab 中的完整命令，以相同用户手工运行：

```bash
/usr/bin/env -i HOME="$HOME" PATH=/usr/local/bin:/usr/bin:/bin \
  /bin/bash -c '/home/zhang/bin/heartbeat.sh'
```

`env -i` 清空大部分当前环境，帮助复现 cron 的精简环境。

检查时间和时区：

```bash
date
readlink -f /etc/localtime
```

⚠ 上面的 `systemctl` 和 journal 查询需要真实 WSL 中 systemd 为 PID 1，本写作环境未实机验证。

## 77.11 systemd timer 的两份 unit

![timer与service配对关系](images/ch77-03-timer关系.png)

*图 77-3　同名 timer 到时激活 service，任务内容不写在 timer 里*

系统级 unit 通常放 `/etc/systemd/system/`。先建 service：

```ini
# /etc/systemd/system/heartbeat.service
[Unit]
Description=Write a heartbeat record

[Service]
Type=oneshot
User=zhang
ExecStart=/home/zhang/bin/heartbeat.sh
```

再建 timer：

```ini
# /etc/systemd/system/heartbeat.timer
[Unit]
Description=Run heartbeat every five minutes

[Timer]
OnCalendar=*:0/5
Persistent=true
RandomizedDelaySec=30s
Unit=heartbeat.service

[Install]
WantedBy=timers.target
```

关键项：

- `Type=oneshot`：执行一次并退出。
- `User=zhang`：用普通用户运行，减少权限。
- `ExecStart=`：必须使用绝对路径；它不是 shell 命令行，`>`、`|`、`&&` 不会自动按 shell 解释。
- `OnCalendar=*:0/5`：每小时从第 0 分钟起每 5 分钟。
- `Persistent=true`：关机期间错过一次日历任务时，开机后补跑一次；不会补跑每一个错过时刻。
- `RandomizedDelaySec=30s`：在窗口内随机延迟，避免许多机器同时执行。
- `Unit=`：指定激活哪个 service；同名时可省略，但写出更清楚。

## 77.12 验证日历表达式

无需启动 systemd 即可预览：

```bash
systemd-analyze calendar 'Mon..Fri *-*-* 02:30:00'
```

本章实测输出：

```text
  Original form: Mon..Fri *-*-* 02:30:00
Normalized form: Mon..Fri *-*-* 02:30:00
    Next elapse: Mon 2027-01-04 02:30:00 UTC
       From now: 2 days left
```

输出中的具体日期取决于运行时刻。重点看：

- `Normalized form` 是否是预期计划。
- `Next elapse` 是否是预期下一次。
- 时区是否正确。

用 `--iterations=5` 看多次：

```bash
systemd-analyze calendar --iterations=5 'Mon..Fri *-*-* 02:30:00'
```

## 77.13 静态检查 unit

```bash
sudo systemd-analyze verify \
  /etc/systemd/system/heartbeat.service \
  /etc/systemd/system/heartbeat.timer
```

成功通常没有输出，退出码为 0。检查退出码：

```bash
echo $?
```

```text
0
```

静态检查能发现未知指令、格式和部分依赖问题，不能证明脚本权限、业务结果或到点触发正确。

## 77.14 安装、启动和查看 timer

以下步骤需要真实 WSL systemd，均为 ⚠ 未实机验证：

```bash
sudo systemctl daemon-reload
sudo systemctl enable --now heartbeat.timer
systemctl status heartbeat.timer --no-pager
systemctl list-timers --all
```

- `daemon-reload`：让 PID 1 重新读取 unit 文件。
- `enable`：建立开机启用链接。
- `--now`：同时立即启动 timer。
- `list-timers --all`：显示下次、上次触发和对应 service。

不要误用 `enable --now heartbeat.service`。oneshot service 会立即运行，但不会建立计划；应该启用 `.timer`。

**看到什么算做对**：timer 是 `active (waiting)`，`NEXT` 有未来时间，`UNIT` 指向 `heartbeat.timer`。

## 77.15 不等到点，先手工测试 service

```bash
sudo systemctl start heartbeat.service
systemctl status heartbeat.service --no-pager
sudo journalctl -u heartbeat.service -n 20 --no-pager
tail -n 1 /home/zhang/var/log/heartbeat.log
```

oneshot 执行成功后可能显示 `inactive (dead)`，这不代表失败。看 `Result: success`、退出码、journal 和产物。

如果要立即测试 timer 到 service 的关系，可临时把测试 timer 写为 `OnActiveSec=30s`，验证后再恢复正式计划。不要为了测试修改系统时钟。

## 77.16 单调时间 timer

除了日历时间，还可相对某个事件计时：

```ini
[Timer]
OnBootSec=10min
OnUnitActiveSec=1h
```

- `OnBootSec=10min`：开机 10 分钟后。
- `OnUnitActiveSec=1h`：该 unit 上次激活后一小时。

单调计时不受手工修改墙上时钟的同样影响。是否在休眠期间计时要看选项和平台行为；WSL 的关闭、挂起与真实服务器不同，应在目标环境验证。

## 77.17 防止任务重叠

如果任务每 5 分钟启动一次，却运行 8 分钟，多个实例可能同时改同一文件。

cron 可用 `flock`：

```cron
*/5 * * * * /usr/bin/flock -n /tmp/heartbeat.lock /home/zhang/bin/heartbeat.sh
```

- `-n`：锁已被占用时立即失败，不等待。
- 锁文件放 `/run/user/UID/` 或应用专用运行目录更合适；`/tmp` 仅用于练习。

systemd 对同一个 service 已激活时不会再并行启动第二份，但要确认 service 类型和脚本是否把工作偷偷放到后台。

## 77.18 删除和回滚

删除 cron 中某一行应使用 `crontab -e`，不要轻易 `crontab -r`。可恢复备份：

```bash
crontab ~/crontab.before
```

删除 timer（⚠ 未实机验证）：

```bash
sudo systemctl disable --now heartbeat.timer
sudo rm /etc/systemd/system/heartbeat.timer \
        /etc/systemd/system/heartbeat.service
sudo systemctl daemon-reload
sudo systemctl reset-failed heartbeat.service
```

`rm` 是不可逆动作，先核对两个准确路径。这里只删除本章自己创建的文件。

## 77.19 验证闭环

![定时任务验证闭环](images/ch77-04-验证闭环.png)

*图 77-4　配置存在不等于任务成功，必须核对产物和日志*

固定步骤：

1. 用目标用户手工执行完整命令。
2. 检查脚本语法和可执行权限。
3. 预览时间表达式。
4. 安装计划并检查调度器状态。
5. 手工触发 service 或等待一次短测试窗口。
6. 查退出码、日志和业务产物。
7. 恢复正式周期，再看下一次触发时间。

---

## ⚠ 常见问题

### 问题 1：终端里成功，cron 里失败

**现象**：手工运行脚本有结果，到点却没有文件或报 `command not found`。

**原因**：cron 的 PATH、HOME、当前目录和交互式 shell 不同，也不会读取 `.bashrc` 别名。

**处理步骤**：把命令和输入改为绝对路径；在 crontab 明确 PATH；用 `env -i` 模拟精简环境；记录标准错误；以相同用户手工运行。

**怎样算处理好**：精简环境手工执行成功，下一次调度产生预期产物，日志无路径错误。

**怎样预防**：脚本不依赖别名和当前目录；配置入口短小；每个任务保留错误日志。

### 问题 2：cron 时间写错，执行次数远超预期

**现象**：任务每分钟执行，或每周一和每月 1 日都执行。

**原因**：字段位置错误，或同时限制“日”和“星期”时误以为两者是 AND。

**处理步骤**：逐列标注五字段；把任务暂时改为只写日志；只限制日或星期之一；观察两个预期时点后恢复业务命令。

**怎样算处理好**：实际执行时刻和列出的计划一致，没有额外触发。

**怎样预防**：提交配置前人工翻译为一句话；复杂日历改用 timer 并预览多次 elapse。

### 问题 3：timer 已 enable，但任务没有执行

**现象**：`is-enabled` 显示 enabled，业务文件却没更新。

**原因**：enabled 只表示开机拉起关系；timer 可能没启动，service 失败，或下一次时间不符合预期。

**处理步骤**：查 `status timer`、`list-timers --all`；手工 `start service`；查 service journal；核对用户、路径和权限；用 calendar 预览。

**怎样算处理好**：timer 为 `active (waiting)`，service 手工成功，下一次到点后 journal 和产物同时更新。

**怎样预防**：部署验收同时记录 enable、active、NEXT、service 退出码和产物。

### 问题 4：在 ExecStart 中直接写管道和重定向

**现象**：`>` 被当成普通参数，或 `|` 后的命令没有执行。

**原因**：systemd 默认不通过 shell 解释 `ExecStart=`。

**处理步骤**：优先把组合逻辑写入独立脚本；给脚本执行权限；ExecStart 只调用绝对路径；静态验证并手工启动 service。

**怎样算处理好**：unit 验证通过，service 退出码为 0，输出按设计写入 journal 或文件。

**怎样预防**：不要把 unit 当 shell；复杂逻辑集中到经过 `bash -n` 和 ShellCheck 检查的脚本。

### 问题 5：任务重叠导致文件损坏或资源暴涨

**现象**：同一脚本有多个进程，备份文件互相覆盖，CPU 或磁盘突然升高。

**原因**：执行时间超过调度间隔，没有互斥锁，也没有原子输出设计。

**处理步骤**：用 `pgrep` 和日志确认重叠；暂停 timer/注释 cron；正常结束多余实例；加入 `flock -n` 或改用单实例 service；用临时文件完成后原子改名。

**怎样算处理好**：任意时刻只有一个实例，重复触发会明确跳过，产物校验通过。

**怎样预防**：上线前测最长运行时间；调度间隔留余量；任务设计成可重复执行且可安全中断。

---

## 🎯 动手练习

### 练习 1：写并检查 cron 计划

创建只向家目录日志追加时间的 `heartbeat.sh`，手工运行，再写一个每 10 分钟执行的用户 crontab。不要等待真实触发。

**验收标准**：脚本有 shebang 和执行权限；使用绝对路径或 HOME；`crontab -n` 退出码为 0；能解释五个字段；保留错误输出。

### 练习 2：设计并静态验证 timer

为同一脚本写 `heartbeat.service` 和 `heartbeat.timer` 草稿，计划为工作日 02:30。使用 `systemd-analyze calendar` 预览五次，并说明 `Persistent=true` 的作用。

**验收标准**：timer 和 service 分工正确；ExecStart 是绝对路径；日历预览符合工作日；不声称在本环境完成真实 systemd 触发。

## 📌 一句话总结

可靠的定时任务要先证明命令能以目标身份运行，再验证时间、调度状态、日志和产物；cron 适合简单计划，systemd timer 适合需要依赖、补跑和统一状态管理的任务。

## 参考资料

- [Ubuntu cron package](https://packages.ubuntu.com/resolute/cron)
- [crontab(5)](https://manpages.ubuntu.com/manpages/resolute/en/man5/crontab.5.html)
- [systemd.timer(5)](https://manpages.ubuntu.com/manpages/resolute/en/man5/systemd.timer.5.html)
- [systemd.time(7)](https://manpages.ubuntu.com/manpages/resolute/en/man7/systemd.time.7.html)

## 下一章

第 78 章安装 Nginx，发布一个静态网站，并从 Ubuntu 和 Windows 两端逐层验收。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->



































## 参考答案

### 练习 1

```bash
mkdir -p ~/bin ~/var/log
cat > ~/bin/heartbeat.sh <<'EOF'
#!/bin/bash
set -eu
printf '%s heartbeat ok\n' "$(date --iso-8601=seconds)" >> "$HOME/var/log/heartbeat.log"
EOF
chmod +x ~/bin/heartbeat.sh
~/bin/heartbeat.sh
cat > /tmp/heartbeat.cron <<EOF
SHELL=/bin/bash
PATH=/usr/local/bin:/usr/bin:/bin
*/10 * * * * $HOME/bin/heartbeat.sh >> $HOME/var/log/heartbeat-cron.log 2>&1
EOF
crontab -n /tmp/heartbeat.cron
```

这里只做语法检查，不覆盖现有 crontab。五列依次表示每逢 0、10、20、30、40、50 分钟，任意小时、日、月和星期。

### 练习 2

`heartbeat.service`：

```ini
[Unit]
Description=Write heartbeat

[Service]
Type=oneshot
User=zhang
ExecStart=/home/zhang/bin/heartbeat.sh
```

`heartbeat.timer`：

```ini
[Unit]
Description=Run heartbeat on weekday mornings

[Timer]
OnCalendar=Mon..Fri *-*-* 02:30:00
Persistent=true
Unit=heartbeat.service

[Install]
WantedBy=timers.target
```

预览：

```bash
systemd-analyze calendar --iterations=5 \
  'Mon..Fri *-*-* 02:30:00'
```

`Persistent=true` 会在机器恢复后补一次关机期间错过的日历触发，但不会把每个错过时刻全部重放。本环境未以 systemd 为 PID 1，真实触发为 ⚠ 未实机验证。
