# 第 5 章 第一次进入 Ubuntu：建用户、wsl 常用命令、互相访问文件

> 所属部分：第二部分 WSL 练习环境　·　预计用时：60 分钟（阅读 30 分钟 + 动手 30 分钟）

## 这一章学什么

第 4 章装到最后，屏幕停在 `Create a default Unix user account:`。这一章从这里接着做，然后解决装好以后马上会遇到的几件事：怎样进、怎样出、怎样让它停下来；忘了密码怎么办；Ubuntu 里的文件怎样拿到 Windows 上，Windows 的文件怎样放进 Ubuntu。

学完这一章，你能做到：

- 完成首次设置：建好 Ubuntu 用户，设好密码。
- 用 `wsl` 命令查看、进入、停止 Ubuntu，以 root 身份进入。
- 忘记密码时自己重置。
- 在 Windows 和 Ubuntu 之间互相打开、复制文件。

本章有三个新概念：Ubuntu 用户账号（和 Windows 账号无关）、发行版的运行状态、两个方向的文件路径。

## 开始之前

- 第 4 章你已经运行了 `wsl --install Ubuntu-26.04`，屏幕上出现了 `Create a default Unix user account:`。如果当时关掉了窗口，从开始菜单打开 **Ubuntu 26.04 LTS**，首次设置会重新开始。
- 第 3 章你已经知道：Windows 的 C 盘在 Ubuntu 里是 `/mnt/c`；文件有属主，每个用户有自己的家目录。

> 实测说明：5.1 节的提示是在 Ubuntu 官方 26.04.1 WSL 安装包里运行它自带的首次设置脚本（`/usr/lib/wsl/wsl-setup`）实测的；登录后的欢迎信息是以用户 zhang 登录实测的。`wsl` 命令、文件资源管理器这些 Windows 上的操作，写作环境里无法实测，标注了「⚠ 未实机验证」，中文提示取自 WSL 开源代码里的中文翻译。

---

## 5.1 首次设置：建 Ubuntu 用户和密码

### 原理

**首次设置会在 Ubuntu 里新建一个普通用户，以后每次打开 Ubuntu，都自动以这个用户登录。这个用户和你的 Windows 账号没有关系**，用户名、密码都是你这次自己定的。

![Windows 账号和 Ubuntu 账号是两个不同的账号：各有各的家目录和密码，Ubuntu 密码只在 sudo 时用到](images/ch05-03-两个账号.png)

*图 5-1　Windows 账号和 Ubuntu 账号（示意图）*

为什么要另建一个用户，而不是直接用 root？第 3 章 3.4 节讲过：root 做什么都不受限制，日常用它，一条打错的命令就可能毁掉系统。所以 Ubuntu 让你用普通用户工作，需要管理员权限时再用 `sudo` 临时借用（第 33 章）。这里设的密码，就是以后运行 `sudo` 时要输入的密码。

首次设置的过程：

![首次设置流程：输入用户名，不合法就重输；输入两次密码，不一致就重输；自动加入 sudo 等组并设为默认用户；回答是否发送统计数据；显示提示符](images/ch05-01-首次设置流程.png)

*图 5-2　首次设置的流程*

### 用户名和密码的规则

| 项目 | 规则 | 例子 |
|---|---|---|
| 用户名 | 以小写字母或 `_` 开头，只能有小写字母、数字、`_`、`-` | `zhang`、`zhang_san` 可以；`Zhang`、`张三`、`1zhang` 不行 |
| 用户名 | 一旦建好，以后的路径里都会用到（`/home/zhang`），尽量短、好打 | |
| 密码 | 输入时屏幕上不显示任何字符，连 `*` 也没有 | |
| 密码 | 首次设置以管理员身份运行，再简单的密码也会被接受，所以要自己把关 | 至少 8 位，字母加数字 |

### 执行步骤

> 执行位置：第 4 章打开的那个窗口，屏幕上正显示 `Create a default Unix user account:`。

![首次设置时屏幕上的内容：输入用户名、两次密码、password updated successfully、usermod: no changes、是否发送统计数据的提问](images/ch05-02-首次设置的屏幕.png)

*图 5-3　首次设置时屏幕上的内容（示意图）*

#### 第 1 步　输入用户名

