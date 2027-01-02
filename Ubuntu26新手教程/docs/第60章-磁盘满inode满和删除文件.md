# 第 60 章 磁盘满、inode 满和删了文件空间不释放

> 所属部分：第九部分 磁盘管理　·　预计用时：90 分钟（阅读 50 分钟 + 动手 40 分钟）

## 这一章学什么

`No space left on device` 不只表示数据块用完。文件系统还可能耗尽 inode、触发配额，或者已经因错误变成只读。另一类常见故障是：大日志已经 `rm`，`df` 却不下降，因为进程仍持有打开的文件描述符。排查必须先确认目标文件系统，再区分容量、inode 和打开文件。

这一章讲：

- `df -hT` 与 `df -i` 分别检查数据块和 inode。
- `du -x`、`find -xdev` 怎样在同一文件系统内逐层定位占用。
- 大文件、海量小文件、包缓存、日志和挂载点误写的处理方法。
- unlink 与打开文件描述符的关系，怎样用 `lsof +L1` 找到 deleted 文件。
- 为什么重启/重载服务通常比直接改 `/proc/PID/fd/FD` 更安全。

学完后，你能从报错出发判断是哪类空间耗尽，用证据找到占用者，并在释放空间后完成复测。

## 开始之前

- 已完成第 48–59 章，理解文件系统、挂载点、`df`、`du`、进程和 `lsof`。
- 删除没有回收站。先确认文件系统、路径、业务用途和备份，再清理。
- 本章的 inode 耗尽只发生在 `/tmp/ch60-inodes.img` 普通镜像中；deleted 文件实验只使用 `/tmp/ch60-open.log`。
- 不对宿主真实文件系统执行填满磁盘、填满 inode 或批量删除测试。

> 实测说明：在 Ubuntu 26.04.1 官方 WSL 根文件系统中实测 util-linux/coreutils、e2fsprogs 1.47.2 和 lsof。用 8 MiB 未挂载 ext4 镜像、128 个 inode 和 `debugfs` 安全复现 Free inodes=0；用 Python 打开 8 MiB 临时文件后删除，实测 `/proc/PID/fd/3 -> ... (deleted)`、`lsof +L1` 和读取恢复副本。没有填满任何真实挂载文件系统。

---

## 60.1 原理：一个文件至少消耗两类资源

文件系统既要保存文件内容的数据块，也要保存文件类型、权限、时间、块位置等元数据。ext4 使用 inode 表示文件对象。目录项把“名字”指向 inode。

![大文件主要消耗数据块，海量小文件可能先耗尽inode](images/ch60-01-块和inode.png)

*图 60-1　容量和 inode 是两张不同的余额表*

- 一个 50 GiB 大文件：消耗很多块，通常只消耗一个 inode。
- 一百万个空文件：几乎不消耗内容块，但消耗一百万个 inode，还会消耗目录元数据。
- inode 总数通常在 ext4 创建时确定，不能像普通空闲块那样临时借用。

因此两个命令缺一不可：

```bash
df -hT /出现问题的路径
df -i /出现问题的路径
```

传入具体路径很重要。`df` 会回答这个路径属于哪个文件系统，避免检查错盘。

## 60.2 固定排查顺序

![空间故障先确认文件系统，再区分块、inode、deleted文件和只读状态](images/ch60-02-排查树.png)

*图 60-2　先分类，后删除*

1. 记录完整报错、时间、命令和目标路径。
2. `findmnt -T 路径` 确认文件系统来源与挂载点。
3. `df -hT 路径` 看数据块。
4. `df -i 路径` 看 inode。
5. 数据块高：`du -x`、`find -xdev` 找目录和大文件。
6. inode 高：统计小文件密集目录。
7. `du` 解释不了 `df`：查 `lsof +L1`、挂载覆盖、保留块和快照。
8. 释放少量空间后先恢复服务，再做长期治理。

不要一看到 100% 就从 `/var/log` 随机删文件。误删当前数据库、审计日志或包管理元数据可能扩大故障。

## 60.3 实测 df：块和 inode 两个视角

本环境实际输出：

```bash
root@ZHANG-PC:~# df -hT / /tmp
Filesystem     Type   Size  Used Avail Use% Mounted on
/dev/loop0     xfs     88G  3.9G   84G   5% /
tmpfs          tmpfs   16G     0   16G   0% /tmp
```

