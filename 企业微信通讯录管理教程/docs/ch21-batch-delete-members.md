# 第 21 章 批量删除成员

## 这一章解决什么问题

上线前导入了几百个测试账号，或者年底要清理一批早已离职的人，用第 20 章的 `user/delete` 一个一个删太慢。这一章用 `user/batchdelete` 一次删除多个成员，讲清楚它的两条规则：**一次最多 200 个**；**名单里有一个无效账号，整批失败**。最后写一个完整的程序：列出名单、确认、超过 200 个自动分批。

## 开始之前

- 前面几章你已经会了：
  - 第 13 章：用 `user/list_id` 取全部账号并去重（第 3 步用它挑出要删的人）；
  - 第 20 章：删除不可逆，删除前显示名单、输入 y 才删；
  - 第 19 章：拿不准要不要删的，先禁用；
  - 第 14 章：用 `user/get` 读成员。第 2 步和练习 1 用它核对谁还在，它要用自建应用的 Secret，所以这两个程序取两个 access_token（和第 18–20 章一样）。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：50 分钟。

本章的新概念有两个：**整批失败**（一批要么全成功、要么全不做）、**分批**（用 `Chunk` 把长名单切成小份）。

---

## 21.1 这个接口是做什么的

**白话定义**：`user/batchdelete`（批量删除成员）接收一个账号列表，把列表里的人一次全部删掉。删除的效果和第 20 章一样，不可恢复。

**用在什么场景**：

| 场景 | 说明 |
|---|---|
| 清理测试账号 | 上线前导入的 test001、test002…… |
| 年底清理离职人员 | 已经禁用、交接完、过了观察期的一批人（第 19 章） |
| 和人事系统核对后，删除多余的账号 | 名单要先人工确认（第 41 章是更稳妥的「禁用」做法） |

**什么时候不该用它**：

| 情况 | 应该用什么 |
|---|---|
| 只删一两个人 | 第 20 章的 `user/delete`，出错时更容易看清是哪个人 |
| 名单是别人给的、没核对过 | 先逐个 `user/get` 核对（本章练习 1），否则一个写错的账号会让整批失败 |
| 还不确定要不要删 | 第 19 章禁用 |
| 想「以某份名单为准，名单外的人全删」 | 第 44 章的全量覆盖有删除保护机制；本教程更推荐第 41 章的「名单外的人禁用」 |

## 21.2 接口的原始格式

### 请求

```
POST https://qyapi.weixin.qq.com/cgi-bin/user/batchdelete?access_token=ACCESS_TOKEN
```

```json
{
  "useridlist": ["zhangsan", "lisi"]
}
```

| 参数 | 位置 | 必填 | 说明 |
|---|---|---|---|
| access_token | 网址 | 是 | 调用凭证 |
| useridlist | 请求体 | 是 | 要删除的账号列表。**最多 200 个**。**有无效的账号时直接返回错误** |

注意：第 20 章的单个删除是 GET，批量删除是 **POST**，名单放在请求体里。

**权限**：只有「通讯录同步」的 Secret 换来的 access_token 能调。

### 返回

```json
{
  "errcode": 0,
  "errmsg": "deleted"
}
```

返回里没有「删了哪些人」的明细。成功就是全删了；失败时也不会告诉你是哪个账号有问题。

