# 第 9 章 托管静态网站和 React 页面

> 第三部分"网站"的第 1 章。

## 这一章解决什么问题

React 项目开发时用 `npm run dev` 看效果，上线时要先打包成 `dist` 文件夹，再交给 Web 服务器。把 `dist` 放上 nginx 之后，新手几乎都会遇到三件事：

1. 首页能打开，点链接进 `/about` 也正常，**一按 F5 刷新就 404**；
2. 网站目录指到了家目录里，结果 **403 或者 500**；
3. 想让 `/manual/` 指向另一个目录，写了 `root` 却怎么都找不到文件。

这一章把 React 页面部署到 nginx，并把这三件事一件件弄清楚。

## 开始之前

- 上一章你已经会了：`location` 的匹配顺序、`try_files`。
- 服务器上 80 端口现在由第 8 章的 `price` 站点接待。本章新建一个站点 `web` 换掉它（`price` 的文件保留，第 10 章还要用）。
- 你的 Windows 电脑上要有一个 React 项目。如果没有，用仓库 [`code/ch09/price-web/`](../code/ch09/price-web/) 里的示例项目：React 19 + TypeScript + Vite + React Router，三个页面（`/` 产品列表、`/products/:id` 详情、`/about` 关于）。仓库里也放了打包好的 [`code/ch09/dist/`](../code/ch09/dist/)，没装 Node.js 也能直接用。
- 示例项目用到的版本（实测）：react 19.3.1、react-router 8.5.4、vite 8.4.0、typescript 7.0.2。

### 准备示例项目和 Node.js

如果你用自己的 React 项目，跳过这一节。

**步骤 1**：下载本教程的仓库。浏览器打开仓库首页，点绿色的 `Code` 按钮 → `Download ZIP`，解压后找到 `Nginx教程\code\ch09\price-web` 文件夹，把它整个复制到 `D:\nginx-study\`，得到 `D:\nginx-study\price-web`（里面有 `package.json`、`src` 等）。⚠️ GitHub 网页的按钮名称未实机验证。

**步骤 2**：打包需要 Node.js。到 `https://nodejs.org` 下载 LTS 版（本教程用 Node.js 24）的 Windows 安装包（`.msi`），一路"下一步"装好。**装完关掉 PowerShell 再重新打开**，新装的命令才找得到。验证：

```powershell
PS C:\Users\zhang> node -v
v24.22.2
PS C:\Users\zhang> npm -v
```

`node -v` 显示 `v24` 开头的版本号，`npm -v` 显示一个版本号，就装好了。⚠️ Windows 上的安装过程未实机验证，版本号以你装的为准。

**不想装 Node.js**：把仓库里的 `Nginx教程\code\ch09\dist` 文件夹复制到 `D:\nginx-study\price-web\dist`，跳过 9.1 节的步骤 1，从步骤 2 上传开始做。

本章 3 个新概念：**部署 dist 和文件权限**、**单页面应用的路由回退**、**alias**。

---

## 9.1 打包、上传、放到网站目录

### 白话定义

React 写的是 `.tsx` 源码，浏览器不认识。`npm run build` 把源码打包成浏览器能直接用的几个文件，放在项目里的 `dist` 文件夹。上线只需要 `dist`，源码和 `node_modules` 都不用传。

nginx 对 `dist` 来说只是一个**静态文件服务器**：浏览器要什么文件，它就从硬盘上读给它，不运行任何代码。

### 🖼 图解

```mermaid
graph TB
    A["Windows：npm run build<br/>生成 dist 文件夹"] -->|"scp -r dist"| B["服务器：~/dist<br/>（家目录，临时放一下）"]
    B -->|"sudo cp -r ~/dist/. /var/www/web/"| C["/var/www/web<br/>nginx 的 root 指向这里"]
    C --> D["浏览器打开 http://192.168.1.50<br/>拿到 index.html、JS、CSS"]
```

