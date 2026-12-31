# 第 17 章 用 CSV 同步通讯录（一）：比对并生成计划

> 第六部分 综合实战 · 用时约 13 分钟

## 这一章解决什么问题

人事部门给你一份员工表，要求企业微信「和这张表一致」：有新部门要建，有新员工要加，有人调了部门，有的部门人全调走了，空部门要删掉。逐个在后台点很慢，也容易漏。

这件事分两章做。这一章写 `ch17_plan.py`：读 `staff.csv`，和企业微信现在的通讯录比对，**只打印要做什么，不改任何数据**。第 18 章再按计划真正执行。先看计划、确认没问题再动手，是批量改通讯录最重要的习惯。

## 开始之前

- 需要学过第 7、8、9 章（读 userid、部门、成员详情）和第 11–14 章（新增、修改成员，新建、删除部门）；
- 用哪个 Secret：**两个**。通讯录同步取部门 ID 和成员 ID，自建应用读部门名称、姓名和职务；
- 本章程序只读不写，在正式企业里运行也不会改任何东西。第 18 章才会改数据，请先在测试企业里练；
- 本章的新概念：**CSV 读取（csv.DictReader）**、**部门路径**、**同步计划**。

---

## 17.1 先定规则

同步之前，要先说清楚「一致」是什么意思。本书的规则：

![比对规则](images/ch17-03-比对规则.png)

示意图，与真实界面可能有细节差异。

| 情况 | 怎么处理 |
|---|---|
| 表格里的部门，企业微信里没有 | 新建（连同没有的上级部门） |
| 表格里的人，企业微信里没有 | 新增 |
| 表格里的人，企业微信里有，姓名、职务、部门有一项不同 | 修改 |
| 企业微信里有、表格里没有的人 | **不动**，只列出名单，由你决定怎么处理（第 13 章禁用或删除） |
| 表格里没出现、同步后没人、也没有下级部门的部门 | 删除。下级空部门先删掉，删完后上级如果也没人、也不在表格里，一起删 |
| 表格里没出现、但同步后还有人或还有下级部门的部门 | 不删，列出来 |
| 根部门 | 永远不删 |

为什么「表格里没有的人」不动：员工表常常不全（外包、实习生、顾问不在人事系统里），自动禁用很容易误伤。为什么空部门只删「表格里没出现」的：有的部门刚建好、下个月才放人，表格里写着它就说明还要用。

## 17.2 表格格式

![staff表格](images/ch17-01-staff表格.png)

示意图，与真实界面可能有细节差异。

`D:\wecom-contact-py\staff.csv`（仓库里的 [code/staff.csv](../code/staff.csv)）：

```
账号,姓名,手机,部门,职务
zhangsan,张三,13800000001,华东区/销售部,销售经理
lisi,李四,13800000002,技术部,开发工程师
zhaoliu,赵六,13800000004,华东区/销售部,销售员
wangwu,王五,13800000003,技术部,测试工程师
```

| 列 | 说明 |
|---|---|
| 账号 | userid，企业微信里唯一（第 1 章 1.3）。企业微信的账号不区分大小写，程序读表格时统一转成小写再比 |
| 姓名、职务 | 和企业微信里不同就修改 |
| 手机 | 只在新增时用。已有的人不改手机号：已激活的成员只能本人改（第 12 章），新建的自建应用也读不到手机号，没法比对（第 9 章） |
| 部门 | **从一级部门开始的完整路径**，用 `/` 分隔，例如 `华东区/销售部`；开头不写企业名。一个人在几个部门，用 `;` 隔开。人直接挂在根部门下时，只写企业名，例如 `示例科技有限公司` |

每个格子前后的空格、路径里 `/` 两边的空格，程序会自动去掉；整行是空的（包括 Excel 留下的 `,,,,`）会跳过；账号、姓名、部门有一个是空的，程序打印第几行后退出。

为什么部门要写完整路径：部门名称可以重名。同步过程中企业里会同时有两个「销售部」（一个直接在根部门下，一个在华东区下），只写「销售部」分不清是哪个。路径还告诉程序上级是谁，缺了就能逐级建出来。

用 Excel 编辑后保存时，「保存类型」选 **CSV UTF-8（逗号分隔）**。选成普通的「CSV（逗号分隔）」会存成 GBK 编码，程序读的时候会报错（本章「问题处理」的问题 1）。

