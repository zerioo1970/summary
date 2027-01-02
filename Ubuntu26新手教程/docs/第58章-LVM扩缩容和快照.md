# 第 58 章 LVM（二）：扩容、缩小和快照

> 所属部分：第九部分 磁盘管理　·　预计用时：95 分钟（阅读 55 分钟 + 动手 40 分钟）

## 这一章学什么

LVM 的价值在于把“底层设备有多少空间”和“某个文件系统得到多少空间”分开管理。扩容要从下往上增加 PV、VG、LV 和文件系统；缩小则必须先从最上层缩小文件系统，再缩 LV。顺序颠倒会截断数据。LVM 快照用写时复制保留某一时刻的块视图，但快照空间耗尽后会失效，不能替代备份。

这一章讲：

- 三种给 VG 增加空间的方法，以及 `pvresize`、`vgextend` 的分工。
- 用 `lvextend` 扩 LV，再用 `resize2fs` 或 `xfs_growfs` 扩文件系统。
- ext4 离线缩小的严格顺序，为什么 XFS 不能缩小。
- 快照的 COW 原理、容量规划、只读验证、删除和合并风险。
- 如何用 `pvs/vgs/lvs/df` 判断空间到底在哪一层。

学完后，你能安全规划 LVM 扩容，解释缩小为什么更危险，并知道快照何时有效、何时必须停止使用。

## 开始之前

- 已完成第 57 章，知道 PV、VG、LV、文件系统和挂载点的关系。
- 重要数据必须先有独立备份，并验证能读回。快照不是备份。
- 本章 LVM 命令只能用于第 57 章的 `vg_lab` 练习环境。不要对系统根 LV 或未知生产卷练习。
- 缩小需要停机和卸载。任何一步的实际容量、文件系统类型或设备路径不符合计划，都应停止。

> 实测说明：在 Ubuntu 26.04.1 官方 WSL 根文件系统中，使用 e2fsprogs 1.47.2 对普通 ext4 镜像实测 128 MiB → 64 MiB 离线缩小、容器截短和 `e2fsck -fn` 复核。写作容器不能使用 device-mapper、loop 和挂载，因此 `pvresize`、`lvextend/lvreduce`、LVM 快照及 XFS 在线扩容均 ⚠ 未实机验证；正文不提供伪造成功输出。

---

## 58.1 先判断空间在哪一层

![PV、VG、LV和文件系统各自有独立容量，扩容要逐层把空间向上交付](images/ch58-01-四层容量.png)

*图 58-1　“有空闲空间”必须说明是哪一层的空闲*

| 现象 | 空间所在层 | 下一步 |
|---|---|---|
| 底层设备变大，PV 大小没变 | PV 外 | `pvresize` |
| `PFree` 有空间但 `VFree` 没增加 | PV 未正确加入/刷新 | 查 `pvs`、VG 归属 |
| `VFree` 很大，LV 仍小 | VG 内 | `lvextend` |
| LV 变大，`df` 仍小 | LV 尾部 | 扩大文件系统 |
| `df` 有 Available | 文件系统内 | 应用可以直接使用 |

建议一次显示关键列：

```bash
sudo pvs -o pv_name,vg_name,pv_size,pv_free
sudo vgs -o vg_name,pv_count,lv_count,vg_size,vg_free
sudo lvs -o lv_name,vg_name,lv_size,lv_attr,devices
df -hT /mnt/ch57-data
```

`df` 不知道 VG Free；`vgs` 也不知道 ext4 里面有多少文件。不能只看一个命令。

## 58.2 功能和方法总览

### 给 VG 增加可分配空间

1. **已有 PV 的底层设备变大**：扩大分区后运行 `pvresize`。
2. **加入一个新 PV**：`pvcreate` 后运行 `vgextend`。
3. **释放其他 LV 的空间**：风险高，只有确认该 LV 可删除或可安全缩小时才做。

前两种最常见。不要为了给一个 LV 扩容，随意缩小另一个仍在使用的 LV。

### 给 LV 和文件系统扩容

推荐初学时分成两步：

```bash
sudo lvextend -L +128M /dev/vg_lab/data
sudo resize2fs /dev/vg_lab/data
```

分开后可以用 `lvs` 确认第一步，用 `df` 确认第二步。熟悉后可用 `lvextend -r` 调用 fsadm/文件系统工具一起处理，但自动化不等于可以省略备份与验证。

### 缩小

缩小方向相反：

