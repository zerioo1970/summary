# 第 12 章 反向代理到 .NET 程序

> 第四部分"后端"的第 2 章。

## 这一章解决什么问题

上一章的 PriceApi 只监听 `127.0.0.1:5080`，外面连不到。这正是我们想要的，但总得有人把外面的请求转给它。第 1 章讲过，这个"站在门口替网站接待"的就是反向代理。

这一章用 `proxy_pass` 让 nginx 把 `api.price.test` 的请求转给 PriceApi，然后解决随之而来的问题：转过去之后，程序看到的来访者全变成了 `127.0.0.1`，域名也变了。最后用亲手的实验把正向代理和反向代理再对照一次，并看看后端程序停了时访问者会看到什么。

## 开始之前

- 上一章你已经会了：PriceApi 作为 systemd 服务运行在 `127.0.0.1:5080`；`curl http://127.0.0.1:5080/api/whoami` 能看到程序眼中的请求信息。
- 第 10 章的三个站点 `00-default`、`web`、`price` 都已启用。本章新加第四个站点 `api`，域名 `api.price.test`。
- Windows 的 hosts 文件里那一行，后面加上 `api.price.test`：

  ```text
  192.168.1.50    www.price.test docs.price.test api.price.test
  ```

- 本章的实测中，"Windows 电脑"用地址 `192.168.1.20` 来模拟（`curl --interface 192.168.1.20` 表示从这个地址发出请求），这样能看清楚程序收到的到底是谁的 IP。**你做的时候去掉 `--interface 192.168.1.20`**：你的服务器上没有这个地址，照抄会失败（带 `-s` 时什么都不显示）。去掉后在服务器上执行，程序看到的来访 IP 是服务器自己的 `192.168.1.50`；同一条命令拿到 Windows 的 PowerShell 里、把 `curl` 写成 `curl.exe` 执行，看到的就是你 Windows 电脑的 IP（PowerShell 里执行 `ipconfig`，看"IPv4 地址"）。详见 README 的"提示符和测试用的写法"。

本章 3 个新概念：**proxy_pass**、**用请求头转交原始信息（proxy_set_header）**、**.NET 端的 UseForwardedHeaders**。

---

## 12.1 proxy_pass：把请求转给后端

### 白话定义

`proxy_pass 地址;` 写在 `location` 里，意思是：命中这个 location 的请求，nginx 不在硬盘上找文件，而是**自己作为客户端，去请求后面那个地址**，拿到结果再原样还给访问者。后面的程序叫"上游"（upstream），nginx 的日志里会用这个词。

### 🖼 图解

```mermaid
graph TB
    A["Windows 192.168.1.20<br/>GET http://api.price.test/api/products"] --> B["nginx 192.168.1.50:80<br/>server_name api.price.test"]
    B -->|"proxy_pass：nginx 自己发一个新请求"| C["PriceApi 127.0.0.1:5080"]
    C -->|"JSON"| B
    B -->|"原样返回"| A
```

这里其实有**两段连接**：访问者 → nginx，nginx → PriceApi。PriceApi 只看得到第二段，它的来访者是 nginx。

### 💻 动手

**步骤 1**：先写最简单的版本，只有一行 `proxy_pass`。在 Windows 上新建 `api.conf`：

```nginx
# /etc/nginx/sites-available/api：把 api.price.test 的请求转给 .NET 程序（第 12 章）
server {
    listen 80;
    listen [::]:80;

    server_name api.price.test;

    location / {
        proxy_pass http://127.0.0.1:5080;      # 转给本机 5080 端口上的 PriceApi
    }
}
```

**步骤 2**：上传、启用、检查、reload：

```powershell
PS D:\nginx-study> scp api.conf ubuntu@192.168.1.50:~/
```

```bash
ubuntu@web01:~$ sudo cp ~/api.conf /etc/nginx/sites-available/api
ubuntu@web01:~$ sudo ln -s /etc/nginx/sites-available/api /etc/nginx/sites-enabled/
ubuntu@web01:~$ sudo nginx -t
ubuntu@web01:~$ sudo systemctl reload nginx
```

**步骤 3**：从"Windows"访问（实测）：

```bash
ubuntu@web01:~$ curl -s --interface 192.168.1.20 -H "Host: api.price.test" http://192.168.1.50/api/products/1
{"id":1,"code":"US-100","name":"便携超声主机","price":12800}
```

在你真正的 Windows 上，等价的命令是：

