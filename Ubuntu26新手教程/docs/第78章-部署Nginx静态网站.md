# 第 78 章 部署一个网站：用 Nginx 发布静态页面

> 所属部分：第十一部分 定时任务和综合实战　·　预计用时：120 分钟（阅读 70 分钟 + 动手 50 分钟）

## 这一章学什么

本章把前面的软件、服务、权限、端口、防火墙和日志知识串起来，部署一个只有 HTML 和 CSS 的静态网站。你会分别从配置、进程、端口、HTTP 和 Windows 浏览器验收，而不是看到一次页面就认为全部完成。

- 用 apt 安装 Nginx，认识 Ubuntu 的站点目录和配置结构。
- 创建独立站点目录与 server block，理解 `listen`、`server_name`、`root` 和 `index`。
- 先 `nginx -t`，再安全地 reload。
- 用 `ss`、`curl`、访问日志和错误日志验收。
- 从 Windows 浏览器访问 WSL 中的网站，并分层排查失败。
- 区分 403、404、connection refused 和 timeout。

## 开始之前

- 已完成第 32–36、45、47、62–66、72、74–76 章。
- 本章在 Ubuntu 26.04.1 官方 rootfs 中使用 Nginx `1.28.3-2ubuntu1.16` 的真实二进制实测：配置语法、回环高端口监听、HTTP 200、404、响应头和访问日志。
- 写作沙箱不能为软件包脚本切换完整的系统用户/组，所以用官方 apt 下载的 deb 解出相同二进制完成隔离测试。普通 WSL 中的 `sudo apt install nginx` 与 systemd 服务启停为 ⚠ 未实机验证。
- 写作环境没有 Windows 浏览器、真实 WSL localhost 转发、Windows/Hyper-V 防火墙，因此 Windows 端访问全部标为 ⚠ 未实机验证。
- 实测只绑定 `127.0.0.1:18078`，结束后停止进程；没有占用宿主 80 端口或修改宿主防火墙。

---

## 78.1 一次网站访问经过哪些层

![静态网站部署链路](images/ch78-01-部署链路.png)

*图 78-1　浏览器、网络、Nginx 和文件都要分别验收*

浏览器访问 `http://localhost/` 时，大致发生：

1. 浏览器确定目标地址和 TCP 80 端口。
2. Windows/WSL 网络把连接送到 Ubuntu。
3. Nginx 的监听套接字接受连接。
4. Nginx 根据请求的 Host 和路径选择 server block。
5. Nginx 读取静态文件，生成 HTTP 响应。
6. 浏览器按状态码、响应头和正文显示页面。

静态网站没有应用服务器和数据库，适合第一次完整部署。

## 78.2 为什么选择 Nginx

Nginx 是 Web 服务器，也能做反向代理。本章只用最小静态文件功能：

- 接受 HTTP 请求。
- 把 URL 路径映射到磁盘文件。
- 返回状态码、响应头和正文。
- 记录访问和错误日志。

本章不配置公网域名、HTTPS、PHP 或数据库。生产公网网站必须在后续设计中补充 TLS、更新、备份、监控和最小开放范围。

## 78.3 安装前检查

执行位置：Ubuntu。

```bash
apt-cache policy nginx
```

本章环境实测候选版本：

```text
nginx:
  Installed: (none)
  Candidate: 1.28.3-2ubuntu1.16
```

先更新软件索引，再安装：

```bash
sudo apt update
sudo apt install nginx
```

- `apt update`：下载软件包索引，不升级已装软件。
- `apt install nginx`：安装 Nginx 和依赖；确认清单后输入 `Y`。
- 不要从不明网站下载一个同名可执行文件代替仓库包。

安装后：

```bash
nginx -v
dpkg -s nginx | grep -E '^(Status|Version):'
```

本章二进制实测：

```text
nginx version: nginx/1.28.3 (Ubuntu)
```

**看到什么算做对**：包状态是 `install ok installed`，版本来自当前 Ubuntu 软件源。

## 78.4 启动并检查服务

真实 WSL systemd 中执行（⚠ 未实机验证）：

```bash
sudo systemctl enable --now nginx
systemctl status nginx --no-pager
```

- `enable`：设置开机启动。
- `--now`：同时立即启动。
- `status`：看 active 状态、主进程和最近日志。

再查事实：

```bash
sudo ss -ltnp 'sport = :80'
curl -I http://127.0.0.1/
```

预期关键内容：

```text
LISTEN ... 0.0.0.0:80 ... nginx
HTTP/1.1 200 OK
Server: nginx/1.28.3
```

