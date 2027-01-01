# 第 53 章 分区：用 fdisk 和 parted 建立 GPT 分区

> 所属部分：第九部分 磁盘管理　·　预计用时：70 分钟（阅读 35 分钟 + 动手 35 分钟）

## 这一章学什么

分区表记录一块磁盘怎样切成几段。本章只在 256 MiB 练习镜像上建立 GPT 和一个 128 MiB 分区，分别体验交互式 `fdisk` 与可脚本化的 `parted`。任何命令都不指向宿主真实磁盘。

这一章讲：

- GPT 中扇区、起点、终点、分区类型和对齐的含义。
- 用 `fdisk` 在内存中编辑，先 `p` 预览，最后才用 `w` 写入。
- 用 `parted -s` 直接创建 GPT 和分区，理解它会立即写盘。
- 用 `fdisk -l` 和 `parted ... print` 交叉验证结果。
- 在 loop/VHDX 上让内核重新读取分区表，并识别 `/dev/loopNp1` 或 `/dev/sdX1`。

学完后，你能在明确的练习镜像上创建 GPT，并能从起止位置、容量和类型判断分区是否符合计划。

## 开始之前

- 已完成第 51 或 52 章。推荐在 `/tmp/ch53-disk.img` 普通镜像上先练；它不需要 loop 就能测试分区表。要让分区成为可格式化的子设备，再映射为 loop。
- 本章的写操作会覆盖练习目标原有分区表。固定使用新建的 `/tmp/ch53-*.img`，不得替换成 `/dev/sda`、`/dev/nvme0n1`、WSL 根磁盘或保存数据的 VHDX。
- `parted` 若未安装，可执行 `sudo apt update && sudo apt install parted`。`fdisk` 来自 util-linux，Ubuntu 通常已有。

> 实测说明：在 Ubuntu 26.04.1 官方 WSL 根文件系统中，使用 util-linux fdisk 2.41.3、GNU parted 3.6，对 256 MiB 普通镜像实测 GPT 和 128 MiB 分区的创建、输出和交叉验证。写作容器不支持 loop，内核生成分区子设备的步骤 ⚠ 未实机验证。

---

## 53.1 分区前先画计划

本章计划：

| 项目 | 值 |
|---|---|
| 练习盘 | 256 MiB 新镜像 |
| 分区表 | GPT |
| 第 1 分区起点 | 1 MiB |
| 第 1 分区终点 | 129 MiB |
| 第 1 分区容量 | 128 MiB |
| 类型 | Linux filesystem |
| 剩余空间 | 约 127 MiB，暂不使用 |

![256MiB练习盘前部保留GPT元数据，从1MiB开始建立128MiB分区，后部保留未分配空间](images/ch53-01-分区计划.png)

*图 53-1　先确定边界，再打开分区工具*

### 为什么从 1 MiB 开始

常见逻辑扇区为 512 字节。1 MiB 等于 2048 个 512 字节扇区，是常见的对齐起点。良好对齐能避免一次文件系统写入跨越底层多个物理或虚拟分配单元。

`fdisk` 输出中的 Start 2048 就是：

```text
2048 × 512 B = 1 MiB
```

不要为了“利用前面一点空间”把分区从扇区 1 开始。磁盘开头还要保存 GPT 头和分区项。

### 分区不等于格式化

建立分区后，`FSTYPE` 仍为空。`parted mkpart primary ext4 ...` 中的 `ext4` 只帮助设置用途/类型信息，在本次 GPT 示例中不会创建 ext4。真正创建文件系统要到第 54 章运行 `mkfs.ext4`。

---

## 53.2 创建安全练习镜像

```bash
root@ZHANG-PC:~# img=/tmp/ch53-fdisk.img
root@ZHANG-PC:~# test -e "$img"; echo $?
1
root@ZHANG-PC:~# fallocate -l 256M "$img"
root@ZHANG-PC:~# ls -lh "$img"
-rw-r--r-- 1 root root 256M Jan  1 11:00 /tmp/ch53-fdisk.img
root@ZHANG-PC:~# file "$img"
/tmp/ch53-fdisk.img: data
```

日期以实际为准。退出码 1 表示目标原先不存在；`data` 表示还没有可识别的分区表或文件系统。

安全检查：

```bash
case "$img" in
  /tmp/ch53-*.img) printf '练习镜像：%s\n' "$img" ;;
  *) echo '拒绝：目标不在第 53 章练习范围' >&2; exit 1 ;;
esac
```

**看到什么算做对**：完整路径是 `/tmp/ch53-fdisk.img`，大小 256M，目标是普通文件而不是 `/dev/...`。

---

## 53.3 用 fdisk 交互创建 GPT

`fdisk` 适合人在终端中逐步操作。它先在内存中修改，输入 `w` 才写入目标；输入 `q` 可放弃本次内存修改。