```bash
root@ZHANG-PC:~# df -i / /tmp
Filesystem       Inodes  IUsed    IFree IUse% Mounted on
/dev/loop0     46013632 119145 45894487    1% /
tmpfs           4039706      1  4039705    1% /tmp
```

| 指标 | 判断 |
|---|---|
| `Use%` 接近 100%、`IUse%` 低 | 数据块空间问题 |
| `Use%` 不高、`IUse%` 接近 100% | inode 问题 |
| 两者都高 | 两类问题同时处理 |
| 两者都不高仍 ENOSPC | 查配额、项目限制、只读状态或应用自己的容量上限 |

`Avail` 可能小于 `Size - Used`。ext4 可为 root 保留一部分块，元数据和四舍五入也影响显示。不要把差值直接认定为“丢失空间”。

### 确认挂载和只读状态

```bash
findmnt -T /var/log -o TARGET,SOURCE,FSTYPE,OPTIONS
```

若 OPTIONS 包含 `ro`，写失败可能是文件系统只读，不是空间满。继续查：

```bash
journalctl -k -p warning..alert --since '30 min ago'
```

I/O error 或文件系统错误要按第 61 章处理，不应靠删除文件掩盖。

## 60.4 用 du 从目录向下定位

`df` 读取文件系统整体统计；`du` 累加目录树中能访问到的文件。

先看挂载点第一层：

```bash
sudo du -xhd1 /var 2>/tmp/ch60-du-errors.log | sort -h
```

参数：

| 参数 | 作用 |
|---|---|
| `-x` | 不跨到其他文件系统 |
| `-h` | 人类易读单位 |
| `-d1` | 只汇总当前目录下一层 |
| `2>...` | 单独保存权限/消失文件等错误，不悄悄丢弃证据 |
| `sort -h` | 按人类单位从小到大排序 |

本环境尾部实测：

```text
72K     /var/crash
648K    /var/log
149M    /var/cache
194M    /var/lib
344M    /var
```

发现 `/var/lib` 最大后，再进入一层：

```bash
sudo du -xhd1 /var/lib | sort -h
```

逐层缩小范围比直接 `du /` 更快、更容易解释。

### 不要跨文件系统

如果 `/var/lib/data` 是另一块数据盘，不加 `-x` 会把它算进 `/var`，但根文件系统可能并未占用这些块。先运行：

```bash
findmnt -R /var
```

## 60.5 用 find 找大文件

在单个文件系统中按实际文件长度排序：

```bash
sudo find /var -xdev -type f -printf '%s %p\n' 2>/tmp/ch60-find-errors.log |
  sort -nr | head -20
```

| 写法 | 作用 |
|---|---|
| `-xdev` | 不进入其他文件系统 |
| `-type f` | 只看普通文件 |
| `%s` | 字节大小 |
| `%p` | 完整路径 |
| `sort -nr` | 按数字从大到小 |
| `head -20` | 只显示前 20 个 |

本环境前几项实测包含：

```text
76792699 /var/lib/apt/lists/..._Packages
57958361 /var/cache/apt/pkgcache.bin
57892521 /var/cache/apt/srcpkgcache.bin
```

这只是定位证据，不表示都能直接删除。APT 管理的缓存应用 APT 命令清理，日志交给 journald/logrotate，数据库文件交给数据库工具。

### 按磁盘占用而不是逻辑长度

稀疏文件的逻辑长度可能很大，实际占块很少。对可疑文件比较：

```bash
ls -lh /path/file
sudo du -h /path/file
```

`ls` 显示逻辑长度，`du` 默认显示实际分配块。

## 60.6 安全释放空间的方法

### APT 缓存

```bash
sudo apt clean
```

它删除已下载的包缓存，不卸载已安装软件。先看：

```bash
sudo du -sh /var/cache/apt/archives
```

`apt autoremove` 会卸载软件包，含义不同，不能只为腾空间随意运行。

### systemd journal

先看占用：

```bash
journalctl --disk-usage
```

按保留量清理示例：

```bash
sudo journalctl --vacuum-size=500M
```

