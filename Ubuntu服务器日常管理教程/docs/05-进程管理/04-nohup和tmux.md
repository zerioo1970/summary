# 第 5-4 章 前台、后台和断线不中断：nohup 和 tmux

## 这一章解决什么问题

你在 ssh 里执行 `sudo apt upgrade`，或者复制一个几十 GB 的备份文件，正跑到一半，家里的网络断了一下、笔记本合上睡眠了、VPN 掉了。重新登录后会发现：命令没跑完就停了。系统升级停在一半，是最麻烦的情况之一。

这一章先学会管理一个 ssh 窗口里的多个任务：放到后台、暂停、调回前台（`&`、`Ctrl+Z`、`jobs`、`fg`、`bg`）；然后弄清**为什么 ssh 断开后程序会停**；最后用两种办法让程序不受断线影响：简单的 `nohup`，和更好用的 `tmux`。**长时间的操作一律放在 tmux 里做**，是这一章最重要的结论。

## 开始之前

- 前面你已经会了：后台运行 `&`、`$!`（第 5-1、5-2 章），信号 HUP、INT、STOP、CONT，`kill`（第 5-3 章），重定向 `>`、`2>&1`（第 2-5 章）。
- 需要的环境：`ssh web01` 登录服务器。`tmux` 是 Ubuntu Server 自带的（实测 `tmux -V` 输出 `tmux 3.6`）。
- 本章的新概念有三个：**作业**（job，一个 shell 里的前台和后台任务）、**断线时的 HUP 信号**、**tmux 会话**。

> **关于本章的实测**：`jobs`、`fg`、`bg`、`Ctrl+Z`、`Ctrl+C`、`nohup`、`tmux` 的画面都是在伪终端里实际操作后截取的。"ssh 断开"是这样模拟的：真正断线时，系统会给你的 shell 发 HUP 信号，测试时在 shell 里执行 `kill -HUP $$` 给它自己发这个信号，效果相同；tmux 会话在终端被强行关闭后继续运行也实测过。测试环境的 `/tmp` 每次都是新的，所以测试时把 tmux 的通信文件放到了别处（设了 `TMUX_TMPDIR`），你的服务器上不需要设，报错信息里的路径会是 `/tmp/tmux-1000/default`。

---

## 5-4.1 前台和后台

在 ssh 里执行一条命令，默认在**前台**运行：它占着命令行，执行完你才能输入下一条。命令后加 `&` 就放到**后台**，命令行立刻可以继续用。

一个 shell 里启动的这些任务叫**作业**（job），每个有一个作业号（`%1`、`%2`），和进程号不同：作业号只在这个 shell 里有效。

```mermaid
graph TB
    A["前台运行<br/>sleep 300"] -->|"Ctrl+Z"| B["暂停<br/>Stopped"]
    B -->|"bg"| C["后台运行<br/>Running ... &"]
    B -->|"fg"| A
    C -->|"fg"| A
    A -->|"Ctrl+C"| D["结束"]
```

### 步骤 1：暂停前台程序（Ctrl+Z）

```bash
ubuntu@web01:~$ sleep 300
```

光标停住了，命令行被占着。按 `Ctrl+Z`（实测）：

```text
^Z
[1]+  Stopped                    sleep 300
ubuntu@web01:~$
```

`[1]` 是作业号，`Stopped` 表示暂停（第 5-2 章的 `T` 状态，`Ctrl+Z` 发的是 STOP 类信号）。命令行回来了，但程序**暂停着，不会继续执行**。

### 步骤 2：让它在后台继续（bg）

```bash
ubuntu@web01:~$ jobs
[1]+  Stopped                    sleep 300
ubuntu@web01:~$ bg
[1]+ sleep 300 &
ubuntu@web01:~$ jobs
[1]+  Running                    sleep 300 &
```

（实测。）`jobs` 列出当前 shell 的作业；`bg` 让暂停的作业在后台继续，状态变成 `Running`。

**用途**：一条命令执行后才发现很慢（比如忘了加 `&` 的大文件复制），不用 `Ctrl+C` 重来，按 `Ctrl+Z` 再 `bg`，它就转到后台接着跑。

### 步骤 3：再开一个后台作业，看作业列表

