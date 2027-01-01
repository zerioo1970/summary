#!/bin/bash
# safebak.sh：备份一个文件，备份已存在时先问要不要覆盖
# 用法：./safebak.sh 文件
f=${1:?用法：./safebak.sh 文件}
if [ ! -f "$f" ]; then
    echo "找不到文件：$f"
    exit 1
fi
if [ -e "$f.bak" ]; then
    read -r -p "$f.bak 已存在，覆盖吗？(y/n) " answer
    case "$answer" in
        y|Y) ;;
        *) echo "已取消"; exit 0 ;;
    esac
fi
cp "$f" "$f.bak"
echo "已备份到 $f.bak"
