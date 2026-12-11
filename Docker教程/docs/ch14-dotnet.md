# 第 14 章 打包 .NET 10 Minimal API

## 这一章解决什么问题

以前把 .NET 程序部署到服务器，要先在服务器上装对版本的 .NET 运行时，再把 VS 发布出来的文件拷过去。服务器上的运行时版本和开发机不一致、少装了 ASP.NET Core 运行时、换一台服务器又要重新装一遍，这些问题你一定遇到过。

做成镜像以后，镜像里自带了对版本的运行时，服务器上只要有 Docker。但程序要先编译，编译要用 .NET SDK（一千多 MB），运行只需要运行时。如果把 SDK 一起放进最终镜像，镜像又大又带着源代码。这一章用**多阶段构建**解决：在 SDK 镜像里编译，只把编译结果放进只有运行时的镜像。

## 开始之前

- 上一章你已经会写 Dockerfile（FROM、COPY、EXPOSE），会用 `docker build -t 名字:版本 .`，知道构建缓存的规则。
- **Ubuntu 上不需要安装 .NET SDK**，编译在容器里完成。
- 本章的项目放在主目录下的 `PriceApi` 目录（仓库里是 `code/ch14/PriceApi/`），命令都在这里执行：

```bash
mkdir -p ~/PriceApi
cd ~/PriceApi
```

本章有 3 个新概念：**多阶段构建**、**RUN / WORKDIR / ENTRYPOINT 指令**、**.NET 官方镜像的默认设置（端口 8080、app 用户）**。

> 💡 本章输出是实测的：SDK 10.0.405，运行时 10.0.16。
> 第一次构建要下载 SDK 镜像（下载约 360 MB）和运行时镜像（约 100 MB）。它们在微软的仓库 `mcr.microsoft.com`，国内慢的话参考第 3 章配置代理。

---

## 14.1 准备程序

一个最小的价格接口：两个文件。在 Windows 上用 VS 2026 新建“ASP.NET Core 空”项目也能得到类似的文件，这里直接手写，方便你在 Ubuntu 上照着做。

```bash
nano PriceApi.csproj
```

```xml
<!-- PriceApi.csproj：.NET 10 的 Web 项目 -->
<Project Sdk="Microsoft.NET.Sdk.Web">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>

</Project>
```

```bash
nano Program.cs
```

```csharp
// Program.cs：最小的价格接口（数据先放在内存里，第 19 章改成读 SQL Server）
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var products = new List<Product>
{
    new(1, "P-001", "彩超主机 X5", 680000.00m),
    new(2, "P-002", "凸阵探头 C5-1", 45000.00m),
    new(3, "P-003", "耦合剂 250ml", 18.50m),
};

// 健康检查：返回运行环境信息，方便确认“我连到的是哪个容器”
app.MapGet("/api/health", () => new
{
    status = "ok",
    machine = Environment.MachineName,
    dotnet = Environment.Version.ToString(),
    time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
});

app.MapGet("/api/products", () => products);

app.Run();

record Product(int Id, string Code, string Name, decimal Price);
```

两个接口：`/api/health` 返回状态和机器名，`/api/products` 返回产品列表。`Environment.MachineName` 在容器里就是容器的主机名（容器 ID），用来确认请求到了哪个容器。

## 14.2 多阶段 Dockerfile

### 🖼 图解

![第 1 阶段在 SDK 镜像里编译，第 2 阶段在运行时镜像里只放编译结果](images/ch14-multistage.png)

### 💻 动手

```bash
nano Dockerfile
```

```dockerfile
# Dockerfile：多阶段构建 .NET 10 Minimal API
# ---------- 第 1 阶段：在 SDK 镜像里编译 ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# 先只复制项目文件并还原依赖：项目文件不变时，这一层可以用缓存
COPY PriceApi.csproj .
RUN dotnet restore

# 再复制全部源代码并发布
COPY . .
RUN dotnet publish -c Release -o /app --no-restore

# ---------- 第 2 阶段：只带运行时的最终镜像 ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app

# 只从第 1 阶段拿编译好的结果，SDK 和源代码都不进最终镜像
COPY --from=build /app .

# aspnet 镜像默认在 8080 端口监听
EXPOSE 8080
ENTRYPOINT ["dotnet", "PriceApi.dll"]
```

（14.4 节还会在最后加一行 `USER`，仓库里的文件是加了以后的版本。）

