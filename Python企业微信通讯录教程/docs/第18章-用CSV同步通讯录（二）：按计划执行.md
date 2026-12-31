# 第 18 章 用 CSV 同步通讯录（二）：按计划执行

> 第六部分 综合实战 · 用时约 12 分钟

## 这一章解决什么问题

第 17 章的程序打印出了同步计划。这一章写 `ch18_sync.py`：先生成同样的计划给你看，你输入 `yes` 后再执行：新建部门、新增和修改成员、最后删除空部门。重点是**执行顺序**：顺序错了，删部门会因为里面还有人而失败，调人会因为新部门还没建而没有部门 ID 可填。程序还要做到一步失败不影响别的，最后把失败的操作统一列出来。

## 开始之前

- 需要做完第 17 章，`ch17_plan.py` 打印出的计划你已经核对过；
- 用哪个 Secret：**两个**。写入（建部门、新增修改成员、删部门）全部用通讯录同步，权限必须是「API 编辑通讯录」（第 3 章 3.2）；读取和第 17 章一样；
- **这一章会改真实数据**：会新建、删除部门，修改员工所在部门。请先在测试企业里练，正式企业里每次运行前先跑一遍 `ch17_plan.py` 看计划；
- 本章的新概念：**执行顺序**、**失败不中断**。

---

## 18.1 用到的写接口

接口原文都在前面的章里，这里只列本章怎么用：

| 接口 | 方法 | 本章请求体 | 原文见 |
|---|---|---|---|
| `department/create` | POST | `{"name": "销售部", "parentid": 华东区的ID}`，返回新部门的 `id` | 第 14 章 14.1 |
| `user/create` | POST | `userid`、`name`、`mobile`、`department`（部门 ID 列表）、`position`、`to_invite` | 第 11 章 11.1 |
| `user/update` | POST | `userid`、`name`、`position`；部门有变化时再加 `department`。`department` 整体替换（第 12 章 12.1），正好就是「以表格为准」 | 第 12 章 12.1 |
| `department/delete` | GET | `?id=部门ID`。有成员（60005）或有子部门（60006）时删不掉 | 第 14 章 14.3 |

成员的两个接口在权限说明里写明「仅通讯录同步助手或第三方通讯录应用可调用」；全局错误码 48002 第 1 条也写明写通讯录接口只能由通讯录同步助手的 access_token 调用，所以四个接口都用 `sync_token`。

## 18.2 执行顺序

![执行顺序](images/ch18-01-执行顺序.png)

示意图，与真实界面可能有细节差异。

```mermaid
graph TB
    A["第 1–6 步：生成计划<br/>和第 17 章一样"] --> B{"输入 yes 吗"}
    B -- 不是 --> C["取消，什么都不改"]
    B -- 是 --> D["① 新建部门<br/>上级在前"]
    D --> E["② 新增、修改成员<br/>路径换成部门 ID"]
    E --> F["③ 删除空部门<br/>下级在前"]
    F --> G["打印失败的操作"]
```

| 顺序 | 为什么 |
|---|---|
| 部门里上级在前 | 建「华东区/销售部」时要填上级的 ID，上级得先建好。第 17 章生成 `new_depts` 时已经是上级在前 |
| 先建部门再放人 | `user/create`、`user/update` 的 `department` 填的是部门 ID，新部门建好才有 ID。⚠ 官方说创建成员时填了不存在的部门 ID 会在「待设置部门」下自动新建（第 11 章 11.6），所以更不能先放人 |
| 先调人再删部门 | 官方：不能删除含有子部门、成员的部门 |
| 删除时下级在前 | 同上，先删下级，上级才会空。第 17 章生成 `delete_depts` 时已经是下级在前 |

## 18.3 完整代码

新建 `D:\wecom-contact-py\ch18_sync.py`，改开头三行。第 1–6 步和 `ch17_plan.py` 一字不差（每章的程序都独立，所以这里再写一遍），从第 7 步开始是执行：

