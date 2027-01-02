# Ubuntu 26.04 新手教程

> **版本基线**
> - 系统：Ubuntu 26.04 LTS（服务器命令行，不讲桌面版）
> - 练习环境：Windows 11 + WSL 2，发行版 `Ubuntu-26.04`
> - Shell：bash（Ubuntu 默认）
> - 写作时的版本：WSL 3.0.5（内核 6.18.58.1），Ubuntu 官方 WSL 安装包 ubuntu-26.04.1-wsl-amd64.wsl（bash 5.3，apt 3.2.0，uutils 0.8.0，sudo-rs 0.2.13）；网络章节实测 iproute2 6.19.0、iputils 20250605、mtr 0.95、BIND 工具 9.20.24、curl 8.18.0、nftables 1.1.6、netplan 1.2；其余软件的版本写到相应章节时实测后填入这里

## 这本教程写给谁

- 会用 Windows 电脑，**从来没用过 Linux** 的人。
- 想从零弄懂 Ubuntu：每个命令**为什么这样设计、能做什么、什么时候用、怎么用、结果怎么看、出了问题怎么处理**。
- 只需要一台装了 Windows 11 的电脑，所有练习都在 WSL 里完成，不需要另外准备服务器或虚拟机。

本书是独立教程，不依赖仓库里的《Ubuntu服务器日常管理教程》和《Ubuntu指令教程》。

## 每章怎么写

| 顺序 | 小节 | 写什么 |
|---|---|---|
| 1 | 这一章学什么 | 学完能做到什么 |
| 2 | 开始之前 | 需要先完成哪一章、准备什么 |
| 3 | 原理 | 它是什么、为什么这样设计，配图说明 |
| 4 | 功能和目的 | 能做什么、什么时候用、什么时候不该用 |
| 5 | 方法 | 有几种做法，各适合什么情况 |
| 6 | 执行步骤 | 步骤编号；每步标明执行位置（`PS C:\Users\zhang>` 或 `zhang@ZHANG-PC:~$`）；完整命令 + 每个参数的作用 + 实测输出 + **看到什么算做对** |
| 7 | ⚠ 常见问题 | 每个问题固定写：现象 → 原因 → 处理步骤 → 怎样算处理好 → 怎样预防 |
| 8 | 🎯 动手练习 | 每题带验收标准 |
| 9 | 📌 一句话总结 | |
| 10 | 下一章 | |
| 11 | 参考答案 | 放在文末，和正文隔开 |

其他约定：

- 类比只用日常生活，不做 Windows 正式对照。
- 输出都是实测结果。WSL 自身的操作（`wsl.exe` 命令、Windows 端 VHDX 等）无法在写作环境实测，标注「⚠ 未实机验证」。
- 文件组织：正文 `docs/第NN章-标题.md`，图片 `docs/images/chNN-序号-中文名.png`，练习文件和脚本 `code/chNN/`。

## 最短路径和完整路径

- **最短路径**：第 1–16、31–35、37–39、41、45、47、48–49、53–55、62–64、66、74 章，共 37 章，约 30 小时。学完能在 Ubuntu 里管理文件、用户、软件、进程和服务，给系统加一块磁盘，并能排查常见的网络问题。
- **完整路径**：80 章 + 3 个附录，约 65 小时，按每天 2 小时约 33 天。

## 进度表

| 部分 | 章 | 状态 |
|---|---|---|
| 一 认识 Linux 和 Ubuntu | 1–3 | ✅ |
| 二 WSL 练习环境 | 4–6 | ✅ |
| 三 Shell 基础 | 7–16 | ✅ |
| 四 Shell 进阶 | 17–24 | ✅ |
| 五 Shell 脚本 | 25–30 | ✅ |
| 六 用户和权限 | 31–33 | ✅ |
| 七 软件管理 | 34–36 | ✅ |
| 八 进程管理和服务 | 37–47 | ✅ |
| 九 磁盘管理 | 48–61 | ✅ |
| 十 网络 | 62–76 | ✅ |
| 十一 定时任务和综合实战 | 77–80 | ✅ |
| 附录 | A–C | ✅ |

