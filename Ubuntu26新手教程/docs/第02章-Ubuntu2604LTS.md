# 第 2 章 Ubuntu 26.04 LTS：版本号、支持期和新变化

> 所属部分：第一部分 认识 Linux 和 Ubuntu　·　预计用时：50 分钟（阅读 40 分钟 + 练习 10 分钟）

## 这一章学什么

第 1 章说过，Ubuntu 是一个发行版。但 Ubuntu 也有很多版本：22.04、24.04、26.04、26.10……公司要装一台服务器，该选哪个？装好以后能用多少年？网上 24.04 的教程在 26.04 上还能不能照着做？

学完这一章，你能做到：

- 看懂 `26.04.1 LTS (Resolute Raccoon)` 里每一部分的意思。
- 说出 26.04 LTS 免费的安全更新到哪一天，以及到期后怎么办。
- 根据用途选版本：什么时候选 LTS，什么时候可以选普通版。
- 知道 26.04 和以前相比改了哪些地方，看旧教程时避开这些坑。

本章有三个新概念：LTS 和发布周期、支持期（标准支持和 Ubuntu Pro）、软件源的四个部分（main、universe 等）。

## 开始之前

- 上一章你已经知道：Linux 严格说是内核，Ubuntu 是发行版，属于 Debian 家族；`cat /etc/os-release` 看发行版版本，`uname -r` 看内核版本。
- 本章以读懂原理为主。2.6 节的命令要在 Ubuntu 里运行，可以先看懂输出，第 5 章装好 Ubuntu 后再回来亲手运行。

---

## 2.1 版本号怎么读

### 原理

Ubuntu 的版本号不是 1、2、3 这样往上数，而是 **发布的年份和月份**：

![Ubuntu 版本号 26.04.1 LTS (Resolute Raccoon) 的每一部分：年份、月份、小版本、LTS、代号、系列名](images/ch02-01-版本号怎么读.png)

*图 2-1　一个 Ubuntu 版本号的每一部分（示意图）*

| 部分 | 例子 | 含义 |
|---|---|---|
| 年份 | `26` | 2026 年发布 |
| 月份 | `04` | 4 月发布。Ubuntu 每年只在 4 月和 10 月发布，所以只有 `.04` 和 `.10` 两种 |
| 小版本（point release） | `.1` | 把发布以来的修复汇总，重新制作一次安装镜像。26.04.1 和 26.04 是同一个版本，不是升级了一个大版本 |
| LTS | `LTS` | Long Term Support（长期支持）的缩写。带 LTS 的版本支持 5 年，不带的只支持 9 个月 |
| 代号 | `Resolute Raccoon` | 「形容词 + 动物」，两个词的首字母相同。Resolute Raccoon 意思是「坚定的浣熊」 |
| 系列名 | `resolute` | 代号第一个词的小写。软件源配置、网上资料里常用它代表这个版本 |

为什么用年月做版本号？一看就知道这个版本有多新、大概什么时候到期。看到 `18.04`，马上就知道它是 2018 年的，已经很旧了。

### 最近几个版本的代号

网上的资料常常只写代号不写版本号，例如「在 noble 上安装」。下面这张表是写作时 Ubuntu 26.04 自带的版本数据（2.6 节第 3 步教你自己查）：

| 版本 | 代号 | 系列名 | 发布日期 |
|---|---|---|---|
| 22.04 LTS | Jammy Jellyfish | jammy | 2022-04-21 |
| 24.04 LTS | Noble Numbat | noble | 2024-04-25 |
| 25.10 | Questing Quokka | questing | 2025-10-09 |
| **26.04 LTS** | **Resolute Raccoon** | **resolute** | **2026-04-23** |
| 26.10 | Stonking Stingray | stonking | 2026-10-15 |
| 27.04 | Tenacious T-Rex | tenacious | 2027-04-22（写作时还在开发中） |

---

## 2.2 发布节奏：普通版和 LTS

### 原理

Ubuntu 按固定的日程发布新版本：

- **每 6 个月**发布一个版本（4 月和 10 月）。
- **每 2 年的 4 月**发布的那个版本是 **LTS**（长期支持版），例如 22.04、24.04、26.04。
- 其余的版本叫 **普通版**（官方叫 interim release，过渡版本），例如 25.10、26.10。

两种版本的区别在于 **能收到多久的安全更新**：