提示后面已经填好了你的 Windows 用户名（转成了小写）。想用它就直接按回车；想换一个，先按退格键删掉，再输入新的，按回车。本书用 `zhang`。

```
Create a default Unix user account: zhang
```

**看到什么算做对**：出现 `New password:`。

#### 第 2 步　设置密码

输入密码，按回车；再输入一遍，按回车。**输入时屏幕上什么都不显示**，不是键盘坏了，照常输完按回车就行。

实测输出：

```
New password: 
Retype new password: 
passwd: password updated successfully
usermod: no changes
```

| 行 | 含义 |
|---|---|
| `New password:` | 输入新密码 |
| `Retype new password:` | 再输一遍，防止打错 |
| `passwd: password updated successfully` | 密码设置成功 |
| `usermod: no changes` | 设置程序想把你加入 `adm`、`cdrom`、`sudo`、`dip`、`plugdev` 这几个组，发现已经加好了，所以「没有改动」。不是错误 |

**看到什么算做对**：出现 `password updated successfully`。

#### 第 3 步　回答是否发送统计数据

接着会问（取自设置脚本原文，⚠ 写作环境无法显示这一步）：

```
Would you like to opt-in to platform metrics collection (Y/n)? To see an example of the
data collected, enter 'e'.
[Y/n/e]: y
```

这是问你是否愿意向 Ubuntu 发送匿名的系统统计数据（例如 Ubuntu 版本、硬件类型），帮助 Ubuntu 改进。后面已经预先填了 `y`：

| 想怎样 | 怎么做 |
|---|---|
| 同意 | 直接按回车 |
| 不同意 | 按退格键删掉 `y`，输入 `n`，按回车 |
| 先看看会发什么 | 删掉 `y`，输入 `e`，按回车；看完会再问一次 |

选哪个都不影响使用。如果你在 Windows 上已经对别的 Ubuntu 回答过，这一步可能不会出现。

**看到什么算做对**：问题消失，出现欢迎信息。

#### 第 4 步　看到欢迎信息和提示符

实测输出（以用户 zhang 登录时的显示；内核版本、时间、IP 地址每台电脑不同，WSL 里的内核版本会是 `…-microsoft-standard-WSL2`）：

```
Welcome to Ubuntu 26.04.1 LTS (GNU/Linux 6.1.193-244.422.amzn2023.x86_64 x86_64)

 * Documentation:  https://docs.ubuntu.com
 * Management:     https://landscape.canonical.com
 * Support:        https://ubuntu.com/pro

 System information as of Fri Jan  1 03:21:25 UTC 2027

  System load:  0.66              Processes:             10
  Usage of /:   4.0% of 87.70GB   Users logged in:       0
  Memory usage: 7%                IPv4 address for eth0: 169.254.255.194
  Swap usage:   0%


This message is shown once a day. To disable it please create the
/home/zhang/.hushlogin file.
zhang@ZHANG-PC:~$
```

![首次设置完成后的欢迎信息、系统概况、每天显示一次的说明和提示符](images/ch05-04-第一次看到的提示符.png)

*图 5-4　欢迎信息和提示符各部分的意思（示意图）*

| 部分 | 含义 |
|---|---|
| `Welcome to Ubuntu 26.04.1 LTS (GNU/Linux …)` | 发行版版本和内核版本（第 1 章） |
| `System information` 一段 | 系统概况：负载、磁盘用了多少、内存、IP 地址 |
| `This message is shown once a day…` | 这段欢迎信息每天只显示一次；在家目录建一个 `.hushlogin` 文件就不再显示 |
| `zhang@ZHANG-PC:~$` | 提示符：用户名 @ 电脑名 : 当前目录 `$`。电脑名就是你 Windows 的计算机名，`~` 表示在家目录（第 7 章细讲） |

**看到什么算做对**：最后一行是 `你的用户名@电脑名:~$`，光标停在 `$` 后面。

#### 第 5 步　确认自己是谁

```
zhang@ZHANG-PC:~$ whoami
zhang
zhang@ZHANG-PC:~$ id
uid=1000(zhang) gid=1000(zhang) groups=1000(zhang),4(adm),24(cdrom),27(sudo),30(dip),46(plugdev),100(users)
```

（`id` 用 `id zhang` 实测，结果相同。）

