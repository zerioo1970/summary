# D:\wecom-contact-py\ch09_get_user.py
# 用 app_token 读一个成员的详细信息
import sys
import requests

CORP_ID = "ww1234567890abcdef"       # 企业ID
APP_SECRET = "自建应用的Secret"       # 自建应用的 Secret（读详情要用它）
USERID = "zhangsan"                  # 要读的成员账号

# 1. 取 app_token
r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/gettoken",
                 params={"corpid": CORP_ID, "corpsecret": APP_SECRET}, timeout=10)
result = r.json()
if result["errcode"] != 0:
    print("取 app_token 失败：", result)
    sys.exit(1)
app_token = result["access_token"]

# 2. 读成员
r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/user/get",
                 params={"access_token": app_token, "userid": USERID}, timeout=10)
user = r.json()
if user["errcode"] != 0:
    print("user/get 失败：", user)
    sys.exit(1)

# 3. 打印常用字段。手机号等敏感字段新建的应用拿不到，用 get 取，没有就显示「（没有返回）」
status_text = {1: "已激活", 2: "已禁用", 4: "未激活", 5: "退出企业"}
print("账号：", user["userid"])
print("姓名：", user["name"])
print("部门ID：", user["department"])
print("职务：", user.get("position", ""))
print("状态：", status_text.get(user["status"], user["status"]))
print("手机：", user.get("mobile", "（没有返回）"))
