# Nginx 新手实用教程

> **版本基线**（2026-11 至 2026-12 实测）
>
> | 项 | 版本 |
> |---|---|
> | 服务器系统 | Ubuntu Server 26.04.1 LTS |
> | nginx | 1.28.3（Ubuntu 26.04 软件源自带，软件包版本 `1.28.3-2ubuntu1.14`） |
> | 后端示例（第 11 章起） | .NET 10 + C# 14 + ASP.NET Core Minimal API；服务器上装 Ubuntu 软件源的 `aspnetcore-runtime-10.0`（实测 10.0.16） |
> | 前端示例（第 9、13 章） | React 19.3.1 + TypeScript 7.0.2 + Vite 8.4.0 + React Router 8.5.4 |
> | 其他 | certbot 4.0.0、OpenSSL 3.5.5（Ubuntu 26.04 软件源） |
> | 你的电脑 | Windows 10 / 11，命令都在 **PowerShell** 里执行；使用 Windows 自带的 OpenSSH 客户端（`ssh`、`scp`、`ssh-keygen`）和 `curl.exe` |

## 这本教程写给谁

- 你做了很多年 Windows + IIS 上的网站，现在要把网站放到 **Ubuntu 服务器**上，前面用 nginx 接待访问。
- 你没怎么用过 Linux 命令行，也没配过 nginx。
- 你要的是"照着做就能上线"，同时知道每一步为什么这样做、出了错怎么查。

每章的写法：

- 先用几句话讲清原理，然后是**编号的操作步骤**。每一步写明在哪里执行：
  - `PS C:\Users\zhang>`：你自己的 Windows 电脑，PowerShell 窗口；
  - `ubuntu@web01:~$`：已经用 ssh 登录的服务器。
- 每条命令后面给出**实际运行的输出**，再告诉你看到什么算做对了。
- 文中服务器地址统一写成 `192.168.1.50`，用户名写成 `ubuntu`，主机名写成 `web01`；你的 Windows 用户名写成 `zhang`。照做时换成你自己的。

## 开始之前你需要

| 要准备的 | 说明 |
|---|---|
| 一台 Ubuntu Server 26.04 | 虚拟机（Hyper-V、VMware、VirtualBox 都行）或云服务器，1 核 1 GB 内存就够；安装时勾选 OpenSSH server。要能用 sudo |
| 一台 Windows 10 / 11 电脑 | 和服务器网络相通（能 `ping` 通服务器的 IP）。自带的 PowerShell、`ssh`、`scp`、`curl.exe` 就够用 |
| 第 9 章起 | Windows 上装 Node.js 24 LTS，用来打包 React（不想装也行，仓库里有打包好的 `dist`） |
| 第 11 章起 | Windows 上装 .NET 10 SDK 或 Visual Studio 2026，用来发布 PriceApi（仓库里有源码） |
| 第 14 章 certbot 一节 | 一个真实域名和一台有公网 IP 的服务器（没有就只做自签证书部分） |

不需要会 Linux。第 2 章会把最少要会的命令讲一遍。

## 学完做出什么

照着做完 22 章，你的服务器上会是这样：

```mermaid
graph TB
    A["Windows 浏览器<br/>https://www.price.test"] --> B["nginx（80 / 443 端口）<br/>HTTPS、跳转、限流、错误页"]
    B -->|"/ 和 /assets/"| C["React 页面<br/>/var/www/web"]
    B -->|"/api/"| D["PriceApi（.NET 10）<br/>127.0.0.1:5080<br/>systemd 服务"]
```

另外还有 `docs.price.test`（产品资料和带密码的后台）、`api.price.test`（单独的接口域名，带限流），以及一个拒绝陌生域名的兜底站点。

## 仓库里的 code 文件夹怎么用

