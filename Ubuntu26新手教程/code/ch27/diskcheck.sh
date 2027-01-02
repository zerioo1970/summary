#!/bin/bash
# diskcheck.sh：根目录用量超过阈值就报警
# 用法：./diskcheck.sh [阈值，默认 80]
limit=${1:-80}
used=$(df / | awk 'NR == 2 {print $5}' | tr -d '%')
if (( used >= limit )); then
    echo "警告：根目录已用 ${used}%，超过 ${limit}%"
    exit 1
else
    echo "正常：根目录已用 ${used}%，阈值 ${limit}%"
fi
