# 第 7 章 安装 MySql.Data

> 第二部分 驱动的安装和使用

## 这一章学什么

第 5 章用最少的步骤装上了 MySql.Data。这一章把安装讲全：

- NuGet 安装时到底做了什么：下载到哪里、项目里改了哪些文件。
- 两种装法：图形界面和「程序包管理器控制台」命令，以及升级、卸载。
- 一起装上的 13 个依赖包各是做什么的，`bin\Debug` 里多出的 dll 发布时要不要带。
- `App.config` 里多出来的「绑定重定向」是什么。
- 公司电脑上不了 nuget.org 时怎样离线安装。

## 开始之前

- 上一章你已经知道本书用 MySql.Data 26.10.0，知道怎样查项目用的是哪个驱动。
- 需要的环境：Visual Studio 2026；本章新建项目 `Ch07Demo`（控制台应用(.NET Framework)，4.8）。

## 原理

### 7.1 NuGet 安装时做了哪几件事

![安装时发生了什么](images/ch07-01-安装时发生了什么.png)

*图 7-1 NuGet 安装 MySql.Data 时做的五件事*

几个要记住的地方：

- `.nupkg` 文件是 NuGet 包，其实就是一个 zip 压缩包，里面按 .NET 版本分目录放着 dll。MySql.Data 26.10.0 的包里有 `lib\net462`、`lib\net48`、`lib\net8.0`、`lib\net10.0` 等 8 个目录，装进 .NET Framework 4.8 项目时 NuGet 选 `lib\net48` 里的那个。
- 包解压在**解决方案目录**下的 `packages` 文件夹里，不在项目文件夹里。一个解决方案里的多个项目共用它。
- 项目里记下「用了哪些包、什么版本」的是 `packages.config`。`packages` 文件夹丢了没关系，NuGet 按 `packages.config` 重新下载（叫做「还原」）。

### 7.2 两种包管理格式：packages.config 和 PackageReference

NuGet 有两种记录包的方式：

| 格式 | 包记在哪里 | 依赖包 | 用在哪里 |
|---|---|---|---|
| **packages.config**（本书用这个） | 单独的 `packages.config` 文件 | 依赖包也一个个列出来 | .NET Framework 项目的传统方式，WebForm 网站项目都用它 |
| PackageReference | 项目文件 `.csproj` 里的 `<PackageReference>` | 只列你直接装的包，依赖包自动处理 | .NET 10 项目只能用它；.NET Framework 项目也可以用 |

Visual Studio 给 .NET Framework 项目默认用哪种，在「工具 → 选项 → NuGet 包管理器 → 常规」里设置：

![包管理格式设置](images/ch07-02-包管理格式设置.png)

*图 7-2 NuGet 包管理格式的设置*

本书用 packages.config，因为你现有的 WebForm 网站用的是它，学到的东西可以直接用上。

## 功能和目的

| 做什么 | 目的 | 什么时候不该这样做 |
|---|---|---|
| 用 NuGet 装驱动 | 依赖包一起装，版本配套，换电脑能自动还原 | 没有 |
| 图形界面安装 | 看得见版本列表和依赖，适合第一次装 | 要给很多项目装同一个版本时，用命令更快 |
| 程序包管理器控制台 | 一条命令指定版本安装、升级、卸载 | 不熟悉命令时先用图形界面 |
| 离线安装 | 公司内网电脑不能上网时也能装 | 能上网就直接从 nuget.org 装 |

## 方法

本章依次做：

1. 新建 `Ch07Demo`，用图形界面安装，看项目里多了什么（7.3、7.4 节）。
2. 用程序包管理器控制台卸载、再按指定版本安装（7.5 节）。
3. 看 `bin\Debug` 里的 dll 和绑定重定向（7.6、7.7 节）。
4. 离线安装（7.8 节），旧的安装方法为什么不推荐（7.9 节）。

## 操作步骤

> ⚠ 本章的 Visual Studio 界面和 NuGet 命令输出无法在写作环境实测。包的依赖关系、`bin` 里的 dll 列表、绑定重定向是在写作环境里用 NuGet 和 .NET Framework 4.8 引用程序集实际解析、编译出来的结果。

### 7.3 用图形界面安装

**第 1 步**：新建「控制台应用(.NET Framework)」项目 `Ch07Demo`，位置 `D:\mysql-study`，框架 4.8。

