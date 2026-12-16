# 附录 C 调试方法

这个附录讲接口调不通时怎样一步步找原因：先看哪三样，怎样把它们打印出来，去哪里查错误码，怎样在自己电脑上运行本书的模拟接口，怎样用 SQL 核对数据库。

怎样用：程序出错时，先按 C.1 打印三样东西；拿到 errcode 去 [附录 B](appendix-b-errcodes.md) 查；附录 B 里查不到或说法对不上，再按 C.3、C.4 查官方页面；想离开真实企业反复练习，按 C.5 运行模拟接口；数据库里的数据对不上，用 C.6 的查询。

## C.1 出错时先看哪三样

![出错时先看三样：地址、请求体、返回原文](images/appendix-c-01-出错时先看三样.png)

| 看什么 | 为什么 | 常见的问题 | 相关章节 |
|---|---|---|---|
| ① 地址 | 地址错了，请求根本到不了接口 | 写成 `http://`（301）；接口名拼错（404 空正文）；`access_token=` 后面是空的（41001）；GET 的参数名大小写不对（86201） | [第 1 章](ch01-what-is-appchat.md)、[第 6 章](ch06-check-errcode.md)、[第 11 章](ch11-get-chat.md) |
| ② 请求体 | 你以为发出去的，和真正发出去的可能不一样 | 字段名写成 `userList`（86204）、`addUserList`（返回 0 但没生效）；数组写成了字符串；`safe` 放错了层；中文被转成 `\uXXXX` | [第 5 章](ch05-post-json.md)、[第 13 章](ch13-add-members.md)、[第 26 章](ch26-send-file.md) |
| ③ 返回原文 | HTTP 状态码说明请求有没有到接口，errcode 说明事情办没办成 | 只看了 HTTP 200 就以为成功；只打印了程序自己写的「失败」两个字，丢了 errmsg 里的 from ip | [第 6 章](ch06-check-errcode.md) |

看的顺序：

```mermaid
graph TB
    A["打印地址、请求体、返回原文"] --> B{"HTTP 状态码<br/>是 2xx 吗"}
    B -- 不是 --> C["请求没到接口<br/>对照文档查地址"]
    B -- 是 --> D{"errcode 是 0 吗"}
    D -- 不是 --> E["拿 errcode 查附录 B<br/>再对照请求体"]
    D -- 是 --> F["接口办成了<br/>效果不对看附录 B 的<br/>返回 0 一类"]
```

还要记住一条：**一个程序里第一个出错的地方才是真正的原因**。取 token 失败了没发现，后面的接口会报 41001，把你带偏（[第 6 章](ch06-check-errcode.md) 6.1 节）。所以每次调用后都检查 errcode，第一个错就停。

## C.2 打印原始请求体和返回原文

本书正文的程序出错时只打印返回的 JSON（第 6 章那一行 `Console.WriteLine(x.ToJsonString())`）。调不通时，把三样都打印出来。下面的程序把两章的写法合在一起：

| 写法 | 出处 | 作用 |
|---|---|---|
| 请求体先放进变量 `body`，用 `JsonSerializer.Serialize(body, json)` 打印，再用同一个 `body` 和 `json` 发送 | [第 5 章](ch05-post-json.md)练习 1、练习 2 | 打印出来的就是发出去的，字段名、中文都和实际请求一致 |
| `ReadAsStringAsync()` 先读成字符串，再 `JsonNode.Parse` | [第 6 章](ch06-check-errcode.md) 6.1 节 | 地址错时正文为空，直接 `ReadFromJsonAsync` 会抛 `JsonException`；先读字符串能看到「空」这个事实 |
| 打印 `(int)resp.StatusCode` | [第 6 章](ch06-check-errcode.md) 6.1 节 | 分清是「没到接口」还是「到了但出错」 |

新建控制台项目 `AppCDemo`（建项目的步骤同 [第 4 章](ch04-access-token.md)），把 `Program.cs` 整个替换成：

