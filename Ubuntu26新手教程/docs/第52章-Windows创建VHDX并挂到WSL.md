# 第 52 章 虚拟磁盘（二）：Windows 创建 VHDX 并挂到 WSL

> 所属部分：第九部分 磁盘管理　·　预计用时：60 分钟（阅读 30 分钟 + 动手 30 分钟）

## 这一章学什么

第 51 章的 raw 镜像完全在 Linux 内使用。本章从 Windows 创建一个真正的动态 VHDX，再用 `wsl --mount --vhd --bare` 把它作为额外块设备交给 WSL。这个流程更接近给服务器接入一块新硬盘，同时仍只操作专用练习文件。

这一章讲：

- raw 镜像与 VHDX 的区别，动态 VHDX 的虚拟容量和物理占用。
- 用 Windows 自带 DiskPart 创建 512 MiB 练习 VHDX。
- `wsl --mount --vhd --bare` 中三个部分分别做什么。
- 在 Ubuntu 中按容量和挂载前后差异识别新设备，不猜 `/dev/sdX`。
- 用完后先卸载 Linux 文件系统，再从 PowerShell `wsl --unmount` 分离 VHDX。

学完后，你能让一个明确的练习 VHDX 作为空白磁盘出现在 WSL 中，并能在不碰 Windows 物理磁盘和 WSL 根磁盘的前提下安全分离它。

## 开始之前

- 已完成第 49–51 章，会看 `lsblk`、`findmnt`，理解“解除设备”和“删除文件”不是一回事。
- 本章使用固定文件 `C:\WSL-Lab\ch52-disk.vhdx`，虚拟容量 512 MiB。不要选择现有 VHDX，不要使用第 50 章的 `ext4.vhdx`。
- DiskPart 和 `wsl --mount` 通常需要管理员 PowerShell。命令执行位置会明确标出。
- **本章所有 Windows/真实 WSL 步骤均 ⚠ 未实机验证。** 写作环境没有 Windows。操作前以本机 `wsl --help`、DiskPart `help create vdisk` 为准。

> 安全边界：只创建和附加本章专用 VHDX 文件。本章不运行 `clean`、`delete disk`，也不对任何 Windows 物理磁盘分区。Linux 端只观察空白设备；第 53 章才在练习 VHDX 上建立 GPT。

---

## 52.1 为什么再学一种虚拟磁盘

raw 镜像是连续字节文件，loop 驱动直接映射。VHDX 除虚拟数据区外还有格式元数据，支持动态增长、较大容量和抗断电日志等特性。WSL 能直接附加 VHDX。

![raw镜像由loop映射，VHDX由Windows虚拟磁盘栈附加后交给WSL，两者最终都表现为Linux块设备](images/ch52-01-两种虚拟磁盘.png)

*图 52-1　两条练习路径最终都得到块设备*

| 项目 | raw `.img` | `.vhdx` |
|---|---|---|
| 创建位置 | Linux | Windows |
| 容器元数据 | 没有，原始字节 | 有 VHDX 头和元数据 |
| Linux 接入 | `losetup` | `wsl --mount --vhd` |
| 动态增长 | 稀疏文件可近似实现 | VHDX 原生支持 |
| 本教程用途 | 纯 Linux 实验 | Windows 与 WSL 协同实验 |

扩展名不能决定格式。把 `.img` 改名为 `.vhdx` 不会生成 VHDX；必须用 DiskPart、`New-VHD` 等 VHD 工具创建。

---

## 52.2 创建专用目录和 VHDX

### 第一步：确认 WSL 与练习路径

在**管理员 PowerShell**中：

```powershell
PS C:\Windows\System32> wsl --version
PS C:\Windows\System32> wsl -l -v
PS C:\Windows\System32> New-Item -ItemType Directory -Path C:\WSL-Lab -Force
PS C:\Windows\System32> Test-Path -LiteralPath C:\WSL-Lab\ch52-disk.vhdx
False
```

⚠ 未实机验证。

**看到什么算做对**：目标发行版 VERSION 为 2；最后输出 False，说明没有同名文件。若是 True，立即换一个新名称，不覆盖或删除现有文件。

### 第二步：用 DiskPart 创建动态 VHDX

仍在管理员 PowerShell：

```text
PS C:\Windows\System32> diskpart

DISKPART> create vdisk file="C:\WSL-Lab\ch52-disk.vhdx" maximum=512 type=expandable
  100 percent completed
  DiskPart successfully created the virtual disk file.

DISKPART> detail vdisk
DISKPART> exit
```

⚠ 命令和输出格式未实机验证。

参数：

- `file="..."` 指定新文件的完整路径。固定使用练习目录。
- `maximum=512` 指定虚拟最大容量 512 MiB。
- `type=expandable` 创建动态扩展 VHDX，Windows 文件随写入增长。
- `detail vdisk` 复查当前选中的虚拟磁盘路径、类型和容量。

