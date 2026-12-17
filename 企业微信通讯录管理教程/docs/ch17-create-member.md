# 第 17 章 新增成员

## 这一章解决什么问题

新员工入职，以前是管理员在企业微信后台一个个点「添加成员」。这一章用 `user/create` 接口，**用程序新增一个成员**，并讲清楚三个最常遇到的问题：哪些字段必须填、账号或手机号重复时怎么报错、部门号写错时会发生什么。

## 开始之前

- 前面几章你已经会了：
  - 第 3 章：开启通讯录同步，权限选「API 编辑通讯录」，取得通讯录同步的 Secret；
  - 第 7 章：用 `PostAsJsonAsync` 发 POST 请求，请求体用匿名对象；
  - 第 13 章：用 `user/list_id` 取全部账号，本章用它确认新增成功；
  - 第 15 章：先用手机号查一下，查不到（46004）再新增，避免重复建人。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：50 分钟。

本章的新概念有两个：**写接口的权限**，**未激活状态**。

> ⚠️ 本章的程序会真的往你的企业里加人。第一次运行建议用一个测试部门、一个不存在的测试手机号，试完在后台把测试成员删掉（第 20 章讲用程序删除）。

---

## 17.1 这个接口是做什么的

**白话定义**：`user/create`（创建成员）把一个人加进企业通讯录：给他一个账号，写上姓名、手机号、部门、职务。加完以后这个人还没有用上企业微信，要他本人登录（激活）才算正式使用。

**用在什么场景**：

| 场景 | 怎么用 |
|---|---|
| 人事系统办完入职，自动在企业微信里建人 | 人事系统里有工号、姓名、手机号、部门，调一次 `user/create` |
| 一次性把一批人加进企业微信 | 逐个调（本章练习 1）。2000 人以内逐个调就够了 |
| 从 Excel 导入 | 第 40 章：读 Excel，账号不存在就调本章的接口 |

**什么时候不该用它**：

| 情况 | 应该用什么 |
|---|---|
| 这个人已经在企业微信里了，只是信息变了 | 第 18 章的 `user/update`。对已有账号调 `user/create` 会报 60102 |
| 一次要导入几千上万人 | 第 43 章的异步导入 `batch/syncuser`，上传一个文件，服务器在后台处理 |
| 想让员工自己扫码加入 | 第 23 章的加入企业二维码，不用你填资料 |

## 17.2 原理：写接口的权限，和新成员的状态

### 只能用通讯录同步的 Secret

