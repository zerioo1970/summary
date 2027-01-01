# 第 35 章 用 apt 管理软件：安装、删除、升级、查询

> 所属部分：第七部分 软件管理　·　预计用时：50 分钟（阅读 20 分钟 + 动手 30 分钟）

## 这一章学什么

第 34 章讲了软件包、依赖和软件源的原理。这一章是日常操作：用 `apt` 完成软件管理的所有常见工作：

- 找软件：`apt search`、`apt show`、`apt list`。
- 装软件：`apt install`，看懂它问你的那一屏信息。
- 删软件：`remove`、`purge`、`autoremove` 三者删到什么程度。
- 升级：`apt update`、`apt upgrade`、`apt full-upgrade`，以及升级时「配置文件冲突」的提示该怎么选。
- 其他：不让某个软件升级（hold）、查安装历史、Ubuntu Pro。

学完这一章，你能做到：

- 根据需要找到软件包名，装上、用上、删干净。
- 定期升级系统，遇到配置文件冲突知道按 D 看差异、按需要选 N 或 Y。
- 用 `dpkg -l | grep ^rc`、`apt autoremove` 清理残留。

本章有三个新概念：自动安装的包（autoremove）、配置文件保留（remove 和 purge）、配置文件冲突。

## 开始之前

- 第 34 章讲了 deb 包、依赖、软件源、`apt update`、dpkg；第 33 章讲了 sudo。
- 第 2 章 2.6 节提前用过 `sudo apt install distro-info`，第 5 章做过 `sudo apt update && sudo apt upgrade`，这一章把它们讲完整。
- 本章会装几个小软件：tree（树形显示目录）、zsh（另一种 Shell）、figlet（把文字变成大字），做完都会删掉。
- 需要联网。在国内连官方软件源可能很慢，可以先看第 36 章换成国内镜像，再回来做。

> 实测说明：本章的输出是在 Ubuntu 官方 26.04.1 WSL 安装包里实测的。带 sudo 的 apt 命令在写作环境里以 root 在伪终端里运行，屏幕输出是实测的最后一屏；写作环境特有的几行报错（权限模拟造成的 chown 失败）已删去。写作环境没有升级过，所以显示 215 个包可以升级，`Space needed` 后面的可用空间也和你的电脑不同。

---

## 35.1 找软件

### 原理

装软件前要知道它的**包名**。包名常常和命令名一样（tree 包提供 tree 命令），但也有不一样的（`dig` 命令在 `bind9-dnsutils` 包里，第 65 章）。apt 在本机的索引里搜索，所以先 `sudo apt update`（第 34 章）。

![apt 常用命令一览：update、upgrade、full-upgrade、install、remove、purge、autoremove、search、show、list 的作用；写脚本用 apt-get 和 apt-cache](images/ch35-01-apt常用命令.png)

*图 35-1　apt 常用命令一览（示意图）*

### 执行步骤

> 执行位置：`~`。搜索和查看不需要 sudo。

#### 第 1 步　搜索

```
zhang@ZHANG-PC:~$ apt search tree | head -n 8
Sorting...
Full Text Search...
389-ds-base/resolute 3.1.2+vendor1-2 amd64
  389 Directory Server suite - server

ack/resolute 3.8.1-1 all
  grep-like program specifically for large source trees

zhang@ZHANG-PC:~$ apt search --names-only '^tree$'
Sorting...
Full Text Search...
tree/resolute 2.3.1-1 amd64
  displays an indented directory tree, in color
```

`apt search` 在包名**和说明**里找，说明里提到 tree 的包有很多。`--names-only` 只在包名里找，`'^tree$'` 是正则表达式（第 23 章）：名字正好是 tree。每个结果两行：`包名/所在的软件源 版本 CPU类型`，下一行是一句话说明。

#### 第 2 步　查看详细信息

