# 第 16 章 跳转和改写网址

> 配置高级第 2 章。

## 这一章解决什么问题

新系统上线了，旧系统的网址还在别人的收藏夹里、在发出去的邮件里、在搜索引擎的结果里：`/price.aspx?id=2`、`/about-us.aspx`。它们都应该自动跳到新网址，而不是 404。另外，有人输入 `price.test`（不带 www），有人输入 `www.price.test`，最好统一成一个。

在 IIS 上，这些用"URL 重写"模块的规则来做。nginx 有两个指令：`return` 和 `rewrite`。这一章讲清楚 301、302、308 的区别，用 `return` 和 `map` 做批量的旧网址迁移，用 `rewrite` 处理需要正则提取的网址，以及最常见的错误：参数丢了、跳成死循环。

## 开始之前

- 上一章你已经会了：变量（`$host`、`$uri`、`$request_uri`、`$args`、`$arg_id`）和 `map`。
- `www.price.test` 是第 14 章的 HTTPS 配置。本章在它上面加跳转规则，完整文件在仓库 [`code/ch16/web.conf`](../code/ch16/web.conf)。
- 本章用一个 shell 函数 `C` 来测试跳转，它只显示状态码和跳转到哪里。在服务器上执行一次（关掉 ssh 后失效，下次登录要重新执行）：

  ```bash
  ubuntu@web01:~$ C(){ curl -s -o /dev/null -w '%{http_code} %{redirect_url}\n' --cacert /etc/ssl/certs/price.test.crt --resolve www.price.test:443:192.168.1.50 --resolve www.price.test:80:192.168.1.50 --resolve price.test:80:192.168.1.50 "$@"; }
  ```

  `%{redirect_url}` 是响应里 `Location` 头的值。`C(){ ...; }` 定义了一个叫 `C` 的 shell 函数，以后输入 `C 网址`，就等于把网址放在 `"$@"` 的位置执行这一长串 curl（README"提示符和测试用的写法"里有说明）。你在 Windows 上改好 hosts 文件（加上 `price.test`）后，也可以直接用浏览器试。

本章 3 个新概念：**301、302、308**、**return 跳转和 map 批量迁移**、**rewrite**。

---

## 16.1 301、302、308：跳转的种类

### 白话定义

跳转（redirect）是服务器回答"你要的东西在另一个地址"，状态码是 3xx，新地址写在响应头 `Location` 里，浏览器自动去访问新地址。

| 状态码 | 名称 | 含义 | 浏览器会记住吗 | 跳转时 POST 会怎样 |
|---|---|---|---|---|
| 301 | Moved Permanently | 永久搬家 | 会，下次直接去新地址 | 大多数浏览器改成 GET |
| 302 | Found | 临时去别处 | 不会 | 大多数浏览器改成 GET |
| 307 | Temporary Redirect | 临时，且**保持原来的方法** | 不会 | 仍是 POST |
| 308 | Permanent Redirect | 永久，且**保持原来的方法** | 会 | 仍是 POST |

| 用哪个 | 场景 |
|---|---|
| 301 | 旧网址永久换成新网址；http 跳 https；不带 www 跳带 www。搜索引擎会把旧网址的排名转给新网址 |
| 302 | 活动页、临时维护时把人引到别处，过几天就撤 |
| 308 | 接口的地址搬家（客户端会发 POST） |

### 💻 动手：看 301 怎样把 POST 弄丢

第 14 章的 http → https 跳转用的是 301。用 curl 模拟一个程序对 `http://` 的接口提交数据（`-d` 表示 POST，`-L` 表示跟着跳转走），`%{method}` 显示最后一次请求的方法（实测）：

```bash
ubuntu@web01:~$ curl -s -L -o /dev/null -w '%{http_code} %{method} %{url_effective}\n' --cacert /etc/ssl/certs/price.test.crt --resolve www.price.test:443:192.168.1.50 --resolve www.price.test:80:192.168.1.50 -d 'a=1' http://www.price.test/api/upload
405 GET https://www.price.test/api/upload
```

