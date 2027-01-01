#!/bin/bash
# 在写作环境里启动 MySQL 8.4.13，依次运行参数里的文件，然后关闭服务器。
#   *.txt  会话文件，用 sess.py 在伪终端里逐行输入给 mysql 客户端（格式见 sess.py）
#   *.sh   普通 bash 脚本（cs.sh 用它运行编译好的 C# 程序）
# 用法：bash tools/db.sh tools/ch02/s1.txt [更多文件]
# 后台进程在两次工具调用之间会被回收，所以启动、运行、关闭要在同一条命令里完成。
# 数据目录 .tools/data84 会保留，第一次运行时初始化，root 密码设为 Root#2026（和第 2 章读者设置的一致）。
set -e
T=/projects/sandbox/.tools; M=$T/mysql84; D=${DATADIR:-$T/data84}; RUN=$T/run
export LD_LIBRARY_PATH=$T/lib TZ=Asia/Shanghai
mkdir -p $RUN
if [ ! -d "$D" ]; then
  $M/bin/mysqld --no-defaults --user=root --basedir=$M --datadir=$D --initialize-insecure --log-error=$RUN/init.err
  NEWDB=1
fi
rm -f $RUN/mysql.sock
$M/bin/mysqld --no-defaults --user=root --basedir=$M --datadir=$D --port=3306 --bind-address=127.0.0.1 \
  --socket=$RUN/mysql.sock --mysqlx=OFF --log-error=$RUN/error.log --pid-file=$RUN/mysqld.pid $EXTRA &
PID=$!
for i in $(seq 60); do [ -S $RUN/mysql.sock ] && break; sleep 0.5; done
if [ -n "$NEWDB" ]; then
  $M/bin/mysql -uroot -S $RUN/mysql.sock -e "ALTER USER 'root'@'localhost' IDENTIFIED BY 'Root#2026'; CREATE USER 'root'@'127.0.0.1' IDENTIFIED BY 'Root#2026'; GRANT ALL ON *.* TO 'root'@'127.0.0.1' WITH GRANT OPTION;"
fi
rc=0
for f in "$@"; do
  case "$f" in
    *.sh) bash "$f" || rc=$? ;;
    *) python3 "$(dirname "$0")/sess.py" "$f" || rc=$? ;;
  esac
done
$M/bin/mysqladmin -uroot -pRoot#2026 -S $RUN/mysql.sock shutdown 2>/dev/null || kill $PID
wait $PID 2>/dev/null || true
exit $rc
