# 工具说明

| 文件 | 作用 |
|---|---|
| WRITING.md | 写作规则（每章结构、写法、配图、检查步骤） |
| fig/common.css | 界面示意图公共样式（沿用 Teams 世纪互联版教程） |
| fig/src/*.html | 每张图的 HTML 源文件 |
| shot.sh / fig/shot.mjs | 把 HTML 截图成 docs/images/*.png：`bash tools/shot.sh ch05` |
| check.py | 检查正文结构、图片、图注、链接、缺字：`python3 tools/check.py 第05章` |
| mm.sh / mmcheck.mjs | 检查 Mermaid 图能否渲染、宽度是否超过 700：`bash tools/mm.sh docs/第05章-*.md` |
| linkcheck.py | 检查外部链接是否真实存在：`python3 tools/linkcheck.py 第05章` |
| readme.py | 更新 README 目录链接和进度表 |
| toc.py | 按正文标题重新生成 详细目录.md |
| apxE.py | 按各章实际引用重新生成附录 E |

## 环境重建（沙箱重置后）

- 中文字体：把 Noto Sans SC（`NotoSansSC-Regular.otf`、`NotoSansSC-Bold.otf`，来自 github.com/notofonts/noto-cjk 的 Sans/SubsetOTF/SC）放到 `/projects/sandbox/.tools/home/.fonts/`。
- 浏览器：`/inner_container/opt/playwright/chromium_headless_shell-1232/` 下的 chrome-headless-shell；playwright-core 用全局 `@playwright/mcp` 自带的那份（shot.sh 已写好路径）。
- 等宽字体：`NotoSansMono-Regular.ttf`（github.com/notofonts/notofonts.github.io 的 fonts/NotoSansMono/hinted/ttf）也放到同一目录，命令窗口示意图用。
- Mermaid：`cd /projects/sandbox/.tools/mm && npm i mermaid@11`。
- fontTools（check.py 检查缺字用）：`pip install --target /projects/sandbox/.tools/py fonttools`。

## 一键检查脚本的测试（code/M365安装检查）

- PowerShell 7：从 github.com/PowerShell/PowerShell 下载 linux-x64 tar.gz 解压到 `/projects/sandbox/.tools/pwsh`。
- 用 `-DsregFile` 输入保存好的 dsregcmd 输出测试判断逻辑（Linux 上 Windows 相关检查会显示「跳过」）。
- 兼容性：PSScriptAnalyzer 的 PSUseCompatibleSyntax（5.1）、PSUseCompatibleCommands / PSUseCompatibleTypes（Windows PowerShell 5.1 配置文件）。
- 文件编码：`.ps1` 必须是 UTF-8 带 BOM + CRLF（Windows PowerShell 5.1 才能正确读中文）；`.cmd` 只用 ASCII + CRLF。改完重新打包 `code/M365安装检查.zip`。