![Ubuntu 2024–2029 年发布时间线：LTS 版本横条长达 5 年，普通版只有 9 个月](images/ch02-02-发布节奏时间线.png)

*图 2-2　Ubuntu 的发布节奏（示意图）*

| | LTS 版本 | 普通版 |
|---|---|---|
| 多久发布一次 | 每 2 年 | 每 6 个月 |
| 免费安全更新 | 5 年 | 9 个月 |
| 软件版本 | 发布时的版本，之后只修漏洞、不大改 | 更新，能用上最新的软件和内核 |
| 适合谁 | 服务器、公司电脑、要长期运行的系统 | 想尝鲜、愿意频繁升级的人 |

为什么要分两种？更新快和稳定是矛盾的：软件版本越新，功能越多，但没经过长时间检验，也更容易出新问题。普通版给想要新功能的人用，它们发现的问题修好以后，再进入下一个 LTS。

### 功能和目的：该选哪个版本

![选版本的判断流程：要长期稳定运行就选最新的 LTS；只想试新功能且能接受频繁升级，才选普通版](images/ch02-03-该选哪个版本.png)

*图 2-3　该选哪个版本*

本书选 26.04 LTS，原因是：它是写作时最新的 LTS，免费的安全更新一直到 2031 年，你学的内容在这几年里都不会过时。

### 反例：什么时候不该选普通版

- **不要把普通版装在公司的正式服务器上。** 26.10 在 2027 年 7 月就停止更新了。到期以后不升级，系统就没有安全补丁；升级的话，每 9 个月就要把整台服务器升级一次，风险和工作量都很大（2.5 节常见问题 1 会看到到期后的报错）。

---

## 2.3 LTS 能用多久：标准支持和 Ubuntu Pro

### 原理

LTS 的「5 年」指的是 **标准安全维护**（Standard security maintenance）：这 5 年里，Canonical 免费为软件发布安全补丁，你运行 `sudo apt upgrade` 就能装上。5 年后还想继续收到补丁，需要 **Ubuntu Pro**。

**Ubuntu Pro 是 Canonical 提供的扩展支持订阅，能把 LTS 的安全更新延长到 10 年，另购 Legacy 附加服务最长到 15 年。个人使用最多 5 台电脑免费。**

![Ubuntu 26.04 LTS 的三段支持期：标准支持到 2031-05，ESM 到 2036-04，Legacy 附加到 2041-04](images/ch02-04-LTS支持期.png)

*图 2-4　Ubuntu 26.04 LTS 的支持期（示意图）*

| 阶段 | 26.04 LTS 的截止日期 | 费用 |
|---|---|---|
| 标准支持 | 2031-05-29 | 免费 |
| ESM 扩展安全维护（Expanded Security Maintenance） | 2036-04-23 | 需要 Ubuntu Pro；个人最多 5 台免费 |
| Legacy 附加 | 2041-04-30 | Ubuntu Pro 另外付费 |

### 免费的 5 年只管 main

这里有一个容易被忽略的地方：**标准支持只保证 main 部分的软件**。Ubuntu 的软件源分成四个部分：

![Ubuntu 软件源的四个部分：main、restricted、universe、multiverse](images/ch02-05-软件源的四个部分.png)

*图 2-5　软件源的四个部分（示意图）*

| 部分 | 谁维护 | 是否开源 | 免费的 5 年里有没有安全更新 |
|---|---|---|---|
| main | Canonical | 是 | **有** |
| restricted | Canonical | 否（驱动程序） | 有 |
| universe | 社区 | 是 | **不保证**，要 Ubuntu Pro 的 ESM 才覆盖 |
| multiverse | 社区 | 否 | 不保证 |

所以，服务器上最好只用 main 里的软件。Nginx、OpenSSH、MySQL 这些常用的服务器软件都在 main 里。装一个软件之前，可以用 `apt-cache policy 软件包名` 看它属于哪一部分（2.6 节第 6 步）。

### 一个 LTS 版本的一生

![26.04 LTS 的一生：2026-04 发布，8 月出 26.04.1，之后每半年左右一个小版本，2031-05 标准支持结束，Pro 到 2036，Legacy 到 2041](images/ch02-06-一个LTS版本的一生.png)

*图 2-6　一个 LTS 版本从发布到停止支持*

图里的 **26.04.1** 是一个重要的节点：Ubuntu 要等 LTS 出了第一个小版本（修掉发布初期的问题）之后，才开始提示 24.04 的用户升级到 26.04。所以公司升级服务器，一般也等到 .1 以后再动手。