```powershell
PS C:\Users\zhang> curl.exe -s http://api.price.test/api/products/1
```

浏览器打开 `http://api.price.test/api/products`，能看到 JSON。外面终于能访问程序了，而 5080 端口依然没有对外开放。

**步骤 4**：看程序眼里的这个请求（实测）：

```bash
ubuntu@web01:~$ curl -s --interface 192.168.1.20 -H "Host: api.price.test" http://192.168.1.50/api/whoami
{"instance":"1","remoteIp":"127.0.0.1","scheme":"http","host":"127.0.0.1:5080","xForwardedFor":""}
```

### 🔍 拆解运行结果

| 项 | 程序看到的 | 实际情况 | 原因 |
|---|---|---|---|
| `remoteIp` | `127.0.0.1` | `192.168.1.20` | 第二段连接是 nginx 从本机发起的 |
| `host` | `127.0.0.1:5080` | `api.price.test` | nginx 默认把 Host 头换成 `proxy_pass` 里写的地址 |
| `xForwardedFor` | 空 | — | nginx 默认不添加这个头 |

程序如果要记录"谁提交了这个价格申请"、按 IP 限制访问、生成带域名的链接，这些值全都是错的。

### 和 IIS 对照

| IIS + ARR/URL Rewrite | nginx |
|---|---|
| URL 重写规则：匹配 `.*`，操作类型"重写"，URL `http://127.0.0.1:5080/{R:0}` | `location / { proxy_pass http://127.0.0.1:5080; }` |
| ARR 服务器代理设置里的"保留客户端 IP 到以下标头：X-Forwarded-For" | 12.2 节的 `proxy_set_header` |

### 改坏一处试试：后端程序停了

```bash
ubuntu@web01:~$ sudo systemctl stop priceapi
ubuntu@web01:~$ curl -s --interface 192.168.1.20 -H "Host: api.price.test" http://192.168.1.50/api/products
```

实测输出：

```html
<html>
<head><title>502 Bad Gateway</title></head>
<body>
<center><h1>502 Bad Gateway</h1></center>
<hr><center>nginx/1.28.3 (Ubuntu)</center>
</body>
</html>
```

错误日志（实测）：

```text
2026/12/11 07:08:52 [error] 73#73: *11 connect() failed (111: Connection refused) while connecting to upstream, client: 192.168.1.20, server: api.price.test, request: "GET /api/products HTTP/1.1", upstream: "http://127.0.0.1:5080/api/products", host: "api.price.test"
```

| 日志里的部分 | 告诉你什么 |
|---|---|
| `connect() failed (111: Connection refused)` | nginx 去连后端，没人在监听 |
| `while connecting to upstream` | 出错发生在"连上游"这一步，不是 nginx 自己的问题 |
| `upstream: "http://127.0.0.1:5080/api/products"` | nginx 实际去连的地址，可以直接拿来 `curl` 试 |

**502 Bad Gateway 的意思是"门口的代理没问题，后面的程序出了问题"**。看到 502，先查后端：`sudo systemctl status priceapi`、`sudo journalctl -u priceapi -n 50`。第 20 章会把 502、504 等放在一起讲排查顺序。

```mermaid
graph TB
    A["访问返回 502"] --> B["sudo tail error.log<br/>看 upstream 的地址"]
    B --> C{"curl 那个 upstream 地址<br/>（比如 127.0.0.1:5080）<br/>通吗"}
    C -->|"不通"| D["后端没运行或端口不对<br/>systemctl status priceapi<br/>journalctl -u priceapi"]
    C -->|"通"| E["proxy_pass 写的地址<br/>和程序监听的不一致<br/>对照 ss -tlnp"]
```

恢复：

```bash
ubuntu@web01:~$ sudo systemctl start priceapi
```

> ⚠️ `systemctl stop/start` 未实机验证，测试时直接结束了 dotnet 进程，nginx 的表现相同。

### 什么时候不该用 proxy_pass

| 情况 | 原因 |
|---|---|
| 要给的是写好的文件（HTML、图片、React 的 dist） | nginx 直接读硬盘更快，第 9 章的做法。不要让 .NET 程序去给静态文件再经 nginx 转一道 |
| 后端是 PHP-FPM 这类 FastCGI 程序 | 用 `fastcgi_pass`，不是 `proxy_pass`（第 4 章提到的 `fastcgi_params` 就是为它准备的） |

---

## 12.2 用请求头转交访问者的原始信息

