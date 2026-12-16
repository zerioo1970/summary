# 第 10 章 刚建的群看不到怎么办

## 这一章解决什么问题

程序建群返回了 `errcode 0`，chatid 也存进了数据库，可是同事说：「我手机上没看到这个群啊。」

这不是你的程序出错了。官方文档在建群接口的最后写了一句：刚创建的群，如果没有下发消息，在旧版本企业微信上可能不会出现。这一章讲清楚为什么会这样，然后把建群程序改成**建群后马上发一条欢迎消息**，让群出现在每个成员的会话列表里。

## 开始之前

- 前面几章你已经会了：
  - 第 7 章：用 `appchat/create` 建群；
  - 第 8 章：自己指定 chatid，本章用 `proj2027001`；
  - 第 9 章：建群成功后把 chatid 写进 SQL Server 的 `dbo.WeComAppChat` 表。
- 本章的程序**不连数据库**，只演示「建群 → 发消息」两次调用。实际使用时，把第 9 章写库的那几行放在两次调用中间（代码里用注释标出了位置）。
- 需要的环境：Windows + VS 2026 + .NET 10 SDK。
- 本章预计用时：35 分钟。

本章的新概念只有一个：**发第一条消息激活群**。发消息用的 `appchat/send` 这里只用最简单的文本消息，第 19 章再细讲。

---

## 10.1 现象

| 你看到的 | 同事看到的 |
|---|---|
| 程序输出 `建群成功，chatid：proj2027001` | 企业微信的「消息」列表里没有这个群 |
| 用第 11 章的 `appchat/get` 能查到群名、成员 | 搜索群名也可能找不到（⚠ 未实机验证） |

