# 第 12 章 组合：查询所有程序建的群

## 这一章解决什么问题

程序跑了一段时间，建了十几个群。领导问：「现在程序管着哪些群？每个群叫什么、群主是谁、有几个人？」

企业微信没有「列出全部群」的接口，第 11 章的 `appchat/get` 一次只查一个群。办法是把前面两章组合起来：**从第 9 章的 `dbo.WeComAppChat` 表里读出全部 chatid，逐个调 `appchat/get`**，输出一份清单。查不到的群标出来，群名、群主被人在手机上改过的，以企业微信为准写回数据库。

## 开始之前

- 前面几章你已经会了：
  - 第 9 章：`dbo.WeComAppChat` 表的结构，`SqlConnection` + 参数化 `SqlCommand`；
  - 第 11 章：`appchat/get` 按 chatid 查群名、群主、成员，返回里的 `chat_info`；86003（chatid 不存在）、86008（别的应用建的群）。
- 需要的环境：和第 9 章一样，Windows + VS 2026 + .NET 10 SDK + SQL Server，项目装好 `Microsoft.Data.SqlClient` 7.1.1 和 `System.Security.Cryptography.Pkcs` 10.0.16（第 9 章 9.3 节）。
- 本章预计用时：50 分钟。

本章**没有新概念**，全是第 9、11 章学过的东西。`SqlDataReader` 你在 WebForm 里用过，这里的用法一样。

第 1、2 步只读不写，可以放心反复运行；第 3 步会改数据库，不改企业微信。

---

## 12.1 要解决的问题

| 想知道的事 | 从哪里来 |
|---|---|
| 程序建过哪些群 | 只能从自己的表里来：`dbo.WeComAppChat` |
| 每个群**现在**叫什么、群主是谁、几个人 | `appchat/get`，一个群调一次 |
| 表里记的还准不准 | 两边比一比 |
| 有没有表里有、企业微信里查不到的群 | `appchat/get` 返回 86003 或 86008 的那些 |

**用在什么场景**：

| 场景 | 怎么用 |
|---|---|
| 定期盘点（比如每周一次） | 输出清单给管理员看；顺手把改过的群名写回表里 |
| 员工离职前，找出他在哪些群（第 14 章 14.5 节的第 1 步） | 逐个查 `userlist`，看里面有没有他 |
| 页面上显示群列表前，先让表里的群名是新的 | 定时跑第 3 步，页面直接读表（第 11 章 11.6 节） |

**什么时候不该用**：

| 情况 | 问题 | 更合适的做法 |
|---|---|---|
| 每打开一次页面就跑一遍 | 几十个群就要几十次调用，慢，而且占调用次数 | 定时跑，页面读表 |
| 只关心一两个群 | 不用全查 | 直接用第 11 章的程序查那一两个 |
| 想找手机上手动拉的群 | 表里没有，接口也查不了 | 这类群程序管不了（第 1 章 1.4 节） |

## 12.2 思路

![查询所有程序建的群：读表，逐个查，比对](images/ch12-01-读表逐个查询的思路.png)

```mermaid
graph TB
    A["读表：IsActive = 1 的群<br/>放进 List，关连接"] --> B["取一次 access_token"]
    B --> C["对每个群调 appchat/get"]
    C --> D{"errcode 是 0 吗"}
    D -- 不是 --> E["记进「查不到的群」<br/>continue，查下一个"]
    D -- 是 --> F["和库里的群名、群主比对"]
    F --> G["输出清单；第 3 步写回不一致的行"]
```

三个要点：

| 要点 | 为什么 |
|---|---|
| 先把表读完放进 `List`，再调接口 | 调接口要等网络，不应该一直占着数据库连接；而且一个连接上 reader 没关时不能再执行别的命令（12.6 节改坏 2） |
| 一个 access_token 查完全部群 | token 有效 2 小时（第 4 章），不用每个群取一次 |
| 查不到的群不能让程序停下 | 一个错误的 chatid 不应该挡住其他群的盘点（12.6 节改坏 1） |

### 本章的测试数据

本章在第 9 章的空表里放了 4 行，正好对应 4 种情况。和模拟接口里已有的群对照：

