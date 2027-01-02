# 第 51 章 虚拟磁盘（一）：在 Linux 里用镜像文件当硬盘

> 所属部分：第九部分 磁盘管理　·　预计用时：60 分钟（阅读 30 分钟 + 动手 30 分钟）

## 这一章学什么

分区、格式化和挂载是高风险操作，不能拿系统真实磁盘试错。Linux 的 loop 设备可以把一个普通镜像文件映射成块设备。后续章节只操作这个练习块设备，做错时最多损坏临时镜像。

这一章讲：

- 镜像文件、稀疏文件和实际占用空间的区别。
- 用 `fallocate` 创建预分配镜像，用 `losetup` 建立 loop 映射。
- 用 `--find --show` 获取真实分配的设备名，而不是猜 `/dev/loop0`。
- 用 `lsblk`、`losetup -l` 和反向查询确认映射。
- 按“卸载 → 解除映射 → 删除镜像”的顺序安全清理。

学完后，你能为磁盘练习创建一个隔离目标，并能证明某个 `/dev/loopN` 确实对应自己刚创建的镜像。

## 开始之前

- 已完成第 48、49 章，知道普通文件不是块设备，会读 `lsblk` 输出。
- loop 映射需要 root 权限、loop 内核模块和 `/dev/loop-control`。标准 Ubuntu/WSL 2 通常具备；受限容器可能没有。
- 本章固定练习文件是 `/tmp/ch51-disk.img`。不要把命令目标改成 `/dev/sdX`、`/dev/nvme...` 或 WSL 的根设备。
- `/tmp` 可能在内存中。机器内存紧张时把镜像放在 `~/disk-lab/`，但仍要确认剩余空间。

> 实测说明：在 Ubuntu 26.04.1 官方 WSL 根文件系统中实测 `fallocate`、`ls`、`du` 和 losetup 2.41.3 的选项。写作容器没有 `/dev/loop-control`，建立 loop 映射实测返回 `failed to set up loop device: No such file or directory`；因此真实映射、查询和解除步骤均标“⚠ 未实机验证”。

---

## 51.1 普通文件怎样变成块设备

`fallocate` 创建的是普通文件。`losetup` 让内核的 loop 驱动把这个文件暴露为 `/dev/loopN` 块设备。程序向块设备写入的内容，最终落在镜像文件相应偏移位置。

![普通镜像文件经过loop驱动映射成块设备，分区和文件系统工具只操作loop设备](images/ch51-01-loop原理.png)

*图 51-1　loop 是文件与块设备之间的适配层*

| 对象 | 类型 | 本章示例 |
|---|---|---|
| 后端存储 | 普通文件 | `/tmp/ch51-disk.img` |
| 内核映射 | loop 设备 | `/dev/loop7`，编号以实际输出为准 |
| 后续子设备 | 分区 | `/dev/loop7p1`，第 53 章创建 |

删除镜像前必须先解除 loop 映射。镜像仍被 loop 使用时删除路径，已打开的 inode 仍可能占空间，映射也会变成难以理解的状态。

### loop 不是虚拟机磁盘格式

这里的 `.img` 是原始字节容器，没有 VHDX 的动态元数据。扩展名只是名字。Windows 的 VHDX、qcow2 和 raw 镜像格式不能仅靠改扩展名互换。

---

## 51.2 fallocate、truncate 和 dd 怎样选

创建固定逻辑大小文件有多种方法：

```bash
fallocate -l 256M /tmp/ch51-disk.img
truncate -s 256M /tmp/ch51-sparse.img
dd if=/dev/zero of=/tmp/ch51-zero.img bs=1M count=256 status=progress
```

| 方法 | 典型特点 | 本教程用途 |
|---|---|---|
| `fallocate -l` | 快速预留文件系统块，实际占用接近逻辑大小 | **默认选择**，提前发现空间不足 |
| `truncate -s` | 常创建稀疏文件，逻辑大但未写区域不占块 | 演示逻辑大小与占用不同 |
| `dd if=/dev/zero` | 实际写满零，较慢并产生 I/O | 需要明确写零时使用 |

