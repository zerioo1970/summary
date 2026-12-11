# 附录 A 常用命令速查

按"要做什么事"分类，每条命令后面写了在哪一章讲过，忘了细节就翻回去看那一章。命令前标 `sudo` 的需要管理员权限；`ubuntu` 用户在 `adm` 组里，看日志时可以不加 sudo（第 8-1 章）。

表格里的 `服务名`、`文件`、`目录` 这类中文是要换成你自己的内容的地方。

---

## A.1 登录、传文件

| 要做的事 | 命令 | 章 |
|---|---|---|
| 登录服务器 | `ssh ubuntu@192.168.1.50`，配好别名后 `ssh web01` | 1-2、1-3 |
| 生成密钥（Windows 上） | `ssh-keygen -t ed25519` | 1-3 |
| 登录并执行一条命令就退出 | `ssh web01 "df -h /"` | 1-2 |
| 看连接过程停在哪一步 | `ssh -v web01` | 9-2 |
| 从 Windows 传文件到服务器 | `scp D:\文件 web01:/tmp/` | 7-8 |
| 传整个目录 | `scp -r D:\目录 web01:/tmp/` | 7-8 |
| 从服务器取回文件 | `scp web01:/var/log/nginx/access.log D:\` | 7-8 |
| 同步目录（只传变化的） | `rsync -av 源/ 目标/` | 7-8 |
| 让目标和源一模一样（先预演） | `rsync -av --delete --dry-run 源/ 目标/` | 7-8 |
| 发布网站（不改所有者和组） | `rsync -rltO --delete 发布目录/ /srv/www/网站/html/` | 9-3 |
| 断线后命令不中断 | `tmux new -s 名字`；断线后 `tmux attach -t 名字` | 5-4 |

## A.2 文件和目录

| 要做的事 | 命令 | 章 |
|---|---|---|
| 列出文件（含隐藏、详细） | `ls -la` | 2-2 |
| 看目录本身的权限 | `ls -ld 目录` | 3-3 |
| 建多层目录 | `mkdir -p a/b/c` | 2-2 |
| 复制目录，保留权限和时间 | `cp -a 源 目标` | 2-2 |
| 移动、改名 | `mv 旧 新` | 2-2 |
| 删除目录（不可恢复，先 `ls` 确认） | `rm -r 目录` | 2-2 |
| 建软链接 | `ln -s 真实路径 链接名` | 2-2 |
| 改配置前备份 | `sudo cp 文件 文件.bak` | 2-4、9-2 |
| 编辑文件 | `sudo nano 文件`（`Ctrl+O` 保存，`Ctrl+X` 退出） | 2-4 |

## A.3 查看和搜索

| 要做的事 | 命令 | 章 |
|---|---|---|
| 分页看文件 | `less 文件`（`/` 搜索，`q` 退出） | 2-3 |
| 看最后 N 行 | `tail -n 50 文件` | 2-3 |
| 一直看新增的内容 | `tail -f 文件`（`Ctrl+C` 退出） | 2-3 |
| 在文件里找文字 | `grep -n "文字" 文件` | 2-3 |
| 在目录里递归找文字 | `grep -rn "文字" 目录` | 2-3 |
| 不看注释和空行 | `grep -vE "^#\|^$" 文件` | 2-3 |
| 按名字找文件 | `find 目录 -name "*.log"` | 2-3 |
| 找大文件 | `find / -xdev -size +100M` | 2-3、7-2 |
| 看压缩过的日志 | `zcat`、`zgrep`、`zless` | 8-1 |
| 统计次数并排序 | `… \| sort \| uniq -c \| sort -rn \| head` | 2-5 |
| 输出同时存文件 | `命令 \| tee 文件` | 2-5 |
| 用 sudo 写文件 | `echo 内容 \| sudo tee 文件`（追加加 `-a`） | 2-5 |

## A.4 用户、权限、sudo

| 要做的事 | 命令 | 章 |
|---|---|---|
| 新建用户 | `sudo adduser 用户名` | 3-1 |
| 把用户加入组 | `sudo usermod -aG 组名 用户名`（`-a` 不能少） | 3-1 |
| 看用户在哪些组 | `id 用户名` | 3-1 |
| 锁定 / 解锁用户 | `sudo usermod -L 用户名` / `sudo usermod -U 用户名` | 3-1 |
| 删除用户（先备份家目录） | `sudo deluser 用户名` | 3-1 |
| 改 sudo 规则 | `sudo visudo -f /etc/sudoers.d/文件名` | 3-2 |
| 检查 sudo 配置 | `sudo visudo -c`；检查单个文件 `sudo visudo -c -f 文件` | 3-2、9-2 |
| 改所有者和组 | `sudo chown -R root:webadmin 目录` | 3-3 |
| 改权限 | `sudo chmod 2775 目录`、`chmod 644 文件` | 3-3 |
| 目录里新文件自动属于同一组 | `sudo chmod g+s 目录` | 3-3、9-3 |
| 逐层看路径上每一级的权限 | `namei -l 路径` | 3-3 |

## A.5 软件和更新

| 要做的事 | 命令 | 章 |
|---|---|---|
| 刷新软件列表 | `sudo apt update` | 3-4 |
| 升级 | `sudo apt upgrade`；含新内核 `sudo apt full-upgrade` | 3-4、9-3 |
| 看有哪些可升级 | `apt list --upgradable` | 3-4 |
| 安装 / 卸载 | `sudo apt install 包` / `sudo apt remove 包`（连配置删 `purge`） | 3-4 |
| 清理不用的依赖 | `sudo apt autoremove` | 3-4 |
| 看包的版本和来源 | `apt policy 包` | 3-4 |
| 某个文件属于哪个包 | `dpkg -S /usr/bin/文件` | 3-4 |
| 暂时不升级某个包 | `sudo apt-mark hold 包` | 3-4 |
| 列出手动安装的包 | `apt-mark showmanual` | 9-1 |
| 预演自动安全更新 | `sudo unattended-upgrade --dry-run` | 3-5 |
| 要不要重启 | `ls /var/run/reboot-required` | 3-5 |

## A.6 服务和定时任务

| 要做的事 | 命令 | 章 |
|---|---|---|
| 看状态 | `systemctl status 服务名` | 4-1 |
| 启动 / 停止 / 重启 | `sudo systemctl start` / `stop` / `restart 服务名` | 4-1 |
| 不中断地重新读配置 | `sudo systemctl reload 服务名` | 4-1 |
| 开机自启（并立刻启动） | `sudo systemctl enable --now 服务名` | 4-1 |
| 只看是否运行 | `systemctl is-active 服务名` | 4-1 |
| 列出失败的服务 | `systemctl --failed` | 4-1 |
| 改了 unit 文件后 | `sudo systemctl daemon-reload` | 4-2 |
| 检查 unit 文件 | `sudo systemd-analyze verify 文件` | 4-2 |
| 看服务的全部配置 | `systemctl cat 服务名` | 4-2 |
| 看某个属性 | `systemctl show 服务名 -p NRestarts` | 9-2 |
| 反复重启被锁住后清除 | `sudo systemctl reset-failed 服务名` | 9-2 |
| 列出定时器 | `systemctl list-timers` | 4-3 |
| 检查时间写法 | `systemd-analyze calendar "*-*-* 02:30:00"` | 4-3 |
| 编辑 crontab | `crontab -e`；看 `crontab -l` | 4-3 |

## A.7 进程和性能

| 要做的事 | 命令 | 章 |
|---|---|---|
| 一句话看负载 | `uptime` | 5-2 |
| 实时看进程 | `top`、`htop`（`q` 退出） | 5-2 |
| 内存 | `free -h`（看 `available`） | 5-2 |
| 按内存 / CPU 排序 | `ps aux --sort=-%mem \| head`、`ps aux --sort=-%cpu \| head` | 5-1 |
| 按名字找进程 | `pgrep -a 名字`、`pgrep -af 命令行里的文字` | 5-1 |
| 进程的父子关系 | `pstree -p` | 5-1 |
| 正常结束进程 | `kill 进程号`；按名字 `pkill -x 名字` | 5-3 |
| 强制结束（最后手段） | `kill -9 进程号` | 5-3 |
| 降低优先级 | `nice -n 19 命令`、`renice -n 10 -p 进程号` | 5-5 |
| CPU、内存、IO 每秒变化 | `vmstat 1 5` | 5-6 |
| 磁盘忙不忙 | `iostat -dx 1` | 5-6 |
| 哪个进程在读写磁盘 | `pidstat -d 1` | 5-6 |
| 过去的负载记录 | `sar -q`、`sar -u`、`sar -r` | 5-6 |
| 有没有进程被 OOM 杀掉 | `journalctl -k \| grep -i "out of memory"` | 5-5 |

## A.8 网络和防火墙

| 要做的事 | 命令 | 章 |
|---|---|---|
| 看 IP 地址 | `ip -br address` | 6-1 |
| 看网关 | `ip route` | 6-1 |
| 改网络配置并防止失联 | `sudo netplan try` | 6-1 |
| 查 DNS | `resolvectl query 域名` | 6-1 |
| 谁在监听哪个端口 | `sudo ss -tlnp` | 6-2 |
| 能不能连上某个端口 | `nc -zv 地址 端口` | 6-2 |
| 网站返回什么状态码 | `curl -s -o /dev/null -w '%{http_code}\n' 网址` | 6-2 |
| 只看响应头 | `curl -I 网址` | 6-2 |
| 带域名测试网站 | `curl -H "Host: 域名" http://127.0.0.1/` | 9-3 |
| 网络通不通 | `ping -c 3 地址`、`tracepath -n 地址` | 6-2 |
| 防火墙状态 | `sudo ufw status numbered` | 6-3 |
| 放行（先放行 SSH 再开启） | `sudo ufw allow OpenSSH`、`sudo ufw allow "Nginx Full"`、`sudo ufw enable` | 6-3 |
| 只允许某个 IP | `sudo ufw allow from 192.168.1.10 to any port 3306` | 6-3 |
| 删除规则 | `sudo ufw delete 编号` | 6-3 |
| fail2ban 封了谁 | `sudo fail2ban-client status sshd` | 6-4 |
| 解封 | `sudo fail2ban-client set sshd unbanip 地址` | 6-4 |

