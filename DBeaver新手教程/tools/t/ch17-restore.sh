#!/bin/bash
set -e
T=/projects/sandbox/.tools
export MYSQL_PWD='Root#2026'
mysqldump --socket=$T/run/mysql.sock -uroot --single-transaction --routines --triggers --no-tablespaces shop_demo > $T/shop_demo.sql
mysql --socket=$T/run/mysql.sock -uroot -e "DROP DATABASE IF EXISTS shop_demo_restore; CREATE DATABASE shop_demo_restore CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;"
mysql --socket=$T/run/mysql.sock -uroot shop_demo_restore < $T/shop_demo.sql
mysql --socket=$T/run/mysql.sock -uroot --table -e "SELECT (SELECT COUNT(*) FROM shop_demo_restore.category) category_count,(SELECT COUNT(*) FROM shop_demo_restore.product) product_count; SELECT COUNT(*) AS views_count FROM information_schema.VIEWS WHERE TABLE_SCHEMA='shop_demo_restore'; SELECT COUNT(*) AS routines_count FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='shop_demo_restore'; SELECT COUNT(*) AS triggers_count FROM information_schema.TRIGGERS WHERE TRIGGER_SCHEMA='shop_demo_restore';"
