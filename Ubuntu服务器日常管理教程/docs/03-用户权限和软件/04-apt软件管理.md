# 第 3-4 章 用 apt 安装、升级、卸载软件

## 这一章解决什么问题

第 1-2 章你已经用 `sudo apt update` 和 `sudo apt upgrade` 更新过系统。日常工作里还会遇到这些事：想装一个工具，不知道包名叫什么；装之前想看看它是什么、有多大；卸载后配置文件还在不在；服务器上某个文件是哪个软件装的；国内下载太慢想换镜像；软件官方要求添加它自己的软件源。这一章把这些操作一个个做一遍，每一步都有实测输出，并讲清楚两个容易出事的地方：**卸载一个小工具连带卸掉了 `ubuntu-server`**，以及**第三方源没配密钥导致 apt update 报错**。

## 开始之前

- 前面你已经会了：`sudo apt update`、`sudo apt upgrade`（第 1-2 章），`sudo`（第 3-2 章），`grep`、管道（第 2-3、2-5 章），`nano`（第 2-4 章）。
- 需要的环境：`ssh web01` 登录服务器，服务器能上网。
- 本章的新概念有三个：**软件包和依赖**（apt 和 dpkg 的分工）、**remove 和 purge 的区别**、**软件源**（deb822 格式的 `.sources` 文件和签名密钥）。

> **关于本章的实测**：所有输出都在 Ubuntu 26.04.1 上实测（测试环境以 root 执行，输出与 sudo 相同）。下载速度、"Fetched … in …s"的时间、可升级的软件包会因你执行的时间和网络而不同。安装软件时，测试环境里出现了一些与内核、处理器微码有关的提示，那是测试环境本身造成的，正文里省略了。

---

## 3-4.1 apt 和 dpkg 是什么关系

```mermaid
graph TB
    A["软件源<br/>cn.archive.ubuntu.com"] -->|"apt update<br/>下载软件清单"| B["本机的软件清单"]
    B -->|"apt install tree<br/>算依赖、下载 .deb"| C["dpkg<br/>解包、安装"]
    C --> D["已安装的软件<br/>记录在 /var/lib/dpkg"]
```

| | 管什么 | 本章用到 |
|---|---|---|
| **apt** | 从网上找软件、算依赖关系、下载，然后交给 dpkg 装 | `update`、`search`、`show`、`policy`、`install`、`remove`、`purge`、`autoremove` |
| **dpkg** | 只管本机：解包安装 `.deb` 文件，记录装了什么 | `dpkg -l`、`dpkg -L`、`dpkg -S` |

**软件包**（package）：一个 `.deb` 文件，里面是程序、配置文件、说明文档，以及"我需要哪些其他包"的清单（**依赖**，dependency）。apt 装 A 时发现 A 依赖 B，会自动把 B 一起装上。

和 Windows 的对照：

| 要做的事 | Windows Server | Ubuntu Server |
|---|---|---|
| 装软件 | 网上下载安装程序，双击运行；或 `winget install` | `sudo apt install 包名` |
| 系统更新 | Windows Update | `sudo apt update && sudo apt upgrade` |
| 软件和系统更新是否一起 | 分开：系统走 Windows Update，各软件自己更新 | **一起**：系统组件和 apt 装的软件都用 apt 更新 |
| 看装了什么 | 设置 → 应用；"程序和功能" | `apt list --installed`、`dpkg -l` |
| 卸载 | "程序和功能" → 卸载 | `sudo apt remove` / `purge` |
| 软件从哪里来 | 各软件官网 | 软件源（Ubuntu 官方仓库，或你添加的第三方仓库） |

最大的区别：Windows 上软件各自从官网下载、各自更新；Ubuntu 上绝大部分软件都在官方仓库里，**一条命令搜索、安装、全部更新**，不用去网站找下载链接。

---

## 3-4.2 先更新软件清单

```bash
ubuntu@web01:~$ sudo apt update
Hit:1 http://security.ubuntu.com/ubuntu resolute-security InRelease
Get:2 http://cn.archive.ubuntu.com/ubuntu resolute InRelease [136 kB]
Hit:3 http://cn.archive.ubuntu.com/ubuntu resolute-updates InRelease
Hit:4 http://cn.archive.ubuntu.com/ubuntu resolute-backports InRelease
Fetched 136 kB in 2s (84.5 kB/s)
1 package can be upgraded. Run 'apt list --upgradable' to see it.
```

