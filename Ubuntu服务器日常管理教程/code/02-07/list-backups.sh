#!/bin/bash
# ~/scripts/list-backups.sh：列出某个目录下所有 .bak 备份文件，并统计个数
set -euo pipefail

dir="${1:-$HOME/practice}"   # 不给参数时，默认看 ~/practice
count=0

for f in "$dir"/*.bak*; do
    # 一个都没匹配上时，"$dir"/*.bak* 会原样留下，用 -e 判断它是否真的存在
    [ -e "$f" ] || continue
    echo "备份：$f"
    count=$((count + 1))
done

echo "共 $count 个备份"
