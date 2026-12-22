# 第 1 章 网页怎么知道"你是谁"

## 这一章解决什么问题

员工在手机企业微信里点开你做的应用，页面不用输入账号密码，就显示出"张三，13800000001"。可网页本身只是一段 HTML 和 JavaScript，它从哪里知道打开它的是张三？

这一章把这件事的原理讲透：身份由谁掌握，经过哪几次跳转和请求，最后怎样落到你的数据库查询上。动手部分在企业微信管理后台建一个自建应用，用浏览器调一次 `gettoken`，亲眼看到企业微信接口返回的结果。

本章引入 3 个新概念：

| 概念 | 一句话 |
|---|---|
| 网页授权和 code | 企业微信认出员工后，发给你的网页一张一次性的"取餐券" |
| 三个凭证：CorpID、AgentId、Secret | 企业编号、应用编号、应用密码，分别放在哪里、谁能看 |
| access_token | 你的服务器调企业微信接口时用的临时通行证，2 小时有效 |

## 开始之前

- 这是第一章，不需要写代码，也不需要域名。
- 你需要一个**企业微信管理员账号**，能登录管理后台 <https://work.weixin.qq.com/>。
- 一台能上网的电脑，用 Edge 或 Chrome 浏览器。

本章用到的示例值（都是编的，动手时换成你自己的）：

| 项目 | 示例值 |
|---|---|
| 你的网站域名 | `hr.abc.com` |
| CorpID（企业 ID） | `wwabc1234567890` |
| AgentId（应用 ID） | `1000002` |
| 员工张三的企业微信账号（userid） | `zhangsan` |

---

## 1.1 先看结果：员工看到了什么

员工这边的操作只有一步：打开手机企业微信 → 工作台 → 点你的应用。页面一闪，显示出：

```text
登录名：zhangsan
姓名：张三
手机：13800000001
```

这三项数据都来自你自己的 SQL Server：`HRDB.dbo.Employee` 表。

| LoginName | EmpName | Mobile |
|---|---|---|
| zhangsan | 张三 | 13800000001 |
| lisi | 李四 | 13800000002 |

所以真正的问题只有一个：**你的程序怎么知道该查 `LoginName = 'zhangsan'` 这一行？** 只要知道了 `zhangsan`，后面就是一条普通的 `SELECT`。

## 1.2 为什么网页自己拿不到身份

先看每一方各知道什么：

| 参与方 | 是什么 | 知道什么 | 不知道什么 |
|---|---|---|---|
| 手机企业微信 | 员工手机上的 App，里面带一个浏览器，用来打开网页 | 当前登录的是张三 | 你数据库里的手机号 |
| 企业微信服务器 | 腾讯的服务器 | 每个员工的账号；它发出去的每张"取餐券"对应谁 | 你数据库里的内容 |
| 你的网页 | 在员工手机上运行的 HTML + JavaScript | 只知道自己的网址 | **打开它的是谁** |
| 你的后端 | 你服务器上的程序（第 2 章起用 Minimal API 写） | Secret（应用密码） | 不问企业微信就不知道是谁 |
| 你的数据库 | `HRDB.dbo.Employee` | 张三的姓名、手机号 | 当前是谁在访问 |

网页运行在企业微信内置的浏览器里。浏览器只负责显示页面，它不会把"当前登录的员工是谁"直接告诉网页里的 JavaScript。身份掌握在企业微信手里，你的程序只能按企业微信规定的方式去**问**。

这套"问"的方式叫**网页授权**（OAuth2，一种行业通用的授权协议，企业微信按它设计了自己的流程）。

## 1.3 概念一：网页授权和 code

**白话定义**：员工打开应用时，企业微信先认出他，然后在跳回你网页的网址后面附上一个 code。code 是一张一次性的取餐券：它对应张三，但字面上看不出是谁，只有企业微信能告诉你。