### 新指令

| 指令 | 作用 | 这里的意思 |
|---|---|---|
| `FROM 镜像 AS 名字` | 开始一个阶段，并给它起名字 | 第 1 阶段叫 `build` |
| 第二个 `FROM` | 开始新的阶段。**最终镜像只由最后一个阶段决定** | 以 aspnet 运行时镜像为底 |
| `WORKDIR 目录` | 设置后面指令的当前目录，目录不存在会自动创建 | 编译在 `/src` 里进行；最终镜像里程序放在 `/app` |
| `RUN 命令` | 在构建过程中执行一条命令，结果成为新的一层 | 执行 `dotnet restore`、`dotnet publish` |
| `COPY --from=build 源 目标` | 从另一个阶段复制文件，而不是从构建上下文 | 从 build 阶段的 `/app` 复制编译结果 |
| `ENTRYPOINT ["程序", "参数"]` | 容器启动时运行的主程序 | 运行 `dotnet PriceApi.dll` |

`COPY PriceApi.csproj .` 里的 `.` 指的是当前目录，也就是 `WORKDIR` 设的 `/src`。

`dotnet publish` 的参数和你在命令行里发布时一样：`-c Release` 发布版，`-o /app` 输出目录，`--no-restore` 不再还原（上一步已经还原过了）。

### 为什么先复制 csproj、后复制源代码

这是利用第 13 章的构建缓存：

| 步骤 | 什么时候需要重新执行 |
|---|---|
| `COPY PriceApi.csproj .` + `RUN dotnet restore` | 只有 csproj 变了（加减了 NuGet 包）才重新执行 |
| `COPY . .` + `RUN dotnet publish` | 任何一个源文件改了都重新执行 |

改代码是天天的事，加 NuGet 包很少。把还原依赖放在前面，平时改代码只需要重新编译，不用重新下载 NuGet 包。本章的项目没有引用 NuGet 包，还原很快；第 19 章加了数据库驱动以后，差别就明显了。

![改源代码只让 publish 层重做，改 csproj 才让 restore 层重做](images/ch14-restore-cache.png)

## 14.3 构建和运行

### 💻 动手

```bash
time docker build -t price-api:1.0 .
```

```text
#0 building with "default" instance using docker driver
……
#7 [build 1/6] FROM mcr.microsoft.com/dotnet/sdk:10.0@sha256:aff8e56307cc2389d1b07d60a2d9512402361d445be6e24630e1edf89ae50bcd
#7 DONE 0.4s

#5 [stage-1 1/3] FROM mcr.microsoft.com/dotnet/aspnet:10.0@sha256:e4f02c02f087efd118ac2d279306df7ef2c686945dd9e42e53a5666564830cd7
#5 DONE 0.3s

#8 [stage-1 2/3] WORKDIR /app
#8 DONE 0.1s

#9 [build 2/6] WORKDIR /src
#9 DONE 0.0s

#10 [build 3/6] COPY PriceApi.csproj .
#10 DONE 0.1s

#11 [build 4/6] RUN dotnet restore
#11 1.115   Determining projects to restore...
#11 1.462   Restored /src/PriceApi.csproj (in 67 ms).
#11 DONE 1.5s

#12 [build 5/6] COPY . .
#12 DONE 0.1s

#13 [build 6/6] RUN dotnet publish -c Release -o /app --no-restore
#13 3.507   PriceApi -> /src/bin/Release/net10.0/PriceApi.dll
#13 3.540   PriceApi -> /app/
#13 DONE 3.6s

#14 [stage-1 3/3] COPY --from=build /app .
#14 DONE 0.1s
……
real	0m6.843s
```

（实测时两个基础镜像已经提前下载好了，所以只用了 7 秒；第一次构建要加上下载时间。）

### 🔍 看结果

| 输出 | 含义 |
|---|---|
| `[build 1/6]` … `[build 6/6]` | 第 1 阶段（名叫 build）的 6 个步骤 |
| `[stage-1 1/3]` … `[stage-1 3/3]` | 第 2 阶段的 3 个步骤。没起名字的阶段，Docker 叫它 stage-1（从 0 开始数） |
| 两个阶段的步骤交错出现 | BuildKit 会同时执行互不依赖的步骤，比如两个 FROM 可以同时准备 |
| `RUN dotnet restore` 输出了 `Restored ...` | RUN 的输出前面带着时间（秒），比如 `1.462` |
| `PriceApi -> /app/` | 发布到了 `/app`，第 2 阶段从这里拿文件 |

