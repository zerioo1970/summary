# 第 19 章 禁用和启用成员

## 这一章解决什么问题

员工离职了，你想让他马上登录不了企业微信，但又不想立刻删掉他，因为交接还没做完、以后可能还要查他的记录。这时用**禁用**（disable）。这一章讲怎样用接口禁用、重新启用一个成员，禁用以后这个人处于什么状态，以及禁用和删除到底差在哪。

## 开始之前

- 前面几章你已经会了：
  - 第 14 章：用 `user/get` 读成员信息，其中 `status` 字段表示激活状态。读详情用自建应用的 Secret，所以本章程序和第 18 章一样取两个 access_token：`token` 用来改，`appToken` 用来读；
  - 第 18 章：用 `user/update` 修改成员，只传要改的字段。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：50 分钟。

本章的新概念有两个：**enable 和 status 的区别**、**禁用和删除的区别**。

禁用没有单独的接口，就是第 18 章的 `user/update` 只传一个 `enable` 字段。所以本章的代码很短，篇幅主要花在「禁用以后会怎样」上。

---

## 19.1 禁用是什么

**白话定义**：禁用就是把成员的账号「冻结」。人还在通讯录里，资料还在，但他登录不了这家企业的企业微信。管理员随时可以再启用。

**用在什么场景**：

| 场景 | 为什么用禁用 |
|---|---|
| 员工离职当天 | 立刻让他登录不了，但资料和记录先留着，交接完再决定删不删 |
| 员工长期休假、停薪留职 | 暂时不让用，回来后启用，账号、部门都不用重建 |
| 账号疑似被盗用、有违规操作 | 先冻结，查清楚后再处理 |
| 和人事系统同步：表格里没有的人 | 第 41 章用的就是本章的禁用，不直接删，防止表格漏人造成误删 |

**什么时候不该用它**：

| 情况 | 应该用什么 |
|---|---|
| 账号是建错的、测试账号 | 直接删除（第 20、21 章），留着没有意义 |
| 要把可使用人数的名额腾出来给新员工 | 帮助中心写明删除会释放名额，禁用会不会释放没有写（⚠️ 未核实）。要腾名额，用删除 |
| 只是不想让某人看到某些应用 | 调整应用的可见范围，不用禁用整个账号 |
| 要禁用的是企业的创建人 | 做不到，创建人不能被禁用（见 19.4） |

## 19.2 接口的原始格式

### 请求

和第 18 章一样，是 `user/update`：

```
POST https://qyapi.weixin.qq.com/cgi-bin/user/update?access_token=ACCESS_TOKEN
```

```json
{
  "userid": "zhangsan",
  "enable": 0
}
```

| 参数 | 必填 | 说明 |
|---|---|---|
| access_token | 是 | 放在网址里 |
| userid | 是 | 要禁用或启用的成员 |
| enable | 否 | **1 表示启用，0 表示禁用**。是数字，不是 true/false |

**权限**：只有「通讯录同步」的 Secret 换来的 access_token 能调。

### 返回

```json
{
  "errcode": 0,
  "errmsg": "updated"
}
```

### 怎样知道一个人有没有被禁用

`user/get` 的返回里**没有 `enable` 字段**。要看 `status`（激活状态）：

| status | 含义 |
|---|---|
| 1 | 已激活：激活了企业微信，或者关注了微信插件 |
| 2 | **已禁用** |
| 4 | 未激活：既没激活企业微信，也没关注微信插件 |
| 5 | 退出企业：员工自己退出的 |

也就是说，写的时候用 `enable`，读的时候看 `status`。两个字段名字不一样、取值也不一样，这是本章第一个新概念。