格式依据官方文档 [批量删除成员](https://developer.work.weixin.qq.com/document/path/90199)（内容已转述）。删除以后会怎样（信息清除、邮箱、客户、名额），和单个删除一样，见第 20 章 20.2。

## 21.3 第 1 步：一次删除两个人

### 建项目

```
PS D:\wecom-study> dotnet new console -n Ch21Demo
```

⚠️ VS 2026 界面操作未实机验证，步骤见第 13 章。

### 代码

```csharp
// Ch21Demo\Program.cs（第 1 步：一次删除两个人）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 要删的账号放进 useridlist 数组，一次最多 200 个。删除不能恢复！
string[] userIds = { "lisi", "sunqi" };
var resp = await http.PostAsJsonAsync($"user/batchdelete?access_token={token}", new { useridlist = userIds });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

// ③ 用第 13 章的 user/list_id 看看企业里还剩谁
var listResp = await http.PostAsJsonAsync($"user/list_id?access_token={token}", new { limit = 10000 });
var list = await listResp.Content.ReadFromJsonAsync<JsonNode>();
var remaining = list!["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct().ToList();
Console.WriteLine($"还剩 {remaining.Count} 人：{string.Join(", ", remaining)}");
```

⚠️ 这段代码没有确认，一运行就删人。连真实企业前请换成测试账号，或者直接用第 3 步的写法。

### 运行

```
PS D:\wecom-study\Ch21Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
{"errcode":0,"errmsg":"deleted"}
还剩 3 人：zhangsan, wangwu, zhaoliu
```

⚠️ 真实企业的成功输出未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `new { useridlist = userIds }` | `string[]` 序列化成 JSON 数组，请求体是 `{"useridlist":["lisi","sunqi"]}`（SHOWMOCK=1 实测） |
| `PostAsJsonAsync` | 批量删除是 POST，和第 20 章的 GET 不同 |
| 第 ③ 步 `user/list_id` | 返回里没有明细，想知道结果只能再查一次。模拟企业原来 5 人，删掉李四、孙七剩 3 人 |

## 21.4 第 2 步：名单里有一个无效账号

文档说「若存在无效 UserID，直接返回错误」。问题是：排在无效账号**前面**的人，到底删了没有？做个实验：把不存在的 `nobody` 夹在李四和孙七中间，调用以后逐个读一遍。

`Program.cs` 整个替换成：

```csharp
// Ch21Demo\Program.cs（第 2 步：名单里混进一个不存在的账号）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 改通讯录只能用它（第 3 章）
string appSecret = "自建应用的Secret";     // user/get 读详情用它（第 14 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取两个 access_token：通讯录同步的用来改，自建应用的用来读（第 14 章）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;
var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// ② nobody 不存在，夹在两个真实账号中间；lisi 排在它前面
string[] userIds = { "lisi", "nobody", "sunqi" };
var resp = await http.PostAsJsonAsync($"user/batchdelete?access_token={token}", new { useridlist = userIds });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());

// ③ 不管成功失败，逐个读一遍，看谁还在
foreach (var userId in userIds)
{
    var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
    int errcode = (int)u!["errcode"]!;
    Console.WriteLine(errcode == 0 ? $"{userId}：还在（{u["name"]}）" : $"{userId}：不存在，errcode={errcode}");
}
```

### 运行结果（模拟接口实测）

```
{"errcode":60111,"errmsg":"userid not found, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=60111"}
lisi：还在（李四）
nobody：不存在，errcode=60111
sunqi：还在（孙七）
```

排在 `nobody` 前面的李四**也没被删**。这一批不是「从头删，删到出错为止」，而是「先检查整份名单，有问题就一个都不删」。这就是**整批失败**。

![useridlist 里有一个无效账号，整批都不删](images/ch21-01-整批失败.png)

⚠️ 两点要说明白：

- 「一个都不删」是模拟接口的实测结果。文档只写了「直接返回错误」，真实企业里会不会已经删掉一部分，未实机验证。写程序时按最坏情况处理：出错以后**重新查一遍**谁还在，不要假设。
- 返回的错误码是不是 60111，文档没写，⚠️ 未核实。全局错误码里还有一个 40031「不合法的UserID列表」，也可能是它。程序里不要只认 60111，`errcode` 不是 0 就当失败。

整批失败有好处也有麻烦：

| | 说明 |
|---|---|
| 好处 | 不会出现「删了一半」的状态，失败了名单原样重来就行 |
| 麻烦 | 200 人里写错一个，199 个正确的也没删；错误里不告诉你是哪个，只能逐个查 |

所以名单来源不可靠时，先逐个 `user/get` 核对，把不存在的账号去掉再删。这是练习 1。

## 21.5 超过 200 个怎么办：分批

一次最多 200 个。超过了就切成几份，每份调一次。本教程按 2000 人以内的企业写，就算全部删掉也只要 2000 ÷ 200 = **最多 10 批**。

| 要删的人数 | 批数 | 每批人数 |
|---|---|---|
| 150 | 1 | 150 |
| 450 | 3 | 200、200、50 |
| 1995 | 10 | 9 批 200，最后一批 195 |
| 2000 | 10 | 每批 200 |

C# 里切分用 LINQ 的 `Chunk(200)`（.NET 6 起就有）：把一个序列切成若干个数组，每个最多 200 个元素，最后一个装剩下的。

![超过 200 个：Chunk(200) 切成几份，每份调一次](images/ch21-02-分批删除.png)

批与批之间是**各自独立**的：第 2 批失败了，第 1 批已经删掉的人回不来。「整批失败」只在一批之内成立。

```mermaid
graph TB
    A["user/list_id 取全部账号<br/>挑出要删的"] --> B["显示总数和名单<br/>输入 y 确认"]
    B -- 不是 y --> C[已取消，结束]
    B -- y --> D["Chunk(200) 切成几批"]
    D --> E["取下一批<br/>调 user/batchdelete"]
    E --> F{"errcode 是 0？"}
    F -- 是 --> G{"还有下一批？"}
    F -- 否 --> H["记下失败的这一批<br/>（练习 2：停下来）"]
    G -- 是 --> E
    G -- 否 --> I["user/list_id 再查一次核对"]
```

## 21.6 第 3 步：删除全部测试账号

完整的程序：从企业里找出所有 `test` 开头的账号，显示总数和名单，输入 y 确认后分批删除，最后核对。

为了实测分批，模拟接口启动时额外放进了 450 个测试账号 test001 ~ test450（环境变量 `MOCK_EXTRA_USERS=450`），企业一共 455 人。你自己的企业里，把挑选条件换成你们的实际情况。

`Program.cs` 整个替换成：

```csharp
// Ch21Demo\Program.cs（第 3 步：删除全部测试账号，超过 200 个就分批）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 取全部账号（第 13 章），挑出 test 开头的测试账号
var listResp = await http.PostAsJsonAsync($"user/list_id?access_token={token}", new { limit = 10000 });
var list = await listResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
var allIds = list["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct().ToList();
var toDelete = allIds.Where(id => id.StartsWith("test")).ToList();
if (toDelete.Count == 0) { Console.WriteLine("没有要删除的测试账号"); return; }

// ③ 显示名单，确认后才删。人多时只列开头和结尾几个，总数一定要显示
Console.WriteLine($"企业共 {allIds.Count} 人，其中测试账号 {toDelete.Count} 个，将被删除：");
Console.WriteLine(toDelete.Count <= 10
    ? string.Join(", ", toDelete)
    : $"{string.Join(", ", toDelete.Take(5))} …… {string.Join(", ", toDelete.TakeLast(3))}");
Console.Write($"删除后不能恢复。确定删除这 {toDelete.Count} 个账号吗？输入 y 确认：");
if (Console.ReadLine()?.Trim().ToLower() != "y") { Console.WriteLine("已取消，没有删除任何人。"); return; }

// ④ Chunk(200) 把名单切成每份最多 200 个，一份调一次 batchdelete
int deleted = 0;
foreach (var batch in toDelete.Chunk(200))
{
    var resp = await http.PostAsJsonAsync($"user/batchdelete?access_token={token}", new { useridlist = batch });
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    Console.WriteLine($"本批 {batch.Length} 个（{batch[0]} ~ {batch[^1]}）：{result!.ToJsonString()}");
    if ((int)result["errcode"]! == 0) deleted += batch.Length;
}
Console.WriteLine($"共删除 {deleted} 个账号");

// ⑤ 再取一次列表核对
var afterResp = await http.PostAsJsonAsync($"user/list_id?access_token={token}", new { limit = 10000 });
var after = await afterResp.Content.ReadFromJsonAsync<JsonNode>();
var remaining = after!["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct().ToList();
Console.WriteLine($"现在企业共 {remaining.Count} 人，其中测试账号 {remaining.Count(id => id.StartsWith("test"))} 个");
```

### 运行结果：输入 y（模拟接口实测）

```
企业共 455 人，其中测试账号 450 个，将被删除：
test001, test002, test003, test004, test005 …… test448, test449, test450
删除后不能恢复。确定删除这 450 个账号吗？输入 y 确认：y
本批 200 个（test001 ~ test200）：{"errcode":0,"errmsg":"deleted"}
本批 200 个（test201 ~ test400）：{"errcode":0,"errmsg":"deleted"}
本批 50 个（test401 ~ test450）：{"errcode":0,"errmsg":"deleted"}
共删除 450 个账号
现在企业共 5 人，其中测试账号 0 个
```

确认那一行末尾的 `y` 是按键盘输入时的样子补上的；实测用管道输入，屏幕上不显示（第 20 章说明过）。

### 运行结果：输入 n（模拟接口实测）

```
企业共 455 人，其中测试账号 450 个，将被删除：
test001, test002, test003, test004, test005 …… test448, test449, test450
删除后不能恢复。确定删除这 450 个账号吗？输入 y 确认：n
已取消，没有删除任何人。
```

### 2000 人的企业（模拟接口实测）

把测试账号加到 1995 个（企业共 2000 人）再跑一次，正好 10 批：

```
企业共 2000 人，其中测试账号 1995 个，将被删除：
test001, test002, test003, test004, test005 …… test1993, test1994, test1995
删除后不能恢复。确定删除这 1995 个账号吗？输入 y 确认：y
本批 200 个（test001 ~ test200）：{"errcode":0,"errmsg":"deleted"}
本批 200 个（test201 ~ test400）：{"errcode":0,"errmsg":"deleted"}
……（中间 7 批省略，每批 200 个）
本批 195 个（test1801 ~ test1995）：{"errcode":0,"errmsg":"deleted"}
共删除 1995 个账号
现在企业共 5 人，其中测试账号 0 个
```

### 拆解

| 代码 | 作用 |
|---|---|
| `.Distinct()` | `user/list_id` 返回的是「人-部门」记录，一个人在几个部门就出现几次（第 13 章）。不去重的话，同一个账号可能在名单里出现两次 |
| `id.StartsWith("test")` | 挑选条件。这一行决定了删谁，务必按你的实际情况写准（见踩坑警告） |
| `toDelete.Take(5)`、`TakeLast(3)` | 人多时只显示开头 5 个、结尾 3 个，但**总数一定显示**。确认时看总数对不对，比看 450 个账号更容易发现问题 |
| `toDelete.Chunk(200)` | 切成 `string[]` 的序列，每个最多 200 个 |
| `batch[0]`、`batch[^1]` | 这一批的第一个和最后一个。`^1` 是「倒数第 1 个」（C# 8 的索引写法） |
| `if (errcode == 0) deleted += batch.Length` | 只累计成功的批。失败的批不算 |

这个程序某一批失败后会继续删下一批。要不要继续，取决于你的需要；练习 2 改成「失败就停」。

## 21.7 改坏一处试试

### 改坏 1：不分批，一次传 450 个

把第 3 步的 `toDelete.Chunk(200)` 换成「整个名单当一批」：

```csharp
foreach (var batch in new[] { toDelete.ToArray() })
```

运行结果（模拟接口实测）：

```
本批 450 个（test001 ~ test450）：{"errcode":40032,"errmsg":"invalid userid list size, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40032"}
共删除 0 个账号
现在企业共 455 人，其中测试账号 450 个
```

40032 在全局错误码里是「不合法的UserID列表长度」，错误码说明里写明批量删除成员接口最多指定 200 人。⚠️ 真实服务器未实测（需要真实企业）；英文 `errmsg` 是模拟接口写的。

### 改坏 2：每批 250 个

把 `Chunk(200)` 改成 `Chunk(250)`：

```csharp
foreach (var batch in toDelete.Chunk(250))
```

运行结果（模拟接口实测）：

```
本批 250 个（test001 ~ test250）：{"errcode":40032,"errmsg":"invalid userid list size, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40032"}
本批 200 个（test251 ~ test450）：{"errcode":0,"errmsg":"deleted"}
共删除 200 个账号
现在企业共 255 人，其中测试账号 250 个
```

第 1 批超限失败，第 2 批正好 200 个，成功了。结果是「删了一半」：test251 ~ test450 没了，test001 ~ test250 还在。批与批之间不会一起回滚。好在第 3 步的程序会输出每批结果和最后的核对，你能看出来；只看「共删除」那一行，很容易以为全删了。

### 改坏 3：名单里混进一个无效账号

这就是第 2 步做过的实验：整批失败，排在前面的人也没删。在分批的程序里，它只影响所在的那一批，练习 2 会实测。

## 21.8 出错了怎么办

| errcode | 含义 | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40014 | 不合法的 access_token | token 复制错 | 重新调 `gettoken` | ✅ 真实服务器 |
| 41001 | 缺少 access_token | 网址里 `access_token=` 拼错 | 检查网址 | ✅ 真实服务器 |
| 40032 | 不合法的UserID列表长度 | 一批超过 200 个 | 用 `Chunk(200)` 分批 | 模拟接口；⚠️ 真实服务器未实测 |
| 60111 或 40031（未核实） | 名单里有无效账号 | 账号写错、已被删除、已退出企业 | 先逐个 `user/get` 核对（练习 1） | 模拟接口返回 60111；⚠️ 真实服务器返回哪个未核实 |
| 41009（模拟接口用的码） | 缺少 userid 参数 | `useridlist` 为空或没传 | 名单为空时不要调用 | 模拟接口用的是 41009，文档没写这种情况返回什么，⚠️ 真实错误码未核实 |
| 301005 | 不允许删除创建者 | 名单里有企业创建人 | 从名单里去掉 | ⚠️ 未实测；会不会像无效账号一样让整批失败，未核实 |
| 48002 | api forbidden | 用了自建应用的 Secret | 换通讯录同步的 Secret | ⚠️ 未实测 |
| 60020 | 不安全的访问 IP | 公网 IP 不在企业可信IP里 | 第 4 章 | ⚠️ 未实测 |

真实服务器的两行是用假 access_token 调 `user/batchdelete` 实测的：

```
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797436391614670471753121], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
{"errcode":41001,"errmsg":"access_token missing, hint: [1797436392414941341107936], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=41001"}
```

错误码的含义依据官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)（内容已转述）。