```csharp
// AppCDemo\Program.cs（附录 C：打印地址、请求体和返回原文）
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

string corpId = "ww1234567890abcdef";   // 换成你的企业 ID
string secret = "自建应用的Secret";       // 换成「群通知助手」应用的 Secret（第 2 章）

var http = new HttpClient { BaseAddress = new Uri("https://qyapi.weixin.qq.com/cgi-bin/") };
// 请求体里的中文原样发出，不转成 \uXXXX（第 5 章 5.4 节讲为什么）
var json = new JsonSerializerOptions(JsonSerializerOptions.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

// ① 取 access_token（第 4 章讲过）
var tokenJson = await http.GetFromJsonAsync<JsonNode>($"gettoken?corpid={corpId}&corpsecret={secret}");
if ((int)tokenJson!["errcode"]! != 0) { Console.WriteLine(tokenJson.ToJsonString()); return; }
string token = (string)tokenJson["access_token"]!;

// ② 地址和请求体先放进变量：打印的和发出去的是同一份（第 5 章练习 1）
string url = $"appchat/send?access_token={token}";
var body = new
{
    chatid = "proj2026",
    msgtype = "text",
    text = new { content = "附录 C 调试用的测试消息" },
};

// ③ 第一样：地址。token 只显示前 8 个字符，日志里不留完整的凭证
string shown = token.Length > 8 ? url.Replace(token, token[..8] + "…") : url;
Console.WriteLine($"地址：{http.BaseAddress}{shown}");
// ④ 第二样：请求体。用发送时同一个 json 设置序列化，打印出来的就是发出去的
Console.WriteLine($"请求体：{JsonSerializer.Serialize(body, json)}");

var resp = await http.PostAsJsonAsync(url, body, json);
// ⑤ 第三样：返回原文。先按字符串读：地址错时正文是空的，这样不会在解析时抛 JsonException（第 6 章 6.1 节）
string text = await resp.Content.ReadAsStringAsync();
Console.WriteLine($"HTTP {(int)resp.StatusCode}，返回原文：{text}");
if (text.Length == 0) { Console.WriteLine("正文是空的：请求没到接口，先对照官方文档检查地址"); return; }

// ⑥ 原文看过了，再解析、判断 errcode
var result = JsonNode.Parse(text);
if ((int)result!["errcode"]! != 0) { Console.WriteLine($"出错了：errcode {result["errcode"]}，到附录 B 查含义"); return; }
Console.WriteLine("发送成功");
```

配套代码在 `code/appendix-c/Step1-RawDump/`。

### 运行结果

```
PS D:\wecom-chat\AppCDemo> dotnet run
```

连模拟接口（模拟接口实测；沙箱里模拟接口的端口是 18200，你的电脑上是你设的 `MOCK_PORT`）：

```
地址：http://127.0.0.1:18200/cgi-bin/appchat/send?access_token=MOCK_ACC…
请求体：{"chatid":"proj2026","msgtype":"text","text":{"content":"附录 C 调试用的测试消息"}}
HTTP 200，返回原文：{"errcode": 0, "errmsg": "ok"}
发送成功
```

连真实服务器（✅ 真实服务器，示例企业 ID 是假的，停在取 token 这一步）：