POST 跳转后变成了 GET，`/api/upload` 只接受 POST，返回 405，数据丢了。

```mermaid
graph TB
    A["程序 POST 到<br/>http://www.price.test/api/upload"] --> B{"80 的 server<br/>返回的是"}
    B -->|"301"| C["curl、浏览器改用 GET<br/>去访问 https 地址"]
    B -->|"308"| D["保持 POST<br/>带着数据去 https 地址"]
    C --> E["405，数据丢了"]
    D --> F["程序收到数据"]
```

把 `web` 站点 80 那个 server 的 `return 301` 改成 `return 308`，reload 后再试（实测）：

```bash
ubuntu@web01:~$ curl -s -L --cacert /etc/ssl/certs/price.test.crt --resolve www.price.test:443:192.168.1.50 --resolve www.price.test:80:192.168.1.50 -d 'a=1' http://www.price.test/api/upload
{"bytes":3}
```

308 保持了 POST，3 个字节 `a=1` 送到了程序。

结论：给浏览器打开的网页用 301 就行（浏览器打开网页本来就是 GET）；可能有程序 POST 到 http 地址的，用 308。本教程后面仍用 301，改完记得改回来。

### 改坏一处试试：301 被浏览器记住

301 是"永久"的，浏览器会缓存它。配错了一条 301（比如跳到了错误的网址），你改正配置、reload 以后，**已经访问过的浏览器还会继续跳到错误地址**，看起来像是配置没生效。

测试新的跳转规则时：

- 先用 302 试，确认无误再改成 301；
- 或者用 curl 测（curl 不缓存）；
- 浏览器里用无痕窗口，或者清除浏览数据里的"缓存的图片和文件"。

> ⚠️ 浏览器缓存 301 的具体行为（缓存多久、怎样清除）未实机验证，各浏览器不同。

---

## 16.2 return 跳转，用 map 批量迁移旧网址

### 💻 动手

**步骤 1**：在 `web` 站点里加上跳转规则。下面只列出新增的部分，完整文件见仓库 [`code/ch16/web.conf`](../code/ch16/web.conf)。

文件最上面（`server { }` 外面，也就是 `http` 层）加对照表：

```nginx
# 旧网址 → 新网址的对照表。旧系统是 WebForm，网址都是 .aspx
map $uri $new_uri {
    default             "";
    /about-us.aspx      /about;
    /price-list.aspx    /;
    /contact.aspx       /about;
}
```

443 那个 server 里、`location /api/` 前面加：

```nginx
    # ① 对照表里有的旧网址：永久跳转
    if ($new_uri) {
        return 301 $new_uri$is_args$args;        # 带上原来的参数（有参数时 $is_args 是 ?）
    }

    # ② 旧的产品详情页 /price.aspx?id=2 → /products/2（参数变成路径）
    location = /price.aspx {
        return 301 /products/$arg_id;
    }

    # ③ 旧的 /product/2 少了一个 s：用 rewrite 的正则取出编号
    rewrite ^/product/(\d+)$ /products/$1 permanent;

    # ④ 活动页：临时跳转，活动结束删掉这一段
    location = /promo {
        return 302 /products/1;
    }
```

这几条规则写在同一个 443 的 server 里，nginx 处理一个请求的顺序是：

```mermaid
graph TB
    A["请求到达 443 的 server"] --> B{"① if ($new_uri)<br/>对照表里有吗"}
    B -->|"有"| C["301 到新网址<br/>后面都不看了"]
    B -->|"没有"| D{"③ server 里的 rewrite<br/>是 /product/数字 吗"}
    D -->|"是"| E["301 到 /products/数字"]
    D -->|"不是"| F["按第 8 章的规则挑 location<br/>② = /price.aspx、④ = /promo<br/>/api/、/assets/、/"]
```

写在 `server` 里、location 外面的 `if`、`return`、`rewrite`，**在挑 location 之前**按写的先后执行。所以 ① 和 ③ 对所有请求都先试一遍，② 和 ④ 要等挑中了那个 location 才执行。