| 看哪里 | 含义 |
|---|---|
| `uid=1000` | 第一个普通用户的编号都是 1000 |
| `27(sudo)` | 你在 sudo 组里，可以用 `sudo` 以 root 身份办事（第 33 章） |
| 其他组 | `adm` 能看系统日志（第 47 章），其余几个新手不用管 |

**看到什么算做对**：`groups=` 里有 `27(sudo)`。

#### 改错一处试试

用户名用了大写字母（实测）：

```
Create a default Unix user account: Zhang
Invalid username. A valid username must start with a lowercase letter or underscore, and can contain lowercase letters, digits, underscores, and dashes.
Create a default Unix user account:
```

意思是「用户名无效，必须以小写字母或下划线开头，只能包含小写字母、数字、下划线和短横线」，然后让你重输。

两次密码输得不一样（实测）：

```
New password: 
Retype new password: 
Sorry, passwords do not match.
passwd: Authentication token manipulation error
passwd: password unchanged
warn: `/bin/passwd zhang' failed with status 10. Continuing.
warn: wrong password given or password retyped incorrectly
Try again? [y/N] y
New password: 
```

中间几行都是在说「两次密码不一致，密码没改成」。最后问 `Try again? [y/N]`（要不要重试），**一定要输入 `y` 再回车**，然后重新输两遍密码。方括号里大写的 `N` 是默认值，直接按回车等于选「不重试」，这个用户就没有密码了（见常见问题 2）。

直接按回车、不输密码（实测）：

```
New password: 
Retype new password: 
No password has been supplied.
New password: 
```

「没有提供密码」，会一直让你重输，直到输入一个密码为止。

---

## 5.2 退出和再次进入

### 方法

| 想做的事 | 做法 |
|---|---|
| 退出 Ubuntu | 输入 `exit` 按回车，或者直接关掉窗口 |
| 再次进入（推荐） | 开始菜单搜索 `ubuntu`，打开 **Ubuntu 26.04 LTS**。会直接进到家目录 `~` |
| 在 PowerShell 里进入 | `wsl -d Ubuntu-26.04 --cd ~`，或者简写 `wsl ~`（进默认发行版） |

### 执行步骤

#### 第 1 步　退出

```
zhang@ZHANG-PC:~$ exit
logout
```

`logout` 表示已经退出登录。如果是从开始菜单打开的窗口，窗口会随之关闭。

**看到什么算做对**：出现 `logout`，窗口关闭或回到 PowerShell。

#### 第 2 步　从 PowerShell 进入，注意当前目录

打开一个普通的 PowerShell，输入 `wsl`（⚠ 未实机验证）：

```
PS C:\Users\zhang> wsl
zhang@ZHANG-PC:/mnt/c/Users/zhang$
```

注意提示符里的目录是 `/mnt/c/Users/zhang`，不是 `~`：从 PowerShell 进入时，Ubuntu 会停在 PowerShell 当时所在的 Windows 目录（这里是 `C:\Users\zhang`）。在这里做练习会又慢又不区分大小写（第 3 章常见问题 6）。

先回到家目录：

```
zhang@ZHANG-PC:/mnt/c/Users/zhang$ cd ~
zhang@ZHANG-PC:~$
```

或者以后直接用 `wsl ~` 进入。

**看到什么算做对**：提示符里的目录显示为 `~`。

---

## 5.3 wsl 常用命令

### 原理：发行版的运行和停止

一个发行版只有两种常见状态：**Running（正在运行）** 和 **Stopped（已停止）**。

![发行版的运行和停止：打开窗口或运行 wsl -d 进入 Running；关掉所有窗口后约 15 秒自动变回 Stopped；wsl -t 马上停止一个，wsl --shutdown 全部停止并关闭虚拟机](images/ch05-05-发行版的运行和停止.png)

*图 5-5　发行版什么时候运行、什么时候停止*

为什么要关心状态？改了某些设置（例如第 6 章的 `/etc/wsl.conf`、第 4 章提到的 `.wslconfig`），要等发行版或整个 WSL 完全停下来、再启动一次才生效。

### 命令一览

以下命令都在 **Windows 的 PowerShell** 里运行，不是在 Ubuntu 里：

| 命令 | 简写 | 作用 |
|---|---|---|
| `wsl --list --verbose` | `wsl -l -v` | 列出已装的发行版和状态 |
| `wsl --distribution Ubuntu-26.04` | `wsl -d Ubuntu-26.04` | 进入指定的发行版 |
| `wsl ~` | | 进入默认发行版，并且从家目录开始 |
| `wsl -d Ubuntu-26.04 -- 命令` | | 不进入 Ubuntu，只在里面运行一条命令，显示结果后回到 PowerShell |
| `wsl -d Ubuntu-26.04 --user root` | `wsl -d Ubuntu-26.04 -u root` | 以 root 身份进入，**不用密码** |
| `wsl --terminate Ubuntu-26.04` | `wsl -t Ubuntu-26.04` | 马上停止一个发行版 |
| `wsl --shutdown` | | 停止所有发行版，并关闭 WSL 虚拟机 |
| `wsl --set-default Ubuntu-26.04` | `wsl -s Ubuntu-26.04` | 设为默认发行版（只写 `wsl` 时进入它） |
| `wsl --manage Ubuntu-26.04 --set-default-user zhang` | | 改变打开时自动登录的用户 |
| `wsl --update` | | 更新 WSL 和它的内核 |
| `wsl --unregister Ubuntu-26.04` | | **删除**这个发行版和它的全部文件，无法恢复（见常见问题 6） |

### 执行步骤

> 执行位置：普通 PowerShell，提示符 `PS C:\Users\zhang>`。本节全部 ⚠ 未实机验证，输出按 WSL 源代码的格式整理。

#### 第 1 步　在 PowerShell 里运行一条 Ubuntu 命令

```
PS C:\Users\zhang> wsl -d Ubuntu-26.04 -- whoami
zhang
```

| 部分 | 作用 |
|---|---|
| `-d Ubuntu-26.04` | 在哪个发行版里运行 |
| `--` | 表示「后面都是要在 Ubuntu 里运行的命令」 |
| `whoami` | 要运行的命令 |

**看到什么算做对**：显示你的 Ubuntu 用户名，然后回到 `PS C:\Users\zhang>`。

#### 第 2 步　看状态

```
PS C:\Users\zhang> wsl -l -v
  NAME            STATE           VERSION