```text
卸载 → 检查文件系统 → 缩文件系统 → 缩 LV → 再检查 → 挂载
```

XFS 不支持缩小，不能执行这条路线。

## 58.3 方法一：扩大已有 PV、LV 和 ext4

假设第 57 章的 `$loop1` 底层镜像已经安全扩大，内核也看到新容量。先核对：

```bash
lsblk -o NAME,PATH,TYPE,SIZE,FSTYPE,MOUNTPOINTS "$loop1"
sudo pvs "$loop1" -o pv_name,pv_size,pv_free,vg_name
```

### 第一步：让 PV 使用新增空间

预览当前元数据和目标：

```bash
sudo pvdisplay "$loop1"
sudo pvresize --test "$loop1"
```

正式执行：

```bash
sudo pvresize "$loop1"
sudo pvs "$loop1" -o pv_name,pv_size,pv_free,vg_name
sudo vgs vg_lab -o vg_name,vg_size,vg_free
```

| 写法 | 作用 |
|---|---|
| `pvresize` | 重新读取块设备容量并调整 PV 可用边界 |
| `--test` | 测试模式，不提交元数据变更；仍需仔细核对输出 |
| `"$loop1"` | 已扩大且已确认的练习 PV |

**看到什么算做对**：PV Size 和 VG Size 增大，VG Free 增加；已有 LV 大小不变。

### 第二步：扩大 LV

```bash
sudo lvextend -L +128M /dev/vg_lab/data
```

参数：

| 参数 | 作用 |
|---|---|
| `-L +128M` | 在当前大小基础上增加 128 MiB；`+` 不能漏 |
| `/dev/vg_lab/data` | 目标 LV 的标准路径 |

`-L 128M` 的意思是“最终大小设为 128 MiB”，不是增加 128 MiB。若当前本来就是 128 MiB，通常会提示大小不变。

验证：

```bash
sudo lvs /dev/vg_lab/data -o lv_path,lv_size,vg_name,devices
sudo vgs vg_lab -o vg_name,vg_size,vg_free
```

**看到什么算做对**：LV Size 增加 128 MiB，VG Free 同时减少相应区段。

### 第三步：扩大 ext4

```bash
sudo resize2fs /dev/vg_lab/data
df -hT /mnt/ch57-data
```

ext4 可在线扩大，挂载状态下也能完成。⚠ 本环境未实机验证。

![LVM扩容从PV到VG到LV再到文件系统，每一步都有独立验收数字](images/ch58-02-扩容顺序.png)

*图 58-2　LV 变大后还要把空间交给文件系统*

## 58.4 方法二：添加新 PV 再扩 LV

若底层设备不能再扩大，可添加本章新练习镜像：

```bash
img3=/tmp/ch58-pv3.img
truncate -s 256M "$img3"
loop3=$(sudo losetup --find --show "$img3")
[[ $loop3 == /dev/loop[0-9]* ]] || exit 1
lsblk -o NAME,PATH,TYPE,SIZE,FSTYPE,MOUNTPOINTS "$loop3"
sudo wipefs -n "$loop3"
```

确认它是空的 256 MiB loop 后：

```bash
sudo pvcreate "$loop3"
sudo vgextend vg_lab "$loop3"
sudo pvs -o pv_name,vg_name,pv_size,pv_free
sudo vgs vg_lab -o vg_name,pv_count,vg_size,vg_free
```

然后扩 LV 和文件系统：

```bash
sudo lvextend -L +128M /dev/vg_lab/data
sudo resize2fs /dev/vg_lab/data
```

⚠ loop 和 LVM 流程未实机验证。

`lvextend` 默认可能从任意有空闲区段的 PV 分配。用 `lvs -o devices` 可以看实际区段位置。不要因为 LV 路径只有一个，就误以为数据只在一块盘上。

### 一步扩 LV 和文件系统

```bash
sudo lvextend -r -L +128M /dev/vg_lab/data
```

`-r`/`--resizefs` 会调用适合的文件系统调整工具。生产脚本常用，但本教程先推荐分步，因为：

- 能明确判断失败发生在 LV 还是文件系统层。
- 每一步都能记录前后容量。
- 初学者不容易误解“LV 已扩”等于“df 已扩”。

## 58.5 XFS 的扩容与不能缩小

对已挂载在 `/mnt/ch58-xfs` 的 XFS LV：

