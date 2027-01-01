# 第 70 章 永久保存网络配置：netplan YAML、generate 和 try

> 所属部分：第十部分 网络　·　预计用时：95 分钟（阅读 60 分钟 + 动手 35 分钟）

## 这一章学什么

`ip address add` 和 `ip route add` 只改变运行中的内核状态，重启后消失。Ubuntu Server 通常用 netplan 的 YAML 描述期望配置；netplan 验证并生成 systemd-networkd 或 NetworkManager 的后端配置。远程服务器不能贸然 `apply`，应先备份、`generate`，再用 `netplan try` 的超时自动回滚保护连接。

这一章讲：

- netplan、YAML 与 networkd/NetworkManager 的分工。
- 静态 IPv4、静态路由、默认路由、DNS 和搜索域的写法。
- 缩进、文件权限、多个 YAML 合并和接口匹配的风险。
- 用 `netplan generate --root-dir` 在临时目录安全实测。
- `netplan try`、`apply` 的远程服务器流程，以及 WSL 为什么通常不该用它改主网络。

## 开始之前

- 已完成第 62–69 章，能读地址、路由、DNS，并理解错误配置会中断远程连接。
- 本章实测版本 `netplan.io 1.2-1ubuntu5`、`python3-netplan 1.2-1ubuntu5`。
- 所有 YAML 实测写入 `/tmp/ch70-root/etc/netplan/`，使用 `--root-dir` 生成到临时目录；没有改 `/etc/netplan`、接口或宿主网络。
- `netplan try`、`netplan apply`、真实服务器静态 IP 与 Windows/WSL 网络控制 ⚠ 未实机验证。正文只给出带回滚的操作计划，不在写作环境执行 apply。

---

## 70.1 netplan 在配置链中的位置

![管理员写YAML，netplan生成后端配置，后端再配置内核](images/ch70-01-netplan分工.png)

*图 70-1　netplan 不是长期运行的网络守护进程*

流程：

1. 管理员编辑 `/etc/netplan/*.yaml`。
2. `netplan generate` 读取、合并、校验并生成后端配置。
3. systemd-networkd 或 NetworkManager 管理接口。
4. 后端调用内核形成 `ip address/route` 可见的运行状态。

因此排障要区分：

- YAML 期望值。
- netplan 生成物。
- 后端服务状态/日志。
- 内核当前地址和路由。

## 70.2 谁适合用 netplan

Ubuntu Server 常以 `renderer: networkd` 管理服务器接口；桌面版常用 NetworkManager。云镜像可能由 cloud-init 生成 netplan 文件，直接改生成文件可能下次启动被覆盖。

WSL 2 的主网络接口、地址、网关和 resolv.conf 通常由 WSL/Windows 集成提供，不应照搬真实服务器的静态 netplan。WSL 中可用本章临时根目录练语法，但应用主接口配置可能断开 WSL 网络或被重新生成。

⚠ WSL 上 netplan apply 未实机验证，也不在本教程建议执行。

## 70.3 YAML 最容易出错的是结构

规则：

- 只能用空格缩进，不用 Tab。
- 同一层级对齐；通常每层 2 个空格。
- 冒号后需要空格（值为空、后接子层时除外）。
- 列表项以 `-` 开头。
- 接口名、MAC 等看起来可能含特殊字符时加引号。
- 文件扩展名用 `.yaml`。

![YAML靠缩进表达从network到接口属性的层级](images/ch70-02-YAML层级.png)

*图 70-2　缩进不是美化，而是数据结构本身*

最小 DHCP 示例：

```yaml
network:
  version: 2
  renderer: networkd
  ethernets:
    enp1s0:
      dhcp4: true
```

接口名必须来自本机 `ip -br link`，不要照抄 `enp1s0`。

## 70.4 静态地址、路由和 DNS 完整示例

```yaml
network:
  version: 2
  renderer: networkd
  ethernets:
    lab0:
      match:
        name: "enp1s0"
      addresses:
        - 192.0.2.10/24
      routes:
        - to: default
          via: 192.0.2.1
      nameservers:
        addresses:
          - 192.0.2.53
          - 2001:db8::53
        search:
          - lab.example
```

