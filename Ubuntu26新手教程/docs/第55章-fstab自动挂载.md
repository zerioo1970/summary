# 第 55 章 自动挂载：fstab 每一列、UUID、nofail 和 mount -a

> 所属部分：第九部分 磁盘管理　·　预计用时：75 分钟（阅读 40 分钟 + 动手 35 分钟）

## 这一章学什么

手工 `mount` 建立的关系在重启后通常消失。`/etc/fstab` 描述系统启动或执行 `mount -a` 时应建立的挂载。fstab 写错可能让系统进入紧急模式，也可能把数据写进未挂载的普通目录，因此必须先备份、使用稳定 UUID、逐列检查并在重启前测试。

这一章讲：

- fstab 六列分别表示什么，空格怎样转义。
- 为什么持久配置优先用文件系统 UUID，不用易变的 `/dev/sdX`。
- `defaults`、`nofail` 和 systemd 超时选项的用途与代价。
- 安全编辑流程：确认设备 → 备份 → 添加一行 → `findmnt --verify` → `mount -a` → 读写验证。
- WSL 中 fstab 的边界：它能挂载已存在的设备，不能替 Windows 自动附加一个 VHDX。

学完后，你能为已经验证过的练习文件系统写出正确 fstab 行，并在不重启的情况下发现大多数错误。

## 开始之前

- 已完成第 54 章，有一个明确的练习 ext4 分区、UUID 和空挂载点。不要把未知真实设备加入 fstab。
- `/etc/fstab` 是系统级配置。编辑前必须备份；本章先用 `/tmp/ch55.fstab` 做无风险语法实测，再讲真实配置步骤。
- loop 映射和 `wsl --mount --vhd --bare` 附加通常不会仅靠 fstab 在 Windows 重启后自动重建。测试 fstab 前，目标块设备必须已经存在。

> 实测说明：在 Ubuntu 26.04.1 官方 WSL 根文件系统中，使用 util-linux 2.41.3 对临时 ext4 镜像和独立 `/tmp/ch55.fstab` 实测 `findmnt --verify --tab-file` 与 `mount --fake --all`，未修改系统 fstab。写作容器没有 loop/挂载权限，真实 `mount -a`、重启自动挂载和 WSL 启动处理均 ⚠ 未实机验证。

---

## 55.1 fstab 是声明，不是操作日志

`fstab` 是 file systems table，路径为 `/etc/fstab`。每一行声明“哪个文件系统，以什么类型和选项，挂到哪个目录”。系统启动和 `mount -a` 读取它。

![fstab把文件系统身份、挂载点、类型、选项、dump和fsck顺序写成一行声明](images/ch55-01-六列.png)

*图 55-1　一行有六列，按空白字符分隔*

示例：

```fstab
UUID=63a9976e-1c7d-4f00-8998-8ec59590b178 /mnt/ch55-data ext4 defaults,nofail 0 2
```

它不是“上一次 mount 命令的记录”。当前挂载表来自内核，可用 `findmnt` 查看；fstab 是期望配置。两者可能暂时不同。

空行和以 `#` 开头的行会被忽略：

```fstab
# 第 55 章练习数据卷
UUID=... /mnt/ch55-data ext4 defaults,nofail 0 2
```

不要把行尾注释紧贴选项，也不要把 UUID 引号当成必需部分。保持一项一行最清楚。

---

## 55.2 六列逐列解释

| 列 | 本章值 | 含义 |
|---|---|---|
| 1 来源 | `UUID=...` | 要挂载的文件系统身份 |
| 2 挂载点 | `/mnt/ch55-data` | 已存在的目录 |
| 3 类型 | `ext4` | 文件系统驱动类型 |
| 4 选项 | `defaults,nofail` | 逗号分隔，不加空格 |
| 5 dump | `0` | 是否供旧式 dump 备份选择，通常 0 |
| 6 fsck pass | `2` | 启动检查顺序；根通常 1，其他 ext 文件系统 2，禁用为 0 |

### 第一列：来源

可写设备路径、UUID、LABEL 等：

