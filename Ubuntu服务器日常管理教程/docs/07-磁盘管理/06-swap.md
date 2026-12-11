# 第 7-6 章 交换空间 swap

## 这一章解决什么问题

第 5-2 章看 `top` 时有一行 `MiB Swap`，第 5-5 章讲过内存耗尽时系统会结束进程（OOM）。**swap**（交换空间）是这两者之间的缓冲：内存不够时，系统把暂时不用的内存内容挪到磁盘上，腾出内存给正在用的程序，而不是立刻结束某个进程。

这一章讲清楚 swap 什么时候有用、什么时候反而说明有问题；查看服务器有没有 swap；在一台没有 swap 的服务器上创建一个 swap 文件，写进 fstab 让它开机自动启用；最后调整 `vm.swappiness`（系统多积极地使用 swap）。

## 开始之前

- 前面你已经会了：`free -h`、`vmstat` 的 `si`/`so`（第 5-2、5-6 章），OOM（第 5-5 章），`/etc/fstab`、`findmnt --verify`（第 7-3 章），`fallocate`（第 7-2 章）。
- 需要的环境：`ssh web01` 登录服务器。
- 本章的新概念有三个：**swap**、**swap 文件**、**`vm.swappiness`**。

> **关于本章的实测**：在测试虚拟机里实测（内存 2 GB，原本没有 swap）。创建 swap 文件、写 fstab、**重启后自动启用**、修改 swappiness 都是实测的。你的服务器用安装程序装的，**一般已经有一个 swap 文件 `/swap.img`**（⚠ 未实机验证，按 `swapon --show` 的结果为准），有的话 7-6.3 可以跳过，直接看 7-6.4。

---

## 7-6.1 swap 是什么

```mermaid
graph TB
    A["内存快用完了"] --> B{"有没有 swap"}
    B -->|"有"| C["把很久没用的内存内容<br/>写到 swap（磁盘）"]
    C --> D["腾出内存给正在用的程序<br/>以后用到再读回来，比较慢"]
    B -->|"没有"| E["OOM killer<br/>结束一个进程"]
```

| | 内存 | swap |
|---|---|---|
| 放在哪 | 内存条 | 磁盘上的一个分区或文件 |
| 速度 | 快 | 慢得多（几十到上千倍） |
| 作用 | 程序运行 | 内存不够时的"后备仓库" |

**swap 什么时候有用**：

- 内存偶尔不够（比如每天凌晨跑一次备份），有 swap 就慢一点挺过去，没有就有程序被结束；
- 有些程序启动后有一部分内存再也不用，放到 swap 里，把内存留给缓存，整体反而更快。

**swap 一直被大量使用、`vmstat` 的 `si`/`so` 一直不为 0**，说明内存确实不够，服务器会很慢（第 5-6 章）。这时 swap 只是在拖延问题，要加内存或者查是谁在吃内存。

![swap 是什么](image/7-6-01-swap是什么.png)

### 和 Windows 的对照

| | Windows Server | Ubuntu Server |
|---|---|---|
| 叫什么 | 虚拟内存、页面文件 | swap、交换空间 |
| 放在哪 | `C:\pagefile.sys` | swap 文件（如 `/swap.img`）或 swap 分区 |
| 在哪设置 | 系统属性 → 高级 → 性能 → 虚拟内存 | `mkswap`、`swapon`、`/etc/fstab` |
| 默认 | 系统自动管理大小 | 安装程序建一个固定大小的文件 |
| 调整使用积极程度 | 没有对应设置 | `vm.swappiness` |

---

## 7-6.2 查看有没有 swap

```bash
ubuntu@web01:~$ swapon --show
ubuntu@web01:~$ free -h
               total        used        free      shared  buff/cache   available
Mem:           1.9Gi       391Mi       1.4Gi       4.7Mi       241Mi       1.5Gi
Swap:             0B          0B          0B
```

（实测，测试虚拟机。）`swapon --show` 没有任何输出，`free -h` 的 `Swap` 一行全是 0：**没有 swap**。

你的服务器上大概是这样（⚠ 未实机验证）：

```text
NAME      TYPE SIZE USED PRIO
/swap.img file   4G   0B   -2
```

