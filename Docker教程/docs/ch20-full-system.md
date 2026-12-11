# 第 20 章 综合实战：nginx + 后端 + SQL Server 一次启动

## 这一章解决什么问题

第 13 到 19 章的东西是分散在好几个目录里一点点加出来的：`~/PriceApi`、`~/price-web`、`~/price-stack`，镜像名、端口、连接串在不同章节里改过好几次。真要交付一套系统给医院信息科，或者部署到一台新服务器上，需要的是一个**完整、自包含**的目录：拿到它、改一下密码、一条命令就能跑起来。

这一章**不引入任何新概念**，把前面学过的组合起来，从一个空目录搭出完整的“超声产品价格查询系统”：React 前端（带查询框）、.NET 后端（按关键字查询数据库）、SQL Server、建库任务。然后模拟搬到另一台服务器上重新部署。

## 开始之前

本章用到的知识和出处：

| 用到的 | 出自 |
|---|---|
| 多阶段 Dockerfile、`USER $APP_UID`、`.dockerignore` | 第 14、15 章 |
| React 构建 + nginx + `try_files` | 第 16 章 |
| nginx 反向代理 `/api/` | 第 17 章 |
| Compose：服务名、`up -d --build`、`down` | 第 18 章 |
| 健康检查、`depends_on` 条件、一次性任务、`.env` | 第 19 章 |
| 只给本机开放端口 `127.0.0.1:` | 第 6 章 |
| SQL Server 容器、`sqlcmd -C` | 第 12 章 |

先停掉第 19 章的项目：

```bash
cd ~/price-stack
docker compose down
```

本章的完整代码在仓库的 `code/ch20/price-system/`。

> 💡 本章输出是实测的。

---

## 20.1 目录结构

### 🖼 图解

![价格查询系统的四个服务：web、api、sqlserver、db-init，以及浏览器和 SSMS 的访问方式](images/ch20-arch.png)

```text
~/price-system/
├── compose.yaml        四个服务怎么组合
├── .env.example        配置模板（放进 Git）
├── .env                真实配置（不放进 Git）
├── .gitignore          写着 .env
├── db/
│   └── init.sql        建库建表、示例数据
├── api/                .NET 后端（第 19 章的 PriceApi，Program.cs 加了查询）
│   ├── PriceApi.csproj
│   ├── Program.cs
│   ├── Dockerfile
│   └── .dockerignore
└── web/                React 前端（第 17 章的 price-web，App.tsx 加了查询框）
    ├── nginx/default.conf
    ├── src/App.tsx、src/index.css、src/main.tsx
    ├── index.html、package.json、package-lock.json、tsconfig*.json、vite.config.ts、public/
    ├── Dockerfile
    └── .dockerignore
```

先把已有的文件复制过来，再逐个修改：

```bash
mkdir -p ~/price-system/db
cd ~/price-system
cp -r ~/PriceApi api
cp -r ~/price-web web
rm -rf web/node_modules web/dist
cp ~/price-stack/db/init.sql db/
```

`~/PriceApi` 是第 19 章改成读 SQL Server 的版本，`~/price-web` 是第 17 章从 `/api/products` 读数据的版本。`web` 里的 `node_modules` 不需要（构建在容器里进行），删掉。

## 20.2 数据库：db/init.sql

在第 19 章的基础上多两条示例数据，方便演示查询：

```sql
-- db/init.sql：建库、建表、插入示例数据（可重复执行）
IF DB_ID(N'PriceDemo') IS NULL
    CREATE DATABASE PriceDemo COLLATE Chinese_PRC_CI_AS;
GO
USE PriceDemo;
GO
IF OBJECT_ID(N'dbo.Products') IS NULL
BEGIN
    CREATE TABLE dbo.Products (
        Id    INT IDENTITY(1,1) PRIMARY KEY,
        Code  NVARCHAR(20)  NOT NULL UNIQUE,
        Name  NVARCHAR(100) NOT NULL,
        Price DECIMAL(10,2) NOT NULL
    );
    INSERT INTO dbo.Products (Code, Name, Price) VALUES
        (N'P-001', N'彩超主机 X5',   680000.00),
        (N'P-002', N'凸阵探头 C5-1',  45000.00),
        (N'P-003', N'耦合剂 250ml',      18.50),
        (N'P-004', N'线阵探头 L12-3',  52000.00),
        (N'P-005', N'相控阵探头 S5-1', 61000.00);
END
GO
```

