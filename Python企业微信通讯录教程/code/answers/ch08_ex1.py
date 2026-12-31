# D:\wecom-contact-py\ch08_ex1.py（第 8 章练习的参考答案）
# 用 app_token 调 department/simplelist，看自建应用能看到哪些部门（只有可见范围内的）
import sys
import requests

CORP_ID = "ww1234567890abcdef"
APP_SECRET = "自建应用的Secret"

r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/gettoken",
                 params={"corpid": CORP_ID, "corpsecret": APP_SECRET}, timeout=10)
result = r.json()
if result["errcode"] != 0:
    print("取 app_token 失败：", result)
    sys.exit(1)
app_token = result["access_token"]

r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/department/simplelist",
                 params={"access_token": app_token}, timeout=10)
result = r.json()
if result["errcode"] != 0:
    print("department/simplelist 失败：", result)
    sys.exit(1)
ids = []
for d in result["department_id"]:
    ids.append(d["id"])
print("自建应用能看到的部门 ID：", ids)
