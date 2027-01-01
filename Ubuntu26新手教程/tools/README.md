# 写作工具

沙箱重置后按下面的步骤重建环境（路径都在 `/projects/sandbox/.tools/`）。

| 用途 | 重建方法 |
|---|---|
| 中文字体 | 从 github.com/notofonts/noto-cjk 下载 `Sans/SubsetOTF/SC/NotoSansSC-Regular.otf`、`-Bold.otf` 到 `.tools/home/.fonts/`，运行截图命令时设 `HOME=/projects/sandbox/.tools/home` |
| Ubuntu 26.04 根文件系统 | 下载 `https://cdimage.ubuntu.com/ubuntu-base/releases/26.04/release/ubuntu-base-26.04.1-base-amd64.tar.gz` 解压到 `.tools/u2604`；`chown -R 0:0 u2604/var/cache/apt u2604/var/lib/apt`；在 `u2604/etc/passwd`、`group` 里加用户 zhang（uid 1000），建 `/home/zhang` |
| 运行命令 | `tools/run.sh '命令'` 以 root 运行（apt 要加 `-o APT::Sandbox::User=root`）；`tools/urun.sh '命令'` 以 zhang 运行，主机名 ZHANG-PC（两个脚本复制到 `.tools/` 下使用） |
| Mermaid | `cd .tools/mm && npm i mermaid@11` |

| 脚本 | 作用 |
|---|---|
| `python3 tools/check.py 01` | 检查第 1 章骨架顺序、图片是否存在、常见问题五要素、参考答案前空行 |
| `cd tools/fig && node mmshot.mjs ch01` | 把 `fig/mmd/ch01-*.mmd`（Mermaid 流程图源文件）渲染成 `docs/images/` 下的 PNG，报语法错误，宽度超过 700 像素报警 |
| `cd tools/fig && node shot.mjs ch01` | 把 `fig/src/ch01-*.html` 截图到 `docs/images/` |

实测的限制：根文件系统里没有 systemd、没有真实的 sudo 权限，内核是宿主机的；WSL 自身（`wsl.exe`、Windows 端操作）无法实测，正文标「⚠ 未实机验证」。

流程图不直接写在 MD 里：GitHub 显示 Mermaid 要从 `viewscreen.githubusercontent.com` 加载渲染器，国内网络经常加载失败，只显示 “Unable to render rich display”。所以流程图和示意图一样，都生成 PNG 放进 `docs/images/`，文件名序号和正文图号一致。
