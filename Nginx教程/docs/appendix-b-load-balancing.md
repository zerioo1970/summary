# 附录 B 负载均衡（选读）

## 这一节解决什么问题

一份 PriceApi 有两个问题：发布新版本要停它，停的那几秒接口不可用；访问量大时一份忙不过来。办法是同时运行**两份**一样的程序，让 nginx 把请求分给它们，一份停了另一份继续接。nginx 里做这件事的是 `upstream`。

一般的企业内部系统，一份程序就够了。这一节适合想做到"发布不中断"，或者访问量确实很大的情况。

## 开始之前

- 第 22 章的站点 `price-web` 已经部署好。
- 本节的文件在仓库 [`code/appendix-b/`](../code/appendix-b/)。
- 本节实测在第 22 章那个新安装的环境里进行。两份程序的区别只有端口和一个用来区分的配置项 `Instance`（第 11 章的 `/api/whoami` 会显示它）。

本节 2 个新概念：**upstream 一组后端**、**一个后端失败时自动换另一个**。

---

## B.1 运行第二份程序

**步骤 1**：第二份程序的服务文件（仓库 [`code/appendix-b/priceapi2.service`](../code/appendix-b/priceapi2.service)）。和第 11 章的 `priceapi.service` 相比，改了三行（`Description` 说明、`SyslogIdentifier` 日志里的名字、`ASPNETCORE_URLS` 端口），加了一行 `Environment=Instance=2`：

```ini
# /etc/systemd/system/priceapi2.service：同一个程序的第二份，监听 5081（附录 B）
[Unit]
Description=PriceApi instance 2 (.NET 10 Minimal API)
After=network.target

[Service]
WorkingDirectory=/opt/priceapi
ExecStart=/usr/bin/dotnet /opt/priceapi/PriceApi.dll
Restart=always
RestartSec=5
KillSignal=SIGINT
SyslogIdentifier=priceapi2
User=www-data
Environment=ASPNETCORE_ENVIRONMENT=Production
Environment=ASPNETCORE_URLS=http://127.0.0.1:5081
Environment=Instance=2
Environment=DOTNET_NOLOGO=1

[Install]
WantedBy=multi-user.target
```

`Environment=Instance=2`：环境变量 `Instance` 会被 .NET 读成配置项 `Instance`，程序里 `app.Configuration["Instance"]` 拿到的就是 `2`。

先把本节的两个文件（`priceapi2.service` 和下一节的 `upstream.conf`）上传到服务器家目录：

```powershell
PS D:\nginx-study> scp appendix-b\priceapi2.service appendix-b\upstream.conf ubuntu@192.168.1.50:~/
```

```bash
ubuntu@web01:~$ sudo cp ~/priceapi2.service /etc/systemd/system/
ubuntu@web01:~$ sudo systemctl daemon-reload
ubuntu@web01:~$ sudo systemctl enable --now priceapi2
ubuntu@web01:~$ curl -s http://127.0.0.1:5081/api/whoami; echo
{"instance":"2","remoteIp":"127.0.0.1","scheme":"http","host":"127.0.0.1:5081","xForwardedFor":""}
```

最后一条是实测输出（测试环境以第 11 章的方式直接启动程序代替 `systemctl`）。

两份程序共用 `/opt/priceapi` 里的同一套文件。PriceApi 的数据在内存里，两份各有各的；真实程序的数据在数据库里，两份看到的是同样的数据。

---

## B.2 upstream：把两份程序组成一组

### 白话定义

```nginx
upstream 组名 {
    server 地址:端口;
    server 地址:端口;
}
```

`upstream` 只能写在 `http` 层。定义好以后，`proxy_pass http://组名;` 就会把请求轮流分给组里的服务器。

### 💻 动手

**步骤 1**：定义一组（仓库 [`code/appendix-b/upstream.conf`](../code/appendix-b/upstream.conf)）：

```nginx
# /etc/nginx/conf.d/upstream.conf：PriceApi 的一组后端（附录 B）。upstream 只能写在 http 层
upstream priceapi {
    server 127.0.0.1:5080;                     # 第一份程序
    server 127.0.0.1:5081;                     # 第二份程序（priceapi2 服务）
}
```

