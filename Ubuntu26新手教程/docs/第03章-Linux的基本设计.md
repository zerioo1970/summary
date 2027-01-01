# 第 3 章 Linux 的基本设计：一切皆文件、一棵目录树、多用户

> 所属部分：第一部分 认识 Linux 和 Ubuntu　·　预计用时：60 分钟（阅读 40 分钟 + 动手 20 分钟）

## 这一章学什么

刚开始用 Ubuntu，常会碰到这几件事：找不到 C 盘、D 盘；明明有这个文件，打开时却说 `No such file or directory`；想看一个文件，系统说 `Permission denied`。这些都不是故障，而是 Linux 的基本设计和你习惯的不一样。

学完这一章，你能做到：

- 说清楚「一切皆文件」是什么意思，从 `ls -l` 的第一个字符认出文件类型。
- 记住文件名的规则：区分大小写、扩展名不决定类型、点开头的是隐藏文件。
- 理解为什么 Linux 只有一棵目录树，Windows 的 C 盘在 WSL 里在哪里。
- 理解为什么普通用户打不开某些文件，`Permission denied` 是怎么来的。

本章有三个新概念：一切皆文件（文件类型）、一棵目录树和挂载点、用户和文件的属主。

## 开始之前

- 上一章你已经会了：看版本号、知道 26.04 LTS 免费支持到 2031 年 5 月、知道 26.04 的 `ls`、`cat` 换成了 uutils。
- 本章的命令要在 Ubuntu 里运行。现在还没装 Ubuntu 的话，先看懂每一步的输出，第 5 章装好后回来运行一遍。
- 本章会提前用到几个以后才详细讲的命令：`ls`（列出文件，第 11 章）、`cd`（进入目录，第 11 章）、`mkdir` 和 `touch`（建目录和文件，第 12 章）、`cat` 和 `head`（看文件内容，第 13 章）。现在只要照着输入，看懂结果就行。

---

## 3.1 一切皆文件

### 原理

**「一切皆文件」是指：Linux 把硬盘上的数据、硬件设备、内核的运行信息都做成「文件」的样子，放在目录树里，用同一套方法打开、读、写。**

![一切皆文件：普通文件和目录在硬盘上，设备文件由驱动处理，内核信息文件由内核现场生成，都可以用 cat、echo、ls -l 操作](images/ch03-01-一切皆文件.png)

*图 3-1　三种完全不同的东西，都做成了文件（示意图）*

| 看起来是文件 | 实际是什么 | 例子 |
|---|---|---|
| 普通文件、目录 | 硬盘上真实存放的数据 | `/etc/passwd`（用户列表） |
| 设备文件 | 一个硬件或一个功能 | `/dev/null`（丢弃一切写进来的内容）、`/dev/sda`（第一块磁盘，第 48 章） |
| 内核信息文件 | 硬盘上没有，读的时候由内核当场生成 | `/proc/meminfo`（内存使用情况） |

同一个 `cat` 命令去读这三种文件，内核在背后把请求交给不同的部分去处理：

![cat 读文件时，内核根据文件种类分别交给文件系统、内核自身或设备驱动](images/ch03-02-内核把读文件交给谁.png)

*图 3-2　读一个「文件」时，内核交给谁处理*

为什么这样设计？如果每样东西都有一套专门的操作方法，要学的东西就太多了。都做成文件以后，你学会 `cat`、`ls`、`>`（写入）这几样，就能查看配置、查看硬件、查看内核状态；权限规则（3.4 节）也只有一套。

### 文件类型：看 ls -l 的第一个字符

`ls -l` 会列出文件的详细信息，一行一个文件。每一列的意思见下图，本章先看第一个字符：

![ls -l 输出一行的八列：文件类型、权限、链接数、属主、属组、大小、修改时间、名字](images/ch03-03-ls-l一行怎么读.png)

*图 3-3　`ls -l` 输出的一行，每一列是什么（示意图）*

| 第一个字符 | 类型 | 例子 |
|---|---|---|
| `-` | 普通文件 | `/etc/passwd` |
| `d` | 目录（directory） | `/etc` |
| `l` | 链接（link），指向另一个文件，类似快捷方式 | `/etc/os-release` |
| `c` | 字符设备（character device），一个字一个字地读写 | `/dev/null`、`/dev/tty`（当前终端） |
| `b` | 块设备（block device），一块一块地读写，主要是磁盘 | `/dev/sda`（第 48 章） |

还有 `s`（套接字）和 `p`（管道）两种，是程序之间传数据用的，新手很少见到。

### 执行步骤

> 执行位置：Ubuntu 命令行，提示符 `zhang@ZHANG-PC:~$`。写作环境的说明：输出是在 Ubuntu 官方的 26.04.1 WSL 安装包里实测的，用户 zhang 按 WSL 首次设置的同样方法创建；显示属主的 `ls -l` 输出用 GNU 版 `ls` 实测（和 26.04 默认的 uutils 版列的内容相同）。日期、内存数字会和你的不同。