```
zhang@ZHANG-PC:~$ apt show tree | head -n 11
Package: tree
Version: 2.3.1-1
Priority: optional
Section: universe/utils
Origin: Ubuntu
Maintainer: Ubuntu Developers <ubuntu-devel-discuss@lists.ubuntu.com>
Original-Maintainer: Florian Ernst <florian@debian.org>
Bugs: https://bugs.launchpad.net/ubuntu/+filebug
Installed-Size: 125 kB
Depends: libc6 (>= 2.38)
Homepage: http://oldmanprogrammer.net/source.php?dir=projects/tree
```

`Section: universe/utils`：它在 universe 分类里（第 34 章）。

#### 第 3 步　列出已安装的和可以升级的

```
zhang@ZHANG-PC:~$ apt list --installed | wc -l
545
zhang@ZHANG-PC:~$ apt list --upgradable | head -n 5
Listing...
apt/resolute-updates 3.2.2ubuntu0.1 amd64 [upgradable from: 3.2.0]
base-files/resolute-updates 14ubuntu6.3 amd64 [upgradable from: 14ubuntu6.2]
binutils-common/resolute-updates,resolute-security 2.46-3ubuntu2.2 amd64 [upgradable from: 2.46-3ubuntu2]
binutils-x86-64-linux-gnu/resolute-updates,resolute-security 2.46-3ubuntu2.2 amd64 [upgradable from: 2.46-3ubuntu2]
```

第一行 `Listing...` 不是包，所以已安装的是 544 个（和第 34 章 `dpkg -l` 数的一样）。`[upgradable from: 3.2.0]`：现在装的是 3.2.0，可以升到 3.2.2ubuntu0.1。

**看到什么算做对**：`apt search --names-only '^tree$'` 只找到 tree 一个。

---

## 35.2 安装

### 原理

![apt install 做了什么：查索引找到版本，算出依赖，列出要装的包和大小并询问 Continue，确认后下载、由 dpkg 先装依赖再装软件，最后记下哪些是你要装的、哪些是自动装的](images/ch35-02-apt-install做了什么.png)

*图 35-2　sudo apt install zsh 做了什么*

最后一步很重要：apt 记得 zsh-common 是「**为了 zsh 自动装进来的**」。以后 zsh 删掉了，apt 就知道 zsh-common 也没用了（35.3 节的 autoremove）。

### 执行步骤

#### 第 1 步　装一个没有额外依赖的软件

```
zhang@ZHANG-PC:~$ sudo apt install tree
Installing:
  tree

Summary:
  Upgrading: 0, Installing: 1, Removing: 0, Not Upgrading: 215
  Download size: 53.5 kB
  Space needed: 125 kB / 90.3 GB available

Get:1 http://archive.ubuntu.com/ubuntu resolute/universe amd64 tree amd64 2.3.1-
1 [53.5 kB]
Fetched 53.5 kB in 0s (153 kB/s)
Selecting previously unselected package tree.
(Reading database ... 35908 files and directories currently installed.)
Preparing to unpack .../tree_2.3.1-1_amd64.deb ...
Unpacking tree (2.3.1-1) ...
Setting up tree (2.3.1-1) ...
Processing triggers for man-db (2.13.1-1build1) ...
```

（最前面还有 `Reading package lists... Done` 等几行，运行时一闪而过。）

| 部分 | 含义 |
|---|---|
| `Installing:` | 你要求装的包 |
| `Summary:` | 升级、新装、删除几个，还有几个可以升级但这次不升（`Not Upgrading`） |
| `Download size`、`Space needed` | 要下载多少、装好后占多少空间 / 磁盘还剩多少 |
| `Get:1 …` | 从软件源下载（长行在 80 列处折行了） |
| `Unpacking`、`Setting up` | dpkg 解压、配置（第 34 章） |

只装你点名的包、没有额外依赖时，apt 不问就直接装。

**看到什么算做对**：最后没有 `E:` 开头的错误；`tree --version` 能运行。

