# 实测工具

本目录的脚本用来在 Ubuntu 26.04.1 官方根文件系统里运行教程中的命令，得到正文里的输出。读者不需要它们。

| 文件 | 作用 |
|---|---|
| `ns.py` | 用用户命名空间进入根文件系统（2026-12 起沙箱去掉了 CAP_SYS_ADMIN，bwrap 不能再挂载，改用它）。映射 uid 0–65535，独立的挂载、主机名、PID 命名空间；默认独立网络（只有 lo），`--net` 用宿主机网络。PID 命名空间里 1 号进程退出时，后台的 nginx、dotnet 一起结束 |
| `u.sh` | 调用 `ns.py`，以 root 逐行执行一个命令清单，输出 `$ 命令` 和结果。默认独立网络（ufw、端口类示例都安全）；`NET=1` 用宿主机网络（apt 下载时）。以 `#` 开头的行照常执行但不显示，用来做准备和清理。`UROOT=目录` 换一个根文件系统 |
| `cmds/lib.sh` | 复制到根文件系统的 `/opt/lib.sh`，提供 `start_api`、`stop_api`：以 www-data 后台运行 PriceApi（用 `setpriv`，`$!` 就是 dotnet 的进程号，能准确停止）。`URLS=http://127.0.0.1:5081 Instance=2 start_api` 启动第二份 |
| `brun.sh`、`browse.mjs` | 宿主机网络里启动 nginx 和 PriceApi，用无头 Chromium 打开页面（`*.price.test` 解析到 127.0.0.1，忽略证书错误），输出控制台消息和请求，可截图。第 13、19 章用 |
| `shotrun.sh` | 宿主机网络里启动 nginx 后用 `shot.mjs` 截图 |
| `pty_run.py` | 在真实终端（pty）里按"剧本"驱动交互式命令，用来实测 ssh 首次连接提示、输入密码、scp 进度等。剧本是 JSON：`setup` 是进入沙箱后先执行的命令，`steps` 是"等待出现的文字 → 要输入的内容"列表 |
| `screen_run.py` | 用 pyte 模拟 80×24 终端驱动 nano 这类全屏程序，在指定时刻输出整屏文字（第 6 章 nano 画面）。需要 `pip install --target=/projects/sandbox/.tools/pylib pyte`，运行时设 `PYTHONPATH=/projects/sandbox/.tools/pylib` |
| `cmds/` | 各章用到的命令清单（`.txt` 给 `u.sh`，`.json` 给 `pty_run.py`） |
| `shot.mjs` | 用无头 Chromium 截取网页，生成 `docs/images/` 里的截图 |
| `mmdcheck.mjs` | 检查 `docs/*.md` 里的 Mermaid 图能否被解析：`node tools/mmdcheck.mjs docs/*.md` |

## 在新的 Linux 沙箱里重建

```bash
# 1. 解包 Ubuntu 26.04.1 根文件系统
mkdir -p /projects/sandbox/.tools/u2604 && cd /projects/sandbox/.tools
curl -sSLo ub.tar.gz https://cdimage.ubuntu.com/ubuntu-base/releases/26.04.1/release/ubuntu-base-26.04.1-base-amd64.tar.gz
tar -xzf ub.tar.gz -C u2604

# 2. 在根文件系统里装软件、建用户 ubuntu（密码 Abc12345）和主机密钥（在 Nginx教程/tools 目录执行）
printf '%s\n' 'echo "APT::Sandbox::User \"root\";" > /etc/apt/apt.conf.d/99sandbox' \
  'apt-get update -qq' \
  'DEBIAN_FRONTEND=noninteractive apt-get install -y -qq nginx curl ca-certificates openssh-server openssh-client ufw iproute2 procps sudo nano less tree' \
  'useradd -m -s /bin/bash -G sudo ubuntu; echo "ubuntu:Abc12345" | chpasswd; ssh-keygen -A; echo web01 > /etc/hostname' > /tmp/i.txt
bash u.sh /tmp/i.txt

# 3. 截图和 Mermaid 检查需要的 Node 包与中文字体
mkdir -p /projects/sandbox/.tools/pw && cd /projects/sandbox/.tools/pw && npm init -y && npm i playwright-core mermaid
mkdir -p /projects/sandbox/.tools/home/.fonts && curl -sSLo /projects/sandbox/.tools/home/.fonts/NotoSansSC.ttf \
  "https://github.com/google/fonts/raw/main/ofl/notosanssc/NotoSansSC%5Bwght%5D.ttf"
```

第 9 章起截图改用 `bash shotrun.sh 网址 输出 宽 高`。第 3 章截图时的旧方法（bwrap，现已不可用）：