### 反例：什么时候不需要 Ubuntu Pro

- 本书的练习环境、个人学习用的电脑：5 年的标准支持足够用，不需要开通。
- 服务器只用 main 里的软件，并且会在 2031 年前升级到下一个 LTS：也不需要。

需要的情况是：服务器上有 universe 的软件必须持续打补丁，或者到了 2031 年还不能升级系统。开通方法在第 35 章介绍。

---

## 2.4 服务器版、桌面版和 WSL 版

### 原理

同一个 Ubuntu 26.04，有好几种安装形式。它们 **共用同一个软件源**，区别只是「预装了哪些软件包、怎样安装、怎样开机」：

![同一个软件源做成服务器版、WSL 版、桌面版等不同的安装形式](images/ch02-07-同一个软件源多种安装形式.png)

*图 2-7　同一个软件源，多种安装形式（示意图）*

| | 服务器版 | WSL 版（本书用） | 桌面版 |
|---|---|---|---|
| 怎样安装 | 用安装光盘（ISO 文件）装到服务器或虚拟机 | 在 Windows 里运行一条命令（第 4 章） | 用安装光盘装到电脑 |
| 图形界面 | 没有 | 没有 | 有 |
| 内核 | Ubuntu 的 7.0 内核 | 微软的 WSL 内核 | Ubuntu 的 7.0 内核 |
| 开机过程 | 自己管（引导程序、systemd） | Windows 启动它 | 自己管 |
| 软件包、命令 | 相同 | 相同 | 相同 |

### 功能和目的

表里最后一行是本书选 WSL 的理由：**软件包和命令都一样**，在 WSL 里学会的 `ls`、`apt`、`systemctl`、磁盘和网络命令，拿到真正的服务器上照样能用。

### 反例：WSL 学不到的东西

WSL 不负责「装系统」和「开机」，这几部分只能到真正的服务器或虚拟机上学：

- 用安装光盘装系统的过程。
- 开机引导（GRUB）、换内核。
- netplan 真正生效的网络配置（第 70 章只在 WSL 里练写配置和检查语法）。

---

## 2.5 26.04 和以前相比改了什么

### 原理

Ubuntu 每个 LTS 都会吸收之前两年里普通版的改动。从 24.04 到 26.04，中间经过了 24.10、25.04、25.10 三个普通版，累积的变化不少。对学命令行的新手，最需要知道的是下面这些：

![Ubuntu 26.04 的主要变化：sudo-rs、uutils、内核 7.0、APT 3、chrony、systemd 259 和 OpenSSH 10.2](images/ch02-08-2604的新变化.png)

*图 2-8　Ubuntu 26.04 和 24.04 相比的主要变化（示意图）*

| 变化 | 24.04 | 26.04 | 对你有什么影响 | 本书哪里讲 |
|---|---|---|---|---|
| sudo | 原版 sudo | **sudo-rs**（用 Rust 语言重写） | 日常用法不变；原版改名为 `sudo.ws`，仍可以安装 | 第 33 章 |
| 基本命令 | GNU coreutils | **uutils**（用 Rust 语言重写）：`ls`、`cat`、`mkdir` 等 | 报错信息的写法和旧教程不一样；`cp`、`mv`、`rm` 暂时仍是 GNU 版 | 第 11–12 章 |
| 内核 | 6.8 | **7.0** | 服务器版、虚拟机用新内核；WSL 不受影响 | 第 1 章 |
| APT | 2.7 | **3.x** | 输出格式变了；`apt show` 自动分页；新增 `apt history-list`；删除了 `apt-key` | 第 35 章 |
| 软件源配置 | 已改为 `ubuntu.sources` | 同 24.04 | 22.04 及更早的教程让你改 `sources.list`，在 26.04 上对不上 | 第 36 章 |
| 时间同步 | systemd-timesyncd | **chrony** | 用加密的 NTS 协议对时 | 第 45 章 |
| systemd | 255 | **259** | `/tmp` 默认放在内存里，重启后清空 | 第 10、45 章 |
| OpenSSH | 9.6 | **10.2** | 不再支持很旧的 DSA 密钥 | 第 71 章 |