```bash
sudo lvextend -L +128M /dev/vg_lab/xfsdata
sudo xfs_growfs /mnt/ch58-xfs
df -hT /mnt/ch58-xfs
```

注意第二条接受挂载点，不是 LV 路径。XFS 只能在挂载状态下扩大。

XFS **不支持缩小**。要得到更小的卷：

1. 创建目标大小的新 LV。
2. 在新 LV 上创建 XFS。
3. 挂载新旧两个文件系统。
4. 用适合的方法复制数据、属性、ACL 和扩展属性。
5. 验证应用和数据后切换挂载点。
6. 保留回退窗口，最后才删除旧 LV。

不要先 `lvreduce` XFS LV。那会直接截断文件系统尾部。

## 58.6 原理：为什么缩小顺序相反

![缩小时必须先把文件系统右边界左移，再缩短底层LV，顺序颠倒会截断数据](images/ch58-03-缩小顺序.png)

*图 58-3　上层必须先放弃尾部空间*

扩大时，下层先提供新空间；缩小时，上层必须先保证尾部不再存放数据。即使 `df` 显示用了很少空间，已用块也可能散布在文件系统后部。不能用“总已用量小于新容量”直接判断安全。

ext4 的 `resize2fs` 会移动可移动的数据块并调整元数据。之后才能缩 LV。XFS 没有对应的缩小实现。

## 58.7 实测：普通 ext4 镜像离线缩小

普通镜像安全展示正确顺序，不涉及 LVM。

### 第一步：创建并检查 128 MiB ext4

```bash
root@ZHANG-PC:~# fs=/tmp/ch58-ext4.img
root@ZHANG-PC:~# truncate -s 128M "$fs"
root@ZHANG-PC:~# mkfs.ext4 -q -F -L CH58_EXT4 "$fs"
root@ZHANG-PC:~# dumpe2fs -h "$fs" 2>/dev/null | grep -E 'Block count:|Block size:'
Block count:              32768
Block size:               4096
```

因为普通镜像没有挂载，可以直接离线检查：

```bash
root@ZHANG-PC:~# e2fsck -f -y "$fs"
Pass 1: Checking inodes, blocks, and sizes
...
Pass 5: Checking group summary information
CH58_EXT4: 12/32768 files (8.3% non-contiguous), 6201/32768 blocks
```

- `-f` 即使状态干净也做完整检查。
- `-y` 对修复询问回答 yes；这里只用于可丢弃练习镜像。真实数据先备份并阅读诊断。

### 第二步：查询估计最小值

```bash
root@ZHANG-PC:~# resize2fs -P "$fs"
resize2fs 1.47.2 (1-Jan-2025)
Estimated minimum size of the filesystem: 6214
```

这里的单位是文件系统块，不是字节。`6214 × 4096` 约 24.3 MiB。估算值不是鼓励把卷压到极限，应留出明显余量。

### 第三步：先缩文件系统到 64 MiB

```bash
root@ZHANG-PC:~# resize2fs "$fs" 64M
resize2fs 1.47.2 (1-Jan-2025)
Resizing the filesystem on /tmp/ch58-ext4.img to 16384 (4k) blocks.
The filesystem on /tmp/ch58-ext4.img is now 16384 (4k) blocks long.
```

验证边界已经缩小：

```bash
root@ZHANG-PC:~# dumpe2fs -h "$fs" 2>/dev/null | grep -E 'Block count:|Block size:'
Block count:              16384
Block size:               4096
```

### 第四步：再缩底层容器

普通文件用 `truncate` 模拟 `lvreduce`：

```bash
root@ZHANG-PC:~# truncate -s 64M "$fs"
root@ZHANG-PC:~# stat -c '%n %s bytes' "$fs"
/tmp/ch58-ext4.img 67108864 bytes
```

最后只读复核：

```bash
root@ZHANG-PC:~# e2fsck -fn "$fs"
Pass 1: Checking inodes, blocks, and sizes
Pass 2: Checking directory structure
Pass 3: Checking directory connectivity
Pass 4: Checking reference counts
Pass 5: Checking group summary information
CH58_EXT4: 12/32768 files (8.3% non-contiguous), 6201/16384 blocks
```

**看到什么算做对**：文件系统先从 32768 块缩到 16384 块，容器随后变成 64 MiB，最终检查无错误。

```bash
rm -- "$fs"
```

## 58.8 在 ext4 LV 上缩小

这是高风险、需要停机的流程。先记录完整现状：

