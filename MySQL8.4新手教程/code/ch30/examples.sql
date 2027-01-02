-- MySQL8.4新手教程/code/ch30/examples.sql
DROP DATABASE IF EXISTS ch30_test;
CREATE DATABASE ch30_test CHARACTER SET utf8mb4;
USE ch30_test;
CREATE TABLE orders_demo (
  id BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  customer_id INT NOT NULL,
  order_time DATETIME NOT NULL,
  amount DECIMAL(10,2) NOT NULL,
  status VARCHAR(20) NOT NULL
);
INSERT INTO orders_demo(customer_id,order_time,amount,status)
WITH RECURSIVE seq AS (
  SELECT 1 AS n UNION ALL SELECT n+1 FROM seq WHERE n < 1000
)
SELECT MOD(n,20)+1, TIMESTAMP('2026-01-01') + INTERVAL n HOUR,
       100 + MOD(n,900), IF(MOD(n,3)=0,'paid','new')
FROM seq;
CREATE INDEX idx_orders_customer_time_amount
  ON orders_demo(customer_id, order_time, amount);
SHOW INDEX FROM orders_demo;
