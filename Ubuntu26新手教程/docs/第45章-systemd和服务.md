# 第 45 章 systemd 和服务：用 systemctl 管理长期程序

> 所属部分：第八部分 进程管理和服务　·　预计用时：50 分钟（阅读 25 分钟 + 动手 25 分钟）

## 这一章学什么

网站、数据库、SSH 等程序要长期运行。它们需要开机启动、崩溃后处理、按正确顺序停止，并把状态交给管理员查看。Ubuntu 用 systemd 统一完成这些工作；`systemctl` 是你向 systemd 下命令的工具。

这一章讲：

- systemd、unit、service 和 PID 1 的关系。
- `start`、`stop`、`restart`、`reload`、`enable`、`disable` 的区别。
- 怎样看懂 `systemctl status`，以及失败时先查什么。
- WSL 里的 systemd 和时间同步服务。

学完后，你能查看和管理现有服务。第 46 章再写自己的 `.service` 文件和资源限制。

## 开始之前

- 第 37 章讲过 PID 1；第 41 章讲 TERM；第 44 章强调处理服务时不要直接 kill。
- 先确认 WSL 使用 systemd：

```bash
zhang@ZHANG-PC:~$ ps -p 1 -o pid,comm,args
    PID COMMAND         COMMAND
      1 systemd         /sbin/init
```

如果 COMMAND 不是 systemd，先看本章 45.7 节。

> 实测说明：Ubuntu 26.04.1 官方 WSL 根文件系统带 systemd 259（259.5-0ubuntu3.4），`/etc/wsl.conf` 已含 `[boot] systemd=true`。写作容器没有以 systemd 启动 PID 1，实时 `start/stop/status` 会报 “System has not been booted with systemd as init system”。因此版本、unit 文件、`list-unit-files` 和 `systemctl cat` 已实测；需要正在运行的 systemd 的输出均标“⚠ 未实机验证”，不冒充实测。

---

## 45.1 systemd 为什么存在

### 原理

**服务（service）是长期在后台提供功能的程序。systemd 是 Ubuntu 的服务管理器，也是正常 WSL 实例里的 PID 1。** 它读取 unit 文件，按依赖关系启动程序，记录状态，并在关机时按顺序停止。

![systemd 位于 PID 1：读取 unit 文件，启动和监督 cron、ssh、nginx 等服务；管理员通过 systemctl 发命令](images/ch45-01-systemd关系.png)

*图 45-1　systemd、systemctl、unit 和服务进程的关系*

`nohup 命令 &` 只让命令脱离终端，不会自动提供：

- 统一的开机启动和停止顺序；
- 明确的运行状态和失败原因；
- 崩溃自动重启、资源限制；
- 集中的 journal 日志。

因此临时任务可用后台作业，长期程序应做成服务。

### unit 不只有 service

systemd 管理的对象统称 **unit（单元）**。常见后缀：

| 后缀 | 用途 |
|---|---|
| `.service` | 一个服务进程，本章重点 |
| `.socket` | 套接字，连接到来时可启动服务 |
| `.timer` | 定时触发任务（第 77 章） |
| `.mount` | 挂载点 |
| `.target` | 把一组 unit 组织成启动目标 |

说 `cron` 时，systemctl 通常会补成 `cron.service`，初学时写全名更清楚。

---

## 45.2 先查看，不急着操作

### 执行步骤

#### 第 1 步　看版本和系统状态

```bash
zhang@ZHANG-PC:~$ systemctl --version | head -n 1
systemd 259 (259.5-0ubuntu3.4)
zhang@ZHANG-PC:~$ systemctl is-system-running
running
```

第二条输出 `running` 表示系统完成启动且没有失败 unit；也可能是 `degraded`，表示至少一个 unit 失败。⚠ `running` 输出未实机验证；写作容器实测为 `offline`。

#### 第 2 步　列出当前服务和所有已安装服务