（实测。）`apt update` **不装、不升级任何东西**，只是把软件源上最新的软件清单下载到本机。`Hit` 表示清单没变，`Get` 表示下载了新清单。`resolute` 是 Ubuntu 26.04 的代号。

**每次装软件前先 `apt update`**，否则本机清单太旧，可能装到旧版本，或者报找不到下载文件（404）。

看现在有多少已安装的包：

```bash
ubuntu@web01:~$ apt list --installed 2>/dev/null | wc -l
722
```

（实测，最小化安装加 OpenSSH 后的数量；你的可能不同。）`2>/dev/null` 丢掉 apt 的一行提示（第 2-5 章）。

---

## 3-4.3 搜索、查看、安装：以 tree 为例

`tree` 用树状图显示目录结构，第 2-1 章试过，当时系统提示没装。

### 步骤 1：搜索包名

```bash
ubuntu@web01:~$ apt search --names-only '^tree$'
tree/resolute 2.3.1-1 amd64
  displays an indented directory tree, in color
```

（实测。）不加 `--names-only` 会连说明文字一起搜，`apt search tree` 会列出几百个结果。`'^tree$'` 是正则表达式（第 2-3 章），表示"名字正好是 tree"。

不知道准确名字时，用关键词搜名字：`apt search --names-only nginx`。

### 步骤 2：装之前看详情

```bash
ubuntu@web01:~$ apt show tree
```

实测（节选）：

```text
Package: tree
Version: 2.3.1-1
Priority: optional
Section: universe/utils
Origin: Ubuntu
Installed-Size: 125 kB
Depends: libc6 (>= 2.38)
Download-Size: 53.5 kB
APT-Sources: http://cn.archive.ubuntu.com/ubuntu resolute/universe amd64 Packages
Description: displays an indented directory tree, in color
 Tree is a recursive directory listing command that produces a depth indented
 listing of files, which is colorized ala dircolors if the LS_COLORS environment
 variable is set and output is to tty.
```

内容比较长时，apt 会用 `less` 分页显示（第 2-2 章），按 `q` 退出。

| 字段 | 意思 |
|---|---|
| `Version` | 将要装的版本 |
| `Section: universe/…` | 来自 universe 仓库（社区维护）；`main` 是 Ubuntu 官方维护的 |
| `Installed-Size` / `Download-Size` | 装好后占多大 / 要下载多大 |
| `Depends` | 依赖哪些包 |

### 步骤 3：看版本和来源

```bash
ubuntu@web01:~$ apt policy tree
tree:
  Installed: (none)
  Candidate: 2.3.1-1
  Version table:
     2.3.1-1 500
        500 http://cn.archive.ubuntu.com/ubuntu resolute/universe amd64 Packages
```

（实测。）`Installed: (none)` 没装；`Candidate` 是执行 `apt install` 会装的版本。3-4.8 加了第三方源后，这里会出现多个版本，那时它很有用。

### 步骤 4：安装

```bash
ubuntu@web01:~$ sudo apt install tree
```

实测：

```text
Installing:
  tree

Summary:
  Upgrading: 0, Installing: 1, Removing: 0, Not Upgrading: 1
  Download size: 53.5 kB
  Space needed: 125 kB / 80.5 GB available

Continue? [Y/n] 
```

先看 `Installing:` 和 `Summary:`：要装什么、**要卸掉什么（Removing）**、下载多大。确认无误后输入 `y` 回车（直接回车也行，大写的 `Y` 是默认值）。接着：

```text
Get:1 http://cn.archive.ubuntu.com/ubuntu resolute/universe amd64 tree amd64 2.3.1-1 [53.5 kB]
Fetched 53.5 kB in 1s (66.7 kB/s)
Selecting previously unselected package tree.
Preparing to unpack .../tree_2.3.1-1_amd64.deb ...
Unpacking tree (2.3.1-1) ...
Setting up tree (2.3.1-1) ...
Processing triggers for man-db (2.13.1-1build1) ...
Scanning processes...
No services need to be restarted.
No containers need to be restarted.
No user sessions are running outdated binaries.
No VM guests are running outdated hypervisor (qemu) binaries on this host.
```

（实测。测试时加了 `-y` 自动确认，所以没有停在 `Continue?`。）