---

## 🧱 类比

| 企业微信 | SQL Server |
|---|---|
| 一批 `user/batchdelete` | `BEGIN TRAN; DELETE FROM Employee WHERE UserId IN (…); COMMIT;` 一个事务，要么全删，要么全不删（模拟接口实测如此） |
| 名单里有无效账号，整批失败 | 像事务里加了一句「`IN` 里的每个 UserId 都必须存在，否则 `ROLLBACK`」。普通的 `DELETE … IN` 不会这样，找不到的直接忽略 |
| 一次最多 200 个 | 像存储过程的表值参数被限制成最多 200 行 |
| 分批，批与批之间独立 | 每批一个单独的事务。第 2 个事务回滚，第 1 个早已提交 |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 名单 200 人，一个都没删，报错里也看不出是谁 | 名单里有一个无效账号，整批失败（21.4） | 先逐个 `user/get` 核对，去掉无效的（练习 1） |
| 返回 40032 | 一批超过 200 个 | `Chunk(200)` |
| 程序说「共删除 200 个」，其实还有 250 个没删 | 有一批失败了，没看每批的结果（21.7 改坏 2） | 每批检查 `errcode`，最后用 `user/list_id` 核对 |
| 把真员工也删了 | 挑选条件太宽，比如 `StartsWith("test")` 也会选中账号叫 `tester01`、`testing.wang` 的真人 | 条件写严（比如账号格式完全匹配），确认时看清总数和名单；不确定就先导出名单人工核对 |
| 同一个账号在名单里出现两次 | 从 `user/list_id` 取账号没去重 | `.Distinct()`。⚠️ 名单里有重复账号时接口怎样处理，未核实 |
| 出错以后假设「一个都没删」，又整份重删 | 真实企业里是否真的一个都不删，未实机验证 | 出错后先用 `user/list_id` 查谁还在，只删还在的 |

