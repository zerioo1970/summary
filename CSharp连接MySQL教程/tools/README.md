# 写作工具

沙箱重置后按下面的步骤重建环境（路径都在 `/projects/sandbox/.tools/`）。后台进程在两次工具调用之间会被回收，所以 MySQL 的启动、运行、关闭都在 `db.sh` 这一条命令里完成。

| 用途 | 重建方法 |
|---|---|
| MySQL 8.4.13 | 下载 `https://cdn.mysql.com/Downloads/MySQL-8.4/mysql-8.4.13-linux-glibc2.28-x86_64-minimal.tar.xz`，解压后改名为 `.tools/mysql84` |
| mysqld 缺的库 | 写作环境缺 `libaio.so.1`、`libnuma.so.1`：从 Ubuntu jammy 的 `libaio1_0.3.112-13build1_amd64.deb`、`libnuma1_2.0.14-3ubuntu2_amd64.deb` 里取出 .so 放到 `.tools/lib`（deb 的 data.tar 是 zstd 压缩，用 `pip install --target .tools/pylib zstandard` 解） |
| .NET | 写作环境自带 .NET 8 SDK；`HOME`、`DOTNET_CLI_HOME` 要设到 `.tools/home`（cs.sh 已设置）。MySql.Data 26.10.0 和 MySqlConnector 3.1.1 都同时支持 .NET Framework 4.8 和 .NET 8，驱动行为用 .NET 8 实测 |
| 中文字体 | 从 github.com/notofonts/noto-cjk 下载 `Sans/SubsetOTF/SC/NotoSansSC-Regular.otf`、`-Bold.otf`，从 dejavu-fonts 2.37 发布包取 `DejaVuSansMono.ttf`、`-Bold.ttf`，都放到 `.tools/home/.fonts/` |
| Mermaid | `cd .tools/mm && npm i mermaid@11` |

| 脚本 | 作用 |
|---|---|
| `bash tools/db.sh tools/ch02/s1.txt` | 启动 MySQL（第一次运行时初始化数据目录 `.tools/data84`，root 密码 `Root#2026`），运行会话文件（`*.txt`，格式见 `sess.py`）或 bash 脚本（`*.sh`），然后关闭 MySQL |
| `bash tools/cs.sh code/ch05/Ch05Demo` | 把项目里的 `*.cs` 和 `App.config` 复制到 `.tools/cs/项目名/`，`192.168.1.60` 换成 `127.0.0.1`，用 .NET 8 + `LangVersion 7.3`（.NET Framework 4.8 项目默认的 C# 版本）编译，启动 MySQL 运行。`SED='s/旧/新/'` 运行前临时改代码（演示改错一处），`IN='输入\n'` 提供键盘输入，`NODB=1` 不启动 MySQL |
| `python3 tools/check.py 01` | 检查第 1 章的骨架顺序、图片、图号和图注、常见问题五要素、参考答案前空行、禁用词，以及正文代码块（第一行是 `// code/…` 注释的）和 `code/` 下文件是否逐字一致 |
| `python3 tools/readme.py` | 按 `docs/` 里已有的章节更新 README 目录链接和进度表 |
| `cd tools/fig && HOME=/projects/sandbox/.tools/home node shot.mjs ch01` | 把 `fig/src/ch01-*.html` 截图到 `docs/images/` |
| `cd tools/fig && HOME=/projects/sandbox/.tools/home node mmshot.mjs ch01` | 把 `fig/mmd/ch01-*.mmd` 渲染成 PNG（GitHub 的 Mermaid 渲染在国内经常加载失败，所以流程图也用图片） |

输出整理规则：

- 写作环境的 MySQL 在本机，报错里的客户端地址显示为 `'app_invoice'@'localhost'`；读者从另一台电脑连接时显示为电脑的 IP，例如 `'app_invoice'@'192.168.1.23'`。正文按读者环境写，并说明这一点。
- 异常的堆栈跟踪只保留前几行；.NET 8 和 .NET Framework 的堆栈行不完全相同，异常类型和 Message 相同。
- Visual Studio、`App.config` 在 .NET Framework 里的读取、WebForm、IIS 无法实测，标注「⚠ 未实机验证」。
