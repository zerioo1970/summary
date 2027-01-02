# 第 72 章 ufw 防火墙：默认策略、端口规则和安全删除

> 所属部分：第十部分 网络　·　预计用时：95 分钟（阅读 60 分钟 + 动手 35 分钟）

## 这一章学什么

ufw 是 Ubuntu 对 nftables/iptables 规则的简化管理工具。本章只在专用 rootfs 中用 `--dry-run` 生成规则，不写宿主防火墙。你会先保住管理通道，再设置默认策略，添加、查看和删除明确规则。

- 理解入站、出站、默认策略和有状态放行。
- 按端口、协议和来源放行或拒绝。
- 用 numbered、verbose 和规则文件核对结果。
- 安全启用、删除与回滚，避免远程锁死。

## 开始之前

- 已完成第 66、69、71 章，理解监听端口、连接跟踪和 SSH。
- 实测 `ufw 0.36.2`、`iptables 1.8.11 (nf_tables)`，来自 Ubuntu 26.04.1 rootfs。
- 所有规则命令均在专用 rootfs 使用 `ufw --dry-run`，只打印将生成的规则；没有执行 `ufw enable`，没有修改宿主网络或防火墙。
- 真实服务器启用、云安全组、WSL/Windows 防火墙联动均为 ⚠ 未实机验证。

---

## 72.1 ufw 在哪一层

![应用端口到内核防火墙的关系](images/ch72-01-分层.png)

*图 72-1　ufw 管理规则，真正过滤数据包的是内核*

`ufw` 写配置并调用底层防火墙工具。它不是网络服务，也不会让未监听的端口“打开”。一个远程请求能到应用，至少要同时满足：

1. 云安全组或上游 ACL 允许。
2. 主机防火墙允许。
3. 服务在正确地址和端口监听。
4. 回程路由正常。

`ufw allow 80/tcp` 只完成第 2 项。

## 72.2 入站、出站和有状态规则

常见服务器策略：

```bash
sudo ufw default deny incoming
sudo ufw default allow outgoing
```

- 入站默认拒绝：外部主动发起、又没有放行规则的连接被挡住。
- 出站默认允许：服务器可发起 DNS、软件更新等连接。
- 已建立连接的回应通常由连接跟踪允许，不必为每个临时客户端端口单独写规则。

默认策略是兜底；更具体的规则决定 SSH、HTTP 等例外。

## 72.3 启用前先保住 SSH

远程服务器不能先 `ufw enable` 再想 SSH：

```bash
sudo ufw allow 22/tcp comment 'SSH management'
sudo ufw default deny incoming
sudo ufw default allow outgoing
sudo ufw show added
sudo ufw enable
```

若 SSH 实际监听 2222，应放行 2222，不是照抄 22：

```bash
sudo ss -ltnp | grep sshd
sudo ufw allow 2222/tcp comment 'SSH management'
```

![启用前必须先建立管理通道规则](images/ch72-02-安全启用.png)

*图 72-2　远程变更保留旧会话和控制台回滚*

⚠ 上述真实启用未实机验证。先确认云控制台/带外通道，保留旧 SSH，再从另一个会话测试。

## 72.4 放行端口和协议

```bash
sudo ufw allow 80/tcp
sudo ufw allow 443/tcp
sudo ufw allow 53/udp
```

`80/tcp` 同时指定端口和协议。DNS 可能使用 UDP 和 TCP，不能假设一个 UDP 规则覆盖所有情况。

按来源限制管理端口更安全：

```bash
sudo ufw allow from 198.51.100.25 to any port 22 proto tcp
```

放行一个管理网段：

```bash
sudo ufw allow from 198.51.100.0/24 to any port 22 proto tcp
```

文档地址不能用于生产。来源地址经过 NAT 时，主机看到的地址可能不是管理员电脑地址，必须先抓包或查日志确认。

## 72.5 拒绝与丢弃

