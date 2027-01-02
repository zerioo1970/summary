# 第 61 章 文件系统检查修复、只读取数和软 RAID 入门

> 所属部分：第九部分 磁盘管理　·　预计用时：100 分钟（阅读 60 分钟 + 动手 40 分钟；软 RAID 为选学）

## 这一章学什么

文件系统报告错误、设备意外断开或挂载失败时，最重要的原则不是立刻执行“自动修复”，而是先停止写入、确认设备与文件系统类型、保存故障证据和重要数据，再在卸载状态做只读检查。修复会改变元数据，可能把无法归属的内容移到 `lost+found`，因此必须有备份和验收。

本章最后选学 Linux 软件 RAID。RAID 1 把相同数据写到两个成员，允许单个成员故障后继续服务，但误删、文件系统损坏和勒索加密会同步发生，不能替代备份。

这一章讲：

- `fsck` 与 `e2fsck` 的关系，为什么检查前必须卸载。
- 如何先 `e2fsck -fn`，理解退出码，再决定是否修复。
- ext4 备用超级块、XFS `xfs_repair -n` 和高风险选项的边界。
- 用 `mount -o ro,noload` 或 `debugfs` 尽量只读取数。
- 用两个隔离 loop 镜像理解 mdadm RAID 1 的创建、降级、重建和清理。

学完后，你能写出“保护现场 → 只读检查 → 修复 → 再检查 → 只读取数/正常挂载”的安全计划，并能解释 RAID 与备份的区别。

## 开始之前

- 已完成第 48–60 章，理解镜像、loop、文件系统、挂载、日志和空间故障。
- 所有修复实验只操作 `/tmp/ch61-*.img`。不得对 WSL 根盘、Windows 磁盘或未知真实设备运行 `fsck -y`、`xfs_repair`、`mdadm --create`。
- 真实设备出现 I/O error 时，继续反复扫描可能加重损坏。优先断开写入，用 GNU ddrescue 等工具制作副本，再对副本分析；本章不展开硬件数据恢复。
- 重要数据没有独立备份时，不做写入式修复。

> 实测说明：在 Ubuntu 26.04.1 官方 WSL 根文件系统中，使用 e2fsprogs 1.47.2 在普通 64 MiB ext4 镜像中可控地破坏空闲块计数，实测 `e2fsck -fn` 发现、`e2fsck -fy` 修复和再次只读检查；用 `debugfs` 从未挂载 ext4 镜像读出文件。安装并核对 mdadm 4.5；普通文件被明确拒绝为 `not a block device`。写作容器没有 loop、挂载和 md 内核阵列权限，因此真实只读挂载和 RAID 1 创建/降级/重建均 ⚠ 未实机验证。

---

## 61.1 原理：文件系统为什么需要检查

文件系统维护多组互相关联的元数据，例如：

- 超级块记录整体大小、状态和特性。
- 块位图记录哪些数据块空闲。
- inode 位图记录哪些 inode 已使用。
- inode 指向文件的数据块。
- 目录项把文件名指向 inode。
- 日志记录尚未完全提交的元数据事务。

断电、内核/驱动故障、存储介质错误或强制拔盘，可能让这些记录不一致。例如位图说某块空闲，inode 却仍引用它。

![fsck核对超级块、位图、inode、目录和引用计数之间是否一致](images/ch61-01-fsck核对.png)

*图 61-1　检查的是多份元数据之间的约束关系*

日志文件系统能在崩溃后重放已记录事务，缩短恢复时间，但日志不能修复硬件返回的坏数据，也不能找回用户误删内容。ext4 有 journal 仍可能需要 `e2fsck`。

## 61.2 fsck 是调度器，不是一种通用修复算法

`fsck` 根据文件系统类型调用专用工具：