* Ubuntu-26.04    Running         2
```

刚运行过命令，所以是 `Running`。

**看到什么算做对**：`Ubuntu-26.04` 的 `STATE` 是 `Running`。

#### 第 3 步　马上停止它

```
PS C:\Users\zhang> wsl -t Ubuntu-26.04
操作成功完成。
PS C:\Users\zhang> wsl -l -v
  NAME            STATE           VERSION
* Ubuntu-26.04    Stopped         2
```

**看到什么算做对**：`STATE` 变成 `Stopped`。

#### 第 4 步　全部停止

```
PS C:\Users\zhang> wsl --shutdown
```

这条命令一般没有输出。它会停止所有发行版，并关掉 WSL 虚拟机。**正在 Ubuntu 里运行的程序会被直接结束，没保存的内容会丢失**，运行前先在 Ubuntu 里保存好文件。

**看到什么算做对**：再运行 `wsl -l -v`，所有发行版都是 `Stopped`。

#### 第 5 步　以 root 身份进入

```
PS C:\Users\zhang> wsl -d Ubuntu-26.04 -u root
root@ZHANG-PC:/mnt/c/Users/zhang#
```

提示符开头变成了 `root`，最后的 `$` 变成了 `#`。**`#` 表示当前是 root 身份**，每条命令都不受限制，做完事马上 `exit` 退出。这个功能主要用来救急，例如 5.4 节的忘记密码。

**看到什么算做对**：提示符以 `root@` 开头、以 `#` 结尾。输入 `exit` 回到 PowerShell。

---

## 5.4 忘记 Ubuntu 密码怎么办

### 原理

Ubuntu 的密码只在 `sudo` 时用到，忘了也不影响打开 Ubuntu。要重置它，利用 5.3 节的 `wsl -u root`：从 Windows 以 root 身份进入不需要密码，root 可以直接给任何用户设置新密码。

这也说明了一件事：**能登录你 Windows 账号的人，就能以 root 身份进入你的 WSL**。WSL 的安全靠的是 Windows 账号的安全。

### 执行步骤

#### 第 1 步　以 root 身份进入

