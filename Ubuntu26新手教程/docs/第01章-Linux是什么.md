# 第 1 章 Linux 是什么：内核、发行版和开源软件

> 所属部分：第一部分 认识 Linux 和 Ubuntu　·　预计用时：50 分钟（阅读 40 分钟 + 练习 10 分钟）

## 这一章学什么

刚接触 Linux 时，你会同时听到很多名字：Linux、Ubuntu、CentOS、Debian、内核 7.0、Ubuntu 26.04、GPL……它们是什么关系，为什么网上有的教程在 Ubuntu 上照着做会报错？

学完这一章，你能做到：

- 说清楚 **内核**、**发行版**、**开源软件** 三者的关系。
- 看懂一台机器上的两个版本号：发行版版本（如 26.04）和内核版本（如 7.0.0-56-generic）。
- 找到一篇网上教程时，先判断它适不适用于 Ubuntu。

本章有三个新概念：内核（kernel）、发行版（distribution）、开源许可证（open source license）。

## 开始之前

- 不需要任何 Linux 基础。
- 本章以读懂原理为主，不用安装软件。1.6 节的命令要在 Ubuntu 里运行，你可以先看懂命令和输出，等第 5 章装好 Ubuntu 后再回来亲手运行一遍。

---

## 1.1 操作系统分成几层

### 原理

电脑上的程序（网站、数据库、你写的脚本）都不直接操作硬件。它们和硬件之间隔着操作系统。一台 Linux 电脑从上到下可以分成五层：

![一台 Linux 电脑从上到下分成五层：你、应用程序、系统工具和 Shell、内核、硬件](images/ch01-01-操作系统分层.png)

*图 1-1　一台 Linux 电脑的五层结构（示意图）*

| 层 | 做什么 | 例子 |
|---|---|---|
| 你 | 提出要求 | 输入命令 `ls`，想看看目录里有什么 |
| 应用程序 | 完成具体业务 | Nginx 提供网站，MySQL 保存数据 |
| 系统工具和 Shell | 提供基本命令和管理工具 | `bash` 接收你输入的命令，`ls` 列出文件，`apt` 装软件 |
| 内核 | 管理硬件，给上层程序提供服务 | 分配内存、读写硬盘、收发网络数据 |
| 硬件 | 真正干活的设备 | CPU、内存条、硬盘、网卡 |

图里那条红色虚线很重要：**线上面的程序不能直接碰硬件**。程序想读硬盘、想上网，都要请内核代办。程序请内核办事的这个动作叫系统调用（system call）。本书不深入讲系统调用，你只要记住「程序办事要找内核」。

为什么这样设计？如果每个程序都能直接操作硬盘，两个程序同时往同一块地方写数据，文件就会损坏；一个程序出错，整台机器都会死机。让内核统一管理，内核就能排队、检查权限、隔离出错的程序。

### 一个日常比方

把电脑想成一家餐厅：

| 餐厅 | 电脑 |
|---|---|
| 厨房里的灶台、冰箱 | 硬件 |
| 厨师长：安排哪个灶台给谁用、食材放哪里 | 内核 |
| 服务员：听你点菜，把菜单交给厨房 | Shell |
| 菜单上的各道菜 | 应用程序 |

客人（你）不能自己冲进厨房开火，要通过服务员点菜，再由厨师长安排。

### 运行一条命令时发生了什么

以你在第 11 章会学的 `ls`（列出目录里的文件）为例：

```mermaid
graph TB
    A["你输入 ls<br/>按回车"] --> B["bash 找到程序文件<br/>/usr/bin/ls 并运行它"]
    B --> C["ls 请内核<br/>读出目录里有哪些文件"]
    C --> D["内核通过硬盘驱动<br/>从硬盘读出数据"]
    D --> E["内核把文件名列表<br/>交还给 ls"]
    E --> F["ls 把文件名<br/>显示在屏幕上"]
```

*图 1-2　运行 ls 时各层怎样配合*

从图里可以看到，`ls` 自己不会读硬盘，它只负责「提要求」和「显示结果」。读硬盘是内核做的。

---

## 1.2 内核：严格意义上的「Linux」

### 原理

**内核（kernel）是操作系统最核心的那个程序，开机后第一个运行，一直运行到关机，负责管理硬件并为其他程序提供服务。**