### 💻 动手

**步骤 1**：在 Windows 上打包。进入 React 项目文件夹：

```powershell
PS C:\Users\zhang> cd D:\nginx-study\price-web
PS D:\nginx-study\price-web> npm install
PS D:\nginx-study\price-web> npm run build
```

> 如果 PowerShell 提示"在此系统上禁止运行脚本"，把 `npm` 换成 `npm.cmd` 再执行。⚠️ Windows 上的这几步未实机验证，打包本身在 Linux 上用同一个项目实测。

打包的最后几行输出（实测，文件名里的随机字符每次打包可能不同）：

```text
dist/index.html                   0.40 kB │ gzip:  0.28 kB
dist/assets/index-M61W-sng.css    0.18 kB │ gzip:  0.16 kB
dist/assets/index-DbvnuHTp.js   258.42 kB │ gzip: 82.36 kB

✓ built in 139ms
```

**步骤 2**：上传 `dist` 到服务器家目录：

```powershell
PS D:\nginx-study\price-web> scp -r dist ubuntu@192.168.1.50:~/
```

**步骤 3**：登录服务器，看看传上来的是什么：

```bash
ubuntu@web01:~$ tree ~/dist
```

实测输出：

```text
/home/ubuntu/dist
├── assets
│   ├── index-DbvnuHTp.js
│   └── index-M61W-sng.css
└── index.html

2 directories, 3 files
```

**步骤 4**：建网站目录，把 `dist` **里面的内容**复制进去：

```bash
ubuntu@web01:~$ sudo mkdir -p /var/www/web
ubuntu@web01:~$ sudo cp -r ~/dist/. /var/www/web/
ubuntu@web01:~$ ls -l /var/www/web /var/www/web/assets
```

实测输出：

```text
/var/www/web:
total 8
drwxr-xr-x 2 root root 4096 Dec 11 06:55 assets
-rw-r--r-- 1 root root  400 Dec 11 06:55 index.html

/var/www/web/assets:
total 260
-rw-r--r-- 1 root root 258424 Dec 11 06:55 index-DbvnuHTp.js
-rw-r--r-- 1 root root    186 Dec 11 06:55 index-M61W-sng.css
```

`~/dist/.` 末尾的 `/.` 表示"dist 里面的所有东西（包括以点开头的文件）"。写成 `~/dist` 会多出一层 `/var/www/web/dist/`。

**步骤 5**：看懂权限这一列。nginx 的 worker 以 `www-data` 用户运行（第 3 章），它要能读到每个文件、能进入每层目录：

| 权限 | 含义 | www-data 能做什么 |
|---|---|---|
| `drwxr-xr-x`（目录，755） | 最后三位 `r-x`：其他用户可以读、可以进入 | 能进入 `assets` 目录 |
| `-rw-r--r--`（文件，644） | 最后三位 `r--`：其他用户可以读 | 能读文件内容 |

文件属于 root 没关系，只要"其他用户"那三位有 `r`（目录还要有 `x`）就行。`sudo cp` 复制出来默认就是这样。

### 🔍 拆解：index.html 里写了什么

```bash
ubuntu@web01:~$ grep -E 'title|script|stylesheet' /var/www/web/index.html
```

实测输出：

```text
    <title>产品价格</title>
    <script type="module" crossorigin src="/assets/index-DbvnuHTp.js"></script>
    <link rel="stylesheet" crossorigin href="/assets/index-M61W-sng.css">
```

`index.html` 本身几乎是空的。页面上的一切都由 `/assets/index-xxx.js` 在浏览器里画出来。所以浏览器打开首页时会发出 3 个请求：`/`、`/assets/....js`、`/assets/....css`。

文件名里的 `DbvnuHTp` 是按文件内容算出来的。代码一改，下次打包文件名就变。这样浏览器缓存里的旧文件不会被误用（第 21 章的缓存设置就利用了这一点）。