![本章测试数据：表里 4 行，appchat/get 的结果各不相同](images/ch12-02-表里四行的查询结果.png)

在 SSMS 里先执行第 9 章的 `01-create-table.sql`（表已经有了就跳过），再在 `WeComDemo` 库里执行下面的脚本（存成 `D:\wecom-chat\02-test-data.sql` 打开，或者直接粘进「新建查询」窗口，按 F5）。

第 9 章练习时表里已经写过 `proj2027001` 等行的话，清单会多出这几行，`proj2027001` 还会因为模拟接口里没有这个群而报 86003。想和本章的输出一模一样，先执行 `DELETE FROM dbo.WeComAppChat;` 清空表（只在练习库里这样做）。这个脚本只能执行一次，第二次会报主键冲突 2627（第 9 章 9.6 节）：

```sql
-- code\ch12\sql\02-test-data.sql（第 12 章：测试数据，先执行第 9 章的 01-create-table.sql）
-- 4 行对应 4 种情况，和模拟接口里已有的群对照：
--   proj2026  正常，群名和企业微信一致
--   notice01  正常，但库里存的是旧群名（有人在手机上把群名改成了「销售部通知群」）
--   other001  群存在，但是别的应用建的，appchat/get 返回 86008
--   proj2099  企业微信里没有这个群（建群失败后手工录错了），appchat/get 返回 86003
INSERT INTO dbo.WeComAppChat (ChatId, ChatName, OwnerId, Purpose, CreateTime) VALUES
('proj2026', N'2026年超声项目群', 'zhangsan', N'2026年超声项目', '2026-01-05 09:30'),
('notice01', N'销售部群',         'wangwu',   N'销售部日常通知', '2026-02-10 14:00'),
('other001', N'别的应用建的群',   'sunqi',    NULL,              '2026-03-01 10:00'),
('proj2099', N'2099年测试项目群', 'zhangsan', N'录错的测试数据', '2026-04-20 16:45');
```

连你自己的企业时，表里放你在第 7–9 章真正建过的群，再手工加一行不存在的 chatid（比如 `proj2099`）就能看到 86003。

## 12.3 第 1 步：从表里读出全部 chatid

建项目 `Ch12Demo`，装好两个 NuGet 包（第 9 章 9.3 节），`Program.cs` 整个替换成：

```csharp
// Ch12Demo\Program.cs（第 1 步：从 dbo.WeComAppChat 读出全部在用的群）
using Microsoft.Data.SqlClient;

string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";

using var conn = new SqlConnection(connStr);
conn.Open();
using var cmd = new SqlCommand(
    "SELECT ChatId, ChatName, OwnerId, CreateTime FROM dbo.WeComAppChat WHERE IsActive = 1 ORDER BY CreateTime", conn);
using var reader = cmd.ExecuteReader();

int count = 0;
while (reader.Read())
{
    // 和 WebForm 里一样按列名取值；datetime2 读出来是 DateTime
    string chatId = (string)reader["ChatId"];
    string chatName = (string)reader["ChatName"];
    string ownerId = (string)reader["OwnerId"];
    DateTime createTime = (DateTime)reader["CreateTime"];
    Console.WriteLine($"{chatId,-10} {createTime:yyyy-MM-dd}  群主 {ownerId,-9} {chatName}");
    count++;
}
Console.WriteLine($"共 {count} 个在用的群");
```

```
PS D:\wecom-chat\Ch12Demo> dotnet run
```

### 运行结果（沙箱 SQL Server 实测）

```
proj2026   2026-01-05  群主 zhangsan  2026年超声项目群
notice01   2026-02-10  群主 wangwu    销售部群
other001   2026-03-01  群主 sunqi     别的应用建的群
proj2099   2026-04-20  群主 zhangsan  2099年测试项目群
共 4 个在用的群
```

**看到什么算对**：4 行，按建群时间排序，最后一行「共 4 个」。这一步不连企业微信。

### 拆解

