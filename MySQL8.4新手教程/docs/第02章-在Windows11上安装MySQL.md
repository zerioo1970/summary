# 第 2 章 在 Windows 11 上安装 MySQL 8.4

> 所属部分：第一部分 认识和安装　·　预计用时：60 分钟（下载安装 30 分钟 + 确认和练习 30 分钟）

## 这一章学什么

第 1 章讲过，MySQL 由服务器和客户端两部分组成。这一章在你自己的 Windows 11 电脑上把两部分都装好。

学完这一章，你能做到：

- 说清楚装好以后电脑上多了哪三样东西：程序文件、配置和数据、Windows 服务。
- 用官方 MSI 安装包和 MySQL Configurator 装好 MySQL 8.4.13，设置 root 密码。
- 确认服务在运行、3306 端口在等待连接、能用 root 登录。
- 把 MySQL 的 bin 目录加进 Path，在任何目录下都能直接输入 `mysql`。
- 启动、停止、重新启动 MySQL 服务。

本章有三个新概念：Windows 服务、数据目录、Path 环境变量。

## 开始之前

- 完成第 1 章，知道服务器和客户端的区别。
- 一台 64 位的 Windows 11 电脑，当前账号有管理员权限（安装软件和注册服务需要）。
- 硬盘剩余空间 1 GB 以上。

⚠ 本章的 Windows 界面和 PowerShell 输出无法在写作环境里实测。界面用示意图表示，英文文字取自 MSI 安装包本身和 MySQL 8.4 官方手册；PowerShell 的输出按 Windows 11 的标准格式写出，标注「⚠ 未实机验证」。MySQL 自己的输出（`mysql>` 里的结果、错误日志）都是在 MySQL 8.4.13 上实测的。

---

## 2.1 原理：装好以后电脑上多了什么

### 三样东西

![安装目录放程序文件，数据目录放 my.ini 和数据，Windows 服务负责开机运行 mysqld](images/ch02-01-装好后电脑上多了什么.png)

*图 2-1　装好以后电脑上多了三样东西（示意图）*

