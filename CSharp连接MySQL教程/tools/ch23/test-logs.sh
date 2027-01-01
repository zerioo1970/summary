#!/bin/bash
set -e
M=/projects/sandbox/.tools/mysql84
RUN=/projects/sandbox/.tools/run
MYSQL="$M/bin/mysql -uroot -pRoot#2026 -S $RUN/mysql.sock"
cleanup() {
  $MYSQL -e "SET GLOBAL general_log=OFF; SET GLOBAL slow_query_log=OFF;" >/dev/null 2>&1 || true
}
trap cleanup EXIT
$MYSQL -e "SET GLOBAL general_log=OFF; SET GLOBAL slow_query_log=OFF; SET GLOBAL log_output='TABLE'; TRUNCATE TABLE mysql.general_log; TRUNCATE TABLE mysql.slow_log; SET GLOBAL long_query_time=0.1; SET GLOBAL general_log=ON; SET GLOBAL slow_query_log=ON;"
cd /projects/sandbox/.tools/cs/Ch23Diagnostics/out
dotnet Ch23Diagnostics.dll >/tmp/ch23-program-output.txt
$MYSQL -e "SET GLOBAL general_log=OFF; SET GLOBAL slow_query_log=OFF;"
echo '[程序输出]'
cat /tmp/ch23-program-output.txt
echo '[general_log 中的参数化查询]'
$MYSQL --batch --raw -e "SELECT command_type, argument FROM mysql.general_log WHERE user_host LIKE 'app_invoice%' AND argument LIKE 'SELECT COUNT(*) FROM input_invoice WHERE submit_by%' ORDER BY event_time;"
echo '[slow_log 中的慢查询]'
$MYSQL --batch --raw -e "SELECT query_time, sql_text FROM mysql.slow_log WHERE sql_text LIKE 'SELECT SLEEP%' ORDER BY start_time;"
