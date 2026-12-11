# 第 6-4 章 用 fail2ban 挡住暴力破解

## 这一章解决什么问题

服务器的 22 端口只要对外开放，几分钟之内就会有程序来猜密码：`root`、`admin`、`test`……一个地址一小时能试上千次。第 1-3 章已经关掉了密码登录、只允许密钥，猜是猜不中的，但这些尝试会塞满日志、占用资源，万一哪天密码登录被重新打开（比如 cloud-init 的配置被恢复），就有被猜中的风险。

**fail2ban** 盯着登录日志，发现某个地址短时间内失败太多次，就自动在防火墙里把它封掉一段时间。这一章安装并配置它保护 ssh，用一份模拟的攻击日志实测"失败 5 次 → 被封"的全过程，学会查看被封的地址、手动解封，以及把自己的地址加入白名单，免得把自己封在门外。

## 开始之前

- 前面你已经会了：防火墙和规则（第 6-3 章），`/var/log` 下的日志、`grep`、`uniq -c`（第 2-3、2-5 章），`systemctl`（第 4-1 章），密钥登录（第 1-3 章）。
- 需要的环境：`ssh web01` 登录服务器；**知道你自己 Windows 电脑的 IP**（PowerShell 里 `ipconfig`，下面假设是 `192.168.1.10`）。
- 本章的新概念有三个：**jail**（一组"盯哪个日志、失败几次、封多久"的设置）、**`jail.local` 覆盖文件**、**白名单 `ignoreip`**。

> **关于本章的实测**：测试环境里用脚本生成了一份模拟日志（`203.0.113.5` 连续 6 次密码错误，`192.168.1.10` 输错一次后成功），实际运行 fail2ban 读取它，封禁、查看、解封、白名单的输出都是实测的，防火墙里加的 nftables 规则也是实测的。和你的服务器有一处不同：**Ubuntu 上 fail2ban 默认从 systemd 的日志（journal）里读 ssh 记录**，测试环境没有 systemd，测试时改成了读 `/var/log/auth.log` 文件，所以 `status sshd` 里显示的是 `File list: /var/log/auth.log`，你的服务器上这一行不同（⚠ 未实机验证）。`systemctl` 的输出未实机验证。

---

## 6-4.1 fail2ban 是怎么工作的

![fail2ban 怎么工作](image/6-4-01-fail2ban怎么工作.png)

| 概念 | 意思 | 本章的值 |
|---|---|---|
| **filter**（过滤器） | 一组正则表达式，从日志里认出"登录失败"的行和其中的 IP | `filter.d/sshd.conf`，自带 |
| **jail**（监狱） | 把"用哪个过滤器、盯哪个日志、失败几次、封多久、用什么方式封"组合起来 | `[sshd]` |
| `findtime` | 统计多长时间内的失败次数 | 10 分钟 |
| `maxretry` | 失败几次就封 | 5 次 |
| `bantime` | 封多久 | 1 小时 |
| `ignoreip` | 白名单，永远不封 | 本机和你的电脑 |
| **banaction** | 怎么封 | `nftables`：在防火墙里加拒绝规则 |

### 先看看日志里的失败记录

模拟日志的最后几行（实测）：

```bash
ubuntu@web01:~$ sudo tail -4 /var/log/auth.log
2026-12-11T15:32:42.520576+08:00 web01 sshd-session[2305]: Failed password for invalid user oracle from 203.0.113.5 port 51204 ssh2
2026-12-11T15:32:47.520576+08:00 web01 sshd-session[2306]: Failed password for root from 203.0.113.5 port 51205 ssh2
2026-12-11T15:33:02.520576+08:00 web01 sshd-session[2401]: Failed password for ubuntu from 192.168.1.10 port 50001 ssh2
2026-12-11T15:33:07.520576+08:00 web01 sshd-session[2401]: Accepted password for ubuntu from 192.168.1.10 port 50001 ssh2
```

| 部分 | 意思 |
|---|---|
| `Failed password for invalid user oracle` | 用户名 `oracle` 根本不存在，还在试密码，一看就是扫描程序 |
| `Failed password for root` | 试 root 的密码 |
| `from 203.0.113.5 port 51204` | 来自哪个地址 |
| `Accepted password for ubuntu` | 登录成功 |

按地址统计失败次数（第 2-5 章的写法，实测）：

