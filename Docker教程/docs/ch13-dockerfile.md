# 第 13 章 Dockerfile 入门：把一个静态页面做成镜像

## 这一章解决什么问题

到目前为止用的都是别人做好的镜像。第 8 章把价格页面放在主机目录里、挂进 nginx 容器，能用，但部署到另一台服务器时，要同时拷贝页面文件、记住挂载参数，漏一样就出错。

更好的做法是把**页面和 nginx 打包成一个镜像**：别人拿到这个镜像，`docker run` 就是完整的价格网站，什么文件都不用另外准备。这一章写第一个 Dockerfile，用 `docker build` 做出自己的镜像，并看清楚构建缓存是怎么让第二次构建变快的。第 14、15 章打包 .NET 和 Spring Boot 程序，用的都是本章的基础。

## 开始之前

- 第 5 章：镜像由多层组成、标签写版本号、`docker history` 看层。
- 第 8 章：目录挂载会盖住镜像里的目录。
- 本章的文件放在主目录下的 `price-site` 目录里（仓库里是 `code/ch13/price-site/`），命令都在这个目录里执行：

```bash
rm -f ~/price-site/index.html      # 第 8 章在这个目录放过一个 index.html，本章用不到，先删掉
mkdir -p ~/price-site/site
cd ~/price-site
```

本章有 3 个新概念：**Dockerfile**、**docker build 和构建上下文**、**构建缓存**。

> 💡 本章输出是实测的。`docker build` 在终端里运行时显示的是一个会不断刷新的进度框；本章贴的是加了 `--progress=plain` 或者在非终端环境下的逐行输出，内容相同，只是格式不同。

---

## 13.1 准备网页文件

两个文件放进 `site/` 目录。

```bash
nano site/index.html
```

```html
<!-- site/index.html：价格查询页（静态页面，数据写在页面里） -->
<!doctype html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <title>价格查询</title>
  <link rel="stylesheet" href="style.css">
</head>
<body>
  <h1>超声产品价格表</h1>
  <p class="ver">版本 1.0</p>
  <table>
    <tr><th>编码</th><th>名称</th><th>单价（元）</th></tr>
    <tr><td>P-001</td><td>彩超主机 X5</td><td>680,000.00</td></tr>
    <tr><td>P-002</td><td>凸阵探头 C5-1</td><td>45,000.00</td></tr>
    <tr><td>P-003</td><td>耦合剂 250ml</td><td>18.50</td></tr>
  </table>
</body>
</html>
```

```bash
nano site/style.css
```

```css
/* site/style.css */
body  { font-family: sans-serif; margin: 40px; color: #222; }
h1    { color: #1565c0; }
.ver  { color: #888; }
table { border-collapse: collapse; }
th, td { border: 1px solid #bbb; padding: 6px 16px; }
th    { background: #e3f2fd; }
td:last-child { text-align: right; }
```

## 13.2 写 Dockerfile

Dockerfile 是一个文本文件，**按顺序写明“这个镜像怎么做出来”**。文件名就叫 `Dockerfile`（D 大写，没有扩展名），放在 `~/price-site` 下，和 `site` 目录并列：

```bash
nano Dockerfile
```

```dockerfile
# Dockerfile：把 site 目录里的静态页面做成镜像
# 以官方 nginx 镜像为基础，它已经包含了 nginx 和启动方式
FROM nginx:1.30

# 把构建目录里的 site/ 复制到 nginx 的网页目录
COPY site/ /usr/share/nginx/html/

# 说明：容器里的程序用 80 端口（只是说明，不会自动映射）
EXPOSE 80
```

```bash
ls -R
```

```text
.:
Dockerfile
site

./site:
index.html
style.css
```

### 三条指令

| 指令 | 作用 | 这里的意思 |
|---|---|---|
| `FROM 镜像` | 以哪个镜像为基础。**每个 Dockerfile 都以 FROM 开头** | 在官方 nginx 1.30 镜像上加东西，nginx 本身、启动方式（CMD）都继承过来 |
| `COPY 源 目标` | 把构建目录里的文件复制进镜像 | `site/` 下的所有文件复制到 `/usr/share/nginx/html/` |
| `EXPOSE 端口` | 声明容器里的程序用哪个端口 | 只是一条说明，给使用镜像的人看，`docker run` 时仍然要自己写 `-p` |
| `# ...` | 注释 | |

和第 8 章的目录挂载对比：挂载是运行时把主机目录**盖**在镜像目录上，COPY 是构建时把文件**放进**镜像里。后者做出来的镜像自己就带着网页，不再依赖主机上的任何文件。