格式依据官方文档 [更新成员](https://developer.work.weixin.qq.com/document/path/90197) 和 [读取成员](https://developer.work.weixin.qq.com/document/path/90196)，内容已转述。

![禁用和启用：只改 enable，user/get 里看 status](images/ch19-01-禁用前后的状态.png)

## 19.3 第 1 步：禁用张三

张三是已激活的成员（`status` 是 1）。禁用前读一次，禁用，再读一次。

### 建项目

```
PS D:\wecom-study> dotnet new console -n Ch19Demo
```

⚠️ VS 2026 界面操作未实机验证，步骤见第 13 章。

### 代码

```csharp
// Ch19Demo\Program.cs（第 1 步：禁用一个成员）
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

string userId = "zhangsan";

// ② 禁用前读一次状态
var before = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
if ((int)before!["errcode"]! != 0) { Console.WriteLine(before.ToJsonString()); return; }
Console.WriteLine($"禁用前：{before["name"]}  status={before["status"]}（{StatusText((int)before["status"]!)}）");

// ③ 禁用就是 user/update 只传一个 enable = 0
var resp = await http.PostAsJsonAsync($"user/update?access_token={token}", new { userid = userId, enable = 0 });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
if ((int)result["errcode"]! != 0) return;

// ④ user/get 不返回 enable，要看 status
var after = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
Console.WriteLine($"禁用后：{after!["name"]}  status={after["status"]}（{StatusText((int)after["status"]!)}）  部门={after["department"]!.ToJsonString()}  手机={after["mobile"]}");

// status 的含义见官方文档「读取成员」
static string StatusText(int status) => status switch
{
    1 => "已激活",
    2 => "已禁用",
    4 => "未激活",
    5 => "退出企业",
    _ => "未知",
};
```

### 运行

```
PS D:\wecom-study\Ch19Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
禁用前：张三  status=1（已激活）
{"errcode":0,"errmsg":"updated"}
禁用后：张三  status=2（已禁用）  部门=[1,2]  手机=13800000001
```

⚠️ 真实企业的成功输出未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `new { userid = userId, enable = 0 }` | 请求体只有两个字段。没传的字段（姓名、部门、手机）都不动（第 18 章） |
| `status={after["status"]}` | 禁用后 `status` 从 1 变成 2 |
| `部门=[1,2]  手机=13800000001` | 禁用后部门、手机号都还在。禁用不会把人从部门里移走 |
| `static string StatusText(int status) => status switch { … }` | 顶级语句里可以写静态局部函数。`switch` 表达式把数字翻译成中文，相当于 SQL 的 `CASE WHEN` |

## 19.4 禁用以后，这个人处于什么状态

这一节回答「禁用的功能到底是什么」。依据企业微信帮助中心 [如何删除和禁用成员](https://open.work.weixin.qq.com/help2/pc/17403)、[通讯录人数和可使用人数上限](https://open.work.weixin.qq.com/help2/pc/14936)（内容已转述）。帮助中心没有说到的，标「⚠️ 未核实」，不要当成结论。

### 官方写明的

| 方面 | 禁用后的表现 |
|---|---|
| 登录 | **登录不了**被禁用的这家企业。选择这家企业登录或进入时，提示「你的账号已被禁用，请联系该公司的管理员」 |
| 资料 | 成员信息和日志**仍然保留** |
| 同事给他发消息 | 单聊或在群里 @ 他时，提示「对方账号暂不可用，无法接收消息」。帮助中心说从 5.0.9 版开始，聊天时能看到对方是否可收发消息 |
| 恢复 | 管理员在后台【通讯录 → 组织架构 → 搜索到成员 → 成员详情 → 启用】解除禁用，接口传 `enable = 1` 也可以 |
| 谁不能被禁用 | 企业的**创建人**。在后台操作会提示「禁用失败」 |
| 操作记录 | 后台或接口禁用成员，都会记在【管理后台 → 安全与管理 → 管理工具 → 使用分析 → 管理端操作日志】里 |
| 后台的限制 | 后台通讯录不支持批量禁用；手机端不支持禁用（只能删除）。要批量禁用，就用接口逐个调，本章练习 2 |
| 接口读到的状态 | `user/get` 的 `status` 是 2（官方文档「读取成员」） |

### 官方没写清的

| 问题 | 现状 |
|---|---|
| 禁用的人还占不占「可使用人数」名额 | ⚠️ 未核实。帮助中心只写了「成员在通讯录被删除后，会释放可使用人数名额」，没提禁用 |
| 禁用的人算不算「通讯录人数」 | ⚠️ 未核实。帮助中心说通讯录人数按通讯录里的成员数量计算；禁用的人还在通讯录里，按字面理解应该算在内，但没有明说 |
| 同事在通讯录里看到他是什么样子（灰色？隐藏？） | ⚠️ 未核实，帮助中心没有说明 |
| 他的企业邮箱、他添加的客户、他在全员群里的位置 | ⚠️ 未核实。帮助中心对这几项只说明了**删除**以后的处理（见 19.6 的对比表） |
| 他的手机号能不能给新员工用 | ⚠️ 未实机验证。账号还在，文档要求手机号企业内唯一，按道理仍被占用（第 18 章的 60104） |
| `user/list_id` 还能不能读到他 | 模拟接口能读到；⚠️ 真实企业未实机验证 |
| 未激活的人被禁用再启用，status 回到 4 还是 1 | 模拟接口回到 4（练习 1）；⚠️ 真实企业未实机验证 |

### 后台的禁用入口

管理员也可以不写程序，在后台操作：【管理后台 → 通讯录 → 组织架构 → 搜索成员、部门、标签】搜到这个人，点【成员详情 → 禁用】。⚠️ 未实机验证（沙箱里进不了管理后台），菜单路径按帮助中心的说明。

## 19.5 第 2 步：重新启用

模拟接口每次启动都是初始数据，张三一开始是已激活的。所以这一步在同一个程序里先禁用、再启用，看 `status` 怎样变化。

`Program.cs` 整个替换成：

```csharp
// Ch19Demo\Program.cs（第 2 步：禁用以后重新启用）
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

string userId = "zhangsan";
await ShowStatus("一开始");

// ② 先禁用（模拟接口每次启动都是初始数据，所以在同一个程序里先禁用再启用）
foreach (int enable in new[] { 0, 1 })
{
    var resp = await http.PostAsJsonAsync($"user/update?access_token={token}", new { userid = userId, enable });
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
    await ShowStatus(enable == 0 ? "enable=0 以后" : "enable=1 以后");
}

// 读一次 user/get，输出 status
async Task ShowStatus(string title)
{
    var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
    if ((int)u!["errcode"]! != 0) { Console.WriteLine(u.ToJsonString()); return; }
    Console.WriteLine($"{title}：{u["name"]}  status={u["status"]}");
}
```

### 运行结果（模拟接口实测）

```
一开始：张三  status=1
enable=0 以后：张三  status=2
enable=1 以后：张三  status=1
```

启用后回到 1。在真实企业里，你只需要调一次 `enable = 1`，不用先禁用。

### 拆解

| 代码 | 作用 |
|---|---|
| `foreach (int enable in new[] { 0, 1 })` | 依次传 0 和 1，同一段代码做禁用和启用 |
| `new { userid = userId, enable }` | 匿名对象的简写：属性名就用变量名 `enable`，等于 `enable = enable` |
| `async Task ShowStatus(string title)` | 局部函数，可以直接用外面的 `http`、`appToken`、`userId`。三次读状态共用它 |

启用以后，这个人的部门、职务、手机号都还是禁用前的样子（第 1 步已经看到，禁用不动其他字段）。这是禁用和删除最大的不同：删除以后再加回来，等于一个新人。

## 19.6 禁用和删除对比

![禁用像「停薪留职」，删除像「注销档案」](images/ch19-02-禁用和删除.png)

| 方面 | 禁用（本章） | 删除（第 20、21 章） | 依据 |
|---|---|---|---|
| 接口 | `user/update`，`enable = 0` | `user/delete`、`user/batchdelete` | 官方文档 |
| 能不能登录 | 不能，提示账号已被禁用 | 不能，账号不存在 | 帮助中心 |
| 成员信息和日志 | 保留 | 清除，**不可恢复**；消息记录完全清除 | 帮助中心 |
| 能不能恢复 | 能，`enable = 1` | 不能。重新邀请加入等于新成员，看不到原来的记录（参加了「数据保障计划」的企业另说） | 帮助中心 |
| `user/get` | 能读到，`status` 是 2 | 返回 60111 | 官方文档、模拟接口实测 |
| 企业邮箱 | ⚠️ 未核实 | 一起删除；帮助中心说会进邮箱回收站，30 天内可重新分配给成员 | 官方文档「删除成员」、帮助中心 |
| 他添加的客户和客户群 | ⚠️ 未核实 | 留在企业里，管理员可以用「离职继承」分配给别人 | 帮助中心 |
| 全员群 | ⚠️ 未核实 | 自动退出 | 帮助中心 |
| 可使用人数名额 | ⚠️ 未核实 | 释放 | 帮助中心 |
| 打卡、审批记录 | 随成员信息和日志保留（帮助中心未逐项说明） | 打卡日报/月报保留 90 天，人事助手保留 2 年，审批和汇报记录不删就一直保存 | 帮助中心 |
| 创建人 | 不能被禁用 | 不能被删除（接口返回 301005） | 帮助中心、全局错误码 |
| 后台批量操作 | 不支持批量禁用 | — | 帮助中心 |

一句话：**禁用可逆，删除不可逆**。拿不准的时候先禁用。

## 19.7 离职员工的常见做法

下面是一种常见的安排，不是官方规定。观察期多长、交接哪些东西，按你们公司的制度定。

```mermaid
graph TB
    A[员工办离职] --> B["离职当天<br/>enable = 0 禁用"]
    B --> C["交接：客户、文件、<br/>群聊、审批中的单据"]
    C --> D{"观察期内<br/>需要恢复吗？"}
    D -- 需要 --> E["enable = 1 启用<br/>资料原样回来"]
    D -- 不需要 --> F["删除账号<br/>第 20 章"]
    F --> G[释放可使用人数名额]
```

| 阶段 | 做什么 | 注意 |
|---|---|---|
| 离职当天 | 禁用 | 马上切断登录；资料还在，出了问题还能查 |
| 交接期 | 交接客户、文件、群主身份等 | 客户的「离职继承」帮助中心是针对**已删除**的成员写的，禁用状态下能不能用 ⚠️ 未核实。离职继承属于「客户联系」的接口，要用另一个 Secret，本教程不涉及 |
| 观察期结束 | 删除 | 删除前确认交接完了，删了就恢复不了（第 20 章会在删除前让你输入 y 确认） |
| 名额紧张时 | 不要只禁用不删 | 帮助中心只写了删除会释放名额 |

第 41 章会把这件事自动化：以人事表格为准，表格里没有的人自动禁用。

## 19.8 改坏一处试试

### 改坏 1：字段名拼错

把第 1 步的 `enable` 写成 `enabled`：

```csharp
var resp = await http.PostAsJsonAsync($"user/update?access_token={token}", new { userid = userId, enabled = 0 });
```

运行结果（模拟接口实测）：

```
禁用前：张三  status=1（已激活）
{"errcode":0,"errmsg":"updated"}
禁用后：张三  status=1（已激活）  部门=[1,2]  手机=13800000001
```

返回的是成功，人却没被禁用。模拟接口不认识 `enabled`，直接忽略了。这就是为什么改完要再读一次 `status` 核对，不能只看 `errcode`。⚠️ 真实服务器遇到不认识的字段是否也是忽略，未实机验证；文档只写了扩展属性里未知的属性会被忽略。

顺便说一个容易误会的地方：如果你写成大写的 `Enable = 0`，**照样能禁用**。`PostAsJsonAsync` 默认按网页的习惯把属性名转成小驼峰（camelCase，首字母小写），`Enable` 发出去就是 `enable`（用 SHOWMOCK=1 实测，模拟接口收到的是 `{"userid":"zhangsan","enable":0}`）。拼错字母就救不回来了。

### 改坏 2：想从 user/get 里读 enable

在第 1 步的第 ④ 步后面加一行：

```csharp
Console.WriteLine($"enable={(int)after!["enable"]!}");
```

运行结果（模拟接口实测）：

```
禁用前：张三  status=1（已激活）
{"errcode":0,"errmsg":"updated"}
禁用后：张三  status=2（已禁用）  部门=[1,2]  手机=13800000001
Unhandled exception. System.NullReferenceException: Object reference not set to an instance of an object.
   at System.Text.Json.Nodes.JsonNode.op_Explicit(JsonNode value)
   ……（后面几行堆栈省略）
```

`user/get` 的返回里没有 `enable`，`after["enable"]` 是 `null`，强制转成 `int` 就抛异常。末尾的 `!` 只是告诉编译器「别警告」，挡不住运行时的 `null`。读状态要用 `status`。

## 19.9 出错了怎么办

| errcode | 含义 | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40014 | 不合法的 access_token | token 复制错 | 重新调 `gettoken` | ✅ 真实服务器 |
| 41001 | 缺少 access_token | 网址里 `access_token=` 拼错 | 检查网址 | ✅ 真实服务器 |
| 60111 | UserID 不存在 | 账号拼错，或已经被删除 | 用 `user/get` 确认账号 | 模拟接口（练习 2）；⚠️ 真实服务器未实测 |
| 不确定 | 禁用创建人失败 | 创建人不能被禁用 | 不要禁用创建人 | ⚠️ 未实测；接口返回哪个错误码文档没写，未核实 |
| 48002 | api forbidden | 用了自建应用的 Secret | 换通讯录同步的 Secret | ⚠️ 未实测 |
| 60020 | 不安全的访问 IP | 公网 IP 不在企业可信IP里 | 第 4 章 | ⚠️ 未实测 |

真实服务器的两行是用假 access_token 调 `user/update` 实测的（返回见第 18 章 18.8）。

另外两种「不报错但没生效」的情况，比报错更要当心：字段名拼错（19.8 改坏 1），以及禁用一个已经禁用的人（模拟接口照样返回 `updated`，`status` 还是 2）。

被禁用的员工自己登录时，客户端提示「你的账号已被禁用，请联系该公司的管理员」。全局错误码里还有一个 896056「成员被禁用」，说明是成员的企业微信账号被管理员禁用、需要联系管理员恢复，出现在一些以成员身份调用的接口里，和本章的管理接口无关（内容已转述自 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)）。

---

## 🧱 类比

禁用就是 SQL 里的**软删除**（soft delete）：

| 企业微信 | 人事数据库的常见做法 |
|---|---|
| `enable = 0` 禁用 | `UPDATE Employee SET IsActive = 0 WHERE UserId = 'zhangsan'`，记录还在，登录时检查 `IsActive` |
| `enable = 1` 启用 | `UPDATE Employee SET IsActive = 1 …`，一切原样恢复 |
| 删除（第 20 章） | `DELETE FROM Employee WHERE …`，而且没有备份可还原 |
| 写 `enable`、读 `status` | 像写入时用 `IsActive` 位字段，读取时却从一个视图里拿 `StatusCode`，视图把「是否启用」和「是否激活」合并成了一个数字 |

日常生活里，禁用像「门禁卡挂失冻结」，卡还在系统里，解冻就能用；删除像「注销这张卡」，要用只能重新办一张新卡。

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 程序报告禁用成功，员工照样能登录 | 字段名拼错（如 `enabled`），请求里根本没有 `enable`（19.8 改坏 1） | 改完读一次 `status`，等于 2 才算成功 |
| 读 `enable` 抛 `NullReferenceException` | `user/get` 不返回 `enable`（19.8 改坏 2） | 看 `status`：2 是已禁用 |
| 禁用了一批离职员工，新员工还是加不进来 | 禁用会不会释放可使用人数名额，帮助中心没写 | 确认不再需要的账号要删除 |
| 禁用后想把他的手机号给新员工，提示手机号已存在 | 被禁用的人还在通讯录里，手机号仍归他（⚠️ 未实机验证） | 先删除旧账号，或先把旧账号的手机号改掉（旧账号未激活时才改得了，第 18 章） |
| 想在后台一次禁用一批人，找不到按钮 | 帮助中心写明后台不支持批量禁用 | 用接口逐个禁用（练习 2） |
| 禁用创建人失败 | 创建人不能被禁用 | 先在后台转移创建人身份，⚠️ 转移操作未实机验证 |

## 🎯 动手练习

### 练习 1：未激活的人禁用再启用

把第 2 步的 `userId` 换成未激活的李四（`status` 是 4），先禁用再启用。

**验收标准**：

- 输出三行：一开始、`enable=0` 以后、`enable=1` 以后的 `status`；
- 你能说出启用以后 `status` 是几，以及这个结果是模拟接口的还是真实企业的。

### 练习 2：一次禁用几个人

写一个程序，禁用 `lisi`、`nobody`、`zhaoliu` 三个账号（`nobody` 是故意写错的）。

**验收标准**：

- 每个账号输出一行结果，`nobody` 失败不影响后面的 `zhaoliu`；
- 最后输出 `共 3 人，成功 2 人，失败 1 人`，并列出失败的账号。

卡住了看文末参考答案。

## 📌 一句话总结

`enable = 0` 禁用、`enable = 1` 启用，读 `status` 核对；禁用可逆，删除不可逆。

## 下一章

交接完了，确定不再需要这个账号，就可以删除。第 20 章讲 `user/delete`，以及删除前怎样让操作的人输入 y 确认。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：和第 2 步一样，只把 `userId` 换成 `lisi`。

```csharp
// Ch19Demo\Program.cs（练习 1：未激活的成员禁用再启用，status 会回到几？）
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

string userId = "lisi";   // 李四还没激活企业微信
await ShowStatus("一开始");

foreach (int enable in new[] { 0, 1 })
{
    var resp = await http.PostAsJsonAsync($"user/update?access_token={token}", new { userid = userId, enable });
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
    await ShowStatus(enable == 0 ? "enable=0 以后" : "enable=1 以后");
}

async Task ShowStatus(string title)
{
    var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={userId}");
    if ((int)u!["errcode"]! != 0) { Console.WriteLine(u.ToJsonString()); return; }
    Console.WriteLine($"{title}：{u["name"]}  status={u["status"]}");
}
```

模拟接口实测输出：

```
一开始：李四  status=4
enable=0 以后：李四  status=2
enable=1 以后：李四  status=4
```

启用后回到 4（未激活），不是 1。这是模拟接口的实现：它记住了禁用前的状态。道理上也说得通，因为李四从来没激活过企业微信，启用不会替他激活。⚠️ 真实企业里启用后是不是 4，未实机验证。

### 练习 2 参考答案

思路：没有「批量禁用」接口，就用 `foreach` 逐个调 `user/update`。每次检查 `errcode`，失败的记下来，不中断循环。

```csharp
// Ch19Demo\Program.cs（练习 2：一次禁用几个人，某个人失败不影响其他人）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 要禁用的人（nobody 是故意写错的账号）
string[] userIds = { "lisi", "nobody", "zhaoliu" };
var failed = new List<string>();

// ③ 没有「批量禁用」接口，只能逐个调 user/update
foreach (var userId in userIds)
{
    var resp = await http.PostAsJsonAsync($"user/update?access_token={token}", new { userid = userId, enable = 0 });
    var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
    int errcode = (int)result!["errcode"]!;
    if (errcode == 0)
    {
        Console.WriteLine($"{userId}：已禁用");
    }
    else
    {
        Console.WriteLine($"{userId}：失败，errcode={errcode}");
        failed.Add(userId);
    }
}

Console.WriteLine($"共 {userIds.Length} 人，成功 {userIds.Length - failed.Count} 人，失败 {failed.Count} 人");
if (failed.Count > 0)
    Console.WriteLine($"失败的账号：{string.Join(", ", failed)}");
```

模拟接口实测输出：

```
lisi：已禁用
nobody：失败，errcode=60111
zhaoliu：已禁用
共 3 人，成功 2 人，失败 1 人
失败的账号：nobody
```

人数多时，逐个调用要注意第 12 章讲的频率限制。2000 人以内一次跑完一般没问题，⚠️ 真实企业的频率表现未实机验证。
