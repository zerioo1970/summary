# 附录 C　常用配置文件一览

> 本附录汇总正文已经使用过的常用配置文件和目录。路径中的 `用户`、`服务名`、`站点名`、`接口名` 是占位符，必须换成实际名称。

## 使用方法

- 先按用途找到路径，再看“谁生成/管理”。有些文件是程序数据库或运行时生成物，虽然能读，却不该直接编辑。
- `~` 表示当前 Ubuntu 用户的家目录，例如 `/home/zhang`；Windows 路径会明确写成 `%UserProfile%`。
- 修改前先确认文件属于哪个机制。`.wslconfig`、`wsl.conf`、netplan 和 systemd unit 的生效边界不同。
- 表中的检查命令负责发现语法或结果错误。运行检查成功，不一定代表业务已经正常，还要做原路径复测。
- “包管理”表示软件包可能在升级时更新默认文件。管理员自定义内容优先放进正文介绍的 `.d` 目录、站点文件或 override，不要直接改 `/usr/lib` 下的包文件。

![配置文件的管理边界](images/appC-01-管理边界.png)

*图 C-1　先判断文件由人、管理工具、软件包还是运行时生成*

## 修改配置的安全步骤

1. **识别实际文件**：用 `ls -l 路径` 看它是否是符号链接，用 `systemctl cat 服务`、`nginx -T`、`netplan get` 等看合并后的结果。
2. **只读备份**：保留 owner、group、mode 和时间。普通文本可用 `sudo cp -a 文件 文件.bak-$(date +%F-%H%M%S)`。机密文件的备份也必须保持机密权限。
3. **使用正确入口**：sudoers 用 `visudo`，用户账号用 `adduser`/`usermod`/`passwd`，用户 crontab 用 `crontab -e`，ufw 用 `ufw` 命令。
4. **只改一项**：修改后用 `diff -u 备份 文件` 确认范围。不要顺手格式化整个文件。
5. **先检查，再生效**：例如 `nginx -t`、`netplan generate`、`systemd-analyze verify`、`findmnt --verify`。
6. **原路验收**：核对服务状态、日志、监听、权限和业务结果。失败时用备份回滚单一变更。

![配置修改的安全闭环](images/appC-02-修改闭环.png)

*图 C-2　备份、检查和原路验收缺一不可*

### 三种“不要直接改”

| 类型 | 例子 | 正确入口 |
|---|---|---|
| 账号与授权数据库 | `/etc/passwd`、`/etc/group`、`/etc/shadow`、`/etc/gshadow` | `adduser`、`usermod`、`gpasswd`、`passwd`、`userdel` |
| 有专用校验器的核心授权文件 | `/etc/sudoers` | `visudo`；自定义规则放 `/etc/sudoers.d/` 并用 `visudo -cf` 检查 |
| 自动或运行时生成文件 | WSL 默认生成的 `/etc/resolv.conf`、`/etc/hosts`，`/run` 下状态文件 | 修改生成源或管理工具；不要反复覆盖生成结果 |

## Shell 与用户环境

| 路径 | 作用 | 谁生成/管理 | 修改方式与备份 | 检查/生效 | 对应章节 |
|---|---|---|---|---|---|
| `/etc/skel/` | 新用户家目录的模板 | Ubuntu 软件包/管理员 | 管理员修改前备份具体模板；不会自动更新已有用户家目录 | 新建测试用户后核对；恢复个人配置时复制所需文件，不覆盖全部家目录 | [第 20 章](第20章-别名和配置文件.md) |
| `~/.profile` | 登录 Shell 的个人环境，如 PATH | 用户；首次家目录通常来自 `/etc/skel` | `cp -a ~/.profile ~/.profile.bak` 后编辑 | 重新登录；临时测试可 `. ~/.profile`，再用 `printf '%s\n' "$PATH"` | [第 20 章](第20章-别名和配置文件.md) |
| `~/.bashrc` | 交互式 bash 设置、提示符和 shell 选项 | 用户；模板来自 `/etc/skel` | 先复制备份，保持交互设置不影响非交互脚本 | `bash -n ~/.bashrc`；`source ~/.bashrc`；新开终端复测 | [第 20 章](第20章-别名和配置文件.md) |
| `~/.bash_aliases` | Ubuntu `.bashrc` 会读取的个人别名 | 用户创建和管理 | 文件不存在可新建；修改前备份 | `source ~/.bashrc` 后用 `type 别名` | [第 20 章](第20章-别名和配置文件.md) |
| `~/bin/` | 个人命令和脚本目录，不是单一配置文件 | 用户 | 脚本逐个备份/版本管理，按需加执行位 | 重新登录后 `type -a 命令`；脚本先 `bash -n` | [第 19、25 章](第19章-变量和环境变量.md) |
| `/etc/environment` | 系统级简单环境变量 | 管理员/PAM 读取 | 正文只用于理解代理作用域；修改前备份，不写 Shell 语法 | 重新登录后 `printenv 名称` | [第 75 章](第75章-日常上网问题.md) |

