#!/bin/bash
# 真实执行：全量备份 + binlog 恢复到误删前位置
set -euo pipefail
M="$MYSQL_BIN"; DIR="$(dirname "$M")"; D="$DIR/mysqldump"; B="$DIR/mysqlbinlog"
H=(-uroot -pRoot#2026 -h127.0.0.1); OUT=/tmp/ch45-pitr; rm -rf "$OUT"; mkdir -p "$OUT"
"$M" "${H[@]}" -e "SOURCE /projects/sandbox/summary/MySQL8.4新手教程/code/ch45/setup.sql"
printf '[binlog 设置]\n'; "$M" "${H[@]}" --table -e "SELECT VERSION() version,@@log_bin log_bin,@@binlog_format binlog_format,@@binlog_expire_logs_seconds expire_seconds;"
printf '最近四个 binlog：\n'; "$M" "${H[@]}" -e "SHOW BINARY LOGS" | tail -4
"$D" "${H[@]}" --single-transaction --source-data=2 --flush-logs --databases ch45_live > "$OUT/base.sql"
COORD=$(grep -m1 'CHANGE REPLICATION SOURCE TO' "$OUT/base.sql")
FILE=$(printf '%s' "$COORD" | sed -n "s/.*SOURCE_LOG_FILE='\([^']*\)'.*/\1/p")
START=$(printf '%s' "$COORD" | sed -n 's/.*SOURCE_LOG_POS=\([0-9]*\).*/\1/p')
printf '\n[备份记录的起点]\n%s\n' "$COORD"
"$M" "${H[@]}" -e "INSERT INTO ch45_live.product VALUES(3,'体温计',500.00); UPDATE ch45_live.product SET price=1100 WHERE id=1;"
STATUS=$("$M" "${H[@]}" -Nse 'SHOW BINARY LOG STATUS')
STOP=$(printf '%s' "$STATUS" | awk '{print $2}')
printf '误删前停止点: %s:%s\n' "$FILE" "$STOP"
"$M" "${H[@]}" -e "DELETE FROM ch45_live.product; INSERT INTO ch45_live.product VALUES(4,'误删后数据',999.00);"
printf '\n[事故后现场]\n'; "$M" "${H[@]}" --table -e 'SELECT * FROM ch45_live.product;'
BINPATH=/projects/sandbox/.tools/data84/$FILE
"$B" --base64-output=DECODE-ROWS -vv "$BINPATH" > "$OUT/binlog-readable.txt"
printf '\n[binlog 中真实误删事件]\n'; grep -n -A8 -B2 'DELETE FROM.*product' "$OUT/binlog-readable.txt" | head -18
printf '\n[恢复全量备份并重放到误删前]\n'
"$M" "${H[@]}" -e 'DROP DATABASE ch45_live;'
{ printf 'SET sql_log_bin=0;\n'; cat "$OUT/base.sql"; } | "$M" "${H[@]}"
"$B" --start-position="$START" --stop-position="$STOP" "$BINPATH" | { printf 'SET sql_log_bin=0;\n'; cat; } | "$M" "${H[@]}"
"$M" "${H[@]}" --table -e 'SELECT * FROM ch45_live.product ORDER BY id; SELECT COUNT(*) rows_after_recovery,SUM(price) price_sum FROM ch45_live.product;'
printf '\n[使用的恢复范围]\n%s:%s -> %s:%s（不含 stop-position 处及之后事件）\n' "$FILE" "$START" "$FILE" "$STOP"
"$M" "${H[@]}" -e 'DROP DATABASE ch45_live;'