官方文档的原话转述：刚创建的群，如果没有下发消息，在**旧版本**企业微信终端上可能不会出现该群（[创建群聊会话](https://developer.work.weixin.qq.com/document/path/90245)，内容已转述）。

文档没有说哪个版本算「旧版本」，也没说新版本一定会显示（⚠ 未核实）。你的企业里总会有人没升级客户端，所以本书的做法是：**不管什么版本，建群后都发一条消息**。

## 10.2 原理：群「建好了」和群「出现在手机上」是两件事

![张三手机上的会话列表：发第一条消息前后](images/ch10-01-发消息前后的会话列表.png)

企业微信的「消息」页是一个**会话列表**：按最近一条消息的时间排序，列出你参与的聊天。一个群出现在这个列表里，靠的是「有消息」。

![群「建好了」和群「出现在手机上」是两件事](images/ch10-02-群在服务器上和手机上.png)

| 时刻 | 服务器上 | 成员手机上 |
|---|---|---|
| ① `appchat/create` 返回 0 | 群已经存在，chatid 可以用来查、改、发消息 | 旧版本客户端可能还没有这个群 |
| ② `appchat/send` 返回 0 | 群里有了第一条消息，服务器把它推送给成员 | 收到消息，群出现在会话列表最上面 |

用你熟悉的东西对照：这很像邮件系统里新建了一个邮件组。组建好了，但组员的收件箱里什么都没有，只有等第一封发给这个组的邮件到了，大家才知道「有这么个组」。

所以这一章的程序是两次调用，**顺序不能反**：

```mermaid
graph TB
    A["① 取 access_token"] --> B["② appchat/create 建群"]
    B --> C{"errcode 是 0 吗"}
    C -- 不是 --> D["输出错误，结束<br/>群没建，不发消息"]
    C -- 是 --> E["第 9 章：chatid 写进数据库<br/>本章省略"]
    E --> F["③ appchat/send<br/>发欢迎消息"]
    F --> G{"errcode 是 0 吗"}
    G -- 是 --> H["完成：群出现在<br/>成员的会话列表里"]
    G -- 不是 --> I["群已建好，消息没发出去<br/>要补发（练习 2）"]
```

## 10.3 接口原始格式：appchat/send 的最简文本消息

### 请求

```
POST https://qyapi.weixin.qq.com/cgi-bin/appchat/send?access_token=ACCESS_TOKEN
```

请求体：

```json
{
  "chatid": "proj2027001",
  "msgtype": "text",
  "text": {
    "content": "大家好，「2027年彩超新品项目群」已建好，项目通知会发在这里。"
  }
}
```

| 参数 | 必填 | 说明 |
|---|---|---|
| chatid | 是 | 发到哪个群。**必须是本应用建的群** |
| msgtype | 是 | 消息类型，文本消息固定写 `text` |
| text.content | 是 | 消息内容，最长 2048 个字节，可以用 `\n` 换行 |
| safe | 否 | 是否保密消息，0 否 1 是，默认 0。本章不写 |

注意 `text` 是一个**嵌套的对象**，`content` 在它里面，不和 chatid 平级。其他字段（`mentioned_list` @人、其他消息类型）第 19–28 章讲。

### 返回

```json
{
  "errcode": 0,
  "errmsg": "ok"
}
```

返回里只有 errcode 和 errmsg，没有消息编号。

### 权限和限制

| 项 | 内容 |
|---|---|
| 谁能调用 | 只允许企业自建应用调用，且应用的可见范围必须是根部门 |
| 能发到哪些群 | chatid 所代表的群必须是该应用所创建 |
| 频率 | 每企业每分钟不超过 2 万人次（100 人的群发一条算 100 人次）；每个成员每分钟最多收同一应用 200 条，**超过的消息被丢弃，接口不报错**（第 29 章）。建群时发一条欢迎消息远远用不完 |

以上依据官方文档 [应用推送消息](https://developer.work.weixin.qq.com/document/path/90248)，内容已转述。

## 10.4 第 1 步：建群后马上发一条欢迎消息

建项目 `Ch10Demo`（方法同第 7 章），`Program.cs` 整个替换成：

```csharp
// Ch10Demo\Program.cs（第 1 步：建群后马上发一条欢迎消息）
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

string chatId = "proj2027001";          // 第 8 章的命名规则：proj + 项目编号
string chatName = "2027年彩超新品项目群";

// ② 建群（第 7、8 章讲过）
var createResp = await http.PostAsJsonAsync($"appchat/create?access_token={token}", new
{
    name = chatName,
    owner = "zhangsan",
    userlist = new[] { "zhangsan", "lisi", "wangwu" },
    chatid = chatId,
}, json);
var created = await createResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)created!["errcode"]! != 0) { Console.WriteLine($"建群失败：{created.ToJsonString()}"); return; }
Console.WriteLine($"建群成功，chatid：{chatId}");
// （第 9 章在这里把 chatid 写进数据库，本章省略）

// ③ 马上往群里发一条文本消息，让群出现在成员的会话列表里（appchat/send 第 19 章细讲）
var sendResp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = chatId,                    // 发到哪个群：就用刚建好的那个
    msgtype = "text",                   // 消息类型：文本
    text = new { content = $"大家好，「{chatName}」已建好，项目通知会发在这里。" },
}, json);
var sent = await sendResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)sent!["errcode"]! != 0) { Console.WriteLine($"欢迎消息发送失败：{sent.ToJsonString()}"); return; }
Console.WriteLine("欢迎消息已发出");
```

### 运行

```
PS D:\wecom-chat\Ch10Demo> dotnet run
```

### 运行结果（模拟接口实测）

```
建群成功，chatid：proj2027001
欢迎消息已发出
```

**看到什么算对**：两行都出现。连真实企业时，张三、李四、王五的会话列表最上面出现「2027年彩超新品项目群」，最后一条消息是欢迎语（⚠ 手机上的显示效果未实机验证；真实企业的成功输出也未实机验证）。

模拟接口按顺序收到了三个请求：

```
GET /cgi-bin/gettoken?corpid=ww1234567890abcdef&corpsecret=%E8%87%AA%E5%BB%BA%E5%BA%94%E7%94%A8%E7%9A%84Secret 
POST /cgi-bin/appchat/create?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"name":"2027\u5E74\u5F69\u8D85\u65B0\u54C1\u9879\u76EE\u7FA4","owner":"zhangsan","userlist":["zhangsan","lisi","wangwu"],"chatid":"proj2027001"}
POST /cgi-bin/appchat/send?access_token=MOCK_ACCESS_TOKEN_0001_0123456789abcdef {"chatid":"proj2027001","msgtype":"text","text":{"content":"\u5927\u5BB6\u597D\uFF0C\u300C2027\u5E74\u5F69\u8D85\u65B0\u54C1\u9879\u76EE\u7FA4\u300D\u5DF2\u5EFA\u597D\uFF0C\u9879\u76EE\u901A\u77E5\u4F1A\u53D1\u5728\u8FD9\u91CC\u3002"}}
```

同一个 access_token 用了两次。token 有效期 7200 秒（第 4 章），一个程序里的几次调用共用一个就行，不用每次重新取。

> 第二次运行这个程序会怎样？chatid `proj2027001` 已经用过，建群返回 86215（第 8 章），程序在建群这一步就停了，不会再发一遍欢迎消息。模拟接口每次启动数据都是新的，所以你在模拟接口上反复运行看不到这个现象。

## 10.5 拆解：两次调用的顺序和检查

| 代码 | 作用 |
|---|---|
| `createResp`、`created`、`sendResp`、`sent` | 两次调用各用一组变量名，不要都叫 `resp`、`result`：同一个作用域里重名会编译报错，改成共用一个变量又容易拿错结果 |
| 建群的 errcode 检查放在发消息之前 | 群没建成功就发消息，只会得到一个让人看不懂的 86003「chatid 不存在」，真正的原因（比如账号写错）被盖住了（10.6 改坏 3） |
| `chatid = chatId` 两次用同一个变量 | 发消息的 chatid 必须是刚建的那个。不要手写第二遍，手写容易打错（10.6 改坏 1） |
| `msgtype = "text"` | 告诉服务器这是文本消息，服务器就去找同名的 `text` 字段 |
| `text = new { content = … }` | 匿名对象里套一个匿名对象，序列化后就是 JSON 里嵌套的 `"text":{"content":"…"}` |
| 欢迎语里用了 `「」` | 中文直角引号是普通字符，不用转义。英文双引号要写成 `\"`，第 19 章细讲 |
| 两次调用之间的注释 | 第 9 章写库的代码放在这里：建群成功就写库，**写完库再发消息**。这样即使发消息失败，chatid 也已经存下来了 |

发消息失败不等于建群失败。第 1 步的程序遇到发送失败时只打印「欢迎消息发送失败」，没说群已经建好了，练习 2 把提示改清楚。

## 10.6 改坏一处试试

### 改坏 1：发消息时 chatid 打错了

把发消息那段的 `chatid = chatId,` 改成手写的 `chatid = "proj2027OO1",`（数字 0 打成了字母 O）。运行结果（模拟接口实测）：

```
建群成功，chatid：proj2027001
欢迎消息发送失败：{"errcode":86003,"errmsg":"chatid not exist, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=86003"}
```

86003 是「参数 chatid 不存在」。群建好了，消息却发给了一个不存在的群。全局错误码里另有一个 40050「chatid不存在」，⚠ 真实服务器在这种情况下返回 86003 还是 40050，未实测。

### 改坏 2：发到别的应用建的群

模拟接口里有一个 `other001`，是别的应用建的。把发消息的 chatid 改成 `"other001"`。运行结果（模拟接口实测）：

```
建群成功，chatid：proj2027001
欢迎消息发送失败：{"errcode":86008,"errmsg":"not allowed to operate chat created by other app, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=86008"}
```

86008 是「非法操作非自己创建的群」。一个应用只能往自己建的群里发消息。如果你们公司有几个自建应用，A 应用建的群，B 应用的 Secret 发不进去。

### 改坏 3：建群失败了，却不检查就去发消息

同时改两处：把建群的 userlist 改成只有张三（建群会失败，第 7 章 86006），再把检查建群 errcode 的那一行 `if ((int)created!["errcode"]! != 0) …` 删掉。运行结果（模拟接口实测）：

```
建群成功，chatid：proj2027001
欢迎消息发送失败：{"errcode":86003,"errmsg":"chatid not exist, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=86003"}
```

这是最难查的一种：屏幕上先说「建群成功」，接着说「chatid 不存在」。真正的原因是 86006（人数不够），可是那次返回没人看，被后面的 86003 盖住了。**每一次调用后都要检查 errcode**，不能只检查最后一次（第 6 章）。

> 三个 86xxx 错误码都是用模拟接口演示的：模拟接口按官方错误码表返回，真实服务器 ⚠ 未实测。

## 10.7 出错了怎么办

| 现象或 errcode | 含义 | 常见原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 建群成功，成员手机上没有这个群 | 群还没有消息 | 旧版本客户端不显示没有消息的群 | 发一条消息（本章）；请同事升级客户端 | ⚠ 未实机验证 |
| 86003 | 参数 chatid 不存在 | chatid 打错；建群其实失败了 | 发消息用建群时的同一个变量；每次调用都检查 errcode | 模拟接口；真实服务器 ⚠ 未实测 |
| 86008 | 非法操作非自己创建的群 | 群是别的应用建的，或者用了另一个应用的 Secret | 用建群的那个应用的 Secret | 模拟接口；真实服务器 ⚠ 未实测 |
| 86215（建群时） | 会话ID已经存在 | 程序第二次运行，群已经建过 | 群已有就不用再建；欢迎消息要补发的话单独发（第 19 章） | 模拟接口；真实服务器 ⚠ 未实测 |
| 40014 | 不合法的 access_token | token 不对 | 重新调 `gettoken` | ✅ 真实服务器 |
| 41001 | 缺少 access_token | 地址里没有 `access_token=` | 检查拼写 | ✅ 真实服务器 |
| 40013 | 不合法的企业 ID | 企业 ID 写错；本章程序连真实服务器时在 gettoken 这一步停下 | 到管理后台「我的企业」复制 | ✅ 真实服务器 |

错误码含义取自官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313)，内容已转述。用 curl 带假 token 调 `appchat/send`（请求体同 10.3），真实服务器返回：

```
{"errcode":40014,"errmsg":"invalid access_token, hint: [1797454449199952304073236], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=40014"}
```

去掉 access_token 后返回：

```
{"errcode":41001,"errmsg":"access_token missing, hint: [1797454450417500541916036], from ip: 3.93.4.231, more info at https://open.work.weixin.qq.com/devtool/query?e=41001"}
```

---

## 🧱 类比

| 群聊会话 | 公司里的对应情况 |
|---|---|
| `appchat/create` 返回 0 | 行政在系统里建好了一个邮件组，组员名单都录进去了 |
| 成员手机上看不到群 | 组员的收件箱里还什么都没有，不知道有这个组 |
| `appchat/send` 发欢迎消息 | 行政给这个组发第一封邮件「本组已建立，以后项目通知发到这里」 |
| 86003 chatid 不存在 | 邮件地址打错了，退信 |
| 先建群、再写库、最后发消息 | 先建组、登记台账、再发通知。通知没发出去，台账里也已经有这个组了 |

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 同事说看不到群，你以为建群失败，又建了一个 | 旧版本客户端不显示没消息的群；重复建群会多出一个同名群（不写 chatid 时） | 先用第 11 章的 `appchat/get` 确认群在不在；建群后马上发一条消息 |
| 屏幕上「建群成功」后紧跟着 86003 | 建群其实失败了，但没检查 errcode 就去发消息（10.6 改坏 3） | 每次调用后都检查 errcode |
| 欢迎消息发失败，程序直接退出，群却留在那里没人知道 | 只提示「发送失败」，没说群已经建好 | 提示里写清 chatid 和「群已建好」，记下来补发（练习 2） |
| 先发消息、后写库，发消息失败时 chatid 丢了 | 程序在发消息那一步 `return`，写库的代码没执行 | 建群成功后**先写库**，再发消息 |
| 欢迎消息里 `@张三` 没有提醒到人 | 文本里写 `@姓名` 只是普通文字 | @人要用 `mentioned_list` 或 `<@userid>`（第 20 章） |

## 🎯 动手练习

### 练习 1：欢迎消息里写上群名和成员人数

把欢迎消息改成两行：

```
欢迎加入「2027年彩超新品项目群」
本群共 3 人，项目通知会发在这里。
```

**验收标准**：

- 群名和人数不手写在消息里，从程序的变量取；
- 程序最后把发出去的消息原样打印出来，能看到是两行；
- 成员名单在代码里只写一次。

### 练习 2：发送失败时说清楚

改第 1 步的程序：欢迎消息发送失败时，输出

```
群已建好（chatid：proj2027001），但欢迎消息没发出去
原因：{…原始返回…}
群可能暂时不显示在成员的会话列表里，请补发一条消息
```

**验收标准**：

- 正常时输出和第 1 步一样；
- 用 10.6 改坏 1 的办法把发消息的 chatid 打错，能看到上面三行；
- 建群失败时仍然输出「建群失败：…」，不会出现「群已建好」。

卡住了看文末参考答案。

## 📌 一句话总结

刚建的群可能不显示，建群成功、存好 chatid 后马上发一条消息。

## 下一章

群建好了，怎样确认群名、群主、成员和你想的一样？第 11 章讲 [查询一个群的信息](ch11-get-chat.md)。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：成员名单放进数组变量，建群用它，人数用 `members.Length`；消息内容先拼好放进变量 `content`，发送和打印都用它。`\n` 是换行。

```csharp
// Ch10Demo\Program.cs（练习 1 参考答案：欢迎消息里写上群名和成员人数）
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

string chatId = "proj2027001";
string chatName = "2027年彩超新品项目群";
string[] members = { "zhangsan", "lisi", "wangwu" };   // 名单只写一次，建群和欢迎消息都用它

// ② 建群
var createResp = await http.PostAsJsonAsync($"appchat/create?access_token={token}", new
{
    name = chatName,
    owner = "zhangsan",
    userlist = members,
    chatid = chatId,
}, json);
var created = await createResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)created!["errcode"]! != 0) { Console.WriteLine($"建群失败：{created.ToJsonString()}"); return; }
Console.WriteLine($"建群成功，chatid：{chatId}");

// ③ 欢迎消息：\n 是换行
string content = $"欢迎加入「{chatName}」\n本群共 {members.Length} 人，项目通知会发在这里。";
var sendResp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = chatId,
    msgtype = "text",
    text = new { content },             // 等于 content = content
}, json);
var sent = await sendResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)sent!["errcode"]! != 0) { Console.WriteLine($"欢迎消息发送失败：{sent.ToJsonString()}"); return; }
Console.WriteLine("欢迎消息已发出：");
Console.WriteLine(content);
```

模拟接口实测输出：

```
建群成功，chatid：proj2027001
欢迎消息已发出：
欢迎加入「2027年彩超新品项目群」
本群共 3 人，项目通知会发在这里。
```

`text = new { content }` 是 `text = new { content = content }` 的简写：变量正好叫 `content`，和 JSON 字段名一样，就可以这样写。⚠ 换行在手机上的显示效果未实机验证。

### 练习 2 参考答案

思路：建群失败和发消息失败是两种不同的情况。建群失败时什么都没发生，直接结束；发消息失败时群已经在了，提示里要有 chatid，让人知道去哪个群补发。

```csharp
// Ch10Demo\Program.cs（练习 2 参考答案：欢迎消息没发出去时说清楚群已经建好了）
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

string chatId = "proj2027001";
string chatName = "2027年彩超新品项目群";

// ② 建群：失败就停，后面没有意义
var createResp = await http.PostAsJsonAsync($"appchat/create?access_token={token}", new
{
    name = chatName,
    owner = "zhangsan",
    userlist = new[] { "zhangsan", "lisi", "wangwu" },
    chatid = chatId,
}, json);
var created = await createResp.Content.ReadFromJsonAsync<JsonNode>();
if ((int)created!["errcode"]! != 0) { Console.WriteLine($"建群失败：{created.ToJsonString()}"); return; }
Console.WriteLine($"建群成功，chatid：{chatId}");

// ③ 发欢迎消息
var sendResp = await http.PostAsJsonAsync($"appchat/send?access_token={token}", new
{
    chatid = chatId,
    msgtype = "text",
    text = new { content = $"大家好，「{chatName}」已建好，项目通知会发在这里。" },
}, json);
var sent = await sendResp.Content.ReadFromJsonAsync<JsonNode>();

// ④ 发送失败时，群已经建好了，不能当成「什么都没发生」。
//    把 chatid 和错误都说清楚，方便人工补发（第 19 章的程序可以单独补发）
if ((int)sent!["errcode"]! != 0)
{
    Console.WriteLine($"群已建好（chatid：{chatId}），但欢迎消息没发出去");
    Console.WriteLine($"原因：{sent.ToJsonString()}");
    Console.WriteLine("群可能暂时不显示在成员的会话列表里，请补发一条消息");
    return;
}
Console.WriteLine("欢迎消息已发出");
```

正常时的输出（模拟接口实测）：

```
建群成功，chatid：proj2027001
欢迎消息已发出
```

把发消息的 chatid 改成 `"proj2027OO1"` 后的输出（模拟接口实测）：

```
建群成功，chatid：proj2027001
群已建好（chatid：proj2027001），但欢迎消息没发出去
原因：{"errcode":86003,"errmsg":"chatid not exist, hint: [mock], from ip: 127.0.0.1, more info at https://open.work.weixin.qq.com/devtool/query?e=86003"}
群可能暂时不显示在成员的会话列表里，请补发一条消息
```

提示里的 chatid 用的是变量 `chatId`，不是发消息时打错的那个，所以显示的是真正建好的群。
