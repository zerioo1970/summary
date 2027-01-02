#!/bin/bash
# 生成单库、多库、全库逻辑备份并检查对象内容
set -eu
M="$MYSQL_BIN"; B="$(dirname "$M")/mysqldump"; H=(-uroot -pRoot#2026 -h127.0.0.1)
OUT=/tmp/ch43-dumps; rm -rf "$OUT"; mkdir -p "$OUT"
"$M" "${H[@]}" -e "SOURCE /projects/sandbox/summary/MySQL8.4新手教程/code/ch43/setup.sql"
"$B" "${H[@]}" --single-transaction --routines --triggers --events --databases ch43_shop > "$OUT/one.sql"
"$B" "${H[@]}" --single-transaction --routines --triggers --events --databases ch43_shop ch43_log > "$OUT/multi.sql"
"$B" "${H[@]}" --single-transaction --routines --triggers --events --all-databases > "$OUT/all.sql"
printf '[版本与文件大小]\n'; "$M" "${H[@]}" --table -e 'SELECT VERSION() AS version'; wc -c "$OUT"/*.sql
printf '\n[单库文件关键内容]\n'; grep -nE 'CREATE DATABASE|CREATE TABLE `product`|INSERT INTO `product`|CREATE.*PROCEDURE|CREATE.*TRIGGER|CREATE.*EVENT' "$OUT/one.sql" | sed -n '1,12p'
printf '\n[多库文件数据库清单]\n'; grep '^-- Current Database:' "$OUT/multi.sql"
printf '\n[全库文件包含系统授权库]\n'; grep '^-- Current Database:' "$OUT/all.sql" | sed -n '1,12p'
printf '\n[文件头尾与完整结束标记]\n'; { sed -n '1,12p' "$OUT/one.sql"; tail -3 "$OUT/one.sql"; }
"$M" "${H[@]}" -e 'DROP DATABASE ch43_shop; DROP DATABASE ch43_log;'
