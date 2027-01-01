#!/bin/bash
set -e
T=/projects/sandbox/.tools
MYSQL_PWD='Root#2026' mysqldump --socket=$T/run/mysql.sock -uroot --single-transaction --routines --triggers --no-tablespaces shop_demo > $T/shop_demo.sql
grep -n -E 'CREATE .*VIEW|PROCEDURE|get_product_count|TRIGGER' $T/shop_demo.sql | head -15