| 列 | 意思 |
|---|---|
| `NAME` | swap 文件或分区 |
| `TYPE` | `file` 文件、`partition` 分区 |
| `SIZE`、`USED` | 大小、已用 |
| `PRIO` | 优先级，有多个 swap 时先用优先级高的 |

---

## 7-6.3 创建一个 swap 文件

### 要多大

| 内存 | swap 建议 |
|---|---|
| 2 GB 及以下 | 和内存一样大 |
| 2~8 GB | 内存的一半到一样大 |
| 8 GB 以上 | 4 GB 左右就够 |

服务器不休眠（休眠才需要和内存一样大的 swap），不需要太大。先看磁盘还有没有地方：`df -h /`。

### 步骤 1：建文件

```bash
ubuntu@web01:~$ sudo fallocate -l 2G /swapfile
ubuntu@web01:~$ ls -lh /swapfile
-rw-r--r-- 1 root root 2.0G Dec 11 16:13 /swapfile
```

（实测。）`fallocate` 瞬间分配好 2 GB（第 7-2 章）。

### 步骤 2：设置权限

```bash
ubuntu@web01:~$ sudo chmod 600 /swapfile
ubuntu@web01:~$ ls -lh /swapfile
-rw------- 1 root root 2.0G Dec 11 16:13 /swapfile
```

（实测。）**swap 里可能有任何程序的内存内容**（密码、密钥），只能让 root 读写。

### 步骤 3：格式化成 swap，启用

```bash
ubuntu@web01:~$ sudo mkswap /swapfile
Setting up swapspace version 1, size = 2 GiB (2147479552 bytes)
no label, UUID=9d622442-99fa-4303-a01f-60ad6cfc7b23
ubuntu@web01:~$ sudo swapon /swapfile
ubuntu@web01:~$ swapon --show
NAME      TYPE SIZE USED PRIO
/swapfile file   2G   0B   -1
ubuntu@web01:~$ free -h
               total        used        free      shared  buff/cache   available
Mem:           1.9Gi       366Mi       1.5Gi       4.7Mi       244Mi       1.6Gi
Swap:          2.0Gi          0B       2.0Gi
```

（实测。）`mkswap` 把文件做成 swap 格式（相当于格式化），`swapon` 启用。`free -h` 里 `Swap` 变成 2.0Gi。

### 改坏一处试试：权限没改就 mkswap

```bash
ubuntu@web01:~$ sudo mkswap /swap2
mkswap: /swap2: insecure permissions 0644, fix with: chmod 0600 /swap2
Setting up swapspace version 1, size = 100 MiB (104853504 bytes)
ubuntu@web01:~$ sudo swapon /swap2
swapon: /swap2: insecure permissions 0644, 0600 suggested.
```

（实测，用一个 100 MB 的测试文件。）都只是警告，命令照样成功了，但其他用户能读到 swap 的内容。按提示 `chmod 600`。

### 步骤 4：写进 fstab，开机自动启用

```bash
ubuntu@web01:~$ echo '/swapfile  none  swap  sw  0  0' | sudo tee -a /etc/fstab
/swapfile  none  swap  sw  0  0
ubuntu@web01:~$ sudo findmnt --verify

0 parse errors, 0 errors, 2 warnings
none
   [W] non-bind mount source /swapfile is a directory or regular file
   [W] your fstab has been modified, but systemd still uses the old version;
       use 'systemctl daemon-reload' to reload
ubuntu@web01:~$ sudo systemctl daemon-reload
```

（实测。）swap 那一行的写法：第 1 列是文件路径，第 2 列写 `none`（swap 不挂载到目录），第 3 列 `swap`，选项 `sw`，最后两列都是 0。

`findmnt --verify` 对 swap 文件给了一个警告"挂载源是普通文件"：这是它没认出这一行是 swap，**可以忽略**，`0 errors` 就行。别忘了 `tee -a`。

### 步骤 5：重启确认

```bash
ubuntu@web01:~$ sudo reboot
```

重新登录后（实测）：

```bash
ubuntu@web01:~$ swapon --show
NAME      TYPE SIZE USED PRIO
/swapfile file   2G   0B   -1
```

**看到什么算做对**：重启后 `swapon --show` 里有 `/swapfile`，`free -h` 的 `Swap` 是 2.0Gi。

---

