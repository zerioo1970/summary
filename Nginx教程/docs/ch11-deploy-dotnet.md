# 第 11 章 把 .NET 10 程序部署到 Ubuntu

> 第四部分"后端"的第 1 章。这一章还不涉及 nginx，先让 .NET 程序在 Ubuntu 上稳定运行起来，第 12 章再让 nginx 反向代理过去。

## 这一章解决什么问题

在 Windows Server 上，你把发布好的文件夹放到 IIS 网站目录，应用池会负责启动程序、崩溃后拉起来、开机自动运行。Ubuntu 上没有 IIS，这些事要你自己安排：

- 服务器上要装 .NET 运行时；
- 程序在哪个地址、哪个端口监听；
- 在 ssh 窗口里执行 `dotnet PriceApi.dll` 能跑，**一关窗口程序就没了**，服务器重启也不会自己起来。

这一章把一个 .NET 10 Minimal API 程序发布到 Ubuntu，最后注册成 systemd 服务，像 nginx 一样由系统管理。

## 开始之前

- 第 3 章你已经会了：`apt` 安装软件、`systemctl` 管理服务。
- 你的 Windows 电脑装有 Visual Studio 2026 或 .NET 10 SDK。
- 示例程序 `PriceApi` 在仓库 [`code/ch11/PriceApi/`](../code/ch11/PriceApi/)。它只有一个 `Program.cs`，数据放在内存里，提供这些接口：

  | 接口 | 作用 | 哪一章用 |
  |---|---|---|
  | `GET /api/products` | 产品列表 | 本章起 |
  | `GET /api/products/{id}` | 单个产品，没有就 404 | 本章起 |
  | `GET /api/whoami` | 显示程序看到的来访 IP、http/https、Host | 第 12 章 |
  | `GET /api/slow?seconds=N` | 等 N 秒再回答 | 第 21 章（超时） |
  | `POST /api/upload` | 收数据，回答收到了多少字节 | 第 21 章（上传大小） |

本章 3 个新概念：**框架依赖发布和运行时**、**Kestrel 的监听地址**、**systemd 服务文件**。

---

## 11.1 发布程序，在服务器上装运行时

### 白话定义

`dotnet publish` 把程序编译成可以部署的一组文件。默认是**框架依赖**（framework-dependent）的发布：只包含你自己的程序，运行时（.NET 本身）要服务器上另外安装。发布出来的 `PriceApi.dll` 不分 Windows 和 Linux，在 Windows 上发布的可以直接拿到 Ubuntu 上运行。

### 🖼 图解

```mermaid
graph TB
    A["Windows：dotnet publish<br/>生成 publish 文件夹"] -->|"scp -r publish"| B["服务器：~/publish"]
    B -->|"sudo cp"| C["/opt/priceapi"]
    D["sudo apt install<br/>aspnetcore-runtime-10.0"] --> E["/usr/bin/dotnet<br/>+ ASP.NET Core 运行时"]
    C --> F["dotnet /opt/priceapi/PriceApi.dll"]
    E --> F
```

### 💻 动手

**步骤 1**：先看程序代码。`PriceApi/Program.cs`：

