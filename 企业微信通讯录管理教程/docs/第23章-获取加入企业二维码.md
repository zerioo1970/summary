# 第 23 章 获取加入企业二维码

## 这一章解决什么问题

第 22 章是你先把人加进通讯录，再发邀请。还有一种做法：打印一张「扫码加入企业」的二维码贴在入职培训室里，新员工自己扫码申请加入。这张二维码可以在管理后台手工下载，这一章用 `corp/get_join_qrcode` 接口让程序去取，并把图片保存成文件，方便定时生成新的海报或发到内部网站上。

## 开始之前

- 前面几章你已经会了：
  - 第 5 章：取 access_token；
  - 第 6 章：用 `GetFromJsonAsync` 发 GET 请求；
  - 第 22 章：用 `batch/invite` 邀请已经在通讯录里的人。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：35 分钟。

本章的新概念有两个：**两次请求**（先取链接，再下载图片）、**二进制文件**。

---

## 23.1 这个接口是做什么的

**白话定义**：`corp/get_join_qrcode`（获取加入企业二维码）返回一个网址，这个网址打开是一张二维码图片。别人用微信或企业微信扫这张二维码，就可以申请加入你的企业。

**用在什么场景**：

| 场景 | 做法 |
|---|---|
| 入职培训时让新员工自己加入 | 每周用程序取一次二维码，打印出来 |
| 内部网站上放一个「加入企业微信」的入口 | 程序定时取新链接，更新网页上的图片 |
| 把二维码放进入职邮件 | 下载成图片文件，作为附件发出去 |

**什么时候不该用它**：

| 情况 | 应该怎么办 |
|---|---|
| 员工已经在通讯录里，只是没登录 | 用第 22 章的 `batch/invite` 发邀请，扫码加入反而可能多出一个人 |
| 你需要严格控制谁能进企业 | 二维码谁拿到都能扫。扫码后要不要管理员审核，取决于管理后台的设置（⚠️ 未实机验证），不要把二维码发到公开场合 |
| 你要一张长期不变的二维码印在宣传册上 | 链接有效期只有 7 天（23.3），不适合印刷品 |
| 你要员工个人的「名片」二维码 | 那是第 14 章 `user/get` 返回的 `qr_code` 字段，用来加外部联系人，和本章无关 |

## 23.2 原理：返回的是链接，不是图片

第 13～22 章的接口都是「请求一次，返回 JSON，从 JSON 里取数据」。本章的接口返回的 JSON 里只有一个网址，图片本身要**再发一次请求**去下载：

![接口返回的是图片链接，图片要再下载一次](images/ch23-01-链接和图片.png)

```mermaid
graph TB
    A["GET corp/get_join_qrcode<br/>带 access_token 和 size_type"] --> B["返回 JSON<br/>join_qrcode 是图片网址"]
    B --> C["GET 这个网址<br/>不用 access_token"]
    C --> D["返回 PNG 图片的字节"]
    D --> E["File.WriteAllBytes<br/>保存成 join_qrcode.png"]
```

两次请求的区别：

| | 第 1 次：取链接 | 第 2 次：下载图片 |
|---|---|---|
| 地址 | `qyapi.weixin.qq.com/cgi-bin/corp/get_join_qrcode` | `work.weixin.qq.com/wework_admin/genqrcode?...`（返回的网址原样用） |
| 要 access_token | 要 | 不要（用 curl 不带任何凭证下载文档示例链接，实测能拿到图片） |
| 返回 | JSON | PNG 图片（`Content-Type: image/png`） |
| C# 读法 | `GetFromJsonAsync<JsonNode>` | `GetByteArrayAsync`，得到 `byte[]` |

**二进制文件**（binary file，内容是任意字节，不是文字）不能当字符串处理。图片的字节用 `File.WriteAllBytes` 原样写进文件；如果用 `File.WriteAllText`，写进去的是文字，图片就打不开（23.7 改坏 2）。

## 23.3 接口的原始格式

### 请求

```
GET https://qyapi.weixin.qq.com/cgi-bin/corp/get_join_qrcode?access_token=ACCESS_TOKEN&size_type=2
```