- `code/chNN/` 是第 NN 章**做完以后**的文件，文件第一行的注释写着它在服务器上的位置（比如 `# /etc/nginx/sites-available/web`）。
- `code/chNN/answers/` 是本章练习的参考答案。
- 建议你照着正文自己敲一遍。做不出来时，把 `code/chNN/` 里对应的文件下载到 `D:\nginx-study`，用 `scp` 传上去对照。
- 每章开头的"开始之前"写明了本章从哪个版本的配置开始；如果你跳着读，先把上一章 `code/` 里的文件放到服务器上。

## 提示符和测试用的写法

| 你在正文里看到的 | 含义 |
|---|---|
| `PS C:\Users\zhang>`、`PS D:\nginx-study>` | 在你的 Windows 电脑上、PowerShell 窗口里执行 |
| `ubuntu@web01:~$` | 在已经 ssh 登录的服务器上执行 |
| `curl --interface 192.168.1.20 ...` | **只在本教程的测试环境里有用**：测试时给服务器加了 `192.168.1.20`、`10.0.0.5` 两个地址，用来假装"公司内网的 Windows 电脑"和"公司外面的电脑"，这样 nginx 日志和程序里能看到不同的来访 IP。你的服务器上没有这两个地址，照抄会失败（`-s` 时什么都不显示，退出码 45；不带 `-s` 显示 `curl: (45) bind failed with errno 99: Cannot assign requested address`）。**你做的时候去掉 `--interface 地址`**。在服务器上执行时，nginx 看到的来访 IP 是服务器自己（`192.168.1.50`）；想看到 Windows 电脑的 IP，就在 PowerShell 里用 `curl.exe` 执行同样的命令，来访 IP 是你在 Windows 上用 `ipconfig` 看到的"IPv4 地址" |
| `curl --resolve www.price.test:443:192.168.1.50 https://www.price.test/` | 让 curl 把 `www.price.test` 直接当成 `192.168.1.50`，不用改服务器的 hosts 文件（第 14 章起）。效果和 Windows 上改 hosts 一样 |
| `W(){ curl -s ... "$@"; }` 这种一行的定义 | 定义一个 shell **函数**，把一长串每次都要写的参数起个短名字。之后输入 `W https://www.price.test/` 就等于把这个网址放到 `"$@"` 的位置执行整条 curl。`"$@"` 代表"调用时写在函数名后面的所有参数"，`$1` 只代表第一个。函数只在当前 ssh 窗口里有效，退出登录后要重新定义 |

| 路径 | 章节 | 时间 | 做出什么 |
|---|---|---|---|
| 最短路径 | 第 1–9 章、第 11–13 章 | 约 18 小时 | 一台 Ubuntu 服务器上，nginx 托管 React 页面，`/api` 转发给 .NET 程序；能看懂、能安全修改配置 |
| 完整路径 | 22 章 + 2 个附录 | 约 33 小时，每天 2 小时约 3 周 | 再加上多站点、HTTPS、配置高级（变量、跳转、继承陷阱、访问控制、维护页）、排错、常用设置和一次完整部署 |

配置分初级和高级两组：

| | 初级（第 4–8 章） | 高级（第 15–19 章） |
|---|---|---|
| 目标 | 看懂默认配置，能自己写出一个站点，改错了能发现、能恢复 | 解决上线后的实际需求：跳转、权限、限流、维护页，以及"配置写了却没生效"的规则 |
| 写法 | 每个指令讲作用、能写在哪层、默认值、实测效果、写错时的报错 | 每章围绕一个业务场景：需求 → 配置 → 验证 → 故意改坏一次 |

## 进度

