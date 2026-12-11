# 第 19 章 程序 + 数据库一起启动

## 这一章解决什么问题

到目前为止，后端的产品数据写死在代码里。真实系统的数据在数据库里，于是 Compose 文件里要多一个 SQL Server，问题也跟着来了：

1. 第 12 章看到，SQL Server 容器 `Up` 了，还要十几秒才能登录。第 18 章的 `depends_on` 只等容器“启动”，不等它“能用”，后端一启动就去连，连不上。
2. SQL Server 镜像不像 MySQL 那样有初始化脚本目录，建库建表要自己执行。谁来执行、什么时候执行？
3. 数据库密码要同时写在 SQL Server 和后端的连接串里，两处写两遍，改密码时容易漏改；密码直接写在 compose.yaml 里也不安全。

这一章用**健康检查**解决第 1 个问题，用一个**一次性任务服务**解决第 2 个，用 **.env 文件**解决第 3 个。

## 开始之前

- 第 12 章：SQL Server 容器的启动条件、`sqlcmd -C`、`code/ch12/init.sql` 建库脚本（可以重复执行）。
- 第 14 章：.NET 后端可以用环境变量 `ConnectionStrings__Default` 覆盖连接串。
- 第 18 章：compose.yaml 的写法，`docker compose up -d / ps / logs / down`。
- 本章修改两个目录（仓库里是 `code/ch19/`）：
  - `~/PriceApi`：后端改为从 SQL Server 读数据；
  - `~/price-stack`：compose.yaml 换成本章的版本，另加 `db/init.sql` 和 `.env`。
- 前端继续用第 17 章的 `price-web:2.0` 镜像，不用改。

先把上一章的项目停掉：

```bash
cd ~/price-stack
docker compose down
```

本章有 3 个新概念：**健康检查（healthcheck）**、**depends_on 的启动条件**、**.env 文件与变量替换**。

> 💡 本章输出是实测的。.NET 驱动用 Microsoft.Data.SqlClient 8.0.0。

---

## 19.1 后端改成读 SQL Server

```bash
cd ~/PriceApi
nano PriceApi.csproj
```

```xml
<!-- PriceApi.csproj：.NET 10 Web 项目 + SQL Server 驱动 -->
<Project Sdk="Microsoft.NET.Sdk.Web">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.Data.SqlClient" Version="8.0.0" />
  </ItemGroup>

</Project>
```

```bash
nano Program.cs
```

```csharp
// Program.cs：价格接口，数据从 SQL Server 读取（连接串来自环境变量 ConnectionStrings__Default）
using Microsoft.Data.SqlClient;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// 和 appsettings.json 里的 ConnectionStrings:Default 是同一个配置；容器里用环境变量传进来
var connStr = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("没有配置连接串 ConnectionStrings__Default");

// 健康检查：顺便查一下数据库，返回数据库服务器名
app.MapGet("/api/health", async () =>
{
    await using var conn = new SqlConnection(connStr);
    await conn.OpenAsync();
    await using var cmd = new SqlCommand("SELECT @@SERVERNAME", conn);
    var dbServer = (string?)await cmd.ExecuteScalarAsync();
    return new
    {
        status = "ok",
        machine = Environment.MachineName,
        db = dbServer,
        time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
    };
});

app.MapGet("/api/products", async () =>
{
    var list = new List<Product>();
    await using var conn = new SqlConnection(connStr);
    await conn.OpenAsync();
    await using var cmd = new SqlCommand("SELECT Id, Code, Name, Price FROM dbo.Products ORDER BY Id", conn);
    await using var reader = await cmd.ExecuteReaderAsync();
    while (await reader.ReadAsync())
    {
        list.Add(new Product(reader.GetInt32(0), reader.GetString(1), reader.GetString(2), reader.GetDecimal(3)));
    }
    return list;
});

app.Run();

record Product(int Id, string Code, string Name, decimal Price);
```

就是你熟悉的 ADO.NET：`SqlConnection`、`SqlCommand`、`SqlDataReader`，只是换成了 `Microsoft.Data.SqlClient` 包和异步写法。连接串不写在代码里，从配置读：在 Docker 里通过环境变量 `ConnectionStrings__Default` 传入（第 14 章 14.4 节），两个下划线表示 appsettings.json 里的层级。

Dockerfile 和 `.dockerignore` 不用改（第 14 章已经把 csproj 单独复制、先 restore，现在加了 NuGet 包，这个安排开始真正省时间了）。

