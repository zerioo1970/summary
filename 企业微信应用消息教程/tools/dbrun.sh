#!/usr/bin/env bash
# 用法：SQL="脚本1.sql 脚本2.sql" AFTER="SELECT ..." tools/dbrun.sh <项目目录> [sed 脚本] [-- 程序参数...]
#   启动 SQL Server 2022（沙箱里用 bwrap 运行，见 /projects/sandbox/.tools/mssql/run.sh），
#   删除并重建库 WeComDemo，依次执行 $SQL 里的脚本，再用 tools/run.sh 运行项目（连模拟接口），
#   最后执行 $AFTER 里的查询（可选），停止 SQL Server。
#   程序里的连接串 Server=.;…Integrated Security=True… 会被换成沙箱里的 SQL 登录（sa）。
#   同一时间只能有一个 SQL Server，用 flock 排队。
#   其余环境变量（PORT、SHOWMOCK、STDIN、PRE、MOCK_*、REAL）原样传给 run.sh。
#   DBONLY=1   不运行项目，只执行 $SQL 和 $AFTER（检查建表脚本、查询语句）。
set -u
here=$(cd "$(dirname "$0")" && pwd)
M=/projects/sandbox/.tools/mssql
proj=${1:-}
[ $# -ge 1 ] && shift
sedf=""
if [ $# -ge 1 ] && [ "$1" != "--" ]; then sedf=$1; shift; fi
[ $# -ge 1 ] && [ "$1" = "--" ] && shift
conn_sed=$(mktemp /projects/sandbox/.tools/work/connsed.XXXX)
cat > "$conn_sed" <<'EOF'
s#Server=\.;Database=WeComDemo;Integrated Security=True;TrustServerCertificate=True;#Server=127.0.0.1;Database=WeComDemo;User Id=sa;Password=Sa\#WeCom2026;TrustServerCertificate=True;#g
EOF
[ -n "$sedf" ] && cat "$sedf" >> "$conn_sed"
abs() { (cd "$(dirname "$1")" && echo "$(pwd)/$(basename "$1")"); }
sqls=""
for f in ${SQL:-}; do sqls="$sqls $(abs "$f")"; done
export conn_sed proj sqls here M
exec 9>/projects/sandbox/.tools/mssql/lock
flock 9
"$M/run.sh" bash -c '
  q() { "$M/sqlcmd.sh" -b "$@"; }
  q -Q "IF DB_ID(N'"'"'WeComDemo'"'"') IS NOT NULL BEGIN ALTER DATABASE WeComDemo SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE WeComDemo; END" >/dev/null
  rm -f /projects/sandbox/.tools/mssql/data/data/WeComDemo*
  q -Q "CREATE DATABASE WeComDemo" >/dev/null || { echo "[db] 重建库失败"; exit 1; }
  for f in $sqls; do
    echo "[db] 执行 $(basename "$f")"
    cp "$f" /projects/sandbox/.tools/mssql/cur.sql
    (cd /projects/sandbox/.tools/mssql && "$M/sqlcmd.sh" -b -d WeComDemo -i /work/cur.sql) || echo "[db] 脚本出错"
  done
  if [ "${DBONLY:-0}" != 1 ] && [ -n "$proj" ]; then
    "$here/run.sh" "$proj" "$conn_sed" -- "$@"
  fi
  if [ -n "${AFTER:-}" ]; then
    echo "--- AFTER"
    (cd /projects/sandbox/.tools/mssql && "$M/sqlcmd.sh" -d WeComDemo -W -s "|" -Q "SET NOCOUNT ON; $AFTER")
  fi
' -- "$@"
rm -f "$conn_sed"
