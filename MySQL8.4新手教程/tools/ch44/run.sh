#!/bin/bash
# 真实执行整库、单表恢复并核对数据与对象
set -eu
M="$MYSQL_BIN"; D="$(dirname "$M")/mysqldump"; H=(-uroot -pRoot#2026 -h127.0.0.1)
OUT=/tmp/ch44-restore; rm -rf "$OUT"; mkdir -p "$OUT"
"$M" "${H[@]}" -e "SOURCE /projects/sandbox/summary/MySQL8.4新手教程/code/ch44/setup.sql"
"$D" "${H[@]}" --single-transaction --routines --triggers --events ch44_source > "$OUT/full.sql"
"$D" "${H[@]}" --single-transaction ch44_source product > "$OUT/product.sql"
printf '[用输入重定向恢复整库到目标库]\n'
"$M" "${H[@]}" -e 'CREATE DATABASE ch44_target CHARACTER SET utf8mb4;'
"$M" "${H[@]}" ch44_target < "$OUT/full.sql"
printf '\n[用 SOURCE 只恢复 product 表]\n'
"$M" "${H[@]}" --table -e "CREATE DATABASE ch44_table_only CHARACTER SET utf8mb4; USE ch44_table_only; SOURCE $OUT/product.sql; SHOW TABLES; SELECT COUNT(*) AS rows_restored FROM product;"
printf '\n[源库与目标库数据核对]\n'
"$M" "${H[@]}" --table -e "SELECT 'source' AS db_name,COUNT(*) rows_count,SUM(price) price_sum FROM ch44_source.product UNION ALL SELECT 'target',COUNT(*),SUM(price) FROM ch44_target.product; CHECKSUM TABLE ch44_source.product,ch44_target.product;"
printf '\n[对象核对与实际调用]\n'
"$M" "${H[@]}" --table -e "SELECT ROUTINE_NAME FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='ch44_target'; SELECT TRIGGER_NAME FROM information_schema.TRIGGERS WHERE TRIGGER_SCHEMA='ch44_target'; SELECT EVENT_NAME FROM information_schema.EVENTS WHERE EVENT_SCHEMA='ch44_target'; CALL ch44_target.p_product_count(@n); SELECT @n AS procedure_count; UPDATE ch44_target.product SET price=1100 WHERE id=1; SELECT COUNT(*) AS trigger_log_count FROM ch44_target.price_log;"
printf '\n[版本]\n'; "$M" "${H[@]}" --table -e 'SELECT VERSION() AS version;'
"$M" "${H[@]}" -e 'DROP DATABASE ch44_source; DROP DATABASE ch44_target; DROP DATABASE ch44_table_only;'