这是“把归档日志压到约 500 MiB”，不是删除当前正在写的全部日志。长期策略应配置 journald 上限，而不是每天手工清理。

### 应用日志

优先让应用或 logrotate 正常轮转，再重载/重启服务使它关闭旧文件。不要直接 `rm` 一个仍被服务打开的大日志；这正是“删了不释放”的来源。

### 临时文件

只删除确认属于自己、已过期且没有进程使用的文件。不要把下面这种命令当通用修复：

```bash
sudo rm -rf /tmp/*     # 危险反例
```

它可能删除其他用户或服务正在使用的 socket、锁和工作文件。

## 60.7 实测 inode 耗尽：只在普通镜像中

本节创建一个 8 MiB ext4 镜像，指定仅 128 个 inode，再用 `debugfs` 在**未挂载镜像**中创建空文件。不会消耗宿主文件系统的大量 inode。

### 创建受限 inode 的 ext4

```bash
root@ZHANG-PC:~# img=/tmp/ch60-inodes.img
root@ZHANG-PC:~# truncate -s 8M "$img"
root@ZHANG-PC:~# mkfs.ext4 -q -F -N 128 -L CH60_INODES "$img"
root@ZHANG-PC:~# dumpe2fs -h "$img" 2>/dev/null | grep -E 'Inode count:|Free inodes:'
Inode count:              128
Free inodes:              116
```

12 个 inode 已用于文件系统内部结构。

### 用 debugfs 创建文件直到失败

```bash
{ for i in $(seq 1 140); do echo "write /dev/null /f$i"; done; } > /tmp/ch60-debugfs.cmd
debugfs -w -f /tmp/ch60-debugfs.cmd "$img" > /tmp/ch60-debugfs.out 2>&1
```

关键错误：

```text
write: Could not allocate inode in ext2 filesystem
```

再次查看：

```bash
root@ZHANG-PC:~# dumpe2fs -h "$img" 2>/dev/null | grep -E 'Inode count:|Free inodes:'
Inode count:              128
Free inodes:              0
```

块并没有用完：

```bash
root@ZHANG-PC:~# e2fsck -fn "$img"
...
CH60_INODES: 128/128 files (0.8% non-contiguous), 1074/2048 blocks
```

文件系统只用了 1074/2048 个块，却没有 inode 可以创建新文件。

**看到什么算做对**：Free inodes=0、出现 allocate inode 错误，而已用块约一半；清楚证明 inode 和容量是两种资源。

清理：

```bash
rm -- /tmp/ch60-debugfs.cmd /tmp/ch60-debugfs.out "$img"
```

## 60.8 真实系统 inode 满怎样定位

先找哪个文件系统满：

```bash
df -i
```

再从目标挂载点逐层统计条目数。示例针对 `/var`：

```bash
sudo find /var -xdev -mindepth 1 -printf '%h\n' 2>/tmp/ch60-inode-errors.log |
  sort | uniq -c | sort -nr | head -20
```

它统计每个父目录下出现的条目数，帮助发现邮件队列、缓存、session、临时任务目录等小文件密集位置。

确认具体目录后：

```bash
sudo find /var/lib/example -xdev -type f | wc -l
sudo find /var/lib/example -xdev -type f -printf '%TY-%Tm-%Td %p\n' | sort | head
```

不要直接把“最老文件”全部删掉。先确认应用保留策略、文件是否仍被引用、是否需要归档。

长期方案可能包括：

- 修复应用未清理临时文件的缺陷。
- 配置缓存和日志保留上限。
- 迁移到新文件系统；ext4 inode 数通常不能在线随意增加。
- 创建新 ext4 时按预期小文件规模选择 inode 密度。

## 60.9 原理：为什么 rm 后空间可能不释放

Linux 的 `rm` 执行 unlink：删除目录项，也就是名字到 inode 的链接。如果进程仍持有打开的文件描述符，inode 和数据块仍有引用，内核不能释放它们。路径消失了，但进程仍可读写这个匿名文件对象。

![rm只删除目录项，进程的打开文件描述符仍引用inode，最后一个引用关闭后才释放块](images/ch60-03-deleted原理.png)

*图 60-3　目录项和打开文件描述符是两类引用*

空间释放条件是：