![逻辑大小相同的预分配文件和稀疏文件，实际占用可以完全不同](images/ch51-02-稀疏和预分配.png)

*图 51-2　`ls -lh` 看逻辑大小，`du -h` 看实际占用*

### 实测 fallocate

```bash
root@ZHANG-PC:~# fallocate -l 64M /tmp/ch51-disk.img
root@ZHANG-PC:~# ls -lh /tmp/ch51-disk.img
-rw-r--r-- 1 root root 64M Jan  1 10:42 /tmp/ch51-disk.img
root@ZHANG-PC:~# du -h /tmp/ch51-disk.img
64M     /tmp/ch51-disk.img
```

- `-l 64M` 指定长度为 64 MiB。
- `ls -lh` 的 Size 是逻辑长度。
- `du -h` 是当前后端文件系统分配的空间。

**看到什么算做对**：路径准确，逻辑大小和实际占用都约为 64M。

本章正式练习建议 256 MiB，足够后续创建小分区和文件系统：

```bash
sudo fallocate -l 256M /tmp/ch51-disk.img
```

在生产系统不要用很大的镜像测试。先运行 `df -h /tmp`，预留系统运行空间。

---

## 51.3 用 losetup 建立映射

### 不要猜 loop 编号

`/dev/loop0` 可能已被 Snap、WSL 或其他程序使用。让内核找空闲设备，并让命令打印结果：

```bash
root@ZHANG-PC:~# loopdev=$(losetup --find --show /tmp/ch51-disk.img)
root@ZHANG-PC:~# printf 'loopdev=%s\n' "$loopdev"
loopdev=/dev/loop7
```

⚠ 映射和设备号未实机验证，`/dev/loop7` 只是格式示例。

参数：

- `--find`（`-f`）寻找尚未使用的 loop 设备。
- `--show` 在建立映射后打印分配到的设备名。
- 最后一个参数是后端镜像的准确路径。
- `$(...)` 捕获命令输出到变量。

必须检查变量非空且是 loop 路径：

```bash
case "$loopdev" in
  /dev/loop[0-9]*) printf '练习设备：%s\n' "$loopdev" ;;
  *) printf '没有得到安全的 loop 设备\n' >&2; exit 1 ;;
esac
```

若 `losetup` 失败，命令替换的退出状态会非 0；在脚本中使用 `set -e` 或显式判断：

```bash
if ! loopdev=$(sudo losetup --find --show /tmp/ch51-disk.img); then
    echo '建立 loop 映射失败' >&2
    exit 1
fi
```

### 为后续分区准备 `-P`

第 53 章在镜像中建立分区后，需要内核扫描分区表：

```bash
loopdev=$(sudo losetup --find --show --partscan /tmp/ch51-disk.img)
```

`--partscan`（`-P`）要求内核扫描分区表。空白镜像现在还没有分区，所以只会出现 `/dev/loopN`；第 53 章写入 GPT 后会重新扫描并出现 `/dev/loopNp1`。

### 受限环境中的实测失败

写作容器实测：

```bash
root@ZHANG-PC:~# losetup --find --show /tmp/ch51-disk.img
losetup: /tmp/ch51-disk.img: failed to set up loop device: No such file or directory
root@ZHANG-PC:~# echo $?
1
```

这是容器没有 loop 控制设备，不是镜像路径写错。标准 WSL 若也失败，先检查：

```bash
ls -l /dev/loop-control
sudo losetup --find
```

不要自行用 `mknod` 猜主次设备号；内核或权限不支持时，改在正常 WSL 2 发行版中练习。

---

## 51.4 验证映射确实属于你的镜像

建立映射后不要立刻分区，先从三个方向验证。

### 由设备查后端文件

```bash
sudo losetup -l "$loopdev"
```

预期格式：

