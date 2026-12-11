# 第 26 章 端口安全：为什么防火墙（UFW）挡不住 Docker 端口

## 这一章解决什么问题

Ubuntu 自带的防火墙叫 **UFW**（Uncomplicated Firewall，简单防火墙）。很多人装好服务器的第一件事是：

```bash
sudo ufw default deny incoming
sudo ufw allow 22/tcp
sudo ufw enable
```

意思是“除了 SSH，外面一律不许连进来”。然后用 Docker 跑了一个数据库 `-p 3306:3306`，以为有防火墙挡着，局域网里谁都连不上。

**实际上谁都能连上。** Docker 发布的端口不经过 UFW 的规则，`ufw deny 3306/tcp` 也挡不住。这不是 bug，是 Docker 转发端口的方式决定的。

这一章先实测这个现象，再讲清楚原因，最后给出两种办法：只给本机用的端口绑定到 127.0.0.1；必须对外的端口用 DOCKER-USER 链限制来源 IP。

## 开始之前

- 第 6 章：端口映射 `-p 主机端口:容器端口`，`-p 127.0.0.1:...` 只绑定本机。
- 第 10 章：容器在自己的网络里，有自己的 IP（172.17.0.x、172.18.0.x）。
- 第 20 章：价格系统的 compose.yaml，SQL Server 的端口写的是 `127.0.0.1:1433:1433`。
- 本章的 `ufw`、`iptables` 命令都要 `sudo`。

本章有 3 个新概念：**UFW**、**iptables 的 INPUT 链和 FORWARD 链**、**DOCKER-USER 链**。

> 💡 本章输出是实测的：UFW 0.36.2、iptables 1.8.11 来自 Ubuntu 26.04 的软件包，Docker 29.10.2。实测时是 root，所以输出过程里的命令没有 `sudo`；你在自己的服务器上执行 `ufw`、`iptables` 都要加 `sudo`。局域网里的“另外两台电脑”是用 Linux 的网络命名空间（network namespace，和第 1 章 `unshare` 隔离进程是同一类机制）模拟的独立网络环境，各有自己的 IP，访问效果和真实局域网相同。

---

## 26.1 实验环境

![本章的实验环境：局域网里的三台机器](images/ch26-lab.png)

| 机器 | IP | 作用 |
|---|---|---|
| 服务器 | 192.168.1.10（网卡名 ens33） | 装了 UFW 和 Docker |
| 管理员电脑 | 192.168.1.20 | 应该能访问 |
| 其他电脑 | 192.168.1.30 | 不应该访问 |

在“另一台电脑”上执行的命令，会在命令后面标注 `# 在另一台电脑 192.168.1.20 上执行`。你在自己的局域网里实验时，就在另一台电脑（Windows 的 PowerShell 也有 `curl`）上访问服务器的 IP。

服务器的网卡名和 IP 用 `ip -br addr` 查看（⚠ 本命令在实测环境中未执行），输出里类似 `ens33  UP  192.168.1.10/24` 的那一行就是。你的网卡名可能是 `ens33`、`enp0s3`、`eth0` 等，后面命令里的 `ens33` 要换成你自己的。

为了对比，在服务器上先跑一个**不是 Docker 的**普通程序：用 Python 自带的网页服务监听 9000 端口。

```bash
cd /tmp && python3 -m http.server 9000 &
```

结尾的 `&` 让它在后台运行。还没开防火墙时，从另一台电脑访问：

```bash
curl -s -m 3 -o /dev/null -w '%{http_code}\n' http://192.168.1.10:9000      # 在另一台电脑 192.168.1.20 上执行
```

```text
200
```

`-m 3` 最多等 3 秒；`-o /dev/null` 不显示网页内容；`-w '%{http_code}\n'` 只打印 HTTP 状态码。`200` 表示访问成功；连不上时 curl 打印 `000`。

---

## 26.2 打开 UFW：普通程序挡住了

### 💻 动手