具体监听可能同时有 IPv4 和 IPv6。`curl -I` 只请求响应头；最终还要请求正文。

## 78.5 Ubuntu 的 Nginx 配置结构

常见路径：

| 路径 | 用途 |
|---|---|
| `/etc/nginx/nginx.conf` | 顶层配置，包含其他目录 |
| `/etc/nginx/sites-available/` | 保存站点配置草稿 |
| `/etc/nginx/sites-enabled/` | 指向已启用站点的符号链接 |
| `/var/www/html/` | 默认静态站点目录 |
| `/var/log/nginx/access.log` | 访问日志 |
| `/var/log/nginx/error.log` | 错误日志 |

先读包含关系：

```bash
grep -n 'include' /etc/nginx/nginx.conf
ls -l /etc/nginx/sites-enabled/
```

不要直接把所有站点都堆进 `nginx.conf`。独立 server block 更容易启停和回滚。

## 78.6 创建独立站点目录

本章使用 `/var/www/lab-site`：

```bash
sudo mkdir -p /var/www/lab-site
sudo nano /var/www/lab-site/index.html
```

写入：

```html
<!doctype html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <title>我的 Ubuntu 网站</title>
  <style>
    body { max-width: 720px; margin: 80px auto; font-family: sans-serif; }
    h1 { color: #e95420; }
  </style>
</head>
<body>
  <h1>网站部署成功</h1>
  <p>这份页面由 Ubuntu 26.04 上的 Nginx 提供。</p>
</body>
</html>
```

设置保守权限：

```bash
sudo chown -R root:root /var/www/lab-site
sudo find /var/www/lab-site -type d -exec chmod 755 {} +
sudo find /var/www/lab-site -type f -exec chmod 644 {} +
namei -l /var/www/lab-site/index.html
```

Nginx worker 通常以 `www-data` 运行。读取文件需要文件有 `r`，走过每一级目录需要目录有 `x`。静态内容不需要让 `www-data` 可写。

**看到什么算做对**：`index.html` 为 `-rw-r--r--`，路径上的目录至少允许 Nginx 穿过。

## 78.7 写一个 server block

```bash
sudo nano /etc/nginx/sites-available/lab-site
```

写入：

```nginx
server {
    listen 80;
    listen [::]:80;

    server_name _;

    root /var/www/lab-site;
    index index.html;

    location / {
        try_files $uri $uri/ =404;
    }
}
```

每项含义：

- `listen 80`：在 IPv4 TCP 80 接收请求。
- `listen [::]:80`：在 IPv6 TCP 80 接收请求。
- `server_name _`：本练习作为兜底名称；它不是安全边界。
- `root`：把请求路径拼到哪个目录。
- `index`：请求目录时尝试哪个首页。
- `try_files $uri $uri/ =404`：按文件、目录查找，都没有就明确返回 404。

每条指令末尾必须有分号。大括号必须成对。

## 78.8 URL 怎样对应文件

![请求映射到静态文件](images/ch78-02-请求到文件.png)

*图 78-2　root 与 URI 组合得到文件路径，权限和存在性决定结果*

在上述配置下：

| URL | 尝试的文件 |
|---|---|
| `/` | `/var/www/lab-site/index.html` |
| `/style.css` | `/var/www/lab-site/style.css` |
| `/docs/` | `/var/www/lab-site/docs/index.html` |
| `/missing` | 不存在，返回 404 |

反例：把 `root` 错写成具体文件 `/var/www/lab-site/index.html`。`root` 应该是目录。

## 78.9 启用站点前先检查

创建相对符号链接：

```bash
sudo ln -s ../sites-available/lab-site \
  /etc/nginx/sites-enabled/lab-site
```

先保留默认站点也可以，但两个兜底站点可能让请求落到意外配置。确认本章站点正常后再处理默认链接：

```bash
ls -l /etc/nginx/sites-enabled/
sudo nginx -t
```

本章实测输出：

```text
nginx: the configuration file /tmp/ch78-nginx.conf syntax is ok
nginx: configuration file /tmp/ch78-nginx.conf test is successful
```

实测使用隔离配置路径，正常安装时会显示 `/etc/nginx/nginx.conf`。

**看到什么算做对**：两行都成功，命令退出码为 0。失败时不要 reload。

## 78.10 reload，不要随意中断连接

配置检查成功后（⚠ systemd 操作未实机验证）：

```bash
sudo systemctl reload nginx
systemctl status nginx --no-pager
```

reload 让 Nginx 读取新配置，通常让旧 worker 完成已有连接；restart 会停止后再启动，影响更大。

如果 reload 失败：

```bash
sudo journalctl -u nginx -n 30 --no-pager
sudo tail -n 30 /var/log/nginx/error.log
```