## A.9 磁盘

| 要做的事 | 命令 | 章 |
|---|---|---|
| 看磁盘和分区 | `lsblk -f` | 7-1 |
| 各分区用了多少 | `df -hT` | 7-1 |
| inode 用了多少 | `df -i` | 7-2 |
| 哪个目录大 | `sudo du -xh --max-depth=1 / \| sort -h` | 7-2 |
| 交互式找大目录 | `sudo ncdu -x /` | 7-2 |
| 删了文件空间没释放 | `sudo lsof +L1` | 7-2 |
| 清理旧日志 | `sudo journalctl --vacuum-size=500M` | 7-2、8-1 |
| 看 UUID | `sudo blkid` | 7-3 |
| 检查 fstab | `sudo findmnt --verify`，再 `sudo mount -a` | 7-3、9-2 |
| 目录是不是挂载点 | `mountpoint 目录` | 8-2 |
| LVM 三层 | `sudo pvs`、`sudo vgs`、`sudo lvs` | 7-4 |
| 扩逻辑卷并扩文件系统 | `sudo lvextend -r -l +100%FREE /dev/ubuntu-vg/ubuntu-lv` | 7-4 |
| 扩分区 | `sudo growpart /dev/sda 3` | 7-5 |
| swap | `swapon --show` | 7-6 |
| 硬盘健康 | `sudo smartctl -H /dev/sda` | 7-7 |