```
{"errcode":40013,"errmsg":"invalid corpid, hint: [1797461613182033772084327], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

⚠ 真实企业的成功输出未实机验证。

### 改几处看看三样怎样帮你定位

每一处都是在复制出来的 `Program.cs` 上改一行或两行，sed 脚本在 `code/appendix-c/bad/`。

| 改法 | 连哪里 | 实测输出（节选） | 三样里哪一样告诉你原因 |
|---|---|---|---|
| 1：chatid 改成 `other001`（别的应用建的群） | 模拟接口 | `请求体：{"chatid":"other001",…}`；`HTTP 200，返回原文：{"errcode": 86008, "errmsg": "not allowed to operate chat created by other app, …"}`；`出错了：errcode 86008，到附录 B 查含义` | ② 请求体 + ③ errcode：到了接口，群不对 |
| 2：地址改成 `appchat/sendd` | 模拟接口 | `地址：…/appchat/sendd?…`；`HTTP 200，返回原文：{"errcode": 404, "errmsg": "mock: unknown api POST appchat/sendd, …"}` | ① 地址。errcode 404 是模拟接口自己的写法，真实服务器不是这样（下一行） |
| 3：跳过取 token，token 写成 `abc123` | 真实服务器 | `地址：https://qyapi.weixin.qq.com/cgi-bin/appchat/send?access_token=abc123`；`HTTP 200，返回原文：{"errcode":40014,"errmsg":"invalid access_token, hint: […], from ip: 3.93.4.231, …"}` | ③ errcode 40014 + ① 地址里的 token |
| 4：跳过取 token，token 为空，地址改成 `appchat/sendd` | 真实服务器 | `地址：https://qyapi.weixin.qq.com/cgi-bin/appchat/sendd?access_token=`；`HTTP 404，返回原文：`（空）；`正文是空的：请求没到接口，先对照官方文档检查地址` | ③ HTTP 404 + 空正文 → 回到 ① 查地址 |

改法 3、4 是 ✅ 真实服务器实测。改法 4 如果直接用 `ReadFromJsonAsync`，会抛 `JsonException: The input does not contain any JSON tokens`（第 6 章 6.6 节改坏 2）；先读字符串，看到的是明明白白的「HTTP 404，正文为空」。

### 用在你自己的程序里

| 场景 | 怎么做 |
|---|---|
| 某一次调用调不通 | 在这一次调用前后加 ③④⑤ 三行打印，问题解决后删掉 |
| 定时运行的程序（第 31 章） | 出错时把三样写进日志文件，token 照样只写前几位 |
| 上传文件（第 24 章） | multipart 请求体是二进制，不能用 `JsonSerializer` 打印。第 24 章第 2 步的写法是发之前打印各部分的头；或者连模拟接口，在模拟接口窗口里看收到的请求（C.5） |
| 不想改代码 | 连模拟接口，模拟接口窗口里每个请求都会打印方法、地址和请求体（本书正文里的 `SHOWMOCK=1` 输出就是这些行） |

打印时注意：**不要把 Secret 和完整的 access_token 写进日志**。token 2 小时有效，日志被别人看到就能用它调你的接口；Secret 泄露了要到后台重置（[第 2 章](ch02-app-and-visibility.md) 2.6 节、[第 31 章](ch31-scheduled-task.md)）；token 的有效期见 [第 4 章](ch04-access-token.md)。

## C.3 errmsg 里的四段和官方错误码查询页

真实服务器出错时，errmsg 后面跟着几段辅助信息（[第 6 章](ch06-check-errcode.md) 6.3 节）：

```
invalid access_token, hint: [1797461616609661117595267], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=40014
```

| 段 | 怎么用 |
|---|---|
| 错误说明 `invalid access_token` | 帮你猜大概原因。程序里不要用它判断，官方说 errmsg 可能调整 |
| `hint: […]` | 这次请求的编号，每次都不一样。在开发者社区提问时附上 |
| `from ip: …` | 企业微信看到的你的公网 IP。报 60020 时把它加进可信 IP（[第 3 章](ch03-trusted-ip.md)） |
| `more info at …?e=40014` | 官方错误码查询页，`e=` 后面就是错误码 |

不是每个报错都有后三段：第 3 章用 43 位长的假 token 调接口，errmsg 只有 `invalid access_token`。

查一个错误码的地方：

