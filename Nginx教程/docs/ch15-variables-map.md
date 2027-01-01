# 第 15 章 变量和 map

> 第六部分"配置高级"的第 1 章。配置高级共 5 章（第 15–19 章），每章围绕一个上线后的实际需求。

## 这一章解决什么问题

前面几章已经用过不少带 `$` 的东西：`$uri`、`$host`、`$request_uri`、`$remote_addr`、`$scheme`。它们是 nginx 的**变量**，每个请求进来时值都不一样。之前都是照着写，没有问过：`$uri` 和 `$request_uri` 差在哪？`$host` 带不带端口？网址里有中文时是什么样？

后面几章的跳转、访问控制、日志都离不开变量。这一章把常用变量的值**直接打印出来看**，再学 `map`：按条件给变量取值，比如"手机访问时是 mobile，电脑访问时是 pc"。

## 开始之前

- 配置初级（第 4–8 章）和 HTTPS（第 14 章）都学完了。
- 本章在第 5 章的练习环境 `~/lab` 里做，普通用户运行、端口 8080，不碰系统配置。如果 `~/lab` 已经删了，按第 5 章 5.1 节重建一下目录即可。
- 本章用到的两个练习配置在仓库 [`code/ch15/`](../code/ch15/)，上传到 `~/lab/`：

  ```powershell
  PS D:\nginx-study> scp ch15\vars.conf ch15\map.conf ubuntu@192.168.1.50:~/lab/
  ```

- 和第 12 章一样，实测时用 `192.168.1.20` 模拟你的 Windows 电脑，用 `10.0.0.5` 模拟公司外面的一台电脑。**你做的时候去掉 `--interface 地址`**（你的服务器上没有这两个地址，照抄会失败）。练习 nginx 的 8080 端口没有在防火墙放行，Windows 访问不到，所以本章的命令全部在服务器上执行。去掉 `--interface` 后，`$remote_addr` 显示的是服务器自己的 `192.168.1.50`；想看到"外面的电脑"的效果，可以临时把 `map.conf` 里的 `192.168.1.` 换成一个别的网段，比如 `172.16.`。

本章 3 个新概念：**内置变量**、**set 自定义变量**、**map**。

---

## 15.1 内置变量：把值打印出来看

### 白话定义

nginx 收到一个请求后，把请求里的各种信息放进一批**内置变量**，配置里用 `$变量名` 取值。变量只能用在允许变量的地方（比如 `return` 的文字、`add_header` 的值、`proxy_set_header` 的值、`try_files` 的参数），不能用来当指令名。

### 💻 动手

**步骤 1**：看练习配置 `vars.conf`。它对所有请求都用 `return` 把一组变量的值回答出来：

```nginx
# /home/ubuntu/lab/vars.conf：把常用变量的值直接显示出来（第 15 章）
pid /home/ubuntu/lab/nginx.pid;
error_log /home/ubuntu/lab/error.log;

events {
}

http {
    access_log /home/ubuntu/lab/access.log;
    default_type text/plain;

    server {
        listen 8080;
        server_name lab.price.test;

        location / {
            return 200 "host=$host
uri=$uri
request_uri=$request_uri
args=$args
arg_id=$arg_id
request_method=$request_method
remote_addr=$remote_addr
scheme=$scheme
server_name=$server_name
server_port=$server_port
http_user_agent=$http_user_agent
http_referer=$http_referer
";
        }
    }
}
```

引号里的文字可以换行，换行会原样输出。

**步骤 2**：启动，从"Windows 电脑"发一个带参数、带来源页、带浏览器标识的请求（实测）：

```bash
ubuntu@web01:~$ nginx -t -c ~/lab/vars.conf
ubuntu@web01:~$ nginx -c ~/lab/vars.conf
ubuntu@web01:~$ curl -s --interface 192.168.1.20 "http://192.168.1.50:8080/products/list.html?id=7&sort=price" -H "Host: lab.price.test" -H "Referer: http://www.price.test/" -A "Mozilla/5.0 (Windows NT 10.0)"
host=lab.price.test
uri=/products/list.html
request_uri=/products/list.html?id=7&sort=price
args=id=7&sort=price
arg_id=7
request_method=GET
remote_addr=192.168.1.20
scheme=http
server_name=lab.price.test
server_port=8080
http_user_agent=Mozilla/5.0 (Windows NT 10.0)
http_referer=http://www.price.test/
```

