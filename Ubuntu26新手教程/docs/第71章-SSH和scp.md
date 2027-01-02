# 第 71 章 SSH 和 scp：安全连接远程服务器

> 所属部分：第十部分 网络　·　预计用时：100 分钟（阅读 65 分钟 + 动手 35 分钟）

## 这一章学什么

SSH 把登录、执行命令和传文件放进加密连接。本章从第一次核对主机指纹开始，依次学习密码登录、Ed25519 密钥、`authorized_keys`、客户端配置和 `scp`。

- 分清主机密钥与用户密钥。
- 安全处理首次连接指纹和主机密钥变更。
- 生成、安装、保护和撤销用户密钥。
- 用 `~/.ssh/config` 简化连接，用 `scp` 双向复制。

## 开始之前

- 已完成第 62–70 章，能读 IP、路由、DNS 和监听端口。
- 本章客户端实测为 Ubuntu 26.04.1 rootfs 中的 `OpenSSH_10.2p1 Ubuntu-2ubuntu3.8`。
- 密钥生成、指纹、权限和配置展开已实测。沙箱不能以所需权限运行 sshd；真实 SSH 登录、Windows 到 WSL 和远程服务器操作均为 ⚠ 未实机验证。
- 示例域名、`192.0.2.10` 和端口 2222 仅供文档使用。

---

## 71.1 SSH 连接里有谁

![客户端通过加密连接访问sshd](images/ch71-01-SSH连接.png)

*图 71-1　客户端验证服务器身份，服务器再验证用户身份*

本机运行 `ssh`，远端运行 `sshd`，默认使用 TCP 22：

- **主机密钥**证明服务器身份，私钥只留在服务器。
- **用户密钥**证明登录者持有私钥，公钥放到服务器账户。
- 用户密码是另一种用户认证方法，不能代替主机身份核对。

“连接已加密”不等于“对端可信”。若第一次不核对指纹，连接可能安全地加密到了错误机器。

## 71.2 服务器端准备

真实 Ubuntu Server 上执行：

```bash
sudo apt update
sudo apt install openssh-server
sudo systemctl status ssh --no-pager
sudo ss -ltnp 'sport = :22'
```

服务单元名是 `ssh`，进程名是 `sshd`。看到 `active (running)` 和 `LISTEN ... :22` 才说明服务已监听。云服务器还可能需要云安全组放行管理来源。⚠ 未实机验证。

## 71.3 第一次连接与指纹

```bash
ssh zhang@server.example.com
```

第一次会显示 ED25519 主机指纹并询问是否继续。不要机械输入 `yes`。从云控制台、机房管理员或另一条已验证通道取得服务器指纹。服务器端查看：

```bash
sudo ssh-keygen -lf /etc/ssh/ssh_host_ed25519_key.pub
```

算法和 `SHA256:` 指纹逐字相同才接受。客户端随后把记录写入 `~/.ssh/known_hosts`。

![第一次连接先走可信渠道核对指纹](images/ch71-02-首次指纹.png)

*图 71-2　DNS/IP 用来找到位置，指纹用来确认身份*

不要用 `StrictHostKeyChecking=no` 消除提示。自动化应预置经过核对的 known_hosts。

## 71.4 密码登录

服务器允许密码认证时，输入的是远端账户密码，终端通常不回显字符。登录后先确认现场：

```bash
whoami
hostname
printf '%s\n' "$SSH_CONNECTION"
exit
```

`exit` 回到本机。必须分清命令在哪台机器执行，尤其是删除和关机命令。密码经加密通道传输，但仍可能被猜测、钓鱼或复用。

## 71.5 生成用户密钥

在客户端执行：

```bash
ssh-keygen -t ed25519 -a 64 -C 'zhang-laptop-2027'
```

- `-t ed25519` 选择现代密钥类型。
- `-a 64` 增加私钥口令推导轮数。
- `-C` 添加便于识别和撤销的注释。

默认生成：

```text
~/.ssh/id_ed25519       私钥，绝不能发送
~/.ssh/id_ed25519.pub   公钥，可以复制
```

给长期私钥设置口令。本章临时测试实测：私钥权限为 `-rw-------`，公钥为 `-rw-r--r--`，`ssh-keygen -lf 公钥` 输出 256 位 ED25519 SHA256 指纹。每次生成结果随机，因此指纹不同。