为什么要用 Rust 重写 sudo 和基本命令？这些程序每天都在以管理员权限运行，一旦有漏洞影响很大。Rust 语言在编译时就能挡住一大类内存错误，这类错误是很多安全漏洞的来源。代价是新写的程序和原来的程序还没有做到百分之百兼容，所以 Ubuntu 保留了 GNU 版本作为后备。

### 反例：旧教程里的这些写法在 26.04 上要小心

| 旧教程的写法 | 在 26.04 上 |
|---|---|
| 编辑 `/etc/apt/sources.list` 换源 | 文件里只剩说明注释，要改 `/etc/apt/sources.list.d/ubuntu.sources`（第 1 章常见问题 4） |
| `apt-key add` 添加软件源密钥 | 命令已删除，改用 `/etc/apt/keyrings/` 目录（第 36 章） |
| 按旧教程里的报错原文搜索问题 | uutils 的报错写法不同，搜不到时去掉报错里的具体文字再搜 |

---

## 2.6 亲手看一看：版本、支持期和新变化

### 目的

用 6 条命令，在自己的 Ubuntu 里查到本章讲的内容：

| 要看什么 | 命令 |
|---|---|
| 版本和代号 | `lsb_release -a` |
| 现在还在支持期内的版本 | `ubuntu-distro-info --supported -f` |
| 26.04 的发布日期和各阶段截止日期 | `grep` 查看 `/usr/share/distro-info/ubuntu.csv` |
| sudo 是不是 sudo-rs | `readlink -f /usr/bin/sudo` |
| 基本命令是 uutils 还是 GNU | `ls --version`、`cp --version` |
| 一个软件属于 main 还是 universe | `apt-cache policy 软件包名` |

### 方法

查看版本和支持期有几种方法：

| 方法 | 优点 | 缺点 |
|---|---|---|
| `lsb_release -a` | 输出短，一眼看到版本和代号 | 没有支持期信息 |
| `ubuntu-distro-info` | 能列出所有版本、还在支持的版本、开发中的版本 | 部分系统要先安装 `distro-info` 软件包 |
| 看 `/usr/share/distro-info/ubuntu.csv` | 每个版本的每个截止日期都有 | 要自己看懂各列 |
| 看 Ubuntu 官网「Ubuntu release cycle」页面 | 最权威，有图表 | 要联网，页面是英文 |

### 执行步骤

> 执行位置：以下命令都在 Ubuntu 的命令行里运行，提示符 `zhang@ZHANG-PC:~$`。输出是写作时（2027 年 1 月）在 Ubuntu 官方的 26.04.1 WSL 安装包（和你 `wsl --install Ubuntu-26.04` 装上的是同一个文件）里实测的，软件源已更新到写作时的状态。版本号、列出的版本会随时间和更新变化，以你电脑上的实际输出为准。

#### 第 1 步　查看版本和代号

```
zhang@ZHANG-PC:~$ lsb_release -a
```

| 部分 | 作用 |
|---|---|
| `lsb_release` | 显示发行版信息 |
| `-a` | 显示全部项目（a 是 all 的缩写） |

实测输出：

```
Distributor ID:	Ubuntu
Description:	Ubuntu 26.04.1 LTS
Release:	26.04
Codename:	resolute
```

| 行 | 含义 |
|---|---|
| `Description` | 完整版本号，含小版本 `.1` 和 `LTS` |
| `Release` | 主版本号 |
| `Codename` | 系列名 |

**看到什么算做对**：`Release` 是 `26.04`，`Codename` 是 `resolute`。

#### 第 2 步　列出还在支持期内的版本

```
zhang@ZHANG-PC:~$ ubuntu-distro-info --supported -f
```

| 部分 | 作用 |
|---|---|
| `ubuntu-distro-info` | 查询 Ubuntu 各版本信息的工具，数据随系统更新 |
| `--supported` | 只列出还在支持期内的版本（含开发中的版本） |
| `-f` | 显示完整名称（f 是 fullname 的缩写）；不加只显示系列名 |

实测输出：

```
Ubuntu 22.04 LTS "Jammy Jellyfish"
Ubuntu 24.04 LTS "Noble Numbat"
Ubuntu 26.04 LTS "Resolute Raccoon"
Ubuntu 26.10 "Stonking Stingray"
```

25.10 已经不在列表里了，它 9 个月的支持期在 2026-07-09 结束。这份版本数据是随 `distro-info` 软件包装进系统的，运行过 `sudo apt upgrade`（第 35 章）以后会更新，列表里可能多出正在开发的新版本（写作时是 27.04），这是正常的。

