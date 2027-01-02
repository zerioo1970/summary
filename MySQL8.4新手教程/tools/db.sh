#!/bin/bash
# 在写作环境里启动 MySQL 8.4.13，运行一个或多个会话文件，然后关闭服务器。
# 用法：tools/db.sh tools/ch04/s1.txt [更多文件]
# 会话文件的格式见 tools/sess.py。后台进程在两次工具调用之间会被回收，所以启动、运行、关闭要在同一条命令里完成。
set -e
T=/projects/sandbox/.tools; M=$T/mysql84; D=${DATADIR:-$T/data84}; RUN=$T/run
export LD_LIBRARY_PATH=$T/lib
# 读者的电脑在中国，系统时区是北京时间；写作环境默认是 UTC
export TZ=Asia/Shanghai
mkdir -p $RUN
if [ ! -d "$D" ]; then
  $M/bin/mysqld --no-defaults --user=root --basedir=$M --datadir=$D --initialize-insecure --log-error=$RUN/init.err
  NEWDB=1
fi
$M/bin/mysqld --no-defaults --user=root --basedir=$M --datadir=$D --port=3306 --bind-address=127.0.0.1 \
  --socket=$RUN/mysql.sock --mysqlx=OFF --log-error=$RUN/error.log --pid-file=$RUN/mysqld.pid $EXTRA &
PID=$!
for i in $(seq 60); do [ -S $RUN/mysql.sock ] && break; sleep 0.5; done
if [ -n "$NEWDB" ]; then
  # 和读者电脑一致：root 有密码（第 2 章安装时设置的 Root#2026）
  $M/bin/mysql -uroot -S $RUN/mysql.sock -e "ALTER USER 'root'@'localhost' IDENTIFIED BY 'Root#2026'; CREATE USER 'root'@'127.0.0.1' IDENTIFIED BY 'Root#2026'; GRANT ALL ON *.* TO 'root'@'127.0.0.1' WITH GRANT OPTION;"
fi
rc=0
for f in "$@"; do python3 "$(dirname "$0")/sess.py" "$f" || rc=$?; done
$M/bin/mysqladmin -uroot -pRoot#2026 -S $RUN/mysql.sock shutdown 2>/dev/null || kill $PID
wait $PID 2>/dev/null || true
exit $rc
