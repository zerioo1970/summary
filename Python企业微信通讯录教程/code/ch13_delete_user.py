# D:\wecom-contact-py\ch13_delete_user.py
# 用 sync_token 删除王五。删除不能恢复，运行时要输入 yes 确认
import sys
import requests

CORP_ID = "ww1234567890abcdef"       # 企业ID
SYNC_SECRET = "通讯录同步的Secret"    # 通讯录同步的 Secret
USERID = "wangwu"                    # 要删除的成员

# 1. 先确认，输入的不是 yes 就什么都不做
answer = input(f"确定要删除 {USERID} 吗？删除后不能恢复。输入 yes 继续：")
if answer != "yes":
    print("已取消，没有删除")
    sys.exit(0)

# 2. 取 sync_token
r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/gettoken",
                 params={"corpid": CORP_ID, "corpsecret": SYNC_SECRET}, timeout=10)
result = r.json()
if result["errcode"] != 0:
    print("取 sync_token 失败：", result)
    sys.exit(1)
sync_token = result["access_token"]

# 3. 删除：GET 请求，userid 写在网址参数里
r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/user/delete",
                 params={"access_token": sync_token, "userid": USERID}, timeout=10)
result = r.json()
if result["errcode"] != 0:
    print("删除失败：", result)
    sys.exit(1)
print("删除成功：", result)