```
PS C:\Users\zhang> wsl -d Ubuntu-26.04 -u root
root@ZHANG-PC:/mnt/c/Users/zhang#
```

#### 第 2 步　给 zhang 设置新密码

```
root@ZHANG-PC:/mnt/c/Users/zhang# passwd zhang
New password: 
Retype new password: 
passwd: password updated successfully
```

| 部分 | 作用 |
|---|---|
| `passwd` | 修改密码的命令 |
| `zhang` | 改哪个用户的密码。root 改别人的密码时，不需要知道旧密码 |

（`passwd` 的输出是实测的。）

**看到什么算做对**：出现 `password updated successfully`。

#### 第 3 步　退出 root

```
root@ZHANG-PC:/mnt/c/Users/zhang# exit
logout
```

以后打开 Ubuntu 仍然是 zhang，用新密码运行 `sudo`。

**看到什么算做对**：回到 `PS C:\Users\zhang>`。

---

## 5.5 Windows 和 Ubuntu 互相访问文件

### 原理

![Windows 用 \\wsl.localhost\Ubuntu-26.04 打开 Ubuntu 的文件；Ubuntu 用 /mnt/c 打开 Windows 的文件；路径对照表](images/ch05-06-两个方向访问文件.png)

*图 5-6　两个方向访问文件（示意图）*

| 方向 | 路径 | 原理 |
|---|---|---|
| Windows 打开 Ubuntu 的文件 | `\\wsl.localhost\Ubuntu-26.04\…`（也可以写 `\\wsl$\Ubuntu-26.04\…`） | WSL 把每个发行版当成一个「网络共享文件夹」提供给 Windows |
| Ubuntu 打开 Windows 的文件 | `/mnt/c/…`、`/mnt/d/…` | WSL 把 Windows 的每个盘挂到 `/mnt` 下面（第 3 章 3.3 节） |

两边都能打开对方的文件，但**跨过去读写比在自己这边慢**。所以规则是：在 Ubuntu 里用的文件放 Ubuntu，在 Windows 里用的文件放 Windows，只在交换时复制过去。

### 执行步骤

> 本节全部 ⚠ 未实机验证。

#### 第 1 步　在 Ubuntu 里准备一个文件

```
zhang@ZHANG-PC:~$ echo "来自 Ubuntu 的文件" > ~/hello.txt
zhang@ZHANG-PC:~$ cat ~/hello.txt
来自 Ubuntu 的文件
```

**看到什么算做对**：`cat` 显示出这行字。

#### 第 2 步　在 Windows 里打开它

方法一：在 Ubuntu 里输入

```
zhang@ZHANG-PC:~$ explorer.exe .
```

| 部分 | 作用 |
|---|---|
| `explorer.exe` | Windows 的文件资源管理器。WSL 允许在 Ubuntu 里直接运行 Windows 程序 |
| `.` | 当前目录（第 3 章 3.2 节）。别漏了这个点 |

会弹出文件资源管理器，地址栏是 `\\wsl.localhost\Ubuntu-26.04\home\zhang`，里面能看到 `hello.txt`，双击可以用记事本打开。

方法二：在文件资源管理器的地址栏直接输入 `\\wsl.localhost\Ubuntu-26.04\home\zhang`，按回车；或者点左边导航栏里的 **Linux** → **Ubuntu-26.04** → `home` → `zhang`。

![文件资源管理器：地址栏输入 \\wsl.localhost\Ubuntu-26.04\home\zhang，或点左边的 Linux](images/ch05-07-资源管理器里的Linux.png)

*图 5-7　在文件资源管理器里打开 Ubuntu 的家目录（示意图，与真实界面可能有细节差异）*

**看到什么算做对**：在文件资源管理器里看到 `hello.txt`，打开后是「来自 Ubuntu 的文件」。

#### 第 3 步　找到自己在 Windows 上的用户文件夹

```
zhang@ZHANG-PC:~$ ls /mnt/c/Users
```

会列出 Windows 上所有用户的文件夹，例如 `Default`、`Public` 和你自己的（⚠ 未实机验证）。**你的 Windows 用户文件夹名不一定和 Ubuntu 用户名一样**，例如 Windows 上叫 `ZhangSan` 或者 `zhang.san`，以这里看到的为准。下面的步骤用 `zhang` 举例，请换成你看到的名字。