DiskPart 根据 `.vhdx` 扩展名创建 VHDX。若目标已存在，停止并换名，不使用覆盖手段。

### 第三步：检查 Windows 文件

```powershell
PS C:\Windows\System32> Get-Item -LiteralPath C:\WSL-Lab\ch52-disk.vhdx |
>>   Select-Object FullName,Length,LastWriteTime
```

动态 VHDX 的 Length 应远小于 512 MiB；虚拟容量仍是 512 MiB。这与第 50 章的动态磁盘原理相同。

![动态VHDX创建后文件很小，写入数据时在虚拟上限内逐步增长](images/ch52-02-动态增长.png)

*图 52-2　“最大 512 MiB”不是立即占用 512 MiB*

---

## 52.3 用 --bare 接入 WSL

### 为什么用 --bare

空白 VHDX 没有分区和文件系统，WSL 无法自动挂载为目录。`--bare` 只附加块设备，不尝试挂载文件系统，正适合第 53 章继续分区。

在管理员 PowerShell：

```powershell
PS C:\Windows\System32> wsl --mount "C:\WSL-Lab\ch52-disk.vhdx" --vhd --bare
The operation completed successfully.
```

⚠ 未实机验证。

- `wsl --mount` 把额外磁盘附加到 WSL 2 虚拟机。
- 路径是 Windows VHDX 文件。
- `--vhd` 声明参数是虚拟硬盘文件，不是物理磁盘路径。
- `--bare` 只附加，不自动挂载其中的文件系统。

![Windows附加VHDX后，WSL只得到空白块设备；bare不会创建挂载目录](images/ch52-03-bare流程.png)

*图 52-3　附加、分区、格式化、挂载是四个独立动作*

### 反例：漏掉 --vhd 或 --bare

漏掉 `--vhd` 时，WSL 可能把参数按物理磁盘路径解释并报错。空白盘漏掉 `--bare` 时，自动挂载会因没有文件系统而失败。不要为消除报错而改用未知设备路径。

---

## 52.4 在 Ubuntu 中识别新设备

### 最安全的方法：比较前后设备清单

附加前先保存：

```bash
zhang@ZHANG-PC:~$ lsblk -dpno NAME,TYPE,SIZE > /tmp/ch52-before.txt
```

附加后：

```bash
zhang@ZHANG-PC:~$ lsblk -dpno NAME,TYPE,SIZE > /tmp/ch52-after.txt
zhang@ZHANG-PC:~$ diff -u /tmp/ch52-before.txt /tmp/ch52-after.txt
```

预期格式：

```text
+ /dev/sdd disk 512M
```

⚠ 设备名和输出未实机验证。你的新设备可能是 `/dev/sde`，不能照抄 `/dev/sdd`。

然后明确保存并核对：

```bash
zhang@ZHANG-PC:~$ disk=/dev/sdd
zhang@ZHANG-PC:~$ lsblk -o NAME,PATH,TYPE,SIZE,FSTYPE,MOUNTPOINTS "$disk"
NAME PATH     TYPE SIZE FSTYPE MOUNTPOINTS
sdd  /dev/sdd disk 512M
zhang@ZHANG-PC:~$ sudo blkid "$disk"
zhang@ZHANG-PC:~$ echo $?
2
```

⚠ 未实机验证。空白盘 `blkid` 没输出并返回非零是预期，但不能单凭这一点确认设备身份。

**看到什么算做对**：前后差异只新增一块约 512M 的 `disk`；没有子分区、FSTYPE 和 MOUNTPOINTS；Windows 路径是本章练习 VHDX。

### 再做一次排除检查

```bash
findmnt --source "$disk"
lsblk -ndo PKNAME "$disk"
```

目标整盘不应已挂载，也不应是另一个设备的子设备。不要选择承载 `/`、`[SWAP]` 或 `/mnt/wslg/distro` 的盘。

---

## 52.5 设备出现后为什么还不能存文件

当前只完成“接入块设备”：

```text
C:\WSL-Lab\ch52-disk.vhdx
        ↓ wsl --mount --vhd --bare
/dev/sdd（空白块设备）
```

它还没有：

- GPT 分区表和分区，第 53 章创建。
- ext4/XFS 文件系统，第 54 章创建。
- Linux 挂载点，第 54 章创建。
- 开机自动挂载配置，第 55 章创建。

因此 `cd /dev/sdd` 报错、`mount /dev/sdd /mnt/...` 失败都正常。本章不要提前运行 `mkfs`。

---

## 52.6 用完后安全分离

本章没有文件系统和挂载点，可以直接从 Windows 分离。但若后续章节已经挂载，必须先在 Ubuntu 内卸载。

