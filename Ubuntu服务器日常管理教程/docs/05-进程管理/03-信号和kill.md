# 第 5-3 章 结束进程：信号和 kill

## 这一章解决什么问题

前两章学会了找到进程、看出它在占 CPU 或内存。接下来常见的需求是"让它停下来"：一个卡死的脚本、一个忘了关的 `yes`、一个吃光内存的程序。Windows 上在任务管理器里点"结束任务"就行；Linux 上用 `kill`，但 `kill` 有轻有重：轻的让程序自己收拾好再退出，重的直接强制结束，程序来不及保存数据、删临时文件。

这一章先弄清**信号**是什么，然后用一个会"收尾"的小脚本实测 `kill`（TERM）和 `kill -9`（KILL）的区别，再学 `pkill`、`killall` 按名字结束，最后讲清楚**为什么服务要用 `systemctl stop`，不要直接 `kill`**。

## 开始之前

- 前面你已经会了：`pgrep -a`、PID 和父进程（第 5-1 章），`top` 里的 `k` 键、僵尸进程（第 5-2 章），后台运行 `&`、`$!`（第 5-2 章用过），写脚本（第 2-7 章），`systemctl` 和 `Restart=on-failure`（第 4-1、4-2 章）。
- 需要的环境：`ssh web01` 登录服务器。
- 本章的新概念有三个：**信号**（signal）、**TERM 和 KILL 的区别**、**按名字结束进程的风险**。

> **关于本章的实测**：和前两章一样，在模拟运行中的服务器的测试环境里实测（进程号很小、PID 1 不是 systemd，见第 5-1 章开头）。`systemctl stop`、`Restart=` 和 `kill` 配合的效果未实机验证（测试环境里 systemd 不能运行，见第 4-1 章）。

---

## 5-3.1 信号是什么

**信号**（signal）：系统发给进程的一个简短通知，只有一个编号，比如"请你退出""马上停下""重新读配置"。`kill` 命令的本职就是**发信号**，名字叫 kill 只是因为最常用来结束进程。

![TERM、KILL、HUP 三个常用信号](image/5-3-01-信号.png)

```mermaid
graph TB
    A["kill 1234<br/>发 TERM 信号"] --> B{"进程 1234<br/>怎么处理"}
    B -->|"程序写了收尾代码"| C["保存数据、删临时文件<br/>然后自己退出"]
    B -->|"没写，按默认"| D["直接退出"]
    E["kill -9 1234<br/>发 KILL 信号"] --> F["内核直接结束进程<br/>程序收不到、拦不住"]
```

列出所有信号（实测，节选）：

```bash
ubuntu@web01:~$ kill -l
 1) SIGHUP	 2) SIGINT	 3) SIGQUIT	 4) SIGILL	 5) SIGTRAP
 6) SIGABRT	 7) SIGBUS	 8) SIGFPE	 9) SIGKILL	10) SIGUSR1
11) SIGSEGV	12) SIGUSR2	13) SIGPIPE	14) SIGALRM	15) SIGTERM
16) SIGSTKFLT	17) SIGCHLD	18) SIGCONT	19) SIGSTOP	20) SIGTSTP
……
```

日常只需要记住这几个：

| 编号 | 名字 | 意思 | 什么时候会收到 |
|---|---|---|---|
| 15 | `TERM` | 请退出（可以先收尾） | `kill` 不带参数时默认发这个；`systemctl stop` 也先发它 |
| 9 | `KILL` | 立刻结束，进程拦不住 | `kill -9`；TERM 没用时的最后手段 |
| 2 | `INT` | 中断 | 你在命令行按 `Ctrl+C` |
| 1 | `HUP` | 挂断 | ssh 断线时（第 5-4 章）；很多服务把它当作"重新读配置" |
| 19、18 | `STOP`、`CONT` | 暂停、继续 | 第 5-2 章用过，状态变成 `T` |

名字前面的 `SIG` 可以省略。名字和编号可以互查（实测）：

```bash
ubuntu@web01:~$ kill -l TERM KILL HUP INT
15
9
1
2
```

