# 第 16 章 用 nginx 发布前端页面

## 这一章解决什么问题

前端用 React 写，开发时运行的是 Vite 的开发服务器，正式发布要先 `npm run build` 构建出一个 `dist` 目录，再把它交给网页服务器。这一步通常出两类问题：一是服务器上要装 Node.js 才能构建，版本还得对；二是页面能打开，可是在 `/about` 这种地址上按 F5 刷新，或者把这个地址发给同事，打开就是 404。

这一章用第 14、15 章的多阶段构建：Node.js 镜像负责构建，nginx 镜像负责发布。顺带学会写 nginx 的配置文件，用 `try_files` 解决刷新 404。

## 开始之前

- 第 13 章：nginx 镜像的网页目录是 `/usr/share/nginx/html`，配置在 `/etc/nginx/conf.d/default.conf`。
- 第 14、15 章：多阶段构建，先复制依赖清单再复制源代码，`.dockerignore`。
- **Ubuntu 上不需要安装 Node.js**，项目创建和构建都在容器里完成。
- 本章的项目放在主目录下的 `price-web` 目录（仓库里是 `code/ch16/price-web/`）。

本章有 3 个新概念：**nginx 配置文件的结构**、**try_files（单页应用的刷新问题）**、**nginx -t 检查配置**。

> 💡 本章输出是实测的：Node.js 24.24.0，create-vite 9.4.0，React 19.3.1，Vite 8.4.2，TypeScript 7.0。

---

## 16.1 用容器创建 React 项目

在主目录执行（不需要先 `cd` 进项目目录，因为它还不存在）：

```bash
cd ~
docker run --rm -v ./:/w -w /w -e CI=1 node:24 sh -c 'npm create vite@latest price-web -- --template react-ts --no-interactive && cd price-web && npm install'
```

| 部分 | 作用 |
|---|---|
| `-v ./:/w -w /w` | 把主目录挂进容器的 `/w`，并作为工作目录，生成的项目就落在你的主目录里 |
| `-e CI=1` | 告诉 npm 这是自动化环境，少问问题 |
| `npm create vite@latest price-web -- --template react-ts --no-interactive` | 用 Vite 创建一个 React + TypeScript 项目，不进入交互问答 |
| `npm install` | 安装依赖，同时生成 `package-lock.json`（下面的 Dockerfile 需要它） |

![用 node:24 临时容器在挂载进去的主目录里创建项目，文件留在主机上](images/ch16-create-project.png)

关键输出：

```text
create-vite v9.4.0
│
◇  Scaffolding project in /w/price-web...
│
└  Done. Now run:
……
found 0 vulnerabilities
```

容器里是 root，生成的文件属于 root。把属主改回自己，方便以后编辑：

```bash
sudo chown -R $USER:$USER ~/price-web
cd ~/price-web
```

### 改成价格页

模板里的示例页面用不到，删掉，换成价格表：

```bash
rm -rf src/assets src/App.css public/icons.svg
nano src/App.tsx
```

```tsx
// src/App.tsx：价格查询页（第 16 章：数据写在前端，第 17 章改成从 /api 读取）
type Product = {
  id: number
  code: string
  name: string
  price: number
}

const products: Product[] = [
  { id: 1, code: 'P-001', name: '彩超主机 X5', price: 680000 },
  { id: 2, code: 'P-002', name: '凸阵探头 C5-1', price: 45000 },
  { id: 3, code: 'P-003', name: '耦合剂 250ml', price: 18.5 },
]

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

function About() {
  return <p>价格查询系统，前端用 React 19 构建，由 nginx 容器发布。</p>
}

export default function App() {
  // 根据浏览器地址栏的路径决定显示哪一页：/about 显示“关于”，其他显示价格表
  const path = window.location.pathname

  return (
    <main>
      <h1>超声产品价格表</h1>
      <nav>
        <a href="/">价格表</a>
        <a href="/about">关于</a>
      </nav>
      {path === '/about' ? <About /> : <ProductTable items={products} />}
    </main>
  )
}
```

