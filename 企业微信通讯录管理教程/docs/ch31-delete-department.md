# 第 31 章 删除部门

## 这一章解决什么问题

项目结束了，「临时项目组」要撤掉；组织调整后，某个区域的部门不再需要。这一章用 `department/delete` 删除部门。这个接口本身只有一个参数，难点在于：**部门下还有成员或子部门时删不掉**。所以本章重点讲删不掉时返回什么、怎样先把部门清空、一整支部门按什么顺序删。

## 开始之前

- 前面几章你已经会了：
  - 第 13 章：用 `user/list_id` 找出每个部门里有哪些人；
  - 第 18 章：用 `user/update` 改成员的 `department`，**部门列表会被整体替换**；
  - 第 25 章：用 `simplelist` 取部门的 id 和 parentid；
  - 第 29 章：用 `department/create` 新建部门。本章的程序先建一个空部门再删，这样在模拟接口上能反复运行。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：45 分钟。

本章的新概念有两个：**只能删空部门**、**从下往上删**。

---

## 31.1 这个接口是做什么的

**白话定义**：`department/delete`（删除部门）按部门 ID 删除一个部门。这个部门必须是空的：里面没有成员，下面没有子部门。根部门不能删。

**用在什么场景**：

| 场景 | 怎么做 |
|---|---|
| 撤销一个已经没人的部门 | 直接删（第 1 步） |
| 撤销一个还有人的部门 | 先把人移到别的部门，再删（练习 1） |
| 撤销一整支部门（区域和它下面的办事处） | 从最下层开始逐个删（练习 2） |
| 和人事系统同步：人事系统里撤掉的部门 | 先把人调走，再删 |

**什么时候不该用它**：

| 情况 | 应该用什么 |
|---|---|
| 部门只是改名或换了上级 | 第 30 章的 `department/update`。删了重建，部门 ID 会变，人要重新加 |
| 想把一个人移出这个部门 | 第 18 章的 `user/update` 改这个人的 `department` |
| 部门暂时不用，以后可能恢复 | 企业微信没有「停用部门」。部门空着放着不影响什么；删了再建是一个新 ID |
| 几百个部门按一张表整体调整 | 第 45 章的全量覆盖部门 |

## 31.2 接口的原始格式

### 请求

```
GET https://qyapi.weixin.qq.com/cgi-bin/department/delete?access_token=ACCESS_TOKEN&id=ID
```

注意是 **GET** 请求，部门 ID 放在网址里，没有请求体。和第 20 章的 `user/delete` 一样。

| 参数 | 位置 | 必填 | 说明 |
|---|---|---|---|
| access_token | 网址 | 是 | 通讯录同步的 Secret 换来的 |
| id | 网址 | **是** | 要删除的部门 ID。官方注明：不能删除根部门；不能删除含有子部门、成员的部门 |

**权限**：要有这个部门的管理权限。删除是写入接口，用**通讯录同步**的 Secret（第 29 章 29.2），它的权限范围是全公司。

### 返回

```json
{
  "errcode": 0,
  "errmsg": "deleted"
}
```

成功时 errmsg 是 `deleted`。

格式依据官方文档 [删除部门](https://developer.work.weixin.qq.com/document/path/90207)，内容已转述。

## 31.3 原理：只能删空部门

这是本章第一个新概念。部门下只要还挂着东西，企业微信就不让删：

![department/delete 只能删「空」部门](images/ch31-01-只能删空部门.png)

| 挡住删除的 | 错误码（全局错误码） | 为什么这样设计 |
|---|---|---|
| 部门下有成员 | 60005 部门下存在成员 | 部门删了，这些人就不知道该在哪了。企业微信不替你决定把他们放到哪里 |
| 部门下有子部门 | 60006 部门下存在子部门 | 子部门的 parentid 会指向一个不存在的部门，树就断了（第 28 章） |
| 根部门 | 60007 不允许删除根部门 | 根部门就是企业本身 |

错误码依据 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)，内容已转述。

这和 SQL Server 里外键的默认行为一样：子表还有行引用它，父表的行删不掉（见本章的类比）。企业微信**没有**级联删除，不会把下级部门和成员一起删掉。这是好事：删错一个部门不会连带删掉一批人。

## 31.4 第 1 步：删除一个空部门

模拟接口每次启动都是初始数据，示例企业里 4 个部门都不是空的。所以这一步先用第 29 章的办法建一个空部门「临时项目组」，再删掉它。

### 建项目

新建控制台项目 `Ch31Demo`，步骤和第 13 章 13.5 一样。⚠️ VS 界面操作未实机验证。

```
PS D:\wecom-study> dotnet new console -n Ch31Demo
```