`-A` 设置 User-Agent（浏览器标识），`-H "Referer: ..."` 设置来源页。

### 🔍 拆解：常用变量一览

| 变量 | 本例的值 | 含义 | 用在哪 |
|---|---|---|---|
| `$host` | `lab.price.test` | 访问的域名，**不带端口，转成小写** | 第 14 章跳转 `https://$host...` |
| `$uri` | `/products/list.html` | 路径，**不带参数** | `try_files $uri ...` |
| `$request_uri` | `/products/list.html?id=7&sort=price` | 浏览器发来的原始路径**加参数** | 第 14 章跳转时保留参数 |
| `$args` | `id=7&sort=price` | `?` 后面的全部参数 | 第 16 章 |
| `$arg_参数名` | `$arg_id` = `7` | 某一个参数的值 | 15.3 节 |
| `$request_method` | `GET` | 请求方法（GET、POST 等） | 第 16 章 301 和 308 的区别就在于会不会改掉它 |
| `$remote_addr` | `192.168.1.20` | 和 nginx 直接相连的那一方的 IP | 第 12 章 `X-Real-IP` |
| `$scheme` | `http` | http 还是 https | 第 12 章 `X-Forwarded-Proto` |
| `$server_name` | `lab.price.test` | 处理这个请求的 server 的第一个 `server_name` | 日志 |
| `$server_port` | `8080` | 请求到达的端口 | — |
| `$http_请求头名` | `$http_user_agent`、`$http_referer` | 任意请求头的值。头名小写，`-` 换成 `_` | 15.3 节 |

最后一行是一类变量：任何请求头都能这样取。`User-Agent` → `$http_user_agent`，`X-Forwarded-For` → `$http_x_forwarded_for`。

### 💻 动手：$uri 和 $request_uri 的三处差别

**差别 1：中文网址**（实测）：

```bash
ubuntu@web01:~$ curl -s "http://localhost:8080/docs/%E4%BB%B7%E6%A0%BC.html?x=1" | head -3
host=localhost
uri=/docs/价格.html
request_uri=/docs/%E4%BB%B7%E6%A0%BC.html?x=1
```

浏览器发送中文网址时会编码成 `%E4%BB%B7...`。`$uri` 是**解码后**的，`$request_uri` 是**原样**的。

**差别 2：路径里的 `..` 和 `//`**（实测，`--path-as-is` 让 curl 不要自己先整理路径）：

```bash
ubuntu@web01:~$ curl -s --path-as-is "http://localhost:8080/a/../b//c.html" | sed -n 2,3p
uri=/b/c.html
request_uri=/a/../b//c.html
```

`sed -n 2,3p` 只显示第 2、3 行（这里就是 `uri=` 和 `request_uri=` 两行）。`$uri` 是 nginx **整理过的**路径，`..` 和重复的 `/` 都处理掉了。

**差别 3：参数**：`$uri` 不带 `?` 后面的部分，`$request_uri` 带。

**差别 4：处理过程中 `$uri` 会变，`$request_uri` 不变**。`index`、`try_files` 最后一项、`rewrite`、`error_page` 都会让 nginx 改为处理另一个网址（叫"内部跳转"），这时 `$uri` 变成新的网址，`$request_uri` 始终是浏览器最初发来的那一个。下面这个小配置演示 `index`（实测）：

```nginx
    # 网站目录里有 index.html
    location / {
        index index.html;            # 访问 / 时，改为处理 /index.html
    }
    location = /index.html {
        return 200 "uri=$uri request_uri=$request_uri\n";
    }
```

```bash
ubuntu@web01:~$ curl -s http://localhost:8080/
uri=/index.html request_uri=/
ubuntu@web01:~$ curl -s "http://localhost:8080/?x=1"
uri=/index.html request_uri=/?x=1
```

浏览器请求的是 `/`，被 `index` 换成 `/index.html` 以后，进了第二个 location，`$uri` 已经是 `/index.html`。所以要记录"用户最初访问的是什么"，用 `$request_uri`。

