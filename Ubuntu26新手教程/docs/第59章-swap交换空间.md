# 第 59 章 swap：交换分区、交换文件和 WSL .wslconfig

> 所属部分：第九部分 磁盘管理　·　预计用时：80 分钟（阅读 45 分钟 + 动手 35 分钟）

## 这一章学什么

物理内存紧张时，Linux 可以把一部分不活跃的内存页移到磁盘上的 swap，为活跃任务腾出 RAM。swap 比 RAM 慢得多，不能把缺内存的机器变快；它提供缓冲和调度空间，也可能让系统在 OOM killer 结束进程前有更多处理余地。WSL 2 默认由 Windows 侧为整台 WSL 虚拟机提供 swap，配置位置与普通 Ubuntu 不同。

这一章讲：

- RAM、swap、页面换入换出和 OOM 的关系。
- `free`、`swapon --show`、`/proc/swaps` 和 `vm.swappiness` 怎样观察 swap。
- 交换分区和交换文件的选择、创建、启用、停用和永久配置。
- 为什么 swap 文件必须权限为 600、不能有空洞，以及怎样安全删除。
- WSL 2 的 `%UserProfile%\.wslconfig` 中 `swap`、`swapFile` 的作用和生效步骤。

学完后，你能判断系统是否在使用 swap，能在隔离文件中创建有效 swap 签名，并能为普通 Ubuntu 或 WSL 选择正确配置位置。

## 开始之前

- 已完成第 48–58 章，理解分区、文件、UUID、fstab 和 WSL 配置边界。
- 本章不会在写作环境真正启用新 swap。`swapon` 会改变整机内存策略，需要内核权限；受限容器中会失败。
- 练习文件固定为 `/tmp/ch59.swap`，不操作真实分区。
- 在内存压力很大的生产机上执行 `swapoff` 可能把页面搬回 RAM 并触发 OOM，不能随意尝试。

> 实测说明：在 Ubuntu 26.04.1 官方 WSL 根文件系统中，使用 util-linux 2.41.3 实测 `free`、`swapon --show`、`/proc/swaps`、`mkswap`、`file` 和 `blkid`。当前环境显示 2 GiB `/swapfile`、`vm.swappiness=10`。用 `dd` 创建 64 MiB 无空洞练习文件并成功写入 swap 签名；实际 `swapon` 因缺少权限返回 `Operation not permitted`。WSL 的 Windows 侧 `.wslconfig` 修改和重启均 ⚠ 未实机验证。

---

## 59.1 原理：swap 是内存页的后备位置

Linux 以页为单位管理虚拟内存。当 RAM 紧张时，内核可把近期不活跃、可恢复的匿名页写到 swap；以后进程再次访问时，再读回 RAM。这个过程叫换出和换入。

![内存压力下不活跃页面可换出到swap，访问时再换入RAM](images/ch59-01-换页原理.png)

*图 59-1　CPU 不能直接在 swap 中运行页面，使用前必须读回 RAM*

swap 不能替代 RAM：

- RAM 延迟远低于磁盘。
- 频繁换入换出会出现卡顿，称为 thrashing（抖动）。
- swap 只能缓解部分内存压力，不能修复内存泄漏。
- swap 和 RAM 都不足时，内核仍可能触发 OOM killer。

有 swap 不代表系统一定慢。少量不活跃页面在 swap 中，可以让 RAM 留给活跃进程和文件缓存。判断问题要看持续换页、I/O 等待和业务延迟，不能只看 Used 非零。

## 59.2 查看当前 swap

### free -h

本环境实测：

```bash
root@ZHANG-PC:~# free -h
               total        used        free      shared  buff/cache   available
Mem:            30Gi       2.3Gi        22Gi        50Mi       6.3Gi        28Gi
Swap:          2.0Gi          0B       2.0Gi
```

重点：

- `Swap total`：已启用 swap 总量。
- `Swap used`：当前写入 swap 的页面量。
- 内存仍优先看 `available`，不是只看 `free`。