```csharp
// PriceApi/Program.cs：产品价格接口（第 11 章）。数据放在内存里，重点是部署，不是业务
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var products = new List<Product>
{
    new(1, "US-100", "便携超声主机", 12800m),
    new(2, "US-200", "台式超声主机", 25600m),
    new(3, "PR-01", "线阵探头", 3200m),
};

// 产品列表和单个产品
app.MapGet("/api/products", () => products);
app.MapGet("/api/products/{id:int}", (int id) =>
    products.FirstOrDefault(p => p.Id == id) is { } p ? Results.Ok(p) : Results.NotFound());

// 显示程序"看到的"请求信息：第 12 章用它对比经过 nginx 前后的差别
app.MapGet("/api/whoami", (HttpContext ctx) => new
{
    instance = app.Configuration["Instance"] ?? "1",          // 附录 B 运行两份程序时区分是哪一份
    remoteIp = ctx.Connection.RemoteIpAddress?.ToString(),  // 来访者的 IP
    scheme = ctx.Request.Scheme,                            // http 还是 https
    host = ctx.Request.Host.ToString(),                     // 请求里的 Host
    xForwardedFor = ctx.Request.Headers["X-Forwarded-For"].ToString(),
});

// 故意慢的接口：第 21 章演示超时（504）
app.MapGet("/api/slow", async (int seconds) =>
{
    await Task.Delay(TimeSpan.FromSeconds(seconds));
    return Results.Ok(new { waited = seconds });
});

// 接收上传的数据，只统计字节数：第 21 章演示上传大小限制（413）
app.MapPost("/api/upload", async (HttpRequest request) =>
{
    long total = 0;
    var buffer = new byte[81920];
    int read;
    while ((read = await request.Body.ReadAsync(buffer)) > 0) total += read;
    return Results.Ok(new { bytes = total });
});

app.Run();

record Product(int Id, string Code, string Name, decimal Price);
```

项目文件 `PriceApi.csproj` 是 `dotnet new web` 生成的原样，目标框架 `net10.0`，不引用任何 NuGet 包。

**步骤 2**：在 Windows 上发布。两种方式任选：

| 方式 | 操作 |
|---|---|
| Visual Studio 2026 | 解决方案资源管理器里右键项目 → `发布` → 目标选 `文件夹` → 文件夹位置填 `D:\nginx-study\publish` → `完成` → `发布`。配置保持 `Release`，部署模式保持"框架依赖" |
| 命令行 | 在项目文件夹里执行下面的命令 |

```powershell
PS D:\nginx-study\PriceApi> dotnet publish -c Release -o D:\nginx-study\publish
```

> ⚠️ Visual Studio 的菜单和 Windows 上的发布未实机验证。下面的输出是在 Ubuntu 上用 .NET SDK 10.0.116 发布同一个项目得到的，文件清单相同，只是 Windows 上可执行文件叫 `PriceApi.exe`、Ubuntu 上叫 `PriceApi`。

实测输出：

```text
  PriceApi -> /root/PriceApi/bin/Release/net10.0/PriceApi.dll
  PriceApi -> /root/publish/
```

发布出来的文件（实测）：

```text
PriceApi
PriceApi.deps.json
PriceApi.dll
PriceApi.pdb
PriceApi.runtimeconfig.json
PriceApi.staticwebassets.endpoints.json
appsettings.Development.json
appsettings.json
web.config
```

一共 148 KB。`web.config` 是给 IIS 用的，在 Ubuntu 上没有作用，留着也不影响。

**步骤 3**：上传，放到 `/opt/priceapi`：

```powershell
PS D:\nginx-study> scp -r publish ubuntu@192.168.1.50:~/
```

```bash
ubuntu@web01:~$ sudo mkdir -p /opt/priceapi
ubuntu@web01:~$ sudo cp -r ~/publish/. /opt/priceapi/
ubuntu@web01:~$ ls /opt/priceapi
```

`/opt` 是 Linux 上放"另外安装的应用程序"的习惯位置。网站文件放 `/var/www`，程序放 `/opt`，各归各位。

复制好以后，删掉家目录里的临时副本。留着的话，下次 `scp -r publish` 会传进 `~/publish/publish`（第 2 章 2.2 节）：

```bash
ubuntu@web01:~$ rm -rf ~/publish
```

**步骤 4**：安装 ASP.NET Core 运行时。Ubuntu 26.04 自己的软件源里就有，不用添加微软的源：

```bash
ubuntu@web01:~$ sudo apt update
ubuntu@web01:~$ sudo apt install -y aspnetcore-runtime-10.0
ubuntu@web01:~$ dotnet --list-runtimes
```

实测输出：