| 地方 | 怎么用 | 要不要登录 | 实测情况 |
|---|---|---|---|
| 本书 [附录 B](appendix-b-errcodes.md) | 按类别找，有本书遇到过的原因和处理办法 | 不用 | 和各章一致 |
| 官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313) | `Ctrl+F` 搜数字。常见的码后面有「查看帮助」，点开是排查清单（例如 48002 的帮助第 7 条写了群聊会话接口的要求，45009 的帮助写了 Secret 错多次会封 IP 一小时） | 不用 | ✅ 页面公开，本书错误码的含义都取自这里（2026-12 用 `tools/doc.py 90313` 抓取核对） |
| errmsg 里的 more info 链接 | 复制到浏览器打开 | 要 | 用 curl 实测：`open.work.weixin.qq.com/devtool/query?e=40014` 302 跳到 `developer.work.weixin.qq.com/devtool/query?e=40014`，再 302 跳到开发者中心登录页。⚠ 登录后显示什么未实机验证 |
| 开发者社区 | 搜错误码数字看别人的情况 | 搜索不用 | 不是官方说明，引用时要注明来源 |

查的顺序：errmsg 的错误说明 → 附录 B → 官方全局错误码页和「查看帮助」 → 还不行，带上 hint 去社区提问。

## C.4 官方接口调试工具

全局错误码页的左侧导航里列着「服务端 API 错误码查询工具」「服务端 API 频率解封工具」「服务端 API 调试工具」三个工具（2026-12 抓取页面时看到）。接口文档页的标题旁也有调试工具的入口（[第 6 章](ch06-check-errcode.md) 6.5 节）。

| 工具 | 能做什么（按名称和第 6 章的说明） | 什么时候用 |
|---|---|---|
| 接口调试工具 | 在网页上填 access_token 和参数，直接调接口，看返回 | 怀疑「是不是我的 C# 代码写错了」：网页上调通了、程序调不通，问题在代码；网页上也不通，问题在参数、权限或后台配置 |
| 错误码查询工具 | 输入错误码看说明，就是 more info 链接打开的页面 | 和全局错误码页对照 |
| 频率解封工具 | 名称是「频率解封」，具体能解封哪些限制 ⚠ 未核实 | 碰到 45009 又急着用时，先看它的说明 |

⚠ 这三个工具都要用企业微信扫码登录，本书没有实机验证，界面、能填哪些参数、调用会不会真的建群发消息都以实际为准。用调试工具调 `appchat/create`、`appchat/send` 时要当它会真的执行：建的群接口不能解散（[第 18 章](ch18-retire-chat.md)），发的消息会真的发到群里。

## C.5 在自己电脑上运行本书的模拟接口

本书的运行结果大多是在模拟接口上得到的。模拟接口是一个 Python 小程序，按官方文档的格式返回数据，示例企业「示例科技有限公司」的成员和三个群都在里面（数据见 [第 1 章](ch01-what-is-appchat.md) 和各章开头）。在自己电脑上运行它，你可以在没有真实企业的情况下照着书反复做、故意改坏，不会在企业里留下测试群。

![在自己电脑上跑模拟接口：两个窗口，一处地址](images/appendix-c-02-模拟接口怎样接到程序上.png)

⚠ 以下 Windows 上的步骤未实机验证。模拟接口本身在沙箱（Linux，Python 3.11）里实测过，命令和输出都是在那里得到的。

### 准备：安装 Python