## 🎯 动手练习

### 练习 1：删除前逐个核对名单

有人给你一份名单 `lisi`、`nobody`、`sunqi`（`nobody` 是写错的）。写一个程序：逐个 `user/get` 核对，存在的显示姓名和部门，不存在的标「跳过」；确认后只把存在的账号交给 `user/batchdelete`。

**验收标准**：

- 输出名单时，`nobody` 一行标明「跳过」和 errcode；
- 确认提示里的人数是 2，不是 3；
- 输入 y 后返回 `{"errcode":0,"errmsg":"deleted"}`。

### 练习 2：某一批失败就停下

在第 3 步的基础上改：在名单第 250 个位置插入一个不存在的账号 `nobody`，让第 2 批失败。某一批失败时程序立即停止，输出已删除多少个、还有多少个没删，以及失败的这一批从哪个账号到哪个账号。

**验收标准**（用 450 个测试账号，插入 nobody 后共 451 个）：

- 第 1 批成功，第 2 批失败，第 3 批没有提交；
- 输出 `已删除 200 个，未删除 251 个（含这一批）`；
- 输出失败的这一批的首尾账号。

卡住了看文末参考答案。

## 📌 一句话总结

`user/batchdelete` 一批最多 200 个、有一个无效就整批失败；超过 200 用 `Chunk(200)` 分批。