```bash
ubuntu@web01:~$ sudo cp ~/upstream.conf /etc/nginx/conf.d/
```

**步骤 2**：把 `price-web` 里 `location /api/` 的 `proxy_pass` 改成：

```nginx
        proxy_pass http://priceapi;
```

`/api/upload` 那一处也可以一起改。检查、reload。

**步骤 3**：在**同一个连接**里连续请求 6 次（curl 一条命令里写多个网址，会复用同一个连接）（实测）：

```bash
ubuntu@web01:~$ U=https://www.price.test/api/whoami
ubuntu@web01:~$ curl -s --cacert /etc/ssl/certs/price.test.crt --resolve www.price.test:443:127.0.0.1 $U $U $U $U $U $U | grep -o '"instance":"[0-9]"'
"instance":"1"
"instance":"2"
"instance":"1"
"instance":"2"
"instance":"1"
"instance":"2"
```

轮流分给两份程序。

```mermaid
graph TB
    A["请求 /api/..."] --> B["proxy_pass http://priceapi<br/>upstream priceapi"]
    B -->|"第 1、3、5 个"| C["127.0.0.1:5080<br/>1 号程序"]
    B -->|"第 2、4、6 个"| D["127.0.0.1:5081<br/>2 号程序"]
```

### 🔍 改坏一处试试：分开执行 6 次 curl，全是 1

```bash
ubuntu@web01:~$ for i in 1 2 3 4 5 6; do curl -s --cacert /etc/ssl/certs/price.test.crt --resolve www.price.test:443:127.0.0.1 $U | grep -o '"instance":"[0-9]"'; done
```

实测 6 行全是 `"instance":"1"`。不是配置错了：测试机有 8 个 CPU 核，nginx 有 8 个 worker 进程（第 3 章），每次新的连接可能落在不同的 worker 上，**每个 worker 各自轮流**，各自的第一次都是 1 号。请求多了以后，总体上两份程序分到的数量是接近的。

---

## B.3 一份停了，另一份继续接

### 💻 动手

**步骤 1**：停掉第二份程序，再在同一个连接里请求 4 次（实测）：

```bash
ubuntu@web01:~$ sudo systemctl stop priceapi2
ubuntu@web01:~$ curl -s -w '%{http_code}\n' --cacert /etc/ssl/certs/price.test.crt --resolve www.price.test:443:127.0.0.1 $U $U $U $U | grep -oE '"instance":"[0-9]"|[0-9]{3}$'
"instance":"1"
200
"instance":"1"
200
"instance":"1"
200
"instance":"1"
200
```

4 次全部成功，都由 1 号回答。

**步骤 2**：看日志（实测）：

```bash
ubuntu@web01:~$ sudo grep -o 'ust=.*' /var/log/nginx/www.access.log | tail -4
ust=200
ust=502, 200
ust=200
ust=200
ubuntu@web01:~$ sudo grep -c 'connect() failed' /var/log/nginx/error.log
1
```

### 🔍 拆解

| 现象 | 原因 |
|---|---|
| 第 2 个请求的 `ust=502, 200` | 轮到 2 号，连不上（502）；nginx **自动换到 1 号重试**，1 号回答 200。访问者只看到 200 |
| 错误日志只有 1 条 `connect() failed` | 一次失败后，nginx 把 2 号标记为暂时不可用，默认 10 秒内不再往它那里分请求（`server` 的 `max_fails=1`、`fail_timeout=10s` 两个默认值） |

"自动换到 1 号重试"是 `proxy_next_upstream` 这条指令管的，默认值是 `error timeout`：连接出错或超时就换下一台。有一个例外：POST 这类可能改数据的请求，如果已经发给了后端、后端才出错，nginx 不会再换一台重发，免得同一笔数据提交两次；连接都没建立起来（像上面的 `connect() failed`）时，请求还没发出去，照样会换。

"标记为不可用"是**每个 worker 各记各的**（测试机有 8 个 worker）。所以 2 号停掉后，每个 worker 第一次轮到它时都会失败一次、再换 1 号，错误日志里最多会有 8 条 `connect() failed`。访问者始终拿到 200，只是这几次请求稍慢一点。想让所有 worker 共用同一份记录，要在 upstream 里加 `zone priceapi 64k;`，本教程不展开。