```mermaid
graph TB
    A["浏览器请求 /?x=1"] --> B["location /<br/>uri=/  request_uri=/?x=1"]
    B -->|"index 内部跳转"| C["location = /index.html<br/>uri=/index.html<br/>request_uri 仍是 /?x=1"]
```

| 用途 | 用哪个 | 原因 |
|---|---|---|
| 找文件（`try_files`） | `$uri` | 要整理过、解码过的路径，才对得上硬盘上的文件名 |
| 跳转到另一个地址并保留原样 | `$request_uri` | 要连参数一起原样带过去 |
| 日志里记录用户访问的网址 | `$request_uri` | 不受内部跳转影响 |

**`$host` 的细节**（实测）：

```bash
ubuntu@web01:~$ curl -s -H "Host: LAB.Price.Test:8080" http://localhost:8080/ | head -1
host=lab.price.test
```

请求头里写的是大写加端口，`$host` 统一成小写、去掉了端口。需要原样的 Host 头，用 `$http_host`。

做完停掉：

```bash
ubuntu@web01:~$ nginx -c ~/lab/vars.conf -s stop
```

### 改坏一处试试：同名参数出现两次

```bash
ubuntu@web01:~$ curl -s "http://localhost:8080/?id=1&id=2" | grep arg_id
arg_id=1
```

实测输出。`$arg_id` 只取第一个。程序如果按"最后一个"处理（很多后端框架是这样），nginx 和程序看到的值就不一样。用 `$arg_` 做判断时要注意这一点。

### 什么时候不该在 nginx 里用变量做判断

| 情况 | 原因 |
|---|---|
| 判断条件和业务有关（某个产品能不能看、用户有没有权限） | 写在 .NET 程序里。nginx 配置没有单元测试，改错了只有上线才知道 |
| 想用 `$http_user_agent` 判断来访者身份做权限控制 | User-Agent 谁都能伪造（`curl -A` 就能改），只适合做统计、分流这类不要求安全的事 |

---

## 15.2 set：自定义变量

### 白话定义

`set $变量名 值;` 定义一个自己的变量，可以写在 `server`、`location` 里（还有 `if` 里，第 19 章）。值可以是固定文字，也可以拼接别的变量，比如 `set $full "$scheme://$host$request_uri";`。

### 💻 动手

`map.conf` 的 `server` 里有一行：

```nginx
        set $site_name "price-lab";        # 自定义变量：set 变量 值
```

15.3 节运行它时，`return` 的文字里会显示 `site=price-lab`。

### 改坏一处试试：变量名拼错

在副本上改，原文件 15.3 节还要用：

```bash
ubuntu@web01:~$ cp ~/lab/map.conf ~/lab/bad2.conf
ubuntu@web01:~$ nano -l ~/lab/bad2.conf
```

把 `return` 里的 `$site_name` 写成 `$site_nam`，保存后 `nginx -t -c ~/lab/bad2.conf` 实测：

```text
2026/12/11 07:18:44 [emerg] 31#31: unknown "site_nam" variable
nginx: configuration file /home/ubuntu/lab/bad2.conf test failed
```

nginx 在检查时就会发现用了不存在的变量。第 8 章遇到的 `invalid variable name` 也是同一类问题：文字里的 `$` 后面必须是一个合法的变量名。看完删掉副本：`rm ~/lab/bad2.conf`。

### 什么时候不该用 set

| 情况 | 原因 |
|---|---|
| 想根据条件给变量不同的值 | 用 15.3 节的 `map`。用 `if` + `set` 也能做到，但 `if` 有很多陷阱（第 19 章） |
| 只用一次的值 | 直接写在用的地方，少一个变量少一处要找 |

---

## 15.3 map：按条件给变量取值

### 白话定义

`map` 根据一个变量的值，算出另一个变量的值，就像一张对照表：

```nginx
map 依据的变量 $新变量 {
    default  默认值;
    条件1    值1;
    条件2    值2;
}
```

条件可以是精确的文字，也可以是正则（`~` 区分大小写，`~*` 不区分）。`map` **只能写在 `http` 层**，定义好以后所有 server 都能用新变量。

### 业务里的场景

