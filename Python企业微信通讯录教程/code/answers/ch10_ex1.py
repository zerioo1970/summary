# D:\wecom-contact-py\ch10_ex1.py（第 10 章练习的参考答案）
# 只导出已激活的成员；没激活企业微信的人单独列出来，方便提醒他们
import csv
import json
import sys
import time
import requests

CORP_ID = "ww1234567890abcdef"       # 企业ID
SYNC_SECRET = "通讯录同步的Secret"    # 通讯录同步的 Secret：取全部 userid
APP_SECRET = "自建应用的Secret"       # 自建应用的 Secret：读部门名称、成员详情
OUT_FILE = "contacts_active.csv"     # 导出的文件名

# 1. 取两个 token
r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/gettoken",
                 params={"corpid": CORP_ID, "corpsecret": SYNC_SECRET}, timeout=10)
result = r.json()
if result["errcode"] != 0:
    print("取 sync_token 失败：", result)
    sys.exit(1)
sync_token = result["access_token"]

r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/gettoken",
                 params={"corpid": CORP_ID, "corpsecret": APP_SECRET}, timeout=10)
result = r.json()
if result["errcode"] != 0:
    print("取 app_token 失败：", result)
    sys.exit(1)
app_token = result["access_token"]

# 2. sync_token：取全部 userid（第 7 章），去重
userids = []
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
    for rec in result["dept_user"]:
        if rec["userid"] not in userids:
            userids.append(rec["userid"])
    cursor = result.get("next_cursor", "")
    if cursor == "":
        break
print(f"共 {len(userids)} 个成员")

# 3. sync_token 取全部部门 ID，app_token 逐个读名称（第 8 章），做成字典：部门ID -> 名称
r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/department/simplelist",
                 params={"access_token": sync_token}, timeout=10)
result = r.json()
if result["errcode"] != 0:
    print("department/simplelist 失败：", result)
    sys.exit(1)
dept_names = {}
for d in result["department_id"]:
    r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/department/get",
                     params={"access_token": app_token, "id": d["id"]}, timeout=10)
    result = r.json()
    if result["errcode"] == 0:
        dept_names[d["id"]] = result["department"]["name"]
    else:
        dept_names[d["id"]] = f"部门{d['id']}"      # 读不到名称时先用 ID 代替
print(f"共 {len(dept_names)} 个部门")

# 4. app_token 逐个读成员（第 9 章），写进 CSV；某人读失败就记下来，接着读下一个
status_text = {1: "已激活", 2: "已禁用", 4: "未激活", 5: "退出企业"}
failed = []
inactive = []         # 没激活的人
f = open(OUT_FILE, "w", newline="", encoding="utf-8-sig")
writer = csv.writer(f)
writer.writerow(["账号", "姓名", "部门", "职务", "状态"])
for userid in userids:
    r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/user/get",
                     params={"access_token": app_token, "userid": userid}, timeout=10)
    user = r.json()
    time.sleep(0.1)              # 每读一个人停 0.1 秒，避免调用太快（读失败也停）
    if user["errcode"] != 0:
        failed.append(f"{userid}（errcode {user['errcode']}）")
        continue
    if user["status"] != 1:
        inactive.append(f"{user['name']}（{status_text.get(user['status'], user['status'])}）")
        continue
    names = []
    for dept_id in user["department"]:
        names.append(dept_names.get(dept_id, f"部门{dept_id}"))
    writer.writerow([user["userid"], user["name"], "、".join(names),
                     user.get("position", ""), status_text.get(user["status"], user["status"])])
    print("已导出", user["userid"], user["name"])
f.close()

print(f"完成：{OUT_FILE} 写入 {len(userids) - len(failed) - len(inactive)} 人")
if inactive:
    print("没有导出的成员：", "，".join(inactive))
if failed:
    print("读取失败的成员：", "，".join(failed))