```bash
sudo ufw deny 8080/tcp
sudo ufw reject 8081/tcp
```

- `deny` 通常静默丢弃，客户端更像超时。
- `reject` 主动返回拒绝，客户端更快知道不可达。

规则顺序和具体程度都重要。已有更早的 allow 时，后加 deny 未必产生预期效果。先用 numbered 检查顺序。

## 72.6 查看状态

```bash
sudo ufw status
sudo ufw status verbose
sudo ufw status numbered
```

典型结果：

```text
Status: active
Logging: on (low)
Default: deny (incoming), allow (outgoing), disabled (routed)

[ 1] 22/tcp  ALLOW IN  198.51.100.0/24
[ 2] 80/tcp  ALLOW IN  Anywhere
```

- `status` 看规则摘要。
- `verbose` 看默认策略、日志和路由策略。
- `numbered` 为按编号删除提供当前编号。

还要用 `ss -ltnup` 看服务是否监听。防火墙状态 active 不代表应用健康。

## 72.7 删除规则

按完整规则删除：

```bash
sudo ufw delete allow 80/tcp
```

按编号删除：

```bash
sudo ufw status numbered
sudo ufw delete 2
```

![编号删除后规则会重新编号](images/ch72-03-删除规则.png)

*图 72-3　每删一次都重新查看编号，不连续照抄旧编号*

编号会变化。要删除多条时，每次删除后重新运行 `status numbered`。远程会话不要删除当前 SSH 放行规则，除非新管理路径已验证。

## 72.8 disable、reset 和 reload

```bash
sudo ufw reload
sudo ufw disable
sudo ufw reset
```

- `reload` 重新加载保存的规则。
- `disable` 停止启用 ufw，但保存规则。
- `reset` 删除用户规则并恢复默认值，破坏性更大，会询问确认。

`reset` 不是普通排障步骤。远程机器操作前必须有控制台与备份；本章不执行。

## 72.9 应用配置文件名称

```bash
sudo ufw app list
sudo ufw app info OpenSSH
sudo ufw allow OpenSSH
```

应用配置只是预定义端口集合。先用 `app info` 看它实际放行什么，确认与 `ss` 中真实监听一致。服务改到 2222 后，默认 OpenSSH profile 可能仍是 22。

## 72.10 本章隔离实测

专用 Ubuntu 26.04.1 rootfs 中提取 ufw 和 iptables 包，并只执行：

```bash
ufw --dry-run default deny incoming
ufw --dry-run allow 2222/tcp
```

实测输出包含：

```text
Default incoming policy changed to 'deny'
### tuple ### allow tcp 2222 ... in
-A ufw-user-input -p tcp --dport 2222 -j ACCEPT
```

![dry-run只生成规则文本](images/ch72-04-dryrun.png)

*图 72-4　本章测试停在生成规则，不触碰任何活动规则集*

`--dry-run` 证明命令能解析并展示将写入的底层规则，但不能证明真实网络路径可达，也不能替代启用后的端到端测试。

## 72.11 远程服务器安全流程

1. 保存 `ufw status verbose`、`ss -ltnup` 和云安全组现状。
2. 确认控制台/带外入口。
3. 按实际 SSH 端口和可信来源添加 allow。
4. 设置默认入站 deny、出站 allow。
5. 用 `show added` 和 `status numbered` 复核。
6. 启用后保留旧会话，从另一个会话测试 SSH 与业务。
7. 检查 `journalctl`、ufw 日志和应用日志。
8. 失败则从控制台 disable 或恢复规则。

---

## ⚠ 常见问题

### 问题 1：启用 ufw 后 SSH 断开

**现象**：旧连接断开或新连接超时。

**原因**：未先放行真实 SSH 端口/来源，或云安全组与主机规则不一致。

**处理步骤**：从云控制台进入；核对 sshd 监听；添加正确 allow 或临时 disable；另开会话复测。

