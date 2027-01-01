# 第 50 章 WSL 自己的虚拟磁盘：ext4.vhdx 的位置、扩容、移动和压缩

> 所属部分：第九部分 磁盘管理　·　预计用时：65 分钟（阅读 40 分钟 + 动手 25 分钟）

## 这一章学什么

WSL 2 把每个 Linux 发行版的根文件系统保存在 Windows 上的动态 VHDX 文件中。Ubuntu 里删除文件后，ext4 得到了空闲块，但 Windows 看到的 VHDX 文件通常不会立刻缩小。扩容、移动和回收 Windows 空间也分别是不同操作。

这一章讲：

- `ext4.vhdx` 与 Ubuntu 根文件系统的关系，最大容量和 Windows 实际占用为什么不同。
- 怎样按发行版注册信息找到准确 VHDX 路径，而不是在 AppData 中猜。
- 用 `wsl --manage ... --resize` 扩大上限，用 `--move` 迁移发行版。
- 删除 Linux 文件、trim 和压缩 VHDX 三步为什么缺一不可。
- 操作前备份、完整关闭 WSL、验证和恢复的安全流程。

学完后，你能区分 Linux 可用空间、VHDX 虚拟上限和 Windows 文件实际大小，并能为扩容、迁移或压缩选择正确方法。

## 开始之前

- 已完成第 6 章，知道 `wsl --export` 和 `wsl --import` 是备份、还原工具；已完成第 49 章，会用 `df` 和 `du`。
- 本章命令涉及 Windows 上真实的 WSL 发行版和 VHDX。**写作环境没有 Windows，全部 Windows/真实 WSL 步骤均为 ⚠ 未实机验证。** 每一步都给出验证方法，请先在不重要的测试发行版练习。
- 扩容通常容易，缩小虚拟容量复杂且风险更高。本章“压缩”只回收 VHDX 文件尾部的未用物理空间，不降低 Linux 文件系统容量上限。
- 操作前关闭编辑器、Docker Desktop 和所有 WSL 终端，并把重要数据导出到另一块物理磁盘。

> 版本基线：教程目标为 Windows 11、WSL 3.0.5、发行版 `Ubuntu-26.04`。`wsl --manage --resize` 的官方文档要求 WSL 2.5 或更高。命令选项可能随 WSL 更新变化，先运行 `wsl --version` 和 `wsl --help`；若本机帮助没有某选项，先 `wsl --update`，不要套用旧版第三方脚本。

---

## 50.1 ext4.vhdx 是什么

WSL 2 使用轻量虚拟机。Ubuntu 根目录 `/` 所在的 ext4 文件系统，在 Windows 端表现为一个 VHDX 虚拟硬盘文件，常见名称是 `ext4.vhdx`。

![Windows上的ext4.vhdx由WSL挂成Linux块设备，里面的ext4成为Ubuntu根目录](images/ch50-01-vhdx关系.png)

*图 50-1　同一份存储从 Windows 与 Ubuntu 两边看到的样子*

三种数字要分开：

| 数字 | 在哪里看 | 含义 |
|---|---|---|
| Linux 文件系统总容量和可用量 | Ubuntu 中 `df -h /` | ext4 当前可用范围 |
| VHDX 虚拟最大容量 | WSL/VHD 工具 | 动态磁盘允许增长到的上限 |
| VHDX 在 Windows 占用 | PowerShell `Get-Item ... Length` | Windows 卷上当前文件长度 |

动态 VHDX 不会安装后立即占满 1 TB。它随着 Ubuntu 写入数据逐渐增长，但不能超过虚拟上限，也不能超过 Windows 所在卷的实际空闲空间。官方文档所述的新版本默认虚拟上限为 1 TB；旧版 WSL 可能是 512 GB 或 256 GB，应以本机 `df` 和工具输出为准。

### 反例：df 显示 1 TB，就认为 Windows 已经占用 1 TB