不要用 `nginx -s reload` 和 systemctl 混着管理，除非你明确知道 master PID 和 service 设计。

## 78.11 在 Ubuntu 内完成第一轮验收

```bash
curl -v http://127.0.0.1/
curl -sS -o /dev/null -w '%{http_code}\n' \
  http://127.0.0.1/missing
sudo tail -n 5 /var/log/nginx/access.log
```

本章在 `127.0.0.1:18078` 隔离实测首页：

```text
HTTP/1.1 200 OK
Server: nginx/1.28.3
Content-Type: text/html
Content-Length: 90
<h1>网站部署成功</h1>
```

不存在的路径实测：

```text
missing status: 404
```

访问日志实测：

```text
127.0.0.1 - - [01/Jan/2027:11:24:18 +0000] "GET / HTTP/1.1" 200 90 "-" "curl/8.18.0"
127.0.0.1 - - [01/Jan/2027:11:24:18 +0000] "GET /missing HTTP/1.1" 404 153 "-" "curl/8.18.0"
```

**看到什么算做对**：首页状态 200、正文包含唯一标记、缺失页面是 404，访问日志中的路径和状态一致。

## 78.12 为什么只测 localhost 不够

localhost 只证明：

- Nginx 进程在同一网络命名空间可达。
- 本机回环路径正常。
- 配置和文件至少对本次请求正常。

它没有证明：

- 服务监听外部地址。
- Windows 到 WSL 转发正常。
- Windows/Hyper-V/Linux 防火墙允许。
- 其他设备或公网可达。

所以要从真实使用端继续测试。

## 78.13 从 Windows 浏览器访问 WSL

![Windows到WSL网站的访问路径](images/ch78-03-WSL访问路径.png)

*图 78-3　先让 WSL 内部成功，再扩展到 Windows localhost 和各层防火墙*

以下均为 ⚠ 未实机验证。

在 Windows 浏览器地址栏输入：

```text
http://localhost/
```

不要输入 `0.0.0.0`。它是服务端监听含义，不是客户端目标地址。

在 PowerShell 做可记录的测试：

```powershell
Test-NetConnection -ComputerName localhost -Port 80
curl.exe -v http://localhost/
```

预期：

```text
TcpTestSucceeded : True
```

浏览器应显示“网站部署成功”。按 `Ctrl+F5` 强制刷新，避免旧缓存掩盖新内容。

## 78.14 localhost 不通时用 WSL IP 交叉测试

WSL 中：

```bash
hostname -I
ip -br address
```

Windows PowerShell：

```powershell
wsl hostname -I
curl.exe -v http://WSL地址/
```

WSL NAT 地址可能在重启后变化，不应硬编码成长期书签。直接 IP 能通而 localhost 不通，线索指向 localhost 转发或 Windows/WSL 网络模式；两者都不通则继续查监听和防火墙。

在 mirrored 模式下行为与 NAT 模式不同，按第 62、75、76 章核对实际配置。

## 78.15 检查监听范围

```bash
sudo ss -ltnp 'sport = :80'
```

常见结果：

- `127.0.0.1:80`：仅 WSL 内回环。
- `0.0.0.0:80`：所有本机 IPv4 地址。
- `[::]:80`：所有 IPv6 地址；是否兼容 IPv4 取决于设置。

Nginx server block 中 `listen 80` 常表示所有 IPv4 本地地址。不要为了排错盲目扩大监听。若网站只供本机用，绑定回环更小；若需 Windows 转发或局域网访问，必须结合目标模式和安全要求设计。

## 78.16 防火墙只开放需要的来源

先看状态：

```bash
sudo ufw status verbose
```

如果 ufw 已启用并确实拦截，可按实际来源添加最小规则。例如仅示意允许某管理网段：

```bash
sudo ufw allow from 192.0.2.0/24 to any port 80 proto tcp
```

`192.0.2.0/24` 是文档示例网段，不能照抄到真实网络。先按第 72 章确认自己的来源地址。

Windows、Hyper-V 防火墙和公司安全软件属于另一层。Linux ufw 允许不代表 Windows 层一定允许。不要把关闭全部防火墙作为长期修复。

## 78.17 403、404 和网络错误怎样区分

| 现象 | 到了哪一层 | 优先检查 |
|---|---|---|
| HTTP 403 | 已到 Nginx | 目录穿越权限、文件读取权限、index、规则 |
| HTTP 404 | 已到 Nginx | URL、root、文件名大小写、try_files |
| Connection refused | TCP 被主动拒绝 | 服务状态、监听地址/端口、reject |
| Connection timed out | 没有及时有效回应 | 路由、drop、防火墙、回程、目标离线 |
| 显示默认欢迎页 | 到了某个 Nginx server | server block 选择、默认站点、Host |