| 输出 | 意思 |
|---|---|
| `Get:` / `Fetched` | 下载 .deb |
| `Unpacking` / `Setting up` | dpkg 解包、配置 |
| `Processing triggers for man-db` | 更新说明书索引，让 `man tree` 能用 |
| `Scanning processes…` 及后面几行 | needrestart 检查有没有服务在用旧版本的库，需要重启的会列出来；Ubuntu 默认自动重启这些服务 |

**看到什么算做对**：出现 `Setting up tree (2.3.1-1) ...`，没有 `E:` 或 `Error:` 开头的行。

> `-y` 适合写在脚本里。手动操作时**不要加 `-y`**，先看清 `Removing:` 那一项再确认，3-4.6 会看到为什么。

### 步骤 5：试用

```bash
ubuntu@web01:~$ which tree
/usr/bin/tree
ubuntu@web01:~$ tree ~/practice/site
```

（`which` 实测。）`tree` 会画出第 2-2 章建的 `site` 目录结构，最后一行类似 `3 directories, 5 files`。

### 再装一次、装一个不存在的包

```bash
ubuntu@web01:~$ sudo apt install tree
tree is already the newest version (2.3.1-1).
```

```bash
ubuntu@web01:~$ sudo apt install nosuchpackage
Error: Unable to locate package nosuchpackage
```

（实测。）第二种情况，先查拼写，再确认执行过 `apt update`，再用 `apt search --names-only` 找准确的名字。

---

## 3-4.4 dpkg：查本机装了什么

### 查一个包装没装

```bash
ubuntu@web01:~$ dpkg -l tree
+-- Desired=Unknown/Install/Remove/Purge/Hold
|+- Status=Not/Inst/Conf-files/Unpacked/halF-conf/Half-inst/trig-aWait/Trig-pend
||+ Err?=(none)/Reinst-required (Status,Err: uppercase=bad)
||| Name           Version      Architecture Description
+++-==============-============-============-=============================================
ii  tree           2.3.1-1      amd64        displays an indented directory tree, in color
```

（实测。）只看最后一行开头两个字母：

| 开头 | 意思 |
|---|---|
| `ii` | 已安装（install / installed），正常 |
| `rc` | 程序已卸载，**配置文件还在**（remove / config-files），见 3-4.5 |
| `un` | 没装 |

### 一个包装了哪些文件

```bash
ubuntu@web01:~$ dpkg -L tree
/.
/usr
/usr/bin
/usr/bin/tree
/usr/share
/usr/share/doc
/usr/share/doc/tree
/usr/share/doc/tree/README.gz
/usr/share/doc/tree/TODO
/usr/share/doc/tree/changelog.Debian.gz
/usr/share/doc/tree/copyright
/usr/share/man
/usr/share/man/man1
/usr/share/man/man1/tree.1.gz
```

（实测。）装完不知道程序在哪、配置文件在哪，用 `dpkg -L`。

### 一个文件是哪个包装的

```bash
ubuntu@web01:~$ dpkg -S /usr/bin/tree
tree: /usr/bin/tree
```

（实测。）看到服务器上一个陌生的程序或配置文件，用 `dpkg -S` 查它属于哪个包；查不到（`no path found matching pattern`）说明它不是 apt 装的，是有人手动放进去的。

### 装好之后再看 policy

```bash
ubuntu@web01:~$ apt policy tree
tree:
  Installed: 2.3.1-1
  Candidate: 2.3.1-1
  Version table:
 *** 2.3.1-1 500
        500 http://cn.archive.ubuntu.com/ubuntu resolute/universe amd64 Packages
        100 /var/lib/dpkg/status
```

（实测。）`***` 标出当前安装的版本；`/var/lib/dpkg/status` 就是 dpkg 记录"本机装了什么"的文件。

---

## 3-4.5 卸载：remove、purge、autoremove

![remove、purge、autoremove 各删什么](image/3-4-01-卸载三种.png)

用 `sysstat`（性能统计工具，第 5 部分会用）演示，它带配置文件，能看出两种卸载的区别。

### 步骤 1：安装

```bash
ubuntu@web01:~$ sudo apt install sysstat
```

实测输出里有这几行：

```text
  Download size: 517 kB
  Space needed: 1565 kB / 80.5 GB available
...
Setting up sysstat (12.7.7-0ubuntu2) ...
Creating config file /etc/default/sysstat with new version
```

最后一行说明它创建了配置文件 `/etc/default/sysstat`。

### 步骤 2：remove，配置文件留下

```bash
ubuntu@web01:~$ sudo apt remove sysstat
```

实测：

