# D:\wecom-py\send_markdown.py
import json

import requests

# ---- 用之前改这几行。SECRET 相当于密码，改好的文件不要发给别人 ----
CORP_ID = "ww1234567890abcdef"   # 企业 ID（第 3 章 3.6 节）
SECRET = "自建应用的Secret"       # 「群通知助手」的 Secret（第 3 章 3.2 节）
CHAT_ID = "ops2026"              # 第 6 章建的群的 ID

# ① 取 access_token（第 5 章讲过）
r = requests.get(
    "https://qyapi.weixin.qq.com/cgi-bin/gettoken",
    params={"corpid": CORP_ID, "corpsecret": SECRET},
    timeout=10,
).json()
if r["errcode"] != 0:
    print("取 access_token 失败：", r)
    raise SystemExit(1)
token = r["access_token"]

# ② markdown 消息：只支持一部分语法（标题、加粗、引用、链接、三种颜色）
content = (
    "## 服务器巡检日报\n"
    "> 日期：<font color=\"comment\">2026-12-30</font>\n"
    "> 正常：<font color=\"info\">11 台</font>\n"
    "> 异常：<font color=\"warning\">1 台（web03 磁盘 92%）</font>\n"
    "[查看详情](https://work.weixin.qq.com/)"
)
body = {
    "chatid": CHAT_ID,
    "msgtype": "markdown",
    "markdown": {"content": content},   # 官方文档里 markdown 消息没有 safe 参数
}

# ③ 发送
resp = requests.post(
    "https://qyapi.weixin.qq.com/cgi-bin/appchat/send",
    params={"access_token": token},
    data=json.dumps(body, ensure_ascii=False).encode("utf-8"),   # 中文原样发出（第 6 章）
    headers={"Content-Type": "application/json; charset=utf-8"},
    timeout=10,
)
result = resp.json()
if result["errcode"] != 0:
    print("发送失败：", result)
    raise SystemExit(1)
print("发送成功")