### swapon --show

```bash
root@ZHANG-PC:~# swapon --show --bytes
NAME      TYPE       SIZE USED PRIO
/swapfile file 2147479552    0   -2
```

| 列 | 含义 |
|---|---|
| NAME | swap 分区或文件路径 |
| TYPE | `partition` 或 `file` |
| SIZE | 总容量；加 `--bytes` 后以字节显示 |
| USED | 已使用量 |
| PRIO | 优先级，数值高的先用 |

不加 `--bytes` 更易读：

```bash
swapon --show --output=NAME,TYPE,SIZE,USED,PRIO
```

### /proc/swaps

```bash
root@ZHANG-PC:~# cat /proc/swaps
Filename                                Type            Size            Used            Priority
/swapfile                               file            2097148         0               -2
```

`Size`、`Used` 默认单位是 KiB。它来自内核，是排查工具输出异常时的直接来源。

![free看总量，swapon看每个来源，proc swaps看内核登记表](images/ch59-02-查看swap.png)

*图 59-2　三个视角应互相对应*

## 59.3 vm.swappiness 表示什么

```bash
root@ZHANG-PC:~# sysctl vm.swappiness
vm.swappiness = 10
```

`vm.swappiness` 影响内核在回收匿名页和文件页时对 swap 的相对倾向。常见范围是 0–200；它不是“内存使用达到 10% 就开始 swap”，也不是硬阈值。

临时修改示例：

```bash
sudo sysctl vm.swappiness=20
```

重启后恢复。永久配置可写入单独文件：

```bash
printf 'vm.swappiness=20\n' | sudo tee /etc/sysctl.d/90-swappiness.conf
sudo sysctl --system
```

不要仅凭网上推荐值修改。数据库、桌面、容器宿主和 WSL 的工作负载不同。先用 `vmstat 1` 观察 `si`（swap in）和 `so`（swap out），结合延迟和 OOM 记录判断。

## 59.4 交换分区和交换文件怎样选

| 项目 | 交换分区 | 交换文件 |
|---|---|---|
| 创建前提 | 有独立分区 | 现有支持的 Linux 文件系统有空间 |
| 调整大小 | 通常要改分区 | 停用后重建文件较方便 |
| fstab 来源 | 常用 UUID | 使用绝对路径 |
| 灵活性 | 较低 | 较高 |
| 性能 | 正常配置下可用 | 正常配置下通常也可用 |

普通 Ubuntu 新增 swap 时，交换文件通常更简单。已有专用 swap 分区或组织有固定布局时可用分区。

限制：

- swap 文件不能是稀疏文件，物理块必须真实分配。
- 某些文件系统（特别是 Btrfs）对 swap 文件有额外要求，如禁用 COW、不能压缩和满足映射限制。
- 网络文件系统和不支持稳定块映射的文件系统不能随意放 swap。

Ubuntu WSL 根文件系统通常是 ext4，但仍应以 `findmnt -no FSTYPE /` 验证。

## 59.5 方法一：创建交换文件

### 第一步：确认空间和路径

```bash
df -hT /
findmnt -no TARGET,SOURCE,FSTYPE /
test ! -e /swapfile-new || { echo '/swapfile-new 已存在'; exit 1; }
```

本章正文用 `/tmp/ch59.swap` 做签名实测；长期配置示例用 `/swapfile-new`，避免覆盖系统已有 `/swapfile`。

### 第二步：分配真实数据块

最通用的演示用 `dd`：

```bash
sudo dd if=/dev/zero of=/swapfile-new bs=1M count=1024 status=progress
```

| 参数 | 作用 |
|---|---|
| `if=/dev/zero` | 输入无限零字节 |
| `of=/swapfile-new` | 固定的新文件路径 |
| `bs=1M` | 每次写 1 MiB |
| `count=1024` | 共写 1024 块，即 1 GiB |
| `status=progress` | 显示进度 |