```python
# D:\wecom-contact-py\ch18_sync.py
# 读 staff.csv，和企业微信比对，打印同步计划；输入 yes 后按计划执行：建部门 → 新增和修改成员 → 删除空部门
# 第 1–6 步和 ch17_plan.py 完全一样，第 7 步起是执行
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

# 7. 确认。输入的不是 yes 就什么都不做
if not new_depts and not new_users and not update_users and not delete_depts:
    print("\n通讯录已经和表格一致，没有要做的事")
    sys.exit(0)
answer = input("\n确定按上面的计划执行吗？输入 yes 继续：")
if answer != "yes":
    print("已取消，没有改任何数据")
    sys.exit(0)
failed = []           # 失败的操作

# 8. 新建部门：上级在前，所以建下级时上级已经有 ID 了
for p in new_depts:
    if "/" in p:
        parent_path = p.rsplit("/", 1)[0]         # 华东区/销售部 → 华东区
        dept_name = p.rsplit("/", 1)[1]           # 华东区/销售部 → 销售部
    else:
        parent_path = name[1]                     # 一级部门的上级是根部门
        dept_name = p
    if parent_path not in id_of:
        failed.append(f"新建部门 {p}：上级部门没建成")
        continue
    body = {"name": dept_name, "parentid": id_of[parent_path]}
    r = requests.post("https://qyapi.weixin.qq.com/cgi-bin/department/create",
                      params={"access_token": sync_token},
                      data=json.dumps(body, ensure_ascii=False).encode("utf-8"), timeout=10)
    result = r.json()
    if result["errcode"] == 0:
        id_of[p] = result["id"]
        print(f"√ 新建部门 {p}（ID {result['id']}）")
    else:
        failed.append(f"新建部门 {p}：errcode {result['errcode']}")

# 9. 新增和修改成员。部门路径换成部门 ID；路径对应的部门没建成，这个人就跳过
todo = []             # 要处理的人：(表格的行, 改什么)。先放新增的（改什么写 None），再放修改的
for row in new_users:
    todo.append((row, None))
for row, changes in update_users:
    todo.append((row, changes))
for row, changes in todo:
    dept_ids = []
    for p in row["部门"].split(";"):
        if p in id_of:
            dept_ids.append(id_of[p])
    if len(dept_ids) != len(row["部门"].split(";")):
        failed.append(f"{row['账号']}：有部门没建成，跳过")
        continue
    if changes is None:
        api = "create"
        action = "新增"
        body = {"userid": row["账号"], "name": row["姓名"], "mobile": row["手机"],
                "department": dept_ids, "position": row["职务"], "to_invite": False}
    else:
        api = "update"
        action = "修改"       # 手机号不改：已激活的人只能本人改，自建应用也读不到手机号没法比对
        body = {"userid": row["账号"], "name": row["姓名"], "position": row["职务"]}
        for c in changes:
            if c.startswith("部门 "):
                body["department"] = dept_ids    # 部门变了才传：部门是整体替换，没变就不碰
    r = requests.post(f"https://qyapi.weixin.qq.com/cgi-bin/user/{api}",
                      params={"access_token": sync_token},
                      data=json.dumps(body, ensure_ascii=False).encode("utf-8"), timeout=10)
    result = r.json()
    time.sleep(0.1)
    if result["errcode"] == 0:
        print(f"√ {action} {row['账号']} {row['姓名']}")
    else:
        failed.append(f"{row['账号']}：errcode {result['errcode']}")

# 10. 删除空部门：下级在前。人都调走以后才能删，所以放在最后
for dept_id in delete_depts:
    r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/department/delete",
                     params={"access_token": sync_token, "id": dept_id}, timeout=10)
    result = r.json()
    if result["errcode"] == 0:
        print(f"√ 删除部门 {path_of[dept_id]}")
    else:
        failed.append(f"删除部门 {path_of[dept_id]}：errcode {result['errcode']}")

if failed:
    print("\n完成，但有失败的操作：")
    for text in failed:
        print("  ×", text)
else:
    print("\n完成，全部成功")
```

第 7 步起的说明：