**业务场景**：员工在手机上打开"我的工资条""我的审批""我的考勤"这类页面，页面要自动认出是谁，不能让员工再输一遍账号密码。

**反例（什么时候不用它）**：

| 场景 | 为什么不用网页授权 |
|---|---|
| 员工在电脑浏览器里打开页面 | 电脑浏览器没有企业微信的登录身份，拿不到这个员工的 code。电脑端要用企业微信的"扫码登录"，那是另一套流程，本教程不讲 |
| 公司外部的人（客户、供应商）访问 | 他们不是企业成员，企业微信不会给出 userid（见 1.3.4） |
| 公开的页面，谁看都一样（例如公司简介） | 不需要知道是谁，不用多走一次跳转 |

### 1.3.1 图解：code 是怎样对应到张三的

```mermaid
graph TB
  A["早先：张三登录手机企业微信<br/>企业微信服务器记住了他"] --> B["张三点开应用<br/>内置浏览器打开授权链接"]
  B --> C["请求发到企业微信服务器<br/>同时带上张三的登录身份"]
  C --> D["企业微信认出是 zhangsan<br/>生成一个 code 并记下对应关系"]
  D --> E["浏览器跳回你的网页<br/>网址后面带着 ?code=..."]
  E --> F["你的后端拿 code 去问<br/>企业微信回答：zhangsan"]
```

关键在第二、三步：授权链接是在**手机企业微信里**打开的，企业微信 App 会把当前登录者的身份一起带给服务器。官方文档对授权链接末尾 `#wechat_redirect` 的说明是"终端使用此参数判断是否需要带上身份信息"。

身份具体用什么形式带过去，官方没有公开。你只需要知道结论：**生成 code 的那一刻，企业微信已经知道是谁在打开。**

### 1.3.2 最小例子：一条授权链接

整个网页授权从一条链接开始。官方格式（《构造网页授权链接》，<https://developer.work.weixin.qq.com/document/path/91022>）：

```text
https://open.weixin.qq.com/connect/oauth2/authorize?appid=CORPID&redirect_uri=REDIRECT_URI&response_type=code&scope=snsapi_base&state=STATE&agentid=AGENTID#wechat_redirect
```

用本章的示例值填好：

```text
https://open.weixin.qq.com/connect/oauth2/authorize?appid=wwabc1234567890&redirect_uri=https%3A%2F%2Fhr.abc.com%2F&response_type=code&scope=snsapi_base&state=home&agentid=1000002#wechat_redirect
```

张三在企业微信里打开这条链接后，浏览器地址会变成：

```text
https://hr.abc.com/?code=AAAAAAgG333qs9EdaPbCAP1VaOrjuNkiAZHTWgaWsZQ&state=home
```

这里的 code 用的是官方文档里的示例值。你实际拿到的每次都不一样。

> ⚠ 本段未实机验证：手机上的跳转要等第 7 章有了备案域名、第 8 章配好可信域名后才能做。

### 1.3.3 拆解：链接里每一段是什么

| 参数 | 本例的值 | 含义 |
|---|---|---|
| `appid` | `wwabc1234567890` | 你的 CorpID，告诉企业微信是哪家企业 |
| `redirect_uri` | `https%3A%2F%2Fhr.abc.com%2F` | 发完 code 后把员工送回哪个网址。这是 `https://hr.abc.com/` 经过 URL 编码后的样子 |
| `response_type` | `code` | 固定写法，表示要一个 code |
| `scope` | `snsapi_base` | 静默授权：员工看不到任何确认框，能拿到 userid。本教程只用这一种 |
| `state` | `home` | 你自己定的值，跳回时原样带回。官方规定只能用字母和数字，最长 128 字节，可以不填 |
| `agentid` | `1000002` | 你的应用编号 |
| `#wechat_redirect` | 固定 | 企业微信 App 据此带上身份信息，不能省 |