```bash
nano src/index.css
```

```css
/* src/index.css */
body { font-family: sans-serif; margin: 40px; color: #222; }
h1 { color: #1565c0; }
nav a { margin-right: 16px; }
table { border-collapse: collapse; margin-top: 16px; }
th, td { border: 1px solid #bbb; padding: 6px 16px; }
th { background: #e3f2fd; }
td.num { text-align: right; }
```

再做两处小改动：`index.html` 里把 `lang="en"` 改成 `lang="zh-CN"`、`<title>` 改成 `价格查询`；打开 `tsconfig.app.json`，确认 `compilerOptions` 里有 `"strict": true,`（TypeScript 的严格检查，模板默认已经打开，不用再加）。`src/main.tsx` 用模板自带的，不用改。

这个页面没有用路由库，而是直接读 `window.location.pathname`：地址是 `/about` 就显示“关于”。这是最简单的“前端自己决定显示哪一页”的写法，用 React Router 等路由库时原理一样，16.4 节的刷新问题也一样会出现。

## 16.2 nginx 配置文件

### 🖼 图解

![nginx 配置文件 default.conf 里 server、listen、server_name、root、index、location 各管什么](images/ch16-conf.png)

### 💻 动手

```bash
mkdir nginx
nano nginx/default.conf
```

```nginx
# nginx/default.conf：发布 React 构建结果
server {
    listen 80;
    server_name _;

    # 网页文件所在的目录（Dockerfile 把 dist 复制到这里）
    root /usr/share/nginx/html;
    index index.html;

    location / {
        # 先找同名文件，再找同名目录，都没有就返回 index.html，交给 React 处理
        try_files $uri $uri/ /index.html;
    }
}
```

### 🔍 看结果：这几行是什么意思

nginx 配置由**指令**组成，每条指令以分号结尾；`server { }`、`location { }` 这种带花括号的叫**块**，块里面再写指令。

| 指令 | 意思 | 对比你熟悉的 IIS |
|---|---|---|
| `server { }` | 一个网站 | IIS 里的一个网站 |
| `listen 80;` | 在哪个端口等待访问 | 网站绑定的端口 |
| `server_name _;` | 网站的域名。`_` 只是一个占位名，不匹配任何真实域名；这里只有这一个网站，所以无论用什么域名访问都由它处理 | 绑定里的主机名 |
| `root /usr/share/nginx/html;` | 网页文件的根目录 | 网站的物理路径 |
| `index index.html;` | 访问目录时默认返回的文件 | 默认文档 |
| `location / { }` | 对某一类地址的处理规则，`/` 匹配所有地址 | 类似 URL 重写规则的匹配条件 |
| `try_files ...;` | 按顺序尝试找文件，16.4 节细讲 | 类似 URL 重写的“文件不存在时重写到某个地址” |

和第 13 章练习 2 的配置相比，这个配置多了 `try_files`，少了 `/health`。

## 16.3 前端的多阶段 Dockerfile

### 🖼 图解

![第 1 阶段 Node.js 执行 npm ci 和 npm run build 生成 dist，第 2 阶段 nginx 只拿 dist](images/ch16-build.png)

### 💻 动手

```bash
nano Dockerfile
```

```dockerfile
# Dockerfile：多阶段构建 React 前端，用 nginx 发布
# ---------- 第 1 阶段：用 Node.js 构建 ----------
FROM node:24 AS build
WORKDIR /src

# 先只复制依赖清单并安装：package*.json 不变时，这一层用缓存
COPY package.json package-lock.json ./
RUN npm ci

# 再复制源代码，构建出 dist 目录
COPY . .
RUN npm run build

# ---------- 第 2 阶段：nginx 发布 dist ----------
FROM nginx:1.30

# 用自己的 nginx 配置替换默认配置
COPY nginx/default.conf /etc/nginx/conf.d/default.conf

# 只拿构建结果，Node.js 和源代码都不进最终镜像
COPY --from=build /src/dist /usr/share/nginx/html

EXPOSE 80
```

```bash
nano .dockerignore
```

