#!/bin/bash
# usage: sess.sh cmdfile  -- runs each line as user shell, printing prompt like ubuntu@web01:~$
export TZ=Asia/Shanghai COLUMNS=80
shopt -s expand_aliases; alias ls='ls --color=never'
while IFS= read -r line; do
  [ -z "$line" ] && continue
  if [[ "$line" == "#"* ]]; then echo; echo "$line"; continue; fi
  d=${PWD/#$HOME/\~}
  echo "ubuntu@web01:$d\$ $line"
  eval "$line" 2>&1 </dev/null
  echo "[rc=$?]"
done < "$1"
