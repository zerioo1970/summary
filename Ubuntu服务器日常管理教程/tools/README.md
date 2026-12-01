# 实测环境说明

教程里的命令输出和安装界面截图是怎么得到的，以及沙箱重置后怎样重建。所有工具放在 `/projects/sandbox/.tools`（沙箱重置会丢），本目录保存脚本副本。

## 1. 安装镜像和系统文件

```bash
# 下载并校验镜像（SHA256 与 releases.ubuntu.com/26.04/SHA256SUMS 一致）
curl -L -o .tools/iso/ubuntu-26.04.1-live-server-amd64.iso https://releases.ubuntu.com/26.04/ubuntu-26.04.1-live-server-amd64.iso
sha256sum .tools/iso/ubuntu-26.04.1-live-server-amd64.iso
# cc8a95cde20f6ced61a322420de00f10cc3c90ced545daa46cb9c1a117f1d927
```

- 用 7-Zip 的 Linux 版 `7zz`（7-zip.org 下载）解开 ISO 和其中的 squashfs。
- 装好后的系统 = `casper/ubuntu-server-minimal.squashfs` + `casper/ubuntu-server-minimal.ubuntu-server.squashfs` 两层依次解到 `.tools/u2604`（`7zz x -snld`，保留符号链接）。
- `installer/ur.sh 命令` 用 bwrap 在这个根文件系统里执行命令（主机名 `web01`），用于 `cat /etc/os-release`、`lsb_release -a` 等。内核相关输出（`uname`）是沙箱宿主机的，不能用。
- 软件包版本从 `casper/*.manifest` 读取（例如内核 `linux-image-7.0.0-30-generic 7.0.0-30.30`、`open-vm-tools 2:13.0.10-1ubuntu1`）。

## 2. 安装向导截图（第 1-1 章）

安装程序是镜像里 `casper/ubuntu-server-minimal.ubuntu-server.installer.squashfs` 中的 `subiquity_7403.snap`（版本 26.04.1）。沙箱没有虚拟化，用 subiquity 自带的演示模式 `--dry-run` 运行界面，不写磁盘：

1. 解出 snap 到 `.tools/iso/snap`（其中有 Python 3.12 和全部依赖）。
2. snap 依赖 core24 的系统库：下载 `ubuntu-base-24.04.5-base-amd64.tar.gz` 解到 `.tools/r2404`，补装 `libexpat1`、`libreadline8t64`、`libsqlite3-0`、新版 `distro-info-data`（`dpkg-deb -x`），并在 `/usr/local/bin` 放几个桩程序：`localectl`、`timedatectl`、`systemctl`、`setupcon`、`loadkeys`（直接退出 0）、`systemd-run`（去掉选项后直接执行命令）、`subiquity-legacy-cloud-init-validate`（输出 `{}`）。
3. 克隆 subiquity 源码 `git clone --branch 26.04.1 https://github.com/canonical/subiquity.git .tools/subiquity-src`，打上 `installer/subiquity-dryrun.patch`。补丁只改演示模式的假数据：版本信息改成 26.04.1、GeoIP 国家改成中国（镜像源显示 `cn.archive.ubuntu.com`）、网卡改成 DHCP、不弹"安装程序有新版本"。
4. 机器配置 `installer/machine-vmware.json`：由源码里的 `examples/machines/simple.json` 改成 40 GiB 的 `VMware_Virtual_S` 硬盘、Intel 82545EM 网卡 `ens33`（MAC `00:0c:29:…`，地址 192.168.1.50/24）。复制到 `subiquity-src/examples/machines/vmware.json`；`dry-run-config.yaml` 复制到 `examples/dry-run-configs/kiro.yaml`；镜像里的 `casper/install-sources.yaml` 复制到 `examples/sources/iso2604.yaml`（安装类型那一屏的两个选项来自它）。
5. `COLS=100 ROWS=32 python3 installer/drive.py installer/st_final.json 输出目录`：在伪终端里启动 `sq.sh`，按剧本发按键，用 pyte（`pip install --target=.tools/pylib pyte`）记录每屏的字符和颜色。`BOOT=bios` 可以改成 BIOS 固件。剧本步骤：`wait` 等文字出现、`keys` 发按键、`tabto` 连按 Tab 直到某个按钮高亮、`shot` 保存。
6. `python3 installer/render.py html目录 输出目录/*.json` 生成 HTML（DejaVu Sans Mono 字体，颜色按 subiquity 的调色板），`node installer/shot.mjs png目录 html目录/*.html` 用无头 Chromium 截图。

演示模式做不到的：安装进度日志（靠 journald，沙箱没有）、"Installation complete!" 那一屏、重启和第一次开机。这些内容在正文里标注了未实机验证，界面文字从源码 `subiquity/ui/views/installprogress.py` 核实。

## 3. 第 1-2 章：升级、ssh、chrony