**第 2 步**：右键项目 →「管理 NuGet 程序包」→「浏览」，搜索 `MySql.Data`，选中作者是 Oracle 的那个，版本选 26.10.0，点「安装」。「预览更改」点「确定」，「接受许可证」点「我接受」（同第 5 章 5.3 节）。

**第 3 步**：把第 5 章的 `Program.cs` 复制过来（namespace 改成 `Ch07Demo`），Ctrl+F5 运行：

```text
连接状态：Open
MySQL 版本：8.4.13
按回车键退出
```

**看到什么算做对**：能打印版本号。

### 7.4 看项目里多了什么

**① packages.config**。在「解决方案资源管理器」里双击它：

```xml
<?xml version="1.0" encoding="utf-8"?>
<packages>
  <package id="BouncyCastle.Cryptography" version="2.6.2" targetFramework="net48" />
  <package id="Google.Protobuf" version="3.35.0" targetFramework="net48" />
  <package id="K4os.Compression.LZ4" version="1.3.8" targetFramework="net48" />
  <package id="K4os.Compression.LZ4.Streams" version="1.3.8" targetFramework="net48" />
  <package id="K4os.Hash.xxHash" version="1.0.8" targetFramework="net48" />
  <package id="MySql.Data" version="26.10.0" targetFramework="net48" />
  <package id="System.Buffers" version="4.6.0" targetFramework="net48" />
  <package id="System.Configuration.ConfigurationManager" version="10.0.8" targetFramework="net48" />
  <package id="System.IO.Pipelines" version="5.0.2" targetFramework="net48" />
  <package id="System.Memory" version="4.6.0" targetFramework="net48" />
  <package id="System.Numerics.Vectors" version="4.6.0" targetFramework="net48" />
  <package id="System.Runtime.CompilerServices.Unsafe" version="6.1.0" targetFramework="net48" />
  <package id="System.Threading.Tasks.Extensions" version="4.5.4" targetFramework="net48" />
  <package id="ZstdSharp.Port" version="0.8.8" targetFramework="net48" />
</packages>
```

14 个包，只有 MySql.Data 是你点了安装的，另外 13 个是它的依赖。每行的 `targetFramework="net48"` 表示这个包是为 .NET Framework 4.8 装的。

**② 引用**。展开「引用」，多了 `MySql.Data`、`BouncyCastle.Cryptography`、`Google.Protobuf` 等引用。选中 `MySql.Data` 按 F4 看属性，「路径」是 `D:\mysql-study\Ch07Demo\packages\MySql.Data.26.10.0\lib\net48\MySql.Data.dll`，「复制本地」是 True（生成时复制到 `bin\Debug`）。

**③ packages 文件夹**。在文件资源管理器里打开 `D:\mysql-study\Ch07Demo`（解决方案目录），有一个 `packages` 文件夹，里面每个包一个子文件夹，例如 `MySql.Data.26.10.0`。

**④ App.config**。多了 `<runtime>` 一节，7.7 节讲。

**看到什么算做对**：四样都找到了。

13 个依赖包的作用：

| 包 | 作用 |
|---|---|
| BouncyCastle.Cryptography | 加密算法库，驱动在 SSL 连接、密码认证的一些场景里用 |
| Google.Protobuf | 一种数据格式，MySQL 的 X 协议（X DevAPI）用它。本书用的是传统协议，一般用不到 |
| K4os.Compression.LZ4、K4os.Compression.LZ4.Streams、K4os.Hash.xxHash | LZ4 压缩，驱动支持压缩传输时用 |
| ZstdSharp.Port | zstd 压缩，同上 |
| System.Configuration.ConfigurationManager | 读取配置文件 |
| System.Buffers、System.Memory、System.Numerics.Vectors、System.Runtime.CompilerServices.Unsafe、System.Threading.Tasks.Extensions、System.IO.Pipelines | 微软发布的基础库，把新版 .NET 才有的一些功能补到 .NET Framework 上，驱动内部要用 |

你的代码只直接用 MySql.Data 里的类，其余的是驱动自己用的。

### 7.5 用程序包管理器控制台安装、升级、卸载

打开「工具 → NuGet 包管理器 → 程序包管理器控制台」，窗口底部出现 `PM>` 提示符。上方「默认项目」下拉框要选 `Ch07Demo`，命令只作用于选中的项目。

常用命令：

| 命令 | 作用 |
|---|---|
| `Get-Package` | 列出当前解决方案装了哪些包和版本 |
| `Install-Package MySql.Data -Version 26.10.0` | 安装指定版本。不写 `-Version` 装最新稳定版 |
| `Update-Package MySql.Data -Version 26.10.0` | 把已装的包升级（或降级）到指定版本 |
| `Uninstall-Package MySql.Data -RemoveDependencies` | 卸载，`-RemoveDependencies` 表示连同没有别的包在用的依赖一起卸载 |

