# 实测工具（沙箱用，读者不需要）

沙箱重置后按下面重建，然后把本目录脚本复制到 `/projects/sandbox/.tools/`（`mssql-run.sh` 放到 `.tools/mssql/run.sh`）。

| 东西 | 重建方法 |
|---|---|
| .NET 10 SDK | 从 `builds.dotnet.microsoft.com/dotnet/release-metadata/10.0/releases.json` 取 linux-x64 tar.gz，解到 `.tools/dotnet10`；`env.sh` 设 HOME 到 `.tools/home` |
| SQL Server 2022 | 从 `mcr.microsoft.com/v2/mssql/server/manifests/2022-latest` 取 3 个 zstd 层，curl 下载，用 pip 装的 `zstandard` 解压到 `.tools/mssql/rootfs`；`run.sh` 用 bwrap `--unshare-user` 运行，sa 密码 `Sa#WeCom2026`，共享宿主网络 |
| 中文字体 | Noto Sans SC 放 `.tools/home/.fonts/NotoSansSC.ttf`（PDF 和 Mermaid 检查用） |

| 脚本 | 用途 |
|---|---|
| `withdb.sh 脚本` | 后台启动 SQL Server（可用 `INIT_SQL=xx.sql` 先执行建库脚本），就绪后在宿主执行脚本，最后关库。全部在一次命令里完成，后台进程跨命令会被回收 |
| `t2.sh` | 复制 `code/ch02/WeComLogin` 到临时目录，`Server=.` 换成 `127.0.0.1`，可选 `PRE=改坏脚本`，`dotnet run` 后执行 `TESTS=测试脚本`（默认 tests.sh） |
| `pre/*.sh` | 第 2 章"改坏一处"的各个变体 |
| `pdf-build.mjs` | Markdown → PDF，同时检查 Mermaid 能否渲染（需 marked、mermaid、playwright-core） |

## 2026-12-22 改为直接连真实服务器之后

- 教程代码默认连 `https://qyapi.weixin.qq.com`、`https://open.weixin.qq.com`；CorpID 等开发时在用户机密里（沙箱里 `dotnet user-secrets set` 写的是编造的 `wwabc1234567890`，真实服务器回答 40013）。
- `tools/mock/WeComMock/` 是验证代码逻辑用的测试程序（授权页 + gettoken / getuserinfo / user/get / department/get，按官方返回格式），**不是教程内容**。`tm.sh` 启动它（端口 5090）；`t2.sh` 加 `MOCK=1` 时用环境变量 `WeCom__ApiBase` 等把网站指向它（环境变量优先于 appsettings 和用户机密）。
- 正文里"测试工具验证"的结果都出自这里；"真实服务器实测"出自不加 `MOCK` 的运行。
- 回归：`withdb.sh fullA.sh`（真实服务器 + 数据库），`NOSITE=1 withdb.sh tm.sh fullB.sh`（测试工具），各约 2 分钟。