## 19.2 健康检查：SQL Server 真的能用了才算好

### 🖼 图解

![没有健康检查只能知道进程在运行；有健康检查才知道数据库能登录查询](images/ch19-health.png)

健康检查（healthcheck）是让 Docker 定期在容器里执行一条命令：命令成功（退出码 0）就是 healthy，连续失败一定次数就是 unhealthy。对 SQL Server 来说，最直接的检查就是“用 sa 登录，执行 `SELECT 1`”。

在 compose.yaml 里写成（完整文件见 19.4 节）：

```yaml
  sqlserver:
    image: mcr.microsoft.com/mssql/server:2022-latest
    ……
    healthcheck:
      # 能用 sa 登录并执行 SELECT 1，才算“健康”
      test: ["CMD-SHELL", "/opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P \"$$MSSQL_SA_PASSWORD\" -Q 'SELECT 1' -b -o /dev/null"]
      interval: 5s
      timeout: 5s
      retries: 20
      start_period: 10s
```

| 项 | 意思 |
|---|---|
| `test: ["CMD-SHELL", "命令"]` | 在容器里用 shell 执行这条命令。`CMD-SHELL` 表示交给 sh 执行，才能用 `$变量` |
| `sqlcmd ... -Q 'SELECT 1' -b -o /dev/null` | 第 12 章的 sqlcmd。`-b` 让 SQL 出错时 sqlcmd 返回非 0 退出码；`-o /dev/null` 不要输出 |
| `$$MSSQL_SA_PASSWORD` | 两个 `$`：告诉 Compose 这不是 Compose 要替换的变量，原样留一个 `$` 给容器里的 sh，由 sh 取容器里的环境变量 |
| `interval: 5s` | 每 5 秒检查一次 |
| `timeout: 5s` | 一次检查超过 5 秒算失败 |
| `retries: 20` | 连续失败 20 次才判定为 unhealthy（20 × 5 秒 ≈ 100 秒，给 SQL Server 足够的启动时间） |
| `start_period: 10s` | 启动后前 10 秒内的失败不计数 |

启动后的状态（19.4 节实测）：

```text
NAME                      ……   STATUS
price-stack-sqlserver-1   ……   Up 12 seconds (healthy)
```

STATUS 后面多了 `(healthy)`。检查记录可以用 inspect 看：

```bash
docker inspect price-stack-sqlserver-1 --format '{{.State.Health.Status}} 失败次数={{.State.Health.FailingStreak}}'
docker inspect price-stack-sqlserver-1 --format '{{range .State.Health.Log}}{{.ExitCode}} {{end}}'
```

```text
healthy 失败次数=0
1 0
```

最近两次检查的退出码是 `1 0`：第一次 SQL Server 还没准备好（失败），5 秒后第二次成功，变成 healthy。

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | 健康检查是 Docker 定期在容器里执行的一条检查命令，用来判断容器里的程序是不是真的能提供服务，结果显示为 healthy / unhealthy |
| 业务场景 | SQL Server 容器启动后要十几秒才能登录，有了健康检查，Compose 能等它 healthy 再启动依赖它的服务 |
| 反例：什么时候不该用 | 检查命令不要太“重”：比如每 5 秒跑一次大表统计查询，健康检查本身就成了负担。检查“能连上、能执行最简单的语句”就够了 |

## 19.3 一次性任务：建库脚本谁来执行

把第 12 章的 `init.sql` 复制到 `~/price-stack/db/init.sql`（内容不变，只是第一行注释改了路径）。它用 `IF ... IS NULL` 判断，可以重复执行。

在 Compose 里加一个服务 `db-init`：用 SQL Server 镜像（因为里面有 sqlcmd），但不启动数据库，而是把主程序换成 sqlcmd，执行脚本，执行完容器就退出：

```yaml
  # 一次性任务：执行建库脚本，执行完就退出
  db-init:
    image: mcr.microsoft.com/mssql/server:2022-latest
    entrypoint: ["/opt/mssql-tools18/bin/sqlcmd", "-C", "-S", "sqlserver", "-U", "sa", "-P", "${SA_PASSWORD}", "-b", "-i", "/db/init.sql"]
    volumes:
      - ./db:/db:ro
    depends_on:
      sqlserver:
        condition: service_healthy
```

