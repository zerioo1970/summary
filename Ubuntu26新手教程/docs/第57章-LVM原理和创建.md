# 第 57 章 LVM（一）：PV、VG、LV 的原理和创建

> 所属部分：第九部分 磁盘管理　·　预计用时：85 分钟（阅读 45 分钟 + 动手 40 分钟）

## 这一章学什么

传统分区把一段固定空间直接交给文件系统。LVM 在块设备和文件系统之间增加一层管理：先把设备变成物理卷 PV，再把一个或多个 PV 合成卷组 VG，最后从 VG 的空闲空间中划出逻辑卷 LV。文件系统把 LV 当作普通块设备使用。

这一章讲：

- PV、VG、LV、PE/LE 各是什么，数据从文件系统怎样落到底层设备。
- LVM 解决什么问题，又为什么不能替代备份和文件系统。
- 在两个隔离 loop 练习盘上创建 PV、VG、LV 的完整安全流程。
- 用 `pvs`、`vgs`、`lvs` 和 `lsblk` 从不同角度验证结果。
- 给 LV 创建 ext4、挂载、读写，再按依赖关系逆序清理。

学完后，你能看懂一套基本 LVM 布局，并能在明确的练习设备上创建一个可用逻辑卷。

## 开始之前

- 已完成第 48–56 章，理解块设备、文件系统、挂载和扩容。
- 安装工具：`sudo apt update && sudo apt install lvm2`。本章实测包版本为 `lvm2 2.03.31-2ubuntu3`。
- `pvcreate` 会写入 LVM 标签和元数据，`mkfs` 会写入文件系统。只允许使用本章新建的 `/tmp/ch57-pv*.img` 对应 loop 设备。
- 若变量为空、设备不是 loop、设备已挂载或已有未知签名，必须停止。

> 实测说明：在 Ubuntu 26.04.1 官方 WSL 根文件系统中安装并核对 LVM 2.03.31、device-mapper 1.02.205。写作容器不能创建 `/dev/mapper/control`，也没有 loop/挂载权限；普通文件会被 `pvcreate --test` 明确拒绝为 `No device found`。因此 PV/VG/LV 创建、激活、格式化和挂载均 ⚠ 未实机验证，正文不伪造成功输出。命令需在只连接练习镜像、具备 loop 和 device-mapper 权限的 WSL 中验证。

---

## 57.1 原理：LVM 在哪里

![文件系统位于LV之上，LV从VG空间池取得区段，VG由一个或多个PV组成](images/ch57-01-四层关系.png)

*图 57-1　LVM 位于文件系统与物理设备之间*

从上到下看：

```text
ext4 文件系统
└─ LV /dev/vg_lab/data
   └─ VG vg_lab（共享空间池）
      ├─ PV /dev/loop7
      └─ PV /dev/loop8
```

- **PV（Physical Volume，物理卷）**：经过 LVM 初始化的块设备，可以是整盘或分区。
- **VG（Volume Group，卷组）**：一个或多个 PV 汇成的空间池。
- **LV（Logical Volume，逻辑卷）**：从 VG 划出的虚拟块设备。
- **文件系统**：仍要在 LV 上用 `mkfs.ext4`、`mkfs.xfs` 等创建。

LV 不是目录，也不是文件系统。创建 LV 后，`/dev/vg_lab/data` 只是一台新的块设备，还不能直接保存普通文件。

## 57.2 PE 和 LE：LVM 怎样分配空间

PV 被切成固定大小的 **PE（Physical Extent，物理区段）**。VG 创建时决定区段大小，常见默认值为 4 MiB。LV 的 **LE（Logical Extent，逻辑区段）** 映射到某个 PV 上的 PE。

![LV的逻辑区段映射到不同PV的物理区段，文件系统不需要知道具体位置](images/ch57-02-区段映射.png)

*图 57-2　VG 用区段作为分配单位*

例如两个 256 MiB PV 合成一个 VG。扣除元数据和对齐后，VG 大约有 500 MiB 可分配。创建 128 MiB LV，在 4 MiB 区段下需要 32 个 LE。

查看区段大小：

