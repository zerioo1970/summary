# 附录 B 重要配置文件和目录一览

Linux 的配置几乎都是 `/etc` 下的文本文件，改之前先备份（`sudo cp 文件 文件.bak`），改完先用附录 A.12 的命令检查。很多软件支持一个 `.d` 目录（例如 `sshd_config.d/`、`sudoers.d/`、`jail.d/`、`journald.conf.d/`）：**自己的改动写进 `.d` 目录里的新文件，不要直接改主文件**，升级时主文件可能被覆盖，而且以后一眼就能看出你改了什么。

---

## B.1 目录结构

| 目录 | 放什么 | Windows 里相当于 | 章 |
|---|---|---|---|
| `/etc` | 系统和软件的配置 | 注册表 + `Program Files` 里的配置文件 | 2-2 |
| `/home/用户名` | 用户的家目录 | `C:\Users\用户名` | 2-2 |
| `/root` | root 的家目录 | Administrator 的用户目录 | 2-2 |
| `/srv/www` | 本书放网站的地方（第 7-3 章起指向 `/data/www`） | `C:\inetpub\wwwroot` | 3-3、7-3 |
| `/var/www/html` | nginx 默认网站 | `C:\inetpub\wwwroot` | 4-1 |
| `/var/log` | 日志 | `C:\Windows\System32\winevt\Logs`、`C:\inetpub\logs` | 8-1 |
| `/var/backups` | 本书放本机备份的地方 | | 4-3、9-1 |
| `/var/lib` | 软件的数据（数据库、状态文件） | `C:\ProgramData` | 8-2 |
| `/usr/bin`、`/usr/sbin` | 系统自带的程序 | `C:\Windows\System32` | 2-6 |
| `/usr/local/bin` | 自己写的脚本、自己装的程序 | | 4-3、8-2 |
| `/opt` | 自己部署的应用 | `C:\Program Files` | 4-2 |
| `/tmp` | 临时文件，重启会清空 | `%TEMP%` | 2-2 |
| `/data` | 本书的数据盘挂载点 | `D:\` | 7-3 |
| `/proc` | 内核提供的进程和系统信息（不是真文件） | 任务管理器 | 5-1 |
| `/run` | 运行中的临时信息（pid 文件等），重启清空 | | 5-3 |

## B.2 系统

| 文件 | 作用 | 章 |
|---|---|---|
| `/etc/hostname` | 主机名（用 `hostnamectl set-hostname` 改） | 1-2 |
| `/etc/hosts` | 本机的"主机名 → IP"对照 | 1-2、6-1 |
| `/etc/fstab` | 开机挂载哪些分区，数据盘加 `nofail` | 7-3、9-2 |
| `/etc/netplan/50-cloud-init.yaml` | 网络配置（IP、网关、DNS），权限 600 | 6-1 |
| `/etc/resolv.conf` | DNS（由 systemd-resolved 管理，不要手动改） | 6-1 |
| `/etc/environment` | 全系统的环境变量 | 2-6 |
| `/etc/sysctl.d/99-swappiness.conf` | 内核参数（本书设了 `vm.swappiness`） | 7-6 |
| `/swapfile` | swap 文件 | 7-6 |
| `/var/run/reboot-required` | 存在就说明需要重启 | 3-5 |

## B.3 用户和权限

| 文件 | 作用 | 章 |
|---|---|---|
| `/etc/passwd` | 用户列表 | 3-1 |
| `/etc/shadow` | 密码哈希，只有 root 能读 | 3-1 |
| `/etc/group` | 组和组成员 | 3-1 |
| `/etc/sudoers` | sudo 主配置（只用 `visudo` 改） | 3-2、9-2 |
| `/etc/sudoers.d/` | 自己加的 sudo 规则，权限 440，文件名不带 `.` | 3-2 |
| `~/.bashrc` | 每个用户的别名、环境变量 | 2-6 |

## B.4 ssh

| 文件 | 作用 | 章 |
|---|---|---|
| `/etc/ssh/sshd_config` | ssh 服务主配置 | 1-3 |
| `/etc/ssh/sshd_config.d/` | 自己的设置；**同一选项只认第一次出现的值**，安全设置用 `10-` 开头的文件名 | 1-3、9-3 |
| `~/.ssh/authorized_keys` | 允许登录的公钥，权限 600，`.ssh` 700 | 1-3、9-2 |
| `~/.ssh/known_hosts` | 连过的服务器的指纹 | 1-2、9-1 |
| `C:\Users\你\.ssh\config` | Windows 上的 ssh 别名（`web01`） | 1-3 |
| `/root/.ssh/backup_ed25519` | 本书备份脚本用的专用密钥 | 9-1 |

## B.5 软件和更新

| 文件 | 作用 | 章 |
|---|---|---|
| `/etc/apt/sources.list.d/` | 软件源 | 3-4 |
| `/etc/apt/apt.conf.d/20auto-upgrades` | 是否每天自动更新 | 3-5 |
| `/etc/apt/apt.conf.d/50unattended-upgrades` | 自动更新装哪些、要不要自动重启（自己的改动另建文件） | 3-5 |
| `/var/log/apt/history.log` | 装过、升级过什么（本书没有展开，用 `less` 看） | — |
| `/var/log/unattended-upgrades/` | 自动更新的日志 | 3-5 |

## B.6 服务和定时任务

| 文件 | 作用 | 章 |
|---|---|---|
| `/usr/lib/systemd/system/` | 软件自带的 unit 文件（不要改） | 4-1 |
| `/etc/systemd/system/` | 自己写的 unit 文件 | 4-2 |
| `/etc/systemd/system/服务名.service.d/` | 改软件自带服务的部分设置（override） | 4-2、5-5 |
| `/etc/systemd/system/*.timer` | 定时器 | 4-3 |
| `/etc/cron.daily/` 等 | 每天、每周执行的脚本 | 4-3 |
| `/var/spool/cron/crontabs/` | 每个用户的 crontab（用 `crontab -e` 改） | 4-3 |

本书写过的服务和定时器：

| 文件 | 作用 | 章 |
|---|---|---|
| `/etc/systemd/system/shopapp.service`、`/etc/shopapp.env` | 示例程序做成服务 | 4-2 |
| `/etc/systemd/system/site-backup.service`、`.timer` | 第一个备份定时器（第 9-1 章之后可停用） | 4-3 |
| `/etc/systemd/system/health-check.service`、`.timer`，`/usr/local/bin/health-check.sh`，`/etc/health-check.conf` | 健康检查，每 5 分钟 | 8-2 |
| `/etc/systemd/system/server-backup.service`、`.timer`，`/usr/local/bin/server-backup.sh` | 每天备份到本机和 backup01 | 9-1 |
| `/usr/local/bin/golive-check.sh` | 上线检查清单 | 9-3 |

## B.7 nginx

| 文件 | 作用 | 章 |
|---|---|---|
| `/etc/nginx/nginx.conf` | 主配置 | 4-1 |
| `/etc/nginx/sites-available/` | 每个网站一个配置文件 | 9-3 |
| `/etc/nginx/sites-enabled/` | 指向上面的软链接，只有这里的生效 | 9-3 |
| `/var/log/nginx/access.log`、`error.log` | 访问日志、错误日志 | 8-1 |
| `/etc/logrotate.d/nginx` | nginx 日志每天切割，保留 14 份 | 8-1 |

## B.8 防火墙和安全

| 文件 | 作用 | 章 |
|---|---|---|
| `/etc/default/ufw` | ufw 默认策略 | 6-3 |
| `/etc/ufw/user.rules` | 你加的规则（用 `ufw` 命令改，不要手动改） | 6-3 |
| `/etc/fail2ban/jail.local`、`/etc/fail2ban/jail.d/` | fail2ban 的自定义设置（不要改 `jail.conf`） | 6-4 |
| `/var/log/fail2ban.log` | 封了谁、解封了谁 | 6-4 |

## B.9 日志

| 文件 | 作用 | 章 |
|---|---|---|
| `/var/log/journal/` | journald 的日志（二进制，用 `journalctl` 看） | 8-1 |
| `/etc/systemd/journald.conf.d/` | journald 的大小上限等设置 | 8-1 |
| `/var/log/syslog` | 系统综合日志（需要 rsyslog） | 8-1 |
| `/var/log/auth.log` | 登录和 sudo 记录 | 6-4、8-1 |
| `/var/log/kern.log` | 内核消息 | 8-1 |
| `/etc/logrotate.conf`、`/etc/logrotate.d/` | 日志切割设置 | 8-1 |
| `/var/lib/logrotate/status` | 每个日志上次切割的时间 | 8-1 |
| `/var/log/sysstat/` | sar 的历史数据 | 5-6 |