```bash
ubuntu@web01:~$ sudo grep 'Failed password' /var/log/auth.log | grep -oE 'from [0-9.]+' | sort | uniq -c
      1 from 192.168.1.10
      6 from 203.0.113.5
```

fail2ban 做的就是这件事，再加上"超过次数就封"。

> 你自己的服务器上，可以在 Windows 上故意用不存在的用户 `ssh nosuchuser@192.168.1.50` 试几次，再 `sudo grep 'nosuchuser' /var/log/auth.log` 看日志。关闭了密码登录时，日志里的失败记录不是 `Failed password`，而是 `Invalid user nosuchuser from …` 和 `Connection closed by invalid user …`，fail2ban 的过滤器同样能认出（⚠ 未实机验证）。

### 和 Windows 的对照

| | Windows Server | Ubuntu Server |
|---|---|---|
| 登录失败记在哪 | 事件查看器 → 安全日志，事件 ID 4625 | `/var/log/auth.log`、`journalctl -u ssh` |
| 失败多次后怎么办 | 本地安全策略"账户锁定阈值"：**锁定账户** | fail2ban：**封来源 IP**，账户不受影响 |
| 自动封 IP | 系统没有自带，要第三方工具或脚本 | fail2ban |

区别：Windows 的账户锁定会把**你自己**也锁在外面（攻击者故意输错几次就能让你登不进去）；fail2ban 只封攻击者的地址。

---

## 6-4.2 安装

```bash
ubuntu@web01:~$ sudo apt install fail2ban
```

（安装过程和第 3-4 章的格式相同。实测装的版本是 `1.1.0-9`。）装好后服务自动启动，并且**已经开启了 ssh 的保护**，原因在这个文件里：

```bash
ubuntu@web01:~$ cat /etc/fail2ban/jail.d/defaults-debian.conf
[DEFAULT]
banaction = nftables
banaction_allports = nftables[type=allports]

[sshd]
backend = systemd
journalmatch = _SYSTEMD_UNIT=ssh.service + _COMM=sshd
enabled = true
```

（实测。）

| 设置 | 意思 |
|---|---|
| `banaction = nftables` | 用 nftables（内核防火墙）封 IP。和 ufw 用的是同一套内核功能，两者可以同时使用 |
| `[sshd]` 下 `enabled = true` | 开启 ssh 的 jail |
| `backend = systemd` | 从 systemd 的日志读 ssh 记录，而不是读文件 |

查看服务状态：

```bash
ubuntu@web01:~$ systemctl status fail2ban
```

（⚠ 未实机验证。`Active:` 应为 `active (running)`。）

---

## 6-4.3 写自己的配置：jail.local

`/etc/fail2ban/jail.conf` 是软件包自带的完整配置，几百行，**不要改它**（升级时会被替换，第 3-5 章的道理一样）。在 `jail.local` 里只写要改的项，它会覆盖 `jail.conf` 里的同名设置。

### 步骤 1：看默认值

```bash
ubuntu@web01:~$ grep -n -E '^(bantime|findtime|maxretry)\s*=' /etc/fail2ban/jail.conf
103:bantime  = 10m
107:findtime  = 10m
110:maxretry = 5
```

（实测，节选。）默认 10 分钟内失败 5 次封 10 分钟。

### 步骤 2：写 jail.local

```bash
ubuntu@web01:~$ printf '[DEFAULT]\nbantime = 1h\nfindtime = 10m\nmaxretry = 5\nignoreip = 127.0.0.1/8 ::1 192.168.1.10\n\n[sshd]\nenabled = true\n' | sudo tee /etc/fail2ban/jail.local
[DEFAULT]
bantime = 1h
findtime = 10m
maxretry = 5
ignoreip = 127.0.0.1/8 ::1 192.168.1.10

[sshd]
enabled = true
```

（实测。）也可以 `sudo nano /etc/fail2ban/jail.local` 照着输入。

| 行 | 意思 |
|---|---|
| `[DEFAULT]` | 对所有 jail 都生效的默认值 |
| `bantime = 1h` | 封 1 小时。`10m` 是 10 分钟，`1d` 是 1 天 |
| `ignoreip = …` | **白名单**，空格分开。`127.0.0.1/8 ::1` 是本机，**`192.168.1.10` 换成你自己电脑的 IP**；公司有固定出口 IP 的，也写进来 |
| `[sshd]` 下 `enabled = true` | 确认开启 ssh 的 jail（defaults-debian.conf 已经开了，这里写上更清楚） |