## 20.3 后端：api/Program.cs

在第 19 章的基础上，`/api/products` 加一个可选参数 `keyword`：

```csharp
// api/Program.cs：价格接口，数据从 SQL Server 读取，支持按关键字查询
using Microsoft.Data.SqlClient;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var connStr = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("没有配置连接串 ConnectionStrings__Default");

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

// GET /api/products?keyword=探头 ：按编码或名称模糊查询；不带 keyword 返回全部
app.MapGet("/api/products", async (string? keyword) =>
{
    var list = new List<Product>();
    await using var conn = new SqlConnection(connStr);
    await conn.OpenAsync();
    await using var cmd = new SqlCommand(
        "SELECT Id, Code, Name, Price FROM dbo.Products " +
        "WHERE @kw IS NULL OR Code LIKE N'%' + @kw + N'%' OR Name LIKE N'%' + @kw + N'%' " +
        "ORDER BY Id", conn);
    // 参数化查询：关键字作为参数传入，不拼接进 SQL 字符串
    cmd.Parameters.AddWithValue("@kw", string.IsNullOrWhiteSpace(keyword) ? DBNull.Value : keyword.Trim());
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

| 要点 | 说明 |
|---|---|
| `(string? keyword)` | Minimal API 自动把查询字符串 `?keyword=...` 绑定到这个参数，不带就是 null |
| `@kw IS NULL OR ...` | 一条 SQL 同时处理“查全部”和“按关键字查” |
| `cmd.Parameters.AddWithValue("@kw", ...)` | **参数化查询**，和你在 WebForm 里用 `SqlParameter` 防注入是同一回事。20.6 节会验证 |

`PriceApi.csproj`、`Dockerfile`、`.dockerignore` 不变。Dockerfile 回顾：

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

# 用镜像里预先建好的普通用户 app（编号存在 APP_UID 变量里）运行，不用 root
USER $APP_UID
ENTRYPOINT ["dotnet", "PriceApi.dll"]
```

## 20.4 前端：web/src/App.tsx 和 nginx 配置

页面加一个查询框，提交时按关键字查询：

```tsx
// web/src/App.tsx：价格查询页，输入关键字查询（数据来自 /api/products）
import { useEffect, useState } from 'react'

type Product = {
  id: number
  code: string
  name: string
  price: number
}

type Health = {
  machine: string
  db: string
}

type LoadState =
  | { kind: 'loading' }
  | { kind: 'ok'; items: Product[] }
  | { kind: 'error'; message: string }

async function getJson<T>(url: string): Promise<T> {
  const res = await fetch(url)
  if (!res.ok) throw new Error(`接口返回 ${res.status}`)
  return (await res.json()) as T
}

export default function App() {
  const [keyword, setKeyword] = useState('')
  const [query, setQuery] = useState('')
  const [state, setState] = useState<LoadState>({ kind: 'loading' })
  const [health, setHealth] = useState<Health | null>(null)

  // query 变化时重新查询（第一次打开页面时 query 是空字符串，查全部）
  useEffect(() => {
    const url = query ? `/api/products?keyword=${encodeURIComponent(query)}` : '/api/products'
    getJson<Product[]>(url)
      .then((items) => setState({ kind: 'ok', items }))
      .catch((e: unknown) => setState({ kind: 'error', message: e instanceof Error ? e.message : String(e) }))
  }, [query])

  useEffect(() => {
    getJson<Health>('/api/health')
      .then(setHealth)
      .catch(() => setHealth(null))
  }, [])

  return (
    <main>
      <h1>超声产品价格查询</h1>
      <form
        onSubmit={(e) => {
          e.preventDefault()
          setState({ kind: 'loading' })
          setQuery(keyword.trim())
        }}
      >
        <input value={keyword} onChange={(e) => setKeyword(e.target.value)} placeholder="编码或名称，如：探头" />
        <button type="submit">查询</button>
      </form>

      {state.kind === 'loading' && <p>加载中……</p>}
      {state.kind === 'error' && <p className="error">读取失败：{state.message}</p>}
      {state.kind === 'ok' && state.items.length === 0 && <p>没有找到“{query}”相关的产品。</p>}
      {state.kind === 'ok' && state.items.length > 0 && (
        <table>
          <thead>
            <tr>
              <th>编码</th>
              <th>名称</th>
              <th>单价（元）</th>
            </tr>
          </thead>
          <tbody>
            {state.items.map((p) => (
              <tr key={p.id}>
                <td>{p.code}</td>
                <td>{p.name}</td>
                <td className="num">{p.price.toLocaleString('zh-CN', { minimumFractionDigits: 2 })}</td>
              </tr>
            ))}
          </tbody>
        </table>
      )}

      {health && <p className="ver">后端 {health.machine} · 数据库 {health.db}</p>}
    </main>
  )
}
```

