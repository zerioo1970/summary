# 第 6 章 取 access_token：一个程序取两个

> 第三部分 读通讯录 · 用时约 7 分钟

## 这一章解决什么问题

调任何通讯录接口之前，都要先用 Secret 换一个 access_token。这一章写第一个真正调企业微信的程序：用通讯录同步 Secret 和自建应用 Secret 各换一个 token。程序跑通了，就证明第 3、4 章记下的企业 ID 和两个 Secret 都是对的。后面每一章的程序开头都是这几行。

## 开始之前

- 需要做完第 3、4、5 章：手上有 `CORP_ID`、`SYNC_SECRET`、`APP_SECRET`，两处可信 IP 都配好了，requests 已安装；
- 用哪个 Secret：**两个都用**；
- 本章的新概念：**GET 请求的参数**、**f-string**。

---

## 6.1 接口原文：获取 access_token

官方文档《获取access_token》：

**请求方式**：GET（HTTPS）

**请求地址**：`https://qyapi.weixin.qq.com/cgi-bin/gettoken?corpid=ID&corpsecret=SECRET`

**参数说明**：

| 参数 | 必须 | 说明 |
|---|---|---|
| corpid | 是 | 企业ID |
| corpsecret | 是 | 应用的凭证密钥，注意应用需要是启用状态 |

**权限说明**：每个应用有独立的 secret，获取到的 access_token 只能本应用使用，所以每个应用的 access_token 应该分开来获取。

**返回结果**：

```json
{
   "errcode": 0,
   "errmsg": "ok",
   "access_token": "accesstoken000001",
   "expires_in": 7200
}
```

| 参数 | 说明 |
|---|---|
| errcode | 出错返回码，为 0 表示成功，非 0 表示调用失败 |
| errmsg | 返回码提示语 |
| access_token | 获取到的凭证，最长为 512 字节 |
| expires_in | 凭证的有效时间（秒） |

**注意事项**（摘录）：开发者需要缓存 access_token，不能频繁调用 gettoken 接口，否则会受到频率拦截；有效期正常为 7200 秒；企业微信可能会出于运营需要提前使 access_token 失效。

![gettoken的返回](images/ch06-01-gettoken的返回.png)

示意图，与真实界面可能有细节差异。

**白话**：把企业 ID 和 Secret 放在网址里发过去，成功就拿回一个 token 和它的有效秒数。地址里大写的 `ID`、`SECRET` 是占位符，要换成你的值。`corpsecret` 填哪个 Secret，拿到的就是哪种 token。

## 6.2 用哪个 Secret

两个都用，各调一次。这个接口本身不分 Secret 种类，返回格式也一样，**从返回里看不出 token 是哪一种**，所以程序里用变量名区分：`sync_token`、`app_token`。

## 6.3 流程

```mermaid
graph TB
    A["调 gettoken<br/>corpsecret = SYNC_SECRET"] --> B{"errcode 是 0 吗"}
    B -- 是 --> C["保存为 sync_token"]
    B -- 不是 --> D["打印整个返回"]
    C --> E["调 gettoken<br/>corpsecret = APP_SECRET"]
    D --> E
    E --> F["同样判断<br/>保存为 app_token"]
```

## 6.4 完整代码

新建 `D:\wecom-contact-py\ch06_get_tokens.py`，把开头三行换成你的企业 ID 和两个 Secret（写在双引号里，引号不要删）：

```python
# D:\wecom-contact-py\ch06_get_tokens.py
# 用两个 Secret 各取一个 access_token，确认企业 ID 和两个 Secret 都填对了
import requests

CORP_ID = "ww1234567890abcdef"       # 企业ID（第 3 章 3.1）
SYNC_SECRET = "通讯录同步的Secret"    # 通讯录同步的 Secret（第 3 章 3.3）
APP_SECRET = "自建应用的Secret"       # 自建应用「通讯录助手」的 Secret（第 4 章 4.1）

# 1. 用通讯录同步的 Secret 取 token
r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/gettoken",
                 params={"corpid": CORP_ID, "corpsecret": SYNC_SECRET}, timeout=10)
result = r.json()
if result["errcode"] == 0:
    sync_token = result["access_token"]
    print(f"通讯录同步：成功，sync_token 前 10 位 {sync_token[:10]}，有效期 {result['expires_in']} 秒")
else:
    print("通讯录同步：失败", result)

# 2. 用自建应用的 Secret 取 token（同一个接口，只是 corpsecret 不同）
r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/gettoken",
                 params={"corpid": CORP_ID, "corpsecret": APP_SECRET}, timeout=10)
result = r.json()
if result["errcode"] == 0:
    app_token = result["access_token"]
    print(f"自建应用：成功，app_token 前 10 位 {app_token[:10]}，有效期 {result['expires_in']} 秒")
else:
    print("自建应用：失败", result)
```

