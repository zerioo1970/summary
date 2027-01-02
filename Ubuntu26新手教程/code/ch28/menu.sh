#!/bin/bash
# menu.sh：一直显示菜单，直到输入 q
while true; do
    read -r -p "输入 1 看日期，2 看目录，q 退出：" c
    case "$c" in
        1) date +%F ;;
        2) pwd ;;
        q) break ;;
        *) echo "不认识：$c" ;;
    esac
done
echo "再见"