#### 第 2 步　装一个需要依赖的软件

```
zhang@ZHANG-PC:~$ sudo apt install zsh
Installing:
  zsh

Installing dependencies:
  zsh-common

Suggested packages:
  zsh-doc

Summary:
  Upgrading: 0, Installing: 2, Removing: 0, Not Upgrading: 215
  Download size: 4986 kB
  Space needed: 19.1 MB / 90.3 GB available

Continue? [Y/n] Y
Get:1 http://archive.ubuntu.com/ubuntu resolute/main amd64 zsh-common all 5.9-8u
buntu3 [4168 kB]
Get:2 http://archive.ubuntu.com/ubuntu resolute/main amd64 zsh amd64 5.9-8ubuntu
3 [818 kB]
Fetched 4986 kB in 1s (4608 kB/s)
Selecting previously unselected package zsh-common.
(Reading database ... 35915 files and directories currently installed.)
Preparing to unpack .../zsh-common_5.9-8ubuntu3_all.deb ...
Unpacking zsh-common (5.9-8ubuntu3) ...
Selecting previously unselected package zsh.
Preparing to unpack .../zsh_5.9-8ubuntu3_amd64.deb ...
Unpacking zsh (5.9-8ubuntu3) ...
Setting up zsh-common (5.9-8ubuntu3) ...
Setting up zsh (5.9-8ubuntu3) ...
Processing triggers for debianutils (5.23.2build1) ...
Processing triggers for man-db (2.13.1-1build1) ...
```

这次多了 `Installing dependencies`（要顺带装的依赖）和 `Suggested packages`（建议装，但不会自动装），于是 apt 停下来问 `Continue? [Y/n]`。大写的 Y 是默认值，直接回车就是 Y；输入 n 放弃，什么都不改。

**看一眼再回车**是好习惯：如果一个小软件要装几百个依赖，或者 `Removing` 不是 0（要删掉已有的软件），就要想想是不是装错了。

> 确定不用确认时可以加 `-y`：`sudo apt install -y 包`，脚本里常这样写。

**看到什么算做对**：zsh-common 和 zsh 都 `Setting up` 了。

#### 第 3 步　一次装多个、装本地的 .deb

```
zhang@ZHANG-PC:~$ sudo apt install tree figlet
zhang@ZHANG-PC:~$ sudo apt install ./某软件.deb
```

多个包用空格分开。本地的 .deb 文件要写成 `./文件名`（第 34 章），apt 会自动处理它的依赖。

---

## 35.3 删除：remove、autoremove、purge

### 原理

![remove、autoremove、purge：apt remove zsh 删除程序文件，zsh 变成 rc，zsh-common 仍是 ii；apt autoremove 删除没人需要的 zsh-common；apt purge 删掉剩下的配置文件](images/ch35-03-remove和purge.png)

*图 35-3　三种删除分别删到什么程度（示意图，结果是实测的）*

| 命令 | 删什么 | 留下什么 |
|---|---|---|
| `remove` | 程序文件 | `/etc` 下的配置文件（状态 `rc`），方便以后重新装时保留设置 |
| `autoremove` | 当初作为依赖自动装进来、现在没有任何包需要的包 | 同样留配置文件 |
| `purge` | 程序文件和配置文件 | 什么都不留（你自己在家目录里建的文件不会删） |

### 执行步骤

#### 第 1 步　remove

