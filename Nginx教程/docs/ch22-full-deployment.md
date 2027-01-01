# 第 22 章 综合实战：从零部署一个完整站点

> 第七部分"运维"的第 3 章，也是全书最后一章。

## 这一章解决什么问题

前面 21 章是一块一块学的，配置也是一章一章叠上去的。真正接到"把产品价格系统部署到新服务器"的任务时，你需要的是一份**从头到尾的步骤**：先做什么、后做什么、每一步做完怎样确认，最后用一张清单逐项检查。

这一章在一台**刚装好的 Ubuntu Server 26.04**上，把 React 页面、.NET 接口、HTTPS、日志、限流、维护页一次部署好，配置全部汇总成最终版本。每一步都注明是哪一章讲过的，忘了就回去看。最后给出一个检查脚本，16 项检查一条命令跑完。

本章没有新知识，是对全书的一次完整演练。

## 开始之前

- 一台新装的 Ubuntu Server 26.04，能 ssh 登录（第 2 章），已经配好密钥。
- 你的 Windows 电脑上有：
  - React 项目打包出的 `dist`（第 13 章版本，从 `/api/products` 读数据）；
  - PriceApi 发布出的 `publish`（第 21 章版本，含 Kestrel 上传限制）；
  - 仓库 [`code/ch22/`](../code/ch22/) 整个文件夹（全部配置文件和检查脚本），以及 [`code/ch19/errors/`](../code/ch19/errors/) 里的两个错误页。
- 域名用 `www.price.test`，证书用自签证书；正式上线时把这两处换掉（22.7 节）。

> 本章所有步骤在一个**新解包的** Ubuntu 26.04.1 根文件系统里从头执行过一遍，检查脚本 16 项全部通过。`systemctl`、`ufw` 的部分测试环境无法执行（第 3、11 章说明过），用等效命令代替或标注了未实机验证。

`code/ch22/` 里的文件：

| 文件 | 放到服务器的哪里 | 来自第几章 |
|---|---|---|
| `conf.d/log-format.conf` | `/etc/nginx/conf.d/` | 20 |
| `conf.d/gzip.conf` | `/etc/nginx/conf.d/` | 21 |
| `conf.d/ratelimit.conf` | `/etc/nginx/conf.d/` | 18 |
| `snippets/security-headers.conf` | `/etc/nginx/snippets/` | 17 |
| `sites-available/00-default` | `/etc/nginx/sites-available/` | 10、14 |
| `sites-available/price-web` | `/etc/nginx/sites-available/` | 全书汇总 |
| `priceapi.service` | `/etc/systemd/system/` | 11 |
| `check.sh` | `~/check.sh` | 本章 |

整个部署的顺序，每一步都依赖前一步：

```mermaid
graph TB
    A["22.1 上传文件<br/>deploy、dist、publish"] --> B["22.2 装 nginx 和 .NET 运行时<br/>开防火墙"]
    B --> C["22.3 部署 PriceApi<br/>systemd 服务，监听 127.0.0.1:5080"]
    C --> D["22.4 部署 React<br/>版本目录 + 软链接"]
    D --> E["22.5 证书和 nginx 配置<br/>nginx -t、reload"]
    E --> F{"22.6 check.sh<br/>全部通过吗"}
    F -->|"有失败"| G["按失败项回到对应的步骤"]
    F -->|"全部通过"| H["22.7 上线前检查清单"]
```

---

## 22.1 上传文件

**步骤 1**：在 Windows 上把要传的东西放在一起：

```text
D:\nginx-study\deploy-all
├── deploy        ← 仓库 code\ch22 整个复制过来，改名 deploy（里面的 answers 是练习答案，留着也没关系）
│   └── errors    ← 仓库 code\ch19\errors 的两个 html
├── dist          ← React 打包结果
└── publish       ← PriceApi 发布结果
```

**步骤 2**：上传（第 2 章）：

