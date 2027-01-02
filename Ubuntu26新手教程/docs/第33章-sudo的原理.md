# 第 33 章 sudo 的原理：sudo-rs、sudoers 和 sudo 组

> 所属部分：第六部分 用户和权限　·　预计用时：45 分钟（阅读 25 分钟 + 动手 20 分钟）

## 这一章学什么

从第 5 章开始你就在用 `sudo`：装软件、改 `/etc` 下的配置、加用户。这一章回过头来把它讲清楚：

- sudo 为什么能让 zhang 临时拥有 root 的权限，又为什么要输入的是 **zhang 自己**的密码。
- 谁能用 sudo、能用它做什么，是由 `/etc/sudoers` 决定的，那一行 `%sudo ALL=(ALL:ALL) ALL` 是什么意思。
- 26.04 默认的 sudo 是用 Rust 重写的 **sudo-rs**，和以前的 sudo 有什么不同。
- `sudo !!`、`sudo -i`、`sudo -u`、`sudoedit`、`sudo tee` 这些常用写法，以及 `sudo echo > 文件` 为什么不行。

学完这一章，你能做到：

- 说清楚 sudo 的工作过程，以及「15 分钟内不再问密码」的原因。
- 看懂 `/etc/sudoers`，用 `visudo` 在 `/etc/sudoers.d/` 里安全地加一条规则。
- 遇到「sudo 改不了文件」「sudo 提示不在 sudoers 里」时知道原因和处理办法。

本章有三个新概念：sudo 的授权（sudoers）、sudo-rs、visudo。

## 开始之前

- 第 31 章讲了 root、sudo 组和 `/etc/shadow`；第 32 章讲了 setuid 位 `s`（sudo 就是靠它工作的）。
- 第 16 章用过 `sudo tee -a`，第 9 章提到过 `sudo !!`，第 22 章说过改 `/etc` 下的文件前要备份。

> 实测说明：写作环境的安全设置（no new privileges）不允许任何程序通过 setuid 提升权限，sudo 一运行就报 `The "no new privileges" flag is set`，所以**本章所有「sudo 运行后的结果」都无法实测**。本章实测的是：sudo-rs 的版本、`/etc/sudoers` 的内容、`visudo -c` 的检查结果（以 root 运行）、bash 对 `!!` 和重定向的处理，以及 sudo-rs 自带手册里的说明。需要你在自己电脑上确认的地方都标注了「⚠ 未实机验证」。

---

## 33.1 sudo 是怎样工作的

### 原理

**sudo（superuser do）是一个 setuid root 的程序：不管谁运行它，它一启动就是 root 的身份（第 32 章）。它先查 `/etc/sudoers`，看你有没有资格；有资格，再确认是你本人（输入你自己的密码）；都通过了，它以 root 的身份替你运行后面的命令。**

![sudo 的工作过程：sudo 以 root 身份启动，查 /etc/sudoers 看是否允许；允许的话，如果这个窗口 15 分钟内没输过密码就要求输入 zhang 自己的密码；然后以 root 身份运行命令并记入日志](images/ch33-01-sudo的工作过程.png)

*图 33-1　sudo 的工作过程*

为什么输入的是**你自己**的密码，而不是 root 的密码？

- Ubuntu 默认根本不给 root 设密码（第 31 章 `/etc/shadow` 里 root 是 `*`），所以没有 root 密码可输。
- sudo 要确认的是「现在坐在键盘前的确实是 zhang 本人」，不是别人趁你离开用你的窗口。
- 多人管理一台服务器时，每个人用自己的密码，不用共享一个 root 密码；日志里也能看出是谁做的。

### 功能和目的

| 和直接用 root 登录相比 | 好处 |
|---|---|
| 平时以普通用户工作 | 敲错命令也只影响自己的文件 |
| 需要时才用 sudo，而且只对一条命令 | 管理员权限用完就收回 |
| 每次 sudo 都有日志 | 出了问题能查到是谁、什么时候做的 |
| 可以只给某些人某些命令的权限 | 比如只允许运行 apt（33.4 节） |

