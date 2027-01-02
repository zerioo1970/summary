# 第 4 章 WSL 的原理和安装：在 Windows 上装好 Ubuntu 26.04

> 所属部分：第二部分 WSL 练习环境　·　预计用时：60 分钟（阅读 25 分钟 + 安装 35 分钟，含下载和重启）

## 这一章学什么

前三章讲的命令，都要在一台 Ubuntu 上运行。本书不需要你另外准备服务器，也不需要装 VMware 之类的虚拟机软件：Windows 11 自带的 WSL 就能运行一个真正的 Ubuntu。

学完这一章，你能做到：

- 说清楚 WSL 2 是怎么在 Windows 上运行 Ubuntu 的：内核在哪里、文件存在哪里。
- 检查电脑能不能装 WSL。
- 用一条命令装好 Ubuntu 26.04，并确认装对了。
- 知道 Ubuntu 的文件在 Windows 上对应哪个文件，以及不能怎样动它。

本章有三个新概念：WSL 2 轻量虚拟机、发行版（在 WSL 里的含义）、虚拟磁盘 ext4.vhdx。

## 开始之前

- 第 1–3 章你已经知道：内核和发行版是两样东西，WSL 里的内核由微软提供（第 1 章图 1-7）；Linux 只有一棵目录树，Windows 的 C 盘在 `/mnt/c`（第 3 章）。
- 需要准备：
  - 一台 **Windows 11** 电脑，你的 Windows 账号有管理员权限。
  - 能上网。要下载约 400 MB。
  - C 盘至少留出 5 GB 空闲空间。Ubuntu 装好后约占 1.3 GB，以后装软件还会变大。
  - 公司电脑如果装了管控软件或者不能访问 Microsoft Store，先看常见问题 4。

> ⚠ 本章的操作都在 Windows 上进行，写作环境不是 Windows，**全章的 Windows 操作都未实机验证**。命令和参数来自微软 WSL 官方文档；PowerShell 里显示的中文提示取自 WSL 开源代码里的中文翻译文件；Ubuntu 首次启动时的英文提示取自 Ubuntu 26.04.1 官方 WSL 安装包里的设置脚本。真实界面可能有细节差异，请以你电脑上看到的为准。

---

## 4.1 WSL 是什么

### 原理

**WSL（Windows Subsystem for Linux，适用于 Linux 的 Windows 子系统）是 Windows 自带的一项功能，让你在 Windows 上直接运行 Linux 发行版。现在的版本叫 WSL 2：它在后台运行一台由 Windows 自动管理的轻量虚拟机，虚拟机里是微软编译的 Linux 内核，你装的 Ubuntu 就运行在这个内核上。**

![WSL 2 的结构：Windows 11 里的虚拟机平台上运行 WSL 2 轻量虚拟机，里面是微软的 Linux 内核，Ubuntu-26.04 和其他发行版各自有一个 ext4.vhdx 虚拟磁盘](images/ch04-01-WSL2的结构.png)

*图 4-1　WSL 2 的结构（示意图）*

从外到内一层层看：

| 层 | 是什么 | 谁负责 |
|---|---|---|
| 虚拟机平台 | Windows 的一个可选组件，基于 Hyper-V 虚拟化技术，让 Windows 能运行虚拟机 | 安装 WSL 时自动打开 |
| WSL 2 轻量虚拟机 | 一台不用你管的虚拟机，里面运行 Linux 内核 | Windows 自动启动、自动关闭 |
| Linux 内核 | 微软根据 kernel.org 的源代码编译、专门为 WSL 调整过的内核 | 随 WSL 更新（`wsl --update`） |
| 发行版 | 你装的 Ubuntu-26.04。也可以同时装好几个发行版，它们互相隔离，共用同一个内核 | 你自己 |
| 虚拟磁盘 ext4.vhdx | 每个发行版的全部文件，都放在 Windows 上的一个 `ext4.vhdx` 文件里 | WSL 自动创建，自动变大 |

**发行版**在 WSL 里有一个具体的意思：一个装进 WSL 的 Linux 系统，有自己的名字（例如 `Ubuntu-26.04`）和自己的虚拟磁盘。一台电脑上可以同时装 `Ubuntu-26.04` 和 `Ubuntu-24.04`，它们是两套互不影响的系统。

### 打开 Ubuntu 时发生了什么