| 项 | 意思 |
|---|---|
| `entrypoint:` | 替换镜像原来的启动命令（等于 `docker run --entrypoint`，第 14 章用过） |
| `-S sqlserver` | 连接服务名为 sqlserver 的那个容器 |
| `-i /db/init.sql` | 执行脚本文件 |
| `volumes: - ./db:/db:ro` | 把 compose.yaml 旁边的 `db` 目录只读挂进去（第 8 章的目录挂载，相对路径相对于 compose.yaml） |
| `depends_on: sqlserver: condition: service_healthy` | **等 sqlserver 变成 healthy 再启动** |

### 🖼 图解

![sqlserver 健康后启动 db-init，db-init 成功退出后启动 price-api，最后启动 web](images/ch19-order.png)

depends_on 的三种条件：

| condition | 等到什么时候 | 本章用在 |
|---|---|---|
| `service_started`（不写时的默认值） | 对方容器启动了 | web 等 price-api |
| `service_healthy` | 对方的健康检查变成 healthy | db-init 等 sqlserver |
| `service_completed_successfully` | 对方运行结束，并且退出码是 0 | price-api 等 db-init |

第 18 章 `docker compose config` 输出里看到的 `condition: service_started` 就是第一种。

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | 一次性任务服务是一个“执行完就退出”的容器，配合 `service_completed_successfully`，让其他服务等它成功完成后再启动 |
| 业务场景 | 每次部署都先执行一遍建库和补字段的脚本（脚本写成可以重复执行），成功了后端才启动，失败了后端根本不会起来，不会出现“程序跑起来了但表不存在” |
| 反例：什么时候不该用 | 脚本不能重复执行（比如直接 `INSERT` 示例数据、没有 IF 判断）时不要这样用：每次 `up` 都会执行一遍，数据会重复插入。正式的数据库版本管理，用 EF Core 迁移、Flyway 这类工具更合适 |

## 19.4 完整的 compose.yaml 和 .env

### .env：密码只写一处

在 `~/price-stack` 下新建 `.env`（注意文件名以点开头）：

```bash
cd ~/price-stack
nano .env
```

```text
# .env：Compose 自动读取这个文件，compose.yaml 里的 ${变量名} 会被替换成这里的值
SA_PASSWORD=Sa#Price2026
TZ=Asia/Shanghai
```

```bash
chmod 600 .env
```

### compose.yaml

```bash
nano compose.yaml
```

```yaml
# compose.yaml：价格系统 = SQL Server + 建库任务 + .NET 后端 + nginx 前端
services:
  sqlserver:
    image: mcr.microsoft.com/mssql/server:2022-latest
    hostname: sqlserver
    environment:
      ACCEPT_EULA: "Y"
      MSSQL_SA_PASSWORD: ${SA_PASSWORD}
      TZ: ${TZ}
    volumes:
      - mssql-data:/var/opt/mssql
    healthcheck:
      # 能用 sa 登录并执行 SELECT 1，才算“健康”
      test: ["CMD-SHELL", "/opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P \"$$MSSQL_SA_PASSWORD\" -Q 'SELECT 1' -b -o /dev/null"]
      interval: 5s
      timeout: 5s
      retries: 20
      start_period: 10s

  # 一次性任务：执行建库脚本，执行完就退出
  db-init:
    image: mcr.microsoft.com/mssql/server:2022-latest
    entrypoint: ["/opt/mssql-tools18/bin/sqlcmd", "-C", "-S", "sqlserver", "-U", "sa", "-P", "${SA_PASSWORD}", "-b", "-i", "/db/init.sql"]
    volumes:
      - ./db:/db:ro
    depends_on:
      sqlserver:
        condition: service_healthy

  price-api:
    build: ../PriceApi
    image: price-api:2.0
    environment:
      TZ: ${TZ}
      ConnectionStrings__Default: "Server=sqlserver,1433;Database=PriceDemo;User Id=sa;Password=${SA_PASSWORD};TrustServerCertificate=True;"
    depends_on:
      db-init:
        condition: service_completed_successfully

  web:
    image: price-web:2.0
    ports:
      - "8080:80"
    depends_on:
      - price-api

volumes:
  mssql-data:
```

新出现的写法：