### 看镜像有多大

```bash
docker images price-api
```

```text
IMAGE           ID             DISK USAGE   CONTENT SIZE   EXTRA
price-api:1.0   4281fc1ff644        348MB          100MB
```

348 MB，和 aspnet 运行时镜像本身（348 MB）几乎一样，你的程序只多了一层：

```bash
docker history price-api:1.0 --format 'table {{.CreatedBy}}\t{{.Size}}' | head -5
```

```text
CREATED BY                                      SIZE
ENTRYPOINT ["dotnet" "PriceApi.dll"]            0B
EXPOSE 8080/tcp                                 0B
COPY /app . # buildkit                          135kB
WORKDIR /app                                    0B
```

编译结果只有 135 kB。

### 运行

```bash
docker run -d --name api -p 5080:8080 price-api:1.0
docker logs api
```

```text
400067c23c96419cb5029a056576494993450dc5af1b05691e98417650d6235f
info: Microsoft.Hosting.Lifetime[14]
      Now listening on: http://[::]:8080
info: Microsoft.Hosting.Lifetime[0]
      Application started. Press Ctrl+C to shut down.
info: Microsoft.Hosting.Lifetime[0]
      Hosting environment: Production
info: Microsoft.Hosting.Lifetime[0]
      Content root path: /app
```

熟悉的 ASP.NET Core 启动日志：在 8080 端口监听，环境是 Production。访问接口：

```bash
curl http://localhost:5080/api/health
curl http://localhost:5080/api/products
```

```text
{"status":"ok","machine":"400067c23c96","dotnet":"10.0.16","time":"2026-12-11 09:33:45"}
[{"id":1,"code":"P-001","name":"彩超主机 X5","price":680000.00},{"id":2,"code":"P-002","name":"凸阵探头 C5-1","price":45000.00},{"id":3,"code":"P-003","name":"耦合剂 250ml","price":18.50}]
```

`machine` 是容器 ID 的前 12 位，`dotnet` 是镜像里的运行时版本 10.0.16。服务器上没有装 .NET，程序照样运行。

看看最终镜像里有什么：

```bash
docker exec api ls /app
```

```text
PriceApi
PriceApi.deps.json
PriceApi.dll
PriceApi.pdb
PriceApi.runtimeconfig.json
PriceApi.staticwebassets.endpoints.json
web.config
```

和你在 Windows 上 `dotnet publish` 出来的文件一样（`web.config` 是给 IIS 用的，在这里用不到）。没有 `Program.cs`，没有 SDK：

```bash
docker run --rm --entrypoint ls price-api:1.0 /src
docker run --rm --entrypoint dotnet price-api:1.0 --list-sdks
docker run --rm --entrypoint dotnet price-api:1.0 --list-runtimes
```

```text
ls: cannot access '/src': No such file or directory
Microsoft.AspNetCore.App 10.0.16 [/usr/share/dotnet/shared/Microsoft.AspNetCore.App]
Microsoft.NETCore.App 10.0.16 [/usr/share/dotnet/shared/Microsoft.NETCore.App]
```

`--list-sdks` 没有任何输出，说明没有 SDK；只有两个运行时。`--entrypoint 程序` 临时替换镜像的 ENTRYPOINT，用来在镜像里运行别的命令。

```bash
docker stop api
docker rm api
```

### 改代码以后再构建：缓存的效果

把 `Program.cs` 里的“X5”改成“X6”，再构建：

```bash
sed -i 's/"彩超主机 X5"/"彩超主机 X6"/' Program.cs
time docker build -t price-api:1.1 .
```

关键几行：

```text
#9 [build 3/6] COPY PriceApi.csproj .
#9 CACHED
#10 [build 4/6] RUN dotnet restore
#10 CACHED
#11 [build 5/6] COPY . .
#11 DONE 0.0s
#12 [build 6/6] RUN dotnet publish -c Release -o /app --no-restore
#12 DONE 3.4s
……
real	0m4.396s
```

csproj 没变，`restore` 用了缓存；源代码变了，`publish` 重新执行。

### 改坏一处试试

**改法 1：ENTRYPOINT 里的 dll 名大小写写错**（Linux 区分大小写，Windows 不区分）：