![打开 Ubuntu 时：wsl.exe 请 WSL 服务启动发行版；虚拟机没运行就先启动它；挂载 ext4.vhdx 作为根目录；启动 systemd；以你的身份启动 bash](images/ch04-02-打开Ubuntu时发生了什么.png)

*图 4-2　打开 Ubuntu 时 WSL 做了哪些事*

关掉 Ubuntu 的窗口以后，WSL 也不会一直占着资源。按微软文档里的默认设置：发行版空闲 15 秒后停止，整个虚拟机再空闲 60 秒后关闭。

### 为什么这样设计

| 和谁比 | WSL 2 的好处 | WSL 2 的代价 |
|---|---|---|
| 完整虚拟机（VMware 等） | 不用建虚拟机、分硬盘、装系统；打开就能用，一两秒启动；内存用多少占多少 | 学不到装系统和开机过程（第 2 章 2.4 节） |
| 旧版 WSL 1 | 用真正的 Linux 内核，所有 Linux 程序都能运行，能用 systemd | 访问 `/mnt/c` 上的 Windows 文件比 WSL 1 慢（第 3 章常见问题 6） |

### WSL 默认能用多少资源

| 资源 | 默认上限 | 说明 |
|---|---|---|
| 内存 | Windows 内存的 50% | 用多少占多少，不会一开机就占满 |
| CPU | 和 Windows 一样多的逻辑处理器 | |
| 虚拟磁盘 | 每个发行版最大 1 TB | 文件放进去自动变大；删掉文件不会自动变小（第 50 章） |

这些都可以在 `C:\Users\你的用户名\.wslconfig` 文件里修改，本书第 59 章（swap）和第 62 章（网络模式）会用到。

### 反例：什么时候 WSL 不合适

- **正式的服务器。** WSL 是给开发和学习用的，Windows 关机它就停了，也不能像服务器一样长期对外提供服务。
- **要学装系统、开机引导、真实网卡配置。** 这些由 Windows 代管，WSL 里练不了，要用 VMware 之类的完整虚拟机或真服务器。

---

## 4.2 安装前检查

### 目的

WSL 2 要用 CPU 的虚拟化功能。这个功能要在电脑的固件（BIOS/UEFI）里打开，大多数新电脑默认已打开，但有些电脑出厂时关着。装之前先检查，可以少走弯路。

### 执行步骤

#### 第 1 步　确认是 Windows 11

按 **Win + R**，输入 `winver`，按回车。弹出的「关于 Windows」窗口里写着 **Windows 11** 和版本号。

**看到什么算做对**：窗口里写的是 Windows 11。

#### 第 2 步　确认虚拟化已启用

1. 按 **Ctrl + Shift + Esc** 打开任务管理器。
2. 左边点 **性能**。
3. 点 **CPU**。
4. 看右下方的 **虚拟化** 一项。

![任务管理器的性能页面，CPU 下方「虚拟化」显示「已启用」](images/ch04-03-任务管理器看虚拟化.png)

*图 4-3　在任务管理器里检查虚拟化（示意图，与真实界面可能有细节差异）*

**看到什么算做对**：「虚拟化」后面写着 **已启用**。写的是「已禁用」，先按常见问题 1 处理，再继续安装。

#### 第 3 步　确认 C 盘空间

打开「此电脑」，看 C 盘的可用空间。

**看到什么算做对**：C 盘可用空间大于 5 GB。

---

## 4.3 安装 WSL 和 Ubuntu 26.04

### 方法

| 方法 | 命令 | 结果 |
|---|---|---|
| **指定版本安装（本书用）** | `wsl --install Ubuntu-26.04` | 装一个名字固定叫 `Ubuntu-26.04` 的发行版 |
| 装默认的 Ubuntu | `wsl --install` | 装一个叫 `Ubuntu` 的发行版，现在也是 26.04，但名字里看不出版本 |
| 从 Microsoft Store 安装 | 在 Store 里搜索 Ubuntu | 效果相同，但要能访问 Store |

本书用第一种。名字里带版本号，以后再装别的版本（例如练习里的 24.04）也不会搞混，本书所有命令也都写 `Ubuntu-26.04`。

整个安装过程：

![安装流程：管理员 PowerShell 里运行 wsl --install Ubuntu-26.04；第一次装 WSL 会要求重启，重启后再运行一次；然后下载安装 Ubuntu、自动启动、出现创建用户的提示](images/ch04-05-安装流程.png)

