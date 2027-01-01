# 附录 A 命令和配置速查

本附录汇总全书用到的命令、文件位置、指令和报错，方便查找。每一项后面注明了详细讲解在第几章。

---

## A.1 日常命令

### 连接、上传、安装（在 Windows 的 PowerShell 和服务器上）

| 命令 | 在哪执行 | 作用 | 章 |
|---|---|---|---|
| `ssh ubuntu@192.168.1.50` / `ssh web01` | Windows | 登录服务器 / 用 `~/.ssh/config` 里的别名登录 | 2 |
| `ssh web01 "命令"` | Windows | 不登录，直接让服务器执行一条命令 | 2 |
| `scp 文件 ubuntu@192.168.1.50:~/` | Windows | 上传文件到家目录 | 2 |
| `scp -r 文件夹 ubuntu@192.168.1.50:~/` | Windows | 上传整个文件夹。目标写上一级目录 `~/`，否则第二次会变成 `~/文件夹/文件夹` | 2 |
| `scp ubuntu@192.168.1.50:/路径/文件 .` | Windows | 下载到 Windows 的当前目录 | 2 |
| `ssh-keygen -t ed25519` | Windows | 生成密钥 | 2 |
| `sudo cp ~/文件 /etc/nginx/sites-available/名字` | 服务器 | 传到家目录后再用 sudo 放进系统目录 | 7 |
| `sudo apt update` / `sudo apt install -y 软件包` | 服务器 | 更新软件列表 / 安装 | 3 |
| `sudo ufw allow OpenSSH` → `sudo ufw allow 'Nginx Full'` → `sudo ufw enable` | 服务器 | 防火墙：**先放行 SSH 再开启** | 3、14 |
| `sudo ufw status` | 服务器 | 看防火墙放行了哪些 | 3 |

### nginx 本身

| 命令 | 作用 | 章 |
|---|---|---|
| `sudo nginx -t` | 检查配置，不影响正在运行的 nginx | 6 |
| `sudo nginx -T` | 检查并打印拼好的完整配置 | 6 |
| `sudo nginx -T 2>/dev/null \| grep -n 关键字` | 在完整配置里找某个设置写在哪 | 6 |
| `nginx -v` / `nginx -V` | 版本 / 编译参数（含配置文件位置） | 3、4 |
| `nginx -t -c ~/lab/xxx.conf` | 检查练习用的独立配置 | 5 |
| `nginx -c ~/lab/xxx.conf` / `... -s stop` | 启动 / 停止练习用的 nginx | 5 |

### 服务

| 命令 | 作用 | 章 |
|---|---|---|
| `sudo systemctl reload nginx` | 重新加载配置，不中断访问。**改完配置用它** | 3、6 |
| `sudo systemctl restart nginx` | 先停再启。配置有错时会起不来 | 3、6 |
| `sudo systemctl status nginx` | 看状态，按 `q` 退出 | 3 |
| `systemctl is-enabled nginx` / `is-active nginx` | 是否开机自启 / 是否在运行 | 3 |
| `sudo systemctl daemon-reload` | 新建或修改了服务文件后执行 | 11 |
| `sudo systemctl enable --now priceapi` | 设为开机自启并立即启动 | 11 |
| `sudo journalctl -u priceapi -n 50` / `-f` | 程序日志：最后 50 行 / 持续显示 | 11 |

### 站点

| 命令 | 作用 | 章 |
|---|---|---|
| `sudo ln -s /etc/nginx/sites-available/xxx /etc/nginx/sites-enabled/` | 启用站点（目标写完整路径） | 7 |
| `sudo rm /etc/nginx/sites-enabled/xxx` | 停用站点（配置文件还在） | 7 |
| `ls -l /etc/nginx/sites-enabled` | 看启用了哪些、各指向哪里 | 4、7 |
| `cp 文件 ~/nginx-backup/文件名.$(date +%Y%m%d-%H%M)` | 改之前备份（不要放在 `/etc/nginx` 里） | 6 |
| `sudo ln -sfn /var/www/web-releases/版本 /var/www/web` | 切换 React 的版本，不用 reload | 22 |

### 检查和排错