### 执行步骤

#### 第 1 步　sudo 的密码提示（⚠ 未实机验证）

```
zhang@ZHANG-PC:~$ sudo apt update
[sudo: authenticate] Password: ********
```

输入 zhang 的密码，每输一个字符显示一个 `*`。这是 sudo-rs 的 `pwfeedback` 设置，手册里写着默认打开，按 Tab 键可以关掉显示（实测 sudo-rs 自带的 `man sudoers-rs`：`This flag is on by default.`）。提示文字取自 sudo-rs 0.2.13 的源代码和文档。

#### 第 2 步　15 分钟内不再问

输对一次以后，**在同一个窗口里** 15 分钟内再运行 sudo 不会再问密码（sudo-rs 手册：`15 minutes unless overridden by the timestamp_timeout option`）。sudo-rs 每个终端窗口分开记：在另一个窗口里运行 sudo，还是要输一次。

想马上让它忘掉（比如要离开电脑）：

```
zhang@ZHANG-PC:~$ sudo -k
```

#### 第 3 步　上一条忘了加 sudo：sudo !!

```
zhang@ZHANG-PC:~$ cat /etc/shadow
cat: /etc/shadow: Permission denied
zhang@ZHANG-PC:~$ sudo !!
sudo cat /etc/shadow
root:*:20692:0:99999:7:::
……
```

`!!` 是 bash 的历史展开（第 9 章）：换成上一条命令。bash 会先把展开后的命令显示一遍（`sudo cat /etc/shadow` 这一行是实测的），然后运行。后面的文件内容是 sudo 成功时应该看到的（⚠ sudo 的运行结果未实机验证）。

---

## 33.2 /etc/sudoers：谁能用 sudo

### 原理

**`/etc/sudoers` 规定了谁可以用 sudo、以谁的身份、运行哪些命令。** 它只有 root 能读（`-r--r----- root root`）。26.04 默认的内容（去掉注释后，以 root 实测）：

![sudoers 一行的含义：%sudo ALL=(ALL:ALL) ALL 依次是谁、在哪台机器、可以变成谁、能运行什么；26.04 默认 sudoers 去掉注释后的内容](images/ch33-02-sudoers一行的含义.png)

*图 33-2　sudoers 规则的写法和默认内容（示意图，内容是实测的）*

| 行 | 作用 |
|---|---|
| `Defaults env_reset` | 运行命令时清掉大部分环境变量，防止通过变量影响 root 运行的程序 |
| `Defaults secure_path=…` | sudo 运行命令时用这个 PATH，不用你自己的（第 19 章）。所以 `~/bin` 里的脚本 `sudo 脚本名` 找不到 |
| `Defaults use_pty` | 命令在一个单独的伪终端里运行，更安全 |
| `root ALL=(ALL:ALL) ALL` | root 什么都能做 |
| `%sudo ALL=(ALL:ALL) ALL` | **sudo 组的所有人什么都能做**。zhang 能用 sudo，就是因为第 5 章安装时被加进了 sudo 组（第 31 章） |
| `%admin ALL=(ALL) ALL` | 老版本 Ubuntu 的管理员组，兼容用 |
| `@includedir /etc/sudoers.d` | 再读 `/etc/sudoers.d/` 目录里的每个文件，自己加的规则放在这里 |

### 执行步骤

#### 第 1 步　看默认的规则

```
zhang@ZHANG-PC:~$ sudo grep -Ev '^#|^$' /etc/sudoers | grep -E '^%|^root'
root	ALL=(ALL:ALL) ALL
%admin ALL=(ALL) ALL
%sudo	ALL=(ALL:ALL) ALL
zhang@ZHANG-PC:~$ getent group sudo
sudo:x:27:zhang
```

