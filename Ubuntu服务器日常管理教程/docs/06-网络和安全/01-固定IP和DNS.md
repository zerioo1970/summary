# 第 6-1 章 配置固定 IP 和 DNS

## 这一章解决什么问题

到现在为止，服务器的 IP 地址 `192.168.1.50` 是路由器通过 DHCP 自动分配的。自动分配的地址可能会变：路由器重启、虚拟机关机几天，再开机可能就成了 `192.168.1.57`，于是 `ssh web01` 连不上、网站打不开、别的机器上写死的地址全部失效。服务器的地址应该**固定**下来。

这一章先讲清楚网络的四个基本设置（IP 地址、子网掩码、网关、DNS）各管什么，再用 `ip` 命令看懂服务器当前的网络状态，然后修改 netplan 配置文件把地址设成固定的。改网络配置最大的风险是**改错之后 ssh 断开、再也连不上**，所以重点讲 `netplan try`：它会先试用新配置，你不确认就自动改回去。最后讲 DNS：服务器用谁来把域名换成 IP，怎么查、怎么改。

## 开始之前

- 前面你已经会了：`ssh web01` 登录（第 1-2、1-3 章），`sudo`、`nano`（第 2-4 章），`cp` 备份配置文件（第 2-4 章），tmux（第 5-4 章）。
- 需要的环境：VMware 虚拟机，网络是第 1-1 章设置的**桥接模式**，和你的 Windows 电脑在同一个局域网（下面假设网段是 `192.168.1.x`，路由器是 `192.168.1.1`）。
- **改网络之前，打开 VMware 里虚拟机的控制台窗口**（不是 ssh），用 ubuntu 登录好放着。万一网络改坏、ssh 进不去，还能在控制台里改回来。
- 本章的新概念有三个：**IP 地址、子网掩码、网关、DNS** 这一组设置，**netplan 配置文件**，**`netplan try` 自动回滚**。

> **关于本章的实测**：测试环境里用一块虚拟网卡（dummy 类型）模拟服务器的 `ens33`，地址 `192.168.1.50/24`、网关 `192.168.1.1`。`ip` 命令的输出、netplan 配置文件的检查和生成（`netplan get`、`netplan generate`）以及各种写错时的报错都是实测的。测试环境里没有运行 systemd，网络配置不能真正应用到网卡上，所以 `netplan try`、`netplan apply` 的过程和 `resolvectl` 的输出**未实机验证**（`netplan try` 的提示文字取自 netplan 源码）。和真机相比，dummy 网卡的状态显示为 `UNKNOWN`、标志里有 `NOARP`，真机上是 `UP` 和 `MULTICAST`，正文里会指出来。

---

## 6-1.1 四个设置各管什么

![局域网里的四个设置](image/6-1-01-局域网里的地址.png)

| 设置 | 白话 | 本教程的值 | 设错了会怎样 |
|---|---|---|---|
| **IP 地址** | 这台机器在网络里的门牌号，同一个网段里不能重复 | `192.168.1.50` | 和别的机器重复：两台都时断时续 |
| **子网掩码**（前缀长度） | 哪些地址算"自己人"（同一网段）。`/24` 就是 `255.255.255.0`，表示前三段相同的都是同一网段 | `/24` | 写错：本该直接访问的机器访问不到 |
| **网关**（gateway） | 去别的网段（包括上网）时，把数据交给谁。一般是路由器 | `192.168.1.1` | 局域网能通，上不了网（`apt update` 失败） |
| **DNS 服务器** | 把 `cn.archive.ubuntu.com` 这样的域名换成 IP 地址 | `223.5.5.5`、`119.29.29.29` | `ping 223.5.5.5` 能通，`ping www.ubuntu.com` 却报找不到主机 |

**`/24` 怎么理解**：IPv4 地址是 4 段数字、共 32 位。`/24` 表示前 24 位（前三段）是网段号，后 8 位是这一网段里的机器号。所以 `192.168.1.50/24` 的网段是 `192.168.1.0` 到 `192.168.1.255`，其中 `.0` 和 `.255` 有特殊用途，可用的是 `.1` 到 `.254`。家庭和小公司的网络几乎都是 `/24`。