| 需求 | 依据 | 结果 |
|---|---|---|
| 手机访问时让后端知道 | `$http_user_agent` | `$client_type`：`mobile` 或 `pc` |
| 公司内网访问时显示调试信息 | `$remote_addr` | `$from_office`：`yes` 或 `no` |
| 第 16 章：几百个旧网址对应新网址 | `$uri` | `$new_uri` |

和 SQL 对照，`map` 就像一个 `CASE WHEN`：

```sql
CASE WHEN user_agent LIKE '%android%' OR user_agent LIKE '%iphone%' THEN 'mobile' ELSE 'pc' END
```

### 💻 动手

**步骤 1**：看 `map.conf`：

```nginx
# /home/ubuntu/lab/map.conf：用 map 按条件给变量取值（第 15 章）
pid /home/ubuntu/lab/nginx.pid;
error_log /home/ubuntu/lab/error.log;

events {
}

http {
    access_log /home/ubuntu/lab/access.log;
    default_type text/plain;

    # 按 User-Agent 判断是手机还是电脑。map 只能写在 http 层
    map $http_user_agent $client_type {
        default            pc;             # 都对不上时的值
        ~*(android|iphone) mobile;         # ~* 开头：不区分大小写的正则
    }

    # 按来访 IP 判断是不是公司内网
    map $remote_addr $from_office {
        default         no;
        ~^192\.168\.1\. yes;               # 以 192.168.1. 开头
        127.0.0.1       yes;               # 不带 ~ 的是精确匹配
    }

    server {
        listen 8080;

        set $site_name "price-lab";        # 自定义变量：set 变量 值

        location / {
            add_header X-Client-Type $client_type;   # 把变量放进响应头，用 curl -I 就能看到
            return 200 "site=$site_name client=$client_type office=$from_office\n";
        }
    }
}
```

**步骤 2**：启动并分别从三种"访问者"访问（实测）：

```bash
ubuntu@web01:~$ nginx -c ~/lab/map.conf
ubuntu@web01:~$ curl -s --interface 192.168.1.20 http://192.168.1.50:8080/
site=price-lab client=pc office=yes
ubuntu@web01:~$ curl -s --interface 10.0.0.5 -A "Mozilla/5.0 (iPhone; CPU iPhone OS 18_0 like Mac OS X)" http://192.168.1.50:8080/
site=price-lab client=mobile office=no
ubuntu@web01:~$ curl -sI --interface 10.0.0.5 -A "Mozilla/5.0 (Linux; Android 15)" http://192.168.1.50:8080/ | grep X-Client
X-Client-Type: mobile
```

### 🔍 拆解运行结果

| 访问者 | User-Agent | IP | `$client_type` | `$from_office` |
|---|---|---|---|---|
| Windows 电脑 | curl 默认的 `curl/8.18.0` | 192.168.1.20 | `pc`（两个正则都没对上，用 default） | `yes`（以 192.168.1. 开头） |
| 外面的 iPhone | 含 `iPhone` | 10.0.0.5 | `mobile`（`~*` 不分大小写） | `no` |
| 外面的安卓手机 | 含 `Android` | 10.0.0.5 | `mobile` | `no` |

`map` 的判断顺序：先比精确的文字，再**按写的先后**试正则，第一个对上的就用；都不对上用 `default`。和第 8 章 location 的正则一样，正则要把具体的写在前面。

```mermaid
graph TB
    A["要用到 $client_type 时<br/>拿出 $http_user_agent 的值"] --> B{"和某一行精确文字<br/>完全相同吗"}
    B -->|"是"| C["用那一行的值"]
    B -->|"否"| D{"按写的先后试正则<br/>有对上的吗"}
    D -->|"有"| E["用第一个对上的那行"]
    D -->|"没有"| F["用 default<br/>没写 default 就是空"]
```

`map` 还有一个特点：**用到时才计算**。没有用到 `$client_type` 的请求，nginx 不会去看 User-Agent，所以在 `http` 层定义很多 map 也不影响速度。

### 改坏一处试试（1）：map 写在 server 里

同样在副本上做：`cp ~/lab/map.conf ~/lab/bad1.conf`，`nano -l ~/lab/bad1.conf`，把文件里第一个 `map ... { ... }` 整块剪下来（光标放在块的第一行，连按几次 `Ctrl+K`，每按一次剪掉一行），移到 `server {` 的下一行，按 `Ctrl+U` 粘贴。保存后 `nginx -t -c ~/lab/bad1.conf`，实测（行号是 map 移过去之后所在的行，可能和这里不同）：

