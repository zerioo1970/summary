# 第 39 章 实时监控：top 的每一行和 htop

> 所属部分：第八部分 进程管理和服务　·　预计用时：45 分钟（阅读 25 分钟 + 动手 20 分钟）

## 这一章学什么

第 38 章的 ps 是「拍一张照片」：运行的那一刻是什么样子就显示什么样子。服务器变慢时，你想看的是**此刻**谁在占 CPU、内存还剩多少、情况是在变好还是变坏，这需要一直刷新的「监控画面」。`top` 就是这样的工具，它每 3 秒刷新一次，是排查性能问题时最先打开的命令。

这一章讲：

- top 屏幕上每一行、每一列的意思：load average、CPU 的 us/sy/id/wa、内存的 free/avail、进程的 VIRT/RES/SHR。
- top 里常用的按键：按内存排序、显示每个核心、结束进程。
- htop：更直观、更好用的 top。

学完这一章，你能做到：

- 打开 top，说出机器现在忙不忙、忙在 CPU 还是磁盘、内存够不够。
- 在 top 里找到最占 CPU、最占内存的进程并结束它。

本章有三个新概念：负载（load average）、CPU 时间的分类、物理内存和虚拟内存（RES 和 VIRT）。

## 开始之前

- 第 38 章讲了 %CPU、%MEM、RSS、STAT；第 24 章讲了 `&` 和 kill。
- 本章同样用 `yes > /dev/null`（占 CPU）和申请 200 MB 内存的 python3 来模拟忙碌的程序（第 38 章开头）。

> 实测说明：本章的输出是在 Ubuntu 官方 26.04.1 WSL 安装包里，以用户 zhang 实测的，top、htop 的画面是在伪终端里截下的文字。写作环境的 top 头部显示的是**宿主机**的情况（8 个 CPU 核心、31 GB 内存），你的 WSL 会按你电脑的配置显示；进程列表里写作工具自己的几个进程已经删去。htop 默认没有装，为了实测临时装了 htop 3.4.1。

---

## 39.1 top 的屏幕

### 原理

**top 每隔 3 秒重新读一遍 `/proc`（第 37 章），刷新屏幕。** 屏幕分成两部分：上面 5 行是整台机器的概况，下面是进程列表，默认按 %CPU 从高到低排。

![top 的屏幕：上面 5 行依次是时间和负载、进程数、CPU、内存、交换空间；下面是进程列表，列出 PID、USER、PR、NI、VIRT、RES、SHR、S、%CPU、%MEM、TIME+、COMMAND](images/ch39-01-top的屏幕.png)

*图 39-1　top 屏幕的两部分（示意图，内容是实测的）*

### 执行步骤

> 执行位置：`~`。

#### 第 1 步　准备两个忙碌的进程，打开 top

```
zhang@ZHANG-PC:~$ yes > /dev/null &
zhang@ZHANG-PC:~$ python3 -c 'x = bytearray(200*1024*1024); import time; time.sleep(600)' &
zhang@ZHANG-PC:~$ top
```

屏幕变成这样，每 3 秒刷新一次：

```
top - 08:38:11 up  3:33,  0 users,  load average: 0.38, 0.30, 0.29
Tasks:   8 total,   2 running,   6 sleeping,   0 stopped,   0 zombie
%Cpu(s):  4.4 us,  8.8 sy,  0.0 ni, 83.0 id,  0.0 wa,  0.0 hi,  3.8 si,  0.0 st
MiB Mem :  31560.2 total,  23254.1 free,   2565.1 used,   6241.9 buff/cache
MiB Swap:   2048.0 total,   2048.0 free,      0.0 used.  28995.1 avail Mem

    PID USER      PR  NI    VIRT    RES    SHR S  %CPU  %MEM     TIME+ COMMAND
     58 zhang     20   0   16108   6592   5428 R 100.0   0.0   0:05.20 yes
     55 zhang     20   0    8132   5524   3484 R   0.3   0.0   0:00.01 top
     60 zhang     20   0  220836 214384   6624 S   0.0   0.7   0:00.09 python3
```

