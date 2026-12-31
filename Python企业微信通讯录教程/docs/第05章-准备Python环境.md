# 第 5 章 准备 Python 环境

> 第二部分 准备 · 用时约 4 分钟

## 这一章解决什么问题

本书的程序用 Python 加一个第三方库 requests 发 HTTPS 请求。这一章确认 Python 版本、装好 requests、建好工作目录，再运行一个检查程序，确认电脑能连上企业微信服务器。

## 开始之前

- 电脑：Windows 10 或 11，已经装好 Python 3.10 以上（从 python.org 下载的安装包会同时装上 `py` 启动器）；
- 本章不需要企业 ID 和 Secret；
- 本章的新概念：**requests**。

---

## 5.1 确认 Python 版本

### 第 1 步：查版本

打开 PowerShell（开始菜单搜「PowerShell」），输入：

```
PS C:\Users\zhang> py --version
Python 3.11.15
```

**看到什么算做对**：显示 `Python 3.10` 或更高。上面是编写环境的版本，本书的代码在 Python 3.11.15 上实测，只用了 3.10 就有的写法。在 Windows 上从 python.org 下载安装的一般是 3.12、3.13 等较新版本，显示的数字和这里不同是正常的。本章后面输出里的版本号也一样。

提示「找不到 py」时，可以试 `python --version`；两个都不行，说明 Python 没装好，重新运行安装包，勾选「Add python.exe to PATH」。

## 5.2 安装 requests

**requests** 是 Python 最常用的 HTTP 库，`requests.get(网址)` 一行就能发一个 GET 请求，返回的 JSON 用 `.json()` 直接变成字典。Python 自带的 `urllib` 也能做，但写法长得多，本书只用 requests。

### 第 2 步：安装

```
PS C:\Users\zhang> py -m pip install requests
...
Successfully installed ... requests-2.34.2 ...
```

**看到什么算做对**：最后一行是 `Successfully installed`，或者 `Requirement already satisfied`（以前装过）。本书实测的版本是 requests 2.34.2。

`py` 是 Python 的启动器，`py -m pip` 的意思是「用 `py` 启动的那个 Python 的 pip 来装」，能保证装到你运行程序用的那个 Python 里。

## 5.3 建工作目录

### 第 3 步：建目录并进入

```
PS C:\Users\zhang> mkdir D:\wecom-contact-py
（显示一小段「目录: D:\」「Mode  LastWriteTime  Name」表格，是正常的）
PS C:\Users\zhang> cd D:\wecom-contact-py
PS D:\wecom-contact-py>
```

**看到什么算做对**：提示符变成 `PS D:\wecom-contact-py>`。⚠ mkdir 显示的表格未在 Windows 上实机截取。

本书所有程序都放在这个目录，也都在这个目录里运行。每章的程序是一个独立的 `.py` 文件，文件名以章号开头（`ch05_check.py`、`ch06_get_tokens.py`……），彼此不依赖，复制一个就能单独运行。

## 5.4 运行检查程序

### 第 4 步：保存并运行

用记事本（或任何编辑器）新建文件，内容如下，保存为 `D:\wecom-contact-py\ch05_check.py`。记事本「另存为」时：保存类型选「所有文件(*.*)」，文件名写 `ch05_check.py`（否则会存成 `ch05_check.py.txt`）；编码选 **UTF-8**，否则运行时会报 `SyntaxError: Non-UTF-8 code`（问题 3）。

```python
# D:\wecom-contact-py\ch05_check.py
# 检查 Python、requests 和网络：能连上企业微信服务器，并显示企业微信看到的公网 IP
import sys
import requests

print("Python 版本：", sys.version.split()[0])
print("requests 版本：", requests.__version__)

# 不带参数调 gettoken，一定返回错误，但错误信息里有 from ip（企业微信看到的公网 IP）
r = requests.get("https://qyapi.weixin.qq.com/cgi-bin/gettoken", timeout=10)
result = r.json()
print("HTTP 状态码：", r.status_code)
print("企业微信的回答：", result)
print("你的公网 IP：", result["errmsg"].split("from ip: ")[1].split(",")[0])
```

运行：

```
PS D:\wecom-contact-py> py ch05_check.py
Python 版本： 3.11.15
requests 版本： 2.34.2
HTTP 状态码： 200
企业微信的回答： {'errcode': 41004, 'errmsg': 'corpsecret missing, hint: [1798677198356211175239489], from ip: 44.222.69.48, more info at https://open.work.weixin.qq.com/devtool/query?e=41004'}
你的公网 IP： 44.222.69.48
```

（✅ 真实服务器）

**看到什么算做对**：打印出 HTTP 状态码 200 和企业微信的回答。41004 是故意的：没带 Secret，企业微信说「缺少 corpsecret」。能收到这个回答，就说明 Python、requests、网络都没问题。

![准备环境的命令](images/ch05-01-准备环境的命令.png)