本例使用 RFC 5737 `192.0.2.0/24` 和 RFC 3849 `2001:db8::/32` 文档地址，只能练语法，不能作为真实服务器地址。

逐项解释：

| 键 | 作用 |
|---|---|
| `version: 2` | netplan 配置格式版本 |
| `renderer: networkd` | 由 systemd-networkd 管理 |
| `lab0` | netplan 配置 ID，不一定是实际接口名 |
| `match.name` | 匹配真实接口名 |
| `addresses` | 带 CIDR 的静态地址列表 |
| `routes` | 静态路由列表 |
| `to: default` | 默认路由；IPv4 via 推断为 IPv4 `/0` |
| `via` | 下一跳，必须符合链路设计 |
| `nameservers.addresses` | DNS 服务器地址列表 |
| `nameservers.search` | 搜索域列表 |

新配置推荐 `routes: - to: default`，不要新写已弃用的 `gateway4`/`gateway6`。

## 70.5 多条静态路由

```yaml
      routes:
        - to: default
          via: 192.0.2.1
          metric: 100
        - to: 10.20.0.0/16
          via: 192.0.2.254
          metric: 50
        - to: 198.51.100.10/32
          type: blackhole
```

最后一条只是语法说明，本章练习不要添加 blackhole。`metric` 不能越过最长前缀规则；`10.20.0.0/16 metric 50` 仍比 default 更具体。

若网关不在已配置直连前缀，netplan/后端可能要求 `on-link: true`。这常见于某些云网络，但也容易掩盖地址计划错误。只有云平台明确要求并理解邻居可达方式时才使用。

## 70.6 固定接口身份：名称与 MAC 的取舍

服务器接口名可能因硬件/固件变化而改变。可以匹配 MAC 并重命名：

```yaml
    uplink:
      match:
        macaddress: "52:54:00:12:34:56"
      set-name: wan0
      dhcp4: true
```

风险：

- MAC 写错会导致没有接口匹配。
- 克隆虚拟机后 MAC 可能变化。
- set-name 可能与现有接口名冲突。
- WSL/容器虚拟 MAC 可能重建。

先运行：

```bash
ip -br link
udevadm info /sys/class/net/接口
```

真实服务器最好通过带外控制台准备回滚。

## 70.7 文件名、合并和权限

netplan 读取 `/lib/netplan`、`/etc/netplan`、`/run/netplan` 中的 YAML，按来源优先级和文件名字典顺序合并；后文件可覆盖同键，复杂映射会合并。不要认为只改一个文件就看到了全部配置。

```bash
sudo ls -l /etc/netplan
sudo netplan get
```

配置可能含 Wi-Fi 密码等秘密，权限应限制：

```bash
sudo chown root:root /etc/netplan/50-static.yaml
sudo chmod 600 /etc/netplan/50-static.yaml
```

常见命名让管理来源清楚：

```text
00-installer-config.yaml
50-cloud-init.yaml
90-local-static.yaml
```

若文件头写明由 cloud-init 生成，应按 cloud-init 的方式禁用/修改网络生成，不能只改生成物。

## 70.8 实测：在临时 root 中 generate

创建完全不影响 `/etc/netplan` 的临时树：

```bash
root=/tmp/ch70-root
sudo mkdir -p "$root/etc/netplan"
sudo nano "$root/etc/netplan/50-ch70.yaml"
```

填入 70.4 示例，设置权限：

```bash
sudo chmod 600 "$root/etc/netplan/50-ch70.yaml"
sudo netplan generate --root-dir "$root" --debug
printf 'exit=%s\n' "$?"
```

实测退出码 0，并生成：

```text
/tmp/ch70-root/run/udev/rules.d/90-netplan.rules
/tmp/ch70-root/run/systemd/network/10-netplan-lab0.network
```

环境没有 systemd bus，另显示：

