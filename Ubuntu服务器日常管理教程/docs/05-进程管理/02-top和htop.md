# 第 5-2 章 实时查看进程：top 和 htop

## 这一章解决什么问题

上一章的 `ps` 拍一张照片就结束。服务器"现在"很卡时，你想看的是一段时间里的变化：此刻谁在占 CPU、内存还剩多少、系统忙不忙。这就是 `top` 和 `htop` 的用途，相当于 Windows 的任务管理器。

这一章先看懂 `top` 最上面五行（负载、任务数、CPU、内存、交换区），这几行是判断"服务器忙不忙、缺不缺内存"的依据；然后学会在 `top` 里按 CPU、内存排序，只看某个用户，显示完整命令；再用 `htop` 的树形视图、搜索和筛选；最后弄清进程状态 R、S、D、Z、T 各是什么，以及僵尸进程为什么"杀不掉"。

## 开始之前

- 前面你已经会了：`ps aux` 每一列的意思、`pgrep`、PID 和父进程（第 5-1 章），后台运行 `&`（第 5-1 章用过），nginx 和 shopapp 服务（第 4 部分）。
- 需要的环境：`ssh web01` 登录服务器。`htop` 是 `ubuntu-server` 自带的（第 3-4 章卸载它时会连带卸掉 ubuntu-server），实测 `htop --version` 输出 `htop 3.4.1`。
- 本章的新概念有三个：**负载**（load average）、**内存的 used、buff/cache 和 available**、**进程状态**（R、S、D、Z、T）。

> **关于本章的实测**：和上一章一样，测试环境里启动了 rsyslog、cron、nginx、shopapp 模拟一台运行中的服务器，`top`、`htop` 的画面是在伪终端里实际运行后截取的文字。为了让画面里有东西可看，测试时用 `yes > /dev/null &` 制造了一个占满 CPU 的进程，还故意造了一个僵尸进程（5-2.5 会讲怎么造）。和你的服务器相比有几处不同：
>
> 1. 测试机有 8 个 CPU、约 30 GB 内存，你的虚拟机是第 1-1 章设的 2 核、4 GB 左右，数字会小得多，`%MEM` 也不会全是 `0.0`。
> 2. 进程号很小，PID 1 是测试工具 `bwrap`，没有 `systemd`（见第 5-1 章开头的说明）；`0 users` 是因为测试环境没有登录记录，你 ssh 登录后会显示 `1 user`。
> 3. 测试环境里 htop 显示 `yes` 的 `CPU%` 是 11% 左右，而 `top` 是 100%，这是测试环境的计数方式造成的；真机上两者应该一致（⚠ 未实机验证）。
> 4. 负载的数字来自测试机本身（它同时在跑别的东西），只用来说明怎么读。

---

## 5-2.1 和 Windows 的对照

| 要做的事 | Windows Server | Ubuntu Server |
|---|---|---|
| 实时看进程 | 任务管理器 →"进程"或"详细信息" | `top`、`htop` |
| 看 CPU、内存总体使用 | 任务管理器 →"性能" | `top`、`htop` 最上面几行 |
| 按 CPU、内存排序 | 点列标题 | `top` 里按 `P`、`M`；`htop` 里按 `F6` 或点列标题 |
| 看每个 CPU 核心 | "性能"→ CPU → 右键"将图形更改为逻辑处理器" | `top` 里按 `1`；`htop` 默认显示 |
| 看进程树 | 任务管理器没有（Process Explorer 有） | `htop` 里按 `F5` |
| 结束进程 | 右键 →"结束任务" | `top` 里按 `k`、`htop` 里按 `F9`（下一章讲） |
| "系统忙不忙"的指标 | CPU 使用率百分比 | CPU 使用率 + **负载**（Windows 上没有对应的数） |

---

## 5-2.2 启动 top，看懂最上面五行

### 步骤 1：制造一点 CPU 占用（可选）

服务器空闲时 `top` 里几乎全是 0，不好看。可以先启动一个占满一个 CPU 核心的程序，看完再结束它：

```bash
ubuntu@web01:~$ yes > /dev/null &
```

`yes` 不停地输出字母 y，`> /dev/null` 把输出丢掉（第 2-5 章），它就会一直占着 CPU。**练习完一定要 `pkill yes`**，否则它会一直占着一个核心。

### 步骤 2：运行 top

```bash
ubuntu@web01:~$ top
```

实测画面（前 15 行）：