**步骤 2**：上传（`scp ch16\web.conf ubuntu@192.168.1.50:~/`），备份、覆盖、检查、reload，然后逐个测试（实测）：

```bash
ubuntu@web01:~$ C https://www.price.test/about-us.aspx
301 https://www.price.test/about
ubuntu@web01:~$ C "https://www.price.test/about-us.aspx?from=old"
301 https://www.price.test/about?from=old
ubuntu@web01:~$ C https://www.price.test/price-list.aspx
301 https://www.price.test/
ubuntu@web01:~$ C "https://www.price.test/price.aspx?id=2"
301 https://www.price.test/products/2
ubuntu@web01:~$ C https://www.price.test/promo
302 https://www.price.test/products/1
ubuntu@web01:~$ C https://www.price.test/about
200 
```

最后一个是正常页面，没有跳转，`redirect_url` 是空的。

### 🔍 拆解

| 规则 | 写法要点 |
|---|---|
| ① 对照表 | `map` 按 `$uri`（不含参数）查新网址；查不到是空字符串。`if ($new_uri)` 表示"变量不为空时"。`if` 里只写 `return` 是安全的用法，第 19 章讲 `if` 不安全的用法 |
| `$is_args$args` | 原网址有参数时，`$is_args` 是 `?`，`$args` 是参数；没有参数时两个都是空。这样参数能原样带过去 |
| ② 参数变路径 | `$arg_id` 取出 `id` 的值拼进新路径 |
| `return 301 /products/2` 写的是相对路径 | nginx 会补全成 `https://www.price.test/products/2`（实测 `Location` 是完整地址），用的是当前请求的协议和域名 |

几百个旧网址时，对照表可以单独放一个文件，用 `include` 拼进 `map` 里：

```nginx
map $uri $new_uri {
    default "";
    include /etc/nginx/snippets/old-urls.map;   # 每行：旧网址 新网址;
}
```

实测：`old-urls.map` 里写 `/old-a.aspx /about;`，访问 `/old-a.aspx` 得到 `301 https://www.price.test/about`。

### 💻 动手：不带 www 统一跳到 www

**步骤 1**：新建站点 `price-root`（仓库 [`code/ch16/price-root.conf`](../code/ch16/price-root.conf)）：

```nginx
# /etc/nginx/sites-available/price-root：不带 www 的 price.test 统一跳到 www（第 16 章）
server {
    listen 80;
    listen [::]:80;

    server_name price.test;

    return 301 https://www.price.test$request_uri;
}
```

这里域名写死成 `www.price.test`，不用 `$host`（`$host` 是 `price.test`，跳过去还是自己）。

**步骤 2**：上传、启用、检查、reload，测试（实测）：

```powershell
PS D:\nginx-study> scp ch16\price-root.conf ubuntu@192.168.1.50:~/
```

```bash
ubuntu@web01:~$ sudo cp ~/price-root.conf /etc/nginx/sites-available/price-root
ubuntu@web01:~$ sudo ln -s /etc/nginx/sites-available/price-root /etc/nginx/sites-enabled/
ubuntu@web01:~$ sudo nginx -t
ubuntu@web01:~$ sudo systemctl reload nginx
ubuntu@web01:~$ C "http://price.test/about-us.aspx?from=old"
301 https://www.price.test/about-us.aspx?from=old
ubuntu@web01:~$ curl -s -L -o /dev/null -w '%{http_code} %{url_effective} 跳了%{num_redirects}次\n' --cacert /etc/ssl/certs/price.test.crt --resolve www.price.test:443:192.168.1.50 --resolve price.test:80:192.168.1.50 "http://price.test/about-us.aspx?from=old"
200 https://www.price.test/about?from=old 跳了2次
```

一个旧链接跳两次：先统一域名和 https，再按对照表换新网址。跳一两次没有问题，但别超过三次。

只配了 80。如果 `https://price.test` 也会有人访问，要给 `price.test` 准备证书（或者把它加进 `www.price.test` 证书的域名列表里），再写一个 443 的 server 做同样的跳转。