```bash
sudo vgs -o vg_name,vg_size,vg_free,vg_extent_size,vg_extent_count,vg_free_count
```

新手通常不需要修改默认 PE 大小。它影响最小分配粒度，并不表示文件系统的块大小。

## 57.3 功能和目的：LVM 能做什么

| 需求 | LVM 的做法 | 边界 |
|---|---|---|
| 多块设备汇成空间池 | 多个 PV 加入同一 VG | 任一底层盘故障都可能影响其上的数据 |
| 按需创建卷 | 从 VG 创建多个 LV | LV 上仍需文件系统 |
| 后续扩容 | 给 VG 加 PV，给 LV 增加 LE | 还要扩大文件系统 |
| 快照 | 用 COW 记录原始块变化 | 不是独立备份，第 58 章详讲 |
| 迁移区段 | 在 PV 间移动 PE | 需要足够空间和可靠电源 |

LVM 不提供 RAID 式冗余，也不自动备份。把两块盘加入 VG，默认只是扩大可用池；一块盘坏了，跨在它上面的 LV 可能损坏。

### 什么时候适合使用

- 服务器需要经常给数据卷扩容。
- 希望从一个空间池分出多个用途不同的卷。
- 需要配合快照做短时维护保护。

### 什么时候可不用

- 单一小盘、容量固定、简单分区已足够。
- 恢复工具和团队流程不熟悉 LVM。
- 误以为“加一层就自动更安全”。

## 57.4 三组查看命令

LVM 报告命令名字与对象对应：

| 简表 | 详细表 | 单对象详细信息 |
|---|---|---|
| `pvs` | `pvdisplay` | `pvdisplay /dev/loop7` |
| `vgs` | `vgdisplay` | `vgdisplay vg_lab` |
| `lvs` | `lvdisplay` | `lvdisplay /dev/vg_lab/data` |

推荐自选列，避免不同版本默认列变化：

```bash
sudo pvs -o pv_name,pv_size,pv_free,vg_name
sudo vgs -o vg_name,pv_count,lv_count,vg_size,vg_free
sudo lvs -o lv_name,vg_name,lv_size,lv_attr,devices
```

`lsblk` 从内核块设备树的角度显示 LV；`pvs/vgs/lvs` 从 LVM 元数据角度显示。两类输出应交叉核对。

### 本环境实际限制输出

```text
LVM version:     2.03.31(2) (2025-02-27)
Library version: 1.02.205 (2025-02-27)
/dev/mapper/control: mknod failed: Operation not permitted
Failure to communicate with kernel device-mapper driver.
```

普通文件即使加 `--test` 也不是 PV 设备：

```text
TEST MODE: Metadata will NOT be updated and volumes will not be (de)activated.
No device found for /tmp/pv.img.
```

这说明 `--test` 不是“让普通文件变成 LVM 设备”。LVM 激活依赖内核 device-mapper，不能用编造输出代替。

## 57.5 方法：准备两个隔离练习盘

本章用两个 256 MiB 镜像，分别映射成 loop 整盘。所有命令先保存变量，再检查变量。

```bash
img1=/tmp/ch57-pv1.img
img2=/tmp/ch57-pv2.img
truncate -s 256M "$img1"
truncate -s 256M "$img2"
loop1=$(sudo losetup --find --show "$img1")
loop2=$(sudo losetup --find --show "$img2")
printf 'loop1=%s\nloop2=%s\n' "$loop1" "$loop2"
```

⚠ loop 创建未实机验证。

安全门：

```bash
[[ $loop1 == /dev/loop[0-9]* ]] || { echo 'loop1 不安全'; exit 1; }
[[ $loop2 == /dev/loop[0-9]* ]] || { echo 'loop2 不安全'; exit 1; }
[[ $loop1 != "$loop2" ]] || { echo '两个变量指向同一设备'; exit 1; }
[[ -z $(findmnt -rn -S "$loop1") ]] || { echo 'loop1 已挂载'; exit 1; }
[[ -z $(findmnt -rn -S "$loop2") ]] || { echo 'loop2 已挂载'; exit 1; }
lsblk -o NAME,PATH,TYPE,SIZE,FSTYPE,MOUNTPOINTS "$loop1" "$loop2"
sudo wipefs -n "$loop1" "$loop2"
```

