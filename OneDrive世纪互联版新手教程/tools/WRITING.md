# 写作规则（写每一章前先读）

本教程是**软件使用教程**，读者是公司里的**普通员工**（会用电脑、Word、Excel，不懂技术）。目标：新手照着做能成功，遇到问题能自己处理。

先读这些文件了解风格：`docs/第01章-OneDrive是什么.md`、`docs/第04章-第一次登录网页版.md`（操作类章节的范本）、`详细目录.md`（全书每章的小节，引用别的章节时按这里的章号）。

## 1. 文件和标题

| 项目 | 规则 | 例子 |
|---|---|---|
| 文件名 | `docs/第NN章-标题.md`，标题和 `详细目录.md` 里完全一致（全角空格换成 `-`） | `docs/第16章-同步文件夹和状态图标.md` |
| 第一行 | `# 第NN章　标题`（中间是**全角空格**） | `# 第16章　同步文件夹和状态图标` |
| 小节 | `## N.M 标题`，章号不补 0 | `## 16.2 状态图标大全` |
| 小节下再分 | `### 标题` | |
| 引用别的章节 | `第 N 章`、`第 N 章 N.M 节`（数字两边有空格） | `见第 9 章` |

## 2. 每章骨架（顺序固定，标题文字一字不差，`tools/check.py` 会检查）

```
# 第NN章　标题

## 这一章解决什么问题
（用员工会遇到的真实场景开头，列出本章要解决的疑问）

## 开始之前
（前提条件：读过哪章、要先登录什么、准备什么）

---

## N.1 ……
## N.2 ……
（正文，小节按 详细目录.md；可以增加小节，但不要删掉目录里的内容）

---

## ⚠ 常见问题

### 问题 1：……
**现象**：……
**原因**：……
**处理步骤**：
1. ……
**怎样算处理好**：……
**怎样预防**：……

### 问题 2：……
（至少 2 个，问题类章节要多列，写全；详细目录里 ⚠ 后面列的问题都要写）

---

## 📌 一句话总结

（一句话，≤ 40 字，不要写成"本章我们学习了……"）

## 下一章

（一两句话说明下一章讲什么）

👉 [第NN章　标题](第NN章-标题.md)
```

第 15 章是最后一章，「下一章」写附录 A，链接 `附录A-新手常见问题速查.md`。

## 3. 正文写法

- **操作步骤编号**：1. 2. 3.，每步只做一件事。界面上的按钮、菜单名用**粗体**，层级用 → 连接，例如 **设置** → **帐户** → **选择文件夹**。
- 每组步骤后写 **看到什么算做对**：……（具体到界面上出现什么文字、图标）。
- 讲新东西：先说"它是什么"（白话），再讲为什么这样，再给步骤。术语第一次出现写"中文（英文）+ 一句解释"。
- 多用表格做对比（"做法 A / 做法 B"、"选项 / 结果 / 适合谁"）。
- 给错误做法：凡是新手容易做错的，写出"错误做法：……会导致……"，再给正确做法。
- 类比用日常生活，不要用技术类比。
- 中文、第二人称"你"、短句。不写营销词（强大、优雅、丝滑、开箱即用、赋能）。不写"以此类推""同理"。
- 菜单名、提示文字要尽量准确：用微软官方中文帮助（support.microsoft.com/zh-cn）核对。**无法确认**的写法加一行：`> ⚠️ 本节……无法在世纪互联版上实机核对，以你电脑上的界面为准。`不要编造。
- 世纪互联版和国际版不同的地方要指出（网址、缺少的功能）。
- 只写 Windows 11，不写 Mac、手机。

## 4. 配图（每章都要有流程图和界面示意图）

### 4.1 流程图：Mermaid

- 用 `graph TD`，**不用 LR**，不用 `direction`。
- 每层并列节点 ≤ 2 个；节点文字每行 ≤ 20 个中文字，用 `<br/>` 换行；节点文字放在 `["..."]` 或 `{"..."}` 里。
- 图下一行写图注：`*图 N-M　说明*`。
- 用 `HOME=/projects/sandbox/.tools/home node tools/mmcheck.mjs docs/第NN章-xxx.md` 检查能否渲染。

### 4.2 界面示意图和原理图：HTML 截图

