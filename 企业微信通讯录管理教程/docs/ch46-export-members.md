# 第 46 章 导出全部成员

> **先看这里：用哪个 Secret**
>
> 2022 年 8 月以后，「通讯录同步」的 Secret 从**新加的可信 IP** 调用时，「导出成员」「导出成员详情」「导出部门」三个接口都停用了（[通讯录同步接口调整](https://developer.work.weixin.qq.com/document/path/96079)，内容已转述）。这三个接口没有下线，**自建应用**的 Secret 仍然可以调用，导出的范围是应用的**可见范围**。本章（以及第 47 章）的代码全部用自建应用的 Secret，46.3 讲清楚依据。

## 这一章解决什么问题

第 27 章逐个读详情，2000 人要发 2000 多个请求。企业微信还提供另一种做法：**异步导出**。你提交一个导出任务，企业微信在后台把全部成员写进一个加密文件；你等任务完成，下载文件，在自己的电脑上解密，一次拿到所有人。这一章把整个流程从头到尾走一遍：提交任务、查询进度、下载、核对、解密、解析。

## 开始之前

- 前面几章你已经会了：
  - 第 14 章：读详情用**自建应用**的 Secret，应用只能读到**可见范围**里的人；
  - 第 27 章：用四个接口逐个读，拼出全员通讯录。27.9 预告过本章的导出；
  - 第 43–45 章：异步导入。提交任务拿到 `jobid`，再用 `batch/getresult` 查结果。本章的导出也是「提交任务 → 拿 jobid → 查结果」，只是方向反过来：数据从企业微信流到你这里。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：90 分钟。

本章的新概念有两个：**轮询**（polling，隔一会儿查一次任务状态，直到完成），**AES 解密**（用你自己生成的密钥把下载的文件还原成 JSON）。

---

## 46.1 这个功能是做什么的

**白话定义**：`export/simple_user`（导出成员）和 `export/user`（导出成员详情）让企业微信在后台生成一个包含全部成员的加密文件。你用 `export/get_result`（获取导出结果）查到文件的下载地址，下载后自己解密。

**用在什么场景**：

| 场景 | 为什么用导出 |
|---|---|
| 每天夜里做一次全量备份 | 请求次数只有几个，不受人数影响 |
| 企业上万人，要和人事系统全量核对 | 逐个读要上万个请求，导出只要几个 |
| 一次要拿全部人的职务、状态等详情 | `export/user` 一个文件给齐，不用一个个 `user/get` |

**什么时候不该用它**：

| 情况 | 应该用什么 |
|---|---|
| 只查一两个人 | 第 14 章的 `user/get` |
| 只要账号列表 | 第 13 章的 `user/list_id`，一次请求，不用解密 |
| 2000 人以内，想马上出结果、自己控制每一列 | 第 27 章逐个读（46.11 对比两种做法） |
| 要的是部门名称、标签成员 | 第 47 章导出部门、第 48 章导出标签成员 |

## 46.2 原理：提交、等待、下载、解密

导出分成四步。前两步和第 43 章的异步导入很像，后两步是新的：

![异步导出：提交、等待、下载、解密](images/ch46-01-导出的四步.png)

为什么要加密？第 3 步的下载地址**不需要 access_token**，谁拿到链接都能下载。所以企业微信用你在第 1 步交给它的密钥把文件加密，文件就算被别人下载了也读不出内容。密钥是你自己生成的，每次导出换一个。

程序的流程：

```mermaid
graph TB
    A["生成 encoding_aeskey<br/>43 个字母数字"] --> B["POST export/simple_user<br/>拿到 jobid"]
    B --> C["等 1 秒<br/>GET export/get_result"]
    C --> D{"status 是几？"}
    D -- "0 未处理、1 处理中" --> C
    D -- "3 失败" --> E["报告失败<br/>重新提交"]
    D -- "2 完成" --> F["data_list 里每个文件<br/>下载、核对 size 和 md5"]
    F --> G["AES-256-CBC 解密<br/>去掉补位"]
    G --> H["解析 JSON<br/>取出 userlist"]
```

## 46.3 用哪个 Secret，能导出哪些人

我核对了四份官方文档（内容已转述）：

| 文档 | 说了什么 |
|---|---|
| [通讯录同步接口调整](https://developer.work.weixin.qq.com/document/path/96079) | 通讯录同步的 Secret 停用的 8 个接口里有「导出成员、导出成员详情、导出部门」，影响新的 IP（过去 90 天通讯录同步没用过的 IP）。调整**不涉及自建应用**，自建应用可以继续按原来的方式调用查询接口 |
| [异步导出接口概述](https://developer.work.weixin.qq.com/document/path/94850) | 2022 年 6 月 20 日以后新建的自建应用调导出接口，不再返回头像、性别、手机、邮箱、企业邮箱、员工个人二维码、地址 |
| [导出成员](https://developer.work.weixin.qq.com/document/path/94849)、[导出成员详情](https://developer.work.weixin.qq.com/document/path/94851) | 权限说明：只返回有权限的人员 |
| [获取导出结果](https://developer.work.weixin.qq.com/document/path/94854) | 查结果的调用身份要和提交任务的一致 |

合起来：

| 用哪个 Secret | 能不能导出 | 导出哪些人 | 能拿到的字段 |
|---|---|---|---|
| 通讯录同步，可信 IP 是新加的 | 不能，返回 48009（⚠️ 未实测，错误码按全局错误码 90313 的说明） | | |
| 通讯录同步，2022-08-15 前就在用的 IP | 暂时能（官方说以后会另行通知调整） | ⚠️ 未核实 | ⚠️ 未核实 |
| 自建应用，2022-06-20 前创建 | 能 | 应用**可见范围**里的人 | 全部字段 |
| 自建应用，2022-06-20 后创建 | 能 | 应用**可见范围**里的人 | `export/user` 不给手机、邮箱、性别等（46.9 用模拟接口演示） |

所以本章用**自建应用的 Secret**，可见范围设成根部门（公司名），就能导出全公司。设置方法见[第 4A 章](ch04A-app-secret.md)（⚠️ 后台操作未实机验证）。还有两点：

- 提交任务和查结果要用**同一个应用**的 access_token。程序里只取一个 token，自然满足。
- 不在可见范围里的人不会报错，只是不出现在文件里。导出后人数比后台少，先查可见范围。

## 46.4 export/simple_user 和 export/user 的区别

两个接口的参数一样，流程一样，差在文件里每个人有哪些字段：

| 对比项 | export/simple_user（导出成员） | export/user（导出成员详情） |
|---|---|---|
| 每个人的字段 | `userid`、`name`、`department`（部门 ID 数组） | 和「获取部门成员详情」一样：职务、手机、性别、邮箱、状态、排序、是否负责人等 |
| 和哪个接口一致（文档 94854） | `user/simplelist`（获取部门成员） | `user/list`（获取部门成员详情） |
| 2022-06-20 后新建的自建应用 | 不受影响 | 敏感字段不返回 |
| 本章实测的文件大小（5 人） | 288 字节 | 1920 字节 |
| 适合 | 只要账号、姓名、部门，比如统计人数 | 要职务、状态、手机号，比如通讯录备份 |

`department` 都只有部门 ID，部门名称要用第 47 章的导出部门来换。

## 46.5 接口的原始格式

### 提交导出任务

```
POST https://qyapi.weixin.qq.com/cgi-bin/export/simple_user?access_token=ACCESS_TOKEN
POST https://qyapi.weixin.qq.com/cgi-bin/export/user?access_token=ACCESS_TOKEN
```

请求体（JSON）：

```json
{
  "encoding_aeskey": "IJUiXNpvGbODwKEBSEsAeOAPAhkqHqNCF6g19t9wfg2",
  "block_size": 1000000
}
```

| 参数 | 位置 | 必填 | 说明 |
|---|---|---|---|
| access_token | 网址 | 是 | 自建应用的 Secret 换来的（46.3） |
| encoding_aeskey | 请求体 | 是 | 你生成的密钥。**固定 43 个字符**，只能用 a-z、A-Z、0-9 这 62 个字符。它是 AESKey 的 Base64 编码，解码后是 32 字节（46.6） |
| block_size | 请求体 | 否 | 每个文件最多放多少人，范围 10⁴ ~ 10⁶，默认 10⁶。本教程不填 |

返回：

```json
{ "errcode": 0, "errmsg": "ok", "jobid": "jobid_xxxxxxxxx" }
```

| 字段 | 说明 |
|---|---|
| jobid | 任务 ID，用它查导出结果 |

格式依据官方文档 [导出成员](https://developer.work.weixin.qq.com/document/path/94849)、[导出成员详情](https://developer.work.weixin.qq.com/document/path/94851)。

**block_size 和 2000 人的企业**：最小值是 1 万，所以 2000 人的企业不管填多少，都只会有一个文件。但 `data_list` 是数组，代码还是要把每个文件都读一遍（46.10 改坏 2 演示只读第一个会怎样）。

### 查询导出结果

```
GET https://qyapi.weixin.qq.com/cgi-bin/export/get_result?access_token=ACCESS_TOKEN&jobid=JOBID
```

| 参数 | 位置 | 必填 | 说明 |
|---|---|---|---|
| access_token | 网址 | 是 | 和提交任务时**同一个应用**的 token |
| jobid | 网址 | 是 | 提交任务时返回的 |

返回：

```json
{
  "errcode": 0,
  "errmsg": "ok",
  "status": 2,
  "data_list": [
    { "url": "https://xxxxx", "size": 288, "md5": "c271cec6fe9a00b8c5c773866215bbe2" }
  ]
}
```

| 字段 | 类型 | 说明 |
|---|---|---|
| status | 数字 | 任务状态：`0` 未处理，`1` 处理中，`2` 完成，`3` 异常失败 |
| data_list | 数组 | 数据文件列表，完成后才有内容 |
| data_list[].url | 字符串 | 下载地址，**2 小时内有效**，支持用 Range 请求头分段下载 |
| data_list[].size | 数字 | **密文**的大小（字节） |
| data_list[].md5 | 字符串 | **密文**的 md5 |

格式依据官方文档 [获取导出结果](https://developer.work.weixin.qq.com/document/path/94854)。

文档没有写任务多久能完成、多久查一次合适。本章每秒查一次，最多查 30 次。⚠️ 真实企业里导出要多久未实测。

企业微信还可以在任务完成时主动通知你（[导出任务完成通知](https://developer.work.weixin.qq.com/document/path/94946)，事件 `batch_job_result`），但要先给应用配置接收事件的服务器，本教程不用，用轮询代替。

### 解密后的文件内容

```json
{
  "userlist": [
    { "userid": "zhangsan", "name": "张三", "department": [1, 2] },
    { "userid": "lisi", "name": "李四", "department": [2] }
  ]
}
```

`export/simple_user` 和 `export/user` 的文件都是一个 `userlist` 数组，差别只在每个人的字段（46.4）。

## 46.6 原理：密钥、IV 和补位

官方文档对加密方式写了四点（[导出成员](https://developer.work.weixin.qq.com/document/path/94849)，内容已转述）：

| 项目 | 文档的规定 | C# 里怎么写 |
|---|---|---|
| 密钥 | AESKey = Base64 解码(encoding_aeskey + "=")，32 字节 | `Convert.FromBase64String(aesKey + "=")` |
| 算法 | AES-256-CBC | `Aes.Create()` 加 `DecryptCbc` |
| 初始向量 IV | 16 字节，取 AESKey 的前 16 字节 | `key[..16]` |
| 填充 | PKCS#7，**补到 32 字节的倍数** | `PaddingMode.None`，自己去掉补位 |

先看密钥和 IV 怎样得到：

![一个 encoding_aeskey，变出密钥和 IV](images/ch46-02-密钥和IV从哪来.png)

几个术语：

- **AES**（Advanced Encryption Standard，高级加密标准）：加密和解密用同一个密钥的算法。密钥 32 字节时叫 AES-256。
- **CBC**（Cipher Block Chaining，密码块链接）：数据按 16 字节一块加密，每一块和前一块的密文混在一起。第一块没有前一块，用 **IV**（Initialization Vector，初始向量）代替。
- **补位**（padding）：AES 只能处理整块的数据，最后不够一块就补上几个字节。PKCS#7 的规则是：补 N 个字节，每个字节的值都是 N。解密后看最后一个字节是几，就去掉几个。

**为什么 43 个字符**：32 字节用 Base64 编码是 44 个字符，最后一个是 `=`。企业微信让你去掉 `=` 只传 43 个，解码时再加回来。生成时只用字母和数字，是文档的要求；本章用 `RandomNumberGenerator.GetString` 从 62 个字符里随机取 43 个（46.7）。随机取的字符串当 Base64 解码时，最后一个字符的低位不一定是 0，`Convert.FromBase64String` 不检查这一点，照样得到 32 字节，本章程序多次运行都正常解密（模拟接口实测）。

**补位为什么要自己去**：大多数 AES 用法补到 16 字节的倍数，企业微信补到 32 字节的倍数，补位值可能是 1 到 32。.NET 的 `PaddingMode.PKCS7` 按 16 字节的块检查，补位值超过 16 就报错：

![数据补到 32 字节的倍数，.NET 的 PKCS7 只认 16 以内](images/ch46-03-补到32字节的倍数.png)

所以解密时用 `PaddingMode.None`（不处理补位），再自己读最后一个字节、去掉相应的字节数。这个坑很隐蔽：补位值在 16 以内时用 `PKCS7` 也不报错，换一批数据才出错（46.10 改坏 1 实测）。

**解密后是什么**：文档给出的数据格式就是 46.5 的 JSON，本章按「去掉补位后就是 UTF-8 的 JSON」处理。⚠️ 模拟接口按这个格式生成文件；真实企业的文件里明文前后有没有别的字节，未实机验证。如果你在真实企业里解出来的开头不是 `{`，把前几十个字节用十六进制打印出来看。

## 46.7 第 1 步：提交任务，看任务状态怎样变化

先不下载，只提交任务、查询状态，把每次的原始 JSON 打印出来。

### 建项目

新建控制台项目 `Ch46Demo`，步骤和第 13 章 13.5 一样。⚠️ VS 界面操作未实机验证。

```
PS D:\wecom-study> dotnet new console -n Ch46Demo
```

### 代码

`Program.cs` 整个替换成下面的代码，换成你的企业 ID 和**自建应用的 Secret**：

```csharp
// Ch46Demo\Program.cs（第 1 步：提交导出任务，查询任务状态）
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 导出接口用自建应用的 Secret（46.3）；通讯录同步的 Secret 从新加的 IP 调不了

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ① 生成 encoding_aeskey：43 个字符，只能用大小写字母和数字。每次导出都现生成一个
string aesKey = RandomNumberGenerator.GetString(
    "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789", 43);
Console.WriteLine($"encoding_aeskey：{aesKey}");

// ② 提交导出任务。企业微信马上返回 jobid，文件在后台慢慢生成
var resp = await http.PostAsJsonAsync($"export/simple_user?access_token={token}", new { encoding_aeskey = aesKey });
var job = await resp.Content.ReadFromJsonAsync<JsonNode>();
Console.WriteLine(job!.ToJsonString());
if ((int)job["errcode"]! != 0) return;
string jobId = (string)job["jobid"]!;

// ③ 每秒查一次任务状态，status 是 2（完成）或 3（失败）就停，最多查 30 次
for (int i = 1; i <= 30; i++)
{
    await Task.Delay(1000);
    var result = await http.GetFromJsonAsync<JsonNode>($"export/get_result?access_token={token}&jobid={jobId}");
    Console.WriteLine($"第 {i} 次查询：{result!.ToJsonString()}");
    if ((int)result["errcode"]! != 0) return;

    int status = (int)result["status"]!;
    if (status == 2 || status == 3) break;
}
```

### 运行

```
PS D:\wecom-study\Ch46Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
encoding_aeskey：VkI1epPq76HXocmBZN3ABdhwUna7UlHQWXToK5se3dV
{"errcode":0,"errmsg":"ok","jobid":"jobid_MOCK0001_export_simple_user"}
第 1 次查询：{"errcode":0,"errmsg":"ok","status":0,"data_list":[]}
第 2 次查询：{"errcode":0,"errmsg":"ok","status":1,"data_list":[]}
第 3 次查询：{"errcode":0,"errmsg":"ok","status":2,"data_list":[{"url":"http://127.0.0.1:18230/mock_cdn/export?jobid=jobid_MOCK0001_export_simple_user\u0026part=1","size":288,"md5":"c271cec6fe9a00b8c5c773866215bbe2"}]}
```

密钥每次运行都不一样。模拟接口的任务第 1 次查是 0（未处理），第 2 次是 1（处理中），第 3 次完成；`url` 指向模拟接口自己。⚠️ 真实企业要查几次才完成、`url` 是什么样的网址，未实机验证。

模拟接口收到的请求（`SHOWMOCK=1` 实测，access_token 省略）：

```
GET  gettoken
POST export/simple_user {"encoding_aeskey":"VkI1epPq76HXocmBZN3ABdhwUna7UlHQWXToK5se3dV"}
GET  export/get_result?jobid=jobid_MOCK0001_export_simple_user
GET  export/get_result?jobid=jobid_MOCK0001_export_simple_user
GET  export/get_result?jobid=jobid_MOCK0001_export_simple_user
```

### 拆解

| 代码 | 作用 |
|---|---|
| `RandomNumberGenerator.GetString(字符表, 43)` | 从字符表里随机取 43 个字符（.NET 8 起有这个方法）。`RandomNumberGenerator` 是加密用的随机数，不要用 `new Random()`，它生成的序列可以被猜出来 |
| `new { encoding_aeskey = aesKey }` | 请求体只有密钥，`block_size` 不填用默认值 |
| `await Task.Delay(1000)` | 每次查询前等 1 秒。不等的话，几毫秒内连查 30 次，任务还没开始就查完了 |
| `status == 2 \|\| status == 3` | 完成或失败都不用再查；0 和 1 继续等 |
| `\u0026` | 网址里的 `&`。`ToJsonString()` 打印时把 `&` 转义成了 `\u0026`，用 `(string)` 取值时得到的是真正的 `&`，不用处理 |

## 46.8 第 2 步：下载、核对、解密，取出全部成员

在第 1 步的基础上，完成后下载每个文件，核对大小和 md5，解密，解析成 JSON。

`Program.cs` 整个替换成：

```csharp
// Ch46Demo\Program.cs（第 2 步：等任务完成，下载、解密，取出全部成员）
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 导出接口用自建应用的 Secret（46.3）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ① 生成 encoding_aeskey，提交任务
string aesKey = RandomNumberGenerator.GetString(
    "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789", 43);
var resp = await http.PostAsJsonAsync($"export/simple_user?access_token={token}", new { encoding_aeskey = aesKey });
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

var users = new List<JsonNode>();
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

    // ⑦ 明文是 JSON，成员在 userlist 里。文件可能有好几个，每个都要读
    foreach (var u in JsonNode.Parse(json)!["userlist"]!.AsArray())
        users.Add(u!);
}

Console.WriteLine($"共 {users.Count} 人：");
foreach (var u in users)
    Console.WriteLine($"{u["userid"]}\t{u["name"]}\t部门 {string.Join("、", u["department"]!.AsArray())}");
```

### 运行结果（模拟接口实测）

```
第 1 次查询：status = 0
第 2 次查询：status = 1
第 3 次查询：status = 2
密文 288 字节，去掉 5 字节补位，明文：
{"userlist":[{"userid":"zhangsan","name":"张三","department":[1,2]},{"userid":"lisi","name":"李四","department":[2]},{"userid":"wangwu","name":"王五","department":[3]},{"userid":"zhaoliu","name":"赵六","department":[3,4]},{"userid":"sunqi","name":"孙七","department":[1]}]}
共 5 人：
zhangsan	张三	部门 1、2
lisi	李四	部门 2
wangwu	王五	部门 3
zhaoliu	赵六	部门 3、4
sunqi	孙七	部门 1
```

⚠️ 真实企业的成功输出未实机验证。

和第 13 章不同，这里每个人只出现一次：导出文件里是「人」，一个人在几个部门写在他自己的 `department` 数组里，不用去重。

### 拆解

| 代码 | 作用 |
|---|---|
| 循环外的 `JsonNode? result` | 循环结束后还要用最后一次的结果，所以声明在循环外 |
| `if ((int)result!["status"]! != 2)` | 查满 30 次还没完成时走到这里。任务没有丢，`jobid` 还能接着查 |
| `Convert.FromBase64String(aesKey + "=")` | 46.6 的规则：补一个 `=` 再解码，得到 32 字节 |
| `key[..16]` | C# 的范围写法，取前 16 个字节当 IV |
| `http.GetByteArrayAsync(url)` | 下载成字节数组。`url` 是完整网址，`HttpClient` 会忽略 `BaseAddress`，直接用它 |
| `MD5.HashData(cipher)` | 算下载内容的 md5。文档说 `size`、`md5` 都按**密文**算，所以在解密前核对 |
| `Convert.ToHexString(...)`、`OrdinalIgnoreCase` | `ToHexString` 输出大写，文档没说 `md5` 是大写还是小写，比较时忽略大小写 |
| `aes.DecryptCbc(cipher, iv, PaddingMode.None)` | 解密，补位留着不动 |
| `int pad = plain[^1]` | 最后一个字节就是补了几个字节。不在 1～32 之间，说明密钥不对，解出来的是乱码 |
| `Encoding.UTF8.GetString(plain, 0, plain.Length - pad)` | 去掉补位，按 UTF-8 转成字符串 |
| `users.Add(u!)` | 几个文件的成员放进同一个列表 |

## 46.9 第 3 步：换成 export/user，导出详情

只改两处：接口换成 `export/user`，输出职务、手机号、状态。明文太长，不再整段打印。

`Program.cs` 整个替换成：

```csharp
// Ch46Demo\Program.cs（第 3 步：换成 export/user，导出成员详情）
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 导出接口用自建应用的 Secret（46.3）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ① 生成 encoding_aeskey，提交任务
string aesKey = RandomNumberGenerator.GetString(
    "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789", 43);
var resp = await http.PostAsJsonAsync($"export/user?access_token={token}", new { encoding_aeskey = aesKey });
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

var users = new List<JsonNode>();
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
    Console.WriteLine($"密文 {cipher.Length} 字节，去掉 {pad} 字节补位，明文 {json.Length} 个字符");

    // ⑦ 明文是 JSON，成员在 userlist 里。文件可能有好几个，每个都要读
    foreach (var u in JsonNode.Parse(json)!["userlist"]!.AsArray())
        users.Add(u!);
}

// ⑧ 详情里的字段和 user/get 基本一样。新建的自建应用拿不到手机号，用 ?? 兜底
Console.WriteLine($"共 {users.Count} 人：");
foreach (var u in users)
    Console.WriteLine($"{u["userid"]}\t{u["name"]}\t{u["position"]}\t{(string?)u["mobile"] ?? "（无手机号）"}\tstatus {u["status"]}");
```

### 运行结果（模拟接口实测）

```
第 1 次查询：status = 0
第 2 次查询：status = 1
第 3 次查询：status = 2
密文 1920 字节，去掉 25 字节补位，明文 1839 个字符
共 5 人：
zhangsan	张三	销售经理	13800000001	status 1
lisi	李四	销售员	13800000002	status 4
wangwu	王五	区域经理	13800000003	status 1
zhaoliu	赵六	销售员	13800000004	status 1
sunqi	孙七	行政专员	13800000005	status 1
```

`1839 个字符` 是字符串的长度，中文一个字算一个字符；明文是 1895 个字节（1920 − 25），中文在 UTF-8 里占 3 个字节，所以两个数不一样。

### 自建应用是 2022-06-20 以后创建的

让模拟接口去掉敏感字段（`MOCK_SENSITIVE_HIDDEN=1`，模拟文档 94850 说的情况），同一个程序输出（模拟接口实测）：

```
共 5 人：
zhangsan	张三	销售经理	（无手机号）	status 1
lisi	李四	销售员	（无手机号）	status 4
wangwu	王五	区域经理	（无手机号）	status 1
zhaoliu	赵六	销售员	（无手机号）	status 1
sunqi	孙七	行政专员	（无手机号）	status 1
```

模拟接口是「不返回 `mobile` 字段」，代码用 `?? "（无手机号）"` 兜底。⚠️ 真实服务器是不返回这个字段，还是返回空字符串，未核实；两种情况这段代码都不会出错（空字符串时显示空白）。

## 46.10 改坏一处试试

### 改坏 1：用 .NET 自带的 PKCS7 去补位

很多 AES 示例代码是这样写的，看起来更简单：

```csharp
byte[] plain = aes.DecryptCbc(cipher, iv, PaddingMode.PKCS7);
string json = Encoding.UTF8.GetString(plain);
```

在第 2 步（`export/simple_user`）里这样改，输出和原来完全一样，补位是 5，没出问题（模拟接口实测）。同样改第 3 步（`export/user`），输出（模拟接口实测）：

```
第 3 次查询：status = 2
Unhandled exception. System.Security.Cryptography.CryptographicException: Padding is invalid and cannot be removed.
   at System.Security.Cryptography.SymmetricPadding.GetPaddingLength(ReadOnlySpan`1 block, PaddingMode paddingMode, Int32 blockSize)
   ……
```

这个文件补了 25 个字节，超过了 .NET 认的 16（46.6）。同一段解密代码，导出 A 能用、导出 B 报错；同一个接口，人数变了，补位值跟着变，昨天能用今天就可能报错。用 `PaddingMode.None` 自己去补位，这个问题就没有了。

### 改坏 2：只读第一个文件

把 `foreach (var file in result["data_list"]!.AsArray())` 改成只读第一个：

```csharp
foreach (var file in result["data_list"]!.AsArray().Take(1))
```

示例企业只有 5 个人，正常情况下只有一个文件，看不出问题。让模拟接口每个文件最多放 2 个人（`MOCK_EXPORT_BLOCK=2`，模拟大企业分成几个文件），**不改代码**时输出（模拟接口实测）：

```
密文 128 字节，去掉 6 字节补位，明文：
{"userlist":[{"userid":"zhangsan","name":"张三","department":[1,2]},{"userid":"lisi","name":"李四","department":[2]}]}
密文 128 字节，去掉 5 字节补位，明文：
{"userlist":[{"userid":"wangwu","name":"王五","department":[3]},{"userid":"zhaoliu","name":"赵六","department":[3,4]}]}
密文 96 字节，去掉 30 字节补位，明文：
{"userlist":[{"userid":"sunqi","name":"孙七","department":[1]}]}
共 5 人：
……
```

三个文件，合起来 5 人。改成 `Take(1)` 以后：

```
共 2 人：
zhangsan	张三	部门 1、2
lisi	李四	部门 2
```

少了 3 个人，程序却没有任何提示。注意第三个文件补了 30 个字节，用改坏 1 的写法也会报错。

### 改坏 3：不等任务完成

把轮询改成「提交后马上查一次」：循环只跑 1 次，删掉 `await Task.Delay(1000);` 和循环后检查 `status` 的那一行。编译时多一条 `CS8602` 警告（`result` 可能为 null），运行输出（模拟接口实测）：

```
第 1 次查询：status = 0
共 0 人：
```

任务还没处理，`data_list` 是空数组，程序以为「企业里没有人」。所以一定要等到 `status` 是 2 再读 `data_list`。

### 顺便试试：用 Base64 直接生成密钥

把生成密钥的那两行换成：

```csharp
string aesKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
```

运行第 1 步，输出（模拟接口实测）：

```
encoding_aeskey：yam7mABYJFx3sQVvuuwaKqVvjy+4Q95wrbP8iRm3Vis=
{"errcode":40058,"errmsg":"invalid encoding_aeskey, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40058"}
```

这个密钥有 44 个字符，末尾带 `=`，中间还有 `+`，不符合「43 个字母数字」。⚠️ 真实服务器遇到这种密钥返回哪个错误码，未核实；40058 是模拟接口按全局错误码「不合法的参数」定的。

## 46.11 和第 27 章的逐个读比，什么时候用导出

本章第 2 步，模拟接口收到的请求（`SHOWMOCK=1` 实测，access_token 省略）：

```
GET  gettoken
POST export/simple_user
GET  export/get_result?jobid=…（3 次）
GET  下载地址（data_list 里的 url）
```

一共 6 个请求，人数再多也只多轮询的次数。第 27 章读同样 5 个人要 13 个请求，2000 人要 2104 个。

| 对比项 | 第 27 章：逐个读 | 本章：导出 |
|---|---|---|
| 请求次数 | 约 人数 + 部门数 | 提交 1 次 + 轮询几次 + 下载（2000 人以内 1 个文件） |
| 用到的 Secret | 通讯录同步取 ID，自建应用读详情，两个 token | 只要自建应用一个 |
| 等多久 | 人少时几秒；2000 人按 27.6 的估算几分钟 | 要等后台任务完成，⚠️ 真实企业要多久未实测 |
| 代码量 | 都是学过的接口 | 多出轮询、下载、核对、解密 |
| 一个人读失败 | 只少这个人，失败名单写清原因 | 整个任务成功或失败（status 3） |
| 部门名称 | 当场拼好 | 只有部门 ID，要再导出部门（第 47 章） |
| 频率限制 | 2000 次 `user/get`，和企业里其他程序一起算 | 几乎碰不到 |

怎么选：

| 你的情况 | 用哪种 |
|---|---|
| 2000 人以内，偶尔导一次，想马上看到结果 | 第 27 章，代码简单，失败的人能单独重读 |
| 定时备份，或者人数上万 | 本章的导出 |
| 只要账号 | 都不用，第 13 章的 `user/list_id` 一次就够 |

两种做法拿到的人都受自建应用可见范围的限制，敏感字段也受同样的规则限制（第 14 章 14.2），在这两点上没有差别。

## 46.12 出错了怎么办

| 现象或 errcode | 出在哪一步 | 原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40013 invalid corpid | gettoken | 企业 ID 填错 | 到「我的企业」复制企业 ID | ✅ 真实服务器 |
| 40014 invalid access_token | 提交任务、查结果 | token 不对 | 重新调 `gettoken` | ✅ 真实服务器（四个导出接口和 `export/get_result` 都试过） |
| 41001 access_token missing | 提交任务、查结果 | 网址里没有 `access_token` | 检查拼写。`get_result` 出错时返回里也带 `"data_list":[]`，所以先判断 `errcode` | ✅ 真实服务器 |
| 48009 | 提交任务 | 用了通讯录同步的 Secret，可信 IP 是新加的 | 换成自建应用的 Secret（46.3） | ⚠️ 未实测 |
| 60020 | 提交任务 | 电脑的公网 IP 不在自建应用的可信 IP 里 | 在应用详情页添加（第 14 章 14.2） | ⚠️ 未实测 |
| encoding_aeskey 格式错误 | 提交任务 | 不是 43 个字母数字 | 用 46.7 的写法生成 | 模拟接口返回 40058，⚠️ 真实错误码未核实 |
| jobid 不对 | 查结果 | jobid 抄错，或换了应用的 token | 用提交时返回的 jobid 和同一个 token | 模拟接口返回 40088（全局错误码「jobid不存在」），⚠️ 真实错误码未核实 |
| status 3 | 查结果 | 导出任务异常失败 | 重新提交一次 | 模拟接口（`MOCK_EXPORT_FAIL=1`），⚠️ 真实企业里什么情况会失败未核实 |
| 查满 30 次还没完成 | 查结果 | 人多，后台还在生成 | 加大次数，或稍后用同一个 jobid 再查 | ⚠️ 未实测 |
| 文件不完整 | 下载 | 网络中断，size 或 md5 对不上 | 重新下载；`url` 2 小时内有效 | ⚠️ 未实测 |
| 下载报 403、404 之类 | 下载 | 超过 2 小时，链接失效 | 重新提交任务 | ⚠️ 未实测（模拟接口没有实现有效期） |
| `Padding is invalid and cannot be removed` | 解密 | 用了 `PaddingMode.PKCS7` | 用 `PaddingMode.None` 自己去补位（46.10 改坏 1） | 模拟接口 |
| 「解密结果不对，检查 encoding_aeskey」 | 解密 | 解密用的密钥和提交时的不是同一个 | 同一个程序里生成、提交、解密都用同一个变量 | 模拟接口（解密前换一个密钥，连续 3 次都走到这一行） |

---

## 🧱 类比

导出很像在 SQL Server 里用 SQL Agent 跑一个导出作业，再到共享目录取文件：

| 企业微信 | SQL Server 里的对应做法 |
|---|---|
| `export/simple_user` 提交任务 | `sp_start_job` 启动一个导出作业，马上返回，不等它跑完 |
| `jobid` | 作业的运行 ID |
| `export/get_result` 轮询 | 隔一会儿查 `msdb.dbo.sysjobactivity`，看作业跑完没有 |
| `data_list[].url` | 作业写到共享目录里的 .bak 或 .csv 文件 |
| `encoding_aeskey` | 备份时指定的加密密码（`WITH ENCRYPTION`），还原时要用同一个 |

第 27 章的逐个读，相当于程序里写循环，一行一行 `SELECT`。数据少时循环更直接，数据多时作业更省事。

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 解密时而成功时而报 `Padding is invalid` | 企业微信补到 32 字节的倍数，补位值超过 16 时 .NET 的 PKCS7 报错 | `PaddingMode.None`，自己去补位 |
| 导出的人数比后台少 | 不在自建应用可见范围里的人不导出，也不报错 | 可见范围设成根部门 |
| 企业变大以后少了一批人 | 只读了 `data_list` 的第一个文件 | `foreach` 读全部文件 |
| 「共 0 人」 | 没等到 `status` 是 2 就读了 `data_list` | 轮询到完成再读 |
| 导出的详情里手机号、邮箱全是空的 | 自建应用是 2022-06-20 以后创建的 | 服务端拿不到，见第 14 章 14.2 |
| 用通讯录同步的 Secret 报 48009 | 新加的 IP 不能用通讯录同步导出 | 换自建应用的 Secret |

## 🎯 动手练习

### 练习 1：按部门统计人数

在第 2 步的基础上改：不打印明文和成员列表，改成输出每个部门的人数，按部门 ID 从小到大，格式 `部门 1：2 人`，最后一行输出 `合计 N 人次，M 人`。

**验收标准**：

- 每个部门一行；
- 在两个部门的人，两个部门都算上；
- 合计的人次等于第 13 章第 2 步的「记录共 7 条」，人数等于 5。

### 练习 2：找出还没激活的成员

用 `export/user`，找出 `status` 是 4（未激活）的人，输出 `共 N 人，未激活 M 人：`，再逐行输出账号、姓名、职务。

**验收标准**：

- 示例企业输出 `共 5 人，未激活 1 人：`，下一行是李四；
- 程序里只调了一次导出，没有逐个 `user/get`。

卡住了看文末参考答案。

## 📌 一句话总结

提交拿 jobid，轮询到 status 2，下载每个文件，用自己的密钥解密，补位自己去。

## 下一章

成员导出了，部门名称还没有。第 47 章讲 [导出全部部门](ch47-export-departments.md)：用 `export/department` 导出，流程和解密代码都沿用本章。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：导出、解密的部分和第 2 步一样。每个人的 `department` 数组里有几个 ID，就给这几个部门各加一人，用 `SelectMany` 把所有人的部门 ID 摊平成一个序列，再 `GroupBy`。

```csharp
// Ch46Demo\Program.cs（练习 1 参考答案：按部门统计人数）
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 导出接口用自建应用的 Secret（46.3）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ① 生成 encoding_aeskey，提交任务
string aesKey = RandomNumberGenerator.GetString(
    "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789", 43);
var resp = await http.PostAsJsonAsync($"export/simple_user?access_token={token}", new { encoding_aeskey = aesKey });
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
    if (status == 2) break;
    if (status == 3) { Console.WriteLine("导出任务失败，重新提交一次"); return; }
}
if ((int)result!["status"]! != 2) { Console.WriteLine("30 秒内没有完成，稍后用同一个 jobid 再查"); return; }

// ③ AESKey = Base64 解码(encoding_aeskey + "=")，得到 32 字节；IV 是它的前 16 字节
byte[] key = Convert.FromBase64String(aesKey + "=");
byte[] iv = key[..16];
using var aes = Aes.Create();
aes.Key = key;

var users = new List<JsonNode>();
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

    // ⑦ 明文是 JSON，成员在 userlist 里。文件可能有好几个，每个都要读
    foreach (var u in JsonNode.Parse(json)!["userlist"]!.AsArray())
        users.Add(u!);
}

// 一个人在几个部门，department 数组里就有几个 ID，每个部门都要算上他
var counts = users.SelectMany(u => u["department"]!.AsArray().Select(d => (int)d!))
    .GroupBy(id => id)
    .OrderBy(g => g.Key)
    .ToList();
foreach (var g in counts)
    Console.WriteLine($"部门 {g.Key}：{g.Count()} 人");
Console.WriteLine($"合计 {counts.Sum(g => g.Count())} 人次，{users.Count} 人");
```

模拟接口实测输出：

```
部门 1：2 人
部门 2：2 人
部门 3：2 人
部门 4：1 人
合计 7 人次，5 人
```

结果和第 13 章练习 1 一样，那一章靠 `user/list_id` 的「人-部门」记录，这一章靠每个人的 `department` 数组。

### 练习 2 参考答案

思路：换成 `export/user`，因为 `status` 只在详情里有；解密后用 `Where` 筛出 `status` 是 4 的人。

```csharp
// Ch46Demo\Program.cs（练习 2 参考答案：找出还没激活的成员）
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 导出接口用自建应用的 Secret（46.3）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ① 生成 encoding_aeskey，提交任务
string aesKey = RandomNumberGenerator.GetString(
    "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789", 43);
var resp = await http.PostAsJsonAsync($"export/user?access_token={token}", new { encoding_aeskey = aesKey });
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
    if (status == 2) break;
    if (status == 3) { Console.WriteLine("导出任务失败，重新提交一次"); return; }
}
if ((int)result!["status"]! != 2) { Console.WriteLine("30 秒内没有完成，稍后用同一个 jobid 再查"); return; }

// ③ AESKey = Base64 解码(encoding_aeskey + "=")，得到 32 字节；IV 是它的前 16 字节
byte[] key = Convert.FromBase64String(aesKey + "=");
byte[] iv = key[..16];
using var aes = Aes.Create();
aes.Key = key;

var users = new List<JsonNode>();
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

    // ⑦ 明文是 JSON，成员在 userlist 里。文件可能有好几个，每个都要读
    foreach (var u in JsonNode.Parse(json)!["userlist"]!.AsArray())
        users.Add(u!);
}

// status：1 已激活，2 已禁用，4 未激活，5 退出企业（第 14 章 14.3）
var inactive = users.Where(u => (int)u["status"]! == 4).ToList();
Console.WriteLine($"共 {users.Count} 人，未激活 {inactive.Count} 人：");
foreach (var u in inactive)
    Console.WriteLine($"{u["userid"]}\t{u["name"]}\t{u["position"]}");
```

模拟接口实测输出：

```
共 5 人，未激活 1 人：
lisi	李四	销售员
```

找到未激活的人以后，可以用第 22 章的 `batch/invite` 邀请他们。