状态：✅ 已完成 · 📝 待写 · 当前章加粗

## 目录

### 第一部分 认识 Linux 和 Ubuntu

1. [Linux 是什么：内核、发行版和开源软件](docs/第01章-Linux是什么.md)：三者的关系，怎样看发行版版本和内核版本，怎样判断网上教程适不适用
2. [Ubuntu 26.04 LTS：版本号、支持期和新变化](docs/第02章-Ubuntu2604LTS.md)：版本号怎么读、LTS 和普通版怎么选、免费支持到 2031 年 5 月、软件源四个部分、26.04 改了什么
3. [Linux 的基本设计：一切皆文件、一棵目录树、多用户](docs/第03章-Linux的基本设计.md)：文件类型、文件名规则（大小写、扩展名、隐藏文件）、挂载点和 /mnt/c、属主和 Permission denied

### 第二部分 WSL 练习环境

4. [WSL 的原理和安装：在 Windows 上装好 Ubuntu 26.04](docs/第04章-WSL的原理和安装.md)：WSL 2 轻量虚拟机、微软的内核、ext4.vhdx 虚拟磁盘；安装前检查、`wsl --install Ubuntu-26.04`、装好后确认
5. [第一次进入 Ubuntu：建用户、wsl 常用命令、互相访问文件](docs/第05章-第一次进入Ubuntu.md)：首次设置建用户和密码、`wsl -l -v`/`-d`/`-t`/`--shutdown`/`-u root`、忘记密码怎么办、`\\wsl.localhost` 和 `/mnt/c`
6. [配置和备份练习环境：wsl.conf、导出和导入](docs/第06章-配置和备份练习环境.md)：wsl.conf 和 .wslconfig 的分工、改主机名并让它生效、`wsl --export` 备份、`wsl --import` 两种还原方法

### 第三部分 Shell 基础

7. [终端和 Shell：提示符和命令的格式](docs/第07章-终端和Shell.md)：终端、bash、命令的分工，提示符各部分和 `$`/`#`，命令名 + 选项 + 参数，`>` 和 Ctrl+C
8. [自己查帮助：--help、man、apropos、type](docs/第08章-自己查帮助.md)：`--help` 快查选项、`man` 的结构和按键、章节号、`type` 区分程序/内置命令/别名、`help`、`apropos` 按关键词找命令
9. [提高输入效率：Tab 补全、命令历史、常用快捷键](docs/第09章-提高输入效率.md)：Tab 补全命令/文件/选项/子命令，`history`、`!!`、`!编号`、Ctrl+R，Ctrl+A/E/W/U/K/L/D
10. [目录结构：每个系统目录放什么](docs/第10章-目录结构.md)：FHS 按用途分组、一个软件的文件分到哪里、/usr 和 /usr/local、/etc 和 .d 目录、/var/log 的 README、/tmp 的粘滞位、WSL 里不一样的目录
11. [路径和切换目录：pwd、cd、ls](docs/第11章-路径和切换目录.md)：当前目录、绝对路径和相对路径、`~ . .. cd -`、ls 的 -l -a -h -t -r -F -R -d 和颜色
12. [文件和目录操作：mkdir、touch、cp、mv、rm、ln](docs/第12章-文件和目录操作.md)：`mkdir -p`、`touch`、cp/mv 的目标规则和悄悄覆盖、`-i`、rm 没有回收站、rmdir、软链接和断链接
13. [查看文件内容：cat、less、head、tail](docs/第13章-查看文件内容.md)：怎样选命令、`cat -n/-A`、less 的按键和查找、head/tail 的 +N/-N 和取中间几行、`tail -f` 与 `tail -F`
14. [编辑文件：nano 为主，vim 会保存退出](docs/第14章-编辑文件.md)：nano 界面和按键、保存退出的提示、unwritable 和 sudo nano、改配置四步；vim 的三种模式、:wq 和 :q!、E37
15. [通配符和引号：一次匹配多个文件，保护空格和特殊符号](docs/第15章-通配符和引号.md)：`* ? [ ]` 由 bash 展开、没匹配到时原样保留、先 echo 再 rm；双引号、单引号、反斜杠的区别，带空格的文件名
16. [重定向和管道：>、>>、2>、|、tee](docs/第16章-重定向和管道.md)：0/1/2 三个数据流、> 先清空、>> 追加、`> 文件 2>&1` 的顺序、`cat f > f` 清空自己、noclobber、管道组合、tee 和 `sudo tee -a`