```bash
ufw default deny incoming
ufw allow 22/tcp
ufw --force enable
ufw status verbose
```

```text
Default incoming policy changed to 'deny'
(be sure to update your rules accordingly)
Rules updated
Rules updated (v6)
Firewall is active and enabled on system startup
```

```text
Status: active
Logging: on (low)
Default: deny (incoming), allow (outgoing), deny (routed)
New profiles: skip

To                         Action      From
--                         ------      ----
22/tcp                     ALLOW IN    Anywhere                  
22/tcp (v6)                ALLOW IN    Anywhere (v6)             
```

| 命令 / 输出 | 意思 |
|---|---|
| `ufw default deny incoming` | 默认拒绝所有连进来的连接 |
| `ufw allow 22/tcp` | 放行 SSH（22 端口）。**一定要在 enable 之前执行**，否则远程连着的 SSH 会断，再也连不上 |
| `ufw --force enable` | 启用防火墙；`--force` 跳过“可能会断开 SSH，确定吗”的确认 |
| `Default: deny (incoming), allow (outgoing), deny (routed)` | 进来的拒绝，出去的允许，转发的拒绝 |
| `Firewall is active and enabled on system startup` | 已启用，开机也会自动启用 |

再从另一台电脑访问 9000：

```bash
curl -s -m 3 -o /dev/null -w '%{http_code}\n' http://192.168.1.10:9000      # 在另一台电脑 192.168.1.20 上执行
```

```text
000
```

连不上了。UFW 对普通程序有效。

---

## 26.3 Docker 端口：UFW 挡不住

### 💻 动手

用 Docker 发布一个 8081 端口：

```bash
docker run -d --name site -p 8081:80 nginx:1.30
```

```bash
curl -s -m 3 -o /dev/null -w '%{http_code}\n' http://192.168.1.10:8081      # 在另一台电脑 192.168.1.20 上执行
```

```text
200
```

UFW 默认拒绝所有进来的连接，8081 却能访问。那专门加一条规则拒绝 8081：

```bash
ufw deny 8081/tcp
ufw status
```

```text
Rule added
Rule added (v6)
Status: active

To                         Action      From
--                         ------      ----
22/tcp                     ALLOW       Anywhere                  
8081/tcp                   DENY        Anywhere                  
22/tcp (v6)                ALLOW       Anywhere (v6)             
8081/tcp (v6)              DENY        Anywhere (v6)             
```

```bash
curl -s -m 3 -o /dev/null -w '%{http_code}\n' http://192.168.1.10:8081      # 在另一台电脑 192.168.1.20 上执行
```

```text
200
```

**规则写着 DENY，照样能访问。** `ufw status` 显示的规则看起来没问题，所以这个漏洞很难被发现。如果这是一个 `-p 3306:3306` 的 MySQL 或 `-p 1433:1433` 的 SQL Server，整个局域网（服务器在公网上就是整个互联网）都能来试密码。

---

## 26.4 为什么：数据包走的不是同一条路

### 🖼 图解

![为什么 UFW 挡得住普通程序，挡不住 Docker 端口](images/ch26-path.png)

UFW 本身不处理数据包，它只是帮你生成 Linux 内核防火墙 **iptables** 的规则。iptables 把规则分成几条“链”（chain），数据包按自己的去向走不同的链：

| 链 | 什么数据包走这里 |
|---|---|
| PREROUTING（nat 表） | 所有刚进来的数据包，最先经过；这里可以改目标地址 |
| INPUT | 目标是**本机**的数据包 |
| FORWARD | 目标是**别的机器**、本机只是转一下的数据包 |

容器在第 10 章讲过的 Docker 网络里，有自己的 IP（172.17.0.2）。对服务器来说，容器就是“别的机器”。

### 💻 动手：逐条看规则

**INPUT 链：UFW 的规则在这里。**

```bash
iptables -L INPUT -n | head -6
iptables -L ufw-user-input -n
```

