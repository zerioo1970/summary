# 第 10 章 域名、备案和 HTTPS 证书

## 这一章做什么

第 9 章网站已经在服务器上运行，但只能用 `http://192.168.1.20/`（或 `:8080`）在公司内网访问。企业微信要求：网页授权跳回的地址必须在**可信域名**下，而这个域名的 **ICP 备案主体要和企业微信认证的企业一致**。这一章把网站变成 `https://hr.abc.com/`：

| 要办的事 | 结果 | 花多少时间 |
|---|---|---|
| 用公司名义注册域名 | 有了 `abc.com`（示例） | 当天 |
| ICP 备案 | 拿到备案号，例如"京ICP备2027000000号-1" | 通常 1–3 周，主要是等管局审核 |
| DNS 解析、端口映射 | 在外网输入 `hr.abc.com` 能找到你的服务器 | 当天 |
| 申请免费 HTTPS 证书，IIS 绑定 443 | 地址栏显示锁图标 | 半小时 |
| http 自动跳到 https；页面底部显示备案号 | 网站代码的最终版本 | 半小时 |

**备案最费时间，建议现在就开始办**，其余几章可以同时进行。

本章的步骤要按顺序做，而且分两段：

| 什么时候做 | 步骤 | 为什么 |
|---|---|---|
| 现在就做 | 1 注册域名、2 提交备案 | 备案要等 1–3 周 |
| **拿到备案号以后**再做 | 3 DNS 解析 → 4 端口映射 → 5 IIS 绑定域名 → 6 申请证书 → 7 改配置 → 8 加备案号 → 9 http 跳 https | 没备案的域名解析到大陆的服务器上，访问会被运营商拦截，第 6 步申请证书也过不了 |

本章主要是办手续和配置服务器，代码只改两处：`index.html` 底部加备案号，项目里加一个 `web.config` 放跳转规则。本章引入 3 个新概念：

| 概念 | 一句话 |
|---|---|
| ICP 备案 | 在中国大陆的服务器上用域名开网站，要先向工信部登记，拿到备案号 |
| DNS 解析和端口映射 | 让 `hr.abc.com` 指到公司的公网 IP，再由公司的路由器或防火墙转给内网的服务器 |
| HTTPS 证书 | 证明"这个网站确实是 hr.abc.com"，并且让传输加密；用 win-acme 免费申请、自动续期 |

## 开始之前

- 第 9 章：`http://192.168.1.20/`（情况 B 是 `:8080`）能打开网站；记住你是第 9 章步骤 1 的情况 A 还是情况 B。
- 准备好公司的营业执照、法定代表人和网站负责人的身份证件（备案要用）。
- 知道公司的网络情况：有没有**固定公网 IP**，外网访问能不能到达服务器的 80、443 端口。这一点问公司的网络管理员或宽带运营商。

> ⚠ 本章的注册、备案、DNS、证书申请都无法在沙箱里实测，**全部未实机验证**。备案的材料和流程以你选的接入商、所在省份管局的要求为准；下面写的是一般流程。本章引用的几项事实已核对：win-acme 最新版本（v2.4.1，2026-11-10 发布，来自它的 GitHub 发布页）、Let's Encrypt 证书有效期的调整时间（来自 Let's Encrypt 官方公告）、电脑浏览器打开授权链接显示的页面（第 9 章实测）。

本章用到的示例值：

| 项目 | 示例值 |
|---|---|
| 公司域名 | `abc.com` |
| 网站地址 | `hr.abc.com` |
| 公司公网 IP | `203.0.113.8`（示例，这是专门用于文档的地址段） |
| 服务器内网 IP | `192.168.1.20` |

---

## 一、原理

### 10.1 员工的手机是怎样找到你的服务器的

```mermaid
graph TB
  A["员工手机：打开 https://hr.abc.com/"] --> B["DNS 查询：hr.abc.com 是哪个 IP？<br/>回答 203.0.113.8（公司公网 IP）"]
  B --> C["连到 203.0.113.8 的 443 端口<br/>到达公司的路由器或防火墙"]
  C --> D["端口映射：公网 443 转给内网<br/>192.168.1.20 的 443"]
  D --> E["IIS 用 hr.abc.com 的证书握手<br/>交给 WeComLogin 网站"]
```

