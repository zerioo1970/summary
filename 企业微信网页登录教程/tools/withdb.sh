#!/bin/bash
# 用法：withdb.sh 主机上的测试脚本 —— 先在 bwrap 里启动 SQL Server，就绪后在主机执行脚本，最后关闭
F=/projects/sandbox/.tools/mssql/flag; rm -f $F.ready; touch $F
/projects/sandbox/.tools/mssql/run.sh 'for s in ${INIT_SQL:-}; do sqlcmd -S 127.0.0.1 -U sa -P "Sa#WeCom2026" -C -b -i $s; done > /projects/sandbox/.tools/mssql/init.out 2>&1; touch '$F'.ready; while [ -e '$F' ]; do sleep 0.5; done' > /projects/sandbox/.tools/mssql/db.out 2>&1 &
D=$!
for i in $(seq 1 120); do [ -e $F.ready ] && break; kill -0 $D 2>/dev/null || break; sleep 1; done
[ -e $F.ready ] || { echo "数据库没启动"; cat /projects/sandbox/.tools/mssql/db.out; exit 1; }
bash "$@"; R=$?
rm -f $F; wait $D; exit $R
