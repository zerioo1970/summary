#!/bin/bash
# waitfile.sh：每秒检查一次，等到文件出现为止
f=${1:?用法：./waitfile.sh 文件}
while [ ! -e "$f" ]; do
    echo "等待 $f ……"
    sleep 1
done
echo "$f 出现了"