| 东西 | 位置 | 谁建的 | 里面有什么 |
|---|---|---|---|
| ① 程序文件（安装目录） | `C:\Program Files\MySQL\MySQL Server 8.4\` | MSI 安装包 | `bin\` 下的 `mysqld.exe`（服务器）、`mysql.exe`（命令行客户端）、`mysqldump.exe`（备份工具）等 |
| ② 配置和数据 | `C:\ProgramData\MySQL\MySQL Server 8.4\` | MySQL Configurator | `my.ini`（配置文件）、`Data\`（数据目录：所有数据库、日志） |
| ③ Windows 服务 | 「服务」窗口里的 `MySQL84` | MySQL Configurator | 开机时自动运行 `mysqld.exe` |

**Windows 服务（service）是 Windows 在后台运行的程序：没有窗口，不需要有人登录，开机就能自动启动。** 数据库、杀毒软件、打印服务都是这样运行的。把 MySQL 服务器做成服务，电脑一开机它就在 3306 端口等待连接，你不用每次手动打开它。

为什么程序和数据要分开放？

| 好处 | 说明 |
|---|---|
| 升级不碰数据 | 从 8.4.13 升到 8.4.14，只换 ① 的程序文件，② 里的数据原样保留（第 47 章） |
| 权限分开 | `Program Files` 普通用户不能改；`Data` 文件夹只允许服务账号和管理员访问，别人不能直接拷走数据文件 |
| 备份目标明确 | 要保护的是 ② 里的数据，程序随时可以重新安装 |

`ProgramData` 是隐藏文件夹。在文件资源管理器的地址栏直接输入 `C:\ProgramData\MySQL` 回车就能进去。

### 安装分两步

![下载 MSI，运行 MSI 复制程序文件，用 MySQL Configurator 写配置、初始化数据、注册并启动服务，然后确认并设置 Path](images/ch02-02-安装流程.png)

*图 2-2　安装的整个过程*

MySQL 8.4 的 Windows 安装分成两个程序：

| 程序 | 做什么 |
|---|---|
| MSI 安装包（`mysql-8.4.13-winx64.msi`） | 只负责把程序文件复制到安装目录 |
| MySQL Configurator（配置工具，MSI 一起装好） | 写配置文件、建数据目录和系统数据库、设置 root 密码、注册并启动服务 |

网上有些教程用的是「MySQL Installer」，那是 MySQL 8.0 用的安装工具，一个程序里能装服务器、Workbench 等很多产品。MySQL 官方下载页说明：8.0 是最后一个使用 MySQL Installer 的系列，从 8.1 起服务器改用 MSI 安装包，并附带 MySQL Configurator。看到教程里说 MySQL Installer，说明它写的是 8.0。

---

## 2.2 安装前检查

### 第 1 步：确认是 64 位系统

打开「设置」→「系统」→「系统信息」，看「系统类型」一行。

**看到什么算做对**：显示「64 位操作系统，基于 x64 的处理器」。MySQL 8.4 只有 64 位的 Windows 版本。

### 第 2 步：确认电脑上没有别的 MySQL

以前装过 MySQL、或者装过带数据库的集成软件（例如 XAMPP），会占用 3306 端口，新装的 MySQL 就启动不了。

在开始菜单里搜索 `PowerShell`，打开「Windows PowerShell」，输入：

```powershell
PS C:\Users\zhang> Get-Service *mysql*
```

| 部分 | 作用 |
|---|---|
| `Get-Service` | 列出 Windows 服务 |
| `*mysql*` | 只列名字里带 mysql 的（不区分大小写，`*` 表示任意字符） |

**看到什么算做对**：什么都不显示，直接回到提示符，说明没有 MySQL 服务。

如果列出了服务（例如 `MySQL80`），说明以前装过。它里面可能有别人的数据，**不要直接卸载**，先问清楚是谁装的、数据还要不要。学习用的电脑上确认不要了，可以在「设置」→「应用」→「安装的应用」里卸载旧的 MySQL Server。

再检查 3306 端口有没有被占用：

```powershell
PS C:\Users\zhang> Get-NetTCPConnection -LocalPort 3306 -State Listen
```

**看到什么算做对**：显示红色的错误信息，内容大意是找不到本地端口为 3306 的连接（`No MSFT_NetTCPConnection objects found with property 'LocalPort' equal to '3306'`），说明端口空着。如果列出了一行，说明有程序在用 3306，最后一列 `OwningProcess` 是那个程序的进程号。

⚠ 本节 PowerShell 输出未实机验证。

### 第 3 步：确认装了 Visual C++ 运行库

MySQL 8.4 是用 Visual Studio 2019 编译的，运行时需要微软的 Visual C++ 运行库。MSI 安装包会检查，缺少时会显示（这段文字取自 MSI 安装包）：

```text
This application requires Visual Studio 2019 x64 Redistributable. Please install the Redistributable then run this installer again.
```

大多数 Windows 11 电脑已经装过。打开「设置」→「应用」→「安装的应用」，搜索 `Visual C++`，能看到「Microsoft Visual C++ 2015-2022 Redistributable (x64)」或更新的版本就可以。

没有的话，从微软官网的「最新受支持的 Visual C++ 可再发行程序包下载」页面下载 X64 版的 `vc_redist.x64.exe` 安装，装完再运行 MySQL 的 MSI。

---

## 2.3 下载 MSI 安装包

![在下载页面选择 8.4.13 LTS、Microsoft Windows，下载 MSI Installer，再点 No thanks 直接下载](images/ch02-03-下载页面.png)

*图 2-3　下载页面（示意图）*

### 第 1 步：打开下载页面

浏览器打开 `https://dev.mysql.com/downloads/mysql/`。

### 第 2 步：选版本和系统

1. Select Version 选 **8.4.13 LTS**（如果有更新的 8.4.x，选最新的 8.4.x，本书内容同样适用）。
2. Select Operating System 选 **Microsoft Windows**。
3. 在列表里找 **Windows (x86, 64-bit), MSI Installer**，文件名 `mysql-8.4.13-winx64.msi`，约 130 MB，点 **Download**。

不要下成 ZIP Archive，那是手工配置用的压缩包，不带安装向导。

### 第 3 步：跳过注册

下一页会让你登录或注册 Oracle 账号。点页面下方的 **No thanks, just start my download.**，直接开始下载。

### 第 4 步：核对文件（可选）

下载页面上每个文件下面有一串 MD5 值。在 PowerShell 里算一下下载的文件：

```powershell
PS C:\Users\zhang> Get-FileHash -Algorithm MD5 .\Downloads\mysql-8.4.13-winx64.msi
```

