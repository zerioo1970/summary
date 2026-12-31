# D:\wecom-contact-py\ch11_ex1.py（第 11 章练习的参考答案）
# 新增王五之后，用 app_token 读回来核对
import sys
import requests

CORP_ID = "ww1234567890abcdef"
APP_SECRET = "自建应用的Secret"       # 读详情用自建应用的 Secret
USERID = "wangwu"

r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/gettoken",
                 params={"corpid": CORP_ID, "corpsecret": APP_SECRET}, timeout=10)
result = r.json()
if result["errcode"] != 0:
    print("取 app_token 失败：", result)
    sys.exit(1)
app_token = result["access_token"]

r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/user/get",
                 params={"access_token": app_token, "userid": USERID}, timeout=10)
user = r.json()
if user["errcode"] != 0:
    print("读不到", USERID, "：", user)
    sys.exit(1)
status_text = {1: "已激活", 2: "已禁用", 4: "未激活", 5: "退出企业"}
print(f"{user['userid']} {user['name']}，部门 {user['department']}，职务 {user.get('position', '')}，"
      f"状态 {status_text.get(user['status'], user['status'])}")
