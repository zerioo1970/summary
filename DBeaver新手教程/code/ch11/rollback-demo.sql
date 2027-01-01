USE shop_demo;

START TRANSACTION;
DELETE FROM product;
SELECT COUNT(*) AS count_before_rollback FROM product;
ROLLBACK;
SELECT COUNT(*) AS count_after_rollback FROM product;