```mermaid
graph TB
    A["轮到 2 号"] --> B{"这个 worker 记得<br/>2 号不可用吗"}
    B -->|"记得（10 秒内失败过）"| C["直接交给 1 号"]
    B -->|"不记得"| D["去连 2 号"]
    D -->|"connect() failed"| E["记下：2 号不可用 10 秒<br/>这次请求换 1 号重试"]
    D -->|"连上了"| F["2 号回答"]
```

所以发布新版本时，可以**一份一份地**停下、更新、启动，接口始终有一份在回答。关键是**等 1 号真的能回答了，再动 2 号**，否则两份同时不可用：

```mermaid
graph TB
    A["停 1 号<br/>请求都去 2 号"] --> B["更新 /opt/priceapi 的文件"]
    B --> C["启动 1 号"]
    C --> D{"curl 5080<br/>返回 200 了吗"}
    D -->|"还没有"| E["等几秒再试"]
    E --> D
    D -->|"200"| F["重启 2 号<br/>这期间请求都去 1 号"]
```

```bash
ubuntu@web01:~$ sudo systemctl stop priceapi
（更新 /opt/priceapi 的文件，第 11 章"发布新版本"）
ubuntu@web01:~$ sudo systemctl start priceapi
ubuntu@web01:~$ until curl -s -o /dev/null http://127.0.0.1:5080/api/products; do sleep 1; done; echo "1 号已经能回答"
ubuntu@web01:~$ sudo systemctl restart priceapi2
```

第三行的意思是"一直执行 curl，直到它成功为止，每次失败等 1 秒"。`until 命令; do ...; done` 和 `while` 相反：条件**不成功**时重复。.NET 程序启动要一两秒，这一步不能省。

> ⚠️ 这个发布顺序未实机验证（测试环境没有 systemd）。两份程序共用同一个目录，更新文件的那一刻 2 号还在用旧文件运行，正常情况下不受影响；更稳妥的做法是两份程序各用一个目录。

---

## B.4 其他常用写法

| 写法 | 作用 |
|---|---|
| `server 127.0.0.1:5080 weight=3;` | 权重：这一台分到的请求是其他的 3 倍（机器性能不同时用） |
| `server 127.0.0.1:5081 backup;` | 备用：平时不用，其他的都不可用时才用 |
| `server 127.0.0.1:5081 max_fails=3 fail_timeout=30s;` | 30 秒内失败 3 次才标记为不可用，标记后 30 秒内不再使用 |
| upstream 里写 `least_conn;` | 不轮流，而是交给"当前正在处理的请求最少"的那一台 |
| upstream 里写 `ip_hash;` | 同一个 IP 总是交给同一台（程序把登录状态存在内存里时需要） |

> ⚠️ 本表的写法来自 nginx 官方文档 `ngx_http_upstream_module`，没有逐一实测。

---

## 什么时候不该用负载均衡

| 情况 | 原因 |
|---|---|
| 程序把数据或登录状态存在自己的内存里（像 PriceApi 这样） | 两份程序各有一份数据，用户这次看到的和下次看到的不一样。真实程序的数据要放在数据库里 |
| 只有一台服务器，想用它"防止服务器宕机" | 服务器本身停了，两份程序一起停。要防服务器故障，需要两台服务器，前面再有一个负载均衡（云服务商的负载均衡或另一台 nginx） |

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 测试时每次都是同一台（实测） | 每次 curl 是新连接，可能落在不同的 worker 上，各自从第一台开始轮 | 在一个连接里连续请求，或者请求次数多一些再看总体比例 |
| `"upstream" directive is not allowed here`（实测） | upstream 写在了 server 里 | 放到 `conf.d/*.conf` 或网站文件的最外层 |
| `proxy_pass http://priceapi/;` 以后接口全部 404（实测） | 末尾多了 `/`，和第 13 章一样会去掉 location 前缀 | 写成 `proxy_pass http://priceapi;` |
| 两份程序数据不一致 | 数据存在程序内存里 | 数据放数据库；登录状态用 Cookie 或分布式缓存 |
