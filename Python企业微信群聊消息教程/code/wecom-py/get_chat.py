# D:\wecom-py\get_chat.py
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

# ② 查群：GET 请求，chatid 放在网址后面
result = requests.get(
    config.API + "appchat/get",
    params={"access_token": token, "chatid": config.CHAT_ID},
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