内核主要管五件事：

| 管什么 | 具体做什么 | 你以后会在哪一章用到 |
|---|---|---|
| 进程 | 决定哪个程序什么时候用 CPU，程序出错时结束它 | 第 37–44 章 进程管理 |
| 内存 | 给每个程序分配内存，内存不够时决定结束哪个程序 | 第 44 章 内存不够 |
| 文件系统 | 把硬盘上的数据组织成目录和文件 | 第 48–61 章 磁盘管理 |
| 设备驱动 | 让硬盘、网卡、U 盘这些硬件能用 | 第 48 章 块设备 |
| 网络 | 收发网络数据、按路由表转发 | 第 62–76 章 网络 |

**Linux 这个名字，严格地说只指内核。** 它的来历：

| 时间 | 事件 |
|---|---|
| 1991 年 | 芬兰大学生 Linus Torvalds 写了一个内核，发布了 0.01 版，取名 Linux |
| 之后至今 | 全世界的公司和个人一起参与开发，官方网站是 kernel.org |
| 许可证 | GPL 第 2 版（1.5 节讲许可证是什么） |

内核的版本号写成 `主版本.次版本.修订号`，例如 `6.18.58`、`7.0`。数字越大越新。

### 功能和目的

知道「Linux 指内核」有两个实际用处：

1. 看懂版本号。`uname -r` 显示的 `7.0.0-56-generic` 是内核版本，不是 Ubuntu 版本。
2. 理解为什么同一个内核能用在完全不同的系统里。Android 手机用的也是 Linux 内核，但手机上没有 `bash`、没有 `apt`，你不能在手机上照着本书敲命令。**只有内核，不等于有了一个能用的 Linux 系统。**

### 反例：什么时候不要说「Linux 版本」

别人问「你用的是什么系统」时，不要回答「Linux 7.0」。7.0 只是内核版本，同样是 7.0 内核，可能是 Ubuntu，也可能是别的发行版，装软件的命令完全不同。应该回答发行版和版本，例如「Ubuntu 26.04」。

---

## 1.3 只有内核还不能用

### 原理

内核只管硬件，它本身不提供任何命令，也没有可以输入命令的地方。想让一台机器真正能用，还需要：

| 还缺什么 | 作用 | 例子 |
|---|---|---|
| Shell | 接收你输入的命令，找到对应的程序并运行 | bash |
| 基本命令 | 操作文件、查看系统 | ls、cp、mv、cat |
| 系统库 | 程序运行时要用到的公共代码 | glibc（C 语言标准库） |
| 服务管理 | 开机时按顺序启动各个后台程序 | systemd |
| 软件包管理 | 安装、升级、删除软件 | apt、dpkg |

这些东西里，很多来自 GNU 项目。GNU 是 Richard Stallman 在 1983 年发起的项目，目标是写一套自由的操作系统。到 1991 年，GNU 已经写好了 bash、编译器、大部分基本命令，只差一个内核；Linux 内核正好补上了这一块。所以你有时会看到 **GNU/Linux** 这个叫法，意思是「GNU 的工具 + Linux 内核」。

把这些东西一件件找齐、编译、配好，对普通人来说太难了。于是有人专门做这件事，做好的成品就叫发行版。

---

## 1.4 发行版：把内核和软件组装成一套能用的系统

### 原理

**发行版（distribution，简称 distro）是把 Linux 内核、基本工具和大量软件挑选好、编译好、测试好，配上安装程序和软件源，按固定节奏发布和更新的一套完整操作系统。**

![发行版由六部分组成：Linux 内核、基本工具、软件包管理、软件源、安装程序和默认配置、更新和安全支持](images/ch01-02-发行版由什么组成.png)

*图 1-3　一个发行版由哪些部分组成（示意图）*

Ubuntu 就是一个发行版，由 Canonical 公司主导开发，第一个版本在 2004 年发布。你平时说「装一台 Ubuntu 服务器」，装的就是图 1-3 里这一整套东西。

### 为什么有这么多发行版

每个发行版的取舍不同：更新快还是稳定、免费还是收费带技术支持、体积大还是小。它们之间又常常互相借用：一个发行版以另一个为基础，改一部分再发布。所以发行版会形成「家族」：

