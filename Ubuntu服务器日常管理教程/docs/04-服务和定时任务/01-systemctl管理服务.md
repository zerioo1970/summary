# 第 4-1 章 用 systemctl 管理服务

## 这一章解决什么问题

服务器上真正干活的是一个个**服务**：网站服务 nginx、远程登录服务 ssh、定时任务服务 cron。它们在后台一直运行，没人登录也照样工作。日常管理服务就是这几件事：启动、停止、改了配置后重启或重新加载、设置开机自动启动；服务起不来时，找到原因。

这一章装上 nginx（后面所有网站相关的章节都用它），然后用 `systemctl` 把这几件事都做一遍。重点是两个习惯：**改配置前先 `nginx -t` 检查**，**服务起不来先看 `status` 和日志**，而不是反复重启。

## 开始之前

- 前面你已经会了：`sudo`、`/etc/sudoers.d/` 规则（第 3-2 章），`apt install`（第 3-4 章），`curl`（第 1-2 章），`sed -i`、`cp` 备份（第 2-4、2-5 章）。
- 需要的环境：`ssh web01` 登录服务器；你自己的 Windows 电脑上有浏览器。
- 本章的新概念有三个：**服务和 unit 文件**（systemd 怎么知道如何启动一个程序）、**"现在是否运行"和"开机是否启动"是两回事**（`start` 和 `enable`）、**`restart` 和 `reload` 的区别**。

> **关于本章的实测**：写这一章时测试环境里 systemd 不能运行；后来（第 7 部分起）换成了运行真实 systemd 的测试虚拟机，`systemctl start/stop/restart/reload/status`、`--now`、`--failed` 和 `journalctl` 的输出都已补测，正文里标为实测。下面这些是实测的：安装 nginx、`systemctl enable/disable/mask/is-enabled/list-unit-files`（这几个命令只改文件，不需要 systemd 在运行）、nginx 本身的行为（直接运行 nginx 实测：监听 80 端口、返回网页、`nginx -t` 检查和报错、端口被占用的报错），以及练习里的 sudo 规则。

---

## 4-1.1 服务是什么

**服务**（service）：在后台长期运行、不需要有人登录的程序。Ubuntu 用 **systemd** 统一管理所有服务：开机时按顺序启动它们，程序退出了记录下来，你用 `systemctl` 命令告诉它要做什么。

```mermaid
graph TB
    A["你输入<br/>sudo systemctl start nginx"] --> B["systemd"]
    B --> C["读 nginx.service<br/>知道该运行哪条命令"]
    C --> D["启动 nginx 进程<br/>记录状态和输出"]
    D --> E["你用 systemctl status<br/>和 journalctl 查看"]
```

和 Windows 的对照：

| 要做的事 | Windows Server | Ubuntu Server |
|---|---|---|
| 管理服务的工具 | 服务管理器 `services.msc`；PowerShell `Get-Service` 等 | `systemctl` |
| 启动 / 停止 / 重启 | 右键 → 启动、停止、重新启动；`Start-Service`、`Restart-Service` | `systemctl start` / `stop` / `restart` |
| 启动类型：自动 | 启动类型 → 自动 | `systemctl enable` |
| 启动类型：手动 | 启动类型 → 手动 | `systemctl disable` |
| 启动类型：禁用 | 启动类型 → 禁用 | `systemctl mask` |
| 看状态 | "状态"列；`sc query 服务名` | `systemctl status` |
| 服务的启动设置存在哪 | 注册表 `HKLM\SYSTEM\CurrentControlSet\Services` | **unit 文件**，一个文本文件 |
| 服务出错的记录 | 事件查看器 → Windows 日志 → 系统 | `journalctl -u 服务名` |
| 不中断服务重新读配置 | 一般没有统一做法，多数要重启服务 | `systemctl reload`（服务支持的话） |

最大的区别：Windows 的服务设置藏在注册表里，Ubuntu 的是一个**能直接打开看的文本文件**（4-1.3）。

---

## 4-1.2 安装 nginx

### 步骤 1：安装

```bash
ubuntu@web01:~$ sudo apt update
ubuntu@web01:~$ sudo apt install nginx
```

实测（节选）：

```text
Installing:
  nginx

Installing dependencies:
  nginx-common

Suggested packages:
  fcgiwrap  nginx-doc  ssl-cert

Summary:
  Upgrading: 0, Installing: 2, Removing: 0, Not Upgrading: 1
  Download size: 659 kB
  Space needed: 1866 kB / 80.5 GB available
```

确认 `Removing: 0` 后输入 `y`（第 3-4 章）。接着：

```text
Setting up nginx-common (1.28.3-2ubuntu1.14) ...
Created symlink '/etc/systemd/system/multi-user.target.wants/nginx.service' → '/usr/lib/systemd/system/nginx.service'.
Setting up nginx (1.28.3-2ubuntu1.14) ...
```

