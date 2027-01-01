# 第 68 章 配置路由（一）：用 network namespace 和 veth 安全练习

> 所属部分：第十部分 网络　·　预计用时：100 分钟（阅读 55 分钟 + 动手 45 分钟）

## 这一章学什么

`ip route add` 会立即改内核路由；在真实主机误操作可能切断网络。本章先把实验装进 Linux network namespace。每个 namespace 有独立的接口、地址、路由和防火墙视图；veth 像一根虚拟网线，两端收到/发出的帧互相传递。

这一章讲：

- network namespace 隔离什么，为什么适合网络实验。
- 用 `ip netns` 创建 `left`、`router`、`right` 三台“虚拟主机”。
- 用两对 veth 连接两个网段，配置地址并启用回环和链路。
- 用 `ip route add/replace/del` 增加、修改和删除静态路由。
- 用 `ip -n`、`ip netns exec`、`ip route get` 验证，并按逆序清理。

本章只配置路由，不开启 router 的 IP 转发。因此先验证路由选择；第 69 章再开启转发，实现跨网段 ping 和 NAT。

## 开始之前

- 已完成第 67 章，理解直连、via 与最长前缀。
- 需要 root 和内核 network namespace/veth 支持。所有命令只使用 `ch68-left`、`ch68-router`、`ch68-right` 命名空间和 `ch68-*` 接口。
- **不得删改默认 namespace 的 eth0、默认路由、DNS、防火墙。** 每条修改命令都带 `ip -n ch68-*` 或 `ip netns exec ch68-*`。
- 写作沙箱不能把 `/proc/self/ns/net` 挂入教程 chroot，标准 `ip netns add` 实测报 `Cannot open init namespace`，因此三 namespace 组网与 ping ⚠ 未实机验证。
- 等价安全验证已完成：在一次性 `unshare --user --map-root-user --net` 网络 namespace 内成功创建 veth、配置 `10.68.1.0/24`、执行 route add/get/replace/del，进程结束后整个网络 namespace 自动销毁，宿主网络未改变。

---

## 68.1 namespace 隔离了什么

network namespace 有自己的：

- 网络接口（包括独立 lo）。
- IPv4/IPv6 地址和邻居表。
- 路由规则与路由表。
- 网络相关 sysctl。
- netfilter/nftables 规则、连接跟踪等网络状态。
- 端口空间：不同 namespace 可各自监听相同端口。

![默认网络和三个练习namespace相互隔离](images/ch68-01-namespace隔离.png)

*图 68-1　命名空间不是完整虚拟机，但有独立网络栈视图*

新 namespace 的 lo 默认 DOWN，除非手工启用。没有 veth 或其他接口连接时，它与外界完全隔离。

## 68.2 veth 是成对出现的虚拟网线

创建：

```bash
sudo ip link add ch68-left type veth peer name ch68-rleft
```

`ch68-left` 发出的帧从 `ch68-rleft` 收到，反之亦然。两端开始都在当前 namespace；用 `ip link set ... netns ...` 把端点分别移进去。

删除任意一端，整对 veth 都消失。因此清理时不需要在两端各删一次。

![两对veth把left-router-right连接成两个网段](images/ch68-02-实验拓扑.png)

*图 68-2　router 有两个接口，但本章尚未开启转发*

地址计划：

| namespace | 接口 | 地址 | 连接网段 |
|---|---|---|---|
| ch68-left | ch68-l | `10.68.1.2/24` | `10.68.1.0/24` |
| ch68-router | ch68-rl | `10.68.1.1/24` | 左网段 |
| ch68-router | ch68-rr | `10.68.2.1/24` | 右网段 |
| ch68-right | ch68-r | `10.68.2.2/24` | `10.68.2.0/24` |

使用 RFC 1918 私有地址；它们只存在于 namespace，不与宿主路由合并。

## 68.3 安全门：创建前检查名字

```bash
for ns in ch68-left ch68-router ch68-right; do
  sudo ip netns list | grep -qx "$ns" && {
    echo "已存在：$ns，停止，不接管未知实验" >&2
    exit 1
  }
done

for dev in ch68-left ch68-rleft ch68-rright ch68-right; do
  ip link show "$dev" >/dev/null 2>&1 && {
    echo "接口名已存在：$dev，停止" >&2
    exit 1
  }
done
```