| 步骤 | 做法 |
|---|---|
| 1 | 到 python.org 下载 Python 3 的 Windows 安装包（模拟接口只用 Python 自带的库，不用装别的包；沙箱里用的是 3.11） |
| 2 | 安装时勾选「Add python.exe to PATH」 |
| 3 | 打开 PowerShell，输入 `py --version`，显示 `Python 3.x.x` 就装好了 |
| 4 | 把本书仓库里的 `tools\mock_wecom.py` 和整个 `tools\mock\` 文件夹复制到 `D:\wecom-chat\tools\`，保持 `mock_wecom.py` 和 `mock` 文件夹在同一层 |

### 启动

```
PS D:\wecom-chat> $env:MOCK_PORT = "18080"
PS D:\wecom-chat> py tools\mock_wecom.py
```

| 现象 | 说明 |
|---|---|
| 启动后没有任何提示，光标停住 | 正常，它在等请求。这个窗口不要关 |
| 每收到一个请求，窗口里多一行 | 格式是「方法 地址 请求体」，例如 `POST /cgi-bin/appchat/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"chatid":"proj2026",…}`。这就是正文里 `SHOWMOCK=1` 看到的内容 |
| 只接受本机的请求 | 它只监听 `127.0.0.1`，别的电脑连不上 |
| 不设 `MOCK_PORT` | 用默认端口 18080 |
| 停止 | 按 `Ctrl+C`；停不下来就直接关窗口（⚠ Windows 上 `Ctrl+C` 的表现未实机验证） |
| 每次启动数据都恢复原样 | 建的群、上传的文件都只存在内存里，关掉就没了 |

先在另一个 PowerShell 窗口里用 curl 试一下（沙箱里用 curl 实测的返回）：

```
PS D:\wecom-chat> curl.exe -s "http://127.0.0.1:18080/cgi-bin/gettoken?corpid=ww1234567890abcdef&corpsecret=test"
{"errcode": 0, "errmsg": "ok", "access_token": "MOCK_ACCESS_TOKEN_0001_0123456789abcdef", "expires_in": 7200}
```

### 把程序接到模拟接口上

只改一处：`BaseAddress` 的地址。

| 原来 | 改成 |
|---|---|
| `new Uri("https://qyapi.weixin.qq.com/cgi-bin/")` | `new Uri("http://127.0.0.1:18080/cgi-bin/")` |

端口和 `MOCK_PORT` 一致；是 `http`，不是 `https`（模拟接口没有证书）。企业 ID 和 Secret 不用改：模拟接口只要求企业 ID 以 `ww` 开头、Secret 不为空。本书沙箱里的运行脚本 `tools/run.sh` 做的也是这件事：把 `.cs` 文件里的 `https://qyapi.weixin.qq.com/cgi-bin/` 全部换成 `http://127.0.0.1:端口/cgi-bin/`。**练完记得改回去**，否则程序上线后还在连你的电脑。

### MOCK_* 开关

在启动模拟接口**之前**设置环境变量，启动时读一次，改了要重新启动。PowerShell 里设置和清除的写法：

```
PS D:\wecom-chat> $env:MOCK_NOT_ROOT = "1"
PS D:\wecom-chat> py tools\mock_wecom.py
```

```
PS D:\wecom-chat> Remove-Item Env:MOCK_NOT_ROOT
```

`$env:` 设的变量只在这个 PowerShell 窗口里有效，关掉窗口就没了。

下表按 `tools/mock/*.py` 的实现写，每个开关都在沙箱里用 curl 实测过：