```text
# .dockerignore（前端项目）
node_modules/
dist/
.vscode/
Dockerfile
.dockerignore
```

| 要点 | 说明 |
|---|---|
| `npm ci` 而不是 `npm install` | `ci` 严格按 `package-lock.json` 安装，保证每次装的版本完全一样；lock 文件和 package.json 对不上时直接报错，而不是悄悄改版本 |
| `.dockerignore` 排除 `node_modules/` | 本地的 node_modules 有几十到几百 MB，而且是在你的系统上装的；镜像里要用 `npm ci` 重新装 |
| `npm run build` | 执行 package.json 里的 `"build": "tsc -b && vite build"`：先用 TypeScript 检查类型，再用 Vite 打包 |

### 构建

```bash
time docker build -t price-web:1.0 .
```

```text
……
#11 [build 4/6] RUN npm ci
#11 1.808 added 28 packages, and audited 29 packages in 1s
……
#11 DONE 2.0s

#12 [build 5/6] COPY . .
#12 DONE 0.0s

#13 [build 6/6] RUN npm run build
#13 0.535 > price-web@0.0.0 build
#13 0.535 > tsc -b && vite build
#13 0.848 vite v8.4.2 building client environment for production...
#13 0.858 transforming...
#13 0.906 ✓ 16 modules transformed.
#13 0.927 rendering chunks...
#13 0.962 computing gzip size...
#13 0.966 dist/index.html                   0.46 kB │ gzip:  0.31 kB
#13 0.966 dist/assets/index-C29gdoUB.css    0.23 kB │ gzip:  0.18 kB
#13 0.966 dist/assets/index-tBHp5tAR.js   220.04 kB │ gzip: 69.04 kB
#13 0.966 ✓ built in 117ms
#13 DONE 1.0s

#14 [stage-1 3/3] COPY --from=build /src/dist /usr/share/nginx/html
#14 DONE 0.0s
……
real	0m4.644s
```

（实测时 node:24 和 nginx:1.30 镜像已经下载好了。node:24 约 400 MB，第一次要等它下载。）

### 🔍 看结果

```bash
docker run --rm --entrypoint ls price-web:1.0 -R /usr/share/nginx/html
```

```text
/usr/share/nginx/html:
50x.html
assets
favicon.svg
index.html

/usr/share/nginx/html/assets:
index-C29gdoUB.css
index-tBHp5tAR.js
```

| 文件 | 说明 |
|---|---|
| `index.html` | 唯一的 HTML 页面，页面里引用了下面的 JS 和 CSS |
| `assets/index-tBHp5tAR.js` | 所有 React 代码打包成的一个文件，文件名里的 `tBHp5tAR` 是根据内容算出来的，内容变了名字就变 |
| `favicon.svg` | 从 `public/` 原样复制过来的图标 |
| `50x.html` | nginx 镜像自带的错误页，留着没关系 |

整个网站就这么几个静态文件。**React 程序是在浏览器里运行的**，nginx 只负责把这些文件发给浏览器。

## 16.4 运行，以及刷新 404 的问题

### 💻 动手

```bash
docker run -d --name web -p 8080:80 price-web:1.0
curl -s http://localhost:8080/ | head -12
```

```text
<!doctype html>
<html lang="zh-CN">
  <head>
    <meta charset="UTF-8" />
    <link rel="icon" type="image/svg+xml" href="/favicon.svg" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>价格查询</title>
    <script type="module" crossorigin src="/assets/index-tBHp5tAR.js"></script>
    <link rel="stylesheet" crossorigin href="/assets/index-C29gdoUB.css">
  </head>
  <body>
    <div id="root"></div>
```

`curl` 只拿到一个空的 `<div id="root"></div>`，表格是浏览器执行 JS 后才画出来的。在浏览器里打开：