```bash
ubuntu@web01:~$ sleep 400 &
[2] 101
ubuntu@web01:~$ jobs -l
[1]-    87 Running                    sleep 300 &
[2]+   101 Running                    sleep 400 &
```

（实测。）启动时显示的 `[2] 101` 是作业号和进程号。`jobs -l` 多显示一列进程号。`+` 是"当前作业"（`fg`、`bg` 不写作业号时操作它），`-` 是上一个。

### 步骤 4：调回前台（fg），再结束（Ctrl+C）

```bash
ubuntu@web01:~$ fg %1
sleep 300
```

作业 1 回到前台，又占住了命令行。按 `Ctrl+C`（实测）：

```text
^C
ubuntu@web01:~$ jobs
[2]+  Running                    sleep 400 &
```

作业 1 结束了，只剩作业 2。`kill` 也可以用作业号：`kill %2`。作业号不存在时（实测）：

```bash
ubuntu@web01:~$ kill %1
-bash: kill: %1: no such job
```

| 操作 | 作用 |
|---|---|
| `命令 &` | 直接在后台运行 |
| `Ctrl+Z` | 暂停前台程序 |
| `jobs`、`jobs -l` | 列出作业（`-l` 带进程号） |
| `bg [%N]` | 让暂停的作业在后台继续 |
| `fg [%N]` | 把作业调到前台 |
| `kill %N` | 给作业发 TERM |
| `Ctrl+C` | 结束前台程序（发 INT） |

### 后台程序的输出

后台作业的输出还是会打到屏幕上，和你正在输入的内容混在一起。所以放到后台的命令**一般都把输出重定向到文件**：

```bash
ubuntu@web01:~$ ls -R /usr > ~/logs/ls.txt &
[3] 125
```

（实测。）它执行完后，下一次按回车时 shell 会提示一行 `[3]+  Done …`。

### 和 Windows 的对照

| | Windows Server | Ubuntu Server |
|---|---|---|
| 一个远程窗口里同时做几件事 | 远程桌面里开多个窗口 | 一个 ssh 里用 `&`、`jobs`、`fg`；或开多个 ssh 窗口 |
| 远程连接断开后程序还在吗 | 远程桌面断开，会话保留，程序继续运行，重新连接回到原来的桌面 | **普通方式启动的程序会被结束**；用 tmux 才能像远程桌面那样"断开后保留、重新连上" |
| 注销 | 注销会结束会话里的所有程序 | `exit` 退出 ssh，同样会结束普通方式启动的程序 |

这是从 Windows 转过来最容易吃亏的一点：习惯了远程桌面断开不影响程序，以为 ssh 也一样。

---

## 5-4.2 为什么 ssh 断开后程序会停

![断线和 HUP，nohup 与 tmux](image/5-4-01-断线和HUP.png)

```mermaid
graph TB
    A["网络断开<br/>或关掉 ssh 窗口"] --> B["系统给你的 shell<br/>发 HUP 信号"]
    B --> C["shell 把 HUP<br/>转发给它的所有作业"]
    C --> D["没做特殊处理的程序<br/>收到 HUP 就退出"]
```

HUP（hang up，挂断）这个名字来自早年用电话线连终端的年代：电话挂断，就通知所有程序。第 5-3 章说过，程序收到一个信号又没写处理代码，默认动作就是退出。

### 实测：断线后谁还活着

在 ssh 里启动两个后台程序，一个普通的，一个用 `nohup`（下一节讲）启动的，然后模拟断线：

```bash
ubuntu@web01:~$ sleep 621 &
[1] 93
ubuntu@web01:~$ nohup sleep 622 &
[2] 97
nohup: ignoring input and appending output to 'nohup.out'
ubuntu@web01:~$ pgrep -a sleep
93 sleep 621
97 sleep 622
ubuntu@web01:~$ kill -HUP $$
Hangup
```

（实测。）`$$` 是当前 shell 的进程号（第 5-1 章），`kill -HUP $$` 就是给自己的 shell 发断线时会收到的那个信号。shell 显示 `Hangup` 后退出了，相当于你被踢下线。

重新登录后再看：

```bash
ubuntu@web01:~$ pgrep -a sleep
97 sleep 622
```

（实测。）普通后台启动的 `sleep 621` 没了，`nohup` 启动的 `sleep 622` 还在。

**所以，`&` 只是"不占命令行"，不是"断线也不停"。**

