#!/bin/bash
set -e
export MYSQL_PWD='Shop#2026'
mysql --protocol=TCP -h 192.168.1.60 -P 3306 -u shop_user shop_demo -e "DELETE FROM product WHERE id <= 3; UPDATE product SET stock=999 WHERE id=4;"
mysql --protocol=TCP -h 192.168.1.60 -P 3306 -u shop_user --default-character-set=utf8mb4 --table < "$(cd "$(dirname "$0")/../.." && pwd)/code/sql/00-reset-shop-demo.sql"
mysql --protocol=TCP -h 192.168.1.60 -P 3306 -u shop_user --table -e "SELECT id, code, stock FROM shop_demo.product ORDER BY id LIMIT 4;"