### 完整清理顺序

![安全分离顺序是停止使用、Linux卸载、Windows分离，最后才选择是否删除VHDX](images/ch52-04-分离顺序.png)

*图 52-4　删除 VHDX 从来不是“卸载”步骤*

1. 在 Ubuntu 中检查并卸载其分区：

```bash
findmnt --source /dev/sdd
# 后续若 /dev/sdd1 已挂载：
sudo umount /mnt/ch52
```

2. 回到**管理员 PowerShell**，用创建时的准确 Windows 路径分离：

```powershell
PS C:\Windows\System32> wsl --unmount "C:\WSL-Lab\ch52-disk.vhdx"
The operation completed successfully.
```

⚠ 未实机验证。

3. 回 Ubuntu 复查：

```bash
lsblk -dpno NAME,TYPE,SIZE
```

新设备应消失。某些情况下所有 WSL 会话状态变化，应重新打开终端再检查。

4. 若还要做第 53 章，**保留 VHDX**。只有明确不再需要且已分离时，才在普通 PowerShell 删除固定练习文件：

```powershell
Remove-Item -LiteralPath C:\WSL-Lab\ch52-disk.vhdx
```

删除不可逆，执行前再次 `Get-Item` 看路径和大小。本章练习验收不要求删除，以便下一章使用。

### 不带路径的 wsl --unmount

官方命令允许省略磁盘路径，此时会分离所有通过 WSL 挂载的磁盘。不要在有其他任务的机器上这样做；始终给出本章 VHDX 的准确路径，限制影响范围。

---

## 52.7 一次完整的安全清单

```text
管理员 PowerShell：
1. wsl -l -v，确认 WSL 2
2. 确认 C:\WSL-Lab\ch52-disk.vhdx 不存在
3. DiskPart 创建 maximum=512 type=expandable
4. detail vdisk 核对准确路径

Ubuntu：
5. 保存 lsblk 附加前清单

管理员 PowerShell：
6. wsl --mount "准确路径" --vhd --bare

Ubuntu：
7. 保存附加后清单并 diff
8. 核对新增 512M disk 无 FSTYPE、无挂载点

结束时：
9. 先卸载任何 Linux 文件系统
10. wsl --unmount "准确路径"
11. lsblk 确认设备消失
```

每次只操作固定练习 VHDX。任何容量、路径或设备数量不符合预期都停止。

---

## ⚠ 常见问题

### 问题 1：create vdisk 提示文件已存在

**现象**：DiskPart 无法创建同名 VHDX。

**原因**：练习路径已有文件，可能是上次练习或重要磁盘。

**处理步骤**：

1. 退出 DiskPart，不覆盖、不删除。
2. 用 `Get-Item -LiteralPath` 查看现有文件。
3. 用 `wsl -l -v` 和已有记录确认它是否在用。
4. 改用新的章节练习名，如 `ch52-disk-02.vhdx`。

**怎样算处理好**：新路径原先不存在，创建后 detail vdisk 指向新文件。

**怎样预防**：创建前总是 `Test-Path`，练习文件名包含章节号。

### 问题 2：wsl --mount 提示需要管理员权限

**现象**：普通 PowerShell 执行后访问被拒绝。

**原因**：附加磁盘需要提升的 Windows 权限。

**处理步骤**：

1. 关闭当前命令，不修改文件 ACL。
2. 从开始菜单打开“以管理员身份运行”的 PowerShell。
3. 再确认路径是练习 VHDX。
4. 重试并在 Ubuntu 用前后清单验证。

**怎样算处理好**：命令成功且只新增预期 512M 块设备。

**怎样预防**：步骤中明确区分普通和管理员 PowerShell，不靠放宽文件权限绕过。

### 问题 3：附加后不知道哪个 /dev/sdX 是练习盘

**现象**：`lsblk` 有多块大小相近的设备，无法确定目标。

**原因**：只看了附加后的清单，没有记录前后差异。

**处理步骤**：

1. 不执行分区或格式化。
2. 从 PowerShell按准确路径 `wsl --unmount`。
3. 保存 `lsblk -dpno NAME,TYPE,SIZE` 基线。
4. 重新附加并 diff 前后清单。
5. 同时核对虚拟容量和无挂载点状态。

**怎样算处理好**：唯一新增设备与 512M 练习 VHDX对应。

**怎样预防**：每次热插拔都保存前后清单，不按 sdX 字母猜。

### 问题 4：wsl --unmount 提示磁盘正在使用

**现象**：分离失败或报告设备忙。

**原因**：设备上的分区仍挂载，终端当前目录或进程仍在挂载点中。

**处理步骤**：

