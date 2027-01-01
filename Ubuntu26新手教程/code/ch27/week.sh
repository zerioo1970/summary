#!/bin/bash
# week.sh：判断今天是工作日还是周末
# 用法：./week.sh [星期几的数字 1-7，默认今天]
day=${1:-$(date +%u)}
case "$day" in
    [1-5]) echo "星期 $day，工作日" ;;
    6|7)   echo "星期 $day，周末" ;;
    *)     echo "不认识的数字：$day"; exit 1 ;;
esac