| 开关 | 实现在 | 作用 | 正文哪一章用 |
|---|---|---|---|
| `MOCK_PORT` | `core.py` | 端口，默认 18080 | 全书（沙箱脚本设置） |
| `MOCK_NOT_ROOT=1` | `h_50_appchat.py` | 模拟「可见范围不是根部门」：`appchat/create`、`update`、`get`、`send` 全部返回 48002；`gettoken`、`media/upload` 照常 | [第 2 章](ch02-app-and-visibility.md)、[第 6 章](ch06-check-errcode.md) |
| `MOCK_BLOCK_IP=1` | `h_03_trusted_ip.py` | 模拟「IP 不在可信 IP 里」：`gettoken` 照常成功，其他要 token 的接口（包括 `media/upload`）返回 60020；token 本身不对时先报 40014 | [第 3 章](ch03-trusted-ip.md)、[第 6 章](ch06-check-errcode.md) |
| `MOCK_RATE_LIMIT=N` | `core.py` | 除 `gettoken` 外，前 N 次调用正常，第 N+1 次起一直返回 45009，直到重启 | [第 12 章](ch12-list-all-chats.md)练习 2、[第 29 章](ch29-send-limits.md)、[第 30 章](ch30-notice-to-chats.md) |
| `MOCK_RATE_WINDOW=秒` | `h_12_rate_window.py` | 和 `MOCK_RATE_LIMIT` 一起用：从窗口内第一次调用开始计时，过了这么多秒计数清零，又能调 N 次。用来演示「45009 以后等一会儿再试」 | [第 29 章](ch29-send-limits.md) |
| `MOCK_TOKEN_TTL=秒` | `core.py` | access_token 的有效秒数，默认 7200。设成 3，过 3 秒再用这个 token 返回 42001 | 正文没有用，可以自己试 42001 |
| `MOCK_DELAY=秒` | `core.py` | 每个请求（包括 `gettoken`）都先等这么多秒再返回，用来试超时 | 正文没有用 |
| `MOCK_SLOW_FIRST=N`、`MOCK_SLOW_SECONDS=秒` | `h_11_slow_first.py` | 只有前 N 个请求慢（`gettoken` 也算一个），默认等 5 秒，后面的恢复正常。用来试「超时后重试一次就好了」 | 正文没有用 |
| `MOCK_MEDIA_CHECK=1` | `h_27_media_check.py` | 上传时检查文件头：`type=voice` 要以 `#!AMR` 开头，`type=video` 第 5～8 字节要是 `ftyp`，不符合返回 40004；发图片、语音、视频、文件时，media_id 的上传 type 和 msgtype 不一致返回 40007 | [第 27 章](ch27-send-voice-video.md) |
| `MOCK_FAIL_USERS` | `core.py` | 只对 `user/get` 起作用，本书的模拟接口没有 `user/get`，设了没有效果 | 不用 |

不用开关也有的固定行为（读代码并用 curl 实测）：

| 情况 | 模拟接口返回 | 和真实服务器的差别 |
|---|---|---|
| 不带任何参数调 `gettoken` | 41004 | 和真实服务器一致（`h_01_gettoken.py` 按真实服务器实测的检查顺序写） |
| 只传 `corpsecret` | 41002 | 一致 |
| 企业 ID 不以 `ww` 开头 | 40013 | 真实服务器按企业是否存在判断 |
| Secret 写成 `wrong` | 40001 | 真实服务器按 Secret 是否正确判断（第 4 章用这一点演示 40001） |
| token 不对、没带 token | 40014、41001 | 格式一致，hint 是 `[mock]`，from ip 是 `127.0.0.1` |
| 地址或方法不认识（`appchat/creat`、用 GET 调 `appchat/send`） | HTTP 200 + errcode 404，**不检查 token** | 真实服务器：不带有效 token 时 HTTP 404 空正文，带假 token 时 40014（第 6 章、C.2） |
| POST 的请求体不是 JSON | 47001 `data format error` | 47001 不在官方全局错误码页里；官方 40058 的帮助写的是「json 不合法」报 40058。真实服务器返回哪个 ⚠ 未实测 |
| 86xxx、40008、44004、45002、40005 等 | 按全局错误码返回（规则写在各个 `h_*.py` 文件开头的注释里） | 真实服务器在这些情况下具体返回哪个码 ⚠ 未实测 |
| 不指定群主 | 固定选 userlist 里的第一个人 | 官方文档说随机选一人 |
| 不填 chatid 建群 | 生成 `wrMockChat000001`、`wrMockChat000002`…… | 真实 chatid 的格式 ⚠ 未实机验证 |
| `other001` 这个群 | 是「别的应用建的群」，get、update、send 都返回 86008 | 用来演示 86008 |

模拟接口能帮你确认的是**代码逻辑**：请求体写对了没有、errcode 检查有没有漏、数据库写对了没有。成功时群里的样子、真实服务器在业务错误上返回哪个码，还是要在真实企业里看。

## C.6 用 SQL 核对数据库

程序报告「成功」或「失败」以后，到数据库里核对一遍，比只看控制台可靠。本书用到三张表：