**看到什么算做对**：`Hash` 一列是 `FF44ED8AF9F45ACA5ECE06BB0DB5E5DB`，和页面上的值一致（PowerShell 显示大写，页面显示小写，字母大小写不影响）。这个值是写作时对官方下载的 `mysql-8.4.13-winx64.msi`（136,192,000 字节）实际计算的结果。不一致说明文件没下完整，重新下载。

---

## 2.4 运行 MSI 安装程序文件

### 第 1 步：启动安装

双击下载的 `mysql-8.4.13-winx64.msi`。第一页是 **Welcome to the MySQL Server 8.4 Setup Wizard**，点 **Next**。

### 第 2 步：接受许可协议

**End-User License Agreement** 页勾选 **I accept the terms in the License Agreement**，点 **Next**。

### 第 3 步：选安装类型

![Choose Setup Type 页选 Typical](images/ch02-04-选择安装类型.png)

*图 2-4　选择安装类型（示意图，英文文字取自 MSI 安装包）*

| 选项 | 作用 | 选不选 |
|---|---|---|
| Typical | 装最常用的部分：服务器、命令行客户端和工具 | **选这个** |
| Custom | 自己选装哪些部分、装到哪里 | 想把程序装到 D 盘时用 |
| Complete | 装全部部分（多了开发用的头文件、调试文件等） | 不需要 |

点 **Typical** 后到 **Ready to install MySQL Server 8.4** 页，点 **Install**。Windows 弹出「你要允许此应用对你的设备进行更改吗？」时点「是」。

### 第 4 步：完成并启动配置工具

![安装完成页保持勾选 Run MySQL Configurator，点 Finish](images/ch02-05-安装完成.png)

*图 2-5　安装完成（示意图）*

看到 **Completed the MySQL Server Setup Wizard**，保持勾选 **Run MySQL Configurator**，点 **Finish**。MySQL Configurator 会自动打开。

**看到什么算做对**：`C:\Program Files\MySQL\MySQL Server 8.4\bin\` 文件夹里有 `mysqld.exe` 和 `mysql.exe`。

**改一处试试**：如果在这一步取消了勾选，MySQL Configurator 不会打开，这时**服务器还不能用**：没有数据目录，也没有服务。补救方法：在开始菜单里找到 **MySQL Configurator** 打开，接着做 2.5 节。

---

## 2.5 用 MySQL Configurator 配置服务器

MySQL Configurator 左边是步骤列表，右边是当前步骤的选项。第一页 Welcome 直接点 **Next**。

### 第 1 步：Type and Networking（类型和网络）

![Config Type 选 Development Computer，端口 3306，取消勾选 Open Windows Firewall port](images/ch02-06-TypeAndNetworking.png)

*图 2-6　Type and Networking（示意图）*

| 选项 | 设置 | 作用 |
|---|---|---|
| Config Type | **Development Computer** | 按「开发用的电脑，上面还运行着很多别的程序」来分配内存，占用最少。其他选项：Server（服务器上还有网站等程序，用中等内存）、Dedicated（专门跑 MySQL 的服务器，用大部分内存） |
| TCP/IP | 勾选，Port 保持 **3306** | 客户端通过 TCP/IP 网络协议连接，即使在本机也是这样 |
| X Protocol Port | 保持 33060 | MySQL 的另一种连接协议，给 MySQL Shell 等工具用，本书不用 |
| Open Windows Firewall port for network access | **取消勾选** | 勾选会在 Windows 防火墙上开放 3306，让别的电脑也能连。学习时只在本机连，不用开放 |
| Named Pipe、Shared Memory | 不勾选 | Windows 特有的两种本机连接方式，本书不用 |
| Show advanced and logging options | 不勾选 | 勾选后多出日志和高级选项两页，现在保持默认 |

如果 3306 已经被别的程序占用，端口框旁边会出现错误图标，**Next** 按钮不能点。这时回到 2.2 节第 2 步查清楚是谁占用。

### 第 2 步：Accounts and Roles（账号和角色）

![输入两遍 root 密码](images/ch02-07-AccountsAndRoles.png)

*图 2-7　Accounts and Roles（示意图）*

1. **MySQL Root Password** 和 **Repeat Password** 输入两遍相同的密码。
2. **MySQL User Accounts** 不用加，第 40 章用 SQL 建账号。
3. 点 **Next**。

root 是 MySQL 里权限最大的账号，能做任何事。它的密码和 Windows 登录密码没有关系。本书例子里写的是 `Root#2026`，你用自己的密码时，后面所有例子里把 `Root#2026` 换成你的密码。

