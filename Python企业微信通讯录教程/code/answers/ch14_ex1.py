# D:\wecom-contact-py\ch14_ex1.py（第 14 章练习的参考答案）
# 用 sync_token 在华东区（部门 4）下面新建「上海组」
import json
import sys
import requests

CORP_ID = "ww1234567890abcdef"       # 企业ID
SYNC_SECRET = "通讯录同步的Secret"    # 通讯录同步的 Secret（写部门只能用它）

new_dept = {"name": "上海组", "parentid": 4}     # 4 改成 ch14_create_dept.py 打印的华东区 ID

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