示意图，与真实界面可能有细节差异。

### 代码说明

| 代码 | 作用 |
|---|---|
| `import requests` | 导入 requests 库 |
| `requests.get(网址, timeout=10)` | 发 GET 请求，最多等 10 秒。不写 `timeout` 时网络卡住程序会一直等 |
| `r.status_code` | HTTP 状态码 |
| `r.json()` | 把返回的 JSON 文本变成 Python 字典 |
| `result["errmsg"]` | 按字段名取值，和普通字典一样 |
| 最后一行 | 从 errmsg 里截出 `from ip: ` 和后面逗号之间的文字，就是公网 IP |

最后一行打印的 IP，就是第 3 章、第 4 章要填进两处企业可信 IP 的地址。

## 🧱 类比

requests 像一个跑腿的：你告诉它去哪个网址、带什么东西，它把对方的回执原样带回来；`.json()` 是把回执上的内容抄进一张表格（字典），方便你按栏目名查。

## ⚠ 问题处理

### 问题 1：No module named 'requests'

- **现象**：
  ```
  ModuleNotFoundError: No module named 'requests'
  ```
- **原因**：requests 没装，或者装到了另一个 Python 里（电脑上装了好几个 Python 时常见）。
- **处理步骤**：用同一个命令装和运行：`py -m pip install requests`，再 `py ch05_check.py`。
- **怎样算处理好**：程序打印出 requests 版本。

### 问题 2：连不上企业微信

- **现象**：程序打印一长串报错，最后一行是：
  ```
  requests.exceptions.ConnectionError: HTTPSConnectionPool(host='qyapi.weixin.qq.invalid', port=443): Max retries exceeded with url: /cgi-bin/gettoken (Caused by NameResolutionError(...))
  ```
  （实测时把网址故意改成了不存在的域名 `qyapi.weixin.qq.invalid`，你看到的 host 是 `qyapi.weixin.qq.com`。连接超时时异常类型是 `requests.exceptions.ConnectTimeout`。）
- **原因**：电脑上不了网、域名解析失败，或者公司防火墙不让访问 `qyapi.weixin.qq.com`。
- **处理步骤**：① 用浏览器打开 `https://qyapi.weixin.qq.com/cgi-bin/gettoken`，看能不能显示一段 JSON；② 浏览器能打开、程序不行，多半是公司要求走代理，问网管代理地址；③ 浏览器也打不开，请网管放行这个域名。
- **怎样算处理好**：程序打印出「企业微信的回答」。

### 问题 3：中文是乱码，或者报 SyntaxError: Non-UTF-8 code

- **现象**：运行时报 `SyntaxError: Non-UTF-8 code starting with ...`。
- **原因**：文件保存成了 ANSI（GBK）编码。
- **处理步骤**：用记事本打开，「文件 → 另存为」，编码选「UTF-8」，覆盖保存。
- **怎样算处理好**：程序正常运行，中文显示正常。

### 问题 4：can't open file ... No such file or directory

- **现象**：`py ch05_check.py` 报 `can't open file 'D:\\wecom-contact-py\\ch05_check.py': [Errno 2] No such file or directory`。
- **原因**：文件没存在这个目录，或者记事本存成了 `ch05_check.py.txt`。
- **处理步骤**：在 PowerShell 里运行 `dir`，看文件名；是 `.py.txt` 就改名：`ren ch05_check.py.txt ch05_check.py`。
- **怎样算处理好**：`dir` 里能看到 `ch05_check.py`，程序能运行。⚠ 报错文字以你电脑上的为准，未在 Windows 实机截取。

## 🎯 动手练习（选做）

把程序里的 `timeout=10` 改成 `timeout=0.001`（只等 1 毫秒），运行，看报什么错，再改回来。

验收标准：看到一个和超时有关的异常（`ConnectTimeout` 或 `ReadTimeout`）。

## 📌 一句话总结

`py -m pip install requests`，在 `D:\wecom-contact-py` 里运行 `ch05_check.py`，能看到企业微信的回答就说明环境准备好了。

## 下一章

[第 6 章 取 access_token：一个程序取两个](第06章-取access_token：一个程序取两个.md)：用第 3、4 章拿到的两个 Secret 各换一个 token。

---

## 参考答案

### 练习

1 毫秒连接还没建立就超时了，最后一行是：

```
requests.exceptions.ConnectTimeout: HTTPSConnectionPool(host='qyapi.weixin.qq.com', port=443): Max retries exceeded with url: /cgi-bin/gettoken (Caused by ConnectTimeoutError(...))
```

（实测，括号里的细节省略了。）正式程序里 10 秒足够：企业微信接口正常时一般不到 1 秒就返回。

## 参考资料

- [requests 官方文档 Quickstart](https://requests.readthedocs.io/en/latest/user/quickstart/)
- [获取access_token](https://developer.work.weixin.qq.com/document/path/91039)
