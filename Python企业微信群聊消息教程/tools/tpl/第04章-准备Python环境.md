# 第 4 章 准备 Python 环境

## 这一章解决什么问题

Python 自带的 `urllib` 也能发 HTTP 请求，但写法啰嗦。本书用第三方库 `requests`，一行就能发 GET 或 POST。这一章装好它，建好工作目录，把第 3 章拿到的参数写进 `config.py`，后面每个程序都从这里读。

## 开始之前

- 上一章你已经拿到：企业 ID、Secret、几个成员的 userid，并配好了可见范围和可信 IP。
- 需要 Windows 10 或 11，能上网。
- 本章预计用时：3 分钟（不含下载安装 Python 的时间）。
- 本章的新概念：**requests 库**、**config.py 配置文件**。

---

## 4.1 确认 Python 已安装

### 第 1 步：查版本

打开 PowerShell，运行：

```text
PS C:\Users\zhang> python --version
Python 3.14.10
```

**看到什么算做对**：显示 `Python 3.10` 或更高的版本。本书代码已在 Python 3.10.22、3.11.15、3.14.10 上实测。

没装的话，到 [python.org 的 Windows 下载页](https://www.python.org/downloads/windows/) 下载安装，装完**关掉 PowerShell 再打开**，重新运行上面的命令。⚠ 安装程序的界面未实机验证，按页面提示操作。

## 4.2 安装 requests

### 第 2 步：用 pip 安装

pip 是 Python 自带的安装第三方库的工具。用 `python -m pip` 的写法，可以保证装到你刚才查版本的那个 Python 里：

```text
PS C:\Users\zhang> python -m pip install requests==2.34.2
```

`==2.34.2` 指定版本，和本书实测的版本一致。不写的话装最新版，一般也能用。

### 第 3 步：确认装好了

```text
PS C:\Users\zhang> python -c "import requests; print(requests.__version__)"
2.34.2
```

**看到什么算做对**：显示 `2.34.2`，没有 `ModuleNotFoundError`。

## 4.3 建工作目录和 config.py

### 第 4 步：建文件夹

```text
PS C:\Users\zhang> mkdir D:\wecom-py
PS C:\Users\zhang> cd D:\wecom-py
```

本书所有程序都放在 `D:\wecom-py` 里，并且都在这个目录里运行。

### 第 5 步：新建 config.py

用记事本或 VS Code 在 `D:\wecom-py` 里新建 `config.py`。用记事本时，「保存类型」选「所有文件」，「编码」选「UTF-8」，否则可能存成 `config.py.txt`。

内容如下，把前两行换成你在第 3 章拿到的值：

```python
# D:\wecom-py\config.py
# 这个文件里有 Secret：不要发给别人，不要提交到 Git 仓库。
CORP_ID = "ww1234567890abcdef"   # 企业 ID：后台「我的企业」→「企业信息」最下面（第 3 章）
SECRET = "自建应用的Secret"       # 自建应用「群通知助手」的 Secret（第 3 章）
API = "https://qyapi.weixin.qq.com/cgi-bin/"   # 所有接口地址的公共前缀，不用改
```

第 6 章建群成功后，还会在这个文件末尾加一行 `CHAT_ID`。

**为什么单独放一个文件**：后面有十几个程序都要用这几个值。放在一处，换企业或重置 Secret 时只改一个地方；也方便把这一个文件排除在 Git 之外。

**什么时候不该这样放**：程序部署到多人共用的服务器、或者代码要提交到 Git 时，Secret 不该写在代码文件里。那时改成从环境变量读（`os.environ["WECOM_SECRET"]`），本书为了简单不展开。

### 第 6 步：确认 Python 能读到它

```text
PS D:\wecom-py> python -c "import config; print(config.CORP_ID)"
ww1234567890abcdef
```

**看到什么算做对**：显示你的企业 ID。

## 🧱 类比

| Python | 你熟悉的 C# / .NET |
|---|---|
| `pip install requests` | NuGet 安装一个包 |
| `requests.get(...)`、`requests.post(...)` | `HttpClient.GetAsync`、`PostAsync` |
| `config.py` 里的常量，用 `import config` 读 | `web.config` 的 `<appSettings>`，用 `ConfigurationManager.AppSettings["..."]` 读 |

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 运行 `python` 打开了 Microsoft Store | 没装 Python 时，Windows 自带一个同名的「应用执行别名」 | 从 python.org 安装 Python；或在「设置 → 应用 → 高级应用设置 → 应用执行别名」里关掉 python.exe 的别名 |
| `pip : 无法将“pip”项识别为 cmdlet……` | pip 所在的目录不在 PATH 里 | 用 `python -m pip install ...` |
| `import config` 报 `ModuleNotFoundError: No module named 'config'` | 不在 `D:\wecom-py` 里运行，或文件被存成了 `config.py.txt` | `cd D:\wecom-py`；用 `dir` 确认文件名 |

## 🎯 动手练习（选做）

用 `python -c` 一条命令同时打印 requests 的版本和 `config.API`。

**验收标准**：一行输出里同时有 `2.34.2` 和 `https://qyapi.weixin.qq.com/cgi-bin/`。

卡住了看文末参考答案。

## 📌 一句话总结

装好 requests，参数集中写在 config.py。

## 下一章

第 5 章写第一个真正调接口的程序：用企业 ID 和 Secret 换 access_token。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

```text
PS D:\wecom-py> python -c "import requests, config; print(requests.__version__, config.API)"
2.34.2 https://qyapi.weixin.qq.com/cgi-bin/
```

思路：`import` 可以一次导入多个模块，用逗号隔开；`print` 传多个参数时自动用空格连接。