`grep -Ev '^#|^$'` 去掉注释和空行（第 23 章）。sudo 组里只有 zhang。

**看到什么算做对**：能找到 `%sudo ALL=(ALL:ALL) ALL`，zhang 在 sudo 组里。

#### 第 2 步　检查配置文件有没有错

```
zhang@ZHANG-PC:~$ sudo visudo -c
/etc/sudoers: parsed OK
zhang@ZHANG-PC:~$ visudo --version
visudo-rs 0.2.13
```

`visudo -c`（check）检查 sudoers 和它包含的所有文件的语法，`parsed OK` 表示没问题。（以 root 实测；`visudo --version` 不需要 sudo。）

#### 第 3 步　看自己能做什么（⚠ 未实机验证）

```
zhang@ZHANG-PC:~$ sudo -l
```

它会列出 Defaults 设置和「User zhang may run the following commands」之后的规则，其中应该有 `(ALL : ALL) ALL`。

---

## 33.3 sudo-rs：26.04 的新 sudo

### 原理

sudo 是一个以 root 身份运行、又要处理用户输入的程序，它出一个漏洞，就可能让任何人拿到 root 权限。用 C 语言写的传统 sudo 历史上出过不少这样的漏洞。Ubuntu 从 25.10 开始把默认的 sudo 换成了用 Rust 语言重写的 **sudo-rs**，Rust 能在编译时就排除很大一类内存错误。

![sudo-rs 和传统 sudo 的对比：软件包版本 sudo-rs 0.2.13 和 sudo 1.9.17p2，程序位置，输入密码时的显示，配置文件相同，15 分钟记住密码；update-alternatives 决定 /usr/bin/sudo 指向哪一个](images/ch33-06-sudo-rs和传统sudo.png)

*图 33-3　sudo-rs 和传统 sudo（示意图，版本和路径是实测的）*

### 执行步骤

```
zhang@ZHANG-PC:~$ dpkg -l sudo-rs sudo | tail -n 2
ii  sudo           1.9.17p2-1ubuntu3 amd64        Provide limited super user privileges to specific users
ii  sudo-rs        0.2.13-0ubuntu1   amd64        Rust-based sudo and su implementations
zhang@ZHANG-PC:~$ ls -l /usr/bin/sudo /etc/alternatives/sudo
lrwxrwxrwx 1 root root 23 Aug 27 14:11 /etc/alternatives/sudo -> /usr/lib/cargo/bin/sudo
lrwxrwxrwx 1 root root 22 Mar 13  2026 /usr/bin/sudo -> /etc/alternatives/sudo
zhang@ZHANG-PC:~$ update-alternatives --display sudo | head -n 3
sudo - auto mode
  link best version is /usr/lib/cargo/bin/sudo
  link currently points to /usr/lib/cargo/bin/sudo
```

两个版本都装着。`/usr/bin/sudo` 是一个软链接（第 12 章），经过 `/etc/alternatives/sudo` 指向 sudo-rs。`update-alternatives` 是 Ubuntu 管理「同一个命令有好几个实现」的工具（第 20 章见过 editor）。`dpkg -l` 第 34 章讲。

日常使用时，两者的用法、配置文件基本一样。你能感觉到的区别主要是：输密码时显示 `*`，提示文字是 `[sudo: authenticate] Password:`。网上老教程里有些很少用的 sudoers 选项 sudo-rs 不支持，遇到时 `visudo -c` 会报错。

---

## 33.4 用 visudo 安全地改 sudo 规则

### 原理

sudoers 写错一个字，sudo 就可能完全不能用了，而你又需要 sudo 才能把它改回来。所以：

- **不要用 nano 直接改 `/etc/sudoers`**，用 `visudo`：它保存前先检查语法，有错就不保存。
- **不要改 `/etc/sudoers` 本身**，在 `/etc/sudoers.d/` 里新建一个小文件：出了问题删掉这个文件就行，系统升级也不会和你的修改冲突。
- `/etc/sudoers.d/` 里的文件名不能带 `.`，也不能以 `~` 结尾，否则会被跳过（`/etc/sudoers.d/README` 里的说明）；权限应该是 440，不能让别人可写。

