# 附录 C 调试方法

> 返回 [目录](../README.md)

这个附录讲接口调不通、或者员工说没收到时，怎样一步步找原因：先看哪三样，怎样把它们打印出来，去哪里查错误码，官方的调试工具能做什么，怎样确认接收人，怎样在自己电脑上运行本书的模拟接口，最后是「消息没收到」的排查流程图。

| 你遇到的 | 先看 |
|---|---|
| 程序报错、errcode 不是 0 | C.1、C.2 打印三样，拿 errcode 去 [附录 B](appendix-b-errcodes.md) 查 |
| 附录 B 里查不到，或者说法对不上 | C.3 错误码查询页、C.4 官方调试工具 |
| errcode 是 0，员工说没收到 | C.5 可见范围检查清单、C.7 流程图 |
| 想离开真实企业反复练习、故意改坏 | C.6 在自己电脑上运行模拟接口 |

## C.1 出错时先看哪三样

| 看什么 | 为什么 | 常见的问题 | 相关章节 |
|---|---|---|---|
| ① 地址 | 地址错了，请求根本到不了接口 | 写成 `http://`（301）；接口名拼错（token 为空时 404 空正文，带假 token 时 40014）；`access_token=` 后面是空的（41001） | [第 1 章](ch01-what-is-app-message.md)、[第 7 章](ch07-check-result.md) |
| ② 请求体 | 你以为发出去的，和真正发出去的可能不一样 | 属性名写成 `ToUser` 变成 `toUser`（82001）；`agentId` 大小写不对；msgtype 和同名对象对不上；中文、全角空格被转成 `\uXXXX` | [第 6 章](ch06-post-json.md)、[第 8 章](ch08-send-to-one.md) |
| ③ 状态码和返回原文 | HTTP 状态码说明请求有没有到接口，errcode 说明事情办没办成，invalid 字段说明是不是每个人都能收到 | 只看了 HTTP 200 就以为成功；只打印了程序自己写的「失败」两个字，丢了 errmsg 里的 from ip | [第 7 章](ch07-check-result.md) |

一个程序里**第一个出错的地方才是真正的原因**。取 token 失败了没发现，后面的 `message/send` 会报 41001，把你带偏（[第 7 章](ch07-check-result.md) 7.1 节）。所以每次调用后都检查 errcode，第一个错就停。

## C.2 打印地址、请求体和返回原文

正文的程序出错时只打印返回的 JSON（骨架里的 `Console.WriteLine($"发送失败：{result.ToJsonString(json)}")`）。调不通时，把三样都打印出来。下面的程序把第 6、7 章的写法合在一起：

| 写法 | 出处 | 作用 |
|---|---|---|
| 请求体先放进变量 `body`，用 `JsonSerializer.Serialize(body, json)` 打印，再用同一个 `body` 和 `json` 发送 | [第 6 章](ch06-post-json.md)练习 2 | 打印出来的就是发出去的，字段名、中文都和实际请求一致 |
| `ReadAsStringAsync()` 先读成字符串，再 `JsonNode.Parse` | [第 7 章](ch07-check-result.md) 7.1 节 | 地址错时正文为空，直接 `ReadFromJsonAsync` 会抛 `JsonException`；先读字符串能看到「空」这个事实 |
| 打印 `(int)resp.StatusCode` | [第 7 章](ch07-check-result.md) 7.1 节 | 分清是「没到接口」还是「到了但出错」 |
| 取 token 也用 `GetAsync` 读原文 | [第 7 章](ch07-check-result.md) 7.1 节 | `GetFromJsonAsync` 遇到非 2xx 直接抛异常，看不到正文 |

新建控制台项目 `AppCDemo`（建项目的步骤同 [第 5 章](ch05-access-token.md)），把 `Program.cs` 整个替换成：

