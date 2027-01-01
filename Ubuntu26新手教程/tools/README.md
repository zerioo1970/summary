# 写作工具

沙箱重置后按下面的步骤重建环境（路径都在 `/projects/sandbox/.tools/`）。

| 用途 | 重建方法 |
|---|---|
| 中文字体 | 从 github.com/notofonts/noto-cjk 下载 `Sans/SubsetOTF/SC/NotoSansSC-Regular.otf`、`-Bold.otf` 到 `.tools/home/.fonts/`，运行截图命令时设 `HOME=/projects/sandbox/.tools/home`；等宽字体从 github.com/dejavu-fonts/dejavu-fonts 的 version_2_37 发布包取 `DejaVuSansMono.ttf`、`-Bold.ttf` 放同一目录 |
| Ubuntu 26.04 根文件系统 | 运行 `tools/setup-rootfs.sh`：下载 Ubuntu 官方 WSL 安装包 `ubuntu-26.04.1-wsl-amd64.wsl`（418 MB，读者 `wsl --install Ubuntu-26.04` 装的就是它，脚本会核对 SHA256），解压到 `.tools/u2604`，按 `/usr/lib/wsl/wsl-setup` 的做法建用户 zhang（加入 adm,cdrom,sudo,dip,plugdev），建设备文件和 urun 的家目录，`apt update` |
| 运行命令 | `tools/run.sh '命令'` 以 root 运行（apt 要加 `-o APT::Sandbox::User=root`）；`tools/urun.sh '命令'` 以 zhang 运行，主机名 ZHANG-PC（两个脚本复制到 `.tools/` 下使用） |
| Mermaid | `cd .tools/mm && npm i mermaid@11` |

| 脚本 | 作用 |
|---|---|
| `python3 tools/check.py 01` | 检查第 1 章骨架顺序、图片是否存在、常见问题五要素、参考答案前空行 |
| `cd tools/fig && node mmshot.mjs ch01` | 把 `fig/mmd/ch01-*.mmd`（Mermaid 流程图源文件）渲染成 `docs/images/` 下的 PNG，报语法错误，宽度超过 700 像素报警 |
| `cd tools/fig && node shot.mjs ch01` | 把 `fig/src/ch01-*.html` 截图到 `docs/images/` |

实测的限制：根文件系统里没有 systemd、没有真实的 sudo 权限，内核是宿主机的；WSL 自身（`wsl.exe`、Windows 端操作）无法实测，正文标「⚠ 未实机验证」。

流程图不直接写在 MD 里：GitHub 显示 Mermaid 要从 `viewscreen.githubusercontent.com` 加载渲染器，国内网络经常加载失败，只显示 “Unable to render rich display”。所以流程图和示意图一样，都生成 PNG 放进 `docs/images/`，文件名序号和正文图号一致。

## 三个运行脚本的区别（第 3 章起）

| 脚本 | 方式 | 能用来演示 | 不能用来演示 |
|---|---|---|---|
| `run.sh` | bwrap，root | apt 安装、系统级查询 | 文件属主（属组会显示成 nogroup） |
| `urun.sh` | bwrap，用户命名空间里的 zhang，`--cap-drop ALL`，家目录是 `.tools/uhome` | uutils 版命令的输出和报错、普通用户被拒绝的报错（用 `EXTRA="--ro-bind 权限000的文件 /etc/shadow"` 盖住目标） | 文件属主（宿主 root 的文件显示为 zhang） |
| `crun.sh` | 真正的 chroot + `setpriv --reuid=1000` | 真实的属主、属组、权限检查 | uutils 版命令（没有 /proc 会崩溃，只能用 gnuls、gnucat 等 GNU 版）；新建文件的属组（沙箱没有 CAP_SETGID） |

输出整理规则：写作环境的文件系统带 SELinux 标签，`ls -l` 的权限后面会多一个 `.` 或 `+`，WSL 里没有，正文里去掉；终端里 `ls` 按列显示，用 `script -qc "ls" /dev/null | tr -d "\r" | expand` 取得和终端一样的格式（`COLUMNS=80`）。测量命令见 `tools/chNN/measure.sh`。

## 多用户和 root 操作的实测（第 31 章起）

| 脚本 | 作用 |
|---|---|
| `rrun.sh '命令'` | 真正的 chroot，以 root 运行，文件属主真实，可以 adduser、chown。需要先在根文件系统里建 `/opt/gnushim`（把 `/usr/bin/gnu*` 链接成去掉 gnu 前缀的名字，因为没有 /proc 时 uutils 会崩溃）：`for g in $R/usr/bin/gnu*; do b=$(basename $g); ln -sf /usr/bin/$b $R/opt/gnushim/${b#gnu}; done` |
| `asrun.sh UID '命令'`、`trun.sh UID < 命令清单` | 以指定 UID 按真实权限运行；trun 打印成「提示符 + 命令 + 输出」的样子。进程的组固定是宿主的 64321：演示「在某个组里」时，用 `groupadd -g 64321 组名` 临时给它起名 |
| `restore-users.sh` | 把账号文件恢复成 `work/etcbak` 里的原样（第一次使用前 `cp -a $R/etc/{passwd,group,shadow,gshadow,subuid,subgid} work/etcbak/`），删掉练习用户的家目录 |

限制：写作环境没有 CAP_SETGID，`su`、`sudo`（nosuid）、普通用户运行 `passwd` 都无法实测；`deluser --remove-home` 需要 /proc/mounts，也无法运行。
