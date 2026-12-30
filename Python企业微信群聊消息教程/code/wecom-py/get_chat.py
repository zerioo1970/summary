# D:\wecom-py\get_chat.py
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

# ② 查群：GET 请求，chatid 放在网址后面
result = requests.get(
    "https://qyapi.weixin.qq.com/cgi-bin/appchat/get",
    params={"access_token": token, "chatid": CHAT_ID},
    timeout=10,
).json()
if result["errcode"] != 0:
    print("查询失败：", result)
    raise SystemExit(1)

info = result["chat_info"]   # 群的信息都在 chat_info 里
print("群 ID：", info["chatid"])
print("群名：", info["name"])
print("群主：", info["owner"])
print("成员：", "、".join(info["userlist"]))