### 白话定义

nginx 没法让第二段连接"假装"来自访问者的 IP，但它可以在转发的请求里**加几个请求头**，把原始信息写进去。后面的程序愿意相信就读这些头。约定俗成的几个头：

| 请求头 | 内容 | nginx 里的写法 |
|---|---|---|
| `Host` | 访问者请求的域名 | `$host`（加上端口） |
| `X-Real-IP` | 访问者的 IP | `$remote_addr` |
| `X-Forwarded-For` | 经过的每一层的来访 IP 列表，逗号分隔 | `$proxy_add_x_forwarded_for` |
| `X-Forwarded-Proto` | 访问者用的是 http 还是 https | `$scheme` |

`$` 开头的是 nginx 变量，每个请求都不一样，第 15 章细讲。

Ubuntu 已经把这四行写好放在 `/etc/nginx/proxy_params`（第 4 章提到过）：

```bash
ubuntu@web01:~$ cat /etc/nginx/proxy_params
```

实测输出：

```nginx
proxy_set_header Host $host$is_request_port$request_port;
proxy_set_header X-Real-IP $remote_addr;
proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
proxy_set_header X-Forwarded-Proto $scheme;
```

`proxy_set_header 头名 值;` 的意思是"转发时把这个请求头设成这个值"。

第一行的 `$is_request_port$request_port`：访问者的网址里带了端口（比如 `http://api.price.test:8080/`）时，这两个变量合起来是 `:8080`，转交的 Host 就是 `api.price.test:8080`；没带端口时两个都是空的，Host 就是 `api.price.test`。这两个变量是 nginx 新版本才加的，Ubuntu 26.04 的 1.28.3 软件包已经带上了（实测 `nginx -t` 通过）。如果你用的是别处来的 nginx，检查时报 `unknown "is_request_port" variable`，就把这一行换成 `proxy_set_header Host $host;`。

加上这几个头以后，一个请求经过两段连接，信息是这样传下去的：

```mermaid
graph TB
    A["第一段连接<br/>Windows 192.168.1.20 到 nginx<br/>nginx 看到 remote_addr=192.168.1.20"] --> B["nginx 转发时加请求头<br/>X-Forwarded-For: 192.168.1.20<br/>X-Forwarded-Proto: http<br/>Host: api.price.test"]
    B --> C["第二段连接<br/>nginx 127.0.0.1 到 PriceApi<br/>程序看到的连接来自 127.0.0.1"]
    C --> D["程序读请求头<br/>才知道真实来访者"]
```

### 💻 动手

**步骤 1**：在 `api` 的 `location /` 里加一行（仓库 [`code/ch12/api.conf`](../code/ch12/api.conf) 是加好的版本）：

```nginx
    location / {
        proxy_pass http://127.0.0.1:5080;      # 转给本机 5080 端口上的 PriceApi
        include proxy_params;                  # 把访问者的原始信息放进请求头一起转过去
    }
```

`include proxy_params;` 用的是相对路径，相对于 `/etc/nginx/`。

**步骤 2**：检查、reload，再看 whoami（实测）：

```bash
ubuntu@web01:~$ curl -s --interface 192.168.1.20 -H "Host: api.price.test" http://192.168.1.50/api/whoami
{"instance":"1","remoteIp":"127.0.0.1","scheme":"http","host":"api.price.test","xForwardedFor":"192.168.1.20"}
```

### 🔍 拆解运行结果

| 项 | 加之前 | 加之后 |
|---|---|---|
| `host` | `127.0.0.1:5080` | `api.price.test` ✅ |
| `xForwardedFor` | 空 | `192.168.1.20` ✅ 真实 IP 在这里 |
| `remoteIp` | `127.0.0.1` | 还是 `127.0.0.1` |

真实 IP 已经送到了，但 .NET 的 `RemoteIpAddress` 不会自己去读 `X-Forwarded-For`。程序里所有用到来访 IP 的地方（日志、限流、审计）还是 127.0.0.1。下一节让 .NET 去读它。

### 改坏一处试试：访问者自己伪造 X-Forwarded-For

请求头是谁都能写的。访问者自己带一个 `X-Forwarded-For: 1.2.3.4`（实测）：

```bash
ubuntu@web01:~$ curl -s --interface 192.168.1.20 -H "Host: api.price.test" -H "X-Forwarded-For: 1.2.3.4" http://192.168.1.50/api/whoami
{"instance":"1","remoteIp":"127.0.0.1","scheme":"http","host":"api.price.test","xForwardedFor":"1.2.3.4, 192.168.1.20"}
```