**怎样算处理好**：获准来源能建立新 SSH，会话和业务均正常。

**怎样预防**：先规则后启用；保留旧会话与控制台；不要照抄 22。

### 问题 2：allow 了端口仍 Connection refused

**现象**：规则存在，但连接立即被拒绝。

**原因**：没有服务监听，或服务只监听另一个地址/端口。

**处理步骤**：用 `ss -ltnup` 查监听；检查服务状态和日志；核对目标 IP/端口；修复服务后再测。

**怎样算处理好**：服务监听正确地址，端到端连接成功。

**怎样预防**：把“防火墙允许”和“服务监听”分开验收。

### 问题 3：按编号删错规则

**现象**：删除后保留/移除的规则与预期不符。

**原因**：规则删除后重新编号，继续用了旧编号。

**处理步骤**：立即重新看 numbered；恢复误删规则；从控制台确认管理通道；逐条处理。

**怎样算处理好**：规则集合和连接测试都符合预期。

**怎样预防**：每删一条就重新列编号；优先按完整规则删除。

### 问题 4：WSL 中 ufw active，但 Windows 仍访问异常

**现象**：Linux 规则看似正确，Windows 浏览器仍打不开。

**原因**：WSL 网络模式、Windows/Hyper-V 防火墙、监听地址或端口转发是其他控制层。

**处理步骤**：查 Linux 监听；本机 curl；确认 WSL 地址和模式；检查 Windows 防火墙与转发；分层测试。

**怎样算处理好**：明确阻断层，Windows 到服务端口测试成功。

**怎样预防**：不要把 ufw 当成 WSL 全部网络控制面。真实 WSL 场景 ⚠ 未实机验证。

---

## 🎯 动手练习

### 练习 1：读 dry-run 规则

在专用安全环境对 `allow 2222/tcp` 运行 `ufw --dry-run`，找出协议、目标端口和动作。

**验收标准**：只 dry-run；不碰宿主规则；能指出 `-p tcp --dport 2222 -j ACCEPT`。

### 练习 2：设计 Web 服务器规则

写出默认入站拒绝、出站允许、只从管理网段放 SSH、公开 80/443 的命令和验收顺序，不执行 enable。

**验收标准**：SSH 放行在 enable 前；协议明确；包含控制台和双会话测试。

### 练习 3：安全删除计划

根据一份 numbered 示例删除 HTTP 规则，但保留 SSH；说明编号变化如何处理。

**验收标准**：每删一次重新查看；不删除当前管理通道；写出恢复命令。

## 📌 一句话总结

ufw 用明确规则覆盖安全的默认策略；远程启用前先放行真实管理通道并准备控制台，本章所有写操作只做 dry-run，没有触碰宿主防火墙。

## 参考资料

- [Ubuntu Server: Firewall](https://documentation.ubuntu.com/server/how-to/security/firewalls/)
- [ufw(8)](https://manpages.ubuntu.com/manpages/resolute/en/man8/ufw.8.html)

## 下一章

第 73 章用 tcpdump 判断请求是否发出、经过哪个接口，以及有没有收到回应。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->

































## 参考答案

### 练习 1

```bash
sudo ufw --dry-run allow 2222/tcp
```

只能在专用环境执行；本书实测没有应用规则。输出中的 `ACCEPT` 是动作，`tcp` 是协议，`2222` 是目标端口。

### 练习 2

```bash
sudo ufw allow from 198.51.100.0/24 to any port 22 proto tcp
sudo ufw allow 80/tcp
sudo ufw allow 443/tcp
sudo ufw default deny incoming
sudo ufw default allow outgoing
sudo ufw show added
# 确认控制台后，真实服务器才考虑 enable（⚠ 未实机验证）
```

### 练习 3

先 `ufw status numbered` 确认 HTTP 的当前编号，再 `ufw delete 编号`，立即重新查看。误删时执行原来的完整 allow 命令恢复。真实删除 ⚠ 未实机验证。
