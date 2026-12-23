import json, re
P = json.load(open('/projects/sandbox/.tools/ch1parts.json', encoding='utf-8'))
F = '/projects/sandbox/summary/企业微信网页登录教程/docs/第01章-网页怎么知道你是谁.md'

head = P['head']
head = head.replace('''| 网页授权和 code | 企业微信认出员工后，发给你的网页一张一次性的"取餐券" |
| 三个凭证：CorpID、AgentId、Secret | 企业编号、应用编号、应用密码，分别放在哪里、谁能看 |''', '''| 三个凭证：CorpID、AgentId、Secret | 企业编号、应用编号、应用密码，分别放在哪里、谁能看 |
| 网页授权和 code | 企业微信认出员工后，发给你的网页一张一次性的"取餐券" |''')
head = head.replace('这一章把这件事的原理讲透：身份由谁掌握，经过哪几次跳转和请求，最后怎样落到你的数据库查询上。',
  '这一章把这件事的原理讲透：身份由谁掌握，手机、你的服务器、企业微信服务器三方之间经过哪几次跳转和请求，最后怎样落到你的数据库查询上。')

part_12 = r'''## 1.2 三方是谁，整体怎么走

### 1.2.1 三方各知道什么

整个过程只有三方在通信。本章所有的图都按这三方画成三列：

| 三方 | 包括什么 | 知道什么 | 不知道什么 |
|---|---|---|---|
| 手机企业微信 | 员工手机上的企业微信 App，以及在 App 里打开的你的网页（HTML + JavaScript） | App 知道当前登录的是张三 | 网页里的 JavaScript **不知道打开它的是谁**；也不知道你数据库里的手机号 |
| 你的后台服务器 | 你的网站程序（第 2 章起用 Minimal API 写）和它连的 SQL Server（`HRDB.dbo.Employee`） | 应用的密码 Secret；员工的姓名、手机号 | 不问企业微信，就不知道当前是谁在访问 |
| 企业微信服务器 | 腾讯的两个网站：`open.weixin.qq.com`（负责认人）、`qyapi.weixin.qq.com`（提供接口） | 每个员工的账号和部门；它发出去的每张"取餐券"对应谁 | 你数据库里的内容 |

关键在第一行：**App 知道是谁，网页不知道**。网页运行在企业微信内置的浏览器里，浏览器只负责显示页面，不会把"当前登录的员工是谁"告诉网页里的 JavaScript。身份掌握在企业微信手里，你的程序只能按企业微信规定的方式去**问**。

这套"问"的方式叫**网页授权**（OAuth2，一种行业通用的授权协议，企业微信按它设计了自己的流程）。

### 1.2.2 先看一张简图

下面是简化版，只画了最主要的 6 步。图从上往下按时间顺序读，每个箭头是一次数据传递：

```mermaid
sequenceDiagram
    autonumber
    participant P as 手机企业微信<br/>（App + 网页）
    participant S as 你的后台服务器<br/>（网站 + SQL Server）
    participant W as 企业微信服务器<br/>（腾讯）
    P->>W: 员工点开应用，App 带着张三的登录身份去认人
    W-->>P: 认出是张三，发一张取餐券 code，送回你的网页
    P->>S: 网页把 code 交给后台
    S->>W: 后台拿 code 问：这是谁？
    W-->>S: 是 zhangsan
    Note over S: 按 zhangsan 查数据库<br/>得到姓名、手机号
    S-->>P: 返回员工信息，网页显示
```

读这张图记住两件事：

| 记住 | 在图里 |
|---|---|
| 认人这件事发生在**手机和企业微信之间**，你的服务器不参与 | 第 1、2 步 |
| 你的服务器从头到尾只拿到 code，**身份是它自己去企业微信问出来的** | 第 3、4、5 步 |

后面三节逐段把这张图讲细：1.3 节讲后台拿什么身份去问（三个凭证），1.4 节讲第 1、2 步（网页授权和 code），1.5 节讲第 4、5 步（access_token 和换 userid）。1.6 节再把完整的流程画出来，一步不省略。

'''

