#!/bin/bash
# backup.sh：把 ~/ch25 里的脚本备份到一个带日期的目录
dir=~/ch25/bak-$(date +%F)
mkdir -p "$dir"
cp ~/ch25/*.sh "$dir"
echo "已备份到 $dir："
ls "$dir"
