-- MySQL8.4新手教程/code/ch30/exercises.sql
USE ch30_test;
EXPLAIN SELECT order_time, amount FROM orders_demo
WHERE customer_id=8 AND order_time >= '2026-01-10';
EXPLAIN SELECT id, order_time, amount, status FROM orders_demo
WHERE customer_id=8 AND order_time >= '2026-01-10';
DROP INDEX idx_orders_customer_time_amount ON orders_demo;
SHOW INDEX FROM orders_demo;
