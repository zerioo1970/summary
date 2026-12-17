# 第 34 章 删除标签

## 这一章解决什么问题

活动结束了、项目组解散了、测试时建了一堆没用的标签，这时要把标签删掉。这一章用 `tag/delete` 删除一个标签。要先弄清楚一件事：删掉的只是标签，标签里的成员和部门**不会**被删除。删除同样不能恢复，所以和第 20 章一样，删除前先把标签里有谁显示出来，输入 y 才删。

## 开始之前

- 前面几章你已经会了：
  - 第 20 章：删除成员。本章的确认写法和它一样：明确输入 y 才删，其他一律取消；
  - 第 32、33 章：tagid、tagname 是什么，标签只有创建者能改、能删（第 33 章 33.3）。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：35 分钟。

本章的新概念只有一个：**删除的是关系，不是人**。

---

## 34.1 这个接口是做什么的

**白话定义**：`tag/delete`（删除标签）按 tagid 删除一个标签。标签和它的「成员、部门名单」一起消失，成员和部门本身不受影响。

**用在什么场景**：

| 场景 | 说明 |
|---|---|
| 临时标签用完了 | 例如「2026 年会报名」，年会结束后删掉 |
| 清理测试时建的标签 | 第 32 章练习时建的标签 |
| 标签合并 | 把 A 的人加进 B（第 37 章）以后，删掉 A |

**什么时候不该用它**：

| 情况 | 应该用什么 |
|---|---|
| 只想把几个人从标签里去掉 | 第 38 章 `tag/deltagusers`，标签留着 |
| 只是名称不合适 | 第 33 章 `tag/update` 改名，tagid 和成员都保留 |
| 想把标签里的人从企业里删掉 | 删标签做不到这件事。删人用第 20、21 章 |
| 标签不是你这个 Secret 建的 | 删不掉（第 33 章 33.3），到后台删或找建它的应用 |

## 34.2 原理：删的是标签，人还在

标签像一张名单：名单上写着几个人、几个部门。删除标签是把这张名单撕掉，名单上的人还在通讯录里。

![tag/delete：删掉的是标签，人和部门都还在](images/ch34-01-删除标签以后.png)

| 方面 | 删除标签以后 |
|---|---|
| 标签本身 | 没了。`tag/list` 里不再有它，再用这个 tagid 调接口返回 40068 |
| 标签里的成员 | 还在，姓名、部门、手机号都不变，只是不再属于这个标签 |
| 标签里的部门 | 还在，部门里的人也都在 |
| 标签里原来有谁 | 接口里查不到了。要留记录，删除前自己存下来（练习 2） |
| 用这个标签的地方 | 例如发应用消息时 `totag` 填了它，标签没了就发不出去。全局错误码 81013 的含义是「UserID、部门ID、标签ID全部非法或无权限」，说明里列出的常见原因之一就是成员、部门或标签已被删除（内容已转述）。⚠️ 发消息时 `totag` 填了已删除的标签具体返回什么，未实测 |