| 代码 | 作用 |
|---|---|
| `CORP_ID = ...` 三行 | 参数都写在文件开头，用之前只改这三行 |
| `params={"corpid": ..., "corpsecret": ...}` | GET 请求的参数。requests 会把字典拼到网址 `?` 后面，并把中文、特殊字符转成网址能用的格式。比自己拼字符串安全：Secret 里有 `+`、`&` 这类字符时手拼会出错 |
| `timeout=10` | 最多等 10 秒（第 5 章） |
| `result["errcode"] == 0` | 先判断成败（第 1 章 1.4） |
| `f"...{sync_token[:10]}..."` | **f-string**：字符串前面加 `f`，花括号里写变量或表达式，运行时换成它的值。`sync_token[:10]` 是取前 10 个字符 |
| 只打印前 10 位 | token 也是凭证，不要整个打印出来（第 2 章 2.9） |

## 6.5 运行结果

```
PS D:\wecom-contact-py> py ch06_get_tokens.py
通讯录同步：成功，sync_token 前 10 位 MOCK_SYNC_，有效期 7200 秒
自建应用：成功，app_token 前 10 位 MOCK_APP_T，有效期 7200 秒
```

（模拟接口实测。真实的 token 是一串看不出含义的字母数字，⚠ 真实服务器的成功输出未实机验证。）

**看到什么算做对**：两行都是「成功」。

本书代码里的企业 ID 是假的，原样连真实服务器时两行都失败：

```
通讯录同步：失败 {'errcode': 40013, 'errmsg': 'invalid corpid, hint: [1798677260035892199133218], from ip: 44.222.69.48, more info at https://open.work.weixin.qq.com/devtool/query?e=40013'}
自建应用：失败 {'errcode': 40013, 'errmsg': 'invalid corpid, hint: [1798677261614672518259467], from ip: 44.222.69.48, more info at https://open.work.weixin.qq.com/devtool/query?e=40013'}
```

（✅ 真实服务器）

## 6.6 改坏一处试试

| 改哪里 | 结果 | 实测 |
|---|---|---|
| `CORP_ID` 写错（例如删掉开头的 `w`） | 两行都是 40013 invalid corpid | ✅ 真实服务器 |
| `APP_SECRET` 写错 | 第二行 40001 invalid credential，第一行照常成功 | 模拟接口 |
| `APP_SECRET` 写成 `""`（空） | 第二行 41004 corpsecret missing | 模拟接口；✅ 真实服务器也是先检查 Secret 有没有填 |

注意第二行：一个 Secret 错了，另一个照样成功。两个 Secret 彼此独立。

`gettoken` 成功只说明「企业 ID 和 Secret 配对」，**不说明**两个 Secret 没有贴反，也不说明权限、可见范围设对了。贴没贴反，要到第 7 章（用 `sync_token`）和第 9 章（用 `app_token`）调业务接口时才看得出来。

## 6.7 为什么每个程序都重新取 token

官方建议把 token 缓存起来，2 小时内反复用。token 正常有效 7200 秒，过期后再用会报 42001（access_token 已过期），企业微信也可能提前让它失效（报 40014），这时重新取一个就行。本书的程序都是「运行一次、做完一件事就结束」，每次运行取一次 token，一天运行几次、几十次没有问题。程序要在一个循环里调成百上千次接口时，也只在开头取一次 token（第 10 章就是这样）。不要在循环里每次都调 `gettoken`。

## 🧱 类比

两个 Secret 换 token，像拿两张不同的工作证到前台各换一个访客牌：前台的手续一样，访客牌外观也差不多，但牌子能进哪些门，取决于你出示的是哪张证。