![安全地修改 sudo 配置：在 /etc/sudoers.d/ 里新建文件，用 sudo visudo -f 编辑，保存后 sudo visudo -c 检查，parsed OK 再新开窗口用 sudo -l 确认，不 OK 就按报错改正或删掉文件](images/ch33-05-安全地修改sudo配置.png)

*图 33-4　安全地修改 sudo 配置的步骤*

### 执行步骤

下面给 zhang 加一条规则：运行 apt 时不用输密码。（只是演示，做完就删掉。）

#### 第 1 步　写规则文件

正规的做法是 `sudo visudo -f /etc/sudoers.d/zhang-apt`，在打开的编辑器里写一行、保存（⚠ visudo 的编辑界面未实机验证）。只有一行时，也可以用 tee 写进去，然后一定要检查：

```
zhang@ZHANG-PC:~$ echo 'zhang ALL=(ALL) NOPASSWD: /usr/bin/apt' | sudo tee /etc/sudoers.d/zhang-apt
zhang ALL=(ALL) NOPASSWD: /usr/bin/apt
zhang@ZHANG-PC:~$ sudo chmod 440 /etc/sudoers.d/zhang-apt
zhang@ZHANG-PC:~$ sudo ls -l /etc/sudoers.d
total 8
-r--r----- 1 root root 863 Jan 14  2026 README
-r--r----- 1 root root  39 Jan  1 08:13 zhang-apt
```

| 部分 | 含义 |
|---|---|
| `zhang` | 这条规则给用户 zhang |
| `ALL=(ALL)` | 在所有主机上，可以变成任何用户 |
| `NOPASSWD:` | 不用输密码。冒号不能少 |
| `/usr/bin/apt` | 只限这一个命令，必须写完整路径 |

文件名 `zhang-apt` 用了 `-` 而不是 `.`（带点的文件会被忽略）。

#### 第 2 步　检查

```
zhang@ZHANG-PC:~$ sudo visudo -c
/etc/sudoers: parsed OK
```

**看到什么算做对**：`parsed OK`。之后在新窗口里 `sudo apt update` 就不再问密码了（⚠ 效果未实机验证）。

#### 第 3 步　删掉演示用的规则

```
zhang@ZHANG-PC:~$ sudo rm /etc/sudoers.d/zhang-apt
zhang@ZHANG-PC:~$ sudo ls /etc/sudoers.d
README
```

### 改错一处试试：少了一个冒号

```
zhang@ZHANG-PC:~$ echo 'zhang ALL=(ALL) NOPASSWD /usr/bin/apt' | sudo tee /etc/sudoers.d/bad
zhang@ZHANG-PC:~$ sudo chmod 440 /etc/sudoers.d/bad
zhang@ZHANG-PC:~$ sudo visudo -c
/etc/sudoers.d/bad:1:26: syntax error: expecting ':' but found '/'
zhang ALL=(ALL) NOPASSWD /usr/bin/apt
                         ^
visudo: invalid sudoers file
```

报错精确指出了文件、第 1 行第 26 个字符，`^` 指着出错的位置：这里应该有一个 `:`。权限不对也会报错：

```
zhang@ZHANG-PC:~$ sudo chmod 666 /etc/sudoers.d/bad
zhang@ZHANG-PC:~$ sudo visudo -c
/etc/sudoers:57:2: syntax error: /etc/sudoers.d/bad cannot be group-writable
@includedir /etc/sudoers.d
 ^~~~~~~~~~~~~~~~~~~~~~~~~
visudo: invalid sudoers file
```

