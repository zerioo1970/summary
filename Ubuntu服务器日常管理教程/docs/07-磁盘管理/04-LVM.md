# 第 7-4 章 LVM：用上没分配的空间、加盘扩容

## 这一章解决什么问题

第 7-1 章看到：40 GB 的盘装好系统后，根目录只有 18 GB 左右，另一半没用上。这是 Ubuntu 安装程序的默认做法：它用 **LVM** 管理磁盘，只给根目录分了一半，剩下的留在"池子"里，等你需要时再分。第 7-2 章那种"根目录快满了"的情况，在 LVM 上不用加盘、不用重装，**一条命令、不停机**就能把空间扩出来。

这一章先讲清楚 LVM 的三层：**物理卷、卷组、逻辑卷**，用 `pvs`、`vgs`、`lvs` 看懂它们；然后把卷组里空着的空间扩给根目录；最后加一块新盘并进卷组，继续扩容。过程中有两个坑都实测过：只扩了逻辑卷、忘了扩文件系统，空间就"没变"；新盘上有旧分区表，加不进卷组。

## 开始之前

- 前面你已经会了：磁盘、分区、文件系统、`lsblk`、`df -h`（第 7-1 章），新盘的识别、`wipefs` 之外的其他磁盘命令（第 7-3 章），`/dev/mapper/ubuntu--vg-ubuntu--lv` 这个名字（第 7-1 章）。
- 需要的环境：`ssh web01` 登录服务器，安装时选了默认的 LVM（第 1-1 章）。
- 本章的新概念有三个：**物理卷（PV）**、**卷组（VG）**、**逻辑卷（LV）**。

> **关于本章的实测**：测试虚拟机的系统盘没有用 LVM（第 7-1 章说过），所以测试时在一块 40 GB 的空盘 `sdc` 上**按安装程序的方式重建了同样的布局**：1 GB、2 GB 两个分区，剩下 37 GB 的 `sdc3` 做物理卷，卷组 `ubuntu-vg`，逻辑卷 `ubuntu-lv` 占一半（18.5 GB），挂在 `/mnt/lvroot`。所有 LVM 命令的输出都是实测的。你的服务器上物理卷是 `/dev/sda3`、逻辑卷挂在 `/`，正文命令里写的是你的服务器上的设备名和路径；实测输出里的 `sdc3`、`/mnt/lvroot` 换成 `sda3`、`/` 来看即可。**扩容的命令对根目录同样适用，而且可以在线进行**（实测时逻辑卷一直处于挂载状态）。

---

## 7-4.1 LVM 是什么

**LVM**（Logical Volume Manager，逻辑卷管理）在"分区"和"文件系统"之间加了一层，让空间可以灵活调整。

![LVM 三层](image/7-4-01-LVM三层.png)

| 层 | 英文 | 是什么 | 命令前缀 |
|---|---|---|---|
| **物理卷** | PV，Physical Volume | 交给 LVM 管理的分区或整块磁盘（`/dev/sda3`） | `pv…`：`pvs`、`pvcreate` |
| **卷组** | VG，Volume Group | 把一个或几个物理卷合成的"空间池"（`ubuntu-vg`） | `vg…`：`vgs`、`vgextend` |
| **逻辑卷** | LV，Logical Volume | 从卷组里划出来的一块，**像分区一样格式化、挂载**（`ubuntu-lv`） | `lv…`：`lvs`、`lvextend` |

和普通分区比：

| | 普通分区 | LVM 逻辑卷 |
|---|---|---|
| 调大 | 后面必须紧挨着空闲空间，常常要卸载 | 卷组里有空闲就能扩，**可以在线扩** |
| 跨多块盘 | 不能 | 能：新盘加进卷组，逻辑卷就能用上 |
| 复杂度 | 简单 | 多一层，名字长 |

和 Windows 对照：最接近的是"动态磁盘"的"扩展卷"，或者"存储空间"（Storage Spaces）把几块盘合成一个池再划虚拟磁盘。

| 要做的事 | Windows Server | Ubuntu Server（LVM） |
|---|---|---|
| 看存储池/卷 | 磁盘管理；服务器管理器 → 存储池 | `pvs`、`vgs`、`lvs` |
| 把卷扩大 | 磁盘管理 → 右键卷 →"扩展卷" | `lvextend -r` |
| 加盘进池子 | 存储池 → 添加物理磁盘 | `pvcreate` + `vgextend` |