`$proxy_add_x_forwarded_for` 的规则是"在原来的值后面追加 nginx 看到的来访 IP"。所以列表**最后一个**（`192.168.1.20`）是 nginx 亲眼看到的，可信；前面的（`1.2.3.4`）是访问者自己写的，不可信。下一节的 .NET 设置正是只取最后一个。

### 什么时候不该照抄 proxy_params

| 情况 | 原因 |
|---|---|
| nginx 前面还有一层 CDN 或负载均衡 | nginx 看到的 `$remote_addr` 是 CDN 的地址，要用 nginx 的 `real_ip` 模块先换出真实 IP。本教程不展开 |
| 你在 `location` 里还要再写别的 `proxy_set_header` | 写在同一层时没问题；写在里层会让外层的全部失效，第 17 章专门讲这个陷阱 |

---

## 12.3 .NET 端：UseForwardedHeaders

### 白话定义

ASP.NET Core 自带"转接头中间件"（Forwarded Headers Middleware）：请求来自**它信任的代理**时，用 `X-Forwarded-For` 替换 `RemoteIpAddress`，用 `X-Forwarded-Proto` 替换 `Scheme`。默认信任的代理只有本机（127.0.0.1 和 ::1），正好是 nginx 所在的位置。

### 💻 动手

**步骤 1**：修改 `Program.cs`（仓库 [`code/ch12/PriceApi/Program.cs`](../code/ch12/PriceApi/Program.cs) 是改好的完整文件，后面的接口代码和第 11 章一样）。要加的是三处，位置都有讲究：

| 加什么 | 放在哪 |
|---|---|
| `using Microsoft.AspNetCore.HttpOverrides;` | 文件**最开头**（开头的注释下面），所有代码的前面 |
| `builder.Services.Configure<ForwardedHeadersOptions>(...)` 这一段 | `var builder = WebApplication.CreateBuilder(args);` 之后、`var app = builder.Build();` 之前 |
| `app.UseForwardedHeaders();` | 紧接着 `var app = builder.Build();` 的下一行，在所有 `app.MapGet(...)` 前面 |

改好后文件开头是这样的：

```csharp
// PriceApi/Program.cs：产品价格接口（第 12 章：加上了"相信 nginx 转交的来访者信息"）
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);

// nginx 把真实的来访 IP 放在 X-Forwarded-For，把 http/https 放在 X-Forwarded-Proto。
// 只有来自"已知代理"（默认只有本机 127.0.0.1、::1）的请求，才采用这两个头。
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
});

var app = builder.Build();

// 必须放在其他中间件前面：后面的代码读 RemoteIpAddress、Scheme 时已经是换好的值
app.UseForwardedHeaders();
```

`Microsoft.AspNetCore.HttpOverrides` 是框架自带的，不用装 NuGet 包。

**步骤 2**：按第 11 章"发布新版本"的步骤发布：Windows 上 `dotnet publish`，`scp`，服务器上停服务、换文件、启动。

**步骤 3**：再看 whoami（实测）：

```bash
ubuntu@web01:~$ curl -s --interface 192.168.1.20 -H "Host: api.price.test" http://192.168.1.50/api/whoami
{"instance":"1","remoteIp":"192.168.1.20","scheme":"http","host":"api.price.test","xForwardedFor":""}
```

`remoteIp` 终于是真实的 `192.168.1.20` 了。`xForwardedFor` 变空，是因为中间件把用掉的值从头里移走了。

**步骤 4**：再试伪造（实测）：

```bash
ubuntu@web01:~$ curl -s --interface 192.168.1.20 -H "Host: api.price.test" -H "X-Forwarded-For: 1.2.3.4" http://192.168.1.50/api/whoami
{"instance":"1","remoteIp":"192.168.1.20","scheme":"http","host":"api.price.test","xForwardedFor":"1.2.3.4"}
```

程序取的是 nginx 追加的最后一个值 `192.168.1.20`，伪造的 `1.2.3.4` 没被采用，留在头里。这是因为中间件默认 `ForwardLimit = 1`，只处理一层代理。

### 🔍 拆解：三步各解决了什么