```powershell
PS D:\nginx-study\deploy-all> scp -r deploy dist publish ubuntu@192.168.1.50:~/
```

**步骤 3**：登录服务器确认（实测）：

```bash
ubuntu@web01:~$ tree -L 2 ~
/home/ubuntu
├── deploy
│   ├── answers
│   ├── check.sh
│   ├── conf.d
│   ├── errors
│   ├── priceapi.service
│   ├── sites-available
│   └── snippets
├── dist
│   ├── assets
│   └── index.html
└── publish
    ├── PriceApi
    ├── PriceApi.deps.json
    ├── PriceApi.dll
    ├── PriceApi.pdb
    ├── PriceApi.runtimeconfig.json
    ├── PriceApi.staticwebassets.endpoints.json
    ├── appsettings.json
    └── web.config

10 directories, 11 files
```

> 新装的系统要先 `sudo apt update` 更新软件列表，才能装软件。所以这一步之前先执行 `sudo apt update && sudo apt install -y tree`（22.2 节还会再 `apt update` 一次，没关系）。`-L 2` 只显示两层，`10 directories` 把最上面的 `/home/ubuntu` 也算进去了。

---

## 22.2 安装软件，开防火墙

**步骤 1**：安装 nginx 和 ASP.NET Core 运行时（第 3、11 章）：

```bash
ubuntu@web01:~$ sudo apt update
ubuntu@web01:~$ sudo apt install -y nginx aspnetcore-runtime-10.0
ubuntu@web01:~$ nginx -v
nginx version: nginx/1.28.3 (Ubuntu)
ubuntu@web01:~$ dotnet --list-runtimes
Microsoft.AspNetCore.App 10.0.16 [/usr/lib/dotnet/shared/Microsoft.AspNetCore.App]
Microsoft.NETCore.App 10.0.16 [/usr/lib/dotnet/shared/Microsoft.NETCore.App]
```

实测输出。

**步骤 2**：防火墙。**先放行 SSH**，再放行 80 和 443，最后开启（第 3、14 章）：

```bash
ubuntu@web01:~$ sudo ufw allow OpenSSH
ubuntu@web01:~$ sudo ufw allow 'Nginx Full'
ubuntu@web01:~$ sudo ufw enable
ubuntu@web01:~$ sudo ufw status
```

`status` 里应有 `OpenSSH` 和 `Nginx Full` 两条（各带一条 v6）。**不要**放行 5080。云服务器还要在安全组里放行 TCP 80、443。

> ⚠️ 本步骤在本章的端到端测试中未执行（第 3 章在独立网络里实测过同样的命令）。

---

## 22.3 部署 .NET 程序

（第 11 章）

```bash
ubuntu@web01:~$ sudo mkdir -p /opt/priceapi
ubuntu@web01:~$ sudo cp -r ~/publish/. /opt/priceapi/
ubuntu@web01:~$ sudo cp ~/deploy/priceapi.service /etc/systemd/system/
ubuntu@web01:~$ sudo systemctl daemon-reload
ubuntu@web01:~$ sudo systemctl enable --now priceapi
ubuntu@web01:~$ curl http://127.0.0.1:5080/api/products/1; echo
{"id":1,"code":"US-100","name":"便携超声主机","price":12800}
```

最后一行是实测输出（测试环境用第 11 章的方式以 www-data 直接启动程序代替 `systemctl`）。看不到这一行，先 `sudo journalctl -u priceapi -n 50`。

---

## 22.4 部署 React 页面：用"版本目录 + 软链接"

### 为什么换一种发布方式

第 9 章的发布方法是"清空 `/var/www/web`，再复制新文件"，中间有几秒网站是空的；新版本有问题时，旧文件已经删了，回不去。

更好的办法：每个版本放在自己的目录里，`/var/www/web` 只是一个**指向当前版本的软链接**（软链接是什么见第 4 章 4.4 节，第 7 章用 `ln -s` 建过）。