## 7-6.4 swap 被用上时是什么样子

测试时运行了一个占内存的程序，让内存不够用（实测，节选）：

```bash
ubuntu@web01:~$ free -h
               total        used        free      shared  buff/cache   available
Mem:           1.9Gi       271Mi       1.7Gi       4.5Mi       100Mi       1.6Gi
Swap:          2.0Gi       8.3Mi       2.0Gi
ubuntu@web01:~$ vmstat 1 2
procs -----------memory---------- ---swap-- -----io---- -system-- -------cpu-------
 r  b   swpd   free   buff  cache   si   so    bi    bo   in   cs us sy id wa st gu
 0  0   8484 1763468   3748  99076   29  113  2728   239 4638    2 17 24 59  0  0  0
 0  0   8484 1763356   3748  99112    0    0     0     0  184   75  0  0 100  0  0  0
```

`Swap` 的 `used` 变成 8.3Mi，`vmstat` 的 `swpd`（已用 swap，KB）是 8484。第一行（开机以来的平均）的 `si 29`、`so 113` 表示曾经有数据换入换出；第二行（此刻）是 0：程序结束后，已经不再交换了。

| 看到 | 说明 |
|---|---|
| `Swap used` 不为 0，但 `si`/`so` 现在是 0 | 以前用过，现在内存够，**正常**。已经换出去的内容不用时不会主动换回来 |
| `si`/`so` 每一秒都不为 0 | 内存正在不够用，服务器很慢，查 `ps --sort=-rss`（第 5-6 章） |
| `Swap used` 接近 `total` | swap 也快用完了，接下来就是 OOM（第 5-5 章） |

---

## 7-6.5 swappiness：多积极地使用 swap

```bash
ubuntu@web01:~$ cat /proc/sys/vm/swappiness
60
ubuntu@web01:~$ sysctl vm.swappiness
vm.swappiness = 60
```

（实测。）**`vm.swappiness`** 取值 0~200（常用 0~100），默认 60。数字越大，系统越早、越多地把内存内容放到 swap；越小，越尽量留在内存里，实在不够了才用 swap。

| 场景 | 建议值 |
|---|---|
| 一般的网站服务器、数据库 | `10`：尽量用内存，swap 只作后备 |
| 默认 | `60` |

### 临时修改

```bash
ubuntu@web01:~$ sudo sysctl vm.swappiness=10
vm.swappiness = 10
```

（实测。）立即生效，重启后恢复成 60。

### 永久修改

```bash
ubuntu@web01:~$ echo 'vm.swappiness = 10' | sudo tee /etc/sysctl.d/99-swappiness.conf
vm.swappiness = 10
ubuntu@web01:~$ sudo sysctl --system | grep -B1 swappiness
* Applying /etc/sysctl.d/99-swappiness.conf ...
--
vm.swappiness = 10
```

（实测，节选。）`/etc/sysctl.d/` 下的 `.conf` 文件在开机时读取（和第 3-5 章的 `apt.conf.d`、第 4-2 章的 `.service.d` 一样是"放一个小文件覆盖默认值"的做法），`sysctl --system` 现在就重新读一遍。重启后（实测）：

```bash
ubuntu@web01:~$ sysctl vm.swappiness
vm.swappiness = 10
```

---

## 7-6.6 关闭和删除 swap

```bash
ubuntu@web01:~$ sudo swapoff /swapfile
ubuntu@web01:~$ sudo nano /etc/fstab
ubuntu@web01:~$ sudo rm /swapfile
```

`swapoff` 停用（swap 里的内容会被读回内存，内存不够时会很慢或失败）；在 fstab 里删掉 `/swapfile` 那一行；最后删文件。**顺序不能反**：fstab 里还有那一行、文件却删了，开机时会报错（swap 那一行挂不上，系统一般还能启动，⚠ 未实机验证）。`swapoff -a` 停用所有 swap，`swapon -a` 按 fstab 启用所有 swap（都实测过）。

调大 swap 文件：`swapoff` → `fallocate -l 4G` 重新建 → `chmod 600` → `mkswap` → `swapon`，fstab 不用改。

---

## 🧱 类比

