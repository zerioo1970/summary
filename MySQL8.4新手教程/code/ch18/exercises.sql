-- 第 18 章练习答案：在 shop 数据库执行
SELECT id, order_no, order_time
FROM orders
WHERE order_time >= DATE_SUB('2026-12-23', INTERVAL 30 DAY)
  AND order_time <  '2026-12-23'
ORDER BY order_time, id;

SELECT id, order_time,
       DATE_FORMAT(order_time, '%Y-%m') AS order_month,
       LAST_DAY(order_time) AS month_end
FROM orders
WHERE id BETWEEN 27 AND 30
ORDER BY id;