所以 `kill -9`、`kill -KILL`、`kill -s KILL` 是同一个意思。**建议写名字**，看得懂，也不会把 9 和 15 弄混。

### 和 Windows 的对照

| 要做的事 | Windows Server | Ubuntu Server |
|---|---|---|
| 请程序正常退出 | 关窗口；`taskkill /pid 1234`（不加 `/f`） | `kill 1234`（TERM） |
| 强制结束 | 任务管理器"结束任务"；`taskkill /f /pid 1234`；`Stop-Process -Force` | `kill -9 1234`（KILL） |
| 按名字结束 | `taskkill /im nginx.exe`、`Stop-Process -Name nginx` | `pkill nginx`、`killall nginx` |
| 停止服务 | `services.msc` → 停止；`Stop-Service` | `systemctl stop`，**不要直接 kill** |
| 中断前台程序 | `Ctrl+C` | `Ctrl+C`（INT） |

---

## 5-3.2 TERM 和 KILL：用一个会收尾的脚本对比

### 步骤 1：写测试脚本

这个脚本模拟一个"正在处理数据"的程序：每秒往临时文件里写一行；收到 TERM 时先删掉临时文件再退出。

```bash
ubuntu@web01:~$ mkdir -p ~/scripts ~/logs
ubuntu@web01:~$ nano ~/scripts/worker.sh
```

内容（也在 [code/05-03/worker.sh](../../code/05-03/worker.sh)）：

```bash
#!/bin/bash
# ~/scripts/worker.sh：模拟一个"正在处理数据"的程序，收到 TERM 时先收尾再退出
tmp=/home/ubuntu/logs/worker.tmp
cleanup() {
    echo "$(date +%T) 收到 TERM，删除临时文件后退出" >> /home/ubuntu/logs/worker.log
    rm -f "$tmp"
    exit 0
}
trap cleanup TERM

echo "$(date +%T) 启动，PID $$" >> /home/ubuntu/logs/worker.log
while true; do
    date +%T >> "$tmp"      # 不停地往临时文件里写
    sleep 1
done
```

| 行 | 作用 |
|---|---|
| `cleanup() { … }` | 定义一个函数：记一行日志、删临时文件、退出 |
| `trap cleanup TERM` | **收到 TERM 信号时执行 `cleanup`**。这就是"程序自己的收尾代码"，nginx、数据库这类程序内部都有类似的处理 |
| `while true; do … done` | 一直循环，直到被结束 |

```bash
ubuntu@web01:~$ chmod +x ~/scripts/worker.sh
```

### 步骤 2：用 kill（TERM）结束

```bash
ubuntu@web01:~$ ~/scripts/worker.sh &
ubuntu@web01:~$ pgrep -f worker.sh
48
ubuntu@web01:~$ ls ~/logs
health.log  top-snap.txt  worker.log  worker.tmp
```

（实测，你的 `~/logs` 里文件可能不同。）脚本在运行，`worker.tmp` 存在。

```bash
ubuntu@web01:~$ kill 48
ubuntu@web01:~$ cat ~/logs/worker.log
17:25:27 启动，PID 48
17:25:29 收到 TERM，删除临时文件后退出
ubuntu@web01:~$ ls ~/logs
health.log  top-snap.txt  worker.log
ubuntu@web01:~$ pgrep -f worker.sh; echo "退出码 $?"
退出码 1
```

（实测。）`kill` 不写信号就是 TERM。脚本收到后执行了 `cleanup`：日志里多了"收到 TERM"一行，**`worker.tmp` 被删掉了**，进程也没了。

### 步骤 3：用 kill -9（KILL）结束

```bash
ubuntu@web01:~$ rm -f ~/logs/worker.*
ubuntu@web01:~$ ~/scripts/worker.sh &
ubuntu@web01:~$ pgrep -f worker.sh
65
ubuntu@web01:~$ kill -9 65
[1]+  Killed                     ~/scripts/worker.sh
ubuntu@web01:~$ cat ~/logs/worker.log
17:25:31 启动，PID 65
ubuntu@web01:~$ ls ~/logs
health.log  top-snap.txt  worker.log  worker.tmp
```