```
zhang@ZHANG-PC:~$ sudo apt remove zsh
The following package was automatically installed and is no longer required:
  zsh-common
Use 'apt autoremove' to remove it.

REMOVING:
  zsh

Summary:
  Upgrading: 0, Installing: 0, Removing: 1, Not Upgrading: 215
  Freed space: 2508 kB

Continue? [Y/n] Y
(Reading database ... 37425 files and directories currently installed.)
Removing zsh (5.9-8ubuntu3) ...
Processing triggers for debianutils (5.23.2build1) ...
Processing triggers for man-db (2.13.1-1build1) ...
zhang@ZHANG-PC:~$ dpkg -l zsh zsh-common | tail -n 2
rc  zsh            5.9-8ubuntu3 amd64        shell with lots of features
ii  zsh-common     5.9-8ubuntu3 all          architecture independent files for Zsh
zhang@ZHANG-PC:~$ ls /etc/zsh
newuser.zshrc.recommended  zlogin  zlogout  zprofile  zshenv  zshrc
```

删除时 apt 一定会问 `Continue?`。删了 zsh 以后，apt 发现 zsh-common 没人要了，提示你可以 autoremove。zsh 变成了 `rc`（已删除、配置文件还在），`/etc/zsh/` 里的配置文件都在（它们属于 zsh-common）。

#### 第 2 步　autoremove

```
zhang@ZHANG-PC:~$ sudo apt autoremove
REMOVING:
  zsh-common

Summary:
  Upgrading: 0, Installing: 0, Removing: 1, Not Upgrading: 215
  Freed space: 16.6 MB

Continue? [Y/n] Y
(Reading database ... 37367 files and directories currently installed.)
Removing zsh-common (5.9-8ubuntu3) ...
Processing triggers for man-db (2.13.1-1build1) ...
zhang@ZHANG-PC:~$ dpkg -l | grep '^rc'
rc  zsh                               5.9-8ubuntu3                               amd64        shell with lots of features
rc  zsh-common                        5.9-8ubuntu3                               all          architecture independent files for Zsh
```

两个都成了 `rc`，`/etc/zsh/` 还在。`dpkg -l | grep '^rc'` 是查「删了但留着配置文件」的包的常用写法。

#### 第 3 步　purge

```
zhang@ZHANG-PC:~$ sudo apt purge zsh zsh-common
REMOVING:
  zsh*  zsh-common*

Summary:
  Upgrading: 0, Installing: 0, Removing: 2, Not Upgrading: 215
  Space needed: 0 B / 90.3 GB available

Continue? [Y/n] Y
(Reading database ... 35920 files and directories currently installed.)
Purging configuration files for zsh-common (5.9-8ubuntu3) ...
Purging configuration files for zsh (5.9-8ubuntu3) ...
zhang@ZHANG-PC:~$ ls /etc/zsh
ls: cannot access '/etc/zsh': No such file or directory
```

包名后面的 `*` 表示「连配置文件一起删」。（实测时两行 Purging 之间还多了一行 `rmdir: failed to remove '/usr/local/share/zsh/site-functions'`，是写作环境的权限模拟造成的，可以忽略。）

**看到什么算做对**：`dpkg -l | grep '^rc'` 没有输出，`/etc/zsh` 不存在了。

> 一步删干净：`sudo apt purge --autoremove 包名`，删掉软件、它的配置文件、以及没人需要的依赖。

### 反例：删除之前不看清单

```
zhang@ZHANG-PC:~$ sudo apt remove libc6
```

千万不要回答 Y。第 34 章算过，已装的软件里有 367 个依赖 libc6，apt 会列出一长串要一起删掉的包，而且因为有系统必需的包，还会要求你输入一整句确认的话（⚠ 未实机验证）。删除时只要 `REMOVING` 下面出现你不认识的包，就回答 n，先弄清楚为什么。

---

## 35.4 升级

### 原理

![update 和 upgrade：apt update 只下载索引，apt upgrade 把已装软件升到新版本且不删软件，apt full-upgrade 必要时允许删除或新装；日常维护 update && upgrade，大版本升级用 do-release-upgrade](images/ch35-04-update和upgrade.png)

*图 35-4　update、upgrade 和 full-upgrade（示意图）*

**Ubuntu 的软件更新主要是安全修补**：LTS 版本发布后，软件的大版本一般不再变，更新的是漏洞修复和 bug 修复。所以定期升级是保护系统最重要的一件事。Windows 更新不会替你更新 WSL 里的 Ubuntu。