| 代码 | 作用 |
|---|---|
| `WHERE IsActive = 1` | 停用的群（第 18 章）不再盘点 |
| `ORDER BY CreateTime` | 清单按建群先后排，看起来有条理 |
| `cmd.ExecuteReader()` + `while (reader.Read())` | 和 WebForm 里一样，一行一行往下读 |
| `(string)reader["ChatId"]` | 按列名取值再强制转换。列允许 NULL 时（比如 Purpose），值是 `DBNull.Value`，直接转 `string` 会抛异常，要先判断 `reader["Purpose"] is DBNull` |
| `(DateTime)reader["CreateTime"]` | `datetime2` 列读出来是 `DateTime` |
| `{chatId,-10}` | 字符串插值里的对齐：左对齐，占 10 个字符宽，让清单对整齐 |

## 12.4 第 2 步：逐个查询并输出清单

`Program.cs` 整个替换成：

```csharp
// Ch12Demo\Program.cs（第 2 步：逐个调 appchat/get，输出清单，查不到的跳过并记下来）
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";

// ① 先把表里的群全部读进一个 List，读完就关连接。后面调接口要花时间，不占着连接
var chats = new List<(string ChatId, string ChatName)>();
using (var conn = new SqlConnection(connStr))
{
    conn.Open();
    using var cmd = new SqlCommand(
        "SELECT ChatId, ChatName FROM dbo.WeComAppChat WHERE IsActive = 1 ORDER BY CreateTime", conn);
    using var reader = cmd.ExecuteReader();
    while (reader.Read())
        chats.Add((((string)reader["ChatId"]).Trim(), (string)reader["ChatName"]));   // Trim：防止录入时多了空格
}
Console.WriteLine($"表里有 {chats.Count} 个在用的群，逐个查询：");

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ② 取 access_token（第 4 章讲过）。一个 token 查完全部群，不用每个群取一次
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ③ 逐个查。一个群查不到，记下来，接着查下一个
var failed = new List<string>();
foreach (var c in chats)
{
    var result = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={c.ChatId}");
    int errcode = (int)result!["errcode"]!;
    if (errcode != 0)
    {
        string reason = ((string)result["errmsg"]!).Split(',')[0];   // 只要逗号前的错误说明，去掉 hint 等
        Console.WriteLine($"× {c.ChatId,-10} 查询失败 {errcode}：{reason}");
        failed.Add($"{c.ChatId}（{errcode}）");
        continue;                     // 不是 return：别的群还要查
    }

    var info = result["chat_info"]!;
    string name = (string)info["name"]!;
    int memberCount = info["userlist"]!.AsArray().Count;
    Console.WriteLine($"√ {c.ChatId,-10} {name}  群主 {info["owner"]}  {memberCount} 人");
    if (name != c.ChatName)
        Console.WriteLine($"    群名和库里不一致：库里是「{c.ChatName}」，企业微信里是「{name}」");
}

Console.WriteLine($"查询完毕：成功 {chats.Count - failed.Count} 个，失败 {failed.Count} 个");
if (failed.Count > 0) Console.WriteLine($"查不到的群：{string.Join("、", failed)}");
```

### 运行结果（模拟接口 + 沙箱 SQL Server 实测）

```
表里有 4 个在用的群，逐个查询：
√ proj2026   2026年超声项目群  群主 zhangsan  3 人
√ notice01   销售部通知群  群主 wangwu  3 人
    群名和库里不一致：库里是「销售部群」，企业微信里是「销售部通知群」
× other001   查询失败 86008：not allowed to operate chat created by other app
× proj2099   查询失败 86003：chatid not exist
查询完毕：成功 2 个，失败 2 个
查不到的群：other001（86008）、proj2099（86003）
```

**看到什么算对**：4 个群都查了，没有因为 other001 出错就停下；notice01 多一行「群名和库里不一致」；最后汇总成功 2 个、失败 2 个。

模拟接口收到的请求：一次 gettoken，4 次 get（实测）：

```
GET /cgi-bin/gettoken?corpid=ww1234567890abcdef&corpsecret=%E8%87%AA%E5%BB%BA%E5%BA%94%E7%94%A8%E7%9A%84Secret
GET /cgi-bin/appchat/get?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef&chatid=proj2026
GET /cgi-bin/appchat/get?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef&chatid=notice01
GET /cgi-bin/appchat/get?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef&chatid=other001
GET /cgi-bin/appchat/get?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef&chatid=proj2099
```

