#!/bin/bash
# 验证正文身份路径：普通存储过程由 shop_user 创建；函数和触发器由管理员创建。
set -euo pipefail
T=/projects/sandbox/.tools
ROOTPW=${ROOTPW:-Root#2026}
BASE=$(cd "$(dirname "$0")/../.." && pwd)

export MYSQL_PWD='Shop#2026'
SHOP=(mysql --protocol=TCP -h 192.168.1.60 -P 3306 -u shop_user --default-character-set=utf8mb4)

# 第 13 章：普通账号创建普通过程。
"${SHOP[@]}" < "$BASE/code/ch13/test-with-mysql-client.sql" >/dev/null

# 第 14 章：前 5 个普通过程应建立；函数在默认二进制日志策略下应报 1419。
set +e
"${SHOP[@]}" --force < "$BASE/code/ch14/routines.sql" > "$T/run/shop-routines.out" 2>&1
shop_rc=$?
set -e
if ! grep -q 'ERROR 1419' "$T/run/shop-routines.out"; then
    echo 'ERROR: shop_user 创建函数时没有出现预期的 1419' >&2
    cat "$T/run/shop-routines.out" >&2
    exit 1
fi

# 普通过程应已创建；合法扣减后恢复，非法扣减必须回滚。
"${SHOP[@]}" --table -e "
    SELECT COUNT(*) AS procedure_count
    FROM information_schema.ROUTINES
    WHERE ROUTINE_SCHEMA='shop_demo' AND ROUTINE_TYPE='PROCEDURE';
    CALL shop_demo.adjust_stock(1, -1);
    CALL shop_demo.adjust_stock(1, 1);"

# 验证过程不会提交调用者此前的其他修改：同一事务全部回滚后，两行都必须恢复。
before_pair=$("${SHOP[@]}" -N -e "SELECT GROUP_CONCAT(CONCAT(id,':',stock) ORDER BY id) FROM shop_demo.product WHERE id IN (1,2)")
"${SHOP[@]}" -e "
    START TRANSACTION;
    UPDATE shop_demo.product SET stock=stock+100 WHERE id=2;
    CALL shop_demo.adjust_stock(1, -1);
    ROLLBACK;" >/dev/null
after_pair=$("${SHOP[@]}" -N -e "SELECT GROUP_CONCAT(CONCAT(id,':',stock) ORDER BY id) FROM shop_demo.product WHERE id IN (1,2)")
if [ "$before_pair" != "$after_pair" ]; then
    echo "ERROR: adjust_stock 提交了调用者的其他工作：before=$before_pair after=$after_pair" >&2
    exit 1
fi

before_stock=$("${SHOP[@]}" -N -e "SELECT stock FROM shop_demo.product WHERE id=1")
set +e
"${SHOP[@]}" -e "CALL shop_demo.adjust_stock(1, -999)" > "$T/run/adjust-error.out" 2>&1
adjust_rc=$?
set -e
after_stock=$("${SHOP[@]}" -N -e "SELECT stock FROM shop_demo.product WHERE id=1")
if [ "$adjust_rc" -eq 0 ] || ! grep -q 'Insufficient stock' "$T/run/adjust-error.out" || [ "$before_stock" != "$after_stock" ]; then
    echo 'ERROR: adjust_stock 非法扣减没有正确报错并回滚' >&2
    exit 1
fi

# 管理员部署函数和触发器（mysql 客户端实测脚本）。
export MYSQL_PWD="$ROOTPW"
mysql --socket="$T/run/mysql.sock" -uroot --default-character-set=utf8mb4 < "$BASE/code/ch14/routines.sql" >/dev/null
mysql --socket="$T/run/mysql.sock" -uroot --default-character-set=utf8mb4 < "$BASE/code/ch15/price-trigger.sql" >/dev/null

# 学习账号只调用函数并触发日志，不创建受限对象。
export MYSQL_PWD='Shop#2026'
"${SHOP[@]}" --table -e "
    SELECT shop_demo.fn_price_level(168000) AS price_level;
    UPDATE shop_demo.product SET price=price+10 WHERE id=1;
    UPDATE shop_demo.product SET price=price-10 WHERE id=1;
    SELECT COUNT(*) AS log_count FROM shop_demo.product_price_log;"

echo "OK: shop_user 普通过程 + 管理员函数/触发器身份路径通过；adjust_stock 未提交调用者工作，非法扣减已回滚（rc=$shop_rc）"
