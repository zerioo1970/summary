# D:\wecom-contact-py\ch12_update_user.py
# 用 sync_token 修改王五：先改职务，再调到技术部；每次改完用 app_token 读回来看看
import json
import sys
import requests

CORP_ID = "ww1234567890abcdef"       # 企业ID
SYNC_SECRET = "通讯录同步的Secret"    # 通讯录同步的 Secret：修改
APP_SECRET = "自建应用的Secret"       # 自建应用的 Secret：读回来核对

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

# 2. 第一次修改：只改职务。没写的字段（姓名、部门、手机）保持不变
change = {"userid": "wangwu", "position": "销售经理"}
r = requests.post("https://qyapi.weixin.qq.com/cgi-bin/user/update",
                  params={"access_token": sync_token},
                  data=json.dumps(change, ensure_ascii=False).encode("utf-8"), timeout=10)
result = r.json()
if result["errcode"] != 0:
    print("修改职务失败：", result)
    sys.exit(1)
r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/user/get",
                 params={"access_token": app_token, "userid": "wangwu"}, timeout=10)
user = r.json()
if user["errcode"] != 0:
    print("读回失败：", user)
    sys.exit(1)
print("改职务后：", user["name"], "部门", user["department"], "职务", user["position"])

# 3. 第二次修改：调到技术部。department 会被整个替换成这里写的列表
change = {"userid": "wangwu", "department": [3]}
r = requests.post("https://qyapi.weixin.qq.com/cgi-bin/user/update",
                  params={"access_token": sync_token},
                  data=json.dumps(change, ensure_ascii=False).encode("utf-8"), timeout=10)
result = r.json()
if result["errcode"] != 0:
    print("调部门失败：", result)
    sys.exit(1)
r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/user/get",
                 params={"access_token": app_token, "userid": "wangwu"}, timeout=10)
user = r.json()
if user["errcode"] != 0:
    print("读回失败（检查自建应用的可见范围是否包含技术部）：", user)
    sys.exit(1)
print("调部门后：", user["name"], "部门", user["department"], "职务", user["position"])
