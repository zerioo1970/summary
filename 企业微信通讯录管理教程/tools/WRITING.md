# 写作与实测说明（写每一章前先读完）

本文件给编写本教程的人（包括 AI）看，读者不需要读。范本是第 13 章：模板 `tools/tpl/ch13-list-member-ids.md`，渲染结果 `docs/ch13-list-member-ids.md`。**先完整读一遍第 13 章再动笔**，结构、深度、语气都照它来。

## 1. 用户的要求（必须做到）

- **一章只讲一个功能点**。新概念 ≤ 3 个，单章可以超过 400 行（内容讲清楚优先）。
- **原理讲清楚、多配图**：每章至少 1 张 HTML 画的示意图（PNG），流程类再配 Mermaid 图。
- 每章写清：这个功能是什么、用在什么场景、**什么时候不该用** → 原理 → **接口原始格式**（地址、方法、参数表、返回示例、返回字段表、权限）→ **最简 C# 代码** → 运行结果 → 拆解 → **改坏一处试试**（2–3 处，都要实测）→ **出错了怎么办**（错误码表，标明实测与否）→ 🧱 类比 → ⚠️ 踩坑警告（表格，≥2 条，真实）→ 🎯 动手练习（1–2 个，带验收标准，末尾「卡住了看文末参考答案」）→ 📌 一句话总结（≤40 字）→ 下一章 → 参考答案（`---` + 注释 + 30 多个空行隔离，放文件最后）。
- **代码最简**：完整的控制台程序（顶级语句），复制就能运行。请求体用匿名对象（要按条件加字段时用 `JsonObject`），返回值用 `JsonNode` 按字段名取。**不定义 JSON 类、不做 token 缓存、不写通用封装、不用第三方企业微信 SDK**。每个程序开头自带取 access_token 的那几行（和第 13 章一样）。
- **按 2000 人以内的企业写，不讲分页**；能一次取完的接口只检查有没有「还有数据」的提示。
- 第 1–12 章是原理和基础：这些章节的代码最小，只围绕本章功能点。第 13 章以后的程序默认读者学过第 1–12 章。

## 2. 语言和格式

- 全中文，第二人称「你」，短句。能用表格的不写大段文字。术语首次出现写「中文（English，一句解释）」。
- 读者是 20 年 C# WebForm + SQL Server 经验的开发者：不解释变量、循环、类；要讲为什么这样设计、和熟悉的做法差在哪。类比可以用 ADO.NET / SQL 正式对照，或日常生活；凑不出就直说。
- 不用营销词（强大、优雅、丝滑、开箱即用、赋能），不用「以此类推」「同理」「留给读者」。不用「delve / leverage」式的空话，少用破折号串句子，句子之间用句号、逗号。
- 代码块第一行注释写文件路径，格式 `// ChNNDemo\Program.cs（第 N 步：……）`。注释解释「为什么」。命令行写明执行目录，例如 `PS D:\wecom-study\ChNNDemo> dotnet run`。
- Mermaid：`graph TB`，最宽 2 列节点，同层并列 ≤2，标签每行 ≤20 个汉字用 `<br/>` 换行，标签里有括号、冒号等符号时用双引号包住，边标签不要用 `|`。
- 标题格式 `# 第 N 章 标题`，小节 `## N.1 …`。
- 引用官方文档写成链接并注明「内容已转述」，不要大段照抄（单个来源连续引用不超过 30 个词）。

## 3. 文件和命名

| 内容 | 位置 |
|---|---|
| 正文模板（写这个） | `tools/tpl/chNN-slug.md`，代码用 `{{code/chNN/目录/Program.cs}}` 注入 |
| 渲染后的正文（不要手改） | `docs/chNN-slug.md`，运行 `python3 tools/render.py chNN-slug` 生成 |
| 代码 | `code/chNN/StepN-英文名/` 和 `code/chNN/AnswerN-英文名/`，项目名统一 `ChNNDemo`（用 `dotnet new console -n ChNNDemo -o code/chNN/Step1-Xxx` 建） |
| 配图源文件 | `tools/fig/src/chNN-MM-中文名.html`（样式用 `../common.css`，可在本文件里加 `<style>`） |
| 配图 | `docs/images/chNN-MM-中文名.png`，正文用 `![说明](images/chNN-MM-中文名.png)` 引用 |
| 模拟接口 | 已有 `tools/mock/core.py`（数据、凭证、限制开关）、`h_13_list_id.py`、`h_20_user.py`、`h_30_dept.py`、`h_40_tag.py`；新接口写在新文件 `tools/mock/h_NN_名.py` |

