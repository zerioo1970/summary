# 附录 C 日常巡检清单

第 8-2 章的健康检查每 5 分钟自动查磁盘、内存、服务和网站，有问题会发告警。巡检是在这之外，**人定期看一看自动检查发现不了的事**：备份是不是真的能用、有没有人在试密码、磁盘是不是在慢慢涨、告警通道本身还通不通。

每一项都写了命令和"正常应该是什么样"，看到不一样的，就去括号里的那一章找原因。以 `ubuntu` 用户 `ssh web01` 登录后执行。

---

## C.1 每天（5 分钟）

| # | 检查什么 | 命令 | 正常的样子 | 章 |
|---|---|---|---|---|
| 1 | 有没有告警 | 看企业微信告警群 | 没有新的【告警】，或者每条【告警】后面都有【恢复】 | 8-2 |
| 2 | 健康检查还在跑 | `systemctl list-timers health-check.timer --no-pager` | `LAST` 是 5 分钟以内 | 8-2 |
| 3 | 昨晚备份成功 | `journalctl -t server-backup --since yesterday --no-pager` | 有"备份完成"，没有失败 | 9-1 |
| 4 | 有没有失败的服务 | `systemctl --failed` | `0 loaded units listed.` | 4-1 |
| 5 | 有没有新的错误日志 | `journalctl -b -p err --since yesterday --no-pager` | 只有已知可以忽略的几条 | 8-1 |
| 6 | 负载和内存 | `uptime`、`free -h` | 负载低于 CPU 核数（`nproc`），`available` 充足 | 5-2 |
| 7 | 磁盘 | `df -h -x tmpfs` | 所有分区低于 80% | 7-2 |

## C.2 每周（15 分钟）

| # | 检查什么 | 命令 | 正常的样子 | 章 |
|---|---|---|---|---|
| 1 | 更新和重启 | `apt list --upgradable`、`ls /var/run/reboot-required` | 没有积压的安全更新；需要重启的找时间重启 | 3-4、3-5 |
| 2 | 自动更新有没有出错 | `sudo tail -20 /var/log/unattended-upgrades/unattended-upgrades.log` | 没有 `ERROR`（自动更新执行过一次之后才有这个文件） | 3-5 |
| 3 | 有没有人在试密码 | `sudo fail2ban-client status sshd` | `Currently banned` 有几个是正常的；突然很多要留意 | 6-4 |
| 4 | 谁登录过、谁用过 sudo | `journalctl -u ssh --since "7 days ago" --no-pager \| grep Accepted`、`journalctl -t sudo --since "7 days ago" --no-pager \| grep COMMAND` | 都是你认识的人和操作 | 3-1、8-1 |
| 5 | 磁盘增长 | `sudo du -xh --max-depth=1 /var \| sort -h`，和上周记下的比 | 没有哪个目录一周涨了几个 G | 7-2 |
| 6 | 日志大小 | `journalctl --disk-usage`、`sudo du -sh /var/log` | 在你设的上限以内 | 8-1 |
| 7 | 过去一周的负载 | `sar -q`（可加 `-f /var/log/sysstat/sa日期`） | 没有长时间的高峰 | 5-6 |
| 8 | 告警通道还通 | 停一下不重要的服务或在 `/etc/health-check.conf` 里临时调低阈值，手动执行 `sudo /usr/local/bin/health-check.sh` | 群里收到告警和恢复 | 8-2 |
| 9 | 防火墙规则没被改 | `sudo ufw status numbered` | 和你记录的一样 | 6-3 |

## C.3 每月（30–60 分钟）

| # | 检查什么 | 怎么做 | 正常的样子 | 章 |
|---|---|---|---|---|
| 1 | **恢复演练** | 从 `backup01` 取最近一份备份，`sha256sum -c`，解压到临时目录，和线上的网站 `diff -r` | 校验 `OK`，内容一致 | 9-1 |
| 2 | 备份服务器空间 | `ssh backup01 df -h /backup` | 低于 80% | 9-1 |
| 3 | 硬盘健康（物理机） | `sudo smartctl -H /dev/sda` | `PASSED` | 7-7 |
| 4 | 用户清理 | `awk -F: '$3>=1000 {print $1}' /etc/passwd`、`getent group sudo webadmin` | 离职的人已经锁定或删除 | 3-1 |
| 5 | 公钥清理 | `cat ~/.ssh/authorized_keys`（每个能登录的用户都看） | 没有不认识的、已经不用的电脑的公钥 | 1-3 |
| 6 | sudo 规则 | `sudo ls -l /etc/sudoers.d/`、`sudo visudo -c` | 都是你加的，`parsed OK` | 3-2 |
| 7 | 网站证书、域名到期时间（如果有） | 看域名服务商、证书的到期日 | 还有一个月以上 | — |
| 8 | 跑一遍上线检查清单 | `sudo golive-check.sh 你的域名` | 全部 ✅ | 9-3 |
| 9 | 清理旧快照 | VMware → 虚拟机 → 快照管理器 | 只留最近的几个；快照越多越慢，也占存储 | 7-5 |