```bash
R=/projects/sandbox/.tools/u2604
bwrap --die-with-parent --bind $R / --dev /dev --proc /proc --tmpfs /run --tmpfs /tmp /usr/sbin/nginx -g 'daemon off;' &
sleep 1; HOME=/projects/sandbox/.tools/home node shot.mjs http://127.0.0.1/ ../docs/images/ch03-欢迎页.png 900 420
kill %1
```

ssh 类剧本模拟"Windows 连服务器"：在独立网络里给回环网卡加上 `192.168.1.50`，同一个沙箱里启动 `sshd`，root 用户扮演 Windows 上的你（提示符设成 `PS C:\Users\zhang>`），`ubuntu` 用户是服务器上的账号。

## 测试环境的限制

| 限制 | 正文的处理 |
|---|---|
| 宿主机进程带有 no_new_privs 标志，`sudo` 不能提权 | 命令以 root 直接执行，输出与加 `sudo` 相同；sudo 的密码提示标注未实机验证 |
| 没有以 systemd 作为 1 号进程启动 | `systemctl` 的输出标注未实机验证；启动和停止用 `nginx`、`nginx -s stop` 代替 |
| 没有 Windows | `ssh`、`scp`、`ssh-keygen`、`curl.exe` 用 Linux 版同名程序实测，Windows 上的路径写法按 Windows 改写并标注 |
| sshd 和客户端在同一个终端 | 输错密码时 sshd 打出的 `unix_chkpwd` 日志行由 `pty_run.py` 去掉，真实客户端看不到这一行 |

## 第 5、8 章的练习环境

读者在家目录 `~/lab` 里以普通用户运行一个独立的 nginx（`nginx -c ~/lab/xxx.conf`，端口 8080/8081，pid 和日志都在 `~/lab`）。测试时用 `runuser -u ubuntu -- nginx -c /home/ubuntu/lab/xxx.conf`，文件来自 `code/ch05/` 和 `code/ch08/match.conf`。

## 2026-12 重建记录

沙箱曾被部分重置（根文件系统、字体、Node 包丢失，git 对象损坏），重建步骤：

1. 重新解包 ubuntu-base-26.04.1 到 `/projects/sandbox/.tools/u2604`，`touch etc/resolv.conf`，写 `APT::Sandbox::User "root";`；
2. `NET=1 bash u.sh` 安装：`nginx curl ca-certificates iproute2 procps nano less tree openssl apache2-utils python3 sudo aspnetcore-runtime-10.0 dotnet-sdk-10.0 systemd certbot python3-certbot-nginx`，建用户 ubuntu；
3. PriceApi 在根文件系统里用 `dotnet publish` 编译（SDK 10.0.116）；React 在宿主机用 Node 24 打包（`/projects/sandbox/.tools/web/price-web`）；
4. `.tools/pw` 里 `npm i playwright-core mermaid`，字体 NotoSansSC 放 `.tools/home/.fonts`；
5. git 报 `invalid object` 时，重新 `git clone --branch docs/nginx-tutorial --single-branch`，把 `Nginx教程/` 复制过去。

第 22 章的端到端测试用的是另一个全新解包的根文件系统 `u2604-fresh`（`UROOT=` 指定）。测试环境里 `sudo` 不能提权，第 22 章测试时在 `/usr/local/bin/sudo` 放了一个直接执行后面命令的替身，只用于测试。

## 2027-01 再次重建（审校时）

沙箱又被部分重置，并且进一步去掉了 CAP_SETGID（`/proc/self/status` 的 CapEff 里没有第 6 位），用户命名空间里只能把自己的一个 gid 映射成 0。处理办法：

1. `ns.py` 写 `gid_map` 失败时，改为先写 `setgroups` 为 `deny`，再把自己的 gid 映射成 0；
2. 根文件系统里放 `/usr/local/lib/gidshim.so`（源码 `tools/gidshim.c`，`gcc -shared -fPIC -O2 -o gidshim.so gidshim.c -ldl`），`ns.py` 用 `LD_PRELOAD` 加载它：`setgid`、`setgroups`、`initgroups` 假装成功，`chown` 时把非 0 的组改成"不改组"。这样 nginx 切换到 www-data、`setpriv`、`dpkg` 都能正常工作；
3. 解包后执行 `chown -hR :$(id -g) u2604`，否则属组是宿主机 gid 0（没有映射），命名空间里的 root 对这些文件没有 DAC_OVERRIDE，apt 会报 `Permission denied`；
4. 新的网络命名空间里 `lo` 默认是 DOWN，`u.sh` 启动时先执行 `ip link set lo up`。

副作用：命名空间里所有文件的组都显示为 `root`，`ls -l` 的组名一栏和真实服务器不同，正文里按真实服务器写（比如 `ubuntu ubuntu`、`root www-data`）。
