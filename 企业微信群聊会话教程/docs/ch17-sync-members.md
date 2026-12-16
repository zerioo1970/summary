# 第 17 章 组合：按数据库名单同步群成员

## 这一章解决什么问题

第 13–16 章一次只做一件事：加一个人、移出一个人、换一次群主。实际工作里，变化往往是一批：项目调走了张三，来了赵六，负责人换成了王五。人事系统或项目系统里的**成员表**已经改好了，群成员却还是老样子。

这一章把前面几章组合起来：**以数据库的名单为准**，算出「群里要加谁、要移出谁、群主要不要换」，先列出来给人确认，再用**一次** `appchat/update` 提交。

## 开始之前

- 前面几章你已经会了：
  - 第 9 章：SQL Server 表、`SqlConnection` + 参数化 `SqlCommand`；
  - 第 11 章：`appchat/get` 取群成员 `userlist` 和群主 `owner`；
  - 第 13、14 章：`appchat/update` 的 `add_user_list`、`del_user_list`，以及「先列出、输入 y 才执行」；
  - 第 16 章：`del_user_list` 包含群主时 `owner` 必填。
- 需要的环境：和第 9 章一样，项目装好 `Microsoft.Data.SqlClient` 7.1.1 和 `System.Security.Cryptography.Pkcs` 10.0.16（第 9 章 9.3 节）。
- 本章预计用时：60 分钟。

本章是组合章，**没有新的接口**。只用到一个新写法：**`JsonObject` 按条件拼请求体**（第 5 章练习 2 的参考答案提过：匿名对象做不到这件事，留到用的时候讲）。LINQ 的 `Except` 你在第 14 章练习 2 见过，这里正式讲，并和 SQL 的 `EXCEPT` 对照。

> ⚠ 第 3 步会真的改群成员，移出的人手机上会看到自己被移出群。连真实企业时，先用练习 1 的预览模式看一遍。

---

## 17.1 要解决的问题

| 两边 | 谁说了算 | 说明 |
|---|---|---|
| 项目成员表 `dbo.ProjectMember` | **它是准的** | 业务系统维护：谁在项目里、谁是负责人 |
| 企业微信群 proj2026 的成员 | 要跟着它变 | 程序改；群主在手机上拉人、踢人也会改 |

**用在什么场景**：

| 场景 | 怎么用 |
|---|---|
| 项目成员调整后，群成员跟着调整 | 业务系统改完表，跑一次本章的程序 |
| 每天定时校正一次 | 群主在手机上拉进来的人会被移出，以表为准。要不要这样做，先和业务部门说清楚（见下表） |
| 部门通知群跟着组织架构变 | 名单换成「某部门的全部员工」，做法一样 |

**什么时候不该用**：

| 情况 | 问题 | 更合适的做法 |
|---|---|---|
| 群主经常在手机上拉外部门的人进来讨论 | 同步一次就把这些人全移出去了 | 只做「加」不做「移出」（只用 `toAdd`），或者表里加一列标记「手动加入，不移出」 |
| 名单只有零星变化，而且你清楚是谁 | 用不着算差集 | 第 13、14 章直接加、直接移出 |
| 名单的来源不可靠（比如手工维护、常有错） | 名单错一个人，群里就错一个人 | 先把名单维护好；同步前用预览模式（练习 1）给人看 |

### 项目成员表 dbo.ProjectMember

| 列 | 类型 | 说明 |
|---|---|---|
| ProjectNo | `varchar(20)` | 项目编号。群的 chatid = `proj` + 项目编号（第 8 章的命名规则） |
| UserId | `varchar(64)` | 企业微信账号（userid），**不是姓名**。比对靠它 |
| UserName | `nvarchar(20)` | 姓名，只给人看 |
| IsLeader | `bit`，默认 0 | 项目负责人。原群主被移出时，由他接任群主 |

主键是 `(ProjectNo, UserId)`：同一个人在同一个项目里只有一行，名单里不会有重复的人。

在 SSMS 里，先执行第 9 章的 `01-create-table.sql`（本章不读这张表，但全书的库里都有它），再执行下面的脚本。做法和第 9 章 9.2 节一样：工具栏上的数据库下拉框选 `WeComDemo`，点「新建查询」，把脚本粘进去，按 F5（⚠ SSMS 界面未实机验证）。也可以把脚本存成 `D:\wecom-chat\sql\01-project-member.sql` 再用「文件 → 打开」打开：