---

## 7-4.2 看现在的 LVM

### lsblk 里的样子

```bash
ubuntu@web01:~$ lsblk /dev/sdc
NAME                      MAJ:MIN RM  SIZE RO TYPE MOUNTPOINTS
sdc                         8:32   0   40G  0 disk 
├─sdc1                      8:33   0 1023M  0 part 
├─sdc2                      8:34   0    2G  0 part 
└─sdc3                      8:35   0   37G  0 part 
  └─ubuntu--vg-ubuntu--lv 252:0    0 18.5G  0 lvm  /mnt/lvroot
```

（实测，按安装程序布局重建的盘。）和第 7-1 章给出的你的服务器的布局一样：`sdc3` 37G 是物理卷，下面挂着 18.5G 的逻辑卷，`TYPE` 是 `lvm`。

### pvs、vgs、lvs：三层各看一眼

```bash
ubuntu@web01:~$ sudo pvs
  PV         VG        Fmt  Attr PSize   PFree 
  /dev/sdc3  ubuntu-vg lvm2 a--  <37.00g 18.50g
ubuntu@web01:~$ sudo vgs
  VG        #PV #LV #SN Attr   VSize   VFree 
  ubuntu-vg   1   1   0 wz--n- <37.00g 18.50g
ubuntu@web01:~$ sudo lvs
  LV        VG        Attr       LSize   Pool Origin Data%  Meta%  Move Log Cpy%Sync Convert
  ubuntu-lv ubuntu-vg -wi-ao---- <18.50g                                                    
```

（实测。）

| 命令 | 看哪几列 | 本例 |
|---|---|---|
| `pvs` | `PV` 物理卷、`VG` 属于哪个卷组、`PSize` 大小、`PFree` 还没分出去的 | `/dev/sdc3` 37G，空闲 18.5G |
| `vgs` | `#PV` 几个物理卷、`#LV` 几个逻辑卷、`VSize` 总大小、**`VFree` 空闲** | 37G，**空闲 18.5G** |
| `lvs` | `LV` 名字、`LSize` 大小；`Attr` 里的 `a` 表示已激活、`o` 表示已打开（在用） | `ubuntu-lv` 18.5G |

**`vgs` 的 `VFree` 就是"还能扩给逻辑卷的空间"**。它不是 0，就说明有空间没用上。`<37.00g` 里的 `<` 表示"略小于"，四舍五入造成的。

想要更详细的信息（实测，节选）：

```bash
ubuntu@web01:~$ sudo vgdisplay ubuntu-vg | grep -E "VG Size|PE Size|Total PE|Alloc PE|Free  PE"
  VG Size               <37.00 GiB
  PE Size               4.00 MiB
  Total PE              9471
  Alloc PE / Size       4735 / <18.50 GiB
  Free  PE / Size       4736 / 18.50 GiB
```

LVM 把空间切成 4 MiB 一块（PE），卷组一共 9471 块，已分出 4735 块，空闲 4736 块。扩容命令里的 `-l` 就是按块数算的。

### 设备名

```bash
ubuntu@web01:~$ ls -l /dev/ubuntu-vg/ /dev/mapper/
/dev/mapper/:
total 0
crw------- 1 root root 10, 236 Dec 11 16:07 control
lrwxrwxrwx 1 root root       7 Dec 11 16:07 ubuntu--vg-ubuntu--lv -> ../dm-0

/dev/ubuntu-vg/:
total 0
lrwxrwxrwx 1 root root 7 Dec 11 16:07 ubuntu-lv -> ../dm-0
```

（实测。）同一个逻辑卷有两种写法，都指向 `/dev/dm-0`：

| 写法 | 用在哪 |
|---|---|
| `/dev/ubuntu-vg/ubuntu-lv` | **LVM 命令里**用这个，直观 |
| `/dev/mapper/ubuntu--vg-ubuntu--lv` | `df`、`mount` 显示的是这个；名字里的 `-` 写成了 `--` |

---

## 7-4.3 把卷组里空着的空间扩给根目录

这是安装完 Ubuntu Server 后最常做的一件事。

### 步骤 1：确认有空闲空间

```bash
ubuntu@web01:~$ sudo vgs
  VG        #PV #LV #SN Attr   VSize   VFree 
  ubuntu-vg   1   1   0 wz--n- <37.00g 18.50g
ubuntu@web01:~$ df -h /
```