### 步骤 3：检查配置，重新加载

```bash
ubuntu@web01:~$ sudo fail2ban-client -t
OK: configuration test is successful
```

（实测。）`-t` 检查配置，和 `nginx -t` 一样，**改完先检查**。

```bash
ubuntu@web01:~$ sudo systemctl restart fail2ban
```

（⚠ 未实机验证。）

### 步骤 4：确认设置生效

```bash
ubuntu@web01:~$ sudo fail2ban-client status
Status
|- Number of jail:	1
`- Jail list:	sshd
ubuntu@web01:~$ sudo fail2ban-client get sshd bantime
3600
ubuntu@web01:~$ sudo fail2ban-client get sshd maxretry
5
ubuntu@web01:~$ sudo fail2ban-client get sshd ignoreip
These IP addresses/networks are ignored:
|- 127.0.0.0/8
|- ::1
`- 192.168.1.10
```

（实测。）`bantime` 显示成秒数，`3600` 就是 1 小时。

**看到什么算做对**：`-t` 输出 `configuration test is successful`；`Jail list` 里有 `sshd`；`get sshd ignoreip` 里有你自己的 IP。

---

## 6-4.4 看它封了谁

模拟日志里，`203.0.113.5` 在 1 分钟内失败了 6 次。fail2ban 读到之后（实测）：

```bash
ubuntu@web01:~$ sudo fail2ban-client status sshd
Status for the jail: sshd
|- Filter
|  |- Currently failed:	1
|  |- Total failed:	6
|  `- File list:	/var/log/auth.log
`- Actions
   |- Currently banned:	1
   |- Total banned:	1
   `- Banned IP list:	203.0.113.5
```

| 行 | 意思 |
|---|---|
| `Total failed: 6` | 一共记录了多少次失败。`192.168.1.10` 那一次失败在白名单里，没算 |
| `Currently failed` | 还在计数、但没到 5 次的地址个数 |
| `File list`（你的服务器上是 `Journal matches`） | 它在读哪里的日志 |
| `Currently banned: 1` | 当前被封的地址数 |
| `Banned IP list: 203.0.113.5` | **被封的地址** |

所有 jail 被封的地址一起列出（实测）：

```bash
ubuntu@web01:~$ sudo fail2ban-client banned
[{'sshd': ['203.0.113.5']}]
```

### 它在防火墙里加了什么

```bash
ubuntu@web01:~$ sudo nft list ruleset | grep -A3 -E 'f2b|addr-set'
table inet f2b-table {
	set addr-set-sshd {
		type ipv4_addr
		elements = { 203.0.113.5 }
	}
--
	chain f2b-chain {
		type filter hook input priority filter - 1; policy accept;
		tcp dport 22 ip saddr @addr-set-sshd reject with icmp port-unreachable
	}
}
```

（实测。）意思是："来源地址在 `addr-set-sshd` 这个集合里、访问 22 端口的，拒绝"。被封的地址 ssh 过来会立刻被拒绝（不是超时）。这张表是 fail2ban 自己的，**`ufw status` 里看不到它**；查封禁一律用 `fail2ban-client`。

### 日志里的记录

```bash
ubuntu@web01:~$ sudo tail -5 /var/log/fail2ban.log
2026-12-11 15:33:27,050 fail2ban.filter         [41]: INFO    [sshd] Found 203.0.113.5 - 2026-12-11 15:32:41
2026-12-11 15:33:27,050 fail2ban.filter         [41]: INFO    [sshd] Found 203.0.113.5 - 2026-12-11 15:32:46
2026-12-11 15:33:27,050 fail2ban.filter         [41]: INFO    [sshd] Found 203.0.113.5 - 2026-12-11 15:32:51
2026-12-11 15:33:27,050 fail2ban.filter         [41]: INFO    [sshd] Ignore 192.168.1.10 by ip
2026-12-11 15:33:27,443 fail2ban.actions        [41]: NOTICE  [sshd] Ban 203.0.113.5
```

（实测。）`Found` 是找到一次失败，`Ignore … by ip` 是白名单里的地址被跳过，`Ban` 是封禁。之后到期解封时会有一行 `Unban`。查"某个地址是什么时候被封的"：`sudo grep 'Ban 203.0.113.5' /var/log/fail2ban.log`。

---

## 6-4.5 手动解封、手动封、加白名单

### 解封

同事来电话说 ssh 突然连不上了，很可能是他输错密码被封了：

```bash
ubuntu@web01:~$ sudo fail2ban-client set sshd unbanip 203.0.113.5
1
ubuntu@web01:~$ sudo fail2ban-client status sshd
……
`- Actions
   |- Currently banned:	0
   |- Total banned:	1
   `- Banned IP list:	