### 执行步骤

#### 第 1 步　看看要升级什么

```
zhang@ZHANG-PC:~$ sudo apt update
……
215 packages can be upgraded. Run 'apt list --upgradable' to see them.
zhang@ZHANG-PC:~$ apt upgrade -s | grep -A2 '^Summary'
Summary:
  Upgrading: 215, Installing: 2, Removing: 0, Not Upgrading: 0
154 standard LTS security updates
```

`-s` 模拟（第 34 章）。215 个包可以升级，其中 154 个是安全更新，还要新装 2 个（新版本需要的新依赖）。

#### 第 2 步　升级

```
zhang@ZHANG-PC:~$ sudo apt upgrade
```

它会像 install 一样列出清单，问 `Continue?`，确认后下载、安装。215 个包要下载几百 MB，用国内镜像（第 36 章）几分钟就能完成。（⚠ 写作环境没有做完整升级，输出未实机验证。）升级完再运行一次 `sudo apt update`，最后应该显示 `All packages are up to date.`。

升级时如果有包显示在 `Not Upgrading` 里，通常是升级它需要删除别的包，`upgrade` 不敢做。这时看清楚再决定是否用 `sudo apt full-upgrade`。

#### 第 3 步　配置文件冲突

升级的包带了一个新版本的配置文件，而你改过这个配置文件时，dpkg 不知道该用哪个，会停下来问你。为了实测，这里把 zsh 装回来，改一下 `/etc/zsh/zshrc`，然后用 `--force-confask` 让 dpkg 重装时也问：

```
zhang@ZHANG-PC:~$ sudo apt install zsh
zhang@ZHANG-PC:~$ echo '# 张三加的一行' | sudo tee -a /etc/zsh/zshrc
zhang@ZHANG-PC:~$ apt download zsh-common
zhang@ZHANG-PC:~$ sudo dpkg -i --force-confask zsh-common_*.deb
(Reading database ... 37427 files and directories currently installed.)
Preparing to unpack zsh-common_5.9-8ubuntu3_all.deb ...
Unpacking zsh-common (5.9-8ubuntu3) over (5.9-8ubuntu3) ...
Setting up zsh-common (5.9-8ubuntu3) ...

Configuration file '/etc/zsh/zshrc'
 ==> Modified (by you or by a script) since installation.
     Version in package is the same as at last installation.
   What would you like to do about it ?  Your options are:
    Y or I  : install the package maintainer's version
    N or O  : keep your currently-installed version
      D     : show the differences between the versions
      Z     : start a shell to examine the situation
 The default action is to keep your current version.
*** zshrc (Y/I/N/O/D/Z) [default=N] ? D
--- /etc/zsh/zshrc      2027-01-01 08:22:25.535568283 +0000
+++ /etc/zsh/zshrc.dpkg-new     2025-05-16 12:09:33.000000000 +0000
@@ -111,4 +111,3 @@
   autoload -U compinit
   compinit
 fi
-# 张三加的一行
```

![配置文件冲突的提示：Configuration file 已被修改，选项 Y 或 I 安装新版本，N 或 O 保留当前版本，D 显示差异，Z 打开 Shell 检查；选 N 新版本存成 .dpkg-dist，选 Y 你的存成 .dpkg-old](images/ch35-05-配置文件冲突.png)

*图 35-5　配置文件冲突的提示和选择（示意图，提示文字是实测的）*

按 `D` 显示两个版本的差异（第 30 章见过的 diff -u 格式）：`-` 开头是你的版本有、新版本没有的行，这里就是你加的那一行。看完后提示会再出现一次，这时选：

| 选择 | 结果 |
|---|---|
| `N`（直接回车） | 保留你的版本，新版本存成 `/etc/zsh/zshrc.dpkg-dist` |
| `Y` | 换成新版本，你的版本存成 `/etc/zsh/zshrc.dpkg-old` |

