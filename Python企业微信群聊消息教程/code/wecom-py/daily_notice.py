# D:\wecom-py\daily_notice.py
# 每天早上由任务计划程序运行，往群里发一条日报提醒（第 11 章）
import datetime
import json

import requests

# ---- 用之前改这几行。SECRET 相当于密码，改好的文件不要发给别人 ----
CORP_ID = "ww1234567890abcdef"   # 企业 ID（第 3 章 3.6 节）
SECRET = "自建应用的Secret"       # 「群通知助手」的 Secret（第 3 章 3.2 节）
CHAT_ID = "ops2026"              # 第 6 章建的群的 ID

# ① 拼消息内容：日期每天不同，所以由程序生成
today = datetime.date.today()
content = (
    f"**每日提醒 {today:%Y-%m-%d}**\n"
    "> 请在 <font color=\"warning\">17:00</font> 前提交工作日报"
)

# ② 取 access_token（第 5 章）
r = requests.get(
    "https://qyapi.weixin.qq.com/cgi-bin/gettoken",
    params={"corpid": CORP_ID, "corpsecret": SECRET},
    timeout=10,
).json()
if r["errcode"] != 0:
    print("取 access_token 失败：", r)
    raise SystemExit(1)

# ③ 发 markdown 消息（第 8 章）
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
# 带上时间，写进日志后能看出是哪天几点发的
print(f"{datetime.datetime.now():%Y-%m-%d %H:%M:%S} 已发送")