`wipefs -n` 只查看签名，不擦除。预期两个设备 TYPE 为 loop、SIZE 为 256M、无 FSTYPE 和挂载点。

![所有写元数据的命令前都把两个loop目标经过类型、大小、挂载和签名检查](images/ch57-03-安全门.png)

*图 57-3　设备变量为空或不符合模式就不执行 pvcreate*

## 57.6 创建 PV

确认安全门通过后：

```bash
sudo pvcreate "$loop1" "$loop2"
```

参数：

| 部分 | 作用 |
|---|---|
| `pvcreate` | 写入 LVM 物理卷标签和元数据区域 |
| `"$loop1" "$loop2"` | 两个已核对的练习 loop 整盘 |

在有权限的练习 WSL 中，预期输出格式为：

```text
Physical volume "/dev/loopN" successfully created.
```

这是**预期格式，不是本写作环境实测成功输出**。设备号每次不同。

立即验证：

```bash
sudo pvs -o pv_name,pv_size,pv_free,vg_name
sudo pvdisplay "$loop1"
sudo wipefs -n "$loop1"
```

**看到什么算做对**：两个 PV 均出现；`pv_size` 接近 256 MiB；尚未加入 VG，因此 `vg_name` 为空，`pv_free` 接近全部空间。

### 为什么不用 -ff -y

`pvcreate -ff -y` 会减少确认并允许覆盖检测到的签名。练习中遇到旧签名，最安全做法是停止、核对变量、解除 loop、删除镜像并从头重建，而不是强制覆盖未知设备。

## 57.7 创建 VG

把第一个 PV 创建为卷组，再把第二个 PV 加入：

```bash
sudo vgcreate vg_lab "$loop1"
sudo vgextend vg_lab "$loop2"
```

| 命令 | 作用 |
|---|---|
| `vgcreate vg_lab "$loop1"` | 创建名为 `vg_lab` 的 VG，初始含一个 PV |
| `vgextend vg_lab "$loop2"` | 把第二个 PV 加入已有 VG |

也可以一次创建：

```bash
sudo vgcreate vg_lab "$loop1" "$loop2"
```

分两步更适合学习，因为能观察 `PV #` 和 `VG Free` 的变化。卷组名在系统中应唯一，使用简单的字母、数字、下划线或连字符。

验证：

```bash
sudo vgs -o vg_name,pv_count,lv_count,vg_size,vg_free,vg_extent_size
sudo pvs -o pv_name,vg_name,pv_size,pv_free
```

**看到什么算做对**：`vg_lab` 的 `PV` 数为 2、`LV` 数为 0；两个 PV 的 `VG` 都是 `vg_lab`；`VG Free` 接近两盘合计容量。

![两个PV加入vg_lab后形成共享空闲池，尚未创建LV的空间显示为VG Free](images/ch57-04-创建VG.png)

*图 57-4　`vgextend` 扩大空间池，不会自动扩大任何 LV*

## 57.8 创建 LV

从 `vg_lab` 划出一个 128 MiB 的逻辑卷：

```bash
sudo lvcreate -L 128M -n data vg_lab
```

参数表：

| 参数 | 作用 |
|---|---|
| `-L 128M` | 按容量创建 128 MiB LV |
| `-n data` | LV 名称为 `data` |
| `vg_lab` | 从这个 VG 分配空间 |

也可以按剩余空间百分比：

```bash
sudo lvcreate -l 50%FREE -n cache vg_lab
```

- 大写 `-L` 后面是字节容量。
- 小写 `-l` 后面是区段数或百分比。
- `50%FREE` 表示当前空闲区段的一半，不是 VG 总容量的一半。

本章只创建 `data`，不执行第二条示例。

验证：

```bash
sudo lvs -o lv_name,vg_name,lv_size,lv_attr,devices
sudo vgs -o vg_name,lv_count,vg_size,vg_free
ls -l /dev/vg_lab/data /dev/mapper/vg_lab-data
lsblk -o NAME,PATH,TYPE,SIZE,FSTYPE,MOUNTPOINTS
```