`VFree` 18.50g：有 18.5 GB 可以扩。扩之前 `df -h` 记一下当前大小（实测，测试中是 `/mnt/lvroot`）：

```text
Filesystem                         Size  Used Avail Use% Mounted on
/dev/mapper/ubuntu--vg-ubuntu--lv   19G  2.1M   18G   1% /mnt/lvroot
```

### 步骤 2：一条命令扩容

```bash
ubuntu@web01:~$ sudo lvextend -r -l +100%FREE /dev/ubuntu-vg/ubuntu-lv
```

实测输出（这次是从 23.5G 扩到 37G，原因见下一节）：

```text
  File system ext4 found on ubuntu-vg/ubuntu-lv mounted at /mnt/lvroot.
  Size of logical volume ubuntu-vg/ubuntu-lv changed from <23.50 GiB (6015 extents) to <37.00 GiB (9471 extents).
  Extending file system ext4 to <37.00 GiB (39724253184 bytes) on ubuntu-vg/ubuntu-lv...
resize2fs /dev/ubuntu-vg/ubuntu-lv
resize2fs 1.47.2 (1-Jan-2025)
Filesystem at /dev/ubuntu-vg/ubuntu-lv is mounted on /mnt/lvroot; on-line resizing required
old_desc_blocks = 3, new_desc_blocks = 5
The filesystem on /dev/ubuntu-vg/ubuntu-lv is now 9698304 (4k) blocks long.

resize2fs done
  Extended file system ext4 on ubuntu-vg/ubuntu-lv.
  Logical volume ubuntu-vg/ubuntu-lv successfully resized.
```

| 部分 | 意思 |
|---|---|
| `lvextend` | 扩大逻辑卷 |
| **`-r`** | **同时扩大上面的文件系统**（resize）。它自动调用了 `resize2fs`（输出中间那几行） |
| `-l +100%FREE` | 把卷组里**所有空闲空间**都加上。也可以写 `-L +5G` 只加 5 GB |
| `/dev/ubuntu-vg/ubuntu-lv` | 要扩的逻辑卷 |

`on-line resizing required`：文件系统正挂载着、在线扩容，**不用卸载、不用停服务**，根目录也一样。

### 步骤 3：确认

```bash
ubuntu@web01:~$ sudo vgs
  VG        #PV #LV #SN Attr   VSize   VFree
  ubuntu-vg   1   1   0 wz--n- <37.00g    0 
ubuntu@web01:~$ df -h /
```

（`vgs` 实测。）`VFree` 变成 0：空闲空间全用上了。`df -h` 的结果（实测，测试中是 `/mnt/lvroot`）：

```text
Filesystem                         Size  Used Avail Use% Mounted on
/dev/mapper/ubuntu--vg-ubuntu--lv   37G  2.1M   35G   1% /mnt/lvroot
```

从 19G 变成了 37G。

**看到什么算做对**：`lvextend` 最后一行是 `successfully resized`，并且中间有 `resize2fs done`；`vgs` 的 `VFree` 变小（或为 0）；`df -h /` 的 `Size` 变大。

> **要不要一次全部扩完？** 全扩给根目录最省事。如果打算以后单独建一个逻辑卷放数据（比如 `data-lv`），可以只扩一部分（`-L +10G`），剩下的留着。**逻辑卷扩大很容易，缩小很麻烦**（ext4 不能在线缩小，而且有丢数据的风险），所以拿不准时先少扩一点。

### 再执行一次会怎样

```bash
ubuntu@web01:~$ sudo lvextend -r -l +100%FREE /dev/ubuntu-vg/ubuntu-lv
  New size (9471 extents) matches existing size (9471 extents).
  ……
The filesystem is already 9698304 (4k) blocks long.  Nothing to do!
```

（实测，节选。）没有空闲空间了，大小不变，`Nothing to do!`。不会出错，也不会造成损坏。

---

## 7-4.4 改坏一处试试：忘了 -r

不加 `-r` 扩 5 GB（实测）：

```bash
ubuntu@web01:~$ sudo lvextend -L +5G /dev/ubuntu-vg/ubuntu-lv
  Size of logical volume ubuntu-vg/ubuntu-lv changed from <18.50 GiB (4735 extents) to <23.50 GiB (6015 extents).
  Logical volume ubuntu-vg/ubuntu-lv successfully resized.
ubuntu@web01:~$ sudo lvs
  LV        VG        Attr       LSize   Pool Origin Data%  Meta%  Move Log Cpy%Sync Convert
  ubuntu-lv ubuntu-vg -wi-ao---- <23.50g                                                    
```