### 和 Windows 的对照

| 要做的事 | Windows Server | Ubuntu Server |
|---|---|---|
| 看 IP 地址 | `ipconfig`、`ipconfig /all` | `ip address`（简写 `ip a`） |
| 看网关、路由 | `route print`、`ipconfig` 里的"默认网关" | `ip route` |
| 设固定 IP | 网络适配器 → 属性 → Internet 协议版本 4 → "使用下面的 IP 地址" | 改 `/etc/netplan/` 下的 YAML 文件，再 `netplan try` |
| 设 DNS | 同一个对话框里"使用下面的 DNS 服务器地址" | 同一个 YAML 文件里的 `nameservers` |
| 查域名解析 | `nslookup` | `resolvectl query`、`dig`、`nslookup` |
| 改错了自动恢复 | 没有（远程桌面断了就只能去机房） | `netplan try` 超时不确认就自动改回去 |

---

## 6-1.2 看当前的网络：ip 命令

### 网卡和地址

```bash
ubuntu@web01:~$ ip -br address
lo               UNKNOWN        127.0.0.1/8 ::1/128 
ens33            UNKNOWN        192.168.1.50/24 fe80::20c:29ff:fe3a:5b7c/64 
```

（实测。）`-br`（brief）一张网卡一行，最适合先看一眼。

| 列 | 意思 |
|---|---|
| 第 1 列 | 网卡名。`lo` 是本机回环（只在机器内部用）；`ens33` 是 VMware 虚拟网卡的常见名字，有的虚拟机或云服务器上叫 `ens160`、`eth0`、`enp0s3` |
| 第 2 列 | 状态。真机上 `ens33` 应该是 **`UP`**；测试环境的虚拟网卡显示 `UNKNOWN` |
| 后面 | 地址。`192.168.1.50/24` 是 IPv4；`fe80::` 开头的是 IPv6 的本地地址，系统自动生成，不用管 |

**记下你的网卡名**，后面配置文件里要写它。

详细信息：

```bash
ubuntu@web01:~$ ip address show ens33
2: ens33: <BROADCAST,NOARP,UP,LOWER_UP> mtu 1500 qdisc noqueue state UNKNOWN group default qlen 1000
    link/ether 00:0c:29:3a:5b:7c brd ff:ff:ff:ff:ff:ff
    inet 192.168.1.50/24 scope global ens33
       valid_lft forever preferred_lft forever
    inet6 fe80::20c:29ff:fe3a:5b7c/64 scope link proto kernel_ll 
       valid_lft forever preferred_lft forever
```

（实测。）

| 部分 | 意思 |
|---|---|
| `<…UP,LOWER_UP>` | `UP` 网卡已启用，`LOWER_UP` 网线（虚拟机里是虚拟连线）已接通。真机上还会有 `MULTICAST`，没有 `NOARP` |
| `link/ether 00:0c:29:…` | MAC 地址（网卡的硬件地址），VMware 虚拟网卡都以 `00:0c:29` 开头 |
| `inet 192.168.1.50/24` | IPv4 地址 |
| `scope global` | 这个地址可以和别的机器通信 |
| `valid_lft forever` | 地址有效期。**用 DHCP 自动获取时，这里是一个秒数（比如 `valid_lft 86123sec`），`inet` 那一行还会有 `dynamic` 字样**；固定地址是 `forever`（⚠ DHCP 时的显示未实机验证） |

所以 `ip a` 一眼就能看出地址是自动获取的还是固定的：有 `dynamic` 就是 DHCP 分的。

只要地址，不要别的：

```bash
ubuntu@web01:~$ hostname -I
192.168.1.50 
```

（实测。）

### 路由：网关在哪

```bash
ubuntu@web01:~$ ip route
default via 192.168.1.1 dev ens33 
192.168.1.0/24 dev ens33 proto kernel scope link src 192.168.1.50 
```

（实测。）

| 行 | 意思 |
|---|---|
| `default via 192.168.1.1 dev ens33` | **默认路由**：不知道往哪送的数据，都从 `ens33` 交给 `192.168.1.1`（网关）。没有这一行就上不了网 |
| `192.168.1.0/24 dev ens33 … src 192.168.1.50` | 去 `192.168.1.x` 的数据直接从 `ens33` 发出去，不经过网关 |

