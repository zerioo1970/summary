-- MySQL8.4新手教程/code/ch31/generate-100k.sql
DROP DATABASE IF EXISTS ch31_test;
CREATE DATABASE ch31_test CHARACTER SET utf8mb4;
USE ch31_test;
CREATE TABLE orders_100k (
  id BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  customer_id INT NOT NULL,
  order_time DATETIME NOT NULL,
  amount DECIMAL(10,2) NOT NULL,
  status VARCHAR(20) NOT NULL
);
CREATE TABLE digit (n TINYINT UNSIGNED PRIMARY KEY);
INSERT INTO digit VALUES (0),(1),(2),(3),(4),(5),(6),(7),(8),(9);
INSERT INTO orders_100k(customer_id, order_time, amount, status)
SELECT MOD(seq.n,1000)+1,
       TIMESTAMP('2026-01-01') + INTERVAL seq.n MINUTE,
       100 + MOD(seq.n,9900),
       IF(MOD(seq.n,4)=0,'paid','new')
FROM (
  SELECT a.n + b.n*10 + c.n*100 + d.n*1000 + e.n*10000 AS n
  FROM digit a CROSS JOIN digit b CROSS JOIN digit c
  CROSS JOIN digit d CROSS JOIN digit e
) AS seq
ORDER BY seq.n;
DROP TABLE digit;
SELECT COUNT(*) AS row_count, MIN(id) AS min_id, MAX(id) AS max_id FROM orders_100k;