### 发布新版本

以后每次发布都是同样几步。9.2 节的实验还要用 `~/dist`，**现在先不执行**，学完本章再照着做。**先清空旧文件再复制**，否则旧的 `index-xxx.js` 会一直堆在 `assets` 里：

```bash
ubuntu@web01:~$ sudo rm -rf /var/www/web/*
ubuntu@web01:~$ sudo cp -r ~/dist/. /var/www/web/
ubuntu@web01:~$ rm -rf ~/dist
```

最后一行删掉家目录里的临时副本，下次 `scp -r dist` 就不会变成 `~/dist/dist`（第 2 章 2.2 节）。

`rm -rf /var/www/web/*` 写错一个字符就可能删错地方，执行前看清楚。清空到复制完成之间有几秒钟网站是空的；要做到不中断，第 22 章介绍"新目录 + 软链接切换"的做法。

### 什么时候不该这样部署

| 情况 | 原因 |
|---|---|
| 前端用的是服务器端渲染框架（Next.js 等需要 `npm start` 运行的） | 那不是静态文件，要用 node 运行，再像第 12 章那样让 nginx 反向代理过去 |
| 页面和 .NET 程序已经打包在一起（React 输出到 .NET 的 `wwwroot`） | 静态文件由 .NET 程序给，nginx 只做反向代理即可。不过让 nginx 直接给静态文件更快，第 13 章就是这样分工的 |

---

## 9.2 刷新就 404：单页面应用的路由回退

### 白话定义

React Router 这类前端路由，网址变化时**并不真的向服务器要新页面**，而是由浏览器里的 JS 换掉页面内容。这种只有一个 HTML 的网站叫单页面应用（SPA，single-page application）。

问题出在"直接打开"或"刷新"一个网址时：浏览器会真的去问服务器要 `/about`。硬盘上没有 `about` 这个文件，nginx 就回 404。解决办法：找不到的网址一律返回 `index.html`，让 JS 启动后自己看网址显示对应的页面。这叫路由回退（fallback）。

### 🖼 图解

```mermaid
graph TB
    A["在页面里点链接到 /about"] --> B["JS 换内容<br/>不请求服务器，正常"]
    C["刷新 /about 或直接打开"] --> D["浏览器请求 GET /about"]
    D --> E{"try_files 最后一项"}
    E -->|"=404"| F["404，页面打不开"]
    E -->|"/index.html"| G["返回 index.html<br/>JS 启动后显示关于页"]
```

### 💻 动手

**步骤 1**：先用"普通网站"的写法，在 Windows 上新建 `web.conf`：把下面配置里 `location /` 的 `try_files` 暂时写成 `try_files $uri $uri/ =404;`。

完整配置（仓库 [`code/ch09/web.conf`](../code/ch09/web.conf)，这是改好以后的版本）：

```nginx
# /etc/nginx/sites-available/web：React 页面站点（第 9 章）
server {
    listen 80 default_server;
    listen [::]:80 default_server;

    server_name _;

    root /var/www/web;
    index index.html;

    # 页面路由：/about、/products/2 在硬盘上都没有对应文件，一律交给 index.html，
    # 由 React Router 在浏览器里决定显示哪个页面
    location / {
        try_files $uri $uri/ /index.html;
    }

    # 打包出来的 JS、CSS：找不到就是 404，不能退回 index.html，
    # 否则浏览器会把一个 HTML 页面当成脚本执行
    location /assets/ {
        try_files $uri =404;
    }
}
```

**步骤 2**：上传、放进 `sites-available`，停用 `price`、启用 `web`（第 7 章的做法）：

```powershell
PS D:\nginx-study> scp web.conf ubuntu@192.168.1.50:~/
```