| 类型 | 检查/修复工具 | 关键边界 |
|---|---|---|
| ext2/3/4 | `e2fsck`（也叫 `fsck.ext4`） | 必须在卸载状态检查；支持修复和备用超级块 |
| XFS | `xfs_repair` | `fsck.xfs` 通常不做传统检查；先 `xfs_repair -n` |
| vfat | `fsck.vfat` | 规则与 ext4 不同 |
| Btrfs | `btrfs check` | `--repair` 风险高，不能照搬 ext4 参数 |

先确认类型：

```bash
lsblk -f
sudo blkid /dev/练习设备
findmnt -S /dev/练习设备
```

可用 `fsck -N` 只打印计划调用的程序，不执行：

```bash
sudo fsck -N /dev/loop7p1
```

`fsck` 的 `-N` 与 `e2fsck` 的 `-n` 含义不同：前者不执行，后者执行检查但对修复问题回答 no。

## 61.3 为什么必须先卸载

检查工具读取一组元数据并推断一致性。若文件系统仍挂载，内核和应用可能在检查过程中继续修改块、inode 和目录；工具看到的是不断变化的现场，结论无效，写入修复还可能与内核冲突。

![挂载文件系统仍在变化，离线镜像边界固定后检查结果才可解释](images/ch61-02-离线检查.png)

*图 61-2　“只读检查命令”不等于“可检查正在写入的文件系统”*

安全门：

```bash
dev=/dev/loop7p1
findmnt -rn -S "$dev"
```

若有输出：

1. 停止使用它的服务。
2. `cd ~`，退出挂载点。
3. 用 `lsof`/`fuser` 找占用。
4. 正常 `umount`。
5. 再确认 `findmnt -rn -S "$dev"` 无输出。

根文件系统无法在正常运行中卸载。真实服务器应从救援系统、安装介质或 initramfs 维护环境检查。WSL 根文件系统修复涉及 Windows 侧 VHDX 备份与离线处理，不能在当前发行版里直接对已挂载根盘运行 fsck。

## 61.4 固定安全流程

![文件系统故障从停止写入和备份开始，修复后还要复查和读回数据](images/ch61-03-修复流程.png)

*图 61-3　修复不是第一步，也不是最后一步*

1. **停止写入**：停止服务，不再重试会写盘的操作。
2. **记录现场**：错误、时间、设备路径、`lsblk -f`、`findmnt`、内核日志。
3. **判断硬件风险**：有 I/O error、掉盘、异响时先做镜像，不反复 fsck。
4. **备份/克隆**：对重要数据保存可回退副本。
5. **确认卸载**：检查进程占用和挂载状态。
6. **只读检查**：ext4 用 `e2fsck -fn`；XFS 用 `xfs_repair -n`。
7. **评估输出**：知道将修改什么，再决定修复。
8. **写入修复**：在副本或已备份练习设备上执行。
9. **再次只读检查**：确认无未处理错误。
10. **先只读挂载/取数**：验证关键文件，再恢复写入和服务。

## 61.5 实测：制造一个可控 ext4 元数据错误

本节只改变普通镜像的超级块空闲计数。它不是模拟所有真实损坏，但能展示检查、修复和复核。

### 第一步：创建 64 MiB ext4

```bash
root@ZHANG-PC:~# img=/tmp/ch61-bad.img
root@ZHANG-PC:~# truncate -s 64M "$img"
root@ZHANG-PC:~# mkfs.ext4 -q -F -L CH61_BAD "$img"
root@ZHANG-PC:~# dumpe2fs -h "$img" 2>/dev/null | grep -E 'Block count:|Free blocks:'
Block count:              16384
Free blocks:              14287
```

### 第二步：只在练习镜像中写错计数

```bash
root@ZHANG-PC:~# debugfs -w -R 'set_super_value free_blocks_count 1' "$img"
```

- `debugfs -w` 会写入，真实设备上极其危险。
- `set_super_value` 直接改超级块字段。
- 本命令只用于刚创建、可删除的练习镜像。

不要把它当作修复命令。

### 第三步：只读检查

