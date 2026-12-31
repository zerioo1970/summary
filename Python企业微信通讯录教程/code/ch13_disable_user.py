# D:\wecom-contact-py\ch13_disable_user.py
# 用 sync_token 禁用（或重新启用）王五，再用 app_token 读回状态
import json
import sys
import requests

CORP_ID = "ww1234567890abcdef"       # 企业ID
SYNC_SECRET = "通讯录同步的Secret"    # 通讯录同步的 Secret：禁用/启用
APP_SECRET = "自建应用的Secret"       # 自建应用的 Secret：读回状态
USERID = "wangwu"                    # 要禁用的成员
ENABLE = 0                           # 0 = 禁用，1 = 重新启用

# 1. 取两个 token
r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/gettoken",
                 params={"corpid": CORP_ID, "corpsecret": SYNC_SECRET}, timeout=10)
result = r.json()
if result["errcode"] != 0:
    print("取 sync_token 失败：", result)
    sys.exit(1)
sync_token = result["access_token"]

r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/gettoken",
                 params={"corpid": CORP_ID, "corpsecret": APP_SECRET}, timeout=10)
result = r.json()
if result["errcode"] != 0:
    print("取 app_token 失败：", result)
    sys.exit(1)
app_token = result["access_token"]

# 2. 禁用/启用就是 user/update 只改 enable 一个字段
change = {"userid": USERID, "enable": ENABLE}
r = requests.post("https://qyapi.weixin.qq.com/cgi-bin/user/update",
                  params={"access_token": sync_token},
                  data=json.dumps(change, ensure_ascii=False).encode("utf-8"), timeout=10)
result = r.json()
if result["errcode"] != 0:
    print("修改 enable 失败：", result)
    sys.exit(1)

# 3. 读回状态
r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/user/get",
                 params={"access_token": app_token, "userid": USERID}, timeout=10)
user = r.json()
if user["errcode"] != 0:
    print("读回失败：", user)
    sys.exit(1)
status_text = {1: "已激活", 2: "已禁用", 4: "未激活", 5: "退出企业"}
print(f"{USERID} 现在的状态：{status_text.get(user['status'], user['status'])}")