第一行：现在是 08:38:11，已经开机 3 小时 33 分（`up 3:33`），然后是负载（39.2 节）。第二行：一共 8 个进程，2 个在运行（yes 和 top），6 个在等待。

进程列表的列和 ps 差不多：

| 列 | 含义 |
|---|---|
| `PR`、`NI` | 优先级和 nice 值（第 42 章） |
| `VIRT`、`RES`、`SHR` | 虚拟内存、实际占用的物理内存、其中共享的部分，单位 KB（39.4 节） |
| `S` | 状态，和 ps 的 STAT 一样（第 40 章） |
| `%CPU` | **最近 3 秒**占用一个核心的百分比，这一点和 ps 不同（第 38 章） |
| `TIME+` | 累计 CPU 时间，精确到百分之一秒 |

**看到什么算做对**：yes 在第一行，%CPU 接近 100。

---

## 39.2 load average：机器有多忙

### 原理

**负载（load）是「正在用 CPU 的进程数 + 排队等 CPU 的进程数 + 正在等磁盘的进程数」。** load average 的三个数字是它在最近 1 分钟、5 分钟、15 分钟的平均值。

![load average：三个数字是 1、5、15 分钟的平均值；和 CPU 核心数比较，小于核心数不忙，约等于刚好用满，大于说明在排队；实测启动两个 yes 一分钟后从 0.61 升到 1.79](images/ch39-02-load-average.png)

*图 39-2　怎样看 load average（示意图，数字是实测的）*

负载要和 **CPU 核心数**比较才有意义：同样是 4，在 8 核的机器上只用了一半，在 2 核的机器上已经有一半的进程在排队了。

### 执行步骤

#### 第 1 步　看核心数和负载

```
zhang@ZHANG-PC:~$ nproc
8
zhang@ZHANG-PC:~$ uptime
 08:38:55 up  3:33,  0 users,  load average: 0.66, 0.39, 0.32
zhang@ZHANG-PC:~$ cat /proc/loadavg
0.66 0.39 0.32 1/1005 40
```

`nproc` 是核心数（写作环境是 8，你的 WSL 默认能用你电脑的全部核心）。`uptime` 就是 top 的第一行。负载的数字来自 `/proc/loadavg`。

#### 第 2 步　让负载升上去

```
zhang@ZHANG-PC:~$ uptime
 08:39:03 up  3:33,  0 users,  load average: 0.61, 0.38, 0.31
zhang@ZHANG-PC:~$ yes > /dev/null & yes > /dev/null & sleep 60; uptime
 08:40:03 up  3:34,  0 users,  load average: 1.79, 0.75, 0.45
zhang@ZHANG-PC:~$ kill %1 %2
```

两个 yes 一直在用 CPU，1 分钟后第一个数字从 0.61 升到了 1.79，逐渐接近 2；5 分钟、15 分钟的值涨得慢。**1 分钟的值明显大于 15 分钟的值，说明负载正在上升**；反过来说明高峰正在过去。

**看到什么算做对**：第一个数字明显变大，接近 2。

### 反例：负载高就认为是 CPU 不够

负载里也算了等磁盘的进程。如果负载很高，但 CPU 一行的 `id`（空闲）也很高、`wa` 很高，说明 CPU 其实闲着，进程都在等磁盘，换更快的 CPU 没有用（第 44 章）。

---

## 39.3 CPU 一行：时间花在了哪里

### 原理

![%Cpu(s) 一行：us 运行程序代码，sy 内核替程序做事，ni 低优先级进程，id 空闲，wa 等磁盘，hi 和 si 中断，st 被宿主机占用；按 1 每个核心一行](images/ch39-03-CPU一行.png)

*图 39-3　CPU 一行每一项的含义（示意图）*

排查「机器慢」时，这一行主要看三个数：

- **id 低**：CPU 真的忙。再看进程列表里谁的 %CPU 高。
- **wa 高**：在等磁盘（第 44、60 章）。
- **st 高**：WSL 是一台运行在 Windows 上的虚拟机，Windows 这边很忙（比如在编译、在打游戏）时，分给 WSL 的 CPU 时间就少了。

