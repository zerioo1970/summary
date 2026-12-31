# D:\wecom-contact-py\ch07_list_userid.py
# 用通讯录同步的 token 读出全公司所有成员的 userid 和所在部门 ID
import json
import sys
import requests

CORP_ID = "ww1234567890abcdef"       # 企业ID
SYNC_SECRET = "通讯录同步的Secret"    # 通讯录同步的 Secret（user/list_id 只支持它）

# 1. 取 sync_token，失败就退出
r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/gettoken",
                 params={"corpid": CORP_ID, "corpsecret": SYNC_SECRET}, timeout=10)
result = r.json()
if result["errcode"] != 0:
    print("取 sync_token 失败：", result)
    sys.exit(1)
sync_token = result["access_token"]

# 2. 调 user/list_id，一页最多 10000 条；next_cursor 不为空就接着取下一页
records = []          # 所有「userid - 部门ID」记录
cursor = ""           # 第一次没有游标
while True:
    body = {"limit": 10000}
    if cursor != "":                 # 第二页起才带上游标（官方：首次调用不填）
        body["cursor"] = cursor
    r = requests.post("https://qyapi.weixin.qq.com/cgi-bin/user/list_id",
                      params={"access_token": sync_token},
                      data=json.dumps(body, ensure_ascii=False).encode("utf-8"), timeout=10)
    result = r.json()
    if result["errcode"] != 0:
        print("user/list_id 失败：", result)
        sys.exit(1)
    records = records + result["dept_user"]
    print(f"取到一页：{len(result['dept_user'])} 条记录")
    cursor = result.get("next_cursor", "")
    if cursor == "":
        break

# 3. 打印每条记录；一个人在几个部门就有几条，去重后才是人数
for rec in records:
    print(rec["userid"], "在部门", rec["department"])

userids = []
for rec in records:
    if rec["userid"] not in userids:
        userids.append(rec["userid"])
print(f"共 {len(records)} 条记录，{len(userids)} 个成员：", userids)