## 下一章

成员建好了，但他们还没激活企业微信。第 22 章讲 `batch/invite`：给成员发邀请，让他们激活。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：整批失败的根源是名单里有无效账号，那就在调用前逐个 `user/get`，只保留存在的。这样多调了几次接口，但换来「要么全删、要么明确知道跳过了谁」。

```csharp
// Ch21Demo\Program.cs（练习 1：删除前逐个核对名单，去掉不存在的账号）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 改通讯录只能用它（第 3 章）
string appSecret = "自建应用的Secret";     // user/get 读详情用它（第 14 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取两个 access_token：通讯录同步的用来改，自建应用的用来读（第 14 章）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;
var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// ② 别人交给你的名单，里面可能有写错的
string[] userIds = { "lisi", "nobody", "sunqi" };

// ③ 逐个 user/get：存在的显示姓名和部门，不存在的单独列出
var valid = new List<string>();
Console.WriteLine("将被删除：");
foreach (var userId in userIds)
{
    var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
    if ((int)u!["errcode"]! == 0)
    {
        Console.WriteLine($"  {u["name"]}（{userId}）  部门={u["department"]!.ToJsonString()}");
        valid.Add(userId);
    }
    else
    {
        Console.WriteLine($"  [跳过] {userId}：账号不存在，errcode={u["errcode"]}");
    }
}
if (valid.Count == 0) { Console.WriteLine("没有可以删除的账号"); return; }

// ④ 确认后，只把存在的账号交给 batchdelete，避免整批失败
Console.Write($"删除后不能恢复。确定删除这 {valid.Count} 个账号吗？输入 y 确认：");
if (Console.ReadLine()?.Trim().ToLower() != "y") { Console.WriteLine("已取消，没有删除任何人。"); return; }

var resp = await http.PostAsJsonAsync($"user/batchdelete?access_token={token}", new { useridlist = valid });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
```

