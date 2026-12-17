# 第 47 章 导出全部部门

> **用哪个 Secret**：和第 46 章一样。「导出部门」也在通讯录同步 Secret 对新 IP 停用的名单里（[通讯录同步接口调整](https://developer.work.weixin.qq.com/document/path/96079)，内容已转述），本章用**自建应用**的 Secret，导出的是应用**可见范围**里的部门。

## 这一章解决什么问题

第 46 章导出的成员只有部门 ID，没有部门名称。这一章用 `export/department` 把全部部门导出来：部门 ID、名称、上级、排序、负责人。流程、密钥、解密代码全部沿用第 46 章，本章只讲不同的地方，并说明部门不多时，第 25、26 章的逐个读就够了。

## 开始之前

- 前面几章你已经会了：
  - 第 25 章：`department/simplelist` 取全部部门 ID；第 26 章：`department/get` 读一个部门的名称；
  - 第 46 章：导出的完整流程，生成 `encoding_aeskey` → 提交任务 → 轮询 `export/get_result` → 下载、核对 → AES 解密。**本章的代码就是第 46 章第 2 步改了三处。**
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：40 分钟。

本章没有新概念。

---

## 47.1 这个接口是做什么的

**白话定义**：`export/department`（导出部门）让企业微信在后台把全部部门写进一个加密文件，下载、解密后得到一个 `department` 数组，每个部门一项。

**用在什么场景**：

| 场景 | 说明 |
|---|---|
| 第 46 章导出了成员，要把部门 ID 换成名称 | 先导出部门建字典，本章练习 1 |
| 定期备份组织架构 | 和第 46 章的成员导出一起跑，几个请求就完成 |
| 部门很多（几百上千个），要全部的名称和上级 | 逐个读要上千个请求，导出只要几个 |

**什么时候不该用它**：

| 情况 | 应该用什么 |
|---|---|
| 只要部门 ID 和上级（比如排组织架构树） | 第 25 章的 `department/simplelist`，一次请求，不用解密 |
| 只查一两个部门的名称 | 第 26 章的 `department/get` |
| 部门只有几十个 | 第 25、26 章逐个读就够了（47.2） |

## 47.2 原理：部门少时，逐个读就够了

第 46 章导出成员省请求，是因为人多。部门一般比人少得多，算一下两种做法的请求数：

![部门少时两种做法差不多，部门多时导出省请求](images/ch47-01-部门多少决定用哪种.png)

示例企业 4 个部门，两种做法都是 5 个请求（不含 gettoken）：逐个读是第 27 章实测的 `simplelist` 1 次 + `department/get` 4 次；导出是本章实测的提交 1 次 + 轮询 3 次 + 下载 1 次。逐个读还不用等任务、不用解密。

```mermaid
graph TB
    A["要部门名称"] --> B{"部门有几百个以上？<br/>或者要定期备份？"}
    B -- 是 --> C["本章：export/department<br/>只要自建应用的 Secret"]
    B -- 否 --> D["第 25、26 章逐个读<br/>不用轮询和解密"]
    C --> E["得到 ID → 名称字典"]
    D --> E
```

有一种情况导出更方便：你已经按第 46 章导出了成员，代码里本来就有导出和解密的流程，再导一次部门只多几行（练习 1）。

## 47.3 和第 46 章不同的地方

| 项目 | 第 46 章导出成员 | 本章导出部门 |
|---|---|---|
| 接口 | `export/simple_user`、`export/user` | `export/department` |
| 请求参数 | `encoding_aeskey`、`block_size` | 一样；`block_size` 是每个文件的**部门数**，范围 10⁴ ~ 10⁶ |
| 权限 | 只返回有权限的人 | 只返回有权限的部门（应用可见范围） |
| 文件里的数组 | `userlist` | `department` |
| 每项的字段 | 和 `user/simplelist`、`user/list` 一致 | 和 `department/list`（获取部门列表）一致 |
| 查结果、下载、解密 | `export/get_result`，AES-256-CBC | **完全一样** |

### 请求

```
POST https://qyapi.weixin.qq.com/cgi-bin/export/department?access_token=ACCESS_TOKEN
```

```json
{
  "encoding_aeskey": "IJUiXNpvGbODwKEBSEsAeOAPAhkqHqNCF6g19t9wfg2",
  "block_size": 1000000
}
```

参数的含义见第 46 章 46.5，返回同样是 `{"errcode":0,"errmsg":"ok","jobid":"…"}`。格式依据官方文档 [导出部门](https://developer.work.weixin.qq.com/document/path/94852)。

### 解密后的文件内容

```json
{
  "department": [
    { "id": 2, "name": "销售部", "name_en": "", "department_leader": ["zhangsan"], "parentid": 1, "order": 99999000 },
    { "id": 3, "name": "华东区", "name_en": "", "department_leader": ["wangwu"], "parentid": 1, "order": 99998000 }
  ]
}
```

| 字段 | 类型 | 说明 |
|---|---|---|
| id | 数字 | 部门 ID |
| name | 字符串 | 部门名称 |
| name_en | 字符串 | 英文名称，没设置时为空 |
| department_leader | 字符串数组 | 部门负责人的账号 |
| parentid | 数字 | 上级部门 ID。根部门的 parentid 模拟接口按 0 返回，真实企业 ⚠️ 未实机验证（第 25 章） |
| order | 数字 | 在上级部门里的排序值，越大越靠前 |

文档 [获取导出结果](https://developer.work.weixin.qq.com/document/path/94854) 说部门的字段和 [获取部门列表](https://developer.work.weixin.qq.com/document/path/90208) 一致，但它给的示例里只有 `id`、`name`、`name_en`、`parentid`、`order`，没有 `department_leader`。模拟接口按「和获取部门列表一致」带上了负责人。⚠️ 真实文件里有没有 `department_leader`，未核实，所以代码按「可能没有」写（47.4 拆解）。

## 47.4 第 1 步：导出全部部门

### 建项目

新建控制台项目 `Ch47Demo`，步骤和第 13 章 13.5 一样。⚠️ VS 界面操作未实机验证。

```
PS D:\wecom-study> dotnet new console -n Ch47Demo
```

### 代码

把第 46 章第 2 步的 `Program.cs` 复制过来，改三处：接口名、解析的数组名、最后的输出。完整代码：

```csharp
// Ch47Demo\Program.cs（第 1 步：导出全部部门。流程和第 46 章一样，只换接口和取的字段）
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 和第 46 章一样用自建应用的 Secret，只导出可见范围里的部门

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ① 生成 encoding_aeskey，提交任务
string aesKey = RandomNumberGenerator.GetString(
    "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789", 43);
var resp = await http.PostAsJsonAsync($"export/department?access_token={token}", new { encoding_aeskey = aesKey });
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

var depts = new List<JsonNode>();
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

    // ⑦ 和第 46 章唯一不同的地方：部门在 department 数组里，不是 userlist
    foreach (var d in JsonNode.Parse(json)!["department"]!.AsArray())
        depts.Add(d!);
}

// ⑧ 字段和 department/list 一样：id、name、parentid、order、department_leader
Console.WriteLine($"共 {depts.Count} 个部门：");
foreach (var d in depts)
{
    string leaders = string.Join("、", d["department_leader"]?.AsArray() ?? new JsonArray());
    Console.WriteLine($"{d["id"]}\t{d["name"]}\t上级 {d["parentid"]}\torder {d["order"]}\t负责人 {leaders}");
}
```

### 运行结果（模拟接口实测）

```
第 1 次查询：status = 0
第 2 次查询：status = 1
第 3 次查询：status = 2
密文 448 字节，去掉 22 字节补位，明文：
{"department":[{"id":1,"name":"示例科技有限公司","name_en":"","department_leader":[],"parentid":0,"order":100000000},{"id":2,"name":"销售部","name_en":"","department_leader":["zhangsan"],"parentid":1,"order":99999000},{"id":3,"name":"华东区","name_en":"","department_leader":["wangwu"],"parentid":1,"order":99998000},{"id":4,"name":"销售部","name_en":"","department_leader":[],"parentid":3,"order":99997000}]}
共 4 个部门：
1	示例科技有限公司	上级 0	order 100000000	负责人 
2	销售部	上级 1	order 99999000	负责人 zhangsan
3	华东区	上级 1	order 99998000	负责人 wangwu
4	销售部	上级 3	order 99997000	负责人 
```

模拟接口收到的请求依次是 `gettoken`、`export/department`、`export/get_result` 3 次、下载 1 次（`SHOWMOCK=1` 实测）。⚠️ 真实企业的成功输出未实机验证。

部门 2 和部门 4 都叫「销售部」，靠 `parentid` 才分得出来（第 28 章）。

### 拆解

只列和第 46 章第 2 步不同的地方：

| 代码 | 作用 |
|---|---|
| `export/department` | 换接口，请求体还是只有 `encoding_aeskey` |
| `JsonNode.Parse(json)!["department"]` | 部门在 `department` 数组里，不是 `userlist` |
| `d["department_leader"]?.AsArray() ?? new JsonArray()` | 文件里没有这个字段时，`d["department_leader"]` 是 null，`?.` 让整个表达式也是 null，`??` 换成空数组。这样不管真实文件里有没有负责人，程序都不出错 |
| 补位 22 | 这个文件补了 22 个字节，超过 16，用 `PaddingMode.PKCS7` 会报错（47.5 改坏 2） |

## 47.5 改坏一处试试

### 改坏 1：忘了改数组名

从第 46 章复制代码时，最容易漏改的是 `userlist`。把 `["department"]` 改回 `["userlist"]`，输出（模拟接口实测）：

```
密文 448 字节，去掉 22 字节补位，明文：
{"department":[{"id":1,"name":"示例科技有限公司", ……
Unhandled exception. System.NullReferenceException: Object reference not set to an instance of an object.
```

解密是成功的，明文也打印出来了，但文件里没有 `userlist`，`JsonNode` 取不存在的字段得到 null，`!` 只是告诉编译器「不会是 null」，运行时照样出错。看到这个异常，先对照明文里的字段名。

### 改坏 2：用 PKCS7 去补位

和第 46 章 46.10 改坏 1 一样，把解密换成 `aes.DecryptCbc(cipher, iv, PaddingMode.PKCS7)` 并去掉自己去补位的几行，输出（模拟接口实测）：

```
第 3 次查询：status = 2
Unhandled exception. System.Security.Cryptography.CryptographicException: Padding is invalid and cannot be removed.
```

部门文件补了 22 个字节。第 46 章导出成员时 `simple_user` 碰巧能用，到这里就出错了。

## 47.6 出错了怎么办

错误码和第 46 章 46.12 相同，这里只列本章实测过的和本章特有的：

| 现象或 errcode | 原因 | 处理办法 | 实测 |
|---|---|---|---|
| 40014 invalid access_token | token 不对 | 重新调 `gettoken` | ✅ 真实服务器（`export/department`） |
| 41001 access_token missing | 网址里没有 `access_token` | 检查拼写 | ✅ 真实服务器（`export/department`） |
| 48009 | 用了通讯录同步的 Secret，可信 IP 是新加的 | 换自建应用的 Secret | ⚠️ 未实测 |
| 部门比后台少 | 不在自建应用可见范围里的部门不导出 | 可见范围设成根部门 | ⚠️ 未实测（依据文档 94852 的权限说明） |
| `NullReferenceException` | 解析时用了 `userlist` | 改成 `department`（47.5 改坏 1） | 模拟接口 |
| `Padding is invalid and cannot be removed` | 用了 `PaddingMode.PKCS7` | 用 `PaddingMode.None` 自己去补位 | 模拟接口 |

---

## 🧱 类比

部门导出相当于把 SQL Server 里的 `Dept` 表整张 `bcp` 出来，再在本地 `BULK INSERT` 进一张临时表：

| 企业微信 | SQL Server |
|---|---|
| 第 25、26 章逐个读 | 先 `SELECT Id FROM Dept`，再按 Id 循环 `SELECT * FROM Dept WHERE Id = @id` |
| 本章导出 | `bcp Dept out` 一次导出整张表 |
| 练习 1 的「ID → 名称」字典 | 导进来的临时表，后面和成员表 JOIN |

表只有几行时，循环查也就几次；几百上千行时，`bcp` 才划算。

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 复制第 46 章的代码后报 `NullReferenceException` | 数组名还是 `userlist` | 改成 `department` |
| 两个部门同名，分不清 | 名称不唯一，只有 ID 唯一 | 用 `parentid` 拼完整路径（第 28 章） |
| 成员导出能解密，部门导出解密报错 | 补位超过 16，`PKCS7` 报错 | 自己去补位 |
| 为了几个部门写了一大段导出代码 | 部门少时逐个读更简单 | 先看 47.2 |

## 🎯 动手练习

### 练习 1：导出成员和部门，输出每个人的部门名称

在同一个程序里先导出部门，建「部门 ID → 名称」字典；再导出成员（`export/simple_user`），每人一行输出账号、姓名、部门名称，几个部门用顿号连起来。最后输出 `共 N 人，M 个部门`。

**验收标准**：

- 输出和第 27 章第 1 步的前三列一样，比如 `zhaoliu	赵六	华东区、销售部`；
- 输出 `共 5 人，4 个部门`；
- 程序只用了自建应用一个 Secret，没有调 `user/get`、`department/get`。

提示：导出要做两次，可以把第 46 章第 2 步的流程写成一个本地函数（写在顶级语句里的函数，第 27 章用过），参数是接口名和数组名。

卡住了看文末参考答案。

## 📌 一句话总结

导出部门和导出成员流程相同，只换接口和数组名；部门少时逐个读就够。

## 下一章

标签里有哪些人、哪些部门，也能导出。第 48 章讲 [导出标签成员](ch48-export-tag-members.md)：`export/taguser`。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：把第 46 章第 2 步「提交 → 轮询 → 下载 → 核对 → 解密 → 取数组」写成本地函数 `Export`，参数是接口名和数组名，返回数组里的每一项；出错时打印原因并返回 null。先导出部门建字典，再导出成员查字典。这和第 27 章的做法一样，只是数据来源从逐个读换成了导出。

```csharp
// Ch47Demo\Program.cs（练习参考答案：导出部门和成员，输出每个人的部门名称）
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 和第 46 章一样用自建应用的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// 要导出两次，把第 46 章第 2 步的流程写成本地函数：api 是接口名，listName 是文件里数组的名字
// 出错时打印原因，返回 null
async Task<List<JsonNode>?> Export(string api, string listName)
{
    string aesKey = RandomNumberGenerator.GetString(
        "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789", 43);
    var resp = await http.PostAsJsonAsync($"{api}?access_token={token}", new { encoding_aeskey = aesKey });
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
        foreach (var x in JsonNode.Parse(Encoding.UTF8.GetString(plain, 0, plain.Length - pad))![listName]!.AsArray())
            items.Add(x!);
    }
    return items;
}

// ① 先导出部门，建「部门 ID → 名称」字典（和第 26 章练习 1 的字典一样，只是来源换成了导出文件）
var depts = await Export("export/department", "department");
if (depts == null) return;
var deptNames = depts.ToDictionary(d => (int)d["id"]!, d => (string)d["name"]!);

// ② 再导出成员，部门 ID 查字典换成名称
var users = await Export("export/simple_user", "userlist");
if (users == null) return;
foreach (var u in users)
{
    var names = u["department"]!.AsArray().Select(x => deptNames.GetValueOrDefault((int)x!, $"部门{x}"));
    Console.WriteLine($"{u["userid"]}\t{u["name"]}\t{string.Join("、", names)}");
}
Console.WriteLine($"共 {users.Count} 人，{depts.Count} 个部门");
```

模拟接口实测输出：

```
zhangsan	张三	示例科技有限公司、销售部
lisi	李四	销售部
wangwu	王五	华东区
zhaoliu	赵六	华东区、销售部
sunqi	孙七	示例科技有限公司
共 5 人，4 个部门
```

模拟接口收到 11 个请求（`SHOWMOCK=1` 实测）：`gettoken` 1 次，部门和成员各是提交 1 次、轮询 3 次、下载 1 次。第 27 章拿到同样的结果用了 13 个请求、两个 Secret。人越多，差距越大。
