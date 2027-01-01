# 第 65 章 DNS 解析：hosts、getent、dig 和 resolvectl

> 所属部分：第十部分 网络　·　预计用时：80 分钟（阅读 50 分钟 + 动手 30 分钟）

## 这一章学什么

应用输入的是 `example.com`，网络最终使用的是 IP。Linux 的“名称解析”不等于“直接问 DNS”：系统名称服务切换（NSS）可先查 `/etc/hosts`，再调用 DNS。`getent` 走应用常用的系统解析路径；`dig` 和 `nslookup` 直接做 DNS 查询；`resolvectl` 查看或查询 systemd-resolved 管理的每链路 DNS。

这一章讲：

- `/etc/nsswitch.conf` 怎样决定 hosts 数据库的查询顺序。
- `/etc/hosts`、`/etc/resolv.conf` 和 DNS 服务器各自作用。
- `getent hosts/ahosts` 与 `dig` 为什么可能给出不同结果。
- 怎样读 A、AAAA、CNAME、TTL、状态码和权威/递归字段。
- WSL 自动生成配置和 systemd-resolved 的边界。

## 开始之前

- 已完成第 62–64 章，能区分 DNS 失败和 IP 路径失败。
- 本章只查询公开域名和本机配置。修改 `/etc/hosts` 的练习先备份，只添加专用测试名称并在结束时恢复。
- 实测安装 `dnsutils`，实际工具来自 `bind9-dnsutils 1:9.20.24-1ubuntu0.5` 与 `bind9-host 1:9.20.24-1ubuntu0.5`。这是教程根文件系统，未改宿主。
- 写作容器没有 systemd system bus，`resolvectl status` 实测失败；真实 WSL systemd 环境中的状态输出 ⚠ 未实机验证。

---

## 65.1 “解析域名”有两条相关但不同的路径

![应用系统解析会经过NSS，dig则直接查询DNS](images/ch65-01-两条解析路径.png)

*图 65-1　`getent` 更接近普通应用，`dig` 更适合检查 DNS 协议*

普通应用通常调用 C 库的 `getaddrinfo()`：

```text
应用 → NSS hosts 顺序 → files(/etc/hosts) → dns → 地址结果
```

`dig` 不读取 `/etc/hosts` 来回答名称，而是依据 resolver 配置向 DNS 服务器发查询。因此：

- `/etc/hosts` 有记录时，`getent` 可以成功，`dig` 仍可能 NXDOMAIN。
- DNS 正常时，`dig` 成功；若 NSS 配置不包含 dns，应用仍可能解析失败。
- 应用还可能有自己的 DNS、缓存或代理策略，例如浏览器 DoH。

## 65.2 /etc/nsswitch.conf 决定系统查询顺序

实测：

```bash
zhang@ZHANG-PC:~$ grep '^hosts:' /etc/nsswitch.conf
hosts:          files dns
```

从左到右：

1. `files`：查 `/etc/hosts`。
2. `dns`：再按 resolver 配置查询 DNS。

不同 Ubuntu 安装可能看到 `resolve`、`mdns4_minimal [NOTFOUND=return]`、`mymachines` 等。方括号动作会改变是否继续，不能把所有系统都简化成固定的“hosts → DNS”。本环境的实际行确实是 `files dns`。

查看时不要只 grep 单词：

```bash
getent hosts localhost
grep '^hosts:' /etc/nsswitch.conf
```

`getent` 按 NSS 查询数据库，是判断“普通 Linux 应用会得到什么”的首选。

## 65.3 /etc/hosts：本机静态名称表

常见格式：

```text
127.0.0.1 localhost
192.0.2.10 app-lab.example app-lab
```

一行先写地址，后面写规范名称和别名，用空白分隔。它只影响读取这台机器 NSS 的应用，不会自动发布给其他电脑。

安全练习：

```bash
sudo cp -a /etc/hosts /etc/hosts.ch65.bak
printf '192.0.2.10 ch65-lab.invalid\n' | sudo tee -a /etc/hosts
getent hosts ch65-lab.invalid
dig ch65-lab.invalid A +short
sudo cp -a /etc/hosts.ch65.bak /etc/hosts
sudo rm /etc/hosts.ch65.bak
```