模拟接口实测输出：

```
将被删除：
  李四（lisi）  部门=[2]
  [跳过] nobody：账号不存在，errcode=60111
  孙七（sunqi）  部门=[1]
删除后不能恢复。确定删除这 2 个账号吗？输入 y 确认：y
{"errcode":0,"errmsg":"deleted"}
```

用 SHOWMOCK=1 看，模拟接口收到的请求体是 `{"useridlist":["lisi","sunqi"]}`，`nobody` 没有发出去。`new { useridlist = valid }` 里直接放 `List<string>`，序列化结果也是 JSON 数组。

核对和删除之间如果有人在后台删掉了名单里的某个人，`batchdelete` 仍可能整批失败。2000 人以内的企业，核对到删除只隔几秒，一般不用担心，但错误处理不能省。

### 练习 2 参考答案

思路：把 `Chunk(200)` 的结果先 `ToList()`，就能用下标知道「第几批、共几批」。某批 `errcode` 不是 0，输出统计后直接 `return`，后面的批次不再提交。

```csharp
// Ch21Demo\Program.cs（练习 2：分批删除时，某一批失败就停下，报告删了多少、还剩多少）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 取出测试账号，再故意在第 250 个位置插一个不存在的账号，让第 2 批失败
var listResp = await http.PostAsJsonAsync($"user/list_id?access_token={token}", new { limit = 10000 });
var list = await listResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
var toDelete = list["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!)
    .Distinct().Where(id => id.StartsWith("test")).ToList();
toDelete.Insert(249, "nobody");

Console.Write($"将删除 {toDelete.Count} 个账号，输入 y 确认：");
if (Console.ReadLine()?.Trim().ToLower() != "y") { Console.WriteLine("已取消，没有删除任何人。"); return; }

// ③ 逐批删除；失败就 return，后面的批次不再提交
var batches = toDelete.Chunk(200).ToList();
int deleted = 0;
for (int i = 0; i < batches.Count; i++)
{
    var resp = await http.PostAsJsonAsync($"user/batchdelete?access_token={token}", new { useridlist = batches[i] });
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    int errcode = (int)result!["errcode"]!;
    Console.WriteLine($"第 {i + 1}/{batches.Count} 批，{batches[i].Length} 个：errcode={errcode}");
    if (errcode != 0)
    {
        Console.WriteLine($"第 {i + 1} 批失败，停止。已删除 {deleted} 个，未删除 {toDelete.Count - deleted} 个（含这一批）");
        Console.WriteLine($"这一批从 {batches[i][0]} 到 {batches[i][^1]}，请核对后重新运行");
        return;
    }
    deleted += batches[i].Length;
}
Console.WriteLine($"全部完成，共删除 {deleted} 个");
```

模拟接口实测输出（`MOCK_EXTRA_USERS=450`）：

```
将删除 451 个账号，输入 y 确认：y
第 1/3 批，200 个：errcode=0
第 2/3 批，200 个：errcode=60111
第 2 批失败，停止。已删除 200 个，未删除 251 个（含这一批）
这一批从 test201 到 test399，请核对后重新运行
```

第 2 批是 test201 ~ test399 加上 nobody，共 200 个；nobody 在这一批中间，所以最后一个是 test399。第 3 批（test400 ~ test450）没有提交。

失败就停还是继续，各有道理：停下来便于人工排查，继续则能多删一些。名单来源不可靠时，建议停下；同时用练习 1 的办法提前核对，从根上避免整批失败。