**看到什么算做对**：能看到你自己的 Windows 用户文件夹。

#### 第 4 步　把 Ubuntu 的文件复制到 Windows 桌面

```
zhang@ZHANG-PC:~$ cp ~/hello.txt /mnt/c/Users/zhang/Desktop/
```

| 部分 | 作用 |
|---|---|
| `cp 源文件 目标目录` | 复制文件（第 12 章讲） |
| `/mnt/c/Users/zhang/Desktop/` | Windows 的桌面文件夹 `C:\Users\zhang\Desktop`。中文 Windows 显示为「桌面」，但文件夹的真实名字是 `Desktop` |

**看到什么算做对**：Windows 桌面上出现 `hello.txt`。看不到的话，看常见问题 5。

#### 第 5 步　把 Windows 的文件复制进 Ubuntu

在 Windows 桌面上新建一个文本文件 `win.txt`，随便写几个字保存。然后在 Ubuntu 里：

```
zhang@ZHANG-PC:~$ cp /mnt/c/Users/zhang/Desktop/win.txt ~/
zhang@ZHANG-PC:~$ ls ~
ch03  hello.txt  win.txt
```

**看到什么算做对**：`ls ~` 里有 `win.txt`。

### 反例：什么时候不要跨系统

- **不要用 Windows 的记事本等工具编辑 Ubuntu 里的脚本再运行**，容易混进 Windows 的换行符，见常见问题 4。配置文件和脚本在 Ubuntu 里用 nano 编辑（第 14 章）。
- **不要把 Ubuntu 的练习目录放在 `/mnt/c` 下面**（第 3 章常见问题 6）。
- **不要直接打开 `AppData` 里的 ext4.vhdx**（第 4 章 4.5 节）。

---

## ⚠ 常见问题

### 问题 1：输入密码时屏幕没有任何反应

**现象**：首次设置、或者用 `passwd` 改密码时，屏幕提示输入密码，按键盘却什么都不显示，以为键盘或窗口卡住了。

**原因**：`passwd`（首次设置时也是它在工作）输入密码时故意不显示任何字符，连 `*` 都不显示，防止旁边的人看出密码有几位。26.04 的 `sudo`（sudo-rs）不一样：它默认每输一个字符显示一个 `*`（sudo-rs 0.2.13 的默认设置 `pwfeedback = true`，第 33 章讲）。两种表现都是正常的。

**处理步骤**：

1. 照常把密码输完，按回车。
2. 输错了可以按退格键，但看不到删了几个字；不确定时一直按退格键删光，重新输。

**怎样算处理好**：按回车后出现 `password updated successfully`，或者 `sudo` 后面的命令开始运行。

**怎样预防**：记住「改密码时不显示是正常的」。

### 问题 2：首次设置时没设好密码，sudo 不能用

**现象**：首次设置时两次密码不一致，在 `Try again? [y/N]` 直接按了回车；之后运行 `sudo`，无论输什么都说密码不对。

**原因**：`[y/N]` 里大写的 `N` 是默认值，直接回车等于选「不重试」，用户建好了，但密码没设上。

**处理步骤**：

1. 按 5.4 节，在 PowerShell 里运行 `wsl -d Ubuntu-26.04 -u root`。
2. 运行 `passwd zhang`，设置新密码。
3. `exit` 退出，重新打开 Ubuntu，再试 `sudo`（第 33 章）。

**怎样算处理好**：`passwd` 显示 `password updated successfully`。

**怎样预防**：看到 `Try again? [y/N]` 时输入 `y` 再回车。

### 问题 3：提示符显示的是 /mnt/c/Users/…，不是 ~

**现象**：从 PowerShell 输入 `wsl` 进入后，提示符是 `zhang@ZHANG-PC:/mnt/c/Users/zhang$`，在这里建文件做练习，结果和本书不一致。

**原因**：从 PowerShell 进入时，Ubuntu 从 PowerShell 当时所在的 Windows 目录开始（5.2 节第 2 步），这个目录在 Windows 的 C 盘上。

**处理步骤**：

1. 输入 `cd ~` 回到家目录。
2. 以后从 PowerShell 进入时用 `wsl ~`，或者从开始菜单打开 Ubuntu 26.04 LTS。
3. 已经建在 `/mnt/c/…` 下的练习文件，复制到 `~` 下面重新做。

