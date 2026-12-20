# 第 8 章 按条件组装请求体

## 这一章解决什么问题

修改成员时，你往往只想改其中一两项：这次只改职务，下次只改手机号。界面上没填的、表格里空着的格子，就不应该发给企业微信。第 7 章的匿名对象做不到这一点，它的每个属性都会被发出去。这一章用 `JsonObject` 在运行时按条件加字段，做到「有值才传」。

## 开始之前

- 前面几章你已经会了：
  - 第 5 章：调 `gettoken` 取 access_token；
  - 第 6 章：用 `JsonNode` 按字段名取值；
  - 第 7 章：用 `PostAsJsonAsync` 把匿名对象作为请求体发出去。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：45 分钟。
- 关于 Secret：本章示例为了简单只用一个 Secret；在真实企业里读成员详情（`user/get`）要用[第 4A 章](ch04A-app-secret.md)的自建应用 Secret。

本章的新概念有三个：**传 null 和不传的区别**、**JsonObject**（可以随时加字段的 JSON 对象）、**JsonArray**（可以随时加元素的 JSON 数组）。

演示场景是修改李四的信息，用 `user/update`（更新成员）接口。这一章只用它演示怎样组装请求体，接口本身的规则（哪些字段能改、部门会被整体替换、已激活成员的手机号改不了）在第 18 章讲。

---

## 8.1 JsonObject 是做什么的

**白话定义**：`JsonObject`（`System.Text.Json.Nodes` 命名空间里的类）是一个可以在运行时添加、修改、删除字段的 JSON 对象，用法像 `Dictionary<string, JsonNode?>`。它就是第 6 章 `JsonNode` 的一种，读返回时取到的对象节点也是它。

**用在什么场景**：

| 场景 | 为什么要按条件加字段 |
|---|---|
| 修改成员，只改填了的项 | 没填的项不传，企业微信就不会动它（第 18 章） |
| 用 Excel 批量更新成员（第 40 章） | 表格里空着的格子不传，避免把原有数据清掉 |
| 请求体的字段名是运行时才知道的 | 匿名对象的属性名要在写代码时定好，`JsonObject` 的字段名是字符串，可以用变量 |

**什么时候不该用它**：

| 情况 | 应该用什么 |
|---|---|
| 请求体的字段是固定的，每次都要传 | 用第 7 章的匿名对象，写起来更短，例如 `new { mobile = "…" }` |
| 只是想读返回值 | 用第 6 章的 `JsonNode` 按字段名取，不需要自己 new `JsonObject` |

## 8.2 原理：匿名对象为什么做不到「有值才传」

匿名对象 `new { userid = …, position = …, mobile = … }` 在编译时就生成了一个有这三个属性的类。属性的个数和名字都是定死的，运行时不能少一个，所以序列化出来永远是三个字段。没填的值只能是 `null` 或 `""`，字段本身还在。

`JsonObject` 是一个运行时的容器，先放必填的 `userid`，再用 `if` 判断，有值的字段才放进去：

![传 null 和不传的区别](images/ch08-01-传null和不传.png)

组装请求体的过程：

```mermaid
graph TB
    A["new JsonObject<br/>先放必填的 userid"] --> B{"职务有值吗"}
    B -- 有 --> C["body[position] = 新职务"]
    B -- 没有 --> D{"部门列表有值吗"}
    C --> D
    D -- 有 --> E["建 JsonArray，逐个 Add<br/>body[department] = 数组"]
    D -- 没有 --> F["打印 body.ToJsonString()"]
    E --> F
    F --> G["PostAsJsonAsync 发出去"]
```

`JsonObject` 里放字段，`JsonArray` 里放数组元素，值（字符串、数字）直接赋值，会自动转换：

![JsonObject 和 JsonArray](images/ch08-02-JsonObject和JsonArray.png)

## 8.3 第 1 步：看看传 null 和不传有什么不同

这一步不发请求，只把三种写法序列化出来比较。

