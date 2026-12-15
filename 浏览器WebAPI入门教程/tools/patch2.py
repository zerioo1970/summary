#!/usr/bin/env python3
# 给第 28–36 章的模板补原理和示意图
import pathlib, re
T = pathlib.Path('/projects/sandbox/.tools/tpl')

def edit(n, fn):
    p = T / f'ch{n}.md'; s = p.read_text(); s2 = fn(s)
    assert s2 != s, n
    p.write_text(s2)

def before(s, anchor, text, nth=1):
    i = -1
    for _ in range(nth):
        i = s.index(anchor, i + 1)
    return s[:i] + text + s[i:]

def before_warn(s, text):
    m = re.search(r'\n---\n\n## ⚠\S* 踩坑警告', s)
    return s[:m.start()] + text + s[m.start():]

def img(name, alt):
    return f'![{alt}](images/{name}.png)\n'

# 第 28 章：multipart 请求体原文
edit(28, lambda s: before(s, '### 🖼 图解',
'''### 请求体里到底是什么

用一个只负责「把收到的请求原样打印出来」的小测试服务，从浏览器用 FormData 上传了一个字段 `id=1` 和一个文本文件 `a.txt`（内容「探头 A 的说明」），服务器收到的原文（实测）：

```text
Content-Type: multipart/form-data; boundary=----WebKitFormBoundaryCuVGZrMXMmonz70N

------WebKitFormBoundaryCuVGZrMXMmonz70N
Content-Disposition: form-data; name="id"

1
------WebKitFormBoundaryCuVGZrMXMmonz70N
Content-Disposition: form-data; name="file"; filename="a.txt"
Content-Type: text/plain

探头 A 的说明
------WebKitFormBoundaryCuVGZrMXMmonz70N--
```

''' + img('ch28-02-multipart请求体', 'multipart 请求体的结构') + '''
后端（ASP.NET Core）按请求头里的 boundary 把请求体切成一段段，按每段的 `name` 找到对应的参数：`name="file"` 的那一段就是 `IFormFile file`。所以：

- 请求头里没有 boundary，后端不知道怎么切（28.3 的「手动写 Content-Type」）。
- 字段名和参数名不一致，后端找不到这一段（28.3 的「字段名对不上」）。

''', 1))

# 第 29 章：竞态时间线
edit(29, lambda s: before(s, '这种「谁后回来谁说了算」',
    img('ch29-02-竞态时间线', '竞态和取消旧请求的时间线') + '\n'))

# 第 30 章：CORS 流程图
edit(30, lambda s: before(s, '---\n\n## 30.4 预检请求',
    '下图把浏览器、页面、后端三方的关系画在一起，包括下一节的预检：\n\n' + img('ch30-03-CORS流程', 'CORS 的流程') + '\n'))

# 第 31 章：模块只运行一次
def ch31(s):
    sec = '''
---

## 31.5 模块只运行一次

### 白话定义

一个页面里，同一个模块文件**不管被 import 多少次，都只下载、运行一次**。浏览器按模块的完整地址记住它，第二次 import 时直接拿已经运行好的那一份。所以 api.js 被十个脚本 import，也只有一份，里面定义的变量也只有一份。

### 💻 最小可运行代码

在 `wwwroot\\ch31` 下建一个 `once` 文件夹，放四个文件：

{{ch31/wwwroot/ch31/once/counter.js}}

{{ch31/wwwroot/ch31/once/a.js}}

{{ch31/wwwroot/ch31/once/b.js}}

{{ch31/wwwroot/ch31/once/index.html}}

### 🔍 拆解运行结果

打开 `http://localhost:5080/ch31/once/`，实测 Console：

```text
counter.js 运行了
a.js 看到 count = 1
b.js 看到 count = 2
```

''' + img('ch31-02-模块只运行一次', '同一个模块只运行一次') + '''
| 现象 | 说明 |
|---|---|
| 「counter.js 运行了」只打印一次 | a.js 和 b.js 都 import 了它，但只运行了一次 |
| b.js 看到的是 2 | 两个文件拿到的是**同一个** count，a.js 加过的 1 次 b.js 也看得到 |
| a.js、b.js 都没有直接给 count 赋值 | import 进来的变量是**只读的连接**：原变量变了这里跟着变，但不能在导入的地方写 `count = 5`（会报错）；要改就调用模块提供的函数，比如 add() |

第 22 章 app.js 里的注释「callCount 是从模块里 import 进来的，模块里的值变了，这里读到的也跟着变」，就是这个原因。

### 什么时候要注意

把「每个页面各自一份」的数据（例如当前页面的产品列表）写成模块里的全局变量是可以的，因为每次打开页面都重新加载；但同一个页面里多个脚本共用它时，任何一个改了，其他的都会看到，这是好处也是坑。
'''
    return before_warn(s, sec)
edit(31, ch31)

# 第 32 章：存储范围示意图
edit(32, lambda s: before(s, '| 对比 | localStorage | sessionStorage |',
    img('ch32-02-存储的范围', 'localStorage 和 sessionStorage 的范围') + '\n'))