```text
top - 09:16:46 up  1:05,  0 users,  load average: 0.47, 0.36, 0.29
Tasks:  21 total,   2 running,  18 sleeping,   0 stopped,   1 zombie
%Cpu(s):  1.0 us, 12.3 sy,  0.0 ni, 77.5 id,  0.0 wa,  0.0 hi,  9.3 si,  0.0 st
MiB Mem :  31560.2 total,  22168.1 free,   2439.4 used,   7451.6 buff/cache
MiB Swap:   2048.0 total,   2048.0 free,      0.0 used.  29120.8 avail Mem

    PID USER      PR  NI    VIRT    RES    SHR S  %CPU  %MEM     TIME+ COMMAND
     57 ubuntu    20   0   18676   8316   6092 R 100.0   0.0   0:07.77 yes
      1 root      20   0    3776    148      0 S   0.0   0.0   0:00.00 bwrap
      2 root      20   0    8492   4800   4304 S   0.0   0.0   0:00.00 su
      5 syslog    20   0  222584   3436   2948 S   0.0   0.0   0:00.00 rsyslogd
     10 root      20   0    4464   2212   2000 S   0.0   0.0   0:00.00 cron
     12 root      20   0   14860   1480      0 S   0.0   0.0   0:00.00 nginx
     13 www-data  20   0   16832   4800   3076 S   0.0   0.0   0:00.00 nginx
     14 www-data  20   0   16832   4800   3076 S   0.0   0.0   0:00.00 nginx
     15 www-data  20   0   16832   4800   3076 S   0.0   0.0   0:00.00 nginx
```

画面每 3 秒刷新一次，按 `q` 退出。`yes` 排在第一位，`%CPU` 是 100.0：默认按 CPU 从高到低排序。

![top 的界面怎么看](image/5-2-01-top怎么看.png)

### 第 1 行：时间、运行时长、负载

```text
top - 09:16:46 up  1:05,  0 users,  load average: 0.47, 0.36, 0.29
```

| 部分 | 意思 |
|---|---|
| `09:16:46` | 现在的时间 |
| `up 1:05` | 开机运行了 1 小时 5 分钟（超过一天显示 `up 3 days, 2:10`）。突然变短说明服务器刚重启过 |
| `0 users` | 当前登录的人数 |
| `load average: 0.47, 0.36, 0.29` | **负载**：最近 1 分钟、5 分钟、15 分钟的平均值 |

这一行和 `uptime` 命令的输出一样：

```bash
ubuntu@web01:~$ uptime
 17:16:13 up  1:05,  0 users,  load average: 0.52, 0.36, 0.29
```

（实测。）

### 负载是什么

![负载是什么](image/5-2-02-负载是什么.png)

**负载**（load average）：平均有多少个进程"正在用 CPU 或者在排队等着用 CPU"（还包括等磁盘的，5-2.5 讲）。可以把 CPU 核心想成银行窗口，负载就是"正在办业务 + 排队"的人数。

**负载要和 CPU 核心数比较才有意义**。先查有几个核心：

```bash
ubuntu@web01:~$ nproc
8
```

（实测，测试机 8 核；你的虚拟机按第 1-1 章设置，一般是 2。）

| 负载 ÷ 核心数 | 意思 | 例子（2 核） |
|---|---|---|
| 小于 0.7 | 空闲，有余量 | 负载 0.5 |
| 约等于 1 | 刚好用满，没人排队 | 负载 2.0 |
| 大于 1 | 有进程在排队，开始变慢 | 负载 4.0，相当于每个窗口前排着一个人 |

三个数一起看趋势：`1 分钟 > 15 分钟` 说明正在变忙；`1 分钟 < 15 分钟` 说明刚才忙、现在缓下来了。Windows 上没有对应的指标，任务管理器只显示 CPU 百分比。

### 第 2 行：任务数

```text
Tasks:  21 total,   2 running,  18 sleeping,   0 stopped,   1 zombie
```

总共 21 个进程：2 个正在运行（R），18 个在睡眠（S，等待中，正常），0 个暂停（T），1 个僵尸（Z）。这几个状态 5-2.5 详细讲。**`zombie` 不是 0 时要留意**。

### 第 3 行：CPU 时间花在哪里

```text
%Cpu(s):  1.0 us, 12.3 sy,  0.0 ni, 77.5 id,  0.0 wa,  0.0 hi,  9.3 si,  0.0 st
```

所有 CPU 核心加在一起平均，各项加起来约等于 100%：

