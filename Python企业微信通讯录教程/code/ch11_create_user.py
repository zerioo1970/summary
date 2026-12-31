# D:\wecom-contact-py\ch11_create_user.py
# 用 sync_token 新增测试成员王五（wangwu），放在销售部
import json
import sys
import requests

CORP_ID = "ww1234567890abcdef"       # 企业ID
SYNC_SECRET = "通讯录同步的Secret"    # 通讯录同步的 Secret（写通讯录只能用它，权限要是「API 编辑通讯录」）

# 要新增的成员
new_user = {
    "userid": "wangwu",              # 账号：企业内唯一，创建后不能随便改
    "name": "王五",                  # 姓名
    "mobile": "13800000003",         # 手机号：mobile 和 email 至少填一个，企业内不能重复
    "department": [2],               # 所在部门 ID 列表：2 = 销售部
    "position": "销售代表",           # 职务
    "to_invite": False,              # 不发邀请短信（测试成员用；正式员工可以删掉这一行，默认会邀请）
}

# 1. 取 sync_token
r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/gettoken",
                 params={"corpid": CORP_ID, "corpsecret": SYNC_SECRET}, timeout=10)
result = r.json()
if result["errcode"] != 0:
    print("取 sync_token 失败：", result)
    sys.exit(1)
sync_token = result["access_token"]

# 2. 调 user/create
r = requests.post("https://qyapi.weixin.qq.com/cgi-bin/user/create",
                  params={"access_token": sync_token},
                  data=json.dumps(new_user, ensure_ascii=False).encode("utf-8"), timeout=10)
result = r.json()
if result["errcode"] != 0:
    print("新增失败：", result)
    sys.exit(1)
print("新增成功：", result)

# 3. 填了不存在的部门时，企业微信会自动新建部门，这里提醒一下
if "created_department_list" in result:
    print("注意：以下部门原来不存在，企业微信自动新建了：", result["created_department_list"]["department_info"])