### 改坏一处试试（1）：参数丢了

把 ① 里的 `$is_args$args` 去掉，变成 `return 301 $new_uri;`（实测）：

```bash
ubuntu@web01:~$ C "https://www.price.test/about-us.aspx?from=old"
301 https://www.price.test/about
```

`?from=old` 没了。旧链接里的参数常常是有用的（比如 `?id=2`、广告来源），跳转时记得带上。`return 301 https://...$request_uri;` 不会丢，因为 `$request_uri` 本来就包含参数。

### 改坏一处试试（2）：跳成死循环

把活动页写成跳到自己：`location = /promo { return 302 /promo; }`（实测）：

```bash
ubuntu@web01:~$ curl -sS -L --max-redirs 10 -o /dev/null --cacert /etc/ssl/certs/price.test.crt --resolve www.price.test:443:192.168.1.50 https://www.price.test/promo
curl: (47) Maximum (10) redirects followed
```

浏览器里显示"重定向次数过多"（Chrome、Edge 的错误码是 `ERR_TOO_MANY_REDIRECTS`）。最常见的真实原因：80 跳 443，443 那边又因为某条规则跳回 http。用 `curl -sI` 一步一步看每次的 `Location`。

> ⚠️ 浏览器的错误提示未实机验证。

### 什么时候不该用 nginx 做跳转

| 情况 | 原因 |
|---|---|
| 新旧网址的对应关系要查数据库（比如旧产品编号和新编号不一样） | 让 .NET 程序处理旧网址，查表后返回跳转 |
| 跳转规则要由业务人员经常修改 | 每次都要改 nginx 配置、reload，放在程序和数据库里更合适 |

---

## 16.3 rewrite：用正则改写网址

### 白话定义

```nginx
rewrite 正则 新网址 [标记];
```

路径符合正则时，换成新网址。正则里用 `( )` 括起来的部分，在新网址里用 `$1`、`$2` 引用。最后的标记决定"换成新网址以后怎么办"：

| 标记 | 效果 | 浏览器地址栏 |
|---|---|---|
| `permanent` | 返回 301 跳转 | 变成新网址 |
| `redirect` | 返回 302 跳转 | 变成新网址 |
| `last` | **内部改写**：后面的 rewrite 不再执行，nginx 马上按新网址重新找 location 处理，不告诉浏览器 | 不变 |
| 不写 | 内部改写，但**接着执行后面的 rewrite**（新网址可能被后面的规则再改一次），都执行完了再按最后的网址找 location | 不变 |
| `break` | 内部改写，并且就在当前 location 里处理，不再重新找 | 不变 |

"不写"和 `last` 的区别，实测（练习环境里的两组规则）：

```nginx
        rewrite ^/a$ /b;           # 不写标记
        rewrite ^/b$ /c;
        rewrite ^/x$ /b last;      # last
        rewrite ^/b$ /c;
        location = /b { return 200 "b\n"; }
        location = /c { return 200 "c\n"; }
```

访问 `/a` 得到 `c`：`/a` 改成 `/b` 后继续往下，被第二条又改成 `/c`。访问 `/x` 得到 `b`：`last` 让后面的规则不再执行，直接去找 `location = /b`。只有一条 rewrite 时两者结果一样。

```mermaid
graph TB
    A["rewrite 的正则对上了<br/>网址换成新的"] --> B{"标记是"}
    B -->|"permanent / redirect"| C["返回 301 / 302<br/>浏览器地址栏变"]
    B -->|"last / break / 不写"| D["内部改写<br/>地址栏不变"]
    D --> E{"是 break 吗"}
    E -->|"是"| F["留在当前 location 处理"]
    E -->|"不是"| G["按新网址重新找 location<br/>（不写标记时先执行完<br/>后面的 rewrite）"]
```

两个容易忽略的规则（实测）：