```sql
-- code\ch17\sql\01-project-member.sql（第 17 章：项目成员表和测试数据）
-- 这张表代表「业务系统里准的名单」。实际项目里它通常已经存在，名字和列不一样也没关系，
-- 只要能按项目编号查出成员账号就行。
IF OBJECT_ID(N'dbo.ProjectMember', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ProjectMember
    (
        ProjectNo varchar(20)  NOT NULL,           -- 项目编号；群的 chatid = 'proj' + 项目编号（第 8 章的命名规则）
        UserId    varchar(64)  NOT NULL,           -- 企业微信账号（userid），不是姓名
        UserName  nvarchar(20) NOT NULL,           -- 姓名，只给人看
        IsLeader  bit          NOT NULL DEFAULT 0, -- 项目负责人。原群主被移出时，由他接任群主
        CONSTRAINT PK_ProjectMember PRIMARY KEY (ProjectNo, UserId)   -- 同一个人在同一个项目里只有一行
    );
END

-- 测试数据：2026 项目现在的成员是王五（负责人）、李四、赵六。
-- 模拟接口里 proj2026 群的成员是张三（群主）、李四、王五：张三已经调走，赵六是新来的。
INSERT INTO dbo.ProjectMember (ProjectNo, UserId, UserName, IsLeader) VALUES
('2026', 'wangwu',  N'王五', 1),
('2026', 'lisi',    N'李四', 0),
('2026', 'zhaoliu', N'赵六', 0);
```

实际项目里你的成员表很可能已经存在，列名不一样也没关系：只要能按项目编号查出成员账号，把本章 SQL 里的表名、列名换掉就行。

## 17.2 思路：两个名单求差集

**差集**（set difference）：A 减 B，就是「在 A 里、不在 B 里」的那些元素。两个名单互相减一次，就得到两份结果：

![两个名单求差集：要加谁、要移出谁](images/ch17-01-两个名单求差集.png)

| 结果 | 怎么算 | 本章的数据 | 做什么 |
|---|---|---|---|
| 要加的人（toAdd） | 数据库名单 − 群成员 | zhaoliu | 放进 `add_user_list` |
| 要移出的人（toDel） | 群成员 − 数据库名单 | zhangsan | 放进 `del_user_list` |
| 不动的人 | 两边都有（交集） | wangwu、lisi | 不出现在请求里 |
| 群主 | zhangsan 在 toDel 里 | 换成负责人 wangwu | 写 `owner` |

C# 里写作 `dbList.Except(groupList)`，SQL 里写作 `EXCEPT`。同样的数据，用 SQL 算一遍（群成员先手工放进临时表）：

```sql
-- code\ch17\sql\04-except-demo.sql（第 17 章：用 SQL 的 EXCEPT 算同样的两个差集，和 C# 的 Except 对照）
-- 群成员名单来自 appchat/get，这里先手工写成一张临时表
CREATE TABLE #GroupMember (UserId varchar(64) NOT NULL);
INSERT INTO #GroupMember VALUES ('zhangsan'), ('lisi'), ('wangwu');

PRINT N'要加的人：名单上有、群里没有';
SELECT UserId FROM dbo.ProjectMember WHERE ProjectNo = '2026'
EXCEPT
SELECT UserId FROM #GroupMember;

PRINT N'要移出的人：群里有、名单上没有';
SELECT UserId FROM #GroupMember
EXCEPT
SELECT UserId FROM dbo.ProjectMember WHERE ProjectNo = '2026';

DROP TABLE #GroupMember;
```

沙箱 SQL Server 实测（sqlcmd 的输出，列宽和「(1 rows affected)」已整理掉）：

```
要加的人：名单上有、群里没有
UserId
------
zhaoliu

要移出的人：群里有、名单上没有
UserId
------
zhangsan
```