不要为了让脚本继续就先删除同名对象。确认来源后再决定是否按本章清理流程处理。

## 68.4 创建三个 namespace

```bash
sudo ip netns add ch68-left
sudo ip netns add ch68-router
sudo ip netns add ch68-right
sudo ip netns list
```

预期看到三个名字。启用各自回环：

```bash
for ns in ch68-left ch68-router ch68-right; do
  sudo ip -n "$ns" link set lo up
done
```

`ip -n 名字` 是许多 ip 子命令的简写；需要运行 ping、sysctl 等普通程序时用：

```bash
sudo ip netns exec ch68-left 命令
```

## 68.5 创建两对 veth 并移动端点

```bash
sudo ip link add ch68-left type veth peer name ch68-rleft
sudo ip link add ch68-rright type veth peer name ch68-right

sudo ip link set ch68-left netns ch68-left
sudo ip link set ch68-rleft netns ch68-router
sudo ip link set ch68-rright netns ch68-router
sudo ip link set ch68-right netns ch68-right
```

接口移走后，默认 namespace 的 `ip link` 不再显示它；要在所属 namespace 查看：

```bash
sudo ip -n ch68-left -br link
sudo ip -n ch68-router -br link
sudo ip -n ch68-right -br link
```

为避免端点名与 namespace 名混淆，在内部改成短名：

```bash
sudo ip -n ch68-left link set ch68-left name ch68-l
sudo ip -n ch68-router link set ch68-rleft name ch68-rl
sudo ip -n ch68-router link set ch68-rright name ch68-rr
sudo ip -n ch68-right link set ch68-right name ch68-r
```

## 68.6 配置地址并启用接口

```bash
sudo ip -n ch68-left address add 10.68.1.2/24 dev ch68-l
sudo ip -n ch68-router address add 10.68.1.1/24 dev ch68-rl
sudo ip -n ch68-router address add 10.68.2.1/24 dev ch68-rr
sudo ip -n ch68-right address add 10.68.2.2/24 dev ch68-r

sudo ip -n ch68-left link set ch68-l up
sudo ip -n ch68-router link set ch68-rl up
sudo ip -n ch68-router link set ch68-rr up
sudo ip -n ch68-right link set ch68-r up
```

三方验证：

```bash
sudo ip -n ch68-left -br address
sudo ip -n ch68-router -br address
sudo ip -n ch68-right -br address
```

每个接口应 UP 且地址正确。此时内核自动生成直连路由：

```bash
sudo ip -n ch68-router route
```

预期：

```text
10.68.1.0/24 dev ch68-rl proto kernel scope link src 10.68.1.1
10.68.2.0/24 dev ch68-rr proto kernel scope link src 10.68.2.1
```

## 68.7 先验证各自直连链路

```bash
sudo ip netns exec ch68-left ping -c 2 -W 1 10.68.1.1
sudo ip netns exec ch68-right ping -c 2 -W 1 10.68.2.1
```

**看到什么算做对**：各发 2 个、收 2 个，0% 丢包。失败先查 veth 和地址，不要急着加静态路由。

left 暂时不知道 `10.68.2.0/24` 在哪里：

```bash
sudo ip -n ch68-left route get 10.68.2.2
```

预期 `Network is unreachable`。router 虽连两个网段，但 Linux 默认不会自动替别的主机转发，跨网段 ping 本章仍不作为成功标准。

## 68.8 添加静态路由

left 要去右网段，下一跳是同一左网段的 router `.1`：

```bash
sudo ip -n ch68-left route add \
  10.68.2.0/24 via 10.68.1.1 dev ch68-l
```

right 的回程路由：

```bash
sudo ip -n ch68-right route add \
  10.68.1.0/24 via 10.68.2.1 dev ch68-r
```

验证选路：

```bash
sudo ip -n ch68-left route get 10.68.2.2
sudo ip -n ch68-right route get 10.68.1.2
```

预期 left 结果包含：

```text
10.68.2.2 via 10.68.1.1 dev ch68-l src 10.68.1.2
```

![去程和回程都需要静态路由](images/ch68-03-双向路由.png)

*图 68-3　只给 left 加路由时，right 不知道响应该交给谁*

## 68.9 add、replace、change 和 del

| 命令 | 行为 |
|---|---|
| `route add` | 新增；完全冲突时失败，防止悄悄覆盖 |
| `route replace` | 存在则替换，不存在则新增 |
| `route change` | 只改已存在且能匹配的路由，不存在则失败 |
| `route del` | 删除匹配路由；条件越完整越安全 |