```bash
findmnt /mnt/ch57-data
sudo lvs /dev/vg_lab/data -o lv_path,lv_size,lv_attr
sudo vgs vg_lab -o vg_size,vg_free
sudo blkid /dev/vg_lab/data
```

假设计划把 LV 缩到 200 MiB，且已验证数据远小于目标并有备份：

```bash
cd ~
sudo umount /mnt/ch57-data
sudo e2fsck -f /dev/vg_lab/data
sudo resize2fs -P /dev/vg_lab/data
sudo resize2fs /dev/vg_lab/data 200M
sudo lvreduce -L 200M /dev/vg_lab/data
sudo e2fsck -f /dev/vg_lab/data
sudo mount /dev/vg_lab/data /mnt/ch57-data
df -hT /mnt/ch57-data
```

⚠ 整个 LV 缩小流程未实机验证。

关键区别：

- `resize2fs ... 200M` 先把文件系统边界缩到 200 MiB。
- `lvreduce -L 200M` 把 LV **最终大小**设为 200 MiB。
- `lvreduce -L -200M` 表示从当前大小减少 200 MiB，含义不同。

`lvreduce` 的目标绝不能小于已经缩好的文件系统。建议文件系统先缩到略小于最终 LV，再把 LV 缩到计划值，留下对齐余量；具体数值要结合 PE 大小检查。

### 不推荐的反例

```bash
sudo lvreduce -L 200M /dev/vg_lab/data
sudo resize2fs /dev/vg_lab/data
```

第一条已经可能截断文件系统，第二条不能把丢失的尾部恢复回来。

## 58.9 快照原理：写时复制

创建快照时，LVM 不会立刻复制整个原始 LV。快照记录创建时刻的映射；之后原卷某个块第一次被改写前，旧内容会复制到快照空间。这个机制叫 COW（copy-on-write）。

![快照创建后原卷首次改写某块时，旧块先复制到快照空间](images/ch58-04-快照COW.png)

*图 58-4　快照容量取决于创建后变化了多少块，不取决于原卷总大小*

优点是创建快、初始占用小。代价是：

- 原卷写入多，快照占用增长快。
- 快照空间耗尽后，传统快照会失效。
- 原卷和快照仍依赖同一 VG/PV，不是独立故障域。
- 数据库等应用需要先做一致性协调，仅有块级时间点不保证业务一致。

## 58.10 创建、检查和删除快照

对第 57 章 `data` LV 创建 64 MiB 快照：

```bash
sudo lvcreate -L 64M -s -n data_snap /dev/vg_lab/data
```

| 参数 | 作用 |
|---|---|
| `-L 64M` | 为变化块预留 64 MiB COW 空间 |
| `-s` | 创建快照 LV |
| `-n data_snap` | 快照名称 |
| `/dev/vg_lab/data` | 原始 LV |

检查：

```bash
sudo lvs -o lv_name,origin,lv_size,data_percent,lv_attr
```

重点看：

- `Origin` 应为 `data`。
- `Data%` 随原卷变化增长。
- `lv_attr` 不应显示快照无效状态。

### 只读挂载验证

```bash
sudo mkdir -p /mnt/ch58-snap
sudo mount -o ro /dev/vg_lab/data_snap /mnt/ch58-snap
findmnt /mnt/ch58-snap -o TARGET,SOURCE,FSTYPE,OPTIONS
sudo cat /mnt/ch58-snap/check.txt
```

用 `-o ro` 避免练习时修改快照视图。验证完成：

```bash
sudo umount /mnt/ch58-snap
sudo lvremove /dev/vg_lab/data_snap
sudo rmdir /mnt/ch58-snap
```

⚠ 快照创建、挂载和删除未实机验证。

### 快照大小怎样选

不能按原卷 10% 机械计算。需要估计快照保留期间原卷的**变化量**。例如原卷 100 GiB，但夜间批处理会重写 30 GiB，5 GiB 快照很可能耗尽。用监控持续查看 `Data%`，达到预警阈值就扩快照或结束快照窗口。

## 58.11 合并快照不是“随时撤销”

`lvconvert --merge` 可把快照状态合并回原卷，用于回退，但会覆盖快照后原卷的更改。通常需要原卷和快照未被使用；若原卷活跃，合并可能推迟到下次激活。

```bash
sudo umount /mnt/ch57-data
sudo lvconvert --merge /dev/vg_lab/data_snap
sudo vgchange -ay vg_lab
```

