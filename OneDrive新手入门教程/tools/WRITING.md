# 写作规则（写每一章前先读）

本书是软件使用教程，读者是公司里的普通员工（会用电脑、Word、Excel，不懂技术），只写 Windows 11。目标：新手照着做能成功，遇到问题能自己处理。每章约 15 分钟读完。

## 1. 文件和标题

- 文件名 `docs/第NN章-标题.md`，标题和 `详细目录.md` 一致；第一行 `# 第NN章　标题`（全角空格）。
- 小节 `## N.M 标题`；引用别的章写「第 N 章」「第 N 章 N.M 节」，只能引用本书的章节。
- 图片 `docs/images/chNN-序号-中文名.png`，源文件 `tools/fig/src/同名.html`。

## 2. 每章骨架（顺序固定，`tools/check.py` 会检查）

这一章解决什么问题 → 开始之前 → `---` → 正文小节（编号步骤 + 示意图 + **看到什么算做对**）→ `---` → ⚠ 常见问题（每个问题写 **现象** **原因** **处理步骤** **怎样算处理好** **怎样预防**）→ 📌 一句话总结（≤ 40 字）→ 下一章（链接）。

## 3. 正文写法

- 编号步骤，每步只做一件事；按钮和菜单名用**粗体**，层级用 → 连接。
- 先说"它是什么"（白话），再说为什么，再给步骤。术语第一次出现给一句解释。
- 新手容易做错的地方写「错误做法：……会导致……」，再给正确做法。
- 多用表格对比。类比用日常生活。
- 中文、第二人称"你"、短句。不写营销词。
- 第五部分（同步的处理方法）每章都写清：做完以后电脑上的文件会怎样、网上的文件会怎样，并配做之前 / 做之后对照图。
- 不确定的写法加一行：`> ⚠ 本节……无法在世纪互联版上实机核对，以你电脑上的界面为准。`不编造菜单和数字。

## 4. 配图

- 每章都要有 Mermaid 流程图（`graph TD`，每层并列 ≤ 2 个节点，节点文字每行 ≤ 20 字）和界面示意图。
- 界面示意图根元素 `class="fig ui"`，图注 `*图 N-M　说明。示意图，与真实界面可能有细节差异*`；原理图 `class="fig"`，图注 `*图 N-M　说明*`。
- 优先复用完整版教程的图：`python3 tools/reuse.py 完整版图名 本书图名`（会提示图里有没有章节引用，有的话要改 HTML 再截图）。
- 新图写在 `tools/fig/src/chNN-序号-名.html`，用 `fig/common.css` 的类；截图 `cd tools/fig && HOME=/projects/sandbox/.tools/home node shot.mjs chNN`；截完用 read_file 看 PNG。
- 不用 emoji 和字体里没有的符号（可用 ← → ↑ ↓ ● ○ □ ■ ▲ ▼ × √ ✓ … · ① ② ③）。

## 5. 示例数据（虚构）

公司「示例科技」；张三 `zhangsan@sample.com.cn`（主角）、李四 `lisi@sample.com.cn`（同事）、王五（主管）；电脑 `ZHANGSAN-PC`，新电脑 `ZHANGSAN-NB`；OneDrive 文件夹 `C:\Users\zhangsan\OneDrive - 示例科技`；团队站点「销售部」，同步到电脑的团队文件夹 `C:\Users\zhangsan\示例科技\销售部 - 文档`；常用文件 `报价单.xlsx`、`2026年客户名单.xlsx`、`产品介绍.docx`、`合同模板.pdf`。

## 6. 已核实的事实

| 事实 | 来源 |
|---|---|
| Office 门户 `https://portal.partner.microsoftonline.cn`；登录页 `login.partner.microsoftonline.cn`；OneDrive `https://公司名-my.sharepoint.cn`；SharePoint `https://公司名.sharepoint.cn`；安全信息 `https://mysignins.windowsazure.cn/security-info` | 微软服务说明、docs.azure.cn |
| 世纪互联版没有"文件请求"，没有 Microsoft 365 Copilot | learn.microsoft.com |
| 外部共享由管理员决定；打开时会看到文件可能被中国境外访问的警告 | SharePoint Online operated by 21Vianet 服务说明 |
| OneDrive 空间一般 1 TB，由公司决定；离职用户的 OneDrive 默认保留 30 天 | 微软服务说明 |
| 网页版回收站：删除的项目保留 93 天（第一阶段 + 第二阶段合计） | support.microsoft.com |
| 暂停同步可选 2 小时、8 小时、24 小时 | support.microsoft.com |
| Teams 聊天里发的文件存在发送人 OneDrive 的「Microsoft Teams Chat Files」文件夹 | 微软文档 |

完整版教程里已有 ⚠ 标注的内容，本书照样标注。

## 7. 每章写完

`python3 tools/finish.py NN`：运行 check.py 和 mmcheck.mjs，更新 README 目录链接和进度，提交并推送。改了章节的小节或常见问题后，再运行 `python3 tools/toc.py` 重写详细目录。第五部分的「做之前 / 做之后」对照图由 `tools/fig/mk_ba.py` 生成。

## 8. PDF

全书改完后重新生成 PDF：`HOME=/projects/sandbox/.tools/home PYTHONPATH=/projects/sandbox/.tools/pylib node tools/pdf/build.mjs`，输出 `pdf/OneDrive新手入门教程.pdf`。依赖 marked（`/projects/sandbox/.tools/pdf/node_modules`）、mermaid、pypdf、pymupdf（`/projects/sandbox/.tools/pylib`）。