`fallocate -l 1G` 更快，但在某些文件系统/存储层生成的布局可能不符合 swap 要求。本写作环境用 `truncate` 生成的 64 MiB 文件被 `swapon` 拒绝：

```text
swapon: /tmp/ch59.swap: skipping - it appears to have holes.
```

`truncate` 只改变逻辑长度，不保证分配物理块，不能用来创建 swap 文件。

### 第三步：先设权限，再写签名

```bash
sudo chmod 600 /swapfile-new
sudo mkswap -L SWAP_NEW /swapfile-new
```

权限 600 表示只有 root 可读写。swap 可能包含进程内存片段，权限过宽会泄露敏感数据。

### 第四步：启用和验证

```bash
sudo swapon /swapfile-new
swapon --show
free -h
```

⚠ 实际启用未实机验证。

**看到什么算做对**：`swapon --show` 多一行 `/swapfile-new`、TYPE 为 file、SIZE 符合计划；`free -h` 的 Swap total 增加约 1 GiB。

![交换文件从分配真实块到权限、签名、启用和验证逐步完成](images/ch59-03-交换文件流程.png)

*图 59-3　`mkswap` 只写签名，`swapon` 才向内核登记*

## 59.6 在普通文件中实测 mkswap

本节不启用 swap，只验证文件布局、权限和签名。

```bash
root@ZHANG-PC:~# f=/tmp/ch59-dd.swap
root@ZHANG-PC:~# dd if=/dev/zero of="$f" bs=1M count=64 status=progress
64+0 records in
64+0 records out
67108864 bytes (67 MB, 64 MiB) copied, 0.018 s, 3.9 GB/s
```

```bash
root@ZHANG-PC:~# chmod 600 "$f"
root@ZHANG-PC:~# mkswap -L CH59_DD "$f"
Setting up swapspace version 1, size = 64 MiB (67104768 bytes)
LABEL=CH59_DD, UUID=a5916a5b-fce1-434e-bd28-c2e3b792cedb
```

UUID 每次不同。验证：

```bash
root@ZHANG-PC:~# file "$f"
/tmp/ch59-dd.swap: Linux swap file, 4k page size, little endian, version 1, size 16383 pages, 0 bad pages, LABEL=CH59_DD, UUID=...
root@ZHANG-PC:~# blkid "$f"
/tmp/ch59-dd.swap: LABEL="CH59_DD" UUID="..." TYPE="swap"
```

尝试启用得到真实权限边界：

```bash
root@ZHANG-PC:~# swapon "$f"
swapon: /tmp/ch59-dd.swap: swapon failed: Operation not permitted
```

**看到什么算做对**：`mkswap` 成功、`file` 和 `blkid` 都识别 TYPE=swap；受限环境中的 `swapon` 失败被明确记录，没有伪造成启用成功。

清理：

```bash
rm -- "$f"
```

## 59.7 永久启用交换文件

先确认手工 `swapon` 成功，再备份 fstab：

```bash
sudo cp -a /etc/fstab "/etc/fstab.bak.$(date +%Y%m%d-%H%M%S)"
sudo nano /etc/fstab
```

添加：

```fstab
/swapfile-new none swap sw 0 0
```

六列：

1. 来源是绝对路径。
2. swap 没有挂载目录，写 `none`。
3. 类型是 `swap`。
4. 选项 `sw`。
5. dump 为 0。
6. fsck pass 为 0。

测试：

```bash
sudo findmnt --verify --verbose
sudo swapoff /swapfile-new
sudo swapon -a
swapon --show
```

⚠ 启停未实机验证。只有系统有足够 Available RAM 时才测试 `swapoff`；内存紧张时不要停用现有 swap。

## 59.8 方法二：交换分区

假设已在隔离练习盘创建专用分区 `/dev/loop7p2`，先核对：

```bash
part=/dev/loop7p2
lsblk -o NAME,PATH,TYPE,SIZE,FSTYPE,MOUNTPOINTS "$part"
findmnt -rn -S "$part"
sudo wipefs -n "$part"
```