| 表 | 哪一章建的 | 存什么 |
|---|---|---|
| `dbo.WeComAppChat` | [第 9 章](ch09-save-chatid.md)（第 12、17、18、30 章接着用） | 程序建的群：ChatId、群名、群主、用途、建群时间、是否在用 |
| `dbo.Notice` | [第 30 章](ch30-notice-to-chats.md) | 业务系统写入的通知：用途、类型、内容、状态（pending、sent、failed）、失败次数 |
| `dbo.NoticeSendLog` | [第 30 章](ch30-notice-to-chats.md) | 每发一次写一行：ChatId、ErrCode、ErrMsg、时间。ErrCode 0 是成功，-1 是第 30 章约定的「没调到接口」 |

下面的查询在 SSMS 里先选中 WeComDemo 库再执行，可以一段一段选中按 F5（⚠ SSMS 界面未实机验证）：

```sql
-- code\appendix-c\sql\01-check-queries.sql（附录 C：用 SQL 核对数据库）
-- 在 WeComDemo 库里执行。每一段可以单独选中执行（SSMS 里选中后按 F5）。
SET NOCOUNT ON;

-- ① 程序建过的群（第 9 章的表），在用的排前面
SELECT ChatId, ChatName, OwnerId, Purpose, CreateTime, IsActive
FROM dbo.WeComAppChat
ORDER BY IsActive DESC, CreateTime DESC;

-- ② chatid 里有字母数字以外的字符，或末尾有空格（对应 86001、86003）
--    LEN 不算末尾空格，DATALENGTH 算，两者不相等就是有空格
SELECT ChatId, LEN(ChatId) AS Chars, DATALENGTH(ChatId) AS Bytes
FROM dbo.WeComAppChat
WHERE ChatId LIKE '%[^0-9a-zA-Z]%' OR LEN(ChatId) <> DATALENGTH(ChatId);

-- ③ 同一个用途登记了不止一个启用的群（第 30 章：TOP 1 只会取其中一个）
SELECT Purpose, COUNT(*) AS ActiveChats
FROM dbo.WeComAppChat
WHERE IsActive = 1
GROUP BY Purpose
HAVING COUNT(*) > 1;

-- ④ 通知表各状态有几条（第 30 章：pending 待发送、sent 已发送、failed 放弃）
SELECT Status, COUNT(*) AS Notices
FROM dbo.Notice
GROUP BY Status;

-- ⑤ 没发成功的通知和它们的每一次发送记录
SELECT n.NoticeId, n.Title, n.Status, n.RetryCount, l.ChatId, l.ErrCode, l.ErrMsg, l.SendTime
FROM dbo.Notice AS n
LEFT JOIN dbo.NoticeSendLog AS l ON l.NoticeId = n.NoticeId
WHERE n.Status <> 'sent'
ORDER BY n.NoticeId, l.SendTime;

-- ⑥ 最近 2 天的失败按 ErrCode 汇总，拿 ErrCode 去附录 B 查（-1 是第 30 章自己约定的「没调到接口」）
SELECT ErrCode, COUNT(*) AS Times, MAX(ErrMsg) AS SampleMsg
FROM dbo.NoticeSendLog
WHERE ErrCode <> 0 AND SendTime >= DATEADD(day, -2, SYSDATETIME())
GROUP BY ErrCode
ORDER BY Times DESC;
```

为了让查询 ② 有结果，可以先插两行有问题的 chatid 试试，练完删掉：

```sql
-- code\appendix-c\sql\02-bad-chatid.sql（附录 C：两行有问题的 chatid，用来验证 01 里的查询 ②）
-- 先执行第 30 章的 01-create-tables.sql、02-test-data.sql。练习完删掉这两行。
INSERT INTO dbo.WeComAppChat (ChatId, ChatName, OwnerId, Purpose) VALUES
('proj-2027', N'横线写进了 chatid', 'zhangsan', N'测试横线'),
('proj2027 ', N'末尾多了一个空格', 'zhangsan', N'测试空格');
```