| 写法 | 意思 |
|---|---|
| `${SA_PASSWORD}` | Compose 在读文件时，把它替换成 `.env` 里 `SA_PASSWORD` 的值。一个变量在三个地方用，只在 .env 里写一次 |
| `ACCEPT_EULA: "Y"` | `Y` 加引号：YAML 会把不加引号的 `Y`、`yes`、`on` 当成布尔值 true |
| 最下面的 `volumes: mssql-data:` | 声明这个项目要用的数据卷。Compose 会建一个叫 `项目名_mssql-data` 的卷 |
| `hostname: sqlserver` | SQL Server 的 `@@SERVERNAME`（第 12 章 `--hostname`） |
| sqlserver 没有 `ports:` | 只给同一网络里的服务用，不对外开放 1433（第 10 章）。要用 SSMS 连，就加 `ports: - "1433:1433"` |

确认变量替换对了：

```bash
docker compose config | grep -E 'MSSQL_SA_PASSWORD|ConnectionStrings|TZ'
```

```text
      ConnectionStrings__Default: Server=sqlserver,1433;Database=PriceDemo;User Id=sa;Password=Sa#Price2026;TrustServerCertificate=True;
      TZ: Asia/Shanghai
      MSSQL_SA_PASSWORD: Sa#Price2026
      TZ: Asia/Shanghai
        - /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "$$MSSQL_SA_PASSWORD" -Q 'SELECT 1' -b -o /dev/null
```

`${...}` 都换成了 .env 里的值；健康检查里的 `$$MSSQL_SA_PASSWORD` 原样保留，留给容器里的 shell。

![Compose 读取 .env，替换 compose.yaml 里的 ${SA_PASSWORD}，三个服务都拿到同一个密码；$$ 留给容器里的 shell](images/ch19-password.png)

### 💻 动手：启动

```bash
time docker compose up -d
```

```text
 Image price-api:2.0 Building
 Image price-api:2.0 Built
 Network price-stack_default Creating
 Volume price-stack_mssql-data Creating
 Volume price-stack_mssql-data Created
 Network price-stack_default Created
 Container price-stack-sqlserver-1 Creating
 Container price-stack-sqlserver-1 Created
 Container price-stack-db-init-1 Creating
 Container price-stack-db-init-1 Created
 Container price-stack-price-api-1 Creating
 Container price-stack-price-api-1 Created
 Container price-stack-web-1 Creating
 Container price-stack-web-1 Created
 Container price-stack-sqlserver-1 Starting
 Container price-stack-sqlserver-1 Started
 Container price-stack-sqlserver-1 Waiting
 Container price-stack-sqlserver-1 Healthy
 Container price-stack-db-init-1 Starting
 Container price-stack-db-init-1 Started
 Container price-stack-db-init-1 Waiting
 Container price-stack-db-init-1 Exited
 Container price-stack-price-api-1 Starting
 Container price-stack-price-api-1 Started
 Container price-stack-web-1 Starting
 Container price-stack-web-1 Started

real	0m20.932s
```

（省略了构建过程和第 18 章说过的 `pull access denied` 两行。）

### 🔍 看结果

| 输出 | 说明 |
|---|---|
| `Volume price-stack_mssql-data Created` | 数据卷自动建好了 |
| `sqlserver-1 Waiting` → `Healthy` | Compose 在等健康检查通过 |
| `db-init-1 Started` → `Waiting` → `Exited` | 建库任务执行完退出 |
| 之后 price-api 才 `Starting` | service_completed_successfully 生效 |

```bash
docker compose ps -a
```

```text
NAME                      IMAGE                                        COMMAND                  SERVICE     CREATED          STATUS                    PORTS
price-stack-db-init-1     mcr.microsoft.com/mssql/server:2022-latest   "/opt/mssql-tools18/…"   db-init     13 seconds ago   Exited (0) 1 second ago
price-stack-price-api-1   price-api:2.0                                "dotnet PriceApi.dll"    price-api   13 seconds ago   Up 1 second               8080/tcp
price-stack-sqlserver-1   mcr.microsoft.com/mssql/server:2022-latest   "/opt/mssql/bin/laun…"   sqlserver   13 seconds ago   Up 12 seconds (healthy)   1433/tcp
price-stack-web-1         price-web:2.0                                "/docker-entrypoint.…"   web         13 seconds ago   Up Less than a second     0.0.0.0:8080->80/tcp, [::]:8080->80/tcp
```

`db-init` 是 `Exited (0)`，这是它的正常状态。`docker compose ps` 不加 `-a` 时看不到它。

```bash
docker compose logs db-init
```

