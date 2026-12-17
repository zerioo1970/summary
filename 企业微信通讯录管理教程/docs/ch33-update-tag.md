# 第 33 章 修改标签名称

## 这一章解决什么问题

第 32 章建了标签以后，名称经常要改：项目组升级了、年度换了、当初起名不规范。这一章用 `tag/update` 修改一个标签的名称。这个接口只能改名称，改名不影响标签里的成员；要注意的是新名称不能和别的标签重名，长度不能超过 32 个字。

## 开始之前

- 前面几章你已经会了：
  - 第 7 章：用 `PostAsJsonAsync` 发 POST 请求，请求体用匿名对象；
  - 第 9 章：判断 `errcode` 是不是 0；
  - 第 32 章：标签是什么、`tagid` 和 `tagname` 是什么，以及管理标签用哪个 Secret。本章沿用第 32 章的 Secret，代码里写 `通讯录同步的Secret`。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：35 分钟。

本章的新概念只有一个：**标签的创建者**（谁建的标签，谁才能改）。

---

## 33.1 这个接口是做什么的

**白话定义**：`tag/update`（更新标签名字）按 `tagid` 找到一个标签，把它的名称换成新的 `tagname`。

**用在什么场景**：

| 场景 | 例子 |
|---|---|
| 名称写错了 | 「华东去项目组」改成「华东区项目组」 |
| 业务调整 | 「华东区项目组」升级为「华东区重点项目组」 |
| 统一命名规则 | 全部标签名前面加上年度，例如「2027-管理层」（第 35 章列出全部标签后逐个改） |

**什么时候不该用它**：

| 情况 | 应该用什么 |
|---|---|
| 要给标签加人、去人 | 第 37 章 `tag/addtagusers`、第 38 章 `tag/deltagusers`。`tag/update` 改不了成员 |
| 想要一个全新的标签，旧标签里的人不要了 | 第 32 章新建一个，必要时用第 34 章删掉旧的 |
| 想改 tagid | 改不了。tagid 建好以后就固定了，见 33.2 |
| 标签不是用你这个 Secret 建的 | 改不了（33.3），到管理后台改，或者找建它的那个应用 |

## 33.2 原理：改的是名称，认的是 tagid

一个标签有两样东西：`tagid`（数字，建好后不变）和 `tagname`（名称，可以改）。标签里有哪些人、哪些部门，挂在 `tagid` 上，和名称无关。

![tag/update：只换名称，tagid 和标签里的人都不动](images/ch33-01-改名只改tagname.png)

所以改名的影响只看「谁是按名称找这个标签的」：

| 谁在用这个标签 | 改名后 |
|---|---|
| 第 36–38 章的程序：按 tagid 读成员、加人、去人 | 不受影响 |
| 程序里写死了旧名称，先按名称找 tagid（第 35 章练习 1） | 找不到，要跟着改 |
| Excel、配置文件里写的是旧名称 | 要跟着改 |

这就是本书后面的程序都用 tagid 而不用名称的原因。名称只在「人看」的地方用。

## 33.3 原理：标签的创建者