DHCP 获取时，默认路由行后面还有 `proto dhcp`（⚠ 未实机验证）。

---

## 6-1.3 先在路由器上确认一个不会冲突的地址

固定地址最怕和别的机器撞车。选地址之前：

1. **看路由器的 DHCP 地址池**：登录路由器管理页面（一般是 `http://192.168.1.1`），在"DHCP 服务器"里看分配范围，比如 `192.168.1.100` 到 `192.168.1.199`。固定地址要选**范围以外**的，比如 `192.168.1.50`，这样路由器不会把它再分给别的设备。
2. **确认现在没人在用**：在 Windows 上 `ping 192.168.1.50`。如果服务器当前就是这个地址，能通是正常的；如果服务器是别的地址，而这个地址也能 ping 通，说明已经有别的设备在用，换一个。

```powershell
PS C:\Users\zhang> ping 192.168.1.50
```

（⚠ Windows 这一步未实机验证。）

> **另一种做法**：很多路由器支持"DHCP 静态分配 / 地址保留"：按 MAC 地址（上一节的 `00:0c:29:…`）永远分同一个 IP。这样服务器上什么都不用改，也是固定地址。公司网络里通常由网管统一分配，先问网管要地址。

---

## 6-1.4 netplan 配置文件

![netplan 怎么生效](image/6-1-02-netplan怎么生效.png)

Ubuntu Server 的网络配置写在 `/etc/netplan/` 下的 YAML 文件里，由 **netplan** 转换成真正的网络配置，再交给 `systemd-networkd` 去设置网卡。

```bash
ubuntu@web01:~$ ls -l /etc/netplan/
total 4
-rw------- 1 root root 64 Dec 11 15:21 50-cloud-init.yaml
ubuntu@web01:~$ sudo cat /etc/netplan/50-cloud-init.yaml
network:
  version: 2
  ethernets:
    ens33:
      dhcp4: true
```

（实测。测试环境里按安装程序的写法准备了这个文件；你的服务器上文件名一般是 `50-cloud-init.yaml`，内容可能多几行注释或 `match`、`set-name`。）权限是 `-rw-------`（600），只有 root 能读，所以 `cat` 要加 sudo。

**YAML 格式要点**：

| 规则 | 说明 |
|---|---|
| 用缩进表示层级 | `ens33` 在 `ethernets` 下面，`dhcp4` 在 `ens33` 下面 |
| **缩进只能用空格，不能用 Tab** | 同一层级的缩进空格数必须完全一样，惯例每层 2 个空格 |
| `名字: 值` | 冒号后面要有一个空格 |
| `- 值` | 列表的一项 |

这个文件的意思："第 2 版格式；以太网卡 `ens33`；用 DHCP 获取 IPv4 地址"。

`netplan get` 显示 netplan 读到的（合并所有文件后的）配置：

```bash
ubuntu@web01:~$ sudo netplan get
network:
  version: 2
  ethernets:
    ens33:
      dhcp4: true
```

（实测。）

### cloud-init 会不会把文件改回去

文件名里的 `cloud-init` 表示它是安装时由 cloud-init 生成的。在 VMware 里用 ISO 安装的服务器，cloud-init 在第一次开机后就不再改网络配置，直接修改这个文件即可。在云服务器上，网络通常由云平台通过 cloud-init 管理，**云服务器不要按本章改 IP**，地址在云控制台里设（⚠ 未实机验证）。

---

## 6-1.5 改成固定 IP

### 步骤 1：备份

```bash
ubuntu@web01:~$ sudo cp /etc/netplan/50-cloud-init.yaml /root/50-cloud-init.yaml.bak
```

备份放在 `/root`，**不要放在 `/etc/netplan/` 里**：netplan 会读取这个目录下所有 `.yaml` 文件，一个叫 `xxx.yaml.bak` 的文件虽然不会被读（扩展名不是 `.yaml`），但很容易被误改成 `.yaml` 后两份配置同时生效。

### 步骤 2：写新配置