### 第四部分 Shell 进阶

17. [Shell 怎样处理一行命令：展开的顺序](docs/第17章-Shell怎样处理一行命令.md)：七个步骤、大括号展开、`$()` 和 `$(( ))`、变量为什么加双引号、`bash -xc` 看展开结果、`{1..$x}` 为什么不行
18. [退出码和命令组合：$?、&&、||、;](docs/第18章-退出码和命令组合.md)：0 才是成功、常见退出码、grep 的 0/1/2、&& || ; 的区别和 `A && B || C` 陷阱、PIPESTATUS、( ) 和 { }
19. [变量和环境变量：export 和 PATH](docs/第19章-变量和环境变量.md)：定义和取值、`${}`、普通变量和环境变量、`export`、PATH 怎样找命令、`type`/`which`、把 `~/bin` 加进 PATH、常用环境变量
20. [别名和配置文件：alias、.bashrc 和 .profile](docs/第20章-别名和配置文件.md)：`alias`/`unalias`、登录 Shell 读配置文件的顺序、`~/.bash_aliases`、`source`、PS1、noclobber、EDITOR、从 `/etc/skel` 恢复
21. [文本处理（一）：sort、uniq、cut、wc、tr](docs/第21章-文本处理一.md)：行和列、`wc -l`、`sort -n -k -t -o`、先 sort 再 uniq、`uniq -c` 统计最多的内容、`cut -d -f`、`tr` 换行和删回车
22. [文本处理（二）：sed 和 awk 入门](docs/第22章-文本处理二.md)：sed 的 `s/旧/新/g`、换分隔符、`-i.bak` 和 diff、`/条件/d` 和 `-n p`、去掉回车符；awk 的 `条件 {动作}`、`$1 NR NF -F`、求和与平均、单引号
23. [查找：grep、find 和 xargs](docs/第23章-查找.md)：grep 的 `-i -v -n -c -w -r -l -A -B -q`、正则表达式 `^ $ . \. [ ] -E -F`、find 的 `-name -type -size -mtime -delete`、`-exec {} +`、`-print0 | xargs -0`
24. [前台和后台：&、jobs、fg、bg、Ctrl+Z、nohup](docs/第24章-前台和后台.md)：作业和作业号、后台输出重定向、Ctrl+Z 暂停和 `bg`/`fg`、`kill %N`、挂断信号、`nohup … > x.log 2>&1 &`、`disown`、什么时候改用服务

### 第五部分 Shell 脚本