```text
2026/12/11 07:18:44 [emerg] 29#29: "map" directive is not allowed here in /home/ubuntu/lab/bad1.conf:29
```

在系统配置里，`sites-available/xxx` 文件的最外层就是 `http` 层（第 5 章 5.3 节），所以 map 写在网站文件里、`server { }` 外面就可以。看完删掉副本：`rm ~/lab/bad1.conf`。

### 改坏一处试试（2）：忘了写 default

去掉 `default pc;` 那一行，从外面用 curl 访问（实测）：

```bash
ubuntu@web01:~$ curl -s --interface 10.0.0.5 http://192.168.1.50:8080/
site=price-lab client= office=no
ubuntu@web01:~$ curl -sI --interface 10.0.0.5 http://192.168.1.50:8080/ | grep -c X-Client
0
```

`grep -c` 只输出匹配到的行数，`0` 表示响应头里没有 `X-Client`。没有 `default` 时，对不上的结果是**空字符串**，不会报错。而 `add_header` 的值为空时，nginx 干脆不发这个头。所以 map 一律写上 `default`。

做完停掉：

```bash
ubuntu@web01:~$ nginx -c ~/lab/map.conf -s stop
```

### 什么时候不该用 map

| 情况 | 原因 |
|---|---|
| 按 IP 网段判断（`192.168.0.0/16`） | 用正则写网段容易写错。nginx 有专门的 `geo` 指令支持网段写法，第 18 章按 IP 限制访问时用 `allow`/`deny` |
| 对照表有几万行、经常变 | 放进数据库由程序处理 |

---

## 🧱 类比

| 概念 | 日常生活里的样子 |
|---|---|
| 内置变量 | 来访登记表上的各个栏目：来访单位、联系电话、来访时间，每个访客填的不一样 |
| `$uri` 和 `$request_uri` | 访客自己写的地址（原样）和前台誊写整理后的地址 |
| map | 前台桌上的对照表："单位名称里有'医院'的 → 发蓝色胸牌，其余 → 发白色胸牌" |
| 没写 default | 对照表上没写"其余"，没对上的访客什么胸牌都没有 |

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| `unknown "xxx" variable`（实测） | 变量名拼错，或者用了没定义的变量 | 对照拼写；自己的变量先 `set` 或 `map` |
| `"map" directive is not allowed here`（实测） | map 写在了 `server` 或 `location` 里 | 挪到 `server { }` 外面 |
| map 出来的变量是空的，相关的响应头不出现（实测） | 没写 `default`，又一个都没对上 | 加 `default 值;` |
| 中文网址跳转后变成乱码或者 404 | 跳转时用了已解码的 `$uri` | 跳转保留原样时用 `$request_uri` |
| 同一个参数写了两次，nginx 和程序判断不一致（实测 `$arg_id` 取第一个） | 不同软件对重复参数处理不同 | 不要依赖重复参数；重要的判断放在程序里 |
| 用 `$http_user_agent` 拦"坏人"，结果拦不住 | User-Agent 可以随便改 | 只用于统计和分流，安全控制用第 18 章的方法 |

---

## 🎯 动手练习

**练习 1：给每个请求一个编号，前后端日志对得上**

nginx 有一个内置变量 `$request_id`，每个请求都不一样。修改系统配置里 `web` 站点 443 那个 server 的 `location /api/`：

- 把它作为请求头 `X-Request-Id` 转给 PriceApi；
- 也作为响应头 `X-Request-Id` 返回给浏览器。

验收标准：

- `curl -s -D - -o /dev/null --cacert /etc/ssl/certs/price.test.crt --resolve www.price.test:443:192.168.1.50 https://www.price.test/api/products | grep -i x-request-id` 显示一串 32 位的十六进制数字；
- 连续执行两次，两次的值不一样；
- 访问一个不存在的产品 `/api/products/9`（PriceApi 返回 404）时，响应头里也有它。

提示：`curl -D - -o /dev/null` 表示"发普通的 GET 请求，只显示响应头"。不要用 `curl -I`，原因在答案里。

**练习 2：按参数显示语言**

