# D:\wecom-contact-py\ch09_ex1.py（第 9 章练习的参考答案）
# 依次读几个成员的姓名，某个人读失败就打印错误码，接着读下一个
import sys
import requests

CORP_ID = "ww1234567890abcdef"
APP_SECRET = "自建应用的Secret"
USERIDS = ["zhangsan", "lisi", "nobody"]     # nobody 是故意写的不存在的账号

r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/gettoken",
                 params={"corpid": CORP_ID, "corpsecret": APP_SECRET}, timeout=10)
result = r.json()
if result["errcode"] != 0:
    print("取 app_token 失败：", result)
    sys.exit(1)
app_token = result["access_token"]

for userid in USERIDS:
    r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/user/get",
                     params={"access_token": app_token, "userid": userid}, timeout=10)
    user = r.json()
    if user["errcode"] == 0:
        print(userid, "→", user["name"])
    else:
        print(userid, "→ 读取失败，errcode", user["errcode"])