| 项 | 意思 | 什么时候值得注意 |
|---|---|---|
| `us`（user） | 运行普通程序（nginx、Python、数据库） | 高说明程序在忙计算 |
| `sy`（system） | 内核在干活（读写文件、网络收发） | 持续很高可能是程序频繁调用系统功能 |
| `ni`（nice） | 运行降低了优先级的程序（第 5-5 章） | 备份等任务调低优先级后会显示在这里 |
| `id`（idle） | **空闲** | 越高越闲。`100 - id` 大致就是 CPU 使用率 |
| `wa`（iowait） | CPU 闲着、在等磁盘读写 | **高说明瓶颈在磁盘**，不在 CPU（第 5-6 章） |
| `hi`、`si` | 处理硬件中断、软中断（网卡收包等） | 一般很小 |
| `st`（steal） | 虚拟机被宿主机"偷走"的时间 | 在 VMware、云服务器上，高说明宿主机太忙，你的虚拟机抢不到 CPU |

测试机这里 `sy` 和 `si` 偏高，是因为 `yes` 不停地往 `/dev/null` 写，写操作要内核处理；`yes` 一个进程只能用 1 个核心，8 个核心平均下来 `id` 还有 77%。

按 `1` 可以展开成每个核心一行（实测，节选）：

```text
%Cpu0  :  1.2 us,  2.6 sy,  0.0 ni, 84.1 id,  0.0 wa,  0.0 hi, 12.1 si,  0.0 st
%Cpu1  :  2.2 us,  1.2 sy,  0.0 ni, 70.6 id,  0.0 wa,  0.0 hi, 26.0 si,  0.0 st
%Cpu2  :  0.9 us,  1.5 sy,  0.0 ni, 88.5 id,  0.0 wa,  0.0 hi,  9.1 si,  0.0 st
%Cpu3  :  1.6 us, 66.6 sy,  0.0 ni, 28.9 id,  0.0 wa,  0.0 hi,  2.9 si,  0.0 st
……（%Cpu4 到 %Cpu7 省略）
```

`%Cpu3` 的 `sy` 是 66.6，`yes` 当时主要在这个核心上运行。**平均值不高、但有一个核心满了**，常见于只能用一个核心的程序（比如一个卡住的 Python 进程），按 `1` 才看得出来。再按一次 `1` 收起。

### 第 4、5 行：内存和交换区

```text
MiB Mem :  31560.2 total,  22168.1 free,   2439.4 used,   7451.6 buff/cache
MiB Swap:   2048.0 total,   2048.0 free,      0.0 used.  29120.8 avail Mem
```

单位是 MiB（约等于 MB）。

| 项 | 意思 |
|---|---|
| `total` | 总内存 |
| `free` | 完全没用的内存 |
| `used` | 程序实际在用的 |
| `buff/cache` | 系统拿来缓存磁盘文件的。程序需要内存时，这部分**可以随时让出来** |
| `avail Mem`（在第 5 行末尾） | **还能给程序用的内存**，约等于 `free + 大部分 buff/cache`。**判断内存够不够看这个数** |
| `Swap` | 交换区：内存不够时，把暂时不用的内存内容挪到磁盘上。磁盘比内存慢得多 |

![内存的几项怎么分](image/5-2-03-内存怎么分.png)

Linux 会尽量把空闲内存拿去缓存文件，所以运行一段时间后 `free` 往往很小，这**不代表内存不够**。真正需要担心的是：`avail Mem` 很小，**并且** `Swap` 的 `used` 在持续增长，这时服务器会明显变慢（第 5-5、5-6 章）。

同样的数字可以用 `free -h` 看（实测）：

```bash
ubuntu@web01:~$ free -h
               total        used        free      shared  buff/cache   available
Mem:            30Gi       2.4Gi        21Gi        48Mi       7.3Gi        28Gi
Swap:          2.0Gi          0B       2.0Gi
```

`-h` 用 Gi、Mi 这样容易读的单位。`available` 列就是 top 的 `avail Mem`。

---

## 5-2.3 进程列表的列和常用按键

### 列的意思

```text
    PID USER      PR  NI    VIRT    RES    SHR S  %CPU  %MEM     TIME+ COMMAND
     57 ubuntu    20   0   18676   8316   6092 R 100.0   0.0   0:07.77 yes
```