```bash
root@ZHANG-PC:~# e2fsck -fn "$img"
Free blocks count wrong (1, counted=14287).
Fix? no
CH61_BAD: 12/16384 files (8.3% non-contiguous), 16383/16384 blocks
```

参数：

| 参数 | 作用 |
|---|---|
| `-f` | 即使状态标记为 clean 也完整检查 |
| `-n` | 对所有修复询问回答 no，不写入 |

本次实测退出码是 0，即使输出明确报告 `Free blocks count wrong`。这说明**不能只看退出码**；必须阅读完整输出。本错误在 `-n` 下未被修复，工具对最终状态的退出码处理与错误类别有关。

### 第四步：修复练习副本

```bash
root@ZHANG-PC:~# e2fsck -fy "$img"
Free blocks count wrong (1, counted=14287).  Fix? yes
CH61_BAD: ***** FILE SYSTEM WAS MODIFIED *****
CH61_BAD: 12/16384 files (8.3% non-contiguous), 2097/16384 blocks
```

`-y` 对所有问题回答 yes。本章只在可丢弃镜像使用；真实数据更适合交互确认或先使用 `-p` 做工具判定为安全的自动修复。

本次退出码为 1，表示“文件系统错误已修正”，不是命令失败。

### 第五步：再次只读检查

```bash
root@ZHANG-PC:~# e2fsck -fn "$img"
e2fsck 1.47.2 (1-Jan-2025)
Pass 1: Checking inodes, blocks, and sizes
Pass 2: Checking directory structure
Pass 3: Checking directory connectivity
Pass 4: Checking reference counts
Pass 5: Checking group summary information
CH61_BAD: 12/16384 files (8.3% non-contiguous), 2097/16384 blocks
```

退出码为 0，且不再报告计数错误。

**看到什么算做对**：第一次检查指出 1 与 14287 不一致；修复输出 `FILE SYSTEM WAS MODIFIED`；第二次检查完成五个阶段且无错误。

```bash
rm -- "$img"
```

## 61.6 e2fsck 退出码怎样读

退出码是可按位组合的：

| 值 | 含义 |
|---|---|
| 0 | 没有错误 |
| 1 | 文件系统错误已修正 |
| 2 | 错误已修正，系统应重启 |
| 4 | 仍有未修正错误 |
| 8 | 运行错误 |
| 16 | 用法/语法错误 |
| 32 | 用户取消 |
| 128 | 共享库错误 |

执行后立即保存：

```bash
sudo e2fsck -f /dev/练习设备
rc=$?
printf 'e2fsck exit=%s\n' "$rc"
```

在脚本中不能把所有非零都当成同一种失败，也不能只靠 0 判断输出没有警告。保存完整日志并结合退出码。

### -p、-y 和交互式

- `e2fsck -p`：自动修复工具认为可安全修复的问题；遇到需管理员判断的错误会停止。
- `e2fsck -y`：对所有问题回答 yes，可能做大量改变。
- 不加两者：逐项询问，适合能理解输出的管理员。
- `-n`：只读检查，先用它评估。

## 61.7 超级块损坏和备用超级块

ext4 会在部分块组保存备用超级块。主超级块损坏时，`e2fsck` 可能建议备用位置。

先在相同布局的**练习/副本**上查看可能位置：

```bash
sudo mke2fs -n /dev/练习设备
```

`-n` 表示不创建文件系统，只显示会采用的参数和备用超级块位置。但若自动推断的块大小、特性与原文件系统不同，位置可能不适用。更可靠的来源包括最初 mkfs 记录、`dumpe2fs` 输出和备份文档。

使用示例：

```bash
sudo e2fsck -b 32768 /dev/练习设备
```

这里的 `32768` 只是示例，不能复制到未知设备。选错备用超级块可能得到错误判断。

在真实故障中，先对设备做镜像，再在副本上尝试不同备用超级块。不要用 `mke2fs`（不带 `-n`）“重建超级块”，那会创建新文件系统元数据并覆盖现场。

