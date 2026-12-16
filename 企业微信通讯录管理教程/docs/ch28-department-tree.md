# 第 28 章 输出组织架构树

## 这一章解决什么问题

第 27 章的表格里，李四在「销售部」，赵六也在「销售部」，看起来是同一个部门，其实不是：一个在公司下面，一个在华东区下面。这一章用第 25 章拿到的 parentid，把部门排成和管理后台一样的树形结构，每个部门后面显示人数，缩进输出。

## 开始之前

- 前面几章你已经会了：
  - 第 13 章练习 1：用 `user/list_id` 的 `dept_user` 按部门数人数；
  - 第 25 章：`simplelist` 给出每个部门的 parentid 和 order，order 大的排前面；
  - 第 26 章：用 `department/get` 建「部门 ID → 名称」字典。
- 本章不引入新接口。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：50 分钟。

本章的新概念只有一个：**递归**（recursion，函数自己调用自己）。你写过递归，这里讲的是它为什么正好适合部门树，以及写错时会发生什么。

---

## 28.1 这个功能是做什么的

**白话定义**：把 `simplelist` 返回的「平铺列表」（每行一个部门，只写着上级是谁）还原成一棵树：根部门在最上面，每个部门的下级缩进一层，同级按 order 排序。

**用在什么场景**：

| 场景 | 说明 |
|---|---|
| 核对组织架构 | 不登录后台，在控制台看整个公司的部门层级 |
| 区分重名部门 | 两个「销售部」在树里的位置不同，一眼看出（本章示例数据就是这样） |
| 得到部门的完整路径 | 「华东区/销售部」，第 40 章按 Excel 导入成员时用它来指定部门（本章练习 1） |
| 统计每个部门的人数 | 直属人数（第 2 步），包含下级的总人数（练习 2） |

**什么时候不该用它**：

| 情况 | 应该用什么 |
|---|---|
| 只想知道某个部门下面有哪些部门 | 第 25 章带 `id` 调 `simplelist`，不用整棵树 |
| 只要一张平铺的部门清单 | 第 26 章练习 1 的字典就够了 |
| 想看图形化的组织架构 | 管理后台的通讯录页面本来就是树形 |

## 28.2 原理：从平铺列表到树

`simplelist` 给的是一张表，每行只知道自己的上级。要输出成树，就是反过来问：**谁的上级是我？**

![Print(id, 层级)：先输出自己，再按 order 输出下级](images/ch28-01-递归把列表排成树.png)

输出一个部门的步骤：

1. 按层级缩进，输出自己的名称；
2. 找出所有 `ParentId == 自己的 Id` 的部门，按 order 从大到小排；
3. 对每个下级部门，重复第 1–3 步，层级加 1。

第 3 步「对下级做同样的事」就是递归：

```mermaid
graph TB
    A["Print(id, 层级)"] --> B["缩进层级×2个空格<br/>输出名称"]
    B --> C["找出上级是 id 的部门<br/>按 order 从大到小排"]
    C --> D{"还有没输出的下级？"}
    D -- 有 --> E["Print(下级id, 层级+1)"]
    E --> D
    D -- 没有 --> F["返回上一层"]
```

为什么用递归而不是循环：部门有几层是不固定的（示例企业 3 层，你的企业可能 5 层），递归不用事先知道层数，到了没有下级的部门自然停下。

**从哪里开始**：最上面的部门叫「树根」。用通讯录同步的 Secret 时，树根就是根部门（ID 1；它的 parentid 在模拟数据里是 0，真实企业里是多少见第 25 章 25.4 的说明）。本章的代码写成「**上级不在列表里的部门**都当作树根」，这样即使某次只拿到了一部分部门（比如第 25 章带 `id` 调用，或者用的是可见范围不全的自建应用 Secret），也能把拿到的部门排成树，不会一个都不输出。

**同级排序**：官方文档没有说 `simplelist` 返回的顺序（第 25 章 25.4），所以每一层都自己按 order 从大到小排，和后台的显示顺序一致。