| 代码 | 作用 |
|---|---|
| `if not new_depts and not ...: sys.exit(0)` | 计划是空的，说明已经一致，不用问 |
| `input(...)` 和 `if answer != "yes"` | 和第 13 章删除成员一样，只有输入 `yes` 才执行 |
| `p.rsplit("/", 1)` | 从右边按最后一个 `/` 切成两段：`华东区/销售部` → `["华东区", "销售部"]`，前面是上级路径，后面是要建的部门名称 |
| `parent_path = name[1]` | 一级部门的上级是根部门，根部门的路径就是企业名称（第 17 章第 3 步） |
| `id_of[p] = result["id"]` | 建好后马上把新部门的 ID 记进字典，后面建下级、放人都要用 |
| `if parent_path not in id_of` | 上级没建成，下级就不建，记为失败 |
| `todo` | 每一项是（表格的行, 改什么）：先放新增的人（改什么写 `None`），再放修改的人，用同一段代码处理。`if changes is None` 就是新增 |
| `body["department"] = dept_ids` 只在部门有变化时加 | 部门没变就不传 `department`，不去动它。⚠ 重新提交部门时，部门负责人（`is_leader_in_dept`）会不会被清掉，官方没写，未核实；少传一次就少一分风险 |
| `time.sleep(0.1)` | 逐个写人，每次停 0.1 秒（第 16 章 16.6） |
| 账号是小写的 | 第 1 步把表格里的账号统一转成了小写，新增的成员账号也是小写 |
| `if len(dept_ids) != len(...)` | 这个人有部门没建成，就跳过他，不会把他放到不完整的部门列表里 |
| `"to_invite": False` | 和第 11 章一样，测试时不发邀请。**正式使用时删掉这一项**，新员工才会收到邀请 |
| 修改时不传 `mobile` | 已激活的成员手机号只能本人改（第 12 章 12.1） |
| `failed.append(...)` 和 `continue` | 一步失败记下来，接着做下一步，最后统一打印 |

## 18.4 运行结果

```
PS D:\wecom-contact-py> py ch18_sync.py
表格里有 4 人

== 要新建的部门 ==
   华东区
   华东区/销售部
...（中间和第 17 章 17.7 的计划一样）...
== 企业微信里有、表格里没有的人（不动，只列出来）==
   （无）

确定按上面的计划执行吗？输入 yes 继续：yes
√ 新建部门 华东区（ID 4）
√ 新建部门 华东区/销售部（ID 5）
√ 新增 wangwu 王五
√ 修改 zhangsan 张三
√ 修改 zhaoliu 赵六
√ 删除部门 销售部

完成，全部成功
```

（模拟接口实测，⚠ 真实服务器未实机验证。部门 ID 是企业微信分配的，你的会不一样。）

![执行结果](images/ch18-02-执行结果.png)

示意图，与真实界面可能有细节差异。

执行后运行第 8 章的 `ch08_departments.py` 看组织架构（模拟接口实测）：

```
共 4 个部门： [...]
示例科技有限公司（ID 1）
    技术部（ID 3）
    华东区（ID 4）
        销售部（ID 5）
```

**看到什么算做对**：后台的组织架构和第 17 章 17.3 的「同步后」一致；再运行一次 `ch18_sync.py`，打印「通讯录已经和表格一致，没有要做的事」。

输入的不是 `yes`：

```
确定按上面的计划执行吗？输入 yes 继续：no
已取消，没有改任何数据
```

## 18.5 改坏一处试试

### 改坏 1：表格里的部门名称有非法字符

把表格里的 `华东区/销售部` 都改成 `华东*区/销售部`（部门名称不能含 `*`，第 14 章），输入 yes 后：

```
√ 新增 wangwu 王五

完成，但有失败的操作：
  × 新建部门 华东*区：errcode 60009
  × 新建部门 华东*区/销售部：上级部门没建成
  × zhangsan：有部门没建成，跳过
  × zhaoliu：有部门没建成，跳过
  × 删除部门 销售部：errcode 60005
```

（模拟接口实测）一个部门建失败，连锁的几步都被安全地跳过了：下级部门不建，张三、赵六不调，销售部里还有人，删除时企业微信返回 60005 拒绝了。没有任何人被放错地方。改正表格再运行一次，程序会接着把剩下的做完（王五已经有了，不会再新增）。

### 改坏 2：通讯录同步的权限是只读

到后台「管理工具 → 通讯录同步」把权限改成「读取通讯录」，再运行并输入 yes：

```
完成，但有失败的操作：
  × 新建部门 华东区：errcode 48002
  × 新建部门 华东区/销售部：上级部门没建成
  × wangwu：errcode 48002
  × zhangsan：有部门没建成，跳过
  × zhaoliu：有部门没建成，跳过
  × 删除部门 销售部：errcode 48002
```

（模拟接口实测，⚠ 只读时真实服务器的错误码未核实）计划能生成（读接口不受影响），写入全部失败。到后台把权限改成「API 编辑通讯录」。

## 18.6 什么时候改用异步导入

本章的做法每个部门、每个人调一次接口，一千人的企业也就一两千次调用，几分钟内完成，而且每一步都能看到结果。几万人的企业可以考虑附录 B 的异步导入（`batch/syncuser`、`batch/replaceparty`），但要注意：异步导入的部门列只能填部门 ID，`replaceparty` 会删掉文件里没有的空部门，提交后不能先预览。

