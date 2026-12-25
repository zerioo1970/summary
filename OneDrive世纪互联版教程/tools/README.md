# 写作工具

| 文件 | 作用 | 用法（在 `OneDrive世纪互联版教程/` 下执行） |
|---|---|---|
| `fig/common.css` | 所有示意图共用的样式和图标（SVG，不用 emoji） | 新图在 `fig/src/` 里写 HTML，`<link rel="stylesheet" href="../common.css">` |
| `fig/src/chNN-序号-名.html` | 每张图的源文件。界面示意图的根元素写 `class="fig ui"`，原理图写 `class="fig"` | |
| `fig/shot.mjs` | 把 HTML 截成 `docs/images/同名.png` | `HOME=/projects/sandbox/.tools/home node tools/fig/shot.mjs ch01` |
| `check.py` | 检查一章：标题与文件名、骨架顺序、常见问题五要素、图注、Mermaid 方向、禁用词 | `python3 tools/check.py 01` |
| `mmcheck.mjs` | 在无头浏览器里渲染每个 Mermaid 图，报告失败和宽度 | `HOME=... node tools/mmcheck.mjs docs/第01章-xxx.md` |
| `readme.py` | 按详细目录和已写好的章节，重写 README 的进度和目录 | `python3 tools/readme.py` |

环境（沙箱重置会丢）：
- 中文字体：`/projects/sandbox/.tools/home/.fonts/NotoSansSC.ttf`，从 `https://github.com/google/fonts/raw/main/ofl/notosanssc/NotoSansSC%5Bwght%5D.ttf` 下载。
- 浏览器：`/inner_container/opt/playwright/chromium_headless_shell-1232/` 的 headless shell，配合全局 `@playwright/mcp` 自带的 `playwright-core`。
- Mermaid：`cd /projects/sandbox/.tools/mm && npm i mermaid@11`。