如果提示 `Command 'ubuntu-distro-info' not found`，说明没装 `distro-info` 软件包。先运行 `sudo apt install distro-info` 安装（第 35 章详细讲安装软件），再运行这一步。

**看到什么算做对**：列表里有 `Ubuntu 26.04 LTS "Resolute Raccoon"`。

#### 第 3 步　查看 26.04 各阶段的截止日期

```
zhang@ZHANG-PC:~$ grep -E "^version|^26.04" /usr/share/distro-info/ubuntu.csv
```

| 部分 | 作用 |
|---|---|
| `grep -E` | 在文件里找符合条件的行（第 23 章讲） |
| `"^version\|^26.04"` | 以 `version` 开头的行（表头）或以 `26.04` 开头的行 |
| `/usr/share/distro-info/ubuntu.csv` | `ubuntu-distro-info` 用的数据文件，逗号分隔 |

实测输出：

```
version,codename,series,created,release,eol,eol-server,eol-esm,eol-legacy
26.04 LTS,Resolute Raccoon,resolute,2025-10-09,2026-04-23,2031-05-29,2031-05-29,2036-04-23,2041-04-30
```

第一行是列名，第二行是 26.04 的数据，按逗号一一对应：

| 列名 | 值 | 含义 |
|---|---|---|
| version | 26.04 LTS | 版本号 |
| codename | Resolute Raccoon | 代号 |
| series | resolute | 系列名 |
| created | 2025-10-09 | 开始开发的日期 |
| release | 2026-04-23 | 正式发布的日期 |
| eol | 2031-05-29 | 标准支持结束（EOL 是 End Of Life 的缩写） |
| eol-server | 2031-05-29 | 服务器版标准支持结束 |
| eol-esm | 2036-04-23 | Ubuntu Pro 的 ESM 结束 |
| eol-legacy | 2041-04-30 | Legacy 附加结束 |

**看到什么算做对**：`eol` 一列是 `2031-05-29`。

#### 第 4 步　确认 sudo 是 sudo-rs

```
zhang@ZHANG-PC:~$ readlink -f /usr/bin/sudo
zhang@ZHANG-PC:~$ dpkg -S /usr/lib/cargo/bin/sudo
```

| 部分 | 作用 |
|---|---|
| `readlink -f` | 一个文件如果只是「指向另一个文件的快捷方式」（叫链接，第 12 章讲），显示它最终指向的真实文件 |
| `dpkg -S` | 查这个文件是哪个软件包装的（第 1 章用过） |

实测输出：

```
/usr/lib/cargo/bin/sudo
sudo-rs: /usr/lib/cargo/bin/sudo
```

`/usr/bin/sudo` 最终指向 `/usr/lib/cargo/bin/sudo`，这个文件属于 `sudo-rs` 软件包。`cargo` 是 Rust 语言的工具名，Ubuntu 把 Rust 写的命令都放在这个目录下。

**看到什么算做对**：第二行以 `sudo-rs:` 开头。

#### 第 5 步　看基本命令是 uutils 还是 GNU

```
zhang@ZHANG-PC:~$ ls --version | head -1
zhang@ZHANG-PC:~$ cp --version | head -1
zhang@ZHANG-PC:~$ gnuls --version | head -1
```

| 部分 | 作用 |
|---|---|
| `--version` | 显示命令的版本，几乎所有命令都支持 |
| `\| head -1` | 只看第一行（版本信息有好几行，第一行就够了） |
| `gnuls` | 26.04 保留的 GNU 版 `ls` |

实测输出：

```
ls (uutils coreutils) 0.8.0
cp (GNU coreutils) 9.7
ls (GNU coreutils) 9.7
```

| 命令 | 来自 |
|---|---|
| `ls` | uutils（Rust 版） |
| `cp` | GNU（26.04 暂时保留 GNU 版，因为 uutils 版还有没修好的问题） |
| `gnuls` | GNU 版 `ls`，在 uutils 版出问题时可以用它代替 |

uutils 的版本号在更新后会变大（写作时更新源里已经是 0.10.0），只要括号里是 `uutils coreutils` 就对。

**看到什么算做对**：第 1 行括号里是 `uutils coreutils`，第 2 行是 `GNU coreutils`。

#### 第 6 步　看一个软件属于 main 还是 universe