![C# 的 Except 和 SQL 的 EXCEPT：同一件事的两种写法](images/ch17-03-Except和EXCEPT对照.png)

本章在 C# 里算，因为群成员名单是 `appchat/get` 返回的，本来就在内存里；用 SQL 算还得先把它写进数据库。

有一处要注意：**大小写**。C# 的 `Except` 默认区分大小写，`LiSi` 和 `lisi` 算两个人；SQL Server 中文版安装时默认的排序规则一般不区分大小写（⚠ 以你的库的排序规则为准）。企业微信的账号在通讯录里以什么大小写保存、接口比较时区不区分，⚠ 未核实。本书的账号都是小写；你的成员表如果是从别的系统导过来的，先确认大小写和企业微信里一致。

整个流程：

```mermaid
graph TB
    A["读数据库名单<br/>负责人排第一个"] --> B{"名单少于 2 人吗"}
    B -- 是 --> C["停下，不同步<br/>防止把群清空"]
    B -- 否 --> D["appchat/get<br/>读群成员和群主"]
    D --> E["算 toAdd、toDel"]
    E --> F{"群主在 toDel 里吗"}
    F -- 是 --> G["owner = 负责人"]
    F -- 否 --> H["不写 owner"]
    G --> I["列出计划，输入 y 确认"]
    H --> I
    I --> J["一次 appchat/update<br/>再 get 确认"]
```

## 17.3 第 1 步：读两个名单

在 `D:\wecom-chat` 下建项目 `Ch17Demo`，装好两个 NuGet 包（和第 9 章 9.3 节一样）：

```
PS D:\wecom-chat> dotnet new console -n Ch17Demo
PS D:\wecom-chat> cd Ch17Demo
PS D:\wecom-chat\Ch17Demo> dotnet add package Microsoft.Data.SqlClient --version 7.1.1
PS D:\wecom-chat\Ch17Demo> dotnet add package System.Security.Cryptography.Pkcs --version 10.0.16
```

`Program.cs` 整个替换成下面的代码。连接串用的是第 9 章的 Windows 身份验证写法，你用 SQL 登录时照第 9 章 9.3 节改：

```csharp
// Ch17Demo\Program.cs（第 1 步：读两个名单：数据库里的项目成员、企业微信里的群成员）
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";
string projectNo = "2026";
string chatId = "proj" + projectNo;      // 第 8 章的命名规则

// ① 数据库名单：负责人排第一个，后面按账号排序
var dbList = new List<string>();
using (var conn = new SqlConnection(connStr))
{
    conn.Open();
    using var cmd = new SqlCommand(
        "SELECT UserId FROM dbo.ProjectMember WHERE ProjectNo = @ProjectNo ORDER BY IsLeader DESC, UserId", conn);
    cmd.Parameters.AddWithValue("@ProjectNo", projectNo);
    using var reader = cmd.ExecuteReader();
    while (reader.Read())
        dbList.Add(((string)reader["UserId"]).Trim());
}

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ② 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ③ 群成员名单（第 11 章）
var chat = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)chat!["errcode"]! != 0) { Console.WriteLine(chat.ToJsonString()); return; }
string owner = (string)chat["chat_info"]!["owner"]!;
var groupList = chat["chat_info"]!["userlist"]!.AsArray().Select(u => (string)u!).ToList();

Console.WriteLine($"数据库名单（项目 {projectNo}）：{string.Join("、", dbList)}");
Console.WriteLine($"群成员名单（{chatId}）：{string.Join("、", groupList)}，群主 {owner}");
```

```
PS D:\wecom-chat\Ch17Demo> dotnet run
```

### 运行结果（模拟接口 + 沙箱 SQL Server 实测）

```
数据库名单（项目 2026）：wangwu、lisi、zhaoliu
群成员名单（proj2026）：zhangsan、lisi、wangwu，群主 zhangsan
```

**看到什么算对**：数据库名单第一个是负责人 wangwu；群成员是模拟接口里 proj2026 的三个人。

### 拆解

| 代码 | 作用 |
|---|---|
| `ORDER BY IsLeader DESC, UserId` | `bit` 列降序，1 排在 0 前面：负责人排第一个。第 3 步要用「名单第一个人」接任群主 |
| `.Trim()` | 账号前后的空格会让比对失败：`"lisi "` 和 `"lisi"` 在 C# 里不相等 |
| `.AsArray().Select(u => (string)u!).ToList()` | 把 `JsonArray` 变成 `List<string>`，后面才能和数据库名单比。第 16 章用过同样的写法 |
| `"proj" + projectNo` | 从项目编号算出 chatid。如果你没按第 8 章自己指定 chatid，就从第 9 章的 `dbo.WeComAppChat` 里查（比如按 Purpose 或另加一列项目编号） |

## 17.4 第 2 步：算差集并列出

`Program.cs` 整个替换成：

```csharp
// Ch17Demo\Program.cs（第 2 步：两个名单求差集，列出要加的人和要移出的人）
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";
string projectNo = "2026";
string chatId = "proj" + projectNo;      // 第 8 章的命名规则

// ① 数据库名单（第 1 步）
var dbList = new List<string>();
using (var conn = new SqlConnection(connStr))
{
    conn.Open();
    using var cmd = new SqlCommand(
        "SELECT UserId FROM dbo.ProjectMember WHERE ProjectNo = @ProjectNo ORDER BY IsLeader DESC, UserId", conn);
    cmd.Parameters.AddWithValue("@ProjectNo", projectNo);
    using var reader = cmd.ExecuteReader();
    while (reader.Read())
        dbList.Add(((string)reader["UserId"]).Trim());
}

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ② 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ③ 群成员名单（第 1 步）
var chat = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)chat!["errcode"]! != 0) { Console.WriteLine(chat.ToJsonString()); return; }
var groupList = chat["chat_info"]!["userlist"]!.AsArray().Select(u => (string)u!).ToList();

// ④ 差集：A.Except(B) = 在 A 里、不在 B 里的
var toAdd = dbList.Except(groupList).ToList();     // 名单上有、群里没有：要加
var toDel = groupList.Except(dbList).ToList();     // 群里有、名单上没有：要移出
var keep = dbList.Intersect(groupList).ToList();   // 两边都有：不动

Console.WriteLine($"要加的人：{(toAdd.Count == 0 ? "无" : string.Join("、", toAdd))}");
Console.WriteLine($"要移出的人：{(toDel.Count == 0 ? "无" : string.Join("、", toDel))}");
Console.WriteLine($"不动的人：{string.Join("、", keep)}");
```

### 运行结果（模拟接口 + 沙箱 SQL Server 实测）

```
要加的人：zhaoliu
要移出的人：zhangsan
不动的人：wangwu、lisi
```

**看到什么算对**：和 17.2 节用 SQL 算出来的一样。

### 拆解

| 代码 | 作用 |
|---|---|
| `dbList.Except(groupList)` | 在 dbList 里、不在 groupList 里的。结果是一个「延迟执行」的序列，`.ToList()` 让它马上算出来，后面多次使用时不会重复计算 |
| `groupList.Except(dbList)` | 方向反过来，结果完全不同。写反了就会把该加的人移出、该移出的人加进来，所以变量名一定要写清楚 `toAdd`、`toDel` |
| `dbList.Intersect(groupList)` | 交集：两边都有的。只用来显示，不参与请求 |
| `Except` 会去重 | 名单里同一个账号出现两次，结果里只出现一次。本章的表有主键，本来就不会重复 |

这一步只读不写，可以反复运行。它本身就是一种「预览」：练习 1 把它和第 3 步合成一个程序，用参数切换。

## 17.5 第 3 步：确认后一次提交

### 为什么是一次 update，不是三次

`appchat/update` 的四个字段可以写在同一次调用里（第 13 章 13.2 节）。这一次要加人、移出、换群主，正好三个字段一起写：

![加人、移出、换群主，放在同一次 update 里](images/ch17-02-一次update提交.png)

| 一次提交 | 分三次提交 |
|---|---|
| 一次调用，占一次「每小时 1000 次」的额度 | 三次 |
| 移出群主和指定新群主在同一次里，满足第 16 章的规则 | 先移出群主就报 86005 |
| 有一个账号不对时，整次不生效（模拟接口实测返回 86007，群不变；⚠ 真实服务器是否整次不生效未实测） | 前两次成功、第三次失败，群停在半路 |

### JsonObject：按条件拼请求体

请求体里的字段要看情况：没有要加的人，就不该有 `add_user_list`；群主没被移出，就不该写 `owner`（写了就是换群主）。匿名对象的属性在写代码时就定死了，做不到「有时有、有时没有」。这时用 **`JsonObject`**：

| 写法 | 意思 |
|---|---|
| `var body = new JsonObject { ["chatid"] = chatId };` | 建一个 JSON 对象，先放一个字段。`JsonObject` 就是可以随时加字段的 `JsonNode`，第 4 章起读返回值用的也是这一族类型 |
| `body["owner"] = newOwner;` | 加一个字符串字段，像往 `Dictionary` 里放一项 |
| `body["add_user_list"] = JsonSerializer.SerializeToNode(toAdd);` | 把 `List<string>` 变成 JSON 数组再放进去 |
| `PostAsJsonAsync(地址, body, json)` | 和发匿名对象一样发出去，同样用 `json` 设置 |

`Program.cs` 整个替换成：

```csharp
// Ch17Demo\Program.cs（第 3 步：确认后一次 update 提交；群主被移出时由负责人接任）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";
string projectNo = "2026";
string chatId = "proj" + projectNo;      // 第 8 章的命名规则

// ① 数据库名单：负责人排第一个（第 1 步）
var dbList = new List<string>();
using (var conn = new SqlConnection(connStr))
{
    conn.Open();
    using var cmd = new SqlCommand(
        "SELECT UserId FROM dbo.ProjectMember WHERE ProjectNo = @ProjectNo ORDER BY IsLeader DESC, UserId", conn);
    cmd.Parameters.AddWithValue("@ProjectNo", projectNo);
    using var reader = cmd.ExecuteReader();
    while (reader.Read())
        dbList.Add(((string)reader["UserId"]).Trim());
}
// 名单为空多半是查错了项目或数据还没录。照着同步会把群里的人全部移出，所以直接停下
if (dbList.Count < 2) { Console.WriteLine($"项目 {projectNo} 的名单只有 {dbList.Count} 人，不同步"); return; }

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ② 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ③ 群成员名单和群主
var chat = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)chat!["errcode"]! != 0) { Console.WriteLine(chat.ToJsonString()); return; }
string owner = (string)chat["chat_info"]!["owner"]!;
var groupList = chat["chat_info"]!["userlist"]!.AsArray().Select(u => (string)u!).ToList();

// ④ 差集（第 2 步）
var toAdd = dbList.Except(groupList).ToList();
var toDel = groupList.Except(dbList).ToList();
if (toAdd.Count == 0 && toDel.Count == 0) { Console.WriteLine("群成员和名单一致，不用同步"); return; }

// ⑤ 群主要被移出时，必须同时指定新群主（第 16 章）。名单第一个人就是负责人
string? newOwner = toDel.Contains(owner) ? dbList[0] : null;

Console.WriteLine($"同步 {chatId}：");
Console.WriteLine($"  加入：{(toAdd.Count == 0 ? "无" : string.Join("、", toAdd))}");
Console.WriteLine($"  移出：{(toDel.Count == 0 ? "无" : string.Join("、", toDel))}");
if (newOwner != null) Console.WriteLine($"  群主：{owner} 要被移出，由 {newOwner} 接任");
Console.Write("确认执行吗？输入 y 执行，其他键取消：");
if (Console.ReadLine()?.Trim().ToLower() != "y") { Console.WriteLine("已取消，什么都没改"); return; }

// ⑥ 按条件拼请求体：没有要加的人就不写 add_user_list，不换群主就不写 owner。
//    匿名对象的属性是固定的，做不到「有时有、有时没有」，所以这里用 JsonObject
var body = new JsonObject { ["chatid"] = chatId };
if (toAdd.Count > 0) body["add_user_list"] = JsonSerializer.SerializeToNode(toAdd);
if (toDel.Count > 0) body["del_user_list"] = JsonSerializer.SerializeToNode(toDel);
if (newOwner != null) body["owner"] = newOwner;

var resp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", body, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }

// ⑦ 再查一次确认（第 13 章的习惯）
var after = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)after!["errcode"]! != 0) { Console.WriteLine(after.ToJsonString()); return; }
var a = after["chat_info"]!;
Console.WriteLine($"同步完成：群主 {a["owner"]}，成员 {a["userlist"]!.ToJsonString()}");
```

### 运行结果（模拟接口 + 沙箱 SQL Server 实测，键盘输入 y）

```
同步 proj2026：
  加入：zhaoliu
  移出：zhangsan
  群主：zhangsan 要被移出，由 wangwu 接任
确认执行吗？输入 y 执行，其他键取消：同步完成：群主 wangwu，成员 ["lisi","wangwu","zhaoliu"]
```

沙箱里 y 是由测试脚本从标准输入喂进去的，屏幕上看不到它，所以「取消：」后面紧接着下一行输出。你在键盘上输入时，会看到 `y` 和换行。

模拟接口收到的 update 请求体（实测）：

```
{"chatid":"proj2026","add_user_list":["zhaoliu"],"del_user_list":["zhangsan"],"owner":"wangwu"}
```

输入 n 时（实测）：

```
确认执行吗？输入 y 执行，其他键取消：已取消，什么都没改
```

**看到什么算对**：同步后的成员和数据库名单一样（顺序可以不同），群主是负责人 wangwu。

⚠ 真实企业的成功输出未实机验证。连真实服务器（✅ 真实服务器，在 gettoken 停下）：

```
{"errcode":40013,"errmsg":"invalid corpid, hint: [1797460228593752709742451], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

### 拆解

| 代码 | 作用 |
|---|---|
| `if (dbList.Count < 2) … return;` | 名单少于 2 人就不同步。为什么，看 17.6 节改坏 2 |
| `if (toAdd.Count == 0 && toDel.Count == 0)` | 已经一致就不调 update，不占调用次数 |
| `toDel.Contains(owner) ? dbList[0] : null` | 只有群主要被移出时才指定新群主。`dbList[0]` 是负责人（第 1 步的排序）；名单里没有负责人时，就是按账号排第一的人 |
| `string?` | 可以为 null 的字符串。`null` 表示「不换群主」，后面靠它决定写不写 `owner` |
| `Console.ReadLine()?.Trim().ToLower() != "y"` | 第 14 章的确认写法。没有键盘时 `ReadLine()` 返回 null，按取消处理 |
| 最后再 get 一次 | 第 13 章的习惯：errcode 是 0，再亲眼看一下结果 |

为什么新群主一定在同步后的群里？同步后的群成员就是数据库名单，而 `dbList[0]` 本来就在名单里。所以不会出现第 16 章改坏 1 的「新群主不在群里」。

## 17.6 改坏一处试试

### 改坏 1：名单里有不存在的账号

在项目成员表里多录一个通讯录里没有的账号 `sunqi7`（本来想录 sunqi）：

```sql
-- code\ch17\sql\02-bad-userid.sql（第 17 章改坏 1 用：名单里录了一个通讯录里没有的账号）
INSERT INTO dbo.ProjectMember (ProjectNo, UserId, UserName, IsLeader) VALUES ('2026', 'sunqi7', N'孙七', 0);
```

运行第 3 步，输入 y。运行结果（模拟接口 + 沙箱 SQL Server 实测）：

```
同步 proj2026：
  加入：sunqi7、zhaoliu
  移出：zhangsan
  群主：zhangsan 要被移出，由 wangwu 接任
确认执行吗？输入 y 执行，其他键取消：{"errcode":86007,"errmsg":"invalid chat member, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=86007"}
```

86007 是「不合法的群成员」。模拟接口里，只要有一个账号不对，**整次 update 都不生效**：赵六没加进去，张三也没移出。真实服务器是不是这样，⚠ 未实测；官方文档没有写部分成功的情况。

这也是先列出再确认的好处：列表里的 `sunqi7` 一眼就能看出不对。程序里也可以事先检查账号，但那要调通讯录接口（不在本书范围），所以本书靠人看。

### 改坏 2：名单为空

项目成员被误删了，名单是空的：

```sql
-- code\ch17\sql\03-empty-list.sql（第 17 章改坏 2 用：2026 项目的成员被误删了，名单是空的）
DELETE FROM dbo.ProjectMember WHERE ProjectNo = '2026';
```

运行第 3 步（模拟接口 + 沙箱 SQL Server 实测）：

```
项目 2026 的名单只有 0 人，不同步
```

程序在调接口之前就停下了。把 `if (dbList.Count < 2) …` 这一行删掉再运行（模拟接口 + 实测，堆栈省略）：

```
Unhandled exception. System.ArgumentOutOfRangeException: Index was out of range. Must be non-negative and less than the size of the collection. (Parameter 'index')
```

这次是选新群主时 `dbList[0]` 越界，碰巧崩在了调接口之前。名单为空时 toDel 就是群里的全部成员。如果你的程序换了选新群主的写法（比如另外查一次负责人，不用 `dbList[0]`），程序就不会崩，请求会带着「移出全部成员」发出去。名单为空几乎都是数据出了问题（查错项目、导入失败、误删），不是「项目真的没人了」。所以**名单为空时不同步**，而不是「把群清空」。项目真的结束了，按第 18 章停用群。

为什么是「少于 2 人」而不是「等于 0」：建群至少要 2 人（第 7 章），只剩 1 个人的群也没有意义（第 14 章练习 2）。

做完改坏 1、2，把测试数据恢复原样：先执行 `03-empty-list.sql` 清空 2026 项目的名单，再执行一次 `01-project-member.sql`。直接再执行 `01-project-member.sql` 会因为主键重复报 2627（第 9 章）。

## 17.7 出错了怎么办

| 错误 | 含义 | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| errcode 86007 | 不合法的群成员 | 名单里有通讯录里没有的账号；账号写成了姓名 | 修正名单后重新同步 | 模拟接口；真实服务器 ⚠ 未实测 |
| errcode 86005 | 群主不合法 | 自己改了选群主的写法，新群主不在同步后的群里 | 新群主从数据库名单里选 | 模拟接口（第 16 章）；真实服务器 ⚠ 未实测 |
| errcode 86003 | chatid 不存在 | 项目的群还没建；chatid 规则不对 | 先建群（第 9 章），练习 2 里跳过 | 模拟接口；真实服务器 ⚠ 未实测 |
| errcode 86008 | 不是本应用建的群 | Secret 用错了应用 | 用建群的那个应用的 Secret | 模拟接口（第 11 章）；真实服务器 ⚠ 未实测 |
| errcode 40013 | 不合法的企业 ID | 企业 ID 写错 | 到管理后台「我的企业」复制 | ✅ 真实服务器 |
| 「名单只有 0 人，不同步」 | 程序自己的保护 | 项目编号写错、名单被删 | 先查表 | ✅ 沙箱实测 |
| 同一个人每次都被「加入」又「移出」 | 大小写或空格不一致 | 表里是 `LiSi`，企业微信里是 `lisi` | 统一成企业微信里的写法；读出来先 `Trim()` | ⚠ 未实测 |

---

## 🧱 类比

这一章和你在 SQL 里做的**按源表同步目标表**是一回事：

| 数据同步 | 本章 |
|---|---|
| 源表（准的） | `dbo.ProjectMember` |
| 目标表（要跟着变） | 群成员 |
| `INSERT … SELECT … EXCEPT …`：源有目标没有的，插进去 | `toAdd` → `add_user_list` |
| `DELETE … WHERE NOT EXISTS (源)`：目标有源没有的，删掉 | `toDel` → `del_user_list` |
| `MERGE` 一条语句做完插入和删除 | 一次 update 同时带 add 和 del |
| 源表是空的时候先别执行，不然目标表被清空 | 名单少于 2 人不同步 |
| 先 `SELECT` 看要改哪些行，再把 `SELECT` 换成 `DELETE` | 先列出（练习 1 的预览模式），再执行 |

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 该加的人被移出了、该移出的人被加进来了 | `Except` 的方向写反了 | 变量名写成 `toAdd`、`toDel`，运行前先看列表 |
| 群里的人全被移出了 | 名单为空也照样同步 | 名单少于 2 人不同步 |
| 86005，群主不合法 | 移出群主时没写 owner，或者新群主不在同步后的群里 | 群主在 toDel 里时，从数据库名单里选新群主 |
| 群主在手机上拉进来的同事，第二天被程序移出了 | 同步以表为准 | 事先和业务说清楚；或者只加不移出 |
| 同一个人每次同步都在「加入」和「移出」里出现 | 账号大小写、空格不一致 | 统一写法，读出来先 `Trim()` |
| 定时运行时什么都不做 | 第 3 步要键盘输入 y，定时任务没有键盘 | 练习 1：用 `--preview` 参数区分预览和执行 |

## 🎯 动手练习

### 练习 1：只列出不执行（预览模式）

改造第 3 步：运行时带参数 `--preview`，只列出要加、要移出、要换的群主，**不调用 `appchat/update`**；不带参数时直接执行，不再要求键盘输入 y（这样第 31 章的定时任务也能跑）。

```
PS D:\wecom-chat\Ch17Demo> dotnet run -- --preview
PS D:\wecom-chat\Ch17Demo> dotnet run
```

**验收标准**：

- 带 `--preview` 时输出计划和「预览模式，没有调用 appchat/update」，模拟接口的日志里没有 update 请求；
- 不带参数时直接同步，输出带时间的「已同步 proj2026」；
- update 失败时程序的退出码不是 0。退出码（exit code）是程序结束时交给操作系统的一个整数，0 表示成功；C# 里给 `Environment.ExitCode` 赋值就能设置。在 PowerShell 里运行完输入 `$LASTEXITCODE` 就能看到它，第 31 章的任务计划程序也靠它判断成功还是失败。

### 练习 2：同步多个项目群

表里有几个项目，就同步几个群。在测试数据的基础上再加一个项目 2027001（孙七、张三），它的群还没建：

```sql
-- code\ch17\sql\05-two-projects.sql（第 17 章练习 2 用：再加一个项目 2027001，它的群还没建）
INSERT INTO dbo.ProjectMember (ProjectNo, UserId, UserName, IsLeader) VALUES
('2027001', 'sunqi',    N'孙七', 1),
('2027001', 'zhangsan', N'张三', 0);
```

**验收标准**：

- proj2026 照常同步，输出「加入 1 人，移出 1 人，群主换成 wangwu」；
- proj2027001 输出「群还没建，跳过」，不影响 proj2026；
- 整个程序只取一次 access_token。

卡住了看文末参考答案。

## 📌 一句话总结

名单互相 Except 得到加和减，群主被移出就指定新群主，一次 update 提交。

## 下一章

项目结束了，群也用不着了，可是接口不能解散群。第 18 章讲 [群用完了怎么办](ch18-retire-chat.md)。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：`args` 是顶级语句里自带的命令行参数数组。`dotnet run -- --preview` 里，第一个 `--` 告诉 dotnet「后面的参数交给程序」，程序收到的是 `--preview`。预览模式在调 update 之前 `return`；执行模式把第 3 步的 `ReadLine` 那两行去掉。

```csharp
// Ch17Demo\Program.cs（练习 1 参考答案：带 --preview 时只列出，不执行）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";
string projectNo = "2026";
string chatId = "proj" + projectNo;      // 第 8 章的命名规则

// dotnet run -- --preview：只列出要做的事。没有这个参数才真的执行（不再问 y，定时任务里也能跑）
bool preview = args.Contains("--preview");

// ① 数据库名单（第 3 步）
var dbList = new List<string>();
using (var conn = new SqlConnection(connStr))
{
    conn.Open();
    using var cmd = new SqlCommand(
        "SELECT UserId FROM dbo.ProjectMember WHERE ProjectNo = @ProjectNo ORDER BY IsLeader DESC, UserId", conn);
    cmd.Parameters.AddWithValue("@ProjectNo", projectNo);
    using var reader = cmd.ExecuteReader();
    while (reader.Read())
        dbList.Add(((string)reader["UserId"]).Trim());
}
if (dbList.Count < 2) { Console.WriteLine($"项目 {projectNo} 的名单只有 {dbList.Count} 人，不同步"); return; }

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ② 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ③ 群成员名单和群主
var chat = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
if ((int)chat!["errcode"]! != 0) { Console.WriteLine(chat.ToJsonString()); return; }
string owner = (string)chat["chat_info"]!["owner"]!;
var groupList = chat["chat_info"]!["userlist"]!.AsArray().Select(u => (string)u!).ToList();

// ④ 差集和新群主（第 3 步）
var toAdd = dbList.Except(groupList).ToList();
var toDel = groupList.Except(dbList).ToList();
if (toAdd.Count == 0 && toDel.Count == 0) { Console.WriteLine("群成员和名单一致，不用同步"); return; }
string? newOwner = toDel.Contains(owner) ? dbList[0] : null;

Console.WriteLine($"{(preview ? "[预览] " : "")}同步 {chatId}：");
Console.WriteLine($"  加入：{(toAdd.Count == 0 ? "无" : string.Join("、", toAdd))}");
Console.WriteLine($"  移出：{(toDel.Count == 0 ? "无" : string.Join("、", toDel))}");
if (newOwner != null) Console.WriteLine($"  群主：{owner} 要被移出，由 {newOwner} 接任");

// ⑤ 预览模式到此为止：上面这几行就是「要做的事」，一次接口都不改
if (preview) { Console.WriteLine("预览模式，没有调用 appchat/update。去掉 --preview 再运行才会执行"); return; }

var body = new JsonObject { ["chatid"] = chatId };
if (toAdd.Count > 0) body["add_user_list"] = JsonSerializer.SerializeToNode(toAdd);
if (toDel.Count > 0) body["del_user_list"] = JsonSerializer.SerializeToNode(toDel);
if (newOwner != null) body["owner"] = newOwner;

var resp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", body, json);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); Environment.ExitCode = 1; return; }
Console.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} 已同步 {chatId}");
```

带 `--preview` 运行（模拟接口 + 沙箱 SQL Server 实测）：

```
[预览] 同步 proj2026：
  加入：zhaoliu
  移出：zhangsan
  群主：zhangsan 要被移出，由 wangwu 接任