![目录挂载在运行时依赖主机文件，COPY 在构建时把文件放进镜像](images/ch13-mount-vs-copy.png)

## 13.3 构建镜像

### 🖼 图解

![docker build 把构建目录发给 dockerd，按 Dockerfile 逐条执行，在 nginx:1.30 上加一层，得到 price-site:1.0](images/ch13-build-flow.png)

### 💻 动手

```bash
docker build -t price-site:1.0 .
```

注意最后有一个点 `.`，前面有空格。

```text
#0 building with "default" instance using docker driver

#1 [internal] load build definition from Dockerfile
#1 transferring dockerfile: 438B done
#1 DONE 0.0s

#2 [internal] load metadata for docker.io/library/nginx:1.30
#2 DONE 0.0s

#3 [internal] load .dockerignore
#3 transferring context: 2B done
#3 DONE 0.0s

#4 [internal] load build context
#4 transferring context: 1.19kB done
#4 DONE 0.1s

#5 [1/2] FROM docker.io/library/nginx:1.30@sha256:088bc2f2861b61e57216d337d36b6efc308f17946fb3fcbe547e0e809e562e03
#5 resolve docker.io/library/nginx:1.30@sha256:088bc2f2861b61e57216d337d36b6efc308f17946fb3fcbe547e0e809e562e03 0.0s done
#5 DONE 0.2s

#6 [2/2] COPY site/ /usr/share/nginx/html/
#6 DONE 0.0s

#7 exporting to image
#7 exporting layers 0.1s done
……（几行 exporting manifest 的输出）
#7 naming to docker.io/library/price-site:1.0 done
#7 unpacking to docker.io/library/price-site:1.0 0.0s done
#7 DONE 0.3s
```

### 🔍 看结果

| 部分 | 含义 |
|---|---|
| `-t price-site:1.0` | tag，给做出来的镜像起名字和标签。按第 5 章的约定，写明版本号 |
| 最后的 `.` | **构建上下文**（build context）：把当前目录整个打包发给 dockerd，Dockerfile 里 COPY 的源路径都相对于这个目录 |
| `#1 load build definition from Dockerfile` | 读取 Dockerfile，默认在构建上下文里找名叫 `Dockerfile` 的文件 |
| `#3 load .dockerignore` | 读排除文件列表（第 15 章讲），没有就跳过 |
| `#4 transferring context: 1.19kB` | 上下文一共 1.19 kB，就是两个网页文件和 Dockerfile |
| `#5 [1/2] FROM ...` | 第 1 步：拿到基础镜像。本地已经有了，0.2 秒 |
| `#6 [2/2] COPY ...` | 第 2 步：复制文件 |
| `#7 naming to docker.io/library/price-site:1.0` | 镜像做好了，名字是 `price-site:1.0`（完整写法前面带 `docker.io/library/`） |

`[1/2]`、`[2/2]` 是要执行的构建步骤编号（FROM 是拿基础镜像，COPY 是加一层文件）。`EXPOSE` 只改镜像的配置，不需要执行什么，所以不算一步。

```bash
docker images price-site
```

```text
IMAGE            ID             DISK USAGE   CONTENT SIZE   EXTRA
price-site:1.0   4a710daeffea        248MB         66.6MB
```

248 MB 几乎都是 nginx 镜像本身。看看你加的那一层：

```bash
docker history price-site:1.0 --format 'table {{.CreatedBy}}\t{{.Size}}' | head -4
```

```text
CREATED BY                                      SIZE
EXPOSE 80/tcp                                   0B
COPY site/ /usr/share/nginx/html/ # buildkit    8.19kB
CMD ["nginx" "-g" "daemon off;"]                0B
```

最上面两行是你的 Dockerfile 产生的，`COPY` 那一层 8.19 kB；第三行开始是 nginx 镜像原来的层。`# buildkit` 表示这一层是由 BuildKit（Docker 现在用的构建引擎）构建的。

### 运行自己的镜像

```bash
docker run -d --name price -p 8080:80 price-site:1.0
curl -s http://localhost:8080 | head -5
```

```text
cf21531bdb4ffe29cc1a4d0884d521370f6dc27315a57578147be70dc363f6b9
<!-- site/index.html：价格查询页（静态页面，数据写在页面里） -->
<!doctype html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
```

没有任何 `-v`，网页就在镜像里。浏览器里打开：

