-- MySQL8.4新手教程/code/ch25/examples.sql
USE shop;
SELECT id,order_no,amount,
 SUM(amount) OVER(ORDER BY order_time,id ROWS UNBOUNDED PRECEDING) AS running_amount
FROM orders ORDER BY order_time,id LIMIT 5;
WITH ranked AS (
 SELECT employee_id,order_no,amount,
 ROW_NUMBER() OVER(PARTITION BY employee_id ORDER BY amount DESC,id) AS rn
 FROM orders
)
SELECT employee_id,order_no,amount,rn FROM ranked
WHERE rn<=3 ORDER BY employee_id,rn;