（实测。`Killed` 那一行是 bash 报告后台任务被强制结束，测试环境里显示的格式略有不同。）

**日志里没有"收到 TERM"，`worker.tmp` 留在了那里**：KILL 信号程序根本收不到，内核直接把它结束了，`trap` 写了也没用。

| | `kill PID`（TERM） | `kill -9 PID`（KILL） |
|---|---|---|
| 程序能不能收尾 | 能：保存数据、删临时文件、关闭连接 | 不能 |
| 程序能不能拒绝 | 能（见下面） | 不能 |
| 后果 | 正常退出 | 可能留下临时文件、写了一半的数据、锁文件 |
| 什么时候用 | **总是先用它** | TERM 等了十几秒还不退出时 |

数据库、正在写文件的程序被 `kill -9`，最坏的情况是数据文件损坏。所以顺序永远是：**先 `kill`，等一会儿，还在再 `kill -9`**。

### 改坏一处试试：程序不理 TERM

程序可以选择忽略 TERM。用 `trap "" TERM`（收到 TERM 什么也不做）模拟一个"卡住、不响应"的程序（实测）：

```bash
ubuntu@web01:~$ bash -c 'trap "" TERM; while true; do sleep 1; done' &
ubuntu@web01:~$ pgrep -f trap
45
ubuntu@web01:~$ kill 45
ubuntu@web01:~$ sleep 2; ps -o pid,stat,cmd -p 45
    PID STAT CMD
     45 S+   bash -c trap "" TERM; while true; do sleep 1; done
ubuntu@web01:~$ kill -9 45
ubuntu@web01:~$ ps -o pid,cmd -p 45; echo "退出码 $?"
    PID CMD
退出码 1
```

`kill` 之后 2 秒它还在；`kill -9` 之后才真的没了。这就是 KILL 存在的意义。

### 两个常见报错

```bash
ubuntu@web01:~$ kill 99999
-bash: kill: (99999) - No such process
ubuntu@web01:~$ kill $(pgrep -u shopapp python3)
-bash: kill: (25) - Operation not permitted
```

（实测，测试环境里报错前缀显示的是测试脚本名。）

| 报错 | 原因 |
|---|---|
| `No such process` | 进程号不存在，或者进程已经结束了 |
| `Operation not permitted` | **只能给自己的进程发信号**。shopapp 的进程属于 shopapp 账号，要 `sudo kill` |

`sudo kill $(pgrep -u shopapp python3)` 就能结束它（实测）。但 shopapp 是服务，正确的做法见 5-3.4。

---

## 5-3.3 按名字结束：pkill 和 killall

一个个查进程号太麻烦时，可以直接按名字发信号（全部实测）：

```bash
ubuntu@web01:~$ sleep 300 & sleep 301 & sleep 302 &
ubuntu@web01:~$ pgrep -a sleep
81 sleep 300
82 sleep 301
83 sleep 302
ubuntu@web01:~$ pkill -e -x sleep
sleep killed (pid 81)
sleep killed (pid 82)
sleep killed (pid 83)
```

`pkill` 的选项和第 5-1 章的 `pgrep` 完全一样（`-u`、`-x`、`-f`），只是把"列出"换成了"发信号"。`-e` 显示结束了哪些（默认不显示），`-x` 名字必须完全相同。默认发 TERM，要发别的写 `pkill -KILL 名字`。

`killall` 作用相同（实测）：

```bash
ubuntu@web01:~$ sleep 303 & sleep 304 &
ubuntu@web01:~$ killall -v sleep
Killed sleep(86) with signal 15
Killed sleep(87) with signal 15
ubuntu@web01:~$ killall nosuch
nosuch: no process found
```

`signal 15` 就是 TERM。`killall` 默认按完整的程序名匹配（相当于 `pkill -x`），找不到会提示；`pkill` 找不到什么都不说，只是退出码为 1。

### 改坏一处试试：pkill -f 结束了不该结束的

```bash
ubuntu@web01:~$ sleep 305 &
ubuntu@web01:~$ pkill -f 'sleep 30'; echo "退出码 $?"
退出码 0
```