（实测。）`Created symlink …multi-user.target.wants/nginx.service` 这一行就是"**设置为开机自动启动**"，4-1.5 节会讲它是什么意思。在 Ubuntu 上，**apt 装好的服务默认会立刻启动，并设为开机自启**。

> 测试环境里这里还多了一行 `invoke-rc.d: could not determine current runlevel`，那是测试环境没有运行 systemd 造成的，你的服务器上不会出现。

### 步骤 2：在服务器上访问

```bash
ubuntu@web01:~$ curl -I http://localhost
HTTP/1.1 200 OK
Server: nginx/1.28.3 (Ubuntu)
Date: Mon, 30 Nov 2026 12:57:50 GMT
```

（实测，只列出前三行。）`-I` 只要响应头（第 1-2 章）。`200 OK`、`Server: nginx/1.28.3 (Ubuntu)` 说明 nginx 在工作。`Date` 是格林尼治时间，比北京时间晚 8 小时，这是 HTTP 的规定，不用改。

看网页标题：

```bash
ubuntu@web01:~$ curl -s http://localhost | grep title
<title>Welcome to nginx!</title>
```

（实测。）

### 步骤 3：在你的 Windows 电脑上访问

打开浏览器，地址栏输入 `http://192.168.1.50`（换成你的服务器 IP），应该看到一页英文，标题是 **Welcome to nginx!**。

也可以在 PowerShell 里：

```powershell
PS C:\Users\zhang> curl.exe -I http://192.168.1.50
```

第一行应该是 `HTTP/1.1 200 OK`。

> ⚠ Windows 这一步未实机验证。打不开的话：先确认服务器上的 `curl -I http://localhost` 是 200；再确认没开防火墙（本教程到第 6-3 章才配置 ufw，Ubuntu 默认不开）；VMware 的网络要是"桥接"模式（第 1-1 章）。

这个默认网页的文件在 `/var/www/html/`：

```bash
ubuntu@web01:~$ ls -l /var/www/html/
total 4
-rw-r--r-- 1 root root 615 Nov 30 20:57 index.nginx-debian.html
```

（实测。）第 5 部分以后会把它换成第 3-3 章规划的 `/srv/www/shop/html`。

**看到什么算做对**：服务器上 `curl -I` 返回 `200 OK`，Windows 浏览器能打开 Welcome to nginx! 页面。

---

## 4-1.3 unit 文件：systemd 怎么知道如何启动 nginx

systemd 管理的每一个对象叫一个 **unit**（单元），服务类的 unit 名字以 `.service` 结尾。nginx 的 unit 文件是软件包自带的：

```bash
ubuntu@web01:~$ cat /usr/lib/systemd/system/nginx.service
```

实测（去掉了开头的注释）：

```ini
[Unit]
Description=A high performance web server and a reverse proxy server
Documentation=man:nginx(8)
After=network-online.target remote-fs.target nss-lookup.target
Wants=network-online.target
ConditionFileIsExecutable=/usr/sbin/nginx

[Service]
Type=forking
PIDFile=/run/nginx.pid
ExecStartPre=/usr/sbin/nginx -t -q -g 'daemon on; master_process on;'
ExecStart=/usr/sbin/nginx -g 'daemon on; master_process on;'
ExecReload=/usr/sbin/nginx -g 'daemon on; master_process on;' -s reload
ExecStop=-/sbin/start-stop-daemon --quiet --stop --retry QUIT/5 --pidfile /run/nginx.pid
TimeoutStopSec=5
KillMode=mixed

[Install]
WantedBy=multi-user.target
```

现在只要看懂这几行（下一章自己写 unit 文件时再逐项讲）：

| 行 | 意思 |
|---|---|
| `Description=` | 说明文字，`systemctl status` 第一行会显示 |
| `After=network-online.target …` | 等网络准备好之后再启动 |
| `ExecStartPre=… nginx -t -q …` | **启动前先检查配置**，配置有错就不启动 |
| `ExecStart=` | `systemctl start` 时执行的命令 |
| `ExecReload=` | `systemctl reload` 时执行的命令 |
| `ExecStop=` | `systemctl stop` 时执行的命令 |
| `WantedBy=multi-user.target` | `enable` 时，挂到开机流程的哪个阶段（4-1.5） |

这个文件属于 nginx 软件包，**不要直接改它**（升级时会被覆盖），要改的话用下一章讲的方法。

---

## 4-1.4 启动、停止、重启、重新加载