```csharp
// AppCDemo\Program.cs（附录 C：打印地址、请求体和返回原文）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID（第 2 章）
string secret = "通知助手的Secret";       // 换成「通知助手」应用的 Secret（第 2 章）
int agentId = 1000002;                  // 换成「通知助手」的 AgentId（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 6 章讲过）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token：先按字符串读，打印状态码和原文（第 7 章 7.1 节的写法）
var tokenResp = await http.GetAsync($"gettoken?corpid={corpId}&corpsecret={secret}");
string tokenText = await tokenResp.Content.ReadAsStringAsync();
// gettoken 的地址里有 Secret，所以这里只打印返回，不打印地址
Console.WriteLine($"gettoken  HTTP {(int)tokenResp.StatusCode}  {tokenText}");
var tokenJson = JsonNode.Parse(tokenText);
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine("取 token 失败：后面的接口不用看了，先按 errcode 查附录 B"); return; }
string token = (string)tokenJson["access_token"]!;

// ② 地址和请求体先放进变量：打印的和发出去的是同一份（第 6 章练习 2）
string url = $"message/send?access_token={token}";
var body = new
{
    touser = "zhangsan|sunqi",
    msgtype = "text",
    agentid = agentId,
    text = new { content = "附录 C 调试用的测试消息。" },
};

// ③ 第一样：地址。token 只显示前 8 个字符，日志里不留完整的凭证
string shown = token.Length > 8 ? url.Replace(token, token[..8] + "…") : url;
Console.WriteLine($"地址：{http.BaseAddress}{shown}");
// ④ 第二样：请求体。用发送时同一个 json 设置序列化，打印出来的就是发出去的
Console.WriteLine($"请求体：{JsonSerializer.Serialize(body, json)}");

var resp = await http.PostAsJsonAsync(url, body, json);
// ⑤ 第三样：状态码和返回原文。先按字符串读：地址错时正文是空的，直接解析会抛 JsonException（第 7 章）
string text = await resp.Content.ReadAsStringAsync();
Console.WriteLine($"HTTP {(int)resp.StatusCode}，返回原文：{text}");
if (text.Length == 0) { Console.WriteLine("正文是空的：请求没到接口，先对照官方文档检查地址"); return; }

// ⑥ 原文看过了，再解析、判断（第 7 章讲过）：先看 errcode，再看有没有人没收到
var result = JsonNode.Parse(text);
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"发送失败：errcode {result["errcode"]}，按附录 B 查含义"); return; }
Console.WriteLine($"已发送，msgid：{result["msgid"]}");
foreach (var key in new[] { "invaliduser", "invalidparty", "invalidtag", "unlicenseduser" })
    if ($"{result[key]}" != "") Console.WriteLine($"  {key}：{result[key]}");
```

配套代码在 `code/appendix-c/Step1-RawDump/`。

### 运行结果

```
PS D:\wecom-msg\AppCDemo> dotnet run
```

连模拟接口（模拟接口实测，2026-12-17。沙箱里模拟接口的端口是 18040，你的电脑上按 C.6 节是 18080）：

```
gettoken  HTTP 200  {"errcode": 0, "errmsg": "ok", "access_token": "MOCK_ACCESS_TOKEN_0001_0123456789abcdef", "expires_in": 7200}
地址：http://127.0.0.1:18040/cgi-bin/message/send?access_token=MOCK_ACC…
请求体：{"touser":"zhangsan|sunqi","msgtype":"text","agentid":1000002,"text":{"content":"附录 C 调试用的测试消息。"}}
HTTP 200，返回原文：{"errcode": 0, "errmsg": "ok", "invaliduser": "sunqi", "invalidparty": "", "invalidtag": "", "unlicenseduser": "", "msgid": "MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9"}
已发送，msgid：MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9
  invaliduser：sunqi
```

模拟接口窗口里同时看到它收到的请求和投递（`SHOWMOCK=1` 的输出，这是模拟接口的日志，真实企业里要在手机上看，⚠ 未实机验证）：

```
GET /cgi-bin/gettoken?corpid=ww1234567890abcdef&corpsecret=%E9%80%9A%E7%9F%A5%E5%8A%A9%E6%89%8B%E7%9A%84Secret 
POST /cgi-bin/message/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"touser":"zhangsan|sunqi","msgtype":"text","agentid":1000002,"text":{"content":"附录 C 调试用的测试消息。"}}
[收到] zhangsan 张三  text  附录 C 调试用的测试消息。
```

连真实服务器（✅ 真实服务器，示例企业 ID 是假的，停在取 token 这一步）：

```
gettoken  HTTP 200  {"errcode":40013,"errmsg":"invalid corpid, hint: [1797469177406663118817750], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
取 token 失败：后面的接口不用看了，先按 errcode 查附录 B
```

⚠ 真实企业的成功输出未实机验证。

### 改几处，看三样怎样帮你定位