为什么 `redirect_uri` 要做 URL 编码：它本身是一个网址，里面的 `:`、`/`、`?`、`&` 会和外层链接的分隔符混在一起。比如你的页面地址是 `https://hr.abc.com/?from=app`，不编码的话，`&` 后面的内容会被当成授权链接自己的参数。

在 Windows 上可以用 PowerShell 编码（这个方法调用的是 .NET 的 `Uri.EscapeDataString`）：

```powershell
# 在任意目录执行
[uri]::EscapeDataString("https://hr.abc.com/")
```

输出：

```text
https%3A%2F%2Fhr.abc.com%2F
```

> 这行输出是用 .NET 的 `Uri.EscapeDataString` 实测得到的；PowerShell 窗口本身没有在沙箱里运行。

跳回网址中的两个参数：

| 网址片段 | 是什么 | 谁决定 |
|---|---|---|
| `https://hr.abc.com/` | 你的网站地址 | 你，在 `redirect_uri` 里填写 |
| `code=AAAA...` | 取餐券 | 企业微信，每次生成新的 |
| `state=home` | 原样带回的值 | 你，授权链接里填什么就带回什么 |

code 的官方规定（《获取访问用户身份》，<https://developer.work.weixin.qq.com/document/path/91023>）：

| 规定 | 内容 |
|---|---|
| 长度 | 最大 512 字节 |
| 每次不同 | 每次成员授权带上的 code 都不一样 |
| 只能用一次 | 用过就作废 |
| 有效期 | 5 分钟内没用就自动过期 |

code 是怎么生成的、字符串里有没有包含员工信息，官方都没有公开。所以对你的程序来说，code 只能**原样转交**，不能去解读它。

### 1.3.4 用 code 换 userid

你的后端拿到 code 后，调这个接口：

```text
GET https://qyapi.weixin.qq.com/cgi-bin/auth/getuserinfo?access_token=ACCESS_TOKEN&code=CODE
```

官方给出的返回有两种：

```json
{ "errcode": 0, "errmsg": "ok", "userid": "zhangsan" }
```

```json
{ "errcode": 0, "errmsg": "ok", "openid": "OPENID" }
```

第一种是企业成员打开的，拿到了 userid。第二种是**非企业成员**打开的，只有 openid，没有 userid。

所以 `errcode` 为 0 还不够，必须再确认返回里**有 userid**，才能拿它去查数据库。另外，只要是企业成员，不管在不在应用的可见范围内，接口都会返回 userid。

接口里要传的 `access_token` 是什么，1.5 节讲。

### 1.3.5 改坏一处试试

| 改法 | 结果 | 原因 |
|---|---|---|
| 把授权链接复制到电脑浏览器里打开 | 拿不到这个员工的 code | 电脑浏览器没有企业微信的登录身份可带 |
| 链接末尾漏掉 `#wechat_redirect` | 手机上拿不到身份信息 | 企业微信 App 靠它判断是否带上身份 |
| 拿到 code 的页面刷新一下 | 后端换 userid 时返回 `40029` | 刷新后网址里还是同一个 code，已经用过了 |

拿一个假 code 调接口，返回的是 `40014`：

```text
GET https://qyapi.weixin.qq.com/cgi-bin/auth/getuserinfo?access_token=FAKETOKEN&code=FAKECODE
```

```json
{"errcode":40014,"errmsg":"invalid access_token"}
```

> 这是实测输出。企业微信先检查 access_token，token 是假的，所以还没检查到 code 就返回了。code 无效时的 `40029`，要等第 4 章有了真 token 才能实测。

## 1.4 概念二：三个凭证

**白话定义**：企业微信用三样东西认你的程序。CorpID 说明"哪家企业"，AgentId 说明"哪个应用"，Secret 是"这个应用的密码"。

**业务场景**：公司里可能建了好几个自建应用，比如"通知助手""考勤查询""工资条"。每个应用都有自己的 AgentId 和 Secret，权限互不影响。