（实测。）`-f` 匹配整个命令行里的"sleep 30"，`sleep 305` 被结束了。如果这时还有一个 `sleep 3000`、或者有人正在 `nano sleep 30.txt`，也会一起被结束，而且**没有任何提示**。

所以按名字结束前，**先用同样的条件 `pgrep -a` 看一遍**，确认列出来的都是要结束的，再把 `pgrep` 换成 `pkill`：

```bash
ubuntu@web01:~$ pgrep -a -f 'sleep 30'
ubuntu@web01:~$ pkill -f 'sleep 30'
```

用 root（sudo）执行 `pkill`、`killall` 时更要小心：它会结束**所有用户**的同名进程，包括系统的。

---

## 5-3.4 服务要用 systemctl stop，不要直接 kill

nginx、shopapp 这些由 systemd 管理的服务，**不要用 `kill` 去结束**。原因有三：

| 直接 kill 会怎样 | 说明 |
|---|---|
| 可能被立刻拉起来 | shopapp 的 unit 文件写了 `Restart=on-failure`（第 4-2 章），被 kill 掉算"异常退出"，5 秒后 systemd 自动重启它，你以为停了，其实没停（⚠ 未实机验证） |
| 进程可能结束不干净 | 一个服务可能有好几个进程（nginx 的 master 和 worker）；systemd 知道这个服务的所有进程，`stop` 会把它们一起处理 |
| 状态不对 | `systemctl status` 显示 `failed`，之后巡检（第 8-2 章）会把它报成故障 |

`systemctl stop` 内部也是发信号：先发 TERM（nginx 的 unit 文件里写的是先发 QUIT 让它处理完当前请求），等一段时间（nginx 是 `TimeoutStopSec=5`，第 4-1 章）还不退出，再发 KILL。**它替你做了"先轻后重"**。

```bash
ubuntu@web01:~$ sudo systemctl stop shopapp
ubuntu@web01:~$ systemctl is-active shopapp
inactive
```

（⚠ 未实机验证。）

### 直接 kill nginx 会怎样

在测试环境里直接给 nginx 的 master 进程发 TERM（实测）：

```bash
ubuntu@web01:~$ sudo kill $(cat /run/nginx.pid)
ubuntu@web01:~$ pgrep -a nginx; echo "退出码 $?"
退出码 1
ubuntu@web01:~$ curl -sS -o /dev/null http://localhost/; echo "退出码 $?"
curl: (7) Failed to connect to localhost port 80 after 0 ms: Could not connect to server
退出码 7
```

`/run/nginx.pid` 里记着 master 的进程号（第 4-1 章 unit 文件里的 `PIDFile=`）。master 收到 TERM 后把 worker 一起带走了，网站立刻打不开。在真机上，这时 `systemctl status nginx` 会显示服务已经不在运行；nginx 的 unit 文件没有 `Restart=`，它不会自己起来，要 `sudo systemctl start nginx`（⚠ 未实机验证）。

### 信号的另一个用途：让服务重新读配置

很多服务把 HUP 信号当作"重新加载配置"。nginx 的 master 收到 HUP 后（实测）：

```bash
ubuntu@web01:~$ pgrep -a nginx | head -3
12 nginx: master process nginx
13 nginx: worker process
14 nginx: worker process
ubuntu@web01:~$ sudo kill -HUP $(cat /run/nginx.pid)
ubuntu@web01:~$ pgrep -a nginx | head -3
12 nginx: master process nginx
61 nginx: worker process
62 nginx: worker process
```

master 还是 12，worker 换成了新的进程号 61、62：master 重新读了配置，用新配置启动新 worker，旧 worker 处理完手上的请求后退出，网站不中断。这正是 `systemctl reload nginx` 在做的事（第 4-1 章 unit 文件里 `ExecReload=` 的 `nginx -s reload` 就是发 HUP）。日常照样用 `systemctl reload`，这里只是让你看到 reload 背后是信号。

### 什么时候才直接用 kill