```fstab
/dev/sdb1 /mnt/data ext4 defaults 0 2
UUID=... /mnt/data ext4 defaults 0 2
LABEL=DATA /mnt/data ext4 defaults 0 2
```

持久配置优先 UUID。LABEL 可能重复，`/dev/sdb1` 可能因发现顺序改变。

### 第二列：挂载点

目录必须事先存在。若路径含空格，fstab 不能简单加 shell 引号，要把空格写成 `\040`：

```fstab
UUID=... /mnt/My\040Data ext4 defaults,nofail 0 2
```

反斜杠本身和 tab 也有相应八进制转义。新手最好使用不含空格的挂载点。

### 第三列：类型

写实际类型，如 `ext4`、`xfs`、`vfat`。也可以写 `auto` 探测，但明确类型更容易发现设备接错或签名异常。

### 第四列：选项

多个选项用逗号连接，中间不能有空格。`defaults` 是一组常用默认行为的简写；实际生效项以 `findmnt -o OPTIONS` 为准。

### 第五、六列

- 第五列现代系统常写 `0`。
- 根文件系统常用 pass `1`。
- 其他希望启动检查的 ext4 常写 `2`。
- XFS 通常写 `0`，它不通过传统启动 `fsck.xfs` 做同样的检查。

不要机械复制最后的数字，要结合文件系统和系统策略。

---

## 55.3 用 UUID 避免设备名变化

### 取得准确 UUID

```bash
part=/dev/loop7p1
sudo blkid "$part"
uuid=$(sudo blkid -s UUID -o value "$part")
printf 'UUID=%s\n' "$uuid"
test -n "$uuid"
```

⚠ loop 设备名未实机验证。必须从第 54 章已确认的练习分区获取，不能复制正文 UUID。

再反向核对：

```bash
lsblk -f "$part"
sudo blkid -U "$uuid"
```

`blkid -U` 按 UUID 查设备，预期返回当前练习分区。若返回空或不同目标，停止。

![设备名可能从sdb1变为sdc1，但文件系统UUID保持不变，fstab仍能找到同一卷](images/ch55-02-UUID稳定.png)

*图 55-2　UUID 属于文件系统，不依赖当前设备字母*

### UUID 也不是永远不变

重新运行 mkfs 会生成新 UUID；克隆块级镜像可能复制出相同 UUID。格式化或克隆后要重新检查，重复 UUID 会让自动挂载目标不确定。

```bash
sudo blkid | grep -F "$uuid"
```

预期只出现一个文件系统。生产环境更适合使用 `lsblk -o NAME,UUID` 系统检查重复项。

---

## 55.4 defaults 与 nofail

### defaults

`defaults` 通常包含 `rw,suid,dev,exec,auto,nouser,async` 这类默认语义，但内核和文件系统还会添加 `relatime` 等实际选项。不要把它理解为“所有系统完全相同的一串文字”。挂载后用：

```bash
findmnt /mnt/ch55-data -o TARGET,SOURCE,FSTYPE,OPTIONS
```

### nofail

`nofail` 告诉启动流程：这个非关键文件系统缺失时，不应把启动视为失败。适合可选数据盘、移动盘或 WSL 中可能尚未附加的练习 VHDX。

![nofail让缺少可选盘时系统继续启动，但应用仍必须确认挂载点真的已挂载](images/ch55-03-nofail取舍.png)

*图 55-3　nofail 改变启动失败策略，不保证设备存在*

它有重要代价：若设备没挂上，挂载点只是根文件系统中的普通目录。程序仍向 `/mnt/ch55-data` 写入时，数据会落到根文件系统，可能把根盘写满。

因此关键应用启动前应检查：

```bash
mountpoint -q /mnt/ch55-data || {
    echo '数据卷未挂载，拒绝启动' >&2
    exit 1
}
```

`nofail` 不是“忽略所有错误”。它只避免可选挂载阻塞启动，运维仍要监控挂载状态。

### 限制等待时间

systemd 系统可加：

```fstab
UUID=... /mnt/ch55-data ext4 defaults,nofail,x-systemd.device-timeout=5s 0 2
```

`x-systemd.device-timeout=5s` 限制等待设备出现的时间。它是 systemd 的 fstab 扩展，不是 ext4 挂载选项。时间太短可能让启动较慢的设备偶发漏挂；先理解设备行为再设置。