## 28.3 第 1 步：输出部门树

### 建项目

新建控制台项目 `Ch28Demo`，步骤和第 13 章 13.5 一样。⚠️ VS 界面操作未实机验证。

```
PS D:\wecom-study> dotnet new console -n Ch28Demo
```

### 代码

`Program.cs` 整个替换成下面的代码，填两个 Secret（和第 27 章一样）：

```csharp
// Ch28Demo\Program.cs（第 1 步：把部门排成树形，缩进输出）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";    // 取全部部门 ID 用它（第 25 章）
string appSecret = "自建应用的Secret";       // 读部门名称用它（第 26 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// ① 第 25 章：全部部门的 ID、上级、order，放进一个元组列表方便后面筛选和排序
var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
var depts = list["department_id"]!.AsArray()
    .Select(d => (Id: (int)d!["id"]!, ParentId: (int)d["parentid"]!, Order: (long)d["order"]!))
    .ToList();

// ② 第 26 章：「部门 ID → 名称」字典
var deptNames = new Dictionary<int, string>();
foreach (var d in depts)
{
    var dj = await http.GetFromJsonAsync<JsonNode>($"department/get?access_token={appToken}&id={d.Id}");
    if ((int)dj!["errcode"]! != 0) { Console.WriteLine($"读取部门 {d.Id} 失败：{dj.ToJsonString()}"); continue; }
    deptNames[d.Id] = (string)dj["department"]!["name"]!;
}

// ③ 递归：先输出自己，再找出上级是自己的部门，按 order 从大到小逐个输出，层级加 1
void Print(int id, int level)
{
    Console.WriteLine($"{new string(' ', level * 2)}{deptNames.GetValueOrDefault(id, $"部门{id}")}（ID {id}）");
    foreach (var child in depts.Where(d => d.ParentId == id).OrderByDescending(d => d.Order))
        Print(child.Id, level + 1);
}

// ④ 树根：上级不在列表里的部门。用通讯录同步的 Secret 时就是根部门（ID 1）
var ids = depts.Select(d => d.Id).ToHashSet();
foreach (var root in depts.Where(d => !ids.Contains(d.ParentId)).OrderByDescending(d => d.Order))
    Print(root.Id, 0);
```

### 运行

```
PS D:\wecom-study\Ch28Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
示例科技有限公司（ID 1）
  销售部（ID 2）
  华东区（ID 3）
    销售部（ID 4）
```

两个销售部，ID 2 在第 1 层，上级是公司；ID 4 在第 2 层，上级是华东区。

⚠️ 真实企业的成功输出未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `(Id: ..., ParentId: ..., Order: ...)` | 命名元组（named tuple），把三个字段放在一起，后面用 `d.Id`、`d.ParentId` 取，比每次写 `d["parentid"]` 短。它不是为 JSON 定义的类，只是一个临时的组合 |
| `Order: (long)d["order"]!` | order 可能超过 int 的范围，用 `long`（第 25 章 25.7） |
| `void Print(int id, int level)` | 本地函数（local function），写在顶级语句里。本地函数可以直接调用自己，写递归最省事 |
| `new string(' ', level * 2)` | 每层缩进 2 个空格 |
| `depts.Where(d => d.ParentId == id)` | 找出上级是自己的部门 |
| `.OrderByDescending(d => d.Order)` | 同级里 order 大的先输出 |
| `!ids.Contains(d.ParentId)` | 上级不在列表里的就是树根 |

## 28.4 第 2 步：每个部门后面显示人数

在第 1 步的基础上，再调一次 `user/list_id`，按部门数一下每条「人-部门」记录（第 13 章练习 1 的做法）。`Program.cs` 整个替换成：