⚠ 真实企业的成功输出未实机验证；86003、86008 是模拟接口按官方错误码表返回的，真实服务器 ⚠ 未实测。连真实服务器（✅ 真实服务器，先读完表，再在 gettoken 停下）：

```
表里有 4 个在用的群，逐个查询：
{"errcode":40013,"errmsg":"invalid corpid, hint: [1797459794183703952464209], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

### 拆解

| 代码 | 作用 |
|---|---|
| `List<(string ChatId, string ChatName)>` | 元组（tuple）列表：每个元素是一对值，有名字 `c.ChatId`、`c.ChatName`。只在这个程序里用，不值得为它定义一个类 |
| `using (var conn = …) { … }` 带大括号 | 读完表，出了大括号连接就关了。和第 9 章的 `using var` 不同：那里连接要用到程序结束，这里只用一小段 |
| `.Trim()` | 表里的 chatid 如果是从 Excel 导入的，末尾可能带空格。第 11 章 11.7 节说过 |
| `continue` | 查不到就跳到下一个群。这是本章最重要的一个词，改成 `return` 看 12.6 节改坏 1 |
| `failed.Add(…)` | 查不到的群先攒着，最后一起输出，管理员一眼能看到要处理哪些 |
| `.Split(',')[0]` | errmsg 是 `chatid not exist, hint: [...], from ip: ...`，只取第一个逗号前面的说明，清单短一些 |
| `name != c.ChatName` | 两边群名不一样时提示。这一步只提示，第 3 步才写回 |

两种查不到的情况，处理不一样：

| errcode | 含义 | 常见原因 | 怎么处理 |
|---|---|---|---|
| 86003 | chatid 不存在 | 表里录错了；或者程序用的是「先写库、后建群」的顺序，建群失败后表里留下了一行（第 9 章 9.5 节说的反面做法） | 核对后删掉这一行，或者把 IsActive 改成 0（练习 2） |
| 86008 | 不是本应用建的群 | 群是别的应用建的；或者程序用错了 Secret | 先确认 Secret 对不对。Secret 没错的话，这个群不归本程序管，停用它 |

## 12.5 第 3 步：把最新群名写回数据库

第 2 步只是提示「不一致」。群名、群主都允许群主在手机上改（第 15、16 章），改了不会通知你的程序。所以**以企业微信为准**，把它写回表里。

再加一份测试数据（在 `02-test-data.sql` 之后执行，方法相同）：把表里 proj2026 的群主改成 lisi，模拟「有人在手机上转让了群主」（实际是企业微信里的群主 zhangsan 和表里的不一样）：

```sql
-- code\ch12\sql\03-owner-changed.sql（第 12 章第 3 步用：再模拟一次「群主在手机上转让了群主」）
-- 库里记的 proj2026 群主是 lisi，企业微信里是 zhangsan
UPDATE dbo.WeComAppChat SET OwnerId = 'lisi' WHERE ChatId = 'proj2026';
```

`Program.cs` 整个替换成：

```csharp
// Ch12Demo\Program.cs（第 3 步：以企业微信为准，把最新的群名和群主写回数据库）
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";

// ① 读表（第 1、2 步）。这次连群主也读出来，后面要比对
var chats = new List<(string ChatId, string ChatName, string OwnerId)>();
using (var conn = new SqlConnection(connStr))
{
    conn.Open();
    using var cmd = new SqlCommand(
        "SELECT ChatId, ChatName, OwnerId FROM dbo.WeComAppChat WHERE IsActive = 1 ORDER BY CreateTime", conn);
    using var reader = cmd.ExecuteReader();
    while (reader.Read())
        chats.Add((((string)reader["ChatId"]).Trim(), (string)reader["ChatName"], (string)reader["OwnerId"]));
}

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ② 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ③ 逐个查，只把「和库里不一样」的群记进 changes。查不到的跳过，不改库
var changes = new List<(string ChatId, string Name, string Owner)>();
foreach (var c in chats)
{
    var result = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={c.ChatId}");
    if ((int)result!["errcode"]! != 0)
    {
        Console.WriteLine($"× {c.ChatId,-10} 查询失败 {result["errcode"]}，跳过");
        continue;
    }
    string name = (string)result["chat_info"]!["name"]!;
    string owner = (string)result["chat_info"]!["owner"]!;
    if (name == c.ChatName && owner == c.OwnerId)
    {
        Console.WriteLine($"√ {c.ChatId,-10} 和库里一致");
        continue;
    }
    if (name != c.ChatName) Console.WriteLine($"! {c.ChatId,-10} 群名要更新：「{c.ChatName}」→「{name}」");
    if (owner != c.OwnerId) Console.WriteLine($"! {c.ChatId,-10} 群主要更新：{c.OwnerId} → {owner}");
    changes.Add((c.ChatId, name, owner));
}