## 17.3 这个例子要做的事

示例企业现在是：根部门下有销售部（张三、赵六）和技术部（李四），张三同时挂在根部门。按上面的表格同步后：

![同步前后的组织架构](images/ch17-02-同步前后的组织架构.png)

示意图，与真实界面可能有细节差异。

## 17.4 用到的接口

全是前面讲过的读接口，本章不调写接口：

| 接口 | 用哪个 token | 做什么 | 原文见 |
|---|---|---|---|
| `gettoken` | 两个都取 | 取 token | 第 6 章 6.1 |
| `department/simplelist` | `sync_token` | 全部部门 ID 和上级 ID | 第 8 章 8.1 |
| `department/get` | `app_token` | 每个部门的名称 | 第 8 章 8.2 |
| `user/list_id` | `sync_token` | 每个人现在在哪些部门 | 第 7 章 7.1 |
| `user/get` | `app_token` | 表格里已有的人现在的姓名、职务 | 第 9 章 9.1 |

## 17.5 流程

```mermaid
graph TB
    A["读 staff.csv"] --> B["取 sync_token<br/>和 app_token"]
    B --> C["读全部部门<br/>算出每个部门的路径"]
    C --> D["user/list_id<br/>每个人现在在哪些部门"]
    D --> E["逐行比对<br/>新部门、新增、修改"]
    E --> F["算同步后的人数<br/>找出要删的空部门"]
    F --> G["打印计划"]
```

## 17.6 完整代码

新建 `D:\wecom-contact-py\ch17_plan.py`，改开头三行；`staff.csv` 放在同一个目录：

```python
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
```

程序比前面的长，但每一段都是前面学过的东西，按注释的编号看：

| 段 | 做什么 | 新的写法 |
|---|---|---|
| 1 | 读 CSV | `csv.DictReader(f)` 每次给出一行，是一个字典，键是第一行的列名，所以能用 `row["部门"]` 取值；`reader.fieldnames` 是列名列表，不对就退出；`reader.line_num` 是当前读到文件第几行。`encoding="utf-8-sig"` 能读 Excel 存的「CSV UTF-8」（开头带 BOM 标记，第 10 章 10.4）。`(row[key] or "").strip()`：这一行缺列时值是 `None`，`or ""` 把它当成空字符串，再去掉前后空格。账号转小写、部门路径每一级去空格、去掉重复，后面的比较就都用统一后的写法 |
| 2 | 取两个 token | 和第 6 章一样 |
| 3 | 部门 ID ↔ 路径 | 第 8 章的两个接口。部门名称里有 `/` 时没法用路径表示，直接退出。`while x != 1` 从部门自己往上找上级，把名称一个个插到最前面，就得到「华东区/销售部」这样的路径；`id_of` 是反过来的字典，用路径查部门 ID |
| 4 | 每个人在哪些部门 | 第 7 章的循环。`now_depts.setdefault(userid, []).append(部门)` 把同一个人的多条记录收到一个列表里；userid 也转成小写，和表格一致 |
| 5 | 比对 | `row["部门"].split(";")` 拆出多个部门；`parts[:i]` 依次取出「华东区」「华东区/销售部」，没有的就记进 `new_depts`，上级自然排在下级前面。路径以企业名开头时退出。已有的人用 `user/get` 读回来比姓名、职务，部门路径排序后再比（顺序不同不算变化）；每读一个人停 0.1 秒（第 16 章 16.6）。读某个人失败就退出：没读到他现在的情况，后面算空部门就会算错 |
| 5（续） | 找空部门 | 先算同步后每个部门的人数：表格里的人算在表格写的部门，表格外的人还在原部门。再从最深的部门往上看（路径里 `/` 越多越深），没人、没有留下的下级、表格里也没出现，就记进 `delete_depts`。先看下级，是因为下级删掉后上级可能也空了 |
| 6 | 打印计划 | 列表是空的就打印「（无）」 |

## 17.7 运行结果

```
PS D:\wecom-contact-py> py ch17_plan.py
表格里有 4 人

== 要新建的部门 ==
   华东区
   华东区/销售部
== 要新增的人 ==
   wangwu 王五 技术部
== 要修改的人 ==
   zhangsan 张三 ： 部门 示例科技有限公司、销售部 → 华东区/销售部
   zhaoliu 赵六 ： 部门 销售部 → 华东区/销售部
== 要删除的空部门 ==
   销售部
== 表格里没出现、但不删的部门 ==
   （无）
== 企业微信里有、表格里没有的人（不动，只列出来）==
   （无）
```

