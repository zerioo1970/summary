# 第 48 章 导出标签成员

## 这一章解决什么问题

第 36 章用 `tag/get` 读过一个标签里有哪些人。这一章用异步导出的方式做同一件事：`export/taguser` 把一个标签的成员和部门写进加密文件。流程和解密代码沿用第 46 章，本章只讲不同的地方：请求里多一个 `tagid`，文件里是 `tagname`、`userlist`、`partylist` 三项，以及这个接口用哪个 Secret。

## 开始之前

- 前面几章你已经会了：
  - 第 35 章：`tag/list` 查标签 ID；第 36 章：`tag/get` 读标签成员，以及读标签用哪个 Secret；
  - 第 46 章：导出的完整流程。**本章的代码就是第 46 章第 2 步改了三处**；
  - 第 47 章练习 1：把导出流程写成本地函数，一个程序里导出两次。本章练习 1 接着用。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：40 分钟。

本章没有新概念。

---

## 48.1 这个接口是做什么的

**白话定义**：`export/taguser`（导出标签成员）按标签 ID，把这个标签里的成员（账号、姓名）和部门（ID）导出到一个加密文件。一次只导一个标签。

**用在什么场景**：

| 场景 | 说明 |
|---|---|
| 标签里有成千上万人 | `tag/get` 一次返回全部，人特别多时响应很大；导出走后台任务和文件下载 |
| 已经有第 46 章的导出代码，想统一用一套流程备份成员、部门、标签 | 只多一个 `tagid` |

**什么时候不该用它**：

| 情况 | 应该用什么 |
|---|---|
| 2000 人以内的企业，看一个标签里有谁 | 第 36 章的 `tag/get`，一次请求，不用轮询和解密 |
| 想知道有哪些标签 | 第 35 章的 `tag/list`，导出接口只能按 ID 导一个 |
| 加人、减人 | 第 37、38 章 |

对 2000 人以内的企业，`tag/get` 已经能一次取完，本章更多是让你知道导出接口的全貌。

## 48.2 用哪个 Secret

