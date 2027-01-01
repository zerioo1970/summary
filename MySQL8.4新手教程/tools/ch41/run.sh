#!/bin/bash
# 验证最小权限、REVOKE 和默认角色
set -u
M="$MYSQL_BIN"; H=-h127.0.0.1
MYSQL_PWD='Root#2026' "$M" -uroot $H --table -e "SELECT VERSION() AS version; SOURCE /projects/sandbox/summary/MySQL8.4新手教程/code/ch41/privileges.sql"
printf '\n[只读账号 SELECT 成功]\n'; MYSQL_PWD='Read#41Pass' "$M" -uapp_read40 $H --table -e "SELECT * FROM ch41_shop.product;"
printf '\n[只读账号 UPDATE 被拒绝]\n'; MYSQL_PWD='Read#41Pass' "$M" -uapp_read40 $H -e "UPDATE ch41_shop.product SET price=1100 WHERE id=1" 2>&1 || true
printf '\n[读写账号 UPDATE 成功]\n'; MYSQL_PWD='Write#41Pass' "$M" -uapp_write40 $H --table -e "UPDATE ch41_shop.product SET price=1100 WHERE id=1; SELECT * FROM ch41_shop.product;"
printf '\n[默认角色已生效]\n'; MYSQL_PWD='Report#41Pass' "$M" -ureport40 $H --table -e "SELECT CURRENT_ROLE() AS current_role; SELECT COUNT(*) AS product_count FROM ch41_shop.product;"
printf '\n[撤销角色 SELECT 后失败]\n'; MYSQL_PWD='Root#2026' "$M" -uroot $H -e "REVOKE SELECT ON ch41_shop.* FROM 'shop_reader40';"
MYSQL_PWD='Report#41Pass' "$M" -ureport40 $H -e "SELECT * FROM ch41_shop.product" 2>&1 || true
MYSQL_PWD='Root#2026' "$M" -uroot $H -e "DROP USER 'app_read40'@'127.0.0.1','app_write40'@'127.0.0.1','report40'@'127.0.0.1'; DROP ROLE 'shop_reader40'; DROP DATABASE ch41_shop;"