```bash
systemctl list-units --type=service --state=running
systemctl list-unit-files --type=service
```

- `list-units` 看已经载入内存的 unit，可按 running/failed 筛选。
- `list-unit-files` 看磁盘上安装了哪些 unit，以及是否启用。

已实测的文件清单开头：

```text
UNIT FILE                                    STATE    PRESET
apparmor.service                             enabled  enabled
apport-autoreport.service                    static   -
apport-coredump-hook@.service                static   -
apport-forward@.service                      static   -
```

`enabled` 是设置了开机启动；`static` 表示没有可单独 enable 的 `[Install]` 规则，通常由别的 unit 拉起。PRESET 是发行版建议的默认策略，不是当前运行状态。

#### 第 3 步　查看 unit 原文

```bash
zhang@ZHANG-PC:~$ systemctl cat cron.service | head -n 13
# /usr/lib/systemd/system/cron.service
[Unit]
Description=Regular background program processing daemon
Documentation=man:cron(8)
After=remote-fs.target nss-user-lookup.target

[Service]
EnvironmentFile=-/etc/default/cron
ExecStart=/usr/sbin/cron -f -P $EXTRA_OPTS
IgnoreSIGPIPE=false
KillMode=process
Restart=on-failure
```

`systemctl cat` 会同时显示软件包自带文件和管理员添加的覆盖配置，比直接猜路径可靠。各字段第 46 章细讲。

**看到什么算做对**：能看到 `ExecStart=/usr/sbin/cron ...`。

---

## 45.3 看懂 systemctl status

### 执行步骤

```bash
zhang@ZHANG-PC:~$ systemctl status cron.service --no-pager
● cron.service - Regular background program processing daemon
     Loaded: loaded (/usr/lib/systemd/system/cron.service; enabled; preset: enabled)
     Active: active (running) since Mon 2026-10-12 09:20:13 CST; 18min ago
 Invocation: 35c8...
   Main PID: 412 (cron)
      Tasks: 1 (limit: 18943)
     Memory: 1.4M (peak: 2.1M)
        CPU: 45ms
     CGroup: /system.slice/cron.service
             └─412 /usr/sbin/cron -f -P
```

⚠ 这段是根据 systemd 259 的字段格式整理的**示例输出，未在真实 WSL 实机验证**；PID、时间、Invocation 和资源数字一定不同。

![systemctl status 分区：Loaded 看文件与 enable，Active 看当前状态，Main PID 看主进程，资源行看 Tasks Memory CPU，底部看进程树和最近日志](images/ch45-02-status解读.png)

*图 45-2　status 输出先看 Loaded 和 Active*

| 行 | 要回答的问题 |
|---|---|
| `Loaded` | unit 文件从哪里加载？是否 enabled？ |
| `Active` | 现在是 running、inactive 还是 failed？从什么时候开始？ |
| `Main PID` | 主进程是谁？ |
| `Tasks/Memory/CPU` | 该服务整组进程用了多少资源？ |
| `CGroup` | systemd 把哪些进程归到这个服务？ |
| 底部日志 | 最近为什么启动或失败？完整日志第 47 章讲 |

`--no-pager` 让输出直接结束，不进入 less，适合复制和脚本。status 不存在的服务会返回非 0：

```bash
systemctl status nothere.service --no-pager
echo $?
```

判断脚本状态时更适合：

```bash
systemctl is-active --quiet cron.service; echo $?
systemctl is-enabled cron.service
```

`is-active --quiet` 不输出，运行时退出码 0；`is-enabled` 输出 enabled/disabled/static。

---

## 45.4 启动、停止、重启和重载

### 方法

```bash
sudo systemctl start cron.service
sudo systemctl stop cron.service
sudo systemctl restart cron.service
sudo systemctl reload cron.service
sudo systemctl reload-or-restart cron.service
```

