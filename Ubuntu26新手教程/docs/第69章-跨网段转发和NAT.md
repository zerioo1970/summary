# 第 69 章 配置路由（二）：ip_forward、跨网段转发和 NAT

> 所属部分：第十部分 网络　·　预计用时：110 分钟（阅读 60 分钟 + 动手 50 分钟）

## 这一章学什么

一台 Linux 同时连接两个网段，不等于它会替其他主机转发。主机先按路由把包交给 Linux 路由器；路由器必须开启 `net.ipv4.ip_forward`，防火墙允许 FORWARD，另一端还要有回程路由。若外侧不能添加回程路由，可在边界用源 NAT masquerade，把内侧源地址改成路由器外侧地址。

这一章讲：

- 本机接收与转发的区别，`ip_forward` 控制哪一条路径。
- 在隔离 namespace 中开启/关闭转发，不修改宿主 sysctl。
- 去程、转发、回程和防火墙如何共同决定跨网段通信。
- SNAT/masquerade 的原理、连接跟踪怎样改回响应。
- 用 nftables 添加一条最小 NAT 规则并完整清理。

## 开始之前

- 已完成第 68 章，理解 namespace、veth 和双向静态路由。
- 所有 sysctl、路由、nftables 操作只在 `ch69-*` network namespace 内执行。命令必须包含 `ip netns exec ch69-router` 或 `ip -n ch69-*`。
- 不修改宿主 `net.ipv4.ip_forward`、nftables、iptables、默认路由或接口。
- 实测安装 `nftables 1.1.6`。在一次性 unshare 网络 namespace 中已实测创建/列出/删除 masquerade 表和规则，进程结束后状态销毁。
- 写作沙箱的 `/proc/sys` 只读，且标准 `ip netns` chroot 缺少可用 `/proc/self/ns/net`，因此三节点实际转发、ping 与连接跟踪 ⚠ 未实机验证；正文不伪造 ping 输出。

---

## 69.1 Linux 收到包后有三条主要路径

![目的为本机走INPUT，本机发出走OUTPUT，经过本机走FORWARD](images/ch69-01-三条路径.png)

*图 69-1　`ip_forward` 只决定是否替其他主机转发 IPv4 包*

- 目的地址属于本机：送入本机协议栈/服务，经过 INPUT 方向。
- 本机进程产生：从 OUTPUT 方向发出。
- 从一个接口进入、目的属于另一主机：需要 FORWARD 路径。

即使 `ip_forward=0`，本机自己的 curl/SSH 仍可正常出站；只是不能充当 IPv4 路由器。

## 69.2 本章隔离拓扑

重新创建专用 ch69 拓扑，不复用不确定的 ch68 残留：

![inside经router连接outside，两个网段完全位于namespace](images/ch69-02-转发拓扑.png)

*图 69-2　outside 模拟外部网络，不连接真实互联网*

| namespace | 接口 | 地址 |
|---|---|---|
| ch69-inside | in0 | `10.69.1.2/24` |
| ch69-router | lan0 | `10.69.1.1/24` |
| ch69-router | out0 | `10.69.2.1/24` |
| ch69-outside | out0 | `10.69.2.2/24` |

outside 是实验“外网”，不是宿主 eth0。NAT 也只对 `out0` 生效。

## 69.3 创建 topology

安全门：

```bash
for ns in ch69-inside ch69-router ch69-outside; do
  sudo ip netns list | grep -qx "$ns" && {
    echo "已存在 $ns，停止" >&2; exit 1;
  }
done
```

创建：

```bash
sudo ip netns add ch69-inside
sudo ip netns add ch69-router
sudo ip netns add ch69-outside

sudo ip link add ch69-in type veth peer name ch69-lan
sudo ip link add ch69-wan type veth peer name ch69-out

sudo ip link set ch69-in netns ch69-inside
sudo ip link set ch69-lan netns ch69-router
sudo ip link set ch69-wan netns ch69-router
sudo ip link set ch69-out netns ch69-outside

sudo ip -n ch69-inside link set ch69-in name in0
sudo ip -n ch69-router link set ch69-lan name lan0
sudo ip -n ch69-router link set ch69-wan name out0
sudo ip -n ch69-outside link set ch69-out name out0
```

配置与启用：

```bash
for ns in ch69-inside ch69-router ch69-outside; do
  sudo ip -n "$ns" link set lo up
done

sudo ip -n ch69-inside addr add 10.69.1.2/24 dev in0
sudo ip -n ch69-router addr add 10.69.1.1/24 dev lan0
sudo ip -n ch69-router addr add 10.69.2.1/24 dev out0
sudo ip -n ch69-outside addr add 10.69.2.2/24 dev out0

sudo ip -n ch69-inside link set in0 up
sudo ip -n ch69-router link set lan0 up
sudo ip -n ch69-router link set out0 up
sudo ip -n ch69-outside link set out0 up
```