```csharp
// Ch28Demo\Program.cs（第 2 步：每个部门后面显示人数）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";    // 取部门 ID、成员 ID 用它（第 13、25 章）
string appSecret = "自建应用的Secret";       // 读部门名称用它（第 26 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
var depts = list["department_id"]!.AsArray()
    .Select(d => (Id: (int)d!["id"]!, ParentId: (int)d["parentid"]!, Order: (long)d["order"]!))
    .ToList();

var deptNames = new Dictionary<int, string>();
foreach (var d in depts)
{
    var dj = await http.GetFromJsonAsync<JsonNode>($"department/get?access_token={appToken}&id={d.Id}");
    if ((int)dj!["errcode"]! != 0) { Console.WriteLine($"读取部门 {d.Id} 失败：{dj.ToJsonString()}"); continue; }
    deptNames[d.Id] = (string)dj["department"]!["name"]!;
}

// ① 第 13 章练习 1：每条「人-部门」记录算一人，按部门分组数条数，得到每个部门的直属人数
var resp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }
if (((string?)page["next_cursor"] ?? "") != "")
    Console.WriteLine("注意：还有记录没有取到，本程序只适用于记录不超过 10000 条的企业");
var counts = page["dept_user"]!.AsArray()
    .GroupBy(x => (int)x!["department"]!)
    .ToDictionary(g => g.Key, g => g.Count());

void Print(int id, int level)
{
    // ② 没有人的部门在 counts 里没有记录，GetValueOrDefault 返回 0
    string name = deptNames.GetValueOrDefault(id, $"部门{id}");
    Console.WriteLine($"{new string(' ', level * 2)}{name}（{counts.GetValueOrDefault(id)} 人）");
    foreach (var child in depts.Where(d => d.ParentId == id).OrderByDescending(d => d.Order))
        Print(child.Id, level + 1);
}

var ids = depts.Select(d => d.Id).ToHashSet();
foreach (var root in depts.Where(d => !ids.Contains(d.ParentId)).OrderByDescending(d => d.Order))
    Print(root.Id, 0);
Console.WriteLine("人数只算直接在这个部门的人，不含下级部门");
```

### 运行结果（模拟接口实测）

```
示例科技有限公司（2 人）
  销售部（2 人）
  华东区（2 人）
    销售部（1 人）
人数只算直接在这个部门的人，不含下级部门
```

### 拆解

| 代码 | 作用 |
|---|---|
| `.GroupBy(x => (int)x!["department"]!)` | 按部门号分组，每组的条数就是这个部门的直属人数 |
| `.ToDictionary(g => g.Key, g => g.Count())` | 变成「部门 ID → 人数」字典，输出时直接查 |
| `counts.GetValueOrDefault(id)` | 部门里一个人都没有时，`dept_user` 里没有它的记录，字典里也没有，返回 `int` 的默认值 0 |

### 直属人数和总人数

公司显示 2 人，可是公司明明有 5 个人。这是因为这里的人数是**直属人数**：只算 `department` 正好是这个部门的记录，下级部门的人不算进来。后台通讯录里部门旁边显示的人数是不是包含下级，⚠️ 未实机验证。

![「直属人数」和「含下级的总人数」不一样](images/ch28-02-直属人数和总人数.png)

| 人数的算法 | 怎么算 | 注意 |
|---|---|---|
| 直属人数（第 2 步） | `department` 等于这个部门的记录条数 | 一个人在两个部门，两边各算一次，所以全部加起来是 7，不是 5 |
| 含下级的总人数（练习 2） | 这个部门和它所有下级部门的记录，**按账号去重**后的人数 | 赵六同时在华东区和它下面的销售部，在华东区的总人数里只能算一次 |

## 28.5 改坏一处试试

### 改坏 1：同级按 order 从小到大排

把 `Print` 里的 `OrderByDescending(d => d.Order)` 改成 `OrderBy(d => d.Order)`，输出（模拟接口实测）：

```
示例科技有限公司（ID 1）
  华东区（ID 3）
    销售部（ID 4）
  销售部（ID 2）
```

华东区跑到了销售部前面，和后台的顺序相反。order 是「值大的排前面」，用 `OrderByDescending`。改回去。