```text
Chain INPUT (policy DROP)
target     prot opt source               destination         
ufw-before-logging-input  all  --  0.0.0.0/0            0.0.0.0/0           
ufw-before-input  all  --  0.0.0.0/0            0.0.0.0/0           
ufw-after-input  all  --  0.0.0.0/0            0.0.0.0/0           
ufw-after-logging-input  all  --  0.0.0.0/0            0.0.0.0/0           
```

```text
Chain ufw-user-input (1 references)
target     prot opt source               destination         
ACCEPT     tcp  --  0.0.0.0/0            0.0.0.0/0            tcp dpt:22
DROP       tcp  --  0.0.0.0/0            0.0.0.0/0            tcp dpt:8081
```

`-L 链名` 列出一条链的规则，`-n` 显示数字形式的 IP 和端口。INPUT 链的默认策略（policy）是 DROP，并跳到 ufw-… 系列的子链；我们写的两条规则在 `ufw-user-input` 里：22 放行，8081 丢弃（DROP）。

**PREROUTING：Docker 先改了目标地址。**

```bash
iptables -t nat -L PREROUTING -n
iptables -t nat -L DOCKER -n
```

```text
Chain PREROUTING (policy ACCEPT)
target     prot opt source               destination         
DOCKER     all  --  0.0.0.0/0            0.0.0.0/0            ADDRTYPE match dst-type LOCAL
```

```text
Chain DOCKER (2 references)
target     prot opt source               destination         
DNAT       tcp  --  0.0.0.0/0            0.0.0.0/0            tcp dpt:8081 to:172.17.0.2:80
```

`-t nat` 看 nat 表（改地址用的表）。`DNAT ... tcp dpt:8081 to:172.17.0.2:80`：目标端口是 8081 的数据包，目标地址改成容器的 172.17.0.2:80。这就是 `-p 8081:80` 的实现方式。

DNAT（Destination NAT，目标地址转换）之后，数据包的目标已经不是本机，而是 172.17.0.2，于是它**走 FORWARD 链，不走 INPUT 链**。UFW 写在 INPUT 链里的 `DROP tcp dpt:8081` 根本没机会看到它。

**FORWARD 链：Docker 的规则排在 UFW 前面。**

```bash
iptables -L FORWARD -n --line-numbers
```

```text
Chain FORWARD (policy DROP)
num  target     prot opt source               destination         
1    DOCKER-USER  all  --  0.0.0.0/0            0.0.0.0/0           
2    DOCKER-FORWARD  all  --  0.0.0.0/0            0.0.0.0/0           
3    ufw-before-logging-forward  all  --  0.0.0.0/0            0.0.0.0/0           
4    ufw-before-forward  all  --  0.0.0.0/0            0.0.0.0/0           
5    ufw-after-forward  all  --  0.0.0.0/0            0.0.0.0/0           
6    ufw-after-logging-forward  all  --  0.0.0.0/0            0.0.0.0/0           
7    ufw-reject-forward  all  --  0.0.0.0/0            0.0.0.0/0           
8    ufw-track-forward  all  --  0.0.0.0/0            0.0.0.0/0           
```

```bash
iptables -L DOCKER -n
```

```text
Chain DOCKER (2 references)
target     prot opt source               destination         
ACCEPT     tcp  --  0.0.0.0/0            172.17.0.2           tcp dpt:80
DROP       all  --  0.0.0.0/0            0.0.0.0/0           
DROP       all  --  0.0.0.0/0            0.0.0.0/0           
```

（filter 表里也有一条叫 DOCKER 的链，和上面 nat 表的 DOCKER 是两条不同的链。DOCKER-FORWARD 会跳到这里。）

![FORWARD 链：规则从上往下，谁先 ACCEPT 就放行](images/ch26-forward.png)

规则从上往下匹配，一旦某条规则 ACCEPT，后面的就不再看。FORWARD 链里：