| 章 | 标题 | 状态 |
|---|---|---|
| 01 | 代理和反向代理：nginx 站在中间做什么 | ✅ |
| 02 | 从 Windows 登录 Ubuntu 服务器、上传文件 | ✅ |
| 03 | 安装 nginx，在浏览器里看到欢迎页 | ✅ |
| 04 | 配置文件在哪、怎么组织 | ✅ |
| 05 | 配置的语法：指令、块、上下文和继承 | ✅ |
| 06 | 安全地修改配置：备份、检查、重新加载、回滚 | ✅ |
| 07 | server 块：建自己的第一个站点 | ✅ |
| 08 | location：按网址把请求分开处理 | ✅ |
| 09 | 托管静态网站和 React 页面 | ✅ |
| 10 | 一台服务器跑多个网站 | ✅ |
| 11 | 把 .NET 10 程序部署到 Ubuntu | ✅ |
| 12 | 反向代理到 .NET 程序 | ✅ |
| 13 | 前端和后端放在同一个域名下 | ✅ |
| 14 | 配置 HTTPS | ✅ |
| 15 | 变量和 map | ✅ |
| 16 | 跳转和改写网址 | ✅ |
| 17 | 继承的陷阱和配置复用 | ✅ |
| 18 | 访问控制和限流 | ✅ |
| 19 | 自定义错误页和维护页 | ✅ |
| 20 | 看日志和排错 | ✅ |
| 21 | 常用设置：上传大小、超时、压缩、缓存 | ✅ |
| 22 | 综合实战：从零部署一个完整站点 | ✅ |
| 附录 A | 命令和配置速查 | ✅ |
| 附录 B | 负载均衡（选读） | ✅ |

## 目录

### 第一部分 准备

| 章 | 一句话说明 |
|---|---|
| [第 1 章 代理和反向代理：nginx 站在中间做什么](docs/ch01-proxy-and-reverse-proxy.md) | 不装软件，先在 Windows 上用 `curl.exe` 看清正向代理和反向代理各替谁办事 |
| [第 2 章 从 Windows 登录 Ubuntu 服务器、上传文件](docs/ch02-ssh-and-scp.md) | 用 Windows 自带的 `ssh` 登录、`scp` 上传文件夹，再配好密钥免密码登录 |
| [第 3 章 安装 nginx，在浏览器里看到欢迎页](docs/ch03-install-nginx.md) | `apt` 安装、`systemctl` 管理服务、`ufw` 放行 80 端口，在 Windows 浏览器里打开服务器地址 |

### 第二部分 配置初级

| 章 | 一句话说明 |
|---|---|
| [第 4 章 配置文件在哪、怎么组织](docs/ch04-config-files.md) | `/etc/nginx` 每个文件的作用，默认 `nginx.conf` 逐行讲解，`include`，`sites-available` 和 `sites-enabled` |
| [第 5 章 配置的语法：指令、块、上下文和继承](docs/ch05-config-syntax.md) | 在家目录搭一个独立的练习 nginx；故意写错 11 种常见错误读懂报错；指令能写在哪层；外层设置怎样被里层继承 |
| [第 6 章 安全地修改配置：备份、检查、重新加载、回滚](docs/ch06-edit-safely.md) | 固定流程：备份 → `sudo nano -l` → `nginx -t` → `reload` → 验证 → 回滚；`nginx -T` 看拼好的完整配置 |
| [第 7 章 server 块：建自己的第一个站点](docs/ch07-server-block.md) | `listen`、`server_name`、`root`、`index`；启用新站点、停用默认站点；访问目录时的 301、403 |
| [第 8 章 location：按网址把请求分开处理](docs/ch08-location.md) | 最长前缀、`=`、`^~`、正则的匹配顺序逐条实测；`try_files`；健康检查、下载区列表、禁止访问 `.env` |

### 第三部分 网站

| 章 | 一句话说明 |
|---|---|
| [第 9 章 托管静态网站和 React 页面](docs/ch09-react-site.md) | 上传 `dist`；`try_files` 解决刷新后 404；`root` 和 `alias`；权限导致的 403 |
| [第 10 章 一台服务器跑多个网站](docs/ch10-multiple-sites.md) | `server_name` 按域名区分网站；改 Windows 的 hosts 文件在没有域名时练习 |

