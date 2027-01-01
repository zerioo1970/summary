# 第 7 章 终端和 Shell：提示符和命令的格式

> 所属部分：第三部分 Shell 基础　·　预计用时：50 分钟（阅读 30 分钟 + 动手 20 分钟）

## 这一章学什么

从这一章开始，你每天都会在那个黑色窗口里输入命令。新手常遇到这些情况：照着网上的命令输入却报 `command not found`；按了回车窗口没反应，只出现一个 `>`；分不清 `-l`、`--all`、`-n 2` 这些东西是什么。原因都在于还不清楚「一条命令是怎样被读懂和运行的」。

学完这一章，你能做到：

- 说清楚终端、Shell（bash）、命令三者各管什么。
- 看懂提示符 `zhang@ZHANG-PC:~$` 的每一部分，分清 `$` 和 `#`。
- 把任意一条命令拆成命令名、选项、参数，认出选项的各种写法。
- 命令没反应时，判断是在等你输入还是在运行，并用 Ctrl+C 停下来。

本章有三个新概念：终端和 Shell、提示符、命令的格式（命令名 + 选项 + 参数）。

## 开始之前

- 第 4–6 章你已经装好 Ubuntu 26.04，会从开始菜单打开它，并做了一份干净的备份。
- 本章的所有命令都在 Ubuntu 里运行，只读不改，不会弄坏任何东西。

> 实测说明：本章的输出都是在 Ubuntu 官方 26.04.1 WSL 安装包里，以用户 zhang 打开一个真正的交互式 bash（和你打开 Ubuntu 时一样的登录 Shell）实测的。显示属主的 `ls -l` 用 GNU 版 `ls` 实测，列的内容和 26.04 默认的 uutils 版相同。Windows 终端窗口本身的操作无法实测，标注了「⚠ 未实机验证」。

---

## 7.1 终端、Shell 和命令

### 原理

你看到的那个黑色窗口，背后其实是三个程序在配合：

![终端、Shell、命令三个程序的分工：终端负责显示和键盘，Shell 负责读懂一行并运行程序，命令负责干活](images/ch07-01-终端Shell命令的分工.png)

*图 7-1　终端、Shell、命令的分工（示意图）*

| 程序 | 本书里是哪个 | 负责什么 | 不负责什么 |
|---|---|---|---|
| **终端**（terminal） | Windows 终端（Windows Terminal） | 显示文字，把你按的键传给 Shell；字体、颜色、复制粘贴 | 不懂任何命令 |
| **Shell** | bash | 显示提示符，读你输入的一行，拆开、找到对应的程序并运行，等它结束后再显示提示符 | 不自己列文件、读文件 |
| **命令** | `ls`、`head`、`cat`…… | 真正干活，把结果输出给终端显示 | 不管提示符，运行完就结束 |

**Shell（壳）是一个专门「读命令、运行命令」的程序。它像一层外壳包在系统外面，你通过它来使用系统。** Ubuntu 默认的 Shell 叫 **bash**（Bourne Again SHell）。还有别的 Shell，比如 zsh、dash，本书只用 bash。

为什么要分成三个程序？分开以后可以随意搭配：同一个 bash 可以在 Windows 终端里用，也可以在 SSH 远程连接里用（第 71 章）；同一个 Windows 终端里，也可以开 PowerShell 和 Ubuntu 两个标签页。

### 按下回车以后发生了什么

![按下回车后：终端把这一行交给 bash，bash 按空格拆成几段，找到第一段对应的程序并运行，程序输出结果后结束，bash 再显示提示符](images/ch07-02-按下回车以后.png)

*图 7-2　按下回车以后，一条命令是怎样运行的*

记住图里的第三步：**bash 是按空格把一行拆开的，拆出来的第一段就是要运行的程序名。** 本章后面的大部分问题，都和这一步有关。

### 执行步骤

> 执行位置：Ubuntu 命令行，提示符 `zhang@ZHANG-PC:~$`。

#### 第 1 步　确认用的是 bash