```dockerfile
ENTRYPOINT ["dotnet", "priceapi.dll"]
```

改完后用一个专门的标签构建并运行：

```bash
docker build -t price-api:bad .
docker run --rm price-api:bad
```

```text
The command could not be loaded, possibly because:
  * You intended to execute a .NET application:
      The application 'priceapi.dll' does not exist or is not a managed .dll or .exe.
  * You intended to execute a .NET SDK command:
      No .NET SDKs were found.
```

构建能成功，运行时才报错（试完记得把 Dockerfile 改回 `PriceApi.dll`）。`The application 'priceapi.dll' does not exist`：Linux 上 `priceapi.dll` 和 `PriceApi.dll` 是两个不同的文件。在 Windows 上开发时养成的“大小写无所谓”的习惯，到了容器里要改掉。

**改法 2：csproj 文件名写错**（`PriceApi.csprj`）：

```text
#9 ERROR: failed to calculate checksum of ref ...: "/PriceApi.csprj": not found
```

和第 13 章 COPY 源路径写错是同一个错误。

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | 多阶段构建是在一个 Dockerfile 里写多个 FROM，前面的阶段负责编译，最后一个阶段只用 `COPY --from` 拿编译结果，最终镜像只包含最后一个阶段 |
| 业务场景 | 价格系统后端交给医院信息科部署，给他们一个镜像就行：里面没有源代码、没有 SDK，他们的服务器也不用装 .NET |
| 反例：什么时候不该用 | 像第 13 章那样不需要编译的静态网页，一个阶段就够了；不要为了“看起来专业”硬拆阶段 |

## 14.4 .NET 镜像的两个默认设置

### 默认端口是 8080

从 .NET 8 开始，官方镜像默认让程序监听 **8080**，而不是以前的 80：

![-p 5080:80 转到容器 80 没有程序；-p 5080:8080 转到 ASP.NET Core 监听的 8080](images/ch14-port-8080.png)

```bash
docker run --rm --entrypoint printenv price-api:1.0 ASPNETCORE_HTTP_PORTS
```

```text
8080
```

镜像里设了环境变量 `ASPNETCORE_HTTP_PORTS=8080`，ASP.NET Core 读它决定监听哪个端口。网上很多旧资料写 `-p 5080:80`：

```bash
docker run -d --name api -p 5080:80 price-api:1.1
curl http://localhost:5080/api/health
docker logs api | grep -i listening
```

```text
b7d93450d54cbb282a61256b42931ad8e2e127a39bbfd263009f1eb7f505b39b
curl: (56) Recv failure: Connection reset by peer
      Now listening on: http://[::]:8080
```

第 6 章见过的 `Connection reset by peer`：映射到了容器的 80，但程序在 8080。日志里 `Now listening on` 那一行说明了真实的端口。要么改映射为 `-p 5080:8080`，要么用环境变量让程序改听 80：

```bash
docker rm -f api
docker run -d --name api -p 5080:80 -e ASPNETCORE_HTTP_PORTS=80 price-api:1.1
docker logs api | head -2
```

```text
info: Microsoft.Hosting.Lifetime[14]
      Now listening on: http://[::]:80
```

**推荐保持 8080**，只改 `-p` 左边的主机端口，原因见下一段。

ASP.NET Core 的其他设置也能用环境变量传，规则和在 Windows 上一样，比如：

```bash
docker rm -f api
docker run -d --name api -p 5080:8080 -e TZ=Asia/Shanghai -e ASPNETCORE_ENVIRONMENT=Development price-api:1.1
curl http://localhost:5080/api/health
docker logs api | grep -i environment
```

```text
{"status":"ok","machine":"f4b9ac57447c","dotnet":"10.0.16","time":"2026-12-11 17:36:58"}
      Hosting environment: Development
```

`time` 变成了北京时间（aspnet 镜像带有时区数据），环境变成了 Development。appsettings.json 里的任何配置也都可以用环境变量覆盖（层级用两个下划线 `__` 分隔，如 `ConnectionStrings__Default`），第 19 章传数据库连接串就用这个方法。

```bash
docker rm -f api
```

### 默认用 root 运行，应该改成 app 用户

```bash
docker run -d --name api -p 5080:8080 price-api:1.1
docker exec api id
docker rm -f api
```

```text
uid=0(root) gid=0(root) groups=0(root)
```

