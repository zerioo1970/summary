# 第 18 章 修改成员

## 这一章解决什么问题

员工升职、换部门、换了座机，你要把企业微信里的信息改过来。这一章用 `user/update` 接口修改一个已有的成员，重点讲清楚三件事：**哪些字段能改、哪些改不了**，不传的字段会怎样，部门为什么一改就「丢」了。

## 开始之前

- 前面几章你已经会了：
  - 第 14 章：用 `user/get` 读一个人的详细信息（本章每一步都用它做「修改前、修改后」的对比）。读详情要用自建应用的 Secret，改成员只能用通讯录同步的 Secret，所以本章的程序开头取两个 access_token：`token` 用来改，`appToken` 用来读；
  - 第 17 章：用 `user/create` 新增成员，知道 `userid`、`department`、`mobile` 这些字段的含义；
  - 第 8 章：用 `JsonObject` 按条件组装请求体（练习 2 用到）。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：50 分钟。

本章的新概念有两个：**部分更新**、**整体替换**。

---

## 18.1 这个接口是做什么的

**白话定义**：`user/update`（更新成员）按 `userid` 找到一个已有的成员，把请求体里写到的字段改成新值。

**用在什么场景**：

| 场景 | 改哪些字段 |
|---|---|
| 员工升职、调岗 | `position`（职务）、`department`（部门） |
| 人事系统里的信息变了，同步到企业微信 | 姓名、座机、地址、直属上级等 |
| 指定或取消部门负责人 | `is_leader_in_dept` |
| 员工离职，先停用账号 | `enable`，第 19 章专门讲 |

**什么时候不该用它**：

| 情况 | 应该用什么 |
|---|---|
| 这个人还不在企业微信里 | 第 17 章的 `user/create`。账号不存在时 `user/update` 返回 60111，不会帮你新建 |
| 要改一个已激活员工的手机号 | 接口改不了，要员工本人在企业微信里改（见 18.3） |
| 一次改几百上千人 | 逐个调也行，2000 人以内来得及；第 43 章的异步增量导入更合适 |
| 只是不想让离职员工再登录 | 用第 19 章的禁用，不用改其他字段 |

## 18.2 接口的原始格式

### 请求

```
POST https://qyapi.weixin.qq.com/cgi-bin/user/update?access_token=ACCESS_TOKEN
```

请求体（JSON），只写你要改的字段：

```json
{
  "userid": "lisi",
  "position": "销售主管"
}
```

常用参数：

| 参数 | 必填 | 说明 |
|---|---|---|
| access_token | 是 | 放在网址里 |
| userid | 是 | 要改的是谁。**只用来找人**，不区分大小写 |
| name | 否 | 姓名，1~64 个字符 |
| alias | 否 | 别名 |
| mobile | 否 | 手机号，企业内唯一。已激活的成员传了也会被忽略（见 18.3） |
| department | 否 | 所在部门 ID 列表，不超过 100 个。**整体替换**（见 18.5） |
| order | 否 | 在每个部门里的排序值，个数必须和 `department` 一样；只在传了 `department` 时有效 |
| is_leader_in_dept | 否 | 在每个部门是不是负责人（0 否 1 是），个数必须和 `department` 一样 |
| main_department | 否 | 主部门 |
| position | 否 | 职务，0~128 个字符 |
| gender | 否 | 性别，1 男 2 女 |
| email | 否 | 邮箱，企业内唯一 |
| telephone | 否 | 座机 |
| address | 否 | 地址 |
| direct_leader | 否 | 直属上级的 userid，最多 1 个 |
| enable | 否 | 1 启用 0 禁用，第 19 章讲 |

还有 `biz_mail`（企业邮箱）、`biz_mail_alias`、`avatar_mediaid`（头像）、`extattr`（扩展属性）、`external_profile`（对外属性）等字段，本章不展开，完整列表见官方文档。

**权限**：只有「通讯录同步」的 Secret 换来的 access_token 能调（第三方通讯录应用也可以，本教程不涉及）。

### 返回

```json
{
  "errcode": 0,
  "errmsg": "updated"
}
```

| 字段 | 说明 |
|---|---|
| errcode | 0 表示成功 |
| errmsg | 成功时是 `updated`，不是 `ok` |

返回里**没有**修改后的成员信息。想确认改成什么样了，要再调一次 `user/get`。