| 要点 | 说明 |
|---|---|
| `keyword` 和 `query` 两个状态 | `keyword` 跟着输入框变；点“查询”时才把它复制给 `query`，`useEffect` 只在 `query` 变化时请求接口，不会每敲一个字就查一次 |
| `encodeURIComponent(query)` | 中文和特殊字符放进网址前要编码 |
| `getJson<T>` | 一个小函数统一处理“请求 → 检查状态码 → 解析 JSON”，返回值的类型由调用时的 `<Product[]>`、`<Health>` 决定 |
| 地址只写 `/api/...` | 和第 17 章一样，由 nginx 转发，没有跨域 |

`src/index.css` 末尾加三行样式：

```css
.ver { color: #888; margin-top: 24px; }
input { padding: 6px 10px; width: 240px; margin-right: 8px; }
button { padding: 6px 16px; }
```

nginx 配置只改了一处：**后端的服务名现在叫 `api`**，proxy_pass 跟着改：

```nginx
# web/nginx/default.conf：发布前端 + 把 /api/ 转给后端服务 api
server {
    listen 80;
    server_name _;

    root /usr/share/nginx/html;
    index index.html;

    # 以 /api/ 开头的请求：转给同一网络里名叫 api 的服务的 8080 端口
    location /api/ {
        proxy_pass http://api:8080;

        # 把浏览器原来的信息告诉后端（否则后端看到的访问者都是 nginx）
        proxy_set_header Host $host;
        proxy_set_header X-Real-IP $remote_addr;
        proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
        proxy_set_header X-Forwarded-Proto $scheme;
    }

    # 其他请求：前端页面
    location / {
        try_files $uri $uri/ /index.html;
    }
}
```

`web/Dockerfile` 和 `web/.dockerignore` 和第 16 章相同，不用改。

## 20.5 compose.yaml 和 .env

```yaml
# compose.yaml：价格查询系统（nginx 前端 + .NET 后端 + SQL Server）
# 用法：cp .env.example .env（改密码） → docker compose up -d --build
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
    ports:
      - "127.0.0.1:1433:1433"     # 只给本机（或 ssh 隧道）用的 SSMS 连接，不对局域网开放
    healthcheck:
      test: ["CMD-SHELL", "/opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P \"$$MSSQL_SA_PASSWORD\" -Q 'SELECT 1' -b -o /dev/null"]
      interval: 5s
      timeout: 5s
      retries: 20
      start_period: 10s

  db-init:
    image: mcr.microsoft.com/mssql/server:2022-latest
    entrypoint: ["/opt/mssql-tools18/bin/sqlcmd", "-C", "-S", "sqlserver", "-U", "sa", "-P", "${SA_PASSWORD}", "-b", "-i", "/db/init.sql"]
    volumes:
      - ./db:/db:ro
    depends_on:
      sqlserver:
        condition: service_healthy

  api:
    build: ./api
    image: price-system-api:1.0
    environment:
      TZ: ${TZ}
      ConnectionStrings__Default: "Server=sqlserver,1433;Database=PriceDemo;User Id=sa;Password=${SA_PASSWORD};TrustServerCertificate=True;"
    depends_on:
      db-init:
        condition: service_completed_successfully
    healthcheck:
      test: ["CMD", "bash", "-c", "exec 3<>/dev/tcp/localhost/8080"]
      interval: 3s
      timeout: 3s
      retries: 10

  web:
    build: ./web
    image: price-system-web:1.0
    ports:
      - "${WEB_PORT}:80"
    depends_on:
      api:
        condition: service_healthy

volumes:
  mssql-data:
```