| 环节 | 不做会怎样 |
|---|---|
| 域名 + DNS 解析 | 手机不知道 `hr.abc.com` 在哪 |
| 端口映射 | 请求到了公司门口进不来 |
| ICP 备案 | 中国大陆的网络运营商会拦截未备案域名的访问；企业微信也不接受它做可信域名 |
| HTTPS 证书 | 浏览器提示不安全；传输不加密，code 可能被人截获（第 1 章 1.6.2 节） |

### 10.2 为什么企业微信要求备案主体和企业一致

企业微信把 code 送到可信域名的网站上，有了 code 就能换出员工身份。如果允许随便填别人的域名，code 就可能被送到不相干的网站去。所以现在新建的自建应用，可信域名的 ICP 备案主体必须和企业微信认证的企业相同或有关联关系。主体不一致时，企业微信后台会拒绝（开发者社区里有人遇到的提示是"该域名主体为第三方服务商，请使用企业主体域名"）。

这也是第 5–7 章在开发电脑上只能看到 40029 这类回答的原因：没有可信域名，真实的 code 就到不了你的网站。

### 10.3 HTTPS 证书怎么来

| 来源 | 费用 | 有效期 | 续期 |
|---|---|---|---|
| Let's Encrypt，用 win-acme 在 IIS 上申请（本书做法） | 免费 | 目前 90 天；按官方公告，2027 年 2 月 10 日起改为 64 天，2028 年 2 月 16 日起改为 45 天 | win-acme 建一个计划任务自动续期，不用你管 |
| 云服务商、域名注册商提供的免费证书 | 免费 | 以各家说明为准 | 一般要手动下载、手动换 |
| 购买商业证书 | 收费 | 以购买的为准 | 到期前手动换 |

有效期越来越短，手工续期迟早会忘，所以选能自动续期的做法。

---

## 二、办理步骤

### 步骤 1：用公司名义注册域名

1. 在一家域名注册商（例如阿里云、腾讯云、华为云等）注册账号，**用公司的企业实名认证**，不要用个人账号。
2. 注册一个域名，例如 `abc.com`。如果公司已经有官网域名，可以直接用它的子域名 `hr.abc.com`，不用另买。
3. 完成域名的实名认证（上传营业执照）。

为什么一定要公司名义：备案时要求域名所有者和备案主体一致；企业微信又要求备案主体和企业一致。三者都是同一家公司才行。

### 步骤 2：ICP 备案

备案要通过"接入商"提交，也就是你服务器所在网络的提供商：

| 服务器放在哪 | 找谁备案 |
|---|---|
| 公司自己的机房，用运营商的企业专线 | 运营商（电信、联通、移动），先问清楚这条专线能不能备案、能不能开放 80/443 端口 |
| 云服务器 | 云服务商的备案系统 |

> 普通的企业宽带往往不能备案，或者运营商会封掉入站的 80、443 端口。如果是这种情况，网站可能要放到云服务器上，那时"网站和 SQL Server 在同一台机器"的前提就变了，要另外考虑数据库怎样连。**先问清楚再动手。**

一般流程（以接入商的实际要求为准）：

1. 在接入商的备案系统里填写主体信息（公司）、网站信息（域名、网站名称、内容）。
2. 上传营业执照、法定代表人和网站负责人的身份证件，网站负责人按要求做人脸核验。
3. 接入商初审，然后提交到公司所在省的通信管理局（管局）审核。
4. 审核通过后，收到短信和邮件，里面有**备案号**，例如"京ICP备2027000000号-1"。

拿到备案号以后，网站页面底部要显示它，并链接到工信部备案管理系统 `https://beian.miit.gov.cn/`（步骤 8）。

### 步骤 3：DNS 解析

在域名注册商的"域名解析"里加一条记录：

| 记录类型 | 主机记录 | 记录值 | 含义 |
|---|---|---|---|
| A | `hr` | `203.0.113.8`（公司公网 IP） | `hr.abc.com` 指向这个 IP |

解析一般几分钟到几十分钟生效。**在你的电脑上**检查：

```powershell
# 你的电脑，PowerShell
Resolve-DnsName hr.abc.com
```

返回里 `IPAddress` 是 `203.0.113.8` 就对了。

