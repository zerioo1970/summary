# 第 17 章 前端和后端用同一个地址：nginx 转发 /api

## 这一章解决什么问题

上一章的价格表数据写死在前端代码里，真实的系统要从后端接口读。第 14 章的 .NET 接口已经做好了，在容器的 8080 端口。最直接的做法是给后端也映射一个端口（比如 5080），前端代码里写 `fetch('http://服务器IP:5080/api/products')`。这样会立刻遇到两个麻烦：

1. 浏览器报“跨域”错误，后端得专门配置 CORS 才放行；
2. 服务器 IP、端口写死在前端代码里，换一台服务器、换个端口就要重新构建前端。

这一章让 nginx 做**反向代理**：浏览器只访问 nginx 一个地址，nginx 把 `/api/` 开头的请求转给后端容器，其他请求照常返回网页文件。后端不再对外开端口，前端代码里只写 `/api/products`。

## 开始之前

- 第 10 章：同一个自定义网络里的容器用容器名访问，后端不需要 `-p`。
- 第 14 章：`price-api:1.3` 镜像（**第 14 章练习 1 构建的**，加了 `/api/products/{code}` 接口；没做练习的话，先按第 14 章参考答案构建它），接口 `/api/health`、`/api/products`、`/api/products/{code}`，在容器里监听 8080。
- 第 16 章：前端项目 `~/price-web`，nginx 配置文件 `nginx/default.conf`，`nginx -t`。
- 本章修改 `~/price-web`（仓库里是 `code/ch17/price-web/`，在第 16 章的基础上改了 `src/App.tsx`、`src/index.css`、`nginx/default.conf`）。

本章有 3 个新概念：**反向代理（proxy_pass）**、**同源与跨域**、**nginx 在启动时解析后端地址**。

> 💡 本章输出是实测的。

---

## 先看全貌：要做成什么样

### 🖼 图解

![浏览器访问 nginx 的 8080，/api/ 开头的转给 price-api 容器，其他从网页目录找文件](images/ch17-proxy.png)

反向代理（reverse proxy）：站在服务器这一边、替后端接收请求的程序。浏览器以为自己在和 nginx 说话，其实 nginx 把请求转给了后面的程序，再把结果原样送回来。你在 IIS 上用 ARR + URL 重写把请求转给另一台服务器，做的就是同一件事。

## 17.1 前端改成从接口读数据

```bash
cd ~/price-web
nano src/App.tsx
```

```tsx
// src/App.tsx：价格查询页（第 17 章：从后端接口 /api/products 读取数据）
import { useEffect, useState } from 'react'

type Product = {
  id: number
  code: string
  name: string
  price: number
}

// 页面的三种状态：加载中、成功、失败
type LoadState =
  | { kind: 'loading' }
  | { kind: 'ok'; items: Product[] }
  | { kind: 'error'; message: string }

function ProductTable({ items }: { items: Product[] }) {
  return (
    <table>
      <thead>
        <tr>
          <th>编码</th>
          <th>名称</th>
          <th>单价（元）</th>
        </tr>
      </thead>
      <tbody>
        {items.map((p) => (
          <tr key={p.id}>
            <td>{p.code}</td>
            <td>{p.name}</td>
            <td className="num">{p.price.toLocaleString('zh-CN', { minimumFractionDigits: 2 })}</td>
          </tr>
        ))}
      </tbody>
    </table>
  )
}

export default function App() {
  const [state, setState] = useState<LoadState>({ kind: 'loading' })

  useEffect(() => {
    // 地址只写 /api/products，不写服务器和端口：请求发给“打开这个页面的同一个地址”，由 nginx 转给后端
    fetch('/api/products')
      .then((res) => {
        if (!res.ok) throw new Error(`接口返回 ${res.status}`)
        return res.json() as Promise<Product[]>
      })
      .then((items) => setState({ kind: 'ok', items }))
      .catch((e: unknown) => setState({ kind: 'error', message: e instanceof Error ? e.message : String(e) }))
  }, [])

  return (
    <main>
      <h1>超声产品价格表</h1>
      {state.kind === 'loading' && <p>加载中……</p>}
      {state.kind === 'error' && <p className="error">读取失败：{state.message}</p>}
      {state.kind === 'ok' && <ProductTable items={state.items} />}
    </main>
  )
}
```