OpenSSH 10.2 已不支持 DSA 密钥。不要新建 `ssh-dss`，也不要为旧设备全局重新启用 DSA；应升级或隔离迁移。

## 71.6 安装 authorized_keys

最方便的方法：

```bash
ssh-copy-id zhang@server.example.com
```

也可以把 `~/.ssh/id_ed25519.pub` 的**完整一行**追加到远端 `~/.ssh/authorized_keys`。远端修正权限：

```bash
chmod 700 ~/.ssh
chmod 600 ~/.ssh/authorized_keys
```

![公钥和私钥各自所在位置](images/ch71-03-密钥登录.png)

*图 71-3　服务器保存公钥，客户端私钥不离开本机*

保留旧会话，另开窗口测试：

```bash
ssh -i ~/.ssh/id_ed25519 zhang@server.example.com
```

成功后才考虑修改认证策略。先 `sudo sshd -t` 检查配置，再 `sudo systemctl reload ssh`。撤销某台客户端时，从 authorized_keys 删除对应公钥一整行。

## 71.7 私钥权限

```bash
chmod 700 ~/.ssh
chmod 600 ~/.ssh/id_ed25519
chmod 644 ~/.ssh/id_ed25519.pub
```

SSH 会拒绝其他用户可读的私钥。不要执行 `chmod -R 600 ~/.ssh`，否则目录失去执行权限，无法进入。

## 71.8 ~/.ssh/config

```sshconfig
Host lab
    HostName server.example.com
    User zhang
    Port 2222
    IdentityFile ~/.ssh/id_ed25519
    IdentitiesOnly yes
    ServerAliveInterval 30
    ServerAliveCountMax 3
```

以后使用 `ssh lab`。`Host lab` 是本地别名；`HostName` 才是真实地址。`IdentitiesOnly yes` 防止代理中的过多密钥依次尝试。保活选项在第 76 章解释。

```bash
chmod 600 ~/.ssh/config
ssh -G lab | grep -E '^(hostname|user|port|identityfile) '
```

`ssh -G` 只展开最终配置，不连接。该方法已在 rootfs 实测。具体 `Host` 通常放前面，通用 `Host *` 放后面；配置里不要写密码。

## 71.9 scp 上传和下载

```bash
# 上传
scp report.txt lab:/home/zhang/upload/
# 下载
scp lab:/var/log/app.log ./app.log
# 递归复制目录
scp -r website/ lab:/home/zhang/
# 不用 config 时指定端口，大写 P
scp -P 2222 report.txt zhang@server.example.com:/home/zhang/
```

小写 `-p` 表示保留时间和权限，不是端口。OpenSSH 10.x 的 scp 默认使用 SFTP 协议，但命令格式仍是 scp。它可能直接覆盖同名目标，先确认路径。

复制后验收内容：

```bash
sha256sum report.txt
ssh lab 'sha256sum /home/zhang/upload/report.txt'
```

两个哈希相同才说明内容一致。真实远端复制 ⚠ 未实机验证。

## 71.10 安全迁移顺序

![密钥迁移必须保留旧会话](images/ch71-04-安全迁移.png)

*图 71-4　先证明新方法可用，再收紧旧方法*

1. 核对主机指纹，用现有方式登录。
2. 安装公钥并修正权限。
3. 保留旧会话，另开窗口测试密钥与 sudo。
4. `sshd -t` 后 reload，不先 restart。
5. 按组织策略关闭密码或 root 登录。
6. 再开一个会话复测，最后才退出旧会话。

---

## ⚠ 常见问题

### 问题 1：REMOTE HOST IDENTIFICATION HAS CHANGED

**现象**：SSH 醒目警告并拒绝连接。

**原因**：服务器重装、更换密钥、DNS/IP 指错，或存在中间人攻击。

**处理步骤**：停止；从可信渠道取得新指纹；确认变更原因；确认无误后才用 `ssh-keygen -R 主机名` 删除旧记录并重新核对。

**怎样算处理好**：新指纹与可信来源一致，known_hosts 记录正确。

**怎样预防**：资产记录保存指纹；服务器重装纳入变更交接；不关闭检查。

### 问题 2：Permission denied (publickey)

**现象**：服务器拒绝密钥。

**原因**：用户名错误、公钥不完整、选错私钥、权限过宽或算法策略不匹配。