1. DOCKER-USER：空的，什么都不做；
2. DOCKER-FORWARD → DOCKER：`ACCEPT tcp ... 172.17.0.2 tcp dpt:80`，发给容器 80 端口的数据包**在这里就放行了**；
3. 之后的 ufw-…-forward（包括 UFW 的 `deny (routed)`）轮不到。

### 🔍 看结果

| | 普通程序（9000） | Docker 端口（8081） |
|---|---|---|
| PREROUTING | 不改 | DNAT 到 172.17.0.2:80 |
| 走哪条链 | INPUT | FORWARD |
| UFW 的规则 | 在 INPUT 里，生效 | 不在路上 |
| 实测 | `000` 连不上 | `200` |

### 三件套

- **白话定义**：Docker 发布端口时，先把目标地址改成容器的地址，数据包就从“发给本机”变成“转发给别人”，绕开了 UFW 所在的 INPUT 链。
- **业务场景**：服务器上 `-p 3306:3306` 跑了一个测试用的 MySQL，密码很简单，`ufw status` 显示一切正常，但局域网里任何人都能连上。
- **反例**：不要靠 `ufw deny 端口` 来保护 Docker 端口，它只对不是 Docker 发布的端口有效。

---

## 26.5 办法一：只给本机用的端口绑定 127.0.0.1

![两种办法](images/ch26-fixes.png)

很多端口其实根本不需要对外：数据库只给本机的程序或 nginx 用，管理后台只在服务器上通过 ssh 隧道访问。这类端口**不要发布到所有网卡上**，只绑定到 127.0.0.1（第 6 章）。

### 💻 动手

```bash
docker rm -f site
docker run -d --name site -p 127.0.0.1:8081:80 nginx:1.30
docker port site
```

```text
80/tcp -> 127.0.0.1:8081
```

```bash
curl -s -m 3 -o /dev/null -w '%{http_code}\n' http://192.168.1.10:8081      # 在另一台电脑 192.168.1.20 上执行
```

```text
000
```

```bash
curl -s -o /dev/null -w '%{http_code}\n' http://127.0.0.1:8081
```

```text
200
```

### 🔍 看结果

另一台电脑连不上，服务器自己能连。看 nat 表的规则：

```bash
iptables -t nat -L DOCKER -n
```

```text
Chain DOCKER (2 references)
target     prot opt source               destination         
DNAT       tcp  --  0.0.0.0/0            127.0.0.1            tcp dpt:8081 to:172.17.0.2:80
```

和 26.4 节比，`destination` 从 `0.0.0.0/0`（任何地址）变成了 `127.0.0.1`：只有访问 127.0.0.1:8081 的数据包才会被转给容器，从 ens33 进来、目标是 192.168.1.10:8081 的不匹配。

### 价格系统已经这么做了

第 20 章的 compose.yaml 就是按这个原则写的：

```bash
cd ~/price-system
docker compose ps --format 'table {{.Service}}\t{{.Ports}}'
```

```text
SERVICE     PORTS
api         8080/tcp
sqlserver   127.0.0.1:1433->1433/tcp
web         0.0.0.0:8080->80/tcp, [::]:8080->80/tcp
```

| 服务 | 端口 | 为什么 |
|---|---|---|
| web | `0.0.0.0:8080`（所有网卡） | 页面要给局域网的人用 |
| sqlserver | `127.0.0.1:1433` | 只给服务器自己（或 ssh 隧道里的 SSMS）用 |
| api | `8080/tcp`，没有 `->` | 没发布端口，只有同一网络里的 nginx 能访问（第 17 章） |

从另一台电脑实测：

```bash
curl -s -m 3 -o /dev/null -w '%{http_code}\n' http://192.168.1.10:8080/api/health      # 在另一台电脑 192.168.1.20 上执行
```

```text
200
```

```bash
timeout 3 bash -c 'exec 3<>/dev/tcp/192.168.1.10/1433' && echo 能连上 || echo 连不上      # 在另一台电脑 192.168.1.20 上执行
```

