# D:\wecom-contact-py\ch14_delete_dept.py
# 用 sync_token 删除部门。部门里还有成员或下级部门时删不掉
import json
import sys
import requests

CORP_ID = "ww1234567890abcdef"       # 企业ID
SYNC_SECRET = "通讯录同步的Secret"    # 通讯录同步的 Secret（写部门只能用它）
DEPT_ID = 4                          # 要删除的部门 ID

answer = input(f"确定要删除部门 {DEPT_ID} 吗？输入 yes 继续：")
if answer != "yes":
    print("已取消，没有删除")
    sys.exit(0)

# 1. 取 sync_token
r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/gettoken",
                 params={"corpid": CORP_ID, "corpsecret": SYNC_SECRET}, timeout=10)
result = r.json()
if result["errcode"] != 0:
    print("取 sync_token 失败：", result)
    sys.exit(1)
sync_token = result["access_token"]

# 2. 删除：GET 请求，id 写在网址参数里
r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/department/delete",
                 params={"access_token": sync_token, "id": DEPT_ID}, timeout=10)
result = r.json()
if result["errcode"] != 0:
    print("删除部门失败：", result)
    sys.exit(1)
print("删除成功：", result)