```bash
ubuntu@web01:~$ sudo nano /etc/netplan/50-cloud-init.yaml
```

把内容改成（网卡名、地址按你的情况改）：

```yaml
network:
  version: 2
  ethernets:
    ens33:
      dhcp4: false
      addresses:
        - 192.168.1.50/24
      routes:
        - to: default
          via: 192.168.1.1
      nameservers:
        addresses: [223.5.5.5, 119.29.29.29]
```

| 行 | 意思 |
|---|---|
| `dhcp4: false` | 不再用 DHCP |
| `addresses:` 下的 `- 192.168.1.50/24` | 固定地址和前缀长度。**`/24` 不能省** |
| `routes:` 下 `to: default`、`via: 192.168.1.1` | 默认路由（网关）。`to: default` 就是 `ip route` 里的 `default` |
| `nameservers:` 下的 `addresses:` | DNS 服务器。`223.5.5.5` 是阿里的公共 DNS，`119.29.29.29` 是腾讯的；公司网络里一般填路由器地址或公司的 DNS |

`[223.5.5.5, 119.29.29.29]` 是 YAML 的另一种列表写法，和每行一个 `- ` 等价。

### 步骤 3：检查配置

```bash
ubuntu@web01:~$ sudo netplan get ethernets.ens33
addresses:
- "192.168.1.50/24"
nameservers:
  addresses:
  - 223.5.5.5
  - 119.29.29.29
dhcp4: false
routes:
- to: "default"
  via: "192.168.1.1"
```

（实测。）`netplan get` 后面跟路径，只看这一部分。它能显示出来，说明 YAML 格式是对的。

```bash
ubuntu@web01:~$ sudo netplan generate
ubuntu@web01:~$ echo $?
0
```

（实测，没有输出、退出码 0 就是通过。测试环境里还多了一行和测试环境有关的 `Failed to send reload request`，你的服务器上不会出现。）`netplan generate` 只生成配置、**不应用到网卡**，用来检查最安全。它生成的文件（实测）：

```bash
ubuntu@web01:~$ cat /run/systemd/network/10-netplan-ens33.network
[Match]
Name=ens33

[Network]
LinkLocalAddressing=ipv6
Address=192.168.1.50/24
DNS=223.5.5.5
DNS=119.29.29.29

[Route]
Destination=0.0.0.0/0
Gateway=192.168.1.1
```

你写的每一项都在里面：`Address`、`DNS`、`Gateway`。这个文件在 `/run` 下，重启后由 netplan 重新生成，**不要直接改它**。

### 步骤 4：试用新配置：netplan try

**在 tmux 里执行**（第 5-4 章）。如果新地址和当前 ssh 连接用的地址不同，执行后 ssh 会断开；在 tmux 里，`netplan try` 本身不会因为 ssh 断开而中断，到时间会自动改回去。

```bash
ubuntu@web01:~$ tmux new -s net
ubuntu@web01:~$ sudo netplan try
```

> ⚠ 以下过程未实机验证，提示文字取自 netplan 源码。

屏幕上显示：

```text
Do you want to keep these settings?


Press ENTER before the timeout to accept the new configuration


Changes will revert in 120 seconds
```

秒数每秒减 1。这时：

1. **另开一个 PowerShell 窗口**，用新地址登录：`ssh ubuntu@192.168.1.50`（地址没变就照常 `ssh web01`）。
2. 能登录，在新窗口里检查：`ip -br a` 地址对、`ip route` 有 `default via 192.168.1.1`、`ping -c 2 223.5.5.5` 能通。
3. 都没问题，回到执行 `netplan try` 的窗口（或 `tmux attach -t net` 回去），**按回车确认**，显示 `Configuration accepted.`
4. 新地址登录不上，或者检查不对：**什么都不用做**，120 秒后显示 `Reverting.`，自动恢复原来的配置。

`netplan try --timeout 60` 可以把等待时间改成 60 秒。

> `netplan try` 拒绝执行时（比如配置里有它不能回滚的设置），会提示用 `netplan apply`。`sudo netplan apply` 直接应用、不会自动回滚，只在控制台窗口里、确定配置正确时使用。