```text
Microsoft.AspNetCore.App 10.0.16 [/usr/lib/dotnet/shared/Microsoft.AspNetCore.App]
Microsoft.NETCore.App 10.0.16 [/usr/lib/dotnet/shared/Microsoft.NETCore.App]
```

两行都要有。`aspnetcore-runtime-10.0` 会自动带上 `Microsoft.NETCore.App`。软件包版本实测是 `10.0.16-0ubuntu1~26.04.1`，以后 `sudo apt upgrade` 就能拿到安全更新。

`dotnet` 命令在 `/usr/bin/dotnet`（实测是指向 `/usr/lib/dotnet/dotnet` 的软链接），后面写服务文件要用完整路径。

### 改坏一处试试：只装了运行时的一半

如果装的是 `dotnet-runtime-10.0`（只有基础运行时，没有 ASP.NET Core），运行 Web 程序时报：

```text
You must install or update .NET to run this application.

App: /opt/priceapi/PriceApi.dll
Architecture: x64
Framework: 'Microsoft.AspNetCore.App', version '10.0.0' (x64)
.NET location: /usr/lib/dotnet/

No frameworks were found.
```

> 实测方法：临时把 `/usr/lib/dotnet/shared/Microsoft.AspNetCore.App` 移走再运行，得到上面的输出。

`Framework: 'Microsoft.AspNetCore.App'` 说明缺的是 ASP.NET Core 运行时。安装 `aspnetcore-runtime-10.0`。

### 什么时候不该用框架依赖发布

| 情况 | 做法 |
|---|---|
| 服务器不能上网，装不了运行时 | 自包含发布：`dotnet publish -c Release -r linux-x64 --self-contained -o publish`，运行时一起打包，体积约几十 MB，运行时用 `./PriceApi` 而不是 `dotnet PriceApi.dll`。⚠️ 本条未实机验证 |
| 同一台服务器上的几个程序需要不同的 .NET 大版本 | 也用自包含发布，避免互相影响 |

---

## 11.2 先手动运行，看清监听地址

### 白话定义

.NET 程序自带一个 Web 服务器叫 **Kestrel**。不做任何设置时，Kestrel 监听 `http://localhost:5000`。用环境变量 `ASPNETCORE_URLS` 可以改成别的地址和端口。

对接 nginx 时，要让它监听 **`127.0.0.1:5080`**：只接受本机连接，外面的人连不到它，只能经过 nginx（第 1 章 1.3 节）。

### 💻 动手

**步骤 1**：不做任何设置，以 www-data 用户运行一次：

```bash
ubuntu@web01:~$ cd /opt/priceapi
ubuntu@web01:/opt/priceapi$ sudo -u www-data dotnet PriceApi.dll
```

实测输出：

```text
info: Microsoft.Hosting.Lifetime[14]
      Now listening on: http://localhost:5000
info: Microsoft.Hosting.Lifetime[0]
      Application started. Press Ctrl+C to shut down.
info: Microsoft.Hosting.Lifetime[0]
      Hosting environment: Production
info: Microsoft.Hosting.Lifetime[0]
      Content root path: /opt/priceapi
```

程序在前台运行，命令行不会回到提示符。

**步骤 2**：另开一个 PowerShell 窗口，再 ssh 登录一次服务器，在第二个窗口里访问（实测）：

```bash
ubuntu@web01:~$ curl http://localhost:5000/api/products
[{"id":1,"code":"US-100","name":"便携超声主机","price":12800},{"id":2,"code":"US-200","name":"台式超声主机","price":25600},{"id":3,"code":"PR-01","name":"线阵探头","price":3200}]
ubuntu@web01:~$ sudo ss -tlnp | grep dotnet
LISTEN  0  512      127.0.0.1:5000      0.0.0.0:*    users:(("dotnet",pid=80,fd=177))
LISTEN  0  512          [::1]:5000         [::]:*    users:(("dotnet",pid=80,fd=178))
```