![常见发行版家族：Debian 家族、Red Hat 家族、其他家族](images/ch01-03-发行版家族.png)

*图 1-4　常见的发行版家族（示意图）*

**同一个家族，软件包格式和装软件的命令相同；不同家族，命令不同。** 以安装 Nginx 为例：

| 家族 | 发行版举例 | 安装 Nginx 的命令 |
|---|---|---|
| Debian 家族 | Debian、**Ubuntu** | `sudo apt install nginx` |
| Red Hat 家族 | RHEL、Rocky Linux、AlmaLinux | `sudo dnf install nginx`（老版本用 `yum`） |
| openSUSE | openSUSE | `sudo zypper install nginx` |
| Arch | Arch Linux | `sudo pacman -S nginx` |
| Alpine | Alpine | `apk add nginx` |

Ubuntu 以 Debian 为基础。所以 Debian 的教程大多能直接在 Ubuntu 上用；RHEL、Rocky Linux 的教程，装软件的命令、配置文件的位置常常不一样，要换成 Ubuntu 的写法。

### 一个修复是怎样到达你电脑上的

软件的原作者叫「上游」（upstream）。发行版不自己从头写每个软件，而是把上游发布的代码拿来打包。以 bash 修了一个 bug 为例：

```mermaid
graph TB
    A["上游：bash 的作者<br/>修复 bug，发布新版本"] --> B["Debian 的维护者<br/>把新版本打成 .deb 包"]
    B --> C["Ubuntu 的开发者<br/>同步过来、加补丁、测试"]
    C --> D["放到 Ubuntu 的软件源<br/>（Ubuntu 的下载服务器）"]
    D --> E["你运行<br/>sudo apt upgrade"]
    E --> F["你电脑上的 bash<br/>更新到修复后的版本"]
```

*图 1-5　一个修复从上游到你电脑的路径*

这条路径说明了两件事：

1. 你平时不需要去各个软件的官网下载安装包。装软件、打补丁，都通过发行版的软件源完成（第 34–36 章）。
2. 上游刚发布的新版本，要过一段时间才会进入 Ubuntu 的软件源。Ubuntu 软件源里的版本比官网旧一些是正常的，这是为了先测试、求稳定。

### 反例：什么时候不该混用不同发行版的东西

- 不要在 Ubuntu 上装 `dnf` 来安装 Red Hat 家族的 `.rpm` 包。Ubuntu 的软件源里确实有 `dnf` 这个软件包（1.6 节的常见问题会看到提示），但它管不了 Ubuntu 自己的软件，装进来的 rpm 包也不会被 apt 识别，升级和删除时会出问题。
- 不要把别的发行版的软件源加进 Ubuntu。不同发行版的软件包依赖关系不同，混用会导致升级失败。

---

## 1.5 开源软件和许可证

### 原理

**开源软件（open source software）是源代码公开，并且按照许可证允许任何人使用、查看、修改和再分发的软件。**

**许可证（license）是作者写下的使用条件，规定了你拿到这个软件后可以做什么、必须做到什么。** Ubuntu 里绝大多数软件都是开源的，但它们用的许可证不同。常见的分两类：

![GPL 类和宽松型许可证的对比](images/ch01-04-开源许可证对比.png)

*图 1-6　两类常见开源许可证的对比（示意图）*

| 类别 | 代表 | 最大的区别 |
|---|---|---|
| GPL 类（也叫传染型） | GPL 第 2 版、GPL 第 3 版 | 如果你把修改过的程序**发给别人**，必须同时提供修改后的源代码，而且仍然用 GPL |
| 宽松型 | MIT、BSD、Apache 2.0 | 修改后发给别人时，可以不公开源代码，保留原作者的版权声明即可 |

GPL 的义务在「分发」时才产生。只在自己公司内部的服务器上运行、修改，不发给外部的人，不需要公开源代码。（例外是 AGPL 许可证：通过网络给别人提供服务也算分发。遇到 AGPL 的软件要单独看条款。）

### 功能和目的

| 场景 | 知道许可证有什么用 |
|---|---|
| 在公司服务器上装 Ubuntu、Nginx、MySQL 部署网站 | 可以放心免费使用，不需要买授权 |
| 公司要把一个开源软件改一改，做成产品卖给客户 | 要先看许可证：GPL 的要把改过的源代码一起给客户，宽松型的不用 |
| 选用第三方组件 | 许可证写在软件包的 copyright 文件里，1.6 节第 5 步会教你怎么查 |