*图 4-4　安装流程*

### 执行步骤

#### 第 1 步　以管理员身份打开 PowerShell

1. 点任务栏上的 **开始** 按钮（或按 Win 键），直接输入 `powershell`。
2. 在搜索结果 **Windows PowerShell** 上点鼠标右键，选 **以管理员身份运行**。
3. 弹出「用户账户控制」窗口，点 **是**。

![在开始菜单搜索 powershell，右键选择以管理员身份运行，在用户账户控制里点是](images/ch04-04-以管理员身份打开PowerShell.png)

*图 4-5　以管理员身份打开 PowerShell（示意图，与真实界面可能有细节差异）*

**看到什么算做对**：窗口标题以「管理员:」开头，提示符是 `PS C:\Windows\system32>`。

> 为什么要管理员身份：第一次装 WSL 要打开「虚拟机平台」这个 Windows 组件，只有管理员能做。WSL 装好以后，日常使用不需要管理员身份。

#### 第 2 步　看看能装哪些发行版

```
PS C:\Windows\system32> wsl --list --online
```

| 部分 | 作用 |
|---|---|
| `wsl` | WSL 的命令行工具，Windows 自带 |
| `--list --online` | 列出可以在线安装的发行版，可以简写成 `wsl -l -o` |

输出的开头两行是中文说明，下面是一张表（⚠ 未实机验证，按 WSL 源代码的输出格式和写作时微软的发行版清单整理，只截取 Ubuntu 部分）：

```
以下是可安装的有效分发的列表。
使用“wsl.exe --install <Distro>”安装。

NAME                            FRIENDLY NAME
……
Ubuntu                          Ubuntu
Ubuntu-26.04                    Ubuntu 26.04 LTS
Ubuntu-24.04                    Ubuntu 24.04 LTS
Ubuntu-22.04                    Ubuntu 22.04 LTS
……
```

| 列 | 含义 |
|---|---|
| `NAME` | 安装时要写的名字，**大小写和横线都要一致** |
| `FRIENDLY NAME` | 给人看的完整名称 |

**看到什么算做对**：列表里有 `Ubuntu-26.04`。

如果第一次运行 `wsl` 时显示的是一大段帮助说明，或者提示 WSL 没有安装，不用管它，直接做第 3 步。

#### 第 3 步　安装

```
PS C:\Windows\system32> wsl --install Ubuntu-26.04
```

| 部分 | 作用 |
|---|---|
| `--install` | 安装。WSL 本身还没装时，会先把 WSL 和虚拟机平台一起装上 |
| `Ubuntu-26.04` | 要装的发行版名字，来自第 2 步的 `NAME` 一列 |

接下来会出现两种情况之一。

**情况一：电脑上第一次装 WSL，要求重启**

会先看到安装 Windows 组件的提示，例如：

```
正在安装 Windows 可选组件: VirtualMachinePlatform
```

然后提示要重新启动电脑才能生效（⚠ 未实机验证，这段提示来自 Windows 系统，具体文字可能不同）。这时 Ubuntu 还没有装上。

1. 保存好其他程序里的工作，重启电脑。
2. 重启后再按第 1 步以管理员身份打开 PowerShell。
3. **再运行一次同一条命令**：`wsl --install Ubuntu-26.04`。这次会进入情况二。

**情况二：WSL 已经装好，直接下载安装 Ubuntu**

![安装时 PowerShell 依次显示：正在下载、正在安装、已成功安装分发、正在启动、Provisioning the new WSL instance、Create a default Unix user account](images/ch04-06-安装时的输出.png)

*图 4-6　安装时依次出现的内容（示意图，与真实界面可能有细节差异）*

```
正在下载: Ubuntu 26.04 LTS
正在安装: Ubuntu 26.04 LTS
已成功安装分发。可以通过“wsl.exe -d Ubuntu-26.04”启动它
正在启动 Ubuntu-26.04...
Provisioning the new WSL instance Ubuntu-26.04
This might take a while...
Create a default Unix user account: zhang
```

| 行 | 含义 |
|---|---|
| `正在下载` | 从 Ubuntu 官网下载安装包，约 400 MB，期间有进度条 |
| `正在安装` | 建虚拟磁盘，把文件解压进去 |
| `已成功安装分发` | 安装完成。「分发」就是本书说的发行版 |
| `正在启动 Ubuntu-26.04...` | 第一次启动 |
| `Provisioning ...` | Ubuntu 自己的首次设置程序开始工作（这几行是英文，因为来自 Ubuntu） |
| `Create a default Unix user account:` | 要你给 Ubuntu 建一个用户，后面已经填好了你的 Windows 用户名（转成小写） |