// ④ 全部查完再统一写库：只开一次连接，每个要改的群执行一次同样的 UPDATE
using (var conn = new SqlConnection(connStr))
{
    conn.Open();
    foreach (var ch in changes)
    {
        using var cmd = new SqlCommand(
            "UPDATE dbo.WeComAppChat SET ChatName = @ChatName, OwnerId = @OwnerId WHERE ChatId = @ChatId", conn);
        cmd.Parameters.AddWithValue("@ChatName", ch.Name);
        cmd.Parameters.AddWithValue("@OwnerId", ch.Owner);
        cmd.Parameters.AddWithValue("@ChatId", ch.ChatId);
        cmd.ExecuteNonQuery();
    }
}
Console.WriteLine($"已写回数据库：{changes.Count} 个群");
```

### 运行结果（模拟接口 + 沙箱 SQL Server 实测）

```
! proj2026   群主要更新：lisi → zhangsan
! notice01   群名要更新：「销售部群」→「销售部通知群」
× other001   查询失败 86008，跳过
× proj2099   查询失败 86003，跳过
已写回数据库：2 个群
```

运行后查表（实测）：

```
ChatId|ChatName|OwnerId|IsActive
------|--------|-------|--------
proj2026|2026年超声项目群|zhangsan|1
notice01|销售部通知群|wangwu|1
other001|别的应用建的群|sunqi|1
proj2099|2099年测试项目群|zhangsan|1
```

**看到什么算对**：proj2026 的群主变回 zhangsan，notice01 的群名变成「销售部通知群」；查不到的两行原样不动。在你自己的库上再运行一次，不一致的群已经写回，就只剩「和库里一致」和查询失败两种。

### 拆解

| 代码 | 作用 |
|---|---|
| `changes` 只收不一致的群 | 一致的不写，表里的数据不会被无意义地更新 |
| 查不到的群 `continue`，不进 `changes` | 查不到不等于群名变了，不能拿空值去覆盖库里的群名 |
| 全部查完再开连接写库 | 和第 2 步先读完表一样，读、调接口、写分开做（下图） |
| 一条 UPDATE 同时写 `ChatName`、`OwnerId` | 两列有一列不同就整行更新，一样的那一列写进去的还是原值，不影响结果 |
| `foreach` 里每次 `new SqlCommand` | 写法最直白。改成在循环外建一次 `SqlCommand`、循环里只改 `Parameters["@ChatId"].Value` 也可以，几百行时差别不大 |

![一个连接上，SqlDataReader 没关之前不能再执行别的命令](images/ch12-03-先读完再调接口.png)

为什么不用一个事务把这些 UPDATE 包起来？每个群的更新互相独立，第 2 个失败了，第 1 个已经写对的不用撤回；下次运行会再比对一遍。

## 12.6 改坏一处试试

### 改坏 1：查不到就 return

把第 2 步里的 `continue;` 改成 `return;`。运行结果（模拟接口 + 实测）：

```
表里有 4 个在用的群，逐个查询：
√ proj2026   2026年超声项目群  群主 zhangsan  3 人
√ notice01   销售部通知群  群主 wangwu  3 人
    群名和库里不一致：库里是「销售部群」，企业微信里是「销售部通知群」