## 用户、组与 sudo

![账号文件与管理命令](images/appC-03-账号管理.png)

*图 C-3　账号文件用于查询，日常变更应通过专用命令完成*

| 路径 | 作用 | 谁生成/管理 | 修改方式与备份 | 检查/生效 | 对应章节 |
|---|---|---|---|---|---|
| `/etc/passwd` | 用户名、UID、主组、家目录和登录 Shell | 账号管理工具；管理员通过工具管理 | **不要直接编辑**；用 `adduser`、`usermod`、`userdel` | `getent passwd 用户`、`id 用户`；避免只解析本地文件 | [第 31 章](第31章-用户和组.md) |
| `/etc/group` | 本地组及附加成员 | `addgroup`、`usermod`、`gpasswd` 等 | **不要直接编辑**；添加附加组必须保留 `usermod -aG` 的 `-a` | `getent group 组`、`id 用户`；用户重新登录后生效 | [第 31 章](第31章-用户和组.md) |
| `/etc/shadow` | 密码散列和密码期限，只有特权用户可读 | `passwd` 及账号工具 | **不要读取、复制到普通位置或直接编辑**；用 `passwd` 等正文介绍的账号工具 | `sudo passwd -S 用户` 等受控查询；不在日志展示散列 | [第 31 章](第31章-用户和组.md) |
| `/etc/gshadow` | 组密码和组管理员等机密信息 | 组管理工具 | **不要直接编辑**；用 `gpasswd` | `getent group` 和实际组身份复测 | [第 31 章](第31章-用户和组.md) |
| `/etc/sudoers` | sudo 授权主文件 | 系统包/管理员，通过 sudo 解析 | **不要用普通编辑器**；使用 `sudo visudo`，修改前保留受限备份 | `sudo visudo -c`；另开终端验证，保留现有 root 会话用于回滚 | [第 33 章](第33章-sudo的原理.md) |
| `/etc/sudoers.d/` | 管理员或软件包的独立 sudo 规则 | 管理员/软件包 | 用 `visudo -f /etc/sudoers.d/名称`；文件名和权限按 sudo 要求 | `sudo visudo -cf /etc/sudoers.d/名称`，再按授权用户测试 | [第 33 章](第33章-sudo的原理.md) |

## 软件源与包管理

| 路径 | 作用 | 谁生成/管理 | 修改方式与备份 | 检查/生效 | 对应章节 |
|---|---|---|---|---|---|
| `/etc/apt/sources.list.d/ubuntu.sources` | Ubuntu 官方仓库的 deb822 配置 | Ubuntu 安装/WSL 镜像；管理员可换镜像 | `sudo cp -a` 备份；只替换确认过的 `URIs`，保留 Suites、Components、Signed-By | `sudo apt update`，再用 `apt-cache policy` 核对来源 | [第 34、36 章](第36章-换国内镜像源.md) |
| `/etc/apt/sources.list.d/*.sources` | deb822 格式第三方或额外仓库 | 仓库安装器/管理员 | 每个仓库独立文件；核对官方 URL、suite 和 `Signed-By`；先备份 | `sudo apt update` 必须无签名/Release 错误；`apt-cache policy 包` | [第 36 章](第36章-换国内镜像源.md) |
| `/etc/apt/keyrings/` | 第三方仓库专用签名密钥 | 管理员按仓库官方步骤安装 | 不用已删除的 `apt-key`；核对来源和指纹；一个仓库使用明确 keyring | `gpg --show-keys 文件`；`apt update` 验证签名 | [第 36 章](第36章-换国内镜像源.md) |
| `/etc/apt/apt.conf.d/` | APT 分片配置，如代理 | 软件包/管理员 | 新建用途明确的独立片段；备份要改的文件；不把密码提交到仓库 | `apt-config dump` 查看合并结果；`sudo apt update` 实测 | [第 35、75 章](第75章-日常上网问题.md) |
| `/var/log/apt/history.log` | apt 操作的命令、时间和包变更历史 | apt 自动写入 | **只读查询，不当配置修改**；日志会轮转 | `grep`/`less` 按时间查看，也检查 `.gz` 轮转文件 | [第 35、80 章](第35章-用apt管理软件.md) |

