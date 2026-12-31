# D:\wecom-contact-py\ch17_plan.py
# 读 staff.csv，和企业微信现在的通讯录比对，打印同步计划。只读，不改任何数据
import csv
import json
import sys
import time
import requests

CORP_ID = "ww1234567890abcdef"       # 企业ID
SYNC_SECRET = "通讯录同步的Secret"    # 通讯录同步的 Secret：取部门 ID、成员 ID
APP_SECRET = "自建应用的Secret"       # 自建应用的 Secret：读部门名称、成员姓名和职务
CSV_FILE = "staff.csv"               # 列：账号,姓名,手机,部门,职务。部门写从一级部门开始的完整路径，如 华东区/销售部

# 1. 读 CSV，每一行变成一个字典，键是第一行的列名；顺便把写法统一，有问题就退出
rows = []
f = open(CSV_FILE, encoding="utf-8-sig", newline="")
reader = csv.DictReader(f)
if reader.fieldnames != ["账号", "姓名", "手机", "部门", "职务"]:
    print("第一行的列名必须正好是：账号,姓名,手机,部门,职务，现在是：", reader.fieldnames)
    sys.exit(1)
for row in reader:
    for key in ["账号", "姓名", "手机", "部门", "职务"]:
        row[key] = (row[key] or "").strip()      # 去掉前后空格；这一行缺列时当成空
    if row["账号"] == "" and row["姓名"] == "":   # 空行（包括 Excel 留下的 ,,,,）跳过
        continue
    if row["账号"] == "" or row["姓名"] == "" or row["部门"] == "":
        print(f"第 {reader.line_num} 行的账号、姓名、部门不能为空：", row)
        sys.exit(1)
    row["账号"] = row["账号"].lower()              # 企业微信的账号不区分大小写，统一用小写比
    paths = []                                    # 部门路径：每一级去掉空格，重复的去掉
    for p in row["部门"].split(";"):
        parts = []
        for x in p.split("/"):
            parts.append(x.strip())
        p = "/".join(parts)
        if p not in paths:
            paths.append(p)
    row["部门"] = ";".join(paths)
    rows.append(row)
f.close()
print(f"表格里有 {len(rows)} 人")

# 2. 取两个 token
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

# 3. 现在的部门：sync_token 取全部部门 ID 和上级，app_token 逐个读名称
r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/department/simplelist",
                 params={"access_token": sync_token}, timeout=10)
result = r.json()
if result["errcode"] != 0:
    print("department/simplelist 失败：", result)
    sys.exit(1)
parent = {}           # 部门ID -> 上级部门ID
name = {}             # 部门ID -> 部门名称
for d in result["department_id"]:
    parent[d["id"]] = d["parentid"]
    r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/department/get",
                     params={"access_token": app_token, "id": d["id"]}, timeout=10)
    result2 = r.json()
    if result2["errcode"] != 0:
        print(f"读部门 {d['id']} 的名称失败，没法比对路径：", result2)
        sys.exit(1)
    name[d["id"]] = result2["department"]["name"]
    if "/" in name[d["id"]] and d["id"] != 1:
        print(f"部门「{name[d['id']]}」的名称里有 /，没法用路径表示，请先在后台改名")
        sys.exit(1)

# 每个部门的完整路径：从自己往上找，一直找到根部门（ID 1）为止。根部门的路径就是企业名称
path_of = {}          # 部门ID -> 路径，如 3 -> "技术部"
for dept_id in name:
    parts = []
    x = dept_id
    while x != 1 and x in name:
        parts.insert(0, name[x])
        x = parent[x]
    path_of[dept_id] = "/".join(parts)
path_of[1] = name[1]
id_of = {}            # 路径 -> 部门ID，和 path_of 反过来
for dept_id in path_of:
    id_of[path_of[dept_id]] = dept_id

# 4. 现在的成员：sync_token 取每个人在哪些部门
now_depts = {}        # userid -> [部门ID, ...]
cursor = ""
while True:
    body = {"limit": 10000}
    if cursor != "":
        body["cursor"] = cursor
    r = requests.post("https://qyapi.weixin.qq.com/cgi-bin/user/list_id",
                      params={"access_token": sync_token},
                      data=json.dumps(body, ensure_ascii=False).encode("utf-8"), timeout=10)
    result = r.json()
    if result["errcode"] != 0:
        print("user/list_id 失败：", result)
        sys.exit(1)
    for rec in result["dept_user"]:
        now_depts.setdefault(rec["userid"].lower(), []).append(rec["department"])
    cursor = result.get("next_cursor", "")
    if cursor == "":
        break