章节文件名（slug）固定如下，章与章之间的链接按这个写，例如 `[第 14 章](ch14-get-member.md)`：

| 章 | slug | 章 | slug | 章 | slug |
|---|---|---|---|---|---|
| 1 | ch01-how-api-works | 17 | ch17-create-member | 33 | ch33-update-tag |
| 2 | ch02-three-credentials | 18 | ch18-update-member | 34 | ch34-delete-tag |
| 3 | ch03-contact-sync-secret | 19 | ch19-disable-member | 35 | ch35-list-tags |
| 4 | ch04-trusted-ip | 20 | ch20-delete-member | 36 | ch36-get-tag-members |
| 4A | ch04A-app-secret | | | | |
| 5 | ch05-first-access-token | 21 | ch21-batch-delete-members | 37 | ch37-add-tag-members |
| 6 | ch06-get-json | 22 | ch22-invite-members | 38 | ch38-remove-tag-members |
| 7 | ch07-post-json | 23 | ch23-join-qrcode | 39 | ch39-read-excel |
| 8 | ch08-jsonobject-body | 24 | ch24-active-stat | 40 | ch40-excel-upsert-members |
| 9 | ch09-check-errcode | 25 | ch25-list-department-ids | 41 | ch41-excel-disable-missing |
| 10 | ch10-token-expired | 26 | ch26-get-department | 42 | ch42-upload-media |
| 11 | ch11-network-timeout | 27 | ch27-member-info-table | 43 | ch43-async-sync-users |
| 12 | ch12-rate-limit | 28 | ch28-department-tree | 44 | ch44-replace-users |
| 13 | ch13-list-member-ids | 29 | ch29-create-department | 45 | ch45-replace-departments |
| 14 | ch14-get-member | 30 | ch30-update-department | 46 | ch46-export-members |
| 15 | ch15-userid-by-mobile | 31 | ch31-delete-department | 47 | ch47-export-departments |
| 16 | ch16-userid-by-email | 32 | ch32-create-tag | 48 | ch48-export-tag-members |

附录：`appendix-a-api-list.md`、`appendix-b-errcodes.md`、`appendix-c-debugging.md`。各章标题和功能点见 `README.md` 目录，**不要改 README**（统一由主编更新）。

## 4. 示例企业（模拟接口里的数据，全书统一）

「示例科技有限公司」，企业 ID 在代码里写 `ww1234567890abcdef`，Secret 写 `通讯录同步的Secret`。

| 部门 ID | 名称 | 上级 | 负责人 |
|---|---|---|---|
| 1 | 示例科技有限公司（根部门） | 0 | |
| 2 | 销售部 | 1 | zhangsan |
| 3 | 华东区 | 1 | wangwu |
| 4 | 销售部（和部门 2 重名） | 3 | |

| 账号 | 姓名 | 手机 | 职务 | 部门 | 状态 |
|---|---|---|---|---|---|
| zhangsan | 张三 | 13800000001 | 销售经理 | 1、2（部门 2 负责人），邮箱 zhangsan@example.com | 1 已激活 |
| lisi | 李四 | 13800000002 | 销售员 | 2 | 4 未激活 |
| wangwu | 王五 | 13800000003 | 区域经理 | 3（负责人） | 1 已激活 |
| zhaoliu | 赵六 | 13800000004 | 销售员 | 3、4 | 1 已激活 |
| sunqi | 孙七 | 13800000005 | 行政专员 | 1 | 1 已激活 |

标签：1「管理层」（zhangsan、wangwu），2「华东区项目组」（zhaoliu，部门 3）。

模拟接口每次启动都是这份初始数据，所以每次运行看到的结果相同。模拟接口的开关（环境变量）：`MOCK_TOKEN_TTL`（token 有效秒数）、`MOCK_RATE_LIMIT`（超过 N 次返回 45009）、`MOCK_DELAY`（每个请求等几秒）、`MOCK_FAIL_USERS`（这些人的 user/get 返回 60111）、`MOCK_CHECK_SECRET=1`（区分两种 Secret：corpsecret 含「自建应用」的算自建应用 token，其余算通讯录同步 token；通讯录同步 token 调 user/get、department/get、export/simple_user、export/user、export/department 返回 48009，自建应用 token 调写入接口返回 48002，见 `tools/mock/h_04a_secret_kind.py`，第 4A 章）。

## 5. 实测方法