```

（实测。）输出 `1` 表示解封了 1 个地址。全部解封：`sudo fail2ban-client unban --all`（实测输出 `1`，即解封的个数）。

### 手动封

```bash
ubuntu@web01:~$ sudo fail2ban-client set sshd banip 198.51.100.7
1
```

（实测。）到 `bantime` 后同样会自动解封。要永久封一个地址，用 ufw（第 6-3 章的 `ufw insert 1 deny from …`）。

### 临时加白名单

```bash
ubuntu@web01:~$ sudo fail2ban-client set sshd addignoreip 192.168.1.20
These IP addresses/networks are ignored:
|- 127.0.0.0/8
|- ::1
|- 192.168.1.20
`- 192.168.1.10
```

（实测。）**命令行加的白名单在 fail2ban 重启后就没了**，要长期有效，写进 `jail.local` 的 `ignoreip`。

### 改坏一处试试：把自己封了

假设你没把自己的 IP 写进 `ignoreip`，在 Windows 上连续 5 次用错误的用户名登录：

```powershell
PS C:\Users\zhang> ssh nosuchuser@192.168.1.50
```

之后连正确的 `ssh web01` 也不行了，提示类似 `Connection refused`（被封后是"拒绝"，见上面的 nftables 规则）。（⚠ 未实机验证。）

处理：用 VMware 控制台登录，`sudo fail2ban-client set sshd unbanip 你的IP`，再把你的 IP 加进 `jail.local` 的 `ignoreip`。云服务器用云控制台的远程连接。

---

## 6-4.6 确认它真的在工作

fail2ban "装上了"不等于"在工作"：**它读不到日志，就什么也不会做，也不报错**。装好后测一次：

1. 在你的电脑上（先确认自己在白名单里，或者换一台机器、手机热点）故意用错误的用户名登录 2 次：`ssh nosuchuser@192.168.1.50`。
2. 在服务器上：

   ```bash
   ubuntu@web01:~$ sudo fail2ban-client status sshd
   ```

3. `Total failed` 增加了，说明 fail2ban 读到了失败记录。白名单里的地址不计数，所以要用白名单以外的地址测。

`Total failed` 一直是 0，说明它没读到日志：用 `sudo journalctl -u ssh -n 20` 看 ssh 的日志里有没有失败记录，再对照 `defaults-debian.conf` 的 `journalmatch`。（⚠ 本节步骤未实机验证。）

### 检查过滤器能不能认出日志：fail2ban-regex

```bash
ubuntu@web01:~$ sudo fail2ban-regex /var/log/auth.log /etc/fail2ban/filter.d/sshd.conf
```

实测输出的最后一行：

```text
Lines: 8 lines, 1 ignored, 7 matched, 0 missed
```

8 行日志里 7 行匹配上了失败规则（6 次 `203.0.113.5`、1 次 `192.168.1.10`），1 行（`Accepted`）被当作成功、不算失败。`matched` 大于 0 就说明过滤器能认出你的日志格式。这个工具不改任何东西，可以放心用。

---

## 🧱 类比