### 打开练习镜像

```bash
root@ZHANG-PC:~# fdisk /tmp/ch53-fdisk.img

Welcome to fdisk (util-linux 2.41.3).
Changes will remain in memory only, until you decide to write them.
Be careful before using the write command.
```

接着看到“没有可识别分区表，并临时创建 DOS disklabel”的提示，不要担心。我们会用 `g` 把内存中的方案改成 GPT。

### 逐键操作

在 `Command (m for help):` 后依次输入：

```text
g
n
1
[直接按 Enter]
+128M
p
w
```

![fdisk先在内存中编辑，p预览无误后w才写盘；发现错误用q退出](images/ch53-02-fdisk决策.png)

*图 53-2　`p` 是提交前的最后检查点*

每一步含义：

| 输入 | 作用 |
|---|---|
| `g` | 新建空 GPT 分区表，替换内存中的方案 |
| `n` | 新建分区 |
| `1` | 使用第 1 个分区号 |
| Enter | 接受默认起点 2048 扇区，即 1 MiB |
| `+128M` | 从起点向后建立 128 MiB 分区 |
| `p` | 打印内存中的分区表，尚未写入 |
| `w` | 写入并退出 |
| `q` | 不保存退出，和 `w` 二选一 |

实测预览的关键部分：

```text
Disklabel type: gpt

Device               Start    End Sectors  Size Type
/tmp/ch53-fdisk.img1  2048 264191  262144  128M Linux filesystem
```

最后：

```text
Command (m for help): The partition table has been altered.
```

**看到什么算做对**：写入前的 `p` 显示 `gpt`、Start 2048、Size 128M、Type Linux filesystem；目标路径始终是 `/tmp/ch53-fdisk.img`。

### 输错时不要硬改

如果预览显示 256M 全盘、起点不是 2048，或目标路径不对，输入 `q` 放弃。本章镜像可以确认路径后删除重建。真实磁盘不能把 `q` 当备份；打开前仍应先备份分区表和数据。

---

## 53.4 用 fdisk -l 只读验证

```bash
root@ZHANG-PC:~# fdisk -l /tmp/ch53-fdisk.img
Disk /tmp/ch53-fdisk.img: 256 MiB, 268435456 bytes, 524288 sectors
Units: sectors of 1 * 512 = 512 bytes
Sector size (logical/physical): 512 bytes / 512 bytes
I/O size (minimum/optimal): 512 bytes / 512 bytes
Disklabel type: gpt
Disk identifier: 2DA30377-9813-4375-B1F4-79957D555EE1

Device               Start    End Sectors  Size Type
/tmp/ch53-fdisk.img1  2048 264191  262144  128M Linux filesystem
```

GUID 每次创建都会不同。解读：

- 盘共 524288 个 512 B 扇区，即 256 MiB。
- 分区从 2048 到 264191，首尾都包含，所以共有 262144 扇区。
- `262144 × 512 B = 128 MiB`。
- GPT 自身会使用磁盘开头和末尾的一小段空间。

普通镜像上的 `/tmp/ch53-fdisk.img1` 只是工具显示的分区名称，不是实际可打开的设备节点。需要 loop `--partscan` 后才会出现 `/dev/loopNp1`。

---

## 53.5 用 parted 非交互创建同样布局

`parted -s` 适合脚本，但与 fdisk 交互模式不同：**命令会直接写入，不存在最后统一的 `w`。** 因此必须先验证变量和路径。

### 新建另一份镜像

```bash
root@ZHANG-PC:~# img=/tmp/ch53-parted.img
root@ZHANG-PC:~# fallocate -l 256M "$img"
root@ZHANG-PC:~# parted -s "$img" mklabel gpt
root@ZHANG-PC:~# parted -s "$img" mkpart primary ext4 1MiB 129MiB
```

参数：

- `-s` / `--script` 非交互运行，遇到问题返回错误而不提问。
- `"$img"` 是明确验证过的普通练习文件。
- `mklabel gpt` 立即建立 GPT。
- `mkpart` 新建分区。
- `primary` 在 GPT 中只是分区名称，不是 MBR 的“主分区限制”。
- `ext4` 表示预计用途，不会运行 mkfs。
- `1MiB 129MiB` 是起点和终点；差值为 128 MiB。

### 用 MiB 单位打印

```bash
root@ZHANG-PC:~# parted -s "$img" unit MiB print
Model:  (file)
Disk /tmp/ch53-parted.img: 256MiB
Sector size (logical/physical): 512B/512B
Partition Table: gpt
Disk Flags:

Number  Start    End     Size    File system  Name     Flags
 1      1.00MiB  129MiB  128MiB               primary
```

实测中 File system 为空，证明 `mkpart ... ext4` 没有创建文件系统。