## A.10 打包和备份

| 要做的事 | 命令 | 章 |
|---|---|---|
| 打包压缩 | `tar -czf 包.tar.gz -C 父目录 目录名` | 7-8 |
| 看包里有什么 | `tar -tzf 包.tar.gz` | 7-8 |
| 解压到指定目录 | `tar -xzf 包.tar.gz -C 目录` | 7-8 |
| 只取出一个文件 | `tar -xzf 包.tar.gz -C 目录 包里的路径` | 9-1 |
| 和 Windows 交换 | `zip -r 包.zip 目录`、`unzip 包.zip -d 目录` | 7-8 |
| 生成 / 检查校验值 | `sha256sum 文件 > SHA256SUMS`、`sha256sum -c SHA256SUMS` | 9-1 |

## A.11 日志

| 要做的事 | 命令 | 章 |
|---|---|---|
| 某个服务最近 30 行 | `journalctl -u 服务名 -n 30 --no-pager` | 8-1 |
| 实时跟踪 | `journalctl -u 服务名 -f` | 8-1 |
| 这次开机以来的错误 | `journalctl -b -p err` | 8-1 |
| 上次开机最后 50 行 | `journalctl -b -1 -n 50` | 8-1 |
| 指定时间段 | `journalctl --since "2026-12-11 15:00" --until "2026-12-11 16:00"` | 8-1 |
| 内核消息 | `journalctl -k`、`dmesg -T` | 7-7、8-1 |
| 脚本写日志 / 查 | `logger -t 标签 "内容"` / `journalctl -t 标签` | 8-1 |
| 谁用过 sudo | `journalctl -t sudo` | 8-1 |
| 日志占了多少 | `journalctl --disk-usage` | 8-1 |
| 预演 / 强制日志切割 | `sudo logrotate -d 配置` / `sudo logrotate -f 配置` | 8-1 |

## A.12 检查配置（改完先检查再生效）

| 改了什么 | 检查命令 | 生效命令 | 章 |
|---|---|---|---|
| nginx | `sudo nginx -t` | `sudo systemctl reload nginx` | 4-1 |
| ssh | `sudo sshd -t`；最终配置 `sudo sshd -T` | `sudo systemctl restart ssh`（保留旧窗口） | 1-3、9-2 |
| sudo | `sudo visudo -c` | 立即生效 | 3-2 |
| fstab | `sudo findmnt --verify`、`sudo mount -a` | 重启 | 7-3 |
| 网络 | `sudo netplan generate` | `sudo netplan try` | 6-1 |
| systemd unit | `sudo systemd-analyze verify 文件` | `sudo systemctl daemon-reload` | 4-2 |
| fail2ban | `sudo fail2ban-client -t` | `sudo systemctl restart fail2ban` | 6-4 |
| 脚本 | `bash -n 脚本` | — | 2-7 |