**把密码记在安全的地方。** 忘了 root 密码，MySQL 不会告诉你，只能按第 40 章的方法重置。

### 第 3 步：Windows Service（Windows 服务）

![服务名 MySQL84，勾选开机启动，以 Standard System Account 运行](images/ch02-08-WindowsService.png)

*图 2-8　Windows Service（示意图）*

| 选项 | 设置 | 作用 |
|---|---|---|
| Configure MySQL Server as a Windows Service | 勾选 | 注册成 Windows 服务 |
| Windows Service Name | 保持 **MySQL84** | 服务的名字，默认是 MySQL 加版本号。后面的命令都用这个名字 |
| Start the MySQL Server at System Startup | 勾选 | 服务的启动类型设为「自动」：开机自动启动 |
| Run Windows Service as | **Standard System Account** | 服务以 Windows 自带的「网络服务」（Network Service）账号运行，权限较低，比用管理员账号运行安全 |

### 第 4 步：Server File Permissions 和 Sample Databases

- **Server File Permissions**（服务器文件权限）：保持默认的第一项。它让 `Data` 文件夹只有运行服务的账号和 Administrators 组能访问，其他用户都不能打开。
- **Sample Databases**（示例数据库）：两个都不勾选。它们是官方的 sakila、world 示例库，本书用自己的示例库 shop（第 10 章建）。

### 第 5 步：Apply Configuration（执行配置）

![点 Execute，各步骤依次变成绿色的对勾](images/ch02-09-ApplyConfiguration.png)

*图 2-9　Apply Configuration（示意图）*

1. 点 **Execute**。
2. 等各个步骤前面都变成绿色的 √，一般一两分钟。
3. 点 **Next**，最后一页点 **Finish**。

**看到什么算做对**：所有步骤都是绿色的 √，没有红色的 ×。

如果某一步失败，过程会停下来。点 **Log** 标签，看最后几行写了什么，再看 2.9 节的常见问题。

---

## 2.6 装好后确认

### 第 1 步：服务在运行

按 Win+R，输入 `services.msc`，回车，打开「服务」窗口，在列表里找 MySQL84：

![服务窗口里 MySQL84 的状态是正在运行，启动类型是自动](images/ch02-10-服务窗口.png)

*图 2-10　服务窗口里的 MySQL84（示意图）*

也可以在 PowerShell 里查：

```powershell
PS C:\Users\zhang> Get-Service MySQL84

Status   Name               DisplayName
------   ----               -----------
Running  MySQL84            MySQL84
```

**看到什么算做对**：「状态」是「正在运行」，PowerShell 里 `Status` 是 `Running`。

### 第 2 步：3306 端口在等待连接

```powershell
PS C:\Users\zhang> Get-NetTCPConnection -LocalPort 3306 -State Listen

LocalAddress                        LocalPort RemoteAddress                       RemotePort State       AppliedSetting OwningProcess
------------                        --------- -------------                       ---------- -----       -------------- -------------
::                                  3306      ::                                  0          Listen                     5012
0.0.0.0                             3306      0.0.0.0                             0          Listen                     5012
```

| 列 | 意思 |
|---|---|
| `LocalAddress` | `0.0.0.0` 表示本机所有的 IPv4 地址，`::` 表示所有的 IPv6 地址。MySQL 默认两种都监听 |
| `State` 是 `Listen` | 正在等待连接（监听） |
| `OwningProcess` | 占用端口的进程号，就是 mysqld.exe。每次启动都不一样，你的数字和这里不同 |

**看到什么算做对**：至少有一行 `LocalPort` 是 `3306`、`State` 是 `Listen`。

⚠ 以上两段 PowerShell 输出未实机验证。

### 第 3 步：用 root 登录

现在 Path 里还没有 MySQL 的 bin 目录，要写 mysql.exe 的完整路径。路径里有空格，要加引号；PowerShell 里运行带引号的程序路径，前面要加 `&`：