**看到什么算做对**：Partition Table 是 gpt；第 1 分区从 1.00MiB 到 129MiB，Size 128MiB；File system 为空。

![fdisk适合交互预览后提交，parted脚本命令立即写入，两者都要只读复查](images/ch53-03-fdisk和parted.png)

*图 53-3　两种工具的提交时机不同*

### 交叉验证

```bash
fdisk -l /tmp/ch53-parted.img
parted -s /tmp/ch53-fdisk.img unit MiB print
```

两个工具都应读出 GPT 和同样边界。交叉验证能发现单位误解或脚本参数顺序错误。

---

## 53.6 把镜像映射成有分区的 loop

若环境支持 loop，可直接对已经分区的镜像建立映射并扫描分区：

```bash
img=/tmp/ch53-fdisk.img
loopdev=$(sudo losetup --find --show --partscan "$img")
printf 'loopdev=%s\n' "$loopdev"
lsblk -o NAME,PATH,TYPE,SIZE,FSTYPE,MOUNTPOINTS "$loopdev"
```

⚠ 未实机验证。预期格式：

```text
NAME      PATH           TYPE  SIZE FSTYPE MOUNTPOINTS
loop7     /dev/loop7     loop  256M
└─loop7p1 /dev/loop7p1   part  128M
```

`--partscan` 让内核读取 GPT 并创建分区子设备。若先建立 loop 后才写分区表，可运行：

```bash
sudo partprobe "$loopdev"
sudo udevadm settle
```

- `partprobe` 通知内核重新读取分区表。
- `udevadm settle` 等待设备事件处理完。

写作容器没有 loop，以上 ⚠ 未实机验证。若子设备没出现，不要手工 `mknod`；先确认 GPT 写入成功、映射带 `--partscan`，再解除并重新映射。

![GPT写入镜像后，partscan让内核在整盘loop下创建分区子设备](images/ch53-04-分区子设备.png)

*图 53-4　分区表记录边界，内核据此暴露子设备*

### 清理本章设备

没有格式化和挂载时：

```bash
sudo losetup -d "$loopdev"
rm -- /tmp/ch53-fdisk.img /tmp/ch53-parted.img
```

如果要接着第 54 章练习，保留一个已分区镜像及其 loop 映射，并重新验证变量。不要同时保留两个相似映射后凭编号猜。

---

## 53.7 parted 的百分比和负数边界

网上常见：

```bash
parted -s 目标 mkpart primary ext4 1MiB 100%
```

`100%` 表示尽量到磁盘末尾，工具会给 GPT 备份头留下空间。它适合“单分区占满盘”，但本章故意保留约一半未分配空间，便于清楚看边界和以后扩容。

`-1MiB` 等负数位置表示从磁盘末尾倒数。新手容易和选项混淆，本章不使用。生产脚本应选择明确单位并在写入后打印验证。

### MB 与 MiB

- `MB` 是十进制 1,000,000 字节。
- `MiB` 是二进制 1,048,576 字节。
- `fdisk +128M` 在本次 util-linux 中得到 128 MiB。
- parted 中明确写 `MiB`，避免边界含糊。

---

## 53.8 分区表备份的概念

本章练习镜像本身就是可复制文件。真实磁盘操作前，除了文件级备份，还可只读导出 GPT 元数据，例如 `sfdisk --dump`。但分区表备份不包含分区中的文件内容，不能替代数据备份。

本教程不在真实盘演示恢复。练习出错时，先解除 loop，再删除固定镜像并重建，是最安全的恢复方法。

---

## ⚠ 常见问题

### 问题 1：fdisk 打开后提示创建了 DOS disklabel

**现象**：空白镜像一打开就显示临时创建 DOS 分区表，以为已经写入 MBR。

**原因**：fdisk 在内存中准备了默认方案，尚未写盘。

**处理步骤**：

1. 确认标题说明修改仍在内存。
2. 输入 `g` 新建 GPT。
3. 输入 `p`，确认 Disklabel type 为 gpt。
4. 目标和边界正确才输入 `w`；否则 `q`。

**怎样算处理好**：`fdisk -l` 显示 Disklabel type: gpt。

**怎样预防**：区分工具启动提示、内存方案和最终写盘三个阶段。

### 问题 2：输入 w 后才发现选错设备

**现象**：分区表已经写入错误目标。

**原因**：没有在打开工具前核对路径，也没有在 `p` 预览时检查标题行。

**处理步骤**：

1. 立即停止写入，不格式化、不挂载读写。
2. 若是本章临时镜像，确认路径后删除并重建。
3. 若是真实盘，停止使用并从分区表/数据备份恢复；没有备份时寻求专业恢复。
4. 不要反复新建分区尝试“修好”。

**怎样算处理好**：练习镜像安全重建；真实数据按恢复流程处理且不再覆盖。

**怎样预防**：只用章节固定镜像；`p` 时核对目标、容量、现有挂载和边界。