⚠ 合并未实机验证。不同激活状态和系统启动布局会影响具体步骤。

合并前必须：

1. 停止写入原卷的应用。
2. 另行保存快照后仍需要的数据。
3. 确认快照有效且来源正确。
4. 有独立备份和明确回退窗口。

删除快照表示“放弃这个旧视图”；合并快照表示“让原卷回到旧视图”。两者含义相反。

![快照可删除旧视图或合并回退原卷，两条路径不能混淆](images/ch58-05-快照决策.png)

*图 58-5　合并会丢弃快照创建后的原卷变化*

## 58.12 反例和验收清单

### 反例：用 100%FREE 创建普通 LV

```bash
sudo lvcreate -l 100%FREE -n data vg_lab
```

这会吃完 VG Free，之后没有空间给快照或紧急扩容。不是语法错，但常常是规划错。

### 反例：快照创建后不监控

快照不是“创建即安全”。如果 `Data%` 接近 100%，应停止高变化任务、扩大快照（有足够 VG Free 时）或尽快完成验证并删除。

### 每次变更后的验收

```bash
sudo pvs
sudo vgs
sudo lvs -a -o lv_name,origin,lv_size,data_percent,lv_attr,devices
findmnt /目标挂载点
df -hT /目标挂载点
```

还要读回业务文件，并检查内核日志中是否有 I/O 或文件系统错误。

---

## ⚠ 常见问题

### 问题 1：lvextend 成功，但 df 完全没变

**现象**：`lvs` 显示 LV 已变大，`df` 仍显示旧容量。

**原因**：只扩大了 LV，没有扩大其上的文件系统。

**处理步骤**：

1. 用 `findmnt` 和 `blkid` 确认文件系统类型。
2. ext4 运行 `resize2fs LV路径`。
3. XFS 对已挂载目录运行 `xfs_growfs 挂载点`。
4. 再用 `df -hT` 和文件读写验证。

**怎样算处理好**：LV Size 和文件系统 Size 都增加，类型和 UUID 保持正确。

**怎样预防**：扩容计划明确列出 LV 层和文件系统层两步验收。

### 问题 2：pvresize 后 VG Free 没增加

**现象**：底层设备看起来变大，但 `vgs` 的 Free 不变。

**原因**：内核仍看到旧设备大小、扩错 PV，或底层分区尚未扩大。

**处理步骤**：

1. 用 `lsblk` 比较整盘、分区和 PV 大小。
2. 用 `pvs -o pv_name,pv_size,pv_free` 确认目标。
3. 若 PV 在分区上，先按第 56 章扩分区并让内核重读。
4. 再运行 `pvresize` 并复核。

**怎样算处理好**：PV Size、VG Size 和 VG Free 按新增容量增加。

**怎样预防**：每层扩容后记录前后数值，不跳层执行。

### 问题 3：lvreduce 后文件系统损坏

**现象**：挂载失败，`e2fsck` 报尾部块或超级块超出设备范围。

**原因**：先缩了 LV，或 LV 最终大小小于文件系统边界。

**处理步骤**：

1. 立即停止写入，不创建新 LV 占用释放区段。
2. 保留 VG/PV，不运行 `pvremove`。
3. 从独立备份恢复到新 LV。
4. 需要数据恢复时保留元数据备份并寻求专业帮助。

**怎样算处理好**：从验证过的备份恢复，文件系统检查和业务读回正常。

**怎样预防**：只对支持缩小的文件系统操作，严格执行“卸载、检查、缩文件系统、缩 LV”。

### 问题 4：XFS 卷太大，想直接 lvreduce

**现象**：XFS 没有缩小命令，但 VG 需要回收空间。

**原因**：XFS 的设计不支持原地缩小。

**处理步骤**：

1. 不运行 `lvreduce`。
2. 创建较小的新 LV 和新 XFS。
3. 复制并核对数据、权限、ACL、扩展属性。
4. 切换挂载点并保留回退窗口，最后删除旧 LV。

**怎样算处理好**：新卷数据和业务验证通过，旧卷仅在确认后删除。

**怎样预防**：创建 XFS LV 时保留 VG Free，不一次分完全部容量。

### 问题 5：快照 Data% 接近 100%

**现象**：`lvs` 显示快照变化空间即将耗尽，性能可能下降。

**原因**：原卷写入变化量超过快照容量规划，或快照保留过久。

**处理步骤**：

