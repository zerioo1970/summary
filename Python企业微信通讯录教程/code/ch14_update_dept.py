# D:\wecom-contact-py\ch14_update_dept.py
# 用 sync_token 把部门改名为「华东大区」
import json
import sys
import requests

CORP_ID = "ww1234567890abcdef"       # 企业ID
SYNC_SECRET = "通讯录同步的Secret"    # 通讯录同步的 Secret（写部门只能用它）

DEPT_ID = 4                          # 要改的部门 ID（ch14_create_dept.py 打印出来的）
change = {"id": DEPT_ID, "name": "华东大区"}       # 只写要改的字段，没写的不变

# 1. 取 sync_token
r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/gettoken",
                 params={"corpid": CORP_ID, "corpsecret": SYNC_SECRET}, timeout=10)
result = r.json()
if result["errcode"] != 0:
    print("取 sync_token 失败：", result)
    sys.exit(1)
sync_token = result["access_token"]

# 2. 调 department/update
r = requests.post("https://qyapi.weixin.qq.com/cgi-bin/department/update",
                  params={"access_token": sync_token},
                  data=json.dumps(change, ensure_ascii=False).encode("utf-8"), timeout=10)
result = r.json()
if result["errcode"] != 0:
    print("修改部门失败：", result)
    sys.exit(1)
print("修改成功：", result)