```mermaid
graph TB
    A["/var/www/web（软链接）"] -->|"现在指向"| B["/var/www/web-releases/20261211-1"]
    C["新版本复制到<br/>/var/www/web-releases/20261211-2"] -->|"ln -sfn 一瞬间切过去"| A
```

### 💻 动手

**步骤 1**：第一个版本（实测）：

```bash
ubuntu@web01:~$ sudo mkdir -p /var/www/web-releases/20261211-1
ubuntu@web01:~$ sudo cp -r ~/dist/. /var/www/web-releases/20261211-1/
ubuntu@web01:~$ sudo ln -sfn /var/www/web-releases/20261211-1 /var/www/web
ubuntu@web01:~$ ls -l /var/www
total 8
drwxr-xr-x 2 root root 4096 Dec 11 07:40 html
lrwxrwxrwx 1 root root   32 Dec 11 07:40 web -> /var/www/web-releases/20261211-1
drwxr-xr-x 3 root root 4096 Dec 11 07:40 web-releases
```

| `ln -sfn` 的参数 | 含义 |
|---|---|
| `-s` | 软链接（第 4、7 章） |
| `-f` | 已经有同名链接时替换它 |
| `-n` | 把已有的 `/var/www/web` 当作链接本身替换，而不是钻进它指向的目录里去建链接 |

nginx 的 `root /var/www/web;` 不用改，它会顺着软链接找到当前版本的文件。

**步骤 2**：错误页（第 19 章）：

```bash
ubuntu@web01:~$ sudo mkdir -p /var/www/errors
ubuntu@web01:~$ sudo cp ~/deploy/errors/*.html /var/www/errors/
```

### 以后的发布和回退

下面是实测的过程。发布第 2 个版本：先在 Windows 上改好代码、重新 `npm run build`，上传到服务器的 `~/dist2`（目标写一个还不存在的名字，scp 会把 `dist` 复制过去并改名为 `dist2`，不会变成 `~/dist/dist`，第 2 章 2.2 节）：

```powershell
PS D:\nginx-study\price-web> scp -r dist ubuntu@192.168.1.50:~/dist2
```

```bash
ubuntu@web01:~$ sudo mkdir -p /var/www/web-releases/20261211-2
ubuntu@web01:~$ sudo cp -r ~/dist2/. /var/www/web-releases/20261211-2/
ubuntu@web01:~$ sudo ln -sfn /var/www/web-releases/20261211-2 /var/www/web
ubuntu@web01:~$ rm -rf ~/dist2
```

切换前后，首页引用的 JS 文件名从 `index-CPfE80ey.js` 变成了 `index-dS15URyH.js`，**不需要 reload nginx**。

新版本有问题，回到上一个版本，只要一条命令：

```bash
ubuntu@web01:~$ sudo ln -sfn /var/www/web-releases/20261211-1 /var/www/web
```

实测首页立即又引用 `index-CPfE80ey.js`。旧版本目录留几个以便回退，太多了再手动删除最早的。

---

## 22.5 证书和 nginx 配置

**步骤 1**：生成自签证书（第 14 章，正式上线换成 22.7 节的 certbot）：

```bash
ubuntu@web01:~$ sudo openssl req -x509 -newkey rsa:2048 -nodes -days 365 -keyout /etc/ssl/private/price.test.key -out /etc/ssl/certs/price.test.crt -subj "/CN=www.price.test" -addext "subjectAltName=DNS:www.price.test"
```

**步骤 2**：放配置文件：

```bash
ubuntu@web01:~$ sudo cp ~/deploy/conf.d/*.conf /etc/nginx/conf.d/
ubuntu@web01:~$ sudo cp ~/deploy/snippets/security-headers.conf /etc/nginx/snippets/
ubuntu@web01:~$ sudo cp ~/deploy/sites-available/* /etc/nginx/sites-available/
```

**步骤 3**：隐藏版本号，这是唯一要改 `nginx.conf` 的地方（第 21 章）：

