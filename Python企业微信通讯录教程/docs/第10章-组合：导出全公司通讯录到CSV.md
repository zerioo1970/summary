# 第 10 章 组合：导出全公司通讯录到 CSV

> 第三部分 读通讯录 · 用时约 9 分钟

## 这一章解决什么问题

把第 7、8、9 章串起来，做一个实际能用的小工具：导出全公司的通讯录（账号、姓名、部门名称、职务、状态）到 `contacts.csv`，双击用 Excel 打开。这个程序同时用两个 token，是第 2 章「一个程序同时用两个」的完整例子。

## 开始之前

- 需要做完第 7–9 章，三个程序都能跑通；
- 用哪个 Secret：**两个**。`sync_token` 取全部 userid 和部门 ID，`app_token` 读部门名称和成员详情；
- 本章没有新接口，新概念：**CSV 文件**、**utf-8-sig 编码**。

---

## 10.1 用到的接口（回顾）

| 接口 | 方法 | 用哪个 token | 在本章做什么 | 详见 |
|---|---|---|---|---|
| `user/list_id` | POST | `sync_token` | 取全部 userid | 第 7 章 7.1 |
| `department/simplelist` | GET | `sync_token` | 取全部部门 ID | 第 8 章 8.1 |
| `department/get` | GET | `app_token` | 读部门名称 | 第 8 章 8.2 |
| `user/get` | GET | `app_token` | 读姓名、部门 ID、职务、状态 | 第 9 章 9.1 |

为什么不全用一个 token：`user/list_id` 只支持通讯录同步 Secret；`user/get`、`department/get` 在新 IP 上对通讯录同步停用了。自建应用虽然也能用别的接口按部门读人，但只能读可见范围内的；用 `sync_token` 取 userid 能保证一个不漏，读不到的人会出现在失败名单里，一眼就能看出可见范围有没有设全。

## 10.2 流程

![两个token各负责哪一步](images/ch10-01-两个token各负责哪一步.png)

示意图，与真实界面可能有细节差异。

```mermaid
graph TB
    A["取 sync_token<br/>和 app_token"] --> B["sync_token：<br/>user/list_id 取 userid"]
    B --> C["sync_token：simplelist<br/>app_token：department/get"]
    C --> D["dept_names 字典<br/>部门ID → 名称"]
    D --> E["app_token：逐个 user/get<br/>写一行 CSV"]
    E --> F["打印读取失败的名单"]
```

## 10.3 完整代码

新建 `D:\wecom-contact-py\ch10_export_csv.py`，改开头三行：

```python
# D:\wecom-contact-py\ch10_export_csv.py
# 导出全公司通讯录到 contacts.csv：sync_token 取全部 userid，app_token 读部门名称和成员详情
import csv
import json
import sys
import time
import requests

CORP_ID = "ww1234567890abcdef"       # 企业ID
SYNC_SECRET = "通讯录同步的Secret"    # 通讯录同步的 Secret：取全部 userid
APP_SECRET = "自建应用的Secret"       # 自建应用的 Secret：读部门名称、成员详情
OUT_FILE = "contacts.csv"            # 导出的文件名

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
    names = []
    for dept_id in user["department"]:
        names.append(dept_names.get(dept_id, f"部门{dept_id}"))
    writer.writerow([user["userid"], user["name"], "、".join(names),
                     user.get("position", ""), status_text.get(user["status"], user["status"])])
    print("已导出", user["userid"], user["name"])
f.close()

print(f"完成：{OUT_FILE} 写入 {len(userids) - len(failed)} 人")
if failed:
    print("读取失败的成员：", "，".join(failed))
```

第 1–3 段和前面三章几乎一样，新的是第 4 段：

| 代码 | 作用 |
|---|---|
| `open(OUT_FILE, "w", newline="", encoding="utf-8-sig")` | 新建文件准备写。`newline=""` 是 csv 模块要求的写法，不写会多出空行；`utf-8-sig` 见 10.4 |
| `csv.writer(f)` / `writer.writerow([...])` | Python 自带的 csv 模块，一个列表写成一行，内容里有逗号时会自动加引号 |
| `dept_names.get(dept_id, f"部门{dept_id}")` | 部门 ID 换成名称；万一字典里没有，用「部门2」这样的文字代替，不报错 |
| `"、".join(names)` | 一个人在几个部门，用顿号连起来 |
| `failed.append(...)` 和 `continue` | 某人读失败就记下来，跳过他接着读下一个 |
| `time.sleep(0.1)` | 每读一个人停 0.1 秒，读失败也停（放在判断 errcode 之前）。企业微信对调用频率有限制，超了报 45009；人多时慢一点更稳 |
| `f.close()` | 写完关闭文件，内容才完整保存 |

## 10.4 CSV 和 utf-8-sig

CSV（Comma-Separated Values，逗号分隔值）就是用逗号分隔各列的纯文本文件，Excel 能直接打开。

| 保存时的编码 | 双击用 Excel 打开 |
|---|---|
| `utf-8` | 中文是乱码。中文 Windows 的 Excel 把没有标记的文本当成 GBK |
| `utf-8-sig` | 正常。它在文件开头加了 3 个字节的标记（BOM），告诉 Excel 这是 UTF-8 |

⚠ Excel 打开的效果未实机验证（编写环境没有 Excel），这是中文 Windows 上 Excel 的常见行为。

## 10.5 运行结果

