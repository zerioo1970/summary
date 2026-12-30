# D:\wecom-py\ch06_create_daily_chat.py（第 6 章练习答案）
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
    "name": "日报提醒群",
    "owner": "zhangsan",
    "userlist": ["zhangsan", "zhaoliu"],   # 正好 2 人，是允许的最少人数
    "chatid": "daily2026",
}
resp = requests.post(
    config.API + "appchat/create",
    params={"access_token": token},
    data=json.dumps(body, ensure_ascii=False).encode("utf-8"),
    headers={"Content-Type": "application/json; charset=utf-8"},
    timeout=10,
)
result = resp.json()
if result["errcode"] != 0:
    print("建群失败：", result)
    raise SystemExit(1)
print("建群成功，chatid：", result["chatid"])
