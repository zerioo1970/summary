#!/bin/bash
# sysinfo.sh：显示这台电脑的基本信息
# 用法：./sysinfo.sh

echo "===== 系统信息 ====="
echo "主机名：$(hostname)"
echo "系统版本：$(grep PRETTY_NAME /etc/os-release | cut -d'"' -f2)"
echo "内核版本：$(uname -r)"
echo "当前用户：$USER"
echo "当前时间：$(date '+%F %T')"

# 根目录用了百分之几：df 的第 2 行、第 5 列
echo "根目录已用：$(df -h / | awk 'NR == 2 {print $5}')"
echo "家目录文件数：$(find ~ -type f | wc -l)"