**步骤 3**：回到第一个窗口按 `Ctrl+C` 停止程序。然后用 `ASPNETCORE_URLS` 指定地址再运行：

```bash
ubuntu@web01:/opt/priceapi$ sudo -u www-data ASPNETCORE_URLS=http://127.0.0.1:5080 dotnet PriceApi.dll
```

在第二个窗口里（实测）：

```bash
ubuntu@web01:~$ sudo ss -tlnp | grep dotnet
LISTEN  0  512      127.0.0.1:5080      0.0.0.0:*    users:(("dotnet",pid=120,fd=175))
ubuntu@web01:~$ curl http://127.0.0.1:5080/api/products/2
{"id":2,"code":"US-200","name":"台式超声主机","price":25600}
ubuntu@web01:~$ curl -s -o /dev/null -w '%{http_code}\n' http://127.0.0.1:5080/api/products/9
404
ubuntu@web01:~$ curl -sS http://192.168.1.50:5080/api/products
curl: (7) Failed to connect to 192.168.1.50 port 5080 after 0 ms: Could not connect to server
```

> 测试环境用 `runuser -u www-data` 代替 `sudo -u www-data`，效果相同。

### 🔍 拆解运行结果

| 监听地址 | 谁能连 |
|---|---|
| `127.0.0.1:5080` | 只有服务器自己。用服务器的网卡地址 `192.168.1.50:5080` 都连不上，外面更连不上 |
| `0.0.0.0:5080`（写成 `http://0.0.0.0:5080` 或 `http://*:5080`） | 所有网卡，外面也能直接连 |

所以即使防火墙忘了关 5080，外面也访问不到程序。这是两道保险：程序只监听本机，防火墙也不放行。

`sudo -u www-data` 表示"以 www-data 用户运行这条命令"。程序不需要 root 权限，用权限最低的用户跑，被攻破时损失最小（和 nginx 的 worker 同样的道理，第 3 章）。

### 改坏一处试试（1）：端口已被占用

5080 上已经有一个 PriceApi 在运行时，再启动一个（实测，节选）：

```text
fail: Microsoft.Extensions.Hosting.Internal.Host[11]
      Hosting failed to start
      System.IO.IOException: Failed to bind to address http://127.0.0.1:5080: address already in use.
```

程序启动失败、退出。11.3 节注册成服务后，如果你又手动运行了一个，就会看到这个错误。先 `sudo ss -tlnp | grep 5080` 看是谁占着。

### 改坏一处试试（2）：关掉 ssh 窗口

程序在第一个窗口前台运行时，直接关掉这个 PowerShell 窗口。在第二个窗口里再 `curl http://127.0.0.1:5080/api/products`，连不上了：ssh 断开时，系统会结束在这个登录会话里前台运行的程序。

> ⚠️ 本条未实机验证（测试环境没有真实的 ssh 会话断开）。

有人会用 `nohup dotnet PriceApi.dll &` 让它在后台继续跑，但服务器重启后它不会自己起来，崩溃了也没人拉起来。正确的做法是下一节的 systemd 服务。

### 什么时候不该监听 127.0.0.1

| 情况 | 原因 |
|---|---|
| nginx 和 .NET 程序不在同一台服务器上 | nginx 要通过网络连过来，程序要监听内网网卡地址，再用防火墙只允许 nginx 那台机器访问 |
| 程序运行在 Docker 容器里 | 容器里的 `127.0.0.1` 只是容器自己，要监听 `0.0.0.0`，由 Docker 的端口映射控制谁能访问 |

---

## 11.3 写 systemd 服务文件

### 白话定义

systemd 服务文件（unit file）是一个文本文件，告诉 systemd：这个服务用什么命令启动、以哪个用户运行、崩溃了怎么办、开机要不要启动。nginx 的服务文件你在第 3 章看过（`/usr/lib/systemd/system/nginx.service`）。自己写的服务文件放在 `/etc/systemd/system/`。