```csharp
// Ch08Demo\Program.cs（第 1 步：匿名对象和 JsonObject 序列化出来有什么不同）
using System.Text.Json;
using System.Text.Json.Nodes;

// 假设这是从界面或表格里读到的：只填了职务，手机号没填
string newPosition = "销售主管";
string? newMobile = null;

// ① 匿名对象：属性在编译时就定死了，没填的 mobile 也会被发出去，值是 null
var anonymous = new { userid = "lisi", position = newPosition, mobile = newMobile };
Console.WriteLine($"匿名对象：{JsonSerializer.Serialize(anonymous, JsonSerializerOptions.Web)}");

// ② JsonObject：先放必填的 userid，其他字段有值才加进去
var body = new JsonObject { ["userid"] = "lisi" };
if (!string.IsNullOrEmpty(newPosition)) body["position"] = newPosition;
if (!string.IsNullOrEmpty(newMobile)) body["mobile"] = newMobile;
Console.WriteLine($"JsonObject：{body.ToJsonString()}");

// ③ JsonObject 里也可以明确放一个 null，结果和匿名对象一样，字段还在
var withNull = new JsonObject { ["userid"] = "lisi", ["mobile"] = null };
Console.WriteLine($"放了 null 的 JsonObject：{withNull.ToJsonString()}");
```

实测输出：

```
匿名对象：{"userid":"lisi","position":"\u9500\u552E\u4E3B\u7BA1","mobile":null}
JsonObject：{"userid":"lisi","position":"\u9500\u552E\u4E3B\u7BA1"}
放了 null 的 JsonObject：{"userid":"lisi","mobile":null}
```

`\u9500\u552E\u4E3B\u7BA1` 就是「销售主管」。.NET 默认把非英文字符写成 `\u` 加 4 位十六进制的形式，这是合法的 JSON，模拟接口收到后还原成了中文。⚠️ 企业微信全局错误码里有一个 40033「不合法的请求字符，不能包含 \uxxxx 格式的字符」，真实企业会不会因此拒绝，本书没有实测；如果遇到 40033，改法见第 17 章踩坑警告和附录 C。模拟接口收到的请求体也是这个样子（8.4 节），读回来是正常的中文。

| 写法 | 请求体里的 mobile | 服务器理解成 |
|---|---|---|
| 匿名对象，值是 null | `"mobile":null` | 「把手机号改成 null」 |
| `JsonObject` 里放了 null | `"mobile":null` | 同上 |
| `JsonObject` 里不放 | 没有这个字段 | 「手机号不改」 |

关键在于：**null 也是一个值**。字段出现在请求体里，服务器就会处理它。真实服务器收到 `"mobile":null` 会怎样处理，官方文档没有说明，⚠️ 未实测。最稳的做法是不改的字段根本不放进请求体。

`System.Text.Json` 也有一个设置能让匿名对象跳过值为 null 的属性（`DefaultIgnoreCondition`）。本教程不用它：它只认 null，表格里空格子读出来常常是 `""`，它照样会发出去；而且这个设置一改就影响所有属性，读代码的人看不出哪些字段会被跳过。用 `if` 一个一个判断，条件写在眼前，最直观。

## 8.4 第 2 步：修改成员时只提交填了的字段

场景：要把李四的职务改成「销售主管」，部门改成 2 和 4；姓名、手机号不改（空字符串表示不改）。

`Program.cs` 整个替换成：

```csharp
// Ch08Demo\Program.cs（第 2 步：修改成员时只提交填了的字段）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // user/get 以外的接口用它；真实企业里 user/get 要用自建应用的 Secret（第 14 章）

// 要修改的内容：空字符串、空数组表示「这一项不改」
string userId = "lisi";
string newName = "";
string newPosition = "销售主管";
string newMobile = "";
int[] newDepartments = { 2, 4 };

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token（第 5 章）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 组装请求体：userid 必填，其他字段有值才加
var body = new JsonObject { ["userid"] = userId };
if (newName != "") body["name"] = newName;
if (newPosition != "") body["position"] = newPosition;
if (newMobile != "") body["mobile"] = newMobile;

// ③ 数组字段：先建一个 JsonArray，把每个元素加进去，再放进 JsonObject
if (newDepartments.Length > 0)
{
    var departments = new JsonArray();
    foreach (var d in newDepartments)
        departments.Add(d);
    body["department"] = departments;
}

// ④ 发之前先打印请求体，确认要改的就是这几个字段
Console.WriteLine($"请求体：{body.ToJsonString()}");

// ⑤ JsonObject 和匿名对象一样，直接交给 PostAsJsonAsync。字段细节见第 18 章
var resp = await http.PostAsJsonAsync($"user/update?access_token={token}", body);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine($"返回：{result!.ToJsonString()}");
if ((int)result["errcode"]! != 0) return;

// ⑥ 再读一次，确认改了的字段变了，没传的字段没变
var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={token}&userid={userId}");
Console.WriteLine($"修改后：姓名 {(string)user!["name"]!}，职务 {(string)user["position"]!}，手机 {(string)user["mobile"]!}，部门 {user["department"]!.ToJsonString()}");
```