```bash
ubuntu@web01:~$ sudo cp ~/web.conf /etc/nginx/sites-available/web
ubuntu@web01:~$ sudo rm /etc/nginx/sites-enabled/price
ubuntu@web01:~$ sudo ln -s /etc/nginx/sites-available/web /etc/nginx/sites-enabled/
ubuntu@web01:~$ sudo nginx -t
nginx: the configuration file /etc/nginx/nginx.conf syntax is ok
nginx: configuration file /etc/nginx/nginx.conf test is successful
ubuntu@web01:~$ sudo systemctl reload nginx
```

`price` 和 `web` 都写了 `default_server`，所以必须先停用 `price`，否则 `nginx -t` 报"重复的默认站点"（第 7 章）。

**步骤 3**：首页和 JS 文件都正常（实测）：

```bash
ubuntu@web01:~$ curl -sI http://192.168.1.50/assets/index-DbvnuHTp.js | grep -E 'HTTP|Content-Type|Content-Length'
HTTP/1.1 200 OK
Content-Type: application/javascript
Content-Length: 258424
```

浏览器打开 `http://192.168.1.50`：

![React 产品列表](images/ch09-React产品列表.png)

*图 9-1：nginx 托管的 React 页面（无头浏览器实测截图）。*

点"关于"，页面正常切换。现在按 F5 刷新：

```bash
ubuntu@web01:~$ curl -sI http://192.168.1.50/about | head -1
HTTP/1.1 404 Not Found
```

实测输出，浏览器里显示的就是第 3 章见过的 nginx 404 页面。

**步骤 4**：把 `try_files` 改成 `try_files $uri $uri/ /index.html;`（也就是上面的完整配置），检查、reload，再试（实测）：

```bash
ubuntu@web01:~$ curl -s -o /dev/null -w '%{http_code}\n' http://192.168.1.50/about
200
ubuntu@web01:~$ curl -s http://192.168.1.50/products/2 | grep title
    <title>产品价格</title>
```

`/products/2` 返回的是 `index.html`（标题是"产品价格"）。浏览器里刷新 `/products/2`，JS 启动后读网址，显示第 2 个产品：

![产品详情](images/ch09-产品详情.png)

*图 9-2：直接打开 `http://192.168.1.50/products/2`（无头浏览器实测截图）。*

### 🔍 拆解：为什么还要单独写 location /assets/

`/assets/` 下的文件都是真实存在的。单独给它一条 `try_files $uri =404;`，是为了**找不到的时候不退回 index.html**。实测对比，请求一个不存在的旧 JS 文件 `/assets/index-OLD123.js`：

| 配置 | 结果 |
|---|---|
| 有 `location /assets/ { try_files $uri =404; }` | `404`，`Content-Type: text/html` |
| 没有它（`/assets/` 也走 `location /` 的回退） | `200`，`Content-Type: text/html`，内容是 `index.html` |

第二种情况什么时候会发生：用户的浏览器开着旧页面，你发布了新版本，旧的 JS 文件被删了。旧页面再去加载某个旧文件，拿到的是 200 的 HTML。浏览器会拒绝执行，开发者工具里报类似 "Expected a JavaScript module script but the server responded with a MIME type of text/html" 的错误，页面白屏，而服务器日志里全是 200，很难查。有了这条 location，日志里能看到清楚的 404。

> ⚠️ 浏览器控制台的报错文字未实机验证，以你看到的为准。

### 改坏一处试试（1）：普通网站也用了 /index.html 回退

第 8 章演示过：`price` 这种普通网站把最后一项写成 `/index.html`，打错的网址全都返回首页、状态码 200。路由回退**只用于单页面应用**。

### 改坏一处试试（2）：网站目录直接指向家目录

"反正文件已经在 `~/dist` 了，让 nginx 直接读那里不就省一步？"用 `sudo nano -l /etc/nginx/sites-available/web` 把第 8 行 `root /var/www/web;` 改成 `root /home/ubuntu/dist;`，`sudo nginx -t && sudo systemctl reload nginx` 后访问：

