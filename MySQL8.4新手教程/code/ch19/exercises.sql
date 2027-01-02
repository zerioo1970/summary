-- 第 19 章练习答案：在 shop 数据库执行
SELECT COUNT(*) AS paid_orders,
       SUM(amount) AS paid_amount,
       AVG(amount) AS paid_average
FROM orders
WHERE status = 1;

SELECT COUNT(remark) AS count_remark,
       COUNT(DISTINCT remark) AS distinct_remark
FROM orders;