- 工作副本：`cp -a .tools/u2604 .tools/w2604`，写入 `/etc/hostname`（web01）和 `/etc/hosts`，软件源改成 `cn.archive.ubuntu.com`（安装程序会这样写），删掉解包遗留的 `cdrom.sources`；测试用的 `APT::Sandbox::User "root"` 写在 `/etc/apt/apt.conf.d/99zz-test-sandbox`（bwrap 里 apt 无法切换到 `_apt` 用户）；`update-alternatives` 补上 `awk -> mawk`。
- `ch01-02/wr.sh 命令` 以 root 在工作副本里执行（共享宿主机网络），用于 `apt update/upgrade/list`、时区；需要终端效果的用 `script -qc` 包一层。
- ssh：`apt install openssh-server` 后，`bwrap --unshare-net --unshare-pid --cap-add CAP_NET_ADMIN` 建独立网络，回环网卡加 192.168.1.50，起 `sshd`，用 `ch01-02/sshtest.py`（伪终端按剧本输入 yes、密码）从普通用户执行 `ssh ubuntu@192.168.1.50`；剧本见 `ch01-02/net.sh`、`net2.sh`。客户端是 Ubuntu 的 OpenSSH 10.2p1，提示文字和 Windows 版 OpenSSH 相同，路径按 Windows 改写。
- chrony：`ch01-02/chr.sh` 以 `chronyd -x -u root`（只测量、不调整时钟）运行 40 秒，再执行 `chronyc sources`、`tracking`。

## 4. 第 1-3 章：密钥登录

`ch01-03/k.sh`（在 `--unshare-net --unshare-pid` 的 bwrap 里运行）：模拟 cloud-init 写 `sshd_config.d/50-cloud-init.conf`（`PasswordAuthentication yes`），起 sshd；普通用户 `ssh-keygen`（`k.py` 伪终端回答提示）、按 CRLF 换行把公钥经 ssh 追加到 `authorized_keys`（密码用 `SSH_ASKPASS` 提供）、密钥登录、`ssh -v`、`~/.ssh/config`；对比只改主配置文件和 `01-no-password.conf` 两种做法的 `sshd -T`；`sshd -t` 语法错误；关闭密码后的拒绝提示；`.ssh` 权限 777 的日志。

## 5. 第 2-1 章：交互式 bash

`ch02-01/bashdrive.py 剧本.json 输出目录`：在伪终端里执行 `wr.sh su - ubuntu`，按剧本发按键（Tab、Ctrl+R、Ctrl+C 等），用 pyte 保存每个时刻的屏幕文字。剧本 `t21.json`。用户 `ubuntu` 的 `.bashrc`、`.profile` 从 `/etc/skel` 复制。

**根文件系统的符号链接修复（2026-11-28）**：用 7-Zip 解 squashfs 时，指向绝对路径的符号链接（如 `/usr/bin/which -> /etc/alternatives/which`）没有解出来，u2604 少了 536 个、w2604 少了 266 个（第 1-2 章补 `awk` 就是这个原因）。修复方法：在 r2404 里装 `squashfs-tools`、`liblzo2-2`，`unsquashfs -lls` 列出两层 squashfs 的全部符号链接，把缺的逐个建上。重建环境时直接用 `unsquashfs` 解包即可避免。

## 6. 第 2-2 章起：按"会话"实测一串命令

`ch02-02/sess.sh 命令清单.txt`：以 ubuntu 用户逐行执行清单里的命令，每行前面打印 `ubuntu@web01:当前目录$ 命令`，后面是输出和退出码；时区设为 Asia/Shanghai。用 `script -qc "wr.sh su - ubuntu -c 'bash /opt/t/sess.sh 清单'"` 运行，让 `ls` 以终端模式按列输出。输出经 `expand` 展开制表符，去掉测试环境特有的权限末尾 `+`（ACL 标记）。`cd` 的报错前缀按交互式登录 shell 写成 `-bash:`（用 `bashdrive.py` 核实）。

## 7. PowerShell 输出

`Get-FileHash` 等命令用 Linux 版 PowerShell 7.7.0（GitHub 发布页的 `linux-x64.tar.gz`）对真实 ISO 文件执行；Windows 上的路径写法按 Windows 改写。

## 8. 测试环境做不到、正文标注 ⚠ 未实机验证 的内容

- VMware Workstation 的界面和菜单；
- 安装进度、重启、控制台登录和欢迎信息；
- 依赖真实虚拟机的命令输出：`ip`、`lsblk`、`df`、`vgs`、`systemctl`；
- `sudo` 的密码提示。

### 第 3 部分（3-1 ~ 3-5）

`ch03-01/rsess.sh 命令清单.txt`：以 root 逐行执行清单，每行打印成 `ubuntu@web01:~$ sudo 命令`（以 `!` 开头的行不加 sudo），因为测试环境不允许 sudo 提权（`no new privileges`），脚本里把 `sudo` 定义成直接执行。用 `script -qc "wr.sh bash /opt/t/rsess.sh /opt/t/清单" /dev/null` 运行。输出里测试环境特有的组号 `64321` 换成 `root`，去掉 ACL 标记 `+`，去掉 apt 的进度行、mandb 权限报错、内核和处理器微码提示。