`lvs` 显示已经是 23.5G 了，可是：

```bash
ubuntu@web01:~$ df -h /mnt/lvroot
Filesystem                         Size  Used Avail Use% Mounted on
/dev/mapper/ubuntu--vg-ubuntu--lv   19G  2.1M   18G   1% /mnt/lvroot
```

`df` 还是 19G。**逻辑卷变大了，上面的文件系统没跟着变**，就像房子的地皮扩大了，房子没扩建，能用的地方还是那么大。

补救：手动扩大文件系统（实测）：

```bash
ubuntu@web01:~$ sudo resize2fs /dev/ubuntu-vg/ubuntu-lv
resize2fs 1.47.2 (1-Jan-2025)
Filesystem at /dev/ubuntu-vg/ubuntu-lv is mounted on /mnt/lvroot; on-line resizing required
old_desc_blocks = 3, new_desc_blocks = 3
The filesystem on /dev/ubuntu-vg/ubuntu-lv is now 6159360 (4k) blocks long.

ubuntu@web01:~$ df -h /mnt/lvroot
Filesystem                         Size  Used Avail Use% Mounted on
/dev/mapper/ubuntu--vg-ubuntu--lv   23G  2.1M   22G   1% /mnt/lvroot
```

现在是 23G 了。`resize2fs` 是 ext4 的工具；如果是 xfs 文件系统，用 `sudo xfs_growfs 挂载点`。**养成 `lvextend` 总带 `-r` 的习惯**，它会自动判断文件系统类型。

---

![lvextend 加不加 -r](image/7-4-02-扩容两层.png)

## 7-4.5 加一块新盘，并入卷组再扩容

卷组的空闲空间用完了，根目录还要更大：加一块盘。

### 步骤 1：认出新盘

按第 7-3 章在 VMware 里加一块盘。测试中用的是 5 GB 的 `sdd`（实测）：

```bash
ubuntu@web01:~$ lsblk /dev/sdd
NAME   MAJ:MIN RM  SIZE RO TYPE MOUNTPOINTS
sdd      8:48   0    5G  0 disk 
└─sdd1   8:49   0  199M  0 part 
```

这块盘上还有之前用过的一个分区 `sdd1`（第 7-2 章做实验时建的）。

### 改坏一处试试：盘上有旧分区

```bash
ubuntu@web01:~$ sudo pvcreate /dev/sdd
  Cannot use /dev/sdd: device is partitioned
```

（实测。）`pvcreate` 把磁盘做成物理卷，但这块盘有分区表，它拒绝了，这是一种保护。**确认盘上的数据不要了**，用 `wipefs` 清除分区表和文件系统标记：

```bash
ubuntu@web01:~$ sudo wipefs -a /dev/sdd
/dev/sdd: 8 bytes were erased at offset 0x00000200 (gpt): 45 46 49 20 50 41 52 54
/dev/sdd: 8 bytes were erased at offset 0x13ffffe00 (gpt): 45 46 49 20 50 41 52 54
/dev/sdd: 2 bytes were erased at offset 0x000001fe (PMBR): 55 aa
/dev/sdd: calling ioctl to re-read partition table: Success
```

（实测。）它只擦掉了几个字节的"标记"（GPT 分区表在盘头和盘尾各有一份），速度很快，但效果是**这块盘上的分区和数据都找不到了**。`wipefs` 不带 `-a` 只列出有哪些标记、不擦除，可以先看一眼。

### 步骤 2：创建物理卷，加进卷组

```bash
ubuntu@web01:~$ sudo pvcreate /dev/sdd
  Physical volume "/dev/sdd" successfully created.
ubuntu@web01:~$ sudo vgextend ubuntu-vg /dev/sdd
  Volume group "ubuntu-vg" successfully extended
ubuntu@web01:~$ sudo pvs
  PV         VG        Fmt  Attr PSize   PFree 
  /dev/sdc3  ubuntu-vg lvm2 a--  <37.00g     0 
  /dev/sdd   ubuntu-vg lvm2 a--   <5.00g <5.00g
ubuntu@web01:~$ sudo vgs
  VG        #PV #LV #SN Attr   VSize  VFree 
  ubuntu-vg   2   1   0 wz--n- 41.99g <5.00g
```

