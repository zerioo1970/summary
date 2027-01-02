#!/bin/bash
# check.sh：检查一个路径是文件、目录还是不存在
# 用法：./check.sh 路径
p=${1:?用法：./check.sh 路径}
if [ -f "$p" ]; then
    echo "$p 是一个文件，有 $(wc -l < "$p") 行"
elif [ -d "$p" ]; then
    echo "$p 是一个目录，里面有 $(ls "$p" | wc -l) 项"
else
    echo "$p 不存在"
    exit 1
fi