### 改坏 2：找下级的条件写错

把 `depts.Where(d => d.ParentId == id)` 写成 `depts.Where(d => d.Id == id)`。这样每个部门找到的「下级」都是它自己，递归永远停不下来。输出（模拟接口实测，节选）：

```
示例科技有限公司（ID 1）
  示例科技有限公司（ID 1）
    示例科技有限公司（ID 1）
……（缩进越来越深，省略几万行）
Stack overflow.
   at System.Console.WriteLine(System.String)
   at Program+<>c__DisplayClass0_0.<<Main>$>g__Print|1(Int32, Int32)
   at Program+<>c__DisplayClass0_0.<<Main>$>g__Print|1(Int32, Int32)
```

每调用一层，.NET 就在调用栈（call stack，记录「函数调到哪一层了」的一块内存）上多占一点空间，栈用完了，程序报 `Stack overflow.` 直接退出，`try/catch` 也接不住。

真实数据里不会出现「部门是自己的上级」或者「两个部门互为上级」：企业微信不允许部门之间形成循环（全局错误码 60010「部门存在循环关系」）。所以只要条件写对，递归一定会停下。改回 `d.ParentId == id`。

### 改坏 3：用部门名称当字典的键

有人会想建一个「名称 → ID」字典，方便按名称找部门。在第 1 步建完 `deptNames` 后加一行：

```csharp
var idByName = deptNames.ToDictionary(x => x.Value, x => x.Key);
```

运行（模拟接口实测）：

```
Unhandled exception. System.ArgumentException: An item with the same key has already been added. Key: 销售部
```

两个部门都叫「销售部」，键重复了。部门名称只在同一个上级下面不能重复，全公司范围内可以重名。按名称找部门时，要用完整路径（练习 1），第 40 章就是这样做的。删掉这一行。

## 28.6 出错了怎么办

本章用到的接口和第 27 章相同，错误码见第 25、26 章的「出错了怎么办」。本章特有的情况：

| 现象 | 原因 | 处理办法 | 实测 |
|---|---|---|---|
| 树里一个部门都没有输出 | 树根的判断写成了 `ParentId == 0`，而拿到的部门里没有根部门 | 用「上级不在列表里」判断树根（28.2） | ⚠️ 未实测，模拟接口总是返回根部门 |
| 某个部门显示成「部门4」 | 这个部门 `department/get` 读失败了，开头会打印「读取部门 4 失败」 | 检查自建应用的可见范围（第 26 章） | 模拟接口（第 27 章 27.7 改坏 3 同样的做法） |
| `Stack overflow.` | 找下级的条件写错，递归停不下来 | 条件是 `d.ParentId == id` | 模拟接口（28.5 改坏 2） |
| 人数全是 0 | 统计用的 `user/list_id` 出错了但没判断 errcode，出错的返回里 `dept_user` 是空数组（第 13 章） | 先判断 errcode | ⚠️ 未实测 |

---

## 🧱 类比

部门表是 SQL Server 里典型的自引用表（第 25 章的类比）。输出树形，在 SQL 里通常用递归 CTE：

```sql
WITH Tree AS (
    SELECT Id, Name, 0 AS Level FROM Dept WHERE ParentId = 0
    UNION ALL
    SELECT d.Id, d.Name, t.Level + 1 FROM Dept d JOIN Tree t ON d.ParentId = t.Id
)
SELECT REPLICATE(' ', Level * 2) + Name FROM Tree
```

| SQL 递归 CTE | 本章的 C# |
|---|---|
| 锚点 `WHERE ParentId = 0` | 找树根 `!ids.Contains(d.ParentId)` |
| 递归部分 `JOIN Tree t ON d.ParentId = t.Id` | `depts.Where(d => d.ParentId == id)` |
| `REPLICATE(' ', Level * 2)` | `new string(' ', level * 2)` |
| `MAXRECURSION` 超限报错 | `Stack overflow.` |