> 用 `exit` 正常退出时，bash 默认不会结束还在运行的后台作业（实测 `exit` 时没有提示），但网络断开、关掉 ssh 窗口时会。不要依赖这一点，长时间的任务用下面的方法。

---

## 5-4.3 nohup：让程序不理会 HUP

```bash
nohup 命令 > 日志文件 2>&1 &
```

`nohup`（no hang up）让后面的命令忽略 HUP 信号，断线也继续运行。

### 输出去哪了

不重定向时，`nohup` 把输出写到当前目录的 `nohup.out`（实测）：

```bash
ubuntu@web01:~$ nohup ls /nosuch &
[3] 98
nohup: ignoring input and appending output to 'nohup.out'
ubuntu@web01:~$ cat nohup.out
ls: cannot access '/nosuch': No such file or directory
[3]+  Exit 2                     nohup ls /nosuch
```

提示的意思是"忽略输入，把输出追加到 nohup.out"。不知不觉在各个目录里留下 `nohup.out`，时间长了谁也不知道是哪次的。**自己指定日志文件**（实测，没有任何提示）：

```bash
ubuntu@web01:~$ nohup sleep 613 > ~/logs/s613.log 2>&1 &
[3] 106
```

`2>&1` 让报错也写进同一个文件（第 2-5 章）。

### nohup 的局限

| 能做到 | 做不到 |
|---|---|
| 断线后程序继续运行 | 重新登录后**回到那个程序的画面**，看它当前在显示什么、给它输入 |
| | 程序中途要你输入（比如 apt 问"是否继续"），它拿不到输入，只能卡住或失败 |

所以 `nohup` 只适合**不需要交互、输出写到文件**的命令，比如跑一个脚本。系统升级、交互式的操作，用 tmux。

---

## 5-4.4 tmux：断开后还能重新连上

**tmux**（terminal multiplexer，终端复用器）在服务器上开一个**会话**（session），你的命令在这个会话里运行。ssh 只是"看着"这个会话的一扇窗：ssh 断开，会话还在服务器上继续运行；重新 ssh 登录后，再连上这个会话，画面和你离开时一样，程序还在跑。

```mermaid
graph TB
    A["ssh 登录<br/>tmux new -s work"] --> B["在会话里运行<br/>apt upgrade 等"]
    B -->|"Ctrl+B 然后 d<br/>或网络断开"| C["会话在服务器上<br/>继续运行"]
    C -->|"重新 ssh 登录<br/>tmux attach -t work"| B
```

这就是 Windows 远程桌面"断开连接、会话保留"的效果。

### 步骤 1：新建会话

```bash
ubuntu@web01:~$ tmux new -s work
```

`-s work` 给会话起名叫 work。画面清空，最下面多了一行绿色的状态栏（实测）：

```text
ubuntu@web01:~$
[work] 0:bash*                                                     "web01" 09:30 01-Dec-26
```

`[work]` 是会话名，`0:bash*` 是第 0 个窗口里在运行 bash。看到这一行，就说明**你现在在 tmux 里面**。

### 步骤 2：在里面运行一个长时间的任务

用一个每 3 秒输出一个数字、共 1 分钟的循环代替"系统升级"：

```bash
ubuntu@web01:~$ for i in 1 2 3 4 5 6 7 8 9 10 11 12 13 14 15 16 17 18 19 20; do echo $i; sleep 3; done
1
```

（实测。）

### 步骤 3：断开（detach）

先按 `Ctrl+B`，松开，再按 `d`（实测）：

```text
[detached (from session work)]
ubuntu@web01:~$
```

回到了普通的命令行，状态栏没了，那个循环还在 tmux 里继续跑。

`Ctrl+B` 是 tmux 的**前缀键**：tmux 的所有快捷键都是"先按 `Ctrl+B`，松开，再按一个键"。**不要同时按住**三个键。

这一步也可以直接关掉 ssh 窗口、或者等网络断开，效果一样：测试时把 tmux 所在的终端强行关闭，tmux 会话照样在运行（实测）。

### 步骤 4：列出会话

```bash
ubuntu@web01:~$ tmux ls
work: 1 windows (created Tue Dec  1 09:30:18 2026)
```

（实测。）断线重连后，第一件事就是 `tmux ls` 看看有哪些会话。

### 步骤 5：重新连上（attach）