程序以 root 身份运行。容器里的 root 虽然受到隔离限制，但万一程序有漏洞被攻破，攻击者在容器里就是 root，危险更大。官方镜像里**已经建好了一个普通用户 `app`**，只是默认没有启用：

```bash
docker run --rm --entrypoint sh price-api:1.1 -c 'echo APP_UID=$APP_UID; id app'
```

```text
APP_UID=1654
uid=1654(app) gid=1654(app) groups=1654(app)
```

在 Dockerfile 的 ENTRYPOINT 前面加一行：

```dockerfile
# 用镜像里预先建好的普通用户 app（编号存在 APP_UID 变量里）运行，不用 root
USER $APP_UID
ENTRYPOINT ["dotnet", "PriceApi.dll"]
```

`USER` 指令设置后面的步骤和容器运行时用哪个用户。`$APP_UID` 是镜像里预设的环境变量，值是 1654。

```bash
docker build -t price-api:1.2 .
docker run -d --name api -p 5080:8080 price-api:1.2
docker exec api id
curl http://localhost:5080/api/health
```

```text
uid=1654(app) gid=1654(app) groups=1654(app)
{"status":"ok","machine":"404d97d6e4d0","dotnet":"10.0.16","time":"2026-12-11 09:37:07"}
```

现在程序以 app 用户运行，接口照常工作。这也是默认端口改成 8080 的原因之一：传统上 1024 以下的端口（比如 80）只有 root 能用，8080 普通用户也能用。

![不写 USER 时以 root 运行，加 USER $APP_UID 后以 app 用户运行，8080 端口不受影响](images/ch14-user.png)

```bash
docker rm -f api
```

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | .NET 8 及以后的官方镜像默认监听 8080，并自带一个普通用户 app（`$APP_UID`），在 Dockerfile 里加 `USER $APP_UID` 就能不用 root 运行 |
| 业务场景 | 安全检查要求“容器里的程序不能以 root 运行”，加一行 USER 就满足了，端口映射写 `-p 主机端口:8080` |
| 反例：什么时候不该用 | 程序需要往某个目录写文件（比如上传目录）时，app 用户可能没有写权限，要在 Dockerfile 里事先把那个目录的属主改成 app，不要为了省事去掉 USER 回到 root |

## 14.5 对比：单阶段写法

为了看清多阶段构建省了什么，写一个单阶段的版本对比（不推荐这样用）：

```dockerfile
# Dockerfile.single：单阶段写法（对比用，不推荐）
FROM mcr.microsoft.com/dotnet/sdk:10.0
WORKDIR /src
COPY . .
RUN dotnet publish -c Release -o /app
WORKDIR /app
ENTRYPOINT ["dotnet", "PriceApi.dll"]
```

```bash
docker build -f Dockerfile.single -t price-api:single .
docker images price-api
```

`-f 文件名` 指定用哪个 Dockerfile。

```text
IMAGE              ID             DISK USAGE   CONTENT SIZE   EXTRA
price-api:1.0      4281fc1ff644        348MB          100MB
price-api:1.1      cd10c5fb371b        348MB          100MB
price-api:single   874470fef43f       1.31GB          359MB
```

```bash
docker run --rm --entrypoint ls price-api:single /src
docker run --rm --entrypoint dotnet price-api:single --list-sdks
```

```text
Dockerfile
Dockerfile.single
PriceApi.csproj
Program.cs
bin
obj
10.0.405 [/usr/share/dotnet/sdk]
```

### 🖼 图解

![单阶段镜像 1.31 GB，带着 SDK 和源代码；多阶段镜像 348 MB，只有运行时和编译结果](images/ch14-size.png)

单阶段镜像大了快 4 倍，而且源代码、Dockerfile 都在里面。拿到镜像的人用一条 `docker run ... ls /src` 就能看到你的代码。

```bash
docker rmi price-api:single
rm Dockerfile.single
```

---

## 🧱 类比

