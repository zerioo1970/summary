# 第 6-3 章 用 ufw 配置防火墙

## 这一章解决什么问题

上一章看到，服务器上监听在 `0.0.0.0` 的端口，局域网里谁都能连。现在只有 22（ssh）和 80（网站）是该对外开的；以后装上数据库、管理后台，它们一不小心监听了 `0.0.0.0`，就直接暴露出去了。**防火墙**是另一道门：就算有程序监听了某个端口，防火墙没放行，外面的连接也进不来。

Ubuntu 自带的防火墙工具是 **ufw**（Uncomplicated Firewall），用一句话就能加一条规则。这一章按安全的顺序配置它：**先放行 ssh、再开启防火墙**（顺序反了会把自己关在门外），然后放行网站端口、只允许指定 IP 访问数据库端口，学会查看、插入、删除规则，最后讲清楚云服务器的"安全组"和 ufw 是什么关系。

## 开始之前

- 前面你已经会了：端口、监听地址、"拒绝"和"超时"的区别（第 6-2 章），`sudo`。
- 需要的环境：`ssh web01` 登录服务器。**打开 VMware 里虚拟机的控制台窗口并登录好**，万一把 ssh 挡在外面，还能从控制台关掉防火墙。
- 本章的新概念有三个：**默认策略**（默认拒绝进来、允许出去）、**规则从上往下匹配**、**应用配置**（`OpenSSH`、`Nginx Full` 这样的名字）。

> **关于本章的实测**：在测试环境的独立网络里实际运行了 ufw（它在内核里设置 iptables 规则），所有 `ufw` 命令的输出都是实测的。测试环境里只有一台机器，**没法从另一台机器测试规则的实际拦截效果**（ufw 对本机自己的访问不拦截），所以"Windows 上连不上了"这类效果**未实机验证**。测试时不是通过 ssh 执行的，所以 `ufw enable` 没有出现"可能断开 ssh"的确认提示，提示文字取自 ufw 源码。

---

## 6-3.1 防火墙在哪一层

上一章的图里，防火墙是请求要过的第 ③ 关：在网卡收到数据之后、交给程序之前。

| 防火墙做了什么 | 对方看到什么 |
|---|---|
| 放行 | 正常连接（或者被程序拒绝） |
| 拒绝（ufw 默认是丢弃 DROP） | **超时**：包被悄悄丢掉，对方一直等不到回应 |

所以第 6-2 章说"外面超时、本机一切正常，几乎都是防火墙"。

### 默认策略

```bash
ubuntu@web01:~$ grep -E '^DEFAULT_(INPUT|OUTPUT|FORWARD)_POLICY' /etc/default/ufw
DEFAULT_INPUT_POLICY="DROP"
DEFAULT_OUTPUT_POLICY="ACCEPT"
DEFAULT_FORWARD_POLICY="DROP"
```

（实测。）

| 方向 | 默认 | 意思 |
|---|---|---|
| 进来（INPUT） | `DROP` | 别人连你：**除非有规则放行，一律丢弃** |
| 出去（OUTPUT） | `ACCEPT` | 你连别人：一律允许（`apt update`、`curl` 外网照常） |
| 转发（FORWARD） | `DROP` | 本机当路由器转发：不允许 |

这叫"**默认拒绝、按需放行**"：你只需要写"哪些端口可以进来"，不写的都挡住。

### 和 Windows 的对照

| 要做的事 | Windows Server（高级安全 Windows Defender 防火墙） | Ubuntu Server（ufw） |
|---|---|---|
| 开启、关闭 | "Windows Defender 防火墙"→"启用或关闭" | `sudo ufw enable` / `disable` |
| 默认行为 | 入站阻止（没有规则的），出站允许 | 相同 |
| 放行一个端口 | 入站规则 → 新建规则 → 端口 → TCP 80 → 允许 | `sudo ufw allow 80/tcp` |
| 只允许某个 IP | 规则属性 →"作用域"→ 远程 IP 地址 | `sudo ufw allow from 192.168.1.10 to any port 3306 proto tcp` |
| 看规则 | 入站规则列表 | `sudo ufw status numbered` |
| 删除规则 | 右键 → 删除 | `sudo ufw delete 编号` |
| 按程序放行 | "允许应用通过防火墙" | `sudo ufw allow 'Nginx Full'`（应用配置） |
| 默认状态 | 已开启 | **未开启**（`Status: inactive`） |

最后一行要注意：**Ubuntu 装好后防火墙默认是关着的**。

---

## 6-3.2 第一步：先放行 ssh，再开启