```text
db-init-1  | Changed database context to 'PriceDemo'.
db-init-1  |
db-init-1  | (3 rows affected)
```

等两三秒，访问接口：

```bash
curl http://localhost:8080/api/health
curl http://localhost:8080/api/products
```

```text
{"status":"ok","machine":"5a7abaac7c92","db":"sqlserver","time":"2026-12-11 18:05:39"}
[{"id":1,"code":"P-001","name":"彩超主机 X5","price":680000.00},{"id":2,"code":"P-002","name":"凸阵探头 C5-1","price":45000.00},{"id":3,"code":"P-003","name":"耦合剂 250ml","price":18.50}]
```

`"db":"sqlserver"` 说明后端真的连上了数据库。浏览器打开 `http://localhost:8080/`，页面和第 17 章一样，但数据现在来自 SQL Server。

在数据库里加一条，页面上马上能看到：

```bash
docker compose exec sqlserver /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P 'Sa#Price2026' -d PriceDemo \
  -Q "INSERT INTO dbo.Products (Code, Name, Price) VALUES (N'P-004', N'线阵探头 L12-3', 52000)"
curl -s http://localhost:8080/api/products | grep -o 'P-004[^}]*'
```

```text
(1 rows affected)
P-004","name":"线阵探头 L12-3","price":52000.00
```

### 再 up 一次，以及 down 和 down -v

```bash
docker compose up -d
```

```text
 Container price-stack-price-api-1 Running
 Container price-stack-web-1 Running
 Container price-stack-sqlserver-1 Running
 Container price-stack-sqlserver-1 Waiting
 Container price-stack-sqlserver-1 Healthy
 Container price-stack-db-init-1 Starting
 Container price-stack-db-init-1 Started
 Container price-stack-db-init-1 Waiting
 Container price-stack-db-init-1 Exited
```

其他服务都是 Running，**db-init 每次 up 都会再执行一遍**（它已经退出了，up 会让它重新运行）。脚本能重复执行，所以没有问题：库和表已经存在，什么都不做。

```bash
docker compose down
docker volume ls
```

```text
……（删除容器和网络）
DRIVER    VOLUME NAME
local     price-stack_mssql-data
```

`down` 保留数据卷，再 `up -d`，P-004 还在。

```bash
docker compose down -v
docker volume ls
```

```text
……
 Volume price-stack_mssql-data Removing
 Network price-stack_default Removing
 Volume price-stack_mssql-data Removed
 Network price-stack_default Removed
DRIVER    VOLUME NAME
```

**`down -v` 会把数据卷一起删掉，数据库里的数据全部丢失**。学习时用它“从头再来”很方便，正式环境上千万别顺手加 `-v`。

![down 只删容器和网络，down -v 还删数据卷](images/ch19-down-v.png)

### 三件套（.env）

| 项 | 内容 |
|---|---|
| 白话定义 | `.env` 是放在 compose.yaml 旁边的变量文件，Compose 读取时把 `${变量名}` 替换成里面的值 |
| 业务场景 | 测试服务器和正式服务器用同一份 compose.yaml，各自的 .env 里写不同的密码；compose.yaml 可以放进 Git，.env 不放 |
| 反例：什么时候不该用 | .env 不是保险箱：有服务器权限的人都能读它，`docker compose config` 和 `docker inspect` 也会显示替换后的密码。安全要求高的场景要用专门的密钥管理方式（Compose 的 secrets 等，本教程不展开） |

## 19.5 改坏几处试试

**改法 1：没有 .env 文件。** 把 `.env` 改个名字：

```bash
docker compose config
```

```text
level=warning msg="The \"SA_PASSWORD\" variable is not set. Defaulting to a blank string."
level=warning msg="The \"TZ\" variable is not set. Defaulting to a blank string."
……
```

只是警告，变量都变成了空字符串。SQL Server 会因为密码为空而启动失败。看到 `variable is not set`，先检查 .env 在不在、是不是和 compose.yaml 在同一个目录。

**改法 2：初始化过以后改了 .env 里的密码。** 数据卷里已经有数据时，把 `SA_PASSWORD` 改成 `Changed#2027` 再 up：

```text
 Container price-stack-web-1 not started: condition "service_healthy" of service "sqlserver" not met
 Container price-stack-db-init-1 not started: condition "service_healthy" of service "sqlserver" not met
dependency failed to start: container price-stack-sqlserver-1 is unhealthy

real	1m47.168s
```