## C.4 每次改动之后

不定期，但每次都要做：

| 改了什么 | 改完做什么 | 章 |
|---|---|---|
| 任何配置文件 | 用附录 A.12 的命令检查；在运维记录里写一句"什么时间、改了什么、为什么" | 附录 A |
| ssh、sudo、防火墙、网络 | 保留旧窗口，新开窗口确认能登录、能 sudo | 9-2 |
| fstab、磁盘 | `sudo findmnt --verify`、`sudo mount -a`，找时间重启验证一次 | 7-3、9-2 |
| 发布网站 | `--dry-run` 看要删的文件；发布后浏览器打开看 | 9-3 |
| 大的变更（升级、扩容） | 先拍快照，确认没问题后删掉快照 | 7-5 |

## C.5 把每天的几项做成一条命令

每天的 2–7 项可以写成一个小脚本，每天早上执行一次：

```bash
ubuntu@web01:~$ nano ~/bin/daily.sh
```

```bash
#!/bin/bash
# ~/bin/daily.sh：每天早上看一眼
echo "== 定时器";  systemctl list-timers health-check.timer server-backup.timer --no-pager | head -3
echo "== 昨晚备份"; journalctl -t server-backup --since yesterday --no-pager | tail -2
echo "== 失败的服务"; systemctl --failed --no-pager --no-legend
echo "== 昨天以来的错误"; journalctl -b -p err --since yesterday --no-pager | tail -5
echo "== 负载和内存"; uptime; free -h | head -2
echo "== 磁盘"; df -h -x tmpfs -x devtmpfs -x squashfs
```

```bash
ubuntu@web01:~$ chmod +x ~/bin/daily.sh
ubuntu@web01:~$ daily.sh
== 定时器
NEXT                        LEFT LAST                        PASSED UNIT                ACTIVATES
Fri 2026-12-11 18:05:00 CST   1s -                                - health-check.timer  health-check.service
Sat 2026-12-12 02:37:35 CST   8h Fri 2026-12-11 16:57:55 CST      - server-backup.timer server-backup.service
== 昨晚备份
Dec 11 17:48:02 web01 server-backup[1070]: 开始备份到 /var/backups/server/20261211-174802
Dec 11 17:48:14 web01 server-backup[1167]: 备份完成：20261211-174802，大小 864K，已复制到 ubuntu@backup01:/backup/web01
== 失败的服务
== 昨天以来的错误
Dec 11 18:04:46 web01 chronyd[701]: Could not connect to [2620:2d:4000:1::3123]:4460 (2.ntp.ubuntu.com) : Network is unreachable
……
== 负载和内存
 18:04:58 up 0 min,  0 users,  load average: 6.11, 1.61, 0.54
               total        used        free      shared  buff/cache   available
Mem:           1.9Gi       353Mi       1.4Gi       4.7Mi       313Mi       1.6Gi
== 磁盘
Filesystem      Size  Used Avail Use% Mounted on
/dev/root        11G  3.2G  7.4G  30% /
/dev/sda13      989M   54M  868M   6% /boot
/dev/sda15      105M  6.3M   99M   7% /boot/efi
/dev/sdb1        15G  2.5M   14G   1% /data
```

（实测，省略了两行同样的 chronyd 错误。测试机刚开机不到 1 分钟，所以负载偏高、健康检查定时器的 `LAST` 还是 `-`。）读法：

- "失败的服务"下面是空的：没有失败的服务。
- 错误只有 chronyd 连不上 IPv6 的时间服务器，测试机没有 IPv6，可以忽略（第 8-1 章）。记住这类"已知可以忽略"的错误，以后出现新的才需要处理。
- `~/bin` 在 PATH 里，所以直接写 `daily.sh` 就能执行（第 2-6 章）。`ubuntu` 在 `adm` 组里，不用 sudo 就能看这些日志（第 8-1 章）。`ubuntu` 在 `adm` 组里，不用 sudo 就能看这些日志（第 8-1 章）。

---

## 和 Windows Server 的对照

| 巡检项 | Windows Server | Ubuntu Server |
|---|---|---|
| 系统错误 | 事件查看器 → 系统 → 筛选"错误" | `journalctl -b -p err` |
| 失败的服务 | 服务管理器按"状态"排序 | `systemctl --failed` |
| 更新 | Windows Update 历史 | `apt list --upgradable`、unattended-upgrades 日志 |
| 登录记录 | 安全日志事件 4624/4625 | `journalctl -u ssh`、`/var/log/auth.log`、`fail2ban-client status` |
| 磁盘 | 资源管理器、TreeSize | `df -h`、`du`、`ncdu` |
| 性能历史 | 性能监视器的数据收集器 | `sar` |
| 备份 | Windows Server Backup 的报告 | `journalctl -t server-backup` + 每月恢复演练 |
