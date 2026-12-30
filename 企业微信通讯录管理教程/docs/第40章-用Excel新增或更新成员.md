# 第 40 章 用 Excel 新增或更新成员

## 这一章解决什么问题

人事给了你一份 `员工.xlsx`：员工ID、姓名、手机号、部门名称。你要让企业微信和这张表一致：**表里的人在企业微信里有，就按表修改；没有，就新增**。部门名称是文字，企业微信要的是部门 ID；两个部门可能重名；表里写的部门企业微信里可能还没有。这一章把第 13、17、18、26、28、29 章和第 39 章串起来，写一个按 Excel 新增或修改成员的程序。

表格里没有的人，本章**不动**。要不要禁用他们，是第 41 章的事。

## 开始之前

- 本章用到的接口和做法，前面都讲过：

| 章 | 用到什么 | 用哪个 Secret |
|---|---|---|
| [第 13 章](第13章-读取全部成员的账号.md) | `user/list_id`：全部账号，以及每个人现在在哪些部门 | 通讯录同步 |
| [第 17 章](第17章-新增成员.md) | `user/create`：新增成员；部门 ID 写错会自动建部门 | 通讯录同步 |
| [第 18 章](第18章-修改成员.md) | `user/update`：只改传了的字段；部门整体替换；已激活成员的手机号改不了 | 通讯录同步 |
| [第 25](第25章-读取全部部门ID.md)、[26 章](第26章-读取一个部门的详细信息.md) | `department/simplelist` 取部门 ID 和上级（通讯录同步），`department/get` 读部门名称（自建应用） | 通讯录同步 / 自建应用 |
| [第 28 章](第28章-输出组织架构树.md) | 练习 1：部门的完整路径，如「华东区/销售部」 | |
| [第 29 章](第29章-新增部门.md) | `department/create`：新增部门 | 通讯录同步 |
| [第 39 章](第39章-用C＃读取Excel.md) | ClosedXML 读 Excel，一律用 `GetString()` | |

