# PDF 生成工具

把 README 的使用说明、第 1–50 章和附录 A–D 合成一本 A4 PDF。

## 生成

在 `MySQL8.4新手教程/` 目录执行：

```bash
cd tools/pdf
npm ci
HOME=/projects/sandbox/.tools/home npm run build
```

输出：教程根目录的 `MySQL8.4新手教程.pdf`。

## 生成时自动检查

- 正文必须正好 50 章，附录必须正好 4 个。
- `docs/images/` 下的 360 张 PNG 必须全部进入 HTML 并成功加载。
- 等待中文字体和全部图片加载完毕后才打印。
- PDF 启用标题书签、可点击目录、页码、页眉和可复制文字。

## 依赖

- Node.js 24
- `marked`（版本见 `package-lock.json`）
- Playwright Core 和 Chromium Headless Shell（写作环境预装）
- `/projects/sandbox/.tools/home/.fonts/` 下的 Noto Sans SC、DejaVu Sans Mono 字体

`book.html`、`node_modules/` 和抽样页 PNG 是临时产物，已在 `.gitignore` 中忽略；最终 PDF 纳入仓库，供读者下载。