**反例**：不要拿"通讯录同步"的 Secret 来做网页登录。它只能同步通讯录，官方说明它不能用来"消费 code"，用它换 userid 会报错（见踩坑警告）。

| 凭证 | 在哪里看 | 本例 | 用在哪里 | 能公开吗 |
|---|---|---|---|---|
| CorpID | 管理后台「我的企业 → 企业信息」页面底部的"企业ID" | `wwabc1234567890` | 授权链接、后端调 `gettoken` | 可以，授权链接里本来就有 |
| AgentId | 「应用管理 → 自建应用 → 点开应用」详情页 | `1000002` | 授权链接 | 可以 |
| Secret | 同一个详情页，点"查看"后会发到管理员的企业微信里 | 一长串字符 | **只在后端**调 `gettoken` 时用 | **不能**。拿到它的人可以用你应用的身份调接口 |

> ⚠ 本段未实机验证：管理后台的菜单名称和位置以你登录后看到的为准，企业微信后台界面会调整。

三样东西分别放在哪里：

```mermaid
graph TB
  A["CorpID + AgentId<br/>可以公开"] --> B["写进授权链接<br/>员工手机上能看到"]
  C["CorpID + Secret<br/>Secret 不能公开"] --> D["只写在后端配置文件<br/>第 5 章 appsettings.Production.json"]
```

## 1.5 概念三：access_token

**白话定义**：access_token 是你的服务器调企业微信接口时用的临时通行证。先用 CorpID + Secret 换一个，有效期 7200 秒（2 小时），之后调别的接口时都带上它。

**业务场景**：后端每次要用 code 换 userid 之前，先调一次 `gettoken` 拿 access_token。

**反例**：不要把 access_token 交给网页使用。也不要在网页的 JavaScript 里调 `gettoken`，因为那样 Secret 就得写进网页代码，任何人打开浏览器的开发者工具都能看到。

为什么不直接拿 Secret 调各个接口，而要多换一次 token？因为 token 2 小时就过期。万一在日志或网络传输中泄露，损失也限制在 2 小时内；Secret 只在换 token 这一个接口里出现。

### 1.5.1 图解：凭证之间的换取关系

```mermaid
graph TB
  S["CorpID + Secret"] -->|"调 gettoken"| T["access_token<br/>2 小时有效"]
  T --> U["调 auth/getuserinfo"]
  C["code<br/>来自网页"] --> U
  U --> I["userid = zhangsan"]
  I -->|"WHERE LoginName = @userid"| R["姓名、手机号"]
```

### 1.5.2 最小例子：动手建应用，调一次 gettoken

**第 1 步：建自建应用**（在电脑浏览器里操作）

1. 用管理员账号登录 <https://work.weixin.qq.com/>，进入管理后台。
2. 打开「应用管理」，在"自建"一栏点「创建应用」。
3. 填应用名称（例如"员工信息"），上传一个 Logo，可见范围先选你自己。
4. 创建完成后进入应用详情页，记下 **AgentId**；Secret 点"查看"，到你手机企业微信里查看并记下。
5. 打开「我的企业」，在页面底部记下**企业ID**（CorpID）。

> ⚠ 本段未实机验证：沙箱里没有真实企业账号，界面文字以实际为准。

**第 2 步：在浏览器里调 gettoken**

在电脑浏览器地址栏输入下面这行，把两个值换成你自己的，回车：

```text
https://qyapi.weixin.qq.com/cgi-bin/gettoken?corpid=你的CorpID&corpsecret=你的Secret
```

成功时浏览器显示（官方格式，access_token 是一长串字符）：

```json
{"errcode":0,"errmsg":"ok","access_token":"ACCESS_TOKEN","expires_in":7200}
```

> ⚠ 成功输出未实机验证（没有真实企业 Secret）。下面的错误输出都是实测得到的。

**做完马上清掉浏览器历史记录里的这一条**，原因见踩坑警告第 1 条。