```text
硬链接数 = 0  并且  打开文件描述符数 = 0
```

服务持续写旧日志时，文件甚至会继续变大，却无法通过原路径看到。

## 60.10 实测 deleted 文件和 lsof +L1

### 创建并由进程打开

本实验写 8 MiB 文件，Python 只读打开后等待：

```bash
f=/tmp/ch60-open.log
dd if=/dev/zero of="$f" bs=1M count=8 status=none
python3 -c 'import time; f=open("/tmp/ch60-open.log","rb"); print(f.fileno(),flush=True); time.sleep(300)' > /tmp/ch60-fdnum &
pid=$!
sleep 1
printf 'PID=%s FD=%s\n' "$pid" "$(cat /tmp/ch60-fdnum)"
```

实测 FD 为 3。删除路径：

```bash
rm -- "$f"
ls -l "/proc/$pid/fd/3"
```

实测：

```text
lr-x------ 1 root root 64 ... /proc/7/fd/3 -> /tmp/ch60-open.log (deleted)
```

### 用 lsof 找到

```bash
root@ZHANG-PC:~# lsof +L1 /tmp
COMMAND PID USER FD   TYPE DEVICE SIZE/OFF NLINK NODE NAME
python3   7 root 3r   REG  0,120  8388608     0    2 /tmp/ch60-open.log (deleted)
```

- `+L1` 选择硬链接数小于 1 的打开文件。
- `NLINK=0` 表示目录项已全部删除。
- `SIZE/OFF=8388608` 是 8 MiB。
- `PID` 和 `FD` 指向占用进程和文件描述符。

限定某个文件系统的实际命令可用挂载点：

```bash
sudo lsof +L1 /var
```

若挂载点很大，命令可能需要时间。还可先用不限定路径的 `sudo lsof +L1`，再按 DEVICE 和 NAME 分析。

## 60.11 deleted 文件怎样处理

### 首选：让进程正常关闭文件

1. 确认 PID 属于哪个服务：

   ```bash
   ps -fp PID
   systemctl status 服务名 --no-pager
   ```

2. 若服务支持日志重开，执行官方 reload/rotate 流程。
3. 否则安排重启该服务，而不是重启整台机器。
4. 复查：

   ```bash
   sudo lsof +L1 /目标挂载点
   df -hT /目标挂载点
   ```

关闭最后一个 FD 后，数据块才释放。

### 需要先取回内容

只读打开的实验文件可以复制：

```bash
sudo cp "/proc/$pid/fd/3" /tmp/ch60-recovered.log
ls -lh /tmp/ch60-recovered.log
```

本章实测恢复副本为 8 MiB。真实服务若仍在写，复制期间内容会变化；恢复副本必须验证，不能假设是事务一致状态。

### 不推荐：直接截断进程 FD

网上常见：

```bash
sudo truncate -s 0 /proc/PID/fd/FD
```

这会立即改变进程正在使用的文件对象。应用可能不支持，偏移量可能异常，数据库文件更可能被破坏。除非应用文档和应急方案明确允许，否则不要使用。优先正常轮转或重启服务。

### 清理实验

```bash
kill "$pid"
wait "$pid" 2>/dev/null || true
rm -- /tmp/ch60-fdnum /tmp/ch60-recovered.log
```

## 60.12 为什么 df 和 du 可能不同

![df统计文件系统分配块，du只遍历可见目录树，两者范围和时点不同](images/ch60-04-df和du差异.png)

*图 60-4　差值是线索，不是直接结论*

常见原因：

- 已删除但仍打开的文件：`df` 算，`du` 找不到路径。
- 某目录原有文件被新挂载覆盖：底层文件仍占空间，但普通遍历看不到。
- `du` 跨入其他文件系统，而比较的是根文件系统的 `df`。
- ext4 保留块、文件系统元数据和单位取整。
- 文件在两次命令之间持续变化。
- 快照、reflink、稀疏文件等共享/逻辑大小语义。

排查时确保：

```bash
df -B1 /目标挂载点
sudo du -x -B1 -s /目标挂载点
```

使用相同字节单位和同一文件系统，再解释差异。

### 挂载点覆盖的检查

```bash
findmnt -R /目标挂载点
mountpoint /目标挂载点/子目录
```

