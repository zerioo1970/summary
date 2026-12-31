# D:\wecom-contact-py\ch12_ex1.py（第 12 章练习的参考答案）
# 让王五同时在销售部和技术部，主部门是技术部
import json
import sys
import requests

CORP_ID = "ww1234567890abcdef"
SYNC_SECRET = "通讯录同步的Secret"

r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/gettoken",
                 params={"corpid": CORP_ID, "corpsecret": SYNC_SECRET}, timeout=10)
result = r.json()
if result["errcode"] != 0:
    print("取 sync_token 失败：", result)
    sys.exit(1)
sync_token = result["access_token"]

# 要保留的部门也必须写上：department 是整个替换
change = {"userid": "wangwu", "department": [2, 3], "main_department": 3}
r = requests.post("https://qyapi.weixin.qq.com/cgi-bin/user/update",
                  params={"access_token": sync_token},
                  data=json.dumps(change, ensure_ascii=False).encode("utf-8"), timeout=10)
result = r.json()
print("修改结果：", result)