### 1.5.3 拆解返回结果

| 字段 | 含义 |
|---|---|
| `errcode` | 0 表示成功，非 0 表示出错。**判断成败只看它** |
| `errmsg` | 文字说明，可能调整，程序里不要拿它做判断 |
| `access_token` | 通行证本身 |
| `expires_in` | 还有多少秒过期，7200 就是 2 小时 |

一个和 ADO.NET 不同的地方：企业微信的业务错误**也返回 HTTP 200**。下面这些错误，HTTP 状态码实测都是 `HTTP/2 200`。所以后端代码不能看到 200 就当成成功，必须读 `errcode`。

### 1.5.4 改坏一处试试

以下全部是实测输出（`hint` 每次不同；`from ip` 后面显示的是发请求那台电脑的公网 IP）。

**CorpID 写错：**

```text
https://qyapi.weixin.qq.com/cgi-bin/gettoken?corpid=wwabc1234567890&corpsecret=FAKESECRET
```

```json
{"errcode":40013,"errmsg":"invalid corpid, hint: [1797948819201853477485753], from ip: 3.83.98.63, more info at https://open.work.weixin.qq.com/devtool/query?e=40013"}
```

**CorpID 留空：**

```text
https://qyapi.weixin.qq.com/cgi-bin/gettoken?corpid=&corpsecret=FAKESECRET
```

```json
{"errcode":41002,"errmsg":"corpid missing, hint: [1797948820378852082620182], from ip: 3.83.98.63, more info at https://open.work.weixin.qq.com/devtool/query?e=41002"}
```

**漏掉 corpsecret：**

```text
https://qyapi.weixin.qq.com/cgi-bin/gettoken?corpid=wwabc1234567890
```

```json
{"errcode":41004,"errmsg":"corpsecret missing, hint: [1797948821560330785616284], from ip: 3.83.98.63, more info at https://open.work.weixin.qq.com/devtool/query?e=41004"}
```

**CorpID 对、Secret 错**：官方说明返回 `40001`（不合法的 secret 参数）。常见原因有三种：没传对参数；CorpID 和 Secret 不匹配，比如重置过 Secret 还在用旧的；应用已经停用。

> ⚠ 40001 未实机验证（需要一个真实 CorpID）。

| errcode | 含义 | 怎么查 |
|---|---|---|
| 40013 | CorpID 不对 | 到「我的企业」核对企业ID |
| 41002 | 没传 corpid | 检查网址拼写 |
| 41004 | 没传 corpsecret | 检查网址拼写 |
| 40001 | Secret 不对 | 重新查看 Secret，注意是不是这个应用的 |

## 1.6 把整个流程串起来

现在三个概念都有了，下面按顺序看员工点开应用后发生的全部事情：

```mermaid
graph TB
  S1["① 张三点开应用<br/>内置浏览器带着身份打开授权链接"] --> S2["② 企业微信认出 zhangsan<br/>生成 code，跳回 hr.abc.com/?code=..."]
  S2 --> S3["③ 你的服务器返回网页文件<br/>网页在手机上显示"]
  S3 --> S4["④ 网页 JS 读出 code<br/>请求 /api/me?code=..."]
  S4 --> S5["⑤ 后端用 CorpID + Secret<br/>调 gettoken 拿 access_token"]
  S5 --> S6["⑥ 后端用 access_token + code<br/>调 getuserinfo 拿 userid"]
  S6 --> S7["⑦ 后端查 HRDB.dbo.Employee<br/>WHERE LoginName = 'zhangsan'"]
  S7 --> S8["⑧ 后端返回 JSON<br/>网页显示姓名、手机号"]
```

一共 6 次网络请求：