有一点不同：递归 CTE 的输出顺序要另外用排序路径处理，才能让下级紧跟在上级后面；C# 递归是「输出自己，马上输出下级」，顺序天然就是树的顺序。

WebForm 里用过 `TreeView` 控件的话，往里面加节点也是这个思路：先加父节点，再递归把子节点加到它的 `ChildNodes` 里。

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 同级顺序和后台相反 | order 按从小到大排了 | `OrderByDescending`（28.5 改坏 1） |
| `Stack overflow.`，程序直接退出 | 找下级的条件写错 | `d.ParentId == id`（28.5 改坏 2） |
| 按名称建字典时报键重复 | 不同上级下可以有同名部门 | 键用 ID；按名称找部门用完整路径（28.5 改坏 3） |
| 公司的人数比实际少很多 | 显示的是直属人数，不含下级部门 | 需要总人数时按练习 2 计算 |
| 总人数比实际多 | 一个人在上下级两个部门，被算了两次 | 按账号去重（练习 2） |
| 换成自建应用的 Secret 取部门后，树不完整 | 自建应用只能取到可见范围内的部门 | 取全部部门用通讯录同步的 Secret（第 25 章） |

## 🎯 动手练习

### 练习 1：输出每个部门的完整路径

在第 1 步的基础上改：不输出树，而是每个部门一行，输出 `部门ID<Tab>完整路径`。完整路径从一级部门开始，用 `/` 分隔，**不包含根部门（公司名）**，比如部门 4 是 `华东区/销售部`。根部门自己不输出。

第 40 章按 Excel 导入成员时，表格里的「部门名称」就写这种完整路径，用来区分重名部门。

**验收标准**：

- 示例企业里输出 3 行：`2 销售部`、`3 华东区`、`4 华东区/销售部`；
- 两个「销售部」的路径不一样；
- 部门再多几层也能用，不能写死层数。

提示：这次是从下往上找，先建一个「部门 ID → 上级 ID」字典，递归找上级，直到上级是根部门为止。

### 练习 2：人数包含下级部门

在第 2 步的基础上改：每个部门后面显示它和所有下级部门的总人数，一个人在其中几个部门时只算一次，格式 `华东区（共 2 人）`。

**验收标准**：

- 根部门显示 `共 5 人`，等于第 13 章「去重后共 5 人」；
- 华东区显示 `共 2 人`（王五、赵六），不是 3 人；
- 两个销售部分别是 2 人和 1 人。

提示：先写一个递归函数，返回「这个部门和它所有下级部门的 ID」；再在 `dept_user` 里挑出这些部门的记录，按账号去重后数个数。

卡住了看文末参考答案。

## 📌 一句话总结

找出上级是自己的部门，按 order 从大到小递归输出，就是组织架构树。

## 下一章

会读部门了，接下来开始改部门。第 29 章讲 [新增部门](ch29-create-department.md)：`department/create`。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：先建「部门 ID → 上级 ID」字典。`FullPath(id)` 先取自己的名称；如果上级是根部门（上级的上级是 0），或者上级不在列表里，路径就是自己的名称；否则是「上级的完整路径 + / + 自己的名称」。

```csharp
// Ch28Demo\Program.cs（练习 1 参考答案：输出每个部门的完整路径）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";    // 取全部部门 ID 用它（第 25 章）
string appSecret = "自建应用的Secret";       // 读部门名称用它（第 26 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
var depts = list["department_id"]!.AsArray()
    .Select(d => (Id: (int)d!["id"]!, ParentId: (int)d["parentid"]!, Order: (long)d["order"]!))
    .ToList();

var deptNames = new Dictionary<int, string>();
foreach (var d in depts)
{
    var dj = await http.GetFromJsonAsync<JsonNode>($"department/get?access_token={appToken}&id={d.Id}");
    if ((int)dj!["errcode"]! != 0) { Console.WriteLine($"读取部门 {d.Id} 失败：{dj.ToJsonString()}"); continue; }
    deptNames[d.Id] = (string)dj["department"]!["name"]!;
}

// 每个部门的上级，用来从下往上找
var parentOf = depts.ToDictionary(d => d.Id, d => d.ParentId);

// 往上一直找到根部门为止。根部门（公司名）不写进路径，路径从一级部门开始
string FullPath(int id)
{
    string name = deptNames.GetValueOrDefault(id, $"部门{id}");
    int parent = parentOf[id];
    if (!parentOf.ContainsKey(parent) || parentOf[parent] == 0)   // 上级是根部门，或者上级不在列表里
        return name;
    return FullPath(parent) + "/" + name;
}

foreach (var d in depts.Where(d => d.ParentId != 0))   // 根部门自己没有路径
    Console.WriteLine($"{d.Id}\t{FullPath(d.Id)}");
```