#### 第 1 步　建一个练习目录

```
zhang@ZHANG-PC:~$ mkdir ~/ch03
zhang@ZHANG-PC:~$ cd ~/ch03
zhang@ZHANG-PC:~/ch03$ pwd
/home/zhang/ch03
```

| 命令 | 作用 |
|---|---|
| `mkdir ~/ch03` | 在你的家目录（`~` 代表 `/home/zhang`）里建一个叫 ch03 的目录 |
| `cd ~/ch03` | 进入这个目录。提示符里的 `~` 变成了 `~/ch03`，表示你现在在这里 |
| `pwd` | 显示当前所在的完整位置 |

**看到什么算做对**：`pwd` 显示 `/home/zhang/ch03`（`zhang` 换成你的用户名）。

#### 第 2 步　看四种文件的类型

```
zhang@ZHANG-PC:~/ch03$ ls -l /etc/passwd /etc/os-release /dev/null /dev/tty
```

实测输出：

```
crw-rw-rw- 1 root root 1, 3 Jan  1 03:12 /dev/null
crw-rw-rw- 1 root root 5, 0 Jan  1 03:12 /dev/tty
lrwxrwxrwx 1 root root   21 Aug 24 10:33 /etc/os-release -> ../usr/lib/os-release
-rw-r--r-- 1 root root 1378 Jan  1 03:11 /etc/passwd
```

| 文件 | 第一个字符 | 说明 |
|---|---|---|
| `/dev/null` | `c` | 字符设备。大小一列显示 `1, 3`，这是设备编号，不是大小 |
| `/dev/tty` | `c` | 字符设备，代表你正在用的终端窗口 |
| `/etc/os-release` | `l` | 链接，`->` 后面是它真正指向的文件。第 1 章读的就是这个文件 |
| `/etc/passwd` | `-` | 普通文件，1378 字节 |

`ls` 按名字排序显示，所以顺序和你输入的顺序不同。

**看到什么算做对**：四行的第一个字符分别是 `c`、`c`、`l`、`-`。

#### 第 3 步　看目录的类型

```
zhang@ZHANG-PC:~/ch03$ ls -ld /etc /tmp
```

| 部分 | 作用 |
|---|---|
| `-l` | 详细信息 |
| `-d` | 显示目录本身，而不是目录里面的文件（d 是 directory 的缩写） |

实测输出：

```
drwxr-xr-x 89 root root 8192 Jan  1 03:11 /etc
drwxrwxrwt  2 root root    6 Aug 27 14:13 /tmp
```

两行都以 `d` 开头，都是目录。目录的「大小」一列不是里面文件的总大小，而是目录自己记录文件名用的空间，不同的文件系统显示的数字不同（WSL 里一般是 4096），不用管它。

**看到什么算做对**：两行都以 `d` 开头。

#### 第 4 步　读一个内核信息文件

```
zhang@ZHANG-PC:~/ch03$ head -3 /proc/meminfo
```

| 部分 | 作用 |
|---|---|
| `head -3` | 只显示文件的前 3 行 |
| `/proc/meminfo` | 内核提供的内存信息 |

实测输出（数字随机器和时刻变化）：

```
MemTotal:       32317640 kB
MemFree:        19823884 kB
MemAvailable:   30021200 kB
```

| 行 | 含义 |
|---|---|
| `MemTotal` | 内存总量，单位 kB（这台约 32 GB） |
| `MemFree` | 完全没用的内存 |
| `MemAvailable` | 程序还能用的内存（第 44 章讲两者的区别） |

再看这个文件有多大：

```
zhang@ZHANG-PC:~/ch03$ stat -c "%s %n" /proc/meminfo
0 /proc/meminfo
zhang@ZHANG-PC:~/ch03$ wc -c /proc/meminfo
1503 /proc/meminfo
```

| 命令 | 作用 | 结果 |
|---|---|---|
| `stat -c "%s %n"` | 显示文件系统记录的大小（`%s`）和文件名（`%n`） | 0 字节 |
| `wc -c` | 把内容读一遍，数一数有多少字节 | 1503 字节 |

文件系统说它是 0 字节，真读一遍却有 1503 字节。这说明 `/proc/meminfo` 不在硬盘上，内容是读的那一刻由内核生成的（图 3-2 右边那条路）。

**看到什么算做对**：`stat` 显示 `0`，`wc -c` 显示一个大于 0 的数。

#### 第 5 步　往设备文件里写东西

```
zhang@ZHANG-PC:~/ch03$ echo hello > /dev/null
zhang@ZHANG-PC:~/ch03$ cat /dev/null
zhang@ZHANG-PC:~/ch03$
```