`src/index.css` 末尾加一行，让错误信息显示成红色：

```css
.error { color: #c62828; }
```

要点只有一个：**`fetch('/api/products')` 只写路径，以 `/` 开头**。浏览器会自动拼上当前页面的协议、地址和端口，页面是从 `http://192.168.1.50:8080` 打开的，请求就发往 `http://192.168.1.50:8080/api/products`。前端代码里不出现任何服务器地址。

（为了专注于接口，本章的页面去掉了上一章的“关于”页。）

## 17.2 nginx 配置：location /api/ 和 proxy_pass

### 💻 动手

```bash
nano nginx/default.conf
```

```nginx
# nginx/default.conf：发布前端 + 把 /api/ 转给后端容器
server {
    listen 80;
    server_name _;

    root /usr/share/nginx/html;
    index index.html;

    # 以 /api/ 开头的请求：转给同一网络里名叫 price-api 的容器的 8080 端口
    location /api/ {
        proxy_pass http://price-api:8080;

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

| 指令 | 作用 |
|---|---|
| `location /api/ { }` | 路径以 `/api/` 开头的请求用这里的规则。nginx 会选匹配得最长的 location，所以 `/api/products` 进这里，`/about` 进 `location /` |
| `proxy_pass http://price-api:8080;` | 把请求转给 `price-api` 这台主机的 8080 端口。`price-api` 是**容器名**（第 10 章），8080 是**容器端口**（第 14 章） |
| `proxy_set_header Host $host;` | 转发时带上浏览器原来请求的主机名 |
| `X-Real-IP`、`X-Forwarded-For` | 带上真实的访问者 IP。不加的话，后端日志里所有访问者都是 nginx 容器的 IP |
| `X-Forwarded-Proto` | 带上原来的协议（http 还是 https），以后加了 HTTPS，后端生成链接时才不会出错 |

`$host`、`$remote_addr` 这些 `$` 开头的是 nginx 内置变量，nginx 在每个请求里自动填入对应的值。

这四行 `proxy_set_header` 是反向代理的常规写法，照抄即可。.NET 程序要读这些头，还需要在 Program.cs 里启用 ForwardedHeaders 中间件，本教程的例子用不到，不展开。

构建前先检查配置：

```bash
docker run --rm -v ./nginx/default.conf:/etc/nginx/conf.d/default.conf:ro nginx:1.30 nginx -t
```

```text
nginx: [emerg] host not found in upstream "price-api" in /etc/nginx/conf.d/default.conf:11
nginx: configuration file /etc/nginx/nginx.conf test failed
```

语法没有问题，报的是“找不到 price-api”，原因在下一节。这种情况下可以先不管 `nginx -t`，按下一节的顺序启动容器后，再用 `docker exec web nginx -t` 检查。

## 17.3 启动：后端必须先在

### 💻 动手

```bash
docker build -t price-web:2.0 .
docker network create price-net
docker run -d --name web --network price-net -p 8080:80 price-web:2.0
```

（第 10、11 章已经建过 price-net 的话，第二条会报“已存在”，忽略。）

```bash
docker ps -a --filter name=web --format '{{.Status}}'
docker logs web 2>&1 | tail -2
```

```text
Exited (1) 2 seconds ago
2026/12/11 09:53:55 [emerg] 1#1: host not found in upstream "price-api" in /etc/nginx/conf.d/default.conf:11
nginx: [emerg] host not found in upstream "price-api" in /etc/nginx/conf.d/default.conf:11
```

### 🔍 看结果

`host not found in upstream "price-api"`：upstream（上游，指 nginx 要转发去的后端）找不到 `price-api` 这台主机。**nginx 在启动时就会把 proxy_pass 里的名字解析成 IP 地址**，这时 price-api 容器还不存在，名字解析失败，nginx 拒绝启动。上一节的 `nginx -t` 也是同样的报错（那个临时容器连 price-net 都没接）。