part_13 = r'''## 1.3 概念一：三个凭证

**白话定义**：企业微信用三样东西认你的程序。CorpID 说明"哪家企业"，AgentId 说明"哪个应用"，Secret 是"这个应用的密码"。

**业务场景**：公司里可能建了好几个自建应用，比如"通知助手""考勤查询""工资条"。每个应用都有自己的 AgentId 和 Secret，权限互不影响。

**反例**：不要拿"通讯录同步"的 Secret 来做网页登录。它只能同步通讯录，官方说明它不能用来"消费 code"，用它换 userid 会报错（见踩坑警告）。

| 凭证 | 在哪里看 | 本例 | 用在哪里 | 能公开吗 |
|---|---|---|---|---|
| CorpID | 管理后台「我的企业 → 企业信息」页面底部的"企业ID" | `wwabc1234567890` | 授权链接（1.4 节）；后台调 `gettoken`（1.5 节） | 可以，授权链接里本来就有 |
| AgentId | 「应用管理 → 自建应用 → 点开应用」详情页 | `1000002` | 授权链接 | 可以 |
| Secret | 同一个详情页，点"查看"后会发到管理员的企业微信里 | 一长串字符 | **只在后台**调 `gettoken` 时用 | **不能**。拿到它的人可以用你应用的身份调接口 |

> ⚠ 本段未实机验证：管理后台的菜单名称和位置以你登录后看到的为准，企业微信后台界面会调整。

### 1.3.1 图解：三样东西分别出现在哪一方

```mermaid
sequenceDiagram
    participant P as 手机企业微信<br/>（App + 网页）
    participant S as 你的后台服务器<br/>（网站 + SQL Server）
    participant W as 企业微信服务器<br/>（腾讯）
    Note over W: 管理后台里登记了<br/>CorpID、AgentId、Secret<br/>应用主页、可信域名、可信 IP
    Note over S: 配置里存着<br/>CorpID、AgentId、Secret
    P->>W: 授权链接里带着 CorpID + AgentId（谁都能看到）
    S->>W: 调接口时带着 CorpID + Secret（只在这两方之间）
```

| 一方 | 能看到哪些凭证 | 为什么 |
|---|---|---|
| 手机企业微信 | CorpID、AgentId | 它们写在授权链接里，链接在手机上打开。这两样只是编号，公开没有风险 |
| 你的后台服务器 | 三样都有 | Secret 只放在这里：开发时在 VS 的用户机密里（第 4 章），上线时在服务器的 `appsettings.Production.json` 里（第 8 章） |
| 企业微信服务器 | 三样都有 | 它是发放这些凭证的一方，用它们核对来访的是不是你的应用 |

### 1.3.2 应用后台里还要登记的三项

凭证之外，应用详情页里还有三项和网页登录有关的设置，后面的流程会用到，这里先认识（第 11 章配置）：

| 设置 | 是什么 | 在流程里起什么作用 |
|---|---|---|
| 应用主页 | 员工在工作台点开应用时，企业微信打开的网址，本书填 `https://hr.abc.com/` | 整个流程的起点（1.6 节第 1 步） |
| 可信域名 | 允许接收 code 的网站域名，本书填 `hr.abc.com` | 企业微信只把 code 交给这个域名的网站使用（1.6.2 节） |
| 企业可信 IP | 允许用 Secret 调接口的服务器公网 IP | 别的 IP 拿着 Secret 也调不了接口（1.6.2 节） |

'''

link = P['link']
link = link.replace('### 1.3.2 最小例子：一条授权链接', '### 1.4.2 最小例子：一条授权链接')
link = link.replace('### 1.3.3 拆解：链接里每一段是什么', '### 1.4.3 拆解：链接里每一段是什么')
link = link.replace('| `appid` | `wwabc1234567890` | 你的 CorpID，告诉企业微信是哪家企业 |', '| `appid` | `wwabc1234567890` | 你的 CorpID（1.3 节），告诉企业微信是哪家企业 |')
link = link.replace('| `agentid` | `1000002` | 你的应用编号 |', '| `agentid` | `1000002` | 你的 AgentId（1.3 节），告诉企业微信是哪个应用 |')
link = link.replace('| `redirect_uri` | `https%3A%2F%2Fhr.abc.com%2F` | 发完 code 后把员工送回哪个网址。这是 `https://hr.abc.com/` 经过 URL 编码后的样子 |',
                    '| `redirect_uri` | `https%3A%2F%2Fhr.abc.com%2F` | 发完 code 后把员工送回哪个网址，域名必须是可信域名（1.3.2 节）。这是 `https://hr.abc.com/` 经过 URL 编码后的样子 |')