每一处都是在复制出来的 `Program.cs` 上改一两行，sed 脚本在 `code/appendix-c/bad/`。改法 2、3 去掉了「取 token 失败就停」那一行，直接把 token 写死，这样才能在真实服务器上走到 `message/send`。

| 改法 | 连哪里 | 实测输出（节选） | 三样里哪一样告诉你原因 |
|---|---|---|---|
| 1：地址改成 `message/sendd` | 模拟接口 | `地址：…/message/sendd?…`；`HTTP 200，返回原文：{"errcode": 404, "errmsg": "mock: unknown api POST message/sendd, …"}` | ① 地址。errcode 404 是模拟接口自己的写法，真实服务器不是这样（改法 3） |
| 2：token 写成 `abc123` | 真实服务器 | `地址：https://qyapi.weixin.qq.com/cgi-bin/message/send?access_token=abc123`；`HTTP 200，返回原文：{"errcode":40014,"errmsg":"invalid access_token, hint: […], from ip: 54.80.151.121, …"}` | ③ errcode 40014，再看 ① 地址里的 token |
| 3：token 为空，地址改成 `message/sendd` | 真实服务器 | `地址：https://qyapi.weixin.qq.com/cgi-bin/message/sendd?access_token=`；`HTTP 404，返回原文：`（空）；`正文是空的：请求没到接口，先对照官方文档检查地址` | ③ HTTP 404 + 空正文，回到 ① 查地址 |

改法 2、3 是 ✅ 真实服务器实测（2026-12-17）。改法 3 如果直接用 `ReadFromJsonAsync`，会抛 `JsonException: The input does not contain any JSON tokens`（[第 7 章](ch07-check-result.md)）；先读字符串，看到的是明明白白的「HTTP 404，正文为空」。

### 用在你自己的程序里

| 场景 | 怎么做 |
|---|---|
| 某一次调用调不通 | 在这一次调用前后加 ③④⑤ 三处打印，问题解决后删掉 |
| 定时运行的程序（[第 32 章](ch32-scheduled-task.md)） | 出错时把三样写进日志文件，token 只写前几位 |
| 上传文件（[第 19 章](ch19-upload-media.md)） | multipart 请求体是二进制，不能用 `JsonSerializer` 打印。第 19 章第 2 步的写法是发之前打印 `form.Headers.ContentType` 和文件部分的头；或者连模拟接口，在模拟接口窗口里看收到的请求 |
| 不想改代码 | 连模拟接口（C.6），模拟接口窗口里每个请求都打印方法、地址和请求体 |

打印时注意：**不要把 Secret 和完整的 access_token 写进日志**。`gettoken` 的地址里有 Secret，所以上面的程序只打印它的返回，不打印它的地址。token 2 小时有效，日志被别人看到就能用它调你的接口；Secret 泄露了要到后台重置（[第 2 章](ch02-create-app.md)）。

## C.3 errmsg 里的四段和官方错误码查询页

真实服务器出错时，errmsg 后面跟着几段辅助信息（[第 7 章](ch07-check-result.md) 7.2 节）：

```
invalid access_token, hint: [1797469183256360714635397], from ip: 54.80.151.121, more info at https://open.work.weixin.qq.com/devtool/query?e=40014
```

| 段 | 怎么用 |
|---|---|
| 错误说明 `invalid access_token` | 帮你猜大概原因。程序里不要用它判断，官方说 errmsg 可能调整 |
| `hint: […]` | 这次请求的编号，每次都不一样。在开发者社区提问时附上 |
| `from ip: …` | 企业微信看到的你的公网 IP。报 60020 时把它加进可信 IP（[第 4 章](ch04-trusted-ip.md)） |
| `more info at …?e=40014` | 官方错误码查询页，`e=` 后面就是错误码 |

不是每个报错都有后三段：[第 4 章](ch04-trusted-ip.md)用 43 位长的假 token 调接口，errmsg 只有 `invalid access_token`。

### 查一个错误码的地方

