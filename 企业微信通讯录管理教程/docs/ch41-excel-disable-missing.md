# 第 41 章 以表格为准：表格里没有的人自动禁用

## 这一章解决什么问题

第 40 章按人事的表格新增、修改了成员，但表格里**没有**的人一个都没动。这些人多半是离职了，人事名单里已经删掉，企业微信里还在，还能登录。这一章把「以表格为准」做完整：找出企业微信里有、表格里没有的人，**先列出名单让你输入 y 确认**，再用第 19 章的 `enable = 0` 禁用他们。

## 开始之前

- 前面几章你已经会了：
  - 第 13 章：`user/list_id` 取全部账号；
  - 第 19 章：`user/update` 传 `enable = 0` 禁用、`enable = 1` 启用，`user/get` 的 `status` 是 2 表示已禁用；
  - 第 20 章：删除前让操作的人输入 y 确认；
  - 第 39 章：ClosedXML 读 Excel；
  - 第 40 章：账号不区分大小写，集合用 `StringComparer.OrdinalIgnoreCase`。
- 两个 Secret 各换一个 access_token（和第 27、40 章一样）：取账号、禁用用通讯录同步的；读姓名和状态（`user/get`）用自建应用的（文档 [通讯录同步接口调整](https://developer.work.weixin.qq.com/document/path/96079)，内容已转述）。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK，项目里装好 ClosedXML 0.105.1（第 39 章 39.3）。
- 本章预计用时：60 分钟。

本章的新概念有两个：**集合差**（set difference，A 里有、B 里没有的元素），**受保护名单**（无论如何都不处理的账号）。

禁用以后这个人处于什么状态、怎样重新启用、禁用和删除的完整对比，第 19 章 19.4–19.6 已经讲过，本章不重复，用到时指过去。

> ⚠️ 本章的程序会真的禁用成员，被禁用的人马上登录不了企业微信。第一次在真实企业里运行，先用一份**只少一个测试账号**的表格，确认名单对了再用真实名单。

---

## 41.1 这个功能是做什么的

**白话定义**：把企业微信的全部账号和表格里的员工ID 各放进一个集合，相减，得到「企业微信里有、表格里没有」的人。去掉受保护的人和已经禁用的人，把剩下的名单列出来；你输入 y，就逐个禁用。

**用在什么场景**：

| 场景 | 说明 |
|---|---|
| 每月按人事名单同步：先跑第 40 章，再跑本章 | 人事名单里删掉的离职员工，企业微信里自动禁用 |
| 刚接手一个企业微信，通讯录里有很多不认识的人 | 拿到人事的在职名单，先只运行第 1 步，看看多出来的是谁 |
| 审计：谁还能登录企业微信 | 第 1 步的名单就是「不在在职名单里、却还没被禁用」的人 |

**什么时候不该用它**：

| 情况 | 应该用什么 |
|---|---|
| 表格只是一部分人（某个部门、某次入职的名单） | **不要用**。不在这份表格里的其他人，全都会出现在名单上 |
| 只禁用一两个已知的人 | 第 19 章练习 2，直接按账号禁用 |
| 确定以后不再需要这些账号，要腾出名额 | 交接完以后用第 20、21 章删除。帮助中心只写了删除会释放名额（第 19 章 19.4） |
| 想让文件里没有的人自动**删除** | 第 44 章的全量覆盖 `batch/replaceuser` 会这样做，那一章专门讲怎样防止误删 |

## 41.2 原理：集合差

![表格里没有的人 = 企业微信的账号集合 − 表格的账号集合](images/ch41-01-集合差.png)

示例企业有 5 个人。本章的表格 `员工-在职.xlsx` 只有 3 行：

| 员工ID | 姓名 | 手机号 | 部门名称 |
|---|---|---|---|
| wangwu | 王五 | 13800000003 | 华东区 |
| ZhaoLiu | 赵六 | 13800000004 | 华东区/销售部 |
| zhouba | 周八 | 13900000006 | 华东区/销售部 |

两个集合放在一起看：

| 账号 | 企业微信里 | 表格里 | 结论 |
|---|---|---|---|
| zhangsan | 有 | 没有 | 表格里没有，但他是管理员（受保护），不禁用 |
| lisi | 有 | 没有 | **禁用** |
| sunqi | 有 | 没有 | **禁用**；如果他已经是禁用，就不再处理 |
| wangwu | 有 | 有 | 不动 |
| zhaoliu | 有 | 有（写成 `ZhaoLiu`） | 不动。账号不区分大小写 |
| zhouba | 没有 | 有 | 本章不管。他是新人，应该先运行第 40 章新增 |

C# 里两个 `HashSet<string>` 做集合差，一行就够：`inWecom.Where(id => !inExcel.Contains(id))`。`HashSet` 也有 `ExceptWith` 方法，但它会直接改掉原来的集合，本章后面还要用 `inWecom`，所以用 `Where`。

### 为什么禁用，不删除

| | 禁用 | 删除 |
|---|---|---|
| 表格漏了一个在职的人 | 他登录不了，找过来，`enable = 1` 恢复，部门、职务等成员信息和日志都还在（第 19 章 19.4） | 账号、资料、记录都没了，重新加进来等于新人 |
| 能不能撤销 | 能（第 19 章 19.5） | 不能（第 19 章 19.6） |

表格是人编辑的，漏一行、删错一行都很正常。程序按表格自动处理时，**选可以撤销的操作**。真正要删除，等交接完、确认不再需要，再单独用第 20、21 章去做。

## 41.3 原理：禁用之前的四道关

![一个人被禁用之前，要过四道关](images/ch41-02-禁用前的四道关.png)

### 第 1 关：表格读到人了吗

如果文件选错了、工作表不对、员工ID 不在第 1 列，读到的集合是空的。空集合做集合差，结果是**全公司所有人**。所以表格里一个员工ID 都没读到，程序直接停（41.7 改坏 3 看不停的后果）。

`user/list_id` 的 `next_cursor` 不为空（账号没取全）时也停。第 13 章里遇到这种情况只是提示一下，这里要据此禁用人，名单必须完整。

### 第 2 关：受保护名单

有两种人不能被这个程序禁用：

| 谁 | 为什么 |
|---|---|
| 运行程序的管理员本人 | 管理员的账号不一定在人事的表格里（比如外包的 IT 人员）。被禁用的人登录不了这家企业（第 19 章 19.4），管理员把自己禁用了，可能连管理后台都进不去（⚠️ 未实机验证） |
| 企业的创建人 | 帮助中心写明创建人不能被禁用（第 19 章 19.4）。接口调用会返回什么错误码，文档没写（⚠️ 未核实） |

**接口查不出谁是创建人、谁是管理员**：`user/get` 的返回里没有这样的字段（核对了官方文档 [读取成员](https://developer.work.weixin.qq.com/document/path/90196)，返回字段里没有「创建者」）。所以只能把这些账号写在程序开头的 `protectedIds` 里。示例企业假设张三是管理员。

### 第 3 关：已经禁用的人怎么判断

`user/list_id` 只给账号和部门，看不出谁被禁用了。有两种做法：

| 做法 | 好处 | 坏处 |
|---|---|---|
| A. 用自建应用的 token 调 `user/get`，`status` 是 2 的跳过 | 名单上有姓名和状态，确认时认得出是谁；已禁用的人不会被重复禁用，汇总的人数是真正新禁用的人数 | 多一个 Secret；名单上每人多一次请求 |
| B. 不读状态，直接对所有人传 `enable = 0` | 只要通讯录同步一个 Secret；禁用已禁用的人模拟接口照样返回 `updated`（第 19 章 19.9） | 名单上只有账号，确认时看不出是谁；每次运行都把以前禁用过的人再禁用一遍，每一次都记进管理端操作日志（第 19 章 19.4） |

本章选 **A**。理由是确认这一步：名单上只有 `lisi`、`sunqi` 这样的账号，操作的人很难判断对不对，有了姓名和「已激活 / 未激活」才看得出来。请求也不多，只为差集里的几个人读详情，不是全公司。

读详情失败（比如这个人不在自建应用的可见范围里）时，状态不知道，照样列进名单，标「读不到姓名和状态」，由你在确认时决定。

### 第 4 关：输入 y

和第 20 章一样，先把完整名单列出来，再问一次。只有输入 `y` 或 `Y` 才继续；直接回车、输入 `n`、输入 `yes`、没有输入（比如被别的程序调用时），都算取消。宁可多取消一次，也不能误禁用。

## 41.4 整个流程

```mermaid
graph TB
    A["读员工.xlsx<br/>员工ID 放进集合"] --> B{"读到人了？"}
    B -- 没有 --> Z["停止"]
    B -- 有 --> C["user/list_id<br/>企业微信账号集合"]
    C --> D["集合差：企业微信有、<br/>表格没有"]
    D --> E["去掉受保护的人<br/>user/get 读状态，去掉已禁用"]
    E --> F["列出名单<br/>输入 y 确认"]
    F -- 不是 y --> Y["取消，什么都不改"]
    F -- y --> G["逐个 user/update<br/>enable = 0"]
    G --> H["再读 status 核对<br/>汇总"]
```

## 41.5 第 1 步：只列出名单，不改任何东西

先写一个只读的版本。它不调任何写接口，在真实企业里可以放心运行，看看名单对不对。

### 建项目

```
PS D:\wecom-study> dotnet new console -n Ch41Demo
PS D:\wecom-study> cd Ch41Demo
PS D:\wecom-study\Ch41Demo> dotnet add package ClosedXML --version 0.105.1
```

把 `员工-在职.xlsx` 复制到项目文件夹，**改名为 `员工.xlsx`**，`.csproj` 里加上「复制到输出目录」（第 39 章 39.3）。完整的 `Ch41Demo.csproj`：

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

⚠️ VS 界面操作未实机验证。

### 代码

```csharp
// Ch41Demo\Program.cs（第 1 步：找出企业微信里有、表格里没有的人，只列出来，不改任何东西）
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using ClosedXML.Excel;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";    // 取全部账号（user/list_id）用它
string appSecret = "自建应用的Secret";       // 读姓名和状态（user/get）用它

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// ① 表格里的员工ID。账号不区分大小写，集合也不区分（第 40 章 40.3）
var inExcel = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
using (var workbook = new XLWorkbook("员工.xlsx"))
{
    foreach (var row in workbook.Worksheet(1).RowsUsed().Skip(1))
    {
        string userId = row.Cell(1).GetString().Trim();
        if (userId != "") inExcel.Add(userId);
    }
}
// 一个人都没读到，多半是文件或工作表不对。这时继续下去，全公司的人都会出现在名单里
if (inExcel.Count == 0) { Console.WriteLine("表格里一个员工ID 都没有读到，程序停止"); return; }

// ② 企业微信里的全部账号（第 13 章）
var resp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }
if (((string?)page["next_cursor"] ?? "") != "")
{
    // 账号没取全，算出来的名单就不完整。这一章要据此禁用人，宁可停下
    Console.WriteLine("还有记录没有取到，本程序只适用于记录不超过 10000 条的企业");
    return;
}
var inWecom = page["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!)
    .ToHashSet(StringComparer.OrdinalIgnoreCase);

// ③ 集合差：企业微信里有、表格里没有
var missing = inWecom.Where(id => !inExcel.Contains(id)).ToList();
Console.WriteLine($"表格 {inExcel.Count} 人，企业微信 {inWecom.Count} 人，企业微信里有、表格里没有的 {missing.Count} 人：");

// ④ 只为这几个人读详情，拿到姓名和状态，名单才看得懂
foreach (var userId in missing)
{
    var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
    if ((int)u!["errcode"]! != 0) { Console.WriteLine($"  {userId}\t（读不到详情：{u["errcode"]}）"); continue; }
    Console.WriteLine($"  {userId}\t{u["name"]}\tstatus={u["status"]}（{StatusText((int)u["status"]!)}）");
}

// 反过来：表格里有、企业微信里没有的，先运行第 40 章新增
var notInWecom = inExcel.Where(id => !inWecom.Contains(id)).ToList();
if (notInWecom.Count > 0)
    Console.WriteLine($"表格里有、企业微信里没有的 {notInWecom.Count} 人（请先运行第 40 章的程序）：{string.Join("、", notInWecom)}");

static string StatusText(int status) => status switch
{
    1 => "已激活",
    2 => "已禁用",
    4 => "未激活",
    5 => "退出企业",
    _ => "未知",
};
```

### 运行结果（模拟接口实测）

```
表格 3 人，企业微信 5 人，企业微信里有、表格里没有的 3 人：
  zhangsan	张三	status=1（已激活）
  lisi	李四	status=4（未激活）
  sunqi	孙七	status=1（已激活）
表格里有、企业微信里没有的 1 人（请先运行第 40 章的程序）：zhouba
```

模拟接口收到的请求（`SHOWMOCK=1` 实测，access_token 省略）：

```
POST user/list_id {"limit":10000}
GET  user/get?userid=zhangsan
GET  user/get?userid=lisi
GET  user/get?userid=sunqi
```

只为差集里的 3 个人调了 `user/get`，没有任何写入请求。

⚠️ 真实企业的成功输出未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `new HashSet<string>(StringComparer.OrdinalIgnoreCase)` | 表格里的 `ZhaoLiu` 和企业微信里的 `zhaoliu` 算同一个元素 |
| `if (userId != "") inExcel.Add(userId);` | 员工ID 为空的行不算。重复的员工ID，`HashSet` 自己去重 |
| `using (var workbook = …) { … }` | 读完员工ID 就关文件。后面要调很多接口，没必要一直占着文件 |
| `.ToHashSet(StringComparer.OrdinalIgnoreCase)` | `user/list_id` 里同一个人在几个部门就有几条记录（第 13 章），放进 `HashSet` 顺便去重 |
| `inWecom.Where(id => !inExcel.Contains(id))` | 集合差。`HashSet.Contains` 是按哈希查的，2000 人也是瞬间完成，和 SQL 里有索引的 `NOT EXISTS` 一样 |
| `notInWecom` | 反方向的差集。本章不处理，只提示 |

## 41.6 第 2 步：确认后禁用

`Program.cs` 整个替换成：

```csharp
// Ch41Demo\Program.cs（第 2 步：列出名单，输入 y 确认后禁用表格里没有的人）
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using ClosedXML.Excel;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";    // 取全部账号、禁用（user/update）用它
string appSecret = "自建应用的Secret";       // 读姓名和状态（user/get）用它

// 不管表格里有没有，都不禁用的人：运行程序的管理员本人、企业的创建人。
// 接口查不出谁是创建人（user/get 没有这个字段），自己写在这里，账号不区分大小写
var protectedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "zhangsan" };

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// ① 表格里的员工ID（和第 1 步一样）
var inExcel = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
using (var workbook = new XLWorkbook("员工.xlsx"))
{
    foreach (var row in workbook.Worksheet(1).RowsUsed().Skip(1))
    {
        string userId = row.Cell(1).GetString().Trim();
        if (userId != "") inExcel.Add(userId);
    }
}
if (inExcel.Count == 0) { Console.WriteLine("表格里一个员工ID 都没有读到，程序停止"); return; }

// ② 企业微信里的全部账号
var resp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }
if (((string?)page["next_cursor"] ?? "") != "") { Console.WriteLine("还有记录没有取到，程序停止"); return; }
var inWecom = page["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!)
    .ToHashSet(StringComparer.OrdinalIgnoreCase);

// ③ 集合差，再逐个读状态，分成三种：受保护的、已经禁用的、要禁用的
var toDisable = new List<string>();
Console.WriteLine("企业微信里有、表格里没有的人：");
foreach (var userId in inWecom.Where(id => !inExcel.Contains(id)))
{
    if (protectedIds.Contains(userId)) { Console.WriteLine($"  {userId}\t受保护（管理员或创建人），不禁用"); continue; }

    var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
    if ((int)u!["errcode"]! != 0)
    {
        // 读不到详情（比如不在自建应用的可见范围里），状态不知道，照样列进名单，由你决定
        Console.WriteLine($"  {userId}\t（读不到姓名和状态：{u["errcode"]}）\t→ 将禁用");
        toDisable.Add(userId);
        continue;
    }
    if ((int)u["status"]! == 2) { Console.WriteLine($"  {userId}\t{u["name"]}\t已经是禁用，不再处理"); continue; }
    Console.WriteLine($"  {userId}\t{u["name"]}\tstatus={u["status"]}\t→ 将禁用");
    toDisable.Add(userId);
}

if (toDisable.Count == 0) { Console.WriteLine("没有需要禁用的人"); return; }

// ④ 先确认。只有输入 y（大小写都行）才继续，直接回车、输入别的、没有输入都算取消
Console.Write($"以上标「将禁用」的 {toDisable.Count} 人会被禁用（可以用 enable=1 恢复，第 19 章）。输入 y 确认：");
string answer = Console.ReadLine()?.Trim() ?? "";
Console.WriteLine();
if (!answer.Equals("y", StringComparison.OrdinalIgnoreCase)) { Console.WriteLine("已取消，没有禁用任何人"); return; }

// ⑤ 逐个禁用（第 19 章），再读一次 status 核对
int ok = 0;
var failed = new List<string>();
foreach (var userId in toDisable)
{
    var r = await (await http.PostAsJsonAsync($"user/update?access_token={syncToken}", new { userid = userId, enable = 0 }))
        .Content.ReadFromJsonAsync<JsonNode>();
    if ((int)r!["errcode"]! != 0) { failed.Add($"{userId}：{r["errcode"]}"); Console.WriteLine($"  {userId}\t禁用失败，{r["errcode"]}"); continue; }

    var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
    string check = (int)u!["errcode"]! == 0 ? $"status={u["status"]}" : "读不到状态";
    Console.WriteLine($"  {userId}\t已禁用，{check}");
    ok++;
}
Console.WriteLine($"汇总：要禁用 {toDisable.Count} 人，成功 {ok} 人，失败 {failed.Count} 人");
foreach (var f in failed) Console.WriteLine("失败：" + f);
```

### 运行

```
PS D:\wecom-study\Ch41Demo> dotnet run
```

程序列出名单后停下来等你输入。

### 运行结果：输入 y（模拟接口实测）

```
企业微信里有、表格里没有的人：
  zhangsan	受保护（管理员或创建人），不禁用
  lisi	李四	status=4	→ 将禁用
  sunqi	孙七	status=1	→ 将禁用
以上标「将禁用」的 2 人会被禁用（可以用 enable=1 恢复，第 19 章）。输入 y 确认：y

  lisi	已禁用，status=2
  sunqi	已禁用，status=2
汇总：要禁用 2 人，成功 2 人，失败 0 人
```

实测时输入是用管道（`STDIN='y\n'`）喂给程序的，管道的输入不会显示在屏幕上，上面「确认：」后面的 `y` 是为了好读补上的。你在控制台里自己敲，会看到这个 `y`。

### 运行结果：输入 n（模拟接口实测）

```
企业微信里有、表格里没有的人：
  zhangsan	受保护（管理员或创建人），不禁用
  lisi	李四	status=4	→ 将禁用
  sunqi	孙七	status=1	→ 将禁用
以上标「将禁用」的 2 人会被禁用（可以用 enable=1 恢复，第 19 章）。输入 y 确认：n

已取消，没有禁用任何人
```

几种输入分别实测（都是模拟接口）：

| 输入 | 结果 | 模拟接口收到 `user/update` 吗 |
|---|---|---|
| `y` | 禁用 | 收到 |
| `Y` | 禁用 | 收到 |
| `n` | 已取消 | 没有 |
| `yes` | 已取消 | 没有 |
| 直接回车 | 已取消 | 没有 |
| 没有任何输入（输入流直接结束，`ReadLine` 返回 `null`） | 已取消 | 没有 |

### 已经禁用的人

模拟接口每次启动都是初始数据，没有人是禁用的。用 `MOCK_DISABLED_USERS=sunqi` 让模拟接口一启动就把孙七设成已禁用（相当于上个月已经禁用过他），输入 y，模拟接口实测：

```
企业微信里有、表格里没有的人：
  zhangsan	受保护（管理员或创建人），不禁用
  lisi	李四	status=4	→ 将禁用
  sunqi	孙七	已经是禁用，不再处理
以上标「将禁用」的 1 人会被禁用（可以用 enable=1 恢复，第 19 章）。输入 y 确认：y

  lisi	已禁用，status=2
汇总：要禁用 1 人，成功 1 人，失败 0 人
```

模拟接口收到的写入请求只有一个：`POST user/update {"userid":"lisi","enable":0}`。孙七没有被再禁用一次。每月运行一次时，名单上只会出现这个月新离职的人。

⚠️ 真实企业的成功输出未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `protectedIds` | 受保护名单，放在程序最前面，一眼能看到、能改。也用 `OrdinalIgnoreCase` |
| `if (protectedIds.Contains(userId)) { …; continue; }` | 受保护的人在读详情之前就排除，连 `user/get` 都不调 |
| `(int)u["status"]! == 2` | 第 19 章：读状态看 `status`，2 是已禁用。`user/get` 不返回 `enable` |
| `Console.ReadLine()?.Trim() ?? ""` | 没有输入时 `ReadLine()` 返回 `null`，`?.` 和 `??` 把它变成空字符串，不会抛异常 |
| `answer.Equals("y", StringComparison.OrdinalIgnoreCase)` | 只认 y 和 Y |
| `new { userid = userId, enable = 0 }` | 第 19 章的禁用：只传这两个字段，其他资料都不动 |
| 禁用后再调 `user/get` | 第 19 章 19.8 改坏 1：字段名拼错时接口也返回成功，读一次 `status` 才知道真的禁用了 |

### 禁用以后

被禁用的人登录不了、资料保留、同事发消息会提示对方账号不可用，详细见第 19 章 19.4。恢复的办法是对他调 `user/update` 传 `enable = 1`（第 19 章 19.5），或者在后台成员详情里点「启用」。练习 1 把禁用名单保存到文件，就是为了以后恢复时有据可查；练习 2 自动启用「表格里又出现了」的人。

## 41.7 改坏一处试试

下面三处都在第 2 步上改，用 `MOCK_DISABLED_USERS=sunqi` 运行，输入 n（只看名单，不真的禁用）。都是模拟接口实测。

### 改坏 1：表格的集合区分大小写

把第 ① 段的 `new HashSet<string>(StringComparer.OrdinalIgnoreCase)` 改成 `new HashSet<string>()`：

```
企业微信里有、表格里没有的人：
  zhangsan	受保护（管理员或创建人），不禁用
  lisi	李四	status=4	→ 将禁用
  zhaoliu	赵六	status=1	→ 将禁用
  sunqi	孙七	已经是禁用，不再处理
```

赵六明明在表格里（写的是 `ZhaoLiu`），却上了禁用名单。这时要是没细看就输入 y，一个在职员工就登录不了了。第 40 章里同样的错误只是多一行 60102 失败，到了本章就是误禁用。改回去。

### 改坏 2：受保护名单是空的

把 `{ "zhangsan" }` 改成 `{ }`：

```
企业微信里有、表格里没有的人：
  zhangsan	张三	status=1	→ 将禁用
  lisi	李四	status=4	→ 将禁用
  sunqi	孙七	已经是禁用，不再处理
```

管理员张三上了名单。模拟接口不会拒绝禁用张三（它不知道谁是管理员）。在真实企业里，如果张三是创建人，禁用会失败（返回哪个错误码 ⚠️ 未核实）；如果他只是管理员，就真的被禁用了。改回去。

### 改坏 3：去掉「表格里没读到人就停」

把员工ID 的列号从 `Cell(1)` 改成 `Cell(5)`（假装员工ID 列的位置变了，第 5 列是空的）。保留检查时（模拟接口实测）：

```
表格里一个员工ID 都没有读到，程序停止
```

再把 `if (inExcel.Count == 0) …` 这一行删掉：

```
企业微信里有、表格里没有的人：
  zhangsan	受保护（管理员或创建人），不禁用
  lisi	李四	status=4	→ 将禁用
  wangwu	王五	status=1	→ 将禁用
  zhaoliu	赵六	status=1	→ 将禁用
  sunqi	孙七	已经是禁用，不再处理
以上标「将禁用」的 3 人会被禁用（可以用 enable=1 恢复，第 19 章）。输入 y 确认：
```

除了受保护的张三，所有人都上了名单。示例企业只有 5 个人，一眼能看出不对；2000 人的名单滚一屏都看不完，很容易就输入了 y。这一行检查别删。两个都改回去。

## 41.8 出错了怎么办

| 现象或 errcode | 出在哪一步 | 原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 表格里一个员工ID 都没有读到 | 读 Excel | 文件、工作表或列不对 | 核对文件；员工ID 在第 1 列（第 39 章练习 1） | 模拟接口（41.7 改坏 3） |
| 还有记录没有取到，程序停止 | `user/list_id` | 记录超过 10000 条 | 本教程按 2000 人以内写，超过时要分页（第 13 章） | ⚠️ 本章未触发；第 13 章用 `limit = 3` 实测过同样的判断 |
| 读不到姓名和状态：60111 | `user/get` | 这个人不在自建应用的可见范围里 | 把自建应用的可见范围设成全公司（第 14 章） | 模拟接口能返回（`MOCK_FAIL_USERS`）；⚠️ 本章未单独演示 |
| 禁用失败，60111 | `user/update` | 读名单和禁用之间，这个人被别人删了 | 不用处理，再运行一次核对 | ⚠️ 未实测 |
| 禁用失败，错误码不确定 | `user/update` | 禁用了创建人 | 把创建人加进 `protectedIds` | ⚠️ 未实测，错误码未核实 |
| 48002 | `user/update` | 禁用用了自建应用的 token | 写入用 `syncToken` | ⚠️ 未实测 |
| 40014 invalid access_token | 任何接口 | token 不对 | 重新取 | ✅ 真实服务器 |
| 41001 access_token missing | 任何接口 | 网址里没有 access_token | 检查拼写 | ✅ 真实服务器 |

真实服务器的 40014 是用 curl 带假 access_token 调 `user/update`（请求体 `{"userid":"lisi","enable":0}`）实测的：

```
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797439705184590255477661], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
```

---

## 🧱 类比

本章就是第 40 章那条 `MERGE` 缺的最后一句：

```sql
MERGE Employee AS t
USING ExcelRows AS s ON t.UserId = s.UserId
WHEN MATCHED THEN UPDATE ...                         -- 第 40 章
WHEN NOT MATCHED BY TARGET THEN INSERT ...           -- 第 40 章
WHEN NOT MATCHED BY SOURCE                           -- 本章：表格里没有的人
     AND t.UserId NOT IN ('zhangsan')                --   受保护名单
     AND t.IsActive = 1                              --   已经禁用的不再处理
     THEN UPDATE SET t.IsActive = 0;                 --   软删除，不是 DELETE
```

| SQL | 本章的 C# |
|---|---|
| `WHEN NOT MATCHED BY SOURCE` | 集合差 `inWecom.Where(id => !inExcel.Contains(id))` |
| `SET IsActive = 0`（软删除） | `enable = 0` |
| `THEN DELETE` | 第 44 章的全量覆盖会这样做，本章故意不用 |
| 执行前先 `SELECT` 一遍看会影响哪些行 | 第 1 步只列名单；第 2 步列出名单再问 y |
| `BEGIN TRAN … ROLLBACK` | 没有事务。禁用错了只能逐个 `enable = 1` 恢复，所以要先确认 |

生活里，这像门卫拿着人事给的在职名单核对门禁卡：名单上没有的人先把卡冻结，不收回、不注销。真是漏写了，来找一下就能解冻。保安队长自己的卡不在名单上，也不能冻结。

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 在职员工被禁用了 | 表格里的账号大小写和企业微信不一样，集合区分了大小写（41.7 改坏 1） | 两个集合都用 `OrdinalIgnoreCase` |
| 几乎全公司都上了禁用名单 | 表格读错了列、选错了工作表，或者拿了一份部门名单当全员名单 | 读不到人就停（41.7 改坏 3）；只用全员名单运行本章 |
| 管理员把自己禁用了 | 管理员的账号不在人事名单里 | 写进 `protectedIds`（41.7 改坏 2） |
| 每次运行都提示要禁用一大批人，其实上个月已经禁用过 | 没判断 `status`，已禁用的人每次都在名单上 | 读 `status`，2 就跳过（41.3 第 3 关） |
| 表格里新来的人没被处理 | 本章只处理「企业微信有、表格没有」的人 | 先运行第 40 章新增，再运行本章 |
| 被禁用的人回来上班了，表格里也加回去了，他还是登录不了 | 本章只禁用，不启用 | 练习 2：表格里有、状态是禁用的人，确认后启用 |
| 名单太长，确认时没看完就输入了 y | 一次处理的人太多 | 先运行第 1 步只看名单；或者禁用后保存名单（练习 1），出错时照着恢复 |

## 🎯 动手练习

### 练习 1：把禁用名单保存到文件

在第 2 步的基础上改：禁用完成后，把**真正禁用成功**的人保存到 `已禁用-年月日-时分秒.txt`，第一行写一句「怎样恢复」的说明，后面每行 `账号<Tab>姓名`，并输出文件的完整路径。

**验收标准**：

- 程序最后输出 `名单已保存到 ……已禁用-20261216-165401.txt`（时间以运行时为准）；
- 文件里有 lisi、sunqi 两行，没有受保护的张三；
- 输入 n 取消时不生成文件。

### 练习 2：表格里有、企业微信里是禁用的人，重新启用

反过来做：表格里有、企业微信里也有、而且 `status` 是 2 的人，列出名单，输入 y 后用 `enable = 1` 启用（第 19 章 19.5），启用后读一次 `status`。

**验收标准**：

- 用 `MOCK_DISABLED_USERS=wangwu,sunqi` 运行（王五在表格里，孙七不在），名单上只有王五；输入 y 后输出 `wangwu	已启用，status=1`；孙七不动；
- 没有人被禁用时，输出 `表格里的人都没有被禁用`。

提示：这次是集合的交集 `inWecom.Where(id => inExcel.Contains(id))`。

卡住了看文末参考答案。

## 📌 一句话总结

账号集合相减得到名单，排除受保护和已禁用的人，输入 y 才禁用。

## 下一章

批量导入的另一条路是把文件交给企业微信在后台处理，第一步是把文件传上去。第 42 章讲 [上传文件到企业微信](ch42-upload-media.md)：`media/upload`，取得 media_id。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：读状态时顺便把姓名记进一个字典；禁用成功的放进 `disabled` 列表；最后用带时间的文件名一次写入。输入 n 时程序在第 ④ 段就 `return` 了，走不到写文件那一步。

```csharp
// Ch41Demo\Program.cs（练习 1 参考答案：禁用后把名单保存到文件，以后照着恢复）
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using ClosedXML.Excel;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";    // 取全部账号、禁用（user/update）用它
string appSecret = "自建应用的Secret";       // 读姓名和状态（user/get）用它

// 不管表格里有没有，都不禁用的人：运行程序的管理员本人、企业的创建人。
// 接口查不出谁是创建人（user/get 没有这个字段），自己写在这里，账号不区分大小写
var protectedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "zhangsan" };

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// ① 表格里的员工ID（和第 1 步一样）
var inExcel = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
using (var workbook = new XLWorkbook("员工.xlsx"))
{
    foreach (var row in workbook.Worksheet(1).RowsUsed().Skip(1))
    {
        string userId = row.Cell(1).GetString().Trim();
        if (userId != "") inExcel.Add(userId);
    }
}
if (inExcel.Count == 0) { Console.WriteLine("表格里一个员工ID 都没有读到，程序停止"); return; }

// ② 企业微信里的全部账号
var resp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }
if (((string?)page["next_cursor"] ?? "") != "") { Console.WriteLine("还有记录没有取到，程序停止"); return; }
var inWecom = page["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!)
    .ToHashSet(StringComparer.OrdinalIgnoreCase);

// ③ 集合差，再逐个读状态，分成三种：受保护的、已经禁用的、要禁用的
var toDisable = new List<string>();
var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);   // 账号 → 姓名，写文件用
Console.WriteLine("企业微信里有、表格里没有的人：");
foreach (var userId in inWecom.Where(id => !inExcel.Contains(id)))
{
    if (protectedIds.Contains(userId)) { Console.WriteLine($"  {userId}\t受保护（管理员或创建人），不禁用"); continue; }

    var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
    if ((int)u!["errcode"]! != 0)
    {
        // 读不到详情（比如不在自建应用的可见范围里），状态不知道，照样列进名单，由你决定
        Console.WriteLine($"  {userId}\t（读不到姓名和状态：{u["errcode"]}）\t→ 将禁用");
        names[userId] = "";
        toDisable.Add(userId);
        continue;
    }
    if ((int)u["status"]! == 2) { Console.WriteLine($"  {userId}\t{u["name"]}\t已经是禁用，不再处理"); continue; }
    Console.WriteLine($"  {userId}\t{u["name"]}\tstatus={u["status"]}\t→ 将禁用");
    names[userId] = (string)u["name"]!;
    toDisable.Add(userId);
}

if (toDisable.Count == 0) { Console.WriteLine("没有需要禁用的人"); return; }

// ④ 先确认。只有输入 y（大小写都行）才继续，直接回车、输入别的、没有输入都算取消
Console.Write($"以上标「将禁用」的 {toDisable.Count} 人会被禁用（可以用 enable=1 恢复，第 19 章）。输入 y 确认：");
string answer = Console.ReadLine()?.Trim() ?? "";
Console.WriteLine();
if (!answer.Equals("y", StringComparison.OrdinalIgnoreCase)) { Console.WriteLine("已取消，没有禁用任何人"); return; }

// ⑤ 逐个禁用（第 19 章），再读一次 status 核对
int ok = 0;
var disabled = new List<string>();   // 真正禁用成功的，写进文件
var failed = new List<string>();
foreach (var userId in toDisable)
{
    var r = await (await http.PostAsJsonAsync($"user/update?access_token={syncToken}", new { userid = userId, enable = 0 }))
        .Content.ReadFromJsonAsync<JsonNode>();
    if ((int)r!["errcode"]! != 0) { failed.Add($"{userId}：{r["errcode"]}"); Console.WriteLine($"  {userId}\t禁用失败，{r["errcode"]}"); continue; }

    var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
    string check = (int)u!["errcode"]! == 0 ? $"status={u["status"]}" : "读不到状态";
    Console.WriteLine($"  {userId}\t已禁用，{check}");
    ok++;
    disabled.Add($"{userId}\t{names[userId]}");
}
Console.WriteLine($"汇总：要禁用 {toDisable.Count} 人，成功 {ok} 人，失败 {failed.Count} 人");
foreach (var f in failed) Console.WriteLine("失败：" + f);

// ⑥ 名单写进带时间的文件，第一行写明怎样恢复。文件名带时间，多次运行不会互相覆盖
if (disabled.Count > 0)
{
    string file = $"已禁用-{DateTime.Now:yyyyMMdd-HHmmss}.txt";
    File.WriteAllLines(file, new[] { "# 以下成员已用 enable=0 禁用。要恢复，对这些账号调 user/update 传 enable=1（第 19 章）" }.Concat(disabled));
    Console.WriteLine($"名单已保存到 {Path.GetFullPath(file)}");
}
```

模拟接口实测输出（输入 y）：

```
企业微信里有、表格里没有的人：
  zhangsan	受保护（管理员或创建人），不禁用
  lisi	李四	status=4	→ 将禁用
  sunqi	孙七	status=1	→ 将禁用
以上标「将禁用」的 2 人会被禁用（可以用 enable=1 恢复，第 19 章）。输入 y 确认：y

  lisi	已禁用，status=2
  sunqi	已禁用，status=2
汇总：要禁用 2 人，成功 2 人，失败 0 人
名单已保存到 /tmp/wecomrun.iEae/已禁用-20261216-165401.txt
```

文件内容（实测）：

```
# 以下成员已用 enable=0 禁用。要恢复，对这些账号调 user/update 传 enable=1（第 19 章）
lisi	李四
sunqi	孙七
```

`File.WriteAllLines` 不指定编码时写的是不带 BOM 的 UTF-8（第 27 章练习 1）。用记事本打开没问题；要用 Excel 打开，换成 `new UTF8Encoding(true)`。

### 练习 2 参考答案

思路：差集换成交集，`status` 等于 2 的才放进名单。启用也要确认：表格里有，可能只是人事忘了删一个离职员工。

```csharp
// Ch41Demo\Program.cs（练习 2 参考答案：表格里有、企业微信里是禁用的人，确认后重新启用）
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using ClosedXML.Excel;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";    // 取全部账号、启用（user/update）用它
string appSecret = "自建应用的Secret";       // 读姓名和状态（user/get）用它

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

var inExcel = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
using (var workbook = new XLWorkbook("员工.xlsx"))
{
    foreach (var row in workbook.Worksheet(1).RowsUsed().Skip(1))
    {
        string userId = row.Cell(1).GetString().Trim();
        if (userId != "") inExcel.Add(userId);
    }
}
if (inExcel.Count == 0) { Console.WriteLine("表格里一个员工ID 都没有读到，程序停止"); return; }

var resp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }
var inWecom = page["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!)
    .ToHashSet(StringComparer.OrdinalIgnoreCase);

// ① 这次是交集：表格里有、企业微信里也有。逐个读 status，只挑出已禁用（2）的
var toEnable = new List<string>();
foreach (var userId in inWecom.Where(id => inExcel.Contains(id)))
{
    var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
    if ((int)u!["errcode"]! != 0) { Console.WriteLine($"  {userId}\t读不到状态：{u["errcode"]}，跳过"); continue; }
    if ((int)u["status"]! != 2) continue;
    Console.WriteLine($"  {userId}\t{u["name"]}\t已禁用，表格里有 → 将启用");
    toEnable.Add(userId);
}
if (toEnable.Count == 0) { Console.WriteLine("表格里的人都没有被禁用"); return; }

// ② 启用也要确认：表格里有可能是人事忘了删的离职员工
Console.Write($"以上 {toEnable.Count} 人会被重新启用。输入 y 确认：");
string answer = Console.ReadLine()?.Trim() ?? "";
Console.WriteLine();
if (!answer.Equals("y", StringComparison.OrdinalIgnoreCase)) { Console.WriteLine("已取消"); return; }

// ③ enable = 1（第 19 章），再读一次 status
foreach (var userId in toEnable)
{
    var r = await (await http.PostAsJsonAsync($"user/update?access_token={syncToken}", new { userid = userId, enable = 1 }))
        .Content.ReadFromJsonAsync<JsonNode>();
    if ((int)r!["errcode"]! != 0) { Console.WriteLine($"  {userId}\t启用失败，{r["errcode"]}"); continue; }
    var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
    Console.WriteLine($"  {userId}\t已启用，status={u!["status"]}");
}
```

模拟接口实测输出（`MOCK_DISABLED_USERS=wangwu,sunqi`，输入 y）：

```
  wangwu	王五	已禁用，表格里有 → 将启用
以上 1 人会被重新启用。输入 y 确认：y

  wangwu	已启用，status=1
```

不设 `MOCK_DISABLED_USERS` 时（模拟接口实测）：

```
表格里的人都没有被禁用
```

王五启用后 `status` 回到 1，因为他禁用前是已激活的；未激活的人启用后回到 4（第 19 章练习 1，模拟接口的表现，⚠️ 真实企业未实机验证）。
