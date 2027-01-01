#!/bin/bash
# 在临时 MySQL 8.4.13 实例验证账号、密码修改和删除
set -u
MYSQL="$MYSQL_BIN"
ROOT=(-uroot -pRoot#2026 -h127.0.0.1 --table)
SQL=/projects/sandbox/summary/MySQL8.4新手教程/code/ch40/accounts.sql
"$MYSQL" "${ROOT[@]}" -e "SELECT VERSION() AS version, @@authentication_policy AS authentication_policy; SOURCE $SQL"
printf '\n[127.0.0.1 使用 Tcp#40Pass]\n'
MYSQL_PWD='Tcp#40Pass' "$MYSQL" -uchapter40 -h127.0.0.1 --table -e "SELECT USER() AS login_identity, CURRENT_USER() AS matched_account;"
printf '\n[127.0.0.1 错用 Local#40Pass]\n'
MYSQL_PWD='Local#40Pass' "$MYSQL" -uchapter40 -h127.0.0.1 -e "SELECT 1" 2>&1 || true
printf '\n[已删除 temporary40 后连接]\n'
MYSQL_PWD='New#40Pass' "$MYSQL" -utemporary40 -S /projects/sandbox/.tools/run/mysql.sock -e "SELECT 1" 2>&1 || true
printf '\n[root 修改密码、重连、恢复]\n'
"$MYSQL" "${ROOT[@]}" -e "ALTER USER 'root'@'127.0.0.1' IDENTIFIED BY 'Reset#40Pass';"
MYSQL_PWD='Reset#40Pass' "$MYSQL" -uroot -h127.0.0.1 --table -e "SELECT CURRENT_USER() AS reset_login; ALTER USER 'root'@'127.0.0.1' IDENTIFIED BY 'Root#2026';"
MYSQL_PWD='Root#2026' "$MYSQL" -uroot -h127.0.0.1 --table -e "SELECT CURRENT_USER() AS restored_login; DROP USER 'chapter40'@'localhost','chapter40'@'127.0.0.1';"