```text
Failed to send reload request: No such file or directory
```

但生成文件存在，命令退出 0；这条环境警告不能当成 YAML 语法错误，也不代表真实服务器 apply 成功。

生成的 networkd 文件实测：

```ini
[Match]
Name=enp1s0

[Network]
LinkLocalAddressing=ipv6
Address=192.0.2.10/24
DNS=192.0.2.53
DNS=2001:db8::53
Domains=lab.example

[Route]
Destination=0.0.0.0/0
Gateway=192.0.2.1
```

![generate只生成和校验，不改变正在运行的接口](images/ch70-03-generate边界.png)

*图 70-3　临时 root 把输入和生成物都限制在 `/tmp/ch70-root`*

清理：

```bash
sudo rm -r -- "$root"
```

## 70.9 实测：拼错键时怎样报错

错误示例把 `addresses` 拼成 `adressess`：

```yaml
network:
  version: 2
  ethernets:
    lab0:
      addresses: [192.0.2.10/24]
      nameservers:
        adressess: [192.0.2.53]
```

`netplan generate --root-dir /tmp/ch70-bad` 实测：

```text
Error in network definition: unknown key 'adressess'
       adressess: [192.0.2.53]
       ^
```

退出码 1，并给出文件、行列和未知键。修正后重新 generate，不能因为“只是警告”而 apply。

`generate` 能发现 YAML/模式错误，但不能证明：

- 地址没有与别的机器冲突。
- 网关实际可达。
- DNS 服务器可用。
- 防火墙允许管理连接。
- 接口匹配到预期硬件。

## 70.10 编辑真实配置前的安全流程

1. 从控制台/带外管理确认有恢复通道。
2. 保存当前 `ip -br a`、`ip route`、`resolvectl status`。
3. 列出所有 netplan 文件并确认管理来源（installer/cloud-init/人工）。
4. 备份文件并保持权限/时间。
5. 新文件用 `sudoedit` 或 `sudo nano`，不要截断现有配置。
6. `sudo netplan generate --debug`。
7. 检查 `sudo netplan get` 与生成物。
8. 远程会话使用 `sudo netplan try`，确认连接与 DNS 后才接受。
9. 本地控制台场景才考虑 `apply`；立即做端到端验收。

备份示例：

```bash
stamp=$(date +%Y%m%d-%H%M%S)
sudo cp -a /etc/netplan /root/netplan-backup-"$stamp"
```

备份含秘密，只能保存在 root 可读位置。

## 70.11 netplan try 的自动回滚

```bash
sudo netplan try --timeout 120
```

它临时应用配置并要求确认；超时或用户拒绝时尝试回滚。使用场景是有交互终端的远程服务器。

![远程服务器用try形成确认或自动回滚分支](images/ch70-04-try回滚.png)

*图 70-4　确认前要另开会话测试 SSH、网关、DNS 和业务端口*

⚠ 未实机验证。关键边界：

- 回滚不是绝对救命保证，某些虚拟设备、重命名、NetworkManager 状态可能无法完全恢复。
- 网络已断时，当前 SSH 会话可能无法输入确认；等待超时后仍需验证回滚是否成功。
- 非交互自动化不应依赖人工确认。
- 永远保留云控制台、串口或现场访问。

在 try 倒计时中，另开终端验证：

```bash
ip -br address
ip route
ip route get 管理端IP
getent hosts 业务域名
nc -vz -w 3 管理目标 22
```

确认当前 SSH 不断只是最低要求；还要确认回程、DNS 和业务。

## 70.12 apply 与 generate 的区别

| 命令 | 做什么 | 是否可能断网 |
|---|---|---|
| `netplan generate` | 解析并生成后端配置 | 通常不改变运行接口 |
| `netplan try` | 临时应用，交互确认，否则回滚 | 会，但有回滚机制 |
| `netplan apply` | 应用配置 | 会，远程操作风险高 |
| `netplan get` | 显示合并后的配置 | 否 |
| `netplan status` | 显示运行状态 | 否 |