### 代码

```csharp
// Ch31Demo\Program.cs（第 1 步：删除一个空部门，再用 simplelist 确认）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 删除部门是写入接口，用通讯录同步的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 先建一个空部门来删（第 29 章）。真实企业里换成你要删的部门 ID，删掉这一段
var created = await http.PostAsJsonAsync($"department/create?access_token={token}", new { name = "临时项目组", parentid = 1 });
var createJson = await created.Content.ReadFromJsonAsync<JsonNode>();
if ((int)createJson!["errcode"]! != 0) { Console.WriteLine(createJson.ToJsonString()); return; }
int deptId = (int)createJson["id"]!;
Console.WriteLine($"新建了空部门 {deptId}");

// ③ department/delete 是 GET 请求，部门 ID 放在网址里
var result = await http.GetFromJsonAsync<JsonNode>($"department/delete?access_token={token}&id={deptId}");
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

// ④ simplelist 里应该找不到它了
var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={token}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
bool stillThere = list["department_id"]!.AsArray().Any(d => (int)d!["id"]! == deptId);
Console.WriteLine(stillThere ? $"部门 {deptId} 还在" : $"部门 {deptId} 已经不在组织架构里了");
```

在你自己的企业里运行时，把第 ② 步换成 `int deptId = 要删的部门ID;`。删除前先用第 25、26 章确认这个 ID 就是你要删的部门。

### 运行

```
PS D:\wecom-study\Ch31Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
新建了空部门 5
{"errcode":0,"errmsg":"deleted"}
部门 5 已经不在组织架构里了
```

⚠️ 真实企业的成功输出未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `GetFromJsonAsync<JsonNode>($"department/delete?...&id={deptId}")` | GET 请求，ID 拼在网址里 |
| `.Any(d => (int)d!["id"]! == deptId)` | 在 `simplelist` 的结果里找这个 ID，找不到说明删掉了 |

和第 20 章删除成员不同，本章没有让你输入 y 确认。原因是空部门删了损失很小：没有人、没有下级，要的话再建一个就是（只是 ID 变了）。真正要小心的是练习 1 里「先把人移走」那一步。

删掉的部门 ID 以后会不会被自动生成的新部门再用上，⚠️ 未核实。程序里保存的旧部门 ID，删除后要一起清理掉。

## 31.5 第 2 步：哪些部门删不掉

依次试删部门 4（里面有赵六）、部门 3（下面有部门 4）、部门 1（根部门）。`Program.cs` 整个替换成：

```csharp
// Ch31Demo\Program.cs（第 2 步：试着删除有成员、有下级的部门和根部门，看哪些删不掉）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 删除部门用通讯录同步的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 部门 4 里有赵六；部门 3 下面有部门 4；部门 1 是根部门
foreach (int id in new[] { 4, 3, 1 })
{
    var result = await http.GetFromJsonAsync<JsonNode>($"department/delete?access_token={token}&id={id}");
    int code = (int)result!["errcode"]!;
    string why = code switch
    {
        0 => "已删除",
        60005 => "部门下还有成员",
        60006 => "部门下还有子部门",
        60007 => "根部门不能删除",
        _ => (string)result["errmsg"]!
    };
    Console.WriteLine($"删除部门 {id}：errcode={code}，{why}");
}
```

### 运行结果（模拟接口实测）

```
删除部门 4：errcode=60005，部门下还有成员
删除部门 3：errcode=60006，部门下还有子部门
删除部门 1：errcode=60007，根部门不能删除
```

三个都没删掉，数据原样不动。⚠️ 真实服务器返回的错误码未实测，表里的错误码按全局错误码整理。

### 拆解

| 代码 | 作用 |
|---|---|
| `foreach (int id in new[] { 4, 3, 1 })` | 一个失败不影响下一个 |
| `code switch { ... }` | 把错误码翻译成中文，和第 19 章 `StatusText` 的写法一样 |
| `_ => (string)result["errmsg"]!` | 没列出的错误码，直接显示 errmsg |

**先报哪个**：部门 3 里也有人（王五、赵六），下面也有部门 4。既有成员又有子部门时，真实服务器先报 60005 还是 60006，官方文档没写，⚠️ 未核实；模拟接口先检查子部门。根部门同样既有人又有下级，模拟接口先报 60007，真实服务器 ⚠️ 未实测。所以程序不要靠「报了 60006 就说明没有成员」来判断，删不掉时两样都检查一遍。

## 31.6 原理：先清空，再从下往上删

这是本章第二个新概念。删不掉的部门，按错误码分别处理：