```bash
ubuntu@web01:~$ curl -sI http://192.168.1.50/ | head -1
HTTP/1.1 500 Internal Server Error
ubuntu@web01:~$ curl -sI http://192.168.1.50/assets/index-DbvnuHTp.js | head -1
HTTP/1.1 404 Not Found
```

实测输出。看错误日志（实测，同样的行重复了很多次，这里只留两种）：

```text
2026/12/11 06:55:49 [crit] 76#76: *1 stat() "/home/ubuntu/dist/assets/index-DbvnuHTp.js" failed (13: Permission denied), client: 192.168.1.50, server: _, request: "HEAD /assets/index-DbvnuHTp.js HTTP/1.1", host: "192.168.1.50"
2026/12/11 06:55:49 [error] 77#77: *2 rewrite or internal redirection cycle while internally redirecting to "/index.html", client: 192.168.1.50, server: _, request: "HEAD / HTTP/1.1", host: "192.168.1.50"
```

`Permission denied`：www-data 读不到。用 `namei -l` 把路径上每一层的权限列出来：

```bash
ubuntu@web01:~$ namei -l /home/ubuntu/dist/index.html
```

实测输出：

```text
f: /home/ubuntu/dist/index.html
drwxr-xr-x root   root   /
drwxr-xr-x root   root   home
drwxr-x--- ubuntu ubuntu ubuntu
drwxr-xr-x ubuntu ubuntu dist
-rw-r--r-- ubuntu ubuntu index.html
```

问题在第三行：Ubuntu 新建用户的家目录是 `drwxr-x---`（750），"其他用户"三位是 `---`，www-data 连门都进不去，里面的文件权限再宽也没用。

为什么首页是 500 不是 403：首页走的是 `try_files $uri $uri/ /index.html`，三样都"找不到"（其实是没权限看），于是一直转向 `/index.html`，转成了死循环。同样的权限问题，在不同的配置下表现成 403、404、500 都有可能，**看 error.log 里的 `Permission denied` 才是确定的判断方法**。

改法：不要把网站放在家目录里，按步骤 4 放到 `/var/www`。不要为了让 nginx 能读而执行 `chmod 755 ~`，那样服务器上所有用户都能看你家目录里的东西。

把第 8 行改回 `root /var/www/web;`，再 `sudo nginx -t && sudo systemctl reload nginx`，首页恢复 200。

### 改坏一处试试（3）：某个文件权限不对

```bash
ubuntu@web01:~$ sudo chmod 600 /var/www/web/index.html
ubuntu@web01:~$ curl -sI http://192.168.1.50/ | head -1
HTTP/1.1 403 Forbidden
ubuntu@web01:~$ sudo tail -1 /var/log/nginx/error.log
2026/12/11 06:55:37 [error] 92#92: *2 open() "/var/www/web/index.html" failed (13: Permission denied), client: 192.168.1.50, server: _, request: "HEAD / HTTP/1.1", host: "192.168.1.50"
ubuntu@web01:~$ sudo chmod 644 /var/www/web/index.html
ubuntu@web01:~$ curl -sI http://192.168.1.50/ | head -1
HTTP/1.1 200 OK
```

实测输出。`600` 只有属主 root 能读。文件从别处带着严格权限复制过来时会这样，`sudo chmod 644` 改回来即可。整个目录一次修正：

```bash
ubuntu@web01:~$ sudo find /var/www/web -type d -exec chmod 755 {} +
ubuntu@web01:~$ sudo find /var/www/web -type f -exec chmod 644 {} +
```

| 部分 | 含义 |
|---|---|
| `find /var/www/web` | 从这个目录开始，把里面所有的文件和子目录都找出来 |
| `-type d` / `-type f` | 只要目录 / 只要普通文件 |
| `-exec chmod 755 {} +` | 对找到的每一个执行 `chmod 755`，`{}` 代表找到的文件名，`+` 表示命令到此结束（一次交给 chmod 一批文件） |

