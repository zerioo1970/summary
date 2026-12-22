# 实测工具

教程里的输出都由这些脚本在 Linux 沙箱中实测得到。沙箱重置后按下面步骤重建（工作目录 `/projects/sandbox/.tools`）。

| 文件 | 作用 |
|---|---|
| `env.sh` | .NET 10 SDK 路径（`.tools/dotnet10`）和 HOME 等环境变量 |
| `run.sh NN t/chNN.mjs` | 把 `code/chNN` 复制进工作项目 `w/WebApiStudy`，编译、启动网站、运行测试脚本、停止。环境变量 `URLS` 指定监听地址（第 30 章起用 `http://localhost:5080;http://localhost:5081`）；`NOCOPY=1` 时不复制，用于测试改坏的 Program.cs。各章依次运行（工作项目会累积前面各章的文件） |
| `vprog.sh 某Program.cs 路径...` | 用指定的 Program.cs 启动网站，打印每个路径的状态码 |
| `lib.mjs` | Playwright（无头 Chromium）公共函数：打开页面并收集 console / 报错 / 对话框，截图 |
| `check.py NN` | 核对 `docs/chNN-*.md` 中带路径注释的代码块与 `code/chNN/` 文件逐字一致，图片存在 |
| `render.py tpl/第NN章-标题.md docs/第NN章-标题.md` | 第 27 章起的正文由模板渲染：模板里单独一行 `{{chNN/路径}}` 会替换成该代码文件的完整内容 |
| `mmcheck.mjs` | 用 mermaid.parse 校验 docs 下全部 Mermaid 图（需要先下载 mermaid.min.js 到 .tools） |
| `tpl/` | 第 27–40 章正文的模板，文件名和 docs/ 下的正文相同 |
| `readme.py` | 按 docs 下已有章节更新 README 进度表和目录链接 |
| `t/chNN.mjs` | 各章测试脚本；`t/principles.mjs`（微任务顺序、模块只运行一次、async、布局计算、UTF-8）、`t/multipart.mjs`（抓 multipart 请求体原文）、`t/ch34s.mjs`（SameSite 对照，`MODE=Lax/None`）是补充原理时用的 |
| `fig/` | 示意图：`src/*.html` 用 `common.css` 画，`node figshot.mjs [文件名前缀]` 截成 `docs/images/*.png` |
| `patch1.py` / `patch2.py` | 补充原理时对第 3–26 章正文、第 28–36 章模板做的修改（记录用，已执行过，不要重复运行） |

重建步骤：

1. 下载 .NET SDK 10.0.405 的 linux-x64 tar.gz，解压到 `.tools/dotnet10`。
2. `source env.sh && mkdir -p w && cd w && dotnet new web -n WebApiStudy -o WebApiStudy`。
3. 中文字体：Noto Sans SC 放到 `.tools/home/.fonts`（HOME 指向 `.tools/home`）。
4. 浏览器使用沙箱自带的 chrome-headless-shell（路径写在 lib.mjs），playwright-core 来自全局安装的 @playwright/mcp。