本教程在 WSL 只练 `generate --root-dir`。真实服务器先 try；不要把 apply 当“语法检查”。

## 70.13 WSL 中应该怎样做

WSL 网络模式由 Windows 用户目录 `.wslconfig` 的 `networkingMode` 等控制，Linux 侧地址通常由 WSL 建立。需要固定服务访问时，优先：

- 使用 localhost 转发能力。
- 选择 NAT/mirrored 模式并按 Microsoft 文档配置。
- 让服务监听正确地址并配置 Windows/Hyper-V 防火墙。
- 不把临时 WSL IP 写死。

netplan 适合本章学习真实 Ubuntu Server 配置格式，不代表 WSL 主接口应由 netplan 接管。

## 70.14 应用后的验收清单

真实服务器确认配置后至少检查：

```bash
ip -br link
ip -br address
ip -4 route
ip -6 route
ip route get 管理端IP
resolvectl status
getent ahosts 关键域名
ss -ltnp
```

再从另一台获准机器测试 SSH 和业务端口，检查日志：

```bash
sudo journalctl -u systemd-networkd --since '-10 min'
# 或 NetworkManager 后端
sudo journalctl -u NetworkManager --since '-10 min'
```

## 70.15 配置回滚

若 try 已自动恢复，先确认运行状态，不要立即再次尝试。若控制台可用且需手工回滚：

1. 恢复完整 `/etc/netplan` 备份，而非只恢复一个文件。
2. `netplan generate --debug`。
3. 控制台执行 try/apply。
4. 重新验收地址、路由、DNS、SSH 和业务。

不要删除所有 YAML 后“让系统自己恢复”；后端可能保留旧状态或变成无配置。

---

## ⚠ 常见问题

### 问题 1：YAML 提示 inconsistent indentation 或 unknown key

**现象**：generate 指向某行并退出 1。

**原因**：混用 Tab/空格、层级错位、键拼错或键不属于当前层。

**处理步骤**：看错误行和上级缩进；显示不可见字符；对照官方示例；只改一处；重新 generate。

**怎样算处理好**：generate 退出 0，netplan get 结构符合预期。

**怎样预防**：固定两空格缩进，不用 Tab，提交前总运行 generate。

### 问题 2：generate 成功，apply 后仍断网

**现象**：语法通过，但地址/网关不可达或 SSH 中断。

**原因**：generate 不验证地址冲突、物理链路、真实网关、回程和防火墙。

**处理步骤**：等待 try 回滚或从控制台恢复；比较前后快照；核对接口 match、CIDR、gateway 和回程；修正后重新 try。

**怎样算处理好**：另一个会话与业务端到端验证通过，日志无配置错误。

**怎样预防**：真实远程服务器使用 try 和带外通道，不直接 apply。

### 问题 3：提示配置文件权限过于开放

**现象**：netplan 警告 YAML 可被其他用户读取。

**原因**：文件可能包含 Wi-Fi 密钥等秘密，权限不是 600。

**处理步骤**：确认属主 root；`chmod 600`；重新 generate；检查目录中所有 YAML。

**怎样算处理好**：`ls -l` 显示 `-rw------- root root`，权限警告消失。

**怎样预防**：创建文件时立即限制权限，备份也保持 root-only。

### 问题 4：改了一个 YAML，结果被另一个覆盖

**现象**：netplan get/生成物与单个文件不同。

**原因**：多个目录和文件按规则合并，后文件覆盖同键；cloud-init 也可能重写。

**处理步骤**：列出 `/lib,/etc,/run/netplan`；运行 netplan get；识别来源；在管理源修改或明确建立本地覆盖。

**怎样算处理好**：合并结果与预期一致，重启后不被生成器改回。

**怎样预防**：文件名和注释标明所有者，不复制多份冲突配置。

### 问题 5：在 WSL apply 静态 IP 后网络异常

**现象**：WSL 无法访问 Windows、VPN 或外网，重启后配置又变化。