官方文档写明：创建成员**只有通讯录同步助手（或第三方通讯录应用）能调用**（[创建成员](https://developer.work.weixin.qq.com/document/path/90195)，内容已转述）。自建应用的 Secret 不行，会报 48002。全局错误码里对 48002 也写着：写通讯录的接口只能用通讯录同步助手的 access_token，而且通讯录同步功能要开启。

第 3 章开启通讯录同步时，权限有「读取通讯录（只读）」和「API 编辑通讯录」两种（3.4 节），**要选编辑**，只读的 Secret 调这个接口也会失败。⚠️ 只读权限时返回的错误码未实测。

这正好和第 14 章反过来：

| 要做的事 | 用哪个 Secret |
|---|---|
| 读成员详情（第 14 章） | 自建应用 |
| 新增、修改、删除成员（第 17–21 章） | 通讯录同步（编辑权限） |
| 读全部账号（第 13 章）、按手机号或邮箱查账号（第 15、16 章） | 通讯录同步 |

2022 年 8 月的「通讯录同步接口调整」只停用了查询接口，**写入接口不受影响**（[通讯录同步接口调整](https://developer.work.weixin.qq.com/document/path/96079)，内容已转述）。

### 新成员是「未激活」

新增成功后，这个人的 `status`（第 14 章）是 **4 未激活**：账号有了，但他本人还没登录过企业微信。他用这个手机号（或邮箱）登录企业微信以后，才变成 1 已激活。

`to_invite` 参数控制要不要**马上发邀请**：

| to_invite | 结果 |
|---|---|
| 不传（默认 true） | 企业微信通过微信服务通知、短信或邮件给他发邀请，每天发一次，最多持续 3 个工作日 |
| false | 不发邀请。以后用第 22 章的 `batch/invite` 再邀请 |

本章的代码写 `to_invite = false`：学习时加的测试成员，不应该给真实手机号发短信。正式使用时按你们的流程决定。⚠️ 邀请的实际发送方式未实机验证。

### 整个流程

```mermaid
graph TB
    A["人事系统：新员工入职"] --> B["第15章：按手机号查账号"]
    B -- 查到了 --> C["已经在企业微信里<br/>改用第18章 update"]
    B -- 46004 查不到 --> D["POST user/create"]
    D --> E{"errcode"}
    E -- 0 created --> F["成员已新增<br/>status = 4 未激活"]
    E -- 60102 / 60104 等 --> G["这个人的数据有问题<br/>记下来，处理下一个"]
    F --> H["第22章：邀请激活"]
```

## 17.3 接口的原始格式

### 请求

```
POST https://qyapi.weixin.qq.com/cgi-bin/user/create?access_token=ACCESS_TOKEN
```

请求体（本章第 1 步用的）：

```json
{
  "userid": "zhouba",
  "name": "周八",
  "mobile": "13900000006",
  "department": [2],
  "position": "销售员",
  "gender": "1",
  "to_invite": false
}
```

![user/create 的请求体：哪些必须写，department 写法决定人放在哪](images/ch17-01-请求体和部门的三种写法.png)

### 必填字段

| 参数 | 必填 | 说明 |
|---|---|---|
| userid | 是 | 账号，企业内唯一。1~64 个字节，只能由数字、字母和 `_` `-` `@` `.` 组成，**第一个字符必须是数字或字母**。检查是否重复时**忽略大小写**：已有 `lisi` 时，`LiSi` 也算重复 |
| name | 是 | 姓名，1~64 个字符 |
| mobile | 二选一 | 手机号，企业内唯一。中国大陆手机号可以不带 `+86`，其他国家或地区必须带国际区号 |
| email | 二选一 | 个人邮箱，企业内唯一，6~64 个字节。**mobile 和 email 不能同时为空** |

### 常用字段

| 参数 | 类型 | 说明 |
|---|---|---|
| department | 数字数组 | 所在部门 ID，最多 100 个。**不写或写 0 时放进「其他（待设置部门）」；写了不存在的部门 ID 时，会在「其他（待设置部门）」下自动新建对应的部门**（17.6 改坏 3） |
| order | 数字数组 | 在每个部门里的排序值，默认 0，数值越大越靠前。个数必须和 `department` 一样 |
| is_leader_in_dept | 数字数组 | 在每个部门是不是负责人，1 是、0 不是。个数必须和 `department` 一样 |
| main_department | 数字 | 主部门的 ID |
| position | 字符串 | 职务，0~128 个字符 |
| gender | 字符串 | 性别，`"1"` 男，`"2"` 女 |
| direct_leader | 字符串数组 | 直属上级的账号，最多 1 个 |
| telephone | 字符串 | 座机 |
| alias | 字符串 | 别名 |
| enable | 数字 | 1 启用，0 禁用（第 19 章） |
| to_invite | 布尔 | 是否马上发邀请，默认 true（17.2） |

完整字段见官方文档 [创建成员](https://developer.work.weixin.qq.com/document/path/90195)。

**权限**：通讯录同步的 Secret，并且是「API 编辑通讯录」权限。

**频率**：官方的频率限制里有一条「每企业每月新增账号数不能超过账号上限数的 3 倍」（[访问频率限制](https://developer.work.weixin.qq.com/document/path/90312)，内容已转述）。测试时反复建、删同一批人，也算在里面。

### 返回

```json
{
  "errcode": 0,
  "errmsg": "created"
}
```

| 字段 | 类型 | 说明 |
|---|---|---|
| errcode | 数字 | 0 表示成功 |
| errmsg | 字符串 | 成功时是 `created`，**不是** `ok` |
| created_department_list | 对象 | 因为写了不存在的部门而自动新建的部门列表，里面的 `department_info` 数组每项有 `name`、`id`。没有自动建部门时，模拟接口不返回这个字段 |

⚠️ 没有自动建部门时，真实服务器是不返回 `created_department_list` 还是返回空列表，未核实。代码里用 `is JsonNode` 判断，两种情况都能处理。

## 17.4 第 1 步：新增一个成员

建一个控制台项目 `Ch17Demo`，`Program.cs` 整个替换成：

```csharp
// Ch17Demo\Program.cs（第 1 步：新增一个成员）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 写通讯录只能用「通讯录同步」的 Secret，并且要开启「API 编辑通讯录」

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 请求体：userid、name 必填；mobile 和 email 至少要有一个；department 一定要写
var body = new
{
    userid = "zhouba",
    name = "周八",
    mobile = "13900000006",
    department = new[] { 2 },     // 销售部。部门 ID 写错不会报错，会新建一个部门（17.6 改坏 3）
    position = "销售员",
    gender = "1",                 // 和 user/get 一样是字符串
    to_invite = false             // 先不发邀请，第 22 章再邀请
};
var resp = await http.PostAsJsonAsync($"user/create?access_token={token}", body);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());

// ③ 成功时 errcode 是 0，errmsg 是 "created"
if ((int)result["errcode"]! == 0)
    Console.WriteLine($"已新增成员 {body.userid}（{body.name}）");
```

### 运行

```
PS D:\wecom-study\Ch17Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
{"errcode":0,"errmsg":"created"}
已新增成员 zhouba（周八）
```

模拟接口收到的请求体：

```
{"userid":"zhouba","name":"\u5468\u516B","mobile":"13900000006","department":[2],"position":"\u9500\u552E\u5458","gender":"1","to_invite":false}
```

⚠️ 真实企业的成功输出未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `var body = new { … }` | 匿名对象。`PostAsJsonAsync` 把属性名转成小驼峰后当作 JSON 字段名（第 7 章），不会加下划线，所以属性名照文档写（小写、带下划线） |
| `department = new[] { 2 }` | 数组字段用 `new[] { … }`，序列化成 `[2]`。只在一个部门也要写成数组 |
| `gender = "1"` | 文档里 gender 是字符串，写成 `gender = 1` 会变成 JSON 数字。⚠️ 真实服务器收到数字 1 会不会报错，未核实，照文档写字符串 |
| `to_invite = false` | C# 的 `false` 序列化成 JSON 的 `false` |
| `"name":"\u5468\u516B"` | `PostAsJsonAsync` 默认把中文转成 `\uXXXX`，服务器解析后就是「周八」，不用处理 |
| `body.userid` | 匿名对象的属性可以直接读，后面打印时不用再写一遍账号 |

## 17.5 第 2 步：新增后确认人在不在

新增返回 `created` 以后，怎样确认人真的进了你写的部门？第 14 章的 `user/get` 要用自建应用的 Secret，这里换个办法：用同一个通讯录同步的 access_token 调第 13 章的 `user/list_id`，找出新账号的记录。同时检查有没有自动新建部门。

`Program.cs` 整个替换成：

```csharp
// Ch17Demo\Program.cs（第 2 步：新增后用 user/list_id 确认人在不在）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

var body = new
{
    userid = "zhouba",
    name = "周八",
    mobile = "13900000006",
    department = new[] { 2 },
    position = "销售员",
    gender = "1",
    to_invite = false
};
var resp = await http.PostAsJsonAsync($"user/create?access_token={token}", body);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }

// ① 返回里有 created_department_list，说明写了不存在的部门，企业微信自动建了部门
if (result["created_department_list"] is JsonNode created)
    Console.WriteLine("注意：自动新建了部门 " + created.ToJsonString());

// ② 用第 13 章的 user/list_id 确认：同一个 Secret 就能调，不需要自建应用
var listResp = await http.PostAsJsonAsync($"user/list_id?access_token={token}", new { limit = 10000 });
var page = await listResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }

var mine = page["dept_user"]!.AsArray().Where(x => (string)x!["userid"]! == body.userid).ToList();
Console.WriteLine($"{body.userid} 在 {mine.Count} 个部门里：" + string.Join("、", mine.Select(x => $"部门 {x!["department"]}")));
```

### 运行结果（模拟接口实测）

```
zhouba 在 1 个部门里：部门 2
```

### 拆解

| 代码 | 作用 |
|---|---|
| `result["created_department_list"] is JsonNode created` | 字段存在（不是 null）时才进入 if，并且顺便把它放进变量 `created` |
| 用 `user/list_id` 确认 | 只要账号和部门号，通讯录同步的 Secret 就够了 |
| `.Where(x => (string)x!["userid"]! == body.userid)` | 从全部「人-部门」记录里挑出新账号的。在几个部门就有几条（第 13 章 13.4） |

## 17.6 改坏一处试试

### 改坏 1：账号和已有成员重复

把 `userid = "zhouba"` 改成 `userid = "lisi"`（示例企业里已有李四）。运行结果（模拟接口实测）：

```
{"errcode":60102,"errmsg":"userid existed, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=60102"}
```

60102 是「UserID 已存在」。写成 `"LiSi"` 也一样，账号重复检查忽略大小写。⚠️ 真实服务器未实测（需要真实企业）。

### 改坏 2：手机号和已有成员重复

账号改回 `zhouba`，把手机号改成张三的 `"13800000001"`。运行结果（模拟接口实测）：

```
{"errcode":60104,"errmsg":"mobile existed, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=60104"}
```

60104 是「手机号码已存在」。全局错误码的建议是换手机号，或者更新已有的那条记录。实际工作中这多半说明**这个人已经在企业微信里了**，只是账号不是你以为的那个：先用第 15 章按手机号查出他的账号，再决定是不是用第 18 章修改。⚠️ 真实服务器未实测。

### 改坏 3：部门 ID 写错

在第 2 步的程序里把 `department = new[] { 2 }` 改成 `new[] { 99 }`（示例企业没有部门 99）。运行结果（模拟接口实测）：

```
注意：自动新建了部门 {"department_info":[{"name":"99","id":99}]}
zhouba 在 1 个部门里：部门 99
```

**没有报错**。按官方文档，填写的部门不存在时，企业微信会在「其他（待设置部门）」下新建对应的部门，并在返回的 `created_department_list` 里告诉你。习惯了 SQL Server 外键约束的人会以为这里报「部门不存在」，实际上它悄悄多了一个部门。所以：

- 部门 ID 要从第 25 章的 `department/simplelist` 取，不要手写；
- 返回里有 `created_department_list` 时，要提示出来（第 2 步的 ①）。

⚠️ 模拟接口里新部门的名称用了部门 ID 的文字「99」。真实服务器新建的部门叫什么名字、「其他（待设置部门）」的部门 ID 是多少，文档没写，未核实。全局错误码里虽然有 60003「部门ID不存在」，但按创建成员的文档，这个接口遇到不存在的部门不报 60003。

## 17.7 出错了怎么办

| errcode | errmsg（开头部分） | 原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 60102 | userid existed | 账号已存在（忽略大小写） | 这个人已在企业微信里，改用第 18 章修改；或者换一个账号 | 模拟接口；真实服务器 ⚠️ 未实测 |
| 60104 | mobile existed | 手机号已被别的成员使用 | 用第 15 章查出是谁，再决定怎么处理 | 模拟接口；真实服务器 ⚠️ 未实测 |
| 60106 | email existed | 邮箱已被别的成员使用 | 用第 16 章查出是谁 | 模拟接口；真实服务器 ⚠️ 未实测 |
| 60129 | | 手机号和邮箱都没写 | 至少写一个 | 模拟接口；真实服务器 ⚠️ 未实测 |
| 60112 | | 姓名为空或超过 64 个字符 | 检查 `name` | 模拟接口；真实服务器 ⚠️ 未实测 |
| 40003 | | 账号格式不对，例如以 `_` 开头、含中文 | 账号只用字母、数字和 `_-@.`，首字符是字母或数字 | 模拟接口；真实服务器 ⚠️ 未实测 |
| 60103 | | 手机号格式不对 | 只用数字、`+`、`-`，32 位以内 | ⚠️ 未实测 |
| 48002 | api forbidden | 用了自建应用的 Secret，或者通讯录同步没开启 | 换成通讯录同步的 Secret，确认已开启 | ⚠️ 未实测 |
| 41001 | access_token missing | 网址里没有 `access_token` | 检查拼写 | ✅ 真实服务器 |
| 40014 | invalid access_token | access_token 不对 | 重新调 `gettoken` | ✅ 真实服务器 |

错误码的数字和含义来自官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)，内容已转述。60129、60112、40003 的 errmsg 原文未核实，模拟接口里的 errmsg 是自己写的，表里不列。真实服务器的 41001、40014 是用 curl 带假 access_token 实测的：

```
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797436503609663787558324], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
```

---

## 🧱 类比

| 企业微信 | SQL Server 里的对应写法 |
|---|---|
| `user/create` | `INSERT INTO Employee (UserId, Name, Mobile, DeptId) VALUES (…)` |
| 60102 账号重复 | 主键冲突（错误 2627） |
| 60104 手机号重复 | `Mobile` 列上唯一索引冲突（错误 2601） |
| 60129 手机和邮箱都为空 | `CHECK (Mobile IS NOT NULL OR Email IS NOT NULL)` 约束 |
| 部门不存在时自动新建部门 | **没有对应**。SQL Server 的外键会直接拒绝插入，企业微信是替你补一条父记录 |
| 新成员是未激活 | 像注册了账号但还没点激活邮件的用户 |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 返回 40033「不合法的请求字符」 | .NET 默认把中文写成 `\uXXXX`（第 8 章），全局错误码说 40033 是请求里含有 `\uxxxx` 格式的字符（⚠️ 本书没有在真实企业实测到） | 发送时传序列化选项，让中文原样发出：`await http.PostAsJsonAsync(url, body, new JsonSerializerOptions(JsonSerializerDefaults.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping })`，文件开头加 `using System.Text.Encodings.Web;` 和 `using System.Text.Json;`（已实测这样发出的是 `{"name":"李四"}`） |
| 后台多了一个莫名其妙的部门 | 新增成员时部门 ID 写错，企业微信自动新建了部门（17.6 改坏 3） | 部门 ID 从接口取；检查返回里的 `created_department_list` |
| 新成员在「其他（待设置部门）」里 | 请求体里没写 `department` | 一定写 `department` |
| 测试成员收到了邀请短信 | `to_invite` 默认是 true | 测试时写 `to_invite = false` |
| 用自建应用的 Secret 新增，报 48002 | 写通讯录只能用通讯录同步的 Secret | 换 Secret；确认通讯录同步是「API 编辑通讯录」权限 |
| 60104，但按手机号能查到的人不是你要加的那个 | 手机号被别的成员占用（可能是员工换了手机号，旧号码还挂在别人名下） | 先用第 15 章查出是谁，人工核对后再改 |
| 代码里判断 `errmsg == "ok"`，新增成功也当失败 | 新增成功的 errmsg 是 `created` | 只判断 `errcode == 0` |

## 🎯 动手练习

### 练习 1：逐个新增 3 个人，有人失败时接着加

新增下面 3 个人，都不发邀请：

| 账号 | 姓名 | 手机号 | 部门 |
|---|---|---|---|
| zhouba | 周八 | 13900000006 | 2 |
| wujiu | 吴九 | 13800000002 | 3 |
| zhengshi | 郑十 | 13900000010 | 4 |

**验收标准**：

- 每人一行，成功写「已新增」，失败写错误码和中文原因；
- 吴九的手机号和李四重复，输出 60104 和「手机号已被别人使用」，程序**接着**新增郑十；
- 最后一行 `共 3 人，成功 2 人，失败 1 人`；
- 遇到 60102、60104、60106、60129 以外的错误（比如 token 错）时直接停。

### 练习 2：新增一个在两个部门的人

新增周八，同时在部门 2 和部门 4，在部门 4 是负责人，主部门是部门 4，职务「华东销售主管」。新增后用 `user/list_id` 列出他的记录。

**验收标准**：

- 新增返回 `{"errcode":0,"errmsg":"created"}`；
- 输出两行：`zhouba 部门 2`、`zhouba 部门 4`。

提示：`department`、`order`、`is_leader_in_dept` 三个数组个数要一样，按位置对应（第 14 章 14.4）。

卡住了看文末参考答案。

## 📌 一句话总结

`user/create` 用通讯录同步 Secret 新增成员；部门 ID 写错不会报错，会自动建部门。

## 下一章

人已经在企业微信里，信息变了怎么改？第 18 章讲 [修改成员](ch18-update-member.md)。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：用一个字典列出「这一个人的数据问题」的错误码，查得到就记下原因接着加，查不到说明是调用本身出错，直接停。

```csharp
// Ch17Demo\Program.cs（练习 1 参考答案：逐个新增 3 个人，有人失败时接着加下一个）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

var people = new[]
{
    (UserId: "zhouba", Name: "周八", Mobile: "13900000006", Dept: 2),
    (UserId: "wujiu", Name: "吴九", Mobile: "13800000002", Dept: 3),    // 手机号和李四重复
    (UserId: "zhengshi", Name: "郑十", Mobile: "13900000010", Dept: 4),
};

// 这几个错误码是这一个人的数据问题，记下来接着加下一个；其他错误（token、权限）直接停
var dataErrors = new Dictionary<int, string>
{
    [60102] = "账号已存在",
    [60104] = "手机号已被别人使用",
    [60106] = "邮箱已被别人使用",
    [60129] = "手机号和邮箱都为空",
};

int ok = 0;
foreach (var p in people)
{
    var resp = await http.PostAsJsonAsync($"user/create?access_token={token}", new
    {
        userid = p.UserId,
        name = p.Name,
        mobile = p.Mobile,
        department = new[] { p.Dept },
        to_invite = false
    });
    var r = await resp.Content.ReadFromJsonAsync<JsonNode>();
    int errcode = (int)r!["errcode"]!;

    if (errcode == 0) { ok++; Console.WriteLine($"{p.UserId}\t{p.Name}\t已新增"); }
    else if (dataErrors.TryGetValue(errcode, out var reason))
        Console.WriteLine($"{p.UserId}\t{p.Name}\t失败：{errcode} {reason}");
    else { Console.WriteLine($"调用出错，程序停止：{r.ToJsonString()}"); return; }
}
Console.WriteLine($"共 {people.Length} 人，成功 {ok} 人，失败 {people.Length - ok} 人");
```

模拟接口实测输出：

```
zhouba	周八	已新增
wujiu	吴九	失败：60104 手机号已被别人使用
zhengshi	郑十	已新增
共 3 人，成功 2 人，失败 1 人
```

### 练习 2 参考答案

思路：三个数组按位置写，`main_department` 直接写部门 ID 4。

```csharp
// Ch17Demo\Program.cs（练习 2 参考答案：新增一个在两个部门的人，并指定主部门和负责人）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// department、order、is_leader_in_dept 三个数组个数必须一样，按位置对应（第 14 章 14.4）
var body = new
{
    userid = "zhouba",
    name = "周八",
    mobile = "13900000006",
    department = new[] { 2, 4 },        // 部门 2「销售部」和部门 4「华东区/销售部」
    order = new[] { 0, 0 },
    is_leader_in_dept = new[] { 0, 1 }, // 在部门 4 是负责人
    main_department = 4,                // 主部门是部门 ID，不是下标
    position = "华东销售主管",
    to_invite = false
};
var resp = await http.PostAsJsonAsync($"user/create?access_token={token}", body);
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

var listResp = await http.PostAsJsonAsync($"user/list_id?access_token={token}", new { limit = 10000 });
var page = await listResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }
foreach (var x in page["dept_user"]!.AsArray().Where(x => (string)x!["userid"]! == body.userid))
    Console.WriteLine($"{x!["userid"]}\t部门 {x["department"]}");
```

模拟接口实测输出：

```
{"errcode":0,"errmsg":"created"}
zhouba	部门 2
zhouba	部门 4
```

`user/list_id` 只能确认部门，确认不了主部门和负责人。要看 `main_department` 和 `is_leader_in_dept`，用自建应用的 Secret 调第 14 章的 `user/get`。