```bash
ubuntu@web01:~$ tmux attach -t work
```

实测画面：

```text
ubuntu@web01:~$ for i in 1 2 3 4 5 6 7 8 9 10 11 12 13 14 15 16 17 18 19 20; do echo $i; sleep 3; done
1
2
3
[work] 0:bash*                                                     "web01" 09:30 01-Dec-26
```

循环在你离开的这段时间里继续在输出，数字一直在增加。`-t work` 指定会话名；只有一个会话时，直接 `tmux attach` 也可以。

### 步骤 6：结束会话

任务完成后，在 tmux 里输入 `exit`（或按 `Ctrl+D`）退出里面的 shell，会话就结束了（实测）：

```text
[exited]
ubuntu@web01:~$ tmux ls
no server running on /tmp/tmux-1000/default
```

（实测时路径显示的是测试环境设的目录，你的服务器上是 `/tmp/tmux-1000/default`，`1000` 是你的用户 ID。）`no server running` 表示一个会话也没有了。

**区别要记清**：`Ctrl+B d` 是**离开、会话保留**；`exit` 是**结束会话**。

### 改坏一处试试：两个常见报错

```bash
ubuntu@web01:~$ tmux new -s work
duplicate session: work
ubuntu@web01:~$ tmux attach -t nosuch
can't find session: nosuch
```

（实测。）第一个：已经有一个叫 work 的会话了，要连上它用 `attach`，不是 `new`。第二个：没有这个名字的会话，先 `tmux ls` 看准名字。

### 常用操作汇总

| 命令或按键 | 作用 |
|---|---|
| `tmux new -s 名字` | 新建会话 |
| `tmux ls` | 列出会话 |
| `tmux attach -t 名字` | 连上会话 |
| `Ctrl+B` 然后 `d` | 断开，会话保留 |
| `exit` | 在 tmux 里退出 shell，会话结束 |
| `tmux kill-session -t 名字` | 从外面结束一个会话 |
| `Ctrl+B` 然后 `c` | 在会话里新建一个窗口（⚠ 未实机验证） |
| `Ctrl+B` 然后 `数字` | 切换到第几个窗口（⚠ 未实机验证） |
| `Ctrl+B` 然后 `[` | 进入翻页模式，用方向键、PgUp 往上看输出，按 `q` 退出（⚠ 未实机验证） |

在 tmux 里鼠标滚轮默认不能往上翻看历史输出，要用 `Ctrl+B [`。

### 什么时候用 tmux

| 情况 | 用 |
|---|---|
| `sudo apt upgrade`、发行版升级 | **tmux**（中途可能要你回答问题，断了会停在一半） |
| 复制、压缩、解压大文件 | tmux |
| 跑一个要几十分钟的脚本，想随时回来看进度 | tmux |
| 一个不需要交互、输出写日志的脚本 | `nohup` 也可以 |
| 要长期运行、开机自动启动的程序 | **都不对**，做成服务（第 4-2 章） |

最后一行很重要：tmux 和 nohup 是给"一次性的长任务"用的。网站后台这类要一直运行的程序，放在 tmux 里跑，服务器重启后就没了，也没有崩溃自动重启，要用 systemd 服务。

---

## 🧱 类比

ssh 窗口像你打给公司的一通电话，你在电话里指挥同事干活（前台、后台作业）。电话一断（HUP），同事以为你不要了，手上的活全停下。`nohup` 像提前交代"电话断了也接着干，结果写在本子上"，但你回来后没法当面看他干到哪了。tmux 像你在公司里有一间自己的办公室，活都在办公室里干；电话只是你远程看这间办公室的摄像头，电话断了，办公室里照常干活，再打过来，画面还是那个画面。

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| `命令 &` 放后台了，断线后还是停了 | `&` 不防 HUP（实测 `sleep 621` 断线后没了） | 用 `nohup` 或 tmux |
| `Ctrl+Z` 后以为程序在后台跑，其实停着 | `Ctrl+Z` 是暂停（`Stopped`，实测） | 接着执行 `bg` |
| 各个目录里出现 `nohup.out` | nohup 没重定向时的默认输出（实测） | `nohup 命令 > 日志 2>&1 &` |
| `apt upgrade` 断线后停在一半 | 没在 tmux 里运行 | 以后在 tmux 里做；这次先 `sudo dpkg --configure -a` 把装了一半的包配置完（⚠ 未实机验证） |
| `duplicate session: work` | 会话已经存在（实测） | `tmux attach -t work` |
| 在 tmux 里 `exit`，任务没了 | `exit` 结束了会话 | 离开用 `Ctrl+B d` |
| `Ctrl+B d` 没反应，输出了一个 d | 三个键同时按了，或 `Ctrl+B` 后停太久之前按了别的键 | 先按 `Ctrl+B`，**松开**，再按 `d` |
| 把网站后台放在 tmux 里跑，重启服务器后没了 | tmux 不是服务管理工具 | 做成 systemd 服务（第 4-2 章） |