内存是办公桌，swap 是旁边的档案柜。桌子放满了，把暂时不看的文件放进档案柜，桌上腾出地方；要用时再从柜子里取，比直接在桌上拿慢得多。没有档案柜，桌子满了就只能把某个人的东西直接扔掉（OOM）。swappiness 是你多爱收拾：数字大，桌上稍微一乱就往柜子里塞；数字小，桌子快放不下了才动柜子。要是一整天都在桌子和柜子之间来回搬（`si`/`so` 不停），说明该换张大桌子了（加内存）。

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| `insecure permissions 0644` | swap 文件权限太宽（实测） | `sudo chmod 600 /swapfile` |
| 重启后 swap 没了 | 只 `swapon` 了，没写 fstab | 加 `/swapfile none swap sw 0 0` |
| `findmnt --verify` 对 swap 行报 `[W] … regular file` | 它没认出 swap 行（实测） | 只是警告，`0 errors` 即可 |
| `Swap used` 有几十 MB，就以为内存不够 | 以前换出去的，没用到不会换回 | 看 `vmstat` 的 `si`/`so` 现在是不是 0 |
| `si`/`so` 一直不为 0，服务器很慢 | 内存确实不够 | 找出吃内存的进程；加内存 |
| 改了 swappiness，重启后又是 60 | 只用 `sysctl` 临时改了 | 写进 `/etc/sysctl.d/99-swappiness.conf` |
| 删了 swap 文件，fstab 里还留着那一行 | 顺序反了 | 先 `swapoff`、删 fstab 行、再删文件 |

---

## 🎯 动手练习

### 练习 1：确认你的服务器的 swap 情况

查出你的服务器有没有 swap、多大、是文件还是分区、写在 fstab 的哪一行、swappiness 是多少。

**验收标准**：说出 `swapon --show`、`free -h`、`grep swap /etc/fstab`、`sysctl vm.swappiness` 各自的结果。

### 练习 2：再加 1 GB swap，然后去掉

再建一个 1 GB 的 swap 文件 `/swapfile2`，启用后 `free -h` 的 swap 总量增加 1 GB；然后按正确顺序把它停用、删除。（这个不用写进 fstab。）

**验收标准**：启用后 `swapon --show` 里有两行；删除后只剩原来的一行，`ls /swapfile2` 提示文件不存在。

卡住了看文末参考答案。

---

## 📌 一句话总结

swap 是内存不够时的后备；建文件要 chmod 600、mkswap、swapon，再写 fstab；服务器 swappiness 设 10；si/so 一直不为 0 才说明内存不够。

## 下一章

[第 7-7 章 磁盘故障：只读、文件系统检查、硬盘健康](07-磁盘故障.md)：文件系统突然变成只读的原因和处理；内核日志里的 I/O 错误；`fsck` 怎么用；`smartctl` 看硬盘健康。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

```bash
ubuntu@web01:~$ swapon --show
ubuntu@web01:~$ free -h
ubuntu@web01:~$ grep swap /etc/fstab
ubuntu@web01:~$ sysctl vm.swappiness
```

（测试虚拟机按本章做完后的结果：`/swapfile file 2G`；fstab 里是 `/swapfile  none  swap  sw  0  0`；swappiness 10。都已实测。你的服务器上很可能是 `/swap.img`、swappiness 60，⚠ 未实机验证。）

思路：`swapon --show` 看现在启用了什么，`fstab` 看开机会启用什么，两者应该一致。

### 练习 2

```bash
ubuntu@web01:~$ sudo fallocate -l 1G /swapfile2
ubuntu@web01:~$ sudo chmod 600 /swapfile2
ubuntu@web01:~$ sudo mkswap /swapfile2
ubuntu@web01:~$ sudo swapon /swapfile2
ubuntu@web01:~$ swapon --show
ubuntu@web01:~$ free -h
ubuntu@web01:~$ sudo swapoff /swapfile2
ubuntu@web01:~$ sudo rm /swapfile2
ubuntu@web01:~$ swapon --show
ubuntu@web01:~$ ls /swapfile2
```

（每条命令的输出格式与 7-6.3 实测的相同；最后一条显示 `ls: cannot access '/swapfile2': No such file or directory`。）

思路：先 `chmod` 再 `mkswap` 就不会有权限警告；没写进 fstab 的 swap，`swapoff` 后直接删除即可。