两个实验都做完了，删掉家目录里的临时副本，免得下次上传时变成 `~/dist/dist`：

```bash
ubuntu@web01:~$ rm -rf ~/dist
```

### 什么时候不该用路由回退

| 情况 | 原因 |
|---|---|
| 前端路由用的是 `HashRouter`（网址像 `/#/about`） | `#` 后面的部分浏览器根本不发给服务器，服务器只会收到 `/`，不需要回退 |
| 网站里既有 React 页面，又有一些独立的旧页面或下载文件 | 回退会把所有打错的网址都变成 200。给 React 单独划一个路径（比如 `/app/`）更清楚 |

---

## 9.3 alias：让某个网址指向另一个目录

### 白话定义

`root` 的规则是：**文件路径 = root + 完整的请求路径**。`alias` 的规则是：**文件路径 = alias + 请求路径中去掉 location 前缀后剩下的部分**。

| 请求 `/manual/guide.html` | 写法 | nginx 去找 |
|---|---|---|
| `location /manual/ { root /srv/manual; }` | root 拼上完整路径 | `/srv/manual/manual/guide.html` |
| `location /manual/ { alias /srv/manual/; }` | 去掉 `/manual/` 再拼 | `/srv/manual/guide.html` |

### 业务里的场景

操作手册由另一个部门维护，放在 `/srv/manual`，不在 React 的 `dist` 里，每次发布 React 时也不会被清空。想通过 `http://192.168.1.50/manual/guide.html` 访问它。

和 IIS 对照：这就是在网站下面加一个"虚拟目录"，别名 `manual`，物理路径 `D:\manual`。

### 💻 动手

**步骤 1**：准备手册文件：

```bash
ubuntu@web01:~$ sudo mkdir -p /srv/manual
ubuntu@web01:~$ echo '<h1>操作手册</h1>' | sudo tee /srv/manual/guide.html
<h1>操作手册</h1>
```

**步骤 2**：先用 `root` 试（多数人的第一反应）。`sudo nano -l /etc/nginx/sites-available/web`，光标移到第 16 行（`location /` 块结束后的空行，下面就是 `location /assets/` 的注释），输入：

```nginx
    location /manual/ {
        root /srv/manual;
    }
```

保存退出，`sudo nginx -t && sudo systemctl reload nginx` 后访问（实测）：

```bash
ubuntu@web01:~$ curl -sI http://192.168.1.50/manual/guide.html | head -1
HTTP/1.1 404 Not Found
ubuntu@web01:~$ sudo tail -1 /var/log/nginx/error.log
2026/12/11 06:55:38 [error] 115#115: *4 open() "/srv/manual/manual/guide.html" failed (2: No such file or directory), client: 192.168.1.50, server: _, request: "HEAD /manual/guide.html HTTP/1.1", host: "192.168.1.50"
```

日志把 nginx 实际找的路径写得清清楚楚：多了一层 `manual`。

**步骤 3**：再次 `sudo nano -l /etc/nginx/sites-available/web`，把刚加的 `root /srv/manual;` 改成 `alias`，**末尾带斜杠**：

```nginx
    location /manual/ {
        alias /srv/manual/;
    }
```

检查、reload（实测）：

```bash
ubuntu@web01:~$ curl http://192.168.1.50/manual/guide.html
<h1>操作手册</h1>
```

### 改坏一处试试：alias 末尾漏了斜杠

写成 `alias /srv/manual;`（location 是 `/manual/`，带斜杠），实测：

```bash
ubuntu@web01:~$ curl -sI http://192.168.1.50/manual/guide.html | head -1
HTTP/1.1 404 Not Found
ubuntu@web01:~$ sudo tail -1 /var/log/nginx/error.log
2026/12/11 06:55:40 [error] 141#141: *6 open() "/srv/manualguide.html" failed (2: No such file or directory), client: 192.168.1.50, server: _, request: "HEAD /manual/guide.html HTTP/1.1", host: "192.168.1.50"
```