![五个运行操作：start 启动，stop 正常停止，restart 停后再启，reload 进程不退出重读配置，reload-or-restart 优先重载否则重启](images/ch45-03-运行操作.png)

*图 45-3　运行操作的区别*

- `start`、`stop` 只影响**现在**，不改变下次开机策略。
- `restart` 会中断现有进程；连接是否断开由服务决定。
- `reload` 要求程序和 unit 支持重载；不支持会失败，不代表 systemctl 坏了。
- `reload-or-restart` 支持 reload 就重载，否则重启。

### 执行步骤

下面用 cron 演示。⚠ 写作容器没有运行 systemd，操作未实机验证；请在真实 WSL 执行。

```bash
zhang@ZHANG-PC:~$ sudo systemctl stop cron.service
zhang@ZHANG-PC:~$ systemctl is-active cron.service
inactive
zhang@ZHANG-PC:~$ sudo systemctl start cron.service
zhang@ZHANG-PC:~$ systemctl is-active cron.service
active
zhang@ZHANG-PC:~$ sudo systemctl restart cron.service
zhang@ZHANG-PC:~$ systemctl status cron.service --no-pager
```

多数成功的 systemctl 操作**没有输出**。要用 `is-active` 或 status 验证，不要把“没输出”理解成没执行。

### 正常停止比 kill 好在哪里

systemctl 知道服务的整组进程和停止规则，通常先发 TERM，等待 `TimeoutStopSec=`，必要时再处理剩余进程。直接 kill 一个 PID 可能漏掉子进程，服务还可能因为重启策略马上回来。

### 反例：把 daemon-reload 当服务 reload

- `systemctl reload nginx`：让 **nginx** 重读自己的配置。
- `systemctl daemon-reload`：让 **systemd** 重读 unit 文件。

修改 `/etc/nginx/nginx.conf` 不需要 daemon-reload；修改 `.service` 文件才需要。两者对象不同。

---

## 45.5 enable 是下次开机，start 是现在

### 原理

![运行状态和开机策略互相独立：active disabled 表示现在运行但下次不开机启动；inactive enabled 表示现在停止但下次会启动；enable --now 同时启用和启动](images/ch45-04-active和enabled.png)

*图 45-4　active 与 enabled 是两个维度*

```bash
sudo systemctl enable cron.service       # 下次开机启动，不保证现在启动
sudo systemctl disable cron.service      # 下次不开机启动，不保证现在停止
sudo systemctl enable --now cron.service # enable，并立即 start
sudo systemctl disable --now cron.service# disable，并立即 stop
```

`enable` 的机制通常是在 `/etc/systemd/system/某个.target.wants/` 建符号链接，让目标启动时拉起该服务。不要手工乱建链接，让 systemctl 按 unit 的 `[Install]` 规则处理。

检查两个维度：

```bash
systemctl is-active cron.service
systemctl is-enabled cron.service
```

**看到什么算做对**：`enable --now` 后分别输出 active、enabled（⚠ 未实机验证）。

---

## 45.6 服务失败时先做什么

![服务失败四步：status 看 Active 和最近日志，journalctl -u 看完整日志，systemctl cat 核对 unit，修复后 reset-failed 并重启验证](images/ch45-05-失败排查.png)

*图 45-5　服务启动失败的最短路径*

```bash
systemctl status 服务名 --no-pager
journalctl -u 服务名 -b --no-pager
systemctl cat 服务名
sudo systemctl restart 服务名
systemctl is-active 服务名
```

`-b` 只看本次启动的日志。修复后如果仍需清除 failed 记录：

```bash
sudo systemctl reset-failed 服务名
```

`reset-failed` 不会修复配置，也不会启动服务。先找原因，再清记录。日志命令第 47 章详细讲。

---

## 45.7 WSL 里的 systemd

Ubuntu 26.04.1 官方 WSL 根文件系统实测 `/etc/wsl.conf`：

```ini
[boot]
systemd=true

[user]
default=zhang
```