预览模式，没有调用 appchat/update。去掉 --preview 再运行才会执行
```

模拟接口的日志里只有 gettoken 和一次 get，没有 update（实测）：

```
GET /cgi-bin/gettoken?corpid=ww1234567890abcdef&corpsecret=%E8%87%AA%E5%BB%BA%E5%BA%94%E7%94%A8%E7%9A%84Secret
GET /cgi-bin/appchat/get?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef&chatid=proj2026
```

不带参数运行（模拟接口 + 沙箱 SQL Server 实测）：

```
同步 proj2026：
  加入：zhaoliu
  移出：zhangsan
  群主：zhangsan 要被移出，由 wangwu 接任
2026-12-16 22:30:03 已同步 proj2026
```

在 VS 里调试时，参数写在「项目属性 → 调试 → 常规 → 打开调试启动配置文件 UI → 命令行参数」里（⚠ 菜单路径未实机验证）。

预览模式适合两种用法：上线前先跑几天预览、把输出发给业务部门核对；定时任务里先跑一次预览写日志，再跑一次执行。

### 练习 2 参考答案

思路：先把全部项目的名单一次读进 `Dictionary<项目编号, 成员列表>`，再逐个项目做第 3 步的事。和第 12 章一样，单个项目的错误用 `continue`。

```csharp
// Ch17Demo\Program.cs（练习 2 参考答案：表里有几个项目，就同步几个群）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";