![浏览器打开 http://localhost:8080/，显示价格表](images/ch16-home.png)

点“关于”，或者直接在地址栏输入 `http://localhost:8080/about`：

![浏览器打开 http://localhost:8080/about，显示关于页](images/ch16-about.png)

```bash
curl -s -o /dev/null -w '%{http_code} %{content_type}\n' http://localhost:8080/about
```

```text
200 text/html
```

服务器上并没有 `about` 这个文件，却返回了 200，内容是 HTML。

### 🖼 图解

![请求 /about 时 try_files 依次找文件、找目录，都不存在就返回 index.html，由 React 决定显示什么](images/ch16-tryfiles.png)

### 改坏一处试试：去掉 try_files

把 `try_files` 那一行注释掉，用一个新标签重新构建、替换容器：

```nginx
    location / {
        # 先找同名文件，再找同名目录，都没有就返回 index.html，交给 React 处理
        # try_files 先去掉，看看会怎样
    }
```

```bash
docker build -t price-web:bad1 .
docker rm -f web
docker run -d --name web -p 8080:80 price-web:bad1
```

首页还是正常的（`/` 是目录，nginx 按 `index` 返回 index.html）。但打开 `/about`：

![没有 try_files 时打开 /about，nginx 返回 404 Not Found](images/ch16-about-404.png)

```bash
docker logs web 2>&1 | grep about | tail -2
```

```text
172.17.0.1 - - [11/Dec/2026:09:50:38 +0000] "GET /about HTTP/1.1" 404 555 "-" "Mozilla/5.0 (X11; Linux x86_64) AppleWebKit/537.36 (KHTML, like Gecko) HeadlessChrome/151.0.7922.10 Safari/537.36" "-"
2026/12/11 09:50:38 [error] 29#29: *3 open() "/usr/share/nginx/html/about" failed (2: No such file or directory), client: 172.17.0.1, server: _, request: "GET /about HTTP/1.1", host: "localhost:8080"
```

nginx 老老实实去找 `/usr/share/nginx/html/about` 这个文件，没找到，404。

这就是单页应用（SPA，Single Page Application：整个网站只有一个 HTML 页面，“换页”是 JS 改写页面内容）的通病：**“页面”只存在于前端代码里，服务器上没有对应的文件**。在首页点链接跳转时（用路由库的话，跳转甚至不会请求服务器）一切正常，一旦直接访问或刷新，请求就到了 nginx。`try_files ... /index.html` 告诉 nginx：找不到文件时一律返回 index.html，让前端代码看地址栏决定显示什么。

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | `try_files $uri $uri/ /index.html` 让 nginx 按顺序找文件，都找不到就返回 index.html，用来支持前端自己处理的地址 |
| 业务场景 | 价格系统前端用 React Router 做了 `/products/P-002` 这样的详情页地址，同事收藏了这个地址，下次直接打开也能看到详情，不会 404 |
| 反例：什么时候不该用 | 传统的多页面网站（每个地址都有对应的 HTML 文件）不需要它，用了反而会让真正不存在的地址返回首页而不是 404，排查链接错误更难。对 `/api/` 这类接口地址也不能这样回退，第 17 章会单独处理 |

## 16.5 改配置前先检查：nginx -t

nginx 配置写错一个字符，nginx 就起不来。比如 `index index.html` 后面漏了分号：

先把 try_files 改回来，再删掉 `index index.html;` 末尾的分号，构建并替换容器：

```bash
docker build -t price-web:bad2 .
docker rm -f web
docker run -d --name web -p 8080:80 price-web:bad2
docker ps -a --filter name=web --format '{{.Status}}'
docker logs web 2>&1 | tail -2
```

```text
Exited (1) 2 seconds ago
2026/12/11 09:50:43 [emerg] 1#1: directive "index" is not terminated by ";" in /etc/nginx/conf.d/default.conf:10
nginx: [emerg] directive "index" is not terminated by ";" in /etc/nginx/conf.d/default.conf:10
```

容器启动后马上退出。`[emerg]` 是 nginx 最严重的错误级别，后面写清了原因（指令没有用分号结束）、文件和行号（第 10 行）。实际上漏分号的是第 8 行 `index index.html`，nginx 一直读到第 10 行的 `location` 才发现上一条指令没结束（中间第 9 行是空行），所以**报错行号经常在出错位置的后面几行**，要往上找。

不用等构建完镜像，在构建之前就能检查。用 nginx 镜像临时起一个容器，把配置文件挂进去，运行 `nginx -t`（test，检查配置）：

```bash
docker run --rm -v ./nginx/default.conf:/etc/nginx/conf.d/default.conf:ro nginx:1.30 nginx -t
```

```text
/docker-entrypoint.sh: /docker-entrypoint.d/ is not empty, will attempt to perform configuration
……（启动脚本的提示，可以忽略）
2026/12/11 09:50:39 [emerg] 1#1: directive "index" is not terminated by ";" in /etc/nginx/conf.d/default.conf:10
nginx: [emerg] directive "index" is not terminated by ";" in /etc/nginx/conf.d/default.conf:10
nginx: configuration file /etc/nginx/nginx.conf test failed
```

改对以后：

```text
nginx: the configuration file /etc/nginx/nginx.conf syntax is ok
nginx: configuration file /etc/nginx/nginx.conf test is successful
```

（在运行中的容器里也可以 `docker exec web nginx -t`，实测输出就是上面这两行。）

![改 nginx 配置后先用临时容器 nginx -t 检查，通过再构建镜像](images/ch16-nginx-t.png)

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | `nginx -t` 只检查配置文件的语法和引用，不启动网站，有错就报出文件和行号 |
| 业务场景 | 每次改完 nginx 配置先跑一遍 `nginx -t`，确认 `test is successful` 再构建镜像、替换容器，正式网站不会因为一个分号停掉 |
| 反例：什么时候不该用 | `nginx -t` 只能发现“写法”错误，发现不了“意思”错误：比如 root 目录写错、try_files 漏了，语法都是对的，要靠访问测试才能发现 |

```bash
docker rm -f web
```

---

## 🧱 类比

| 东西 | 日常生活里的类比 |
|---|---|
| `dist` 目录 | 印好的宣传册：内容已经定了，发出去就行 |
| nginx | 前台的分发员，按请求把对应的那一页递给你 |
| 单页应用 | 一本“活页册”：只有一个封面，翻到哪一页由册子里的机关（JS）决定 |
| try_files | 分发员的规则：要的那页找不到，就把整本册子给你，你自己翻 |
| `nginx -t` | 印刷前的校对，错别字先挑出来 |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 首页正常，刷新 `/about` 这类地址 404 | 单页应用的地址在服务器上没有对应文件，nginx 配置里没有 `try_files ... /index.html` | location / 里加 `try_files $uri $uri/ /index.html;` |
| 容器启动就退出，日志 `[emerg] ... in /etc/nginx/conf.d/default.conf:10` | nginx 配置写错（常见：漏分号、花括号不配对、指令拼错） | 按报错的文件和行号（以及上一行）检查；构建前先用 `nginx -t` 检查 |
| `npm error` `` `npm ci` can only install packages when your package.json and package-lock.json or npm-shrinkwrap.json are in sync `` | 改了 package.json（比如手工加了一个依赖）但没有更新 lock 文件 | 在容器里重新 `npm install` 生成新的 lock 文件，一起提交 |
| `npm ci` 报找不到 `package-lock.json` | 项目里没有 lock 文件 | 先 `npm install` 生成它 |
| 构建很慢，`transferring context` 很大 | 本地的 `node_modules` 被发送给了 dockerd | `.dockerignore` 排除 `node_modules/` |
| 页面空白，浏览器开发者工具里 JS 文件 404 | `COPY --from=build` 复制的目录不对（比如复制成了 `/usr/share/nginx/html/dist/`） | 写成 `COPY --from=build /src/dist /usr/share/nginx/html`，用 `ls -R` 确认 index.html 在网页目录的根上 |
| `npm create` 生成的文件属于 root，编辑时提示没有权限 | 容器里以 root 运行 | `sudo chown -R $USER:$USER ~/price-web` |

## 🎯 动手练习

**练习 1：加一个“联系我们”页面**

在 App.tsx 里加一个 `/contact` 页面（显示一行电话号码即可），导航里加链接，构建 `price-web:1.1`。

验收标准：

- 构建输出里 `RUN npm ci` 是 `CACHED`；
- 浏览器直接打开 `http://localhost:8080/contact` 能看到电话号码；
- `curl -s -o /dev/null -w '%{http_code}\n' http://localhost:8080/contact` 输出 200。

**练习 2：让真正不存在的静态文件返回 404**

现在访问 `http://localhost:8080/assets/logo.png`（不存在的图片）也会返回 200 和 index.html，这会让排查图片丢失变困难。修改 nginx 配置：对 `/assets/` 开头的地址，找不到文件就返回 404，不回退到 index.html。

验收标准：

- `nginx -t` 显示 `test is successful`；
- `curl -s -o /dev/null -w '%{http_code}\n' http://localhost:8080/assets/no-such.js` 输出 404；
- `/about` 仍然是 200，首页的 JS 和 CSS 正常加载。

提示：`location` 可以写多个，nginx 会选匹配得最具体的那个；`try_files $uri =404;` 表示找不到就返回 404。

卡住了看文末参考答案。

## 📌 一句话总结

Node 镜像构建出 dist，nginx 镜像发布它，单页应用要配 `try_files`，改配置先 `nginx -t`。

## 下一章

前端要从后端接口读数据了。第 17 章让 nginx 把 `/api` 开头的请求转给后端容器，浏览器只认一个地址，没有跨域问题。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

### 练习 1

思路：只改了 src 下的文件，package*.json 没变，`npm ci` 用缓存；nginx 配置里已经有 try_files，新地址不用改 nginx。

App.tsx 里加一个组件，并改 App 的最后两段：

```tsx
function Contact() {
  return <p>联系电话：0571-8888 6666</p>
}

export default function App() {
  // 根据浏览器地址栏的路径决定显示哪一页
  const path = window.location.pathname

  return (
    <main>
      <h1>超声产品价格表</h1>
      <nav>
        <a href="/">价格表</a>
        <a href="/about">关于</a>
        <a href="/contact">联系我们</a>
      </nav>
      {path === '/about' ? <About /> : path === '/contact' ? <Contact /> : <ProductTable items={products} />}
    </main>
  )
}
```

```bash
docker build -t price-web:1.1 . 2>&1 | grep -A1 'npm ci'
docker rm -f web
docker run -d --name web -p 8080:80 price-web:1.1
curl -s -o /dev/null -w '%{http_code}\n' http://localhost:8080/contact
```

```text
#11 [build 4/6] RUN npm ci
#11 CACHED
200
```

### 练习 2

思路：加一个更具体的 `location /assets/`，在里面用 `try_files $uri =404;`。nginx 对请求 `/assets/xxx.js` 会选择 `/assets/` 这个更长的匹配，而 `/about` 仍然落在 `location /` 里。

```nginx
# nginx/default.conf：发布 React 构建结果（assets 目录找不到文件时返回 404）
server {
    listen 80;
    server_name _;

    root /usr/share/nginx/html;
    index index.html;

    # 构建出来的 JS、CSS：只找真实文件，找不到就 404
    location /assets/ {
        try_files $uri =404;
    }

    location / {
        try_files $uri $uri/ /index.html;
    }
}
```

```bash
docker run --rm -v ./nginx/default.conf:/etc/nginx/conf.d/default.conf:ro nginx:1.30 nginx -t
docker build -t price-web:1.2 .
docker rm -f web
docker run -d --name web -p 8080:80 price-web:1.2
curl -s -o /dev/null -w '%{http_code}\n' http://localhost:8080/assets/no-such.js
curl -s -o /dev/null -w '%{http_code}\n' http://localhost:8080/about
```

```text
nginx: the configuration file /etc/nginx/nginx.conf syntax is ok
nginx: configuration file /etc/nginx/nginx.conf test is successful
404
200
```

`=404` 是 try_files 的特殊写法：最后一项以 `=` 开头时，表示返回这个状态码。