以其他用户身份执行的命令，清单里写 `su - zhangsan -c '…'`、`su -s /bin/bash www-data -c '…'`，正文改写成真机上用的 `sudo -u 用户 …`。

- `ch03-01`：用户和组（`c31.txt` root 部分、`c31u.txt` 用户部分、`t31.json` 交互改密码）
- `ch03-02`：sudoers 规则和 `visudo -c`
- `ch03-03`：权限（`c33u.txt` 在 ~/practice，`c33r.txt` /srv/www 规划，`c33x.txt` 练习 2 和 `chmod -R` 的坑；`c33u.log`、`c33r.log` 是输出）
- `ch03-04`：apt（`c34*.txt`；换清华源、nginx.org 源要联网）
- `ch03-05`：unattended-upgrades（`c35*.txt`）；`c3ans-全部练习.txt` 是第 3 部分全部练习的答案实测

### 第 4 部分

`ch04-01`：nginx 安装（`c41a.txt`）、`systemctl enable/disable/mask/list-unit-files`（只改文件，不需要 systemd 运行，可实测）、直接运行 `nginx` 测监听、网页、`nginx -t` 报错和端口占用（`c41b/c/d.txt`）。测试环境的 cgroup 根是 `threaded` 类型，systemd 不能作为 PID 1 启动（已尝试 bwrap `--as-pid-1` + cgroup 命名空间，报 `cgroup.procs` 写入 `EOPNOTSUPP`），所以 `start/stop/status/journalctl` 标未实机验证。

`ch04-02`：shopapp 服务。程序要监听端口，宿主机的 8080/8081 已被占用，所以用 `wrn.sh`（`wr.sh` 加 `--unshare-net`，独立网络）运行；以 shopapp 身份手动运行用 `runuser -u shopapp -- sh -c '…'`。`systemd-analyze verify`、`systemctl enable`、`systemd-analyze cat-config` 不需要 systemd 运行，可实测。

`ch04-03`：定时任务。`cronrun.sh`、`cronex.sh` 在同一条命令里启动 `rsyslogd -n` 和 `cron -f`，等到下一分钟任务执行后读结果再停止（每个脚本约 70 秒，`cronex.sh` 约 140 秒），用 `wrn.sh` 运行。普通用户的 `crontab` 需要 setgid，测试环境不允许，所以用 root 执行 `crontab -u ubuntu`。`crontab -e` 的界面用 `t43.json`（`SHCMD="bash --norc"`）驱动。`systemd-analyze calendar` 加 `TZ=Asia/Shanghai`。

### 第 5 部分

`ch05-01`：`wrp.sh`（独立网络 + 独立 PID 空间）里运行 `boot51.sh`：先启动 rsyslogd、cron、nginx、shopapp 模拟一台运行中的服务器，再以 ubuntu 执行命令清单（第二个参数给 root 清单）。PID 1 是 bwrap，不是 systemd。

`ch05-02`：`top`、`htop` 的交互画面用 `bashdrive2.py`（`WRAP=wrp.sh`，`SHCMD="bash /opt/t/boot52i.sh"`，`COLS=100 ROWS=30`）截取；htop 截图前先发 `Ctrl+L` 强制重画，否则 pyte 拼出的画面会错位。htop 的 F9、F1 面板没能截到。

`ch05-03`：`c53*.txt` 在 `boot51.sh` 里运行（第二个参数是 root 清单）。用 `pkill -f` 清理测试进程时，模式不要和自己所在命令行里的文字相同，否则会把自己结束掉（例如写成 `'tmux new -s wor[k]'`）。

`ch05-04`：断线用 `kill -HUP $$` 模拟（`t54c.json`）；bashdrive 强行关闭终端后 tmux 会话仍在（`t54b.json`）。测试环境每次 `/tmp` 都是新的，tmux 需要 `TMUX_TMPDIR=/home/ubuntu/logs/tmuxsock`。`bashdrive.py` 已给 pyte 的 `report_device_status` 等方法加了 `private` 参数补丁，否则 tmux 画面会让它报错。

`ch05-05`：nice 的效果用 `taskset -c 0` 把两个 `yes` 限定在同一个核心上对比；OOM 没有实际触发。

`ch05-06`：先在测试根文件系统装回 sysstat（`c56i.txt`）。`c56r.txt` 依次制造 CPU（12 个 yes）、内存（3 GB bytearray）、磁盘（dd oflag=direct）压力，每段用 `sudo /usr/libexec/sysstat/sa1` 手动采集一次给 sar 用。`iostat`、`pidstat -d` 要读 `/sys/block`，用 `wrps.sh`（`wrp.sh` 加 `--ro-bind /sys /sys`）；dd 写入不落在 iostat 列出的设备上。