试一下：先卸载，再装回来。

```text
PM> Uninstall-Package MySql.Data -RemoveDependencies
PM> Install-Package MySql.Data -Version 26.10.0
```

安装时控制台里也会出现许可证提示，命令方式不弹窗口，而是提示「安装此程序包即表示你同意许可条款」之类的文字；最后一行是「已成功将“MySql.Data 26.10.0”安装到 Ch07Demo」。（⚠ 控制台输出未实机验证，以实际显示为准。）

**看到什么算做对**：`Get-Package` 里有 `MySql.Data 26.10.0`，程序能运行。

### 7.6 bin\Debug 里的 dll，发布时要不要带

生成项目后，`bin\Debug` 里的文件（写作环境用 .NET Framework 4.8 编译的实际结果）：

```text
BouncyCastle.Cryptography.dll
Ch07Demo.exe
Ch07Demo.exe.config
Ch07Demo.pdb
Google.Protobuf.dll
K4os.Compression.LZ4.dll
K4os.Compression.LZ4.Streams.dll
K4os.Hash.xxHash.dll
MySql.Data.dll
System.Buffers.dll
System.Configuration.ConfigurationManager.dll
System.IO.Pipelines.dll
System.Memory.dll
System.Numerics.Vectors.dll
System.Runtime.CompilerServices.Unsafe.dll
System.Threading.Tasks.Extensions.dll
ZstdSharp.dll
```

除了程序自己的 3 个文件（exe、exe.config、pdb），是 14 个 dll：MySql.Data.dll 加上 13 个依赖包各一个 dll。

**这些 dll 发布时全部要带上。** 写作环境里做过一个实验：把 `BouncyCastle.Cryptography.dll`、`Google.Protobuf.dll`、`K4os.Compression.LZ4.Streams.dll`、`ZstdSharp.dll` 分别删掉再运行本章的程序，每次都能照常连接、查出版本。这说明驱动不是一启动就加载所有依赖，而是**用到某个功能时才加载**对应的 dll。这恰恰是危险的地方：少带了 dll，测试时可能一切正常，等到某个功能第一次用到，才报 `Could not load file or assembly`（第 8 章）。所以不要挑着带，`bin` 里有什么就带什么。

### 7.7 App.config 里的绑定重定向

装完包后，`App.config`（编译后复制成 `Ch07Demo.exe.config`）里多了 `<runtime>` 一节。写作环境编译出的 `Ch07Demo.exe.config`：

```xml
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <startup>
    <supportedRuntime version="v4.0" sku=".NETFramework,Version=v4.8" />
  </startup>
  <runtime>
    <assemblyBinding xmlns="urn:schemas-microsoft-com:asm.v1">
      <dependentAssembly>
        <assemblyIdentity name="System.Buffers" publicKeyToken="cc7b13ffcd2ddd51" culture="neutral" />
        <bindingRedirect oldVersion="0.0.0.0-4.0.4.0" newVersion="4.0.4.0" />
      </dependentAssembly>
    </assemblyBinding>
    <assemblyBinding xmlns="urn:schemas-microsoft-com:asm.v1">
      <dependentAssembly>
        <assemblyIdentity name="System.Memory" publicKeyToken="cc7b13ffcd2ddd51" culture="neutral" />
        <bindingRedirect oldVersion="0.0.0.0-4.0.2.0" newVersion="4.0.2.0" />
      </dependentAssembly>
    </assemblyBinding>
    <assemblyBinding xmlns="urn:schemas-microsoft-com:asm.v1">
      <dependentAssembly>
        <assemblyIdentity name="System.Runtime.CompilerServices.Unsafe" publicKeyToken="b03f5f7f11d50a3a" culture="neutral" />
        <bindingRedirect oldVersion="0.0.0.0-6.0.1.0" newVersion="6.0.1.0" />
      </dependentAssembly>
    </assemblyBinding>
  </runtime>
</configuration>
```

NuGet 写进 `App.config` 时可能把三个 `<dependentAssembly>` 放在同一个 `<assemblyBinding>` 里，格式略有不同，意思一样。