### 执行步骤

在 top 里按 `1`：

```
%Cpu0  :  0.5 us,  1.0 sy,  0.0 ni, 72.5 id,  0.0 wa,  0.0 hi, 25.7 si,  0.3 st
%Cpu1  :  0.5 us,  0.8 sy,  0.0 ni, 77.6 id,  0.0 wa,  0.0 hi, 21.1 si,  0.0 st
……
%Cpu7  : 20.3 us, 69.0 sy,  0.0 ni, 10.7 id,  0.0 wa,  0.0 hi,  0.0 si,  0.0 st
```

每个核心一行（写作环境是 %Cpu0 到 %Cpu7）。yes 正在 Cpu7 上跑，它的 id 只有 10.7。yes 不停地往 `/dev/null` 写，每写一次都要内核帮忙，所以 sy（内核时间）比 us 还高。再按一次 `1` 恢复成一行。

**看到什么算做对**：能找到 id 最低的那个核心。

---

## 39.4 内存：还够不够用

### 原理

![内存行和 VIRT、RES、SHR：total、used、buff/cache、free、avail Mem、Swap 的含义，判断够不够看 avail Mem；python3 申请 200 MB 时 VIRT 220836、RES 214384、SHR 6624](images/ch39-04-内存和VIRT-RES-SHR.png)

*图 39-4　内存行和 VIRT、RES、SHR（示意图，数字是实测的）*

新手看到 `free` 很小常常会紧张。其实 Linux 会把暂时不用的内存拿来**缓存最近读过的文件**（`buff/cache`），下次再读就不用去磁盘了；程序需要内存时，缓存会马上让出来。所以：

- **判断内存够不够，看 `avail Mem`**：还能给程序用多少。
- **`Swap used` 持续增长**：内存不够了，系统把一部分内存挪到磁盘上，会变得很慢（第 44 章）。

进程的三个内存数字：

| 列 | 含义 | 看它的时候 |
|---|---|---|
| `VIRT` | 进程「申请」的全部地址空间，包括还没用的 | 一般不用看，它常常大得吓人 |
| `RES` | 实际占用的物理内存（就是 ps 的 RSS） | **判断谁占内存就看它** |
| `SHR` | RES 里和别的进程共用的部分，如公共的库文件 | 多个进程的 RES 相加时会重复算这部分 |

### 执行步骤

在 top 里按 `M`（大写）按内存排序：

```
    PID USER      PR  NI    VIRT    RES    SHR S  %CPU  %MEM     TIME+ COMMAND
     60 zhang     20   0  220836 214384   6624 S   0.0   0.7   0:00.09 python3
     58 zhang     20   0   16108   6592   5428 R 100.0   0.0   0:09.01 yes
     55 zhang     20   0    8132   5524   3484 R   0.0   0.0   0:00.01 top
```

python3 跳到了第一行，RES 约 209 MB。它的 %CPU 是 0：申请完内存以后就在 sleep，不占 CPU。**占 CPU 的和占内存的常常不是同一个进程**，排查时两个都要看。按 `P` 恢复按 CPU 排序。

**看到什么算做对**：按 M 以后 python3 在第一行。

---

## 39.5 top 的常用按键

### 原理

![top 常用按键：q 退出、P 按 CPU 排序、M 按内存排序、1 显示每个核心、c 显示完整命令、u 只看某用户、k 结束进程、空格刷新、h 帮助；启动参数 -o、-u、-b -n 1](images/ch39-05-top常用按键.png)

*图 39-5　top 运行时的常用按键（示意图）*

### 执行步骤

#### 第 1 步　显示完整命令

按 `c`，COMMAND 列从程序名变成完整的命令行（太长的在右边截断，末尾显示 `+`）：

```
     60 zhang     20   0  220836 214384   6624 S   0.0   0.7   0:00.09 python3+
```

两个 python3 的时候，按 c 才能分清谁是谁。