| 规则 | 例子 |
|---|---|
| rewrite 的正则只和**路径**（`$uri`）比，不看 `?` 后面的参数；参数会**自动**加到新网址后面 | `rewrite ^/product/(\d+)$ /products/$1 permanent;`，访问 `/product/3?from=mail` 跳到 `/products/3?from=mail`。不想要原来的参数，新网址末尾加一个 `?`：`/products/$1?` |
| 正则里有 `{ }`（比如 `\d{4}` 表示 4 位数字）时，整个正则要用**双引号**括起来 | 不加引号，nginx 把 `{` 当成块的开始，报 `directive "rewrite" is not terminated by ";"`。写成 `rewrite "^/report/(\d{4})$" /reports/$1 permanent;` |

和 `return` 的区别：`return` 直接回答，不能用正则提取；`rewrite` 能用正则提取网址里的一部分。**能用 `return` 解决的就用 `return`**，更清楚，也更快。

### 💻 动手：permanent 跳转

16.2 节的规则 ③：

```nginx
    rewrite ^/product/(\d+)$ /products/$1 permanent;
```

| 正则的部分 | 含义 |
|---|---|
| `^/product/` | 以 `/product/` 开头 |
| `(\d+)` | 一个或多个数字，括起来，在后面用 `$1` 引用 |
| `$` | 到这里结束 |

测试（实测）：

```bash
ubuntu@web01:~$ C https://www.price.test/product/3
301 https://www.price.test/products/3
ubuntu@web01:~$ C https://www.price.test/product/abc
200 
```

`/product/abc` 不是数字，正则对不上，不改写，交给 `location /` 的 `try_files` 回退到 React 页面。

`rewrite` 写在 `server` 里、所有 location 之外时，在挑选 location **之前**就执行。所以它对所有请求都先试一遍。

### 💻 动手：内部改写，地址栏不变

把规则 ③ 临时换成：

```nginx
    rewrite ^/download/(.*)$ /assets/$1;
```

不写标记，是内部改写。测试（实测）：

```bash
ubuntu@web01:~$ C https://www.price.test/download/index-M61W-sng.css
200 
ubuntu@web01:~$ curl -s --cacert /etc/ssl/certs/price.test.crt --resolve www.price.test:443:192.168.1.50 https://www.price.test/download/index-M61W-sng.css | head -c 60; echo
body{margin:24px;font-family:Noto Sans SC,Microsoft YaHei,sa
```

没有跳转（200），但拿到的是 `/assets/index-M61W-sng.css` 的内容。浏览器以为文件就在 `/download/` 下。这和第 9 章的 `alias` 效果类似，用于"对外的网址和内部的位置不一样"。做完改回规则 ③。

### 改坏一处试试：标记拼错

把 `permanent` 写成 `permanen`，`nginx -t` 实测：

```text
2026/12/11 07:21:24 [emerg] 106#106: invalid parameter "permanen" in /etc/nginx/sites-enabled/web:45
```

### 什么时候不该用 rewrite

| 情况 | 用什么 |
|---|---|
| 整个网址跳到另一个固定地址 | `return 301 地址;` |
| 只是想让某个网址指向另一个目录 | `alias`（第 9 章） |
| 想在 rewrite 后面再接复杂的判断 | 规则一多，`last`、`break` 之间来回跳转很难推断。拆成多个 `location` + `return` |

---

## 🧱 类比

| 概念 | 日常生活里的样子 |
|---|---|
| 301 | 公司搬家，在旧址门口贴"本公司已永久迁往 XX 路 88 号"，熟客记住新地址，下次直接去 |
| 302 | 门口贴"今天在 3 号会议室办公"，明天还是回原处 |
| 308 | 搬家时连同正在寄来的包裹一起转送，不拆开换成别的东西 |
| map 对照表 | 前台一张旧房间号 → 新房间号的对照表 |
| rewrite 内部改写 | 访客要找"资料室"，前台不让他换地方，自己去仓库把资料取来给他 |

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 跳转后网址里的 `?id=2` 之类的参数没了（实测） | `return 301 新路径;` 没带参数 | 写成 `return 301 新路径$is_args$args;`；整站跳转用 `$request_uri` |
| POST 提交的数据在跳转后丢了，接口返回 405（实测） | 301/302 让客户端把 POST 改成了 GET | 接口地址的跳转用 308（或 307） |
| 浏览器报"重定向次数过多"，curl 报 `Maximum (10) redirects followed`（实测） | 跳转的目标又会触发跳转 | 用 `curl -sI` 一步步看 `Location` |
| 改了跳转规则，浏览器还是跳到旧地址 | 浏览器缓存了之前的 301 | 新规则先用 302 测；用 curl 或无痕窗口验证 |
| `invalid parameter "permanen"`（实测） | rewrite 的标记拼错 | 只能是 `last`、`break`、`redirect`、`permanent` |
| 不带 www 的跳转跳回了自己 | 用了 `return 301 https://$host...`，`$host` 就是 `price.test` | 目标域名写死 `www.price.test` |

