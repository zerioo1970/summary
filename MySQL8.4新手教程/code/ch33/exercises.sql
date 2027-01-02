-- MySQL8.4新手教程/code/ch33/exercises.sql
USE ch33_test;

-- 练习 1：回滚库存修改
CREATE TABLE IF NOT EXISTS stock (
  product_id INT PRIMARY KEY,
  quantity INT NOT NULL
) ENGINE=InnoDB;
REPLACE INTO stock VALUES (1, 10);
START TRANSACTION;
UPDATE stock SET quantity = quantity - 3 WHERE product_id = 1;
SELECT quantity AS before_rollback FROM stock WHERE product_id = 1;
ROLLBACK;
SELECT quantity AS after_rollback FROM stock WHERE product_id = 1;

-- 练习 2：DDL 会隐式提交前面的 DML
DROP TABLE IF EXISTS ddl_marker;
START TRANSACTION;
UPDATE stock SET quantity = 9 WHERE product_id = 1;
CREATE TABLE ddl_marker (id INT PRIMARY KEY);
ROLLBACK;
SELECT quantity AS after_ddl_rollback FROM stock WHERE product_id = 1;
DROP TABLE ddl_marker;
UPDATE stock SET quantity = 10 WHERE product_id = 1;