| 情况 | 怎么做 |
|---|---|
| 自己在命令行启动的程序、脚本 | `kill PID`，不行再 `kill -9 PID` |
| 服务 | `sudo systemctl stop/restart 服务名` |
| 服务 `stop` 卡住、一直停不下来 | `sudo systemctl kill -s KILL 服务名`，让 systemd 向这个服务的所有进程发 KILL（⚠ 未实机验证） |
| 不知道一个进程属于哪个服务 | `systemctl status PID`（第 5-1 章），属于服务就按服务处理 |

---

## 5-3.5 其他几种"结束"

### Ctrl+C

前台运行的程序（比如 `tail -f`、`ping`、手动运行的 `python3 app.py`），按 `Ctrl+C` 就是发 INT 信号，大多数程序收到后会退出。第 4-2 章手动运行 shopapp 后就是这样停止的。

### 在 top 和 htop 里结束

| 工具 | 操作 |
|---|---|
| `top` | 按 `k`，输入进程号回车，再输入信号（直接回车是 `15`，即 TERM） |
| `htop` | 用上下键选中进程，按 `F9`，左边列出信号，选 `15 SIGTERM` 回车 |

（`top` 的 `k` 提示 `PID to signal/kill [default pid = 25]` 已在第 5-2 章实测；后续输入信号和 htop 的 `F9` 面板 ⚠ 未实机验证。）

### 僵尸进程

第 5-2 章讲过：僵尸已经结束了，`kill` 和 `kill -9` 都没用，要处理它的父进程。

---

## 🧱 类比

信号像物业给住户发的通知：TERM 是"请于 10 分钟内搬离"，住户可以收拾行李、关好水电再走（也可以装作没看见）；KILL 是保安直接把人请出门，东西摊了一地也不管。对服务用 `systemctl stop`，就像通过物业办退租手续：物业先发通知，到时间不走再请保安，最后把登记也改成"已退租"；你自己去撬门赶人（直接 kill），物业那边还以为房子出了事故，说不定又给安排回去住（自动重启）。

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 习惯性 `kill -9`，结果留下临时文件、数据损坏 | KILL 不给程序收尾的机会（实测 worker.tmp 留下了） | 先 `kill`（TERM），等十几秒还在再 `kill -9` |
| `kill` 之后进程还在 | 程序忽略了 TERM，或正在收尾（实测） | 再等一会儿；确认卡住了再 `kill -9` |
| `Operation not permitted` | 进程不是你的（实测） | `sudo kill`；如果是服务，用 `systemctl` |
| `No such process` | 进程号不存在或已经结束（实测） | 用 `pgrep` 重新查 |
| `pkill -f` 结束了别的程序 | `-f` 匹配整个命令行（实测） | 先用相同条件 `pgrep -a` 看一遍 |
| kill 了服务，过几秒它又出现了 | `Restart=on-failure`，systemd 把它拉起来了 | 用 `systemctl stop` |
| kill 了 nginx，网站打不开了 | master 收到 TERM 会带走全部 worker（实测） | 用 `systemctl stop/restart/reload nginx` |
| kill 僵尸进程没反应 | 僵尸已经结束 | 处理父进程（第 5-2 章） |

---

## 🎯 动手练习

### 练习 1：先礼后兵

启动两个程序：本章的 `worker.sh`，和一个忽略 TERM 的 `bash -c 'trap "" TERM; while true; do sleep 1; done'`，都放到后台。用**同一条** `pkill` 命令先给它们发 TERM，看哪个退出了、哪个没退出；再只对没退出的那个发 KILL。

**验收标准**：发 TERM 后，`worker.log` 里有"收到 TERM"一行、`worker.tmp` 不存在、`pgrep -f worker.sh` 没有输出，`pgrep -af 'trap'` 仍有一行；发 KILL 后 `pgrep -af 'trap'` 也没有输出。

### 练习 2：只结束自己的进程

用 `sudo` 以 shopapp 身份另启动一个 `sleep 600`（`sudo -u shopapp sleep 600 &`），再以你自己（ubuntu）的身份启动一个 `sleep 600 &`。要求：只结束 **ubuntu 自己的** `sleep`，不碰 shopapp 的。

