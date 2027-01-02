-- MySQL8.4新手教程/code/ch35/examples.sql
-- 完整双连接时序见 tools/ch35/driver.py。
DROP DATABASE IF EXISTS ch35_test;
CREATE DATABASE ch35_test CHARACTER SET utf8mb4;
USE ch35_test;
CREATE TABLE stock (
  id INT PRIMARY KEY,
  quantity INT NOT NULL
) ENGINE=InnoDB;
INSERT INTO stock VALUES (1, 10), (2, 20);

START TRANSACTION;
SELECT quantity FROM stock WHERE id = 1 FOR UPDATE;
UPDATE stock SET quantity = quantity - 1 WHERE id = 1;
COMMIT;

SHOW ENGINE INNODB STATUS;