`/dev/vg_lab/data` 通常是便于阅读的符号链接，最终指向 device-mapper 设备。VG/LV 名称中的连字符在 `/dev/mapper` 名称里会转义成双连字符，不要自己拼复杂名称，直接使用 `/dev/vg_lab/data`。

**看到什么算做对**：LV 名为 `data`、属于 `vg_lab`、大小 128 MiB，TYPE 在 `lsblk` 中为 `lvm`，VG Free 相应减少。

## 57.9 在 LV 上创建文件系统并挂载

再次确认路径属于本章 VG：

```bash
sudo lvs /dev/vg_lab/data -o lv_path,vg_name,lv_name,lv_size
sudo wipefs -n /dev/vg_lab/data
```

创建 ext4：

```bash
sudo mkfs.ext4 -L CH57_DATA /dev/vg_lab/data
sudo mkdir -p /mnt/ch57-data
sudo mount /dev/vg_lab/data /mnt/ch57-data
```

验证来源、类型和读写：

```bash
findmnt /mnt/ch57-data -o TARGET,SOURCE,FSTYPE,OPTIONS
printf 'LVM chapter 57\n' | sudo tee /mnt/ch57-data/check.txt
sudo cat /mnt/ch57-data/check.txt
df -hT /mnt/ch57-data
sudo pvs
sudo vgs
sudo lvs -o lv_name,vg_name,lv_size,devices
```

**看到什么算做对**：`findmnt` 的 SOURCE 对应 `vg_lab-data`，FSTYPE 为 ext4；测试文字能读回；`df` 容量接近 128 MiB；LVM 三张表关系一致。

⚠ 格式化、挂载和读写未实机验证。

![LV创建后还要建立文件系统并挂载，应用才能通过目录读写](images/ch57-05-LV到目录.png)

*图 57-5　LVM 管块设备，文件系统管文件和目录*

## 57.10 逆序清理

依赖关系是“镜像 → loop → PV → VG → LV → 文件系统 → 挂载点”。清理必须反过来：

```bash
cd ~
sudo umount /mnt/ch57-data
sudo lvremove /dev/vg_lab/data
sudo vgremove vg_lab
sudo pvremove "$loop1" "$loop2"
sudo losetup -d "$loop1" "$loop2"
sudo rmdir /mnt/ch57-data
rm -- "$img1" "$img2"
```

`lvremove`、`vgremove`、`pvremove` 会删除 LVM 元数据，必须阅读交互提示中的对象名。不要加 `-f` 或自动回答 yes。

每步后检查：

```bash
findmnt /mnt/ch57-data
sudo lvs
sudo vgs
sudo pvs
sudo losetup -j "$img1"
```

若某一步仍有依赖，命令应拒绝。不要跳过上层直接 `losetup -d`。

## 57.11 反例：LVM 不会自动完成这些事

### 创建 LV 后直接复制文件

```bash
cp report.txt /dev/vg_lab/data   # 错误且危险
```

块设备不是目录。这样会把文件字节直接写到设备开头，破坏元数据。正确流程是 mkfs、mount，再复制到挂载点。

### 把 VG 当作 RAID

两个 PV 加入 VG 后，并没有镜像副本。默认线性 LV 的区段可能分布在任意 PV；一块盘损坏会丢失对应区段。

### 用 df 查 VG 空闲空间

`df` 只报告已挂载文件系统。VG 还没分给 LV 的空间要用 `vgs` 看，LV 已有但文件系统没扩的空间要结合 `lvs` 和 `df` 判断。

### 删除正在使用的 LV

不要对已挂载或被进程使用的 LV 执行 `lvremove`。先 `findmnt`、`fuser`，停止使用并正常卸载。

---

## ⚠ 常见问题

### 问题 1：pvcreate 提示 device excluded by a filter

**现象**：设备存在，但 LVM 报它被 devices file 或 filter 排除。

**原因**：LVM 的设备发现策略不允许扫描该 loop，或系统使用 `/etc/lvm/devices/system.devices` 管理允许设备。

**处理步骤**：