```mermaid
graph TB
    A["sudo ufw status<br/>确认现在是 inactive"] --> B["sudo ufw allow OpenSSH<br/>先放行 ssh"]
    B --> C["sudo ufw show added<br/>确认规则在"]
    C --> D["sudo ufw enable<br/>开启"]
    D --> E["另开一个窗口<br/>ssh web01 能登录"]
```

**顺序很重要**：防火墙一开启，默认就拒绝所有进来的连接。如果先 `enable` 再 `allow`，你当前的 ssh 连接可能还在，但新的 ssh 连接都会被挡住，一旦断线就进不来了。

### 步骤 1：看当前状态

```bash
ubuntu@web01:~$ sudo ufw status
Status: inactive
```

（实测。）`inactive` 表示没开启。

### 步骤 2：放行 ssh

```bash
ubuntu@web01:~$ sudo ufw app list
Available applications:
  Nginx Full
  Nginx HTTP
  Nginx HTTPS
  Nginx QUIC
  OpenSSH
```

（实测。）这些是**应用配置**：软件包装好时附带的"这个程序用哪些端口"的说明。看一下 OpenSSH 是哪个端口：

```bash
ubuntu@web01:~$ sudo ufw app info OpenSSH
Profile: OpenSSH
Title: Secure shell server, an rshd replacement
Description: OpenSSH is a free implementation of the Secure Shell protocol.

Port:
  22/tcp
```

（实测。）放行：

```bash
ubuntu@web01:~$ sudo ufw allow OpenSSH
Rules updated
Rules updated (v6)
ubuntu@web01:~$ sudo ufw show added
Added user rules (see 'ufw status' for running firewall):
ufw allow OpenSSH
```

（实测。）`(v6)` 表示同时给 IPv6 也加了一条。防火墙还没开启时，`ufw status` 不显示规则，用 `ufw show added` 确认规则已经加上。

`sudo ufw allow 22/tcp` 效果相同。如果你在第 1-3 章把 ssh 改到了别的端口，这里写你的端口号。

### 步骤 3：开启

```bash
ubuntu@web01:~$ sudo ufw enable
```

通过 ssh 执行时，会先问（文字取自 ufw 源码，⚠ 未实机验证）：

```text
Command may disrupt existing ssh connections. Proceed with operation (y|n)?
```

"可能断开现有的 ssh 连接，是否继续"。因为步骤 2 已经放行了 ssh，输入 `y` 回车：

```text
Firewall is active and enabled on system startup
```

（实测。）"防火墙已开启，开机自动开启"。

```bash
ubuntu@web01:~$ sudo ufw status
Status: active

To                         Action      From
--                         ------      ----
OpenSSH                    ALLOW       Anywhere                  
OpenSSH (v6)               ALLOW       Anywhere (v6)             
```

（实测。）

### 步骤 4：验证没把自己关在外面

**不要关掉当前的 ssh 窗口**，另开一个 PowerShell：

```powershell
PS C:\Users\zhang> ssh web01
```

能登录就对了。登录不上：回到原来的窗口（或者 VMware 控制台）执行 `sudo ufw disable`，检查规则后再开。（⚠ 未实机验证。）

**看到什么算做对**：`ufw status` 是 `active`，有 `OpenSSH ALLOW`；新窗口能 ssh 登录。

---

## 6-3.3 放行网站端口

```bash
ubuntu@web01:~$ sudo ufw allow 80/tcp
Rule added
Rule added (v6)
ubuntu@web01:~$ sudo ufw allow 443/tcp
Rule added
Rule added (v6)
```

（实测。）`80/tcp`：只放行 TCP 的 80。不写 `/tcp` 的话，TCP 和 UDP 都放行；网站用不到 UDP，写清楚更好。

也可以用应用配置，一条放行 80 和 443（实测）：

```bash
ubuntu@web01:~$ sudo ufw app info 'Nginx Full'
Profile: Nginx Full
Title: Web Server (Nginx, HTTP + HTTPS)
Description: Small, but very powerful and efficient web server

Ports:
  80,443/tcp
ubuntu@web01:~$ sudo ufw allow 'Nginx Full'
Rule added
Rule added (v6)
```

名字里有空格，要加引号。`Nginx HTTP` 只有 80，`Nginx HTTPS` 只有 443。

### 看详细状态

