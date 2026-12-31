# 附录 A 代码清单和官方文档

## A.1 代码清单

所有程序都放在 `D:\wecom-contact-py`，在这个目录里用 `py 文件名` 运行。每个文件独立，用之前改开头的企业 ID 和 Secret。仓库里的文件在 [code/](../code/)（练习答案在 [code/answers/](../code/answers/)）。

| 文件 | 做什么 | 用哪个 Secret | 改数据吗 | 章 |
|---|---|---|---|---|
| `ch05_check.py` | 检查 Python、requests、网络，显示公网 IP | 不用 | 否 | 5 |
| `ch06_get_tokens.py` | 两个 Secret 各取一个 token | 两个 | 否 | 6 |
| `ch07_list_userid.py` | 读全部成员的 userid 和部门 ID | 通讯录同步 | 否 | 7 |
| `ch08_departments.py` | 读部门 ID 和名称，打印组织架构树 | 两个 | 否 | 8 |
| `ch09_get_user.py` | 读一个成员的详情 | 自建应用 | 否 | 9 |
| `ch10_export_csv.py` | 导出全公司通讯录到 contacts.csv | 两个 | 否 | 10 |
| `ch11_create_user.py` | 新增王五 | 通讯录同步 | **是** | 11 |
| `ch12_update_user.py` | 改王五的职务和部门 | 两个 | **是** | 12 |
| `ch13_disable_user.py` | 禁用或启用王五 | 两个 | **是** | 13 |
| `ch13_delete_user.py` | 删除王五（要输入 yes） | 通讯录同步 | **是** | 13 |
| `ch14_create_dept.py` | 新建部门华东区 | 通讯录同步 | **是** | 14 |
| `ch14_update_dept.py` | 部门改名 | 通讯录同步 | **是** | 14 |
| `ch14_delete_dept.py` | 删除部门（要输入 yes） | 通讯录同步 | **是** | 14 |
| `ch15_tag.py` | 建标签、加人、查人 | 通讯录同步 | **是** | 15 |
| `ch16_diagnose.py` | 按排查顺序诊断 | 两个 | 否 | 16 |
| `staff.csv` | 第 17、18 章用的员工表（UTF-8，部门写完整路径） | — | — | 17、18 |
| `ch17_plan.py` | 读 staff.csv 和企业微信比对，打印同步计划 | 两个 | 否 | 17 |
| `ch18_sync.py` | 打印计划，输入 yes 后建部门、新增修改成员、删除空部门 | 两个 | **是** | 18 |

练习答案：

| 文件 | 做什么 | 章 |
|---|---|---|
| `ch06_ex1.py` | 取 token 失败时按 errcode 打印中文提示 | 6 |
| `ch07_ex1.py` | 统计每个部门的人数 | 7 |
| `ch08_ex1.py` | 看自建应用能看到哪些部门 | 8 |
| `ch09_ex1.py` | 逐个读几个人，失败的不中断 | 9 |
| `ch10_ex1.py` | 只导出已激活的人 | 10 |
| `ch11_ex1.py` | 新增后用 app_token 读回来核对 | 11 |
| `ch12_ex1.py` | 让王五同时在两个部门 | 12 |
| `ch13_ex1.py` | 一次禁用几个人 | 13 |
| `ch14_ex1.py` | 在华东区下建上海组 | 14 |
| `ch15_ex1.py` | 用自建应用 token 给标签加人（看 60011） | 15 |
| `ch17_ex1.py` | 同步前检查 staff.csv（账号重复、空值、部门写法） | 17 |

## A.2 每个程序的固定写法

```mermaid
graph TB
    A["开头几行：CORP_ID、<br/>SYNC_SECRET、APP_SECRET 等"] --> B["gettoken 取 token<br/>失败就 sys.exit(1)"]
    B --> C["调业务接口<br/>GET 用 params，POST 用 data"]
    C --> D["先判断 errcode<br/>再取返回的字段"]
```

| 场合 | 写法 |
|---|---|
| GET 请求 | `requests.get(完整网址, params={"access_token": token, "userid": ...}, timeout=10)` |
| POST 请求 | `requests.post(完整网址, params={"access_token": token}, data=json.dumps(请求体, ensure_ascii=False).encode("utf-8"), timeout=10)` |
| 判断成败 | `if result["errcode"] != 0:` |
| 可能没有的字段 | `result.get("字段", 默认值)` |

## A.3 官方文档

| 接口 | 官方文档 | 章 |
|---|---|---|
| `gettoken` | [获取access_token](https://developer.work.weixin.qq.com/document/path/91039) | 6 |
| `user/list_id` | [获取成员ID列表](https://developer.work.weixin.qq.com/document/path/96067) | 7 |
| `department/simplelist` | [获取子部门ID列表](https://developer.work.weixin.qq.com/document/path/95350) | 8 |
| `department/get` | [获取单个部门详情](https://developer.work.weixin.qq.com/document/path/95351) | 8 |
| `user/get` | [读取成员](https://developer.work.weixin.qq.com/document/path/90196) | 9 |
| `user/create` | [创建成员](https://developer.work.weixin.qq.com/document/path/90195) | 11 |
| `user/update` | [更新成员](https://developer.work.weixin.qq.com/document/path/90197) | 12、13 |
| `user/delete` | [删除成员](https://developer.work.weixin.qq.com/document/path/90198) | 13 |
| `department/create` | [创建部门](https://developer.work.weixin.qq.com/document/path/90205) | 14 |
| `department/update` | [更新部门](https://developer.work.weixin.qq.com/document/path/90206) | 14 |
| `department/delete` | [删除部门](https://developer.work.weixin.qq.com/document/path/90207) | 14 |
| `tag/create` | [创建标签](https://developer.work.weixin.qq.com/document/path/90210) | 15 |
| `tag/addtagusers` | [增加标签成员](https://developer.work.weixin.qq.com/document/path/90214) | 15 |
| `tag/get` | [获取标签成员](https://developer.work.weixin.qq.com/document/path/90213) | 15 |

| 说明文档 | 讲什么 |
|---|---|
| [通讯录同步接口调整](https://developer.work.weixin.qq.com/document/path/96079) | 为什么要两个 Secret（第 2 章） |
| [基本概念介绍](https://developer.work.weixin.qq.com/document/path/90665) | corpid、userid、secret、可见范围 |
| [开发前必读](https://developer.work.weixin.qq.com/document/path/90664) | 文档格式、errcode 判断、可信 IP |
| [全局错误码](https://developer.work.weixin.qq.com/document/path/90313) | 所有错误码（第 16 章速查表依据） |

各接口的原文都在 2026 年 12 月核对过。

## A.4 本书怎样实测

编写环境里没有真实的企业微信企业，所以：

| 标注 | 怎样得到的 |
|---|---|
| 模拟接口实测 | 程序连一个按官方文档格式返回数据的模拟接口（仓库 `tools/mock_wecom.py`，用 `tools/run.sh` 运行）。模拟接口按 `corpsecret` 区分两种 Secret，按官方说明实现 48002、48009、60011、60111、可见范围、敏感字段等规则。带 `mock` 字样的 errmsg 是模拟接口自拟的 |
| ✅ 真实服务器 | 用书里的假企业 ID、假 token 连 `qyapi.weixin.qq.com` 得到的真实返回，例如 40013、40014、41004 |
| ⚠ 未实机验证 / 未核实 | 需要真实企业才能看到的成功输出、后台界面、真实服务器上 48002/48009/60011 的 errmsg 原文 |

用真实企业运行时，把你看到的输出和书里对照：结构应当一样，token、hint、from ip、tagid、部门 ID 这类值会不同。