| 地方 | 地址 | 要不要登录 | 核对情况 |
|---|---|---|---|
| 本书 [附录 B](appendix-b-errcodes.md) | | 不用 | 和各章一致，按类别排 |
| 官方全局错误码 | `https://developer.work.weixin.qq.com/document/path/90313` | 不用 | ✅ 页面公开。`Ctrl+F` 搜数字；常见的码后面有「查看帮助」，点开是排查清单（例如 45009 的帮助写了 Secret 错多次会封 IP 一小时，40058 的帮助写了撤回要用发消息的同一个应用） |
| 错误码查询工具 | `https://open.work.weixin.qq.com/devtool/query?e=错误码`，就是 errmsg 里 more info 的链接 | 要 | 2026-12-17 用 curl 实测：`open.work.weixin.qq.com/devtool/query?e=40014` 302 跳到 `developer.work.weixin.qq.com/devtool/query?e=40014`，再 302 跳到开发者中心登录页。全局错误码页左侧导航里叫「服务端 API 错误码查询工具」。⚠ 登录后显示什么未实机验证 |
| 开发者社区 | 在开发者中心搜索 | 搜索不用 | 不是官方说明，引用时注明来源 |

[第 1 章](ch01-what-is-app-message.md) 1.8 节和 [第 7 章](ch07-check-result.md) 7.2 节都提到这个链接：打开时要先用企业微信扫码登录。

查的顺序：errmsg 的错误说明 → 附录 B → 官方全局错误码页和「查看帮助」 → 还不行，带上 hint 去社区提问。

## C.4 官方接口调试工具

官方页面上能找到三个工具（2026-12 抓取页面时看到的链接和名称）：

| 工具 | 在哪里 | 能做什么（按页面上的名称和说明） | 什么时候用 |
|---|---|---|---|
| 接口调试工具 | 「发送应用消息」文档标题旁的「调试工具」链接，地址 `https://developer.work.weixin.qq.com/devtool/interface/alone?id=10167` | 在网页上填参数直接调接口、看返回。接收消息文档（90238）也说可以用它调试回调：「建立连接 > 接收消息」 | 怀疑「是不是我的 C# 代码写错了」：网页上调通了、程序调不通，问题在代码；网页上也不通，问题在参数、权限或后台配置 |
| 错误码查询工具 | 同 C.3 | 输入错误码看说明 | 和全局错误码页对照 |
| 频率自助解封工具 | 全局错误码页导航「服务端 API 频率解封工具」，45009 的帮助里叫「频率自助解封工具」，地址 `https://open.work.weixin.qq.com/wwopen/devtool/checkCorpSpamBlock` | 45009 的帮助说部分频率拦截可以自助解封。具体能解封哪些 ⚠ 未核实 | 碰到 45009 又急着用 |

⚠ 2026-12-17 用 curl 访问接口调试工具，302 跳到开发者中心登录页，三个工具都要用企业微信扫码登录，本书没有实机验证：界面、能填哪些参数以实际为准。用调试工具调 `message/send` 时要当它会真的执行：消息会真的发到员工手机上，`touser` 先写你自己。

## C.5 怎样确认接收人：可见范围检查清单

谁能收到由应用的可见范围决定（[第 3 章](ch03-visibility.md)）。员工说没收到、或者 invalid 字段里有人时，按这张清单逐项查。

![确认接收人：从请求里的名单到真正收到的人](images/appendix-c-01-确认接收人.png)

返回里只有「没收到的」名单，第 ② 层的后一种和第 ④ 层在返回里都看不出来，所以清单要查到后台和发送记录。