```text
PS C:\Users\zhang> & "C:\Program Files\MySQL\MySQL Server 8.4\bin\mysql.exe" -u root -p
Enter password: 
Welcome to the MySQL monitor.  Commands end with ; or \g.
Your MySQL connection id is 8
Server version: 8.4.13 MySQL Community Server - GPL

Copyright (c) 2000, 2026, Oracle and/or its affiliates.

Oracle is a registered trademark of Oracle Corporation and/or its
affiliates. Other names may be trademarks of their respective
owners.

Type 'help;' or '\h' for help. Type '\c' to clear the current input statement.

mysql> SELECT VERSION();
+-----------+
| VERSION() |
+-----------+
| 8.4.13    |
+-----------+
1 row in set (0.00 sec)

mysql> SHOW DATABASES;
+--------------------+
| Database           |
+--------------------+
| information_schema |
| mysql              |
| performance_schema |
| sys                |
+--------------------+
4 rows in set (0.00 sec)

mysql> exit
Bye
```

| 步骤 | 说明 |
|---|---|
| `Enter password:` | 输入 2.5 节设置的 root 密码，屏幕上不显示，输完按回车 |
| `SELECT VERSION();` | 查服务器版本，是 8.4.13 |
| `SHOW DATABASES;` | 刚装好只有 4 个系统数据库（第 6 章讲它们的用处） |
| `exit` | 退出客户端，回到 PowerShell |

**看到什么算做对**：版本是 `8.4.13`，有 4 个系统数据库。

**改一处试试**：故意输错密码，会看到：

```text
ERROR 1045 (28000): Access denied for user 'root'@'localhost' (using password: YES)
```

`Access denied` 是拒绝访问，`using password: YES` 表示你输入了密码但不对。能看到这个报错，说明服务器在正常工作，只是密码错了。和第 1 章的 ERROR 2003（连不上服务器）是两回事。

以上 `mysql>` 里的输出是在 MySQL 8.4.13 上实测的（connection id 会不同）。

### 第 4 步：看一眼数据目录

在文件资源管理器的地址栏输入 `C:\ProgramData\MySQL\MySQL Server 8.4` 回车，能看到 `my.ini` 和 `Data` 文件夹。双击 `Data` 时 Windows 会提示你没有权限访问，点「继续」用管理员身份打开（这就是第 4 步 Server File Permissions 设置的结果）。里面的内容和图 1-6 一样：`mysql`、`sys`、`performance_schema` 三个文件夹和 `ibdata1`、`mysql.ibd` 等文件。

**只看不动**。不要在这里新建、删除或修改任何文件。

---

## 2.7 把 bin 目录加进 Path

### 原理

每次都写 `& "C:\Program Files\MySQL\MySQL Server 8.4\bin\mysql.exe"` 太长了。

**Path 是一个环境变量（environment variable），里面存着一串文件夹。你在命令行里输入一个程序名（例如 `mysql`），Windows 会依次到这些文件夹里找同名的程序。** 把 MySQL 的 bin 文件夹加进 Path，以后直接输入 `mysql` 就行。

### 第 1 步：先看看没加之前的样子

```text
PS C:\Users\zhang> mysql --version
mysql : 无法将“mysql”项识别为 cmdlet、函数、脚本文件或可运行程序的名称。请检查名称的拼写，如果包括路径，请确保路径正确，然后再试一次。
所在位置 行:1 字符: 1
+ mysql --version
+ ~~~~~
    + CategoryInfo          : ObjectNotFound: (mysql:String) [], CommandNotFoundException
    + FullyQualifiedErrorId : CommandNotFoundException
```

意思是：PowerShell 在 Path 的所有文件夹里都没找到叫 mysql 的程序。

### 第 2 步：编辑 Path

![在编辑环境变量窗口里新建一行 C:\Program Files\MySQL\MySQL Server 8.4\bin](images/ch02-11-编辑Path.png)

*图 2-11　把 bin 目录加进 Path（示意图）*

1. 开始菜单搜索「编辑账户的环境变量」，打开。
2. 上半部分「用户变量」里选中 **Path**，点「编辑」。
3. 点「新建」，输入 `C:\Program Files\MySQL\MySQL Server 8.4\bin`。
4. 点「确定」，再点外面窗口的「确定」。

这里改的是「用户变量」，只对当前 Windows 用户生效，不需要管理员权限。

### 第 3 步：重新打开 PowerShell 测试

**先关掉所有 PowerShell 窗口**，再打开一个新的。已经打开的窗口还记着旧的 Path，不会自动更新。

```text
PS C:\Users\zhang> mysql --version
mysql  Ver 8.4.13 for Win64 on x86_64 (MySQL Community Server - GPL)
```