| 列 | 意思 | 对应 `ps aux` 的 |
|---|---|---|
| `PR`、`NI` | 优先级、nice 值（第 5-5 章） | — |
| `VIRT` | 虚拟内存（KB），一般不看 | `VSZ` |
| `RES` | **实际占用的物理内存**（KB） | `RSS` |
| `SHR` | RES 里和别的进程共享的部分（共用的库） | — |
| `S` | 状态（5-2.5） | `STAT` |
| `%CPU` | **最近一次刷新间隔里**占用的 CPU | `%CPU`（但 ps 的是从启动到现在的平均） |
| `TIME+` | 累计用的 CPU 时间，精确到百分之一秒 | `TIME` |

`%CPU` 是按**一个核心**算的：一个进程占满一个核心是 100%，多线程的程序占满 4 个核心会显示 400%。所以看到超过 100% 不是出错了。

### 常用按键

在 `top` 运行时直接按（区分大小写）：

| 按键 | 作用 |
|---|---|
| `P` | 按 CPU 排序（默认） |
| `M` | 按内存排序 |
| `1` | 展开 / 收起每个 CPU 核心 |
| `u` | 只看某个用户的进程：屏幕上出现 `Which user (blank for all)`，输入用户名回车；直接回车恢复显示所有人 |
| `c` | 显示完整命令行 / 只显示程序名 |
| `k` | 结束进程（下一章讲），出现提示后按 `Esc` 取消 |
| `q` | 退出 |

按 `M` 后（实测）：

```text
    PID USER      PR  NI    VIRT    RES    SHR S  %CPU  %MEM     TIME+ COMMAND
     25 shopapp   20   0   30624  19240  10028 S   0.0   0.1   0:00.02 python3
     57 ubuntu    20   0   18676   8316   6092 R 100.0   0.0   0:15.25 yes
     61 ubuntu    20   0   17648   6864   5680 S   0.0   0.0   0:00.00 sleep
     27 ubuntu    20   0    5808   5388   3728 S   0.0   0.0   0:00.03 bash
```

`RES` 最大的 shopapp 排到了第一。

按 `u`，输入 `shopapp` 回车后（实测）：

```text
    PID USER      PR  NI    VIRT    RES    SHR S  %CPU  %MEM     TIME+ COMMAND
     25 shopapp   20   0   30624  19240  10028 S   0.0   0.1   0:00.02 python3
```

只剩 shopapp 的进程。

按 `c` 后，`COMMAND` 列显示完整命令（实测，节选）：

```text
     27 ubuntu    20   0    5808   5388   3728 S   0.0   0.0   0:00.03 -bash
     61 ubuntu    20   0   17648   6864   5680 S   0.0   0.0   0:00.00 sleep 300
     62 ubuntu    20   0       0      0      0 Z   0.0   0.0   0:00.00 [sleep] <defunct>
```

有好几个 `python3` 时，`c` 能看出哪个是 `app.py`。

按 `k` 后，列表上方出现提示（实测）：

```text
PID to signal/kill [default pid = 25]
```

方括号里是列表第一行的进程号，直接回车就会向它发信号。**现在按 `Esc` 取消**，下一章再讲怎么正确地结束进程。

### 启动时就带上设置

不用进去再按键，命令行直接指定（全部实测）：

| 命令 | 作用 |
|---|---|
| `top -o %MEM` | 按内存排序启动 |
| `top -u shopapp` | 只看 shopapp 的进程 |
| `top -d 1` | 每 1 秒刷新一次（默认 3 秒） |
| `top -b -n 1` | **批处理模式**：不进入交互画面，输出一次就退出，可以重定向到文件 |

批处理模式适合留证据。服务器出问题时，先存一份快照，之后慢慢分析（实测）：

```bash
ubuntu@web01:~$ mkdir -p ~/logs
ubuntu@web01:~$ top -b -n 1 > ~/logs/top-snap.txt
ubuntu@web01:~$ head -5 ~/logs/top-snap.txt
top - 17:19:01 up  1:07,  0 users,  load average: 0.96, 0.62, 0.40
Tasks:  23 total,   2 running,  20 sleeping,   0 stopped,   1 zombie
%Cpu(s):  1.1 us, 11.2 sy,  0.0 ni, 77.5 id,  0.0 wa,  0.0 hi, 10.1 si,  0.0 st
MiB Mem :  31560.2 total,  22173.0 free,   2428.0 used,   7458.0 buff/cache
MiB Swap:   2048.0 total,   2048.0 free,      0.0 used.  29132.2 avail Mem
```

在脚本和 cron 里用 `top`（第 4-3 章）也**必须加 `-b`**：那里没有终端，交互模式无法运行。