```text
REMOVING:
  sysstat

Summary:
  Upgrading: 0, Installing: 0, Removing: 1, Not Upgrading: 1
  Freed space: 1565 kB
```

确认后：

```bash
ubuntu@web01:~$ ls /etc/default/sysstat
/etc/default/sysstat
ubuntu@web01:~$ dpkg -l sysstat | tail -1
rc  sysstat        12.7.7-0ubuntu2 amd64        system performance tools for Linux
```

（实测。）程序没了，配置文件还在，状态 `rc`。以后重新装，会沿用你改过的配置。

### 步骤 3：purge，连配置一起删

```bash
ubuntu@web01:~$ sudo apt purge sysstat
```

实测：

```text
REMOVING:
  sysstat*
...
Purging configuration files for sysstat (12.7.7-0ubuntu2) ...
```

包名后面的 `*` 表示连配置一起删。

```bash
ubuntu@web01:~$ ls /etc/default/sysstat
ls: cannot access '/etc/default/sysstat': No such file or directory
ubuntu@web01:~$ dpkg -l sysstat | tail -1
un  sysstat        <none>       <none>       (no description available)
```

（实测。）

| 命令 | 程序 | 配置文件（/etc 下） | 什么时候用 |
|---|---|---|---|
| `apt remove` | 删 | **保留** | 暂时不用，以后可能再装 |
| `apt purge` | 删 | 删 | 配置改乱了想从头来；彻底不要了 |

两者都**不删你的数据**，例如网站文件、数据库文件。

### 步骤 4：autoremove，清理没人用的依赖

装软件时自动带进来的依赖，主程序卸载后就没用了。apt 每次都会提示：

```text
The following packages were automatically installed and are no longer required:
  libflashrom1  libjcat1            libjson-glib-1.0-common  libsensors5
  libftdi1-2    libjson-glib-1.0-0  libsensors-config
Use 'apt autoremove' to remove them.
```

（实测，你看到的包名可能不同。）

```bash
ubuntu@web01:~$ sudo apt autoremove
```

实测：

```text
REMOVING:
  libflashrom1  libjcat1            libjson-glib-1.0-common  libsensors5
  libftdi1-2    libjson-glib-1.0-0  libsensors-config

Summary:
  Upgrading: 0, Installing: 0, Removing: 7, Not Upgrading: 1
  Freed space: 1711 kB
```

确认前看一眼列表，都是 `lib` 开头的库一般没问题；如果出现你在用的软件，说明它当初是作为依赖被装上的，按 `n` 取消，然后 `sudo apt install 那个软件` 把它标记成"手动安装"。

---

## 3-4.6 改坏一处试试：卸载 htop，连带卸掉 ubuntu-server

`htop` 是系统自带的进程查看工具（第 5 部分讲）。假设你觉得用不上，想卸掉：

```bash
ubuntu@web01:~$ sudo apt remove htop
```

实测：

```text
REMOVING:
  htop  ubuntu-server

Summary:
  Upgrading: 0, Installing: 0, Removing: 2, Not Upgrading: 1
  Freed space: 465 kB
```

**`Removing` 里多了一个 `ubuntu-server`。** 为什么：

```bash
ubuntu@web01:~$ apt-cache rdepends --installed htop
htop
Reverse Depends:
  ubuntu-server
```

（实测。）`rdepends` 是"谁依赖它"。`ubuntu-server` 是一个**元包**（metapackage）：它自己没有程序，只是一张"服务器版应该有哪些软件"的清单，依赖了 htop 在内的 30 多个包。卸掉其中任何一个，元包就不完整了，只能一起卸掉。

卸掉 `ubuntu-server` 本身不会让系统立刻出问题，但之后 `apt autoremove` 可能把清单上的其他软件当成"没人用的依赖"一起清掉，那就真出问题了。所以**看到 `Removing` 里有 `ubuntu-server`、`ubuntu-minimal` 这类元包，按 `n` 取消**。

如果已经卸了，装回来：

```bash
ubuntu@web01:~$ sudo apt install htop ubuntu-server
```

实测输出里有：

```text
Installing:
  htop  ubuntu-server
...
Setting up htop (3.4.1-5build2) ...
Setting up ubuntu-server (1.570.4) ...
```

这就是 3-4.3 说"手动操作不要加 `-y`"的原因：`-y` 不给你看 `Removing` 的机会。

---

## 3-4.7 暂时不让某个包升级：hold

例如网站依赖某个版本的软件，升级前要先测试，可以先"冻结"它：