### 开源不等于什么

| 常见误解 | 实际情况 |
|---|---|
| 开源 = 没人负责 | Ubuntu 由 Canonical 公司维护，定期发布安全更新；Canonical 靠付费技术支持等服务赚钱 |
| 开源 = 可以随便拿去卖、不用管条件 | 要遵守许可证，GPL 软件改了再分发就要公开源代码 |
| 免费的都是开源的 | 很多免费软件不公开源代码，不算开源 |

---

## 1.6 亲手看一看：一台 Ubuntu 里的发行版、内核和软件包

### 目的

用 5 条命令，把前面讲的三个概念在真实系统里对上号：

| 要看什么 | 命令 | 看的是哪一层 |
|---|---|---|
| 发行版名称和版本 | `cat /etc/os-release` | 发行版 |
| 内核版本 | `uname -r` | 内核 |
| 一个命令来自哪个软件包 | `dpkg -S 文件路径` | 软件包 |
| 软件包是不是从 Debian 来的 | `apt-cache show 软件包名` | 发行版家族 |
| 软件包用什么许可证 | `grep License: /usr/share/doc/软件包名/copyright` | 开源许可证 |

### 方法

查看版本信息有好几种命令，区别如下：

| 命令 | 显示什么 | 说明 |
|---|---|---|
| `cat /etc/os-release` | 发行版的完整信息 | 所有主流发行版都有这个文件，**最通用**，本书用它 |
| `lsb_release -a` | 发行版名称、版本、代号 | 输出更短；有的发行版默认没装这个命令 |
| `uname -r` | 内核版本 | 只看内核 |
| `cat /proc/version` | 内核版本和编译信息 | 信息更多，新手一般用不到 |

### 执行步骤

> 执行位置：以下命令都在 Ubuntu 的命令行里运行，提示符是 `zhang@ZHANG-PC:~$`。`zhang` 是用户名，`ZHANG-PC` 是电脑名，你的电脑上会显示你自己的名字。现在还没装 Ubuntu 的话，先看懂每一步的输出，第 5 章装好后回来运行。
>
> 下面的输出是写作时在 Ubuntu 26.04.1 里实测的。第 2 步的 WSL 输出除外，那一步在写作环境里无法实测，单独标注了。

#### 第 1 步　查看发行版信息

```
zhang@ZHANG-PC:~$ cat /etc/os-release
```

| 部分 | 作用 |
|---|---|
| `cat` | 把文件内容显示出来（第 13 章详细讲） |
| `/etc/os-release` | 记录发行版信息的文件，由发行版安装时写好 |

实测输出：

```
PRETTY_NAME="Ubuntu 26.04.1 LTS"
NAME="Ubuntu"
VERSION_ID="26.04"
VERSION="26.04.1 LTS (Resolute Raccoon)"
VERSION_CODENAME=resolute
ID=ubuntu
ID_LIKE=debian
HOME_URL="https://www.ubuntu.com/"
SUPPORT_URL="https://help.ubuntu.com/"
BUG_REPORT_URL="https://bugs.launchpad.net/ubuntu/"
PRIVACY_POLICY_URL="https://www.ubuntu.com/legal/terms-and-policies/privacy-policy"
UBUNTU_CODENAME=resolute
LOGO=ubuntu-logo
```

重点看这几行：

| 行 | 含义 |
|---|---|
| `NAME="Ubuntu"` | 发行版名称 |
| `VERSION="26.04.1 LTS (Resolute Raccoon)"` | 版本 26.04.1，LTS 表示长期支持版（第 2 章讲），Resolute Raccoon 是这个版本的代号 |
| `VERSION_CODENAME=resolute` | 代号的简写，配置软件源时会用到（第 36 章） |
| `ID_LIKE=debian` | **这个发行版属于 Debian 家族**。看到它，就知道 Debian 的教程大多能用 |

**看到什么算做对**：输出里有 `NAME="Ubuntu"` 和 `VERSION_ID="26.04"`。小版本号（26.04 后面的 .1、.2）随更新变化，不影响。

#### 第 2 步　查看内核版本

```
zhang@ZHANG-PC:~$ uname -r
```