i = link.index('code 的官方规定（')
link_main, link_rules = link[:i], link[i:]
link_rules = link_rules.replace('code 的官方规定（', '### 1.4.4 code 的规定，以及网页为什么要把它从地址栏去掉\n\ncode 的官方规定（')
link_rules = link_rules.rstrip() + '''

code 是放在网址里送回来的，所以它会一直留在手机浏览器的地址栏里：`https://hr.abc.com/?code=...`。这带来一个问题：

| 时刻 | 地址栏 | 发生什么 |
|---|---|---|
| 刚跳回来 | `https://hr.abc.com/?code=AAAA...` | 网页把这个 code 交给后台，后台换出 userid，**code 作废** |
| 员工下拉刷新 | 还是 `https://hr.abc.com/?code=AAAA...` | 网页又把**同一个** code 交给后台，企业微信回答 40029（code 无效） |

所以网页拿到 code 以后，第一件事是把它从地址栏去掉（只改地址栏，不重新打开页面）。员工再刷新时，网址是 `https://hr.abc.com/`，没有 code，网页就会重新走一遍授权，拿一张新的 code。具体写法在第 7 章。

'''

part_14_top = r'''## 1.4 概念二：网页授权和 code

**白话定义**：员工打开应用时，企业微信先认出他，然后在跳回你网页的网址后面附上一个 code。code 是一张一次性的取餐券：它对应张三，但字面上看不出是谁，只有企业微信能告诉你。

**业务场景**：员工在手机上打开"我的工资条""我的审批""我的考勤"这类页面，页面要自动认出是谁，不能让员工再输一遍账号密码。

**反例（什么时候不用它）**：

| 场景 | 为什么不用网页授权 |
|---|---|
| 员工在电脑浏览器里打开页面 | 电脑浏览器没有企业微信的登录身份，拿不到这个员工的 code。电脑端要用企业微信的"扫码登录"，那是另一套流程，本教程不讲 |
| 公司外部的人（客户、供应商）访问 | 他们不是企业成员，企业微信不会给出 userid（1.5.5 节） |
| 公开的页面，谁看都一样（例如公司简介） | 不需要知道是谁，不用多走一次跳转 |

### 1.4.1 图解：认人、拿到 code 的过程

这一段只发生在手机和企业微信之间，你的后台服务器只负责提供网页和授权链接：

```mermaid
sequenceDiagram
    autonumber
    participant P as 手机企业微信<br/>（App + 网页）
    participant S as 你的后台服务器<br/>（网站 + SQL Server）
    participant W as 企业微信服务器<br/>（腾讯）
    Note over P: 早先：张三已经登录手机企业微信
    P->>S: 张三在工作台点开应用，App 打开应用主页 https://hr.abc.com/
    S-->>P: 返回网页 index.html
    P->>S: 网页发现网址里没有 code，向后台要授权链接
    S-->>P: 用配置里的 CorpID、AgentId 拼好授权链接，返回
    P->>W: 网页打开授权链接，App 同时带上张三的登录身份
    Note over W: 认出是 zhangsan<br/>生成 code，记下 code → zhangsan
    W-->>P: 302 跳转：请去 https://hr.abc.com/?code=CODE
    P->>S: 浏览器自动打开 https://hr.abc.com/?code=CODE
    S-->>P: 再次返回网页 index.html，这次网址里有 code
```

逐步看：

| 步骤 | 发生了什么 | 为什么这样 |
|---|---|---|
| 1 | 张三点开应用，企业微信打开**应用主页** | 应用主页是在管理后台给应用填的网址（1.3.2 节）。员工从工作台进来，第一站就是你的网页 |
| 2 | 你的服务器返回 `index.html` | 和打开任何网页一样 |
| 3 | 网页检查网址，发现没有 code，向后台要授权链接 | 没有 code 说明还没认人。授权链接里要用 CorpID、AgentId 和跳回地址，这些配置放在后台，网页向后台要，配置只维护一份 |
| 4 | 后台拼好授权链接返回 | 链接格式见 1.4.2 节 |
| 5 | 网页打开授权链接，**企业微信 App 同时带上张三的登录身份** | 只有在企业微信 App 里打开才会带身份。官方文档对链接末尾 `#wechat_redirect` 的说明是"终端使用此参数判断是否需要带上身份信息" |
| 黄框 | 企业微信认出 zhangsan，生成 code，记下对应关系 | 生成 code 的那一刻，企业微信已经知道是谁在打开 |
| 6 | 企业微信回复 **302 跳转** | 302 是 HTTP 的一种回答，意思是"请去另一个地址"，新地址里附带了 code |
| 7 | 浏览器自动打开新地址 | 浏览器收到 302 会自动跳过去，员工只看到页面闪一下 |
| 8 | 你的服务器又返回一次 `index.html` | 同一个网页被打开了两次，这次网址里有 code，网页就进入下一段：把 code 交给后台（1.5 节） |

身份具体用什么形式从 App 带到企业微信服务器，官方没有公开。你只需要知道结论：**认人只在第 5 步发生，在手机和企业微信之间完成；你的服务器拿到的只有 code。**

'''

