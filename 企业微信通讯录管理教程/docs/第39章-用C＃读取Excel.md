# 第 39 章 用 C# 读取 Excel

## 这一章解决什么问题

人事部门给你的员工名单，十有八九是一个 Excel 文件。第 40、41 章要按这个文件新增、修改、禁用成员，第一步是**把 Excel 里的每一行读进 C#**。这一章不调企业微信的接口，只讲怎样用 ClosedXML 打开 `.xlsx` 文件、逐行逐列取值，以及手机号这种「看着是数字」的格子读出来到底是什么。

## 开始之前

- 第 32–38 章你学完了标签，最后一章（[第 38 章](第38章-给成员去掉标签.md)）是给成员去掉标签。从本章开始进入第五部分「批量处理」：先把人事给的文件读进来，再批量写进企业微信。
- 本章不调企业微信接口，所以不用任何 Secret，也不需要 access_token 和模拟接口，只要一个 Excel 文件。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。电脑上**不需要装 Excel** 也能读（39.2）。
- 本章预计用时：50 分钟。

本章的新概念有两个：**NuGet 包**（NuGet package，别人写好的类库，用一条命令加进项目），**单元格的值类型**（同样显示成一串数字，可能存的是数字，也可能是文本）。

---

## 39.1 这个功能是做什么的

**白话定义**：ClosedXML 是一个读写 Excel 文件（`.xlsx`）的开源 .NET 类库（MIT 许可）。你给它文件路径，它把文件变成「工作簿 → 工作表 → 行 → 单元格」这样一层层的对象，你按行号、列号取值。

**用在什么场景**：

| 场景 | 说明 |
|---|---|
| 人事给了一份员工名单，要批量导入企业微信 | 第 40 章：读出每一行，账号存在就修改，不存在就新增 |
| 以人事名单为准，清理企业微信里多出来的人 | 第 41 章：表格里没有的人禁用 |
| 导入前先检查表格有没有填错 | 本章练习：标题行对不对、手机号是不是 11 位 |

**什么时候不该用它**：

| 情况 | 应该用什么 |
|---|---|
| 文件是老的 `.xls`（Excel 97–2003 格式） | ClosedXML 不支持，实测报 `Extension 'xls' is not supported`。在 Excel 里「另存为」`.xlsx` 再读 |
| 文件其实是 CSV（用逗号分隔的文本，只是用 Excel 打开过） | 不用 ClosedXML，`File.ReadAllLines` 按逗号拆就行。CSV 改名成 `.xlsx` 交给 ClosedXML，实测报 `File contains corrupted data.` |
| 几万行以上、只想顺序读一遍 | ClosedXML 把整个文件读进内存。2000 人的名单完全没问题；特别大的文件要找流式读取的库，本教程不涉及 |
| 数据本来就在人事系统的 SQL Server 里 | 直接查数据库，不用先导出成 Excel 再读回来 |

## 39.2 原理：.xlsx 文件里装的是什么

`.xlsx` 不是一个「二进制的 Excel 格式」，而是一个 **zip 压缩包**，里面是一批 XML 文件：每个工作表一个 XML，单元格的值、格式都写在里面。这种格式的名字是 Office Open XML。

所以读 `.xlsx` **不需要电脑上装 Excel**，也不需要任何驱动：ClosedXML 解压、解析 XML，把内容变成 C# 对象。服务器上、没装 Office 的电脑上都能运行。这一点和 39.8 讲的 OleDb 老做法完全不同。

读一个文件的步骤，和代码一一对应：

![员工.xlsx 在 ClosedXML 里怎样一层层取到](images/ch39-01-工作簿工作表行单元格.png)

```mermaid
graph TB
    A["new XLWorkbook(路径)<br/>打开文件"] --> B["Worksheet(1)<br/>第一个工作表"]
    B --> C["RowsUsed()<br/>有内容的行"]
    C --> D["Skip(1)<br/>跳过标题行"]
    D --> E["row.Cell(列号).GetString()<br/>逐列取值"]
    E --> F["using 结束<br/>关闭文件"]
```

| ClosedXML | 说明 | 实测 |
|---|---|---|
| `new XLWorkbook(path)` | 打开文件，得到工作簿（workbook）。实现了 `IDisposable`，要用 `using` | ✅ |
| `workbook.Worksheet(1)` | 按位置取工作表，**从 1 开始**。写 0 报 `There isn't a worksheet associated with that position.` | ✅ |
| `workbook.Worksheet("Sheet1")` | 按名称取工作表。名称不对报 `There isn't a worksheet named '…'.` | ✅ |
| `sheet.RowsUsed()` | 有内容的行。中间的空行、只设了格式没有内容的行都不返回 | ✅ |
| `row.RowNumber()` | 这一行在 Excel 里的行号，报错时告诉用户「第几行」要用它 | ✅ |
| `row.Cell(3)` 或 `row.Cell("C")` | 这一行的第 3 列，**列号从 1 开始**，也可以写列字母 | ✅ |
| `cell.GetString()` | 单元格的值转成字符串。数字、文本、空格子都能用 | ✅ |
| `cell.DataType` | 值的类型：`Number`、`Text`、`Blank`、`Boolean`、`DateTime` 等 | ✅ |