### 步骤 4：端口映射

请公司的网络管理员在路由器或防火墙上设置：公网 IP 的 80、443 端口，转发到 `192.168.1.20` 的 80、443 端口。

为什么 80 也要开，**而且以后一直开着**：步骤 6 申请证书时，Let's Encrypt 要从外网访问 `http://hr.abc.com/.well-known/acme-challenge/...` 来确认这个域名归你管。证书每两个月左右自动续期一次，每次续期都要再验证一次。80 端口关掉，续期就失败，证书到期后员工打开网站会看到证书错误。如果 80 端口实在开不了，win-acme 也支持改用 DNS 记录验证（它有阿里云等 DNS 的插件），步骤更复杂，本书不展开。

**员工连公司 Wi-Fi 时**：手机查到的 `hr.abc.com` 是公司的公网 IP `203.0.113.8`，请求要从内网绕到公网 IP 再转回服务器。很多路由器不支持这样绕回来，结果是手机流量能打开、连上公司 Wi-Fi 打不开。两种解决办法，请网络管理员选一种：

| 做法 | 怎么做 |
|---|---|
| 路由器打开"NAT 回流"（也叫 NAT 回环、Hairpin NAT） | 在路由器或防火墙的端口映射设置里打开，名称各厂家不同 |
| 内网 DNS 单独解析 | 公司内网的 DNS 服务器上加一条：`hr.abc.com` → `192.168.1.20`。内网设备直接连服务器，外网设备还是走公网 IP |

两种都做不到时，至少要告诉员工"用手机流量打开"。

服务器上的防火墙也要放行 443（第 9 章步骤 8 只放了 80 或 8080）：

```powershell
# 服务器上，管理员 PowerShell
New-NetFirewallRule -DisplayName "WeComLogin HTTPS 443" -Direction Inbound -Protocol TCP -LocalPort 443 -Action Allow
```

### 步骤 5：IIS 网站绑定主机名

**在服务器上**打开 IIS 管理器 → 网站 `WeComLogin` → 右侧「绑定」：

| 第 9 章的情况 | 怎么改 |
|---|---|
| 情况 A（网站绑定的是 80） | 选中 http 80 那一条 →「编辑」→ 主机名填 `hr.abc.com` → 确定 |
| 情况 B（网站绑定的是 8080，80 被别的网站占用） | 「添加」→ 类型 http、端口 80、主机名 `hr.abc.com` → 确定；再选中 8080 那一条 →「删除」。服务器上第 9 章加的"WeComLogin 测试 8080"防火墙规则也删掉：`Remove-NetFirewallRule -DisplayName "WeComLogin 测试 8080"` |

情况 B 里，别的网站绑定的 `http *:80:`（主机名为空）还在。IIS 先按主机名找网站：访问 `hr.abc.com` 的请求交给 `WeComLogin`，其余的照旧交给原来的网站，互不影响。

**在一台外网的设备上**（例如关掉 Wi-Fi 的手机）打开 `http://hr.abc.com/`，看到第 9 章 9.4 节那张"请在企业微信客户端打开链接"的页面，说明域名、解析、端口映射都通了。

> 绑定主机名以后，用 `http://192.168.1.20/` 就打不开这个网站了，因为 IIS 按主机名找网站。内网测试也要用域名。

### 步骤 6：用 win-acme 申请证书

1. **在服务器上**从 win-acme 的 GitHub 发布页 <https://github.com/win-acme/win-acme/releases> 下载最新版。写这一章时是 v2.4.1，x64 的文件名是 `win-acme.v2.4.1.2444.x64.pluggable.zip`（已核对发布页）。
2. 解压到 `C:\Program Files\win-acme`。win-acme 官方建议放在这里：续期任务每天从这个文件夹运行程序，放在"下载"之类的临时文件夹里，以后被清理掉，续期就停了。
3. 在这个文件夹里右键 `wacs.exe` →「以管理员身份运行」。
4. 按下表操作。菜单是英文的，下面的英文按 win-acme 官方《Getting started》的说明写，具体文字以你看到的为准（⚠ 未实机验证）：