| 顺序 | 查什么 | 怎样查 | 依据 |
|---|---|---|---|
| 1 | 返回的 errcode | 81013 是全部无效，82001 是根本没写接收人 | [第 13 章](ch13-invalid-receivers.md) |
| 2 | 返回的 `invaliduser`、`invalidparty`、`invalidtag`、`unlicenseduser` | 他在不在里面。账号统一是小写，对照时两边都转小写 | [第 13 章](ch13-invalid-receivers.md) 13.6 节 |
| 3 | 改的是不是「通知助手」这个应用的可见范围 | 管理后台「应用管理」→「通知助手」→ 可见范围（⚠ 界面未实机验证）。程序里 agentid 和 Secret 要是同一个应用的 | [第 2 章](ch02-create-app.md)、[第 3 章](ch03-visibility.md) |
| 4 | 他本人或他的部门在不在可见范围里 | 选部门包含下级部门，**不包含上级部门**；单独选的成员不会跟着调部门变化 | [第 3 章](ch03-visibility.md) 3.1、3.5 节 |
| 5 | 发给部门时：是不是只写了上级部门 | 发给部门是否包含下级部门，官方没写（模拟接口按包含处理，⚠ 真实服务器未实测）。保险写法是把下级部门也写进 toparty | [第 10 章](ch10-send-to-party.md) |
| 6 | 发给部门时：部门本身在不在范围里 | 部门是可见范围的上级（例如根部门 1）时，模拟接口整个部门算无效（⚠ 模拟接口的规则）。**发给根部门不等于发给全公司** | [第 10 章](ch10-send-to-party.md) |
| 7 | 发给标签时：他在不在标签里、在不在可见范围里 | 标签里范围外的人收不到，返回里也看不出来（⚠ 模拟接口的规则）。后台核对标签成员 | [第 11 章](ch11-send-to-tag.md) |
| 8 | 用 `@all` 时 | `@all` 只发给可见范围内的人。必须是单独写的小写 `@all` | [第 12 章](ch12-send-to-all.md) |
| 9 | 刚改了可见范围 | 生效时间官方没写（⚠ 未核实），等几分钟再试 | [第 3 章](ch03-visibility.md) 3.5 节 |
| 10 | 账号对不对 | 账号（userid）不是姓名、不是手机号；员工离职删除后账号失效；业务系统里的账号可能和企业微信不一致 | [第 13 章](ch13-invalid-receivers.md)、[第 14 章](ch14-receivers-from-db.md) |

在模拟接口上还可以用 `GET mock/messages` 直接看投递给了谁（只有模拟接口有，[附录 A](appendix-a-api-list.md) A.7）；也可以读模拟接口窗口里的 `[收到]` 行。真实企业里只能在后台看可见范围、到员工手机上看。

## C.6 在自己电脑上运行本书的模拟接口

本书的成功输出大多是在模拟接口上得到的。模拟接口是一个 Python 小程序，按官方文档的格式返回数据，示例企业「示例科技有限公司」的部门、成员、标签都在里面（[第 3 章](ch03-visibility.md) 3.4 节）。在自己电脑上运行它，你可以不连真实企业，照着书反复做、故意改坏，不会给同事发出测试消息。

![在自己电脑上跑模拟接口：两个窗口，改一处地址](images/appendix-c-02-模拟接口怎样接到程序上.png)

示意图，窗口里的内容是节选。左边窗口一直开着，右边窗口每改一次代码运行一次。

⚠ 以下 Windows 上的步骤未实机验证。模拟接口本身在沙箱（Linux，Python 3.11）里实测过，下面贴的返回都是在那里得到的。

### 准备

| 步骤 | 做法 |
|---|---|
| 1 | 到 python.org 下载 Python 3 的 Windows 安装包。模拟接口只用 Python 自带的库，不用装别的包 |
| 2 | 安装时勾选「Add python.exe to PATH」 |
| 3 | 打开 PowerShell，输入 `py --version`，显示 `Python 3.x.x` 就装好了 |
| 4 | 把本书仓库里的 `tools\mock_wecom.py` 和整个 `tools\mock\` 文件夹复制到 `D:\wecom-msg\tools\`，`mock_wecom.py` 和 `mock` 文件夹要在同一层 |

### 启动

```
PS D:\wecom-msg> $env:MOCK_PORT = "18080"
PS D:\wecom-msg> py tools\mock_wecom.py
```

| 现象 | 说明 |
|---|---|
| 启动后没有任何提示，光标停住 | 正常，它在等请求。这个窗口不要关 |
| 每收到一个请求，窗口里多一行 | 格式是「方法 地址 请求体」，投递时再多一行 `[收到] zhangsan 张三  text  …`，还有 `[丢弃]`、`[不重复投递]`、`[撤回]`、`[截断]`。正文里 `SHOWMOCK=1` 看到的就是这些行 |
| 窗口里的中文是乱码 | 先执行 `$env:PYTHONIOENCODING = "utf-8"` 再启动（⚠ 未实机验证） |
| 只接受本机的请求 | 它只监听 `127.0.0.1`，别的电脑连不上 |
| 不设 `MOCK_PORT` | 用默认端口 18080 |
| 停止 | 按 `Ctrl+C`；停不下来就直接关窗口 |
| 每次启动数据都恢复原样 | 发过的消息、上传的文件都只存在内存里。msgid 每次从 `MOCK_MSG_000001` 重新编号，上次运行的 msgid 这次撤回会报 40035（[第 28 章](ch28-recall.md)） |

在另一个 PowerShell 窗口里用 curl 试一下：

```
PS D:\wecom-msg> curl.exe -s "http://127.0.0.1:18080/cgi-bin/gettoken?corpid=ww1234567890abcdef&corpsecret=test"
{"errcode": 0, "errmsg": "ok", "access_token": "MOCK_ACCESS_TOKEN_0001_0123456789abcdef", "expires_in": 7200}
PS D:\wecom-msg> curl.exe -s "http://127.0.0.1:18080/cgi-bin/mock/messages"
{"errcode": 0, "errmsg": "ok", "messages": [{"msgid": "MOCK_MSG_000001_vcT8gGc7dFb4bxT35ONjBDz9", "msgtype": "text", "to": ["zhangsan"], "recalled": false}]}
```

返回是沙箱里实测的（2026-12-17，端口 18040，第二条之前先用 curl 给张三发过一条文本）；PowerShell 里的写法 ⚠ 未实机验证。

### 把程序接到模拟接口上

只改一处：`BaseAddress` 的地址。

| 原来 | 改成 |
|---|---|
| `new Uri("https://qyapi.weixin.qq.com/cgi-bin/")` | `new Uri("http://127.0.0.1:18080/cgi-bin/")` |

端口和 `MOCK_PORT` 一致；是 `http`，不是 `https`（模拟接口没有证书）。企业 ID 和 Secret 不用改：模拟接口只要求企业 ID 以 `ww` 开头、Secret 不为空（Secret 写 `wrong` 时返回 40001，用来演示）。本书沙箱里的运行脚本 `tools/run.sh` 做的也是这件事：把 `.cs` 文件里的 `https://qyapi.weixin.qq.com/cgi-bin/` 全部换成 `http://127.0.0.1:端口/cgi-bin/`。**练完记得改回去**，否则程序上线后还在连你自己的电脑。