| 部分 | 作用 |
|---|---|
| `echo hello` | 输出 hello 这几个字 |
| `> /dev/null` | 把输出写进 `/dev/null` 这个「文件」，而不是显示在屏幕上（`>` 在第 16 章讲） |
| `cat /dev/null` | 读 `/dev/null` 的内容 |

两条命令都没有任何输出。写进 `/dev/null` 的内容被它的驱动直接丢掉了，读它永远什么都读不到。以后你会经常用它来「丢掉不想看的输出」。

**看到什么算做对**：两条命令都没有输出，也没有报错。

#### 改错一处试试

把一个普通文件当成目录进入：

```
zhang@ZHANG-PC:~/ch03$ cd /etc/passwd
bash: cd: /etc/passwd: Not a directory
```

`Not a directory` 表示「这不是目录」。`cd` 只能进入类型为 `d` 的目录。遇到这个报错，用 `ls -ld 路径` 看一下第一个字符就知道它是什么了。

### 反例：什么时候「一切皆文件」不成立

- 网卡不是文件。你在 `/dev` 里找不到 `eth0` 这样的网卡文件，网卡要用 `ip` 命令管理（第 63 章）。
- `/proc` 里的文件不能当普通文件用：不要把东西复制进 `/proc`，也不要用「文件大小」判断里面有没有内容（第 4 步已经看到大小是 0）。

---

## 3.2 文件名的规则

### 原理

![Linux 文件名的三条规则：区分大小写、扩展名只是名字的一部分、以点开头的是隐藏文件](images/ch03-04-文件名的规则.png)

*图 3-4　Linux 文件名的规则（示意图）*

| 规则 | 说明 | 为什么这样设计 |
|---|---|---|
| 区分大小写 | `Report.txt`、`report.txt`、`REPORT.txt` 是三个不同的文件 | 内核把文件名当成一串字节，原样比较，不做大小写转换，简单也快 |
| 扩展名只是名字的一部分 | `.txt`、`.jpg` 不决定文件类型，也不决定用什么程序打开 | 文件是什么由内容决定；能不能运行由权限决定（第 32 章） |
| 以 `.` 开头的是隐藏文件 | `ls` 默认不显示，`ls -a` 才显示 | 配置文件大多以点开头，平时不显示，目录看起来干净 |
| 不能含 `/` | `/` 是目录分隔符 | 路径 `a/b.txt` 表示「a 目录里的 b.txt」 |
| 最长 255 字节 | 一个中文字一般占 3 字节，所以中文名最多约 85 个字 | 文件系统的限制 |

### 执行步骤

#### 第 1 步　建三个只有大小写不同的文件

```
zhang@ZHANG-PC:~/ch03$ touch Report.txt report.txt REPORT.txt
zhang@ZHANG-PC:~/ch03$ ls
REPORT.txt  Report.txt  report.txt
```

| 部分 | 作用 |
|---|---|
| `touch 文件名` | 文件不存在就建一个空文件（第 12 章讲） |

三个文件同时存在。排序时大写字母排在小写字母前面。

**看到什么算做对**：`ls` 显示三个文件。

#### 第 2 步　大小写写错会怎样

```
zhang@ZHANG-PC:~/ch03$ cat report.TXT
cat: report.TXT: No such file or directory
```

目录里有 `report.txt`，但没有 `report.TXT`，所以报「没有这个文件或目录」。

**看到什么算做对**：出现 `No such file or directory`。

#### 第 3 步　扩展名骗不了系统

```
zhang@ZHANG-PC:~/ch03$ cp /usr/bin/gnudate notes.txt
zhang@ZHANG-PC:~/ch03$ echo hello > photo.jpg
zhang@ZHANG-PC:~/ch03$ file notes.txt photo.jpg /etc/passwd
```

| 命令 | 作用 |
|---|---|
| `cp /usr/bin/gnudate notes.txt` | 把一个程序（GNU 版的 date，显示日期时间）复制一份，起名叫 notes.txt |
| `echo hello > photo.jpg` | 把 hello 这几个字写进一个叫 photo.jpg 的文件 |
| `file 文件名` | 读文件开头的内容，判断它真正是什么 |

实测输出：

```
notes.txt:   ELF 64-bit LSB pie executable, x86-64, version 1 (SYSV), dynamically linked, interpreter /lib64/ld-linux-x86-64.so.2, BuildID[sha1]=2ff5d9596f58f2bed1fb262b91801aa0e9c38ceb, for GNU/Linux 3.2.0, stripped
photo.jpg:   ASCII text
/etc/passwd: ASCII text
```

| 文件 | `file` 的判断 | 含义 |
|---|---|---|
| `notes.txt` | `ELF 64-bit LSB pie executable` | 是一个 Linux 程序（ELF 是 Linux 程序文件的格式），后面的内容新手不用看 |
| `photo.jpg` | `ASCII text` | 是纯文字，不是图片 |
| `/etc/passwd` | `ASCII text` | 纯文字，没有扩展名也不影响 |