fail2ban 像小区门卫在看门口的监控记录：同一个陌生人 10 分钟内来试了 5 次门禁卡都不对，就把他的照片贴在门卫室，1 小时内不让他靠近大门（bantime）。业主和物业的人在"熟面孔"名单上（ignoreip），不管刷错几次都不拦。它不换锁（不改 ssh 设置），只是不让可疑的人靠近；监控坏了（读不到日志），它就什么都不知道。

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 自己被封，ssh 连不上 | 白名单里没有自己的 IP | 控制台登录 `unbanip`；`ignoreip` 加上自己 |
| 改了 `jail.conf`，升级后设置没了 | 软件包的文件被替换 | 改动写在 `jail.local` |
| `Total failed` 一直是 0 | 没读到日志 | 按 6-4.6 检查；`fail2ban-regex` 测过滤器 |
| `ufw status` 里看不到被封的 IP | fail2ban 用自己的 nftables 表（实测） | 用 `fail2ban-client status sshd` 查 |
| 命令行加的白名单重启后没了 | `addignoreip` 只是临时的（实测） | 写进 `jail.local` |
| 改完配置服务起不来 | 配置写错 | 改完先 `sudo fail2ban-client -t` |
| 想永久封一个 IP，过一小时又能连了 | fail2ban 的封禁到 `bantime` 就解除 | 永久封用 ufw |

---

## 🎯 动手练习

### 练习 1：把规则改严

改成：30 分钟内失败 3 次，封 1 天；白名单是本机和你自己的电脑。

**验收标准**：`sudo fail2ban-client -t` 通过；重新加载后，`get sshd bantime` 是 `86400`、`get sshd maxretry` 是 `3`、`get sshd findtime` 是 `1800`，`get sshd ignoreip` 里有你的 IP。

### 练习 2：找出谁在猜密码，并处理

用 6-4.1 的统计命令找出 `/var/log/auth.log`（或 `journalctl -u ssh`）里失败次数最多的地址；查它有没有被 fail2ban 封；如果没封，手动封它 1 次；最后把它解封。

**验收标准**：说出失败最多的地址和次数；`fail2ban-client status sshd` 的 `Banned IP list` 里出现、之后又消失了这个地址。

卡住了看文末参考答案。

---

## 📌 一句话总结

fail2ban 看日志、封来源 IP；改动写 jail.local、先 -t 检查；自己的 IP 一定进 ignoreip；查封禁用 fail2ban-client。

## 下一章

第 7 部分开始讲磁盘管理：[第 7-1 章 认识磁盘：分区、文件系统和挂载点](../07-磁盘管理/01-认识磁盘.md)：磁盘、分区、文件系统、挂载点各是什么，和 Windows 的盘符有什么不同；看懂当前服务器的磁盘布局。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

```bash
ubuntu@web01:~$ printf '[DEFAULT]\nbantime = 1d\nfindtime = 30m\nmaxretry = 3\nignoreip = 127.0.0.1/8 ::1 192.168.1.10\n\n[sshd]\nenabled = true\n' | sudo tee /etc/fail2ban/jail.local
ubuntu@web01:~$ sudo fail2ban-client -t
OK: configuration test is successful
ubuntu@web01:~$ sudo systemctl restart fail2ban
ubuntu@web01:~$ sudo fail2ban-client get sshd bantime
86400
ubuntu@web01:~$ sudo fail2ban-client get sshd maxretry
3
ubuntu@web01:~$ sudo fail2ban-client get sshd findtime
1800
```

（除 `systemctl restart` 外都已实测；测试时用 `fail2ban-server` 直接启动代替 restart。）

思路：`1d`、`30m` 这种写法 fail2ban 认识，`get` 时换算成秒；`systemctl restart` 或 `sudo fail2ban-client reload` 让新配置生效。

### 练习 2

```bash
ubuntu@web01:~$ sudo grep 'Failed password' /var/log/auth.log | grep -oE 'from [0-9.]+' | sort | uniq -c | sort -rn | head -3
      6 from 203.0.113.5
      1 from 192.168.1.10
ubuntu@web01:~$ sudo fail2ban-client status sshd
ubuntu@web01:~$ sudo fail2ban-client set sshd banip 203.0.113.5
ubuntu@web01:~$ sudo fail2ban-client status sshd
ubuntu@web01:~$ sudo fail2ban-client set sshd unbanip 203.0.113.5
ubuntu@web01:~$ sudo fail2ban-client status sshd
```

（统计、`banip`、`unbanip`、`status sshd` 的输出格式与正文实测相同。）

思路：第 2-5 章的"统计 IP"套路加 `sort -rn` 排出最多的；`status sshd` 的 `Banned IP list` 是判断有没有被封的依据。在你的服务器上，日志也可能在 journal 里：`sudo journalctl -u ssh --since today | grep -oE 'from [0-9.]+' | sort | uniq -c | sort -rn`（⚠ 未实机验证）。
