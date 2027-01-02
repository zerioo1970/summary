#!/bin/bash
# 在隔离实例的 --skip-grant-tables 模式验证重置 SQL；不操作系统服务
set -u
MYSQL="$MYSQL_BIN"
SOCK=/projects/sandbox/.tools/run/mysql.sock
"$MYSQL" -uroot -S "$SOCK" --table -e "SELECT VERSION() AS version; SELECT user,host,plugin FROM mysql.user WHERE user='root' ORDER BY host; FLUSH PRIVILEGES; ALTER USER 'root'@'localhost' IDENTIFIED BY 'Recovered#40Pass';"
printf '\n[新密码通过本地 socket 登录]\n'
MYSQL_PWD='Recovered#40Pass' "$MYSQL" -uroot -S "$SOCK" --table -e "SELECT CURRENT_USER() AS recovered_account; ALTER USER 'root'@'localhost' IDENTIFIED BY 'Root#2026';"