```mermaid
graph TB
    A["只有 proxy_pass<br/>remoteIp=127.0.0.1，host 也错"] --> B["+ include proxy_params<br/>真实 IP 进了 X-Forwarded-For"]
    B --> C["+ UseForwardedHeaders<br/>RemoteIpAddress=192.168.1.20"]
```

`scheme` 现在是 `http`，因为访问者确实用的 http。第 14 章配上 HTTPS 后，nginx 和程序之间仍是 http，但 `X-Forwarded-Proto` 会是 `https`，程序看到的 `Scheme` 也会是 `https`。这一点很重要：程序生成跳转链接、判断"是否安全连接"都靠它。

### 改坏一处试试：在服务器上绕过 nginx 伪造

直接连 5080 并带上伪造的头（实测）：

```bash
ubuntu@web01:~$ curl -s -H "X-Forwarded-For: 1.2.3.4" http://127.0.0.1:5080/api/whoami
{"instance":"1","remoteIp":"1.2.3.4","scheme":"http","host":"127.0.0.1:5080","xForwardedFor":""}
```

程序相信了。因为这个请求来自 127.0.0.1，正是"已知代理"。所以 PriceApi **必须**只监听 127.0.0.1、5080 不能对外开放（第 11 章）：只有服务器上的人能这样做。

### 什么时候不该打开 UseForwardedHeaders

| 情况 | 原因 |
|---|---|
| 程序直接对外，前面没有反向代理 | 没有代理会正当地发这些头，打开它没有用处。默认只信任本机，外面的人伪造的头不会被采用；但服务器上的人能伪造（见上面"改坏一处"），所以用不上就别打开 |
| nginx 在另一台服务器上 | 默认信任列表里没有那台机器，要在 `options.KnownProxies` 里加上 nginx 的 IP，否则不会生效 |

---

## 12.4 亲手对照：nginx 不是正向代理

第 1 章说过：正向代理是访问者自己设置的，替访问者去访问任何网站；反向代理是网站设置的，只替自己的网站接待。用 curl 的 `-x`（指定正向代理）把 nginx 当作代理来用，看看会发生什么（实测）：

```bash
ubuntu@web01:~$ curl -s -x http://192.168.1.50:80 http://api.price.test/api/products/3
{"id":3,"code":"PR-01","name":"线阵探头","price":3200}
ubuntu@web01:~$ curl -sS -x http://192.168.1.50:80 http://nginx.org/
curl: (52) Empty reply from server
ubuntu@web01:~$ curl -sS -x http://192.168.1.50:80 https://nginx.org
curl: (7) CONNECT tunnel failed, response 400
```

| 请求 | 结果 | 说明 |
|---|---|---|
| 经 nginx "代理"访问 `api.price.test` | 正常 | nginx 只是按 `server_name` 找到了自己的 `api` 站点，照常反向代理。它并没有替你"出门" |
| 经 nginx "代理"访问 `http://nginx.org/` | 被断开 | `nginx.org` 不是它的网站，交给了兜底站点 `444` |
| 经 nginx "代理"访问 `https://nginx.org` | 400 | 浏览器、curl 走正向代理访问 HTTPS 网站要先发 `CONNECT`，nginx 不支持 |

结论：nginx 只为**自己配置了的网站**服务，它不会替你去访问外面的网站。要给公司电脑提供上网代理，用 Squid 这类软件。

---

## 🧱 类比

| 概念 | 日常生活里的样子 |
|---|---|
| proxy_pass | 前台接到客户电话，自己再拨分机给业务员，听完把答复转述给客户 |
| X-Forwarded-For | 前台转接时补一句"是 192.168.1.20 的张先生打来的"，业务员的来电显示永远是前台的号码 |
| UseForwardedHeaders | 业务员规定：只有前台说的"是谁打来的"才算数，外线电话自称是谁不算 |
| 502 | 前台说"线路是通的，但负责的同事不在座位上" |

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 502 Bad Gateway，日志 `connect() failed (111: Connection refused) while connecting to upstream`（实测） | 后端程序没在运行，或端口写错 | `sudo systemctl status priceapi`；用日志里 `upstream:` 后面的地址 `curl` 试 |
| 程序里记录的来访 IP 全是 127.0.0.1（实测） | 没有 `include proxy_params`，或者程序没有 `UseForwardedHeaders` | 两处都要做 |
| 程序生成的链接是 `http://127.0.0.1:5080/...`（实测 host 为 `127.0.0.1:5080`） | Host 头没有转交 | `include proxy_params;`（其中第一行就是 Host） |
| 加了 `UseForwardedHeaders` 还是 127.0.0.1 | 放在了别的中间件后面；或者 nginx 不在本机，不在默认信任列表里 | `app.UseForwardedHeaders()` 放在 `Build()` 之后第一行；跨机器时配置 `KnownProxies` |
| 绕过 nginx 直接请求 5080 可以伪造来访 IP（实测） | 本机是已知代理 | 程序只监听 127.0.0.1，防火墙不放行 5080 |
| `proxy_pass http://127.0.0.1:5080`（漏了 `http://`） | `proxy_pass` 要写完整的协议 | `nginx -t` 实测报 `invalid URL prefix in /etc/nginx/sites-enabled/api:9`，补上 `http://` |