（以上 visudo 的输出是以 root 实测的。）看到 `invalid sudoers file`，马上删掉刚才的文件：`sudo rm /etc/sudoers.d/bad`。sudoers 有语法错误时，sudo 本身可能也不能用了，那时就只能用常见问题 2 的办法救。

### 反例：给 NOPASSWD: ALL

`zhang ALL=(ALL) NOPASSWD: ALL` 让 zhang 运行任何命令都不用密码，任何人在你的窗口里、或者任何以 zhang 身份运行的恶意脚本，都能直接拿到 root。练习环境图省事可以，服务器上不要这样做。

---

## 33.5 常用写法和容易错的地方

### 常用写法

![sudo 的常用写法：sudo 命令、sudo !!、sudo -u、sudo -i、sudoedit、sudo -l、sudo -k、cmd | sudo tee 文件，各自的作用](images/ch33-03-sudo的常用写法.png)

*图 33-5　sudo 的常用写法（示意图）*

几个说明（以下 sudo 运行后的效果都 ⚠ 未实机验证）：

- `sudo -i`：提示符变成 `root@ZHANG-PC:~#`，`#` 表示 root（第 7 章），`exit` 退回 zhang。
- `sudo -u lisi whoami` 输出 `lisi`。
- `sudoedit /etc/wsl.conf`：sudo 把文件复制一份到临时目录，用你的编辑器（第 20 章的 EDITOR，默认 nano）以**你自己**的身份打开，你保存退出后，sudo 再把它写回去。编辑器本身没有 root 权限，更安全。
- `su`：切换成别的用户，要输入**那个用户**的密码（第 31 章）。26.04 里 `su` 仍然来自 util-linux（实测 `su from util-linux 2.41.3`）。Ubuntu 的 root 没有密码，所以 `su` 切不成 root，要用 `sudo -i`。

### 执行步骤：重定向在 sudo 之前

```
zhang@ZHANG-PC:~$ sudo echo hi > /etc/test.conf
-bash: /etc/test.conf: Permission denied
```

![重定向在 sudo 之前：zhang 的 bash 先以 zhang 的身份打开 /etc/test.conf，打不开，sudo 根本没运行；正确写法 echo hi | sudo tee /etc/test.conf 和 sudo sh -c](images/ch33-04-重定向在sudo之前.png)

*图 33-6　sudo echo > 文件 为什么不行（示意图，报错是实测的）*

报错来自 **bash**（`-bash:` 开头），不是 sudo。第 17 章讲过，重定向是 bash 在运行命令**之前**处理的：bash 以 zhang 的身份去打开 `/etc/test.conf`，没有权限，命令就不运行了，sudo 根本没有机会。（这条报错是按真实权限实测的。）

正确的写法（⚠ 运行结果未实机验证）：

```
zhang@ZHANG-PC:~$ echo hi | sudo tee /etc/test.conf
hi
zhang@ZHANG-PC:~$ echo more | sudo tee -a /etc/test.conf > /dev/null
zhang@ZHANG-PC:~$ sudo sh -c 'echo again >> /etc/test.conf'
zhang@ZHANG-PC:~$ sudo rm /etc/test.conf
```

`tee` 在 sudo 后面，由 root 身份的 tee 去打开文件。`> /dev/null` 让 tee 不在屏幕上再显示一遍。`sudo sh -c '…'` 把整条命令（包括重定向）都交给一个 root 身份的 Shell 运行，注意用单引号。

---

## ⚠ 常见问题

### 问题 1：sudo 提示不在 sudoers 里

**现象**：运行 sudo 后显示类似 `zhang is not in the sudoers file` 或 `User zhang is not allowed to run sudo on ZHANG-PC.` 的提示（⚠ 原文未实机验证，后一句取自 sudo-rs 0.2.13 程序里的提示文字）。

**原因**：这个用户不在 sudo 组里，`/etc/sudoers.d/` 里也没有给他的规则。常见于新建的用户（如 lisi），或者 zhang 被 `usermod -G` 误移出了 sudo 组（第 31 章问题 3）。

