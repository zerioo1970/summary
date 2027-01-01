#!/bin/bash
set -u
export MYSQL_PWD='Shop#2026'
echo '== 远程 TCP：应当成功 =='
mysql --protocol=TCP -h 192.168.1.60 -P 3306 -u shop_user --default-character-set=utf8mb4 --table -e "SELECT VERSION() AS mysql_version, USER() AS login_identity, CURRENT_USER() AS matched_account, DATABASE() AS current_database; SELECT c.name AS category, COUNT(*) AS products FROM shop_demo.category AS c JOIN shop_demo.product AS p ON p.category_id=c.id GROUP BY c.id, c.name ORDER BY c.id;"
echo '== 127.0.0.1 来源：应当失败 =='
mysql --protocol=TCP -h 127.0.0.1 -P 3306 -u shop_user -e "SELECT 1" 2>&1 || true