所以启动顺序是：**先启动后端，再启动 nginx**。

```bash
docker rm -f web
docker run -d --name price-api --network price-net price-api:1.3
docker run -d --name web --network price-net -p 8080:80 price-web:2.0
docker ps --format 'table {{.Names}}\t{{.Ports}}'
```

```text
NAMES       PORTS
web         0.0.0.0:8080->80/tcp, [::]:8080->80/tcp
price-api   8080/tcp
```

`price-api` 没有 `->`，外面访问不到它；只有 web 对外开放。第 18 章的 Compose 会用 `depends_on` 自动处理启动顺序。

### 访问

```bash
curl http://localhost:8080/api/products
curl http://localhost:8080/api/health
curl -s -o /dev/null -w '%{http_code}\n' http://localhost:8080/api/products/P-002
```

```text
[{"id":1,"code":"P-001","name":"彩超主机 X5","price":680000.00},{"id":2,"code":"P-002","name":"凸阵探头 C5-1","price":45000.00},{"id":3,"code":"P-003","name":"耦合剂 250ml","price":18.50}]
{"status":"ok","machine":"d2a683de3b1c","dotnet":"10.0.16","time":"2026-12-11 09:54:00"}
200
```

`machine` 是 price-api 容器的 ID，说明请求确实到了后端容器。浏览器里打开 `http://localhost:8080/`：

