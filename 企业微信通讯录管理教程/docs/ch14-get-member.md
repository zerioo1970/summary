# 第 14 章 读取一个成员的详细信息

## 这一章解决什么问题

第 13 章拿到了全部账号，但只有账号，没有姓名、职务、手机号。这一章用 `user/get` 接口，按账号读出一个人的详细信息，并讲清楚两件容易让人困惑的事：**为什么换了个 Secret 就读不到了**，以及**为什么手机号、邮箱有时是空的**。

## 开始之前

- 前面几章你已经会了：
  - 第 5 章：调 `gettoken` 拿 access_token；
  - 第 6 章：用 `GetFromJsonAsync` 发 GET 请求，用 `JsonNode` 按字段名取值；
  - 第 9 章：判断 `errcode` 是不是 0；
  - 第 13 章：用 `user/list_id` 取回全部账号并去重。本章练习 1 会接着用它。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：60 分钟。

本章的新概念有两个：**敏感字段**，**应用的可见范围**。

---

## 14.1 这个接口是做什么的

**白话定义**：`user/get`（读取成员）按账号（userid）返回一个人的姓名、部门、职务、手机号、激活状态等信息。一次只读一个人。

**用在什么场景**：

| 场景 | 怎么用 |
|---|---|
| 程序里只知道账号，要显示姓名 | 读一次，取 `name` |
| 导出全公司的姓名、职务、状态 | 先用第 13 章拿全部账号，再逐个读（本章练习 1） |
| 找出还没激活企业微信的人，提醒他们 | 逐个读，挑出 `status` 是 4 的（本章练习 2） |
| 修改一个人之前，先看看他现在是什么样 | 读一次，确认后再用第 18 章的 `user/update` 改 |

**什么时候不该用它**：

| 情况 | 应该用什么 |
|---|---|
| 只想知道企业里有哪些账号 | 第 13 章的 `user/list_id`，一次取完，不用逐个读 |
| 手上只有手机号或邮箱，没有账号 | 先用第 15、16 章查出账号，再读 |
| 想要部门**名称** | `user/get` 只给部门 ID，名称要用第 26 章的 `department/get` 查 |
| 想知道某一天有多少人用过企业微信（活跃） | 第 24 章的 `user/get_active_stat` 直接给数字（这个接口已不在现行官方文档里，见第 24 章开头）。注意「活跃」不是「激活」，数激活人数仍要逐个读 `status`（本章练习 2） |

## 14.2 原理：用哪个 Secret 读，结果不一样

前面几章一直用「通讯录同步」的 Secret。读取成员这个接口，情况变了。企业微信在 2022 年做了两次调整：

| 时间 | 调整内容 | 影响谁 |
|---|---|---|
| 2022 年 6 月 20 日 | 新创建的自建应用调 `user/get` 时，**不再返回**头像、性别、手机、邮箱、企业邮箱、员工个人二维码、地址 | 这个日期以后创建的**自建应用**。通讯录同步不受这一条影响 |
| 2022 年 8 月 15 日起（8 月 22 日全量） | 「通讯录同步」的 Secret **停用一批查询接口**，其中就有读取成员 | 通讯录同步里**新加的可信 IP**（过去 90 天没用过的 IP）。以前就在用的 IP 暂时不受影响 |