- 源文件：`tools/fig/src/chNN-序号-中文名.html`（序号两位：`ch16-01-状态图标大全.html`），截出来是 `docs/images/同名.png`。
- **界面示意图**（模仿软件界面）：根元素 `<div class="fig ui">`；图注必须是 `*图 N-M　说明。示意图，与真实界面可能有细节差异*`。
- **原理图**（卡片、对比表、关系图）：根元素 `<div class="fig">` 或 `<div class="fig gray">`；图注 `*图 N-M　说明*`。
- 样式用 `tools/fig/common.css` 里现成的类（窗口 `.win`、浏览器 `.browser`、登录卡 `.login-card`、OneDrive 网页 `.od`、资源管理器 `.ex`、右键菜单 `.menu`、任务栏 `.taskbar`、客户端弹窗 `.flyout`、对话框 `.dlg`、卡片 `.card`、表格 `table.grid`、标注 `.hl` 红框 `.hl-o` 橙框 `.hl-b` 蓝虚线框 `.badge` 编号圆点 `.tag` 标签 `.note` 黄色说明），图标用 `<span class="ic i-xxx"></span>`（见 common.css 末尾的图标列表：文件类型、OneDrive 云朵蓝/白/灰、状态图标 `i-st-cloud` 仅联机、`i-st-ok` 本地可用、`i-st-pin` 始终保留、`i-st-sync` 同步中、`i-st-err` 出错、`i-st-share` 已共享、`i-gear` 齿轮等）。先看已有的 `tools/fig/src/ch01-*.html`、`ch04` 的 `tools/fig/mk_ch04.py` 学写法。`tools/fig/mk.py` 里有 `browser()`、`login_card()`、`write()` 辅助函数，可以在 `tools/fig/mk_chNN.py` 里调用。
- **不要改** `common.css` 和 `mk.py`（几个人同时写会冲突）。需要额外样式时，写在自己 HTML 里的 `<style>` 中。
- **不能用 emoji**，也不要用字体里没有的符号（↻ ▾ ✔ ✗ 都没有）。`tools/check.py` 会检查缺字。可用的：← → ↑ ↓ ● ○ □ ■ ▲ ▼ ☆ ★ × √ ✓ … · ① ② ③。
- 截图：`cd tools/fig && HOME=/projects/sandbox/.tools/home node shot.mjs chNN`。
- **截完一定用 read_file 打开 PNG 看一眼**：文字是否重叠、有没有方框缺字、标注框位置对不对。
- 一张图讲一件事；关键位置用红框或编号圆点标出来，正文按编号解释。
- 每章一般 4–10 张界面示意图 + 1–3 个 Mermaid 图。

## 5. 示例数据（全书统一，都是虚构的）

| 项目 | 值 |
|---|---|
| 公司 | 示例科技（网址里的公司名 `sample`） |
| 员工 | 张三 `zhangsan@sample.com.cn`（主角）、李四 `lisi@sample.com.cn`（同部门同事）、王五 `wangwu@sample.com.cn`（主管）、赵六（离职同事） |
| 外部客户 | 刘经理 `liu@kehu.example`（客户公司） |
| 电脑名 | `ZHANGSAN-PC`，新电脑 `ZHANGSAN-NB` |
| OneDrive 文件夹 | `C:\Users\zhangsan\OneDrive - 示例科技` |
| 个人版文件夹 | `C:\Users\zhangsan\OneDrive`（资源管理器显示 "OneDrive - Personal"），个人账号 `zhangsan1980@outlook.com` |
| 团队站点 | SharePoint「销售部」`https://sample.sharepoint.cn/sites/sales`，文档库「文档」；Teams 团队「销售部」 |
| 同步下来的团队文件夹 | `C:\Users\zhangsan\示例科技\销售部 - 文档` |
| 常用文件 | `报价单.xlsx`、`2026年客户名单.xlsx`、`产品介绍.docx`、`合同模板.pdf`、文件夹「报价」「周报」「项目资料」 |
| 手机号 | `138 0000 0000` |

## 6. 已核实的事实（可以直接用）

| 事实 | 来源 |
|---|---|
| Office 门户 `https://portal.partner.microsoftonline.cn`；登录页 `login.partner.microsoftonline.cn`；OneDrive `https://公司名-my.sharepoint.cn`；SharePoint `https://公司名.sharepoint.cn`；Outlook 网页版 `https://partner.outlook.cn`；安全信息 `https://mysignins.windowsazure.cn/security-info`；默认域名 `公司名.partner.onmschina.cn` | 微软服务说明、docs.azure.cn |
| 世纪互联版没有"文件请求"，没有 Microsoft 365 Copilot | learn.microsoft.com enable-file-requests |
| 世纪互联版外部共享：管理员可以打开，打开时和用户共享给外部人时都会看到警告，提示文件可能被中国境外访问 | SharePoint Online operated by 21Vianet 服务说明 |
| OneDrive 一般 1 TB，由公司决定；离职用户的 OneDrive 默认保留 30 天，可调整 | 微软服务说明 |
| 网页版回收站：删除的项目保留 93 天（第一阶段 + 第二阶段合计） | support.microsoft.com |
| Teams 群聊和私聊里发的文件存在发送人 OneDrive 的「Microsoft Teams Chat Files」文件夹；团队频道的文件存在团队的 SharePoint | 微软文档 |

其他事实（菜单名、限制数值、错误码）写之前用微软官方文档核实，写清来源或加 ⚠️ 标注。

## 7. 每写完一章的检查

1. `python3 tools/check.py NN`：必须"通过"。
2. `HOME=/projects/sandbox/.tools/home node tools/mmcheck.mjs docs/第NN章-xxx.md`：失败数 0。
3. 逐张看 PNG。
4. 自己通读一遍：新手能不能照着做成功？每组步骤后有没有"看到什么算做对"？引用的章号对不对（按 `详细目录.md`）？有没有编造的菜单或数字？
5. 有问题就改，改完再检查，然后提交，再写下一章。

## 8. 环境

- 命令行工具单条不要超过 3 分钟（timeout ≤ 180000）。
- 运行 node 脚本前设 `HOME=/projects/sandbox/.tools/home`（中文字体在那里）。
- 不要改 `README.md`、`详细目录.md`、`tools/` 下已有的文件。
- 本书（新手教程）另见 `tools/NEWBOOK.md`，两者冲突时以 NEWBOOK.md 为准。