| 命令 | 做什么 | 网站会断吗 |
|---|---|---|
| `sudo systemctl stop nginx` | 停止 | 停了就打不开 |
| `sudo systemctl start nginx` | 启动 | — |
| `sudo systemctl restart nginx` | 先停再启动 | **会断一下**，正在下载的连接会中断 |
| `sudo systemctl reload nginx` | 让 nginx 重新读配置文件，不停进程 | **不断**，正在处理的请求照常完成 |

这些命令成功时**没有任何输出**。做完要自己确认状态（4-1.6）或 `curl` 一下：

```bash
ubuntu@web01:~$ sudo systemctl stop nginx
ubuntu@web01:~$ curl -I http://localhost
curl: (7) Failed to connect to localhost port 80 after 5 ms: Could not connect to server
ubuntu@web01:~$ sudo systemctl start nginx
ubuntu@web01:~$ curl -sI http://localhost | head -1
HTTP/1.1 200 OK
```

（实测，第 4 部分以后补测的，curl 显示的进度表头省略了。）停了以后 curl 连不上，启动后返回 200。

restart 和 reload 的区别，看进程号就明白：

```bash
ubuntu@web01:~$ pgrep -a nginx | head -2
850 nginx: master process /usr/sbin/nginx -g daemon on; master_process on;
851 nginx: worker process
ubuntu@web01:~$ sudo systemctl restart nginx
ubuntu@web01:~$ pgrep -a nginx | head -2
868 nginx: master process /usr/sbin/nginx -g daemon on; master_process on;
869 nginx: worker process
ubuntu@web01:~$ sudo systemctl reload nginx
ubuntu@web01:~$ pgrep -a nginx | head -2
868 nginx: master process /usr/sbin/nginx -g daemon on; master_process on;
879 nginx: worker process
```

（实测。）restart 后 master 的进程号从 850 变成 868：整个 nginx 停掉又重新启动了。reload 后 master 还是 868，只有 worker 换成了新的（879）：master 读了新配置，启动新的 worker，旧 worker 把手头的请求处理完再退出，所以不断网。

### restart 和 reload 怎么选

```mermaid
graph TB
    A["改了配置文件"] --> B["sudo nginx -t<br/>检查配置"]
    B -->|"有错"| C["按报错的行号改正"]
    C --> B
    B -->|"successful"| D["sudo systemctl reload nginx"]
```

日常改网站配置一律用 **reload**。只有 nginx 卡住没响应、或者 reload 不管用时，才 restart。

不是所有服务都支持 reload。不知道支不支持时用：

```bash
ubuntu@web01:~$ sudo systemctl reload-or-restart 服务名
```

支持就 reload，不支持就 restart。

### 先检查配置：nginx -t

```bash
ubuntu@web01:~$ sudo nginx -t
nginx: the configuration file /etc/nginx/nginx.conf syntax is ok
nginx: configuration file /etc/nginx/nginx.conf test is successful
```

（实测。）两行都在、最后是 `test is successful`，才能 reload。

**忘了 sudo** 会看到另一种结果：

```bash
ubuntu@web01:~$ nginx -t
2026/11/30 12:58:00 [warn] 20#20: the "user" directive makes sense only if the master process runs with super-user privileges, ignored in /etc/nginx/nginx.conf:1
nginx: the configuration file /etc/nginx/nginx.conf syntax is ok
2026/11/30 12:58:00 [emerg] 20#20: open() "/run/nginx.pid" failed (13: Permission denied)
nginx: configuration file /etc/nginx/nginx.conf test failed
```

（实测。）`test failed` 不是配置有错，而是普通用户读写不了 nginx 需要的文件（`Permission denied`）。加上 sudo 再试。

### 改坏一处试试：配置文件少一个分号

1. 先备份（第 2-4 章的习惯）：

   ```bash
   ubuntu@web01:~$ sudo cp /etc/nginx/sites-available/default /root/default.bak
   ```

2. 看要改的那一行：

   ```bash
   ubuntu@web01:~$ grep -nE '^\s*(root|listen)' /etc/nginx/sites-available/default
   22:	listen 80 default_server;
   23:	listen [::]:80 default_server;
   41:	root /var/www/html;
   ```

   （实测。）第 22 行监听 IPv4 的 80 端口，第 23 行监听 IPv6 的 80 端口，第 41 行是网页文件所在的目录。