部门谁都能改（只要有通讯录同步的写权限），标签不一样。官方文档的权限说明写的是：**调用的应用必须是这个标签的创建者**（来源：[更新标签名字](https://developer.work.weixin.qq.com/document/path/90211)，内容已转述）。全局错误码 81011 的说明补充了一条：通讯录同步除了能管理自己建的标签，还能操作**超级管理组**建的标签；其他应用和管理组只能操作自己建的（来源：[全局错误码](https://developer.work.weixin.qq.com/document/path/90313)，内容已转述）。

![谁能改、删哪个标签：看标签是谁建的](images/ch33-02-谁能改哪个标签.png)

落到你的程序上：

| 你遇到的情况 | 原因 | 怎么办 |
|---|---|---|
| 第 32 章用通讯录同步的 Secret 建的标签 | 创建者是通讯录同步 | 用同一个 Secret 改，能改 |
| 超级管理组的管理员在后台手工建的标签 | 创建者是超级管理组 | 按 81011 的说明，通讯录同步的 Secret 能改（⚠️ 未实机验证） |
| 分级管理员在后台建的标签 | 创建者是那个管理组 | 按 81011 的说明，通讯录同步的 Secret 不能改（⚠️ 未实机验证，第 32 章 32.3） |
| 某个自建应用建的标签 | 创建者是那个应用 | 只有那个应用的 Secret 能改 |

**选 Secret 的原则**：建标签用哪个 Secret，改、删、加人、去人就用哪个。第 32 章已经讲了为什么本书统一用通讯录同步的 Secret。

⚠️ 用错 Secret 时返回 81011 还是 60011，未实测（沙箱里没有真实企业）。模拟接口不区分创建者，任何 token 都能改。

## 33.4 接口的原始格式

### 请求

```
POST https://qyapi.weixin.qq.com/cgi-bin/tag/update?access_token=ACCESS_TOKEN
```

请求体（JSON）：

```json
{
  "tagid": 2,
  "tagname": "华东区重点项目组"
}
```

| 参数 | 位置 | 必填 | 说明 |
|---|---|---|---|
| access_token | 网址 | 是 | 调用凭证，要用标签创建者的 Secret 换来的（33.3） |
| tagid | 请求体 | 是 | 要改的标签 ID，数字 |
| tagname | 请求体 | 是 | 新名称。最多 32 个字（汉字或英文字母），不能和别的标签重名 |

只有这两个字段。

**权限**：调用的应用必须是这个标签的创建者（33.3）。

### 返回

```json
{
  "errcode": 0,
  "errmsg": "updated"
}
```

成功时 `errmsg` 是 `updated`，不是 `ok`。返回里没有别的字段，想看改完的结果要另外读（第 2 步用第 35 章的 `tag/list`）。

格式依据官方文档 [更新标签名字](https://developer.work.weixin.qq.com/document/path/90211)（内容已转述）。

### 名称的两条限制

| 限制 | 违反时 | 依据 |
|---|---|---|
| 不能为空，最多 32 个字 | 40072「不合法的标签名字长度」 | 全局错误码 40072 的说明 |
| 不能和别的标签重名 | 40071「不合法的标签名字：标签名字已经存在」 | 全局错误码 40071 的说明 |

标签名是全企业唯一的。部门可以重名（示例企业里有两个「销售部」），标签不行。这一点和第 32 章新建标签的规则一样。

## 33.5 第 1 步：改一个标签的名称

把标签 2「华东区项目组」改成「华东区重点项目组」。

### 建项目

```
PS D:\wecom-study> dotnet new console -n Ch33Demo
```

⚠️ VS 2026 界面操作未实机验证，步骤见第 13 章。

### 代码

```csharp
// Ch33Demo\Program.cs（第 1 步：修改一个标签的名称）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 和第 32 章新建标签时用同一个 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② tag/update 只有两个字段：按 tagid 找到标签，把名称改成 tagname
var resp = await http.PostAsJsonAsync($"tag/update?access_token={token}",
    new { tagid = 2, tagname = "华东区重点项目组" });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(result!.ToJsonString());
```

### 运行

```
PS D:\wecom-study\Ch33Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
{"errcode":0,"errmsg":"updated"}
```

⚠️ 真实企业的成功输出未实机验证。

### 拆解

| 代码 | 作用 |
|---|---|
| `new { tagid = 2, tagname = "华东区重点项目组" }` | 请求体就这两个字段。`tagid` 是数字，不要加引号写成 `"2"` |
| `PostAsJsonAsync` + `ReadFromJsonAsync<JsonNode>` | 和第 7 章一样：先发 POST，再把返回读成 `JsonNode` |
| `errmsg":"updated"` | 改名成功 |

用 SHOWMOCK=1 看模拟接口收到的请求体：

```
POST /cgi-bin/tag/update?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"tagid":2,"tagname":"\u534E\u4E1C\u533A\u91CD\u70B9\u9879\u76EE\u7EC4"}
```

中文被写成了 `\u` 编码，这是 `System.Text.Json` 的默认做法，服务器收到后还原成中文，内容不变（第 26 章 26.4 也讲过）。

## 33.6 第 2 步：改名前先检查，改完再核对

名称常常是从 Excel 或键盘读进来的，带着前后空格，或者太长。第 2 步在调接口前先在本地检查，改完用 `tag/list` 读一次核对。

```mermaid
graph TB
    A["新名称去掉前后空格"] --> B{"长度在 1 到 32 之间？"}
    B -- 否 --> C["输出提示，结束<br/>不调接口"]
    B -- 是 --> D["tag/update 改名"]
    D --> E{"errcode 是 0？"}
    E -- 否 --> F["输出错误，结束"]
    E -- 是 --> G["tag/list 读全部标签<br/>核对名称"]
```

`Program.cs` 整个替换成：

```csharp
// Ch33Demo\Program.cs（第 2 步：改名前先检查长度，改完再读一次核对）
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
string newName = "  华东区重点项目组 ";   // 故意带了前后空格，模拟从文件或键盘读进来的值

// ② 先在本地检查：去掉前后空格，不能为空，不能超过 32 个字。
//    这些错误企业微信也会报（40072），但在本地拦下来，提示更清楚，也少调一次接口
newName = newName.Trim();
if (newName.Length == 0 || newName.Length > 32)
{
    Console.WriteLine($"标签名称要 1 到 32 个字，现在是 {newName.Length} 个字，没有提交。");
    return;
}

// ③ 改名
var resp = await http.PostAsJsonAsync($"tag/update?access_token={token}", new { tagid = tagId, tagname = newName });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"改名失败：{result.ToJsonString()}"); return; }
Console.WriteLine($"标签 {tagId} 已改名为「{newName}」，errmsg={result["errmsg"]}");

// ④ 用 tag/list（第 35 章）读出全部标签，核对名称确实变了
var list = await http.GetFromJsonAsync<JsonNode>($"tag/list?access_token={token}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }
foreach (var t in list["taglist"]!.AsArray())
    Console.WriteLine($"{t!["tagid"]}\t{t["tagname"]}");
```

### 运行结果（模拟接口实测）

```
标签 2 已改名为「华东区重点项目组」，errmsg=updated
1	管理层
2	华东区重点项目组
```

名称前后的空格被去掉了，标签 2 的名称已经变了，tagid 还是 2。

把 `newName` 换成一个 33 个字的名称，实测输出：

```
标签名称要 1 到 32 个字，现在是 33 个字，没有提交。
```

### 拆解

| 代码 | 作用 |
|---|---|
| `newName.Trim()` | 去掉前后空格。「管理层」和「管理层 」看起来一样，不去掉的话可能建出肉眼分不清的名称（⚠️ 真实服务器会不会自动去空格未核实，模拟接口会去） |
| `newName.Length > 32` | 官方限制 32 个字。C# 的 `Length` 数的是字符个数，汉字、英文字母都算 1 |
| 本地检查不通过就 `return` | 企业微信也会报 40072（33.7 改坏 3），本地拦下来，提示是中文的，也少调一次接口 |
| `tag/list` | 返回全部标签的 tagid 和名称，第 35 章细讲。这里只用来核对 |

本地检查只能查长度，查不了重名：重名要知道企业里现有的全部标签，见练习 2。

## 33.7 改坏一处试试

以下都在第 1 步的代码上改。

### 改坏 1：tagid 不存在

把 `tagid = 2` 改成 `tagid = 99`。运行结果（模拟接口实测）：

```
{"errcode":40068,"errmsg":"invalid tagid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40068"}
```

40068 在全局错误码里是「不合法的标签ID：标签ID未指定，或者指定的标签ID不存在」。`errmsg` 的英文是模拟接口写的，真实服务器的措辞以实际返回为准。⚠️ 真实服务器未实测：用假 access_token 调时，真实服务器先报 40014，走不到检查 tagid 这一步。

### 改坏 2：新名称和别的标签重名

把新名称改成标签 1 的名称「管理层」：

```csharp
    new { tagid = 2, tagname = "管理层" });
```

运行结果（模拟接口实测）：

```
{"errcode":40071,"errmsg":"tagname existed, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40071"}
```

标签 2 的名称没有被改。⚠️ 真实服务器未实测，错误码按全局错误码 40071「标签名字已经存在」。

### 改坏 3：名称超过 32 个字

把新名称换成 33 个字：

```csharp
    new { tagid = 2, tagname = "华东区二〇二七年度重点客户拜访与回款专项工作小组成员名单第一批次表" });
```

运行结果（模拟接口实测）：

```
{"errcode":40072,"errmsg":"invalid tagname length, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40072"}
```

去掉最后的「表」字（正好 32 个字），实测返回 `{"errcode":0,"errmsg":"updated"}`。把名称改成空字符串 `""`，模拟接口同样返回 40072。⚠️ 真实服务器未实测，错误码按全局错误码 40072「不允许为空，最大长度限制为32个字」。

## 33.8 出错了怎么办

| errcode | 含义 | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40014 | 不合法的 access_token | token 复制错 | 重新调 `gettoken` | ✅ 真实服务器 |
| 41001 | 缺少 access_token | 网址里 `access_token=` 拼错 | 检查网址 | ✅ 真实服务器 |
| 40068 | 不合法的标签ID | tagid 不存在，或者没传 | 用第 35 章列出全部标签核对 | 模拟接口；⚠️ 真实服务器未实测 |
| 40071 | 标签名字已经存在 | 新名称和别的标签重名 | 换一个名称；先查重（练习 2） | 模拟接口；⚠️ 真实服务器未实测 |
| 40072 | 不合法的标签名字长度 | 名称为空或超过 32 个字 | 去掉空格后检查长度（第 2 步） | 模拟接口；⚠️ 真实服务器未实测 |
| 81011 | 无权限操作标签 | 这个标签不是用你的 Secret 建的 | 用建它的那个 Secret；超级管理组在后台建的用通讯录同步的 Secret（33.3） | ⚠️ 未实测 |
| 60011 | 指定的成员/部门/标签参数无权限 | 同上，全局错误码的说明里举的就是标签的例子 | 同上 | ⚠️ 未实测 |
| 60020 | 不安全的访问 IP | 公网 IP 不在企业可信IP里 | 第 4 章 | ⚠️ 未实测 |

真实服务器的两行是用假 access_token 调 `tag/update` 实测的：

```
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797438953596314064349837], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
{"errcode":41001,"errmsg":"access_token missing, hint: [1797438954617343511384072], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=41001"}
```

错误码的含义依据官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)（内容已转述）。

---

## 🧱 类比

| 企业微信 | SQL Server |
|---|---|
| `tag/update` | `UPDATE Tag SET TagName = N'华东区重点项目组' WHERE TagId = 2` |
| 标签成员挂在 tagid 上 | `TagMember` 表的外键是 `TagId`，不是 `TagName`，所以改名不用动成员表 |
| 40071 重名 | `TagName` 上有 `UNIQUE` 约束，违反时报 2627 |
| 40072 超长 | `TagName NVARCHAR(32) NOT NULL`，超长报「将截断字符串」 |
| 只有创建者能改 | 像是每一行带一个 `CreatedBy` 列，`UPDATE` 时还要加 `AND CreatedBy = 当前应用` |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 改名后，按名称找标签的程序找不到了 | 程序里写死了旧名称 | 程序里存 tagid；名称只用来显示 |
| 后台看得到这个标签，接口却改不了 | 标签是别的应用建的，不是你这个 Secret 的 | 用建它的 Secret，或者到后台改（33.3） |
| 名称看起来一样，接口却说重名或者找不到 | 从 Excel 读进来的名称带前后空格 | 先 `Trim()` |
| 想顺便改成员，在请求体里加了 `userlist`，成员没变 | `tag/update` 只有 `tagid`、`tagname` 两个字段 | 成员用第 37、38 章 |
| 32 个字以内的名称被拒 | 名称里有 emoji 等特殊字符时，C# 的 `Length` 和企业微信的计数方式可能不同 | ⚠️ 未核实，标签名建议只用汉字、字母、数字 |

## 🎯 动手练习

### 练习 1：tagid 和新名称从命令行传进来

把第 2 步改成 `dotnet run -- 2 华东区重点项目组` 的用法：第一个参数是 tagid，第二个是新名称。

**验收标准**：

- 不带参数，或者第一个参数不是数字（`dotnet run -- abc 新名称`），输出 `用法：dotnet run -- 标签ID 新名称`，不调任何接口；
- `dotnet run -- 2 华东区重点项目组` 输出 `标签 2 已改名为「华东区重点项目组」`；
- `dotnet run -- 99 新名称` 输出「改名失败」和企业微信返回的 40068。

### 练习 2：改名前先查重

在调 `tag/update` 前，先用 `tag/list` 读出全部标签，在本地检查三件事：tagid 存不存在、新名称是不是已经被别的标签用了、新名称和旧名称是不是一样。有问题就用中文说明原因，不调 `tag/update`。

**验收标准**：

- 把标签 2 改成「管理层」，输出 `「管理层」已经被标签 1 用了，换一个名称。没有提交。`；
- 把标签 2 改成「华东区项目组」（它现在的名称），输出「本来就叫……，不用改」；
- 把标签 99 改成一个不重名的名称，输出 `找不到标签 99。没有提交。`；
- 把标签 2 改成「华东区重点项目组」，输出 `标签 2：「华东区项目组」→「华东区重点项目组」`。

卡住了看文末参考答案。

## 📌 一句话总结

`tag/update` 按 tagid 只改名称：不能重名、最多 32 个字、只有创建者能改。

## 下一章

标签不用了怎么办？第 34 章讲 [删除标签](ch34-delete-tag.md)：`tag/delete`，删掉标签以后，标签里的人会怎样，以及删除前怎样确认。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：先检查参数个数和 tagid 是不是数字（`int.TryParse`），再检查名称长度，都通过了才取 token、调接口。参数不对时连 `gettoken` 都不调。

```csharp
// Ch33Demo\Program.cs（练习 1 参考答案：tagid 和新名称从命令行传进来）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 和第 32 章新建标签时用同一个 Secret

// ① 先检查参数，参数不对就不调任何接口
if (args.Length != 2 || !int.TryParse(args[0], out int tagId))
{
    Console.WriteLine("用法：dotnet run -- 标签ID 新名称");
    return;
}
string newName = args[1].Trim();
if (newName.Length == 0 || newName.Length > 32)
{
    Console.WriteLine($"标签名称要 1 到 32 个字，现在是 {newName.Length} 个字，没有提交。");
    return;
}

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ② 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ③ 改名
var resp = await http.PostAsJsonAsync($"tag/update?access_token={token}", new { tagid = tagId, tagname = newName });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"改名失败：{result.ToJsonString()}"); return; }
Console.WriteLine($"标签 {tagId} 已改名为「{newName}」");
```

运行（模拟接口实测）：

```
PS D:\wecom-study\Ch33Demo> dotnet run
用法：dotnet run -- 标签ID 新名称

PS D:\wecom-study\Ch33Demo> dotnet run -- abc 新名称
用法：dotnet run -- 标签ID 新名称

PS D:\wecom-study\Ch33Demo> dotnet run -- 2 华东区重点项目组
标签 2 已改名为「华东区重点项目组」

PS D:\wecom-study\Ch33Demo> dotnet run -- 99 新名称
改名失败：{"errcode":40068,"errmsg":"invalid tagid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40068"}
```

名称里有空格时，命令行要加引号：`dotnet run -- 2 "华东区 重点项目组"`。

### 练习 2 参考答案

思路：`tag/list` 一次返回全部标签（第 35 章）。遍历一遍：tagid 等于要改的那个，记下旧名称；别的标签名称等于新名称，就是重名。遍历完再看有没有找到这个 tagid、新旧名称是否相同。

```csharp
// Ch33Demo\Program.cs（练习 2 参考答案：改名前先查有没有重名、名称是不是没变）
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
string newName = "管理层";

// ② 读出全部标签（第 35 章），在本地先查
var list = await http.GetFromJsonAsync<JsonNode>($"tag/list?access_token={token}");
if ((int)list!["errcode"]! != 0) { Console.WriteLine(list.ToJsonString()); return; }

string? oldName = null;
foreach (var t in list["taglist"]!.AsArray())
{
    int id = (int)t!["tagid"]!;
    string name = (string)t["tagname"]!;
    if (id == tagId) oldName = name;
    else if (name == newName)
    {
        Console.WriteLine($"「{newName}」已经被标签 {id} 用了，换一个名称。没有提交。");
        return;
    }
}
if (oldName == null) { Console.WriteLine($"找不到标签 {tagId}。没有提交。"); return; }
if (oldName == newName) { Console.WriteLine($"标签 {tagId} 本来就叫「{newName}」，不用改。"); return; }

// ③ 查过了再改
var resp = await http.PostAsJsonAsync($"tag/update?access_token={token}", new { tagid = tagId, tagname = newName });
var result = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"改名失败：{result.ToJsonString()}"); return; }
Console.WriteLine($"标签 {tagId}：「{oldName}」→「{newName}」");
```

模拟接口实测，四种情况分别改 `tagId` 和 `newName` 运行：

```
「管理层」已经被标签 1 用了，换一个名称。没有提交。
标签 2 本来就叫「华东区项目组」，不用改。
找不到标签 99。没有提交。
标签 2：「华东区项目组」→「华东区重点项目组」
```

本地查过不重名，`tag/update` 仍然可能返回 40071：查完到提交之间，别人可能刚好建了同名标签。所以调接口后照样要判断 `errcode`。