---

## 55.5 先在临时 fstab 上验证语法

本节实测不修改 `/etc/fstab`，也不真正挂载。

### 创建临时 ext4 镜像和挂载点

```bash
root@ZHANG-PC:~# mkdir -p /mnt/ch55-data
root@ZHANG-PC:~# fallocate -l 64M /tmp/ch55-ext4.img
root@ZHANG-PC:~# mkfs.ext4 -q -F -L CH55_DATA /tmp/ch55-ext4.img
root@ZHANG-PC:~# cat > /tmp/ch55.fstab <<'EOF'
/tmp/ch55-ext4.img /mnt/ch55-data ext4 loop,nofail 0 2
EOF
```

这里用普通文件路径和 `loop` 选项只是语法测试，不是最终持久配置。

### findmnt 验证

```bash
root@ZHANG-PC:~# findmnt --verify --verbose --tab-file /tmp/ch55.fstab

0 parse errors, 0 errors, 1 warning
/mnt/ch55-data
   [ ] target exists
   [ ] userspace options: loop,nofail
   [W] non-bind mount source /tmp/ch55-ext4.img is a directory or regular file
   [ ] FS type is ext4
```

警告是预期的：来源是普通文件。最终配置使用块设备 UUID，不应有这个警告。

- `--verify` 检查表的可解析性、来源、目标和类型。
- `--verbose` 显示每项检查。
- `--tab-file` 指定临时文件，不读系统 fstab。

### fake mount 验证解析路径

```bash
root@ZHANG-PC:~# mount --fake --all --verbose --fstab /tmp/ch55.fstab
/mnt/ch55-data           : successfully mounted
```

`--fake` 不执行 mount 系统调用，只模拟并更新工具内部流程；它不能证明内核真的能挂载。`--all` 处理表中所有适用项，`--fstab` 指定测试文件。

**看到什么算做对**：0 parse errors、0 errors；fake mount 识别到 `/mnt/ch55-data`。普通文件来源警告已理解。

清理：

```bash
rm -- /tmp/ch55.fstab /tmp/ch55-ext4.img
rmdir /mnt/ch55-data
```

---

## 55.6 安全编辑 /etc/fstab

真实配置只针对第 54 章练习分区，并且设备当前已存在。

### 第一步：记录现状和备份

```bash
sudo cp -a /etc/fstab "/etc/fstab.bak.$(date +%Y%m%d-%H%M%S)"
ls -l /etc/fstab /etc/fstab.bak.*
sudo cat /etc/fstab
```

`cp -a` 保留权限和时间等属性。备份名带时间，避免覆盖上次备份。

### 第二步：创建空挂载点

```bash
sudo mkdir -p /mnt/ch55-data
sudo ls -la /mnt/ch55-data
```

若目录有文件，停止并换空目录。

### 第三步：生成一行但先不写系统文件

```bash
uuid=$(sudo blkid -s UUID -o value "$part")
printf 'UUID=%s /mnt/ch55-data ext4 defaults,nofail 0 2\n' "$uuid" |
  tee /tmp/ch55-new-line
cat /tmp/ch55-new-line
```

确认 UUID 非空、没有换行或空格，挂载点和类型准确。

### 第四步：编辑并检查差异

```bash
sudo nano /etc/fstab
sudo diff -u /etc/fstab.bak.实际时间 /etc/fstab
```

只添加注释和一行，不改现有根文件系统条目。不要直接用 `echo >>` 重复追加；多次练习会产生重复挂载项。

![fstab安全修改从备份开始，以mount-a和读写验证结束，重启永远放最后](images/ch55-04-编辑流程.png)

*图 55-4　没有测试通过就不重启*

---

## 55.7 用 findmnt --verify 和 mount -a 测试

### 先做静态验证

```bash
sudo findmnt --verify --verbose
```

目标是 `0 parse errors, 0 errors`。警告要逐条理解，不能只看退出码。若出现 duplicate target、unreachable source、bad option，先恢复或修正，不继续。

### 让 systemd 重新读取生成器配置

