# D:\wecom-py\ch06_create_daily_chat.py（第 6 章练习答案）
import json

import requests

# ---- 用之前改这几行。SECRET 相当于密码，改好的文件不要发给别人 ----
CORP_ID = "ww1234567890abcdef"   # 企业 ID（第 3 章 3.6 节）
SECRET = "自建应用的Secret"       # 「群通知助手」的 Secret（第 3 章 3.2 节）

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

body = {
    "name": "日报提醒群",
    "owner": "zhangsan",
    "userlist": ["zhangsan", "zhaoliu"],   # 正好 2 人，是允许的最少人数
    "chatid": "daily2026",
}
resp = requests.post(
    "https://qyapi.weixin.qq.com/cgi-bin/appchat/create",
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