× other001   查询失败 86008：not allowed to operate chat created by other app
```

查到 other001 出错就退出了：proj2099 没有查，最后的汇总也没有输出。表里排在后面的群，永远查不到。

前面几章每个程序只调一次接口，出错就 `return` 是对的。**循环里调接口时，要分清这个错误是「这一个群的问题」还是「整个程序的问题」**：

| 错误 | 属于 | 处理 |
|---|---|---|
| gettoken 失败（40013、40001） | 整个程序 | `return`：后面一个都查不了 |
| 某个群 86003、86008 | 这一个群 | `continue`：记下来，查下一个 |
| 45009（调用太频繁，第 29 章） | 整个程序（暂时的） | 停下来，过一会儿再跑（练习 2 里用到） |

### 改坏 2：reader 没关就执行 UPDATE

在第 1 步的 `while (reader.Read())` 循环里，`count++;` 后面加三行，用同一个连接执行一条 UPDATE：

```csharp
    // 改坏：reader 还开着，用同一个连接再执行一条 UPDATE
    using var up = new SqlCommand("UPDATE dbo.WeComAppChat SET ChatName = ChatName WHERE ChatId = @ChatId", conn);
    up.Parameters.AddWithValue("@ChatId", chatId);
    up.ExecuteNonQuery();
```

运行结果（实测，堆栈省略）：

```
proj2026   2026-01-05  群主 zhangsan  2026年超声项目群
Unhandled exception. System.InvalidOperationException: There is already an open DataReader associated with this Connection which must be closed first.
```

第一行读出来了，第一次 UPDATE 就报错：这个连接上已经有一个打开的 DataReader，必须先关掉。这不是 `SqlException`，没有 SQL Server 的错误号：是驱动在发命令之前就拦下了。中文版 Windows 上提示文字可能是中文（⚠ 未实机验证）。

这就是第 2、3 步「先读进 List、关掉连接，再做别的」的原因。连接串加 `MultipleActiveResultSets=True`（MARS）也能让同一个连接边读边执行，本书不用：先读完再做更简单，也不会在等网络时一直占着连接。

## 12.7 出错了怎么办

| 错误 | 含义 | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| errcode 86003 | chatid 不存在 | 表里录错了 | 核对后删除或停用这一行 | 模拟接口；真实服务器 ⚠ 未实测 |
| errcode 86008 | 非法操作非自己创建的群 | 群是别的应用建的；Secret 用错了应用 | 先查 Secret；确实不是本应用的群就停用 | 模拟接口；真实服务器 ⚠ 未实测 |
| errcode 45009 | 接口调用超过限制 | 群很多，短时间内调用太多次 | 过一会儿再跑；循环里加等待（第 29 章） | 模拟接口（练习 2）；真实服务器 ⚠ 未实测 |
| errcode 40013 | 不合法的企业 ID | 企业 ID 写错 | 到管理后台「我的企业」复制 | ✅ 真实服务器 |
| `InvalidOperationException: There is already an open DataReader…` | 同一个连接上 reader 还开着 | 在 `while (reader.Read())` 里执行了别的命令 | 先读进 List 再处理 | 沙箱 SQL Server 实测 |
| `InvalidCastException`，读 Purpose 时 | 列值是 NULL（`DBNull`） | 可以为空的列直接 `(string)` 转换 | 先判断 `is DBNull`，或者 SQL 里写 `ISNULL(Purpose, N'')` | ⚠ 未实测 |
| SqlException 4060、18456 等 | 连不上库 | 连接串的问题 | 见第 9 章 9.7 节 | 沙箱 SQL Server 实测（第 9 章） |

---

## 🧱 类比

这一章很像**仓库的月底盘点**：

| 仓库盘点 | 本章 |
|---|---|
| 台账上列着全部货位 | `dbo.WeComAppChat` 列着全部群 |
| 拿着台账逐个货位去看 | 逐个 chatid 调 `appchat/get` |
| 一个货位找不到货，记在差异表上，接着盘下一个 | 86003、86008 记下来，`continue` |
| 货还在，但标签被人换了，以实物为准改台账 | 群名、群主被改过，以企业微信为准 UPDATE |
| 不能拿着台账去问仓库「你有哪些货」 | 企业微信没有列出全部群的接口 |

用 SQL 对照：第 2 步像拿自己的表和一张「远程表」做 `LEFT JOIN`：左边是 `dbo.WeComAppChat`，右边是企业微信。右边没有的（86003、86008）是 JOIN 不上的行，两边都有但值不同的就是要 UPDATE 的行。区别是右边不能一次查出来，只能一行一行去问。

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 盘点到一半就停了，后面的群从来没查过 | 循环里出错用了 `return` | 只有整个程序都做不下去的错误才 `return`，单个群的错误 `continue` |
| `There is already an open DataReader…` | reader 没关就在同一个连接上执行命令 | 先读进 List，关掉 reader 再做别的 |
| 跑了一次，表里的群名全变成空的 | 查询失败时也执行了 UPDATE，拿不存在的值覆盖了 | 只更新查询成功、并且确实不一致的群 |
| 每天跑一次，没过多久就 45009 | 群多、还在别的程序里也调接口 | 降低频率；第 29 章在循环里加等待 |
| 表里的群名和企业微信总对不上，第二天又变了 | 群主在手机上经常改群名 | 以企业微信为准定期写回；页面上显示时注明「群名以企业微信为准」 |

## 🎯 动手练习

### 练习 1：输出 CSV 清单

把查询结果写进当前目录的 `chats.csv`，第一行是表头 `chatid,群名,群主,人数`，每个查到的群一行。

**验收标准**：

- 用本章的测试数据，文件里有表头和 proj2026、notice01 两行；
- 查不到的群不写进文件，只在屏幕上提示；
- 用 Excel 双击打开，中文不是乱码；
- 群名里有英文逗号时，不会错列。

### 练习 2：把查询失败的群停用

把 `appchat/get` 返回 86003 或 86008 的群，在表里把 `IsActive` 改成 0。

**验收标准**：

- 用本章的测试数据，运行后 other001、proj2099 的 IsActive 是 0，另外两个还是 1；
- 其他错误码（比如 45009）**不停用**，只提示「原因不确定，这次不改」。可以在模拟接口上设 `MOCK_RATE_LIMIT=3`（第 3 次以后的调用返回 45009，设置方法见附录 C 的 C.5 节）验证；
- 停用的群以后不再查（读表时本来就有 `WHERE IsActive = 1`）。

卡住了看文末参考答案。

## 📌 一句话总结

读表逐个 get，单个群出错 continue，以企业微信为准写回表里。

## 下一章

第 7–12 章把建群、存库、查群都讲完了。第 13 章开始改群：先讲 [往群里加人](ch13-add-members.md)。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：先把每一行拼成字符串放进 List，最后一次写文件。CSV 的每一格两边加双引号，里面的双引号写两遍，这样群名里有逗号、双引号都不会错列。Excel 认不认中文，看文件开头有没有 UTF-8 的 BOM（三个字节 `EF BB BF`）。

```csharp
// Ch12Demo\Program.cs（练习 1 参考答案：把查询结果输出成 CSV 清单）
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";

