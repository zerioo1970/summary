# D:\wecom-py\send_text.py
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

# ② 文本消息：msgtype 写 text，内容放在同名的 "text" 里
body = {
    "chatid": config.CHAT_ID,   # 第 6 章建的群
    "msgtype": "text",
    "text": {
        "content": "服务器巡检完成\n12 台全部正常",   # \n 是换行
        "mentioned_list": ["zhangsan"],                # @张三：他会收到单独的提醒
    },
    "safe": 0,   # 1 表示保密消息：不能转发、带水印
}

# ③ 发送
resp = requests.post(
    config.API + "appchat/send",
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
