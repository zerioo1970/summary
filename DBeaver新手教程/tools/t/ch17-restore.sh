#!/bin/bash
# 身份路径：本脚本模拟第 17 章中“管理员完整备份、管理员还原、管理员验收”，不模拟 shop_user。
set -euo pipefail
T=/projects/sandbox/.tools
export MYSQL_PWD="${ROOTPW:-Root#2026}"
MYSQL=(mysql --socket="$T/run/mysql.sock" -uroot --default-character-set=utf8mb4)

mysqldump --socket="$T/run/mysql.sock" -uroot \
    --single-transaction --routines --triggers --no-tablespaces \
    shop_demo > "$T/shop_demo.sql"

"${MYSQL[@]}" -e "
    DROP DATABASE IF EXISTS shop_demo_restore;
    CREATE DATABASE shop_demo_restore
        CHARACTER SET utf8mb4
        COLLATE utf8mb4_0900_ai_ci;"

"${MYSQL[@]}" shop_demo_restore < "$T/shop_demo.sql"

q() {
    "${MYSQL[@]}" -N -B -e "$1"
}

category_count=$(q "SELECT COUNT(*) FROM shop_demo_restore.category")
product_count=$(q "SELECT COUNT(*) FROM shop_demo_restore.product")
views_count=$(q "SELECT COUNT(*) FROM information_schema.VIEWS WHERE TABLE_SCHEMA='shop_demo_restore'")
routines_count=$(q "SELECT COUNT(*) FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA='shop_demo_restore'")
triggers_count=$(q "SELECT COUNT(*) FROM information_schema.TRIGGERS WHERE TRIGGER_SCHEMA='shop_demo_restore'")

[ "$category_count" = 3 ] || { echo "ERROR: category_count=$category_count" >&2; exit 1; }
[ "$product_count" = 20 ] || { echo "ERROR: product_count=$product_count" >&2; exit 1; }
[ "$views_count" = 2 ] || { echo "ERROR: views_count=$views_count" >&2; exit 1; }
[ "$routines_count" = 7 ] || { echo "ERROR: routines_count=$routines_count" >&2; exit 1; }
[ "$triggers_count" = 1 ] || { echo "ERROR: triggers_count=$triggers_count" >&2; exit 1; }

procedure_result=$(q "CALL shop_demo_restore.get_product_count()" | head -1)
view_result=$(q "SELECT COUNT(*) FROM shop_demo_restore.v_product_list")
function_result=$(q "SELECT shop_demo_restore.fn_price_level(168000)")
[ "$procedure_result" = 20 ] || { echo "ERROR: procedure_result=$procedure_result" >&2; exit 1; }
[ "$view_result" = 20 ] || { echo "ERROR: view_result=$view_result" >&2; exit 1; }
[ "$function_result" = '高价' ] || { echo "ERROR: function_result=$function_result" >&2; exit 1; }

# 触发器行为验收：清空旧日志，价格加 10 再恢复，应产生两条日志且最终价格不变。
"${MYSQL[@]}" -e "
    TRUNCATE TABLE shop_demo_restore.product_price_log;
    UPDATE shop_demo_restore.product SET price=price+10 WHERE id=1;
    UPDATE shop_demo_restore.product SET price=price-10 WHERE id=1;"
trigger_log_count=$(q "SELECT COUNT(*) FROM shop_demo_restore.product_price_log")
final_price=$(q "SELECT price FROM shop_demo_restore.product WHERE id=1")
[ "$trigger_log_count" = 2 ] || { echo "ERROR: trigger_log_count=$trigger_log_count" >&2; exit 1; }
[ "$final_price" = '168000.00' ] || { echo "ERROR: final_price=$final_price" >&2; exit 1; }

"${MYSQL[@]}" --table -e "
    SELECT $category_count AS category_count,
           $product_count AS product_count,
           $views_count AS views_count,
           $routines_count AS routines_count,
           $triggers_count AS triggers_count;
    SELECT $procedure_result AS procedure_result,
           $view_result AS view_result,
           '$function_result' AS function_result,
           $trigger_log_count AS trigger_log_count,
           $final_price AS final_price;"

echo 'OK: 管理员备份/还原的数据数量与视图、过程、函数、触发器行为全部通过'