1. 确认设备确为本章 loop，并记录 `losetup -j` 和 `lsblk`。
2. 运行 `sudo lvmdevices` 查看当前设备列表。
3. 仅在确认安全后按系统策略用 `sudo lvmdevices --adddev "$loop1"` 添加练习设备。
4. 重新运行 `pvs`，练习结束后按策略移除条目。

**怎样算处理好**：LVM 只发现预期练习 loop，`pvs` 不出现宿主真实数据盘。

**怎样预防**：不随意放宽全局 filter；使用明确 devices file 管理允许设备。

### 问题 2：pvcreate 发现已有文件系统签名

**现象**：命令警告设备上已有 ext4、GPT 或其他签名。

**原因**：变量指错设备，或复用了旧练习镜像。

**处理步骤**：

1. 不输入 yes，不使用 `-ff`。
2. 用 `lsblk -f`、`findmnt`、`wipefs -n` 查明签名和挂载状态。
3. 若是未知或真实数据，立即停止。
4. 若仅是可丢弃练习镜像，解除 loop、删除镜像并重新创建。

**怎样算处理好**：新练习设备无旧签名，目标路径、大小和来源全部对应。

**怎样预防**：每章使用独立镜像文件名，写操作前总是执行 `wipefs -n`。

### 问题 3：lvcreate 报卷组空间不足

**现象**：请求 300 MiB，但 `VG Free` 小于请求值。

**原因**：元数据、对齐和已有 LV 已占用区段；把 PV 标称容量误当作全部可分配容量。

**处理步骤**：

1. `vgs -o vg_size,vg_free,vg_extent_size,vg_free_count` 查看真实空闲量。
2. 减小 `-L` 请求，或添加另一个已核对 PV。
3. 不删除未知 LV 腾空间。
4. 创建后用 `lvs` 和 `vgs` 复核。

**怎样算处理好**：LV 大小符合计划，VG 仍保留预期空闲区段。

**怎样预防**：按 `VG Free` 规划，并为快照、元数据和未来扩容留余量。

### 问题 4：/dev/vg_lab/data 不存在

**现象**：`lvs` 可能看得到 LV，但设备节点缺失或无法使用。

**原因**：LV 未激活、device-mapper 不可用，或当前环境不允许访问 `/dev/mapper/control`。

**处理步骤**：

1. 运行 `sudo lvs -o lv_name,lv_attr,lv_active` 查看激活状态。
2. 检查 `sudo dmsetup version` 和 `/dev/mapper/control`。
3. 在正常环境可用 `sudo vgchange -ay vg_lab` 激活。
4. 若报 Operation not permitted，停止；不要伪造节点，换到具备 device-mapper 权限的练习 WSL。

**怎样算处理好**：LV active，两个标准路径可解析，`lsblk` 显示 TYPE lvm。

**怎样预防**：练习前确认 WSL 内核和环境支持 device-mapper，不在受限容器中强行创建。

### 问题 5：以为删除 LV 会保留里面的文件

**现象**：`lvremove` 后文件系统和其中数据无法再挂载。

**原因**：LV 是文件系统的底层块设备，删除映射和元数据不是“删除空目录”。

**处理步骤**：

1. 立即停止在 VG 上创建新 LV，减少区段被重用。
2. 保留底层设备，不运行 `pvremove` 或 `wipefs`。
3. 从独立备份恢复；必要时联系专业数据恢复人员。
4. 不把快照当作删除前唯一备份。

**怎样算处理好**：数据从已验证备份恢复到新卷，并完成读回检查。

**怎样预防**：删除前用 `findmnt`、`lvs`、业务清单三方确认，重要数据必须有独立备份。

---

## 🎯 动手练习

### 练习 1：画出并解释关系

假设 `/dev/loop7` 和 `/dev/loop8` 是两个 PV，都属于 `vg_lab`；VG 中有 `data` 和 `logs` 两个 LV，分别建立 ext4 和 XFS。画出从挂载点到 loop 的层次，并说明 `df`、`lvs`、`vgs`、`pvs` 分别回答什么问题。