---

## 5-2.4 htop：更好用的 top

```bash
ubuntu@web01:~$ htop
```

实测画面（100 列宽的终端，节选）：

```text
  CPU[|||||||||||                          22.8%] Tasks: 21, 3 thr, 0 kthr; 1 running
  Mem[||||||                         1.93G/30.8G] Load average: 0.96 0.55 0.37
  Swp[                                  0K/2.00G] Uptime: 01:07:05

  [Main] [I/O]
    PID USER       PRI  NI  VIRT   RES   SHR S  CPU% MEM%   TIME+  Command
     57 ubuntu      20   0 18676  8388  6172 R  11.6  0.0  0:10.21 yes
      1 root        20   0  3776   148     0 S   0.0  0.0  0:00.00 bwrap --bind /projects/sandbox/.t
      2 root        20   0  8492  4844  4348 S   0.0  0.0  0:00.00 su - ubuntu
      5 syslog      20   0  217M  3476  2992 S   0.0  0.0  0:00.00 rsyslogd -iNONE
      6 syslog      20   0  217M  3476     0 S   0.0  0.0  0:00.00 rsyslogd -iNONE
      7 syslog      20   0  217M  3476     0 S   0.0  0.0  0:00.00 rsyslogd -iNONE
      9 syslog      20   0  217M  3476     0 S   0.0  0.0  0:00.00 rsyslogd -iNONE
     10 root        20   0  4464  2216  2004 S   0.0  0.0  0:00.00 cron
     12 root        20   0 14860  1480     0 S   0.0  0.0  0:00.00 nginx: master process nginx
     13 www-data    20   0 16832  4748  3028 S   0.0  0.0  0:00.00 nginx: worker process
……
F1Help  F2Setup F3SearchF4FilterF5Tree  F6SortByF7Nice -F8Nice +F9Kill  F10Quit
```

（测试截取的文字里个别行的对齐被打乱了，这里整理了空格，内容没有改动。）

和 top 比：

| | top | htop |
|---|---|---|
| CPU、内存 | 数字 | 彩色条形图 + 数字；CPU 默认每个核心一条（测试机 8 核时合成了一条，你的 2 核虚拟机会显示 `0[…]`、`1[…]` 两条，⚠ 未实机验证） |
| 命令 | 默认只显示程序名 | 默认显示完整命令 |
| 操作 | 记字母键 | 底部有功能键提示，还能用鼠标点 |
| 树形视图 | 没有 | `F5` |
| 系统自带 | 所有 Linux 都有 | Ubuntu Server 自带；有的系统要另装 |

**rsyslogd 出现了 4 行（5、6、7、9）**：htop 默认把每个**线程**也显示成一行（上一章 `pstree` 里花括号的 `{rsyslogd}`）。它们的内存数字一样，因为线程共用同一个进程的内存，不要把它们加起来算。顶部 `Tasks: 21, 3 thr` 里的 `3 thr` 就是这 3 个线程。在 htop 里按 `H` 可以隐藏它们（⚠ 未实机验证）。

### 常用按键

| 按键 | 作用 |
|---|---|
| `F5` | 树形视图 / 列表视图切换 |
| `F3` 或 `/` | 搜索：输入关键字，光标跳到第一个匹配的进程，再按 `F3` 跳到下一个 |
| `F4` 或 `\` | 筛选：只显示命令里包含关键字的进程 |
| `u` | 只看某个用户：左边出现用户列表，上下键选中后回车 |
| `F6` | 选择按哪一列排序；`P`、`M` 和 top 一样 |
| `F9` | 结束进程（下一章讲） |
| `F10` 或 `q` | 退出 |

### 树形视图（F5）

实测（节选）：

```text
    PID USER       PRI  NI  VIRT   RES   SHR S  CPU% MEM%   TIME+  Command
      1 root        20   0  3776   148     0 S   0.0  0.0  0:00.00 bwrap --bind /projects/sandbox/.t
      2 root        20   0  8492  4844  4348 S   0.0  0.0  0:00.00 `- su - ubuntu
     27 ubuntu      20   0  5808  5384  3724 S   0.0  0.0  0:00.03 |  `- -bash
     57 ubuntu      20   0 18676  8388  6172 R  11.5  0.0  0:14.17 |     `- yes
     61 ubuntu      20   0 17648  6776  5568 S   0.0  0.0  0:00.00 |     `- sleep 300
     62 ubuntu      20   0     0     0     0 Z   0.0  0.0  0:00.00 |     |  `- sleep
     70 ubuntu      20   0  5216  3812  3192 R   0.1  0.0  0:00.01 |     `- htop
     10 root        20   0  4464  2216  2004 S   0.0  0.0  0:00.00 `- cron
     12 root        20   0 14860  1480     0 S   0.0  0.0  0:00.00 `- nginx: master process nginx
     13 www-data    20   0 16832  4748  3028 S   0.0  0.0  0:00.00 |  `- nginx: worker process
     14 www-data    20   0 16832  4748  3028 S   0.0  0.0  0:00.00 |  `- nginx: worker process
