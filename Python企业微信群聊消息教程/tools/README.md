# 编写和实测工具（读者不需要）

## 文件

| 文件 | 作用 |
|---|---|
| `tpl/*.md` | 正文模板。`{{code/路径}}` 会被换成该文件的完整内容 |
| `render.py` | 渲染模板到 `docs/`：`python3 tools/render.py`（全部）或 `python3 tools/render.py 第05章` |
| `run.sh` | 把 `code/wecom-py` 和 `code/answers` 复制到临时目录，连模拟接口运行一个脚本 |
| `mock_wecom.py` + `mock/` | 模拟企业微信接口（取自《企业微信群聊会话教程》的模拟接口）。格式按官方文档，86xxx 等错误码取自全局错误码文档 |
| `bad/*.sed` | 「改坏一处试试」用的 sed 脚本 |
| `chart.png` | 发图片时用的测试图片 |

**改正文只改 `tpl/` 里的模板，再运行 `render.py`**，不要直接改 `docs/`。

## 环境

```bash
cd /projects/sandbox/.tools
python3 -m venv venv && venv/bin/pip install requests==2.34.2
# 其他 Python 版本（uv 要用可写目录）
export UV_PYTHON_INSTALL_DIR=$PWD/uvpy UV_CACHE_DIR=$PWD/uvcache
uv venv --python 3.10 venv3.10 && uv pip install --python venv3.10/bin/python requests==2.34.2
```

## run.sh 用法

```bash
cd Python企业微信群聊消息教程
tools/run.sh get_token.py                                   # 连模拟接口
REAL=1 tools/run.sh get_token.py                            # 连真实服务器（假企业 ID，得到 40013）
PRE=create_chat.py SHOWMOCK=1 tools/run.sh send_text.py     # 先建群，再发消息，显示模拟接口收到的请求
BAD=tools/bad/json-param.sed SHOWMOCK=1 tools/run.sh create_chat.py   # 改坏目标脚本
CFG=tools/bad/chatid-wrong.sed PRE=create_chat.py tools/run.sh send_text.py   # 改 config.py
MOCK_BLOCK_IP=1 tools/run.sh create_chat.py                 # 模拟可信 IP 没配（60020）
PY=/projects/sandbox/.tools/venv3.14/bin/python tools/run.sh get_token.py     # 换 Python 版本
```

模拟接口每次启动都是全新状态：已有 `proj2026`、`notice01`（本应用建的）和 `other001`（别的应用建的，操作返回 86008）。`ops2026` 要先运行 `create_chat.py` 才存在，所以发消息类的测试都加 `PRE=create_chat.py`。

## 实测标注规则

| 标注 | 含义 |
|---|---|
| 模拟接口实测 | 连模拟接口得到的输出 |
| ✅ 真实服务器 | 用假企业 ID / 假 token 连 `qyapi.weixin.qq.com` 的真实报错 |
| ⚠ 未实机验证 | 真实企业的成功输出、手机显示、后台和 Windows 界面操作 |