#### 第 2 步　在 top 里结束进程

按 `k`，屏幕第 6 行出现提示：

```
PID to signal/kill [default pid = 60]
```

默认是列表最上面的那个进程。输入要结束的 PID（这里直接回车，结束 yes，它现在在最上面），又出现：

```
Send pid 60 signal [15/sigterm]
```

问你发哪个信号，默认 15（正常结束，第 41 章），再回车。3 秒后刷新，yes 不见了，CPU 一行的 id 回到了 97.9：

```
Tasks:   8 total,   1 running,   7 sleeping,   0 stopped,   0 zombie
%Cpu(s):  0.9 us,  0.5 sy,  0.0 ni, 97.9 id,  0.0 wa,  0.0 hi,  0.8 si,  0.0 st
```

（这一步是单独实测的，yes 的 PID 是 60。）按 `Esc` 可以取消 k 的提示。

#### 第 3 步　退出，以及不进入界面的用法

按 `q` 退出。

```
zhang@ZHANG-PC:~$ top -b -n 1 -o %CPU | head -n 9
top - 08:38:58 up  3:33,  0 users,  load average: 0.66, 0.39, 0.32
Tasks:   7 total,   2 running,   5 sleeping,   0 stopped,   0 zombie
%Cpu(s):  6.7 us,  5.6 sy,  0.0 ni, 76.4 id,  0.0 wa,  0.0 hi, 11.2 si,  0.0 st
MiB Mem :  31560.2 total,  23455.2 free,   2360.4 used,   6245.5 buff/cache
MiB Swap:   2048.0 total,   2048.0 free,      0.0 used.  29199.8 avail Mem

    PID USER      PR  NI    VIRT    RES    SHR S  %CPU  %MEM     TIME+ COMMAND
     41 zhang     20   0   16108   6752   5604 R 100.0   0.0   0:02.19 yes
```

| 参数 | 作用 |
|---|---|
| `-b` | batch 模式：不进入交互界面，直接输出文字 |
| `-n 1` | 只刷新 1 次就结束 |
| `-o %CPU` | 按这一列排序，`-o %MEM` 按内存 |

这样 top 的输出就能接管道、存进文件（比如定时记录下来，第 77 章），在「服务器半夜变慢、第二天早上想知道当时发生了什么」时很有用。

最后结束 python3：`kill %2`（或者 `pkill -f bytearray`，第 41 章）。

**看到什么算做对**：`top -b -n 1` 输出后回到了提示符。

---

## 39.6 htop

### 原理

**htop 是 top 的增强版**：CPU、内存用彩色条形图显示，可以用上下键选中进程，底部一直显示功能键提示。它不是默认安装的：

```
zhang@ZHANG-PC:~$ sudo apt install htop
zhang@ZHANG-PC:~$ htop
```

![htop 的界面：顶部 CPU、Mem、Swp 条形图和任务数、负载、开机时间，下面是进程列表，底部是 F1 到 F10 的功能键；比 top 好用的地方：彩色条形图、按键提示、上下键选中进程](images/ch39-06-htop.png)

*图 39-6　htop 的界面（示意图，文字是实测的，实际是彩色的）*

### 执行步骤