和第 19 章相比的变化：

| 变化 | 原因 |
|---|---|
| 服务名改成 `api`、`web`，镜像名 `price-system-api:1.0`、`price-system-web:1.0` | 这是一个独立的系统，名字自成一套，不和前面章节的镜像混在一起 |
| web 也用 `build: ./web` | 前端和后端都从这个目录里的源代码构建，目录就是完整的系统 |
| sqlserver 加了 `ports: "127.0.0.1:1433:1433"` | 方便在服务器上（或通过 ssh 隧道从 Windows）用 SSMS 查看数据，又不对局域网开放 |
| api 加了健康检查，web 等 api `service_healthy` | 第 19 章练习 2 |
| web 的主机端口用 `${WEB_PORT}` | 不同服务器上端口可能不同，写进 .env |

配置模板 `.env.example`（放进 Git、交给别人）：

```text
# .env.example：部署时复制成 .env，改成真实的值（.env 不要放进 Git）
SA_PASSWORD=请改成强密码
TZ=Asia/Shanghai
WEB_PORT=8080
```

本机的 `.env`（从模板复制后改成真实值）：

```bash
cp .env.example .env
nano .env
chmod 600 .env
```

```text
# .env：本机的真实配置（不要放进 Git）
SA_PASSWORD=Sa#Price2026
TZ=Asia/Shanghai
WEB_PORT=8080
```

`.gitignore` 只有一行 `.env`，保证真实密码不会被提交到 Git。

![.env.example 放进 Git 作为模板，复制成 .env 填真实密码，.gitignore 挡住 .env](images/ch20-env-git.png)

## 20.6 启动和验证

### 💻 动手

```bash
cd ~/price-system
time docker compose up -d --build
```

关键输出（省略了构建过程）：

```text
 Image price-system-api:1.0 Built
 Image price-system-web:1.0 Built
 Volume price-system_mssql-data Created
 Network price-system_default Created
 Container price-system-sqlserver-1 Created
 Container price-system-db-init-1 Created
 Container price-system-api-1 Created
 Container price-system-web-1 Created
 Container price-system-sqlserver-1 Started
 Container price-system-sqlserver-1 Healthy
 Container price-system-db-init-1 Started
 Container price-system-db-init-1 Exited
 Container price-system-api-1 Started
 Container price-system-api-1 Healthy
 Container price-system-web-1 Started

real	0m17.629s
```

```bash
docker compose ps -a --format 'table {{.Service}}\t{{.Status}}\t{{.Ports}}'
```

```text
SERVICE     STATUS                     PORTS
api         Up 4 seconds (healthy)     8080/tcp
db-init     Exited (0) 4 seconds ago
sqlserver   Up 11 seconds (healthy)    127.0.0.1:1433->1433/tcp
web         Up Less than a second      0.0.0.0:8080->80/tcp, [::]:8080->80/tcp
```

### 🔍 看结果：逐项验证

**1. 对外只开放了 web 的 8080，SQL Server 只给本机**：看上面 PORTS 列。

**2. 接口能读到数据库里的 5 条数据**：

```bash
curl http://localhost:8080/api/products
```

```text
[{"id":1,"code":"P-001","name":"彩超主机 X5","price":680000.00},{"id":2,"code":"P-002","name":"凸阵探头 C5-1","price":45000.00},{"id":3,"code":"P-003","name":"耦合剂 250ml","price":18.50},{"id":4,"code":"P-004","name":"线阵探头 L12-3","price":52000.00},{"id":5,"code":"P-005","name":"相控阵探头 S5-1","price":61000.00}]
```

**3. 按关键字查询**（`%E6%8E%A2%E5%A4%B4` 是“探头”编码后的样子，浏览器会自动做这一步）：

```bash
curl 'http://localhost:8080/api/products?keyword=%E6%8E%A2%E5%A4%B4'
```

```text
[{"id":2,"code":"P-002","name":"凸阵探头 C5-1","price":45000.00},{"id":4,"code":"P-004","name":"线阵探头 L12-3","price":52000.00},{"id":5,"code":"P-005","name":"相控阵探头 S5-1","price":61000.00}]
```

