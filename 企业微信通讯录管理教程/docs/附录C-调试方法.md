# 附录 C 调试方法

这个附录汇总全书用到的调试办法，接口调不通或结果不对时，用来一步步查出问题出在哪里。

![排查一次报错，按顺序看三样东西](images/appendix-c-01-排查时看哪三样.png)

排查时只看三样东西：**你发了什么**、**服务器回了什么**、**errmsg 里有什么线索**。下面各节分别讲怎样看到它们，[C.8](#c8-常见排查顺序) 给出一个完整的排查顺序。

## C.1 先看原始 JSON

每章的第 1 步都是「先看原始 JSON」：不急着按字段取值，先把整个返回打印出来。原因有两个：

| 原因 | 例子 |
|---|---|
| 出错时字段可能是空数组，不是没有 | `user/get` 出错时带着空的 `department`（[第 6 章](第06章-C＃发GET请求并读取JSON.md)），`user/list_id` 出错时带着空的 `dept_user`（[第 13 章](第13章-读取全部成员的账号.md)），`batch/getresult` 出错时带着空的 `result`（[第 43 章](第43章-异步增量导入成员.md)），`export/get_result` 出错时带着空的 `data_list`（[第 46 章](第46章-导出全部成员.md)）。不先看就会以为「这个人不在任何部门」「0 行全部成功」「企业里没有人」 |
| 字段名、类型和你想的不一样 | `gender` 是字符串（[第 14 章](第14章-读取一个成员的详细信息.md)），`invalidlist` 是字符串、`invalidparty` 是数组（[第 37 章](第37章-给成员加标签.md)），部门详情包在 `department` 对象里（[第 26 章](第26章-读取一个部门的详细信息.md)） |

有三种打印方法：

```csharp
// AppCDemo\Program.cs（看原始 JSON 的三种打印方法）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string appSecret = "自建应用的Secret";    // 读成员详情用自建应用的 Secret（第 14 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };

var appJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={appSecret}");
if ((int)appJson!["errcode"]! != 0) { Console.WriteLine(appJson.ToJsonString()); return; }
string appToken = (string)appJson["access_token"]!;

// ① 服务器回的原文，一个字符都不改
string text = await http.GetStringAsync($"user/get?access_token={appToken}&userid=zhangsan");
Console.WriteLine("① 原文：");
Console.WriteLine(text);

// ② 解析成 JsonNode 再打印：中文会变成 \uXXXX
var user = JsonNode.Parse(text)!;
Console.WriteLine("② ToJsonString()：");
Console.WriteLine(user.ToJsonString());

// ③ 中文原样输出、分行缩进，只用来给人看
var show = new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, WriteIndented = true };
Console.WriteLine("③ ToJsonString(show)：");
Console.WriteLine(user.ToJsonString(show));
```

```
PS D:\wecom-study\AppCDemo> dotnet run
```

运行结果（模拟接口实测，③ 只保留前几行）：

```
① 原文：
{"errcode": 0, "errmsg": "ok", "userid": "zhangsan", "name": "张三", "department": [1, 2], "order": [0, 0], "position": "销售经理", "mobile": "13800000001", "gender": "1", "email": "zhangsan@example.com", "biz_mail": "", "is_leader_in_dept": [0, 1], "direct_leader": [], "avatar": "", "thumb_avatar": "", "telephone": "", "alias": "", "address": "", "open_userid": "", "main_department": 2, "status": 1, "extattr": {"attrs": []}, "external_position": "", "qr_code": ""}
② ToJsonString()：
{"errcode":0,"errmsg":"ok","userid":"zhangsan","name":"\u5F20\u4E09","department":[1,2],"order":[0,0],"position":"\u9500\u552E\u7ECF\u7406","mobile":"13800000001",…}
③ ToJsonString(show)：
{
  "errcode": 0,
  "errmsg": "ok",
  "userid": "zhangsan",
  "name": "张三",
  "department": [
    1,
```

⚠ 真实企业的成功输出未实机验证。

| 方法 | 什么时候用 |
|---|---|
| ① `GetStringAsync` 拿原文 | 想确认服务器**到底**回了什么，比如字段有没有、空格和顺序。注意它和 `GetFromJsonAsync` 一样，状态码不是 2xx 时直接抛异常；要看状态码用 `GetAsync`（[第 9 章 9.5](第09章-判断接口有没有出错.md#95-第-1-步亲眼看看200-也会出错)） |
| ② `ToJsonString()` | 全书的标准写法，出错时一行打印整个返回。`\u5F20\u4E09` 就是「张三」，是合法的 JSON，只是不好读（[第 6 章](第06章-C＃发GET请求并读取JSON.md)、[第 14 章](第14章-读取一个成员的详细信息.md)）；`&` 会显示成 `\u0026`（[第 23 章](第23章-获取加入企业二维码.md)、[第 46 章](第46章-导出全部成员.md)） |
| ③ `ToJsonString(show)` | 返回很长、中文很多时给人看。`UnsafeRelaxedJsonEscaping` 不转义 `<`、`>` 这类字符，不要用来拼网页；发请求时只有遇到 40033 才用它（[C.5](#c5-看自己发了什么)，[第 17 章](第17章-新增成员.md)） |

## C.2 errmsg 里的 hint 和 more info 链接

真实服务器出错时，`errmsg` 后面跟着几段辅助信息（[第 9 章 9.4](第09章-判断接口有没有出错.md#94-errmsg-里的每一段)，✅ 真实服务器）：

```
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797436503609663787558324], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
```

| 部分 | 怎么用 |
|---|---|
| 错误说明（`invalid access_token`） | 给人看。程序只按 `errcode` 判断，官方说明 errmsg 可能调整 |
| `hint: […]` | 这次请求的编号，每次都不一样。找企业微信客服或在开发者社区提问时附上 |
| `from ip: …` | 企业微信看到的你的公网 IP，见 [C.3](#c3-用-from-ip-查公网-ip) |
| `more info at …?e=40014` | 官方错误码查询页，`e=` 后面就是错误码，见 [C.4](#c4-官方的错误码查询页和接口调试工具) |

不是每个报错都有这几段。[第 4 章](第04章-后台准备二：配置企业可信IP.md)实测：用一个 43 位的假 access_token 调接口，errmsg 只有 `invalid access_token`，没有 hint 和 from ip（[第 4 章 4.8](第04章-后台准备二：配置企业可信IP.md#48-改坏一处试试) 改坏 2）。模拟接口的 hint 固定写 `[mock]`，from ip 是 `127.0.0.1`。

全局错误码文档还提到一种情况：请求体不符合 JSON 规范（类型不匹配、格式有问题）时，errmsg 里会出现 `Warning: wrong json format.`，这时要检查请求体（[全局错误码](https://developer.work.weixin.qq.com/document/path/90313)，内容已转述）。⚠ 本书没有实测到这段文字。

## C.3 用 from ip 查公网 IP

报 60020（不安全的访问 IP）时，要把企业微信看到的公网 IP 加进企业可信IP。最可靠的办法是直接问企业微信：故意不带参数调 `gettoken`（[第 4 章 4.4](第04章-后台准备二：配置企业可信IP.md#44-怎样查到企业微信看到的公网-ip)，✅ 真实服务器）。

```
PS D:\wecom-study> curl.exe -s "https://qyapi.weixin.qq.com/cgi-bin/gettoken"
{"errcode":41004,"errmsg":"corpsecret missing, hint: [1797436211437730907408484], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=41004"}
```

| 要点 | 说明 |
|---|---|
| 不需要企业 ID 和 Secret | 只要能连上 `qyapi.weixin.qq.com` 就行 |
| 以 `from ip` 为准 | IP 查询网站看到的不一定是企业微信看到的那个，公司网络可能对不同网站走不同出口（[第 4 章 4.4](第04章-后台准备二：配置企业可信IP.md#44-怎样查到企业微信看到的公网-ip)） |
| 在服务器上查 | 程序将来在哪台机器上跑，就在哪台机器上查。C# 版本见[第 4 章 4.7](第04章-后台准备二：配置企业可信IP.md#47-第-1-步用-c-取出自己的公网-ip) |
| 加到哪里 | 通讯录同步的 IP 加在「通讯录同步」页面，自建应用的 IP 加在应用详情页，两边各配各的（[第 4 章](第04章-后台准备二：配置企业可信IP.md)、[第 4A 章 4A.5](第04A章-后台准备三：创建自建应用并取得Secret.md#4a5-应用自己的企业可信ip)、[第 14 章 14.2](第14章-读取一个成员的详细信息.md#142-原理用哪个-secret-读结果不一样)） |
| 家庭宽带 | 公网 IP 会变，昨天能用今天报 60020，先重查一次（[第 4 章 4.9](第04章-后台准备二：配置企业可信IP.md#49-家庭宽带的公网-ip-会变)） |

`from ip` 不是官方文档定义的字段，是实测发现的，格式以后可能变化。

## C.4 官方的错误码查询页和接口调试工具

![官方的查询和调试工具](images/appendix-c-02-官方查询和调试工具.png)

示意图，地址取自全局错误码页面上的工具链接，登录后的页面以企业微信开发者中心实际显示为准。

| 工具 | 地址 | 用法和核实情况 |
|---|---|---|
| 全局错误码文档 | [document/path/90313](https://developer.work.weixin.qq.com/document/path/90313) | 不用登录。按错误码列出说明和排查方法，常见的码后面有「查看帮助」。**拿到错误码先查它**，附录 B 的「含义」就是按它整理的 |
| 服务端 API 错误码查询工具 | [devtool/query](https://developer.work.weixin.qq.com/devtool/query) | errmsg 里的 more info 链接打开的就是它。curl 实测：`open.work.weixin.qq.com/devtool/query?e=40014` 跳转到 `developer.work.weixin.qq.com/devtool/query?e=40014`，再跳到开发者中心登录页，要用企业微信扫码登录（[第 9 章 9.4](第09章-判断接口有没有出错.md#94-errmsg-里的每一段)）。⚠ 登录后的页面内容未实机验证 |
| 服务端 API 调试工具 | [resource/devtool](https://developer.work.weixin.qq.com/resource/devtool) | 全局错误码页面顶部的「服务端 API 调试工具」链接指向这里。不登录打开会跳到登录页（2026-12-16 curl 实测）。⚠ 登录后怎样选接口、怎样填 access_token 和参数，未实机验证，网上也查不到官方的确切说明，以页面为准 |
| 服务端 API 频率解封工具 | [devtool/checkCorpSpamBlock](https://open.work.weixin.qq.com/devtool/checkCorpSpamBlock) | 同样来自全局错误码页面顶部的链接，用于调用被频率限制拦截后查询、解封。⚠ 用法和是否要登录都未核实 |

用调试工具时注意两点（⚠ 都未核实，按原理推断）：

| 注意 | 原因 |
|---|---|
| 调试工具里的请求不是从你的电脑发出的 | 它报不报 60020、`from ip` 显示什么，和你的程序不一定一样。可信 IP 的问题以你自己程序的返回为准 |
| 不要把正式企业的 Secret 随手贴进网页 | Secret 泄露的影响见[第 2 章](第02章-三个凭证：corpid、Secret、access_token.md)。测试时用测试企业 |

## C.5 看自己发了什么

很多错误来自请求本身：接口名拼错、参数名拼错、该传数组的传了字符串、字段根本没加进请求体。看清自己发了什么，有两种办法。

### 办法一：只打印请求，不发出去

把正式程序里拼网址、组请求体的那几行复制出来，只打印，不调 `PostAsJsonAsync`。不需要 access_token，也不会动企业里的数据。

```csharp
// PrintRequest\Program.cs（只打印要发的请求，不发出去）
using System.Text.Json;
using System.Text.Json.Nodes;

string syncToken = "ACCESS_TOKEN"; // 只看格式，不需要真的 token

// 和正式程序里一模一样的地址和请求体
string url = $"https://qyapi.weixin.qq.com/cgi-bin/user/update?access_token={syncToken}";
var body = new JsonObject { ["userid"] = "lisi", ["position"] = "销售主管" };
string? mobile = null;                       // 按条件加字段（第 8 章）
if (mobile != null) body["mobile"] = mobile;

// 匿名对象的写法：PostAsJsonAsync 默认按 Web 设置序列化，这里用同样的设置
var anon = new { userid = "lisi", department = new[] { 2, 3 } };

Console.WriteLine($"POST {url}");
Console.WriteLine(body.ToJsonString());
Console.WriteLine(JsonSerializer.Serialize(anon, JsonSerializerOptions.Web));
```

运行结果（✅ 本机实测，不连任何服务器）：

```
POST https://qyapi.weixin.qq.com/cgi-bin/user/update?access_token=ACCESS_TOKEN
{"userid":"lisi","position":"\u9500\u552E\u4E3B\u7BA1"}
{"userid":"lisi","department":[2,3]}
```

| 看什么 | 说明 |
|---|---|
| `mobile` 没有出现 | 值是 null 时没加进去，这正是[第 8 章](第08章-按条件组装请求体.md)要的效果 |
| `department` 是 `[2,3]` | 是数组，不是字符串 `"2,3"` |
| `\u9500\u552E\u4E3B\u7BA1` | 就是「销售主管」。默认序列化把中文转义了，[第 8 章](第08章-按条件组装请求体.md)说明这是合法的 JSON。⚠ 全局错误码里有一个 40033「不合法的请求字符，不能包含 \uxxxx 格式的字符」，通讯录接口会不会因为它报错，本书没有在真实企业里验证；如果真的遇到 40033，按[第 17 章](第17章-新增成员.md)踩坑警告的改法，发送时传 `new JsonSerializerOptions(JsonSerializerDefaults.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }`，让中文原样发出。[C.1](#c1-先看原始-json) 的 `show` 带缩进、也不是 Web 默认设置，只用来打印，不要直接拿来发送 |
| 用 `JsonSerializerOptions.Web` | 打印出来的和 `PostAsJsonAsync` 真正发出去的一致（[第 7 章 7.5](第07章-C＃发POST请求.md#75-第-2-步看清请求体以及扩展方法是什么)） |

### 办法二：本书的模拟接口加 SHOWMOCK=1

本书的代码在沙箱里用模拟接口（`tools/mock_wecom.py`）实测，运行脚本 `tools/run.sh` 加上 `SHOWMOCK=1`，程序结束后会列出模拟接口收到的每个请求，POST 的请求体跟在网址后面（[第 7 章](第07章-C＃发POST请求.md)实测）：

```
GET /cgi-bin/gettoken?corpid=ww1234567890abcdef&corpsecret=%E9%80%9A%E8%AE%AF%E5%BD%95%E5%90%8C%E6%AD%A5%E7%9A%84Secret
POST /cgi-bin/user/getuserid?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"mobile":"13800000001"}
```

全书用它发现过这些问题：

| 现象 | 章节 |
|---|---|
| 中文 Secret 在网址里被自动编码成 `%E9%80%9A…` | [第 6 章](第06章-C＃发GET请求并读取JSON.md) |
| 少了 `await`，记录里只有 gettoken，POST 根本没发出去 | [第 7 章 7.6](第07章-C＃发POST请求.md#76-改坏一处试试) 改坏 3 |
| 账号里的 `&` 没转义，`userid=nobody&x=1` 被拆成了两个参数 | [第 20 章](第20章-删除一个成员.md)练习 1 |

`tools/run.sh` 是 bash 脚本，在 Windows 上要在 WSL 或 Git Bash 里运行（⚠ 未实机验证）。用不了就用办法一。

## C.6 用 VS 断点看 JsonNode

不想加 `Console.WriteLine` 时，可以在 Visual Studio 2026 里下断点看。⚠ 以下 VS 界面操作未实机验证（沙箱里没有 VS），菜单名称以实际界面为准。

| 步骤 | 做法 |
|---|---|
| 1. 下断点 | 在 `if ((int)user!["errcode"]! != 0)` 这一行左边的灰色边栏点一下，出现红点。按 F5 用调试方式运行 |
| 2. 看整个对象 | 程序停下后，把鼠标停在 `user` 上，或者打开「调试」→「窗口」→「局部变量」。`user` 是 `JsonObject`，可以一层层展开看到每个字段 |
| 3. 看某个字段 | 在「监视」窗口输入 `user["department"]`、`(int)user["errcode"]` 这样的表达式 |
| 4. 看完整 JSON | 在「即时窗口」输入 `user.ToJsonString()` 回车。字符串很长时，点值旁边的放大镜用文本可视化工具看 |
| 5. 继续 | F10 单步执行，F5 运行到下一个断点 |

断点适合查「取值取错了」：字段名拼错得到 null（[第 6 章](第06章-C＃发GET请求并读取JSON.md)改坏）、转换类型不对（`InvalidOperationException`）、数组按位置对错了（[第 14 章 14.4](第14章-读取一个成员的详细信息.md#144-原理几个数组按位置对应)）。查「服务器回了什么」还是用 [C.1](#c1-先看原始-json) 的打印更直接，打印的结果可以复制下来对照文档。

## C.7 错误码查询的顺序

拿到一个 errcode 以后：

| 顺序 | 去哪里查 |
|---|---|
| 1 | 本书 [附录 B](附录B-错误码速查.md)：含义、常见原因、在哪一章讲过 |
| 2 | 那一章的「出错了怎么办」，以及「改坏一处试试」里有没有同样的报错 |
| 3 | 官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)，看「查看帮助」里的排查方法 |
| 4 | 接口自己的文档（附录 A 每行都有章节，章节里有文档链接），看参数限制和权限说明 |
| 5 | 带上 hint 到开发者社区搜索或提问 |

## C.8 常见排查顺序

```mermaid
graph TB
    A["调用出错了"] --> B{"抛了<br/>TaskCanceledException？"}
    B -- 是 --> X1["超时：检查网络<br/>和 Timeout 设置（第 11 章）"]
    B -- 否 --> C{"抛了<br/>HttpRequestException？"}
    C -- 是 --> X2["有 404、403 查网址<br/>其他查域名、网络、防火墙"]
    C -- 否 --> D["打印原始 JSON<br/>ToJsonString（C.1）"]
    D --> E{"errcode 是 0 吗"}
    E -- 是 --> X3["看 invalid 列表<br/>和字段有没有返回"]
    E -- 否 --> F{"凭证类？<br/>40013 40001 41001<br/>40014 42001"}
    F -- 是 --> X4["核对企业 ID、Secret<br/>重新取 token（第 10 章）"]
    F -- 否 --> G{"是 60020 吗"}
    G -- 是 --> X5["用 from ip<br/>补企业可信IP（C.3）"]
    G -- 否 --> H{"权限类？<br/>48002 48009<br/>60011 81011"}
    H -- 是 --> X6["换对 Secret<br/>检查可见范围（附录 A）"]
    H -- 否 --> X7["参数或数据问题<br/>查附录 B 和那一章"]
```

几个容易漏的地方：

| 情况 | 说明 |
|---|---|
| errcode 是 0，结果却不对 | `batch/invite` 的 `invaliduser`、`tag/addtagusers` 的 `invalidlist` 不为空时 errcode 也是 0（[第 22 章](第22章-邀请成员激活企业微信.md)、[第 37 章](第37章-给成员加标签.md)）；已激活成员的手机号改不了也返回 0（[第 18 章](第18章-修改成员.md)）；禁用一个已禁用的人也返回成功（[第 19 章](第19章-禁用和启用成员.md)）。重要的写入改完再读一次核对 |
| 异步任务提交返回 0，数据却没变 | 提交成功不等于完成，要轮询到完成再看。导入的 `batch/getresult` 是 status 3 完成；导出的 `export/get_result` 是 status 2 完成、3 失败（[第 43 章](第43章-异步增量导入成员.md)、[第 46 章](第46章-导出全部成员.md)）。全量覆盖部门完成后，有人的部门还在，是「暂不删除」，不是失败（[第 45 章](第45章-全量覆盖部门.md)） |
| 自建应用读不到某个人或部门 | 不报错，直接不出现：不在应用的可见范围里（[第 14 章](第14章-读取一个成员的详细信息.md)、[第 26 章](第26章-读取一个部门的详细信息.md)、[第 36 章](第36章-查看标签里有哪些人.md)）。可见范围设成根部门 |
| 手机号、邮箱是空的 | 2022 年 6 月 20 日以后创建的自建应用读不到敏感字段，服务端没有办法（[第 14 章 14.2](第14章-读取一个成员的详细信息.md#142-原理用哪个-secret-读结果不一样)） |
| 同一个错误重试也没用 | 只有 -1（系统繁忙）、42001、45009、超时值得等一会儿重试，而且只重试一次；其他错误要改参数或配置（[第 10 章](第10章-access_token过期了怎么办.md)、[第 11 章](第11章-网络异常和超时.md)、[第 12 章](第12章-调用频率限制.md)） |
| 模拟接口通了，真实企业不通 | 模拟接口不检查可信 IP；默认也不区分两种 Secret（[第 4A 章](第04A章-后台准备三：创建自建应用并取得Secret.md)写例子时打开过区分开关，平时是关的）。先用 [C.3](#c3-用-from-ip-查公网-ip) 查 IP，再对照附录 A 的 Secret 规则 |

返回 [README](../README.md)