```
zhang@ZHANG-PC:~$ echo $SHELL
/bin/bash
zhang@ZHANG-PC:~$ ps -p $$
    PID TTY          TIME CMD
     21 pts/0    00:00:00 bash
```

| 命令 | 作用 | 结果的意思 |
|---|---|---|
| `echo $SHELL` | 显示你的默认 Shell（`$SHELL` 是一个变量，第 19 章讲） | `/bin/bash`：默认 Shell 是 bash |
| `ps -p $$` | 显示当前这个 Shell 进程的信息（`$$` 代表当前 Shell 的进程编号，`ps` 在第 38 章讲） | `CMD` 一列是 `bash`：正在和你对话的就是 bash |

`PID` 是进程编号，每次打开都不一样，你看到的数字和上面不同是正常的。

**看到什么算做对**：第一条输出 `/bin/bash`，第二条 `CMD` 一列是 `bash`。

#### 第 2 步　看 bash 的版本

```
zhang@ZHANG-PC:~$ bash --version
GNU bash, version 5.3.9(1)-release (x86_64-pc-linux-gnu)
Copyright (C) 2025 Free Software Foundation, Inc.
License GPLv3+: GNU GPL version 3 or later <http://gnu.org/licenses/gpl.html>

This is free software; you are free to change and redistribute it.
There is NO WARRANTY, to the extent permitted by law.
```

第一行就是版本：bash 5.3.9。第三行的 GPLv3+ 是它的许可证（第 1 章 1.5 节）。

**看到什么算做对**：第一行以 `GNU bash, version 5.3` 开头。

#### 第 3 步　看系统里有哪些 Shell

```
zhang@ZHANG-PC:~$ cat /etc/shells
# /etc/shells: valid login shells
/bin/sh
/usr/bin/sh
/bin/bash
/usr/bin/bash
/bin/rbash
/usr/bin/rbash
/usr/bin/dash
/usr/bin/screen
/usr/bin/tmux
```

`/etc/shells` 列出了这台机器上可以用来登录的 Shell。同一个程序出现两次（`/bin/bash` 和 `/usr/bin/bash`），是因为 `/bin` 就是指向 `/usr/bin` 的链接（第 3 章 3.3 节）。`sh` 实际是 dash，一个更小、更快的 Shell，系统脚本常用它；你平时用的是 bash。

**看到什么算做对**：列表里有 `/bin/bash`。

---

## 7.2 提示符

### 原理

**提示符（prompt）是 bash 在等你输入时显示的一段文字，它同时告诉你三件事：你是谁、在哪台机器上、在哪个目录里。**