// ① 读表（第 1 步）
var chatIds = new List<string>();
using (var conn = new SqlConnection(connStr))
{
    conn.Open();
    using var cmd = new SqlCommand("SELECT ChatId FROM dbo.WeComAppChat WHERE IsActive = 1 ORDER BY CreateTime", conn);
    using var reader = cmd.ExecuteReader();
    while (reader.Read())
        chatIds.Add(((string)reader["ChatId"]).Trim());
}

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ② 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// CSV 的一格：两边加双引号，里面的双引号写两遍。群名里有逗号也不会错列
string Csv(string s) => "\"" + s.Replace("\"", "\"\"") + "\"";

// ③ 逐个查，成功的写一行；查不到的只在屏幕上提示
var lines = new List<string> { "chatid,群名,群主,人数" };
foreach (var chatId in chatIds)
{
    var result = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
    if ((int)result!["errcode"]! != 0) { Console.WriteLine($"× {chatId} 查询失败 {result["errcode"]}，不写进清单"); continue; }
    var info = result["chat_info"]!;
    lines.Add(string.Join(",", Csv(chatId), Csv((string)info["name"]!), Csv((string)info["owner"]!),
        info["userlist"]!.AsArray().Count));
}

// ④ 用带 BOM 的 UTF-8 保存：Excel 双击打开时才能认出中文，否则是乱码
File.WriteAllLines("chats.csv", lines, Encoding.UTF8);
Console.WriteLine($"已写入 {Path.GetFullPath("chats.csv")}，共 {lines.Count - 1} 个群");
```

运行结果（模拟接口 + 沙箱 SQL Server 实测）：

```
× other001 查询失败 86008，不写进清单
× proj2099 查询失败 86003，不写进清单
已写入 /tmp/wecomrun.hREo/chats.csv，共 2 个群
```

`chats.csv` 的内容（实测；文件开头的三个字节是 `ef bb bf`，就是 BOM）：

```
chatid,群名,群主,人数
"proj2026","2026年超声项目群","zhangsan",3
"notice01","销售部通知群","wangwu",3
```

| 写法 | 为什么 |
|---|---|
| `File.WriteAllLines(…, Encoding.UTF8)` | `Encoding.UTF8` 写文件时会在开头加 BOM。不传编码时默认是不带 BOM 的 UTF-8，Excel 双击打开中文会乱码（⚠ Excel 的表现未实机验证，取决于版本和区域设置） |
| `string Csv(string s) => …` | 本地函数（第 6 章练习 1 用过），只在这个程序里用 |
| 人数不加引号 | 数字直接写，Excel 会当成数字，可以求和 |

### 练习 2 参考答案

思路：先把错误分成两类：86003、86008 表示「这个群程序管不了」，停用；别的错误可能下次就好了，不动。和第 3 步一样，全部查完再统一写库。

```csharp
// Ch12Demo\Program.cs（练习 2 参考答案：把查不到的群的 IsActive 改成 0）
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）
string connStr = "Server=.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;";