### 问题 3：parted mkpart 后 File system 仍为空

**现象**：命令里写了 ext4，打印时文件系统列为空。

**原因**：`mkpart` 只建分区和类型提示，不创建文件系统。

**处理步骤**：

1. 用 `parted print` 验证分区边界。
2. 映射后确认正确的分区子设备。
3. 到第 54 章只对练习分区运行 `mkfs.ext4`。
4. 再用 `blkid` 验证 TYPE。

**怎样算处理好**：理解本章为空是预期，第 54 章格式化后才出现 ext4。

**怎样预防**：把 `mkpart` 和 `mkfs` 当作两个独立且都可能破坏数据的步骤。

### 问题 4：写完 GPT 后没有 /dev/loop7p1

**现象**：`fdisk -l` 看得到分区，但 lsblk 只有整盘 loop。

**原因**：建立 loop 时没用 `--partscan`，或内核尚未重新读取分区表。

**处理步骤**：

1. 用 `fdisk -l "$loopdev"` 确认 GPT 正确。
2. 确认没有挂载和使用后，解除 loop。
3. 用 `losetup --find --show --partscan` 重新建立。
4. 运行 `udevadm settle` 后再看 lsblk。

**怎样算处理好**：整盘下出现一个 128M、TYPE 为 part 的子设备。

**怎样预防**：有分区表的镜像默认使用 `--partscan`，每次映射后看 lsblk。

### 问题 5：parted 命令执行错了，找不到 q 放弃

**现象**：用 `parted -s` 写错边界后想像 fdisk 一样退出不保存。

**原因**：脚本模式中的修改立即写入，没有统一的提交步骤。

**处理步骤**：

1. 停止继续执行后续命令。
2. 对本章固定临时镜像，解除映射后删除并重建。
3. 对真实设备不要继续覆盖，按备份恢复。
4. 修改脚本，写入前打印变量并加入路径白名单。

**怎样算处理好**：练习目标从干净镜像重建，脚本能在错误目标上提前退出。

**怎样预防**：记住 fdisk 的 `w/q` 与 parted `-s` 的立即写入差异。

---

## 🎯 动手练习

### 练习 1：用 fdisk 建 GPT

创建 `/tmp/ch53-practice-fdisk.img`，大小 192 MiB。用 fdisk 创建 GPT 和一个从默认起点开始、大小 80 MiB 的 Linux filesystem 分区。写入前用 `p` 检查，写入后用 `fdisk -l` 验证。

**验收标准**：目标是普通练习文件；Disklabel type 为 gpt；Start 为 2048；Size 为 80M；没有操作任何 `/dev/sdX`。

### 练习 2：用 parted 建同样布局并交叉验证

创建 `/tmp/ch53-practice-parted.img`，大小 192 MiB。用脚本模式创建 GPT，以及从 1MiB 到 81MiB 的分区。分别用 parted 的 MiB 输出和 `fdisk -l` 检查。

**验收标准**：两个工具都报告 GPT 和 80 MiB 分区；parted 的 File system 为空；能解释它为什么为空；结束后只删除两个固定练习镜像。

卡住了看文末参考答案。

---

## 📌 一句话总结

GPT 记录分区边界而不创建文件系统；fdisk 先在内存编辑、`p` 预览、`w` 写入，parted 脚本命令立即写入；只在固定练习镜像上操作，并用两个只读输出交叉检查表类型、起点、终点和容量。

## 参考资料

- [fdisk(8) - Linux manual page](https://man7.org/linux/man-pages/man8/fdisk.8.html)
- [GNU Parted manual](https://www.gnu.org/software/parted/manual/parted.html)
- [partprobe(8) - Linux manual page](https://man7.org/linux/man-pages/man8/partprobe.8.html)

## 下一章

第 54 章在练习分区上创建 ext4 或 XFS 文件系统，挂载到目录，读写测试文件，并安全处理 `target is busy` 后卸载。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->







































## 参考答案

### 练习 1

```bash
img=/tmp/ch53-practice-fdisk.img
fallocate -l 192M "$img"
sudo fdisk "$img"
```

依次输入：

```text
g
n
1
[Enter]
+80M
p
w
```

验证：

```bash
fdisk -l "$img"
```

### 练习 2

```bash
img2=/tmp/ch53-practice-parted.img
fallocate -l 192M "$img2"
sudo parted -s "$img2" mklabel gpt
sudo parted -s "$img2" mkpart primary ext4 1MiB 81MiB
sudo parted -s "$img2" unit MiB print
sudo fdisk -l "$img2"
rm -- /tmp/ch53-practice-fdisk.img /tmp/ch53-practice-parted.img
```

`mkpart` 没有调用 mkfs，所以 File system 为空是正确结果。两个工具都应报告第 1 分区约 80 MiB。