| 屏幕上问的 | 你输入 | 说明 |
|---|---|---|
| 主菜单，有 `N: Create certificate (default settings)` 等选项 | `N` | 用默认设置创建证书：从 IIS 网站的绑定里取域名，用 http 验证 |
| 列出 IIS 里的网站，问要扫描哪个网站的主机名 | `WeComLogin` 前面的编号 | 只选本书的网站。情况 B 不要选别的网站 |
| 列出这个网站的绑定（`hr.abc.com`），问要包含哪些 | 直接回车 | 默认全部包含，只有 `hr.abc.com` 一个 |
| 第一次使用时问邮箱 | 你的邮箱 | 证书续期出问题时 Let's Encrypt 会发邮件提醒 |
| 问是否同意服务条款 | `y` | — |

5. 接着 win-acme 自动做完下面的事，屏幕上会一行一行显示进度：
   - 用它自带的"SelfHosting"方式验证：临时在 80 端口上回答 `/.well-known/acme-challenge/...` 的请求，不往你的网站文件夹里放文件，所以 ASP.NET Core 网站也不用为它做任何设置；
   - 申请证书，在 IIS 的 `WeComLogin` 网站上加一条 https、443、主机名 `hr.abc.com` 的绑定；
   - 在"任务计划程序"里建一个每天运行的续期任务（以 `SYSTEM` 账户运行，所以第 9 章步骤 7 给了 `SYSTEM` 权限）。
6. 回到主菜单后输入 `Q` 退出。

**看到什么算做对**：

- 外网设备打开 `https://hr.abc.com/`，地址栏有锁图标，页面同样是"请在企业微信客户端打开链接"；
- IIS 管理器里网站 `WeComLogin` 的「绑定」有 http 80 和 https 443 两条，主机名都是 `hr.abc.com`；
- 「任务计划程序」→「任务计划程序库」里有一个名字以 `win-acme` 开头的任务。

以后想确认续期没问题：再运行 `wacs.exe`，主菜单选 `A: Manage renewals`，能看到这张证书和下次续期的日期。

### 步骤 7：更新生产配置

**在服务器上**编辑 `D:\sites\WeComLogin\appsettings.Production.json`，把 `RedirectUri` 改成：

```json
"RedirectUri": "https://hr.abc.com/"
```

改完后在 IIS 管理器里回收应用程序池 `WeComLogin`（右键 →「回收」），让程序重新读配置。

> 第 7 章的程序在启动时读一次配置，所以改了配置文件要回收应用程序池。

### 步骤 8：页面底部显示备案号

这是网站代码最后的两处改动之一（另一处是步骤 9 的 `web.config`）。两步都做完，`code/ch10/WeComLogin` 就是可以直接部署的完整项目。

把**开发电脑上**的 `wwwroot\index.html` 整个替换成下面的内容（仓库 `code/ch10/WeComLogin/wwwroot/index.html`），把备案号 `京ICP备2027000000号-1` 换成你拿到的：