```text
连不上
```

```bash
timeout 3 bash -c 'exec 3<>/dev/tcp/127.0.0.1/1433' && echo 能连上 || echo 连不上
```

```text
能连上
```

`exec 3<>/dev/tcp/IP/端口` 是 bash 自带的测试 TCP 端口的写法：能建立连接就成功。页面和接口能访问，SQL Server 只有服务器自己能连。

> 💡 `web` 那一行还有 `[::]:8080`，这是 IPv6。Docker 发布端口时 IPv4 和 IPv6 都会发布；绑定 `127.0.0.1` 时只发布 IPv4 的本机地址，IPv6 不对外。

---

## 26.6 办法二：DOCKER-USER 链，只允许指定 IP

有的端口必须对外，但只想让部分电脑访问。比如 8081 是一个内部管理页面，只允许管理员电脑 192.168.1.20 访问。

26.4 节看到，FORWARD 链的第一条是 **DOCKER-USER**。这是 Docker 专门留给你写规则的地方：它排在 Docker 自己的 ACCEPT 前面，而且 Docker 不会去改它、重启 Docker 也不会清空它。

### 💻 动手：先手工加一条规则

把 site 恢复成对外发布：

```bash
docker rm -f site
docker run -d --name site -p 8081:80 nginx:1.30
```

加一条规则：从 ens33 进来、原来要访问 8081、来源不是 192.168.1.20 的，丢弃。

```bash
iptables -I DOCKER-USER -i ens33 -p tcp -m conntrack --ctorigdstport 8081 --ctdir ORIGINAL ! -s 192.168.1.20 -j DROP
iptables -L DOCKER-USER -n -v
```

```text
Chain DOCKER-USER (1 references)
 pkts bytes target     prot opt in     out     source               destination         
    0     0 DROP       tcp  --  ens33  *      !192.168.1.20         0.0.0.0/0            ctorigdstport 8081 ctdir ORIGINAL
```

| 部分 | 意思 |
|---|---|
| `-I DOCKER-USER` | 插入（Insert）到 DOCKER-USER 链的最前面 |
| `-i ens33` | 只管从 ens33 网卡进来的（局域网来的），不影响容器之间、本机的访问 |
| `-p tcp` | TCP 协议 |
| `-m conntrack --ctorigdstport 8081` | **原来的**目标端口是 8081 |
| `--ctdir ORIGINAL` | 只看“别人连进来”这个方向的数据包（下面的“改坏一处试试”解释为什么要加） |
| `! -s 192.168.1.20` | 来源不是 192.168.1.20（`!` 表示“不是”） |
| `-j DROP` | 丢弃 |
| `-v` | 列出时显示命中次数（pkts）和网卡（in） |

为什么要写 `--ctorigdstport 8081`，不写 `--dport 8081`？数据包到 FORWARD 链时已经被 DNAT 改过了，目标端口变成了容器的 80。`--dport 8081` 匹配不到；`conntrack --ctorigdstport` 查的是连接跟踪记录里**改之前**的端口，才是你在 `-p 8081:80` 里写的那个。

测试：

```bash
curl -s -m 3 -o /dev/null -w '%{http_code}\n' http://192.168.1.10:8081      # 在另一台电脑 192.168.1.20 上执行
curl -s -m 3 -o /dev/null -w '%{http_code}\n' http://192.168.1.10:8081      # 在另一台电脑 192.168.1.30 上执行
iptables -L DOCKER-USER -n -v
```

```text
200
```

```text
000
```

```text
Chain DOCKER-USER (1 references)
 pkts bytes target     prot opt in     out     source               destination         
    2   120 DROP       tcp  --  ens33  *      !192.168.1.20         0.0.0.0/0            ctorigdstport 8081 ctdir ORIGINAL
```

管理员电脑能访问，其他电脑连不上。命中次数 `2`：192.168.1.30 的 curl 在 3 秒里发了两次连接请求，都被丢弃了。

