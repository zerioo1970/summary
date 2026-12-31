# 编写和实测工具（读者不需要）

| 文件 | 作用 |
|---|---|
| `tpl/*.md` | 正文模板。`{{code/路径}}` 会被换成该文件的完整内容。**改正文只改模板**，再运行 `python3 tools/render.py` |
| `render.py` | 渲染模板到 `docs/`（`python3 tools/render.py 第05章` 只渲染一章） |
| `run.sh` | 把 `code/*.py`、`code/answers/*.py` 复制到临时目录，连模拟接口运行一个脚本（用法写在文件开头） |
| `mock_wecom.py` | 模拟企业微信通讯录接口，按 corpsecret 区分两种 Secret；环境变量开关写在文件开头 |
| `check.py` | 检查章节骨架、图片和图注、相对链接、代码文件 |
| `mmcheck.mjs` | 渲染检查 Mermaid 图（宽度、标签长度、不用 LR） |
| `readme.py` | README 目录改链接、更新进度 |
| `fig/src/*.html` + `shot.sh` | HTML 示意图，`bash tools/shot.sh ch05` 截图到 `docs/images/` |

## 环境（沙箱重置后重建）

```bash
cd /projects/sandbox/.tools
python3 -m venv venv && venv/bin/pip install requests==2.34.2
mkdir -p pw && cd pw && npm i playwright-core mermaid@11
# 字体：Noto Sans SC 放到 /projects/sandbox/.tools/home/.fonts（github notofonts/noto-cjk Sans/SubsetOTF/SC）
```

## 例子

```bash
tools/run.sh ch07_list_userid.py                       # 连模拟接口
REAL=1 tools/run.sh ch07_list_userid.py                # 连真实服务器（假企业 ID → 40013）
PRE=ch11_create_user.py tools/run.sh ch12_update_user.py
BAD='s/^USERID = .*/USERID = "nobody"/' tools/run.sh ch09_get_user.py
MOCK_VISIBLE=2 tools/run.sh ch10_export_csv.py         # 自建应用可见范围只有销售部
INPUT=yes tools/run.sh ch13_delete_user.py
```
