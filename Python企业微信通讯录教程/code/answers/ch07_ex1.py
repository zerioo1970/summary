# D:\wecom-contact-py\ch07_ex1.py（第 7 章练习的参考答案）
# 统计每个部门 ID 下有几个人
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

body = {"limit": 10000}
r = requests.post("https://qyapi.weixin.qq.com/cgi-bin/user/list_id",
                  params={"access_token": sync_token},
                  data=json.dumps(body, ensure_ascii=False).encode("utf-8"), timeout=10)
result = r.json()
if result["errcode"] != 0:
    print("user/list_id 失败：", result)
    sys.exit(1)
if result.get("next_cursor", "") != "":
    print("注意：还有下一页没取，人数不全")

counts = {}           # 部门ID -> 人数
for rec in result["dept_user"]:
    dept = rec["department"]
    counts[dept] = counts.get(dept, 0) + 1
for dept in sorted(counts):
    print(f"部门 {dept}：{counts[dept]} 人")