| 序号 | 从 | 到 | 带了什么 | 拿回什么 |
|---|---|---|---|---|
| 1 | 手机内置浏览器 | `open.weixin.qq.com` 授权链接 | 授权参数 + 登录身份 | 跳转到你网站的指令（带 code） |
| 2 | 手机内置浏览器 | `https://hr.abc.com/?code=...` | code（在网址里） | 网页文件 |
| 3 | 网页 JS | `https://hr.abc.com/api/me?code=...` | code | 等 4–6 完成后拿到 JSON |
| 4 | 你的后端 | `qyapi.weixin.qq.com/cgi-bin/gettoken` | CorpID + Secret | access_token |
| 5 | 你的后端 | `qyapi.weixin.qq.com/cgi-bin/auth/getuserinfo` | access_token + code | userid |
| 6 | 你的后端 | SQL Server | userid | 姓名、手机号 |

第 2 次和第 3 次都发给你的网站：第 2 次是取网页文件，第 3 次是网页调后端接口。

### 1.6.1 为什么要绕这么一圈

最省事的写法，是让网页直接告诉后端"我是 zhangsan"：`/api/me?userid=zhangsan`。这样做是错的。

```mermaid
graph TB
  A["错误：/api/me?userid=zhangsan"] --> B["谁都能改成 ?userid=lisi<br/>看到李四的手机号"]
  C["正确：/api/me?code=..."] --> D["userid 由后端向企业微信问出来<br/>网页没法伪造"]
```

| 设计 | 防的是什么 |
|---|---|
| 网页只拿 code，不拿 userid | 防止冒充别人 |
| code 一次有效、5 分钟过期 | 被截获了也很快失效 |
| 可信域名（第 8 章配置） | 官方规定跳转的域名必须和应用的可信域名完全匹配，否则 getuserinfo 返回 50001，code 拿到别的网站也用不了 |
| Secret 只放后端 | 防止别人用你应用的身份调接口 |
| 企业可信 IP（第 8 章配置） | 只有登记过的服务器 IP 能调接口，否则返回 60020 |

### 1.6.2 后面各章做哪一段

| 环节 | 在哪一章实现 |
|---|---|
| ⑦ 查数据库，返回 JSON | 第 2 章（先用 `/api/employees/zhangsan` 直接按登录名查） |
| ⑧ 网页显示 | 第 3 章 |
| ③④⑤⑥ code 换 userid | 第 4 章 |
| 网页和接口放进同一个站点 | 第 5 章 |
| 部署到服务器 | 第 6 章 |
| ① ② 需要的域名和 HTTPS | 第 7 章 |
| 可信域名、可信 IP、应用主页，手机实测 | 第 8 章 |

## 🧱 类比

公司大楼由物业统一管门禁，你在楼里开了一家员工食堂。

| 生活场景 | 对应 |
|---|---|
| 员工早上刷工牌进楼，物业已经认识他 | 员工已经登录手机企业微信 |
| 员工到食堂门口，物业前台看看他的工牌，给他一张一次性取餐券，券上只有编号 | 企业微信认出员工，在网址后面附上 code |
| 食堂只拿到券，不知道这人是谁 | 网页只拿到 code |
| 收银员打电话问物业，先报食堂的营业执照号和密码 | 后端用 CorpID + Secret 换 access_token |
| 再问"这张券是谁的"，物业回答"张三" | 用 code 调 getuserinfo，拿到 userid |
| 收银员翻自己的员工花名册，查到张三的手机号 | 用 userid 查 `dbo.Employee` |
| 券用一次就作废，5 分钟不用也作废 | code 一次有效、5 分钟过期 |

这个类比有一处对不上：现实里物业会核对是谁拿着券来问，企业微信不管。code 被用掉之前，谁拿到它都能换出 userid。所以才需要可信域名、HTTPS 和 5 分钟过期这几道保护。