# 5. 比对，生成计划
csv_userids = []      # 表格里的账号
csv_paths = []        # 表格里出现的部门路径（连同它们的上级）
new_depts = []        # 要新建的部门路径，上级排在下级前面
new_users = []        # 要新增的人（表格的行）
update_users = []     # 要修改的人：(表格的行, 改什么)
for row in rows:
    csv_userids.append(row["账号"])
    want_paths = row["部门"].split(";")            # 一个人在几个部门，用 ; 隔开
    for p in want_paths:
        if p.startswith(name[1] + "/"):
            print(f"{row['账号']} 的部门「{p}」开头不要写企业名，从一级部门开始写")
            sys.exit(1)
        parts = p.split("/")
        for i in range(1, len(parts) + 1):        # 华东区/销售部 → 华东区、华东区/销售部
            sub = "/".join(parts[:i])
            if sub not in csv_paths:
                csv_paths.append(sub)
            if sub not in id_of and sub not in new_depts:
                new_depts.append(sub)
    if row["账号"] not in now_depts:
        new_users.append(row)
        continue
    # 企业微信里已经有这个人：读姓名和职务，连同部门一起和表格比
    r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/user/get",
                     params={"access_token": app_token, "userid": row["账号"]}, timeout=10)
    user = r.json()
    time.sleep(0.1)                               # 逐个读人，每次停 0.1 秒
    if user["errcode"] != 0:
        print(f"读 {row['账号']} 失败，没法比对，先退出：", user)
        sys.exit(1)
    changes = []
    if user["name"] != row["姓名"]:
        changes.append(f"姓名 {user['name']} → {row['姓名']}")
    if user.get("position", "") != row["职务"]:
        changes.append(f"职务 {user.get('position', '')} → {row['职务']}")
    now_paths = []
    for dept_id in now_depts[row["账号"]]:
        now_paths.append(path_of.get(dept_id, f"部门{dept_id}"))
    if sorted(now_paths) != sorted(want_paths):
        changes.append(f"部门 {'、'.join(now_paths)} → {'、'.join(want_paths)}")
    if changes:
        update_users.append((row, changes))

not_in_table = []     # 企业微信里有、表格里没有的人：只列出来，不动
for userid in now_depts:
    if userid not in csv_userids:
        not_in_table.append(userid)

# 同步完成后每个部门还剩几个人
count_after = {}      # 部门路径 -> 人数
for userid in not_in_table:
    for dept_id in now_depts[userid]:
        count_after[path_of[dept_id]] = count_after.get(path_of[dept_id], 0) + 1
for row in rows:
    for p in row["部门"].split(";"):
        count_after[p] = count_after.get(p, 0) + 1

# 要删除的部门：表格里没出现、同步后没人、也没有（不删的）下级部门。从最深的部门往上看
delete_depts = []     # 要删除的部门ID，下级排在上级前面
keep_depts = []       # 表格里没出现、但还不能删的部门
for dept_id in sorted(path_of, key=lambda x: path_of[x].count("/"), reverse=True):
    p = path_of[dept_id]
    if dept_id == 1 or p in csv_paths:
        continue
    kids = []
    for k in parent:
        if parent[k] == dept_id and k not in delete_depts:
            kids.append(k)
    if count_after.get(p, 0) == 0 and len(kids) == 0:
        delete_depts.append(dept_id)
    else:
        keep_depts.append(f"{p}（还有 {count_after.get(p, 0)} 人、{len(kids)} 个下级部门）")

# 6. 打印计划
print("\n== 要新建的部门 ==")
for p in new_depts:
    print("  ", p)
if not new_depts:
    print("   （无）")
print("== 要新增的人 ==")
for row in new_users:
    print("  ", row["账号"], row["姓名"], row["部门"])
if not new_users:
    print("   （无）")
print("== 要修改的人 ==")
for row, changes in update_users:
    print("  ", row["账号"], row["姓名"], "：", "；".join(changes))
if not update_users:
    print("   （无）")
print("== 要删除的空部门 ==")
for dept_id in delete_depts:
    print("  ", path_of[dept_id])
if not delete_depts:
    print("   （无）")
print("== 表格里没出现、但不删的部门 ==")
for text in keep_depts:
    print("  ", text)
if not keep_depts:
    print("   （无）")
print("== 企业微信里有、表格里没有的人（不动，只列出来）==")
for userid in not_in_table:
    now_paths = []
    for dept_id in now_depts[userid]:
        now_paths.append(path_of.get(dept_id, f"部门{dept_id}"))
    print("  ", userid, "现在在", "、".join(now_paths))
if not not_in_table:
    print("   （无）")