不要为了查看被覆盖目录而在生产高峰直接卸载。安排维护窗口，或从其他命名空间/救援环境检查。

## 60.13 恢复后复测和长期预防

释放空间后不能只看 `rm` 没报错。完整复测：

```bash
findmnt -T /故障路径
df -hT /故障路径
df -i /故障路径
sudo lsof +L1 /目标挂载点
```

再执行原来失败的最小写入操作，确认应用恢复，并检查日志。

长期措施：

- 对 `Use%`、`IUse%`、增长速率分别告警。
- 给日志、journal、缓存、备份设置保留上限。
- 让应用正确轮转并重新打开日志。
- 容量规划保留应急余量，不等 100% 才处理。
- 把备份放在独立故障域，不把同盘旧副本算备份。

![处置闭环包含确认恢复和建立保留策略，不止删除一次文件](images/ch60-05-处置闭环.png)

*图 60-5　从证据到复测，再到防复发*

---

## ⚠ 常见问题

### 问题 1：df 显示 100%，du 加起来却小很多

**现象**：文件系统满，但可见目录占用无法解释差值。

**原因**：常见是 deleted 仍打开、挂载点覆盖、du 跨文件系统方式不一致或保留块。

**处理步骤**：

1. 用 `findmnt -T` 确认目标文件系统。
2. 用相同字节单位比较 `df -B1` 和 `du -x -B1 -s`。
3. 运行 `sudo lsof +L1 挂载点`。
4. 用 `findmnt -R` 检查子挂载；结合文件系统类型查保留块/快照。

**怎样算处理好**：差值有明确来源，关闭占用后 `df` 按预期下降。

**怎样预防**：监控 deleted 文件、日志轮转结果和挂载状态。

### 问题 2：df -h 还有空间，却不能创建新文件

**现象**：数据块使用率不高，创建文件仍报 No space left on device。

**原因**：inode 可能耗尽，也可能有配额或文件系统限制。

**处理步骤**：

1. `df -i 目标路径` 检查 IUse%。
2. inode 满时统计小文件密集目录。
3. 按应用保留策略归档或删除，不能随机批量删。
4. inode 未满时查用户/项目配额和只读状态。

**怎样算处理好**：IFree 恢复，最小创建测试成功，应用恢复。

**怎样预防**：同时监控块和 inode，限制缓存、session、队列小文件数量。

### 问题 3：删除大日志后 df 不下降

**现象**：路径已不存在，文件系统使用量不变，服务仍运行。

**原因**：服务还持有已删除文件的 FD，数据块不能释放。

**处理步骤**：

1. `sudo lsof +L1 挂载点` 找 PID、FD、SIZE/OFF。
2. 确认服务和业务影响。
3. 用服务支持的日志重开、reload 或计划重启关闭 FD。
4. 再查 lsof 和 df，不直接截断未知 FD。

**怎样算处理好**：对应 deleted 行消失，df Available 增加，服务正常写入新日志。

**怎样预防**：配置并测试 logrotate 的 postrotate/reload，监控轮转后旧 FD。

### 问题 4：清理时误删应用正在使用的文件

**现象**：空间可能释放，也可能变成 deleted 占用；应用报错或数据丢失。

**原因**：只按大小排序，没有确认文件用途、打开状态和应用生命周期。

**处理步骤**：

1. 停止进一步删除，保存命令和路径记录。
2. 用 `lsof`、服务日志和备份判断文件状态。
3. 从验证过的备份恢复必要文件。
4. 若进程仍持有只读 FD，可谨慎复制 `/proc/PID/fd/FD` 到新位置并验证。

**怎样算处理好**：应用数据从可靠来源恢复，服务和一致性检查通过。

**怎样预防**：清理前经过“所有者、用途、备份、打开状态、删除方法”五项确认。

### 问题 5：空间释放后很快又满

**现象**：手工清理只能维持几小时或几天。

**原因**：日志失控、任务重复输出、缓存无上限、备份循环或应用故障仍在持续增长。

**处理步骤**：

1. 定时记录目标目录增长速率。
2. 按时间和进程关联新文件，找到产生者。
3. 修复配置或应用缺陷，设置保留上限。
4. 建立容量与 inode 趋势告警并复测轮转。