| Docker 里的东西 | 日常生活里的类比 |
|---|---|
| 第 1 阶段（SDK） | 工厂的生产车间，有机床、模具、原材料 |
| 第 2 阶段（运行时） | 包装好的成品箱 |
| `COPY --from=build` | 从车间只取成品装箱，机床和边角料留在车间 |
| 单阶段镜像 | 把整个车间连同图纸一起打包发给客户 |
| `USER $APP_UID` | 让普通员工操作设备，而不是让厂长亲自上 |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| `-p 5080:80` 后 `Connection reset by peer` | .NET 8+ 官方镜像默认监听 8080 | 写成 `-p 5080:8080`；日志 `Now listening on` 那一行是真实端口 |
| `The application 'priceapi.dll' does not exist` | ENTRYPOINT 里的 dll 名大小写和实际文件不一致，Linux 区分大小写 | 照着 `docker run --rm --entrypoint ls 镜像 /app` 列出的文件名写 |
| 每次改一行代码，构建都要重新下载 NuGet 包 | 先 `COPY . .` 再 restore，任何文件变化都让 restore 失效 | 先单独 COPY csproj 并 restore，再 COPY 其余代码 |
| 镜像 1 GB 以上 | 最终阶段用了 sdk 镜像 | 最后一个 FROM 用 `mcr.microsoft.com/dotnet/aspnet:10.0` |
| 程序在容器里以 root 运行 | 官方镜像默认用户是 root | Dockerfile 里加 `USER $APP_UID` |
| 在 Windows 上编译过的项目目录拷到 Ubuntu 构建，构建很慢或 restore 出怪错 | `COPY . .` 把 bin、obj 也复制进了构建阶段（最终镜像里没有，但上下文变大、缓存失效，Windows 生成的 obj 还会干扰 restore） | 第 15 章的 `.dockerignore` |
| 下载 `mcr.microsoft.com/dotnet/...` 很慢 | 不在 Docker Hub，加速地址不管用 | 配 dockerd 代理（第 3 章） |

## 🎯 动手练习

**练习 1：按编码查询**

给 Program.cs 加一个接口 `GET /api/products/{code}`：找到就返回这个产品，找不到返回 404。构建 `price-api:1.3`。

验收标准：

- 构建输出里 `RUN dotnet restore` 是 `CACHED`；
- `curl http://localhost:5080/api/products/P-002` 返回凸阵探头那一条；
- `curl -s -o /dev/null -w '%{http_code}\n' http://localhost:5080/api/products/X-999` 输出 404；
- 容器里 `id` 是 app 用户。

**练习 2：一个镜像跑两个实例**

用同一个镜像 `price-api:1.3` 启动 `api-a`（主机端口 5081）和 `api-b`（主机端口 5082）。

验收标准：分别访问两个端口的 `/api/health`，`machine` 字段不同，并且分别等于 `docker ps` 里两个容器 ID 的前 12 位。

卡住了看文末参考答案。

## 📌 一句话总结

多阶段构建在 SDK 里编译、在运行时里运行，.NET 镜像听 8080，加 `USER $APP_UID` 不用 root。

## 下一章

第 15 章用同样的思路打包 Spring Boot 3.5（Gradle），并用 `.dockerignore` 排除不该进入镜像的文件。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

### 练习 1

思路：只改 Program.cs，csproj 不变，所以 restore 用缓存。`Results.NotFound()` 返回 404。

在 `app.MapGet("/api/products", () => products);` 后面加：

```csharp
// 按编码查询：找不到返回 404
app.MapGet("/api/products/{code}", (string code) =>
{
    var p = products.FirstOrDefault(x => x.Code == code);
    return p is null ? Results.NotFound() : Results.Ok(p);
});
```

```bash
docker build -t price-api:1.3 .
docker rm -f api
docker run -d --name api -p 5080:8080 price-api:1.3
curl http://localhost:5080/api/products/P-002
curl -s -o /dev/null -w '%{http_code}\n' http://localhost:5080/api/products/X-999
docker exec api id
```

```text
{"id":2,"code":"P-002","name":"凸阵探头 C5-1","price":45000.00}
404
uid=1654(app) gid=1654(app) groups=1654(app)
```

（Dockerfile 里要有 14.4 节加的 `USER $APP_UID`。）

### 练习 2

思路：同一个镜像可以创建任意多个容器，只要容器名和主机端口不重复；每个容器的主机名默认是自己的容器 ID。

```bash
docker run -d --name api-a -p 5081:8080 price-api:1.3
docker run -d --name api-b -p 5082:8080 price-api:1.3
curl http://localhost:5081/api/health
curl http://localhost:5082/api/health
docker ps --filter name=api- --format '{{.ID}} {{.Names}}'
```

两次 `machine` 不同，和 `docker ps` 里的 ID 一一对应。做完清理：`docker rm -f api api-a api-b`。