### 实测 add/get/replace/del

在一次性 unshare 网络 namespace 中创建 veth 和两个网关地址，实测：

```bash
ip route add 10.68.2.0/24 via 10.68.1.2 dev va metric 100
ip route get 10.68.2.9
```

输出：

```text
10.68.2.9 via 10.68.1.2 dev va src 10.68.1.1 uid 0
    cache
```

保持 metric=100，把下一跳替换成 `.3`：

```bash
ip route replace 10.68.2.0/24 via 10.68.1.3 dev va metric 100
ip route show 10.68.2.0/24
```

输出：

```text
10.68.2.0/24 via 10.68.1.3 dev va metric 100
```

删除：

```bash
ip route del 10.68.2.0/24 via 10.68.1.3 dev va metric 100
```

再次 show 无输出。

### 修改 metric 的陷阱

实测把同一路由 `replace ... metric 50` 时，metric 100 的旧路由仍保留，形成两个候选；因为不同 metric 可构成并存路由。不要假定 replace 会删除所有相同前缀。

要改 metric，安全做法是在本章 namespace 中：

```bash
sudo ip -n ch68-left route del 10.68.2.0/24 \
  via 10.68.1.1 dev ch68-l
sudo ip -n ch68-left route add 10.68.2.0/24 \
  via 10.68.1.1 dev ch68-l metric 50
sudo ip -n ch68-left route show 10.68.2.0/24
```

先记录原路由，删后立刻按新值添加；真实远程主机不要这样试验管理路由。

## 68.10 删除路由后的验收

练习修改完后可删除并重加：

```bash
sudo ip -n ch68-left route del 10.68.2.0/24 \
  via 10.68.1.1 dev ch68-l
sudo ip -n ch68-left route get 10.68.2.2
```

预期不可达。再恢复，为第 69 章概念衔接：

```bash
sudo ip -n ch68-left route add 10.68.2.0/24 \
  via 10.68.1.1 dev ch68-l
```

## 68.11 为什么此时跨网段仍可能不通

left 已知道把包交给 router；right 也有回程路由。但 router 作为普通 Linux 主机，`net.ipv4.ip_forward` 默认常为 0，会丢弃并非发给自己的包。

```bash
sudo ip netns exec ch68-router sysctl net.ipv4.ip_forward
```

本章保持 0。下一章只在 ch68-router（或重建的 ch69-router）中开启，不触碰宿主 sysctl。

## 68.12 逆序清理

namespace 是实验边界。删除它会删除内部接口和路由；veth 对端随之消失。

```bash
sudo ip netns del ch68-left
sudo ip netns del ch68-right
sudo ip netns del ch68-router
```

验收：

```bash
sudo ip netns list | grep 'ch68-' || echo 'ch68 namespace 已清理'
ip -br link | grep 'ch68-' || echo '默认 namespace 无 ch68 接口'
ip route | grep '10\.68\.' || echo '默认 namespace 无 ch68 路由'
```

![实验对象从路由到接口再到namespace逆序消失](images/ch68-04-安全清理.png)

*图 68-4　默认 namespace 始终不应出现 10.68 静态路由*

若 `ip netns del` 提示 busy，先查：

```bash
sudo ip netns pids ch68-left
```

正常结束其中确属实验的进程，再删除。不要用全局 pkill。

---

## ⚠ 常见问题

### 问题 1：ip netns add 报 Operation not permitted

**现象**：容器/沙箱内创建 namespace 失败。

**原因**：环境缺少 CAP_SYS_ADMIN、挂载传播或 `/proc/self/ns/net` 支持。

**处理步骤**：停止实验；记录原始错误；不要给容器 privileged 或修改宿主安全策略；改在自有 WSL/VM 中运行，或只阅读命令。

**怎样算处理好**：在授权环境创建隔离 namespace，或明确标记未执行且宿主未变。

**怎样预防**：先做能力检查，失败安全退出，不降级到宿主直接练习。

### 问题 2：移动 veth 后在 ip link 里找不到

**现象**：默认 namespace 不再显示接口。

**原因**：接口已属于目标 namespace，这是预期隔离。

**处理步骤**：用 `ip netns list`；`ip -n 名字 -br link`；核对移动时名称；不要重复创建同名接口。