```bash
ubuntu@web01:~$ sudo cp /etc/nginx/nginx.conf ~/nginx.conf.orig
ubuntu@web01:~$ sudo sed -i 's|^\tserver_tokens build;|\tserver_tokens off;|' /etc/nginx/nginx.conf
```

**步骤 4**：停用默认站点，启用兜底站点和产品价格站点（第 7、10 章）：

```bash
ubuntu@web01:~$ sudo rm /etc/nginx/sites-enabled/default
ubuntu@web01:~$ sudo ln -s /etc/nginx/sites-available/00-default /etc/nginx/sites-enabled/
ubuntu@web01:~$ sudo ln -s /etc/nginx/sites-available/price-web /etc/nginx/sites-enabled/
ubuntu@web01:~$ ls /etc/nginx/sites-enabled /etc/nginx/conf.d
/etc/nginx/conf.d:
gzip.conf
log-format.conf
ratelimit.conf

/etc/nginx/sites-enabled:
00-default
price-web
```

实测输出。

**步骤 5**：检查、重新加载（第 6 章）：

```bash
ubuntu@web01:~$ sudo nginx -t
nginx: the configuration file /etc/nginx/nginx.conf syntax is ok
nginx: configuration file /etc/nginx/nginx.conf test is successful
ubuntu@web01:~$ sudo systemctl reload nginx
```

### 🔍 最终的站点配置

`/etc/nginx/sites-available/price-web`，每一段都注明了出处（仓库 [`code/ch22/sites-available/price-web`](../code/ch22/sites-available/price-web)）：

```nginx
# /etc/nginx/sites-available/price-web：产品价格系统，页面 + 接口 + HTTPS（第 22 章，全书配置汇总）

# ---------- 80：只负责跳转到 https ----------
server {
    listen 80;
    listen [::]:80;
    server_name www.price.test;
    return 301 https://$host$request_uri;                       # 第 14 章
}

# ---------- 443：真正干活 ----------
server {
    listen 443 ssl;
    listen [::]:443 ssl;
    http2 on;
    server_name www.price.test;

    ssl_certificate     /etc/ssl/certs/price.test.crt;          # 正式上线换成 certbot 申请的证书（第 14 章 14.4 节）
    ssl_certificate_key /etc/ssl/private/price.test.key;

    root /var/www/web;                                          # 指向当前版本的软链接（22.4 节）
    index index.html;

    access_log /var/log/nginx/www.access.log detail;            # 第 20 章

    # 维护开关：touch 这个文件进入维护，rm 退出（第 19 章）
    if (-f /var/www/errors/maintenance.on) {
        return 503;
    }
    error_page 503 @maintenance;
    error_page 404 /404.html;

    location @maintenance {
        root /var/www/errors;
        rewrite ^ /maintenance.html break;
        add_header Retry-After 1800 always;
        include snippets/security-headers.conf;             # 这里写了 add_header，要再 include 一次（第 17、19 章）
    }
    location = /404.html {
        root /var/www/errors;
        internal;
    }

    include snippets/security-headers.conf;                     # 第 17 章

    # ---------- 接口 ----------
    location /api/ {
        limit_req zone=api_rate burst=20 nodelay;               # 第 18 章
        limit_req_status 429;
        proxy_pass http://127.0.0.1:5080;                       # 第 12、13 章，末尾不加 /
        include proxy_params;
        error_page 502 504 = @api_down;                         # 第 19 章
    }

    location = /api/upload {                                    # 精确匹配，不继承 /api/ 里的设置，限流和错误页要再写一遍
        client_max_body_size 50m;                               # 第 21 章
        limit_req zone=api_rate burst=20 nodelay;               # 第 18 章
        limit_req_status 429;
        proxy_pass http://127.0.0.1:5080;
        include proxy_params;
        error_page 502 504 = @api_down;                         # 第 19 章
    }

    location @api_down {
        default_type application/json;
        return 502 '{"error":"服务暂时不可用，请稍后再试"}';
    }

    # ---------- React 页面 ----------
    location / {
        try_files $uri $uri/ /index.html;                       # 第 9 章：路由回退
        add_header Cache-Control "no-cache";                    # 第 21 章
        include snippets/security-headers.conf;
    }

    location /assets/ {
        try_files $uri =404;
        add_header Cache-Control "public, max-age=31536000, immutable";
        include snippets/security-headers.conf;
    }

    location ~ /\. {
        deny all;                                               # 第 8 章
    }
}
```