格式依据官方文档 [更新成员](https://developer.work.weixin.qq.com/document/path/90197)（内容已转述）。

## 18.3 哪些字段能改，哪些改不了

这是本章最重要的一张表。依据官方文档 [更新成员](https://developer.work.weixin.qq.com/document/path/90197) 和帮助中心 [如何修改成员账号](https://open.work.weixin.qq.com/help2/pc/14950)，内容已转述。

| 字段 | 能不能用接口改 | 说明 |
|---|---|---|
| name、alias、position、gender、telephone、address | 能 | 直接传新值 |
| department、order、is_leader_in_dept | 能 | 部门是整体替换；三个数组个数要一致（18.5） |
| direct_leader、main_department | 能 | |
| email | 能 | 不能和别人重复 |
| **mobile** | **看成员状态** | 未激活的成员能改；**已激活的成员要本人在企业微信里改，接口传了也会被忽略，而且不报错**（18.6 实测） |
| **userid** | **基本不能** | 请求体里的 `userid` 是查找条件。文档说只有系统自动生成的 userid 允许改一次，新值写在 `new_userid` 字段；管理员手动填的账号不能改。⚠️ `new_userid` 未实测 |
| **biz_mail**（企业邮箱） | **最多改一次** | 创建时是系统默认分配的，只能改一次；创建时自己填了合规的企业邮箱，就不能改。而且企业邮箱和其他字段的修改不是一起成功或一起失败的 |
| biz_mail_alias | 能 | 覆盖式更新，传空数组会清空全部别名 |
| extattr（扩展属性） | 能 | 字段要先在管理后台添加，没添加的属性名会被忽略 |
| enable | 能 | 第 19 章 |

![请求体里有的字段才改，没有的字段保持原样](images/ch18-01-不传的字段不变.png)

## 18.4 第 1 步：只改职务，看看其他字段变没变

把李四的职务从「销售员」改成「销售主管」，改之前、改之后各读一次。

### 建项目

和第 13 章一样建一个控制台项目，名称 `Ch18Demo`：

```
PS D:\wecom-study> dotnet new console -n Ch18Demo
```

⚠️ VS 2026 界面操作未实机验证（沙箱里没有 VS），步骤见第 13 章。

### 代码

```csharp
// Ch18Demo\Program.cs（第 1 步：只改职务，其他字段不动）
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

// ② 修改前先读一次（第 14 章的 user/get），留作对比
var before = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid=lisi");
if ((int)before!["errcode"]! != 0) { Console.WriteLine(before.ToJsonString()); return; }
Console.WriteLine($"修改前：{before["name"]}  职务={before["position"]}  手机={before["mobile"]}  部门={before["department"]!.ToJsonString()}");

// ③ 只传 userid 和要改的字段，没写进请求体的字段企业微信不动
var resp = await http.PostAsJsonAsync($"user/update?access_token={token}", new { userid = "lisi", position = "销售主管" });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

// ④ 再读一次，看哪些变了、哪些没变
var after = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid=lisi");
Console.WriteLine($"修改后：{after!["name"]}  职务={after["position"]}  手机={after["mobile"]}  部门={after["department"]!.ToJsonString()}");
```

### 运行

```
PS D:\wecom-study\Ch18Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
修改前：李四  职务=销售员  手机=13800000002  部门=[2]
{"errcode":0,"errmsg":"updated"}
修改后：李四  职务=销售主管  手机=13800000002  部门=[2]
```

⚠️ 真实企业的成功输出未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `token`、`appToken` | 两个 Secret 各换一个 token。`user/update` 用通讯录同步的 `token`，`user/get` 用自建应用的 `appToken`（第 14 章 14.2）。连模拟接口时两个 Secret 都能用 |
| `new { userid = "lisi", position = "销售主管" }` | 请求体只有两个字段。`userid` 找人，`position` 是要改的值 |
| `before["department"]!.ToJsonString()` | `department` 是 JSON 数组，直接输出成 `[2]` 这样的文本，方便对比 |
| `result!.ToJsonString()` | 成功时是 `{"errcode":0,"errmsg":"updated"}`。注意是 `updated` |
| 第 ④ 步再调一次 `user/get` | `user/update` 不返回修改后的数据，只能再读一次才知道结果 |

从输出看：只有职务变了，姓名、手机、部门都没动。这就是**部分更新**（partial update，只改请求里写到的字段）。

官方文档把除 `userid` 外的字段都标成「非必须」，但没有逐字写「不传的字段保持不变」。上面的结论来自模拟接口实测，⚠️ 真实企业未实机验证。

另外，用 SHOWMOCK=1 看模拟接口收到的请求体是 `{"userid":"lisi","position":"\u9500\u552E\u4E3B\u7BA1"}`。`PostAsJsonAsync` 默认把中文转成 `\uXXXX`，这是合法的 JSON，服务器解出来还是「销售主管」，不用处理。

## 18.5 第 2 步：部门是整体替换

张三现在在部门 1、2，是部门 2 的负责人。假设你想让他「再加一个部门 3」，于是只传了 `[1, 3]`。

`Program.cs` 整个替换成：

```csharp
// Ch18Demo\Program.cs（第 2 步：department 是整体替换）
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

// ② 修改前：张三在部门 1、2，是部门 2 的负责人
var before = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid=zhangsan");
if ((int)before!["errcode"]! != 0) { Console.WriteLine(before.ToJsonString()); return; }
Console.WriteLine($"修改前：部门={before["department"]!.ToJsonString()}  负责人={before["is_leader_in_dept"]!.ToJsonString()}");

// ③ 想「再加一个部门 3」，只传了 [1, 3]
var body = new { userid = "zhangsan", department = new[] { 1, 3 } };
var resp = await http.PostAsJsonAsync($"user/update?access_token={token}", body);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

// ④ 修改后：部门 2 没了，部门 2 负责人的身份也跟着没了
var after = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid=zhangsan");
Console.WriteLine($"修改后：部门={after!["department"]!.ToJsonString()}  负责人={after["is_leader_in_dept"]!.ToJsonString()}");
```

### 运行结果（模拟接口实测）

```
修改前：部门=[1,2]  负责人=[0,1]
{"errcode":0,"errmsg":"updated"}
修改后：部门=[1,3]  负责人=[0,0]
```

部门 2 没了。`department` 不是「往里加」，而是**整体替换**（replace，用你传的列表替换原来的整个列表）。传什么，这个人就只在哪些部门。

![department 是整体替换](images/ch18-02-部门整体替换.png)

还有一个连带后果：`is_leader_in_dept` 从 `[0,1]` 变成了 `[0,0]`，张三不再是部门 2 的负责人（他已经不在部门 2 了）。部门 3 的负责人标记是 0，因为请求里没传 `is_leader_in_dept`。

⚠️ 「整体替换」是模拟接口实测的结果。文档写的是「成员所属部门 id 列表」，没有用「替换」这个词，真实企业未实机验证。不过按列表语义，传整个列表、得到整个列表，是最自然的理解。

### 想追加部门，正确的做法

```mermaid
graph TB
    A["user/get 读出<br/>department、order、is_leader_in_dept"] --> B{"新部门已经在<br/>department 里？"}
    B -- 是 --> C[不用改]
    B -- 否 --> D["三个数组末尾<br/>各加一项"]
    D --> E["三个数组一起<br/>传给 user/update"]
    E --> F["user/get 再读一次核对"]
```

三个数组按位置一一对应：`department[i]` 是部门，`order[i]` 是它在这个部门的排序，`is_leader_in_dept[i]` 是它在这个部门是不是负责人。只加 `department` 不加另外两个，个数就对不上了。这就是本章练习 1。

## 18.6 第 3 步：已激活成员的手机号改不了

模拟数据里李四未激活（`status` 是 4），张三已激活（`status` 是 1）。给两个人各换一个新手机号，然后再读一次。

`Program.cs` 整个替换成：

```csharp
// Ch18Demo\Program.cs（第 3 步：已激活成员的手机号改不了）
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

// ② 两个人各换一个新手机号：李四未激活，张三已激活
var changes = new Dictionary<string, string>
{
    ["lisi"] = "13900000002",
    ["zhangsan"] = "13900000001",
};

foreach (var (userId, newMobile) in changes)
{
    var before = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
    if ((int)before!["errcode"]! != 0) { Console.WriteLine(before.ToJsonString()); continue; }

    var resp = await http.PostAsJsonAsync($"user/update?access_token={token}", new { userid = userId, mobile = newMobile });
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();

    // ③ 返回 updated 不代表手机号真的改了，要再读一次核对
    var after = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
    string afterMobile = (string)after!["mobile"]!;
    Console.WriteLine($"{before["name"]}（status={before["status"]}）：{before["mobile"]} → 要改成 {newMobile}，接口返回 {result!["errmsg"]}，实际是 {afterMobile}"
        + (afterMobile == newMobile ? "" : "  ← 没改成"));
}
```

### 运行结果（模拟接口实测）

```
李四（status=4）：13800000002 → 要改成 13900000002，接口返回 updated，实际是 13900000002
张三（status=1）：13800000001 → 要改成 13900000001，接口返回 updated，实际是 13800000001  ← 没改成
```

两次调用都返回 `updated`，但张三的手机号没变。官方文档的说法是：成员已激活企业微信时，手机号要成员自己改，这个参数被忽略，但不会报错。

这件事很容易踩坑：程序看到 `errcode` 是 0 就以为改好了。**改手机号以后要再读一次核对**，没改成的列出来，通知员工本人在企业微信里修改。

注意：核对要读出 `mobile`，这是敏感字段。你的自建应用如果是 2022 年 6 月 20 日以后创建的，`user/get` 读不到手机号（第 14 章 14.2），这个程序就没法核对，每个人都会显示「没改成」。这种情况下只能先查成员的 `status`（第 14 章），已激活（1）的人提前通知本人自己改。

⚠️ 模拟接口按官方文档的这句话实现，真实企业的表现未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `new Dictionary<string, string> { ["lisi"] = "…" }` | 账号 → 新手机号。用字典是为了一个循环里对比两个人 |
| `foreach (var (userId, newMobile) in changes)` | 解构字典的每一项，直接拿到键和值 |
| `afterMobile == newMobile` | 不看 `errmsg`，看实际读出来的值，才知道到底改没改 |

## 18.7 改坏一处试试

### 改坏 1：is_leader_in_dept 个数和 department 对不上

在第 2 步的请求体里加一个只有 1 项的 `is_leader_in_dept`：

```csharp
var body = new { userid = "zhangsan", department = new[] { 1, 3 }, is_leader_in_dept = new[] { 0 } };
```

运行结果（模拟接口实测）：

```
修改前：部门=[1,2]  负责人=[0,1]
{"errcode":60132,"errmsg":"is_leader_in_dept size not match department, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=60132"}
```

60132 在官方全局错误码里的含义是「is_leader_in_dept 和 department 的元素个数不一致」。`errmsg` 的英文是模拟接口写的，真实服务器的措辞以实际返回为准。

`order` 个数不一致时返回哪个错误码，文档没有写，⚠️ 未核实。总之三个数组要一样长。

### 改坏 2：手机号和别人重复

把第 1 步的请求体改成给李四一个王五正在用的手机号：

```csharp
var resp = await http.PostAsJsonAsync($"user/update?access_token={token}", new { userid = "lisi", mobile = "13800000003" });
```

运行结果（模拟接口实测）：

```
修改前：李四  职务=销售员  手机=13800000002  部门=[2]
{"errcode":60104,"errmsg":"mobile existed, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=60104"}
```

60104 是「手机号码已存在」。同一个企业里两个人不能用同一个手机号。常见原因是人事系统里有人填错，或者离职员工的账号没删、新员工用了他的旧号码。

### 改坏 3：userid 拼错

把第 1 步请求体里的 `"lisi"` 写成 `"lisl"`（读的那一行不改）：

```csharp
var resp = await http.PostAsJsonAsync($"user/update?access_token={token}", new { userid = "lisl", position = "销售主管" });
```

运行结果（模拟接口实测）：

```
修改前：李四  职务=销售员  手机=13800000002  部门=[2]
{"errcode":60111,"errmsg":"userid not found, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=60111"}
```

60111 是「UserID 不存在」。`user/update` 只改已有的人，找不到就报错，不会顺手新建一个。

## 18.8 出错了怎么办

| errcode | 含义 | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40014 | 不合法的 access_token | token 复制错、拼接错 | 重新调 `gettoken` | ✅ 真实服务器 |
| 41001 | 缺少 access_token | 网址里 `access_token=` 拼错 | 检查网址 | ✅ 真实服务器 |
| 60111 | UserID 不存在 | 账号拼错，或这个人已被删除 | 先用 `user/get` 确认账号 | 模拟接口；⚠️ 真实服务器未实测 |
| 60104 | 手机号码已存在 | 新手机号被别人占用 | 用第 15 章的 `user/getuserid` 查是谁在用 | 模拟接口；⚠️ 真实服务器未实测 |
| 60106 | 邮箱已存在 | 新邮箱被别人占用 | 用第 16 章查是谁在用 | 模拟接口；⚠️ 真实服务器未实测 |
| 60132 | is_leader_in_dept 和 department 个数不一致 | 改部门时只改了 department | 三个数组一起改（练习 1） | 模拟接口；⚠️ 真实服务器未实测 |
| 60110 | 用户所属部门数量超过限制 | department 超过 100 个 | 减少部门数 | ⚠️ 未实测 |
| 60003（模拟接口用的码） | 部门ID不存在 | department 里写了不存在的部门 | 用第 25 章核对部门 ID | ⚠️ 未实测。全局错误码里 60003「部门ID不存在」和 60123「无效的部门id」说明都是部门不在通讯录中，更新成员的文档没写返回哪一个，也没写会不会像第 17 章那样自动新建部门；真实错误码未核实 |
| 48002 | api forbidden | 用了自建应用的 Secret | 换通讯录同步的 Secret | ⚠️ 未实测 |
| 60020 | 不安全的访问 IP | 公网 IP 不在企业可信IP里 | 第 4 章 | ⚠️ 未实测 |

真实服务器的两行是用假 access_token 调 `user/update` 实测的：

```
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797436388396420266361594], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
```

错误码的含义依据官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)（内容已转述）。

**特别提醒**：`errcode` 是 0 不等于每个字段都改成了。已激活成员的手机号就是例子。重要的字段改完再读一次核对。

---

## 🧱 类比

`user/update` 就是一条 `UPDATE` 语句：

| 企业微信 | SQL |
|---|---|
| `{"userid":"lisi","position":"销售主管"}` | `UPDATE Employee SET Position = N'销售主管' WHERE UserId = 'lisi'` |
| 不传的字段不变 | `SET` 里没写的列不动 |
| `userid` 不存在返回 60111 | `UPDATE` 影响 0 行。区别是企业微信会明确报错，SQL Server 不会 |
| `department` 整体替换 | 不像改一列，更像对关联表 `EmployeeDept` 先 `DELETE WHERE UserId = 'zhangsan'`，再把新列表逐行 `INSERT` |
| 已激活成员的手机号被忽略 | 像一个 `INSTEAD OF UPDATE` 触发器悄悄丢掉了这一列的修改，返回仍然是成功 |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 给员工加了个部门，他原来的部门没了 | `department` 是整体替换（18.5） | 先读出原来的列表，追加后整个传回去（练习 1） |
| 部门负责人身份丢了 | 改 `department` 时没传 `is_leader_in_dept`，新列表里的负责人标记都是 0 | 三个数组一起传 |
| 返回 `updated`，手机号却没变 | 成员已激活，手机号要本人改，接口忽略这个参数（18.6） | 改完读一次核对，没改成的通知员工本人 |
| 想把账号 `zhangsan` 改成工号 `E0001`，做不到 | `userid` 是查找条件；手动填的账号不能改 | 一开始就用不会变的工号做账号。⚠️ 系统生成的账号用 `new_userid` 改一次，未实测 |
| 把人事系统里的空值同步过去，企业微信里的数据被清空 | 请求体里传了 `""`。传空字符串是什么效果文档没写，模拟接口会清空 | 值为空的字段不放进请求体（练习 2） |

## 🎯 动手练习

### 练习 1：把张三加进部门 3，原来的都保留

在第 2 步的基础上改：张三加入部门 3，原来的部门 1、2 和「部门 2 负责人」的身份都保留。

**验收标准**：

- 修改后输出 `部门=[1,2,3]  负责人=[0,1,0]`；
- 程序里没有写死 `[1, 2, 3]`，而是读出原来的列表再追加；
- 张三已经在部门 3 时，程序提示「不用改」，不调 `user/update`。

提示：`user["department"]!.AsArray().Select(x => (int)x!).ToList()` 可以把 JSON 数组变成 `List<int>`。`order` 的值可能很大，用 `long`。

### 练习 2：只把有值的字段放进请求体

人事系统导出的一行数据里，有的列是空的，表示「这一项不改」。写一个程序：变量 `newName`、`newPosition`、`newTelephone` 里，只有不为空的才放进请求体。

**验收标准**：

- `newName = ""`、`newPosition = "销售主管"`、`newTelephone = ""` 时，程序输出 `请求体里的字段：userid, position`；
- 修改后李四的姓名还是「李四」，职务是「销售主管」。

卡住了看文末参考答案。

## 📌 一句话总结

`user/update` 只改传了的字段；部门是整体替换，已激活成员的手机号改不了。

## 下一章

员工离职了，先不删，而是让他登录不了。第 19 章讲 `user/update` 的 `enable` 字段：禁用和启用成员。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：`department`、`order`、`is_leader_in_dept` 三个数组一一对应。先用 `user/get` 读出来，三个数组末尾各加一项，再一起传回去。

```csharp
// Ch18Demo\Program.cs（练习 1：把张三加进部门 3，原来的部门和负责人身份都保留）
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

// ② 先读出现在的三个数组，它们一一对应：第 i 个部门、它的排序值、是不是负责人
var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid=zhangsan");
if ((int)user!["errcode"]! != 0) { Console.WriteLine(user.ToJsonString()); return; }
var departments = user["department"]!.AsArray().Select(x => (int)x!).ToList();
var orders = user["order"]!.AsArray().Select(x => (long)x!).ToList();
var leaders = user["is_leader_in_dept"]!.AsArray().Select(x => (int)x!).ToList();
Console.WriteLine($"修改前：部门=[{string.Join(",", departments)}]  负责人=[{string.Join(",", leaders)}]");

// ③ 三个数组各加一项，保持个数相同
int newDept = 3;
if (departments.Contains(newDept)) { Console.WriteLine($"已经在部门 {newDept} 里了，不用改"); return; }
departments.Add(newDept);
orders.Add(0);
leaders.Add(0);

// ④ 完整的列表一起传回去
var body = new { userid = "zhangsan", department = departments, order = orders, is_leader_in_dept = leaders };
var resp = await http.PostAsJsonAsync($"user/update?access_token={token}", body);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

var after = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid=zhangsan");
Console.WriteLine($"修改后：部门={after!["department"]!.ToJsonString()}  负责人={after["is_leader_in_dept"]!.ToJsonString()}");
```

模拟接口实测输出：

```
修改前：部门=[1,2]  负责人=[0,1]
{"errcode":0,"errmsg":"updated"}
修改后：部门=[1,2,3]  负责人=[0,1,0]
```

`new { …, department = departments, … }` 里直接放 `List<int>`，序列化出来就是 JSON 数组，不用转成数组。

### 练习 2 参考答案

思路：匿名对象的字段是固定的，做不到「有值才加」，所以换成 `JsonObject`（第 8 章），用 `if` 决定加不加。

```csharp
// Ch18Demo\Program.cs（练习 2：只把有值的字段放进请求体）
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

// ② 假设这是从人事系统读出来的一行：空字符串表示「这一项不改」
string userId = "lisi";
string newName = "";
string newPosition = "销售主管";
string newTelephone = "";

// ③ 用 JsonObject 按条件加字段（第 8 章）。不传才是「不改」，传 "" 的效果文档没写，不冒这个险
var body = new JsonObject { ["userid"] = userId };
if (newName != "") body["name"] = newName;
if (newPosition != "") body["position"] = newPosition;
if (newTelephone != "") body["telephone"] = newTelephone;
Console.WriteLine($"请求体里的字段：{string.Join(", ", body.Select(p => p.Key))}");

var resp = await http.PostAsJsonAsync($"user/update?access_token={token}", body);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

var after = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
Console.WriteLine($"修改后：{after!["name"]}  职务={after["position"]}  座机=\"{after["telephone"]}\"");
```

模拟接口实测输出：

```
请求体里的字段：userid, position
{"errcode":0,"errmsg":"updated"}
修改后：李四  职务=销售主管  座机=""
```

模拟接口收到的请求体是 `{"userid":"lisi","position":"\u9500\u552E\u4E3B\u7BA1"}`，只有两个字段。`body.Select(p => p.Key)` 能用，是因为 `JsonObject` 本身就是「字段名 → 值」的集合。