## ⚠ 问题处理

### 问题 1：40013 invalid corpid

- **现象**：两行都是 40013。
- **原因**：企业 ID 不对。
- **处理步骤**：到「我的企业 → 企业信息」页面最下方重新复制「企业ID」，确认是 `ww` 开头、前后没有空格。
- **怎样算处理好**：至少不再报 40013。

### 问题 2：40001 invalid credential

- **现象**：某一行报 40001。
- **原因**：全局错误码 40001 列了三种原因：没传入 Secret、企业 ID 和 Secret 不匹配（包括 Secret 被重置过，程序还在用旧的）、应用已经停用。Secret 那一行留空时实际报的是 41004（6.6），所以看到 40001 一般是 Secret 复制错了或被重置了。
- **处理步骤**：① 按报错的那一行，到对应位置重新查看并复制 Secret；② 用的是自建应用 Secret 时，确认「通讯录助手」是启用状态。
- **怎样算处理好**：两行都成功。

### 问题 3：反复用错的 Secret 试，IP 被封

- **现象**：改对了 Secret 仍然取不到 token，报频率相关的错误（如 45009）。
- **原因**：全局错误码 45009 的说明：获取 access_token 时，如果应用的 secret 错误多次，会导致同一个 IP 被禁用一小时。
- **处理步骤**：先停下来，把 Secret 核对正确；等一小时再试。
- **怎样算处理好**：一小时后用正确的 Secret 运行成功。
- **怎样预防**：报 40001 后不要反复重试，先去后台核对。

### 问题 4：60020

`gettoken` 一般不报 60020。⚠ `gettoken` 检不检查可信 IP，官方文档没写，未核实。可信 IP 没配好时，通常是第 7 章以后调业务接口才报 60020，按第 3 章 3.4、第 4 章 4.3 处理。

## 🎯 动手练习（选做）

写 `ch06_ex1.py`：只取 `sync_token`，失败时按 errcode 打印中文提示：40013 提示企业 ID 不对，40001 提示 Secret 不对，41004 提示 Secret 没填，其他错误原样打印。

验收标准：把 `SYNC_SECRET` 改错时打印「Secret 不对」的提示；原样连真实服务器时打印「企业ID不对」的提示。

## 📌 一句话总结

同一个 `gettoken` 接口调两次，`corpsecret` 分别填两个 Secret，得到 `sync_token` 和 `app_token`；返回里看不出种类，靠变量名区分。

## 下一章

[第 7 章 读全部成员的账号](第07章-读全部成员的账号.md)：用 `sync_token` 读出全公司的 userid。

---

## 参考答案

### 练习

```python
# D:\wecom-contact-py\ch06_ex1.py（第 6 章练习的参考答案）
# 取 sync_token，失败时按 errcode 打印中文提示
import requests

CORP_ID = "ww1234567890abcdef"
SYNC_SECRET = "通讯录同步的Secret"

r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/gettoken",
                 params={"corpid": CORP_ID, "corpsecret": SYNC_SECRET}, timeout=10)
result = r.json()
code = result["errcode"]
if code == 0:
    print("成功：企业ID和 Secret 都对")
elif code == 40013:
    print("企业ID不对：到「我的企业 → 企业信息」页面最下方重新复制")
elif code == 40001:
    print("Secret 不对：重新复制，注意前后不要带空格；管理员重置过 Secret 的话要用新的")
elif code == 41004:
    print("Secret 是空的：SYNC_SECRET 那一行没填")
else:
    print("其他错误：", result)
```

运行结果：

```
PS D:\wecom-contact-py> py ch06_ex1.py
成功：企业ID和 Secret 都对
```

（模拟接口实测）把 `SYNC_SECRET` 改成错的：

```
Secret 不对：重新复制，注意前后不要带空格；管理员重置过 Secret 的话要用新的
```

（模拟接口实测）原样连真实服务器：

```
企业ID不对：到「我的企业 → 企业信息」页面最下方重新复制
```

（✅ 真实服务器）

## 参考资料

- [获取access_token](https://developer.work.weixin.qq.com/document/path/91039)
- [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)（40013、40001、41004、45009）