直连验收：

```bash
sudo ip netns exec ch69-inside ping -c 2 -W 1 10.69.1.1
sudo ip netns exec ch69-outside ping -c 2 -W 1 10.69.2.1
```

## 69.4 先配置普通双向路由

inside 的默认路由交给 router：

```bash
sudo ip -n ch69-inside route add default via 10.69.1.1 dev in0
```

outside 要能原样回复 inside 私有地址，先加回程路由：

```bash
sudo ip -n ch69-outside route add 10.69.1.0/24 via 10.69.2.1 dev out0
```

验证：

```bash
sudo ip -n ch69-inside route get 10.69.2.2
sudo ip -n ch69-outside route get 10.69.1.2
```

这两条正确仍不代表能 ping，因为 router 默认转发开关可能为 0。

## 69.5 只在 router namespace 开启 ip_forward

先读：

```bash
sudo ip netns exec ch69-router sysctl net.ipv4.ip_forward
```

开启：

```bash
sudo ip netns exec ch69-router \
  sysctl -w net.ipv4.ip_forward=1
```

验收必须同时比较 router 与宿主：

```bash
sudo ip netns exec ch69-router sysctl net.ipv4.ip_forward
sysctl net.ipv4.ip_forward
```

第一条应为 1；第二条无论原值是什么，都不应因本实验改变。namespace 删除后，内部 sysctl 一并消失。

![转发需要路由、开关、防火墙和回程同时成立](images/ch69-03-转发四条件.png)

*图 69-3　缺任意一项都可能单向或完全不通*

## 69.6 验证普通路由转发

```bash
sudo ip netns exec ch69-inside ping -c 3 -W 1 10.69.2.2
```

支持环境中应 0% 丢包。若失败：

1. 两段分别直连 ping。
2. 双方 `ip route get`。
3. router `sysctl net.ipv4.ip_forward`。
4. router `nft list ruleset` 查看是否有丢弃 forward 的规则。
5. 分别观察 inside/router/outside 的接口计数。

新 namespace 通常没有 filter 规则，但不要假定生产系统的 FORWARD 策略为 accept。

## 69.7 临时与持久 sysctl

本章 `sysctl -w` 只改运行中 namespace。真实服务器持久配置通常写入：

```text
/etc/sysctl.d/90-router.conf
```

内容：

```ini
net.ipv4.ip_forward = 1
```

再通过 `sudo sysctl --system` 加载。

⚠ 真实服务器持久转发未实机验证。本章**不要**创建该文件，因为教程实验不应让宿主永久变成路由器。开启转发会扩大攻击面，生产上必须同时设计 FORWARD 防火墙、反向路径和监控。

## 69.8 为什么需要 NAT

普通路由最清楚：每个网段知道其他网段怎样返回。但互联网/上游通常不知道你的 `10.69.1.0/24`，也不可能为每个家庭私网加路由。

源 NAT 在包离开 router 时把：

```text
源 10.69.1.2 → 目标 10.69.2.2
```

改成：

```text
源 10.69.2.1 → 目标 10.69.2.2
```

outside 只需回复直连的 `10.69.2.1`。router 的连接跟踪记住映射，响应回来时把目的改回 `10.69.1.2`。

![masquerade改写源地址，连接跟踪把响应还原](images/ch69-04-NAT往返.png)

*图 69-4　NAT 改地址/端口，不替代转发和防火墙*

`masquerade` 是动态 SNAT，适合出口地址可能变化；固定公网地址可使用明确 `snat to 地址`，更可预测。

## 69.9 先证明没有回程路由时普通路由失败

删除 outside 的回程路由：

```bash
sudo ip -n ch69-outside route del \
  10.69.1.0/24 via 10.69.2.1 dev out0
sudo ip -n ch69-outside route get 10.69.1.2
```

预期 route get 不可达，inside ping outside 失败。请求可能到达 outside，但 outside 不知道如何回复源 `10.69.1.2`。

这时才引入 NAT，而不是一遇到路由问题就加 NAT。

## 69.10 用 nftables 添加最小 masquerade

在 router namespace 建独立表和 postrouting NAT 链：

```bash
sudo ip netns exec ch69-router \
  nft add table ip ch69_nat

sudo ip netns exec ch69-router \
  nft 'add chain ip ch69_nat postrouting { type nat hook postrouting priority srcnat; policy accept; }'

sudo ip netns exec ch69-router \
  nft 'add rule ip ch69_nat postrouting oifname "out0" ip saddr 10.69.1.0/24 masquerade'
```