| 部分 | 作用 |
|---|---|
| `uname` | 显示内核和系统信息 |
| `-r` | 只显示内核版本（r 是 release 的缩写） |

在 WSL 里你会看到类似这样的输出（⚠ 未实机验证。版本号取自 WSL 3.0.5 发布说明，以你电脑上的实际输出为准）：

```
6.18.58.1-microsoft-standard-WSL2
```

注意，这不是 Ubuntu 的内核。WSL 用的是微软为 WSL 专门编译的 Linux 内核，名字里带 `microsoft-standard-WSL2`。如果 Ubuntu 26.04 装在真实服务器或虚拟机上，内核由 Ubuntu 提供，写作时软件源里最新的是 `7.0.0-56-generic`：

| 版本号的部分 | 含义 |
|---|---|
| `7.0.0` | 上游 Linux 内核的版本 |
| `-56` | Ubuntu 给这个内核的修订编号，打补丁、修漏洞后数字变大 |
| `-generic` | 通用版，适合大多数电脑和服务器 |

![同样是 Ubuntu 26.04，内核可能来自 Ubuntu、微软或宿主机](images/ch01-05-同一个Ubuntu配不同内核.png)

*图 1-7　同一个 Ubuntu，内核可能来自不同的地方（示意图）*

这正好说明了 1.2 节和 1.4 节讲的关系：**发行版（上层的工具和软件）和内核是两样东西，可以分开替换**。

**看到什么算做对**：输出一行以数字开头的版本号。WSL 里版本号中带 `microsoft-standard-WSL2`。

#### 第 3 步　查看命令来自哪个软件包

```
zhang@ZHANG-PC:~$ dpkg -S /usr/bin/bash /usr/bin/cp /usr/bin/apt
```

| 部分 | 作用 |
|---|---|
| `dpkg` | Debian 家族最底层的软件包工具（第 34 章讲） |
| `-S` | 查找某个文件是哪个软件包装进来的（S 是 search 的缩写） |
| `/usr/bin/bash` 等 | 要查的文件，可以一次写多个，用空格隔开 |

实测输出：

```
bash: /usr/bin/bash
coreutils-from-uutils: /usr/bin/cp
apt: /usr/bin/apt
```

每行冒号前面是软件包名，后面是文件路径。`cp` 来自 `coreutils-from-uutils`，说明 Ubuntu 26.04 的基本命令换成了 uutils（用 Rust 语言重写的版本，第 2 章讲这个变化）。这就是发行版在做「挑选和组装」：同样叫 `cp`，不同发行版、不同版本可能装的是不同人写的程序。

**看到什么算做对**：输出三行，每行都是「软件包名: 文件路径」。

#### 第 4 步　确认 Ubuntu 以 Debian 为基础

```
zhang@ZHANG-PC:~$ apt-cache show bash | grep -E "^(Maintainer|Original-Maintainer)"
```

| 部分 | 作用 |
|---|---|
| `apt-cache show bash` | 显示 bash 软件包的详细信息 |
| `\|` | 管道，把前一个命令的输出交给后一个命令（第 16 章讲） |
| `grep -E "^(Maintainer\|Original-Maintainer)"` | 只留下以 Maintainer 或 Original-Maintainer 开头的行 |

实测输出：

```
Maintainer: Ubuntu Developers <ubuntu-devel-discuss@lists.ubuntu.com>
Original-Maintainer: Matthias Klose <doko@debian.org>
```

| 行 | 含义 |
|---|---|
| `Maintainer` | 现在由 Ubuntu 开发者维护 |
| `Original-Maintainer` | 最初的维护者，邮箱是 `@debian.org`，说明这个包是从 Debian 拿过来的 |

这就是图 1-5 里「Debian 打包 → Ubuntu 同步」那一步留下的记录。

**看到什么算做对**：能看到 `Original-Maintainer` 一行，邮箱以 `debian.org` 结尾。

#### 第 5 步　查看软件包的许可证

```
zhang@ZHANG-PC:~$ grep -m1 License: /usr/share/doc/bash/copyright /usr/share/doc/rust-coreutils/copyright
```

| 部分 | 作用 |
|---|---|
| `grep` | 在文件里找包含指定文字的行（第 23 章讲） |
| `-m1` | 每个文件只显示找到的第 1 行 |
| `License:` | 要找的文字 |
| 后面两个路径 | bash 和 uutils（软件包名 rust-coreutils）的版权说明文件 |