## 61.8 XFS：用 xfs_repair，不照搬 fsck.ext4

先确认卸载：

```bash
findmnt -rn -S /dev/vg_lab/xfsdata
```

只读检查：

```bash
sudo xfs_repair -n /dev/vg_lab/xfsdata
```

`-n` 表示 no modify。阅读输出后，已备份且设备健康时才运行：

```bash
sudo xfs_repair /dev/vg_lab/xfsdata
```

⚠ XFS 修复未实机验证。

如果提示脏日志需要先挂载重放，优先在可控环境按官方流程处理。`xfs_repair -L` 会清除日志，可能丢失尚未提交的元数据更新，只能作为明确理解后果的最后手段，不能因为普通命令报错就直接加 `-L`。

`fsck.xfs` 通常只提示 XFS 在挂载时处理日志，并不执行 ext4 风格检查。因此“运行 fsck 没报错”不能证明 XFS 元数据已全面检查。

## 61.9 只读挂载：先取出重要数据

修复后先只读挂载，可减少进一步写入：

```bash
sudo mkdir -p /mnt/ch61-recovery
sudo mount -o ro,noload /dev/loop7p1 /mnt/ch61-recovery
findmnt /mnt/ch61-recovery -o TARGET,SOURCE,FSTYPE,OPTIONS
```

- `ro` 请求只读。
- ext4 的 `noload` 阻止加载/重放 journal，减少挂载时写入。
- 不重放日志可能看到较旧或不一致的状态，适合保护现场取数，不代表可正常运营。

复制到另一个健康文件系统：

```bash
sudo rsync -aHAX --numeric-ids /mnt/ch61-recovery/ /健康备份盘/ch61-recovery/
```

验证关键文件、数量、权限和校验值后再考虑修复原盘。

XFS 脏日志只读取数可能需要 `-o ro,norecovery`；同样可能得到不一致视图，必须依据 XFS 官方文档和故障场景操作。

⚠ 真实只读挂载与复制未实机验证。

## 61.10 无挂载权限时用 debugfs 只读查看 ext4

本环境用 `debugfs` 从未挂载普通镜像取回一个文件。

创建实验内容：

```bash
img=/tmp/ch61-read.img
printf 'chapter 61 recovery\n' > /tmp/ch61-source.txt
truncate -s 32M "$img"
mkfs.ext4 -q -F -L CH61_READ "$img"
debugfs -w -R 'write /tmp/ch61-source.txt /readme.txt' "$img"
```

只读查看 inode：

```bash
root@ZHANG-PC:~# debugfs -R 'stat /readme.txt' "$img"
Inode: 13   Type: regular    Mode:  0644
User: 0   Group: 0   Size: 20
Links: 1   Blockcount: 8
```

读取和导出：

```bash
root@ZHANG-PC:~# debugfs -R 'cat /readme.txt' "$img"
chapter 61 recovery
root@ZHANG-PC:~# debugfs -R 'dump /readme.txt /tmp/ch61-recovered.txt' "$img"
root@ZHANG-PC:~# cat /tmp/ch61-recovered.txt
chapter 61 recovery
```

不加 `-w` 时，`debugfs` 默认只读打开。它不会自动恢复完整目录树、ACL、扩展属性和应用一致性，适合在受限环境检查/提取单个 ext 文件，不替代正式恢复工具。

清理：

```bash
rm -- /tmp/ch61-source.txt /tmp/ch61-recovered.txt "$img"
```

## 61.11 修复后的验收

修复工具“完成”不等于业务数据正确。至少验证：

```bash
# 卸载状态再次检查
sudo e2fsck -fn /dev/练习ext4设备

# 只读挂载后确认
findmnt /mnt/ch61-recovery
sudo find /mnt/ch61-recovery/lost+found -mindepth 1 -maxdepth 1 -ls
```

`lost+found` 里可能出现无法恢复原路径的 inode 内容。它们通常没有原文件名，需要根据内容、时间和业务记录识别。

然后：