来源：[读取成员](https://developer.work.weixin.qq.com/document/path/90196)、[通讯录同步接口调整](https://developer.work.weixin.qq.com/document/path/96079)，内容已转述。

把两条合起来看：

![同一个 user/get，用不同的 Secret 读，结果不一样](images/ch14-01-哪个Secret能读到什么.png)

官方给的方向很明确：通讯录同步只用来**往企业微信里写**（新增、修改、删除，第 17–21 章），**读详情交给自建应用**（Self-built App，企业自己在后台建的应用，每个应用有自己的 Secret）。

你按第 4 章配置的可信 IP 基本都是「新加的」，所以本章的代码用**自建应用的 Secret**：

```mermaid
graph TB
    A["要调 user/get"] --> B{"通讯录同步的可信IP<br/>是2022-08-15前就在用的？"}
    B -- 是 --> C["可以用通讯录同步的Secret<br/>全部字段都返回"]
    B -- 否 --> D["改用自建应用的Secret"]
    D --> E{"自建应用是<br/>2022-06-20前创建的？"}
    E -- 是 --> F["全部字段都返回"]
    E -- 否 --> G["手机、邮箱、性别等<br/>读不到"]
```

### 取得自建应用的 Secret

在企业微信管理后台：

1. 「应用管理」→「应用」→「自建」，点进一个已有的自建应用，或者点「创建应用」新建一个。
2. 应用详情页里有 `AgentId` 和 `Secret`，点 Secret 旁边的「查看」，Secret 会发到管理员的企业微信里。
3. 同一页的「可见范围」设成需要读取的部门。**应用只能读到可见范围里的人**，设成根部门（公司名）就是全公司。
4. 同一页往下找「企业可信IP」，把电脑的公网 IP 加进去（做法和第 4 章一样，只是这里是应用自己的设置）。

⚠️ 以上后台操作未实机验证（沙箱里没有企业微信后台），菜单名称以实际界面为准。

代码里只换 Secret，取 access_token 的写法和以前一模一样。

### 敏感字段读不到怎么办

如果你的自建应用是 2022 年 6 月 20 日以后创建的，服务端接口**没有办法**拿到手机号和邮箱。官方的说法是：要员工本人在应用的网页里通过 OAuth2（网页授权，员工点「同意」后应用才能拿到）授权，才能取得这些字段（[获取成员ID列表 · 适配建议](https://developer.work.weixin.qq.com/document/path/96067)，内容已转述）。这超出了本教程的范围。

本教程后面需要手机号的地方，都是**手机号本来就在你手上**（比如人事系统里），用它去查账号（第 15 章）或写进企业微信（第 17、18 章），这些都不受影响。

## 14.3 接口的原始格式

### 请求

```
GET https://qyapi.weixin.qq.com/cgi-bin/user/get?access_token=ACCESS_TOKEN&userid=USERID
```

| 参数 | 位置 | 必填 | 说明 |
|---|---|---|---|
| access_token | 网址 | 是 | 调用凭证。用哪个 Secret 换，见 14.2 |
| userid | 网址 | 是 | 要读的成员账号。**不区分大小写**，长度 1~64 个字节 |

**权限**：应用要对这个成员有查看权限，也就是这个人在应用的可见范围里。

### 返回

```json
{
  "errcode": 0,
  "errmsg": "ok",
  "userid": "zhangsan",
  "name": "张三",
  "department": [1, 2],
  "order": [0, 0],
  "position": "销售经理",
  "mobile": "13800000001",
  "gender": "1",
  "email": "zhangsan@example.com",
  "biz_mail": "",
  "is_leader_in_dept": [0, 1],
  "direct_leader": [],
  "avatar": "",
  "telephone": "",
  "alias": "",
  "address": "",
  "main_department": 2,
  "status": 1,
  "extattr": { "attrs": [] },
  "external_position": "",
  "qr_code": ""
}
```

这是示例企业里张三的数据，字段和官方文档的返回示例一致（省略了 `thumb_avatar`、`open_userid`、`external_profile`）。

### 常用字段

| 字段 | 类型 | 说明 |
|---|---|---|
| userid | 字符串 | 账号，企业内唯一，不区分大小写 |
| name | 字符串 | 姓名 |
| department | 数字数组 | 所在部门的 ID。**只有 ID，没有名称**；只返回应用能看到的部门 |
| order | 数字数组 | 在每个部门里的排序值，数值越大越靠前，和 `department` 按位置对应 |
| main_department | 数字 | 主部门的 ID。只有应用能看到主部门时才返回 |
| position | 字符串 | 职务 |
| mobile | 字符串 | 手机号。敏感字段 |
| gender | **字符串** | 性别：`"0"` 未定义，`"1"` 男，`"2"` 女。读不到时返回 `"0"`。注意是字符串，不是数字 |
| email | 字符串 | 个人邮箱。敏感字段 |
| biz_mail | 字符串 | 企业邮箱（企业开通了企业微信邮箱才有）。敏感字段 |
| is_leader_in_dept | 数字数组 | 在每个部门是不是负责人，1 是、0 不是，和 `department` 按位置对应 |
| direct_leader | 字符串数组 | 直属上级的账号，最多 1 个；没设置时是空数组 |
| status | 数字 | 激活状态，见下表 |
| telephone | 字符串 | 座机 |
| alias | 字符串 | 别名 |
| avatar、thumb_avatar | 字符串 | 头像、头像缩略图的网址。敏感字段 |
| address | 字符串 | 地址。敏感字段 |
| qr_code | 字符串 | 员工个人二维码的网址。敏感字段 |
| extattr | 对象 | 扩展属性（后台自定义的字段），本教程不用 |

「敏感字段」指 14.2 里说的、新建自建应用读不到的那几个字段。完整字段说明见官方文档 [读取成员](https://developer.work.weixin.qq.com/document/path/90196)。

### status 的取值

| status | 含义 | 说明 |
|---|---|---|
| 1 | 已激活 | 已经登录过企业微信（或关注过微信插件），正常使用中 |
| 2 | 已禁用 | 管理员禁用了这个人，他登录不了。第 19 章讲怎样禁用和启用 |
| 4 | 未激活 | 账号建好了，但本人还没登录过企业微信。第 17 章新建的人就是这个状态，第 22 章讲怎样邀请 |
| 5 | 退出企业 | 本人主动退出了企业 |

没有 3。文档只列了这 4 个值，程序遇到别的值时最好原样打印出来，不要猜。

## 14.4 原理：几个数组按位置对应

`department`、`order`、`is_leader_in_dept` 三个数组**长度一样**，第 i 个元素说的是同一个部门：

![department、order、is_leader_in_dept 按位置一一对应](images/ch14-02-三个数组按位置对应.png)

所以「张三是不是部门 2 的负责人」，要先在 `department` 里找到 2 的位置（第 1 个），再看 `is_leader_in_dept` 的第 1 个。这和 SQL 里把一行拆成几列存不一样，更像几个平行的 `List`，读的时候要用同一个下标。

`main_department` 不一样，它直接就是部门 ID，不是下标。

## 14.5 第 1 步：读一个人，先看原始 JSON

### 建项目

和第 13 章一样建一个控制台项目，名称填 `Ch14Demo`。也可以用命令行：

```
PS D:\wecom-study> dotnet new console -n Ch14Demo
```

### 代码

`Program.cs` 整个替换成下面的代码，换成你的企业 ID 和**自建应用的 Secret**：

```csharp
// Ch14Demo\Program.cs（第 1 步：读一个人，先看原始 JSON）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 读取成员要用哪个 Secret，见 14.2

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② user/get 是 GET 请求，要读的账号放在网址里
string userId = "zhangsan";
var user = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={token}&userid={userId}");

// ③ 先原样打印。第一次调一个接口，看原始 JSON 最直观
Console.WriteLine(user!.ToJsonString());
```

### 运行

```
PS D:\wecom-study\Ch14Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
{"errcode":0,"errmsg":"ok","userid":"zhangsan","name":"\u5F20\u4E09","department":[1,2],"order":[0,0],"position":"\u9500\u552E\u7ECF\u7406","mobile":"13800000001","gender":"1","email":"zhangsan@example.com","biz_mail":"","is_leader_in_dept":[0,1],"direct_leader":[],"avatar":"","thumb_avatar":"","telephone":"","alias":"","address":"","open_userid":"","main_department":2,"status":1,"extattr":{"attrs":[]},"external_position":"","qr_code":""}
```

⚠️ 真实企业的成功输出未实机验证，字段的值以你企业的数据为准。

### 拆解

| 代码 | 作用 |
|---|---|
| `$"user/get?access_token={token}&userid={userId}"` | GET 请求，两个参数都在网址里。账号只能由字母、数字和 `_-@.` 组成，直接拼进网址就行 |
| `user!.ToJsonString()` | 原样打印返回的 JSON |
| `"\u5F20\u4E09"` | 这是「张三」。`ToJsonString()` 默认把中文转成 `\uXXXX` 形式，仍然是合法的 JSON，按字段名取出来就是正常的中文（第 2 步） |

## 14.6 第 2 步：按字段名取出常用字段

`Program.cs` 整个替换成：

```csharp
// Ch14Demo\Program.cs（第 2 步：按字段名取出常用字段）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 读取成员要用哪个 Secret，见 14.2

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

string userId = "zhangsan";
var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={token}&userid={userId}");
if ((int)u!["errcode"]! != 0) { Console.WriteLine(u.ToJsonString()); return; }

// ① 普通字符串字段。敏感字段可能整个不返回，(string?) 取到 null，所以用 ?? 给个说明
Console.WriteLine($"账号：{u["userid"]}");
Console.WriteLine($"姓名：{u["name"]}");
Console.WriteLine($"职务：{u["position"]}");
Console.WriteLine($"手机：{(string?)u["mobile"] ?? "（没有返回这个字段）"}");
Console.WriteLine($"邮箱：{(string?)u["email"] ?? "（没有返回这个字段）"}");

// ② gender 是字符串 "0"/"1"/"2"，不是数字
string gender = (string?)u["gender"] ?? "0";
Console.WriteLine($"性别：{gender switch { "1" => "男", "2" => "女", _ => "未定义或读不到" }}");

// ③ status 是数字，只有 1 才是正在正常使用企业微信的人
int status = (int)u["status"]!;
string statusText = status switch
{
    1 => "已激活",
    2 => "已禁用",
    4 => "未激活",
    5 => "退出企业",
    _ => "文档里没有的值"
};
Console.WriteLine($"状态：{status} {statusText}");

// ④ department 和 is_leader_in_dept 是两个数组，按位置一一对应
var depts = u["department"]!.AsArray();
var leaders = u["is_leader_in_dept"]!.AsArray();
for (int i = 0; i < depts.Count; i++)
{
    string leader = (int)leaders[i]! == 1 ? "，是这个部门的负责人" : "";
    Console.WriteLine($"所在部门：{depts[i]}{leader}");
}
Console.WriteLine($"主部门：{u["main_department"]}");

// ⑤ direct_leader 是账号数组，最多 1 个；没有上级时是空数组
var bosses = u["direct_leader"]!.AsArray();
Console.WriteLine($"直属上级：{(bosses.Count == 0 ? "（未设置）" : bosses[0])}");
```

### 运行结果（模拟接口实测）

```
账号：zhangsan
姓名：张三
职务：销售经理
手机：13800000001
邮箱：zhangsan@example.com
性别：男
状态：1 已激活
所在部门：1
所在部门：2，是这个部门的负责人
主部门：2
直属上级：（未设置）
```

### 用新建的自建应用读，会怎样

模拟接口可以模拟「2022 年 6 月 20 日以后创建的自建应用」：不返回手机、邮箱等字段，性别返回 `"0"`。同一个程序，输出变成（模拟接口实测）：

```
账号：zhangsan
姓名：张三
职务：销售经理
手机：（没有返回这个字段）
邮箱：（没有返回这个字段）
性别：未定义或读不到
状态：1 已激活
所在部门：1
所在部门：2，是这个部门的负责人
主部门：2
直属上级：（未设置）
```

这时第 1 步的原始 JSON 里，`mobile`、`email`、`biz_mail`、`avatar`、`thumb_avatar`、`address`、`qr_code` 都没有了。

⚠️ 文档的说法是「不再返回」这些字段。真实服务器是整个不返回这个字段，还是返回空字符串 `""`，未核实。第 2 步的写法两种情况都能处理：不返回时显示「没有返回这个字段」，返回空字符串时显示为空。

### 拆解

| 代码 | 作用 |
|---|---|
| `(string?)u["mobile"] ?? "…"` | 字段不存在时 `u["mobile"]` 是 `null`，`(string?)` 转出来也是 `null`，`??` 换成说明文字。如果写成 `(string)u["mobile"]!`，不会报错，但会打印一个空，你分不清是没手机号还是没返回 |
| `gender switch { "1" => … }` | `gender` 是 JSON 字符串 `"1"`，所以和字符串比较。写成 `(int)u["gender"]` 会抛异常（14.7 改坏 2） |
| `(int)u["status"]!` | `status` 是 JSON 数字，可以直接转 `int` |
| `depts[i]` 和 `leaders[i]` | 同一个下标取两个数组，就是 14.4 说的「按位置对应」 |
| `bosses.Count == 0` | 没有直属上级时 `direct_leader` 是空数组 `[]`，不是 `null` |

## 14.7 改坏一处试试

### 改坏 1：账号写错

把 `string userId = "zhangsan";` 改成 `"zhangsan1"`。运行结果（模拟接口实测）：

```
{"errcode":60111,"errmsg":"userid not found, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=60111"}
```

60111 表示账号不存在。官方全局错误码里写了几种原因：账号写错、成员已经退出或被删除、**成员不在应用的可见范围里**。最后一种最容易被忽略：人明明在后台能看到，程序却说不存在，先去检查自建应用的可见范围。

⚠️ 真实服务器的 60111 未实测（需要真实企业）。账号大小写不同不会报错，文档写明 userid 不区分大小写。

### 改坏 2：把 gender 当成数字

把取性别的两行改成：

```csharp
int gender = (int)u["gender"]!;
Console.WriteLine($"性别：{gender switch { 1 => "男", 2 => "女", _ => "未定义或读不到" }}");
```

编译能通过，运行到这一行抛异常（模拟接口实测）：

```
账号：zhangsan
姓名：张三
职务：销售经理
手机：13800000001
邮箱：zhangsan@example.com
Unhandled exception. System.InvalidOperationException: An element of type 'String' cannot be converted to a 'System.Int32'.
```

JSON 里 `"gender":"1"` 带引号，是字符串。`JsonNode` 不会帮你把字符串转成数字。同一个返回里，`status` 是数字、`gender` 是字符串，取之前看一眼第 1 步的原始 JSON。

### 改坏 3：access_token 拼错

把网址里的 `access_token=` 写成 `acess_token=`。真实服务器的返回（用 curl 实测）：

```
{"errcode":41001,"errmsg":"access_token missing, hint: [1797436500448152053877430], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=41001","department":[],"order":[],"is_leader_in_dept":[],"direct_leader":[]}
```

和第 13 章一样，出错的返回里**还带着几个空数组**。如果不判断 `errcode`，程序会照样往下走，把这个人当成「不在任何部门」。

### 改坏 4：换成通讯录同步的 Secret

把第 1 步的 Secret 换成通讯录同步的：

```csharp
string secret = "通讯录同步的Secret";     // 改坏：换成了通讯录同步的 Secret
```

模拟接口默认不区分两种 Secret，这样改照样能读到张三。打开模拟接口区分 Secret 的开关（[第 4A 章](ch04A-app-secret.md) 4A.8，模拟接口假定 IP 都是新 IP）再运行（模拟接口实测）：

```
{"errcode":48009,"errmsg":"api forbidden, mock: contact sync secret cannot read details from new ip, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=48009"}
```

errmsg 是模拟接口自拟的。真实服务器上：官方《通讯录同步接口调整》（[96079](https://developer.work.weixin.qq.com/document/path/96079)，内容已转述）写明，通讯录同步 Secret 从新 IP（过去 90 天没用过的 IP）调用时停用读取成员；历史 IP 暂时不受影响，仍能读到。新 IP 上返回什么 ⚠️ 未实测，按全局错误码应是 48009（14.8 表格下面的说明）。

## 14.8 出错了怎么办

| errcode | errmsg（开头部分） | 原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40013 | invalid corpid | 企业 ID 填错 | 到后台「我的企业」复制企业 ID | ✅ 真实服务器 |
| 41001 | access_token missing | 网址里没有 `access_token`（常见原因是拼错） | 检查 `?access_token=` 的拼写 | ✅ 真实服务器 |
| 40014 | invalid access_token | access_token 不对 | 重新调 `gettoken` | ✅ 真实服务器 |
| 60111 | userid not found | 账号不存在、已退出或被删除，或者不在应用的可见范围里 | 核对账号；检查自建应用的可见范围 | 模拟接口；真实服务器 ⚠️ 未实测 |
| 41009 | missing userid | 网址里没有 `userid` 参数 | 检查 `&userid=` | 模拟接口；真实服务器 ⚠️ 未实测 |
| 60020 | not allow to access from your ip | 电脑的公网 IP 不在自建应用的企业可信IP里 | 在自建应用详情页添加可信 IP | ⚠️ 未实测 |
| 48009 | ⚠️ 未核实 | 用通讯录同步的 Secret，从新加的可信 IP 调用 | 改用自建应用的 Secret（14.2） | 模拟接口（14.7 改坏 4）；真实服务器 ⚠️ 未实测，错误码来自官方全局错误码 |

最后一行：「读取成员」文档写的是这个接口对新 IP「停用」，没有写返回哪个错误码。官方全局错误码里 48009 的说明是「API 接口无权限调用，为保障企业数据安全，不再允许通讯录同步助手从新增 IP 读取通讯录详情」，说的就是这种情况，所以表里按 48009 写（第 26、27 章的错误码表也是这样写的）。真实服务器返回的 errmsg 原文未实测。

真实服务器的报错是用假企业 ID、假 access_token 用 curl 实测的；带 ⚠️ 的需要真实企业才能触发。

---

## 🧱 类比

`user/get` 相当于按主键查一行：

| 企业微信 | SQL Server 里的对应写法 |
|---|---|
| `user/get?userid=zhangsan` | `SELECT * FROM Employee WHERE UserId = 'zhangsan'` |
| 60111 账号不存在 | 查询返回 0 行 |
| 不同 Secret 读到的字段不同 | 不同数据库账号被授予了不同的列权限（`GRANT SELECT (Name, Dept) ON Employee TO app_user`），没权限的列读不到 |
| 可见范围 | 一个只能看到部分部门数据的视图（行级权限） |

区别是 SQL Server 对没权限的列会直接报错，企业微信是**悄悄不返回**，程序不加判断就以为这个人没有手机号。

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 用通讯录同步的 Secret 读成员，在新电脑上不行了 | 2022 年 8 月以后，通讯录同步对新加的可信 IP 停用了读取成员 | 改用自建应用的 Secret（14.2） |
| 姓名有，手机号、邮箱是空的，性别全是「未定义」 | 自建应用是 2022 年 6 月 20 日以后创建的，服务端读不到敏感字段 | 服务端没有绕过的办法；需要手机号时用人事系统里的数据 |
| 后台能看到这个人，程序报 60111 | 这个人不在自建应用的可见范围里 | 应用的可见范围设成需要的部门 |
| `(int)u["gender"]` 抛 `InvalidOperationException` | `gender` 是字符串 `"1"`，不是数字 | 按字符串比较（14.7 改坏 2） |
| 输出里只有部门 1、2，不知道是什么部门 | `user/get` 只给部门 ID | 用第 26 章的 `department/get` 查名称，第 27 章把两者组合起来 |

## 🎯 动手练习

### 练习 1：逐个读出全部成员

用第 13 章的 `user/list_id` 取全部账号，再逐个调 `user/get`，每人输出一行：`账号 姓名 职务 状态`，最后输出成功和失败的人数。读某个人失败时不要停，记下来接着读下一个。

**验收标准**：

- 每个成功读到的人一行，用 Tab 分隔；
- 最后一行是 `共 N 人，读取成功 X 人，失败 Y 人`，N 等于第 13 章「去重后共 N 人」；
- 有人读取失败时，列出失败的账号和 errcode。

提示：`user/list_id` 只能用通讯录同步的 Secret，`user/get` 用自建应用的 Secret，所以程序里要取两个 access_token。频率不用担心：官方的基础频率是每个企业调同一个接口每分钟 1 万次（[访问频率限制](https://developer.work.weixin.qq.com/document/path/90312)，内容已转述），2000 人逐个读一遍是 2000 次。万一遇到 45009，按第 12 章处理。

### 练习 2：按激活状态统计人数

在练习 1 的基础上，统计每种状态各有多少人，并列出所有未激活（status = 4）的人，格式是 `账号（姓名）`。

**验收标准**：

- 每种出现过的状态一行，例如 `已激活：4 人`；
- 各状态人数加起来等于总人数；
- 最后一行列出未激活的人。

卡住了看文末参考答案。

## 📌 一句话总结

`user/get` 按账号读详情；新 IP 要用自建应用的 Secret，新应用读不到手机邮箱。

## 下一章

手上只有手机号，不知道账号，怎么办？第 15 章讲 [用手机号查账号](ch15-userid-by-mobile.md)。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：两个 Secret 各换一个 access_token；先用通讯录同步的 token 取全部账号并去重，再用自建应用的 token 逐个读。失败的放进一个列表，最后统一输出。

```csharp
// Ch14Demo\Program.cs（练习 1 参考答案：逐个读出全部成员的姓名、职务、状态）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";    // user/list_id 只能用它（第 13 章）
string appSecret = "自建应用的Secret";       // user/get 用它（14.2）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 两个 Secret 各换一个 access_token
var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// ② 第 13 章：取全部账号并去重
var resp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }
if (((string?)page["next_cursor"] ?? "") != "")
    Console.WriteLine("注意：还有记录没有取到，本程序只适用于记录不超过 10000 条的企业");
var userIds = page["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct().ToList();

// ③ 逐个读详情。读某个人失败时记下来，接着读下一个
var failed = new List<string>();
foreach (var id in userIds)
{
    var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={id}");
    if ((int)u!["errcode"]! != 0)
    {
        failed.Add($"{id}：{u["errcode"]} {u["errmsg"]}");
        continue;
    }
    Console.WriteLine($"{u["userid"]}\t{u["name"]}\t{u["position"]}\t状态 {u["status"]}");
}

Console.WriteLine($"共 {userIds.Count} 人，读取成功 {userIds.Count - failed.Count} 人，失败 {failed.Count} 人");
foreach (var f in failed)
    Console.WriteLine("失败：" + f);
```

模拟接口实测输出：

```
zhangsan	张三	销售经理	状态 1
lisi	李四	销售员	状态 4
wangwu	王五	区域经理	状态 1
zhaoliu	赵六	销售员	状态 1
sunqi	孙七	行政专员	状态 1
共 5 人，读取成功 5 人，失败 0 人
```

让模拟接口在读王五时返回 60111（模拟王五不在可见范围里），输出变成（模拟接口实测）：

```
zhangsan	张三	销售经理	状态 1
lisi	李四	销售员	状态 4
zhaoliu	赵六	销售员	状态 1
sunqi	孙七	行政专员	状态 1
共 5 人，读取成功 4 人，失败 1 人
失败：wangwu：60111 userid not found, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=60111
```

### 练习 2 参考答案

思路：用 `Dictionary<int, int>` 按状态计数，状态是 4 的人另外放进一个列表。

```csharp
// Ch14Demo\Program.cs（练习 2 参考答案：按激活状态统计人数）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";      // 换成你的企业 ID
string syncSecret = "通讯录同步的Secret";    // user/list_id 只能用它（第 13 章）
string appSecret = "自建应用的Secret";       // user/get 用它（14.2）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var syncJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={syncSecret}");
if ((int)syncJson!["errcode"]! != 0) { Console.WriteLine(syncJson.ToJsonString()); return; }
string syncToken = (string)syncJson["access_token"]!;

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

var resp = await http.PostAsJsonAsync($"user/list_id?access_token={syncToken}", new { limit = 10000 });
var page = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)page!["errcode"]! != 0) { Console.WriteLine(page.ToJsonString()); return; }
var userIds = page["dept_user"]!.AsArray().Select(x => (string)x!["userid"]!).Distinct().ToList();

// 状态值 → 中文，和 14.3 的表一致
var names = new Dictionary<int, string> { [1] = "已激活", [2] = "已禁用", [4] = "未激活", [5] = "退出企业" };
var count = new Dictionary<int, int>();
var notActive = new List<string>();

foreach (var id in userIds)
{
    var u = await http.GetFromJsonAsync<JsonNode>($"user/get?access_token={appToken}&userid={id}");
    if ((int)u!["errcode"]! != 0) { Console.WriteLine($"读取 {id} 失败：{u.ToJsonString()}"); continue; }

    int status = (int)u["status"]!;
    count[status] = count.GetValueOrDefault(status) + 1;
    if (status == 4)
        notActive.Add($"{u["userid"]}（{u["name"]}）");
}

foreach (var (status, n) in count.OrderBy(x => x.Key))
    Console.WriteLine($"{names.GetValueOrDefault(status, "其他")}：{n} 人");
Console.WriteLine("未激活的人：" + string.Join("、", notActive));
```

模拟接口实测输出：

```
已激活：4 人
未激活：1 人
未激活的人：lisi（李四）
```

示例企业里只有李四是未激活，所以只出现了两种状态。