如果你改过文件导致 systemd 没启用，可恢复 `[boot] systemd=true`，然后在 **Windows PowerShell** 执行：

```powershell
PS C:\Users\zhang> wsl --shutdown
```

重新打开 Ubuntu 后再查 PID 1。⚠ Windows 端重启步骤未实机验证。

报错：

```text
System has not been booted with systemd as init system (PID 1). Can't operate.
Failed to connect to system scope bus via local transport: Host is down
```

说明当前环境的 PID 1 不是 systemd，或者系统总线不可用；反复 sudo systemctl 没用。

---

## 45.8 时间同步和 chrony

真实服务器时钟不准会让日志时间、TLS 证书和定时任务出问题。先看：

```bash
timedatectl status
systemctl status systemd-timesyncd.service --no-pager
```

WSL 的虚拟时钟主要由 Windows 和 WSL 平台维护，通常不需要另外装 chrony。真实 Ubuntu 服务器若组织要求使用 chrony：

```bash
sudo apt install chrony
sudo systemctl enable --now chrony.service
chronyc tracking
chronyc sources -v
```

`tracking` 看本机同步状态，`sources -v` 看时间源。不要同时让多个时间同步服务争着校时；安装 chrony 后检查 systemd-timesyncd 的状态。⚠ chrony 未安装，以上启用和同步输出未实机验证；这里只说明选择和检查方法，不展开时间服务器配置。

---

## ⚠ 常见问题

### 问题 1：systemctl 报系统不是以 systemd 启动

**现象**：出现 “System has not been booted with systemd as init system”。

**原因**：PID 1 不是 systemd；常见于容器、旧 WSL 或配置被关闭。

**处理步骤**：

1. `ps -p 1 -o pid,comm,args`。
2. WSL 检查 `/etc/wsl.conf` 的 `[boot] systemd=true`。
3. 在 PowerShell `wsl --shutdown` 后重新打开。

**怎样算处理好**：PID 1 是 systemd，`systemctl is-system-running` 不再是 offline。

**怎样预防**：不要照搬容器和完整 Ubuntu 的服务管理命令，先确认 PID 1。

### 问题 2：enable 后服务还是 inactive

**现象**：执行 enable 成功，status 仍显示 inactive。

**原因**：enable 只设置下次启动策略，没有 start。

**处理步骤**：

1. `sudo systemctl start 服务`。
2. 或一次使用 `sudo systemctl enable --now 服务`。
3. 分别检查 is-active 和 is-enabled。

**怎样算处理好**：需要当前运行时是 active，需要开机启动时是 enabled。

**怎样预防**：把“现在”和“下次开机”分开判断。

### 问题 3：修改 service 文件后 restart 没采用新内容

**现象**：改了 unit，重启后行为仍旧。

**原因**：systemd 还在使用内存中的旧 unit 定义。

**处理步骤**：

1. `sudo systemctl daemon-reload`。
2. `systemctl cat 服务` 确认新内容。
3. `sudo systemctl restart 服务`。

**怎样算处理好**：cat 显示新定义，status 的进程行为符合新配置。

**怎样预防**：每次改 unit 后固定执行 daemon-reload，再重启。

### 问题 4：reload 报 Job type reload is not applicable

**现象**：服务运行正常，但 reload 失败。

**原因**：unit 没定义 `ExecReload=`，程序不支持重载。

**处理步骤**：

1. `systemctl cat 服务` 查看是否有 ExecReload。
2. 可接受中断时使用 restart。
3. 不确定时用 reload-or-restart。

**怎样算处理好**：配置生效且服务状态 active。

**怎样预防**：改配置前先查服务文档和 unit 是否支持 reload。

### 问题 5：服务 stop 后又自己起来

**现象**：刚停止，马上又出现新 PID。

**原因**：可能有 `Restart=always`，也可能被 socket、timer 或另一个管理器拉起。