规则限制了：

- IPv4 表。
- 从 inside 网段来的源地址。
- 只在 out0 离开。
- 只做 postrouting source NAT。

查看：

```bash
sudo ip netns exec ch69-router nft list table ip ch69_nat
```

写作环境在一次性网络 namespace 中实测输出：

```text
table ip ch69_nat {
    chain postrouting {
        type nat hook postrouting priority srcnat; policy accept;
        oifname "out0" ip saddr 10.69.1.0/24 masquerade
    }
}
```

该规则随后已删除；宿主 nftables 未修改。

## 69.11 验证 NAT

```bash
sudo ip netns exec ch69-inside ping -c 3 -W 1 10.69.2.2
```

支持环境中，即使 outside 没有 `10.69.1.0/24` 回程路由，也应收到响应。

用计数器增强证据，可在添加规则时写 `counter masquerade`：

```bash
sudo ip netns exec ch69-router \
  nft 'replace rule ip ch69_nat postrouting handle HANDLE oifname "out0" ip saddr 10.69.1.0/24 counter masquerade'
```

新手不必立即 replace handle。更简单是在初次规则中写：

```bash
sudo ip netns exec ch69-router \
  nft 'add rule ip ch69_nat postrouting oifname "out0" ip saddr 10.69.1.0/24 counter masquerade'
```

但不要同时保留无 counter 和有 counter 两条重复规则。先删除表再按目标版本重建最清楚。

## 69.12 NAT 不能解决什么

- router 没有到目标的路由。
- `ip_forward=0`。
- FORWARD 防火墙丢包。
- 目标服务未监听。
- DNS 失败。
- 应用层认证/协议错误。

NAT 还会隐藏内侧真实源地址，使外侧日志只看到路由器；入站连接通常需要 DNAT/端口转发和防火墙规则。本章不展开。

## 69.13 防火墙与转发

生产路由器不应简单允许所有转发。最小思路是：

- 允许 inside → outside 的新连接。
- 允许 outside → inside 的 established/related 返回流量。
- 默认拒绝未经允许的转发。

本章不添加 filter 表，以免同时引入 nftables 状态防火墙语法。第 72 章讲 ufw；生产网关应直接学习 nftables/防火墙设计，不用“开转发 + NAT”代替访问控制。

## 69.14 清理与复核

先删 NAT 表：

```bash
sudo ip netns exec ch69-router nft delete table ip ch69_nat
sudo ip netns exec ch69-router nft list table ip ch69_nat
```

第二条应报不存在。可显式恢复转发为 0：

```bash
sudo ip netns exec ch69-router sysctl -w net.ipv4.ip_forward=0
```

然后删除 namespace：

```bash
sudo ip netns del ch69-inside
sudo ip netns del ch69-outside
sudo ip netns del ch69-router
```

宿主验收：

```bash
sudo ip netns list | grep 'ch69-' || echo 'ch69 namespace 已清理'
ip -br link | grep 'ch69-' || echo '宿主无 ch69 接口'
ip route | grep '10\.69\.' || echo '宿主无 ch69 路由'
sudo nft list tables | grep ch69_nat || echo '宿主无 ch69_nat 表'
```

最后一条查的是宿主，本章从未应在宿主创建该表。

---

## ⚠ 常见问题

### 问题 1：直接在宿主执行 sysctl -w net.ipv4.ip_forward=1

**现象**：宿主开始具备转发能力，实验结束仍为 1。

**原因**：命令缺少 `ip netns exec ch69-router`，改变了默认 network namespace。

**处理步骤**：停止实验；核对修改前记录；仅在确认原值后恢复；检查宿主 FORWARD/NAT；重建隔离实验。

**怎样算处理好**：宿主恢复原值，实验 sysctl 只存在于 ch69-router。

**怎样预防**：把 namespace 前缀写进每条命令，不复制裸 sysctl 写命令。

### 问题 2：ip_forward=1 仍不通

**现象**：转发开关正确，跨网段 ping 超时。

**原因**：缺路由、回程、防火墙放行、邻居或接口状态。

**处理步骤**：两段直连 ping；两端 route get；查看 router 路由；列出 nft ruleset；按接口计数/抓包定位。

**怎样算处理好**：明确请求和响应在哪一段停止，修复后双向应用测试成功。

**怎样预防**：按“路由—开关—防火墙—回程”四条件验收。

### 问题 3：加 masquerade 后仍不通

**现象**：NAT 表存在，inside 仍无法访问 outside。

**原因**：接口名/源前缀不匹配，规则没有命中，或转发/路由仍错误。