![删不掉怎么办：先清空，再从下往上删](images/ch31-02-先清空再删除.png)

```mermaid
graph TB
    A["要删部门 X"] --> B{"X 下面有子部门？"}
    B -- 有 --> C["先对每个子部门<br/>做同样的事"]
    C --> D{"X 里还有成员？"}
    B -- 没有 --> D
    D -- 有 --> E["user/update<br/>把人移到别的部门"]
    E --> F["department/delete X"]
    D -- 没有 --> F
```

| 情况 | 怎么清空 | 注意 |
|---|---|---|
| 部门里有人（60005） | 用 `user/list_id` 找出这个部门的人，逐个 `user/update` 改 `department` | `department` 是**整体替换**（第 18 章），要传「去掉这个部门以后剩下的部门」，不能只传要去掉的那个 |
| 只在这一个部门的人 | 先决定他去哪个部门 | 官方文档「创建成员」说，不填部门或填 0 时成员会放在「其他（待设置部门）」下。更新成员时传空数组会怎样，⚠️ 未核实。不要传空数组，明确给一个部门 |
| 部门下有子部门（60006） | 先删子部门，子部门有下级就再往下 | 顺序是「先下级、后自己」，和第 28 章输出树的「先自己、后下级」正好相反 |

人移走以后，这个人在别的部门的身份（比如在部门 3 是负责人）要保留的话，`order` 和 `is_leader_in_dept` 也要按第 18 章练习 1 的做法一起传。练习 1 为了简单只传了 `department`。

## 31.7 改坏一处试试

### 改坏 1：部门 ID 写错

把第 1 步删除那一行的 `id={deptId}` 改成 `id=99`。模拟接口实测：

```
新建了空部门 5
{"errcode":60003,"errmsg":"department not found, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=60003"}
```

全局错误码 60003「部门ID不存在」，和第 30 章 30.8 改坏 4 相同。第 25、26 章读部门时模拟接口用的是 60123（全局错误码「无效的部门id」），两个码说的都是部门不存在。⚠️ 真实服务器的 `department/delete` 返回 60003 还是 60123 未实测。

### 改坏 2：网址里忘了带 id

把删除那一行的 `&id={deptId}` 整个去掉。模拟接口返回 60003（和改坏 1 相同）。

真实服务器用假 token、不带 id 实测，返回的是 40014：

```
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797438881443031223349915], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
```

服务器先检查 access_token，所以不带 id 时真实企业报什么，⚠️ 未实测。

### 改坏 3：同一个部门删两次

在第 1 步删除成功之后，再加两行删一次：

```csharp
var again = await http.GetFromJsonAsync<JsonNode>($"department/delete?access_token={token}&id={deptId}");
Console.WriteLine($"再删一次：{again!.ToJsonString()}");
```

模拟接口实测：

```
新建了空部门 5
{"errcode":0,"errmsg":"deleted"}
再删一次：{"errcode":60003,"errmsg":"department not found, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=60003"}
部门 5 已经不在组织架构里了
```

第二次报「部门不存在」。批量删除的程序中途失败后重新运行时会遇到这种情况，60003 可以当作「已经删过了」。⚠️ 真实服务器未实测。

## 31.8 出错了怎么办

| errcode | 含义（全局错误码） | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40014 | 不合法的 access_token | token 复制错 | 重新调 `gettoken` | ✅ 真实服务器 |
| 41001 | 缺少 access_token | 网址里 `access_token=` 拼错 | 检查网址 | ✅ 真实服务器 |
| 60005 | 部门下存在成员 | 部门里还有人 | 先把人移走（练习 1） | 模拟接口；⚠️ 真实服务器未实测 |
| 60006 | 部门下存在子部门 | 下面还有部门 | 先删下级（练习 2） | 模拟接口；⚠️ 真实服务器未实测 |
| 60007 | 不允许删除根部门 | id 填了 1（根部门） | 根部门不能删 | 模拟接口；⚠️ 真实服务器未实测 |
| 60003 | 部门ID不存在 | id 写错，或已经删过了 | 用第 25 章确认 | 模拟接口；⚠️ 真实服务器未实测 |
| 48002 | API 接口无权限调用 | 用了自建应用的 Secret | 换通讯录同步的 Secret | ⚠️ 未实测 |
| 60020 | 不安全的访问 IP | IP 不在企业可信IP里 | 第 4 章 | ⚠️ 未实测 |

真实服务器的两行是用假 access_token 调 `department/delete` 实测的：

```
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797438880417501750499578], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
{"errcode":41001,"errmsg":"access_token missing, hint: [1797438880158103413644718], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=41001"}
```