**处理步骤**：

1. 用一个能 sudo 的用户运行：`sudo usermod -aG sudo 用户名`。
2. 如果没有任何用户能 sudo 了：在 Windows 的 PowerShell 里 `wsl -d Ubuntu-26.04 -u root` 以 root 进入（⚠ 未实机验证），运行 `usermod -aG sudo zhang`。
3. 关掉所有 Ubuntu 窗口重新打开（新组要重新登录才生效）。

**怎样算处理好**：`sudo whoami` 输出 root。

**怎样预防**：加组永远用 `usermod -aG`；不是真的需要，不要给别的用户 sudo 权限。

### 问题 2：改了 sudoers 以后 sudo 完全不能用了

**现象**：运行任何 sudo 命令都报 sudoers 的语法错误（`syntax error`、`invalid sudoers file` 之类），没法用 sudo 去改回来。

**原因**：`/etc/sudoers` 或 `/etc/sudoers.d/` 里的文件有语法错误或权限不对，通常是没用 visudo、直接用编辑器改的。

**处理步骤**：

1. 在 PowerShell 里 `wsl -d Ubuntu-26.04 -u root` 以 root 进入（WSL 特有的办法，⚠ 未实机验证）。
2. `visudo -c` 找出是哪个文件的哪一行。
3. 是 `/etc/sudoers.d/` 里你加的文件，直接删掉；是 `/etc/sudoers` 本身，用 `visudo` 改正。
4. 再 `visudo -c`，看到 `parsed OK`。

**怎样算处理好**：`exit` 回到 zhang，`sudo whoami` 正常。

**怎样预防**：只用 visudo 编辑；自己的规则放在 `/etc/sudoers.d/` 的单独文件里；改完马上 `sudo visudo -c`。

### 问题 3：sudo echo … > 文件 报 Permission denied

**现象**：`sudo echo hi > /etc/某文件`，报 `-bash: /etc/某文件: Permission denied`。

**原因**：重定向由你自己的 bash 处理，发生在 sudo 运行之前。

**处理步骤**：

1. 改成 `echo hi | sudo tee /etc/某文件`；追加用 `sudo tee -a`。
2. 或者 `sudo sh -c 'echo hi > /etc/某文件'`。

**怎样算处理好**：`sudo cat /etc/某文件` 显示写进去的内容。

**怎样预防**：记住 `>` 属于 bash，不属于 sudo。

### 问题 4：sudo 脚本名 提示 command not found

**现象**：`~/bin/mytool` 自己输入 `mytool` 能运行，`sudo mytool` 却报找不到命令。

**原因**：sudo 使用 sudoers 里 `secure_path` 规定的 PATH，里面没有 `~/bin`（33.2 节）。

**处理步骤**：

1. 写完整路径：`sudo ~/bin/mytool`，或 `sudo "$(which mytool)"`。
2. 要给所有人用的管理脚本，放到 `/usr/local/bin`（第 10 章），它在 secure_path 里。

**怎样算处理好**：sudo 能运行这个脚本。

**怎样预防**：需要 sudo 运行的脚本放 `/usr/local/bin`。

### 问题 5：sudo 一直要求输密码，或者输对了还说错

**现象**：每次 sudo 都要密码；或者确定密码没错，还是提示认证失败（sudo-rs 里有 `Authentication failed, try again.`、`Incorrect authentication attempt` 这类提示文字，⚠ 实际显示未实机验证）。

**原因**：sudo-rs 每个窗口分开记，新窗口要再输；15 分钟后要再输；输密码时是英文输入法吗？大小写锁定了吗？

**处理步骤**：

1. 看看是不是换了窗口或者过了 15 分钟，这是正常的。
2. 检查输入法和 Caps Lock，看清 `*` 的个数和密码位数是否一致。
3. 真的忘了密码：按第 31 章问题 5 以 root 身份进入重设。