3. 去掉第 22 行末尾的分号：

   ```bash
   ubuntu@web01:~$ sudo sed -i 's/listen 80 default_server;/listen 80 default_server/' /etc/nginx/sites-available/default
   ubuntu@web01:~$ sudo nginx -t
   2026/11/30 20:57:50 [emerg] 52#52: invalid parameter "listen" in /etc/nginx/sites-enabled/default:23
   nginx: configuration file /etc/nginx/nginx.conf test failed
   ```

   （实测。）

   | 报错的部分 | 意思 |
   |---|---|
   | `[emerg]` | 严重错误，nginx 不能用这个配置运行 |
   | `invalid parameter "listen"` | 遇到了一个不认识的参数 `listen` |
   | `sites-enabled/default:23` | 出错的文件和行号 |

   为什么报的是第 23 行、不是第 22 行：nginx 用分号判断一条指令在哪结束。22 行没了分号，nginx 就把 23 行的 `listen` 当成了 22 行的参数。**报错的行号指向"发现错误的地方"，真正的错误常在它的上一行。**

   文件名是 `sites-enabled/default`，你改的却是 `sites-available/default`：前者是指向后者的软链接（第 2-2 章），是同一个文件。第 5 部分会讲这两个目录。

4. 这时如果执行 `sudo systemctl reload nginx`，reload 会失败，**但正在运行的 nginx 继续用旧配置工作，网站不会断**；如果执行的是 `restart`，nginx 停了却启动不起来，网站就断了。实测（测试机当时的网站配置文件叫 `company`，所以报错里的文件名和行号与你的不同）：

   ```bash
   ubuntu@web01:~$ sudo systemctl reload nginx
   Job for nginx.service failed.
   See "systemctl status nginx.service" and "journalctl -xeu nginx.service" for details.
   ubuntu@web01:~$ systemctl is-active nginx; curl -sI http://localhost | head -1
   active
   HTTP/1.1 200 OK
   ubuntu@web01:~$ sudo systemctl restart nginx
   Job for nginx.service failed because the control process exited with error code.
   See "systemctl status nginx.service" and "journalctl -xeu nginx.service" for details.
   ubuntu@web01:~$ systemctl is-active nginx
   failed
   ```

   reload 失败后 nginx 仍是 `active`，网页照常返回 200；restart 失败后变成了 `failed`，网站断了。这就是"先 `nginx -t`，再 reload"的原因。

5. 改回来，检查，重新加载：

   ```bash
   ubuntu@web01:~$ sudo cp /root/default.bak /etc/nginx/sites-available/default
   ubuntu@web01:~$ sudo nginx -t
   nginx: the configuration file /etc/nginx/nginx.conf syntax is ok
   nginx: configuration file /etc/nginx/nginx.conf test is successful
   ubuntu@web01:~$ sudo systemctl reload nginx
   ```

   （实测。）

---

## 4-1.5 开机自启：enable、disable、mask

**"现在是否在运行"和"开机时是否自动启动"是两个独立的设置**：

![start 和 enable 是两个开关](image/4-1-02-start和enable.png)

| | 现在运行 | 现在没运行 |
|---|---|---|
| **开机自启**（enabled） | 正常状态 | 现在停着，重启服务器后会自己起来 |
| **开机不启动**（disabled） | 现在在跑，重启服务器后就没了 | 完全不用 |

`start`/`stop` 改的是左右（现在），`enable`/`disable` 改的是上下（开机）。

### 查看和修改

```bash
ubuntu@web01:~$ systemctl is-enabled nginx
enabled
ubuntu@web01:~$ sudo systemctl disable nginx
Synchronizing state of nginx.service with SysV service script with /usr/lib/systemd/systemd-sysv-install.
Executing: /usr/lib/systemd/systemd-sysv-install disable nginx
Removed '/etc/systemd/system/multi-user.target.wants/nginx.service'.
ubuntu@web01:~$ systemctl is-enabled nginx
disabled
ubuntu@web01:~$ sudo systemctl enable nginx
Synchronizing state of nginx.service with SysV service script with /usr/lib/systemd/systemd-sysv-install.
Executing: /usr/lib/systemd/systemd-sysv-install enable nginx
Created symlink '/etc/systemd/system/multi-user.target.wants/nginx.service' → '/usr/lib/systemd/system/nginx.service'.
ubuntu@web01:~$ systemctl is-enabled nginx
enabled
```

（实测。）前两行 `Synchronizing … SysV …` 是为了兼容老式启动脚本，可以不管。

看 `Removed` 和 `Created symlink` 两行：**enable 就是在 `multi-user.target.wants/` 目录里建一个指向 unit 文件的软链接，disable 就是删掉它**。`multi-user.target` 是开机流程里"系统准备好、可以提供服务"的那个阶段，开机到这一步时，systemd 会启动这个目录里链接的所有服务。这正是 unit 文件里 `WantedBy=multi-user.target` 的作用。

`disable` **不会停止**正在运行的服务，`enable` 也**不会启动**它。要两件事一起做，加 `--now`：

| 命令 | 效果 |
|---|---|
| `sudo systemctl enable --now nginx` | 设为开机自启，并且现在启动 |
| `sudo systemctl disable --now nginx` | 取消开机自启，并且现在停止 |

实测：