**看到什么算做对**：显示 `Ver 8.4.13`。行首可能显示成 mysql.exe 的完整路径，这不影响使用。

以后本书的命令都直接写 `mysql -u root -p`。

⚠ 本节 PowerShell 的输出未实机验证；写作环境（Linux）里 `mysql --version` 的实测输出是 `mysql  Ver 8.4.13 for Linux on x86_64 (MySQL Community Server - GPL)`，除了系统名，格式一样。

---

## 2.8 启动、停止、重新启动服务

服务已经设成开机自动启动，平时不用管。以下情况需要手动操作：

| 情况 | 操作 |
|---|---|
| 改了配置文件 my.ini（第 5 章） | 重新启动，新配置才生效 |
| 想临时关掉 MySQL，腾出内存 | 停止 |
| 电脑上的 MySQL 停了，要恢复 | 启动 |

### 方法一：在「服务」窗口里操作

`services.msc` → 右键 **MySQL84** → 选「启动」「停止」或「重新启动」。

### 方法二：用命令

启动和停止服务需要管理员权限。在开始菜单里右键「Windows PowerShell」→「以管理员身份运行」，提示符会变成 `PS C:\Windows\system32>`：

```text
PS C:\Windows\system32> Stop-Service MySQL84
PS C:\Windows\system32> Get-Service MySQL84

Status   Name               DisplayName
------   ----               -----------
Stopped  MySQL84            MySQL84

PS C:\Windows\system32> Start-Service MySQL84
PS C:\Windows\system32> Restart-Service MySQL84
```

| 命令 | 作用 |
|---|---|
| `Stop-Service MySQL84` | 停止服务，mysqld 把内存里的数据写完、关闭文件后退出 |
| `Start-Service MySQL84` | 启动服务 |
| `Restart-Service MySQL84` | 先停止再启动 |

命令执行成功时不显示任何内容，用 `Get-Service MySQL84` 查看结果。

**看到什么算做对**：停止后 `Status` 是 `Stopped`，启动后是 `Running`。

**改一处试试**：在普通（非管理员）的 PowerShell 里运行 `Stop-Service MySQL84`，会报错「无法打开计算机“.”上的 MySQL84 服务」，这是权限不够，换成管理员窗口就行。

**不要**在任务管理器里直接「结束任务」mysqld.exe。那相当于突然断电，MySQL 下次启动时要花时间恢复数据。

⚠ 本节 PowerShell 的输出未实机验证。

---

## ⚠ 常见问题

### 配置时 3306 端口被占用，Next 按钮点不了

**现象**：Type and Networking 页的 Port 框旁边出现错误图标，**Next** 是灰色的。

**原因**：电脑上已经有程序在用 3306 端口，通常是以前装的 MySQL，或者 XAMPP 等集成软件里的 MariaDB。

**处理步骤**：

1. 在 PowerShell 里运行 `Get-NetTCPConnection -LocalPort 3306 -State Listen`，记下最后一列 `OwningProcess` 的进程号，例如 `4321`。
2. 运行 `Get-Process -Id 4321`，看 `ProcessName` 是什么程序（例如 `mysqld`）。
3. 如果是不再使用的旧 MySQL：在「服务」窗口里停止它并把启动类型改成「禁用」，或者卸载。
4. 如果那个程序还要用：回到 MySQL Configurator，把 Port 改成 **3307**。以后连接时都要加 `-P 3307`（第 4 章）。

**怎样算处理好**：Port 框旁边的错误图标消失，**Next** 可以点。

**怎样预防**：安装前按 2.2 节第 2 步检查。一台电脑上只装一个 MySQL 最省事。

### 执行配置时「启动服务器」这一步失败

![服务启动失败时，打开 Data 文件夹里的 .err 错误日志，从后往前找 ERROR 行](images/ch02-12-服务启动失败怎样查.png)

*图 2-12　服务启动失败时怎样查原因*

**现象**：Apply Configuration 里启动服务器的那一步显示红色的 ×；或者以后某天服务启动不了，「服务」窗口提示服务启动后又停止了。

**原因**：mysqld 启动时遇到了错误，自己退出了。具体原因写在**错误日志**里。错误日志在数据目录下，文件名是「电脑名.err」，例如 `C:\ProgramData\MySQL\MySQL Server 8.4\Data\ZHANGSAN-PC.err`。

**处理步骤**：

