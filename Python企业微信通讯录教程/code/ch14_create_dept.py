# D:\wecom-contact-py\ch14_create_dept.py
# 用 sync_token 在根部门下新建「华东区」
import json
import sys
import requests

CORP_ID = "ww1234567890abcdef"       # 企业ID
SYNC_SECRET = "通讯录同步的Secret"    # 通讯录同步的 Secret（写部门只能用它）

new_dept = {"name": "华东区", "parentid": 1}     # parentid：放在哪个部门下面，1 = 根部门

# 1. 取 sync_token
r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/gettoken",
                 params={"corpid": CORP_ID, "corpsecret": SYNC_SECRET}, timeout=10)
result = r.json()
if result["errcode"] != 0:
    print("取 sync_token 失败：", result)
    sys.exit(1)
sync_token = result["access_token"]

# 2. 调 department/create，成功时返回新部门的 id
r = requests.post("https://qyapi.weixin.qq.com/cgi-bin/department/create",
                  params={"access_token": sync_token},
                  data=json.dumps(new_dept, ensure_ascii=False).encode("utf-8"), timeout=10)
result = r.json()
if result["errcode"] != 0:
    print("新建部门失败：", result)
    sys.exit(1)
print("新建成功，部门 ID 是", result["id"])