### 🖼 图解

```mermaid
graph TB
    A["/etc/systemd/system/priceapi.service"] --> B["sudo systemctl daemon-reload<br/>让 systemd 读入新文件"]
    B --> C["sudo systemctl enable --now priceapi<br/>开机自启 + 立即启动"]
    C --> D["systemd 以 www-data 运行<br/>dotnet /opt/priceapi/PriceApi.dll"]
    D -->|"程序崩溃"| E["5 秒后自动重新启动"]
    D -->|"输出的日志"| F["journalctl -u priceapi"]
```

### 💻 动手

**步骤 1**：在 Windows 上新建 `priceapi.service`（仓库 [`code/ch11/priceapi.service`](../code/ch11/priceapi.service)）：

```ini
# /etc/systemd/system/priceapi.service：把 PriceApi 注册成系统服务（第 11 章）
[Unit]
Description=PriceApi (.NET 10 Minimal API)
After=network.target

[Service]
WorkingDirectory=/opt/priceapi
ExecStart=/usr/bin/dotnet /opt/priceapi/PriceApi.dll
Restart=always
RestartSec=5
KillSignal=SIGINT
SyslogIdentifier=priceapi
User=www-data
Environment=ASPNETCORE_ENVIRONMENT=Production
Environment=ASPNETCORE_URLS=http://127.0.0.1:5080
Environment=DOTNET_NOLOGO=1

[Install]
WantedBy=multi-user.target
```

### 🔍 拆解：每一行的意思

| 行 | 含义 | 和 IIS 应用池对照 |
|---|---|---|
| `Description=` | 服务的说明，`systemctl status` 第一行显示它 | 应用池名称 |
| `After=network.target` | 等网络准备好再启动 | — |
| `WorkingDirectory=` | 程序的当前目录，`appsettings.json` 从这里找 | 网站物理路径 |
| `ExecStart=` | 启动命令，**必须写完整路径** `/usr/bin/dotnet` | — |
| `Restart=always`、`RestartSec=5` | 程序退出后 5 秒自动重新启动 | 应用池的"快速故障防护"、自动回收 |
| `KillSignal=SIGINT` | 停止服务时发送的信号，相当于按 `Ctrl+C`，.NET 程序收到后会正常关闭 | — |
| `SyslogIdentifier=priceapi` | 日志里显示的名字 | — |
| `User=www-data` | 以哪个用户运行 | 应用池标识 |
| `Environment=` | 环境变量，一行一个。`ASPNETCORE_URLS` 就是 11.2 节的监听地址 | 应用池的环境变量 |
| `WantedBy=multi-user.target` | `enable` 时把它挂到"正常开机"流程上，实现开机自启 | 启动模式"自动" |

> 这份写法参考了微软文档《Host ASP.NET Core on Linux with Nginx》里的服务文件示例。测试环境用 `systemd-analyze verify`（systemd 259）检查过这个文件，没有报错。

**步骤 2**：上传并放到 `/etc/systemd/system/`：

```powershell
PS D:\nginx-study> scp priceapi.service ubuntu@192.168.1.50:~/
```

```bash
ubuntu@web01:~$ sudo cp ~/priceapi.service /etc/systemd/system/priceapi.service
ubuntu@web01:~$ sudo systemd-analyze verify /etc/systemd/system/priceapi.service
```

`systemd-analyze verify` 检查服务文件的写法，没有问题时**什么都不输出**（实测）。

**步骤 3**：先确认 11.2 节手动运行的程序已经用 `Ctrl+C` 停掉了（否则 5080 被占用）。然后让 systemd 读入新文件，启用并启动：

```bash
ubuntu@web01:~$ sudo systemctl daemon-reload
ubuntu@web01:~$ sudo systemctl enable --now priceapi
Created symlink '/etc/systemd/system/multi-user.target.wants/priceapi.service' → '/etc/systemd/system/priceapi.service'.
```