![浏览器打开 http://localhost:8080/，价格表的数据来自后端接口](images/ch17-home.png)

和第 16 章的页面看起来一样，但数据现在来自后端。

### 改坏一处试试：后端停了

```bash
docker stop price-api
curl -s -o /dev/null -w '%{http_code}\n' http://localhost:8080/api/products
curl -s http://localhost:8080/api/products | head -3
```

```text
price-api
502
<html>
<head><title>502 Bad Gateway</title></head>
<body>
```

502 Bad Gateway（坏的网关）：nginx 自己好好的，但转发给后端时失败了。页面上显示：

![后端停止后页面显示“读取失败：接口返回 502”](images/ch17-502.png)

nginx 的错误日志写明了原因：

```bash
docker logs web 2>&1 | grep '\[error\]' | tail -1
```

```text
2026/12/11 09:56:58 [error] 29#29: *3 connect() failed (113: No route to host) while connecting to upstream, client: 172.18.0.1, server: _, request: "GET /api/products HTTP/1.1", upstream: "http://172.18.0.2:8080/api/products", host: "localhost:8080"
```

`connect() failed ... while connecting to upstream`：连后端失败；`upstream: "http://172.18.0.2:8080/api/products"`：转发的目标地址。**看到 502，先查后端容器在不在运行、端口对不对**，问题几乎不会出在 nginx 本身。

![浏览器到 nginx 正常，nginx 连后端失败，于是返回 502](images/ch17-502-where.png)

把后端重新启动，等十几秒再访问，又是 200 了：

```bash
docker start price-api
```

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | 反向代理是 nginx 替后端接收请求再转发过去；`location /api/ { proxy_pass http://容器名:端口; }` 把某一类路径转给后端容器 |
| 业务场景 | 价格系统只开放一个 8080 端口，页面、接口都从这里走，后端和数据库都藏在 Docker 网络里，服务器只需要对外开一个端口 |
| 反例：什么时候不该用 | 只有一个后端程序、没有前端页面（比如只给其他系统调用的接口）时，直接 `-p` 映射后端就行，多套一层 nginx 只是多一个要维护的东西；需要 HTTPS、限流等功能时再加 |

## 17.4 为什么这样就没有跨域问题

### 🖼 图解

![不用反向代理时页面和接口端口不同，属于不同的源，浏览器拦截；用反向代理时同源，不拦截](images/ch17-cors.png)

浏览器有一条安全规则：一个页面里的 JS 去请求**另一个源**的接口时，默认拿不到结果，除非那个接口明确声明“我允许这个源访问”（这个声明机制叫 CORS，跨源资源共享）。“源”（origin）由三部分组成：

| 组成 | 例子 |
|---|---|
| 协议 | `http` 和 `https` 不同源 |
| 域名或 IP | `192.168.1.50` 和 `localhost` 不同源 |
| 端口 | `:8080` 和 `:5080` 不同源 |

不用反向代理时，页面在 8080、接口在 5080，端口不同就是不同的源，后端必须专门配置 CORS。用了反向代理，页面和接口都在 8080，**同一个源，浏览器根本不会去检查 CORS**，后端代码不用为此做任何事。

这也是前端代码只写 `/api/products` 的好处：部署到哪台服务器、用哪个端口、以后加不加 HTTPS，前端都不用改、不用重新构建。

## 17.5 nginx 在启动时解析后端地址

17.3 节看到 nginx 启动时就要解析 `price-api`。这还带来另一个后果：**解析结果会一直用下去**。

### 💻 动手

查后端现在的 IP，然后删掉后端重建。为了让它换一个 IP，中间先启动一个别的容器占住原来的地址：

```bash
docker inspect price-api --format '{{(index .NetworkSettings.Networks "price-net").IPAddress}}'
docker rm -f price-api
docker run -d --name filler --network price-net alpine:3.24 sleep 1000
docker run -d --name price-api --network price-net price-api:1.3
docker inspect price-api --format '{{(index .NetworkSettings.Networks "price-net").IPAddress}}'
curl -s -o /dev/null -w '%{http_code}\n' http://localhost:8080/api/products
```

```text
172.18.0.2
……
172.18.0.4
502
```

后端已经运行了，名字也没变，可是 nginx 还在往旧的 172.18.0.2 发请求，502。让 nginx 重新加载配置（会重新解析名字）：

```bash
docker exec web nginx -s reload
curl -s -o /dev/null -w '%{http_code}\n' http://localhost:8080/api/products
```

```text
2026/12/11 09:55:24 [notice] 36#36: signal process started
200
```

`nginx -s reload` 让 nginx 在不中断服务的情况下重新读取配置，这时 `price-api` 被重新解析成了 172.18.0.4。

```bash
docker rm -f filler
```

### 🔍 看结果

| 情况 | 结果 |
|---|---|
| 后端只是 `stop` / `start` 或 `restart` | 一般还是原来的 IP，等十几秒后恢复正常 |
| 后端被删除重建（升级镜像版本时就是这样） | IP 可能变化，nginx 一直 502，直到 nginx 重新加载或重启 |

**所以更新后端以后，顺手执行一次 `docker exec web nginx -s reload`**（或者 `docker restart web`）。第 18 章的 Compose 和第 25 章的升级流程会再提到这一点。

![nginx 启动时把 price-api 解析成 IP，后端重建换了 IP 后要 reload](images/ch17-resolve-once.png)

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | nginx 在启动（或 reload）时把 proxy_pass 里的容器名解析成 IP，之后一直用这个 IP |
| 业务场景 | 发布新版后端：删掉旧容器、用新镜像建新容器，然后 `docker exec web nginx -s reload`，前台网站不中断 |
| 反例：什么时候不该用 | 不要把容器的 IP 直接写进 proxy_pass 来“避免解析问题”，IP 变了更难排查。写容器名，重建后端后 reload nginx |

## 17.6 proxy_pass 末尾的斜杠

### 🖼 图解

![proxy_pass 不带斜杠时原样转发 /api/products；带斜杠时把 /api/ 换成 /，后端收到 /products 返回 404](images/ch17-slash.png)

### 改坏一处试试

把 `proxy_pass http://price-api:8080;` 改成 `proxy_pass http://price-api:8080/;`（末尾多一个斜杠），重新构建运行：

```bash
curl -s -o /dev/null -w '%{http_code}\n' http://localhost:8080/api/products
docker logs price-api 2>&1 | tail -2
```

```text
404
info: Microsoft.AspNetCore.Hosting.Diagnostics[16]
      Request reached the end of the middleware pipeline without being handled by application code. Request path: GET http://localhost/products, Response status code: 404
```

后端日志说：它收到的路径是 `/products`，没有这个接口，404。

| 写法 | 浏览器请求 `/api/products`，后端收到 |
|---|---|
| `proxy_pass http://price-api:8080;`（地址后面什么都没有） | `/api/products`，原样转发 |
| `proxy_pass http://price-api:8080/;`（地址后面有路径 `/`） | 把 location 匹配到的 `/api/` 换成 `/`，变成 `/products` |

规则是：**proxy_pass 的地址后面只要写了路径（哪怕只有一个 `/`），nginx 就会把 location 匹配的那段前缀替换成这个路径**。本章的后端接口本身就带 `/api` 前缀，所以不加斜杠。如果你的后端接口是 `/products`（不带 `/api`），就要加斜杠把前缀去掉。

### 另外两个小坑

```bash
curl -s -o /dev/null -w '%{http_code}\n' http://localhost:8080/api
```

```text
301
```

`/api`（不带结尾斜杠）不匹配 `location /api/`，nginx 回复 301 让浏览器跳到 `/api/`。前端代码里的地址都写成 `/api/xxx` 就不会碰到。

```bash
curl -sI http://localhost:8080/api/products | head -1
```

```text
HTTP/1.1 405 Method Not Allowed
```

`curl -I` 发的是 HEAD 请求，第 14 章的 Minimal API 用 `MapGet` 只接受 GET，所以返回 405（方法不允许），这是后端的回答，不是 nginx 的问题。测试接口时用 `curl -s -o /dev/null -w '%{http_code}\n'`（发 GET 请求）更可靠。

```bash
docker rm -f web price-api
```

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | proxy_pass 地址后面不带路径就原样转发；带了路径就用它替换 location 匹配的前缀 |
| 业务场景 | 一个老接口程序没有 `/api` 前缀，用 `location /api/ { proxy_pass http://old-api:8080/; }` 去掉前缀，前端仍然统一走 `/api/` |
| 反例：什么时候不该用 | 后端接口本身带 `/api` 前缀时不要加斜杠，否则所有接口 404 |

---

## 🧱 类比

| 东西 | 日常生活里的类比 |
|---|---|
| 反向代理 | 公司前台：访客只找前台，前台把文件转给后面相应的部门，访客不需要知道部门在几楼 |
| `location /api/` | 前台的分拣规则：“写着财务的信封交给财务部” |
| 502 | 前台说“财务部现在没人”，前台本身没问题 |
| 启动时解析名字 | 前台早上上班时抄了一份各部门的分机号，部门换了分机，前台不重新抄就一直打旧号码 |
| 同源 | 访客全程只和这一个前台打交道，大楼保安不会拦 |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| nginx 容器启动就退出，`host not found in upstream "price-api"` | 后端容器还没启动，或者 nginx 和后端不在同一个网络 | 先启动后端；两个容器都加 `--network price-net` |
| 接口返回 502，日志 `connect() failed ... while connecting to upstream` | 后端没在运行，或者端口写错（比如 proxy_pass 写了 80，.NET 镜像在 8080） | `docker ps` 看后端；对照第 14 章确认容器端口 |
| 后端重建后一直 502，后端明明在运行 | nginx 还在用启动时解析到的旧 IP | `docker exec web nginx -s reload` |
| 所有接口 404，后端日志里的路径少了 `/api` | proxy_pass 末尾多了 `/` | 后端接口带 `/api` 前缀时，proxy_pass 写成 `http://price-api:8080`，不带斜杠 |
| 浏览器报跨域（CORS）错误 | 前端代码里写了完整地址 `http://服务器:5080/api/...`，绕过了 nginx | 前端只写 `/api/...`，走同一个地址 |
| 接口请求返回的是 index.html | `/api/` 的 location 没写或者写错，请求落到了 `location /` 的 try_files | 检查 `location /api/` 的拼写；用 `curl` 看返回内容 |
| `curl -I` 返回 405 | Minimal API 的 MapGet 不接受 HEAD 请求 | 用 GET 测试：`curl -s -o /dev/null -w '%{http_code}\n' 地址` |

## 🎯 动手练习

**练习 1：把 Spring Boot 后端也接进来**

第 15 章的 `price-boot:1.2` 也有 `/api/products`。在 nginx 配置里加一条规则：`/boot-api/` 开头的请求转给 Spring Boot 容器（容器名 `price-boot`），并且转发时把 `/boot-api/` 换成 `/api/`。

验收标准：

- `curl http://localhost:8080/api/health` 返回 .NET 的结果（有 `dotnet` 字段）；
- `curl http://localhost:8080/boot-api/health` 返回 Spring Boot 的结果（有 `java` 字段）；
- `price-boot` 容器没有映射任何主机端口。

**练习 2：让前端显示后端信息**

在页面底部显示后端的机器名和 .NET 版本（调用 `/api/health`），格式：“后端：6a5ecaf67820（.NET 10.0.16）”。

验收标准：

- 浏览器里能看到这行文字，机器名和 `docker ps` 里 price-api 的容器 ID 一致；
- 删掉并重建 price-api 容器、reload nginx 后刷新页面，机器名变成新容器的 ID；
- `npm run build`（也就是 docker build 里的那一步）没有 TypeScript 错误。

卡住了看文末参考答案。

## 📌 一句话总结

nginx 用 `location /api/` + `proxy_pass` 把接口转给后端容器，前端只写 `/api/`，没有跨域。

## 下一章

现在启动一套系统要记一长串 `docker network create`、`docker run`，还得注意先后顺序。第 18 章用 Docker Compose 把这些写进一个文件，一条命令启动。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

### 练习 1

思路：再加一个 location，proxy_pass 带上路径 `/api/`，nginx 会把匹配到的 `/boot-api/` 替换成 `/api/`。Spring Boot 容器同样只接网络、不映射端口。启动顺序：两个后端先启动，nginx 最后。

nginx/default.conf 的 `location /api/ { ... }` 后面加：

```nginx
    # /boot-api/xxx → Spring Boot 的 /api/xxx
    location /boot-api/ {
        proxy_pass http://price-boot:8080/api/;
        proxy_set_header Host $host;
        proxy_set_header X-Real-IP $remote_addr;
        proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
        proxy_set_header X-Forwarded-Proto $scheme;
    }
```

```bash
docker build -t price-web:2.1 .
docker run -d --name price-api --network price-net price-api:1.3
docker run -d --name price-boot --network price-net price-boot:1.2
docker run -d --name web --network price-net -p 8080:80 price-web:2.1
sleep 5
curl http://localhost:8080/api/health
curl http://localhost:8080/boot-api/health
docker ps --format 'table {{.Names}}\t{{.Ports}}'
```

```text
{"status":"ok","machine":"……","dotnet":"10.0.16","time":"……"}
{"machine":"……","time":"……","java":"21.0.13.1","status":"ok"}
NAMES        PORTS
web          0.0.0.0:8080->80/tcp, [::]:8080->80/tcp
price-boot   8080/tcp
price-api    8080/tcp
```

两个后端在各自的容器里都用 8080，没有冲突（第 6 章：容器端口可以重复）。

### 练习 2

思路：再加一个 state 和一个 `fetch('/api/health')`，用 TypeScript 类型描述返回的字段；用 `null` 表示还没拿到。

在 App.tsx 里加类型：

```tsx
type Health = {
  machine: string
  dotnet: string
}
```

App 组件里加：

```tsx
  const [health, setHealth] = useState<Health | null>(null)

  useEffect(() => {
    fetch('/api/health')
      .then((res) => res.json() as Promise<Health>)
      .then(setHealth)
      .catch(() => setHealth(null))
  }, [])
```

在 `</main>` 前面加：

```tsx
      {health && <p className="ver">后端：{health.machine}（.NET {health.dotnet}）</p>}
```

index.css 里加 `.ver { color: #888; }`。重新构建运行后，页面底部显示后端信息：

![练习 2 的效果：价格表下面显示“后端：6a5ecaf67820（.NET 10.0.16）”](images/ch17-answer2.png)

重建 price-api 后要 `docker exec web nginx -s reload`（17.5 节），否则接口 502、这一行不显示。
