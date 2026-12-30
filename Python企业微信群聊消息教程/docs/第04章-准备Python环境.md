# 第 4 章 准备 Python 环境

## 这一章解决什么问题

Python 自带的 `urllib` 也能发 HTTP 请求，但写法啰嗦。本书用第三方库 `requests`，一行就能发 GET 或 POST。这一章装好 Python 和 requests，再建一个文件夹放本书的程序。

## 开始之前

- 上一章你已经拿到：企业 ID、Secret、几个成员的 userid，并配好了可见范围和可信 IP。
- 需要 Windows 10 或 11，能上网。
- 本章预计用时：3 分钟（不含下载安装 Python 的时间）。
- 本章的新概念：**requests 库**、**工作目录**。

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

## 4.3 建工作目录

### 第 4 步：建文件夹并进入

```text
PS C:\Users\zhang> mkdir D:\wecom-py
PS C:\Users\zhang> cd D:\wecom-py
PS D:\wecom-py>
```

**看到什么算做对**：提示符变成了 `PS D:\wecom-py>`。

本书每一章写一个独立的 `.py` 文件，都放在这个文件夹里，并在这里运行。**每个文件都是完整的**：开头几行写着企业 ID、Secret（发消息的程序还有群 ID），复制到任何地方、单独运行都能用，不依赖其他文件。代价是每个文件开头都要改这几行，第 5 章开始你会看到它们。

新建 `.py` 文件可以用记事本或 VS Code。用记事本时，「保存类型」选「所有文件」，「编码」选「UTF-8」，否则可能存成 `xxx.py.txt`，或者中文变成乱码。

## 🧱 类比

| Python | 你熟悉的 C# / .NET |
|---|---|
| `pip install requests` | NuGet 安装一个包 |
| `requests.get(...)`、`requests.post(...)` | `HttpClient.GetAsync`、`PostAsync` |
| 一个 `.py` 文件就是一个能运行的程序 | 一个控制台项目，不用建解决方案、不用编译 |

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 运行 `python` 打开了 Microsoft Store | 没装 Python 时，Windows 自带一个同名的「应用执行别名」 | 从 python.org 安装 Python；或在「设置 → 应用 → 高级应用设置 → 应用执行别名」里关掉 python.exe 的别名 |
| `pip : 无法将“pip”项识别为 cmdlet……` | pip 所在的目录不在 PATH 里 | 用 `python -m pip install ...` |
| 运行程序时报 `ModuleNotFoundError: No module named 'requests'` | 电脑上有两个 Python，requests 装到了另一个里 | 用 `python -m pip install requests`，保证装到运行程序的那个 Python |

## 🎯 动手练习（选做）

用 `python -c` 一条命令，同时打印 Python 的版本号和 requests 的版本号。

**验收标准**：一行输出里同时有 Python 版本（例如 `3.14.10`）和 `2.34.2`。

提示：Python 版本在 `sys.version` 里，它是一长串文字，第一个空格前面就是版本号。

卡住了看文末参考答案。

## 📌 一句话总结

装好 requests，程序都放在 D:\wecom-py 里运行。

## 下一章

第 5 章写第一个真正调接口的程序：用企业 ID 和 Secret 换 access_token。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

```text
PS D:\wecom-py> python -c "import sys, requests; print(sys.version.split()[0], requests.__version__)"
3.14.10 2.34.2
```

思路：`import` 可以一次导入多个模块，用逗号隔开；`sys.version.split()` 按空格切开，`[0]` 取第一段；`print` 传多个参数时自动用空格连接。