1. 用 `findmnt` 和 `lsblk` 找该盘所有挂载点。
2. 让所有终端离开挂载目录，停止使用文件的程序。
3. 在 Ubuntu 正常 `umount` 每个挂载点。
4. 再用准确 VHDX 路径执行 `wsl --unmount`。

**怎样算处理好**：Windows 命令成功，Ubuntu 的 lsblk 中设备消失。

**怎样预防**：分离前固定执行“findmnt → umount → unmount”清单。

### 问题 5：误把 ext4.vhdx 当成练习盘

**现象**：准备附加或删除的文件位于发行版 LocalState，名称是 `ext4.vhdx`。

**原因**：混淆了 WSL 根磁盘与本章额外 VHDX。

**处理步骤**：

1. 立即停止，不运行 DiskPart、mount、delete。
2. 第 50 章方法查询发行版注册 BasePath。
3. 练习只使用 `C:\WSL-Lab\ch52-disk.vhdx`。
4. 若已误操作，停止启动发行版并从备份恢复或寻求专业恢复。

**怎样算处理好**：目标路径完全位于练习目录，根发行版仍能正常启动。

**怎样预防**：路径中包含 `WSL-Lab` 和章节号；每次 detail vdisk 后人工复核。

---

## 🎯 动手练习

### 练习 1：创建并只读检查 VHDX

在管理员 PowerShell 中创建 `C:\WSL-Lab\ch52-practice.vhdx`，虚拟容量 384 MiB、动态扩展。用 `detail vdisk` 和 `Get-Item` 分别记录虚拟容量、Windows 文件长度。不附加。

**验收标准**：创建前路径不存在；detail 路径准确、虚拟容量约 384 MiB；Windows Length 小于虚拟容量；未选择任何物理磁盘。

### 练习 2：附加、识别、分离

1. 保存 Ubuntu 的附加前设备清单。
2. 用 `--vhd --bare` 附加练习 VHDX。
3. 保存附加后清单并找出唯一新增设备。
4. 验证它是约 384M 的 disk，无文件系统和挂载点。
5. 从 PowerShell 按准确路径分离，并确认设备消失。

**验收标准**：新增设备只对应练习 VHDX；未运行 fdisk、parted、mkfs；分离后清单恢复；VHDX 文件保留供检查。

卡住了看文末参考答案。

---

## 📌 一句话总结

DiskPart 在固定练习路径创建动态 VHDX，`wsl --mount 路径 --vhd --bare` 只把它作为空白块设备交给 WSL；用附加前后 `lsblk` 差异识别设备，结束时先卸载 Linux 文件系统，再按准确 Windows 路径 `wsl --unmount`。

## 参考资料

- [Microsoft Learn: Mount a Linux disk in WSL 2](https://learn.microsoft.com/en-us/windows/wsl/wsl2-mount-disk)
- [Microsoft Learn: Basic commands for WSL - mount a disk](https://learn.microsoft.com/en-us/windows/wsl/basic-commands#mount-a-disk-or-device)
- [Microsoft Learn: create vdisk](https://learn.microsoft.com/en-us/windows-server/administration/windows-commands/create-vdisk)

## 下一章

第 53 章只在第 51 章 loop 镜像或本章练习 VHDX 上使用 `fdisk` 和 `parted`，创建 GPT 分区表和分区，并核对起止边界。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->







































## 参考答案

> 所有命令均 ⚠ 未实机验证。不要把路径替换成现有 VHDX。

### 练习 1

```powershell
$path = 'C:\WSL-Lab\ch52-practice.vhdx'
New-Item -ItemType Directory C:\WSL-Lab -Force
Test-Path -LiteralPath $path
# False 后进入 diskpart
```

```text
DISKPART> create vdisk file="C:\WSL-Lab\ch52-practice.vhdx" maximum=384 type=expandable
DISKPART> detail vdisk
DISKPART> exit
```

```powershell
Get-Item -LiteralPath $path | Select-Object FullName,Length
```

### 练习 2

Ubuntu 先运行：

```bash
lsblk -dpno NAME,TYPE,SIZE > /tmp/ch52-before.txt
```

管理员 PowerShell：

```powershell
wsl --mount "C:\WSL-Lab\ch52-practice.vhdx" --vhd --bare
```

Ubuntu：

```bash
lsblk -dpno NAME,TYPE,SIZE > /tmp/ch52-after.txt
diff -u /tmp/ch52-before.txt /tmp/ch52-after.txt
lsblk -o NAME,PATH,TYPE,SIZE,FSTYPE,MOUNTPOINTS /dev/实际新增设备
```

管理员 PowerShell：

```powershell
wsl --unmount "C:\WSL-Lab\ch52-practice.vhdx"
```

最后再次 `lsblk -dpno NAME,TYPE,SIZE`，新增设备应消失。