确认它是本章练习分区、没有挂载、没有需要保留的签名后：

```bash
sudo mkswap -L CH59_PART "$part"
sudo blkid "$part"
sudo swapon "$part"
swapon --show
```

`mkswap` 会覆盖目标上的旧文件系统签名，绝不能对根分区或未知分区运行。

永久配置优先 UUID：

```fstab
UUID=实际swap-uuid none swap sw 0 0
```

⚠ 分区格式化和启用未实机验证。

### 分区和文件不要重复登记

若系统已有 WSL 提供的 swap，又在发行版里启用文件/分区 swap，`swapon --show` 会显示多个来源。除非有明确容量和优先级设计，否则会增加排查复杂度。

## 59.9 安全停用和删除交换文件

先观察使用量和内存余量：

```bash
free -h
swapon --show
```

若 Used 很大、Available RAM 不足，不执行 `swapoff`。安全流程：

```bash
sudo swapoff /swapfile-new
swapon --show
sudo nano /etc/fstab          # 只删除对应那一行
sudo findmnt --verify --verbose
sudo rm -- /swapfile-new
```

删除顺序不能颠倒：先从内核停用，再删 fstab 条目，最后删文件。若先删除仍在使用的文件，系统行为和空间回收会变得难以理解。

## 59.10 WSL 2 的 swap 在 Windows 侧配置

WSL 2 的多个发行版运行在 WSL 管理的轻量虚拟机中。Microsoft 文档规定：

- `.wslconfig` 位于 Windows 的 `%UserProfile%\.wslconfig`。
- 它对所有 WSL 2 发行版生效，不是单个 Ubuntu 独享。
- `[wsl2]` 下的 `swap` 控制 WSL 2 VM 的 swap 容量。
- 默认值为 Windows 内存大小的 25%，向上取整到 GiB。
- `swap=0` 禁用 WSL swap。
- `swapFile` 可指定 swap VHD 的绝对 Windows 路径，默认 `%Temp%\swap.vhdx`。

![Windows侧wslconfig配置整台WSL2虚拟机的swap，各发行版看到同一虚拟机资源](images/ch59-04-WSL边界.png)

*图 59-4　`.wslconfig` 不在 Ubuntu 的 `/etc` 中*

在 PowerShell 创建或编辑：

```powershell
PS C:\Users\zhang> notepad $env:USERPROFILE\.wslconfig
```

示例：

```ini
[wsl2]
memory=8GB
swap=4GB
swapFile=C:\\WSL\\swap.vhdx
```

Windows 路径中的反斜杠要按文档示例写成双反斜杠。目录应事先存在并有足够空间。

使配置生效：

```powershell
PS C:\Users\zhang> wsl --list --running
PS C:\Users\zhang> wsl --shutdown
PS C:\Users\zhang> wsl -d Ubuntu-26.04
```

`wsl --shutdown` 会停止所有 WSL 发行版，执行前保存工作并停止服务。⚠ 未实机验证。

回到 Ubuntu 验证：

```bash
free -h
swapon --show
cat /proc/swaps
```

**看到什么算做对**：Swap total 接近配置值，来源是 WSL 管理的 swap；其他 WSL 2 发行版也受同一全局配置影响。

## 59.11 WSL 中该选哪种方法

| 场景 | 推荐 |
|---|---|
| 调整整台 WSL 2 VM 的 swap | Windows WSL Settings 或 `%UserProfile%\.wslconfig` |
| 普通物理/虚拟 Ubuntu 服务器 | 交换文件或交换分区 + fstab |
| 临时学习 mkswap 格式 | `/tmp` 普通练习文件，不启用 |
| 单独给一个 WSL 发行版限制内存 | 不能靠全局 swap 区分；考虑应用/cgroup 限制 |