**怎样算处理好**：提示符显示 `zhang@ZHANG-PC:~$`。

**怎样预防**：每次开始练习前看一眼提示符，确认是 `~` 或 `~/…`。

### 问题 4：用 Windows 记事本改过的脚本，在 Ubuntu 里运行报错

**现象**：在 Windows 上写了一个脚本，复制进 Ubuntu 运行，报错（实测）：

```
zhang@ZHANG-PC:~$ ./crlf.sh
-bash: ./crlf.sh: /bin/bash^M: bad interpreter: No such file or directory
```

或者脚本能运行，但每一行末尾都像多了东西（实测）：

```
crlf.sh: line 3: cd: $'/tmp\r': No such file or directory
```

**原因**：Windows 文本文件的每一行以「回车 + 换行」两个字符结尾（CRLF），Linux 只用「换行」一个字符（LF）。多出来的回车字符显示为 `^M` 或 `\r`，Linux 把它当成命令的一部分，于是找不到 `/bin/bash^M` 这个程序、找不到 `/tmp\r` 这个目录。

**处理步骤**：

1. 确认是不是这个原因：`file 脚本名`。输出里有 `with CRLF line terminators` 就是（实测输出：`crlf.sh: Bourne-Again shell script, ASCII text executable, with CRLF line terminators`）。
2. 去掉多余的回车字符：`sed -i 's/\r$//' 脚本名`（`sed` 在第 22 章讲，现在照抄即可）。
3. 再运行一次。

**怎样算处理好**：`file 脚本名` 的输出里不再有 `CRLF`，脚本正常运行。

**怎样预防**：脚本和配置文件在 Ubuntu 里用 nano 编辑（第 14 章）；一定要在 Windows 上编辑的话，用能选择「LF」换行符的编辑器（例如 VS Code 右下角可以切换 CRLF/LF）。

### 问题 5：复制到桌面的文件找不到

**现象**：`cp ~/hello.txt /mnt/c/Users/zhang/Desktop/` 报 `No such file or directory`，或者命令成功了，桌面上却看不到文件。

**原因**：两种常见情况。一是 Windows 用户文件夹的名字和你写的不一样（5.5 节第 3 步）。二是开启了 OneDrive 的「桌面备份」，Windows 桌面实际在 `C:\Users\你的用户名\OneDrive\Desktop`（中文系统也可能是 `OneDrive\桌面`），`C:\Users\你的用户名\Desktop` 虽然存在，却不是你看到的那个桌面。

**处理步骤**：

1. 运行 `ls /mnt/c/Users`，确认自己的 Windows 用户文件夹名。
2. 运行 `ls /mnt/c/Users/你的用户名/OneDrive`，如果里面有 `Desktop` 或 `桌面`，桌面就在这里。
3. 按实际位置重新复制，例如 `cp ~/hello.txt /mnt/c/Users/zhang/OneDrive/Desktop/`。
4. 还是找不到的话，在 Windows 桌面上对空白处右键 → **新建** → 文本文档，再在 Ubuntu 里用 `ls` 找这个新文件在哪个目录。

**怎样算处理好**：桌面上出现 `hello.txt`。

**怎样预防**：交换文件时，在 Windows 上固定用一个文件夹，例如 `C:\wsl-share`（在 Ubuntu 里是 `/mnt/c/wsl-share`），不依赖桌面的位置。

### 问题 6：在网上看到 wsl --unregister 可以「重置」，运行后文件全没了

**现象**：遇到问题时照网上说的运行了 `wsl --unregister Ubuntu-26.04`，之后 Ubuntu 里的所有文件、装过的软件都不见了。

**原因**：`--unregister` 的意思是「注销这个发行版」，它会删掉这个发行版的 ext4.vhdx，也就是全部文件，而且不进回收站，无法恢复。

**处理步骤**：

1. 如果之前用第 6 章的方法做过备份（`wsl --export`），可以用 `wsl --import` 还原。
2. 没有备份的话，文件无法找回，只能重新 `wsl --install Ubuntu-26.04`，从第 4 章开始。

**怎样算处理好**：从备份还原后，`ls ~` 能看到原来的文件。

**怎样预防**：运行任何带 `--unregister` 的命令前，先按第 6 章做一次备份；网上的「重置」办法先弄清它是什么意思再用。