`df` 显示的是 Linux 文件系统可增长的范围，不是 Windows 文件当前实际大小。Windows C 盘只有 200 GB 空闲时，VHDX 不可能真的写到 1 TB。

---

## 50.2 找到准确的 VHDX 路径

不要在 `%LOCALAPPDATA%\Packages` 中随意搜索并移动文件。Store 安装、`wsl --import` 和 `wsl --install --location` 的目录可能不同。按 WSL 注册信息查询：

```powershell
PS C:\Users\zhang> $distro = 'Ubuntu-26.04'
PS C:\Users\zhang> $base = Get-ChildItem HKCU:\Software\Microsoft\Windows\CurrentVersion\Lxss |
>>   Where-Object { $_.GetValue('DistributionName') -eq $distro } |
>>   ForEach-Object { $_.GetValue('BasePath') }
PS C:\Users\zhang> $vhd = Join-Path $base 'ext4.vhdx'
PS C:\Users\zhang> $vhd
C:\Users\zhang\AppData\Local\Packages\CanonicalGroupLimited...\LocalState\ext4.vhdx
PS C:\Users\zhang> Get-Item -LiteralPath $vhd | Select-Object FullName,Length
```

⚠ 输出路径和长度未实机验证。脚本各部分：

- `$distro` 必须与 `wsl -l -v` 显示的名称完全一致。
- `HKCU:` 查询当前 Windows 用户注册的发行版。
- `Where-Object` 按 `DistributionName` 精确筛选。
- `Join-Path` 安全拼接路径。
- `-LiteralPath` 不把方括号等字符当通配符。

先验证只得到一个注册项：

```powershell
PS C:\Users\zhang> wsl -l -v
  NAME            STATE           VERSION
* Ubuntu-26.04    Stopped         2
PS C:\Users\zhang> @($base).Count
1
PS C:\Users\zhang> Test-Path -LiteralPath $vhd
True
```

⚠ 未实机验证。

**看到什么算做对**：发行版名称准确、VERSION 为 2、注册项恰好一个、VHDX 路径存在。

### 不要直接操作 AppData 中的文件