```text
NAME       SIZELIMIT OFFSET AUTOCLEAR RO BACK-FILE
/dev/loop7         0      0         0  0 /tmp/ch51-disk.img
```

⚠ 未实机验证。

### 由镜像反查设备

```bash
sudo losetup -j /tmp/ch51-disk.img
```

预期：

```text
/dev/loop7: [....]:... (/tmp/ch51-disk.img)
```

`-j` 是 associated file，列出与该文件关联的 loop。若出现多个设备，说明重复映射了同一镜像，应先查清并只保留需要的一个。

### 用 lsblk 看类型和大小

```bash
lsblk -o NAME,PATH,TYPE,SIZE,FSTYPE,MOUNTPOINTS "$loopdev"
```

预期：

```text
NAME  PATH       TYPE SIZE FSTYPE MOUNTPOINTS
loop7 /dev/loop7 loop 256M
```

![设备、后端文件和lsblk容量三方一致才进入下一步](images/ch51-03-三方验证.png)

*图 51-3　不要只凭变量名相信目标*

**看到什么算做对**：设备类型是 `loop`、大小约 256M、BACK-FILE 是固定练习镜像、当前没有文件系统和挂载点。

若看到 `MOUNTPOINTS` 非空，说明该 loop 已被使用；停止操作，不能在其上创建新分区表。

---

## 51.5 loop 映射期间能做什么

建立 loop 后，块设备工具可以把它当作小硬盘：

- 第 53 章用 `fdisk`/`parted` 写 GPT 和分区。
- 第 54 章在分区上用 `mkfs` 创建文件系统并挂载。
- 第 55 章用 UUID 配置自动挂载。

但 loop 不复制数据。修改 `/dev/loop7` 就是在修改 `/tmp/ch51-disk.img`。删除、覆盖镜像会影响设备。

### 只读映射

检查未知镜像时可建立只读映射：

```bash
readonly_loop=$(sudo losetup --find --show --read-only image.img)
```

`--read-only`（`-r`）让块设备只读，适合初步检查。它不代表镜像内容可信；挂载未知文件系统仍应使用只读选项并在隔离环境中处理。

### 自动清理选项

`losetup --find --show --autoclear` 可设置最后一个使用者关闭设备后自动清理。但新手教程仍显式 `losetup -d`，因为清理时机更容易验证。

---

## 51.6 正确解除映射

### 逆序清理

![创建顺序是文件到loop再到分区和挂载，清理必须完全反向](images/ch51-04-逆序清理.png)

*图 51-4　先卸载上层，再拆下层*

如果目前只有空白 loop，没有挂载：

```bash
sudo losetup --detach "$loopdev"
sudo losetup -j /tmp/ch51-disk.img
rm -- /tmp/ch51-disk.img
```

- `--detach`（`-d`）解除映射。
- 反向查询无输出且退出后，确认没有关联设备。
- `rm --` 中的 `--` 结束选项，避免以 `-` 开头的名字被解释为参数。

如果后续已经挂载，顺序必须是：

```text
停止使用挂载点的进程
→ umount 挂载点
→ losetup -d loop设备
→ 删除挂载点目录
→ 删除镜像文件
```

绝不能在仍挂载时强行 detach 或删除镜像。

### 用 trap 防止脚本中途留下设备

```bash
#!/bin/bash
set -euo pipefail
img=/tmp/ch51-disk.img
loopdev=''
cleanup() {
    if [[ -n $loopdev ]]; then
        sudo losetup -d "$loopdev" || true
    fi
    rm -f -- "$img"
}
trap cleanup EXIT

fallocate -l 256M "$img"
loopdev=$(sudo losetup --find --show "$img")
lsblk "$loopdev"
```

这个脚本只适用于未挂载的本章演示。后续有挂载时 cleanup 必须先卸载。`rm -f` 的目标由脚本固定，不能改成未验证变量。

---

## 51.7 一次完整练习流程

下面流程只碰 `/tmp/ch51-disk.img`：

