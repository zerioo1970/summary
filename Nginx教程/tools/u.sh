#!/bin/bash
# 在 Ubuntu 26.04.1 根文件系统里逐行执行命令文件，输出 "$ 命令" + 结果（以 root 身份）。
#   bash tools/u.sh cmds.txt          独立网络（只有 lo），防火墙、端口类示例都用它
#   NET=1 bash tools/u.sh cmds.txt    使用宿主机网络（apt 下载时用）
# 以 # 开头的行照常执行但不显示（准备、清理）。所有命令在同一个 bash 里执行，结束时后台进程随之结束。
D=$(cd "$(dirname "$0")" && pwd)
R=${UROOT:-/projects/sandbox/.tools/u2604}
cp "$1" "$R/opt/cmds.txt"
LOOP='while IFS= read -r line <&3; do [ -z "$line" ] && continue; [[ "$line" == "#"* ]] && { eval "${line:1}" >/dev/null 2>&1; continue; }; printf "\$ %s\n" "$line"; eval "$line"; printf "\n"; done 3< /opt/cmds.txt'
F=""; [ -n "$NET" ] && F="--net"
python3 "$D/ns.py" $F -- /usr/bin/bash -c "ip link set lo up 2>/dev/null; cd /root; $LOOP" < /dev/null 2>&1