**怎样算处理好**：在目标 namespace 找到 veth 端点和正确对端标记。

**怎样预防**：每一步移动后立即三方查看并记录。

### 问题 3：route add 报 Nexthop has invalid gateway

**现象**：内核拒绝下一跳。

**原因**：网关不在接口直连网段、接口没地址/未启用，或前缀写错。

**处理步骤**：看 `ip -n NS -br address`；计算网段；先 ping 同网段网关；改正确地址，不加 onlink 强行绕过。

**怎样算处理好**：下一跳由直连路由覆盖，route add 和 route get 正常。

**怎样预防**：先完成地址计划和直连 ping，再加静态路由。

### 问题 4：route replace 后出现两条相同前缀

**现象**：旧 metric 100 和新 metric 50 同时存在。

**原因**：不同 metric 的路由可并存，replace 的匹配并不等于“删除此前所有同前缀”。

**处理步骤**：完整 show；删除明确旧路由；添加目标路由；route get 验证。

**怎样算处理好**：表中只剩计划的候选，选路与预期一致。

**怎样预防**：每次修改后 show 精确前缀，不只看命令退出码。

### 问题 5：两边路由都有，跨网段 ping 仍失败

**现象**：left 和 right 的 route get 正确，却互 ping 不通。

**原因**：中间 router 未开启 IP forwarding，或防火墙阻止转发。

**处理步骤**：确认两段直连 ping；查 router 的 ip_forward；保持本章不改，进入第 69 章在 namespace 内开启；再查转发规则。

**怎样算处理好**：能明确失败发生在转发层，而不是继续乱加路由。

**怎样预防**：把“主机选路”和“路由器转发”分成两个验收阶段。

---

## 🎯 动手练习

### 练习 1：搭建三节点隔离拓扑

按本章创建 left-router-right，完成地址、接口和直连 ping，给两端添加双向静态路由，但保持 ip_forward=0。

**验收标准**：所有对象带 ch68 前缀；默认 namespace 地址/路由无变化；两个直连 ping 成功；route get 显示正确 via；跨网段未被错误宣称为已打通。

### 练习 2：增、改、删一条实验路由

在 left 对右网段执行 add、show/get、replace（保持同 metric 改回明确下一跳场景）和 del；最后恢复并清理整个实验。

**验收标准**：每次操作后都 show/get；能解释 metric 改变可能并存；清理后无 ch68 namespace、接口或宿主 10.68 路由；总运行小于 3 分钟。

卡住了看文末参考答案。

## 📌 一句话总结

network namespace 把接口和路由关在隔离网络栈里，veth 连接各栈；先验证直连，再双向添加静态路由，逐步 show/get，并以 namespace 删除完成安全清理。

## 参考资料

- [network_namespaces(7)](https://man7.org/linux/man-pages/man7/network_namespaces.7.html)
- [ip-netns(8)](https://man7.org/linux/man-pages/man8/ip-netns.8.html)
- [veth(4)](https://man7.org/linux/man-pages/man4/veth.4.html)
- [ip-route(8)](https://man7.org/linux/man-pages/man8/ip-route.8.html)

## 下一章

第 69 章在隔离路由器 namespace 中开启 `ip_forward`，让两个网段真正互通，再增加第三个“外部”namespace 演示 NAT masquerade。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->



































## 参考答案

### 练习 1

按 68.4–68.8 执行。关键验收：

```bash
sudo ip -n ch68-left route get 10.68.2.2
sudo ip -n ch68-right route get 10.68.1.2
sudo ip netns exec ch68-router sysctl net.ipv4.ip_forward
```

最后一条保持 `net.ipv4.ip_forward = 0`。

### 练习 2

```bash
sudo ip -n ch68-left route show 10.68.2.0/24
sudo ip -n ch68-left route del 10.68.2.0/24 via 10.68.1.1 dev ch68-l
sudo ip -n ch68-left route add 10.68.2.0/24 via 10.68.1.1 dev ch68-l metric 50
sudo ip -n ch68-left route get 10.68.2.2
sudo ip -n ch68-left route del 10.68.2.0/24 via 10.68.1.1 dev ch68-l metric 50
sudo ip netns del ch68-left
sudo ip netns del ch68-right
sudo ip netns del ch68-router
```

清理后运行 68.12 的三条验收命令；任何残留都先识别归属，不删除非本章对象。