预期 `getent` 返回 `192.0.2.10`；`.invalid` 按标准保留为无效顶级域，`dig` 不应从公开 DNS 得到这个 hosts 记录。

`192.0.2.0/24` 是文档示例网段，不用于公网真实主机。

### WSL 自动生成边界

WSL 默认可生成 `/etc/hosts` 和 `/etc/resolv.conf`。`/etc/wsl.conf` 中的 `[network] generateHosts`、`generateResolvConf` 可控制生成，但关闭自动生成意味着你承担 DNS、主机名变化和 VPN 切换后的维护。

⚠ Windows/WSL 生成行为未实机验证。修改前先完成第 6 章的备份流程，不要为一次 DNS 故障永久关闭自动生成。

## 65.4 resolv.conf：告诉传统 resolver 去哪里问

第 63 章实测：

```text
search ec2.internal
nameserver 127.0.0.11
options ndots:0
```

`nameserver` 是查询入口；`search` 会参与短名称补全；`options` 调整解析器行为。

先看文件身份：

```bash
readlink -f /etc/resolv.conf
cat /etc/resolv.conf
```

常见情况：

| 情况 | nameserver 可能是 | 谁管理 |
|---|---|---|
| WSL 自动生成 | Windows/WSL 提供的地址 | WSL |
| systemd-resolved stub | `127.0.0.53` | systemd-resolved |
| Docker 容器 | `127.0.0.11` | Docker 内置 DNS |
| 静态服务器 | 上游 DNS 地址 | 管理员/网络工具 |

不要直接把它替换成 `8.8.8.8`：公司内网名称、VPN split DNS、本地搜索域和 IPv6 都可能因此失效。

## 65.5 getent：看应用层系统解析结果

常用：

```bash
getent hosts example.com
getent ahostsv4 example.com
getent ahostsv6 example.com
getent ahosts example.com
```

实测 IPv4：

```text
104.20.23.154   STREAM example.com
104.20.23.154   DGRAM
104.20.23.154   RAW
```

`ahosts` 按 socket 类型列出 STREAM（TCP）、DGRAM（UDP）、RAW；多行不表示三个不同 DNS 记录。地址顺序和结果会因缓存、负载均衡、IPv4/IPv6策略而变化。

检查退出码：

```bash
if getent ahosts example.com >/dev/null; then
  echo '系统解析成功'
else
  echo '系统解析失败'
fi
```

## 65.6 dig：直接观察 DNS 回答

简洁查询：

```bash
dig example.com A +noall +answer
dig example.com AAAA +noall +answer
dig example.com MX +noall +answer
```

实测 A 记录（地址和 TTL 会变化）：

```text
example.com.  23  IN  A  172.66.147.243
example.com.  23  IN  A  104.20.23.154
```

五列：名称、TTL、类别 `IN`、类型 `A`、数据。TTL 23 表示这份缓存答案还可缓存约 23 秒，不是延迟。

![DNS回答中名称、TTL、类别、类型和数据的含义](images/ch65-02-读DNS记录.png)

*图 65-2　A 保存 IPv4，AAAA 保存 IPv6，CNAME 保存别名*

完整输出要看：

```bash
dig example.com A
```

关键字段：

- `status: NOERROR`：DNS 查询成功；不保证一定有该类型答案。
- `NXDOMAIN`：名称不存在。
- `SERVFAIL`：服务器未能完成查询，可能是 DNSSEC、上游或配置故障。
- `ANSWER: N`：回答区记录数。
- `SERVER:`：实际询问的 DNS 入口。
- `Query time:`：这次 DNS 事务耗时。

指定服务器用于对照：

```bash
dig @1.1.1.1 example.com A
```

这会绕过系统默认 DNS，只适合诊断。公司网络可能禁止外部 DNS；成功也不证明普通应用路径正常。

### +trace 的边界

`dig +trace` 从根服务器开始迭代，包数更多，还可能被企业网络拦截。本教程日常排障不把它作为第一步；只有在自己管理域名委派时低频使用。

## 65.7 nslookup：快速交互查询

实测：

```text
Server:         127.0.0.11
Address:        127.0.0.11#53

Non-authoritative answer:
Name:   example.com
Address: 104.20.23.154
Name:   example.com
Address: 172.66.147.243
Name:   example.com
Address: 2606:4700:10::ac42:93f3
```

它同时显示使用的服务器和答案，适合快速检查：

