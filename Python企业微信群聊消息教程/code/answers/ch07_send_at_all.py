# D:\wecom-py\ch07_send_at_all.py（第 7 章练习答案）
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
    "msgtype": "text",
    "text": {
        "content": "今晚 22:00 机房断电检修\n请提前保存工作",
        "mentioned_list": ["@all"],   # @all 表示提醒群里所有人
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
