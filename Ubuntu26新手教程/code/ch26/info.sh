#!/bin/bash
# info.sh：显示一个文件的行数和大小
# 用法：./info.sh 文件
file=${1:?用法：./info.sh 文件}
echo "文件：$file"
echo "行数：$(wc -l < "$file")"
echo "字节：$(wc -c < "$file")"
