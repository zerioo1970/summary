#!/bin/bash
# ~/scripts/backup-conf.sh：改配置文件之前，先给它做一份带日期时间的备份
# 用法：backup-conf.sh 文件路径
# 例子：backup-conf.sh ~/practice/site/app.conf

# 任何一条命令出错就停止；用到没赋值的变量也算出错；管道里任何一段出错也算出错
set -euo pipefail

# 没给参数时，提示用法并以退出码 1 结束
if [ $# -ne 1 ]; then
    echo "用法：$0 文件路径" >&2
    exit 1
fi

file="$1"

# 文件不存在就不备份，免得生成一个空的"备份"
if [ ! -f "$file" ]; then
    echo "错误：文件不存在：$file" >&2
    exit 2
fi

# 备份文件名：原文件名.bak.年月日-时分秒，例如 app.conf.bak.20261130-191530
stamp=$(date '+%Y%m%d-%H%M%S')
backup="${file}.bak.${stamp}"

# -a 保留原文件的时间和权限（第 2-2 章）
cp -a "$file" "$backup"
echo "已备份：$file -> $backup"