| 命令 | 作用 | 章 |
|---|---|---|
| `curl -sI 网址` | 只看响应头（HEAD 请求，PriceApi 不支持，会返回 405） | 3、15 |
| `curl -s -D - -o /dev/null 网址` | 发普通 GET，只看响应头 | 15、17 |
| `curl -s -o /dev/null -w '%{http_code}\n' 网址` | 只看状态码 | 6 |
| `curl -s -o /dev/null -w '%{http_code} %{redirect_url}\n' 网址` | 状态码和跳转目标 | 16 |
| `curl -H "Host: 域名" http://IP/` | 指定域名访问（不改 hosts） | 10 |
| `curl --resolve 域名:443:IP https://域名/` | 让 curl 把域名当作指向这个 IP | 10、14 |
| `curl --cacert 证书 https://...` / `-k` | 信任这张证书 / 不检查证书 | 14 |
| `curl -u 用户:密码 网址` | 基本认证 | 18 |
| `sudo tail -f /var/log/nginx/error.log` | 盯着错误日志 | 20 |
| `sudo awk '{print $9}' access.log \| sort \| uniq -c` | 统计状态码 | 20 |
| `sudo ss -tlnp \| grep -E ':80 \|:443 \|:5080 '` | 谁在监听这些端口 | 3、11 |
| `namei -l 路径` | 路径上每一层的权限（查 403） | 9 |
| `openssl x509 -in 证书 -noout -subject -dates -ext subjectAltName` | 证书的域名和有效期 | 14 |
| `openssl s_client -connect IP:443 -servername 域名 </dev/null 2>/dev/null \| openssl x509 -noout -dates` | 网站正在用的证书的有效期 | 14 |

---

## A.2 文件位置

| 位置 | 内容 | 章 |
|---|---|---|
| `/etc/nginx/nginx.conf` | 主配置。全书只改过 `server_tokens` 一行 | 4、21 |
| `/usr/lib/systemd/system/nginx.service` | nginx 的服务文件（`systemctl` 按它启动、reload） | 3、6 |
| `/etc/nginx/sites-available/` | 每个网站一个文件 | 4、7 |
| `/etc/nginx/sites-enabled/` | 启用的网站（软链接）。**不要放备份文件** | 4 |
| `/etc/nginx/conf.d/*.conf` | 对所有网站生效的设置（`http` 层） | 4 |
| `/etc/nginx/snippets/` | 配置片段 | 17 |
| `/etc/nginx/proxy_params` | 反向代理的四个请求头 | 12 |
| `/etc/nginx/mime.types` | 扩展名和文件类型对照表 | 4 |
| `/var/www/` | 网站文件 | 9 |
| `/var/log/nginx/` | 日志；`/etc/logrotate.d/nginx` 负责轮转 | 20 |
| `/etc/ssl/certs/`、`/etc/ssl/private/` | 自签证书和私钥 | 14 |
| `/etc/letsencrypt/live/域名/` | certbot 申请的证书 | 14 |
| `/opt/priceapi/` | .NET 程序 | 11 |
| `/etc/systemd/system/priceapi.service` | 程序的服务文件 | 11 |

---

## A.3 常用指令：能写在哪层、默认值

"能写在哪"和"默认值"取自 nginx 官方文档 `https://nginx.org/en/docs/` 每条指令说明里的 `Context:` 和 `Default:`。默认值里的相对路径（`html`、`logs/...`）是相对于编译时的安装前缀，Ubuntu 的软件包是 `/usr/share/nginx`（第 5 章 5.3 节用 `nginx -V` 查过），另外 Ubuntu 编译时把访问日志的默认位置改成了 `/var/log/nginx/access.log`。Ubuntu 自带的 `nginx.conf` 和默认站点把这些都明确写出来了，所以平时碰不到官方的默认值。