- 对关键文件做校验或应用级一致性检查。
- 查内核日志是否仍有 I/O error。
- 确认设备健康，不只是元数据暂时可读。
- 先恢复少量业务，持续观察，再完全开放写入。

## 61.12 选学：软 RAID 的原理和边界

Linux MD（multiple devices）用内核 md 驱动把多个块设备组成阵列，`mdadm` 用于创建和管理。

| 级别 | 最少成员 | 可用容量（同尺寸盘） | 单盘故障容忍 | 特点 |
|---|---:|---:|---:|---|
| RAID 0 | 2 | 成员容量之和 | 0 | 条带化，任一盘坏则阵列损坏 |
| RAID 1 | 2 | 一块盘容量 | 1（两成员时） | 镜像，适合入门理解冗余 |
| RAID 5 | 3 | `(N-1) × 单盘` | 1 | 有校验，重建压力更高 |
| RAID 6 | 4 | `(N-2) × 单盘` | 2 | 双校验 |
| RAID 10 | 4 | 约一半总容量 | 视故障组合 | 镜像加条带 |

![RAID1把相同块写到两个成员，一个成员故障时仍可从另一个读取](images/ch61-04-RAID1.png)

*图 61-4　冗余提高可用性，但两个成员中的错误内容也会相同*

RAID 不能防：

- 用户误删或应用覆盖。
- 文件系统逻辑损坏。
- 勒索软件加密。
- 控制器/电源同时损坏多个成员。
- 火灾、盗窃等同地点故障。

所以仍需独立、可恢复验证的备份。

## 61.13 mdadm 当前实测边界

安装版本：

```text
mdadm - v4.5 - 2025-12-16 - Ubuntu 4.5-5ubuntu1.1
```

普通文件不能直接成为成员：

```text
mdadm: /tmp/ch61-md1.img is not a block device.
```

退出码为 2。必须先用 loop 把练习镜像呈现为块设备。当前写作容器不能创建 loop，也不能创建 md 阵列，因此以下流程均标为 ⚠ 未实机验证。

## 61.14 用两个隔离 loop 镜像创建 RAID 1

### 第一步：准备成员

```bash
img1=/tmp/ch61-raid1.img
img2=/tmp/ch61-raid2.img
truncate -s 256M "$img1"
truncate -s 256M "$img2"
loop1=$(sudo losetup --find --show "$img1")
loop2=$(sudo losetup --find --show "$img2")
printf '%s\n%s\n' "$loop1" "$loop2"
```

安全门：

```bash
[[ $loop1 == /dev/loop[0-9]* && $loop2 == /dev/loop[0-9]* ]] || exit 1
[[ $loop1 != "$loop2" ]] || exit 1
lsblk -o NAME,PATH,TYPE,SIZE,FSTYPE,MOUNTPOINTS "$loop1" "$loop2"
sudo wipefs -n "$loop1" "$loop2"
```

必须是本章两个 256 MiB 空 loop，无挂载和需保留签名。

### 第二步：创建阵列

```bash
sudo mdadm --create /dev/md/ch61 \
  --metadata=1.2 \
  --level=1 \
  --raid-devices=2 \
  --bitmap=internal \
  "$loop1" "$loop2"
```

参数：

| 参数 | 作用 |
|---|---|
| `--create /dev/md/ch61` | 创建命名 md 设备 |
| `--metadata=1.2` | 使用 1.2 版 md 元数据 |
| `--level=1` | RAID 1 镜像 |
| `--raid-devices=2` | 两个活动成员 |
| `--bitmap=internal` | 内部 write-intent bitmap，帮助重建定位变化块 |

不要加 `--force` 绕过成员检查。

### 第三步：监控同步

```bash
cat /proc/mdstat
sudo mdadm --detail /dev/md/ch61
```

`[UU]` 表示两个成员都在线；`[U_]` 表示一个缺失。初始同步完成前也可使用阵列，但练习应等待同步结束再做故障模拟。

