# D:\wecom-py\create_chat.py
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

# ② 准备请求体：就是官方文档里那段 JSON，用 Python 字典写出来
body = {
    "name": "服务器巡检通知群",                   # 群名，最多 50 个字
    "owner": "zhangsan",                         # 群主的 userid，必须在 userlist 里
    "userlist": ["zhangsan", "lisi", "wangwu"],  # 成员的 userid，至少 2 人
    "chatid": "ops2026",                         # 自己指定群 ID：只能用数字和英文字母，最长 32 位
}

# ③ 发 POST 请求。access_token 放在网址后面，请求体放在 data 里
resp = requests.post(
    "https://qyapi.weixin.qq.com/cgi-bin/appchat/create",
    params={"access_token": token},
    # ensure_ascii=False：中文原样发出，不转成 \uXXXX（6.4 节讲为什么）
    data=json.dumps(body, ensure_ascii=False).encode("utf-8"),
    headers={"Content-Type": "application/json; charset=utf-8"},
    timeout=10,
)
result = resp.json()
if result["errcode"] != 0:
    print("建群失败：", result)
    raise SystemExit(1)

print("建群成功，chatid：", result["chatid"])
print("记下这个 chatid：后面几章发消息、查群都要用它")
