# D:\wecom-py\send_image.py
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

# ② 上传图片，换一个 media_id。文件标识名必须叫 "media"
with open("chart.png", "rb") as f:   # chart.png 放在 D:\wecom-py 里，JPG/PNG，不超过 10MB
    up = requests.post(
        "https://qyapi.weixin.qq.com/cgi-bin/media/upload",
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
    "chatid": CHAT_ID,
    "msgtype": "image",
    "image": {"media_id": media_id},
    "safe": 0,
}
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