不要同时在 `.wslconfig` 和 Ubuntu fstab 中随意堆叠多个大 swap。先明确目标是“整台 WSL VM”还是“普通 Ubuntu 系统”。

## 59.12 反例和监控

### 反例：swap 越大，系统越快

swap 是慢速后备，不是性能升级。持续大量 `si/so` 说明内存压力；应找出进程、修复泄漏、调整工作集或增加 RAM。

### 反例：直接 swapoff -a

```bash
sudo swapoff -a
```

这会尝试停用所有 swap。若换出页面无法装回 RAM，可能失败或触发严重内存压力。应只停用明确目标，并先检查余量。

### 观察持续换页

```bash
vmstat 1
```

关注：

- `si`：每秒从 swap 读回的数据。
- `so`：每秒写到 swap 的数据。
- `wa`：CPU 等待 I/O 的比例。

偶尔非零不等于故障；持续高值并伴随响应变慢才需要排查。

![swap排查从容量和使用量开始，再看持续换页、IO等待和具体进程](images/ch59-05-排查流程.png)

*图 59-5　不要仅凭 swap Used 非零下结论*

---

## ⚠ 常见问题

### 问题 1：swapon 提示 insecure permissions

**现象**：swap 文件权限过宽，工具警告或拒绝使用。

**原因**：文件可能被其他用户读取，而其中可能包含敏感内存内容。

**处理步骤**：

1. 确认目标确实是计划中的 swap 文件。
2. `sudo chmod 600 /swapfile-new`。
3. `ls -l /swapfile-new` 确认仅 root 可读写。
4. 再运行 `mkswap`（若尚未创建签名）和 `swapon`。

**怎样算处理好**：权限为 `-rw-------`，启用时不再有权限警告。

**怎样预防**：创建文件后、写 swap 签名前立即设置 600。

### 问题 2：swapon 提示文件有 holes

**现象**：`skipping - it appears to have holes`。

**原因**：使用 `truncate` 创建了稀疏文件，或底层文件系统不能提供 swap 所需的稳定块映射。

**处理步骤**：

1. 不强制启用该文件。
2. `swapoff`（若曾启用）并删除这个练习文件。
3. 在支持的本地文件系统上用 `dd if=/dev/zero` 重新创建。
4. 重新设 600、运行 `mkswap` 和 `swapon`。

**怎样算处理好**：`swapon --show` 显示该文件且无 holes 警告。

**怎样预防**：不使用 `truncate` 创建 swap；了解 Btrfs 等文件系统的专门要求。

### 问题 3：swapoff 提示 Not enough memory

**现象**：停用失败，或系统在停用过程中明显卡顿。

**原因**：当前 swap 中的页面无法全部搬回可用 RAM。

**处理步骤**：

1. 不反复重试，不删除 swap 文件。
2. 停止可安全停止的高内存进程，释放 RAM。
3. 用 `free -h` 和 `swapon --show` 重新评估。
4. 安排维护窗口，必要时先增加临时 swap 或内存再迁移。

**怎样算处理好**：目标 swap Used 降低并成功停用，系统服务正常。

**怎样预防**：删除或缩 swap 前评估最坏内存需求，并保留余量。

### 问题 4：改了 .wslconfig，Ubuntu 里 swap 没变化

**现象**：保存配置后重新开终端，`free -h` 仍是旧值。

**原因**：WSL 2 VM 尚未完全停止，文件位置/节名/单位写错，或发行版是 WSL 1。

**处理步骤**：

1. 确认文件是 Windows `%UserProfile%\.wslconfig`。
2. 确认节为 `[wsl2]`，例如 `swap=4GB`。
3. PowerShell 运行 `wsl -l -v`，确认 VERSION 2。
4. 保存工作后运行 `wsl --shutdown`，重启发行版再验证。

**怎样算处理好**：`free`、`swapon --show` 和 `/proc/swaps` 显示新容量。

**怎样预防**：修改前记录旧值，明确 `.wslconfig` 是全局 Windows 文件。