part_14_bad = r'''### 1.4.5 改坏一处试试

| 改法 | 结果 | 原因 |
|---|---|---|
| 把授权链接复制到电脑浏览器里打开 | 企业微信显示"请在企业微信客户端打开链接"，不发 code（第 7 章实测） | 电脑浏览器没有企业微信的登录身份可带 |
| 链接末尾漏掉 `#wechat_redirect` | 手机上拿不到身份信息 | 企业微信 App 靠它判断是否带上身份 |
| 拿到 code 后不从地址栏去掉，然后刷新 | 后台换 userid 时返回 `40029` | 1.4.4 节 |

'''

token = P['token']
i = token.index('## 1.6')  if '## 1.6' in token else len(token)
token = token.replace('### 1.5.1 图解：凭证之间的换取关系', '### 1.5.1 图解：凭证之间的换取关系')
token = token.replace('''  I -->|"WHERE LoginName = @userid"| R["姓名、手机号"]''', '''  I -->|"WHERE LoginName = @userid"| R["姓名、手机号"]
  T --> D["调 user/get、department/get<br/>1.5.6 节"]
  I --> D
  D --> N["部门名称"]''')

part_15_head = r'''## 1.5 概念三：access_token，以及用它换 userid、查部门

**白话定义**：access_token 是你的服务器调企业微信接口时用的临时通行证。先用 CorpID + Secret 换一个，有效期 7200 秒（2 小时），之后调别的接口时都带上它。

**业务场景**：后台收到网页交来的 code 以后，先调一次 `gettoken` 拿 access_token，再带着它去换 userid、查部门。

**反例**：不要把 access_token 交给网页使用。也不要在网页的 JavaScript 里调 `gettoken`，因为那样 Secret 就得写进网页代码，任何人打开浏览器的开发者工具都能看到。

为什么不直接拿 Secret 调各个接口，而要多换一次 token？因为 token 2 小时就过期。万一在日志或网络传输中泄露，损失也限制在 2 小时内；Secret 只在换 token 这一个接口里出现。

这一节对应简图（1.2.2 节）的第 4、5 步。它全部发生在**你的后台服务器和企业微信服务器之间**，手机不参与：

```mermaid
sequenceDiagram
    autonumber
    participant P as 手机企业微信<br/>（App + 网页）
    participant S as 你的后台服务器<br/>（网站 + SQL Server）
    participant W as 企业微信服务器<br/>（腾讯）
    P->>S: 网页把 code 交给后台：/api/me?code=CODE
    S->>W: gettoken：CorpID + Secret
    W-->>S: access_token（2 小时有效）
    S->>W: auth/getuserinfo：access_token + code
    W-->>S: userid = zhangsan
```

'''

