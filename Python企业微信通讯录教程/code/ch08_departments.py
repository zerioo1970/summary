# D:\wecom-contact-py\ch08_departments.py
# 用 sync_token 取全部部门 ID，用 app_token 逐个读部门名称，按上下级缩进打印组织架构
import sys
import requests

CORP_ID = "ww1234567890abcdef"       # 企业ID
SYNC_SECRET = "通讯录同步的Secret"    # 通讯录同步的 Secret：取部门 ID
APP_SECRET = "自建应用的Secret"       # 自建应用的 Secret：读部门名称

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

# 2. 用 sync_token 取全部部门 ID（不传 id 就是全部）
r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/department/simplelist",
                 params={"access_token": sync_token}, timeout=10)
result = r.json()
if result["errcode"] != 0:
    print("department/simplelist 失败：", result)
    sys.exit(1)
depts = result["department_id"]
print(f"共 {len(depts)} 个部门：", depts)

# 3. 用 app_token 逐个读部门名称，放进字典 names：部门ID -> 名称
names = {}
for d in depts:
    r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/department/get",
                     params={"access_token": app_token, "id": d["id"]}, timeout=10)
    result = r.json()
    if result["errcode"] == 0:
        names[d["id"]] = result["department"]["name"]
    else:
        names[d["id"]] = f"（读不到名称，errcode {result['errcode']}）"

# 4. 按 parentid 排成树：先记下每个部门有哪些下级，再从根部门开始一层层往下打印
#    按 order 从大到小排好再放（官方：order 值大的排序靠前），同级部门就是后台的顺序
children = {}         # 上级部门ID -> [下级部门ID, ...]
for d in sorted(depts, key=lambda d: d["order"], reverse=True):
    children.setdefault(d["parentid"], []).append(d["id"])

stack = [(1, 0)]      # 待打印的（部门ID, 第几层），从根部门开始；官方：根部门为 1
while stack:
    dept_id, level = stack.pop()
    print("    " * level + f"{names[dept_id]}（ID {dept_id}）")
    for child in reversed(children.get(dept_id, [])):
        stack.append((child, level + 1))