等了将近两分钟，sqlserver 变成 unhealthy，其他服务都没启动：

```text
db-init Created
price-api Created
sqlserver Up About a minute (unhealthy)
web Created
```

原因和第 11 章的 MySQL 一样：**sa 的真实密码在第一次初始化时就定下来了，存在数据卷里**，之后改 `MSSQL_SA_PASSWORD` 不会改掉它。健康检查用新密码登录，一直失败。要改密码，先用旧密码连上去执行 `ALTER LOGIN sa WITH PASSWORD = '新密码'`，再改 .env。

![sa 密码在第一次初始化时写进数据卷，之后改 .env 不会改掉它，健康检查一直失败](images/ch19-change-pw.png)

**改法 3：建库脚本有语法错误。** 在 init.sql 里多写一个括号：

```text
 Container price-stack-web-1 not started: condition "service_completed_successfully" of service "db-init" not met
 Container price-stack-price-api-1 not started: condition "service_completed_successfully" of service "db-init" not met
service "db-init" didn't complete successfully: exit 1
```

```bash
docker compose logs db-init | tail -3
```

```text
db-init-1  | Changed database context to 'PriceDemo'.
db-init-1  | Msg 102, Level 15, State 1, Server sqlserver, Line 3
db-init-1  | Incorrect syntax near '('.
```

脚本失败（退出码 1），后端和 nginx 都没有启动。这正是我们要的：宁可不启动，也不要带着不完整的数据库跑起来。`-b` 参数保证了 SQL 出错时 sqlcmd 返回非 0；去掉 `-b`，sqlcmd 遇到 SQL 错误也返回 0，Compose 会以为成功了。

---

## 🧱 类比

| 东西 | 日常生活里的类比 |
|---|---|
| 健康检查 | 开门营业前，店长每隔 5 秒问一句“收银机能用了吗？”，听到“能用了”才挂“营业中” |
| `service_healthy` | 等收银机真正能用了，才让第一批顾客进门 |
| db-init | 开业前的盘点员，盘点完就下班，不会一直在店里 |
| `service_completed_successfully` | 盘点结果没问题才开门，盘点出错就今天不开 |
| .env | 一张写着保险柜密码的纸条，放在门店的抽屉里，总部发来的操作手册（compose.yaml）里只写“用抽屉里的密码” |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 后端启动时报连不上数据库，过一会儿重启就好了 | depends_on 只等容器启动，没等 SQL Server 能登录 | 给 sqlserver 加 healthcheck，依赖它的服务用 `condition: service_healthy` |
| `dependency failed to start: container ...-sqlserver-1 is unhealthy` | 健康检查一直失败：密码不对（常见：初始化后改了 .env 里的密码）、检查命令写错 | `docker inspect 容器 --format '{{json .State.Health}}'` 看每次检查的输出；密码问题用旧密码登录 `ALTER LOGIN` |
| `The "SA_PASSWORD" variable is not set` | `.env` 不存在、文件名不对，或不在 compose.yaml 所在目录 | 文件名就是 `.env`，和 compose.yaml 放在一起 |
| 健康检查里的密码变量没生效 | 写成了 `$MSSQL_SA_PASSWORD`（一个 $），被 Compose 当成自己的变量替换成了空 | 健康检查里取容器内的变量要写 `$$` |
| `service "db-init" didn't complete successfully: exit 1` | 初始化脚本执行出错 | `docker compose logs db-init` 看 SQL 报错，改好再 up |
| 脚本里的 SQL 有错，db-init 却显示 `Exited (0)`，表没建出来 | sqlcmd 没加 `-b` | 加 `-b` |
| 每次 up，示例数据都多插一遍 | 初始化脚本不能重复执行 | 用 `IF NOT EXISTS` / `IF OBJECT_ID(...) IS NULL` 判断 |
| `docker compose down -v` 以后数据全没了 | `-v` 删除了数据卷 | 正式环境只用 `down`；删之前先备份（第 23 章） |
| `ACCEPT_EULA` 设了 `Y`，SQL Server 还是说没同意许可 | YAML 把不带引号的 `Y` 当成了 true | 写成 `"Y"` |

## 🎯 动手练习

**练习 1：给后端换一个低权限登录名**

第 12 章练习 1 建过 `price_app` 登录名。在 init.sql 末尾加上“如果 price_app 不存在就创建它，并给 PriceDemo 读写权限”的语句（要能重复执行），把密码放进 .env 的 `APP_PASSWORD`，后端连接串改用 price_app。