```bash
ubuntu@web01:~$ sudo ufw status verbose
Status: active
Logging: on (low)
Default: deny (incoming), allow (outgoing), deny (routed)
New profiles: skip

To                         Action      From
--                         ------      ----
22/tcp (OpenSSH)           ALLOW IN    Anywhere                  
80/tcp                     ALLOW IN    Anywhere                  
443/tcp                    ALLOW IN    Anywhere                  
22/tcp (OpenSSH (v6))      ALLOW IN    Anywhere (v6)             
80/tcp (v6)                ALLOW IN    Anywhere (v6)             
443/tcp (v6)               ALLOW IN    Anywhere (v6)             
```

（实测。）`verbose` 多显示了默认策略（`deny (incoming), allow (outgoing)`）和日志级别。应用配置也展开成了具体端口 `22/tcp (OpenSSH)`。

| 列 | 意思 |
|---|---|
| `To` | 本机的哪个端口 |
| `Action` | `ALLOW IN` 放行进来的；`DENY IN` 拒绝；`LIMIT` 限速（6-3.6） |
| `From` | 来源。`Anywhere` 任何地址 |

---

## 6-3.4 只允许指定的 IP

数据库端口不该对所有人开放。只允许网站所在的那台机器（假设是 `192.168.1.10`）连 MySQL 的 3306：

```bash
ubuntu@web01:~$ sudo ufw allow from 192.168.1.10 to any port 3306 proto tcp
Rule added
```

（实测。）这次只有一行 `Rule added`，没有 `(v6)`：来源写的是 IPv4 地址，只对 IPv4 生效。

| 部分 | 意思 |
|---|---|
| `from 192.168.1.10` | 来源地址。写成 `192.168.1.0/24` 表示整个网段 |
| `to any` | 本机的任何地址 |
| `port 3306` | 本机的端口 |
| `proto tcp` | 协议 |

整个局域网都允许（实测）：

```bash
ubuntu@web01:~$ sudo ufw allow from 192.168.1.0/24 to any port 3306 proto tcp
Rule added
```

这种"按来源限制"也是保护 ssh 的好办法：只允许公司的出口 IP 登录 ssh，比只靠密码、密钥多一层保险。

---

## 6-3.5 规则的顺序，以及插入和删除

![ufw 规则怎么匹配](image/6-3-01-ufw规则怎么匹配.png)

**规则从第 1 条往下比，第一条对上的生效，后面的不再看**；全都对不上，按默认策略（进来的丢弃）。

### 带编号查看

```bash
ubuntu@web01:~$ sudo ufw status numbered
Status: active

     To                         Action      From
     --                         ------      ----
[ 1] OpenSSH                    ALLOW IN    Anywhere                  
[ 2] 80/tcp                     ALLOW IN    Anywhere                  
[ 3] 8081                       DENY IN     Anywhere                  
[ 4] OpenSSH (v6)               ALLOW IN    Anywhere (v6)             
[ 5] 80/tcp (v6)                ALLOW IN    Anywhere (v6)             
[ 6] 8081 (v6)                  DENY IN     Anywhere (v6)             
```

（实测，测试时加了一条 `sudo ufw deny 8081`。）IPv4 的规则在前，IPv6 的在后，各自编号。

### 插入到最前面

要封一个一直在扫描你的地址 `192.168.1.66`。如果用 `ufw deny from 192.168.1.66`，它加在最后，前面的 `OpenSSH ALLOW Anywhere` 已经先放行了，这条永远轮不到。要插到第 1 条：

```bash
ubuntu@web01:~$ sudo ufw insert 1 deny from 192.168.1.66
Rule inserted
ubuntu@web01:~$ sudo ufw status numbered
Status: active

     To                         Action      From
     --                         ------      ----
[ 1] Anywhere                   DENY IN     192.168.1.66              
[ 2] OpenSSH                    ALLOW IN    Anywhere                  
[ 3] 80/tcp                     ALLOW IN    Anywhere                  
[ 4] 3306/tcp                   ALLOW IN    192.168.1.0/24            
……
```

（实测。）这个地址访问任何端口都会被丢弃。

### 删除规则

**方法一：按编号**（实测）：

```bash
ubuntu@web01:~$ sudo ufw delete 3
Deleting:
 deny 8081
Proceed with operation (y|n)? y
Rule deleted
```

先显示要删的是哪条，确认后才删。**删一条后，后面的编号会往前移**，连续删几条时，每删一条重新 `status numbered` 看一次编号。注意上面删的是 IPv4 的那条，IPv6 的 `8081 (v6)` 还在，要再删一次它的编号。

**方法二：按规则内容**，把加规则时的命令在 `delete` 后面重写一遍（实测）：

```bash
ubuntu@web01:~$ sudo ufw delete allow 443/tcp
Rule deleted
Rule deleted (v6)
```

这种写法 IPv4 和 IPv6 一起删，也不用担心编号变化。写得和原来的规则不一样就删不掉（实测）：