// ① 一次把全部项目的名单读出来：项目编号 → 成员列表（负责人排第一个）
var lists = new Dictionary<string, List<string>>();
using (var conn = new SqlConnection(connStr))
{
    conn.Open();
    using var cmd = new SqlCommand(
        "SELECT ProjectNo, UserId FROM dbo.ProjectMember ORDER BY ProjectNo, IsLeader DESC, UserId", conn);
    using var reader = cmd.ExecuteReader();
    while (reader.Read())
    {
        string no = ((string)reader["ProjectNo"]).Trim();
        if (!lists.ContainsKey(no)) lists[no] = new List<string>();
        lists[no].Add(((string)reader["UserId"]).Trim());
    }
}

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ② 取 access_token（第 4 章讲过）。只取一次，全部项目共用
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ③ 逐个项目同步。一个项目出问题 continue，不影响下一个（第 12 章）
foreach (var (projectNo, dbList) in lists)
{
    string chatId = "proj" + projectNo;
    if (dbList.Count < 2) { Console.WriteLine($"{chatId}：名单只有 {dbList.Count} 人，跳过"); continue; }

    var chat = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
    int errcode = (int)chat!["errcode"]!;
    if (errcode == 86003) { Console.WriteLine($"{chatId}：群还没建，跳过（按第 9 章先建群）"); continue; }
    if (errcode != 0) { Console.WriteLine($"{chatId}：查询失败 {errcode}，跳过"); continue; }
    string owner = (string)chat["chat_info"]!["owner"]!;
    var groupList = chat["chat_info"]!["userlist"]!.AsArray().Select(u => (string)u!).ToList();

    var toAdd = dbList.Except(groupList).ToList();
    var toDel = groupList.Except(dbList).ToList();
    if (toAdd.Count == 0 && toDel.Count == 0) { Console.WriteLine($"{chatId}：已经一致"); continue; }
    string? newOwner = toDel.Contains(owner) ? dbList[0] : null;

    var body = new JsonObject { ["chatid"] = chatId };
    if (toAdd.Count > 0) body["add_user_list"] = JsonSerializer.SerializeToNode(toAdd);
    if (toDel.Count > 0) body["del_user_list"] = JsonSerializer.SerializeToNode(toDel);
    if (newOwner != null) body["owner"] = newOwner;

    var resp = await http.PostAsJsonAsync($"appchat/update?access_token={token}", body, json);
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"{chatId}：同步失败 {result["errcode"]}"); continue; }
    Console.WriteLine($"{chatId}：加入 {toAdd.Count} 人，移出 {toDel.Count} 人{(newOwner != null ? $"，群主换成 {newOwner}" : "")}");
}
```

运行结果（模拟接口 + 沙箱 SQL Server 实测）：

```
proj2026：加入 1 人，移出 1 人，群主换成 wangwu
proj2027001：群还没建，跳过（按第 9 章先建群）
```

模拟接口的日志：gettoken 只有一次（实测）：

```
GET /cgi-bin/gettoken?corpid=ww1234567890abcdef&corpsecret=%E8%87%AA%E5%BB%BA%E5%BA%94%E7%94%A8%E7%9A%84Secret
GET /cgi-bin/appchat/get?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef&chatid=proj2026
POST /cgi-bin/appchat/update?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"chatid":"proj2026","add_user_list":["zhaoliu"],"del_user_list":["zhangsan"],"owner":"wangwu"}
GET /cgi-bin/appchat/get?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef&chatid=proj2027001
```

| 写法 | 为什么 |
|---|---|
| `ORDER BY ProjectNo, IsLeader DESC, UserId` | 一个项目的行挨在一起，每个项目里负责人排第一 |
| `foreach (var (projectNo, dbList) in lists)` | 把字典的每一项拆成「键、值」两个变量，比写 `kv.Key`、`kv.Value` 好读 |
| 86003 单独提示 | 项目立了、群还没建是正常情况，提示该做什么，不当成错误 |

这个程序会直接执行，没有确认。正式使用时和练习 1 合起来：先 `--preview` 看全部项目的计划，再执行。项目多时注意每小时 1000 次的改群限制（第 1 章 1.5 节）。