**看到什么算做对**：level 为 raid1，两个 Active Devices，State 为 clean，`/proc/mdstat` 显示 `[UU]`。

### 第四步：在阵列设备上建文件系统

```bash
sudo mkfs.ext4 -L CH61_RAID1 /dev/md/ch61
sudo mkdir -p /mnt/ch61-raid
sudo mount /dev/md/ch61 /mnt/ch61-raid
printf 'raid1 practice\n' | sudo tee /mnt/ch61-raid/check.txt
sudo cat /mnt/ch61-raid/check.txt
findmnt /mnt/ch61-raid
```

文件系统建在 `/dev/md/ch61` 上，不分别建在两个成员上。

![镜像文件先映射为loop，再组成md RAID1，文件系统只创建在md设备上](images/ch61-05-md层次.png)

*图 61-5　md 设备是文件系统看到的下层块设备*

## 61.15 选学：模拟一个成员故障和重建

仅在确认同步完成、测试文件可读后：

```bash
sudo mdadm /dev/md/ch61 --fail "$loop1"
sudo mdadm /dev/md/ch61 --remove "$loop1"
cat /proc/mdstat
sudo mdadm --detail /dev/md/ch61
sudo cat /mnt/ch61-raid/check.txt
```

预期阵列降级但文件仍可读，状态类似 `[U_]`。降级不是正常状态，第二个成员此时再坏就会丢失阵列。

把清零后的练习成员重新加入：

```bash
sudo mdadm --zero-superblock "$loop1"
sudo mdadm /dev/md/ch61 --add "$loop1"
watch -n 1 cat /proc/mdstat
```

重建会读取健康成员并写入新成员。等待恢复 `[UU]`，再用 `mdadm --detail` 和文件读回验收。

⚠ 故障与重建未实机验证。不要在真实阵列为“练习”故意 fail 成员。

## 61.16 RAID 练习的逆序清理

确认测试数据不需要后：

```bash
cd ~
sudo umount /mnt/ch61-raid
sudo mdadm --stop /dev/md/ch61
sudo mdadm --zero-superblock "$loop1" "$loop2"
sudo losetup -d "$loop1" "$loop2"
sudo rmdir /mnt/ch61-raid
rm -- "$img1" "$img2"
```

验证：

```bash
cat /proc/mdstat
sudo mdadm --detail /dev/md/ch61
sudo losetup -j "$img1"
```

不要把临时 loop 阵列写入 `/etc/mdadm/mdadm.conf`，也不需要为它更新 initramfs。生产启动阵列的持久化属于更高阶运维，需要设备标识、告警、替换和启动恢复方案。

## 61.17 反例：最危险的几种做法

### 对已挂载文件系统运行写入式 fsck

会与内核同时修改元数据。先卸载；根文件系统进入救援环境。

### 一看到错误就 e2fsck -y

`-y` 会批准所有修复。先备份和 `-fn`，理解输出后再决定。

### XFS 报错就 xfs_repair -L

`-L` 清日志可能丢数据，是最后手段，不是常规参数。

### RAID 降级仍长期运行

RAID 1 降级后失去冗余，应尽快更换成员并监控重建；重建期间其他成员压力更大。

### 把 RAID 当备份

两个镜像成员保存同样的误删和损坏。备份必须独立，并测试恢复。

---

## ⚠ 常见问题

### 问题 1：e2fsck 提示目标已挂载

**现象**：工具警告 mounted，拒绝或要求确认。

**原因**：文件系统仍由内核管理，在线写入会让检查视图变化。

**处理步骤**：

1. 不强制继续。
2. `findmnt -S 设备` 确认挂载点。
3. 停止服务、退出目录，用 `lsof`/`fuser` 处理占用。
4. 正常卸载后再次确认，再做只读检查。

**怎样算处理好**：findmnt 无输出，检查针对明确的卸载设备完成。

**怎样预防**：修复清单把“确认卸载”设为不可跳过的安全门。