part_15_userid = r'''### 1.5.5 用 code 换 userid

拿到 access_token 以后，后台带着它和网页交来的 code，调这个接口（《获取访问用户身份》，<https://developer.work.weixin.qq.com/document/path/91023>）：

```text
GET https://qyapi.weixin.qq.com/cgi-bin/auth/getuserinfo?access_token=ACCESS_TOKEN&code=CODE
```

企业微信收到后，查出这个 code 在 1.4.1 节第 5 步时记下的是谁，然后让这个 code 作废。官方给出的返回有两种：

```json
{ "errcode": 0, "errmsg": "ok", "userid": "zhangsan" }
```

```json
{ "errcode": 0, "errmsg": "ok", "openid": "OPENID" }
```

第一种是企业成员打开的，拿到了 userid。第二种是**非企业成员**打开的，只有 openid，没有 userid。

所以 `errcode` 为 0 还不够，必须再确认返回里**有 userid**，才能拿它去查数据库。另外，只要是企业成员，不管在不在应用的可见范围内，接口都会返回 userid。

拿一个假 token、假 code 调接口（实测）：

```text
GET https://qyapi.weixin.qq.com/cgi-bin/auth/getuserinfo?access_token=FAKETOKEN&code=FAKECODE
```

```json
{"errcode":40014,"errmsg":"invalid access_token"}
```

企业微信先检查 access_token，token 是假的，所以还没检查到 code 就返回了。token 是真的、code 是假的或用过的，返回的是 `40029`（第 5 章）。

### 1.5.6 查部门名称：同一个 token 再调两个接口

拿到 userid 以后，姓名和手机号在你自己的数据库里，用 `WHERE LoginName = 'zhangsan'` 查就行。部门名称在企业微信通讯录里，要再问企业微信两次，用法和换 userid 完全一样：都是带上同一个 access_token 发 GET 请求，看 errcode。

```mermaid
sequenceDiagram
    autonumber
    participant S as 你的后台服务器<br/>（网站 + SQL Server）
    participant W as 企业微信服务器<br/>（腾讯）
    S->>W: user/get：access_token + userid=zhangsan
    W-->>S: department = [2]（只有部门 ID）
    S->>W: department/get：access_token + id=2
    W-->>S: name = 销售部
    Note over S: 查 HRDB.dbo.Employee<br/>得到姓名、手机号
```

| 接口 | 带什么 | 拿回什么 | 为什么要它 |
|---|---|---|---|
| `user/get` | access_token + userid | `department`：部门 ID 的数组，例如 `[2]`；一个人属于多个部门时是 `[3, 4]` | 只有它知道这个人在哪些部门，但给的是编号 |
| `department/get` | access_token + 部门 ID | `name`：部门名称 | 把编号换成名称。属于几个部门就调几次 |

为什么手机号不也从企业微信拿：2022 年 6 月 20 日以后新建的自建应用，`user/get` 不再返回手机号。代码在第 6 章。

'''