```bash
ubuntu@web01:~$ sudo systemctl disable --now nginx
Synchronizing state of nginx.service with SysV service script with /usr/lib/systemd/systemd-sysv-install.
Executing: /usr/lib/systemd/systemd-sysv-install disable nginx
Removed '/etc/systemd/system/multi-user.target.wants/nginx.service'.
ubuntu@web01:~$ systemctl is-active nginx; systemctl is-enabled nginx
inactive
disabled
ubuntu@web01:~$ sudo systemctl enable --now nginx
Synchronizing state of nginx.service with SysV service script with /usr/lib/systemd/systemd-sysv-install.
Executing: /usr/lib/systemd/systemd-sysv-install enable nginx
Created symlink '/etc/systemd/system/multi-user.target.wants/nginx.service' → '/usr/lib/systemd/system/nginx.service'.
ubuntu@web01:~$ systemctl is-active nginx; systemctl is-enabled nginx
active
enabled
```

### mask：彻底禁止启动

```bash
ubuntu@web01:~$ sudo systemctl mask nginx
Created symlink '/etc/systemd/system/nginx.service' → '/dev/null'.
ubuntu@web01:~$ systemctl is-enabled nginx
masked
ubuntu@web01:~$ sudo systemctl unmask nginx
Removed '/etc/systemd/system/nginx.service'.
```

（实测。）mask 在 `/etc/systemd/system/` 里放一个同名的、指向 `/dev/null`（空设备）的链接。`/etc/systemd/system/` 的优先级比软件包的 `/usr/lib/systemd/system/` 高，systemd 读到的是一个空文件，于是谁也启动不了它，手动 `start` 也不行。用在"这台服务器绝对不能跑这个服务"的场合，相当于 Windows 的"禁用"。**用完记得 `unmask`**，否则之后怎么 start 都起不来。

### 看所有服务的开机设置

```bash
ubuntu@web01:~$ systemctl list-unit-files --type=service --no-pager | grep -E 'UNIT|nginx|ssh|cron'
UNIT FILE                                    STATE    PRESET
cron.service                                 enabled  enabled
nginx.service                                enabled  enabled
ssh.service                                  disabled enabled
sshd-keygen.service                          enabled  enabled
sshd.service                                 alias    -
sshd@.service                                static   -
```

（实测。）`--no-pager` 让结果直接显示，不进入 `less`。

| STATE | 意思 |
|---|---|
| `enabled` | 开机自启 |
| `disabled` | 开机不启动 |
| `static` | 自己不能 enable，由别的 unit 按需启动 |
| `alias` | 另一个 unit 的别名 |
| `masked` | 被禁止 |

`ssh.service` 是 `disabled`，你却能 ssh 登录，原因在这里：

```bash
ubuntu@web01:~$ systemctl list-unit-files --no-pager | grep -E '^ssh\.socket'
ssh.socket                                   enabled  enabled
```

（实测。）Ubuntu 26.04 的 ssh 是由 `ssh.socket` 在有人连接 22 端口时才启动的（第 1-3 章提过）。**看到 ssh.service 是 disabled，不要去 enable 它**，保持默认即可。

---

## 4-1.6 看状态：systemctl status

```bash
ubuntu@web01:~$ systemctl status nginx
● nginx.service - A high performance web server and a reverse proxy server
     Loaded: loaded (/usr/lib/systemd/system/nginx.service; enabled; preset: enabled)
     Active: active (running) since Fri 2026-12-11 18:07:49 CST; 292ms ago
 Invocation: 51e091694561454680589d885dc95d26
       Docs: man:nginx(8)
    Process: 1179 ExecStartPre=/usr/sbin/nginx -t -q -g daemon on; master_process on; (code=exited, status=0/SUCCESS)
    Process: 1181 ExecStart=/usr/sbin/nginx -g daemon on; master_process on; (code=exited, status=0/SUCCESS)
   Main PID: 1182 (nginx)
      Tasks: 5 (limit: 1801)
     Memory: 4.5M (peak: 4.7M)
        CPU: 324ms
     CGroup: /system.slice/nginx.service
             ├─1182 "nginx: master process /usr/sbin/nginx -g daemon on; master_process on;"
             ├─1183 "nginx: worker process"
             ├─1184 "nginx: worker process"
             ├─1185 "nginx: worker process"
             └─1186 "nginx: worker process"

Dec 11 18:07:49 web01 systemd[1]: Starting nginx.service - A high performance web server and a reverse proxy server...
Dec 11 18:07:49 web01 systemd[1]: Started nginx.service - A high performance web server and a reverse proxy server.
```

（实测，补测时的输出，测试机是 4 核，所以有 4 个 worker。）按 `q` 退出（输出较长时会进入 `less`）。

![systemctl status 怎么看](image/4-1-01-status怎么看.png)