**4. 参数化查询挡住了 SQL 注入**：关键字传 `x' OR 1=1--`（编码后）：

```bash
curl "http://localhost:8080/api/products?keyword=x%27%20OR%201%3D1--"
```

```text
[]
```

返回空列表：整个字符串被当成普通的关键字，没有被拼进 SQL。

![一次关键字查询：浏览器编码后请求 nginx，nginx 转给 api，api 用参数化查询访问 SQL Server](images/ch20-query-path.png)

**5. 后端连的是容器里的数据库**：

```bash
curl http://localhost:8080/api/health
```

```text
{"status":"ok","machine":"f230f9ae330f","db":"sqlserver","time":"2026-12-11 18:14:16"}
```

**6. 浏览器里查询**：打开 `http://服务器IP:8080/`，先显示全部 5 条：

![浏览器打开价格查询系统，显示全部 5 条产品](images/ch20-all.png)

输入“探头”，点“查询”：

![输入“探头”查询后只显示 3 条探头产品，页面底部显示后端和数据库名](images/ch20-search.png)

**7. 改数据库，页面马上变**（模拟有人在 SSMS 里改了价格）：

```bash
docker compose exec sqlserver /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P 'Sa#Price2026' -d PriceDemo \
  -Q "UPDATE dbo.Products SET Price = 47000 WHERE Code = N'P-002'"
curl 'http://localhost:8080/api/products?keyword=P-002'
```

```text
(1 rows affected)
[{"id":2,"code":"P-002","name":"凸阵探头 C5-1","price":47000.00}]
```

## 20.7 搬到另一台服务器

### 🖼 图解

![本机打包源码（不含 .env），拷到新服务器解开、复制 .env 改密码、up --build](images/ch20-deploy.png)

### 💻 动手

**在本机**，把整个目录打包，排除 `.env`（里面是这台机器的密码）和可能存在的 `node_modules`：

```bash
cd ~
tar czf price-system.tar.gz --exclude=price-system/.env --exclude=node_modules price-system
ls -lh price-system.tar.gz
tar tzf price-system.tar.gz | head
```

```text
-rw-r--r-- 1 zhang zhang 19K Dec 11 10:14 price-system.tar.gz
price-system/
price-system/.env.example
price-system/.gitignore
price-system/compose.yaml
price-system/db/
price-system/db/init.sql
price-system/api/
……
```

整套系统的“源头”只有 19 KB。用 `scp`、U 盘或者 Git 把它拿到新服务器上（新服务器按第 2、3 章装好 Docker、配好镜像下载）。

**在新服务器上**（实测时用另一个目录模拟，并先删掉了本机构建的镜像和数据卷，相当于一台全新的机器）：

```bash
tar xzf price-system.tar.gz
cd price-system
ls -a
```

```text
.
..
api
compose.yaml
db
.env.example
.gitignore
web
```

没有 `.env`。如果忘了这一步直接 up：

```bash
docker compose up -d --build
```

```text
……
 Container price-system-api-1 not started: condition "service_healthy" of service "sqlserver" not met
dependency failed to start: container price-system-sqlserver-1 exited (255)
```

SQL Server 拿到的是空密码，启动失败（第 19 章 19.5 节）。按模板建 `.env`，改成这台服务器自己的密码：

```bash
cp .env.example .env
sed -i 's/^SA_PASSWORD=.*/SA_PASSWORD=Server2#Pwd2026/' .env
cat .env
```

```text
# .env.example：部署时复制成 .env，改成真实的值（.env 不要放进 Git）
SA_PASSWORD=Server2#Pwd2026
TZ=Asia/Shanghai
WEB_PORT=8080
```

```bash
time docker compose up -d --build
```

```text
 Container price-system-sqlserver-1 Healthy
 Container price-system-db-init-1 Started
 Container price-system-db-init-1 Exited
 Container price-system-api-1 Started
 Container price-system-api-1 Healthy
 Container price-system-web-1 Started

real	0m12.723s
```

```bash
curl http://localhost:8080/api/health
```

```text
{"status":"ok","machine":"388e0116a623","db":"sqlserver","time":"2026-12-11 18:14:43"}
```