### MOCK_* 开关

在启动模拟接口**之前**设置环境变量，改了要重新启动。`$env:` 设的变量只在这个 PowerShell 窗口里有效：

```
PS D:\wecom-msg> $env:MOCK_VISIBLE = "party=1"
PS D:\wecom-msg> py tools\mock_wecom.py
```

```
PS D:\wecom-msg> Remove-Item Env:MOCK_VISIBLE
```

| 开关 | 实现在 | 作用 | 正文哪一章用 |
|---|---|---|---|
| `MOCK_PORT` | `core.py` | 端口，默认 18080 | 全书 |
| `MOCK_VISIBLE` | `h_50_message.py` | 可见范围，默认 `party=2`（销售部，含华东区）；例如 `party=1`、`party=3;user=sunqi`、`tag=1` | [3](ch03-visibility.md)、[10](ch10-send-to-party.md)、[12](ch12-send-to-all.md) |
| `MOCK_UNLICENSED` | `h_50_message.py` | 逗号分隔的账号，这些人在可见范围内但没有接口许可，进 `unlicenseduser` | [7](ch07-check-result.md)、[13](ch13-invalid-receivers.md)、[14](ch14-receivers-from-db.md) |
| `MOCK_BLOCK_IP=1` | `h_03_trusted_ip.py` | 除 `gettoken` 外要 token 的接口都返回 60020 | [4](ch04-trusted-ip.md)、[7](ch07-check-result.md) |
| `MOCK_TOKEN_TTL=秒` | `core.py` | token 有效秒数，默认 7200；设成 3 演示 42001 | [5](ch05-access-token.md)、[31](ch31-retry-and-recall.md) |
| `MOCK_PER_MINUTE`、`MOCK_PER_HOUR` | `h_50_message.py` | 同一成员每分钟、每小时最多收几条，默认 30、1000；超出的打印 `[丢弃]`，接口照样返回 0 | [29](ch29-send-limits.md) |
| `MOCK_RATE_LIMIT=N` | `core.py` | 除 `gettoken` 外，第 N+1 次调用起返回 45009 | [29](ch29-send-limits.md) |
| `MOCK_RECALL_EXPIRED=1` | `h_50_message.py` | 所有撤回都返回 42052 | [28](ch28-recall.md)、[31](ch31-retry-and-recall.md) |
| `MOCK_MEDIA_FORMAT=1` | `h_62_media_format.py` | 上传时检查文件头（AMR、MP4、PNG/JPEG），不符合返回 40004 | [22](ch22-send-voice-video.md) |
| `MOCK_SLOW_REPLY=N`、`MOCK_SLOW_REPLY_SECONDS` | `h_61_slow_reply.py` | 前 N 个 `message/send` 先投递、再晚几秒（默认 3）回复 | [26](ch26-duplicate-check.md) |
| `MOCK_SLOW_SEND=N`、`MOCK_SLOW_SEND_SECONDS` | `h_631_slow_send.py` | 同上，默认晚 15 秒 | [31](ch31-retry-and-recall.md) |
| `MOCK_NET_BREAK_AFTER=N` | `h_630_net_break.py` | 前 N 个 `message/send` 正常，之后收到请求直接断开连接（程序记成 -99） | [30](ch30-notice-to-users.md) |
| `MOCK_DELAY=秒` | `core.py` | 每个请求（包括 `gettoken`）都先等这么多秒 | 只提到 |
| `MOCK_SLOW_FIRST=N`、`MOCK_SLOW_SECONDS` | `h_11_slow_first.py` | 只有前 N 个请求先等再处理，默认 5 秒 | 正文没有用 |