实测选 N 后：

```
zhang@ZHANG-PC:~$ ls -l /etc/zsh/zshrc*
-rw-r--r-- 1 root root 3921 Jan  1 08:22 /etc/zsh/zshrc
-rw-r--r-- 1 root root 3900 May 16  2025 /etc/zsh/zshrc.dpkg-dist
```

真正升级时，第二行提示是 `Package distributor has shipped an updated version.`（软件包里有新版本），其余相同。**拿不准时选 N**（保留自己的），之后再对比 `.dpkg-dist` 慢慢合并。

做完清理：`sudo apt purge zsh zsh-common`，`rm zsh-common_*.deb`。

**看到什么算做对**：选 N 以后出现了 `.dpkg-dist` 文件，你加的那一行还在 zshrc 里。

---

## 35.5 其他常用操作

### 不让某个软件升级：hold

```
zhang@ZHANG-PC:~$ sudo apt-mark hold tree
tree set on hold.
zhang@ZHANG-PC:~$ apt-mark showhold
tree
zhang@ZHANG-PC:~$ sudo apt-mark unhold tree
Canceled hold on tree.
```

hold 之后，`apt upgrade` 会跳过这个包，`dpkg -l` 里它的状态第一个字母变成 `h`（第 34 章）。用在「新版本有问题，先不升」的时候，问题解决后记得 unhold，否则它一直得不到安全更新。

### 查安装历史

```
zhang@ZHANG-PC:~$ tail -n 4 /var/log/apt/history.log
Start-Date: 2027-01-01  08:22:54
Commandline: apt purge zsh zsh-common
Purge: zsh-common:amd64 (5.9-8ubuntu3), zsh:amd64 (5.9-8ubuntu3)
End-Date: 2027-01-01  08:22:55
```

每次 apt 操作都记在这里：什么时候、什么命令、装了删了什么。想不起来「上周装了什么导致出问题」时来这里查。（写作环境的 Commandline 一行多了一个内部用的参数，这里去掉了。）

### Ubuntu Pro

![Ubuntu Pro：pro status 显示 anbox-cloud、esm-apps、esm-infra、landscape、livepatch 等服务，未订阅；esm-infra 延长 main 的安全更新，esm-apps 提供 universe 软件的安全更新；个人 5 台免费](images/ch35-06-Ubuntu-Pro.png)

*图 35-6　Ubuntu Pro（示意图，pro status 的输出是实测的）*

```
zhang@ZHANG-PC:~$ pro status
……
SERVICE          AVAILABLE  DESCRIPTION
anbox-cloud      yes        Scalable Android in the cloud
esm-apps         yes        Expanded Security Maintenance for Applications
esm-infra        yes        Expanded Security Maintenance for Infrastructure
landscape        yes        Management and administration tool for Ubuntu
livepatch        yes        Canonical Livepatch service

For a list of all Ubuntu Pro services, run 'pro status --all'

This machine is not attached to an Ubuntu Pro subscription.
See https://ubuntu.com/pro
```

（省略的部分是「这个输出是给人看的、脚本请用 json 格式」的提示，以及写作环境里「有新版本的 pro 客户端」的提示。）

26.04 是 LTS 版本，标准支持 5 年，主要覆盖 main 分类；universe 里的软件（本章装的 tree、zsh、figlet 都在 universe 或 main 里）的安全更新由社区尽力提供。Ubuntu Pro 提供更长时间、更全面的安全更新，个人使用最多 5 台机器免费（第 2 章）：在 ubuntu.com/pro 注册账号拿到令牌，运行 `sudo pro attach 令牌`（⚠ 未实机验证）。练习环境可以不开。

---

## ⚠ 常见问题

### 问题 1：Could not get lock /var/lib/dpkg/lock-frontend