`/manual/` 被去掉后剩下 `guide.html`，直接拼在 `/srv/manual` 后面，变成了 `/srv/manualguide.html`。规则：**location 末尾有 `/`，alias 末尾也要有 `/`**。做完改回 `alias /srv/manual/;`，检查、reload，练习 2 要用。

三种写法的拼接过程放在一起看：

```mermaid
graph TB
    A["请求 /manual/guide.html<br/>进了 location /manual/"] --> B{"写的是"}
    B -->|"root /srv/manual"| C["root + 完整路径<br/>/srv/manual/manual/guide.html<br/>多一层，404"]
    B -->|"alias"| D{"alias 末尾有 / 吗"}
    D -->|"有：/srv/manual/"| E["去掉 /manual/ 再拼<br/>/srv/manual/guide.html<br/>200"]
    D -->|"没有：/srv/manual"| F["/srv/manualguide.html<br/>少一个斜杠，404"]
```

遇到 404 时不用猜，`sudo tail -1 /var/log/nginx/error.log` 里 `open()` 后面的路径就是 nginx 实际找的文件。

### 什么时候不该用 alias

| 情况 | 原因 |
|---|---|
| 目录名和网址一致，比如 `/files/` 对应 `/var/www/price/files/` | 不需要单独写，`root /var/www/price;` 自然就能找到 |
| 网址前缀和目录名相同，只是在另一个父目录下（`/manual/` → `/srv/manual/`） | 也可以写 `root /srv;`，效果一样，不用记斜杠规则 |

---

## 🧱 类比

| 概念 | 日常生活里的样子 |
|---|---|
| dist 和网站目录 | 印刷厂（npm run build）把稿子印成成品，你只把成品送到门店货架（/var/www/web），草稿留在自己办公室 |
| 家目录 750 | 你的办公室门锁着，店员（www-data）进不去，柜子里的东西摆得再整齐也拿不到 |
| 路由回退 | 商场里只有一个总服务台：顾客不管说要去哪个店，都先领到服务台，服务台再带他过去 |
| alias | 门店墙上贴着"操作手册请到隔壁仓库 B 取"，地址换成另一处 |

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 点链接正常，刷新 `/about` 就 404（实测） | `try_files` 最后一项是 `=404`，没有路由回退 | 单页面应用写 `try_files $uri $uri/ /index.html;` |
| `root` 指向家目录，首页 500、JS 404，日志 `stat() ... failed (13: Permission denied)`（实测） | 家目录是 750，www-data 进不去 | 网站文件放 `/var/www/` 下；用 `namei -l 路径` 看哪一层拦住了 |
| 403，日志 `open() ... failed (13: Permission denied)`（实测） | 文件权限是 600 之类，其他用户不能读 | `sudo chmod 644 文件`；目录 `755` |
| 发布后页面白屏，日志里 JS 请求都是 200 | 旧 JS 文件被删，`/assets/` 也走了 index.html 回退 | 给 `/assets/` 单独写 `try_files $uri =404;` |
| 复制后多出 `/var/www/web/dist/` | 用了 `cp -r ~/dist /var/www/web/` | 用 `cp -r ~/dist/. /var/www/web/` |
| `/manual/` 404，日志里路径是 `/srv/manual/manual/...` 或 `/srv/manualguide.html`（实测） | `alias` 写成了 `root`；或 alias 末尾漏了 `/` | `location /manual/ { alias /srv/manual/; }` |

遇到 403、500 或怀疑是权限问题时，按这个顺序查：