（模拟接口实测，⚠ 真实服务器未实机验证）

**看到什么算做对**：计划和 17.3 的图一致。李四在表格里，但姓名、职务、部门都没变，所以不在「要修改的人」里。

把表格里赵六那一行删掉，再运行（模拟接口实测）：

```
== 要修改的人 ==
   zhangsan 张三 ： 部门 示例科技有限公司、销售部 → 华东区/销售部
== 要删除的空部门 ==
   （无）
== 表格里没出现、但不删的部门 ==
   销售部（还有 1 人、0 个下级部门）
== 企业微信里有、表格里没有的人（不动，只列出来）==
   zhaoliu 现在在 销售部
```

赵六不在表格里，所以不动；他还在销售部，所以销售部不删。这正是 17.1 定的规则。

## 17.8 改坏一处试试

| 改哪里 | 结果 | 实测 |
|---|---|---|
| 用 Excel 存成普通「CSV（逗号分隔）」（GBK 编码） | `UnicodeDecodeError: 'utf-8' codec can't decode byte 0xd5 in position 0: invalid continuation byte` | 实测（把文件转成 GBK） |
| 第一行的「账号」改成「帐号」 | `第一行的列名必须正好是：账号,姓名,手机,部门,职务，现在是： ['帐号', '姓名', '手机', '部门', '职务']` | 实测 |
| 李四的部门写成 `示例科技有限公司/技术部` | `lisi 的部门「示例科技有限公司/技术部」开头不要写企业名，从一级部门开始写` | 模拟接口 |
| 末尾加一行 `zz,某人`（缺了部门） | `第 6 行的账号、姓名、部门不能为空： {...}` | 实测 |
| 自建应用的可见范围不含某个部门 | `读部门 N 的名称失败，没法比对路径`，程序退出 | 模拟接口 |

读部门名称、读成员失败时都直接退出，不带着不全的信息接着比：路径算错了，会把已有的部门当成新部门，把用着的部门当成空部门。

## 🧱 类比

像搬家前列清单：新家要买哪些柜子（新建部门），哪些东西搬进哪个柜子（新增、修改），旧柜子搬空了扔掉（删除空部门），不在清单上的东西先不动、单独记一笔。清单列好、核对过，再叫搬家公司（第 18 章）。

## ⚠ 问题处理

### 问题 1：UnicodeDecodeError

- **现象**：运行就报 `UnicodeDecodeError: 'utf-8' codec can't decode byte ...`。
- **原因**：CSV 存成了 GBK 编码（Excel 的「CSV（逗号分隔）」）。
- **处理步骤**：用 Excel 打开，「另存为」，保存类型选「CSV UTF-8（逗号分隔）」，覆盖保存。
- **怎样算处理好**：程序打印「表格里有 N 人」。

### 问题 2：已有的部门被列成「要新建的部门」

- **现象**：明明有「技术部」，计划里却要新建「技术部」。
- **原因**：表格里的路径和企业微信里的不一样：用了全角斜杠「／」、名称有错字或多了字、层级写错（漏写或多写了上级）。前后空格和 `/` 两边的空格程序会去掉，企业名开头程序会报错退出，这两种不会造成这个问题。
- **处理步骤**：运行第 8 章的 `ch08_departments.py` 看企业微信里的真实名称和层级，按它改表格。
- **怎样算处理好**：计划里不再出现这个部门。
- **怎样预防**：部门那一列从企业微信里复制，不手打。

### 问题 3：列名不对

- **现象**：打印「第一行的列名必须正好是：账号,姓名,手机,部门,职务」后退出。
- **原因**：表格第一行的列名和程序里写的不一致，或者第一行前面还有标题行。
- **处理步骤**：第一行改成正好是 `账号,姓名,手机,部门,职务`。
- **怎样算处理好**：程序正常打印计划。

### 问题 4：「读 xxx 失败，没法比对，先退出」

- **现象**：程序打印「读 lisi 失败，没法比对，先退出」，后面是 errcode。
- **原因**：看 errcode。45009 是调用太频繁（模拟接口实测：限制调用次数时出现）；60111 是这个人不在自建应用的可见范围里，一般可见范围漏了部门时第 3 步读部门名称就已经退出了，这里比较少见。
- **处理步骤**：45009 等 1 分钟再运行；60111 把可见范围设成根部门（第 4 章 4.2）。
- **怎样算处理好**：程序打印出完整的计划。