# 第 34 章：中间件说明、退出接口说明、新增 34.4 SameSite
def ch34(s):
    s = s.replace('在第 30 章 Program.cs 的基础上，`app.Run();` 之前加三个接口，文件末尾加一个 `LoginInput` 类型。完整文件：',
        '在第 30 章 Program.cs 的基础上：`app.Run();` 之前加三个接口；文件末尾加一个 `LoginInput` 类型；打印请求的中间件多打印一项「这个请求有没有带 session cookie」（34.4 要用）。完整文件：')
    s = s.replace("| `context.Response.Cookies.Delete(\"session\")` | 让浏览器删掉这个 cookie |",
        "| `context.Response.Cookies.Delete(\"session\")` | 让浏览器删掉这个 cookie |\n| 退出接口里的 `sessions.Remove(token)` | 没带有效的 session 时返回 401，什么都不做 |")
    sec = '''
---

## 34.4 SameSite：防止别的网站冒用你的登录

### 白话定义

cookie 会自动随请求发出去，这带来一个风险：你登录了价格系统，又打开了一个恶意网站，恶意页面里放一个表单，`action` 指向价格系统的接口。你一点按钮，**浏览器替你发出了这个请求，并自动带上了价格系统的 cookie**，后端以为是你本人在操作。这叫**跨站请求伪造**（CSRF，Cross-Site Request Forgery）。

恶意页面看不到响应（第 30 章：跨域读不到响应），但它不需要看，请求本身已经把事情做了（退出登录、提交申请、删数据）。

cookie 的 **SameSite** 属性决定「别的网站发起的请求，要不要带上这个 cookie」：

| 值 | 别的网站发起的请求 |
|---|---|
| `Strict` | 一律不带 |
| `Lax`（本章用的；没写时 Chrome 也按它处理） | 不带；只有用户点链接**跳转过来**（GET 导航）时才带 |
| `None` | 都带（必须同时设置 `Secure`） |

**同站**看的是网站的域名部分：`localhost:5080` 和 `localhost:5081` 算同站，`localhost` 和 `127.0.0.1` 不同站。这和第 30 章的**同源**不一样，同源还要比较端口。

### 💻 最小可运行代码：一个“恶意页面”

{{ch34/wwwroot/ch34/evil.html}}

用 `http://127.0.0.1:5081/ch34/evil.html` 打开它，对 `localhost:5080` 来说就是「别的网站」。

### 🔍 拆解运行结果

先在 `http://localhost:5080/ch34/` 登录，再打开恶意页面。实测网站控制台窗口里的日志和结果：

| 操作 | 后端日志 | 结果 |
|---|---|---|
| 点「点击领奖」（跨站 POST 到 /api/logout） | `收到请求：POST /api/logout  Origin=http://127.0.0.1:5081  没带 session` | 后端返回 401；回到价格系统点「我是谁」，**仍然登录着** |
| 点「查看我的价格系统账号」（跨站链接，GET 跳转） | `收到请求：GET /api/me  Origin=  带了 session` | 页面跳到 /api/me，显示自己的账号信息 |

作为对照，把 Program.cs 里的 `SameSite = SameSiteMode.Lax` 临时改成 `SameSite = SameSiteMode.None, Secure = true,` 重启再试，实测：

| 操作 | 后端日志 | 结果 |
|---|---|---|
| 点「点击领奖」 | `收到请求：POST /api/logout  Origin=http://127.0.0.1:5081  带了 session` | **被退出了登录**：回到价格系统点「我是谁」显示 `未登录（状态码 401）` |

> `Secure` 本来要求只在 https 下发送，浏览器对 localhost 例外，所以本机能做这个对照。实验完记得改回 Lax。

''' + img('ch34-02-SameSite', 'SameSite 对跨站请求的影响') + '''
```mermaid
graph TB
  A["恶意页面诱导用户点按钮<br/>表单 POST 到价格系统"] --> B["浏览器准备发请求<br/>要不要带价格系统的 cookie？"]
  B --> C["SameSite=Lax：跨站 POST 不带<br/>后端认为没登录，什么都不做"]
  B --> D["SameSite=None：带上<br/>后端以为是本人，执行了操作"]
```

### 什么时候不能只靠 SameSite

| 场景 | 原因 | 应该怎么做 |
|---|---|---|
| 用 GET 接口修改数据（例如 `GET /api/delete?id=2`） | Lax 允许跨站的 GET 跳转带 cookie，别人发一个链接就能删数据 | 修改数据一律用 POST / PUT / DELETE |
| 子域名不可信（`a.example.com` 和 `b.example.com` 算同站） | SameSite 拦不住同站的页面 | 再加上框架提供的防伪令牌（antiforgery），也就是第 28 章临时关掉的那个功能 |
'''
    return before_warn(s, sec)
edit(34, ch34)

# 第 36 章：多页面和单页应用对比图
edit(36, lambda s: before(s, '### 💻 最小可运行代码',
    '和多页面网站对比：\n\n' + img('ch36-02-多页面和单页应用', '多页面网站和单页应用的区别') + '\n', 2))
print('done')