```bash
ubuntu@web01:~$ sudo apt-mark hold tree
tree set on hold.
ubuntu@web01:~$ apt-mark showhold
tree
ubuntu@web01:~$ sudo apt-mark unhold tree
Canceled hold on tree.
```

（实测。）hold 之后，`apt upgrade` 和下一章的自动更新都会跳过它。**测试完要记得 `unhold`**，否则它永远停在旧版本，安全更新也收不到。

看哪些包有新版本：

```bash
ubuntu@web01:~$ apt list --upgradable
rsyslog/resolute-security 8.2512.0-1ubuntu4.3 amd64 [upgradable from: 8.2512.0-1ubuntu4.2]
```

（实测。）`resolute-security` 表示这是一个安全更新。

---

## 3-4.8 软件源：ubuntu.sources

### 看现在的配置

```bash
ubuntu@web01:~$ grep -v '^#' /etc/apt/sources.list.d/ubuntu.sources
Types: deb
URIs: http://cn.archive.ubuntu.com/ubuntu/
Suites: resolute resolute-updates resolute-backports
Components: main universe restricted multiverse
Signed-By: /usr/share/keyrings/ubuntu-archive-keyring.gpg

Types: deb
URIs: http://security.ubuntu.com/ubuntu/
Suites: resolute-security
Components: main universe restricted multiverse
Signed-By: /usr/share/keyrings/ubuntu-archive-keyring.gpg
```

（实测，`grep -v '^#'` 去掉注释行。）这种"字段: 值"、一段一个源的格式叫 **deb822**，是 Ubuntu 24.04 起的默认格式。网上很多老教程改的是 `/etc/apt/sources.list`，在 26.04 上这个文件里只剩几行注释：

```bash
ubuntu@web01:~$ cat /etc/apt/sources.list
# Ubuntu sources have moved to the /etc/apt/sources.list.d/ubuntu.sources
# file, which uses the deb822 format. Use deb822-formatted .sources files
# to manage package sources in the /etc/apt/sources.list.d/ directory.
# See the sources.list(5) manual page for details.
```

（实测。）意思是"源已经移到 `sources.list.d/ubuntu.sources`，用 deb822 格式管理"。

| 字段 | 意思 |
|---|---|
| `URIs` | 软件源的网址。安装时选了"中国"，所以是 `cn.archive.ubuntu.com` |
| `Suites` | `resolute` 发布时的版本、`-updates` 普通更新、`-backports` 新功能移植、`-security` 安全更新 |
| `Components` | `main` 官方维护、`universe` 社区维护、`restricted` 和 `multiverse` 有版权限制的 |
| `Signed-By` | 用哪个密钥验证软件源的签名，防止被人冒充（3-4.9 会看到没有它会怎样） |

### 换成清华镜像

`cn.archive.ubuntu.com` 有时也慢，可以换成国内大学的镜像站。只改第一段的 `URIs`，安全更新那段保留官方地址，第一时间拿到安全补丁。

1. **备份到 sources.list.d 之外**：

   ```bash
   ubuntu@web01:~$ sudo cp /etc/apt/sources.list.d/ubuntu.sources /root/ubuntu.sources.bak.20261130
   ```

   为什么不放在原目录：测试时把备份放在 `sources.list.d/` 里，`apt update` 每次都会多一行提示（实测）：

   ```text
   Notice: Ignoring file 'ubuntu.sources.bak.20261130' in directory '/etc/apt/sources.list.d/' as it has an invalid filename extension
   ```

   这个目录里只认 `.sources` 和 `.list` 结尾的文件（第 3-2 章的文件名对照表）。备份不会生效，但会一直提示，放到 `/root` 下最干净。

2. 替换网址（第 2-5 章的 `sed -i`，`#` 作分隔符，因为网址里有 `/`）：

   ```bash
   ubuntu@web01:~$ sudo sed -i 's#http://cn.archive.ubuntu.com/ubuntu/#http://mirrors.tuna.tsinghua.edu.cn/ubuntu/#' /etc/apt/sources.list.d/ubuntu.sources
   ```

3. 检查：

   ```bash
   ubuntu@web01:~$ grep '^URIs' /etc/apt/sources.list.d/ubuntu.sources
   URIs: http://mirrors.tuna.tsinghua.edu.cn/ubuntu/
   URIs: http://security.ubuntu.com/ubuntu/
   ```

   （实测。`'^URIs'` 只看以 URIs 开头的行，不加 `^` 会多出几行含 URIs 的注释。）