```bash
ubuntu@web01:~$ sudo ufw delete allow 3306
Could not delete non-existent rule
Could not delete non-existent rule (v6)
```

原来的规则带了 `from 192.168.1.0/24`，要写成 `sudo ufw delete allow from 192.168.1.0/24 to any port 3306 proto tcp`。

重复添加时不会出现两条（实测）：

```bash
ubuntu@web01:~$ sudo ufw allow 80/tcp
Skipping adding existing rule
Skipping adding existing rule (v6)
```

---

## 6-3.6 限制 ssh 的连接频率

```bash
ubuntu@web01:~$ sudo ufw limit OpenSSH
Rule updated
Rule updated (v6)
ubuntu@web01:~$ sudo ufw status
Status: active

To                         Action      From
--                         ------      ----
OpenSSH                    LIMIT       Anywhere                  
……
```

（实测。）`ALLOW` 变成了 `LIMIT`。它在内核里加的规则是（实测，节选）：

```bash
ubuntu@web01:~$ sudo iptables -S ufw-user-input
-A ufw-user-input -p tcp -m tcp --dport 22 -m conntrack --ctstate NEW -m recent --set --name DEFAULT …
-A ufw-user-input -p tcp -m tcp --dport 22 -m conntrack --ctstate NEW -m recent --update --seconds 30 --hitcount 6 …
……
```

`--seconds 30 --hitcount 6`：**同一个地址 30 秒内发起第 6 个新连接时被拒绝**。正常登录不会这么频繁，暴力猜密码的程序会。更完善的做法是下一章的 fail2ban。

`iptables -S` 让你看到 ufw 实际写进内核的规则：ufw 只是一个帮你写 iptables 规则的工具。平时不用看它，知道有这一层就行。

---

## 6-3.7 其他常用操作

| 命令 | 作用 |
|---|---|
| `sudo ufw disable` | 关闭防火墙（实测输出 `Firewall stopped and disabled on system startup`），规则保留，下次 `enable` 还在 |
| `sudo ufw reload` | 重新加载规则（实测输出 `Firewall reloaded`），手动改了 `/etc/ufw/` 下的文件后用 |
| `sudo ufw logging on` | 打开日志（实测输出 `Logging enabled`），被拦下的连接记在 `/var/log/ufw.log`（⚠ 日志内容未实机验证） |
| `sudo ufw reset` | **清空所有规则**并关闭防火墙，原规则文件自动备份（见下） |

`reset` 的实测输出：

```text
Resetting all rules to installed defaults. Proceed with operation (y|n)? y
Backing up 'user.rules' to '/etc/ufw/user.rules.20261211_153108'
……
```

通过 ssh 执行 `reset` 时，提示里还会加一句"可能断开 ssh 连接"。reset 后防火墙是关着的，要重新从 6-3.2 开始。

---

## 6-3.8 云服务器的安全组

在阿里云、腾讯云等云服务器上，除了服务器自己的 ufw，**云平台在服务器外面还有一道防火墙**，叫"安全组"，在云控制台里配置。

```mermaid
graph TB
    A["互联网上的访问者"] --> B["云平台安全组<br/>在控制台配置"]
    B -->|"放行"| C["服务器的 ufw"]
    C -->|"放行"| D["nginx 等程序"]
```

| | 安全组 | ufw |
|---|---|---|
| 在哪配置 | 云控制台网页 | 服务器上的命令 |
| 配错了 ssh 进不去 | 在控制台改回来即可 | 要用云控制台的"远程连接/VNC"登录服务器改 |
| 关系 | **两道门都要放行**，访问才能进来 | |

所以云服务器上"网站打不开"，两边都要查：安全组里有没有放行 80，ufw 里有没有放行 80。VMware 虚拟机没有安全组，只有 ufw。（⚠ 云平台部分未实机验证。）

> 另外一个容易踩的坑：用 Docker 发布的容器端口（`-p 8080:80`）会绕过 ufw，ufw 里没放行也能被外面访问（⚠ 未实机验证，Docker 不在本教程范围）。

---

## 🧱 类比