**为什么需要它**：.NET Framework 加载 dll 时，要求版本号**完全一致**。但这些依赖包是不同的人在不同时间编译的。写作环境里读取了每个 dll 记录的引用版本，比如 `K4os.Compression.LZ4.dll` 编译时引用的是 System.Buffers **4.0.3.0**，而 `System.Memory.dll` 引用的是 System.Buffers **4.0.4.0**，项目里实际只有一个 `System.Buffers.dll`，版本是 4.0.4.0。没有重定向的话，K4os 要 4.0.3.0，.NET 找不到这个版本，就报错。

`bindingRedirect` 的意思是：**不管谁要 0.0.0.0 到 4.0.4.0 之间的哪个版本，都给它 4.0.4.0**。这里的版本是程序集版本，不是 NuGet 包的版本（System.Buffers 包是 4.6.0，里面 dll 的程序集版本是 4.0.4.0）。

**不要手工删它**。删了以后，程序可能在某个功能第一次用到 System.Memory 时报 `Could not load file or assembly 'System.Buffers, Version=4.0.3.0 ...'`。

### 7.8 没有外网的电脑怎么装

公司的开发电脑访问不了 nuget.org 时，用「本地程序包源」：

**第 1 步：在能上网的电脑上准备包。** 按 7.3 节新建一个项目装上 MySql.Data 26.10.0。然后把解决方案目录下 `packages` 文件夹里所有的 `.nupkg` 文件复制出来，放到一个文件夹里，比如 `D:\nuget-local`。在 PowerShell 里一条命令复制：

```powershell
PS D:\mysql-study\Ch07Demo> New-Item -ItemType Directory D:\nuget-local -Force
PS D:\mysql-study\Ch07Demo> Get-ChildItem packages -Recurse -Filter *.nupkg | Copy-Item -Destination D:\nuget-local
```

`D:\nuget-local` 里应该有 14 个 `.nupkg` 文件，比如 `MySql.Data.26.10.0.nupkg`。把这个文件夹拷到内网电脑上。

**第 2 步：在内网电脑上添加本地源。**

![本地程序包源](images/ch07-03-本地程序包源.png)

*图 7-3 添加本地程序包源*

**第 3 步：从本地源安装。** 「管理 NuGet 程序包」右上角的「程序包源」选「本地包」，搜索 MySql.Data 安装。或者在控制台里：

```text
PM> Install-Package MySql.Data -Version 26.10.0 -Source D:\nuget-local
```

**看到什么算做对**：安装成功，「预览更改」里同样是 14 个包。缺了哪个 `.nupkg`，安装时会提示找不到那个依赖包。

（⚠ 7.8 节的界面和命令未实机验证。）

### 7.9 旧方法：直接引用 dll、安装 MSI，为什么不推荐

很多老项目是这样装驱动的：

| 旧方法 | 做法 | 问题 |
|---|---|---|
| 直接引用 dll | 从别处复制一个 `MySql.Data.dll` 放进项目，「添加引用 → 浏览」选它 | 依赖的 13 个 dll 不会跟着来；7.6 节说过，缺了 dll 不一定马上报错，会留下隐患。也没有 `packages.config`，看不出用的是哪个版本 |
| 安装 Connector/NET 的 MSI 安装包 | 在电脑上装 MySQL Connector/NET，dll 装进 GAC（全局程序集缓存）或固定目录 | 每台开发电脑、每台服务器都要装同一个版本；服务器上的版本和开发时不一样，就会出问题（第 8 章「GAC 里有旧版」） |

遇到这样的老项目，第 31 章讲怎样改成 NuGet。新项目一律用 NuGet。

## ⚠ 常见问题

### 安装时报项目目标框架不兼容

**现象**：安装时「输出」窗口报错，大意是「无法安装程序包 MySql.Data 26.10.0。你正在尝试将此程序包安装到目标为 .NETFramework,Version=v4.5 的项目中，但该程序包不包含任何与该框架兼容的程序集引用或内容文件」（⚠ 文字未实机验证）。

**原因**：项目的目标框架太老。MySql.Data 26.10.0 最低支持 .NET Framework 4.6.2。老项目常见的 4.0、4.5、4.5.2 都不行。

**处理步骤**：

1. 右键项目 →「属性」→「应用程序」，看「目标框架」。
2. 改成 .NET Framework 4.8（列表里没有的话，要先安装 .NET Framework 4.8 开发者工具包）。改完 Visual Studio 会提示重新加载项目。
3. 老项目改目标框架前，先在测试环境里确认别的引用也支持 4.8，并确认服务器上装了 .NET Framework 4.8（Windows Server 2019 及以后自带）。
4. 实在不能改框架，只能装支持老框架的旧版驱动，在 NuGet 的版本列表里往下找，并看第 8 章关于旧版本的注意事项。

