# D:\wecom-py\ch09_send_file.py（第 9 章练习答案）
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

# ② 上传文件：type 写 file，普通文件最大 20MB
with open("report.xlsx", "rb") as f:
    up = requests.post(
        "https://qyapi.weixin.qq.com/cgi-bin/media/upload",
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
    "chatid": CHAT_ID,
    "msgtype": "file",
    "file": {"media_id": up["media_id"]},
}
resp = requests.post(
    "https://qyapi.weixin.qq.com/cgi-bin/appchat/send",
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