（实测。）这里直接把整块盘 `/dev/sdd` 做成了物理卷，不用先分区。`vgs` 里 `#PV` 变成 2，`VSize` 从 37G 变成 42G，`VFree` 多了 5G。

### 步骤 3：扩容

```bash
ubuntu@web01:~$ sudo lvextend -r -L +3G /dev/ubuntu-vg/ubuntu-lv
  ……
  Size of logical volume ubuntu-vg/ubuntu-lv changed from <37.00 GiB (9471 extents) to <40.00 GiB (10239 extents).
  ……
  Logical volume ubuntu-vg/ubuntu-lv successfully resized.
ubuntu@web01:~$ df -h /mnt/lvroot
Filesystem                         Size  Used Avail Use% Mounted on
/dev/mapper/ubuntu--vg-ubuntu--lv   40G  2.1M   38G   1% /mnt/lvroot
```

（实测，节选。）这次只扩了 3G，留了 2G 给下面建新的逻辑卷。现在这个逻辑卷**横跨了两块盘**（实测）：

```bash
ubuntu@web01:~$ lsblk /dev/sdc /dev/sdd
NAME                      MAJ:MIN RM  SIZE RO TYPE MOUNTPOINTS
sdc                         8:32   0   40G  0 disk 
├─sdc1                      8:33   0 1023M  0 part 
├─sdc2                      8:34   0    2G  0 part 
└─sdc3                      8:35   0   37G  0 part 
  └─ubuntu--vg-ubuntu--lv 252:0    0   40G  0 lvm  /mnt/lvroot
sdd                         8:48   0    5G  0 disk 
├─ubuntu--vg-ubuntu--lv   252:0    0   40G  0 lvm  /mnt/lvroot
└─ubuntu--vg-data--lv     252:1    0    1G  0 lvm  
```

（`data--lv` 是下一节建的。）`ubuntu-lv` 同时出现在 `sdc3` 和 `sdd` 下面。

> **跨盘的风险**：逻辑卷跨了两块盘，**任何一块坏了，整个逻辑卷的数据都可能丢失**。在 VMware 里两块虚拟盘其实都在同一块物理硬盘上，问题不大；真实服务器上，跨盘的 LVM 应该放在 RAID 上。另一个办法是第 7-5 章：直接把原来那块虚拟盘调大，就不用跨盘了。

---

## 7-4.6 新建一个逻辑卷

卷组里剩下的空间，也可以单独建一个逻辑卷放数据：

```bash
ubuntu@web01:~$ sudo lvcreate -L 1G -n data-lv ubuntu-vg
  Logical volume "data-lv" created.
ubuntu@web01:~$ sudo lvs
  LV        VG        Attr       LSize   Pool Origin Data%  Meta%  Move Log Cpy%Sync Convert
  data-lv   ubuntu-vg -wi-a-----   1.00g                                                    
  ubuntu-lv ubuntu-vg -wi-ao---- <40.00g                                                    
```

（实测。）`-L 1G` 大小，`-n data-lv` 名字，最后是从哪个卷组里分。之后就和第 7-3 章的分区一样：`sudo mkfs.ext4 /dev/ubuntu-vg/data-lv`，建挂载点，按 UUID 写进 fstab（不用分区，逻辑卷本身就相当于一个分区）。

空间不够时（实测）：

```bash
ubuntu@web01:~$ sudo lvextend -L +10G /dev/ubuntu-vg/data-lv
  Insufficient free space: 2560 extents needed, but only 255 available
```

需要 2560 块（10 GB），只剩 255 块（约 1 GB）。不会出任何问题，什么也没改。

---

## 🧱 类比