……
```

和上一章 `pstree` 一样的父子关系，多了每个进程的 CPU 和内存。再按 `F5` 回到列表。

### 筛选（F4）

按 `F4`，输入 `nginx`，回车（实测）：

```text
    PID USER       PRI  NI  VIRT   RES   SHR S  CPU% MEM%   TIME+  Command
     12 root        20   0 14860  1480     0 S   0.0  0.0  0:00.00 nginx: master process nginx
     13 www-data    20   0 16832  4748  3028 S   0.0  0.0  0:00.00 nginx: worker process
     14 www-data    20   0 16832  4748  3028 S   0.0  0.0  0:00.00 nginx: worker process
……（共 1 个 master、8 个 worker）
F1Help  F2Setup F3SearchF4FILTERF5Tree  F6SortByF7Nice -F8Nice +F9Kill  F10Quit
```

只剩 nginx 的进程。底部的 `F4Filter` 变成大写的 `F4FILTER`，**提醒你筛选还开着**。要取消，按 `F4` 再按 `Esc`（实测）。忘了取消的话，你会以为别的进程都"不见了"。

### 按用户（u）

按 `u`，左边出现用户列表（实测）：

```text
Show processes of:
All users
root
shopapp
syslog
ubuntu
www-data
```

用上下键选中 `shopapp` 回车，就只剩它的进程；选 `All users` 恢复。

---

## 5-2.5 进程状态：R、S、D、Z、T

`top` 的 `S` 列、`ps` 的 `STAT` 列、htop 的 `S` 列都是进程状态：

| 状态 | 英文 | 意思 | 正常吗 |
|---|---|---|---|
| `R` | Running | 正在用 CPU，或排队等 CPU | 正常。长期很多个 R、负载高，说明 CPU 不够 |
| `S` | Sleeping | 睡眠：在等什么事（有人访问网站、定时到点） | 正常，绝大多数进程都是 S |
| `D` | Disk sleep | 不可中断的等待，通常在等磁盘或网络存储 | 偶尔出现正常；**大量、长时间的 D 说明磁盘或存储出了问题**，这些进程也算进负载 |
| `T` | Stopped | 被暂停了 | 有人按了 `Ctrl+Z` 或发了暂停信号（下一章、第 5-4 章） |
| `Z` | Zombie | 僵尸：程序已经结束，但父进程还没"收尸" | 少量、短时间正常；越积越多说明父进程有问题 |

这就是为什么 5-2.2 说"负载还包括等磁盘的"：D 状态的进程不用 CPU，但也算在负载里。所以**负载高、CPU 却很空闲（`id` 高、`wa` 高）时，问题在磁盘**（第 5-6 章）。

> ⚠ D 状态在测试环境里造不出来（需要真正卡住的磁盘），上面的说明未实机验证。

### 看一个暂停的进程（T）

```bash
ubuntu@web01:~$ sleep 500 &
ubuntu@web01:~$ P=$!
ubuntu@web01:~$ kill -STOP $P
ubuntu@web01:~$ ps -o pid,stat -p $P
    PID STAT
     44 T
ubuntu@web01:~$ kill -CONT $P
ubuntu@web01:~$ ps -o pid,stat -p $P
    PID STAT
     44 S
ubuntu@web01:~$ kill $P
```

（实测。）`$!` 是最近一个放到后台的进程的 PID。`kill -STOP` 让它暂停（`T`），`kill -CONT` 让它继续（回到 `S`），最后 `kill` 结束它。`kill` 和信号下一章详细讲，这里只是看状态的变化。

### 僵尸进程（Z）

进程结束时不会马上消失，要等父进程来取它的退出码（第 2-1 章的 `$?` 就是这样拿到的）。父进程一直不来取，它就变成僵尸：已经不占 CPU 和内存，只在进程表里留一行记录。

故意造一个：

```bash
ubuntu@web01:~$ (sleep 1 & exec sleep 100) &
```

括号里先在后台启动 `sleep 1`，然后 `exec` 把括号这个进程本身换成 `sleep 100`。`sleep 100` 成了 `sleep 1` 的父进程，但 `sleep` 程序根本不知道要收尸。1 秒后 `sleep 1` 结束，就成了僵尸。

找出僵尸进程（实测）：

```bash
ubuntu@web01:~$ ps -eo pid,ppid,stat,cmd | awk '$3 ~ /^Z/'
     48      47 Z    [sleep] <defunct>