**处理步骤**：list table 核对规则；加 counter 后产生一条测试流量；看计数是否增长；先修路由和 forward，再查 NAT。

**怎样算处理好**：规则计数增长，outside 看到源为 router 外侧地址，响应返回 inside。

**怎样预防**：NAT 规则限制明确接口和源网段，避免全局宽泛 masquerade。

### 问题 4：删回程路由后以为 NAT 自动生效

**现象**：回程失败，却还未创建/命中 NAT 规则。

**原因**：开启转发和配置 NAT 是不同操作。

**处理步骤**：检查 nft 表；确认 postrouting hook、oifname 与源前缀；添加规则；复测并查看计数。

**怎样算处理好**：outside 无 inside 回程路由时，连接仍通过明确 NAT 映射往返。

**怎样预防**：把“普通路由成功”和“去掉回程后 NAT 成功”分两个阶段。

### 问题 5：实验结束宿主出现 NAT 规则

**现象**：宿主 `nft list tables` 出现 ch69_nat。

**原因**：某条 nft 命令遗漏 namespace 前缀，越过隔离边界。

**处理步骤**：停止；保存规则集证据；确认该表确由本实验创建且无依赖后再删除；检查其他宿主改动。

**怎样算处理好**：宿主恢复原规则集，namespace 对象全部清理。

**怎样预防**：在一次性 VM/WSL 练习；执行前检查命令必须含 ch69-router；变更前后保存宿主规则摘要。

---

## 🎯 动手练习

### 练习 1：普通路由转发

创建 inside-router-outside，配置 inside 默认路由、outside 回程路由，只在 router namespace 开启 ip_forward，验证跨网段 ping。

**验收标准**：两段直连先成功；宿主 sysctl 未变；普通转发不需要 NAT；3 个 ping 完成后停止；保存双方 route get。

### 练习 2：删除回程路由后用 NAT 恢复

删除 outside 到 inside 的静态路由，确认普通路由失败；仅在 ch69-router 建独立 nft NAT 表和限制源网段/出口的 masquerade，复测后完整删除。

**验收标准**：规则只在 namespace；能解释源地址改写与连接跟踪；宿主无 ch69_nat/10.69 路由/接口；工具总运行小于 3 分钟；受限环境不提权绕过，记录未实测。

卡住了看文末参考答案。

## 📌 一句话总结

跨网段通信需要正确去程、Linux 转发开关、防火墙放行和回程；masquerade 只在上游没有内网回程时改写源地址，不能替代路由与安全策略。

## 参考资料

- [ip-sysctl: net.ipv4.ip_forward](https://docs.kernel.org/networking/ip-sysctl.html)
- [nftables wiki: Performing Network Address Translation](https://wiki.nftables.org/wiki-nftables/index.php/Performing_Network_Address_Translation_(NAT))
- [nft(8)](https://manpages.ubuntu.com/manpages/resolute/en/man8/nft.8.html)
- [network_namespaces(7)](https://man7.org/linux/man-pages/man7/network_namespaces.7.html)

## 下一章

第 70 章把网络配置写成 netplan YAML，学习静态地址、默认路由、DNS、`netplan generate` 语法检查和真实服务器上的 `netplan try` 自动回滚。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->



































## 参考答案

### 练习 1

按 69.3–69.6 创建并验证。关键命令：

```bash
sudo ip -n ch69-inside route add default via 10.69.1.1 dev in0
sudo ip -n ch69-outside route add 10.69.1.0/24 via 10.69.2.1 dev out0
sudo ip netns exec ch69-router sysctl -w net.ipv4.ip_forward=1
sudo ip netns exec ch69-inside ping -c 3 -W 1 10.69.2.2
```

### 练习 2

```bash
sudo ip -n ch69-outside route del 10.69.1.0/24 via 10.69.2.1 dev out0
sudo ip netns exec ch69-router nft add table ip ch69_nat
sudo ip netns exec ch69-router \
  nft 'add chain ip ch69_nat postrouting { type nat hook postrouting priority srcnat; policy accept; }'
sudo ip netns exec ch69-router \
  nft 'add rule ip ch69_nat postrouting oifname "out0" ip saddr 10.69.1.0/24 counter masquerade'
sudo ip netns exec ch69-inside ping -c 3 -W 1 10.69.2.2
sudo ip netns exec ch69-router nft list table ip ch69_nat
sudo ip netns exec ch69-router nft delete table ip ch69_nat
sudo ip netns del ch69-inside
sudo ip netns del ch69-outside
sudo ip netns del ch69-router
```

最后执行 69.14 的宿主验收。任何命令不支持时停止，不把规则改加到默认 namespace。