---

## 🎯 动手练习

### 练习 1：忘了加 & 怎么办

执行 `sleep 200`（假装是一条执行后才发现很慢的命令），在**不结束它**的前提下，让它转到后台继续运行，然后确认它的状态是 `Running`，最后结束它。

**验收标准**：`jobs` 显示 `Running  sleep 200 &`；结束后 `jobs` 没有输出。

### 练习 2：模拟一次"升级到一半断线"

1. 新建一个叫 `upgrade` 的 tmux 会话，在里面运行：`for i in 1 2 3 4 5 6 7 8 9 10; do echo 第 $i 步; sleep 6; done`。
2. 运行到第 2、3 步时，**直接关掉你的 ssh 窗口**（PowerShell 窗口点右上角关闭）。
3. 重新 `ssh web01`，找到这个会话并连上。

**验收标准**：重新登录后 `tmux ls` 显示 `upgrade: 1 windows …`；连上后看到的步数比你关窗口时多；全部完成后在会话里 `exit`，`tmux ls` 显示 `no server running …`。

卡住了看文末参考答案。

---

## 📌 一句话总结

& 只是不占命令行，断线照样停；无交互的用 nohup 加重定向，长任务进 tmux，离开按 Ctrl+B d。

## 下一章

[第 5-5 章 优先级和资源限制：nice、ulimit、OOM](05-优先级和资源限制.md)：让备份这类任务少占 CPU 和磁盘；"打开的文件过多"错误；内存不够时系统会结束哪个进程、怎么查；给服务设置内存和 CPU 上限。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

```bash
ubuntu@web01:~$ sleep 200
```

按 `Ctrl+Z`：

```text
^Z
[1]+  Stopped                    sleep 200
ubuntu@web01:~$ bg
[1]+ sleep 200 &
ubuntu@web01:~$ jobs
[1]+  Running                    sleep 200 &
ubuntu@web01:~$ kill %1
[1]+  Terminated                 sleep 200
ubuntu@web01:~$ jobs
ubuntu@web01:~$
```

（实测。）`kill %1` 后 shell 报告一次 `Terminated`，之后 `jobs` 就没有输出了。

思路：`Ctrl+Z` 暂停、`bg` 让它在后台继续，这两步合起来就是"把前台程序转到后台"。注意它仍然只是普通的后台作业，断线照样会停。

### 练习 2

```bash
ubuntu@web01:~$ tmux new -s upgrade
ubuntu@web01:~$ for i in 1 2 3 4 5 6 7 8 9 10; do echo 第 $i 步; sleep 6; done
第 1 步
第 2 步
```

关掉 ssh 窗口，重新登录：

```powershell
PS C:\Users\zhang> ssh web01
```

```bash
ubuntu@web01:~$ tmux ls
upgrade: 1 windows (created …)
ubuntu@web01:~$ tmux attach -t upgrade
```

看到的步数已经往后走了（比如到了第 5 步）。等到第 10 步完成，在 tmux 里：

```bash
ubuntu@web01:~$ exit
```

```text
[exited]
ubuntu@web01:~$ tmux ls
no server running on /tmp/tmux-1000/default
```

（`tmux new/ls/attach/exit` 的输出与 5-4.4 实测相同；关闭 ssh 窗口这一步用"强行关闭终端"模拟实测过，tmux 会话继续运行。真正关闭 PowerShell 窗口 ⚠ 未实机验证。）

思路：关窗口就是一次真实的断线，系统会给 ssh 里的 shell 发 HUP；但循环运行在 tmux 会话里，不受影响。重新登录后 `tmux ls` 找到会话，`attach` 连上。
