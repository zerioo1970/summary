#!/bin/bash
# 为双连接驱动脚本启动临时 MySQL；用法：tools/mysql_driver.sh python3 tools/ch34/driver.py
set -e
T=/projects/sandbox/.tools; M=$T/mysql84; D=${DATADIR:-$T/data84}; RUN=$T/run
export LD_LIBRARY_PATH=$T/lib TZ=Asia/Shanghai MYSQL_BIN=$M/bin/mysql MYSQL_PWD='Root#2026'
mkdir -p "$RUN"
$M/bin/mysqld --no-defaults --user=root --basedir=$M --datadir=$D --port=3306 --bind-address=127.0.0.1 \
  --socket=$RUN/mysql.sock --mysqlx=OFF --log-error=$RUN/error.log --pid-file=$RUN/mysqld.pid $EXTRA &
PID=$!
trap '$M/bin/mysqladmin -uroot -pRoot#2026 -S "$RUN/mysql.sock" shutdown >/dev/null 2>&1 || kill "$PID" 2>/dev/null || true; wait "$PID" 2>/dev/null || true' EXIT
for i in $(seq 60); do
  if $M/bin/mysqladmin -uroot -pRoot#2026 -h127.0.0.1 ping >/dev/null 2>&1; then break; fi
  sleep 0.5
done
"$@"