> ⚠️ 本节从这里开始的 `systemctl`、`journalctl` 输出未实机验证（测试环境没有以 systemd 启动）。`Created symlink` 一行的格式和第 3 章安装 nginx 时实测看到的一样。

| 命令 | 作用 |
|---|---|
| `daemon-reload` | 新建或修改了服务文件后必须执行，systemd 才会重新读 |
| `enable --now` | `enable` 设成开机自启，`--now` 同时立即启动 |

**步骤 4**：看状态：

```bash
ubuntu@web01:~$ sudo systemctl status priceapi
```

要看的两处和第 3 章看 nginx 时一样：`Loaded:` 行里是 `enabled`，`Active:` 是 `active (running)`。下面还会显示最近几行程序日志，应该能看到 `Now listening on: http://127.0.0.1:5080`。按 `q` 退出。

**步骤 5**：验证：

```bash
ubuntu@web01:~$ curl http://127.0.0.1:5080/api/products/2
{"id":2,"code":"US-200","name":"台式超声主机","price":25600}
```

现在关掉所有 ssh 窗口，再登录回来访问，程序还在运行。

**步骤 6**：看程序的日志：

```bash
ubuntu@web01:~$ sudo journalctl -u priceapi -n 20
ubuntu@web01:~$ sudo journalctl -u priceapi -f
```

| 参数 | 含义 |
|---|---|
| `-u priceapi` | 只看这个服务的日志 |
| `-n 20` | 最后 20 行 |
| `-f` | 持续显示新日志，按 `Ctrl+C` 退出 |

程序用 `Console.WriteLine` 或 `ILogger` 输出的内容都在这里，相当于 Windows "事件查看器"里应用程序的日志。

### 发布新版本

程序改了以后，从 Windows 发布到服务器上线的完整过程：

```mermaid
graph TB
    A["Windows：dotnet publish<br/>-c Release -o publish"] --> B["scp -r publish<br/>到服务器 ~/"]
    B --> C["sudo systemctl stop priceapi"]
    C --> D["清空 /opt/priceapi<br/>复制新文件进去"]
    D --> E["sudo systemctl start priceapi"]
    E --> F{"curl 5080<br/>返回 200 吗"}
    F -->|"是"| G["rm -rf ~/publish<br/>完成"]
    F -->|"不是"| H["journalctl -u priceapi<br/>看启动日志"]
```

**步骤 1**：在 Windows 上重新发布。先删掉旧的 `publish` 文件夹，免得旧文件混进来：

```powershell
PS D:\nginx-study> Remove-Item -Recurse -Force D:\nginx-study\publish
PS D:\nginx-study> cd PriceApi
PS D:\nginx-study\PriceApi> dotnet publish -c Release -o D:\nginx-study\publish
PS D:\nginx-study\PriceApi> cd ..
PS D:\nginx-study> scp -r publish ubuntu@192.168.1.50:~/
```

`Remove-Item -Recurse -Force` 是 PowerShell 里删除整个文件夹的命令，相当于在资源管理器里删掉它。

**步骤 2**：在服务器上替换文件并重启程序：

```bash
ubuntu@web01:~$ sudo systemctl stop priceapi
ubuntu@web01:~$ sudo rm -rf /opt/priceapi/*
ubuntu@web01:~$ sudo cp -r ~/publish/. /opt/priceapi/
ubuntu@web01:~$ sudo systemctl start priceapi
ubuntu@web01:~$ rm -rf ~/publish
ubuntu@web01:~$ curl -s -o /dev/null -w '%{http_code}\n' http://127.0.0.1:5080/api/products
```

最后一条显示 `200` 就说明新版本起来了。和 IIS 上"先停应用池再覆盖文件"是一个道理：Linux 上运行中的程序文件虽然也能覆盖，但新旧文件混在一起时程序可能出错，先停再换更稳。

