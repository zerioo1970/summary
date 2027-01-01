# 前面章节答应后面章节要讲的内容

写到对应章节时逐条落实，落实后在行首打 √。

| 出处 | 答应的内容 | 要写在 |
|---|---|---|
| √ 第 1 章 常见问题 3 | `wsl --update` 更新 WSL 内核 | 第 5 章 |
| √ 第 2 章 2.3、常见问题 4 | Ubuntu Pro 开通方法（`pro status`、`sudo pro attach`，个人 5 台免费） | 第 35 章 |
| √ 第 2 章 常见问题 1、5 | `do-release-upgrade` 升级系统、升级前备份 | 第 79 章 |
| √ 第 2 章 2.5 | `apt-key` 删除后改用 `/etc/apt/keyrings/` | 第 36 章 |
| √ 第 2 章 2.5 | chrony 时间同步 | 第 45 章 |
| √ 第 2 章 2.5 | `/tmp` 默认是 tmpfs，重启清空 | 第 10 章 |
| √ 第 2 章 2.5 | OpenSSH 10.2 不支持 DSA 密钥 | 第 71 章 |
| √ 第 2 章 2.6 | `sudo apt install distro-info` 提前用了一次安装命令 | 第 35 章回顾 |
| √ 第 3 章 3.2、常见问题 2 | Tab 补全准确的文件名 | 第 9 章 |
| √ 第 3 章 3.2、常见问题 1 | 文件名有空格要加引号 | 第 15 章 |
| √ 第 3 章 常见问题 4 | `.bashrc`、`.profile`；`/etc/skel` 恢复 | 第 20 章 |
| √ 第 3 章 3.1 | MemFree 和 MemAvailable 的区别 | 第 44 章 |
| √ 第 3 章 3.3 | 加一块新硬盘就是多一个挂载点 | 第 54 章 |
| √ 第 3 章 3.1 | 网卡不是文件，用 ip 命令 | 第 63 章 |
| √ 第 3 章 3.4 | SSH 发现密钥文件权限太宽会拒绝使用 | 第 71 章 |
| √ 第 3 章 3.3、常见问题 6 | 和 Windows 交换文件：`/mnt/c` 复制、`\\wsl$` | 第 5 章 |

| √ 第 4 章 4.1 | `.wslconfig` 改内存和 swap | 第 59 章 |
| √ 第 4 章 4.1 | `.wslconfig` 改网络模式 | 第 62 章 |
| √ 第 4 章 4.5 | `\\wsl$` 从 Windows 访问 Ubuntu 文件 | 第 5 章 |
| √ 第 4 章 4.5 | `wsl --export` 备份 | 第 6 章 |
| √ 第 4 章 4.5 | `wsl --manage` 移动、扩容、压缩 | 第 50 章 |
| √ 第 4 章 常见问题 6 | `wsl --shutdown` | 第 5 章 |
| √ 第 4 章 4.3 | 首次设置：`Create a default Unix user account`、密码、Ubuntu Insights 提问（脚本在 /usr/lib/wsl/wsl-setup、ubuntu-insights.sh） | 第 5 章 5.1 |
| √ 第 3 章 3.3 | `snap` 目录 | 第 36 章 |
| √ 第 5 章 5.1、5.4 | sudo 的用法和密码 | 第 33 章 |
| √ 第 5 章 常见问题 4 | `sed -i 's/\r$//'` 去掉 CRLF | 第 22 章 |
| √ 第 5 章 5.1 | `adm` 组能看系统日志 | 第 47 章 |
| √ 第 5 章 常见问题 6 | `wsl --export`/`--import` 还原 | 第 6 章 |
| √ 第 4、5 章 | 首次打开后 `sudo apt update && sudo apt upgrade`（Windows 不会自动更新 Ubuntu） | 第 35 章 |
| √ 第 5、6 章 | sudo-rs 输入密码时显示 `*`（pwfeedback 默认 true），提示 `[sudo: authenticate] Password:` | 第 33 章实测核对 |
| √ 第 6 章 6.2 | nano：Ctrl+O 保存、Ctrl+X 退出、Ctrl+K 删行、Alt+G 跳行 | 第 14 章 |
| √ 第 6 章 6.2 | `/etc/hosts`、`/etc/resolv.conf` 由 WSL 生成 | 第 65 章 |
| √ 第 6 章 练习 1 | PATH 里的 Windows 路径（appendWindowsPath） | 第 19 章 |
| √ 第 6 章 6.3 | tar 打包格式 | 第 79 章 |
| √ 第 7 章 7.2 | 修改 PS1 | 第 20 章 |
| √ 第 7 章 6 步 | 引号保留多个空格 | 第 15 章 |
| √ 第 7 章 7.4 | Ctrl+C 发送中断信号 | 第 41 章 |
| √ 第 7 章 7.4 | Ctrl+L / clear | 第 9 章 |
| √ 第 7 章 常见问题 3 | 只输入 cat 会等键盘输入 | 第 13 章 |
| √ 第 8 章 8.2 | `\| less` 分页、less 按键 | 第 13 章 |
| √ 第 8 章 8.2 | `grep -i`、`-B1` | 第 23 章 |
| √ 第 8 章 8.5 | 别名 ll、ls --color=auto 在 .bashrc 定义 | 第 20 章 |
| √ 第 8 章 8.5 | `cd -` 回到上一个目录 | 第 11 章 |
| √ 第 9 章 | `sudo !!` | 第 33 章 |
| √ 第 10 章 10.2 | ~/bin、/usr/local/bin 在 PATH 里 | 第 19 章 |
| √ 第 10 章 10.5 | /tmp 是否 tmpfs：`findmnt /tmp` | 第 49 章 |
| √ 第 10 章 10.5 | 粘滞位 t | 第 32 章 |
| √ 第 10 章 常见问题 5 | apt upgrade 时配置文件冲突提示、.dpkg-dist | 第 35 章实测 |
| √ 第 10 章 10.4 | /var/log/syslog 不存在，用 journalctl | 第 47 章 |
| √ 第 54 章 54.2、下一章 | ext4 用 `resize2fs`、XFS 用 `xfs_growfs` 扩容 | 第 56 章 |
| √ 第 56 章 下一章 | PV、VG、LV 怎样隔开底层设备与文件系统 | 第 57 章 |
| √ 第 57 章 下一章 | LVM 扩容、缩小和快照 | 第 58 章 |
| √ 第 58 章 下一章 | swap 分区、文件和 WSL `.wslconfig` | 第 59 章 |
| √ 第 59 章 下一章 | 磁盘/inode 满和 `lsof +L1` 查 deleted | 第 60 章 |
| √ 第 60 章 下一章 | fsck、只读挂载和 mdadm 软 RAID | 第 61 章 |
| √ 第 10 章 | `apt clean` 清缓存 | 第 35、60 章 |