**现象**：运行 apt 报 `Could not get lock /var/lib/dpkg/lock-frontend. It is held by process 1234 (apt)`（⚠ 原文未实机验证）。

**原因**：同一时间只能有一个 apt 或 dpkg 在工作。另一个窗口里有 apt 正在运行；或者系统的自动更新（unattended-upgrades）正在后台工作。

**处理步骤**：

1. 看看是不是自己在别的窗口里开着 apt，等它结束。
2. 自动更新通常几分钟就结束，等一会儿再试。
3. 确认没有 apt 在运行（`pgrep -a apt`，第 38 章）却一直报这个错，说明上次被强行中断了：`sudo dpkg --configure -a`。
4. 不要直接删除 lock 文件。

**怎样算处理好**：apt 能正常运行。

**怎样预防**：一个窗口做完 apt 再开下一个；apt 运行时不要关窗口。

### 问题 2：删了软件，配置还在，重装后还是原来的设置

**现象**：软件配置改坏了，`sudo apt remove` 后重新 `install`，配置还是坏的。

**原因**：remove 保留配置文件。

**处理步骤**：

1. 用 purge：`sudo apt purge 包名`。
2. 再 `sudo apt install 包名`，得到全新的默认配置。
3. 想保留部分设置，purge 前先把配置文件复制一份（第 12 章）。

**怎样算处理好**：`/etc` 下的配置文件是默认内容。

**怎样预防**：改 `/etc` 下的配置前先备份（第 22 章 `sed -i.bak`）。

### 问题 3：升级时出现配置文件冲突，不知道选什么

**现象**：`apt upgrade` 中途停下，显示 `Configuration file '…' ==> Modified (by you or by a script) since installation.`。

**原因**：你（或某个脚本）改过这个配置文件，而新版本的包也改了它。

**处理步骤**：

1. 按 `D` 看差异。
2. 差异里有你自己需要的设置：选 `N`，保留你的，之后对比 `.dpkg-dist` 把新版本里有用的改动加进来。
3. 完全没印象改过、差异也看不懂：多数情况下选 `N`（默认值）比较安全。
4. 确定要用新版本：选 `Y`，旧的存在 `.dpkg-old`。

**怎样算处理好**：升级继续进行并完成；软件能正常工作。

**怎样预防**：改系统配置时在文件里写注释（谁、什么时候、为什么改的），冲突时一看就懂。

### 问题 4：apt autoremove 要删的东西看起来很重要

**现象**：`sudo apt autoremove` 列出了一些你正在用的软件。

**原因**：这个软件当初是作为别的软件的依赖自动装进来的，那个软件删了以后，apt 认为它没用了。

**处理步骤**：

1. 回答 n。
2. 把要保留的包标记成「手动安装」：`sudo apt-mark manual 包名`。
3. 再运行 autoremove，它就不在清单里了。

**怎样算处理好**：autoremove 只列出确实不需要的包。

**怎样预防**：自己要用的软件，都用 `apt install` 明确装一次。

### 问题 5：装到一半网络断了或者被中断了

**现象**：apt 报 `E: dpkg was interrupted, you must manually run 'sudo dpkg --configure -a' to correct the problem.`（⚠ 原文未实机验证），之后所有 apt 命令都报这个错。

**原因**：上一次安装没有完成，有包停在半装状态（第 34 章的 iU、iF）。

**处理步骤**：

1. 照它说的运行 `sudo dpkg --configure -a`。
2. 再 `sudo apt --fix-broken install`。
3. 下载失败的，`sudo apt update` 后重新安装。

**怎样算处理好**：`sudo dpkg --audit` 没有输出，apt 恢复正常。

**怎样预防**：apt 运行时不关窗口、不按 Ctrl+C；网络不稳定时先换国内镜像。

---

## 🎯 动手练习

### 练习 1：装 tree 看目录结构，再删干净