4. 更新清单：

   ```bash
   ubuntu@web01:~$ sudo apt update
   ```

   实测开头几行：

   ```text
   Hit:1 http://security.ubuntu.com/ubuntu resolute-security InRelease
   Get:2 http://mirrors.tuna.tsinghua.edu.cn/ubuntu resolute InRelease [136 kB]
   Get:3 http://mirrors.tuna.tsinghua.edu.cn/ubuntu resolute-updates InRelease [137 kB]
   Get:4 http://mirrors.tuna.tsinghua.edu.cn/ubuntu resolute-backports InRelease [137 kB]
   Get:5 http://mirrors.tuna.tsinghua.edu.cn/ubuntu resolute/main amd64 Packages [1480 kB]
   ```

   换了源，本机没有这个源的清单，所以要完整下载一次（实测共 `Fetched 33.5 MB`）。

**看到什么算做对**：`Get` 行的地址是 `mirrors.tuna.tsinghua.edu.cn`，最后没有 `Err:` 和 `Error:`。

改回原来的源：`sudo cp /root/ubuntu.sources.bak.20261130 /etc/apt/sources.list.d/ubuntu.sources`，再 `sudo apt update`。

---

## 3-4.9 添加第三方软件源：以 nginx 官方源为例

Ubuntu 仓库里的软件版本在一个发行版的生命周期内基本固定，只打安全补丁。有时你需要软件官方提供的新版本，就要添加它的软件源。下面以 nginx.org 的源为例（第 4-1 章装 nginx 时**用 Ubuntu 自带的版本**，这里只演示添加第三方源的方法，最后会删掉）。

第三方源都要两样东西：**签名密钥**（证明软件确实来自 nginx.org）和**一个 .sources 文件**。

### 步骤 1：下载密钥

```bash
ubuntu@web01:~$ curl -fsSL https://nginx.org/keys/nginx_signing.key | sudo gpg --dearmor -o /usr/share/keyrings/nginx-archive-keyring.gpg
ubuntu@web01:~$ ls -l /usr/share/keyrings/nginx-archive-keyring.gpg
-rw-r--r-- 1 root root 8538 Nov 30 20:33 /usr/share/keyrings/nginx-archive-keyring.gpg
```

（实测。）第一条命令没有输出就是成功；文件大小不是 0 就对了。

| 部分 | 作用 |
|---|---|
| `curl -fsSL 网址` | 下载密钥。`-f` 出错时不输出错误网页、`-s` 不显示进度、`-L` 跟随跳转 |
| `gpg --dearmor` | 把文本格式的密钥转成 apt 用的二进制格式 |
| `-o 路径` | 存到 `/usr/share/keyrings/`，后面 `Signed-By` 指向这里 |

### 步骤 2：写 .sources 文件

```bash
ubuntu@web01:~$ sudo nano /etc/apt/sources.list.d/nginx.sources
```

内容：

```text
Types: deb
URIs: http://nginx.org/packages/ubuntu
Suites: resolute
Components: nginx
Signed-By: /usr/share/keyrings/nginx-archive-keyring.gpg
```

保存退出（`Ctrl+O` 回车、`Ctrl+X`，第 2-4 章）。**文件名必须以 `.sources` 结尾。**

### 步骤 3：更新并查看版本

```bash
ubuntu@web01:~$ sudo apt update
```

实测输出里多了：

```text
Get:1 http://nginx.org/packages/ubuntu resolute InRelease [3281 B]
Get:2 http://nginx.org/packages/ubuntu resolute/nginx amd64 Packages [26.4 kB]
```

```bash
ubuntu@web01:~$ apt policy nginx
```

实测（节选）：

```text
nginx:
  Installed: (none)
  Candidate: 1.30.8-1~resolute
  Version table:
     1.30.8-1~resolute 500
        500 http://nginx.org/packages/ubuntu resolute/nginx amd64 Packages
     1.30.7-1~resolute 500
        500 http://nginx.org/packages/ubuntu resolute/nginx amd64 Packages
（1.30.6 到 1.30.1 每个版本两行，格式相同，这里省略）
     1.30.0-1~resolute 500
        500 http://nginx.org/packages/ubuntu resolute/nginx amd64 Packages
     1.28.3-2ubuntu1.14 500
        500 http://cn.archive.ubuntu.com/ubuntu resolute-updates/main amd64 Packages
        500 http://security.ubuntu.com/ubuntu resolute-security/main amd64 Packages
     1.28.3-2ubuntu1 500
        500 http://cn.archive.ubuntu.com/ubuntu resolute/main amd64 Packages
```

