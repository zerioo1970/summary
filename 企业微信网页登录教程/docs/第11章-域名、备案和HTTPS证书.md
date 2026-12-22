# 第 11 章 域名、备案和 HTTPS 证书

## 这一章做什么

第 10 章网站已经在服务器上运行，但只能用 `http://192.168.1.20/` 在公司内网访问。企业微信要求：网页授权跳回的地址必须在**可信域名**下，而这个域名的 **ICP 备案主体要和企业微信认证的企业一致**。这一章把网站变成 `https://hr.abc.com/`：

| 要办的事 | 结果 | 花多少时间 |
|---|---|---|
| 用公司名义注册域名 | 有了 `abc.com`（示例） | 当天 |
| ICP 备案 | 拿到备案号，例如"京ICP备2027000000号-1" | 通常 1–3 周，主要是等管局审核 |
| DNS 解析、端口映射 | 在外网输入 `hr.abc.com` 能找到你的服务器 | 当天 |
| 申请免费 HTTPS 证书，IIS 绑定 443 | 地址栏显示锁图标 | 半小时 |

**备案最费时间，建议现在就开始办**，其余几章可以同时进行。

本章是办手续加配置服务器，没有新代码。本章引入 3 个新概念：

| 概念 | 一句话 |
|---|---|
| ICP 备案 | 在中国大陆的服务器上用域名开网站，要先向工信部登记，拿到备案号 |
| DNS 解析和端口映射 | 让 `hr.abc.com` 指到公司的公网 IP，再由公司的路由器或防火墙转给内网的服务器 |
| HTTPS 证书 | 证明"这个网站确实是 hr.abc.com"，并且让传输加密；用 win-acme 免费申请、自动续期 |

## 开始之前

- 第 10 章：`http://192.168.1.20/` 能打开网站。
- 准备好公司的营业执照、法定代表人和网站负责人的身份证件（备案要用）。
- 知道公司的网络情况：有没有**固定公网 IP**，外网访问能不能到达服务器的 80、443 端口。这一点问公司的网络管理员或宽带运营商。

> ⚠ 本章的注册、备案、DNS、证书申请都无法在沙箱里实测，**全部未实机验证**。备案的材料和流程以你选的接入商、所在省份管局的要求为准；下面写的是一般流程。本章引用的几项事实已核对：win-acme 最新版本（v2.4.1，2026-11-10 发布，来自它的 GitHub 发布页）、Let's Encrypt 证书有效期的调整时间（来自 Let's Encrypt 官方公告）、电脑浏览器打开授权链接显示的页面（第 10 章实测）。

本章用到的示例值：

| 项目 | 示例值 |
|---|---|
| 公司域名 | `abc.com` |
| 网站地址 | `hr.abc.com` |
| 公司公网 IP | `203.0.113.8`（示例，这是专门用于文档的地址段） |
| 服务器内网 IP | `192.168.1.20` |

---

## 一、原理

### 11.1 员工的手机是怎样找到你的服务器的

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
| HTTPS 证书 | 浏览器提示不安全；传输不加密，code 可能被人截获（第 1 章 1.6.1 节） |

### 11.2 为什么企业微信要求备案主体和企业一致

企业微信把 code 送到可信域名的网站上，有了 code 就能换出员工身份。如果允许随便填别人的域名，code 就可能被送到不相干的网站去。所以现在新建的自建应用，可信域名的 ICP 备案主体必须和企业微信认证的企业相同或有关联关系。主体不一致时，企业微信后台会拒绝（开发者社区里有人遇到的提示是"该域名主体为第三方服务商，请使用企业主体域名"）。

这也是本书第 1–9 章用模拟企业微信的原因：域名和备案办下来之前，代码已经全部写完、测完。

### 11.3 HTTPS 证书怎么来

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

拿到备案号以后，网站页面底部要显示它，并链接到工信部备案管理系统 `https://beian.miit.gov.cn/`（练习 1）。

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

