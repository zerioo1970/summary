-- MySQL8.4新手教程/code/ch31/exercises.sql
USE ch31_test;
EXPLAIN SELECT customer_id, COUNT(*) AS order_count
FROM orders_100k GROUP BY customer_id ORDER BY order_count DESC;
EXPLAIN ANALYZE SELECT COUNT(*) FROM orders_100k
WHERE customer_id=777 AND order_time >= '2026-01-01';