HTTP 状态码证明 TCP 和 HTTP 已经工作到服务器，不能把 404 当成“网络不通”。

## 78.18 403 的权限定位

```bash
namei -l /var/www/lab-site/index.html
sudo -u www-data test -r /var/www/lab-site/index.html
echo $?
sudo tail -n 20 /var/log/nginx/error.log
```

- `namei -l`：逐级显示路径组件和权限。
- `sudo -u www-data`：以 worker 身份测试读取。
- 退出码 0 表示可读。

反例是 `chmod -R 777 /var/www`。它让所有本机用户可写，扩大篡改风险。静态站点通常目录 755、文件 644 已足够；敏感部署应结合专用组进一步收紧。

## 78.19 404 和默认欢迎页定位

```bash
curl -v -H 'Host: lab.example' http://127.0.0.1/
sudo nginx -T | less
```

- `-H 'Host: ...'`：测试指定 HTTP Host 如何选 server。
- `nginx -T`：先检查，再打印完整合并配置；输出可能很长，也可能含内部域名，分享前脱敏。

核对：

1. 请求的 Host 是否匹配 `server_name`。
2. 实际命中的 server block 是否是本章站点。
3. `root + URI` 得到的路径是否存在。
4. Linux 文件名大小写是否完全一致。

## 78.20 安全更新页面

先写临时文件，再原子替换：

```bash
sudo cp /var/www/lab-site/index.html \
  /var/www/lab-site/index.html.bak
nano /tmp/index.html.new
sudo install -o root -g root -m 0644 \
  /tmp/index.html.new /var/www/lab-site/index.html
curl -sS http://127.0.0.1/ | grep '网站部署成功'
```

`install` 在这里复制文件并同时设置属主、属组和权限。静态文件变更不需要 reload Nginx；只有配置变更才需要 `nginx -t` 和 reload。

若验收失败：

```bash
sudo cp /var/www/lab-site/index.html.bak \
  /var/www/lab-site/index.html
```

## 78.21 完整验收清单

![网站部署验收证据](images/ch78-04-验收证据.png)

*图 78-4　配置、服务、监听和 HTTP 四类证据缺一不可*

```bash
sudo nginx -t
systemctl is-active nginx
sudo ss -ltnp 'sport = :80'
curl -sS -D - http://127.0.0.1/ -o /tmp/lab-body
grep -F '网站部署成功' /tmp/lab-body
sudo tail -n 5 /var/log/nginx/access.log
```

再从 Windows 执行 `curl.exe` 并打开浏览器。每次复测都使用原始地址、端口和 Host。

## 78.22 清理练习站点

先禁用，不立刻删内容（⚠ systemd 未实机验证）：

```bash
sudo rm /etc/nginx/sites-enabled/lab-site
sudo nginx -t
sudo systemctl reload nginx
```

确认不再服务后，若确定不需要：

```bash
sudo rm /etc/nginx/sites-available/lab-site
sudo rm -r /var/www/lab-site
```

删除不可逆。先备份自己写的 HTML，并逐个核对路径；不要使用模糊通配符。

---

## ⚠ 常见问题

### 问题 1：安装后浏览器仍显示默认欢迎页

**现象**：Nginx 正常，页面却不是自己写的内容。

**原因**：默认站点仍被选中，本章站点链接没启用，或 Host 没匹配预期 server block。

**处理步骤**：查 `sites-enabled` 链接；运行 `nginx -T`；用 curl 指定 Host；确认 server_name 与 default_server；改一项后 `nginx -t` 并 reload。

**怎样算处理好**：原始 URL 返回本章唯一正文标记，访问日志命中预期站点。

**怎样预防**：每个站点设置明确名称；上线清单记录默认站点；用唯一内容做自动验收。

### 问题 2：配置改坏后 Nginx 起不来

**现象**：reload/restart 失败，日志提示缺少分号、未知指令或端口冲突。

**原因**：修改后没有先做语法检查，或同时启用了冲突的 listen 配置。

**处理步骤**：运行 `sudo nginx -t` 读取文件和行号；查看 journal/error.log；与备份 diff；修正后再次检查；只在成功后 reload。

**怎样算处理好**：`nginx -t` 两行成功，service active，原请求返回 200。

**怎样预防**：配置四步法：备份、编辑、检查、reload；不要直接 restart 试错。

### 问题 3：返回 403，于是把目录改成 777

**现象**：页面可能出现，但站点文件对所有本机用户可写。