| 指令 | 能写在哪 | 默认值 | 作用 | 章 |
|---|---|---|---|---|
| `include` | 任何地方 | — | 把文件拼进来 | 4 |
| `pid` | main | `logs/nginx.pid`（Ubuntu：`/run/nginx.pid`） | master 进程号写在哪个文件 | 4、5 |
| `events` | main | — | 连接处理的设置，里面一般只写 `worker_connections` | 4、5 |
| `server` | http | — | 一个网站 | 7 |
| `listen` | server | `*:80`（以普通用户运行时是 `*:8000`） | 监听端口；`default_server`、`ssl` | 7、14 |
| `server_name` | server | `""` | 网站域名 | 7、10 |
| `root` | http、server、location | `html`（Ubuntu：`/usr/share/nginx/html`） | 网站根目录 | 7 |
| `default_type` | http、server、location | `text/plain`（Ubuntu 的 `nginx.conf` 写的是 `application/octet-stream`） | `mime.types` 里查不到的扩展名用什么类型；`return` 文字时常在 location 里写 `text/plain` | 4、8 |
| `alias` | location | — | 替换 location 前缀的目录 | 9 |
| `index` | http、server、location | `index.html` | 访问目录时找的文件 | 7 |
| `location` | server、location | — | 按网址分开处理 | 8 |
| `try_files` | server、location | — | 依次尝试，最后一项兜底 | 8、9 |
| `autoindex` | http、server、location | `off` | 列出目录里的文件 | 8 |
| `return` | server、location、if | — | 直接回答或跳转 | 8、16 |
| `rewrite` | server、location、if | — | 用正则改写网址 | 16 |
| `error_page` | http、server、location、location 里的 if | — | 自定义错误页 | 19 |
| `internal` | location | — | 只允许内部跳转进来 | 19 |
| `set` | server、location、if | — | 自定义变量 | 15 |
| `map` | http | — | 按条件给变量取值 | 15 |
| `if` | server、location | — | 条件判断。location 里只写 `return` | 19 |
| `proxy_pass` | location、location 里的 if | — | 转给后端 | 12 |
| `proxy_set_header` | http、server、location | `Host $proxy_host`、`Connection close` | 转发时的请求头。**里层写了外层整组失效** | 12、17 |
| `proxy_read_timeout` | http、server、location | `60s` | 等后端回答多久 | 21 |
| `add_header` | http、server、location、location 里的 if | — | 加响应头。**里层写了外层整组失效**；默认只在状态码是 200、201、204、206、301、302、303、304、307、308 时才加，写上 `always` 才对所有状态码（包括 404、500）都加 | 15、17 |
| `expires` | http、server、location、location 里的 if | `off` | 缓存时间 | 21 |
| `client_max_body_size` | http、server、location | `1m` | 请求内容最大多少，超出 413 | 21 |
| `gzip` | http、server、location、location 里的 if | `off`（Ubuntu 的 `nginx.conf` 打开了） | 压缩 | 21 |
| `gzip_types` | http、server、location | `text/html` | 压缩哪些类型 | 21 |
| `gzip_min_length` | http、server、location | `20` | 小于这个字节数的不压缩（要靠响应里的 `Content-Length` 判断） | 21 |
| `gzip_comp_level` | http、server、location | `1` | 压缩程度 1–9 | 21 |
| `gzip_vary` | http、server、location | `off` | 加 `Vary: Accept-Encoding` 响应头 | 21 |
| `gzip_proxied` | http、server、location | `off` | 经过代理转来的请求要不要压缩 | 21 |
| `access_log` | http、server、location 等 | `logs/access.log combined`（Ubuntu：`/var/log/nginx/access.log`） | 访问日志；`off` 关闭。**里层写了外层的不再生效** | 20 |
| `log_format` | http | `combined` | 定义日志格式 | 20 |
| `error_log` | main、http、server、location 等 | `logs/error.log error`（Ubuntu 编译时改成了输出到屏幕，`nginx.conf` 里写了 `/var/log/nginx/error.log`） | 错误日志 | 20 |
| `allow` / `deny` | http、server、location | — | 按 IP 放行 / 拒绝，从上往下第一条生效。**里层写了外层的不再生效** | 18 |
| `satisfy` | http、server、location | `all` | IP 规则和密码都要满足，还是满足一个 | 18 |
| `auth_basic` / `auth_basic_user_file` | http、server、location | `off` / — | 用户名密码 | 18 |
| `limit_req_zone` / `limit_conn_zone` | http | — | 定义限流计数器 | 18 |
| `limit_req` / `limit_conn` | http、server、location | — | 使用限流计数器 | 18 |
| `limit_req_status` / `limit_conn_status` | http、server、location | `503` | 被限流时的状态码 | 18 |
| `ssl_certificate` / `ssl_certificate_key` | http、server | — | 证书和私钥 | 14 |
| `ssl_reject_handshake` | http、server | `off` | 不认识的域名在握手时拒绝 | 14 |
| `http2` | http、server | `off` | 允许 HTTP/2 | 14 |
| `server_tokens` | http、server、location | `on`（Ubuntu 的 `nginx.conf` 写的是 `build`） | 是否显示版本号 | 21 |
| `upstream` | http | — | 一组后端 | 附录 B |
| `proxy_next_upstream` | http、server、location | `error timeout` | 一个后端出错或超时时，换下一个后端重试 | 附录 B |