### 改坏一处试试：不加 --ctdir ORIGINAL

去掉 `--ctdir ORIGINAL`，外面来的访问照样能挡住，但会误伤一种情况：**容器自己去访问别的机器的 8081 端口**。实测让局域网里的 192.168.1.40 开一个 8081 端口的网页服务，在服务器上用容器去访问它：

```bash
docker run --rm alpine:3.24 sh -c 'wget -q -T 4 -O /dev/null http://192.168.1.40:8081/ && echo 成功 || echo 失败'
```

| DOCKER-USER 里的规则 | 容器访问 192.168.1.40:8081 | 192.168.1.20 访问本机 8081 | 192.168.1.30 访问本机 8081 |
|---|---|---|---|
| 不加 `--ctdir ORIGINAL` | `wget: download timed out`，失败 | 200 | 000 |
| 加 `--ctdir ORIGINAL` | 成功 | 200 | 000 |

原因：192.168.1.40 回给容器的数据包也是从 ens33 进来、要转发给容器的，它所属连接的“原来的目标端口”也是 8081，来源又不是 192.168.1.20，于是被丢掉了。`--ctdir ORIGINAL` 只匹配连接发起方向（别人连进来）的数据包，回程的包不受影响。

### 改坏一处试试：重启服务器后规则没了

用 `iptables` 命令手工加的规则**只在内存里**，服务器重启后就没了。（实测环境里重启 Docker 后规则还在，因为 Docker 不清空 DOCKER-USER；但整台服务器重启，内核的规则全部清空。）

### 💻 动手：写进 UFW 的配置，开机自动加载

UFW 每次启动（包括开机）都会加载 `/etc/ufw/after.rules`。把规则写进这个文件的末尾，就跟着 UFW 一起生效。先删掉刚才手工加的规则：

```bash
iptables -F DOCKER-USER
```

`-F`（flush）清空一条链里的所有规则。然后编辑文件：

```bash
sudo nano /etc/ufw/after.rules
```

在**文件最末尾**加上：

```text
# ---- Docker published ports: only 192.168.1.20 may access 8081 ----
*filter
:DOCKER-USER - [0:0]
-A DOCKER-USER -i ens33 -p tcp -m conntrack --ctorigdstport 8081 --ctdir ORIGINAL ! -s 192.168.1.20 -j DROP
COMMIT
```

| 行 | 意思 |
|---|---|
| `*filter` | 下面的规则属于 filter 表 |
| `:DOCKER-USER - [0:0]` | 声明 DOCKER-USER 链（没有就建一个）。开机时 UFW 比 Docker 先启动，这时链还不存在 |
| `-A DOCKER-USER ...` | 往链里追加（Append）规则，内容和上面手工加的一样 |
| `COMMIT` | 这一段结束，提交 |

文件里原来已经有一段 `*filter ... COMMIT`，新加的这一段要放在原来的 `COMMIT` **后面**，自成一段。

**注释只能写英文。** `ufw default ...` 命令会重写这个文件，重写时只认 ASCII 字符。实测注释里写了中文，之后执行 `sudo ufw default deny incoming` 就报错，默认策略也没改成：

```text
UnicodeEncodeError: 'ascii' codec can't encode characters in position 14-21: ordinal not in range(128)
```

（`ufw reload` 不受影响，所以写完马上 reload 看不出问题，以后改默认策略时才会出错。）

重新加载 UFW：

```bash
ufw reload
iptables -L DOCKER-USER -n -v
```

```text
Firewall reloaded
```

```text
Chain DOCKER-USER (1 references)
 pkts bytes target     prot opt in     out     source               destination         
    0     0 DROP       tcp  --  ens33  *      !192.168.1.20         0.0.0.0/0            ctorigdstport 8081 ctdir ORIGINAL
```