**原因**：没有区分目录的穿越权限和文件读取权限，用过宽权限掩盖根因。

**处理步骤**：立即移除公共写权限；用 namei 逐级检查；以 www-data 测试读取；目录按需 755、文件 644；查 error.log。

**怎样算处理好**：www-data 可读但不可写，HTTP 200，其他普通用户不能篡改文件。

**怎样预防**：部署时用 root 或专用发布组拥有内容；权限验收纳入清单；禁止 777 快速修复。

### 问题 4：WSL 内 curl 成功，Windows 浏览器打不开

**现象**：Ubuntu 的 localhost 返回 200，Windows localhost 拒绝或超时。

**原因**：WSL localhost 转发、监听范围、网络模式、Windows/Hyper-V 防火墙或 VPN 策略。

**处理步骤**：WSL 查 ss；Windows 用 Test-NetConnection 和 curl.exe；交叉测试 WSL IP；核对 NAT/mirrored；逐层检查防火墙，保留错误原文。

**怎样算处理好**：Windows 原始 URL 返回 200 和唯一正文，重启 WSL 后按预期仍可访问。

**怎样预防**：记录 WSL 模式和允许规则；升级、VPN 或安全策略变更后做回归测试。

### 问题 5：把 404 当成网络故障

**现象**：反复改防火墙，但请求一直返回 Nginx 404。

**原因**：忽略 HTTP 响应已经证明请求到达 Web 服务器。

**处理步骤**：查 access.log 的 Host、URI、状态；核对 server_name；计算 root 与 URI 的文件路径；检查大小写和 try_files。

**怎样算处理好**：正确 URL 返回 200，故意不存在的 URL 保持 404。

**怎样预防**：按 TCP、HTTP、应用内容三层记录结果；工单保留状态码和目标 URL。

---

## 🎯 动手练习

### 练习 1：部署并在 Ubuntu 内验收静态站点

创建 `/var/www/lab-site` 和独立 server block，页面含你的唯一标记。先检查配置，再 reload，用 curl 测首页和一个不存在路径。

**验收标准**：不用 777；`nginx -t` 成功；首页 200 且含唯一标记；缺失路径 404；访问日志有两条对应记录。

### 练习 2：写 Windows 到 WSL 的排查记录

不修改防火墙，写出 WSL 内、Windows localhost、WSL IP 三组测试命令，并说明 refused、timeout、404 分别先查哪一层。

**验收标准**：包含 ss、curl、Test-NetConnection；明确 0.0.0.0 不是浏览器目标；真实 Windows 操作标为 ⚠ 未实机验证。

## 📌 一句话总结

部署静态网站要按配置语法、服务状态、监听端口、HTTP 内容和真实客户端逐层验收；页面错误先看状态码和日志，不能用 777 或关闭全部防火墙掩盖根因。

## 参考资料

- [Ubuntu nginx package](https://packages.ubuntu.com/resolute/nginx)
- [nginx.org: Beginner’s Guide](https://nginx.org/en/docs/beginners_guide.html)
- [Microsoft Learn: Accessing network applications with WSL](https://learn.microsoft.com/windows/wsl/networking)

## 下一章

第 79 章建立日常维护流程：更新软件、用 tar 备份、安排定时任务，并用巡检脚本留下可比较的系统状态。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->



































## 参考答案

### 练习 1

页面与正文 78.6 相同。站点配置：

```nginx
server {
    listen 80;
    listen [::]:80;
    server_name _;
    root /var/www/lab-site;
    index index.html;
    location / { try_files $uri $uri/ =404; }
}
```

验收：

```bash
sudo nginx -t
sudo systemctl reload nginx
curl -sS -o /tmp/home -w '%{http_code}\n' http://127.0.0.1/
grep -F '网站部署成功' /tmp/home
curl -sS -o /dev/null -w '%{http_code}\n' http://127.0.0.1/not-here
sudo tail -n 2 /var/log/nginx/access.log
```

预期两个状态依次是 200 和 404。systemd 服务操作在本写作环境为 ⚠ 未实机验证。

### 练习 2

WSL：

```bash
sudo ss -ltnp 'sport = :80'
curl -v http://127.0.0.1/
hostname -I
```

Windows PowerShell（⚠ 未实机验证）：

```powershell
Test-NetConnection localhost -Port 80
curl.exe -v http://localhost/
wsl hostname -I
curl.exe -v http://WSL地址/
```

refused 先查进程和监听；timeout 先查路由、drop 和回程；404 表示已到 HTTP 层，先查 server block、URL 和文件。浏览器不应访问 `0.0.0.0`。