```
zhang@ZHANG-PC:~$ apt-cache policy nginx fastfetch
```

| 部分 | 作用 |
|---|---|
| `apt-cache policy` | 显示软件包有哪些版本、从哪里来 |
| `nginx fastfetch` | 要查的两个软件包：网站服务器 Nginx，和一个显示系统信息的小工具 |

实测输出：

```
nginx:
  Installed: (none)
  Candidate: 1.28.3-2ubuntu1.16
  Version table:
     1.28.3-2ubuntu1.16 500
        500 http://archive.ubuntu.com/ubuntu resolute-updates/main amd64 Packages
        500 http://security.ubuntu.com/ubuntu resolute-security/main amd64 Packages
     1.28.3-2ubuntu1 500
        500 http://archive.ubuntu.com/ubuntu resolute/main amd64 Packages
fastfetch:
  Installed: (none)
  Candidate: 2.57.1+dfsg-1ubuntu1
  Version table:
     2.57.1+dfsg-1ubuntu1 500
        500 http://archive.ubuntu.com/ubuntu resolute/universe amd64 Packages
```

| 看哪里 | 含义 |
|---|---|
| `Installed: (none)` | 还没有安装 |
| `Candidate` | 现在安装的话会装哪个版本 |
| `resolute/main` | nginx 在 **main** 里 |
| `resolute-security/main` | nginx 已经收到过安全更新（来自 security 服务器） |
| `resolute/universe` | fastfetch 在 **universe** 里，只有发布时的版本，没有 updates 和 security 的记录 |

对照 2.3 节：nginx 在免费的 5 年里有安全更新；fastfetch 没有这个保证。

**看到什么算做对**：nginx 下面能看到 `main`，fastfetch 下面能看到 `universe`。

#### 改错一处试试

把系列名少打一个字母：

```
zhang@ZHANG-PC:~$ ubuntu-distro-info --series=resolut -f
ubuntu-distro-info: unknown distribution series `resolut'
```

`unknown distribution series` 表示「不认识这个系列名」。系列名要写完整、全小写。

把 `--version` 打错：

```
zhang@ZHANG-PC:~$ ls --versoin
error: unexpected argument '--versoin' found

tip: a similar argument exists: '--version'

Usage: ls [OPTION]... [FILE]...

For more information, try '--help'.
```

这是 uutils 版 `ls` 的报错格式：`unexpected argument` 表示不认识这个参数，下面的 `tip` 提示了相近的正确写法 `--version`。GNU 版的报错写法不同，这就是 2.5 节说的「报错信息和旧教程不一样」。

---

## ⚠ 常见问题

### 问题 1：用了已经停止支持的版本，apt update 报错

**现象**：一台装了 Ubuntu 24.10 的机器，运行 `sudo apt update`，显示（实测，用 24.10 的软件源配置模拟）：

```
Ign:1 http://archive.ubuntu.com/ubuntu oracular InRelease
Ign:2 http://archive.ubuntu.com/ubuntu oracular-updates InRelease
Err:3 http://archive.ubuntu.com/ubuntu oracular Release
  404  Not Found [IP: 185.125.190.82 80]
Err:4 http://archive.ubuntu.com/ubuntu oracular-updates Release
  404  Not Found [IP: 185.125.190.82 80]