验收标准：

- `docker compose down -v && docker compose up -d` 后，`curl http://localhost:8080/api/products` 正常返回；
- `docker compose config | grep ConnectionStrings` 里的 User Id 是 `price_app`；
- 再执行一次 `docker compose up -d`，db-init 仍然 `Exited (0)`（脚本能重复执行）。

**练习 2：给后端也加健康检查**

让 web 等到 price-api 真正能用了再启动：给 price-api 加 healthcheck，检查 `http://localhost:8080/api/health` 返回成功；web 的 depends_on 改成 `condition: service_healthy`。

验收标准：

- `docker compose ps` 里 price-api 的 STATUS 带 `(healthy)`；
- up 的输出里能看到 `price-api-1 Healthy` 之后 web 才 `Starting`。

提示：aspnet 镜像里没有 curl 和 wget。可以用 bash 自带的 `/dev/tcp` 写法检查端口：`bash -c 'exec 3<>/dev/tcp/localhost/8080'`，端口能连上就返回 0。

卡住了看文末参考答案。

## 📌 一句话总结

健康检查等数据库能用，一次性任务建库，`.env` 放密码，`down -v` 会删数据。

## 下一章

第 20 章不引入新东西，把前面学的组合起来：从空目录开始，一次性搭好 nginx + 后端 + SQL Server 的完整价格系统，并在另一台服务器上重现。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

### 练习 1

思路：登录名在服务器级（master），用户在库级；都用 IF 判断是否存在，脚本就能重复执行。密码通过 sqlcmd 的 `-v` 变量传进脚本，脚本里写 `$(APP_PASSWORD)`。

init.sql 末尾加：

```sql
-- 给程序用的低权限登录名（可以重复执行）
IF NOT EXISTS (SELECT 1 FROM sys.server_principals WHERE name = N'price_app')
    CREATE LOGIN price_app WITH PASSWORD = '$(APP_PASSWORD)';
GO
USE PriceDemo;
GO
IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'price_app')
BEGIN
    CREATE USER price_app FOR LOGIN price_app;
    ALTER ROLE db_datareader ADD MEMBER price_app;
    ALTER ROLE db_datawriter ADD MEMBER price_app;
END
GO
```

.env 加一行：

```text
APP_PASSWORD=App#Price2026
```

compose.yaml 里 db-init 的 entrypoint 末尾加上 `-v APP_PASSWORD=${APP_PASSWORD}`，price-api 的连接串改用 price_app：

```yaml
    entrypoint: ["/opt/mssql-tools18/bin/sqlcmd", "-C", "-S", "sqlserver", "-U", "sa", "-P", "${SA_PASSWORD}", "-b", "-v", "APP_PASSWORD=${APP_PASSWORD}", "-i", "/db/init.sql"]
……
      ConnectionStrings__Default: "Server=sqlserver,1433;Database=PriceDemo;User Id=price_app;Password=${APP_PASSWORD};TrustServerCertificate=True;"
```

```bash
docker compose down -v
docker compose up -d
sleep 3
curl http://localhost:8080/api/products
docker compose config | grep ConnectionStrings
docker compose up -d
docker compose ps -a --format '{{.Service}} {{.Status}}'
```

### 练习 2

思路：容器里没有 curl，用 bash 的 `/dev/tcp` 检查 8080 端口能否连上；能连上说明 ASP.NET Core 已经在监听。

price-api 加：

```yaml
    healthcheck:
      test: ["CMD", "bash", "-c", "exec 3<>/dev/tcp/localhost/8080"]
      interval: 3s
      timeout: 3s
      retries: 10
```

web 改成：

```yaml
    depends_on:
      price-api:
        condition: service_healthy
```

```bash
docker compose up -d
docker compose ps --format 'table {{.Service}}\t{{.Status}}'
```

up 的输出里会有 `Container price-stack-price-api-1 Healthy`，之后才是 web 的 `Starting`；ps 里 price-api 的 STATUS 是 `Up ... (healthy)`。

这个检查只证明“端口在监听”。想检查“接口能正常访问数据库”，可以在 Dockerfile 的最终阶段 `RUN apt-get update && apt-get install -y curl`，然后用 `curl -f http://localhost:8080/api/health` 检查，代价是镜像变大一些。
