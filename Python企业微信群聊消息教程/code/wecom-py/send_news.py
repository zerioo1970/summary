# D:\wecom-py\send_news.py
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

# ② 图文消息：articles 是一个列表，可以放 1 到 8 条
body = {
    "chatid": CHAT_ID,
    "msgtype": "news",
    "news": {
        "articles": [
            {
                "title": "12 月机房巡检报告",
                "description": "点开查看每台服务器的 CPU、内存、磁盘",
                "url": "https://work.weixin.qq.com/",
                # 图片网址：手机要能直接打开它。JPG 或 PNG，大图 1068×455 效果较好
                "picurl": "https://res.mail.qq.com/node/ww/wwopenmng/images/independent/doc/test_pic_msg1.png",
            },
        ],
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
