#!/bin/bash
# ~/scripts/top-ip.sh：统计访问日志里请求次数最多的前 N 个 IP
# 用法：top-ip.sh 日志文件 [N]，N 不写时为 3
set -euo pipefail

if [ $# -lt 1 ]; then
    echo "用法：$0 日志文件 [N]" >&2
    exit 1
fi

log="$1"
n="${2:-3}"

if [ ! -f "$log" ]; then
    echo "错误：日志文件不存在：$log" >&2
    exit 2
fi

echo "$log 共 $(wc -l < "$log") 条请求，访问最多的前 $n 个 IP："
awk '{print $1}' "$log" | sort | uniq -c | sort -rn | head -n "$n"