**处理步骤**：用 `ssh -vv` 看实际密钥；用 `ssh-keygen -lf` 对照；检查 `.ssh` 为 700、authorized_keys 为 600；查看 `journalctl -u ssh`。

**怎样算处理好**：日志接受预期公钥，新会话成功。

**怎样预防**：每台客户端独立密钥并写注释；先测试再关闭旧认证。

### 问题 3：UNPROTECTED PRIVATE KEY FILE

**现象**：客户端忽略私钥。

**原因**：私钥可被组或其他用户读取。

**处理步骤**：确认对象不是 `.pub`；`chmod 600 私钥`、`chmod 700 ~/.ssh`；检查属主。

**怎样算处理好**：警告消失，SSH 尝试正确私钥。

**怎样预防**：私钥不放共享目录、网盘或仓库；加密备份。

### 问题 4：scp 报 No such file or directory

**现象**：已连接，但源或目标不存在。

**原因**：写反本地/远端路径、用户不同，或路径含空格。

**处理步骤**：本地 `ls` 检查源；`ssh lab 'ls -ld 目标父目录'` 检查远端；先传单文件；核对哈希。

**怎样算处理好**：目标存在且 SHA256 相同。

**怎样预防**：使用明确的绝对目标目录；复制前核对冒号位置。

---

## 🎯 动手练习

### 练习 1：临时密钥与指纹

在 `/tmp/ch71-practice` 生成带 `practice` 注释的 Ed25519 密钥，查看指纹和权限后清理。

**验收标准**：私钥 600；能区分 `.pub`；不显示或复制私钥内容。

### 练习 2：展开客户端配置

创建临时 config，为文档地址设置 `lab`、用户 zhang、端口 2222 和临时身份文件；用 `ssh -G -F` 展开，不连接。

**验收标准**：hostname、user、port、identityfile 正确；没有真实连接；完成清理。

### 练习 3：首次连接检查单

写下预期主机/IP、可信指纹渠道、服务端查看命令、登录后验收命令和停止条件。

**验收标准**：不使用 `StrictHostKeyChecking=no`；指纹不同就停止；真实连接标为 ⚠ 未实机验证。

## 📌 一句话总结

SSH 先用主机指纹确认服务器，再用密码或用户密钥确认登录者；私钥只留在客户端，scp 复用同一条可信加密通道。

## 参考资料

- [Ubuntu Server: OpenSSH server](https://documentation.ubuntu.com/server/how-to/security/openssh-server/)
- [ssh(1)](https://manpages.ubuntu.com/manpages/resolute/en/man1/ssh.1.html)
- [ssh_config(5)](https://manpages.ubuntu.com/manpages/resolute/en/man5/ssh_config.5.html)
- [scp(1)](https://manpages.ubuntu.com/manpages/resolute/en/man1/scp.1.html)

## 下一章

第 72 章在隔离环境中学习 ufw 默认策略、放行与拒绝端口、状态和删除规则。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->

































## 参考答案

### 练习 1

```bash
d=/tmp/ch71-practice
mkdir -m 700 "$d"
ssh-keygen -q -t ed25519 -a 64 -N '' -C practice -f "$d/id_ed25519"
ssh-keygen -lf "$d/id_ed25519.pub"
stat -c '%A %n' "$d/id_ed25519" "$d/id_ed25519.pub"
rm -r -- "$d"
```

练习为便于清理使用空口令；长期私钥应设置口令。

### 练习 2

```bash
d=/tmp/ch71-practice
mkdir -m 700 "$d"
ssh-keygen -q -t ed25519 -N '' -f "$d/key"
cat >"$d/config" <<EOF
Host lab
    HostName 192.0.2.10
    User zhang
    Port 2222
    IdentityFile $d/key
    IdentitiesOnly yes
EOF
chmod 600 "$d/config"
ssh -G -F "$d/config" lab | grep -E '^(hostname|user|port|identityfile) '
rm -r -- "$d"
```

### 练习 3

可信渠道可以是云控制台或管理员通过已验证渠道提供的值。指纹不同、域名解析到意外 IP、无法解释密钥变更时都应停止。连接后运行 `whoami`、`hostname` 和 `printf '%s\n' "$SSH_CONNECTION"`。真实连接 ⚠ 未实机验证。
