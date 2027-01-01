-- MySQL8.4新手教程/code/ch27/examples.sql
DROP DATABASE IF EXISTS ch27_test;
CREATE DATABASE ch27_test CHARACTER SET utf8mb4;
USE ch27_test;
CREATE TABLE customer (
  id BIGINT UNSIGNED PRIMARY KEY,
  name VARCHAR(50) NOT NULL
);
CREATE TABLE orders_restrict (
  id BIGINT UNSIGNED PRIMARY KEY,
  customer_id BIGINT UNSIGNED NOT NULL,
  CONSTRAINT fk_order_customer FOREIGN KEY (customer_id)
    REFERENCES customer(id) ON DELETE RESTRICT
);
INSERT INTO customer VALUES (1, '第一医院'), (2, '第二医院'), (3, '第三医院');
INSERT INTO orders_restrict VALUES (101, 1);
SELECT o.id, c.name FROM orders_restrict o JOIN customer c ON c.id=o.customer_id;