### 步骤 5：确认

```bash
ubuntu@web01:~$ ip address show ens33
```

`inet 192.168.1.50/24` 那一行**没有 `dynamic`**，`valid_lft forever`，地址就固定下来了。重启服务器后再看一次，地址不变才算彻底完成。

**看到什么算做对**：`netplan generate` 没有报错；`netplan try` 确认后新地址能 ssh 登录；`ip a` 里没有 `dynamic`；`ping -c 2 www.ubuntu.com` 能通（地址和 DNS 都对）。

### 改回 DHCP

```bash
ubuntu@web01:~$ sudo cp /root/50-cloud-init.yaml.bak /etc/netplan/50-cloud-init.yaml
ubuntu@web01:~$ sudo netplan try
```

---

## 6-1.6 改坏一处试试：netplan 的几种报错

下面每一种都是在测试环境里故意写错、执行 `sudo netplan generate` 得到的（实测）。报错里的 `文件:行:列` 指出出错位置。

### 缩进不一致

`addresses:` 少了一个空格（5 个而不是 6 个）：

```text
/etc/netplan/50-cloud-init.yaml:6:6: Invalid YAML: inconsistent indentation:
     addresses:
```

"第 6 行第 6 列，缩进不一致"。

### 用了 Tab

用 Tab 键缩进了 `dhcp4` 那一行：

```text
/etc/netplan/50-cloud-init.yaml:5:1: Invalid YAML: tabs are not allowed for indent:
	dhcp4: false
^
```

"不允许用 Tab 缩进"。nano 里按 Tab 键默认插入的就是 Tab，**缩进一律按空格键**。

### 地址没写 /24

```text
/etc/netplan/50-cloud-init.yaml:7:9: Error in network definition: address '192.168.1.50' is missing /prefixlength
        - 192.168.1.50
```

"地址缺少 /前缀长度"。

### 用了旧写法 gateway4，又写了 routes

网上很多老教程用 `gateway4: 192.168.1.1` 设网关。在 26.04 上（实测）：

```text
** (configure:56): WARNING **: 15:22:29.884: `gateway4` has been deprecated, use default routes instead.
See the 'Default routes' section of the documentation for more details.
……
Error: Conflicting default route declarations for IPv4 (table: main, metric: default), first declared in ens33 but also in ens33
```

第一行说 `gateway4` 已经弃用，要用 `routes: - to: default`；和 `routes` 同时写，就成了"两条默认路由冲突"。**只用 `routes` 写法**。

### 文件权限太宽

把文件权限改成 644 后（实测）：

```text
** (configure:31): WARNING **: 15:22:29.519: Permissions for /etc/netplan/50-cloud-init.yaml are too open. Netplan configuration should NOT be accessible by others.
```

只是警告，配置照样生效。但文件里可能有 Wi-Fi 密码之类的内容，按它说的改回 600：

```bash
ubuntu@web01:~$ sudo chmod 600 /etc/netplan/50-cloud-init.yaml
```

**改完必须先 `netplan generate`（或 `netplan get`）通过，再 `netplan try`**，和第 4-1 章"先 `nginx -t` 再 reload"是同一个习惯。

---

## 6-1.7 DNS：服务器用谁解析域名

### Ubuntu 的 DNS 是怎么工作的

```bash
ubuntu@web01:~$ ls -l /etc/resolv.conf
lrwxrwxrwx 1 root root 39 Dec 11 15:20 /etc/resolv.conf -> ../run/systemd/resolve/stub-resolv.conf
```

（实测。）程序查域名时读 `/etc/resolv.conf`；它是一个链接，指向 **systemd-resolved** 管理的文件，里面写的是 `nameserver 127.0.0.53`（⚠ 未实机验证）。也就是说，所有程序都先问本机的 `127.0.0.53`（systemd-resolved），再由它去问你在 netplan 里配的 `223.5.5.5`、`119.29.29.29`，并把结果缓存起来。

```mermaid
graph TB
    A["程序要访问<br/>cn.archive.ubuntu.com"] --> B["读 /etc/resolv.conf<br/>nameserver 127.0.0.53"]
    B --> C["systemd-resolved<br/>有缓存就直接回答"]
    C --> D["netplan 里配的 DNS<br/>223.5.5.5"]
```