part_16 = r'''## 1.6 把整个流程串起来

前面三节分段讲完了，下面把员工点开应用后发生的全部事情一步不省略地画出来。三列还是那三方，从上往下按时间顺序读，每个箭头是一次数据传递，黄框是某一方自己内部做的事。

```mermaid
sequenceDiagram
    autonumber
    participant P as 手机企业微信<br/>（App + 网页）
    participant S as 你的后台服务器<br/>（hr.abc.com + SQL Server）
    participant W as 企业微信服务器<br/>（腾讯）

    Note over P,W: 第一段：认人，拿到 code（1.4 节）
    P->>S: 点开应用，打开应用主页 https://hr.abc.com/
    S-->>P: 返回网页 index.html
    P->>S: 网页发现没有 code，请求 /api/auth-url
    S-->>P: 返回授权链接 open.weixin.qq.com/...
    P->>W: 打开授权链接，App 同时带上张三的登录身份
    Note over W: 认出是 zhangsan<br/>生成 code，记下 code → zhangsan
    W-->>P: 302 跳转：请去 https://hr.abc.com/?code=CODE
    P->>S: 浏览器自动打开 https://hr.abc.com/?code=CODE
    S-->>P: 再次返回 index.html

    Note over P,W: 第二段：后台用 code 换出身份（1.5 节）
    P->>P: 网页先把 code 从地址栏去掉
    P->>S: 请求 /api/me?code=CODE
    S->>W: gettoken：CorpID + Secret
    W-->>S: access_token
    S->>W: auth/getuserinfo：access_token + code
    Note over W: 查 code 对应谁，然后让 code 作废
    W-->>S: userid = zhangsan

    Note over P,W: 第三段：查部门、查数据库，返回结果（1.5.6 节）
    S->>W: user/get：access_token + userid
    W-->>S: department = [2]（部门 ID）
    S->>W: department/get：access_token + 部门 ID 2
    W-->>S: name = 销售部
    Note over S: 查 HRDB.dbo.Employee<br/>WHERE LoginName = 'zhangsan'<br/>得到姓名、手机号
    S-->>P: JSON：登录名、姓名、手机号、部门
    Note over P: 页面显示<br/>张三 / 13800000001 / 销售部
```

看这张图要抓住三点：

| 要点 | 图里的位置 |
|---|---|
| **只有手机企业微信知道"是谁在打开"**，它把登录身份交给企业微信服务器，不交给你的服务器 | 第 5 步 |
| **手机拿到的只是 code**，code 到了你的服务器，你的服务器再拿它去问企业微信 | 第 7、10、13 步 |
| **Secret 和 access_token 只在你的服务器和企业微信服务器之间传**，从不经过手机 | 第 11–18 步都在右边两列之间 |

### 1.6.1 逐步说明

| 步骤 | 从 → 到 | 做什么 | 前面在哪讲过 | 代码在第几章 |
|---|---|---|---|---|
| 1 | 手机 → 你的服务器 | 员工点开应用，App 打开应用主页 `https://hr.abc.com/` | 1.3.2 节（应用主页） | 第 11 章配置应用主页 |
| 2 | 你的服务器 → 手机 | 返回网页文件 `index.html` | 1.4.1 节 | 第 3 章 |
| 3 | 手机 → 你的服务器 | 网页发现网址里没有 code，请求 `/api/auth-url` 要授权链接 | 1.4.1 节 | 第 7 章 |
| 4 | 你的服务器 → 手机 | 用 CorpID、AgentId、跳回地址拼好授权链接 | 1.3 节、1.4.2 节 | 第 7 章 |
| 5 | 手机 → 企业微信 | 网页打开授权链接，App 带上张三的登录身份 | 1.4.1 节 | 无（企业微信 App 自己做） |
| 黄框 | 企业微信内部 | 认出 zhangsan，生成 code，记下对应关系 | 1.4.1 节 | 无 |
| 6 | 企业微信 → 手机 | 302 跳转，让浏览器去 `https://hr.abc.com/?code=CODE` | 1.4.1 节、1.4.3 节 | 无 |
| 7 | 手机 → 你的服务器 | 浏览器自动打开带 code 的网址 | 1.4.1 节 | 无 |
| 8 | 你的服务器 → 手机 | 再次返回 `index.html`，这次网址里有 code | 1.4.1 节 | 第 3 章 |
| 9 | 手机 → 手机（网页内部） | 网页先把 code 从地址栏去掉 | 1.4.4 节 | 第 7 章 |
| 10 | 手机 → 你的服务器 | 网页请求 `/api/me?code=CODE`，只交 code，不交任何身份 | 1.5 节、1.6.2 节 | 第 5、7 章 |
| 11 | 你的服务器 → 企业微信 | `gettoken`：带上 CorpID + Secret | 1.5.2 节 | 第 4 章 |
| 12 | 企业微信 → 你的服务器 | 返回 access_token | 1.5.3 节 | 第 4 章 |
| 13 | 你的服务器 → 企业微信 | `auth/getuserinfo`：带上 access_token + code | 1.5.5 节 | 第 5 章 |
| 黄框 | 企业微信内部 | 查 code 对应谁，让 code 作废 | 1.4.4 节、1.5.5 节 | 无 |
| 14 | 企业微信 → 你的服务器 | 返回 userid = zhangsan | 1.5.5 节 | 第 5 章 |
| 15 | 你的服务器 → 企业微信 | `user/get`：带上 access_token + userid | 1.5.6 节 | 第 6 章 |
| 16 | 企业微信 → 你的服务器 | 返回部门 ID 数组 `[2]` | 1.5.6 节 | 第 6 章 |
| 17 | 你的服务器 → 企业微信 | `department/get`：带上 access_token + 部门 ID | 1.5.6 节 | 第 6 章 |
| 18 | 企业微信 → 你的服务器 | 返回部门名称"销售部" | 1.5.6 节 | 第 6 章 |
| 黄框 | 你的服务器内部 | 按 zhangsan 查 `HRDB.dbo.Employee`，得到姓名、手机号 | 1.1 节 | 第 2、5 章 |
| 19 | 你的服务器 → 手机 | 返回 JSON：登录名、姓名、手机号、部门 | 1.1 节 | 第 5、6 章 |
| 黄框 | 手机内部 | 网页把 JSON 填进页面 | — | 第 3、7 章 |

第 9 步"去掉地址栏的 code"在网页内部完成，没有网络请求，所以图里画成一个从手机指回手机自己的箭头。表里的步骤号和图里箭头上的编号一一对应。

后面各章说的"第 1 章的 8 个环节"，是把这些步骤合并后的叫法：

| 环节 | 对应上表的步骤 | 一句话 |
|---|---|---|
| ① | 1–5 | 员工点开应用，带着身份打开授权链接 |
| ② | 黄框、6 | 企业微信认出员工，生成 code，跳回你的网页 |
| ③ | 7–8（以及 1–2） | 你的服务器返回网页文件 |
| ④ | 9–10 | 网页去掉地址栏的 code，把 code 交给后台 |
| ⑤ | 11–12 | 后台取 access_token |
| ⑥ | 13–14 | 后台用 code 换 userid |
| ⑦ | 15–18、查库 | 后台查部门名称、查数据库 |
| ⑧ | 19 | 返回 JSON，网页显示 |

'''