## ⚠ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 调完 gettoken 后，浏览器地址栏一输入 `qyapi` 就自动补全出带 Secret 的整条网址 | 浏览器把带 Secret 的网址存进了历史记录 | 本章实验做完就删掉这条历史记录。正式程序里 Secret 只放后端配置文件。如果怀疑泄露，到应用详情页重置 Secret |
| 调接口返回 HTTP 200，程序却拿不到 access_token | 企业微信业务错误也返回 HTTP 200（本章实测 40013、41002、41004 都是 200） | 以 `errcode == 0` 判断成功，不要只看 HTTP 状态码 |
| 换 userid 时返回 50001 | 跳转的域名和应用可信域名不完全一致；或者用的是"通讯录同步"的 Secret（官方说明它不能消费 code） | 用**这个自建应用**的 Secret；可信域名和 `redirect_uri` 的域名要完全一致 |
| 页面刷新后报 40029 | 刷新后网址里还是同一个 code，code 只能用一次 | 从应用入口重新打开；第 4 章会讲网页里怎样避免重复使用 |
| 在电脑浏览器里打开页面，网址里没有 code | 没有经过授权链接，或者电脑浏览器没有企业微信身份 | 网页授权要在手机企业微信里打开 |

## 🎯 动手练习

**练习 1：拼一条授权链接**

你的网页地址是 `https://hr.abc.com/me?from=app`，CorpID 是 `wwabc1234567890`，AgentId 是 `1000002`，state 填 `me`。写出完整的授权链接。

验收标准：
- 用 PowerShell 的 `[uri]::EscapeDataString` 得到的编码结果和你写的 `redirect_uri` 一致。
- 链接里 7 个部分（appid、redirect_uri、response_type、scope、state、agentid、#wechat_redirect）一个不少。

**练习 2：判断错误**

在浏览器里依次打开下面三条网址（第 3 条换成你自己的 CorpID，Secret 故意随便填）：

```text
https://qyapi.weixin.qq.com/cgi-bin/gettoken?corpid=wwabc1234567890&corpsecret=abc
https://qyapi.weixin.qq.com/cgi-bin/gettoken?corpsecret=abc
https://qyapi.weixin.qq.com/cgi-bin/gettoken?corpid=你的CorpID&corpsecret=abc
```

验收标准：写出每条返回的 `errcode`，并用一句话说明原因。

卡住了看文末参考答案。

## 📌 一句话总结

企业微信认出员工后给网页一个 code，后端拿 code 问出 userid 再查库。

## 下一章

先不碰企业微信：用 Minimal API 和 ADO.NET 写一个 `/api/employees/zhangsan` 接口，从 `HRDB.dbo.Employee` 查出一个员工并返回 JSON。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

**练习 1**

思路：`redirect_uri` 的值里有 `?` 和 `=`，必须整体编码，否则会和授权链接自己的参数混在一起。

```powershell
# 在任意目录执行
[uri]::EscapeDataString("https://hr.abc.com/me?from=app")
```

输出（用 .NET 的 `Uri.EscapeDataString` 实测）：

```text
https%3A%2F%2Fhr.abc.com%2Fme%3Ffrom%3Dapp
```

完整链接：

```text
https://open.weixin.qq.com/connect/oauth2/authorize?appid=wwabc1234567890&redirect_uri=https%3A%2F%2Fhr.abc.com%2Fme%3Ffrom%3Dapp&response_type=code&scope=snsapi_base&state=me&agentid=1000002#wechat_redirect
```

员工打开后会跳回 `https://hr.abc.com/me?from=app&code=...&state=me`。企业微信把 code 和 state 接在你原有参数的后面，官方示例里的写法也是这样。

**练习 2**

| 网址 | errcode | 原因 |
|---|---|---|
| 第 1 条 | 40013 | `wwabc1234567890` 是编的，不是真实的企业ID（本章 1.5.4 实测） |
| 第 2 条 | 41002 | 没传 corpid（实测返回 `corpid missing`） |
| 第 3 条 | 40001 | CorpID 是真的，Secret 是乱填的（官方说明，⚠ 未实机验证） |