```html
<!-- D:\wecom-login\WeComLogin\wwwroot\index.html -->
<!doctype html>
<html lang="zh-CN">
<head>
  <meta charset="utf-8">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <title>员工信息</title>
  <style>
    body { font-family: sans-serif; margin: 24px; font-size: 18px; }
    .err { color: #c00; }
    footer { margin-top: 40px; font-size: 13px; text-align: center; }
    footer a { color: #888; }
  </style>
</head>
<body>
  <h1>员工信息</h1>
  <!-- 状态一：加载中（一打开就显示） -->
  <p id="msg">正在识别身份…</p>
  <!-- 状态二：成功 -->
  <div id="info" hidden>
    <p>登录名：<span id="loginName"></span></p>
    <p>姓名：<span id="empName"></span></p>
    <p>手机：<span id="mobile"></span></p>
    <p>部门：<span id="deptNames"></span></p>
  </div>
  <!-- 状态三：失败时，给一个重新打开的链接 -->
  <p id="retry" hidden><a href="/">重新打开</a></p>

  <!-- 🟨 第 10 章：页面底部显示 ICP 备案号，链接到工信部备案管理系统。上线前换成你的备案号 -->
  <footer>
    <a href="https://beian.miit.gov.cn/" target="_blank">京ICP备2027000000号-1</a>
  </footer>

  <script>
    const msg = document.getElementById('msg');
    // 企业微信跳回来时，网址是 /?code=...&state=wecom
    const code = new URLSearchParams(location.search).get('code');

    function showError(text) {
      msg.textContent = text;
      msg.className = 'err';
      document.getElementById('retry').hidden = false;
    }

    async function start() {
      if (!code) {
        // 没有 code：向后端要授权链接，然后跳过去。跳走以后本页后面的代码不再执行
        const res = await fetch('/api/auth-url');
        const data = await res.json();
        location.href = data.url;
        return;
      }

      // 有 code：先把 code 从地址栏去掉。员工再刷新时网址是 /，会重新走授权拿新 code，
      // 不会拿着用过的 code 再来一次（那样会报 40029）
      history.replaceState(null, '', '/');

      const res = await fetch('/api/me?code=' + encodeURIComponent(code));
      if (!res.ok) {
        // 400/401/403/404 时后端返回 { message: ... }；500 异常时可能不是 JSON
        let text = '服务器出错，状态码 ' + res.status;
        try {
          text = (await res.json()).message;
        } catch {
          // 不是 JSON，保留上面那句
        }
        showError(text);
        return;
      }

      const data = await res.json();
      document.getElementById('loginName').textContent = data.loginName;
      document.getElementById('empName').textContent = data.empName;
      document.getElementById('mobile').textContent = data.mobile ?? '（未登记）';
      document.getElementById('deptNames').textContent = data.deptNames;
      msg.hidden = true;
      document.getElementById('info').hidden = false;
    }

    start().catch(err => showError('出错了：' + err.message));
  </script>
</body>
</html>
```

和第 7 章相比只加了两处（`🟨` 标出）：`<style>` 里两行页脚样式，`<body>` 末尾一个 `<footer>`。

页面效果（测试工具验证时截的图；电脑浏览器打开时会先跳到企业微信，看不到这个页面）：

![页面底部显示备案号](images/ch10-01-底部备案号.png)

先不发布，做完步骤 9 一起发布。

### 步骤 9：http 自动跳到 https

现在 `http://hr.abc.com/` 和 `https://hr.abc.com/` 都能打开。有人手工输入 `hr.abc.com` 时浏览器先用 http，传输不加密。让 IIS 把 http 请求一律 301 跳到 https：

| 做法 | 结果 | 本书选择 |
|---|---|---|
| 在服务器的 IIS 管理器里给网站加跳转规则 | 规则写进服务器上的 `web.config`，下次发布覆盖 `web.config` 时就丢了（第 9 章 9.6 节） | 不选 |
| 在项目里加一个 `web.config`，规则写在里面 | 每次发布都带着规则；`dotnet publish` 会在这个文件里补上 `aspNetCore` 那几行（实测） | **选这个** |

1. **在服务器上**安装 IIS 的 URL Rewrite 模块（跳转规则靠它执行）。从微软官方页面 <https://www.iis.net/downloads/microsoft/url-rewrite> 下载，或者直接下载 x64 安装包：

   ```text
   https://download.microsoft.com/download/1/2/8/128E2E22-C1B9-44A4-BE2A-5859ED1D4592/rewrite_amd64_en-US.msi
   ```

   双击安装，一路默认。**看到什么算做对**：重新打开 IIS 管理器，点网站 `WeComLogin`，中间的功能图标里多了「URL 重写」（⚠ 未实机验证）。
2. **在开发电脑上**，VS 里右键项目 `WeComLogin` →「添加 → 新建项」，选「XML 文件」，名称 `web.config`，内容整个替换成下面的（仓库 `code/ch10/WeComLogin/web.config`）：

```xml
<?xml version="1.0" encoding="utf-8"?>
<!-- D:\wecom-login\WeComLogin\web.config（第 10 章步骤 9）-->
<!-- 发布时 dotnet publish 会在这个文件里补上 aspNetCore 那几行，下面的跳转规则原样保留 -->
<!-- 需要服务器上装了 IIS 的 URL Rewrite 模块；没装的话整个网站报 500.19 -->
<configuration>
  <system.webServer>
    <rewrite>
      <rules>
        <!-- 证书续期时 Let's Encrypt 用 http 访问这个路径，不能跳走 -->
        <rule name="LetsEncrypt" stopProcessing="true">
          <match url="^\.well-known/acme-challenge/.*$" />
          <action type="None" />
        </rule>
        <!-- 其余的 http 请求一律 301 跳到 https，网址的其余部分不变 -->
        <rule name="HttpToHttps" stopProcessing="true">
          <match url="(.*)" />
          <conditions>
            <add input="{HTTPS}" pattern="^OFF$" />
          </conditions>
          <action type="Redirect" url="https://{HTTP_HOST}/{R:1}" redirectType="Permanent" />
        </rule>
      </rules>
    </rewrite>
  </system.webServer>
</configuration>
```