## systemd、服务与日志

![systemd 配置的覆盖层次](images/appC-04-systemd层次.png)

*图 C-4　管理员 override 覆盖包 unit，不直接改 `/usr/lib` 原件*

| 路径 | 作用 | 谁生成/管理 | 修改方式与备份 | 检查/生效 | 对应章节 |
|---|---|---|---|---|---|
| `/usr/lib/systemd/system/*.service` | 软件包提供的 unit 原件 | 软件包管理器 | **不要直接编辑**，升级会覆盖；查看用 `systemctl cat` | `systemctl cat 服务` 看原件和 override 的合并结果 | [第 45、46 章](第45章-systemd和服务.md) |
| `/etc/systemd/system/*.service` | 管理员自建的系统服务 | 管理员 | 新建前保存应用启动参数；文件修改纳入备份/版本管理 | `systemd-analyze verify 文件`；`sudo systemctl daemon-reload` 后 start/status | [第 46 章](第46章-写自己的服务.md) |
| `/etc/systemd/system/服务.service.d/*.conf` | 针对现有 unit 的管理员 override | `systemctl edit`/管理员 | 优先用 `sudo systemctl edit 服务`；不复制整个包 unit | `systemctl cat 服务`、`systemctl show 服务`；daemon-reload 并重启/复测 | [第 45、46 章](第46章-写自己的服务.md) |
| `/etc/systemd/system/*.timer` | 管理员创建的 systemd 定时器 | 管理员 | timer 与对应 service 一起备份和审查 | `systemd-analyze verify`、`systemd-analyze calendar`、`systemctl list-timers` | [第 77 章](第77章-定时任务cron和systemd-timer.md) |
| `/etc/systemd/journald.conf` | journal 持久化、容量等设置 | systemd 包/管理员 | 修改前 `cp -a` 备份；容量策略要结合磁盘 | `systemd-analyze cat-config systemd/journald.conf` 看有效值；按第 47 章重启后检查日志 | [第 47 章](第47章-看日志journalctl.md) |
| `/var/log/journal/` | 持久 journal 数据目录 | `systemd-journald` 自动管理 | **不要直接编辑日志文件**；按 journalctl 的保留/清理机制管理 | `journalctl --disk-usage`、`journalctl -b` | [第 47 章](第47章-看日志journalctl.md) |
| `/etc/nginx/nginx.conf` | Nginx 全局配置和 include 入口 | Nginx 软件包/管理员 | 先 `cp -a`；全局设置才改此处，站点放独立文件 | `sudo nginx -t`，再 reload；用 `nginx -T` 看合并配置 | [第 78 章](第78章-部署Nginx静态网站.md) |
| `/etc/nginx/sites-available/站点名` | 单个 Nginx 站点配置 | 管理员 | 新建/修改前备份；通过符号链接启用，不覆盖默认前先确认 | `sudo nginx -t`、`sudo systemctl reload nginx`、`curl` 和日志验收 | [第 78 章](第78章-部署Nginx静态网站.md) |
| `/etc/nginx/sites-enabled/` | 指向已启用站点的符号链接目录 | 管理员 | 管理符号链接，不复制出互相漂移的两份配置 | `ls -l`、`nginx -T`、`ss -ltnp` | [第 78 章](第78章-部署Nginx静态网站.md) |

## 磁盘、挂载与内核参数

| 路径 | 作用 | 谁生成/管理 | 修改方式与备份 | 检查/生效 | 对应章节 |
|---|---|---|---|---|---|
| `/etc/fstab` | 开机/`mount -a` 的文件系统与 swap 配置 | 安装器/管理员 | **每次修改前 `cp -a` 备份**；优先 UUID；保持可回滚终端 | `findmnt --verify`、`sudo mount -a`、`findmnt 挂载点` | [第 55、59 章](第55章-fstab自动挂载.md) |
| `/proc/swaps` | 当前启用 swap 的内核运行状态 | 内核动态生成 | **只读，不是持久配置**；持久启用写 fstab 或 WSL 全局配置 | `swapon --show`、`free -h` | [第 59 章](第59章-swap交换空间.md) |
| `/proc/sys/net/ipv4/ip_forward` | 当前 network namespace 的 IPv4 转发开关 | 内核运行时生成 | 不直接当普通文件永久编辑；临时用 `sysctl`，持久值放 `sysctl.d` | `sysctl net.ipv4.ip_forward`；再做跨网段往返测试 | [第 69 章](第69章-跨网段转发和NAT.md) |
| `/etc/sysctl.d/*.conf` | 持久内核参数片段，如转发和 swappiness | 软件包/管理员 | 每项注明用途；新增独立文件并备份；错误值可能影响网络或内存行为 | `sudo sysctl --system` 后查询具体键；业务复测 | [第 59、69 章](第69章-跨网段转发和NAT.md) |