实测输出：

```
/usr/share/doc/bash/copyright:License: GPL-3+
/usr/share/doc/rust-coreutils/copyright:License: MIT
```

bash 用 GPL 第 3 版或更新版本（`3+`），uutils 用 MIT。这就是图 1-6 里的两类许可证。

**看到什么算做对**：输出两行，分别是 `GPL-3+` 和 `MIT`。

#### 改错一处试试

把文件名多打一个 s：

```
zhang@ZHANG-PC:~$ cat /etc/os-releases
cat: /etc/os-releases: No such file or directory
```

`No such file or directory` 表示「没有这个文件或目录」，这是 Linux 里最常见的报错，几乎都是路径或文件名打错了。Linux 区分大小写，`/etc/OS-release` 也会报同样的错（第 3 章讲）。

把选项 `-r` 错写成大写 `-R`：

```
zhang@ZHANG-PC:~$ uname -R
error: unexpected argument '-R' found

Usage: uname [OPTION]...

For more information, try '--help'.
```

`unexpected argument '-R'` 表示「不认识 -R 这个参数」。Linux 命令的选项也区分大小写，`-r` 和 `-R` 是两个不同的选项。报错最后一行提示用 `--help` 查看正确用法（第 8 章讲）。

---

## ⚠ 常见问题

### 问题 1：照着网上教程输入 yum 或 dnf，提示找不到命令

**现象**：教程让你运行 `yum install nginx`，Ubuntu 里显示（实测）：

```
zhang@ZHANG-PC:~$ yum install nginx
Command 'yum' not found, did you mean:
  command 'sum' from deb coreutils-from-gnu (0.0.0~ubuntu25)
  command 'sum' from deb coreutils-from-uutils (0.0.0~ubuntu25)
  command 'num' from deb quickcal (2.4-1build1)
  command 'gum' from deb gum (0.17.0-1)
Try: apt install <deb name>
```

下面几行「did you mean」是 Ubuntu 猜你可能想输入的相似命令，和你要做的事无关，每次显示的顺序也可能不同。

**原因**：`yum` 和 `dnf` 是 Red Hat 家族装软件的命令。这篇教程是给 RHEL、CentOS、Rocky Linux 写的，不是给 Ubuntu 写的。

**处理步骤**：

1. 确认教程用的发行版：看教程开头写的系统，或者看它的命令里有没有 `yum`、`dnf`、`rpm`。
2. 把装软件的命令换成 Ubuntu 的写法：`yum install nginx` 或 `dnf install nginx` 换成 `sudo apt install nginx`（第 35 章详细讲）。
3. 配置文件的位置可能也不同。例如 Nginx 的网站配置，Red Hat 家族放在 `/etc/nginx/conf.d/`，Ubuntu 习惯放在 `/etc/nginx/sites-available/`。遇到这种差异时，换一篇写给 Ubuntu 的教程更省事。

**怎样算处理好**：用 `sudo apt install` 装上了软件，后面的步骤用的是适合 Ubuntu 的写法。

**怎样预防**：搜索教程时在关键词里加上「Ubuntu」和版本号，例如「Ubuntu 26.04 安装 nginx」。

### 问题 2：提示「可以用 apt install dnf 安装」，装上以后还是不对

**现象**：运行 `dnf install nginx`，Ubuntu 提示可以安装 dnf（实测）：

```
zhang@ZHANG-PC:~$ dnf install nginx
Command 'dnf' not found, but can be installed with:
sudo apt install dnf
```

照着装了 dnf 之后，再用 dnf 装软件，不是报错就是装上的东西 apt 不认识。（⚠ 写作环境的账号没有 sudo 权限，实测时最后一行显示为 `apt install dnf` 和 `Please ask your administrator.`；WSL 里你的账号有 sudo 权限，显示为上面这样。）

**原因**：Ubuntu 的软件源里确实有 dnf 这个软件包，所以提示说能装。但 dnf 是给 Red Hat 家族管理 rpm 包用的，它管不了 Ubuntu 的 deb 包。用它装进来的软件，apt 不知道，以后升级、删除都会乱。

**处理步骤**：