---

## 🎯 动手练习

**练习 1：给 api 站点加一个健康检查**

在 `api` 站点里加 `location = /health`，由 **nginx 自己**回答 `nginx ok`，不转给后端。然后停掉 PriceApi，比较 `/health` 和 `/api/products` 的结果。

验收标准：

- PriceApi 停止时，`curl -s -H "Host: api.price.test" http://192.168.1.50/health` 仍然显示 `nginx ok`，`/api/products` 返回 502；
- 能说清楚：监控只看 `/health` 会漏掉什么问题。

**练习 2：在日志里分清两段连接**

访问一次 `http://api.price.test/api/whoami`，然后：

1. 在 nginx 的 `access.log` 最后一行找到访问者 IP；
2. 在 `sudo journalctl -u priceapi` 里确认程序**没有**为每个请求输出一行访问日志（默认日志级别下）。

验收标准：说出 nginx 日志里那个 IP 是谁的，以及为什么排查"谁访问了接口"时应该先看 nginx 的日志。

卡住了看文末参考答案。

---

## 📌 一句话总结

proxy_pass 转给后端，proxy_params 转交原始信息，.NET 用 UseForwardedHeaders 读出来。

## 下一章

页面在 `www.price.test`，接口在 `api.price.test`，浏览器会因为"跨域"拦住页面调用接口。下一章把它们合到同一个域名下。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

思路：`= /health` 是精确匹配，比 `location /` 优先（第 8 章），用 `return` 直接回答，不经过 `proxy_pass`。

```nginx
# /etc/nginx/sites-available/api：第 12 章练习 1 的答案，加上了 /health
server {
    listen 80;
    listen [::]:80;

    server_name api.price.test;

    # nginx 自己回答，不经过后端
    location = /health {
        default_type text/plain;
        return 200 "nginx ok\n";
    }

    location / {
        proxy_pass http://127.0.0.1:5080;
        include proxy_params;
    }
}
```

```bash
ubuntu@web01:~$ sudo nginx -t
ubuntu@web01:~$ sudo systemctl reload nginx
ubuntu@web01:~$ sudo systemctl stop priceapi
ubuntu@web01:~$ curl -s -H "Host: api.price.test" http://192.168.1.50/health
nginx ok
ubuntu@web01:~$ curl -s -o /dev/null -w '%{http_code}\n' -H "Host: api.price.test" http://192.168.1.50/api/products
502
ubuntu@web01:~$ sudo systemctl start priceapi
```

文件在 [`code/ch12/answers/api-health.conf`](../code/ch12/answers/api-health.conf)。`/health` 只能说明 nginx 活着；后端程序挂了它照样回答 `ok`。监控接口服务时，要再监控一个真正经过后端的网址（比如 `/api/products`），或者让程序自己提供一个健康检查接口，由 nginx 转过去。

### 练习 2

```bash
ubuntu@web01:~$ sudo tail -1 /var/log/nginx/access.log
192.168.1.20 - - [11/Dec/2026:07:08:52 +0000] "GET /api/whoami HTTP/1.1" 200 119 "-" "curl/8.18.0"
```

行首的 `192.168.1.20` 是访问者（Windows 电脑）的 IP，nginx 是第一段连接的接收方，它看到的就是真实来访者。PriceApi 的 `appsettings.json` 里 `Microsoft.AspNetCore` 的日志级别是 `Warning`，正常的请求不会写日志，所以 `journalctl -u priceapi` 里只有启动信息。nginx 的访问日志每个请求一行，包括被它直接挡掉、根本没到程序的请求（比如 502、444），所以排查从 nginx 日志开始。

> 第 2 点 journalctl 的输出未实机验证；日志级别取自实测的 `appsettings.json`。