| 行 | 看什么 |
|---|---|
| 开头的 `●` | 绿色表示正常运行，红色表示失败，白色表示没运行 |
| `Loaded:` | unit 文件在哪；分号后的 `enabled` 是开机自启设置 |
| `Active:` | **最重要的一行**：`active (running)` 正在运行；`inactive (dead)` 已停止；`failed` 启动失败 |
| `Process: … ExecStartPre=… nginx -t` | 启动前 systemd 先替你执行了一次 `nginx -t`，`status=0/SUCCESS` 是检查通过 |
| `Main PID:` | 主进程的进程号（第 5 部分讲进程） |
| `CGroup:` | 这个服务的所有进程 |
| 最后几行 | 这个服务最近的日志 |

`CGroup` 里的 master 和 worker：nginx 由一个 **master 进程**（以 root 运行，负责读配置、监听端口）和若干 **worker 进程**（以 www-data 运行，负责处理请求）组成。直接看进程也能看到（实测）：

```bash
ubuntu@web01:~$ ps -o user,pid,ppid,cmd -C nginx
USER         PID    PPID CMD
root          33       1 nginx: master process nginx
www-data      34      33 nginx: worker process
www-data      35      33 nginx: worker process
```

（实测输出有 8 个 worker，这里只列出 2 个。worker 的数量默认等于 CPU 核数，你的虚拟机是几核就有几个。）这就是第 3-3 章说的"nginx 以 www-data 运行"：真正读网页文件的是 worker。

只想要一个词的答案（写脚本时有用）：

```bash
ubuntu@web01:~$ systemctl is-active nginx
active
```

（实测。）停止时输出 `inactive`，失败时输出 `failed`（实测，见上面 4-1.4 和下面 4-1.7）。

---

## 4-1.7 服务起不来：按顺序找原因

### 制造一个故障：80 端口被占用

服务起不来的常见原因之一是端口被别的程序占了。在测试环境里，直接让 nginx 在 80 端口已被占用时再启动一次（实测）：

```text
nginx: [emerg] bind() to 0.0.0.0:80 failed (98: Address already in use)
nginx: [emerg] bind() to [::]:80 failed (98: Address already in use)
……（重复 5 次）
nginx: [emerg] still could not bind()
```

`bind() to 0.0.0.0:80 failed (98: Address already in use)`："绑定 80 端口失败，地址已被使用"。nginx 会重试 5 次，最后放弃。

用 systemd 启动时，你看到的是这样的（实测：先停掉 nginx，用 `python3 -m http.server 80` 占住 80 端口，再启动 nginx）：

```bash
ubuntu@web01:~$ sudo systemctl start nginx
Job for nginx.service failed because the control process exited with error code.
See "systemctl status nginx.service" and "journalctl -xeu nginx.service" for details.
```

systemd 不会把 nginx 的报错直接显示给你，只告诉你"失败了，去看 status 和 journalctl"。

### 排查顺序

1. **看状态**：

   ```bash
   ubuntu@web01:~$ systemctl status nginx
   ```

   ```text
   × nginx.service - A high performance web server and a reverse proxy server
        Loaded: loaded (/usr/lib/systemd/system/nginx.service; enabled; preset: enabled)
        Active: failed (Result: exit-code) since Fri 2026-12-11 18:07:55 CST; 131ms ago
      Duration: 406ms
    Invocation: 417c5a52e04a458ab9cdb532b3ce1e0c
          Docs: man:nginx(8)
       Process: 1197 ExecStartPre=/usr/sbin/nginx -t -q -g daemon on; master_process on; (code=exited, status=0/SUCCESS)
       Process: 1199 ExecStart=/usr/sbin/nginx -g daemon on; master_process on; (code=exited, status=1/FAILURE)
      Mem peak: 1.8M
           CPU: 271ms

   Dec 11 18:07:53 web01 systemd[1]: Starting nginx.service - A high performance web server and a reverse proxy server...
   Dec 11 18:07:53 web01 nginx[1199]: nginx: [emerg] bind() to 0.0.0.0:80 failed (98: Address already in use)
   ……（同样的一行共 5 次）
   Dec 11 18:07:55 web01 nginx[1199]: nginx: [emerg] still could not bind()
   Dec 11 18:07:55 web01 systemd[1]: nginx.service: Control process exited, code=exited, status=1/FAILURE
   Dec 11 18:07:55 web01 systemd[1]: nginx.service: Failed with result 'exit-code'.
   Dec 11 18:07:55 web01 systemd[1]: Failed to start nginx.service - A high performance web server and a reverse proxy server.
   ```

   （实测。）开头变成红色的 `×`，`Active:` 是 `failed`。`ExecStartPre`（`nginx -t`）是 `SUCCESS`，说明配置没错；`ExecStart` 是 `FAILURE`，日志里写着原因 `bind() … Address already in use`。

