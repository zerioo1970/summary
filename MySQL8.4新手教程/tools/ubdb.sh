#!/bin/bash
# 在 Ubuntu 26.04 根文件系统里启动 apt 装好的 mysqld（用 /etc/mysql 的配置），运行会话文件，然后关闭。
# 用法：tools/ubdb.sh tools/ch03/s1.txt ...（会话文件格式见 sess.py，命令提示符显示为 ubuntu@web01:~$）
D=$(cd "$(dirname "$0")" && pwd)
$D/cr.sh 'mkdir -p /var/run/mysqld /var/log/mysql; rm -f /var/run/mysqld/*; /usr/sbin/mysqld > /dev/null 2>&1 &
for i in $(seq 60); do [ -S /var/run/mysqld/mysqld.sock ] && break; sleep 0.5; done; echo started'
rc=0
for f in "$@"; do UB=1 python3 $D/sess.py "$f" || rc=$?; done
$D/cr.sh 'mysqladmin shutdown; sleep 2'
exit $rc