模拟接口能帮你确认的是**代码逻辑**：请求体写对了没有、errcode 检查有没有漏、数据库写对了没有。它有几条规则是自己定的（各 `h_*.py` 文件开头标了 ⚠，例如发给部门包含下级部门、接收人全空返回 82001、撤回不存在的 msgid 返回 40035、不认识的地址返回 errcode 404），真实服务器的行为要在真实企业里看。

## C.7 「消息没收到」排查流程

员工说没收到时，按这张图从上往下查。每一步的依据在 C.5 的清单和 [附录 B](appendix-b-errcodes.md) B.11 节。

```mermaid
graph TB
    A["员工说没收到"] --> B{"这次发送的<br/>errcode 是 0 吗"}
    B -- 不是 --> C["按附录 B 查 errcode<br/>改好再发"]
    B -- 是 --> D{"他在 invaliduser 或<br/>unlicenseduser 里吗"}
    D -- 在 --> E["查可见范围、账号、许可<br/>第 3、13 章"]
    D -- 不在 --> F{"是按部门、标签<br/>或 @all 发的吗"}
    F -- 是 --> G["后台核对他在不在<br/>部门、标签和可见范围里"]
    F -- 不是 --> H{"那一分钟给他发了<br/>超过 30 条吗"}
    G --> H
    H -- 是 --> I["超出的被丢弃<br/>合并或放慢，第 29 章"]
    H -- 不是 --> J{"开了重复检查<br/>内容和上次一样吗"}
    J -- 是 --> K["被重复检查挡掉<br/>内容带上编号，第 26 章"]
    J -- 不是 --> L["问他在哪里看<br/>微信插件、旧版本客户端"]
```

最后一步的几种情况（微信插件只收 20 字节文本、微工作台不显示 markdown 和模板卡片、客户端低于 3.1.6）都 ⚠ 未实机验证，见 [第 15 章](ch15-send-text.md)、[第 16 章](ch16-send-markdown.md)、[第 24 章](ch24-card-text-notice.md)。要查「那一分钟发了几条」，用 [第 29 章](ch29-send-limits.md) 29.5 节的 `02-per-minute.sql`，前提是发送时每条都写进了 `dbo.MessageLog`（[第 28 章](ch28-recall.md)）。

## C.8 排查顺序小结

| 步骤 | 做什么 | 依据 |
|---|---|---|
| 1 | 按 C.2 打印地址、请求体、状态码和返回原文 | 第 6、7 章 |
| 2 | HTTP 不是 2xx：查地址（https、接口名、方法） | 第 1、7 章 |
| 3 | 取 token 那一步的 errcode 是不是 0 | 第 5、7 章 |
| 4 | 拿第一个非 0 的 errcode 查附录 B | 附录 B |
| 5 | 40013、40001、60020、48002、301002：查后台配置（企业 ID、Secret、可信 IP、AgentId） | 第 2、4 章 |
| 6 | 81013、82001、40035 等：对照请求体和各章的接口原始格式 | 第 8–28 章 |
| 7 | 返回 0 但有人没收到：按 C.5 清单和 C.7 流程图查 | 第 3、13、26、29 章 |
| 8 | 还不行：在模拟接口上复现，确认代码逻辑；再用官方调试工具，或带上 hint 去社区问 | C.4、C.6 |

---

> 返回 [目录](../README.md)