**处理步骤**：

1. `systemctl status 服务` 看所属 unit 和日志。
2. `systemctl cat 服务` 看 Restart。
3. `systemctl list-dependencies --reverse 服务` 看谁依赖它。

**怎样算处理好**：找到重新拉起者，并用对应 unit 的正确方式停止。

**怎样预防**：服务进程不要直接 kill，先查 systemd 的管理关系。

---

## 🎯 动手练习

### 练习 1：只读调查 cron 服务

1. 确认 systemd 版本和 PID 1。
2. 查看 cron.service 的 status、unit 原文、当前状态和开机策略。
3. 说出 ExecStart、Main PID、active 和 enabled 各表示什么。

**验收标准**：能找到 `/usr/sbin/cron` 的 ExecStart；能分别回答“现在运行吗”和“下次启动吗”。

### 练习 2：区分 start 和 enable

1. 停止 cron，确认 inactive，但不要 disable。
2. 启动 cron，确认 active。
3. 检查它是否 enabled；不要为了练习改变原来的开机策略。
4. 查看本次启动的最近 10 行日志。

**验收标准**：stop/start 只改变 active 状态，is-enabled 前后相同；最终 cron 恢复 active。

卡住了看文末参考答案。

---

## 📌 一句话总结

systemd 是 PID 1 和服务管理器，systemctl 用来查看和操作 unit；start/stop 管现在，enable/disable 管下次启动，restart 会中断而 reload 让支持的程序重读配置，改 unit 后要 daemon-reload；status 先看 Loaded、Active 和 Main PID，失败再查 journal。

## 参考资料

- [systemd(1) - Linux manual page](https://man7.org/linux/man-pages/man1/systemd.1.html)
- [systemctl(1) - Linux manual page](https://man7.org/linux/man-pages/man1/systemctl.1.html)
- [Microsoft: Use systemd to manage Linux services with WSL](https://learn.microsoft.com/windows/wsl/systemd)

## 下一章

第 46 章动手写一个自己的 `.service` 文件，逐项解释 Unit、Service、Install，并实测 Restart、MemoryMax、CPUQuota 和 ulimit 类限制。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

> 下面实时状态相关输出取决于你的 WSL，写作环境未实机验证。不要照抄 PID 和时间。

### 练习 1

```bash
zhang@ZHANG-PC:~$ ps -p 1 -o pid,comm,args
    PID COMMAND         COMMAND
      1 systemd         /sbin/init
zhang@ZHANG-PC:~$ systemctl --version | head -n 1
systemd 259 (259.5-0ubuntu3.4)
zhang@ZHANG-PC:~$ systemctl status cron.service --no-pager
zhang@ZHANG-PC:~$ systemctl cat cron.service
zhang@ZHANG-PC:~$ systemctl is-active cron.service
active
zhang@ZHANG-PC:~$ systemctl is-enabled cron.service
enabled
```

`ExecStart=/usr/sbin/cron -f -P $EXTRA_OPTS` 是启动命令；Main PID 是当前主进程；active 回答现在；enabled 回答启动策略。

### 练习 2

```bash
zhang@ZHANG-PC:~$ before=$(systemctl is-enabled cron.service); echo "$before"
enabled
zhang@ZHANG-PC:~$ sudo systemctl stop cron.service
zhang@ZHANG-PC:~$ systemctl is-active cron.service
inactive
zhang@ZHANG-PC:~$ systemctl is-enabled cron.service
enabled
zhang@ZHANG-PC:~$ sudo systemctl start cron.service
zhang@ZHANG-PC:~$ systemctl is-active cron.service
active
zhang@ZHANG-PC:~$ systemctl is-enabled cron.service
enabled
zhang@ZHANG-PC:~$ journalctl -u cron.service -b -n 10 --no-pager
```

如果练习开始时不是 enabled，前后都应保持原值；练习不要求改变开机策略。