// ① 读表（第 1 步）
var chatIds = new List<string>();
using (var conn = new SqlConnection(connStr))
{
    conn.Open();
    using var cmd = new SqlCommand("SELECT ChatId FROM dbo.WeComAppChat WHERE IsActive = 1 ORDER BY CreateTime", conn);
    using var reader = cmd.ExecuteReader();
    while (reader.Read())
        chatIds.Add(((string)reader["ChatId"]).Trim());
}

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ② 取 access_token（第 4 章讲过）。token 都取不到时直接结束，一个群也不改
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ③ 只有 86003（群不存在）和 86008（不是本应用建的）才算「这个群程序管不了」。
//    其他错误（频率超限、网络问题等）下次可能就好了，不能因此把群停用
int[] notOurs = { 86003, 86008 };
var toDeactivate = new List<string>();
foreach (var chatId in chatIds)
{
    var result = await http.GetFromJsonAsync<JsonNode>($"appchat/get?access_token={token}&chatid={chatId}");
    int errcode = (int)result!["errcode"]!;
    if (errcode == 0) { Console.WriteLine($"√ {chatId}"); continue; }
    if (notOurs.Contains(errcode)) { Console.WriteLine($"× {chatId} {errcode}，停用"); toDeactivate.Add(chatId); }
    else Console.WriteLine($"? {chatId} {errcode}，原因不确定，这次不改");
}

// ④ 统一写库
using (var conn = new SqlConnection(connStr))
{
    conn.Open();
    foreach (var chatId in toDeactivate)
    {
        using var cmd = new SqlCommand("UPDATE dbo.WeComAppChat SET IsActive = 0 WHERE ChatId = @ChatId", conn);
        cmd.Parameters.AddWithValue("@ChatId", chatId);
        cmd.ExecuteNonQuery();
    }
}
Console.WriteLine($"已停用 {toDeactivate.Count} 个群");
```

运行结果（模拟接口 + 沙箱 SQL Server 实测）：

```
√ proj2026
√ notice01
× other001 86008，停用
× proj2099 86003，停用
已停用 2 个群
```

查表（实测）：

```
ChatId|IsActive
------|--------
proj2026|1
notice01|1
other001|0
proj2099|0
```

设置 `MOCK_RATE_LIMIT=3` 再运行（模拟接口 + 实测），第 4 次调用 get 时返回 45009：

```
√ proj2026
√ notice01
× other001 86008，停用
? proj2099 45009，原因不确定，这次不改
已停用 1 个群
```

查表，proj2099 的 IsActive 还是 1（实测）：

```
ChatId|IsActive
------|--------
proj2026|1
notice01|1
other001|0
proj2099|1
```

为什么用 IsActive = 0 而不是 DELETE：这一行记着 chatid 和用途，删了就没有任何线索了。86008 的情况尤其如此，那个群还在，只是归别的应用管，以后也许要找回来。第 18 章停用群用的也是这一列。