**原因**：WSL 主网络由 Windows/WSL 虚拟化层管理，netplan 与平台生成状态冲突。

**处理步骤**：从 WSL/Windows 控制面恢复原 YAML；`wsl --shutdown` 后重建；检查 `.wslconfig` 网络模式；恢复自动生成策略。

**怎样算处理好**：WSL 地址/路由由平台正常建立，localhost、DNS、VPN 场景恢复。

**怎样预防**：WSL 只用临时 root 练 generate，不 apply 主接口静态配置。

---

## 🎯 动手练习

### 练习 1：在临时 root 生成静态配置

用 `/tmp/ch70-practice` 建配置，包含文档地址 `192.0.2.10/24`、默认路由 `.1`、DNS `.53` 和搜索域；权限 600；运行 generate --root-dir 并查看 networkd 生成物。

**验收标准**：不写 `/etc/netplan`；generate 退出 0；生成物含 Address、Gateway、DNS、Domains；清理临时目录；没有 apply。

### 练习 2：验证错误与写出 try 计划

在另一个临时 root 故意写一次 unknown key，保存错误和退出码后修正。再为真实远程服务器写出备份、generate、try、双会话验证和回滚计划，但不在 WSL 执行。

**验收标准**：错误定位到行列并退出 1；修正后通过；计划包含带外通道与 `netplan try --timeout 120`；明确 apply/真实服务器/WSL 均未实机验证。

卡住了看文末参考答案。

## 📌 一句话总结

netplan YAML 描述持久网络，generate 只校验并生成后端配置；真实远程服务器要备份并用 try 自动回滚，WSL 主网络只练临时 generate，不用 apply 接管。

## 参考资料

- [Netplan documentation](https://netplan.readthedocs.io/)
- [Netplan YAML reference](https://netplan.readthedocs.io/en/stable/netplan-yaml/)
- [netplan-try(8)](https://manpages.ubuntu.com/manpages/resolute/en/man8/netplan-try.8.html)
- [Ubuntu Server: Configuring networks](https://documentation.ubuntu.com/server/explanation/networking/configuring-networks/)
- [Microsoft Learn: WSL networking](https://learn.microsoft.com/windows/wsl/networking)

## 下一章

第 71 章学习 SSH 和 scp：连接远程服务器、生成与保护密钥、配置 `~/.ssh/config`，以及安全传输文件。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->



































## 参考答案

### 练习 1

```bash
root=/tmp/ch70-practice
sudo mkdir -p "$root/etc/netplan"
sudo tee "$root/etc/netplan/50-practice.yaml" >/dev/null <<'YAML'
network:
  version: 2
  renderer: networkd
  ethernets:
    lab0:
      match:
        name: "enp1s0"
      addresses: [192.0.2.10/24]
      routes:
        - to: default
          via: 192.0.2.1
      nameservers:
        addresses: [192.0.2.53]
        search: [lab.example]
YAML
sudo chmod 600 "$root/etc/netplan/50-practice.yaml"
sudo netplan generate --root-dir "$root" --debug
sudo sed -n '1,120p' "$root/run/systemd/network/10-netplan-lab0.network"
sudo rm -r -- "$root"
```

### 练习 2

```bash
bad=/tmp/ch70-bad
sudo mkdir -p "$bad/etc/netplan"
printf '%s\n' \
  'network:' \
  '  version: 2' \
  '  ethernets:' \
  '    lab0:' \
  '      adressess: [192.0.2.10/24]' \
  | sudo tee "$bad/etc/netplan/50-bad.yaml" >/dev/null
sudo chmod 600 "$bad/etc/netplan/50-bad.yaml"
sudo netplan generate --root-dir "$bad"
printf 'exit=%s\n' "$?"
sudo rm -r -- "$bad"
```

真实服务器计划应包含：保存现状 → 完整备份 → 确认带外通道 → 编辑并 chmod 600 → generate/get → try 120 秒 → 另一个会话验证地址、管理端回程、DNS、SSH、业务 → 确认或等待回滚 → 再次验收。