`burst` 从第 18 章的 10 调到了 20：React 页面打开时会同时发好几个接口请求，留足余量。

---

## 22.6 用检查脚本验收

### 💻 动手

**步骤 1**：复制检查脚本到家目录并运行：

```bash
ubuntu@web01:~$ cp ~/deploy/check.sh ~/check.sh
ubuntu@web01:~$ bash ~/check.sh
```

实测输出：

```text
通过  nginx 配置检查
通过  http 跳转到 https
通过  首页 200
通过  页面路由回退 200
通过  接口返回 JSON
通过  程序看到 https
通过  不存在的静态文件 404
通过  隐藏文件被拒绝
通过  安全响应头
通过  assets 也有安全响应头
通过  index.html 不长期缓存
通过  JS 启用 gzip
通过  Server 头只有 nginx
通过  版本号确实隐藏
通过  未知域名被拒绝
通过  后端只监听本机
共 16 项：通过 16，失败 0
```

> 测试环境里 `sudo` 不能提权（命令本来就以 root 执行），所以测试时放了一个直接执行后面命令的 `sudo` 替身。你在真实服务器上运行时，脚本里的 `sudo` 会正常询问密码。

**步骤 2**：看一下有问题时的样子。PriceApi 没有运行时（实测）：

```text
失败  接口返回 JSON：期望包含 ["code":"US-100"]，实际是 [{"error":"服务暂时不可用，请稍后再试"}]
失败  程序看到 https：期望包含 ["scheme":"https"]，实际是 [{"error":"服务暂时不可用，请稍后再试"}]
失败  后端只监听本机：期望包含 [127.0.0.1:5080]，实际是 []
共 16 项：通过 13，失败 3
```

实际值是 `@api_down` 返回的 JSON，一看就知道是后端没起来。nginx 自己没运行时，"未知域名被拒绝"这一项也会失败，实际值是 `curl退出码=7`（连不上），而 444 时是 `52`（连上了但没有回答），脚本靠这个区分两种情况（实测）。

> ⚠️ **如果你在 Windows 上用记事本改过 `check.sh` 再上传**，运行时会报一些看不懂的错误，实测是 `` /home/ubuntu/check.sh: line 33: syntax error: unexpected end of file from `{' command on line 14 ``（也常见 `$'\r': command not found`）。原因是 Windows 的换行是两个字符（CR LF），Linux 只认一个（LF），多出来的 `\r` 被 bash 当成了命令的一部分。在服务器上执行 `sed -i 's/\r$//' ~/check.sh` 去掉它，再运行。nginx 的配置文件不受影响，nginx 能识别两种换行。

### 🔍 检查脚本

仓库 [`code/ch22/check.sh`](../code/ch22/check.sh)：

```bash
#!/bin/bash
# ~/check.sh：上线后在服务器上执行，逐项检查（第 22 章）
# 用法：bash ~/check.sh            自签证书时，用服务器上的证书文件做验证
#       CA=system bash ~/check.sh  正式证书时，用系统自带的可信证书列表
DOMAIN=www.price.test
IP=127.0.0.1
OPT=(--resolve $DOMAIN:443:$IP --resolve $DOMAIN:80:$IP)
[ "$CA" = system ] || OPT+=(--cacert /etc/ssl/certs/price.test.crt)
pass=0; fail=0
check() {                       # check 说明 实际值 期望值（实际值里包含期望值就算通过）
    if [[ "$2" == *"$3"* ]]; then echo "通过  $1"; pass=$((pass+1)); else echo "失败  $1：期望包含 [$3]，实际是 [$2]"; fail=$((fail+1)); fi
}
h()  { curl -s -D - -o /dev/null "${OPT[@]}" "$@" | tr -d '\r'; }
c()  { curl -s -o /dev/null -w '%{http_code}' "${OPT[@]}" "$@"; }