为什么 80 也要开：步骤 6 申请证书时，Let's Encrypt 要从外网访问 `http://hr.abc.com/.well-known/acme-challenge/...` 来确认这个域名归你管。如果 80 端口实在开不了，win-acme 也支持改用 DNS 记录验证（它有阿里云等 DNS 的插件），步骤更复杂，本书不展开。

服务器上的防火墙也要放行 443（第 10 章步骤 6 只放了 80）：

```powershell
# 服务器上，管理员 PowerShell
New-NetFirewallRule -DisplayName "WeComLogin HTTPS 443" -Direction Inbound -Protocol TCP -LocalPort 443 -Action Allow
```

### 步骤 5：IIS 网站绑定主机名

**在服务器上**打开 IIS 管理器 → 网站 `WeComLogin` → 右侧「绑定」→ 选中 http 80 那一条 →「编辑」→ 主机名填 `hr.abc.com` → 确定。

**在一台外网的设备上**（例如关掉 Wi-Fi 的手机）打开 `http://hr.abc.com/`，看到第 10 章 10.8 节那张"请在企业微信客户端打开链接"的页面，说明域名、解析、端口映射都通了。

> 绑定主机名以后，用 `http://192.168.1.20/` 就打不开这个网站了，因为 IIS 按主机名找网站。内网测试也要用域名。

### 步骤 6：用 win-acme 申请证书

1. **在服务器上**从 win-acme 的 GitHub 发布页 <https://github.com/win-acme/win-acme/releases> 下载最新版。写这一章时是 v2.4.1，文件名 `win-acme.v2.4.1.2444.x64.pluggable.zip`。
2. 解压到 `C:\win-acme`。
3. 以管理员身份运行 `C:\win-acme\wacs.exe`。
4. 按菜单提示操作：选创建新证书（默认设置）→ 选 IIS 里的网站 `WeComLogin` 和主机名 `hr.abc.com` → 填一个接收到期提醒的邮箱 → 同意服务条款。
5. win-acme 会自动完成验证、申请证书、在 IIS 里加上 https 443 的绑定，并在"任务计划程序"里建一个每天运行的续期任务。

**看到什么算做对**：外网设备打开 `https://hr.abc.com/`，地址栏有锁图标，页面同样是"请在企业微信客户端打开链接"。

### 步骤 7：更新生产配置

**在服务器上**编辑 `D:\sites\WeComLogin\appsettings.Production.json`，把 `RedirectUri` 改成：

```json
"RedirectUri": "https://hr.abc.com/"
```

改完后在 IIS 管理器里回收应用程序池 `WeComLogin`（右键 →「回收」），让程序重新读配置。

> 第 8 章的程序在启动时读一次配置，所以改了配置文件要回收应用程序池。

---

## 三、验证

| 检查 | 在哪里做 | 看到什么算对 |
|---|---|---|
| 域名解析 | 你的电脑：`Resolve-DnsName hr.abc.com` | IP 是公司公网 IP |
| 443 端口通 | 你的电脑：`Test-NetConnection hr.abc.com -Port 443` | `TcpTestSucceeded : True` |
| HTTPS | 外网设备的浏览器 | 地址栏有锁图标，没有证书警告 |
| 授权链接用的是新地址 | 浏览器打开 `https://hr.abc.com/api/auth-url` | 返回的链接里 `redirect_uri=https%3A%2F%2Fhr.abc.com%2F` |
| 备案号 | 浏览器打开 `https://hr.abc.com/` | 页面底部显示备案号（练习 1） |

---

## 四、常见问题

