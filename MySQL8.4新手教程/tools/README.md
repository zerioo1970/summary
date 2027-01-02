# 写作工具

沙箱重置后按下面的步骤重建环境（路径都在 `/projects/sandbox/.tools/`）。后台进程在两次工具调用之间会被回收，所以 MySQL 的启动、运行、关闭都在 `db.sh` 这一条命令里完成。

| 用途 | 重建方法 |
|---|---|
| MySQL 8.4.13 | 下载 `https://cdn.mysql.com/Downloads/MySQL-8.4/mysql-8.4.13-linux-glibc2.28-x86_64-minimal.tar.xz`，解压后改名为 `.tools/mysql84` |
| mysqld 缺的库 | 写作环境是 Amazon Linux 2023，缺 `libaio.so.1`、`libnuma.so.1`：从 Ubuntu jammy 的 `libaio1_0.3.112-13build1_amd64.deb`、`libnuma1_2.0.14-3ubuntu2_amd64.deb` 里取出 .so 放到 `.tools/lib`（deb 的 data.tar 是 zstd 压缩，用 `pip install --target .tools/pylib zstandard` 解） |
| 中文字体 | 从 github.com/notofonts/noto-cjk 下载 `Sans/SubsetOTF/SC/NotoSansSC-Regular.otf`、`-Bold.otf`，从 dejavu-fonts 2.37 发布包取 `DejaVuSansMono.ttf`、`-Bold.ttf`，都放到 `.tools/home/.fonts/`；截图时设 `HOME=/projects/sandbox/.tools/home` |
| Mermaid | `cd .tools/mm && npm i mermaid@11` |

| 脚本 | 作用 |
|---|---|
| `bash tools/db.sh tools/ch01/s2.txt` | 启动 MySQL（第一次运行时初始化数据目录 `.tools/data84`，root 密码设为 `Root#2026`，和读者电脑一致），在伪终端里逐行运行会话文件，打印和真实终端一样的输出，然后关闭 MySQL |
| `tools/sess.py` | 会话文件格式：`$ mysql -u root -p` 开始一个客户端，`pw 密码` 回答密码提示，其余行原样输入给 `mysql>`，`#` 开头是注释 |
| `python3 tools/check.py 01` | 检查第 1 章的骨架顺序、图片、图号和图注、常见问题五要素、参考答案前空行、禁用词 |
| `python3 tools/renum.py 03` | 按图在正文里出现的顺序重排第 3 章的图片文件序号（PNG、HTML、Mermaid 源文件一起改名）；check.py 要求文件序号等于图号 |
| `cd tools/fig && HOME=/projects/sandbox/.tools/home node shot.mjs ch01` | 把 `fig/src/ch01-*.html`（示意图源文件）截图到 `docs/images/` |
| `cd tools/fig && HOME=/projects/sandbox/.tools/home node mmshot.mjs ch01` | 把 `fig/mmd/ch01-*.mmd`（Mermaid 流程图源文件）渲染成 PNG，宽度超过 700 像素报警 |

流程图不直接写在 MD 里：GitHub 显示 Mermaid 要从 `viewscreen.githubusercontent.com` 加载渲染器，国内网络经常加载失败，只显示 “Unable to render rich display”。所以流程图也生成 PNG。

输出整理规则：

- 写作环境是 Linux，客户端的 `\s` 第一行显示 `for Linux`，Windows 上是 `for Win64`；`Connection:` 行写作环境是 `127.0.0.1 via TCP/IP`，Windows 上是 `localhost via TCP/IP`。正文保留实测输出并说明差别。
- 会话里的命令提示符统一显示为 `PS C:\Users\zhang>`。
- Windows 安装、服务窗口、DBeaver 界面无法实测，用 HTML 画示意图，正文标注「⚠ 未实机验证」。

## Ubuntu 26.04 上的 MySQL（第 3 章）

| 用途 | 做法 |
|---|---|
| 根文件系统 | `https://cdimage.ubuntu.com/ubuntu-base/releases/26.04/release/ubuntu-base-26.04.1-base-amd64.tar.gz` 解压到 `.tools/u2604`，复制宿主的 `/etc/resolv.conf` |
| 运行 apt | `tools/ub.sh '命令'`：bwrap 用户命名空间（只映射 root），宿主 /proc 只读绑入；apt 要加 `-o APT::Sandbox::User=root -o Dir::Cache::Archives=/tmp/arch/`（先 `mkdir -p /tmp/arch/partial`） |
| 装 mysql-server | 用户命名空间里建不了 mysql 用户、chown 不了：先手工往 /etc/passwd、group、shadow、gshadow 加 mysql（uid/gid 101），`apt install mysql-server` 解包后 postinst 会失败 |
| 完成配置 | `tools/cr.sh '命令'` 用真正的 chroot（能 chown，但没有 CAP_SETGID，dpkg 自己会失败）；根文件系统里 uutils 链接改指向 gnu* 版（没有 /proc 会崩溃）；`/usr/local/sbin/mysqld` 包装脚本把 `--user=mysql` 换成 root；直接运行 `/var/lib/dpkg/info/mysql-server.postinst configure` 完成初始化（auth_socket 等都是软件包原样做的） |
| 运行会话 | `tools/ubdb.sh 会话文件`：启动 chroot 里的 mysqld、运行、关闭；`mysqld.cnf` 的 `user = mysql` 在写作环境里改成了 root（原文件见 `tools/ch03/mysqld.cnf.orig`）；`TCP=1` 让 `mysql -u root -p` 走 TCP，模拟非 root 用户被 auth_socket 拒绝 |