```bash
# 1. 检查后端空间

df -h /tmp

# 2. 创建预分配镜像
sudo fallocate -l 256M /tmp/ch51-disk.img
ls -lh /tmp/ch51-disk.img
du -h /tmp/ch51-disk.img

# 3. 建立映射并捕获设备名
loopdev=$(sudo losetup --find --show --partscan /tmp/ch51-disk.img)
printf 'loopdev=%s\n' "$loopdev"

# 4. 三方验证
sudo losetup -l "$loopdev"
sudo losetup -j /tmp/ch51-disk.img
lsblk -o NAME,PATH,TYPE,SIZE,FSTYPE,MOUNTPOINTS "$loopdev"

# 5. 本章不分区，直接清理
sudo losetup -d "$loopdev"
sudo losetup -j /tmp/ch51-disk.img
rm -- /tmp/ch51-disk.img
```

⚠ 步骤 3–5 未实机验证。

每一步都成功才继续。若变量为空、后端路径不符、已有 FSTYPE 或挂载点，立即停止，不执行后续写操作。

---

## ⚠ 常见问题

### 问题 1：losetup 提示 Permission denied

**现象**：普通用户建立映射时权限被拒绝。

**原因**：配置 loop 设备需要管理权限。

**处理步骤**：

1. 确认镜像是自己创建的固定练习文件。
2. 对单条 `losetup` 使用 sudo，不要给 `/dev/loop*` 全员写权限。
3. 用 `sudo losetup -j 镜像` 验证映射。
4. 仍失败时检查是否处于不允许 loop 的容器。

**怎样算处理好**：得到一个空闲 loop，反向查询只对应练习镜像。

**怎样预防**：最小化 sudo 范围，不通过 chmod 放宽设备权限。

### 问题 2：写死 /dev/loop0，结果破坏了别的映射

**现象**：命令操作了 Snap 或其他任务正在用的 loop0。

**原因**：设备编号不是为本教程保留的，不能猜。

**处理步骤**：

1. 立即停止所有写操作。
2. 用 `losetup -l` 和 `lsblk` 查 loop0 的 BACK-FILE 和挂载点。
3. 不要 detach 不属于本练习的设备。
4. 重新用 `--find --show` 分配空闲设备并捕获输出。

**怎样算处理好**：练习变量指向后端为 `/tmp/ch51-disk.img` 的独立设备。

**怎样预防**：永远使用 `loopdev=$(losetup --find --show ...)`，随后三方验证。

### 问题 3：losetup 显示 No such file or directory

**现象**：镜像存在，但建立 loop 仍提示找不到。

**原因**：可能没有 `/dev/loop-control`、loop 模块或容器禁止设备操作，而不是后端文件不存在。

**处理步骤**：

1. `ls -l /tmp/ch51-disk.img` 确认后端。
2. `ls -l /dev/loop-control` 检查控制设备。
3. 在标准 WSL 2 Ubuntu 中重试，不在受限容器里手工造设备节点。
4. 用 `wsl -l -v` 确认发行版是 WSL 2。

**怎样算处理好**：标准环境能返回 `/dev/loopN`，或明确确认当前环境不支持并停止练习。

**怎样预防**：练习前先检查 loop-control，不把容器限制误判为命令错误。

### 问题 4：解除 loop 时提示 Device or resource busy

**现象**：`losetup -d` 失败，设备仍在使用。

**原因**：其分区仍挂载、进程打开设备，或内核还在使用上层映射。

**处理步骤**：

1. `lsblk -o NAME,MOUNTPOINTS "$loopdev"` 找挂载点。
2. `findmnt --source "$loopdev"` 及其分区查挂载。
3. 停止相关进程并正常 `umount`。
4. 再执行 `losetup -d`，不要用删除镜像绕过。

**怎样算处理好**：`losetup -j 镜像` 无输出，挂载表中也没有对应来源。

**怎样预防**：始终按挂载 → 分区 → loop 的反向顺序清理。

### 问题 5：镜像显示 10G，du 却只有几 KB