### 运行

```
PS D:\wecom-study\Ch08Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
请求体：{"userid":"lisi","position":"\u9500\u552E\u4E3B\u7BA1","department":[2,4]}
返回：{"errcode":0,"errmsg":"updated"}
修改后：姓名 李四，职务 销售主管，手机 13800000002，部门 [2,4]
```

模拟接口收到的请求（`SHOWMOCK=1` 实测）：

```
GET /cgi-bin/gettoken?corpid=ww1234567890abcdef&corpsecret=%E9%80%9A%E8%AE%AF%E5%BD%95%E5%90%8C%E6%AD%A5%E7%9A%84Secret
POST /cgi-bin/user/update?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"userid":"lisi","position":"\u9500\u552E\u4E3B\u7BA1","department":[2,4]}
GET /cgi-bin/user/get?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef&userid=lisi
```

请求体里只有 `userid`、`position`、`department` 三个字段，`name` 和 `mobile` 没有出现。修改后再读一次：职务和部门变了，姓名「李四」、手机号 13800000002 没变。

⚠️ 真实企业的成功输出未实机验证。真实服务器「不传的字段不变」这条规则在第 18 章讲。

### 拆解

| 代码 | 作用 |
|---|---|
| `new JsonObject { ["userid"] = userId }` | 建一个只有 `userid` 字段的对象。`["userid"] = …` 是集合初始化器里的索引器写法 |
| `if (newPosition != "") body["position"] = newPosition;` | 有值才加。`body["字段名"] = 值` 用起来和 `Dictionary` 一样 |
| `var departments = new JsonArray();` | 建一个空数组 |
| `departments.Add(d);` | 把每个 `int` 加进数组，自动转成 JSON 数字 |
| `body["department"] = departments;` | 把数组作为一个字段放进对象，序列化后是 `"department":[2,4]` |
| `body.ToJsonString()` | 把整个对象变成 JSON 文本。**发请求前先打印出来看一眼**，确认要改的就是这几项 |
| `PostAsJsonAsync(地址, body)` | `JsonObject` 和匿名对象一样直接交给它，不用先转字符串 |

两点和匿名对象不同（都已实测）：

| | 匿名对象 | JsonObject |
|---|---|---|
| 字段名大小写 | `PostAsJsonAsync` 会把 `UserId` 改成 `userId`（第 7 章） | 原样输出，`["UserId"]` 发出去就是 `"UserId"` |
| 按字段名读 | 不能读 | 区分大小写，`body["userid"]` 读不到 `"UserId"` 字段 |

所以 `JsonObject` 的字段名更要照抄文档，全部小写。

### 为什么数组要一个一个 Add

`newDepartments` 是 C# 的 `int[]`，不是 `JsonNode`，不能直接赋给 `body["department"]`（改坏 2）。`JsonArray` 里每个元素都必须是 `JsonNode`，`Add(d)` 在加入时把 `int` 转成了 JSON 数字。元素写死时也可以直接写 `new JsonArray(2, 4)`，每个数字会自动转换（实测输出 `[2,4]`）。

## 8.5 改坏一处试试

### 改坏 1：同一个字段加了两次

`JsonObject` 除了 `body["字段名"] = 值`，还有一个 `Add` 方法。把姓名、职务两行改成 `Add`，复制粘贴时 `"position"` 多加了一次：

```csharp
if (newName != "") body.Add("name", newName);
if (newPosition != "") body.Add("position", newPosition);
body.Add("position", "销售总监");
```

模拟接口实测输出：

