#!/bin/bash
# root session: prints commands as "ubuntu@web01:~$ sudo CMD" (lines starting with '!' printed without sudo)
sudo(){ "$@"; }
export PAGER=cat
export TZ=Asia/Shanghai COLUMNS=100; cd /home/ubuntu
while IFS= read -r line; do
  [ -z "$line" ] && continue
  if [[ "$line" == "#"* ]]; then echo; echo "$line"; continue; fi
  d=${PWD/#\/home\/ubuntu/\~}
  if [[ "$line" == "!"* ]]; then line=${line:1}; echo "ubuntu@web01:$d\$ $line"; else echo "ubuntu@web01:$d\$ sudo $line"; fi
  eval "$line" 2>&1 </dev/null
  echo "[rc=$?]"
done < "$1"
