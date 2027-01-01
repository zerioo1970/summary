#!/bin/bash
# 在本机 TCP 上模拟来源账号匹配；服务网络和防火墙不在此脚本修改
set -u
M="$MYSQL_BIN"; S=/projects/sandbox/.tools/run/mysql.sock
printf '[环境]\n'; MYSQL_PWD='Root#2026' "$M" -uroot -S "$S" --table -e "SELECT VERSION() AS version, @@bind_address AS bind_address, @@port AS port, @@skip_name_resolve AS skip_name_resolve;"
printf '\n[没有任何账号允许 127.0.0.1，复现 1130]\n'
MYSQL_PWD='Root#2026' "$M" -uroot -S "$S" -e "DROP USER IF EXISTS 'root'@'127.0.0.1'; DROP USER IF EXISTS 'remote42'@'127.0.0.1';"
MYSQL_PWD='Remote#42Pass' "$M" -uremote42 -h127.0.0.1 -e 'SELECT 1' 2>&1 || true
printf '\n[创建精确来源账号后]\n'
MYSQL_PWD='Root#2026' "$M" -uroot -S "$S" -e "CREATE USER 'remote42'@'127.0.0.1' IDENTIFIED BY 'Remote#42Pass'; GRANT SELECT ON performance_schema.* TO 'remote42'@'127.0.0.1';"
MYSQL_PWD='Remote#42Pass' "$M" -uremote42 -h127.0.0.1 --table -e "SELECT USER() AS login_identity,CURRENT_USER() AS matched_account;"
printf '\n[连接未监听端口 3307，复现 2003]\n'
MYSQL_PWD='Remote#42Pass' "$M" --connect-timeout=2 -uremote42 -h127.0.0.1 -P3307 -e 'SELECT 1' 2>&1 || true
MYSQL_PWD='Root#2026' "$M" -uroot -S "$S" -e "DROP USER 'remote42'@'127.0.0.1'; CREATE USER 'root'@'127.0.0.1' IDENTIFIED BY 'Root#2026'; GRANT ALL ON *.* TO 'root'@'127.0.0.1' WITH GRANT OPTION;"