2. **看完整日志**（日志第 8-1 章详细讲）：

   ```bash
   ubuntu@web01:~$ journalctl -u nginx -n 30 --no-pager
   ```

   | 选项 | 作用 |
   |---|---|
   | `-u nginx` | 只看 nginx 这个服务的日志 |
   | `-n 30` | 最后 30 行 |
   | `--no-pager` | 直接输出，不进入 `less` |

   输出和上面 status 最后几行一样，只是行数更多（实测）。要一边操作一边看新日志，用 `journalctl -u nginx -f`，`Ctrl+C` 退出（和第 2-3 章的 `tail -f` 一样，第 8-1 章有实测）。

3. **按报错处理**：

   | 日志里看到 | 原因 | 怎么办 |
   |---|---|---|
   | `[emerg] … in /etc/nginx/…:行号` | 配置文件写错 | `sudo nginx -t` 看行号，改正（4-1.4） |
   | `bind() to 0.0.0.0:80 failed (98: Address already in use)` | 80 端口被占用 | `sudo ss -tlnp \| grep ':80 '` 看是谁占的（第 6-2 章） |
   | `Permission denied` | 文件或目录权限不对 | `namei -l 路径`（第 3-3 章） |

   查端口的命令（实测，nginx 正常运行时）：

   ```bash
   ubuntu@web01:~$ sudo ss -tlnp | grep ':80 '
   LISTEN       0            511                      0.0.0.0:80                     0.0.0.0:*          users:(("nginx",pid=27,fd=5),("nginx",pid=26,fd=5),…
   LISTEN       0            511                         [::]:80                        [::]:*          users:(("nginx",pid=27,fd=6),("nginx",pid=26,fd=6),…
   ```

   （实测，行尾很长，这里截断了。）`users:((…))` 里是占用这个端口的程序名。上面制造故障时查到的是：

   ```bash
   ubuntu@web01:~$ sudo ss -tlnp | grep ':80 '
   LISTEN 0      5            0.0.0.0:80        0.0.0.0:*    users:(("python3",pid=1194,fd=3))
   ```

   （实测。）不是 nginx，是一个 `python3` 程序抢了端口。

4. **改好后再启动**，然后确认：

   ```bash
   ubuntu@web01:~$ sudo systemctl start nginx
   ubuntu@web01:~$ systemctl is-active nginx
   ubuntu@web01:~$ curl -I http://localhost
   ```

**不要做的事**：服务起不来就连续 `restart` 好几次。原因不消除，重启多少次结果都一样，而且日志会被刷得很长，更难找到第一次出错的原因。

### 列出所有失败的服务

```bash
ubuntu@web01:~$ systemctl --failed
  UNIT          LOAD   ACTIVE SUB    DESCRIPTION
● nginx.service loaded failed failed A high performance web server and a reverse proxy server

Legend: LOAD   → Reflects whether the unit definition was properly loaded.
        ACTIVE → The high-level unit activation state, i.e. generalization of SUB.
        SUB    → The low-level unit activation state, values depend on unit type.

1 loaded units listed.
```

（实测，这是上面 80 端口被占时的结果。）停掉占端口的程序、启动 nginx 之后再看：

```bash
ubuntu@web01:~$ systemctl --failed
  UNIT LOAD ACTIVE SUB DESCRIPTION

0 loaded units listed.
```

（实测。）每天巡检时看一眼（附录 C）。

---

## 🧱 类比

systemd 像大楼的物业中控室，每个服务是一台设备（空调、电梯）。unit 文件是设备的操作卡，写着"怎么开、怎么关、开之前先检查什么"。`start`/`stop` 是现在按开关；`enable` 是把设备登记进"每天早上上班自动开启"的清单（清单就是 `multi-user.target.wants` 目录）；`mask` 是在开关上贴封条。`reload` 像空调不关机直接换个温度设定，`restart` 是关掉再开。设备开不起来，中控室的值班记录（`journalctl`）里写着原因，先看记录，别反复按开关。

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 改了配置后 restart，网站整个打不开了 | 配置有错，nginx 停了起不来 | 先 `sudo nginx -t`，通过后再 `reload` |
| `nginx -t` 报 `test failed` 和 `Permission denied`，配置明明没改 | 没加 sudo（实测） | `sudo nginx -t` |
| 报错指向第 23 行，第 23 行看着没错 | 真正的错在上一行，通常是少了分号（实测） | 检查报错行的上一行 |
| `start` 后服务器重启，服务没了 | 只 start 没 enable | `sudo systemctl enable nginx` |
| `disable` 了服务还在运行 | disable 只改开机设置 | 加 `--now`，或再 `stop` |
| `start` 怎么都不起作用 | 服务被 `mask` 了 | `systemctl is-enabled 服务名` 显示 `masked` 就 `unmask` |
| `Job for nginx.service failed` | 服务启动失败，原因没显示在屏幕上 | `systemctl status nginx`、`journalctl -u nginx -n 30` |
| ssh.service 显示 disabled | 26.04 的 ssh 由 ssh.socket 启动（实测） | 正常，不要改 |