### 问题 5：swap Used 非零，以为内存已经不够

**现象**：`free` 显示少量 swap 已用，但 MemAvailable 仍很高，系统也不卡。

**原因**：内核可能保留早先换出的不活跃页面，没有必要立刻换回。

**处理步骤**：

1. 看 `available`，不要只看 `free`。
2. 用 `vmstat 1` 观察 `si/so` 是否持续。
3. 检查业务延迟、I/O wait 和 OOM 日志。
4. 只有持续换页并影响业务时才进一步定位高内存进程。

**怎样算处理好**：能用持续指标判断是否有压力，不以单个 Used 数字误报。

**怎样预防**：监控 MemAvailable、swap 使用趋势、换页速率和业务延迟。

---

## 🎯 动手练习

### 练习 1：创建但不启用 swap 签名

用 `dd` 在 `/tmp/ch59-practice.swap` 创建 64 MiB 文件，设为 600，运行 `mkswap -L CH59_PRACTICE`，用 `file` 和 `blkid` 验证，然后删除。不要运行 `swapon`。

**验收标准**：文件恰好 67108864 字节；权限 600；`file` 显示 Linux swap file；`blkid` 显示 TYPE="swap"；未更改系统当前 swap。

### 练习 2：设计 WSL 2 的 4 GiB swap 配置

写出 `.wslconfig` 的位置和内容，列出安全生效步骤及 Ubuntu 端三个验证命令。说明配置作用范围和 `swap=0` 的含义。

**验收标准**：文件位于 Windows 用户目录；使用 `[wsl2]`、`swap=4GB`；执行 `wsl --shutdown` 前知道它会停止所有发行版；用 `free`、`swapon --show`、`/proc/swaps` 验证；明确配置对所有 WSL 2 发行版生效。

卡住了看文末参考答案。

## 📌 一句话总结

swap 是磁盘上的内存页后备，不是更慢的“额外 RAM”；普通 Ubuntu 可用权限 600、无空洞的交换文件或交换分区，WSL 2 则优先在 Windows `%UserProfile%\.wslconfig` 为整台虚拟机配置并重启验证。

## 参考资料

- [Microsoft Learn: Advanced settings configuration in WSL](https://learn.microsoft.com/en-us/windows/wsl/wsl-config)
- [swapon(8) - Linux manual page](https://man7.org/linux/man-pages/man8/swapon.8.html)
- [mkswap(8) - Linux manual page](https://man7.org/linux/man-pages/man8/mkswap.8.html)
- [proc_swaps(5) - Linux manual page](https://man7.org/linux/man-pages/man5/proc_swaps.5.html)
- [Ubuntu Community Help Wiki: SwapFaq](https://help.ubuntu.com/community/SwapFaq)

## 下一章

第 60 章学习磁盘满和 inode 满：用 `df`、`du`、`find` 和 `lsof +L1` 区分原因，并处理“文件删了但空间不释放”的打开文件。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->



































## 参考答案

### 练习 1

```bash
f=/tmp/ch59-practice.swap
dd if=/dev/zero of="$f" bs=1M count=64 status=progress
chmod 600 "$f"
stat -c '%A %a %s %n' "$f"
mkswap -L CH59_PRACTICE "$f"
file "$f"
blkid "$f"
rm -- "$f"
```

不要用 `truncate` 替代 `dd`。UUID 每次不同，不作为验收固定值。

### 练习 2

文件位置：`C:\Users\zhang\.wslconfig`，内容：

```ini
[wsl2]
swap=4GB
```

保存所有 WSL 工作并停止服务，然后在 PowerShell 执行：

```powershell
wsl --list --running
wsl --shutdown
wsl -d Ubuntu-26.04
```

进入 Ubuntu 后：

```bash
free -h
swapon --show
cat /proc/swaps
```

该设置控制整台 WSL 2 VM，会影响所有 WSL 2 发行版；`swap=0` 表示不创建 WSL swap。