![浏览器打开 http://localhost:8080，显示“超声产品价格表 版本 1.0”和三行产品价格](images/ch13-price-v1.png)

用 `docker run` 列出镜像里的网页目录，确认文件确实被复制进去了：

```bash
docker run --rm price-site:1.0 ls /usr/share/nginx/html
```

```text
50x.html
index.html
style.css
```

`index.html` 被你的文件覆盖了，`50x.html` 是 nginx 镜像原来就有的，`style.css` 是新加的。COPY 是“复制进去”，同名的覆盖，不同名的保留，这和第 8 章目录挂载“整个盖住”不一样。

镜像继承来的启动命令和端口说明：

```bash
docker image inspect price-site:1.0 --format '{{.Config.Cmd}} {{.Config.ExposedPorts}}'
```

```text
[nginx -g daemon off;] map[80/tcp:{}]
```

CMD 是从 nginx 镜像继承的（你的 Dockerfile 没写，就用基础镜像的）；EXPOSE 记录了 80。

### 改坏一处试试

**改法 1：漏了最后的点。**

```bash
docker build -t price-site:1.0
```

```text
ERROR: docker: 'docker buildx build' requires 1 argument

Usage:  docker buildx build [OPTIONS] PATH | URL | -
```

`docker build` 必须有一个构建上下文的路径（PATH）。`docker build` 现在实际上调用的是 `docker buildx build`，所以报错里写的是 buildx。

**改法 2：上下文写错了目录。** 写成 `site`：

```bash
docker build -t price-site:1.0 site
```

```text
ERROR: failed to build: failed to solve: failed to read dockerfile: open Dockerfile: no such file or directory
```

上下文是 `site` 目录，Docker 在 `site` 里找 Dockerfile，找不到。在没有 Dockerfile 的目录里执行 `docker build .` 也是这个错误。

**改法 3：COPY 的源路径写错。** 把 `site/` 写成 `sites/`：

```text
#5 [2/2] COPY sites/ /usr/share/nginx/html/
#5 ERROR: failed to calculate checksum of ref w2l4n3u86dxr23w64cpti6e0b::z0gjpzhu4inf9afil2ntcgqj7: "/sites": not found
------
Dockerfile:6
--------------------
   4 |
   5 |     # 把构建目录里的 site/ 复制到 nginx 的网页目录
   6 | >>> COPY sites/ /usr/share/nginx/html/
   7 |
   8 |     # 说明：容器里的程序用 80 端口（只是说明，不会自动映射）
--------------------
ERROR: failed to build: failed to solve: failed to compute cache key: failed to calculate checksum of ref ...: "/sites": not found
```

报错用 `>>>` 指出了出错的那一行。前面那一长串 `failed to calculate checksum` 可以不管，关键是最后的 `"/sites": not found`：上下文里没有 `sites`。

**改法 4：想复制上下文外面的文件。** 写成 `COPY ../site/ ...`，构建居然成功了，但复制进去的还是上下文里的 `site/`。BuildKit 不允许访问上下文外面的文件，`..` 到了上下文的根就不再往上走。所以**要放进镜像的文件，必须先放进构建目录里**。

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | Dockerfile 写明“以哪个镜像为底、加入哪些文件”，`docker build -t 名字:标签 目录` 按它做出新镜像 |
| 业务场景 | 价格网站每次发布做一个新版本镜像 `price-site:1.1`，服务器上只要换镜像重启容器，不用再拷文件 |
| 反例：什么时候不该用 | 内容每天都在变的文件（比如每天生成的报表、用户上传的附件）不要 COPY 进镜像，那样每次变化都要重新构建和部署，放到数据卷或挂载目录里 |

## 13.4 构建缓存

### 🖼 图解

![没改文件时 FROM 和 COPY 都显示 CACHED；改了网页文件后 COPY 重新执行](images/ch13-cache.png)

### 💻 动手：什么都不改，再构建一次

```bash
docker build -t price-site:1.0 .
```

```text
……
#5 [1/2] FROM docker.io/library/nginx:1.30@sha256:088bc2f2...
#5 DONE 0.0s

#6 [2/2] COPY site/ /usr/share/nginx/html/
#6 CACHED
……
#7 DONE 0.1s
```

COPY 那一步显示 `CACHED`：Docker 发现要复制的文件和上次一模一样，直接用上次构建好的层，不再执行。

### 💻 动手：改了页面再构建

把页面里的版本号改成 1.1（可以用 nano，也可以用 sed）：

```bash
sed -i 's/版本 1.0/版本 1.1/' site/index.html
docker build -t price-site:1.1 .
```

```text
……
#5 [1/2] FROM docker.io/library/nginx:1.30@sha256:088bc2f2...
#5 CACHED

#6 [2/2] COPY site/ /usr/share/nginx/html/
#6 DONE 0.0s
……
#7 naming to docker.io/library/price-site:1.1 done
```

这次 COPY 重新执行了（`DONE`），因为 `index.html` 的内容变了。FROM 这一步有时显示 `CACHED`，有时显示 `DONE 0.0s`，两者都表示没有重新下载基础镜像。

### 🔍 看结果

| 规则 | 说明 |
|---|---|
| 每一步都能被缓存 | 指令本身没变、用到的文件也没变，就复用上次的层 |
| COPY 看的是文件内容 | 文件改了一个字，这一步就重新执行 |
| **某一步重新执行了，它后面所有步骤都要重新执行** | 因为后面的层是叠在它上面的 |

现在这个 Dockerfile 只有两步，缓存省不了多少时间。第 14、15 章编译程序时，编译依赖下载要几分钟，合理安排步骤顺序让下载依赖那一步被缓存，能把重复构建从几分钟变成十几秒。

### 镜像做好了，容器不会自动更新

```bash
curl -s http://localhost:8080 | grep ver
```

```text
  <p class="ver">版本 1.0</p>
```

1.1 版镜像已经做好，但正在运行的容器还是用 1.0 镜像创建的。**容器创建时用的是哪个镜像，就一直是哪个镜像**。换版本要删掉旧容器、用新镜像重建：

![新镜像做好后，旧容器不会变，要删掉旧容器用新镜像重建](images/ch13-new-container.png)

```bash
docker rm -f price
docker run -d --name price -p 8080:80 price-site:1.1
curl -s http://localhost:8080 | grep ver
```

```text
price
eb4a9009859943e92fb32f5c170c5b7eb214a04f17bd84989cee6eb84b3c145b
  <p class="ver">版本 1.1</p>
```

```bash
docker images price-site
```

```text
IMAGE            ID             DISK USAGE   CONTENT SIZE   EXTRA
price-site:1.0   4a710daeffea        248MB         66.6MB
price-site:1.1   741b6f106368        248MB         66.6MB   U
```

两个版本的镜像都在。EXTRA 列的 `U` 表示 in Use，正在被容器使用。1.1 出了问题，用 1.0 重建容器就回退了（第 25 章细讲升级和回退）。

> 两个镜像各显示 248 MB，但实际占用并没有翻倍：nginx 的那些层是共用的（第 5 章），真正多出来的只是各自 8 kB 的 COPY 层。

### 三件套

| 项 | 内容 |
|---|---|
| 白话定义 | 构建时，指令和相关文件都没变的步骤直接复用上次的结果（CACHED）；某一步变了，它和它后面的步骤都重新执行 |
| 业务场景 | 只改了一个页面文件，重新构建一两秒就完成，不用重新下载 nginx |
| 反例：什么时候不该用 | 缓存偶尔会“太聪明”：比如 `RUN apt-get update` 这种指令文字没变，Docker 就认为不用重跑，拿到的还是旧的软件列表。需要强制全部重新执行时加 `--no-cache` |

## 13.5 给镜像起版本名的习惯

```bash
docker tag price-site:1.1 price-site:latest
docker images price-site --format '{{.Repository}}:{{.Tag}} {{.ID}}'
```

```text
price-site:1.1 741b6f106368
price-site:latest 741b6f106368
price-site:1.0 4a710daeffea
```

| 做法 | 理由 |
|---|---|
| 每次发布用新的版本号构建：`1.0`、`1.1`、`1.2` | 服务器上能看出跑的是哪个版本，出问题能回退到上一个 |
| 不要每次都覆盖同一个标签 | 覆盖以后旧版本的镜像没了名字，回退时找不到 |
| 如果需要 `latest`，用 `docker tag` 把它指向当前版本 | 同一个镜像多一个名字，不占空间（第 5 章） |

---

## 🧱 类比

| Docker 里的东西 | 日常生活里的类比 |
|---|---|
| Dockerfile | 一份装修施工单：“在标准户型（FROM）基础上，把这些家具（COPY）搬进客厅” |
| 构建上下文 | 送到工地的材料包，施工单上写的东西只能从材料包里拿 |
| `docker build` | 按施工单施工，交付一套新的样板房（镜像） |
| 构建缓存 | 上次已经做好、这次没改的工序直接跳过 |
| 镜像版本号 | 样板房的版本：1.0 版、1.1 版，两套都留着，新版有问题可以退回旧版 |

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| `'docker buildx build' requires 1 argument` | `docker build` 最后漏了构建上下文（那个点） | 在 Dockerfile 所在目录执行 `docker build -t 名字:标签 .` |
| `failed to read dockerfile: open Dockerfile: no such file or directory` | 不在 Dockerfile 所在的目录，或者文件名不对（如 `dockerfile.txt`、`DockerFile`） | `cd` 到正确目录；文件名必须是 `Dockerfile`。其他文件名要用 `-f 文件名` 指定 |
| `"/sites": not found` | COPY 的源路径在构建上下文里不存在（拼错、路径层级不对） | 用 `ls` 核对；路径相对于构建上下文，不是相对于 Dockerfile 里的某个位置 |
| `COPY ../xxx` 复制进去的不是想要的文件 | 不能访问构建上下文外面的文件 | 把文件放进构建目录 |
| 重新构建了，网站还是旧内容 | 正在运行的容器还是用旧镜像创建的 | 删掉容器，用新镜像重建 |
| 以为 `EXPOSE 80` 了就能访问 | EXPOSE 只是说明，不做端口映射 | `docker run` 时写 `-p 主机端口:80` |
| 改了文件，构建时那一步还显示 CACHED | 改的文件不在 COPY 的范围内，或者改错了文件 | 确认改的是构建目录里被 COPY 的那个文件 |

## 🎯 动手练习

**练习 1：给价格页加一个“关于”页面**

在 `site/` 里加一个 `about.html`（内容自己定，比如 `<h1>价格查询系统 1.2</h1>`），构建成 `price-site:1.2` 并用它重建 `price` 容器。

验收标准：

- 构建输出里 COPY 那一步是 `DONE`（重新执行了），不是 `CACHED`；
- `curl http://localhost:8080/about.html` 显示你写的内容；
- `docker images price-site` 里 1.0、1.1、1.2 三个版本都在。

**练习 2：用 Dockerfile 换掉 nginx 的默认配置**

第 9 章的配置模板是运行时挂进去的。这次把配置文件直接做进镜像：在 `~/price-site` 下新建 `nginx/default.conf`，内容如下，然后修改 Dockerfile 把它复制到 `/etc/nginx/conf.d/default.conf`，构建 `price-site:1.3`。

```nginx
server {
    listen 80;
    root /usr/share/nginx/html;
    index index.html;
    location /health {
        default_type text/plain;
        return 200 "ok\n";
    }
}
```

验收标准：用 `price-site:1.3` 启动容器后，`curl http://localhost:8080/health` 输出 `ok`，首页仍然是价格表。

卡住了看文末参考答案。

## 📌 一句话总结

Dockerfile 以 FROM 为底、COPY 加文件，`docker build -t 名字:版本 .` 做出带着内容的镜像。

## 下一章

静态页面不用编译。第 14 章打包 .NET 10 Minimal API：在一个镜像里编译，只把编译结果放进最终镜像。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

### 练习 1

思路：Dockerfile 不用改，`COPY site/` 会把新文件一起复制；因为 site 目录内容变了，COPY 重新执行。

```bash
cd ~/price-site
echo '<h1>价格查询系统 1.2</h1>' > site/about.html
docker build -t price-site:1.2 .
docker rm -f price
docker run -d --name price -p 8080:80 price-site:1.2
curl http://localhost:8080/about.html
docker images price-site
```

```text
<h1>价格查询系统 1.2</h1>
IMAGE               ID             DISK USAGE   CONTENT SIZE   EXTRA
price-site:1.0      4a710daeffea        248MB         66.6MB
price-site:1.1      741b6f106368        248MB         66.6MB
price-site:1.2      239effa187ad        248MB         66.6MB   U
price-site:latest   741b6f106368        248MB         66.6MB
```

（1.2 的 ID 每次构建都不同；`latest` 是 13.5 节加的，指向 1.1。）

### 练习 2

思路：多加一条 COPY，把配置文件覆盖到镜像里 nginx 默认配置的位置。

```bash
mkdir -p nginx
nano nginx/default.conf
```

（内容见题目。）Dockerfile 改成：

```dockerfile
# Dockerfile：静态页面 + 自己的 nginx 配置
FROM nginx:1.30

# 用自己的配置替换镜像里的默认配置
COPY nginx/default.conf /etc/nginx/conf.d/default.conf

# 网页文件
COPY site/ /usr/share/nginx/html/

EXPOSE 80
```

```bash
docker build -t price-site:1.3 .
docker rm -f price
docker run -d --name price -p 8080:80 price-site:1.3
curl http://localhost:8080/health
curl -s http://localhost:8080 | grep '<h1>'
```

```text
ok
  <h1>超声产品价格表</h1>
```

配置的 COPY 放在网页的 COPY 前面，是因为配置很少改、网页经常改：网页变了只会让第二条 COPY 重新执行，配置那一层仍然可以用缓存（13.4 节的规则）。第 16 章会细讲这个配置文件每一行的意思。