**验收标准**：层次包含挂载点、文件系统、LV、VG、PV、loop；明确 `df` 不显示 VG Free；说明 LVM 不等于 RAID 或备份。

### 练习 2：在隔离镜像上创建 128 MiB LV

按本章步骤创建两个 256 MiB 镜像、两个 PV、`vg_lab` 和 128 MiB `data` LV；创建 ext4、挂载、写入并读回测试文件；最后逆序清理。环境不支持 device-mapper 时，记录实际错误并停止，不伪造成功。

**验收标准**：所有写操作目标均为本章 loop；`pvs/vgs/lvs/lsblk/findmnt` 关系一致；测试文件可读回；清理后没有 `vg_lab` 和对应 loop；受限环境明确记录未实测步骤。

卡住了看文末参考答案。

## 📌 一句话总结

LVM 把块设备初始化为 PV，把多个 PV 合成 VG 空间池，再从 VG 划出 LV；LV 仍需创建文件系统并挂载，所有创建和删除都要核对设备并按依赖顺序操作。

## 参考资料

- [Ubuntu Server documentation: Logical Volume Management](https://documentation.ubuntu.com/server/how-to/storage/manage-logical-volumes/)
- [lvm(8) - Linux manual page](https://man7.org/linux/man-pages/man8/lvm.8.html)
- [pvcreate(8) - Linux manual page](https://man7.org/linux/man-pages/man8/pvcreate.8.html)
- [vgcreate(8) - Linux manual page](https://man7.org/linux/man-pages/man8/vgcreate.8.html)
- [lvcreate(8) - Linux manual page](https://man7.org/linux/man-pages/man8/lvcreate.8.html)

## 下一章

第 58 章继续 LVM：给 PV、VG、LV 和文件系统逐层扩容，理解 ext4 缩小的危险顺序、XFS 不能缩小，以及快照的写时复制和空间耗尽风险。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->



































## 参考答案

### 练习 1

```text
/mnt/data ─ ext4 ─ LV data ─┐
                             ├─ VG vg_lab ─ PV loop7
/mnt/logs ─ XFS  ─ LV logs ─┘            └─ PV loop8
```

- `df -hT`：已挂载文件系统的容量、已用和可用空间。
- `lvs`：LV 的大小、属性及区段位于哪些 PV。
- `vgs`：VG 总容量和还没分给 LV 的空闲空间。
- `pvs`：哪些设备是 PV、属于哪个 VG、各自剩余多少。

VG 跨两个 PV 不会自动复制数据，所以不是 RAID，也不能代替备份。

### 练习 2

```bash
img1=/tmp/ch57-pv1.img
img2=/tmp/ch57-pv2.img
truncate -s 256M "$img1"
truncate -s 256M "$img2"
loop1=$(sudo losetup --find --show "$img1")
loop2=$(sudo losetup --find --show "$img2")
[[ $loop1 == /dev/loop[0-9]* && $loop2 == /dev/loop[0-9]* && $loop1 != "$loop2" ]] || exit 1
lsblk -o NAME,PATH,TYPE,SIZE,FSTYPE,MOUNTPOINTS "$loop1" "$loop2"
sudo wipefs -n "$loop1" "$loop2"
sudo pvcreate "$loop1" "$loop2"
sudo vgcreate vg_lab "$loop1" "$loop2"
sudo lvcreate -L 128M -n data vg_lab
sudo mkfs.ext4 -L CH57_DATA /dev/vg_lab/data
sudo mkdir -p /mnt/ch57-data
sudo mount /dev/vg_lab/data /mnt/ch57-data
printf 'chapter 57\n' | sudo tee /mnt/ch57-data/check.txt
sudo cat /mnt/ch57-data/check.txt
sudo pvs -o pv_name,pv_size,pv_free,vg_name
sudo vgs -o vg_name,pv_count,lv_count,vg_size,vg_free
sudo lvs -o lv_name,vg_name,lv_size,devices
findmnt /mnt/ch57-data
```

清理前先确认测试数据不再需要，再按 `umount → lvremove → vgremove → pvremove → losetup -d → rm` 的顺序执行。若任何创建命令报 device-mapper 权限错误，就停止并保留实际错误记录。
