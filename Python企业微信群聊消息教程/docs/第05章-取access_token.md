# 第 5 章 取 access_token

## 这一章解决什么问题

除了 `gettoken`，每个接口都要求在网址后面带 `access_token`。这一章写第一个调接口的程序：用企业 ID 和 Secret 换一个 access_token，并学会判断「换成功了没有」。后面每个程序的开头都是这几行。

## 开始之前

- 上一章你已经装好 requests，建好了 `D:\wecom-py`。
- 本章预计用时：5 分钟。
- 本章的新概念：**`requests.get` 带 `params`**、**`resp.json()` 读返回**、**`raise SystemExit(1)` 出错退出**。

---

## 5.1 官方接口格式

先看官方文档 [获取access_token](https://developer.work.weixin.qq.com/document/path/91039) 规定的格式（内容已转述，示例值换成了本书的示例企业）。后面的代码就是照着它写的。

**请求**

```text
GET https://qyapi.weixin.qq.com/cgi-bin/gettoken?corpid=ww1234567890abcdef&corpsecret=自建应用的Secret
```

| 项 | 内容 |
|---|---|
| 请求方式 | GET（HTTPS） |
| 请求地址 | `https://qyapi.weixin.qq.com/cgi-bin/gettoken` |
| 请求体 | **没有**。GET 是「向服务器要东西」，要告诉服务器的只有两个短参数，直接写在网址 `?` 后面 |

| 参数 | 放在哪 | 必填 | 说明 |
|---|---|---|---|
| `corpid` | 网址后面 | 是 | 企业 ID |
| `corpsecret` | 网址后面 | 是 | 自建应用的 Secret，应用必须是启用状态 |

**返回**（成功时）

```json
{"errcode": 0, "errmsg": "ok", "access_token": "accesstoken000001", "expires_in": 7200}
```

| 字段 | 说明 |
|---|---|
| `errcode` | 0 表示成功，其他数字表示出错 |
| `errmsg` | 对 errcode 的文字说明 |
| `access_token` | 调用凭证，最长 512 字节 |
| `expires_in` | 有效时间（秒），正常是 7200 |

**格式和代码的对应**

| 官方格式 | Python 代码 |
|---|---|
| GET + 请求地址 | `requests.get("https://qyapi.weixin.qq.com/cgi-bin/gettoken", ...)` |
| 网址后面的 `corpid`、`corpsecret` | `params={"corpid": CORP_ID, "corpsecret": SECRET}` |
| 返回的 JSON | `resp.json()` 变成字典，再用 `result["errcode"]` 取值 |

## 5.2 最小可运行代码

在 `D:\wecom-py` 里新建 `get_token.py`（它就是把 5.1 节的请求发出去），把开头的 `CORP_ID`、`SECRET` 两行换成你在第 3 章拿到的值：

```python
# D:\wecom-py\get_token.py
import requests

# ---- 用之前改这几行。SECRET 相当于密码，改好的文件不要发给别人 ----
CORP_ID = "ww1234567890abcdef"   # 企业 ID（第 3 章 3.6 节）
SECRET = "自建应用的Secret"       # 「群通知助手」的 Secret（第 3 章 3.2 节）

# gettoken 是 GET 请求，参数放在网址后面。params 会自动拼成 ?corpid=...&corpsecret=...，
# 并对中文和特殊字符做网址编码，比自己用字符串拼接安全
resp = requests.get(
    "https://qyapi.weixin.qq.com/cgi-bin/gettoken",
    params={"corpid": CORP_ID, "corpsecret": SECRET},
    timeout=10,   # 最多等 10 秒。不写的话，网络不通时程序会一直卡住
)
result = resp.json()   # 把返回的 JSON 文本变成 Python 字典

# 企业微信出错时 HTTP 状态码照样是 200，只能看 errcode：0 才是成功
if result["errcode"] != 0:
    print("取 access_token 失败：", result)
    raise SystemExit(1)   # 退出码 1，让任务计划程序等调用方知道失败了

token = result["access_token"]
# token 相当于临时密码，只显示前 10 位，避免完整地出现在屏幕和日志里
print("取到 access_token：", token[:10] + "……")
print("有效时间（秒）：", result["expires_in"])
```

## 5.3 运行，看到什么算做对

```text
PS D:\wecom-py> python get_token.py
取到 access_token： MOCK_ACCES……
有效时间（秒）： 7200
```

上面是连模拟接口实测的输出（模拟接口按官方文档的格式返回）。连真实服务器时 token 是一串随机字符，前 10 位不会是 `MOCK_ACCES`。⚠ 真实企业的成功输出未实机验证。

**看到什么算做对**：显示「取到 access_token」和 `7200`。

不改开头两行、直接用示例值（假企业 ID）连真实服务器，实测输出（✅ 真实服务器，2026-12-30）：

```text
PS D:\wecom-py> python get_token.py
取 access_token 失败： {'errcode': 40013, 'errmsg': 'invalid corpid, hint: [1798635899182032874320096], from ip: 98.81.86.187, more info at https://open.work.weixin.qq.com/devtool/query?e=40013'}
```

看到这一行说明代码本身没问题，是企业 ID 还没换成你自己的。

## 5.4 拆解

| 代码 | 作用 | 为什么这样写 |
|---|---|---|
| 开头的 `CORP_ID`、`SECRET` 两行 | 程序要用的两个值，放在最前面 | 一眼就能看到要改哪里。本书每个程序都自带这几行，单独复制一个文件也能运行 |
| `params={"corpid": ..., "corpsecret": ...}` | requests 把字典拼成 `?corpid=...&corpsecret=...` | 自动做网址编码。Secret 里如果有 `+`、`&` 这类字符，自己拼字符串会出错 |
| `timeout=10` | 最多等 10 秒 | requests **默认不超时**。网络不通时，没写 timeout 的程序会一直卡住，任务计划程序里看起来就像「没运行」 |
| `resp.json()` | 把返回的 JSON 文本变成 Python 字典 | 之后用 `result["errcode"]` 按字段名取值 |
| `if result["errcode"] != 0` | 判断成败 | HTTP 状态码总是 200（第 2 章），只能看 errcode |
| `raise SystemExit(1)` | 结束程序，退出码为 1 | 和 `sys.exit(1)` 效果一样，不用额外 `import sys`。任务计划程序和批处理靠退出码判断成败 |
| `token[:10] + "……"` | 只显示前 10 位 | token 在 2 小时内等于密码，不要完整地打到屏幕和日志里 |

**access_token 要不要存起来反复用？** 官方建议缓存，不要频繁调 `gettoken`，否则会被频率限制拦截。本书的程序都是「运行一次、发几条消息就结束」，每次运行取一次 token，次数很少，不需要缓存。如果你写的是一个常驻运行、每分钟都发消息的服务，才需要把 token 存起来，过期前再换新的。

## 5.5 改坏一处试试

### 改坏 1：Secret 留空

把开头的 `SECRET` 改成 `""`，再运行（✅ 真实服务器实测）：

```text
PS D:\wecom-py> python get_token.py
取 access_token 失败： {'errcode': 41004, 'errmsg': 'corpsecret missing, hint: [1798635900227220748593054], from ip: 98.81.86.187, more info at https://open.work.weixin.qq.com/devtool/query?e=41004'}
```

`41004` 是「缺少 secret 参数」。

### 改坏 2：企业 ID 写错

把 `CORP_ID` 改错一位，得到的就是 5.3 节的 `40013`（✅ 真实服务器实测）。改完记得恢复。

### 取 token 时的常见错误码

| errcode | 意思 | 处理 | 实测 |
|---|---|---|---|
| 40013 | 企业 ID 不对 | 到「我的企业」→「企业信息」重新复制 | ✅ 真实服务器 |
| 41004 | 没传 Secret | 检查开头的 `SECRET` | ✅ 真实服务器 |
| 40001 | Secret 不对：复制错了、复制了别的应用的、重置过 Secret 但还在用旧的、应用已停用 | 回第 3 章 3.2 节重新查看并复制 | ⚠ 需要真实企业，未实测；说明取自[全局错误码](https://developer.work.weixin.qq.com/document/path/90313) |

## 🧱 类比

| Python | C# |
|---|---|
| `requests.get(url, params=..., timeout=10)` | `httpClient.GetAsync(url)`，再配 `HttpClient.Timeout` |
| `resp.json()` 得到字典，`result["errcode"]` 取值 | `JsonNode.Parse(...)`，`node["errcode"]` |
| `raise SystemExit(1)` | `Environment.Exit(1)` |

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 程序运行后一直没反应，也不报错 | 没写 `timeout`，网络不通时 requests 会无限等待 | 每个请求都加 `timeout=10` |
| 一直报 `40001`，Secret 明明是刚复制的 | 复制成了「通讯录同步」或别的应用的 Secret；或者复制时带了空格、换行 | 在「群通知助手」详情页重新查看，完整复制 |
| `KeyError: 'access_token'` | 没判断 errcode 就去取 `access_token`，出错时返回里没有这个字段 | 先判断 `errcode != 0` 再取值 |

## 🎯 动手练习（选做）

新建 `ch05_token_expire.py`：取到 token 后，打印「有效 120 分钟，大约 15:06 过期」这样的一句话（时间按当前时间加上 `expires_in` 秒算）。

**验收标准**：输出的分钟数是 `120`（`expires_in` 为 7200 时），时间是现在的 2 小时以后。

提示：`datetime.datetime.now() + datetime.timedelta(seconds=...)`。

卡住了看文末参考答案。

## 📌 一句话总结

调 gettoken，errcode 为 0 才取 access_token。

## 下一章

有了 access_token，第 6 章发第一个 POST 请求：建一个群。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

```python
# D:\wecom-py\ch05_token_expire.py（第 5 章练习答案）
import datetime

import requests

# ---- 用之前改这几行。SECRET 相当于密码，改好的文件不要发给别人 ----
CORP_ID = "ww1234567890abcdef"   # 企业 ID（第 3 章 3.6 节）
SECRET = "自建应用的Secret"       # 「群通知助手」的 Secret（第 3 章 3.2 节）

result = requests.get(
    "https://qyapi.weixin.qq.com/cgi-bin/gettoken",
    params={"corpid": CORP_ID, "corpsecret": SECRET},
    timeout=10,
).json()
if result["errcode"] != 0:
    print("取 access_token 失败：", result)
    raise SystemExit(1)

seconds = result["expires_in"]   # 秒数，正常是 7200
expire_at = datetime.datetime.now() + datetime.timedelta(seconds=seconds)
print(f"有效 {seconds // 60} 分钟，大约 {expire_at:%H:%M} 过期")
```

实测输出（模拟接口）：

```text
PS D:\wecom-py> python ch05_token_expire.py
有效 120 分钟，大约 15:06 过期
```

思路：`expires_in` 是秒数，`// 60` 是整除得到分钟；`timedelta` 表示一段时间，和 `datetime` 相加得到过期的时刻，`:%H:%M` 只显示时和分。