模拟接口实测输出：

```
2	销售部
3	华东区
4	华东区/销售部
```

部门 2 和部门 4 都叫「销售部」，完整路径分别是 `销售部` 和 `华东区/销售部`，不再重复。

### 练习 2 参考答案

思路：`SelfAndBelow(id)` 递归收集这个部门和所有下级部门的 ID。数人数时，从 `dept_user` 里挑出部门在这个范围里的记录，取账号、去重、计数。

```csharp
// Ch28Demo\Program.cs（练习 2 参考答案：人数包含下级部门，一个人只算一次）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";    // 取部门 ID、成员 ID 用它（第 13、25 章）
string appSecret = "自建应用的Secret";       // 读部门名称用它（第 26 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={syncToken}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
var depts = list["department_id"]!.AsArray()
    .Select(d => (Id: (int)d!["id"]!, ParentId: (int)d["parentid"]!, Order: (long)d["order"]!))
    .ToList();

var deptNames = new Dictionary<int, string>();
foreach (var d in depts)
{
    var dj = await http.GetFromJsonAsync<JsonNode>($"department/get?access_token={appToken}&id={d.Id}");
    if ((int)dj!["errcode"]! != 0) { Console.WriteLine($"读取部门 {d.Id} 失败：{dj.ToJsonString()}"); continue; }
    deptNames[d.Id] = (string)dj["department"]!["name"]!;
}

var resp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }
var records = page["dept_user"]!.AsArray()
    .Select(x => (UserId: (string)x!["userid"]!, Dept: (int)x["department"]!))
    .ToList();

// 一个部门自己加上它所有层级的下级部门
List<int> SelfAndBelow(int id)
{
    var result = new List<int> { id };
    foreach (var child in depts.Where(d => d.ParentId == id))
        result.AddRange(SelfAndBelow(child.Id));
    return result;
}

void Print(int id, int level)
{
    var range = SelfAndBelow(id);
    // 赵六同时在部门 3 和部门 4，数部门 3 的总人数时只能算一次，所以按账号去重
    int total = records.Where(r => range.Contains(r.Dept)).Select(r => r.UserId).Distinct().Count();
    Console.WriteLine($"{new string(' ', level * 2)}{deptNames.GetValueOrDefault(id, $"部门{id}")}（共 {total} 人）");
    foreach (var child in depts.Where(d => d.ParentId == id).OrderByDescending(d => d.Order))
        Print(child.Id, level + 1);
}

var ids = depts.Select(d => d.Id).ToHashSet();
foreach (var root in depts.Where(d => !ids.Contains(d.ParentId)).OrderByDescending(d => d.Order))
    Print(root.Id, 0);
```

模拟接口实测输出：

```
示例科技有限公司（共 5 人）
  销售部（共 2 人）
  华东区（共 2 人）
    销售部（共 1 人）
```

华东区的记录有 3 条（王五在部门 3，赵六在部门 3 和部门 4），去重后是 2 人。根部门包含全部 4 个部门的 7 条记录，去重后是 5 人，和第 13 章一致。

每个部门都调一次 `SelfAndBelow`，部门多的时候会重复计算。2000 人、几百个部门的规模，在内存里算很快，不需要优化。