所以：**不要直接编辑 `/etc/resolv.conf`**，改了会被覆盖；DNS 服务器在 netplan 文件里改。

### 查看当前用的 DNS

```bash
ubuntu@web01:~$ resolvectl status ens33
```

> ⚠ 未实机验证（测试环境没有运行 systemd-resolved）。输出里 `Current DNS Server:` 是正在用的那个，`DNS Servers:` 列出全部，应该是你在 netplan 里写的两个地址。

### 测试解析

```bash
ubuntu@web01:~$ resolvectl query www.ubuntu.com
```

（⚠ 未实机验证。）用系统配置的 DNS 解析，显示 IP 地址和用了哪个网卡的 DNS。

`dig` 可以指定直接问某个 DNS 服务器，用来判断"是 DNS 服务器的问题，还是本机配置的问题"（实测）：

```bash
ubuntu@web01:~$ dig +short www.ubuntu.com @223.5.5.5
185.125.190.21
185.125.190.29
185.125.190.20
```

`@223.5.5.5` 指定 DNS 服务器，`+short` 只要结果。去掉 `+short` 会显示完整的问答过程，其中 `ANSWER SECTION` 是答案（实测）：

```text
;; ANSWER SECTION:
www.ubuntu.com.		60	IN	A	185.125.190.20
www.ubuntu.com.		60	IN	A	185.125.190.29
www.ubuntu.com.		60	IN	A	185.125.190.21
```

`60` 是这条记录可以缓存 60 秒，`A` 表示 IPv4 地址。`dig` 来自 `bind9-dnsutils` 软件包，Ubuntu Server 一般自带；没有的话 `sudo apt install bind9-dnsutils`。熟悉 Windows 的话，`nslookup www.ubuntu.com 223.5.5.5` 也可以用。

### /etc/hosts：本机自己的"通讯录"

```bash
ubuntu@web01:~$ getent hosts web01 localhost
127.0.1.1       web01
127.0.0.1       localhost
```

（实测。）`/etc/hosts` 里写的名字不经过 DNS，直接用这里的地址，和 Windows 的 `C:\Windows\System32\drivers\etc\hosts` 一样。想让服务器用名字访问局域网里另一台机器（比如数据库服务器 `db01`），加一行：

```bash
ubuntu@web01:~$ echo '192.168.1.51 db01' | sudo tee -a /etc/hosts
```

`getent hosts 名字` 按系统的规则查（先 hosts、再 DNS），比 `dig` 更接近程序实际看到的结果。

---

## 6-1.8 网络不通时先查哪几样

| 现象 | 先查 | 常见原因 |
|---|---|---|
| `ip a` 里网卡没有地址 | `sudo netplan get`、`ip -br link` | 配置文件里网卡名写错；网卡 `DOWN` |
| 局域网能通，`ping 223.5.5.5` 不通 | `ip route` 有没有 `default via` | 网关没配或配错 |
| `ping 223.5.5.5` 通，`ping www.ubuntu.com` 报 `Temporary failure in name resolution` | `resolvectl status`、`dig @223.5.5.5` | DNS 没配、配错，或 DNS 服务器连不上 |
| 改完 IP 后 ssh 连不上 | VMware 控制台登录 | 新地址和别的机器冲突、网段写错；用控制台把备份拷回来再 `netplan apply` |

`ping` 的用法下一章细讲，这里只用 `ping -c 2 地址`（发 2 个包就停；不加 `-c` 会一直发，按 `Ctrl+C` 停）。

---

## 🧱 类比