新服务器上的系统跑起来了。

> 上面那次没有 .env 的失败启动，会留下一个初始化了一半的数据卷。实测补上 .env 后再 up 能正常启动；保险起见，第一次部署失败后可以先 `docker compose down -v` 清掉，再重新 up（新服务器上还没有数据，删掉没有损失）。

### 🔍 看结果

| 带过去了的 | 没带过去的 |
|---|---|
| 源代码、Dockerfile、compose.yaml、建库脚本、配置模板 | `.env`（每台服务器自己的密码） |
| | 镜像（在新服务器上重新构建；也可以用第 5 章的 `docker save` 带过去，新服务器不能上网时就得这样） |
| | 数据库里的数据（新服务器上是 init.sql 建的全新数据库；要带旧数据，用第 23 章的备份恢复） |

这就是 Docker 部署的样子：**部署 = 拿到目录 + 写 .env + `docker compose up -d --build`**。服务器上不用装 .NET、Node.js、SQL Server，不用配 IIS，不用记任何参数。

## 20.8 日常维护的几条命令

在 `~/price-system` 目录里：

| 要做的事 | 命令 |
|---|---|
| 查看状态 | `docker compose ps -a` |
| 看某个服务的日志 | `docker compose logs --tail 50 api`（实时跟踪加 `-f`） |
| 改了代码，重新部署 | `docker compose up -d --build` |
| 改了 .env 或 compose.yaml | `docker compose up -d`（只重建配置变了的服务） |
| 后端重建后 nginx 502 | `docker compose restart web`（第 17 章 17.5 节） |
| 进数据库查数据 | `docker compose exec sqlserver /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P '密码' -d PriceDemo` |
| 停止整套系统（保留数据） | `docker compose down` |

第 21 到 26 章讲这套系统长期运行时要注意的事：服务器重启后自动启动、日志不要撑满磁盘、数据库备份、清理磁盘、升级版本、端口安全。

---

## 🧱 类比

| 东西 | 日常生活里的类比 |
|---|---|
| price-system 目录 | 一套完整的设备安装包：设备图纸（源代码）、安装说明（compose.yaml）、首次设置清单（init.sql） |
| .env.example | 安装包里附带的“请填写贵单位的信息”表格 |
| .env | 每家医院自己填好的那张表，各家不同，不能互相抄 |
| `up -d --build` | 按说明书现场组装，每家装出来的设备一模一样 |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 新服务器上 `dependency failed to start: container ...-sqlserver-1 exited (255)` | 没有 .env，密码是空的 | `cp .env.example .env`，改密码后再 up |
| `.env` 被提交到了 Git，密码泄露 | 没写 `.gitignore` | 写 `.gitignore`；已经提交的要改掉密码（Git 历史里还能看到旧的） |
| web 容器一启动就 `Exited (1)`，页面打不开，日志 `host not found in upstream "price-api"` | 服务名改成了 `api`，nginx 配置还写着旧名字 | proxy_pass 里的名字必须和 compose.yaml 的服务名一致 |
| 改了 App.tsx，`up -d` 后页面没变 | 镜像已经存在，没重新构建 | `docker compose up -d --build` |
| 浏览器还是旧页面，但镜像确实是新的 | 浏览器缓存了旧的 index.html | 强制刷新（Ctrl + F5）；JS/CSS 文件名带内容指纹，不会用错旧文件 |
| 打包出来的文件几十 MB | 把 `web/node_modules` 或 `api/bin`、`api/obj` 也打进去了 | tar 时 `--exclude`，或者用 Git 管理源码 |
| 两台服务器的数据不一样 | 数据库数据不随源码走 | 正常现象；迁移数据用第 23 章的备份恢复 |

## 🎯 动手练习

**练习 1：换端口部署**

假设新服务器上 8080 已经被别的程序占了。只修改 `.env`，让价格系统在 9080 端口提供服务。

验收标准：

- 没有改 compose.yaml 和任何源代码；
- `curl -s -o /dev/null -w '%{http_code}\n' http://localhost:9080/api/products` 输出 200；
- `docker compose ps` 里 web 的端口是 `0.0.0.0:9080->80/tcp`。

**练习 2：加一个“按价格排序”**

