#!/bin/bash
# week.sh：练习 1，用数组把数字 1-7 换成星期名
names=(星期一 星期二 星期三 星期四 星期五 星期六 星期日)
day=${1:-$(date +%u)}
echo "${names[day-1]}"
echo "一周共 ${#names[@]} 天：${names[*]}"