IP 地址是你家的门牌号，子网掩码说明"哪几栋楼算同一个小区"，小区里的人直接串门；去小区外面，一律交给门卫（网关）转送。DNS 像 114 查号台：你只知道"阿里巴巴"，查号台告诉你电话号码。netplan 配置文件是你填好交给物业的登记表，`netplan try` 是物业说"先按新表试 2 分钟，你没回来签字确认，我就把旧门牌挂回去"。

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| `Invalid YAML: tabs are not allowed for indent` | 用 Tab 缩进（实测） | 删掉 Tab，用空格 |
| `Invalid YAML: inconsistent indentation` | 同一层的空格数不一样（实测） | 对齐，每层 2 个空格 |
| `address '…' is missing /prefixlength` | 地址后面没写 `/24`（实测） | 写成 `192.168.1.50/24` |
| `gateway4 has been deprecated` 和默认路由冲突 | 用了老教程的写法（实测） | 改成 `routes: - to: default via: …` |
| `Permissions … are too open` | 文件权限不是 600（实测） | `sudo chmod 600` |
| 改了 `/etc/resolv.conf`，过一会儿又变回去了 | 它由 systemd-resolved 管理 | DNS 写在 netplan 文件里 |
| 设了固定 IP 后，过几天出现地址冲突 | 选的地址在路由器 DHCP 范围内 | 选范围以外的地址，或在路由器上做地址保留 |
| `netplan apply` 后 ssh 断开、连不上 | 新配置有错，`apply` 不会自动回滚 | 用 `netplan try`；已经断了就去 VMware 控制台恢复备份 |

---

## 🎯 动手练习

### 练习 1：读出当前的网络设置

不看任何配置文件，只用命令查出：网卡名、IP 地址和前缀长度、网关、地址是不是 DHCP 获取的、MAC 地址。

**验收标准**：每一项都能指出是哪条命令的哪一行告诉你的。

### 练习 2：找出配置文件里的错误

下面这份配置有 3 处错误，找出来并改正（`·` 表示空格，`→` 表示 Tab）：

```text
network:
··version: 2
··ethernets:
····ens33:
······dhcp4: false
······addresses:
········- 192.168.1.50
······gateway4: 192.168.1.1
→     nameservers:
········addresses: [223.5.5.5]
```

**验收标准**：说出 3 处错误；写出改正后的完整文件；用 `sudo netplan generate` 检查，没有报错。

卡住了看文末参考答案。

---

## 📌 一句话总结

IP、掩码、网关、DNS 写在 netplan YAML 里，缩进用空格；先 generate 检查，再在 tmux 里 netplan try。

## 下一章

[第 6-2 章 端口和网络连接排查](02-端口和连接排查.md)：`ss -tlnp` 看谁在监听哪个端口；`ping`、`curl`、`nc`、`tracepath` 怎么用；"服务起来了但外面访问不到"按什么顺序查。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

```bash
ubuntu@web01:~$ ip -br address
ubuntu@web01:~$ ip address show ens33
ubuntu@web01:~$ ip route
```

| 要查的 | 从哪里看 |
|---|---|
| 网卡名 | `ip -br address` 第 1 列，除 `lo` 以外的那个，如 `ens33` |
| IP 地址和前缀 | `ip address show ens33` 里 `inet 192.168.1.50/24` |
| 网关 | `ip route` 里 `default via 192.168.1.1` |
| 是否 DHCP | `inet` 那一行有没有 `dynamic`，`valid_lft` 是秒数还是 `forever` |
| MAC 地址 | `link/ether 00:0c:29:3a:5b:7c` |

（输出见 6-1.2，实测。）

思路：`-br` 先看全局，再对具体网卡看详情；网关是路由表里的默认路由。

### 练习 2

三处错误：

1. `- 192.168.1.50` 缺少 `/24`。
2. 用了 `gateway4`，应改为 `routes:` 下的 `to: default`、`via: 192.168.1.1`。
3. `nameservers:` 前面是 Tab 加空格，要改成 6 个空格。

改正后：

```yaml
network:
  version: 2
  ethernets:
    ens33:
      dhcp4: false
      addresses:
        - 192.168.1.50/24
      routes:
        - to: default
          via: 192.168.1.1
      nameservers:
        addresses: [223.5.5.5]
```

```bash
ubuntu@web01:~$ sudo netplan generate
ubuntu@web01:~$ echo $?
0
```

（三种错误各自的报错和改正后的检查都在 6-1.6、6-1.5 实测过。）

思路：先用 `netplan generate` 让它报错，按报错的行号一处处改；YAML 的错误会先报出来，改完格式再报内容上的错误（比如缺 `/24`）。