> 表格只列出了本教程用到的上下文，部分指令还能写在 `limit_except` 等本教程没用到的地方。⚠️ 本表是按官方文档整理的，书中实际用到的位置都实测过，没用到的位置没有逐一实测。

---

## A.4 常用变量

| 变量 | 例子 | 章 |
|---|---|---|
| `$host` | `www.price.test`（小写、不带端口） | 15 |
| `$uri` | `/products/list.html`（解码、整理过，不带参数） | 15 |
| `$request_uri` | `/products/list.html?id=7`（原样，带参数） | 15 |
| `$args` / `$arg_名字` / `$is_args` | `id=7` / `7` / `?` | 15、16 |
| `$remote_addr` | 来访 IP | 12、15 |
| `$scheme` | `http` / `https` | 12、14 |
| `$http_请求头` | `$http_user_agent`、`$http_referer` | 15 |
| `$request_id` | 32 位十六进制的请求编号 | 15、20 |
| `$request_time` / `$upstream_response_time` / `$upstream_status` | 总耗时 / 后端耗时 / 后端状态码 | 20 |
| `$proxy_add_x_forwarded_for` | 原来的 X-Forwarded-For 后面加上 `$remote_addr` | 12 |

---

## A.5 配置片段

### 静态网站

```nginx
server {
    listen 80;
    server_name docs.example.com;
    root /var/www/docs;
    index index.html;
    location / {
        try_files $uri $uri.html $uri/ =404;
    }
    location ~ /\. {
        deny all;
    }
}
```

### React 单页面 + 接口

```nginx
    location /api/ {
        proxy_pass http://127.0.0.1:5080;      # 末尾不加 /
        include proxy_params;
    }
    location / {
        try_files $uri $uri/ /index.html;
    }
    location /assets/ {
        try_files $uri =404;
    }
```

### http 跳转 https

```nginx
server {
    listen 80;
    server_name www.example.com;
    return 301 https://$host$request_uri;
}
```

### 兜底站点

```nginx
server {
    listen 80 default_server;
    server_name _;
    return 444;
}
server {
    listen 443 ssl default_server;
    server_name _;
    ssl_reject_handshake on;
}
```

完整的、组合在一起的版本见第 22 章。

---

## A.6 报错速查

### nginx -t 的报错

| 报错 | 原因 | 章 |
|---|---|---|
| `invalid parameter "下一条指令"` | 上一行漏了分号 | 5 |
| `directive "xxx" is not terminated by ";"` | 漏分号，下一行是块的开头 | 5 |
| `unknown directive "xxx"` | 指令名拼错；或者文件开头有 BOM | 5 |
| `"xxx" directive is not allowed here` | 写错了层 | 5、15、17 |
| `unexpected end of file, expecting "}"` | 少了 `}` | 5 |
| `invalid number of arguments in "xxx" directive` | 参数个数不对 | 5 |
| `"xxx" directive is duplicate` | 同一层的单值指令写了两次 | 21 |
| `a duplicate default server for 0.0.0.0:80` | 两个站点都写了 `default_server`；或 sites-enabled 里有备份文件 | 4、7 |
| `conflicting server name "xxx" ... ignored`（警告） | 两个站点写了同一个域名 | 10 |
| `could not build server_names_hash` | 域名太长 | 10 |
| `host not found in "8080；"` | 中文全角分号 | 5 |
| `invalid variable name` / `unknown "xxx" variable` | 文字里的 `$` 后面不是合法变量；变量名拼错；两个变量紧挨着没用 `{}` | 8、15、19 |
| `invalid URL prefix` | `proxy_pass` 漏了 `http://` | 12 |
| `open() "...sites-enabled/xxx" failed (2: No such file or directory)` | 软链接指向的文件不存在 | 7 |
| `... (40: Too many levels of symbolic links)` | 软链接用了相对路径 | 7 |
| `cannot load certificate` | 证书路径写错 | 14 |
| `key values mismatch` | 证书和私钥不是一对 | 14 |
| `zero size shared memory zone "xxx"` | 限流 zone 名字没有定义 | 18 |
| `unknown log format "xxx"` | 日志格式名没有定义 | 20 |

### 运行时的错误日志

见第 20 章 20.3 节的"常见状态码速查"表。
