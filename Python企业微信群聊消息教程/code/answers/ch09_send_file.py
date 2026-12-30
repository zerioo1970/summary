# D:\wecom-py\ch09_send_file.py（第 9 章练习答案）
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

# ② 上传文件：type 写 file，普通文件最大 20MB
with open("report.xlsx", "rb") as f:
    up = requests.post(
        config.API + "media/upload",
        params={"access_token": token, "type": "file"},
        # 第一项是群里显示的文件名；类型不确定时写 application/octet-stream（官方示例的写法）
        files={"media": ("report.xlsx", f, "application/octet-stream")},
        timeout=30,
    ).json()
if up["errcode"] != 0:
    print("上传失败：", up)
    raise SystemExit(1)

# ③ 发文件消息：msgtype 和内容字段都写 file
body = {
    "chatid": config.CHAT_ID,
    "msgtype": "file",
    "file": {"media_id": up["media_id"]},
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