```
Unhandled exception. System.ArgumentException: An item with the same key has already been added. Key: position (Parameter 'key')
   at System.Collections.ThrowHelper.ThrowDuplicateKey[TKey](TKey key)
   at System.Collections.Generic.OrderedDictionary`2.TryInsert(Int32 index, TKey key, TValue value, InsertionBehavior behavior, Int32& keyIndex)
   at System.Collections.Generic.OrderedDictionary`2.Add(TKey key, TValue value)
   at System.Text.Json.Nodes.JsonObject.Add(String propertyName, JsonNode value)
   at Program.<Main>$(String[] args) in /tmp/wecomrun.Yo1i/Program.cs:line 26
   at Program.<Main>(String[] args)
```

`Add` 和 `Dictionary.Add` 一样，键已经存在就抛 `ArgumentException`。堆栈里能看到 `JsonObject` 内部就是一个 `OrderedDictionary`（保持加入顺序的字典），所以序列化出来的字段顺序和加入顺序一致。

如果用索引器写两次：

```csharp
if (newPosition != "") body["position"] = newPosition;
body["position"] = "销售总监";
```

实测**不报错**，后一次覆盖前一次，请求体变成 `{"userid":"lisi","position":"\u9500\u552E\u603B\u76D1","department":[2,4]}`，李四的职务被改成了「销售总监」。

| 写法 | 字段已存在时 | 适合 |
|---|---|---|
| `body.Add("position", 值)` | 抛 `ArgumentException` | 想让重复的字段立刻暴露出来 |
| `body["position"] = 值` | 悄悄覆盖 | 本教程的写法。代码短；发请求前打印 `ToJsonString()` 检查 |

### 改坏 2：数组没有转成 JsonNode

把第 ③ 步整个 `if` 块换成一行，直接把 `int[]` 赋给字段：

```csharp
if (newDepartments.Length > 0) body["department"] = newDepartments;
```

编译报错（实测原文，中文版 VS 的错误号相同，说明文字是中文）：

```
Program.cs(29,53): error CS0029: Cannot implicitly convert type 'int[]' to 'System.Text.Json.Nodes.JsonNode'
```

`string`、`int` 能直接赋给 `body["…"]`，是因为 `JsonNode` 为它们定义了隐式转换；`int[]` 没有这样的转换。

想当然地包一层 `new JsonArray(…)`：

```csharp
if (newDepartments.Length > 0) body["department"] = new JsonArray(newDepartments);
```

还是编译报错（实测原文）：

```
Program.cs(29,67): error CS1503: Argument 1: cannot convert from 'int[]' to 'System.Text.Json.Nodes.JsonNodeOptions?'
```

这个错误信息有点绕：`JsonArray` 有一个构造函数的第一个参数是 `JsonNodeOptions?`（设置项），编译器拿 `int[]` 去配这个构造函数，没配上。另一个构造函数 `JsonArray(params JsonNode?[] items)` 要的是 `JsonNode?` 数组，`int[]` 也不是。

| 改法 | 代码 | 实测 |
|---|---|---|
| 逐个 `Add`（本教程的写法） | `foreach (var d in newDepartments) departments.Add(d);` | 输出 `[2,4]` |
| 先把每个元素转成 `JsonNode?` | `new JsonArray(newDepartments.Select(d => (JsonNode?)d).ToArray())` | 输出 `[2,4]` |

第二种一行就够，但要多理解一层 LINQ 和类型转换，本教程用第一种。

## 8.6 出错了怎么办

| 现象或 errcode | 原因 | 处理办法 | 实测 |
|---|---|---|---|
| `ArgumentException: An item with the same key has already been added` | 用 `Add` 加了同名字段 | 删掉重复的那一行，或者改用索引器 | ✅ 模拟接口 |
| error CS0029: Cannot implicitly convert type 'int[]' to 'System.Text.Json.Nodes.JsonNode' | 数组直接赋给字段 | 建 `JsonArray` 逐个 `Add` | ✅ 编译实测 |
| error CS1503: cannot convert from 'int[]' to 'System.Text.Json.Nodes.JsonNodeOptions?' | `new JsonArray(int数组)` | 同上 | ✅ 编译实测 |
| 40014 invalid access_token | access_token 不对 | 重新调 `gettoken` | ✅ 真实服务器（curl 带假 token 调 `user/update`） |
| 60111 | 账号不存在（官方全局错误码「UserID不存在」） | 确认 `userid`，第 18 章 | ⚠️ 未实测（模拟接口返回 60111） |
| 60003 或 60123 | 部门不存在。官方全局错误码里两个码都表示部门不存在：60003「部门ID不存在」，60123「无效的部门id，部门不存在通讯录中」 | 确认部门 ID，第 18 章 | ⚠️ 未实测，`user/update` 真实返回哪一个未核实（模拟接口返回 60003） |

