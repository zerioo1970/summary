-- 第 16 章练习答案：在 shop 数据库执行
SELECT id, code, stock
FROM product
ORDER BY stock DESC, id ASC
LIMIT 6;

SELECT id, order_no, order_time
FROM orders
ORDER BY order_time DESC, id DESC
LIMIT 5 OFFSET 5;