> ⚠️ `sudo rm -rf /opt/priceapi/*` 会连 `appsettings.json` 一起删掉，换成 Windows 上发布出来的那份。如果你在服务器上直接改过 `/opt/priceapi/appsettings.json`（比如数据库连接字符串），先备份：`sudo cp /opt/priceapi/appsettings.json ~/nginx-backup/`，复制完新版本后再 `sudo cp ~/nginx-backup/appsettings.json /opt/priceapi/` 拷回去。更稳妥的办法是服务器专用的设置不写进 `appsettings.json`，而是像 `ASPNETCORE_URLS` 一样写在服务文件的 `Environment=` 里，发布时就不会被覆盖。

### 改坏一处试试（1）：改了服务文件没有 daemon-reload

修改 `priceapi.service`（比如把端口改成 5081）后直接 `sudo systemctl restart priceapi`，systemd 会提示服务文件在磁盘上已改变、需要先执行 `systemctl daemon-reload`，程序仍按旧设置运行。

> ⚠️ 本条未实机验证，提示的原文以你看到的为准。

### 改坏一处试试（2）：程序启动就崩溃

如果 `ExecStart` 的路径写错（比如 `/opt/priceapi/PriceAPI.dll`，大小写不对，Linux 区分大小写），程序一启动就退出，`Restart=always` 会每 5 秒重试一次。`systemctl status` 里能看到 `activating (auto-restart)`，`journalctl -u priceapi` 里能看到 dotnet 的报错。

> ⚠️ 本条未实机验证。

**看服务为什么起不来，第一步永远是 `sudo journalctl -u 服务名 -n 50`。**

### 什么时候不该写成服务

| 情况 | 原因 |
|---|---|
| 只是想临时试一下程序能不能在 Linux 上跑 | 11.2 节手动运行就够了，试完 `Ctrl+C` |
| 一次性的数据处理脚本，跑完就结束 | 服务是给"一直运行"的程序用的。定时执行的任务用 cron 或 systemd timer |

---

## 🧱 类比

| 概念 | 日常生活里的样子 |
|---|---|
| 框架依赖发布 | 你只带菜谱和食材去朋友家做饭，厨房（运行时）用他家的 |
| 监听 127.0.0.1 | 后厨的门只对店内开，顾客只能通过前台（nginx）点菜 |
| systemd 服务 | 雇了一个值班经理：每天开门时叫厨师上岗，厨师晕倒了 5 秒后叫下一个，所有情况都记在值班日志（journalctl）里 |

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| `You must install or update .NET to run this application. ... Framework: 'Microsoft.AspNetCore.App'`（实测） | 没装 ASP.NET Core 运行时，或只装了 `dotnet-runtime-10.0` | `sudo apt install -y aspnetcore-runtime-10.0`，再 `dotnet --list-runtimes` 确认两行都有 |
| 程序启动日志写的是 `http://localhost:5000`（实测） | 没设置 `ASPNETCORE_URLS`，用了默认地址 | 服务文件里加 `Environment=ASPNETCORE_URLS=http://127.0.0.1:5080` |
| `Failed to bind to address http://127.0.0.1:5080: address already in use`（实测） | 手动运行的那份还没停，或者服务已经在运行 | `sudo ss -tlnp | grep 5080` 找到占用的进程；手动运行的按 `Ctrl+C` |
| 外面用 `192.168.1.50:5080` 访问不了 | 程序只监听 127.0.0.1，这是故意的 | 这是正确的状态。外面访问走 nginx，第 12 章配置 |
| 关掉 ssh 窗口程序就停了 | 在前台运行，随登录会话结束 | 注册成 systemd 服务 |
| 改了服务文件不生效 | 没执行 `sudo systemctl daemon-reload` | 先 `daemon-reload` 再 `restart` |

---

## 🎯 动手练习

**练习 1：用配置文件代替环境变量指定端口**