WSL 运行时手动复制、改名或移动 `ext4.vhdx`，可能得到不一致副本或让注册路径失效。访问 Linux 文件应走 `\\wsl.localhost\Ubuntu-26.04\`；迁移应使用 WSL 支持的 `--move` 或导出/导入流程。

---

## 50.3 为什么删除文件后 Windows 空间不马上回来

删除一个 Linux 文件，至少涉及三层：

1. ext4 把相应块标为空闲。
2. trim/discard 告诉虚拟磁盘这些块不再使用。
3. VHDX 压缩把可回收区域从 Windows 文件中移除。

![删除、trim和VHDX压缩分别发生在ext4、虚拟块设备和Windows文件三层](images/ch50-02-三步回收.png)

*图 50-2　Linux 空闲不等于 Windows 文件立刻缩小*

只执行 `rm`，`df` 的 Avail 会增加，但 VHDX 可能保持原大小，这是动态虚拟磁盘的正常行为。它保留已分配区域，以便后续再次写入。

先在 Ubuntu 内确认哪些目录占空间：

```bash
zhang@ZHANG-PC:~$ df -h /
zhang@ZHANG-PC:~$ sudo du -xhd1 / | sort -h
```

不要为了压缩而删除不认识的系统目录。`apt clean` 只清 APT 下载缓存，不会清个人文件，也不保证 VHDX 立即缩小。

---

## 50.4 操作前的统一安全步骤

扩容、移动和压缩都先完成：

```powershell
PS C:\Users\zhang> wsl -l -v
PS C:\Users\zhang> wsl --export Ubuntu-26.04 D:\WSL-Backup\Ubuntu-26.04-before-disk.tar
PS C:\Users\zhang> Get-Item D:\WSL-Backup\Ubuntu-26.04-before-disk.tar
PS C:\Users\zhang> wsl --shutdown
PS C:\Users\zhang> wsl -l -v
```

⚠ 未实机验证。

- 备份文件应放到与 VHDX 不同的物理磁盘；同盘损坏时才有恢复价值。
- `wsl --shutdown` 关闭所有发行版和 WSL 2 虚拟机，不只是当前终端。
- 最后一条应显示目标发行版为 `Stopped`。
- Docker Desktop 可能再次启动 WSL；操作前退出它并再次检查。

![所有VHDX维护都遵循备份、关闭、执行、启动、验证的顺序](images/ch50-03-安全流程.png)

*图 50-3　可恢复比操作速度重要*

---

## 50.5 用 wsl --manage 扩大容量

### 什么时候需要扩容

先看 Ubuntu：

```powershell
PS C:\Users\zhang> wsl -d Ubuntu-26.04 -- df -h /
```

若 ext4 接近满，并且 Windows 目标卷仍有足够空间，才考虑扩容。先清理无用数据和查明增长来源；扩容不会解决日志失控。

### 执行步骤

下面把虚拟上限扩大到 150 GB。**新值必须大于当前容量；不要用此命令尝试缩小。**

```powershell
PS C:\Users\zhang> wsl --shutdown
PS C:\Users\zhang> wsl --manage Ubuntu-26.04 --resize 150GB
```

⚠ 未实机验证。官方文档说明支持整数加单位 `B/M/MB/G/GB/T/TB`，不支持 `2.5TB` 这样的十进制值。

预期会看到 e2fsck、resize2fs 的简要信息，最后显示操作成功。WSL 会同时扩大 VHDX 上限和 ext4 文件系统，不需要再手工猜 `/dev/sdX` 运行 `resize2fs`。

启动并验证：

```powershell
PS C:\Users\zhang> wsl -d Ubuntu-26.04 -- df -h /
```

**看到什么算做对**：Size 接近新的 150G，发行版正常启动，能创建和删除一个普通测试文件。

### 扩容不是预分配

把上限改为 150 GB 不表示 Windows 立即多占 150 GB。VHDX 仍按写入增长。Windows 空闲空间不足时，Linux 即使 `df` 显示有余量也可能写入失败，因此两边都要监控。

---

## 50.6 用 wsl --manage 移动发行版

移动适合把整个发行版从容量紧张的 C 盘迁到 D 盘。不要自己拖动 `ext4.vhdx`。

### 执行步骤

先创建专用父目录并检查目标卷空间：

```powershell
PS C:\Users\zhang> New-Item -ItemType Directory -Path D:\WSL -Force
PS C:\Users\zhang> Get-Volume -DriveLetter D | Select-Object DriveLetter,SizeRemaining,Size
PS C:\Users\zhang> wsl --shutdown
PS C:\Users\zhang> wsl --manage Ubuntu-26.04 --move D:\WSL\Ubuntu-26.04
```

⚠ `--move` 及输出未实机验证，请先确认本机 `wsl --help` 中列出了该选项。目标目录应专供这一个发行版使用，不要指向已有项目目录。

验证：

```powershell
PS C:\Users\zhang> wsl -l -v
PS C:\Users\zhang> wsl -d Ubuntu-26.04 -- sh -c 'hostname; df -h /; test -f /etc/os-release && echo OK'
PS C:\Users\zhang> # 再按 50.2 节查询注册路径
```

**看到什么算做对**：发行版名称没变、VERSION 仍为 2、能启动并读到 `/etc/os-release`，注册 BasePath 指向 D 盘新位置。

不要在验证前删除任何旧目录。由 `--move` 管理注册信息和文件；如果命令失败，保留备份并根据报错处理，不要手工“补移动”。

### 兼容方案：导出和导入

若本机没有 `--move`，可按第 6 章使用 `wsl --export` 和 `wsl --import`。但注销原发行版 `wsl --unregister` 会永久删除它，必须在确认备份可读、新发行版可启动且用户配置正确后，单独确认再做。本章不要求执行注销。

---

## 50.7 压缩 VHDX 回收 Windows 空间

### 先理解“压缩”

这里的 compact 不是 ZIP，也不是减小 ext4 的容量上限。它尝试从动态 VHDX 中回收已标记为空闲的物理区域，让 Windows 上的 `ext4.vhdx` 文件变小。

先记录压缩前长度：

```powershell
PS C:\Users\zhang> $before = (Get-Item -LiteralPath $vhd).Length
PS C:\Users\zhang> '{0:N2} GiB' -f ($before / 1GB)
```

⚠ 未实机验证。

### 第一步：在 Ubuntu 内 trim

```powershell
PS C:\Users\zhang> wsl -d Ubuntu-26.04 -u root -- fstrim -av
PS C:\Users\zhang> wsl --shutdown
```

`fstrim -a` 对支持 discard 的已挂载文件系统报告空闲范围；`-v` 显示结果。输出 0 B 或不支持时不要继续猜测，先确认 WSL 版本和挂载支持。

### 第二步：用 DiskPart 压缩

在**管理员 PowerShell**中启动 DiskPart：

```text
PS C:\Windows\System32> diskpart
DISKPART> select vdisk file="C:\准确路径\ext4.vhdx"
DISKPART> detail vdisk
DISKPART> attach vdisk readonly
DISKPART> compact vdisk
DISKPART> detach vdisk
DISKPART> exit
```

⚠ 全部未实机验证。关键安全点：

- 路径必须来自 50.2 节查询，不能从网上复制。
- WSL 必须完全关闭。
- `detail vdisk` 显示的文件路径不正确就立刻退出。
- `readonly` 只读附加，降低误写风险。
- BitLocker、NTFS 压缩/加密、稀疏 VHDX 状态和系统版本可能影响 compact。

某些 Windows 版本可用 Hyper-V PowerShell 的 `Optimize-VHD -Mode Full`，但该 cmdlet 不一定安装。本教程采用系统自带 DiskPart 路径，不要求安装 Hyper-V 管理工具。

### 第三步：验证

```powershell
PS C:\Users\zhang> $after = (Get-Item -LiteralPath $vhd).Length
PS C:\Users\zhang> [pscustomobject]@{
>>   BeforeGiB = [math]::Round($before / 1GB, 2)
>>   AfterGiB  = [math]::Round($after / 1GB, 2)
>> }
PS C:\Users\zhang> wsl -d Ubuntu-26.04 -- sh -c 'df -h /; touch ~/ch50-check && rm ~/ch50-check'
```

**看到什么算做对**：VHDX 长度不增加，若有足够可回收空间则明显减小；Ubuntu 正常启动，根文件系统可读写。小幅删除后压缩几乎不变也可能正常。

![压缩只减Windows物理占用，不改变Linux看到的文件系统上限](images/ch50-04-压缩前后.png)

*图 50-4　虚拟容量保持不变，Windows 文件可变小*

---

## 50.8 该选哪种操作

| 目标 | 操作 | 不会自动做到什么 |
|---|---|---|
| Linux 根文件系统快满 | `wsl --manage ... --resize` | 不会增加 Windows 物理磁盘空间 |
| C 盘紧张，D 盘空间足 | `wsl --manage ... --move` | 不会清理 Ubuntu 中的无用文件 |
| 已删除大量 Linux 数据，要还给 Windows | `fstrim` + VHDX compact | 不会缩小 ext4 虚拟上限 |
| 做可恢复副本 | `wsl --export` | 不是持续同步备份 |

![根据Linux是否满、Windows卷是否满和是否删除过大量数据选择操作](images/ch50-05-选择操作.png)

*图 50-5　先判断哪一层缺空间*

任何维护后都验证三件事：发行版能启动、`df -h /` 合理、重要文件存在。备份不要立刻删除，至少保留到使用一段时间确认无误。

---

## ⚠ 常见问题

### 问题 1：Linux 删除了 50 GB，C 盘空间没有增加

**现象**：`df` 的 Avail 增加，但 Windows 的 `ext4.vhdx` 大小几乎不变。

**原因**：ext4 只把块标为空闲，动态 VHDX 不会因普通删除自动截短。

**处理步骤**：

1. 用 `df -h /` 确认 Linux 空间已释放。
2. 退出会访问 WSL 的程序。
3. 执行 `fstrim -av`，再 `wsl --shutdown`。
4. 备份后按 50.7 节只读附加并 compact。
5. 比较前后 Length 并启动验证。

**怎样算处理好**：Ubuntu 正常读写；有可回收区域时 Windows 文件明显减小。

**怎样预防**：把 VHDX 维护纳入容量计划，不承诺每次 `rm` 都立即归还 Windows 空间。

### 问题 2：resize 提示新大小无效

**现象**：`wsl --manage ... --resize 2.5TB` 或较小值失败。

**原因**：当前命令只接受整数单位，且扩容新值必须大于当前容量。

**处理步骤**：

1. 用 `wsl --version` 确认 WSL 不低于 2.5。
2. 用 `df -h /` 确认当前容量。
3. 改用整数，如 `2500GB`，并确保大于当前值。
4. 确认 Windows 目标卷有增长空间后重试。

**怎样算处理好**：命令完成，`df -h /` 显示新的更大容量。

**怎样预防**：扩容前记录当前值，并使用本机 `wsl --help` 支持的单位。

### 问题 3：移动后发行版启动失败

**现象**：`--move` 报访问拒绝、共享冲突，或移动后无法启动。

**原因**：WSL/Docker 仍占用 VHDX、目标目录权限或文件系统不合适、空间不足，或移动中断。

**处理步骤**：

1. 停止继续手工搬文件，保留导出备份。
2. 退出 Docker Desktop，执行 `wsl --shutdown`。
3. 检查目标卷空闲空间、NTFS 状态和错误信息。
4. 查询注册 BasePath，确认 WSL 当前登记位置。
5. 无法恢复时按第 6 章从已验证备份导入新发行版。

**怎样算处理好**：发行版能启动，注册路径和实际位置一致，文件完整。

**怎样预防**：先导出备份，使用专用空目录，移动期间不启动任何 WSL 程序。

### 问题 4：compact 报 VHD 正在使用

**现象**：DiskPart 提示文件被其他进程占用或 sharing violation。

**原因**：仍有 WSL 发行版、Docker Desktop、文件窗口或安全软件占用 VHDX。

**处理步骤**：

1. 退出所有 WSL 终端和 Docker Desktop。
2. 执行 `wsl --shutdown`，用 `wsl -l -v` 确认停止。
3. 关闭指向 `\\wsl.localhost` 的窗口。
4. 重新确认 VHDX 路径后再试；不要强制结束未知系统进程。

**怎样算处理好**：VHD 能只读附加、compact、分离，之后发行版正常启动。

**怎样预防**：把完整关闭和状态复查写进维护清单。

### 问题 5：手动移动 ext4.vhdx 后 WSL 找不到发行版

**现象**：文件确实在 D 盘，但 WSL 报找不到磁盘或无法挂载。

**原因**：WSL 注册信息仍指向旧 BasePath，手动移动破坏了路径关系。

**处理步骤**：

1. 不要继续改注册表或来回移动唯一副本。
2. 保留当前 VHDX 的只读备份。
3. 若有导出 tar，按第 6 章导入到新位置。
4. 若只有完好的 ext4 VHDX，评估 `wsl --import-in-place` 到新名称；先查本机帮助并保留原件。

**怎样算处理好**：恢复出的发行版能启动且重要文件完整，旧副本仍保留到验收完成。

**怎样预防**：迁移使用 `--move` 或导出/导入，绝不在 WSL 运行时拖动 VHDX。

---

## 🎯 动手练习

### 练习 1：只读盘点，不修改磁盘

1. 用 `wsl -l -v` 找到准确发行版名称和版本。
2. 按注册信息查询它的 BasePath 和 `ext4.vhdx`。
3. 记录 VHDX 的 Windows Length。
4. 用 `wsl -d Ubuntu-26.04 -- df -h /` 记录 Linux Size、Used、Avail。
5. 用自己的话解释两个 Size 为什么不相等。

**验收标准**：目标是 WSL 2；路径存在且只匹配一个发行版；记录同时包含 Windows 文件长度和 Linux 文件系统容量；没有移动、压缩或删除文件。

### 练习 2：为一次迁移写操作清单

假设要把 `Ubuntu-26.04` 移到 `D:\WSL\Ubuntu-26.04`，写出备份、检查空间、关闭、移动、启动验证和保留备份的命令顺序。只写清单，不实际执行 `--move`。

**验收标准**：清单包含异盘导出备份、`wsl --shutdown`、本机帮助核对、目标空目录、移动后 `df` 和测试文件验证；没有手工拖动 `ext4.vhdx`，没有 `wsl --unregister`。

卡住了看文末参考答案。

---

## 📌 一句话总结

WSL 2 的 ext4.vhdx 是动态虚拟磁盘：`df` 的 Linux 容量、VHDX 虚拟上限和 Windows 实际占用是三件事；扩容用受支持的 `wsl --manage --resize`，迁移用 `--move`，回收 Windows 空间要先删除、trim、关闭 WSL 再 compact，所有维护都先异盘备份并验证路径。

## 参考资料

- [Microsoft Learn: How to manage WSL disk space](https://learn.microsoft.com/en-us/windows/wsl/disk-space)
- [Microsoft Learn: Basic commands for WSL](https://learn.microsoft.com/en-us/windows/wsl/basic-commands)
- [Microsoft Learn: Export and import WSL distributions](https://learn.microsoft.com/en-us/windows/wsl/basic-commands#export-a-distribution)
- [Microsoft Learn: compact vdisk](https://learn.microsoft.com/en-us/windows-server/administration/windows-commands/compact-vdisk)

## 下一章

第 51 章回到安全的 Linux 隔离练习：用 `fallocate` 创建镜像文件，再用 `losetup` 把它变成 loop 块设备，完整观察“普通文件变成虚拟硬盘”的过程。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->







































## 参考答案

> 本章答案中的 Windows/真实 WSL 命令均 ⚠ 未实机验证，只做只读盘点或清单。路径和数字以你的机器为准。

### 练习 1

```powershell
$distro = 'Ubuntu-26.04'
wsl -l -v
$base = Get-ChildItem HKCU:\Software\Microsoft\Windows\CurrentVersion\Lxss |
  Where-Object { $_.GetValue('DistributionName') -eq $distro } |
  ForEach-Object { $_.GetValue('BasePath') }
$vhd = Join-Path $base 'ext4.vhdx'
Get-Item -LiteralPath $vhd | Select-Object FullName,Length
wsl -d $distro -- df -h /
```

VHDX Length 是 Windows 文件当前占用，Linux Size 是 ext4 可增长的逻辑范围。动态磁盘只按实际写入增长，所以两者通常不同。

### 练习 2

```powershell
$distro = 'Ubuntu-26.04'
wsl --help                       # 确认 --manage 和 --move
wsl --export $distro E:\Backup\Ubuntu-26.04-before-move.tar
Get-Item E:\Backup\Ubuntu-26.04-before-move.tar
Get-Volume -DriveLetter D
New-Item -ItemType Directory D:\WSL -Force
wsl --shutdown
wsl --manage $distro --move D:\WSL\Ubuntu-26.04
wsl -l -v
wsl -d $distro -- sh -c 'df -h /; touch ~/move-check && rm ~/move-check; test -f /etc/os-release && echo OK'
```

移动后重新查询 BasePath。备份至少保留到发行版使用一段时间且重要文件验收完成。