| 现象 | 在哪里看到 | 原因 | 怎么处理 |
|---|---|---|---|
| 外网打不开，内网用域名能打开 | 外网设备 | 端口映射没做，或运营商封了 80/443 | 找网络管理员；问运营商 |
| 打开后被运营商拦截，提示网站未备案 | 外网设备 | 备案还没通过，或者备案的接入商不是现在的网络 | 等备案通过；备案信息要和实际接入一致 |
| win-acme 验证失败 | `wacs.exe` 窗口 | Let's Encrypt 从外网访问不到 `http://hr.abc.com/.well-known/...`：80 端口没开、DNS 没生效 | 先确认外网能打开 `http://hr.abc.com/` |
| 浏览器提示证书不受信任或域名不匹配 | 浏览器 | IIS 443 绑定用的不是 `hr.abc.com` 的证书 | IIS 管理器 → 绑定 → https → 选 win-acme 申请的证书 |
| 用 IP 打不开网站了 | 浏览器 | 绑定了主机名后，IIS 只认域名 | 正常现象，用域名访问 |
| `/api/auth-url` 里还是旧的 `redirect_uri` | 浏览器 | 改了配置文件没回收应用程序池 | 回收应用程序池 |
| 企业微信后台提示域名主体不一致 | 企业微信管理后台（第 12 章） | 域名或备案不是公司名义 | 用公司名义的域名和备案 |

## 🎯 练习

**练习 1：页面底部显示备案号**

在 `index.html` 底部加上备案号（先用"京ICP备2027000000号-1"代替），点击后打开 `https://beian.miit.gov.cn/`。

验收标准：用模拟企业微信点张三后，页面底部显示备案号，链接地址是 `https://beian.miit.gov.cn/`；员工信息照常显示。

**练习 2：写出检查清单**

把本章"三、验证"那张表变成你自己的检查清单：写出 5 条要执行的命令或要打开的网址，以及每一条看到什么算通过。

验收标准：至少包含 `Resolve-DnsName`、`Test-NetConnection`、`https://hr.abc.com/api/auth-url` 三项。

卡住了看文末参考答案。

## 📌 一句话总结

公司名义的域名先备案，解析加端口映射通外网，win-acme 自动续期证书。

## 下一章

在企业微信管理后台配好可信域名、企业可信 IP、应用主页和可见范围，然后在手机企业微信里打开应用，看到自己的信息。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

**练习 1**

思路：在 `<body>` 末尾加一个 `<footer>`，里面是指向备案系统的链接；样式写在 `<style>` 里。其余代码和第 8 章一样。

完整文件（仓库 `code/ch11/answers/wwwroot/index.html`）：

```html
<!-- D:\wecom-login\WeComLogin\wwwroot\index.html（第 11 章练习 1 参考答案） -->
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

  <!-- 🟨 练习 1：页面底部显示备案号，链接到工信部备案管理系统 -->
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

实测（用模拟企业微信点张三）：页面最后一行显示"京ICP备2027000000号-1"，链接地址是 `https://beian.miit.gov.cn/`，上面的员工信息正常显示。

![页面底部显示备案号](images/ch11-01-底部备案号.png)

上线前把备案号换成你拿到的真实备案号，复制到服务器的 `D:\sites\WeComLogin\wwwroot\index.html`。只改了静态文件，不用回收应用程序池。

**练习 2**

| 检查 | 命令或网址 | 通过的标准 |
|---|---|---|
| 解析 | `Resolve-DnsName hr.abc.com` | `IPAddress` 是公司公网 IP |
| 443 端口 | `Test-NetConnection hr.abc.com -Port 443` | `TcpTestSucceeded : True` |
| 80 端口（续期证书要用） | `Test-NetConnection hr.abc.com -Port 80` | `TcpTestSucceeded : True` |
| HTTPS | 外网设备打开 `https://hr.abc.com/` | 锁图标；页面显示"请在企业微信客户端打开链接" |
| 配置 | 打开 `https://hr.abc.com/api/auth-url` | 链接里 `appid` 是你的 CorpID，`redirect_uri=https%3A%2F%2Fhr.abc.com%2F` |

> ⚠ 命令的输出格式未在 Windows 上实测。