这个叫 notes.txt 的程序还能直接运行：

```
zhang@ZHANG-PC:~/ch03$ ./notes.txt
Fri Jan  1 03:12:55 UTC 2027
```

`./` 表示「当前目录里的」。它显示了当前日期时间，说明它确实是程序。

**看到什么算做对**：`notes.txt` 被判断为 `executable`，`photo.jpg` 被判断为 `text`，`./notes.txt` 显示出日期时间。

#### 第 4 步　隐藏文件

```
zhang@ZHANG-PC:~/ch03$ touch .secret
zhang@ZHANG-PC:~/ch03$ ls
REPORT.txt  Report.txt  notes.txt  photo.jpg  report.txt
zhang@ZHANG-PC:~/ch03$ ls -a
.  ..  .secret  REPORT.txt  Report.txt  notes.txt  photo.jpg  report.txt
```

| 部分 | 作用 |
|---|---|
| `ls -a` | 显示全部文件，包括以 `.` 开头的（a 是 all 的缩写） |

`ls` 看不到 `.secret`，`ls -a` 才看得到。另外多出的 `.` 和 `..` 是每个目录都有的两个特殊名字：`.` 代表当前目录，`..` 代表上一级目录（第 11 章讲）。

再看你的家目录：

```
zhang@ZHANG-PC:~/ch03$ ls -a ~
.  ..  .bash_logout  .bashrc  .profile  ch03
```

`.bashrc`、`.profile` 这些是你的个人配置文件（第 20 章讲），平时是隐藏的。用过一段时间以后，家目录里还会陆续多出 `.cache`、`.sudo_as_admin_successful` 等隐藏文件，都是程序自动建的。

**看到什么算做对**：`ls -a` 比 `ls` 多出 `.`、`..` 和 `.secret`。

#### 改错一处试试

文件名里带 `/`：

```
zhang@ZHANG-PC:~/ch03$ touch a/b.txt
touch: cannot touch 'a/b.txt': No such file or directory
```

`touch` 把 `a/b.txt` 理解成「a 目录里的 b.txt」。当前目录下没有 a 这个目录，所以报错。`/` 永远不能出现在文件名里。

### 反例：什么时候不要依赖这些规则

- 不要用扩展名判断一个陌生文件是什么，用 `file` 看。
- 不要建只有大小写不同的文件，例如同时有 `Report.txt` 和 `report.txt`。Linux 允许，但很容易打开错；这样的文件复制到 Windows 上还会互相覆盖，因为 Windows 不区分大小写。
- 文件名尽量不用空格和中文。允许用，但输入命令时要加引号（第 15 章），写脚本时容易出错。

---

## 3.3 一棵目录树

### 原理

**Linux 只有一棵目录树，起点是根目录 `/`。所有文件都在这棵树上，不管它实际存在哪块磁盘上。**

另一块磁盘或分区要用的时候，把它「挂」到树上的某个目录下，这个目录就叫 **挂载点**（mount point）。进入挂载点，看到的就是那块磁盘里的内容。

![一棵目录树：/ 下面有 etc、home、root、usr、var、tmp、dev、proc、mnt；/mnt/c 是挂载点，Windows 的 C 盘挂在这里；/proc 的内容来自内核](images/ch03-05-一棵目录树.png)

*图 3-5　一棵目录树和挂载点（示意图）*

在 WSL 里，Ubuntu 自己的文件放在一个虚拟磁盘文件里，挂在 `/`；Windows 的 C 盘自动挂在 `/mnt/c`，D 盘挂在 `/mnt/d`。所以你在 Ubuntu 里找 C 盘，要去 `/mnt/c`。

按路径打开一个文件时，系统从 `/` 开始一段一段往下找，走到挂载点就转到另一块磁盘上继续找：

![打开 /mnt/c/Users/zhang/a.txt 的过程：从根目录开始，经过挂载点 c 转到 Windows C 盘，最后找到 C:\Users\zhang\a.txt](images/ch03-06-按路径一段一段找.png)

*图 3-6　按路径一段一段地找文件*

为什么这样设计？路径写法永远一样，程序不需要关心数据在哪块磁盘上。一个网站的文件放在 `/var/www`，哪天换到一块更大的新磁盘上，只要把新磁盘挂到 `/var/www`，网站程序一个字都不用改。

### 路径的写法

