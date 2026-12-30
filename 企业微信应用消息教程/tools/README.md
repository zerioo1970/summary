# tools：写作和实测工具（读者不需要看）

先读 [WRITING.md](WRITING.md)。

| 文件 | 作用 |
|---|---|
| `mock_wecom.py` + `mock/` | 模拟企业微信服务端（gettoken、message/send、message/recall、media/upload），规则见 `mock/h_50_message.py` 开头 |
| `run.sh` | 复制项目、把接口地址换成模拟接口、运行；`REAL=1` 连真实服务器 |
| `dbrun.sh` | 在沙箱 SQL Server 2022 上重建 `WeComDemo` 库、执行脚本、运行项目、查询结果 |
| `render.py` | 把 `tpl/chNN-slug.md` 渲染成 `docs/chNN-slug.md`（注入 `code/` 里的代码） |
| `doc.py` | 下载官方文档正文：`python3 doc.py 90236` |
| `fig/` | 配图：`src/*.html` → `node shot.mjs ../../docs/images 前缀` |

沙箱环境（会被重置，重置后按下面重建）：

- .NET 10 SDK：`dotnet-install.sh --channel 10.0 --install-dir /projects/sandbox/.tools/dotnet10`，环境变量见 `/projects/sandbox/.tools/env.sh`（`HOME`、`DOTNET_CLI_HOME` 指向 `/projects/sandbox/.tools/home`）。
- 中文字体：Noto Sans SC 放 `/projects/sandbox/.tools/home/.fonts`（github.com/google/fonts 的 `ofl/notosanssc`）。
- SQL Server 2022：`/projects/sandbox/.tools/mssql`（镜像层从 mcr.microsoft.com 下载、解压成根文件系统，bwrap `--unshare-user` 运行），重建方法见该目录的 README.md。
- 截图用无头 Chromium：`/inner_container/opt/playwright/chromium_headless_shell-1232/…`，playwright-core 来自全局 `@playwright/mcp`。