## 🧱 类比

搬家公司按清单干活：先把新柜子装好（建部门），再把东西搬进去（调人），最后把搬空的旧柜子拆走（删部门）。新柜子没装好，要放进去的东西就先留在原地，不会随手塞到别的柜子里。

## ⚠ 问题处理

### 问题 1：执行到一半失败了

- **现象**：最后打印「完成，但有失败的操作」。
- **原因**：每一行后面的 errcode 说明了原因，按第 16 章 16.3 速查。常见的有 60009（部门名称有非法字符）、60104（新员工的手机号被别人占用）、48002（权限不对）。
- **处理步骤**：改正表格或后台设置，**直接再运行一次**。已经做完的部分在比对时已经一致，不会重复做，程序只会处理剩下的。如果再运行后同一项还出现在计划里，说明表格写法和企业微信不一致，按第 17 章问题 2 检查。
- **怎样算处理好**：再运行时打印「完成，全部成功」，或者「通讯录已经和表格一致」。

### 问题 2：同步后某些人从根部门「消失」了

- **现象**：张三原来同时挂在根部门和销售部，同步后只在华东区/销售部。
- **原因**：表格里只写了一个部门，`user/update` 的部门是整体替换，以表格为准。
- **处理步骤**：要保留多个部门，表格里用 `;` 写全，例如 `示例科技有限公司;华东区/销售部`。
- **怎样算处理好**：再运行 `ch17_plan.py`，这个人的部门变化符合预期。

### 问题 3：想删的空部门没被删

- **现象**：某个部门已经没人了，计划里却在「不删的部门」或根本没出现。
- **原因**：① 表格里还写着它（或它的下级），按规则不删；② 表格外的人还在里面（看「表格里没有的人」名单）；③ 它下面还有不删的下级部门。
- **处理步骤**：看「表格里没出现、但不删的部门」那一行写的人数和下级部门数，按原因处理。表格外的人要按第 13 章另外处理。
- **怎样算处理好**：再运行，这个部门出现在「要删除的空部门」里。

### 问题 4：误把正式企业的部门删了

- **现象**：执行后发现删掉了不该删的部门。
- **原因**：表格不全（漏写了一个还在用的部门，而且它刚好没人），执行前没仔细看计划。
- **处理步骤**：部门删除后不能恢复，用第 14 章重新新建（部门 ID 会变，用到这个部门 ID 的地方要跟着改）。
- **怎样算处理好**：部门重新出现在组织架构里。
- **怎样预防**：每次先运行 `ch17_plan.py`，重点看「要删除的空部门」；先用 `ch17_ex1.py` 检查表格。

## 🎯 动手练习（选做）

运行 `ch18_sync.py` 并输入 yes 之后，再运行第 17 章的 `ch17_plan.py`，确认计划里每一项都是「（无）」。这一步就是同步后的核对。

验收标准：六个列表都打印「（无）」。

## 📌 一句话总结

先看计划再输入 yes，按「上级在前建部门 → 新增修改成员 → 下级在前删空部门」的顺序执行，一步失败只跳过受影响的部分，改正后再运行一次就能补齐。

## 下一章

全书正文到此结束。[附录 A 代码清单和官方文档](附录A-代码清单和官方文档.md) 列出全部程序和接口文档；[附录 B 本书没讲的通讯录功能](附录B-本书没讲的通讯录功能.md) 简单介绍异步批量导入导出、通讯录变更回调和数据库对接。

---

## 参考答案

### 练习

```
PS D:\wecom-contact-py> py ch17_plan.py
表格里有 4 人

== 要新建的部门 ==
   （无）
== 要新增的人 ==
   （无）
== 要修改的人 ==
   （无）
== 要删除的空部门 ==
   （无）
== 表格里没出现、但不删的部门 ==
   （无）
== 企业微信里有、表格里没有的人（不动，只列出来）==
   （无）
```

（模拟接口实测，先运行了 `ch18_sync.py` 并输入 yes）

## 参考资料

- [创建部门](https://developer.work.weixin.qq.com/document/path/90205)
- [删除部门](https://developer.work.weixin.qq.com/document/path/90207)
- [创建成员](https://developer.work.weixin.qq.com/document/path/90195)
- [更新成员](https://developer.work.weixin.qq.com/document/path/90197)
- [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)（48002、60005、60009）