| 写法 | 含义 |
|---|---|
| `{HTTPS}` 是 `OFF` | 只处理 http 请求，https 请求不动 |
| `https://{HTTP_HOST}/{R:1}` | 跳到同一个域名的 https，`{R:1}` 是原来的路径；问号后面的参数默认也带上 |
| `redirectType="Permanent"` | 301 永久跳转，浏览器记住以后直接用 https |
| `LetsEncrypt` 规则放在前面、`action type="None"` | 证书续期的验证请求不跳转（win-acme 官方《Validation problems》里给的写法）。默认的 SelfHosting 验证本来就不经过网站，留着这条更稳妥 |

3. 重新发布（第 8 章步骤 2）。打开 `D:\wecom-login\publish\web.config`，应该是你写的规则原样保留，后面多了 `<handlers>` 和 `<aspNetCore ...>` 两段（合并结果是实测的；`processPath` 在 Windows 上发布是 `.\WeComLogin.exe`，和第 8 章 8.4 节一样）：

```xml
    <handlers>
      <add name="aspNetCore" path="*" verb="*" modules="AspNetCoreModuleV2" resourceType="Unspecified" />
    </handlers>
    <aspNetCore processPath=".\WeComLogin.exe" stdoutLogEnabled="false" stdoutLogFile=".\logs\stdout" hostingModel="inprocess" />
```

4. 按第 9 章 9.6 节更新服务器上的网站：先备份 → 放 `app_offline.htm` → 复制整个发布包覆盖 → 删 `app_offline.htm`。

**看到什么算做对**：**在你的电脑上**用 PowerShell 执行（`curl.exe` 是 Windows 10 起自带的命令行工具，`-I` 表示只看响应头）：

```powershell
# 你的电脑，PowerShell
curl.exe -I http://hr.abc.com/api/auth-url
```

返回的前几行（⚠ 未实机验证）：

```text
HTTP/1.1 301 Moved Permanently
Location: https://hr.abc.com/api/auth-url
```

再打开 `https://hr.abc.com/`，还是"请在企业微信客户端打开链接"。页面底部的备案号要在手机上打开后才能看到（第 11 章）。

---

## 三、验证

| 检查 | 在哪里做 | 看到什么算对 |
|---|---|---|
| 域名解析 | 你的电脑：`Resolve-DnsName hr.abc.com` | IP 是公司公网 IP |
| 443 端口通 | 你的电脑：`Test-NetConnection hr.abc.com -Port 443` | `TcpTestSucceeded : True` |
| HTTPS | 外网设备的浏览器 | 地址栏有锁图标，没有证书警告 |
| 授权链接用的是新地址 | 浏览器打开 `https://hr.abc.com/api/auth-url` | 返回的链接里 `redirect_uri=https%3A%2F%2Fhr.abc.com%2F` |
| http 跳 https | 你的电脑：`curl.exe -I http://hr.abc.com/` | `301 Moved Permanently`，`Location` 是 `https://hr.abc.com/` |
| 公司 Wi-Fi 下能打开 | 连公司 Wi-Fi 的手机浏览器打开 `https://hr.abc.com/` | 和外网一样（步骤 4 的 NAT 回流或内网 DNS） |
| 续期任务在 | 服务器「任务计划程序」 | 有 `win-acme` 开头的任务 |
| 备案号 | 第 11 章在手机上打开后 | 页面底部显示备案号（步骤 8） |

---

## 四、常见问题