**看到什么算做对**：出现 `Create a default Unix user account:`。

**到这里先停下，接着看第 5 章 5.1 节**，按那里的说明输入用户名和密码。这一步关系到你以后每天用的账号，第 5 章专门讲。

> 如果下载进度一直停在 0.0%，按 Ctrl + C 取消，看常见问题 2。

---

## 4.4 装好以后怎样确认

> 这一节在做完第 5 章 5.1 节（建好用户）之后再做。

### 执行步骤

#### 第 1 步　看已安装的发行版

关掉 Ubuntu 的窗口，打开一个**普通的** PowerShell（不用管理员身份，提示符是 `PS C:\Users\zhang>`），运行：

```
PS C:\Users\zhang> wsl --list --verbose
```

| 部分 | 作用 |
|---|---|
| `--list --verbose` | 列出已安装的发行版和它们的状态，可以简写成 `wsl -l -v` |

输出（⚠ 未实机验证，按 WSL 源代码的输出格式整理）：

```
  NAME            STATE           VERSION
* Ubuntu-26.04    Running         2
```

| 列 | 含义 |
|---|---|
| `*` | 默认发行版。直接运行 `wsl` 不写名字时，进入的就是它 |
| `NAME` | 发行版名字 |
| `STATE` | `Running` 正在运行，`Stopped` 已停止。关掉窗口后过一会儿会变成 `Stopped`（4.1 节） |
| `VERSION` | `2` 表示 WSL 2。本书必须是 2 |

**看到什么算做对**：有一行 `Ubuntu-26.04`，`VERSION` 是 `2`。

#### 第 2 步　看 WSL 自己的版本

```
PS C:\Users\zhang> wsl --version
```

输出类似下面这样（⚠ 未实机验证，各版本号以你电脑上的为准）：

```
WSL 版本: 3.0.5.0
内核版本: 6.18.58.1-1
WSLg 版本: ……
MSRDC 版本: ……
Direct3D 版本: ……
DXCore 版本: ……
Windows 版本: ……
```

新手只需要看前两行：

| 行 | 含义 |
|---|---|
| `WSL 版本` | WSL 程序本身的版本 |
| `内核版本` | 微软 Linux 内核的版本。进入 Ubuntu 后 `uname -r` 看到的就是它（第 1 章 1.6 节第 2 步） |

要把 WSL 和内核更新到最新，运行 `wsl --update`。

**看到什么算做对**：能显示出「WSL 版本」和「内核版本」两行。

#### 第 3 步　从开始菜单打开 Ubuntu

点 **开始**，输入 `ubuntu`，搜索结果里应该有 **Ubuntu 26.04 LTS**。点它打开，看到类似 `zhang@ZHANG-PC:~$` 的提示符，就说明一切正常。

以后打开 Ubuntu 有三种方法，效果相同：

| 方法 | 做法 |
|---|---|
| 开始菜单 | 搜索 `ubuntu`，点 Ubuntu 26.04 LTS |
| Windows 终端 | 标签栏的下拉箭头里选 Ubuntu 26.04 LTS（⚠ 未实机验证） |
| PowerShell 里输入命令 | `wsl -d Ubuntu-26.04`（第 5 章详细讲） |

**看到什么算做对**：出现 `你的用户名@电脑名:~$` 这样的提示符。

---

## 4.5 Ubuntu 的文件在 Windows 上是什么

### 原理

Ubuntu 里的整棵目录树，在 Windows 上就是一个文件：**ext4.vhdx**。

**ext4.vhdx 是一个虚拟磁盘文件。vhdx 是 Windows 的虚拟硬盘格式，ext4 是 Linux 常用的文件系统（第 48 章讲文件系统）。在 Ubuntu 看来它是一块硬盘，在 Windows 看来它只是一个大文件。**

![Ubuntu 的所有文件在 Windows 上是 C:\Users\zhang\AppData\Local\wsl\{一串编号}\ext4.vhdx 一个文件；表格列出查看、备份、换位置的正确做法](images/ch04-07-虚拟磁盘在哪里.png)

