# D:\wecom-py\send_textcard.py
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

# ② 文本卡片：标题 + 描述 + 点击跳转的链接
body = {
    "chatid": CHAT_ID,
    "msgtype": "textcard",
    "textcard": {
        "title": "web03 磁盘空间告警",
        # 描述里可以用 div 标签分颜色：gray 灰色、highlight 高亮、normal 黑色
        "description": "<div class=\"gray\">2026-12-30 09:00</div>"
                       "<div class=\"normal\">D 盘已用 92%，剩余 8 GB</div>"
                       "<div class=\"highlight\">请今天下班前清理</div>",
        "url": "https://work.weixin.qq.com/",   # 必填：点卡片打开的网址
        "btntxt": "详情",                        # 按钮文字，最多 4 个字
    },
    "safe": 0,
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