**怎样算处理好**：sudo 接受了密码。

**怎样预防**：练习环境的密码设得好记一些，写在安全的地方。

---

## 🎯 动手练习

### 练习 1：看懂本机的 sudo 配置

1. 去掉注释和空行，列出 `/etc/sudoers` 里以 `%` 或 `root` 开头的规则。
2. 查出哪些用户因为在 sudo 组里而能用 sudo。
3. 检查 sudo 的配置有没有语法错误。

**验收标准**：第 1 题输出 root、%admin、%sudo 三条规则；第 2 题是 zhang；第 3 题输出 `/etc/sudoers: parsed OK`。

### 练习 2：加一条规则再删掉

1. 在 `/etc/sudoers.d/` 里建一个文件 zhang-apt，内容是允许 zhang 不用密码运行 `/usr/bin/apt`，权限设成 440。
2. 检查配置。
3. 删掉这个文件，再检查一次。

**验收标准**：两次 `sudo visudo -c` 都输出 `/etc/sudoers: parsed OK`；最后 `sudo ls /etc/sudoers.d` 只有 README。

卡住了看文末参考答案。

---

## 📌 一句话总结

sudo 是 setuid root 的程序：查 `/etc/sudoers`（zhang 靠 `%sudo ALL=(ALL:ALL) ALL` 这一行和 sudo 组）、问你自己的密码（sudo-rs 显示 `*`，同一窗口 15 分钟内不再问），再以 root 身份运行命令；改规则用 `visudo`、放在 `/etc/sudoers.d/` 的单独文件里并 `visudo -c` 检查；写 root 的文件用 `sudo tee`，不用 `sudo echo >`。

## 参考资料

- [GitHub - trifectatechfoundation/sudo-rs: A safety oriented and memory safe implementation of sudo and su](https://github.com/trifectatechfoundation/sudo-rs)（sudo-rs 项目主页）
- [sudoers(5) - Linux manual page](https://man7.org/linux/man-pages/man5/sudoers.5.html)（传统 sudo 的 sudoers 手册，规则写法相同）

## 下一章

第 34 章进入第七部分软件管理：Ubuntu 的软件是怎样打包和分发的——deb 软件包、依赖关系、软件源（仓库），以及 apt 和 dpkg 各自负责什么。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1

```
zhang@ZHANG-PC:~$ sudo grep -Ev '^#|^$' /etc/sudoers | grep -E '^%|^root'
root	ALL=(ALL:ALL) ALL
%admin ALL=(ALL) ALL
%sudo	ALL=(ALL:ALL) ALL
zhang@ZHANG-PC:~$ getent group sudo
sudo:x:27:zhang
zhang@ZHANG-PC:~$ sudo visudo -c
/etc/sudoers: parsed OK
```

（grep 和 visudo 的输出以 root 实测。）26.04 里有 admin 组（实测 `getent group admin` 显示 `admin:x:104:`），但里面没有成员，那一行只是兼容老系统。

### 练习 2

```
zhang@ZHANG-PC:~$ echo 'zhang ALL=(ALL) NOPASSWD: /usr/bin/apt' | sudo tee /etc/sudoers.d/zhang-apt
zhang ALL=(ALL) NOPASSWD: /usr/bin/apt
zhang@ZHANG-PC:~$ sudo chmod 440 /etc/sudoers.d/zhang-apt
zhang@ZHANG-PC:~$ sudo visudo -c
/etc/sudoers: parsed OK
zhang@ZHANG-PC:~$ sudo rm /etc/sudoers.d/zhang-apt
zhang@ZHANG-PC:~$ sudo visudo -c
/etc/sudoers: parsed OK
zhang@ZHANG-PC:~$ sudo ls /etc/sudoers.d
README
```

（各命令的输出以 root 实测。）用 `sudo visudo -f /etc/sudoers.d/zhang-apt` 打开编辑器写这一行也可以，visudo 会在保存时检查。