现在有两个来源：nginx.org 的 1.30.x 和 Ubuntu 的 1.28.3。优先级都是 500 时，apt 选**版本号高的**，所以 `Candidate` 变成了 nginx.org 的版本。这就是 `apt policy` 的用处：**装之前先确认会从哪里装、装哪个版本**。

### 改坏一处试试：没有 Signed-By

把 `Signed-By` 那一行删掉（或者密钥文件是空的），再 `sudo apt update`。实测：

```text
Err:2 http://nginx.org/packages/ubuntu resolute InRelease
  The following signatures couldn't be verified because the public key is not available: NO_PUBKEY 2FD21310B49F6B46
...
Error: The repository 'http://nginx.org/packages/ubuntu resolute InRelease' is not signed.
```

`NO_PUBKEY`：apt 不知道该用哪个密钥验证，拒绝使用这个源。**不要**按网上的说法加 `trusted=yes` 跳过验证，那等于谁冒充 nginx.org 都能往你服务器上装软件。正确做法是重新执行步骤 1，并确认 `Signed-By` 的路径和密钥文件一致。

### 删除这个源

本教程后面用 Ubuntu 自带的 nginx，演示完删掉：

```bash
ubuntu@web01:~$ sudo rm /etc/apt/sources.list.d/nginx.sources /usr/share/keyrings/nginx-archive-keyring.gpg
ubuntu@web01:~$ sudo apt update
ubuntu@web01:~$ apt policy nginx
nginx:
  Installed: (none)
  Candidate: 1.28.3-2ubuntu1.14
  Version table:
     1.28.3-2ubuntu1.14 500
        500 http://cn.archive.ubuntu.com/ubuntu resolute-updates/main amd64 Packages
        500 http://security.ubuntu.com/ubuntu resolute-security/main amd64 Packages
     1.28.3-2ubuntu1 500
        500 http://cn.archive.ubuntu.com/ubuntu resolute/main amd64 Packages
```

（实测。）`Candidate` 回到 Ubuntu 的 `1.28.3-2ubuntu1.14`，nginx.org 的版本都消失了就对了。

**什么时候不该加第三方源**：Ubuntu 仓库里的版本够用时。第三方源的软件不归 Ubuntu 测试，升级系统版本时也更容易出冲突。只在确实需要新版本、并且来源是软件官方时才加。

---

## 3-4.10 apt 被占用：Could not get lock

刚开机，或者自动更新（下一章）正在运行时，你执行 apt 可能看到：

```text
Waiting for cache lock: Could not get lock /var/lib/dpkg/lock-frontend. It is held by process 147 (apt-get)...
```

（实测。）同一时间只能有一个程序在装软件，另一个在等。**等它结束即可**，一般几分钟。

想看是谁在用：

```bash
ubuntu@web01:~$ ps -p 147 -o pid,etime,cmd
```

（进程号换成提示里的数字；`ps` 在第 5 部分详细讲。）

**不要删除 lock 文件**。网上有教程让你 `rm /var/lib/dpkg/lock*`，如果另一个安装正在进行，两个同时写会把软件包数据库弄坏。

---

## 🧱 类比

apt 像公司的采购系统：软件源是供应商目录（`apt update` 是拿最新的目录），`apt install` 下单，系统自动把配件（依赖）一起买齐。dpkg 是仓库管理员，只管入库、出库、记台账（`dpkg -l` 查台账，`dpkg -S` 查某个零件是哪批货带来的）。签名密钥像供应商的公章，没有公章的货（`NO_PUBKEY`）仓库拒收。`ubuntu-server` 元包像一份"标准办公套装"采购单，退掉其中一件，整张单就作废了。

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 卸一个小工具，`Removing` 里出现 `ubuntu-server` | 它是元包 ubuntu-server 的依赖（实测 htop） | 按 `n` 取消；已经卸了就 `sudo apt install 工具 ubuntu-server` |
| `Error: Unable to locate package` | 包名拼错，或没执行 `apt update` | `sudo apt update`，再 `apt search --names-only 关键词` |
| `NO_PUBKEY …`、`is not signed` | 第三方源缺密钥或 `Signed-By` 路径不对（实测） | 重新下载密钥到 `Signed-By` 指定的路径；不要用 `trusted=yes` |
| `Notice: Ignoring file '….bak…'` | 备份文件放在 `sources.list.d/` 里（实测） | 备份移到 `/root` |
| `Could not get lock` | 另一个 apt 在运行（实测） | 等它结束；不要删 lock 文件 |
| purge 了软件，网站数据也没了吗 | 不会，purge 只删 `/etc` 下该包的配置文件 | 数据目录要自己处理 |
| 某包一直不升级 | 被 `apt-mark hold` 了 | `apt-mark showhold` 查，`sudo apt-mark unhold` |