## 🎯 动手练习（选做）

写 `ch17_ex1.py`：同步之前先检查 `staff.csv`，不调用任何接口。检查：第一行的列名、账号重复（不区分大小写）、账号或姓名为空、部门为空或写法不对（以 `/` 开头或结尾、有 `//`、用了全角「／」）、同一行里部门写了两次。行号用 `reader.line_num`，空行跳过。有问题就打印第几行、什么问题；没问题打印「检查通过」。

验收标准：示例表格打印「√ 检查通过，共 4 人」；在末尾加一行 `ZhangSan,张三二,13800000009,/销售部,销售员`，能报出账号重复和部门写法不对。

## 📌 一句话总结

先定好同步规则，用 CSV 的完整部门路径和企业微信比对，打印出新建、新增、修改、删除空部门和表格外的人，只看不改。

## 下一章

[第 18 章 用 CSV 同步通讯录（二）：按计划执行](第18章-用CSV同步通讯录（二）：按计划执行.md)：确认计划后按「建部门 → 改人 → 删空部门」的顺序执行。

---

## 参考答案

### 练习

```python
# D:\wecom-contact-py\ch17_ex1.py（第 17 章练习的参考答案）
# 同步前先检查 staff.csv：列名、账号重复、账号姓名部门为空、部门路径写法。不调用任何接口
import csv

CSV_FILE = "staff.csv"

problems = []
seen = []             # 已经出现过的账号（小写）
count = 0
f = open(CSV_FILE, encoding="utf-8-sig", newline="")
reader = csv.DictReader(f)
if reader.fieldnames != ["账号", "姓名", "手机", "部门", "职务"]:
    problems.append(f"第 1 行的列名必须正好是：账号,姓名,手机,部门,职务，现在是 {reader.fieldnames}")
else:
    for row in reader:
        line = reader.line_num                    # 这一行在文件里是第几行（空行也算）
        userid = (row["账号"] or "").strip()
        user_name = (row["姓名"] or "").strip()
        dept = (row["部门"] or "").strip()
        if userid == "" and user_name == "":
            continue                              # 空行，同步程序也会跳过
        count = count + 1
        if userid == "":
            problems.append(f"第 {line} 行：账号是空的")
        elif userid.lower() in seen:              # 企业微信检查账号时不区分大小写
            problems.append(f"第 {line} 行：账号 {userid} 重复")
        seen.append(userid.lower())
        if user_name == "":
            problems.append(f"第 {line} 行：姓名是空的")
        paths = []
        for p in dept.split(";"):
            p = p.strip()
            if p == "" or p.startswith("/") or p.endswith("/") or "//" in p or "／" in p:
                problems.append(f"第 {line} 行：部门「{dept}」写法不对")
            elif p in paths:
                problems.append(f"第 {line} 行：部门「{p}」写了两次")
            paths.append(p)
f.close()

if problems:
    for text in problems:
        print("×", text)
else:
    print(f"√ 检查通过，共 {count} 人")
```

示例表格：

```
PS D:\wecom-contact-py> py ch17_ex1.py
√ 检查通过，共 4 人
```

末尾加上 `ZhangSan,张三二,13800000009,/销售部,销售员` 和 `lisi2,,13800000008,技术部//一组,开发` 两行：

```
× 第 6 行：账号 ZhangSan 重复
× 第 6 行：部门「/销售部」写法不对
× 第 7 行：姓名是空的
× 第 7 行：部门「技术部//一组」写法不对
```

（实测）`userid.lower()`：企业微信检查账号唯一时忽略大小写（第 11 章 11.1），所以 `ZhangSan` 和 `zhangsan` 算重复。

## 参考资料

- [获取子部门ID列表](https://developer.work.weixin.qq.com/document/path/95350)
- [获取单个部门详情](https://developer.work.weixin.qq.com/document/path/95351)
- [获取成员ID列表](https://developer.work.weixin.qq.com/document/path/96067)
- [读取成员](https://developer.work.weixin.qq.com/document/path/90196)
- [Python csv 模块](https://docs.python.org/zh-cn/3/library/csv.html)