在 `~/lab` 里新建 `lang.conf`：访问 `/?lang=en` 回答 `Price list`，`/?lang=ja` 回答 `価格表`，其他情况（包括不带参数）回答 `产品价格`。只用一个 `map` 和一个 `return`。

验收标准：三种访问分别得到三种文字。

卡住了看文末参考答案。

---

## 📌 一句话总结

$ 开头的是变量，set 定义固定值，map 按条件取值且只能写在 http 层。

## 下一章

有了变量，下一章做网址跳转：旧网址搬家、`www` 和不带 `www` 统一、`return` 和 `rewrite` 各用在哪。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

思路：`proxy_set_header` 把它转给后端，`add_header` 把它发给浏览器。注意要写在 `include proxy_params;` 的**同一层**（第 17 章会讲为什么不能写到里层）。

`web` 站点 443 那个 server 里的 `location /api/` 改成：

```nginx
    location /api/ {
        proxy_pass http://127.0.0.1:5080;
        include proxy_params;
        proxy_set_header X-Request-Id $request_id;   # 转给程序，程序日志里记下它
        add_header X-Request-Id $request_id always;  # 也告诉浏览器；always：404、500 时也要加
    }
```

```bash
ubuntu@web01:~$ sudo nginx -t
ubuntu@web01:~$ sudo systemctl reload nginx
ubuntu@web01:~$ curl -s -D - -o /dev/null --cacert /etc/ssl/certs/price.test.crt --resolve www.price.test:443:192.168.1.50 https://www.price.test/api/products | grep -i x-request-id
x-request-id: 1ef19cd528d3179d102da82480feac73
ubuntu@web01:~$ curl -s -D - -o /dev/null --cacert /etc/ssl/certs/price.test.crt --resolve www.price.test:443:192.168.1.50 https://www.price.test/api/products/9 | grep -iE 'HTTP|x-request-id'
HTTP/2 404 
x-request-id: bbdab9a7806e23d66f4599290fa4a08d
```

实测输出（你看到的数字不同，每次也不同；HTTP/2 下 curl 显示的响应头名是小写的）。

这道题有两个实测发现的坑：

| 现象 | 原因 |
|---|---|
| 用 `curl -I` 检查，一直看不到这个头 | `-I` 发的是 HEAD 请求。PriceApi 用 `MapGet` 定义的接口不接受 HEAD，实测返回 `405`。再加上下一条，头就没了 |
| 不写 `always` 时，404 的响应里没有这个头（实测） | `add_header` 默认只在 200、201、204、206、301、302、303、304、307、308 这些状态码时添加。报错时最需要请求编号，所以要加 `always` |

完整文件 [`code/ch15/answers/web-request-id.conf`](../code/ch15/answers/web-request-id.conf)。第 20 章把 `$request_id` 也写进 nginx 访问日志，三边就能按同一个编号查到同一个请求。

### 练习 2

思路：`map` 依据 `$arg_lang`，不带参数时它是空字符串，落到 `default`。

```nginx
# /home/ubuntu/lab/lang.conf：按参数 lang 显示不同语言（第 15 章练习 2）
pid /home/ubuntu/lab/nginx.pid;
error_log /home/ubuntu/lab/error.log;

events {
}

http {
    access_log /home/ubuntu/lab/access.log;
    default_type "text/plain; charset=utf-8";

    map $arg_lang $title {
        default  产品价格;
        en       "Price list";       # 值里有空格要加引号
        ja       価格表;
    }

    server {
        listen 8080;

        location / {
            return 200 "$title\n";
        }
    }
}
```

```bash
ubuntu@web01:~$ nginx -c ~/lab/lang.conf
ubuntu@web01:~$ curl -s "http://localhost:8080/?lang=en"
Price list
ubuntu@web01:~$ curl -s "http://localhost:8080/?lang=ja"
価格表
ubuntu@web01:~$ curl -s "http://localhost:8080/"
产品价格
ubuntu@web01:~$ nginx -c ~/lab/lang.conf -s stop
```

`default_type` 里加了 `charset=utf-8`，浏览器打开时中文、日文才不会显示成乱码（curl 不受影响）。文件在 [`code/ch15/answers/lang.conf`](../code/ch15/answers/lang.conf)。
