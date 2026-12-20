# 第 4 章 后台准备二：配置企业可信IP

## 这一章解决什么问题

第 3 章拿到了通讯录同步 Secret，但还差一步：企业微信要求你告诉它「哪些电脑或服务器可以用这个 Secret 调接口」，这个名单叫**企业可信IP**。不配的话，Secret 再对也调不通通讯录接口。这一章讲为什么要配、要填哪个 IP、怎样查到它，以及家里宽带 IP 会变带来的麻烦。

## 开始之前

- 前面你已经会了：
  - 第 1 章：企业微信报错时，errmsg 里有一段 `from ip: x.x.x.x`；
  - 第 2 章：Secret 泄露的危害，access_token 是临时凭证；
  - 第 3 章：开启通讯录同步，取得 Secret，并用 `gettoken` 验证过。
- 需要的环境：
  - Windows + VS 2026 + .NET 10 SDK；
  - 企业微信管理员账号（配置可信 IP 要在后台操作）；
  - 想清楚**程序将来在哪台机器上运行**：学习时是你自己的电脑，正式使用时是公司的服务器。
- 本章预计用时：30 分钟。

本章的新概念有三个：**企业可信IP**、**公网 IP 和内网 IP**、**动态 IP**。

---

## 4.1 企业可信IP 是什么

**白话定义**：企业可信IP（也常被叫作 IP 白名单）是你在后台登记的一组公网 IP。企业微信收到通讯录接口的请求时，先看请求是从哪个 IP 发来的，不在名单里就拒绝，返回 60020。