**怎样算处理好**：增长率回到预期，保留策略自动执行，告警有足够处理提前量。

**怎样预防**：容量治理包含增长趋势、责任人和自动保留策略，不依赖临时手工删除。

---

## 🎯 动手练习

### 练习 1：在普通镜像中复现 inode 满

创建 8 MiB、128 inode 的 ext4 镜像，用 `debugfs` 写入空文件直到 inode 分配失败，比较前后的 Free inodes 和已用块，最后用 `e2fsck -fn` 检查并删除镜像。

**验收标准**：只操作 `/tmp/ch60-practice.img`；Free inodes 从 116 降到 0；块未耗尽；看到 `Could not allocate inode`；未挂载或填满宿主文件系统。

### 练习 2：复现并识别 deleted 文件

创建 8 MiB `/tmp/ch60-practice.log`，让 Python 只读打开并等待，删除路径后用 `/proc/PID/fd/FD` 和 `lsof +L1 /tmp` 验证；复制恢复副本，最后结束进程并清理。

**验收标准**：lsof 显示 NLINK=0、SIZE/OFF=8388608 和 `(deleted)`；恢复副本为 8 MiB；进程结束后 deleted 行消失；没有使用 `truncate /proc/...`。

卡住了看文末参考答案。

## 📌 一句话总结

空间故障先用 `findmnt` 确认文件系统，再用 `df -hT` 查块、`df -i` 查 inode、`du -x/find -xdev` 找可见占用；`df` 大于 `du` 时用 `lsof +L1` 查已删除但仍打开的文件，并优先让服务正常关闭 FD。

## 参考资料

- [df(1) - GNU Coreutils manual](https://www.gnu.org/software/coreutils/manual/html_node/df-invocation.html)
- [du(1) - GNU Coreutils manual](https://www.gnu.org/software/coreutils/manual/html_node/du-invocation.html)
- [lsof(8) manual](https://lsof.readthedocs.io/en/latest/manpage/)
- [unlink(2) - Linux manual page](https://man7.org/linux/man-pages/man2/unlink.2.html)
- [Ubuntu manpage: journalctl](https://manpages.ubuntu.com/manpages/resolute/en/man1/journalctl.1.html)

## 下一章

第 61 章学习文件系统检查和修复：为什么 fsck 要在卸载状态运行，怎样先只读检查、使用备用超级块，以及怎样用只读挂载取数据；选学用 mdadm 在镜像文件上理解软 RAID。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->



































## 参考答案

### 练习 1

```bash
img=/tmp/ch60-practice.img
truncate -s 8M "$img"
mkfs.ext4 -q -F -N 128 -L CH60_PRACTICE "$img"
dumpe2fs -h "$img" 2>/dev/null | grep -E 'Inode count:|Free inodes:'
{ for i in $(seq 1 140); do echo "write /dev/null /f$i"; done; } > /tmp/ch60.cmd
debugfs -w -f /tmp/ch60.cmd "$img" > /tmp/ch60.out 2>&1 || true
grep -m3 'Could not allocate inode' /tmp/ch60.out
dumpe2fs -h "$img" 2>/dev/null | grep -E 'Inode count:|Free inodes:'
e2fsck -fn "$img"
rm -- /tmp/ch60.cmd /tmp/ch60.out "$img"
```

### 练习 2

```bash
f=/tmp/ch60-practice.log
dd if=/dev/zero of="$f" bs=1M count=8 status=none
python3 -c 'import time; f=open("/tmp/ch60-practice.log","rb"); print(f.fileno(),flush=True); time.sleep(300)' > /tmp/ch60-fd &
pid=$!
sleep 1
fd=$(cat /tmp/ch60-fd)
rm -- "$f"
ls -l "/proc/$pid/fd/$fd"
lsof +L1 /tmp
cp "/proc/$pid/fd/$fd" /tmp/ch60-recovered.log
ls -lh /tmp/ch60-recovered.log
kill "$pid"
wait "$pid" 2>/dev/null || true
lsof +L1 /tmp
rm -- /tmp/ch60-fd /tmp/ch60-recovered.log
```

若 PID 或 FD 为空就停止，不拼接 `/proc` 路径。真实服务必须先识别业务影响，不能直接照搬实验中的 `kill`。