环境：`. /projects/sandbox/.tools/env.sh`（.NET 10 SDK 10.0.405，HOME 指向可写目录）。**单条命令不超过 3 分钟**（工具超时 ≤ 170000 ms），超时就换办法，不要干等。

```bash
cd /projects/sandbox/<你的工作目录>/企业微信通讯录管理教程
PORT=<分配给你的端口> tools/run.sh code/ch14/Step1-Xxx              # 连模拟接口运行
PORT=… SHOWMOCK=1 tools/run.sh code/ch14/Step1-Xxx                   # 同时看模拟接口收到的请求
PORT=… tools/run.sh code/ch14/Step1-Xxx /tmp/bad.sed                 # 改坏一处：sed 脚本改复制出来的 Program.cs
PORT=… MOCK_TOKEN_TTL=3 tools/run.sh …                               # 打开模拟接口的开关
PORT=… STDIN='y\n' tools/run.sh …                                    # 程序要从键盘读输入时
REAL=1 tools/run.sh code/ch14/Step1-Xxx                              # 连真实服务器（会在 gettoken 报 40013）
```

- 成功路径用模拟接口实测，正文写「模拟接口实测」，并注明「⚠️ 真实企业的成功输出未实机验证」。
- **真实服务器的报错要实测**：用 curl 带假 token 调本章接口，例如
  `curl -s "https://qyapi.weixin.qq.com/cgi-bin/user/get?access_token=abc123&userid=zhangsan"` 得到 40014；不带 access_token 得到 41001。正文标「✅ 真实服务器」。需要真实企业才会出现的错误码，标「⚠️ 未实测」。
- VS 2026、企业微信管理后台的界面操作沙箱里做不了：写清菜单路径，标「⚠️ 未实机验证」。后台界面不能截图，可以用 HTML 画**示意图**，图下写明「示意图，按官方文档的说明绘制，实际界面以企业微信后台为准」。
- 模拟接口的返回要和官方文档一致。如果你核对文档后发现 `tools/mock/h_*.py` 的某个返回格式或错误码不对，可以修改，但在最后的报告里写明改了什么、依据是哪个文档。

## 6. 核对官方文档（必须做）

每个接口写之前先读官方文档。网页是动态的，用下面的办法取正文：

```bash
curl -s -m 30 "https://developer.work.weixin.qq.com/document/path/90196" -o /tmp/d.html
python3 - <<'EOF'
import re, html
t = open("/tmp/d.html", encoding="utf-8", errors="ignore").read()
t = re.sub(r"<script.*?</script>|<style.*?</style>", " ", t, flags=re.S)
t = html.unescape(re.sub(r"<[^>]+>", " ", t))
t = re.sub(r"\s+", " ", t)
i = t.find("请求方式")
print(t[max(0, i - 1500): i + 6000])
EOF
```

已知的文档编号（打开后先确认标题对得上，对不上就用网页搜索找正确页面）：gettoken 91039、全局错误码 90313、频率限制 90312；成员：创建 90195、读取 90196、更新 90197、删除 90198、批量删除 90199、获取成员ID列表 96067、手机号获取userid 95402、邮箱获取userid 95895、邀请成员 90975、加入企业二维码 91714、成员活跃数 92714；部门：创建 90205、更新 90206、删除 90207、子部门ID列表 95350、单个部门详情 95351；标签：创建 90210、更新 90211、删除 90212、获取标签成员 90213、增加标签成员 90214、删除标签成员 90215、标签列表 90216；上传临时素材 90253；异步批量：增量更新成员 90980、全量覆盖成员 90981、全量覆盖部门 90982、获取异步任务结果 90983；异步导出：导出成员 94849、导出成员详情 94851、导出部门 94852、导出标签成员 94853、获取导出结果 94854。

文档里没有写清楚的事情（例如某个错误码的确切数字），不要编，写「⚠️ 未核实」。

## 7. 交付

- 每章写完：`python3 tools/render.py chNN-slug`，确认正文里没有残留 `{{`，代码块和 `code/` 下的文件逐字一致，图片都存在。
- 只改分配给你的章节文件、它们的代码和图、你新建的 `tools/mock/h_*.py`（以及第 5 节说的必要修正）。不要改 README、其他章节、`core.py`、`run.sh`。
- 在你自己的 git worktree 分支上，每章一个提交，提交信息「第 N 章：标题」。**不要 push**。
- 最后的报告写：每章的文件名和行数、实测了哪些（模拟/真实服务器）、哪些标了未验证、对共用文件做了什么修改、发现的目录问题（比如某个接口已下线）。