1. 用记事本打开这个 `.err` 文件（需要管理员权限：以管理员身份打开记事本，再「文件」→「打开」）。
2. 拉到最后，从下往上找带 `[ERROR]` 的行。
3. 按内容处理。下面两种最常见，是在 MySQL 8.4.13 上实测的错误日志：

   端口被占用：

   ```text
   2027-01-01T08:00:51.785145Z 0 [ERROR] [MY-010262] [Server] Can't start server: Bind on TCP/IP port: Address already in use
   2027-01-01T08:00:51.785156Z 0 [ERROR] [MY-010257] [Server] Do you already have another mysqld server running on port: 3306 ?
   2027-01-01T08:00:51.785178Z 0 [ERROR] [MY-010119] [Server] Aborting
   ```

   处理：按上一个问题查出占用 3306 的程序。（Windows 上第一行冒号后面的说明文字可能不同，第二行是一样的。）

   配置文件里有写错的参数（这里把 `max_connections` 写成了 `max_conections`）：

   ```text
   2027-01-01T08:00:56.226116Z 0 [ERROR] [MY-000067] [Server] unknown variable 'max_conections=200'.
   2027-01-01T08:00:56.226606Z 0 [ERROR] [MY-010119] [Server] Aborting
   ```

   处理：打开 `my.ini`，改正引号里的那一行，保存后再启动服务（第 5 章讲怎样改 my.ini）。

**怎样算处理好**：服务状态变成「正在运行」，能用 `mysql -u root -p` 登录。

**怎样预防**：改 my.ini 之前先复制一份备份；改完马上重新启动服务，出了问题立刻知道是刚才改的那一行。

### 重装以后，新设的 root 密码登录不了

**现象**：卸载 MySQL 后重新安装，在 Accounts and Roles 里设了新密码，登录时却报 `ERROR 1045 (28000): Access denied for user 'root'@'localhost' (using password: YES)`；用旧密码反而能登录。

**原因**：卸载 MSI 只删除 `Program Files` 里的程序文件，**不删除** `C:\ProgramData\MySQL\MySQL Server 8.4\` 里的数据目录。重装时 MySQL Configurator 发现数据目录已经存在，就直接使用它，里面的账号和密码都是旧的，新设的密码没有写进去。

**处理步骤**：

1. 先试旧密码能不能登录。能登录，说明旧数据还在，可以继续用旧数据和旧密码。
2. 确认旧数据都不要了（学习电脑上），才删除旧数据：在「服务」窗口停止 MySQL84，再打开 MySQL Configurator，选择删除（Remove）当前的服务器配置，勾选同时删除数据目录。
3. 重新运行 MySQL Configurator 配置一遍，设置新的 root 密码。

**怎样算处理好**：用新密码登录，`SHOW DATABASES;` 只有 4 个系统数据库。

**怎样预防**：重装前先想清楚数据要不要。要的话先用第 43 章的 mysqldump 备份。

⚠ 第 2 步 MySQL Configurator 删除配置的界面未实机验证，以实际显示为准。

### 输入 mysql 提示「无法将“mysql”项识别为 cmdlet」

**现象**：在 PowerShell 里输入 `mysql -u root -p`，显示 `无法将“mysql”项识别为 cmdlet、函数、脚本文件或可运行程序的名称`。

**原因**：MySQL 的 bin 目录不在 Path 里；或者加了 Path，但用的还是加之前打开的 PowerShell 窗口。

**处理步骤**：

1. 关掉所有 PowerShell 窗口，重新打开一个，再试一次。
2. 还不行，按 2.7 节检查 Path 里的那一行，路径要和 `C:\Program Files\MySQL\MySQL Server 8.4\bin` 完全一致（不要多空格、不要少 `\bin`）。
3. 在文件资源管理器里打开这个路径，确认里面有 `mysql.exe`。

**怎样算处理好**：`mysql --version` 显示 `Ver 8.4.13`。

**怎样预防**：改完环境变量，养成重新打开命令行窗口的习惯。

---

## 🎯 动手练习

### 练习 1：用一条命令查出服务的启动类型

在「服务」窗口里能看到 MySQL84 的启动类型是「自动」。试着只用 PowerShell，一条命令同时显示 MySQL84 的服务名、状态和启动类型。

提示：`Get-Service` 默认不显示启动类型；用管道 `|` 把结果交给 `Select-Object`，它可以选出要显示的属性，启动类型的属性名是 `StartType`。

**验收标准**：输出里有三列 `Name`、`Status`、`StartType`，值分别是 `MySQL84`、`Running`、`Automatic`。

### 练习 2：亲手验证「服务器停了，客户端就连不上」

1. 用管理员 PowerShell 停止 MySQL84。
2. 在普通 PowerShell 里运行 `mysql -u root -p`，看报错。
3. 启动 MySQL84，再运行一次 `mysql -u root -p`。

**验收标准**：第 2 步看到 `ERROR 2003 (HY000): Can't connect to MySQL server on 'localhost:3306' (10061)`；第 3 步能登录并看到 `mysql>` 提示符。