给 `/api/products` 加一个参数 `sort`：`sort=price` 时按价格从低到高排序，不传时按 Id。前端加一个“按价格排序”的复选框。改完重新部署。

验收标准：

- `curl 'http://localhost:8080/api/products?sort=price'` 的第一条是耦合剂（18.50）；
- 页面上勾选复选框再查询，表格按价格排序；
- SQL 里排序方式不能直接拼接用户传来的字符串（想一想为什么）。

卡住了看文末参考答案。

## 📌 一句话总结

一个目录装下整套系统，新服务器上写好 `.env`，`docker compose up -d --build` 就完成部署。

## 下一章

系统跑起来了，可服务器一重启，或者程序崩溃一次，它就停了。第 21 章设置重启策略，让容器自己恢复。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

### 练习 1

思路：compose.yaml 里 web 的端口写的是 `${WEB_PORT}:80`，只要改 .env；改了配置用 `up -d`，Compose 只重建 web。

```bash
cd ~/price-system
sed -i 's/^WEB_PORT=.*/WEB_PORT=9080/' .env
docker compose up -d
docker compose ps --format 'table {{.Service}}\t{{.Ports}}'
curl -s -o /dev/null -w '%{http_code}\n' http://localhost:9080/api/products
```

```text
SERVICE     PORTS
api         8080/tcp
sqlserver   127.0.0.1:1433->1433/tcp
web         0.0.0.0:9080->80/tcp, [::]:9080->80/tcp
200
```

### 练习 2

思路：排序列不能用参数（SQL 的 ORDER BY 后面不能放参数），也不能拼接用户的输入，否则又是 SQL 注入。正确的做法是：用户只能在几个固定选项里选，代码里根据选项选择写死的 SQL 片段。

api/Program.cs 里 `/api/products` 改成：

```csharp
// GET /api/products?keyword=探头&sort=price
app.MapGet("/api/products", async (string? keyword, string? sort) =>
{
    // 只接受固定的选项，其他值一律按 Id 排序；绝不把 sort 的原文拼进 SQL
    var orderBy = sort == "price" ? "Price, Id" : "Id";

    var list = new List<Product>();
    await using var conn = new SqlConnection(connStr);
    await conn.OpenAsync();
    await using var cmd = new SqlCommand(
        "SELECT Id, Code, Name, Price FROM dbo.Products " +
        "WHERE @kw IS NULL OR Code LIKE N'%' + @kw + N'%' OR Name LIKE N'%' + @kw + N'%' " +
        "ORDER BY " + orderBy, conn);
    cmd.Parameters.AddWithValue("@kw", string.IsNullOrWhiteSpace(keyword) ? DBNull.Value : keyword.Trim());
    await using var reader = await cmd.ExecuteReaderAsync();
    while (await reader.ReadAsync())
    {
        list.Add(new Product(reader.GetInt32(0), reader.GetString(1), reader.GetString(2), reader.GetDecimal(3)));
    }
    return list;
});
```

web/src/App.tsx 里：

1. 加两个状态：`const [byPrice, setByPrice] = useState(false)` 和 `const [sortQuery, setSortQuery] = useState(false)`；
2. useEffect 里拼地址：

```tsx
    const params = new URLSearchParams()
    if (query) params.set('keyword', query)
    if (sortQuery) params.set('sort', 'price')
    const qs = params.toString()
    getJson<Product[]>(qs ? `/api/products?${qs}` : '/api/products')
```

   依赖数组改成 `[query, sortQuery]`；
3. 表单里加复选框，提交时一起更新：

```tsx
        <label>
          <input type="checkbox" checked={byPrice} onChange={(e) => setByPrice(e.target.checked)} /> 按价格排序
        </label>
```

   onSubmit 里加 `setSortQuery(byPrice)`。`index.css` 里的 `input { width: 240px; }` 也会把复选框撑宽，改成 `input[type="text"] { ... }` 只作用在查询框上。

```bash
docker compose up -d --build
curl -s 'http://localhost:8080/api/products?sort=price' | head -c 64
```

```text
[{"id":3,"code":"P-003","name":"耦合剂 250ml","price":18.50},
```

`URLSearchParams` 会自动对参数编码，比手写 `encodeURIComponent` 拼字符串省事。
