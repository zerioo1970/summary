#!/bin/bash
# rs.sh 清单 [net]：以 root 逐行执行；打印成 ubuntu@web01:~$ sudo 命令（! 开头不加 sudo，# 开头静默执行）
[ "$2" = net ] && . /opt/t/net.sh
sudo(){ "$@"; }; export -f sudo 2>/dev/null
export PAGER=cat SYSTEMD_PAGER=cat TZ=Asia/Shanghai COLUMNS=100
cd /home/ubuntu
while IFS= read -r line; do
  [ -z "$line" ] && continue
  if [[ "$line" == "#"* ]]; then eval "${line:1}" >/dev/null 2>&1; continue; fi
  d=${PWD/#\/home\/ubuntu/\~}
  if [[ "$line" == "!"* ]]; then line=${line:1}; echo "ubuntu@web01:$d\$ $line"; else echo "ubuntu@web01:$d\$ sudo $line"; fi
  eval "$line" 2>&1 </dev/null
  rc=$?; [ $rc -ne 0 ] && echo "[rc=$rc]"
done < "$1"