```bash
curl -s -m 3 -o /dev/null -w '%{http_code}\n' http://192.168.1.10:8081      # 在另一台电脑 192.168.1.30 上执行
curl -s -m 3 -o /dev/null -w '%{http_code}\n' http://192.168.1.10:8081      # 在另一台电脑 192.168.1.20 上执行
```

```text
000
```

```text
200
```

效果和手工加的一样。多次 `ufw reload` 规则也不会重复（实测 reload 两次后仍只有 1 条 DROP）。

![开机时 UFW 先加载 after.rules 建好 DOCKER-USER 链和规则，Docker 启动后不清空它](images/ch26-boot.png)

> ⚠ 整台服务器重启后规则自动生效，本书没有实机验证（实测环境不能重启）。重启后请用 `sudo iptables -L DOCKER-USER -n` 确认规则在，并从另一台电脑测一次。
>
> ⚠ 这条规则只管 IPv4。服务器的 IPv6 地址如果在局域网里能用，同样的端口仍然可以从 IPv6 访问；要挡就在 `/etc/ufw/after6.rules` 里加对应的 ip6tables 规则（未实机验证），或者干脆用办法一。

### 三件套

- **白话定义**：DOCKER-USER 是 iptables FORWARD 链里排第一的一条链，Docker 留给用户写规则，在 Docker 放行之前先检查。
- **业务场景**：内部管理页面必须对外发布，但只允许几台管理员电脑访问。
- **反例**：只给本机用的端口不要用这种办法，直接绑定 127.0.0.1 更简单、不会写错；规则写错了（比如把 `ens33` 写成不存在的网卡名），规则不报错但也不生效，一定要从另一台电脑实测。

---

## 🧱 类比

| 东西 | 日常生活里的类比 |
|---|---|
| UFW（INPUT 链） | 办公楼大门的门禁，管“进楼找人”的访客 |
| Docker 的 DNAT + FORWARD | 快递直接从后门的传送带送到某个办公室，不走大门 |
| `ufw deny 8081` | 在大门口贴“8081 室谢绝来访”，可传送带不经过大门 |
| 绑定 127.0.0.1 | 这个办公室根本不接外面的传送带，只有楼里的人能进 |
| DOCKER-USER 链 | 在传送带入口装一个检查员，只放行名单上的人的快递 |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| `ufw status` 显示 `8081/tcp DENY`，局域网仍能访问 | Docker 端口走 FORWARD 链，UFW 规则在 INPUT 链 | 绑定 127.0.0.1，或用 DOCKER-USER 链 |
| 开了 UFW 后 SSH 断了，再也连不上 | `ufw enable` 之前没有 `ufw allow 22/tcp` | 先放行 22 再 enable；已经断了只能去机房或用云服务器的控制台 |
| DOCKER-USER 里写了 `--dport 8081`，没效果 | 到 FORWARD 时端口已经被 DNAT 改成容器端口 | 用 `-m conntrack --ctorigdstport 8081` |
| 加了 DOCKER-USER 规则后，容器访问外面某台机器的同一个端口超时 | 回程的数据包也匹配上了 `--ctorigdstport` | 规则里加 `--ctdir ORIGINAL` |
| `ufw default ...` 报 `UnicodeEncodeError: 'ascii' codec can't encode characters` | `/etc/ufw/after.rules` 里写了中文注释 | 注释改成英文 |
| 服务器重启后 DOCKER-USER 规则没了 | 用 iptables 命令加的规则只在内存里 | 写进 `/etc/ufw/after.rules`，`ufw reload` |
| `ufw reload` 报错，防火墙规则全乱了 | after.rules 写错，比如少了 `COMMIT` 或放进了原来那一段的中间 | 新内容放在文件最末尾、自成 `*filter ... COMMIT` 一段 |

## 🎯 动手练习

**练习 1：把一个对外的管理端口收回来**

服务器上有人用 `docker run -d --name admin -p 9090:80 nginx:1.30` 跑了一个管理页面。先从另一台电脑确认它能被访问，然后改成只有服务器自己能访问。