`user/update` 本身的错误码在第 18 章整理。

---

## 🧱 类比

按条件组装请求体，和 WebForm 里拼一条「只更新填了的列」的 UPDATE 语句是同一件事：

| JsonObject | 动态拼 SQL |
|---|---|
| `new JsonObject { ["userid"] = userId }` | `WHERE UserId = @UserId` |
| `if (newPosition != "") body["position"] = newPosition;` | `if (txtPosition.Text != "") sets.Add("Position = @Position");` |
| 没加进去的字段不改 | 没出现在 `SET` 里的列不改 |
| 放了 `"mobile":null` | `SET Mobile = NULL`，把原来的值清空了 |
| 打印 `body.ToJsonString()` 检查 | 执行前打印拼好的 SQL 检查 |

传 null 和不传的区别，就是 `SET Mobile = NULL` 和 `SET` 里根本没有 `Mobile` 的区别。

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 只想改职务，结果手机号或姓名也被动了 | 用匿名对象，没填的字段也带着 `null` 或 `""` 发出去了 | 改用 `JsonObject`，有值才加 |
| 同一个字段被悄悄覆盖 | 索引器写了两次，后一次覆盖前一次（改坏 1） | 发请求前打印 `ToJsonString()` 检查 |
| `JsonObject` 的字段名写成 `UserId`，接口说缺少 userid | `JsonObject` 的字段名原样输出，不会转小写（实测） | 字段名照抄文档，全部小写 |
| 打印出来的请求体里中文变成 `\u9500\u552E…` | 默认转义了非英文字符（8.3） | 不用处理，这是合法的 JSON，服务器能正确还原 |
| 判断「有没有值」时漏了空格 | 用户输入了一个空格，`!= ""` 判断为有值，把职务改成了空格 | 输入的值先 `Trim()`（练习 2） |

## 🎯 动手练习

### 练习 1：设置直属上级

`user/update` 的 `direct_leader`（直属上级）是一个字符串数组，例如 `["zhangsan"]`。在第 2 步代码的基础上改：要设置的直属上级放在 `string[] newLeaders` 里，数组不为空才传。这次职务留空，不改。

**验收标准**：

- 打印的请求体是 `{"userid":"lisi","direct_leader":["zhangsan"]}`，没有 `position`；
- 修改后读回来，直属上级是 `["zhangsan"]`，职务还是原来的「销售员」（模拟接口的数据）。

### 练习 2：从键盘输入要改的内容

程序运行时依次提示输入新职务、新手机号，直接回车表示这一项不改。两项都没填时，输出 `没有要修改的内容`，不发请求。

**验收标准**：

- 只输入职务 `销售主管`、手机号直接回车：请求体里只有 `userid` 和 `position`；
- 职务直接回车、只输入手机号 `13800000012`：请求体里只有 `userid` 和 `mobile`，读回来手机号已经变了（李四是未激活成员，手机号可以由接口修改，见第 18 章）；
- 两项都直接回车：输出 `没有要修改的内容`，模拟接口没有收到 `user/update` 请求。

提示：`Console.ReadLine()` 读一行输入；`JsonObject` 有 `Count` 属性，表示有几个字段。

卡住了看文末参考答案。

## 📌 一句话总结

用 `JsonObject` 组装请求体，有值的字段才加进去；不传和传 null 不是一回事。

## 下一章

前面几章的代码都写了 `if ((int)xxx["errcode"]! != 0)`，但没细说为什么 HTTP 返回 200 也可能出错。第 9 章讲 [怎样判断接口有没有出错](ch09-check-errcode.md)：errcode 和 errmsg，以及怎样查错误码。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：字符串数组和数字数组的写法一样，建 `JsonArray`，逐个 `Add`，再放进 `JsonObject`。`Add` 一个 `string` 时自动转成 JSON 字符串。