```bash
nslookup example.com
nslookup -type=MX example.com
nslookup example.com 1.1.1.1
```

`nslookup` 与 `dig` 一样主要检查 DNS，不代表 `/etc/hosts` 和完整 NSS 路径。脚本更适合 `dig` 的可控输出或 `getent` 的系统解析语义。

## 65.8 resolvectl：查看 systemd-resolved 的每链路 DNS

在启用 systemd-resolved 的系统：

```bash
resolvectl status
resolvectl query example.com
resolvectl dns
resolvectl domain
resolvectl statistics
```

它能显示每个 link 的 DNS 服务器、搜索域、默认路由和 DNSSEC/LLMNR/mDNS 状态，适合 VPN split DNS。

本写作容器实测：

```text
zhang@ZHANG-PC:~$ resolvectl status
sd_bus_open_system: No such file or directory
```

退出码 1。原因是容器没有 systemd system bus，不是“example.com 的 DNS 坏了”。真实 Ubuntu 26.04 WSL 在启用 systemd 后应以实际输出为准，⚠ 未实机验证。

![根据系统解析、DNS协议和resolved管理层选择工具](images/ch65-03-工具选择.png)

*图 65-3　先明确要验证哪条路径，再选工具*

## 65.9 DNS 故障的固定排查顺序

1. 保存应用原始错误和时间。
2. `getent ahosts 名称` 看普通系统解析。
3. `grep '^hosts:' /etc/nsswitch.conf` 看 NSS 顺序。
4. 检查 `/etc/hosts` 是否有覆盖。
5. 识别 `/etc/resolv.conf` 是普通文件还是符号链接、由谁管理。
6. `dig 名称 A` 看默认 DNS 的状态、SERVER 与答案。
7. systemd-resolved 环境用 `resolvectl status/query` 看每链路选择。
8. 必要时对照一个获准的指定 DNS；不要把对照结果当永久配置。
9. 清除/等待相关缓存后复测应用。

![DNS排查从系统解析到配置入口再到DNS协议](images/ch65-04-DNS排查.png)

*图 65-4　改配置之前先定位失败发生在哪一层*

## 65.10 常见记录类型

| 类型 | 保存什么 | 例子用途 |
|---|---|---|
| A | IPv4 地址 | 网站 IPv4 |
| AAAA | IPv6 地址 | 网站 IPv6 |
| CNAME | 另一个规范名称 | 别名/CDN |
| MX | 邮件服务器及优先级 | 收信路由 |
| TXT | 文本 | SPF、域名验证 |
| NS | 权威 DNS 服务器 | 域委派 |
| PTR | 地址反向查名称 | 日志、邮件校验 |
| SOA | 区域权威与计时参数 | DNS 区管理 |

一个名称可以同时有 A 和 AAAA。AAAA 存在不表示本机一定有可用 IPv6 路由。

---

## ⚠ 常见问题

### 问题 1：getent 成功，dig 却 NXDOMAIN

**现象**：系统应用能解析名称，dig 报名称不存在。

**原因**：名称可能来自 `/etc/hosts` 或其他 NSS 模块，dig 只问 DNS。

**处理步骤**：看 nsswitch hosts 行；搜索 `/etc/hosts`；用 `getent` 复核；明确名称真正来源。

**怎样算处理好**：能解释两条路径的不同，应用得到预期地址。

**怎样预防**：测试应用解析优先用 getent，测试 DNS 协议再用 dig。

### 问题 2：resolv.conf 是 127.0.0.53，误认为无效

**现象**：把 stub 地址改成公网 DNS 后，VPN 内网名称失效。

**原因**：127.0.0.53 是本机 systemd-resolved 入口，上游按链路选择。

**处理步骤**：恢复符号链接/原配置；确认 resolved 服务；用 resolvectl status 看上游与域路由；复测公网和内网名。

**怎样算处理好**：stub 可查询，公网与应有的内部域都解析正常。

**怎样预防**：先识别管理者，不直接编辑自动生成文件。

### 问题 3：dig 显示 NOERROR 但 ANSWER 为 0

**现象**：状态成功，却没有请求类型记录。

**原因**：名称存在但可能没有该类型，回答可能通过权威区信息说明。