沙箱 SQL Server 实测：依次执行第 30 章的 `01-create-tables.sql`、`02-test-data.sql`、第 31 章的 `answer1-yesterday-log.sql`（模拟昨天运行了 3 次），再执行上面两个脚本。结果节选（列宽压缩过）：

```
② ChatId     Chars  Bytes
   proj-2027  9      9
   proj2027   8      9
③ （没有结果：每个用途只有一个启用的群）
④ Status   Notices
   failed   2
   pending  2
   sent     3
⑤ NoticeId Title      Status  RetryCount ChatId   ErrCode ErrMsg
   3        结项提醒   failed  3          NULL     -1      没有可用的群（用途：2025项目）
   ……（通知 3 和 5 各 3 行发送记录）
   4        报销截止   pending 0          NULL     NULL    NULL
   5        停车位调整 failed  3          other001 86008   not allowed to operate chat ...
   6        消防演练   pending 2          NULL     NULL    NULL
⑥ ErrCode Times SampleMsg
   -1      3     没有可用的群（用途：2025项目）
   86008   3     not allowed to operate chat ...
```

| 查询 | 看到什么说明有问题 | 怎么办 |
|---|---|---|
| ① | 想找的群不在表里 | chatid 只在建群时返回一次。表里没有又找不回来，只能重新建群（[第 9 章](ch09-save-chatid.md)） |
| ② | 有结果：`proj-2027` 有横线；`proj2027` 的 Bytes 比 Chars 多 1，末尾有空格 | 横线的 chatid 建群时就会 86001，这一行多半是手工录错的；有空格的调接口会 86003，改成正确的值（[第 8 章](ch08-custom-chatid.md)、[第 11 章](ch11-get-chat.md)） |
| ③ | 有结果 | 一个用途只留一个启用的群，其他的 `IsActive = 0`（[第 30 章](ch30-notice-to-chats.md)踩坑警告） |
| ④ | `pending` 越积越多 | 定时任务是不是没在运行（[第 31 章](ch31-scheduled-task.md) 31.4 节） |
| ⑤ | `failed` 的通知 | 看最后一次的 ErrCode 和 ErrMsg，处理完把状态改回 `pending`、`RetryCount` 改回 0，下次运行会重发。改之前先确认它真的没发出去（第 30 章踩坑警告） |
| ⑥ | 同一个 ErrCode 很多 | -1：查群表和网络；86008、86003：查群表里的 chatid；45009：发送太密（[第 29 章](ch29-send-limits.md)）。其他码查 [附录 B](appendix-b-errcodes.md) |

要核对「表里的群」和「企业微信里的群」是否一致，用第 12 章的程序逐个调 `appchat/get`；SQL 只能看到表里的数据。

## C.7 排查顺序小结

| 步骤 | 做什么 | 依据 |
|---|---|---|
| 1 | 按 C.2 打印地址、请求体、返回原文 | 第 5、6 章 |
| 2 | HTTP 不是 2xx：查地址（https、接口名、方法） | 第 1、6 章 |
| 3 | 取 token 那一步的 errcode 是不是 0 | 第 4、6 章 |
| 4 | 拿第一个非 0 的 errcode 查附录 B | 附录 B |
| 5 | 40013、40001、48002、60020：查后台配置（企业 ID、Secret、可见范围、可信 IP） | 第 2、3 章 |
| 6 | 86xxx、40035 等：对照请求体和接口原始格式 | 第 7～28 章 |
| 7 | 返回 0 但效果不对：用 `appchat/get` 看群的实际状态，查数据库，到手机上看 | 第 11、12 章，C.6 |
| 8 | 还不行：在模拟接口上复现，确认代码逻辑；再用官方调试工具或带上 hint 去社区问 | C.4、C.5 |

---

[返回目录](../README.md)