Ubuntu 26.04 使用 systemd 时，fstab 变更后运行：

```bash
sudo systemctl daemon-reload
```

WSL 必须已启用 systemd。若当前不是 systemd 环境，这一步会失败；`mount -a` 仍直接读取 fstab，但启动行为需在实际 WSL 中验证。

### 真正测试所有尚未挂载项

```bash
sudo mount -av
```

- `-a` 挂载 fstab 中所有适用且当前未挂载的条目。
- `-v` 显示详细结果。
- 已有 `noauto` 的条目会跳过。

⚠ 真实执行未实机验证。

立即验证：

```bash
findmnt /mnt/ch55-data -o TARGET,SOURCE,FSTYPE,OPTIONS
mountpoint /mnt/ch55-data
printf 'fstab test\n' | sudo tee /mnt/ch55-data/ch55-check.txt
sudo cat /mnt/ch55-data/ch55-check.txt
df -hT /mnt/ch55-data
```

**看到什么算做对**：SOURCE 对应正确 UUID 的练习分区，FSTYPE ext4，mountpoint 报“is a mountpoint”，测试文件能读回。

### mount -a 做不到什么

- 它不会验证重启时设备一定会及时出现。
- 它不会自动附加已从 WSL 分离的 VHDX。
- 它不会卸载已挂载但从 fstab 删除的条目。
- 它不一定重新应用已挂载条目的所有新选项；需要明确 remount 或先卸载再 mount。

所以 `mount -a` 是重启前的必要检查，不是完整替代重启验证。

---

## 55.8 WSL 对 fstab 的处理边界

WSL 的 `/etc/wsl.conf` 可控制是否处理 fstab：

```ini
[automount]
mountFsTab=true
```

默认通常会处理。修改 `/etc/wsl.conf` 后需要从 PowerShell `wsl --shutdown` 再启动，⚠ 未实机验证。

关键区别：

1. fstab 能挂载 Linux 内核已经看到的设备。
2. `wsl --mount --vhd --bare` 是 Windows 侧附加 VHDX 的动作。
3. 如果 Windows 没有先附加额外 VHDX，fstab 的 UUID 来源不存在。
4. `nofail` 会让 WSL 继续启动，但数据卷仍未挂载。

![Windows先附加VHDX，Linux才有块设备，fstab随后按UUID挂载文件系统](images/ch55-05-WSL启动边界.png)

*图 55-5　fstab 不能代替 Windows 侧的设备附加*

第 51 章的 loop 也类似：重启后 loop 映射消失，fstab 只有 UUID 仍找不到设备。生产自动化要用受控的 systemd unit 先建立 loop/附加流程，再让挂载依赖它；本章不把临时练习镜像配置成永久启动服务。

---

## 55.9 错误时怎样恢复

### mount -a 报错但系统还没重启

这是最好处理的时机：

1. 不重启。
2. 记录完整报错。
3. `sudo findmnt --verify --verbose` 定位行。
4. 修正或从时间戳备份恢复：

```bash
sudo cp -a /etc/fstab.bak.实际时间 /etc/fstab
sudo findmnt --verify --verbose
```

恢复前先 `diff`，避免覆盖别人的后续修改。

### 启动进入 emergency mode

在真实 Ubuntu 服务器，可从紧急 shell 修复 fstab；WSL 可用 `wsl -d Ubuntu-26.04 -u root` 尝试进入。先把错误行注释掉或恢复备份，再验证。⚠ 未实机验证。

不要为了启动成功删除整个 fstab；根、swap 或其他必要配置可能也在里面。

### nofail 后静默未挂载

服务把数据写进普通目录是更隐蔽的故障。每次启动后可检查：

```bash
findmnt --mountpoint /mnt/ch55-data
systemctl status mnt-ch55\x2ddata.mount --no-pager
```

systemd 会把路径转义成 unit 名；实际名称可用 `systemd-escape -p --suffix=mount /mnt/ch55-data` 生成。

---

## 55.10 完整清理练习配置

先确保没有重要数据，再按顺序：

