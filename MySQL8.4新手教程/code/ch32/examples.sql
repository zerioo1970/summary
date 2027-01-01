-- MySQL8.4新手教程/code/ch32/examples.sql
DROP DATABASE IF EXISTS ch32_test;
CREATE DATABASE ch32_test CHARACTER SET utf8mb4;
USE ch32_test;
CREATE TABLE customer_search (
  id BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  customer_code VARCHAR(10) NOT NULL,
  created_at DATETIME NOT NULL,
  note VARCHAR(100) NOT NULL,
  INDEX idx_customer_code (customer_code),
  INDEX idx_created_at (created_at)
);
CREATE TABLE digit (n TINYINT UNSIGNED PRIMARY KEY);
INSERT INTO digit VALUES (0),(1),(2),(3),(4),(5),(6),(7),(8),(9);
INSERT INTO customer_search(customer_code,created_at,note)
SELECT LPAD(seq.n,6,'0'), TIMESTAMP('2026-01-01') + INTERVAL seq.n MINUTE,
       CONCAT('客户备注-',seq.n)
FROM (
 SELECT a.n+b.n*10+c.n*100+d.n*1000+e.n*10000 AS n
 FROM digit a CROSS JOIN digit b CROSS JOIN digit c CROSS JOIN digit d CROSS JOIN digit e
) seq ORDER BY seq.n;
DROP TABLE digit;
SELECT COUNT(*) AS row_count FROM customer_search;