![提示符的每一部分：用户名 zhang、主机名 ZHANG-PC、当前目录 ~/ch03、结尾符号 $ 或 #](images/ch07-03-提示符各部分.png)

*图 7-3　提示符的每一部分（示意图）*

| 部分 | 例子 | 说明 |
|---|---|---|
| 用户名 | `zhang` | 以 root 身份时显示 `root`（第 5 章 5.3 节第 5 步） |
| `@` 后面的主机名 | `ZHANG-PC` | WSL 里默认是 Windows 的计算机名 |
| `:` 后面的当前目录 | `~`、`/etc`、`~/ch03` | `~` 代表家目录 `/home/zhang` |
| 结尾符号 | `$` 或 `#` | `$` 普通用户，`#` root |

**只要看到提示符，就说明上一条命令已经结束，bash 在等你输入下一条。** 没看到提示符，说明上一条还没结束（7.4 节）。

### 执行步骤

#### 第 1 步　换个目录，看提示符的变化

```
zhang@ZHANG-PC:~$ cd /etc
zhang@ZHANG-PC:/etc$ cd /usr/share
zhang@ZHANG-PC:/usr/share$ cd ~
zhang@ZHANG-PC:~$
```

`cd` 用来换目录（第 11 章详细讲）。每换一次，提示符里 `:` 后面的部分就跟着变。

**看到什么算做对**：提示符依次显示 `/etc`、`/usr/share`、`~`。

#### 第 2 步　看提示符是怎么设置的

```
zhang@ZHANG-PC:~$ echo $PS1
\[\e]0;\u@\h: \w\a\]${debian_chroot:+($debian_chroot)}\[\033[01;32m\]\u@\h\[\033[00m\]:\[\033[01;34m\]\w\[\033[00m\]\$
```

提示符的样子由变量 `PS1` 决定，定义在你的 `~/.bashrc` 里。看起来很乱，只需要认出其中几个：

| 片段 | 显示成 |
|---|---|
| `\u` | 用户名 |
| `\h` | 主机名 |
| `\w` | 当前目录（家目录显示为 `~`） |
| `\$` | 普通用户显示 `$`，root 显示 `#` |
| `\033[01;32m`、`\033[01;34m` | 让后面的字变成绿色、蓝色 |

现在不要改它，第 20 章讲 `.bashrc` 时再说怎样修改。

**看到什么算做对**：输出里能找到 `\u@\h`、`\w`、`\$`。

### 反例：复制网上的命令时不要带上提示符

网上的教程常常把提示符和命令写在一起，例如 `$ ls -l` 或 `zhang@server:~$ ls -l`。**提示符只是显示给人看的，不是命令的一部分。** 连 `$` 一起复制进来，bash 会把 `$` 当成命令名（实测）：

```
zhang@ZHANG-PC:~$ $ ls
$: command not found
```

只复制 `$` 或 `#` 后面的部分。

---

## 7.3 命令的格式：命令名、选项、参数

### 原理

**几乎所有命令都按这个格式写：`命令名 选项 参数`，各部分之间用空格隔开。**

![一条命令的组成：head 是命令名，-n 2 是选项和它的值，/etc/os-release 是参数](images/ch07-04-一条命令的组成.png)

*图 7-4　一条命令的组成（示意图）*

| 部分 | 是什么 | 例子 | 规则 |
|---|---|---|---|
| 命令名 | 要运行哪个程序 | `head` | 写在最前面，区分大小写 |
| 选项（option） | 调整命令的做法，以 `-` 或 `--` 开头 | `-n 2`：只显示 2 行 | 可以有零个或多个；有的选项要跟一个值 |
| 参数（argument） | 命令要处理的对象 | `/etc/os-release` | 可以有零个或多个，通常是文件或目录 |

为什么这样设计？一个命令往往有很多种用法，用选项来选择做法，用参数来指定对象，一个 `ls` 就能满足各种需要，不用为每种用法单独做一个命令。

选项有好几种写法：

![选项的几种写法：短选项、长选项、多个短选项分开或合在一起、选项带值的三种写法](images/ch07-05-选项的几种写法.png)

*图 7-5　选项的几种写法（示意图）*

### 执行步骤

#### 第 1 步　只有命令名

```
zhang@ZHANG-PC:~$ ls /etc/skel
zhang@ZHANG-PC:~$
```

这里 `ls` 是命令名，`/etc/skel` 是参数（列出哪个目录）。什么都没显示，不是出错：`/etc/skel` 里只有隐藏文件（第 3 章常见问题 4 讲过，它放的是新用户家目录的初始文件），`ls` 默认不显示隐藏文件。

**看到什么算做对**：没有输出，直接回到提示符，也没有报错。

#### 第 2 步　加一个选项

```
zhang@ZHANG-PC:~$ ls -a /etc/skel
.  ..  .bash_logout  .bashrc  .profile
```

加上 `-a`（all，全部）以后，隐藏文件都显示出来了。同一个命令、同一个参数，选项不同，结果就不同。

**看到什么算做对**：显示出 `.bash_logout`、`.bashrc`、`.profile`。

#### 第 3 步　长选项和短选项

```
zhang@ZHANG-PC:~$ ls --all /etc/skel
.  ..  .bash_logout  .bashrc  .profile
```

`--all` 是 `-a` 的长写法，结果完全一样。短选项输入快，长选项好懂。

**看到什么算做对**：结果和第 2 步相同。

#### 第 4 步　多个选项合在一起

```
zhang@ZHANG-PC:~$ ls -la /etc/skel
total 24
drwxr-xr-x  2 root root   57 Aug 27 14:10 .
drwxr-xr-x 89 root root 8192 Jan  1 03:11 ..
-rw-r--r--  1 root root  220 Feb 13  2026 .bash_logout
-rw-r--r--  1 root root 3771 Feb 13  2026 .bashrc
-rw-r--r--  1 root root  807 Feb 13  2026 .profile
```

`-la` 就是 `-l`（详细信息，第 3 章图 3-3）加 `-a`（全部）。写成 `-l -a`、`-al` 结果都一样（实测）。第一行 `total 24` 是这些文件一共占了多少磁盘空间（单位 KB），新手可以先不管。目录那两行的大小在你的电脑上会不同（第 3 章 3.1 节第 3 步）。

**看到什么算做对**：每个文件一行，包括 `.` 和 `..`。

#### 第 5 步　选项带值

```
zhang@ZHANG-PC:~$ head -n 2 /etc/os-release
PRETTY_NAME="Ubuntu 26.04.1 LTS"
NAME="Ubuntu"
zhang@ZHANG-PC:~$ head -n2 /etc/os-release
PRETTY_NAME="Ubuntu 26.04.1 LTS"
NAME="Ubuntu"
zhang@ZHANG-PC:~$ head --lines=2 /etc/os-release
PRETTY_NAME="Ubuntu 26.04.1 LTS"
NAME="Ubuntu"
```

| 部分 | 说明 |
|---|---|
| `head` | 显示文件的开头几行（第 13 章） |
| `-n 2` | `-n` 表示「显示几行」，它后面的 `2` 是这个选项的值，不是参数 |
| `-n2`、`--lines=2` | 同一个意思的另外两种写法 |
| `/etc/os-release` | 参数：显示哪个文件 |

**看到什么算做对**：三种写法都只显示 2 行。

#### 第 6 步　空格的作用

```
zhang@ZHANG-PC:~$ echo hello world
hello world
zhang@ZHANG-PC:~$ echo hello      world
hello world
```

`echo` 把它的参数原样显示出来。第二条中间打了好几个空格，输出却只有一个：bash 按空格拆分时，连续的空格当作一个分隔符，拆出来的还是 `hello` 和 `world` 两个参数，`echo` 再用一个空格把它们连起来。想保留多个空格要加引号（第 15 章）。

**看到什么算做对**：两条命令的输出相同。

#### 改错几处试试

命令名大小写不对（实测）：

```
zhang@ZHANG-PC:~$ LS
LS: command not found
```

Linux 区分大小写，`LS` 和 `ls` 是两个名字，没有叫 `LS` 的程序。

命令名和选项之间忘了空格（实测）：

```
zhang@ZHANG-PC:~$ ls-l
ls-l: command not found
```

bash 按空格拆分，`ls-l` 是一整段，被当成了命令名。

选项忘了写横线（实测）：

```
zhang@ZHANG-PC:~$ ls l
ls: cannot access 'l': No such file or directory
```

没有横线的 `l` 被当成了参数，`ls` 去找一个叫 `l` 的文件，找不到。

用了不存在的选项（实测）：

```
zhang@ZHANG-PC:~$ ls -z
error: unexpected argument '-z' found

  tip: to pass '-z' as a value, use '-- -z'

Usage: ls [OPTION]... [FILE]...

For more information, try '--help'.
```

`unexpected argument '-z'` 表示 `ls` 没有 `-z` 这个选项。下面的 `tip` 是说：如果你真的要处理一个名叫 `-z` 的文件，要写成 `ls -- -z`（`--` 表示「后面的都是参数，不是选项」）。新手遇到这种提示，多半是选项打错了，按最后一行的提示用 `ls --help` 查正确写法（第 8 章）。

### 反例：选项的写法不是处处通用

- **不是每个短选项都有长写法**，也不是每个命令都能把短选项合起来写。拿不准时用 `命令 --help` 查（第 8 章）。
- **同一个字母在不同命令里意思不同。** `ls -l` 是「详细信息」，`wc -l` 是「数行数」（第 21 章）。不要凭字母猜。
- **少数老命令的选项不带横线**，例如第 79 章的 `tar xf 文件`、第 38 章的 `ps aux`。这是历史遗留的写法，遇到时照着教程写就行。

---

## 7.4 命令没反应时

### 原理

按回车以后提示符没回来，只有两种可能：

![命令没反应时的判断：这一行开头是 > 说明引号没配对，按 Ctrl+C 取消；不是 > 说明命令还在运行，等它或按 Ctrl+C 停下](images/ch07-06-命令没反应时.png)

*图 7-6　按了回车、提示符没回来时怎么判断*

| 现象 | 原因 | 怎么办 |
|---|---|---|
| 新的一行以 `>` 开头 | 引号、括号没有配对，bash 以为你的命令还没输完，用 `>`（续行提示符，变量 `PS2`）等你继续输入 | 按 **Ctrl+C** 取消，检查引号后重新输入 |
| 什么都不显示，光标在下一行 | 命令还在运行（有的命令本来就要运行很久，有的会一直运行直到你让它停） | 等它运行完；不想等就按 **Ctrl+C** |

**Ctrl+C 的意思是「停止当前正在运行的命令」**（第 41 章讲它的原理：发送一个中断信号）。它是命令行里最常用的「急停按钮」。注意：在 Ubuntu 里 Ctrl+C **不是复制**。

### 执行步骤

#### 第 1 步　引号没配对

```
zhang@ZHANG-PC:~$ echo "hello
>
```

少了后面的双引号，bash 显示 `>` 等你继续。这时如果补上后半部分并回车，命令就完整了（实测）：

```
zhang@ZHANG-PC:~$ echo "hello
> world"
hello
world
```

如果是不小心漏了引号，不想继续，按 **Ctrl+C**（实测）：

```
zhang@ZHANG-PC:~$ echo "hello
> ^C

zhang@ZHANG-PC:~$
```

屏幕上显示 `^C`，表示你按了 Ctrl+C，然后提示符回来了。

**看到什么算做对**：按 Ctrl+C 后回到 `zhang@ZHANG-PC:~$`。

#### 第 2 步　停止一个正在运行的命令

```
zhang@ZHANG-PC:~$ sleep 30
```

`sleep 30` 的意思是「等 30 秒」，这 30 秒里什么都不显示，提示符也不回来。等一两秒，按 **Ctrl+C**（实测）：

```
zhang@ZHANG-PC:~$ sleep 30
^C

zhang@ZHANG-PC:~$
```

**看到什么算做对**：不用等满 30 秒，按 Ctrl+C 后提示符马上回来。

### 在 Windows 终端里复制和粘贴

既然 Ctrl+C 用来停止命令，复制粘贴要换别的按键（⚠ 未实机验证，按 Windows 终端的默认快捷键）：

| 操作 | 按键 |
|---|---|
| 复制 | 用鼠标选中文字，按 **Ctrl+Shift+C** |
| 粘贴 | **Ctrl+Shift+V**，或者 **Ctrl+V** |
| 清屏 | **Ctrl+L**，或者输入 `clear`（第 9 章） |

粘贴网上的命令之前，先看一眼有没有带提示符（7.2 节的反例）、有没有中文标点（常见问题 4）。

---

## ⚠ 常见问题

### 问题 1：照着教程输入命令，提示 command not found

**现象**：输入命令后显示 `xxx: command not found`，例如 `LS: command not found`、`ls-l: command not found`、`$: command not found`（7.2、7.3 节实测）。

**原因**：bash 把这一行的第一段当成命令名，没找到叫这个名字的程序。常见的是四种情况：大小写写错；命令名和选项之间少了空格；把提示符 `$` 也复制进来了；这个软件根本没装，或者是别的发行版的命令（第 1 章常见问题 1）。

**处理步骤**：

1. 看报错里冒号前面的那一段，就是 bash 当成命令名的东西。
2. 它是大写的，改成小写。
3. 它里面连着选项（如 `ls-l`），在命令名后面加空格。
4. 它是 `$` 或 `#`，去掉提示符，只输入后面的部分。
5. 名字确实没错，看报错下面有没有 `Command 'xxx' not found, but can be installed with:` 之类的提示，说明要先装软件（第 35 章）。
6. 注意：大小写写错时，提示也可能是 `Command 'Echo' not found, did you mean:` 后面列出几个软件包（练习 2 实测）。这是 Ubuntu 在猜你想输入什么，先检查大小写，不要急着照提示装软件。

**怎样算处理好**：命令正常运行，不再报 `command not found`。

**怎样预防**：复制命令时只复制提示符后面的部分；自己输入时注意大小写和空格。

### 问题 2：按了回车，出现一个 > 就停住了

**现象**：输入命令按回车后，下一行开头是 `>`，再按回车还是 `>`，提示符一直不回来。

**原因**：命令里有没配对的引号或括号，bash 以为命令还没输完，在等后半部分（7.4 节第 1 步）。

**处理步骤**：

1. 按 **Ctrl+C**，回到提示符。
2. 检查刚才的命令，引号 `"`、`'` 和括号是否都成对。
3. 改好后重新输入。

**怎样算处理好**：重新输入后命令正常运行，提示符回来。

**怎样预防**：输入带引号的命令时，先把一对引号打出来，再把光标移到中间输入内容。

### 问题 3：命令一直运行，停不下来

**现象**：运行了一条命令，半天没结束，也不显示提示符。

**原因**：有的命令本来就会一直运行，直到你让它停下，例如 `sleep`、以后要学的 `ping`（第 64 章）、`tail -f`（第 13 章）、`top`（第 39 章）。也可能是命令在等你从键盘输入内容，例如只输入了 `cat` 而没有写文件名。

**处理步骤**：

1. 按 **Ctrl+C**。
2. 少数全屏程序不认 Ctrl+C，看屏幕最下面或最上面的提示：`top` 按 `q`，`less` 按 `q`（第 13 章），nano 按 Ctrl+X（第 6 章）。
3. 都不行的话，关掉这个 Ubuntu 窗口，重新打开。

**怎样算处理好**：提示符回来了。

**怎样预防**：运行不熟悉的命令前，先用 `--help`（第 8 章）看看它是做什么的、会不会一直运行。

### 问题 4：从网页或聊天软件复制的命令，看起来一样却报错

**现象**：粘贴进来的命令和教程里的看起来一模一样，却报错，例如（实测，中间是一个全角空格）：

```
zhang@ZHANG-PC:~$ ls　-l
ls　-l: command not found
```

或者引号显示成了 `“ ”`，结果不对。

**原因**：网页、Word、聊天软件常把普通的半角空格换成全角空格，把英文引号 `"` 换成中文引号 `“”`，把两个横线 `--` 换成一个长横线 `—`。bash 只认半角的空格、引号和横线，全角空格不算分隔符，所以 `ls　-l` 整段被当成了命令名。

**处理步骤**：

1. 看报错里冒号前面的部分，如果比你预期的长（包含了选项），就是空格有问题。
2. 把命令里的空格、引号、横线全部删掉，用英文输入法重新输入。
3. 或者先把命令粘贴到记事本里，切换成英文输入法重新输入这些符号，再复制到终端。

**怎样算处理好**：重新输入后命令正常运行。

**怎样预防**：在终端里输入命令时一直用英文输入法；从不可靠的地方复制命令后，先检查一遍符号。

### 问题 5：在 Ubuntu 里按 Ctrl+C 想复制，结果命令被停掉了

**现象**：选中了一段输出想复制，按了 Ctrl+C，结果正在运行的命令被中止了，或者屏幕上出现 `^C`。

**原因**：在 Shell 里 Ctrl+C 的意思是「停止当前命令」，不是复制。

**处理步骤**：

1. 被停掉的命令重新运行一次。
2. 复制改用 **Ctrl+Shift+C**（⚠ 未实机验证，Windows 终端默认快捷键）。

**怎样算处理好**：能复制终端里的文字，又不会停掉命令。

**怎样预防**：记住 Ubuntu 里的两个组合：Ctrl+C 停止，Ctrl+Shift+C 复制。

---

## 🎯 动手练习

### 练习 1：拆命令

把下面每条命令拆成「命令名、选项（和它的值）、参数」三部分，写在一张表里，然后实际运行一下看结果：

1. `ls -l /etc/os-release`
2. `head -n 3 /etc/passwd`
3. `echo Ubuntu 26.04`
4. `ls -a -l /etc/skel`

**验收标准**：四条命令都拆对，特别是第 2 条要分清 `3` 是选项的值、`/etc/passwd` 是参数；第 3 条要说出 `Ubuntu` 和 `26.04` 是两个参数。

### 练习 2：找出错误并改正

下面每条命令都有错，先在 Ubuntu 里运行看报错，再说出错在哪里、怎么改：

1. `Echo hello`
2. `ls-a /etc/skel`
3. `head n 2 /etc/os-release`
4. `echo "hello`（运行后怎样回到提示符？）

**验收标准**：每条都能说出原因，改正后运行成功；第 4 题用 Ctrl+C 回到了提示符。

卡住了看文末参考答案。

---

## 📌 一句话总结

终端只管显示，bash 按空格拆开一行再运行程序；命令 = 命令名 + 选项 + 参数，看到提示符才能输下一条。

## 参考资料

- [GNU Bash Reference Manual](https://www.gnu.org/software/bash/manual/bash.html)（bash 官方手册：Shell 怎样读取和拆分命令、PS1 和 PS2）

## 下一章

第 8 章讲怎样自己查帮助：`--help`、`man`、`apropos`、`type`，以后遇到不认识的命令和选项，不用上网也能查到用法。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1

| 命令 | 命令名 | 选项（和它的值） | 参数 |
|---|---|---|---|
| `ls -l /etc/os-release` | `ls` | `-l` | `/etc/os-release` |
| `head -n 3 /etc/passwd` | `head` | `-n 3`（`3` 是 `-n` 的值） | `/etc/passwd` |
| `echo Ubuntu 26.04` | `echo` | 无 | `Ubuntu`、`26.04` 两个参数 |
| `ls -a -l /etc/skel` | `ls` | `-a`、`-l`（可以合写成 `-al`） | `/etc/skel` |

运行第 2 条（实测）：

```
zhang@ZHANG-PC:~$ head -n 3 /etc/passwd
root:x:0:0:root:/root:/bin/bash
daemon:x:1:1:daemon:/usr/sbin:/usr/sbin/nologin
bin:x:2:2:bin:/bin:/usr/sbin/nologin
```

思路：先找第一段（命令名），再找以 `-` 开头的（选项），选项后面紧跟的数字如果是它要的值，就归到选项里；剩下的是参数。

### 练习 2

| 命令 | 报错（实测） | 原因 | 改正 |
|---|---|---|---|
| `Echo hello` | `Command 'Echo' not found, did you mean:`，下面列出几个叫 `echo` 的软件包 | 命令名大小写错了。提示里建议装软件包，不要照做，`echo` 本来就有 | `echo hello` |
| `ls-a /etc/skel` | `ls-a: command not found` | 命令名和选项之间少了空格 | `ls -a /etc/skel` |
| `head n 2 /etc/os-release` | `head: cannot open 'n' for reading: No such file or directory`、`head: cannot open '2' for reading: …`，然后显示 `/etc/os-release` 的前 10 行 | 选项少了横线，`n` 和 `2` 被当成了两个文件名；第三个文件能打开，`head` 就按默认显示了它的前 10 行 | `head -n 2 /etc/os-release` |
| `echo "hello` | 出现 `>` 等你继续输入 | 引号没配对 | 按 Ctrl+C 回到提示符，改成 `echo "hello"` |

思路：看报错里冒号前面是什么，就知道 bash 或命令把哪一段理解错了。