### 第四部分 后端

| 章 | 一句话说明 |
|---|---|
| [第 11 章 把 .NET 10 程序部署到 Ubuntu](docs/ch11-deploy-dotnet.md) | `dotnet publish`，写 systemd 服务让程序开机自启、关掉 ssh 也不停 |
| [第 12 章 反向代理到 .NET 程序](docs/ch12-reverse-proxy.md) | `proxy_pass`、`proxy_set_header`，.NET 端 `UseForwardedHeaders`；亲手对照正向代理和反向代理 |
| [第 13 章 前端和后端放在同一个域名下](docs/ch13-same-origin.md) | `/api` 转发给 .NET，页面由 nginx 直接给，不再需要 CORS；`proxy_pass` 末尾带不带 `/` 的区别 |

### 第五部分 HTTPS

| 章 | 一句话说明 |
|---|---|
| [第 14 章 配置 HTTPS](docs/ch14-https.md) | 先用自签证书练习，再用 certbot 申请正式证书，HTTP 自动跳转 HTTPS |

### 第六部分 配置高级

| 章 | 一句话说明 |
|---|---|
| [第 15 章 变量和 map](docs/ch15-variables-map.md) | 常用内置变量，把变量值打到响应头里直接看；用 `map` 按条件取值 |
| [第 16 章 跳转和改写网址](docs/ch16-redirect-rewrite.md) | `return` 和 `rewrite`；301 和 302；旧网址迁移；`www` 统一 |
| [第 17 章 继承的陷阱和配置复用](docs/ch17-inheritance-snippets.md) | 子块写一条 `add_header`，父块的同类设置全部失效；`snippets` + `include` |
| [第 18 章 访问控制和限流](docs/ch18-access-control.md) | `allow`/`deny`；用户名密码保护后台；`limit_req`、`limit_conn` |
| [第 19 章 自定义错误页和维护页](docs/ch19-error-pages.md) | `error_page`、`internal`；发布时显示"系统维护中"；`if` 的正确用法 |

### 第七部分 运维

| 章 | 一句话说明 |
|---|---|
| [第 20 章 看日志和排错](docs/ch20-logs-troubleshooting.md) | `log_format`；403、404、413、502、504 的原因和排查顺序 |
| [第 21 章 常用设置：上传大小、超时、压缩、缓存](docs/ch21-common-settings.md) | `client_max_body_size`、超时、gzip、静态文件缓存、隐藏版本号 |
| [第 22 章 综合实战：从零部署一个完整站点](docs/ch22-full-deployment.md) | 从一台空的 Ubuntu 开始完整部署一遍，附上线检查清单 |

### 附录

| 附录 | 一句话说明 |
|---|---|
| [附录 A 命令和配置速查](docs/appendix-a-cheatsheet.md) | 常用命令、配置片段，以及"指令 → 能写在哪层 → 默认值"总表 |
| [附录 B 负载均衡（选读）](docs/appendix-b-load-balancing.md) | `upstream`，一个后端停了请求自动转给另一个 |

## 关于实测

- nginx、`curl`、`ssh`、`scp`、`ufw`、`nano` 的输出，都是在 Ubuntu 26.04.1 官方根文件系统里实际运行得到的，方法见 [`tools/README.md`](tools/README.md)。
- 测试环境不能做的事情在正文里标了 `⚠️ 未实机验证`，主要有：
  - `systemctl` 的输出（测试环境没有以 systemd 启动）；
  - `sudo` 的密码提示（测试环境不能提权，命令以 root 直接执行，输出与加 `sudo` 时相同）；
  - Windows 上的界面和路径显示（`ssh`、`scp`、`curl.exe` 用的是 Linux 版同名程序，输出内容相同，Windows 上的路径写法按 Windows 改写）。
- 真实 Ubuntu Server 登录时的欢迎信息比文中多几行（系统负载、内存、可更新的软件包数量），这是正常的。