## 网络

![网络配置由谁管理](images/appC-05-网络管理.png)

*图 C-5　WSL 生成文件、netplan 源配置和运行时状态不能混改*

| 路径 | 作用 | 谁生成/管理 | 修改方式与备份 | 检查/生效 | 对应章节 |
|---|---|---|---|---|---|
| `/etc/hosts` | 本机静态名称映射，NSS 通常先查它 | **WSL 默认自动生成**；普通 Ubuntu 由管理员管理 | WSL 先在 `/etc/wsl.conf` 决定 `generateHosts`；不要在自动生成开启时把手改当永久方案 | `getent hosts 名称`；`head /etc/hosts` 看 WSL 生成说明 | [第 6、65 章](第65章-DNS解析.md) |
| `/etc/resolv.conf` | 系统解析器的 nameserver/search 入口 | **WSL 默认自动生成**；其他 Ubuntu 可能由 systemd-resolved 等管理 | 先 `ls -l` 确认生成者/符号链接；WSL 用 `wsl.conf` 控制 `generateResolvConf`，不要反复直接覆盖 | `getent ahosts 名称`、`dig 名称`；重启/重连后复测 | [第 6、65、75 章](第65章-DNS解析.md) |
| `/etc/nsswitch.conf` | 决定 hosts、passwd 等名称服务的查询顺序 | 系统包/管理员 | 修改前备份；保持 `hosts:` 顺序有明确理由 | `getent hosts 名称`、`getent passwd 用户` | [第 65 章](第65章-DNS解析.md) |
| `/etc/netplan/*.yaml` | Ubuntu 持久网络源配置，交给 networkd/NetworkManager | 安装器/云镜像/管理员 | 先备份；YAML 用空格缩进；文件权限收紧；远程修改使用 `netplan try` | `sudo netplan generate`；远程 `sudo netplan try`；再查 `ip address/route` | [第 70 章](第70章-netplan永久网络配置.md) |
| `/run/systemd/network/` 等 `/run` 内容 | 后端生成的运行时网络状态/配置 | systemd 运行时生成，重启会重建 | **不要作为持久配置直接编辑**；回到 netplan 源配置 | 用 `ip address`、`ip route` 和 `netplan get` 核对 | [第 70 章](第70章-netplan永久网络配置.md) |
| `~/.ssh/config` | 当前用户 SSH 主机别名、用户、端口和密钥选择 | 用户 | 备份后编辑；权限不应允许其他用户写入 | `ssh -G 别名` 查看展开配置；再连接测试 | [第 71 章](第71章-SSH和scp.md) |
| `~/.ssh/authorized_keys` | 允许登录当前账号的 SSH 公钥列表 | 该用户/管理员 | 一行一个公钥；备份应同样受限；不要放私钥 | owner 正确，文件通常 600、目录 700；查看 ssh 服务日志并登录复测 | [第 71 章](第71章-SSH和scp.md) |
| `~/.ssh/known_hosts` | 已确认的远端主机公钥 | ssh 客户端自动记录/用户管理 | 指纹变化先独立核对；确认后用 `ssh-keygen -R 主机` 删除单项 | 重新连接并与可信指纹核对 | [第 71 章](第71章-SSH和scp.md) |
| `/etc/ssh/sshd_config`、`sshd_config.d/*.conf` | SSH 服务端监听、认证等策略 | OpenSSH 包/管理员 | 先备份并保留现有远程会话；优先独立片段；不要先关掉唯一登录方式 | `sudo sshd -t`；reload 后开新会话验证，再关闭旧会话 | [第 71 章](第71章-SSH和scp.md) |
| `/etc/ufw/` | ufw 后端规则和状态文件 | **ufw 命令管理** | 日常不要直接改生成规则；用 `ufw allow/deny/delete`，变更前记录状态 | `sudo ufw status verbose/numbered`；从允许的来源实测端口 | [第 72 章](第72章-ufw防火墙.md) |

## 定时任务与维护

