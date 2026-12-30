# D:\wecom-py\ch10_check_chat.py（第 10 章练习答案）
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

result = requests.get(
    "https://qyapi.weixin.qq.com/cgi-bin/appchat/get",
    params={"access_token": token, "chatid": CHAT_ID},
    timeout=10,
).json()
if result["errcode"] != 0:
    print("查询失败：", result)
    raise SystemExit(1)

info = result["chat_info"]
print(f"群「{info['name']}」共 {len(info['userlist'])} 人")
# 用 in 判断列表里有没有某个值，相当于 SQL 的 WHERE x IN (...)
if "lisi" in info["userlist"]:
    print("李四（lisi）在群里")
else:
    print("李四（lisi）不在群里")