```bash
# 1. 卸载
cd ~
sudo umount /mnt/ch55-data

# 2. 从 /etc/fstab 只删除本章那一行
sudo nano /etc/fstab
sudo findmnt --verify --verbose
sudo systemctl daemon-reload
sudo mount -av

# 3. 确认不再由 fstab 挂载
findmnt /mnt/ch55-data; echo $?

# 4. 清理上层设备
sudo losetup -d "$loopdev"   # 若使用 loop
sudo rmdir /mnt/ch55-data
rm -- /tmp/ch54-practice.img
```

⚠ 挂载和 loop 步骤未实机验证。若使用第 52 章 VHDX，最后在管理员 PowerShell 用准确路径 `wsl --unmount`，不要运行 losetup。

备份 fstab 可在确认系统长期正常后按组织保留策略处理，不必在练习结束时立即删除。

---

## ⚠ 常见问题

### 问题 1：fstab 写了 /dev/sdb1，重启后挂错盘

**现象**：设备字母变化，目标未挂载或挂载了另一块盘。

**原因**：`/dev/sdX` 取决于设备发现顺序，不是持久身份。

**处理步骤**：

1. 停止向可疑挂载点写入。
2. 用 `lsblk -f` 和 `blkid` 按 UUID、标签、容量识别正确卷。
3. 把 fstab 第一列改为准确 `UUID=...`。
4. `findmnt --verify`、`mount -a` 和读回文件后再重启。

**怎样算处理好**：SOURCE 是正确 UUID，重接设备后仍挂到预期目录。

**怎样预防**：永久挂载默认使用 UUID，设备更换或格式化后重新登记。

### 问题 2：mount -a 提示 special device does not exist

**现象**：fstab 语法看似正确，但来源不存在。

**原因**：UUID 抄错、设备未附加、文件系统被重新格式化，或 loop 映射尚未建立。

**处理步骤**：

1. `blkid` 和 `lsblk -f` 查当前设备。
2. 对 VHDX 先确认 Windows 已 `wsl --mount --vhd --bare`。
3. 对 loop 先建立映射并扫描分区。
4. UUID 变化时更新 fstab，再验证。

**怎样算处理好**：`blkid -U UUID` 返回唯一设备，mount -a 成功。

**怎样预防**：记录“附加设备”和“fstab 挂载”是两个阶段，不把 nofail 当作设备自动出现。

### 问题 3：加了 nofail，服务仍写错位置

**现象**：系统正常启动，但数据出现在根文件系统的 `/mnt/ch55-data` 普通目录。

**原因**：nofail 允许缺盘继续启动，应用没有检查挂载状态。

**处理步骤**：

1. 停止应用，避免继续写错盘。
2. 区分普通目录中的误写数据和真实卷数据。
3. 恢复设备并挂载，谨慎迁移误写数据。
4. 给应用启动条件增加 `mountpoint -q` 或 systemd 挂载依赖。

**怎样算处理好**：数据位于目标文件系统，应用在未挂载时拒绝启动。

**怎样预防**：可用性用 nofail，数据正确性用显式挂载检查，两者缺一不可。

### 问题 4：fstab 路径有空格，mount -a 报字段太多

**现象**：`/mnt/My Data` 被拆成两列。

**原因**：fstab 按空白分列，不按 shell 引号规则解析路径。

**处理步骤**：

1. 不重启，先恢复错误行。
2. 最好改用无空格目录，如 `/mnt/my-data`。
3. 必须保留时把空格写成 `\040`。
4. 运行 findmnt verify 和 mount -a。

**怎样算处理好**：解析为六列，TARGET 是完整预期路径。

**怎样预防**：系统挂载点使用简单、无空格的 ASCII 路径。

### 问题 5：mount -a 没报错，以为重启一定安全

**现象**：当前会话测试成功，Windows 重启后 WSL 中卷却没挂上。

**原因**：测试时 VHDX/loop 已附加；重启后设备创建步骤没有自动执行。

**处理步骤**：

1. 检查 `lsblk`，确认块设备是否存在。
2. VHDX 从 Windows 侧按安全流程附加；loop 由受控服务建立。
3. 再运行 `mount -a`。
4. 评估是否需要可靠自动化；不要把临时练习配置直接用于生产。