---

## 🎯 动手练习

### 练习 1：让张三能重启和重新加载 nginx

第 3-2 章写过一条只给张三几条命令的 sudo 规则。现在 nginx 装好了，在 `/etc/sudoers.d/zhangsan-nginx` 里让 `zhangsan` 可以执行 `systemctl restart nginx`、`systemctl reload nginx`、`systemctl status nginx` 这三条命令，其他都不行。

**验收标准**：`sudo visudo -c` 输出 `/etc/sudoers: parsed OK`；`sudo cat /etc/sudoers.d/zhangsan-nginx` 里三条命令都是 `/usr/bin/systemctl` 开头的完整路径；文件权限 `-r--r-----`。

### 练习 2：找出配置错误并安全地恢复

把 `/etc/nginx/sites-available/default` 第 41 行 `root /var/www/html;` 末尾的分号去掉（先备份），用 `nginx -t` 找到错误，恢复后让 nginx 重新加载配置。

**验收标准**：去掉分号后 `sudo nginx -t` 输出 `test failed` 并给出文件名和行号；恢复后输出 `test is successful`；最后 `curl -I http://localhost` 返回 `HTTP/1.1 200 OK`。

卡住了看文末参考答案。

---

## 📌 一句话总结

改配置先 nginx -t 再 reload；start 管现在、enable 管开机；起不来先看 status 和日志。

## 下一章

[第 4-2 章 把自己的程序做成系统服务](02-把程序做成服务.md)：自己写一个 `.service` 文件，设置运行用户、工作目录、环境变量和崩溃后自动重启。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

```bash
ubuntu@web01:~$ printf 'zhangsan ALL=(root) /usr/bin/systemctl restart nginx, /usr/bin/systemctl status nginx, /usr/bin/systemctl reload nginx\n' | sudo tee /etc/sudoers.d/zhangsan-nginx
zhangsan ALL=(root) /usr/bin/systemctl restart nginx, /usr/bin/systemctl status nginx, /usr/bin/systemctl reload nginx
ubuntu@web01:~$ sudo chmod 440 /etc/sudoers.d/zhangsan-nginx
ubuntu@web01:~$ sudo visudo -c
/etc/sudoers: parsed OK
ubuntu@web01:~$ sudo ls -l /etc/sudoers.d/zhangsan-nginx
-r--r----- 1 root root 119 Nov 30 21:00 /etc/sudoers.d/zhangsan-nginx
```

（实测。）

张三那边，`sudo systemctl reload nginx` 输入自己的密码后执行；`sudo systemctl stop nginx` 会被拒绝。（⚠ 张三这边未实机验证，原因见第 3-2 章。）

思路：和第 3-2 章一样，文件名不带点、命令写全路径、权限 440、`visudo -c` 检查。`restart` 和 `reload` 要分别写，规则里的参数必须一字不差。

### 练习 2

```bash
ubuntu@web01:~$ sudo cp /etc/nginx/sites-available/default /root/default.bak
ubuntu@web01:~$ sudo sed -i 's#root /var/www/html;#root /var/www/html#' /etc/nginx/sites-available/default
ubuntu@web01:~$ sudo nginx -t
2026/11/30 21:00:15 [emerg] 15#15: invalid number of arguments in "root" directive in /etc/nginx/sites-enabled/default:44
nginx: configuration file /etc/nginx/nginx.conf test failed
ubuntu@web01:~$ sudo cp /root/default.bak /etc/nginx/sites-available/default
ubuntu@web01:~$ sudo nginx -t
nginx: the configuration file /etc/nginx/nginx.conf syntax is ok
nginx: configuration file /etc/nginx/nginx.conf test is successful
ubuntu@web01:~$ sudo systemctl reload nginx
ubuntu@web01:~$ curl -I http://localhost
HTTP/1.1 200 OK
```

（除 `systemctl reload` 外都已实测；`curl` 只列出第一行。）

报错指向第 44 行而不是第 41 行：少了分号，nginx 一直往下读，把中间的注释跳过，读到第 44 行的下一条指令 `index` 才发现 `root` 后面的参数太多了（`invalid number of arguments in "root" directive`）。所以要从报错行往上找。

思路：`sed` 里用 `#` 作分隔符，因为要替换的文字里有 `/`；先备份再改，恢复时直接拷回；`nginx -t` 通过后才 reload。