```csharp
// Ch08Demo\Program.cs（练习 1 参考答案：直属上级是字符串数组，有值才传）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // user/get 以外的接口用它；真实企业里 user/get 要用自建应用的 Secret（第 14 章）

string userId = "lisi";
string newPosition = "";                  // 空字符串表示不改
string[] newLeaders = { "zhangsan" };     // 空数组表示不改

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

var body = new JsonObject { ["userid"] = userId };
if (newPosition != "") body["position"] = newPosition;

// 字符串数组和数字数组的写法一样：逐个 Add 进 JsonArray
if (newLeaders.Length > 0)
{
    var leaders = new JsonArray();
    foreach (var l in newLeaders)
        leaders.Add(l);
    body["direct_leader"] = leaders;
}
Console.WriteLine($"请求体：{body.ToJsonString()}");

var resp = await http.PostAsJsonAsync($"user/update?access_token={token}", body);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine($"返回：{result!.ToJsonString()}");
if ((int)result["errcode"]! != 0) return;

var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={token}&userid={userId}");
Console.WriteLine($"修改后：职务 {(string)user!["position"]!}，直属上级 {user["direct_leader"]!.ToJsonString()}");
```

模拟接口实测输出：

```
请求体：{"userid":"lisi","direct_leader":["zhangsan"]}
返回：{"errcode":0,"errmsg":"updated"}
修改后：职务 销售员，直属上级 ["zhangsan"]
```

### 练习 2 参考答案

思路：`Console.ReadLine()` 读到的就是「这一项填了什么」。输入结束时它返回 `null`，用 `?? ""` 当作直接回车；再 `Trim()` 去掉空格。组装完以后 `body.Count == 1` 说明只有 `userid`，什么都没填。

```csharp
// Ch08Demo\Program.cs（练习 2 参考答案：从键盘输入要改的内容，直接回车表示不改）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // user/get 以外的接口用它；真实企业里 user/get 要用自建应用的 Secret（第 14 章）
string userId = "lisi";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ReadLine 在输入结束时返回 null，?? "" 把它当成直接回车；Trim 去掉误输入的空格
Console.Write("新职务（直接回车不改）：");
string newPosition = (Console.ReadLine() ?? "").Trim();
Console.Write("新手机号（直接回车不改）：");
string newMobile = (Console.ReadLine() ?? "").Trim();

var body = new JsonObject { ["userid"] = userId };
if (newPosition != "") body["position"] = newPosition;
if (newMobile != "") body["mobile"] = newMobile;

// 除了 userid 什么都没填，就不用发请求了
if (body.Count == 1)
{
    Console.WriteLine("没有要修改的内容");
    return;
}
Console.WriteLine($"请求体：{body.ToJsonString()}");

var resp = await http.PostAsJsonAsync($"user/update?access_token={token}", body);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine($"返回：{result!.ToJsonString()}");
if ((int)result["errcode"]! != 0) return;

var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={token}&userid={userId}");
Console.WriteLine($"修改后：职务 {(string)user!["position"]!}，手机 {(string)user["mobile"]!}");
```

模拟接口实测，输入 `销售主管`、直接回车：

```
新职务（直接回车不改）：新手机号（直接回车不改）：请求体：{"userid":"lisi","position":"\u9500\u552E\u4E3B\u7BA1"}
返回：{"errcode":0,"errmsg":"updated"}
修改后：职务 销售主管，手机 13800000002
```

直接回车、输入 `13800000012`：

```
新职务（直接回车不改）：新手机号（直接回车不改）：请求体：{"userid":"lisi","mobile":"13800000012"}
返回：{"errcode":0,"errmsg":"updated"}
修改后：职务 销售员，手机 13800000012
```

两次都直接回车：

```
新职务（直接回车不改）：新手机号（直接回车不改）：没有要修改的内容
```

这次模拟接口只收到了 `gettoken` 请求，没有 `user/update`（`SHOWMOCK=1` 实测）。

实测时输入是用管道喂给程序的，所以输入的内容没有显示在提示后面，几行提示连在了一起。你在键盘上输入时，每个提示后面会显示你输入的内容并换行。