---

## 🎯 动手练习

### 练习 1：不进入 Ubuntu，管理 Ubuntu

在普通 PowerShell 里，依次用命令完成：

1. 不进入 Ubuntu，在 Ubuntu 里运行 `cat /etc/os-release`，看到 Ubuntu 的版本信息。
2. 确认 Ubuntu-26.04 现在是 `Running`。
3. 让它停下来，并确认变成了 `Stopped`。

**验收标准**：第 1 步显示出 `PRETTY_NAME="Ubuntu 26.04.1 LTS"` 等内容；第 2、3 步 `wsl -l -v` 分别显示 `Running` 和 `Stopped`。

### 练习 2：两个方向交换文件

1. 在 Ubuntu 里建一个文件 `~/ubuntu-note.txt`，内容随意，然后在 Windows 的文件资源管理器里打开它。
2. 在 Windows 上建一个文件夹 `C:\wsl-share`，放一个 `note.txt` 进去，然后在 Ubuntu 里把它复制到 `~`。

**验收标准**：第 1 题在 Windows 记事本里看到了你写的内容；第 2 题在 Ubuntu 里 `ls ~` 能看到 `note.txt`，`cat ~/note.txt` 能看到内容。

卡住了看文末参考答案。

---

## 📌 一句话总结

Ubuntu 账号是首次设置时新建的，和 Windows 无关；wsl 命令在 PowerShell 里管发行版，/mnt/c 和 \\wsl.localhost 连通两边的文件。

## 参考资料

- [Set up a WSL development environment | Microsoft Learn](https://learn.microsoft.com/en-us/windows/wsl/setup/environment)（建用户和密码、忘记密码用 `wsl -u root` 重置）
- [Basic commands for WSL | Microsoft Learn](https://learn.microsoft.com/en-us/windows/wsl/basic-commands)（`-l -v`、`-d`、`-u`、`-t`、`--shutdown`、`--unregister`）
- [Working across file systems | Microsoft Learn](https://learn.microsoft.com/en-us/windows/wsl/filesystems)（`\\wsl$`、`explorer.exe .`、`/mnt/c`）

## 下一章

第 6 章讲练习环境的配置和备份：`/etc/wsl.conf` 里能设置什么，怎样用 `wsl --export` 把整个 Ubuntu 备份成一个文件，练坏了怎样一条命令还原。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1

```
PS C:\Users\zhang> wsl -d Ubuntu-26.04 -- cat /etc/os-release
PRETTY_NAME="Ubuntu 26.04.1 LTS"
NAME="Ubuntu"
VERSION_ID="26.04"
……
PS C:\Users\zhang> wsl -l -v
  NAME            STATE           VERSION
* Ubuntu-26.04    Running         2
PS C:\Users\zhang> wsl -t Ubuntu-26.04
操作成功完成。
PS C:\Users\zhang> wsl -l -v
  NAME            STATE           VERSION
* Ubuntu-26.04    Stopped         2
```

（⚠ 未实机验证。）

思路：`wsl -d 发行版 -- 命令` 在里面运行一条命令就出来，但发行版因此启动了，所以随后是 `Running`；`wsl -t` 让它马上停止。

### 练习 2

第 1 题：

```
zhang@ZHANG-PC:~$ echo "我的第一条笔记" > ~/ubuntu-note.txt
zhang@ZHANG-PC:~$ explorer.exe .
```

在弹出的文件资源管理器里双击 `ubuntu-note.txt`。

第 2 题：在 Windows 上建好 `C:\wsl-share\note.txt` 后，在 Ubuntu 里：

```
zhang@ZHANG-PC:~$ cp /mnt/c/wsl-share/note.txt ~/
zhang@ZHANG-PC:~$ ls ~
ch03  hello.txt  note.txt  ubuntu-note.txt  win.txt
zhang@ZHANG-PC:~$ cat ~/note.txt
```

（⚠ 未实机验证。`ls ~` 的结果取决于你前面做过哪些练习。）

思路：Windows 看 Ubuntu 走 `\\wsl.localhost\Ubuntu-26.04`，Ubuntu 看 Windows 走 `/mnt/c`；`C:\wsl-share` 在 Ubuntu 里就是 `/mnt/c/wsl-share`。