*图 4-7　ext4.vhdx 和 Ubuntu 的目录树（示意图）*

新版 WSL 默认把它放在 `C:\Users\你的用户名\AppData\Local\wsl\` 下面一个以一串编号命名的文件夹里。

### 执行步骤

#### 第 1 步　查出 ext4.vhdx 的完整路径

在普通 PowerShell 里运行微软文档给出的这条命令（一整行，复制粘贴即可）：

```
PS C:\Users\zhang> (Get-ChildItem -Path HKCU:\Software\Microsoft\Windows\CurrentVersion\Lxss | Where-Object { $_.GetValue("DistributionName") -eq 'Ubuntu-26.04' }).GetValue("BasePath") + "\ext4.vhdx"
```

| 部分 | 作用 |
|---|---|
| `HKCU:\...\Lxss` | 注册表里 WSL 记录所有发行版的地方 |
| `Where-Object { ... -eq 'Ubuntu-26.04' }` | 找出名字是 Ubuntu-26.04 的那一个 |
| `.GetValue("BasePath")` | 取出它的存放文件夹 |
| `+ "\ext4.vhdx"` | 接上文件名 |

输出类似（⚠ 未实机验证，编号每台电脑都不同）：

```
C:\Users\zhang\AppData\Local\wsl\{3b2d…（一串编号）…}\ext4.vhdx
```

**看到什么算做对**：输出一个以 `ext4.vhdx` 结尾的路径。

#### 第 2 步　看它有多大

把上一步的路径放进下面命令的引号里：

```
PS C:\Users\zhang> (Get-Item "第1步输出的路径").Length / 1GB
```

刚装好时大约 1–2（单位 GB，⚠ 未实机验证）。

**看到什么算做对**：显示一个数字，单位是 GB。

### 反例：不要直接动 ext4.vhdx

微软文档明确建议：不要用 Windows 的工具修改、移动或打开 `AppData` 里 WSL 的这些文件，否则发行版可能损坏。

| 想做的事 | 正确做法 | 在哪一章 |
|---|---|---|
| 从 Windows 看、复制 Ubuntu 里的文件 | 文件资源管理器地址栏输入 `\\wsl$` | 第 5 章 |
| 备份整个 Ubuntu | `wsl --export` | 第 6 章 |
| 换个盘存放、扩容、压缩 | `wsl --manage` | 第 50 章 |

---

## ⚠ 常见问题

### 问题 1：提示虚拟化未启用，错误代码 0x80370102

**现象**：安装或打开 Ubuntu 时报错，提示内容类似（WSL 中文提示原文，⚠ 未实机验证）：

```
WSL2 无法启动，因为此计算机上未启用虚拟化。
请确保计算机固件设置中“虚拟机平台”可选组件已启用，且虚拟化已开启。

通过运行以下命令启用“虚拟机平台”: wsl.exe --install --no-distribution