**怎样算处理好**：明确设备附加与文件系统挂载的依赖顺序，重启验证符合设计。

**怎样预防**：测试包含完整冷启动路径，不只测试设备已存在时的 mount -a。

---

## 🎯 动手练习

### 练习 1：拆解和验证一行 fstab

解释下面六列，并指出设备缺失时的行为：

```fstab
UUID=aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee /srv/archive ext4 defaults,nofail,x-systemd.device-timeout=5s 0 2
```

再说明为什么不能仅凭 `nofail` 保证归档程序安全。

**验收标准**：六列解释完整；知道 pass 2、nofail 和 device timeout 的含义；指出设备缺失时 `/srv/archive` 可能只是普通目录，应用必须检查 mountpoint。

### 练习 2：安全添加练习卷并测试

对第 54 章练习 ext4：获取 UUID，备份 fstab，添加 `defaults,nofail 0 2` 行，运行 verify、daemon-reload 和 `mount -av`，用 findmnt 和测试文件验收。测试完成后卸载并删除本章 fstab 行，再次验证。

**验收标准**：来源使用实际 UUID，不是 `/dev/loopN`；备份存在；verify 为 0 parse errors/0 errors；findmnt 来源和类型正确；删除配置后 `mount -a` 无本章错误。设备附加或 loop 步骤仍需先完成。

卡住了看文末参考答案。

---

## 📌 一句话总结

fstab 六列声明来源、挂载点、类型、选项、dump 和检查顺序；持久配置用实际 UUID，nofail 只避免可选盘阻塞启动，不能保证数据写对位置；每次修改都先备份，再 verify、daemon-reload、mount -a 和读写验证，最后才考虑重启。

## 参考资料

- [fstab(5) - Linux manual page](https://man7.org/linux/man-pages/man5/fstab.5.html)
- [mount(8) - Linux manual page](https://man7.org/linux/man-pages/man8/mount.8.html)
- [findmnt(8) - Linux manual page](https://man7.org/linux/man-pages/man8/findmnt.8.html)
- [systemd.mount(5) - Linux manual page](https://man7.org/linux/man-pages/man5/systemd.mount.5.html)
- [Microsoft Learn: Advanced settings configuration in WSL](https://learn.microsoft.com/en-us/windows/wsl/wsl-config)

## 下一章

第 56 章学习扩容：先扩大底层磁盘和分区，再用 `resize2fs` 或 `xfs_growfs` 扩大文件系统，理解每一层为什么必须按顺序增长。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->







































## 参考答案

### 练习 1

| 列 | 值 | 解释 |
|---|---|---|
| 1 | `UUID=...` | 文件系统来源 |
| 2 | `/srv/archive` | 挂载点 |
| 3 | `ext4` | 文件系统类型 |
| 4 | 三个逗号分隔选项 | 默认挂载、缺失不阻塞、最多等设备 5 秒 |
| 5 | `0` | 不供 dump 选择 |
| 6 | `2` | 非根 ext 文件系统的检查顺序 |

缺盘时系统可继续启动，但归档程序若不检查，会写入根文件系统中的普通目录。启动前应 `mountpoint -q /srv/archive`，失败就拒绝写入。

### 练习 2

```bash
uuid=$(sudo blkid -s UUID -o value "$part")
test -n "$uuid" || exit 1
sudo cp -a /etc/fstab "/etc/fstab.bak.$(date +%Y%m%d-%H%M%S)"
sudo mkdir -p /mnt/ch55-data
printf 'UUID=%s /mnt/ch55-data ext4 defaults,nofail 0 2\n' "$uuid"
# 人工核对后用 sudo nano /etc/fstab 添加上面一行
sudo findmnt --verify --verbose
sudo systemctl daemon-reload
sudo mount -av
findmnt /mnt/ch55-data -o TARGET,SOURCE,FSTYPE,OPTIONS
printf 'chapter 55\n' | sudo tee /mnt/ch55-data/check.txt
```

清理时先 `cd ~`、`umount`，用 nano 只删除本章那一行，再运行 verify、daemon-reload 和 mount -av。若当前 WSL 没有 systemd，记录 daemon-reload 的限制，不伪造成功输出。
