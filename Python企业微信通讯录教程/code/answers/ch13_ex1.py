# D:\wecom-contact-py\ch13_ex1.py（第 13 章练习的参考答案）
# 一次禁用几个人，逐个打印结果；某个人失败不影响其他人
import json
import sys
import requests

CORP_ID = "ww1234567890abcdef"
SYNC_SECRET = "通讯录同步的Secret"
USERIDS = ["wangwu", "nobody"]       # 要禁用的人；nobody 是故意写的不存在的账号

r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/gettoken",
                 params={"corpid": CORP_ID, "corpsecret": SYNC_SECRET}, timeout=10)
result = r.json()
if result["errcode"] != 0:
    print("取 sync_token 失败：", result)
    sys.exit(1)
sync_token = result["access_token"]

for userid in USERIDS:
    change = {"userid": userid, "enable": 0}
    r = requests.post("https://qyapi.weixin.qq.com/cgi-bin/user/update",
                      params={"access_token": sync_token},
                      data=json.dumps(change, ensure_ascii=False).encode("utf-8"), timeout=10)
    result = r.json()
    if result["errcode"] == 0:
        print(userid, "已禁用")
    else:
        print(userid, "禁用失败，errcode", result["errcode"])