**验收标准**：执行结束命令前，`pgrep -a -u ubuntu sleep` 和 `pgrep -a -u shopapp sleep` 各有一行；执行后，前者没有输出，后者仍有一行。最后用 `sudo pkill -u shopapp -x sleep` 清理。

卡住了看文末参考答案。

---

## 📌 一句话总结

kill 默认发 TERM 让程序收尾，不行再 -9；按名字先 pgrep -a 再 pkill；服务一律用 systemctl stop。

## 下一章

[第 5-4 章 前台、后台和断线不中断：nohup 和 tmux](04-nohup和tmux.md)：`&`、`jobs`、`fg`、`bg`、`Ctrl+Z`；ssh 断开后程序为什么会停；用 `nohup` 和 `tmux` 让长时间的操作不受断线影响。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

```bash
ubuntu@web01:~$ rm -f ~/logs/worker.*
ubuntu@web01:~$ ~/scripts/worker.sh &
ubuntu@web01:~$ bash -c 'trap "" TERM; while true; do sleep 1; done' &
ubuntu@web01:~$ pgrep -af 'worker.sh|trap'
45 /bin/bash /home/ubuntu/scripts/worker.sh
46 bash -c trap "" TERM; while true; do sleep 1; done
ubuntu@web01:~$ pkill -f 'worker.sh|trap'
ubuntu@web01:~$ sleep 2
ubuntu@web01:~$ cat ~/logs/worker.log
17:27:33 启动，PID 45
17:27:34 收到 TERM，删除临时文件后退出
ubuntu@web01:~$ ls ~/logs/worker.tmp
ls: cannot access '/home/ubuntu/logs/worker.tmp': No such file or directory
ubuntu@web01:~$ pgrep -af 'worker.sh|trap'
46 bash -c trap "" TERM; while true; do sleep 1; done
ubuntu@web01:~$ pkill -KILL -f 'trap'
ubuntu@web01:~$ pgrep -af 'trap'; echo "退出码 $?"
退出码 1
```

（实测，进程号以你看到的为准。）

思路：`'worker.sh|trap'` 是正则里的"或"，一条 `pkill -f` 同时匹配两个程序；先 `pgrep -af` 看清匹配到了谁。TERM 之后 worker 收尾退出，忽略 TERM 的那个还在，只对它发 KILL。

### 练习 2

```bash
ubuntu@web01:~$ sudo -u shopapp sleep 600 &
ubuntu@web01:~$ sleep 600 &
ubuntu@web01:~$ pgrep -a -u ubuntu sleep
ubuntu@web01:~$ pgrep -a -u shopapp sleep
ubuntu@web01:~$ pkill -u ubuntu -x sleep
ubuntu@web01:~$ pgrep -a -u ubuntu sleep
ubuntu@web01:~$ pgrep -a -u shopapp sleep
ubuntu@web01:~$ sudo pkill -u shopapp -x sleep
```

实测（进程号以你看到的为准）：

```text
ubuntu@web01:~$ pgrep -a -u ubuntu sleep
89 sleep 600
ubuntu@web01:~$ pgrep -a -u shopapp sleep
71 sleep 600
ubuntu@web01:~$ pkill -u ubuntu -x sleep
ubuntu@web01:~$ pgrep -a -u ubuntu sleep
ubuntu@web01:~$ pgrep -a -u shopapp sleep
71 sleep 600
```

不加 `-u` 会怎样（实测）：

```bash
ubuntu@web01:~$ pkill -x sleep
pkill: killing pid 71 failed: Operation not permitted
```

ubuntu 自己的 sleep 照样被结束了，shopapp 的那个因为权限不够没动，但多了一行报错，退出码是 1，脚本里会被当成失败。

思路：`-u ubuntu` 限定用户，`-x sleep` 限定名字完全相同，两个条件同时满足才发信号。写上 `-u` 意图清楚，没有多余的报错，换成 sudo 执行时也不会误伤别人的进程。（测试时以 shopapp 身份启动 sleep 用的是 `runuser`，效果和 `sudo -u shopapp` 相同。）