有关信息，请访问 https://aka.ms/enablevirtualization
```

旧一些的版本会显示 `0x80370102`。

**原因**：两种可能。一是电脑固件（BIOS/UEFI）里的 CPU 虚拟化功能没打开，任务管理器里「虚拟化」显示「已禁用」；二是 Windows 的「虚拟机平台」组件没打开。

**处理步骤**：

1. 看任务管理器（4.2 节第 2 步）。如果「虚拟化」是「已禁用」：
   1. 重启电脑，开机时按电脑厂家规定的键进入固件设置（常见的是 F2、F10、F12、Del，看开机画面提示或查电脑说明书）。
   2. 在 CPU 相关的设置里找到 **Intel Virtualization Technology（Intel VT-x）** 或 **SVM Mode（AMD）**，设为 Enabled。
   3. 保存退出，重新开机。
2. 如果「虚拟化」已经是「已启用」，在管理员 PowerShell 里运行提示里给出的命令：`wsl.exe --install --no-distribution`，然后重启电脑。
3. 重启后再运行 `wsl --install Ubuntu-26.04`。
4. 公司电脑的固件一般设了密码，请找 IT 部门处理。

**怎样算处理好**：任务管理器显示「虚拟化: 已启用」，`wsl -l -v` 里 Ubuntu-26.04 能正常运行。

**怎样预防**：装 WSL 之前先做 4.2 节的检查。

### 问题 2：下载进度一直停在 0.0%

**现象**：`正在下载: Ubuntu 26.04 LTS` 之后，进度条长时间不动。

**原因**：网络连不上下载地址，或者通过 Microsoft Store 下载时被卡住。

**处理步骤**：

1. 按 **Ctrl + C** 取消。
2. 加上 `--web-download` 参数重试，让 WSL 直接从网上下载，不经过 Microsoft Store（微软文档给出的办法）：

   ```
   PS C:\Windows\system32> wsl --install --web-download Ubuntu-26.04
   ```

3. 仍然不动的话，换一个网络（例如手机热点）再试。
4. 公司网络需要代理才能上网的，找 IT 部门确认 `releases.ubuntu.com` 能否访问。

**怎样算处理好**：进度条走到 100%，出现 `正在安装`。

**怎样预防**：在网络稳定的时候安装，不要在下载过程中让电脑睡眠。

### 问题 3：提示无效的分发名称

**现象**（WSL 中文提示原文，⚠ 未实机验证）：

```
PS C:\Windows\system32> wsl --install ubuntu-2604
无效的分发名称: 'ubuntu-2604'。
若要获取有效分发列表，请使用 'wsl.exe --list --online'。
```

**原因**：名字打错了。WSL 要求和 `wsl -l -o` 列出的 `NAME` 完全一致，`Ubuntu-26.04` 的大写 U、横线、小数点都不能少。

**处理步骤**：

1. 运行 `wsl -l -o`，找到 `Ubuntu-26.04` 这一行。
2. 照着 `NAME` 一列原样输入：`wsl --install Ubuntu-26.04`。

**怎样算处理好**：出现 `正在下载: Ubuntu 26.04 LTS`。

**怎样预防**：名字从 `wsl -l -o` 的输出里复制，不要凭记忆打。

### 问题 4：公司电脑装不上，或者不能访问 Microsoft Store

**现象**：安装时提示从 Microsoft Store 安装失败；或者按了回车以后报权限不足、被安全软件拦截。

**原因**：公司的组策略或管控软件禁止了 Microsoft Store、虚拟化功能或安装软件。

**处理步骤**：

1. 看提示里是否出现「正在尝试 Web 下载」。WSL 在 Store 装不上时会自动改用网上下载，等一等看能否继续。
2. 手动加 `--web-download` 重试（见问题 2）。
3. 仍然不行，把报错画面截图发给 IT 部门，说明需要启用「适用于 Linux 的 Windows 子系统」和「虚拟机平台」。

**怎样算处理好**：`wsl -l -v` 能看到 Ubuntu-26.04。

**怎样预防**：在公司电脑上装之前，先问 IT 部门是否允许使用 WSL。

### 问题 5：装了 WSL 以后，VMware 或 VirtualBox 变慢或打不开虚拟机

**现象**：电脑上原来有 VMware Workstation 或 VirtualBox，装了 WSL 以后虚拟机启动报错，或者运行明显变慢。

**原因**：WSL 2 用的虚拟机平台基于 Hyper-V。打开它以后，其他虚拟机软件必须改为运行在 Hyper-V 之上，旧版本做不到。微软文档说明：WSL 2 能和 VMware 15.5.5 及以上版本一起用；VirtualBox 虽然声称支持，但仍有不少问题。

**处理步骤**：

1. 把 VMware 升级到最新版（15.5.5 以上）。
2. VirtualBox 也升级到最新版；仍有问题的话，需要在 WSL 和 VirtualBox 之间二选一。
3. 两者同时运行时，虚拟机比原来稍慢是正常的。

**怎样算处理好**：WSL 和原来的虚拟机软件都能正常打开。

**怎样预防**：装 WSL 前先把其他虚拟机软件升级到最新版。

### 问题 6：在管理员 PowerShell 和普通 PowerShell 里看到的结果不一样

**现象**：在一个窗口里能打开 Ubuntu，另一个窗口里报错：

```
无法启动，因为另一个实例正在权限已提升的状态下运行。已提升权限的实例和未提升权限的实例不允许同时运行。
```

（WSL 中文提示原文，⚠ 未实机验证。）

**原因**：WSL 不允许管理员身份和普通身份同时运行同一个发行版。

**处理步骤**：

1. 关掉所有 Ubuntu 窗口和管理员 PowerShell 窗口。
2. 在普通 PowerShell 里运行 `wsl --shutdown`，把 WSL 完全停下来（第 5 章讲）。
3. 以后日常使用只用普通身份打开 Ubuntu。

**怎样算处理好**：从开始菜单打开 Ubuntu 26.04 LTS 不再报错。

**怎样预防**：管理员 PowerShell 只在安装 WSL 时用，装好以后都用普通身份。

---

## 🎯 动手练习

### 练习 1：找出另一个版本的安装命令

不要真的安装，只用 `wsl -l -o` 的输出回答：

1. 想在同一台电脑上再装一个 Ubuntu 24.04，安装命令怎么写？
2. 装好以后，它和 Ubuntu-26.04 共用同一套文件吗？为什么？

**验收标准**：第 1 题写出 `wsl --install Ubuntu-24.04`；第 2 题能说出两个发行版各有自己的 ext4.vhdx，文件互不影响，只共用同一个内核。

### 练习 2：确认你的安装

做完第 5 章 5.1 节、建好用户以后，在普通 PowerShell 里完成：

1. 用一条命令确认 Ubuntu-26.04 是 WSL 2。
2. 找到 Ubuntu-26.04 的 ext4.vhdx 路径，并查看它有多大。

**验收标准**：`wsl -l -v` 里 Ubuntu-26.04 的 `VERSION` 是 `2`；能说出 ext4.vhdx 的完整路径和大小（GB）。

卡住了看文末参考答案。

---

## 📌 一句话总结

WSL 2 在 Windows 里自动运行一台轻量虚拟机，Ubuntu 的全部文件就是其中一个 ext4.vhdx。

## 参考资料

- [Install WSL | Microsoft Learn](https://learn.microsoft.com/en-us/windows/wsl/install)（安装命令、`--web-download`、`-l -o`、`-l -v`）
- [Comparing WSL Versions | Microsoft Learn](https://learn.microsoft.com/en-us/windows/wsl/compare-versions)（WSL 2 的结构、与 VMware/VirtualBox 共存）
- [How to manage WSL disk space | Microsoft Learn](https://learn.microsoft.com/en-us/windows/wsl/disk-space)（ext4.vhdx、1 TB 上限、查找路径的命令）
- [Troubleshooting Windows Subsystem for Linux | Microsoft Learn](https://learn.microsoft.com/en-us/windows/wsl/troubleshooting)（0x80370102 等安装错误）
- [Advanced settings configuration in WSL | Microsoft Learn](https://learn.microsoft.com/en-us/windows/wsl/wsl-config)（内存、CPU、空闲关闭时间等默认值）

## 下一章

第 5 章接着安装的最后一步：给 Ubuntu 建用户、设密码，然后学 `wsl` 的常用命令，以及 Windows 和 Ubuntu 之间怎样互相访问文件。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1

1. 在 `wsl -l -o` 的 `NAME` 一列找到 `Ubuntu-24.04`，命令是：

   ```
   PS C:\Windows\system32> wsl --install Ubuntu-24.04
   ```

2. 不共用。每个发行版都有自己的 ext4.vhdx 虚拟磁盘（图 4-1），在 Ubuntu-24.04 里建的文件，Ubuntu-26.04 里看不到；两者只共用 WSL 虚拟机里的同一个 Linux 内核，所以在两个发行版里运行 `uname -r` 看到的内核版本相同。

思路：发行版名字只能从 `NAME` 一列照抄；一个发行版等于一个虚拟磁盘。

### 练习 2

```
PS C:\Users\zhang> wsl -l -v
  NAME            STATE           VERSION
* Ubuntu-26.04    Stopped         2
PS C:\Users\zhang> (Get-ChildItem -Path HKCU:\Software\Microsoft\Windows\CurrentVersion\Lxss | Where-Object { $_.GetValue("DistributionName") -eq 'Ubuntu-26.04' }).GetValue("BasePath") + "\ext4.vhdx"
C:\Users\zhang\AppData\Local\wsl\{……}\ext4.vhdx
PS C:\Users\zhang> (Get-Item "C:\Users\zhang\AppData\Local\wsl\{……}\ext4.vhdx").Length / 1GB
```

（⚠ 未实机验证。`STATE` 是 `Running` 还是 `Stopped` 取决于 Ubuntu 窗口是否开着；编号和大小每台电脑都不同。）

思路：`VERSION` 一列看 WSL 版本；ext4.vhdx 的路径记录在注册表的 `BasePath` 里，`Get-Item` 的 `Length` 是字节数，除以 `1GB` 换算成 GB。