check "nginx 配置检查"          "$(sudo nginx -t 2>&1)"                                  "test is successful"
check "http 跳转到 https"       "$(h http://$DOMAIN/about?x=1 | grep -i ^location)"      "https://$DOMAIN/about?x=1"
check "首页 200"                "$(c https://$DOMAIN/)"                                  "200"
check "页面路由回退 200"        "$(c https://$DOMAIN/products/2)"                        "200"
check "接口返回 JSON"           "$(curl -s "${OPT[@]}" https://$DOMAIN/api/products/1)"   '"code":"US-100"'
check "程序看到 https"          "$(curl -s "${OPT[@]}" https://$DOMAIN/api/whoami)"       '"scheme":"https"'
check "不存在的静态文件 404"    "$(c https://$DOMAIN/assets/nothing.js)"                 "404"
check "隐藏文件被拒绝"          "$(c https://$DOMAIN/.env)"                              "403"
check "安全响应头"              "$(h https://$DOMAIN/)"                                  "x-frame-options: SAMEORIGIN"
check "assets 也有安全响应头"   "$(h https://$DOMAIN/assets/$(ls /var/www/web/assets | grep '\.js$' | head -1))" "x-frame-options: SAMEORIGIN"
check "index.html 不长期缓存"   "$(h https://$DOMAIN/)"                                  "cache-control: no-cache"
check "JS 启用 gzip"            "$(h -H 'Accept-Encoding: gzip' https://$DOMAIN/assets/$(ls /var/www/web/assets | grep '\.js$' | head -1))" "content-encoding: gzip"
check "Server 头只有 nginx"     "$(h https://$DOMAIN/ | grep -i ^server)|"               "server: nginx|"   # 末尾加 | ：后面再跟 /1.28.3 就对不上
check "版本号确实隐藏"          "$(h https://$DOMAIN/ | grep -i ^server | grep -c '/')"  "0"
check "未知域名被拒绝"          "$(curl -s -o /dev/null -H 'Host: unknown.test' http://$IP/ ; echo "curl退出码=$?")" "curl退出码=52"   # 52：连上了但没有任何回答（444）；nginx 没运行时是 7
check "后端只监听本机"          "$(sudo ss -tlnp | grep ':5080 ')"                      "127.0.0.1:5080"
echo "共 $((pass+fail)) 项：通过 $pass，失败 $fail"
```

脚本在服务器上自己访问自己（`--resolve` 把域名指到 127.0.0.1），不依赖 DNS 和防火墙。它检查的是"nginx 和程序配对了没有"；"外面能不能访问"还要从 Windows 浏览器打开一次。

---

## 22.7 上线前检查清单

脚本查不到的事项，上线前逐条确认：

| # | 项目 | 怎么确认 | 第几章 |
|---|---|---|---|
| 1 | 能用密钥登录服务器，并且至少两台电脑能登录 | `ssh ubuntu@服务器` 不问密码 | 2 |
| 2 | 防火墙只开了 22、80、443 | `sudo ufw status` | 3、14 |
| 3 | 云服务器安全组只开了 22、80、443 | 云控制台 | 3 |
| 4 | 域名的 A 记录指向服务器公网 IP | Windows 上 `Resolve-DnsName 域名` | 10 |
| 5 | 正式证书已申请，自动续期演练通过 | `sudo certbot renew --dry-run` | 14 |
| 6 | 把配置和脚本里的 `www.price.test`、证书路径换成正式的 | `sudo grep -rn price.test /etc/nginx/` 没有剩余 | 14 |
| 7 | PriceApi 开机自启 | `systemctl is-enabled priceapi` 显示 `enabled` | 11 |
| 8 | nginx 开机自启 | `systemctl is-enabled nginx` 显示 `enabled` | 3 |
| 9 | 重启服务器后不用任何操作，网站和接口都正常 | `sudo reboot`，等两分钟再跑 `check.sh` | 3、11 |
| 10 | 外网用浏览器打开，没有证书警告，页面和数据正常 | 手机用流量（不连公司 Wi-Fi）打开 | 13、14 |
| 11 | 维护开关能用 | `touch` 后看到维护页，`rm` 后恢复 | 19 |
| 12 | 后端停掉时页面显示"读取失败"而不是白屏 | `sudo systemctl stop priceapi` 后刷新页面，再启动 | 19 |
| 13 | 日志有记录、有轮转 | `sudo tail /var/log/nginx/www.access.log`；`/etc/logrotate.d/nginx` 存在 | 20 |
| 14 | 配置文件都有备份 | `~/deploy` 留在服务器上，并且保存在你的电脑或代码仓库里 | 6 |

### 换成正式域名和证书

1. 把 `price-web`、`check.sh` 里的 `www.price.test` 换成你的域名；
2. 先把 `price-web` 的 443 那个 server 注释掉或暂时保留自签证书，确保 80 能访问；
3. `sudo certbot certonly --nginx -d 你的域名`（第 14 章 14.4 节）；
4. 把 `ssl_certificate`、`ssl_certificate_key` 换成 `/etc/letsencrypt/live/你的域名/fullchain.pem` 和 `privkey.pem`；
5. `sudo nginx -t`、reload，运行 `CA=system bash ~/check.sh`。

> ⚠️ 正式证书的申请和替换未实机验证，见第 14 章说明。

---

## 🧱 类比

| 概念 | 日常生活里的样子 |
|---|---|
| 版本目录 + 软链接 | 商场的展台：新一季的货在后面仓库摆好，开门前把"当前展台"的牌子一换就完成换季；卖得不好，再把牌子换回去 |
| 检查脚本 | 飞机起飞前的检查单：每一项都念一遍、打一个勾，不靠记忆 |

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| `ln -sfn` 后网站变成 404 | 软链接的目标写错，或者目标目录是空的（`cp` 时少了 `/.`） | `ls -l /var/www` 看箭头；`ls /var/www/web/` 看有没有 `index.html` |
| `ln -sf`（漏了 `-n`）以后，`/var/www/web-releases/20261211-1/` 里多了一个叫 `20261211-2` 的链接 | 没有 `-n` 时，`ln` 把已有的 `/var/www/web` 当成目录，钻进去建链接 | 用 `ln -sfn`（实测：漏了 `-n` 时 `/var/www/web` 仍指向旧版本，旧版本目录里多出一个 `20261211-2 -> ...` 的链接） |
| `check.sh` 里"接口返回 JSON"失败，实际值是 `服务暂时不可用`（实测） | PriceApi 没有运行 | `sudo systemctl status priceapi`、`journalctl -u priceapi` |
| `check.sh` 全部通过，外面却打不开 | 脚本是在服务器上自己访问自己，不经过防火墙、安全组和 DNS | 清单第 2–4、10 项 |
| 重启后接口 502 | PriceApi 没有 `enable` | `sudo systemctl enable --now priceapi` |
| 换正式证书后 `check.sh` 报证书错误 | 脚本默认用自签证书文件做验证 | `CA=system bash ~/check.sh` |

---

## 🎯 动手练习

**练习 1：完整演练一次发布**

把 React 页面的"关于"文字改成"第 3 版"，重新打包，按 22.4 节的方式发布为 `20261211-3`；确认无误后再回退到上一个版本。

验收标准：

- 发布后浏览器刷新 `/about` 看到"第 3 版"，`bash ~/check.sh` 全部通过；
- 回退后看到的是上一个版本的文字；
- 整个过程没有执行过 `nginx -s reload` 或 `systemctl reload nginx`。

**练习 2：给检查脚本加两项**

在 `check.sh` 里加两项检查：

1. 第 18 章的限流生效：连续快速请求 `/api/products` 40 次，至少有一个 429；
2. 维护开关不存在：`/var/www/errors/maintenance.on` 不存在（上线后忘了删这个文件，网站就一直在维护）。

验收标准：正常情况下 18 项全部通过（实测 `共 18 项：通过 18，失败 0`）；`sudo touch /var/www/errors/maintenance.on` 后再运行，维护那一项失败（其他依赖页面的项也会失败），`rm` 后恢复。

卡住了看文末参考答案。

---

## 📌 一句话总结

按顺序装软件、放程序、放页面、放配置、跑检查脚本，再对着清单把脚本查不到的确认一遍。

## 全书结束

到这里，你已经能在一台 Ubuntu 服务器上，用 nginx 托管 React 页面、反向代理 .NET 接口、配置 HTTPS，并且能读懂日志、排查常见问题。附录 A 是命令和配置速查，附录 B 介绍后端有多台时的负载均衡。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

思路：每个版本一个目录，切换只改软链接，nginx 每次请求都现读文件，所以不用 reload。

```powershell
PS D:\nginx-study\price-web> notepad src\App.tsx
PS D:\nginx-study\price-web> npm run build
PS D:\nginx-study\price-web> scp -r dist ubuntu@192.168.1.50:~/dist3
```

`App.tsx` 里改的一行：

```tsx
        <Route path="/about" element={<p>第 3 版</p>} />