```mermaid
graph TB
    A["403 / 404 / 500<br/>怀疑是权限"] --> B{"error.log 里有<br/>Permission denied 吗"}
    B -->|"没有"| C["不是权限问题<br/>看日志里的路径和原因"]
    B -->|"有"| D["namei -l 日志里的路径<br/>看每一层"]
    D --> E{"哪一层的最后三位<br/>缺 r 或 x"}
    E -->|"某个目录缺 x<br/>（比如家目录 750）"| F["文件移到 /var/www<br/>或给那层目录 755"]
    E -->|"文件缺 r（600）"| G["sudo chmod 644 文件"]
```

---

## 🎯 动手练习

**练习 1：发布第二个版本**

在 React 项目的 `src/App.tsx` 里，把 `/about` 页面的文字改成"这是第 2 版。"。重新打包、上传、按 9.1 节"发布新版本"的步骤发布。

验收标准：

- 浏览器刷新 `http://192.168.1.50/about` 显示新文字；
- `ls /var/www/web/assets` 里只有新的 2 个文件，没有旧的 `index-DbvnuHTp.js`；
- `curl -sI http://192.168.1.50/assets/index-DbvnuHTp.js | head -1` 显示 404。

**练习 2：给手册目录加文件清单**

`/srv/manual` 里再放一个 `faq.html`（内容 `<h1>常见问题</h1>`）。让 `http://192.168.1.50/manual/` 列出手册目录里的所有文件。

验收标准：`curl http://192.168.1.50/manual/` 的输出里能看到 `guide.html` 和 `faq.html` 两个链接；`curl http://192.168.1.50/manual/faq.html` 显示 `<h1>常见问题</h1>`。

卡住了看文末参考答案。

---

## 📌 一句话总结

dist 放 /var/www，单页面用 /index.html 回退，assets 找不到就 404。

## 下一章

一台服务器上现在只有一个网站。下一章让 `price` 和 `web` 两个网站同时在 80 端口运行，按访问的域名区分。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

思路：代码一改，打包出来的 JS 文件名就变；先清空再复制，旧文件就不会留下。

```powershell
PS D:\nginx-study\price-web> notepad src\App.tsx
PS D:\nginx-study\price-web> npm run build
PS D:\nginx-study\price-web> scp -r dist ubuntu@192.168.1.50:~/
```

`App.tsx` 里要改的一行：

```tsx
        <Route path="/about" element={<p>这是第 2 版。</p>} />
```

```bash
ubuntu@web01:~$ ls ~/dist/assets
ubuntu@web01:~$ sudo rm -rf /var/www/web/*
ubuntu@web01:~$ sudo cp -r ~/dist/. /var/www/web/
ubuntu@web01:~$ rm -rf ~/dist
ubuntu@web01:~$ ls /var/www/web/assets
ubuntu@web01:~$ curl -sI http://192.168.1.50/assets/index-DbvnuHTp.js | head -1
HTTP/1.1 404 Not Found
```

最后一条是 404 而不是 200，正是 `location /assets/` 那条 `=404` 的作用。只改网站文件不用 reload nginx。

> ⚠️ 第 2 版打包出来的文件名取决于你的修改，这里没有列出。

### 练习 2

思路：在 `location /manual/` 里加 `autoindex on;`（第 8 章）。目录里没有 `index.html`，nginx 就列出文件清单。

```bash
ubuntu@web01:~$ echo '<h1>常见问题</h1>' | sudo tee /srv/manual/faq.html
ubuntu@web01:~$ sudo nano -l /etc/nginx/sites-available/web
```

```nginx
    location /manual/ {
        alias /srv/manual/;
        autoindex on;
    }
```

```bash
ubuntu@web01:~$ sudo nginx -t
ubuntu@web01:~$ sudo systemctl reload nginx
ubuntu@web01:~$ curl http://192.168.1.50/manual/
```

输出中包含：

```html
<a href="faq.html">faq.html</a>
<a href="guide.html">guide.html</a>
```

完整配置在 [`code/ch09/answers/web-manual.conf`](../code/ch09/answers/web-manual.conf)。