用 POST 调这个接口（假 token）也是返回 40014，所以「用错了请求方法会报什么」要真实企业才能看到，⚠️ 未实测。文档写的是 GET，就用 GET。

---

## 🧱 类比

| 企业微信 | SQL Server |
|---|---|
| `department/delete?id=5` | `DELETE FROM Dept WHERE Id = 5` |
| 60005 部门下有成员 | 员工表 `EmpDept.DeptId` 有外键引用这个部门，`DELETE` 报 547 外键冲突 |
| 60006 部门下有子部门 | 自引用外键 `Dept.ParentId` 还有行指向它，同样报 547 |
| 没有级联删除 | 外键是 `ON DELETE NO ACTION`，不是 `CASCADE` |
| 先移人、从下往上删 | 先 `UPDATE EmpDept` 把引用改走，再从叶子节点开始 `DELETE`（或者用递归 CTE 找出整支，按层级倒序删） |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 删除报 60005，可后台看这个部门好像没人 | 有人「兼职」在这个部门，他的主部门在别处，在别的部门下面看得到他 | 用 `user/list_id` 按部门查记录，不要只看主部门（练习 1） |
| 把人移出部门后，他别的部门也没了 | `user/update` 只传了一个新部门，`department` 被整体替换 | 传「原来的部门去掉要删的那个」（31.6） |
| 移人以后他在别的部门不再是负责人 | 只传了 `department`，`is_leader_in_dept` 被重置 | 按第 18 章练习 1 的做法把三个数组一起传 |
| 删一整支部门时报 60006 | 先删了上级 | 从最下层开始删（练习 2） |
| 程序把根部门也删了？ | 不会，企业微信返回 60007 | 但要检查你的程序没有把 1 放进要删的列表 |
| 删除后，第 40 章按路径导入时又把部门建了回来 | Excel 里还有这个部门的路径 | 先改 Excel，再删部门 |

## 🎯 动手练习

### 练习 1：先把成员移走，再删除部门

部门 4（华东区/销售部）里有赵六，直接删会报 60005。写一个程序：

1. 用 `user/list_id` 找出部门 4 里的所有人；
2. 用第 18 章的 `user/update` 把他们移出部门 4：在别的部门也有的人，保留其他部门；只在部门 4 的人，放到根部门；
3. 删除部门 4，再用 `simplelist` 确认。

**验收标准**：

- 输出 `部门 4 里有 1 人：zhaoliu`；
- 赵六改到部门 `[3]`，返回 `updated`；
- 删除返回 `deleted`，最后输出 `现在的部门：1,2,3`；
- 部门 4 里的人数、账号不能写死在程序里。

### 练习 2：删除一整支部门

先用第 29 章建一支空部门：「华南区」下有「广州办事处」「深圳办事处」，「广州办事处」下还有「天河小组」。然后写一个递归函数，从华南区开始，先删完所有下级再删自己。

**验收标准**：

- 4 个部门都返回 `deleted`；
- 天河小组在广州办事处之前删，华南区最后删；
- 中间有一个删不掉时，打印出来并停止，不再删它的上级。

提示：用 `simplelist?id=华南区的ID` 取这一支的部门，建「部门 ID → 上级 ID」字典；递归写法参考第 28 章。

卡住了看文末参考答案。

## 📌 一句话总结

`department/delete` 只能删空部门：先移走成员，再从下往上删；根部门不能删。

## 下一章

部门讲完了。第 32 章开始讲标签：[标签是什么，新建一个标签](ch32-create-tag.md)，以及标签和部门有什么不同。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：`user/list_id` 的每条记录是「一个人在一个部门」。挑出部门 4 的记录得到要移走的人；对每个人，再从全部记录里取出他在其他部门的记录，就是新的 `department`。

