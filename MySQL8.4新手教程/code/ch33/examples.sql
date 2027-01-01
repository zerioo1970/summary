-- MySQL8.4新手教程/code/ch33/examples.sql
DROP DATABASE IF EXISTS ch33_test;
CREATE DATABASE ch33_test CHARACTER SET utf8mb4;
USE ch33_test;
CREATE TABLE account (
  id INT PRIMARY KEY,
  name VARCHAR(20) NOT NULL,
  balance DECIMAL(10,2) NOT NULL
) ENGINE=InnoDB;
INSERT INTO account VALUES (1, '公司账户', 1000.00), (2, '供应商', 100.00);

-- 成功：两条修改一起提交
START TRANSACTION;
UPDATE account SET balance = balance - 200 WHERE id = 1;
UPDATE account SET balance = balance + 200 WHERE id = 2;
COMMIT;
SELECT * FROM account ORDER BY id;

-- 失败后主动回滚：两条修改都撤销
START TRANSACTION;
UPDATE account SET balance = balance - 300 WHERE id = 1;
UPDATE account SET balance = balance + 300 WHERE id = 2;
ROLLBACK;
SELECT * FROM account ORDER BY id;