验收标准：

- 改之前：另一台电脑访问 `http://192.168.1.10:9090` 得到 `200`；
- 改之后：另一台电脑得到 `000`，服务器上 `curl http://localhost:9090` 得到 `200`；`docker port admin` 显示 `127.0.0.1:9090`。

**练习 2：允许两台电脑访问**

把 26.6 节的规则改成：8081 端口只允许 192.168.1.20 和 192.168.1.21 两台电脑访问，其他电脑都不行。写进 `/etc/ufw/after.rules`。

提示：DOCKER-USER 里的 `-j RETURN` 表示“不在这里处理，回到 FORWARD 链继续往下走”，也就是交给 Docker 自己的规则放行。

验收标准：192.168.1.20 和 192.168.1.21 得到 `200`，192.168.1.30 得到 `000`。

卡住了看文末参考答案。

## 📌 一句话总结

Docker 端口绕过 UFW：只给本机用的绑定 127.0.0.1，必须对外的用 DOCKER-USER 限制来源。

## 下一章

这是正文的最后一章。附录 A 把全书用到的命令按用途整理成速查表，附录 B 按报错信息整理了常见问题的排查方法。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

### 练习 1

思路：端口绑定是创建容器时定的，改不了，只能删了重建，`-p` 前面加上 `127.0.0.1:`。

```bash
curl -s -m 3 -o /dev/null -w '%{http_code}\n' http://192.168.1.10:9090      # 在另一台电脑 192.168.1.30 上执行
```

```text
200
```

```bash
docker rm -f admin && docker run -d --name admin -p 127.0.0.1:9090:80 nginx:1.30
curl -s -m 3 -o /dev/null -w '%{http_code}\n' http://192.168.1.10:9090      # 在另一台电脑 192.168.1.30 上执行
```

```text
000
```

```bash
curl -s -o /dev/null -w '%{http_code}\n' http://localhost:9090; docker port admin
```

```text
200
80/tcp -> 127.0.0.1:9090
```

如果这个容器里有数据（挂了数据卷），删容器不影响卷，重建时挂上同一个卷即可（第 8 章）。

### 练习 2

思路：先用两条 RETURN 把允许的两台电脑“放过去”，最后一条把其他访问 8081 的都丢掉。顺序很重要：规则从上往下匹配，DROP 必须在最后。

`/etc/ufw/after.rules` 末尾那一段改成：

```text
# ---- Docker published ports: only 192.168.1.20/21 may access 8081 ----
*filter
:DOCKER-USER - [0:0]
-A DOCKER-USER -i ens33 -p tcp -m conntrack --ctorigdstport 8081 --ctdir ORIGINAL -s 192.168.1.20 -j RETURN
-A DOCKER-USER -i ens33 -p tcp -m conntrack --ctorigdstport 8081 --ctdir ORIGINAL -s 192.168.1.21 -j RETURN
-A DOCKER-USER -i ens33 -p tcp -m conntrack --ctorigdstport 8081 --ctdir ORIGINAL -j DROP
COMMIT
```

```bash
sudo ufw reload
sudo iptables -L DOCKER-USER -n
```

```text
Firewall reloaded
```

```text
Chain DOCKER-USER (1 references)
target     prot opt source               destination         
RETURN     tcp  --  192.168.1.20         0.0.0.0/0            ctorigdstport 8081 ctdir ORIGINAL
RETURN     tcp  --  192.168.1.21         0.0.0.0/0            ctorigdstport 8081 ctdir ORIGINAL
DROP       tcp  --  0.0.0.0/0            0.0.0.0/0            ctorigdstport 8081 ctdir ORIGINAL
```

分别在三台电脑上访问 `http://192.168.1.10:8081`：

```text
192.168.1.20 → 200
192.168.1.21 → 200
192.168.1.30 → 000
```

允许的电脑多了，也可以写成网段，例如 `-s 192.168.1.0/28`（192.168.1.0～192.168.1.15）。