| 文档 | 说了什么（已转述） |
|---|---|
| [通讯录同步接口调整](https://developer.work.weixin.qq.com/document/path/96079) | 停用名单里有导出成员、导出成员详情、导出部门，**没有导出标签成员**；开头的总述说，通讯录同步调接口时不再返回 ID 以外的信息，包括姓名 |
| [导出标签成员](https://developer.work.weixin.qq.com/document/path/94853) | 权限说明只有一句：要求对标签有读取权限 |
| [获取标签成员](https://developer.work.weixin.qq.com/document/path/90213) | 自建应用读标签「无限制」，但只返回可见范围里的成员 |

合起来，情况和第 36 章读 `tag/get` 一样：

| 用哪个 Secret | 能不能调 | 能拿到什么 |
|---|---|---|
| 通讯录同步（新加的 IP） | 不在停用名单里，按文档能调 | `userid` 有；`name` 会不会返回，文档前后两处说法对不上，⚠️ 未核实 |
| 自建应用 | 能 | 可见范围里的成员，有姓名；「对标签有读取权限」对自建应用具体指什么，⚠️ 未核实 |

本章和第 36 章保持一致，用**自建应用**的 Secret，可见范围设成根部门（[第 4A 章](ch04A-app-secret.md)，⚠️ 后台操作未实机验证）。代码里取 `name` 按「可能没有」写。

## 48.3 和第 46 章不同的地方

| 项目 | 第 46 章导出成员 | 本章导出标签成员 |
|---|---|---|
| 接口 | `export/simple_user` | `export/taguser` |
| 请求参数 | `encoding_aeskey`、`block_size` | 多一个必填的 `tagid`；`block_size` 按「人数 + 部门数」算 |
| 文件内容 | `userlist` | `tagname`、`userlist`、`partylist` |
| 停用名单（96079） | 在 | 不在 |
| 查结果、下载、解密 | `export/get_result`，AES-256-CBC | **完全一样** |

### 请求

```
POST https://qyapi.weixin.qq.com/cgi-bin/export/taguser?access_token=ACCESS_TOKEN
```

```json
{
  "tagid": 1,
  "encoding_aeskey": "IJUiXNpvGbODwKEBSEsAeOAPAhkqHqNCF6g19t9wfg2",
  "block_size": 1000000
}
```

| 参数 | 位置 | 必填 | 说明 |
|---|---|---|---|
| access_token | 网址 | 是 | 自建应用的 Secret 换来的（48.2） |
| tagid | 请求体 | 是 | 要导出的标签 ID，第 35 章的 `tag/list` 能查到 |
| encoding_aeskey | 请求体 | 是 | 和第 46 章一样，43 个字母数字 |
| block_size | 请求体 | 否 | 每个文件的**人数和部门数之和**，范围 10⁴ ~ 10⁶ |

返回同样是 `{"errcode":0,"errmsg":"ok","jobid":"…"}`。格式依据官方文档 [导出标签成员](https://developer.work.weixin.qq.com/document/path/94853)。

### 解密后的文件内容

```json
{
  "tagname": "华东区项目组",
  "userlist": [ { "userid": "zhaoliu", "name": "赵六" } ],
  "partylist": [ 3 ]
}
```

| 字段 | 类型 | 说明 |
|---|---|---|
| tagname | 字符串 | 标签名称 |
| userlist | 数组 | 直接加进标签的成员，每项有 `userid`、`name` |
| partylist | 数字数组 | 加进标签的部门 ID |

字段和 `tag/get` 一致（[获取导出结果](https://developer.work.weixin.qq.com/document/path/94854)）。分成几个文件时，模拟接口在每个文件里都放 `tagname`，人和部门分到各个文件里；⚠️ 真实服务器分文件的方式未核实，2000 人以内的企业只有一个文件，不受影响。

## 48.4 原理：部门不会被展开

标签里可以加人，也可以加整个部门（第 32 章）。导出文件对这两种的处理不一样：

![标签导出文件：人是人，部门只给 ID](images/ch48-01-标签文件里的两个列表.png)

`partylist` 只有部门 ID，部门里有谁要自己查。所以「这个标签一共覆盖了哪些人」不能只看 `userlist`，这一点和 `tag/get` 一样。练习 1 用第 46 章导出的成员把部门展开。

```mermaid
graph TB
    A["export/taguser<br/>tagid = 2"] --> B["解密得到<br/>tagname、userlist、partylist"]
    B --> C["userlist<br/>直接加入的人"]
    B --> D["partylist<br/>只有部门 ID"]
    D --> E["export/simple_user<br/>找 department 有这些 ID 的人"]
    C --> F["合并、去重<br/>标签覆盖的全部人"]
    E --> F
```

## 48.5 第 1 步：导出一个标签

### 建项目

新建控制台项目 `Ch48Demo`，步骤和第 13 章 13.5 一样。⚠️ VS 界面操作未实机验证。

```
PS D:\wecom-study> dotnet new console -n Ch48Demo
```

### 代码

把第 46 章第 2 步的 `Program.cs` 复制过来，改三处：加 `tagId` 变量和请求体里的 `tagid`、换接口名、解析三个字段。完整代码：

```csharp
// Ch48Demo\Program.cs（第 1 步：导出一个标签的成员。流程和第 46 章一样，多一个 tagid）
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 和第 36 章读标签一样，用自建应用的 Secret（48.2）
int tagId = 2;                          // 换成第 35 章查到的标签 ID

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ① 生成 encoding_aeskey，提交任务
string aesKey = RandomNumberGenerator.GetString(
    "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789", 43);
// 和第 46 章不同的地方之一：请求体多一个 tagid
var resp = await http.PostAsJsonAsync($"export/taguser?access_token={token}", new { tagid = tagId, encoding_aeskey = aesKey });
var job = await resp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)job!["errcode"]! != 0) { Console.WriteLine(job.ToJsonString()); return; }
string jobId = (string)job["jobid"]!;

// ② 每秒查一次，直到完成
JsonNode? result = null;
for (int i = 1; i <= 30; i++)
{
    await Task.Delay(1000);
    result = await http.GetFromJsonAsync<JsonNode>($"export/get_result?access_token={token}&jobid={jobId}");
    if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
    int status = (int)result["status"]!;
    Console.WriteLine($"第 {i} 次查询：status = {status}");
    if (status == 2) break;
    if (status == 3) { Console.WriteLine("导出任务失败，重新提交一次"); return; }
}
if ((int)result!["status"]! != 2) { Console.WriteLine("30 秒内没有完成，稍后用同一个 jobid 再查"); return; }

// ③ AESKey = Base64 解码(encoding_aeskey + "=")，得到 32 字节；IV 是它的前 16 字节
byte[] key = Convert.FromBase64String(aesKey + "=");
byte[] iv = key[..16];
using var aes = Aes.Create();
aes.Key = key;

string tagName = "";
var users = new List<JsonNode>();
var parties = new List<int>();
foreach (var file in result["data_list"]!.AsArray())
{
    // ④ 下载密文。url 是完整网址，不需要 access_token
    byte[] cipher = await http.GetByteArrayAsync((string)file!["url"]!);

    // ⑤ 核对大小和 md5（都是按密文算的），对不上说明没下载完整
    string md5 = Convert.ToHexString(MD5.HashData(cipher));
    if (cipher.Length != (int)file["size"]! || !md5.Equals((string)file["md5"]!, StringComparison.OrdinalIgnoreCase))
    {
        Console.WriteLine($"文件不完整：{cipher.Length} 字节，md5 {md5}，应为 {file["size"]} 字节，md5 {file["md5"]}");
        return;
    }

    // ⑥ 解密。数据补到了 32 字节的倍数，.NET 的 PKCS7 只认 16 字节以内的补位，所以用 None，补位自己去掉
    byte[] plain = aes.DecryptCbc(cipher, iv, PaddingMode.None);
    int pad = plain[^1];
    if (pad < 1 || pad > 32) { Console.WriteLine("解密结果不对，检查 encoding_aeskey"); return; }
    string json = Encoding.UTF8.GetString(plain, 0, plain.Length - pad);
    Console.WriteLine($"密文 {cipher.Length} 字节，去掉 {pad} 字节补位，明文：");
    Console.WriteLine(json);

    // ⑦ 和第 46 章不同的地方之二：文件里有 tagname、userlist、partylist 三项
    var data = JsonNode.Parse(json)!;
    tagName = (string)data["tagname"]!;
    foreach (var u in data["userlist"]!.AsArray())
        users.Add(u!);
    foreach (var p in data["partylist"]!.AsArray())
        parties.Add((int)p!);
}

// ⑧ userlist 是直接加进标签的人；partylist 只有部门 ID，部门里的人不会展开列出来
Console.WriteLine($"标签：{tagName}");
Console.WriteLine($"直接加入的成员 {users.Count} 人：");
foreach (var u in users)
    Console.WriteLine($"{u["userid"]}\t{(string?)u["name"] ?? "（没有返回姓名）"}");
Console.WriteLine($"加入的部门 {parties.Count} 个：{string.Join("、", parties)}");
```

### 运行结果（模拟接口实测）

```
第 1 次查询：status = 0
第 2 次查询：status = 1
第 3 次查询：status = 2
密文 128 字节，去掉 30 字节补位，明文：
{"tagname":"华东区项目组","userlist":[{"userid":"zhaoliu","name":"赵六"}],"partylist":[3]}
标签：华东区项目组
直接加入的成员 1 人：
zhaoliu	赵六
加入的部门 1 个：3
```

把 `tagId` 改成 1（「管理层」），输出（模拟接口实测）：

```
密文 128 字节，去掉 3 字节补位，明文：
{"tagname":"管理层","userlist":[{"userid":"zhangsan","name":"张三"},{"userid":"wangwu","name":"王五"}],"partylist":[]}
标签：管理层
直接加入的成员 2 人：
zhangsan	张三
wangwu	王五
加入的部门 0 个：
```

模拟接口收到的请求依次是 `gettoken`、`export/taguser {"tagid":2,"encoding_aeskey":"…"}`、`export/get_result` 3 次、下载 1 次（`SHOWMOCK=1` 实测）。⚠️ 真实企业的成功输出未实机验证。

### 拆解

只列和第 46 章第 2 步不同的地方：

| 代码 | 作用 |
|---|---|
| `new { tagid = tagId, encoding_aeskey = aesKey }` | 请求体多一个 `tagid`，是数字 |
| `data["tagname"]`、`data["userlist"]`、`data["partylist"]` | 文件里的三项，几个文件时每个文件都读 |
| `(int)p!` | `partylist` 的每一项直接是数字，不是对象 |
| `(string?)u["name"] ?? "（没有返回姓名）"` | 和第 36 章一样，`name` 按「可能没有」处理（48.2） |

## 48.6 改坏一处试试

### 改坏 1：标签 ID 不存在

把 `int tagId = 2;` 改成 `int tagId = 99;`，输出（模拟接口实测）：

```
{"errcode":40068,"errmsg":"invalid tagid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40068"}
```

提交任务时就报错了，不会拿到 `jobid`。40068 在全局错误码里是「不合法的标签ID」，第 36 章 `tag/get` 遇到不存在的标签也是它。⚠️ 真实服务器上 `export/taguser` 是在提交时报 40068，还是任务失败（status 3），未核实。

### 改坏 2：忘了传 tagid

直接用第 46 章的请求体 `new { encoding_aeskey = aesKey }`，只改了接口名。编译时有一条 `CS0219` 警告（`tagId` 赋值了但没用上），运行输出（模拟接口实测）：

```
{"errcode":40068,"errmsg":"invalid tagid, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40068"}
```

`tagid` 是必填的。⚠️ 真实服务器缺 `tagid` 时返回哪个错误码，未核实。看到编译警告说某个变量没用上，往往就是漏写了参数。

### 改坏 3：用 PKCS7 去补位

和第 46 章 46.10 改坏 1 一样的改法，输出（模拟接口实测）：

```
第 3 次查询：status = 2
Unhandled exception. System.Security.Cryptography.CryptographicException: Padding is invalid and cannot be removed.
```

标签 2 的文件补了 30 个字节。同一个程序导出标签 1 时补位是 3，`PKCS7` 能过，换个标签就报错。

## 48.7 出错了怎么办

| 现象或 errcode | 原因 | 处理办法 | 实测 |
|---|---|---|---|
| 40014 invalid access_token | token 不对 | 重新调 `gettoken` | ✅ 真实服务器（`export/taguser`） |
| 41001 access_token missing | 网址里没有 `access_token` | 检查拼写 | ✅ 真实服务器（`export/taguser`） |
| 40068 | 标签 ID 不存在，或没传 `tagid` | 用 `tag/list` 查正确的 ID（第 35 章） | 模拟接口；⚠️ 真实服务器未核实 |
| 60011 之类的权限错误 | 对这个标签没有读取权限 | 换用建这个标签的应用，或检查可见范围 | ⚠️ 未实测，错误码未核实 |
| `userlist` 少了人 | 不在自建应用可见范围里的人不返回 | 可见范围设成根部门 | ⚠️ 未实测（依据文档 90213） |
| `Padding is invalid and cannot be removed` | 用了 `PaddingMode.PKCS7` | 自己去补位 | 模拟接口 |

其余错误（48009 以外的轮询、下载、解密问题）见第 46 章 46.12。

---

## 🧱 类比

标签像 SQL Server 里的一张「名单」表，名单里既可以写人，也可以写部门：

| 企业微信 | SQL |
|---|---|
| `userlist` | `SELECT UserId FROM TagUser WHERE TagId = 2` |
| `partylist` | `SELECT DeptId FROM TagDept WHERE TagId = 2` |
| 练习 1 的展开 | 第二个查询再 `JOIN UserDept` 找出部门里的人，和第一个 `UNION`（`UNION` 自带去重） |

导出文件只给你两条 `SELECT` 的结果，`JOIN` 和 `UNION` 要在 C# 里做。

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 标签覆盖的人数比实际少 | 只数了 `userlist`，`partylist` 里的部门没展开 | 用导出的成员把部门展开（练习 1） |
| 展开后同一个人出现两次 | 他既是直接加入的，又在加入的部门里 | 合并后 `Distinct()` |
| 换个标签就解密报错 | 补位超过 16，`PKCS7` 报错 | 自己去补位 |
| 漏传 `tagid`，编译只有警告 | 从第 46 章复制了请求体 | 看到「变量没用上」的警告要检查 |

## 🎯 动手练习

### 练习 1：把标签里的部门展开成人

导出标签 2，再导出全部成员（`export/simple_user`）。找出 `department` 和标签的 `partylist` 有交集的人，和 `userlist` 合并去重，每人一行输出账号、姓名、是怎样加入的（直接加入 / 在部门里 / 两者都是），最后输出去重后的人数。

**验收标准**：

- 第一行输出 `标签：华东区项目组，直接加入 1 人，加入的部门 3 里有 2 人`；
- 赵六只出现一次，标明「直接加入，也在部门里」；
- 输出 `去重后共 2 人`。

提示：要导出两次，用第 47 章练习 1 的本地函数。标签文件里有三项，函数可以直接返回解密后的整个 JSON。两次导出的请求体不一样（一个有 `tagid`，一个没有），用 `JsonObject` 传进去（第 8 章）。

卡住了看文末参考答案。

## 📌 一句话总结

导出标签成员多一个 tagid，文件里的部门只有 ID，要自己展开。

## 下一章

正文到这里就结束了。从第 1 章的 access_token 到这三章的异步导出，书里用到的接口都整理在 [附录 A 接口速查表](appendix-a-api-list.md) 里：地址、方法、用哪个 Secret、在哪一章讲。以后写程序时，先在附录 A 找到接口，再回到对应的章节看代码和坑。错误码查 [附录 B](appendix-b-errcodes.md)，调试方法看 [附录 C](appendix-c-debugging.md)。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：本地函数 `Export` 和第 47 章练习 1 的基本一样，有两处不同：请求体由调用的地方传一个 `JsonObject` 进来，函数里补上 `encoding_aeskey`；返回每个文件解密后的整个 JSON，不只返回一个数组。展开部门时，一个人的 `department` 里只要有一个 ID 在 `partylist` 里，就算他在。

```csharp
// Ch48Demo\Program.cs（练习参考答案：把标签里的部门展开成人）
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 和第 36 章读标签一样，用自建应用的 Secret
int tagId = 2;                          // 换成你的标签 ID

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// 要导出两次，把第 46 章第 2 步的流程写成本地函数（和第 47 章练习 1 一样）。
// 标签文件里不只一个数组，所以这里返回每个文件解密后的整个 JSON，由调用的地方取字段；出错时返回 null
async Task<List<JsonNode>?> Export(string api, JsonObject body)
{
    string aesKey = RandomNumberGenerator.GetString(
        "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789", 43);
    body["encoding_aeskey"] = aesKey;
    var resp = await http.PostAsJsonAsync($"{api}?access_token={token}", body);
    var job = await resp.Content.ReadFromJsonAsync<JsonNode>();
    if ((int)job!["errcode"]! != 0) { Console.WriteLine(job.ToJsonString()); return null; }

    JsonNode? result = null;
    for (int i = 1; i <= 30; i++)
    {
        await Task.Delay(1000);
        result = await http.GetFromJsonAsync<JsonNode>($"export/get_result?access_token={token}&jobid={job["jobid"]}");
        if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return null; }
        int status = (int)result["status"]!;
        if (status == 2) break;
        if (status == 3) { Console.WriteLine($"{api} 任务失败"); return null; }
    }
    if ((int)result!["status"]! != 2) { Console.WriteLine($"{api} 30 秒内没有完成"); return null; }

    byte[] key = Convert.FromBase64String(aesKey + "=");
    using var aes = Aes.Create();
    aes.Key = key;
    var items = new List<JsonNode>();
    foreach (var file in result["data_list"]!.AsArray())
    {
        byte[] cipher = await http.GetByteArrayAsync((string)file!["url"]!);
        string md5 = Convert.ToHexString(MD5.HashData(cipher));
        if (cipher.Length != (int)file["size"]! || !md5.Equals((string)file["md5"]!, StringComparison.OrdinalIgnoreCase))
        { Console.WriteLine($"{api} 文件不完整"); return null; }
        byte[] plain = aes.DecryptCbc(cipher, key[..16], PaddingMode.None);
        int pad = plain[^1];
        if (pad < 1 || pad > 32) { Console.WriteLine($"{api} 解密结果不对"); return null; }
        items.Add(JsonNode.Parse(Encoding.UTF8.GetString(plain, 0, plain.Length - pad))!);
    }
    return items;
}

// ① 导出标签成员。请求体要按条件加字段，用 JsonObject（第 8 章）
var tagFiles = await Export("export/taguser", new JsonObject { ["tagid"] = tagId });
if (tagFiles == null) return;
string tagName = (string)tagFiles[0]["tagname"]!;
var direct = tagFiles.SelectMany(f => f["userlist"]!.AsArray()).Select(u => (string)u!["userid"]!).ToList();
var parties = tagFiles.SelectMany(f => f["partylist"]!.AsArray()).Select(p => (int)p!).ToList();

// ② 导出全部成员，找出 department 和 partylist 有交集的人
var userFiles = await Export("export/simple_user", new JsonObject());
if (userFiles == null) return;
var users = userFiles.SelectMany(f => f["userlist"]!.AsArray()).ToList();
var names = users.ToDictionary(u => (string)u!["userid"]!, u => (string)u!["name"]!);
var viaDept = users
    .Where(u => u!["department"]!.AsArray().Any(d => parties.Contains((int)d!)))
    .Select(u => (string)u!["userid"]!)
    .ToList();

// ③ 合并，去重：一个人可能既是直接加进来的，又在加进来的部门里
var all = direct.Concat(viaDept).Distinct().ToList();
Console.WriteLine($"标签：{tagName}，直接加入 {direct.Count} 人，加入的部门 {string.Join("、", parties)} 里有 {viaDept.Count} 人");
foreach (var id in all)
{
    string how = direct.Contains(id) && viaDept.Contains(id) ? "直接加入，也在部门里"
               : direct.Contains(id) ? "直接加入" : "在部门里";
    Console.WriteLine($"{id}\t{names.GetValueOrDefault(id, "")}\t{how}");
}
Console.WriteLine($"去重后共 {all.Count} 人");
```

模拟接口实测输出：

```
标签：华东区项目组，直接加入 1 人，加入的部门 3 里有 2 人
zhaoliu	赵六	直接加入，也在部门里
wangwu	王五	在部门里
去重后共 2 人
```

这段代码只看成员**直接**所在的部门。部门 3 有个子部门 4，部门 4 里的人算不算这个标签的成员，官方文档没有写，⚠️ 未核实。示例企业里部门 4 只有赵六，他本来就在部门 3，所以结果不受影响。如果你的企业需要把子部门也算上，先用第 25 章的 `department/simplelist?id=3` 取出部门 3 和它下面的所有部门，再拿这些 ID 去比。