| 现象 | 在哪里看到 | 原因 | 怎么处理 |
|---|---|---|---|
| 外网打不开，内网用域名能打开 | 外网设备 | 端口映射没做，或运营商封了 80/443 | 找网络管理员；问运营商 |
| 打开后被运营商拦截，提示网站未备案 | 外网设备 | 备案还没通过，或者备案的接入商不是现在的网络 | 等备案通过；备案信息要和实际接入一致 |
| win-acme 验证失败 | `wacs.exe` 窗口 | Let's Encrypt 从外网访问不到 `http://hr.abc.com/.well-known/...`：80 端口没开或没映射、DNS 没生效、域名还没备案被拦截 | 先确认外网能打开 `http://hr.abc.com/`；按 win-acme 官方建议加 `--test --verbose` 参数运行，看详细过程 |
| win-acme 验证时 `.well-known/acme-challenge/...` 返回 404 | `wacs.exe` 窗口 | 选了 FileSystem 验证方式：文件放进了网站文件夹，但 ASP.NET Core 网站只发 `wwwroot` 里的文件 | 用默认的 SelfHosting 验证（主菜单选 `N`） |
| 两个月后证书过期，浏览器报证书错误 | 浏览器 | 自动续期失败：80 端口后来被关了，或 win-acme 文件夹被删了 | 恢复 80 端口映射；运行 `wacs.exe` → `A` 看续期记录，手动续期一次 |
| 加了 `web.config` 发布后，整个网站 500.19 | 浏览器 | 服务器上没装 URL Rewrite 模块，IIS 不认识 `<rewrite>` | 按步骤 9 安装 URL Rewrite |
| 手机流量能打开，连公司 Wi-Fi 打不开 | 手机 | 路由器不支持 NAT 回流 | 步骤 4：打开 NAT 回流，或者内网 DNS 单独解析 |
| 情况 B：别的网站打不开了 | 浏览器 | 绑定时改了别的网站的绑定，或给 `WeComLogin` 加了主机名为空的 80 绑定 | `WeComLogin` 的 80 绑定必须带主机名 `hr.abc.com`；别的网站的绑定不要动 |
| 浏览器提示证书不受信任或域名不匹配 | 浏览器 | IIS 443 绑定用的不是 `hr.abc.com` 的证书 | IIS 管理器 → 绑定 → https → 选 win-acme 申请的证书 |
| 用 IP 打不开网站了 | 浏览器 | 绑定了主机名后，IIS 只认域名 | 正常现象，用域名访问 |
| `/api/auth-url` 里还是旧的 `redirect_uri` | 浏览器 | 改了配置文件没回收应用程序池 | 回收应用程序池 |
| 企业微信后台提示域名主体不一致 | 企业微信管理后台（第 11 章） | 域名或备案不是公司名义 | 用公司名义的域名和备案 |

## 🎯 练习

**练习 1：写出检查清单**

把本章"三、验证"那张表变成你自己的检查清单：写出至少 5 条要执行的命令或要打开的网址，以及每一条看到什么算通过。

验收标准：至少包含 `Resolve-DnsName`、`Test-NetConnection`、`https://hr.abc.com/api/auth-url` 三项。

卡住了看文末参考答案。

## 📌 一句话总结

公司名义的域名先备案，通外网、绑域名，win-acme 自动续期，http 跳 https。

## 下一章

在企业微信管理后台配好可信域名、企业可信 IP、应用主页和可见范围，然后在手机企业微信里打开应用，看到自己的信息。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

**练习 1**

| 检查 | 命令或网址 | 通过的标准 |
|---|---|---|
| 解析 | `Resolve-DnsName hr.abc.com` | `IPAddress` 是公司公网 IP |
| 443 端口 | `Test-NetConnection hr.abc.com -Port 443` | `TcpTestSucceeded : True` |
| 80 端口（续期证书要用） | `Test-NetConnection hr.abc.com -Port 80` | `TcpTestSucceeded : True` |
| HTTPS | 外网设备打开 `https://hr.abc.com/` | 锁图标；页面显示"请在企业微信客户端打开链接" |
| 配置 | 打开 `https://hr.abc.com/api/auth-url` | 链接里 `appid` 是你的 CorpID，`redirect_uri=https%3A%2F%2Fhr.abc.com%2F` |
| http 跳 https | `curl.exe -I http://hr.abc.com/` | `301 Moved Permanently`，`Location: https://hr.abc.com/` |

> ⚠ 命令的输出格式未在 Windows 上实测。