**现象**：`ls -lh` 和 `du -h` 差异很大。

**原因**：使用 `truncate` 创建了稀疏文件，未写区域只有逻辑长度，没有分配后端块。

**处理步骤**：

1. 用 `stat`、`ls -ls` 和 `du` 同时查看。
2. 确认后端文件系统实际剩余容量。
3. 若想提前占满练习空间，删除固定练习文件后改用 `fallocate` 重建。
4. 不要把逻辑大小当作已经预留成功。

**怎样算处理好**：理解并记录逻辑大小与实际占用；选择符合练习目的的方法。

**怎样预防**：本教程磁盘练习默认用 `fallocate`，并同时检查 `ls` 与 `du`。

---

## 🎯 动手练习

### 练习 1：比较预分配和稀疏文件

在 `/tmp/ch51-practice/` 中分别用 `fallocate` 和 `truncate` 创建两个 64 MiB 文件，用 `ls -lh` 和 `du -h` 比较。结束后只删除这个练习目录。

**验收标准**：两个文件逻辑大小都是 64M；预分配文件实际占用约 64M，稀疏文件接近 0；能解释差异；固定练习目录已删除。

### 练习 2：建立并验证 loop

1. 创建 `/tmp/ch51-practice.img`，预分配 128 MiB。
2. 用 `--find --show --partscan` 建立映射并捕获设备名。
3. 从 `losetup -l`、`losetup -j`、`lsblk` 三个方向验证。
4. 不分区、不格式化；解除映射后删除镜像。

**验收标准**：设备类型为 loop、大小约 128M、BACK-FILE 完全匹配；清理后反向查询无输出且镜像不存在。环境不支持 loop 时，记录 `/dev/loop-control` 检查结果和原始报错，不自行创建设备节点。

卡住了看文末参考答案。

---

## 📌 一句话总结

`fallocate` 创建预分配镜像，`losetup --find --show` 让内核分配空闲 loop 块设备；捕获设备名后必须核对类型、容量和 BACK-FILE，清理时先卸载上层，再 detach loop，最后删除固定练习镜像。

## 参考资料

- [losetup(8) - Linux manual page](https://man7.org/linux/man-pages/man8/losetup.8.html)
- [fallocate(1) - Linux manual page](https://man7.org/linux/man-pages/man1/fallocate.1.html)
- [Linux kernel documentation: Loop devices](https://docs.kernel.org/admin-guide/blockdev/loop.html)

## 下一章

第 52 章从 Windows 端创建 VHDX，再用 `wsl --mount --vhd --bare` 把它作为一块额外虚拟硬盘接入 WSL，并在用完后从 Windows 安全卸载。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->







































## 参考答案

### 练习 1

```bash
mkdir /tmp/ch51-practice
fallocate -l 64M /tmp/ch51-practice/allocated.img
truncate -s 64M /tmp/ch51-practice/sparse.img
ls -lh /tmp/ch51-practice/*.img
du -h /tmp/ch51-practice/*.img
rm -r -- /tmp/ch51-practice
```

后端文件系统可能因压缩、写时复制或 fallocate 支持不同而显示不同数字，以实际输出为准。核心是区分逻辑长度和已分配块。

### 练习 2

```bash
img=/tmp/ch51-practice.img
fallocate -l 128M "$img"
if ! loopdev=$(sudo losetup --find --show --partscan "$img"); then
    ls -l /dev/loop-control
    exit 1
fi
case "$loopdev" in /dev/loop[0-9]*) ;; *) echo '设备名异常'; exit 1;; esac
sudo losetup -l "$loopdev"
sudo losetup -j "$img"
lsblk -o NAME,PATH,TYPE,SIZE,FSTYPE,MOUNTPOINTS "$loopdev"
sudo losetup -d "$loopdev"
sudo losetup -j "$img"
rm -- "$img"
test -e "$img"; echo $?
```

最后退出码 1 表示镜像不存在；解除后 `losetup -j` 应无输出。