```

`~/dist3`：目标写一个不存在的名字，scp 会把 `dist` 复制过去并改名为 `dist3`（第 2 章）。

```bash
ubuntu@web01:~$ readlink /var/www/web
/var/www/web-releases/20261211-2
ubuntu@web01:~$ sudo mkdir -p /var/www/web-releases/20261211-3
ubuntu@web01:~$ sudo cp -r ~/dist3/. /var/www/web-releases/20261211-3/
ubuntu@web01:~$ sudo ln -sfn /var/www/web-releases/20261211-3 /var/www/web
ubuntu@web01:~$ bash ~/check.sh | tail -1
ubuntu@web01:~$ sudo ln -sfn /var/www/web-releases/20261211-2 /var/www/web
```

先用 `readlink` 记下当前版本，回退时就知道回到哪里。

> ⚠️ 本题的 React 修改和打包未实测；发布、回退的命令和 22.4 节实测的相同。

### 练习 2

思路：限流检查在一个循环里发请求，用 `grep -c 429` 数有几个；维护检查用 `[ -f 文件 ]` 判断，输出一个能比较的字符串。

在 `check.sh` 最后一行 `echo "共 ..."` 之前加：

```bash
check "接口限流生效"            "$(for i in $(seq 40); do c https://$DOMAIN/api/products; echo; done | grep -c 429)" ""
check "维护开关已关闭"          "$([ -f /var/www/errors/maintenance.on ] && echo 维护中 || echo 已关闭)"  "已关闭"
```

> ❌ **上面这段是错误写法，不要照抄**，留着是为了说明错在哪。

第一项的期望值写空字符串不对：空字符串被任何值"包含"，永远通过。要判断"大于 0"，`check` 函数做不到。✅ 正确的写法是先算出个数，再转成"有429 / 没有429"来比较：

```bash
n429=$(for i in $(seq 40); do c https://$DOMAIN/api/products; echo; done | grep -c 429)
check "接口限流生效"            "$([ "$n429" -gt 0 ] && echo 有429 || echo 没有429)"         "有429"
```

`burst=20`，40 次快速请求里大约有一半会是 429。完整脚本 [`code/ch22/answers/check.sh`](../code/ch22/answers/check.sh)。