1. 不要用 dnf 装任何东西。已经装了 dnf 的话，删掉它：`sudo apt remove dnf`（第 35 章讲 remove）。
2. 改用 `sudo apt install 软件名`。

**怎样算处理好**：运行 `dnf`，又出现 `Command 'dnf' not found`。

**怎样预防**：看到 `Command 'xxx' not found, but can be installed with` 时，先想一想这个命令是不是本来就是给别的发行版用的，再决定装不装。

### 问题 3：WSL 里 uname -r 显示的版本和 Ubuntu 对不上

**现象**：`cat /etc/os-release` 显示 Ubuntu 26.04，内核应该是 7.0，`uname -r` 却显示 `6.18.58.1-microsoft-standard-WSL2` 这样的版本。有人会以为系统装错了，或者想用 `sudo apt install linux-image-generic` 把内核「升级」到 7.0。

**原因**：WSL 用的是微软提供的内核（图 1-7），不是 Ubuntu 的内核。WSL 里装 Ubuntu 的内核包，只是把文件放进硬盘，启动时根本不会用它，还白白占空间。

**处理步骤**：

1. 确认版本号里带 `microsoft-standard-WSL2`，说明一切正常。
2. 不要在 WSL 里安装 `linux-image-*` 开头的内核包。
3. 想更新 WSL 的内核，要在 Windows 的 PowerShell 里运行 `wsl --update`（第 5 章讲，⚠ 未实机验证）。

**怎样算处理好**：知道发行版版本看 `/etc/os-release`，内核版本看 `uname -r`，两者来自不同的地方。

**怎样预防**：问问题、记笔记时把两个版本分开写，例如「Ubuntu 26.04，WSL 内核 6.18.58.1」。

### 问题 4：网上的 Ubuntu 教程太旧，按步骤做文件对不上

**现象**：教程让你编辑 `/etc/apt/sources.list` 换软件源，打开后发现里面没有软件源地址，只有几行注释（实测）：

```
# Ubuntu sources have moved to the /etc/apt/sources.list.d/ubuntu.sources
# file, which uses the deb822 format. Use deb822-formatted .sources files
# to manage package sources in the /etc/apt/sources.list.d/ directory.
# See the sources.list(5) manual page for details.
```

**原因**：同一个发行版的不同版本之间也会改变做法。从 Ubuntu 24.04 起，软件源改放在 `/etc/apt/sources.list.d/ubuntu.sources`，格式也变了。教程是给 Ubuntu 22.04 或更早的版本写的。

**处理步骤**：

1. 看教程写于哪一年、针对哪个 Ubuntu 版本。
2. 运行 `cat /etc/os-release` 确认自己的版本。
3. 版本差得多时，按自己的版本找教程。换软件源这件事，本书第 36 章按 26.04 的写法讲。

**怎样算处理好**：找到了和自己版本一致的做法，文件路径和内容都对得上。

**怎样预防**：用下面这个顺序判断一篇教程能不能用。

```mermaid
graph TB
    A["找到一篇 Linux 教程"] --> B{"用的是 Debian 家族吗？<br/>（apt、.deb）"}
    B -- "不是<br/>（yum、dnf、rpm）" --> C["只参考思路<br/>命令换成 Ubuntu 的写法"]
    B -- "是" --> D{"Ubuntu 版本和你的<br/>相差很多吗？"}
    D -- "相差很多<br/>（如 18.04、20.04）" --> E["注意已经变化的地方<br/>优先找新版本的教程"]
    D -- "接近<br/>（24.04、26.04）" --> F["可以照着做"]
```

*图 1-8　判断一篇网上教程能不能用*

### 问题 5：以为开源软件改了以后可以随便拿去卖

**现象**：公司打算把一个开源软件改一改，打包进自己的产品卖给客户，并且不给源代码。

**原因**：没有看许可证。如果这个软件用 GPL，把修改后的程序发给客户就必须同时提供修改后的源代码。

**处理步骤**：

1. 在 Ubuntu 里查看许可证：`grep License: /usr/share/doc/软件包名/copyright`，或者去软件的官网、代码仓库看 LICENSE 文件。
2. GPL 类：分发时必须提供源代码；只在公司内部使用则不需要。
3. MIT、BSD、Apache 类：保留原作者的版权声明即可。
4. 涉及正式产品时，请公司法务确认。