```
PS D:\wecom-contact-py> py ch10_export_csv.py
共 3 个成员
共 3 个部门
已导出 zhangsan 张三
已导出 lisi 李四
已导出 zhaoliu 赵六
完成：contacts.csv 写入 3 人
```

（模拟接口实测，⚠ 真实服务器未实机验证）

生成的 `contacts.csv` 内容：

```
账号,姓名,部门,职务,状态
zhangsan,张三,示例科技有限公司、销售部,销售经理,已激活
lisi,李四,技术部,开发工程师,已激活
zhaoliu,赵六,销售部,销售员,未激活
```

![Excel打开contacts](images/ch10-02-Excel打开contacts.png)

示意图，与真实界面可能有细节差异。

**看到什么算做对**：`D:\wecom-contact-py` 里多了 `contacts.csv`，人数和后台一致，部门是名称不是数字。

## 10.6 改坏一处试试

代码不改，把「通讯录助手」的可见范围改成只有销售部，再运行：

```
共 3 个成员
共 3 个部门
已导出 zhangsan 张三
已导出 zhaoliu 赵六
完成：contacts.csv 写入 2 人
读取失败的成员： lisi（errcode 60111）
```

文件里张三的部门只剩「销售部」：

```
账号,姓名,部门,职务,状态
zhangsan,张三,销售部,销售经理,已激活
zhaoliu,赵六,销售部,销售员,未激活
```

（模拟接口实测）**试完把可见范围改回根部门**（第 4 章 4.2）。两点值得注意：

- `sync_token` 取到了全部 3 个人，`app_token` 读不到李四，所以李四出现在失败名单里，不会悄悄漏掉；
- 张三本来在根部门和销售部，`user/get` 只返回应用有查看权限的部门（官方《读取成员》：department 默认仅返回该应用有查看权限的部门ID），所以根部门没了。导出的部门不全时，也要先查可见范围。

## 🧱 类比

像做一份全员花名册：先找人事专员（sync_token）要一份全员工号清单，再拿借阅卡（app_token）逐个调档案抄姓名和部门。借阅卡范围不够时，清单上有、档案调不出来的人单独列出来。

## ⚠ 问题处理

### 问题 1：Excel 打开是乱码

- **现象**：双击 `contacts.csv`，中文是乱码。
- **原因**：保存时用了 `encoding="utf-8"`。
- **处理步骤**：改成 `encoding="utf-8-sig"`，重新运行。
- **怎样算处理好**：双击打开中文正常。

### 问题 2：PermissionError

- **现象**：运行时报 `PermissionError: [Errno 13] Permission denied: 'contacts.csv'`。
- **原因**：上次导出的 `contacts.csv` 还在 Excel 里开着，Excel 锁住了文件。
- **处理步骤**：关闭 Excel 里的这个文件，再运行。
- **怎样算处理好**：程序正常写完。

### 问题 3：失败名单里有很多人

- **现象**：最后打印一长串「读取失败的成员」，errcode 都是 60111。
- **原因**：自建应用的可见范围没有包含这些人所在的部门。
- **处理步骤**：可见范围改成根部门（第 4 章 4.2），再导出。
- **怎样算处理好**：没有失败名单，写入人数等于成员数。

### 问题 4：中途报 45009

- **现象**：导到一半，失败名单里出现 errcode 45009。
- **原因**：调用太快，超过了频率限制（全局错误码 45009：接口调用超过限制，分钟级别的限制在 1 分钟后自动解除）。
- **处理步骤**：等 1 分钟，把 `time.sleep(0.1)` 改大一些（例如 0.3），重新运行。
- **怎样算处理好**：没有 45009。

## 🎯 动手练习（选做）

复制一份 `ch10_export_csv.py` 改名 `ch10_ex1.py`：只导出状态是「已激活」的人，写到 `contacts_active.csv`；没激活的人不写进文件，最后打印「没有导出的成员：赵六（未激活）」，方便提醒他们激活企业微信。

验收标准：文件里只有张三、李四；最后一行列出赵六。

## 📌 一句话总结

`sync_token` 取全部 userid 保证不漏人，`app_token` 读部门名称和成员详情，用 `utf-8-sig` 写 CSV，读不到的人单独列出来。

## 下一章

[第 11 章 新增成员](第11章-新增成员.md)：进入写通讯录的部分，用 `sync_token` 新增测试成员王五。

---

## 参考答案

### 练习

```python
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
```

```
PS D:\wecom-contact-py> py ch10_ex1.py
共 3 个成员
共 3 个部门
已导出 zhangsan 张三
已导出 lisi 李四
完成：contacts_active.csv 写入 2 人
没有导出的成员： 赵六（未激活）
```

（模拟接口实测）和 `ch10_export_csv.py` 比，改了这几处：开头两行注释、文件名、新增 `inactive` 列表、读到成员后先判断 `user["status"] != 1`、最后的写入人数减去没激活的人、打印没导出的名单。

## 参考资料

- [获取成员ID列表](https://developer.work.weixin.qq.com/document/path/96067)
- [获取子部门ID列表](https://developer.work.weixin.qq.com/document/path/95350)
- [获取单个部门详情](https://developer.work.weixin.qq.com/document/path/95351)
- [读取成员](https://developer.work.weixin.qq.com/document/path/90196)
- [Python csv 模块](https://docs.python.org/zh-cn/3/library/csv.html)