ufw 是小区门卫，手上有一张来访名单（规则）。门卫的原则是"名单上没有的一律不让进"（默认拒绝），出去不管（默认允许出）。名单从上往下看，看到第一条对得上的就照办：最上面写着"张三不准进"，后面写"所有人都可以进 22 号楼"，张三还是进不来。云服务器的安全组是小区外面的园区大门，两道门都放行才能进到楼里。先放行 ssh 再开启防火墙，就像门卫上岗前先把自己的名字写进名单，不然下班出去就回不来了。

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 开启防火墙后新的 ssh 连不上 | 没先放行 ssh | VMware 控制台登录，`sudo ufw allow OpenSSH` 或 `sudo ufw disable` |
| 改了 ssh 端口后被挡在外面 | 只放行了 22 | 先 `ufw allow 新端口/tcp`，确认能登录后再删 22 |
| `ufw status` 看不到刚加的规则 | 防火墙还没开启（实测 inactive 时不显示） | `sudo ufw show added` |
| 封一个 IP 不起作用 | `deny` 加在了最后，前面的 `allow` 先放行了 | `sudo ufw insert 1 deny from …` |
| 按编号删了 IPv4 的规则，IPv6 的还在 | 两者各自编号（实测） | 按内容删：`ufw delete allow …` |
| `Could not delete non-existent rule` | 删除时写的规则和添加时不一样（实测） | 照着 `ufw status` 的内容写全 |
| 云服务器上 ufw 放行了还是访问不了 | 安全组没放行 | 云控制台里也放行 |
| 网站访问超时、ssh 却正常 | 没放行 80/443 | `sudo ufw allow 'Nginx Full'` |

---

## 🎯 动手练习

### 练习 1：从零配置一台网站服务器的防火墙

要求：ssh 只做频率限制（LIMIT）、80 和 443 对所有人开放、3306 只允许 `192.168.1.0/24`，其他一律不准进。

**验收标准**：`sudo ufw status verbose` 显示 `Status: active`、`Default: deny (incoming)`；规则里有 `OpenSSH LIMIT`、`80,443/tcp`（或 `Nginx Full`）`ALLOW`、`3306/tcp ALLOW 192.168.1.0/24`；另开窗口能 ssh 登录，浏览器能打开网站。

### 练习 2：封掉一个地址，再解封

把 `192.168.1.66` 封掉（访问任何端口都不行），确认它排在第 1 条；然后把这条删掉。

**验收标准**：封掉后 `ufw status numbered` 的 `[ 1]` 是 `Anywhere DENY IN 192.168.1.66`；删除后列表里没有这个地址。

卡住了看文末参考答案。

---

## 📌 一句话总结

ufw 默认拒绝进来；先 allow OpenSSH 再 enable；规则自上而下第一条生效，封 IP 用 insert 1；云上还要配安全组。

## 下一章

[第 6-4 章 用 fail2ban 挡住暴力破解](04-fail2ban.md)：自动发现反复登录失败的 IP 并封掉它；查看被封的 IP、手动解封、把自己的 IP 加入白名单。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

```bash
ubuntu@web01:~$ sudo ufw allow OpenSSH
ubuntu@web01:~$ sudo ufw limit OpenSSH
ubuntu@web01:~$ sudo ufw allow 'Nginx Full'
ubuntu@web01:~$ sudo ufw allow from 192.168.1.0/24 to any port 3306 proto tcp
ubuntu@web01:~$ sudo ufw enable
ubuntu@web01:~$ sudo ufw status verbose
```

每条命令的输出和 6-3.2~6-3.6 实测的相同。最后的 `status verbose`（实测）：

```text
Status: active
Logging: on (low)
Default: deny (incoming), allow (outgoing), deny (routed)
New profiles: skip

To                         Action      From
--                         ------      ----
22/tcp (OpenSSH)           LIMIT IN    Anywhere                  
80,443/tcp (Nginx Full)    ALLOW IN    Anywhere                  
3306/tcp                   ALLOW IN    192.168.1.0/24            
22/tcp (OpenSSH (v6))      LIMIT IN    Anywhere (v6)             
80,443/tcp (Nginx Full (v6)) ALLOW IN    Anywhere (v6)             
```

思路：ssh 先 allow 再 limit（limit 会把那条改成 LIMIT），保证开启防火墙时 ssh 一直是放行的；"其他一律不准进"不用写，默认策略就是。最后一定另开窗口验证 ssh。

### 练习 2

```bash
ubuntu@web01:~$ sudo ufw insert 1 deny from 192.168.1.66
Rule inserted
ubuntu@web01:~$ sudo ufw status numbered
……
[ 1] Anywhere                   DENY IN     192.168.1.66              
……
ubuntu@web01:~$ sudo ufw delete deny from 192.168.1.66
Rule deleted
```

（实测。）删除后再 `sudo ufw status numbered`，列表里没有 `192.168.1.66` 了。

思路：`insert 1` 放到最前面，才能压住后面的 `ALLOW Anywhere`；删除时按内容写，不用找编号。
