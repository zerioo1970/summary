# D:\wecom-py\ch08_news_two.py（第 8 章练习答案）
import json

import requests

import config

# ① 取 access_token（第 5 章讲过）
r = requests.get(
    config.API + "gettoken",
    params={"corpid": config.CORP_ID, "corpsecret": config.SECRET},
    timeout=10,
).json()
if r["errcode"] != 0:
    print("取 access_token 失败：", r)
    raise SystemExit(1)
token = r["access_token"]

body = {
    "chatid": config.CHAT_ID,
    "msgtype": "news",
    "news": {
        "articles": [   # 列表里放两个字典，就是两条图文
            {
                "title": "12 月机房巡检报告",
                "url": "https://work.weixin.qq.com/",
            },
            {
                "title": "2027 年值班安排",
                "description": "1 月 1 日起执行",
                "url": "https://work.weixin.qq.com/",
            },
        ],
    },
}
resp = requests.post(
    config.API + "appchat/send",
    params={"access_token": token},
    data=json.dumps(body, ensure_ascii=False).encode("utf-8"),
    headers={"Content-Type": "application/json; charset=utf-8"},
    timeout=10,
)
result = resp.json()
if result["errcode"] != 0:
    print("发送失败：", result)
    raise SystemExit(1)
print("发送成功")