官方文档写明：2022 年 6 月 20 日起，新开启的通讯录同步**必须**配置企业可信IP，只有配置了的 IP 能调用通讯录 API；而且要填本企业服务器的 IP，不允许填第三方服务商的 IP（来源：[通讯录管理概述](https://developer.work.weixin.qq.com/document/path/90193)，内容已转述）。

**用在什么场景**：

| 场景 | 要填什么 |
|---|---|
| 在自己电脑上学习本书 | 你电脑上网时的公网 IP（4.4 节教你查） |
| 程序部署到公司机房的服务器 | 机房出口的公网 IP，问网管 |
| 程序部署到云服务器 | 云服务器控制台显示的公网 IP（弹性公网 IP） |

**什么时候不用配**：

| 情况 | 说明 |
|---|---|
| 只在后台手工管理通讯录 | 可信 IP 只管接口调用，不影响网页后台和企业微信客户端 |
| 自建应用调接口 | 自建应用有自己的可信 IP，在应用详情页单独配（4.5 节），不是这里 |

## 4.2 原理：为什么要配可信 IP

![企业可信IP：Secret 泄露了，别人也用不了](images/ch04-01-可信IP的作用.png)

第 2 章说过，Secret 和 access_token 有可能泄露：代码误传到公开仓库、日志被人看到。可信 IP 是第二道门：**光有凭证不够，还得从登记过的机器上发请求**。

企业微信收到一个通讯录接口请求时的检查顺序：

```mermaid
graph TB
    A["收到通讯录接口请求"] --> B{"请求的来源 IP<br/>在企业可信IP里吗"}
    B -- 不在 --> C["返回 60020<br/>not allow to access from your ip"]
    B -- 在 --> D{"access_token 对吗"}
    D -- 不对 --> E["返回 40014 等错误"]
    D -- 对 --> F["执行接口，返回结果"]
```

⚠️ 检查顺序是按 60020 的含义画的原理示意。哪些接口检查 IP（例如 `gettoken` 本身检不检查）、IP 和 token 谁先检查，官方文档没有写明，未核实。

和 SQL Server 对照：这就像 SQL Server 前面的 Windows 防火墙只放行应用服务器的 IP。就算数据库的 `sa` 密码泄露，外面的人连 1433 端口都连不上。

## 4.3 公网 IP 和内网 IP

![内网 IP 和公网 IP：企业微信只看得到公网 IP](images/ch04-02-公网IP和内网IP.png)

| | 内网 IP（私有地址） | 公网 IP |
|---|---|---|
| 白话 | 在公司或家里的局域网内部用的地址 | 在互联网上代表你的地址 |
| 常见的样子 | `10.x.x.x`、`172.16.x.x`～`172.31.x.x`、`192.168.x.x` | 其他地址 |
| 谁分配的 | 路由器或公司网管 | 宽带运营商或云服务商 |
| 在本机能不能直接看到 | 能，`ipconfig` 里的「IPv4 地址」 | 一般不能，在路由器外面 |
| 企业微信看到的是哪个 | 看不到 | **这个** |

办公室里几十台电脑出门上网时，路由器把它们的内网地址统一换成公司的公网 IP（这个过程叫 NAT，Network Address Translation，网络地址转换）。所以：

- 企业可信IP 里填 `192.168.1.23` 这种内网 IP 没有用；
- 同一个办公室的电脑，在企业微信看来通常是同一个公网 IP，配一个就够了；
- 你在 `ipconfig` 里看到的地址，不是要填的那个。

## 4.4 怎样查到企业微信看到的公网 IP

最可靠的办法是**直接问企业微信**：第 1 章看到过，企业微信的报错 errmsg 里带着 `from ip: x.x.x.x`，这就是它看到的你的公网 IP。

### 用 curl.exe 查

故意不带任何参数调 `gettoken`，一定会报错：

```
PS D:\wecom-study> curl.exe -s "https://qyapi.weixin.qq.com/cgi-bin/gettoken"
```

运行结果（✅ 真实服务器）：

```
{"errcode":41004,"errmsg":"corpsecret missing, hint: [1797436211437730907408484], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=41004"}
```

`from ip:` 后面的 `44.201.86.56` 就是企业微信看到的公网 IP（这是本书写作用的沙箱的 IP，你的会不一样）。这个办法不需要企业 ID，也不需要 Secret。

### 和 IP 查询网站对比

用 IP 查询网站也能查公网 IP，实测和企业微信看到的一致（✅ 实测）：

```
PS D:\wecom-study> curl.exe -s https://myip.ipip.net
当前 IP：44.201.86.56  来自于：美国 弗吉尼亚州 阿什本  amazon.com
```

但有些公司对不同的目标网站走不同的出口线路，或者访问外网要经过代理，查询网站看到的 IP 不一定是企业微信看到的那个。**以企业微信报错里的 `from ip` 为准**。

## 4.5 后台操作：添加企业可信IP

![在「通讯录同步」页面配置企业可信IP](images/ch04-03-可信IP设置示意图.png)

示意图，按官方文档和开发者社区的说明绘制，实际界面以企业微信后台为准。

步骤：

1. 管理员登录管理后台，进入第 3 章的「管理工具」→「通讯录同步」页面。
2. 找到「企业可信IP」，点「配置」。
3. 填入 4.4 查到的公网 IP，确定。

| 要配的地方 | 位置 | 管的是 |
|---|---|---|
| 通讯录同步的可信 IP（本书主要用） | 「管理工具」→「通讯录同步」页面里 | 用通讯录同步 Secret 调接口 |
| 自建应用的可信 IP | 「应用管理」→「应用」→ 点进应用，页面下方的「企业可信IP」 | 用这个应用的 Secret 调接口。开发者社区有人反映配置前要先设置可信域名 |

⚠️ 以上后台操作未实机验证。能填几个 IP、多个 IP 用什么分隔、支不支持 IP 段，以后台的输入提示为准，未核实。自建应用可信 IP 的位置来自开发者社区的回答，不是官方文档。

配好以后，回到第 3 章的程序再跑一次，然后进入第 4A 章。自建应用的可信 IP 在第 4A 章 4A.5 配置。

## 4.6 接口的原始格式

查 IP 用的还是 `gettoken`，只是故意什么参数都不带：

```
GET https://qyapi.weixin.qq.com/cgi-bin/gettoken
```

返回（✅ 真实服务器）：

```json
{"errcode":41004,"errmsg":"corpsecret missing, hint: [1797437044197392326371904], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=41004"}
```

| errmsg 里的片段 | 意思 |
|---|---|
| `corpsecret missing` | 出错原因：没传 Secret |
| `hint: […]` | 请求编号，每次不同 |
| `from ip: 44.201.86.56` | 企业微信看到的请求来源 IP |
| `more info at …` | 错误码查询页 |

`from ip` 不是官方文档定义的字段，是实测发现报错的 errmsg 里带着它，格式以后可能变化。**不是每个报错都有**：实测时用一个 43 位的假 access_token 调接口，errmsg 只有 `invalid access_token`，没有 hint 和 from ip（见 4.8 改坏 2）。不带参数调 `gettoken` 的报错，实测一直带着 from ip。

不配可信 IP 时的报错，按开发者社区里贴出的返回，格式是：

```
{"errcode":60020,"errmsg":"not allow to access from your ip, hint: [...], from ip: x.x.x.x, more info at ..."}
```

⚠️ 60020 需要真实企业才能触发，未实测。官方 [全局错误码](https://developer.work.weixin.qq.com/document/path/90313) 对 60020 的说明是「不安全的访问IP」（内容已转述）。

## 4.7 第 1 步：用 C# 取出自己的公网 IP

把 4.4 的办法写成程序：调一次 `gettoken`，从 errmsg 里取出 `from ip` 后面的地址。程序在哪台机器上运行，查到的就是哪台机器的公网 IP，以后部署到服务器上也可以用它查。

### 建项目

```
PS D:\wecom-study> dotnet new console -n Ch04Demo
```

### 代码

`Program.cs` 整个替换成：

```csharp
// Ch04Demo\Program.cs（第 1 步：从企业微信的报错里取出自己的公网 IP）
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

var http = new HttpClient();

// ① 故意不带任何参数调 gettoken：一定会报错，而报错的 errmsg 里有 from ip。不需要企业 ID 和 Secret
string body = await http.GetStringAsync("https://qyapi.weixin.qq.com/cgi-bin/gettoken");
Console.WriteLine($"企业微信的回答：{body}");

// ② 取出 errmsg，在里面找 "from ip: " 后面那一串数字和点
string errmsg = (string)JsonNode.Parse(body)!["errmsg"]!;
var match = Regex.Match(errmsg, @"from ip: ([0-9.]+)");

if (match.Success)
    Console.WriteLine($"企业微信看到的你的公网 IP：{match.Groups[1].Value}");
else
    Console.WriteLine("errmsg 里没有 from ip，换一个一定会报错的请求再试");
```

这个程序不需要企业 ID 和 Secret，直接运行。

### 运行结果（✅ 真实服务器）

```
企业微信的回答：{"errcode":41004,"errmsg":"corpsecret missing, hint: [1797437044197392326371904], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=41004"}
企业微信看到的你的公网 IP：44.201.86.56
```

在你的电脑上运行，IP 是你自己的。⚠️ Windows 上的运行未实机验证。

连模拟接口运行时，模拟接口固定在 errmsg 里写 `from ip: 127.0.0.1`，所以输出 `127.0.0.1`（模拟接口实测）。

### 拆解

| 代码 | 作用 |
|---|---|
| `GetStringAsync(".../gettoken")` | 不带参数，企业微信一定报 41004。这个请求不需要任何凭证 |
| `JsonNode.Parse(body)!["errmsg"]` | 把回答解析成 JSON，取出 errmsg 字段（`JsonNode` 第 6 章细讲） |
| `@"from ip: ([0-9.]+)"` | 正则表达式：找 `from ip: ` 这几个字，后面连续的数字和点放进第 1 组。只认 IPv4 地址 |
| `match.Groups[1].Value` | 第 1 组的内容，就是 IP |
| `else` 分支 | errmsg 里不一定有 from ip（4.6 节），找不到时给出提示，不要输出一个空的 IP |

## 4.8 改坏一处试试

### 改坏 1：请求成功了

把地址改成带正确参数的请求，让 `gettoken` 成功：

```csharp
string body = await http.GetStringAsync("https://qyapi.weixin.qq.com/cgi-bin/gettoken?corpid=ww1234567890abcdef&corpsecret=abc");
```

运行结果（模拟接口实测，模拟接口把这组参数当成正确的）：

```
企业微信的回答：{"errcode": 0, "errmsg": "ok", "access_token": "MOCK_ACCESS_TOKEN_0001_0123456789abcdef", "expires_in": 7200}
errmsg 里没有 from ip，换一个一定会报错的请求再试
```

成功时 errmsg 是 `ok`，没有 IP。这个技巧只能用在报错的回答上，所以第 1 步故意不带参数。

### 改坏 2：换一个报错，但报错里没有 IP

把地址改成用一个 43 位的假 access_token 调业务接口：

```csharp
string body = await http.GetStringAsync("https://qyapi.weixin.qq.com/cgi-bin/department/simplelist?access_token=AbCdEfGhIjKlMnOpQrStUvWxYz0123456789abcdefg");
```

运行结果（✅ 真实服务器）：

```
企业微信的回答：{"errcode":40014,"errmsg":"invalid access_token","department_id":[]}
errmsg 里没有 from ip，换一个一定会报错的请求再试
```

同样是报错，这次 errmsg 很短，没有 hint 和 from ip。实测用 `abc123` 这种短的假 token 时 errmsg 里有 from ip，用 43 位的假 token 时就没有。原因官方没有说明。这说明 `else` 分支是必要的。

### 改坏 3：正则少写了点号

把正则里的 `[0-9.]+` 写成 `[0-9]+`：

```csharp
var match = Regex.Match(errmsg, @"from ip: ([0-9]+)");
```

运行结果（✅ 真实服务器）：

```
企业微信的回答：{"errcode":41004,"errmsg":"corpsecret missing, hint: [1797437078614781378031754], from ip: 44.201.86.56, more info at https://open.work.weixin.qq.com/devtool/query?e=41004"}
企业微信看到的你的公网 IP：44
```

`[0-9]+` 遇到第一个点就停了，只取到 `44`。程序没报错，结果却是错的。拿这种结果去配可信 IP 会配不上，所以输出以后要看一眼像不像一个完整的 IP。

## 4.9 家庭宽带的公网 IP 会变

在家里学习时要注意：家庭宽带的公网 IP 一般是**动态 IP**（运营商每次拨号或隔一段时间重新分配），今天配好的 IP 过几天可能就不是你的了。

| 现象 | 原因 | 怎么办 |
|---|---|---|
| 昨天还能调通，今天突然 60020 | 路由器重启或运营商重新分配，公网 IP 变了 | 重新运行 4.7 的程序查新 IP，到后台更新可信 IP |
| 公司里能调通，回家就 60020 | 家里和公司是两个不同的公网 IP | 两个 IP 都加进去，或者只在一个地方调试 |
| 手机开热点给电脑上网，IP 经常变 | 移动网络的出口 IP 变化更频繁 | 不建议用热点调试 |

正式使用时，程序应该放在公网 IP 固定的服务器上：公司机房的固定出口 IP，或者云服务器的弹性公网 IP。

另外，家庭宽带的公网 IP 也可能是运营商的共享出口（很多家庭共用一个公网 IP）。把这种 IP 加进可信 IP，等于同一出口后面的其他人也在名单里。学习用的测试企业问题不大，正式企业不要这样做。⚠️ 你家宽带是不是共享出口，要问运营商，本书无法验证。

## 4.10 出错了怎么办

| errcode | errmsg（开头部分） | 原因 | 处理办法 | 实测 |
|---|---|---|---|---|
| 60020 | not allow to access from your ip | 请求的公网 IP 不在企业可信IP里 | 看 errmsg 里的 from ip，把它加进可信 IP | ⚠️ 未实测 |
| 60020 | 同上，而且你确信 IP 已经加了 | 加的是内网 IP；或加到了自建应用的可信 IP，而程序用的是通讯录同步 Secret；或公网 IP 已经变了 | 对照 from ip 检查；确认配在「通讯录同步」页面 | ⚠️ 未实测 |
| 41004 | corpsecret missing | 4.7 的程序故意触发的，正常 | 不用处理 | ✅ 真实服务器 |
| 程序输出「errmsg 里没有 from ip」 | | 这次的回答不带 IP：调用成功了（4.8 改坏 1），或者是不带 IP 的报错（4.8 改坏 2） | 用不带参数的 `gettoken` 查 | 改坏 1 模拟接口实测；改坏 2 ✅ 真实服务器 |

---

## 🧱 类比

企业可信IP 像小区门口的**车牌识别道闸**：

| 小区道闸 | 企业可信IP |
|---|---|
| 物业登记的业主车牌 | 后台登记的公网 IP |
| 进门的车先识别车牌 | 企业微信先看请求的来源 IP |
| 车牌不在名单里，有门禁卡也不抬杆 | IP 不在名单里，Secret 和 token 对也返回 60020 |
| 车停在地库里时的车位号 | 内网 IP：只在小区里有意义，道闸不认 |
| 换了车要重新登记车牌 | 宽带公网 IP 变了要重新配置 |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 可信 IP 里填了 `192.168.x.x`，还是 60020 | 填的是内网 IP，企业微信看不到它 | 填 errmsg 里 `from ip` 后面的公网 IP |
| 在自建应用里配了可信 IP，通讯录同步还是 60020 | 两处可信 IP 是分开的 | 在「通讯录同步」页面配置 |
| 用 IP 查询网站查到的 IP 配进去，还是 60020 | 公司访问不同网站可能走不同出口 | 以企业微信报错里的 `from ip` 为准 |
| 过几天突然 60020 | 家庭宽带的动态 IP 变了 | 重新查 IP 更新配置；正式使用放到固定 IP 的服务器上 |

## 🎯 动手练习

### 练习 1：本机网卡上的 IP 和企业微信看到的 IP 对比

写一个程序，先列出本机所有网卡上的 IPv4 地址（跳过 `127.` 开头的），再用第 1 步的办法取出企业微信看到的 IP，两者放在一起输出。

**验收标准**：

- 输出里有「本机网卡上的 IP」和「企业微信看到的 IP」两部分；
- 在家里或办公室的电脑上运行时，网卡上的 IP 是 `192.168.`、`10.` 或 `172.` 开头的内网地址，和企业微信看到的不一样。

提示：`System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces()` 列出全部网卡，每块网卡的 `GetIPProperties().UnicastAddresses` 是它的地址。

卡住了看文末参考答案。

## 📌 一句话总结

可信 IP 填企业微信看到的公网 IP，报错 errmsg 里的 from ip 就是它。

## 下一章

通讯录同步的 Secret 和可信 IP 配好了，但在新 IP 上它读不到姓名、部门名称。[第 4A 章](ch04A-app-secret.md)再建一个自建应用，取得读详情用的第二个 Secret，并给它配置可信 IP。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->


































## 参考答案

### 练习 1 参考答案

思路：两层 `foreach` 遍历网卡和网卡上的地址，`AddressFamily.InterNetwork` 表示 IPv4。企业微信看到的 IP 照搬第 1 步的代码。

```csharp
// Ch04Demo\Program.cs（练习 1 参考答案：本机网卡上的 IP 和企业微信看到的 IP 对比）
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

// ① 本机每块网卡上的 IPv4 地址：这些是内网 IP（127.0.0.1 是本机自己，跳过）
Console.WriteLine("本机网卡上的 IP：");
foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
    foreach (var addr in nic.GetIPProperties().UnicastAddresses)
        if (addr.Address.AddressFamily == AddressFamily.InterNetwork && !addr.Address.ToString().StartsWith("127."))
            Console.WriteLine($"  {addr.Address}（网卡 {nic.Name}）");

// ② 企业微信看到的 IP：和第 1 步一样，从报错的 errmsg 里取
var http = new HttpClient();
string body = await http.GetStringAsync("https://qyapi.weixin.qq.com/cgi-bin/gettoken");
string errmsg = (string)JsonNode.Parse(body)!["errmsg"]!;
var match = Regex.Match(errmsg, @"from ip: ([0-9.]+)");
Console.WriteLine($"企业微信看到的 IP：{(match.Success ? match.Groups[1].Value : "没取到")}");
Console.WriteLine("企业可信IP 里要填的是后面这一个");
```

实测输出（✅ 真实服务器，在写作用的 Linux 沙箱里运行）：

```
本机网卡上的 IP：
  172.17.0.1（网卡 docker0）
  169.254.255.194（网卡 eth0）
企业微信看到的 IP：44.201.86.56
企业可信IP 里要填的是后面这一个
```

沙箱的网卡上是 `172.17.0.1` 和 `169.254.255.194`，企业微信看到的却是 `44.201.86.56`：请求出门时被换成了公网 IP，和 4.3 节的图一样。⚠️ 在 Windows 上运行时网卡名称是「以太网」「WLAN」之类，未实机验证。