**怎样算处理好**：安装成功。

**怎样预防**：新项目一律选 .NET Framework 4.8。

### 公司网络连不上 nuget.org

**现象**：「浏览」页一直转圈，或者提示「无法加载源 https://api.nuget.org/v3/index.json 的服务索引」。

**原因**：公司网络限制了外网访问，或者要通过代理服务器上网。

**处理步骤**：

1. 问网络管理员公司有没有内部的 NuGet 服务器（有的公司自建了），有的话按 7.8 节第 2 步把它加为程序包源。
2. 需要走代理的话，请管理员帮你配置 NuGet 的代理设置。
3. 都不行，用 7.8 节的本地程序包源。

**怎样算处理好**：能搜到 MySql.Data 并安装。

**怎样预防**：把本地包源文件夹 `D:\nuget-local` 放到共享盘，同事都用它，大家的版本就一致了。

### 换一台电脑打开项目，引用上全是黄色感叹号

**现象**：从代码库取下项目，或者从同事那里拷来，「引用」下的 MySql.Data 等都有黄色感叹号，生成报 CS0246。

**原因**：`packages` 文件夹没有一起拷过来（它一般不放进代码库），dll 找不到。

**处理步骤**：

1. 右键解决方案 →「还原 NuGet 包」。NuGet 按 `packages.config` 把包下载回来。
2. 没有外网时，从本地包源还原（先按 7.8 节添加本地源）。
3. 还原后重新生成。

**怎样算处理好**：感叹号消失，能生成、能运行。

**怎样预防**：代码库里保存 `packages.config`，不保存 `packages` 文件夹；在「工具 → 选项 → NuGet 包管理器 → 常规」里勾上自动还原（图 7-2 的第 3 项）。

## 🎯 动手练习

**练习 1**：用程序包管理器控制台，把 `Ch07Demo` 里的 MySql.Data 降级到 9.7.0，运行 6.7 节那种打印版本的代码确认，再升回 26.10.0。

验收标准：降级后程序打印 `程序集版本：9.7.0.0`；升回后打印 `26.10.0.0`；`packages.config` 里的版本跟着变。

**练习 2**：在 `packages` 文件夹里找到 `MySql.Data.26.10.0.nupkg`，复制一份改名为 `.zip`，用资源管理器打开，找出里面有几个 `lib\` 子目录，你的项目用的是哪一个。

验收标准：说出子目录个数，以及 .NET Framework 4.8 项目用的是哪个。

卡住了看文末参考答案。

## 📌 一句话总结

NuGet 装一个 MySql.Data 会带进 13 个依赖；bin 里的 dll 全部要发布，绑定重定向不要删。

## 和 SqlClient 的对照

| 项 | SQL Server | MySQL | 要注意什么 |
|---|---|---|---|
| 装驱动 | 不用装（`System.Data.SqlClient` 是自带的） | NuGet 装 MySql.Data | 多了 packages.config、packages 文件夹、依赖 dll |
| 发布 | bin 里只有自己的 dll | bin 里多 14 个 dll | 全部带上 |
| 配置文件 | 一般不需要绑定重定向 | 需要几条绑定重定向 | 不要删 |
| 换电脑 | 打开就能编译 | 要还原 NuGet 包 | 开自动还原 |

## 下一章

下一章讲用 MySql.Data 时的注意事项：怎样升级老项目里的旧版本、`Could not load file or assembly` 怎么查。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

**练习 1**

```text
PM> Update-Package MySql.Data -Version 9.7.0
PM> Update-Package MySql.Data -Version 26.10.0
```

写作环境里把版本换成 9.7.0 运行 6.7 节的程序，实测输出：

```text
命名空间：MySql.Data.MySqlClient
程序集名：MySql.Data
程序集版本：9.7.0.0
```

思路：`Update-Package` 既能升级也能降级，`-Version` 指定目标版本。降级时 NuGet 也会按 9.7.0 的要求调整依赖包的版本，`packages.config` 里的依赖版本可能跟着变。

**练习 2**

`lib\` 下有 8 个子目录：`net10.0`、`net11.0`、`net462`、`net48`、`net8.0`、`net9.0`、`netstandard2.0`、`netstandard2.1`。.NET Framework 4.8 项目用 `lib\net48\MySql.Data.dll`。NuGet 会选和项目框架最接近、又不高于它的那个目录。