### 问题 2：e2fsck 修复后仍不能挂载

**现象**：再次检查仍有错误，或 mount 报 bad superblock/I/O error。

**原因**：损坏未完全修复、超级块问题、底层设备持续出错或文件系统类型判断错误。

**处理步骤**：

1. 停止重复写入修复，保存完整输出。
2. 查 `blkid`、内核 I/O 日志和设备健康。
3. 对重要数据先制作镜像，在副本尝试备用超级块。
4. 无法稳定修复时从独立备份重建文件系统。

**怎样算处理好**：副本或新卷通过只读检查，关键数据校验和应用检查正常。

**怎样预防**：监控设备错误，保留 mkfs/布局记录和可恢复备份。

### 问题 3：只读挂载仍提示需要 journal recovery

**现象**：`mount -o ro` 仍尝试日志恢复或拒绝挂载。

**原因**：文件系统日志是脏的；某些文件系统只读挂载仍需重放日志以得到一致视图。

**处理步骤**：

1. 不在原盘上反复尝试。
2. ext4 保护现场可在副本尝试 `ro,noload`。
3. XFS 可依据官方流程评估 `ro,norecovery`。
4. 取出的数据做完整校验，承认视图可能不一致。

**怎样算处理好**：在副本或只读视图中取出关键数据，原始现场未被继续写入。

**怎样预防**：正常卸载、UPS、可靠存储和定期备份减少脏日志恢复风险。

### 问题 4：RAID 1 显示 [U_]

**现象**：`/proc/mdstat` 只有一个 U，`mdadm --detail` 显示 degraded。

**原因**：一个成员缺失、失败或被移除。

**处理步骤**：

1. 立即确认备份和剩余成员健康，不重启碰运气。
2. 用 detail 和日志识别准确故障成员。
3. 更换/准备不小于原成员的新设备，按流程 add。
4. 监控重建直到 `[UU]`，再做数据与告警验证。

**怎样算处理好**：阵列 clean、`[UU]`、Active Devices 恢复，业务数据读回正常。

**怎样预防**：监控 md 状态和设备健康，准备替换流程并定期演练恢复。

### 问题 5：mdadm --create 提示成员不是块设备

**现象**：把 `/tmp/ch61-raid1.img` 直接交给 mdadm，得到 `not a block device`。

**原因**：md 阵列成员必须是块设备，普通文件只是字节流文件。

**处理步骤**：

1. 不用 `--force`。
2. 只对本章镜像用 `losetup --find --show` 创建 loop。
3. 用 `lsblk` 和 `wipefs -n` 验证 loop。
4. 当前环境无 loop 权限时停止，把 RAID 步骤标为未实机验证。

**怎样算处理好**：成员 TYPE=loop、大小正确、无需保留签名，阵列创建后 detail 显示两个成员。

**怎样预防**：明确“镜像文件 → loop 块设备 → md 阵列”的三层关系。

---

## 🎯 动手练习

### 练习 1：检查并修复可控 ext4 错误

创建 64 MiB ext4 普通镜像，记录 Free blocks；只在该镜像中把超级块 free_blocks_count 改为 1；用 `e2fsck -fn` 发现问题，保存输出和退出码；用 `e2fsck -fy` 修复，再次 `-fn` 验证，最后删除镜像。

**验收标准**：路径固定为 `/tmp/ch61-practice.img`；第一次出现 `Free blocks count wrong`；修复退出码为 1；第二次检查无错误；没有操作任何块设备。

### 练习 2：写出 RAID 1 实验计划并按权限执行

为两个 256 MiB 镜像写出 loop 安全门、mdadm RAID 1 创建、同步验收、ext4 创建和逆序清理命令。只有环境支持 loop/md 时才执行；不支持时记录实际错误和 mdadm 版本。

**验收标准**：成员只来自本章镜像；不使用 `--force`；知道 `[UU]` 与 `[U_]`；文件系统只建在 `/dev/md/ch61`；清理顺序是卸载、stop、zero-superblock、detach、删镜像；明确 RAID 不是备份。

