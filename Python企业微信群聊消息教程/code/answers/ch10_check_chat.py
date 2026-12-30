# D:\wecom-py\ch10_check_chat.py（第 10 章练习答案）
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

result = requests.get(
    config.API + "appchat/get",
    params={"access_token": token, "chatid": config.CHAT_ID},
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
