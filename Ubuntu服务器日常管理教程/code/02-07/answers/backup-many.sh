#!/bin/bash
# ~/scripts/backup-many.sh：一次备份多个配置文件
# 用法：backup-many.sh 文件1 [文件2 ...]
set -euo pipefail

if [ $# -eq 0 ]; then
    echo "用法：$0 文件1 [文件2 ...]" >&2
    exit 1
fi

stamp=$(date '+%Y%m%d-%H%M%S')
ok=0
fail=0

# "$@" 是全部参数，每个参数单独一项，带空格的文件名也不会被拆开
for file in "$@"; do
    if [ -f "$file" ]; then
        cp -a "$file" "${file}.bak.${stamp}"
        echo "已备份：$file"
        ok=$((ok + 1))
    else
        echo "跳过（不存在）：$file" >&2
        fail=$((fail + 1))
    fi
done

echo "完成：成功 $ok 个，跳过 $fail 个"
# 有文件被跳过时，退出码为 2，方便调用它的人判断
[ "$fail" -eq 0 ] || exit 2