卡住了看文末参考答案。

## 📌 一句话总结

文件系统故障先停写、识别、备份并卸载，再用专用工具只读检查、评估后修复和复查；只读挂载用于优先取数，RAID 1 只提供成员冗余，不能替代独立备份。

## 参考资料

- [e2fsck(8) - Linux manual page](https://man7.org/linux/man-pages/man8/e2fsck.8.html)
- [fsck(8) - Linux manual page](https://man7.org/linux/man-pages/man8/fsck.8.html)
- [xfs_repair(8) - man7.org](https://man7.org/linux/man-pages/man8/xfs_repair.8.html)
- [debugfs(8) - Linux manual page](https://man7.org/linux/man-pages/man8/debugfs.8.html)
- [Ubuntu Server documentation: Software RAID](https://documentation.ubuntu.com/server/how-to/storage/software-raid/)
- [mdadm(8) - Linux manual page](https://man7.org/linux/man-pages/man8/mdadm.8.html)

## 下一章

第 62 章进入网络部分，学习 IP 地址、子网掩码/CIDR、网关、DNS 和 MAC 地址，以及一个数据包从电脑到网站要经过哪些步骤。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->



































## 参考答案

### 练习 1

```bash
img=/tmp/ch61-practice.img
truncate -s 64M "$img"
mkfs.ext4 -q -F -L CH61_PRACTICE "$img"
dumpe2fs -h "$img" 2>/dev/null | grep -E 'Block count:|Free blocks:'
debugfs -w -R 'set_super_value free_blocks_count 1' "$img"
e2fsck -fn "$img" |& tee /tmp/ch61-check.log
printf 'check rc=%s\n' "${PIPESTATUS[0]}"
e2fsck -fy "$img" |& tee /tmp/ch61-repair.log
printf 'repair rc=%s\n' "${PIPESTATUS[0]}"
e2fsck -fn "$img"
rm -- /tmp/ch61-check.log /tmp/ch61-repair.log "$img"
```

因为用了管道，退出码从 Bash 的 `PIPESTATUS[0]` 取得；本实验修复命令应返回 1，表示错误已修正。

### 练习 2

```bash
img1=/tmp/ch61-raid1.img
img2=/tmp/ch61-raid2.img
truncate -s 256M "$img1"
truncate -s 256M "$img2"
loop1=$(sudo losetup --find --show "$img1")
loop2=$(sudo losetup --find --show "$img2")
[[ $loop1 == /dev/loop[0-9]* && $loop2 == /dev/loop[0-9]* && $loop1 != "$loop2" ]] || exit 1
lsblk -o NAME,PATH,TYPE,SIZE,FSTYPE,MOUNTPOINTS "$loop1" "$loop2"
sudo wipefs -n "$loop1" "$loop2"
sudo mdadm --create /dev/md/ch61 --metadata=1.2 --level=1 --raid-devices=2 --bitmap=internal "$loop1" "$loop2"
cat /proc/mdstat
sudo mdadm --detail /dev/md/ch61
sudo mkfs.ext4 -L CH61_RAID1 /dev/md/ch61
sudo mkdir -p /mnt/ch61-raid
sudo mount /dev/md/ch61 /mnt/ch61-raid
printf 'raid1 practice\n' | sudo tee /mnt/ch61-raid/check.txt
sudo cat /mnt/ch61-raid/check.txt
```

确认测试数据不再需要后：

```bash
cd ~
sudo umount /mnt/ch61-raid
sudo mdadm --stop /dev/md/ch61
sudo mdadm --zero-superblock "$loop1" "$loop2"
sudo losetup -d "$loop1" "$loop2"
sudo rmdir /mnt/ch61-raid
rm -- "$img1" "$img2"
```

若任一步出现 Operation not permitted 或 loop 不存在，立即停止并记录，不创建伪设备、不改用宿主真实设备。
