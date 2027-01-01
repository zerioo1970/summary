-- MySQL8.4新手教程/code/ch25/exercises.sql
USE shop;
SELECT employee_id,order_no,amount,
 RANK() OVER(PARTITION BY employee_id ORDER BY amount DESC) AS amount_rank
FROM orders WHERE employee_id=8 ORDER BY amount_rank,id;
WITH monthly AS (
 SELECT DATE_FORMAT(order_time,'%Y-%m') AS month,SUM(amount) AS amount
 FROM orders GROUP BY DATE_FORMAT(order_time,'%Y-%m')
)
SELECT month,amount,LAG(amount) OVER(ORDER BY month) AS previous_amount
FROM monthly ORDER BY month;
