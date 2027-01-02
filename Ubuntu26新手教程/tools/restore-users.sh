#!/bin/bash
# 把 u2604 的账号文件恢复成 work/etcbak 里的原样，删掉练习时建的家目录（只保留 zhang）
T=/projects/sandbox/.tools
cp -a $T/work/etcbak/{passwd,group,shadow,gshadow,subuid,subgid} $T/u2604/etc/
rm -f $T/u2604/etc/{passwd,group,shadow,gshadow,subuid,subgid}-.lock 2>/dev/null
for d in $T/u2604/home/*; do [ "$(basename "$d")" = zhang ] || rm -rf "$d"; done