| 路径 | 作用 | 谁生成/管理 | 修改方式与备份 | 检查/生效 | 对应章节 |
|---|---|---|---|---|---|
| 用户 crontab（由 `crontab -e` 管理） | 当前用户的五字段定时任务 | cron/用户 | **不要直接编辑 spool 文件**；用 `crontab -l` 导出备份、`crontab -e` 修改 | `crontab -l`；查看 cron/journal 和任务自己的日志 | [第 77 章](第77章-定时任务cron和systemd-timer.md) |
| `/etc/crontab` | 系统 crontab，五个时间字段后还有“用户”字段 | 系统包/管理员 | 修改前 `cp -a`；不要和用户 crontab 的字段数混淆 | 检查字段、绝对路径、权限和日志；用短周期测试后恢复 | [第 77 章](第77章-定时任务cron和systemd-timer.md) |
| `/etc/cron.d/*` | 软件包或管理员的独立系统 cron 任务 | 软件包/管理员 | 独立文件便于管理；同样包含用户字段；备份管理员文件 | 检查 owner/mode、完整命令路径和日志 | [第 77 章](第77章-定时任务cron和systemd-timer.md) |
| 备份目录与归档文件 | 保存可恢复的数据和配置，不是固定系统路径 | 管理员/备份任务 | 不能只放在原盘；记录包含范围、保留策略和加密要求 | `tar -tzf` 检查目录；定期在隔离位置做恢复演练 | [第 79 章](第79章-日常维护更新备份和巡检.md) |

## WSL 与 Windows 侧配置

![WSL 两层配置与生效范围](images/appC-06-WSL配置.png)

*图 C-6　`.wslconfig` 管 WSL 2 虚拟机，`wsl.conf` 管单个发行版*

| 路径 | 作用 | 谁生成/管理 | 修改方式与备份 | 检查/生效 | 对应章节 |
|---|---|---|---|---|---|
| `/etc/wsl.conf` | 单个 WSL 发行版的启动、互操作、自动挂载、主机名和生成文件设置 | 发行版管理员 | `sudo cp -a /etc/wsl.conf /etc/wsl.conf.bak` 后编辑；键名和 section 要准确 | 在 PowerShell 执行 `wsl --shutdown` 后重开；检查主机名、挂载和生成文件 | [第 6 章](第06章-配置和备份练习环境.md) |
| `%UserProfile%\.wslconfig` | Windows 用户下所有 WSL 2 发行版共享的虚拟机资源、swap 和网络模式 | Windows 用户 | 在 Windows 侧创建/备份；它不放在 Ubuntu `/etc` 中 | PowerShell `wsl --shutdown` 后重开；用 `wsl -l -v`、Ubuntu 内存/swap/网络命令核对 | [第 6、59、62 章](第59章-swap交换空间.md) |
| `ext4.vhdx` | WSL 发行版的 Linux 虚拟磁盘数据 | WSL 管理；位置由发行版注册信息决定 | **不要在 WSL 运行时复制或直接编辑**；用 `wsl --export`、`wsl --manage` 等受支持流程 | 先 shutdown；备份后验证导出文件，操作后启动并检查文件系统 | [第 50 章](第50章-WSL虚拟磁盘.md) |

## 常见陷阱

- **看到文本就直接编辑**：`/etc/passwd`、`/etc/shadow`、`/etc/sudoers`、cron spool 和 ufw 生成规则都有专用管理入口。
- **改错层次**：改 `/run` 的生成文件不会持久；改 `/usr/lib/systemd/system` 会被包升级覆盖；管理员 override 应放 `/etc`。
- **把 WSL 两个文件混为一谈**：`/etc/wsl.conf` 只管一个发行版；Windows `%UserProfile%\.wslconfig` 管共享 WSL 2 虚拟机。
- **直接改 WSL 自动生成文件**：默认情况下 `/etc/hosts` 和 `/etc/resolv.conf` 会重建。先决定是否关闭生成，再设计替代内容和恢复路径。
- **没有保留权限的备份**：sudoers、SSH 私钥、shadow 等机密备份若变成普通用户可读，会制造新漏洞。使用 `cp -a` 并检查 mode。
- **语法检查后就宣布成功**：`nginx -t`、`netplan generate`、`visudo -c` 只验证各自范围。还要查服务状态、日志、端口和业务内容。
- **远程改网络或 SSH 不留旧会话**：应保留可回滚连接，优先使用 `netplan try`，并用新会话验收后再退出旧会话。
- **备份与原文件放在唯一故障域**：本机同目录 `.bak` 适合快速回滚，不等于完整备份。重要数据仍需异机副本和恢复演练。

## 配置找不到时

先用软件自己的合并视图，而不是猜路径：

```bash
systemctl cat 服务
nginx -T
netplan get
apt-config dump
ssh -G 主机别名
findmnt --verify
```

再用包数据库确认默认文件来自哪个包：`dpkg -S 路径`。如果文件由运行时生成，查生成它的服务或上层配置，不要把生成结果当成唯一源配置。