| 按键 | 作用 |
|---|---|
| ↑ ↓ | 选中一个进程 |
| F3 或 `/` | 搜索：输入名字，跳到那个进程 |
| F4 或 `\` | 筛选：只显示名字里有这些字的进程 |
| F5 或 `t` | 树形显示（像 pstree） |
| F6 | 选择按哪一列排序；也可以直接按 `P`、`M` |
| F9 或 `k` | 结束选中的进程，先让你选信号 |
| F10 或 `q` | 退出 |

实测按 F3 后底部变成 `F3Next  S-F3Prev   EscCancel    Search:`，输入名字即可。Windows 终端里 F1、F10 等键可能被终端自己占用（比如 F11 是全屏），这时用后面的字母键（⚠ 未实机验证具体哪些键被占用）。

**看到什么算做对**：htop 打开后能看到彩色的 CPU 和内存条形图，按 q 能退出。

不用时可以删掉：`sudo apt purge htop`。

---

## ⚠ 常见问题

### 问题 1：free 内存很少，以为内存不够了

**现象**：top 里 `free` 只有几百 MB，担心内存快用完了。

**原因**：空闲的内存被拿去做了文件缓存（buff/cache），这是正常的。

**处理步骤**：

1. 看 `avail Mem`：这才是还能用的。
2. 看 `Swap used`：没有持续增长就没问题。
3. 按 `M` 看有没有某个进程的 RES 异常大。

**怎样算处理好**：avail Mem 充足、Swap used 接近 0，就不用处理。

**怎样预防**：记住「看 avail，不看 free」。

### 问题 2：load average 很高，但 CPU 空闲很多

**现象**：负载是核心数的好几倍，机器很卡，但 CPU 一行的 id 还有 50% 以上。

**原因**：很多进程在等磁盘（或网络存储），wa 高、状态是 D 的进程多（第 40 章）。WSL 里访问 `/mnt/c` 下的 Windows 文件特别慢，大量读写 Windows 目录时常见（第 6 章）。

**处理步骤**：

1. 在 top 里看 `wa` 是不是高。
2. 看进程列表里 S 列是 D 的进程是谁。
3. 如果是在 `/mnt/c` 下读写大量文件，把工作目录移到 Linux 的家目录里。

**怎样算处理好**：wa 降下来，负载回落。

**怎样预防**：在 WSL 里处理大量文件时，放在 `~` 下面，不放在 `/mnt/c`。

### 问题 3：%CPU 超过 100%

**现象**：top 里某个进程的 %CPU 是 250.0。

**原因**：%CPU 是按「一个核心」算的，一个进程同时用 3 个核心就能到 300%。

**处理步骤**：

1. 这不是错误。和 `nproc` 对比，看它占了全部核心的多少。
2. 需要限制它的话，降低优先级（第 42 章）或者用服务的 `CPUQuota=`（第 46 章）。

**怎样算处理好**：知道它占了几个核心。

**怎样预防**：看 %CPU 时心里记着核心数。

### 问题 4：top 里找不到刚才那个进程

**现象**：进程很多，列表只显示一屏，想看的进程不在里面。

**原因**：top 只显示排序靠前、一屏放得下的那些。

**处理步骤**：

1. 按 `u` 输入用户名，只看这个用户的。
2. 按 `o`，输入 `COMMAND=名字` 回车筛选（实测 `COMMAND=yes` 后列表里只剩 yes），按 `=` 取消筛选；或者用 htop 的 F4。
3. 知道名字时，直接 `top -p $(pgrep -d, 名字)` 只监控这几个进程（`-d,` 让 pgrep 用逗号分隔）。

**怎样算处理好**：屏幕上只剩你关心的进程。

**怎样预防**：关心的进程固定时，用 `top -p PID`。

### 问题 5：在 WSL 里看到的内存和 Windows 任务管理器对不上

**现象**：top 里 total 是 16 GB，而电脑有 32 GB；或者 Windows 任务管理器里 Vmmem（VmmemWSL）占了很多内存，WSL 里的 used 却很小。

**原因**：WSL 是一台虚拟机，默认最多用 Windows 一半的内存；Linux 的文件缓存也算在 Vmmem 的占用里，从 Windows 这边看就像 WSL 占了很多内存（⚠ 未实机验证具体显示）。

**处理步骤**：

1. 在 WSL 里看 avail Mem 判断够不够。
2. 需要调整 WSL 能用的内存上限，改 Windows 上的 `.wslconfig`（第 6 章）。

**怎样算处理好**：清楚两边各自表示什么。

**怎样预防**：WSL 里的内存问题在 WSL 里看，Windows 的内存问题在任务管理器里看。

---

## 🎯 动手练习

### 练习 1：在 top 里找出并结束占 CPU 的进程

1. 在后台启动 `yes > /dev/null` 和占 200 MB 内存的 python3。
2. 打开 top，说出此刻 CPU 最空闲和最忙的核心分别是哪个（按 1）。
3. 按内存排序，确认 python3 在第一行，然后再按 CPU 排序。
4. 在 top 里用 k 结束 yes，看 CPU 的 id 回升。退出 top，结束 python3。

**验收标准**：结束 yes 后 Tasks 行的 running 少了 1，%Cpu(s) 的 id 明显回升；最后 `jobs` 没有输出。

### 练习 2：保存一份 top 快照

1. 用 top 的 batch 模式，把此刻按内存排序的情况保存到 `~/ch39/top.txt`。
2. 只显示这个文件的前 5 行（机器概况）。
3. 用 uptime 看负载，和文件第一行比较。

**验收标准**：`head -n 5 ~/ch39/top.txt` 显示 top、Tasks、%Cpu(s)、MiB Mem、MiB Swap 五行；uptime 的 load average 和文件第一行的格式一样。

卡住了看文末参考答案。

---

## 📌 一句话总结

top 每 3 秒刷新：load average 要和 `nproc` 比，CPU 行看 id（空闲）、wa（等磁盘）、st（被宿主机占用），内存看 avail Mem 而不是 free，进程看 RES 而不是 VIRT；按 P、M 排序，1 看每个核心，c 看完整命令，k 结束进程，q 退出；`top -b -n 1` 可以接管道保存；htop 更直观，需要另外安装。

## 参考资料

- [top(1) - Linux manual page](https://man7.org/linux/man-pages/man1/top.1.html)
- [htop - an interactive process viewer](https://htop.dev/)

## 下一章

第 40 章讲进程的状态：top 的 S 列和 ps 的 STAT 列里 R、S、D、Z、T 分别是什么意思，僵尸进程和孤儿进程是怎样产生的，遇到了怎样处理。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1

```
zhang@ZHANG-PC:~$ yes > /dev/null &
zhang@ZHANG-PC:~$ python3 -c 'x = bytearray(200*1024*1024); import time; time.sleep(600)' &
zhang@ZHANG-PC:~$ top
```

在 top 里依次：按 `1` 找 id 最低（最忙，yes 所在）和最高（最闲）的核心，再按 `1` 恢复；按 `M`，python3 在第一行；按 `P` 恢复；按 `k`，输入 yes 的 PID（它在按 CPU 排序时的第一行，直接回车就行），再回车确认信号 15；等 3 秒看 Tasks 行从 `2 running` 变成 `1 running`，id 回升；按 `q` 退出。

```
zhang@ZHANG-PC:~$ kill %2
zhang@ZHANG-PC:~$ jobs
zhang@ZHANG-PC:~$
```

（实测画面见 39.3–39.5 节。）yes 在 top 里被结束后，bash 会在下一个提示符前提示 `Terminated`。

### 练习 2

```
zhang@ZHANG-PC:~$ mkdir -p ~/ch39
zhang@ZHANG-PC:~$ top -b -n 1 -o %MEM > ~/ch39/top.txt
zhang@ZHANG-PC:~$ head -n 5 ~/ch39/top.txt
top - 08:38:58 up  3:33,  0 users,  load average: 0.66, 0.39, 0.32
Tasks:   7 total,   2 running,   5 sleeping,   0 stopped,   0 zombie
%Cpu(s):  6.7 us,  5.6 sy,  0.0 ni, 76.4 id,  0.0 wa,  0.0 hi, 11.2 si,  0.0 st
MiB Mem :  31560.2 total,  23455.2 free,   2360.4 used,   6245.5 buff/cache
MiB Swap:   2048.0 total,   2048.0 free,      0.0 used.  29199.8 avail Mem
zhang@ZHANG-PC:~$ uptime
 08:38:55 up  3:33,  0 users,  load average: 0.66, 0.39, 0.32
```

（实测，数字取决于你的机器。）top 的第一行和 uptime 的输出是一样的信息。用 `>` 重定向时 top 必须加 `-b`：实测不加 `-b` 的 `top -n 1 > 文件`，文件是空的，退出码 1。