1. 在 `~/ch35` 里建一个这样的结构：`site/index.html`、`site/css/a.css`、`site/js/app.js`。
2. 装 tree，用它显示 site 的目录树。
3. 把 tree 删干净（连配置文件）。

**验收标准**：tree 的最后一行是 `3 directories, 3 files`；删完后 `dpkg -l tree` 显示 `no packages found`。

### 练习 2：根据需要找软件

你想在终端里把文字显示成大字（用点、线拼出来的大号字母）。

1. 用 apt 搜索 figlet，看看有哪些相关的包。
2. 看 figlet 的版本、依赖和说明。
3. 装上它，显示大字 Hi，然后删干净。

**验收标准**：`figlet Hi` 显示出用 `|`、`_` 拼成的大号 Hi；最后 `dpkg -l | grep -c '^rc'` 输出 0。

卡住了看文末参考答案。

---

## 📌 一句话总结

找软件 `apt search`（`--names-only`）、`apt show`；装 `sudo apt install`，看清清单再回车；删 `remove`（留配置，状态 rc）、`autoremove`（删没人要的依赖）、`purge`（连配置删光），一步到位 `purge --autoremove`；定期 `sudo apt update && sudo apt upgrade`，遇到配置文件冲突先按 D 看差异，拿不准就选 N。

## 参考资料

- [Ubuntu Manpage: apt - command-line interface](https://manpages.ubuntu.com/manpages/resolute/man8/apt.8.html)
- [Ubuntu Pro | Ubuntu](https://ubuntu.com/pro)

## 下一章

第 36 章讲怎样把软件源换成国内镜像，让 apt 快起来：26.04 的 deb822 格式要怎么改，第三方软件源的公钥放在哪里（以前的 `apt-key` 已经不能用了），以及 snap 是什么。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1

```
zhang@ZHANG-PC:~$ mkdir -p ~/ch35/site/css ~/ch35/site/js
zhang@ZHANG-PC:~$ touch ~/ch35/site/index.html ~/ch35/site/css/a.css ~/ch35/site/js/app.js
zhang@ZHANG-PC:~$ sudo apt install tree
……
zhang@ZHANG-PC:~$ cd ~/ch35
zhang@ZHANG-PC:~/ch35$ tree site
site
├── css
│   └── a.css
├── index.html
└── js
    └── app.js

3 directories, 3 files
zhang@ZHANG-PC:~/ch35$ sudo apt purge tree
……
zhang@ZHANG-PC:~/ch35$ dpkg -l tree
dpkg-query: no packages found matching tree
```

（实测，安装和删除的输出和 35.2、35.3 节一样，省略了。）`mkdir -p` 一次建多层目录（第 12 章）。

### 练习 2

```
zhang@ZHANG-PC:~$ apt search --names-only figlet
Sorting...
Full Text Search...
figlet/resolute 2.2.5-3.1 amd64
  Make large character ASCII banners out of ordinary text

php-text-figlet/resolute 1.0.2-6 all
  Engine for use FIGlet fonts to rendering text

python3-pyfiglet/resolute 1.0.4+dfsg-1 all
  Python 3 port of the FIGlet specification

zhang@ZHANG-PC:~$ apt show figlet | grep -E '^(Version|Depends|Description)'
Version: 2.2.5-3.1
Depends: libc6 (>= 2.38)
Description: Make large character ASCII banners out of ordinary text
zhang@ZHANG-PC:~$ sudo apt install figlet
……
zhang@ZHANG-PC:~$ figlet Hi
 _   _ _ 
| | | (_)
| |_| | |
|  _  | |
|_| |_|_|
         
zhang@ZHANG-PC:~$ sudo apt purge --autoremove figlet
……
zhang@ZHANG-PC:~$ dpkg -l | grep -c '^rc'
0
```

（实测。搜索是在安装之后做的，所以实测时 figlet 那一行后面还有 `,now … [installed]`，这里按安装前的样子写了。）