25. [第一个脚本：#!/bin/bash、执行权限和三种运行方式](docs/第25章-第一个脚本.md)：脚本和注释、`bash -n`、shebang 和 `/bin/sh` 是 dash、`chmod +x` 和 126、`./` 和 `~/bin`、bash / ./ / source 的区别、sysinfo.sh、Windows 回车符
26. [参数和输入：$1、$@、$#、read](docs/第26章-参数和输入.md)：位置参数和 `${10}`、`"$@"` 和 `$*` 的区别、`shift`、`${1:-默认值}` 和 `${1:?用法}`、`read -p -s -r -t`、管道接 read 的坑、mkbak.sh
27. [条件判断：if、[ ]、[[ ]] 和 case](docs/第27章-条件判断.md)：if 判断的是退出码、`[` 是一个命令、文件/文字/整数条件、四个经典错误、`[[ ]]` 的通配符和正则、`(( ))` 比较数字、case 和 `*)`、diskcheck.sh
28. [循环：for、while 和逐行读文件](docs/第28章-循环.md)：for 的列表从哪来、`for (( ))`、`$(ls)` 和 `{1..$n}` 的坑、没匹配到时跳过、break 和 continue、while 等待和菜单、`while IFS=, read -r … done < 文件`、管道接 while 丢变量、`${f%.jpeg}` 批量改名
29. [函数和返回值：把一段命令起个名字，以及数组](docs/第29章-函数和返回值.md)：定义和调用、先定义后调用、函数的 `$1` 和 `"$@"`、`return` 交回成功失败、`echo` 加 `$( )` 交回内容、`local`、数组 `a=(…)` 和 `"${a[@]}"`、`mapfile`、inspect.sh
30. [调试和安全写法：set -x、set -euo pipefail 和日志清理脚本](docs/第30章-调试和安全写法.md)：`bash -x` 和 `PS4` 行号、shellcheck、`set -e` / `-u` / `-o pipefail` 各挡住什么、set -e 不管的地方和 grep 陷阱、删除类脚本的原则、cleanlogs.sh（预览、`--yes`、拒绝系统目录）

### 第六部分 用户和权限

31. [用户和组：root、/etc/passwd、adduser 和 usermod](docs/第31章-用户和组.md)：UID 和三类用户、`id`、`/etc/passwd` 七列、主组和附加组、`/etc/shadow`、`adduser`、`passwd`、`usermod -aG`（漏了 a 的后果）、`gpasswd -d`、`deluser`/`userdel -r`
32. [文件权限：rwx、chmod、chown 和 umask](docs/第32章-文件权限.md)：10 个字符的含义、检查顺序、rwx 对文件和对目录、`chmod` 字母和数字写法、`-R` 用大写 X、`sudo chown`、umask、lisi 实测、粘滞位 t 和 setuid 位 s、不要用 777
33. [sudo 的原理：sudo-rs、sudoers 和 sudo 组](docs/第33章-sudo的原理.md)：sudo 的工作过程、为什么输自己的密码、15 分钟和 `sudo -k`、`sudo !!`、`/etc/sudoers` 每一行、sudo-rs 0.2.13 和传统 sudo、visudo 和 `/etc/sudoers.d/`、`sudo echo >` 为什么不行、`sudo tee`

### 第七部分 软件管理

34. [软件包和软件源的原理：deb 包、依赖、apt 和仓库](docs/第34章-软件包和软件源的原理.md)：`apt download` 和 `dpkg-deb -I/-c`、依赖和 `apt install -s`、`ubuntu.sources` 每一项、`apt update` 只更新索引、dpkg 和 apt 的分工、`dpkg -l/-L/-S/-s`、dpkg 缺依赖和 `--fix-broken`
35. [用 apt 管理软件：安装、删除、升级、查询](docs/第35章-用apt管理软件.md)：`apt search --names-only`、`apt show`、`apt list`，看懂 install 的清单和 `Continue?`，remove / autoremove / purge 和 rc 状态，update / upgrade / full-upgrade，配置文件冲突（D、N、Y 和 .dpkg-dist），hold、history.log、Ubuntu Pro
36. [换国内镜像源：deb822 格式、第三方软件源和 snap](docs/第36章-换国内镜像源.md)：镜像源为什么可靠、测速、备份后只替换两处 URIs、diff 和 `apt-cache policy` 验证、不要改 sources.list、`does not have a Release file`、Docker 源和 `/etc/apt/keyrings`、`apt-key` 已删除、`NO_PUBKEY`、snap

### 第八部分 进程管理和服务

37. [进程是什么：程序和进程、PID、PPID 和进程树](docs/第37章-进程是什么.md)：程序和进程的区别、`ps` 和 `ps -f`、`$$` 和 `$PPID`、fork 和 exec（为什么变量只往下传）、`pstree -p`、PID 1 是 systemd、`/proc/PID/`、PID 会被重复使用
38. [查看进程：ps aux、ps -ef、自选列、排序和 pgrep](docs/第38章-查看进程.md)：`ps aux` 每一列（%CPU、%MEM、VSZ、RSS、STAT、TIME）、`ps -ef` 的 PPID、`-o` 和 `--sort=-%mem`、`etime`、`ps | grep` 找到自己、`pgrep -a/-f/-x/-u/-c`、`kill $(pgrep …)`
39. [实时监控：top 的每一行和 htop](docs/第39章-实时监控top和htop.md)：top 屏幕的两部分、load average 和 `nproc`、CPU 行 us/sy/id/wa/st、内存看 avail Mem、VIRT/RES/SHR、按键 P M 1 c k q、`top -b -n 1`、htop 的功能键
40. [进程状态：R、S、D、T、Z，僵尸进程和孤儿进程](docs/第40章-进程状态.md)：每个状态字母和后缀、状态之间的变化、`kill -STOP` / `-CONT`、用 zombie.py 制造僵尸、kill 僵尸没用要处理父进程、孤儿被 PID 1 收养
41. [信号和结束进程：kill、pkill、killall 和 trap](docs/第41章-信号和结束进程.md)：信号 0 和常用的 HUP/INT/KILL/TERM/CONT/STOP/TSTP、先 TERM 最后 KILL、`pkill -x/-f/-u` 和 killall、`trap` 清理、EXIT trap、HUP 重读配置
42. [进程优先级：nice 和 renice](docs/第42章-进程优先级.md)：nice 值 -20 到 19、越大越让路，`nice -n` 启动、`renice -n -p` 调整、普通用户只能调大、NI/PRI/STAT 的 N、taskset 固定同一核心实测 96.2% 对 3.6%、nice 不是 CPU 上限
43. [进程在用什么：/proc/PID、lsof 和 fuser](docs/第43章-进程在用什么.md)：从 status、cmdline、cwd、exe、fd 看进程现场，lsof 按 PID/文件/端口查询，fuser 从资源反查进程
44. [资源占用排查：CPU、内存、OOM 和端口](docs/第44章-资源占用排查.md)：按固定步骤看整机、找进程、查证据和复测，free 与 MemAvailable，OOM killer 日志，端口冲突定位
45. [systemd 和服务：用 systemctl 管理长期程序](docs/第45章-systemd和服务.md)：systemd、unit 和 PID 1，查看状态，启动/停止/重启/重载，active 与 enabled，WSL systemd 和时间同步
46. [写自己的服务：Restart、MemoryMax、CPUQuota 和 ulimit](docs/第46章-写自己的服务.md)：service 文件三部分，验证与安装，失败重启，cgroup 内存和 CPU 上限，Shell ulimit 与 systemd Limit
47. [看日志：用 journalctl 找到故障证据](docs/第47章-看日志journalctl.md)：journal 来源，按服务/启动/时间/级别筛选，实时跟踪，输出格式，持久存储和空间管理

### 第九部分 磁盘管理

48. [磁盘的原理：块设备、分区表、文件系统和挂载点](docs/第48章-磁盘的原理.md)：块设备按块寻址、整盘和分区、GPT 与 MBR、文件系统怎样组织文件、挂载点怎样接入目录树、安全练习原则
49. [查看磁盘：lsblk、blkid、df、du 和 findmnt](docs/第49章-查看磁盘.md)：设备树、文件系统 UUID 和标签、挂载关系、文件系统总量与目录占用、df 和 du 数字不同的原因
50. [WSL 自己的虚拟磁盘：ext4.vhdx 的位置、扩容、移动和压缩](docs/第50章-WSL虚拟磁盘.md)：动态 VHDX 的三种容量、按注册信息定位、`wsl --manage --resize`/`--move`、删除后 trim 与 compact、安全备份流程
51. [虚拟磁盘（一）：在 Linux 里用镜像文件当硬盘](docs/第51章-Linux镜像文件当硬盘.md)：`fallocate` 预分配、稀疏文件、`losetup --find --show --partscan`、三方验证、按逆序安全清理
52. [虚拟磁盘（二）：Windows 创建 VHDX 并挂到 WSL](docs/第52章-Windows创建VHDX并挂到WSL.md)：DiskPart 动态 VHDX、`wsl --mount --vhd --bare`、前后设备清单识别、安全分离
53. [分区：用 fdisk 和 parted 建立 GPT 分区](docs/第53章-用fdisk和parted建立GPT分区.md)：1 MiB 对齐、fdisk 预览后写入、parted 脚本立即写入、交叉验证、分区子设备
54. [格式化和挂载：mkfs.ext4、mkfs.xfs、mount 和 umount](docs/第54章-格式化和挂载.md)：ext4/XFS 选择、格式化安全检查、挂载和读写验证、`target is busy` 定位、逆序清理
55. [自动挂载：fstab 每一列、UUID、nofail 和 mount -a](docs/第55章-fstab自动挂载.md)：六列语义、稳定 UUID、nofail 的代价、临时表验证、安全编辑与 `mount -a`、WSL 设备附加边界
56. [扩容：growpart、resize2fs 和 xfs_growfs](docs/第56章-扩容分区和文件系统.md)：三层容量边界、growpart 预览和扩分区、ext4 普通镜像实测、XFS 在线扩容与安全验收
57. [LVM（一）原理和创建：PV、VG、LV](docs/第57章-LVM原理和创建.md)：LVM 四层关系、PE/LE 区段、隔离 loop 安全门、创建与查询 PV/VG/LV、格式化挂载和逆序清理
58. [LVM（二）：扩容、缩小和快照](docs/第58章-LVM扩缩容和快照.md)：PV/VG/LV/文件系统逐层扩容、ext4 离线缩小实测、XFS 迁移方案、COW 快照容量和合并风险
59. [swap：交换分区、交换文件和 WSL .wslconfig](docs/第59章-swap交换空间.md)：换页与 OOM、swap 查看和 swappiness、无空洞交换文件、fstab、WSL 2 全局 swap 配置
60. [磁盘满、inode 满和删了文件空间不释放](docs/第60章-磁盘满inode满和删除文件.md)：df/du/find 分层定位、隔离镜像 inode 耗尽、lsof +L1 查 deleted、恢复空间与长期治理
61. [文件系统检查修复、只读取数和软 RAID 入门](docs/第61章-fsck只读挂载和软RAID.md)：卸载后只读检查、可控 ext4 修复实测、备用超级块、XFS 边界、只读取数、mdadm RAID 1 选学

### 第十部分 网络

62. [网络的原理：IP、CIDR、网关、DNS 和 MAC](docs/第62章-网络的原理.md)：IPv4 与私有地址、掩码和 CIDR、同网段判断、默认网关、DNS 与 MAC 分工、数据包逐跳转发、WSL NAT 与 mirrored 模式
63. [查看网络配置：ip、路由和 DNS](docs/第63章-查看网络配置.md)：`ip address/link/route` 读接口、地址、链路与下一跳，`resolv.conf` 读解析入口，四个视图互相核对，辨认 WSL NAT 与 mirrored 模式
64. [测试连通性：ping、tracepath 和 mtr](docs/第64章-测试连通性.md)：ICMP Echo 与 RTT、TTL 逐跳发现、路径 MTU、mtr 丢包和延迟统计、怎样识别中间设备限速回应
65. [DNS 解析：hosts、getent、dig 和 resolvectl](docs/第65章-DNS解析.md)：NSS 解析顺序、`/etc/hosts` 与 `resolv.conf`、系统解析和 DNS 查询的区别、常见记录与状态、systemd-resolved 每链路 DNS
66. [端口和连接：TCP、UDP、ss、nc 和 curl](docs/第66章-端口和连接.md)：TCP/UDP 与端口、五元组和状态、监听地址范围、`ss` 查监听、`nc` 测端口、`curl -v` 分阶段定位
67. [路由的原理：路由表、最长前缀和 ip route get](docs/第67章-路由的原理.md)：直连与下一跳、路由字段、默认路由、最长前缀先于 metric、策略路由边界、用 `ip route get` 核对出口和源地址
68. [配置路由（一）：用 network namespace 和 veth 安全练习](docs/第68章-用network-namespace练习静态路由.md)：三节点隔离拓扑、veth 地址计划、直连验收、静态路由增改删、双向路由、metric 替换陷阱和逆序清理
69. [配置路由（二）：ip_forward、跨网段转发和 NAT](docs/第69章-跨网段转发和NAT.md)：转发路径、去程/开关/防火墙/回程四条件、隔离 sysctl、普通路由、nftables masquerade 与连接跟踪、安全清理
70. [永久保存网络配置：netplan YAML、generate 和 try](docs/第70章-netplan永久网络配置.md)：networkd/NetworkManager 分工，静态地址/路由/DNS，YAML 合并与权限，临时 root 实测 generate，远程 try 回滚与 WSL 边界
71. [SSH 和 scp：安全连接远程服务器](docs/第71章-SSH和scp.md)：首次指纹核对、密码与 Ed25519 密钥、authorized_keys 权限、~/.ssh/config 和 scp 双向传文件
72. [ufw 防火墙：默认策略、端口规则和安全删除](docs/第72章-ufw防火墙.md)：隔离 dry-run、默认入站拒绝、按端口/协议/来源放行拒绝、状态与编号删除
73. [tcpdump 抓包入门：请求发出了吗，回应回来了吗](docs/第73章-tcpdump抓包入门.md)：接口与最小过滤、ICMP 请求回应、TCP SYN/SYN-ACK/RST、pcap 保存和离线读取
74. [网络故障分层排查：从网卡到服务逐层找证据](docs/第74章-网络故障分层排查.md)：网卡 → IP → 网关/路由 → DNS → 端口 → 防火墙 → 服务，逐层正常标准与证据闭环
75. [日常上网问题：DNS、apt、代理和 VPN 后的 WSL](docs/第75章-日常上网问题.md)：DNS 失败、apt 慢/超时、http_proxy 与 apt 代理、VPN 后 WSL 路由和 DNS 分层排查
76. [日常服务网络问题：端口占用、监听范围和连接错误](docs/第76章-日常服务网络问题.md)：address already in use、127.0.0.1/0.0.0.0、Windows 访问 WSL、防火墙、SSH 保活、refused 与 timed out

### 第十一部分 定时任务和综合实战

77. [定时任务：cron 和 systemd timer](docs/第77章-定时任务cron和systemd-timer.md)：cron 五字段和精简环境、用户与系统 crontab、timer/service 配对、日历预览、静态验证、日志与防重叠
78. [部署一个网站：用 Nginx 发布静态页面](docs/第78章-部署Nginx静态网站.md)：安装与 server block、root 和权限、nginx -t 与 reload、curl/日志验收、Windows 浏览器访问 WSL、403/404/连接错误
79. [日常维护：更新、备份、定时任务和巡检](docs/第79章-日常维护更新备份和巡检.md)：apt 更新与发行版升级边界、tar 创建/验证/恢复、安全保留策略、cron/timer、只读巡检脚本
80. [综合故障排查实战：服务、磁盘、权限和网络](docs/第80章-综合故障排查实战.md)：固定六步证据链、安全复现 Nginx 配置失败、镜像块耗尽、路径权限拒绝和错误端口，并逐一最小修复与原路复测

### 附录

- [附录 A　命令速查表](docs/附录A-命令速查表.md)：按 Shell、文件、文本、脚本、用户权限、软件、进程服务、磁盘、网络、定时与维护分类，说明核心命令的参数、用途和陷阱
- [附录 B　常见报错和处理方法](docs/附录B-常见报错和处理方法.md)：按屏幕现象索引 Shell、权限、软件、服务、磁盘和网络的高频错误，给出原因、处理步骤和验收标准
- [附录 C　常用配置文件一览](docs/附录C-常用配置文件一览.md)：按用途列出路径、管理者、修改与备份方式、检查和生效命令，标明不能直接编辑和 WSL 自动生成的文件