官方文档 [删除标签](https://developer.work.weixin.qq.com/document/path/90212) 只写了请求格式和权限，没有写删除对成员有什么影响，也没有说标签里有人时能不能删（内容已转述）。上表「人还在」的依据是：成员和标签在接口里是两份数据，`user/get` 的返回里没有标签字段，删除成员（第 20 章）和删除标签是两个接口。第 1 步在模拟接口上实测了删除后 5 个人一个不少。⚠️ 真实企业里删除非空标签的结果未实机验证；应用可见范围、通讯录查看权限里选了这个标签会怎样，⚠️ 未核实。

## 34.3 接口的原始格式

### 请求

```
GET https://qyapi.weixin.qq.com/cgi-bin/tag/delete?access_token=ACCESS_TOKEN&tagid=TAGID
```

| 参数 | 位置 | 必填 | 说明 |
|---|---|---|---|
| access_token | 网址 | 是 | 调用凭证，用标签创建者的 Secret 换来的 |
| tagid | 网址 | 是 | 要删除的标签 ID |

注意是 **GET**，没有请求体，tagid 直接拼在网址里。这和第 33 章的 `tag/update`（POST）不一样，和第 20 章的 `user/delete` 一样。

**权限**：调用的应用必须是这个标签的创建者（第 33 章 33.3）。

### 返回

```json
{
  "errcode": 0,
  "errmsg": "deleted"
}
```

成功时 `errmsg` 是 `deleted`。

格式依据官方文档 [删除标签](https://developer.work.weixin.qq.com/document/path/90212)（内容已转述）。

## 34.4 第 1 步：删除一个标签

删除标签 2「华东区项目组」（里面有赵六和部门 3），再看标签和人还在不在。

### 建项目

```
PS D:\wecom-study> dotnet new console -n Ch34Demo
```

⚠️ VS 2026 界面操作未实机验证，步骤见第 13 章。

### 代码

```csharp
// Ch34Demo\Program.cs（第 1 步：删除一个标签，再看标签和人还在不在）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 和第 32 章新建标签时用同一个 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

int tagId = 2;

// ② tag/delete 是 GET 请求，tagid 放在网址里。删除不能恢复！
var result = await http.GetFromJsonAsync<JsonNode>($"tag/delete?access_token={token}&tagid={tagId}");
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

// ③ 标签还在不在：用 tag/list（第 35 章）看全部标签
var tags = await http.GetFromJsonAsync<JsonNode>($"tag/list?access_token={token}");
Console.WriteLine("删除后的标签：" + string.Join("、", tags!["taglist"]!.AsArray().Select(t => $"{t!["tagid"]} {t["tagname"]}")));

// ④ 标签里原来的人还在不在：用 user/list_id（第 13 章）看全部账号
var users = await http.PostAsJsonAsync($"user/list_id?access_token={token}", new { limit = 10000 });
var page = await users.Content.ReadFromJsonAsync<JsonNode>();
var ids = page!["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct();
Console.WriteLine("删除后的成员：" + string.Join("、", ids));
```

⚠️ 这段代码一运行就删标签，没有任何确认。连你自己企业的真实服务器之前，先把 `tagId` 换成一个测试标签，或者直接用第 2 步的写法。

### 运行

```
PS D:\wecom-study\Ch34Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
{"errcode":0,"errmsg":"deleted"}
删除后的标签：1 管理层
删除后的成员：zhangsan、lisi、wangwu、zhaoliu、sunqi
```

⚠️ 真实企业的成功输出未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `GetFromJsonAsync<JsonNode>($"tag/delete?…&tagid={tagId}")` | 删除用 GET，写法和读数据一模一样。正因为长得像「读」，更要小心 |
| `tag/list`（第 35 章） | 标签 2 不见了，只剩标签 1 |
| `user/list_id`（第 13 章） | 5 个人都在，赵六（zhaoliu）没有因为标签被删而消失 |

两个核对用的接口都能用通讯录同步的 Secret 调，所以整个程序只要一个 token。核对的部分为了短，没有判断 `errcode`，正式程序里要加上。

## 34.5 第 2 步：删除前先确认

在删除前加两件事：先用 `tag/get` 读出这个标签，显示名称和里面的成员、部门；再让操作的人输入 y。

```mermaid
graph TB
    A["tag/get 读出这个标签"] --> B{"errcode 是 0？"}
    B -- 否 --> C["输出错误，结束<br/>什么也不删"]
    B -- 是 --> D["显示名称、成员账号、<br/>部门 ID"]
    D --> E{"输入的是 y？"}
    E -- 否 --> F["输出「已取消」<br/>结束"]
    E -- 是 --> G["tag/delete"]
    G --> H["tag/get 再读一次<br/>应该返回 40068"]
```

`Program.cs` 整个替换成：

```csharp
// Ch34Demo\Program.cs（第 2 步：删除前先显示标签里有谁，输入 y 才删）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 和第 32 章新建标签时用同一个 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

int tagId = 2;

// ② 先用 tag/get（第 36 章）读出这个标签：名称、成员账号、部门 ID。tagid 不存在在这里就停下
var tag = await http.GetFromJsonAsync<JsonNode>($"tag/get?access_token={token}&tagid={tagId}");
if ((int)tag!["errcode"]! != 0) { Console.WriteLine(tag.ToJsonString()); return; }
var userIds = tag["userlist"]!.AsArray().Select(u => (string)u!["userid"]!).ToList();
var partyIds = tag["partylist"]!.AsArray().Select(p => (int)p!).ToList();
Console.WriteLine($"即将删除标签：{tag["tagname"]}（tagid={tagId}）");
Console.WriteLine($"  标签里的成员 {userIds.Count} 人：{string.Join("、", userIds)}");
Console.WriteLine($"  标签里的部门 {partyIds.Count} 个：{string.Join("、", partyIds)}");
Console.WriteLine("删除后不能恢复。成员和部门不会被删除，但他们身上不再有这个标签。");

// ③ 只有输入 y（或 Y）才继续；直接回车、输入 n 或别的内容都算取消
Console.Write("确定要删除吗？输入 y 确认：");
string? answer = Console.ReadLine();
if (answer?.Trim().ToLower() != "y")
{
    Console.WriteLine("已取消，没有删除任何标签。");
    return;
}

// ④ 删除，再读一次核对
var result = await http.GetFromJsonAsync<JsonNode>($"tag/delete?access_token={token}&tagid={tagId}");
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

var check = await http.GetFromJsonAsync<JsonNode>($"tag/get?access_token={token}&tagid={tagId}");
Console.WriteLine($"删除后再读标签 {tagId}：errcode={check!["errcode"]}");
```

### 运行结果：输入 y（模拟接口实测）

```
即将删除标签：华东区项目组（tagid=2）
  标签里的成员 1 人：zhaoliu
  标签里的部门 1 个：3
删除后不能恢复。成员和部门不会被删除，但他们身上不再有这个标签。
确定要删除吗？输入 y 确认：y
{"errcode":0,"errmsg":"deleted"}
删除后再读标签 2：errcode=40068
```

### 运行结果：输入 n（模拟接口实测）

```
即将删除标签：华东区项目组（tagid=2）
  标签里的成员 1 人：zhaoliu
  标签里的部门 1 个：3
删除后不能恢复。成员和部门不会被删除，但他们身上不再有这个标签。
确定要删除吗？输入 y 确认：n
已取消，没有删除任何标签。
```

直接按回车（什么都不输入）也是「已取消」，同样实测过。

和第 20 章一样，实测时输入是通过管道喂给程序的，不会显示在屏幕上；上面的 `y`、`n` 是按你在键盘上输入时看到的样子补上的。用 SHOWMOCK=1 看模拟接口收到的请求：输入 n 时只有 `gettoken` 和一次 `tag/get`，没有 `tag/delete`。

### 拆解

| 代码 | 作用 |
|---|---|
| 先 `tag/get` | 让人看清要删的是哪个标签、影响多少人；tagid 不存在时在这里就停下。`tag/get` 的字段第 36 章细讲 |
| 只显示成员账号 | `tag/get` 的 `userlist` 里每一项有 `userid` 和 `name`。用通讯录同步的 Secret 从新 IP 调时，按第 14 章讲的 2022 年调整，可能只给 ID，所以这里只用 `userid`（⚠️ 真实服务器会不会返回 `name` 未实机验证） |
| `answer?.Trim().ToLower() != "y"` | 只有 y 才删，其他一律取消，原因见第 20 章 20.6 改坏 2 |
| 删除后再 `tag/get` 得到 40068 | 标签已经不存在 |

## 34.6 改坏一处试试

### 改坏 1：tagid 不存在

把第 1 步的 `int tagId = 2;` 改成 `int tagId = 99;`。运行结果（模拟接口实测）：

```
{"errcode":40068,"errmsg":"invalid tagid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40068"}
```

同一个标签删两次，第二次也是这个结果。`errmsg` 的英文是模拟接口写的。⚠️ 真实服务器未实测：用假 access_token 调时，真实服务器先报 40014，走不到检查 tagid 这一步。

### 改坏 2：网址里漏了 tagid

把第 1 步网址里的 `&tagid={tagId}` 删掉：

```csharp
var result = await http.GetFromJsonAsync<JsonNode>($"tag/delete?access_token={token}");
```

编译时先出现一条警告：

```
warning CS0219: The variable 'tagId' is assigned but its value is never used
```

运行结果（模拟接口实测）：

```
{"errcode":40068,"errmsg":"invalid tagid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40068"}
```

全局错误码 40068 的说明里，「未指定标签ID」和「标签ID不存在」是同一个错误码，所以看到 40068 时两种原因都要查。那条编译警告其实已经提示了问题：变量赋了值却没用上，多半是拼网址时漏了。

### 改坏 3：把确认条件写反

把第 2 步的判断改成「输入 n 才取消」：

```csharp
if (answer?.Trim().ToLower() == "n")
```

然后直接按回车。运行结果（模拟接口实测）：

```
即将删除标签：华东区项目组（tagid=2）
  标签里的成员 1 人：zhaoliu
  标签里的部门 1 个：3
删除后不能恢复。成员和部门不会被删除，但他们身上不再有这个标签。
确定要删除吗？输入 y 确认：
{"errcode":0,"errmsg":"deleted"}
删除后再读标签 2：errcode=40068
```

只按了一下回车，标签就被删了。和第 20 章的结论一样：不可逆的操作，**明确同意才执行**。

## 34.7 出错了怎么办

| errcode | 含义 | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40014 | 不合法的 access_token | token 复制错 | 重新调 `gettoken` | ✅ 真实服务器 |
| 41001 | 缺少 access_token | 网址里 `access_token=` 拼错 | 检查网址 | ✅ 真实服务器 |
| 40068 | 不合法的标签ID | tagid 不存在、已经删过、网址里漏了 tagid | 用第 35 章列出全部标签核对 | 模拟接口；⚠️ 真实服务器未实测 |
| 81011 | 无权限操作标签 | 标签不是用你的 Secret 建的 | 用建它的 Secret；超级管理组在后台建的用通讯录同步的 Secret（第 33 章 33.3） | ⚠️ 未实测 |
| 60011 | 指定的成员/部门/标签参数无权限 | 同上 | 同上 | ⚠️ 未实测 |
| 60020 | 不安全的访问 IP | 公网 IP 不在企业可信IP里 | 第 4 章 | ⚠️ 未实测 |

真实服务器的两行是用假 access_token 调 `tag/delete` 实测的：

```
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797438950603993142686399], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
{"errcode":41001,"errmsg":"access_token missing, hint: [1797438950256362732216318], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=41001"}
```

用 POST 调 `tag/delete`（带假 token），真实服务器同样先报 40014，看不出方法错了会怎样，⚠️ 未实测。模拟接口只认 GET，用 POST 会返回 `mock: unknown api`。错误码的含义依据官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)（内容已转述）。

---

## 🧱 类比

| 企业微信 | SQL Server |
|---|---|
| 标签和成员 | `Tag` 表、`Employee` 表，中间一张 `TagMember(TagId, UserId)` 关联表 |
| `tag/delete?tagid=2` | `DELETE FROM TagMember WHERE TagId = 2; DELETE FROM Tag WHERE TagId = 2;`，相当于外键设了 `ON DELETE CASCADE`，只级联到关联表 |
| 成员还在 | `Employee` 表一行都没少 |
| 删除前先 `tag/get` | 先 `SELECT * FROM TagMember WHERE TagId = 2`，看清楚会影响哪些行 |
| 练习 2 的备份 | 删除前 `SELECT … INTO TagMember_Backup`，没有事务可以回滚，备份就是唯一的退路 |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 以为删标签会把里面的人一起删掉，不敢删；或者反过来，想靠删标签清理人员 | 删标签只删名单，不删人 | 删人用第 20、21 章 |
| 删了才发现标签里还有人要用，名单找不回来 | 删除后接口查不到原来的成员 | 删除前存备份（练习 2），需要时用第 32、37 章重建 |
| 多按了一下回车，标签被删了 | 确认条件写成了「输入 n 才取消」（34.6 改坏 3） | 只有输入 y 才删 |
| 删除后，按这个标签发的应用消息发不出去 | 发消息的 `totag` 还写着旧 tagid | 删除前查一下哪些程序、配置用了这个 tagid |
| 在浏览器里打开删除网址测试，标签真没了 | `tag/delete` 是 GET，浏览器打开就执行 | 不要在浏览器里打开删除接口的网址；测试用模拟接口 |
| 后台看得到这个标签，接口却删不掉 | 标签是别的应用建的 | 第 33 章 33.3 |

## 🎯 动手练习

### 练习 1：要删的 tagid 从命令行传进来

把第 2 步改成 `dotnet run -- 2` 删除标签 2。

**验收标准**：

- 不带参数，或者参数不是数字（`dotnet run -- abc`），输出 `用法：dotnet run -- 要删除的标签ID`，不调任何接口；
- `dotnet run -- 1` 先显示「管理层」和人数，输入 y 后删除成功；
- `dotnet run -- 99` 输出「找不到标签 99」和企业微信返回的 40068，不会走到确认那一步。

### 练习 2：删除前把标签和成员存到文件

在第 2 步的基础上，输入 y 以后、调 `tag/delete` 之前，把时间、tagid、名称、成员账号、部门 ID 追加到 `tag-backup.txt`，以后可以照着这份记录重建。

**验收标准**：

- 输入 y 删除后，`tag-backup.txt` 多一行，包含 `tagid=2`、`华东区项目组`、`zhaoliu` 和部门 `3`；
- 输入 n 取消时，不生成也不修改备份文件；
- 先写备份、后删除：备份写不进去时，标签不能被删。

卡住了看文末参考答案。

## 📌 一句话总结

`tag/delete` 是 GET，删掉标签和名单，人和部门都还在；删前显示名单、输入 y 才删。

## 下一章

要删、要改的标签，tagid 从哪里来？第 35 章讲 [列出全部标签](ch35-list-tags.md)：`tag/list` 一次列出企业的全部标签。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：先用 `int.TryParse` 检查参数，不对就提示用法、直接结束。tagid 是数字，转换成功后拼进网址不会出现第 20 章那种 `&` 拼坏网址的问题，所以不用 `Uri.EscapeDataString`。

```csharp
// Ch34Demo\Program.cs（练习 1 参考答案：要删的 tagid 从命令行传进来）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 和第 32 章新建标签时用同一个 Secret

// ① 参数必须是一个数字，否则不调任何接口
if (args.Length != 1 || !int.TryParse(args[0], out int tagId))
{
    Console.WriteLine("用法：dotnet run -- 要删除的标签ID");
    return;
}

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ② 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ③ 先读出标签，显示名称和人数
var tag = await http.GetFromJsonAsync<JsonNode>($"tag/get?access_token={token}&tagid={tagId}");
if ((int)tag!["errcode"]! != 0) { Console.WriteLine($"找不到标签 {tagId}：{tag.ToJsonString()}"); return; }
Console.WriteLine($"即将删除标签：{tag["tagname"]}（tagid={tagId}），成员 {tag["userlist"]!.AsArray().Count} 人，部门 {tag["partylist"]!.AsArray().Count} 个");

// ④ 输入 y 才删
Console.Write("确定要删除吗？输入 y 确认：");
if (Console.ReadLine()?.Trim().ToLower() != "y") { Console.WriteLine("已取消，没有删除任何标签。"); return; }

var result = await http.GetFromJsonAsync<JsonNode>($"tag/delete?access_token={token}&tagid={tagId}");
Console.WriteLine(result!.ToJsonString());
```

运行（模拟接口实测）：

```
PS D:\wecom-study\Ch34Demo> dotnet run
用法：dotnet run -- 要删除的标签ID

PS D:\wecom-study\Ch34Demo> dotnet run -- abc
用法：dotnet run -- 要删除的标签ID

PS D:\wecom-study\Ch34Demo> dotnet run -- 1
即将删除标签：管理层（tagid=1），成员 2 人，部门 0 个
确定要删除吗？输入 y 确认：y
{"errcode":0,"errmsg":"deleted"}

PS D:\wecom-study\Ch34Demo> dotnet run -- 99
找不到标签 99：{"errcode":40068,"errmsg":"invalid tagid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40068"}
```

### 练习 2 参考答案

思路：删除前已经用 `tag/get` 读到了名单，把它和时间一起用 `File.AppendAllLines` 追加到文件，**写完再删**。如果文件写不进去（比如没有权限），`AppendAllLines` 抛异常，程序停在这里，`tag/delete` 不会被调用。

```csharp
// Ch34Demo\Program.cs（练习 2 参考答案：删除前把标签和成员存到文件）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 和第 32 章新建标签时用同一个 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

int tagId = 2;

// ② 读出标签
var tag = await http.GetFromJsonAsync<JsonNode>($"tag/get?access_token={token}&tagid={tagId}");
if ((int)tag!["errcode"]! != 0) { Console.WriteLine(tag.ToJsonString()); return; }
string userIds = string.Join(",", tag["userlist"]!.AsArray().Select(u => (string)u!["userid"]!));
string partyIds = string.Join(",", tag["partylist"]!.AsArray().Select(p => (int)p!));
Console.WriteLine($"即将删除标签：{tag["tagname"]}（tagid={tagId}）  成员={userIds}  部门={partyIds}");

Console.Write("确定要删除吗？输入 y 确认：");
if (Console.ReadLine()?.Trim().ToLower() != "y") { Console.WriteLine("已取消，没有删除任何标签。"); return; }

// ③ 先存备份，再删除。备份写不进去会抛异常，程序停下，标签不会被删
string file = Path.GetFullPath("tag-backup.txt");
File.AppendAllLines(file, [$"{DateTime.Now:yyyy-MM-dd HH:mm:ss}\ttagid={tagId}\ttagname={tag["tagname"]}\tuserlist={userIds}\tpartylist={partyIds}"]);
Console.WriteLine($"已备份到 {file}");

var result = await http.GetFromJsonAsync<JsonNode>($"tag/delete?access_token={token}&tagid={tagId}");
Console.WriteLine(result!.ToJsonString());
```

模拟接口实测输出（沙箱是 Linux，路径是 `/tmp/…` 的形式）：

```
即将删除标签：华东区项目组（tagid=2）  成员=zhaoliu  部门=3
确定要删除吗？输入 y 确认：y
已备份到 /tmp/wecomrun.Utt5/tag-backup.txt
{"errcode":0,"errmsg":"deleted"}
```

文件内容（字段之间是 Tab）：

```
2026-12-16 16:41:42	tagid=2	tagname=华东区项目组	userlist=zhaoliu	partylist=3
```

输入 n 时程序在确认那一步就 `return` 了，实测目录里没有生成 `tag-backup.txt`。重建时，用第 32 章新建同名标签（`tag/create` 可以指定 tagid，能不能用回已删除的 tagid ⚠️ 未核实），再用第 37 章把 `userlist`、`partylist` 加回去。在 Windows 上用 `dotnet run` 运行时，文件在项目文件夹里；在 VS 里按 `Ctrl+F5` 运行时在 `bin\Debug\net10.0` 里，以程序输出的路径为准。