LVM 像公司的预算管理：物理卷是几个来源的资金（几块盘），卷组是把它们合在一起的总预算池，逻辑卷是分给各部门的预算（根目录、数据）。部门预算不够了，从池子里再拨一点（`lvextend`）；池子也空了，就申请新的资金进来（`vgextend`）。`-r` 是"拨款的同时把部门的支出上限也调上去"，只拨了款不调上限，部门还是花不了（`df` 不变）。

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 40 GB 的盘，根目录只有 18 GB | 安装程序只分了一半，`vgs` 的 `VFree` 不是 0 | `sudo lvextend -r -l +100%FREE /dev/ubuntu-vg/ubuntu-lv` |
| `lvs` 变大了，`df` 没变 | 没加 `-r`，文件系统没扩（实测） | `sudo resize2fs /dev/ubuntu-vg/ubuntu-lv`；xfs 用 `xfs_growfs` |
| `Cannot use /dev/sdd: device is partitioned` | 盘上有旧分区表（实测） | 确认数据不要后 `sudo wipefs -a /dev/sdd` |
| `Insufficient free space` | 卷组里没那么多空闲（实测） | `vgs` 看 `VFree`；加盘 `vgextend` |
| 扩多了想缩回去 | ext4 不能在线缩小，有风险 | 拿不准时少扩一点，不够再扩 |
| 跨两块盘的逻辑卷，坏一块全丢 | LVM 本身不做冗余 | 尽量调大原来的盘（第 7-5 章）；物理机用 RAID |
| 命令里写 `/dev/mapper/ubuntu-vg-ubuntu-lv` 找不到 | mapper 下的名字是 `ubuntu--vg-ubuntu--lv` | 用 `/dev/ubuntu-vg/ubuntu-lv` |

---

## 🎯 动手练习

### 练习 1：把安装时留下的空间用上一半

在你的服务器上：查出 `ubuntu-vg` 还有多少空闲空间，**只扩一半**给根目录，另一半留着。

提示：`-l +50%FREE`。

**验收标准**：扩容前后各执行一次 `sudo vgs` 和 `df -h /`；`VFree` 减少了约一半；`df -h /` 的 `Size` 增加了约同样的大小；`lvextend` 的输出里有 `resize2fs done`。

### 练习 2：建一个数据逻辑卷并开机自动挂载

用卷组里剩下的空间（或其中 2 GB）建一个逻辑卷 `data-lv`，格式化成 ext4，开机自动挂载到 `/data2`。

**验收标准**：`sudo lvs` 里有 `data-lv`；`sudo findmnt --verify` 通过；`sudo mount -a` 后 `findmnt /data2` 的 `SOURCE` 是 `/dev/mapper/ubuntu--vg-data--lv`。

卡住了看文末参考答案。

---

## 📌 一句话总结

LVM 是 PV→VG→LV 三层；vgs 的 VFree 是还能扩的空间；lvextend 一定带 -r；新盘先 wipefs 再 pvcreate、vgextend。

## 下一章

[第 7-5 章 虚拟机或云盘扩容后，让系统用上新空间](05-磁盘扩容.md)：在 VMware 里把磁盘调大后，系统里为什么看不到；`growpart` → `pvresize` → `lvextend` → `resize2fs` 一步步把空间扩出来。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

```bash
ubuntu@web01:~$ sudo vgs
ubuntu@web01:~$ df -h /
ubuntu@web01:~$ sudo lvextend -r -l +50%FREE /dev/ubuntu-vg/ubuntu-lv
ubuntu@web01:~$ sudo vgs
ubuntu@web01:~$ df -h /
```

（命令格式与 7-4.3 实测的相同，`+50%FREE` 表示当前空闲空间的一半。你的服务器上 `VFree` 约 18.5G，扩完后约剩 9.25G，`df -h /` 从约 18G 变成约 27G，⚠ 数字未实机验证。）

思路：`%FREE` 按卷组当前的空闲空间算比例；`-r` 让文件系统一起变大。

### 练习 2

```bash
ubuntu@web01:~$ sudo lvcreate -L 2G -n data-lv ubuntu-vg
ubuntu@web01:~$ sudo mkfs.ext4 /dev/ubuntu-vg/data-lv
ubuntu@web01:~$ sudo mkdir /data2
ubuntu@web01:~$ U=$(sudo blkid -s UUID -o value /dev/ubuntu-vg/data-lv)
ubuntu@web01:~$ echo "UUID=$U  /data2  ext4  defaults,nofail  0  2" | sudo tee -a /etc/fstab
ubuntu@web01:~$ sudo systemctl daemon-reload
ubuntu@web01:~$ sudo findmnt --verify
ubuntu@web01:~$ sudo mount -a
ubuntu@web01:~$ findmnt /data2
```

`lvcreate` 的输出与 7-4.6 实测相同；格式化、fstab、挂载的输出与第 7-3 章实测的相同，`findmnt /data2` 的 `SOURCE` 显示为 `/dev/mapper/ubuntu--vg-data--lv`。

思路：逻辑卷就是一个"可以随时变大的分区"，从格式化开始和第 7-3 章完全一样，不需要 `parted`。