不改服务文件里的 `ASPNETCORE_URLS`，先在手动运行时验证：在 `/opt/priceapi/appsettings.json` 里加一项 `"Urls": "http://127.0.0.1:5090"`，不设环境变量运行程序。

验收标准：启动日志显示 `Now listening on: http://127.0.0.1:5090`；`curl http://127.0.0.1:5090/api/products/1` 返回 1 号产品。做完把 `appsettings.json` 改回原样。

**练习 2：看懂 whoami**

程序运行在 5080 时，在服务器上执行 `curl http://127.0.0.1:5080/api/whoami`，记下输出。

验收标准：能说出 `remoteIp`、`scheme`、`host` 三项各是什么值，以及为什么 `xForwardedFor` 是空的。第 12 章会和经过 nginx 之后的结果对比。

卡住了看文末参考答案。

---

## 📌 一句话总结

装 aspnetcore-runtime，程序只监听 127.0.0.1:5080，用 systemd 服务管理。

## 下一章

程序在服务器内部跑起来了，外面还访问不到。下一章让 nginx 做反向代理，把外面的请求转给它，并让程序拿到访问者的真实 IP。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

思路：`ASPNETCORE_URLS` 环境变量和 `appsettings.json` 里的 `Urls` 是同一个设置的两种写法。环境变量优先级更高，所以验证时不要设置它。

`/opt/priceapi/appsettings.json` 改成下面这样。注意 `"AllowedHosts": "*"` 后面**要加一个逗号**：JSON 里每一项之间用逗号分开，最后一项后面不能有逗号。漏了逗号，程序一启动就退出，实测报：

```text
Unhandled exception. System.IO.InvalidDataException: Failed to load configuration from file '/opt/priceapi/appsettings.json'.
 ---> System.FormatException: Could not parse the JSON file.
 ---> System.Text.Json.JsonReaderException: '"' is invalid after a value. Expected either ',', '}', or ']'. LineNumber: 8 | BytePositionInLine: 2.
```

`Expected either ','` 就是"这里缺一个逗号"，`LineNumber` 从 0 开始数，8 指的是第 9 行 `"Urls"` 那一行，缺的逗号在它的上一行末尾。

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",
  "Urls": "http://127.0.0.1:5090"
}
```

```bash
ubuntu@web01:~$ sudo cp /opt/priceapi/appsettings.json ~/nginx-backup/appsettings.json.bak
ubuntu@web01:~$ sudo nano /opt/priceapi/appsettings.json
ubuntu@web01:~$ cd /opt/priceapi
ubuntu@web01:/opt/priceapi$ sudo -u www-data dotnet PriceApi.dll
info: Microsoft.Hosting.Lifetime[14]
      Now listening on: http://127.0.0.1:5090
```

另一个窗口：

```bash
ubuntu@web01:~$ curl http://127.0.0.1:5090/api/products/1
{"id":1,"code":"US-100","name":"便携超声主机","price":12800}
```

`Ctrl+C` 停止，再 `sudo cp ~/nginx-backup/appsettings.json.bak /opt/priceapi/appsettings.json` 恢复。服务文件里写了 `ASPNETCORE_URLS`，所以就算这一项没改回去，服务仍然监听 5080。

### 练习 2

```bash
ubuntu@web01:~$ curl http://127.0.0.1:5080/api/whoami
{"instance":"1","remoteIp":"127.0.0.1","scheme":"http","host":"127.0.0.1:5080","xForwardedFor":""}
```

| 项 | 值 | 原因 |
|---|---|---|
| `remoteIp` | `127.0.0.1` | curl 就在服务器上，从本机连过来 |
| `scheme` | `http` | 用的是 http |
| `host` | `127.0.0.1:5080` | curl 根据网址自动填的 Host 头 |
| `xForwardedFor` | 空 | 没有经过任何代理，没人添加这个头 |

经过 nginx 以后，`remoteIp` 会一直是 `127.0.0.1`，不管真正的访问者是谁，这就是第 12 章要解决的问题。
