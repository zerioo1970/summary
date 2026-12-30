# D:\wecom-py\ch11_disk_alert.py（第 11 章练习答案）
import json
import shutil

import requests

# ---- 用之前改这几行。SECRET 相当于密码，改好的文件不要发给别人 ----
CORP_ID = "ww1234567890abcdef"   # 企业 ID（第 3 章 3.6 节）
SECRET = "自建应用的Secret"       # 「群通知助手」的 Secret（第 3 章 3.2 节）
CHAT_ID = "ops2026"              # 第 6 章建的群的 ID
DRIVE = "C:\\"      # 要检查的磁盘
LIMIT = 10          # 剩余空间低于百分之几时报警

# ① 查磁盘：返回总空间 total、已用 used、剩余 free，单位字节
usage = shutil.disk_usage(DRIVE)
free_pct = usage.free * 100 / usage.total
free_gb = usage.free / 1024 ** 3
print(f"{DRIVE} 剩余 {free_pct:.1f}%（{free_gb:.1f} GB）")
if free_pct >= LIMIT:
    print("空间充足，不发消息")
    raise SystemExit(0)

# ② 取 access_token（第 5 章）
r = requests.get(
    "https://qyapi.weixin.qq.com/cgi-bin/gettoken",
    params={"corpid": CORP_ID, "corpsecret": SECRET},
    timeout=10,
).json()
if r["errcode"] != 0:
    print("取 access_token 失败：", r)
    raise SystemExit(1)

# ③ 发 markdown 告警（第 8 章）
content = (
    "**磁盘空间告警**\n"
    f"> 磁盘：{DRIVE}\n"
    f"> 剩余：<font color=\"warning\">{free_pct:.1f}%（{free_gb:.1f} GB）</font>"
)
body = {"chatid": CHAT_ID, "msgtype": "markdown", "markdown": {"content": content}}
result = requests.post(
    "https://qyapi.weixin.qq.com/cgi-bin/appchat/send",
    params={"access_token": r["access_token"]},
    data=json.dumps(body, ensure_ascii=False).encode("utf-8"),
    headers={"Content-Type": "application/json; charset=utf-8"},
    timeout=10,
).json()
if result["errcode"] != 0:
    print("发送失败：", result)
    raise SystemExit(1)
print("已发送告警")