---

## 🎯 动手练习

**练习 1：旧系统的下载地址**

旧系统的附件地址是 `/Download.aspx?file=price-2026.csv`。新系统里这个文件在 `docs.price.test` 的 `/files/price-2026.csv`（第 8 章的下载区）。在 `www.price.test` 上加一条规则，把旧地址永久跳转过去。

验收标准：`C "https://www.price.test/Download.aspx?file=price-2026.csv"` 显示 `301 http://docs.price.test/files/price-2026.csv`。

**练习 2：用 rewrite 做内部改写**

`docs.price.test` 上，让 `/notice` 显示 `/files/notice.txt` 的内容，**浏览器地址栏不变**。

验收标准：`curl -s -H "Host: docs.price.test" http://192.168.1.50/notice` 显示 `2026 年 12 月价格调整通知`，并且 `curl -s -o /dev/null -w '%{http_code}\n'` 显示 `200`（不是 301）。

> 如果你做了第 14 章练习 2，`docs.price.test` 已经是 https，把命令换成 `https://` 并加上 `--cacert /etc/ssl/certs/docs.price.test.crt --resolve docs.price.test:443:192.168.1.50`。

卡住了看文末参考答案。

---

## 📌 一句话总结

固定跳转用 return，批量用 map，要正则提取才用 rewrite；跳转记得带参数。

## 下一章

配置越写越多，下一章讲一个让很多人困惑的规则：在 location 里加一条 `add_header`，server 里的所有 `add_header` 为什么一起不见了；以及怎样用 `snippets` 复用配置。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

思路：旧地址是固定的路径加参数，用精确匹配 `location = /Download.aspx`，用 `$arg_file` 取文件名。

在 `www.price.test` 443 的 server 里加：

```nginx
    # 旧系统的附件下载
    location = /Download.aspx {
        return 301 http://docs.price.test/files/$arg_file;
    }
```

```bash
ubuntu@web01:~$ sudo nginx -t
ubuntu@web01:~$ sudo systemctl reload nginx
ubuntu@web01:~$ C "https://www.price.test/Download.aspx?file=price-2026.csv"
301 http://docs.price.test/files/price-2026.csv
```

路径区分大小写：`/download.aspx`（小写）对不上这条规则。旧系统在 IIS 上不区分大小写，旧链接里大小写可能不统一，可以改用 `location ~* ^/download\.aspx$`（不区分大小写的正则）。

### 练习 2

思路：不写标记的 `rewrite` 是内部改写；改写后 `/files/notice.txt` 进 `location /files/`，按文件读出来。

在 `price` 站点（`docs.price.test`）的 server 里加：

```nginx
    rewrite ^/notice$ /files/notice.txt;
```

```bash
ubuntu@web01:~$ sudo nginx -t
ubuntu@web01:~$ sudo systemctl reload nginx
ubuntu@web01:~$ curl -s -H "Host: docs.price.test" http://192.168.1.50/notice
2026 年 12 月价格调整通知
ubuntu@web01:~$ curl -s -o /dev/null -w '%{http_code}\n' -H "Host: docs.price.test" http://192.168.1.50/notice
200
```

用 `location = /notice { alias /var/www/price/files/notice.txt; }` 也能做到。两种写法效果一样，本题是为了练习 rewrite。