| 参数 | 位置 | 必填 | 说明 |
|---|---|---|---|
| access_token | 网址 | 是 | 第 5 章取得的调用凭证 |
| size_type | 网址 | 否 | 二维码尺寸，取值 1～4，见下表。不传时用哪个尺寸，文档没写（⚠️ 未核实），建议总是传 |

| size_type | 尺寸（像素） |
|---|---|
| 1 | 171 × 171 |
| 2 | 399 × 399 |
| 3 | 741 × 741 |
| 4 | 2052 × 2052 |

**权限**：官方文档写明，须拥有通讯录的管理权限，使用**通讯录同步**的 Secret。

### 返回

```json
{
  "errcode": 0,
  "errmsg": "ok",
  "join_qrcode": "https://work.weixin.qq.com/wework_admin/genqrcode?action=join&vcode=3db1fab03118ae2aa1544cb9abe84&r=hb_share_api_mjoin&qr_size=3"
}
```

| 字段 | 类型 | 说明 |
|---|---|---|
| errcode | 数字 | 0 表示成功（第 9 章） |
| errmsg | 字符串 | 成功时是 `ok` |
| join_qrcode | 字符串 | 二维码图片的网址，**有效期 7 天** |

格式依据官方文档 [获取加入企业二维码](https://developer.work.weixin.qq.com/document/path/91714)（内容已转述）。

### 有效期 7 天是什么意思

文档只写了「二维码链接，有效期7天」。链接过期以后，是图片下载不了，还是图片能下载但扫码加入失败，文档没写（⚠️ 未实机验证）。用文档里那个早已过期的示例链接实测：图片仍然能下载（316 × 316 的 PNG），只是扫了能不能加入无法验证。所以不能靠「图片还能下载」判断二维码还有效。稳妥的做法是：

- 保存图片时记下取得的时间，超过 7 天就重新调接口取新的；
- 印刷海报、易拉宝这种用很久的东西，不要用这个接口的二维码。

### 沙箱里怎样实测的

真实接口返回的是企业微信的网址。沙箱里的程序连的是模拟接口，模拟接口返回的是本机地址 `http://127.0.0.1:端口/mock/join_qrcode.png?...`，这个地址返回一张**像二维码的 PNG**（图案是随机的，扫不出内容），边长按上表的尺寸。所以本章模拟接口的输出里，链接是 `http://127.0.0.1:18160/...`；你在真实企业运行时，链接是 `https://work.weixin.qq.com/...`，程序不用改。

另外用 C# 单独下载了文档示例链接（`GetByteArrayAsync` + `WriteAllBytes`），实测得到 930 字节、316 × 316 的 PNG。示例链接里 `qr_size` 改成 1～4，下载到的都是 316 × 316，说明这个示例链接已经不按尺寸生成了；真实接口返回的新链接尺寸是否和上表一致 ⚠️ 未实机验证。

## 23.4 第 1 步：先看看返回了什么

### 建项目

在 VS 2026 里新建 C# 控制台应用，项目名称 `Ch23Demo`，位置 `D:\wecom-study`，框架选「.NET 10.0」，「不使用顶级语句」不要勾（步骤同第 13 章）。⚠️ VS 界面操作未实机验证。命令行：

```
PS D:\wecom-study> dotnet new console -n Ch23Demo
```

### 代码

```csharp
// Ch23Demo\Program.cs（第 1 步：取加入企业二维码的链接）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② GET 请求，参数都在网址里。size_type=2 是 399 x 399
var result = await http.GetFromJsonAsync<JsonNode>($"corp/get_join_qrcode?access_token={token}&size_type=2");

// ③ 先看原始 JSON
Console.WriteLine(result!.ToJsonString());
```

### 运行

```
PS D:\wecom-study\Ch23Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
{"errcode":0,"errmsg":"ok","join_qrcode":"http://127.0.0.1:18160/mock/join_qrcode.png?vcode=3db1fab03118ae2aa1544cb9abe84\u0026r=hb_share_api_mjoin\u0026qr_size=2"}
```

⚠️ 真实企业的成功输出未实机验证，链接会是 `https://work.weixin.qq.com/wework_admin/genqrcode?...` 的形式。

### 拆解

| 代码 | 作用 |
|---|---|
| `GetFromJsonAsync<JsonNode>(...)` | 这个接口是 GET，参数全在网址里，没有请求体 |
| `size_type=2` | 399 × 399。网址参数都是字符串，写 `2` 就行 |
| `result!.ToJsonString()` | 打印原始 JSON |

注意输出里的 `\u0026`：这是 `&` 的转义写法。`ToJsonString()` 默认把 `&`、`<`、`>` 这类字符转义，防止 JSON 被直接嵌进网页时出问题。网址本身没有变，下一步用 `(string)result["join_qrcode"]` 取出来的就是正常的 `&`。

## 23.5 第 2 步：下载图片，保存成文件

`Program.cs` 整个替换成：

```csharp
// Ch23Demo\Program.cs（第 2 步：取链接，把二维码图片下载保存成文件）
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

// ① 取 access_token
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 取二维码链接
var result = await http.GetFromJsonAsync<JsonNode>($"corp/get_join_qrcode?access_token={token}&size_type=2");
if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }
string url = (string)result["join_qrcode"]!;
Console.WriteLine($"二维码链接：{url}");

// ③ 链接指向一张 PNG 图片。url 是完整地址，HttpClient 会忽略 BaseAddress 直接用它
byte[] png = await http.GetByteArrayAsync(url);

// ④ 原样写进文件。图片是二进制，用 WriteAllBytes，不能用 WriteAllText
File.WriteAllBytes("join_qrcode.png", png);
Console.WriteLine($"已保存 {png.Length} 字节到 {Path.GetFullPath("join_qrcode.png")}");
Console.WriteLine($"链接有效期 7 天，{DateTime.Now.AddDays(7):yyyy-MM-dd HH:mm} 以后不要再用这张图");
```

### 运行结果（模拟接口实测）

```
二维码链接：http://127.0.0.1:18160/mock/join_qrcode.png?vcode=3db1fab03118ae2aa1544cb9abe84&r=hb_share_api_mjoin&qr_size=2
已保存 1029 字节到 /tmp/wecomrun.360M/join_qrcode.png
链接有效期 7 天，2026-12-23 16:17 以后不要再用这张图
```

沙箱是 Linux，路径是 `/tmp/…` 的形式。在 Windows 上用 `dotnet run` 运行时，文件在项目文件夹 `D:\wecom-study\Ch23Demo\join_qrcode.png`；在 VS 里按 `Ctrl+F5` 运行时在 `bin\Debug\net10.0` 下，以程序输出的路径为准。日期是运行那一刻往后加 7 天。

用 `file` 命令检查保存的文件（模拟接口实测）：

```
join_qrcode.png: PNG image data, 399 x 399, 8-bit grayscale, non-interlaced
```

在 Windows 上双击这个文件，用「照片」应用打开就能看到二维码（⚠️ 未实机验证）。

### 拆解

| 代码 | 作用 |
|---|---|
| `(string)result["join_qrcode"]!` | 取出网址字符串。这里的 `&` 已经是正常的 `&` |
| `http.GetByteArrayAsync(url)` | 发 GET 请求，把返回的内容整个读成 `byte[]`。`url` 是以 `https://` 开头的完整地址，`HttpClient` 不会把它拼到 `BaseAddress` 后面 |
| `File.WriteAllBytes("join_qrcode.png", png)` | 字节原样写进文件，相当于 SQL Server 里把 `varbinary` 列导出成文件 |
| `DateTime.Now.AddDays(7)` | 算出 7 天后的时间，提醒什么时候要换新图 |

第二次请求复用了同一个 `HttpClient`。下载企业微信的图片不需要 access_token，也不需要别的设置。

## 23.6 尺寸怎么选

第 2 步取的是 `size_type=2`，文件是 399 × 399，和文档的表一致。要打印 A4 海报，可以把 `size_type=2` 改成 `size_type=4`，得到 2052 × 2052 的大图。本章练习会把四种尺寸各下载一张，并从 PNG 文件里读出宽和高来核对。

## 23.7 改坏一处试试

### 改坏 1：size_type 填 5

把第 1 步的 `size_type=2` 改成 `size_type=5`，运行结果（模拟接口实测）：

```
{"errcode":40058,"errmsg":"invalid size_type, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=40058"}
```

文档只列了 1～4。超出范围时真实服务器是报错还是改用默认尺寸，没有核实（⚠️ 40058 是模拟接口自定的，真实服务器未核实）。

### 改坏 2：用 WriteAllText 保存

把第 2 步的 `File.WriteAllBytes("join_qrcode.png", png);` 改成：

```csharp
File.WriteAllText("join_qrcode.png", url);
```

程序照常输出「已保存 1029 字节」（这个数字是 `png.Length`，和写进文件的东西无关）。用 `file` 命令检查文件，再看内容（模拟接口实测）：

```
join_qrcode.png: ASCII text, with no line terminators
http://127.0.0.1:18160/mock/join_qrcode.png?vcode=3db1fab03118ae2aa1544cb9abe84&r=hb_share_api_mjoin&qr_size=2
```

文件扩展名是 `.png`，里面却是一行网址文字，用图片查看器打不开。这是新手最常见的写法：以为 `join_qrcode` 就是图片，直接存了下来。

### 改坏 3：access_token 拼错，又没判断 errcode

把 `access_token=` 写成 `acess_token=`，并删掉判断 `result` 的 errcode 那一行。

真实服务器的返回（用 curl 实测）：

```
{"errcode":41001,"errmsg":"access_token missing, hint: [1797437882427491206595538], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=41001"}
```

返回里没有 `join_qrcode`，`url` 变成 null。`GetByteArrayAsync(null)` 不会马上报错，它会去请求 `BaseAddress` 本身，也就是 `https://qyapi.weixin.qq.com/cgi-bin/`：

| 在哪里运行 | 结果 | 实测 |
|---|---|---|
| 真实服务器 | 这个地址返回 HTTP 404，程序抛出 `System.Net.Http.HttpRequestException: Response status code does not indicate success: 404 (Not Found).` | ✅ 用 C# 单独实测 |
| 模拟接口 | 模拟接口对不认识的地址返回一段 JSON（HTTP 200），程序把这段 152 字节的 JSON 存成了 `join_qrcode.png` | 模拟接口实测 |

模拟接口上的输出：

```
Program.cs(17,22): warning CS8602: Dereference of a possibly null reference.
二维码链接：
已保存 152 字节到 /tmp/wecomrun.uxUz/join_qrcode.png
链接有效期 7 天，2026-12-23 16:17 以后不要再用这张图
```

两种结果都不是你想要的，而且出错的位置离真正的原因（access_token 拼错）很远。先判断 errcode，出错时打印整个返回，问题一眼就能看出来。

## 23.8 出错了怎么办

| errcode | errmsg（开头部分） | 原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 40013 | invalid corpid | 企业 ID 填错 | 到管理后台「我的企业」页面最下方复制企业 ID | ✅ 真实服务器 |
| 41001 | access_token missing | 网址里没有 `access_token` 参数 | 检查 `?access_token=` 的拼写 | ✅ 真实服务器 |
| 40014 | invalid access_token | access_token 不对 | 重新调 `gettoken` 取 | ✅ 真实服务器 |
| （未知） | | size_type 不在 1～4 | 只用 1、2、3、4 | ⚠️ 未核实，模拟接口返回 40058 |
| 48002 | api forbidden | 用了自建应用的 Secret | 换成通讯录同步的 Secret | ⚠️ 未实测 |
| 60020 | not allow to access from your ip | 电脑的公网 IP 不在企业可信IP里 | 按第 4 章添加 IP | ⚠️ 未实测 |

下载图片那一步不是企业微信的接口调用，出错时不会返回 errcode，而是 `GetByteArrayAsync` 抛出 `HttpRequestException`（网络异常的处理见第 11 章）。

---

## 🧱 类比

这个接口很像 WebForm 里常见的「附件表只存文件路径」的设计：

| 企业微信 | 你熟悉的做法 |
|---|---|
| `get_join_qrcode` 返回的 JSON | `SELECT FilePath FROM Attachment WHERE Id = 1`，查出来的是路径，不是文件 |
| 再 GET 一次 `join_qrcode` 网址 | 按路径去文件服务器把文件读出来 |
| `GetByteArrayAsync` + `WriteAllBytes` | `File.ReadAllBytes` 读出来，`Response.BinaryWrite` 写出去 |
| 有效期 7 天 | 带过期时间的临时下载链接 |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 保存的 .png 打不开 | 存的是网址文字，不是图片字节（23.7 改坏 2） | 先 `GetByteArrayAsync` 下载，再 `WriteAllBytes` |
| 海报贴出去一段时间后，有人说扫码加不进来 | 链接有效期 7 天 | 记下取得时间，超过 7 天重新取；长期使用的印刷品不要用这个二维码 |
| 旧图片还能下载，就以为二维码还有效 | 过期的示例链接实测仍然能下载图片 | 以取得的时间为准，不以能不能下载为准 |
| 下载图片时抛 `HttpRequestException`，原因看不出来 | 前一步出错了没判断 errcode，`url` 是 null（23.7 改坏 3） | 取链接后先判断 errcode |
| 打印出来的二维码模糊 | 用了 171 × 171 的小图放大打印 | 打印用 `size_type=4` |

## 🎯 动手练习

### 练习：四种尺寸各下载一张，核对宽和高

循环 `size_type` 从 1 到 4，每次取链接、下载图片，保存成 `join_qrcode_1.png`～`join_qrcode_4.png`，并从 PNG 文件里读出图片的宽和高。

**验收标准**：

- 输出 4 行，格式是 `size_type=N：宽 x 高，字节数 字节，文件名`；
- 每行的宽和高等于 23.3 表里的尺寸；
- 四个文件都能用图片查看器打开。

提示：PNG 文件开头有固定的格式，第 16～19 字节是宽，第 20～23 字节是高（从 0 开始数），各占 4 字节，高位在前。.NET 里的 `System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian` 可以直接读。

卡住了看文末参考答案。

## 📌 一句话总结

接口给的是 7 天有效的图片链接，要再下载一次，用 WriteAllBytes 保存。

## 下一章

成员都加进来、邀请过了，到底有多少人真的在用企业微信？第 24 章讲 `user/get_active_stat` 查询活跃成员数。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习参考答案

思路：把第 2 步的「取链接 + 下载 + 保存」放进 `for` 循环；下载得到 `byte[]` 后，按 PNG 的文件格式从固定位置读出宽和高。

```csharp
// Ch23Demo\Program.cs（练习参考答案：四种尺寸各下载一张，读出图片的宽和高）
using System.Buffers.Binary;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "通讯录同步的Secret";     // 必须是「通讯录同步」的 Secret

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

for (int size = 1; size <= 4; size++)
{
    var result = await http.GetFromJsonAsync<JsonNode>($"corp/get_join_qrcode?access_token={token}&size_type={size}");
    if ((int)result!["errcode"]! != 0) { Console.WriteLine(result.ToJsonString()); return; }

    byte[] png = await http.GetByteArrayAsync((string)result["join_qrcode"]!);
    string file = $"join_qrcode_{size}.png";
    File.WriteAllBytes(file, png);

    // PNG 文件第 16～23 字节是宽和高，各 4 字节，高位在前（big-endian）
    int width = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16, 4));
    int height = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20, 4));
    Console.WriteLine($"size_type={size}：{width} x {height}，{png.Length} 字节，{file}");
}
```

模拟接口实测输出：

```
size_type=1：171 x 171，460 字节，join_qrcode_1.png
size_type=2：399 x 399，1029 字节，join_qrcode_2.png
size_type=3：741 x 741，2815 字节，join_qrcode_3.png
size_type=4：2052 x 2052，21513 字节，join_qrcode_4.png
```

模拟接口的图片是灰度图，所以文件很小。真实企业微信的图片字节数会不同（⚠️ 未实机验证），宽和高应该和表一致。

| 代码 | 作用 |
|---|---|
| `png.AsSpan(16, 4)` | 取 `png` 数组里从第 16 个字节开始的 4 个字节，不复制数组 |
| `BinaryPrimitives.ReadInt32BigEndian(...)` | 把 4 个字节按「高位在前」拼成一个 int。PNG 规定用这种顺序，Windows 上的 int 在内存里是低位在前，所以不能用 `BitConverter.ToInt32` 直接读 |

为什么是第 16 字节：PNG 文件前 8 个字节是固定的文件签名，接着 4 个字节是长度、4 个字节是 `IHDR` 这几个字母，然后才是宽和高。8 + 4 + 4 = 16。
