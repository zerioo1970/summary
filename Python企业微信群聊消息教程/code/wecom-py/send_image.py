# D:\wecom-py\send_image.py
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

# ② 上传图片，换一个 media_id。文件标识名必须叫 "media"
with open("chart.png", "rb") as f:   # chart.png 放在 D:\wecom-py 里，JPG/PNG，不超过 10MB
    up = requests.post(
        config.API + "media/upload",
        params={"access_token": token, "type": "image"},
        files={"media": ("chart.png", f, "image/png")},   # requests 自动拼成 multipart/form-data
        timeout=30,
    ).json()
if up["errcode"] != 0:
    print("上传失败：", up)
    raise SystemExit(1)
media_id = up["media_id"]   # 3 天内有效
print("上传成功，media_id：", media_id[:12] + "……")

# ③ 用 media_id 发图片消息
body = {
    "chatid": config.CHAT_ID,
    "msgtype": "image",
    "image": {"media_id": media_id},
    "safe": 0,
}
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