Reading package lists...
Error: The repository 'http://archive.ubuntu.com/ubuntu oracular Release' does not have a Release file.
Error: The repository 'http://archive.ubuntu.com/ubuntu oracular-updates Release' does not have a Release file.
```

**原因**：24.10（系列名 oracular）是普通版，支持期 9 个月，2025-07-10 就结束了。停止支持一段时间后，Ubuntu 会把它从正常的软件源服务器上撤下，所以访问时返回 `404 Not Found`（找不到），apt 报「没有 Release 文件」。

**处理步骤**：

1. 确认版本：`lsb_release -a`，看 `Codename`。
2. 查这个版本是否还在支持期内：`ubuntu-distro-info --supported`，列表里没有它就说明已经停止支持。
3. 正式服务器：尽快升级到还在支持期内的版本（一般是最新的 LTS）。升级前先备份，升级方法在第 79 章讲。
4. WSL 练习环境：直接安装一个新的 `Ubuntu-26.04`（第 4 章），不用在旧版本上折腾。

**怎样算处理好**：`sudo apt update` 最后没有 `Error` 行。

**怎样预防**：服务器只装 LTS 版本；在日历上记下标准支持结束的日期（26.04 是 2031-05-29），提前半年安排升级。

### 问题 2：网上资料只写代号，不知道是哪个版本

**现象**：一篇文章写「此方法适用于 jammy 和 noble」，或者软件的安装说明里有一个下拉菜单，要你选 `focal`、`jammy`、`noble`、`resolute`，不知道自己该选哪个。

**原因**：Ubuntu 的资料经常用系列名代替版本号。

**处理步骤**：

1. 查自己的系列名：`lsb_release -a` 的 `Codename` 一行，26.04 是 `resolute`。
2. 查别的系列名对应哪个版本：`ubuntu-distro-info --series=jammy -r`（`-r` 显示版本号），或者看 2.1 节的表。
3. 安装说明里没有 `resolute` 可选时，说明这个软件还没有为 26.04 提供安装包。不要选别的版本凑合，先查这个软件是否已经进了 Ubuntu 自己的软件源（`apt-cache policy 软件包名`）。

**怎样算处理好**：知道文章或安装说明对应的版本，选的是 `resolute`。

**怎样预防**：记住最近三个 LTS 的系列名：22.04 jammy、24.04 noble、26.04 resolute。

### 问题 3：某个命令的行为和旧教程不一样

**现象**：照着旧教程运行 `ls`、`cat` 等基本命令，某个参数不起作用，或者输出、报错和教程里写的不同。

**原因**：26.04 的 `ls`、`cat` 等换成了 uutils（Rust 版），它还没有做到和 GNU 版完全一致。

**处理步骤**：

1. 先确认是不是打错了：运行 `命令 --help`，看参数拼写（第 8 章讲）。
2. 确认命令来自哪里：`命令 --version | head -1`，括号里是 `uutils coreutils` 还是 `GNU coreutils`。
3. 是 uutils 版的话，换成 GNU 版试一下：在命令名前加 `gnu`，例如 `gnuls`、`gnucat`。
4. 如果 GNU 版正常、uutils 版不正常，那就是 uutils 的兼容问题，可以先用 GNU 版，或者到 Ubuntu 的问题跟踪网站 Launchpad 搜一下是否已有人报告。

**怎样算处理好**：用 GNU 版得到了教程里的结果，或者找到了 uutils 版的正确写法。

**怎样预防**：在脚本里（第 25–30 章）尽量只用常见参数；写完在 26.04 上实际跑一遍，不要只看旧教程。

### 问题 4：装了 universe 里的软件，以为会一直有安全更新

**现象**：服务器上装了一个来自 universe 的软件，过了一两年发现它有公开的安全漏洞，`sudo apt upgrade` 却一直没有更新。

**原因**：免费的标准支持只覆盖 main（2.3 节）。universe 的软件由社区维护，有没有人出补丁不确定。

**处理步骤**：

1. 确认软件来自哪里：`apt-cache policy 软件包名`，看是 `main` 还是 `universe`。
2. 如果 main 里有功能相同的软件，换成 main 里的。
3. 必须用这个软件的话，开通 Ubuntu Pro（个人最多 5 台免费），ESM 会为 universe 的软件提供安全更新。开通方法在第 35 章讲。
4. 也可以从软件的官方网站安装它提供的新版本，但之后的更新要自己负责。

**怎样算处理好**：服务器上需要长期运行的软件都来自 main，或者已经开通 Ubuntu Pro。

**怎样预防**：在服务器上装软件前，先用 `apt-cache policy` 看一眼来源。

### 问题 5：想从 22.04 直接升级到 26.04

**现象**：一台 22.04 的服务器，想一步升级到最新的 26.04，却找不到办法，或者升级工具只提示升到 24.04。

**原因**：Ubuntu 只支持升级到 **下一个 LTS**，不能跳过中间的 LTS。官方发行说明写明：22.04 要先升级到 24.04，再从 24.04 升级到 26.04。另外，24.04 要等 26.04.1 发布以后才会收到升级提示。

**处理步骤**：

1. 先备份服务器上的数据和配置。
2. 用 `sudo do-release-upgrade` 从 22.04 升到 24.04，确认服务都正常（⚠ 未实机验证，第 79 章详细讲）。
3. 再从 24.04 升到 26.04。
4. 如果服务器可以重装，也可以直接装一台新的 26.04，把网站和数据迁移过去，这样更干净。

**怎样算处理好**：`lsb_release -a` 显示 `26.04`，服务器上的服务运行正常。

**怎样预防**：每出一个新的 LTS，在旧版本的标准支持结束前升级一次，不要攒到需要跨两个版本。

---

## 🎯 动手练习

### 练习 1：读懂一个版本号

一台服务器上 `lsb_release -a` 显示：

```
Distributor ID:	Ubuntu
Description:	Ubuntu 24.04.3 LTS
Release:	24.04
Codename:	noble
```

回答：

1. 这个版本是哪一年几月发布的？`.3` 表示什么？
2. 它免费的标准支持到哪一天？（提示：在 Ubuntu 26.04 里查 `ubuntu.csv` 中以 `24.04` 开头的那一行）
3. 它的系列名在什么地方会用到？

**验收标准**：第 1 题说出年月和「第 3 个小版本，不是新的大版本」；第 2 题给出具体日期；第 3 题至少说出一个用到系列名的地方。

### 练习 2：帮公司选版本

2027 年 1 月，公司要新装一台服务器跑网站，至少用 4 年。可选的有 26.04 LTS、26.10、27.04。用 2.6 节的命令查到的信息，说明应该选哪个，为什么另外两个不合适。

**验收标准**：选 26.04 LTS，并且能用具体日期说明 26.10 和 27.04 为什么不合适。

卡住了看文末参考答案。

---

## 📌 一句话总结

服务器选 LTS：26.04 LTS 免费更新到 2031 年 5 月，但免费的只保证 main 里的软件。

## 参考资料

- [Ubuntu release cycle | Ubuntu](https://ubuntu.com/about/release-cycle)（各版本支持期、Ubuntu Pro、软件源四个部分）
- [Ubuntu 26.04 LTS release notes - Ubuntu release notes](https://documentation.ubuntu.com/release-notes/26.04/)（26.04 发行说明，含升级路径）
- [Ubuntu 26.04 LTS summary - Ubuntu release notes](https://documentation.ubuntu.com/release-notes/26.04/summary-for-lts-users/)（从 24.04 到 26.04 的全部变化）
- [Changes in Ubuntu 26.04.1 - Ubuntu release notes](https://documentation.ubuntu.com/release-notes/26.04/1/)（26.04.1 修复了什么）

## 下一章

第 3 章讲 Linux 的基本设计：为什么 Linux 说「一切皆文件」，为什么只有一棵目录树而没有 C 盘、D 盘，为什么文件名区分大小写，多个用户怎样共用一台机器。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1

1. 2024 年 4 月发布。`.3` 是第 3 个小版本：把发布以来的修复汇总后重新制作的安装镜像，它仍然是 24.04，不是新的大版本。
2. 2029-05-31。查法：

   ```
   zhang@ZHANG-PC:~$ grep -E "^version|^24.04" /usr/share/distro-info/ubuntu.csv
   version,codename,series,created,release,eol,eol-server,eol-esm,eol-legacy
   24.04 LTS,Noble Numbat,noble,2023-10-12,2024-04-25,2029-05-31,2029-05-31,2034-04-25,2039-04-28
   ```

   `eol` 一列是 `2029-05-31`（实测）。
3. 系列名 `noble` 用在软件源配置文件里（第 36 章），也常出现在网上资料和第三方软件的安装说明里，用来代表 24.04。

思路：版本号是年月，小版本只是修复汇总；截止日期不用记，查 `ubuntu.csv` 最准。

### 练习 2

选 **26.04 LTS**。

| 版本 | 标准支持结束 | 能不能用 4 年（到 2031 年 1 月） |
|---|---|---|
| 26.04 LTS | 2031-05-29 | 能 |
| 26.10 | 2027-07-15 | 不能，半年后就停止更新 |
| 27.04 | 2028-01-20，而且 2027 年 1 月还没发布 | 不能，还在开发中，发布后也只有 9 个月 |

查法：`grep -E "^version|^26" /usr/share/distro-info/ubuntu.csv`，看 `eol` 一列。刚装好的系统里 `ubuntu.csv` 可能还没有 27.04 这一行，说明它还没发布；运行过 `sudo apt upgrade` 以后才会出现（数据见 2.1 节的表和图 2-2）。

思路：正式服务器要看「标准支持结束日期」是否晚于计划使用的时间。只有 LTS 满足，普通版都只有 9 个月。