```

`awk '$3 ~ /^Z/'` 表示"第 3 列以 Z 开头的行"（`awk` 取列见第 2-5 章）。`<defunct>` 就是"已死亡"的意思，在 `top` 按 `c` 后也能看到这个字样。

**僵尸进程不能用 `kill` 结束**：它已经结束了，没有东西可以再结束。要处理的是**它的父进程**（PPID 那一列）。查父进程是谁（实测）：

```bash
ubuntu@web01:~$ ps -o pid,ppid,stat,cmd -p 47
    PID    PPID STAT CMD
     47      28 S    sleep 100
```

父进程结束后，僵尸会被 PID 1 接管并清理掉。本例的父进程 100 秒后会自己结束。真实服务器上，父进程一般是某个服务，**重启那个服务**（`sudo systemctl restart 服务名`）就能清掉它留下的僵尸。偶尔一两个、很快消失的僵尸不用管；数量一直在涨，才需要处理。

### 练习完收尾

```bash
ubuntu@web01:~$ pkill yes
ubuntu@web01:~$ pkill -f 'sleep 100'
```

`pkill` 下一章讲。不收尾的话，`yes` 会一直占着一个 CPU 核心。

---

## 🧱 类比

`top` 像银行大厅的叫号屏：负载是"正在办理 + 排队"的人数，要和开了几个窗口（CPU 核心数）比较；`us`、`sy` 是柜员在办业务，`wa` 是柜员在等后台调档案（等磁盘），`st` 是柜员被别的部门借走了（虚拟机被宿主机抢走 CPU）。内存的 `buff/cache` 像会议室被临时拿来堆资料，有人要开会随时可以清出来，所以要看的是"还能用的会议室"（avail Mem）。僵尸进程像已经离职、但人事还没办手续的员工，名字还挂在花名册上；他本人已经不在了，要催的是负责办手续的人（父进程）。

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 负载 4.0 就以为服务器快不行了 | 没和核心数比较 | 先 `nproc`；8 核服务器负载 4.0 只是用了一半 |
| `free` 很小，以为内存快用完了 | 空闲内存被拿去缓存文件（实测 buff/cache 7 GB） | 看 `avail Mem` / `available` |
| 一个进程 `%CPU` 显示 200% | 按单个核心算，用了两个核心 | 正常；除以核心数就是占全部 CPU 的比例 |
| CPU 平均很低，程序却很卡 | 只有一个核心满了（实测 `%Cpu3` 66.6 sy） | 在 top 里按 `1` 看每个核心 |
| 负载高但 CPU 空闲 | 进程在等磁盘（D 状态、`wa` 高） | 查磁盘（第 5-6 章） |
| `kill` 僵尸进程没反应 | 僵尸已经结束了，没法再结束 | 查 PPID，处理父进程 |
| htop 里同一个程序有好几行，内存加起来很大 | 那是同一个进程的线程，共用内存（实测 rsyslogd 4 行） | 只算一行；按 `H` 隐藏线程 |
| htop 里很多进程"不见了" | 筛选还开着（底部是 `F4FILTER`，实测） | `F4` 后按 `Esc` 清除 |
| 在 cron 或脚本里用 `top`，没有输出或报错 | 那里没有终端 | 用 `top -b -n 1` |
| 练习完 CPU 一直有一个核心是满的 | 忘了结束 `yes` | `pkill yes` |

---

## 🎯 动手练习

### 练习 1：给服务器存一份快照并读出结论

1. 启动 `yes > /dev/null &` 制造 CPU 占用。
2. 用 `top` 的批处理模式把当前状态保存到 `~/logs/top-snap.txt`。
3. 只看这个文件，回答：1 分钟负载是多少、和你的 CPU 核心数比算不算忙、还有多少内存能给程序用、最占 CPU 的进程是哪个。
4. 结束 `yes`。

**验收标准**：文件第 1 行以 `top -` 开头；你能从第 1 行读出负载、从第 5 行读出 `avail Mem`、从第 8 行（进程列表第一行）读出 `yes` 和它的 `%CPU`；最后 `pgrep yes` 没有输出。

### 练习 2：找到僵尸进程的父进程

用 5-2.5 的方法造一个僵尸进程，然后**只用 `ps`** 找出：僵尸进程的 PID、它的父进程的 PID 和命令。

**验收标准**：第一条命令输出一行 `Z` 状态、命令是 `[sleep] <defunct>` 的进程；第二条命令显示的进程命令是 `sleep 100`，状态是 `S`。最后结束这个 `sleep 100`，再查一次，僵尸也消失了。

卡住了看文末参考答案。

---

## 📌 一句话总结

负载和核心数比；内存看 avail；按 1 看每核；htop 用 F5 树、F4 筛选；僵尸要找父进程。

## 下一章

[第 5-3 章 结束进程：信号和 kill](03-信号和kill.md)：信号是什么；先发 `TERM` 让程序自己收尾，不行再发 `KILL`；`pkill`、`killall` 按名字结束；为什么服务要用 `systemctl stop` 而不是 `kill`。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

```bash
ubuntu@web01:~$ yes > /dev/null &
ubuntu@web01:~$ sleep 2
ubuntu@web01:~$ mkdir -p ~/logs
ubuntu@web01:~$ top -b -n 1 > ~/logs/top-snap.txt
ubuntu@web01:~$ head -5 ~/logs/top-snap.txt
top - 17:19:01 up  1:07,  0 users,  load average: 0.96, 0.62, 0.40
Tasks:  23 total,   2 running,  20 sleeping,   0 stopped,   1 zombie
%Cpu(s):  1.1 us, 11.2 sy,  0.0 ni, 77.5 id,  0.0 wa,  0.0 hi, 10.1 si,  0.0 st
MiB Mem :  31560.2 total,  22173.0 free,   2428.0 used,   7458.0 buff/cache
MiB Swap:   2048.0 total,   2048.0 free,      0.0 used.  29132.2 avail Mem
ubuntu@web01:~$ sed -n '8p' ~/logs/top-snap.txt
     56 ubuntu    20   0   18676   8268   6032 R 100.0   0.0   0:02.19 yes