1. 立即确认快照仍有效，停止不必要的大量写入。
2. 有 VG Free 时按流程扩快照并持续观察。
3. 若快照目的已完成，卸载并删除快照。
4. 快照已失效时不能把它当恢复源，改用独立备份。

**怎样算处理好**：有效快照有足够余量，或已安全结束快照窗口且原卷正常。

**怎样预防**：按变化率和保留时间估算容量，对 Data% 设置预警。

---

## 🎯 动手练习

### 练习 1：实测普通 ext4 镜像缩小

在 `/tmp/ch58-practice.img` 创建 128 MiB ext4，查询块数和估计最小值；完整检查后把文件系统缩到 64 MiB，再把普通文件缩到 64 MiB；最后只读检查并删除。

**验收标准**：严格先缩文件系统后缩容器；块数从 32768 变为 16384（4 KiB 块时）；最终文件是 67108864 字节；`e2fsck -fn` 无错误。

### 练习 2：为 LVM 扩容和快照写操作计划

假设 `vg_lab` 有 512 MiB Free，`data` 是 256 MiB ext4。计划先扩 128 MiB，再创建 64 MiB 快照，保留 30 分钟并只读验证。列出命令、每步验收和快照空间告警条件；环境无 device-mapper 时只写计划，不执行。

**验收标准**：先 `lvextend` 后 `resize2fs`；快照命令指定 origin；用 `lvs` 看 Origin/Data%；快照只读挂载；说明 64 MiB 取决于变化量且快照不是备份；不使用 100%FREE。

卡住了看文末参考答案。

## 📌 一句话总结

LVM 扩容从 PV/VG 向上扩到 LV 和文件系统，缩小必须反向先缩文件系统再缩 LV；XFS 不能缩小，快照只保存变化块且会耗尽，任何一步都不能替代独立备份。

## 参考资料

- [Ubuntu Server documentation: Logical Volume Management](https://documentation.ubuntu.com/server/how-to/storage/manage-logical-volumes/)
- [lvextend(8) - Linux manual page](https://man7.org/linux/man-pages/man8/lvextend.8.html)
- [lvreduce(8) - Linux manual page](https://man7.org/linux/man-pages/man8/lvreduce.8.html)
- [lvcreate(8) - snapshot options](https://man7.org/linux/man-pages/man8/lvcreate.8.html)
- [resize2fs(8) - Linux manual page](https://man7.org/linux/man-pages/man8/resize2fs.8.html)

## 下一章

第 59 章学习 swap：交换分区和交换文件怎样为内存压力提供缓冲，怎样用 `swapon` 管理，以及 WSL 的 swap 为什么应在 Windows 侧 `.wslconfig` 配置。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->



































## 参考答案

### 练习 1

```bash
fs=/tmp/ch58-practice.img
truncate -s 128M "$fs"
mkfs.ext4 -q -F -L CH58_PRACTICE "$fs"
dumpe2fs -h "$fs" 2>/dev/null | grep -E 'Block count:|Block size:'
e2fsck -f -y "$fs"
resize2fs -P "$fs"
resize2fs "$fs" 64M
dumpe2fs -h "$fs" 2>/dev/null | grep -E 'Block count:|Block size:'
truncate -s 64M "$fs"
stat -c '%n %s bytes' "$fs"
e2fsck -fn "$fs"
rm -- "$fs"
```

### 练习 2

```bash
sudo vgs vg_lab -o vg_name,vg_size,vg_free
sudo lvs /dev/vg_lab/data -o lv_path,lv_size,lv_attr
sudo lvextend -L +128M /dev/vg_lab/data
sudo lvs /dev/vg_lab/data -o lv_path,lv_size
sudo resize2fs /dev/vg_lab/data
df -hT /mnt/ch57-data
sudo lvcreate -L 64M -s -n data_snap /dev/vg_lab/data
sudo lvs -o lv_name,origin,lv_size,data_percent,lv_attr
sudo mkdir -p /mnt/ch58-snap
sudo mount -o ro /dev/vg_lab/data_snap /mnt/ch58-snap
findmnt /mnt/ch58-snap -o TARGET,SOURCE,FSTYPE,OPTIONS
```

30 分钟内持续查看 `Data%`，应在实验前设定明显低于 100% 的告警阈值，例如 70% 提醒、85% 立即处理，具体值要结合变化速度和响应时间。验证完成后先卸载快照，再 `lvremove`，不做无目的长期保留。
