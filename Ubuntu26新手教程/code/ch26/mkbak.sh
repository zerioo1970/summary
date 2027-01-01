#!/bin/bash
# mkbak.sh：给一个或多个文件各做一份带日期的备份
# 用法：./mkbak.sh 文件1 [文件2 ...]
: "${1:?用法：./mkbak.sh 文件1 [文件2 ...]}"
day=$(date +%F)
for f in "$@"; do
    cp -v "$f" "$f.$day.bak"
done
echo "共备份 $# 个文件"