- 两个 Secret 各换一个 access_token，和[第 27 章](第27章-组合：取出全部员工的账号、姓名、部门名称、手机号.md)一样：读部门名称用自建应用的（代码里叫 `appToken`）；取 ID、所有写入用通讯录同步的（代码里叫 `syncToken`）。官方文档 [通讯录同步接口调整](https://developer.work.weixin.qq.com/document/path/96079) 写明，通讯录同步 Secret 在新 IP 上只能读 ID，写入接口不受影响（内容已转述）。一个程序取两个 token 的写法见 [第 4A 章](第04A章-后台准备三：创建自建应用并取得Secret.md)。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK，项目里装好 ClosedXML 0.105.1（[第 39 章 39.3 节](第39章-用C＃读取Excel.md#393-安装-closedxml)）。
- 需要一份 `员工.xlsx`：第 39 章已经建过（[39.4 节](第39章-用C＃读取Excel.md#394-准备示例文件-员工xlsx)），本章 40.6 节说明放在哪里。
- 本章预计用时：90 分钟。

本章的新概念有两个：**按完整路径找部门**，**Upsert**（update + insert，有就改、没有就加）。

> ⚠️ 本章的程序会真的往企业里加人、改人、建部门。第一次在真实企业里运行，先用一份只有两三行、都是测试账号的表格。

---

## 40.1 这个功能是做什么的

**白话定义**：逐行读 Excel，每一行：把「部门名称」换成部门 ID（没有的部门先建出来），再看员工ID 在企业微信里有没有，有就 `user/update`，没有就 `user/create`。每行输出一个结果，最后汇总。

**用在什么场景**：

| 场景 | 说明 |
|---|---|
| 公司刚开通企业微信，人事给了全员名单 | 第一次运行，几乎全是新增 |
| 每月按人事名单同步一次 | 大部分是修改：调岗、改名；少数是新入职的新增 |
| 新成立了一个部门，名单里已经写上了 | 程序发现路径不存在，自动建部门，再把人放进去 |

**什么时候不该用它**：

| 情况 | 应该用什么 |
|---|---|
| 只改一两个人 | 后台手工改，或者第 18 章的程序 |
| 表格里没有的人要禁用 | 第 41 章。本章故意不动他们 |
| 一次几千上万人 | 第 43 章的异步导入 `batch/syncuser`，上传一个文件，服务器在后台处理 |
| 人事数据在 SQL Server 里 | 直接查数据库拿到同样的四列，后面的逻辑照搬本章，不用先导出 Excel |

## 40.2 原理一：为什么部门要写完整路径

企业微信的接口只认部门 ID，人事的表格只写部门名称。最直接的想法是建一个「名称 → ID」字典，可是示例企业里部门 2 和部门 4 都叫「销售部」（一个在公司下面，一个在华东区下面），[第 28 章 28.5 节](第28章-输出组织架构树.md#285-改坏一处试试)改坏 3 已经看到，按名称建字典会报键重复。部门名称只在**同一个上级下面**不能重复（官方文档 [创建部门](https://developer.work.weixin.qq.com/document/path/90205)：同一个层级的部门名称不能重复，内容已转述），全公司范围内可以重名。

所以表格里的部门名称写成**从一级部门开始的完整路径**，用 `/` 分隔，和第 28 章练习 1 的输出一样：

![表格里的「部门名称」怎样变成部门 ID](images/ch40-01-完整路径字典.png)

| 表格里写 | 部门 | 说明 |
|---|---|---|
| `华东区/销售部` | 4 | 完整路径 |
| `华东区` | 3 | 一级部门的路径就是它自己的名字 |
| `示例科技有限公司` | 1 | 根部门（公司）写公司名 |
| `示例科技有限公司/销售部` | 2 | 开头写公司名也认，见下面「只写一个名字」 |
| `销售部` | 无法判断 | **跳过这一行并报告** |

### 只写一个名字，为什么不猜

按完整路径的规则，`销售部` 应该就是一级部门 2。但填表的人很可能只是**忘了写上级**，他想说的是华东区的销售部。程序要是照规则放进部门 2，人就被放错部门，而且不报错，谁也发现不了。

所以程序定了一条保守的规则：**只写了一个名字，而二级以下的部门里也有叫这个名字的，就分不清，跳过这一行**，在结果里列出所有叫这个名字的部门，让人改表格。要放进一级的「销售部」，在前面加上公司名，写成 `示例科技有限公司/销售部`，这样就没有歧义了。

只写一个名字、企业里又没有重名的（比如 `华东区`），照常处理。

### 路径里没有的部门，一级一级建

表格写了 `华南区/销售部/一组`，企业里一个都没有。程序从上往下走：

| 走到 | 字典里有吗 | 做什么 |
|---|---|---|
| `华南区` | 没有 | 在根部门下调 `department/create` 建「华南区」，得到新 ID |
| `华南区/销售部` | 没有 | 在刚建的华南区下面建「销售部」 |
| `华南区/销售部/一组` | 没有 | 在刚建的销售部下面建「一组」 |

每建一个，就把它的路径放进字典。后面的行再写 `华南区/销售部`，直接查到，不会重复建。

为什么不让 `user/create` 自己建？[第 17 章 17.6 节](第17章-新增成员.md#176-改坏一处试试)改坏 3 讲过：`user/create` 里写了不存在的部门 ID，企业微信会把新部门建在「其他（待设置部门）」下面，名字也不是你要的。本章传给 `user/create`、`user/update` 的部门 ID，**全都来自 `department/simplelist` 或刚刚 `department/create` 返回的 ID**，不会出现不存在的 ID。

官方文档建议「创建的部门和对应部门成员是串行化处理」（[创建部门](https://developer.work.weixin.qq.com/document/path/90205)，内容已转述），也就是先等部门建好，再往里加人。本章的程序一行一行 `await`（等上一个请求返回才发下一个，[第 6 章 6.5 节](第06章-C＃发GET请求并读取JSON.md#65-第-2-步读取张三的信息)拆解后面的说明），天然是串行的。

## 40.3 原理二：账号有没有，怎么知道

第 14 章的 `user/get` 能一个一个查，但那要用自建应用的 Secret，2000 人就是 2000 次请求。官方的建议是用 `user/list_id` 做「增量写的比对」（文档 96079，内容已转述）：一次取回全部账号，在内存里判断。

本章把 `user/list_id` 的结果建成一个字典：**账号 → 他现在所在的部门 ID 集合**。

| 用途 | 怎么用 |
|---|---|
| 账号存不存在 | `currentDepts.TryGetValue(账号, out …)` |
| 部门变没变 | 现在的集合和表格要的集合比较（`HashSet.SetEquals`） |
| 表格里没有的人有几个 | 字典里的账号减去表格里出现过的账号（第 41 章就从这里开始） |

**账号不区分大小写**（第 17 章：已有 `lisi` 时 `LiSi` 也算重复）。表格里写成 `ZhaoLiu`，企业微信里是 `zhaoliu`，应该算同一个人，所以字典和「出现过的账号」集合都用 `StringComparer.OrdinalIgnoreCase`（按字符逐个比较、忽略大小写的比较器，建 `Dictionary`、`HashSet` 时传进去，查找键时就不分大小写）。40.7 改坏 1 看不这样做的后果。

### 部门没变就不传 department

[第 18 章 18.5 节](第18章-修改成员.md#185-第-2-步部门是整体替换)讲过：`department` 是整体替换，而且只传 `department`、不传 `is_leader_in_dept`（成员在每个部门是不是负责人，1 是、0 不是，和 `department` 按位置对应，[第 14 章 14.4 节](第14章-读取一个成员的详细信息.md#144-原理几个数组按位置对应)）时，负责人标记会被清成 0（模拟接口实测）。表格里没有「是不是负责人」这一列，每次都传 `department` 的话，王五每同步一次就丢一次华东区负责人的身份。

所以：**表格里的部门和现在一样，请求体里就不放 `department`**。只有部门真的变了才放。手机号也一样，表格里空着就不放 `mobile`（第 18 章练习 2 的「有值才传」），请求体用 `JsonObject` 组装。

## 40.4 整个流程

```mermaid
graph TB
    A["两个 Secret<br/>各换一个 token"] --> B["simplelist + department/get<br/>建「完整路径 → ID」字典"]
    B --> C["user/list_id<br/>建「账号 → 部门集合」字典"]
    C --> D["打开员工.xlsx<br/>核对标题行"]
    D --> E{"还有下一行？"}
    E -- 有 --> F["必填、重复、重名检查<br/>不通过就跳过"]
    F --> G["路径换成部门 ID<br/>没有的部门一级一级建"]
    G --> H{"账号存在？"}
    H -- 存在 --> I["user/update"]
    H -- 不存在 --> J["user/create"]
    I --> K["输出这一行的结果"]
    J --> K
    K --> E
    E -- 没有了 --> L["汇总：新增、修改、新建部门、<br/>跳过、失败"]
```

![第 5 行赵六：从一行表格到一次 user/update](images/ch40-02-一行数据怎样处理.png)

每一行的结果分四种：

| 结果 | 什么情况 | 计入 |
|---|---|---|
| 已新增 / 已修改 | 接口返回 errcode 0 | 新增 / 修改 |
| 跳过 | 表格本身的问题：必填列为空、员工ID 重复、部门名称分不清。**没有调用接口** | 跳过 |
| 失败 | 调了接口，返回 errcode 不是 0，比如手机号被别人占用（60104） | 失败 |

有一行跳过或失败，**接着处理下一行**，最后统一报告，和第 27 章「读某个人失败时跳过并记录」一样。

## 40.5 第 1 步：读部门，建「完整路径 → ID」字典

先只做部门这一半，看字典建出来是什么样。

### 建项目

```
PS D:\wecom-study> dotnet new console -n Ch40Demo
PS D:\wecom-study> cd Ch40Demo
PS D:\wecom-study\Ch40Demo> dotnet add package ClosedXML --version 0.105.1
```

第 1 步还用不到 ClosedXML，第 2 步才用，先装上。⚠️ VS 界面操作未实机验证，步骤见 [第 39 章 39.3 节](第39章-用C＃读取Excel.md#393-安装-closedxml)。

### 代码

开头取两个 token，后面分 5 段：① `simplelist` 取每个部门的 ID 和上级；② `department/get` 逐个读名称；③ 本地函数 `FullPath` 往上找，拼出完整路径；④ 建「完整路径 → ID」字典并打印；⑤ 找出二级以下部门的名称（40.2 说的「分不清」要用）。

`Program.cs` 整个替换成：

```csharp
// Ch40Demo\Program.cs（第 1 步：读全部部门，建「完整路径 → 部门 ID」字典）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";    // 取部门 ID 用它（第 25 章）
string appSecret = "自建应用的Secret";       // 读部门名称用它（第 26 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// ① 第 25 章：全部部门的 ID 和上级
var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
var parentOf = new Dictionary<int, int>();
foreach (var d in list["department_id"]!.AsArray())
    parentOf[(int)d!["id"]!] = (int)d["parentid"]!;

// ② 第 26 章：每个部门的名称。读不到名称就拼不出路径，直接停下
var deptNames = new Dictionary<int, string>();
foreach (int id in parentOf.Keys)
{
    var dj = await http.GetFromJsonAsync<JsonNode>($"department/get?access_token={appToken}&id={id}");
    if ((int)dj!["errcode"]! != 0) { Console.WriteLine($"读取部门 {id} 失败：{dj.ToJsonString()}"); return; }
    deptNames[id] = (string)dj["department"]!["name"]!;
}

// ③ 第 28 章练习 1：从一级部门开始的完整路径，根部门（公司名）不写进去
int rootId = parentOf.First(p => p.Value == 0).Key;
string FullPath(int id) =>
    parentOf[id] == rootId ? deptNames[id] : FullPath(parentOf[id]) + "/" + deptNames[id];

// ④ 「完整路径 → 部门 ID」字典。根部门用公司名做键；每条路径前面加上公司名也能找到
string rootName = deptNames[rootId];
var pathToId = new Dictionary<string, int> { [rootName] = rootId };
foreach (int id in parentOf.Keys.Where(id => id != rootId))
{
    pathToId[FullPath(id)] = id;
    pathToId[rootName + "/" + FullPath(id)] = id;
}

foreach (var (path, id) in pathToId.OrderBy(p => p.Value))
    Console.WriteLine($"{path}\t→ {id}");

// ⑤ 二级以下部门的名称。表格里只写一个名字、又和它们重名时，分不清要的是哪个（40.2）
var deepNames = parentOf.Keys.Where(id => id != rootId && parentOf[id] != rootId)
    .Select(id => deptNames[id]).ToHashSet();
Console.WriteLine("只写一个名字时会分不清的部门名称：" + string.Join("、", deepNames));
```

运行前把 `corpId`、`syncSecret`、`appSecret` 换成你自己的（[第 3 章](第03章-后台准备一：开启通讯录同步并取得Secret.md)、[第 4A 章](第04A章-后台准备三：创建自建应用并取得Secret.md)），然后在项目文件夹里运行：

```
PS D:\wecom-study\Ch40Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
示例科技有限公司	→ 1
销售部	→ 2
示例科技有限公司/销售部	→ 2
华东区	→ 3
示例科技有限公司/华东区	→ 3
华东区/销售部	→ 4
示例科技有限公司/华东区/销售部	→ 4
只写一个名字时会分不清的部门名称：销售部
```

模拟接口收到的请求依次是 2 次 `gettoken`、1 次 `department/simplelist`（通讯录同步的 token）、4 次 `department/get`（自建应用的 token），`SHOWMOCK=1` 实测。

⚠️ 真实企业的成功输出未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `parentOf` | 「部门 ID → 上级 ID」字典，往上找路径用 |
| 读名称失败就 `return` | 第 27 章遇到读不到的部门会显示「部门4」接着走。这里不行：少一个部门的名称，它和它下面所有部门的路径都拼不出来，表格里写这些路径的行都会被当成「部门不存在」去新建，造成重复部门。所以宁可停下 |
| `rootId` | `parentid` 是 0 的部门就是根部门。用通讯录同步的 Secret 取 `simplelist`，一定能取到根部门 |
| `FullPath(id)` | 第 28 章练习 1 的写法：上级是根部门时，路径就是自己的名字；否则是「上级的路径/自己的名字」。它是一个调用自己的本地函数（写在顶级语句里的小函数，[第 28 章 28.3 节](第28章-输出组织架构树.md#283-第-1-步输出部门树)拆解），`=>` 后面的表达式就是返回值 |
| `pathToId[rootName + "/" + …]` | 每个部门存两个键：不带公司名的和带公司名的。表格里两种写法都能查到。`new Dictionary<string, int> { [rootName] = rootId }` 是建字典时顺便放进第一项 |
| `foreach (var (path, id) in …)` | 把字典的每一项拆成键 `path` 和值 `id` 两个变量，和[第 18 章 18.6 节](第18章-修改成员.md#186-第-3-步已激活成员的手机号改不了)拆字典的写法一样 |
| `deepNames` | 二级以下部门的名称。表格里只写一个名字、而这个名字在 `deepNames` 里，就是 40.2 说的「分不清」 |

## 40.6 第 2 步：完整程序

### 示例文件

用第 39 章的 `员工.xlsx`（本教程的 `code/ch40/员工.xlsx` 是同一份）。两份都没有的话，照 [第 39 章 39.4 节](第39章-用C＃读取Excel.md#394-准备示例文件-员工xlsx) 在 Excel 里新建：第 1 行是标题 `员工ID、姓名、手机号、部门名称`，下面照这张表输入：

| 行 | 员工ID | 姓名 | 手机号 | 部门名称 |
|---|---|---|---|---|
| 2 | zhangsan | 张三 | 13800000001 | 示例科技有限公司/销售部 |
| 3 | lisi | 李四 | 13900000002 | 示例科技有限公司/销售部 |
| 4 | wangwu | 王五 | 13800000003（文本） | 华东区 |
| 5 | zhaoliu | 赵六 | 13800000004 | 华东区/销售部 |
| 6 | sunqi | 孙七 | （空） | 示例科技有限公司 |
| 7 | zhouba | 周八 | 13900000006 | 华东区/销售部 |

和企业微信里现在的数据比：张三现在在部门 1、2，表里只写了部门 2；李四换了手机号；赵六现在在部门 3、4，表里只写了部门 4；周八是新员工。

把 `员工.xlsx` 放进项目文件夹 `D:\wecom-study\Ch40Demo`（和 `Program.cs` 放在一起），`.csproj` 里加上「复制到输出目录」，这样 `dotnet run` 和 VS 里按 `Ctrl+F5` 都找得到它（原因见 [第 39 章 39.3 节](第39章-用C＃读取Excel.md#让-vs-运行时找得到-员工xlsx)「让 VS 运行时找得到 员工.xlsx」）。完整的 `Ch40Demo.csproj`：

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

### 代码

`Program.cs` 整个替换成下面的代码。程序比较长（170 多行），先看各段做什么、对应 40.4 流程图的哪个方框，读代码时按注释里的 ①–⑧ 找：

| 段 | 做什么 | 40.4 流程图 |
|---|---|---|
| ① 之前 | 两个 Secret 各换一个 token | 第 1 个方框 |
| ① | 读部门，建「完整路径 → ID」字典，和第 1 步相同 | 第 2 个方框 |
| ② | `user/list_id`，建「账号 → 部门集合」字典 `currentDepts` | 第 3 个方框 |
| ③ | 打开 `员工.xlsx`，核对标题行 | 第 4 个方框 |
| ④ | 逐行循环：取四列，检查必填和员工ID 重复 | 「还有下一行？」和「必填、重复、重名检查」 |
| ⑤ | 只写一个名字、又和二级以下部门重名时跳过 | 同上，重名检查 |
| ⑥ | 调文件末尾的 `ResolveDept`，把路径换成部门 ID，缺的部门一级一级建 | 「路径换成部门 ID」 |
| ⑦ | 组装请求体，调 `user/update` 或 `user/create`，输出这一行的结果 | 「账号存在？」到「输出这一行的结果」 |
| ⑧ | 汇总 | 最后一个方框 |
| 文件末尾 | 本地函数 `ResolveDept`，40.2「一级一级建」的表格就是它的执行过程 | |

```csharp
// Ch40Demo\Program.cs（第 2 步：按 员工.xlsx 新增或修改成员，路径里没有的部门自动新建）
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using ClosedXML.Excel;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";    // 取 ID、写入（user/create、user/update、department/create）用它
string appSecret = "自建应用的Secret";       // 读部门名称（department/get）用它

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// ① 部门：和第 1 步一样，建「完整路径 → 部门 ID」字典
var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
var parentOf = new Dictionary<int, int>();
foreach (var d in list["department_id"]!.AsArray())
    parentOf[(int)d!["id"]!] = (int)d["parentid"]!;

var deptNames = new Dictionary<int, string>();
foreach (int id in parentOf.Keys)
{
    var dj = await http.GetFromJsonAsync<JsonNode>($"department/get?access_token={appToken}&id={id}");
    if ((int)dj!["errcode"]! != 0) { Console.WriteLine($"读取部门 {id} 失败：{dj.ToJsonString()}"); return; }
    deptNames[id] = (string)dj["department"]!["name"]!;
}

int rootId = parentOf.First(p => p.Value == 0).Key;
string rootName = deptNames[rootId];
string FullPath(int id) =>
    id == rootId ? rootName
    : parentOf[id] == rootId ? deptNames[id]
    : FullPath(parentOf[id]) + "/" + deptNames[id];
string Show(int id) => $"{FullPath(id)}（{id}）";   // 输出时带上 ID，两个「销售部」才分得清

var pathToId = new Dictionary<string, int> { [rootName] = rootId };
foreach (int id in parentOf.Keys.Where(id => id != rootId))
{
    pathToId[FullPath(id)] = id;
    pathToId[rootName + "/" + FullPath(id)] = id;
}
var deepNames = parentOf.Keys.Where(id => id != rootId && parentOf[id] != rootId)
    .Select(id => deptNames[id]).ToHashSet();

// ② 账号集合和每个人现在在哪些部门：只用 user/list_id（第 13 章），不逐个调 user/get
//    账号不区分大小写（第 17 章），所以字典用 OrdinalIgnoreCase
var resp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }
if (((string?)page["next_cursor"] ?? "") != "")
    Console.WriteLine("注意：还有记录没有取到，本程序只适用于记录不超过 10000 条的企业");
var currentDepts = new Dictionary<string, HashSet<int>>(StringComparer.OrdinalIgnoreCase);
foreach (var x in page["dept_user"]!.AsArray())
{
    string uid = (string)x!["userid"]!;
    if (!currentDepts.ContainsKey(uid)) currentDepts[uid] = new HashSet<int>();
    currentDepts[uid].Add((int)x["department"]!);
}

// ③ 打开 Excel，先核对标题行（第 39 章练习 1）
using var workbook = new XLWorkbook("员工.xlsx");
var sheet = workbook.Worksheet(1);
string[] expected = { "员工ID", "姓名", "手机号", "部门名称" };
var header = Enumerable.Range(1, 4).Select(c => sheet.Cell(1, c).GetString().Trim()).ToArray();
if (!header.SequenceEqual(expected))
{
    Console.WriteLine($"标题行应该是 {string.Join("、", expected)}，实际是 {string.Join("、", header)}");
    return;
}

int created = 0, updated = 0, skipped = 0, failed = 0, mobileSent = 0;
var newDepts = new List<string>();
var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

// ④ 逐行处理
foreach (var row in sheet.RowsUsed().Skip(1))
{
    string userId = row.Cell(1).GetString().Trim();
    string name = row.Cell(2).GetString().Trim();
    string mobile = row.Cell(3).GetString().Trim();
    string deptPath = row.Cell(4).GetString().Trim();
    string head = $"第 {row.RowNumber()} 行 {userId} {name}：";

    if (userId == "" || name == "" || deptPath == "")
    {
        skipped++; Console.WriteLine(head + "跳过，员工ID、姓名、部门名称都要填"); continue;
    }
    if (!seen.Add(userId))
    {
        skipped++; Console.WriteLine(head + "跳过，员工ID 和前面的行重复（账号不区分大小写）"); continue;
    }

    // ⑤ 只写了一个名字，而二级以下有部门也叫这个名字：分不清，不猜（40.2）
    if (!deptPath.Contains('/') && deepNames.Contains(deptPath))
    {
        var candidates = pathToId.Keys.Where(k => !k.StartsWith(rootName + "/") && k.Split('/')[^1] == deptPath);
        skipped++;
        Console.WriteLine(head + $"跳过，「{deptPath}」分不清是哪个部门：{string.Join("、", candidates)}。"
            + $"请写完整路径，一级部门写成「{rootName}/{deptPath}」");
        continue;
    }

    // ⑥ 路径换成部门 ID，没有的部门一级一级建
    var (deptId, deptError) = await ResolveDept(deptPath);
    if (deptId == 0) { failed++; Console.WriteLine(head + deptError); continue; }

    // ⑦ 请求体：有值才放（第 8 章）。部门没变就不传 department，保留原来的负责人和排序（第 18 章）
    bool exists = currentDepts.TryGetValue(userId, out var nowDepts);
    var body = new JsonObject { ["userid"] = userId, ["name"] = name };
    if (mobile != "") body["mobile"] = mobile;
    bool deptChanged = !exists || !nowDepts!.SetEquals(new[] { deptId });
    if (deptChanged) body["department"] = new JsonArray(deptId);
    if (!exists) body["to_invite"] = false;   // 先不发邀请，第 22 章再邀请

    string api = exists ? "user/update" : "user/create";
    var r = await (await http.PostAsJsonAsync($"{api}?access_token={syncToken}", body)).Content.ReadFromJsonAsync<JsonNode>();
    int errcode = (int)r!["errcode"]!;
    if (errcode != 0)
    {
        failed++;
        Console.WriteLine(head + $"{(exists ? "修改" : "新增")}失败，{errcode} {((string)r["errmsg"]!).Split(',')[0]}");
        continue;
    }

    if (!exists) { created++; Console.WriteLine(head + $"已新增，部门 {Show(deptId)}"); continue; }
    updated++;
    if (mobile != "") mobileSent++;
    Console.WriteLine(head + "已修改，" + (deptChanged
        ? $"部门 {string.Join("、", nowDepts!.Select(Show))} → {Show(deptId)}"
        : "部门不变"));
}

// ⑧ 汇总
Console.WriteLine($"汇总：新增 {created} 人，修改 {updated} 人，新建部门 {newDepts.Count} 个，跳过 {skipped} 行，失败 {failed} 行");
foreach (var nd in newDepts) Console.WriteLine("新建的部门：" + nd);
if (mobileSent > 0)
    Console.WriteLine($"提示：修改的人里有 {mobileSent} 人填了手机号。已激活的成员，接口不会改他的手机号，也不报错（第 18 章 18.6）");
int untouched = currentDepts.Keys.Count(k => !seen.Contains(k));
Console.WriteLine($"企业微信里有、表格里没有的 {untouched} 人没有改动（第 41 章处理）");

// 完整路径 → 部门 ID。路径里没有的部门，从上往下一级一级调 department/create（第 29 章）
async Task<(int Id, string Error)> ResolveDept(string path)
{
    var parts = path.Split('/', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ToList();
    if (parts.Count > 0 && parts[0] == rootName) parts.RemoveAt(0);   // 开头写了公司名的，去掉
    int parent = rootId;
    string soFar = "";
    foreach (var part in parts)
    {
        soFar = soFar == "" ? part : soFar + "/" + part;
        if (pathToId.TryGetValue(soFar, out int id)) { parent = id; continue; }

        var cr = await (await http.PostAsJsonAsync($"department/create?access_token={syncToken}",
            new { name = part, parentid = parent })).Content.ReadFromJsonAsync<JsonNode>();
        if ((int)cr!["errcode"]! != 0)
            return (0, $"新建部门「{soFar}」失败，{cr["errcode"]} {((string)cr["errmsg"]!).Split(',')[0]}");

        int newId = (int)cr["id"]!;
        parentOf[newId] = parent;   // 记下新部门，后面的行和 FullPath 都能用上
        deptNames[newId] = part;
        pathToId[soFar] = newId;
        pathToId[rootName + "/" + soFar] = newId;
        if (parent != rootId) deepNames.Add(part);
        newDepts.Add($"{soFar}（ID {newId}）");
        Console.WriteLine($"    新建部门 {soFar}，ID {newId}");
        parent = newId;
    }
    return (parent, "");
}
```

### 运行

和第 1 步一样，先把 `corpId` 和两个 Secret 换成你自己的，再运行：

```
PS D:\wecom-study\Ch40Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
第 2 行 zhangsan 张三：已修改，部门 示例科技有限公司（1）、销售部（2） → 销售部（2）
第 3 行 lisi 李四：已修改，部门不变
第 4 行 wangwu 王五：已修改，部门不变
第 5 行 zhaoliu 赵六：已修改，部门 华东区（3）、华东区/销售部（4） → 华东区/销售部（4）
第 6 行 sunqi 孙七：已修改，部门不变
第 7 行 zhouba 周八：已新增，部门 华东区/销售部（4）
汇总：新增 1 人，修改 5 人，新建部门 0 个，跳过 0 行，失败 0 行
提示：修改的人里有 4 人填了手机号。已激活的成员，接口不会改他的手机号，也不报错（第 18 章 18.6）
企业微信里有、表格里没有的 0 人没有改动（第 41 章处理）
```

模拟接口收到的写入请求（`SHOWMOCK=1` 实测，access_token 省略）：

```
POST user/update {"userid":"zhangsan","name":"\u5F20\u4E09","mobile":"13800000001","department":[2]}
POST user/update {"userid":"lisi","name":"\u674E\u56DB","mobile":"13900000002"}
POST user/update {"userid":"wangwu","name":"\u738B\u4E94","mobile":"13800000003"}
POST user/update {"userid":"zhaoliu","name":"\u8D75\u516D","mobile":"13800000004","department":[4]}
POST user/update {"userid":"sunqi","name":"\u5B59\u4E03"}
POST user/create {"userid":"zhouba","name":"\u5468\u516B","mobile":"13900000006","department":[4],"to_invite":false}
```

对照着看：

- 只有张三、赵六的部门变了，请求体里才有 `department`；
- 孙七的手机号是空的，请求体里没有 `mobile`，他原来的手机号不会被清掉；
- 王五的手机号在 Excel 里是文本，张三的是数字，传出去都是 `"138…"` 字符串（第 39 章的 `GetString()`）。

⚠️ 真实企业的成功输出未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `currentDepts` | 第 ② 段：`user/list_id` 的每条「人-部门」记录，按账号归到一个 `HashSet<int>` 里。张三是 `{1, 2}` |
| `((string?)page["next_cursor"] ?? "") != ""` | 第 ② 段：`next_cursor` 不为空表示还有记录没取到（[第 13 章 13.3 节](第13章-读取全部成员的账号.md#133-接口的原始格式)）。`(string?)` 和 `??` 把「没有这个字段」也当成空字符串，写法见 [第 6 章 6.6 节](第06章-C＃发GET请求并读取JSON.md#66--和--是什么意思) |
| `using var workbook = …` | 第 ③ 段：程序结束时自动关闭文件（[第 39 章 39.5 节](第39章-用C＃读取Excel.md#395-第-1-步逐行读出四列)拆解） |
| `StringComparer.OrdinalIgnoreCase` | 字典和 `seen` 判断账号时不区分大小写（40.3） |
| `header.SequenceEqual(expected)` | 第 ③ 段：标题行不对就停，防止列的顺序被人改过（第 39 章练习 1） |
| `seen.Add(userId)` | `HashSet.Add` 加进去返回 `true`，已经有了返回 `false`。同一个员工ID 第二次出现就跳过 |
| `deptPath.Contains('/')`、`deepNames.Contains(deptPath)` | 第 ⑤ 段：只写一个名字而且和二级以下部门重名，跳过（40.2） |
| `k.Split('/')[^1]` | 第 ⑤ 段：路径按 `/` 拆开后取最后一段，也就是部门自己的名字。`^1` 是「倒数第 1 个」（[第 21 章 21.6 节](第21章-批量删除成员.md#216-第-3-步删除全部测试账号)拆解） |
| `var (deptId, deptError) = await ResolveDept(deptPath);` | 第 ⑥ 段：本地函数返回一个元组（[第 15 章 15.5 节](第15章-用手机号查账号.md#155-第-2-步给人事系统的员工逐个对上账号)讲过命名元组），解构成两个变量。`deptId` 是 0 表示新建部门失败。函数里有 `await`，所以声明成 `async Task<(int Id, string Error)>`，调用时也要 `await`（[第 29 章](第29章-新增部门.md)练习 1 参考答案） |
| `currentDepts.TryGetValue(userId, out var nowDepts)` | 第 ⑦ 段：查到返回 `true`，同时把部门集合放进 `nowDepts`；查不到返回 `false`，`nowDepts` 是 null |
| `nowDepts!.SetEquals(new[] { deptId })` | 现在的部门集合和 `{deptId}` 元素完全相同才算没变，和顺序无关。`!` 告诉编译器这里不是 null（[第 6 章 6.6 节](第06章-C＃发GET请求并读取JSON.md#66--和--是什么意思)）：`!exists ||` 在账号不存在时已经得出结果，右边不会执行，所以走到右边时 `nowDepts` 一定有值 |
| `await (await http.PostAsJsonAsync(…)).Content.ReadFromJsonAsync<JsonNode>()` | 里面的 `await` 等 POST 返回响应，外面的 `await` 等把响应读成 JSON。就是 [第 7 章 7.4 节](第07章-C＃发POST请求.md#74-第-1-步用手机号查账号) 的两行 `await` 写成了一行 |
| `new JsonObject { … }`、`body["mobile"] = mobile` | 第 ⑦ 段：有值才放字段（第 8 章） |
| `body["to_invite"] = false` | 新增时不发邀请（第 17 章），测试时不会给真实手机号发短信 |
| `((string)r["errmsg"]!).Split(',')[0]` | `errmsg` 后面带着 `hint`、`from ip`、链接，很长。取第一个逗号前面的部分，比如 `mobile existed` |
| `Show(id)` | 输出部门时带上 ID：两个销售部写成「销售部（2）」「华东区/销售部（4）」才分得清 |
| `ResolveDept` 里的 `parentOf[newId] = …` | 新建的部门也记进几个字典，后面的行、`FullPath`、`Show` 都能用上 |
| `untouched` | 字典里有、`seen` 里没有的账号数。本章只报个数，不处理 |

### 已激活成员的手机号

汇总里那句提示是有原因的。在程序最后临时加几行，用自建应用的 token 调 `user/get` 读张三（已激活）和王五，看看实际数据（模拟接口实测，用的是 40.6 的 `员工.xlsx`）。这几行没有收进 `code/`，写法就是 [第 14 章 14.6 节](第14章-读取一个成员的详细信息.md#146-第-2-步按字段名取出常用字段)：用 `appToken` 调 `user/get?userid=zhangsan`，打印 `status`、`mobile`、`department`、`is_leader_in_dept` 四个字段：

```
核对 zhangsan：status=1 mobile=13800000001 department=[2] is_leader_in_dept=[0]
核对 wangwu：status=1 mobile=13800000003 department=[3] is_leader_in_dept=[1]
```

换成后面 40.8 的 `员工-手机号重复.xlsx`（表里把张三的手机号改成了 13900000001），程序输出 `已修改`，读出来张三的手机号**还是 13800000001**。这就是 [第 18 章 18.6 节](第18章-修改成员.md#186-第-3-步已激活成员的手机号改不了) 讲的：已激活成员的手机号要本人在企业微信里改，接口忽略这个参数，也不报错。

本章的程序不知道谁已激活（那要逐个调 `user/get`，40.3 说了不这样做），所以只在汇总里提示一句。要核对，对「修改」的人用第 14 章的程序读一次。

上面还能看到另一件事：张三的部门从 `[1,2]` 变成 `[2]` 以后，`is_leader_in_dept` 是 `[0]`，**他在部门 2 负责人的身份没了**，虽然他还在部门 2 里。这是 40.3 说的整体替换的副作用（模拟接口的表现，⚠️ 真实企业未实机验证）。王五部门没变，请求里没有 `department`，负责人身份保留着。要让张三留在两个部门，见本章练习。

## 40.7 改坏一处试试

### 改坏 1：判断账号时区分大小写

把第 ② 段的 `new Dictionary<string, HashSet<int>>(StringComparer.OrdinalIgnoreCase)` 改成 `new Dictionary<string, HashSet<int>>()`。用第 41 章的 `员工-在职.xlsx`（只有王五、`ZhaoLiu`、周八三行，赵六的账号写成了大小写混合的 `ZhaoLiu`，内容见 [第 41 章 41.2 节](第41章-以表格为准：表格里没有的人自动禁用.md#412-原理集合差)）复制到项目文件夹、改名为 `员工.xlsx` 后运行，前后对比（模拟接口实测）：

| 写法 | 第 3 行的结果 |
|---|---|
| 原来（不区分大小写） | `第 3 行 ZhaoLiu 赵六：已修改，部门 华东区（3）、华东区/销售部（4） → 华东区/销售部（4）` |
| 改坏（区分大小写） | `第 3 行 ZhaoLiu 赵六：新增失败，60102 userid existed` |

区分大小写时，字典里查不到 `ZhaoLiu`，程序以为是新人去调 `user/create`，企业微信按不区分大小写判断，返回 60102「账号已存在」。⚠️ 真实服务器的 60102 未实测，按第 17 章的文档说明。改回去。

### 改坏 2：去掉「分不清」的检查

把第 ⑤ 段的 `if (!deptPath.Contains('/') && deepNames.Contains(deptPath))` 改成 `if (false)`。用 `员工-重名.xlsx` 运行（赵六那一行的部门写的是 `销售部`），模拟接口实测：

```
第 2 行 lisi 李四：已修改，部门不变
第 3 行 zhaoliu 赵六：已修改，部门 华东区（3）、华东区/销售部（4） → 销售部（2）
第 4 行 wangwu 王五：已修改，部门不变
汇总：新增 0 人，修改 3 人，新建部门 0 个，跳过 0 行，失败 0 行
```

赵六被从华东区挪到了公司下面的销售部，结果写着「已修改」，汇总里一个跳过、一个失败都没有。填表的人十有八九是想写「华东区/销售部」。保留检查时，这一行是：

```
第 3 行 zhaoliu 赵六：跳过，「销售部」分不清是哪个部门：销售部、华东区/销售部。请写完整路径，一级部门写成「示例科技有限公司/销售部」
```

### 改坏 3：每次都传 department

把第 ⑦ 段的 `bool deptChanged = !exists || !nowDepts!.SetEquals(new[] { deptId });` 改成 `bool deptChanged = true;`，用 `员工.xlsx` 运行，再读一次王五（模拟接口实测）：

```
第 4 行 wangwu 王五：已修改，部门 华东区（3） → 华东区（3）
……
核对 wangwu：status=1 mobile=13800000003 department=[3] is_leader_in_dept=[0]
```

部门「从华东区换成华东区」，看着没变，可是 `is_leader_in_dept` 从 `[1]` 变成了 `[0]`：王五不再是华东区的负责人。表格里根本没有负责人这一列，同步一次就把它清掉了。改回去。

## 40.8 多种表格实测

本教程 `code/ch40/` 下准备了几份表格，每份测一种情况。运行时把它复制到项目文件夹 `D:\wecom-study\Ch40Demo`、改名为 `员工.xlsx`（覆盖原来那份），再 `dotnet run`；编译时会自动复制到输出文件夹。手上没有这些文件，就照每一节的表格在 Excel 里新建，第 1 行写标题 `员工ID、姓名、手机号、部门名称`。

全部是模拟接口实测，每次模拟接口都从初始数据开始。在真实企业里，上一次运行做的修改会留下来（比如周八已经新增过），再运行时结果会和下面不同。

### 重名：员工-重名.xlsx

| 员工ID | 姓名 | 手机号 | 部门名称 |
|---|---|---|---|
| lisi | 李四 | 13800000002 | 示例科技有限公司/销售部 |
| zhaoliu | 赵六 | 13800000004 | 销售部 |
| wangwu | 王五 | 13800000003 | 华东区 |

```
第 2 行 lisi 李四：已修改，部门不变
第 3 行 zhaoliu 赵六：跳过，「销售部」分不清是哪个部门：销售部、华东区/销售部。请写完整路径，一级部门写成「示例科技有限公司/销售部」
第 4 行 wangwu 王五：已修改，部门不变
汇总：新增 0 人，修改 2 人，新建部门 0 个，跳过 1 行，失败 0 行
提示：修改的人里有 2 人填了手机号。已激活的成员，接口不会改他的手机号，也不报错（第 18 章 18.6）
企业微信里有、表格里没有的 2 人没有改动（第 41 章处理）
```

`华东区` 也只写了一个名字，但没有别的部门叫华东区，照常处理。赵六那一行没有调任何接口。

### 新部门：员工-新部门.xlsx

| 员工ID | 姓名 | 手机号 | 部门名称 |
|---|---|---|---|
| zhouba | 周八 | 13900000006 | 华东区/客服部 |
| wujiu | 吴九 | 13900000009 | 华南区/销售部/一组 |
| zhengshi | 郑十 | 13900000010 | 华南区/销售部 |

```
    新建部门 华东区/客服部，ID 5
第 2 行 zhouba 周八：已新增，部门 华东区/客服部（5）
    新建部门 华南区，ID 6
    新建部门 华南区/销售部，ID 7
    新建部门 华南区/销售部/一组，ID 8
第 3 行 wujiu 吴九：已新增，部门 华南区/销售部/一组（8）
第 4 行 zhengshi 郑十：已新增，部门 华南区/销售部（7）
汇总：新增 3 人，修改 0 人，新建部门 4 个，跳过 0 行，失败 0 行
新建的部门：华东区/客服部（ID 5）
新建的部门：华南区（ID 6）
新建的部门：华南区/销售部（ID 7）
新建的部门：华南区/销售部/一组（ID 8）
企业微信里有、表格里没有的 5 人没有改动（第 41 章处理）
```

模拟接口收到的 `department/create` 请求体依次是（`SHOWMOCK=1` 实测，中文已还原）：

```
{"name":"客服部","parentid":3}
{"name":"华南区","parentid":1}
{"name":"销售部","parentid":6}
{"name":"一组","parentid":7}
```

几点注意：

- 每个新部门的 `parentid` 都是上一级刚拿到的 ID；
- 第 4 行郑十的 `华南区/销售部` 在第 3 行已经建好，直接查到，没有再建；
- 新建的「华南区/销售部」和原来的两个「销售部」同名，但上级不同，企业微信允许；
- 请求体里没写 `id`，部门 ID 由企业微信生成（文档 90205）。模拟接口按「现有最大 ID + 1」生成，所以是 5、6、7、8；真实企业生成的 ID 是多少，⚠️ 未实机验证，以返回的 `id` 为准。

### 手机号重复：员工-手机号重复.xlsx

| 员工ID | 姓名 | 手机号 | 部门名称 | 说明 |
|---|---|---|---|---|
| zhouba | 周八 | 13800000002 | 华东区 | 新员工，手机号和李四一样 |
| wangwu | 王五 | 13800000004 | 华东区 | 手机号改成了赵六的 |
| zhangsan | 张三 | 13900000001 | 示例科技有限公司/销售部 | 已激活，换了新手机号 |

```
第 2 行 zhouba 周八：新增失败，60104 mobile existed
第 3 行 wangwu 王五：修改失败，60104 mobile existed
第 4 行 zhangsan 张三：已修改，部门 示例科技有限公司（1）、销售部（2） → 销售部（2）
汇总：新增 0 人，修改 1 人，新建部门 0 个，跳过 0 行，失败 2 行
提示：修改的人里有 1 人填了手机号。已激活的成员，接口不会改他的手机号，也不报错（第 18 章 18.6）
企业微信里有、表格里没有的 3 人没有改动（第 41 章处理）
```

- 60104 新增、修改都会遇到。一个手机号在企业里只能属于一个人，**整行失败**：王五的姓名也没改成，因为一次 `user/update` 要么全成功、要么全失败（⚠️ 模拟接口的表现，真实企业是否同样整次拒绝，未实机验证）。
- 张三那一行「已修改」，但手机号其实没变（40.6 实测）。汇总里的提示就是为这种情况写的。

### 空行和格式问题：员工-空行.xlsx

| 行 | 员工ID | 姓名 | 手机号 | 部门名称 | 说明 |
|---|---|---|---|---|---|
| 2 | lisi | 李四 | 13800000002 | 示例科技有限公司/销售部 | 正常 |
| 3 | | | | | 整行空 |
| 4 | | 某某 | 13900000099 | 华东区 | 没有员工ID |
| 5 | LiSi | 李四 | 13800000002 | 华东区/销售部 | 和第 2 行是同一个人 |
| 6 | zhouba | 周八 | 13900000006 | | 没有部门 |
| 8–27 | | | | | 只设了黄色底色，没有内容 |

自己建这份文件时，第 3 行整行不填；第 8–27 行选中后设一个填充颜色，不输入内容。

```
第 2 行 lisi 李四：已修改，部门不变
第 4 行  某某：跳过，员工ID、姓名、部门名称都要填
第 5 行 LiSi 李四：跳过，员工ID 和前面的行重复（账号不区分大小写）
第 6 行 zhouba 周八：跳过，员工ID、姓名、部门名称都要填
汇总：新增 0 人，修改 1 人，新建部门 0 个，跳过 3 行，失败 0 行
提示：修改的人里有 1 人填了手机号。已激活的成员，接口不会改他的手机号，也不报错（第 18 章 18.6）
企业微信里有、表格里没有的 4 人没有改动（第 41 章处理）
```

- 第 3 行整行空，`RowsUsed()` 不返回，结果里没有它，也不算跳过；第 8–27 行只有底色，同样不返回（[第 39 章 39.2 节](第39章-用C＃读取Excel.md#392-原理xlsx-文件里装的是什么)）。
- 第 5 行如果不跳过，李四会先被放进部门 2、再被挪进部门 4，结果取决于行的顺序。一个人要在两个部门，写在同一格里用分号隔开（本章练习），不要写两行。
- 新员工不写部门，`user/create` 会把他放进「其他（待设置部门）」（第 17 章），所以部门名称必填。

## 40.9 出错了怎么办

| 现象或 errcode | 出在哪一步 | 原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 「读取部门 N 失败」后程序停止 | `department/get` | 自建应用的可见范围不包括这个部门，或者用了通讯录同步的 token | 自建应用的可见范围设成全公司（第 26 章）；读名称用 `appToken` | 模拟接口不能单独让部门读失败，⚠️ 未实测 |
| 标题行应该是…，实际是… | 打开 Excel | 列的顺序或名称不对 | 按 员工ID、姓名、手机号、部门名称 排列 | ✅ 模拟（第 39 章练习 1 同样的检查） |
| 60104 mobile existed | create / update | 手机号已被别人使用 | 用第 15 章按手机号查出是谁，人工核对 | 模拟接口；⚠️ 真实服务器未实测 |
| 60102 userid existed | create | 账号已存在。本章程序先查了字典，正常不会出现；出现了多半是大小写处理不对（40.7 改坏 1） | 字典用 `OrdinalIgnoreCase` | 模拟接口；⚠️ 真实服务器未实测 |
| 40003 | create | 员工ID 格式不对，比如有中文、以 `_` 开头（第 17 章） | 账号只用字母、数字和 `_-@.` | 模拟接口（第 17 章）；⚠️ 真实服务器未实测 |
| 60008 | department/create | 同一个上级下已经有同名部门。本章程序先查字典，正常不会出现；两个程序同时在建部门时可能出现 | 重新运行一次，第 ① 段会读到新部门 | 模拟接口能返回；⚠️ 本章未触发，真实服务器未实测 |
| 60009 | department/create | 部门名称含有非法字符。文档 90205 写明名称不能包括 `\:*?"<>｜` | 改表格里的部门名称 | ⚠️ 未实测：模拟接口没有检查非法字符 |
| 60004 | department/create | 上级部门不存在 | 本章的上级都是刚查到或刚建好的，正常不会出现 | ⚠️ 未实测 |
| 60111 userid not found | update | 账号在 `user/list_id` 里有，修改时却没了：两次请求之间有人删了他 | 重新运行 | ⚠️ 未实测 |
| 48002 api forbidden | 写入接口 | 写入用了自建应用的 token | 写入一律用 `syncToken` | ⚠️ 未实测 |
| 40014 invalid access_token | 任何接口 | token 不对 | 重新取 | ✅ 真实服务器 |
| 41001 access_token missing | 任何接口 | 网址里没有 access_token | 检查拼写 | ✅ 真实服务器 |

真实服务器的两行是用 curl 带假 access_token 调 `department/create` 实测的：

```
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797439704404102877634553], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
{"errcode":41001,"errmsg":"access_token missing, hint: [1797439705398981683168596], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=41001"}
```

错误码的含义依据官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)，内容已转述。另外，文档 90205 还写了部门最多 15 层、总数不超过 3 万个，2000 人的企业一般碰不到。

---

## 🧱 类比

本章做的事，就是 SQL Server 里的 `MERGE`：

```sql
MERGE Employee AS t
USING ExcelRows AS s ON t.UserId = s.UserId          -- 账号对上（不区分大小写的排序规则）
WHEN MATCHED THEN UPDATE SET Name = s.Name, ...      -- user/update
WHEN NOT MATCHED BY TARGET THEN INSERT (...) ...;    -- user/create
-- 没有 WHEN NOT MATCHED BY SOURCE：表格里没有的人不动（第 41 章才处理）
```

| SQL | 本章的 C# |
|---|---|
| `ON t.UserId = s.UserId` | `currentDepts.TryGetValue(userId, …)`，字典用 `OrdinalIgnoreCase`，像 `Chinese_PRC_CI_AS` 这种不区分大小写的排序规则 |
| 部门名称换成 `DeptId` | `JOIN Dept ON 完整路径 = s.DeptPath`；`Dept` 表里没有就先 `INSERT` 一条部门 |
| `MERGE` 的 `OUTPUT $action` | 每行输出「已新增 / 已修改」 |
| 整条 `MERGE` 是一个事务 | **没有事务**。每行单独调接口，第 3 行失败不影响第 2 行已经改好的，也撤销不了 |

最后一行是最大的不同。数据库里一条语句要么全成功要么全回滚；这里改了就是改了，所以要逐行报告，失败的改好表格再运行一次。程序可以放心重复运行：已经改好的行再运行一次，结果相同。

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 有人被放进了错误的「销售部」，结果却显示「已修改」 | 只写了一个名字，程序猜了（40.7 改坏 2） | 只写一个名字而有重名时跳过；一级部门写成「公司名/部门名」 |
| 部门负责人的身份每同步一次就没了 | 每次都传 `department`，`is_leader_in_dept` 被清零（40.7 改坏 3） | 部门没变就不传；部门变了时负责人要在后台重新设，或在表格里加一列自己处理 |
| 一个人原来在两个部门，同步以后只剩一个 | `department` 整体替换，表格每格只写了一个部门（40.6 的张三、赵六） | 表格里写全，用分号隔开（练习） |
| 企业里多了几个奇怪的部门，比如「华东区/消售部」 | 部门名称写错了字，程序按「不存在的部门」新建了 | 看汇总里的「新建的部门」；第一次运行前先用第 1 步核对路径；建错的用第 31 章删除 |
| 表格写的是某个部门，人却进了另一个部门，也不报错 | 部门名称里本身带 `/`。`/` 不在部门名称的禁用字符里（第 29 章 29.8 改坏 3），根部门下如果有一个部门就叫「华东区/销售部」，它的完整路径和华东区下的销售部一模一样，字典里后放进去的覆盖先放的，其中一个部门用路径永远找不到（模拟接口实测） | 部门名称里不要用 `/`；第一次运行前用第 1 步列出全部路径，发现名称里带 `/` 的部门先在后台改名 |
| 表格里写 `ZhaoLiu`，结果 60102 | 判断账号时区分了大小写（40.7 改坏 1） | `StringComparer.OrdinalIgnoreCase` |
| 显示「已修改」，手机号却没变 | 成员已激活，手机号要本人改（第 18 章 18.6） | 看汇总提示；需要时用 `user/get` 核对 |
| 手机号为空的人，原来的手机号被清掉了 | 把空字符串也放进了请求体 | 有值才放（`JsonObject`） |
| 新员工收到了邀请短信 | `user/create` 的 `to_invite` 默认是 true | 测试时写 `to_invite = false` |

## 🎯 动手练习

### 练习：一个人在几个部门，用分号隔开

在第 2 步的基础上改：「部门名称」一格里可以写几个完整路径，用英文分号 `;` 或中文分号 `；` 隔开，前后空格忽略。每个部门照样做「分不清」检查和自动新建；部门集合和现在完全一样时不传 `department`。

用本教程的 `code/ch40/员工-多部门.xlsx` 测试：

| 员工ID | 姓名 | 手机号 | 部门名称 |
|---|---|---|---|
| zhangsan | 张三 | 13800000001 | 示例科技有限公司;示例科技有限公司/销售部 |
| zhaoliu | 赵六 | 13800000004 | 华东区; 华东区/销售部 |
| zhouba | 周八 | 13900000006 | 示例科技有限公司/销售部;华东区/销售部 |

**验收标准**：

- 张三、赵六输出 `已修改，部门不变`，请求体里没有 `department`；修改后张三还是部门 2 的负责人（`is_leader_in_dept` 是 `[0,1]`）；
- 周八输出 `已新增，部门 销售部（2）、华东区/销售部（4）`，请求体里 `"department":[2,4]`；
- 一格里有一个部门分不清，整行跳过，不能只放进其中一部分部门；
- 用第 2 步的 `员工.xlsx`（每格一个部门）运行，结果和第 2 步一样。

提示：`Split(new[] { ';', '；' }, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)`；`HashSet.SetEquals` 可以直接和 `List<int>` 比；`new JsonArray(…)` 要的是 `JsonNode` 数组，`int` 要先转成 `(JsonNode)`。

卡住了看文末参考答案。

## 📌 一句话总结

部门按完整路径换 ID，缺的逐级建；账号查 list_id，有就改、没有就加。

## 下一章

表格里没有的人，本章一个都没动。第 41 章 [以表格为准：表格里没有的人自动禁用](第41章-以表格为准：表格里没有的人自动禁用.md)：找出企业微信里有、表格里没有的人，列出名单让你确认，再禁用。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习参考答案

思路：和第 2 步只差第 ⑤–⑧ 段。一格拆成几条路径，先全部检查一遍「分不清」，都没问题再逐个 `ResolveDept`，得到部门 ID 列表；比较时用集合，和书写顺序无关。`华东区` 和 `示例科技有限公司/华东区` 是同一个部门，加进列表前去重。

```csharp
// Ch40Demo\Program.cs（练习参考答案：一个人填多个部门，用分号隔开）
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using ClosedXML.Excel;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";    // 取 ID、写入（user/create、user/update、department/create）用它
string appSecret = "自建应用的Secret";       // 读部门名称（department/get）用它

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// ① 部门：和第 1 步一样，建「完整路径 → 部门 ID」字典
var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
var parentOf = new Dictionary<int, int>();
foreach (var d in list["department_id"]!.AsArray())
    parentOf[(int)d!["id"]!] = (int)d["parentid"]!;

var deptNames = new Dictionary<int, string>();
foreach (int id in parentOf.Keys)
{
    var dj = await http.GetFromJsonAsync<JsonNode>($"department/get?access_token={appToken}&id={id}");
    if ((int)dj!["errcode"]! != 0) { Console.WriteLine($"读取部门 {id} 失败：{dj.ToJsonString()}"); return; }
    deptNames[id] = (string)dj["department"]!["name"]!;
}

int rootId = parentOf.First(p => p.Value == 0).Key;
string rootName = deptNames[rootId];
string FullPath(int id) =>
    id == rootId ? rootName
    : parentOf[id] == rootId ? deptNames[id]
    : FullPath(parentOf[id]) + "/" + deptNames[id];
string Show(int id) => $"{FullPath(id)}（{id}）";   // 输出时带上 ID，两个「销售部」才分得清

var pathToId = new Dictionary<string, int> { [rootName] = rootId };
foreach (int id in parentOf.Keys.Where(id => id != rootId))
{
    pathToId[FullPath(id)] = id;
    pathToId[rootName + "/" + FullPath(id)] = id;
}
var deepNames = parentOf.Keys.Where(id => id != rootId && parentOf[id] != rootId)
    .Select(id => deptNames[id]).ToHashSet();

// ② 账号集合和每个人现在在哪些部门：只用 user/list_id（第 13 章），不逐个调 user/get
//    账号不区分大小写（第 17 章），所以字典用 OrdinalIgnoreCase
var resp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }
if (((string?)page["next_cursor"] ?? "") != "")
    Console.WriteLine("注意：还有记录没有取到，本程序只适用于记录不超过 10000 条的企业");
var currentDepts = new Dictionary<string, HashSet<int>>(StringComparer.OrdinalIgnoreCase);
foreach (var x in page["dept_user"]!.AsArray())
{
    string uid = (string)x!["userid"]!;
    if (!currentDepts.ContainsKey(uid)) currentDepts[uid] = new HashSet<int>();
    currentDepts[uid].Add((int)x["department"]!);
}

// ③ 打开 Excel，先核对标题行（第 39 章练习 1）
using var workbook = new XLWorkbook("员工.xlsx");
var sheet = workbook.Worksheet(1);
string[] expected = { "员工ID", "姓名", "手机号", "部门名称" };
var header = Enumerable.Range(1, 4).Select(c => sheet.Cell(1, c).GetString().Trim()).ToArray();
if (!header.SequenceEqual(expected))
{
    Console.WriteLine($"标题行应该是 {string.Join("、", expected)}，实际是 {string.Join("、", header)}");
    return;
}

int created = 0, updated = 0, skipped = 0, failed = 0, mobileSent = 0;
var newDepts = new List<string>();
var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

// ④ 逐行处理
foreach (var row in sheet.RowsUsed().Skip(1))
{
    string userId = row.Cell(1).GetString().Trim();
    string name = row.Cell(2).GetString().Trim();
    string mobile = row.Cell(3).GetString().Trim();
    string deptPath = row.Cell(4).GetString().Trim();
    string head = $"第 {row.RowNumber()} 行 {userId} {name}：";

    if (userId == "" || name == "" || deptPath == "")
    {
        skipped++; Console.WriteLine(head + "跳过，员工ID、姓名、部门名称都要填"); continue;
    }
    if (!seen.Add(userId))
    {
        skipped++; Console.WriteLine(head + "跳过，员工ID 和前面的行重复（账号不区分大小写）"); continue;
    }

    // ⑤ 一格里可以写几个部门，用分号隔开。中文分号也认，前后空格去掉，写重复的只算一次
    var paths = deptPath.Split(new[] { ';', '；' }, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
        .Distinct().ToList();

    // ⑥ 先检查每个部门写得清不清楚，有一个分不清，整行跳过（不能只放进一部分部门）
    var unclear = paths.FirstOrDefault(p => !p.Contains('/') && deepNames.Contains(p));
    if (unclear != null)
    {
        var candidates = pathToId.Keys.Where(k => !k.StartsWith(rootName + "/") && k.Split('/')[^1] == unclear);
        skipped++;
        Console.WriteLine(head + $"跳过，「{unclear}」分不清是哪个部门：{string.Join("、", candidates)}。"
            + $"请写完整路径，一级部门写成「{rootName}/{unclear}」");
        continue;
    }

    // ⑦ 逐个换成部门 ID，没有的部门一级一级建；有一个建不了，整行算失败
    var deptIds = new List<int>();
    string deptError = "";
    foreach (var p in paths)
    {
        var (id, error) = await ResolveDept(p);
        if (id == 0) { deptError = error; break; }
        if (!deptIds.Contains(id)) deptIds.Add(id);   // 「华东区」和「示例科技有限公司/华东区」是同一个部门
    }
    if (deptError != "") { failed++; Console.WriteLine(head + deptError); continue; }

    // ⑧ 部门集合和现在一样就不传 department，原来的负责人身份和排序都保留
    bool exists = currentDepts.TryGetValue(userId, out var nowDepts);
    var body = new JsonObject { ["userid"] = userId, ["name"] = name };
    if (mobile != "") body["mobile"] = mobile;
    bool deptChanged = !exists || !nowDepts!.SetEquals(deptIds);
    if (deptChanged) body["department"] = new JsonArray(deptIds.Select(id => (JsonNode)id).ToArray());
    if (!exists) body["to_invite"] = false;

    string api = exists ? "user/update" : "user/create";
    var r = await (await http.PostAsJsonAsync($"{api}?access_token={syncToken}", body)).Content.ReadFromJsonAsync<JsonNode>();
    int errcode = (int)r!["errcode"]!;
    if (errcode != 0)
    {
        failed++;
        Console.WriteLine(head + $"{(exists ? "修改" : "新增")}失败，{errcode} {((string)r["errmsg"]!).Split(',')[0]}");
        continue;
    }

    if (!exists) { created++; Console.WriteLine(head + $"已新增，部门 {string.Join("、", deptIds.Select(Show))}"); continue; }
    updated++;
    if (mobile != "") mobileSent++;
    Console.WriteLine(head + "已修改，" + (deptChanged
        ? $"部门 {string.Join("、", nowDepts!.Select(Show))} → {string.Join("、", deptIds.Select(Show))}"
        : "部门不变"));
}

// ⑧ 汇总
Console.WriteLine($"汇总：新增 {created} 人，修改 {updated} 人，新建部门 {newDepts.Count} 个，跳过 {skipped} 行，失败 {failed} 行");
foreach (var nd in newDepts) Console.WriteLine("新建的部门：" + nd);
if (mobileSent > 0)
    Console.WriteLine($"提示：修改的人里有 {mobileSent} 人填了手机号。已激活的成员，接口不会改他的手机号，也不报错（第 18 章 18.6）");
int untouched = currentDepts.Keys.Count(k => !seen.Contains(k));
Console.WriteLine($"企业微信里有、表格里没有的 {untouched} 人没有改动（第 41 章处理）");

// 完整路径 → 部门 ID。路径里没有的部门，从上往下一级一级调 department/create（第 29 章）
async Task<(int Id, string Error)> ResolveDept(string path)
{
    var parts = path.Split('/', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ToList();
    if (parts.Count > 0 && parts[0] == rootName) parts.RemoveAt(0);   // 开头写了公司名的，去掉
    int parent = rootId;
    string soFar = "";
    foreach (var part in parts)
    {
        soFar = soFar == "" ? part : soFar + "/" + part;
        if (pathToId.TryGetValue(soFar, out int id)) { parent = id; continue; }

        var cr = await (await http.PostAsJsonAsync($"department/create?access_token={syncToken}",
            new { name = part, parentid = parent })).Content.ReadFromJsonAsync<JsonNode>();
        if ((int)cr!["errcode"]! != 0)
            return (0, $"新建部门「{soFar}」失败，{cr["errcode"]} {((string)cr["errmsg"]!).Split(',')[0]}");

        int newId = (int)cr["id"]!;
        parentOf[newId] = parent;   // 记下新部门，后面的行和 FullPath 都能用上
        deptNames[newId] = part;
        pathToId[soFar] = newId;
        pathToId[rootName + "/" + soFar] = newId;
        if (parent != rootId) deepNames.Add(part);
        newDepts.Add($"{soFar}（ID {newId}）");
        Console.WriteLine($"    新建部门 {soFar}，ID {newId}");
        parent = newId;
    }
    return (parent, "");
}
```

模拟接口实测输出（`员工-多部门.xlsx`，最后两行是临时加的 `user/get` 核对）：

```
第 2 行 zhangsan 张三：已修改，部门不变
第 3 行 zhaoliu 赵六：已修改，部门不变
第 4 行 zhouba 周八：已新增，部门 销售部（2）、华东区/销售部（4）
汇总：新增 1 人，修改 2 人，新建部门 0 个，跳过 0 行，失败 0 行
提示：修改的人里有 2 人填了手机号。已激活的成员，接口不会改他的手机号，也不报错（第 18 章 18.6）
企业微信里有、表格里没有的 3 人没有改动（第 41 章处理）
核对 zhangsan：status=1 mobile=13800000001 department=[1,2] is_leader_in_dept=[0,1]
核对 wangwu：status=1 mobile=13800000003 department=[3] is_leader_in_dept=[1]
```

模拟接口收到的写入请求：

```
POST user/update {"userid":"zhangsan","name":"\u5F20\u4E09","mobile":"13800000001"}
POST user/update {"userid":"zhaoliu","name":"\u8D75\u516D","mobile":"13800000004"}
POST user/create {"userid":"zhouba","name":"\u5468\u516B","mobile":"13900000006","department":[2,4],"to_invite":false}
```

张三、赵六的部门和企业微信里一样，没有传 `department`，张三部门 2 负责人的身份保留了。和 40.6 第 2 步的结果比一比：那里张三只剩部门 2，负责人身份也没了。

用 `员工.xlsx` 运行，输出和第 2 步逐字相同；用 `员工-重名.xlsx` 运行，赵六那一行同样被跳过（都是模拟接口实测）。

一个人在几个部门时，主部门（`main_department`）本程序不管。修改时不传，企业微信保留原来的主部门；原来的主部门不在新的部门列表里时，模拟接口改成列表里的第一个，⚠️ 真实企业怎样处理未实机验证。