**怎样算处理好**：清楚这个软件的许可证，公司的做法符合许可证要求。

**怎样预防**：选用开源组件之前，先把许可证登记下来。

---

## 🎯 动手练习

### 练习 1：从输出判断发行版和命令

下面是另一台服务器上 `cat /etc/os-release` 的前几行（实测，取自 Rocky Linux 10 官方容器镜像）：

```
NAME="Rocky Linux"
VERSION="10.3 (Red Quartz)"
RELEASE_TYPE="stable"
ID="rocky"
ID_LIKE="rhel centos fedora"
VERSION_ID="10.3"
```

回答：

1. 这是哪个发行版？版本多少？
2. 它属于哪个家族？你是从哪一行看出来的？
3. 在这台服务器上安装 Nginx，命令大概是什么？能不能用 `sudo apt install nginx`？

**验收标准**：三个问题都答对，第 2 题能指出具体是哪一行。

### 练习 2：发行版和内核对不上

写作本书时，在一个运行 Ubuntu 26.04 的环境里实测了下面两条命令：

```
zhang@ZHANG-PC:~$ cat /etc/os-release | grep PRETTY_NAME
PRETTY_NAME="Ubuntu 26.04.1 LTS"
zhang@ZHANG-PC:~$ uname -r
6.1.193-244.422.amzn2023.x86_64
```

回答：

1. 这个环境的发行版是什么？
2. 内核是谁提供的？（提示：`amzn2023` 是 Amazon Linux 2023 的缩写）
3. 参考图 1-7，这个环境最可能是哪一种情况：真实服务器、WSL、还是容器？为什么？

**验收标准**：能说出「发行版是 Ubuntu 26.04.1，内核来自宿主机 Amazon Linux 2023，这是一个容器」，并说清理由。

卡住了看文末参考答案。

---

## 📌 一句话总结

Linux 严格说是内核；Ubuntu 是把内核和软件组装好的发行版，属于 Debian 家族。

## 参考资料

- [The Linux Kernel Archives](https://www.kernel.org/)（Linux 内核官方网站）
- [The GNU Operating System and the Free Software Movement](https://www.gnu.org/)（GNU 项目官方网站）
- [The enterprise Linux for open source innovation | Ubuntu](https://ubuntu.com/)（Ubuntu 官方网站）
- [Licenses – Open Source Initiative](https://opensource.org/licenses)（开源许可证列表）
- [Release 3.0.5 · microsoft/WSL · GitHub](https://github.com/microsoft/WSL/releases/tag/3.0.5)（WSL 发布说明，含内核版本）

## 下一章

第 2 章讲 Ubuntu 26.04 LTS 本身：版本号 26.04 是怎么来的，LTS 能用多少年，服务器版有什么，26.04 和以前的版本相比改了哪些地方。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1

1. 发行版是 Rocky Linux，版本 10.3（`NAME` 和 `VERSION` 两行）。
2. 属于 Red Hat 家族。看 `ID_LIKE="rhel centos fedora"` 这一行：它说明 Rocky Linux 和 RHEL、CentOS、Fedora 是同一类。
3. 用 `sudo dnf install nginx`。不能用 `sudo apt install nginx`，Red Hat 家族的系统上默认没有 apt，软件包格式也是 rpm 而不是 deb。

思路：判断家族最快的办法是看 `ID_LIKE`。Ubuntu 的这一行是 `ID_LIKE=debian`。

### 练习 2

1. 发行版是 Ubuntu 26.04.1 LTS（`PRETTY_NAME` 一行）。
2. 内核来自 Amazon Linux 2023，不是 Ubuntu 的内核（Ubuntu 的内核版本以 `-generic` 等结尾），也不是 WSL 的内核（WSL 的带 `microsoft-standard-WSL2`）。
3. 是容器。容器里只有发行版的上层部分（工具和软件），没有自己的内核，用的是宿主机的内核。这里的宿主机运行的是 Amazon Linux 2023，所以 `uname -r` 显示的是 Amazon Linux 的内核。

思路：`/etc/os-release` 和 `uname -r` 分别看上层和下层，两者来自不同的地方。对不上时，用内核版本里的标记（`generic`、`microsoft-standard-WSL2`、其他发行版的缩写）判断内核是谁提供的。