卡住了看文末参考答案。

---

## 📌 一句话总结

MSI 装程序，MySQL Configurator 建数据目录和 MySQL84 服务，服务开机就在 3306 端口等待连接。

---

## 和 SQL Server 不同的地方

| 项目 | SQL Server | MySQL 8.4 | 要注意什么 |
|---|---|---|---|
| 安装程序 | 一个安装中心（SQL Server Installation Center）装引擎、配置、选功能 | MSI 装程序文件 + MySQL Configurator 做配置 | 只运行了 MSI 没运行 MySQL Configurator，服务器不能用 |
| 管理员账号 | `sa`（混合模式时）或安装时指定的 Windows 管理员 | `root` | 社区版不能用 Windows 身份登录，只能用密码 |
| 身份验证 | Windows 身份验证 + SQL Server 身份验证 | 只有 MySQL 自己的用户名和密码（Windows 身份验证只有企业版） | 连接串里总要写用户名和密码 |
| 服务账号 | `NT Service\MSSQLSERVER` | Network Service（网络服务） | 都是低权限的内置账号，保持默认 |
| 数据文件默认位置 | `C:\Program Files\Microsoft SQL Server\MSSQL16.MSSQLSERVER\MSSQL\DATA` | `C:\ProgramData\MySQL\MySQL Server 8.4\Data` | MySQL 的在隐藏文件夹 ProgramData 下 |
| 配置在哪里改 | SQL Server 配置管理器、SSMS 里的服务器属性 | 文本文件 `my.ini` | 改完要重启服务（第 5 章） |
| 网络连接 | Developer 版和 Express 版装好后 TCP/IP 默认关闭，要在配置管理器里开 | TCP/IP 默认开启，监听 3306 | MySQL 装好就能用 TCP/IP 连；要给别的电脑连还要开防火墙（第 42 章） |
| 错误日志 | `ERRORLOG` 文件，SSMS 里能看 | 数据目录下的 `电脑名.err` | 服务启动失败先看它 |

---

## 下一章

在 Ubuntu 26.04 服务器上用 apt 安装 MySQL 8.4，并弄清楚为什么 Ubuntu 上的 root 不输密码就能登录。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

### 练习 1

```powershell
PS C:\Users\zhang> Get-Service MySQL84 | Select-Object Name, Status, StartType

Name     Status StartType
----     ------ ---------
MySQL84 Running Automatic
```

思路：`Get-Service MySQL84` 取出服务对象，`|` 把它交给 `Select-Object`，`Name, Status, StartType` 是要显示的三个属性。`Automatic` 就是「服务」窗口里的「自动」，对应 MySQL Configurator 里勾选的 Start the MySQL Server at System Startup。

⚠ 输出未实机验证，列宽可能和这里略有不同。

### 练习 2

第 1 步，管理员 PowerShell：

```text
PS C:\Windows\system32> Stop-Service MySQL84
```

第 2 步，普通 PowerShell：

```text
PS C:\Users\zhang> mysql -u root -p
Enter password: 
ERROR 2003 (HY000): Can't connect to MySQL server on 'localhost:3306' (10061)
```

注意：输入密码之后才报错。客户端先问密码，再去连服务器，连不上才报 2003。

第 3 步，管理员 PowerShell 运行 `Start-Service MySQL84`，再在普通 PowerShell 里运行 `mysql -u root -p`，输入密码后看到 `Welcome to the MySQL monitor.` 和 `mysql>`。

思路：ERROR 2003 说明「那个端口上没有服务器」，ERROR 1045 说明「服务器在，但账号或密码不对」。看到报错先分清是哪一种。

⚠ Windows 上的原因代码 10061 未实机验证；写作环境（Linux）实测是 111，含义相同。