和 SQL Server 里的 `SqlDataReader` 相比：那边列号从 0 开始，这边从 1 开始，和 Excel 界面上看到的行号、列号一致。

## 39.3 安装 ClosedXML

ClosedXML 不在 .NET 自带的类库里，要从 NuGet（微软的 .NET 类库仓库，相当于 .NET 的「应用商店」）安装。本教程固定用 **0.105.1** 版：本章表格里的结果都是用这个版本实测的，换别的版本，个别方法的名字和行为可能不同。安装要从 nuget.org 下载，电脑要能上网。

### 建项目

```
PS D:\wecom-study> dotnet new console -n Ch39Demo
```

VS 2026 里的建法见 [第 13 章 13.5 节](第13章-读取全部成员的账号.md#135-第-1-步先看看返回了什么)。⚠️ VS 界面操作未实机验证。建好后先 `cd Ch39Demo` 进入项目文件夹，下面的 `dotnet add package` 和 `dotnet run` 都在这里运行。

### 方法一：VS 里的「管理 NuGet 程序包」

1. 在「解决方案资源管理器」里右键项目 `Ch39Demo`，选「管理 NuGet 程序包」。
2. 点「浏览」，搜索 `ClosedXML`。
3. 选中 ClosedXML，右边的「版本」下拉框选 `0.105.1`，点「安装」。
4. 弹出「预览更改」和许可证窗口时点「确定」「我接受」。

⚠️ 以上 VS 界面操作未实机验证（沙箱里没有 VS），菜单名称以你的 VS 为准。

### 方法二：命令行

```
PS D:\wecom-study\Ch39Demo> dotnet add package ClosedXML --version 0.105.1
```

实测输出的最后几行：

```
info : PackageReference for package 'ClosedXML' version '0.105.1' added to file '…/Ch39Demo.csproj'.
info : Writing assets file to disk. Path: …/obj/project.assets.json
log  : Restored …/Ch39Demo.csproj (in 912 ms).
```

两种方法的效果一样：`Ch39Demo.csproj` 里多了一行 `<PackageReference Include="ClosedXML" Version="0.105.1" />`，看到这一行就算装好了。ClosedXML 依赖的 DocumentFormat.OpenXml 等几个包会自动一起装上，不用你管。装好以后，代码第一行写 `using ClosedXML.Excel;` 才能用 `XLWorkbook` 这些类，本章的代码都已经写好了这一行。

### 让 VS 运行时找得到 员工.xlsx

程序里写的是相对路径 `"员工.xlsx"`，相对的是**当前目录**：

| 怎么运行 | 当前目录 |
|---|---|
| 在项目文件夹里 `dotnet run` | 项目文件夹 `D:\wecom-study\Ch39Demo` |
| VS 里按 `Ctrl+F5` | 输出文件夹 `D:\wecom-study\Ch39Demo\bin\Debug\net10.0`（⚠️ 未实机验证） |

为了两种都能找到，把 `员工.xlsx` 放进项目文件夹（39.4 节准备这个文件），再让编译时把它复制到输出文件夹。VS 里的做法：在「解决方案资源管理器」里选中 `员工.xlsx`，「属性」窗口里「复制到输出目录」选「如果较新则复制」（⚠️ 未实机验证）。这一步要等文件放进项目文件夹以后才能选中它。效果等于在 `.csproj` 里加下面第二个 `ItemGroup`，也可以直接改 `.csproj`：VS 里双击项目名 `Ch39Demo` 打开它（⚠️ 未实机验证），或者用记事本打开 `D:\wecom-study\Ch39Demo\Ch39Demo.csproj`。第一个 `ItemGroup` 是装包时自动加的，你只需要补第二个。完整的 `Ch39Demo.csproj`：

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="ClosedXML" Version="0.105.1" />
  </ItemGroup>

  <ItemGroup>
    <!-- 编译时把项目文件夹里的 员工.xlsx 复制到 bin\Debug\net10.0，在 VS 里按 Ctrl+F5 运行时才找得到 -->
    <None Update="员工.xlsx" CopyToOutputDirectory="PreserveNewest" />
  </ItemGroup>

</Project>
```

`None Update` 只修改已有文件的属性，文件不在时也不会报错。

## 39.4 准备示例文件 员工.xlsx

在 Excel 里新建一个工作簿，在第一个工作表 `Sheet1` 里照下表输入，保存到项目文件夹 `D:\wecom-study\Ch39Demo`（和 `Ch39Demo.csproj` 在同一个文件夹，不是 `bin` 里），文件名 `员工.xlsx`。也可以直接把本教程的 `code/ch39/员工.xlsx` 复制到这个文件夹。

| 行 | A 员工ID | B 姓名 | C 手机号 | D 部门名称 |
|---|---|---|---|---|
| 1 | 员工ID | 姓名 | 手机号 | 部门名称 |
| 2 | zhangsan | 张三 | 13800000001 | 示例科技有限公司/销售部 |
| 3 | lisi | 李四 | 13900000002 | 示例科技有限公司/销售部 |
| 4 | wangwu | 王五 | **'**13800000003 | 华东区 |
| 5 | zhaoliu | 赵六 | 13800000004 | 华东区/销售部 |
| 6 | sunqi | 孙七 | （不填） | 示例科技有限公司 |
| 7 | zhouba | 周八 | 13900000006 | 华东区/销售部 |

输入时注意三点：

- 手机号**直接敲数字**，这是大多数人的习惯，Excel 会把它存成**数字**。
- 王五的手机号**先敲一个英文单引号 `'` 再敲数字**，Excel 会把它存成**文本**，单引号本身不会存进去。（先把这一格的「设置单元格格式」改成「文本」再输入，效果一样。）
- 孙七的手机号空着。

保存时注意：「另存为」对话框的「保存类型」选「Excel 工作簿(*.xlsx)」，不要选「Excel 97-2003 工作簿(*.xls)」或「CSV」，这两种 ClosedXML 读不了（39.1 节）；第 1 行的标题照表里的文字输入，练习 1 会逐字核对。保存后**关掉 Excel**，否则程序打不开这个文件（39.7 节）。⚠️ 以上 Excel 界面名称按常见版本写，未实机验证。

李四的手机号和示例企业里的不同、周八是企业里还没有的人，这是给第 40 章准备的（李四换了手机号、周八是新员工），照表输入即可。

这样一个文件里就有数字、文本、空三种手机号，39.6 节逐个看它们读出来是什么。「部门名称」为什么写成 `示例科技有限公司/销售部` 这样，第 40 章再讲，本章只当普通文字读。

这四列是第 40、41 章固定用的格式：员工ID 就是企业微信的账号（userid），部门名称是部门的完整路径。

## 39.5 第 1 步：逐行读出四列

`Program.cs` 整个替换成：

```csharp
// Ch39Demo\Program.cs（第 1 步：逐行读出员工.xlsx 的四列）
using ClosedXML.Excel;

string path = "员工.xlsx";   // 相对路径：dotnet run 时是项目文件夹，VS 里 Ctrl+F5 时是 bin\Debug\net10.0
Console.WriteLine($"读取 {Path.GetFullPath(path)}");

// ① 打开文件。XLWorkbook 用完要释放，using 保证程序结束前关掉文件
using var workbook = new XLWorkbook(path);

// ② 第一个工作表。编号从 1 开始，不是 0
var sheet = workbook.Worksheet(1);
Console.WriteLine($"工作表：{sheet.Name}");

// ③ RowsUsed() 只返回有内容的行；Skip(1) 跳过第一行标题
foreach (var row in sheet.RowsUsed().Skip(1))
{
    // ④ 按列号取值，列号也从 1 开始。GetString() 不管单元格是数字、文本还是空，都返回字符串
    string userId = row.Cell(1).GetString();
    string name = row.Cell(2).GetString();
    string mobile = row.Cell(3).GetString();
    string deptPath = row.Cell(4).GetString();
    Console.WriteLine($"第 {row.RowNumber()} 行：{userId} | {name} | {mobile} | {deptPath}");
}
```

### 运行

```
PS D:\wecom-study\Ch39Demo> dotnet run
```

### 运行结果（实测）

```
读取 /tmp/wecomrun.l55R/员工.xlsx
工作表：Sheet1
第 2 行：zhangsan | 张三 | 13800000001 | 示例科技有限公司/销售部
第 3 行：lisi | 李四 | 13900000002 | 示例科技有限公司/销售部
第 4 行：wangwu | 王五 | 13800000003 | 华东区
第 5 行：zhaoliu | 赵六 | 13800000004 | 华东区/销售部
第 6 行：sunqi | 孙七 |  | 示例科技有限公司
第 7 行：zhouba | 周八 | 13900000006 | 华东区/销售部
```

沙箱是 Linux，所以第一行的路径是 `/tmp/…`。在 Windows 上会显示 `D:\wecom-study\Ch39Demo\员工.xlsx`。

### 拆解

| 代码 | 作用 |
|---|---|
| `using var workbook = new XLWorkbook(path);` | 打开文件。`using var` 让 `workbook` 在程序结束时自动 `Dispose()`，释放它占用的文件和内存，相当于 ADO.NET 里用完连接要 `Close()` |
| `workbook.Worksheet(1)` | 第一个工作表。不管它叫 `Sheet1` 还是「员工名单」，按位置取都不受改名影响 |
| `sheet.RowsUsed()` | 只返回有内容的行。表格下面没用到的几万行不会被循环到 |
| `.Skip(1)` | LINQ 的 `Skip`，跳过第一个元素，也就是标题行 |
| `row.Cell(1).GetString()` | 第 1 列的值，转成字符串 |
| `row.RowNumber()` | Excel 里的行号。第 40 章逐行输出结果时，用它告诉用户是哪一行出了问题 |
| `孙七 \|  \|` | 空格子 `GetString()` 返回空字符串 `""`，不是 `null`，也不抛异常 |

## 39.6 第 2 步：手机号存成数字时，读出来是什么

第 1 步里，张三的手机号（数字）、王五的（文本）读出来一模一样。看起来没区别，那为什么还要专门讲？因为除了 `GetString()`，还有别的取值办法，用错一个就出错。这一步把手机号这一列每个格子的「底细」打印出来。

`Program.cs` 整个替换成：

```csharp
// Ch39Demo\Program.cs（第 2 步：看清手机号这一列每个单元格里存的是什么）
using ClosedXML.Excel;

using var workbook = new XLWorkbook("员工.xlsx");
var sheet = workbook.Worksheet(1);

foreach (var row in sheet.RowsUsed().Skip(1))
{
    var cell = row.Cell(3);   // 第 3 列：手机号

    // DataType：单元格里存的值是什么类型（Number 数字、Text 文本、Blank 空……）
    // Value：原始值；GetString()：转成字符串；GetFormattedString()：按单元格格式显示的样子，和 Excel 里看到的一样
    Console.WriteLine($"第 {row.RowNumber()} 行 {row.Cell(2).GetString()}：DataType={cell.DataType}，"
        + $"Value={cell.Value}，GetString()=\"{cell.GetString()}\"，GetFormattedString()=\"{cell.GetFormattedString()}\"");
}

// 数字单元格里存的是 double，不是字符串
var first = sheet.Cell(2, 3);
if (first.DataType == XLDataType.Number)
    Console.WriteLine($"C2 的数字值：{first.GetDouble()}，转成 long：{(long)first.GetDouble()}");
```

### 运行结果（实测）

```
第 2 行 张三：DataType=Number，Value=13800000001，GetString()="13800000001"，GetFormattedString()="13800000001"
第 3 行 李四：DataType=Number，Value=13900000002，GetString()="13900000002"，GetFormattedString()="13900000002"
第 4 行 王五：DataType=Text，Value=13800000003，GetString()="13800000003"，GetFormattedString()="13800000003"
第 5 行 赵六：DataType=Number，Value=13800000004，GetString()="13800000004"，GetFormattedString()="13800000004"
第 6 行 孙七：DataType=Blank，Value=，GetString()=""，GetFormattedString()=""
第 7 行 周八：DataType=Number，Value=13900000006，GetString()="13900000006"，GetFormattedString()="13900000006"
C2 的数字值：13800000001，转成 long：13800000001
```

### 三种存法，几种取法

![手机号这一格，Excel 里看着一样，读出来不一样](images/ch39-02-手机号的三种存法.png)

| 取值办法 | 数字（张三） | 文本（王五） | 空（孙七） |
|---|---|---|---|
| `GetString()` | `"13800000001"` | `"13800000003"` | `""` |
| `GetValue<string>()` | `"13800000001"` | `"13800000003"` | `""` |
| `GetDouble()` | `13800000001` | `InvalidCastException` | `InvalidCastException` |
| `Value.GetText()` | `InvalidCastException` | `"13800000003"` | `InvalidCastException` |
| `GetValue<long>()` | `13800000001` | `13800000003` | `InvalidCastException: Cannot convert Sheet1!C6's value to System.Int64` |

表里每一格都是用 ClosedXML 0.105.1 实测的。结论：**读账号、姓名、手机号、部门，一律用 `GetString()`**。它对三种存法都不报错，空格子给 `""`，后面用 `== ""` 判断就行。

### 单元格格式会不会影响读出来的值

数字单元格还有一个「格式」（Excel 里右键「设置单元格格式」）。把同一个数字 13800000001 设成不同格式，实测：

| 单元格格式 | `GetString()` | `GetFormattedString()`（和 Excel 里显示的一样） |
|---|---|---|
| 常规 | `13800000001` | `13800000001` |
| 数值，2 位小数（`0.00`） | `13800000001` | `13800000001.00` |
| 千位分隔（`#,##0`） | `13800000001` | `13,800,000,001` |
| 科学记数（`0.00E+00`） | `13800000001` | `1.38E+10` |
| 自定义 `000-0000-0000` | `13800000001` | `138-0000-0001` |

`GetString()` 不看格式，总是给数字本身；`GetFormattedString()` 按格式显示，Excel 里看到 `138-0000-0001`，读出来就是带横线的。所以手机号**不要用 `GetFormattedString()`**，否则格式一变，传给企业微信的手机号就变了。

### 超过 15 位的数字：身份证号、长工号

数字单元格里存的是 `double`。Excel 的数字只保留 15 位有效数字（微软官方的 [Excel 规范与限制](https://support.microsoft.com/zh-cn/office/excel-%E8%A7%84%E8%8C%83%E5%92%8C%E9%99%90%E5%88%B6-1672b34d-7043-467e-8e27-269d656771c3) 里写的「数字精度 15 位」，内容已转述）。把 18 位的身份证号 110101199001011234 当数字存进单元格，实测读出来：

| 取法 | 结果 |
|---|---|
| `GetString()` | `1.1010119900101123E+17` |
| `GetFormattedString()` | `1.10101199001011E+17` |
| `(long)GetDouble()` | `110101199001011232`，最后一位已经不对 |

在 Excel 里直接敲 18 位数字，Excel 存的时候就把第 16 位以后变成 0 了，程序怎么读都找不回来（⚠️ Excel 里的表现未实机验证，按微软的规范说明）。手机号 11 位不受影响；**员工编号、身份证号这类长编号，一定让人事在 Excel 里存成文本**。

## 39.7 第 3 步：文件被 Excel 打开着

最常见的情况：人事把文件发给你，你双击打开看了一眼，没关，就去运行程序。Windows 上 Excel 打开一个文件时会锁住它，别的程序再打开就会失败。

### 不处理时是什么样子

沙箱是 Linux，没有 Excel。这里在第 1 步的 `new XLWorkbook` 前面加一行，用 `FileShare.None`（不允许别人同时打开）先占住文件，模拟 Excel 的锁：

```csharp
using var excel = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
```

运行结果（实测，堆栈节选）：

```
读取 /tmp/wecomrun.s3dP/员工.xlsx
Unhandled exception. System.IO.IOException: The process cannot access the file '/tmp/wecomrun.s3dP/员工.xlsx' because it is being used by another process.
   at Microsoft.Win32.SafeHandles.SafeFileHandle.Init(String path, FileMode mode, FileAccess access, FileShare share, FileOptions options, Int64 preallocationSize, Int64& fileLength, UnixFileMode& filePermissions)
   ……
   at System.IO.File.Open(String path, FileMode mode, FileAccess access, FileShare share)
   at DocumentFormat.OpenXml.Features.FilePackageFeature.CreateStream(String path, PackageOpenMode openMode)
   ……
   at DocumentFormat.OpenXml.Packaging.SpreadsheetDocument.Open(String path, Boolean isEditable)
```

异常类型是 `System.IO.IOException`，消息是 `The process cannot access the file '…' because it is being used by another process.`（文件正被另一个进程使用）。从堆栈能看出，ClosedXML 是通过 DocumentFormat.OpenXml 调 `File.Open` 打开文件的，失败的就是这一步。

⚠️ 在 Windows 上真的用 Excel 打开文件再运行，是否报同样的异常和消息，未实机验证。这是 ClosedXML 用户经常遇到的问题，按 .NET 的文件共享规则，Excel 占着文件写权限时，以只读方式打开也会失败。中文 Windows 上 .NET 的异常消息一般也是英文。

### 处理：接住异常，给一句人话

`Program.cs` 整个替换成：

```csharp
// Ch39Demo\Program.cs（第 3 步：文件找不到、文件被 Excel 占用时给出看得懂的提示）
using ClosedXML.Excel;

string path = "员工.xlsx";

try
{
    using var workbook = new XLWorkbook(path);
    var sheet = workbook.Worksheet(1);
    Console.WriteLine($"打开成功，共 {sheet.RowsUsed().Count() - 1} 行数据（不含标题行）");
}
// FileNotFoundException 是 IOException 的子类，要写在前面，否则会被下面的 catch 先接住
catch (FileNotFoundException)
{
    Console.WriteLine($"找不到文件：{Path.GetFullPath(path)}");
}
// 文件正被 Excel 打开时，Windows 不让别的程序再打开它（文件被锁定）
catch (IOException ex)
{
    Console.WriteLine("打不开文件，可能正在 Excel 里打开着。关掉 Excel 再运行一次。");
    Console.WriteLine($"原始错误：{ex.Message}");
}
```

三种情况的运行结果（实测）：

| 情况 | 输出 |
|---|---|
| 正常 | `打开成功，共 6 行数据（不含标题行）` |
| 文件被占用（加上面那行模拟） | `打不开文件，可能正在 Excel 里打开着。关掉 Excel 再运行一次。`<br/>`原始错误：The process cannot access the file '/tmp/wecomrun.XsFR/员工.xlsx' because it is being used by another process.` |
| 文件名写成 `员工2.xlsx` | `找不到文件：/tmp/wecomrun.4cfP/员工2.xlsx` |

### 拆解

| 代码 | 作用 |
|---|---|
| `catch (FileNotFoundException)` | 文件不存在。它是 `IOException` 的子类，**必须写在 `catch (IOException)` 前面**。顺序反了，C# 编译器会报错，因为后面那个 catch 永远到不了 |
| `catch (IOException ex)` | 其他读写文件的错误，最常见的就是被占用 |
| `try` 里的 `using var workbook` | `using var` 写在 `try` 的大括号里，离开这对大括号时就释放文件，不用等到程序结束 |
| `ex.Message` | 原始消息照样打出来，万一是别的原因（比如没有权限），也有据可查 |

网上常见的另一种办法是自己用 `new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)` 打开，再把流传给 `new XLWorkbook(流)`，据说 Excel 开着也能读。在沙箱里用 `FileShare.None` 模拟时这样做照样报同一个 `IOException`（实测）；在 Windows 上对真正的 Excel 有没有用，⚠️ 未实机验证。本教程的建议很简单：**关掉 Excel 再运行**，读到的一定是保存过的最新内容。

另外，Excel 打开 `员工.xlsx` 时，同一个文件夹里会出现一个隐藏的 `~$员工.xlsx`。它是 Excel 用来记录「谁打开了这个文件」的临时文件，不是 `.xlsx` 文件，不要去读它。

## 39.8 和 ADO.NET OleDb 读 Excel 的老做法对照

做 WebForm 的时候，你可能用过 OleDb 把 Excel 当数据库查：

```csharp
// 老做法示意，本教程不用（需要 Windows + Access 数据库引擎，沙箱里无法运行）
var conn = new OleDbConnection(
    @"Provider=Microsoft.ACE.OLEDB.12.0;Data Source=D:\员工.xlsx;Extended Properties=""Excel 12.0 Xml;HDR=YES;IMEX=1""");
var table = new DataTable();
new OleDbDataAdapter("SELECT * FROM [Sheet1$]", conn).Fill(table);
foreach (DataRow r in table.Rows)
    Console.WriteLine($"{r["员工ID"]} {r["姓名"]} {r["手机号"]}");
```

⚠️ 这段代码未实测：它需要 Windows 和 Access 数据库引擎（ACE OLEDB 驱动），沙箱里都没有。

| 对比项 | OleDb（老做法） | ClosedXML（本教程） |
|---|---|---|
| 需要装什么 | 电脑上装 Microsoft Access Database Engine；.NET 10 里还要装 System.Data.OleDb 包 | 只装 ClosedXML 这个 NuGet 包 |
| 能在哪运行 | 只能 Windows。System.Data.OleDb 包只支持 Windows | Windows、Linux、macOS 都行（本章在 Linux 实测） |
| 32/64 位 | 驱动的位数要和程序一致，否则报「未在本地计算机上注册 Microsoft.ACE.OLEDB.12.0 提供程序」 | 没有这个问题 |
| 怎么取数据 | 写 SQL：`SELECT * FROM [Sheet1$]`，得到 `DataTable` | 对象一层层取：工作表 → 行 → 单元格 |
| 第一行是标题 | 连接字符串里 `HDR=YES`，标题变成列名，`r["姓名"]` | 自己 `Skip(1)`，按列号 `Cell(2)` 取 |
| 列的类型 | 驱动看前几行**猜**这一列是数字还是文本。同一列数字、文本混着时，有的格子读成 `DBNull`，要加 `IMEX=1` 缓解 | 每个格子有自己的 `DataType`，`GetString()` 都能读 |
| 手机号存成数字 | 可能读成 `1.38E+10` 或 `13800000001.0` 一类，取决于驱动猜的类型 | `GetString()` 给 `"13800000001"`（39.6 实测） |

OleDb 那几行「已知问题」（猜类型、`DBNull`、位数）是这种做法常见的毛病，本教程没有条件实测，⚠️ 未实测，列出来方便你对照以前的经验。

对照着记：

| OleDb | ClosedXML |
|---|---|
| `OleDbConnection` + 连接字符串 | `new XLWorkbook(path)` |
| `[Sheet1$]` | `workbook.Worksheet("Sheet1")` 或 `Worksheet(1)` |
| `DataTable.Rows` | `sheet.RowsUsed()` |
| `HDR=YES` | `.Skip(1)` |
| `row["手机号"].ToString()` | `row.Cell(3).GetString()` |
| `conn.Close()` | `using` 自动释放 |

## 39.9 改坏一处试试

### 改坏 1：工作表编号写成 0

C# 的习惯是从 0 开始数。把 `Worksheet(1)` 改成 `Worksheet(0)`，运行结果（实测）：

```
读取 /tmp/wecomrun.xK7q/员工.xlsx
Unhandled exception. System.ArgumentException: There isn't a worksheet associated with that position.
   at ClosedXML.Excel.XLWorksheets.Worksheet(Int32 position)
   at ClosedXML.Excel.XLWorkbook.Worksheet(Int32 position)
```

ClosedXML 的工作表、行、列编号都和 Excel 界面一致，从 1 开始。`Cell(0)` 同样会出错。

### 改坏 2：忘了跳过标题行

把 `sheet.RowsUsed().Skip(1)` 改成 `sheet.RowsUsed()`，运行结果（实测）：

```
读取 /tmp/wecomrun.aJW4/员工.xlsx
工作表：Sheet1
第 1 行：员工ID | 姓名 | 手机号 | 部门名称
第 2 行：zhangsan | 张三 | 13800000001 | 示例科技有限公司/销售部
……（后面 5 行和第 1 步一样）
```

不报错，标题行被当成了一个人：账号「员工ID」、姓名「姓名」。到了第 40 章，程序会真的去企业微信里新增一个叫「姓名」的成员（账号里有中文，实际会被 40003 拒绝，但你会白白多一行失败）。

### 改坏 3：用 Value.GetText() 取手机号

有人觉得「要的是文本，就用 GetText」。把 `row.Cell(3).GetString()` 改成 `row.Cell(3).Value.GetText()`，运行结果（实测）：

```
读取 /tmp/wecomrun.dU11/员工.xlsx
工作表：Sheet1
Unhandled exception. System.InvalidCastException: Specified cast is not valid.
   at ClosedXML.Excel.XLCellValue.GetText()
```

第一个数据行张三的手机号是数字单元格，`GetText()` 只认文本单元格，直接抛异常（39.6 的表）。改回 `GetString()`。

## 39.10 出错了怎么办

| 异常 | 消息（开头部分） | 原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| `FileNotFoundException` | `Could not find file '…'` | 路径不对；VS 里运行时当前目录是 `bin\Debug\net10.0` | 用 `Path.GetFullPath` 打印出完整路径核对；按 39.3 设置复制到输出目录 | ✅ |
| `IOException` | `The process cannot access the file '…' because it is being used by another process.` | 文件被别的程序占用，通常是 Excel 开着 | 关掉 Excel 再运行（39.7） | ✅ 模拟占用；⚠️ Windows + Excel 未实机验证 |
| `ArgumentException` | `Extension 'xls' is not supported. Supported extensions are '.xlsx', '.xlsm', '.xltx' and '.xltm'.` | 文件是 `.xls` 老格式 | 在 Excel 里另存为 `.xlsx` | ✅（把 `.xlsx` 改名成 `.xls` 测的） |
| `FileFormatException` | `File contains corrupted data.` | 文件不是真正的 `.xlsx`，比如 CSV 改了扩展名 | 用 Excel 打开后另存为 `.xlsx`；CSV 就按文本读 | ✅ |
| `ArgumentException` | `There isn't a worksheet associated with that position.` | `Worksheet(0)`，或者编号超过了工作表个数 | 编号从 1 开始 | ✅ |
| `ArgumentException` | `There isn't a worksheet named '员工'.` | 按名称取，名称不对 | 核对 Excel 底部的工作表标签；或者改用 `Worksheet(1)` | ✅ |
| `InvalidCastException` | `Specified cast is not valid.` | 用 `GetDouble()`、`Value.GetText()` 取了类型不对的格子 | 一律用 `GetString()`（39.6） | ✅ |

本章的异常都是 ClosedXML 0.105.1 在 .NET 10 上实测的，消息原文是英文。

---

## 🧱 类比

| Excel / ClosedXML | SQL Server |
|---|---|
| 工作簿（`.xlsx` 文件） | 一个数据库 |
| 工作表 `Sheet1` | 一张表 |
| 第 1 行标题 | 列名 |
| 每一行数据 | 一条记录 |
| `RowsUsed().Skip(1)` | `SELECT * FROM Sheet1`（不含列名那一行） |
| 单元格的 `DataType` | 每个格子**各自**有类型。SQL Server 是整列一个类型，`Mobile varchar(20)` 里不会混进一个 `float` |
| 手机号存成数字 | 像把手机号存进 `float` 列：前导 0 没了，位数一长就丢精度 |

最后一行是最要紧的区别。数据库里列类型是设计表时定死的；Excel 里谁输入、怎么输入，决定了这一格是什么类型。所以读 Excel 的程序不能假设类型，`GetString()` 是最稳的取法。

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 在 VS 里运行报找不到文件，`dotnet run` 却正常 | VS 运行时当前目录是 `bin\Debug\net10.0`（⚠️ 未实机验证） | 「复制到输出目录」设成「如果较新则复制」（39.3） |
| 身份证号、长工号最后几位变成别的数字 | 存成了数字单元格，超过 15 位丢精度（39.6 实测） | 在 Excel 里把这一列设成文本再输入 |
| 手机号读出来带横线或小数点 | 用了 `GetFormattedString()`，它按单元格格式输出 | 用 `GetString()` |
| 读到的账号前后多了空格，企业微信里查不到 | 人工输入时多敲了空格，`GetString()` 原样返回（实测 `" zhangsan "` 读出来还是 `" zhangsan "`） | 取值后 `.Trim()` |
| 程序运行时提示文件被占用 | 文件在 Excel 里开着 | 关掉 Excel；程序里接住 `IOException` 给出提示（39.7） |
| 别人改了表格，第 2 列变成了员工ID，程序把账号当姓名用了 | 按列号取值，列的顺序变了程序不知道 | 读之前核对标题行（练习 1） |

## 🎯 动手练习

### 练习 1：先核对标题行

在第 1 步的基础上改：读数据之前，检查第 1 行的前四格是不是依次为 `员工ID`、`姓名`、`手机号`、`部门名称`（去掉首尾空格后比较）。不对就说明是哪一列、应该是什么，然后结束程序。

**验收标准**：

- 用 `员工.xlsx` 运行，输出 `标题行正确：员工ID、姓名、手机号、部门名称` 和 `共 6 行数据`；
- 把第 1、2 列的标题对调（可以用本教程的 `code/ch39/员工-列顺序错.xlsx`，改名成 `员工.xlsx`），输出 `第 1 列的标题是「姓名」，应该是「员工ID」……`，不再往下读。

### 练习 2：找出手机号写错的行

读出每一行的手机号，`Trim()` 后不是 11 位数字的，输出行号、姓名、读到的值和单元格类型；空的单独提示「手机号为空」；最后输出 `共 N 行，手机号格式不对的 M 行`。

**验收标准**：

- 用 `员工.xlsx` 运行，只提示孙七手机号为空，格式不对的 0 行；
- 用 `code/ch39/员工-手机号有错.xlsx`（改名成 `员工.xlsx`）运行，找出李四（10 位，数字单元格）和王五（中间有空格，文本单元格）两行；赵六的手机号前后有空格，`Trim()` 以后是对的，不报。

提示：判断全是数字可以用 `mobile.All(char.IsAsciiDigit)`。`string` 可以当作一串 `char` 用 LINQ，`All` 检查每个字符是不是都满足条件。

换文件做练习前，先把原来的 `员工.xlsx` 改名留一份（例如 `员工-原始.xlsx`），做完再改回来，第 40、41 章还要用它。在 VS 里运行时，「如果较新则复制」可能因为换上的文件修改时间较早而不覆盖 `bin\Debug\net10.0` 里的旧文件（⚠️ 未实测），所以练习时在项目文件夹里用 `dotnet run` 运行最稳。

卡住了看文末参考答案。

## 📌 一句话总结

ClosedXML 打开 .xlsx，`RowsUsed().Skip(1)` 逐行，`GetString()` 取值，数字格子也不怕。

## 下一章

能读 Excel 了，接下来按表格往企业微信里写人。第 40 章讲 [用 Excel 新增或更新成员](第40章-用Excel新增或更新成员.md)：账号存在就修改，不存在就新增，部门名称按完整路径找到部门 ID。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：标题在第 1 行，用 `sheet.Row(1)` 直接取这一行，逐列比较。`expected` 数组下标从 0 开始，列号从 1 开始，所以比较时是 `expected[col - 1]`。

```csharp
// Ch39Demo\Program.cs（练习 1 参考答案：先核对标题行，列的顺序不对就不往下读）
using ClosedXML.Excel;

string[] expected = { "员工ID", "姓名", "手机号", "部门名称" };

using var workbook = new XLWorkbook("员工.xlsx");
var sheet = workbook.Worksheet(1);

// ① 第一行的前四格，去掉首尾空格后逐个和期望的列名比
var header = sheet.Row(1);
for (int col = 1; col <= expected.Length; col++)
{
    string actual = header.Cell(col).GetString().Trim();
    if (actual != expected[col - 1])
    {
        Console.WriteLine($"第 {col} 列的标题是「{actual}」，应该是「{expected[col - 1]}」。请按 员工ID、姓名、手机号、部门名称 的顺序排列");
        return;
    }
}
Console.WriteLine("标题行正确：" + string.Join("、", expected));

// ② 标题对了才读数据
int count = sheet.RowsUsed().Skip(1).Count();
Console.WriteLine($"共 {count} 行数据");
```

实测输出（`员工.xlsx`）：

```
标题行正确：员工ID、姓名、手机号、部门名称
共 6 行数据
```

实测输出（`员工-列顺序错.xlsx` 改名成 `员工.xlsx`）：

```
第 1 列的标题是「姓名」，应该是「员工ID」。请按 员工ID、姓名、手机号、部门名称 的顺序排列
```

### 练习 2 参考答案

思路：先 `Trim()`，空字符串单独处理；再看长度是不是 11、每个字符是不是 0–9。顺便把 `DataType` 打出来，就知道是数字格子少敲了一位，还是文本格子里混进了空格。

```csharp
// Ch39Demo\Program.cs（练习 2 参考答案：找出手机号不是 11 位数字的行）
using ClosedXML.Excel;

using var workbook = new XLWorkbook("员工.xlsx");
var sheet = workbook.Worksheet(1);

int total = 0, bad = 0;
foreach (var row in sheet.RowsUsed().Skip(1))
{
    total++;
    string name = row.Cell(2).GetString().Trim();
    var cell = row.Cell(3);
    string mobile = cell.GetString().Trim();

    // 空的手机号单独说，不算格式错（第 40 章里，已有的人不填手机号表示不改）
    if (mobile == "")
        Console.WriteLine($"第 {row.RowNumber()} 行 {name}：手机号为空");
    else if (mobile.Length != 11 || !mobile.All(char.IsAsciiDigit))
    {
        bad++;
        Console.WriteLine($"第 {row.RowNumber()} 行 {name}：手机号「{mobile}」不是 11 位数字（单元格类型 {cell.DataType}）");
    }
}
Console.WriteLine($"共 {total} 行，手机号格式不对的 {bad} 行");
```

实测输出（`员工.xlsx`）：

```
第 6 行 孙七：手机号为空
共 6 行，手机号格式不对的 0 行
```

实测输出（`员工-手机号有错.xlsx` 改名成 `员工.xlsx`）：

```
第 3 行 李四：手机号「1380000000」不是 11 位数字（单元格类型 Number）
第 4 行 王五：手机号「138 0000 0003」不是 11 位数字（单元格类型 Text）
共 4 行，手机号格式不对的 2 行
```

`char.IsAsciiDigit` 只认 `0`–`9`。用 `char.IsDigit` 的话，全角数字「１３８」也会被当成数字放过去。