---

## 🎯 动手练习

### 练习 1：装一个磁盘占用查看工具

`ncdu` 能交互式地查看哪个目录最占空间（第 7 部分会用）。完成：装上它、用 dpkg 确认 `/usr/bin/ncdu` 是它装的、看版本号，然后彻底卸载（连配置一起）。

**验收标准**：安装时 `Setting up ncdu` 出现；`dpkg -S /usr/bin/ncdu` 输出 `ncdu: /usr/bin/ncdu`；`ncdu --version` 输出 `ncdu 1.22`；卸载后 `dpkg -l ncdu` 不再显示 `ii`。

### 练习 2：ssh 命令是哪个包装的

查出 `/usr/bin/ssh` 属于哪个软件包，再查这个包当前装的版本、有没有更新的候选版本、来自哪个软件源。

**验收标准**：说出包名；从 `apt policy` 的输出里指出 `Installed` 和 `Candidate` 两个版本号，以及 `***` 那行对应的软件源。

卡住了看文末参考答案。

---

## 📌 一句话总结

装前 update、show、policy；看清 Removing 再确认；源用 .sources 加密钥，备份别放源目录。

## 下一章

[第 3-5 章 自动安全更新和重启](05-自动安全更新.md)：让服务器自己安装安全补丁，设置要不要自动重启、几点重启，并学会从日志里确认它真的在工作。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

```bash
ubuntu@web01:~$ sudo apt update
ubuntu@web01:~$ sudo apt install ncdu
```

实测输出里有：

```text
Installing:
  ncdu

Summary:
  Upgrading: 0, Installing: 1, Removing: 0, Not Upgrading: 1
  Download size: 51.0 kB
  Space needed: 122 kB / 80.5 GB available
...
Setting up ncdu (1.22-1build1) ...
```

```bash
ubuntu@web01:~$ dpkg -l ncdu | tail -1
ii  ncdu           1.22-1build1 amd64        ncurses disk usage viewer
ubuntu@web01:~$ dpkg -S /usr/bin/ncdu
ncdu: /usr/bin/ncdu
ubuntu@web01:~$ ncdu --version
ncdu 1.22
ubuntu@web01:~$ sudo apt purge ncdu
```

实测：

```text
REMOVING:
  ncdu*
...
Removing ncdu (1.22-1build1) ...
```

```bash
ubuntu@web01:~$ dpkg -l ncdu
dpkg-query: no packages found matching ncdu
```

（实测。）

思路：`purge` 连配置一起删；ncdu 没有配置文件，删完后 dpkg 里连记录都没有，所以显示 `no packages found`，而不是 `rc`。

### 练习 2

```bash
ubuntu@web01:~$ dpkg -S /usr/bin/ssh
openssh-client: /usr/bin/ssh
ubuntu@web01:~$ apt policy openssh-client
```

`apt policy` 实测输出：

```text
openssh-client:
  Installed: 1:10.2p1-2ubuntu3.8
  Candidate: 1:10.2p1-2ubuntu3.8
  Version table:
 *** 1:10.2p1-2ubuntu3.8 500
        500 http://cn.archive.ubuntu.com/ubuntu resolute-updates/main amd64 Packages
        500 http://security.ubuntu.com/ubuntu resolute-security/main amd64 Packages
        100 /var/lib/dpkg/status
     1:10.2p1-2ubuntu3 500
        500 http://cn.archive.ubuntu.com/ubuntu resolute/main amd64 Packages
```

思路：包名是 `openssh-client`（ssh 服务端是另一个包 `openssh-server`）；`Installed` 和 `Candidate` 相同，说明已经是最新；`***` 版本来自 `resolute-updates` 和 `resolute-security`，`1:10.2p1-2ubuntu3` 是 26.04 发布时的原始版本。版本号前面的 `1:` 叫 epoch，用来纠正历史上的版本编号，比较版本时它优先。