| 写法 | 例子 | 说明 |
|---|---|---|
| 目录之间用 `/` 分隔 | `/home/zhang/ch03` | 不是 `\` |
| 以 `/` 开头的是完整路径 | `/etc/passwd` | 从根目录开始写，在哪里都能用（第 11 章叫绝对路径） |
| `~` 代表你的家目录 | `~/ch03` 就是 `/home/zhang/ch03` | 少打几个字 |

### 新手最容易混的三个「根」

![三个「根」：根目录 /、root 用户、/root 目录](images/ch03-07-三个root.png)

*图 3-7　根目录、root 用户和 /root 目录（示意图）*

| 名字 | 是什么 |
|---|---|
| 根目录 `/` | 目录树的起点 |
| root 用户 | 管理员账号（3.4 节） |
| `/root` 目录 | root 用户的家目录，普通用户的家目录在 `/home` 下面 |

### 执行步骤

#### 第 1 步　看根目录下有什么

```
zhang@ZHANG-PC:~/ch03$ ls /
bin   dev  home  lib64  mnt  proc  run   snap  sys  usr
boot  etc  lib   media  opt  root  sbin  srv   tmp  var
```

这是 Ubuntu 26.04 根目录下的标准目录，`snap` 是 snap 软件包用的（第 36 章）。WSL 运行时可能还会多出 `init`、`lost+found` 等一两项（⚠ 未实机验证）。每个目录放什么，第 10 章逐个讲，现在先记住这几个：

| 目录 | 放什么 |
|---|---|
| `/etc` | 配置文件 |
| `/home` | 普通用户的家目录 |
| `/usr` | 程序和程序要用的文件 |
| `/var` | 日志、网站文件等经常变化的数据 |
| `/tmp` | 临时文件，不要在这里放要长期保存的东西 |
| `/mnt` | 临时挂载其他磁盘的地方；WSL 把 Windows 的磁盘挂在这里 |

**看到什么算做对**：能看到 `etc`、`home`、`usr`、`var`、`tmp`、`mnt` 这些目录。

#### 第 2 步　有些目录只是链接

```
zhang@ZHANG-PC:~/ch03$ ls -ld /bin /sbin /lib
lrwxrwxrwx 1 root root 7 Apr 20  2026 /bin -> usr/bin
lrwxrwxrwx 1 root root 7 Apr 20  2026 /lib -> usr/lib
lrwxrwxrwx 1 root root 8 Apr 20  2026 /sbin -> usr/sbin
```

第一个字符都是 `l`，它们是链接。`/bin` 实际指向 `/usr/bin`。早期的 Linux 把程序分放在 `/bin` 和 `/usr/bin` 两处，现在的 Ubuntu 都放在 `/usr` 下面，旧的位置留一个链接，这样老程序按旧路径也能找到。

**看到什么算做对**：三行都以 `l` 开头，`->` 后面是 `usr/...`。

#### 第 3 步　在 WSL 里看 Windows 的 C 盘

```
zhang@ZHANG-PC:~/ch03$ ls /mnt/c
```

⚠ 未实机验证（写作环境不是 WSL）。你会看到 Windows C 盘根目录下的内容，例如 `Program Files`、`Users`、`Windows` 等。如果看到 `ls: cannot access '/mnt/c': No such file or directory`，说明还没在 WSL 里（第 4–5 章先装好 WSL）。

**看到什么算做对**：能看到 `Users`、`Windows` 这些 C 盘上的文件夹。

### 反例：什么时候不要用 /mnt/c

- **不要在 `/mnt/c` 下面做本书的练习。** 微软的 WSL 文档建议：在 Linux 命令行里工作时，文件放在 Linux 自己的文件系统里（例如 `/home/zhang`），速度最快；放在 `/mnt/c` 下面，每次读写都要跨系统转一次，明显变慢。另外 C 盘不区分大小写、不支持 Linux 的权限，3.2 节和 3.4 节的练习在那里结果会不一样。
- 需要和 Windows 交换文件时，才去 `/mnt/c` 复制（第 5 章讲）。

---

## 3.4 多用户：每个文件都有主人

### 原理

Linux 一开始就是给很多人同时用一台机器设计的。所以：

- **每个用户** 有一个用户名和一个编号（UID）。root 的编号是 0，是管理员；你在 WSL 里建的第一个用户编号一般是 1000。
- **每个文件** 都有属主（owner，属于哪个用户）和属组（group，属于哪个组），就是 `ls -l` 的第 4、5 列。
- **每个运行的程序** 都以某个用户的身份运行。你输入的命令以你的身份运行。
- 程序访问文件时，**内核按程序的身份和文件的权限决定允许还是拒绝**。

![多用户：root、zhang、www-data 各自拥有自己的文件；zhang 读 root 的 /etc/shadow 时被拒绝](images/ch03-08-多用户.png)

*图 3-8　多用户：每个文件有主人，每个程序以某个用户的身份运行（示意图）*

![内核检查权限的过程：先看程序的身份，root 直接允许；不是 root 就看文件权限，允许则读到内容，不允许则 Permission denied](images/ch03-09-内核检查权限.png)

*图 3-9　内核怎样决定允许还是拒绝（简化版，第 32 章讲完整规则）*

为什么这样设计？即使服务器只有你一个人用，上面也同时运行着网站、数据库等很多程序。让每个程序用自己的账号运行（比如 Nginx 用 `www-data`），一个程序被攻破了，攻击者也只能动这个账号有权限的文件，系统文件和别的程序的数据都安全。

### 执行步骤

#### 第 1 步　看自己是谁

```
zhang@ZHANG-PC:~/ch03$ whoami
zhang
zhang@ZHANG-PC:~/ch03$ id
uid=1000(zhang) gid=1000(zhang) groups=1000(zhang),4(adm),24(cdrom),27(sudo),30(dip),46(plugdev),100(users)
```

（`id` 的输出是用 `id zhang` 实测的：写作环境里用户 zhang 按 WSL 首次设置的方法创建，登录后运行 `id` 的结果与之相同。）

| 命令 / 输出 | 含义 |
|---|---|
| `whoami` | 显示当前的用户名 |
| `id` | 显示用户编号和所属的组 |
| `uid=1000(zhang)` | 用户编号 1000，名字 zhang |
| `gid=1000(zhang)` | 主要的组，编号 1000，也叫 zhang（每个用户默认有一个同名的组） |
| `groups=...` | 属于哪些组 |

WSL 首次设置时会把你加入 `adm`、`cdrom`、`sudo`、`dip`、`plugdev` 这几个组（第 5 章）。其中最重要的是 `27(sudo)`：属于 `sudo` 组的用户可以用 `sudo` 命令以 root 身份办事（第 33 章）。

**看到什么算做对**：`whoami` 显示你的用户名，`id` 显示 `uid=1000`。

#### 第 2 步　看一个属于 root 的文件

```
zhang@ZHANG-PC:~/ch03$ ls -l /etc/shadow
-rw-r----- 1 root shadow 777 Jan  1 03:11 /etc/shadow
```

`/etc/shadow` 保存着所有用户的密码（加密过的）。第 4 列属主是 `root`，第 5 列属组是 `shadow`。权限 `rw-r-----` 的意思是：root 能读写，shadow 组能读，其他人什么都不能做（第 32 章讲怎么读权限）。你既不是 root，也不在 shadow 组里，属于「其他人」。

**看到什么算做对**：第 3、4 列分别是 `root`、`shadow`。

#### 第 3 步　试着读它

```
zhang@ZHANG-PC:~/ch03$ cat /etc/shadow
cat: /etc/shadow: Permission denied
```

`Permission denied` 表示「权限不够，拒绝访问」。这就是图 3-9 最右边那条路：你不是 root，文件权限不允许其他人读。

**看到什么算做对**：出现 `Permission denied`。这是正常现象，不是出错。

#### 第 4 步　对比 root 的家目录和你的家目录

```
zhang@ZHANG-PC:~/ch03$ ls -ld /root /home/zhang
drwxr-x--- 2 zhang zhang 57 Jan  1 03:11 /home/zhang
drwx------ 3 root  root  49 Aug 27 14:13 /root
zhang@ZHANG-PC:~/ch03$ ls /root
ls: cannot open directory '/root': Permission denied
```

| 目录 | 属主 | 权限 | 结果 |
|---|---|---|---|
| `/home/zhang` | zhang | `rwxr-x---` | 你是主人，想做什么都行；别的普通用户进不来（26.04 新建的家目录默认如此） |
| `/root` | root | `rwx------` | 只有 root 能进，你连里面有什么都看不到 |

（目录大小一列在 WSL 里一般是 4096，和上面不同，不影响。）

**看到什么算做对**：`/home/zhang` 的属主是你，`ls /root` 报 `Permission denied`。

#### 改错一处试试

进入 root 的家目录：

```
zhang@ZHANG-PC:~/ch03$ cd /root
bash: cd: /root: Permission denied
```

`ls` 看不了，`cd` 也进不去。需要以管理员身份办事时，要用 `sudo`，第 33 章讲。

### 反例：什么时候不该绕过权限

- **不要为了省事一直用 root 身份工作**，也不要每条命令都加 `sudo`。用 root 身份时内核不再替你把关，一条打错的删除命令就能删掉整个系统。
- **不要用 `chmod 777` 之类的命令把系统文件改成所有人都能读写**来「解决」 `Permission denied`。这等于把门拆了，还可能让程序拒绝工作（例如 SSH 发现密钥文件权限太宽会拒绝使用，第 71 章）。正确做法是弄清楚这个文件该由谁访问（第 32 章）。

---

## ⚠ 常见问题

### 问题 1：在 Ubuntu 里找不到 C 盘、D 盘

**现象**：想打开 Windows 上的文件，在 Ubuntu 里输入 `cd C:` 或 `cd D:\data`，报 `No such file or directory`。

**原因**：Linux 没有盘符，只有一棵目录树。WSL 把 Windows 的磁盘挂在 `/mnt` 下面：C 盘是 `/mnt/c`，D 盘是 `/mnt/d`。路径分隔符也是 `/` 而不是 `\`。

**处理步骤**：

1. 把盘符换成 `/mnt/小写盘符`，把 `\` 换成 `/`。例如 `D:\data\report.xlsx` 写成 `/mnt/d/data/report.xlsx`。
2. 路径里有空格时要加引号，例如 `cd "/mnt/c/Program Files"`（第 15 章）。
3. 用 `ls /mnt` 看有哪些盘已经挂上来了（⚠ 未实机验证）。

**怎样算处理好**：`ls /mnt/d/data` 能列出 D 盘 data 文件夹里的文件。

**怎样预防**：记住对应关系：`X:\` 就是 `/mnt/x/`。本书的练习都放在 `~` 下面，只有和 Windows 交换文件时才去 `/mnt`。

### 问题 2：文件明明在，却说 No such file or directory

**现象**：`ls` 能看到 `report.txt`，运行 `cat Report.txt` 或 `cat report.TXT` 却报 `No such file or directory`（3.2 节第 2 步）。

**原因**：Linux 区分大小写。名字差一个大小写，就是另一个文件。

**处理步骤**：

1. 用 `ls` 看文件名的准确写法，包括大小写和扩展名。
2. 输入文件名时多用 Tab 键自动补全（第 9 章），让系统帮你补上准确的名字。

**怎样算处理好**：用准确的文件名，命令能正常读到文件。

**怎样预防**：自己建文件和目录时统一用小写字母，输入文件名时养成按 Tab 补全的习惯。

### 问题 3：以为改个扩展名就能改变文件类型

**现象**：把 `photo.jpg` 改名成 `photo.png`，或者收到一个 `readme.txt` 想用文本方式打开，结果内容不对、程序报格式错误。

**原因**：扩展名只是名字的一部分，改名字不会改变内容。文件是什么由内容决定。

**处理步骤**：

1. 用 `file 文件名` 查看真实类型（3.2 节第 3 步）。
2. 要转换格式，需要用相应的转换工具，而不是改名。
3. 收到来历不明、扩展名和 `file` 判断不一致的文件，不要运行它。

**怎样算处理好**：清楚这个文件的真实类型，按真实类型处理。

**怎样预防**：拿到陌生文件先 `file` 一下。

### 问题 4：网上教程说改家目录里的 .bashrc，ls 却看不到这个文件

**现象**：教程让你修改 `~/.bashrc`，运行 `ls ~` 只看到几个目录，没有 `.bashrc`，以为文件不存在，于是新建了一个空的 `.bashrc`，结果原来的配置都没了。

**原因**：以 `.` 开头的是隐藏文件，`ls` 默认不显示。

**处理步骤**：

1. 用 `ls -a ~` 查看，确认 `.bashrc` 已经存在（3.2 节第 4 步）。
2. 修改前先备份：`cp ~/.bashrc ~/.bashrc.bak`（第 12 章）。
3. 如果已经不小心清空了，可以从模板恢复：`cp /etc/skel/.bashrc ~/.bashrc`。`/etc/skel` 里放的是新用户家目录的初始文件。

**怎样算处理好**：`ls -a ~` 能看到 `.bashrc`，内容不是空的（`wc -l ~/.bashrc` 显示一百多行）。

**怎样预防**：找配置文件时用 `ls -a`；改任何配置文件前先备份。

### 问题 5：打开文件或进入目录时提示 Permission denied

**现象**：`cat /etc/shadow`、`ls /root`、`cd /root` 等命令报 `Permission denied`（3.4 节）。

**原因**：文件或目录的属主不是你，它的权限不允许其他人访问。这是 Linux 在保护系统文件，不是故障。

**处理步骤**：

1. 用 `ls -l 文件` 或 `ls -ld 目录` 看属主和权限，确认是不是属于 root 或别的用户。
2. 想一想：这件事真的需要做吗？只是好奇看一眼系统文件的话，不需要。
3. 确实需要以管理员身份做（例如改系统配置），在命令前加 `sudo`（第 33 章讲）。
4. 如果是你自己的文件却报这个错，说明文件的权限被改过，第 32 章讲怎么改回来。

**怎样算处理好**：清楚为什么被拒绝；该用 `sudo` 的用了 `sudo`，不该访问的不再访问。

**怎样预防**：自己的文件放在 `~` 下面；不要随便修改系统文件的属主和权限。

### 问题 6：在 /mnt/c 下面操作很慢，或者结果和教程不一样

**现象**：把练习文件放在 `/mnt/c/Users/zhang/Desktop` 下面，`ls`、`cp` 明显比在 `~` 下慢；`touch Report.txt report.txt` 后只有一个文件；改权限不起作用。

**原因**：`/mnt/c` 是 Windows 的 C 盘，每次访问都要跨系统转一次，所以慢；C 盘的文件系统默认不区分大小写，也不支持 Linux 的权限。

**处理步骤**：

1. 把练习目录建在家目录下：`mkdir ~/ch03`。
2. 需要把文件给 Windows 用时，再复制过去，例如 `cp ~/ch03/report.txt /mnt/c/Users/你的Windows用户名/Desktop/`。
3. 想从 Windows 访问 Ubuntu 里的文件，在文件资源管理器的地址栏输入 `\\wsl$`（第 5 章讲，⚠ 未实机验证）。

**怎样算处理好**：练习文件都在 `~` 下面，命令的结果和本书一致。

**怎样预防**：在 Linux 里工作就把文件放在 Linux 里，在 Windows 里工作就把文件放在 Windows 里。

---

## 🎯 动手练习

### 练习 1：读懂 ls -l

下面是写作环境里实测的一段 `ls -l` 输出：

```
crw-rw-rw- 1 root root 1, 3 Jan  1 03:12 /dev/null
lrwxrwxrwx 1 root root    7 Apr 20  2026 /bin -> usr/bin
-rw-r----- 1 root shadow 777 Jan  1 03:11 /etc/shadow
drwxr-x--- 2 zhang zhang  57 Jan  1 03:11 /home/zhang
```

回答：

1. 四个文件分别是什么类型？
2. 哪个文件属于 zhang？
3. `/bin` 实际指向哪里？
4. zhang 运行 `cat /etc/shadow` 会看到什么？为什么？

**验收标准**：四个问题都答对，第 4 题能说出是因为文件属于 root、权限不允许其他人读。

### 练习 2：在 ~/ch03 里验证三条文件名规则

在 `~/ch03` 目录里：

1. 建两个文件 `Data.csv` 和 `data.csv`，证明它们是两个文件。
2. 建一个隐藏文件 `.note`，证明 `ls` 看不到它而 `ls -a` 能看到。
3. 用 `file` 证明 `photo.jpg`（3.2 节第 3 步建的）不是图片。

**验收标准**：`ls` 同时显示 `Data.csv` 和 `data.csv`；`ls` 不显示 `.note`，`ls -a` 显示；`file photo.jpg` 显示 `ASCII text`。

卡住了看文末参考答案。

---

## 📌 一句话总结

Linux 里什么都是文件，都挂在以 / 开头的一棵树上，每个文件都有主人，内核按主人和权限放行。

## 参考资料

- [Working across file systems | Microsoft Learn](https://learn.microsoft.com/en-us/windows/wsl/filesystems)（WSL 官方文档：Linux 文件放在 Linux 文件系统里更快，Windows 的 C 盘在 /mnt/c）

## 下一章

第 4 章讲 WSL 的原理：为什么在 Windows 上能运行一个完整的 Ubuntu，它的内核和虚拟磁盘在哪里，然后一步步装好 Ubuntu 26.04。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1

1. 看第一个字符：`/dev/null` 是 `c` 字符设备；`/bin` 是 `l` 链接；`/etc/shadow` 是 `-` 普通文件；`/home/zhang` 是 `d` 目录。
2. `/home/zhang`，第 3、4 列是 `zhang zhang`。
3. 指向 `usr/bin`，也就是 `/usr/bin`。
4. 看到 `cat: /etc/shadow: Permission denied`。文件属于 root（属组 shadow），权限 `rw-r-----` 最后三位是 `---`，其他人什么都不能做；zhang 既不是 root 也不在 shadow 组里。

思路：先看第一个字符判断类型，再看第 3、4 列判断主人。

### 练习 2

```
zhang@ZHANG-PC:~$ cd ~/ch03
zhang@ZHANG-PC:~/ch03$ touch Data.csv data.csv
zhang@ZHANG-PC:~/ch03$ touch .note
zhang@ZHANG-PC:~/ch03$ ls
Data.csv  REPORT.txt  Report.txt  data.csv  notes.txt  photo.jpg  report.txt
zhang@ZHANG-PC:~/ch03$ ls -a
.   .note    Data.csv    Report.txt  notes.txt  report.txt
..  .secret  REPORT.txt  data.csv    photo.jpg
zhang@ZHANG-PC:~/ch03$ file photo.jpg
photo.jpg: ASCII text
```

（实测输出。文件多了，一行放不下时 `ls` 会自动分成几行几列显示，这是正常的。）

思路：`Data.csv` 和 `data.csv` 同时出现在 `ls` 里，说明大小写不同就是两个文件；`.note` 只在 `ls -a` 里出现；`file` 按内容判断，内容是 hello 这几个字，所以是 `ASCII text`。

本章建的 `~/ch03` 目录第 4–5 章不会用到，可以留着，也可以在学完第 12 章以后删掉。