```csharp
// Ch31Demo\Program.cs（练习 1 参考答案：先把赵六移出部门 4，再删除部门 4）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 改成员、删部门、读 ID 都用它

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

int deptId = 4;

// ① 用 user/list_id 找出部门 4 里有哪些人（第 13 章），以及每个人还在哪些部门
var users = await http.PostAsJsonAsync($"user/list_id?access_token={token}", new { limit = 10000 });
var usersJson = await users.Content.ReadFromJsonAsync<JsonNode>();
if ((int)usersJson!["errcode"]! != 0) { Console.WriteLine(usersJson.ToJsonString()); return; }
var records = usersJson["dept_user"]!.AsArray()
    .Select(x => (UserId: (string)x!["userid"]!, Dept: (int)x["department"]!)).ToList();
var inDept = records.Where(r => r.Dept == deptId).Select(r => r.UserId).Distinct().ToList();
Console.WriteLine($"部门 {deptId} 里有 {inDept.Count} 人：{string.Join("、", inDept)}");

// ② 逐个移走：department 会被整体替换（第 18 章），所以传「去掉部门 4 以后剩下的部门」
foreach (var userId in inDept)
{
    var rest = records.Where(r => r.UserId == userId && r.Dept != deptId).Select(r => r.Dept).ToList();
    if (rest.Count == 0) rest.Add(1);   // 只在部门 4 的人，放到根部门，不能让他没有部门
    var resp = await http.PostAsJsonAsync($"user/update?access_token={token}", new { userid = userId, department = rest });
    var json = await resp.Content.ReadFromJsonAsync<JsonNode>();
    Console.WriteLine($"{userId} 改到部门 [{string.Join(",", rest)}]：{json!.ToJsonString()}");
    if ((int)json["errcode"]! != 0) return;
}

// ③ 部门空了，再删
var result = await http.GetFromJsonAsync<JsonNode>($"department/delete?access_token={token}&id={deptId}");
Console.WriteLine($"删除部门 {deptId}：{result!.ToJsonString()}");
if ((int)result["errcode"]! != 0) return;

// ④ 确认：simplelist 里没有部门 4
var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={token}");
var ids = list!["department_id"]!.AsArray().Select(d => (int)d!["id"]!);
Console.WriteLine($"现在的部门：{string.Join(",", ids)}");
```

模拟接口实测输出：

```
部门 4 里有 1 人：zhaoliu
zhaoliu 改到部门 [3]：{"errcode":0,"errmsg":"updated"}
删除部门 4：{"errcode":0,"errmsg":"deleted"}
现在的部门：1,2,3
```

赵六原来在部门 3 和 4，移走后只在部门 3。他的主部门原来是 4，模拟接口在主部门被去掉时自动改成剩下的第一个部门；真实企业的主部门会怎样变，⚠️ 未实机验证，需要的话同时传 `main_department`。

### 练习 2 参考答案

思路：`DeleteBranch(id)` 先对每个下级调用自己，全部成功后再删自己。任何一个下级返回失败，就返回 false，上一层也不再删。

```csharp
// Ch31Demo\Program.cs（练习 2 参考答案：从下往上删除一整支空部门）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 建部门、删部门、读 ID 都用它

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ① 准备一支三层的空部门：华南区 → 广州办事处 → 天河小组（第 29 章）。真实企业里删掉这一段，直接填 rootId
async Task<int> Create(string name, int parentId)
{
    var resp = await http.PostAsJsonAsync($"department/create?access_token={token}", new { name, parentid = parentId });
    var json = await resp.Content.ReadFromJsonAsync<JsonNode>();
    return (int)json!["errcode"]! == 0 ? (int)json["id"]! : 0;
}
int rootId = await Create("华南区", 1);
int gz = await Create("广州办事处", rootId);
await Create("天河小组", gz);
await Create("深圳办事处", rootId);

// ② 取这一支的全部部门，建「部门 ID → 上级 ID」
var list = await http.GetFromJsonAsync<JsonNode>($"department/simplelist?access_token={token}&id={rootId}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
var parentOf = list["department_id"]!.AsArray().ToDictionary(d => (int)d!["id"]!, d => (int)d!["parentid"]!);

// ③ 递归：先删完所有下级，再删自己
async Task<bool> DeleteBranch(int id)
{
    foreach (int child in parentOf.Where(p => p.Value == id).Select(p => p.Key))
        if (!await DeleteBranch(child)) return false;    // 下级删不掉，自己也就删不掉，停下
    var result = await http.GetFromJsonAsync<JsonNode>($"department/delete?access_token={token}&id={id}");
    Console.WriteLine($"删除部门 {id}：{result!.ToJsonString()}");
    return (int)result["errcode"]! == 0;
}

bool ok = await DeleteBranch(rootId);
Console.WriteLine(ok ? $"部门 {rootId} 这一支已全部删除" : "中途有部门删不掉，已停止");
```

模拟接口实测输出：

```
删除部门 7：{"errcode":0,"errmsg":"deleted"}
删除部门 6：{"errcode":0,"errmsg":"deleted"}
删除部门 8：{"errcode":0,"errmsg":"deleted"}
删除部门 5：{"errcode":0,"errmsg":"deleted"}
部门 5 这一支已全部删除
```

部门 5 是华南区，6 是广州办事处，7 是天河小组，8 是深圳办事处。7 在 6 之前删，5 最后删。

这个程序只删部门，不移人。如果这一支里有成员，会在那个部门报 60005 并停止。要连人一起处理，先对这一支的每个部门做练习 1 的移人步骤。
