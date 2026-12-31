# D:\wecom-contact-py\ch15_ex1.py（第 15 章练习的参考答案）
# 用自建应用的 token 往 ch15_tag.py 建的标签里加赵六，看看会怎样
import json
import sys
import requests

CORP_ID = "ww1234567890abcdef"
APP_SECRET = "自建应用的Secret"       # 故意用自建应用的 Secret
TAG_ID = 1                           # ch15_tag.py 打印出来的 tagid

r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/gettoken",
                 params={"corpid": CORP_ID, "corpsecret": APP_SECRET}, timeout=10)
result = r.json()
if result["errcode"] != 0:
    print("取 app_token 失败：", result)
    sys.exit(1)
app_token = result["access_token"]

body = {"tagid": TAG_ID, "userlist": ["zhaoliu"]}
r = requests.post("https://qyapi.weixin.qq.com/cgi-bin/tag/addtagusers",
                  params={"access_token": app_token},
                  data=json.dumps(body, ensure_ascii=False).encode("utf-8"), timeout=10)
print("结果：", r.json())
