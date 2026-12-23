#!/bin/bash
# 用法：run.sh '容器内要执行的命令'（SQL Server 启动后执行，结束时 SHUTDOWN）
R=/projects/sandbox/.tools/mssql/rootfs
mkdir -p $R/var/opt/mssql $R/work
exec /usr/libexec/bwrap/bwrap --unshare-user --uid 0 --gid 0 --bind $R / --dev /dev --bind /proc /proc --tmpfs /tmp \
  --bind /projects/sandbox /projects/sandbox --ro-bind /etc/resolv.conf /etc/resolv.conf \
  --setenv ACCEPT_EULA Y --setenv MSSQL_SA_PASSWORD 'Sa#WeCom2026' --setenv MSSQL_PID Developer --setenv PATH /usr/sbin:/usr/bin:/sbin:/bin:/opt/mssql-tools18/bin \
  --setenv HOME /root -- /bin/bash -c '
/opt/mssql/bin/sqlservr > /tmp/sql.log 2>&1 &
P=$!
for i in $(seq 1 90); do grep -q "ready for client connections" /tmp/sql.log && break; kill -0 $P 2>/dev/null || break; sleep 1; done
grep -q "ready for client connections" /tmp/sql.log || { echo "SQL Server 没启动"; tail -20 /tmp/sql.log; kill $P; exit 1; }
'"$1"'
sqlcmd -S localhost -U sa -P "Sa#WeCom2026" -C -Q "SHUTDOWN WITH NOWAIT" >/dev/null 2>&1
wait $P 2>/dev/null'