**处理步骤**：确认查询类型；查询 A/AAAA/CNAME 等需要类型；查看 AUTHORITY；不要把 NOERROR 等同于“有地址”。

**怎样算处理好**：请求正确类型并得到预期记录，或确认该类型本来不存在。

**怎样预防**：记录 status、ANSWER 数量和类型，不只 grep NOERROR。

### 问题 4：短名称在一台机器能解析，另一台不能

**现象**：`db01` 在公司网络成功，完整域名或外部网络行为不同。

**原因**：search 域、`ndots`、VPN split DNS 或 hosts 内容不同。

**处理步骤**：比较 resolv.conf/resolvectl domain；测试完整限定域名；记录 VPN 状态；用 dig 分别查短名和完整名。

**怎样算处理好**：明确补全后的名称及负责它的 DNS 链路。

**怎样预防**：服务配置优先使用完整域名，谨慎依赖搜索域。

### 问题 5：手改 WSL resolv.conf 后重启又恢复

**现象**：修改只在当前会话有效。

**原因**：WSL 默认自动生成该文件，以适应 Windows 网络和 VPN。

**处理步骤**：先恢复默认并确认 Windows DNS；仅在理解维护责任后配置 wsl.conf；`wsl --shutdown` 后验证；准备回滚。

**怎样算处理好**：重启后解析稳定，Windows/VPN 变化场景也通过测试。

**怎样预防**：不把自动生成文件当普通静态配置；保留原设置和测试清单。

---

## 🎯 动手练习

### 练习 1：证明 hosts 与 DNS 是两条来源

备份 hosts，添加 `192.0.2.10 ch65-lab.invalid`，分别用 getent 与 dig 查询，结束后原样恢复。

**验收标准**：getent 返回示例地址；dig 不把 hosts 行当 DNS 答案；`diff` 证明恢复后的 hosts 与备份一致；不使用真实域名做覆盖。

### 练习 2：完成一份 DNS 诊断记录

对 `example.com` 运行 getent、dig A/AAAA、nslookup；若 resolved 可用再运行 resolvectl query/status。

**验收标准**：记录 NSS hosts 行、DNS SERVER、status、TTL 与地址；解释不同地址顺序不是必然故障；resolvectl 不可用时保留原始错误，不伪造输出。

卡住了看文末参考答案。

## 📌 一句话总结

getent 检查应用常用的 NSS 解析路径，dig/nslookup 检查 DNS 协议，resolvectl 检查 systemd-resolved 的每链路策略；先分清来源，再改配置。

## 参考资料

- [nsswitch.conf(5)](https://man7.org/linux/man-pages/man5/nsswitch.conf.5.html)
- [hosts(5)](https://man7.org/linux/man-pages/man5/hosts.5.html)
- [resolv.conf(5)](https://man7.org/linux/man-pages/man5/resolv.conf.5.html)
- [dig(1)](https://manpages.ubuntu.com/manpages/resolute/en/man1/dig.1.html)
- [systemd-resolved.service(8)](https://www.freedesktop.org/software/systemd/man/latest/systemd-resolved.service.html)
- [Microsoft Learn: Advanced settings configuration in WSL](https://learn.microsoft.com/windows/wsl/wsl-config)

## 下一章

第 66 章学习 TCP/UDP、IP 加端口的套接字、`ss` 查看监听、`nc` 测端口，以及 `curl -v` 观察一次 HTTP(S) 请求。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->



































## 参考答案

### 练习 1

```bash
sudo cp -a /etc/hosts /etc/hosts.ch65.bak
printf '192.0.2.10 ch65-lab.invalid\n' | sudo tee -a /etc/hosts
getent hosts ch65-lab.invalid
dig ch65-lab.invalid A +noall +answer
sudo cp -a /etc/hosts.ch65.bak /etc/hosts
sudo diff -u /etc/hosts.ch65.bak /etc/hosts
sudo rm /etc/hosts.ch65.bak
```

注意最后的 diff 应无输出；如果中途失败，也要从备份恢复。

### 练习 2

```bash
grep '^hosts:' /etc/nsswitch.conf
getent ahosts example.com
dig example.com A
dig example.com AAAA +noall +answer
nslookup example.com
resolvectl status
resolvectl query example.com
```

最后两条若报 system bus 或服务不存在，记录退出码和错误，前面的 getent/dig 结果仍有效。