why = r'''### 1.6.2 为什么要绕这么一圈

最省事的写法，是让网页直接告诉后台"我是 zhangsan"：`/api/me?userid=zhangsan`。这样做是错的。

**错误做法**：身份由网页说了算。

```mermaid
sequenceDiagram
    participant P as 手机企业微信<br/>（App + 网页）
    participant S as 你的后台服务器<br/>（网站 + SQL Server）
    P->>S: /api/me?userid=zhangsan
    S-->>P: 张三的手机号
    Note over P: 任何人把网址改成 userid=lisi
    P->>S: /api/me?userid=lisi
    S-->>P: 李四的手机号（泄露了）
```

**正确做法**：网页只交 code，身份由后台向企业微信问出来。

```mermaid
sequenceDiagram
    participant P as 手机企业微信<br/>（App + 网页）
    participant S as 你的后台服务器<br/>（网站 + SQL Server）
    participant W as 企业微信服务器<br/>（腾讯）
    P->>S: /api/me?code=CODE
    S->>W: 这个 code 是谁？
    W-->>S: zhangsan
    S-->>P: 张三自己的信息
    Note over P: 有人编一个假 code 或重复使用旧 code
    P->>S: /api/me?code=假的
    S->>W: 这个 code 是谁？
    W-->>S: 40029：code 无效
    S-->>P: 身份验证失败
```

| 设计 | 防的是什么 |
|---|---|
| 网页只交 code，不交 userid | 防止改网址冒充别人 |
| code 一次有效、5 分钟过期 | 被截获了也很快失效 |
| 可信域名（第 11 章配置） | 官方规定跳转的域名必须和应用的可信域名完全匹配，否则 getuserinfo 返回 50001，code 拿到别的网站也用不了 |
| Secret 只放后台 | 防止别人用你应用的身份调接口 |
| 企业可信 IP（第 11 章配置） | 只有登记过的服务器 IP 能调接口，否则返回 60020 |

'''

tail = P['tail'].replace('### 1.6.2 后面各章做哪一段', '### 1.6.3 后面各章做哪一段')
ans = P['ans']

s = head + part_12 + part_13 + part_14_top + link_main + link_rules + part_14_bad + part_15_head + token.replace('## 1.6 把整个流程串起来', '') + part_15_userid + part_16 + why + tail + ans
open(F, 'w', encoding='utf-8').write(s)
print(s.count('\n'))