ubuntu@web01:~$ nproc
8
ubuntu@web01:~$ pkill yes
ubuntu@web01:~$ pgrep yes
```

（实测。）

读法（以测试机为例）：1 分钟负载 0.96，8 个核心，0.96 ÷ 8 ≈ 0.12，很空闲；`avail Mem` 约 29132 MiB；最占 CPU 的是 PID 56 的 `yes`，100%（占满一个核心）。你的 2 核虚拟机上，`yes` 会让负载逐渐升到 1 左右，约占一半 CPU。

思路：`sleep 2` 让 `yes` 先跑一会儿，否则快照里它可能还没排到第一；`sed -n '8p'` 只打印第 8 行（第 2-5 章）：前 5 行是汇总，第 6 行空行，第 7 行表头，第 8 行是进程列表第一行。

### 练习 2

```bash
ubuntu@web01:~$ (sleep 1 & exec sleep 100) &
ubuntu@web01:~$ sleep 2
ubuntu@web01:~$ ps -eo pid,ppid,stat,cmd | awk '$3 ~ /^Z/'
     48      47 Z    [sleep] <defunct>
ubuntu@web01:~$ ps -o pid,ppid,stat,cmd -p 47
    PID    PPID STAT CMD
     47      28 S    sleep 100
ubuntu@web01:~$ kill 47
ubuntu@web01:~$ ps -eo pid,ppid,stat,cmd | awk '$3 ~ /^Z/'
```

（实测，进程号以你看到的为准。结束父进程 `sleep 100` 后，再查已经没有 Z 状态的进程，僵尸被清掉了。）

也可以一条命令直接查出父进程（实测）：

```bash
ubuntu@web01:~$ ps -o pid,ppid,stat,cmd -p $(ps -eo ppid=,stat= | awk '$2 ~ /^Z/ {print $1}')
    PID    PPID STAT CMD
     47      28 S    sleep 100
```

思路：僵尸那一行的第 2 列（PPID）就是父进程；`ppid=,stat=` 只取这两列且不要表头，`awk` 找出状态以 Z 开头的行并打印父进程号，交给外面的 `ps -p`。父进程结束后，僵尸由 PID 1 接管清理。
